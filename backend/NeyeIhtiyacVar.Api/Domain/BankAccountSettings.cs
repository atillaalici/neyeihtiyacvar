namespace NeyeIhtiyacVar.Api.Domain;

public sealed class BankAccountSettings
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string BankName { get; set; } = string.Empty;
    public string AccountHolder { get; set; } = string.Empty;
    public string Iban { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public Guid? UpdatedByUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
