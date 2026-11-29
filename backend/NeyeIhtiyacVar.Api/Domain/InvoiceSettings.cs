namespace NeyeIhtiyacVar.Api.Domain;

public sealed class InvoiceSettings
{
    public int Id { get; set; } = 1;

    public decimal? VatRate { get; set; }

    public string MembershipDescription { get; set; } =
        "Yıllık dijital üyelik ve vitrin hizmeti";

    public string UpgradeDescription { get; set; } =
        "Dijital üyelik paket yükseltme farkı";

    public Guid? UpdatedByUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
