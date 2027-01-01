# The Ages of Humanity · 0.12.0 engineering and verification

## Architecture

The ordinary world settings API defaults to Timeless. The designer opts into Ages explicitly. A schema 25 campaign carries its settings, frontier, country knowledge and individual histories. A missing or corrupt progression header cannot silently convert an Ages game. Existing Timeless rules still use the original 25-entry balance table. The new [catalogue](../../Data/ages.json) is an embedded resource in the tests and Windows assembly. [AgesRules](../../Core/AgesRules.cs) constructs campaign-specific balance tables, validates the archive and evaluates access. Avoid mutating shared balance objects.

Research still uses the normal staff, payment and freight simulation. [StudyPlans](../../Core/StudyPlans.cs) feeds the existing eight-item queue, records contributions and recognises completed work. [AgeProgression](../../Core/AgeProgression.cs) checks evidence, daily administration, staffed commissions and the frontier. [CivicServices](../../Core/CivicServices.cs) manages local orders and district power. [AirOperations](../../Core/AirOperations.cs) advances aircraft in fixed steps. [SurfaceTransit](../../Core/SurfaceTransit.cs) holds cargo and civilian manifests across road and terminal closures. [DistrictWorks](../../Core/DistrictWorks.cs) covers local services and [FrontierProjects](../../Core/FrontierProjects.cs) handles launch escrow, habitats and joint projects. [FactoryDesigns](../../Core/FactoryDesigns.cs) keeps the quoted recipe, purchasing, manufacturing and worker training in sync. [Designs](../../Core/Designs.cs) tracks original and installed styles separately. [The R panel](../../View/AgesPanel.cs) presents plans, costs, evidence and biographies. Rendering and the advisor read the same simulation as the AI.

## Reproduce

Run in PowerShell at the repository root with .NET 8 and Godot 4.4.1 .NET available. Point `$godot` to the console executable. These commands keep binaries and reports in a separate directory.

```powershell
dotnet build Sovereign.csproj -c Debug
dotnet build Tests/SimulationChecks.csproj -c Release -o .tools/ages-bin
$runner = '.tools/ages-bin/SimulationChecks.dll'
foreach ($check in 'catalog','opening','gates','effects','research','careers','identity','economy','upgrades','forces','diplomacy','victory','reload','ai','story','governments','integration') {
    dotnet $runner "--ages-$check" --seed 42
    if ($LASTEXITCODE) { throw $check }
}
dotnet $runner --save-interruption
dotnet $runner --save-interruption ages
dotnet $runner --campaign --ages --all-ai --nations 3 --seed 19 --geography Archipelago --diplomacy --local-stores --seasons --shared-frontier --research-cost 0.25 --days 78 --output .tools/ages-bin/islands.json
dotnet $runner --campaign --ages --all-ai --nations 1 --seed 42 --research-cost 0.25 --days 780 --output .tools/ages-bin/solo.json
```

The solo command is an optional fresh reproduction. The recorded AI trial instead used checkpoints during development. Run the following from an isolated Windows test profile.

```powershell
& $godot --headless --path . -- --smoke
& $godot --path . --windowed --resolution 1280x720 -- --render-check --capture-size=1280x720 --ages-ui-check --output="$PWD/.tools/tree.png"
& $godot --path . --windowed --resolution 1280x720 -- --render-check --capture-size=1280x720 --designer --progression-check --output="$PWD/.tools/designer.png"
& $godot --path . --windowed --resolution 1280x720 -- --render-check --capture-size=1280x720 --ages-gallery --gallery-jpg --gallery-folder="$PWD/.tools/gallery"
New-Item -ItemType Directory -Force .tools/ages-play | Out-Null
& $godot --headless --path . --export-release "Windows Desktop" "$PWD/.tools/ages-play/SOVEREIGN.exe"
dotnet $runner --ages-package .tools/ages-play/data_Sovereign_windows_x86_64/Sovereign.dll
& .tools/ages-play/SOVEREIGN.exe --headless -- --smoke
```

For a reproducible capture add `--evidence .tools/example-story` to `--ages-story` using a fresh folder. This writes entry snapshots at Ages 1, 2, 5, 6, 9, 10, 13, 14 and 16, fieldwork and its resulting discovery, a separately renovated district, victory and a timing report. Use a separate fresh evidence directory for each of `--ages-economy`, `--ages-careers`, `--ages-forces`, `--ages-diplomacy`, `--ages-upgrades`, `--ages-research` and `--ages-ai`. The `--ages-effects` evidence directory receives [effects.csv](Effects.csv) and [attendance.csv](Attendance.csv). Run `dotnet $runner --ages-governments --seed 42 --evidence .tools/example-governments` to recreate [governments.csv](Governments.csv). Append `--campaign-save="$PWD/.tools/example-story/victory.json" --result` to the render command in place of `--ages-ui-check`. Try `--ages-tab=History`, `--atlas --date=74` or `--ages-site=Spaceport --site-orders` with the corresponding save. With an observer save, `--viewer=2` restricts the view to nation 2. The gallery uses .jpg output.

For a campaign interface replay, use the render command with `--ages-actions-check` and one of these files as `--campaign-save`. The tests issue real menu actions on isolated staged scenarios.

| Evidence command | File | Action |
| --- | --- | --- |
| --ages-research | study-supply.json | Assign a worker to deliver stone to a funded campus |
| --ages-forces | armour.json | Set a company template and revert to preserved equipment |
| --ages-economy | automation.json | Change a trained line to a different input recipe |
| --ages-upgrades | heritage.json | Start a paid renovation and cancel it |
| --ages-ai | frontiers.json | Inspect research, history and the atlas without changing simulation state |
| --ages-diplomacy | mission.json | Use `--ages-site=Spaceport --site-orders` instead to view the final expedition payment |

The staged automation sequence uses one world from `--ages-economy`. Render each save with the command above, replacing `--ages-ui-check` with `--campaign-save="<path>"` and the indicated site arguments. The fixture advances work shifts directly, so all three frames share the same calendar day.

| Save | Site arguments | Expected result |
| --- | --- | --- |
| automation-before.json | `--ages-site=Toolworks --site-orders` | Equipment installed, operator awaiting training |
| automation-outage.json | `--ages-site=RoboticsWorks --site-orders` | The factory needs power. Training retains the paid first shift. |
| automation.json | `--ages-site=Toolworks --site-orders` | The same operator has 24 days of training after power returns. |

## Verify the release scenarios

For the [second gallery](Gallery.md#one-capital-across-eight-ages) use new output directories. The evidence files are ordinary schema 25 worlds. Use a separate Windows profile to protect campaign slots and preferences. The render harness quits after capturing the frame.

```powershell
dotnet $runner --ages-story --seed 42 --evidence .tools/example-story
dotnet $runner --ages-integration --seed 42 --evidence .tools/example-freight
dotnet $runner --ages-diplomacy --seed 42 --evidence .tools/example-mission
$game = '.tools/ages-012/SOVEREIGN.console.exe'
$render = @('--windowed','--resolution','1280x720','--audio-driver','Dummy','--','--render-check','--capture-size=1280x720')
& $game @render --ages-gallery --gallery-jpg --gallery-folder="$PWD/.tools/district-gallery" --ages-district="$PWD/.tools/example-story"
& $game @render --campaign-save="$PWD/.tools/example-story/modern-district.json" --ages-daylight --output="$PWD/.tools/district.jpg"
& $game @render --campaign-save="$PWD/.tools/example-story/victory.json" --ages-daylight --ages-site=Spaceport --site-orders --output="$PWD/.tools/finish.jpg"
& $game @render --campaign-save="$PWD/.tools/example-story/fieldwork.json" --ages-tab=History --output="$PWD/.tools/insight.jpg"
& $game @render --campaign-save="$PWD/.tools/example-story/insight-complete.json" --ages-discovery=crop-rotation --output="$PWD/.tools/discovery.jpg"
& $game @render --campaign-save="$PWD/.tools/example-freight/dispatch.json" --ages-site=CivicOffice --site-orders --output="$PWD/.tools/telegram.jpg"
& $game @render --campaign-save="$PWD/.tools/example-freight/allies-before.json" --person=18 --ages-daylight --output="$PWD/.tools/before.jpg"
& $game @render --campaign-save="$PWD/.tools/example-freight/allies-after.json" --person=18 --ages-daylight --output="$PWD/.tools/after.jpg"
& $game @render --campaign-save="$PWD/.tools/example-mission/mission-complete.json" --ages-site=Spaceport --site-orders --output="$PWD/.tools/arrival.jpg"
```

The local launcher uses the verified export. The export command above uses a separate staging directory so it can be repeated without replacing the installed game. Substitute the staging path for the executable on a fresh build.

## Replays and findings

**Final checks.** All 17 expansion simulation commands, the Windows catalogue check and 25 legacy or cross-mode runs passed. The latter covered the default suite, foundations, administration, Living World, research freight, interruption in both modes, campaign story, mobile siege, company routes, family crossings, rail investment, late campaign, political transition, naval relief, rail weather, town government, governments, supply merge, station links, industrial fuel, opening crew, access, island and frontier replays. The Windows build ran from outside the checkout in a separate profile. Its smoke checks included remapping, preset reuse, recovery, historical views, movement, garrisons and audio. The 720p and 900p interface replays also covered F8 reassignment, reduced motion, five research tabs, search isolation and navigation from both ends of the tree.

**Interrupted routes.** In the staged integration scenario a dock supplied a scheduled train. The receiving office recorded 24 food. Closing the terminal and breaking the last road exercised blocked and returning trips. Fares, train fuel and inventory reconciled after reload. The computer observed an administrative pause and then paid for a wire. Separate checks compared audit fees, confirmed the sowing calendar and examined a builder's reserved load. A coastal settlement facing a shortage recovered after two blocked entrances in all four combinations of crew management and inventory rules.

**Government handover.** For each of eight government-specific topics, both inventory modes replayed the ordinary project to one tick before completion. The test changed the government, checked the paid work remained dormant, saved and reloaded, and restored eligibility. Each project received a single historical entry.

**Military.** A carrier supplied one steel bundle to a howitzer. The gun held fire without usable rail and fired once at a moving scout after repair. Five allied spearmen kept their old equipment while five veterans in the other nation trained with rifles. The powered radar test interrupted a strike. A plane that lost its base diverted after damage. A separate fuel check refused takeoff.

**People.** The [study clock](StudyTime.csv) covers all 170 completed topics in the seed 42 player replay. Each row counts simulation intervals that began with that topic first in the queue. It includes waiting for people and payment. It excludes time in the longer plan. Three earlier topics were selected and finished in the same tick by a Transcendent institution, so they have no full intervals at the front. Day length comes from the game rules. On an independent branch from day 215 three paid housing renewals raised capacity from 36 to 70 on day 216 while retaining the Primitive Hearth. The original branch built a Spaceport. In the staged expedition test the same citizen had 57.07 happiness after a day with the mission and works, against 56.22 without them.


**Recovery.** Timeless and Ages ran eight interruption cases each. A new process reopened both plain and packed slots after an interrupted partial write, a completed flush and publication. The writer also handled a simulated full disk. On retry the next tick matched, and deliberate corruption of the disposable primary recovered the previous published tick. The recovery fixture owns and clears its temporary files.

**Snapshot regression.** The Administration check detected that the new nested academic record caused every archived biography to be copied during a save. The snapshot builder again shares completed records after recursively checking all fields for immutability. The careers check asserts object identity on a real scholar memorial. The Administration check also mutates the live borders, lists and resident paths while a save is pending.

**Interface.** The Godot input replay at 1280 × 720 exercises the three HUD scales (85%, 100%, 110%), keyboard navigation, search, field filtering, placement of the primary queue controls, landmark protection, diagram dragging and zoom, the locked foundry shortcut, planning and cancellation.

**Political continuity.** A prepared frontier voted for independence in a Huge world with 20 founding nations. Its 21st country received its parent’s current Age and common discoveries. Paid work, origin and unique projects stayed with the parent. An aircraft and its passengers followed their departure base. On reunification, compatible knowledge was combined once, the larger paid progress was kept, including funding with zero work, and debt followed the survivor. The same scholar landed after reload. Reusing the live campaign rules to open a classic save restored the original 25 technologies.

**Coverage.** The eight source columns match all 281 rows in the 0.18.2 release. The 0.18.0 update revised five military descriptions from the original brief. The embedded resource is read directly from the exported Windows DLL for the package comparison. In the headless checks, [KnowledgeTrial](../../Tests/AgesOperations.cs) measures a real system before and after each grant. [The CSV](Effects.csv) records 286 observations, including multiply affected entries. The final column is the change in the neighbouring nation’s research factor. Affected system values use different units, so compare only within a row. These controlled checks are separate from full gameplay acceptance of each narrative outcome.

**Learning and access.** Each of the 281 discoveries was learned twice using the game clock. In each stock model, 16 starting worlds covered common discoveries and 25 more covered the exclusive entries. Each world starts at the relevant Age with the appropriate identity, 0.1× research work and the normal earlier common knowledge. The test queues the target, pays through the simulation, verifies work, campus, date and named contributors, then reopens the completed save. Of 562 records, 155 used the hardship rule. The figures are controlled results. They do not measure normal time to victory.

The catalogue check accepted all legal orders and rejected duplicates. It removed one prerequisite at a time for all 305 edges, tested 265 orders an Age too early and checked 25 identity restrictions. It also rejected 11 damaged catalogues. The archive test covers completed topics reappearing in the queue, impossible progress, missing funding, a null topic and a self-mentored scholar.

**Founding governments.** Each of 144 governments began with five people and no discoveries on seed 42 in a solo Blitz game. The AI reached Agricultural with paid research in all 144 runs by day 11. The test alternated national and local stocks, 72 runs each. It measures openings and does not rank governments. The career test also follows a retiring faculty lead and checks the apprentice’s original mentor after reload. Recruitment now exercises a family’s sea voyage, replay from aboard the ship, land travel, refusal and post-arrival visiting terms.

**Site orders.** The checks cover 78 district programmes, 44 craft, orbital and specialist orders, one automation training order and seven late projects. They stage employees, machinery, treated residents and input stocks. Some advance individual work shifts directly. The separate grid, career, recruitment, siege, delivery and campaign replays also run the regular game clock. All thirteen refit designs were checked against loss of the barracks. Siege checks covered setup delays, ammunition consumption and loss of road support. A saved charter settled once and breaking the pact returned the fare. An ocean habitat retained its occupant during an outage. Eight passenger and cargo services exercised missing roads, power, receiver loss, stock accounting and reload. Three additional checks followed a fishing crew through a closed beach, a named courier to the receiving settlement and a stone sledge between local stores.

**History.** A renovated house was destroyed, saved, loaded, ordered rebuilt and saved again. Protection and design history survived. Inventory and energy did not return. A deceased scholar’s biography retained their academic record after a reload. Invalid transport and launch records were rejected. Each of the 144 government starts accepted an actual first study order.

**Player orders.** [AgesStory](../../Tests/AgesStory.cs) uses seed 42, one human-controlled nation, default population, national stock, Blitz, automatic research and investment, Scientific victory. The test issues player commands. It receives no grants. It assigns a learner, commissions a Gathering Camp, queues food studies and builds campuses as needed. In the recorded run the treasury hit zero at Bronze, remained empty at Classical and recovered after the Marketplace order on day 62. The nation won on day 250 with 40 residents, 170 discoveries and six inspirations. Orla Moor earned an insight on day 14 and led the completion of Crop rotation on day 29.

The chronicle records the commission on its actual day. The player orders check for changes at the start of each day. The snapshot columns describe that next observation. For example, Transcendent was commissioned on day 214 and first photographed on day 215.

| Chronicle day | Snapshot day | Age | Residents | Learned | Treasury |
| --- | --- | --- | --- | --- | --- |
| 1 | 1 | Primitive | 5 | 0 | 100 |
| 6 | 7 | Agricultural | 7 | 8 | 63 |
| 21 | 22 | Bronze | 11 | 18 | 0 |
| 43 | 44 | Iron | 22 | 30 | 0 |
| 59 | 59 | Classical | 30 | 39 | 0 |
| 73 | 74 | Medieval | 36 | 52 | 153 |
| 84 | 85 | Renaissance | 37 | 64 | 343 |
| 96 | 97 | Exploration | 37 | 73 | 470 |
| 108 | 109 | Industrial | 38 | 85 | 599 |
| 118 | 119 | Electrical | 38 | 94 | 648 |
| 133 | 134 | Modern | 38 | 104 | 629 |
| 144 | 145 | Atomic | 39 | 114 | 630 |
| 153 | 154 | Information | 39 | 123 | 631 |
| 174 | 175 | Synthetic | 39 | 131 | 658 |
| 196 | 197 | Space | 40 | 141 | 659 |
| 214 | 215 | Transcendent | 40 | 149 | 670 |

**AI.** Seed 42 solo, five founders, Blitz, Sandbox. Reached Transcendent on day 597. The original search radius left a crowded capital unable to site its final campus. After widening the search and resuming day 731, the programme completed day 772. The day 971 archive contained 365 people, 172 discoveries and 30 refinements. This early run predates the latest services and aircraft. [Entry dates and individual discoveries](Catalogue.md) come directly from the archive. Seed 19 with local storage, seasonal archipelago and a shared frontier reached Ages 5, 5 and 4 on day 79 with 130 residents. Huge seed 2412 with fog and 20 AI countries went from 100 to 143 people in six days. In two 18-day Standard runs with seasons, fog, diplomacy and diffusion off, the locally supplied monetary economy with living population on seed 58 reached 37 people with all three countries still Primitive. Hostile seed 2 reached 38 residents with one Agricultural country and two Primitive.

**Fixtures.** 136 start/ceiling combinations in each of four inventory and frontier modes check starting campuses, queue reachability, inland resource dependencies and ceiling locks. An inland resource counts once its first production path is available. The check does not model volumes or travel times. Each fixed-Age world won under Scientific rules at 0.1× work. These are narrower than proving the material chain of every possible combination. A second fixture exercised the entire catalogue. It used 16 human-controlled fixed-Age starts and 25 eligible profiles, queued projects through the ordinary controls at 0.1× work, and checked all 281 for payment, full progress, positive credit and a dated scholar and campus. These starts received their ordinary earlier-Age package. The separate modifier fixture checks isolation. On the first staffed review, each of the seven speed presets and both custom endpoints yielded 1.072 units of work, with requirements ranging from 2 to 576. Commissioning, local inventories, protected renovation, a blackout during a paid launch, veteran refit, carrier diversion and mid-flight reload also have direct checks. See [scope and limitations](Progress.md).

**Small settlements and supply.** One surviving founder, no stocks, national and local storage. The teacher gathered emergency provisions instead of producing simultaneous research. Save and reload during the shift reproduced the receipt and the first lesson was paid by extra work. In a separate local game a staffed bank registered a road load, received one premium and paid one gold when the carrier died. Reload before the loss produced the same result. In a staged Transcendent grid without farms, each isolated order received a food allowance for the test crew. A single pod returned its four iron exactly once, or consumed them in orbit to return three steel. A one-day cell discharged and went dark while the branch with a solar array stayed online.

**Employment and transport.** In the Renaissance career fixture, a higher wage blocked a transfer. After the pay protection ended, a teacher and child travelled together. A mid-route reload reproduced the same arrival, including an insight and the original country's retained credit. The local case also checked a twelve-day visiting term. The fleet fixture checked a recovery drone at 16 metres and expiry of satellite coverage. The commercial fixture booked a six-gold advance on an eight-gold shipment, settled the last two, and verified a single refund on cancellation after reload.

**Victory.** In addition to fixed-Age Scientific play and continued Medieval Sandbox research, late starts now use the existing scenarios for occupation, federation, prosperity and endurance. These isolated cases stage a garrison, a treasury, additional citizens or the last clock boundary. The unchanged Timeless foundations checks pass independently.

**Delayed research.** On seed 42 a 32-day research hold had exposed a food collapse. The original AI never expanded its only gathering camp before cultivation. The revised planner uses the population and reserve to fund more camps. The same three-nation fog fixture reached three different Ages by day 44. Holding one country in Primitive through day 93 left 43 residents and 2.6 days of food. This test deliberately delayed two countries at the start.

**Timeless.** Compared JSON after removing only Version (24 → 25). All nine reference player campaign checkpoints and the eight-day seed 42 checkpoint matched. Compressed copies of the real, local and Year-1066 worlds resumed for a day. The staged Windows executable loaded both an Ages save and the original day-160 Timeless save outside the project directory.

## Daily observation

The story evidence includes `diary.json`. Add `--ages-diary` to a headless Ages campaign to include the same daily records in the output. This is optional and adds measurement overhead. Leave it off when benchmarking.

```powershell
dotnet $runner --campaign --ages --ages-diary --seed 19 --research-cost 0.25 --days 14 --nations 3 --local-stores --seasons --all-ai --compare --output .tools/ages-bin/diary-19.json
```

Each record closes the preceding day and reports the current Age and exact entry date. The diary records population, meals, scholars, work, current blockers, treasury changes, first discoveries, leading field, renovations, projects, readiness, supply and victory. Firsts are shared on ties and exclude inherited starting knowledge. Lag is measured in Ages behind the leading country at each boundary. The first, median and last Ages include the initial observation. A day with no credited progress is classified by the boundary status. The reason may have changed during that day. Ration receipts count companies with a recent delivery. Failures are the companies' cumulative counters. The deployed figure counts fed troops passing the deployment check, so it does not guarantee ammunition or target access.

Mean time to payment runs from first observed queue head to payment, including any staffing or pause delay. It covers funded projects, including unfinished ones. The seed 42 story observed 171 payments averaging 0.1203 days, 170 completions, 249 day boundaries and a median Age of Electrical. Recording the diary reproduced every story save and the timing CSV byte for byte. On the above seed 19 test all three AI countries entered Agricultural by day 15. Median Age was Primitive for each. The 42 country-day samples passed the independent reload comparison. The three payment waits averaged 0.187, 0.148 and 0.071 days.

## Short headless comparison

Windows, 20 logical cores, .NET 8.0.15. Sequential Release runs on the same machine. Seed 42 Standard, one human and two AI, 15 starting people, eight days, daily reload comparison, one final checkpoint and all 896 ticks sampled. Use the protected runner in .tools/ages-ref/bin for the baseline and the preview for the other rows.

```powershell
dotnet $runner --campaign --seed 42 --days 8 --compare --all-ticks --checkpoint-every 8 --checkpoint .tools/ages-bin/example --output .tools/ages-bin/example.json
```

Add `--ages` for Primitive or also `--start-age 9` or `--start-age 15` for the advanced packages. Use a different output stem per case.

| Run | End pop | Median ms | p95 | p99 | Worst day ms | Save ms | Allocated MB | Peak / final replans | Speed |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.11.277 | 24 | .0133 | .2622 | 3.151 | 39.66 | 2.55 | 32.66 | 6 / 0 | 185.5× |
| Timeless | 24 | .0141 | .2374 | 3.369 | 41.70 | 2.86 | 33.44 | 6 / 0 | 168.9× |
| Primitive | 24 | .0130 | .2599 | 3.158 | 40.45 | 2.73 | 37.27 | 4 / 0 | 160.2× |
| Industrial | 30 | .0339 | .4561 | 3.508 | 52.10 | 3.48 | 38.82 | 5 / 0 | 131.9× |
| Space | 30 | .0437 | .4754 | 4.468 | 50.38 | 3.60 | 39.49 | 5 / 0 | 128.4× |

Only the first two rows have identical gameplay. Advanced starts have additional campuses, many more known technologies and different population growth. These short headless measurements do not establish rendered frame rates or large-world performance.

## Windows frame measurements

The final comparison used the protected original and the new Windows package in isolated profiles. Godot 4.4.1 Compatibility, RX 5700 XT, 1920 × 1080 High at scale 1, Huge seed 2412, 5,000 people and 20 companies. Each run measured ten seconds after warm-up with 4× requested and no scheduled save. The diagram pauses the clock. The two classic runs each registered 2,032 strikes and Ages registered 1,994.

| Run | Mean FPS | Ordinary frame median / p95 / p99 ms | Worst ordinary frame ms | Worst day tick ms | Allocated MB | Peak replan queue / oldest ticks | Actual speed |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.11.277 | 92.7 | 9.46 / 16.58 / 28.47 | 210.45 | 53.35 | 81.74 | 0 / 0 | 3.99× |
| Timeless | 91.0 | 9.42 / 16.17 / 30.53 | 216.54 | 56.40 | 111.85 | 0 / 0 | 3.98× |
| Ages | 91.0 | 9.53 / 16.86 / 29.78 | 212.09 | 70.17 | 120.37 | 54 / 6 | 3.99× |
| Ages diagram open | 108.3 | 9.43 / 10.52 / 11.27 | 13.11 | 0.00 | 19.54 | 0 / 0 | 0.00× |

Median ordinary frame time rose 0.07 ms (0.7%) in Ages. The worst day tick took 16.82 ms longer and managed allocations increased by 38.63 MB over the sample. Occasional stalls remain. The trials below show substantial run-to-run variation. No frame-rate minimum or long-session memory guarantee follows from these results.

### Pre-release comparison

The preceding Windows comparison used sequential, isolated profiles on the RX 5700 XT. Each run used Godot 4.4.1 Compatibility at 1920 × 1080 High, scale 1, seed 2412, 5,000 residents, 20 companies and a ten-second measurement window. The benchmark requested 4× speed. No autosave was scheduled during the short sample. The open discovery diagram pauses the simulation.

| Run | Mean FPS | Ordinary frame median / p95 / p99 ms | Worst ordinary frame ms | Worst day tick ms | Allocated MB | Peak replan queue / oldest ticks | Actual speed |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.11.277 | 57.5 | 12.18 / 34.08 / 69.28 | 659.71 | 104.27 | 78.06 | 0 / 0 | 3.98× |
| Timeless | 61.3 | 12.16 / 30.87 / 64.62 | 439.85 | 102.48 | 108.88 | 0 / 0 | 3.99× |
| Ages | 59.1 | 12.40 / 35.94 / 69.56 | 412.56 | 131.09 | 116.84 | 54 / 6 | 3.99× |
| Ages diagram open | 82.8 | 11.87 / 13.75 / 14.47 | 17.00 | 0.00 | 15.67 | 0 / 0 | 0.00× |

The median ordinary frame took 0.22 ms longer in Ages than in the original game, about 1.8%. Ages had a slower worst day tick and higher managed allocations. The longest ordinary frames on all three live runs exceeded 400 ms. The earlier pass below ran faster on the same machine. Compare builds within a pass. These short runs cannot establish a frame-rate floor, measure long-session memory growth or separate background load from gameplay stalls.

### Earlier comparison

The original and staged Windows exports ran sequentially with separate test settings. A 1920 × 1080 window was trimmed to 1920 × 1061 by the desktop, so the following table uses the exclusive full-screen pass. Verified a 1920 × 1080 viewport at render scale 1 on the RX 5700 XT, Godot 4.4.1 Compatibility, High preset. The harness stages 5,000 people and 20 companies on Huge seed 2412. The clock requests 4× after warm-up. Each run measured ten seconds. These measurements describe the preview before the latest transport, manufacturing, diplomacy and AI changes.

| Run | Mean FPS | Ordinary frame median / p95 / p99 ms | Worst ordinary frame ms | Worst day tick ms | Allocated MB | Peak replan queue / oldest ticks | Actual speed |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.11.277 | 98.6 | 9.11 / 15.11 / 25.13 | 179.81 | 54.62 | 82.37 | 0 / 0 | 3.99× |
| Timeless | 99.0 | 9.09 / 15.34 / 25.07 | 181.33 | 51.26 | 83.40 | 0 / 0 | 3.99× |
| Ages | 95.7 | 9.13 / 15.54 / 28.27 | 177.62 | 66.66 | 90.66 | 54 / 6 | 3.99× |
| Ages diagram open | 119.5 | 8.30 / 9.71 / 10.58 | 12.31 | 0.00 | 21.25 | 0 / 0 | 0.00× |

The diagram pauses world simulation, so that row measures drawing a static interface. The original and Timeless battles recorded 2,032 strikes each. The Ages trial recorded 1,994. No checkpoint was requested during these short rendered passes. The results include occasional long frames, and should not be interpreted as a minimum frame rate. In a clean Windows test profile, use the following with no extra option for Timeless. Use the original executable for the baseline. Add `--benchmark-ages` for the Ages battle or `--benchmark-tree` for the paused diagram.

```powershell
& .tools/ages-012/SOVEREIGN.console.exe --windowed --audio-driver Dummy --resolution 1920x1080 -- --frame-benchmark --citizens=5000 --seconds=10 --speed=4 --benchmark-preset=2 --benchmark-continuous --benchmark-battle --benchmark-exclusive --output="$PWD/.tools/frames.json"
```
