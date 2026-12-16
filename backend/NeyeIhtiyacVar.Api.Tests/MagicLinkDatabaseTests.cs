using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class MagicLinkDatabaseTests
{
    [Fact]
    public async Task Provider_token_is_hashed_and_single_use()
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connection));
        HttpTestDatabaseGuard.Validate(connection!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        using var host = Host.CreateDefaultBuilder()
            .UseEnvironment("Development")
            .Build();

        var environment = (IHostEnvironment)host.Services.GetService(
            typeof(IHostEnvironment))!;

        var hasher = new PasswordHasher<AppUser>();

        var user = new AppUser
        {
            Email = $"magic-{Guid.NewGuid():N}@example.invalid",
            DisplayName = "Magic Link Test",
            Role = UserRole.Provider,
            IsActive = true,
            EmailVerifiedAtUtc = DateTime.UtcNow
        };

        user.NormalizedEmail = user.Email.ToUpperInvariant();
        user.PasswordHash = hasher.HashPassword(
            user, "Local-Test-Password-2026!");

        try
        {
            await using (var db = new AppDbContext(options))
            {
                db.Users.Add(user);
                await db.SaveChangesAsync();
            }

            string token;

            await using (var db = new AppDbContext(options))
            {
                var service = new MagicLinkService(db, environment);

                var url = await service.CreateAsync(
                    user.Id, user.Email, "provider_welcome");

                Assert.NotNull(url);

                token = new Uri(url).Fragment["#token=".Length..];

                Assert.Equal(64, token.Length);

                var record = await db.MagicLoginTokens
                    .AsNoTracking()
                    .SingleAsync(x => x.UserId == user.Id);

                Assert.NotEqual(token, record.TokenHash);
                Assert.Equal(
                    MagicLinkService.HashToken(token),
                    record.TokenHash);

                Assert.Equal(
                    TimeSpan.FromMinutes(30),
                    record.ExpiresAtUtc - record.CreatedAtUtc);

                Assert.False(record.RequiresPassword);
                Assert.Null(record.UsedAtUtc);
                Assert.Equal("/panel", record.DestinationPath);
            }

            await using (var db = new AppDbContext(options))
            {
                var service = new MagicLinkService(db, environment);

                var result = await service.ConsumeAsync(
                    token, null, hasher);

                Assert.NotNull(result);
                Assert.Equal("success", result.Status);
                Assert.Equal(user.Id, result.User!.Id);
                Assert.Equal("/panel", result.DestinationPath);
                Assert.True(result.Passwordless);
            }

            await using (var db = new AppDbContext(options))
            {
                var service = new MagicLinkService(db, environment);

                var result = await service.ConsumeAsync(
                    token, null, hasher);

                Assert.Null(result);

                var record = await db.MagicLoginTokens
                    .AsNoTracking()
                    .SingleAsync(x => x.UserId == user.Id);

                Assert.NotNull(record.UsedAtUtc);
            }
        }
        finally
        {
            await using var db = new AppDbContext(options);

            await db.MagicLoginTokens
                .Where(x => x.UserId == user.Id)
                .ExecuteDeleteAsync();

            await db.Users
                .Where(x => x.Id == user.Id)
                .ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Admin_token_requires_password_and_revokes_after_five_failures()
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connection));
        HttpTestDatabaseGuard.Validate(connection!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        using var host = Host.CreateDefaultBuilder()
            .UseEnvironment("Development")
            .Build();

        var environment = (IHostEnvironment)host.Services.GetService(
            typeof(IHostEnvironment))!;

        var hasher = new PasswordHasher<AppUser>();
        const string password = "Admin-Local-Test-2026!";

        var user = new AppUser
        {
            Email = $"magic-admin-{Guid.NewGuid():N}@example.invalid",
            DisplayName = "Magic Link Admin Test",
            Role = UserRole.Admin,
            IsAdmin = true,
            IsActive = true,
            ReceiveApplicationEmailNotifications = true,
            EmailVerifiedAtUtc = DateTime.UtcNow
        };

        user.NormalizedEmail = user.Email.ToUpperInvariant();
        user.PasswordHash = hasher.HashPassword(user, password);

        try
        {
            await using (var db = new AppDbContext(options))
            {
                db.Users.Add(user);
                await db.SaveChangesAsync();
            }

            string token;

            await using (var db = new AppDbContext(options))
            {
                var service = new MagicLinkService(db, environment);

                var url = await service.CreateAsync(
                    user.Id, user.Email, "payment_reported");

                Assert.NotNull(url);
                token = new Uri(url).Fragment["#token=".Length..];

                var record = await db.MagicLoginTokens
                    .AsNoTracking()
                    .SingleAsync(x => x.UserId == user.Id);

                Assert.True(record.RequiresPassword);
                Assert.Equal("/admin/muhasebe", record.DestinationPath);

                Assert.Equal(
                    TimeSpan.FromMinutes(10),
                    record.ExpiresAtUtc - record.CreatedAtUtc);
            }

            await using (var db = new AppDbContext(options))
            {
                var service = new MagicLinkService(db, environment);
                var result = await service.ConsumeAsync(
                    token, null, hasher);

                Assert.NotNull(result);
                Assert.Equal("password_required", result.Status);
                Assert.Null(result.User);

                var record = await db.MagicLoginTokens
                    .AsNoTracking()
                    .SingleAsync(x => x.UserId == user.Id);

                Assert.Equal(0, record.AttemptCount);
                Assert.Null(record.UsedAtUtc);
            }

            for (var attempt = 1; attempt <= 5; attempt++)
            {
                await using var db = new AppDbContext(options);
                var service = new MagicLinkService(db, environment);

                var result = await service.ConsumeAsync(
                    token, "wrong-password", hasher);

                Assert.NotNull(result);
                Assert.Equal("invalid_password", result.Status);
                Assert.Null(result.User);

                var record = await db.MagicLoginTokens
                    .AsNoTracking()
                    .SingleAsync(x => x.UserId == user.Id);

                Assert.Equal(attempt, record.AttemptCount);
                Assert.Null(record.UsedAtUtc);

                if (attempt == 5)
                    Assert.NotNull(record.RevokedAtUtc);
                else
                    Assert.Null(record.RevokedAtUtc);
            }

            await using (var db = new AppDbContext(options))
            {
                var service = new MagicLinkService(db, environment);

                var result = await service.ConsumeAsync(
                    token, password, hasher);

                Assert.Null(result);
            }

            string freshToken;

            await using (var db = new AppDbContext(options))
            {
                var service = new MagicLinkService(db, environment);

                var url = await service.CreateAsync(
                    user.Id, user.Email, "provider_application");

                Assert.NotNull(url);
                freshToken = new Uri(url).Fragment["#token=".Length..];
            }

            await using (var db = new AppDbContext(options))
            {
                var service = new MagicLinkService(db, environment);

                var result = await service.ConsumeAsync(
                    freshToken, password, hasher);

                Assert.NotNull(result);
                Assert.Equal("success", result.Status);
                Assert.Equal(user.Id, result.User!.Id);
                Assert.Equal("/admin/basvurular", result.DestinationPath);
                Assert.False(result.Passwordless);
            }

            await using (var db = new AppDbContext(options))
            {
                var service = new MagicLinkService(db, environment);

                Assert.Null(await service.ConsumeAsync(
                    freshToken, password, hasher));
            }
        }
        finally
        {
            await using var db = new AppDbContext(options);

            await db.MagicLoginTokens
                .Where(x => x.UserId == user.Id)
                .ExecuteDeleteAsync();

            await db.Users
                .Where(x => x.Id == user.Id)
                .ExecuteDeleteAsync();
        }
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("account_mismatch")]
    [InlineData("inactive")]
    [InlineData("concurrent")]
    public async Task Provider_token_security_scenarios(string scenario)
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connection));
        HttpTestDatabaseGuard.Validate(connection!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        using var host = Host.CreateDefaultBuilder()
            .UseEnvironment("Development")
            .Build();

        var environment = (IHostEnvironment)host.Services.GetService(
            typeof(IHostEnvironment))!;

        var hasher = new PasswordHasher<AppUser>();

        var user = new AppUser
        {
            Email = $"magic-security-{Guid.NewGuid():N}@example.invalid",
            DisplayName = "Magic Security Test",
            Role = UserRole.Provider,
            IsActive = true,
            EmailVerifiedAtUtc = DateTime.UtcNow
        };

        user.NormalizedEmail = user.Email.ToUpperInvariant();
        user.PasswordHash = hasher.HashPassword(
            user, "Local-Security-Test-2026!");

        try
        {
            string token;

            await using (var db = new AppDbContext(options))
            {
                db.Users.Add(user);
                await db.SaveChangesAsync();

                var service = new MagicLinkService(db, environment);

                var url = await service.CreateAsync(
                    user.Id, user.Email, "provider_welcome");

                Assert.NotNull(url);
                token = new Uri(url).Fragment["#token=".Length..];
            }

            if (scenario == "expired")
            {
                await using var db = new AppDbContext(options);

                await db.MagicLoginTokens
                    .Where(x => x.UserId == user.Id)
                    .ExecuteUpdateAsync(s => s.SetProperty(
                        x => x.ExpiresAtUtc,
                        DateTime.UtcNow.AddMinutes(-1)));
            }

            if (scenario == "inactive")
            {
                await using var db = new AppDbContext(options);

                await db.Users
                    .Where(x => x.Id == user.Id)
                    .ExecuteUpdateAsync(s => s.SetProperty(
                        x => x.IsActive, false));
            }

            async Task<MagicLinkResult?> Consume(Guid? account = null)
            {
                await using var db = new AppDbContext(options);
                var service = new MagicLinkService(db, environment);

                return await service.ConsumeAsync(
                    token, null, hasher, account);
            }

            if (scenario == "concurrent")
            {
                var results = await Task.WhenAll(
                    Enumerable.Range(0, 8)
                        .Select(_ => Consume()));

                Assert.Single(results,
                    x => x?.Status == "success");

                Assert.Equal(7, results.Count(x => x is null));
            }
            else if (scenario == "account_mismatch")
            {
                var result = await Consume(Guid.NewGuid());

                Assert.NotNull(result);
                Assert.Equal("account_mismatch", result.Status);
                Assert.Null(result.User);
            }
            else
            {
                Assert.Null(await Consume());
            }

            await using (var db = new AppDbContext(options))
            {
                var record = await db.MagicLoginTokens
                    .AsNoTracking()
                    .SingleAsync(x => x.UserId == user.Id);

                if (scenario == "concurrent")
                    Assert.NotNull(record.UsedAtUtc);
                else
                    Assert.Null(record.UsedAtUtc);
            }

            if (scenario == "account_mismatch")
            {
                var result = await Consume(user.Id);

                Assert.NotNull(result);
                Assert.Equal("success", result.Status);
            }
        }
        finally
        {
            await using var db = new AppDbContext(options);

            await db.MagicLoginTokens
                .Where(x => x.UserId == user.Id)
                .ExecuteDeleteAsync();

            await db.Users
                .Where(x => x.Id == user.Id)
                .ExecuteDeleteAsync();
        }
    }

    [Theory]
    [InlineData("general")]
    [InlineData("admin_application")]
    public async Task Outbox_retry_revokes_previous_token(string sourceType)
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connection));
        HttpTestDatabaseGuard.Validate(connection!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        using var host = Host.CreateDefaultBuilder()
            .UseEnvironment("Development")
            .Build();

        var environment = (IHostEnvironment)host.Services.GetService(
            typeof(IHostEnvironment))!;

        var hasher = new PasswordHasher<AppUser>();
        var isAdmin = sourceType == "admin_application";

        var purpose = isAdmin
            ? "provider_application"
            : "provider_welcome";

        var user = new AppUser
        {
            Email = $"magic-outbox-{Guid.NewGuid():N}@example.invalid",
            DisplayName = "Magic Outbox Test",
            Role = isAdmin ? UserRole.Admin : UserRole.Provider,
            IsAdmin = isAdmin,
            IsActive = true,
            ReceiveApplicationEmailNotifications = isAdmin,
            EmailVerifiedAtUtc = DateTime.UtcNow
        };

        user.NormalizedEmail = user.Email.ToUpperInvariant();
        user.PasswordHash = hasher.HashPassword(
            user, "Local-Outbox-Test-2026!");

        var sourceId = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;
        var started = utcNow.AddTicks(-(utcNow.Ticks % 10));
        var retryStarted = started.AddSeconds(1);

        try
        {
            await using (var db = new AppDbContext(options))
            {
                db.Users.Add(user);

                if (isAdmin)
                {
                    db.AdminApplicationEmailOutbox.Add(
                        new AdminApplicationEmailOutbox
                        {
                            Id = sourceId,
                            ProviderApplicationId = Guid.NewGuid(),
                            RecipientUserId = user.Id,
                            ToEmail = user.Email,
                            RecipientName = user.DisplayName,
                            Subject = "Test",
                            Heading = "Test",
                            Message = "Test",
                            Status = "Processing",
                            AttemptCount = 1,
                            ProcessingStartedAtUtc = started
                        });
                }
                else
                {
                    db.EmailOutbox.Add(new EmailOutbox
                    {
                        Id = sourceId,
                        ProviderId = Guid.NewGuid(),
                        EventType = purpose,
                        RecipientUserId = user.Id,
                        ToEmail = user.Email,
                        RecipientName = user.DisplayName,
                        Subject = "Test",
                        Heading = "Test",
                        Message = "Test",
                        Status = "Processing",
                        AttemptCount = 1,
                        ProcessingStartedAtUtc = started
                    });
                }

                await db.SaveChangesAsync();
            }

            async Task<string?> Issue(DateTime time, int attempt)
            {
                await using var db = new AppDbContext(options);
                var service = new MagicLinkService(db, environment);

                return await service.CreateAsync(
                    user.Id, user.Email, purpose,
                    sourceOutboxId: sourceId,
                    sourceOutboxType: sourceType,
                    sourceProcessingStartedAtUtc: time,
                    sourceAttemptCount: attempt);
            }

            var firstUrl = await Issue(started, 1);
            Assert.NotNull(firstUrl);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => Issue(started.AddSeconds(-1), 1));

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => Issue(started, 99));

            await using (var db = new AppDbContext(options))
            {
                var first = await db.MagicLoginTokens
                    .AsNoTracking()
                    .SingleAsync(x => x.UserId == user.Id);

                Assert.Null(first.RevokedAtUtc);
                Assert.Equal(sourceId, first.SourceOutboxId);
                Assert.Equal(sourceType, first.SourceOutboxType);

                if (isAdmin)
                {
                    await db.AdminApplicationEmailOutbox
                        .Where(x => x.Id == sourceId)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(x => x.AttemptCount, 2)
                            .SetProperty(
                                x => x.ProcessingStartedAtUtc,
                                (DateTime?)retryStarted));
                }
                else
                {
                    await db.EmailOutbox
                        .Where(x => x.Id == sourceId)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(x => x.AttemptCount, 2)
                            .SetProperty(
                                x => x.ProcessingStartedAtUtc,
                                (DateTime?)retryStarted));
                }
            }

            var secondUrl = await Issue(retryStarted, 2);
            Assert.NotNull(secondUrl);
            Assert.NotEqual(firstUrl, secondUrl);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => Issue(started, 1));

            await using (var db = new AppDbContext(options))
            {
                var records = await db.MagicLoginTokens
                    .AsNoTracking()
                    .Where(x => x.UserId == user.Id)
                    .ToListAsync();

                Assert.Equal(2, records.Count);
                Assert.Single(records, x => x.RevokedAtUtc != null);
                Assert.Single(records, x => x.RevokedAtUtc == null);

                var firstToken = new Uri(firstUrl)
                    .Fragment["#token=".Length..];

                var secondToken = new Uri(secondUrl)
                    .Fragment["#token=".Length..];

                Assert.NotNull(records.Single(x =>
                    x.TokenHash == MagicLinkService.HashToken(
                        firstToken)).RevokedAtUtc);

                Assert.Null(records.Single(x =>
                    x.TokenHash == MagicLinkService.HashToken(
                        secondToken)).RevokedAtUtc);

                var service = new MagicLinkService(db, environment);

                Assert.Null(await service.ConsumeAsync(
                    firstToken, null, hasher));

                await service.RevokeAsync(secondUrl);

                Assert.Null(await service.ConsumeAsync(
                    secondToken, null, hasher));
            }
        }
        finally
        {
            await using var db = new AppDbContext(options);

            await db.MagicLoginTokens
                .Where(x => x.UserId == user.Id)
                .ExecuteDeleteAsync();

            await db.EmailOutbox
                .Where(x => x.Id == sourceId)
                .ExecuteDeleteAsync();

            await db.AdminApplicationEmailOutbox
                .Where(x => x.Id == sourceId)
                .ExecuteDeleteAsync();

            await db.Users
                .Where(x => x.Id == user.Id)
                .ExecuteDeleteAsync();
        }
    }
}
