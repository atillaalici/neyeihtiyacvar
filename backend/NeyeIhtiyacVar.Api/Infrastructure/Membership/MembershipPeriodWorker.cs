using Microsoft.EntityFrameworkCore;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public sealed class MembershipPeriodWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<MembershipPeriodWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("MembershipPeriod:Enabled"))
            return;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ApplyDuePeriodsAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Üyelik dönem geçişi başarısız.");
            }

            await Task.Delay(
                TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private async Task ApplyDuePeriodsAsync(
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;

        var ids = await db.ProviderMembershipPeriods
            .AsNoTracking()
            .Where(x =>
                x.AppliedAtUtc == null &&
                x.StartsAtUtc <= now &&
                x.ProviderMembership.IsActive)
            .OrderBy(x => x.StartsAtUtc)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        foreach (var id in ids)
        {
            db.ChangeTracker.Clear();

            await using var transaction =
                await db.Database.BeginTransactionAsync(
                    cancellationToken);

            var candidate = await db.ProviderMembershipPeriods
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id,
                    cancellationToken);

            if (candidate is null)
                continue;

            var memberships = await db.ProviderMemberships
                .FromSqlInterpolated($@"SELECT * FROM ""ProviderMemberships""
                    WHERE ""Id"" = {candidate.ProviderMembershipId}
                    FOR UPDATE")
                .ToListAsync(cancellationToken);

            var membership = memberships.FirstOrDefault();

            if (membership is null || !membership.IsActive)
                continue;

            var periods = await db.ProviderMembershipPeriods
                .FromSqlInterpolated($@"SELECT * FROM ""ProviderMembershipPeriods""
                    WHERE ""Id"" = {id} FOR UPDATE")
                .ToListAsync(cancellationToken);

            var period = periods.FirstOrDefault();

            if (period is null ||
                period.AppliedAtUtc != null ||
                period.StartsAtUtc > now)
                continue;

            var currentExpiry = membership.ExpiresAtUtc
                ?? membership.StartsAtUtc.AddYears(1);

            if (currentExpiry != period.StartsAtUtc)
            {
                logger.LogWarning(
                    "Üyelik dönem uyuşmazlığı: {MembershipId}",
                    membership.Id);
                continue;
            }

            membership.PlanId = period.PlanId;
            membership.StartsAtUtc = period.StartsAtUtc;
            membership.ExpiresAtUtc = period.ExpiresAtUtc;
            membership.AnnualPriceSnapshot = period.AnnualPriceSnapshot;
            membership.ServiceLimitSnapshot = period.ServiceLimitSnapshot;
            membership.FeaturesSnapshotJson = period.FeaturesSnapshotJson;
            membership.IsAdminGranted = false;
            membership.EndedAtUtc = null;
            membership.UpdatedAtUtc = now;

            period.AppliedAtUtc = now;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation(
                "Yeni üyelik dönemi uygulandı: {MembershipId}",
                membership.Id);
        }
    }
}
