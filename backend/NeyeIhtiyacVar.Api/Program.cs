using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Endpoints;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;
using NeyeIhtiyacVar.Api.Infrastructure.Email;
using NeyeIhtiyacVar.Api.Infrastructure.Sms;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient();
builder.Services.AddHttpClient<IEmailSender, ResendEmailSender>();
builder.Services.AddHttpClient<IAdminWebPushSender, AdminWebPushSender>();
builder.Services.AddHostedService<EmailOutboxWorker>();
builder.Services.AddHostedService<NeyeIhtiyacVar.Api.Infrastructure.Membership.MembershipOrderExpiryWorker>();
builder.Services.AddHostedService<NeyeIhtiyacVar.Api.Infrastructure.Membership.MembershipPeriodWorker>();
builder.Services.AddHostedService<NeyeIhtiyacVar.Api.Infrastructure.Membership.MembershipReminderWorker>();
builder.Services.AddHostedService<AdminApplicationEmailOutboxWorker>();
builder.Services.AddHostedService<AdminApplicationPushOutboxWorker>();
builder.Services.AddHttpClient<ISmsSender, VerimorSmsSender>();

builder.Services.AddOpenApi();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.AddPolicy("magic-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});



var configuredOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?? Array.Empty<string>();

var allowedOrigins = configuredOrigins
    .Where(x => !string.IsNullOrWhiteSpace(x))
    .Select(x => x.Trim().TrimEnd('/'))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (builder.Environment.IsDevelopment() && allowedOrigins.Length == 0)
{
    allowedOrigins =
    [
        "http://localhost:3000",
        "http://localhost:3001",
        "http://192.168.1.101:3000"
    ];
}

if (!builder.Environment.IsDevelopment() && allowedOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "Production ortaminda Cors__AllowedOrigins__0 gibi environment variable ile izin verilen frontend adresi tanimlanmalidir.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection tanimli degil. Production icin ConnectionStrings__DefaultConnection environment variable kullanin.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(connectionString);
});

builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));

var jwtOptions =
    builder.Configuration.GetSection(JwtOptions.SectionName)
        .Get<JwtOptions>()
    ?? new JwtOptions();

if (string.IsNullOrWhiteSpace(jwtOptions.Key) ||
    jwtOptions.Key.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key en az 32 karakter olmalidir. Development icin dotnet user-secrets, production icin Jwt__Key environment variable kullanin.");
}

if (string.IsNullOrWhiteSpace(jwtOptions.Issuer) ||
    string.IsNullOrWhiteSpace(jwtOptions.Audience))
{
    throw new InvalidOperationException(
        "Jwt Issuer ve Audience bos olamaz.");
}

builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<MagicLinkService>();
builder.Services.AddHttpClient<SmartSearchService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var rawUserId =
                    context.Principal?.FindFirst(
                        System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ??
                    context.Principal?.FindFirst("sub")?.Value;

                if (!Guid.TryParse(rawUserId, out var userId))
                {
                    context.Fail("Gecersiz kullanici kimligi.");
                    return;
                }

                var db = context.HttpContext.RequestServices
                    .GetRequiredService<AppDbContext>();

                var isMagicPasswordless =
                    context.Principal?.HasClaim(
                        NeyeIhtiyacVar.Api.Infrastructure.Auth.JwtTokenService.MagicSessionClaim,
                        "true") == true;

                var isValidUser = await db.Users
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.Id == userId &&
                        x.IsActive &&
                        x.DeletedAtUtc == null &&
                        (!isMagicPasswordless ||
                         (!x.IsAdmin && x.Role != UserRole.Admin)));

                if (!isValidUser)
                {
                    context.Fail("Kullanici hesabi aktif degil.");
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole(UserRole.Admin.ToString());
    });
});

builder.Services.AddScoped<Microsoft.AspNetCore.Authentication.IClaimsTransformation, NeyeIhtiyacVar.Api.Infrastructure.Security.AdminAccessClaimsTransformation>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("Frontend");

app.UseRateLimiter();

app.UseAuthentication();

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/admin"))
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        if (!context.User.IsInRole(UserRole.Admin.ToString()))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }

    await next();
});

app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await SeedData.InitializeAsync(dbContext);
    // Eski kategori kataloğunun otomatik yüklenmesi devre dışı.
    // A/B/C kategori kayıtları yönetim panelinden yönetilir.
}

app.MapGet("/", () => Results.Ok(new
{
    project = "Neye İhtiyaç Var",
    status = "running",
    environment = app.Environment.EnvironmentName
}));

app.MapHealthEndpoints();
app.MapNeedRequestEndpoints();
app.MapCatalogEndpoints();
app.MapLocationEndpoints();
app.MapProviderEndpoints();
app.MapFeaturedProviderEndpoints();
app.MapBusinessShowcaseEndpoints();
app.MapEmergencyServiceEndpoints();
app.MapRecommendationEndpoints();
app.MapSmartSearchEndpoints();
app.MapSearchIntentLibraryEndpoints();
app.MapDbCategoryLibrarySearchEndpoints();
app.MapAdminCategoryLibraryEndpoints();
app.MapTaxonomyV3Endpoints();
app.MapProviderApplicationEndpoints();
app.MapBusinessRegistrationEndpoints();
app.MapAuthEndpoints();
app.MapMagicLinkEndpoints();
app.MapProviderPanelEndpoints();
app.MapAnalyticsEndpoints();
app.MapMembershipPlanEndpoints();
app.MapMembershipSelectionEndpoints();
app.MapMembershipUpgradeEndpoints();
app.MapMembershipRenewalEndpoints();
app.MapMembershipOrderEndpoints();
app.MapAccountingEndpoints();
app.MapBillingInformationEndpoints();
app.MapPromotionEndpoints();
app.MapProviderImageEndpoints();
app.MapUserProfileImageEndpoints();
app.MapOfferEndpoints();
app.MapNeedJobEndpoints();
app.MapReviewEndpoints();
app.MapProviderInteractionEndpoints();
app.MapMessagingEndpoints();
app.MapNeedMessagingEndpoints();
app.MapNotificationEndpoints();
app.MapContactEndpoints();
app.MapAdminAuditLogEndpoints();
app.MapAdminModerationEndpoints();
app.MapAdminDirectoryEndpoints();
app.MapAdminBusinessCreationEndpoints();
app.MapAdminNotificationCountEndpoints();
app.MapAdminPushSubscriptionEndpoints();
app.MapAdminRoleManagementEndpoints();
app.MapPublicStatsEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapAdminProviderWorkflowEndpoints();
    app.MapDevelopmentProviderOwnerEndpoints();
    app.MapAdminNeedEndpoints();
    app.MapAdminDashboardEndpoints();
    app.MapAdminUserEndpoints();

    app.MapDevelopmentAdminEndpoints();
}
else
{
    app.MapAdminProviderWorkflowEndpoints();
    app.MapAdminNeedEndpoints();
    app.MapAdminDashboardEndpoints();
    app.MapAdminUserEndpoints();
}

app.MapAdminAnalyticsEndpoints();
app.Run();
public partial class Program { }
