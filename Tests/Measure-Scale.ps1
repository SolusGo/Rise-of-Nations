# Run on the Windows desktop with a Release export. Every trial opens the
# game in exclusive fullscreen and exits after reporting. No live saves.
param(
    [Parameter(Mandatory)][string]$Checkpoint,
    [string]$Executable = (Join-Path $PSScriptRoot '..\.tools\supply\SOVEREIGN.console.exe'),
    [ValidateRange(1, 10)][int]$Repeats = 3,
    [ValidateRange(5, 600)][int]$Seconds = 20,
    [ValidateSet(5000, 10000, 25000, 50000)][int]$Maximum = 50000,
    [switch]$MovingCrowds,
    [switch]$IncludeSmall
)
$ErrorActionPreference = 'Stop'
$exe = (Get-Item -LiteralPath $Executable -ErrorAction Stop).FullName
$inputFile = (Get-Item -LiteralPath $Checkpoint -ErrorAction Stop).FullName
$root = Join-Path (Split-Path -Parent $PSScriptRoot) '.tools'
$out = Join-Path $root ('scale-' + [guid]::NewGuid().ToString('N'))
$profileDir = New-Item -ItemType Directory -Path (Join-Path $out 'profile') -Force
Write-Output "Frame reports in $out"
$csvOptions = @{}
if ($PSVersionTable.PSVersion.Major -lt 6) { $csvOptions['NoTypeInformation'] = $true }
$oldAppData = $env:APPDATA
$oldLocalData = $env:LOCALAPPDATA
try {
    $env:APPDATA = $profileDir.FullName
    $env:LOCALAPPDATA = $profileDir.FullName
    $sizes = @(5000, 10000, 25000, 50000)
    if ($IncludeSmall) { $sizes = @(500, 1000) + $sizes }
    foreach ($size in $sizes) {
        if ($size -gt $Maximum) { break }
        # At 10x the three-second warm-up already passes two day boundaries.
        # Validate the measured opening range after that growth.
        # The real checkpoint exercises the moving camera, selection and
        # daily saves. Synthetic starts default to a stationary capital view.
        $options = switch ($size) {
            500 { '--citizens=500'; '--benchmark-preset=2'; '--speed=10' }
            1000 { '--citizens=1000'; '--benchmark-preset=2'; '--speed=10' }
            5000 { "--benchmark-save=$inputFile"; '--benchmark-camera-path'; '--benchmark-selection'
                '--benchmark-continuous'; '--benchmark-preset=3'; '--speed=4' }
            10000 { '--citizens=10000'; '--benchmark-preset=2'; '--speed=2' }
            default { "--citizens=$size"; '--benchmark-preset=4'; '--speed=1' }
        }
        if ($MovingCrowds) {
            if ($size -ne 5000) {
                $options += @('--benchmark-camera-path', '--benchmark-continuous', '--benchmark-selection')
            }
            $options += '--benchmark-input'
        }
        for ($i = 1; $i -le $Repeats; $i++) {
            $name = if ($size -eq 5000) { 'campaign' } else { "synthetic-$size" }
            $base = Join-Path $out "$name-$i"
            & $exe --audio-driver Dummy --resolution 1920x1080 -- --frame-benchmark --benchmark-exclusive --benchmark-mode=combined @options "--seconds=$Seconds" "--output=$base.json" *> "$base.log"
            if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath "$base.json" -PathType Leaf)) {
                throw "Trial failed. See $base.log"
            }
            $r = Get-Content -LiteralPath "$base.json" -Raw | ConvertFrom-Json
            if ($r.width -ne 1920 -or $r.height -ne 1080 -or $r.viewportWidth -ne 1920 -or
                $r.viewportHeight -ne 1080 -or $r.renderScale -ne 1 -or $r.frames -lt 1 -or $r.ticks -lt 1 -or
                $r.elapsed -lt ($Seconds - 0.01) -or $r.displayMode -ne 'ExclusiveFullscreen' -or $r.mode -ne 'combined' -or
                ($size -lt 5000 -and ($r.requestedSpeed -ne 10 -or $r.preset -ne 'High')) -or
                ($size -eq 5000 -and $r.minPopulation -lt 5000) -or
                ($size -eq 5000 -and (!$r.cameraPath -or !$r.continuous -or $r.requestedSpeed -ne 4 -or $r.preset -ne 'Ultra')) -or
                ($size -eq 10000 -and ($r.requestedSpeed -ne 2 -or $r.preset -ne 'High')) -or
                ($size -gt 10000 -and ($r.requestedSpeed -ne 1 -or $r.preset -ne 'Strategic spectator')) -or
                ($size -lt 5000 -and ($r.minPopulation -lt $size -or $r.minPopulation -gt ($size * 1.1))) -or
                ($size -gt 5000 -and ($r.minPopulation -gt $size -or $r.maxPopulation -lt $size))) {
                throw "Unexpected workload or rendering resolution. Inspect $base.json"
            }
            if ($MovingCrowds -and (!$r.cameraPath -or !$r.continuous -or $r.inputToUpdate.samples -lt 1 -or
                $r.ordinaryFrames.samples + $r.boundaryFrames.samples -ne $r.frames -or $r.memory.Count -lt 2 -or
                $r.savesAtExit -gt $r.peakSaveBacklog -or $r.peakSampledWorkingSetBytes -le 0 -or
                @($r.phaseTiming | Where-Object { $_.samples -gt 0 }).Count -ne 8 -or
                ($r.dayBoundaryTicks.samples -gt 0 -and ($r.autosaveCapture.samples -eq 0 -or $r.autosaveDisk.samples -eq 0)))) {
                throw "Incomplete moving-camera, input, memory or autosave report. Inspect $base.json"
            }
            if ($null -ne $r.citizenFrames -and
                (($r.phaseUploadBytes | Measure-Object -Sum).Sum -ne $r.uploadBytes -or
                $r.citizenFrames.fullDetail + $r.citizenFrames.simplified + $r.citizenFrames.distant -ne $r.citizenFrames.visible)) {
                throw "Visibility or upload totals do not match. Inspect $base.json"
            }
            $warnings = @(Select-String -LiteralPath "$base.log" -Pattern 'WARNING:').Count
            if (Select-String -LiteralPath "$base.log" -Pattern 'ERROR:' -Quiet) {
                throw "The engine reported an error. Inspect $base.log"
            }
            if ($warnings) { Write-Warning "The engine reported $warnings warning(s). Inspect $base.log" }
            [pscustomobject]@{
                Trial = "$name-$i"; Preset = $r.preset; Citizens = $r.minPopulation; Maximum = $r.maxPopulation
                Visible = $r.peakVisible; FPS = $r.fps; Requested = $r.requestedSpeed; Rate = $r.measuredSpeed
                P95FrameMs = $r.p95FrameMs; WorstMs = $r.worstFrameMs; P95TickMs = $r.tickTiming.p95Ms
                MovingCamera = $r.cameraPath; Selected = $r.selectionSize; Samples = $r.frames
                P95InputMs = $r.inputToUpdate.p95Ms; OverBudget = $r.aboveBudget; Over50Ms = $r.above50; Over100Ms = $r.above100
                OrdinaryP95Ms = $r.ordinaryFrames.p95Ms; BoundaryWorstMs = $r.boundaryFrames.worstMs
                SaveFrames = $r.saveFrames.samples; SaveFrameWorstMs = $r.saveFrames.worstMs; PeakSaveBacklog = $r.peakSaveBacklog
                SavesAtExit = $r.savesAtExit; DrainMs = $r.saveDrainMs; SampledPeakMiB = $r.peakSampledWorkingSetBytes / 1MB
                UploadKiBPerFrame = $r.uploadBytes / 1KB / $r.frames
                FullDetail = $r.citizenFrames.fullDetail; Simplified = $r.citizenFrames.simplified; Distant = $r.citizenFrames.distant
                PeakDue = $r.peakDueTicks; ThrottledSeconds = $r.throttledSeconds
                PendingTicks = $r.pendingSimulationTicks; WorkingSetMiB = $r.workingSetBytes / 1MB; Warnings = $warnings
            } | Export-Csv -LiteralPath (Join-Path $out 'summary.csv') -Append @csvOptions
            Write-Output ("{0}-{1}  {2:N2} FPS  {3:N3}x  {4} pending ticks" -f $name,$i,$r.fps,$r.measuredSpeed,$r.pendingSimulationTicks)
            if ($r.workingSetBytes -gt 3200MB -or $r.peakSampledWorkingSetBytes -gt 3200MB -or $r.tickTiming.medianMs -gt 150 -or $r.worstFrameMs -gt 4000 -or
                $r.throttledSeconds -gt ($r.elapsed * .2) -or $r.pendingSimulationTicks -ge 24) {
                throw "Stopping before the next trial due to memory, latency or simulation backlog. Inspect $base.json"
            }
        }
    }
} finally {
    $env:APPDATA = $oldAppData
    $env:LOCALAPPDATA = $oldLocalData
}
