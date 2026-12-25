using System.Text.Json;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Membership;

namespace NeyeIhtiyacVar.Api.Endpoints;

public static class MembershipRenewalEndpoints
{
    public static IEndpointRouteBuilder MapMembershipRenewalEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/membership-renewals")
            .RequireAuthorization();

        group.MapGet("/options", GetOptionsAsync);
        group.MapPost("/validate-promotion", ValidatePromotionAsync);
        group.MapPost("/orders", CreateRenewalOrderAsync);

        return app;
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
            .FirstOrDefaultAsync(x =>
                x.Id == userId && x.IsActive &&
                x.DeletedAtUtc == null,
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
                x.IsActive &&
                x.StartsAtUtc <= now,
                cancellationToken);

        if (membership is null || membership.Plan is null)
            return Results.NotFound(new
            {
                message = "Yenilenebilir üyelik bulunamadı."
            });

        var plan = membership.Plan;

        if (plan.Code != MembershipPlan.RegistrationCode)
            return Results.Conflict(new
            {
                message = "Üyelik bilgilerinizin güncellenmesi gerekiyor. Destek ekibiyle iletişime geçiniz."
            });

        var expiresAt = membership.ExpiresAtUtc
            ?? membership.StartsAtUtc.AddYears(1);

        var pricing = MembershipPlanPricingService.Calculate(plan, now);

        var calculation = MembershipRenewalService.Calculate(
            expiresAt, now);

        var hasPendingOrder = await db.MembershipOrders
            .AnyAsync(x =>
                x.UserId == userId &&
                x.Status == "pending",
                cancellationToken);

        var scheduledPeriod = await db.ProviderMembershipPeriods
            .AsNoTracking()
            .Where(x =>
                x.ProviderMembershipId == membership.Id &&
                x.AppliedAtUtc == null)
            .OrderBy(x => x.StartsAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        return Results.Ok(new
        {
            membershipId = membership.Id,
            currentPlan = new
            {
                id = plan.Id,
                code = plan.Code,
                name = plan.Name,
                annualPrice = membership.AnnualPriceSnapshot,
                serviceLimit = membership.ServiceLimitSnapshot
            },
            startsAtUtc = membership.StartsAtUtc,
            expiresAtUtc = expiresAt,
            isExpired = expiresAt <= now,
            renewal = new
            {
                annualPrice = pricing.AnnualPrice,
                effectiveAnnualPrice = pricing.EffectiveAnnualPrice,
                campaignName = pricing.CampaignName,
                campaignDiscountPercent = pricing.DiscountPercent,
                campaignDiscountAmount = pricing.DiscountAmount,
                serviceLimit = plan.ServiceLimit,
                workLimit = plan.WorkLimit,
                startsAtUtc = calculation.StartsAtUtc,
                expiresAtUtc = calculation.ExpiresAtUtc,
                isEarlyRenewal = calculation.IsEarlyRenewal,
                currency = "TRY"
            },
            hasPendingOrder,
            hasScheduledRenewal = scheduledPeriod != null,
            scheduledExpiresAtUtc = scheduledPeriod?.ExpiresAtUtc,
            canRenew = plan.IsActive &&
                pricing.EffectiveAnnualPrice > 0m &&
                !hasPendingOrder &&
                scheduledPeriod == null
        });
    }

    private sealed record ValidateRenewalPromotionRequest(
        string Code);

    private static async Task<IResult> ValidatePromotionAsync(
        ValidateRenewalPromotionRequest request,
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
                x.Id == userId &&
                x.IsActive &&
                x.DeletedAtUtc == null,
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
                x.IsActive &&
                x.StartsAtUtc <= now,
                cancellationToken);

        if (membership is null || membership.Plan is null)
            return Results.NotFound(new
            {
                message = "Yenilenebilir üyelik bulunamadı."
            });

        if (await db.MembershipOrders.AnyAsync(x =>
            x.UserId == userId &&
            x.Status == "pending", cancellationToken))
            return Results.Conflict(new
            {
                message = "Ödeme bekleyen siparişiniz zaten var."
            });

        if (await db.ProviderMembershipPeriods.AnyAsync(x =>
            x.ProviderMembershipId == membership.Id &&
            x.AppliedAtUtc == null, cancellationToken))
            return Results.Conflict(new
            {
                message = "Onaylanmış bir sonraki üyelik döneminiz zaten var."
            });

        var plan = membership.Plan;

        if (plan.Code != MembershipPlan.RegistrationCode)
            return Results.Conflict(new
            {
                message = "Üyelik bilgilerinizin güncellenmesi gerekiyor. Destek ekibiyle iletişime geçiniz."
            });

        var pricing = MembershipPlanPricingService.Calculate(plan, now);

        if (!plan.IsActive || pricing.EffectiveAnnualPrice <= 0m)
            return Results.BadRequest(new
            {
                message = "Bu paket için ücretli yenileme yapılamıyor."
            });

        var result =
            await PromotionPricingService.ValidateAndCalculateAsync(
                request.Code,
                plan.Code,
                db,
                originalAmount: pricing.EffectiveAnnualPrice);

        if (result.ErrorResult is not null)
            return result.ErrorResult;

        if (result.FinalPrice <= 0m)
            return Results.BadRequest(new
            {
                message = "Yenileme bedeli sıfır olan promosyonlar henüz desteklenmiyor."
            });

        return Results.Ok(new
        {
            valid = true,
            code = result.Promo!.Code,
            description = result.Promo.Description,
            discountType = result.Promo.DiscountType,
            discountValue = result.Promo.DiscountValue,
            planCode = plan.Code,
            originalPrice = pricing.EffectiveAnnualPrice,
            discountAmount = result.DiscountAmount,
            finalPrice = result.FinalPrice,
            expiresAtUtc = result.Promo.ExpiresAtUtc,
            currency = "TRY"
        });
    }

    private sealed record CreateRenewalOrderRequest(
        Guid MembershipId,
        Guid PlanId,
        DateTime MembershipStartsAtUtc,
        DateTime MembershipExpiresAtUtc,
        decimal ExpectedAmount,
        bool LegalAccepted,
        string? PromotionCode = null,
    string? LegalVersion = null,
    string? ExpectedPlanName = null,
    decimal? ExpectedAnnualPrice = null,
    int? ExpectedServiceLimit = null,
    int? ExpectedWorkLimit = null,
    bool ExpectedScopeConfirmed = false,
    decimal? ExpectedEffectivePrice = null);

    private static async Task<IResult> CreateRenewalOrderAsync(
        CreateRenewalOrderRequest request,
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

        if (request.LegalVersion != MembershipLegalVersion.Current)
            return Results.Conflict(new
            {
                message = "Sözleşmeler güncellendi. Sayfayı yenileyerek tekrar onaylayınız.",
                code = "legal_version_mismatch"
            });

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var users = await db.Users
            .FromSqlInterpolated($@"SELECT * FROM ""Users""
                WHERE ""Id"" = {userId}
                AND ""IsActive"" = TRUE AND ""DeletedAtUtc"" IS NULL FOR UPDATE")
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
                x.IsActive &&
                x.StartsAtUtc <= now,
                cancellationToken);

        if (membership is null || membership.Plan is null)
            return Results.NotFound(new
            {
                message = "Yenilenebilir üyelik bulunamadı."
            });

        var expiresAt = membership.ExpiresAtUtc
            ?? membership.StartsAtUtc.AddYears(1);

        if (membership.PlanId != request.PlanId ||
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


        if (await db.ProviderMembershipPeriods.AnyAsync(x =>
            x.ProviderMembershipId == membership.Id &&
            x.AppliedAtUtc == null, cancellationToken))
            return Results.Conflict(new
            {
                message = "Onaylanmış bir sonraki üyelik döneminiz zaten var."
            });

        var plan = membership.Plan;

        if (plan.Code != MembershipPlan.RegistrationCode)
            return Results.Conflict(new
            {
                message = "Üyelik bilgilerinizin güncellenmesi gerekiyor. Destek ekibiyle iletişime geçiniz."
            });
        var pricing = MembershipPlanPricingService.Calculate(plan, now);

        if (!plan.IsActive || pricing.EffectiveAnnualPrice <= 0m)
            return Results.BadRequest(new
            {
                message = "Bu paket için ücretli yenileme yapılamıyor."
            });

        var calculation = MembershipRenewalService.Calculate(
            expiresAt, now);

        decimal discount = 0m;
        decimal finalAmount = pricing.EffectiveAnnualPrice;
        string? promotionCode = null;

        if (!string.IsNullOrWhiteSpace(request.PromotionCode))
        {
            var result =
                await PromotionPricingService.ValidateAndCalculateAsync(
                    request.PromotionCode,
                    plan.Code,
                    db,
                    originalAmount: pricing.EffectiveAnnualPrice,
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
                message = "Yenileme bedeli sıfır olan promosyonlar desteklenmiyor."
            });

        if (finalAmount != request.ExpectedAmount)
            return Results.Conflict(new
            {
                message = "Ödenecek tutar değişti. Güncel tutarı tekrar onaylayınız.",
                payableAmount = finalAmount
            });

        if (!request.ExpectedScopeConfirmed ||
            request.ExpectedPlanName != plan.Name ||
            request.ExpectedAnnualPrice != plan.AnnualPrice ||
                request.ExpectedEffectivePrice != pricing.EffectiveAnnualPrice ||
            request.ExpectedServiceLimit != plan.ServiceLimit ||
            request.ExpectedWorkLimit != plan.WorkLimit)
            return Results.Conflict(new
            {
                message = "Paket bilgileri değişti veya doğrulanamadı. Güncel bilgileri yeniden onaylayınız.",
                code = "legal_scope_mismatch"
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

        var order = new MembershipOrder
        {
            UserId = userId,
            ProviderId = membership.ProviderId,
            PlanId = plan.Id,
            PlanCodeSnapshot = plan.Code,
            PlanNameSnapshot = plan.Name,
            ServiceLimitSnapshot = plan.ServiceLimit,
            FeaturesSnapshotJson = NeyeIhtiyacVar.Api.Infrastructure.Membership.MembershipFeaturesSnapshotService.Create(plan),

            RenewalMembershipId = membership.Id,
            ListAnnualPriceSnapshot = pricing.AnnualPrice,
            EffectiveAnnualPriceSnapshot = pricing.EffectiveAnnualPrice,
            CampaignNameSnapshot = pricing.CampaignName,
            CampaignDiscountPercentSnapshot = pricing.DiscountPercent,
            CampaignDiscountAmountSnapshot = pricing.DiscountAmount,
            TargetAnnualPriceSnapshot = pricing.EffectiveAnnualPrice,
            MembershipStartsAtSnapshot = membership.StartsAtUtc,
            MembershipExpiresAtSnapshot = expiresAt,

            OrderType = "renewal",
            Status = "pending",
            OriginalAmount = pricing.EffectiveAnnualPrice,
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

        foreach (var documentCode in MembershipLegalVersion.CurrentDocuments)
        {
            db.LegalAcceptances.Add(new LegalAcceptance
            {
                UserId = userId,
                MembershipOrderId = order.Id,
                DocumentCode = documentCode,
                DocumentVersion = MembershipLegalVersion.Current,
                ActionType = "membership_renewal",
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
                isEarlyRenewal = calculation.IsEarlyRenewal,
                renewalStartsAtUtc = calculation.StartsAtUtc,
                renewalExpiresAtUtc = calculation.ExpiresAtUtc,
                expiresAtUtc = order.ExpiresAtUtc,
                paymentRequired = true,
                paymentStatus = order.PaymentStatus,
                paymentMethod = "bank_transfer",
                bankAccount = bankSnapshot
            });
    }

}
