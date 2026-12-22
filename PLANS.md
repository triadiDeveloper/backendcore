# Execution plan — alpha.12

Release: HOLD. Scope: all 25 phases in the canonical implementation prompt.
Resume existing implementation; do not regenerate working modules.

1. Inspect source and requirement documents; create traceability before implementation.
2. Enforce reproducible builds and inward dependencies.
3. Implement Company/Employee domain, actor/clock/query ports and lifecycle invariants.
4. Implement SQL persistence, isolation, atomic audit and concurrency.
5. Implement scoped services and transactions; verify each vertical slice.
6. Continue Identity, MFA, authorization and presentation in dependency order.
7. Continue workflow, jobs, providers, migrations, deployment and mandatory verification.

Checkpoint: initial inspection complete. Existing workspace has six projects, no Git metadata,
no migrations, no database configuration, no functional business endpoints.
SDK 10.0.403 exists. All existing source files inspected. Canonical requirements reside in
`.agents/skills/backendcore-ssdlc/`. Historical skill content is subordinate to active alpha.12.
Root AGENTS.md, HANDOFF.md and REQUIREMENTS-TRACEABILITY.md were absent at inspection.

Decisions: preserve project names; Domain BCL only; Application Domain only; no custom OTP
algorithm in authentication; business clocks use explicit configured timezone; security instants stay absolute.
No production access, paid provisioning, actual notifications or database mutation authorized.

## Latest checkpoint

Foundation now spans seven projects. Last successful test run: 34 passed, no failures/skips.
Six real module initial migrations exist. Latest queue/Worker and session assurance changes
are unverified: NuGet audit feed access fails NU1900, including locked restore; gate remains fatal.
Docker daemon unavailable. Compose configuration and PowerShell syntax passed.

Exact next action: restore trusted NuGet audit connectivity, execute `scripts/Build.ps1`, fix latest
compiler errors if any, run `scripts/Test.ps1`, then generate real assurance/Jobs migrations.
Read HANDOFF.md for gaps and source ownership. Do not accept phases based on source alone.

Priority follow-up: native Passkey/WebAuthn and explicit device fingerprint binding now have concrete
application/adapter/API/browser source and new tests. Full build/test remains blocked NU1900.
After build recovery, generate Identity v3/native ownership, Security ceremony/device and Audit.SecurityEvents
migrations, run SQL replay/rollback/scope tests, then verify actual browser authenticators.
Native login/refresh, passkey management/recovery and notifications remain unfinished.

## Retry checkpoint - 2026-12-22

Steps 1-4 attempted within available environment. Build/Test stopped at locked restore NU1900;
pinned EF restore failed. Direct NuGet HTTPS fails (Schannel SEC_E_NO_CREDENTIALS).
Docker unavailable; existing SQLEXPRESS not established as an isolated test instance.
Migration generation and SQL/browser acceptance remain pending, with no database access.
Restore trusted TLS/NuGet connectivity before repeating build and dependent work.

## Model naming standardization - 2026-12-22

User requires Code/Name without duplicate EmployeeNumber/FullName fields. Employee domain,
application DTOs/services and repository queries now use Code/Name, consistent with Company.
Employee JSON contract changes to code/name. Existing SQL column/index names are preserved
through explicit EF mappings; historical generated migrations are untouched. Owning snapshots
need real EF regeneration/model-drift verification after full build recovery, not manual edits.
Domain and persistence regression assertions updated. Targeted Domain/Application Release build
passed with zero warnings/errors. Full Build.ps1 failed locked restore NU1900; new test assertions
and Infrastructure remain unverified. No database changes. Release HOLD.

## Traceability execution checkpoint - 2026-12-22

User requested completion of all traceability requirements. No requirement was dropped or
promoted to complete without acceptance. Changes in this increment:

- CompanyService/EmployeeService recheck live access inside write transaction callbacks.
  This reduces a pre-transaction permission-revocation window; independent authorization
  connections still require shared-transaction/race verification. No write endpoint exposed.
- New BusinessServiceTests uses controlled application ports for denial before persistence,
  revocation before mutation, cross-company denial, inactive-company creation, restore/lifecycle,
  transaction failure propagation, cancellation and standardized Employee JSON naming.
  These fakes do not establish SQL rollback or concurrency correctness.
- New Compression.cs adds reusable registration/middleware, validated options, Brotli/Gzip
  selection and response-time safe classification. Sensitive/unknown endpoints, errors,
  cookie-setting/download/encoded/non-JSON responses and HTTPS without opt-in are excluded.
  CompressionTests adds negotiation/round-trip/exclusion/configuration test source.
- Explicit NuGetAudit=true, mode=all, level=low; no audit gate weakened.
- New scripts/Verify-Security.ps1 builds current source before dependency scanning, rejects
  scan errors/warnings/findings and can save a JSON dependency report. It is not SAST,
  secret scanning, SBOM, hosted CI or a complete security acceptance suite.
- Verify-Migrations.ps1 now includes Jobs alongside the six existing contexts.

Actual checks: targeted Domain/Application Release build PASS, zero warnings/errors;
PowerShell parser PASS for Build/Test/Verify-Migrations/Verify-Security; API configuration
JSON parsed. Build.ps1 and Test.ps1 failed during locked restore NU1900, before tests.
Verify-Security.ps1 also failed at prerequisite locked restore; no vulnerability report or
successful scan was produced. Targeted dotnet format whitespace exited 0 with workspace
loading warnings; no compilation claim. No C# test run, SQL access, migration generation,
provider delivery, browser/hardware acceptance or deployment occurred in this increment.

Next: obtain trusted NuGet/TLS and disposable SQL configuration, rerun full build/tests and
pinned EF restore, then generate/review current migrations and verify the new source. Native
auth/MFA lifecycle, JWE, OData, workflow persistence, inbox/outbox, providers, observability,
AWS/Azure, CI/scanners/packaging and the other outstanding rows remain implementation gaps.
Release HOLD. The historical 34-test pass is not evidence for this increment.

## Approved LocalDB Code First/test attempt - 2026-12-22

User explicitly selected (localdb)\MSSQLLocalDB, database BackendCore, integrated Windows
authentication, Encrypt=True, TrustServerCertificate=False, Pooling=False and MARS=False
for local Code First and feature testing. This authorization does not cover destructive
reset/drop, production databases, cloud actions or real notifications.

Actual outcomes:
- SqlLocalDB info MSSQLLocalDB reported inaccessible instance registry configuration.
- sqlcmd read-only master/database/encryption preflight with -E -N failed: client encryption
  unavailable and Schannel 'No credentials are available in the security package'.
- No SQL query completed, no existing data inspected and no database created or migrated.
- Build.ps1 and subsequent Test.ps1 failed at locked restore NU1900; no tests executed.
- Verify-LocalDb.ps1 -Action Inspect failed at encrypted SQL preflight. Repeated failure-path
  check confirmed process connection environment variables restored to their original values.
- PowerShell parser for the new script PASS. Targeted test whitespace formatting exited 0
  with workspace loading warnings; this is not compilation or test evidence.

New source:
- scripts/Verify-LocalDb.ps1: read-only Inspect, build/drift-checked SQL Plan, then explicitly
  selected ApplyAndTest. Prior SQL export/hash matching and destructive-SQL rejection precede
  EF updates. Target is fixed to the approved LocalDB/database; TLS checks stay enabled.
  All available automated tests run with explicit LocalDB configuration and unique TRX output;
  failed/skipped tests or missing LocalDbPersistenceTests fail the local gate. Not runtime verified.
- LocalDbPersistenceTests.cs: three synthetic transactional tests for business/audit rollback,
  tenant/inactive-company filtering and stale RowVersion/audit behavior. No cleanup DELETE or
  database reset. Source not compiled/executed. Ordinary unit runs without explicit LocalDB
  connection report these new cases skipped; such a run is not SQL acceptance.
- docs/LOCALDB-VERIFICATION.md and implementation inventory updated with workflow/boundaries.

Resume in a Windows process with access to the user's LocalDB registry/instance, trusted SQL
TLS and NuGet HTTPS. First Inspect, then successful build, real missing migrations and SQL
review, Plan, and ApplyAndTest. Existing modules may commit separately during a future apply;
inspect histories after failures. Current-source compilation, SQL/provider/hardware acceptance
and all remaining implementation gaps stay open. No requirement promoted to complete; HOLD.

## Explicit migration generation retry - 2026-12-22

User requested migration generation first; database application is not part of this retry.
- scripts/Build.ps1: exit 1 at locked restore NU1900; latest Infrastructure not compiled.
- dotnet tool restore: exit 1, official NuGet service index unavailable; pinned EF 10.0.16 unavailable.
- dotnet ef migrations add InitialJobs --context JobsDbContext --project src/BackendCore.Infrastructure --configuration Release --output-dir Migrations/Jobs:
  exit 1, requires dotnet tool restore; no migration generated.
No old binaries/tool version substituted, no manual migration fabricated, no audit disabled,
and no SQL connection/database changes. Existing six migration sets remain unchanged.
Next prerequisite remains working trusted NuGet HTTPS, pinned EF restore and successful current
build; then generate/review Jobs and incremental module migrations. Release HOLD.
