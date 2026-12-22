[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & dotnet restore BackendCore.slnx --locked-mode
    if ($LASTEXITCODE -ne 0) { throw 'Locked restore failed, including security audit. No build success is reported.' }
    & dotnet build BackendCore.slnx -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Release build failed.' }
} finally { Pop-Location }
