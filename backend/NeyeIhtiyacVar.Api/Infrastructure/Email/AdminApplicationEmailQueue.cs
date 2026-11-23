using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Email;

public static class AdminApplicationEmailQueue
{
    public static async Task EnqueueAsync(
        AppDbContext dbContext,
        ProviderApplication application,
        IHostEnvironment environment,
        CancellationToken cancellationToken = default)
    {
        var recipients = await dbContext.Users
            .AsNoTracking()
            .Where(x =>
                x.IsActive &&
                x.DeletedAtUtc == null &&
                (x.IsAdmin || x.Role == UserRole.Admin) &&
                x.ReceiveApplicationEmailNotifications &&
                x.Email != "")
            .Select(x => new
            {
                x.Id,
                x.Email,
                x.DisplayName
            })
            .ToListAsync(cancellationToken);

        if (recipients.Count == 0)
            return;

        var existingRecipientIds = await dbContext.AdminApplicationEmailOutbox
            .AsNoTracking()
            .Where(x => x.ProviderApplicationId == application.Id)
            .Select(x => x.RecipientUserId)
            .ToListAsync(cancellationToken);

        var existing = existingRecipientIds.ToHashSet();
        var now = DateTime.UtcNow;
        var adminUrl = environment.IsDevelopment()
            ? "http://localhost:3000/admin/basvurular"
            : "https://neyeihtiyacvar.com/admin/basvurular";

        foreach (var recipient in recipients)
        {
            if (existing.Contains(recipient.Id))
                continue;

            dbContext.AdminApplicationEmailOutbox.Add(
                new AdminApplicationEmailOutbox
                {
                    ProviderApplicationId = application.Id,
                    RecipientUserId = recipient.Id,
                    ToEmail = recipient.Email.Trim(),
                    RecipientName = recipient.DisplayName,
                    Subject = "Yeni bir işletme başvurusu var",
                    Heading = "Yeni bir işletme başvurusu var",
                    Message =
                        $"{application.BusinessName} işletmesi yeni bir başvuru oluşturdu. " +
                        "Başvuruyu incelemek için yönetim panelini ziyaret edin. " +
                        $"{adminUrl}",
                    Status = "Pending",
                    CreatedAtUtc = now,
                    NextAttemptAtUtc = now
                });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
