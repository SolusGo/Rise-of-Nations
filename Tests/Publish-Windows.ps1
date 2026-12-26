param([Parameter(Mandatory)][string]$Godot)
$ErrorActionPreference = 'Stop'
$editor = (Resolve-Path -LiteralPath $Godot).ProviderPath
$project = Split-Path -Parent $PSScriptRoot
$tools = Join-Path $project '.tools'
$target = Join-Path $tools 'supply'
$runtime = 'data_Sovereign_windows_x86_64'
$stage = Join-Path $tools ('export-' + [guid]::NewGuid().ToString('N'))

function Assert-LocalDirectory([string]$Path) {
    if (Test-Path -LiteralPath $Path) {
        $dir = Get-Item -LiteralPath $Path -Force
        if (!$dir.PSIsContainer -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Refusing a redirected export directory $Path"
        }
    } else {
        New-Item -ItemType Directory -Path $Path | Out-Null
    }
}

Assert-LocalDirectory $tools
Assert-LocalDirectory $target
Assert-LocalDirectory (Join-Path $target $runtime)
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    & $editor --headless --path $project --export-release 'Windows Desktop' (Join-Path $stage 'SOVEREIGN.exe')
    if ($LASTEXITCODE -ne 0) { throw "Windows export failed ($LASTEXITCODE)" }
    $console = Join-Path $stage 'SOVEREIGN.console.exe'
    & $console --headless -- --smoke
    if ($LASTEXITCODE -ne 0) { throw "Export smoke check failed ($LASTEXITCODE)" }

    # Only publish the files in this build. Leave adjacent launchers, historical
    # checkpoints and diagnostics alone, even when an export fails.
    foreach ($file in Get-ChildItem -LiteralPath $stage -Recurse -File) {
        $relative = $file.FullName.Substring($stage.Length + 1)
        $out = Join-Path $target $relative
        if ((Test-Path -LiteralPath $out) -and
            ((Get-Item -LiteralPath $out -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Refusing a redirected export file $out"
        }
        Copy-Item -LiteralPath $file.FullName -Destination $out -Force
    }
    Write-Output "Published SOVEREIGN in $target"
} finally {
    $created = Get-Item -LiteralPath $stage -Force
    if ($created.Parent.FullName -eq $tools -and $created.Name -match '^export-[0-9a-f]{32}$' -and
        !($created.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $created.FullName -Recurse -Force
    }
}
