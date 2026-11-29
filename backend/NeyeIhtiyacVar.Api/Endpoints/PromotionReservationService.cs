using Microsoft.EntityFrameworkCore;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure;

namespace NeyeIhtiyacVar.Api.Endpoints;

internal static class PromotionReservationService
{
    internal static async Task<PromotionCode?> LockAsync(
        AppDbContext dbContext,
        string code,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Promosyon kilidi icin transaction zorunludur.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        var rows = await dbContext.PromotionCodes
            .FromSqlInterpolated($@"SELECT * FROM ""PromotionCodes""
                WHERE ""Code"" = {normalizedCode} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return rows.SingleOrDefault();
    }

    internal static async Task<PromotionCode?> LockByIdAsync(
        AppDbContext dbContext,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Promosyon kilidi icin transaction zorunludur.");

        var rows = await dbContext.PromotionCodes
            .FromSqlInterpolated($@"SELECT * FROM ""PromotionCodes""
                WHERE ""Id"" = {id} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return rows.SingleOrDefault();
    }

    internal static Task<bool> IsReservedAsync(
        AppDbContext dbContext,
        string code,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        return dbContext.MembershipOrders
            .AsNoTracking()
            .AnyAsync(x =>
                x.PromotionCode == normalizedCode &&
                x.Status == "pending",
                cancellationToken);
    }
}
