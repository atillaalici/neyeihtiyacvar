#!/usr/bin/env bash
set -euo pipefail

BASE_URL="${1:?Test adresi belirtilmeli}"
BASE_URL="${BASE_URL%/}"
PASS=0

request() {
    curl -fsS --connect-timeout 5 --max-time 30 "$@"
}

success() {
    PASS=$((PASS + 1))
    echo "BASARILI: $1"
}

echo "=== NEYE IHTIYAC VAR SMOKE TEST ==="
echo "Hedef: $BASE_URL"

HOME_HTML="$(request "$BASE_URL/")"

[[ "$HOME_HTML" == *"neyeihtiyacvar.com ana sayfa"* ]]
success "Ana sayfa ve marka"

for ROUTE in /giris /kayit /ihtiyac-olustur /kesfet \
    /hakkimizda /hizmetler /nasil-calisir /sozlesmeler; do

    HTML="$(request "$BASE_URL$ROUTE")"
    [[ "$HTML" == *"</html>"* ]]
    success "Sayfa: $ROUTE"
done

request "$BASE_URL/api/health" |
    jq -e '.status == "ok" and
           .service == "NeyeIhtiyacVar.Api"' >/dev/null
success "Backend saglik kontrolu"

request "$BASE_URL/api/membership-plans" |
    jq -e '
        type == "array" and
        length > 0 and
        all(.[];
            (.code | type == "string") and
            (.name | type == "string") and
            (.annualPrice | type == "number") and
            (.serviceLimit | type == "number")
        )
    ' >/dev/null
success "Uyelik paketleri ve veritabani"

request "$BASE_URL/api/categories" |
    jq -e 'type == "array" and length > 0' >/dev/null
success "Hizmet katalogu"

STATUS="$(curl -sS --max-time 20 \
    -o /dev/null -w '%{http_code}' \
    "$BASE_URL/api/admin/accounting/membership-plans")"

[[ "$STATUS" == "401" || "$STATUS" == "403" ]]
success "Yetkisiz muhasebe erisimi engellendi"

request -o /dev/null \
    "$BASE_URL/brand/neyeihtiyacvar-logo.png"
success "Marka logosu"

for EXT in css js; do
    ASSET="$(printf '%s' "$HOME_HTML" |
        grep -oE "/_next/static/[^\"<> ]+\.$EXT" |
        sort -u | sed -n '1p')"

    test -n "$ASSET"
    request -o /dev/null "$BASE_URL$ASSET"
    success "Next.js $EXT dosyasi"
done

echo "=== TEST SONUCU ==="
echo "$PASS kontrol basarili."
