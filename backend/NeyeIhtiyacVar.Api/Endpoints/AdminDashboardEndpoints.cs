using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;

namespace NeyeIhtiyacVar.Api.Endpoints;

public static class AdminDashboardEndpoints
{
    public static IEndpointRouteBuilder MapAdminDashboardEndpoints(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/admin/dashboard", async (
            AppDbContext dbContext) =>
        {
            var totalNeeds = await dbContext.NeedRequests.CountAsync(x => x.IsActive);
            var openNeeds = await dbContext.NeedRequests.CountAsync(
                x => x.IsActive && x.Status == NeedStatus.Open);
            var offerReceivedNeeds = await dbContext.NeedRequests.CountAsync(
                x => x.IsActive && x.Status == NeedStatus.OfferReceived);
            var completedNeeds = await dbContext.NeedRequests.CountAsync(
                x => x.IsActive && x.Status == NeedStatus.Completed);
            var cancelledNeeds = await dbContext.NeedRequests.CountAsync(
                x => x.IsActive && x.Status == NeedStatus.Cancelled);

            var pendingApplications =
                await dbContext.ProviderApplications.CountAsync(
                    x => x.Status == ProviderApplicationStatus.Pending);

            var approvedApplications =
                await dbContext.ProviderApplications.CountAsync(
                    x => x.Status == ProviderApplicationStatus.Approved);

            // Kullanıcılar ekranıyla aynı kapsam:
            // İşletme sahibi (Provider) hesapları burada kullanıcı sayısına dahil edilmez.
            var totalUsers = await dbContext.Users.CountAsync(
                x => x.Role != UserRole.Provider);

            var activeUsers = await dbContext.Users.CountAsync(
                x => x.Role != UserRole.Provider && x.IsActive);

            // İşletmeler ekranıyla aynı kapsam:
            // Pasif işletmeler "Pasifler" bölümünde yönetildiği için ana toplamda sayılmaz.
            var totalProviders = await dbContext.Providers.CountAsync(
                x => x.IsActive);

            var publishedProviders =
                await dbContext.Providers.CountAsync(
                    x =>
                        x.IsActive &&
                        x.PublicationStatus == PublicationStatus.Published);

            var totalOffers = await dbContext.ProviderOffers.CountAsync();
            var pendingOffers = await dbContext.ProviderOffers.CountAsync(
                x => x.Status == OfferStatus.Pending);

            var totalReviews = await dbContext.ProviderReviews.CountAsync();

            var recentNeeds = await dbContext.NeedRequests
            .Where(x => x.IsActive)
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAtUtc)
                .Take(6)
                .Select(x => new
                {
                    x.Id,
                    x.Title,
                    x.City,
                    x.District,
                    status = x.Status.ToString().ToLowerInvariant(),
                    x.CreatedAtUtc
                })
                .ToListAsync();

            var recentApplications = await dbContext.ProviderApplications
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAtUtc)
                .Take(6)
                .Select(x => new
                {
                    x.Id,
                    x.BusinessName,
                    x.CitySlug,
                    x.DistrictSlug,
                    status = x.Status.ToString().ToLowerInvariant(),
                    x.CreatedAtUtc
                })
                .ToListAsync();

            return Results.Ok(new
            {
                totalNeeds,
                openNeeds,
                offerReceivedNeeds,
                completedNeeds,
                cancelledNeeds,
                pendingApplications,
                approvedApplications,
                totalUsers,
                activeUsers,
                totalProviders,
                publishedProviders,
                totalOffers,
                pendingOffers,
                totalReviews,
                recentNeeds,
                recentApplications
            });
        });


        app.MapGet("/api/admin/dashboard/growth", async (
            string? period,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var selectedPeriod = (period ?? "monthly").Trim().ToLowerInvariant();

            if (selectedPeriod is not ("monthly" or "quarterly" or
                "halfyearly" or "yearly" or "total"))
                return Results.BadRequest(new { message = "Gecersiz donem." });

            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var now = DateTime.UtcNow;
            var today = TimeZoneInfo.ConvertTimeFromUtc(now, zone).Date;

            DateTime ToUtc(DateTime date) =>
                TimeZoneInfo.ConvertTimeToUtc(
                    DateTime.SpecifyKind(date, DateTimeKind.Unspecified), zone);

            var users = db.Users.AsNoTracking()
                .Where(x => x.Role != UserRole.Admin);

            var providers = db.Providers.AsNoTracking();

            var payments = db.MembershipOrders.AsNoTracking()
                .Where(x => x.PaymentStatus == "paid" &&
                    x.PaidAtUtc.HasValue &&
                    x.FinalAmount > 0 &&
                    x.Currency == "TRY");

            var months = selectedPeriod switch
            {
                "monthly" => 1,
                "quarterly" => 3,
                "halfyearly" => 6,
                "yearly" => 12,
                _ => 0
            };

            var start = today.AddMonths(-months);

            if (selectedPeriod == "total")
            {
                var firstUser = await users.MinAsync(
                    x => (DateTime?)x.CreatedAtUtc, ct);
                var firstProvider = await providers.MinAsync(
                    x => (DateTime?)x.CreatedAtUtc, ct);
                var firstPayment = await payments.MinAsync(
                    x => x.PaidAtUtc, ct);

                var first = new[] { firstUser, firstProvider, firstPayment }
                    .Where(x => x.HasValue)
                    .Select(x => x!.Value)
                    .DefaultIfEmpty(now)
                    .Min();

                start = TimeZoneInfo.ConvertTimeFromUtc(first, zone).Date;
                if (start > today) start = today;
                start = new DateTime(start.Year, start.Month, 1);
            }

            var startUtc = ToUtc(start);

            // Turkiye gun sinirlarini UTC+3 ile hesapla.
            var userDaily = await users
                .Where(x => x.CreatedAtUtc >= startUtc && x.CreatedAtUtc <= now)
                .GroupBy(x => x.CreatedAtUtc.AddHours(3).Date)
                .Select(g => new { date = g.Key, count = g.Count() })
                .ToListAsync(ct);

            var providerDaily = await providers
                .Where(x => x.CreatedAtUtc >= startUtc && x.CreatedAtUtc <= now)
                .GroupBy(x => x.CreatedAtUtc.AddHours(3).Date)
                .Select(g => new { date = g.Key, count = g.Count() })
                .ToListAsync(ct);

            var paymentDaily = await payments
                .Where(x => x.PaidAtUtc!.Value >= startUtc &&
                    x.PaidAtUtc.Value <= now)
                .GroupBy(x => x.PaidAtUtc!.Value.AddHours(3).Date)
                .Select(g => new
                {
                    date = g.Key,
                    amount = g.Sum(x => x.FinalAmount)
                })
                .ToListAsync(ct);

            var points = new List<object>();
            var cursor = start;

            while (cursor <= today)
            {
                var next = selectedPeriod switch
                {
                    "monthly" => cursor.AddDays(1),
                    "quarterly" or "halfyearly" => cursor.AddDays(7),
                    _ => new DateTime(cursor.Year, cursor.Month, 1).AddMonths(1)
                };

                points.Add(new
                {
                    date = cursor.ToString("yyyy-MM-dd"),
                    users = userDaily.Where(x =>
                        x.date >= cursor && x.date < next).Sum(x => x.count),
                    providers = providerDaily.Where(x =>
                        x.date >= cursor && x.date < next).Sum(x => x.count),
                    revenue = paymentDaily.Where(x =>
                        x.date >= cursor && x.date < next).Sum(x => x.amount)
                });

                cursor = next;
            }

            var currentUsers = userDaily.Sum(x => x.count);
            var currentProviders = providerDaily.Sum(x => x.count);
            var currentRevenue = paymentDaily.Sum(x => x.amount);

            int? previousUsers = null;
            int? previousProviders = null;
            decimal? previousRevenue = null;

            if (months > 0)
            {
                var previousStart = startUtc - (now - startUtc);

                previousUsers = await users.CountAsync(x =>
                    x.CreatedAtUtc >= previousStart &&
                    x.CreatedAtUtc < startUtc, ct);

                previousProviders = await providers.CountAsync(x =>
                    x.CreatedAtUtc >= previousStart &&
                    x.CreatedAtUtc < startUtc, ct);

                previousRevenue = await payments
                    .Where(x => x.PaidAtUtc!.Value >= previousStart &&
                        x.PaidAtUtc.Value < startUtc)
                    .SumAsync(x => x.FinalAmount, ct);
            }

            decimal? Growth(decimal current, decimal? previous) =>
                previous.HasValue && previous.Value > 0
                    ? Math.Round((current - previous.Value) /
                        previous.Value * 100m, 1)
                    : null;

            return Results.Ok(new
            {
                period = selectedPeriod,
                startUtc,
                endUtc = now,
                users = new
                {
                    total = await users.CountAsync(x =>
                        x.CreatedAtUtc <= now, ct),
                    current = currentUsers,
                    previous = previousUsers,
                    growthPercent = Growth(currentUsers, previousUsers)
                },
                providers = new
                {
                    total = await providers.CountAsync(x =>
                        x.CreatedAtUtc <= now, ct),
                    current = currentProviders,
                    previous = previousProviders,
                    growthPercent = Growth(currentProviders, previousProviders)
                },
                revenue = new
                {
                    total = await payments.Where(x =>
                        x.PaidAtUtc!.Value <= now)
                        .SumAsync(x => x.FinalAmount, ct),
                    current = currentRevenue,
                    previous = previousRevenue,
                    growthPercent = Growth(currentRevenue, previousRevenue)
                },
                points
            });
        }).RequireAuthorization("AdminOnly");


        app.MapGet("/api/admin/dashboard/overview", async (
            AppDbContext db,
            CancellationToken ct) =>
        {
            var now = DateTime.UtcNow;
            var monthStart = now.AddDays(-30);

            var memberships = db.ProviderMemberships
                .AsNoTracking()
                .Where(x => x.IsActive &&
                    x.StartsAtUtc <= now &&
                    (!x.ExpiresAtUtc.HasValue ||
                     x.ExpiresAtUtc.Value > now));

            var membershipDistribution = await memberships
                .GroupBy(x => x.PlanId)
                .Select(g => new
                {
                    planId = g.Key,
                    count = g.Count()
                })
                .ToListAsync(ct);

            var plans = await db.MembershipPlans
                .AsNoTracking()
                .OrderBy(x => x.SortOrder)
                .Select(x => new { x.Id, x.Name, x.Code })
                .ToListAsync(ct);

            var pendingPayments = db.MembershipOrders
                .AsNoTracking()
                .Where(x => x.Status == "pending" &&
                    x.PaymentStatus == "reported");

            var pendingInvoices = db.Invoices
                .AsNoTracking()
                .Where(x => x.Status == "pending");

            var activeProviders = db.Providers
                .AsNoTracking()
                .Where(x => x.IsActive);

            var regions = await activeProviders
                .GroupBy(x => new { x.CitySlug, x.DistrictSlug })
                .Select(g => new
                {
                    city = g.Key.CitySlug,
                    district = g.Key.DistrictSlug,
                    count = g.Count()
                })
                .OrderByDescending(x => x.count)
                .ToListAsync(ct);

            var interactions = await db.AnalyticsEvents
                .AsNoTracking()
                .Where(x => x.CreatedAtUtc >= monthStart &&
                    x.CreatedAtUtc <= now)
                .GroupBy(x => x.EventType)
                .Select(g => new
                {
                    eventType = g.Key,
                    count = g.Count()
                })
                .ToListAsync(ct);

            int EventCount(string eventType) =>
                interactions.FirstOrDefault(x =>
                    x.eventType == eventType)?.count ?? 0;

            return Results.Ok(new
            {
                generatedAtUtc = now,
                membershipDistribution = membershipDistribution
                    .Select(x => new
                    {
                        name = plans.FirstOrDefault(p =>
                            p.Id == x.planId)?.Name ?? "Tanimsiz Paket",
                        x.count
                    }),
                finance = new
                {
                    pendingPaymentCount =
                        await pendingPayments.CountAsync(ct),
                    pendingPaymentAmount =
                        await pendingPayments
                            .Where(x => x.Currency == "TRY")
                            .SumAsync(x => x.FinalAmount, ct),
                    pendingInvoiceCount =
                        await pendingInvoices.CountAsync(ct),
                    pendingInvoiceAmount =
                        await pendingInvoices
                            .Where(x => x.Currency == "TRY")
                            .SumAsync(x => x.TotalAmount, ct)
                },
                platform = new
                {
                    activeUsers = await db.Users.CountAsync(x =>
                        x.Role != UserRole.Admin &&
                        x.IsActive &&
                        x.DeletedAtUtc == null, ct),
                    activeProviders =
                        await activeProviders.CountAsync(ct),
                    expiringMemberships =
                        await memberships.CountAsync(x =>
                            x.ExpiresAtUtc.HasValue &&
                            x.ExpiresAtUtc.Value <= now.AddDays(30), ct)
                },
                regions,
                engagement = new
                {
                    searches = EventCount("search_submit"),
                    profileViews = EventCount("provider_view"),
                    phoneClicks = EventCount("phone_click"),
                    whatsappClicks = EventCount("whatsapp_click")
                },
                operations = new
                {
                    newContactRequests =
                        await db.ContactRequests.CountAsync(x =>
                            x.Status == "new", ct),
                    unmatchedSearches =
                        await db.UnmatchedNeedSearches.CountAsync(x =>
                            x.Status == "pending", ct)
                }
            });
        }).RequireAuthorization("AdminOnly");

        return app;
    }
}