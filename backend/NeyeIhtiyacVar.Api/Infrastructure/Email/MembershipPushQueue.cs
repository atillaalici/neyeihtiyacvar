using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using System.Globalization;
using System.Text.Json;

namespace NeyeIhtiyacVar.Api.Infrastructure.Email;

public static class MembershipPushQueue
{
    public static async Task EnqueuePaymentReportedAsync(
        AppDbContext db,
        MembershipOrder order,
        CancellationToken cancellationToken = default)
    {
        var recipients = await (
            from subscription in db.AdminPushSubscriptions.AsNoTracking()
            join user in db.Users.AsNoTracking()
                on subscription.UserId equals user.Id
            where user.IsActive &&
                  user.DeletedAtUtc == null &&
                  (user.IsAdmin || user.Role == UserRole.Admin) &&
                  user.ReceiveApplicationPushNotifications
            select new
            {
                subscription.Id,
                subscription.UserId
            }
        ).ToListAsync(cancellationToken);

        if (recipients.Count == 0)
            return;

        var existingIds = await db.AdminApplicationPushOutbox
            .AsNoTracking()
            .Where(x =>
                x.MembershipOrderId == order.Id &&
                x.EventType == "payment_reported")
            .Select(x => x.PushSubscriptionId)
            .ToListAsync(cancellationToken);

        var existing = existingIds.ToHashSet();
        var businessName = "İşletme";

        if (!string.IsNullOrWhiteSpace(order.BankAccountSnapshotJson))
        {
            using var snapshot =
                JsonDocument.Parse(order.BankAccountSnapshotJson);

            foreach (var property in snapshot.RootElement.EnumerateObject())
            {
                if (property.Name.Equals(
                        "Description",
                        StringComparison.OrdinalIgnoreCase) &&
                    property.Value.ValueKind == JsonValueKind.String)
                {
                    businessName =
                        property.Value.GetString() ?? businessName;
                    break;
                }
            }
        }

        var isUpgrade = order.OrderType == "upgrade";

        var previousPlanName = isUpgrade
            ? await db.MembershipPlans.AsNoTracking()
                .Where(x => x.Id == order.PreviousPlanId)
                .Select(x => x.Name)
                .FirstOrDefaultAsync()
            : null;

        var amount = order.FinalAmount.ToString(
            "N2", CultureInfo.GetCultureInfo("tr-TR"));

        var now = DateTime.UtcNow;

        foreach (var recipient in recipients)
        {
            if (existing.Contains(recipient.Id))
                continue;

            db.AdminApplicationPushOutbox.Add(
                new AdminApplicationPushOutbox
                {
                    EventType = "payment_reported",
                    MembershipOrderId = order.Id,
                    RecipientUserId = recipient.UserId,
                    PushSubscriptionId = recipient.Id,
                    Title = isUpgrade
                        ? "Paket Yükseltme ve Ödeme Bildirimi"
                        : "Yeni İşletme ve Ödeme Bildirimi",
                    Message =
                        (isUpgrade
                            ? $"{businessName} - {previousPlanName ?? "Mevcut paket"} → {order.PlanNameSnapshot}\n"
                            : $"{businessName} - {order.PlanNameSnapshot} Paket\n") +
                        $"{amount} TL Havale/EFT bildirimi alındı. " +
                        "Banka onayı bekleniyor.",
                    ActionUrl = "/admin/muhasebe",
                    Status = "Pending",
                    CreatedAtUtc = now,
                    NextAttemptAtUtc = now
                });
        }
    }
}
