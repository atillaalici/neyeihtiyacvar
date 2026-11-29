namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipRenewalService
{
    public sealed record RenewalCalculation(
        DateTime StartsAtUtc,
        DateTime ExpiresAtUtc,
        bool IsEarlyRenewal
    );

    public static RenewalCalculation Calculate(
        DateTime currentExpiresAtUtc,
        DateTime approvedAtUtc)
    {
        var isEarlyRenewal =
            currentExpiresAtUtc > approvedAtUtc;

        var startsAtUtc = isEarlyRenewal
            ? currentExpiresAtUtc
            : approvedAtUtc;

        return new RenewalCalculation(
            startsAtUtc,
            startsAtUtc.AddYears(1),
            isEarlyRenewal);
    }
}
