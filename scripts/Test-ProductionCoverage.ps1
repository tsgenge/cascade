param(
    [string]$CoverageRoot = "artifacts/coverage",
    [double]$Threshold = 0.95,
    [string]$OutputJsonPath = ""
)

$ErrorActionPreference = "Stop"

$scopedAssemblies = @(
    "CascadeEsdm.Contracts",
    "CascadeEsdm.SharedKernel.Abstractions",
    "CascadeEsdm.SharedKernel",
    "CascadeEsdm.WriteModel.Abstractions",
    "CascadeEsdm.WriteModel",
    "CascadeEsdm.ReadModel.Abstractions",
    "CascadeEsdm.ReadModel",
    "CascadeEsdm.DistributedLocks",
    "CascadeEsdm.Logging.ApplicationInsights",
    "CascadeEsdm.Logging.OpenTelemetry",
    "CascadeEsdm.Messaging.AzureServiceBus",
    "CascadeEsdm.SignalR",
    "CascadeEsdm.Storage.Azure",
    "CascadeEsdm.Storage.CosmosDb",
    "CascadeEsdm.Storage.SqlServer"
)

if (-not (Test-Path $CoverageRoot)) {
    throw "Coverage root '$CoverageRoot' does not exist."
}

$manifestPath = Join-Path $CoverageRoot ".production-coverage-run.json"
if (-not (Test-Path $manifestPath)) {
    throw "Coverage root '$CoverageRoot' does not contain '.production-coverage-run.json'. Prepare every measurement with scripts/New-ProductionCoverageRun.ps1 so the root is guaranteed empty before the test run."
}

try {
    $runManifest = Get-Content -Path $manifestPath -Raw | ConvertFrom-Json
}
catch {
    throw "Coverage run manifest '$manifestPath' is not valid JSON: $($_.Exception.Message)"
}

if ($runManifest.schemaVersion -ne 1 -or [string]::IsNullOrWhiteSpace([string]$runManifest.runId)) {
    throw "Coverage run manifest '$manifestPath' is not a supported production coverage run manifest."
}

$runStartedAtUnixTime = 0
if (-not [int64]::TryParse([string]$runManifest.startedAtUnixTime, [ref]$runStartedAtUnixTime) -or $runStartedAtUnixTime -le 0) {
    throw "Coverage run manifest '$manifestPath' does not contain a valid startedAtUnixTime."
}

$coverageFiles = @(Get-ChildItem -Path $CoverageRoot -Recurse -Filter "coverage.cobertura.xml" -File)
if ($coverageFiles.Count -eq 0) {
    throw "No coverage.cobertura.xml files found under '$CoverageRoot'."
}

$hitsByAssembly = @{}
$discoveredAssemblies = @{}
$testSideAssemblies = @{}

foreach ($coverageFile in $coverageFiles) {
    [xml]$xml = Get-Content -Path $coverageFile.FullName -Raw

    $coverageTimestamp = 0
    if (-not [int64]::TryParse([string]$xml.coverage.timestamp, [ref]$coverageTimestamp) -or $coverageTimestamp -le 0) {
        throw "Coverage file '$($coverageFile.FullName)' does not contain a valid Cobertura timestamp, so its freshness cannot be verified."
    }

    if ($coverageTimestamp -lt $runStartedAtUnixTime) {
        throw "Coverage file '$($coverageFile.FullName)' predates coverage run '$($runManifest.runId)' and is stale. Prepare a new guaranteed-empty coverage root instead of reusing historical reports."
    }

    foreach ($package in @($xml.coverage.packages.package)) {
        if ($null -eq $package) {
            continue
        }

        $assembly = [string]$package.name
        if ([string]::IsNullOrWhiteSpace($assembly)) {
            continue
        }

        $discoveredAssemblies[$assembly] = $true

        if ($assembly -match '\.(Tests|UnitTests)$' -or $assembly -in @("CascadeEsdm.TestDomain", "CascadeEsdm.OtherTestDomain", "CascadeEsdm.OtherTestDomain.Schema")) {
            $testSideAssemblies[$assembly] = $true
        }

        if ($scopedAssemblies -notcontains $assembly) {
            continue
        }

        if (-not $hitsByAssembly.ContainsKey($assembly)) {
            $hitsByAssembly[$assembly] = @{}
        }

        foreach ($class in @($package.classes.class)) {
            if ($null -eq $class) {
                continue
            }

            $fileName = ([string]$class.filename).Replace([string][char]92, "/")
            foreach ($line in @($class.lines.line)) {
                if ($null -eq $line) {
                    continue
                }

                $lineKey = ($fileName + "|" + [string]$line.number).ToLowerInvariant()
                $hits = [int64]$line.hits
                $assemblyHits = $hitsByAssembly[$assembly]
                if (-not $assemblyHits.ContainsKey($lineKey) -or $assemblyHits[$lineKey] -lt $hits) {
                    $assemblyHits[$lineKey] = $hits
                }
            }
        }
    }
}

$results = @()
$failed = $false

foreach ($assembly in $scopedAssemblies) {
    $valid = 0
    $covered = 0

    if ($hitsByAssembly.ContainsKey($assembly)) {
        $assemblyHits = $hitsByAssembly[$assembly]
        $valid = $assemblyHits.Count
        foreach ($hits in $assemblyHits.Values) {
            if ($hits -gt 0) {
                $covered++
            }
        }
    }

    $present = $valid -gt 0
    $meetsTarget = $false
    $percent = 0.0

    if ($present) {
        $percent = (100.0 * $covered) / $valid
        $meetsTarget = ($covered * 100) -ge ($valid * [int]($Threshold * 100))
    }

    if (-not $meetsTarget) {
        $failed = $true
    }

    $results += [pscustomobject]@{
        Assembly = $assembly
        Present = $present
        CoveredLines = $covered
        ValidLines = $valid
        LineCoveragePercent = [math]::Round($percent, 2)
        MeetsTarget = $meetsTarget
    }
}

$ignoredAssemblies = @($discoveredAssemblies.Keys | Where-Object { $scopedAssemblies -notcontains $_ } | Sort-Object)
$testSideAssemblyList = @($testSideAssemblies.Keys | Sort-Object)

Write-Host "Production line coverage summary"
Write-Host "Coverage files: $($coverageFiles.Count)"
Write-Host "Coverage run: $($runManifest.runId)"
Write-Host "Threshold: $($Threshold * 100)% exact line coverage per assembly"
Write-Host ""
Write-Host "Assembly                                      Present  Coverage  Covered/Valid  Status"
Write-Host "--------                                      -------  --------  -------------  ------"

foreach ($result in $results) {
    $coverageText = if ($result.Present) { "{0,7:N2}%" -f $result.LineCoveragePercent } else { "   n/a" }
    $countText = if ($result.Present) { "{0,6}/{1,-6}" -f $result.CoveredLines, $result.ValidLines } else { "n/a" }
    $status = if ($result.MeetsTarget) { "PASS" } elseif (-not $result.Present) { "ABSENT" } else { "FAIL" }
    Write-Host ("{0,-45} {1,-8} {2}  {3,-13} {4}" -f $result.Assembly, $result.Present, $coverageText, $countText, $status)
}

Write-Host ""
Write-Host ("Ignored out-of-scope assemblies: {0}" -f $(if ($ignoredAssemblies.Count -eq 0) { "none" } else { $ignoredAssemblies -join ", " }))

if ($testSideAssemblyList.Count -gt 0) {
    Write-Host ("Test-side assemblies appeared in coverage input: {0}" -f ($testSideAssemblyList -join ", "))
    $failed = $true
}

if ($OutputJsonPath -ne "") {
    $outputDirectory = Split-Path -Path $OutputJsonPath -Parent
    if ($outputDirectory -ne "" -and -not (Test-Path $outputDirectory)) {
        New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
    }

    $payload = [ordered]@{
        threshold = $Threshold
        coverageRunId = $runManifest.runId
        coverageRunStartedAtUtc = $runManifest.startedAtUtc
        coverageFiles = @($coverageFiles | ForEach-Object { $_.FullName })
        ignoredAssemblies = $ignoredAssemblies
        testSideAssemblies = $testSideAssemblyList
        assemblies = @($results)
        passed = -not $failed
    }
    $payload | ConvertTo-Json -Depth 6 | Set-Content -Path $OutputJsonPath -Encoding utf8
    Write-Host "Coverage summary written to $OutputJsonPath"
}

if ($failed) {
    Write-Error "Production coverage gate failed."
    exit 1
}

Write-Host "Production coverage gate passed."
