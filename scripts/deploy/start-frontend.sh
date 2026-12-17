#!/usr/bin/env bash
set -euo pipefail

BASE=/opt/neyeihtiyacvar

if [[ -e "$BASE/deploy-state/migration-recovery.json" ]]; then
    echo "Migration recovery required; startup blocked" >&2
    exit 1
fi

ACTIVE="$(readlink -f "$BASE/current")"

[[ "$ACTIVE" == "$BASE/releases/"* ]]
test -d "$ACTIVE/frontend"

cd "$ACTIVE/frontend"

if [[ "$(basename "$ACTIVE")" == "legacy-baseline" ]]; then
    test -f node_modules/next/dist/bin/next
    exec /usr/bin/node node_modules/next/dist/bin/next start
fi

SHA="$(cat "$ACTIVE/RELEASE")"
[[ "$SHA" =~ ^[0-9a-f]{40}$ ]]
[[ "$(basename "$ACTIVE")" == "$SHA" ]]

test -f server.js
export HOSTNAME=127.0.0.1
export PORT=3000
export NODE_ENV=production

exec /usr/bin/node server.js
