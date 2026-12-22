[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & docker compose --profile api --profile worker stop
    if ($LASTEXITCODE -ne 0) { throw 'Unable to stop development services.' }
} finally { Pop-Location }
