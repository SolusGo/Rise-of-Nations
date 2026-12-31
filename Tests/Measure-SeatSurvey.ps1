# Aggregate the seven annual campaign commands without retaining their world data.
# Output is a single object per charter, suitable for Export-Csv.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$InputDirectory,
    [switch]$Breakdown,
    [string]$Coverage=(Join-Path $PSScriptRoot '..\Docs\SeatOfPower\Coverage.csv')
)
$ErrorActionPreference='Stop'
$names=@(Import-Csv -LiteralPath $Coverage)
if($names.Count -ne 765){throw 'Expected all 765 coverage entries.'}
$rows=@{}
$worlds=@{}
$fields='Id','Age','Seed','Local','Decisions','Fees','Gold','Missed','Meals','CrisisDays','Clearances','Honours','Population','Choices'
foreach($group in 'court','district','ballot','ministry','commons','highlands','frontier'){
    $path=Join-Path $InputDirectory "seat-$group-campaigns.log"
    $lines=Get-Content -LiteralPath $path
    if(!$lines -or $lines[-1] -notlike 'Court campaigns*four reloads per country.*'){
        throw "Unfinished campaign file $path"
    }
    $lines |Where-Object {$_ -match '^\d+,'} |ConvertFrom-Csv -Header $fields |ForEach-Object {
        $id=[int]$_.Id
        $age=[int]$_.Age
        $seed=[int]$_.Seed
        $key="$id/$age"
        if($id -lt 1 -or $id -gt 765 -or $age -notin 1,5,8,11,14,0 -or $rows.ContainsKey($key) -or
            [bool]::Parse($_.Local) -ne ($age -in 1,8,14) -or $seed -le 0 -or
            ($worlds.ContainsKey($seed) -and $worlds[$seed] -ne $age)){
            throw "Duplicate or invalid campaign at $key in $path"
        }
        foreach($field in 'Decisions','Fees','Missed','Meals','CrisisDays','Clearances','Honours','Population'){
            if($_.$field -notmatch '^\d+$'){throw "Invalid $field at $key"}
        }
        if([int]$_.Decisions -gt 24 -or [int]$_.Missed -gt 24 -or [int]$_.Meals -gt 24 -or
            [int]$_.CrisisDays -gt 24 -or [int]$_.Clearances -gt [int]$_.CrisisDays){
            throw "Impossible campaign counts at $key"
        }
        $rows[$key]=$_
        $worlds[$seed]=$age
    }
}
if($rows.Count -ne 4590 -or $worlds.Count -ne 252){throw 'The survey must cover six starts per government across 252 seeded worlds.'}
foreach($id in 1..765){
    $name=$names[$id-1]
    if([int]$name.Number -ne $id -or !$name.Government){throw "Invalid identity at $id"}
    $actions=0
    $fees=0
    $missed=0
    $meals=0
    $honours=0
    $cleared=0
    $quiet=@()
    $waiting=@()
    $short=@()
    $detail=[ordered]@{Category=$name.Category;Objective=$name.Achievement}
    $decisions=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach($age in 1,5,8,11,14,0){
        $rec=$rows["$id/$age"]
        if($Breakdown){
            $era=if($age){"Age$age"}else{'Timeless'}
            $detail[$era+'Decisions']=[int]$rec.Decisions
            $detail[$era+'MissedPaydays']=[int]$rec.Missed
            $detail[$era+'CrisisDays']=[int]$rec.CrisisDays
            $detail[$era+'Clearances']=[int]$rec.Clearances
            $detail[$era+'Honours']=[int]$rec.Honours
            foreach($choice in ($rec.Choices -split ' ')){if($choice){[void]$decisions.Add($choice)}}
        }
        $actions+=[int]$rec.Decisions
        $fees+=[int]$rec.Fees
        $meals+=[int]$rec.Meals
        $missed+=[int]$rec.Missed
        if([int]$rec.Decisions -eq 0){$quiet+=$rec.Seed}
        if([int]$rec.Missed -gt 0){$short+=$rec.Seed}
        if([int]$rec.Honours -gt 0){$honours++}
        if([int]$rec.Clearances -gt 0){$cleared++}
        elseif([int]$rec.CrisisDays -gt 0){$waiting+=$rec.Seed}
    }
    $summary=[ordered]@{
        Number=$id
        Government=$name.Government
        Starts=6
        ActiveStarts=6-$quiet.Count
        Decisions=$actions
        PostedGold=$fees
        MissedPaydays=$missed
        StartsWithMissedPay=$short.Count
        MealShortfalls=$meals
        CrisisStarts=$waiting.Count+$cleared
        LaterClear=$cleared
        HonouredStarts=$honours
        QuietSeeds=$quiet -join ' '
        NoClearDaySeeds=$waiting -join ' '
        MissedPaySeeds=$short -join ' '
    }
    if($Breakdown){
        # An action may carry a target ID. Count exact commands, never
        # interpret different targets as different mechanic designs.
        $detail['DistinctCommands']=$decisions.Count
        $detail['CommandIds']=($decisions | Sort-Object -CaseSensitive) -join ' '
        foreach($key in $detail.Keys){$summary[$key]=$detail[$key]}
    }
    [pscustomobject]$summary
}
