# Opt-in Windows check. Windowed trials run sequentially on an idle desktop.
[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$Checkpoint,
    [switch]$DayTiming,
    [switch]$FirstZoom,
    [switch]$LongCampaign,
    [switch]$Previous0181,
    [switch]$PreviewD,
    [switch]$PreviewG,
    [switch]$Pacing,
    [switch]$UseVSync,
    [ValidateSet('0.15.3','0.15.4','0.15.5','0.15.6','0.16.0','0.16.1','0.16.2','0.16.3','0.16.4','0.16.5','0.16.6','0.16.7','0.16.8','0.16.9','0.17.0','0.17.1','0.17.2','0.17.3','0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20')][string]$Build = '0.15.6'
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'BenchmarkProfile.ps1')
if ($FirstZoom -and ($Checkpoint -or $Pacing -or $DayTiming -or $LongCampaign -or $Build -notin '0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20')) {
    throw 'Use -FirstZoom with -Build 0.18.6 through 0.18.20 on its own. It creates two synthetic worlds.'
}
if ($Pacing -and $LongCampaign) { throw 'Choose the pacing tests or the extended campaign.' }
if (($PreviewG -and ($PreviewD -or $Previous0181)) -or ($PreviewD -and $Previous0181)) { throw 'Select one comparison build.' }
if ($UseVSync -and $Build -in '0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20') { throw 'For VSync comparisons use the 0.18.2 preview H build.' }
if ($Pacing) { $DayTiming = $true }
if ($LongCampaign -and !$DayTiming) { throw 'Use -LongCampaign with -DayTiming.' }
if ($DayTiming -and $Build -notin '0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20') { throw 'Daily comparisons require 0.18.1 through 0.18.20.' }
if (($Previous0181 -or $PreviewD -or $PreviewG) -and $Build -ne '0.18.1') { throw 'The original patch comparisons require -Build 0.18.1.' }
$root = Join-Path (Split-Path -Parent $PSScriptRoot) '.tools'
$package = switch ($Build) {
    '0.15.3' { 'war-0153-final' }
    '0.15.4' { 'war-0154-release' }
    '0.15.5' { 'war-0155-release' }
    '0.15.6' { 'war-0156-final' }
    '0.16.0' { 'seat-0160-dev' }
    '0.16.1' { 'seat-0161-dev' }
    '0.16.2' { 'seat-0162-dev' }
    '0.16.3' { 'seat-0163-dev' }
    '0.16.4' { 'seat-0164-dev' }
    '0.16.5' { 'seat-0165-dev' }
    '0.16.6' { 'seat-0166-dev' }
    '0.16.7' { 'seat-0167-dev' }
    '0.16.8' { 'seat-0168-dev' }
    '0.16.9' { 'seat-0169-dev' }
    '0.17.0' { 'seat-0170-dev' }
    '0.17.1' { 'seat-0171-dev' }
    '0.17.2' { 'seat-0172-dev' }
    '0.17.3' { 'seat-0173-dev' }
    '0.17.4' { 'seat-0174-dev' }
    '0.17.5' { 'seat-0175-dev' }
    '0.17.6' { 'seat-0176-dev' }
    '0.17.7' { 'seat-0177-dev' }
    '0.17.8' { 'seat-0178-dev' }
    '0.17.9' { 'seat-0179-dev' }
    '0.17.10' { 'seat-01710-dev' }
    '0.17.11' { 'seat-01711-dev' }
    '0.17.12' { 'seat-01712-dev' }
    '0.17.13' { 'seat-01713-dev' }
    '0.17.14' { 'seat-01714-dev' }
    '0.17.15' { 'seat-01715-dev' }
    '0.17.16' { 'seat-01716-dev' }
    '0.17.17' { 'seat-01717-dev' }
    '0.17.18' { 'seat-01718-dev' }
    '0.17.19' { 'seat-01719-dev' }
    '0.17.20' { 'seat-01720-dev' }
    '0.17.21' { 'seat-01721-dev' }
    '0.17.22' { 'seat-01722-dev' }
    '0.17.23' { 'seat-01723-dev' }
    '0.18.0' { 'seat-0180-final' }
    '0.18.3' { 'seat-0183-final' }
    '0.18.4' { 'seat-0184-final' }
    '0.18.5' { 'seat-0185-final' }
    '0.18.6' { 'seat-0186-final' }
    '0.18.7' { 'seat-0187-final' }
    '0.18.8' { 'seat-0188-final' }
    '0.18.9' { 'seat-0189-final' }
    '0.18.10' { 'seat-01810-final' }
    '0.18.11' { 'seat-01811-final' }
    '0.18.12' { 'seat-01812-final' }
    '0.18.13' { 'seat-01813-final' }
    '0.18.14' { 'seat-01814-final' }
    '0.18.15' { 'seat-01815-final' }
    '0.18.16' { 'seat-01816-final' }
    '0.18.17' { 'seat-01817-final' }
    '0.18.18' { 'seat-01818-final' }
    '0.18.19' { 'seat-01819-final' }
    '0.18.20' { 'seat-01820-final' }
    # Preview H has the same game assembly and keeps VSync on by default.
    '0.18.2' { if ($UseVSync) { 'seat-0182h-dev' } else { 'seat-0182-final' } }
    '0.18.1' { if ($Previous0181) { 'seat-0181b-dev' } elseif ($PreviewD) { 'seat-0181d-dev' } elseif ($PreviewG) { 'seat-0181g-dev' } else { 'seat-0181-final' } }
}
$exe = (Get-Item -LiteralPath (Join-Path $root "$package\SOVEREIGN.console.exe")).FullName
if (!$FirstZoom) {
    if (!$Checkpoint) {
        $copies = @(Get-ChildItem -LiteralPath (Join-Path $root 'pacing') -File -Filter '*.trial.json')
        if ($copies.Count -ne 1) { throw 'Provide -Checkpoint with a copied JSON campaign checkpoint.' }
        $Checkpoint = $copies[0].FullName
    }
    $inputFile = (Get-Item -LiteralPath $Checkpoint).FullName
    if (![IO.File]::Exists($inputFile) -or [IO.Path]::GetExtension($inputFile) -ne '.json') {
        throw 'Expected a copied JSON checkpoint.'
    }
}
$out = Join-Path $root ('battlefield-frames-' + [guid]::NewGuid().ToString('N'))
$common = @('--windowed','--resolution','1440x900','--audio-driver','Dummy')
if ($FirstZoom) { $common += @('--position','-7000,-4000') }
$disableVSync = $Build -in '0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20' -and !$UseVSync
if ($disableVSync) { $common += '--disable-vsync' }
if ($DayTiming -or $Build -in '0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20') { $common += @('--max-fps','60') }
$common += @('--','--frame-benchmark','--benchmark-input','--benchmark-continuous','--benchmark-preset=2')
if ($FirstZoom) {
    # Each trial starts with its own empty Godot shader cache.
    $common += @('--benchmark-camera-path','--benchmark-battle')
    $trials = @(
        @{ Name='campaign'; Duration=14; Speed=1; Options=@('--citizens=1000') }
        @{ Name='battle'; Duration=14; Speed=4; Options=@('--citizens=5000','--field-size=2500') }
    )
} elseif ($DayTiming) {
    # Fixed wall-clock samples match the previous Windows preview. Keep
    # diagnostics and demolition previews outside the timed comparison.
    $common += '--benchmark-player'
    $trials = @(
        @{ Name='campaign'; Duration=48; Speed=1; Options=@("--benchmark-save=$inputFile") }
        @{ Name='campaign'; Duration=22; Speed=4; Options=@("--benchmark-save=$inputFile") }
        @{ Name='battle'; Duration=31; Speed=1; Options=@('--field-size=2500','--benchmark-selection') }
    )
    if ($Pacing) {
        $trials = @(
            @{ Name='campaign'; Duration=60; Speed=4; Options=@("--benchmark-save=$inputFile") }
            @{ Name='battle'; Duration=45; Speed=1; Options=@('--field-size=2500','--benchmark-selection') }
            @{ Name='battle'; Duration=22; Speed=4; Options=@('--field-size=2500','--benchmark-selection') }
        )
    }
    if ($LongCampaign) {
        $trials = @(@{ Name='campaign'; Duration=120; Speed=1; Options=@("--benchmark-save=$inputFile") })
    }
} else {
    $common += '--benchmark-diagnostics'
    $trials = @(
        @{ Name='campaign'; Duration=120; Speed=1; Options=@('--benchmark-player','--benchmark-demolition',"--benchmark-save=$inputFile") }
        @{ Name='battle'; Duration=60; Speed=1; Options=@('--field-size=2500','--benchmark-selection') }
    )
}
$data = $env:APPDATA
$local = $env:LOCALAPPDATA
try {
    foreach ($trial in $trials) {
        $name = $trial.Name
        $base = Join-Path $out $name
        $profilePath = "$base-profile"
        if ($DayTiming) { $base += "-$($trial.Speed)" }
        $options = $common + $trial.Options + @("--speed=$($trial.Speed)", "--seconds=$($trial.Duration)", "--output=$base.json")
        if (!$PSCmdlet.ShouldProcess($base, "Run windowed $name benchmark for $($trial.Duration) seconds")) { continue }
        if (Get-Process | Where-Object { $_.ProcessName -match 'Sovereign|Godot|RiseofNations' -or $_.MainWindowTitle -match '^SOVEREIGN(?: |$)' }) {
            throw 'SOVEREIGN is still running. This benchmark requires an idle desktop.'
        }
        $profileDir = New-Item -ItemType Directory -Path $profilePath
        $env:APPDATA = $profileDir.FullName
        $env:LOCALAPPDATA = $profileDir.FullName
        Write-Output "Starting $name trial in $out"
        try {
            & $exe @options *> "$base.log"
            $code = $LASTEXITCODE
        } finally {
            $env:APPDATA = $data
            $env:LOCALAPPDATA = $local
            Clear-BattlefieldProfile -Path $profileDir.FullName
        }
        if ($code -ne 0 -or !(Test-Path -LiteralPath "$base.json") -or
            (Select-String -LiteralPath "$base.log" -Pattern 'ERROR:' -Quiet)) {
            throw "Trial failed. See $base.log"
        }
        $r = Get-Content -LiteralPath "$base.json" -Raw | ConvertFrom-Json
        if ($r.version -ne $Build -or $r.preset -ne 'High' -or $r.requestedSpeed -ne $trial.Speed -or
            $r.viewportWidth -ne 1440 -or $r.viewportHeight -ne 900 -or $r.mode -ne 'combined' -or
            $r.elapsed -lt ($trial.Duration - 0.01) -or $r.ticks -lt 1 -or $r.frames -lt 1 -or
            ((!$FirstZoom -or $name -eq 'battle') -and $r.dayBoundaryTicks.samples -lt 1) -or $r.inputToUpdate.samples -lt 1 -or
            $r.inputToCommittedDraw.samples -lt 1 -or $r.frameTiming.samples -ne $r.frames -or
            ($name -eq 'battle' -and ($r.strikes -lt 1 -or $r.perSide -ne 2500 -or $r.peakVisible -lt 2000)) -or
            $r.syntheticPointerEvents -lt 1 -or $r.inputToCommittedDraw.samples -gt $r.inputToUpdate.samples -or
            ($Build -ne '0.15.3' -and ($r.inputPendingAtEnd -or $r.inputToCommittedDraw.samples -ne $r.inputToUpdate.samples)) -or
            ($Pacing -and ($r.renderScale -ne 1 -or $r.savesAtExit -gt 0 -or
                ($name -eq 'battle' -and $r.peakVisible -lt 5000))) -or
            ($DayTiming -and (!$r.player -or $r.peakDrawCalls -lt 1 -or $r.displayMode -ne 'Windowed' -or
                ($name -eq 'battle' -and $r.selectionSize -ne 300) -or
                (!$Previous0181 -and $r.dayCommitTiming.samples -ne $r.dayBoundaryTicks.samples))) -or
            ($FirstZoom -and (!$r.cameraPath -or $r.phaseTiming.Count -ne 8 -or $r.phaseTiming[1].samples -lt 1 -or
                ($Build -in '0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20' -and $r.openingViewMs -le 0) -or
                ($name -eq 'battle' -and ($r.peakVisible -lt 5000 -or $r.autosaveCapture.samples -lt 1 -or $r.savesAtExit -gt 0)))) -or
            (!$DayTiming -and !$FirstZoom -and $name -eq 'campaign' -and (!$r.player -or
                !(Test-Path -LiteralPath "$base.json.demolition-inspector.png") -or
                !(Test-Path -LiteralPath "$base.json.demolition-confirmation.png") -or
                !(Select-String -LiteralPath "$base.log" -SimpleMatch 'HUD demolition checked' -Quiet)))) {
            throw "Unexpected workload or missing samples. Inspect $base.json"
        }
        if ($Build -in '0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20' -and ($r.opening.Count -ne 4 -or $r.drawIntervals.samples -lt 1 -or
            $r.stalls.Count -ne [Math]::Min(12, [int]$r.above50) -or
            $r.slowest.Frame -ne $r.worstFrameIndex -or $r.slowest.DurationMs -ne $r.frameTiming.worstMs)) {
            throw "Missing frame timing breakdown in $base.json"
        }
        [pscustomobject]@{
            Trial=$name
            OpeningViewMs=$r.openingViewMs
            FirstZoomWorstMs=if ($FirstZoom) { $r.phaseTiming[1].worstMs }
            TargetSpeed=$r.requestedSpeed
            Frames=$r.frames
            VSyncDisabled=$disableVSync
            DrawIntervalMedianMs=$r.drawIntervals.medianMs
            DrawIntervalP95Ms=$r.drawIntervals.p95Ms
            DrawIntervalWorstMs=$r.drawIntervals.worstMs
            FramesOver50=$r.above50
            Ticks=$r.ticks
            DayChanges=$r.dayBoundaryTicks.samples
            FrameP95Ms=$r.frameTiming.p95Ms
            FrameP99Ms=$r.frameTiming.p99Ms
            WorstFrameMs=$r.frameTiming.worstMs
            WorstFrameIndex=$r.worstFrameIndex
            WorstFrameTick=$r.worstFrameTick
            SecondFrameMs=if ($r.opening) { $r.opening[1].DurationMs }
            WorstFramePreDrawMs=$r.slowest.PreDrawAtMs
            WorstFramePostDrawMs=$r.slowest.PostDrawAtMs
            WorstFrameGcPauseMs=$r.worstFramePauseMs
            FramesOver33=$r.frameTiming.above33
            FramesOver100=$r.above100
            DrawSlices=$r.drawWork.samples
            DrawJoinP95Ms=$r.drawJoin.p95Ms
            DrawJoinMaxMs=$r.drawJoin.worstMs
            AllocatedBytes=$r.allocations
            GcPauseMs=$r.gcPauseMs
            PeakDueTicks=$r.peakDueTicks
            Autosaves=$r.autosaveCapture.samples
            WorstSaveFrameMs=$r.saveFrames.worstMs
            WorstSnapshotMs=$r.autosaveSnapshot.worstMs
            WorstThumbnailMs=$r.autosaveThumbnail.worstMs
            InputToDrawMedianMs=$r.inputToCommittedDraw.medianMs
            FramesOver200=$r.frameTiming.above200
            InputToUpdateP95Ms=$r.inputToUpdate.p95Ms
            InputToUpdateP99Ms=$r.inputToUpdate.p99Ms
            InputToUpdateOver200=$r.inputToUpdate.above200
            InputToDrawWorstMs=$r.inputToCommittedDraw.worstMs
            MedianDayMs=$r.dayBoundaryTicks.medianMs
            MaxDayMs=$r.dayBoundaryTicks.worstMs
            DayCommitMedianMs=$r.dayCommitTiming.medianMs
            DayCommitWorstMs=$r.dayCommitTiming.worstMs
            MaxSliceMs=$r.sliceTiming.worstMs
            InputToDrawP95Ms=$r.inputToCommittedDraw.p95Ms
            InputToDrawP99Ms=$r.inputToCommittedDraw.p99Ms
            InputToDrawOver200=$r.inputToCommittedDraw.above200
            PendingAtEnd=$r.inputPendingAtEnd
            DrainMs=$r.inputDrainMs
            AverageFPS=$r.fps
            Speed=$r.measuredSpeed
            PendingTicks=$r.pendingSimulationTicks
            MotionEvents=$r.syntheticPointerEvents
            InputSamples=$r.inputToCommittedDraw.samples
            ThrottledSeconds=$r.throttledSeconds
            Report="$base.json"
        }
    }
} finally {
    $env:APPDATA = $data
    $env:LOCALAPPDATA = $local
}
