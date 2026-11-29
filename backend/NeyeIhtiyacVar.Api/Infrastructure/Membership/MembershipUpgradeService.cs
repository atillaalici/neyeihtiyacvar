namespace NeyeIhtiyacVar.Api.Infrastructure.Membership;

public static class MembershipUpgradeService
{
    public sealed record UpgradeCalculation(
        decimal TargetAnnualPrice,
        decimal CreditAmount,
        decimal PayableAmount,
        int RemainingDays,
        int TotalDays,
        bool StartsNewPeriod
    );

    public static UpgradeCalculation Calculate(
        decimal currentPaidAnnualPrice,
        decimal targetAnnualPrice,
        DateTime startsAtUtc,
        DateTime expiresAtUtc,
        DateTime nowUtc,
        bool preserveCurrentPeriod = false)
    {
        if (currentPaidAnnualPrice < 0 || targetAnnualPrice <= 0)
            throw new ArgumentException("Geçersiz paket fiyatı.");

        if (expiresAtUtc <= startsAtUtc ||
            nowUtc < startsAtUtc ||
            expiresAtUtc <= nowUtc)
            throw new InvalidOperationException("Geçersiz üyelik dönemi.");

        var totalDays = (int)Math.Ceiling(
            (expiresAtUtc - startsAtUtc).TotalDays);

        var remainingDays = Math.Min(totalDays,
            (int)Math.Ceiling(
                (expiresAtUtc - nowUtc).TotalDays));

        // Ücretsiz üyelik: tam paket bedeli ve yeni yıllık dönem.
        if (currentPaidAnnualPrice == 0 && !preserveCurrentPeriod)
        {
            return new UpgradeCalculation(
                targetAnnualPrice,
                0m,
                targetAnnualPrice,
                remainingDays,
                totalDays,
                true);
        }

        if (targetAnnualPrice <= currentPaidAnnualPrice)
            throw new InvalidOperationException(
                "Yeni paket bedeli mevcut paket bedelinden yüksek olmalıdır.");

        // Ücretli üyelik: kalan süreye göre paket farkı.
        var payableAmount = Math.Round(
            (targetAnnualPrice - currentPaidAnnualPrice)
            * remainingDays / totalDays,
            2,
            MidpointRounding.AwayFromZero);

        return new UpgradeCalculation(
            targetAnnualPrice,
            targetAnnualPrice - payableAmount,
            payableAmount,
            remainingDays,
            totalDays,
            false);
    }

    public static decimal CalculateFuturePayableAmount(
        decimal futurePaidAnnualPrice,
        decimal targetAnnualPrice)
    {
        if (futurePaidAnnualPrice < 0m || targetAnnualPrice <= 0m)
            throw new ArgumentException("Geçersiz paket fiyatı.");

        return Math.Max(0m, Math.Round(
            targetAnnualPrice - futurePaidAnnualPrice,
            2,
            MidpointRounding.AwayFromZero));
    }
}
