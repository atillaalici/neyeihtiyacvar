using System.Security.Claims;
using System.Text.Json;
using NeyeIhtiyacVar.Api.Domain;
using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Membership;

namespace NeyeIhtiyacVar.Api.Endpoints;

public static class MembershipUpgradeEndpoints
{
    public static IEndpointRouteBuilder MapMembershipUpgradeEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/membership-upgrades")
            .RequireAuthorization();

        group.MapGet("/options", GetOptionsAsync);
        group.MapPost("/validate-promotion", ValidatePromotionAsync);
        group.MapPost("/orders", CreateUpgradeOrderAsync);

        return app;
    }


    private sealed record ValidateUpgradePromotionRequest(
        Guid TargetPlanId,
        string Code);

    private static async Task<IResult> ValidatePromotionAsync(
        ValidateUpgradePromotionRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(
            principal.FindFirstValue(ClaimTypes.NameIdentifier),
            out var userId))
            return Results.Unauthorized();

        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == userId && x.IsActive,
                cancellationToken);

        if (user is null)
            return Results.Unauthorized();

        if (user.EmailVerifiedAtUtc is null)
            return Results.BadRequest(new
            {
                message = "Önce e-posta adresinizi doğrulayınız."
            });

        var now = DateTime.UtcNow;

        var membership = await db.ProviderMemberships
            .AsNoTracking()
            .Include(x => x.Plan)
            .Include(x => x.Provider)
            .FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.Provider.OwnerUserId == userId &&
                x.Provider.IsActive &&
                x.IsActive &&
                x.StartsAtUtc <= now &&
                (x.ExpiresAtUtc ?? x.StartsAtUtc.AddYears(1)) > now,
                cancellationToken);

        if (membership is null || membership.Plan is null)
            return Results.NotFound(new
            {
                message = "Aktif üyelik bulunamadı."
            });

        if (await db.MembershipOrders.AsNoTracking()
            .AnyAsync(x => x.UserId == userId &&
                x.Status == "pending", cancellationToken))
            return Results.Conflict(new
            {
                message = "Ödeme bekleyen siparişiniz zaten var."
            });

        var plan = await db.MembershipPlans.AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == request.TargetPlanId &&
                x.IsActive &&
                x.SortOrder > membership.Plan.SortOrder &&
                x.AnnualPrice > 0,
                cancellationToken);

        if (plan is null)
            return Results.BadRequest(new
            {
                message = "Geçerli bir üst paket seçiniz."
            });

        var pricing = MembershipPlanPricingService.Calculate(plan, now);

        var paidAnnualPrice =
            await MembershipPaymentHistoryService.GetPaidAnnualPriceAsync(
                db, membership, cancellationToken);

        var futurePeriod =
            await MembershipFuturePeriodService.GetAsync(
                db, membership, cancellationToken);

        var futureUpgradePrice = futurePeriod is null
            ? (decimal?)null
            : await MembershipFuturePeriodService.GetUpgradePriceAsync(
                db, futurePeriod, cancellationToken);

        if (paidAnnualPrice is null ||
            pricing.EffectiveAnnualPrice <= paidAnnualPrice.Value)
            return Results.Conflict(new
            {
                message = "Üyelik ödeme geçmişi veya paket fiyatı doğrulanamadı."
            });

        var calculation = MembershipUpgradeService.Calculate(
            paidAnnualPrice.Value,
            pricing.EffectiveAnnualPrice,
            membership.StartsAtUtc,
            membership.ExpiresAtUtc ?? membership.StartsAtUtc.AddYears(1),
            now,
            preserveCurrentPeriod: futurePeriod is not null);

        var futurePayableAmount = futurePeriod is null
            ? 0m
            : MembershipUpgradeService.CalculateFuturePayableAmount(
                futureUpgradePrice!.Value,
                pricing.EffectiveAnnualPrice);

        var totalPayableAmount =
            calculation.PayableAmount + futurePayableAmount;

        var result =
            await PromotionPricingService.ValidateAndCalculateAsync(
                request.Code,
                plan.Code,
                db,
                originalAmount: totalPayableAmount);

        if (result.ErrorResult is not null)
            return result.ErrorResult;

        if (result.FinalPrice <= 0m)
            return Results.BadRequest(new
            {
                message = "Yükseltme bedeli sıfır olan promosyonlar henüz desteklenmiyor."
            });

        return Results.Ok(new
        {
            valid = true,
            code = result.Promo!.Code,
            description = result.Promo.Description,
            discountType = result.Promo.DiscountType,
            discountValue = result.Promo.DiscountValue,
            planCode = plan.Code,
            originalPrice = totalPayableAmount,
            discountAmount = result.DiscountAmount,
            finalPrice = result.FinalPrice,
            expiresAtUtc = result.Promo.ExpiresAtUtc,
            currency = "TRY"
        });
    }

    private sealed record CreateUpgradeOrderRequest(
        Guid MembershipId,
        Guid PreviousPlanId,
        Guid TargetPlanId,
        DateTime MembershipStartsAtUtc,
        DateTime MembershipExpiresAtUtc,
        decimal ExpectedAmount,
        bool LegalAccepted,
        string? PromotionCode = null);

    private static async Task<IResult> CreateUpgradeOrderAsync(
        CreateUpgradeOrderRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(
            principal.FindFirstValue(ClaimTypes.NameIdentifier),
            out var userId))
            return Results.Unauthorized();

        if (!request.LegalAccepted)
            return Results.BadRequest(new
            {
                message = "Üyelik sözleşmesini kabul etmelisiniz."
            });

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var users = await db.Users
            .FromSqlInterpolated($@"SELECT * FROM ""Users""
                WHERE ""Id"" = {userId}
                AND ""IsActive"" = TRUE FOR UPDATE")
            .ToListAsync(cancellationToken);

        var user = users.FirstOrDefault();

        if (user is null)
            return Results.Unauthorized();

        if (user.EmailVerifiedAtUtc is null)
            return Results.BadRequest(new
            {
                message = "Önce e-posta adresinizi doğrulayınız."
            });

        var now = DateTime.UtcNow;

        var membership = await db.ProviderMemberships
            .AsNoTracking()
            .Include(x => x.Plan)
            .Include(x => x.Provider)
            .FirstOrDefaultAsync(x =>
                x.Id == request.MembershipId &&
                x.UserId == userId &&
                x.Provider.OwnerUserId == userId &&
                x.Provider.IsActive &&
                x.IsActive &&
                x.StartsAtUtc <= now &&
                (x.ExpiresAtUtc ?? x.StartsAtUtc.AddYears(1)) > now,
                cancellationToken);

        if (membership is null || membership.Plan is null)
            return Results.NotFound(new
            {
                message = "Aktif üyelik bulunamadı."
            });

        var expiresAt = membership.ExpiresAtUtc
            ?? membership.StartsAtUtc.AddYears(1);

        if (membership.PlanId != request.PreviousPlanId ||
            membership.StartsAtUtc != request.MembershipStartsAtUtc ||
            expiresAt != request.MembershipExpiresAtUtc)
            return Results.Conflict(new
            {
                message = "Üyelik bilgileriniz değişti. Sayfayı yenileyiniz."
            });

        if (await db.MembershipOrders.AsNoTracking()
            .AnyAsync(x => x.UserId == userId &&
                x.Status == "pending", cancellationToken))
            return Results.Conflict(new
            {
                message = "Ödeme bekleyen siparişiniz zaten var."
            });

        var plan = await db.MembershipPlans.AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == request.TargetPlanId &&
                x.IsActive &&
                x.SortOrder > membership.Plan.SortOrder &&
                x.AnnualPrice > 0,
                cancellationToken);

        if (plan is null)
            return Results.BadRequest(new
            {
                message = "Geçerli bir üst paket seçiniz."
            });

        var pricing = MembershipPlanPricingService.Calculate(plan, now);

        var paidAnnualPrice =
            await MembershipPaymentHistoryService.GetPaidAnnualPriceAsync(
                db, membership, cancellationToken);

        var futurePeriod =
            await MembershipFuturePeriodService.GetAsync(
                db, membership, cancellationToken);

        var futureUpgradePrice = futurePeriod is null
            ? (decimal?)null
            : await MembershipFuturePeriodService.GetUpgradePriceAsync(
                db, futurePeriod, cancellationToken);

        if (paidAnnualPrice is null)
            return Results.Conflict(new
            {
                message = "Üyelik ödeme geçmişiniz doğrulanamadı."
            });

        if (pricing.EffectiveAnnualPrice <= paidAnnualPrice.Value)
            return Results.Conflict(new
            {
                message = "Yeni paket fiyatı yükseltmeye uygun değil."
            });

        var calculation = MembershipUpgradeService.Calculate(
            paidAnnualPrice.Value,
            pricing.EffectiveAnnualPrice,
            membership.StartsAtUtc,
            expiresAt,
            now,
            preserveCurrentPeriod: futurePeriod is not null);

        var futurePayableAmount = futurePeriod is null
            ? 0m
            : MembershipUpgradeService.CalculateFuturePayableAmount(
                futureUpgradePrice!.Value,
                pricing.EffectiveAnnualPrice);

        var totalPayableAmount =
            calculation.PayableAmount + futurePayableAmount;

        decimal discount = 0m;
        decimal finalAmount = totalPayableAmount;
        string? promotionCode = null;

        if (!string.IsNullOrWhiteSpace(request.PromotionCode))
        {
            var result =
                await PromotionPricingService.ValidateAndCalculateAsync(
                    request.PromotionCode,
                    plan.Code,
                    db,
                    originalAmount: totalPayableAmount,
                    lockForReservation: true);

            if (result.ErrorResult is not null)
                return result.ErrorResult;

            discount = result.DiscountAmount;
            finalAmount = result.FinalPrice;
            promotionCode = result.Promo!.Code;
        }

        if (finalAmount <= 0m)
            return Results.BadRequest(new
            {
                message = "Yükseltme bedeli sıfır olan promosyonlar desteklenmiyor."
            });

        if (finalAmount != request.ExpectedAmount)
            return Results.Conflict(new
            {
                message = "Ödenecek tutar değişti. Güncel tutarı tekrar onaylayınız.",
                payableAmount = finalAmount
            });

        var bankAccount = await db.BankAccountSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.IsActive, cancellationToken);

        if (bankAccount is null)
            return Results.BadRequest(new
            {
                message = "Banka hesap bilgileri henüz tanımlanmamıştır."
            });

        var billingSnapshot = await db.BillingInformations
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => new
            {
                x.BillingType,
                x.NameOrTitle,
                x.FullName,
                x.TaxOffice,
                x.IdentityNumber,
                x.TaxNumber,
                x.Email,
                x.Phone,
                x.Address,
                x.City,
                x.District
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (billingSnapshot is null)
            return Results.BadRequest(new
            {
                message = "Fatura bilgilerinizi tamamlayınız."
            });

        var bankSnapshot = new
        {
            bankAccount.BankName,
            bankAccount.AccountHolder,
            bankAccount.Iban,
            Description = membership.Provider.BusinessName.Trim()
        };

        var orderExpiry = now.AddHours(72);

        if (expiresAt < orderExpiry)
            orderExpiry = expiresAt;

        var order = new MembershipOrder
        {
            UserId = userId,
            ProviderId = membership.ProviderId,
            PlanId = plan.Id,
            PlanCodeSnapshot = plan.Code,
            PlanNameSnapshot = plan.Name,
            ServiceLimitSnapshot = plan.ServiceLimit,
            FeaturesSnapshotJson = NeyeIhtiyacVar.Api.Infrastructure.Membership.MembershipFeaturesSnapshotService.Create(plan),

            UpgradeMembershipId = membership.Id,
            PreviousPlanId = membership.PlanId,
            ListAnnualPriceSnapshot = pricing.AnnualPrice,
            EffectiveAnnualPriceSnapshot = pricing.EffectiveAnnualPrice,
            CampaignNameSnapshot = pricing.CampaignName,
            CampaignDiscountPercentSnapshot = pricing.DiscountPercent,
            CampaignDiscountAmountSnapshot = pricing.DiscountAmount,
            TargetAnnualPriceSnapshot = pricing.EffectiveAnnualPrice,
            UpgradeCreditAmount = calculation.CreditAmount,
            MembershipStartsAtSnapshot = membership.StartsAtUtc,
            MembershipExpiresAtSnapshot = expiresAt,
            UpgradeCalculatedAtUtc = now,
            UpgradeStartsNewPeriod = calculation.StartsNewPeriod,

            UpgradeFuturePeriodId = futurePeriod?.Id,
            UpgradeFuturePreviousPlanId = futurePeriod?.PlanId,
            UpgradeFuturePreviousPrice = futureUpgradePrice,
            UpgradeFuturePayableAmount = futurePeriod is null
                ? null : futurePayableAmount,
            UpgradeCurrentPayableAmount = calculation.PayableAmount,


            OrderType = "upgrade",
            Status = "pending",
            OriginalAmount = totalPayableAmount,
            DiscountAmount = discount,
            FinalAmount = finalAmount,
            PromotionCode = promotionCode,
            Currency = "TRY",
            PaymentProvider = "bank_transfer",
            PaymentStatus = "awaiting_transfer",
            BillingSnapshotJson = JsonSerializer.Serialize(billingSnapshot),
            BankAccountSnapshotJson = JsonSerializer.Serialize(bankSnapshot),
            CreatedAtUtc = now,
            ExpiresAtUtc = orderExpiry,
            UpdatedAtUtc = now
        };

        db.MembershipOrders.Add(order);

        foreach (var documentCode in new[]
        {
            "ucretli-isletme-uyeligi",
            "iptal-iade-politikasi"
        })
        {
            db.LegalAcceptances.Add(new LegalAcceptance
            {
                UserId = userId,
                MembershipOrderId = order.Id,
                DocumentCode = documentCode,
                DocumentVersion = "2026-11-25",
                ActionType = "membership_upgrade",
                PlanCode = plan.Code,
                PlanName = plan.Name,
                OriginalPrice = order.OriginalAmount,
                DiscountAmount = order.DiscountAmount,
                FinalPrice = order.FinalAmount,
                PromotionCode = order.PromotionCode,
                AcceptedAtUtc = now
            });
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is Npgsql.PostgresException pg &&
                  pg.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation &&
                  pg.ConstraintName ==
                      "IX_MembershipOrders_OnePendingPerUser")
        {
            return Results.Conflict(new
            {
                message = "Ödeme bekleyen siparişiniz zaten var."
            });
        }

        catch (DbUpdateException ex)
            when (ex.InnerException is Npgsql.PostgresException pg &&
                  pg.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation &&
                  pg.ConstraintName ==
                      "IX_MembershipOrders_OnePendingPerPromotion")
        {
            return Results.Conflict(new
            {
                message = "Bu promosyon kodu başka bir siparişte rezerve edilmiş."
            });
        }

        return Results.Created(
            $"/api/membership-orders/{order.Id}",
            new
            {
                orderId = order.Id,
                orderType = order.OrderType,
                status = order.Status,
                planCode = plan.Code,
                planName = plan.Name,
                annualPrice = pricing.EffectiveAnnualPrice,
                originalAmount = order.OriginalAmount,
                discountAmount = order.DiscountAmount,
                finalAmount = order.FinalAmount,
                currency = order.Currency,
                startsNewPeriod = calculation.StartsNewPeriod,
                expiresAtUtc = order.ExpiresAtUtc,
                paymentRequired = true,
                paymentStatus = order.PaymentStatus,
                paymentMethod = "bank_transfer",
                bankAccount = bankSnapshot
            });
    }

    private static async Task<IResult> GetOptionsAsync(
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(
            principal.FindFirstValue(ClaimTypes.NameIdentifier),
            out var userId))
            return Results.Unauthorized();

        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == userId && x.IsActive,
                cancellationToken);

        if (user is null)
            return Results.Unauthorized();

        if (user.EmailVerifiedAtUtc is null)
            return Results.BadRequest(new
            {
                message = "Önce e-posta adresinizi doğrulayınız."
            });

        var now = DateTime.UtcNow;

        var membership = await db.ProviderMemberships
            .AsNoTracking()
            .Include(x => x.Plan)
            .Include(x => x.Provider)
            .FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.Provider.OwnerUserId == userId &&
                x.Provider.IsActive &&
                x.IsActive &&
                x.StartsAtUtc <= now &&
                (x.ExpiresAtUtc ?? x.StartsAtUtc.AddYears(1)) > now,
                cancellationToken);

        if (membership is null || membership.Plan is null)
            return Results.NotFound(new
            {
                message = "Aktif üyelik bulunamadı."
            });

        var currentPlan = membership.Plan;
        var expiresAt = membership.ExpiresAtUtc
            ?? membership.StartsAtUtc.AddYears(1);

        var plans = await db.MembershipPlans
            .AsNoTracking()
            .Where(x =>
                x.IsActive &&
                x.SortOrder > currentPlan.SortOrder &&
                x.AnnualPrice > 0)
            .OrderBy(x => x.SortOrder)
            .ToListAsync(cancellationToken);

        if (plans.Count == 0)
            return Results.Ok(new
            {
                canUpgrade = false,
                message = "Yükseltilebilecek üst paket bulunmuyor.",
                options = Array.Empty<object>()
            });

        var paidAnnualPrice =
            await MembershipPaymentHistoryService.GetPaidAnnualPriceAsync(
                db, membership, cancellationToken);

        var futurePeriod =
            await MembershipFuturePeriodService.GetAsync(
                db, membership, cancellationToken);

        var futureUpgradePrice = futurePeriod is null
            ? (decimal?)null
            : await MembershipFuturePeriodService.GetUpgradePriceAsync(
                db, futurePeriod, cancellationToken);

        if (paidAnnualPrice is null)
            return Results.Conflict(new
            {
                message = "Mevcut üyeliğinizin ödeme geçmişi doğrulanamadı."
            });

        var options = plans
            .Select(plan => new
            {
                Plan = plan,
                Pricing = MembershipPlanPricingService.Calculate(plan, now)
            })
            .Where(x => x.Pricing.EffectiveAnnualPrice > paidAnnualPrice.Value)
            .Select(x =>
            {
                var plan = x.Plan;
                var pricing = x.Pricing;
                var calculation = MembershipUpgradeService.Calculate(
                    paidAnnualPrice.Value,
                    pricing.EffectiveAnnualPrice,
                    membership.StartsAtUtc,
                    expiresAt,
                    now,
                    preserveCurrentPeriod: futurePeriod is not null);

                var futurePayableAmount = futurePeriod is null
                    ? 0m
                    : MembershipUpgradeService.CalculateFuturePayableAmount(
                        futureUpgradePrice!.Value,
                        pricing.EffectiveAnnualPrice);

                var totalPayableAmount =
                    calculation.PayableAmount + futurePayableAmount;

                return new
                {
                    plan.Id,
                    plan.Code,
                    plan.Name,
                    plan.Description,
                    plan.ServiceLimit,
                    plan.SortOrder,
                    annualPrice = calculation.TargetAnnualPrice,
                    listAnnualPrice = pricing.AnnualPrice,
                    pricing.IsCampaignActive,
                    pricing.CampaignName,
                    campaignDiscountPercent = pricing.DiscountPercent,
                    campaignDiscountAmount = pricing.DiscountAmount,
                    creditAmount = calculation.CreditAmount,
                    payableAmount = totalPayableAmount,
                    currentPayableAmount = calculation.PayableAmount,
                    futurePayableAmount,
                    hasFuturePeriod = futurePeriod is not null,
                    calculation.RemainingDays,
                    calculation.TotalDays,
                    calculation.StartsNewPeriod
                };
            })
            .ToList();

        var pendingOrder = await db.MembershipOrders
            .AsNoTracking()
            .AnyAsync(x =>
                x.UserId == userId &&
                x.Status == "pending",
                cancellationToken);

        return Results.Ok(new
        {
            canUpgrade = options.Count > 0 && !pendingOrder,
            hasPendingOrder = pendingOrder,
            membershipId = membership.Id,
            currentPlan = new
            {
                currentPlan.Id,
                currentPlan.Code,
                currentPlan.Name,
                annualPrice = membership.AnnualPriceSnapshot,
                serviceLimit = membership.ServiceLimitSnapshot
            },
            isFreeMembership = paidAnnualPrice.Value == 0,
            paidAnnualPrice = paidAnnualPrice.Value,
            startsAtUtc = membership.StartsAtUtc,
            expiresAtUtc = expiresAt,
            calculatedAtUtc = now,
            currency = "TRY",
            options
        });
    }
}
