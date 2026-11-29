namespace NeyeIhtiyacVar.Api.Domain;

public sealed class AdminApplicationPushOutbox
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? ProviderApplicationId { get; set; }

    public Guid? MembershipOrderId { get; set; }

    public string EventType { get; set; } = "provider_application";

    public Guid RecipientUserId { get; set; }

    public Guid PushSubscriptionId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string ActionUrl { get; set; } =
        "/admin/basvurular";

    public string Status { get; set; } = "Pending";

    public int AttemptCount { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime NextAttemptAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? ProcessingStartedAtUtc { get; set; }

    public DateTime? SentAtUtc { get; set; }

    public string? LastError { get; set; }
}
