using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;

namespace NeyeIhtiyacVar.Api.Endpoints;

public static class AdminPushSubscriptionEndpoints
{
    public static IEndpointRouteBuilder MapAdminPushSubscriptionEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api/admin/push-subscriptions")
            .RequireAuthorization("AdminOnly");

        app.MapGet("/api/admin/push-public-key",
            (IConfiguration configuration) =>
            {
                var publicKey = configuration["WebPush:VapidPublicKey"];

                if (string.IsNullOrWhiteSpace(publicKey) ||
                    publicKey == "CHANGE_ME")
                {
                    return Results.Problem(
                        "Web Push açık anahtarı yapılandırılmamış.",
                        statusCode: 503);
                }

                return Results.Ok(new { publicKey });
            })
            .RequireAuthorization("AdminOnly");

        group.MapGet("/", async (
            ClaimsPrincipal principal,
            AppDbContext dbContext) =>
        {
            if (!TryGetUserId(principal, out var userId))
                return Results.Unauthorized();

            var subscriptions = await dbContext.AdminPushSubscriptions
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.UpdatedAtUtc)
                .Select(x => new
                {
                    x.Id,
                    x.Endpoint,
                    x.CreatedAtUtc,
                    x.UpdatedAtUtc
                })
                .ToListAsync();

            return Results.Ok(subscriptions);
        });

        group.MapPost("/", async (
            SaveAdminPushSubscriptionRequest request,
            ClaimsPrincipal principal,
            AppDbContext dbContext) =>
        {
            if (!TryGetUserId(principal, out var userId))
                return Results.Unauthorized();

            var endpoint = request.Endpoint?.Trim();
            var p256dh = request.P256dh?.Trim();
            var auth = request.Auth?.Trim();

            if (string.IsNullOrWhiteSpace(endpoint) ||
                endpoint.Length > 2048 ||
                !Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                string.IsNullOrWhiteSpace(p256dh) ||
                p256dh.Length > 512 ||
                string.IsNullOrWhiteSpace(auth) ||
                auth.Length > 512)
            {
                return Results.BadRequest(new
                {
                    message = "Geçersiz Web Push abonelik bilgileri."
                });
            }

            var existing = await dbContext.AdminPushSubscriptions
                .FirstOrDefaultAsync(x => x.Endpoint == endpoint);

            if (existing is not null)
            {
                if (existing.UserId != userId)
                {
                    return Results.Conflict(new
                    {
                        message = "Bu cihaz aboneliği başka bir hesaba kayıtlı."
                    });
                }

                existing.P256dh = p256dh;
                existing.Auth = auth;
                existing.UpdatedAtUtc = DateTime.UtcNow;

                await dbContext.SaveChangesAsync();

                return Results.Ok(new
                {
                    existing.Id,
                    message = "Cihaz aboneliği güncellendi."
                });
            }

            var subscription = new AdminPushSubscription
            {
                UserId = userId,
                Endpoint = endpoint,
                P256dh = p256dh,
                Auth = auth
            };

            dbContext.AdminPushSubscriptions.Add(subscription);
            await dbContext.SaveChangesAsync();

            return Results.Ok(new
            {
                subscription.Id,
                message = "Cihaz aboneliği kaydedildi."
            });
        });

        group.MapDelete("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            AppDbContext dbContext) =>
        {
            if (!TryGetUserId(principal, out var userId))
                return Results.Unauthorized();

            var subscription = await dbContext.AdminPushSubscriptions
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    x.UserId == userId);

            if (subscription is null)
                return Results.NotFound();

            dbContext.AdminPushSubscriptions.Remove(subscription);
            await dbContext.SaveChangesAsync();

            return Results.NoContent();
        });

        return app;
    }

    private static bool TryGetUserId(
        ClaimsPrincipal principal,
        out Guid userId)
    {
        var raw =
            principal.FindFirstValue(ClaimTypes.NameIdentifier) ??
            principal.FindFirstValue("sub");

        return Guid.TryParse(raw, out userId);
    }
}

public sealed record SaveAdminPushSubscriptionRequest(
    string? Endpoint,
    string? P256dh,
    string? Auth);
