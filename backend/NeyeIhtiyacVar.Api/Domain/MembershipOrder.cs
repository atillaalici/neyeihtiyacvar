namespace NeyeIhtiyacVar.Api.Domain;

public sealed class MembershipOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string? FeaturesSnapshotJson { get; set; }


    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public Guid? ProviderId { get; set; }
    public Provider? Provider { get; set; }

    public Guid PlanId { get; set; }
    public MembershipPlan Plan { get; set; } = null!;

    public string? PlanCodeSnapshot { get; set; }
    public string? PlanNameSnapshot { get; set; }
    public int? ServiceLimitSnapshot { get; set; }

    // Paket yükseltme işlemine ait sabit hesaplama bilgileri.
    public Guid? UpgradeMembershipId { get; set; }
    public Guid? PreviousPlanId { get; set; }
    public decimal? TargetAnnualPriceSnapshot { get; set; }
    public decimal? UpgradeCreditAmount { get; set; }
    public DateTime? MembershipStartsAtSnapshot { get; set; }
    public DateTime? MembershipExpiresAtSnapshot { get; set; }
    public DateTime? UpgradeCalculatedAtUtc { get; set; }
    public bool? UpgradeStartsNewPeriod { get; set; }

    // Önceden satın alınan dönemin yükseltme bilgileri.
    public Guid? UpgradeFuturePeriodId { get; set; }
    public Guid? UpgradeFuturePreviousPlanId { get; set; }
    public decimal? UpgradeFuturePreviousPrice { get; set; }
    public decimal? UpgradeFuturePayableAmount { get; set; }
    public decimal? UpgradeCurrentPayableAmount { get; set; }


    // Üyelik yenileme bağlantısı.
    public Guid? RenewalMembershipId { get; set; }

    public string OrderType { get; set; } = "initial";
    public string Status { get; set; } = "pending";

    // Siparis anindaki paket kampanyasi ve fiyat bilgileri.
    public decimal? ListAnnualPriceSnapshot { get; set; }
    public decimal? EffectiveAnnualPriceSnapshot { get; set; }
    public string? CampaignNameSnapshot { get; set; }
    public decimal? CampaignDiscountPercentSnapshot { get; set; }
    public decimal? CampaignDiscountAmountSnapshot { get; set; }

    public decimal OriginalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }

    public string Currency { get; set; } = "TRY";

    public string? PromotionCode { get; set; }

    public string PaymentProvider { get; set; } = "unassigned";
    public string PaymentStatus { get; set; } = "not_started";
    public string? PaymentReference { get; set; }

    public string? RegistrationDraftJson { get; set; }

    public string? BillingSnapshotJson { get; set; }
    public string? BankAccountSnapshotJson { get; set; }

    public DateTime? PaymentReportedAtUtc { get; set; }
    public DateTime? PaymentReviewedAtUtc { get; set; }
    public Guid? PaymentReviewedByUserId { get; set; }
    public string? PaymentReviewNote { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
