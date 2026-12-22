# BackendCore implementation status

Target: 0.1.0-alpha.12. Release: **HOLD — incomplete**. Checkpoint: 2026-12-21.
No Git metadata supplied; no commit identity available.

Seven projects exist: Domain, Application, Infrastructure, Security, EnterpriseApi, Worker,
and BackendCore.Tests. Generic OData is implemented as a bounded vertical slice; remaining
required capabilities are not complete.

Implemented source includes Company/Employee domain and use cases, scoped EF repositories,
local business clock, explicit transactions with atomic metadata audit, SQL Identity mappings,
live role/company permission adapter, session validation, JWT adapter, protected REST reads,
safe error handling, bounded requests, liveness/readiness, safe compression wiring, workflow
domain approval rules, SQL lease queue and Worker dispatch. These are components, not completed phases.

Actual verification:

- Early Release builds: PASS, zero warnings/errors.
- Last completed test execution: **34 passed, 0 failed, 0 skipped**.
- Tests cover domain, architecture, clock, EF model/query generation, API negative cases,
  assurance policy and approval domain rules. They do not prove SQL runtime, MFA or providers.
- Six real EF initial migration/designer/snapshot sets generated; no database applied.
- Compose configuration: PASS with Docker configuration access warnings.
- PowerShell syntax: PASS.
- Latest restore/build/test: **BLOCKED/failed NU1900** because NuGet audit feed is inaccessible.
- Latest Worker/queue, session-assurance, async audit-overload and configuration changes
  postdate successful tests and remain unverified. Identity/Security need incremental
  migrations; Jobs needs its initial migration. Existing migration sets are not final.

Full 25-phase and PRD/MFA coverage is in REQUIREMENTS-TRACEABILITY.md.
Missing implementation remains NOT_STARTED or IN_PROGRESS, not mislabeled as an external blocker.
External runtime verification is additionally blocked by unavailable Docker daemon, SQL/TLS configuration,
provider credentials, Terraform executable and cloud authorization.

Fingerprint/Face ID follow-up: added native Identity WebAuthn adapter, authenticated passkey enrollment,
SQL protected/single-use ceremonies, HMAC device credentials, opt-in/list/revoke and JWT cookie binding,
Identity v3 store mapping and browser client sample. Source tests added; none run due NU1900.
Native login/token issuance, credential management/recovery, notifications, real migrations and browser
hardware verification remain pending. Identity/Security/Audit models now require incremental migrations.
Detailed scope/configuration: docs/security/PASSKEYS-AND-DEVICES.md.

## Verification retry - 2026-12-22

Build.ps1: FAILED at locked restore NU1900. Test.ps1: FAILED at prerequisite build/restore;
no tests executed. Pinned EF tool restore: FAILED (NuGet service index unavailable).
Direct HTTPS diagnosis: Schannel SEC_E_NO_CREDENTIALS. Docker daemon unavailable.
JavaScript sample syntax check: PASS. No new migrations or SQL/browser acceptance evidence.
Source implementation status and release HOLD remain unchanged; 34 is historical evidence only.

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
