using NeyeIhtiyacVar.Api.Infrastructure.Membership;
using NeyeIhtiyacVar.Api.Infrastructure.Email;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;

namespace NeyeIhtiyacVar.Api.Endpoints;

public static class MembershipOrderEndpoints
{
    public static IEndpointRouteBuilder MapMembershipOrderEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/membership-orders")
            .RequireAuthorization();

        group.MapPost("/", async (
            CreateMembershipOrderRequest request,
            ClaimsPrincipal principal,
            AppDbContext db) =>
        {
            if (!Guid.TryParse(
                principal.FindFirstValue(ClaimTypes.NameIdentifier),
                out var userId))
                return Results.Unauthorized();

            await using var transaction =
                await db.Database.BeginTransactionAsync();

            var lockedUsers = await db.Users
                .FromSqlInterpolated($@"SELECT * FROM ""Users"" WHERE ""Id"" = {userId} AND ""IsActive"" = TRUE FOR UPDATE")
                .ToListAsync();

            var user = lockedUsers.FirstOrDefault();

            if (user is null)
                return Results.Unauthorized();

            if (user.EmailVerifiedAtUtc is null)
                return Results.BadRequest(new
                {
                    message = "Önce e-posta adresinizi doğrulayınız."
                });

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

            if (!await db.Set<BillingInformation>().AsNoTracking()
                .AnyAsync(x => x.UserId == userId))
                return Results.BadRequest(new
                {
                    message = "Önce fatura bilgilerini kaydedin."
                });

            if (await db.Providers.AsNoTracking()
                .AnyAsync(x => x.OwnerUserId == userId))
                return Results.Conflict(new
                {
                    message = "Bu hesap zaten bir işletmeye bağlı."
                });

            if (await db.ProviderMemberships.AsNoTracking()
                .AnyAsync(x => x.UserId == userId && x.IsActive &&
                    (x.ExpiresAtUtc ?? x.StartsAtUtc.AddYears(1))
                    > DateTime.UtcNow))
                return Results.Conflict(new
                {
                    message = "Aktif üyelik süresince yeni paket satın alınamaz."
                });

            // Yalnızca ödeme başlatılmamış, süresi dolmuş
            // siparişleri kapat. Ödeme referanslı siparişleri koru.
            var expiryNow = DateTime.UtcNow;

            var expiredOrderIds = await MembershipOrderExpiryService
                .EligibleOrders(db, expiryNow)
                .Where(x => x.UserId == userId)
                .Select(x => x.Id)
                .ToListAsync();

            foreach (var expiredOrderId in expiredOrderIds)
            {
                await MembershipOrderExpiryService.ExpireAsync(
                    db, expiredOrderId, expiryNow);
            }

            if (await db.MembershipOrders.AsNoTracking()
                .AnyAsync(x => x.UserId == userId &&
                    x.Status == "pending"))
                return Results.Conflict(new
                {
                    message = "Ödeme bekleyen siparişiniz zaten var."
                });

            var planCode = request.PlanCode?.Trim().ToLowerInvariant();

            if (planCode != MembershipPlan.RegistrationCode)
                return Results.BadRequest(new
                {
                    message = "Yeni üyelik için geçerli bir paket seçin."
                });

            var plan = await db.MembershipPlans.AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Code == planCode && x.IsActive);

            if (plan is null)
                return Results.BadRequest(new
                {
                    message = "Geçerli bir üyelik paketi seçin."
                });

            var draft = request.RegistrationDraft;

            if (draft is null ||
                string.IsNullOrWhiteSpace(draft.BusinessName) ||
                string.IsNullOrWhiteSpace(draft.ApplicantName) ||
                string.IsNullOrWhiteSpace(draft.PhoneNumber) ||
                string.IsNullOrWhiteSpace(draft.CitySlug) ||
                string.IsNullOrWhiteSpace(draft.DistrictSlug))
                return Results.BadRequest(new
                {
                    message = "İşletme kayıt bilgileri eksik."
                });

            var fields = new (string? Value, int Max, string Name)[]
            {
                (draft.BusinessName, 200, "İşletme adı"),
                (draft.ApplicantName, 150, "Yetkili adı"),
                (draft.PhoneNumber, 30, "Telefon"),
                (draft.CitySlug, 100, "İl"),
                (draft.DistrictSlug, 100, "İlçe"),
                (draft.CategorySlug, 100, "Kategori"),
                (draft.ServiceSlug, 150, "Hizmet"),
                (draft.AdditionalCategorySlug, 100, "Ek kategori"),
                (draft.AdditionalServiceSlug, 150, "Ek hizmet")
            };

            foreach (var field in fields)
            {
                if (field.Value?.Trim().Length > field.Max)
                    return Results.BadRequest(new
                    {
                        message = $"{field.Name} en fazla {field.Max} karakter olabilir."
                    });
            }

            // Yeni A-B-C secimlerinde eski kategori/hizmet alanlarini
            // sunucuda, secilen ilk B grubundan otomatik olustur.
            var legacyCategorySlug = draft.CategorySlug?.Trim() ?? string.Empty;
            var legacyServiceSlug = draft.ServiceSlug?.Trim() ?? string.Empty;

            if (draft.CategoryServiceIds is { Length: > 0 })
            {
                var primaryGroupId = draft.CategoryServiceIds[0];

                var primaryGroup = await db.CategoryServices
                    .AsNoTracking()
                    .Where(x => x.Id == primaryGroupId &&
                                x.IsActive &&
                                x.Category.IsActive)
                    .Select(x => new
                    {
                        CategorySlug = x.Category.Slug,
                        ServiceName = x.Name
                    })
                    .FirstOrDefaultAsync();

                if (primaryGroup is null)
                    return Results.BadRequest(new { message = "Ana hizmet grubu geçerli değil." });

                legacyCategorySlug = primaryGroup.CategorySlug;
                legacyServiceSlug = RegistrationValidationHelper.ToSlug(primaryGroup.ServiceName);
            }
            else if (!string.IsNullOrWhiteSpace(legacyCategorySlug) ||
                     !string.IsNullOrWhiteSpace(legacyServiceSlug))
            {
                if (string.IsNullOrWhiteSpace(legacyCategorySlug) ||
                    string.IsNullOrWhiteSpace(legacyServiceSlug))
                    return Results.BadRequest(new { message = "Kategori ve hizmet birlikte seçilmelidir." });

                var category = await db.Categories.AsNoTracking().Include(x => x.Services)
                    .FirstOrDefaultAsync(x => x.Slug == legacyCategorySlug && x.IsActive);

                if (category is null ||
                    !category.Services.Where(x => x.IsActive)
                        .Select(x => RegistrationValidationHelper.ToSlug(x.Name))
                        .Contains(legacyServiceSlug, StringComparer.OrdinalIgnoreCase))
                    return Results.BadRequest(new { message = "Kategori veya hizmet bilgisi geçerli değil." });
            }

            // Yeni A-B-C katalog secimlerinin sunucu tarafinda dogrulanmasi.
            var selectedGroupIds = draft.CategoryServiceIds ?? [];
            var selectedWorkIds = draft.CategoryLibraryWorkIds ?? [];
            var hasNewSelections =
                selectedGroupIds.Length > 0 || selectedWorkIds.Length > 0;

            if (hasNewSelections)
            {
                if (selectedGroupIds.Length == 0 || selectedWorkIds.Length == 0)
                    return Results.BadRequest(new
                    {
                        message = "En az bir hizmet grubu ve bu gruba bağlı bir iş seçmelisiniz."
                    });

                if (selectedGroupIds.Distinct().Count() != selectedGroupIds.Length ||
                    selectedWorkIds.Distinct().Count() != selectedWorkIds.Length)
                    return Results.BadRequest(new
                    {
                        message = "Hizmet seçimlerinde tekrarlanan kayıtlar bulunuyor."
                    });

                if (selectedGroupIds.Length > plan.ServiceLimit)
                    return Results.BadRequest(new
                    {
                        message = $"Paketiniz en fazla {plan.ServiceLimit} hizmet grubuna izin veriyor."
                    });

                var validGroups = await db.CategoryServices
                    .AsNoTracking()
                    .Where(x => selectedGroupIds.Contains(x.Id) &&
                                x.IsActive &&
                                x.Category.IsActive)
                    .CountAsync();

                if (validGroups != selectedGroupIds.Length)
                    return Results.BadRequest(new
                    {
                        message = "Seçilen hizmet gruplarından biri geçerli değil."
                    });

                var validWorks = await db.CategoryLibraryWorks
                    .AsNoTracking()
                    .Where(x => selectedWorkIds.Contains(x.Id) &&
                                x.IsActive &&
                                selectedGroupIds.Contains(x.CategoryServiceId))
                    .CountAsync();

                if (validWorks != selectedWorkIds.Length)
                    return Results.BadRequest(new
                    {
                        message = "Seçilen işlerden biri hizmet gruplarınızla eşleşmiyor."
                    });

                // Her B grubunun kendi C secim limiti vardir.
                // Profesyonel pakette C secimi sinirsizdir.
                int? workLimit = plan.WorkLimit;

                var workCounts = await db.CategoryLibraryWorks
                    .AsNoTracking()
                    .Where(x => selectedWorkIds.Contains(x.Id))
                    .GroupBy(x => x.CategoryServiceId)
                    .Select(x => new
                    {
                        GroupId = x.Key,
                        Count = x.Count()
                    })
                    .ToListAsync();

                if (workCounts.Count != selectedGroupIds.Length)
                    return Results.BadRequest(new
                    {
                        message = "Her hizmet grubu için en az bir iş seçmelisiniz."
                    });

                if (workLimit.HasValue &&
                    workCounts.Any(x => x.Count > workLimit.Value))
                    return Results.BadRequest(new
                    {
                        message = $"Her hizmet grubunda en fazla {workLimit.Value} iş seçebilirsiniz."
                    });
            }

            if (!hasNewSelections)
                return Results.BadRequest(new
                {
                    message = "En az bir hizmet grubu ve bu gruba bagli bir is secmelisiniz."
                });

            draft = draft with
            {
                CategorySlug = legacyCategorySlug,
                ServiceSlug = legacyServiceSlug
            };

            var phoneDigits = new string(
                draft.PhoneNumber.Where(char.IsDigit).ToArray());

            if (phoneDigits.StartsWith("90") &&
                phoneDigits.Length == 12)
                phoneDigits = phoneDigits[2..];

            if (phoneDigits.StartsWith("0") &&
                phoneDigits.Length == 11)
                phoneDigits = phoneDigits[1..];

            if (phoneDigits.Length != 10 ||
                !phoneDigits.StartsWith("5"))
                return Results.BadRequest(new
                {
                    message = "Telefon +90 5XX XXX XX XX formatında olmalıdır."
                });

            var city = await db.Cities.AsNoTracking()
                .Include(x => x.Districts)
                .FirstOrDefaultAsync(x =>
                    x.Slug == draft.CitySlug.Trim() && x.IsActive);

            if (city is null ||
                !city.Districts.Any(x =>
                    x.Slug == draft.DistrictSlug.Trim() && x.IsActive))
                return Results.BadRequest(new
                {
                    message = "İl veya ilçe geçerli değil."
                });

            decimal discount = 0m;
            var pricing = NeyeIhtiyacVar.Api.Infrastructure.Membership.MembershipPlanPricingService.Calculate(plan, DateTime.UtcNow);
            decimal finalAmount = pricing.EffectiveAnnualPrice;
            string? promotionCode = null;

            if (!string.IsNullOrWhiteSpace(request.PromotionCode))
            {
                var result =
                    await PromotionPricingService.ValidateAndCalculateAsync(
                        request.PromotionCode, plan.Code, db,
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
                    message = "0 TL promosyonlar ücretsiz kayıt akışından tamamlanmalıdır."
                });

            if (request.ExpectedAmount is null ||
                request.ExpectedAmount <= 0m ||
                request.ExpectedAmount != finalAmount)
                return Results.Conflict(new
                {
                    message = "Üyelik fiyatı değişmiş olabilir. Güncel tutarı kontrol ederek yeniden onaylayınız.",
                    finalAmount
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

            var now = DateTime.UtcNow;

            var bankAccount = await db.BankAccountSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.IsActive);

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
                .FirstOrDefaultAsync();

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
                Description = draft.BusinessName.Trim()
            };

            var order = new MembershipOrder
            {
                UserId = userId,
                PlanId = plan.Id,
                PlanCodeSnapshot = plan.Code,
                PlanNameSnapshot = plan.Name,
                ServiceLimitSnapshot = plan.ServiceLimit,
                FeaturesSnapshotJson = NeyeIhtiyacVar.Api.Infrastructure.Membership.MembershipFeaturesSnapshotService.Create(plan),
                OrderType = "initial",
                Status = "pending",
                ListAnnualPriceSnapshot = pricing.AnnualPrice,
                EffectiveAnnualPriceSnapshot = pricing.EffectiveAnnualPrice,
                CampaignNameSnapshot = pricing.CampaignName,
                CampaignDiscountPercentSnapshot = pricing.DiscountPercent,
                CampaignDiscountAmountSnapshot = pricing.DiscountAmount,
                OriginalAmount = pricing.EffectiveAnnualPrice,
                DiscountAmount = discount,
                FinalAmount = finalAmount,
                Currency = "TRY",
                PromotionCode = promotionCode,
                PaymentProvider = "bank_transfer",
                PaymentStatus = "awaiting_transfer",
                BillingSnapshotJson = JsonSerializer.Serialize(billingSnapshot),
                BankAccountSnapshotJson = JsonSerializer.Serialize(bankSnapshot),
                RegistrationDraftJson = JsonSerializer.Serialize(draft),
                CreatedAtUtc = now,
                ExpiresAtUtc = now.AddHours(72),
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
                    ActionType = "initial_membership",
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
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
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
                    status = order.Status,
                    planCode = plan.Code,
                    originalAmount = order.OriginalAmount,
                    discountAmount = order.DiscountAmount,
                    finalAmount = order.FinalAmount,
                    currency = order.Currency,
                    paymentRequired = true,
                    paymentStatus = order.PaymentStatus,
                    paymentMethod = "bank_transfer",
                    expiresAtUtc = order.ExpiresAtUtc,
                    bankAccount = bankSnapshot
                });
        });


        group.MapGet("/current", async (
            ClaimsPrincipal principal, AppDbContext db) =>
        {
            if (!Guid.TryParse(
                principal.FindFirstValue(ClaimTypes.NameIdentifier),
                out var userId))
                return Results.Unauthorized();

            var order = await db.MembershipOrders.AsNoTracking()
                .Where(x => x.UserId == userId &&
                            x.Status == "pending" &&
                            x.PaymentProvider == "bank_transfer")
                .OrderByDescending(x => x.CreatedAtUtc)
                .FirstOrDefaultAsync();

            if (order is null)
                return Results.Ok(new { order = (object?)null });

            var bankAccount = order.BankAccountSnapshotJson is null
                ? (JsonElement?)null
                : JsonSerializer.Deserialize<JsonElement>(
                    order.BankAccountSnapshotJson);

            return Results.Ok(new
            {
                order = new
                {
                    orderId = order.Id,
                    order.OrderType,
                    order.Status,
                    order.PaymentStatus,
                    order.FinalAmount,
                    order.Currency,
                    order.CreatedAtUtc,
                    order.ExpiresAtUtc,
                    order.PaymentReportedAtUtc,
                    bankAccount
                }
            });
        });

        group.MapPost("/{id:guid}/report-payment", async (
            Guid id, ClaimsPrincipal principal, AppDbContext db,
            IHostEnvironment environment) =>
        {
            if (!Guid.TryParse(
                principal.FindFirstValue(ClaimTypes.NameIdentifier),
                out var userId))
                return Results.Unauthorized();

            var now = DateTime.UtcNow;

            await using var transaction =
                await db.Database.BeginTransactionAsync();

            var updated = await db.MembershipOrders
                .Where(x => x.Id == id &&
                            x.UserId == userId &&
                            x.Status == "pending" &&
                            x.PaymentProvider == "bank_transfer" &&
                            x.PaymentStatus == "awaiting_transfer" &&
                            x.PaymentReportedAtUtc == null &&
                            (x.ExpiresAtUtc == null ||
                             x.ExpiresAtUtc > now))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.PaymentStatus, "reported")
                    .SetProperty(x => x.PaymentReportedAtUtc, now)
                    .SetProperty(x => x.UpdatedAtUtc, now));

            if (updated == 0)
            {
                var alreadyReported = await db.MembershipOrders
                    .AnyAsync(x => x.Id == id &&
                                   x.UserId == userId &&
                                   x.PaymentStatus == "reported");

                if (!alreadyReported)
                    return Results.Conflict(new
                    {
                        message = "Siparişiniz ödeme bildirimi için uygun değil veya ödeme süresi dolmuş. Ödeme yaptıysanız destek ekibimizle iletişime geçiniz."
                    });
            }

            if (updated > 0)
            {
                var order = await db.MembershipOrders
                    .AsNoTracking()
                    .SingleAsync(x => x.Id == id);

                await MembershipEmailQueue.EnqueuePaymentReportedAsync(
                    db, order, environment);

                await MembershipPushQueue.EnqueuePaymentReportedAsync(
                    db, order);

                await db.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            return Results.Ok(new
            {
                paymentStatus = "reported",
                message = "Odeme bildiriminiz alindi. Banka kontrolu bekleniyor."
            });
        });

        return app;
    }
}

public sealed record CreateMembershipOrderRequest(
    string PlanCode,
    string? PromotionCode,
    MembershipRegistrationDraft? RegistrationDraft,
    bool LegalAccepted,
    decimal? ExpectedAmount = null,
    string? LegalVersion = null,
    string? ExpectedPlanName = null,
    decimal? ExpectedAnnualPrice = null,
    int? ExpectedServiceLimit = null,
    int? ExpectedWorkLimit = null,
    bool ExpectedScopeConfirmed = false,
    decimal? ExpectedEffectivePrice = null);

public sealed record MembershipRegistrationDraft(
    string BusinessName,
    string ApplicantName,
    string PhoneNumber,
    string CitySlug,
    string DistrictSlug,
    string CategorySlug,
    string ServiceSlug,
    string? AdditionalCategorySlug,
    string? AdditionalServiceSlug,
    string? PublicAddress = null,
    double? Latitude = null,
    double? Longitude = null,
    Guid[]? CategoryServiceIds = null,
    Guid[]? CategoryLibraryWorkIds = null);
