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
}
