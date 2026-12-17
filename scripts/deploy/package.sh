#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

SHA="${GITHUB_SHA:-$(git rev-parse HEAD)}"
[[ "$SHA" =~ ^[0-9a-f]{40}$ ]]
test "$SHA" = "$(git rev-parse HEAD)"

test -z "$(git status --porcelain)"

STAGE="$(mktemp -d)"
trap 'rm -rf -- "$STAGE"' EXIT

mkdir -p "$STAGE/backend" "$STAGE/frontend" "$STAGE/migrations"

dotnet publish backend/NeyeIhtiyacVar.Api \
  --configuration Release \
  --no-restore \
  --output "$STAGE/backend"

test -f "$STAGE/backend/NeyeIhtiyacVar.Api.dll"
test -f frontend/.next/standalone/server.js

cp -a frontend/.next/standalone/. "$STAGE/frontend/"

dotnet ef migrations script \
  --project backend/NeyeIhtiyacVar.Api \
  --configuration Release \
  --no-build \
  --idempotent \
  --no-transactions \
  --output "$STAGE/migrations/schema.sql"

dotnet ef migrations list \
  --project backend/NeyeIhtiyacVar.Api \
  --configuration Release \
  --no-build \
  --no-connect > "$STAGE/migrations/list.raw"

grep -E '^[0-9]{14}_[A-Za-z0-9_]+$' \
  "$STAGE/migrations/list.raw" \
  > "$STAGE/migrations/expected.txt"

test -s "$STAGE/migrations/expected.txt"

sort -cu "$STAGE/migrations/expected.txt"

rm -- "$STAGE/migrations/list.raw"

echo "Expected migrations: $(wc -l < "$STAGE/migrations/expected.txt")"

printf '%s\n' "$SHA" > "$STAGE/RELEASE"

# Reject sensitive files before packaging.
SENSITIVE="$(find "$STAGE" -type f \
  ! -iname '*.example' \
  ! -iname '*.example.json' \
  \( -iname '.env' \
  -o -iname '.env.*' \
  -o -iname '*.pem' \
  -o -iname '*.key' \
  -o -iname '*.pfx' \
  -o -iname '*.p12' \
  -o -iname '*.dump' \
  -o -iname '*.bak' \
  -o -iname 'appsettings*.json' \
  -o -iname 'secrets.json' \
  -o -iname 'credentials.json' \))"

if [[ -n "$SENSITIVE" ]]; then
  echo "ERROR: Sensitive files detected in release package."
  printf '%s\n' "$SENSITIVE"
  exit 1
fi

if [[ -n "$(find "$STAGE" -type d -iname 'App_Data' -print -quit)" ]]; then
  echo "ERROR: Application data detected in release package."
  exit 1
fi

echo "Release file security checks passed."

mkdir -p dist
PACKAGE="neyeihtiyacvar-${SHA}.tar.gz"

tar -C "$STAGE" -czf "dist/$PACKAGE" .

(
  cd dist
  sha256sum "$PACKAGE" > "$PACKAGE.sha256"
  sha256sum -c "$PACKAGE.sha256"
)

echo "Release package: dist/$PACKAGE"
