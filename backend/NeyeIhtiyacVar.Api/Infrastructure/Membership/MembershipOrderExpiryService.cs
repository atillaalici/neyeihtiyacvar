using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipOrderExpiryService
{
    public static IQueryable<MembershipOrder> EligibleOrders(
        AppDbContext db, DateTime now)
    {
        return db.MembershipOrders.Where(x =>
            x.Status == "pending" &&
            x.PaymentProvider == "bank_transfer" &&
            (x.PaymentStatus == "not_started" ||
             x.PaymentStatus == "awaiting_transfer") &&
            x.PaymentReportedAtUtc == null &&
            x.PaymentReference == null &&
            x.PaymentReviewedAtUtc == null &&
            x.PaymentReviewedByUserId == null &&
            x.PaidAtUtc == null &&
            x.CompletedAtUtc == null &&
            x.ExpiresAtUtc != null &&
            x.ExpiresAtUtc <= now);
    }

    public static async Task<bool> ExpireAsync(
        AppDbContext db,
        Guid orderId,
        DateTime now,
        CancellationToken cancellationToken = default)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Siparis iptali transaction gerektirir.");

        var updated = await EligibleOrders(db, now)
            .Where(x => x.Id == orderId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, "expired")
                .SetProperty(x => x.UpdatedAtUtc, now),
                cancellationToken);

        if (updated == 0)
            return false;

        var order = await db.MembershipOrders
            .AsNoTracking()
            .Include(x => x.User)
            .SingleAsync(x => x.Id == orderId,
                cancellationToken);

        var user = order.User;

        if (!user.IsActive ||
            user.DeletedAtUtc != null ||
            user.EmailVerifiedAtUtc == null ||
            string.IsNullOrWhiteSpace(user.Email))
            return true;

        const string eventType = "membership_order_expired";

        var exists = await db.EmailOutbox.AnyAsync(x =>
            x.MembershipOrderId == order.Id &&
            x.RecipientUserId == user.Id &&
            x.EventType == eventType,
            cancellationToken);

        if (!exists)
        {
            db.EmailOutbox.Add(new EmailOutbox
            {
                EventType = eventType,
                MembershipOrderId = order.Id,
                RecipientUserId = user.Id,
                ToEmail = user.Email.Trim(),
                RecipientName = user.DisplayName,
                Subject = "Üyelik Siparişinizin Ödeme Süresi Doldu",
                Heading = "Üyelik siparişiniz iptal edildi",
                Message =
                    "Üyelik siparişinize ait ödeme süresi dolmuştur.\n" +
                    "Belirlenen süre içerisinde ödeme bildiriminiz " +
                    "alınmadığından siparişiniz otomatik olarak " +
                    "iptal edilmiştir.\n" +
                    "Dilediğiniz zaman yeniden üyelik siparişi " +
                    "oluşturabilirsiniz.\n" +
                    "Ödeme yaptıysanız ancak bildirim işlemini " +
                    "tamamlayamadıysanız destek ekibimizle " +
                    "iletişime geçebilirsiniz.\n" +
                    "İlginiz için teşekkür ederiz.\n" +
                    "Saygılarımızla, Neye İhtiyaç Var Ekibi"
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}
