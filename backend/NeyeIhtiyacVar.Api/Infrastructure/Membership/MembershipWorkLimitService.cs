namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipWorkLimitService
{
    public static int? GetLimit(
        string? planCode,
        int legacyServiceLimit = 0)
    {
        return planCode?.Trim().ToLowerInvariant() switch
        {
            "kobi" => 3,
            "avantaj" => 5,
            "profesyonel" => null,
            _ => legacyServiceLimit switch
            {
                5 => 5,
                12 => null,
                _ => 3
            }
        };
    }

    public static int? GetSnapshotLimit(
        string? snapshot,
        string? planCode,
        int legacyServiceLimit = 0)
    {
        if (!string.IsNullOrWhiteSpace(snapshot))
        {
            try
            {
                using var document = System.Text.Json.JsonDocument.Parse(snapshot);
                var root = document.RootElement;

                if (root.ValueKind == System.Text.Json.JsonValueKind.Object &&
                    root.TryGetProperty("WorkLimit", out var value))
                {
                    if (value.ValueKind == System.Text.Json.JsonValueKind.Null)
                        return null;

                    if (value.ValueKind == System.Text.Json.JsonValueKind.Number &&
                        value.TryGetInt32(out var limit) &&
                        limit > 0)
                        return limit;

                    return 0;
                }

                if (root.ValueKind != System.Text.Json.JsonValueKind.Object)
                    return 0;
            }
            catch (System.Text.Json.JsonException)
            {
                return 0;
            }
        }

        return GetLimit(planCode, legacyServiceLimit);
    }
}
