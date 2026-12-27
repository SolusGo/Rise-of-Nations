# Tess Moor and the founding of Mossfield

Aurelia won on day 160 with **263.3 points**, 88 residents across two settlements, 435 food and 1,274 gold. The country survived eleven days of war and a crop shutdown that emptied its food stores. By day 125 every resident was eating a full meal again.

## Replay the campaign

These results use the 0.11.248 gameplay rules and the installed Windows build. The player's decisions use the same commands available in the game. The two neighbouring governments acted independently. The scenario gives no extra supplies or instant completions.

Both runs produced identical files, including every order, all 160 daily entries, the chronicle, both shipping saves, the crisis saves and the final state. The [previous account](https://github.com/SolusGo/Rise-of-Nations/tree/5815b36/Docs/Campaign) records an earlier outcome under the same player strategy.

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
| 59–72 | The first grain came by land. An export worker carried food to the dock on day 69. A cargo ship carrying six food sailed on day 70 and delivered on day 72. The agreement moved 90 food in 15 shipments, including twelve sea deliveries, at five gold per lot of six. |
| 75–99 | Tess joined the infantry on day 75. Occupied homes and local employment established Mossfield on day 79. All eight recruits formed Orchard Watch on day 99, with Tess in command and company supply enabled. |
| 103–109 | Aurelia declared war on Crimson March. Tess fought in three engagements on days 104–105 and reached Veteran on day 105. The engagements recorded four military deaths and eleven civilian deaths across both sides. The company withdrew on day 107. Meal coverage fell to 92.97% on day 108 and recovered the next day. |
| 110–114 | On day 114 Aurelia accepted Crimson March’s offer of white peace without reparations, then suspended farm staffing. Over eleven days of war Aurelia paid 66 gold in upkeep. The cumulative shortfall in daily receipts compared with the opening rate reached 180.62 gold. |
| 119–125 | Meal coverage fell to 50.72% on day 119. Stores ran dry on day 123. Coverage reached its low of 11.59% on day 124 when the player reopened the fields to four workers each. Full meals returned on day 125. |
| 126–160 | Full meals held through victory. Tess reached Officer on day 142. The last grain shipment arrived on day 144. Mossfield grew from a hamlet to a village on day 153. All eight members of Orchard Watch remained in service under Tess. |

### Following a supply decision

On day 104 Edric Lark reported that he could find no clear detour for Orchard Watch and asked for an escort. The threat persisted the following day. On day 107 Mara Alder requested protection for a later run. The reports identify the individual carriers, so the player can assign an escort to the worker carrying the next meal. Search the generated `chronicle.tsv` for `MilitarySupply` to see each decision.

![Verdant League’s embassy showing land and sea deliveries](embassy.png)

![Orchard Watch in Crimson March on day 106](battle.png)

![Aurelia's share of military costs on day 106](costs.png)

![Meal coverage during the deliberate interruption on day 123](crisis.png)

## Follow Tess

Open the citizen register, find **Tess Moor #77**, and select **Life on map**. Select her enlistment, appointment or day-104 engagement. The gold diamond marks the selected event’s recorded location. The map uses the nearest recorded borders, so a day-104 event appears on the day-101 snapshot. No daily borders are inferred. **Biography** returns to her life record and **Follow citizen** follows her on the live map.

![Tess Moor’s service on the historical atlas](atlas.png)

## Save and reload evidence

The runner wrote the crisis save to disk before any day-123 orders. It read that file into a second simulation, repeated the remaining orders and compared the full serialised states on each day through victory. All **38** comparisons matched. Separate four-day reload comparisons from the port haul and voyage saves passed. All six Windows screenshots use the regenerated checkpoints. This demonstration is distinct from the all-AI endurance run, synthetic population benchmarks and controlled combat fixtures.

![Endurance results on day 160](victory.png)

## Play a different decision on day 99

Run the following command after the story. It reads the day-99 save without modifying the original orders or results.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign-overrides .tools/replay
```

The player forms Home watch, keeps automatic reinforcement off, requests one scout, proposes wage relief and orders a single house at a surveyed location. Automatic housing and staffing for manually placed sites stay off. The player pauses general administration on days 99 and 109 and resumes it on days 100 and 110. Worker #191 holds position until explicitly released on day 123, when the player also turns automatic housing back on.

On day 147 the country had 70 residents. House #198 was complete and scout #151 had joined Home watch. The replay reloaded a second copy daily. All 48 comparisons matched. This branch makes different decisions and does not contribute to the victory score above.

## Keep a shipping route open

From the original day-123 checkpoint, run the following branch.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign-access .tools/replay
```

On day 138 Aurelia offered to extend its grain contract by 16 days. After the supplier agreed, the contract lasted until day 161, but the permit still ended on day 149. The branch handed Aurelia to the AI on day 141. The buyer proposed 12 more days of commercial access and the seller accepted. Two more ships delivered 12 food after the original expiry. In the player branch that let access lapse, no additional food arrived after expiry. The test also checks refusal, a shorter counteroffer, cancellation, a fresh offer after expiry and the absence of military passage. The main campaign and its saves are unchanged.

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
