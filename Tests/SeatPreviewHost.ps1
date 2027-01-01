# Shared .NET 8 test host. Use one isolated tree for all versions of a single test.
function Invoke-SeatPreviewCheck {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Source,
        [Parameter(Mandatory)][ValidateSet('0.15.6','0.16.0','0.16.9','0.17.0','0.17.1','0.17.2','0.17.3','0.17.4','0.17.5','0.17.6','0.17.7','0.17.8','0.17.9','0.17.10','0.17.11','0.17.12','0.17.13','0.17.14','0.17.15','0.17.16','0.17.17','0.17.18','0.17.19','0.17.20','0.17.21','0.17.22','0.17.23','0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12')][string[]]$Versions,
        [Parameter(Mandatory)][scriptblock]$Run
    )
    $ErrorActionPreference='Stop'
    $base=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
    $tools=Join-Path $base '.tools'
    if ((Get-Item -LiteralPath $tools -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Expected local tools folder'}
    $name='seat-probe-'+[guid]::NewGuid().ToString('N')
    $work=Join-Path $tools $name
    $dotnet=Join-Path $tools 'dotnet/dotnet.exe'
    $process=[Diagnostics.Process]::GetCurrentProcess()
    $priority=$process.PriorityClass
    $settings=@{DOTNET_ROOT="$tools/dotnet";DOTNET_CLI_HOME=$tools;DOTNET_PROCESSOR_COUNT='1';NUGET_PACKAGES="$tools/packages";
        DOTNET_CLI_TELEMETRY_OPTOUT='1';MSBUILDDISABLENODEREUSE='1';TEMP=$work;TMP=$work;LOCALAPPDATA=$work;APPDATA=$work}
    $original=@{}
    $null=New-Item -ItemType Directory -Path $work
    try {
        $process.PriorityClass='BelowNormal'
        foreach ($key in $settings.Keys) {
            $original[$key]=[Environment]::GetEnvironmentVariable($key)
            [Environment]::SetEnvironmentVariable($key,$settings[$key])
        }
        $runners=@{}
        foreach ($version in $Versions) {
            $code=$version.Replace('.','')
            $package=if($version -eq '0.15.6'){'war-0156-final'}elseif($version -in '0.18.0','0.18.1','0.18.2','0.18.3','0.18.4','0.18.5','0.18.6','0.18.7','0.18.8','0.18.9','0.18.10','0.18.11','0.18.12'){"seat-$code-final"}else{"seat-$code-dev"}
            $dll=Join-Path $tools "$package/data_Sovereign_windows_x86_64/Sovereign.dll"
            if ((Get-Item -LiteralPath $dll).VersionInfo.FileVersion -ne "$version.0") {throw "Missing preview $version"}
            $folder=Join-Path $work $code
            $null=New-Item -ItemType Directory -Path $folder
            Set-Content -LiteralPath "$folder/Program.cs" -Value $source -Encoding utf8
            $path=[Security.SecurityElement]::Escape($dll)
            $project=@"
    <Project Sdk="Microsoft.NET.Sdk">
      <PropertyGroup>
        <OutputType>Exe</OutputType>
        <TargetFramework>net8.0</TargetFramework>
        <ImplicitUsings>enable</ImplicitUsings>
        <Nullable>enable</Nullable>
      </PropertyGroup>
      <ItemGroup><Reference Include="Sovereign"><HintPath>$path</HintPath></Reference></ItemGroup>
    </Project>
"@
            Set-Content -LiteralPath "$folder/PreviewCheck.csproj" -Value $project -Encoding utf8
            & $dotnet build "$folder/PreviewCheck.csproj" -c Release -m:1 -p:NuGetAudit=false -p:UseSharedCompilation=false --nologo --verbosity quiet | Out-Host
            if ($LASTEXITCODE){throw "Cannot build test host for $version"}
            $runners[$version]="$folder/bin/Release/net8.0/PreviewCheck.dll"
        }
        & $Run $dotnet $runners "$base/Data"
    } finally {
        foreach($key in $original.Keys){[Environment]::SetEnvironmentVariable($key,$original[$key])}
        $process.PriorityClass=$priority
        # Windows can retain the just-exited host DLL briefly. Recheck the
        # exact disposable directory and every remaining entry on each retry.
        for($attempt=0;$attempt -lt 6;$attempt++){
            $dir=Get-Item -LiteralPath $work -Force
            if ($dir.FullName -ne $work -or $dir.Parent.FullName -ne $tools -or $dir.Name -ne $name -or
                $dir.Name -notmatch '^seat-probe-[a-f0-9]{32}$' -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Unexpected test directory' }
            $files=$dir.GetFileSystemInfos('*',[IO.SearchOption]::AllDirectories)
            if ($files|Where-Object {($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $_.Extension -in '.save','.bak','.gz'}){throw 'Unexpected file or link in test directory'}
            if($attempt -eq 0){$bytes=($files|Where-Object {$_ -is [IO.FileInfo]}|Measure-Object Length -Sum).Sum}
            try {
                Remove-Item -LiteralPath $dir.FullName -Recurse -Force -ErrorAction Stop
                break
            } catch [System.IO.IOException] {
                if(!(Test-Path -LiteralPath $work)){break}
                if($attempt -eq 5){throw}
                Start-Sleep -Milliseconds (100 -shl $attempt)
            }
        }
        if (Test-Path -LiteralPath $work){throw 'Incomplete cleanup'}
        Write-Verbose "Cleared $bytes bytes"
    }
}
