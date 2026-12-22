[CmdletBinding()]
param([uri]$BaseUri = 'https://localhost:7154')
$ErrorActionPreference = 'Stop'
if ($BaseUri.Scheme -ne 'https' -or -not $BaseUri.IsLoopback) { throw 'Development verification requires a loopback HTTPS URI.' }
foreach ($endpoint in @('/health/live', '/health/ready')) {
    $target = [uri]::new($BaseUri, $endpoint)
    $response = Invoke-WebRequest -Uri $target -TimeoutSec 10 -UseBasicParsing
    if ($response.StatusCode -ne 200) { throw "Health check failed: $endpoint" }
    Write-Output "$endpoint PASS"
}
