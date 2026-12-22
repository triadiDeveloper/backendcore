# BackendCore execution handoff — current checkpoint 2026-12-21

Target 0.1.0-alpha.12; release HOLD. No Git repository metadata in supplied workspace.
Canonical requirements: `.agents/skills/backendcore-ssdlc/`.

Initial checkpoint: 02–05 foundation and Company/Employee vertical slice.
Implemented this session: SDK pin, centralized package versions, deterministic builds/locks,
domain lifecycle entities, bounded query/actor/access/transaction ports, Company/Employee services,
SQL mappings, scoped repositories, explicit serializable transactions and atomic business audit.
No database migration applied; no production or external messaging action.

## Resume point

1. Restore trusted access to `https://api.nuget.org/v3/index.json` and vulnerability data.
   Do not disable audit or downgrade NU1900/NU1903. Last locked restore fails NU1900.
2. Run `scripts/Build.ps1`, fix actual compiler diagnostics in latest source, then `scripts/Test.ps1`.
3. Restore pinned EF CLI 10.0.16. Initial migrations were generated using installed 10.0.15,
   with its older-tool warning retained in evidence.
4. Generate incremental Identity/Security assurance migrations and initial JobsDbContext migration
   from actual compiled models. Inspect module ownership, FKs, SQL and model drift.
5. Add application authorization/transaction tests and disposable SQL tests before acceptance.
6. Continue native Identity lifecycle, supported Identity TOTP/enrollment/replay, all MFA capabilities,
   passkey/operation-bound step-up and JWE. Do not expose sensitive writes without required controls.
7. Continue OData, navigation, workflow persistence/use cases, outbox/inbox, registered job handlers,
   notifications, telemetry, all three deployments and remaining 25-phase acceptance inventory.

## Last actual verification

- Release builds succeeded before queue/Worker and later assurance changes, 0 warnings/errors.
- Last completed test suite: 34 passed / 0 failed / 0 skipped.
- Initial 22-test run had one Windows EventLog access failure. Host now explicitly uses JSON console
  logging; rerun 22/22 passed, then 34/34 passed with assurance/workflow tests.
- A High vulnerability in transitive Microsoft.Bcl.Cryptography 10.0.2 was found by restore;
  central transitive pin to 10.0.16 fixed that failure. Latest audit availability now blocks.
- Six initial EF migration/designer/snapshot sets generated: Identity, Authorization, Security,
  Organization, HumanResource and Audit. No database connection opened or migrations applied.
- Compose config validation passed; daemon unavailable. No image build/container startup.
- PowerShell parser passed. Formatting initially failed; whitespace fixer ran; subsequent full
  final format verification passed with workspace loading warnings. This does not replace build/test evidence.

## Architecture and current source

- Seven projects: Domain, Application, Infrastructure, Security, EnterpriseApi, Worker, BackendCore.Tests.
- Domain/Application depend inward only; Infrastructure owns SQL/Identity; Security implements JWT/HTTP actor.
- Company and Employee remain the only active business modules. Tenant and company checked independently.
- Runtime BusinessDbContext spans business mutation/audit; migration contexts own one schema each.
- Business timestamps use local datetime2(3); JWT/session/lease instants remain absolute.
- REST reads use application services. Writes are not registered until encrypted request and operation-bound
  step-up protections exist. Restricted/stale/disabled/inadequate-assurance sessions fail closed.
- Queue uses atomic SQL claim, lease fencing, bounded retries and review for uncertain non-replay-safe outcomes.
- No handler reports external success by default. Consumers must register actual handlers with inbox deduplication.

Modified areas: build/package configuration, solution/project graph and lockfiles; Domain/Common,
Organization, HumanResource, Security and Workflow; Application/Common, Organization, HumanResource,
Security and Jobs; Infrastructure time/persistence/Identity/authorization/security/jobs and migrations;
new Security adapter; API composition; Worker; tests; Docker assets; scripts and ledgers.

## Known gaps and risks

Queue/Worker and post-test changes are not yet compiled because audit gate blocks build.
Latest Identity/Security model differs from initial snapshots. SQL FK completeness, runtime isolation,
permission-revocation races, concurrency, rollback, lease/crash behavior and receipt reconciliation need SQL tests.
Identity EF mappings alone are not account lifecycle, native login, factor protection or passkey implementation.
The original standalone custom TOTP utility remains unwired and does not satisfy approved MFA-01.
Workflow domain rules do not imply persistence, routing/delegation/SLA/outbox completion.
Compression lacks negotiation/exclusion integration coverage and measured performance evidence.
Startup script supports pre-provisioned dependencies; bootstrap/migration/seeding automation,
trusted SQL CA installation, worker health and fresh one-command startup remain incomplete.
Docker image tags need immutable digests. Terraform, provider adapters, CI/security scans,
SBOM, private packaging, governance and production verification are unfinished.

No production access, paid provisioning, actual email/SMS, database mutation, publication or deployment performed.
Read PLANS.md, REQUIREMENTS-TRACEABILITY.md and VERIFICATION-EVIDENCE.md before resuming.

## Latest user priority — fingerprint and Face ID

Concrete source added under Application/Security/Passkeys.cs and Infrastructure/Security/:
DeviceFingerprint, NativePasskeyOperations, NativePasskeyRegistration, NativePasskeySettings, PasskeyModel.
Security JWT validation checks device cookies for bound sessions and stores an authoritative
ICurrentSession snapshot. Identity explicitly selects schema v3; native credential ownership remains
opt-in (`NativeCredentialsEnabled`), never inferred from external identities.
Audit context owns Audit.SecurityEvents; Security excludes that table from its migration ownership.

Enterprise API maps authenticated ceremonies only under explicit `Identity:Mode=Native` with approved
key/certificate/RP/origin configuration. Enrollment requires fresh strong assurance; device registration
and revocation verify an operation-bound passkey assertion. Cookie credentials are HttpOnly/Secure and
never returned in JSON; no biometrics, browser fingerprints or raw user-agent/IP are stored.
Native protocol verification is delegated to IPasskeyHandler. Shared serializable transactions cover
Identity/Authorization/Security and metadata audit writes, including live permission rechecks.

Browser sample: samples/passkeys/client.mjs. Configuration/routes/remaining work:
docs/security/PASSKEYS-AND-DEVICES.md. No hardware Face ID, Touch ID or Windows Hello test executed.
Face ID cannot be distinguished from PIN by this backend; no modality claim is made.

New tests: DeviceFingerprintTests, PasskeyServiceTests, PasskeyModelTests, NativePasskeySettingsTests.
Full restore/build/test retried, still failed NU1900; new tests not executed and no new pass count claimed.
Formatting and JavaScript syntax checked separately; these do not prove C# compilation or runtime.
Targeted Domain/Application build subsequently passed with 0 warnings/errors; native outer adapters,
API and new tests remain blocked by NU1900. No old test binaries were reused as evidence.

Next after trusted NuGet audit recovery: build/fix diagnostics, run tests, generate actual incremental
Identity/Security/Audit migrations, verify scoped session/device FKs and shared transaction
failure/concurrency on disposable SQL, then browser matrix and credential lifecycle/recovery.
Native anonymous login/token issuance, passkey listing/removal/recovery and security notifications remain open.

## Resume attempt - 2026-12-22

User authorized steps 1-4: trusted NuGet audit recovery, Build/Test, actual model migrations,
and disposable SQL/browser verification. Build.ps1 and Test.ps1 both failed during locked
restore with NU1900; no tests executed. Direct HTTPS failed; curl Schannel reported
SEC_E_NO_CREDENTIALS. Pinned dotnet tool restore also failed to load the NuGet service index.
No audit gate or certificate validation was weakened. PowerShell 7 launcher was inaccessible.
Docker daemon is unavailable. A local SQLEXPRESS service is running, but its ownership,
TLS and disposable-test configuration are unverified; no SQL connection was opened.
No migrations generated/applied and no browser/hardware verification performed.
Node syntax check for samples/passkeys/client.mjs passed; this is not runtime evidence.
Next: restore trusted HTTPS access in an environment with usable Windows TLS credentials,
rerun Build.ps1/Test.ps1 and pinned EF restore, then scaffold/review migrations and run
isolated SQL/browser acceptance. Release HOLD; last historical test pass remains 34.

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
