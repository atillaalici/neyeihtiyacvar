using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using NeyeIhtiyacVar.Api.Infrastructure.Membership;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;
using NeyeIhtiyacVar.Api.Endpoints;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class MembershipOrderHttpTests
{
    [Fact]
    public async Task New_order_returns_persisted_72_hour_expiry()
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connection));
        HttpTestDatabaseGuard.Validate(connection!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        var key = Guid.NewGuid().ToString("N");
        var email = $"order-{key}@example.invalid";

        var user = new AppUser
        {
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = "Order HTTP Test",
            PasswordHash = "http-test-only",
            EmailVerifiedAtUtc = DateTime.UtcNow
        };

        var otherPlan = new MembershipPlan
        {
            Code = $"test-{key[..12]}",
            Name = "HTTP Test Package",
            AnnualPrice = 1000m,
            ServiceLimit = 2,
            WorkLimit = 5,
            IsActive = true
        };

        var category = new Category
        {
            Slug = $"test-{key}",
            Name = $"Test Category {key}"
        };

        var group = new CategoryService
        {
            CategoryId = category.Id,
            Name = "Test Service"
        };

        var work = new CategoryLibraryWork
        {
            CategoryServiceId = group.Id,
            Name = "Test Work",
            NormalizedName = "TEST WORK"
        };

        var city = new City
        {
            Slug = $"test-{key}",
            Name = $"Test City {key}"
        };

        var district = new District
        {
            CityId = city.Id,
            Slug = $"test-{key}",
            Name = $"Test District {key}"
        };

        var billing = new BillingInformation
        {
            UserId = user.Id,
            NameOrTitle = "HTTP Test",
            FullName = "HTTP Test",
            Email = email,
            Phone = "5000000000",
            Address = "Test address",
            City = city.Name,
            District = district.Name
        };

        var bank = new BankAccountSettings
        {
            BankName = "TEST BANK",
            AccountHolder = "TEST ONLY",
            Iban = "TR000000000000000000000000",
            IsActive = true
        };

        try
        {
            using var factory = new NeedJobHttpTestFactory
            {
                TestConnectionString = connection!
            };

            using var client = factory.CreateClient();

            MembershipPlan plan;
            await using (var db = new AppDbContext(options))
            {
                plan = await db.MembershipPlans.AsNoTracking()
                    .SingleAsync(x => x.Code == "kobi" && x.IsActive);
                db.AddRange(user, otherPlan, category, group,
                    work, city, district, billing);

                if (!await db.BankAccountSettings.AnyAsync(
                    x => x.IsActive))
                {
                    db.Add(bank);
                }

                await db.SaveChangesAsync();
            }

            var tokenService = new JwtTokenService(
                Options.Create(new JwtOptions
                {
                    Key = "NeedJobHttpTests_Only_Local_Test_Key_2026",
                    Issuer = "NeyeIhtiyacVar.Api",
                    Audience = "NeyeIhtiyacVar.Frontend"
                }));

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    tokenService.CreateToken(user).AccessToken);

            var draft = new MembershipRegistrationDraft(
                BusinessName: "HTTP Test Business",
                ApplicantName: "HTTP Test",
                PhoneNumber: "5000000000",
                CitySlug: city.Slug,
                DistrictSlug: district.Slug,
                CategorySlug: "",
                ServiceSlug: "",
                AdditionalCategorySlug: null,
                AdditionalServiceSlug: null,
                CategoryServiceIds: [group.Id],
                CategoryLibraryWorkIds: [work.Id]);

            var plans = await client.GetFromJsonAsync<JsonElement[]>("/api/membership-plans");
            var offered = Assert.Single(plans!);
            Assert.Equal("kobi", offered.GetProperty("code").GetString());
            Assert.Equal(plan.AnnualPrice, offered.GetProperty("annualPrice").GetDecimal());
            Assert.Equal(plan.VideoEnabled,
                offered.GetProperty("features").GetProperty("videoEnabled").GetBoolean());

            var price = MembershipPlanPricingService.Calculate(plan, DateTime.UtcNow);
            var request = new CreateMembershipOrderRequest(
                PlanCode: plan.Code,
                PromotionCode: null,
                RegistrationDraft: draft,
                LegalAccepted: true,
                LegalVersion: "3.0",
                ExpectedAmount: price.EffectiveAnnualPrice,
                ExpectedPlanName: plan.Name,
                ExpectedAnnualPrice: plan.AnnualPrice,
                ExpectedServiceLimit: plan.ServiceLimit,
                ExpectedWorkLimit: plan.WorkLimit,
                ExpectedScopeConfirmed: true,
                ExpectedEffectivePrice: price.EffectiveAnnualPrice);

            // Sozlesme onayi zorunlu olmali.
            using var unaccepted = await client.PostAsJsonAsync(
                "/api/membership-orders",
                request with { LegalAccepted = false });

            Assert.Equal(HttpStatusCode.BadRequest, unaccepted.StatusCode);

            // Eksik ve eski sozlesme surumleri reddedilmeli.
            foreach (var version in new string?[] { null, "", "2026-11-25", "2.0" })
            {
                using var invalidVersion = await client.PostAsJsonAsync(
                    "/api/membership-orders",
                    request with { LegalVersion = version });

                Assert.Equal(HttpStatusCode.Conflict, invalidVersion.StatusCode);

                using var error = JsonDocument.Parse(
                    await invalidVersion.Content.ReadAsStringAsync());

                Assert.Equal(
                    "legal_version_mismatch",
                    error.RootElement.GetProperty("code").GetString());
            }


            // Onaylanan paket kapsami degistirilememeli.
            foreach (var invalidScope in new[]
            {
                request with { ExpectedScopeConfirmed = false },
                request with { ExpectedEffectivePrice = price.EffectiveAnnualPrice + 1m },
                request with { ExpectedPlanName = "Invalid plan" },
                request with { ExpectedAnnualPrice = plan.AnnualPrice + 1m },
                request with { ExpectedServiceLimit = plan.ServiceLimit + 1 },
                request with { ExpectedWorkLimit = (plan.WorkLimit ?? 0) + 1 }
            })
            {
                using var invalid = await client.PostAsJsonAsync(
                    "/api/membership-orders", invalidScope);

                Assert.Equal(HttpStatusCode.Conflict, invalid.StatusCode);

                using var error = JsonDocument.Parse(
                    await invalid.Content.ReadAsStringAsync());

                Assert.Equal("legal_scope_mismatch",
                    error.RootElement.GetProperty("code").GetString());
            }

            // Reddedilen istekler siparis veya sozlesme kaydi olusturmamali.
            await using (var rejectedDb = new AppDbContext(options))
            {
                Assert.False(await rejectedDb.MembershipOrders
                    .AnyAsync(x => x.UserId == user.Id));

                Assert.False(await rejectedDb.LegalAcceptances
                    .AnyAsync(x => x.UserId == user.Id));
            }

            using var rejected = await client.PostAsJsonAsync(
                "/api/membership-orders",
                request with { PlanCode = otherPlan.Code, ExpectedAmount = otherPlan.AnnualPrice });
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

            using var stalePrice = await client.PostAsJsonAsync(
                "/api/membership-orders",
                request with { ExpectedAmount = price.EffectiveAnnualPrice + 1m });
            Assert.Equal(HttpStatusCode.Conflict, stalePrice.StatusCode);

            using var response = await client.PostAsJsonAsync(
                "/api/membership-orders", request);

            var body = await response.Content.ReadAsStringAsync();

            Assert.True(
                response.StatusCode == HttpStatusCode.Created,
                body);

            using var json = JsonDocument.Parse(body);

            var orderId = json.RootElement
                .GetProperty("orderId").GetGuid();

            var expiresAt = json.RootElement
                .GetProperty("expiresAtUtc").GetDateTime();

            await using var verify = new AppDbContext(options);

            var order = await verify.MembershipOrders
                .AsNoTracking()
                .SingleAsync(x => x.Id == orderId &&
                    x.UserId == user.Id);

            Assert.NotNull(order.ExpiresAtUtc);

            Assert.Equal(
                TimeSpan.FromHours(72),
                order.ExpiresAtUtc.Value - order.CreatedAtUtc);

            Assert.InRange(
                Math.Abs((expiresAt -
                    order.ExpiresAtUtc.Value).TotalMilliseconds),
                0d, 0.001d);

            Assert.Equal(price.EffectiveAnnualPrice, order.FinalAmount);
            Assert.Equal(plan.Id, order.PlanId);
            Assert.Equal(plan.ServiceLimit, order.ServiceLimitSnapshot);
            Assert.Equal(plan.WorkLimit, MembershipWorkLimitService.GetSnapshotLimit(
                order.FeaturesSnapshotJson, plan.Code));
            using var features = JsonDocument.Parse(order.FeaturesSnapshotJson!);
            Assert.Equal(plan.VideoEnabled, features.RootElement.GetProperty("VideoEnabled").GetBoolean());
            Assert.Equal("awaiting_transfer", order.PaymentStatus);

            // Dort yasal belgenin dogru surumle kaydedildigini dogrula.
            var acceptances = await verify.LegalAcceptances
                .AsNoTracking()
                .Where(x => x.MembershipOrderId == orderId)
                .ToListAsync();

            Assert.Equal(4, acceptances.Count);

            Assert.Contains(acceptances,
                x => x.DocumentCode == "ucretli-isletme-uyeligi");

            Assert.Contains(acceptances,
                x => x.DocumentCode == "iptal-iade-politikasi");

            Assert.Contains(acceptances,
                x => x.DocumentCode == "teslimat-iade-sartlari");

            Assert.Contains(acceptances,
                x => x.DocumentCode == "on-bilgilendirme-formu");

            Assert.All(acceptances, acceptance =>
            {
                Assert.Equal("3.0", acceptance.DocumentVersion);
                Assert.Equal(user.Id, acceptance.UserId);
                Assert.Equal("kobi", acceptance.PlanCode);
                Assert.Equal("initial_membership", acceptance.ActionType);
                Assert.Equal(order.OriginalAmount, acceptance.OriginalPrice);
                Assert.Equal(order.DiscountAmount, acceptance.DiscountAmount);
                Assert.Equal(order.FinalAmount, acceptance.FinalPrice);
            });


            var now = DateTime.UtcNow;

            await using var expiryDb = new AppDbContext(options);
            await using var expiryTransaction =
                await expiryDb.Database.BeginTransactionAsync();

            // Suresi dolmamis siparis korunmali.
            Assert.False(await MembershipOrderExpiryService.ExpireAsync(
                expiryDb, orderId, now));

            var promo = new PromotionCode
            {
                Code = $"TEST-{key}".ToUpperInvariant(),
                DiscountType = "percentage",
                DiscountValue = 10m,
                UsedCount = 0,
                IsActive = true
            };

            expiryDb.PromotionCodes.Add(promo);
            await expiryDb.SaveChangesAsync();

            await expiryDb.MembershipOrders
                .Where(x => x.Id == orderId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.PromotionCode, promo.Code));

            Assert.True(await PromotionReservationService
                .IsReservedAsync(expiryDb, promo.Code));

            // Siparisin 72 saatlik suresini gecmis olarak simule et.
            await expiryDb.MembershipOrders
                .Where(x => x.Id == orderId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.CreatedAtUtc, now.AddHours(-73))
                    .SetProperty(x => x.ExpiresAtUtc, now.AddHours(-1)));

            // Odeme bildirimi bulunan siparis korunmali.
            await expiryDb.MembershipOrders
                .Where(x => x.Id == orderId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.PaymentStatus, "reported")
                    .SetProperty(x => x.PaymentReportedAtUtc, now.AddHours(-2)));

            Assert.False(await MembershipOrderExpiryService.ExpireAsync(
                expiryDb, orderId, now));

            Assert.True(await PromotionReservationService
                .IsReservedAsync(expiryDb, promo.Code));

            // Tahsilat kaydi bulunan siparis korunmali.
            await expiryDb.MembershipOrders
                .Where(x => x.Id == orderId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.PaymentStatus, "paid")
                    .SetProperty(x => x.PaidAtUtc, now.AddHours(-2)));

            Assert.False(await MembershipOrderExpiryService.ExpireAsync(
                expiryDb, orderId, now));

            // Bildirilmemis ve odenmemis siparis durumuna don.
            await expiryDb.MembershipOrders
                .Where(x => x.Id == orderId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.PaymentStatus, "awaiting_transfer")
                    .SetProperty(x => x.PaymentReportedAtUtc, (DateTime?)null)
                    .SetProperty(x => x.PaidAtUtc, (DateTime?)null));

            Assert.True(await MembershipOrderExpiryService.ExpireAsync(
                expiryDb, orderId, now));

            var expiredOrder = await expiryDb.MembershipOrders
                .AsNoTracking()
                .SingleAsync(x => x.Id == orderId);

            Assert.Equal("expired", expiredOrder.Status);

            Assert.False(await PromotionReservationService
                .IsReservedAsync(expiryDb, promo.Code));

            var unchangedPromo = await expiryDb.PromotionCodes
                .AsNoTracking()
                .SingleAsync(x => x.Id == promo.Id);

            Assert.Equal(0, unchangedPromo.UsedCount);
            Assert.Null(unchangedPromo.UsedAtUtc);
            Assert.True(unchangedPromo.IsActive);

            Assert.False(await expiryDb.PromotionUsages
                .AnyAsync(x => x.PromotionCodeId == promo.Id));

            var notification = await expiryDb.EmailOutbox
                .AsNoTracking()
                .SingleAsync(x =>
                    x.MembershipOrderId == orderId &&
                    x.EventType == "membership_order_expired");

            Assert.Equal(user.Id, notification.RecipientUserId);
            Assert.Equal(email, notification.ToEmail);
            Assert.Equal("Pending", notification.Status);

            // Ikinci kontrolde tekrar iptal veya bildirim olmamali.
            Assert.False(await MembershipOrderExpiryService.ExpireAsync(
                expiryDb, orderId, now));

            Assert.Equal(1, await expiryDb.EmailOutbox.CountAsync(x =>
                x.MembershipOrderId == orderId &&
                x.EventType == "membership_order_expired"));

            // Simulasyon degisikliklerini kalici hale getirme.
            await expiryTransaction.RollbackAsync();

            // Suresi dolmus ancak henuz kapatilmamis siparis.
            await verify.MembershipOrders
                .Where(x => x.Id == orderId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.CreatedAtUtc, now.AddHours(-73))
                    .SetProperty(x => x.ExpiresAtUtc, now.AddHours(-1)));

            using var lateReport = await client.PostAsync(
                $"/api/membership-orders/{orderId}/report-payment",
                null);

            Assert.Equal(HttpStatusCode.Conflict,
                lateReport.StatusCode);

            var unchangedOrder = await verify.MembershipOrders
                .AsNoTracking()
                .SingleAsync(x => x.Id == orderId);

            Assert.Equal("pending", unchangedOrder.Status);
            Assert.Equal("awaiting_transfer",
                unchangedOrder.PaymentStatus);
            Assert.Null(unchangedOrder.PaymentReportedAtUtc);

            // Muhasebe ekranini yonetici yetkisiyle kontrol et.
            user.Role = UserRole.Admin;
            user.IsAdmin = true;

            await verify.Users
                .Where(x => x.Id == user.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Role, UserRole.Admin)
                    .SetProperty(x => x.IsAdmin, true));

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    tokenService.CreateToken(user).AccessToken);

            async Task<bool> AccountingContainsOrder()
            {
                using var result = await client.GetAsync(
                    "/api/admin/accounting/payments");

                Assert.Equal(HttpStatusCode.OK, result.StatusCode);

                using var document = JsonDocument.Parse(
                    await result.Content.ReadAsStringAsync());

                return document.RootElement
                    .GetProperty("payments")
                    .EnumerateArray()
                    .Any(x => x.GetProperty("orderId").GetGuid() == orderId);
            }

            Assert.True(await AccountingContainsOrder());

            await verify.MembershipOrders
                .Where(x => x.Id == orderId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.PaymentStatus, "reported")
                    .SetProperty(x => x.PaymentReportedAtUtc, now.AddHours(-2)));

            Assert.True(await AccountingContainsOrder());

            await verify.MembershipOrders
                .Where(x => x.Id == orderId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.PaymentStatus, "awaiting_transfer")
                    .SetProperty(x => x.PaymentReportedAtUtc, (DateTime?)null)
                    .SetProperty(x => x.Status, "expired"));

            Assert.False(await AccountingContainsOrder());

            Assert.True(await verify.MembershipOrders
                .AnyAsync(x => x.Id == orderId &&
                    x.Status == "expired"));

            // Otomatik servis icin siparisi tekrar beklemeye al.
            Assert.False(await verify.MembershipOrders.AnyAsync(x =>
                x.Id != orderId && x.Status == "pending"));

            await verify.MembershipOrders
                .Where(x => x.Id == orderId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, "pending"));

            using var services = new ServiceCollection()
                .AddDbContext<AppDbContext>(o => o.UseNpgsql(connection))
                .BuildServiceProvider();

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["MembershipOrderExpiry:Enabled"] = "true"
                })
                .Build();

            using var worker = new MembershipOrderExpiryWorker(
                services.GetRequiredService<IServiceScopeFactory>(),
                configuration,
                NullLogger<MembershipOrderExpiryWorker>.Instance);

            using var timeout = new CancellationTokenSource(
                TimeSpan.FromSeconds(90));

            try
            {
                await worker.StartAsync(timeout.Token);

                var deadline = DateTime.UtcNow.AddSeconds(15);

                while (!await verify.MembershipOrders.AnyAsync(x =>
                    x.Id == orderId && x.Status == "expired"))
                {
                    Assert.True(DateTime.UtcNow < deadline,
                        "Otomatik iptal zamaninda gerceklesmedi.");

                    await Task.Delay(250, timeout.Token);
                }

                Assert.False(await AccountingContainsOrder());

                Assert.Equal(1, await verify.EmailOutbox.CountAsync(x =>
                    x.MembershipOrderId == orderId &&
                    x.EventType == "membership_order_expired"));

                // Sonraki periyodik kontrolu bekle.
                await Task.Delay(TimeSpan.FromSeconds(65), timeout.Token);

                Assert.Equal(1, await verify.EmailOutbox.CountAsync(x =>
                    x.MembershipOrderId == orderId &&
                    x.EventType == "membership_order_expired"));
            }
            finally
            {
                await worker.StopAsync(CancellationToken.None);
            }




        }
        finally
        {
            await using var cleanup = new AppDbContext(options);

            await using var transaction =
                await cleanup.Database.BeginTransactionAsync();

            await cleanup.LegalAcceptances
                .Where(x => x.UserId == user.Id)
                .ExecuteDeleteAsync();

            await cleanup.EmailOutbox
                .Where(x => x.RecipientUserId == user.Id &&
                    x.EventType == "membership_order_expired")
                .ExecuteDeleteAsync();

            await cleanup.MembershipOrders
                .Where(x => x.UserId == user.Id)
                .ExecuteDeleteAsync();

            await cleanup.BillingInformations
                .Where(x => x.Id == billing.Id)
                .ExecuteDeleteAsync();

            await cleanup.CategoryLibraryWorks
                .Where(x => x.Id == work.Id)
                .ExecuteDeleteAsync();

            await cleanup.CategoryServices
                .Where(x => x.Id == group.Id)
                .ExecuteDeleteAsync();

            await cleanup.Categories
                .Where(x => x.Id == category.Id)
                .ExecuteDeleteAsync();

            await cleanup.Set<District>()
                .Where(x => x.Id == district.Id)
                .ExecuteDeleteAsync();

            await cleanup.Cities
                .Where(x => x.Id == city.Id)
                .ExecuteDeleteAsync();

            await cleanup.MembershipPlans
                .Where(x => x.Id == otherPlan.Id)
                .ExecuteDeleteAsync();

            await cleanup.BankAccountSettings
                .Where(x => x.Id == bank.Id)
                .ExecuteDeleteAsync();

            await cleanup.Users
                .Where(x => x.Id == user.Id)
                .ExecuteDeleteAsync();

            await transaction.CommitAsync();
        }
    }
}
