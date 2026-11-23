using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Email;

public static class AdminApplicationPushQueue
{
    public static async Task EnqueueAsync(
        AppDbContext dbContext,
        ProviderApplication application,
        CancellationToken cancellationToken = default)
    {
        var recipients = await (
            from subscription in dbContext.AdminPushSubscriptions.AsNoTracking()
            join user in dbContext.Users.AsNoTracking()
                on subscription.UserId equals user.Id
            where user.IsActive &&
                  user.DeletedAtUtc == null &&
                  (user.IsAdmin || user.Role == UserRole.Admin) &&
                  user.ReceiveApplicationPushNotifications
            select new
            {
                subscription.Id,
                subscription.UserId
            }
        ).ToListAsync(cancellationToken);

        if (recipients.Count == 0)
            return;

        var subscriptionIds = recipients
            .Select(x => x.Id)
            .ToList();

        var existingIds = await dbContext.AdminApplicationPushOutbox
            .AsNoTracking()
            .Where(x =>
                x.ProviderApplicationId == application.Id &&
                subscriptionIds.Contains(x.PushSubscriptionId))
            .Select(x => x.PushSubscriptionId)
            .ToListAsync(cancellationToken);

        var existing = existingIds.ToHashSet();
        var now = DateTime.UtcNow;

        foreach (var recipient in recipients)
        {
            if (existing.Contains(recipient.Id))
                continue;

            dbContext.AdminApplicationPushOutbox.Add(
                new AdminApplicationPushOutbox
                {
                    ProviderApplicationId = application.Id,
                    RecipientUserId = recipient.UserId,
                    PushSubscriptionId = recipient.Id,
                    Title = "Yeni işletme başvurusu",
                    Message =
                        $"{application.BusinessName} işletmesi yeni bir başvuru oluşturdu.",
                    ActionUrl = "/admin/basvurular",
                    Status = "Pending",
                    CreatedAtUtc = now,
                    NextAttemptAtUtc = now
                });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
