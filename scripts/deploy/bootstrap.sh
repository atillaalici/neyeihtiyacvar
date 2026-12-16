#!/bin/bash
set -Eeuo pipefail
umask 077

# Requires explicit operator approval. This installs the legacy baseline
# and release controls, not a new application and not any SQL migration.
[[ $EUID -eq 0 ]]
SOURCE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BASE=/opt/neyeihtiyacvar
LIB=/usr/local/lib/neyeihtiyacvar-deploy
BACKUP=/usr/local/sbin/neyeihtiyacvar-backup
BACKUP_OLD="${BACKUP}.before-versioned"
API=neyeihtiyacvar-backend.service
WEB=neyeihtiyacvar-frontend.service
API_CONF="/etc/systemd/system/$API.d/99-release.conf"
WEB_CONF="/etc/systemd/system/$WEB.d/99-release.conf"
APPROVAL_SERVICE=/etc/systemd/system/neyeihtiyacvar-release.service
APPROVAL_TIMER=/etc/systemd/system/neyeihtiyacvar-release.timer
OLD_SHA="${1:?Existing backup script SHA256 required}"
[[ "$OLD_SHA" =~ ^[0-9a-f]{64}$ ]]
printf '%s  %s\n' "$OLD_SHA" "$BACKUP" | sha256sum -c -
for path in "$LIB" "$BASE/releases" "$BASE/current" "$BASE/deploy-state" \
  "$API_CONF" "$WEB_CONF" "$BACKUP_OLD" "$APPROVAL_SERVICE" "$APPROVAL_TIMER"; do
    [[ ! -e "$path" && ! -L "$path" ]]
done

test "$(systemctl show "$API" -p WorkingDirectory --value)" = "$BASE/backend"
test "$(systemctl show "$WEB" -p WorkingDirectory --value)" = /var/www/neyeihtiyacvar/frontend
systemctl is-active --quiet "$API"
systemctl is-active --quiet "$WEB"
test -f "$BASE/backend/NeyeIhtiyacVar.Api.dll"
test -f /var/www/neyeihtiyacvar/frontend/.next/BUILD_ID
test -f /var/www/neyeihtiyacvar/frontend/node_modules/next/dist/bin/next
for file in backup.sh start-backend.sh start-frontend.sh smoke-test.sh bootstrap.sh; do
    bash -n "$SOURCE/$file"
done
python3 -B "$SOURCE/test_release.py"

# Fresh backup before service configuration changes; no migration.
"$BACKUP"
exec 9>>/var/backups/neyeihtiyacvar-managed/.backup.lock
flock -n 9

install -d -m 750 -o root -g root "$LIB" "$BASE/releases"
install -d -m 700 -o root -g root "$BASE/deploy-state"
install -d -m 750 -o root -g root "$BASE/releases/legacy-baseline"
LEGACY="$BASE/releases/legacy-baseline"
# Keep the exact already-running application files and directories.
ln -s "$BASE/backend" "$LEGACY/backend"
ln -s /var/www/neyeihtiyacvar/frontend "$LEGACY/frontend"
install -d -m 700 "$LEGACY/migrations"
runuser -u postgres -- psql -X -At -v ON_ERROR_STOP=1 -d neyeihtiyacvar \
    -c 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId"' \
    > "$LEGACY/migrations/expected.txt"
test -s "$LEGACY/migrations/expected.txt"
ln -s "$LEGACY" "$BASE/current"

install -o root -g root -m 750 "$SOURCE/start-backend.sh" "$SOURCE/start-frontend.sh" \
    "$SOURCE/smoke-test.sh" "$SOURCE/release.py" "$LIB/"
install -o root -g root -m 640 "$SOURCE/ci.yml" "$SOURCE/approve-release.yml" "$LIB/"
install -d -m 755 "$(dirname "$API_CONF")" "$(dirname "$WEB_CONF")"

rollback() {
    result=$?
    trap - EXIT
    if [[ "$result" != 0 ]]; then
        echo "Kurulum basarisiz; eski servis tanimlari geri yukleniyor." >&2
        set +e
        rm -f -- "$API_CONF" "$WEB_CONF" "$APPROVAL_SERVICE" "$APPROVAL_TIMER"
        if [[ -f "$BACKUP_OLD" ]]; then
            install -o root -g root -m 750 "$BACKUP_OLD" "$BACKUP"
        fi
        systemctl daemon-reload
        systemctl restart "$API" "$WEB"
        bash "$SOURCE/smoke-test.sh" https://neyeihtiyacvar.com
    fi
    exit "$result"
}
trap rollback EXIT

cp -a "$BACKUP" "$BACKUP_OLD"
install -o root -g root -m 750 "$SOURCE/backup.sh" "${BACKUP}.new"
mv -T "${BACKUP}.new" "$BACKUP"
install -o root -g root -m 644 "$SOURCE/backend-release.conf" "$API_CONF"
install -o root -g root -m 644 "$SOURCE/frontend-release.conf" "$WEB_CONF"
install -o root -g root -m 644 "$SOURCE/neyeihtiyacvar-release.service" "$APPROVAL_SERVICE"
install -o root -g root -m 644 "$SOURCE/neyeihtiyacvar-release.timer" "$APPROVAL_TIMER"
systemd-analyze verify "$APPROVAL_SERVICE" "$APPROVAL_TIMER" "/etc/systemd/system/$API" "/etc/systemd/system/$WEB"
systemctl daemon-reload
# Restart the same original code using the version-aware launchers.
systemctl stop "$WEB" "$API"
systemctl start "$API" "$WEB"
python3 -B "$LIB/release.py" verify
trap - EXIT
flock -u 9

echo "Baseline kuruldu ve test edildi. Onay zamanlayicisi HENUZ etkin degil."
echo "Canli uygulama surumu ve veritabani semasi degismedi."
