# Tess Moor and the founding of Mossfield

Aurelia won on day 160 with 262.4 points, ahead of Verdant League at 247.0 and Crimson March at 185.9. The country had 86 residents in two settlements, 527 food and 1,405 gold. This was one three-nation game played through the simulation's player controls. There were no grants, forced votes, changes to the opposition or instant completions.

## Replay the campaign

In 0.11.192, independent soldiers stopped pursuing occupied service points after collecting their rations. Crimson March signed peace after 14 days at war, reaching 35.79 weariness. Aurelia paid 84 gold in military upkeep. Receipts fell 152.76 gold short of the total expected at the opening daily rate. Crimson March agreed to freight access with Verdant League on day 117 and an iron contract on day 120. Aurelia received its eleventh grain shipment by sea during day 139.

Two runs matched the daily measurements, commands, chronicle and final save byte for byte. The [earlier replay](https://github.com/SolusGo/Rise-of-Nations/tree/3daab8b/Docs/Campaign) shows how the same player strategy led to peace on day 121 under the previous supply rules.

Run this from the repository root with .NET 8. Use an empty output directory. Rerunning writes the same filenames.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign-story .tools/replay
```

Seed **42**, Standard Archipelago, local inventories, diplomacy, day-160 Endurance. The founding nations each started with five citizens. The player chose a Commonwealth for Aurelia with no optional traits. The other two nations retained their starting profiles and made their own decisions. Reconnaissance, seasonal weather, living population and monetary economy were off.

The [order log](orders.tsv) gives days, ticks, building coordinates, staffing rules and unit orders. The [daily report](daily.tsv) gives the population, local food totals, meals, settlements, army, leadership and trade. [CampaignStory.cs](../../Tests/CampaignStory.cs) applies orders at the start of the day, including site limits as buildings finish and acceptance of a peace offer when it arrives. The runner writes the chronicle, player commands, daily measurements and JSON checkpoints to the requested directory. The saves stay local.

## What happened

| Day | Observed result |
| --- | --- |
| 1–19 | Farms, a marketplace and a lumber camp supported the opening. Edric Vale succeeded Orla Moor by election on day 11. Staff at the Civic Office finished Seed selection on day 19, raising food productivity by 10%. |
| 26–55 | Tess Moor was born on day 26 and first recorded as a builder on day 42. Verdant League signed freight access on day 39 and a grain agreement on day 55. |
| 59–72 | The first grain came by land. An export worker carried food to the dock on day 69. A cargo ship carrying six food sailed on day 70 and delivered on day 72. The agreement moved 84 food in 14 shipments, including eleven sea deliveries, at five gold per lot of six. |
| 75–99 | Tess joined the infantry on day 75. Occupied homes and local employment established Mossfield on day 79. All eight recruits formed Orchard Watch on day 99, with Tess in command and company supply enabled. |
| 103–109 | Aurelia declared war on Crimson March and marched in column. Tess fought in three engagements on days 104–106 and reached Veteran on day 106. The player withdrew the company on day 107. The three engagements recorded five military and five civilian deaths overall. Two Aurelians died in combat. Meal coverage fell to 87.5% on day 108. |
| 110–127 | The player suspended farm staffing on day 114 and proposed peace on day 116. Crimson March accepted the next day with 20 gold in reparations. Meal coverage fell to 49.25% on day 119. The player reopened the farms on day 124, authorising four workers per field. After a brief recovery, coverage dipped to 94.28% on day 127. No Aurelian starved to death. |
| 128–160 | Full meals held through victory. Mossfield grew from a hamlet to a village on day 156. Tess retained command and all eight members of Orchard Watch were still serving. |

![Verdant League’s embassy showing land and sea deliveries](embassy.png)

![Orchard Watch in Crimson March on day 106](battle.png)

![Aurelia's share of military costs on day 106](costs.png)

![Meal coverage during the deliberate interruption on day 123](crisis.png)

## Follow Tess

Open the citizen register, find **Tess Moor #77**, and select **Life on map**. Select her enlistment, appointment or day-104 engagement. The gold diamond marks the selected event’s recorded location. The map uses the nearest recorded borders, so a day-104 event appears on the day-101 snapshot. No daily borders are inferred. **Biography** returns to her life record and **Follow citizen** follows her on the live map.

![Tess Moor’s service on the historical atlas](atlas.png)

## Save and reload evidence

The runner wrote the crisis save to disk before any day-123 orders. It read that file into a second simulation, repeated the remaining orders and compared the full serialised states on each day through victory. All **38** comparisons matched. Separate four-day reload comparisons from the port haul and voyage saves passed. This demonstration is distinct from the all-AI endurance run, synthetic population benchmarks and controlled combat fixtures.

![Endurance results on day 160](victory.png)

## Recreate the images

After the replay, use a Windows export built from this checkout or a Godot .NET console executable with the project open from its root. The commands below use the local Windows export. Each command mounts a real checkpoint at zero speed, captures the requested screen and exits.

```powershell
$exe = ".tools/supply/SOVEREIGN.console.exe"
$dir = (Resolve-Path .tools/replay).Path
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-99.json" --embassy --partner=1 "--output=$dir/embassy.png"
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-106-noon.json" --person=77 "--output=$dir/battle.png"
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-106-noon.json" --embassy --partner=2 "--output=$dir/costs.png"
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-123-noon.json" "--output=$dir/crisis.png"
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-160.json" --person=77 --atlas --date=104 "--output=$dir/atlas.png"
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-160.json" --result "--output=$dir/victory.png"
```
