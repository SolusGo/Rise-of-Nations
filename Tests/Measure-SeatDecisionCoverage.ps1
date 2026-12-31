# Verify the 100 unresolved decision paths from the 0.17.22 opening survey.
# Run against a release runner, or consume completed console logs from that
# same runner. Scenarios deliberately supply contextual prerequisites.
[CmdletBinding(DefaultParameterSetName='Run')]
param(
    [Parameter(ParameterSetName='Run')][string]$Runner=(Join-Path $PSScriptRoot 'bin/Release/net8.0/SimulationChecks.dll'),
    [Parameter(ParameterSetName='Run')][string]$Dotnet='dotnet',
    [Parameter(Mandatory,ParameterSetName='Read')][string]$InputDirectory,
    [switch]$Details
)
$ErrorActionPreference='Stop'
$docs=Join-Path $PSScriptRoot '../Docs/SeatOfPower'
$targets=@(Import-Csv -LiteralPath "$docs/DecisionFollowUp01722.csv" | Where-Object {
    [int]$_.Age -eq 1 -and [int]$_.CumulativeIds -lt 3
} | ForEach-Object {[int]$_.Number} | Sort-Object -Unique)
if($targets.Count -ne 100){throw 'Unexpected follow-up cohort.'}
$names=Import-Csv -LiteralPath "$docs/Coverage.csv"
$groups='absurd','adventure','characters','commerce','community-cases','defence','districts',
        'ecology','entertainment','executive','exile','fantasy','finance','health',
        'hobby','internet','laboratory','league','legion','maritime','media',
        'network','nomad','origin','outlaw','persona','realm','republic',
        'revolution','royal','science','sports','synod','transit','utopia',
        'votive','works','workshop'
$rows=@{}
foreach($group in $groups){
    if($PSCmdlet.ParameterSetName -eq 'Read'){
        $lines=@(Get-Content -LiteralPath (Join-Path $InputDirectory "certified-seat-$group.log"))
    } else {
        $lines=@(& $Dotnet $Runner "--seat-$group" --trace-decisions ($targets -join ','))
        if($LASTEXITCODE){throw "Scenario check failed for $group."}
    }
    if(!$lines.Count -or $lines[-1] -cne "TRACE OK --seat-$group"){throw "Incomplete trace for $group."}
    foreach($line in $lines){
        if(!$line.StartsWith('EVIDENCE ')){continue}
        $entry=$line.Substring(9) | ConvertFrom-Json
        $id=[int]$entry.Number
        if($id -notin $targets -or !$entry.Id -or !$entry.Name -or !$entry.Detail -or $entry.Fee -lt 0){
            throw "Invalid action in $group for $id."
        }
        # Ignore numeric targets and any trailing payload, including cargo.
        # Two actions that only differ in these details count at most once.
        $command=$entry.Id -creplace '-?[0-9].*$',''
        if(!$command){throw "Invalid command family for $id."}
        if(!$rows.ContainsKey($id)){$rows[$id]=[System.Collections.Generic.List[object]]::new()}
        $rows[$id].Add([pscustomobject][ordered]@{
            Number=$id;Government=$names[$id-1].Government;Scenario=$group;Day=$entry.Day
            Id=$entry.Id;Type=$command;Name=$entry.Name;Fee=$entry.Fee;NetGold=$entry.NetGold
            Trust=$entry.Trust;Legitimacy=$entry.Legitimacy;Keys=$entry.Keys
            Changes=$entry.Changes;Description=$entry.Detail
        })
    }
}
$result=@(foreach($id in $targets){
    $identity=$names[$id-1]
    if([int]$identity.Number -ne $id -or !$rows.ContainsKey($id)){throw "Unverified government $id."}
    $all=$rows[$id]
    # Require three distinct command families and three different sets of
    # changed institutional accounts. Spend and the minute alone never qualify.
    $effective=@($all|Where-Object Keys)
    $commands=@($effective.Type|Sort-Object -Unique -CaseSensitive)
    $effects=@($effective.Keys|Sort-Object -Unique -CaseSensitive)
    $witness=$null
    :triples foreach($first in $effective){
        foreach($second in $effective){
            if($second.Type -ceq $first.Type -or $second.Keys -ceq $first.Keys){continue}
            foreach($third in $effective){
                if($third.Type -cin $first.Type,$second.Type -or $third.Keys -cin $first.Keys,$second.Keys){continue}
                $witness=@($first,$second,$third)
                break triples
            }
        }
    }
    if(!$witness){throw "Missing three independent commands for $id."}
    [pscustomobject][ordered]@{
        Number=$id;Government=$identity.Government;Category=$identity.Category;Institution=$identity.Institution
        Scenarios=($all.Scenario|Sort-Object -Unique) -join ' '
        Traced=$all.Count;DistinctCommands=$commands.Count;DifferentAccountSets=$effects.Count
        Examples=($witness|ForEach-Object {"$($_.Name) ($($_.Fee) gold)"}) -join ' / '
        Commands=$commands -join ' '
        AccountChanges=($effective|ForEach-Object {"$($_.Type) [$($_.Keys)]"}|Sort-Object -Unique) -join ' / '
    }
})
if($Details){
    foreach($id in $targets){$rows[$id].ToArray()}
} else {$result}
