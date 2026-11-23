# 7/24 Acil Hizmetler — Aşama 1

## API
- `GET /api/provider-panel/me/emergency-declaration`: authenticated owner's declaration.
- `PUT /api/provider-panel/me/emergency-declaration`, body `{"confirmed":true}`: explicit owner confirmation; atomic upsert.
- `DELETE /api/provider-panel/me/emergency-declaration`: withdraw, preserving timestamps. Idempotent.
- `GET /api/emergency-providers?city=istanbul&district=kadikoy`: maximum 24 businesses. Optional location slugs; rejects invalid locations.

Eligibility: active, published, not moderation-terminated, unwithdrawn declaration by the current owner. The legacy Provider.EmergencyService flag is not used or updated. Confirmation is a business self-declaration, not administrator certification. Provider rows are never updated by these endpoints.

Ranking: same district (0), other districts in the same province (1), verified adjacent provinces (2), remaining Turkey (3). Missing location means Turkey; missing district starts at province. Tie-break: business name, ID. Query sorts before taking 24; no duplicate businesses. UI listens to the existing site-location event without modifying HeroSearch.

## Verified geography
Source: https://www.geoboundaries.org/api/current/gbOpen/TUR/ADM1/
Pinned geometry: https://media.githubusercontent.com/media/wmgeolab/geoBoundaries/9469f09/releaseData/gbOpen/TUR/ADM1/geoBoundaries-TUR-ADM1.geojson
Boundary ID: TUR-ADM1-25984515. 81 provinces, represented year 2021, build December 12, 2023; upstream source Open Street Map / osm-boundaries.com.
License reported by geoBoundaries: Creative Commons Attribution-ShareAlike 2.0; attribution to geoBoundaries and OpenStreetMap contributors. Review redistribution/attribution obligations before publication.
SHA-256: `01697a1722cf62db3b5f4e78ae73e7972edae52d2254ccfffa9163fc6cdbc918` (verified against upstream LFS pointer).

Reproduce with Shapely 2.1.2: `python3 tools/verify-emergency-neighbors.py /path/to/downloaded.geojson`.
All 81 geometries passed validity checks. 197 undirected pairs have exact, nonzero shared boundary length. No buffering, distance approximation, guessed pair, or point-only contact is included. Unknown slugs return no neighbors. Names are normalized with Turkish transliteration. Data is suitable for this conservative source-derived adjacency list; it does not establish that every real-world adjacency is represented or that 2021 geometry is current.

## Migration and remaining verification
Migration adds only ProviderEmergencyDeclarations and its index. ProviderId is the primary key, both foreign keys use RESTRICT. No backfill, existing-table change, or existing-row update. Snapshot and Designer included. Generated using a temporary design factory with a dummy connection to avoid Program/seed execution; factory removed afterwards. No database was contacted or migration applied.

Before enabling this feature in a separately authorized environment: inspect/apply the migration, then verify authenticated confirmation/withdrawal, inactive/unpublished exclusions, location fallback, slider navigation, and existing images end to end. Local API was deliberately not started because Program executes database seeders. Database integration and browser end-to-end verification remain pending.

## Feature file manifest
- backend/NeyeIhtiyacVar.Api/Domain/ProviderEmergencyDeclaration.cs (new model)
- backend/NeyeIhtiyacVar.Api/Infrastructure/AppDbContext.cs (model registration)
- backend/NeyeIhtiyacVar.Api/Infrastructure/EmergencyProvinceNeighbors.cs (generated verified adjacency)
- backend/NeyeIhtiyacVar.Api/Endpoints/EmergencyServiceEndpoints.cs (owner and public APIs)
- backend/NeyeIhtiyacVar.Api/Program.cs (endpoint registration only)
- backend/NeyeIhtiyacVar.Api/Migrations/20261017184949_AddProviderEmergencyDeclarations.cs
- backend/NeyeIhtiyacVar.Api/Migrations/20261017184949_AddProviderEmergencyDeclarations.Designer.cs
- backend/NeyeIhtiyacVar.Api/Migrations/AppDbContextModelSnapshot.cs
- backend/NeyeIhtiyacVar.Api.Tests/EmergencyServicesTests.cs
- frontend/src/components/site/EmergencyDeclarationControl.tsx
- frontend/src/components/site/EmergencyServicesSlider.tsx
- frontend/src/app/home-client.tsx (slider placement)
- frontend/src/app/panel/page.tsx (declaration control placement)
- tools/verify-emergency-neighbors.py
- docs/emergency-services/README.md
- docs/emergency-services/province-neighbors.json

HeroSearch and all pre-existing uncommitted files/backups are outside this change.

## Local validation results
- TypeScript: `pnpm exec tsc --noEmit --pretty false --incremental false` passed.
- Backend: `dotnet build backend/NeyeIhtiyacVar.Api --no-restore` passed, 0 warnings/errors. Final source also rebuilt successfully by the targeted test command.
- Targeted tests: `dotnet test backend/NeyeIhtiyacVar.Api.Tests --no-restore --filter FullyQualifiedName~EmergencyServicesTests` passed 4/4. Tests cover eligibility exclusions, independent schema/legacy flag preservation, additive migration operations, and symmetric verified neighbors. VSTest needed permission to open its local communication socket; no API or database startup was performed.
- ESLint for the four changed frontend files passed with 0 errors and 2 existing panel warnings.
- Full `pnpm exec eslint src`: failed with 1 existing error and 47 warnings; error at `frontend/src/components/provider/ProviderProfileView.tsx:945` (`@next/next/no-html-link-for-pages`). Left unchanged as outside scope.
- Feature-scoped `git diff --check` passed. Global diff check reports existing HeroSearch whitespace, left unchanged.
- No migration apply, business data mutation, cloud task, live connection, commit, push, deploy, backup modification, or image generation.
