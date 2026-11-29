using System.Text.Encodings.Web;

namespace NeyeIhtiyacVar.Api.Infrastructure.Email;

public static class MembershipEmailTemplate
{
    public static string Render(
        string eventType,
        string recipientName,
        string message,
        string actionUrl,
        bool isUpgrade = false,
        bool isRenewal = false)
    {
        static string Safe(string? value) =>
            HtmlEncoder.Default.Encode(value ?? string.Empty);

        var isPayment = eventType == "payment_reported";

        var isReminder = eventType is
            "membership_reminder_15" or
            "membership_reminder_7" or
            "membership_reminder_1";

        var label = isPayment
            ? (isUpgrade
                ? "PAKET YÜKSELTME VE ÖDEME BİLDİRİMİ"
                : "YENİ İŞLETME VE ÖDEME BİLDİRİMİ")
            : "AİLEMİZE HOŞ GELDİNİZ";

        var heading = isPayment
            ? (isUpgrade
                ? "Yeni bir paket yükseltme talebi var!"
                : "Yeni bir işletme başvurusu var!")
            : "Tebrikler! İşletmeniz Yayında";

        var button = isPayment
            ? "Ödeme İşlemini İncele"
            : "İşletme Hesabıma Git";

        var name = Safe(string.IsNullOrWhiteSpace(recipientName)
            ? "Değerli kullanıcımız" : recipientName);

        var body = Safe(message)
            .Replace("\r\n", "\n")
            .Replace("\n", "<br>");

        var url = Safe(actionUrl);

        var notice = isPayment
            ? "Ödemeyi onaylamadan önce banka hesabınızı kontrol ediniz."
            : "İşletmenize bol kazançlar ve başarılar diliyoruz.";

        if (isPayment && isRenewal)
        {
            label = "ÜYELİK YENİLEME VE ÖDEME BİLDİRİMİ";
            heading = "Yeni bir üyelik yenileme ödemesi var!";
        }

        if (isReminder)
        {
            label = "ÜYELİK HATIRLATMASI";
            heading = "Üyeliğinizi yenilemeyi unutmayın!";
            button = "Üyeliğimi Yenile";
            notice = "Üyeliğinizi süresi dolmadan yenileyerek " +
                "mevcut üyelik haklarınızdan kesintisiz yararlanabilirsiniz.";
        }

        return $$"""
        <!doctype html>
        <html lang="tr">
        <head>
          <meta charset="utf-8">
          <meta name="viewport"
                content="width=device-width,initial-scale=1">
          <title>{{heading}}</title>
        </head>
        <body style="margin:0;padding:0;background:#f3f6fb;
                     font-family:Arial,Helvetica,sans-serif;color:#172b4d;">
          <table role="presentation" width="100%"
                 cellpadding="0" cellspacing="0">
            <tr><td align="center" style="padding:28px 12px;">
              <table role="presentation" width="100%"
                     cellpadding="0" cellspacing="0"
                     style="max-width:600px;background:#ffffff;
                            border-radius:16px;overflow:hidden;">
                <tr><td align="center"
                        style="background:#102c50;padding:30px 20px;">
                  <div style="color:#ffffff;font-size:25px;font-weight:bold;">
                    Neye <span style="color:#ff914d;">İhtiyaç</span> Var?
                  </div>
                  <div style="color:#cbd9eb;font-size:12px;margin-top:8px;">
                    İhtiyaçlar fırsata dönüşüyor.
                  </div>
                </td></tr>
                <tr><td style="padding:32px 30px 20px;">
                  <p style="color:#e57931;font-size:12px;font-weight:bold;">
                    {{label}}
                  </p>
                  <h1 style="font-size:25px;line-height:1.3;color:#102c50;">
                    {{heading}}
                  </h1>
                  <p style="font-size:15px;line-height:1.7;">
                    Merhaba <strong>{{name}}</strong>,
                  </p>
                  <div style="font-size:15px;line-height:1.8;color:#263750;">
                    {{body}}
                  </div>
                </td></tr>
                <tr><td align="center" style="padding:0 30px 24px;">
                  <a href="{{url}}"
                     style="display:block;background:#e57931;color:#ffffff;
                            padding:17px 16px;border-radius:9px;
                            font-size:15px;font-weight:bold;
                            text-decoration:none;text-align:center;">
                    {{button}} &#8594;
                  </a>
                </td></tr>
                <tr><td style="padding:0 30px 30px;">
                  <p style="background:#f0f6ff;border-radius:10px;
                            padding:16px;font-size:13px;line-height:1.6;
                            color:#244669;margin:0;">
                    {{notice}}
                  </p>
                </td></tr>
                <tr><td align="center"
                        style="background:#f7f9fc;padding:24px 20px;
                               border-top:1px solid #e8edf4;">
                  <div style="font-weight:bold;color:#102c50;font-size:14px;">
                    Neye İhtiyaç Var Ekibi
                  </div>
                  <p style="font-size:12px;color:#748298;">
                    Bu e-posta hesabınızla ilgili bilgilendirme amacıyla
                    gönderilmiştir.
                  </p>
                  <a href="https://neyeihtiyacvar.com"
                     style="color:#174a85;font-size:12px;text-decoration:none;">
                    neyeihtiyacvar.com
                  </a>
                </td></tr>
              </table>
            </td></tr>
          </table>
        </body>
        </html>
        """;
    }
}
