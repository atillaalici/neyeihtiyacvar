using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipPlanPricingService
{
    public sealed record PriceResult(
        decimal AnnualPrice,
        bool IsCampaignActive,
        string? CampaignName,
        decimal DiscountPercent,
        decimal DiscountAmount,
        decimal EffectiveAnnualPrice);

    public static PriceResult Calculate(
        MembershipPlan plan,
        DateTime nowUtc)
    {
        var campaignActive =
            plan.IsActive &&
            plan.CampaignEnabled &&
            !string.IsNullOrWhiteSpace(plan.CampaignName) &&
            plan.CampaignDiscountPercent > 0 &&
            plan.CampaignDiscountPercent <= 100 &&
            plan.CampaignStartsAtUtc.HasValue &&
            plan.CampaignEndsAtUtc.HasValue &&
            plan.CampaignStartsAtUtc.Value <= nowUtc &&
            plan.CampaignEndsAtUtc.Value > nowUtc;

        var discountPercent = campaignActive
            ? plan.CampaignDiscountPercent
            : 0m;

        var discountAmount = decimal.Round(
            plan.AnnualPrice * discountPercent / 100m,
            2,
            MidpointRounding.AwayFromZero);

        return new PriceResult(
            plan.AnnualPrice,
            campaignActive,
            campaignActive ? plan.CampaignName : null,
            discountPercent,
            discountAmount,
            plan.AnnualPrice - discountAmount);
    }
}
