namespace NeyeIhtiyacVar.Api.Infrastructure.Email;

public enum AdminWebPushSendStatus
{
    Sent,
    PermanentFailure,
    RetryableFailure
}

public sealed record AdminWebPushSendResult(
    AdminWebPushSendStatus Status,
    string? ErrorMessage = null);

public interface IAdminWebPushSender
{
    Task<AdminWebPushSendResult> SendAsync(
        string endpoint,
        string p256dh,
        string auth,
        string title,
        string message,
        string actionUrl,
        CancellationToken cancellationToken = default);
}
