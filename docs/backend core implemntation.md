# Backend Core Implementation

Checkpoint: 2026-12-22. Target: `0.1.0-alpha.12`. Release: **HOLD**.

This document describes the implementation currently present in the workspace. Source
availability does not establish runtime acceptance. No overall completion percentage is
assigned because the mandatory 25-phase acceptance inventory remains incomplete.

## Reading the status

- **Source implemented:** concrete code exists; runtime verification may still be pending.
- **Historically verified:** a previous check passed, before subsequent source changes.
- **Currently verified:** a check passed against the relevant current source.
- **Pending:** implementation or acceptance evidence is missing.

The latest complete successful test run was **34 passed, 0 failed, 0 skipped** on
2026-12-21. That run predates later queue/Worker, security/passkey and model-naming changes.
It is not evidence that the current complete solution passes.

## 1. Solution and architecture

Seven projects exist:

| Project | Responsibility |
|---|---|
| `src/BackendCore.Domain` | Business entities, lifecycle and approval/assurance rules |
| `src/BackendCore.Application` | Use cases, DTOs, actor/access/clock/persistence/security/job ports |
| `src/BackendCore.Infrastructure` | SQL Server/EF Core, Identity, authorization, passkey and queue adapters |
| `src/BackendCore.Security` | JWT authentication and HTTP actor/session integration |
| `hosts/BackendCore.EnterpriseApi` | REST endpoints and application composition |
| `workers/BackendCore.Worker` | Background queue dispatch and lease supervision |
| `tests/BackendCore.Tests` | Domain, architecture, model, API and security test source |

Domain uses BCL-only contracts; Application references Domain. Architecture tests exist.
SDK pinning, centralized package versions, dependency lockfiles, deterministic builds and
warnings-as-errors are configured. These foundations do not complete CI/CD or release gates.

## 2. Company and Employee

These are the only active Organization/HR business resources.

| Resource | Source implementation | Exposure and limitations |
|---|---|---|
| Company | `Code`, `Name`, optional `Description`; create/update/list/get; activate/deactivate/soft-delete/restore | REST list/detail reads exist. Business write endpoints are not registered. Company deactivation/deletion with employees is rejected pending approved consumer policy. |
| Employee | `CompanyId`, `Code`, `Name`, optional `UserId`; create/update/list and lifecycle use cases; domain user-link method | REST list by company exists. Business write/user-link endpoints are not registered. |
| Shared lifecycle | Tenant identity, active/deleted state, actor/time audit metadata, RowVersion | Restore does not automatically activate. Physical deletion through audited persistence is rejected. |
| Queries | Bounded paging/search; tenant/company scoping; soft-delete filtering | SQL runtime isolation and concurrency acceptance remain pending. |

Employee naming was standardized on 2026-12-22. Domain and DTOs use `Code`/`Name`, and JSON
uses `code`/`name`. There are no duplicate EmployeeNumber/FullName properties in the active
Employee domain/DTO. Existing physical SQL columns `EmployeeNumber`/`FullName` and the
existing index name remain explicitly mapped for compatibility. Historical migrations are
unchanged; actual EF snapshot/model-drift verification is pending.

Sources: [Company service](../src/BackendCore.Application/Organization/CompanyService.cs),
[Employee service](../src/BackendCore.Application/HumanResource/EmployeeService.cs),
[SQL mappings](../src/BackendCore.Infrastructure/Persistence/BusinessDbContext.cs).

## 3. Persistence, time and business audit

- SQL Server EF mappings include schema ownership, scoped unique indexes, RowVersion and
  restrictive company/employee relationship deletion.
- Business mutation and metadata-only audit writes share an explicit serializable transaction.
  Nested transactions are rejected; uncertain commits are not automatically retried.
- Concurrency errors and selected SQL uniqueness/relationship errors become application errors.
- Business timestamps use an explicitly configured timezone, default `Asia/Jakarta`, with
  `datetime2(3)` mappings and offset-bearing DTO timestamps. Protocol/session/lease expiry
  remains absolute.
- Module migration contexts separate ownership from the runtime business unit of work.

Six initial EF migration sets exist: Identity, Authorization, Security, Organization,
HumanResource and Audit. None has been applied or verified against SQL in this work.
Identity/Security/Audit need incremental migrations; Jobs needs an initial migration.
Employee CLR renaming also needs generated model/snapshot review. Ten-module migration
ownership acceptance, rollback/concurrency SQL tests, seeding and backup/restore remain pending.

## 4. Identity, authorization and session assurance

Source includes native Identity models/mappings, live tenant-scoped role/permission and
company-grant lookup, JWT validation, current actor/session ports and an authoritative session
snapshot. Validation checks session/account status, policy/assurance and bound-device
credentials where applicable. Domain assurance-policy tests exist.

This is not a complete identity product. Native account lifecycle, anonymous login/token
issuance, refresh/recovery/bootstrap, administrative permission commands and navigation
management remain unfinished. The standalone custom TOTP helper is unwired and does not
satisfy the required supported Identity TOTP enrollment/replay lifecycle. Complete email OTP,
SMS OTP, recovery codes, factor replacement and notification flows remain pending.

## 5. Passkeys and explicit device binding

Source implementation includes:

- Native Identity WebAuthn adapter, with protocol verification delegated to framework APIs.
- Authenticated passkey enrollment and operation-bound device registration/revocation.
- Protected, expiring, single-use SQL ceremony state scoped to the actor/session/operation.
- Explicit device consent, opaque cookie credential, scoped digest storage, device list/revoke
  and JWT device-cookie checks.
- Identity v3 mapping, native credential authority opt-in, metadata-only security audit and
  shared transaction handling with live permission rechecks.
- Browser client sample and tests for device scope, settings, permissions, freshness and models.

Native routes require explicit Native mode and approved RP/origin/key/certificate configuration.
Face ID, Touch ID and Windows Hello are authenticator capabilities; the backend stores no raw
biometrics and cannot identify whether verification used a biometric or a PIN.

Full adapter compilation, new tests, real migrations, SQL replay/rollback/concurrency and
hardware/browser verification remain pending. Anonymous native login/token issuance,
passkey credential listing/removal/recovery and durable security notifications are unfinished.

Details: [Passkeys and devices](security/PASSKEYS-AND-DEVICES.md).

## 6. REST and host protections

The following routes are present in source. Route presence does not establish a successful
authenticated end-to-end execution.

| Method | Route | Availability |
|---|---|---|
| GET | `/health`, `/health/live` | Liveness |
| GET | `/ready`, `/health/ready` | Readiness checks |
| GET | `/api/v1/system/info` | Version information |
| GET | `/api/v1/companies/` | Requires configured SQL/authentication; service access checks |
| GET | `/api/v1/companies/{id}` | Company detail with RowVersion ETag |
| GET | `/api/v1/companies/{companyId}/employees` | Company-scoped employee list |
| POST | `/api/v1/security/passkeys/enrollment/options`, `/complete` | Authenticated native enrollment; `/complete` shares the enrollment prefix |
| GET | `/api/v1/security/devices` | Authenticated native device listing |
| POST | `/api/v1/security/devices/registration/options`, `/complete` | Native registration; `/complete` shares the registration prefix |
| POST | `/api/v1/security/devices/{id}/revocation/options` | Native revocation challenge |
| POST | `/api/v1/security/devices/revocation/complete` | Native revocation completion |

Host protections include ProblemDetails/error handling, server-generated correlation IDs,
JSON console logging, security headers, HTTPS/HSTS wiring, request body limits, rate limiting,
timeouts and configurable safe-endpoint Brotli/Gzip compression. Compression.cs now validates
options at startup and checks endpoint classification at first response write. Unknown/excluded
endpoints, errors, cookie-setting responses, downloads, non-JSON/encoded content and HTTPS
without explicit opt-in are excluded. New compression tests are source only, not executed.

Business writes remain unregistered until encrypted-request and operation-bound step-up
requirements are fulfilled. JWE, OData, complete OpenAPI/validation/idempotency and compression
negotiation/exclusion/performance acceptance remain pending.

Source: [API composition](../hosts/BackendCore.EnterpriseApi/Program.cs) and
[native endpoints](../hosts/BackendCore.EnterpriseApi/PasskeyEndpoints.cs).

## 7. Workflow

Domain code implements version-pinned sequential approval stages, All/Any/Quorum rules,
eligible approvers, submitter/approver separation, duplicate-decision prevention, decision
history, cancellation and separate approval/business-execution states. Five domain tests
passed at the historical checkpoint.

Workflow persistence, command endpoints, dynamic routing, delegation, SLA handling and
transactional outbox integration are not complete. Domain approval does not execute a real
business transaction by itself.

Source: [Workflow domain](../src/BackendCore.Domain/Workflow/WorkflowInstance.cs).

## 8. Durable queue and Worker

Source includes a SQL queue model/adapter, atomic claim, renewable leases, lease fencing,
bounded retries and Completed/Retry/DeadLetter/Review outcomes. Worker creates execution
scopes, selects registered handlers, supervises lease renewal and requests cancellation on
lease loss. Missing/invalid handler contracts are rejected; no external success is fabricated.

Latest queue/Worker code is not fully built/tested. Jobs migration, real consumer handlers,
transactional inbox/outbox, SQL crash/replay/lease tests and receipt reconciliation remain
pending. Provider delivery and actual notifications are not implemented end to end.

Sources: [SQL queue](../src/BackendCore.Infrastructure/Jobs/SqlJobQueue.cs),
[Worker](../workers/BackendCore.Worker/Worker.cs).

## 9. Local tooling and deployment assets

Build/Test/Start/Stop/Verify PowerShell scripts, API/Worker Dockerfiles and Compose configuration
exist. Compose configuration and PowerShell syntax passed at prior checkpoints. The startup
path expects pre-provisioned dependencies; fresh bootstrap/migration/seeding is incomplete.

No Docker image build or container startup was verified. Docker daemon is currently unavailable.
AWS/Azure Terraform, deployment manager, observability stack, CI security scans, SBOM, private
packaging and production verification remain unfinished. No deployment or paid provisioning occurred.

## 10. Complete SDLC coverage

The lifecycle below is required in full. Existing documentation or a configured gate is not
proof that its acceptance checks passed.

| SDLC activity | Actual implementation/status | Remaining acceptance |
|---|---|---|
| Requirements | Canonical alpha.12 requirements, PRD/MFA inventories and traceability exist | Link every mandatory requirement to final implementation and executed evidence |
| Architecture/design | Inward project references, ports, schema boundaries and architecture test source exist | Complete remaining modules and verify the final dependency graph |
| Implementation | Concrete business/security/queue components described in this document | Complete missing lifecycle, integration and deployment capabilities |
| Dependency control | SDK/package pins, lockfiles, warnings-as-errors, explicit all-dependency audit settings and Verify-Security.ps1 source | Restore trusted audit connectivity and obtain passing current dependency checks |
| Secure review | Security invariants are documented; negative test source exists | Complete threat-model/review evidence, secret scanning, SAST/SCA and remediation tracking |
| Automated testing | Domain/model/API/assurance tests historically ran; newer regression/security tests exist | Run current suite and add application transaction, SQL, provider and end-to-end acceptance |
| Database delivery | Six generated initial migration sets; module ownership contexts | Current migrations, drift checks, SQL review, upgrade/rollback and backup/restore evidence |
| Build/release | Build/Test scripts and deterministic build settings exist | Passing current build, hosted CI, artifact provenance, SBOM, packaging and release approval |
| Deployment | Dockerfiles/Compose and local scripts exist | Fresh startup, immutable image digests, provider IaC, approved deployment and rollback checks |
| Operations | JSON logs, health endpoints, metadata audit and Worker error paths exist | OTel stack, alerts, incident response, retention and production operational verification |
| Handoff | Handoff, plan, status, traceability and verification ledgers maintained | Keep records aligned with executed checks and post-test source changes |

No automated security scanner, hosted CI, SBOM or production deployment success is claimed.

## 11. Authentication, authorization and security coverage

| Capability | Actual status | Missing work/evidence |
|---|---|---|
| JWT bearer authentication | Validation adapter exists: issuer, audience, signature, lifetime, HTTPS metadata and RS256 allowlist | Current full build and configured issuer interoperability |
| Actor identity | Verified tenant/user identifiers are resolved from an authoritative session rather than trusted token actor claims | SQL/session integration and cross-tenant runtime tests |
| Session assurance | Session validation and assurance policy source; historical policy tests | Full issuance/refresh enforcement and current SQL revocation/race verification |
| Native identity | GUID Identity models, native credential opt-in and schema v3 mapping | Provisioning, activation/deactivation, password lifecycle, bootstrap and recovery |
| Native login/token issuance | Not complete | Anonymous native login, restricted challenge sessions, approved token issuance and refresh lifecycle |
| External IdP | JWT authority/audience integration and explicit credential-authority separation | Approved provider configuration, trusted assurance mapping and end-to-end interoperability |
| Authorization | Live role/permission and tenant/company grant adapters; application access checks | Admin lifecycle, self-grant controls, navigation and permission-revocation concurrency evidence |
| Passkey/WebAuthn | Authenticated enrollment and operation assertions in source; framework verification | Current build/tests, actual migrations, browser matrix and complete credential lifecycle |
| Device trust | Explicit-consent registration/list/revoke, scoped cookie credential and session binding in source | SQL atomicity/replay, theft/revocation and replica tests; notifications |
| Sensitive business writes | Public write endpoints remain unregistered | Approved JWE, live resource scope and operation-bound step-up before exposure |
| Request/transport protections | HTTPS/HSTS wiring, limits, timeouts, security headers and rate limiter | Configured runtime and complete negative/integration testing |
| Key protection | Native passkey settings require protected key ring/certificate and separate device digest key | Provisioned environment, rotation/recovery and multi-replica verification |
| Audit/redaction | Atomic business metadata audit and native security-event source; safe error/log wiring | SQL append-only grants, tamper/retention policy, telemetry and redaction acceptance |
| Security verification | Focused test source and dependency auditing configuration exist | Current build/tests, scanners, SQL/browser checks and documented remediation evidence |

Authentication proves the session/actor; authorization still checks live permissions and scope.
Device binding does not replace a strong factor or privileged operation-bound step-up.

## 12. Mandatory MFA coverage

| Requirement | Actual status | Completion still required |
|---|---|---|
| MFA-01 TOTP | Required native lifecycle not implemented; custom standalone helper is unwired | Supported Identity enrollment/confirmation, protected secret and atomic replay protection |
| MFA-02 Email OTP | Not implemented end to end | Verified destination, expiring single-use challenge, resend/attempt controls and real configurable delivery adapter |
| MFA-03 SMS OTP | Not implemented end to end | Provider adapter, protected challenge, quotas, destination safeguards and bounded delivery |
| MFA-04 Recovery codes | Not implemented end to end | Protected high-entropy generation, atomic consumption, regeneration and restricted recovery session |
| MFA-05 Enrollment lifecycle | Passkey enrollment subset exists; general factor lifecycle incomplete | Recent-auth confirmation, replacement/revocation, approved recovery and security notifications |
| MFA-06 Enforcement | Domain assurance rules and session enforcement source exist | Complete policy configuration/precedence and login/refresh issuance gates; SQL integration evidence |
| MFA-07 Trusted devices | Concrete explicit-consent/passkey-bound device source and new tests | Current migration/build/tests, runtime expiry/revocation/theft and durable notifications |

Email/SMS are lower-assurance fallback channels and do not establish phishing resistance.
External IdPs remain authoritative for their own factors. Actual delivery and authenticator
hardware testing have not been performed. No factor/provider success is fabricated.

## 13. All 25 implementation phases

All mandatory phases remain in scope. IN_PROGRESS indicates partial source or evidence;
it does not mean accepted or release-ready. The requirement-by-requirement ledger remains
[Requirements traceability](../REQUIREMENTS-TRACEABILITY.md).

| Phase | Area | Actual status | Main remaining work |
|---|---|---|---|
| 01 | Inspection/traceability | IN_PROGRESS | Final requirement/evidence reconciliation; workspace has no Git metadata |
| 02 | Clean Architecture | IN_PROGRESS | Complete final module/composition coverage and architecture verification |
| 03 | Domain/shared entities | IN_PROGRESS | Company/Employee foundation exists; final invariant/acceptance coverage |
| 04 | SQL/EF foundation | IN_PROGRESS | Complete ten-schema ownership, FKs, drift and SQL runtime validation |
| 05 | Repositories/services/transactions | IN_PROGRESS | Receipts, reconciliation, outbox/inbox and rollback/concurrency tests |
| 06 | Identity/token lifecycle | IN_PROGRESS | Native account/login/issuance/refresh/recovery/bootstrap |
| 07 | MFA | IN_PROGRESS | All seven complete capabilities and enforcement acceptance |
| 08 | Passkey/step-up/IdP | IN_PROGRESS | Native lifecycle, approved integrations, migrations and browser/SQL evidence |
| 09 | Authorization/navigation | IN_PROGRESS | Administration, menu/grant lifecycle and concurrency controls |
| 10 | Company/Employee | IN_PROGRESS | Validated protected writes, user-link command and SQL CRUD verification |
| 11 | REST/OData/OpenAPI | IN_PROGRESS | OData, OpenAPI, full validation and idempotency |
| 12 | Security/JWE/compression | IN_PROGRESS | JWE, key lifecycle, sensitive-command step-up and compression acceptance |
| 13 | Logging/audit/OTel | IN_PROGRESS | Full security audit, instrumentation and operational evidence |
| 14 | Workflow | IN_PROGRESS | Persistence, routing/delegation/SLA, commands and outbox |
| 15 | Durable queue/Worker | IN_PROGRESS | Jobs migration, real handlers, inbox/outbox and crash/lease tests |
| 16 | Notifications/settings/integrations | NOT_STARTED | Configurable adapters, templates/settings and protected delivery processing |
| 17 | Migrations/seeding/database checks | IN_PROGRESS | Current migrations, seeding, fresh/upgrade SQL and backup/restore |
| 18 | Docker | IN_PROGRESS | Actual image build/startup, trusted SQL TLS and fresh environment acceptance |
| 19 | Observability stack | NOT_STARTED | Collector/storage/dashboards/alerts and verification |
| 20 | AWS Terraform | NOT_STARTED | Infrastructure code and validation; live provisioning requires approval |
| 21 | Azure Terraform | NOT_STARTED | Infrastructure code and validation; live provisioning requires approval |
| 22 | Deployment manager | NOT_STARTED | Provider selection, plan-first execution and rollback tooling |
| 23 | Testing/security verification | IN_PROGRESS | Current suite, SQL/browser/provider tests and scanners |
| 24 | CI/CD/SSDLC/packaging | IN_PROGRESS | Hosted gates, SBOM, private artifacts and governance |
| 25 | Startup/stabilization | IN_PROGRESS | Fresh bootstrap/seeding/startup and final acceptance |

Missing code is an implementation gap, even when credentials or runtime access also prevent
live acceptance. Environment blockers do not convert an unfinished capability into completed work.

## 14. Current evidence and next work

| Check | Latest recorded result | What it establishes |
|---|---|---|
| Domain/Application Release build after naming change | PASS, 0 warnings/errors, 2026-12-22 | Current inward projects compile |
| Complete solution tests | Historical 34 passed, 2026-12-21 | Earlier source subset only |
| `scripts/Build.ps1` | FAILED at locked restore, NU1900, 2026-12-22 | Full current build not verified |
| `scripts/Test.ps1` | FAILED at prerequisite restore, 2026-12-22 | No new tests executed |
| Pinned EF tool restore | FAILED loading NuGet index | Required CLI recovery pending |
| Direct NuGet HTTPS | FAILED; curl Schannel SEC_E_NO_CREDENTIALS | Environment TLS/access blocker |
| Browser sample `node --check` | PASS, 2026-12-22 | JavaScript syntax only |
| SQL runtime / actual browser authenticators | NOT RUN | No SQL/hardware acceptance |

Next: recover trusted NuGet/TLS access; build and run current tests; generate and inspect actual
incremental/Jobs migrations; verify isolated SQL transaction/replay/concurrency behavior; verify
actual browser authenticators and credential lifecycle. A running local SQL Express service
has been observed, but its disposable-test ownership/configuration has not been established
and no connection was opened. No production or existing application database was changed.

For authoritative requirement coverage and execution details, see
[Requirements traceability](../REQUIREMENTS-TRACEABILITY.md),
[Verification evidence](../VERIFICATION-EVIDENCE.md) and [Handoff](../HANDOFF.md).

This document-only update does not add build/test/runtime evidence.

Subsequent implementation checkpoint (2026-12-22): Company/Employee write commands now
recheck live authorization inside their transaction callback. BusinessServiceTests exercises
permission revocation before mutation, company isolation/lifecycle, cancellation and error
propagation using controlled ports. This does not prove SQL rollback or eliminate revocation
races across independent authorization and business connections. Those SQL tests remain pending.
Verify-Migrations.ps1 now includes Jobs in drift checks; it still requires a successful build
and pinned EF tool. Verify-Security.ps1 is a dependency gate, not a complete security scan suite.

LocalDB follow-up (2026-12-22): the user authorized `(localdb)\MSSQLLocalDB` / `BackendCore`.
Registry access and trusted encrypted SQL preflight failed in the executing process; no database
was created or migrated. Verify-LocalDb.ps1 adds Inspect/Plan/ApplyAndTest with SQL review/hash
checks and no failed/skipped-test acceptance. Three transactional persistence test cases were
added but remain uncompiled/unexecuted. Ordinary unit runs without explicit LocalDB configuration
report them as skipped; this is not SQL acceptance. See [LocalDB verification](LOCALDB-VERIFICATION.md).
