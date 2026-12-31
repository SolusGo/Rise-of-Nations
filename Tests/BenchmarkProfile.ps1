# Only recognize the per-trial directories created by Measure-Battlefield.ps1.
# Logs, JSON and captures beside the profile remain available for comparison.
function Clear-BattlefieldProfile {
    [CmdletBinding(SupportsShouldProcess)]
    param([Parameter(Mandatory)][string]$Path)

    $root = [IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $PSScriptRoot) '.tools'))
    $dir = Get-Item -LiteralPath $Path -Force -ErrorAction Stop
    if (!$dir.PSIsContainer -or $dir.Name -notin 'battle-profile','campaign-profile' -or
        $dir.Parent.Name -notmatch '^battlefield-frames-[a-f0-9]{32}$' -or
        $dir.Parent.Parent.FullName -ne $root) { throw "Unexpected benchmark profile $Path" }
    foreach ($ancestor in $dir.Parent, $dir.Parent.Parent) {
        if ($ancestor.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked benchmark directory' }
    }
    # Inspect before deleting anything. Refuse to follow links or remove an
    # unfamiliar file. Delete only inspected files and then empty directories.
    $folders = [Collections.Generic.List[IO.DirectoryInfo]]::new()
    $files = [Collections.Generic.List[IO.FileInfo]]::new()
    $folders.Add($dir)
    for ($i = 0; $i -lt $folders.Count; $i++) {
        $folder = $folders[$i]
        if ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked benchmark profile' }
        foreach ($entry in $folder.GetFileSystemInfos()) {
            if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked benchmark item' }
            if ($entry -is [IO.DirectoryInfo]) { $folders.Add($entry); continue }
            $name = $entry.FullName.Substring($dir.FullName.Length + 1).Replace('\','/')
            if ($name -notmatch '^Godot/app_userdata/SOVEREIGN/(logs/godot[^/]*\.log|shader_cache/.+\.cache|\.recovery_mode_lock)$') {
                throw "Unrecognized benchmark file $name. Profile retained."
            }
            $files.Add($entry)
        }
    }
    if (!$PSCmdlet.ShouldProcess($dir.FullName, 'Clean disposable Godot profile')) { return }
    foreach ($file in $files) { Remove-Item -LiteralPath $file.FullName -Force -ErrorAction Stop }
    for ($i = $folders.Count - 1; $i -ge 0; $i--) { $folders[$i].Delete($false) }
}
