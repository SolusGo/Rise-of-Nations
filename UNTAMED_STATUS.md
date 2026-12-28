# SOVEREIGN v0.13.2 · The Untamed World — Food & Survival

[Launch and player guide](Docs/Untamed/README.md) · [Facilities, recipes and species](Docs/Untamed/Catalogue.md) · [Windows runs](Docs/Untamed/benchmarks-0.13.2.csv) · [Fixed simulation runs](Docs/Untamed/simulation-0.13.2.csv) · [Patch notes](CHANGELOG.md)

**18 of 18 phases delivered.** The 25 acceptance questions below have implementation evidence. This is 100% of the F0–F17 release checklist. The evidence includes campaign outcomes, separate controlled scenarios and rendered Windows checks. Coverage is an engineering assessment of the tested paths. It cannot predict every combination of seed, government, policy, hardware and player strategy.

Double-click **SOVEREIGN** or **Play SOVEREIGN.cmd** on this Windows installation. The local build lives in `.tools/untamed-0132`. Use a new game with **Food · Standard** for the new systems. Earlier builds, personal saves and nation presets were kept separate. New saves require version 28 support.

## Implementation checklist

| Phase | Delivered and tested |
| --- | --- |
| F0 | Isolated baselines at `85e78cd`, `fb6adde` and `1008b43`. Kept earlier launchable installations. |
| F1 | 58 food commodities, 17 materials and legacy provisions. Expiry, reservations, read-only queries, cargo identity and stable withdrawal with 193 mixed lots. |
| F2 | 40 wildlife profiles. Regional movement, predator feeding, recovery, extinction, recolonisation and persistent removal. |
| F3 | Hunting orders, quotas, protected areas, joint attacks, carcass recovery, byproducts, foraging and seed collection. |
| F4 | Shore, offshore and boat fishing, recoverable populations and fish and shellfish aquaculture. A worker steers each skiff. |
| F5 | 17 livestock species, capture, breeding, renewable products and work. Grazing, physical sales, returns, stranding and payment. |
| F6 | 13 field crops, seeds, irrigation, soil, rotation, seasons, improvements and fallow. Full meals for up to 785 people in a 24-day trial. |
| F7 | 29 paid additions and a community hearth. All 58 recipes, fuel, preservation, refrigeration and grid failure exercised. Upgrades share host buildings. |
| F8 | Six allocation policies, four diet groups, household meals, hunger, relief, reserve locks and fair competition for remote stock. |
| F9 | Personal rations, company reserves, ambushes, escort routes, foraging and physical resupply. |
| F10 | 281 technologies across 16 Ages. 32 existing projects link to food progression. No separate research IDs added. All 30 facility gates exercised. |
| F11 | 16 pages, 15 map layers and three automation presets. Reversible pause, retained scroll and long-name tests on a populated ledger. |
| F12 | Seasonal prices, paid sales, gifts, livestock drives, treaties, emergency imports, crop and herd warnings, precautions, famine and relief. |
| F13 | AI grid siting, staffing, workshop freight and automated fabrication with pooled and local storage. War, trade and recovery after forced depletion. |
| F14 | Animal shapes, size, gait, juveniles, pasture activity, field and workshop details, fishing crews and 35 positional sound cues. |
| F15 | Six presets and configurable rules. Version 28 state, including in-flight freight and paused company orders. Tested 12 previous-version configurations. |
| F16 | Regional groups, bounded histories, batched food queries, matched frame and tick tests, long campaigns and save comparisons. |
| F17 | Balance, regression suite, separate Windows export, saved-game checks, launcher, guide, captures and patch notes. |

## Acceptance questions

| # | Result | Evidence |
| ---: | --- | --- |
| 1 | Yes, with starting provisions | Seed 43 hunter founders grew from 5 to 10 in 20 days on a fixed Primitive map. Separate orders verified plant collection. |
| 2 | Yes | Seed 17 island founders grew from 5 to 10 with 25 landings and no hunting or gathering. |
| 3 | Yes | The viewport test clicks Food, chooses Hunting and Mark Hunt, drags a rectangle and checks that a hunting ground exists without a housing district. |
| 4 | Yes, by group | Habitat checks, moving herds, predator kills and fish recovery. Species regeneration varies with settings and season. |
| 5 | Yes | A kill yields no stock before pickup. A worker can reach remains after the herd moves and return meat and other products. |
| 6 | Yes | Directed capture and acclimation of wild sheep passed with both inventory systems. |
| 7 | Yes | Breeding, housing and milk production passed. A four-season test covered all 17 species with at least 136 animals and 294.6 feed consumed. |
| 8 | Yes | Pasture controls, drawn grazing reserves and relocation use real site and herd state. |
| 9 | Yes | The crop table drives plot and harvest state. The seasonal colony completed 66 and 60 harvests. |
| 10 | Yes | Planting and harvest windows, seasonal growth, water and grazing are used by production. Cold and dry winter tests passed. |
| 11 | Yes | Fish expired, compostable waste appeared and shipments aged. Five units lost in transit reconciled in the transport test. |
| 12 | Yes | Drying, smoking, bottling, salting, jars and storage alter product life or decay. |
| 13 | Yes | Active refrigeration needs grid power. Stored cold falls after power loss. A fuel and blackout test passed. |
| 14 | Yes | National or reachable local food supplies serve households at roll call. A locked emergency reserve can still cause hunger. |
| 15 | Yes in local inventory mode | Company resupply, mobile delivery, depot priority and actual carrier delivery have automated coverage. |
| 16 | Yes | The three levels of automation and individual switches support unattended work or direct orders. |
| 17 | Yes in both economies | Three AI nations on seed 42 advanced to Age 16. The production chain reached nutrient fabrication in both runs. An additional local seed 47 run also made 24 fabricated meals. |
| 18 | Yes for tested migrations | Twelve fixture configurations from versions 25–27, both economies and both campaign types, loaded and replayed. |
| 19 | Yes for tested starts and progression | 16 fixed starts, both storage modes and two complete player-command replays. |
| 20 | Yes up to 785 tested residents | 96 to 113, 384 to 401 and 768 to 785 with full meals in both inventory modes. The 10,000-person test measured frame and simulation performance only. |
| 21 | Yes | Autonomous economies built and staffed powered lines. A separate controlled shipment test verified the ingredient cost and output through reload. |
| 22 | Yes | Six presets, five complexity labels, density from zero to triple, predator settings, reproduction, migration, starters and food rules. |
| 23 | Yes | Playable export, visible herds, player input, jobs, economy, AI, diplomacy, campaign replay and save/load all exercise the new state. |
| 24 | Verified by system | 82 starting packages funded and credited all 281 projects in both stock modes. All 30 facilities unlocked, 29 additions were paid for and 58 recipes produced goods. Distribution, fishing, hunting and trade policies have direct checks. Interactions between every policy and government remain untested. |
| 25 | Yes, with regressions | See the frame, simulation, allocation and memory measurements below. |

## Verification record for 0.13.2

### Campaigns

- **Player-command progression.** Two automated Primitive-to-Transcendent playthroughs using 0.25× research work reached scientific victory on days 809 and 654. Both ended with 38 residents and 170 discoveries. Separate research checks paid for every project in the catalogue.
- **Early survival.** Primitive hunters on seed 43 killed 40 animals and delivered 130.92 goods. Island fishers on seed 17 landed 118 fish on 25 trips. Both began with 25.2 provisions and grew from five to ten people in 20 days. Two 48-day Standard openings ended at 26/26/26 nationally and 22/24/26 locally. All eight shorter variants also ended with full meals. Opening tests covered all 144 governments for four days in each stock mode. Tests included fixed Ages 1–16, Timeless, Classic, cold and arid livestock settlements. Locked reserves induced famine on day 21 in both inventories, with relief by day 25.
- **Industrial starts.** Seed 42, three AI nations for 144 days. National play reached Ages 12/13/12 with 88/98/94 people and 3,450 batches. Local play reached 10/13/10 with 96/95/95 people and 4,696 batches. National service was below 99% on zero of 432 nation-days, local service on one.
- **Late game.** Three AI nations started in Age 14 with seasons, diplomacy and accelerated research on seed 42. The scenario arranged a first contract, local freight access, depletion on day 16 and war on day 96. The following results cover 192 days. Both economies reached nutrient fabrication with their own production.

| Observation | National | Local |
| --- | --- | --- |
| Age 16 entry days | 81, 77, 95 | 77, 99, 159 |
| Final populations | 125, 138, 114 | 128, 136, 120 |
| Food removed on day 16 | 177.8 | 156.1 |
| First recovery day | 18 | 17 |
| Nation-days below 99% meals | 2 | 1 |
| Paid shipments | 3 | 5 |
| Days at war | 4 | 19 |
| Short soldier-days | 0 of 7,462 | 0 of 7,296 |

These armies used individual soldiers. Separate company tests exercised all six reserves, a real delivery, field gathering, ambush, detour and replay.

### Autonomous industry

Each run began in Age 16 with three AI nations and ran for 240 days. No facilities were placed for the AI. The test observes actual outputs. A local load here means an ingredient trip seen at a sampling point.

| Seed | Storage | Staffed grid nation-days | Observed local loads | Powered batches | Fabricated meals | Nation-days below 99% meals |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 43 | National | 9 | — | 19 | 24 | 0 |
| 43 | Local | 13 | 20 | 34 | 0 | 1 |
| 47 | National | 117 | — | 320 | 264 | 0 |
| 47 | Local | 3 | 24 | 27 | 24 | 1 |

Seed 43's local economy used power without completing the last conversion. Completed stations previously sat idle or missed the kitchen. Operators can fill vacant shifts and retry a paid power cycle after a late delivery. The planner can choose sites near active workshops. A controlled local order traced seeds and compost from pickup through a mid-trip reload to 24 fabricated meals.

### Controlled simulations and regression tests

- **Remote districts.** One Age 16 nation with prebuilt sites and assigned crews on seed 42. Two agricultural districts were 70 metres apart with an outpost another 63 metres away. Freight stopped for days 19–26 while 16 eastern workers stood down. Over three years the population grew from 205 to 250. The outpost missed food for five days and then recorded 41 recovered days. The nation served at least 99% on 66 of 72 days, with a low of 96.3%. There were 201 harvests, 13,445.7 production, 10,559.5 consumption, 2,557.9 waste and 1,781.8 final stock. Absolute inventory drift was 0.01342 units. Reload matched forward simulation.
- **Larger colonies.** At 96, 384 and 768 initial residents, all six 24-day runs had full service. They finished at 113, 401 and 785 respectively. Paired national/local harvest counts were 66/60, 204/192 and 387/328. The largest local colony produced 19,687 units and consumed 12,100.4. It finished with 28 fields waiting for pickup. These are controlled production tests.
- **Targeted fixes.** Two competing households received their correct half shares. Relief reached an outpost with 6.50 delivered after the player order formerly failed before pickup. Unusable stores full of raw goods were skipped. A convoy lost only edible cheese, with the corresponding reduction in the actual lots. Seeds, compost and raw meat were ineligible. Pausing and resuming retained custom switches and company exceptions across a save.
- **Accounting and animals.** All 58 recipes, 29 paid additions, fuel and cooling, freight expiry, replay, population recovery, hunting, harvesting, wild sheep capture, herd drives and all 17 livestock species passed. The four-season livestock scenario maintained at least 136 animals and used 294.6 feed.
- **Research and packaging.** All 281 research projects were commissioned, funded, staffed, credited, dated and reloaded in both stock modes across 82 starting packages. All 30 facility gates passed. The Windows assembly matched 2,248 source values and 162,062 catalogue bytes.
- **Compatibility.** Used generated fixtures with each Timeless/Ages and pooled/local pairing. Version 25 day 12 and 14 matched the earlier checkpoints. Version 26 and 27 day-21 active food worlds loaded and replayed consistently to day 23. Personal saves were never test fixtures.
- **Regression command sets.** The default simulation checks and 16 focused suites passed. These covered the food economy, arrangements for emergency relief, military supply, administration, rail weather, freight routes, earlier Ages progression and full food research. Longer campaigns and Windows tests were run separately.

### Windows checks and manual review

The updated shortcut opened the packaged game and passed the populated 1920×1080 ledger and campaign-purity checks. The Windows x64 export passed the headless game smoke test and a rendered 1280×720 input test for the Food button, hunting grounds, housing, roads, walls, company names, replay, visibility and borders. A returning fisher initially appeared twice. After the fix, the rendered selection test picked the crew on the water. See [the fishing boat](Docs/Untamed/fishing-crew.jpg).

The populated [1024×768 Archipelago trade screen](Docs/Untamed/trade-compact.jpg) used 80 lots, a herd, a field, companies and long names. The test clicked through 16 pages, checked the horizontal bounds of 200 controls, scrolled to the bottom, chose a lot, verified selection and scroll position, switched through 15 overlays and closed the ledger without changing the campaign. It also paused and resumed custom services. These are rendered input checks, supplemented by image and audio review.

The Windows game played 35 wildlife and field cues through positional emitters. Listening to the first mix exposed overly percussive animal and rowing sounds. The second 45.66-second stereo recording used a smoother attack, more pitch in low animal calls and a quieter oar wash. Its peak was 23,997 out of 32,768. Both recordings passed the complete cue list. The review used the engine mix and downmixed previews, without measuring room or speaker acoustics.

### Simulation timings

[Raw results, all twelve runs](Docs/Untamed/simulation-0.13.2.csv). The Release harness used seed 2412, Huge, 20 AI nations, Standard food, starting provisions and housing scaled to the population, 32 warmup ticks and 128 measured ticks. The same harness ran on the old and new simulations with tiered compilation disabled. Values are per-column medians of three runs on this machine under variable development load. Each pair is **0.13.1 / 0.13.2**. The largest spikes, including the first heavy work assignment, are retained.

| Citizens | Total ms | Tick median ms | Tick P95 ms | Worst tick ms | Food ms | Of which wildlife ms | Thread allocations MB |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1,000 | 357.34 / 348.60 | 0.337 / 0.326 | 4.10 / 2.55 | 225.8 / 243.0 | 92.1 / 77.8 | 23.0 / 18.9 | 9.59 / 9.22 |
| 10,000 | 1,646.30 / 1,584.56 | 7.79 / 9.07 | 33.67 / 20.67 | 288.3 / 285.8 | 355.1 / 113.4 | 60.2 / 32.6 | 76.54 / 76.23 |

Food time fell by about 68% at 10,000. The median tick took longer there even as total and P95 improved. For both populations the entire saved state matched byte for byte after accounting for the single schema number. The harness issued the same 534 and 304 route requests respectively. Run with `--food-profile 1000` or `--food-profile 10000`. To reproduce the state check, set `SOVEREIGN_PROFILE_SNAPSHOT` to a new disposable file per run and compare after normalising only the first version field.

### Windows measurements for v0.13.2

The [Windows CSV](Docs/Untamed/benchmarks-0.13.2.csv) includes medians, P95, P99 and maximum frame times, tick durations, allocations, memory, collections, pathfinding and actual speed. The table contains the first five-second sample for each build and workload. Each pair is **0.13.1 / 0.13.2**. Both used the same Windows machine and Radeon RX 5700 XT, 1280×720 Ultra, seed 2412, 20 AI nations, Standard food, Timeless at 1× or Ages with a moving camera at 4×. Benchmarks ran with dummy audio. The 0.13.2 build at `5189798` preceded a final sound-only adjustment. Food and wildlife counters include warmup. Camera movement, housing pauses and different start ticks after warmup affect comparison. GPU timing was unavailable.

| Residents | Speed | FPS | Frame P95 ms | Tick P95 ms | Peak MB | Allocated MB | Actual speed | Food ms | Of which wildlife ms |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 100 | 1× | 119.8 / 122.7 | 9.3 / 9.0 | 21.6 / 20.7 | 446.2 / 447.3 | 8.4 / 9.2 | 1.0 / 1.0 | 4.1 / 3.6 | 2.8 / 2.8 |
| 500 | 1× | 118.1 / 120.3 | 9.5 / 9.1 | 25.9 / 7.0 | 452.4 / 450.9 | 9.6 / 10.7 | 1.0 / 1.0 | 8.0 / 4.0 | 3.9 / 3.2 |
| 1000 | 1× | 112.1 / 114.4 | 10.0 / 9.9 | 36.1 / 24.2 | 443.4 / 446.9 | 10.4 / 10.3 | 1.0 / 1.0 | 11.9 / 4.4 | 4.7 / 3.7 |
| 2500 | 1× | 99.5 / 94.6 | 11.5 / 13.1 | 36.8 / 19.2 | 457.8 / 454.1 | 14.9 / 14.5 | 1.0 / 1.0 | 27.4 / 6.1 | 8.0 / 4.8 |
| 5000 | 1× | 83.9 / 85.2 | 15.6 / 14.9 | 45.7 / 31.4 | 453.4 / 454.0 | 22.5 / 22.6 | 1.0 / 1.0 | 58.0 / 12.8 | 17.5 / 10.7 |
| 10000 | 1× | 62.4 / 65.7 | 25.4 / 37.4 | 70.9 / 31.7 | 463.3 / 459.6 | 36.0 / 36.4 | 1.0 / 1.0 | 131.5 / 13.7 | 29.4 / 9.7 |
| 1000 | 4× | 83.9 / 88.5 | 22.3 / 18.1 | 14.9 / 11.8 | 506.5 / 520.9 | 44.6 / 44.2 | 3.5 / 3.5 | 200.9 / 82.7 | 80.7 / 40.7 |
| 5000 | 4× | 63.4 / 35.1 | 34.2 / 56.1 | 22.6 / 22.0 | 522.4 / 522.8 | 94.9 / 91.7 | 3.7 / 3.7 | 287.1 / 162.6 | 84.3 / 69.5 |

At normal speed the largest average FPS loss was 4.9% at 2,500. The 10,000-person average rose from 62.4 to 65.7 FPS, though frame P95 rose from 25.4 to 37.4 ms. Frame consistency at high load remains a limitation.

The 5,000-person accelerated sample was unusually variable. A second five-second comparison in reverse order measured 96.9 / 73.1 FPS. A longer matched 20-second comparison produced 109.44 / 103.57 FPS, a 5.4% decline, and about 3.5× actual speed in both games. The two builds advanced 561 / 560 ticks with 1,876 route requests each. Frame P95 measured 15.41 / 16.17 ms and the worst frames took 187.81 / 198.57 ms. Tick P95 improved from 9.46 to 6.97 ms and cumulative food time from 424.26 to 155.29 ms. Short runs varied in movement, presentation and save costs. The results do not establish a single cause or a guaranteed frame rate. All three pairs are in the CSV, including the two shorter runs that missed the 10% goal.

## Historical results

### Windows measurements for v0.13.1

Each pair shows **v0.13.0 / v0.13.1**. The table averages two five-second measurements per build and scenario, including the two run-specific percentiles. The [42 observations](Docs/Untamed/benchmarks-0.13.1.csv) retain the raw timings, allocation and route counters and six extra measurements. All used the same machine as the original baseline, seed 2412, 20 AI nations, Ultra, 1280×720, Standard food and 1,149 groups. Timeless used 1× and Ages used 4× with a moving camera. The first two runs used the 0.13.1 candidate before the new-company reserve and industrial staffing fixes. No new companies were staged in those benchmarks.

| Residents | Speed | FPS | Frame P95 ms | Tick P95 ms | Peak MB | Allocated MB | Actual speed | Food ms | Of which wildlife ms |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 100 | 1× | 136.4 / 141.4 | 8.7 / 8.0 | 13.8 / 17.8 | 447.9 / 450.6 | 9.8 / 8.8 | 1.0 / 1.0 | 3.3 / 3.6 | 2.5 / 2.5 |
| 500 | 1× | 130.1 / 125.1 | 9.2 / 9.2 | 17.9 / 26.1 | 457.5 / 452.9 | 12.9 / 10.8 | 1.0 / 1.0 | 6.2 / 7.4 | 3.5 / 3.6 |
| 1000 | 1× | 114.0 / 115.6 | 10.5 / 9.5 | 30.9 / 37.2 | 442.8 / 447.6 | 10.9 / 10.7 | 1.0 / 1.0 | 14.2 / 12.2 | 8.0 / 4.8 |
| 2500 | 1× | 126.2 / 101.3 | 9.7 / 11.3 | 24.2 / 33.7 | 456.8 / 457.2 | 17.7 / 14.9 | 1.0 / 1.0 | 16.3 / 30.0 | 5.7 / 8.8 |
| 5000 | 1× | 99.8 / 85.2 | 13.3 / 15.1 | 22.2 / 47.7 | 452.4 / 452.6 | 24.1 / 22.7 | 1.0 / 1.0 | 37.6 / 62.6 | 12.4 / 19.5 |
| 10000 | 1× | 75.8 / 63.0 | 20.3 / 24.4 | 47.2 / 58.0 | 461.3 / 464.3 | 38.1 / 36.3 | 1.0 / 1.0 | 82.6 / 125.1 | 19.4 / 25.8 |
| 500 | 4× | 122.8 / 109.4 | 12.6 / 13.0 | 6.2 / 6.5 | 533.5 / 544.2 | 123.4 / 119.6 | 3.5 / 3.5 | 93.4 / 99.0 | 41.8 / 44.2 |
| 2500 | 4× | 74.2 / 101.8 | 27.4 / 20.6 | 18.1 / 17.0 | 509.8 / 511.9 | 60.0 / 59.9 | 3.6 / 3.6 | 195.2 / 156.7 | 80.1 / 43.0 |
| 5000 | 4× | 44.3 / 74.6 | 57.8 / 34.0 | 36.0 / 22.3 | 515.1 / 520.9 | 97.0 / 95.1 | 3.9 / 3.7 | 440.5 / 227.6 | 102.0 / 51.5 |

- Frame rate and tick results were mixed. At 1×, the initial 10,000-person average fell from 75.8 to 63.0 FPS. At 4×, the 5,000-person average rose from 44.3 to 74.6 FPS. Neither result alone establishes a speed change. 4× does not consistently sustain the requested speed. Allocated bytes were lower on average in all nine pairs.
- The two largest 1× cases were repeated in alternating build order without a concurrent build, after the reserve fix and before the last industrial staffing change. At 5,000 people, FPS was 85.1 / 87.5 and tick P95 was 56.5 / 46.9 ms. At 10,000, FPS was 62.3 / 63.5 and tick P95 was 75.6 / 73.2 ms. Run-to-run variation, different starting ticks after warmup and shared hardware limit comparisons. Food and wildlife are cumulative subsystem times including warmup. GPU timing was unavailable.
- A final matched 10,000-person pair after the industrial staffing changes recorded 62.7 / 64.1 FPS, 36.48 / 36.22 MB allocated and 60.3 / 76.6 ms tick P95 at 1×. Both sustained normal speed. The higher tail latency warrants follow-up.
- A separate dense wildlife test used 1,788 groups with automation off on a Huge map. Three runs per build after warmup reported median 113.1 / 103.3 ms and 50.56 / 31.72 MiB allocated from day 3 to 15. This is a whole simulation measurement under concurrent development load.

### Earlier Windows measurements for v0.13.0

Each pair shows **v0.12.3 / v0.13.0**. Godot 4.4.1 .NET, Radeon RX 5700 XT, Windows OpenGL Compatibility, Ultra, windowed 1280×720, seed 2412, 20 AI nations. Five measured seconds after warmup, one observation per configuration. The 1× tests use Timeless. The 4× tests use the Ages camera path with autosaves. Matching runs used the first release candidate with Standard food and 1,149 regional groups. The subsequent fixes to the settings dialog, map drawing, byproduct limits, seed selection and national treaties were included in the four extra runs. The subsequent AI workshop staffing fix was tested in campaigns, outside this frame matrix.

| Citizens | Speed requested | FPS | Frame P95 ms | Tick P95 ms | Peak sampled MB | Allocated MB |
| ---: | ---: | --- | --- | --- | --- | --- |
| 100 | 1× | 142.1 / 165.5 | 11.0 / 8.4 | 19.8 / 5.3 | 483 / 480 | 5.2 / 8.5 |
| 500 | 1× | 134.1 / 146.3 | 10.8 / 9.2 | 21.2 / 14.3 | 440 / 448 | 7.7 / 11.2 |
| 1,000 | 1× | 131.2 / 144.1 | 11.3 / 8.9 | 21.0 / 14.6 | 446 / 447 | 8.8 / 11.4 |
| 2,500 | 1× | 110.7 / 124.2 | 15.3 / 9.6 | 23.8 / 19.6 | 447 / 447 | 12.7 / 15.6 |
| 5,000 | 1× | 116.3 / 109.9 | 14.2 / 13.2 | 18.4 / 22.6 | 442 / 452 | 22.7 / 24.5 |
| 10,000 | 1× | 74.8 / 91.5 | 28.9 / 20.9 | 32.3 / 41.4 | 451 / 457 | 35.7 / 39.5 |
| 500 | 4× | 98.7 / 133.4 | 14.1 / 12.8 | 2.1 / 3.0 | 569 / 545 | 64.3 / 122.7 |
| 2,500 | 4× | 104.1 / 122.2 | 17.3 / 14.7 | 5.8 / 9.5 | 499 / 509 | 49.1 / 64.8 |
| 5,000 | 4× | 86.0 / 94.5 | 23.6 / 22.4 | 8.6 / 14.2 | 498 / 521 | 85.4 / 100.4 |

- Measured normal speed was about 1×. Both builds reached about 3.50–3.52× on the 4× path. The worst average FPS regression was 5.5% at 5,000 citizens. Frame rates vary between runs. The short measurements cannot prove a general speedup. Tick P95 and allocation increases exceeded 10% in several cases.
- Extra scenarios, 1,000 citizens at 1×. Wildlife off retained 170 plant groups at 144.9 FPS. Double density generated 1,407 groups at 137.0 FPS. Four companies recorded 165 strikes at 128.8 FPS and 0.975×. The open ledger paused simulation as expected at 187.7 FPS.
- [CSV](Docs/Untamed/benchmarks.csv) includes frame median, P95, P99 and maximum, tick times, working set, allocations, collection counts, route requests and simulation speed. Food and wildlife microseconds are cumulative profiled hook costs including warmup. Food includes wildlife. These counters exclude rendering and some shared worker and economy code. The existing harness does not measure GPU time separately.

## Reproducing the checks

Double-click **Play SOVEREIGN.cmd** or the **SOVEREIGN** shortcut. The verified package is in `.tools/untamed-0131`. The older `.tools/untamed-0130` and `.tools/ages-0123` installations are unchanged. New players should select Standard. Binaries, profiles, saves and benchmark working folders stay local.

Build `Tests/SimulationChecks.csproj` in Release. Use one argument set at a time.

| Area | Arguments |
| --- | --- |
| Commodities, stock, trade, rationing, warnings, policy switches | `--food` |
| Field supplies, hunting, animals, recipes and freight | `--food-field`, `--food-wild`, `--food-husbandry`, `--food-industry` |
| Founders, climate and growth | `--food-openings`, `--food-campaigns`, `--food --large`, `--food --regional`, `--food-districts` |
| Industrial AI, late war and recovery | `--food --frontier`, `--food --endgame`, `--food --power` |
| Catalogue and player progression | `--ages-catalog`, `--ages-food-research`, `--ages-food-story --seed 42`, `--ages-food-story --seed 43` |
| Isolated legacy fixtures | `--food --legacy .tools/food-legacy`, `--food --previous .tools/food-v26`, `--food --previous .tools/food-v27` |
| Installed data | `--ages-package .tools/untamed-0132/data_Sovereign_windows_x86_64/Sovereign.dll` |

To recreate the compatibility fixtures, use the commits above with all-computer seed 42, one run for each LocalStores and Ages pair. Name the v25 day-12 and day-14 files `old-{local}-{ages}.json` and `then-{local}-{ages}.json` with True/False spelling. For v26 and v27 set `Food=new FoodSettings()` and write the day-21 file under the same old-name convention in separate folders.

Use isolated profiles for game tests. Arguments after Godot's `--` include `--smoke`, `--housing-check`, `--render-check --designer --food-setup`, `--render-check --ages --untamed-check --untamed-controls --untamed-history --untamed-panel=Nutrition` and `--wild-audition --wild-audition-wav`. Add `--untamed-populated --untamed-controls` to a render check to exercise long names and the stocked inventory, or `--untamed-boat --era=16` to select a fisher at sea. For the frame tests use `--frame-benchmark --seconds=5 --citizens=1000 --speed=1 --benchmark-food` and a JSON output path via `--output=`. The 4× case adds `--benchmark-ages --benchmark-camera-path`.

### Scope and limitations

- No known release blocker remains in the tested paths. The prior open items, including local fabrication, sustained remote food service, comparative timings and populated screens, have dedicated checks above.
- Group-level wildlife, worker-operated fishing craft, land-based herd drives and upgrades attached to hosts are design choices. Related animals share some animation and generated sounds. The game does not model each fish separately.
- AI production choices depend on geography, trade, available operators and materials. It is possible to run out of food. One of four additional late starts did not complete the final recipe.
- The 785-person trial tested production over one in-game year. The 10,000-person workload measured performance. Long campaigns used automated orders and accelerated research. No full manual campaign, every possible policy combination or independent hardware lab was available.
