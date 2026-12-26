# Tess Moor and the founding of Mossfield

Aurelia won on day 160 with 263.6 points, ahead of Verdant League at 238.6 and Crimson March at 126.5. The country had 88 residents in two settlements, 444 food and 1,419 gold. This was one three-nation game played through the simulation's player controls. There were no grants, forced votes, changes to the opposition or instant completions.

## Replay the campaign

The 0.11.150 supply changes first affected the daily record on day 98. All 58 residents ate that day. The opponent offered peace before the player's scheduled proposal, ending the war ten days earlier than in 0.11.148. Two independent runs matched daily measurements, commands, chronicle and final save byte for byte.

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
| 59–72 | The first grain came by land. An export worker carried food to the dock on day 69. A cargo ship carrying six food sailed on day 70 and delivered on day 72. The full agreement moved 90 food, including 11 sea deliveries, at five gold per lot of six. |
| 75–99 | Tess joined the infantry on day 75. Occupied homes and local employment established Mossfield on day 79. All eight recruits formed Orchard Watch on day 99, with Tess in command and company supply enabled. |
| 103–109 | Aurelia declared war on Crimson March and marched in column. Tess fought in three engagements on days 104–106 and reached Veteran on day 105. The player withdrew the company on day 107. Engagement 3 recorded six civilian deaths. Meal coverage fell to 87.5% on day 108. |
| 114–126 | The player suspended farm staffing and accepted peace on day 115. Meal coverage fell to 42% on day 124. Tess was promoted to officer that day. The player reopened farms with four workers allowed per field. Full meals returned on day 126. No Aurelian starved to death. |
| 127–160 | Coverage briefly dipped to 95% on day 127. Full meals resumed the next day and held through victory. All eight members of Orchard Watch were still serving. |

![Verdant League’s embassy showing land and sea deliveries](embassy.png)

![Orchard Watch in Crimson March on day 106](battle.png)

![Meal coverage during the deliberate interruption on day 123](crisis.png)

## Follow Tess

Open the citizen register, find **Tess Moor #77**, and select **Life on map**. Select her enlistment, appointment or day-104 engagement. The gold diamond marks the selected event’s recorded location. The map uses the nearest recorded borders, so a day-104 event appears on the day-101 snapshot. No daily borders are inferred. **Biography** returns to her life record and **Follow citizen** follows her on the live map.

![Tess Moor’s service on the historical atlas](atlas.png)

## Save and reload evidence

Version 0.11.113 changed how homes share local depots. The player orders stayed the same. The first change to the daily report appeared on day 118. A second run reproduced the daily report, orders, chronicle and final save byte for byte.

The runner wrote the crisis save to disk before any day-123 orders. It read that file into a second simulation, repeated the remaining orders and compared the full serialised states on each day through victory. All **38** comparisons matched. Separate four-day reload comparisons from the port haul and voyage saves passed. This demonstration is distinct from the all-AI endurance run, synthetic population benchmarks and controlled combat fixtures.

![Endurance results on day 160](victory.png)

## Recreate the images

After the replay, use a Windows export built from this checkout or a Godot .NET console executable with the project open from its root. The commands below use the local Windows export. Each command mounts a real checkpoint at zero speed, captures the requested screen and exits.

```powershell
$exe = ".tools/supply/SOVEREIGN.console.exe"
$dir = (Resolve-Path .tools/replay).Path
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-99.json" --embassy --partner=1 "--output=$dir/embassy.png"
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-106-noon.json" --person=77 "--output=$dir/battle.png"
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-123-noon.json" "--output=$dir/crisis.png"
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-160.json" --person=77 --atlas --date=104 "--output=$dir/atlas.png"
& $exe --resolution 1440x900 -- --render-check "--campaign-save=$dir/day-160.json" --result "--output=$dir/victory.png"
```
