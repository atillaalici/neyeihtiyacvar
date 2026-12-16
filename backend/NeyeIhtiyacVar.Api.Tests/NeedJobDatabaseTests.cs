using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;

namespace NeyeIhtiyacVar.Api.Tests;

[Collection("Shared PostgreSQL")]
public sealed class NeedJobDatabaseTests
{
    [Fact]
    public async Task Accepted_offer_can_create_job_without_persisting_test_data()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("NEYE_HTTP_TEST_CONNECTION");

        Assert.False(string.IsNullOrWhiteSpace(connectionString));
        HttpTestDatabaseGuard.Validate(connectionString!);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString!)
            .Options;

        await using var db = new AppDbContext(options);

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        try
        {
            var customer = new AppUser
            {
                Email = $"customer-{Guid.NewGuid():N}@example.invalid",
                NormalizedEmail = $"CUSTOMER-{Guid.NewGuid():N}@EXAMPLE.INVALID",
                PasswordHash = "http-test-only",
                DisplayName = "HTTP Test Müşteri"
            };

            customer.NormalizedEmail = customer.Email.ToUpperInvariant();

            var providerUser = new AppUser
            {
                Email = $"provider-{Guid.NewGuid():N}@example.invalid",
                NormalizedEmail = "",
                PasswordHash = "http-test-only",
                DisplayName = "HTTP Test İşletme"
            };

            providerUser.NormalizedEmail =
                providerUser.Email.ToUpperInvariant();

            var provider = new Provider
            {
                OwnerUserId = providerUser.Id,
                Slug = $"http-test-{Guid.NewGuid():N}",
                BusinessName = "HTTP Test İşletmesi",
                ShortDescription = "Otomatik test işletmesi",
                CategorySlug = "elektrik",
                ServiceSlug = "elektrik-tamiri",
                CitySlug = "osmaniye",
                DistrictSlug = "merkez",
                PublicationStatus = PublicationStatus.Published,
                PublishedAtUtc = DateTime.UtcNow
            };

            var need = new NeedRequest
            {
                OwnerUserId = customer.Id,
                Title = "HTTP test işi",
                Description = "Otomatik test kaydı",
                Category = "Elektrik",
                City = "Osmaniye",
                District = "Merkez",
                Status = NeedStatus.OfferReceived
            };

            var offer = new ProviderOffer
            {
                NeedRequestId = need.Id,
                ProviderId = provider.Id,
                Message = "Test teklifi",
                Status = OfferStatus.Accepted
            };


            db.Users.AddRange(customer, providerUser);
            db.Providers.Add(provider);
            db.NeedRequests.Add(need);
            db.ProviderOffers.Add(offer);
            await db.SaveChangesAsync();

            var job = new NeedJob
            {
                NeedRequestId = offer.NeedRequestId,
                ProviderOfferId = offer.Id,
                ProviderId = offer.ProviderId,
                Status = "Accepted"
            };

            db.NeedJobs.Add(job);
            await db.SaveChangesAsync();

            var saved = await db.NeedJobs
                .AsNoTracking()
                .SingleAsync(x => x.Id == job.Id);

            Assert.Equal(offer.NeedRequestId, saved.NeedRequestId);
            Assert.Equal(offer.ProviderId, saved.ProviderId);
            Assert.Equal("Accepted", saved.Status);
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }
}
