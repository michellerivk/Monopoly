<#
Runs the host migration proof of concept built with "Monopoly > Build Migration Test" in Unity.
Each scenario starts three headless copies on this computer: one host and two guests.
Results go to Builds/MigrationTest/results/<time>. Nothing in the project is changed.
#>
param(
    [int]$Parallel = 2,
    [int]$TimeoutSeconds = 120,
    [string]$SummarizeOnly
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$program = Join-Path $root 'Builds\MigrationTest\MigrationTest.exe'
$peers = 'host', 'guest1', 'guest2'

function Get-Scenario($folder) {
    $entries = @(Get-ChildItem $folder -Filter *.jsonl | ForEach-Object {
        Get-Content $_.FullName | Where-Object { $_ } | ForEach-Object { $_ | ConvertFrom-Json } } | Sort-Object time)
    $loss = $entries | Where-Object step -eq 'host-loss' | Select-Object -First 1
    $guests = @($entries | Where-Object peer -ne 'host')
    $newHosts = @($guests | Where-Object { $_.step -eq 'migrated' -and $_.info -like 'Host*' })
    $recovered = @($guests | Where-Object step -eq 'recovered')
    $before = 0
    if ($loss) { $before = $loss.revision }
    $resumed = $recovered | Where-Object { $newHosts.Count -and $_.peer -eq $newHosts[0].peer } | Select-Object -First 1
    $oldHostAfter = @($entries | Where-Object { $_.peer -eq 'host' -and $loss -and $_.time -gt ($loss.time + 3000) -and $_.step -eq 'committed' -and $_.epoch -eq 1 -and $_.players -gt 1 })
    $seats = @($guests | Where-Object { $_.step -eq 'player-joined' -and $resumed -and $_.time -ge ($resumed.time - 5000) })
    $matched = @($seats | Where-Object { $_.info -notlike '*seat=-1' })
    $lastRecovery = $recovered | Select-Object -Last 1

    [pscustomobject]@{
        Scenario      = Split-Path -Leaf $folder
        Callbacks     = @($guests | Where-Object step -eq 'migration-callback').Count
        NewHosts      = $newHosts.Count
        Recovered     = "$($recovered.Count)/2"
        Seconds       = $(if ($loss -and $lastRecovery) { [math]::Round(($lastRecovery.time - $loss.time) / 1000, 1) } else { '-' })
        RevisionsLost = $(if ($resumed) { $before - $resumed.revision } else { '-' })
        SeatsMatched  = "$($matched.Count)/$($seats.Count)"
        OldHostActive = $oldHostAfter.Count -gt 0
        FormerHost    = $(if ($entries | Where-Object step -eq 'former-host-rejoined') { 'rejoined' } else { '-' })
        Resume        = ($guests | Where-Object step -eq 'resume' | Select-Object -First 1).info
        Errors        = @($entries | Where-Object { $_.step -in 'error', 'migration-failed', 'timeout', 'join-failed' }).Count
    }
}

function Write-Summary($results) {
    $rows = @(Get-ChildItem $results -Directory | Sort-Object Name | ForEach-Object { Get-Scenario $_.FullName })
    $rows | Format-Table -AutoSize | Out-String -Width 220 | Tee-Object -FilePath (Join-Path $results 'summary.txt')
    Write-Host "Logs and summary: $results"
}

if ($SummarizeOnly) { Write-Summary (Resolve-Path $SummarizeOnly).Path; return }
if (-not (Test-Path $program)) { throw 'Build the test first: Monopoly > Build Migration Test in Unity.' }

$results = Join-Path $root ('Builds\MigrationTest\results\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$scenarios = foreach ($variant in 'messages', 'object') { foreach ($loss in 'quit', 'crash', 'cloud', 'transfer') { @{ Variant = $variant; Loss = $loss } } }
$stamp = -join ((48..57) + (65..90) | Get-Random -Count 5 | ForEach-Object { [char]$_ })

for ($start = 0; $start -lt $scenarios.Count; $start += $Parallel) {
    $running = @()
    foreach ($index in $start..([math]::Min($start + $Parallel, $scenarios.Count) - 1)) {
        $scenario = $scenarios[$index]
        $folder = Join-Path $results "$($scenario.Variant)-$($scenario.Loss)"
        New-Item -ItemType Directory -Force $folder | Out-Null
        Write-Host "Running $($scenario.Variant), host loss: $($scenario.Loss)"
        foreach ($peer in $peers) {
            $arguments = '-batchmode', '-nographics', '-logFile', "`"$folder\$peer.log`"", '-room', "$stamp$index", '-peer', $peer,
                '-variant', $scenario.Variant, '-loss', $scenario.Loss, '-out', "`"$folder`""
            $running += Start-Process $program -ArgumentList $arguments -PassThru -WindowStyle Hidden
        }
    }

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while (@($running | Where-Object { -not $_.HasExited }).Count -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 500 }
    # Only stops copies this script started.
    $running | Where-Object { -not $_.HasExited } | Stop-Process -Force
}

Write-Summary $results
