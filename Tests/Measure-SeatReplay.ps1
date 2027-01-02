# Run a single isolated scene replay. Godot sends only in-process viewport events.
[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateSet('campaign','battle')][string]$Trial = 'battle',
    [ValidateSet('0.15.6','0.16.0','0.16.1','0.16.2','0.16.3','0.16.4','0.16.5','0.16.6','0.16.7','0.16.8','0.16.9','0.17.0','0.17.1','0.17.2','0.17.3','0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12','0.18.13','0.18.14','0.18.15','0.18.16','0.18.17','0.18.18','0.18.19','0.18.20')][string]$Build = '0.18.0',
    [ValidateSet(40,41)][int]$BattleHz = 40,
    [switch]$Spread,
    [switch]$Original0181,
    [string]$Checkpoint,
    [ValidateSet(1,2,4)][int]$Speed = 1
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'BenchmarkProfile.ps1')
$root = Get-Item -LiteralPath (Join-Path (Split-Path -Parent $PSScriptRoot) '.tools') -Force
if ($root.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked tools directory' }
$package = if ($Build -eq '0.15.6') { 'war-0156-final' } elseif ($Build -eq '0.18.0') { 'seat-0180-final' } else { "seat-$($Build.Replace('.', ''))-dev" }
if ($Build -eq '0.18.2') { $package = 'seat-0182-final' }
if ($Build -eq '0.18.3') { $package = 'seat-0183-final' }
if ($Build -eq '0.18.4') { $package = 'seat-0184-final' }
if ($Build -eq '0.18.5') { $package = 'seat-0185-final' }
if ($Build -eq '0.18.6') { $package = 'seat-0186-final' }
if ($Build -eq '0.18.7') { $package = 'seat-0187-final' }
if ($Build -eq '0.18.8') { $package = 'seat-0188-final' }
if ($Build -eq '0.18.9') { $package = 'seat-0189-final' }
if ($Build -eq '0.18.10') { $package = 'seat-01810-final' }
if ($Build -eq '0.18.11') { $package = 'seat-01811-final' }
if ($Build -eq '0.18.12') { $package = 'seat-01812-final' }
if ($Build -eq '0.18.13') { $package = 'seat-01813-final' }
if ($Build -eq '0.18.14') { $package = 'seat-01814-final' }
if ($Build -eq '0.18.15') { $package = 'seat-01815-final' }
if ($Build -eq '0.18.16') { $package = 'seat-01816-final' }
if ($Build -eq '0.18.17') { $package = 'seat-01817-final' }
if ($Build -eq '0.18.18') { $package = 'seat-01818-final' }
if ($Build -eq '0.18.19') { $package = 'seat-01819-final' }
if ($Build -eq '0.18.20') { $package = 'seat-01820-final' }
if ($Original0181 -and $Build -ne '0.18.1') { throw 'The original patch comparison requires -Build 0.18.1.' }
if ($Build -eq '0.18.1' -and !$Original0181) { $package = 'seat-0181-final' }
if ([version]$Build -ge [version]'0.17.0') {
    $library = Get-Item -LiteralPath (Join-Path $root.FullName "$package\data_Sovereign_windows_x86_64\Sovereign.dll")
    if ($library.VersionInfo.FileVersion -ne "$Build.0") { throw "Wrong replay assembly for $Build" }
}
$exe = (Get-Item -LiteralPath (Join-Path $root.FullName "$package\SOVEREIGN.console.exe")).FullName
if ($Spread -and $Build -eq '0.15.6') { throw 'The older build uses a fixed input interval.' }
if ($Speed -ne 1 -and [version]$Build -lt [version]'0.17.20') { throw 'Faster input replays require 0.17.20.' }
if ($Trial -eq 'campaign') {
    if (!$Checkpoint) {
        $copies = @(Get-ChildItem -LiteralPath (Join-Path $root.FullName 'pacing') -File -Filter '*.trial.json')
        if ($copies.Count -ne 1) { throw 'Specify -Checkpoint with a copied JSON campaign.' }
        $Checkpoint = $copies[0].FullName
    }
    $copy = Get-Item -LiteralPath $Checkpoint
    if ($copy.Extension -ne '.json' -or $copy.PSIsContainer) { throw 'Expected a copied JSON checkpoint.' }
    $hz = 60
    $seconds = 120
    $scenario = "--benchmark-save=$($copy.FullName)"
} else {
    $hz = $BattleHz
    $seconds = 40
    $scenario = '--field-size=2500'
}
if (!$PSCmdlet.ShouldProcess($exe,"Replay $Trial headlessly at $hz Hz for $seconds simulation seconds at $Speed times speed")) { return }
$out = New-Item -ItemType Directory -Path (Join-Path $root.FullName ('battlefield-frames-' + [guid]::NewGuid().ToString('N')))
$base = Join-Path $out.FullName $Trial
$profileDir = New-Item -ItemType Directory -Path "$base-profile"
$flags = @('--headless','--max-fps',"$hz",'--resolution','1440x900','--audio-driver','Dummy','--',
    '--frame-benchmark','--input-replay','--replay-scene','--benchmark-player',"--speed=$Speed",
    $scenario,"--seconds=$seconds","--output=$base.json")
if ($Spread) { $flags += '--replay-spread' }
$roaming = $env:APPDATA
$local = $env:LOCALAPPDATA
$processors = $env:DOTNET_PROCESSOR_COUNT
try {
    $env:APPDATA = $profileDir.FullName
    $env:LOCALAPPDATA = $profileDir.FullName
    $env:DOTNET_PROCESSOR_COUNT = '1'
    New-Item -ItemType Directory -Path (Join-Path $profileDir.FullName 'Godot\app_userdata\SOVEREIGN') -Force | Out-Null
    & $exe @flags *> "$base.log"
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath "$base.json") -or
        (Select-String -LiteralPath "$base.log" -SimpleMatch 'ERROR:' -Quiet)) {
        throw "Replay failed. Inspect $base.log"
    }
    $r = Get-Content -Raw -LiteralPath "$base.json" | ConvertFrom-Json
    if ([version]$Build -ge [version]'0.17.20' -and
        ($r.requestedSpeed -ne $Speed -or $r.simTicks -ne 8*$seconds -or $r.finalState -notmatch '^[0-9A-F]{64}$')) {
        throw "Incomplete fixed-length replay. Inspect $base.json"
    }
    if ($r.version -ne $Build -or $r.simTicks -lt 8*$seconds -or $r.firstEventToCommit.samples -lt 1 -or
        $r.sceneCpu.presentation.samples -lt 1 -or $r.dawnKeyToReceipt.samples -lt 1 -or
        $r.dawnKeyToReceipt.samples -ne $r.dawnKeyToNextFrameAfterAction.samples -or
        ($Trial -eq 'battle' -and ($r.sceneCpu.selected -ne 300 -or $r.sceneCpu.peakVisible -lt 5000)) -or
        ($Build -ne '0.15.6' -and ($r.queuedOnArrival.samples + $r.readyOnArrival.samples -ne $r.firstEventToCommit.samples -or
            $r.motionInterval -ne (10 + [int]$Spread.IsPresent)))) {
        throw "Incomplete measurements. Inspect $base.json"
    }
} finally {
    $env:APPDATA = $roaming
    $env:LOCALAPPDATA = $local
    $env:DOTNET_PROCESSOR_COUNT = $processors
    Clear-BattlefieldProfile -Path $profileDir.FullName
}
# Return the full report through the pipeline. Failed trials retain their log.
if ($out.Parent.FullName -ne $root.FullName -or $out.Name -notmatch '^battlefield-frames-[a-f0-9]{32}$' -or
    ((Get-Item -LiteralPath $out.FullName -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Unexpected report folder' }
foreach ($item in $out.GetFileSystemInfos()) {
    if ($item -isnot [IO.FileInfo] -or $item.Name -notin "$Trial.log","$Trial.json" -or
        ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Unexpected report file' }
}
Remove-Item -LiteralPath "$base.json","$base.log" -Force
$out.Delete($false)
$r
