# SOVEREIGN implementation status

Baseline at `c635200faf81a813a58a83815e30e0d39bbafe4a`. Standalone integration checks passed across 53 terrain seeds. The Godot 4.4.1 .NET build completed with zero warnings and errors. Headless smoke passed and Godot captured the staged settlement in `.tools/master-00-baseline.png`. Baseline campaigns use schema 6 and fixed days of 14 simulation seconds with eight authoritative ticks per second. Results below distinguish implemented slices from milestone acceptance.

The 0.8.0 checkpoint uses schema 9. The foundation fixtures pass at seed 42 for solid footprints, all 30 workers unloading at a shared depot, opposing gate traffic, a route change during delivery, legacy saves and interrupted-write recovery. They exercise 1, 2, 3, 8, 12 and 20 nations and verify a remote hamlet founded by five workers reassigned by their commute. The graphical Godot smoke passes on Windows with an AMD Radeon RX 5700 XT, including the audio mixer, control groups, recall focus, and speed keys.

The first profiling runs used an Intel Core i7-12700KF. These measurements predate the settlement system and sampled every fourth tick. The runner now samples every fifth tick to include all fixed-step phases.

| Run | Observed evidence |
| --- | --- |
| Standard, seed 2412, 3 AI nations, 100 days | 11,200 ticks in 18.64 s. 15 to 47 residents. One AI staffed a barracks and fielded 11 units. Five raids were recorded. Sampled median 0.473 ms, p95 14.600 ms. Checkpoints in `.tools/m1-standard-checkpoints`. |
| Huge, seed 2412, 20 AI nations, 15 days | 1,680 ticks in 11.91 s. 100 to 218 residents. Daily save/reload comparison matched. Sampled median 2.921 ms, p95 12.680 ms. Checkpoint in `.tools/m1-huge-checkpoints`. |
| Huge with schema 9 settlements, seed 2412, 20 AI nations, 15 days | 1,680 ticks in 13.47 s. 100 to 218 residents. All daily reload comparisons matched. Median 2.506 ms, p95 9.581 ms across 336 samples. |
| Standard with settlements, seeds 2412 and 58, 100 days each | 11,200 ticks per run. Final populations 52 and 62. Eight and twelve enlistments, five and three raids. Sampled p95 15.556 ms and 12.445 ms. |
| Synthetic Huge, seed 2412, 20 AI nations starting at 5,000 residents, 2 days | 224 ticks in 13.31 s. Median 48.139 ms, p95 137.196 ms across 44 samples. The simulation exceeds the 4× tick budget at this scale. |

The 0.8.1 checkpoint uses schema 10. Standalone checks passed for upgrading an occupied hall across a reload, paid repairs, legacy paving, pasture deliveries and interrupted ruin restoration. Godot graphical smoke passed with the audio mixer and a custom architecture preset. The staged seven-style and night renders were inspected at 1440×900.

| Item | Dependencies | State and evidence | Next concrete change |
| --- | --- | --- | --- |
| M1.1 Navigation | Existing road and gate systems | Partial. Completed footprints, service slots and bounded stale-route replans work. Crowded depot, opposing gate and gate-lock delivery fixtures pass. | Add explicit formation compression and reforming, occupied work-slot and army-under-fire fixtures, and audit permanent path failures. |
| M1.2 Controls | M1.1 | Playable. Saved groups, recall focus, idle cycling, remappable speed keys, building ghosts, and release-to-commit route drafts. Godot smoke checks shortcuts and road orders. | Capture placement previews at all required resolutions and test an interrupted drag when stock runs short. |
| M1.3 Campaign saves | Schema 6 | Playable. Atomic named saves, recovery, rotation, metadata, UI, quicksave and legacy access. Standalone rotation, corruption and load tests pass. | Exercise the complete graphical library workflow and verify thumbnails against active captures. |
| M1.4 World sizing | M1.1, M1.3 | Playable. Four map sizes and 1–20 supported slots. Tested 1, 2, 3, 8, 12 and 20 and legacy geometry. Searchable directory. | Capture Huge setup and map views at the required resolutions and profile their rendering. |
| M1.5 Runner | M1.4 | Playable headless tool. One 100-day standard run and one 15-day Huge run with daily reload comparison measured. | Run the remaining long seeds, complete scale fixtures and record refreshed metrics after the settlement slice. |
| M2.1 Settlements | M1 | Partial. Persistent capitals, commute-driven hamlets, catchments, renaming, promotion and abandonment. Seed 42 mine fixture passes. | Implement merging, splitting, town-tier service development and route-aware natural districts. |
| M2.2 Local government | M2.1 | Partial. Governors, specialisation, local priority trade-offs, Meeting House and Civic Office, loyalty breakdown and directory. Builds and smoke pass. | Exercise governor replacement and specialisation shifts in fixtures. Local market activity and occupation factors depend on M4 and M5. |
| M2.3 Upgrades | M2.1 | Partial. Five grades for housing, roads and civic buildings, paid upgrades and repairs, visible stages, and rebuildable ruins. Tests cover occupation during an upgrade, reload, repair and preserved paving. | Connect later levels to M7/M8, verify all grade renders, and expose salvage. |
| M2.4 Architecture | M2.3 | Playable. Seven persisted styles and rotating designer previews. Generated factions carry styles and buildings retain their recorded architecture. | Strengthen recognisable silhouettes at wide camera zoom and extend styles to ports and industry once available. |
| M2.5 Working landscape | M2.3, M4.1 | Partial. Simulation-driven day/night, occupied windows, accessibility options, moving livestock and staffed mills. | Add chimney effects, commercial traffic, service animations and recovering battlefield effects. |
| M3.1 Visibility | M1.4, M2.1 | World and rival positions are currently visible. | Persist explored ground, compute line of sight and filter all information surfaces. |
| M3.2 Companies | M1.1, M3.1 | Four military units and basic formations and orders. | Add companies, service, officers, explicit orders and siege outcomes. |
| M3.3 Military AI | M3.1, M3.2 | Fixed force cap and periodic raids. | Use observed threats, viable budgets and doctrine-driven campaigns. |
| M4.1 Local stock | M1.1, M2.1 | Workers deliver physically into national stock. | Migrate stock into local stores and add reserved shipments. |
| M4.2 Markets | M4.1 | Wages, treasury and basic food consumption exist. | Add household accounts, real market demand and bounded prices. |
| M4.3 Migration | M2.1, M4.2 | Severe crowding can remove a resident. | Preserve people and cargo on trips to reachable destinations. |
| M4.4 Supply | M3.2, M4.1 | Units use treasury upkeep without field logistics. | Add carried reserves, convoys and shortage effects. |
| M5.1 Relations | M3.1, M4 | Separate nations are treated as hostile. | Introduce contact, relations and shared access and targeting checks. |
| M5.2 Treaties | M5.1 | No agreement workflow. | Add persistent proposals, bilateral permissions, obligations and expiry. |
| M5.3 Wars and peace | M4.4, M5.2 | Combat and destruction exist without treaties or occupation. | Add war goals, occupation, negotiations and territorial transfer. |
| M6.1 Constituencies | M2.2, M5 | Twelve government profiles and succession rules exist. | Track households, eligibility, political interests and leadership records. |
| M6.2 Decisions and unrest | M6.1, M5.3 | Tax and government modifiers exist. | Add shared campaign proposals, real labour action and negotiated or contested splits. |
| M6.3 Biography | M2.1, M4.3, M6.1 | Citizens have stable IDs, parents and names. | Archive life events and connect searchable family, military and office records. |
| M6.4 Chronicle | M3 through M6.3 | Transient notifications and a current political map. | Persist structured events, engagements and seekable territorial snapshots. |
| M7.1 Research | M4.2, M5.2 | No technology tree. | Implement validated prerequisites, staffed research and real unlocks. |
| M7.2 Overseas | M1.4, M4.1, M5, M7.1 | Land travel only. | Add coasts, water routes, real crew, cargo and overseas settlement. |
| M8.1 Industry | M4.1, M7.1 | Early extraction and crop plots. | Implement fuel discovery, input recipes, labour and local consequences. |
| M8.2 Rail | M1.1, M4.1, M8.1 | Roads are the only ground network. | Implement track, signals, rolling stock, cargo handover and repairs. |
| M9.1 Victory | M2–M8 | No formal victory state. | Add configurable conditions, persistent results and sandbox continuation. |
| M9.2 Spectator and replay | M1.4, M1.5, M6.4, M9.1 | Fixed local viewer and live game only. | Separate observation, implement historical seeking, and export historical metrics. |
| M9.3 Endurance and export | M1.5, M9.2 | Launcher works with Godot .NET. | Measure resumable endurance runs and verify Windows export. |

## Resume

Read the master specification and this file. Review `git status --short` and `git diff`, then continue at the earliest unresolved item. Use `dotnet run --project Tests/SimulationChecks.csproj` and `dotnet build Sovereign.csproj`. Use the Godot .NET executable from `.tools` with `--headless --path . -- --smoke` and a unique output path for each graphical capture.

Use `dotnet run --project Tests/SimulationChecks.csproj -- --foundations` to reproduce the focused navigation, migration, scale-setup and remote settlement cases. For the earlier Huge run, resume with `dotnet run --project Tests/SimulationChecks.csproj -- --campaign --resume .tools/m1-huge-checkpoints/day-000011.json --days 15 --compare`. Checkpoints are machine-local verification files. On another checkout, regenerate with `--seed 2412 --size Huge --nations 20 --days 15 --all-ai --checkpoint .tools/m1-huge-checkpoints --compare`.
