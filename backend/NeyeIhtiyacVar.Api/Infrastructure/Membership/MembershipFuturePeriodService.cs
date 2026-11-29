using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipFuturePeriodService
{
    public static async Task<ProviderMembershipPeriod?> GetAsync(
        AppDbContext db,
        ProviderMembership membership,
        CancellationToken cancellationToken = default)
    {
        var expiresAt = membership.ExpiresAtUtc
            ?? membership.StartsAtUtc.AddYears(1);

        return await db.ProviderMembershipPeriods
            .AsNoTracking()
            .Include(x => x.Plan)
            .Where(x =>
                x.ProviderMembershipId == membership.Id &&
                x.AppliedAtUtc == null &&
                x.StartsAtUtc == expiresAt &&
                x.MembershipOrder.UserId == membership.UserId &&
                x.MembershipOrder.ProviderId == membership.ProviderId &&
                x.MembershipOrder.OrderType == "renewal" &&
                x.MembershipOrder.Status == "completed" &&
                x.MembershipOrder.PaymentStatus == "paid")
            .SingleOrDefaultAsync(cancellationToken);
    }

    public static async Task<decimal> GetUpgradePriceAsync(
        AppDbContext db,
        ProviderMembershipPeriod period,
        CancellationToken cancellationToken = default)
    {
        var upgradedPrice = await db.MembershipOrders
            .AsNoTracking()
            .Where(x =>
                x.UpgradeFuturePeriodId == period.Id &&
                x.UpgradeMembershipId == period.ProviderMembershipId &&
                x.PlanId == period.PlanId &&
                x.OrderType == "upgrade" &&
                x.Status == "completed" &&
                x.PaymentStatus == "paid")
            .OrderByDescending(x => x.CompletedAtUtc)
            .Select(x => x.TargetAnnualPriceSnapshot)
            .FirstOrDefaultAsync(cancellationToken);

        return upgradedPrice ?? period.PaidAmount;
    }
}
