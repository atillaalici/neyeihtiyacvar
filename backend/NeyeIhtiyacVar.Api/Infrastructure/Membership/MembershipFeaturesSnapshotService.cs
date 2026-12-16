using System.Text.Json;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipFeaturesSnapshotService
{
    public static bool IsValid(string? snapshot)
    {
        if (string.IsNullOrWhiteSpace(snapshot))
            return false;

        try
        {
            using var document = JsonDocument.Parse(snapshot);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return false;

            string[] keys =
            [
                "MapVisibility",
                "PhotoEnabled",
                "VideoEnabled",
                "FeaturedBadgeEnabled",
                "SearchPriorityEnabled",
                "AdvancedStatisticsEnabled",
                "CatalogCampaignEnabled",
                "PrioritySupportEnabled"
            ];

            foreach (var key in keys)
            {
                if (!root.TryGetProperty(key, out var value) ||
                    (value.ValueKind != JsonValueKind.True &&
                     value.ValueKind != JsonValueKind.False))
                    return false;
            }

            if (root.TryGetProperty("WorkLimit", out var workLimit) &&
                workLimit.ValueKind != JsonValueKind.Null &&
                (workLimit.ValueKind != JsonValueKind.Number ||
                 !workLimit.TryGetInt32(out var limit) ||
                 limit <= 0))
                return false;

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static string Create(MembershipPlan plan)
    {
        return JsonSerializer.Serialize(new
        {
            plan.WorkLimit,
            plan.MapVisibility,
            plan.PhotoEnabled,
            plan.VideoEnabled,
            plan.FeaturedBadgeEnabled,
            plan.SearchPriorityEnabled,
            plan.AdvancedStatisticsEnabled,
            plan.CatalogCampaignEnabled,
            plan.PrioritySupportEnabled
        });
    }
}
