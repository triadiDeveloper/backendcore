[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    # Always build the current source with locked restore and the vulnerability audit enabled.
    & $PSScriptRoot/Build.ps1
    $reportLines = & dotnet list BackendCore.slnx package --vulnerable --include-transitive --no-restore --format json --output-version 1
    if ($LASTEXITCODE -ne 0) { throw 'Dependency vulnerability scan failed; no security pass is reported.' }
    $report = ($reportLines -join [Environment]::NewLine) | ConvertFrom-Json
    if ($report.version -ne 1 -or @($report.projects | Where-Object { $null -ne $_ }).Count -eq 0) {
        throw 'Dependency scan returned an unsupported or empty report.'
    }
    # NuGet may return successful process status while recording source errors in JSON logs.
    if (@($report.logs | Where-Object { $_.level -in @('error', 'warning') }).Count -gt 0) {
        throw 'Dependency scan reported incomplete source data; no security pass is reported.'
    }
    $findings = @()
    foreach ($project in $report.projects) {
        foreach ($framework in $project.frameworks) {
            foreach ($package in @($framework.topLevelPackages) + @($framework.transitivePackages)) {
                if ($null -ne $package -and @($package.vulnerabilities | Where-Object { $null -ne $_ }).Count -gt 0) {
                    $findings += $package
                }
            }
        }
    }
    $outputDirectory = Join-Path $PWD 'artifacts/security'
    New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
    $report | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath (Join-Path $outputDirectory 'dependencies.json') -Encoding utf8
    if ($findings.Count -gt 0) { throw "Dependency security gate failed: $($findings.Count) package findings. See artifacts/security/dependencies.json." }
    Write-Output 'Dependency audit PASS. This does not replace SAST, secret scanning or runtime security acceptance.'
} finally { Pop-Location }
