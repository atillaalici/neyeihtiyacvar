#!/bin/bash
set -Eeuo pipefail
umask 077

BASE=/var/backups/neyeihtiyacvar-managed
STAMP=$(date -u +%Y%m%dT%H%M%SZ)
DEST="$BASE/neyeihtiyacvar-$STAMP"

[[ $EUID -eq 0 ]] || {
    echo "Root yetkisi gerekli."
    exit 1
}

install -d -m 700 -o root -g root "$BASE"

exec 9>"$BASE/.backup.lock"
flock -n 9 || {
    echo "Baska bir yedekleme devam ediyor."
    exit 1
}

test ! -e "$DEST"
TEMP=$(mktemp -d "$BASE/.partial-$STAMP-XXXXXX")

cleanup() {
    if [[ -n "${TEMP:-}" && -d "$TEMP" ]]; then
        rm -rf -- "$TEMP"
    fi
}
trap cleanup EXIT

echo "Veritabani yedekleniyor..."
runuser -u postgres -- pg_dump -Fc neyeihtiyacvar \
    > "$TEMP/database.dump"

echo "Kalici dosyalar yedekleniyor..."
tar -czf "$TEMP/storage.tar.gz" \
    -C /opt/neyeihtiyacvar data

echo "Yapilandirma yedekleniyor..."
EXTRA_CONFIG=()
for ITEM in \
    etc/systemd/system/neyeihtiyacvar-backend.service.d \
    etc/systemd/system/neyeihtiyacvar-release.service \
    etc/systemd/system/neyeihtiyacvar-release.timer \
    usr/local/lib/neyeihtiyacvar-deploy; do
    if [[ -e "/$ITEM" ]]; then
        EXTRA_CONFIG+=("$ITEM")
    fi
done
tar -czf "$TEMP/config.tar.gz" -C / \
    etc/neyeihtiyacvar \
    etc/nginx/sites-available/neyeihtiyacvar \
    etc/nginx/sites-enabled/neyeihtiyacvar \
    etc/systemd/system/neyeihtiyacvar-backend.service \
    etc/systemd/system/neyeihtiyacvar-frontend.service \
    etc/systemd/system/neyeihtiyacvar-frontend.service.d "${EXTRA_CONFIG[@]}"

echo "Surum bilgileri kaydediliyor..."

APP_BASE=/opt/neyeihtiyacvar
CURRENT="$APP_BASE/current"

if [[ -e "$CURRENT" || -L "$CURRENT" ]]; then
    [[ -L "$CURRENT" ]]
    ACTIVE_RELEASE="$(readlink -f "$CURRENT")"
    [[ "$ACTIVE_RELEASE" == "$APP_BASE/releases/"* ]]
    test -d "$ACTIVE_RELEASE"

    BACKEND_DIR="$ACTIVE_RELEASE/backend"
    FRONTEND_DIR="$ACTIVE_RELEASE/frontend"

    if [[ "$(basename "$ACTIVE_RELEASE")" == "legacy-baseline" ]]; then
        GIT_HEAD="unknown"
        RELEASE_MODE="legacy-baseline"
    else
        GIT_HEAD="$(cat "$ACTIVE_RELEASE/RELEASE")"
        [[ "$GIT_HEAD" =~ ^[0-9a-f]{40}$ ]]
        [[ "$(basename "$ACTIVE_RELEASE")" == "$GIT_HEAD" ]]
        RELEASE_MODE="versioned"
    fi
else
    ACTIVE_RELEASE="legacy"
    RELEASE_MODE="legacy"
    GIT_HEAD="unknown"
    BACKEND_DIR="$APP_BASE/backend"
    FRONTEND_DIR="/var/www/neyeihtiyacvar/frontend"
fi

BUILD_ID="$(cat "$FRONTEND_DIR/.next/BUILD_ID")"
DLL_SHA="$(sha256sum "$BACKEND_DIR/NeyeIhtiyacVar.Api.dll" | cut -d ' ' -f1)"

[[ -n "$BUILD_ID" ]]
[[ "$DLL_SHA" =~ ^[0-9a-f]{64}$ ]]

{
    echo "UTC=$STAMP"
    echo "HOST=$(hostname)"
    echo "RELEASE_MODE=$RELEASE_MODE"
    echo "ACTIVE_RELEASE=$ACTIVE_RELEASE"
    echo "GIT_HEAD=$GIT_HEAD"
    echo "FRONTEND_BUILD_ID=$BUILD_ID"
    echo "BACKEND_DLL_SHA256=$DLL_SHA"
} > "$TEMP/release.txt"

echo "Yedekler dogrulaniyor..."
test -s "$TEMP/database.dump"
pg_restore -l "$TEMP/database.dump" >/dev/null
tar -tzf "$TEMP/storage.tar.gz" >/dev/null
tar -tzf "$TEMP/config.tar.gz" >/dev/null

(
    cd "$TEMP"
    sha256sum database.dump storage.tar.gz \
        config.tar.gz release.txt > SHA256SUMS
    sha256sum -c SHA256SUMS
)

mv -T -- "$TEMP" "$DEST"
TEMP=""

echo "Yedekleme basarili: $DEST"

echo "Yedek saklama politikasi uygulanıyor..."

mapfile -t BACKUPS < <(
    find "$BASE" -mindepth 1 -maxdepth 1 -type d \
        -name 'neyeihtiyacvar-20??????T??????Z' -print |
        sort -r
)

VERIFIED=0

for DIR in "${BACKUPS[@]}"; do
    [[ "$DIR" =~ ^/var/backups/neyeihtiyacvar-managed/neyeihtiyacvar-20[0-9]{6}T[0-9]{6}Z$ ]] || continue

    if [[ "$VERIFIED" -lt 2 ]]; then
        if [[ -f "$DIR/SHA256SUMS" ]] &&
           (cd "$DIR" && sha256sum -c SHA256SUMS --status); then
            VERIFIED=$((VERIFIED + 1))
        fi
        continue
    fi

    if [[ -n "$(find "$DIR" -maxdepth 0 -mmin +43200 -print)" ]]; then
        echo "Suresi dolan yedek temizleniyor: $DIR"
        rm -rf -- "$DIR"
    fi
done

echo "Yedek saklama kontrolu tamamlandi."
