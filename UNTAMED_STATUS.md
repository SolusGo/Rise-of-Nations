# SOVEREIGN v0.13.0 · The Untamed World — Food & Survival

[Player guide and screenshots](Docs/Untamed/README.md) · [Catalogue of facilities, recipes and species](Docs/Untamed/Catalogue.md) · [Benchmarks](Docs/Untamed/benchmarks.csv) · [Patch notes](CHANGELOG.md)

**Playable Windows build, approximately 85% of the brief.** This is a judgement of working coverage, rounded from the equal-weight average of the 18 estimates below. It is not a test pass rate. Several systems have a working core with narrower options or less extensive evidence than the full brief asks for. The original installation and saves were kept separate. Baseline commit `85e78cd32ad2048fa18443694a78cb357ddefedd`. No subsequent expansion work.

## Implementation checklist

| Phase | State | Estimate | Evidence and limits |
| --- | --- | ---: | --- |
| F0 | Verified | 100 | Inspected the game, established a source and Windows baseline and isolated test profiles. |
| F1 | Partially verified | 94 | 58 food commodities, 17 materials including seeds and fertiliser, one legacy provisions type. Count edible stock once. Batch freshness, origin, local reservations, migration, debits and reload checks passed. |
| F2 | Partially verified | 86 | 40 wildlife profiles including aquatic groups and tamable forms. Regional populations, reproduction, food pressure, movement, predation and migration. No individual animal genealogy. |
| F3 | Partially verified | 90 | Visible tracking, directed orders, physical attacks, kill locations, recovery, byproducts, wild plants and seed recovery. Tested overlapping quotas, protected zones and a two-person hunt. |
| F4 | Partially verified | 81 | Shore catches, boat launch, feeding, return, fish recovery, aquaculture and fishing equipment. Fishing craft operate as worker tasks. |
| F5 | Partially verified | 84 | 17 livestock profiles, wild capture, acclimation, breeding, pasture rotation, meat, dairy, eggs, fibre, grazing, feed and water. Livestock sales check routes and settle at once. |
| F6 | Partially verified | 94 | 13 field crops, preparation to harvest and fallow, seed, irrigation, soil recovery, rotation, machinery, seasons and five land uses. Controlled late colony in both storage modes. |
| F7 | Partially verified | 94 | 29 installable depot additions plus a hearth. Tested 58 recipes and a powered cold chain. These share existing sites instead of adding 29 construction footprints. |
| F8 | Partially verified | 76 | Meal coverage, diversity, happiness, hunger, emergency portions, locked reserves, households and relief. Nutrition is measured nationally with four dietary groups. |
| F9 | Partially verified | 90 | Local convoys, stored provisions, pack targets, conservation, foraging, safe hunting and resupply returns. Independent soldiers retain the existing local supply system. |
| F10 | Partially verified | 85 | 16 Ages and 281 technologies retained. 32 existing technology IDs used for facilities and practices. No new research IDs. Two scientific victories and fixed-Age opening tests. |
| F11 | Partially verified | 86 | 16 ledger pages, 15 map layers, history graphs, map orders, advice, manual, assisted and fully automatic policies. Checked the food tile and drawn hunting grounds in the viewport. |
| F12 | Partially verified | 65 | Food aid, commodity contracts, treaty shipments, protected stocks, emergency imports, famine, infestations, winter warnings and recovery. Event range, pricing and population priority options are incomplete. |
| F13 | Partially verified | 82 | AI crews use local resources, adapt farms and pastures, select workshops, distribute supplies and request imports. Two 144-day multi-nation checks exercised processing beyond the hearth. Autonomous progression through every advanced chain remains unproven. |
| F14 | Partially verified | 67 | Batched animal bodies, motion, grazing herds, weapon poses, fields, boats and annex details. Bird, wolf and splash synthesis, bow and hoof cues. Shared animation and sound sets leave some species and jobs visually similar. |
| F15 | Partially verified | 91 | Six presets, custom controls, schema 26, detached snapshots and four genuine v25 test saves. No automatic conversion of old campaigns to survival rules. |
| F16 | Partially verified | 81 | Matched Windows frame tests, spatial index, culling, staggered simulation and bounded histories. Some high-population tick times and allocations increased. |
| F17 | Partially verified | 85 | Separate export, launch shortcut, documentation, automated and rendered checks. Additional production-scale scenarios and manual playtesting remain. |

## Acceptance questions

| # | Result | Evidence |
| ---: | --- | --- |
| 1 | Yes, with starting provisions | Seed 43 hunter founders grew from 5 to 10 in 20 days on a fixed Primitive map. Separate orders verified plant collection. |
| 2 | Yes | Seed 17 island founders grew from 5 to 10 with 25 landings and no hunting or gathering. |
| 3 | Yes | The viewport test clicks Food, chooses Hunting and Mark Hunt, drags a rectangle and checks that a hunting ground exists without a housing district. |
| 4 | Yes, by group | Habitat checks, moving herds, predator kills and fish recovery. Species regeneration varies with settings and season. |
| 5 | Yes | A kill yields no stock before pickup. A worker can reach remains after the herd moves and return meat and other products. |
| 6 | Yes | Directed capture and acclimation of wild sheep passed with both inventory systems. |
| 7 | Yes, selected species tested | Herd growth, housing cap and milk production passed. An exhaustive run for every breed and herd goal remains. |
| 8 | Yes | Pasture controls, drawn grazing reserves and relocation use real site and herd state. |
| 9 | Yes | The crop table drives plot and harvest state. The seasonal colony completed 66 and 38 harvests. |
| 10 | Yes | Planting and harvest windows, seasonal growth, water and grazing are used by production. Cold and dry winter tests passed. |
| 11 | Yes | Fish expired, compostable waste appeared and shipments aged. Five units lost in transit reconciled in the transport test. |
| 12 | Yes | Drying, smoking, bottling, salting, jars and storage alter product life or decay. |
| 13 | Yes | Active refrigeration needs grid power. Stored cold falls after power loss. A fuel and blackout test passed. |
| 14 | Yes | National or reachable local food supplies serve households at roll call. A locked emergency reserve can still cause hunger. |
| 15 | Yes in local inventory mode | Company resupply, mobile delivery, depot priority and actual carrier delivery have automated coverage. |
| 16 | Yes | The three levels of automation and individual switches support unattended work or direct orders. |
| 17 | Partial | All-AI openings and seasonal economies ran. No proof that autonomous nations use every endgame facility or specialise optimally. |
| 18 | Yes for tested migrations | Old Timeless and Ages saves, pooled and local, matched the previous build after two further days. Personal saves were not used. |
| 19 | Yes for tested starts and progression | 16 fixed starts, both storage modes and two complete player-command replays. |
| 20 | Partial | 96 to 113 and 384 to 401 residents without a missed day in controlled colonies. A 10,000-person rendering test does not establish sustainable production at that scale. |
| 21 | Yes under controlled conditions | Staffed automatic work orders and advanced powered recipes including hydroponics, cultures and fabrication ran. |
| 22 | Yes | Six presets, five complexity labels, density from zero to triple, predator settings, reproduction, migration, starters and food rules. |
| 23 | Yes | Playable export, visible herds, player input, jobs, economy, AI, diplomacy, campaign replay and save/load all exercise the new state. |
| 24 | Partial | All 58 recipes were exercised with controlled inputs. Independent player acquisition and all policy combinations across all Ages have not been verified. |
| 25 | Yes, with regressions | See the frame, simulation, allocation and memory measurements below. |

## Verification record

### Gameplay campaigns

- **Full progression** ran with the normal order APIs of a single human-controlled nation, scientific victory, automatic study and advancement, and 0.25× research work. After final balancing, seed 42 entered Age 16 on day 717 with 50.1 food days and won on day **810**. Seed 43 won on day **662**. Both ended with 38 residents and 170 discoveries. These are two winning paths through the catalogue. A separate branch on 42 funded a renovation and increased capacity from 36 to 48. The Classic comparison won on day 258.
- **Failures and fixes** included a snapshot error for immutable traits, invisible dialog buttons, housing plots on hunting previews, a depleted reserve during renovation, a failed two-market town and unbounded demand for fodder. One failed campaign lost its population by day 517. One inventory had 1,444 feed because milling hid the feed supply from planting decisions. Automatic farms now count both feed forms, limit secondary stockpiles and recruit eligible farm help during shortages. The renovation branch uses taxation, staffing, emergency distribution and builder orders. No free funding or altered victory gate was added.
- **AI campaigns** covered two 48-day Standard runs and eight 24-day runs across the four remaining survival presets. Both inventory modes, three or eight nations, continents and archipelagos. Seed 43 Standard ended at 26/26/23 residents nationally and 25/26/25 locally, with full final meals and 10 fields in each economy. All 10 runs ended at full meal coverage. The Standard save replay also matched one day later.
- **Industrial AI** used three nations on seed 42, seasons, diplomacy, 0.25× study work and automatic decisions for 144 days. Initially all workers were busy and no annexes were built. Allowing AI to borrow one non-essential worker led to 14 distinct upgrades and 20 observed recipes with national storage, 11 upgrades and 12 recipes locally. National towns reached Ages 12/13/12 with 98/74/78 people and 3,361 recorded batches. Local towns reached 10/11/10 with 95/87/37 people and 2,616 batches. Neither run fell below 99% coverage in 432 nation-days. Neither deployed companies. A separate company test used real food batches and verified an automatic convoy detour around an ambush, preserved paid cargo, reload and final delivery.
- **Government and Age openings** used 48 batches of three governments, 16 fixed-Age worlds, Classic and an old-rules control per inventory mode. The 132 four-day runs covered 144 governments in each economy. The lowest reported reserve was 72.70. Classic and legacy nation, citizen and building records agreed.

### Controlled simulations and regression tests

- The two 20-day Primitive tests used local stores, 30% starting provisions (25.2), hunting equipment, no starting seeds and a fixed Age I. Seed 43 delivered 130.92 wild goods from 40 kills, ending with 34.78 edible food. Seed 17 landed 118 units of fish and ended with 35.95 edible food. Both had full final meals.
- An Industrial livestock setup with 2× seasonal effects ran through day 26. The arid capital on seed 42 had 21 people, 3 animals and a minimum winter stock of 104.8. On seed 43 the two cold capitals had 18 and 21 residents and minimum winter stocks of 25.2 and 100.1. One of them had no animals at the end. All three served full final meals.
- Two deliberately locked winter reserves caused famine by day 21. Releasing the reserves and using emergency rations restored full meal coverage by day 25. Stock fell from 73.8 to 53.5 in both economies.
- The controlled Age 16 settlement used 96 residents, 12 homes, 8 fields, 6 farmhouses, 32 directed workers, automated staffing and 624 starting food. Over 24 days pooled and local stocks ended at 3,701.5 and 1,460. Both consumed 1,617.2 and grew to 113. Local stores recorded 98.2 waste and 73.3 crops awaiting collection at five fields despite spare storage.
- A second controlled settlement scaled to 384 residents, 48 houses, 32 fields, 24 farmhouses and 2,508 food. An initial order could not reach a field with its preselected workers. The larger fixture now sends the nearest reachable crew. After 24 days, 401 residents were fed in both modes with zero short days and 6,110 food consumed. National stores ended at 10,185.4 after 204 harvests. Local stores ended at 5,985.6 after 160 harvests, with 303.8 waste and 12 fields awaiting pickup.
- Release checks covered batch accounting, spoilage, migration, snapshots, paid carrier sales, gifts, revoked passage, treaty restrictions, boats, field orders, all recipes, grid loss and commodity preservation in carts, ships and trains. The existing default, government, administration, company route, freight, rail/weather, Ages economy, catalogue, story and Windows package suites passed. All 2,248 source values and 162,062 embedded catalogue bytes matched the earlier Ages specification.
- For old saves, the original Core sources from commit `85e78cd` produced four day-12 and day-14 fixture pairs. The new build loaded day 12 and replayed to day 14. Compared nations, citizens, buildings and companies at both checkpoints. The campaign library and personal slots were untouched.
- **Rendered tests** used isolated Windows profiles with dummy audio. Checked all ledger pages for save mutation, six designer presets and visible Apply, Food tile input, hunting boundaries, housing, road and wall drafts, camera, borders and observer changes. Reviewed actual screenshots. Sound playback quality and a full human playthrough remain unverified.

### Windows measurements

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

Double-click **Play SOVEREIGN.cmd** or the local **SOVEREIGN** shortcut. The new package is in `.tools/untamed-0130`. Use a fresh Standard campaign to see the expansion. The existing `.tools/ages-0123` installation is untouched.

Build `Tests/SimulationChecks.csproj` in Release and run its executable once per flag. The food suites use `--food`, `--food --frontier`, `--food --large`, `--food-wild`, `--food-campaigns`, `--food-field`, `--food-industry`, `--food-husbandry`, `--food-openings` and `--ages-food-story --seed 42` or `43`. The optional `--food --legacy .tools/food-legacy` uses local v25 fixtures generated from the baseline. For a fresh checkout, produce day-12 and day-14 all-computer, seed-42 Standard worlds with each LocalStores and Ages boolean pair using the v25 source. Save the JSON as `old-{local}-{ages}.json` and `then-{local}-{ages}.json` with True/False spelling. Use separate profiles for game tests. Windows arguments after Godot's `--` include `--smoke`, `--housing-check`, `--render-check --designer --food-setup` and `--render-check --ages --untamed-check --untamed-history --untamed-panel=Overview`. The frame harness accepts `--frame-benchmark --seconds=5 --citizens=1000 --speed=1 --benchmark-food --wild-percent=100` and a JSON output path via `--output=`.

**Next work, in order**

1. Extend AI and economy evidence. Extend the recipe tracking in `Tests/FoodFrontier.cs` to ration deliveries, herd goals and imports. Run a multi-nation industrial-to-final-Age campaign with severe shortages and combat. Resolve bottlenecks in local field pickup. Stress sustained production beyond the 401-person test and dense herds through a seasonal transition.
2. Extend the shorter event and policy lists. Add more regional prevention and warning choices, a vulnerable-household allocation mode, seasonal contract pricing and physical delivery for livestock sales. Expand tests for extinction, recolonisation, every husbandry specialisation, aquaculture and long-distance spoilage.
3. Review late-game automatic staffing, household nutrition and reachable technology outcomes across more seeds. Validate all panel controls and map layers in live play, including occlusion and narrow screens. Add distinct movements and sound cues for more species and jobs. Listen to the mix with normal sound enabled.
4. Profile the food-specific work behind accelerated tick and allocation increases under dense agricultural loads. Repeat the matched matrix with multiple samples. Keep simulation independent of camera state. Rebuild and rerun the save compatibility and campaign gates after changes.
