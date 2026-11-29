using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using System.Text.Json;

namespace NeyeIhtiyacVar.Api.Infrastructure.Email;

public static class MembershipEmailQueue
{
    public static async Task EnqueuePaymentReportedAsync(
        AppDbContext db,
        MembershipOrder order,
        IHostEnvironment environment)
    {
        var recipients = await db.Users
            .AsNoTracking()
            .Where(x => x.IsActive &&
                        x.DeletedAtUtc == null &&
                        (x.IsAdmin || x.Role == UserRole.Admin) &&
                        x.ReceiveApplicationEmailNotifications &&
                        x.Email != "")
            .ToListAsync();

        var existing = await db.EmailOutbox
            .Where(x => x.MembershipOrderId == order.Id &&
                        x.EventType == "payment_reported")
            .Select(x => x.RecipientUserId)
            .ToListAsync();

        var businessName = "İşletme";

        if (!string.IsNullOrWhiteSpace(order.BankAccountSnapshotJson))
        {
            using var snapshot = JsonDocument.Parse(
                order.BankAccountSnapshotJson);

            foreach (var property in snapshot.RootElement.EnumerateObject())
            {
                if (property.Name.Equals(
                    "Description", StringComparison.OrdinalIgnoreCase) &&
                    property.Value.ValueKind == JsonValueKind.String)
                {
                    businessName = property.Value.GetString() ?? businessName;
                    break;
                }
            }
        }

        var url = environment.IsDevelopment()
            ? "http://localhost:3000/admin/muhasebe"
            : "https://neyeihtiyacvar.com/admin/muhasebe";

        var isUpgrade = order.OrderType == "upgrade";
        var isRenewal = order.OrderType == "renewal";

        var previousPlanName = isUpgrade
            ? await db.MembershipPlans.AsNoTracking()
                .Where(x => x.Id == order.PreviousPlanId)
                .Select(x => x.Name)
                .FirstOrDefaultAsync()
            : null;

        var amount = order.FinalAmount.ToString(
            "N2", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));

        foreach (var recipient in recipients)
        {
            if (existing.Contains(recipient.Id))
                continue;

            db.EmailOutbox.Add(new EmailOutbox
            {
                EventType = "payment_reported",
                MembershipOrderId = order.Id,
                RecipientUserId = recipient.Id,
                ToEmail = recipient.Email.Trim(),
                RecipientName = recipient.DisplayName,
                Subject = isUpgrade
                    ? "Paket Yükseltme ve Ödeme Bildirimi"
                    : isRenewal
                        ? "Üyelik Yenileme ve Ödeme Bildirimi"
                        : "Yeni İşletme Başvurusu ve Ödeme Bildirimi",
                Heading = isUpgrade
                    ? "Yeni paket yükseltme bildirimi"
                    : isRenewal
                        ? "Yeni üyelik yenileme bildirimi"
                        : "Yeni ödeme bildirimi",
                Message =
                    (isUpgrade
                        ? $"{businessName} işletmesi paket yükseltme ödeme bildirimi gönderdi.\n" +
                          $"Mevcut paket: {previousPlanName ?? "Belirtilmemiş"}\n" +
                          $"Yeni paket: {order.PlanNameSnapshot}\n"
                        : (isRenewal
                            ? $"{businessName} işletmesi üyelik yenileme ödeme bildirimi gönderdi.\n"
                            : $"{businessName} işletmesi ödeme bildirimi gönderdi.\n") +
                          $"Üyelik paketi: {order.PlanNameSnapshot}\n") +
                    $"Ödeme tutarı: {amount} TL\n" +
                    "Ödeme yöntemi: Havale / EFT\n" +
                    "Ödeme durumu: Banka onayı bekleniyor.\n" +
                    $"Ödeme işlemini inceleyin: {url}"
            });
        }
    }

    public static async Task EnqueueWelcomeAsync(
        AppDbContext db,
        Provider provider,
        IHostEnvironment environment)
    {
        if (provider.OwnerUserId is null)
            return;

        var exists = await db.EmailOutbox.AnyAsync(x =>
            x.ProviderId == provider.Id &&
            x.EventType == "provider_welcome");

        if (exists)
            return;

        var owner = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == provider.OwnerUserId.Value &&
                x.IsActive &&
                x.DeletedAtUtc == null &&
                x.EmailVerifiedAtUtc != null &&
                x.Email != "");

        if (owner is null)
            return;

        var url = environment.IsDevelopment()
            ? "http://localhost:3000/panel"
            : "https://neyeihtiyacvar.com/panel";

        db.EmailOutbox.Add(new EmailOutbox
        {
            EventType = "provider_welcome",
            ProviderId = provider.Id,
            RecipientUserId = owner.Id,
            ToEmail = owner.Email.Trim(),
            RecipientName = owner.DisplayName,
            Subject = "Tebrikler! İşletmeniz Yayında",
            Heading = "Neye İhtiyaç Var ailesine hoş geldiniz!",
            Message =
                $"{provider.BusinessName} işletmeniz onaylanmış ve " +
                "platformumuzda yayınlanmaya başlamıştır.\n" +
                "Dijital vitrininiz artık müşterilerinizle buluşmaya hazır.\n" +
                "İşletmenize bol kazançlar, bereketli işler ve " +
                "başarılarla dolu bir gelecek diliyoruz.\n" +
                $"İşletme hesabınıza gidin: {url}\n" +
                "Saygılarımızla, Neye İhtiyaç Var Ekibi"
        });
    }
}
