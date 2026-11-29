using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;

namespace NeyeIhtiyacVar.Api.Endpoints;

internal static class PromotionConsumptionService
{
    internal static async Task<IResult?> ConsumeAsync(
        AppDbContext db,
        MembershipOrder order,
        string? userDisplayName,
        string? userEmail)
    {
        if (string.IsNullOrWhiteSpace(order.PromotionCode))
            return null;

        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Promosyon tuketimi icin transaction zorunludur.");

        var promo = await PromotionReservationService.LockAsync(
            db, order.PromotionCode);

        if (promo is null ||
            promo.UsedCount > 0 ||
            promo.UsedAtUtc.HasValue ||
            await db.PromotionUsages.AnyAsync(
                x => x.PromotionCodeId == promo.Id))
            return Results.Conflict(new
            {
                message = "Promosyon kodu bulunamadı veya daha önce kullanılmış."
            });

        if (order.Status != "pending" ||
            order.PaymentStatus != "reported" ||
            string.IsNullOrWhiteSpace(order.PlanCodeSnapshot) ||
            order.DiscountAmount < 0m ||
            order.FinalAmount <= 0m ||
            order.OriginalAmount - order.DiscountAmount != order.FinalAmount)
            return Results.Conflict(new
            {
                message = "Promosyon sipariş bilgileri doğrulanamadı."
            });

        var calculation = PromotionPricingService.Calculate(
            order.OriginalAmount,
            promo.DiscountType,
            promo.DiscountValue);

        if (calculation.DiscountAmount != order.DiscountAmount ||
            calculation.FinalPrice != order.FinalAmount)
            return Results.Conflict(new
            {
                message = "Promosyon indirim tutarı doğrulanamadı."
            });

        Guid? organizationId = null;

        if (promo.CampaignId.HasValue)
        {
            organizationId = await db.PromotionCampaigns
                .AsNoTracking()
                .Where(x => x.Id == promo.CampaignId.Value)
                .Select(x => (Guid?)x.OrganizationId)
                .FirstOrDefaultAsync();
        }

        var now = DateTime.UtcNow;

        promo.UsedCount = 1;
        promo.UsedAtUtc = now;
        promo.UsedByUserId = order.UserId;
        promo.IsActive = false;
        promo.UpdatedAtUtc = now;

        db.PromotionUsages.Add(new PromotionUsage
        {
            PromotionCodeId = promo.Id,
            CampaignId = promo.CampaignId,
            OrganizationId = organizationId,
            UserId = order.UserId,
            UserDisplayName = userDisplayName,
            UserEmail = userEmail,
            PlanCode = order.PlanCodeSnapshot!,
            OriginalPrice = order.OriginalAmount,
            DiscountAmount = order.DiscountAmount,
            FinalPrice = order.FinalAmount,
            PaymentStatus = "payment_succeeded",
            UsedAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        return null;
    }
}
