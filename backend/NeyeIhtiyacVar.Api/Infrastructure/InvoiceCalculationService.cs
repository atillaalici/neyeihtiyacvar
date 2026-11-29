using NeyeIhtiyacVar.Api.Domain;

namespace NeyeIhtiyacVar.Api.Infrastructure;

public static class InvoiceCalculationService
{
    public static void ApplyVat(Invoice invoice, decimal? vatRate)
    {
        if (invoice.Status != "pending")
            throw new InvalidOperationException(
                "Kesilmiş faturalar yeniden hesaplanamaz.");

        if (!vatRate.HasValue)
            return;

        if (vatRate.Value < 0 || vatRate.Value > 100 ||
            decimal.Round(vatRate.Value, 2) != vatRate.Value)
            throw new ArgumentOutOfRangeException(nameof(vatRate));

        if (invoice.TotalAmount < 0)
            throw new ArgumentOutOfRangeException(
                nameof(invoice.TotalAmount));

        var netAmount = decimal.Round(
            invoice.TotalAmount / (1m + vatRate.Value / 100m),
            2,
            MidpointRounding.AwayFromZero);

        invoice.VatRate = vatRate.Value;
        invoice.NetAmount = netAmount;
        invoice.VatAmount = invoice.TotalAmount - netAmount;
        invoice.UpdatedAtUtc = DateTime.UtcNow;
    }
}
