using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Email;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class AdminApplicationPushOutboxWorkerTests
{
    [Theory]
    [InlineData("success", "Sent", true)]
    [InlineData("optout", "Cancelled", false)]
    [InlineData("retry", "Pending", true)]
    [InlineData("permanent", "Failed", true)]
    public async Task Push_processing_respects_delivery_and_preferences(
        string scenario, string expectedStatus, bool expectedSend)
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION")
            ?? throw new InvalidOperationException(
                "İzole test veritabanı bağlantısı eksik.");

        HttpTestDatabaseGuard.Validate(connection);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        var userId = Guid.NewGuid();
        var applicationId = Guid.NewGuid();
        var subscriptionId = Guid.NewGuid();
        var pushId = Guid.NewGuid();
        var address = $"push-worker-{userId:N}@example.invalid";

        var sender = new FakePushSender(scenario);

        using var services = new ServiceCollection()
            .AddDbContext<AppDbContext>(o => o.UseNpgsql(connection))
            .AddSingleton<IAdminWebPushSender>(sender)
            .BuildServiceProvider();

        try
        {
            await using (var db = new AppDbContext(options))
            {
                db.Users.Add(new AppUser
                {
                    Id = userId,
                    Email = address,
                    NormalizedEmail = address.ToUpperInvariant(),
                    DisplayName = "Push İşleyici Test Yöneticisi",
                    PasswordHash = "test-only",
                    IsAdmin = true,
                    Role = UserRole.Admin,
                    IsActive = true,
                    ReceiveApplicationPushNotifications = scenario != "optout"
                });

                db.AdminPushSubscriptions.Add(new AdminPushSubscription
                {
                    Id = subscriptionId,
                    UserId = userId,
                    Endpoint = $"https://push.example.invalid/{subscriptionId:N}",
                    P256dh = "test-key",
                    Auth = "test-auth"
                });

                db.AdminApplicationPushOutbox.Add(new AdminApplicationPushOutbox
                {
                    Id = pushId,
                    ProviderApplicationId = applicationId,
                    RecipientUserId = userId,
                    PushSubscriptionId = subscriptionId,
                    Title = "Yeni işletme başvurusu",
                    Message = "Test işletmesi başvurdu.",
                    ActionUrl = "/admin/basvurular",
                    Status = "Pending",
                    NextAttemptAtUtc = DateTime.UtcNow.AddMinutes(-1)
                });

                await db.SaveChangesAsync();
            }

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AdminApplicationPushOutbox:Enabled"] = "true",
                    ["WebPush:VapidSubject"] = "mailto:test@example.invalid",
                    ["WebPush:VapidPublicKey"] = "test-only",
                    ["WebPush:VapidPrivateKey"] = "test-only"
                })
                .Build();

            var worker = new AdminApplicationPushOutboxWorker(
                services.GetRequiredService<IServiceScopeFactory>(),
                configuration,
                NullLogger<AdminApplicationPushOutboxWorker>.Instance);

            var method = typeof(AdminApplicationPushOutboxWorker)
                .GetMethod("ProcessOneAsync",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException(
                    "Push işleme metodu bulunamadı.");

            await ((Task)method.Invoke(
                worker, [CancellationToken.None])!);

            await using var verify = new AppDbContext(options);

            var item = await verify.AdminApplicationPushOutbox
                .AsNoTracking()
                .SingleAsync(x => x.Id == pushId);

            Assert.Equal(expectedStatus, item.Status);
            Assert.Equal(1, item.AttemptCount);
            Assert.Equal(expectedSend ? 1 : 0, sender.SendCount);
            Assert.Null(item.ProcessingStartedAtUtc);

            if (scenario == "success")
            {
                Assert.NotNull(item.SentAtUtc);
                Assert.Null(item.LastError);
            }

            if (scenario == "retry")
            {
                Assert.NotNull(item.LastError);
                Assert.True(item.NextAttemptAtUtc > DateTime.UtcNow);
            }

            if (scenario == "permanent")
            {
                Assert.NotNull(item.LastError);
                Assert.Null(item.SentAtUtc);
            }
        }
        finally
        {
            await using var cleanup = new AppDbContext(options);

            await cleanup.AdminApplicationPushOutbox
                .Where(x => x.Id == pushId &&
                            x.RecipientUserId == userId)
                .ExecuteDeleteAsync();

            await cleanup.AdminPushSubscriptions
                .Where(x => x.Id == subscriptionId &&
                            x.UserId == userId)
                .ExecuteDeleteAsync();

            await cleanup.Users
                .Where(x => x.Id == userId && x.Email == address)
                .ExecuteDeleteAsync();
        }
    }

    private sealed class FakePushSender(string scenario) : IAdminWebPushSender
    {
        public int SendCount { get; private set; }

        public Task<AdminWebPushSendResult> SendAsync(
            string endpoint,
            string p256dh,
            string auth,
            string title,
            string message,
            string actionUrl,
            CancellationToken cancellationToken = default)
        {
            SendCount++;

            Assert.StartsWith("https://", endpoint);
            Assert.Equal("/admin/basvurular", actionUrl);

            var result = scenario switch
            {
                "retry" => new AdminWebPushSendResult(
                    AdminWebPushSendStatus.RetryableFailure,
                    "Simüle edilmiş geçici hata"),

                "permanent" => new AdminWebPushSendResult(
                    AdminWebPushSendStatus.PermanentFailure,
                    "Simüle edilmiş kalıcı hata"),

                _ => new AdminWebPushSendResult(
                    AdminWebPushSendStatus.Sent)
            };

            return Task.FromResult(result);
        }
    }
}
