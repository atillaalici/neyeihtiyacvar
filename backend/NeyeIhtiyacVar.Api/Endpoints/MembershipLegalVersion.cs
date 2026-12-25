namespace NeyeIhtiyacVar.Api.Endpoints;

internal static class MembershipLegalVersion
{
    internal const string Current = "3.0";

    internal static readonly string[] CurrentDocuments =
    [
        "ucretli-isletme-uyeligi",
        "iptal-iade-politikasi",
        "teslimat-iade-sartlari",
        "on-bilgilendirme-formu"
    ];

    internal static bool HasRequiredDocuments(
        IEnumerable<NeyeIhtiyacVar.Api.Domain.LegalAcceptance> acceptances)
    {
        var records = acceptances.ToArray();

        var versions = records
            .Select(x => x.DocumentVersion)
            .Distinct()
            .ToArray();

        if (versions.Length != 1)
            return false;

        string[] required = versions[0] switch
        {
            "2.0" => ["ucretli-isletme-uyeligi", "iptal-iade-politikasi"],
            "3.0" => CurrentDocuments,
            _ => []
        };

        return required.Length > 0 &&
            records.Length == required.Length &&
            required.All(code =>
                records.Count(x => x.DocumentCode == code) == 1);
    }
}
