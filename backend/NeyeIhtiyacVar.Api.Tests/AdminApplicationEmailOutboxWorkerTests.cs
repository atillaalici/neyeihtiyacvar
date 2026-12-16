using System.Reflection;
using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NeyeIhtiyacVar.Api.Infrastructure.Email;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;
using Microsoft.Extensions.Hosting;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class AdminApplicationEmailOutboxWorkerTests
{

    [Theory]
    [InlineData("success", "Sent", true)]
    [InlineData("optout", "Cancelled", false)]
    [InlineData("failure", "Pending", true)]
    public async Task Application_email_processing_respects_delivery_and_preferences(
        string scenario, string expectedStatus, bool expectedSend)
    {
        var connection = Environment.GetEnvironmentVariable("NEYE_HTTP_TEST_CONNECTION")
            ?? throw new InvalidOperationException("Test veritabanı bağlantısı eksik.");

        HttpTestDatabaseGuard.Validate(connection);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        var userId = Guid.NewGuid();
        var applicationId = Guid.NewGuid();
        var emailId = Guid.NewGuid();
        var address = $"admin-test-{userId:N}@example.invalid";

        var sender = new FakeEmailSender(scenario != "failure");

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
                db.Users.Add(new AppUser
                {
                    Id = userId,
                    Email = address,
                    NormalizedEmail = address.ToUpperInvariant(),
                    DisplayName = "Bildirim Test Yöneticisi",
                    PasswordHash = "test-only",
                    IsAdmin = true,
                    Role = UserRole.Admin,
                    IsActive = true,
                    EmailVerifiedAtUtc = DateTime.UtcNow,
                    ReceiveApplicationEmailNotifications = scenario != "optout"
                });

                db.AdminApplicationEmailOutbox.Add(new AdminApplicationEmailOutbox
                {
                    Id = emailId,
                    ProviderApplicationId = applicationId,
                    RecipientUserId = userId,
                    ToEmail = address,
                    RecipientName = "Bildirim Test Yöneticisi",
                    Subject = "Yeni işletme başvurusu",
                    Heading = "Yeni bir işletme başvurusu var",
                    Message = "Test başvurusu oluşturuldu.",
                    Status = "Pending",
                    NextAttemptAtUtc = DateTime.UtcNow.AddMinutes(-1)
                });

                await db.SaveChangesAsync();
            }

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AdminApplicationEmailOutbox:Enabled"] = "true",
                    ["Email:ResendApiKey"] = "test-only",
                    ["Email:FromAddress"] = "test@example.invalid"
                })
                .Build();

            var worker = new AdminApplicationEmailOutboxWorker(
                services.GetRequiredService<IServiceScopeFactory>(),
                configuration,
                new Microsoft.Extensions.Hosting.Internal.HostingEnvironment
                {
                    EnvironmentName = Microsoft.Extensions.Hosting.Environments.Development
                },
                NullLogger<AdminApplicationEmailOutboxWorker>.Instance);

            var method = typeof(AdminApplicationEmailOutboxWorker).GetMethod(
                "ProcessOneAsync", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("İşleme metodu bulunamadı.");

            await ((Task)method.Invoke(worker, [CancellationToken.None])!);

            await using var verify = new AppDbContext(options);
            var item = await verify.AdminApplicationEmailOutbox
                .AsNoTracking()
                .SingleAsync(x => x.Id == emailId);

            Assert.Equal(expectedStatus, item.Status);
            Assert.Equal(1, item.AttemptCount);
            Assert.Equal(expectedSend ? 1 : 0, sender.SendCount);

            if (scenario == "success")
            {
                Assert.NotNull(item.SentAtUtc);
                Assert.Null(item.LastError);
            }

            if (scenario == "failure")
            {
                Assert.NotNull(item.LastError);
                Assert.True(item.NextAttemptAtUtc > DateTime.UtcNow);
            }
        }
        finally
        {
            await using var cleanup = new AppDbContext(options);

            await cleanup.MagicLoginTokens
                .Where(x => x.UserId == userId &&
                            x.SourceOutboxId == emailId)
                .ExecuteDeleteAsync();

            await cleanup.AdminApplicationEmailOutbox
                .Where(x => x.Id == emailId && x.RecipientUserId == userId)
                .ExecuteDeleteAsync();

            await cleanup.Users
                .Where(x => x.Id == userId && x.Email == address)
                .ExecuteDeleteAsync();
        }
    }

    private sealed class FakeEmailSender(bool success) : IEmailSender
    {
        public int SendCount { get; private set; }

        public Task<EmailSendResult> SendOperationalMessageAsync(
            string toEmail, string displayName, string subject,
            string heading, string message,
            CancellationToken cancellationToken = default,
            string? customHtml = null)
        {
            SendCount++;
            return Task.FromResult(success
                ? new EmailSendResult(true, ProviderMessageId: "fake-test-id")
                : new EmailSendResult(false, ErrorMessage: "Simüle edilmiş gönderim hatası"));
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

    [Fact]
    public async Task Disabled_worker_stops_without_processing()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AdminApplicationEmailOutbox:Enabled"] = "false"
            })
            .Build();

        using var services = new ServiceCollection()
            .BuildServiceProvider();

        var worker = new AdminApplicationEmailOutboxWorker(
            services.GetRequiredService<IServiceScopeFactory>(),
            configuration,
            new Microsoft.Extensions.Hosting.Internal.HostingEnvironment
            {
                EnvironmentName = Microsoft.Extensions.Hosting.Environments.Development
            },
            NullLogger<AdminApplicationEmailOutboxWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);
    }
}
