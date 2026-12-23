using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Membership;

namespace NeyeIhtiyacVar.Api.Endpoints;

public static class MembershipPlanEndpoints
{
    public static IEndpointRouteBuilder MapMembershipPlanEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/membership-plans");

        group.MapGet("/", async (AppDbContext dbContext) =>
        {
            var plans = await dbContext.MembershipPlans
                .AsNoTracking()
                .Where(x => x.IsActive && x.Code == MembershipPlan.RegistrationCode)
                .OrderBy(x => x.SortOrder)
                .ToListAsync();

            var now = DateTime.UtcNow;

            var result = plans.Select(x =>
            {
                var pricing = MembershipPlanPricingService.Calculate(x, now);

                return new
                {
                    x.Id,
                    x.Code,
                    x.Name,
                    x.Description,
                    x.AnnualPrice,
                    pricing.EffectiveAnnualPrice,
                    pricing.IsCampaignActive,
                    pricing.CampaignName,
                    campaignDiscountPercent = pricing.DiscountPercent,
                    campaignDiscountAmount = pricing.DiscountAmount,
                    x.CampaignStartsAtUtc,
                    x.CampaignEndsAtUtc,
                    monthlyEquivalent = Math.Round(pricing.EffectiveAnnualPrice / 12m, 2),
                    x.ServiceLimit,
                    x.WorkLimit,
                    x.IsRecommended,
                    features = new
                    {
                        x.MapVisibility,
                        x.PhotoEnabled,
                        x.VideoEnabled,
                        x.FeaturedBadgeEnabled,
                        x.SearchPriorityEnabled,
                        x.AdvancedStatisticsEnabled,
                        x.CatalogCampaignEnabled,
                        x.PrioritySupportEnabled
                    }
                };
            }).ToList();

            return Results.Ok(result);
        });

        return app;
    }
}