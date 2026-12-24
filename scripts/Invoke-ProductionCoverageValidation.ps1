param(
    [string]$CoverageRoot = "",
    [string]$OutputJsonPath = ""
)

$ErrorActionPreference = "Stop"

$prepareScript = Join-Path $PSScriptRoot "New-ProductionCoverageRun.ps1"
if ([string]::IsNullOrWhiteSpace($CoverageRoot)) {
    $preparedCoverageRoot = [string](& $prepareScript | Select-Object -Last 1)
}
else {
    $preparedCoverageRoot = [string](& $prepareScript -CoverageRoot $CoverageRoot | Select-Object -Last 1)
}

Write-Host "Coverage root: $preparedCoverageRoot"

$testArgs = @(
    "test",
    "--configuration", "Release",
    "--no-build",
    "--verbosity", "normal",
    "--logger", "trx",
    "--collect:XPlat Code Coverage",
    "--results-directory", $preparedCoverageRoot
)

& dotnet @testArgs
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

if ([string]::IsNullOrWhiteSpace($OutputJsonPath)) {
    $OutputJsonPath = Join-Path $preparedCoverageRoot "production-coverage-summary.json"
}

& (Join-Path $PSScriptRoot "Test-ProductionCoverage.ps1") -CoverageRoot $preparedCoverageRoot -OutputJsonPath $OutputJsonPath
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
