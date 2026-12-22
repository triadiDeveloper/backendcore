# BackendCore 0.1.0-alpha.12

Enterprise .NET 10 foundation under implementation. **Release HOLD; all 25 phases are not complete.**

Canonical requirements: [.agents/skills/backendcore-ssdlc/IMPLEMENTATION-PROMPT.md](.agents/skills/backendcore-ssdlc/IMPLEMENTATION-PROMPT.md).
Read [HANDOFF.md](HANDOFF.md), [status](IMPLEMENTATION-STATUS.md),
[traceability](REQUIREMENTS-TRACEABILITY.md) and [verification evidence](VERIFICATION-EVIDENCE.md).

```powershell
.\scripts\Build.ps1
.\scripts\Test.ps1
.\scripts\Verify-Migrations.ps1 -GenerateSql
```

SDK 10.0.403 and EF CLI are pinned. Locked restore and vulnerability audit must pass.
The current environment cannot access NuGet vulnerability data; latest build/test is blocked.
Do not suppress audit warnings or treat old test binaries as latest verification.

Projects: Domain, Application, Infrastructure, Security, EnterpriseApi, Worker and BackendCore.Tests.
OData and remaining capabilities are not complete. Last successful test run: 34 passed; later
queue/Worker, session and configuration changes remain unverified.

For a health-only local API, with a trusted development HTTPS certificate:

```powershell
dotnet run --project hosts/BackendCore.EnterpriseApi --no-launch-profile --urls https://localhost:7154
```

Without SQL/identity configuration, `/health/live` returns 200 and `/health/ready` returns 503.
`/health` and `/ready` remain aliases. Liveness does not imply operational readiness.
Configured REST reads are `/api/v1/companies/`, `/api/v1/companies/{id}` and
`/api/v1/companies/{companyId}/employees`. They require a validated JWT, current SQL-backed
session, adequate assurance and live permissions/company grants. System info also requires
authentication. Business writes, OData and authentication/MFA endpoints remain pending.

Compose starts SQL Server Developer on loopback with persistent `sql-data`; API/Worker use opt-in
profiles. Create an isolated `.env` from `.env.example`. Never use SA as application identity.
Place separate runtime configuration files in `local-secrets/api/config/` and
`local-secrets/worker/config/`, one file per key with `__` separators. Required API files:
`ConnectionStrings__BackendCore`, `Authentication__Authority`, `Authentication__Audience`,
`Kestrel__Certificates__Default__Password`. Mount the HTTPS certificate at
`local-secrets/api/api.pfx`. Worker needs its own `ConnectionStrings__BackendCore`.
Never commit these files or share their contents.

Provision trusted SQL Server certificates/CA, reviewed migrations through a separate deployment
principal, restricted runtime grants and IdP/session/company access before enabling profiles.
Startup currently supports pre-provisioned dependencies; fresh bootstrap/seeding and complete
end-to-end startup remain unfinished. API and Worker do not apply migrations at startup.

```powershell
docker compose config --quiet
.\scripts\Start-Development.ps1
.\scripts\Stop-Development.ps1
```

Do not remove persistent volumes. Terraform/cloud deployment, provider integration, observability,
security scanners and release governance remain unfinished; see the traceability matrix.

Native Passkey/WebAuthn enrollment and explicit device binding source is available behind
`Identity:Mode=Native`, with dedicated key/certificate/RP/origin configuration and approved account
ownership/permissions. This supports authenticator verification such as Face ID, Touch ID or Windows
Hello without biometric storage. It does not identify the biometric modality or complete native login.
See [passkey/device integration](docs/security/PASSKEYS-AND-DEVICES.md) and
[browser client](samples/passkeys/client.mjs). New source/migrations/browser verification remains pending.
