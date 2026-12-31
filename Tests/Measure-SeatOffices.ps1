# Compare the published registers against the read-only campaign results.
# All output goes to the pipeline. This command never opens or writes a save.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$InputDirectory,
    [string]$ReportDirectory=(Join-Path $PSScriptRoot '..\Docs\SeatOfPower')
)
$ErrorActionPreference='Stop'
function Read-OfficeEvidence([string]$Name,[string]$Prefix,[string]$Ending,[int]$Columns,[int]$Start){
    $rows=@(Get-Content -LiteralPath (Join-Path $InputDirectory $Name) -Encoding utf8)
    if(!$rows -or !$rows[-1].StartsWith($Ending)){throw "Unfinished run in $Name"}
    $data=@{}
    foreach($line in $rows){
        if(!$line.StartsWith($Prefix+'|')){continue}
        $fields=$line.Split('|')
        $id=[int]$fields[1]
        if($fields.Length -ne $Columns -or $id -lt $Start -or $id -gt 765 -or $data.ContainsKey($id)){
            throw "Malformed or duplicate row in $Name for $id"
        }
        $data[$id]=$fields
    }
    if($data.Count -ne 766-$Start){throw "Incomplete roster in $Name"}
    return $data
}
$offices=Read-OfficeEvidence 'seat-handovers.log' 'Office' 'Handover ·' 8 18
$advice=Read-OfficeEvidence 'seat-briefings.log' 'Brief' 'Founding advice ·' 10 1
$coverage=@(Import-Csv -LiteralPath (Join-Path $ReportDirectory 'Coverage.csv'))
$survey=@(Import-Csv -LiteralPath (Join-Path $ReportDirectory 'CampaignSurvey.csv'))
if($survey.Count -ne 765 -or $coverage.Count -ne 765){throw 'Incomplete campaign reports'}
$seen=@{}
$ceremonies=@{}
foreach($id in 18..765){
    $row=$offices[$id]
    if($coverage[$id-1].Government -cne $row[2] -or $row[7].Split(' · ').Length -ne 8 -or
        !$row[5] -or $ceremonies.ContainsKey($row[5])){throw "Wrong name, traits or ceremony for $id"}
    $ceremonies[$row[5]]=$id
}
foreach($volume in 'Company','Academic','Industry','Sport','Culture','Society','Coast','Realm','Frontier','Community'){
    $file=Join-Path $ReportDirectory ($volume+'Registers.md')
    $doc=[IO.File]::ReadAllText($file).Replace([string][char]13,'')
    foreach($entry in [regex]::Split($doc,'(?m)^## ')|Select-Object -Skip 1){
        $id=[int]$entry.Substring(0,3)
        if($id -lt 191 -or $id -gt 765 -or $seen.ContainsKey($id)){throw "Misplaced or duplicate entry $id"}
        $seen[$id]=$true
        $sample=$survey[$id-1]
        $row=$offices[$id]
        $brief=$advice[$id]
        if($sample.Number -ne [string]$id -or $sample.Government -cne $row[2] -or
            !$entry.StartsWith("$id $($row[2])"+[char]10)){throw "Incorrect heading at $id"}
        $closing=8-[int]$row[6]
        $snippets=@($row[3],$row[5],$row[7],$brief[9],"**Inspect ","> ",
            "$($sample.ActiveStarts) of 6 starts acted. $($sample.Decisions) decision",
            "$($sample.MissedPaydays) missed payday","$($sample.HonouredStarts) start",
            "eight-day comparison matched $($row[6]) decision","and $closing abstention")
        foreach($option in $brief[2..7]){
            $snippets+=if($option -eq 'Hold'){'Wait'}else{$option -replace ' \(0\)$',' (free)'}
        }
        foreach($snippet in $snippets){
            if(!$entry.Contains($snippet)){throw "Stale $volume entry $id for $snippet"}
        }
    }
}
if($seen.Count -ne 575){throw 'Incomplete register set'}
[pscustomobject]@{
    Handovers=$offices.Count
    Ceremonies=$ceremonies.Count
    AdvicePositions=$advice.Count*6
    Reports=$seen.Count
}
