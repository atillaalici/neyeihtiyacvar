using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;
using NeyeIhtiyacVar.Api.Infrastructure.Auth;
using NeyeIhtiyacVar.Api.Infrastructure.Email;
using System.Text;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class AdminRoleManagementProductionTests
{
    [Fact]
    public async Task Production_endpoint_enforces_admin_access()
    {
        var connection = Environment.GetEnvironmentVariable(
            "NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connection));
        HttpTestDatabaseGuard.Validate(connection!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .Options;

        var admin = NewUser("production-admin", true);
        var normal = NewUser("production-user", false);

        try
        {
            await using (var db = new AppDbContext(options))
            {
                db.Users.AddRange(admin, normal);
                await db.SaveChangesAsync();
            }

            using var factory = new ProductionFactory(connection!);
            using var client = factory.CreateClient();

            using (var response = await client.GetAsync(
                "/api/admin/role-management/me"))
            {
                Assert.Equal(HttpStatusCode.Unauthorized,
                    response.StatusCode);
            }

            SetToken(client, normal);

            using (var response = await client.GetAsync(
                "/api/admin/role-management/me"))
            {
                Assert.Equal(HttpStatusCode.Forbidden,
                    response.StatusCode);
            }

            SetToken(client, admin);

            using (var response = await client.GetAsync(
                "/api/admin/role-management/me"))
            {
                Assert.Equal(HttpStatusCode.OK,
                    response.StatusCode);

                var body = await response.Content.ReadAsStringAsync();
                Assert.Contains("\"hasAdminAccess\":true", body);
            }
        }
        finally
        {
            await using var db = new AppDbContext(options);

            db.Users.RemoveRange(db.Users.Where(x =>
                x.Id == admin.Id || x.Id == normal.Id));

            await db.SaveChangesAsync();
        }
    }

    private static AppUser NewUser(string prefix, bool isAdmin)
    {
        var email = $"{prefix}-{Guid.NewGuid():N}@example.invalid";

        return new AppUser
        {
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            PasswordHash = "http-test-only",
            DisplayName = prefix,
            Role = UserRole.User,
            IsAdmin = isAdmin,
            IsActive = true
        };
    }

    private static void SetToken(HttpClient client, AppUser user)
    {
        var jwtOptions = Options.Create(new JwtOptions
        {
            Key = "NeedJobHttpTests_Only_Local_Test_Key_2026",
            Issuer = "NeyeIhtiyacVar.Api",
            Audience = "NeyeIhtiyacVar.Frontend"
        });

        var token = new JwtTokenService(jwtOptions)
            .CreateToken(user)
            .AccessToken;

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    private sealed class ProductionFactory(string connection)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            HttpTestDatabaseGuard.Validate(connection);

            builder.UseEnvironment("Production");
            builder.UseSetting(
                "Cors:AllowedOrigins:0",
                "http://localhost:3000");
            builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                connection);
            builder.UseSetting(
                "Jwt:Key",
                "NeedJobHttpTests_Only_Local_Test_Key_2026");
            builder.UseSetting(
                "Jwt:Issuer",
                "NeyeIhtiyacVar.Api");
            builder.UseSetting(
                "Jwt:Audience",
                "NeyeIhtiyacVar.Frontend");

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = connection,
                        ["Cors:AllowedOrigins:0"] = "http://localhost:3000",
                        ["EmailOutbox:Enabled"] = "false",
                        ["AdminApplicationEmailOutbox:Enabled"] = "false",
                        ["Jwt:Key"] =
                            "NeedJobHttpTests_Only_Local_Test_Key_2026",
                        ["Jwt:Issuer"] = "NeyeIhtiyacVar.Api",
                        ["Jwt:Audience"] = "NeyeIhtiyacVar.Frontend"
                    });
            });

            builder.ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(
                    options => options.UseNpgsql(connection));

                services.PostConfigure<JwtBearerOptions>(
                    JwtBearerDefaults.AuthenticationScheme,
                    options =>
                    {
                        options.TokenValidationParameters.ValidIssuer =
                            "NeyeIhtiyacVar.Api";
                        options.TokenValidationParameters.ValidAudience =
                            "NeyeIhtiyacVar.Frontend";
                        options.TokenValidationParameters.IssuerSigningKey =
                            new SymmetricSecurityKey(
                                Encoding.UTF8.GetBytes(
                                    "NeedJobHttpTests_Only_Local_Test_Key_2026"));
                    });

                foreach (var workerType in new[]
                {
                    typeof(EmailOutboxWorker),
                    typeof(AdminApplicationEmailOutboxWorker),
                    typeof(AdminApplicationPushOutboxWorker)
                })
                {
                    services.RemoveAll(workerType);

                    foreach (var descriptor in services
                        .Where(x => x.ServiceType == typeof(IHostedService)
                            && x.ImplementationType == workerType)
                        .ToList())
                    {
                        services.Remove(descriptor);
                    }
                }
            });
        }
    }
}
