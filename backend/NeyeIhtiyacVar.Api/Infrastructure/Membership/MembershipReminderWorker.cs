using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public sealed class MembershipReminderWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<MembershipReminderWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("MembershipReminder:Enabled"))
            return;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await QueueRemindersAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Üyelik hatırlatma kuyruğu oluşturulamadı.");
            }

            await Task.Delay(
                TimeSpan.FromMinutes(15), stoppingToken);
        }
    }

    private async Task QueueRemindersAsync(
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;
        var limit = now.AddDays(15);

        var memberships = await MembershipReminderEligibility
            .EligibleMemberships(db, now)
            .AsNoTracking()
            .Where(m =>
                (m.ExpiresAtUtc ?? m.StartsAtUtc.AddYears(1)) <= limit)
            .Include(m => m.User)
            .Include(m => m.Provider)
            .ToListAsync(cancellationToken);

        var url = environment.IsDevelopment()
            ? "http://localhost:3000/panel/uyeligim"
            : "https://neyeihtiyacvar.com/panel/uyeligim";

        foreach (var membership in memberships)
        {
            var expiry = membership.ExpiresAtUtc
                ?? membership.StartsAtUtc.AddYears(1);

            var days = MembershipReminderEligibility
                .GetReminderDays(expiry, now);

            if (days is null)
                continue;

            var eventType = $"membership_reminder_{days.Value}";

            var exists = await db.EmailOutbox.AnyAsync(x =>
                x.ProviderMembershipId == membership.Id &&
                x.MembershipExpiresAtSnapshot == expiry &&
                x.EventType == eventType,
                cancellationToken);

            if (exists)
                continue;

            var expiryText = expiry.AddHours(3)
                .ToString("dd.MM.yyyy");

            db.EmailOutbox.Add(new EmailOutbox
            {
                EventType = eventType,
                ProviderMembershipId = membership.Id,
                MembershipExpiresAtSnapshot = expiry,
                RecipientUserId = membership.UserId,
                ToEmail = membership.User.Email.Trim(),
                RecipientName = membership.User.DisplayName,
                Subject = $"Üyeliğinizin bitmesine {days.Value} gün kaldı",
                Heading = "Üyeliğinizi yenilemeyi unutmayın!",
                Message =
                    $"{membership.Provider.BusinessName} işletmenizin " +
                    $"üyelik süresinin dolmasına {days.Value} gün kaldı.\n" +
                    $"Üyelik bitiş tarihi: {expiryText}\n" +
                    "Dijital vitrininizin yayında kalması ve yeni iş " +
                    "fırsatlarından yararlanmaya devam etmek için " +
                    "üyeliğinizi yenileyebilirsiniz.\n" +
                    $"Üyelik işlemleriniz: {url}"
            });

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is Npgsql.PostgresException pg &&
                      pg.SqlState == "23505")
            {
                db.ChangeTracker.Clear();
            }
        }
    }
}
