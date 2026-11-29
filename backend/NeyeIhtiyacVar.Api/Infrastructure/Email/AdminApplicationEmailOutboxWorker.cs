using System.Text.Encodings.Web;
using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;

namespace NeyeIhtiyacVar.Api.Infrastructure.Email;

public sealed class AdminApplicationEmailOutboxWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<AdminApplicationEmailOutboxWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);
    private const int MaxAttempts = 5;
    private readonly string ActionUrl =
        environment.IsDevelopment()
            ? "http://localhost:3000/admin/basvurular"
            : "https://neyeihtiyacvar.com/admin/basvurular";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("AdminApplicationEmailOutbox:Enabled"))
        {
            logger.LogInformation("Yonetici basvuru e-posta servisi kapali.");
            return;
        }

        if (string.IsNullOrWhiteSpace(configuration["Email:ResendApiKey"]) ||
            string.IsNullOrWhiteSpace(configuration["Email:FromAddress"]))
        {
            logger.LogWarning("Resend ayarlari eksik. Yonetici e-posta servisi baslatilmadi.");
            return;
        }

        logger.LogInformation("Yonetici basvuru e-posta servisi baslatildi.");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessOneAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Yonetici basvuru e-posta kuyrugu isleme hatasi.");
                }

                await Task.Delay(PollInterval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal servis kapanisi.
        }
    }

    private async Task ProcessOneAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        var utcNow = DateTime.UtcNow;
        var now = utcNow.AddTicks(-(utcNow.Ticks % 10));
        var staleBefore = now.AddMinutes(-5);

        await db.AdminApplicationEmailOutbox
            .Where(x => x.Status == "Processing" &&
                        x.AttemptCount >= MaxAttempts &&
                        x.ProcessingStartedAtUtc < staleBefore)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, "Failed")
                .SetProperty(x => x.ProcessingStartedAtUtc, (DateTime?)null)
                .SetProperty(x => x.LastError,
                    "Son denemede islem yarida kaldi; gonderim durumu belirsiz."),
                cancellationToken);

        AdminApplicationEmailOutbox? email = null;

        var connection = db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync(cancellationToken);

        try
        {
            await using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE "AdminApplicationEmailOutbox"
                SET "Status" = 'Processing',
                    "ProcessingStartedAtUtc" = @now,
                    "AttemptCount" = "AttemptCount" + 1
                WHERE "Id" = (
                    SELECT "Id"
                    FROM "AdminApplicationEmailOutbox"
                    WHERE (
                        ("Status" = 'Pending' AND "NextAttemptAtUtc" <= @now)
                        OR
                        ("Status" = 'Processing'
                         AND "ProcessingStartedAtUtc" < @staleBefore)
                    )
                    AND "AttemptCount" < @maxAttempts
                    ORDER BY "CreatedAtUtc", "Id"
                    LIMIT 1
                    FOR UPDATE SKIP LOCKED
                )
                RETURNING "Id";
                """;

            void AddParameter(string name, object value)
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = name;
                parameter.Value = value;
                command.Parameters.Add(parameter);
            }

            AddParameter("now", now);
            AddParameter("staleBefore", staleBefore);
            AddParameter("maxAttempts", MaxAttempts);

            var id = await command.ExecuteScalarAsync(cancellationToken);

            if (id is Guid claimedId)
            {
                email = await db.AdminApplicationEmailOutbox
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == claimedId, cancellationToken);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }

        if (email is null)
            return;

        var recipient = await db.Users
            .AsNoTracking()
            .Where(x => x.Id == email.RecipientUserId)
            .Select(x => new
            {
                x.IsActive,
                x.DeletedAtUtc,
                x.IsAdmin,
                x.Role,
                x.ReceiveApplicationEmailNotifications,
                x.Email
            })
            .FirstOrDefaultAsync(cancellationToken);

        var eligible = recipient is not null &&
                       recipient.IsActive &&
                       recipient.DeletedAtUtc == null &&
                       (recipient.IsAdmin || recipient.Role == UserRole.Admin) &&
                       recipient.ReceiveApplicationEmailNotifications &&
                       !string.IsNullOrWhiteSpace(recipient.Email) &&
                       string.Equals(
                           recipient.Email.Trim(),
                           email.ToEmail.Trim(),
                           StringComparison.OrdinalIgnoreCase);

        if (!eligible)
        {
            await db.AdminApplicationEmailOutbox
                .Where(x => x.Id == email.Id &&
                            x.Status == "Processing" &&
                            x.ProcessingStartedAtUtc == now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, "Cancelled")
                    .SetProperty(x => x.ProcessingStartedAtUtc, (DateTime?)null)
                    .SetProperty(x => x.LastError,
                        "Alici artik yonetici bildirimleri icin uygun degil."),
                    cancellationToken);

            return;
        }

        var magicLinks = scope.ServiceProvider
            .GetRequiredService<MagicLinkService>();

        string? magicUrl = null;
        EmailSendResult result;

        try
        {
            magicUrl = await magicLinks.CreateAsync(
                email.RecipientUserId,
                email.ToEmail,
                "provider_application",
                cancellationToken,
                sourceOutboxId: email.Id,
                sourceOutboxType: "admin_application",
                sourceProcessingStartedAtUtc: now,
                sourceAttemptCount: email.AttemptCount);

            var safeActionUrl = HtmlEncoder.Default.Encode(
                magicUrl ?? ActionUrl);

            var safeName = HtmlEncoder.Default.Encode(
                string.IsNullOrWhiteSpace(email.RecipientName)
                    ? "Yönetici"
                    : email.RecipientName);

            var safeMessage = HtmlEncoder.Default.Encode(email.Message);

            var html = $"""
                <!DOCTYPE html>
                <html lang="tr">
                <head>
                  <meta charset="utf-8">
                  <meta name="viewport" content="width=device-width, initial-scale=1">
                  <title>Yeni İşletme Başvurusu</title>
                </head>
                <body style="margin:0;padding:0;background-color:#f3f5f8;font-family:Arial,Helvetica,sans-serif;color:#1d2b40">
                  <table role="presentation" cellpadding="0" cellspacing="0" border="0" width="100%" style="background-color:#f3f5f8">
                    <tr>
                      <td align="center" style="padding:32px 14px">
                        <table role="presentation" cellpadding="0" cellspacing="0" border="0" width="100%" style="max-width:600px;background-color:#ffffff;border:1px solid #e1e5eb;border-radius:12px">

                          <tr>
                            <td style="padding:30px 32px 22px">
                              <div style="font-size:23px;font-weight:700;color:#18283d;letter-spacing:-0.5px">
                                Neye İhtiyaç Var?
                              </div>
                              <div style="margin-top:6px;font-size:12px;color:#738195">
                                İşletme Yönetim Sistemi
                              </div>
                            </td>
                          </tr>

                          <tr>
                            <td style="padding:0 32px">
                              <div style="height:3px;background-color:#3275b8;border-radius:3px"></div>
                            </td>
                          </tr>

                          <tr>
                            <td style="padding:28px 32px 16px">
                              <div style="font-size:12px;font-weight:700;letter-spacing:1px;color:#3275b8">
                                YENİ BAŞVURU BİLDİRİMİ
                              </div>
                              <h1 style="margin:13px 0 14px;font-size:25px;line-height:1.35;color:#1d2b40">
                                Yeni bir işletme başvurusu var!
                              </h1>
                              <p style="margin:0 0 12px;font-size:15px;line-height:1.7;color:#5e6c7e">
                                Merhaba {safeName},
                              </p>
                              <p style="margin:0;font-size:15px;line-height:1.7;color:#5e6c7e">
                                Platformunuza yeni bir işletme katılmak istiyor.
                                Başvuru bilgilerini aşağıdan inceleyebilirsiniz.
                              </p>
                            </td>
                          </tr>

                          <tr>
                            <td style="padding:8px 32px 24px">
                              <table role="presentation" cellpadding="0" cellspacing="0" border="0" width="100%" style="background-color:#f3f6fa;border:1px solid #e0e7ef;border-radius:10px">
                                <tr>
                                  <td style="padding:22px">
                                    <table role="presentation" cellpadding="0" cellspacing="0" border="0" width="100%">
                                      <tr>
                                        <td style="font-size:12px;font-weight:700;color:#65758a;letter-spacing:0.7px">
                                          İŞLETME DETAYLARI
                                        </td>
                                        <td align="right">
                                          <span style="display:inline-block;padding:6px 10px;background-color:#fff0d9;border-radius:5px;color:#a6630b;font-size:12px;font-weight:700">
                                            Yeni başvuru
                                          </span>
                                        </td>
                                      </tr>
                                    </table>
                                    <div style="margin-top:20px;font-size:15px;line-height:1.8;color:#25364c;white-space:pre-line">
                                      {safeMessage}
                                    </div>
                                    <div style="margin-top:20px;padding-top:15px;border-top:1px solid #dde4ec;font-size:13px;color:#66768a">
                                      Durum:
                                      <strong style="color:#a6630b">Değerlendirme bekliyor</strong>
                                    </div>
                                  </td>
                                </tr>
                              </table>
                            </td>
                          </tr>

                          <tr>
                            <td align="center" style="padding:0 32px 28px">
                              <table role="presentation" cellpadding="0" cellspacing="0" border="0">
                                <tr>
                                  <td align="center" bgcolor="#2869a8" style="border-radius:8px">
                                    <a href="{safeActionUrl}" style="display:inline-block;padding:16px 26px;background-color:#2869a8;border-radius:8px;color:#ffffff;text-decoration:none;font-size:15px;font-weight:700">
                                      İşletme Başvurularını Gör &rarr;
                                    </a>
                                  </td>
                                </tr>
                              </table>
                              <p style="margin:16px 0 0;font-size:12px;line-height:1.6;color:#8591a1">
                                Başvuruları güvenli yönetici panelinden inceleyebilirsiniz.
                              </p>
                            </td>
                          </tr>

                          <tr>
                            <td align="center" style="padding:23px 20px;background-color:#f2f4f7;border-top:1px solid #e5e9ef;border-radius:0 0 12px 12px">
                              <div style="font-size:14px;font-weight:700;color:#40536c">
                                Neye İhtiyaç Var?
                              </div>
                              <div style="margin-top:8px;font-size:12px;line-height:1.6;color:#7c8a9c">
                                İhtiyaçları iş fırsatlarına dönüştüren dijital platform.
                              </div>
                              <div style="margin-top:10px;font-size:11px;color:#8795a6">
                                neyeihtiyacvar.com
                              </div>
                              <div style="margin-top:10px;font-size:11px;color:#8795a6">
                                Bu bildirim yönetici tercihlerinize göre gönderilmiştir.
                              </div>
                            </td>
                          </tr>

                        </table>
                      </td>
                    </tr>
                  </table>
                </body>
                </html>
                """;

            result = await sender.SendOperationalMessageAsync(
                email.ToEmail,
                email.RecipientName,
                email.Subject,
                email.Heading,
                email.Message,
                cancellationToken,
                html);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                "Yonetici e-posta gonderim hatasi. OutboxId={OutboxId}, ErrorType={ErrorType}",
                email.Id, ex.GetType().Name);

            result = new EmailSendResult(
                false, ErrorMessage: "Yonetici e-posta gonderim hatasi.");
        }

        if (!result.Success && magicUrl is not null)
        {
            await magicLinks.RevokeAsync(
                magicUrl, cancellationToken);
        }

        var finishedAt = DateTime.UtcNow;

        if (result.Success)
        {
            await db.AdminApplicationEmailOutbox
                .Where(x => x.Id == email.Id &&
                            x.Status == "Processing" &&
                            x.ProcessingStartedAtUtc == now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, "Sent")
                    .SetProperty(x => x.SentAtUtc, finishedAt)
                    .SetProperty(x => x.ProcessingStartedAtUtc, (DateTime?)null)
                    .SetProperty(x => x.LastError, (string?)null),
                    cancellationToken);

            return;
        }

        var error = result.ErrorMessage ?? "Bilinmeyen hata";
        if (error.Length > 1000)
            error = error[..1000];

        var exhausted = email.AttemptCount >= MaxAttempts;
        var retryAt = finishedAt.AddMinutes(
            Math.Pow(2, Math.Min(email.AttemptCount, MaxAttempts)));

        await db.AdminApplicationEmailOutbox
            .Where(x => x.Id == email.Id &&
                        x.Status == "Processing" &&
                        x.ProcessingStartedAtUtc == now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, exhausted ? "Failed" : "Pending")
                .SetProperty(x => x.NextAttemptAtUtc, retryAt)
                .SetProperty(x => x.ProcessingStartedAtUtc, (DateTime?)null)
                .SetProperty(x => x.LastError, error),
                cancellationToken);

        logger.LogWarning(
            "Yonetici e-postasi gonderilemedi. OutboxId={OutboxId}, Deneme={Attempt}",
            email.Id, email.AttemptCount);
    }
}
