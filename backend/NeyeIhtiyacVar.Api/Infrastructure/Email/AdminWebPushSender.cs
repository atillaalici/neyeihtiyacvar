using System.Net;
using System.Text.Json;
using WebPush;

namespace NeyeIhtiyacVar.Api.Infrastructure.Email;

public sealed class AdminWebPushSender(
    HttpClient httpClient,
    IConfiguration configuration) : IAdminWebPushSender
{
    public async Task<AdminWebPushSendResult> SendAsync(
        string endpoint,
        string p256dh,
        string auth,
        string title,
        string message,
        string actionUrl,
        CancellationToken cancellationToken = default)
    {
        var subject = configuration["WebPush:VapidSubject"];
        var publicKey = configuration["WebPush:VapidPublicKey"];
        var privateKey = configuration["WebPush:VapidPrivateKey"];

        if (string.IsNullOrWhiteSpace(subject) ||
            string.IsNullOrWhiteSpace(publicKey) ||
            string.IsNullOrWhiteSpace(privateKey))
        {
            return new AdminWebPushSendResult(
                AdminWebPushSendStatus.RetryableFailure,
                "Web Push VAPID yapılandırması eksik.");
        }

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            return new AdminWebPushSendResult(
                AdminWebPushSendStatus.PermanentFailure,
                "Geçersiz Push abonelik adresi.");
        }

        try
        {
            var subscription = new PushSubscription(endpoint, p256dh, auth);

            var vapid = new VapidDetails(
                subject,
                publicKey,
                privateKey);

            var payload = JsonSerializer.Serialize(new
            {
                title,
                body = message,
                url = actionUrl
            });

            using var client = new WebPushClient(httpClient);

            await client.SendNotificationAsync(
                subscription,
                payload,
                vapid,
                cancellationToken);

            return new AdminWebPushSendResult(
                AdminWebPushSendStatus.Sent);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (WebPushException ex)
        {
            var permanent =
                ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone;

            return new AdminWebPushSendResult(
                permanent
                    ? AdminWebPushSendStatus.PermanentFailure
                    : AdminWebPushSendStatus.RetryableFailure,
                $"Push sağlayıcısı HTTP {(int)ex.StatusCode} döndürdü.");
        }
        catch (Exception)
        {
            return new AdminWebPushSendResult(
                AdminWebPushSendStatus.RetryableFailure,
                "Web Push gönderimi sırasında hata oluştu.");
        }
    }
}
