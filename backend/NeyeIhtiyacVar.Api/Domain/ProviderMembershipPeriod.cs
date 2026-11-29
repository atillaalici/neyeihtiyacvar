namespace NeyeIhtiyacVar.Api.Domain;

public sealed class ProviderMembershipPeriod
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProviderMembershipId { get; set; }
    public ProviderMembership ProviderMembership { get; set; } = null!;

    public Guid MembershipOrderId { get; set; }
    public MembershipOrder MembershipOrder { get; set; } = null!;

    public Guid PlanId { get; set; }
    public MembershipPlan Plan { get; set; } = null!;

    public DateTime StartsAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }

    public decimal AnnualPriceSnapshot { get; set; }
    public decimal PaidAmount { get; set; }

    public int ServiceLimitSnapshot { get; set; }
    public string? FeaturesSnapshotJson { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? AppliedAtUtc { get; set; }
}
