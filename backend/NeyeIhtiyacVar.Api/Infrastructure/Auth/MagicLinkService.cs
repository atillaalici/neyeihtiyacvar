using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure.Auth;

public sealed class MagicLinkService(
    AppDbContext db,
    IHostEnvironment environment)
{
    public static string HashToken(string token)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    public async Task<string?> CreateAsync(
        Guid userId,
        string recipientEmail,
        string purpose,
        CancellationToken cancellationToken = default,
        Guid? sourceOutboxId = null,
        string? sourceOutboxType = null,
        DateTime? sourceProcessingStartedAtUtc = null,
        int? sourceAttemptCount = null)
    {
        var destination = purpose switch
        {
            "provider_welcome" => "/panel",
            "job_opportunity" => "/panel",
            "provider_application" => "/admin/basvurular",
            "payment_reported" => "/admin/muhasebe",
            _ => null
        };

        if (destination is null)
            return null;

        if (sourceOutboxId.HasValue !=
            !string.IsNullOrWhiteSpace(sourceOutboxType))
            return null;

        if (sourceOutboxId.HasValue &&
            (sourceOutboxId.Value == Guid.Empty ||
             sourceOutboxType is not ("general" or "admin_application")))
            return null;

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var user = await db.Users
            .FromSqlInterpolated(
                $"""SELECT * FROM "Users" WHERE "Id" = {userId} FOR UPDATE""")
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);

        if (user is null ||
            !user.IsActive ||
            user.DeletedAtUtc.HasValue ||
            !user.EmailVerifiedAtUtc.HasValue ||
            !string.Equals(
                user.Email.Trim(),
                recipientEmail.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var isAdmin =
            user.IsAdmin || user.Role == UserRole.Admin;

        var adminPurpose =
            purpose is "provider_application"
                or "payment_reported";

        if (adminPurpose &&
            (!isAdmin ||
             !user.ReceiveApplicationEmailNotifications))
        {
            return null;
        }

        if (!adminPurpose &&
            user.Role != UserRole.Provider)
        {
            return null;
        }

        if (sourceOutboxId.HasValue)
        {
            if (!sourceProcessingStartedAtUtc.HasValue ||
                !sourceAttemptCount.HasValue)
                return null;

            var ownsSource = false;

            if (sourceOutboxType == "general")
            {
                var source = await db.EmailOutbox
                    .FromSqlInterpolated(
                        $"""SELECT * FROM "EmailOutbox" WHERE "Id" = {sourceOutboxId.Value} FOR UPDATE""")
                    .AsNoTracking()
                    .SingleOrDefaultAsync(cancellationToken);

                ownsSource = source is not null &&
                    source.Status == "Processing" &&
                    source.RecipientUserId == userId &&
                    source.EventType == purpose &&
                    source.ProcessingStartedAtUtc == sourceProcessingStartedAtUtc &&
                    source.AttemptCount == sourceAttemptCount;
            }
            else if (sourceOutboxType == "admin_application")
            {
                var source = await db.AdminApplicationEmailOutbox
                    .FromSqlInterpolated(
                        $"""SELECT * FROM "AdminApplicationEmailOutbox" WHERE "Id" = {sourceOutboxId.Value} FOR UPDATE""")
                    .AsNoTracking()
                    .SingleOrDefaultAsync(cancellationToken);

                ownsSource = source is not null &&
                    source.Status == "Processing" &&
                    source.RecipientUserId == userId &&
                    purpose == "provider_application" &&
                    source.ProcessingStartedAtUtc == sourceProcessingStartedAtUtc &&
                    source.AttemptCount == sourceAttemptCount;
            }

            if (!ownsSource)
                throw new InvalidOperationException(
                    "Magic Link outbox ownership lost.");
        }

        var now = DateTime.UtcNow;

        if (sourceOutboxId.HasValue)
        {
            await db.MagicLoginTokens
                .Where(x =>
                    x.UserId == userId &&
                    x.SourceOutboxId == sourceOutboxId &&
                    x.SourceOutboxType == sourceOutboxType &&
                    x.UsedAtUtc == null &&
                    x.RevokedAtUtc == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        x => x.RevokedAtUtc,
                        (DateTime?)now),
                    cancellationToken);
        }

        var token = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        var record = new MagicLoginToken
        {
            UserId = user.Id,
            TokenHash = HashToken(token),
            RecipientEmail = user.Email,
            Purpose = purpose,
            DestinationPath = destination,
            SourceOutboxId = sourceOutboxId,
            SourceOutboxType = sourceOutboxType,
            RequiresPassword = isAdmin,
            AttemptCount = 0,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(
                isAdmin ? 10 : 30)
        };

        db.MagicLoginTokens.Add(record);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var baseUrl = environment.IsDevelopment()
            ? "http://localhost:3000"
            : "https://neyeihtiyacvar.com";

        return $"{baseUrl}/guvenli-giris#token={token}";
    }

    public async Task RevokeAsync(
        string actionUrl,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(
                actionUrl, UriKind.Absolute, out var uri))
            return;

        const string prefix = "#token=";

        if (!uri.Fragment.StartsWith(
                prefix, StringComparison.Ordinal))
            return;

        var token = uri.Fragment[prefix.Length..];

        if (token.Length != 64 ||
            !token.All(Uri.IsHexDigit))
            return;

        var hash = HashToken(token.ToUpperInvariant());
        var now = DateTime.UtcNow;

        await db.MagicLoginTokens
            .Where(x =>
                x.TokenHash == hash &&
                x.UsedAtUtc == null &&
                x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.RevokedAtUtc,
                    (DateTime?)now),
                cancellationToken);
    }

    public async Task<MagicLinkResult?> ConsumeAsync(
        string token,
        string? password,
        IPasswordHasher<AppUser> passwordHasher,
        Guid? currentUserId = null,
        bool currentSessionHasAdminAccess = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            token.Length != 64 ||
            !token.All(Uri.IsHexDigit))
        {
            return null;
        }

        var hash = HashToken(token.ToUpperInvariant());

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var candidate = await db.MagicLoginTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.TokenHash == hash,
                cancellationToken);

        if (candidate is null)
            return null;

        var user = await db.Users
            .FromSqlInterpolated(
                $"""SELECT * FROM "Users" WHERE "Id" = {candidate.UserId} FOR UPDATE""")
            .SingleOrDefaultAsync(cancellationToken);

        var record = await db.MagicLoginTokens
            .FromSqlInterpolated(
                $"""SELECT * FROM "MagicLoginTokens" WHERE "TokenHash" = {hash} FOR UPDATE""")
            .SingleOrDefaultAsync(cancellationToken);

        var now = DateTime.UtcNow;

        if (record is null ||
            user is null ||
            record.UsedAtUtc.HasValue ||
            record.RevokedAtUtc.HasValue ||
            record.ExpiresAtUtc <= now ||
            record.AttemptCount >= 5)
        {
            return null;
        }

        if (currentUserId.HasValue &&
            currentUserId.Value != user.Id)
        {
            return new MagicLinkResult(
                "account_mismatch", null, null);
        }

        if (!user.IsActive ||
            user.DeletedAtUtc.HasValue ||
            !user.EmailVerifiedAtUtc.HasValue ||
            user.UpdatedAtUtc > record.CreatedAtUtc ||
            !string.Equals(
                user.Email,
                record.RecipientEmail,
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var expectedDestination = record.Purpose switch
        {
            "provider_welcome" => "/panel",
            "job_opportunity" => "/panel",
            "provider_application" => "/admin/basvurular",
            "payment_reported" => "/admin/muhasebe",
            _ => null
        };

        if (expectedDestination is null ||
            record.DestinationPath != expectedDestination)
        {
            return null;
        }

        var isAdmin =
            user.IsAdmin || user.Role == UserRole.Admin;

        var adminPurpose =
            record.Purpose is "provider_application"
                or "payment_reported";

        if (adminPurpose &&
            (!isAdmin ||
             !user.ReceiveApplicationEmailNotifications))
        {
            return null;
        }

        if (!adminPurpose &&
            user.Role != UserRole.Provider)
        {
            return null;
        }

        var requiresPassword =
            record.RequiresPassword || isAdmin;

        if (requiresPassword &&
            !(currentUserId == user.Id &&
              currentSessionHasAdminAccess))
        {
            if (string.IsNullOrEmpty(password))
            {
                return new MagicLinkResult(
                    "password_required", null, null);
            }

            if (password.Length > 1024 ||
                passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    password) == PasswordVerificationResult.Failed)
            {
                record.AttemptCount++;

                if (record.AttemptCount >= 5)
                    record.RevokedAtUtc = now;

                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new MagicLinkResult(
                    "invalid_password", null, null);
            }
        }

        var consumedAt = DateTime.UtcNow;

        if (record.ExpiresAtUtc <= consumedAt)
            return null;

        record.UsedAtUtc = consumedAt;

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new MagicLinkResult(
            "success",
            user,
            expectedDestination,
            !requiresPassword);
    }
}

public sealed record MagicLinkResult(
    string Status,
    AppUser? User,
    string? DestinationPath,
    bool Passwordless = false);
