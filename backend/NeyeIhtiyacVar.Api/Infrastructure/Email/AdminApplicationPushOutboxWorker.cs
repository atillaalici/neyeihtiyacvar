using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Email;

public sealed class AdminApplicationPushOutboxWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<AdminApplicationPushOutboxWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);
    private const int MaxAttempts = 5;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("AdminApplicationPushOutbox:Enabled"))
        {
            logger.LogInformation("Yonetici Push servisi kapali.");
            return;
        }

        if (string.IsNullOrWhiteSpace(configuration["WebPush:VapidSubject"]) ||
            string.IsNullOrWhiteSpace(configuration["WebPush:VapidPublicKey"]) ||
            string.IsNullOrWhiteSpace(configuration["WebPush:VapidPrivateKey"]))
        {
            logger.LogWarning("VAPID ayarlari eksik. Push servisi baslatilmadi.");
            return;
        }

        logger.LogInformation("Yonetici Push servisi baslatildi.");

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
                    logger.LogError(ex, "Yonetici Push kuyrugu isleme hatasi.");
                }

                await Task.Delay(PollInterval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal kapanis.
        }
    }

    private async Task ProcessOneAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sender = scope.ServiceProvider.GetRequiredService<IAdminWebPushSender>();

        var now = DateTime.UtcNow;
        var staleBefore = now.AddMinutes(-5);

        await db.AdminApplicationPushOutbox
            .Where(x => x.Status == "Processing" &&
                        x.AttemptCount >= MaxAttempts &&
                        x.ProcessingStartedAtUtc < staleBefore)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, "Failed")
                .SetProperty(x => x.ProcessingStartedAtUtc, (DateTime?)null)
                .SetProperty(x => x.LastError,
                    "Son denemede islem yarida kaldi; gonderim durumu belirsiz."),
                cancellationToken);

        AdminApplicationPushOutbox? push = null;
        var connection = db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync(cancellationToken);

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE "AdminApplicationPushOutbox"
                SET "Status" = 'Processing',
                    "ProcessingStartedAtUtc" = @now,
                    "AttemptCount" = "AttemptCount" + 1
                WHERE "Id" = (
                    SELECT "Id"
                    FROM "AdminApplicationPushOutbox"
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
                push = await db.AdminApplicationPushOutbox
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == claimedId, cancellationToken);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }

        if (push is null)
            return;

        var recipient = await db.Users
            .AsNoTracking()
            .Where(x => x.Id == push.RecipientUserId)
            .Select(x => new
            {
                x.IsActive,
                x.DeletedAtUtc,
                x.IsAdmin,
                x.Role,
                x.ReceiveApplicationPushNotifications
            })
            .FirstOrDefaultAsync(cancellationToken);

        var subscription = await db.AdminPushSubscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == push.PushSubscriptionId &&
                x.UserId == push.RecipientUserId,
                cancellationToken);

        var eligible = recipient is not null &&
                       recipient.IsActive &&
                       recipient.DeletedAtUtc == null &&
                       (recipient.IsAdmin || recipient.Role == UserRole.Admin) &&
                       recipient.ReceiveApplicationPushNotifications &&
                       subscription is not null;

        if (!eligible)
        {
            await db.AdminApplicationPushOutbox
                .Where(x => x.Id == push.Id &&
                            x.Status == "Processing" &&
                            x.ProcessingStartedAtUtc == now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, "Cancelled")
                    .SetProperty(x => x.ProcessingStartedAtUtc, (DateTime?)null)
                    .SetProperty(x => x.LastError,
                        "Yonetici tercihi veya cihaz aboneligi artik uygun degil."),
                    cancellationToken);
            return;
        }

        AdminWebPushSendResult result;

        try
        {
            result = await sender.SendAsync(
                subscription!.Endpoint,
                subscription.P256dh,
                subscription.Auth,
                push.Title,
                push.Message,
                push.ActionUrl,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "Push gonderim hatasi. OutboxId={OutboxId}", push.Id);

            result = new AdminWebPushSendResult(
                AdminWebPushSendStatus.RetryableFailure,
                "Push gonderimi sirasinda beklenmeyen hata.");
        }

        var finishedAt = DateTime.UtcNow;

        if (result.Status == AdminWebPushSendStatus.Sent)
        {
            await db.AdminApplicationPushOutbox
                .Where(x => x.Id == push.Id &&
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

        var exhausted = push.AttemptCount >= MaxAttempts;
        var permanent = result.Status == AdminWebPushSendStatus.PermanentFailure;

        var retryAt = finishedAt.AddMinutes(
            Math.Pow(2, Math.Min(push.AttemptCount, MaxAttempts)));

        await db.AdminApplicationPushOutbox
            .Where(x => x.Id == push.Id &&
                        x.Status == "Processing" &&
                        x.ProcessingStartedAtUtc == now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status,
                    permanent || exhausted ? "Failed" : "Pending")
                .SetProperty(x => x.NextAttemptAtUtc, retryAt)
                .SetProperty(x => x.ProcessingStartedAtUtc, (DateTime?)null)
                .SetProperty(x => x.LastError, error),
                cancellationToken);

        logger.LogWarning(
            "Yonetici Push gonderilemedi. OutboxId={OutboxId}, Deneme={Attempt}",
            push.Id, push.AttemptCount);
    }
}
