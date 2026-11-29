using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipPaymentHistoryService
{
    public static async Task<decimal?> GetPaidAnnualPriceAsync(
        AppDbContext db,
        ProviderMembership membership,
        CancellationToken cancellationToken = default)
    {
        if (membership.PlanId is null)
            return null;

        var expiresAt = membership.ExpiresAtUtc
            ?? membership.StartsAtUtc.AddYears(1);

        var upgrade = await db.MembershipOrders
            .AsNoTracking()
            .Where(x =>
                x.UpgradeMembershipId == membership.Id &&
                x.UserId == membership.UserId &&
                x.ProviderId == membership.ProviderId &&
                x.PlanId == membership.PlanId &&
                x.OrderType == "upgrade" &&
                x.Status == "completed" &&
                x.PaymentStatus == "paid" &&
                x.TargetAnnualPriceSnapshot > 0 &&
                (
                    (x.UpgradeStartsNewPeriod == true &&
                     x.CompletedAtUtc == membership.StartsAtUtc &&
                     expiresAt == membership.StartsAtUtc.AddYears(1))
                    ||
                    (x.UpgradeStartsNewPeriod == false &&
                     x.MembershipStartsAtSnapshot == membership.StartsAtUtc &&
                     x.MembershipExpiresAtSnapshot == expiresAt)
                ))
            .OrderByDescending(x => x.CompletedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (upgrade is not null)
            return upgrade.TargetAnnualPriceSnapshot;

        var renewal = await db.ProviderMembershipPeriods
            .AsNoTracking()
            .Where(x =>
                x.ProviderMembershipId == membership.Id &&
                x.PlanId == membership.PlanId &&
                x.StartsAtUtc == membership.StartsAtUtc &&
                x.ExpiresAtUtc == expiresAt &&
                x.AppliedAtUtc != null &&
                x.MembershipOrder.UserId == membership.UserId &&
                x.MembershipOrder.ProviderId == membership.ProviderId &&
                x.MembershipOrder.OrderType == "renewal" &&
                x.MembershipOrder.Status == "completed" &&
                x.MembershipOrder.PaymentStatus == "paid")
            .FirstOrDefaultAsync(cancellationToken);

        if (renewal is not null)
            return await MembershipFuturePeriodService.GetUpgradePriceAsync(
                db, renewal, cancellationToken);

        var initialOrder = await db.MembershipOrders
            .AsNoTracking()
            .Where(x =>
                x.UserId == membership.UserId &&
                x.ProviderId == membership.ProviderId &&
                x.PlanId == membership.PlanId &&
                x.OrderType == "initial" &&
                x.Status == "completed" &&
                x.PaymentStatus == "paid" &&
                x.CompletedAtUtc == membership.StartsAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (initialOrder is not null)
            return initialOrder.FinalAmount;

        var planCode = await db.MembershipPlans
            .Where(x => x.Id == membership.PlanId)
            .Select(x => x.Code)
            .FirstOrDefaultAsync(cancellationToken);

        var freeMembership = await db.Set<PromotionUsage>()
            .AsNoTracking()
            .AnyAsync(x =>
                x.UserId == membership.UserId &&
                x.PlanCode == planCode &&
                x.PaymentStatus == "free_completed" &&
                x.FinalPrice == 0 &&
                x.UsedAtUtc == membership.StartsAtUtc,
                cancellationToken);

        if (freeMembership)
            return 0m;

        if (membership.IsAdminGranted)
            return membership.AnnualPriceSnapshot;

        return null;
    }
}
