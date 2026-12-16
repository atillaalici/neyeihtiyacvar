namespace NeyeIhtiyacVar.Api.Endpoints;

public sealed record SaveMembershipPlanRequest(
    string Name,
    string Description,
    decimal AnnualPrice,
    int ServiceLimit,
    [property: System.Text.Json.Serialization.JsonRequired] int? WorkLimit,
    bool IsRecommended,
    bool IsActive,
    bool CampaignEnabled,
    string? CampaignName,
    decimal CampaignDiscountPercent,
    DateTime? CampaignStartsAtUtc,
    DateTime? CampaignEndsAtUtc,
    bool MapVisibility,
    bool PhotoEnabled,
    bool VideoEnabled,
    bool FeaturedBadgeEnabled,
    bool SearchPriorityEnabled,
    bool AdvancedStatisticsEnabled,
    bool CatalogCampaignEnabled,
    bool PrioritySupportEnabled,
    DateTime ExpectedUpdatedAtUtc
);
