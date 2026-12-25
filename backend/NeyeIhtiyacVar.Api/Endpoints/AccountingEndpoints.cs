using ClosedXML.Excel;
using System.Text.Json;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;

namespace NeyeIhtiyacVar.Api.Endpoints;

public static class AccountingEndpoints
{
    // Liste ve Excel aynı özeti kullanır. Sipariş ve fatura kayıtları değişmez.
    private static string OperationType(string? type) => type switch
    {
        "initial" => "initial",
        "renewal" => "renewal",
        _ => "membership"
    };

    private static string ServiceSummary(string? code, string? type, string? description)
    {
        if (code != MembershipPlan.RegistrationCode || type is not ("initial" or "renewal"))
            return "Dijital üyelik hizmeti";

        return string.IsNullOrWhiteSpace(description)
            ? "Yıllık dijital üyelik ve vitrin hizmeti"
            : description;
    }

    private static IQueryable<MembershipPlan> ActiveMembershipPlans(AppDbContext db) =>
        db.MembershipPlans.Where(p => p.Code == MembershipPlan.RegistrationCode && p.IsActive);

    public static void MapAccountingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/admin/accounting")
            .RequireAuthorization("AdminOnly");

        group.MapGet("/membership-plans", async (AppDbContext db) =>
        {
            var plans = await db.MembershipPlans
                .AsNoTracking()
                .Where(x => x.Code == MembershipPlan.RegistrationCode)
                .OrderBy(x => x.SortOrder)
                .ToListAsync();

            var now = DateTime.UtcNow;

            return Results.Ok(new
            {
                plans = plans.Select(plan => new
                {
                    plan.Id,
                    plan.Code,
                    plan.Name,
                    plan.Description,
                    plan.AnnualPrice,
                    plan.ServiceLimit,
                    plan.WorkLimit,
                    plan.IsRecommended,
                    plan.SortOrder,
                    plan.IsActive,
                    plan.CampaignEnabled,
                    plan.CampaignName,
                    plan.CampaignDiscountPercent,
                    plan.CampaignStartsAtUtc,
                    plan.CampaignEndsAtUtc,
                    plan.MapVisibility,
                    plan.PhotoEnabled,
                    plan.VideoEnabled,
                    plan.FeaturedBadgeEnabled,
                    plan.SearchPriorityEnabled,
                    plan.AdvancedStatisticsEnabled,
                    plan.CatalogCampaignEnabled,
                    plan.PrioritySupportEnabled,
                    plan.UpdatedAtUtc,
                    pricing = Infrastructure.Membership
                        .MembershipPlanPricingService.Calculate(plan, now)
                })
            });
        });

        group.MapPut("/membership-plans/{id:guid}", async (
            Guid id,
            SaveMembershipPlanRequest request,
            ClaimsPrincipal principal,
            AppDbContext db) =>
        {
            var name = request.Name?.Trim() ?? "";
            var description = request.Description?.Trim() ?? "";
            var campaignName = request.CampaignName?.Trim();

            if (name.Length == 0 || name.Length > 100 ||
                description.Length > 500 ||
                request.AnnualPrice <= 0 ||
                request.AnnualPrice > 9999999999.99m ||
                decimal.Round(request.AnnualPrice, 2) != request.AnnualPrice ||
                request.ServiceLimit <= 0 ||
                request.WorkLimit is <= 0)
                return Results.BadRequest(new
                {
                    message = "Paket adı, fiyatı veya hizmet hakkı geçersiz."
                });

            if (campaignName?.Length > 150 ||
                request.CampaignDiscountPercent < 0 ||
                request.CampaignDiscountPercent >= 100 ||
                decimal.Round(request.CampaignDiscountPercent, 2)
                    != request.CampaignDiscountPercent ||
                (request.CampaignStartsAtUtc.HasValue &&
                 request.CampaignStartsAtUtc.Value.Kind != DateTimeKind.Utc) ||
                (request.CampaignEndsAtUtc.HasValue &&
                 request.CampaignEndsAtUtc.Value.Kind != DateTimeKind.Utc) ||
                (request.CampaignStartsAtUtc.HasValue &&
                 request.CampaignEndsAtUtc.HasValue &&
                 request.CampaignEndsAtUtc <= request.CampaignStartsAtUtc))
                return Results.BadRequest(new
                {
                    message = "Kampanya bilgilerini kontrol ediniz."
                });

            if (request.CampaignEnabled &&
                (string.IsNullOrWhiteSpace(request.CampaignName) ||
                 request.CampaignDiscountPercent <= 0 ||
                 !request.CampaignStartsAtUtc.HasValue ||
                 !request.CampaignEndsAtUtc.HasValue ||
                 request.CampaignEndsAtUtc <= request.CampaignStartsAtUtc))
                return Results.BadRequest(new
                {
                    message = "Kampanyayı aktif etmek için kampanya adı, indirim oranı ve geçerli tarihler zorunludur."
                });

            var rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue("sub");

            if (!Guid.TryParse(rawId, out var adminId))
                return Results.Unauthorized();

            await using var transaction =
                await db.Database.BeginTransactionAsync();

            await db.Database.ExecuteSqlRawAsync(
                """LOCK TABLE "MembershipPlans" IN SHARE ROW EXCLUSIVE MODE""");

            var plan = await db.MembershipPlans
                .FirstOrDefaultAsync(x => x.Id == id && x.Code == MembershipPlan.RegistrationCode);

            if (plan is null)
                return Results.NotFound(new
                {
                    message = "Paket bulunamadı."
                });

            if (plan.UpdatedAtUtc != request.ExpectedUpdatedAtUtc)
                return Results.Conflict(new
                {
                    message = "Paket başka bir işlemle değiştirilmiş. Sayfayı yenileyiniz."
                });

            if (await db.MembershipOrders.AnyAsync(x =>
                x.Status == "pending" &&
                (x.FeaturesSnapshotJson == null ||
                 x.FeaturesSnapshotJson == "")))
                return Results.Conflict(new
                {
                    message = "Eski bekleyen siparişler incelenmeden paket ayarları değiştirilemez."
                });

            if (!request.IsActive)
                return Results.BadRequest(new
                {
                    message = "KOBİ üyeliği aktif kalmalıdır."
                });

            var previous = JsonSerializer.SerializeToElement(plan);
            var now = DateTime.UtcNow;

            plan.Name = name;
            plan.Description = description;
            plan.AnnualPrice = request.AnnualPrice;
            plan.ServiceLimit = request.ServiceLimit;
            plan.WorkLimit = request.WorkLimit;
            plan.IsRecommended = request.IsRecommended;
            plan.IsActive = request.IsActive;
            plan.CampaignEnabled = request.CampaignEnabled;
            plan.CampaignName = campaignName;
            plan.CampaignDiscountPercent = request.CampaignDiscountPercent;
            plan.CampaignStartsAtUtc = request.CampaignStartsAtUtc;
            plan.CampaignEndsAtUtc = request.CampaignEndsAtUtc;
            plan.MapVisibility = request.MapVisibility;
            plan.PhotoEnabled = request.PhotoEnabled;
            plan.VideoEnabled = request.VideoEnabled;
            plan.FeaturedBadgeEnabled = request.FeaturedBadgeEnabled;
            plan.SearchPriorityEnabled = request.SearchPriorityEnabled;
            plan.AdvancedStatisticsEnabled = request.AdvancedStatisticsEnabled;
            plan.CatalogCampaignEnabled = request.CatalogCampaignEnabled;
            plan.PrioritySupportEnabled = request.PrioritySupportEnabled;
            plan.UpdatedAtUtc = now;

            db.AdminAuditLogs.Add(new AdminAuditLog
            {
                AdminUserId = adminId,
                AdminEmail = principal.FindFirstValue(ClaimTypes.Email)
                    ?? principal.Identity?.Name ?? "unknown",
                Action = "accounting.membership_plan.save",
                EntityType = "membership_plan",
                EntityId = plan.Id.ToString(),
                EntityName = plan.Name,
                Details = JsonSerializer.Serialize(new
                {
                    Previous = previous,
                    Current = JsonSerializer.SerializeToElement(plan)
                }),
                CreatedAtUtc = now
            });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return Results.Ok(new
            {
                saved = true,
                planId = plan.Id,
                plan.UpdatedAtUtc
            });
        });

        group.MapGet("/invoices", async (AppDbContext db) =>
        {
            var invoices = await db.Invoices
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new
                {
                    x.Id,
                    x.MembershipOrderId,
                    x.Status,
                    x.InvoiceType,
                    x.InvoiceNumber,
                    x.InvoiceDate,
                    x.BillingSnapshotJson,
                    serviceSummary = ServiceSummary(
                        x.MembershipOrder.PlanCodeSnapshot,
                        x.MembershipOrder.OrderType,
                        x.ServiceDescription),
                    x.NetAmount,
                    x.VatRate,
                    x.VatAmount,
                    x.TotalAmount,
                    x.Currency,
                    x.InvoiceProvider,
                    x.Ettn,
                    x.CreatedAtUtc,
                    x.IssuedAtUtc,
                    x.MembershipOrder.ProviderId,
                    orderType = OperationType(x.MembershipOrder.OrderType),
                    x.MembershipOrder.PaidAtUtc
                })
                .ToListAsync();

            return Results.Ok(new { invoices });
        });

        group.MapGet("/invoices/export", ExportInvoicesAsync);

        group.MapPost("/invoices/{id:guid}/issue",
            MarkInvoiceIssuedAsync);

        group.MapGet("/payments", async (AppDbContext db) =>
        {
            var activePlans = ActiveMembershipPlans(db);
            var unreceived = UnreceivedCandidates(db, DateTime.UtcNow);
            var payments = await db.MembershipOrders
                .AsNoTracking()
                .Where(x => x.PaymentProvider == "bank_transfer" &&
                            x.Status != "expired")
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new
                {
                    orderId = x.Id,
                    x.UserId,
                    x.ProviderId,
                    orderType = OperationType(x.OrderType),
                    x.UpdatedAtUtc,
                    canMarkUnreceived = unreceived.Any(candidate => candidate.Id == x.Id),
                    canReview = x.Status == "pending" && x.PaymentStatus == "reported" &&
                        (x.OrderType == "initial" || x.OrderType == "renewal") &&
                        x.PlanCodeSnapshot == MembershipPlan.RegistrationCode &&
                        activePlans.Any(p => p.Id == x.PlanId),
                    x.ListAnnualPriceSnapshot,
                    x.EffectiveAnnualPriceSnapshot,
                    x.CampaignDiscountPercentSnapshot,
                    x.CampaignDiscountAmountSnapshot,
                    x.OriginalAmount,
                    x.DiscountAmount,
                    x.FinalAmount,
                    x.Currency,
                    x.Status,
                    x.PaymentStatus,
                    x.PaymentReference,
                    x.PaymentReviewNote,
                    x.CreatedAtUtc,
                    x.ExpiresAtUtc,
                    x.PaymentReportedAtUtc,
                    x.PaymentReviewedAtUtc,
                    x.PaidAtUtc,
                    x.BankAccountSnapshotJson
                })
                .ToListAsync();

            return Results.Ok(new { payments });
        });

        group.MapPost("/payments/{id:guid}/not-received", MarkUnreceivedAsync);

        group.MapPost("/payments/{id:guid}/approve",
            ApproveBankTransferAsync);

        group.MapGet("/bank-account", async (AppDbContext db) =>
        {
            var account = await db.BankAccountSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.IsActive);

            return Results.Ok(new { account });
        });

        group.MapGet("/invoice-settings", async (AppDbContext db) =>
        {
            var settings = await db.InvoiceSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == 1);

            return Results.Ok(new
            {
                settings = new
                {
                    VatRate = settings?.VatRate,
                    MembershipDescription = settings?.MembershipDescription
                        ?? new InvoiceSettings().MembershipDescription
                }
            });
        });

        group.MapPut("/invoice-settings", async (
            SaveInvoiceSettingsRequest request,
            ClaimsPrincipal principal,
            AppDbContext db) =>
        {
            var membershipDescription =
                request.MembershipDescription?.Trim() ?? "";

            if (membershipDescription.Length == 0 ||
                membershipDescription.Length > 250)
            {
                return Results.BadRequest(new
                {
                    message = "Hizmet açıklamalarını kontrol ediniz."
                });
            }

            if (request.VatRate.HasValue &&
                (request.VatRate.Value < 0 ||
                 request.VatRate.Value > 100 ||
                 decimal.Round(request.VatRate.Value, 2) != request.VatRate.Value))
            {
                return Results.BadRequest(new
                {
                    message = "KDV oranı 0 ile 100 arasında olmalıdır."
                });
            }

            var rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue("sub");

            if (!Guid.TryParse(rawId, out var adminId))
                return Results.Unauthorized();

            await using var transaction =
                await db.Database.BeginTransactionAsync();

            await db.Database.ExecuteSqlRawAsync(
                """LOCK TABLE "InvoiceSettings" IN SHARE ROW EXCLUSIVE MODE""");

            var settings = await db.InvoiceSettings
                .FirstOrDefaultAsync(x => x.Id == 1);

            var previous = settings is null
                ? null
                : JsonSerializer.Serialize(new
                {
                    settings.VatRate,
                    settings.MembershipDescription
                });

            if (settings is null)
            {
                settings = new InvoiceSettings();
                db.InvoiceSettings.Add(settings);
            }

            var now = DateTime.UtcNow;

            settings.VatRate = request.VatRate;
            settings.MembershipDescription = membershipDescription;
            settings.UpdatedByUserId = adminId;
            settings.UpdatedAtUtc = now;

            db.AdminAuditLogs.Add(new AdminAuditLog
            {
                AdminUserId = adminId,
                AdminEmail = principal.FindFirstValue(ClaimTypes.Email)
                    ?? principal.Identity?.Name ?? "unknown",
                Action = "accounting.invoice_settings.save",
                EntityType = "invoice_settings",
                EntityId = "1",
                EntityName = "Fatura Ayarları",
                Details = JsonSerializer.Serialize(new
                {
                    Previous = previous,
                    Current = new
                    {
                        settings.VatRate,
                        settings.MembershipDescription
                    }
                }),
                CreatedAtUtc = now
            });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return Results.Ok(new
            {
                settings = new
                {
                    settings.VatRate,
                    settings.MembershipDescription
                }
            });
        });

        group.MapPut("/bank-account", async (
            SaveBankAccountRequest request,
            ClaimsPrincipal principal,
            AppDbContext db) =>
        {
            var bankName = request.BankName?.Trim() ?? "";
            var accountHolder = request.AccountHolder?.Trim() ?? "";
            var iban = string.Concat((request.Iban ?? "")
                .Where(c => !char.IsWhiteSpace(c)))
                .ToUpperInvariant();

            if (bankName.Length == 0 || bankName.Length > 150 ||
                accountHolder.Length == 0 || accountHolder.Length > 250 ||
                !IsValidTurkishIban(iban))
            {
                return Results.BadRequest(new
                {
                    message = "Banka bilgilerini ve IBAN numarasını kontrol ediniz."
                });
            }

            var rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue("sub");

            if (!Guid.TryParse(rawId, out var adminId))
                return Results.Unauthorized();

            await using var transaction = await db.Database
                .BeginTransactionAsync();

            await db.Database.ExecuteSqlRawAsync(
                """LOCK TABLE "BankAccountSettings" IN SHARE ROW EXCLUSIVE MODE""");

            var account = await db.BankAccountSettings
                .FirstOrDefaultAsync(x => x.IsActive);

            if (account is null)
            {
                account = new BankAccountSettings { IsActive = true };
                db.BankAccountSettings.Add(account);
            }

            var now = DateTime.UtcNow;

            account.BankName = bankName;
            account.AccountHolder = accountHolder;
            account.Iban = iban;
            account.UpdatedByUserId = adminId;
            account.UpdatedAtUtc = now;

            db.AdminAuditLogs.Add(new AdminAuditLog
            {
                AdminUserId = adminId,
                AdminEmail = principal.FindFirstValue(ClaimTypes.Email)
                    ?? principal.Identity?.Name ?? "unknown",
                Action = "accounting.bank_account.save",
                EntityType = "bank_account",
                EntityId = account.Id.ToString(),
                EntityName = bankName,
                Details = "Banka hesap bilgileri güncellendi.",
                CreatedAtUtc = now
            });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return Results.Ok(new { account });
        });
    }

    private const string ExpiryEvent = "membership_order_expired";

    // Süre dolmuş olmalı. Banka kontrolü ayrıca yönetici tarafından doğrulanır.
    // Eski planlar için de geçerli. Ödeme onayı ayrı kurallara tabidir.
    private static IQueryable<MembershipOrder> UnreceivedCandidates(AppDbContext db, DateTime now) =>
        db.MembershipOrders.Where(o =>
            o.Status == "pending" && o.OrderType == "initial" &&
            o.PaymentProvider == "bank_transfer" && o.FinalAmount > 0 && o.Currency == "TRY" &&
            o.ExpiresAtUtc != null && o.ExpiresAtUtc <= now &&
            ((o.PaymentStatus == "reported" && o.PaymentReportedAtUtc != null) ||
             (o.PaymentStatus == "awaiting_transfer" && o.PaymentReportedAtUtc == null)) &&
            o.PaymentReference == null && o.PaidAtUtc == null && o.CompletedAtUtc == null &&
            o.PaymentReviewedAtUtc == null && o.PaymentReviewedByUserId == null &&
            o.PaymentReviewNote == null && o.ProviderId == null &&
            o.RenewalMembershipId == null && o.UpgradeMembershipId == null &&
            o.User.IsActive && o.User.DeletedAtUtc == null &&
            o.User.EmailVerifiedAtUtc != null && o.User.Email.Trim() != "" &&
            !db.Providers.Any(p => p.OwnerUserId == o.UserId) &&
            !db.ProviderMemberships.Any(m => m.UserId == o.UserId && m.IsActive) &&
            !db.Invoices.Any(i => i.MembershipOrderId == o.Id) &&
            !db.EmailOutbox.Any(e => e.MembershipOrderId == o.Id && e.EventType == ExpiryEvent));

    private sealed record UnreceivedRequest(
        bool BankChecked, string ExpectedPaymentStatus, DateTime ExpectedUpdatedAtUtc);

    private static async Task<IResult> MarkUnreceivedAsync(
        Guid id, UnreceivedRequest request, ClaimsPrincipal principal, AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub"), out var adminId))
            return Results.Unauthorized();

        if (!request.BankChecked || request.ExpectedUpdatedAtUtc.Kind != DateTimeKind.Utc ||
            request.ExpectedPaymentStatus is not ("reported" or "awaiting_transfer"))
            return Results.BadRequest(new { message = "Banka kontrolünü ve sipariş bilgilerini doğrulayın." });

        var userId = await db.MembershipOrders.AsNoTracking()
            .Where(x => x.Id == id).Select(x => (Guid?)x.UserId)
            .SingleOrDefaultAsync(cancellationToken);
        if (!userId.HasValue)
            return Results.NotFound();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Ödeme onayıyla aynı kilit sırası. Beklerken değişen sipariş için bildirim oluşturulmaz.
        var users = await db.Users
            .FromSqlInterpolated($@"SELECT * FROM ""Users"" WHERE ""Id"" = {userId.Value} FOR UPDATE")
            .AsNoTracking().ToListAsync(cancellationToken);
        var user = users.SingleOrDefault();
        var orders = await db.MembershipOrders
            .FromSqlInterpolated($@"SELECT * FROM ""MembershipOrders"" WHERE ""Id"" = {id} FOR UPDATE")
            .ToListAsync(cancellationToken);
        var order = orders.SingleOrDefault();
        var now = DateTime.UtcNow;
        if (user is null || string.IsNullOrWhiteSpace(user.Email) ||
            order is null || order.UserId != user.Id ||
            order.PaymentStatus != request.ExpectedPaymentStatus ||
            order.UpdatedAtUtc != request.ExpectedUpdatedAtUtc ||
            !await UnreceivedCandidates(db, now).AnyAsync(o => o.Id == id, cancellationToken))
            return Results.Conflict(new
            {
                message = "Sipariş değişti veya işlem için uygun değil. Listeyi yenileyin."
            });

        // Ödeme bildirimini, tutarı ve önceki belgeleri koru. Otomatik süre sonu ile aynı tekil olay.
        order.Status = "expired";
        order.PaymentReviewedAtUtc = now;
        order.PaymentReviewedByUserId = adminId;
        order.PaymentReviewNote = "Banka hareketleri kontrol edildi. Ödeme ulaşmadı.";
        order.UpdatedAtUtc = now;
        db.EmailOutbox.Add(new EmailOutbox
        {
            EventType = ExpiryEvent,
            MembershipOrderId = id,
            RecipientUserId = user.Id,
            ToEmail = user.Email.Trim(),
            RecipientName = user.DisplayName,
            Subject = "İşletme kaydınız hakkında",
            Heading = "İşletme kaydınız tamamlanamadı",
            Message = "İşletme kaydınız için beklenen ödeme banka hesabımıza ulaşmadığı için " +
                "işletme kaydınızı tamamlayamadık.\n\n" +
                "Kullanıcı hesabınız aktif. Mevcut giriş bilgilerinizle Neye İhtiyaç Var’ı " +
                "kullanmaya devam edebilirsiniz.\n\n" +
                "Ödemeyi yaptıysanız tekrar ödeme yapmadan önce destek@neyeihtiyacvar.com " +
                "adresinden bize ulaşın."
        });
        db.AdminAuditLogs.Add(new AdminAuditLog
        {
            AdminUserId = adminId,
            AdminEmail = principal.FindFirstValue(ClaimTypes.Email) ?? principal.Identity?.Name ?? "unknown",
            Action = "accounting.payment.not_received",
            EntityType = "membership_order",
            EntityId = id.ToString(),
            EntityName = "İşletme kaydı",
            Details = "Banka kontrolü sonrası sipariş kapatıldı. Bildirim kuyruğa alındı.",
            CreatedAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new { closed = true, emailQueued = true });
    }

    private static async Task<IResult> ApproveBankTransferAsync(
        Guid id,
        ApproveBankTransferRequest request,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        var rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        if (!Guid.TryParse(rawId, out var adminId))
            return Results.Unauthorized();

        var reference = request.PaymentReference?.Trim() ?? "";
        var note = request.Note?.Trim();

        if (reference.Length == 0 || reference.Length > 200 ||
            request.ReceivedAmount <= 0 || (note?.Length ?? 0) > 500)
            return Results.BadRequest(new
            {
                message = "Banka işlem bilgilerini kontrol ediniz."
            });

        var userId = await db.MembershipOrders.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => (Guid?)x.UserId)
            .FirstOrDefaultAsync();

        if (userId is null)
            return Results.NotFound();

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var users = await db.Users
            .FromSqlInterpolated($@"SELECT * FROM ""Users"" WHERE ""Id"" = {userId.Value} FOR UPDATE")
            .ToListAsync();

        var user = users.FirstOrDefault();

        if (user is null || !user.IsActive ||
            user.EmailVerifiedAtUtc is null)
            return Results.Conflict(new
            {
                message = "Kullanıcı hesabı ödeme onayına uygun değil."
            });

        var orders = await db.MembershipOrders
            .FromSqlInterpolated($@"SELECT * FROM ""MembershipOrders"" WHERE ""Id"" = {id} FOR UPDATE")
            .ToListAsync();

        var order = orders.FirstOrDefault();

        if (order is null)
            return Results.NotFound();

        if (order.OrderType is not ("initial" or "renewal") ||
            order.PlanCodeSnapshot != MembershipPlan.RegistrationCode)
            return Results.Conflict(new
            {
                message = "Sipariş ödeme onayına uygun değil."
            });

        if (order.PaymentStatus == "paid" &&
            order.Status == "completed")
        {
            if (order.PaymentReference != reference ||
                order.FinalAmount != request.ReceivedAmount)
                return Results.Conflict(new
                {
                    message = "Sipariş farklı ödeme bilgileriyle tamamlanmış."
                });

            return Results.Ok(new
            {
                completed = true,
                providerId = order.ProviderId
            });
        }

        if (order.Status != "pending" ||
            order.PaymentProvider != "bank_transfer" ||
            order.PaymentStatus != "reported" ||
            !await ActiveMembershipPlans(db).AnyAsync(p => p.Id == order.PlanId))
            return Results.Conflict(new
            {
                message = "Sipariş ödeme onayına uygun değil."
            });

        if (order.OriginalAmount <= 0m ||
            order.DiscountAmount < 0m ||
            order.FinalAmount <= 0m ||
            order.OriginalAmount - order.DiscountAmount != order.FinalAmount ||
            (order.DiscountAmount > 0m &&
             string.IsNullOrWhiteSpace(order.PromotionCode)))
            return Results.Conflict(new
            {
                message = "Sipariş fiyat ve indirim bilgileri doğrulanamadı."
            });

        var hasCampaignSnapshot =
            order.ListAnnualPriceSnapshot.HasValue ||
            order.EffectiveAnnualPriceSnapshot.HasValue ||
            order.CampaignDiscountPercentSnapshot.HasValue ||
            order.CampaignDiscountAmountSnapshot.HasValue ||
            order.CampaignNameSnapshot is not null;

        if (hasCampaignSnapshot)
        {
            var listPrice = order.ListAnnualPriceSnapshot;
            var effectivePrice = order.EffectiveAnnualPriceSnapshot;
            var campaignPercent = order.CampaignDiscountPercentSnapshot;
            var campaignDiscount = order.CampaignDiscountAmountSnapshot;

            if (listPrice is null || listPrice <= 0m ||
                effectivePrice is null || effectivePrice <= 0m ||
                campaignPercent is null || campaignPercent < 0m ||
                campaignPercent >= 100m ||
                campaignDiscount is null || campaignDiscount < 0m ||
                campaignDiscount != decimal.Round(
                    listPrice.Value * campaignPercent.Value / 100m,
                    2, MidpointRounding.AwayFromZero) ||
                listPrice - campaignDiscount != effectivePrice ||
                (campaignPercent > 0m &&
                 string.IsNullOrWhiteSpace(order.CampaignNameSnapshot)) ||
                order.OriginalAmount != effectivePrice)
                return Results.Conflict(new
                {
                    message = "Sipariş kampanya fiyat bilgileri doğrulanamadı."
                });
        }

        if (request.ReceivedAmount != order.FinalAmount)
            return Results.BadRequest(new
            {
                message = "Banka tutarı sipariş tutarıyla eşleşmiyor."
            });

        if (await db.MembershipOrders.AnyAsync(x =>
            x.Id != id &&
            x.PaymentProvider == "bank_transfer" &&
            x.PaymentReference == reference))
            return Results.Conflict(new
            {
                message = "Bu banka işlem referansı daha önce kullanılmış."
            });

        if (!NeyeIhtiyacVar.Api.Infrastructure.Membership
                .MembershipFeaturesSnapshotService.IsValid(
                    order.FeaturesSnapshotJson))
            return Results.Conflict(new
            {
                message = "Sipariş paket özellikleri eksik veya geçersiz. Yönetici incelemesi gerekiyor."
            });

        var promotionError =
            await PromotionConsumptionService.ConsumeAsync(
                db, order, user.DisplayName, user.Email);

        if (promotionError is not null)
            return promotionError;

        if (order.OrderType == "renewal")
        {
            var result = await ApproveMembershipRenewalAsync(
                db, order, adminId, principal, reference, note);

            if (result is not null)
                return result;

            try
            {
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is Npgsql.PostgresException pg &&
                      pg.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation)
            {
                return Results.Conflict(new
                {
                    message = "Benzersiz kayıt çakışması. Üyelik yenilenmedi."
                });
            }

            return Results.Ok(new
            {
                completed = true,
                orderId = order.Id,
                orderType = order.OrderType,
                providerId = order.ProviderId,
                membershipId = order.RenewalMembershipId,
                paymentStatus = order.PaymentStatus
            });
        }

        if (await db.Providers.AnyAsync(x =>
                x.OwnerUserId == user.Id) ||
            await db.ProviderMemberships.AnyAsync(x =>
                x.UserId == user.Id && x.IsActive))
            return Results.Conflict(new
            {
                message = "Bu hesaba ait işletme veya üyelik zaten var."
            });

        if (string.IsNullOrWhiteSpace(order.RegistrationDraftJson) ||
            string.IsNullOrWhiteSpace(order.BillingSnapshotJson) ||
            string.IsNullOrWhiteSpace(order.BankAccountSnapshotJson) ||
            string.IsNullOrWhiteSpace(order.PlanCodeSnapshot) ||
            string.IsNullOrWhiteSpace(order.PlanNameSnapshot) ||
            order.ServiceLimitSnapshot is null ||
            order.ServiceLimitSnapshot <= 0)
            return Results.Conflict(new
            {
                message = "Sipariş kayıt bilgileri eksik."
            });

        var legalRecords = await db.LegalAcceptances
            .AsNoTracking()
            .Where(x =>
                x.MembershipOrderId == id &&
                x.UserId == user.Id)
            .ToListAsync();

        if (!MembershipLegalVersion.HasRequiredDocuments(legalRecords))
            return Results.Conflict(new
            {
                message = "Sipariş sözleşme kayıtları eksik."
            });

        var draft = JsonSerializer.Deserialize<MembershipRegistrationDraft>(
            order.RegistrationDraftJson);

        if (draft is null)
            return Results.BadRequest();

        var workIds = draft.CategoryLibraryWorkIds ?? [];
        var groupIds = draft.CategoryServiceIds ?? [];

        var validWorkCount = await db.CategoryLibraryWorks.CountAsync(x =>
            workIds.Contains(x.Id) &&
            x.IsActive &&
            groupIds.Contains(x.CategoryServiceId) &&
            x.CategoryService.IsActive &&
            x.CategoryService.Category.IsActive);

        if (workIds.Length == 0 ||
            validWorkCount != workIds.Length)
            return Results.Conflict(new
            {
                message = "Siparişteki hizmet seçimleri yeniden incelenmeli."
            });

        var now = DateTime.UtcNow;

        var application = new ProviderApplication
        {
            OwnerUserId = user.Id,
            BusinessName = draft.BusinessName.Trim(),
            ShortDescription = string.Empty,
            CategorySlug = draft.CategorySlug,
            ServiceSlug = draft.ServiceSlug,
            CitySlug = draft.CitySlug,
            DistrictSlug = draft.DistrictSlug,
            PublicAddress = draft.PublicAddress,
            Latitude = draft.Latitude,
            Longitude = draft.Longitude,
            ApplicantName = draft.ApplicantName.Trim(),
            Phone = draft.PhoneNumber.Trim(),
            Whatsapp = draft.PhoneNumber.Trim(),
            Status = ProviderApplicationStatus.Pending,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.ProviderApplications.Add(application);

        var provider = new Provider
        {
            SourceApplicationId = application.Id,
            OwnerUserId = user.Id,
            Slug = $"{RegistrationValidationHelper.ToSlug(draft.BusinessName)}-{Guid.NewGuid().ToString("N")[..8]}",
            BusinessName = application.BusinessName,
            ShortDescription = string.Empty,
            CategorySlug = application.CategorySlug,
            ServiceSlug = application.ServiceSlug,
            AdditionalServices = [],
            CitySlug = application.CitySlug,
            DistrictSlug = application.DistrictSlug,
            PublicAddress = application.PublicAddress,
            Latitude = application.Latitude,
            Longitude = application.Longitude,
            PublicPhone = application.Phone,
            PublicWhatsapp = application.Whatsapp,
            PublicationStatus = PublicationStatus.Draft,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Providers.Add(provider);

        db.ProviderCategoryLibraryWorks.AddRange(
            workIds.Select(workId => new ProviderCategoryLibraryWork
            {
                ProviderId = provider.Id,
                CategoryLibraryWorkId = workId
            }));

        var membership = new ProviderMembership
        {
            ProviderId = provider.Id,
            UserId = user.Id,
            PlanId = order.PlanId,
            AnnualPriceSnapshot = order.OriginalAmount,
            ServiceLimitSnapshot = order.ServiceLimitSnapshot.Value,
            FeaturesSnapshotJson = order.FeaturesSnapshotJson,
            StartsAtUtc = now,
            ExpiresAtUtc = now.AddYears(1),
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.ProviderMemberships.Add(membership);

        user.Role = UserRole.Provider;
        user.UpdatedAtUtc = now;

        order.ProviderId = provider.Id;
        order.PaymentReference = reference;
        order.PaymentStatus = "paid";
        order.Status = "completed";
        order.PaidAtUtc = now;
        order.CompletedAtUtc = now;
        order.PaymentReviewedAtUtc = now;
        order.PaymentReviewedByUserId = adminId;
        order.PaymentReviewNote = note;
        order.UpdatedAtUtc = now;

        db.AdminAuditLogs.Add(new AdminAuditLog
        {
            AdminUserId = adminId,
            AdminEmail = principal.FindFirstValue(ClaimTypes.Email)
                ?? principal.Identity?.Name ?? "unknown",
            Action = "accounting.payment.approve",
            EntityType = "membership_order",
            EntityId = order.Id.ToString(),
            EntityName = provider.BusinessName,
            Details = "Havale/EFT ödemesi onaylandı.",
            CreatedAtUtc = now
        });

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is Npgsql.PostgresException pg &&
                  pg.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation)
        {
            return Results.Conflict(new
            {
                message = "Benzersiz kayıt çakışması. Ödeme onaylanmadı."
            });
        }

        return Results.Ok(new
        {
            completed = true,
            orderId = order.Id,
            applicationId = application.Id,
            providerId = provider.Id,
            membershipId = membership.Id,
            paymentStatus = order.PaymentStatus
        });
    }


    private static async Task<IResult?> ApproveMembershipRenewalAsync(
        AppDbContext db,
        MembershipOrder order,
        Guid adminId,
        ClaimsPrincipal principal,
        string reference,
        string? note)
    {
        var now = DateTime.UtcNow;

        if (order.RenewalMembershipId is null ||
            order.ProviderId is null ||
            order.EffectiveAnnualPriceSnapshot is null ||
            order.EffectiveAnnualPriceSnapshot <= 0m ||
            order.OriginalAmount != order.EffectiveAnnualPriceSnapshot ||
            order.MembershipStartsAtSnapshot is null ||
            order.MembershipExpiresAtSnapshot is null ||
            order.ServiceLimitSnapshot is null ||
            order.ServiceLimitSnapshot <= 0 ||
            string.IsNullOrWhiteSpace(order.PlanCodeSnapshot) ||
            string.IsNullOrWhiteSpace(order.PlanNameSnapshot) ||
            string.IsNullOrWhiteSpace(order.BillingSnapshotJson) ||
            string.IsNullOrWhiteSpace(order.BankAccountSnapshotJson))
            return Results.Conflict(new
            {
                message = "Üyelik yenileme sipariş bilgileri eksik."
            });

        var memberships = await db.ProviderMemberships
            .FromSqlInterpolated($@"SELECT * FROM ""ProviderMemberships""
                WHERE ""Id"" = {order.RenewalMembershipId.Value}
                FOR UPDATE")
            .ToListAsync();

        var membership = memberships.FirstOrDefault();

        if (membership is null ||
            membership.UserId != order.UserId ||
            membership.ProviderId != order.ProviderId ||
            membership.PlanId != order.PlanId ||
            !membership.IsActive)
            return Results.Conflict(new
            {
                message = "Mevcut üyelik siparişle eşleşmiyor."
            });

        var expiresAt = membership.ExpiresAtUtc
            ?? membership.StartsAtUtc.AddYears(1);

        if (membership.StartsAtUtc != order.MembershipStartsAtSnapshot ||
            expiresAt != order.MembershipExpiresAtSnapshot ||
            membership.StartsAtUtc > now)
            return Results.Conflict(new
            {
                message = "Üyelik dönemi değişmiş. Ödeme incelenmeli."
            });

        var provider = await db.Providers.AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == order.ProviderId &&
                x.OwnerUserId == order.UserId);

        if (provider is null)
            return Results.Conflict(new
            {
                message = "İşletme kaydı bulunamadı."
            });

        if (await db.ProviderMembershipPeriods.AnyAsync(x =>
            x.ProviderMembershipId == membership.Id &&
            x.AppliedAtUtc == null))
            return Results.Conflict(new
            {
                message = "Onaylanmış bir sonraki üyelik dönemi zaten var."
            });

        var legalRecords = await db.LegalAcceptances
            .AsNoTracking()
            .Where(x =>
                x.MembershipOrderId == order.Id &&
                x.UserId == order.UserId)
            .ToListAsync();

        if (!MembershipLegalVersion.HasRequiredDocuments(legalRecords) ||
            legalRecords.Any(x =>
                x.ActionType != "membership_renewal" ||
                x.FinalPrice != order.FinalAmount))
            return Results.Conflict(new
            {
                message = "Üyelik yenileme sözleşme kayıtları eksik."
            });

        if (await db.Invoices.AnyAsync(x =>
                x.MembershipOrderId == order.Id))
            return Results.Conflict(new
            {
                message = "Bu siparişe ait fatura kaydı zaten var."
            });

        var calculation =
            NeyeIhtiyacVar.Api.Infrastructure.Membership
                .MembershipRenewalService.Calculate(expiresAt, now);

        var period = new ProviderMembershipPeriod
        {
            ProviderMembershipId = membership.Id,
            MembershipOrderId = order.Id,
            PlanId = order.PlanId,
            StartsAtUtc = calculation.StartsAtUtc,
            ExpiresAtUtc = calculation.ExpiresAtUtc,
            AnnualPriceSnapshot = order.EffectiveAnnualPriceSnapshot.Value,
            PaidAmount = order.FinalAmount,
            ServiceLimitSnapshot = order.ServiceLimitSnapshot.Value,
            FeaturesSnapshotJson = order.FeaturesSnapshotJson,
            CreatedAtUtc = now,
            AppliedAtUtc = calculation.IsEarlyRenewal ? null : now
        };

        db.ProviderMembershipPeriods.Add(period);

        if (!calculation.IsEarlyRenewal)
        {
            membership.PlanId = period.PlanId;
            membership.StartsAtUtc = period.StartsAtUtc;
            membership.ExpiresAtUtc = period.ExpiresAtUtc;
            membership.AnnualPriceSnapshot = period.AnnualPriceSnapshot;
            membership.ServiceLimitSnapshot = period.ServiceLimitSnapshot;
            membership.FeaturesSnapshotJson = period.FeaturesSnapshotJson;
            membership.IsAdminGranted = false;
            membership.EndedAtUtc = null;
            membership.UpdatedAtUtc = now;
        }

        order.PaymentReference = reference;
        order.PaymentStatus = "paid";
        order.Status = "completed";
        order.PaidAtUtc = now;
        order.CompletedAtUtc = now;
        order.PaymentReviewedAtUtc = now;
        order.PaymentReviewedByUserId = adminId;
        order.PaymentReviewNote = note;
        order.UpdatedAtUtc = now;

        var settings = await db.Set<InvoiceSettings>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == 1)
            ?? new InvoiceSettings();

        var invoice = new Invoice
        {
            MembershipOrderId = order.Id,
            Status = "pending",
            BillingSnapshotJson = order.BillingSnapshotJson!,
            ServiceDescription = settings.MembershipDescription,
            TotalAmount = order.FinalAmount,
            Currency = order.Currency,
            InvoiceProvider = "manual",
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        NeyeIhtiyacVar.Api.Infrastructure
            .InvoiceCalculationService.ApplyVat(
                invoice, settings.VatRate);

        db.Invoices.Add(invoice);

        db.AdminAuditLogs.Add(new AdminAuditLog
        {
            AdminUserId = adminId,
            AdminEmail = principal.FindFirstValue(ClaimTypes.Email)
                ?? principal.Identity?.Name ?? "unknown",
            Action = "accounting.membership.renewal",
            EntityType = "membership_order",
            EntityId = order.Id.ToString(),
            EntityName = provider.BusinessName,
            Details = $"Üyelik yenilendi: {period.StartsAtUtc:O} - {period.ExpiresAtUtc:O}",
            CreatedAtUtc = now
        });

        return null;
    }

    private static async Task<IResult> ExportInvoicesAsync(
        string status,
        AppDbContext db,
        HttpContext context)
    {
        if (status != "pending" && status != "issued")
            return Results.BadRequest(new { message = "Geçersiz fatura durumu." });

        var invoices = await db.Invoices
            .AsNoTracking()
            .Include(x => x.MembershipOrder)
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync();

        using var workbook = new XLWorkbook();

        var sheet = workbook.Worksheets.Add(
            status == "pending"
                ? "Fatura Kesilecekler"
                : "Kesilen Faturalar");

        string[] headers =
        [
            "İşletme Adı",
            "Mükellef Türü",
            "Ad Soyad / Ticari Unvan",
            "T.C. Kimlik No",
            "Vergi Kimlik No",
            "Vergi Dairesi",
            "E-posta",
            "Telefon",
            "İl",
            "İlçe",
            "Fatura Adresi",
            "Hizmet Özeti",
            "Hizmet Türü",
            "İşlem Türü",
            "KDV Hariç Tutar",
            "KDV Oranı (%)",
            "KDV Tutarı",
            "KDV Dahil Toplam",
            "Ödeme Onay Tarihi",
            "Fatura Türü",
            "Fatura Numarası",
            "Fatura Tarihi",
            "Fatura Durumu"
        ];

        for (int i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        static string ReadValue(string? json, string key)
        {
            if (string.IsNullOrWhiteSpace(json))
                return "";

            using var document = JsonDocument.Parse(json);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return "";

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, key,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return property.Value.ValueKind == JsonValueKind.Null
                        ? ""
                        : property.Value.ToString();
                }
            }

            return "";
        }

        int row = 2;

        foreach (var invoice in invoices)
        {
            var order = invoice.MembershipOrder;
            var billing = invoice.BillingSnapshotJson;
            var billingType = ReadValue(billing, "BillingType");

            sheet.Cell(row, 1).Value =
                ReadValue(order.BankAccountSnapshotJson, "Description");

            sheet.Cell(row, 2).Value = billingType switch
            {
                "individual" => "Bireysel",
                "sole_proprietorship" => "Şahıs İşletmesi",
                "company" => "Şirket",
                _ => billingType
            };

            sheet.Cell(row, 3).Value =
                ReadValue(billing, "NameOrTitle");

            sheet.Cell(row, 4).Value =
                ReadValue(billing, "IdentityNumber");

            sheet.Cell(row, 5).Value =
                ReadValue(billing, "TaxNumber");

            sheet.Cell(row, 6).Value =
                ReadValue(billing, "TaxOffice");

            sheet.Cell(row, 7).Value =
                ReadValue(billing, "Email");

            sheet.Cell(row, 8).Value =
                ReadValue(billing, "Phone");

            sheet.Cell(row, 9).Value =
                ReadValue(billing, "City");

            sheet.Cell(row, 10).Value =
                ReadValue(billing, "District");

            sheet.Cell(row, 11).Value =
                ReadValue(billing, "Address");

            sheet.Cell(row, 12).Value = ServiceSummary(
                order.PlanCodeSnapshot, order.OrderType, invoice.ServiceDescription);
            sheet.Cell(row, 13).Value = "Dijital üyelik";
            sheet.Cell(row, 14).Value = OperationType(order.OrderType) switch
            {
                "initial" => "Yeni üyelik",
                "renewal" => "Üyelik yenileme",
                _ => "Üyelik işlemi"
            };

            if (invoice.NetAmount.HasValue)
                sheet.Cell(row, 15).Value = invoice.NetAmount.Value;

            if (invoice.VatRate.HasValue)
                sheet.Cell(row, 16).Value = invoice.VatRate.Value;

            if (invoice.VatAmount.HasValue)
                sheet.Cell(row, 17).Value = invoice.VatAmount.Value;

            sheet.Cell(row, 18).Value = invoice.TotalAmount;

            if (order.PaidAtUtc.HasValue)
                sheet.Cell(row, 19).Value =
                    order.PaidAtUtc.Value.AddHours(3);

            sheet.Cell(row, 20).Value = invoice.InvoiceType switch
            {
                "e-arsiv" => "e-Arşiv",
                "e-fatura" => "e-Fatura",
                _ => ""
            };

            sheet.Cell(row, 21).Value =
                invoice.InvoiceNumber ?? "";

            if (invoice.InvoiceDate.HasValue)
                sheet.Cell(row, 22).Value =
                    invoice.InvoiceDate.Value.Date;

            sheet.Cell(row, 23).Value =
                invoice.Status == "issued"
                    ? "Kesildi"
                    : "Bekliyor";

            row++;
        }

        var header = sheet.Range(1, 1, 1, headers.Length);

        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#17365D");

        sheet.SheetView.FreezeRows(1);

        sheet.Range(1, 1, row - 1, headers.Length)
            .SetAutoFilter();

        sheet.Columns(4, 5).Style.NumberFormat.Format = "@";
        sheet.Column(8).Style.NumberFormat.Format = "@";
        sheet.Column(21).Style.NumberFormat.Format = "@";

        sheet.Columns(15, 18).Style.NumberFormat.Format = "#,##0.00";
        sheet.Column(19).Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
        sheet.Column(22).Style.DateFormat.Format = "dd.MM.yyyy";

        sheet.Columns(1, headers.Length).Width = 24;
        sheet.Column(1).Width = 40;
        sheet.Column(3).Width = 40;
        sheet.Column(11).Width = 60;
        sheet.Column(12).Width = 48;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var prefix = status == "pending"
            ? "fatura-kesilecekler"
            : "kesilen-faturalar";

        context.Response.Headers.CacheControl = "no-store";

        return Results.File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{prefix}-{DateTime.UtcNow.AddHours(3):yyyy-MM-dd-HHmm}.xlsx");
    }

    private static async Task<IResult> MarkInvoiceIssuedAsync(
        Guid id,
        MarkInvoiceIssuedRequest request,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        var rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        if (!Guid.TryParse(rawId, out var adminId))
            return Results.Unauthorized();

        var invoiceNumber = request.InvoiceNumber?.Trim().ToUpperInvariant() ?? "";
        var invoiceType = request.InvoiceType?.Trim().ToLowerInvariant() ?? "";

        if (invoiceNumber.Length == 0 ||
            invoiceNumber.Length > 50 ||
            (invoiceType != "e-arsiv" && invoiceType != "e-fatura") ||
            request.InvoiceDate == default ||
            request.InvoiceDate > DateOnly.FromDateTime(
                DateTime.UtcNow.AddHours(3)))
            return Results.BadRequest(new
            {
                message = "Fatura bilgilerini kontrol ediniz."
            });

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var rows = await db.Invoices
            .FromSqlInterpolated($@"SELECT * FROM ""Invoices"" WHERE ""Id"" = {id} FOR UPDATE")
            .ToListAsync();

        var invoice = rows.FirstOrDefault();

        if (invoice is null)
            return Results.NotFound();

        var invoiceDate = request.InvoiceDate.ToDateTime(
            TimeOnly.MinValue, DateTimeKind.Utc);

        if (invoice.Status == "issued")
        {
            if (invoice.InvoiceNumber == invoiceNumber &&
                invoice.InvoiceType == invoiceType &&
                invoice.InvoiceDate == invoiceDate)
                return Results.Ok(new { invoice.Id, invoice.Status });

            return Results.Conflict(new
            {
                message = "Bu fatura daha önce kaydedilmiş."
            });
        }

        if (invoice.Status != "pending")
            return Results.Conflict(new
            {
                message = "Fatura onaylanmaya uygun değil."
            });

        if (await db.Invoices.AnyAsync(x =>
            x.Id != id && x.InvoiceNumber == invoiceNumber))
            return Results.Conflict(new
            {
                message = "Bu fatura numarası daha önce kullanılmış."
            });

        var now = DateTime.UtcNow;

        invoice.Status = "issued";
        invoice.InvoiceNumber = invoiceNumber;
        invoice.InvoiceType = invoiceType;
        invoice.InvoiceDate = invoiceDate;
        invoice.IssuedByUserId = adminId;
        invoice.IssuedAtUtc = now;
        invoice.UpdatedAtUtc = now;

        db.AdminAuditLogs.Add(new AdminAuditLog
        {
            AdminUserId = adminId,
            AdminEmail = principal.FindFirstValue(ClaimTypes.Email)
                ?? principal.Identity?.Name ?? "unknown",
            Action = "accounting.invoice.issue",
            EntityType = "invoice",
            EntityId = invoice.Id.ToString(),
            EntityName = invoiceNumber,
            Details = "Kesilen fatura muhasebe sistemine kaydedildi.",
            CreatedAtUtc = now
        });

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is Npgsql.PostgresException pg &&
                  pg.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation)
        {
            return Results.Conflict(new
            {
                message = "Fatura numarası kayıt çakışması."
            });
        }

        return Results.Ok(new
        {
            invoice.Id,
            invoice.Status,
            invoice.InvoiceNumber,
            invoice.InvoiceDate
        });
    }

    private static bool IsValidTurkishIban(string iban)
    {
        if (iban.Length != 26 || !iban.StartsWith("TR") ||
            iban.Skip(2).Any(c => c < '0' || c > '9'))
            return false;

        var rearranged = iban[4..] + iban[..4];
        var remainder = 0;

        foreach (var c in rearranged)
        {
            remainder = c >= 'A' && c <= 'Z'
                ? (remainder * 100 + c - 'A' + 10) % 97
                : (remainder * 10 + c - '0') % 97;
        }

        return remainder == 1;
    }
}

public sealed record SaveBankAccountRequest(
    string? BankName,
    string? AccountHolder,
    string? Iban);

public sealed record ApproveBankTransferRequest(
    decimal ReceivedAmount,
    string? PaymentReference,
    string? Note);

public sealed record MarkInvoiceIssuedRequest(
    string? InvoiceNumber,
    string? InvoiceType,
    DateOnly InvoiceDate);

public sealed record SaveInvoiceSettingsRequest(
    decimal? VatRate,
    string? MembershipDescription);
