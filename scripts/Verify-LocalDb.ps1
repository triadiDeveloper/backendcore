[CmdletBinding()]
param([ValidateSet('Inspect', 'Plan', 'ApplyAndTest')][string]$Action = 'Inspect')
$ErrorActionPreference = 'Stop'
$server = '(localdb)\MSSQLLocalDB'
$database = 'BackendCore'
$modules = @('Identity', 'Organization', 'Authorization', 'Security', 'HumanResource', 'Audit', 'Jobs')
$connection = [Environment]::GetEnvironmentVariable('BACKENDCORE_MIGRATION_CONNECTION', 'Process')
$usingConfiguredServer = -not [string]::IsNullOrWhiteSpace($connection)
if (-not $usingConfiguredServer) {
    $connection = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BackendCore;Integrated Security=True;Persist Security Info=False;Pooling=False;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Application Name=BackendCore.LocalVerification;Connect Timeout=10;Command Timeout=30'
}
$previousMigrationConnection = [Environment]::GetEnvironmentVariable('BACKENDCORE_MIGRATION_CONNECTION', 'Process')
$previousTestConnection = [Environment]::GetEnvironmentVariable('BACKENDCORE_LOCALDB_TEST_CONNECTION', 'Process')
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    Get-Command dotnet.exe -ErrorAction Stop | Out-Null
    if ($usingConfiguredServer) {
        Write-Output 'Using process-scoped BACKENDCORE_MIGRATION_CONNECTION for migration only.'
    } else {
        Get-Command SqlLocalDB.exe -ErrorAction Stop | Out-Null
    }
    $sqlcmd = @(
        'C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn\SQLCMD.EXE',
        'C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\SQLCMD.EXE'
    ) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $sqlcmd) { throw 'ODBC SQLCMD 18 or 17 is required for encrypted LocalDB preflight.' }
    if (-not $usingConfiguredServer) {
        & SqlLocalDB.exe info MSSQLLocalDB
        if ($LASTEXITCODE -ne 0) { throw 'LocalDB instance is inaccessible to this Windows process. No migration or tests were run.' }
    }
    if (-not $usingConfiguredServer) {
        $existing = & $sqlcmd -S $server -E -N -l 10 -t 30 -b -d master -h -1 -W -Q "SET NOCOUNT ON; SELECT CASE WHEN DB_ID(N'BackendCore') IS NULL THEN 0 ELSE 1 END;"
    } else {
        $existing = @('configured-server')
    }
    if (-not $usingConfiguredServer -and $LASTEXITCODE -ne 0) { throw 'Trusted encrypted LocalDB connection failed. Certificate checks will not be bypassed.' }
    $exists = ($existing -join '').Trim()
    if ($usingConfiguredServer) { $exists = '1' }
    if ($exists -notin @('0', '1')) { throw 'Unexpected database inspection output; refusing to continue.' }
    if ($exists -eq '1' -and -not $usingConfiguredServer) {
        # Inspect object metadata only; never retrieve application or authentication rows.
        & $sqlcmd -S $server -E -N -l 10 -t 30 -b -d $database -Q "SET NOCOUNT ON; SELECT s.name AS SchemaName, t.name AS TableName FROM sys.tables t INNER JOIN sys.schemas s ON s.schema_id = t.schema_id ORDER BY s.name, t.name; SELECT encrypt_option, auth_scheme FROM sys.dm_exec_connections WHERE session_id = @@SPID;"
        if ($LASTEXITCODE -ne 0) { throw 'Database metadata inspection failed.' }
    } else {
        Write-Output 'BackendCore does not exist. Inspect and Plan do not create it.'
    }
    if ($Action -eq 'Inspect') { return }

    # Apply requires an earlier Plan run and a human review of its exported SQL.
    # Hash comparison prevents applying a different migration set after that review.
    $reviewedHashes = @{}
    if ($Action -eq 'ApplyAndTest') {
        foreach ($module in $modules) {
            $path = "artifacts/migrations/$module.sql"
            if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
                throw 'Run Plan and review every generated SQL file before ApplyAndTest.'
            }
            $reviewedHashes[$module] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        }
    }
    [Environment]::SetEnvironmentVariable('BACKENDCORE_MIGRATION_CONNECTION', $connection, 'Process')
    & $PSScriptRoot/Verify-Migrations.ps1 -GenerateSql
    # Verify-Migrations builds current source, restores the pinned EF CLI and rejects model drift.
    foreach ($module in $modules) {
        $path = "artifacts/migrations/$module.sql"
        $sql = Get-Content -LiteralPath $path -Raw
        if ($sql -match '(?im)\b(DROP\s+(TABLE|COLUMN|SCHEMA|DATABASE|INDEX)|TRUNCATE\s+TABLE|DELETE\s+FROM)\b') {
            throw "Destructive SQL requires separate review/authorization: $module. Nothing has been applied."
        }
        if ($Action -eq 'ApplyAndTest' -and
            $reviewedHashes[$module] -ne (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash) {
            throw "Migration SQL changed since Plan: $module. Review the new plan before applying."
        }
    }
    if ($Action -eq 'Plan') {
        Write-Output 'Plan generated in artifacts/migrations. Review all SQL before ApplyAndTest. No database changes made.'
        return
    }
    foreach ($module in $modules) {
        & dotnet ef database update --context "${module}DbContext" --project src/BackendCore.Infrastructure -c Release --no-build --connection $connection
        if ($LASTEXITCODE -ne 0) {
            throw "Migration failed: $module. Earlier modules may have committed; inspect histories before retry. No automatic rollback or downgrade."
        }
    }
    [Environment]::SetEnvironmentVariable('BACKENDCORE_LOCALDB_TEST_CONNECTION', $connection, 'Process')
    $runId = [Guid]::NewGuid().ToString('N')
    $results = "artifacts/tests/localdb-$runId"
    & dotnet test BackendCore.slnx -c Release --no-build --no-restore --logger 'trx;LogFileName=localdb.trx' --results-directory $results
    if ($LASTEXITCODE -ne 0) { throw 'Test suite failed. Review the LocalDB TRX report.' }
    [xml]$trx = Get-Content -LiteralPath "$results/localdb.trx" -Raw
    $counters = $trx.SelectSingleNode("//*[local-name()='Counters']")
    $sqlResults = $trx.SelectNodes("//*[local-name()='UnitTestResult']") | Where-Object { $_.testName -match 'LocalDbPersistenceTests\.' }
    if ($null -eq $counters -or [int]$counters.notExecuted -ne 0 -or
        [int]$counters.failed -ne 0 -or [int]$counters.total -lt 3 -or
        @($sqlResults).Count -lt 3 -or @($sqlResults | Where-Object { $_.outcome -ne 'Passed' }).Count -gt 0) {
        throw 'Incomplete test execution; LocalDB acceptance requires the SQL tests and no failed/skipped tests.'
    }
    Write-Output 'Available automated suite PASS, including LocalDB persistence tests. This is not acceptance of unimplemented features, real providers or biometric hardware.'
} finally {
    [Environment]::SetEnvironmentVariable('BACKENDCORE_MIGRATION_CONNECTION', $previousMigrationConnection, 'Process')
    [Environment]::SetEnvironmentVariable('BACKENDCORE_LOCALDB_TEST_CONNECTION', $previousTestConnection, 'Process')
    Pop-Location
}
