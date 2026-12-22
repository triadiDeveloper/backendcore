[CmdletBinding()]
param([switch]$GenerateSql, [switch]$NoBuild)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    if (-not $NoBuild) { & $PSScriptRoot/Build.ps1 }
    & dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'Pinned EF tool restore failed.' }
    if ($GenerateSql) { New-Item -ItemType Directory -Path artifacts/migrations -Force | Out-Null }
    foreach ($module in @('Identity', 'Authorization', 'Security', 'Organization', 'HumanResource', 'Audit', 'Jobs')) {
        & dotnet ef migrations has-pending-model-changes --context "${module}DbContext" --project src/BackendCore.Infrastructure -c Release --no-build
        if ($LASTEXITCODE -ne 0) { throw "Migration drift detected or check failed: $module" }
        if ($GenerateSql) {
            & dotnet ef migrations script --idempotent --context "${module}DbContext" --project src/BackendCore.Infrastructure -c Release --no-build --output "artifacts/migrations/$module.sql"
            if ($LASTEXITCODE -ne 0) { throw "Migration SQL generation failed: $module" }
        }
    }
} finally { Pop-Location }
