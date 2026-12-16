using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Email;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class AdminApplicationPushQueueTests
{
    [Fact]
    public async Task Queue_respects_admin_preferences_devices_and_deduplication()
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION")
            ?? throw new InvalidOperationException(
                "İzole test veritabanı bağlantısı eksik.");

        HttpTestDatabaseGuard.Validate(connection);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        // Test başlamadan önce mevcut uygun yönetici cihazlarını kaydet.
        // Test veritabanındaki gerçek yönetici abonelikleri korunur.
        List<Guid> existingEligibleSubscriptionIds;

        await using (var baselineDb = new AppDbContext(options))
        {
            existingEligibleSubscriptionIds = await (
                from subscription in baselineDb.AdminPushSubscriptions.AsNoTracking()
                join user in baselineDb.Users.AsNoTracking()
                    on subscription.UserId equals user.Id
                where user.IsActive &&
                      user.DeletedAtUtc == null &&
                      (user.IsAdmin || user.Role == UserRole.Admin) &&
                      user.ReceiveApplicationPushNotifications
                select subscription.Id
            ).ToListAsync();
        }

        var enabledAdmin = NewUser("enabled", true, true);
        var disabledAdmin = NewUser("disabled", true, false);
        var normalUser = NewUser("normal", false, true);

        var users = new[] { enabledAdmin, disabledAdmin, normalUser };
        var userIds = users.Select(x => x.Id).ToArray();

        var subscriptions = new[]
        {
            NewSubscription(enabledAdmin),
            NewSubscription(enabledAdmin),
            NewSubscription(disabledAdmin),
            NewSubscription(normalUser)
        };

        var application = new ProviderApplication
        {
            Id = Guid.NewGuid(),
            BusinessName = "Push Kuyruğu Test İşletmesi"
        };

        try
        {
            await using (var db = new AppDbContext(options))
            {
                db.Users.AddRange(users);
                db.AdminPushSubscriptions.AddRange(subscriptions);
                await db.SaveChangesAsync();
            }

            await using (var db = new AppDbContext(options))
            {
                await AdminApplicationPushQueue.EnqueueAsync(
                    db, application);

                await AdminApplicationPushQueue.EnqueueAsync(
                    db, application);
            }

            await using (var verify = new AppDbContext(options))
            {
                var records = await verify.AdminApplicationPushOutbox
                    .AsNoTracking()
                    .Where(x => x.ProviderApplicationId == application.Id)
                    .ToListAsync();

                // Önceden mevcut uygun yönetici cihazları da bildirim alabilir.
                // Testin kendi yöneticisinin yalnızca iki cihazı ayrıca doğrulanır.
                Assert.Equal(existingEligibleSubscriptionIds.Count + 2, records.Count);

                Assert.All(records, record =>
                {
                    Assert.Equal("Pending", record.Status);
                    Assert.Equal("/admin/basvurular", record.ActionUrl);
                    Assert.Contains(application.BusinessName, record.Message);
                });

                var ownRecords = records
                    .Where(x => x.RecipientUserId == enabledAdmin.Id)
                    .ToList();

                Assert.Equal(2, ownRecords.Count);

                var expectedIds = subscriptions
                    .Where(x => x.UserId == enabledAdmin.Id)
                    .Select(x => x.Id)
                    .OrderBy(x => x)
                    .ToArray();

                var actualIds = ownRecords
                    .Select(x => x.PushSubscriptionId)
                    .OrderBy(x => x)
                    .ToArray();

                Assert.Equal(expectedIds, actualIds);

                var allExpectedIds = existingEligibleSubscriptionIds
                    .Concat(expectedIds)
                    .OrderBy(x => x)
                    .ToArray();

                var allActualIds = records
                    .Select(x => x.PushSubscriptionId)
                    .OrderBy(x => x)
                    .ToArray();

                Assert.Equal(allExpectedIds, allActualIds);
            }
        }
        finally
        {
            await using var cleanup = new AppDbContext(options);

            await cleanup.AdminApplicationPushOutbox
                .Where(x => x.ProviderApplicationId == application.Id)
                .ExecuteDeleteAsync();

            await cleanup.AdminPushSubscriptions
                .Where(x => userIds.Contains(x.UserId))
                .ExecuteDeleteAsync();

            await cleanup.Users
                .Where(x => userIds.Contains(x.Id))
                .ExecuteDeleteAsync();
        }
    }

    private static AppUser NewUser(
        string prefix, bool isAdmin, bool receivePush)
    {
        var id = Guid.NewGuid();
        var email = $"{prefix}-{id:N}@example.invalid";

        return new AppUser
        {
            Id = id,
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = "Push Test Kullanıcısı",
            PasswordHash = "test-only",
            IsAdmin = isAdmin,
            Role = isAdmin ? UserRole.Admin : UserRole.User,
            IsActive = true,
            ReceiveApplicationPushNotifications = receivePush
        };
    }

    private static AdminPushSubscription NewSubscription(AppUser user)
        => new()
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Endpoint = $"https://push.example.invalid/{Guid.NewGuid():N}",
            P256dh = "test-key",
            Auth = "test-auth"
        };
}
