# Requirements traceability

Canonical scope: `.agents/skills/backendcore-ssdlc/IMPLEMENTATION-PROMPT.md`, PRD.md,
SKILL.md active BC12-00..08, MFA-REQUIREMENTS.md and IMPLEMENTATION-ADDENDUM.md.
All mandatory requirements remain in scope. IN_PROGRESS is not acceptance.

| Phase | Requirement | Status | Sources / pending acceptance |
|---|---|---|---|
| 01 | Inspection, traceability, dependencies | IN_PROGRESS | Six existing projects inspected; canonical docs read; no Git metadata |
| 02 | Clean Architecture | IN_PROGRESS | Existing inward project references; architecture enforcement tests pending |
| 03 | Domain/shared entities | IN_PROGRESS | Domain/Common, Organization/Company, HumanResource/Employee; invariant tests pending |
| 04 | SQL/EF foundation | IN_PROGRESS | Infrastructure/Persistence; only three schemas mapped; ten independent ownership contexts pending |
| 05 | Repository/service/transactions | IN_PROGRESS | ScopedRepository, CompanyService, EmployeeService, TransactionManager; live access rechecked inside write commands; BusinessServiceTests added, unexecuted; shared authorization transaction/SQL race, receipts/outbox/reconciliation pending |
| 06 | Identity/token lifecycle | IN_PROGRESS | IdentityDbContext, ApplicationUser/Role; SQL session validator and JWT adapter; native lifecycle/issuance/refresh/recovery pending |
| 07 | MFA-01..07 | IN_PROGRESS | Domain AssurancePolicy and tests; session enforcement integration unverified; supported factor enrollment/providers/devices pending |
| 08 | Passkey/step-up/IdP | IN_PROGRESS | NativePasskeyOperations delegates attestation/assertion to Identity, SQL single-use protected challenge and authenticated enrollment/device APIs; build, migrations, browser and native login/lifecycle pending |
| 09 | Authorization/navigation | IN_PROGRESS | SqlAccessControl reads live tenant-scoped roles/permissions and company grants; admin commands/navigation pending |
| 10 | Company/Employee | IN_PROGRESS | Domain, DTO, services and persistence; presentation, validation and SQL verification pending |
| 11 | REST/OData/OpenAPI | IN_PROGRESS | Protected REST reads, bounded requests, ProblemDetails and correlation; API tests passed at earlier checkpoint; OData/OpenAPI/idempotency pending |
| 12 | Security/JWE/compression | IN_PROGRESS | JWT/session validation, HTTPS, rate limit; Compression.cs adds validated configuration and first-write classification/exclusions; CompressionTests added, unexecuted; JWE/step-up, proxy and benchmark evidence pending |
| 13 | Logging/audit/OTel | IN_PROGRESS | Atomic metadata-only BusinessAudit in SaveChanges; telemetry/security audit pending |
| 14 | Workflow | IN_PROGRESS | Domain version-pinned sequential stages, All/Any/Quorum and immutable decisions, segregation; 5 domain tests passed; persistence/routing/SLA/delegation/outbox pending |
| 15 | Durable queue/worker | IN_PROGRESS | JobsDbContext, SqlJobQueue and Worker dispatch source; new source build blocked NU1900; migrations, handlers, inbox/outbox, SQL/lease/crash verification pending |
| 16 | Notifications/settings/integration | NOT_STARTED | Provider adapters and protected payload processing pending |
| 17 | Migrations/seeding/DB verification | IN_PROGRESS | Six actual EF initial sets generated via CLI; latest Identity/Security model needs incremental migrations, Jobs initial pending; no SQL applied |
| 18 | Docker | IN_PROGRESS | Restore-aware pinned-version Dockerfiles, SQL persistence/loopback, HTTPS profiles/config mounts; Compose config passed, daemon unavailable, trusted SQL CA bootstrap pending |
| 19 | Observability stack | NOT_STARTED | Collector, storage, dashboards and alerts pending |
| 20 | AWS Terraform | NOT_STARTED | Implementation pending; paid provisioning requires separate approval |
| 21 | Azure Terraform | NOT_STARTED | Implementation pending; paid provisioning requires separate approval |
| 22 | Deployment manager | NOT_STARTED | Plan-first scripts pending |
| 23 | Testing/security verification | IN_PROGRESS | Last successful run 34 passed/0 failed/0 skipped; latest full restore/build/tests blocked NU1900; SQL/providers/scanners pending |
| 24 | CI/CD/SSDLC/packaging | IN_PROGRESS | SDK/package pins/locks, explicit full dependency audit settings, Verify-Security.ps1 dependency gate source; successful scan, SAST/secrets/SBOM/hosted CI/packaging pending |
| 25 | Startup/stabilization | IN_PROGRESS | Build/Test/Start/Stop/Verify scripts; syntax checked; pre-provisioned path only, fresh bootstrap/seeding/full startup pending |

PRD requirement acceptance remains incomplete until linked runtime and automated evidence exists.
External credentials are unavailable; do not equate unavailable live provider evidence with
an implementation blocker for local adapters or tests.

## PRD acceptance inventory

All rows remain IN_PROGRESS or NOT_STARTED as indicated below; none imply full acceptance.
Actual command/evidence ledger is VERIFICATION-EVIDENCE.md; latest-source limitations apply to every row.

| ID | Status | Source / verified subset / next task |
|---|---|---|
| PRD-01 | IN_PROGRESS | Inward graph and architecture tests passed; OData project/composition and full slice acceptance pending |
| PRD-02 | IN_PROGRESS | Domain/Common, ScopedRepository, services, audited transactions; SQL uniqueness/concurrency/restore/rollback pending |
| PRD-03 | IN_PROGRESS | Company/Employee domain, mapping, DTO/services and REST reads; validation library, safe writes, user-link command and SQL FKs/CRUD pending |
| PRD-04 | IN_PROGRESS | Identity schema/session/JWT infrastructure; account lifecycle/native login/refresh/recovery/bootstrap/passkey pending |
| PRD-05 | IN_PROGRESS | Live SqlAccessControl; assignment/admin/self-grant protections and navigation lifecycle pending |
| PRD-06 | IN_PROGRESS | API version path, bounds, timeouts, errors, correlation; OData/OpenAPI/FluentValidation/idempotency pending |
| PRD-07 | IN_PROGRESS | JWT, HTTPS, headers, limits, session checks; JWE/key rotation/step-up/field protection/device lifecycle pending |
| PRD-08 | IN_PROGRESS | BusinessClock tests passed, datetime2(3) model checked; SQL precision/runtime round-trip pending |
| PRD-09 | IN_PROGRESS | ASP.NET providers and safe endpoint metadata wiring; options, negotiation/exclusion tests and benchmarks pending |
| PRD-10 | IN_PROGRESS | Explicit serializable transaction and same-SaveChanges audit; receipts/reconciliation/retry/outbox/inbox and SQL failures pending |
| PRD-11 | IN_PROGRESS | Workflow domain rules tested; persistence, publish/commands, dynamic routing/delegation/SLA and outbox pending |
| PRD-12 | IN_PROGRESS | SQL queue/lease/Worker source unverified; durable history recovery/inbox/handlers/SQL crash tests pending |
| PRD-13 | NOT_STARTED | Notification/settings/templates/provider implementations pending; credentials block live verification only |
| PRD-14 | IN_PROGRESS | JSON console metadata, business audit, health checks; Serilog/OTel/security audit/alerts/incidents/retention pending |
| PRD-15 | IN_PROGRESS | Six generated sets; latest model drift known; ten ownership contexts, seeder/scripts/bundles/SQL/backup/restore pending |
| PRD-16 | IN_PROGRESS | Compose config passed; actual images, trusted TLS/SQL provisioning and persistent runtime verification pending |
| PRD-17 | IN_PROGRESS | SDK/package pins/locks, architecture/domain/API tests; CI/scanners/SBOM/IIS/NuGet/governance pending |
| PRD-18 | IN_PROGRESS | Assurance policy/domain tests only; full MFA acceptance below remains pending |
| PRD-19 | NOT_STARTED | AWS/Azure Terraform and manager absent; cloud credentials/approval block live deployment, not implementation |

## MFA acceptance inventory

| ID | Status | Evidence / remaining work |
|---|---|---|
| MFA-01 | NOT_STARTED | Existing custom standalone TOTP vector passes but is unwired and not approved Identity lifecycle; replace with supported Identity verification/protected stores/replay protection |
| MFA-02 | NOT_STARTED | Verified email challenges, atomic keyed-digest store, delivery/resend/limits/provider adapter pending |
| MFA-03 | NOT_STARTED | SMS challenge/provider/quotas/destination safeguards pending |
| MFA-04 | NOT_STARTED | Protected high-entropy recovery generation/atomic use/restricted sessions/re-enrollment pending |
| MFA-05 | NOT_STARTED | Recent-auth enrollment, confirmation/replacement/revocation, notifications/session revocation pending |
| MFA-06 | IN_PROGRESS | AssurancePolicy tests passed; latest SQL session enforcement source unverified; tenant/role/user/risk/operation configuration and token issuance gate pending |
| MFA-07 | IN_PROGRESS | DeviceFingerprint, BoundDevice, operation-bound native assertion, Secure/HttpOnly cookie, list/revoke/session fencing and tests added; migration/runtime/provider notifications and verification pending |

Environment blockers: NuGet audit feed unavailable (latest required build/test), EF tool restore TLS,
Docker daemon unavailable, SQL/trusted certificates not configured, Terraform absent, external provider
credentials and cloud provisioning authorization unavailable. No mandatory requirement was dropped.

## Fingerprint / Face ID follow-up

| ID | Status | Sources / acceptance |
|---|---|---|
| SEC-FP-01 (alpha.7, PRD-07/18) | IN_PROGRESS | Infrastructure/Security/DeviceFingerprint.cs, PasskeyModel.cs, NativePasskeyOperations.cs; HMAC scope, explicit opt-in, JWT cookie binding and device revoke; DeviceFingerprintTests/PasskeyServiceTests; unverified |
| SEC-PK-01 (alpha.8, PRD-04/07/18) | IN_PROGRESS | NativePasskeyRegistration/Settings/Operations, Application/Security/Passkeys.cs, API/PasskeyEndpoints.cs, samples/passkeys/client.mjs; framework UV-required enrollment/assertions, RP/origin, protected single-use SQL ceremony; unverified |

Face ID/Touch ID/Windows Hello are authenticator capabilities; no raw biometric persistence or
specific-biometric proof claim. Native routes require explicit credential authority, protected key ring,
dedicated certificate/HMAC key, approved account and permissions. Native login/token issuance,
credential listing/removal/recovery and durable notifications are still open, not completed by these APIs.
Identity, Security and Audit require actual incremental migrations after successful build.
See docs/security/PASSKEYS-AND-DEVICES.md. No new tests passed while NU1900 blocks execution.

## Acceptance retry - 2026-12-22

Phases 08/15/17/23 and SEC-FP-01/SEC-PK-01 remain IN_PROGRESS.
Required Build.ps1 and Test.ps1 failed during locked restore NU1900, before test execution.
Pinned EF restore failed; migration generation remains gated by successful latest-source build.
Docker unavailable; local SQLEXPRESS service existence does not establish disposable SQL readiness.
No database access or real authenticator verification occurred. No acceptance status promoted.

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

## Traceability gate retry — 2026-12-22

- `scripts/Build.ps1`: **FAILED before build** at locked restore with `NU1004`; the test lock file is inconsistent with the changed `BackendCore.EnterpriseApi` project dependencies.
- `scripts/Test.ps1`: **FAILED before test execution** for the same `NU1004` locked-restore condition.
- The targeted Enterprise API Release build remains independently passed earlier in this increment, but it does not replace the repository-wide locked gate.
- No requirement was promoted to accepted; release remains **HOLD** until the lock file is regenerated through the approved restore/security-audit workflow and full build/test rerun.
