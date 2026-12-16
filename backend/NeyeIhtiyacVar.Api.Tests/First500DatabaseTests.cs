using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Endpoints;
using NeyeIhtiyacVar.Api.Infrastructure;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class First500DatabaseTests
{
    [Fact]
    public async Task User_row_lock_should_work_against_local_postgresql()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        var builder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);

        Assert.Equal("127.0.0.1", builder.Host);
        Assert.Equal(5433, builder.Port);
        Assert.Equal("neyeihtiyacvar_http_test", builder.Database);
        HttpTestDatabaseGuard.Validate(connectionString!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var db = new AppDbContext(options);

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        try
        {
            var userId = Guid.Empty;

            var users = await db.Users
                .FromSqlInterpolated($@"SELECT * FROM ""Users"" WHERE ""Id"" = {userId} AND ""IsActive"" = TRUE FOR UPDATE")
                .ToListAsync();

            Assert.Empty(users);
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    public async Task Promotion_lock_should_work_against_local_postgresql()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        var builder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);

        Assert.Equal("127.0.0.1", builder.Host);
        Assert.Equal(5433, builder.Port);
        Assert.Equal("neyeihtiyacvar_http_test", builder.Database);
        HttpTestDatabaseGuard.Validate(connectionString!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var db = new AppDbContext(options);

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        try
        {
            var prefix = "T" + Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();

            var organization = new PromotionOrganization
            {
                Name = prefix,
                Type = "kurum",
                IsActive = true
            };

            var campaign = new PromotionCampaign
            {
                OrganizationId = organization.Id,
                Name = prefix,
                CodePrefix = prefix,
                PlanCode = "kobi",
                DiscountType = "percentage",
                DiscountValue = 100m,
                Quantity = 1,
                IsActive = true
            };

            var testCode = new PromotionCode
            {
                CampaignId = campaign.Id,
                Code = prefix + "-TEST",
                PlanCode = "kobi",
                DiscountType = "percentage",
                DiscountValue = 100m,
                MaxUses = 1,
                UsedCount = 0,
                IsActive = true
            };

            db.AddRange(organization, campaign, testCode);
            await db.SaveChangesAsync();

            db.ChangeTracker.Clear();

            var promotions = await First500PromotionQuery
                .Available(db, prefix, DateTime.UtcNow)
                .ToListAsync();

            var promotion = Assert.Single(promotions);

            Assert.Equal(testCode.Id, promotion.Id);

            Assert.Equal(0, promotion.UsedCount);
            Assert.Null(promotion.UsedAtUtc);
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }
}
