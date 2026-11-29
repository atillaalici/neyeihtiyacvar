using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipReminderEligibility
{
    public static IQueryable<ProviderMembership> EligibleMemberships(
        AppDbContext db,
        DateTime now)
    {
        return db.ProviderMemberships.Where(m =>
            m.IsActive &&
            m.StartsAtUtc <= now &&
            (m.ExpiresAtUtc ?? m.StartsAtUtc.AddYears(1)) > now &&
            m.Provider.IsActive &&
            !m.Provider.ModerationTerminated &&
            m.Provider.OwnerUserId == m.UserId &&
            m.User.IsActive &&
            m.User.DeletedAtUtc == null &&
            m.User.Role == UserRole.Provider &&
            m.User.EmailVerifiedAtUtc != null &&
            m.User.Email != "" &&
            !db.ProviderMembershipPeriods.Any(d =>
                d.ProviderMembershipId == m.Id &&
                d.AppliedAtUtc == null &&
                d.StartsAtUtc ==
                    (m.ExpiresAtUtc ?? m.StartsAtUtc.AddYears(1)) &&
                d.MembershipOrder.OrderType == "renewal" &&
                d.MembershipOrder.Status == "completed" &&
                d.MembershipOrder.PaymentStatus == "paid"));
    }

    public static int? GetReminderDays(
        DateTime expiresAtUtc,
        DateTime now)
    {
        var days = Math.Ceiling(
            (expiresAtUtc - now).TotalDays);

        return days is 15 or 7 or 1
            ? (int)days
            : null;
    }
}
