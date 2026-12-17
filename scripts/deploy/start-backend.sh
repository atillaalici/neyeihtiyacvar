#!/usr/bin/env bash
set -euo pipefail

BASE=/opt/neyeihtiyacvar

if [[ -e "$BASE/deploy-state/migration-recovery.json" ]]; then
    echo "Migration recovery required; startup blocked" >&2
    exit 1
fi

ACTIVE="$(readlink -f "$BASE/current")"

[[ "$ACTIVE" == "$BASE/releases/"* ]]
test -d "$ACTIVE/backend"

if [[ "$(basename "$ACTIVE")" != "legacy-baseline" ]]; then
    SHA="$(cat "$ACTIVE/RELEASE")"
    [[ "$SHA" =~ ^[0-9a-f]{40}$ ]]
    [[ "$(basename "$ACTIVE")" == "$SHA" ]]
fi

cd "$ACTIVE/backend"

test -f NeyeIhtiyacVar.Api.dll

if [[ "$(basename "$ACTIVE")" != "legacy-baseline" ]]; then
    export PROVIDER_IMAGE_PATH="$BASE/data/provider-images"
    export USER_PROFILE_IMAGE_PATH="$BASE/data/user-profile-images"
fi

exec /usr/bin/dotnet NeyeIhtiyacVar.Api.dll
