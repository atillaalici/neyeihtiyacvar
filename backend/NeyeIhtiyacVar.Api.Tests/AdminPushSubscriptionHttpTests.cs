using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class AdminPushSubscriptionHttpTests
{
    private const string Route = "/api/admin/push-subscriptions/";

    [Fact]
    public async Task Admin_can_manage_own_subscription_and_normal_user_cannot()
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connection));
        HttpTestDatabaseGuard.Validate(connection!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        var admin = NewUser("push-admin", true);
        var normalUser = NewUser("push-user", false);

        var endpoint =
            $"https://push.example.invalid/{Guid.NewGuid():N}";

        try
        {
            await using (var db = new AppDbContext(options))
            {
                db.Users.AddRange(admin, normalUser);
                await db.SaveChangesAsync();
            }

            using var factory = new NeedJobHttpTestFactory
            {
                TestConnectionString = connection!
            };

            using var client = factory.CreateClient();

            using (var anonymous = await client.GetAsync(Route))
            {
                Assert.Equal(
                    HttpStatusCode.Unauthorized,
                    anonymous.StatusCode);
            }

            SetToken(client, normalUser);

            using (var forbidden = await client.GetAsync(Route))
            {
                Assert.Equal(
                    HttpStatusCode.Forbidden,
                    forbidden.StatusCode);
            }

            SetToken(client, admin);

            using (var invalid = await client.PostAsJsonAsync(
                Route,
                new
                {
                    Endpoint = "http://invalid.example",
                    P256dh = "test-key",
                    Auth = "test-auth"
                }))
            {
                Assert.Equal(
                    HttpStatusCode.BadRequest,
                    invalid.StatusCode);
            }

            using (var created = await client.PostAsJsonAsync(
                Route,
                new
                {
                    Endpoint = endpoint,
                    P256dh = "test-key",
                    Auth = "test-auth"
                }))
            {
                Assert.Equal(HttpStatusCode.OK, created.StatusCode);
            }

            Guid subscriptionId;

            await using (var db = new AppDbContext(options))
            {
                var subscription = await db.AdminPushSubscriptions
                    .SingleAsync(x => x.Endpoint == endpoint);

                Assert.Equal(admin.Id, subscription.UserId);
                subscriptionId = subscription.Id;
            }

            using (var updated = await client.PostAsJsonAsync(
                Route,
                new
                {
                    Endpoint = endpoint,
                    P256dh = "updated-key",
                    Auth = "updated-auth"
                }))
            {
                Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
            }

            await using (var db = new AppDbContext(options))
            {
                var subscriptions = await db.AdminPushSubscriptions
                    .Where(x => x.Endpoint == endpoint)
                    .ToListAsync();

                Assert.Single(subscriptions);
                Assert.Equal("updated-key", subscriptions[0].P256dh);
            }

            using (var listed = await client.GetAsync(Route))
            {
                Assert.Equal(HttpStatusCode.OK, listed.StatusCode);

                var body = await listed.Content.ReadAsStringAsync();
                Assert.Contains(subscriptionId.ToString(), body);
            }

            SetToken(client, normalUser);

            using (var forbiddenDelete = await client.DeleteAsync(
                $"{Route}{subscriptionId}"))
            {
                Assert.Equal(
                    HttpStatusCode.Forbidden,
                    forbiddenDelete.StatusCode);
            }

            SetToken(client, admin);

            using (var deleted = await client.DeleteAsync(
                $"{Route}{subscriptionId}"))
            {
                Assert.Equal(
                    HttpStatusCode.NoContent,
                    deleted.StatusCode);
            }

            await using (var db = new AppDbContext(options))
            {
                Assert.False(await db.AdminPushSubscriptions
                    .AnyAsync(x => x.Id == subscriptionId));
            }
        }
        finally
        {
            await using var cleanup = new AppDbContext(options);

            cleanup.AdminPushSubscriptions.RemoveRange(
                cleanup.AdminPushSubscriptions.Where(x =>
                    x.UserId == admin.Id ||
                    x.UserId == normalUser.Id));

            cleanup.Users.RemoveRange(
                cleanup.Users.Where(x =>
                    x.Id == admin.Id ||
                    x.Id == normalUser.Id));

            await cleanup.SaveChangesAsync();
        }
    }


    [Fact]
    public async Task Different_admin_cannot_access_or_take_over_subscription()
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connection));
        HttpTestDatabaseGuard.Validate(connection!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        var owner = NewUser("push-owner", true);
        var otherAdmin = NewUser("push-other-admin", true);
        var endpoint = $"https://push.example.invalid/{Guid.NewGuid():N}";

        try
        {
            await using (var db = new AppDbContext(options))
            {
                db.Users.AddRange(owner, otherAdmin);
                await db.SaveChangesAsync();
            }

            using var factory = new NeedJobHttpTestFactory
            {
                TestConnectionString = connection!
            };

            using var client = factory.CreateClient();

            SetToken(client, owner);

            using var created = await client.PostAsJsonAsync(
                Route,
                new
                {
                    Endpoint = endpoint,
                    P256dh = "owner-key",
                    Auth = "owner-auth"
                });

            Assert.Equal(HttpStatusCode.OK, created.StatusCode);

            Guid subscriptionId;

            await using (var db = new AppDbContext(options))
            {
                subscriptionId = await db.AdminPushSubscriptions
                    .Where(x => x.Endpoint == endpoint)
                    .Select(x => x.Id)
                    .SingleAsync();
            }

            SetToken(client, otherAdmin);

            using var listed = await client.GetAsync(Route);
            Assert.Equal(HttpStatusCode.OK, listed.StatusCode);

            var listBody = await listed.Content.ReadAsStringAsync();
            Assert.DoesNotContain(subscriptionId.ToString(), listBody);

            using var takeover = await client.PostAsJsonAsync(
                Route,
                new
                {
                    Endpoint = endpoint,
                    P256dh = "other-key",
                    Auth = "other-auth"
                });

            Assert.Equal(HttpStatusCode.Conflict, takeover.StatusCode);

            using var deletion = await client.DeleteAsync(
                $"{Route}{subscriptionId}");

            Assert.Equal(HttpStatusCode.NotFound, deletion.StatusCode);

            await using var verify = new AppDbContext(options);

            var saved = await verify.AdminPushSubscriptions
                .AsNoTracking()
                .SingleAsync(x => x.Id == subscriptionId);

            Assert.Equal(owner.Id, saved.UserId);
            Assert.Equal("owner-key", saved.P256dh);
            Assert.Equal("owner-auth", saved.Auth);
        }
        finally
        {
            await using var cleanup = new AppDbContext(options);

            cleanup.AdminPushSubscriptions.RemoveRange(
                cleanup.AdminPushSubscriptions.Where(x =>
                    x.UserId == owner.Id ||
                    x.UserId == otherAdmin.Id));

            cleanup.Users.RemoveRange(
                cleanup.Users.Where(x =>
                    x.Id == owner.Id ||
                    x.Id == otherAdmin.Id));

            await cleanup.SaveChangesAsync();
        }
    }

    private static AppUser NewUser(string prefix, bool isAdmin)
    {
        var email =
            $"{prefix}-{Guid.NewGuid():N}@example.invalid";

        return new AppUser
        {
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            PasswordHash = "http-test-only",
            DisplayName = prefix,
            Role = UserRole.User,
            IsAdmin = isAdmin,
            IsActive = true
        };
    }

    private static void SetToken(HttpClient client, AppUser user)
    {
        var jwtOptions = Options.Create(new JwtOptions
        {
            Key = "NeedJobHttpTests_Only_Local_Test_Key_2026",
            Issuer = "NeyeIhtiyacVar.Api",
            Audience = "NeyeIhtiyacVar.Frontend"
        });

        var token = new JwtTokenService(jwtOptions)
            .CreateToken(user)
            .AccessToken;

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }
}
