# Architecture

## Administration and command

Navigation caches at most 512 directed corridors of up to 128 anchor points each, separated by nation. It bypasses ramparts and dynamic obstacles, reapplies smoothing and compares road travel for each person. A changed footprint clears shared corridors and invalidates adjacent directed edges. The test runner's --route-study includes sector and flow comparisons. Use --no-corridors for a reference campaign. TransferRegionalAssets resolves companies before checking depot, workplace, freight and relocation ownership.

The movement pass populates a bounded cell array with sparse overflow, records the current civilian slice and grants up to twelve eligible stale replans. RouteDeferredAt is an optional simulation tick, with zero for legacy data and fresh paths. Entries rank by waiting time with a one-second advantage for manual commands and cargo, then traffic wait and ID. Movement still uses its original collision order. Reservations and settlement totals are rebuilt from live citizens. The transparent minimap layer rebuilds on observer, sight, size, site count and tick changes.

WorldView batches healthy, completed dwellings and fields with separate zoom thresholds for entering and leaving the distant view. Strategic strength uses visible living members ashore. CampaignSaves preserves the format-1 envelope and SHA-256 integrity check. Replacement verifies the on-disk primary against the previous write or runs the full reader. PumpAutosaves drains a bounded queue per rotation before world switches, library access and shutdown.

Workers tracks production staff or construction workers on an unfinished site. Builders reads a separate improvement count for completed sites. Both counts rebuild from live citizens on load and at workforce refresh. The staffing screen checks up to three reachable sources per missing material on request.

The housing preview checks at most 81 candidates and probes access to one. Mergers retarget pending barracks orders and marching recruits. The optional GuardDestination field tracks automatic garrison trips. AdvanceTraveler revalidates the post before moving.

Independent barracks requests and company replacements share the normal queue and payment path. The barracks cap limits automatic admissions. Only a successful request reduces the number outstanding. ReviewDefence rotates order priority while assigning a fixed slot per roster index. A garrison controls travel to the perimeter and a defensive hold on arrival. A manually directed soldier stays under player control. Loss of the post cancels garrison orders. Player-only harvest counters record the quantity actually removed from crop stock. Missed pay records retain the occupation at the time of settlement and expire on the next daily review.

RtsControls keeps physical key defaults and user overrides. The editor rejects duplicate keys across camera, combat, panels, railways and speed controls before writing preferences. HUD hints read the same assignments. Escape and group numbers remain reserved. The key file sits outside campaign and nation data.

Movement uses a directed grid-edge cache for static footprints, invalidated when the road revision changes. Ramparts and active flood regions bypass this cache. Road segments are indexed over their full padded bounds and tested for exact distance at the query point. Only immutable geometry and deposit locations are cached for housing and gathering. Ownership, access, stock, crews and funding remain live.

Schema 24 migrates the former rectangle into a numbered district without changing the nation's automation preference. Housing.cs keeps the compatibility bounds and stores each district's search cursor. Automatic planning checks town demand, access, spare beds and available workers. Construction.cs handles separate permissions for citizen projects and player sites. Administration.cs applies workforce policy to the human nation. Company IDs, target counts, assignments and carrier preferences live in campaign state. Reinforcements.cs counts training reservations and people en route before requesting replacements through Military.Recruit. CompanySupply.cs uses physical depot inventory, including reservations, and the existing freight release path.

The main thread owns the simulation and scene. CampaignSnapshot builds typed copy operations at startup for the acyclic save model. Entities link by ID. The copy owns its mutable collections, arrays and nested records. A completed tick and main-thread thumbnail go into a per-slot queue. One writer encodes the detached state, envelope and integrity data and installs the file through CampaignSaves. Switching worlds, listing slots and exiting drain pending writes. Manual and quick saves remain synchronous. When adding a save model, keep mutable properties writable and extend the copier and continuation tests for new collection types.

Movement uses descending wait buckets with ascending citizen IDs. The per-pass worker and building groups are rebuilt from authoritative collections. Rendering filters citizens by visibility and camera before generating poses. Zoom affects presentation only. The fixed-step clock slows under overload and retains already scheduled ticks. Read [the benchmark notes](PERFORMANCE.md) for workloads, measurement boundaries and remaining work.

BuildingParts merges opaque fixed geometry into shared vertex-coloured meshes scoped to one world and keyed by building type, level, national colour, architectural theme and crop layer. Cloth, movable parts and construction stages retain independent transforms. Territory.SignedMargins keeps the highest and second-highest influence values per sample to match the individual Signed queries in one pass. Landscape skips coloured polygon interiors with the political overlay closed. Changing viewpoint invalidates the sampled visibility.

## Simulation

The Godot-independent **Core/** sources own campaign state and rules. Each call to **Simulation.Advance()** advances one fixed tick. The Godot controller accumulates elapsed time and submits ticks at the selected speed. Rendering, menus, and input live outside the simulation.

| Module | Responsibility |
| --- | --- |
| Terrain and Navigation | Seeded island, falloff, lakes, fertility, resource deposits, line-of-travel tests, and A* routes for blocked paths |
| Construction | Footprints, site costs, priorities, cancellation, crew capacity and opt-in autonomous housing |
| Roads | Connected paving routes, entrance snaps and links, and automatic continuation by manually assigned crews |
| RoadNavigation | A travel-time search combining walkable terrain samples with completed road and entrance edges |
| Footprints and Movement | Continuous building collision, perimeter service positions, local separation and bounded in-flight replanning |
| Housing | Designated housing zones, food-supported births, crowding, maturity and resident departures |
| Settlements and LocalGovernment | Stable capitals and hamlets, residential catchments, governor priorities, local loyalty and recorded transitions |
| BuildingImprovements and Ruins | Paid repairs, identity-preserving upgrades, maintenance, road grades and recoverable ruin records |
| CampaignHistory and HistoricalAtlas | Stable event subjects, retained biographies and compressed historical territory sampled by viewpoint |
| BattleHistory, LabourDisputes and Occupations | Engagement records and casualty attribution, inheritance, worker petitions, relief payments and sustained military control |
| Reconnaissance and Companies | Per-nation exploration and remembered contacts, standing orders and actual officers |
| LocalInventories, Freight and Relocation | Physical depot accounts, staged supplies and reserved residential destinations |
| Diplomacy and Council | Treaty terms and expiry, passage rights, war permissions and policy votes |
| Research and Fleets | Staffed technology work, coastal shipbuilding, water navigation and conserved holds |
| OverseasSettlements | Verified landings, cargo-funded dock sites, port charters and autonomous coastal scouting |
| Industry and Railways | Staffed batches, factory pollution, freight schedules, shared-track reservations, wear and repair |
| Retail and CompanySupply | Household purchases from physical stock, transfers to the treasury, and carried field rations |
| Victory | Sustained daily qualification, ratified federation membership, endurance scores and persistent results |
| CampaignSaves | Slot metadata, integrity, legacy reads, atomic replacement and previous-copy recovery |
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

The default campaign uses a national materials account with per-resource storage supplied by completed halls and warehouses. The local inventory scenario keeps actual quantities at depots and uses the national account as an aggregate. Citizens stage construction inputs and carry freight between endpoints. Gold enters the treasury through merchant work and wage taxes. The HUD displays completed-day ledger totals.

## Presentation

**View/Game.cs** mounts campaigns, maps controls to simulation commands, and manages menus and persistence. **Landscape** creates terrain facets, water, foliage, deposits, and the meshes for clipped influence contours. **RoadView** rebuilds planned and paved meshes when road segments are added, removed or finished. **UnitView** uses batched procedural equipment and pose geometry. Gait phase follows distance travelled, feet sample terrain height, and strikes drive aiming, weapon motion and hit reactions. **Hud** and **Minimap** read the campaign state. The minimap draws settlements, military units, territory, and the camera footprint.

**GameAudio** assigns citizen voices by ID and selects a military voice by role. Replies rotate independently for each command without consuming simulation randomness. One speaker acknowledges a group order. Only the newest pending reply waits for the current line. **UnitView** emits footsteps and tool contacts for visible detailed units. Simulation cues cover distant work, deliveries and construction. Outdoor ambience follows the effects mute control. **GameMusic** plays the looping campaign score across screens, with its own mute control. **ClothFlags** draws a subdivided, wind-animated banner mesh from each nation's selected texture.

**CombatView** receives strikes while Core resolves damage immediately. Its 384-entry visual limit constrains temporary weapon trails, arrows and contacts. Weapon and impact sounds use the same paused clock as their animations with independent visibility tests and a shared 12-emitter pool. Observer changes retire pending effects. **UnitView** indexes nearby standards to trigger a short lift during friendly strikes. On large maps a separate spatial index supplies camera candidates once per simulation tick. Projected height and hysteresis choose between full poses, simpler figures and two-part distant markers. Standards keep their flags at every distance. None of the view state enters the save.

## Persistence and tests

Versioned JSON stores the seed, clock, nation profiles and accounts, offices, ordered entity IDs, construction and training progress, and citizen paths and orders. Version 7 invalidates pre-footprint paths, version 8 persists world settings, version 9 establishes settlement identities, and version 10 preserves existing cobblestone speed while adding building grades and architecture. Versions 11–17 add reconnaissance, companies, local stock, diplomacy, archives, institutions and fleets. Version 18 expands resource ledgers by appending industrial materials after the five existing resources. Version 19 adds trains, sustained victory progress and historical metrics. Version 20 persists field rations, company supply routes, household textile sales and research treaty contributions. Version 21 persists world geography and nascent coastal settlements. Earlier transitions preserve manual orders, housing, imported flags and government rules. The preset library combines built-in profiles with editable custom profiles. The campaign library wraps a fixed-tick world snapshot in integrity-checked metadata and completes a temporary write before replacing the slot. A prior valid copy remains available for recovery.

The standalone .NET test runner links the core sources and runs without Godot. The project also has a Godot headless smoke entry point for checking the application layer and a graphical render check for inspecting the actual 3D frame.

Version 22 adds active and closed engagements, retained citizen biographies, labour disputes and occupation counters. Battle IDs have their own sequence so recording an engagement does not shift the IDs or seeded decisions of later people and buildings.

Ordinary building collision uses continuous rectangle intersection. Fortification and terrain queries also validate routes and movement. The paving graph retains its separate travel-time cost. Tests verify the original five-worker opening and a 150-citizen established-settlement fixture. The headless runner measures simulation time separately from Godot frame time and labels synthetic populations.

## Living World

An absent FreightTrain.Passengers array denotes a freight-only locomotive. A fitted coach contains at most eight existing citizen IDs. Trains and vessels use the shared entity counter and Embarked excludes riders from ground activity. Boarding clears previous tasks while retaining a migration reservation and company ID. Passengers use existing fuel, signal and damage rules. A line closing before departure releases passengers. In motion the train finishes its journey. Disembarkation retries if no safe ground is free. The train view samples each car along the same polyline, independent of previous rendered frames.

A PowerStation uses a production recipe with no material product. Grid capacity is measured in seconds of service. DispatchPower reserves the nearest eligible domestic customers before factories progress, breaking ties by site ID. PowerSeconds and PoweredBy default to zero for older saves. A plant draws unreserved fuel through the ordinary recipe ledger and shares repair, freight, filtering and air controls. Living citizens discard obsolete provisional causes on load and on recovery.

Factory controls preserve batch work. OperatorPause and FilterInstalled are optional fields on FactoryOperation. A transfer clears the outgoing operator's orders and the temporary safety closure. Filters stay in place. Local purchases use the same reservation-aware preflight and spending rules as research. Emissions are reduced at production, before daily policy and decay. The AI uses a lower domestic threshold when a home includes someone aged 76 or over or below 30 health. ResidentialAir reports only occupied domestic homes.

RelatedHistory checks the reader’s access to the selected report and each linked entry. It returns at most four earlier and four later reports within 45 days, matching the diplomatic pair, settlement or domestic issue. Meal service uses a 99% threshold. A price movement of 5% needs comparable sales for at least two goods. FoodSupply and MarketPrices are appended history kinds.

ResupplyAtDepots retains the normal pickup radius and checks reachability before redirecting an independent AI soldier. It stores the original stance until sufficient rations are collected. DirectTroops withholds returning soldiers from new missions. Movement can use the existing shoulder probe for a terrain sample missed by smoothing. TransferFromStores reconciles nearly empty aggregates against local inventory and legacy reserve after withdrawing physical cargo. Consumption remains a separate transaction.

View/ArchitectureChecks renders the actual building batches and road surface with --render-check --grades, --themes and --workshops. The --chimneys fixture places a working and a paused foundry together. ChimneySmoke uses one shared transparent batch limited to 40 visible outlets. Cleared trees retain their source transforms and trunk identities. Landscape recalculates canopy coverage only when the visible site set changes. No simulation state, deposits, entrances or footprint dimensions change.

The worker index separates improvement crews from employees. LeaveWorkplace removes an existing assignment before a live job change. ClearJob can also be used during deserialisation before indexes exist. Completed sites add capacity at completion. Upgrades and deaths reconcile the dependent counts. CampaignRunner saves continuous and reloaded JSON snapshots after a failed comparison when --checkpoint is set.

Grain contracts store optional extra lots. Zero retains the historic six food. New bulk purchases require national storage. When explicitly converting a campaign to physical depots, pending and active orders keep the price per lot and ship one lot. The emergency buyer subtracts recent production, accounts for expiring deliveries and limits outstanding offers and continuing orders to three suppliers. It uses diplomatic contacts, embargoes, distance and trust. The seller evaluates its own reserves. Food labour reviews release at most one eligible nearby guard, with a minimum reserve of three or one per 30 residents.

Movement tries a 30% step after at least 24 ticks of obstruction and a failed full shoulder step. Both routes check collision and the onward waypoint. Staggered redirects cover obstructed AI food loads, excluding contracted shipments. Crisis harvest shifts remain capped per field and return helpers to ordinary work. The planner can fund one additional market with spare labour and two outstanding projects. This changes path choices and AI behaviour intentionally.

GatherSource can identify a ruin. Each pickup validates ownership, an uncovered site and remaining stock. RuinedSite tracks the total taken across a fixed material order, with up to one quarter of the original wood, stone and iron costs rounded down for each material. The last load closes the original claim once and records the site and worker IDs. Salvage uses ordinary hauling, save data and delivery rules.

ServiceBudget shares WageDue with the daily payroll, including industrial wages, monetary pressure and wage tax. SustainableForce now uses net production after all recorded spending. UnpaidServiceDays is optional on citizens and resets on payment or demobilisation. The fallback market search uses normal siting checks and construction costs. This is an intentional AI change. Wage rates, upkeep, health penalties and player orders are unchanged.

TownAccounts stores yesterday’s earnings and two pairs of optional sorted goods totals. NewDay closes freight before payroll. Payments attach to a worker’s home and accepted deliveries attach to the current origin and destination settlements. Returned shipments and internal moves earn no trade evidence. The inspector derives household and staffed service counts on demand. The eligible governor filter applies both to incumbents and new candidates.

DistrictLink holds an optional parent, consecutive day count and integration state. ReviewDistricts runs after daily catchment and census updates. An integrated record remains in the settlement archive with a reference to its current centre. A second census on transitions skips promotion timers. Political transfers carry linked archives and their unrestored ruins. The strategic map limits links to the owner and unrestricted spectator.

Formation planning samples at most 96 points on the shared route to identify crossings. Infrastructure releases use the normal placement budget and focus-loss handling. Windows smoke fixtures damage only disposable campaign slots.

An organisation takes its electorate snapshot at session start. An absent founder yields the chair to the oldest nation ID still in the body. Candidate motions use known partners and observed hazards. Membership confers no federation vote or automatic military right. Resolved motions stay in history and only the six most recent resolved items appear alongside every pending vote.

The movement pass spreads late AI delivery reviews across the day by worker ID. It checks at most three reachable alternatives from a rotating shortlist, leaving the original consignment intact. Ruins now retain their settlement. Regional transfers pass the restoration right to the new government. Older unassigned ruins stay with the existing custodian unless the whole country transfers.

Paid shipments in both inventory modes share PayForShipment. Receipts retain gold and the local valuation when delivered. Closing the day moves the ledger to LastTrade. A legacy save reconstructs the open day from the last delivery dates on its treaties. Reserve pressure varies from −0.025 to +0.024 and total rate changes stay limited to 0.025 a day.

The community review groups residents by home settlement. It excludes absent, embarked and foreign residents. Meeting house and education effects require on-duty staff. Each new session stores its date and nation, so support lasts one day and does not transfer to another government. A language change restarts incomplete learning without altering origins. Optional fields default to an open forum and no recent gathering.

After 16 blocked steps a traveller can yield on a staggered eight-tick schedule. A short shoulder waypoint uses the existing path and saved movement state. Both segments check terrain and footprints. Ordinary body spacing and the movement budget apply. The Frontier scenario allocates 38 iron before paying 15 for a foundry in both branches.

Seasonal preparations debit local supplies and attach to the forecast. Population movements reserve existing beds. Intelligence reconciles nearby observations by owner, district and observation date. Mission and defensive watch state persist across reloads.

FoodSecurity uses ordinary gathering orders for surplus automatic workers at 45 or more residents. The optional Citizen.HarvestShiftEnds survives reload and clears on reassignment. Helpers are limited to four per farm, four new orders per planning pass and a tenth of the population overall. PlanFoodRecovery checks crop throughput, population, local payment and existing projects before funding a mill or plot.

CommercialRail uses the ordinary RailLine path, signal blocks and physical FreightTrain.Load. The optional TreatyId reserves one shipment across dispatch, delivery and return. The seller loads both legs' fuel. Payment and inventory transfer run through CompleteCommercialDelivery once, after checking the border, embargo, treaty, destination and capacity again. Refused loads return even when freight access has expired.

PoliticalTransitions stores an optional CapitalChallenge in the capital. Daily reviews require a real strike, a civilian spokesperson, six adult residents, 60% support and loyalty below 50. After three days a dissatisfied military majority near the seat can install a Directorate. Otherwise support of 75% with loyalty below 35 can establish a Commonwealth. Both outcomes rebuild the campaign policy and retain compatible traits, flag and visual identity. Early ballots retain the existing government and succession rules.

BlockadePlans only evaluates observed ports and crewed, docked armed ships. StrategicDiplomacy validates a water route, estimated return costs, reserves, opposition and treaty terms before calling DeclareWar. The optional War.BlockadeShip identifies the expedition, and ObjectiveSite identifies the receiving port. LimitedConflicts records consecutive days in range. CommercialVoyages checks both recipient and carrier before unloading. Naval pressure alone cannot suspend work at a mine.

- `StrategicPlans` stores dated commitments and reserves per nation. `Doctrines` scores the same kinds of observations with or without fog and retains a home reserve. `StrategicDiplomacy` uses dated intelligence, reserve and alliance checks, and a saved demand before calling the existing declaration service. Trade, reparations and organisational payments draw on real balances.
- `FoodSecurity` uses actual reserve days, meal coverage and delivered production to set staffing and building priorities. Regional independence and negotiated territorial transfers share the same people, property, vessel and railway reconciliation. The signed terms preserve the settlement identifier and revalidate legal ownership at acceptance.
- `CommercialFreight` adds treaty cargo to the existing worker freight order. It validates permissions, sanctions, reserves, capacity and ownership at dispatch and delivery, with payment on arrival. `Industry` checks occupied homes exposed to emissions, records when AI factories pause and uses the existing council process for filtration.
- `CommercialVoyages` stores the contract and destination alongside a vessel's existing cargo hold. Goods debit the seller at loading and settle at the receiving port. Return trips reuse the water navigation, blockade and cargo-transfer services.
- `ReliefFreight` uses that shipment pipeline for a single donation addressed to an inhabited settlement. The recipient's freight access covers the journey. An ordinary commercial embargo does not bar emergency grain.
- `LimitedConflicts` derives control of war objectives from living garrisons on fixed campaign days. The military and worker systems enforce the consequences. The diplomacy review checks for a lost principal before applying payments and offers, and the war end transition preserves unrelated campaigns.
- Save schema 23 retains the starting-world nation count as a terrain-generation parameter. Successor governments append IDs, and the simulation resizes operational ledgers and reconstructs visibility on recognition and reload. The atlas preserves the nation identities recorded in each frame. Dynamic IDs are limited by the atlas encoding, separately from the twenty founding slots.
- `Reintegration` applies the two ratification votes before using the territorial transfer service for a whole successor state. It retires that state's live obligations and preserves reserve loans in the common gold ledger. The former identifier stays in the nation list with its absorption date and surviving parent.
- `LivingPopulation` retains origins independently of current citizenship. Cross-border journeys use existing movement and housing reservations with packed food. `PopulationSurvey` exposes public observations and authorised private residence data. Historical standings are derived from recorded conditions and have no effect on victory scoring.
- `IntelligenceMissions` reserves a real worker and uses world travel. Agents add no reconnaissance vision while assigned. `SeasonalWeather` uses the public calendar and separate deterministic salts. Floods invalidate the route revision at their start and end. `MonetaryEconomy` keeps settlement gold as the common ledger while deriving domestic quotes and collecting actual grain and textile transactions.
- `Monuments` resolves unique completion in the fixed-tick work order. Physical preparation and existing construction systems handle delivery and works. `InternationalOrganisations` stores invitations, ballots, contributions and resolutions independently of Federation treaties.
- `SimulationProfile` is an optional, non-authoritative probe. It records subsystem times and route attempts outside saved state. The runner separates simulation timing from comparisons, reporting and disk overhead. Traffic and footprint checks reuse bucket lookups without changing the campaign.
- `Terrain` caches exact walkability samples using the coordinate bits and a fixed-size per-map table. Collisions recalculate from the same height and slope rules. The cache is rebuilt from the original map seed and is absent from saves.
- Ordinary diplomacy leaves the travel revision alone. Military access and its grace period, changes to hostilities, and territorial transfers still invalidate cached routes as needed.
