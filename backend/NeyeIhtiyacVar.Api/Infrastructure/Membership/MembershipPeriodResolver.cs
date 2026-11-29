using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipPeriodResolver
{
    public static async Task<ProviderMembership?> ResolveAsync(
        AppDbContext db,
        ProviderMembership? membership,
        DateTime now,
        bool includeExpired = false,
        CancellationToken cancellationToken = default)
    {
        if (membership is null ||
            !membership.IsActive ||
            membership.StartsAtUtc > now)
            return null;

        var expiresAt = membership.ExpiresAtUtc
            ?? membership.StartsAtUtc.AddYears(1);

        if (expiresAt > now)
            return membership;

        var period = await db.ProviderMembershipPeriods
            .AsNoTracking()
            .Include(x => x.Plan)
            .FirstOrDefaultAsync(x =>
                x.ProviderMembershipId == membership.Id &&
                x.AppliedAtUtc == null &&
                x.StartsAtUtc == expiresAt &&
                x.StartsAtUtc <= now &&
                x.ExpiresAtUtc > now,
                cancellationToken);

        if (period is null)
            return includeExpired ? membership : null;

        return new ProviderMembership
        {
            Id = membership.Id,
            ProviderId = membership.ProviderId,
            UserId = membership.UserId,
            PlanId = period.PlanId,
            Plan = period.Plan,
            AnnualPriceSnapshot = period.AnnualPriceSnapshot,
            ServiceLimitSnapshot = period.ServiceLimitSnapshot,
            FeaturesSnapshotJson = period.FeaturesSnapshotJson,
            StartsAtUtc = period.StartsAtUtc,
            ExpiresAtUtc = period.ExpiresAtUtc,
            IsActive = membership.IsActive,
            IsAdminGranted = false,
            CreatedAtUtc = membership.CreatedAtUtc,
            UpdatedAtUtc = membership.UpdatedAtUtc
        };
    }
}
