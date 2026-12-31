# Opt-in Windows check. The two windowed trials run sequentially.
[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$Checkpoint,
    [ValidateSet('0.15.3','0.15.4','0.15.5','0.15.6','0.16.0','0.16.1','0.16.2','0.16.3','0.16.4','0.16.5','0.16.6','0.16.7','0.16.8','0.16.9','0.17.0','0.17.1','0.17.2','0.17.3','0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0')][string]$Build = '0.15.6'
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'BenchmarkProfile.ps1')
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
}
$exe = (Get-Item -LiteralPath (Join-Path $root "$package\SOVEREIGN.console.exe")).FullName
if (!$Checkpoint) {
    $copies = @(Get-ChildItem -LiteralPath (Join-Path $root 'pacing') -File -Filter '*.trial.json')
    if ($copies.Count -ne 1) { throw 'Provide -Checkpoint with a copied JSON campaign checkpoint.' }
    $Checkpoint = $copies[0].FullName
}
$inputFile = (Get-Item -LiteralPath $Checkpoint).FullName
if (![IO.File]::Exists($inputFile) -or [IO.Path]::GetExtension($inputFile) -ne '.json') {
    throw 'Expected a copied JSON checkpoint.'
}
$out = Join-Path $root ('battlefield-frames-' + [guid]::NewGuid().ToString('N'))
$common = @('--windowed','--resolution','1440x900','--audio-driver','Dummy','--',
    '--frame-benchmark','--benchmark-input','--benchmark-diagnostics','--benchmark-continuous',
    '--benchmark-preset=2','--speed=1')
$trials = @(
    @{ Name='campaign'; Duration=120; Options=@('--benchmark-player','--benchmark-demolition',"--benchmark-save=$inputFile") }
    @{ Name='battle'; Duration=60; Options=@('--field-size=2500','--benchmark-selection') }
)
$data = $env:APPDATA
$local = $env:LOCALAPPDATA
try {
    foreach ($trial in $trials) {
        $name = $trial.Name
        $base = Join-Path $out $name
        $options = $common + $trial.Options + @("--seconds=$($trial.Duration)", "--output=$base.json")
        if (!$PSCmdlet.ShouldProcess($base, "Run windowed $name benchmark for $($trial.Duration) seconds")) { continue }
        if (Get-Process -Name 'SOVEREIGN','SOVEREIGN.console' -ErrorAction SilentlyContinue) {
            throw 'SOVEREIGN is still running. This benchmark requires an idle desktop.'
        }
        $profileDir = New-Item -ItemType Directory -Path "$base-profile"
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
        if ($r.version -ne $Build -or $r.preset -ne 'High' -or $r.requestedSpeed -ne 1 -or
            $r.viewportWidth -ne 1440 -or $r.viewportHeight -ne 900 -or $r.mode -ne 'combined' -or
            $r.elapsed -lt ($trial.Duration - 0.01) -or $r.ticks -lt 1 -or $r.frames -lt 1 -or
            $r.dayBoundaryTicks.samples -lt 1 -or $r.inputToUpdate.samples -lt 1 -or
            $r.inputToCommittedDraw.samples -lt 1 -or $r.frameTiming.samples -ne $r.frames -or
            ($name -eq 'battle' -and ($r.strikes -lt 1 -or $r.perSide -ne 2500 -or $r.peakVisible -lt 2000)) -or
            $r.syntheticPointerEvents -lt 1 -or $r.inputToCommittedDraw.samples -gt $r.inputToUpdate.samples -or
            ($Build -ne '0.15.3' -and ($r.inputPendingAtEnd -or $r.inputToCommittedDraw.samples -ne $r.inputToUpdate.samples)) -or
            ($name -eq 'campaign' -and (!$r.player -or
                !(Test-Path -LiteralPath "$base.json.demolition-inspector.png") -or
                !(Test-Path -LiteralPath "$base.json.demolition-confirmation.png") -or
                !(Select-String -LiteralPath "$base.log" -SimpleMatch 'HUD demolition checked' -Quiet)))) {
            throw "Unexpected workload or missing samples. Inspect $base.json"
        }
        [pscustomobject]@{
            Trial=$name
            FrameP95Ms=$r.frameTiming.p95Ms
            FrameP99Ms=$r.frameTiming.p99Ms
            WorstFrameMs=$r.frameTiming.worstMs
            FramesOver100=$r.above100
            FramesOver200=$r.frameTiming.above200
            InputToUpdateP95Ms=$r.inputToUpdate.p95Ms
            InputToUpdateP99Ms=$r.inputToUpdate.p99Ms
            InputToUpdateOver200=$r.inputToUpdate.above200
            InputToDrawWorstMs=$r.inputToCommittedDraw.worstMs
            MaxDayMs=$r.dayBoundaryTicks.worstMs
            MaxSliceMs=$r.sliceTiming.worstMs
            InputToDrawP95Ms=$r.inputToCommittedDraw.p95Ms
            InputToDrawP99Ms=$r.inputToCommittedDraw.p99Ms
            InputToDrawOver200=$r.inputToCommittedDraw.above200
            PendingAtEnd=$r.inputPendingAtEnd
            DrainMs=$r.inputDrainMs
            AverageFPS=$r.fps
            Speed=$r.measuredSpeed
            ThrottledSeconds=$r.throttledSeconds
            Report="$base.json"
        }
    }
} finally {
    $env:APPDATA = $data
    $env:LOCALAPPDATA = $local
}
