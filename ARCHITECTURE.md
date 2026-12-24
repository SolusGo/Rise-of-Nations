# Architecture

## Simulation

The Godot-independent **Core/** sources own campaign state and rules. Each call to **Simulation.Advance()** advances one fixed tick. The Godot controller accumulates elapsed time and submits ticks at the selected speed. Rendering, menus, and input live outside the simulation.

| Module | Responsibility |
| --- | --- |
| Terrain and Navigation | Seeded island, falloff, lakes, fertility, resource deposits, line-of-travel tests, and A* routes for blocked paths |
| Construction | Footprints, site costs, priorities, cancellation, crew capacity and opt-in autonomous housing |
| Roads | Connected paving routes, entrance snaps and links, and automatic continuation by manually assigned crews |
| RoadNavigation | A travel-time search combining walkable terrain samples with completed road and entrance edges |
| Housing | Designated housing zones, food-supported births, crowding, maturity and resident departures |
| Fortifications | Adjacent wall and tower links, a spatial barrier index and friendly gate access |
| Economy | Per-citizen schedules, cargo delivery, storage, meals, daily accounts, wages, taxation, retirement, births, and health |
| WorkerOrders | Persistent gather and construction orders, manual movement and crew release, harvest timing, and resource-specific drop-offs |
| Leadership | Citizen candidates, named offices, hereditary ties, voting, rotation, appointments and term changes |
| Territory | Influence from completed sites, housed population, and soldiers. Bilinear ownership queries over a sampled field |
| Military | Recruiting existing citizens, training, formations, positional orders, target acquisition, damage, and losses |
| Nations | Autonomous housing and rival planning through the same placement, recruitment, and command rules |
| NationProfile | Nation identity, flag metadata and bytes, government and trait rules, and policy modifier resolution |

**Data/balance.json** defines the simulation frequency, starting inventory, building roles and costs, construction requirements, yields, and military stats. Continuous positions are stored in world units. Navigation samples the terrain internally and first tests direct routes. Buildings and citizens use spatial buckets for local queries. Citizen movement advances each tick. Work decisions use staggered batches, combat runs twice per simulation second at the default configuration, labor assignment runs once per second, and plans and influence refresh every four seconds.

**Data/nations.json** defines the default three profiles and the government and trait catalog. The simulation resolves a policy per nation at campaign creation or load. Percentage adjustments are additive and go through the same core rate calculations for the player and rivals. The nation designer and campaign overview read those resolved effects for their displays.

The map uses one stockpile per nation. Non-gold materials share a per-resource capacity supplied by completed halls and warehouses. Citizens deliver cargo to a physical storage site before it enters that account. Gold enters the treasury through merchant work and wage taxes. Cancelled construction returns the unspent share of its initial materials, subject to available storage. The HUD displays completed-day ledger totals.

## Presentation

**View/Game.cs** mounts campaigns, maps controls to simulation commands, and manages menus and persistence. **Landscape** creates terrain facets, water, foliage, deposits, and the meshes for clipped influence contours. **RoadView** rebuilds planned and paved meshes when road segments are added, removed or finished. **UnitView** uses batched procedural equipment and pose geometry. Gait phase follows distance travelled, feet sample terrain height, and strikes drive aiming, weapon motion and hit reactions. **Hud** and **Minimap** read the campaign state. The minimap draws settlements, military units, territory, and the camera footprint.

**GameAudio** plays selection and distinct worker and soldier order calls locally. Work, delivery, construction and combat events use a spatial emitter pool near the camera's terrain focus. **GameMusic** plays the looping campaign score across screens, with its own mute control. **ClothFlags** draws a subdivided, wind-animated banner mesh from each nation's selected texture.

## Persistence and tests

Versioned JSON stores the seed, clock, nation profiles and accounts, offices, ordered entity IDs, construction and training progress, and citizen paths and orders. Version 5 persists road revisions so active trips can be re-evaluated after pavement changes. Version 4 introduced recorded automation settings and manual crews. Older player campaigns reopen with unfinished sites waiting for orders. Version 1 saves acquire neutral governments, version 2 saves keep their chosen rules, and both acquire current leaders. The preset library combines immutable built-in profiles with editable custom profiles. Both save writers complete a temporary file before replacing their destination. Imported images are decoded and resized through Godot, then persisted as PNG bytes.

The standalone .NET test runner links the core sources and runs without Godot. The project also has a Godot headless smoke entry point for checking the application layer and a graphical render check for inspecting the actual 3D frame.

Navigation accounts for terrain and completed fortifications. Units can overlap one another, and ordinary building footprints are used for site placement. The test runner verifies the opening scale of three nations with five workers each as well as a 150-citizen established-settlement fixture. CPU and GPU profiling at thousands of citizens remains future work.
