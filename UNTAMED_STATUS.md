# SOVEREIGN v0.13.1 · The Untamed World — Food & Survival

[Player guide and screenshots](Docs/Untamed/README.md) · [Catalogue of facilities, recipes and species](Docs/Untamed/Catalogue.md) · [Matched runs](Docs/Untamed/benchmarks-0.13.1.csv) · [Patch notes](CHANGELOG.md)

**Playable Windows build, approximately 97% of the brief.** The 18 phase estimates below have equal weight and average 96.5%. They represent a judgement of coverage. Tests use stated scenarios and cannot establish performance, balance or AI choices for every map. The original baseline is `85e78cd`. The last release is `fb6adde`. Both installations and personal campaigns were kept separate.

## Implementation checklist

| Phase | State | Estimate | Evidence and limits |
| --- | --- | ---: | --- |
| F0 | Verified | 100 | Source and Windows baselines isolated. Prior installations and personal saves preserved. |
| F1 | Implemented | 98 | 58 food commodities, 17 materials, one legacy provisions type. FEFO batches, pure quotes and queries, edible and bulk accounting, reservation and replay tests. |
| F2 | Implemented | 97 | 40 wildlife profiles and regional populations. Tested predator feeding, movement, recovery, extinction, recolonisation and persistent removal. |
| F3 | Partially verified | 96 | Tracking, joint hunts, actual attacks, carcass recovery, quotas, overlapping protected zones, byproducts, foraging and wild seeds. |
| F4 | Partially verified | 95 | Shore and boat catches, nets, offshore fishing, population recovery, fish and shellfish aquaculture in both economies. Craft remain worker-operated. |
| F5 | Implemented | 97 | 17 species, wild capture, taming, breeding, renewable production and labour. Four-season herd test, physical sales, returns, stranding and payment. Drives require land routes. |
| F6 | Implemented | 97 | 13 field crops, seed, irrigation, soil, rotation, seasons, machinery and fallow. Seasonal settlements up to 785 people. At peak production some fields await pickup. |
| F7 | Implemented | 99 | 29 paid additions plus community hearth. Tested every conversion, preservation, supply and grid failure. Additions share a host building. |
| F8 | Implemented | 97 | All six allocation settings, progressive hunger, relief, locked reserves, short meals by household and actual menu. Four diet groups measured nationally. |
| F9 | Implemented | 97 | Tested carried rations, new company reserves, convoy ambush, field orders and delivery. Independent soldiers use local supply. |
| F10 | Implemented | 99 | 281 technologies across 16 Ages funded and studied in both inventory modes. Verified every workshop gate. 32 existing technology IDs used in food progression. No additional research IDs. |
| F11 | Partially verified | 96 | 16 pages and 15 map layers. Rendered navigation, controls, boundaries and save purity verified at three resolutions. No complete manual playthrough. |
| F12 | Partially verified | 94 | Seasonal quotes and paid deliveries, gifts, treaties, affordable imports, vulnerable rations, crop and livestock forecasts, preventive spending, winter, infestation, famine and relief. |
| F13 | Implemented | 98 | Six AI nations reached Age 16 across two runs with war and food loss. Autonomous national production reached fabrication. Local industry installed powered additions. |
| F14 | Partially verified | 91 | Distinct animal forms, grazing, field colour, boat and hunter movement and workshop details. Played and reviewed 17 field cues. Related species still share motions and sounds. |
| F15 | Implemented | 99 | Six presets, custom controls, schema 27. Four v25 and four v26 generated test saves, two-day replay comparisons, previous campaign rules preserved. |
| F16 | Partially verified | 91 | Regional simulation, spatial indexing, bounded histories, long campaigns and repeated Windows measurements through 10,000 citizens. Mixed timing results. |
| F17 | Partially verified | 96 | Windows export, shortcut, input checks, release and campaign tests, guide and patch notes. Wider manual and large-scale testing remain. |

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
| 9 | Yes | The crop table drives plot and harvest state. The seasonal colony completed 66 and 61 harvests. |
| 10 | Yes | Planting and harvest windows, seasonal growth, water and grazing are used by production. Cold and dry winter tests passed. |
| 11 | Yes | Fish expired, compostable waste appeared and shipments aged. Five units lost in transit reconciled in the transport test. |
| 12 | Yes | Drying, smoking, bottling, salting, jars and storage alter product life or decay. |
| 13 | Yes | Active refrigeration needs grid power. Stored cold falls after power loss. A fuel and blackout test passed. |
| 14 | Yes | National or reachable local food supplies serve households at roll call. A locked emergency reserve can still cause hunger. |
| 15 | Yes in local inventory mode | Company resupply, mobile delivery, depot priority and actual carrier delivery have automated coverage. |
| 16 | Yes | The three levels of automation and individual switches support unattended work or direct orders. |
| 17 | Yes in the national economy, partially verified locally | An AI economy built the chain through nutrient fabrication using its own workers and resources. Separate local campaigns installed powered packing and culture tanks. |
| 18 | Yes for tested migrations | Old Timeless and Ages saves, pooled and local, matched the previous build after two further days. Four active v26 food campaigns also loaded with matching citizens, companies, lots, nations, sites and wildlife. Personal saves were not used. |
| 19 | Yes for tested starts and progression | 16 fixed starts, both storage modes and two complete player-command replays. |
| 20 | Yes up to 785 tested residents | 96 to 113, 384 to 401 and 768 to 785 with full meals in both inventory modes. The 10,000-person test measured frame and simulation performance only. |
| 21 | Yes under controlled conditions | Staffed automatic work orders and advanced powered recipes including hydroponics, cultures and fabrication ran. |
| 22 | Yes | Six presets, five complexity labels, density from zero to triple, predator settings, reproduction, migration, starters and food rules. |
| 23 | Yes | Playable export, visible herds, player input, jobs, economy, AI, diplomacy, campaign replay and save/load all exercise the new state. |
| 24 | Verified by system | 82 starting packages funded and credited all 281 projects in both stock modes. All 30 facilities unlocked, 29 additions were paid for and 58 recipes produced goods. Distribution, fishing, hunting and trade policies have direct checks. Interactions between every policy and government remain untested. |
| 25 | Yes, with regressions | See the frame, simulation, allocation and memory measurements below. |

## Verification record

### Gameplay campaigns

- **Scientific victory** used player orders, automatic study and advancement, and 0.25× research work. Seed 42 entered Age 16 on day 716 and won on day 809. Seed 43 won on day 654. Both ended with 38 residents and 170 discoveries. These are two paths through the full catalogue. Earlier tests caught a failed renovation and runaway feed production. Both were corrected.
- **AI openings** covered two 48-day Standard and eight 24-day variant campaigns. Seed 43 Standard ended at 26/26/26 residents nationally and 26/26/25 locally. All 10 runs ended with full meal coverage. Standard save replay also matched. Other checks exercised all 144 governments and 16 fixed-Age openings in each inventory mode, along with Classic and old rules.
- **Industrial starts** used three AI nations on seed 42, seasons, diplomacy and 0.25× research work for 144 days. National play reached Ages 12/13/12 with 88/98/94 people and 3,450 batches. Local play reached 11/10/11 with 97/25/89 people and 3,824 batches. Both stayed at or above 99% meal service for all 432 nation-days.
- **Late-game disruption** used 192 days, three AI nations starting in Age 14, seasons, starting animals, 0.25× research work and diplomacy. The test arranged a first paid contract, a local freight pact, depletion of one country's food on day 16 and war on day 96. Subsequent production and purchase decisions were autonomous.

| Observed result | National | Local |
| --- | ---: | ---: |
| Age 16 reached after days | 81 / 77 / 95 | 81 / 104 / 161 |
| Food removed at crisis | 177.8 | 143 |
| First day of restored service | 18 | 17 |
| Nation-days below 99% coverage | 2 / 576 | 3 / 576 |
| Paid shipments including initial order | 3 | 4 |
| Imported units | 236 | 123 |
| Peak herd | 20 | 22 |
| War days | 4 | 24 |
| Soldier-days with short meals | 0 / 7,462 | 2 / 7,255 |

The national campaign recorded automated hydroponics, algae, protein and fabricated meals. The local campaign produced fertiliser. Both used breeding, maintenance, emergency and sale goals and produced military rations. The AI fielded individual soldiers. Separate tests formed companies and exercised automatic supply, a convoy detour around an ambush, paid cargo, reload, arrival and all six allocation policies. A powered industry fixture provided technology, inputs and workers, advanced assigned construction and verified automatic selection and output through fabricated food.

### Industrial staffing and power

Four additional 120-day campaigns started three AI nations at Age 16, with seasons and diplomacy. These starts had no forced shortage, building placements or stock grants beyond the normal founding package. Initially all four ran without a power station. Completed foundries had no operators and in some cases the only operator could not leave a shift to collect inputs. Well-fed computer nations can now commission a missing shift and draw on surplus automatic workers for deliveries. The power planner also counts active food workshops as potential customers. The reruns measured the following totals across 360 nation-days per scenario.

| Seed | Storage | Days with a power station | Days with a kitchen in range of a station or substation | Days with an electric annex in range | Days below 99% meals |
| --- | --- | ---: | ---: | ---: | ---: |
| 43 | National | 40 | 0 | 0 | 0 |
| 43 | Local | 9 | 9 | 0 | 0 |
| 47 | National | 18 | 18 | 4 | 0 |
| 47 | Local | 11 | 11 | 7 | 0 |

Seed 47 installed a greenhouse and vertical farm nationally, and an automated packing line and culture tanks locally. An installation alone does not prove continuous powered production. The separate 192-day national campaign requires actual fabrication in the test.

### Controlled simulations and regression tests

- Two 20-day Primitive openings used five founders, local stores, 25.2 starting food, hunting gear and no seeds. Seed 43 delivered 130.92 wild goods from 40 kills. Seed 17 landed 118 fish from 25 catches. Both grew to ten with full meals. Predator feeding, disabled/local/permanent extinction, recolonisation, wild sheep capture and four aquaculture combinations passed.
- Three winter economies in arid and cold climates ended with full meals. Two deliberate winter reserve locks caused famine by day 21. Emergency rations and releasing reserves restored service by day 25. Separate tests verified a 2:1 ration split, capped intake, recovery, menu attribution, pure stock queries, crop losses, livestock disease, a single prevention charge and automatic intervention.
- **Age 16 colonies** used eight fields, 12 homes, six farmhouses and 32 directed workers per 96 initial residents. Each ran for 24 days. No final run had a day with less than 99% coverage. All produced more food than they ate.

| Residents | Starting food | Pooled harvests | Local harvests | Final pooled food | Final local food | Local waste |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 96 → 113 | 624 | 66 | 61 | 3,701.5 | 2,492.6 | 140.4 |
| 384 → 401 | 2,508 | 204 | 190 | 10,185.4 | 7,516.6 | 365.3 |
| 768 → 785 | 5,028 | 387 | 334 | 18,650.7 | 12,334.2 | 501.9 |

The small local case previously completed 38 harvests. A worker now checks raw and edible bulk before choosing a depot. In the large local case, 97.1% meal service on day 24 exposed competition for the last accessible food at peripheral stores. Automatic distribution now prefers fuller depots where possible. Full service returned. Collection still queues under heavy production, with 35 of 64 local fields awaiting pickup on the last day.

- **Research** used legal starts in each Age with 0.1× research work. Both inventories completed 281 projects with paid attendance, credited learners, dated entries and a reload in 82 test worlds. The embedded Windows data matched all 2,248 source values and 162,062 catalogue bytes. The food gates were checked before and after research. The controlled conversion test also verified fuel, refrigeration and loss of power.
- **Compatibility** used generated fixtures. The v25 source at `85e78cd` supplied four day-12 and day-14 pairs. The new build matched nations, citizens, buildings and companies at both checkpoints. The v26 source at `fb6adde` supplied day-21 Standard food saves with each LocalStores and Ages combination. Food state, buildings, citizens, companies and nations matched on load and after two more days against an independently reloaded copy. New saves use version 27 to protect warnings and active livestock drives from older clients.
- **Windows** ran isolated profiles. Checked the six designer presets, visible Apply, the Food tile, a hunting boundary, housing, interrupted road and wall drafts, borders, fog, speed controls, presets and campaign library. Clicked all 16 tabs, checked horizontal bounds for 93 controls, switched through 15 overlay layers, closed the panel and compared save state. Layout checks ran at 1024×768, 1280×720 and 1920×1080. Reviewed the game's own 17-cue sound mix and reduced harsh transients in harvesting, fishing and water effects. No full human campaign was played.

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

## Reproduction and continuation

Double-click **Play SOVEREIGN.cmd** or the **SOVEREIGN** shortcut. The verified package is in `.tools/untamed-0131`. The older `.tools/untamed-0130` and `.tools/ages-0123` installations are unchanged. New players should select Standard. Binaries, profiles, saves and benchmark working folders stay local.

Build `Tests/SimulationChecks.csproj` in Release. Use one argument set at a time.

| Area | Arguments |
| --- | --- |
| Commodities, stock, trade, rationing, warnings, policy switches | `--food` |
| Field supplies, hunting, animals, recipes and freight | `--food-field`, `--food-wild`, `--food-husbandry`, `--food-industry` |
| Founders, climate and growth | `--food-openings`, `--food-campaigns`, `--food --large`, `--food --regional` |
| Industrial AI, late war and recovery | `--food --frontier`, `--food --endgame`, `--food --power` |
| Catalogue and player progression | `--ages-catalog`, `--ages-food-research`, `--ages-food-story --seed 42`, `--ages-food-story --seed 43` |
| Isolated legacy fixtures | `--food --legacy .tools/food-legacy`, `--food --previous .tools/food-v26` |
| Installed data | `--ages-package .tools/untamed-0131/data_Sovereign_windows_x86_64/Sovereign.dll` |

To recreate the compatibility fixtures, use the commits above with all-computer seed 42, one run for each LocalStores and Ages pair. Name the v25 day-12 and day-14 files `old-{local}-{ages}.json` and `then-{local}-{ages}.json` with True/False spelling. For v26 set `Food=new FoodSettings()` and write the day-21 file under the same old-name convention in the second folder.

Use isolated profiles for game tests. Arguments after Godot's `--` include `--smoke`, `--housing-check`, `--render-check --designer --food-setup`, `--render-check --ages --untamed-check --untamed-controls --untamed-history --untamed-panel=Nutrition` and `--wild-audition`. For the frame tests use `--frame-benchmark --seconds=5 --citizens=1000 --speed=1 --benchmark-food` and a JSON output path via `--output=`. The 4× case adds `--benchmark-ages --benchmark-camera-path`.

### Remaining work

1. Check local power, inputs and transport in the `--food --power` fixture. Trace delivery and demand beyond installation through finished food in local mode. Use `--food --endgame` as the national reference. The two additional seeds demonstrate why the power grid and the workshop must be tested together.
2. Test larger, geographically separated agricultural settlements for several years, including convoy disruption, scarce labour and competition for peripheral food stocks. The largest sustainable production evidence here is 24 days. Investigate frame and simulation variation on a dedicated test machine.
3. Review the longer player experience across map types. Check policy combinations and long names on populated pages. Wildlife remains group-based, fishing boats are worker-operated, livestock drives are over land, and some related species share animation or sound. Additional species-specific motion and longer listening tests would improve presentation.
