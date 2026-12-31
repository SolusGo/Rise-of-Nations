# SOVEREIGN v0.15.6 · The Art of War — Battlefield Command

**Separate Windows build v0.15.6 · save format 30.** [Play v0.15.6](Play%20SOVEREIGN%200.15.6.cmd) for the latest daily simulation, formation and input changes. The [v0.15.5 build](Play%20SOVEREIGN%200.15.5.cmd) is still available. The [default launcher](Play%20SOVEREIGN.cmd) now includes these features in The Seat of Power 0.18.0. The [timing report](PACING.md) separates the latest headless checks from the v0.15.3 Windows display measurements.

**Windows build 0.15.3 · save format 30.** Open [Play SOVEREIGN 0.15.3.cmd](Play%20SOVEREIGN%200.15.3.cmd). Its installation in `.tools/war-0153-final` shares the existing campaign library. [Version 0.15.2](Play%20SOVEREIGN%200.15.2.cmd) remains in `.tools/war-0152-release`. [Version 0.15.1](Play%20SOVEREIGN%200.15.1.cmd) remains in `.tools/war-0151-final`. [Play SOVEREIGN.cmd](Play%20SOVEREIGN.cmd) and the project shortcut launch v0.15.3. The [v0.15.0 fallback](Play%20SOVEREIGN%200.15.0.cmd) retains `.tools/war-0150-verified`. The preceding Battlefield Command installation is still in `.tools/war-0150-sovereign`. The field preview and v0.14.1 remain in `.tools/war-0150-field` and `.tools/command-0141`. Preserve a separate format 29 save for v0.14.1. The new build can read that save. A subsequent save uses format 30. For the earlier versions use the executable in its original folder.

The fastest way to try the expansion is to select infantry, press **F12 → 1 → F3 → F2** and right-drag a front. A gold marker shows a target the game adjusted to the ground. A red marker indicates an obstruction. **F12** leaves field command. The same people, orders, resources and campaign continue.

## Demolish a building

1. Select a finished building you own. A road, gate or wall segment can be selected individually. Choose [**Demolish** under the building name](Docs/Battlefield/demolition-inspector.png).
2. Review the [paused confirmation panel](Docs/Battlefield/demolition-confirmation.png). **Cancel** keeps the site and returns you to the same selection. **Confirm demolition** clears the plot immediately. You receive no refund or salvage. Stored goods, crops, livestock and unfinished training or shipbuilding are lost. Workers, recruits, crews and residents survive. Residents who lose their homes will need other housing.
3. You can build on the plot again if the usual terrain, access, influence and cost rules allow it. Nearby traffic will check changed routes. Housing automation may decide to build a new home if the nation needs beds.

For unfinished construction use **Cancel site**. Finish or cancel an improvement before removing the building. Remove landmark protection through **Age** if necessary. Close connected domestic lines and let trains stop and unload before removing a station. The seat of government, last town hall and unique world wonders are protected. Settlements under siege use the existing scorched-earth rules for eligible sites.

## First engagement

1. Recruit troops through your nation. Select soldiers and press **F12**. With no selection, the game gathers eligible troops. Field formations have their own membership, separate from companies and ordinary control groups. Press **F12** again to return to normal command.
2. Select a numbered group. **Shift** adds groups, **Ctrl + number** assigns a number to selected unlocked groups and **0** recalls participants. The default roles are infantry, missiles, horse, horse archers, spears, heavy, battery, reserve and support in that order. Several formations can share a number.
3. Try **1 → F3 → F2** to form a shield wall. Right-drag the front, check the position markers and release. **Ctrl** reverses facing during the drag and **Shift** queues compatible moves. The preview checks positions. Final routes can still fail at dispatch.
4. Select missile troops with **2**. Use **F4 → F2** to hold fire and **F4 → F3** to order volleys. For a battery, deploy guns with **F8 → F8**, then use **F4 → F4** on visible ground for one salvo. Guns need ammunition, deployment time, a clear shot and at least five metres of range. Industrial artillery also needs working road or rail support.
5. Use **Plan** to stage positions. **F9** opens the Army screen for grouping, officer selection, linked reserves, rules, training, prisoners and templates. Save, load, rotate or mirror a deployment there. **Execute** issues movement orders. Time continues during field planning. The Army screen pauses play.
6. Open the Chronicle and select **Engagement** to inspect a recorded battle. Participating players can rename completed battles. The contact count includes soldiers who struck or were hit. Nearby soldiers at first contact are counted separately.

## Default command reference

Choose the first key, then use the numbered function keys in the displayed order. The same actions are clickable. **Esc** backs out, **F11** repeats the last branch action, **F9** opens Army and **F10** changes the lens from the root menu. Army → Controls changes the entry key, menu timing, compact mode, banners, position markers, automatic entry and function-key order.

| First key | Choices from F1 in order |
|---|---|
| F1 · Movement | Move, follow officer, charge, advance, fall back, stop, retreat, regroup, reserve, march |
| F2 · Facing | Direction, face enemy, maintain, nearest threat, reverse, face target, automatic |
| F3 · Formation | Line, shield wall, loose, square, circle, wedge, column, staggered, phalanx, mixed arms |
| F4 · Combat | Fire freely, hold fire, volley, focus, melee, ranged, brace, hold line, skirmish, controlled fire |
| F5 · Adjust | Spread, close spacing, add depth, widen, close ranks, reform, reverse facing, reverse ranks, restore, automatic |
| F6 · Delegate | Reclaim, automatic, aggressive, defensive, cautious, guard archers, skirmish, hold reserve, reinforce, more |
| F7 · Leadership | Rally, hold fast, inspire, forced march, brace, volley, reform, withdraw, commit, standard |
| F8 · Fieldcraft | Testudo, pike square, crescent, left echelon, right echelon, reserve point, resupply, deploy guns, pack guns, exercises |

A line spreads a front. A column or march narrows it. Square and circle face outward. Shield protection depends on facing, stamina, condition and integrity. A testudo uses overhead cover behind the front. Spears gain reach when settled and braced. They do less damage at very short range. A wedge gives riders space to accelerate. Turning, rough ground and fatigue cost momentum. Charge permits breaking formation to engage. Advance keeps the group together.

## Running a battle

**Choosing ranks.** F3 and F8 expose 15 layouts. The wider formation system also supports automatic, box, tight, defensive, marching and custom ranks. Automatic and mixed arms consider equipment when ordering files. In a defensive formation, the flanks sit behind the centre. Echelons slope to the left or right. The crescent forms an arc and staggered ranks offset neighbours. Use the full command reference above to choose a layout and then right-drag to set the front.

**Weapons and mounts.** Select a formation, open **F9 → Weapons & supply**, pick a weapon and issue it to eligible troops. Halt near a friendly barracks. The panel reports requirements, materials and training. Specialist equipment belongs to real soldiers. A service kit still handles armour, guns and other existing technologies. In Ages mode, the research shown below gates each choice. Timeless armies use the same underlying roles without Age locks.

| Equipment | Research | Use |
|---|---|---|
| Short spear | Spearcraft | Fast recovery, compatible with a shield |
| Long spear | Spearcraft | Reach past the front rank with two hands |
| Pike | Plated armour | Longest reach, exposed inside the point |
| Battle axe | Bronze casting | Heavy strikes tire a shield arm |
| Longsword | Tempered arms | Wide two-handed attacks |
| Lance | Horsemanship | Mounted charge with a run-up, sidearm on foot |
| Longbow | Composite bows | Long arcing shot over friendly ranks |
| Crossbow | Counterweights | Flat shot, armour penetration and a long reload |
| Javelin | Spearcraft | Throw while moving, two shots of ammunition per attack |

The expansion uses the existing research tree. Company drill accelerates exercises. Regimental command adds six points of resolve to a rally. Organisation and Staff college each extend an officer's reach by 4 m. Digital command adds another 8 m. These are changes to existing technologies. Cavalry, mounted archers and specialist weapons are assignments for individual recruits. A mounted archer keeps the same service history and equipment record.

An eligible soldier can train a mount within 12 m of a barracks. Allow one day, six food, two wood, three gold and a healthy adult horse at a pen within 45 m on the same shore. Classic procurement takes nine gold in place of the three gold and horse. Scouts can mount from Bronze with Domestication. Other mounted roles require Horsemanship. Archers keep their quivers on horseback. Turning, terrain, fatigue and braced spears can stop a charge. Impact displacement checks ground and available room. A stopped horse cannot deliver a running charge.

**Fire discipline and supply.** Use **F4 → F5** to close with a sidearm and **F4 → F6** to return to ranged fire. A quiver holds 24 shots. Refills add 12. Slings use local stones. Firearms draw steel and bows draw wood. Keep a carrier company and a stocked depot available. **F8 → F7** requests service. Officers can order resupply when ammunition runs low even if food packs are full. Choose an automatic, full or single-gunner battery drill. Two present assistants can speed up a gun. A routed helper cannot crew a second piece. Friendly fire defaults off. If enabled, a soldier who crosses a live projectile or enters a friendly blast can be hit. Gunners still check for obstructions before firing.

**Battlefield dispatches.** The Army category groups affected soldiers under Empty quivers, Unshielded front rank, Away from formation posts, Broken formations or Routed soldiers. Use Army desk to inspect them. Use Fetch ammo, Hold fire, Sidearms, Form line, Regroup or Rally where offered. Orders go to the affected formations. Leave planning first. Giving an order cannot provide missing ammunition, restore an incapacitated officer or guarantee a rally.

**Commanders.** Choose an officer, deputy or temporary replacement in Army. Wounds, exhaustion, experience, service, casualties and proximity matter. Rally helps nearby troops. Signals share a cooldown. Forced marching spends stamina. Use exercises to improve drill. Broken formations can lose cohesion, flee, regroup or surrender. Prisoners retain their identities. Watch the field display for strength, movement, morale, integrity, stamina, orders and the reason for the officer's last decision.

Use **F6 → F1** to take command back. Officers can defend an area, attack, hold a reserve, relieve another group, protect infantry, archers, officers or supply, harass, skirmish or pursue. Limit the distance and define when they can break formation, ask for help, withdraw or resume delegated control. Link a reserve to its beneficiary and choose **Hold reserve**. Lower strength, morale or a request for help can bring it forward. Standing orders combine conditions such as low ammunition, exhaustion or the loss of a commander with a response and cooldown.

**Doctrine and difficulty.** The nation designer's existing military doctrine influences automatic decisions. Fortress seeks defensible ground. Raider harasses. Blitzkrieg closes quickly. Attrition conserves resources. Defensive Opportunist exploits weak targets. Imperial links support to the line. Professional Army favours controlled formations and volleys. Leadership traits, priorities, nearby enemies, readiness and supply can change the decision. In **Tools → Rules & layers**, configure grouping, adaptation, reserve commitment and the review interval. Apprentice slows AI reviews and limits counter-formations. Veteran reviews a second sooner, down to one second, and seeks defensive ground.

**Deployment.** Plan changes to facing, spacing, depth, destinations, fire, melee, brace and delegation. Queue up to eight phases in Army. **Next phase** issues the oldest queued phase. **Undo last phase** reopens the newest for editing. Clear or queue the current draft first. A template stores relative positions, roles and links. Templates saved here can be used in another campaign on the same profile. Select a compatible roster and choose **Stage here**. A short roster requires **Confirm partial**. A blocked route can leave a group unresolved. Soldiers never teleport to a marker.

**Camera and settings.** Tools follows a formation, officer or selection, locates the nearest or largest engagement, and filters soldiers by condition. F10 returns to the previous lens. **F9 → Controls** changes entry, command bindings, timeout and menu behaviour. **Rules & layers** covers the group number keys, automatic appointments, spacing, separation, mounted clearance, exhaustion, routing, surrender, formation recovery, projectiles and map indicators. Presets include Classic, Standard Battlefield, Tactical Commander, Competitive RTS, Cinematic Battles, Hardcore Warfare and Custom. Campaign combat settings apply to all nations. Display defaults stay on the device.

**Presentation.** Officers gesture, standards move, troops switch weapons and riders react to impacts. Shield raising, bracing, archery, reloading, gun crews, withdrawal and recovery use the soldier's movement and combat state. At army scale adaptive detail preserves the focal ranks, standards, officers and small selected squads. Distant standard troops use animated 3D instances with a shared mesh per role. Large groups display individual foot markers and formation summaries. Fixed detail bypasses the crowd adjustment. Visual settings provide reduced motion. **Battlefield audio** controls commander and soldier replies, signals, equipment, ambience, density and repeat cooldown. Replies use existing voice takes.

**Reports.** Chronicle records connected engagements and their participants. An opening count is a nearby roster. A soldier who participates later and was absent from it counts as a reinforcement. The report can include companies, formations, commander casualties, losses, prisoners, wounds, withdrawals, routs, formation breaks, lost equipment and control at the contact point. The game compares nine positions spaced 12 m apart at first contact and close. It counts only land both sides could see on both occasions. A named war objective within 24 m has priority. Otherwise the closest visible hall, watchtower, gate or barracks can appear. The Chronicle checks the same ground and objective again a day later. It retains up to 64 pending surveys, processing at most one per tick. Positions lost to fog of war are unconfirmed. The report shows observations, without assuming that the battle caused later border changes.

**Supply accounting.** Compare ammunition spent and food consumed with actual supplies received. The carrier rows are subsets of receipts. The distant row covers carriers from known depots over 24 m from first contact. Food, ammunition, repairs and armoured shell use are tracked separately. A dispatch or a reservation earns no credit. A delivery to a participant in multiple simultaneous engagements is left unattributed. The report hides the opponent's itemised logistics. Unconnected shots without a nearby engagement expire.

The verdict compares military deaths plus prisoners lost as a fraction of engaged soldiers. A difference under ten percentage points is inconclusive. A gap of at least forty points with losses under a quarter on the stronger side is decisive. Otherwise a winning side losing at least thirty percent gets a costly victory. If at least half the survivors are withdrawing and losses are below half, the report labels their organised withdrawal. A replay shows the two contact positions and cumulative counts from up to 64 samples. Older samples thin out during long engagements. Review, scrub, pause or locate the battle without changing the campaign.


## Verification

[Deployment drag](Docs/Battlefield/drag.jpg) · [Army desk](Docs/Battlefield/army.jpg) · [Staging](Docs/Battlefield/field-stage.jpg) · [240 assigned](Docs/Battlefield/field-mass.jpg) · [Settings](Docs/Battlefield/field-settings.jpg)

[Mounted soldiers](Docs/Battlefield/field-riders.jpg) · [Specialist weapons](Docs/Battlefield/field-kits.jpg) · [Volley](Docs/Battlefield/field-volley.jpg) · [Contact playback](Docs/Battlefield/contact-replay.jpg) · [Report](Docs/Battlefield/battle-report.jpg) · [5,000-soldier stress test](Docs/Battlefield/large-battle.jpg)

The screenshots are captures of the Windows game at 1440 × 900 in disposable scenarios. The replay UI check uses an authored contact record to test the controls. A separate battery test verified that real expenditures, losses and contact frames were recorded and survived a save. No screenshot is evidence of a result in the player's personal campaign.

### v0.15.3 package and checks

The Windows export passed the headless Godot smoke test. The inspector checks exercised foreign ownership, capital protection, unfinished sites, cancellation, a stale selection and final removal. The `--demolition` simulation suite tested residents, workers, recruits, paused queues, warehouse and food accounting, gates, roads, walls, heritage protection, repairs and loaded trains. It compared saved and uninterrupted worlds through the next morning. All eleven v0.15.2 regression suites below also passed. The new viewport check puts a keypress and mouse movement ahead of two owed ticks. The key gets a frame of feedback and catch-up resumes on the next frame. The export passed this check, the earlier dawn and camera checks and the formation buffer check with 4,924 visible people.

### v0.15.2 package and checks

The exported Windows game passed the headless Godot smoke suite. Its viewport test suspended a real day change, paused without admitting the next tick, zoomed and dragged the camera, drew a selection rectangle, held the view for a pending release and delivered subsequent shortcuts in order. Continuous pointer events still allowed the next due tick to start. The 5,000-soldier scenario exercised the CPU side of the rendering code with 4,924 visible people. The test checked all 4,693 simplified and 231 full-detail entries against the roster and checked each packed uniform colour.

The eleven Release simulation suites included the ten below and `--freight-routes`. The administration suite also checked closing a gate after loading, a full dawn with and without route reuse, defended terrain and freight detours. Four 26-day campaigns and all 36 paired combat engagements passed. [Frame pacing](PACING.md) distinguishes simulation work, input dispatch and rendered measurements.

### v0.15.1 package and checks

The packaged Windows executable passed the headless smoke test, including campaign recovery and import, the manual save queue, eight combat roles and sound settings. No renderer was opened. The screenshots below the verification heading and the earlier Windows frame measurements come from v0.15.0. See [the simulation comparison](PACING.md) for the latest timings.

The Release build passed `--field-balance`, `--field-weapons`, `--field-command`, `--battlefield`, `--command-edges`, `--tactical`, `--administration`, `--food-industry`, `--ages-forces` and `--field-soak 26`.

### v0.15.1 combat balance

The `--field-balance` check runs 36 engagements. Nine matchups use a baseline and a counter, then repeat with the nations and direction reversed. Both sides start at the same size, from four to 36 per side. Casualty and damage totals come from actual strikes, ammunition use and remaining health. The measurements below combine damage in both directions over the same time interval.

| Matchup | What changed |
|---|---|
| Age 1 slings and Age 4 bows against a shield wall | The wall reduced defender damage by 46.9% in each comparison. |
| Age 8 archers against a testudo | Defender damage fell by 56.7%. |
| Age 11 and Age 16 rifles against plate | Armour reduced damage by 24.0% at both starts. |
| Age 5 storm at the test distance | Archers fired on clear ground and held fire when the storm put the target out of range. |
| Braced spears against mounted charges | Defender damage fell by 55.4% at Age 3 and 73.2% at Age 8. The horses took more damage in both cases. |
| Classic, 24 attackers against 24 defenders | All 24 attackers struck on the open bank. Nine and ten got into contact on the narrow crossing. |

In 128 otherwise lethal first exchanges the earlier recruit won 58 and the later recruit won 70. All results matched after reloading. Separate checks covered moving shields, in-flight weapon changes, a missing shooter, the five-metre gun limit, a collision-shortened stride and dismounts. The tests verify particular counters. They do not predict every army composition or campaign outcome.

Four three-nation campaigns ran for 26 days apiece, with 4–15 days of hostilities and three replay comparisons per campaign. For the previous release's longer trials and screenshots, see below.

### v0.15.0 simulation and gameplay checks

- All 40 runs in the regression set passed. They include the default suite, field orders, combat, carrier supply, food and wildlife, research, AI, government, diplomacy, movement, construction, trade, disaster relief, siege, naval orders, the extended doctrine trial and both Age 16 campaigns. The separate administration suite passed too. Two older checks counted cache lookups and assumed that gates always disabled reuse. The new checks test which routes actually open, close and remain available under different permissions, including changes without rebuilding a road.
- The same year 22 campaign reached an identical saved state after 360 ticks with forced scheduling breaks, disabled route reuse and the normal warm start. Tests exercised a freshly granted gate pass, withdrawal grace, construction over a prepared meal route, floodwater, old saves and new snapshots. The 200-person standard test compared the new flag index with a crowd scan at the limit of its radius and after capture and death.
- Four 26-day, three-nation scenarios started with staged forces. All seven doctrines operated under autonomous control. Diplomacy or defeat ended active hostilities after 4, 4, 14 and 4 days. Across 104 simulated days the runs recorded 1,279 strikes including 755 ranged, 80 routs, three relief groups, 95 days of civilian food production and 44 discoveries. Twelve replay branches matched byte for byte. Separate tests checked woodland, winter, storm preparation and four days of shortages. After a bug fix, resupplied archers and support troops returned to national command once relief duty ended. No formations remained stuck in those assignments.
- The same four scenarios ran again for 96 days each. Across those 384 simulated days the neutral economies produced food on 375 days and completed 150 discoveries. All twelve replay branches matched and no stale AI assignments remained. Hostilities still lasted 4–14 days, so this run tested recovery, civilian progression and saves after the fighting. It did not extend the battles themselves.
- An actual carrier and equipment test checked receipt, consumption, overlapping battles, repair stores, armoured ammunition, a real change of ownership, hidden ground, a one-day follow-up across reload and detached save capture.
- The Windows mixer played a rifle and a rally through an isolated capture bus at 44.1 kHz. The final test captured 94,208 stereo rifle frames. Full and reduced peaks were 0.217 and 0.041, the rally peaked at 0.114, and both mute tests produced silence. No samples clipped. The audio driver was Dummy. This measures the in-engine signal before physical output.
- Battlefield controls and report navigation passed with 1280 × 720, 1440 × 900 and 1920 × 1061 windows. Windows limited the height of the requested 1920 × 1080 window. The final 1440 × 900 test also verified the follow-up and supply rows and counted deployment time in the performance display.
- The Windows export passed startup, ordinary command and battlefield checks. These covered group selection, orders, marker placement, the Army screen, officer camera tracking, filtering, settings, phase staging, undo, dispatch, diagnostics, replay controls, leaving the mode and ordinary controls. A 240-soldier dispatch assigned all 240 without a clock advance across multiple frame checks. The test used a deliberately short time budget to force interruptions.
- All 21 formation shapes passed checks on a rotated mixed roster for unique destinations, minimum clearance and preview agreement. A linked square physically enclosed archers and a standard, occupied all four corners and faced outwards. A real surrender triggered deputy succession and retreat. Custody survived reload and exchange preserved identity, equipment, rank and population.
- The extended Windows command pass exercised F1 through F7, F10 and F11, rapid adjustments, invalid equipment feedback, remapped group and category keys and the paused clock. It tested the empty-quiver dispatch, the order to draw sidearms, alert recovery, the return to bows and issuing a signal with one officer unavailable.
- A 120-soldier delegated charge yielded 162 times during one second. A blocked headquarters order and close ranks yielded 250 times. Final saves matched uninterrupted execution. Route preview, dispatch and queued movement also matched. The physical bridge fixture sent all 60 soldiers across, with 99.2% final integrity. A separate mountain pass test covered compression, reformation and mid-march reload.
- A far retreat can use a common route across open country. All 120 soldiers in a separate test retained personal destinations, every leg passed clearance checks, and cached, uncached and reloaded states agreed. Soldiers may take different paths from the preview, which can change casualties.
- During an 80-soldier fight, a carrier encountered 20 incoming shots in transit. The tests verified actual arrows delivered and used, a second courier delivering rations, refusal at an empty depot, harvest, meals, wages, tax, child growth, research and another nation's economy. Reloading during delivery produced the same outcome.
- A Bronze campaign completed manual research and paid for archer and spearman training. Fighting continued into Iron and a pike square became available. Separate skirmishes exercised all 16 fixed Ages and Timeless play. Other suites checked equipment upgrades, a two-person armoured crew, fuel, damage, supply and automatic research. These use controlled starts.
- Two accelerated, single-nation progression campaigns reached scientific victory in Age 16. With Classic food the campaign finished on day 258. With expanded food it finished on day 809. Both completed 170 discoveries. Separate checks funded and staffed 281 projects across 82 starting packages in both inventory modes and measured 286 changes across 14 systems.
- The campaign reader loaded the original format 29 copy. Three 360-tick runs produced the same final state with forced yields, route reuse disabled and preloading enabled. Preparing the first day change on a detached snapshot left the live save unchanged. The original manual save matched the pre-test copy byte for byte.

### v0.15.0 scale

The table covers 60 **simulated** seconds per scenario, seed 42, with no renderer. Other validation was running on the same PC. Whole tick work can span many rendered frames. Routs count events and can include a soldier more than once.

| Scenario | Strikes | Military deaths | Routs | Breaks | Mean / P95 / worst tick in ms |
|---|---:|---:|---:|---:|---|
| 800 vs 1,600 with delegated officers and linked reserves | 2,881 | 206 | 548 | 2 | 22.91 / 74.79 / 184.31 |
| 2,500 vs 2,500 mixed | 2,138 | 138 | 391 | 8 | 22.88 / 61.65 / 131.20 |
| 500 vs 500 with civilians | 1,692 | 87 | 263 | 3 | 4.69 / 14.02 / 36.34 |

The six-second matrix also covered 50 riders against different arrangements, 100 vs 100, 100 archers plus 50 infantry vs 150 infantry, 100 veterans vs 250 levies, 250, 500 and 1,000 per side, and two simultaneous engagements. These are regression loads. Inferring guaranteed winners or long-term balance from them would be misleading. See [frame pacing](PACING.md) for the standalone Windows measurements.

To reproduce from the repository root with .NET 8, build `Tests/SimulationChecks.csproj` in Release and run `dotnet Tests/bin/Release/net8.0/SimulationChecks.dll` with one of `--field-balance`, `--battlefield`, `--field-command`, `--field-weapons`, `--battle-scale`, `--battle-sustain`, `--field-soak 96` or `--administration`. The Godot console build accepts `-- --render-check --command-check --battle-check --output=field.jpg` for graphical checks. Use an isolated profile for tests.

## Acceptance and limits

**Implementation and verification coverage is 100 / 100 against the 80 questions below.** The final half point covered running the Windows campaign and large battle through the draw step. Both ran on the v0.15.3 Windows package. The score uses the existing weights and the accumulated evidence across releases. This release repeated the 12 simulation suites, Godot smoke checks and two Windows workloads.

The campaign averaged 67.65 FPS across nine day changes and the 5,000-soldier battle averaged 44.01 FPS. Neither trial recorded a frame above 200 ms. The separate performance goals still have misses. Campaign P95 frame time was 20.25 ms against a goal below 20 ms, one campaign input took 217.49 ms to draw and two battle frames exceeded 100 ms. The last battle probe fell at the cutoff and has no timing. See [Windows measurements](PACING.md) for comparisons and limits.

| Area | Earned / weight | What was verified | Limits |
|---|---:|---|---|
| Selection, formations, orders and deployment | 22 / 22 | All 21 layouts, spacing, preview, remapping, multiple groups, deployment and timing of sliced orders | The preview does not reserve routes. An obstruction can appear before dispatch. |
| Combat, discipline, horses and ranged play | 23 / 23 | Weapons, raised shields, recoil, momentum, bracing, volleys, crews, weather, terrain, friendly fire, morale and shortages | The controlled matchups establish effects. Balance over all army sizes and Ages still has uncertainty. |
| Commanders, AI, reserves and training | 18 / 18 | All seven doctrines, autonomous deployments, relief, resupply, succession and release back to national orders after battle | Hostilities lasted 4–15 days in the v0.15.1 scenarios. |
| Civilisation, saves, history and templates | 15 / 15 | Research campaigns, paid recruitment, provision and ammunition receipts, follow-up surveys, templates, contact playback and old-save loading | Reports count confirmed events. Shared supplies across overlapping battles cannot be uniquely attributed. |
| Interface, presentation, controls and sound | 12 / 12 | Three window sizes, keyboard, clickable commands, camera, animated ranks, formation summaries, stereo output and mute checks | In-engine capture does not test physical speakers or every display. |
| Scale and performance | 10 / 10 | Windowed v0.15.3 campaign and 5,000-soldier battle, synthetic input through draw, simulation replay, formation buffers and save comparisons | One Windows PC at High, 1440 × 900 and 1×. A day boundary or mass retreat can still defer input. |

### Evidence against the original 80 checks

| Checks | Most relevant evidence |
|---|---|
| 1–8, entering, leaving, selection and shortcuts | Windows hierarchy, clickable Tools and Army, multi-select, recall, branch and number remapping, camera and exit checks |
| 9–18, shield, spear, square, support and wedge | Physical wall and raised shields, intercept tests, rotated ranks, outward square with enclosed archers, cavalry command and rendered poses |
| 19–28, charge physics, drag, slots and relief | Rider run-up and interruption, recoil against occupied ground, drag preview, width, formation order and front replacement tests |
| 29–36, targeting, volleys, sidearms and withdrawal | Target tracking and bounded pursuit, held and released arrows, live launch and impact timing, sidearm, fallback, retreat and regroup tests |
| 37–45, morale, collapse and prisoners | Exhaustion and drill, recorded breaks and routs, surrender, custody across reload, exchange, deputy succession and recovery |
| 46–56, officers, leadership, delegation and reserves | Temporary and permanent appointments, fatigue, local rally, service history, cooldowns, relief, reclaim, priority and compound orders |
| 57–64, drills, supply, terrain and doctrines | Campaign and device templates, shortage handling, live carrier trial, restricted pass and crossing, seven doctrine checks and AI counters |
| 65–68, age progression and the persistent world | Timeless, 16 fixed starts, two completed research campaigns, paid Bronze recruitment through Iron and the three-nation economy test |
| 69–76, inspection, history, compatibility and controls | Camera tracking, lens return, status filters, live report counters, bounded replay, format 29 copy, format 30 round trips and ordinary command suite |
| 77–80, scale, visuals, performance and scope | 5,000-soldier stress scenario, exported game screenshots and comparison to the field preview. Control remains on the campaign map. |

**Fully implemented and verified** applies to the exercised paths in the table. All 80 acceptance questions have supporting checks, with different levels of coverage. **Implemented but partially verified** includes longer sessions, other displays, accelerated speeds on the new Windows build and the balance of unusual army, terrain and weather combinations. The two Age 16 victories were single-nation research campaigns. Separate tests ran multi-nation wars and the civilian economy together. **Implemented but unverified on physical hardware** covers speaker playback. The game mixer itself was measured.

**Partially implemented** applies to the breadth of historical attribution. The Chronicle can count direct deliveries and follow control over the next day. **Not implemented** are tracing every item to its original producer, reconstructing each soldier's full historical path or treating a later border change as proof of a particular battle's effect. The contact replay is bounded. No external dependency blocks normal play.
