using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;

namespace NeyeIhtiyacVar.Api.Endpoints;

public static class MagicLinkEndpoints
{
    public static void MapMagicLinkEndpoints(
        this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/magic-link/consume", async (
            MagicLinkConsumeRequest request,
            HttpContext context,
            MagicLinkService magicLinks,
            JwtTokenService tokenService,
            IPasswordHasher<AppUser> passwordHasher,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers["Cache-Control"] =
                "no-store, max-age=0";

            context.Response.Headers["Pragma"] = "no-cache";
            context.Response.Headers["Referrer-Policy"] =
                "no-referrer";

            Guid? currentUserId = null;
            bool currentSessionHasAdminAccess = false;

            if (context.Request.Headers.ContainsKey("Authorization"))
            {
                var authentication = await context.AuthenticateAsync(
                    JwtBearerDefaults.AuthenticationScheme);

                if (!authentication.Succeeded)
                    return Results.Unauthorized();

                var rawUserId = authentication.Principal?
                    .FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? authentication.Principal?
                    .FindFirst("sub")?.Value;

                if (!Guid.TryParse(rawUserId, out var parsedUserId))
                    return Results.Unauthorized();

                currentUserId = parsedUserId;
                currentSessionHasAdminAccess =
                    authentication.Principal?.IsInRole("Admin") == true &&
                    authentication.Principal?.HasClaim(
                        JwtTokenService.MagicSessionClaim,
                        "true") != true;
            }

            var result = await magicLinks.ConsumeAsync(
                request.Token ?? string.Empty,
                request.Password,
                passwordHasher,
                currentUserId,
                currentSessionHasAdminAccess,
                cancellationToken);

            if (result is null)
            {
                return Results.BadRequest(new
                {
                    status = "invalid_link",
                    message = "Bağlantı geçersiz veya süresi dolmuş. Normal giriş yapabilirsiniz."
                });
            }

            if (result.Status == "account_mismatch")
            {
                return Results.Conflict(new
                {
                    status = result.Status,
                    message = "Farklı bir hesapla oturum açılmış."
                });
            }

            if (result.Status == "password_required")
            {
                return Results.Ok(new
                {
                    status = result.Status
                });
            }

            if (result.Status == "invalid_password")
            {
                return Results.BadRequest(new
                {
                    status = result.Status,
                    message = "Şifre doğrulanamadı."
                });
            }

            if (result.Status != "success" ||
                result.User is null ||
                result.DestinationPath is null)
            {
                return Results.BadRequest(new
                {
                    status = "invalid_link"
                });
            }

            if (currentUserId == result.User.Id)
            {
                return Results.Ok(new
                {
                    status = "success",
                    destinationPath = result.DestinationPath,
                    reuseSession = true
                });
            }

            var token = tokenService.CreateToken(
                result.User,
                magicPasswordless: result.Passwordless);

            return Results.Ok(new
            {
                status = "success",
                destinationPath = result.DestinationPath,
                auth = AuthEndpoints.ToAuthResponse(
                    result.User, token)
            });
        })
        .AllowAnonymous()
        .RequireRateLimiting("magic-login");
    }
}

public sealed record MagicLinkConsumeRequest(
    string? Token,
    string? Password);
