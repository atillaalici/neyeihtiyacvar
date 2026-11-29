namespace NeyeIhtiyacVar.Api.Domain;

public sealed class Invoice
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MembershipOrderId { get; set; }
    public MembershipOrder MembershipOrder { get; set; } = null!;

    public string Status { get; set; } = "pending";
    public string? InvoiceType { get; set; }
    public string? InvoiceNumber { get; set; }
    public DateTime? InvoiceDate { get; set; }

    public string BillingSnapshotJson { get; set; } = string.Empty;
    public string? ServiceDescription { get; set; }

    public decimal? NetAmount { get; set; }
    public decimal? VatRate { get; set; }
    public decimal? VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "TRY";

    public string InvoiceProvider { get; set; } = "manual";
    public string? ExternalInvoiceId { get; set; }
    public string? Ettn { get; set; }

    public Guid? IssuedByUserId { get; set; }
    public DateTime? IssuedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
