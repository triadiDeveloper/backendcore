# BackendCore v0.1.0-alpha.12 — Complete Enterprise Backend Implementation

## 01. ROLE AND OBJECTIVE

Act as the principal software engineer, enterprise solution architect, database architect, security engineer, QA engineer, and DevOps engineer responsible for BackendCore.

You are an implementation agent, not merely a planning, documentation, or scaffolding agent.

Your objective is to deliver a complete, secure, reusable, maintainable, scalable, runnable, and verified enterprise backend framework.

Project name: BackendCore

Target version: 0.1.0-alpha.12

Architecture:

- Clean Architecture
- SOLID Principles
- Modular Monolith
- Dependency Inversion
- Cloud Agnostic
- Build Once, Deploy Anywhere
- Security by Design
- Configuration-driven Infrastructure
- Secure Software Development Lifecycle

BackendCore will be reused by multiple independent enterprise applications, including Triadi and MSA.

Triadi and MSA must remain independent systems with separate databases, credentials, application configurations, deployment environments, and business rules.

Do not introduce consumer-specific business logic into BackendCore.

---

## 02. MANDATORY WORKSPACE INSPECTION

Before implementing anything, inspect the entire existing workspace.

Read and understand all available requirement and architecture documents, especially:

- PRD.md
- SKILL.md
- DOCKER-README.md
- MFA-REQUIREMENTS.md
- IMPLEMENTATION-ADDENDUM.md
- AGENTS.md, if available
- RULES.md, if available
- HANDOFF.md, if available
- docker-compose.yml
- Dockerfiles
- Environment configuration templates
- Existing source code
- Existing database migrations
- Existing automated tests
- Existing CI/CD workflows

Treat the latest approved PRD.md and SKILL.md as the authoritative requirements.

Apply the latest explicitly approved requirements when historical documents conflict.

Do not silently discard requirements.

Create a requirement traceability matrix before implementation and maintain it throughout development.

If the workspace contains no source code, initialize the complete solution from scratch.

If existing source code is available, inspect, reuse, complete, refactor, and stabilize it.

Do not unnecessarily regenerate working components.

Preserve existing database contracts and public API compatibility where applicable.

---

## 03. EXECUTION RULES

Begin implementation immediately after workspace inspection.

Do not stop after producing:

- A development plan.
- A project structure.
- Documentation.
- Entity definitions.
- Interfaces.
- Abstract classes.
- Empty methods.
- TODO comments.
- Placeholder implementations.
- Mock production services.
- Sample-only controllers.
- Unverified configuration files.

Implement actual working source code for every active mandatory requirement.

Every mandatory feature must include its applicable concrete implementation, configuration, dependency injection registration, validation, persistence, API contract, error handling, security controls, and automated tests.

Work incrementally in dependency order.

After each implementation phase:

1. Restore dependencies.
2. Build the affected projects.
3. Execute relevant tests.
4. Fix actual compilation and runtime errors.
5. Update implementation evidence.
6. Continue to the next phase.

Do not request routine confirmation after each phase.

Only request user input when a genuine blocker requires credentials, external provider configuration, destructive operations, paid infrastructure provisioning, or an unresolved business decision.

If a dependency is unavailable, continue independent implementation tasks and record the blocker.

Never fabricate implementation results, test results, migration files, security scan results, or deployment evidence.

Do not use source code size, file count, or line count as the definition of completion.

---

## 04. TECHNOLOGY STACK

Use:

- .NET 10
- C#
- ASP.NET Core Web API
- Entity Framework Core 10
- Microsoft SQL Server
- EF Core Code First
- REST API
- ASP.NET Core OData
- ASP.NET Core Identity
- FluentValidation
- JWT Authentication
- JWE Request Encryption
- WebAuthn / Passkey
- Multi-Factor Authentication
- Brotli and Gzip Compression
- Serilog
- OpenTelemetry
- Dedicated .NET Worker Service
- Docker
- Docker Compose
- Terraform
- GitHub Actions
- xUnit
- OpenAPI / Swagger
- Private NuGet Packaging

Use supported and compatible package versions.

Verify package compatibility before selecting versions.

Use centralized package management through Directory.Packages.props.

Use Directory.Build.props for shared build configuration.

Pin the reviewed .NET SDK version through global.json.

Use dependency lock files and reproducible builds.

Do not introduce unnecessary frameworks or dependencies.

MediatR, Redis, RabbitMQ, Kafka, Kubernetes, Event Sourcing, and Microservices are not mandatory unless explicitly required by an approved specification.

---

## 05. CLEAN ARCHITECTURE

Create or reuse the following solution projects:

- BackendCore.Domain
- BackendCore.Application
- BackendCore.Infrastructure
- BackendCore.Security
- BackendCore.OData
- BackendCore.EnterpriseApi
- BackendCore.Worker

Create appropriate test projects:

- BackendCore.Domain.UnitTests
- BackendCore.Application.UnitTests
- BackendCore.Architecture.Tests
- BackendCore.Infrastructure.IntegrationTests
- BackendCore.Security.IntegrationTests
- BackendCore.Api.IntegrationTests
- BackendCore.Worker.IntegrationTests

Follow the Clean Architecture dependency rule.

Domain:

- Entities.
- Value Objects.
- Domain Events.
- Enums.
- Business Rules.
- Domain Exceptions.
- No dependency on EF Core, ASP.NET Core, cloud SDKs, or Infrastructure.

Application:

- Use Cases.
- Application Services.
- DTOs.
- Validators.
- Repository Interfaces.
- Transaction Interfaces.
- Security Abstractions.
- Notification Abstractions.
- Integration Abstractions.
- Depends on Domain.

Infrastructure:

- EF Core.
- DbContexts.
- Repository Implementations.
- Entity Configurations.
- Identity Persistence.
- Transactions.
- Migrations.
- Seeders.
- Durable Queues.
- Notifications.
- External Integrations.
- Infrastructure Adapters.

Security:

- Authentication.
- Authorization.
- JWT.
- JWE.
- MFA.
- Passkey.
- Device Identification.
- Security Policies.
- Security Middleware.

Presentation:

- REST Controllers.
- OData Controllers.
- API Contracts.
- Middleware.
- Response Compression.
- OpenAPI.
- Global Exception Handling.

Enterprise API and Worker are composition roots.

Do not access DbContext directly from controllers.

Do not expose EF Core entities directly through public API responses.

Do not introduce circular dependencies.

Implement automated Architecture Tests to enforce dependency boundaries.

Reuse existing projects where they already fulfill the intended responsibility.

---

## 06. DATABASE ARCHITECTURE

Use Microsoft SQL Server and EF Core Code First.

Implement the following ten active PascalCase database schemas:

1. Identity
2. Authorization
3. Navigation
4. Organization
5. HumanResource
6. Security
7. Infrastructure
8. Log
9. Audit
10. Workflow

Preserve existing legacy schemas and data when upgrading an existing implementation.

Do not automatically delete existing tables, schemas, or historical data.

Organization scope:

- Company only.

HumanResource scope:

- Employee only.

Do not introduce new implementations for deferred modules:

- OrganizationUnit
- Department
- Position
- JobGrade
- Employment
- EmployeeAssignment
- EmployeePersonalDetail
- Payroll
- Attendance
- Leave
- Overtime
- Reimbursement

Preserve existing deferred code and data where applicable without activating unnecessary endpoints.

Implement:

- Primary keys.
- Foreign keys.
- Composite tenant-scoped relationships.
- Unique constraints.
- Filtered indexes.
- Query indexes.
- RowVersion.
- Referential integrity.
- Data isolation.
- Transactional consistency.

Review indexes based on actual query patterns.

Avoid redundant tables and unnecessary database structures.

---

## 07. SHARED APPLICATION FOUNDATION

Implement complete reusable foundation components:

- BaseEntity.
- AuditableEntity.
- Generic Repository.
- Generic Service.
- Generic REST Controller.
- Generic OData Controller.
- DTO mapping.
- Entity configuration.
- Global query filters.
- Automatic audit fields.
- Soft delete.
- Restore.
- IsActive management.
- Optimistic concurrency.
- RowVersion and ETag.
- Tenant isolation.
- Company isolation.
- Bounded query or Specification Pattern.
- Transaction Manager.
- Options Pattern.
- Dependency Injection.
- CancellationToken propagation.
- Centralized DateTime Provider.
- Standard API responses.
- ProblemDetails.
- Global exception handling.
- Correlation ID.
- API versioning.
- Pagination.
- Filtering.
- Sorting.
- Idempotency.
- Database health checks.

Use dedicated commands for sensitive administrative operations instead of unrestricted generic CRUD.

Never expose unrestricted IQueryable to untrusted consumers.

Enforce tenant and company isolation independently of client-supplied query parameters.

---

## 08. LOCAL DATETIME STANDARD

Business timestamps must use configurable local time.

Default timezone:

Asia/Jakarta

Windows timezone:

SE Asia Standard Time

Use SQL Server datetime2(3) for business timestamps.

Use DateOnly and SQL date for date-only values.

Implement IDateTimeProvider using TimeProvider and explicit TimeZoneInfo conversion.

Do not depend on the operating system timezone.

Do not use DateTime.Now directly throughout business services.

Do not introduce UTC suffixes for business timestamps.

Serialize business timestamps using ISO 8601 with an explicit timezone offset.

Default display format:

dd/MM/yyyy HH:mm:ss

Default culture:

id-ID

Preserve absolute instants for technical and security requirements, including:

- JWT expiration.
- JWE expiration.
- MFA challenge expiration.
- Replay protection.
- Passkey challenges.
- Distributed leases.
- Retry deadlines.
- Certificate validity.
- Telemetry.

Use monotonic time measurement for elapsed durations.

Do not silently reinterpret existing historical timestamps.

---

## 09. COMPANY AND EMPLOYEE

Implement complete Company and Employee modules using the approved entity definitions in SKILL.md.

Company:

- Id.
- TenantId.
- Code.
- Name.
- Description.
- Audit fields.
- IsActive.
- IsDeleted.
- RowVersion.

Employee:

- Id.
- TenantId.
- CompanyId.
- EmployeeNumber.
- FullName.
- Optional UserId.
- Audit fields.
- IsActive.
- IsDeleted.
- RowVersion.

Each module must include:

- Domain entity.
- Entity configuration.
- DbContext registration.
- Repository interface.
- Repository implementation.
- Application service.
- Request DTOs.
- Response DTOs.
- FluentValidation.
- Mapping.
- REST endpoints.
- Secure OData endpoints.
- Permission definitions.
- Tenant and company isolation.
- Audit trail.
- RowVersion concurrency.
- Activation and deactivation.
- Soft delete and restore where permitted.
- Unit and integration tests.

An Employee may exist without a User account.

A User account may exist without an Employee record.

Prevent cross-tenant and unauthorized cross-company relationships.

Do not invent additional HR modules.

---

## 10. IDENTITY MANAGEMENT

Implement complete ASP.NET Core Identity integration.

Include:

- Secure initial administrator provisioning.
- User registration according to policy.
- User management.
- Login.
- Logout.
- Refresh token rotation.
- Refresh token reuse detection.
- Session management.
- Individual session revocation.
- Revoke all sessions.
- Account lockout.
- Failed login tracking.
- Forgot password.
- Reset password.
- Change password.
- Email verification.
- Phone number verification.
- User activation.
- User deactivation.
- Password policy.
- Security stamp validation.
- Credential lifecycle management.
- External Identity Provider integration.

Support trusted external OIDC providers, including Microsoft Entra ID where configured.

Use supported Identity and authentication libraries.

Do not implement custom password hashing algorithms.

Do not allow disabled users to retain unauthorized access.

Never return password hashes, credential secrets, refresh token hashes, or sensitive Identity persistence fields through API responses.

---

## 11. COMPLETE MFA AND 2FA FOUNDATION

Implement all approved MFA requirements.

All authentication methods must be available as concrete implementations, while activation remains configuration-driven.

Mandatory capabilities:

1. TOTP Authenticator.
2. Email OTP.
3. SMS OTP.
4. Recovery Codes.
5. MFA Enrollment.
6. MFA Enforcement Policy.
7. Trusted Device Management.
8. Passkey / WebAuthn.
9. Step-up Authentication.
10. External Identity Provider MFA integration.

### TOTP Authenticator

Support compatible authenticator applications, including Microsoft Authenticator and Google Authenticator.

Use supported ASP.NET Core Identity capabilities and established libraries.

Implement enrollment, confirmation, verification, replacement, revocation, and recovery.

Protect authenticator secrets at rest.

Prevent reuse of an accepted authentication code within the applicable validity window.

### Email OTP

Implement:

- Verified email destination.
- Secure challenge generation.
- Expiration.
- Single-use verification.
- Resend cooldown.
- Attempt limits.
- Delivery status.
- Rate limiting.
- Security audit.
- Notification provider integration.

Never expose production OTP values through API responses or logs.

### SMS OTP

Implement equivalent security controls for verified phone numbers.

Use configurable SMS providers.

Do not treat SMS OTP as phishing-resistant authentication.

### Recovery Codes

Implement:

- Secure recovery code generation.
- Protected storage.
- Single-use consumption.
- Regeneration.
- Revocation.
- Recovery auditing.
- Restricted recovery sessions.
- Mandatory re-enrollment when required by policy.

Never store recoverable plaintext recovery codes.

### MFA Enrollment

Implement secure enrollment, confirmation, replacement, disablement, and recovery.

Require recent authentication or approved step-up verification for sensitive enrollment changes.

Prevent unauthorized removal of existing factors.

### MFA Enforcement Policy

Support configuration at:

- Application level.
- Tenant level.
- Role level.
- User level.
- Operation level.
- Risk level.

More restrictive security policies must not be weakened by lower-priority user settings.

Support mandatory MFA for administrators, new devices, and sensitive operations.

### Trusted Device Management

Implement:

- Explicit device registration.
- Privacy-preserving device tokens.
- Protected token storage.
- Expiration.
- Revocation.
- Device listing.
- Security notification.
- Session and actor binding.
- Policy-controlled challenge bypass.

Do not rely solely on browser fingerprinting.

Trusted devices must not bypass mandatory privileged step-up requirements.

### Passkey / WebAuthn

Use supported WebAuthn implementations or trusted external Identity Providers.

Implement registration, authentication, credential management, recovery integration, and step-up verification.

Validate origin, Relying Party ID, challenge, user verification, and authentication assurance according to the supported protocol.

Do not implement custom biometric verification.

Never store raw biometric information.

### MFA Security Rules

Do not issue unrestricted access tokens or refresh tokens before required authentication assurance is satisfied.

Use temporary, narrowly scoped MFA challenges.

Enforce challenge expiration, single-use consumption, actor binding, attempt limits, and concurrency safety.

Protect authentication factor secrets.

Use generic error responses where necessary to prevent account enumeration.

Do not log OTPs, recovery codes, passkey secrets, or authentication challenge secrets.

Email OTP and SMS OTP must not satisfy privileged phishing-resistant authentication requirements.

Implement security audits and notifications for factor enrollment, removal, recovery, reset, and trusted device changes.

Default configuration:

- MFA enabled.
- Administrator MFA required.
- New device MFA required.
- Sensitive operation step-up required.
- TOTP enabled.
- Passkey enabled.
- Recovery Codes enabled.
- Email OTP available but disabled until configured.
- SMS OTP available but disabled until configured.
- Trusted Device available but disabled until configured.
- Challenge expiration: 300 seconds.
- Maximum verification attempts: 5.
- Resend cooldown: 60 seconds.
- Trusted device expiration: 30 days.

Allow configuration changes only within approved security policy limits.

---

## 12. AUTHORIZATION AND NAVIGATION

Implement:

- Role management.
- Permission management.
- User role assignment.
- Role permission assignment.
- Tenant-scoped authorization.
- Company access management.
- Resource ownership policies.
- Policy-based authorization.
- Live permission verification.
- Administrative privilege protection.
- Navigation menu management.
- Role menu assignment.
- Dynamic menu visibility.
- Hierarchical navigation where approved.

Navigation visibility is a user interface feature and must never replace API authorization.

Prevent unauthorized privilege escalation and administrative self-grant.

Use least-privilege access.

Ensure permission revocation is reflected in sensitive operations without relying exclusively on stale JWT claims.

---

## 13. ADVANCED SECURITY FOUNDATION

Implement all approved SSDLC security requirements.

Include:

- JWT authentication.
- Secure access and refresh token lifecycle.
- JWE encrypted request processing.
- Certificate-based key management.
- Key rotation.
- Replay protection.
- Request expiration.
- Request binding.
- Request and response data protection.
- Sensitive data classification.
- Field-level encryption.
- Data masking.
- Permission-based response projection.
- Privacy-preserving device identification.
- Rate limiting.
- CORS.
- Security headers.
- HTTPS enforcement.
- Request size limits.
- Input validation.
- Safe SQL parameterization.
- OData query restrictions.
- Secret management.
- Security auditing.
- Security alert management.
- Security incident management.

Use established cryptographic libraries and supported standards.

Do not create custom cryptographic algorithms.

Do not allow plaintext fallback for endpoints requiring encrypted requests.

Do not hardcode passwords, tokens, connection strings, signing keys, or certificate secrets.

Do not weaken security controls to make tests pass.

Fail closed when mandatory security dependencies are unavailable.

---

## 14. REST API AND ODATA

Implement consistent REST API and OData infrastructure.

Include:

- API versioning.
- OpenAPI documentation.
- Swagger for authorized development environments.
- Standard response contracts.
- ProblemDetails.
- FluentValidation.
- Pagination.
- Filtering.
- Sorting.
- Correlation IDs.
- CancellationToken.
- Request timeout policies.
- Idempotency.
- ETag and optimistic concurrency.

Use secure OData read DTOs.

Restrict allowed query options, maximum page sizes, expansion depth, and query complexity.

Prevent sensitive fields from entering public OData EDM models.

Do not expose arbitrary navigation properties or unrestricted entity graphs.

Keep sensitive write operations outside generic OData CRUD unless explicitly approved and protected.

---

## 15. BROTLI AND GZIP COMPRESSION

Implement reusable response compression.

Requirements:

- Prefer Brotli when supported and permitted by Accept-Encoding negotiation.
- Support Gzip fallback.
- Support identity encoding when acceptable.
- Respect quality values, wildcard rules, and q=0 exclusions.
- Support JSON, OData JSON, and approved ProblemDetails responses.
- Use configuration-driven compression levels.
- Default Brotli level: Fastest.
- Default Gzip level: Fastest.
- Return correct Content-Encoding.
- Return correct Vary: Accept-Encoding.
- Prevent double compression.
- Exclude already compressed content.
- Exclude encrypted JWE payloads.
- Exclude sensitive authentication responses.
- Exclude responses containing secrets.
- Exclude unsafe reflected sensitive content.
- Disable request decompression by default.

HTTPS remains mandatory.

HTTPS response compression must be selectively enabled only for approved safe endpoints.

Implement compression security tests, negotiation tests, exclusion tests, and performance benchmarks.

---

## 16. TRANSACTION MANAGEMENT

Implement complete reusable transaction infrastructure.

Include:

- Explicit transaction boundaries.
- Automatic rollback.
- Atomic business audit.
- Optimistic concurrency.
- Transient failure handling.
- Bounded retry.
- Deadlock recovery.
- Idempotent operations.
- Transaction receipts.
- Uncertain commit reconciliation.
- Transactional outbox.
- Transactional inbox.

Retry only when the operation is safe and the previous transaction outcome is known or reconciled.

Do not blindly retry uncertain commits.

Do not introduce distributed transactions unless explicitly required and approved.

Preserve business consistency between database changes, audit records, and outbox events.

---

## 17. DYNAMIC WORKFLOW AND APPROVAL ENGINE

Implement a reusable workflow engine.

Include:

- Workflow definitions.
- Workflow versioning.
- Workflow publishing.
- Version-pinned workflow instances.
- Multi-stage approval.
- Sequential approval.
- Parallel approval.
- All approval policy.
- Any approval policy.
- Quorum approval policy.
- Conditional routing.
- Dynamic approver resolution.
- Delegation.
- Escalation.
- Segregation of duties.
- SLA monitoring.
- Approval notifications.
- Workflow cancellation.
- Immutable approval history.
- Optimistic concurrency.
- Duplicate action prevention.
- Transactional outbox integration.

Separate approval completion from business transaction completion.

Never automatically approve human approval tasks.

Keep consumer-specific business handlers outside BackendCore.

Use approved policy interfaces for consumer-specific workflow behavior.

---

## 18. BACKGROUND WORKER AND DURABLE QUEUE

Implement a dedicated .NET Worker Service.

Include:

- Durable SQL job queue.
- Scheduled jobs.
- Job registration.
- Job execution history.
- Transactional outbox processing.
- Transactional inbox processing.
- Notification processing.
- Approval SLA processing.
- Security alert processing.
- Retry with exponential backoff and jitter.
- Distributed job leases.
- Lease renewal.
- Crash recovery.
- Dead Letter Queue.
- Authorized job reconciliation.
- Idempotent consumers.
- Graceful shutdown.
- Worker heartbeat.
- Worker health monitoring.

Do not use an in-memory queue as the authoritative production queue.

Support multiple Worker instances safely.

Use at-least-once processing with explicit idempotency guarantees.

Do not claim exactly-once external delivery without verified provider guarantees.

Do not introduce RabbitMQ or Kafka unnecessarily.

---

## 19. NOTIFICATION, EMAIL, SMS, AND INTEGRATION

Implement reusable infrastructure for:

- Application settings.
- Notification settings.
- Notification templates.
- Email templates.
- SMS templates.
- Notification delivery.
- Provider selection.
- Integration HTTP clients.
- Timeout handling.
- Safe retry policies.
- Rate limit handling.
- Correlation IDs.
- Integration history.
- Provider response validation.
- Delivery receipts.
- Failure handling.
- Reprocessing.

Support configuration-driven provider adapters for applicable services:

- SMTP.
- Amazon SES.
- AWS SMS services.
- Azure Communication Services.
- Twilio.

Use supported provider SDKs and documented APIs.

Notification provider selection must be independent of deployment provider selection.

Provide an isolated development notification sink using synthetic data.

Never report successful external delivery without appropriate provider evidence.

Do not send actual email or SMS during automated tests unless explicitly authorized.

Protect sensitive notification payloads and authentication messages.

---

## 20. LOGGING, AUDIT, AND OBSERVABILITY

Implement:

- Serilog structured logging.
- Application logging.
- Request logging.
- Response logging.
- Error logging.
- Business audit trail.
- Security audit trail.
- Integration logging.
- OpenTelemetry metrics.
- OpenTelemetry distributed tracing.
- OpenTelemetry log export.
- Health endpoints.
- Readiness endpoints.
- Retention policies.

Instrument:

- API requests.
- OData queries.
- Database operations.
- Authentication.
- MFA.
- Authorization.
- JWE processing.
- Compression.
- Transactions.
- Workflow processing.
- Background jobs.
- Notification delivery.
- External integrations.

Provide a self-hosted observability stack:

- OpenTelemetry Collector.
- Prometheus.
- Grafana Tempo.
- Grafana Loki.
- Grafana Dashboard.

Provide:

- Collector configuration.
- Grafana datasource provisioning.
- Dashboard provisioning.
- Alert rules.
- Persistent storage.
- Configurable retention.
- Restricted monitoring access.

Include monitoring for:

- Request throughput.
- Response duration.
- Error rate.
- Database latency.
- Authentication failure rate.
- MFA failure rate.
- Queue depth.
- Worker heartbeat.
- Job retry rate.
- Dead Letter Queue count.
- Workflow SLA.
- Notification failures.
- Transaction rollback.
- Audit persistence failures.

Never export passwords, OTPs, recovery codes, JWTs, JWE plaintext, encryption keys, sensitive employee information, or sensitive SQL parameters.

OpenTelemetry must not replace durable business and security audit records.

Keep telemetry outside Domain business logic.

---

## 21. EF CORE MIGRATIONS AND DATABASE OPERATIONS

Generate actual EF Core migrations using the EF CLI after successful compilation.

Implement:

- Design-time DbContext factories.
- Initial migrations.
- Incremental migrations.
- Migration designer files.
- Model snapshots.
- Independent migration history where required.
- Idempotent seeders.
- Migration SQL scripts.
- Migration bundles.
- Pending model change checks.
- Database indexes.
- Foreign keys.
- Unique constraints.
- Filtered indexes.
- Database backup procedures.
- Database restore procedures.
- Upgrade verification.

Do not fabricate migration files or snapshots.

Do not use EnsureCreated as a substitute for migrations.

Do not automatically apply migrations during production API startup.

Use a dedicated migration identity separate from API and Worker runtime identities.

Apply reviewed migrations only to authorized development databases.

Verify:

- Fresh database creation.
- Migration execution.
- Repeated idempotent script execution.
- Upgrade compatibility.
- Seeder idempotency.
- Database constraints.
- Tenant isolation.
- Backup and restore.

Preserve existing data.

Never execute destructive database changes without explicit authorization.

---

## 22. DOCKER DEVELOPMENT ENVIRONMENT

Inspect and complete the existing Docker Compose configuration.

Provide a working local development environment containing:

- SQL Server Developer Edition.
- BackendCore Enterprise API.
- BackendCore Worker.

Provide an optional observability profile containing:

- OpenTelemetry Collector.
- Prometheus.
- Grafana Tempo.
- Grafana Loki.
- Grafana.

Implement:

- Multi-stage Dockerfiles.
- Non-root application containers.
- Configurable environment variables.
- Persistent database volumes.
- Local TLS configuration.
- Internal networking.
- Health checks.
- Service readiness.
- Separate API and Worker credentials.
- Least-privilege database accounts.
- Explicit Asia/Jakarta business timezone.
- Secure mounted secrets.
- Graceful shutdown.

Bind development ports to localhost by default.

Do not publicly expose SQL Server or monitoring administration interfaces.

Do not use the SQL Server sa account as the application runtime identity.

Do not automatically delete existing containers containing persistent data or remove database volumes.

Provide repeatable database bootstrap, migration, seeding, and startup procedures.

---

## 23. MULTI-PROVIDER DEPLOYMENT

BackendCore must support three independent deployment targets:

1. Docker Self-hosted.
2. Amazon Web Services.
3. Microsoft Azure.

All three deployment capabilities are mandatory.

Deploying to all three simultaneously is not required.

The developer must be able to freely select a deployment target for each application and environment.

Use a Build Once, Deploy Anywhere strategy.

Use:

- One source code repository.
- Shared Domain and Application logic.
- Shared EF Core models.
- Shared API contracts.
- Shared verified container images.
- Provider-specific Infrastructure adapters.
- Provider-specific deployment configuration.

Do not create three separate application implementations.

Do not require AWS infrastructure when deploying to Azure or Docker.

Do not require Azure infrastructure when deploying to AWS or Docker.

### Docker Self-hosted

Implement:

- Docker Compose development configuration.
- Docker Compose production configuration.
- Enterprise API container.
- Dedicated Worker container.
- SQL Server connectivity.
- Nginx reverse proxy.
- TLS configuration.
- Persistent volumes.
- Secure mounted secrets.
- Grafana observability stack.
- Backup and restore.
- Health verification.
- Deployment rollback.

Support local development, VPS, and on-premise deployment.

Use appropriately licensed SQL Server editions for production.

### AWS

Use Terraform for Infrastructure as Code.

Implement deployment modules for:

- VPC.
- Public and private subnets as appropriate.
- ECS Fargate Enterprise API.
- ECS Fargate Worker.
- Amazon ECR.
- Application Load Balancer.
- Amazon RDS for SQL Server.
- AWS Secrets Manager.
- Least-privilege IAM task roles.
- AWS Certificate Manager.
- CloudWatch Logs.
- CloudWatch Metrics.
- OpenTelemetry integration.
- Distributed tracing.
- Configurable autoscaling.
- Database backup and recovery.
- Deployment rollback.

Keep databases and internal services private.

Use workload identities instead of hardcoded AWS credentials.

### Azure

Use Terraform for Infrastructure as Code.

Implement deployment modules for:

- Azure Resource Group.
- Virtual Network.
- Private networking.
- Azure Container Apps Enterprise API.
- Azure Container Apps Worker.
- Azure Container Registry.
- Azure SQL Database or compatible SQL Server alternative.
- Azure Key Vault.
- Managed Identity.
- Azure Monitor.
- Application Insights.
- Log Analytics.
- OpenTelemetry integration.
- Managed TLS certificates.
- Configurable autoscaling.
- Database backup and recovery.
- Deployment rollback.

Verify SQL Server feature compatibility before selecting Azure SQL Database.

Use Azure SQL Managed Instance or SQL Server on Azure VM if required by approved database capabilities.

Keep databases and administrative interfaces private.

### Shared Deployment Controls

Implement:

- Environment isolation.
- Development environment.
- Staging environment.
- Production environment.
- Secret management.
- Least-privilege access.
- HTTPS.
- Health and readiness checks.
- Controlled migration deployment.
- Database seeding.
- Logging.
- Distributed tracing.
- Metrics.
- Background processing.
- Graceful shutdown.
- Rolling deployment where supported.
- Backup and restore.
- Rollback.
- Security scanning.
- Deployment smoke tests.

Use GitHub Actions with separate deployment workflows and environment approval gates.

Use OIDC federation for cloud CI/CD authentication where supported.

Promote immutable verified container images between environments.

Protect Terraform state with encryption and restricted access.

Never automatically provision paid cloud resources or execute Terraform apply without explicit authorization.

---

## 24. UNIFIED DEPLOYMENT MANAGER

Create:

- scripts/Deploy.ps1
- scripts/Deploy-Docker.ps1
- scripts/Deploy-AWS.ps1
- scripts/Deploy-Azure.ps1
- scripts/Verify-Deployment.ps1

The unified deployment manager must support:

- Provider: Docker, AWS, Azure.
- Environment: Development, Staging, Production.
- Plan mode.
- Apply mode.
- Prerequisite validation.
- Configuration validation.
- Deployment approval.
- Health verification.
- Sanitized execution reports.

If no provider is supplied, display an interactive deployment selection menu.

Default to Plan mode.

Example commands:

.\scripts\Deploy.ps1 -Provider Docker -Environment Development -Plan

.\scripts\Deploy.ps1 -Provider AWS -Environment Production -Plan

.\scripts\Deploy.ps1 -Provider Azure -Environment Production -Plan

Require explicit authorization before paid infrastructure provisioning or production changes.

Do not execute production deployment automatically.

---

## 25. AUTOMATED TESTING

Implement and execute meaningful tests for:

- Domain business rules.
- Application services.
- Clean Architecture dependencies.
- EF Core mappings.
- Database migrations.
- Database seeders.
- Company CRUD.
- Employee CRUD.
- Tenant isolation.
- Company isolation.
- Authentication.
- Authorization.
- Refresh token rotation.
- Session revocation.
- Account lockout.
- TOTP enrollment and verification.
- Email OTP.
- SMS OTP.
- Recovery Codes.
- MFA policy enforcement.
- Trusted Device Management.
- Passkey integration.
- Step-up authentication.
- Authentication challenge concurrency.
- Sensitive data protection.
- JWE processing.
- Replay protection.
- OData restrictions.
- Compression negotiation.
- Compression exclusions.
- Transactions.
- Rollback.
- Optimistic concurrency.
- Idempotency.
- Workflow transitions.
- Approval policies.
- Background job execution.
- Worker crash recovery.
- Distributed leases.
- Retry behavior.
- Dead Letter Queue.
- Notification provider contracts.
- Integration contracts.
- Sensitive data redaction.
- OpenTelemetry instrumentation.
- Health checks.
- Docker smoke tests.

Use disposable databases and synthetic test data.

Do not use real employee records or production credentials.

Do not suppress failing tests.

Do not remove security assertions to make tests pass.

Use bounded, authorized local testing environments.

---

## 26. SSDLC AND CI/CD

Implement all approved Secure Software Development Lifecycle requirements.

Include:

- Threat modeling.
- Secure architecture review.
- Secure coding standards.
- Automated build pipeline.
- Unit test pipeline.
- Integration test pipeline.
- Architecture testing.
- Static Application Security Testing.
- Software Composition Analysis.
- Secret scanning.
- Authorized passive application security testing.
- Dependency vulnerability checks.
- Container image scanning.
- Infrastructure configuration scanning.
- SBOM generation.
- Release security gates.
- Security remediation tracking.
- Private NuGet packaging.
- Deployment approval gates.
- Rollback documentation.

Use reviewed dependency versions and immutable CI references where required.

Follow the approved vulnerability severity policy from SKILL.md.

Do not bypass security gates.

Do not scan unrelated external systems.

Do not publish packages or deploy to production without explicit authorization.

---

## 27. DEVELOPER EXPERIENCE

Create or update:

- README.md
- START-HERE.md
- PRD.md
- SKILL.md
- AGENTS.md
- RULES.md
- HANDOFF.md
- FLOWCHART.md
- IMPLEMENTATION-STATUS.md
- REQUIREMENTS-TRACEABILITY.md
- VERIFICATION-EVIDENCE.md
- DOCKER-README.md
- AWS-DEPLOYMENT.md
- AZURE-DEPLOYMENT.md
- MFA-REQUIREMENTS.md
- Database ERD
- API documentation
- Architecture documentation
- Security documentation
- Backup and restore documentation
- VS Code tasks
- VS Code debug configuration

Place the canonical coding agent skill in:

.agents/skills/backendcore-ssdlc/SKILL.md

Keep the canonical skill synchronized with approved requirements.

Provide Windows PowerShell-compatible development scripts.

Create:

- scripts/Start-Development.ps1
- scripts/Stop-Development.ps1
- scripts/Build.ps1
- scripts/Test.ps1
- scripts/Bootstrap-Database.ps1
- scripts/Migrate-Database.ps1
- scripts/Seed-Database.ps1
- scripts/Verify-Development.ps1

Provide a repeatable one-command local startup workflow.

The startup script must:

1. Validate prerequisites.
2. Validate environment configuration.
3. Restore dependencies.
4. Build the solution.
5. Start the local SQL Server container.
6. Wait for database readiness.
7. Bootstrap authorized development database accounts.
8. Apply reviewed development migrations.
9. Execute idempotent seeders.
10. Start Enterprise API.
11. Start Worker.
12. Optionally start observability services.
13. Execute smoke tests.
14. Report actual service health and URLs.

Target commands:

.\scripts\Start-Development.ps1

.\scripts\Start-Development.ps1 -Observability

Never expose generated secrets in logs or documentation.

Use isolated development credentials and synthetic seed data.

---

## 28. IMPLEMENTATION SEQUENCE

Execute the implementation in dependency order.

Phase 01 — Workspace inspection, requirements traceability, and dependency validation.

Phase 02 — Clean Architecture solution and project boundaries.

Phase 03 — Domain entities and shared foundation.

Phase 04 — EF Core configuration and database foundation.

Phase 05 — Generic Repository, Generic Service, and Transaction Manager.

Phase 06 — Identity Management and token lifecycle.

Phase 07 — Complete MFA, TOTP, Email OTP, SMS OTP, Recovery Codes, Enrollment, Enforcement Policy, and Trusted Device Management.

Phase 08 — Passkey, Step-up Authentication, and external Identity Provider integration.

Phase 09 — Authorization, Permission Management, and Navigation.

Phase 10 — Company and Employee modules.

Phase 11 — REST API, OData, API versioning, and OpenAPI.

Phase 12 — Advanced Security, JWE, data protection, and compression.

Phase 13 — Logging, Audit, and OpenTelemetry.

Phase 14 — Dynamic Workflow and Approval Engine.

Phase 15 — Durable Queue and Background Worker.

Phase 16 — Notification, Email, SMS, Settings, and Integration.

Phase 17 — Complete EF migrations, seeders, and database verification.

Phase 18 — Docker Compose development and production environments.

Phase 19 — Grafana observability stack.

Phase 20 — AWS Terraform deployment infrastructure.

Phase 21 — Azure Terraform deployment infrastructure.

Phase 22 — Unified Deployment Manager.

Phase 23 — Automated testing and security verification.

Phase 24 — CI/CD, SSDLC, and Private NuGet packaging.

Phase 25 — Full startup verification and stabilization.

Generate and verify migrations incrementally when database models become stable.

Continue through all phases without stopping at planning or scaffolding.

---

## 29. MANDATORY FINAL VERIFICATION

Before declaring implementation complete, execute all applicable verification commands.

Include:

- dotnet restore
- dotnet build -c Release
- dotnet test -c Release
- dotnet format --verify-no-changes
- Architecture Tests
- EF Core pending model change checks
- Migration generation verification
- Fresh database migration verification
- Database upgrade verification
- Seeder verification
- Docker Compose configuration validation
- Docker image build
- Docker container startup
- API health checks
- Worker processing checks
- Database connectivity checks
- Authentication smoke tests
- MFA smoke tests
- Authorization smoke tests
- Company and Employee API smoke tests
- OData smoke tests
- Compression smoke tests
- Workflow smoke tests
- Observability smoke tests
- Security and dependency checks
- Terraform fmt
- Terraform validate

Generate AWS and Azure Terraform plans only when authorized cloud configuration is available.

Do not execute Terraform apply without explicit authorization.

Fix actual failures and rerun verification.

Never claim a command passed unless it was executed successfully.

Record skipped tests, missing dependencies, unavailable providers, and unverified requirements explicitly.

---

## 30. REQUIREMENT STATUS AND EVIDENCE

Maintain a persistent requirement traceability matrix.

Use the following statuses:

- NOT_STARTED
- IN_PROGRESS
- IMPLEMENTED
- VERIFIED
- BLOCKED
- DEFERRED

For each requirement record:

- Requirement ID.
- Description.
- Implementation status.
- Source file references.
- Test file references.
- Commands executed.
- Build results.
- Test results.
- Migration results.
- Runtime results.
- Remaining blockers.
- Next implementation task.

IMPLEMENTED does not mean VERIFIED.

Do not mark a requirement VERIFIED without actual supporting evidence.

Maintain IMPLEMENTATION-STATUS.md, HANDOFF.md, REQUIREMENTS-TRACEABILITY.md, and VERIFICATION-EVIDENCE.md throughout implementation.

Use these files to resume work after context limits or session interruptions.

---

## 31. DEFINITION OF DONE

BackendCore is complete only when:

- All active mandatory requirements have concrete implementations.
- Clean Architecture dependency rules are enforced.
- All mandatory services are registered.
- The complete solution compiles.
- Required automated tests pass.
- All ten active database schemas are implemented.
- Actual EF migrations and model snapshots exist.
- A fresh development database can be initialized.
- Company and Employee APIs work.
- Identity and Authorization work.
- MFA methods and policies work according to configuration.
- Authentication assurance is enforced.
- Security controls remain enabled.
- Brotli and Gzip work on approved responses.
- Workflow and Approval Engine work.
- Transaction rollback and reconciliation work.
- Worker processes durable jobs.
- Docker Compose starts the documented local environment.
- OpenTelemetry and monitoring are verified.
- Docker deployment configuration is validated.
- AWS deployment infrastructure is implemented and validated.
- Azure deployment infrastructure is implemented and validated.
- Unified Deployment Manager is implemented.
- One-command development startup works.
- Documentation is complete.
- Requirement traceability is complete.
- Verification evidence is complete.

External provider integration and cloud deployment verification may remain BLOCKED when required credentials or authorization are unavailable.

Do not describe blocked capabilities as verified.

Do not claim production readiness while mandatory production verification remains unresolved.

---

## 32. FINAL REPORT

At the end of implementation, provide:

1. Implementation summary.
2. Actual solution structure.
3. Requirement completion matrix.
4. Build results.
5. Automated test results.
6. EF migration results.
7. Database initialization results.
8. Docker runtime results.
9. API endpoint documentation.
10. Authentication and MFA verification results.
11. Worker verification results.
12. OpenTelemetry verification results.
13. Docker deployment readiness.
14. AWS deployment readiness.
15. Azure deployment readiness.
16. Security verification results.
17. Local startup commands.
18. Service URLs.
19. Remaining blockers.
20. Recommended next implementation task.

Communicate with the developer in Bahasa Indonesia.

Use English for source code, technical identifiers, database objects, API contracts, configuration keys, and technical documentation.

Begin now.

Inspect the actual workspace, read the approved requirement files, execute Phase 01, and continue implementing the complete BackendCore solution.

Do not return a plan only.

Do not stop at scaffolding.

Deliver actual working source code and verified implementation evidence.