namespace NeyeIhtiyacVar.Api.Domain;

public sealed class MagicLoginToken
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public string TokenHash { get; set; } = string.Empty;

    public string RecipientEmail { get; set; } = string.Empty;

    public string Purpose { get; set; } = string.Empty;

    public string DestinationPath { get; set; } = string.Empty;

    public Guid? SourceOutboxId { get; set; }

    public string? SourceOutboxType { get; set; }

    public bool RequiresPassword { get; set; }

    public int AttemptCount { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? UsedAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }
}
