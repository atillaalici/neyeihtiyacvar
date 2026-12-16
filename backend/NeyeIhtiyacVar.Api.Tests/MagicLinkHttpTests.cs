using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class MagicLinkHttpTests
{
    [Fact]
    public async Task Provider_magic_session_cannot_gain_admin_access()
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connection));
        HttpTestDatabaseGuard.Validate(connection!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        using var factory = new NeedJobHttpTestFactory
        {
            TestConnectionString = connection!
        };

        using var client = factory.CreateClient();

        var environment = factory.Services
            .GetRequiredService<IHostEnvironment>();

        var hasher = new PasswordHasher<AppUser>();

        var user = new AppUser
        {
            Email = $"magic-http-{Guid.NewGuid():N}@example.invalid",
            DisplayName = "Magic HTTP Test",
            Role = UserRole.Provider,
            IsActive = true,
            EmailVerifiedAtUtc = DateTime.UtcNow
        };

        user.NormalizedEmail = user.Email.ToUpperInvariant();
        user.PasswordHash = hasher.HashPassword(
            user, "Local-Http-Test-2026!");

        const string endpoint = "/api/auth/magic-link/consume";
        const string adminEndpoint =
            "/api/admin/accounting/membership-plans";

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

            using var response = await client.PostAsJsonAsync(
                endpoint, new { token });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.NoStore == true);

            using var json = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

            Assert.Equal("success",
                json.RootElement.GetProperty("status").GetString());

            Assert.Equal("/panel",
                json.RootElement.GetProperty("destinationPath").GetString());

            var accessToken = json.RootElement
                .GetProperty("auth")
                .GetProperty("accessToken")
                .GetString();

            Assert.False(string.IsNullOrWhiteSpace(accessToken));

            using var replay = await client.PostAsJsonAsync(
                endpoint, new { token });

            Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            using var forbidden = await client.GetAsync(adminEndpoint);

            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

            await using (var db = new AppDbContext(options))
            {
                await db.Users
                    .Where(x => x.Id == user.Id)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(x => x.IsAdmin, true)
                        .SetProperty(x => x.UpdatedAtUtc, DateTime.UtcNow));
            }

            using var elevated = await client.GetAsync(adminEndpoint);

            Assert.Equal(HttpStatusCode.Unauthorized, elevated.StatusCode);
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
    public async Task Admin_magic_link_requires_password()
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connection));
        HttpTestDatabaseGuard.Validate(connection!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        using var factory = new NeedJobHttpTestFactory
        {
            TestConnectionString = connection!
        };

        using var client = factory.CreateClient();

        var environment = factory.Services
            .GetRequiredService<IHostEnvironment>();

        var hasher = new PasswordHasher<AppUser>();
        const string password = "Local-Admin-Test-2026!";

        var user = new AppUser
        {
            Email = $"magic-admin-{Guid.NewGuid():N}@example.invalid",
            DisplayName = "Magic Admin HTTP Test",
            Role = UserRole.Admin,
            IsAdmin = true,
            IsActive = true,
            ReceiveApplicationEmailNotifications = true,
            EmailVerifiedAtUtc = DateTime.UtcNow
        };

        user.NormalizedEmail = user.Email.ToUpperInvariant();
        user.PasswordHash = hasher.HashPassword(user, password);

        const string endpoint = "/api/auth/magic-link/consume";

        try
        {
            string token;

            await using (var db = new AppDbContext(options))
            {
                db.Users.Add(user);
                await db.SaveChangesAsync();

                var service = new MagicLinkService(db, environment);

                var url = await service.CreateAsync(
                    user.Id, user.Email, "payment_reported");

                Assert.NotNull(url);
                token = new Uri(url).Fragment["#token=".Length..];
            }

            using var challenge = await client.PostAsJsonAsync(
                endpoint, new { token });

            Assert.Equal(HttpStatusCode.OK, challenge.StatusCode);

            using var challengeJson = JsonDocument.Parse(
                await challenge.Content.ReadAsStringAsync());

            Assert.Equal("password_required",
                challengeJson.RootElement.GetProperty("status").GetString());

            Assert.False(
                challengeJson.RootElement.TryGetProperty("auth", out _));

            using var wrong = await client.PostAsJsonAsync(
                endpoint, new { token, password = "WrongPassword!" });

            Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

            using var wrongJson = JsonDocument.Parse(
                await wrong.Content.ReadAsStringAsync());

            Assert.Equal("invalid_password",
                wrongJson.RootElement.GetProperty("status").GetString());

            Assert.False(
                wrongJson.RootElement.TryGetProperty("auth", out _));

            using var success = await client.PostAsJsonAsync(
                endpoint, new { token, password });

            Assert.Equal(HttpStatusCode.OK, success.StatusCode);

            using var json = JsonDocument.Parse(
                await success.Content.ReadAsStringAsync());

            Assert.Equal("success",
                json.RootElement.GetProperty("status").GetString());

            Assert.Equal("/admin/muhasebe",
                json.RootElement.GetProperty("destinationPath").GetString());

            var accessToken = json.RootElement
                .GetProperty("auth")
                .GetProperty("accessToken")
                .GetString();

            Assert.False(string.IsNullOrWhiteSpace(accessToken));

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            using var authorized = await client.GetAsync(
                "/api/admin/accounting/membership-plans");

            Assert.Equal(HttpStatusCode.OK, authorized.StatusCode);

            using var replay = await client.PostAsJsonAsync(
                endpoint, new { token, password });

            Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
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
}
