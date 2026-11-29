using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Email;

namespace NeyeIhtiyacVar.Api.Endpoints;

public static class ProviderApplicationEndpoints
{
    public static IEndpointRouteBuilder MapProviderApplicationEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/provider-applications");

        group.MapPost("/", async (
            CreateProviderApplication request,
            AppDbContext dbContext,
            ILoggerFactory loggerFactory,
            IServiceScopeFactory scopeFactory) =>
        {
            var errors = await ValidateAsync(request, dbContext);

            if (errors.Count > 0)
            {
                return Results.BadRequest(new
                {
                    message = "Gönderilen başvuru bilgileri geçerli değil.",
                    errors
                });
            }

            var moderation = ProviderContentModeration.Check(
                request.BusinessName,
                request.ShortDescription,
                request.PublicAddress,
                request.Note);

            var application = new ProviderApplication
            {
                BusinessName = request.BusinessName.Trim(),
                ShortDescription = request.ShortDescription.Trim(),
                CategorySlug = request.CategorySlug.Trim(),
                ServiceSlug = request.ServiceSlug.Trim(),
                CitySlug = request.CitySlug.Trim(),
                DistrictSlug = request.DistrictSlug.Trim(),
                PublicAddress = request.PublicAddress?.Trim(),
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                ApplicantName = request.ApplicantName.Trim(),
                Phone = request.Phone.Trim(),
                Whatsapp = Optional(request.Whatsapp),
                Note = Optional(request.Note),
                Status = ProviderApplicationStatus.Pending,
                ReviewNote = moderation.RequiresReview
                    ? "Otomatik içerik kontrolü: şüpheli içerik tespit edildi. Yönetici incelemesi zorunludur."
                    : null
            };

            dbContext.ProviderApplications.Add(application);
            await dbContext.SaveChangesAsync();

            try
            {
                using var scope = scopeFactory.CreateScope();
                var notificationDbContext =
                    scope.ServiceProvider.GetRequiredService<AppDbContext>();

                await AdminApplicationEmailQueue.EnqueueAsync(
                    notificationDbContext,
                    application,
                    scope.ServiceProvider.GetRequiredService<IHostEnvironment>());
            }
            catch (Exception ex)
            {
                loggerFactory.CreateLogger("ProviderApplicationEndpoints").LogError(
                    ex,
                    "İşletme başvurusu yönetici e-posta kuyruğuna eklenemedi. ApplicationId: {ApplicationId}",
                    application.Id);
            }

            try
            {
                using var pushScope = scopeFactory.CreateScope();
                var pushDbContext =
                    pushScope.ServiceProvider.GetRequiredService<AppDbContext>();

                await AdminApplicationPushQueue.EnqueueAsync(
                    pushDbContext,
                    application);
            }
            catch (Exception ex)
            {
                loggerFactory.CreateLogger("ProviderApplicationEndpoints").LogError(
                    ex,
                    "İşletme başvurusu yönetici Push kuyruğuna eklenemedi. ApplicationId: {ApplicationId}",
                    application.Id);
            }

            return Results.Created(
                $"/api/provider-applications/{application.Id}",
                new
                {
                    application.Id,
                    status = application.Status.ToString().ToLowerInvariant(),
                    application.CreatedAtUtc
                });
        });

        return app;
    }

    public static IEndpointRouteBuilder MapAdminProviderWorkflowEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin");

        group.MapGet("/provider-applications", async (
            string? status,
            AppDbContext dbContext) =>
        {
            var query = dbContext.ProviderApplications.AsNoTracking();

            if (string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x =>
                    x.Status == ProviderApplicationStatus.Pending);
            }
            else if (Enum.TryParse<ProviderApplicationStatus>(
                status,
                true,
                out var parsedStatus))
            {
                query = query.Where(x => x.Status == parsedStatus);
            }

            var items = await query
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new
                {
                    x.Id,
                    ProviderId = dbContext.Providers
                        .Where(p => p.SourceApplicationId == x.Id)
                        .Select(p => (Guid?)p.Id)
                        .FirstOrDefault(),
                    ProviderSlug = dbContext.Providers
                        .Where(p => p.SourceApplicationId == x.Id)
                        .Select(p => p.Slug)
                        .FirstOrDefault(),
                    x.BusinessName,
                    x.ShortDescription,
                    x.CategorySlug,
                    x.ServiceSlug,
                    x.CitySlug,
                    x.DistrictSlug,
                    x.ApplicantName,
                    Promotion = dbContext.PromotionUsages
                        .Where(u => dbContext.ProviderMemberships.Any(m =>
                            m.Provider.SourceApplicationId == x.Id &&
                            u.UserId == m.UserId &&
                            m.Plan != null &&
                            u.PlanCode == m.Plan.Code &&
                            u.UsedAtUtc >= m.StartsAtUtc.AddMinutes(-5) &&
                            u.UsedAtUtc <= m.StartsAtUtc.AddMinutes(5)))
                        .OrderByDescending(u => u.UsedAtUtc)
                        .Select(u => new
                        {
                            u.PlanCode,
                            u.OriginalPrice,
                            u.DiscountAmount,
                            u.FinalPrice,
                            u.PaymentStatus,
                            u.UsedAtUtc,
                            PromotionCode = dbContext.PromotionCodes
                                .Where(c => c.Id == u.PromotionCodeId)
                                .Select(c => c.Code)
                                .FirstOrDefault(),
                            CampaignName = dbContext.PromotionCampaigns
                                .Where(c => c.Id == u.CampaignId)
                                .Select(c => c.Name)
                                .FirstOrDefault()
                        })
                        .FirstOrDefault(),
                    Payment = dbContext.MembershipOrders
                        .Where(o =>
                            o.Provider != null &&
                            o.Provider.SourceApplicationId == x.Id &&
                            o.OrderType == "initial" &&
                            o.Status == "completed" &&
                            o.PaymentStatus == "paid")
                        .OrderByDescending(o => o.PaidAtUtc)
                        .Select(o => new
                        {
                            o.OrderType,
                            o.PaymentProvider,
                            o.PaymentStatus,
                            o.PaymentReference,
                            o.OriginalAmount,
                            o.DiscountAmount,
                            o.FinalAmount,
                            o.Currency,
                            o.PaidAtUtc,
                            o.PaymentReviewedAtUtc
                        })
                        .FirstOrDefault(),
                    Membership = dbContext.ProviderMemberships
                        .Where(m => m.Provider.SourceApplicationId == x.Id)
                        .Select(m => new
                        {
                            m.IsActive,
                            m.StartsAtUtc,
                            m.ExpiresAtUtc,
                            m.CreatedAtUtc,
                            m.AnnualPriceSnapshot,
                            PlanCode = m.Plan != null ? m.Plan.Code : null,
                            PlanName = m.Plan != null ? m.Plan.Name : null
                        })
                        .FirstOrDefault(),
                    x.Phone,
                    x.Whatsapp,
                    x.Note,
                    Email = dbContext.Providers
                        .Where(p => p.SourceApplicationId == x.Id && p.OwnerUserId != null)
                        .Join(
                            dbContext.Users,
                            p => p.OwnerUserId,
                            u => (Guid?)u.Id,
                            (p, u) => u.Email)
                        .FirstOrDefault(),
                    AdditionalServices = dbContext.Providers
                        .Where(p => p.SourceApplicationId == x.Id)
                        .Select(p => p.AdditionalServices)
                        .FirstOrDefault() ?? Array.Empty<string>(),
                    EmailVerified = dbContext.Providers
                        .Where(p => p.SourceApplicationId == x.Id && p.OwnerUserId != null)
                        .Join(
                            dbContext.Users,
                            p => p.OwnerUserId,
                            u => (Guid?)u.Id,
                            (p, u) => u.EmailVerifiedAtUtc)
                        .FirstOrDefault() != null,
                    PhoneVerified = dbContext.Providers
                        .Where(p => p.SourceApplicationId == x.Id && p.OwnerUserId != null)
                        .Join(
                            dbContext.Users,
                            p => p.OwnerUserId,
                            u => (Guid?)u.Id,
                            (p, u) => u.PhoneVerifiedAtUtc)
                        .FirstOrDefault() != null,
                    status = x.Status.ToString().ToLowerInvariant(),
                    x.ReviewNote,
                    x.ReviewedAtUtc,
                    x.CreatedAtUtc,
                    x.UpdatedAtUtc,
                    x.Version
                })
                .ToListAsync();

            return Results.Ok(items);
        });

        group.MapPost("/provider-applications/{id:guid}/approve", async (
            Guid id,
            ReviewProviderApplication request,
            AppDbContext dbContext) =>
        {
            var application = await dbContext.ProviderApplications
                .FirstOrDefaultAsync(x => x.Id == id);

            if (application is null)
            {
                return Results.NotFound(new
                {
                    message = "İşletme başvurusu bulunamadı."
                });
            }

            if (application.Status == ProviderApplicationStatus.Approved)
            {
                var existing = await dbContext.Providers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.SourceApplicationId == application.Id);

                return Results.Ok(new
                {
                    application.Id,
                    status = application.Status.ToString().ToLowerInvariant(),
                    providerId = existing?.Id,
                    providerSlug = existing?.Slug
                });
            }

            if (application.Status == ProviderApplicationStatus.Rejected)
            {
                return Results.BadRequest(new
                {
                    message = "Reddedilmiş başvuru doğrudan onaylanamaz."
                });
            }

            var providerExists = await dbContext.Providers
                .AnyAsync(x => x.SourceApplicationId == application.Id);

            Provider? provider = null;

            if (providerExists)
            {
                provider = await dbContext.Providers
                    .FirstAsync(x => x.SourceApplicationId == application.Id);

                if (!provider.Latitude.HasValue &&
                    !provider.Longitude.HasValue &&
                    application.Latitude.HasValue &&
                    application.Longitude.HasValue)
                {
                    provider.Latitude = application.Latitude;
                    provider.Longitude = application.Longitude;

                    if (string.IsNullOrWhiteSpace(provider.PublicAddress))
                    {
                        provider.PublicAddress = application.PublicAddress;
                    }

                    provider.UpdatedAtUtc = DateTime.UtcNow;
                    provider.Version++;
                }
            }

            if (!providerExists)
            {
                var baseSlug = ToSlug(application.BusinessName);
                var slug = await CreateUniqueProviderSlugAsync(
                    baseSlug,
                    dbContext);

                provider = new Provider
                {
                    SourceApplicationId = application.Id,
                    OwnerUserId = application.OwnerUserId,
                    Slug = slug,
                    BusinessName = application.BusinessName,
                    ShortDescription = application.ShortDescription,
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
                    CreatedAtUtc = DateTime.UtcNow,
                    UpdatedAtUtc = DateTime.UtcNow,
                    Version = 0
                };

                dbContext.Providers.Add(provider);
            }

            application.Status = ProviderApplicationStatus.Approved;
            application.ReviewNote = Optional(request.ReviewNote);
            application.ReviewedAtUtc = DateTime.UtcNow;
            application.UpdatedAtUtc = DateTime.UtcNow;
            application.Version++;

            if (provider is not null)
            {
                var paidOrders = await dbContext.MembershipOrders
                    .Where(x => x.ProviderId == provider.Id &&
                                x.OrderType == "initial" &&
                                x.Status == "completed" &&
                                x.PaymentStatus == "paid" &&
                                x.FinalAmount > 0)
                    .ToListAsync();

                foreach (var order in paidOrders)
                {
                    if (string.IsNullOrWhiteSpace(order.BillingSnapshotJson))
                        return Results.Conflict(new
                        {
                            message = "Fatura bilgileri eksik."
                        });

                    if (await dbContext.Invoices.AnyAsync(x =>
                        x.MembershipOrderId == order.Id))
                        continue;

                    var invoice = new Invoice
                    {
                        MembershipOrderId = order.Id,
                        Status = "pending",
                        BillingSnapshotJson = order.BillingSnapshotJson,
                        TotalAmount = order.FinalAmount,
                        Currency = order.Currency,
                        InvoiceProvider = "manual",
                        CreatedAtUtc = DateTime.UtcNow,
                        UpdatedAtUtc = DateTime.UtcNow
                    };

                    var invoiceSettings = await dbContext.InvoiceSettings
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x => x.Id == 1)
                        ?? new InvoiceSettings();

                    invoice.ServiceDescription =
                        invoiceSettings.MembershipDescription;

                    InvoiceCalculationService.ApplyVat(
                        invoice, invoiceSettings.VatRate);

                    dbContext.Invoices.Add(invoice);
                }
            }

            await dbContext.SaveChangesAsync();

            provider ??= await dbContext.Providers
                .AsNoTracking()
                .FirstAsync(x => x.SourceApplicationId == application.Id);

            return Results.Ok(new
            {
                application.Id,
                status = application.Status.ToString().ToLowerInvariant(),
                providerId = provider.Id,
                providerSlug = provider.Slug,
                providerStatus = provider.PublicationStatus.ToString().ToLowerInvariant()
            });
        });

        group.MapPost("/provider-applications/{id:guid}/reject", async (
            Guid id,
            ReviewProviderApplication request,
            AppDbContext dbContext) =>
        {
            var application = await dbContext.ProviderApplications
                .FirstOrDefaultAsync(x => x.Id == id);

            if (application is null)
            {
                return Results.NotFound(new
                {
                    message = "İşletme başvurusu bulunamadı."
                });
            }

            if (application.Status == ProviderApplicationStatus.Approved)
            {
                return Results.BadRequest(new
                {
                    message = "Onaylanmış başvuru reddedilemez."
                });
            }

            application.Status = ProviderApplicationStatus.Rejected;
            application.ReviewNote = Optional(request.ReviewNote);
            application.ReviewedAtUtc = DateTime.UtcNow;
            application.UpdatedAtUtc = DateTime.UtcNow;
            application.Version++;

            await dbContext.SaveChangesAsync();

            return Results.Ok(new
            {
                application.Id,
                status = application.Status.ToString().ToLowerInvariant()
            });
        });

        group.MapGet("/providers", async (
            string? status,
            bool? isActive,
            AppDbContext dbContext) =>
        {
            var query = dbContext.Providers.AsNoTracking();

            var activeFilter = isActive ?? true;
            query = query.Where(x => x.IsActive == activeFilter);

            if (!string.IsNullOrWhiteSpace(status) &&
                Enum.TryParse<PublicationStatus>(
                    status,
                    true,
                    out var parsedStatus))
            {
                query = query.Where(x => x.PublicationStatus == parsedStatus);
            }

            var items = await query
                .OrderByDescending(x => x.UpdatedAtUtc)
                .Select(x => new
                {
                    x.Id,
                    x.SourceApplicationId,
                    x.Slug,
                    x.BusinessName,
                    x.ShortDescription,
                    x.Description,
                    x.CategorySlug,
                    x.ServiceSlug,
                    x.AdditionalCategorySlug,
                    x.AdditionalServices,
                    x.CitySlug,
                    x.DistrictSlug,
                    x.PublicPhone,
                    x.PublicWhatsapp,
                    x.PublicAddress,
                    x.WorkingHours,
                    x.ExperienceYears,
                    x.ShowcaseStartedAtUtc,
                    x.ShowcaseExpiresAtUtc,
                    x.EmergencyService,
                    x.OnsiteService,
                    publicationStatus = x.PublicationStatus.ToString().ToLowerInvariant(),
                    x.PublishedAtUtc,
                    x.CreatedAtUtc,
                    x.UpdatedAtUtc,
                    x.IsActive,
                    x.Version
                })
                .ToListAsync();

            return Results.Ok(items);
        });

        group.MapPut("/providers/{id:guid}", async (
            Guid id,
            UpdateProvider request,
            AppDbContext dbContext) =>
        {
            var provider = await dbContext.Providers
                .FirstOrDefaultAsync(x => x.Id == id);

            if (provider is null)
            {
                return Results.NotFound(new
                {
                    message = "İşletme profili bulunamadı."
                });
            }

            if (provider.Version != request.ExpectedVersion)
            {
                return Results.Conflict(new
                {
                    message = "Profil başka bir işlemle değişti. Sayfayı yenileyip tekrar deneyin."
                });
            }

            if (string.IsNullOrWhiteSpace(request.ShortDescription))
            {
                return Results.BadRequest(new
                {
                    message = "Kısa açıklama boş bırakılamaz."
                });
            }

            if (request.ShortDescription.Trim().Length > 300)
            {
                return Results.BadRequest(new
                {
                    message = "Kısa açıklama en fazla 300 karakter olabilir."
                });
            }

            // Eski kategori doğrulamaları bu işlemde uygulanmaz.
            // A-B-C hizmetleri ayrı endpoint üzerinden yönetilir.

            provider.BusinessName = request.BusinessName.Trim();
            provider.ShortDescription = request.ShortDescription.Trim();
            provider.Description = Optional(request.Description);
            // Kategori ve hizmet kayıtları ayrı ABC editöründen yönetilir.
            // Genel işletme bilgileri güncellenirken mevcut hizmetler korunur.
            provider.CitySlug = request.CitySlug.Trim();
            provider.DistrictSlug = request.DistrictSlug.Trim();
            provider.PublicPhone = Optional(request.PublicPhone);
            provider.PublicWhatsapp = Optional(request.PublicWhatsapp);
            provider.PublicAddress = Optional(request.PublicAddress);
            provider.WorkingHours = Optional(request.WorkingHours);
            provider.ExperienceYears = request.ExperienceYears;
            provider.EmergencyService = request.EmergencyService;
            provider.OnsiteService = request.OnsiteService;
            provider.UpdatedAtUtc = DateTime.UtcNow;
            provider.Version++;

            await dbContext.SaveChangesAsync();

            return Results.Ok(ToAdminProvider(provider));
        });

        group.MapPost("/providers/{id:guid}/status", async (
            Guid id,
            ProviderActiveStatusRequest request,
            ClaimsPrincipal principal,
            AppDbContext dbContext) =>
        {
            var provider = await dbContext.Providers
                .FirstOrDefaultAsync(x => x.Id == id);

            if (provider is null)
            {
                return Results.NotFound(new
                {
                    message = "İşletme profili bulunamadı."
                });
            }

            if (provider.IsActive == request.IsActive)
            {
                return Results.Ok(ToAdminProvider(provider));
            }

            provider.IsActive = request.IsActive;
            provider.UpdatedAtUtc = DateTime.UtcNow;
            provider.Version++;

            var statusAdminUserIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            Guid? statusAdminUserId = Guid.TryParse(statusAdminUserIdValue, out var parsedStatusAdminId)
                ? parsedStatusAdminId
                : null;

            dbContext.AdminAuditLogs.Add(new AdminAuditLog
            {
                AdminUserId = statusAdminUserId,
                AdminEmail = principal.FindFirstValue(ClaimTypes.Email) ?? principal.Identity?.Name ?? "unknown",
                Action = request.IsActive ? "provider.activate" : "provider.deactivate",
                EntityType = "provider",
                EntityId = provider.Id.ToString(),
                EntityName = provider.BusinessName,
                Details = request.IsActive
                    ? $"Isletme aktif edildi: {provider.BusinessName}"
                    : $"Isletme pasife alindi: {provider.BusinessName}",
                CreatedAtUtc = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();

            return Results.Ok(ToAdminProvider(provider));
        });
        group.MapPost("/providers/{id:guid}/publish", async (
            Guid id,
            VersionRequest request,
            AppDbContext dbContext,
            IHostEnvironment environment) =>
        {
            var provider = await dbContext.Providers
                .FirstOrDefaultAsync(x => x.Id == id);

            if (provider is null)
            {
                return Results.NotFound(new
                {
                    message = "İşletme profili bulunamadı."
                });
            }

            if (provider.Version != request.ExpectedVersion)
            {
                return Results.Conflict(new
                {
                    message = "Profil başka bir işlemle değişti."
                });
            }

            if (provider.PublicationStatus == PublicationStatus.Published)
            {
                return Results.Ok(ToAdminProvider(provider));
            }

            if (provider.OwnerUserId is not null)
            {
                var ownerVerification = await dbContext.Users
                    .AsNoTracking()
                    .Where(x =>
                        x.Id == provider.OwnerUserId.Value &&
                        x.IsActive)
                    .Select(x => new
                    {
                        x.EmailVerifiedAtUtc,
                        x.PhoneVerifiedAtUtc
                    })
                    .FirstOrDefaultAsync();

                if (ownerVerification is null ||
                    ownerVerification.EmailVerifiedAtUtc is null)
                {
                    return Results.BadRequest(new
                    {
                        code = "business_verification_required",
                        message = "İşletme yayına alınmadan önce hesap sahibinin e-posta doğrulamasını tamamlaması gerekir."
                    });
                }
            }

            var moderation = ProviderContentModeration.Check(
                provider.BusinessName,
                provider.ShortDescription,
                provider.Description,
                provider.PublicAddress,
                provider.WorkingHours);

            if (moderation.RequiresReview)
            {
                return Results.BadRequest(new
                {
                    code = "provider_content_review_required",
                    message = "İşletme profilinde yönetici incelemesi gerektiren içerik bulundu. İçerik düzeltilmeden yayınlanamaz."
                });
            }

            var publishedAtUtc = DateTime.UtcNow;

            provider.PublicationStatus = PublicationStatus.Published;
            provider.PublishedAtUtc = publishedAtUtc;
            provider.UpdatedAtUtc = publishedAtUtc;
            provider.Version++;

            if (provider.FirstPublishedAtUtc is null)
            {
                provider.FirstPublishedAtUtc = publishedAtUtc;

                await MembershipEmailQueue.EnqueueWelcomeAsync(
                    dbContext, provider, environment);
            }

            try
            {
                await dbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Results.Conflict(new
                {
                    message = "Profil başka bir işlemle değişti."
                });
            }

            var matchingNeeds = await dbContext.NeedRequests
                .AsNoTracking()
                .Where(x =>
                    x.IsActive &&
                    x.OwnerUserId != null &&
                    x.Status == NeedStatus.Open &&
                    (x.TrackingExpiresAtUtc == null || x.TrackingExpiresAtUtc > publishedAtUtc) &&
                    x.CitySlug == provider.CitySlug &&
                    x.DistrictSlug == provider.DistrictSlug &&
                    (
                        x.ServiceSlug == provider.ServiceSlug ||
                        (
                            x.ServiceSlug != null &&
                            provider.AdditionalServices.Contains(x.ServiceSlug)
                        )
                    ))
                .Select(x => new
                {
                    x.Id,
                    UserId = x.OwnerUserId!.Value,
                    x.Title
                })
                .ToListAsync();

            if (matchingNeeds.Count > 0)
            {
                const string eventType = "need.provider-match";

                var matchingNeedIds = matchingNeeds
                    .Select(x => x.Id.ToString())
                    .ToArray();

                var existingLinks = await dbContext.Notifications
                    .AsNoTracking()
                    .Where(x =>
                        x.EventType == eventType &&
                        matchingNeeds.Select(n => n.UserId).Contains(x.UserId) &&
                        x.Link != null)
                    .Select(x => new
                    {
                        x.UserId,
                        x.Link
                    })
                    .ToListAsync();

                var existingKeys = existingLinks
                    .Select(x => $"{x.UserId:N}|{x.Link}")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                foreach (var need in matchingNeeds)
                {
                    var link =
                        $"/kesfet?q={Uri.EscapeDataString(need.Title)}" +
                        $"&needId={need.Id}" +
                        $"&provider={Uri.EscapeDataString(provider.Slug)}";

                    var key = $"{need.UserId:N}|{link}";

                    if (existingKeys.Contains(key))
                    {
                        continue;
                    }

                    dbContext.Notifications.Add(new Notification
                    {
                        UserId = need.UserId,
                        EventType = eventType,
                        Title = "Talebine uygun işletme bulundu",
                        Message =
                            $"{provider.BusinessName} \"{need.Title}\" talebinizi karşılayabilir. Uygun işletmeleri görmek için dokunun.",
                        Link = link,
                        IsRead = false,
                        CreatedAtUtc = publishedAtUtc
                    });

                    existingKeys.Add(key);
                }

                await dbContext.SaveChangesAsync();
            }

            return Results.Ok(ToAdminProvider(provider));
        });

        group.MapPost("/providers/{id:guid}/unpublish", async (
            Guid id,
            VersionRequest request,
            AppDbContext dbContext) =>
        {
            var provider = await dbContext.Providers
                .FirstOrDefaultAsync(x => x.Id == id);

            if (provider is null)
            {
                return Results.NotFound(new
                {
                    message = "İşletme profili bulunamadı."
                });
            }

            if (provider.Version != request.ExpectedVersion)
            {
                return Results.Conflict(new
                {
                    message = "Profil başka bir işlemle değişti."
                });
            }

            provider.PublicationStatus = PublicationStatus.Unpublished;
            provider.UpdatedAtUtc = DateTime.UtcNow;
            provider.Version++;

            await dbContext.SaveChangesAsync();

            return Results.Ok(ToAdminProvider(provider));
        });

        return app;
    }

    private static async Task<Dictionary<string, string[]>> ValidateAsync(
        CreateProviderApplication request,
        AppDbContext dbContext)
    {
        var errors = new Dictionary<string, string[]>();

        Required(errors, "businessName", request.BusinessName, 200, "İşletme adı");
        Required(errors, "shortDescription", request.ShortDescription, 300, "Kısa açıklama");
        Required(errors, "categorySlug", request.CategorySlug, 100, "Kategori");
        Required(errors, "serviceSlug", request.ServiceSlug, 150, "Hizmet");
Required(errors, "citySlug", request.CitySlug, 100, "İl");
        Required(errors, "districtSlug", request.DistrictSlug, 100, "İlçe");
        Required(errors, "applicantName", request.ApplicantName, 150, "Başvuran adı");
        Required(errors, "phone", request.Phone, 30, "Telefon");

        if (errors.Count > 0)
        {
            return errors;
        }

        var categoryExists = await dbContext.Categories
            .AsNoTracking()
            .AnyAsync(x => x.Slug == request.CategorySlug && x.IsActive);

        if (!categoryExists)
        {
            errors["categorySlug"] = ["Geçerli bir kategori seçin."];
        }

        var city = await dbContext.Cities
            .AsNoTracking()
            .Include(x => x.Districts)
            .FirstOrDefaultAsync(x => x.Slug == request.CitySlug && x.IsActive);

        if (city is null)
        {
            errors["citySlug"] = ["Geçerli bir il seçin."];
        }
        else if (!city.Districts.Any(x =>
                     x.Slug == request.DistrictSlug &&
                     x.IsActive))
        {
            errors["districtSlug"] = ["Seçilen ilçenin ile ait olduğunu kontrol edin."];
        }

        return errors;
    }

    private static void Required(
        Dictionary<string, string[]> errors,
        string key,
        string? value,
        int maxLength,
        string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[key] = [$"{label} zorunludur."];
        }
        else if (value.Trim().Length > maxLength)
        {
            errors[key] = [$"{label} en fazla {maxLength} karakter olabilir."];
        }
    }

    private static string? Optional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static async Task<string> CreateUniqueProviderSlugAsync(
        string baseSlug,
        AppDbContext dbContext)
    {
        if (string.IsNullOrWhiteSpace(baseSlug))
        {
            baseSlug = "isletme";
        }

        var candidate = baseSlug;
        var suffix = 2;

        while (await dbContext.Providers.AnyAsync(x => x.Slug == candidate))
        {
            candidate = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return candidate;
    }

    private static string ToSlug(string value)
    {
        value = value
            .Replace('\u0131', 'i')
            .Replace('\u0130', 'I')
            .Replace('\u011F', 'g')
            .Replace('\u011E', 'G')
            .Replace('\u00FC', 'u')
            .Replace('\u00DC', 'U')
            .Replace('\u015F', 's')
            .Replace('\u015E', 'S')
            .Replace('\u00F6', 'o')
            .Replace('\u00D6', 'O')
            .Replace('\u00E7', 'c')
            .Replace('\u00C7', 'C');

        var normalized = value
            .Normalize(NormalizationForm.FormD);

        var builder = new StringBuilder();

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) !=
                UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        var ascii = builder
            .ToString()
            .Normalize(NormalizationForm.FormC)
            .ToLowerInvariant();

        ascii = Regex.Replace(ascii, "[^a-z0-9]+", "-");

        return ascii.Trim('-');
    }

    private static object ToAdminProvider(Provider provider)
        => new
        {
            provider.Id,
            provider.SourceApplicationId,
            provider.Slug,
            provider.BusinessName,
            provider.ShortDescription,
            provider.Description,
            provider.CategorySlug,
            provider.ServiceSlug,
            provider.AdditionalCategorySlug,
            provider.AdditionalServices,
            provider.CitySlug,
            provider.DistrictSlug,
            provider.PublicPhone,
            provider.PublicWhatsapp,
            provider.PublicAddress,
            provider.WorkingHours,
            provider.ExperienceYears,
            provider.EmergencyService,
            provider.OnsiteService,
            publicationStatus = provider.PublicationStatus.ToString().ToLowerInvariant(),
            provider.PublishedAtUtc,
            provider.CreatedAtUtc,
            provider.UpdatedAtUtc,
            provider.IsActive,
            provider.Version
        };
}

public sealed record CreateProviderApplication(
    string BusinessName,
    string ShortDescription,
    string CategorySlug,
    string ServiceSlug,
    string CitySlug,
    string DistrictSlug,
    string ApplicantName,
    string Phone,
    string? Whatsapp,
    string? Note,
    string? PublicAddress,
    double? Latitude,
    double? Longitude);

public sealed record ReviewProviderApplication(
    string? ReviewNote);

public sealed record VersionRequest(
    int ExpectedVersion);

public sealed record UpdateProvider(
    int ExpectedVersion,
    string BusinessName,
    string ShortDescription,
    string? Description,
    string CategorySlug,
    string ServiceSlug,
    string? AdditionalCategorySlug,
    string[] AdditionalServices,
    string CitySlug,
    string DistrictSlug,
    string? PublicPhone,
    string? PublicWhatsapp,
    string? PublicAddress,
    double? Latitude,
    double? Longitude,
    string? WorkingHours,
    int? ExperienceYears,
    bool EmergencyService,
    bool OnsiteService);

public sealed record ProviderActiveStatusRequest(
    bool IsActive);




