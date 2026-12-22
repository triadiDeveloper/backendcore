[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$workspaceRoot = Split-Path $PSScriptRoot -Parent
Push-Location $workspaceRoot
try {
    foreach ($tool in @('dotnet', 'docker')) { Get-Command $tool -ErrorAction Stop | Out-Null }
    if (-not (Test-Path -LiteralPath '.env')) { throw 'Create .env from .env.example with isolated development settings.' }
    foreach ($item in @('local-secrets/api/api.pfx', 'local-secrets/api/config/ConnectionStrings__BackendCore',
        'local-secrets/api/config/Authentication__Authority', 'local-secrets/api/config/Authentication__Audience',
        'local-secrets/api/config/Kestrel__Certificates__Default__Password', 'local-secrets/worker/config/ConnectionStrings__BackendCore')) {
        if (-not (Test-Path -LiteralPath $item -PathType Leaf)) { throw "Required development configuration file missing: $item" }
    }
    & docker info --format '{{.ServerVersion}}'
    if ($LASTEXITCODE -ne 0) { throw 'Docker daemon unavailable.' }
    & docker compose --profile api --profile worker config --quiet
    if ($LASTEXITCODE -ne 0) { throw 'Compose configuration invalid.' }
    & $PSScriptRoot/Test.ps1
    & $PSScriptRoot/Verify-Migrations.ps1 -NoBuild
    & docker compose up --detach --wait --wait-timeout 180 sqlserver
    if ($LASTEXITCODE -ne 0) { throw 'SQL Server did not become healthy within the startup deadline.' }
    # Bootstrap credentials, trusted SQL certificates and reviewed migrations must be provisioned beforehand.
    # This command does not infer permission to alter an existing database or grant access.
    & docker compose --profile api --profile worker build
    if ($LASTEXITCODE -ne 0) { throw 'Container build failed.' }
    & docker compose --profile api --profile worker up --detach --no-build api worker
    if ($LASTEXITCODE -ne 0) { throw 'Application containers did not start.' }
    $deadline = [DateTimeOffset]::UtcNow.AddSeconds(90)
    $healthy = $false
    while ([DateTimeOffset]::UtcNow -lt $deadline) {
        try { & $PSScriptRoot/Verify-Development.ps1; $healthy = $true; break }
        catch { Start-Sleep -Seconds 2 }
    }
    if (-not $healthy) { throw 'API readiness failed. Inspect sanitized local logs and provision reviewed migrations and trusted SQL TLS.' }
    Write-Output 'Development API health verified at https://localhost:7154. Worker processing still requires a registered authorized handler.'
} finally { Pop-Location }
