using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipEligibility
{
    public static IQueryable<Provider> WithValidMembership(
        this IQueryable<Provider> query,
        AppDbContext db)
    {
        var now = DateTime.UtcNow;

        return query.Where(provider =>
            !db.Set<ProviderMembership>().Any(m =>
                m.ProviderId == provider.Id)
            ||
            db.Set<ProviderMembership>().Any(m =>
                m.ProviderId == provider.Id &&
                m.IsActive &&
                m.StartsAtUtc <= now &&
                (
                    (m.ExpiresAtUtc ?? m.StartsAtUtc.AddYears(1)) > now
                    ||
                    db.ProviderMembershipPeriods.Any(period =>
                        period.ProviderMembershipId == m.Id &&
                        period.AppliedAtUtc == null &&
                        period.StartsAtUtc ==
                            (m.ExpiresAtUtc ?? m.StartsAtUtc.AddYears(1)) &&
                        period.StartsAtUtc <= now &&
                        period.ExpiresAtUtc > now)
                )));
    }
}
