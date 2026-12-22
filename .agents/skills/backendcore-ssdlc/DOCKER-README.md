# Docker local development — alpha.12

Copy the contents to the existing BackendCore repository root (merge ignore rules; do not overwrite unrelated rules). Compose v2.24+ required for optional env files. Docker Desktop Linux containers on x86-64; SQL Server Linux image support on other architectures must be checked. Allocate at least 4 GB for development, more for full builds. This package contains planning and deployment templates, not the application source.

## 1. Start SQL only

PowerShell:

```powershell
Copy-Item .env.example .env
# Edit .env and set a strong unique MSSQL_SA_PASSWORD before proceeding.
docker compose config --quiet
docker compose up -d sqlserver
docker compose ps
```

Connect SSMS to `localhost,14333` using local bootstrap credentials. The container health check uses local certificate trust for bootstrap only. Do not use SA for application connections. SQL is exposed only on loopback. SQL data persists in `sql-data`. Use a separate project name, database, credentials and ports for Triadi and MSA. Developer edition is nonproduction only.

## 2. Provision database and security

Restore/build actual source. Generate real migrations with EF CLI, review scripts, apply explicitly to disposable development databases using deployment principal; provision restricted runtime/admin/audit/worker accounts. Do not apply migration automatically on startup. Existing worker demo requires `_Demo` or `_CI`; API requires `_Dev`, `_Uat` or `_CI`. For shared API/worker integration use the reviewed gateway mode and appropriate database, not fake demo receipts.

API enforces encrypted SQL connections and certificate validation. Provision SQL TLS certificate matching container DNS name and trusted CA in API container; never weaken validation. Provision trusted IdP, separate Data Protection and JWE keys, step-up configuration, fingerprint key, HTTPS certificate `local-secrets/api/https.pfx` and protected key directory writable by container non-root user. Existing alpha.11 host loads certificates from LocalMachine/My; Linux needs a reviewed certificate loading adapter and trust setup before API profile can run. Do not bypass the guard. Update Dockerfiles for reviewed CA/certificate provisioning without baking private keys into image. Ensure app can resolve trusted IdP from container. No secret values in Git or build context; local env files are development-only and visible to Docker administrators. Merge `.gitignore.docker.example` into existing `.gitignore` and merge `.dockerignore` with existing rules.

## 3. Build and run opt-in profiles after prerequisites

```powershell
Copy-Item .env.api.example .env.api
Copy-Item .env.worker.example .env.worker
# Fill actual approved settings; see existing host README and SKILL.md.
docker compose --profile api build api
docker compose --profile worker build worker
# Only after migration, certificate/trust and provider setup:
docker compose --profile api up -d api
docker compose --profile worker up -d worker
docker compose ps
```

API liveness target: `https://localhost:7154/health/live` with trusted dev certificate. Readiness and worker health/heartbeat must be implemented and tested per PRD. SQL health alone does not prove migration readiness. No automatic restart loop is configured to conceal missing configuration. Inspect sanitized logs locally; never share raw secrets.

## 4. Stop without deleting data

```powershell
docker compose --profile api --profile worker down
```

Do not use `down -v` unless explicitly approved for disposable data. Back up and test restore first. Image tags are development defaults; review and pin digests for reproducible CI. Dockerfiles use actual existing host project paths; adjust only if verified project graph changes. No Docker runtime/build, SQL migration or API smoke test was executed in the authoring environment. API/worker profiles are integration templates pending the above prerequisites.
