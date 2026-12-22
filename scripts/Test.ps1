[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & $PSScriptRoot/Build.ps1
    & dotnet test BackendCore.slnx -c Release --no-build --no-restore --logger 'trx;LogFileName=backendcore.trx' --results-directory artifacts/tests
    if ($LASTEXITCODE -ne 0) { throw 'Automated tests failed.' }
} finally { Pop-Location }
