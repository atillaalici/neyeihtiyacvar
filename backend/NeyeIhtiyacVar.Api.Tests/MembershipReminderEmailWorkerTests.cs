using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;
using NeyeIhtiyacVar.Api.Infrastructure.Email;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class MembershipReminderEmailWorkerTests
{
    [Theory]
    [InlineData("valid", "Sent", 1)]
    [InlineData("renewed", "Failed", 0)]
    [InlineData("changed", "Failed", 0)]
    [InlineData("expired", "Failed", 0)]
    public async Task Reminder_respects_current_membership(
        string scenario, string expectedStatus, int expectedSendCount)
    {
        var connection =
            Environment.GetEnvironmentVariable("NEYE_HTTP_TEST_CONNECTION")
            ?? throw new InvalidOperationException(
                "Test veritabani baglantisi eksik.");

        HttpTestDatabaseGuard.Validate(connection);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        var now = DateTime.UtcNow;
        now = now.AddTicks(-(now.Ticks % 10));

        var expiry = now.AddHours(12);
        var userId = Guid.NewGuid();
        var providerId = Guid.NewGuid();
        var membershipId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var emailId = Guid.NewGuid();

        var address = $"reminder-{userId:N}@example.invalid";
        var sender = new FakeEmailSender();

        using var services = new ServiceCollection()
            .AddDbContext<AppDbContext>(o => o.UseNpgsql(connection))
            .AddSingleton<IEmailSender>(sender)
            .AddSingleton<IHostEnvironment>(
                new Microsoft.Extensions.Hosting.Internal.HostingEnvironment
                {
                    EnvironmentName = Environments.Development
                })
            .AddScoped<MagicLinkService>()
            .BuildServiceProvider();

        try
        {
            await using (var db = new AppDbContext(options))
            {
                Assert.False(await db.EmailOutbox.AnyAsync(
                    x => x.Status == "Pending" ||
                         x.Status == "Processing"));

                db.Users.Add(new AppUser
                {
                    Id = userId,
                    Email = address,
                    NormalizedEmail = address.ToUpperInvariant(),
                    DisplayName = "Hatirlatma Test Kullanici",
                    PasswordHash = "test-only",
                    Role = UserRole.Provider,
                    IsActive = true,
                    EmailVerifiedAtUtc = now
                });

                db.Set<Provider>().Add(new Provider
                {
                    Id = providerId,
                    OwnerUserId = userId,
                    Slug = $"reminder-{providerId:N}",
                    BusinessName = "Hatirlatma Test Isletmesi",
                    IsActive = true
                });

                db.Set<MembershipPlan>().Add(new MembershipPlan
                {
                    Id = planId,
                    Code = $"test-{planId:N}",
                    Name = "Hatirlatma Test Paketi",
                    AnnualPrice = 1500,
                    ServiceLimit = 2,
                    IsActive = true
                });

                db.ProviderMemberships.Add(new ProviderMembership
                {
                    Id = membershipId,
                    ProviderId = providerId,
                    UserId = userId,
                    PlanId = planId,
                    AnnualPriceSnapshot = 1500,
                    ServiceLimitSnapshot = 2,
                    StartsAtUtc = expiry.AddYears(-1),
                    ExpiresAtUtc = expiry,
                    IsActive = true
                });

                db.EmailOutbox.Add(new EmailOutbox
                {
                    Id = emailId,
                    EventType = "membership_reminder_1",
                    ProviderMembershipId = membershipId,
                    MembershipExpiresAtSnapshot = expiry,
                    RecipientUserId = userId,
                    ToEmail = address,
                    RecipientName = "Hatirlatma Test Kullanici",
                    Subject = "Uyelik hatirlatmasi",
                    Heading = "Uyelik yenileme",
                    Message = "Otomatik test bildirimi.",
                    Status = "Pending",
                    NextAttemptAtUtc = now.AddMinutes(-1)
                });

                await db.SaveChangesAsync();

                var membership = await db.ProviderMemberships
                    .SingleAsync(x => x.Id == membershipId);

                if (scenario == "changed")
                    membership.ExpiresAtUtc = expiry.AddHours(2);

                if (scenario == "expired")
                    membership.ExpiresAtUtc = now.AddMinutes(-1);

                if (scenario == "renewed")
                {
                    db.Set<MembershipOrder>().Add(new MembershipOrder
                    {
                        Id = orderId,
                        UserId = userId,
                        ProviderId = providerId,
                        PlanId = planId,
                        RenewalMembershipId = membershipId,
                        OrderType = "renewal",
                        Status = "completed",
                        PaymentStatus = "paid",
                        OriginalAmount = 1500,
                        FinalAmount = 1500,
                        PaidAtUtc = now,
                        CompletedAtUtc = now
                    });

                    db.ProviderMembershipPeriods.Add(
                        new ProviderMembershipPeriod
                        {
                            Id = periodId,
                            ProviderMembershipId = membershipId,
                            MembershipOrderId = orderId,
                            PlanId = planId,
                            StartsAtUtc = expiry,
                            ExpiresAtUtc = expiry.AddYears(1),
                            AnnualPriceSnapshot = 1500,
                            PaidAmount = 1500,
                            ServiceLimitSnapshot = 2
                        });
                }

                await db.SaveChangesAsync();
            }

            var configuration = new ConfigurationBuilder().Build();

            var worker = new EmailOutboxWorker(
                services.GetRequiredService<IServiceScopeFactory>(),
                configuration,
                NullLogger<EmailOutboxWorker>.Instance);

            var method = typeof(EmailOutboxWorker).GetMethod(
                "ProcessOneAsync",
                BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException(
                    "Isleme metodu bulunamadi.");

            await ((Task)method.Invoke(
                worker, [CancellationToken.None])!);

            await using var verify = new AppDbContext(options);

            var item = await verify.EmailOutbox
                .AsNoTracking()
                .SingleAsync(x => x.Id == emailId);

            Assert.Equal(expectedStatus, item.Status);
            Assert.Equal(1, item.AttemptCount);
            Assert.Equal(expectedSendCount, sender.SendCount);
            Assert.Null(item.ProcessingStartedAtUtc);

            if (scenario == "valid")
            {
                Assert.NotNull(item.SentAtUtc);
                Assert.Null(item.LastError);
                Assert.Equal(address, sender.LastRecipient);
                Assert.Contains(
                    "http://localhost:3000/panel/uyeligim",
                    sender.LastHtml ?? "");
            }
            else
            {
                Assert.Null(item.SentAtUtc);
                Assert.Equal(
                    "Alici artik bildirim icin uygun degil.",
                    item.LastError);
            }
        }
        finally
        {
            await using var cleanup = new AppDbContext(options);

            await cleanup.EmailOutbox
                .Where(x => x.Id == emailId)
                .ExecuteDeleteAsync();

            await cleanup.ProviderMembershipPeriods
                .Where(x => x.Id == periodId)
                .ExecuteDeleteAsync();

            await cleanup.Set<MembershipOrder>()
                .Where(x => x.Id == orderId)
                .ExecuteDeleteAsync();

            await cleanup.ProviderMemberships
                .Where(x => x.Id == membershipId)
                .ExecuteDeleteAsync();

            await cleanup.Set<Provider>()
                .Where(x => x.Id == providerId)
                .ExecuteDeleteAsync();

            await cleanup.Set<MembershipPlan>()
                .Where(x => x.Id == planId)
                .ExecuteDeleteAsync();

            await cleanup.Users
                .Where(x => x.Id == userId)
                .ExecuteDeleteAsync();
        }
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public int SendCount { get; private set; }
        public string? LastRecipient { get; private set; }
        public string? LastHtml { get; private set; }

        public Task<EmailSendResult> SendOperationalMessageAsync(
            string toEmail, string displayName, string subject,
            string heading, string message,
            CancellationToken cancellationToken = default,
            string? customHtml = null)
        {
            SendCount++;
            LastRecipient = toEmail;
            LastHtml = customHtml;

            return Task.FromResult(
                new EmailSendResult(true,
                    ProviderMessageId: "fake-reminder-test"));
        }

        public Task<EmailSendResult> SendAccountVerificationCodeAsync(
            string toEmail, string displayName, string code,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new EmailSendResult(true));

        public Task<EmailSendResult> SendPasswordResetCodeAsync(
            string toEmail, string displayName, string code,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new EmailSendResult(true));

        public Task<EmailSendResult> SendModerationNoticeAsync(
            string toEmail, string displayName, string businessName,
            string reason, int violationCount, bool terminated,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new EmailSendResult(true));
    }
}
