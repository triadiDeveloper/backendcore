# Verification Evidence

## OData/controller increment — 2026-12-22

- Added `Microsoft.AspNetCore.OData` 9.7.1 and a generic bounded OData controller base.
- Added `GET /odata/companies` with authorization and allowlisted `$filter`, `$top`, `$skip` only.
- Query execution delegates to `CompanyService`; no EF `IQueryable` or `DbContext` is exposed by the controller.
- API Release build: PASS, 0 warnings/errors.
- Focused architecture/TOTP tests: PASS, 3 passed, 0 failed/skipped.

## JSON masking Swagger verification — 2026-12-22

- Added development-only `GET /api/v1/development/security/json-masking`.
- Sensitive synthetic fields (`password`, `accessToken`, nested `recoveryCode`) returned as `***MASKED***`; safe `username` remained unchanged.
- Swagger JSON returned HTTP 200 and included the masking endpoint.
- Focused masking/architecture/TOTP tests: PASS, 4 passed, 0 failed/skipped.
- API Release build rerun separately: PASS, 0 warnings/errors. API stopped after verification.

## Development payload protection Swagger verification — 2026-12-22

- Added `POST /api/v1/development/security/payload/encrypt` using ASP.NET Core Data Protection with purpose `BackendCore.Development.Payload.v1`.
- Added `POST /api/v1/development/security/payload/decrypt` for Development-only round-trip verification; invalid ciphertext returns a generic `400` response.
- Localhost verification on `http://localhost:5080`: encrypted response returned HTTP 200 and opaque ciphertext did not contain the submitted plaintext; decrypt round-trip returned the original synthetic test payload.
- API Release build: PASS, 0 warnings/errors.
- Production/cloud configuration was not changed; the endpoints are guarded by the Development environment check.

## Supplied baseline, not new session evidence

- SDK: .NET SDK 10.0.403
- `dotnet build BackendCore.slnx -c Release`: PASS, 0 warnings, 0 errors
- `dotnet test BackendCore.slnx -c Release --no-restore`: PASS, 1 passed, 0 failed
- After Worker and TOTP slice: `dotnet build BackendCore.slnx -c Release`: PASS, 0 warnings, 0 errors
- After Worker and TOTP slice: `dotnet test BackendCore.slnx -c Release --no-restore`: PASS, 2 passed, 0 failed
- Docker, EF migrations, API runtime, MFA, cloud, and security verification: NOT RUN

## Autonomous implementation session — 2026-12-21

Environment: Windows x64, PowerShell, SDK 10.0.403, ASP.NET/.NET runtime 10.0.16.
Workspace has no Git metadata. No commit SHA available. No database data accessed.

| Command / check | Actual outcome |
|---|---|
| `git status --short` | Exit 128: not a Git repository |
| `dotnet --info` | Exit 0; SDK 10.0.403 confirmed |
| `dotnet restore BackendCore.slnx` after foundation | Exit 0, six projects restored |
| `dotnet build BackendCore.slnx -c Release --no-restore` after foundation | Exit 0; 0 warnings, 0 errors |
| `dotnet test BackendCore.slnx -c Release` initial meaningful suite | Exit 0; 18 passed, 0 failed/skipped |
| `dotnet tool restore` (EF CLI 10.0.16) | Failed: SSL connection could not be established |
| Installed `dotnet-ef.exe migrations add ... --no-build` without configuration | Exit 1: Debug deps.json unavailable; no migration generated |
| Installed `dotnet-ef.exe migrations add ... --configuration Release --no-build` for Organization/HumanResource/Audit | Exit 0 each; real Migration, Designer and ModelSnapshot generated |
| Same EF command for Identity/Authorization/Security | Exit 0 each; three further real migration sets generated |
| EF tool version | 10.0.15; warning that runtime is 10.0.16; not concealed |
| Security project first restore | Failed NU1903: Microsoft.Bcl.Cryptography 10.0.2 High advisory GHSA-jhxf-6qff-p2jg |
| Restore/build after central transitive 10.0.16 pin | Exit 0; seven projects build, zero warnings/errors |
| API testing package first restore | Failed NU1109 Hosting 10.0.14 versus required 10.0.16; central pin aligned to 10.0.16 |
| Early API build | Failed CS0103 (misplaced service method), then CS1929 (group timeout fluent return type); source corrected |
| First API-inclusive test run | 21 passed, 1 failed due Windows EventLog access denied |
| Rerun after explicit JSON console logging | Exit 0; 22 passed, 0 failed/skipped |
| `dotnet test BackendCore.slnx -c Release --no-restore` after assurance/workflow tests | Exit 0; **34 passed, 0 failed, 0 skipped** |
| New queue/Worker build | Failed NU1900: NuGet vulnerability feed inaccessible |
| `dotnet restore BackendCore.slnx --force-evaluate` | Exit 1; NU1900, five package-dependent projects |
| Latest `dotnet restore BackendCore.slnx --locked-mode` | Exit 1; NU1900, no weakened audit gate |
| Latest `dotnet build BackendCore.slnx -c Release --no-restore` | Exit 1; NU1900, 5 errors; Domain/Application compiled, complete build blocked |
| Latest `dotnet test BackendCore.slnx -c Release --no-restore` | Exit 1 before tests; NU1900; not counted as another 34-test pass |
| `docker version --format '{{.Server.Version}}'` | Daemon unavailable; configuration file access warning |
| PowerShell parser on development scripts | Exit 0, no syntax errors |
| `dotnet format BackendCore.slnx --verify-no-changes --no-restore` initial | Exit 1; whitespace diagnostics |
| `dotnet format whitespace BackendCore.slnx --no-restore` | Exit 0; workspace-loading warnings |
| Subsequent full format verification | Exit 0; workspace-loading warnings; latest small edits require rerun |
| Final whitespace fix and full `dotnet format ... --verify-no-changes --no-restore` | Both exit 0; workspace-loading warnings remain; does not replace a successful build |
| Final PowerShell parser rerun after script changes | Exit 0, no syntax errors |
| `docker compose --profile api --profile worker config --quiet` | Exit 0; Docker config access warnings; generated temporary process-only bootstrap value, restored environment afterward; no service started |

Generated module artifacts are in `src/BackendCore.Infrastructure/Migrations/` (six sets, eighteen files).
No migrations were fabricated, applied, or tested on SQL. Initial Identity/Security snapshots predate
latest assurance fields; new incremental migrations are mandatory after build is restored.
JobsDbContext has source but no generated migration yet. Pending-model-change check not run.

Latest Worker/queue, session assurance integration, audited async overload, KeyPerFile configuration
and Docker/script changes postdate the 34-test pass and are **unverified**. No green final-build claim.

Not run: SQL isolation/concurrency/rollback, fresh/upgrade migrations, bootstrap/seeding, backup/restore,
Docker image builds/startup, authenticated business CRUD, actual MFA/passkey/JWE, lease/crash processing,
compression negotiation/benchmarks, OpenTelemetry stack, external providers, Terraform fmt/validate,
AWS/Azure plans/deployments, scanners, SBOM, packaging, hosted CI and release governance.

Advisory source reviewed: https://github.com/advisories/GHSA-jhxf-6qff-p2jg (fixed package 10.0.16).
No raw credentials, OTPs, tokens, connection strings or sensitive payloads recorded.

## Migration apply attempt — 2026-12-22

- `scripts/Verify-LocalDb.ps1 -Action Inspect`: **BLOCKED** during encrypted LocalDB preflight.
- LocalDB instance `MSSQLLocalDB` was running, but `sqlcmd`/ODBC reported `Encryption not supported on SQL Server`.
- `Plan` and `ApplyAndTest` were not run; no migration SQL was generated or applied.
- Certificate validation was not bypassed and no database state was changed.

## LocalDB encryption client fix — 2026-12-22

- Root cause: `Verify-LocalDb.ps1` selected ODBC 17 before installed ODBC 18; ODBC 17 rejected encrypted LocalDB.
- Updated the script to prefer `ODBC\180\Tools\Binn\SQLCMD.EXE`, with ODBC 17 as fallback.
- `scripts/Verify-LocalDb.ps1 -Action Inspect`: PASS; encrypted preflight completed and returned database metadata.
- `scripts/Verify-LocalDb.ps1 -Action Plan`: started current build/restore but did not complete within the execution window; no migration apply performed.

## Dev SQL migration apply — 2026-12-22

- Dev SQL connection was supplied process-scoped only; password was not written to repository files or logs.
- Current Release build: PASS, 0 warnings/errors; `dotnet-ef` 10.0.16 restore: PASS.
- Generated/reviewed idempotent SQL for Identity, Authorization, Security, Organization, HumanResource, Audit and Jobs; no destructive `DROP`, `TRUNCATE` or `DELETE` statements found.
- Applied successfully: Identity (including `AssuranceUpdate`), Authorization, Security (including `AssuranceUpdate`), Organization, HumanResource and Audit (including `AssuranceUpdate`).
- Jobs has no migrations in the assembly; EF reported no migrations applied and database up to date for that context.
- EF pending-model guards required incremental Identity, Security and Audit migrations; guards were not suppressed.
- Re-run `dotnet ef database update` for all seven contexts: PASS; Identity, Authorization, Security, Organization, HumanResource and Audit were already up to date. Jobs has no migration and applied none.
- Target correction: the prior update command did not pass `--connection`, so design-time fallback was used and the dev database remained empty. Re-ran all contexts with explicit dev `--connection`: Identity, Authorization, Security, Organization, HumanResource and Audit applied successfully; metadata query then confirmed the expected tables and per-schema `__EFMigrationsHistory` tables. Jobs still has no migrations.

## Fingerprint / Face ID follow-up — 2026-12-21

- Re-inspected handoff, Identity/Security/authentication source, applicable AGENTS/skill and approved
  fingerprint/passkey invariants. No Git metadata; `git status --short` still fails.
- Reviewed native .NET 10 passkey documentation and installed reference XML. Protocol signature,
  challenge, origin and UV verification delegated to IPasskeyHandler; no custom biometric verification.
- `dotnet restore BackendCore.slnx --locked-mode`: exit 1, NU1900 (five package-dependent projects).
- `dotnet build BackendCore.slnx -c Release --no-restore`: exit 1, NU1900, five errors;
  Domain/Application compiled, outer adapters/API/tests remain unverified.
- `dotnet test BackendCore.slnx -c Release --no-restore`: exit 1 before execution, NU1900.
- Whitespace fix and full format verify: exit 0 with workspace-loading warnings at checked checkpoint;
  this is not a C# build. Final formatting rerun also exited 0 with the same workspace warnings.
- `node --check samples/passkeys/client.mjs`: exit 0.
- Targeted `dotnet build src/BackendCore.Application/BackendCore.Application.csproj -c Release --no-restore`:
  exit 0, Domain/Application compile, 0 warnings/errors. This does not verify Infrastructure/Security/API.
- New C# tests for device scope/epoch/key isolation, consent, freshness, permissions/tenant mismatch,
  response bounds, RP/origin settings and Identity/SQL mappings: **not executed**, no new pass count.
- No new migrations generated while full build is blocked. Identity, Security and Audit snapshots
  are outdated relative to new native passkey/device/audit models. No database changes.
- Browser/authenticator matrix, SQL atomic replay/expiry/rollback, session-cookie theft/revoke,
  certificate/key recovery and native credential lifecycle remain NOT RUN.

Native enrollment/device operations added; anonymous native login/token issuance, full passkey lifecycle
and durable security notifications remain incomplete. See docs/security/PASSKEYS-AND-DEVICES.md.

## Authorized steps 1-4 retry - 2026-12-22

- git status --short (status review): exit 1, no Git repository metadata.
- scripts/Build.ps1: exit 1, locked restore NU1900 on five package-dependent projects.
- scripts/Test.ps1: exit 1 at prerequisite Build.ps1 locked restore, no tests executed.
- Invoke-WebRequest to https://api.nuget.org/v3/index.json: connection closed unexpectedly.
- curl.exe -I to the same official index: exit 35, Schannel AcquireCredentialsHandle
  SEC_E_NO_CREDENTIALS (0x8009030e). No certificate bypass attempted.
- dotnet nuget list source: official nuget.org and Visual Studio Offline Packages enabled.
- dotnet tool restore: exit 1, unable to load official NuGet service index; pinned EF unavailable.
- PowerShell 7 HTTPS fallback: executable launcher could not be accessed; no HTTPS check ran there.
- docker version: daemon pipe absent, Docker configuration access denied warning.
- Get-Service inventory: MSSQL$SQLEXPRESS running, default MSSQLSERVER stopped.
  No SQL connection opened; ownership/disposable database/TLS configuration not established.
- node --check samples/passkeys/client.mjs: exit 0; syntax only, not browser verification.

No new compilation/test success, migrations, database changes or hardware/browser acceptance.
No audit suppression, old binary execution or weakened TLS validation. Steps 3 and 4 remain
pending their prerequisites. Release HOLD. Historical 34-test result is not latest-source evidence.

## Model naming standardization - 2026-12-22

User requires Code/Name without duplicate EmployeeNumber/FullName fields. Employee domain,
application DTOs/services and repository queries now use Code/Name, consistent with Company.
Employee JSON contract changes to code/name. Existing SQL column/index names are preserved
through explicit EF mappings; historical generated migrations are untouched. Owning snapshots
need real EF regeneration/model-drift verification after full build recovery, not manual edits.
Domain and persistence regression assertions updated. Targeted Domain/Application Release build
passed with zero warnings/errors. Full Build.ps1 failed locked restore NU1900; new test assertions
and Infrastructure remain unverified. No database changes. Release HOLD.
Model naming follow-up: scripts/Test.ps1 also exited 1 during prerequisite locked restore NU1900; zero tests executed. No subsequent source changes.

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
