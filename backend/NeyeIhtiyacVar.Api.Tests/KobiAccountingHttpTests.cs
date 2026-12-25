using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Endpoints;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;
using NeyeIhtiyacVar.Api.Infrastructure.Membership;
using Npgsql;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class KobiAccountingHttpTests : IAsyncLifetime
{
    private const string Accounting = "/api/admin/accounting";
    private const string Promo = "/api/admin/promotions";
    private const string Validate = "/api/promotions/validate";
    private readonly string key = Guid.NewGuid().ToString("N");
    private readonly AppUser admin = NewUser(true);
    private readonly AppUser customer = NewUser(false);
    private readonly Guid otherId = Guid.NewGuid();
    private readonly Guid organizationId = Guid.NewGuid();
    private Func<AppDbContext, Task>? cleanupRegistration;
    private readonly List<Guid> codeIds = new();
    private readonly List<Guid> campaignIds = new();
    private NeedJobHttpTestFactory? factory;
    private HttpClient client = null!;
    private DbContextOptions<AppDbContext> options = null!;
    private MembershipPlan plan = null!;
    private bool seeded;

    private static AppUser NewUser(bool isAdmin)
    {
        var email = $"kobi-{Guid.NewGuid():N}@example.invalid";
        return new AppUser
        {
            Email = email, NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = "Kobi HTTP Test", PasswordHash = "http-test-only",
            IsAdmin = isAdmin, Role = isAdmin ? UserRole.Admin : UserRole.User,
            IsActive = true, EmailVerifiedAtUtc = DateTime.UtcNow
        };
    }

    private void Login(AppUser user)
    {
        var jwt = new JwtTokenService(Options.Create(new JwtOptions
        {
            Key = "NeedJobHttpTests_Only_Local_Test_Key_2026",
            Issuer = "NeyeIhtiyacVar.Api", Audience = "NeyeIhtiyacVar.Frontend"
        }));
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", jwt.CreateToken(user).AccessToken);
    }

    public async Task InitializeAsync()
    {
        var cs = Environment.GetEnvironmentVariable("NEYE_HTTP_TEST_CONNECTION")
            ?? throw new InvalidOperationException("HTTP test bağlantısı eksik.");
        HttpTestDatabaseGuard.Validate(cs);
        var port = new NpgsqlConnectionStringBuilder(cs).Port;
        if (port != 5437 && Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true")
            throw new InvalidOperationException("Yerel test için yalnızca 5437 kullanılabilir.");

        options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(cs).Options;
        factory = new NeedJobHttpTestFactory { TestConnectionString = cs };
        client = factory.CreateClient();
        await using var db = new AppDbContext(options);
        plan = await db.MembershipPlans.AsNoTracking().SingleAsync(p => p.Code == "kobi" && p.IsActive);
        db.AddRange(admin, customer, new MembershipPlan
        {
            Id = otherId, Name = "Legacy-" + key, Code = "test-" + key[..12],
            AnnualPrice = 2400m, ServiceLimit = 5, WorkLimit = 5, IsActive = false
        });
        await db.SaveChangesAsync();
        seeded = true;
        Login(admin);
    }

    // Her vaka kendi kullanıcılarına ve benzersiz kimliklerine sahiptir.
    // HTTP istekleri ayrı işlemler açtığından temizlik tek bir işlemde yapılır.
    public async Task DisposeAsync()
    {
        client?.Dispose();
        factory?.Dispose();
        if (!seeded) return;
        await using var db = new AppDbContext(options);
        await using var tx = await db.Database.BeginTransactionAsync();
        var orders = db.MembershipOrders.Where(o => o.UserId == customer.Id).Select(o => o.Id);
        await db.AdminAuditLogs.Where(x => x.AdminUserId == admin.Id).ExecuteDeleteAsync();
        await db.EmailOutbox.Where(e => e.RecipientUserId == customer.Id &&
            e.EventType == "membership_order_expired").ExecuteDeleteAsync();
        await db.Invoices.Where(i => orders.Contains(i.MembershipOrderId)).ExecuteDeleteAsync();
        await db.LegalAcceptances.Where(x => x.UserId == customer.Id).ExecuteDeleteAsync();
        await db.MembershipOrders.Where(o => o.UserId == customer.Id).ExecuteDeleteAsync();
        await db.ProviderMemberships.Where(m => m.UserId == customer.Id).ExecuteDeleteAsync();
        await db.Providers.Where(p => p.OwnerUserId == customer.Id).ExecuteDeleteAsync();
        await db.ProviderApplications.Where(p => p.OwnerUserId == customer.Id).ExecuteDeleteAsync();
        if (cleanupRegistration is not null)
            await cleanupRegistration(db);
        if (codeIds.Count > 0)
        {
            await db.PromotionUsages.Where(u => codeIds.Contains(u.PromotionCodeId)).ExecuteDeleteAsync();
            await db.PromotionCodes.Where(p => codeIds.Contains(p.Id)).ExecuteDeleteAsync();
        }
        if (campaignIds.Count > 0)
        {
            await db.PromotionCampaigns.Where(c => campaignIds.Contains(c.Id)).ExecuteDeleteAsync();
            await db.PromotionOrganizations.Where(o => o.Id == organizationId).ExecuteDeleteAsync();
        }
        await db.MembershipPlans.Where(p => p.Id == otherId).ExecuteDeleteAsync();
        await db.Users.Where(u => u.Id == admin.Id || u.Id == customer.Id).ExecuteDeleteAsync();
        await tx.CommitAsync();
    }

    private async Task<JsonElement> Get(string url)
    {
        using var r = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await r.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement> Post(string url, object data, HttpStatusCode expected)
    {
        using var r = await client.PostAsJsonAsync(url, data);
        Assert.True(r.StatusCode == expected, $"POST {url} beklenen {(int)expected}, gelen {(int)r.StatusCode}");
        return await r.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static JsonElement Find(JsonElement rows, Guid id, string field = "id") =>
        Assert.Single(rows.EnumerateArray(), row => row.GetProperty(field).GetGuid() == id);

    private static void CheckFields(JsonElement item)
    {
        foreach (var field in new[] { "planCode", "planName", "planCodeSnapshot", "planNameSnapshot",
                 "previousPlanName", "upgradeStartsNewPeriod", "campaignNameSnapshot",
                 "serviceDescription", "upgradeDescription" })
            Assert.False(item.TryGetProperty(field, out _), $"Beklenmeyen alan: {field}");
    }

    [Fact]
    public async Task Only_admin_can_read_invoices_exports_settings_and_promotions()
    {
        foreach (var path in new[] { Accounting + "/invoices", Accounting + "/invoice-settings",
            Accounting + "/invoices/export?status=pending", Promo, Promo + "/campaigns" })
        {
            client.DefaultRequestHeaders.Authorization = null;
            using var anonymous = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
            Login(customer);
            using var denied = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        }
        Login(admin);
        var settings = (await Get(Accounting + "/invoice-settings")).GetProperty("settings");
        CheckFields(settings);
        Assert.False(string.IsNullOrWhiteSpace(settings.GetProperty("membershipDescription").GetString()));
        var visible = Assert.Single((await Get(Accounting + "/membership-plans")).GetProperty("plans").EnumerateArray());
        Assert.Equal(plan.Id, visible.GetProperty("id").GetGuid());
        Assert.Equal("kobi", visible.GetProperty("code").GetString());
        Assert.Equal(2, visible.GetProperty("serviceLimit").GetInt32());
        Assert.Equal(5, visible.GetProperty("workLimit").GetInt32());
    }

    private async Task<JsonElement> Payment(Guid id) =>
        Find((await Get(Accounting + "/payments")).GetProperty("payments"), id, "orderId");

    private Task<JsonElement> Approve(Guid id, decimal amount, HttpStatusCode status, string suffix = "") =>
        Post($"{Accounting}/payments/{id}/approve",
            new { receivedAmount = amount, paymentReference = key + suffix, note = "HTTP test" }, status);

    private MembershipOrder UnreceivedOrder(string status) => new()
    {
        UserId = customer.Id, PlanId = otherId, PlanCodeSnapshot = "test-" + key[..12],
        OrderType = "initial", PaymentProvider = "bank_transfer", PaymentStatus = status,
        PaymentReportedAtUtc = status == "reported" ? DateTime.UtcNow.AddDays(-2) : null,
        ExpiresAtUtc = DateTime.UtcNow.AddDays(-1), OriginalAmount = 8000m,
        DiscountAmount = 4000m, FinalAmount = 4000m
    };

    private static object BankCheck(JsonElement row, bool confirmed = true) => new
    {
        bankChecked = confirmed,
        expectedPaymentStatus = row.GetProperty("paymentStatus").GetString(),
        expectedUpdatedAtUtc = row.GetProperty("updatedAtUtc").GetString()
    };

    [Theory]
    [InlineData("reported", false)]
    [InlineData("awaiting_transfer", false)]
    [InlineData("reported", true)]
    public async Task Unreceived_closes_only_once_and_preserves_user_and_payment_history(
        string status, bool currentPlan)
    {
        await using var db = new AppDbContext(options);
        var order = UnreceivedOrder(status);
        if (currentPlan)
        {
            order.PlanId = plan.Id;
            order.PlanCodeSnapshot = plan.Code;
        }
        db.Add(order);
        await db.SaveChangesAsync();
        await db.Entry(order).ReloadAsync();
        var reported = order.PaymentReportedAtUtc;
        var row = await Payment(order.Id);
        Assert.True(row.GetProperty("canMarkUnreceived").GetBoolean());
        Assert.Equal(currentPlan && status == "reported", row.GetProperty("canReview").GetBoolean());
        var url = $"{Accounting}/payments/{order.Id}/not-received";
        var body = BankCheck(row);
        await Post(url, BankCheck(row, false), HttpStatusCode.BadRequest);
        client.DefaultRequestHeaders.Authorization = null;
        using (var anonymous = await client.PostAsJsonAsync(url, body))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Login(customer);
        using (var denied = await client.PostAsJsonAsync(url, body))
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.False(await db.EmailOutbox.AnyAsync(x => x.MembershipOrderId == order.Id));

        Login(admin);
        var responses = await Task.WhenAll(client.PostAsJsonAsync(url, body), client.PostAsJsonAsync(url, body));
        using var first = responses[0];
        using var second = responses[1];
        var success = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        var result = await success.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(result.GetProperty("emailQueued").GetBoolean());
        await Post(url, body, HttpStatusCode.Conflict);
        await Approve(order.Id, order.FinalAmount, HttpStatusCode.Conflict);
        await db.Entry(order).ReloadAsync();
        Assert.Equal("expired", order.Status);
        Assert.Equal(status, order.PaymentStatus);
        Assert.Equal(reported, order.PaymentReportedAtUtc);
        Assert.Equal(4000m, order.FinalAmount);
        Assert.Equal(currentPlan ? plan.Id : otherId, order.PlanId);
        Assert.Null(order.PaidAtUtc);
        Assert.Null(order.CompletedAtUtc);
        Assert.Equal(admin.Id, order.PaymentReviewedByUserId);
        Assert.NotNull(order.PaymentReviewedAtUtc);
        Assert.False(await MembershipOrderExpiryService.EligibleOrders(db, DateTime.UtcNow)
            .AnyAsync(o => o.Id == order.Id));
        var email = await db.EmailOutbox.SingleAsync(x => x.MembershipOrderId == order.Id);
        Assert.Equal("membership_order_expired", email.EventType);
        Assert.Equal("Pending", email.Status);
        Assert.Equal(customer.Email, email.ToEmail);
        Assert.Equal(customer.Id, email.RecipientUserId);
        Assert.Contains("Kullanıcı hesabınız aktif", email.Message);
        Assert.Contains("tekrar ödeme yapmadan", email.Message);
        Assert.Equal(1, await db.AdminAuditLogs.CountAsync(a => a.AdminUserId == admin.Id &&
            a.Action == "accounting.payment.not_received" && a.EntityId == order.Id.ToString()));
        var user = await db.Users.SingleAsync(u => u.Id == customer.Id);
        Assert.True(user.IsActive);
        Assert.Equal(UserRole.User, user.Role);
        Assert.False(await db.Invoices.AnyAsync(i => i.MembershipOrderId == order.Id));
        Assert.False(await db.Providers.AnyAsync(p => p.OwnerUserId == customer.Id));
        Assert.False(await db.ProviderMemberships.AnyAsync(m => m.UserId == customer.Id));
    }

    [Theory]
    [InlineData("renewal")]
    [InlineData("upgrade")]
    [InlineData("paid")]
    [InlineData("open")]
    [InlineData("reference")]
    [InlineData("reviewed")]
    [InlineData("zero")]
    [InlineData("unverified")]
    [InlineData("stale")]
    [InlineData("changed_status")]
    [InlineData("already_queued")]
    public async Task Unreceived_rejects_ineligible_or_stale_orders(string reason)
    {
        await using var db = new AppDbContext(options);
        var order = UnreceivedOrder("reported");
        switch (reason)
        {
            case "renewal": case "upgrade": order.OrderType = reason; break;
            case "paid": order.PaidAtUtc = DateTime.UtcNow; break;
            case "open": order.ExpiresAtUtc = DateTime.UtcNow.AddHours(1); break;
            case "reference": order.PaymentReference = key; break;
            case "reviewed": order.PaymentReviewedAtUtc = DateTime.UtcNow; break;
            case "zero": order.FinalAmount = 0m; break;
            case "unverified":
                (await db.Users.SingleAsync(u => u.Id == customer.Id)).EmailVerifiedAtUtc = null;
                break;
            case "already_queued":
                db.EmailOutbox.Add(new EmailOutbox
                {
                    EventType = "membership_order_expired", MembershipOrderId = order.Id,
                    RecipientUserId = customer.Id, ToEmail = customer.Email, RecipientName = customer.DisplayName,
                    Subject = "Test", Heading = "Test", Message = "Test"
                });
                break;
        }
        db.Add(order);
        await db.SaveChangesAsync();
        var row = await Payment(order.Id);
        Assert.Equal(reason is "stale" or "changed_status", row.GetProperty("canMarkUnreceived").GetBoolean());
        if (reason == "stale") order.UpdatedAtUtc = DateTime.UtcNow.AddSeconds(5);
        if (reason == "changed_status")
        {
            order.PaymentStatus = "awaiting_transfer";
            order.PaymentReportedAtUtc = null;
        }
        await db.SaveChangesAsync();
        await Post($"{Accounting}/payments/{order.Id}/not-received", BankCheck(row), HttpStatusCode.Conflict);
        await db.Entry(order).ReloadAsync();
        Assert.Equal("pending", order.Status);
        Assert.Equal(reason == "already_queued" ? 1 : 0,
            await db.EmailOutbox.CountAsync(e => e.MembershipOrderId == order.Id));
        Assert.False(await db.AdminAuditLogs.AnyAsync(a => a.AdminUserId == admin.Id));
    }

    [Theory]
    [InlineData("upgrade", "kobi", false)]
    [InlineData("initial", "avantaj", false)]
    [InlineData("renewal", "kobi", true)]
    public async Task Non_eligible_orders_cannot_be_approved(string type, string code, bool wrongPlanId)
    {
        await using var db = new AppDbContext(options);
        var order = new MembershipOrder
        {
            UserId = customer.Id, PlanId = wrongPlanId ? otherId : plan.Id,
            PlanCodeSnapshot = code, PlanNameSnapshot = "Legacy-" + key, OrderType = type,
            CampaignNameSnapshot = "Legacy-" + key, PaymentProvider = "bank_transfer",
            PaymentStatus = "reported", PaymentReportedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddHours(72), OriginalAmount = 2400m, FinalAmount = 2400m
        };
        db.Add(order);
        await db.SaveChangesAsync();
        var row = await Payment(order.Id);
        CheckFields(row);
        Assert.DoesNotContain(key, row.ToString());
        Assert.Equal(type == "upgrade" ? "membership" : type, row.GetProperty("orderType").GetString());
        Assert.False(row.GetProperty("canReview").GetBoolean());
        var result = await Approve(order.Id, 2400m, HttpStatusCode.Conflict);
        Assert.Equal("Sipariş ödeme onayına uygun değil.", result.GetProperty("message").GetString());
        await db.Entry(order).ReloadAsync();
        Assert.Equal("pending", order.Status);
        Assert.Equal("reported", order.PaymentStatus);
        Assert.Null(order.PaymentReference);
        Assert.Null(order.PaidAtUtc);
        Assert.False(await db.Invoices.AnyAsync(x => x.MembershipOrderId == order.Id));
    }

    [Fact]
    public async Task Initial_payment_uses_order_total_and_does_not_duplicate_membership()
    {
        await using var db = new AppDbContext(options);
        var slug = "test-" + key;
        var city = new City { Slug = slug, Name = "Test City " + key };
        var district = new District { CityId = city.Id, Slug = slug, Name = "Test District " + key };
        var category = new Category { Slug = slug, Name = "Test Category " + key };
        var group = new CategoryService { CategoryId = category.Id, Name = "Test Service" };
        var work = new CategoryLibraryWork { CategoryServiceId = group.Id,
            Name = "Test Work", NormalizedName = "TEST WORK" };
        var billing = new BillingInformation
        {
            UserId = customer.Id, NameOrTitle = "HTTP Test", FullName = "HTTP Test",
            Email = customer.Email, Phone = "5000000000", Address = "Test address",
            City = city.Name, District = district.Name
        };
        db.AddRange(city, district, category, group, work, billing);
        var bank = new BankAccountSettings
        {
            BankName = "TEST BANK", AccountHolder = "TEST ONLY",
            Iban = "TR000000000000000000000000", IsActive = true
        };
        var addBank = !await db.BankAccountSettings.AnyAsync(x => x.IsActive);
        if (addBank) db.Add(bank);
        await db.SaveChangesAsync();
        cleanupRegistration = async cleanup =>
        {
            await cleanup.BillingInformations.Where(b => b.Id == billing.Id).ExecuteDeleteAsync();
            await cleanup.CategoryLibraryWorks.Where(w => w.Id == work.Id).ExecuteDeleteAsync();
            await cleanup.CategoryServices.Where(g => g.Id == group.Id).ExecuteDeleteAsync();
            await cleanup.Categories.Where(c => c.Id == category.Id).ExecuteDeleteAsync();
            await cleanup.Set<District>().Where(d => d.Id == district.Id).ExecuteDeleteAsync();
            await cleanup.Cities.Where(c => c.Id == city.Id).ExecuteDeleteAsync();
            if (addBank)
                await cleanup.BankAccountSettings.Where(b => b.Id == bank.Id).ExecuteDeleteAsync();
        };

        var draft = new MembershipRegistrationDraft(
            BusinessName: "HTTP Test Business", ApplicantName: "HTTP Test",
            PhoneNumber: "5000000000", CitySlug: city.Slug, DistrictSlug: district.Slug,
            CategorySlug: "", ServiceSlug: "", AdditionalCategorySlug: null,
            AdditionalServiceSlug: null, CategoryServiceIds: [group.Id], CategoryLibraryWorkIds: [work.Id]);
        var amount = MembershipPlanPricingService.Calculate(plan, DateTime.UtcNow).EffectiveAnnualPrice;
        Assert.True(amount > 0);
        Login(customer);
        var created = await Post("/api/membership-orders", new CreateMembershipOrderRequest(
            PlanCode: "kobi", PromotionCode: null, RegistrationDraft: draft,
            LegalAccepted: true, LegalVersion: "3.0", ExpectedAmount: amount,
            ExpectedPlanName: plan.Name,
            ExpectedAnnualPrice: plan.AnnualPrice,
            ExpectedServiceLimit: plan.ServiceLimit,
            ExpectedWorkLimit: plan.WorkLimit,
            ExpectedScopeConfirmed: true,
                ExpectedEffectivePrice: amount), HttpStatusCode.Created);
        var id = created.GetProperty("orderId").GetGuid();
        // Bildirim kuyruğunu tetiklemeden yalnızca bu test siparişini bildirildi durumuna getir.
        var order = await db.MembershipOrders.SingleAsync(o => o.Id == id && o.UserId == customer.Id);
        Assert.Equal("awaiting_transfer", order.PaymentStatus);
        Assert.Equal(amount, order.FinalAmount);
        order.PaymentStatus = "reported";
        order.PaymentReportedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        using (var denied = await client.PostAsJsonAsync($"{Accounting}/payments/{id}/approve",
            new { receivedAmount = amount, paymentReference = key }))
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        Login(admin);
        Assert.True((await Payment(id)).GetProperty("canReview").GetBoolean());
        await Approve(id, amount + 1m, HttpStatusCode.BadRequest);
        await db.Entry(order).ReloadAsync();
        Assert.Equal("reported", order.PaymentStatus);
        Assert.Null(order.PaidAtUtc);
        Assert.False(await db.Providers.AnyAsync(p => p.OwnerUserId == customer.Id));

        var approved = await Approve(id, amount, HttpStatusCode.OK);
        Assert.True(approved.GetProperty("completed").GetBoolean());
        Assert.True((await Approve(id, amount, HttpStatusCode.OK)).GetProperty("completed").GetBoolean());
        await Approve(id, amount, HttpStatusCode.Conflict, "-other");
        Assert.False((await Payment(id)).GetProperty("canReview").GetBoolean());
        await db.Entry(order).ReloadAsync();
        Assert.Equal("paid", order.PaymentStatus);
        Assert.Equal("completed", order.Status);
        Assert.Equal(key, order.PaymentReference);
        Assert.Equal(amount, order.FinalAmount);
        Assert.Equal(admin.Id, order.PaymentReviewedByUserId);
        var membership = await db.ProviderMemberships.SingleAsync(m => m.UserId == customer.Id);
        Assert.Equal(approved.GetProperty("membershipId").GetGuid(), membership.Id);
        Assert.Equal(plan.Id, membership.PlanId);
        Assert.Equal(2, membership.ServiceLimitSnapshot);
        using var rights = JsonDocument.Parse(membership.FeaturesSnapshotJson!);
        Assert.Equal(5, rights.RootElement.GetProperty("WorkLimit").GetInt32());
        Assert.Equal(approved.GetProperty("applicationId").GetGuid(),
            (await db.ProviderApplications.SingleAsync(a => a.OwnerUserId == customer.Id)).Id);
        Assert.Equal(1, await db.AdminAuditLogs.CountAsync(a => a.AdminUserId == admin.Id &&
            a.Action == "accounting.payment.approve" && a.EntityId == id.ToString()));
    }

    [Theory]
    [InlineData("upgrade", "avantaj", "membership", "Üyelik işlemi")]
    [InlineData("initial", "profesyonel", "initial", "Yeni üyelik")]
    [InlineData("renewal", "kobi", "renewal", "Üyelik yenileme")]
    public async Task Invoice_list_issue_and_both_exports_keep_original_amounts(
        string type, string code, string displayedType, string label)
    {
        await using var db = new AppDbContext(options);
        var title = "Test-" + key;
        var marker = "Legacy-" + key;
        var description = code == "kobi" ? "Yıllık vitrin hizmeti" : marker;
        var summary = code == "kobi" ? description : "Dijital üyelik hizmeti";
        var order = new MembershipOrder
        {
            UserId = customer.Id, PlanId = code == "kobi" ? plan.Id : otherId,
            PlanNameSnapshot = code == "kobi" ? "KOBİ" : marker, PlanCodeSnapshot = code,
            OrderType = type, Status = "completed", PaymentStatus = "paid", PaymentProvider = "bank_transfer",
            PaidAtUtc = DateTime.UtcNow, CompletedAtUtc = DateTime.UtcNow, PaymentReference = key,
            OriginalAmount = 2400m, FinalAmount = 2400m,
            BankAccountSnapshotJson = JsonSerializer.Serialize(new { Description = title })
        };
        var invoice = new Invoice
        {
            MembershipOrderId = order.Id, ServiceDescription = description,
            BillingSnapshotJson = JsonSerializer.Serialize(new { NameOrTitle = title, BillingType = "company" }),
            NetAmount = 2000m, VatRate = 20m, VatAmount = 400m, TotalAmount = 2400m
        };
        db.AddRange(order, invoice);
        await db.SaveChangesAsync();
        var before = await db.MembershipOrders.AsNoTracking().SingleAsync(x => x.Id == order.Id);
        var payment = await Payment(order.Id);
        CheckFields(payment);
        Assert.Equal(displayedType, payment.GetProperty("orderType").GetString());
        Assert.False(payment.GetProperty("canReview").GetBoolean());
        Assert.Equal(2400m, payment.GetProperty("finalAmount").GetDecimal());
        var number = "TEST" + key.ToUpperInvariant();
        var request = new { invoiceNumber = number, invoiceType = "e-arsiv", invoiceDate = DateOnly.FromDateTime(DateTime.UtcNow) };
        var issue = $"{Accounting}/invoices/{invoice.Id}/issue";

        async Task Verify(string status)
        {
            var row = Find((await Get(Accounting + "/invoices")).GetProperty("invoices"), invoice.Id);
            CheckFields(row);
            Assert.DoesNotContain(marker, row.ToString());
            Assert.Equal(status, row.GetProperty("status").GetString());
            Assert.Equal(displayedType, row.GetProperty("orderType").GetString());
            Assert.Equal(summary, row.GetProperty("serviceSummary").GetString());
            Assert.Equal(2400m, row.GetProperty("totalAmount").GetDecimal());
            Assert.Equal(400m, row.GetProperty("vatAmount").GetDecimal());
            using var r = await client.GetAsync($"{Accounting}/invoices/export?status={status}");
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            Assert.True(r.Headers.CacheControl?.NoStore == true);
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                r.Content.Headers.ContentType?.MediaType);
            using var stream = new MemoryStream(await r.Content.ReadAsByteArrayAsync());
            using var book = new XLWorkbook(stream);
            var sheet = book.Worksheet(status == "pending" ? "Fatura Kesilecekler" : "Kesilen Faturalar");
            Assert.Equal(23, sheet.Row(1).LastCellUsed()!.Address.ColumnNumber);
            Assert.Equal("Hizmet Özeti", sheet.Cell(1, 12).GetString());
            Assert.Equal("Hizmet Türü", sheet.Cell(1, 13).GetString());
            Assert.Equal("İşlem Türü", sheet.Cell(1, 14).GetString());
            var line = Assert.Single(sheet.RowsUsed(), x => x.Cell(3).GetString() == title);
            Assert.All(line.CellsUsed(), c => Assert.DoesNotContain(marker, c.GetString()));
            Assert.Equal(summary, line.Cell(12).GetString());
            Assert.Equal("Dijital üyelik", line.Cell(13).GetString());
            Assert.Equal(label, line.Cell(14).GetString());
            Assert.Equal(2000m, line.Cell(15).GetValue<decimal>());
            Assert.Equal(20m, line.Cell(16).GetValue<decimal>());
            Assert.Equal(400m, line.Cell(17).GetValue<decimal>());
            Assert.Equal(2400m, line.Cell(18).GetValue<decimal>());
            Assert.Equal(status == "pending" ? "" : number, line.Cell(21).GetString());
            Assert.Equal(status == "pending" ? "Bekliyor" : "Kesildi", line.Cell(23).GetString());
        }

        await Verify("pending");
        await Post(issue, request, HttpStatusCode.OK);
        await Post(issue, request, HttpStatusCode.OK);
        await Post(issue, request with { invoiceNumber = number + "X" }, HttpStatusCode.Conflict);
        await Verify("issued");
        using var invalid = await client.GetAsync(Accounting + "/invoices/export?status=other");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        await db.Entry(invoice).ReloadAsync();
        Assert.Equal(description, invoice.ServiceDescription);
        Assert.Equal(number, invoice.InvoiceNumber);
        Assert.Equal(admin.Id, invoice.IssuedByUserId);
        Assert.Equal(1, await db.AdminAuditLogs.CountAsync(x => x.AdminUserId == admin.Id &&
            x.Action == "accounting.invoice.issue" && x.EntityId == invoice.Id.ToString()));
        var after = await db.MembershipOrders.AsNoTracking().SingleAsync(x => x.Id == order.Id);
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(after));
    }

    private PromotionCampaign Campaign(string? scope, int count)
    {
        var campaign = new PromotionCampaign
        {
            OrganizationId = organizationId, Name = "Campaign-" + Guid.NewGuid().ToString("N"),
            CodePrefix = "K" + Guid.NewGuid().ToString("N")[..14].ToUpperInvariant(),
            PlanCode = scope, DiscountValue = 10m, Quantity = count
        };
        campaignIds.Add(campaign.Id);
        return campaign;
    }

    private PromotionCode Code(PromotionCampaign campaign, string? scope, bool used = false)
    {
        var code = new PromotionCode
        {
            CampaignId = campaign.Id, Code = campaign.CodePrefix + "-" + codeIds.Count,
            PlanCode = scope, DiscountValue = 10m, UsedCount = used ? 1 : 0,
            UsedAtUtc = used ? DateTime.UtcNow : null
        };
        codeIds.Add(code.Id);
        return code;
    }

    [Fact]
    public async Task Code_validation_and_status_respect_both_code_and_campaign_scope()
    {
        await using var db = new AppDbContext(options);
        var visible = Campaign("kobi", 3);
        var hidden = Campaign("avantaj", 1);
        var valid = Code(visible, "kobi");
        var generic = Code(visible, null);
        var wrongCode = Code(visible, "profesyonel");
        var wrongParent = Code(hidden, "kobi");
        db.AddRange(new PromotionOrganization { Id = organizationId, Name = "Org-" + key },
            visible, hidden, valid, generic, wrongCode, wrongParent);
        await db.SaveChangesAsync();

        var list = await Get(Promo);
        CheckFields(Find(list, valid.Id));
        CheckFields(Find(list, generic.Id));
        var campaigns = await Get(Promo + "/campaigns");
        var item = Find(campaigns, visible.Id);
        CheckFields(item);
        Assert.Equal(2, item.GetProperty("totalCodes").GetInt32());
        Assert.DoesNotContain(campaigns.EnumerateArray(), c => c.GetProperty("id").GetGuid() == hidden.Id);
        var detail = await Get($"{Promo}/campaigns/{visible.Id}");
        CheckFields(detail.GetProperty("campaign"));
        var codes = detail.GetProperty("codes");
        Assert.Equal(2, codes.GetArrayLength());
        CheckFields(Find(codes, generic.Id));
        CheckFields(Find(codes, valid.Id));
        using var missing = await client.GetAsync($"{Promo}/campaigns/{hidden.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        var disable = new { isActive = false };
        await Post($"{Promo}/campaigns/{hidden.Id}/status", disable, HttpStatusCode.NotFound);
        foreach (var code in new[] { wrongCode, wrongParent })
        {
            Assert.DoesNotContain(list.EnumerateArray(), x => x.GetProperty("id").GetGuid() == code.Id);
            await Post($"{Promo}/{code.Id}/status", disable, HttpStatusCode.NotFound);
        }

        client.DefaultRequestHeaders.Authorization = null;
        var result = await Post(Validate, new { code = valid.Code, planCode = "kobi" }, HttpStatusCode.OK);
        Assert.True(result.GetProperty("valid").GetBoolean());
        Assert.Equal("kobi", result.GetProperty("planCode").GetString());
        Assert.Equal(valid.Id, result.GetProperty("id").GetGuid());
        var original = result.GetProperty("originalPrice").GetDecimal();
        var discount = result.GetProperty("discountAmount").GetDecimal();
        Assert.True(original > 0m);
        Assert.Equal(decimal.Round(original * 0.10m, 2, MidpointRounding.AwayFromZero), discount);
        Assert.Equal(original - discount, result.GetProperty("finalPrice").GetDecimal());
        await Post(Validate, new { code = valid.Code, planCode = "avantaj" }, HttpStatusCode.BadRequest);
        await Post(Validate, new { code = wrongParent.Code, planCode = "kobi" }, HttpStatusCode.BadRequest);

        Login(admin);
        var changed = await Post($"{Promo}/campaigns/{visible.Id}/status", disable, HttpStatusCode.OK);
        Assert.Equal(2, changed.GetProperty("affectedUnusedCodes").GetInt32());
        foreach (var code in new[] { valid, generic, wrongCode, wrongParent })
        {
            await db.Entry(code).ReloadAsync();
            Assert.Equal(code.Id == wrongCode.Id || code.Id == wrongParent.Id, code.IsActive);
            Assert.Equal(0, code.UsedCount);
        }
        await db.Entry(hidden).ReloadAsync();
        Assert.True(hidden.IsActive);
        Assert.False(await db.PromotionUsages.AnyAsync(u => codeIds.Contains(u.PromotionCodeId)));
    }

    [Fact]
    public async Task Mixed_campaign_counts_only_eligible_usages_without_changing_history()
    {
        await using var db = new AppDbContext(options);
        var campaign = Campaign(null, 3);
        var valid = Code(campaign, null, true);
        var legacy = Code(campaign, null, true);
        var excluded = Code(campaign, "avantaj", true);
        PromotionUsage Usage(PromotionCode code, string scope, decimal discount) => new()
        {
            CampaignId = campaign.Id, OrganizationId = organizationId, PromotionCodeId = code.Id,
            PlanCode = scope, OriginalPrice = discount * 10m, DiscountAmount = discount,
            FinalPrice = discount * 9m, UserDisplayName = "Test-" + code.Code
        };
        var allowed = Usage(valid, "kobi", 120m);
        var old = Usage(legacy, "profesyonel", 500m);
        var mismatched = Usage(excluded, "kobi", 240m);
        db.AddRange(new PromotionOrganization { Id = organizationId, Name = "Org-" + key },
            campaign, valid, legacy, excluded, allowed, old, mismatched);
        await db.SaveChangesAsync();

        async Task<string> History() => JsonSerializer.Serialize(await db.PromotionUsages.AsNoTracking()
            .Where(x => x.CampaignId == campaign.Id).OrderBy(x => x.Id).ToListAsync());
        var before = await History();
        var item = Find(await Get(Promo + "/campaigns"), campaign.Id);
        var detail = await Get($"{Promo}/campaigns/{campaign.Id}");
        var summary = detail.GetProperty("summary");
        Assert.Equal(1, item.GetProperty("participantCount").GetInt32());
        Assert.Equal(1, item.GetProperty("totalCodes").GetInt32());
        Assert.Equal(1, item.GetProperty("usedCodes").GetInt32());
        var listed = await Get(Promo);
        Assert.DoesNotContain(listed.EnumerateArray(), row => row.GetProperty("id").GetGuid() == legacy.Id);
        Assert.DoesNotContain(listed.EnumerateArray(), row => row.GetProperty("id").GetGuid() == excluded.Id);
        CheckFields(Find(listed, valid.Id));
        var shown = Assert.Single(detail.GetProperty("codes").EnumerateArray());
        Assert.Equal(valid.Id, shown.GetProperty("id").GetGuid());
        Assert.Equal(1, summary.GetProperty("total").GetInt32());
        Assert.Equal(1, summary.GetProperty("used").GetInt32());
        Assert.Equal(120m, item.GetProperty("totalDiscount").GetDecimal());
        Assert.Equal(1, summary.GetProperty("participants").GetInt32());
        Assert.Equal(120m, summary.GetProperty("totalDiscount").GetDecimal());
        var usage = Assert.Single(detail.GetProperty("usages").EnumerateArray());
        CheckFields(usage);
        Assert.Equal(allowed.Id, usage.GetProperty("id").GetGuid());
        Assert.Equal(1080m, usage.GetProperty("finalPrice").GetDecimal());
        Assert.Equal(before, await History());
    }
}
