# LocalDB Code First and automated verification

Target authorized by the user: `(localdb)\MSSQLLocalDB`, database `BackendCore`.
Use integrated Windows authentication, `Encrypt=True`, `TrustServerCertificate=False`,
`Pooling=False`, and `MultipleActiveResultSets=False`. The verification script sets a distinct
application name and bounded connection/command timeouts. Runtime and production settings
are unchanged. No certificate installation or TLS bypass is performed.

## Current execution result

On 2026-12-22, `SqlLocalDB info MSSQLLocalDB` reported that its instance registry configuration
was inaccessible from the executing Windows process. `sqlcmd -E -N` also failed with client
encryption/Schannel `No credentials are available in the security package` errors. This does
not establish that the user's instance or database is missing or misconfigured.

`scripts/Verify-LocalDb.ps1 -Action Inspect` failed at encrypted connection preflight. No SQL
query completed, no application rows were inspected, and no database was created/migrated.
The latest complete build still fails NU1900 because the NuGet vulnerability feed cannot be
loaded. LocalDB availability alone does not remove that independent build/tooling blocker.

## Execution sequence

Run from the repository root in a Windows session that can access the specified LocalDB
instance and has trusted SQL TLS and NuGet HTTPS access:

```powershell
.\scripts\Verify-LocalDb.ps1 -Action Inspect
.\scripts\Verify-LocalDb.ps1 -Action Plan
```

Inspect is read-only: it checks instance access and database/object/encryption metadata.
Plan builds current source with locked restore/security audit, restores the pinned EF CLI,
rejects pending model changes and exports idempotent module SQL into `artifacts/migrations`.
Neither action applies migrations or creates a database.

Known migration gaps must be resolved before Plan can pass: incremental Identity, Security
and Audit models; Employee CLR naming snapshots in owning/excluded models as reported by EF;
initial Jobs migration. Generate real artifacts through the pinned EF CLI after a successful
current-source build. Inspect actual Up/Down operations and SQL mappings; preserve existing
initial migrations and physical Employee column/index names. Rebuild after generation and
repeat Plan. Do not fabricate migrations/snapshots or use old binaries.

Review every exported SQL file against the existing database and migration histories. If an
existing database has unrelated/unrecognized objects or migration history, reconcile ownership
before applying. Preserve data; no automatic drop/reset or downgrade is provided. After review:

```powershell
.\scripts\Verify-LocalDb.ps1 -Action ApplyAndTest
```

ApplyAndTest requires prior exported SQL. It rebuilds/rechecks the models, verifies SQL hashes
against the prior plan and rejects destructive statements before applying any module. It invokes
EF `database update` for Identity, Organization, Authorization, Security, HumanResource, Audit
and Jobs, followed by the existing complete automated suite plus new LocalDB tests. EF may
create the specifically authorized `BackendCore` database if absent. Modules commit independently;
a later failure can leave earlier modules applied. Inspect module histories before retrying.
The script never automatically reverses prior migrations.

The two connection environment variables are process-scoped and restored in `finally`.
No connection string is committed to application settings or printed by the script.
TRX output uses a unique `artifacts/tests/localdb-*` directory. Local verification rejects
failed/skipped results and requires all three LocalDbPersistenceTests to pass.

## SQL test coverage and boundaries

`tests/BackendCore.Tests/LocalDbPersistenceTests.cs` adds:

1. Company/Employee persistence, RowVersion, audit metadata and joint transaction rollback.
2. Tenant query isolation and employee filtering when the parent company becomes inactive.
3. Stale RowVersion rejection, preservation of the newer value and absence of a failed-update audit.

Synthetic rows use random tenant/user identifiers. Test transactions are disposed without
commit; no cleanup deletion, database reset or application-data enumeration is used.
Without explicit LocalDB configuration, ordinary unit runs report these SQL cases as skipped;
that does not count as SQL acceptance. The local script supplies the approved connection and
rejects skips. These new tests have not compiled or executed in the current environment.

Passing available automated tests would still not prove unimplemented features, complete
authentication/MFA/JWE, provider delivery, hardware authenticators, multi-replica SQL/Worker
crash behavior, cloud deployments or all 25-phase acceptance. Release remains HOLD until
each requirement has its own actual evidence.
