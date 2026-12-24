param(
    [string]$CoverageRoot = ""
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($CoverageRoot)) {
    $timestamp = [DateTime]::UtcNow.ToString("yyyyMMdd-HHmmss")
    $suffix = [guid]::NewGuid().ToString("N").Substring(0, 8)
    $CoverageRoot = Join-Path "artifacts" "pr-validation-coverage-$timestamp-$suffix"
}

if (Test-Path $CoverageRoot) {
    $existingItem = Get-ChildItem -Path $CoverageRoot -Force | Select-Object -First 1
    if ($null -ne $existingItem) {
        throw "Coverage root '$CoverageRoot' is not empty. Choose a unique root or prepare an empty directory; coverage history must not be reused."
    }
}
else {
    New-Item -ItemType Directory -Force -Path $CoverageRoot | Out-Null
}

$startedAt = [DateTimeOffset]::UtcNow
$manifest = [ordered]@{
    schemaVersion = 1
    runId = [guid]::NewGuid().ToString("N")
    startedAtUtc = $startedAt.ToString("o")
    startedAtUnixTime = $startedAt.ToUnixTimeSeconds()
}

$manifestPath = Join-Path $CoverageRoot ".production-coverage-run.json"
$manifest | ConvertTo-Json -Depth 4 | Set-Content -Path $manifestPath -Encoding utf8
Write-Output $CoverageRoot
