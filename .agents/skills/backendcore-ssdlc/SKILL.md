---
name: backendcore-ssdlc
description: Build, complete, review and verify BackendCore enterprise framework from alpha.1 through alpha.12 using Clean Architecture, .NET 10, EF Core, SQL Server, Identity, OData, Workflow, security and reliable background processing. Use for greenfield implementation, existing repository completion and SSDLC stabilization.
---

# Master implementation blueprint — alpha.1 to alpha.12

## Active alpha.12 implementation contract (2026-12-21)

This is the authoritative active work order. It overrides conflicting historical alpha.1–alpha.11 instructions, including UTC business storage, deferred HR resources, and old acceptance inventories. Historical sections are retained for traceability, not evidence of completion. Alpha.12 is a specification, not a released package. Complete existing code first; greenfield is permitted only when the workspace is empty. Keep Triadi and MSA separate. All selected foundation requirements below are mandatory; optional enhancements are identified separately.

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

### BC12-00 — Clean Architecture (mandatory, highest-priority architectural contract)

Use Clean Architecture with a modular monolith by default, not mandatory microservices. Dependencies point inward. This contract overrides earlier project layouts and direct EF/OData dependencies in application services; all functional requirements and security invariants remain mandatory. For greenfield use the following target projects; for existing repositories migrate incrementally, preserving public contracts, package compatibility, physical SQL mappings and migration history. Do not create duplicate implementations or rename existing projects merely for cosmetic consistency.

```text
BackendCore/
  src/
    BackendCore.Domain/          # Entities, value objects, domain rules
    BackendCore.Application/     # Use cases, DTOs, validators, ports
    BackendCore.Infrastructure/  # EF Core, Identity, persistence, adapters
    BackendCore.Security/        # Security implementation and ASP.NET integration
    BackendCore.OData/           # OData presentation adapter
  hosts/BackendCore.EnterpriseApi/ # REST presentation and composition root
  workers/BackendCore.Worker/      # Background composition root
  samples/BackendCore.SampleApi/   # Synthetic reference host
  tests/                           # Domain, Application, Architecture, integration/security tests
```

Existing BackendCore.Data may remain the persistence implementation within the Infrastructure layer; prefer reuse over a second repository/DbContext implementation. Project names are target defaults, not a mandatory rename. Organize features within layers by Identity, Authorization, Navigation, Organization, HumanResource, Security, Infrastructure, Log, Audit and Workflow. SQL schemas remain independent of CLR namespaces and layer names.

| Layer | Owns | Allowed dependencies |
|---|---|---|
| Domain | Company, Employee, workflow invariants, eligible BaseEntity/AuditableEntity, value objects, domain events | BCL only; no EF, ASP.NET, Identity, OData, SQL or provider SDK |
| Application | Use cases, commands/queries, application DTOs, validation, repository/transaction/clock/actor/authorization/audit/provider ports | Domain |
| Infrastructure | EF DbContexts/configurations, migrations, repositories, transaction implementation, Identity entities and stores, outbox/inbox, queue, notification/integration adapters | Application, Domain |
| Security adapter | JWT/JWE, trusted IdP, passkey proof, request protection, ASP.NET middleware, security policy adapters | Application, Domain; infrastructure only via explicit ports or host composition |
| Presentation | REST/OData controllers, safe EDM, HTTP DTO mapping, ProblemDetails, compression, authentication pipeline | Application; host composition may reference concrete adapters for DI |
| Worker | Job dispatch, lease supervision, graceful shutdown, scoped application use cases | Application; composition may reference concrete adapters for DI |

```mermaid
flowchart TD
    API[REST and OData Presentation] --> APP[Application Use Cases and Ports]
    WORKER[Worker Host] --> APP
    INFRA[Infrastructure Adapters] --> APP
    SEC[Security Adapters] --> APP
    APP --> DOMAIN[Domain]
    INFRA --> DOMAIN
    INFRA --> SQL[(SQL Server)]
    INFRA --> EXT[External Providers]
```

- Domain is persistence-ignorant; EF configuration and SQL data types belong to Infrastructure. RowVersion and audit metadata may be plain CLR properties where appropriate; EF-specific annotations and tracking stay outside Domain. Native Identity entities are infrastructure models, not domain base classes. Application uses identity ports; no UserManager, DbContext, HttpContext, ODataQueryOptions, provider SDK or EF IQueryable in application contracts. Actor, tenant, clock and permission abstractions live inward; implementations live outward.
- Generic repository and generic service are reusable only for simple authorized CRUD. Application owns narrow scoped query/command interfaces, bounded query specifications, paging results and cancellation. Infrastructure owns EF query execution, projections, tenant/company filters, concurrency, SQL parameterization and persistence. Do not add a redundant Unit of Work wrapper over an existing transaction manager. Business lifecycle and workflow use dedicated use cases, not generic CRUD bypasses.
- OData is a presentation adapter: validate query options and allowlisted fields/operators, translate into bounded application query specifications or use a dedicated infrastructure read adapter over authorized safe DTO projections. Keep OData/EF IQueryable inside outer adapters, never expose it through Domain/Application or unrestricted public repository APIs. Preserve existing OData contracts and server-side filtering/paging; no unbounded in-memory filtering. Controllers map requests and responses, not business rules. Authorization at transport is additional to live application-level resource checks.
- Application owns use-case transaction boundaries through a port; Infrastructure implements atomic business mutation, audit, outbox and receipts on the same supported SQL transaction. Domain events do not perform I/O. Publish external effects only after commit through durable outbox/worker. Preserve uncertain-commit reconciliation and fail-closed behavior. Do not introduce distributed transactions.
- Use constructor DI, explicit registration extensions and validated options. Hosts are composition roots; no service locator in domain/application, no circular project references, no singleton capturing scoped DbContext. Worker creates scope per job. Compression and HTTP error formatting belong to Presentation, Local DateTime policy to Application with an injected clock adapter, EF migrations to Infrastructure with design-time factories. Preserve all alpha.12 timezone, compression, security and migration rules.
- CQRS-style command/query separation is encouraged for complex use cases; MediatR, event sourcing, separate read databases and microservices are optional, not required. Use direct application services where simpler. Keep Triadi and MSA independent consumers with their own configuration, database, keys and policies.
- Implementation sequence: inspect actual project graph and baseline build; define Domain and Application contracts; move one vertical slice (Company then Employee) with characterization tests; migrate other modules incrementally; wire hosts/worker; verify EF migration ownership, no unintended schema drift, package compatibility and security regression. Preserve existing migrations and data. Update solution, project references, CI, private NuGet packaging, design-time factories, docs and VS Code tasks to actual project graph; do not hardcode old project counts. Do not delete legacy adapters before verified replacement and explicit review.
- Mandatory architecture tests: inspect assembly/project dependencies and forbidden framework references; Domain must not reference Application/Infrastructure/Presentation, Application must not reference Infrastructure/Presentation/EF/ASP.NET/OData, libraries must not reference hosts, no cycles. Test domain invariants without database, application use cases with controlled port fakes, SQL adapters against disposable SQL, API/worker integration and negative tenant/authorization tests. A folder layout alone is not Clean Architecture. Record actual dependency graph, tests, migration diff and remaining exceptions in evidence ledger. Any transitional exception must be explicit, time-bounded and resolved before claiming Clean Architecture completion.

### BC12-01 — Scope and architecture

- .NET 10, ASP.NET Core, EF Core 10, SQL Server, REST/OData, native Identity and trusted external IdP integration. Review actual package compatibility, pin reviewed SDK and dependencies; do not guess versions.
- Preserve ten module schemas: Identity, Authorization, Navigation, Organization, HumanResource, Security, Infrastructure, Log, Audit, Workflow. Preserve legacy bc where present. Organization = Company only; HumanResource = Employee only. No new Employment, Assignment, Position, JobGrade, OrganizationUnit, payroll or attendance implementation. Existing deferred data must not be dropped. Workflow approvers use authoritative user/role mappings; deferred position/supervisor resolution must deny unless an approved consumer adapter supplies it.
- Reuse BaseEntity, AuditableEntity, scoped repository/service, explicit safe DTOs, concrete opt-in controllers, RowVersion, soft delete/restore, global query filters and explicit live tenant/company checks. Query filters alone are not authorization. Server owns audit fields. No automatic cross-company access or cascading lifecycle mutations.

### BC12-02 — Configurable local DateTime (mandatory)

- Business timestamps, audit, application logs, approval history and local schedule presentation use Asia/Jakarta (WIB, +07:00) by default, not UTC business storage. Windows mapping: SE Asia Standard Time. Use a validated configuration setting Application:TimeZone, default Asia/Jakarta; never depend on OS/SQL server timezone. A database must have a stable documented business timezone; changing it requires an explicit reviewed data migration, not a runtime toggle.
- Use centralized IDateTimeProvider backed by injected TimeProvider and TimeZoneInfo. Convert the current instant to configured zone; local DateTime values have Unspecified kind. Use DateOnly / SQL date for date-only values. Business columns use datetime2(3); preserve existing audit field identifiers where compatible (CreatedAt/CreatedDate, UpdatedAt/UpdatedDate, DeletedAt as appropriate); no new Utc suffix for local business columns. Do not blindly rename existing fields or reinterpret old UTC values.
- SQL default when needed: CONVERT(datetime2(3), SYSDATETIMEOFFSET() AT TIME ZONE 'SE Asia Standard Time') for WIB deployments; generate reviewed timezone-specific defaults if configured differently. Prefer application-owned audit timestamps with a single captured value per transaction. API timestamp DTOs serialize explicit ISO 8601 offset (+07:00 for WIB); never append Z to local values. Validate input offsets and convert to business zone. UI dd/MM/yyyy HH:mm:ss, culture id-ID; do not use display format as API wire format.
- Technical exceptions: JWT/JWE expiry, replay windows, passkey challenge expiry, worker lease/timeout, retry deadlines, key validity, distributed ordering and OpenTelemetry use absolute instants (Unix time or DateTimeOffset normalized as protocol requires). Do not convert these to ambiguous local timestamps. Schedule definitions use local time and timezone; execution deadlines use absolute instants. Use monotonic elapsed time for durations.
- Existing database migration: inventory every temporal column and original semantics, back up, dry-run explicit conversion from verified original zone, preserve technical instants, check precision and boundary values, reconcile counts and audit samples, obtain approval. Never blindly add seven hours. Reject ambiguous/nonexistent local times for configurable DST zones or require explicit offset. Test fake clock, midnight/date rollover, non-WIB host, offset round-trip, SQL precision, legacy conversion and unchanged token/lease expiry.

### BC12-03 — EF Core migration and database operations (mandatory)

- Code First, Fluent API configurations, independent context/history ownership for all ten modules; shared tables excluded from duplicate migration ownership. Actual EF CLI migration, Designer and ModelSnapshot per context after successful build; no fabricated files, EnsureCreated or startup Database.Migrate. Generate incrementally in dependency order, review FK/index/precision/defaults and deferred table preservation.
- Use design-time factories and reviewed local tool manifest. Generate reviewed idempotent SQL scripts and migration bundles per context where supported. Verify pending model changes, migration history, fresh disposable SQL installation and upgrade from supported baseline. Test rollback/corrective migration and backup/restore; never apply destructive changes automatically. Separate deployment principal from runtime principal. Review scripts and approve before any shared database change. Seeder is idempotent, concurrency-safe and never creates default passwords or implicit admin grants.
- Include database health/readiness, bounded query plans, indexes, FK restrictions, filtered unique indexes, optimistic concurrency, soft delete/restore, server-owned audit and stable local business time. Record real CLI commands, migration IDs, script hashes, SQL test results and rollback plan.

### BC12-04 — JSON Brotli response compression (mandatory)

- Primary br, fallback gzip, identity when unsupported and acceptable; honor Accept-Encoding quality values, q=0 and wildcard negotiation; do not force br. Default CompressionLevel.Fastest for both. Compress eligible application/json (including OData JSON) and application/problem+json only when explicitly classified safe; no blanket XML/text/binary compression. Preserve Content-Type, correct Content-Encoding and Vary: Accept-Encoding. Do not compress already encoded content, JWE, downloads or streaming endpoints by default.
- Implement reusable AddBackendCoreCompression and host middleware integration using ASP.NET Core response compression providers and validated Options Pattern. Configuration section ResponseCompression: Enabled=true, EnableBrotli=true, EnableGzip=true, BrotliLevel=Fastest, GzipLevel=Fastest, EnableForHttps=false, ExcludeSensitiveEndpoints=true, ExcludeEncryptedPayload=true. Security exclusions are invariants, not switches that can be disabled in production. HTTPS is default transport; enable HTTPS compression only for explicitly allowlisted endpoints after threat review. Never enable HTTP transport just to obtain compression.
- Default deny for unknown classification, login/token/refresh, passkey, protected data, confidential or secret-bearing responses, and attacker-controlled reflection combined with secrets. Assess compression side channels including BREACH. Use endpoint metadata and response classification before headers/body commit; if classification is uncertain, skip compression. Error responses are not automatically safe. Configure pipeline after routing with correct middleware ordering and prove exclusions in integration tests. Do not rely on MIME type alone. Never compress JWE plaintext before encryption or ciphertext afterward; reject unsupported zip headers under existing JWE profile.
- One compression owner across API/IIS/reverse proxy; prevent proxy from re-compressing excluded endpoints. Preserve authorization and cache isolation; no shared caching of private responses. No request decompression by default; any future opt-in requires strict compressed and expanded size limits. Compression never replaces pagination, OData query limits or rate limiting.
- Integration tests: br/gzip round-trip, quality negotiation, unsupported client, q=0, Vary, content type, HTTPS default deny and safe opt-in, sensitive/error/JWE exclusion, already encoded response, proxy/IIS configuration, no double compression. Benchmark representative synthetic JSON/OData payloads for bytes, CPU, latency and concurrency; record measured results, not invented ratios.

### BC12-05 — Mandatory foundation inventory and acceptance

Each item requires actual implementation, DI/configuration where relevant, negative tests, and evidence. Existing equivalent components satisfy the requirement; do not create duplicate tables/services. Provider-dependent functions must fail closed until real integration is approved.

| Domain | Required implementation |
|---|---|
| Database | EF migrations/snapshots, seeder, backup/restore, global query filters, automatic audit, soft delete/restore, health check, configurable local DateTime |
| API | Consistent response contracts without wrapping/breaking OData or ProblemDetails, global exception handling, FluentValidation, versioning, OpenAPI, pagination/filter/sort, correlation ID, cancellation, timeout, idempotency, Brotli/gzip |
| Identity | Login/logout/refresh, revoke all sessions, password recovery/reset, lockout, activation/deactivation, role/permission and company access administration, passkey registration/recovery, secure initial admin provisioning; respect IdP ownership, do not duplicate provider credentials or token issuance |
| Security | JWT/JWE, key rotation, masking, rate limits, CORS allowlist, headers, request limits, classification, secret management, alert and incident lifecycle |
| Data | Generic repository/service/OData, transaction manager, rollback, concurrency, bounded transient retry, uncertain commit reconciliation, transactional outbox/inbox |
| Enterprise | Company, Employee, navigation administration, dynamic workflow, notification service, email templates, application settings |
| Worker | Dedicated worker, durable queue, scheduled jobs, retry/jitter, DLQ, job history, distributed lease, graceful shutdown |
| Observability | Structured logs, bounded redacted request/response logging, business/security audit, integration logs, OpenTelemetry, health/readiness, metrics/traces, retention |
| Delivery | Unit/integration/architecture/authorization/tenant isolation/performance tests, Docker development environment, IIS deployment, CI/CD, private NuGet, all existing SSDLC gates |

Application settings are typed, scoped and validated; secrets remain in approved secret store. Templates use bounded safe substitution and context-appropriate escaping, versioning and authorization; never execute arbitrary template code. Notification provider receipt must be durable and idempotent. Retention requires approved policy, legal hold and audit; no arbitrary deletion. Integration HTTP clients use managed HttpClient, allowlisted destinations, timeouts, cancellation, bounded retries only for safe/idempotent operations, correlation and redaction. Cache abstraction, localization, feature flags, webhook management and consumer SDK are optional recommendations pending explicit approval; reuse existing lease mechanism rather than introducing a redundant distributed lock. Docker Compose for disposable development is mandatory, never production credentials.

### BC12-06 — Implementation order and definition of done

1. Inspect workspace, inventory requirements/source gaps, toolchain, existing migrations and actual build; create or update PRD, AGENTS, RULES, HANDOFF, FLOWCHART and evidence ledger. No documentation-only completion.
2. Shared foundation, local time provider, entities/configuration/context, repository/service, transaction and audit; generate/test migrations incrementally.
3. Identity/authorization, Company/Employee, navigation; concrete APIs, validation, scope and lifecycle tests.
4. API foundation including Brotli/gzip, advanced security, logging/monitoring; verify negative security cases.
5. Workflow, durable queue/worker, notification/templates/settings, approved integrations; verify failure/recovery and idempotency.
6. Final migration drift and upgrade checks, disposable SQL integration, unit/architecture/performance/security tests, CI/CD, IIS, NuGet packaging and release review.

For every requirement record ID, source files, tests, actual command/output, status (NOT_STARTED/IMPLEMENTED/VERIFIED/BLOCKED/DEFERRED), owner and remaining blocker. Build every actual solution project; existing nine-project baseline is not a reason to invent missing projects in greenfield. No empty concrete methods, fake provider success, fabricated migrations, suppressed failures, security bypasses or inflated ZIP. Preserve deliberate fail-closed adapters until authoritative providers/business rules exist. Do not claim release readiness until real .NET build, C# tests, SQL migration/upgrade, provider integration, security scans and approval pass. Selected checklist items are requirements, not proof of completion. Update handoff after each checkpoint and continue with next implementable item; stop for destructive operations or missing authoritative decisions.

## Active scope override — Organization and HumanResource (2026-12-21)

This section takes precedence over all historical requirements, acceptance gates, endpoint inventories and implementation plans below wherever Organization or HumanResource scope conflicts. All other modules and security requirements remain unchanged.

| Schema | Active entity | Existing physical table |
|---|---|---|
| Organization | Company | Organization.Companies |
| HumanResource | Employee | HumanResource.Employees |

Only implement Company and Employee in these two modules for this phase. Defer OrganizationUnit, Position, JobGrade, Employment, EmployeeAssignment, EmployeePersonalDetail, reporting lines, employee mutation and separate protected personal detail services. Do not generate their new controllers, services, tables, migrations or mandatory acceptance tests in a greenfield implementation. In an existing repository preserve historical code, data and migrations; do not drop tables or delete source automatically. Review dependencies and disable deferred endpoint registration where appropriate, without weakening security. Historical references below are retained for traceability, not active work orders.

### Active data model and implementation

- Reuse existing Company fields: TenantId, Code (100), Name (250), optional Description (500), and inherited AuditableEntity fields.
- Reuse existing Employee fields: TenantId, CompanyId, EmployeeNumber (100), FullName (250), optional UserId, and inherited AuditableEntity fields. Employee need not have a login. Identity linking must be explicitly authorized, never inferred from name/email.
- Preserve existing physical names, GUID identifiers, IsDeleted, IsActive, RowVersion and audit metadata. Company code is unique per tenant among non-deleted records; employee number is unique per tenant/company among non-deleted records. Preserve existing optional UserId uniqueness rule. Validate required nonblank values.
- Employee belongs to Company through the existing composite tenant/company foreign key; restrict physical deletion. Enforce tenant isolation and live company grants. Do not expose employees of inactive/deleted companies. Company directory permissions remain explicit.
- Implement complete Entity Configuration, DbContext, DTO, validation, scoped Repository, Service, concrete OData Controller, DI, permission registration, atomic audit, concurrency and tests for these two resources. Reuse existing /odata/Companies and /odata/Employees. Generic writes remain opt-in; use dedicated authorized lifecycle commands where needed. Do not silently cascade deactivation or deletion to employees; reject unsafe company lifecycle changes until a consumer policy is approved.
- Keep independent Organization and HumanResource migration ownership. Generate actual migrations with EF CLI after successful compilation. For existing databases review migration diffs and preserve deferred tables; no destructive changes. For greenfield, only these two business tables are required in these schemas, apart from migration metadata and read-only mappings owned elsewhere.
- Acceptance: build, real migrations, authorized CRUD, invalid input, duplicate code/number, cross-tenant/company denial, inactive company denial, stale RowVersion, atomic audit rollback and safe lifecycle tests. Deferred HR tests are not required for greenfield phase acceptance; existing tests must not be silently suppressed. Record scope decisions and actual evidence in HANDOFF and PRD.
- No payroll, attendance, leave, overtime or reimbursement business rules are introduced. Triadi and MSA remain separate.



## A. Mission and execution contract

Build BackendCore as a reusable enterprise foundation, not an application-specific HRIS or a shared database. Target .NET 10, ASP.NET Core, EF Core 10, SQL Server, native Identity, OData, REST, xUnit, private NuGet, IIS and a separately supervised Worker. Triadi and MSA must each have independent configuration, database, keys, deployment and business policies. Feature freeze applies to existing approved scope; completing missing implementations is allowed. This blueprint is a target specification, not proof of implementation.

When invoked in an empty workspace, initialize solution, projects, central package management, tests and documentation. When invoked in an existing workspace, inventory source first, preserve contracts and historical documents, and implement only missing or defective behavior. Never overwrite a working implementation with a stub. Work in dependency order, compile after each increment, and maintain a requirement-to-code-to-test evidence ledger. Do not stop after scaffolding. A contract alone, abstract controller alone, empty method, fake success, or demo provider is not a completed production feature. External dependencies must have explicit contracts, fail-closed defaults, integration tests with controlled fixtures, and documented production configuration. Never invent consumer business rules.

## B. Release evolution and dependency order

| Baseline | Deliverable | Acceptance gate |
|---|---|---|
| alpha.1 | Solution, JWT, secure read OData | Authenticated scoped read and negative authorization tests |
| alpha.2 | SQL safety, rate limiting, secrets, audit | Parameterized data access, bounded requests, safe logs |
| alpha.3 | EF scoped repository, CRUD, concurrency | Atomic audit, ETag and isolation tests |
| alpha.4 | Automated security and CI | Unit/integration and approved defensive scanner evidence |
| alpha.5 | Deployment and maintenance | Reviewed configuration, SBOM, package, rollback runbook |
| alpha.6 | Data classification, masking, encryption | No sensitive leakage; key isolation and safe DTO projection |
| alpha.7 | Device token, blind index, idempotency | Scope binding, replay and duplicate command tests |
| alpha.8 | Passkey and step-up | Trusted IdP, one-time challenge, operation binding |
| alpha.9 | Enterprise modules and reusable data foundation | Native Identity, ten-schema target after Workflow, real migrations |
| alpha.10 | Workflow and approval | Immutable versions, multi-stage state transitions, atomic history |
| alpha.11 | JWE, alerts, transaction and worker reliability | Queue recovery, receipt reconciliation, provider integration |
| Stabilization | Complete existing gaps and verify | All mandatory gates pass before independent release approval |

## C. Solution and module boundaries

Historical baseline projects: BackendCore.Security, BackendCore.Data, BackendCore.OData, BackendCore.SampleApi (synthetic only), BackendCore.EnterpriseApi (composition root), BackendCore.Worker, and three existing test projects. Active target dependency rules and greenfield project layout are defined in BC12-00. Libraries must not depend on hosts. Security contracts must not depend on business modules. Keep existing project names and paths where compatible with BC12-00. Register dependencies explicitly; validate options at startup. Use scoped DbContexts and services; singleton hosted workers create scopes per execution. No shared DbContext across concurrent operations.

| PascalCase schema | Ownership and target responsibilities |
|---|---|
| Identity | Users, Roles, UserRoles, claims, logins, tokens, passkeys; native UserManager/RoleManager; activation, recovery, secure bootstrap |
| Authorization | Tenants, memberships, tenant roles, permissions, role grants, company grants; explicit live access checks |
| Navigation | Menu tree, role-menu and permission mapping, administration; visibility is not API authorization |
| Organization | Companies only (other master data deferred) |
| HumanResource | Employees only; optional authorized identity mapping (other HR data deferred) |
| Security | Device/session, step-up, replay receipts, alert rules/incidents |
| Infrastructure | Idempotency, transaction receipts, durable jobs, attempts, inbox |
| Log | Application, request, integration diagnostics; safe metadata only |
| Audit | Business and security audit, controlled read and retention |
| Workflow | Definitions, DefinitionVersions, Instances, StageInstances, Tasks, Actions, CommandReceipts, Outbox |

Names are target responsibilities; inspect actual mappings before introducing tables. Reuse existing tables, avoid duplicates. Tenant is security boundary; Company is legal/operational entity; Employee is person record; Employment is historical relationship; User is login account. Employee need not have login and User need not be employee. Optional Organization/HR modules must not be mandatory for non-HRIS consumers.

## D. Data foundation and implementation pattern

- BaseEntity: GUID Id (existing GUID v7 convention where supported), IsDelete, IsActive. AuditableEntity adds CreatedBy, CreatedDate, UpdatedBy, UpdatedDate using existing identifiers if different; configurable local business time (BC12-02), server-owned. Audit fields are row metadata, not a substitute for append-only Audit history. Native Identity and immutable ledger entities may require specialized base types.
- Central DatabaseSchemas and data-type configuration: uniqueidentifier, bit, bounded nvarchar, datetime2(3) for local business time; datetimeoffset for technical instants (BC12-02), decimal with explicit precision/scale per domain, rowversion for mutable concurrency-controlled entities. Never use float for money. Configure required/nullable fields, relationships, delete behavior, lengths, indexes and constraints explicitly. Preserve existing types unless reviewed migration is necessary.
- Generic entity configuration, scoped repository, service and OData controller: reuse existing ScopedRepository, explicit DTO mapping and validation. No raw entity exposure, unrestricted IQueryable, generic security administration or workflow state writes. Tenant/company/owner filters apply before query execution. Automatic soft delete only for eligible entities; immutable history/receipts are not generic soft-delete resources. Restore is dedicated authorized command. Filtered unique indexes must match active business uniqueness and scope; test duplicate race and restore conflict.
- For each resource implement entity/configuration, DbContext mapping, DTOs, validators, repository, service, concrete controller, DI, permission registration, audit, concurrency and tests. Dedicated commands for privileged and stateful operations. Use CancellationToken, bounded timeouts, safe ProblemDetails, no raw exceptions. Avoid unnecessary abstractions.
- EF migrations per module DbContext, independent __EFMigrationsHistory per PascalCase schema, design-time factory, controlled idempotent seed with no default passwords. Generate migrations and snapshots with actual EF CLI after build; inspect SQL and model drift; test clean install and upgrade on disposable SQL. Never run automatic production Database.Migrate, destructive migration or fabricate snapshot. Existing database transition requires reviewed mapping and backfill plan.

## E. Enterprise business lifecycle

Identity: secure initial administrator provisioning via approved operator procedure; create inactive account/role, activate/deactivate with explicit authorization, revoke sessions and grants as policy requires, reset/recover via native Identity and verified channels, prevent self-grant and unauthorized privilege expansion. External identity mapping uses trusted issuer + subject, not email alone. Role assignment, permission changes and company grants require live scoped authorization, JWE and operation-bound step-up where required, atomic audit and durable command receipts. No raw password or recovery token in logs.

Navigation: author menu hierarchy with cycle detection, ordering, active status and role/permission mapping; return only authorized tree; enforce endpoint permissions independently. Organization: company and master lifecycle, dependency validation, controlled deactivate/restore, hierarchy changes via dedicated command. HR: employee master, protected personal/bank/contact fields, employment history, effective-dated assignment and mutation, reporting line and identity mapping. Validate company/tenant consistency, date overlap, reporting cycles, historical references and concurrency. Employment overlap and termination policy require consumer confirmation; no payroll, attendance or leave rules invented. Sensitive HR changes require authorized business policy and workflow when configured.

## F. End-to-end flows

```mermaid
flowchart TD
 A[Configure tenant and company] --> B[Provision authorized operator]
 B --> C[Identity and scoped grants]
 C --> D[Organization and employee master]
 D --> E[Authenticated API request]
 E --> F[Live permission and resource scope]
 F --> G[DTO and business validation]
 G --> H[Service and scoped repository]
 H --> I[SQL transaction: data audit receipt outbox]
 I --> J[Commit]
 J --> K[Worker processes committed events]
```

```mermaid
flowchart TD
 A[Business draft and revision] --> B[Resolve published workflow version]
 B --> C[Resolve eligible approvers]
 C --> D[Pending stage]
 D --> E{Authorized decision}
 E -->|Reject| R[Rejected]
 E -->|Return| V[Revision required]
 E -->|Approve| F{Stage threshold met}
 F -->|No| D
 F -->|Yes| G{Next stage}
 G -->|Yes| C
 G -->|No| H[Final approved]
 H --> I[Atomic outbox]
 I --> J[Domain processing]
 J --> K[Business completed]
```

Workflow: immutable published version and typed conditional rules, sequential/all/any/quorum modes, authoritative facts and resource revision, named/role/position/supervisor resolver, no empty approver bypass, no self-approval, distinct votes, delegation expiry, explicit escalation and SLA. Approval history append-only with actor, assigned approver, stage, version, previous/new state, UTC and trace. RowVersion and atomic transaction protect concurrent decisions. Worker never approves on behalf of humans. Final Approved is not Business Completed. Cross-stage segregation policy and rejection/return/withdraw semantics must be explicit and tested.

```mermaid
sequenceDiagram
 participant C as Client
 participant A as API
 participant S as Service
 participant D as SQL Server
 participant W as Worker
 C->>A: Authenticated protected command
 A->>S: Validated actor and DTO
 S->>D: Begin transaction
 S->>D: Business state + audit + receipt + outbox
 alt Commit confirmed
 D-->>S: Committed
 S-->>C: Safe result
 W->>D: Claim committed event with lease
 else Failure before commit
 S->>D: Rollback
 S-->>C: Safe failure
 else Commit outcome unknown
 S->>D: Reconcile durable receipt
 S-->>C: Existing result or hold for review
 end
```

## G. Reliability and operational completion

Central transaction manager: explicit ownership, no implicit nested transactions, bounded retries only for classified transient errors after confirmed rollback, fresh context per retry, idempotency for retried commands, no blind retry of uncertain commit. Independent failure log after rollback; rollback failure and uncertain commit alert. Keep business mutation, required audit, receipt and outbox atomic in same database transaction; cross-context operations require explicitly shared connection/transaction or reviewed alternative. No distributed transaction by default.

SQL durable queue: stable event ID, scope, reference payload, priority, availability, attempt count, lease owner/token/expiry, RowVersion, history. Claim atomically, reject stale completion, recover expired leases, bound retry with jitter, dead-letter terminal or unknown external outcomes. Use transactional inbox for local effects, provider idempotency and receipt reconciliation for external effects. At-least-once delivery; never claim exactly-once external delivery. Separate worker process from IIS. Implement approved manual dead-letter reconciliation, alert acknowledgment/resolution, retention and health monitoring. Provider interfaces for email/in-app/Teams or integration gateway must have real configured adapters and durable receipts; demo adapters never count as production delivery.

Security alert engine: safe event codes, severity/threshold, deduplication scoped to relevant tenant/company or platform, durable incident and notification job, escalation and acknowledgment. Independent telemetry for database/audit outage. No raw JWE, tokens, passwords, personal data or role/permission payload in diagnostics. Operational severity is not CVSS; use the historical CVSS policy for vulnerability scoring.

## H. Implementation and verification checklist

For each requirement record ID, module, source paths, actual implementation status, test ID, command, result, evidence, owner and blocker. Use statuses Planned / Source available / Build verified / Runtime verified / Accepted; never infer later status from earlier one.

1. ST-01 inventory, restore, compile all nine projects; fix actual errors without disabling controls.
2. ST-02 unit tests, local verification, dependency audit; distinguish skipped tests from passed tests.
3. ST-03 generate ten real migration/snapshot sets and reviewed idempotent SQL.
4. ST-04 disposable SQL tests: clean install, upgrade, tenant/company isolation, filtered indexes, concurrency, rollback and audit.
5. ST-05 finish Identity lifecycle/recovery/bootstrap, entitlements, Navigation administration, Organization/HR lifecycle and protected details.
6. ST-06 verify JWT, JWE interoperability, key rotation, session/passkey, replay and log/response protection.
7. ST-07 verify sequential/parallel/quorum, conditional routing, immutable version, delegation, SLA and concurrent approval.
8. ST-08 verify transaction failure, deadlock, rollback failure, durable receipt and uncertain commit.
9. ST-09 verify worker claims, stale lease, crash recovery, retry, inbox/outbox, DLQ, alerts and independent monitoring.
10. ST-10 integrate actual consumer host, IdP, business policies, notification gateway, worker installation and configuration; separate Triadi/MSA UAT.
11. ST-11 run approved defensive security checks in authorized test environment, dependency and secret scans, CI gates, SBOM, lockfiles, SDK pin and reviewed deployment/rollback.
12. ST-12 independent release review; no publishing/deployment without explicit approval and actual evidence.

Use `dotnet restore BackendCore.sln`, `dotnet build BackendCore.sln -c Release`, `dotnet test BackendCore.sln -c Release` when SDK is available. Existing repository helper commands must be inspected before execution. Record exact output and environment. Never silently skip mandatory SQL tests. No production credentials or automatic deployment.

## I. Agent handoff and definition of done

Read AGENTS.md, PRD.md, RULES.md, HANDOFF.md, FLOWCHART.md and existing evidence if present. If absent, create them from this blueprint and maintain them as living records. At each checkpoint update HANDOFF.md with requirement IDs, changed files, decisions, actual test evidence, blockers and next task. Maintain Mermaid architecture, business flow, sequence and ERD reflecting actual implementation. Use Bahasa Indonesia in communication and English identifiers. A complete feature includes concrete source, DI, configuration, API where applicable, migration, authorization, audit, error handling and meaningful tests. A complete release additionally requires actual build, runtime, security and UAT evidence plus approval. Do not pad archive size or equate number of files with completeness.


---

# Historical SSDLC controls and detailed alpha addenda (retained from repository)

# BackendCore SSDLC

**Active phase: FEATURE FREEZE / STABILIZATION — alpha.11 — release HOLD.** Baca `AGENTS.md`, `PRD.md`, `RULES.md`, `HANDOFF.md`, `FLOWCHART.md` dan `docs/stabilization/BACKLOG.md` dari root terlebih dahulu. Addendum terakhir mengatur workflow stabilization; semua kontrol historis tetap berlaku.

## 1. Tujuan dan cara kerja

Bertindak sebagai senior software engineer, solution architect, dan technical security partner. Gunakan Bahasa Indonesia, pertahankan technical terms dan identifier dalam English. Utamakan perubahan kecil, aman, reusable, terukur, dan kompatibel dengan existing system.

1. Identifikasi project, versi, scope, environment, serta existing architecture dan security controls. Baca source code, configuration, test, dan dokumen yang relevan sebelum membuat perubahan.
2. Pertahankan project, public contract, naming convention, dan dokumen sebelumnya. Untuk perubahan kontrak atau security requirement, gunakan versioning dan change-control addendum; jangan diam-diam mengganti requirement yang sudah disetujui.
3. Petakan perubahan ke requirement, threat risk, data classification, permission, test case, dan release evidence. Jangan mengarang schema, API, dependency, atau konfigurasi consumer.
4. Implementasikan dengan native .NET security API bila memadai. Hindari custom crypto, JWT validator, atau framework yang redundant.
5. Jalankan verification yang tersedia; catat command, hasil, environment, commit/version, dan blocker. Bedakan hasil aktual dari expected result dan synthetic test.
6. Laporkan security gap, residual risk, keputusan desain, serta rekomendasi berikutnya. Jangan menyebut kontrol compliant, secure, atau production-ready hanya karena source code tersedia.

## 2. Arsitektur dan batas tanggung jawab

Baseline historis bagian ini: BackendCore `0.1.0-alpha.5`; baseline aktif: `0.1.0-alpha.11`, .NET 10, ASP.NET Core, SQL Server, EF Core, OData, JWT Bearer, xUnit, GitHub Actions, private NuGet dan IIS. Periksa versi dan kompatibilitas aktual sebelum mengubah dependency. Gunakan `Directory.Packages.props` dan `Directory.Build.props` untuk konfigurasi bersama.

| Komponen | Tanggung jawab |
|---|---|
| `BackendCore.Security` | Authentication, authorization, actor/tenant contracts, security middleware, rate limiting, secret provider, data protection, security audit, deployment guard dan metrics. |
| `BackendCore.Data` | Parameterized commands, SQL Server integration, scoped repository, transaction, RowVersion dan persistent business audit. |
| `BackendCore.OData` | Generic read/CRUD controller, explicit EDM, query limits, writable field validation, pagination dan ETag. Bergantung pada Security; tidak sebaliknya. |
| `BackendCore.SampleApi` | Demonstrasi dan pengujian dengan data sintetis; Development-only, bukan production host. |
| Test projects | Security unit/integration dan OData/SQL integration tests. |
| Consumer | Identity configuration, role/permission source, resource scope, business logic, database, secrets, key ring, hosting, telemetry storage dan data retention. |

BackendCore adalah in-process shared library, bukan identity provider, shared database, central authentication API, atau security sandbox. Triadi dan MSA adalah sistem terpisah; jangan mencampur table, credential, business rules, data, atau konfigurasi keduanya. Aplikasi consumer tetap bertanggung jawab atas keamanan implementasinya.

## 3. Phase 1 — Planning & Design (4 controls)

- [ ] **Security requirement:** tetapkan requirement ID, owner, priority, acceptance criteria, test dan evidence. Referensi: `BC-SSDLC-001`, `BC-SEC-001`–`018`; `019`–`020` adalah usulan addendum OData dan permission cache.
- [ ] **Threat modeling:** buat/update architecture, DFD, asset, actor, trust boundary, runtime dan supply chain threat. Gunakan STRIDE (Spoofing, Tampering, Repudiation, Information Disclosure, Denial of Service, Elevation of Privilege). Risk score = likelihood (1–5) × impact (1–5). Low 1–4, Medium 5–9, High 10–15, Critical 16–25. Pisahkan inherent risk, target residual, dan verified residual. Referensi: `BC-SSDLC-002`, `BC-TM-R01`–`R24`; `R25`–`R30` adalah usulan risiko tambahan.
- [ ] **Data classification:** inventaris data, owner, sensitivity, allowed access, logging, encryption, retention, dan disposal. Public / Internal / Confidential / Restricted; Unknown diperlakukan sebagai Restricted untuk disclosure/logging. Referensi: `BC-SSDLC-003`.
- [ ] **Role & permission matrix:** RBAC, permission-based, policy-based, resource-based, tenant isolation, permission resolver dan revocation. Role didefinisikan consumer; deny by default. Referensi: `BC-SSDLC-004`.

Acceptance: dokumen direview dan disetujui oleh owner/security reviewer; requirement dan risk register terhubung dengan test plan. Usulan angka risiko dan kebijakan bukan bukti verification. Gunakan NIST SSDF dan OWASP ASVS sebagai acuan; jangan mengklaim sertifikasi atau ASVS level tanpa assessment per requirement.

## 4. Phase 2 — Application Security (8 controls)

- [ ] **Authentication & token validation:** gunakan native JWT Bearer, trusted issuer/authority, audience, signature, lifetime dan subject validation. Require HTTPS metadata, approved algorithms dan signed tokens. Gunakan fallback authentication policy; anonymous endpoint harus eksplisit. Validasi rotation/revocation sesuai IdP; jangan log token. Development JWT tidak boleh aktif di UAT/PROD.
- [ ] **Data-level authorization:** validasi actor, issuer, subject, tenant membership dan permission dari sumber terpercaya. Scope query berdasarkan tenant dan resource ownership sebelum OData/pagination. Deny/fail closed saat provider unavailable. Jangan hardcode role aplikasi. Cache request-scoped bila perlu; cross-request cache off by default, dengan invalidation, versioning dan authoritative check untuk operasi berisiko tinggi.
- [ ] **SQL injection prevention:** gunakan parameterized commands, typed parameters, EF Core LINQ atau parameterized stored procedures. SQL text dan identifier harus berasal dari trusted code atau allowlist. Validasi transaction ownership, NULL, concurrency dan timeout. Gunakan least-privilege database account; jangan menjalankan operasi destruktif pada production tanpa review dan approval.
- [ ] **Input validation:** gunakan DTO, explicit writable allowlist, validation server-side, business rules, limits ukuran/depth, duplicate-field handling, safe error response, dan explicit mapping. Tolak mass assignment dan field ownership/status yang tidak disetujui.
- [ ] **Security headers & HTTPS:** enforce TLS, HSTS sesuai host, trusted forwarded headers, secure cookie/CSRF jika relevan, restricted CORS, safe exceptions dan appropriate cache/security headers. Validasi effective proxy dan IIS configuration.
- [ ] **Rate limiting:** gunakan ASP.NET Core native rate limiter, bounded partitions/queues, authenticated/anonymous/global limits. Pertimbangkan distributed/gateway limiting pada multi-instance; verifikasi 429 dan load behavior.
- [ ] **Secret management:** gunakan `ISecretProvider`, managed identity/approved vault, secret validation, environment isolation, rotation procedure, tanpa hardcoded credential. Jangan menyimpan secret dalam Git, config example, log, package atau report. Konfigurasi development bukan pengganti production vault.
- [ ] **Audit trail:** pisahkan application, security, business, dan release logs. Business mutation + audit persistence harus satu transaction ketika diperlukan; rollback jika audit insert gagal. Catat actor, tenant, action, timestamp, reference, trace dan changed-field metadata secara terkontrol. Lindungi audit storage dari perubahan tidak sah; verifikasi retention, access dan failure alerting.

### OData Generic Controller — mandatory policy

- Gunakan `SecureODataController<TReadDto, TKey>` untuk read-only dan `SecureODataCrudController<TReadDto, TKey>` hanya untuk resource write-enabled yang didaftarkan eksplisit.
- Explicit EDM registration; jangan expose database entity atau seluruh navigation property secara otomatis. Pisahkan read/write data contract; permission per operation. Consumer menyediakan scoped service/repository adapter.
- Urutan logis: authentication → actor/tenant verification → operation permission → resource scope → validated query → execute/paginate → safe response. Authorization scope wajib diterapkan di database sebelum client query dan materialization.
- Baseline query: `$select`, `$filter`, `$orderby`, `$top`, `$skip` hanya pada approved fields/options; page size 50, max top 100, max skip 1000, max node count 50, max order-by nodes 2, query length 4096. `$expand`, `$count`, `$batch`, `$apply`, `$search`, `$compute` disabled by default; opt-in hanya dengan threat review dan test, jika didukung implementasi. Jangan log raw query string.
- POST/PUT/PATCH/DELETE opt-in. Tolak protected fields, unknown fields dan duplicate JSON properties; enforce writable allowlist, business validation, server-owned tenant/owner dan transaksi. Pastikan scope tetap valid setelah mutation.
- Gunakan SQL Server `rowversion` dan HTTP strong ETag; `If-Match` wajib untuk update/delete. Missing → 428; stale → 412; malformed → 400; unauthorized resource → 404 atau kebijakan 403 konsisten. Baseline memakai Base64 rowversion pada HTTP ETag, bukan native `@odata.etag`; uji kompatibilitas client.
- Jangan menganggap tenant filter saja cukup; uji akses antar-owner dalam tenant yang sama, scope pada navigation, projection, count, pagination, metadata dan write race. Jangan membuka fitur yang belum diuji.

### Sensitive data policy

- General logging metadata-only dan allowlist: timestamp, event code, trace ID, route template, status, duration; confidential metadata hanya bila disetujui dan diminimalkan.
- Jangan log password, OTP, access/refresh token, API key, connection string, encryption key, cookie, raw claims, raw body, raw query atau raw exception. Gunakan safe projection terpisah dari DTO bisnis; jika redaction gagal jangan fallback ke raw data.
- Masking hanya untuk authorized display; credential harus dihilangkan/redacted, bukan sekadar masking. Gunakan salted adaptive password hashing, approved encryption library, isolated key ring dan rotation; JWT signed tidak berarti encrypted. Fail closed jika protection gagal.
- Retention awal (usulan, bukan kewajiban hukum): temporary diagnostics 7 hari, application log/operational backup 30 hari, security log 180 hari, business audit/release evidence 365 hari, temporary export maksimal 7 hari. Consumer menyetujui periode berdasarkan risiko dan kewajiban legal; sertakan archive/backup, legal hold dan disposal. Jangan menghapus data consumer otomatis.

Acceptance: seluruh controls memiliki implementation, configuration, positive/negative tests dan evidence aktual pada environment yang sesuai; consumer-specific scope, identity provider, vault, SQL, audit, retention dan TLS juga diuji. Source implementation saja bukan PASS.

## 5. Phase 3 — Security Testing (6 controls)

- [ ] **SAST:** CodeQL C# pada commit yang diuji; review findings dan remediation. Baseline gate memblokir finding yang dilaporkan.
- [ ] **NuGet vulnerability scanning (SCA):** direct/transitive audit; High/Critical memblokir, Moderate/Low direview; unavailable audit juga memblokir. `NU1900`, `NU1903`, `NU1904`, `NU1905` fatal pada baseline.
- [ ] **Secret scanning:** Gitleaks untuk source dan Git history; jika credential terekspos, revoke/rotate dan tangani history/evidence; tidak sekadar menghapus file.
- [ ] **DAST:** OWASP ZAP passive scan terhadap Sample API sintetis dan isolated loopback yang tersedia di baseline. Active DAST hanya pada authorized test environment melalui proses pengujian yang disetujui. Jangan menargetkan production atau pihak ketiga tanpa authorization; passive scan bukan pengganti assessment penuh. High/Medium memblokir, Low/Informational direview sesuai gate policy.
- [ ] **Security integration testing:** xUnit dan WebApplicationFactory; JWT, authorization, tenant/owner, OData limits, validation, ETag, rate limit, headers, redaction, SQL CRUD dan audit rollback. Required SQL tests tidak boleh silently skipped. Gunakan isolated test database, synthetic data dan least privilege.
- [ ] **Mandatory code review:** independent reviewer, PR checklist, real CODEOWNERS, protected main/ruleset, dismiss stale approvals, no bypass dan trusted required status check. Verifikasi external settings benar-benar aktif.

Pipeline baseline: `build-test-sca`, `sast`, `secrets`, `sql-integration`, `dast` dan aggregate `Security Gate`. Missing evidence, scanner failure, mandatory job skipped/cancelled atau test failure = gate gagal. Jangan melemahkan gate untuk meluluskan release. Review Low/Moderate findings sebelum approval. Simpan sanitized report, commit SHA, run URL, tool version, reviewer, remediation, residual risk dan artifact hashes.

## 6. Phase 4 — Deployment & Maintenance (7 controls)

- [ ] **Security quality gate:** same-commit verification, exact SDK, reviewed dependency lockfiles, locked restore, immutable action SHA dan image digest, pack tested build, SBOM dan artifact hash manifest. Publishing hanya setelah seluruh gate lulus; missing input = HOLD.
- [ ] **Environment separation:** DEV/Development, UAT/Staging, PROD/Production; isolated database, IdP, vault, credentials, key ring, app pool dan configuration. Gunakan deployment guard dan per-environment templates. DEV memakai data sintetis; SampleApi tidak boleh di-deploy ke UAT/PROD.
- [ ] **Production hardening:** IIS/ASP.NET Core Hosting Bundle, HTTPS/TLS, trusted proxy, certificate validation, dedicated app pool, ACL/least privilege, request filtering, safe errors, disabled directory browsing dan TRACE, encrypted SQL connection (`TrustServerCertificate=False` dengan sertifikat valid). Tidak ada automatic destructive migration.
- [ ] **Release approval:** protected main, independent review, GitHub UAT/PROD environments, required reviewers, prevent self-review/bypass, explicit enable switches setelah konfigurasi terverifikasi. Approval harus terikat pada exact tested artifact dan change ticket; tidak boleh mengarang approval.
- [ ] **Security monitoring:** collect `BackendCore.Security` metrics dan durable sanitized security events; alert 401/403/429/503, audit sink failures, readiness failures dan missing telemetry. Verifikasi dashboard, alert delivery, owners dan incident escalation. Hindari identifier sensitif/high-cardinality labels.
- [ ] **Patch management:** Dependabot, dependency/SDK/runtime update, severity triage, reviewed PR, full security gate dan consumer adoption tracking. Usulan SLA: Critical/actively exploited triage segera ≤24 jam, High 7 hari, Moderate 30 hari, Low 90 hari; sesuaikan dengan approval dan risiko.
- [ ] **Incident response procedure:** identification, containment, evidence preservation, eradication, recovery, post-incident review; catat impacted package versions dan consumer, revoke/rotate credentials jika diperlukan, freeze release, update threat model/test. Jaga chain of custody dan legal hold.

### Release, SBOM, rollback

- Private NuGet: `BackendCore.Security`, `BackendCore.Data`, `BackendCore.OData`; baseline GitHub Packages, source mapping `BackendCore.*` ke private registry, exact versions, least privilege dan credential di luar source. Package publishing berbeda dari deployment consumer. Jangan publish sebelum approval; jangan overwrite versi atau diam-diam mengabaikan partial publication.
- Generate CycloneDX 1.6 per-library dari resolved NuGet graph; validasi schema/completeness, package IDs, version, commit dan SHA256 manifest. SBOM baseline tidak mencakup OS/runtime/container; hash bukan signature atau provenance attestation.
- Rollback: freeze affected version, pilih last approved compatible non-vulnerable package, rebuild locked dan reverify; gunakan immutable IIS release directory dan readiness check, bukan mengganti DLL satu per satu. Uji DB schema compatibility; database restore hanya dengan DBA-approved recovery plan. Tidak ada DROP/DELETE/restore otomatis.

## 7. Release candidate checklist (12 mandatory items)

Jangan menyatakan release candidate lulus sebelum ada bukti untuk setiap item yang berlaku. N/A hanya dengan alasan dan persetujuan owner/security reviewer.

- [ ] Restore seluruh NuGet packages.
- [ ] Build seluruh solution tanpa error.
- [ ] Generate dan review seluruh dependency lockfiles (7 pada alpha.5).
- [ ] Pin SDK, GitHub Actions dan Docker images; verifikasi provenance, bukan sekadar format hash.
- [ ] Jalankan seluruh xUnit tests.
- [ ] Jalankan SQL Server integration tests tanpa required test skipped.
- [ ] Jalankan CodeQL, Gitleaks, NuGet Audit dan ZAP; remediate dan review findings.
- [ ] Verifikasi SBOM dan release artifacts.
- [ ] Konfigurasi dan verifikasi private NuGet registry.
- [ ] Uji consumer application pada UAT menggunakan exact candidate packages.
- [ ] Uji IIS deployment dan rollback.
- [ ] Independent security review dan release approval.

### Local verification (dari root repository)

```powershell
dotnet --version
dotnet --list-sdks
dotnet restore BackendCore.sln --force-evaluate
dotnet build BackendCore.sln -c Release --no-restore
dotnet test BackendCore.sln -c Release --no-build --no-restore
dotnet package list --project BackendCore.sln --vulnerable --include-transitive
```

Generate lockfiles hanya sebagai controlled update; review resolved dependencies dan commit dahulu, kemudian `dotnet restore BackendCore.sln --locked-mode` untuk reproducible build. Pastikan SDK mendukung perintah CLI tersebut dan jangan menganggap test skipped sebagai pass.

```powershell
python -m unittest discover -s scripts/security -p test_gate.py -v
python -m unittest discover -s scripts/release -p test_release.py -v
python scripts/release/release.py preflight
```

Gunakan workflow dan runbook existing untuk verification yang membutuhkan Docker/SQL Server/scanner/IIS; jangan mengarang command, version, pin, credentials, report atau hasil. Jika tool tidak tersedia, beri status NOT RUN/BLOCKED dan jelaskan langkah aman yang harus dilakukan di authorized environment.

## 8. Dokumen dan file referensi repository

Baca file berikut jika tersedia; repository aktual adalah source of truth, skill ini adalah panduan, bukan pengganti dokumen atau approval.

| File | Fungsi |
|---|---|
| `docs/SSDLC/01-Security-Requirement.md` | BC-SSDLC-001 |
| `docs/SSDLC/02-Threat-Modeling.md` | BC-SSDLC-002 |
| `docs/SSDLC/03-Data-Classification.md` | BC-SSDLC-003 |
| `docs/SSDLC/04-Role-Permission-Matrix.md` | BC-SSDLC-004, OData addendum |
| `docs/security-testing/SECURITY-TEST-PLAN.md` | BC-SSDLC-005 |
| `docs/security-testing/SECURITY-TEST-REPORT.md` | BC-SSDLC-006 |
| `docs/security-testing/CI-SECURITY-GATE.md` | Gate, review, CI configuration |
| `docs/operations/RELEASE-RUNBOOK.md` | BC-SSDLC-007 |
| `docs/operations/IIS-DEPLOYMENT.md` | BC-SSDLC-008 |
| `docs/operations/MONITORING-PATCH-INCIDENT.md` | BC-SSDLC-009 |
| `docs/implementation/DEPLOYMENT-MAINTENANCE-ALPHA5.md` | Alpha.5 review, status dan outstanding risks |
| `.github/workflows/verify.yml`, `.github/workflows/release.yml` | Verification dan release pipeline |
| `.github/CODEOWNERS`, `.github/security-ruleset.example.json`, `.github/dependabot.yml` | Governance dan patch management |
| `scripts/security/`, `scripts/release/`, `scripts/Verify.ps1` | Gate helper, release preflight dan verification |
| `deployment/config/`, `deployment/iis/`, `deployment/nuget/` | Environment, IIS, private feed templates |

## 9. Baseline snapshot — alpha.5 (bukan status live)

Sumber snapshot: `BackendCore-v0.1.0-alpha.5.zip`, security test report dan alpha.5 implementation report. Pada baseline tersebut 25/25 controls memiliki draft, source implementation atau konfigurasi: Planning & Design 4/4, Application Security 8/8, Security Testing 6/6, Deployment & Maintenance 7/7. Ini bukan 25/25 verified.

- Bukti yang tercatat di report sebelumnya: Python gate parser 4/4, release helper 6/6 (synthetic fixtures), static structure checks dan ZIP integrity PASS; release preflight memblokir publishing sebagaimana diharapkan.
- Belum ada bukti actual .NET restore/build, xUnit, SQL integration, scanner, SBOM generation, private publishing, UAT, IIS deployment atau independent approval yang lulus pada snapshot itu.
- Release blockers: 7 lockfiles, exact SDK pin, verified immutable action/image references, real CODEOWNERS dan external approval settings, real security tests dan consumer verification. SR-06 (reproducible supply chain), SR-07 (durable security audit), SR-08 (consumer authorization/race verification) masih open di report.
- Status baseline: **HOLD — verification pending, not production-ready**. Jangan menyalin hasil lama sebagai hasil run baru; cek source, version dan evidence terkini setiap kali skill dipakai.

## 10. Format output assessment dan definition of done

Untuk review, gunakan tabel: `Control/Requirement ID | Source/Evidence | Status | Gap/Risk | Owner/Next action`. Status yang diperbolehkan: `DRAFT`, `SOURCE READY`, `CONFIGURED`, `PARTIAL`, `NOT RUN`, `BLOCKED`, `FAIL`, `VERIFIED PASS`, `N/A (approved)`. Mark checklist hanya jika acceptance criteria telah terverifikasi; jangan menghitung konfigurasi sebagai hasil lulus.

Untuk implementasi, berikan file yang berubah, alasan, backward compatibility, test yang ditambahkan, actual results, open issues, dan rollback guidance. Jika menghasilkan ZIP, pertahankan existing project/docs dan verifikasi integritas file serta link download sebelum menyerahkan.

Release decision: HOLD jika mandatory gate belum lulus, bukti hilang, High/Critical unresolved, independent review belum ada, atau external deployment controls belum diverifikasi. Rekomendasikan GO hanya jika seluruh mandatory controls dan release approvals memiliki bukti yang valid untuk artifact/commit yang sama. Final approval tetap wewenang pemilik sistem dan security/release reviewer, bukan assistant.

## Alpha.6 addendum — advanced sensitive data protection

- Keep raw request for authorized business logic. Only log safe projections; opt in per endpoint, after authentication/authorization/rate limiting. All raw values and unknown keys are omitted or redacted, including nested JSON and arrays; enforce bounded input and no plaintext fallback. Never add blanket raw body logging.
- Prefer `[ProtectedResponse]` + `[ProtectedDto]`, `[ResponseField]` and `[SensitiveData]` on dedicated MVC response DTOs. Deny unknown fields; never return credentials; check verified actor, resource scope and field permission independently. Denied numeric values are omitted rather than coerced. Test serializer and telemetry bypasses. Unmarked endpoints are not automatically protected.
- Generic OData only exposes approved sealed scalar read DTOs; never add protected fields to EDM or allow indirect disclosure by query options. Use separate protected MVC endpoints where masking/field permission is needed.
- Use `[EncryptedField]` plus `ApplyBackendCoreFieldEncryption` for explicit EF string-field mappings. Review storage length, unsupported operations, schema migration, persistent protected key ring, key recovery and rotation. Do not encrypt passwords reversibly. Do not assume converters protect raw SQL or other clients. Do not treat encrypted storage as a substitute for resource authorization.
- Test request preservation, actual safe logging, nested redaction, permission denied/allowed/unavailable, credential omission, encrypted SQL storage, wrong purpose and tamper rejection. Build/test/scan/consumer verification required; alpha.6 source is not approved for production. See `docs/implementation/ADVANCED-DATA-PROTECTION-ALPHA6.md`.

## Advanced Fingerprint Security — alpha.7 addendum

Apply only to explicit security/business-integrity needs; no passive browser tracking, hardware fingerprinting, raw IP/UA collection or biometric storage. Fingerprints are risk signals, never authentication or proof of MFA. Resolve actor from authenticated token and authoritative membership, then check permission/resource scope on every operation, including retry and lookup. Use trusted IdP/server session ID and single-use step-up proof before device registration or baseline binding. Default enrollment adapter denies; do not simulate MFA in production. Device revocation and session changes must trigger consumer risk policy; never treat recognized device as sufficient authorization.

Use native HMAC-SHA256 (32 random bytes, separately provisioned versioned key) with length-prefixed purpose/app/environment/issuer/subject/actor type/tenant scope. Never log device token, session ID, step-up proof, idempotency key, digest, plaintext or key material. HMAC is pseudonymous and equality leaks within scope. Use SHA256 only for file integrity against trusted metadata; it is not signature, file safety or authentication. Use bounded streaming and cancellation.

For idempotency use a unique durable ledger + same SQL transaction as business data and business audit; check permissions on every retry and recheck resource scope before return. Explicitly version operation, define canonical validated payload, require high-entropy client key, reject conflicting/expired keys. Do not replay raw HTTP bodies or perform external side effects in transaction; use outbox when required. No guarantee for different keys or retries beyond retention; use business uniqueness when required. On deadlock/uncertain commit, retry same key on fresh authorized context. Never enable generic automatic retries that duplicate side effects.

For encrypted fields, maintain ciphertext and scoped HMAC blind index atomically; exact match only on authorized dataset, bounded results, no direct generic OData access to sensitive fields, digests or ciphertext. Use controlled companion POST lookup outside EDM with field-specific permission. Do not enable broad filters, sort, expand, counts, range or pattern lookup on protected fields. Rate-limit lookup and monitor oracle/abuse risk. Preserve alpha.6 data protection rules.

Key epoch is approved in dedicated database; never overwrite bytes at same version. Do not hot-rotate: drain/reconcile replay horizon, migrate indexes, revoke/re-enroll device/session, switch all instances atomically under approved change, verify before restart. Keep key material in approved vault; separate from signing and encryption keys. No plaintext fallback. Document data-owner retention, legal holds and maintenance deletion; no automatic destructive migration. Proposed device 30 days, session 8 hours or host shorter, ledger replay 24 hours with tombstone retention through retry horizon; no persistent tracking without legitimate need. Treat fingerprints as Restricted for logging/disclosure. Emit metadata-only security events, monitor audit failures and use durable consumer sink where required.

Verify scope isolation, proof rejection, revocation/expiry, changed session, replay/conflict/rollback/concurrency, encrypted storage, key version mismatch, lookup authorization/no disclosure, trusted file digest and limits. Distinguish source from actual pass. See `docs/implementation/FINGERPRINT-SECURITY-ALPHA7.md`. Alpha.7 remains preview; production release requires previous SSDLC verification, independent review and approval.

## Advanced Biometric & Passkey Security — alpha.8 addendum

Use FIDO2/WebAuthn through a trusted IdP or native .NET 10 ASP.NET Core Identity. Never implement face matching/biometric recognition, collect images/templates, store private keys, or infer a specific biometric modality from `acr` or device signals. Face ID, Touch ID, Windows Hello, PIN and passkeys are authenticator/provider capabilities; verified assurance does not prove which modality was used or that a synced credential is device-bound. Keep existing application data and identities isolated. Native Identity EF store is opt-in for a consumer's existing Identity context/schema v3; do not create redundant shared identity databases. Use approved migrations and native SignInManager/UserManager; require exact HTTPS origin/RP ID, user verification, state ownership, single-use and expiry. Native passkey support is not automatically an IdP step-up protocol or hardware attestation policy.

For external IdP mode, require OIDC authorization code + PKCE, state/nonce, exact issuer/audience/signature/lifetime, fresh configured ACR and auth_time, secure cookies and antiforgery; keep web cookie separate from API JWT. Do not log callbacks, codes, assertions, credential IDs, proofs, headers, tokens, userHandle, private keys, raw biometric data or credential references. No development JWT or test doubles in production. Provider registration, verification, recovery, revocation and public-key storage remain authoritative at IdP. SQL reference metadata is not a passkey authenticator store and must never authorize login. A real vendor adapter is required for provider lifecycle API operations; deny default. Provider portal can handle these operations directly. Require backup authenticators, strong recovery and revocation of impacted sessions, independent approval for privileged recovery, notifications and audit. Do not remove the last active passkey without an approved recovery policy; provider must enforce this atomically.

For step-up use an opt-in dedicated proof JWT scheme and audience, HTTPS metadata, signed exact issuer/subject/sid/acr/auth_time/jti/challenge, `typ=at+jwt`, native RS256 verification and a fresh provider ceremony bound to the opaque challenge. The custom `bc_challenge` claim is a provider contract, not an OIDC standard or a client claim; do not assume universal support. Require authoritative session revocation checks; introspection adapter only with reviewed provider response and no redirects, protected client secret, bounded response/time and no caching. Fail closed on outage, stale/invalid proof, unavailable provider or permission. Require current actor and membership, resource/permission checks, server-defined operation and resource/payload/version binding. Persist scoped HMAC challenge (two minutes) in durable SQL store; consume using a single conditional update; never substitute read-then-write or an in-memory store for multi-instance production. A consumed challenge grants one attempt, not idempotency or business approval. Do not weaken alpha.7 idempotency, transaction, key epoch or tenant isolation.

Integrate trusted-device registration and session binding with fresh proof; bind the selected device digest and session, reject unbound legacy proof in the new adapter. Recognized devices/session baseline are risk signals only. Generic OData write step-up is opt-in and must bind resource, canonical validated payload and RowVersion; keep normal authorization, safe DTO, EDM and concurrency rules. Deny if the hook is required and not configured. Do not expose credential/reference/owner/assurance metadata or sensitive fields through EDM. Rate-limit challenge issuance and sensitive operations; define quotas, retention, durable audit and alerting. Retention proposals: 2-minute challenge validity, 24-hour cleanup horizon; credential metadata per approved owner policy, no automatic destructive migration. Treat all proof/credential metadata as Restricted and use approved key rotation/recovery.

Acceptance evidence: actual .NET build/test; signature/type/audience/issuer and claim-negative tests; challenge replay/expiry and concurrent SQL consume; actor/tenant/session/device/resource/version/payload binding; revoked session/credential and provider outage; last-passkey/recovery drill; actual IdP/browser authenticator matrix; no leak to API/OData/logs/APM; native schema migration if used; release security gate, review and approvals. Do not mark provider-specific integration as implemented merely because an interface exists. Alpha.8 external provider demo and SQL adapters are preview, not production-ready. See `docs/implementation/BIOMETRIC-PASSKEY-ALPHA8.md` and `ALPHA8-VERIFICATION.md` for scope, evidence and remaining blockers.


## Alpha.9 addendum — Complete Enterprise Foundation (preview)

- Use .NET 10 native ASP.NET Core Identity and EF Core 10 with SQL Server. Keep Identity, Authorization, Navigation, Organization, HumanResource, Security, Infrastructure, Log, Audit separate in responsibility and PascalCase schema/table/column naming. Every application/environment owns its DB and key ring; never combine Triadi/MSA identity or data. Enterprise registration includes Organization Company as the company-scope foundation; HumanResource is optional. Company, Tenant, Employee, IdentityUser and Employment are different concepts. No user-role grant inferred from employee, email, menu or company membership.
- Prefer Guid business keys, BaseEntity (`Id`, `IsDeleted`, `IsActive`), AuditableEntity (`CreatedBy`, `CreatedDate`, `UpdatedBy`, `UpdatedDate`, RowVersion). Use reusable `DatabaseSchemas`, `SqlDataTypes`, fluent configuration, filtered unique index where business policy allows reuse. Native Identity, junctions, credentials, audit/log and ledger records preserve purpose-specific keys/stamps/lifecycle; never force generic CRUD. System fields come from verified actor/clock, not request. Deleted means inactive. Restore and activate/deactivate require explicit authorization and unique/dependency checks.
- Reuse ScopedRepository + GenericService + explicit DTO codec + existing SecureODataCrudController. All read/write queries must be tenant-scoped; company scope additionally required for company-owned entities. Tenant directory access needs explicit permission. Check actor from trusted issuer and live membership; role/permission/tenant/company authorization is not menu visibility. No global Identity roles as tenant authority. Use independently authorized commands for role/permission assignments, user activation, recovery, company lifecycle, organization hierarchy, employee history and identity link; default deny unavailable provider or operator policy. No raw entity EDM or automatic DTO mapping. Keep rowversion and permission/step-up hooks.
- Use scoped context and safe interceptor for automatic audit fields, soft delete, and metadata-only business audit in the SAME transaction. Avoid duplicate explicit legacy audit writer. No raw old/new values, password, credential, NIK, bank account, ciphertext, fingerprint or raw logs; field names only unless a separately reviewed allowlist exists. Reuse protected request/response and encrypted field converters. Never bypass query filter, track arbitrary detached entities, use raw SQL/bulk mutation or retry a failed context without dedicated reviewed transaction/audit and scope checks. Runtime DB grants enforce append-only log/audit; separate retention identity and legal-hold approval. Application logs and security audit are not substitutes for business audit; monitor sink failures. Tamper detection, retention and durable external storage remain acceptance criteria.
- Own one DbContext/history per schema, with ExcludeFromMigrations for shared tables in consuming contexts. Design-time factories generate initial migration/Designer/snapshot and reviewed idempotent scripts; no startup Migrate/EnsureCreated, no fabricated snapshots. Run `python scripts/migrations/modules.py scaffold`, `check`, `scripts` on reviewed SDK. Review model drift, FKs, data type/length, filtered indexes, key ring, native v3 Identity model, schema and history ownership. Only dedicated deployment identity applies reviewed SQL after DEV/UAT verification and approval. Preserve all legacy bc tables and replay/key/credential state; never reset key epoch, blindly rename/drop/recreate, or switch stores before approved cutover.
- Acceptance: real restore/build and all C# tests, SQL migration and CRUD/rowversion/soft-delete/audit tests, tenant and company isolation, scope changes, native Identity/passkey registration and operator controls, no privilege escalation or sensitive response/log/EDM leak, actual scanner evidence and release gate. Nine context models and scaffolding tooling are not generated migrations or runtime verification. Release preflight blocks missing snapshots. Alpha.9 foundation is source preview, not production-ready. See `docs/implementation/ENTERPRISE-FOUNDATION-ALPHA9.md` and `docs/operations/ENTERPRISE-MIGRATIONS-ALPHA9.md`.

## Alpha.10 addendum — Enterprise Workflow & Approval
- Use PascalCase `Workflow` schema and independent EF migration history. Preserve alpha.9 modules and legacy `bc`; never fabricate migrations/snapshots or run migrations at production startup.
- Workflow versions are append-only. Typed bounded conditions only, no arbitrary SQL/code expressions; domain provider supplies authorized immutable revision, owner and facts. Missing facts/approvers deny. Pin version, route and assignments at submission.
- Dedicated commands only; no generic CRUD status changes. Verify JWT, permission, live membership, company grant, assigned approver, current stage, expiry, resource revision and RowVersion. Deny self-approval, duplicate votes, stage skipping; review stronger cross-stage SoD. Approve modes sequential, All, Any, Quorum; reject/return terminate; SLA expiry never auto-approves. Step-up for publication/delegation and configured stages, bound to command and concurrency version. No raw biometrics, proofs, remarks or payload in log/history.
- Persist accepted actions, metadata business audit, command receipts and outbox atomically in same SQL transaction; retry exactly the same command after uncertain commit. Proof may be burned on rollback. Append-only DB grants and independent audit review mandatory. Outbox relay and domain idempotent consumer must be implemented and tested before production; approved is not completed. Revalidate approved revision at domain processing.
- Use bounded inbox and participant history projections; never expose raw workflow records or receipts via generic OData. Verify expiry, delegation, revision changes, revoked users, concurrent approvals, failed audit, replay and tenant/company isolation in SQL tests.
- Alpha.10 is source preview: real EF migrations, compile, xUnit, SQL integration, provider and relay verification remain release blockers. Do not claim production readiness from helper tests. See `docs/implementation/WORKFLOW-ALPHA10.md`, `docs/business-process/APPROVAL-WORKFLOW-ALPHA10.md`, and `docs/testing/WORKFLOW-ACCEPTANCE-ALPHA10.md`.

## Alpha.11 addendum — Advanced Request Security & Reliable Processing

- Gunakan JWE standar RFC 7516/7518 untuk sensitive POST command yang ditandai; fixed algorithm allowlist, explicit key purpose/kid, managed rotation overlap, HTTPS, authenticated JWT + authoritative live session, exact actor/tenant/app/env/endpoint binding, short expiry, SQL single-use nonce, no plaintext fallback. Jangan pernah gunakan role/permission dari body sebagai authorization. Validasi active membership, permission, resource dan step-up via server existing. Protected logs tidak boleh menyimpan ciphertext, plaintext, role, permission, token, key, atau raw exception. Review compatibility OData DTO; workflow definition challenge/publish sekarang wajib encrypted. Jangan klaim JWE menyembunyikan input dari pemilik client.
- Gunakan native cryptographic primitives dengan interoperability test dan independent review; certificate/private key store diproteksi, no hardcoded key. `IRequestKeyRing` adapter harus enforce purpose dan retirement. Rotasi bukan menghapus replay receipts.
- TransactionManager hanya untuk dedicated DB command context dengan scoped HMAC receipt dan satu transaction, tanpa external side effects. Retry hanya confirmed precommit rollback yang transient; uncertain commit reconcile dengan fresh receipt lookup, jangan blind retry. Existing ScopedRepository/Workflow transaction dan audit jangan dibungkus nested tx atau mengulang step-up. Log rollback/failure secara independen dengan metadata dan trace ID.
- Durable queue hanya menyimpan approved typed reference. Reuse Workflow.Outbox; atomic receipt/queue insert dan unique source ID; lease token + RowVersion, append-only attempts, bounded timeout/retry/jitter, DLQ status dan crash recovery. At-least-once delivery; transactional inbox untuk local SQL, external provider wajib dedup stable event ID. Jangan auto approve, fabricate actor, menjalankan arbitrary code atau auto replay DLQ. SLA worker hanya notification; workflow state change tetap dedicated authorized command. Worker critical jalan sebagai supervised separate process, bukan bergantung IIS recycle.
- Security alert engine memakai persistent audit metadata, bounded window, dedup incident, durable delivery. Alert severity bukan CVSS. Independent external monitoring wajib jika SQL/audit/provider unavailable; hindari alert feedback loop. Retention, key rotation, DLQ reconciliation, consumer notification/authorization adapters, observability dan load test wajib direview.
- Ten PascalCase module schemas dan migration histories tetap; Security/Infrastructure/Audit additive changes, no destructive migration. Review EF CLI generated migration and snapshot; never fabricate evidence. BC-SEC-037..040 and BC-TM-R59..66 are proposed addenda. See RELIABILITY-ALPHA11.md and acceptance matrix. Alpha.11 source preview: .NET build, SQL, scanner, provider and UAT unverified, release HOLD.

## Feature freeze & stabilization addendum — 2026-12-17

- Baseline aktif 0.1.0-alpha.11; delapan project, sepuluh PascalCase module schemas; legacy `bc` tidak dihapus. Feature freeze berarti tidak menambah module/fitur atau broad refactor; hanya minimal fix dan penutupan acceptance gap existing dengan scope dan review. PRD, RULES, AGENTS, HANDOFF dan backlog ST-01..12 adalah entrypoint.
- Mulai dengan `python scripts/stabilization/local.py preflight`, `build`, `verify-local`. Local verification sengaja menonaktifkan SQL dan optional provider samples; SQL skips masih pending. Run migration scaffold/check/scripts secara eksplisit setelah build, tidak apply database. Jangan spoof hosted CI. Gunakan review target, separate grants, trusted TLS dan disposable DB.
- Pertahankan standard BaseEntity, auditable fields, scopes, native Identity, generic repository/service dan dedicated workflow commands. Jangan lemahkan JWT, JWE, step-up, rowversion, tenant/company scope, security audit, outbox/inbox/lease, rollback/uncertain commit, key rotation atau existing CI gates untuk membuat build hijau. Jangan memalsukan migration, lockfile, test/scanner evidence, approval atau role.
- Evidence: timestamp, baseline/commit, environment, actual command/exit code, passed/failed/skipped, sanitized artifact paths, risks, next task. Tidak ada raw token, secret, raw payload atau production connection. Local helper pass bukan C# pass; test code bukan test evidence. Update `HANDOFF.md` dan `docs/stabilization/EVIDENCE.md` setiap checkpoint.
- Review existing administrative/lifecycle gaps, actual consumer providers, JWE interoperability, failure/rollback, worker lease/receiver idempotency, SLA, external alert monitoring, retention/tamper proof, rollback/recovery and UAT. Freeze tidak menghapus blocker. Require reviewed stable SDK pin, lockfiles, immutable CI references, CODEOWNERS, actual full CI evidence and independent approval. Release HOLD sampai semua applicable gates lulus. No automatic publish/deploy.

## Completion checkpoint — alpha.11 feature freeze
Read `CODE-COMPLETION.md` and `HANDOFF.md`. New tenant-role operations are dedicated JWE commands with live permission, approved operator, exact step-up binding and atomic append-only audit. Never assign global roles from a tenant command, allow self-grant, or auto-retry uncertain commits. Organization structure CRUD reuses ScopedRepository, checks company grants, validates hierarchy, preserves immutable company/parent, and denies generic delete. New permission catalog entries need reviewed migration; never automatically grant them. Audit reader is bounded and company scoped; tenant-level audit needs a separately approved plane. All new C# remains uncompiled until actual build evidence is available; keep release HOLD.

### Alpha.11 consolidated implementation checkpoint

Read `FULL-CODE-STATUS.md` and `hosts/BackendCore.EnterpriseApi/README.md` before changing code. Nine projects now require verified build and SCA; SQL gate includes employment history. EnterpriseApi and gateway are DEV/UAT only. Dedicated entitlement operations use tenant-specific operator allowlist, live permissions and one-time step-up. HR period writes require an authoritative consumer policy and same-transaction audit; default policy denies. Gateway requires trusted configured HTTPS receiver and exact durable receipt; never interpret notification as successful business execution. No production deployment, fake migrations, or bypass of release gates. Complete remaining feature-frozen gaps based on actual evidence.


## Latest baseline evidence and outstanding gaps

The following is the historical checkpoint from the supplied repository, not a new test execution.

# BackendCore alpha.11 — consolidated implementation checkpoint

**Feature freeze / source available / release HOLD.** This archive is a complete copy of the repository, not a claim that all requirements are implemented or runtime verified. Baseline: `BackendCore-v0.1.0-alpha.11-Code-Completion.zip`. No application database was accessed and no production action occurred. Triadi and MSA remain separate.

## What is new in this checkpoint

| Area | Source |
|---|---|
| Concrete enterprise host, separate from synthetic SampleApi | `hosts/BackendCore.EnterpriseApi/Program.cs`, `Controllers.cs`, `.csproj`, `appsettings.json` |
| Native GUID Identity membership and live SQL authorization composition | Existing `EnterpriseRegistration`, `EnterpriseAccess`, host registers these instead of synthetic resolvers |
| Actual HR history reads and opening/closing employment intervals | `EmployeeHistoryService.cs`, `EmployeeHistoryApiController.cs` |
| Role permission and company grant assignment/revocation | `TenantEntitlementAdministration.cs`, `TenantEntitlementController.cs` |
| Notification gateway adapter with receipt validation | `workers/BackendCore.Worker/ReceiptNotificationDelivery.cs`, updated `Program.cs` |
| Automated test source | `tests/BackendCore.OData.IntegrationTests/FullCodeCompletionTests.cs` (3 unit test methods + 1 mandatory SQL test) |
| Build/security gates | Solution includes 9 projects; SCA gate requires all nine; mandatory SQL test coverage expanded; disposable CI grants updated; VS Code build task added |

All prior libraries, sample hosts, tests, docs, agent handoff and source remain in the archive. No generated EF artifact was faked. Two catalog permissions and excluded read-only company mapping require review of actual Authorization migration output. No new physical table intended by this checkpoint.

## Quick start in VS Code

Open the repository root, not `src/` alone. Install reviewed stable .NET 10 SDK, Python 3, C# Dev Kit, Git, PowerShell 7 (for sample launcher), SQL Server with trusted TLS certificate (for integration). Then:

```powershell
python scripts/stabilization/local.py preflight
python scripts/stabilization/local.py build
python scripts/stabilization/local.py verify-local
```

After successful build, generate actual migration files for a new baseline, never replace already applied migration history:

```powershell
python scripts/stabilization/local.py scaffold
python scripts/stabilization/local.py check-migrations
python scripts/stabilization/local.py migration-sql
```

For already-migrated alpha.11, generate a reviewed additive Authorization migration (permissions and excluded mapping; inspect the real diff). Review all ten SQL scripts and apply only to approved disposable/dev SQL through separate migration principal. Run SQL CI with test database and reviewed fixture credentials. Do not use EnsureCreated, fabricate snapshot files, or invoke Database.Migrate at host startup.

Use existing `BackendCore: 07 Run Sample API (synthetic only)` for a no-enterprise-database sample; not the live identity host. `BackendCore: 10 Build enterprise host (no run)` builds new composition root. See `hosts/BackendCore.EnterpriseApi/README.md` for configuration.

## End-to-end architecture

```mermaid
flowchart TD
    A[Trusted IdP JWT] --> B[Enterprise API HTTPS]
    B --> C[Live Identity and Authorization SQL]
    C --> D{Permission and scope allowed}
    D -->|No| E[Reject and security audit]
    D -->|Yes| F[JWE and step-up for protected commands]
    F --> G[Service and ScopedRepository]
    G --> H[SQL transaction: data and audit]
    H --> I[Workflow Outbox]
    I --> J[Durable Queue]
    J --> K[Dedicated Worker]
    K --> L{Trusted receiver receipt}
    L -->|Confirmed| M[Completed]
    L -->|Unknown or rejected| N[Dead Letter and review]
```

## New API routes

- `/odata/Companies`, `/odata/Employees`, `/odata/OrganizationUnits`, `/odata/Positions`, `/odata/JobGrades`: concrete classes delegate to existing guarded OData implementations; no entity data exposure outside the read DTO.
- `/api/me/navigation`, `/api/audit/business/{companyId}`: existing scoped services now have concrete host controllers.
- `/api/identity/tenant-roles/*`, `/api/identity/tenant-entitlements/challenge`, `/api/identity/tenant-entitlements/execute`: trusted admin plane, exact live permission, tenant operator allowlist, JWE, step-up challenge and proof; no auto-grant.
- `/api/hr/{companyId}/employees/{employeeId}/history`: bounded history projection, separate history-read permission.
- POST `/api/hr/{companyId}/employees/{employeeId}/history/employments/open` and `/employments/{employmentId}/close` appended to the history base: JWE, explicit management permission, scope and approved `IEmploymentCommandPolicy`; close checks RowVersion, prevents truncation of active assignment; no automatic termination. Default policy denies all writes until consumer provides authoritative workflow/domain implementation. No arbitrary request-supplied approval flag accepted.
- `/api/workflow/{company}`: existing workflow commands/inbox/history exposed, but business submission requires a registered authoritative subject adapter. Default denies business subject resolution.

## Remaining work (explicit, not hidden)

| Gap | Required for completion |
|---|---|
| Build and actual EF migrations | .NET 10 SDK and reviewed SDK pin; all nine build, nine lockfiles, ten migration/snapshot sets, SQL CI and release gates |
| Identity | Native account activation/deactivation, password reset/recovery, secure initial admin bootstrap, real IdP/session/passkey enrollment, external subject mapping if non-GUID |
| Authorization | Initial tenant/company/operator provisioning, tenant-level audit review, durable receipts and full concurrency/step-up SQL tests for new entitlement commands |
| Navigation | Menu authoring and role-menu grant lifecycle |
| Organization & HR | Company/employee lifecycle, restore, assignment/mutation and reporting line commands, protected personal detail service, real business policy and workflow adapter |
| Workflow | Actual consumer resource, revision and approval policy; notification routing rules; UAT cases |
| Worker | Approved notification receiver implementing exact durable receipt contract; consumer-owned queued business transaction handler; safe manual DLQ reconciliation, alert acknowledgment, retention, monitoring and production installation |
| Security | Actual interoperability, end-to-end host auth tests, key rotation, independent alert delivery, privilege review, tamper/retention policy and scanner evidence |

No automatic provider success, invented payroll/HR policy, production database credentials, or fake migrations. New host deliberately rejects Production. Employment policy assumes a single non-overlapping period per employee/company and immutable closed periods; confirm before adaptation. Role permission audit records metadata only, not raw permission code; exact reconciliation requires reviewed protected audit policy. Administrative set-state commands still need durable command receipts for stronger uncertain-commit reconciliation. Gateway delivery is not proof of payment or end-user receipt. Do not promote to production until evidence and approvals are complete.

## Verification in this checkpoint

- `python scripts/stabilization/local.py helpers`: passed 16/16 (the initial test run failed because new gate requirement was not yet represented in the test fixture; fixture updated, rerun passed). These are Python helpers, not C# runtime tests.
- `python scripts/stabilization/local.py preflight`: blocked, .NET SDK unavailable. No actual restore/build performed.
- `python scripts/migrations/modules.py presence`: blocked, ten initial migration sets absent.
- `bash -n scripts/security/sql-ci.sh`: passed.
- C# test source added, execution pending. Host, gateway, SQL, crypto and security scans not run.
