using Microsoft.EntityFrameworkCore;

namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public sealed class MembershipOrderExpiryWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<MembershipOrderExpiryWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>(
            "MembershipOrderExpiry:Enabled"))
            return;

        logger.LogInformation(
            "Otomatik siparis iptal servisi baslatildi.");

        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(1));

        try
        {
            do
            {
                try
                {
                    await ProcessAsync(stoppingToken);
                }
                catch (Exception ex)
                    when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex,
                        "Siparis sure kontrolu basarisiz.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal servis kapanisi.
        }
    }

    private async Task ProcessAsync(
        CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;

        var orderIds = await MembershipOrderExpiryService
            .EligibleOrders(db, now)
            .AsNoTracking()
            .OrderBy(x => x.ExpiresAtUtc)
            .ThenBy(x => x.Id)
            .Select(x => x.Id)
            .Take(100)
            .ToListAsync(cancellationToken);

        foreach (var orderId in orderIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await using var transaction =
                    await db.Database.BeginTransactionAsync(
                        cancellationToken);

                var expired =
                    await MembershipOrderExpiryService.ExpireAsync(
                        db, orderId, now, cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                if (expired)
                    logger.LogInformation(
                        "Siparis suresi doldu. OrderId={OrderId}",
                        orderId);
            }
            catch (Exception ex)
                when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex,
                    "Siparis kapatilamadi. OrderId={OrderId}",
                    orderId);
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }
    }
}
