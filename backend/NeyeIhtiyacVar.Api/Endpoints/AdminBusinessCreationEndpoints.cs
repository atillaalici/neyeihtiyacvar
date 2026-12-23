using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Membership;

namespace NeyeIhtiyacVar.Api.Endpoints;

public static class AdminBusinessCreationEndpoints
{
    public static IEndpointRouteBuilder MapAdminBusinessCreationEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin")
            .RequireAuthorization(policy =>
                policy.RequireRole(UserRole.Admin.ToString()));

        group.MapPost("/providers/create-complete", CreateAsync);

        return app;
    }

    private static async Task<IResult> CreateAsync(
        AdminCompleteBusinessRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        IPasswordHasher<AppUser> passwordHasher)
    {
        var errors = ValidateRequest(request);

        if (errors.Count > 0)
            return Results.BadRequest(new
            {
                message = "Kayit bilgilerini kontrol edin.",
                errors
            });

        var email = request.Email.Trim().ToLowerInvariant();
        var normalizedEmail = email.ToUpperInvariant();
        var phone = NormalizeMobile(request.PhoneNumber)!;

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

        if (await db.Users.AnyAsync(x =>
            x.NormalizedEmail == normalizedEmail ||
            x.NormalizedPhoneNumber == phone))
            return Results.Conflict(new
            {
                message = "Bu e-posta veya telefon ile kayitli hesap mevcut."
            });

        var plan = await db.MembershipPlans
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == request.PlanId && x.IsActive &&
                x.Code == MembershipPlan.RegistrationCode);

        if (plan is null)
            return Results.BadRequest(new
            {
                message = "Aktif uyelik paketi bulunamadi."
            });

        var slotError = await ValidateSlotsAsync(
            db, plan, request.Slots);

        if (slotError is not null)
            return Results.BadRequest(new { message = slotError });

        var city = await db.Cities
            .AsNoTracking()
            .Include(x => x.Districts)
            .FirstOrDefaultAsync(x =>
                x.Slug == request.CitySlug.Trim() &&
                x.IsActive);

        if (city is null ||
            !city.Districts.Any(x =>
                x.Slug == request.DistrictSlug.Trim() &&
                x.IsActive))
            return Results.BadRequest(new
            {
                message = "Il veya ilce bilgisi gecersiz."
            });

        var now = DateTime.UtcNow;

        var user = new AppUser
        {
            Email = email,
            NormalizedEmail = normalizedEmail,
            PhoneNumber = phone,
            NormalizedPhoneNumber = phone,
            DisplayName = request.OwnerName.Trim(),
            EmailVerifiedAtUtc = now,
            PhoneVerifiedAtUtc = now,
            CitySlug = request.CitySlug.Trim(),
            DistrictSlug = request.DistrictSlug.Trim(),
            Role = UserRole.Provider,
            IsAdmin = false,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        user.PasswordHash = passwordHasher.HashPassword(
            user, request.Password);

        var primarySlot = request.Slots
            .OrderBy(x => x.SlotIndex)
            .First();

        var primaryGroup = await db.CategoryServices
            .AsNoTracking()
            .Where(x => x.Id == primarySlot.CategoryServiceId)
            .Select(x => new
            {
                CategorySlug = x.Category.Slug,
                ServiceName = x.Name
            })
            .FirstAsync();

        var baseSlug = ToBusinessSlug(request.BusinessName);

        if (string.IsNullOrWhiteSpace(baseSlug))
            baseSlug = "isletme";

        if (baseSlug.Length > 160)
            baseSlug = baseSlug[..160].TrimEnd('-');

        var slug = baseSlug;
        var suffix = 2;

        while (await db.Providers.AnyAsync(x => x.Slug == slug))
            slug = $"{baseSlug}-{suffix++}";

        var expiresAt = request.MembershipExpiresAtUtc
            ?? now.AddYears(1);

        if (expiresAt <= now)
            return Results.BadRequest(new
            {
                message = "Uyelik bitis tarihi gecersiz."
            });

        var provider = new Provider
        {
            OwnerUserId = user.Id,
            Slug = slug,
            BusinessName = request.BusinessName.Trim(),
            ShortDescription = request.ShortDescription.Trim(),
            Description = request.Description?.Trim(),
            CategorySlug = primaryGroup.CategorySlug,
            ServiceSlug = ToBusinessSlug(primaryGroup.ServiceName),
            AdditionalServices = [],
            CitySlug = request.CitySlug.Trim(),
            DistrictSlug = request.DistrictSlug.Trim(),
            PublicPhone = string.IsNullOrWhiteSpace(request.PublicPhone)
                ? phone : request.PublicPhone.Trim(),
            PublicWhatsapp = request.PublicWhatsapp?.Trim(),
            PublicAddress = request.PublicAddress?.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            WorkingHours = request.WorkingHours?.Trim(),
            ExperienceYears = request.ExperienceYears,
            EmergencyService = request.EmergencyService,
            OnsiteService = request.OnsiteService,
            NotifyByEmail = request.NotifyByEmail,
            NotifyBySms = request.NotifyBySms,
            NotifyByWhatsapp = request.NotifyByWhatsapp,
            NotifyByPush = request.NotifyByPush,
            PublicationStatus = PublicationStatus.Published,
            PublishedAtUtc = now,
            FirstPublishedAtUtc = now,
            PublishedBy = principal.FindFirstValue(
                ClaimTypes.NameIdentifier),
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = 0
        };

        var membership = new ProviderMembership
        {
            ProviderId = provider.Id,
            UserId = user.Id,
            PlanId = plan.Id,
            AnnualPriceSnapshot = MembershipPlanPricingService
                .Calculate(plan, now).EffectiveAnnualPrice,
            IsAdminGranted = true,
            ServiceLimitSnapshot = plan.ServiceLimit,
            FeaturesSnapshotJson =
                MembershipFeaturesSnapshotService.Create(plan),
            StartsAtUtc = now,
            ExpiresAtUtc = expiresAt,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Users.Add(user);
        db.Providers.Add(provider);
        db.ProviderMemberships.Add(membership);

        db.ProviderCategoryLibraryWorks.AddRange(
            request.Slots.SelectMany(slot =>
                slot.CategoryLibraryWorkIds.Select(workId =>
                    new ProviderCategoryLibraryWork
                    {
                        ProviderId = provider.Id,
                        CategoryLibraryWorkId = workId,
                        SlotIndex = slot.SlotIndex,
                        CreatedAtUtc = now
                    })));

        if (request.Billing is { } billing)
        {
            var type = billing.BillingType?.Trim().ToLowerInvariant();

            if (type is not ("individual" or "sole_proprietorship" or "corporate"))
                return Results.BadRequest(new
                {
                    message = "Gecerli bir fatura tipi secin."
                });

            var taxOffice = string.IsNullOrWhiteSpace(billing.TaxOffice)
                ? null : billing.TaxOffice.Trim();

            var identityNumber = new string(
                (billing.IdentityNumber ?? "").Where(char.IsDigit).ToArray());

            var taxNumber = new string(
                (billing.TaxNumber ?? "").Where(char.IsDigit).ToArray());

            if (string.IsNullOrWhiteSpace(billing.NameOrTitle) ||
                string.IsNullOrWhiteSpace(billing.Email) ||
                string.IsNullOrWhiteSpace(billing.Phone) ||
                string.IsNullOrWhiteSpace(billing.Address) ||
                string.IsNullOrWhiteSpace(billing.City) ||
                string.IsNullOrWhiteSpace(billing.District))
                return Results.BadRequest(new
                {
                    message = "Fatura bilgileri eksiksiz doldurulmalidir."
                });

            if (billing.NameOrTitle.Trim().Length > 250 ||
                (billing.FullName?.Trim().Length ?? 0) > 200 ||
                (taxOffice?.Length ?? 0) > 150 ||
                billing.Email.Trim().Length > 254 ||
                billing.Phone.Trim().Length > 30 ||
                billing.Address.Trim().Length > 500 ||
                billing.City.Trim().Length > 100 ||
                billing.District.Trim().Length > 100)
                return Results.BadRequest(new
                {
                    message = "Fatura bilgilerinde karakter siniri asildi."
                });

            if (type == "individual")
            {
                if (identityNumber.Length != 11)
                    return Results.BadRequest(new
                    {
                        message = "T.C. Kimlik No 11 haneli olmalidir."
                    });

                taxNumber = "";
                taxOffice = null;
            }

            if (type == "sole_proprietorship")
            {
                if (string.IsNullOrWhiteSpace(billing.FullName) ||
                    string.IsNullOrWhiteSpace(taxOffice) ||
                    (identityNumber.Length == 0 && taxNumber.Length == 0) ||
                    (identityNumber.Length != 0 && identityNumber.Length != 11) ||
                    (taxNumber.Length != 0 && taxNumber.Length != 10))
                    return Results.BadRequest(new
                    {
                        message = "Sahis isletmesi fatura bilgilerini kontrol edin."
                    });
            }

            if (type == "corporate")
            {
                if (taxNumber.Length != 10 ||
                    string.IsNullOrWhiteSpace(taxOffice))
                    return Results.BadRequest(new
                    {
                        message = "Sirket vergi numarasi ve vergi dairesi zorunludur."
                    });

                identityNumber = "";
            }

            db.BillingInformations.Add(new BillingInformation
            {
                UserId = user.Id,
                BillingType = type,
                NameOrTitle = billing.NameOrTitle.Trim(),
                FullName = type == "sole_proprietorship"
                    ? billing.FullName?.Trim() : null,
                TaxOffice = taxOffice,
                IdentityNumber = identityNumber.Length == 0
                    ? null : identityNumber,
                TaxNumber = taxNumber.Length == 0
                    ? null : taxNumber,
                Email = billing.Email.Trim(),
                Phone = billing.Phone.Trim(),
                Address = billing.Address.Trim(),
                City = billing.City.Trim(),
                District = billing.District.Trim(),
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
        }

        if (!Guid.TryParse(
            principal.FindFirstValue(ClaimTypes.NameIdentifier),
            out var adminId))
            return Results.Unauthorized();

        var admin = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == adminId &&
                x.IsActive &&
                x.DeletedAtUtc == null &&
                (x.Role == UserRole.Admin || x.IsAdmin));

        if (admin is null)
            return Results.Forbid();

        db.AdminAuditLogs.Add(new AdminAuditLog
        {
            AdminUserId = adminId,
            AdminEmail = admin.Email,
            Action = "create_complete",
            EntityType = "provider",
            EntityId = provider.Id.ToString(),
            EntityName = provider.BusinessName,
            Details = System.Text.Json.JsonSerializer.Serialize(new
            {
                OwnerUserId = user.Id,
                MembershipId = membership.Id,
                PlanId = plan.Id,
                PlanCode = plan.Code,
                MembershipExpiresAtUtc = expiresAt,
                IsAdminGranted = true,
                Published = true
            }),
            CreatedAtUtc = now
        });

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is Npgsql.PostgresException pg &&
            pg.SqlState == "23505")
        {
            return Results.Conflict(new
            {
                message = "Kayit cakismasi olustu. Bilgileri kontrol edin."
            });
        }
        catch (Npgsql.PostgresException ex) when (
            ex.SqlState == "40001")
        {
            return Results.Conflict(new
            {
                message = "Es zamanli kayit islemi nedeniyle tekrar deneyin."
            });
        }

        return Results.Created(
            $"/api/admin/providers/{provider.Id}",
            new
            {
                id = provider.Id,
                userId = user.Id,
                membershipId = membership.Id,
                slug = provider.Slug,
                message = "Isletme olusturuldu ve yayinlandi."
            });
    }

    private static async Task<string?> ValidateSlotsAsync(
        AppDbContext db,
        MembershipPlan plan,
        AdminAbcServiceSlotRequest[] slots)
    {
        var serviceLimit = plan.ServiceLimit;
        var workLimit = plan.WorkLimit;

        if (slots is null ||
            slots.Length == 0 ||
            slots.Length > serviceLimit ||
            slots.Any(x =>
                x is null ||
                x.SlotIndex < 0 ||
                x.SlotIndex >= serviceLimit ||
                x.CategoryLibraryWorkIds is null ||
                x.CategoryLibraryWorkIds.Length == 0))
            return "Gecersiz hizmet karti veya paket siniri.";

        if (slots.Select(x => x.SlotIndex).Distinct().Count() != slots.Length)
            return "Hizmet kartlari tekrar edemez.";

        var workIds = slots
            .SelectMany(x => x.CategoryLibraryWorkIds)
            .ToArray();

        if (workIds.Distinct().Count() != workIds.Length)
            return "Ayni is birden fazla kez secilemez.";

        if (workLimit.HasValue &&
            slots.Any(x =>
                x.CategoryLibraryWorkIds.Length > workLimit.Value))
            return "Hizmet kartindaki is sayisi paket sinirini asiyor.";

        var groupIds = slots
            .Select(x => x.CategoryServiceId)
            .Distinct()
            .ToArray();

        if (groupIds.Length != slots.Length)
            return "Ayni hizmet grubu birden fazla kez secilemez.";

        var validGroupCount = await db.CategoryServices
            .AsNoTracking()
            .CountAsync(x =>
                groupIds.Contains(x.Id) &&
                x.IsActive &&
                x.Category.IsActive);

        if (validGroupCount != groupIds.Length)
            return "Gecersiz veya pasif hizmet grubu.";

        var works = await db.CategoryLibraryWorks
            .AsNoTracking()
            .Where(x =>
                workIds.Contains(x.Id) &&
                x.IsActive &&
                x.CategoryService.IsActive &&
                x.CategoryService.Category.IsActive)
            .Select(x => new { x.Id, x.CategoryServiceId })
            .ToListAsync();

        if (works.Count != workIds.Length)
            return "Gecersiz veya pasif is secimi.";

        var workGroups = works.ToDictionary(
            x => x.Id, x => x.CategoryServiceId);

        if (slots.Any(slot => slot.CategoryLibraryWorkIds
            .Any(id => workGroups[id] != slot.CategoryServiceId)))
            return "Is ve hizmet grubu eslesmiyor.";

        return null;
    }

    private static string ToBusinessSlug(string value)
    {
        value = value.ToLowerInvariant()
            .Replace('ı', 'i')
            .Replace('ğ', 'g')
            .Replace('ü', 'u')
            .Replace('ş', 's')
            .Replace('ö', 'o')
            .Replace('ç', 'c')
            .Replace("i\\u0307", "i");

        return System.Text.RegularExpressions.Regex
            .Replace(value, "[^a-z0-9]+", "-")
            .Trim('-');
    }

    private static string? NormalizeMobile(string? value)
    {
        var digits = new string(
            (value ?? "").Where(c => c >= '0' && c <= '9').ToArray());

        if (digits.StartsWith("90") && digits.Length == 12)
            digits = digits[2..];

        if (digits.StartsWith("0") && digits.Length == 11)
            digits = digits[1..];

        return digits.Length == 10 && digits.StartsWith("5")
            ? $"+90{digits}"
            : null;
    }

    private static Dictionary<string, string[]> ValidateRequest(
        AdminCompleteBusinessRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        void Check(string key, string? value, int max, bool required = true)
        {
            if (required && string.IsNullOrWhiteSpace(value))
                errors[key] = ["Bu alan zorunludur."];
            else if (value != null && value.Trim().Length > max)
                errors[key] = [$"En fazla {max} karakter girilebilir."];
        }

        Check("ownerName", request.OwnerName, 150);
        Check("email", request.Email, 254);
        Check("businessName", request.BusinessName, 200);
        Check("shortDescription", request.ShortDescription, 300);
        Check("description", request.Description, 4000, false);
        Check("citySlug", request.CitySlug, 100);
        Check("districtSlug", request.DistrictSlug, 100);
        Check("publicPhone", request.PublicPhone, 30, false);
        Check("publicWhatsapp", request.PublicWhatsapp, 30, false);
        Check("publicAddress", request.PublicAddress, 500, false);
        Check("workingHours", request.WorkingHours, 500, false);

        if (string.IsNullOrWhiteSpace(request.Email) ||
            !System.Text.RegularExpressions.Regex.IsMatch(
                request.Email.Trim(), @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            errors["email"] = ["Geçerli bir e-posta adresi girin."];

        if (NormalizeMobile(request.PhoneNumber) is null)
            errors["phoneNumber"] = ["Geçerli bir cep telefonu girin."];

        if (string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 6 ||
            request.Password.Length > 128)
            errors["password"] =
                ["Şifre 6-128 karakter arasında olmalıdır."];

        if (request.Password != request.PasswordConfirmation)
            errors["passwordConfirmation"] = ["Şifreler eşleşmiyor."];

        if (request.PlanId == Guid.Empty)
            errors["planId"] = ["Üyelik paketi seçin."];

        if (request.MembershipExpiresAtUtc is DateTime expiry &&
            (expiry.Kind != DateTimeKind.Utc || expiry <= DateTime.UtcNow))
            errors["membershipExpiresAtUtc"] =
                ["Geçerli bir UTC üyelik bitiş tarihi girin."];

        if (request.ExperienceYears is < 0)
            errors["experienceYears"] = ["Deneyim yılı negatif olamaz."];

        if (request.Latitude.HasValue != request.Longitude.HasValue ||
            request.Latitude is < -90 or > 90 ||
            request.Longitude is < -180 or > 180)
            errors["location"] = ["Geçerli konum bilgisi girin."];

        if (request.Slots is null || request.Slots.Length == 0)
            errors["slots"] = ["En az bir hizmet grubu seçin."];

        return errors;
    }
}

public sealed record AdminCompleteBusinessRequest(
    string OwnerName,
    string Email,
    string PhoneNumber,
    string Password,
    string PasswordConfirmation,
    Guid PlanId,
    DateTime? MembershipExpiresAtUtc,
    string BusinessName,
    string ShortDescription,
    string? Description,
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
    bool OnsiteService,
    bool NotifyByEmail,
    bool NotifyBySms,
    bool NotifyByWhatsapp,
    bool NotifyByPush,
    AdminAbcServiceSlotRequest[] Slots,
    AdminBusinessBillingRequest? Billing);

public sealed record AdminBusinessBillingRequest(
    string BillingType,
    string NameOrTitle,
    string? FullName,
    string? TaxOffice,
    string? IdentityNumber,
    string? TaxNumber,
    string Email,
    string Phone,
    string Address,
    string City,
    string District);
