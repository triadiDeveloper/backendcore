# PRD — BackendCore v0.1.0-alpha.12

**Status:** Draft for implementation approval · 21 December 2026  
**Baseline:** SKILL.md (alpha.12 Clean Architecture), alpha.11 consolidated source  
**Release:** HOLD until verification · Product owner / engineering / security approvers: TBD

## 1. Product vision
Reusable enterprise backend foundation for Triadi and MSA, independently deployed and configured. Reduce duplicated infrastructure code without sharing databases, credentials, tenants or consumer business rules. Deliver working C# implementations, not scaffolding alone.

## 2. Users and outcomes
| Persona | Outcome |
|---|---|
| Consumer developer | Integrate reusable REST/OData, repositories, identity and workflow through documented contracts |
| Tenant administrator | Manage authorized users, roles, permissions, company access and navigation |
| Business operator | Manage Company and Employee and submit/approve authorized workflow requests |
| Operations/security | Observe health, audit, alerts, retries and recover failures without exposing secrets |
| Release engineer | Reproduce builds, migrations and deployment with auditable evidence |

## 3. Scope and architecture
.NET 10, EF Core 10, SQL Server, ASP.NET Core Identity, REST/OData, Clean Architecture and modular monolith; separately supervised Worker. Domain has BCL-only dependencies; Application depends on Domain; Infrastructure and Security implement inward ports; Presentation and Worker compose adapters. Existing BackendCore.Data can remain Infrastructure; migrate incrementally, preserve public contracts and SQL mappings. No direct DbContext access from controllers, no EF/OData IQueryable in Application contracts. Generic CRUD only for simple authorized resources; dedicated use cases for lifecycle and workflow.

```mermaid
flowchart TD
 API[REST / OData] --> APP[Application use cases and ports]
 WORKER[Worker] --> APP
 SEC[Security adapters] --> APP
 INFRA[Infrastructure adapters] --> APP
 APP --> DOMAIN[Domain]
 INFRA --> DOMAIN
 INFRA --> SQL[(SQL Server)]
```

| Schema | Active ownership |
|---|---|
| Identity | User, Role, native Identity stores and passkey references |
| Authorization | Tenant, permission, role assignment, company grants |
| Navigation | Menu and role menu |
| Organization | Company only |
| HumanResource | Employee only |
| Security | Session, fingerprint, request receipts, alerts/incidents |
| Infrastructure | Transactions, durable jobs, inbox and related receipts |
| Log | Application, request, integration logs |
| Audit | Business and security audit |
| Workflow | Versioned definitions, instances, stages, tasks, history, outbox |

Legacy `bc` and existing deferred tables are preserved. No new OrganizationUnit, Position, JobGrade, Employment, Assignment, EmployeePersonalDetail, Payroll, Attendance, Leave, Overtime or Reimbursement. No destructive cleanup. Redis/cache abstraction, localization, feature flags, webhooks, consumer SDK, MediatR, event sourcing and microservices are optional, not release requirements.

## 4. Functional requirements and acceptance
All rows mandatory unless explicitly deferred; IDs map to SKILL.md BC12-00 through BC12-06 and historical SSDLC. Acceptance is evidence-based, not inferred from source presence.

| ID | Requirement | Acceptance evidence |
|---|---|---|
| PRD-01 | Clean Architecture, DI, validated options, domain/application ports | Architecture tests reject forbidden references/cycles; Company vertical slice works without direct EF in Application |
| PRD-02 | BaseEntity/AuditableEntity, scoped generic repository/service, safe DTO, global filters, soft delete/restore, RowVersion | Duplicate, stale version, restore conflict, tenant/company isolation and rollback tests |
| PRD-03 | Company and Employee only; optional authorized user link, composite tenant/company FK | Authorized CRUD, unique code/employee number, inactive company denial, no implicit cascade, audit tests |
| PRD-04 | Identity login/logout/refresh/revoke, recovery, lockout, lifecycle, passkey enrollment/recovery, secure admin bootstrap | Real trusted IdP or native owner contract, no default password, session revocation, negative authorization tests |
| PRD-05 | Live role/permission and company grant administration, navigation management | Cross-tenant, self-grant, excessive privilege, menu visibility versus API permission tests |
| PRD-06 | REST/OData contracts, ProblemDetails, validation, versioning, OpenAPI, bounded queries, correlation, cancellation, timeout, idempotency | Contract tests preserve OData envelope, safe EDM, bounded SQL queries and duplicate request handling |
| PRD-07 | JWT/JWE, rotation, replay, explicit device token fingerprint, passkey step-up, masking, classification, rate limits, CORS, headers, request limits, secrets | Negative security tests; no plaintext fallback or raw biometrics; trusted provider owns credential verification |
| PRD-08 | Local business DateTime Asia/Jakarta, datetime2(3), centralized clock, DateOnly | Non-WIB host, midnight, explicit +07:00 API offset, migration review; technical expiry/lease/protocol instants unchanged |
| PRD-09 | Brotli primary, Gzip fallback, safe JSON/OData compression | Negotiation q-values, Vary, round-trip, HTTPS default deny, sensitive/JWE exclusion, no double compression; measured benchmark |
| PRD-10 | Atomic transaction, rollback, bounded retry, uncertain commit reconciliation, outbox/inbox | Confirmed rollback retry only; audit/outbox atomicity, duplicate receipt and uncertain outcome tests |
| PRD-11 | Versioned multi-stage workflow, sequential/parallel/quorum, routing, delegation, SLA, segregation of duties | Pinned version, authorized decisions, concurrency, immutable history; approval not business completion; no auto human approval |
| PRD-12 | Dedicated worker, durable SQL queue, scheduled jobs, leases, retry/jitter, DLQ, history, graceful shutdown | Crash recovery, lease loss, duplicate handling, bounded retries, unknown external outcome reconciliation |
| PRD-13 | Notifications, email templates, application settings, integration adapters | Scoped typed settings, no secrets in settings, safe template substitution, provider receipt and idempotency, timeout/redaction tests |
| PRD-14 | Structured logs, bounded redacted request/response, business/security audit, integration log, alert/incident lifecycle, retention, OpenTelemetry | Correlation, metrics/traces, health/readiness, audit outage independent signal, approved retention/legal hold |
| PRD-15 | EF Code First, actual migrations/designers/snapshots, independent context history, seed, backup/restore | Build then EF CLI, reviewed scripts/bundles, fresh SQL and upgrade tests, no drift, deferred tables preserved |
| PRD-16 | Docker Compose development environment | SQL health, explicit migration, TLS and secrets provisioning, API/worker smoke tests, persistent volume restart, no production credentials |
| PRD-17 | Unit/integration/architecture/performance/security tests, CI/CD, IIS, private NuGet and SSDLC | All 25 historical controls and release gates, real build/test/scans, SBOM, pinned dependencies, release approval and rollback |

## 5. Data and API invariants
Company and Employee use existing physical mappings, GUID IDs, audit fields, IsActive/IsDeleted and RowVersion. Company code unique per tenant among nondeleted records; employee number unique per tenant/company among nondeleted records. User link optional, explicitly authorized; no inference from email/name. Preserve `/odata/Companies` and `/odata/Employees`. Live scope checks supplement filters. Audit fields server-owned. No implicit company cascade. Business timestamps WIB, API ISO 8601 offset; technical token, replay and lease timestamps absolute. Existing UTC data requires reviewed conversion, not blanket +7 hours.

## 6. Nonfunctional and security requirements
Fail closed for unknown authorization/provider/classification; no dummy production success. HTTPS required; compression safe allowlist only, no JWE or secret-bearing responses. No request decompression by default. Bound payloads, queries, retries, concurrency and timeouts. Keep secrets out of repository, logs and images. Use separate SQL deployment/runtime/admin/audit/worker principals as required. Availability, throughput, p95 latency, RPO/RTO and retention targets require owner approval and measured baseline; do not invent SLA numbers. Preserve existing SSDLC controls in SKILL.md.

## 7. Local development and deployment
Compose starts SQL Server by default on loopback, persistent named volume, health check. API and Worker are opt-in profiles, build from repository root using separate Dockerfiles. Provision reviewed image tags/digests, dev TLS trust, trusted IdP, certificate/key store, restricted SQL principals and migration before enabling hosts. Existing alpha.11 Enterprise API uses LocalMachine certificate store; Linux container certificate adapter is a prerequisite, not a bypass. Worker demo is synthetic only; use separate _Demo database or reviewed gateway with _Dev/_CI. No startup migration. Docker is development only; IIS production deployment remains separate and release-gated. See DOCKER-README.md.

## 8. Implementation milestones
| Milestone | Exit gate |
|---|---|
| M0 Baseline | Inspect repository, build, inventory actual gaps, record dependency graph |
| M1 Foundation | Domain/Application ports, Company then Employee vertical slices, local clock, scoped persistence, incremental migrations |
| M2 Identity/API | Identity, authorization, navigation, REST/OData, compression and negative tests |
| M3 Reliability | Workflow, transactions, audit, queue, worker, notifications/settings, failure recovery |
| M4 Operations | Docker, SQL fresh/upgrade, telemetry, backup/restore, performance and security tests |
| M5 Release | CI gates, IIS, NuGet, SBOM, rollback, approvals; release HOLD until evidence |

## 9. Evidence and definition of done
Maintain PRD, AGENTS, RULES, HANDOFF, FLOWCHART and evidence ledger. For each PRD ID record source paths, test names, command/output, owner, blocker and status NOT_STARTED/IMPLEMENTED/VERIFIED/BLOCKED/DEFERRED. All statuses initially unverified for alpha.12; historical alpha.11 evidence is not proof. No fabricated migration, tests, provider success or security bypass. Complete implementable work incrementally; stop for destructive operations or missing authoritative policy. Product owner must approve scope changes, external provider ownership, production data migration and release.


# Mandatory scope extension — PRD-18 Complete MFA / PRD-19 Deployment portability

## BC12-07 — Complete MFA and account assurance (mandatory active scope)

All seven capabilities below must have concrete implementations and tests. Email/SMS adapters are mandatory capabilities but disabled by default; live delivery requires approved provider configuration. They are lower-assurance fallback channels, not phishing-resistant MFA; email must not satisfy high-assurance policy and SMS must not satisfy privileged or sensitive-operation policy. External IdP owns its factors; validate trusted issuer-specific assurance, freshness and session binding, never infer MFA from a device or arbitrary claim. Native Identity uses supported framework APIs and reviewed protection stores, not custom OTP algorithms.

| ID | Capability | Acceptance criteria |
|---|---|---|
| MFA-01 | TOTP Authenticator | Microsoft/Google Authenticator compatible enrollment, protected secret, confirmation before activation, bounded clock tolerance, atomic replay prevention across replicas; reject expired/reused codes |
| MFA-02 | Email OTP | Verified destination, purpose-bound challenge, cryptographically random code, keyed digest at rest, short expiry, atomic single use, resend cooldown and delivery receipt; disabled by default |
| MFA-03 | SMS OTP | Verified phone, provider adapter, same challenge controls as email, destination-change safeguards, quotas and spend limits; disabled by default; never privileged fallback |
| MFA-04 | Recovery Codes | High-entropy single-use codes, secure digest storage, show once, atomic consumption, regeneration invalidates old set; restricted recovery session and re-enrollment before full access |
| MFA-05 | MFA Enrollment | Recent authentication and existing strong factor when available; pending/confirmed/revoked lifecycle; safe first enrollment, factor replacement, independent privileged recovery approval, notify and revoke affected sessions |
| MFA-06 | MFA Enforcement Policy | Tenant/role/user/risk/operation policy with strongest applicable requirement, administrator MFA mandatory, phishing-resistant privileged step-up, no full access/refresh token before required assurance, policy changes invalidate or re-evaluate sessions |
| MFA-07 | Trusted Device Management | Explicit opt-in after strong MFA, random opaque device credential protected at rest, scoped to tenant/user/session policy, expiry/list/revoke, secure HttpOnly cookies for browser, no fingerprint-only trust; cannot bypass privileged step-up |

### Lifecycle and boundaries
- Domain owns policy invariants; Application owns enrollment, challenge, verification, recovery, device and policy use cases; Infrastructure owns Identity persistence, provider adapters and protected key storage; Security owns assurance validation and token/session integration; REST owns explicit endpoints; Worker owns notification and expiry cleanup. No generic CRUD/OData exposure of factor secrets, challenges, codes or device credentials.
- Reuse Identity stores and existing Security session/device/challenge infrastructure after inspecting actual source. Add only necessary fields/tables in Identity or Security with tenant/actor/purpose binding, uniqueness, concurrency and reviewed EF migrations. No new schema. Native and external identity modes must not duplicate credential authority.
- Login creates restricted temporary challenge when MFA required; only successful required assurance creates full session. Bind challenge to login transaction, tenant, user, purpose and permitted method; use atomic consumption, bounded attempts, account/destination/device rate limits, generic errors, no account enumeration. Resend invalidates prior code without resetting abuse counters. Use absolute expiry instants; business audit display WIB.
- Default proposals: challenge 5 minutes, maximum 5 attempts, resend cooldown 60 seconds, trusted-device maximum 30 days (disabled by default). Policy may tighten; no user-controlled downgrade. Use supported cryptographic RNG, constant-time verification where applicable, separate protected keys and persistent key rings shared across replicas. Never log QR secrets, OTPs, recovery codes, tokens or full destinations. No raw biometric storage.
- Passkey remains mandatory; require verified user verification and trusted assurance before treating it as MFA. Sensitive commands retain operation-bound step-up. Factor reset, password reset, device revoke and account disable trigger appropriate session/refresh revocation and security notifications. Recovery cannot silently downgrade privileged policy.
- Provider ports for email and SMS must have real configurable delivery adapters and isolated development sinks; synthetic delivery is not external success. Queue only protected minimal references, never plaintext OTP in durable jobs or telemetry. Bound delivery retries by expiry and idempotency; fail closed on unavailable required provider. No actual messages without authorized configuration.
- Test enrollment confirmation, expiry, replay/concurrent consumption, brute-force limits, resend, factor replacement, recovery reuse, policy precedence, token issuance before MFA, refresh/revocation, cross-tenant isolation, device theft/revocation, provider outage, redaction and migration upgrade. Verify across multiple API replicas and Docker; cloud compatibility independently verified when authorized. Record IMPLEMENTED versus VERIFIED versus BLOCKED per MFA ID. No release claim without actual build, tests and provider evidence.

## BC12-08 — Independent deployment and observability (active scope)

Build once, deploy to any one of Docker self-hosted, AWS or Azure; all three capabilities mandatory, simultaneous deployment not required. Shared immutable API/Worker images and EF model; separate consumer/environment data, credentials and infrastructure. Docker Compose for self-hosted; Terraform for AWS ECS Fargate/RDS SQL Server/ECR/Secrets Manager/CloudWatch and Azure Container Apps/compatible Azure SQL or Managed Instance/ACR/Key Vault/Azure Monitor. Verify SQL feature compatibility before choosing Azure SQL. Use workload identity, private database networking, TLS, least privilege, protected persistent signing/data-protection keys, controlled migration principal, backup/restore, rollback and environment approval. No paid provisioning or production changes without explicit authorization. Unified Deploy.ps1 selects provider and environment, defaults to Plan, requires explicit Apply. Optional local observability profile: OTel Collector, Prometheus, Tempo, Loki, Grafana; mandatory instrumentation, sanitized logs/metrics/traces and verified health. These are implementation requirements, not existing deployment artifacts.
