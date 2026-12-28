# SOVEREIGN implementation status

## 0.14.1 · Command & Control follow-up

Completed the known follow-up work from 6cd372b. See the [controls, release measurements, screenshots and test limits](COMMAND_CONTROL.md) for C0–C22.

- [x] Add numbered ship orders, drag and queue editing, route checks at departure, patrol recovery, takeover confirmation and saved crossing protections.
- [x] Show pending orders before committing large land formations. Keep recipients stable, honour rapid replacements and commit before the next simulation tick. Limit optional route preparation to avoid extra frames on slower displays.
- [x] Add 49 distinct symbols, individual status and distant company displays, cursor placement at screen edges, active route estimates and order history for queues, batches and company changes.
- [x] Pass 33 Release simulation checks, packaged smoke, six window sizes, fullscreen, 85% and 110% UI scales, 40, 100 and 500 assigned destinations, control conflicts, mixed boarding, transfers, blocked and recovered movement, rapid replacement and 4× simulation.
- [x] Preserve format 29. Compare two generated 0.14.0 campaigns against the new Windows assembly after 15 seconds of identical simulation. Export 0.14.1 and update both local launchers.

The final 500-soldier Windows test showed pending feedback in 45.93 ms and the full result in 213.45 ms. Caching the status badges brought the short tactical sample from 27.5 to 33.4 FPS, against 34.7 on the prior release. With status icons disabled it measured 40.1 FPS. Further checks would cover OS-level display scaling, real audio output and sustained performance on other hardware. Personal campaigns and modded saves were untouched.

## 0.14.0 · Command & Control

Follow the [C0–C22 implementation and verification record](COMMAND_CONTROL.md) for the current work, test coverage and handoff.

## 0.13.7 · Expanded campaigns and minimap

- [x] Default the campaign designer to wider worlds (440, 600, 880 and 1,200 m per side). Keep original choices for all four sizes. Save the expanded setting only for new geography. Old saves keep their terrain generation and exploration grids.
- [x] Space the capitals farther apart, enlarge Island Realms with accessible bays, retain ground detail on large maps and extend camera depth, zoom and terrain picking for the overview.
- [x] Replace the 136-pixel minimap with a 512-pixel shaded relief map. Add a separate fog and ownership layer, clearer markers, building hints, a clipped camera outline, distance scale and north indicator. Support click, drag and 1x, 2x and 4x zoom.
- [x] The `--expanded-worlds` suite passed all 16 size and geography combinations at maximum nation counts. It tested walkable land growth, founding supplies, borders, fog, island separation and coastal access. Standard and Huge reloads preserved terrain, exploration, atlas and deterministic continuation for both generations.
- [x] Passed the default regression suite and the preset, AI levy, Ages catalogue and food opening checks.
- [x] Verified map clicks, dragging, wheel zoom and fog visibility at 1024x768. Checked the exported 1280x720 Standard map, Barracks panel and recruitment. Confirmed all 20 capitals are selectable at maximum camera distance on Huge. Added word wrapping for long capital names in the overview.
- [x] Exported Windows v0.13.7, updated both launch paths, passed the packaged smoke test and rechecked the Huge map at 1920x1080 through the shortcut target. At maximum zoom-out the construction panel can still cover a world label. Pan the camera or hover the corresponding minimap diamond to identify that town.

## 0.13.6 · Nation presets

- [x] Add [100 original nations](Docs/NationPresets.md) with distinct governments, signature pairs, flags and mottos. The roster spans 57 architectural styles and all seven military doctrines. Keep the three founding profiles, their Age origins and deterministic campaign generation separate.
- [x] Include the new nations in the designer and preset shuffle. Add flag thumbnails, search, keyboard selection and a personal library filter. Keep custom nations in their existing file and make built-ins available even if that file cannot be opened.
- [x] Passed `--presets` with five 20-nation groups per campaign type. All 100 new nations started and reloaded in both Timeless and Ages with intact profiles and leaders. Government, AI levy, levy, Ages catalogue, food opening, food campaign and default regression suites passed.
- [x] Confirmed the picker lists 103 flag thumbnails and can reach its last item. Verified empty search results, trait lookup, personal filtering and imported flag reuse. Tested 32 shuffles for 20 distinct names and contrasting initial trios.
- [x] Built v0.13.6 for Windows and updated the launcher and shortcut. Source and export passed smoke checks. Viewed the packaged popup at 1280x720 and the [designer](Docs/NationPresets.jpg) through the shortcut target at 1920x1080.

## 0.13.5 · Timeless AI levies

- [x] Allow an initial Barracks during Survival once food is secure. Keep essential jobs staffed, consider a quarry for missing stone and use the existing material, delivery and training rules.
- [x] Separate the Timeless levy target from the paid army budget. Keep the workforce and doctrine limits, count queued recruits and reserve four days of food after each kit.
- [x] Added `--ai-levies` to check three autonomous nations per scenario with the treasury set to zero before every tick, national and local stores, ordinary and larger starts, and checkpoint replay. Added low-stock and missed-meal checks to `--levies`.
- [x] On seed 42 all 18 nations built Barracks and fielded at least four fed levies. With five founders, all three reached four by day 33 with national stores and day 58 with local stores. With 16 and 38 founders and scaled supplies, peaks were six and twelve respectively by day 26 in both modes.
- [x] Passed all 15 simulation suites run for this patch, including administration, companies, food campaigns, Ages and default regressions. Both projects compiled with zero warnings. The Windows export passed smoke checks and built a Barracks and queued all four levies at zero gold at 1280x720 and 1920x1080 via the shortcut target. Save version 29 remains unchanged.

## 0.13.4 · Gold-free Barracks

- [x] Remove the 12-gold Timeless Barracks cost. Retain 65 wood, 31 stone, existing construction time, civilian wages and regular troop costs. Primitive Training Grounds remain 16 wood and 5 stone. Save version 29 is unchanged.
- [x] The exported Windows game passed smoke tests. The `--levy-check` viewport now orders actual builders, waits for a trainer, toggles recruitment tabs and queues all four levies at zero gold. Checked Timeless at 1280×720 and via the shortcut at 1920×1080, plus Primitive at 1024×768 and 110% interface scale.
- [x] In `--levies`, five founders started at zero gold, delivered or paid the full material cost, built the site, released manual builders and completed Militia training in Timeless and Primitive with both inventory modes. The larger company scenario also passed with its normal worker reserve.
- [x] Passed the default regression suite, administration, company routes, field food and Ages economy checks. Updated the Windows launcher, [guide](README.md#recruiting-without-gold) and [patch notes](CHANGELOG.md).

## 0.13.3 · Levies

- [x] Add four zero-gold training options and food-only service. Preserve the original role IDs, costs and equipment rules. Keep field hunger, exertion, trainers and civilian availability in effect.
- [x] Integrate barracks tabs, officer enlistment, staffing, company targets, reserve-aware replacements, AI home defence, weapon models, combat and voice responses.
- [x] `--levies` passed with both Ages and Timeless in each inventory mode. Checked exact charges, no pay arrears, food, AI choice, zero-budget replacements, deterministic saves, combat bonuses, projectiles and no ammunition or repair demand over 1,344 strikes.
- [x] Checked version 28 test saves from `b5b02f4` with `--food --previous` across all four configurations. Day 21 loaded and the upgraded replay matched through day 23. New saves are version 29.
- [x] Built both projects with zero warnings. Passed `--levies`, the default simulation suite and 12 other focused suites. Ran the packaged Windows smoke test for all eight soldier roles, field playback and garrisons.
- [x] At 1024×768 and 110% interface scale the Ages recruitment check clicked both tabs and queued all four roles with no gold. The Timeless check passed through the Windows shortcut at 1920×1080. Training completion was checked independently in simulation. The 1280×720 replacement check still queued a regular Archer.
- [x] Updated the Windows launcher and shortcut for `.tools/untamed-0133`. Published [patch notes](CHANGELOG.md) and [player guide](README.md#recruiting-without-gold).

## 0.13.2 · The Untamed World

- [x] Follow ingredients through local freight, power and processing. Verify the results in operating bakeries and advanced facilities.
- [x] Exercise distant settlements through repeated seasons, transport disruption, recovery and reload.
- [x] Run the core regression matrix, 281 paid research projects, two scientific victories and v25–27 save fixtures.
- [x] Compare simulation and rendering at the six benchmark sizes. Check heavy food workloads and populated ledger screens.
- [x] Review wildlife, boats and herd animations and audition positional audio.
- [x] Check save migrations, build the new Windows installation, test its launcher and publish patch notes.

[0.13.2 results and limitations](UNTAMED_STATUS.md) · [Player guide](Docs/Untamed/README.md) · [Windows performance](Docs/Untamed/benchmarks-0.13.2.csv)

## 0.13.1 · The Untamed World

- [x] Household nutrition and vulnerable rations, prevention, seasonal contracts, livestock drives and advanced production chains.
- [x] Correct mixed depot capacity and food access for outlying homes. A 768-person Age 16 settlement grew to 785 with full meals in each inventory mode.
- [x] Validate 17 livestock species, wild recovery and extinction, aquaculture, pricing, delivery, protection and save replay. Check all 16 ledger tabs and 15 overlays in a rendered viewport.
- [x] Confirm all 281 research projects in 82 starting worlds with food enabled. Verify the embedded catalogue and the separate Windows build, update the launcher and repeat the matched measurements.
- [x] Verify new companies respect all six civilian reserve settings, including Civilian First and Equal Rations.
- [x] Verify autonomous nutrient fabrication in the national economy, four unassisted 120-day industrial scenarios and two 192-day shortage and war campaigns. All scenarios developed power or processed food using available labour and supplies.
- [ ] Remaining validation includes full powered production with local freight across additional maps and the source of large-world tick variation. [Expansion report](UNTAMED_STATUS.md)

## 0.13.0 · The Untamed World

[Food and Survival checklist and verification](UNTAMED_STATUS.md)

The v0.13.0 Windows build is playable. Two 144-day Industrial AI runs now verify staffed processing expansions. A controlled 384-person Age 16 colony grew to 401 with full meal coverage in both storage modes. Further work is tracked under [reproduction and continuation](UNTAMED_STATUS.md#reproduction-and-continuation).

## 0.12.3 · Auto work and the command interface

[Play on Windows](Play%20SOVEREIGN.cmd) · [Controls and screenshots from the Windows build](Docs/Graphics/Command/README.md)

- Auto work uses the saved `StaffManualConstruction` preference. Enabling it dispatches idle workers to eligible foundations immediately. The normal workforce review handles newly placed sites and free workers. Auto housing and manual orders remain independent. No campaign or preset migration is required.
- The title screen, nation designer, HUD and building catalogue use the new theme. The queue shows progress, crew sizes and waiting sites. The release gallery contains 1600×900 captures.
- Debug build, Windows x64 export, Administration checks, mining-town checks and Ages story passed. The release package matches all 281 technology definitions.
- In an isolated profile run `--headless -- --smoke` to exercise the HUD toggle, save and reload, crew limits, held and reserved workers, locks and manual orders. A three-site test pauses administration before placement and verifies completion after resuming with both inventory settings.
- Run `--windowed --resolution 1280x720 -- --housing-check` to exercise actual button clicks at 85%, 100% and 110% interface scale. Run `-- --render-check --ages-ui-check` for Ages navigation or `-- --render-check --auto-work-demo` for the construction queue. All three passed on the release build.
- Local launchers point to `.tools/ages-0123`. Previous builds remain available. Binaries, the local shortcut, profiles and saves are excluded from Git.

## 0.12.2 · Architecture

[Play on Windows](Play%20SOVEREIGN.cmd) · [Designer and all ten style groups](Docs/Architecture/README.md)

The catalogue contains 57 styles with stable numeric IDs, including 50 additions. The style picker supports filtering, rotation and Age previews. Seeded nation generation uses a separate random stream for styles. Existing preset, campaign and building fields are unchanged.

- Verified the compiled v0.12.2 executable through its shortcut target. The smoke and architecture checks passed, the release assembly contains all 281 technology definitions and the captured early and late previews show the supported flagpoles.
- The Windows x64 export lives at `.tools/ages-0122`. Local executables, the shortcut and isolated test profiles stay outside Git. The previous releases are still in their own folders.
- Run the game with `--headless -- --smoke --architecture-check` in a test profile to check filtering, preset and campaign round trips, seeded roster coverage, 2,280 model builds and unique home and hall geometry across 57 styles.
- Use `--windowed --resolution 1600x900 -- --render-check --style-atlas=<folder>` to reproduce the ten boards. Use `--render-check --designer --architectural-preview --style=Persian --preview-age=16` after the engine argument separator for a single preview.

## 0.12.1 · Seasons and soldiers

[Windows launcher](Play%20Ages%20of%20Humanity.cmd) · [Gallery and audio](Docs/Graphics/Field/README.md) · [Changes](CHANGELOG.md)

The new presentation is in the Windows package at `.tools/ages-0121`. The 0.12.0 build remains at `.tools/ages-012`. No simulation rules, campaign formats or custom presets changed.

- Compiled the debug game and exported Windows x64. Ran the packaged smoke suite outside the checkout with a separate profile. Verified voice selection, equipment-specific launch and hit cues, rifle reloads, pause, cleanup and unchanged saved state.
- Verified the 281-technology catalogue in the release assembly. The Ages forces, integration and story checks passed. The story check reached its ending on day 250.
- Checked 73 new WAVs for format, peak levels and duration. The flag bearer uses six new combinations of existing lines because the new recording was unavailable.

## 0.12.0 · The Ages of Humanity

A0 through A10 are implemented locally. [Play the Windows build](Play%20Ages%20of%20Humanity.cmd) · [Release ledger](Docs/Ages/Progress.md) · [Guide](Docs/Ages/README.md) · [Reproduction, validation and performance limitations](Docs/Ages/Testing.md).

All 281 authored technologies completed in both inventory models across 82 controlled starts. A five-founder replay reached Transcendent on day 214 and won on day 250. The release replay retained all nine Timeless checkpoints apart from the schema number and reproduced all three logs byte for byte. The separate build lives in `.tools/ages-012`. The reference and regular installation remain independent. No subsequent expansion was started.

## 0.11.277 · Frame pacing and large crowds

**Release scope.** The P1–P6 implementation and Living World C measurement pass are complete for the scenarios below. Windows Release is installed at `.tools/supply/SOVEREIGN.exe`. The game still runs every authoritative citizen, movement, economic and political decision. The simulation worker experiment remains a test fixture. Godot Compatibility exposes native rendering here. Separate GPU execution time was unavailable.

**Windows results.** See [frame and save tables, limitations and commands](PERFORMANCE.md) for both series. The 5,074-person mature camera path sustained 4× at native 1080p. The initial Ultra series recorded 58.3 FPS. Alternating exports recorded 81.3 → 85.6 FPS, with considerable variability. Median p95 frame time fell from 22.60 to 20.14 ms in the latter series, while median worst save frame rose from 212.8 to 267.4 ms. On the default High preset the same route recorded a median 89.0 FPS at 3.998× (88.3–89.1 FPS). The stationary 5,000-person synthetic opening reached 90 FPS at 720p, with body buffer transfers down from 529 to 379 KiB per frame. The 50,000-person strategic trial reached 46.9 FPS at 0.999×. 20× and 50× reached 19.81× and 47.49× on a 500-person synthetic start.

**What changed.** The game charges elapsed time at the previous speed, retains outstanding ticks through pauses and yields between ticks after 12 ms of catch-up. Unit detail totals and phase upload counters now reconcile. Shared animation math, exact height lookups and more closely sized instance buffers reduce repeated work. `Tests/Measure-Scale.ps1 -Checkpoint .tools/p275/real.json.gz -MovingCrowds -IncludeSmall -Seconds 5 -Repeats 1 -Maximum 5000` passed on the installed version at 500, 1,000 and on the mature campaign.

**Correctness on the installed revision.** Release console, Debug Godot and Windows export built. All of the following passed. The comparison jobs ran outside performance measurements. Reproduce with `dotnet .tools/candidate/SimulationChecks.dll` followed by the arguments below. Test folders should be new for each replay.

- The default checks, `--foundations`, `--late-campaign`, `--living-world`, `--administration`, `--governments`, `--political-transition`, `--family-crossings`, `--rail-weather`, `--naval-relief` and `--company-routes` passed. Naval relief delivered 7.4 food under blockade. Rail freight diverted in a storm. The company found the seventh depot when the others were locked.
- `--administration-soak` and its `--transfer` variant each ran 1,344 ticks with 20 nations. They finished 3 / 2 homes, moved 139.27 / 110.93 freight, delivered rations on 61 / 57 ticks and peaked at 33 / 34 vacancies. Peak queues were 71 / 74 with oldest waits of seven ticks. `--mobile-siege` exercised eight marches, four pauses, 35 deliveries and 24 days of occupation over 48 days. No missed meals. All reloads matched.
- `--campaign-story <dir>` reproduced 12 byte-identical campaign files through day 160. `--campaign-access <dir>`, `--campaign-overrides <dir>` and `--frontier-replay <other-dir>` passed, including all six Frontier branches.
- `--campaign --seed 42 --size Standard --nations 3 --days 30 --all-ai --diplomacy --reconnaissance --local-stores --compare` verified 3,360 ticks. `--campaign --resume .tools/p275/local.json.gz --days 4 --compare` verified 448 ticks. Adding `--compare` to the [5,000-person opening](PERFORMANCE.md) verified 1,120 ticks and reproduced the original compressed checkpoint.
- `--save-interruption` covered partial, flushed, published and full-disk failures in both save formats with restart, retry and continuation.
- Godot `--headless --path . -- --smoke`, staged and installed headless smoke and installed windowed `--smoke` passed. At 1280×720 `--housing-check` covered both inventory models and three HUD scales, the thirtieth company, speed switches, overlays and pause, terrain heights, instance buffer shrink and growth, observer visibility and identical campaign state across five presets, three viewpoints and 30/120 FPS caps. Matching `--render-check --march --output=<png>` images had identical SHA-256 starting `EE9902D343F0` on both builds.

**Limits and next checks.** The 60 FPS target is attainable on this machine but not a minimum. Synthetic scale tests were short and large openings still struggle with first rest. To investigate remaining stalls, use the city commands in PERFORMANCE.md in alternating order, compare the first day separately from later days, then repeat for a longer period with identical day and save counts. Trace daily Strategy, settlement links, thumbnail readback and snapshot copying together. Continue using disposable copies. Keep the 1,066-year source unchanged.

## 0.11.276 · Reusable autosave buffers and archive checks

**P5.** Each large map now rents a private staging array. Its writer uses only the filled rows, clears the array on return and reuses the assembled state on retry. The 6,429-person fixed-tick test no longer caused an extra full collection. Median main-thread capture against the original build fell from 15.76 to 8.13 ms on day 1,146 and from 17.21 to 16.11 on day 1,494. The second set's ranges overlap. See [the measurements](PERFORMANCE.md).

**Archive check corrected.** The original and candidate binaries both rejected the same disposable day-1,146 input. It was version 23 and loading migrates housing districts to version 24. `--archive-slot-check <copy>` now checks for an explicit legacy header, writes the newly loaded state to a temporary reference before capture and verifies every byte of the restored world. Same-version inputs keep the original comparison. A fresh library found the correct slot, thumbnail and tick in all three cases. The day-1,494 and day-25,585 (1,066-year) inputs matched their own uncompressed bytes. Their load times were 727 and 4,718 ms. Legacy day 1,146 took 542 ms. None of the original checkpoints was advanced.

**Regression checks.** `--save-interruption` passed partial, flushed, published and full-disk failures in both formats, with restart, retry and continuation. `--administration` covered roster edits and repeated snapshot access. `--isolation-check .tools/p275/real.json.gz` matched all 224 ticks and the final save with two queued frames maximum. This single run took 1,284 ms serial and 1,143 ms isolated. The [prototype](PERFORMANCE.md#isolated-simulation-experiment) does not establish lower input latency in Godot. The game keeps a single simulation owner.

## 0.11.275 · Crowd movement, daily work and save capture

**P3, P4 and Living World C.** Compared 0.11.274 against this revision in Release. All 22 candidate runs across seven workloads produced byte-identical compressed checkpoints against the original. In alternating trials, the median time for 896 ticks fell from 5.57 to 4.94 seconds on day 1,146 and from 8.28 to 7.22 on day 1,494. The 5,000-person synthetic opening took 3.04 seconds for 1,120 ticks, down from 3.32. The earlier sequential series ran slower. Both sets, tail regressions and commands are in [the measurement record](PERFORMANCE.md). The 50,000 opening peaked at 2,565 replans with a 96-tick oldest wait, then drained. First rest remains a severe problem in that artificial crowd.

**Checks.** Release simulation and Debug game compiled. `--administration` caught a garrison move outside the traffic pass indexing an uninitialised obstacle list. Passing the movement context explicitly fixed it. Administration, route study, research freight and the Godot headless smoke check passed. The new checks compare hints against full scans, terrain samples, staffing and deliveries against the original queries and save capture against a live roster mutation.

**Next in this update.** Investigate the day-1,494 snapshot regression before finalising P5. Finish the installed build, P1, P2 and P6 graphics trials, replay comparison and interruption checks. The historical source campaigns have not been advanced.

## 0.11.274 · What happens after an independence vote

**Release scope.** Living World A, B, D, E and F and the nine original milestones have playable implementations and regression coverage. The release checks below passed. This assessment covers the documented scenarios. It does not certify every possible map or policy combination. Living World C and Administration P1–P6 remain paused by request. No optimisation changes or advancement of historical saves.

**Issues found and corrected.** A national average hid a regional shortage. A crewman from the capital also followed a departing ship into the new country. `ForecastIndependence` now shares the actual transfer roster, apportions legacy reserves and counts depot stock. In the 20-country scenario the town's five residents became six with the crewman, leaving four in the parent. Both stock totals matched the transfer into country 21. Viewing the forecast left the save unchanged. Transferred vessels drop the previous government’s repairs and defensive orders. On the first 1280×720 capture the rejection button was partly below the visible panel. The installed check now asserts that both actions fit. The political test prints the scenario’s selected seed, **2412**. The earlier entry had used the first candidate, 42, which is the seed for the separate Mossfield campaign.

**Verification.** 44 Release invocations passed on the final simulation code, including two archive checks and two all-AI comparisons. After adding stricter assertions for the grain totals, the political, connected Frontier and Living World suites passed again. Debug and Release compiled cleanly with .NET 8. The Windows game is in `.tools/supply/SOVEREIGN.exe`. Use **Play SOVEREIGN.cmd** from the project folder to launch from source.

| Area | Observed results |
| --- | --- |
| M1, Living World A | Movement, gates, groups, camera controls, save interruption, private observation and government presets passed. All 144 governments, 576 signatures and 3,614 combinations passed. Standard seed 42 grew from 15 to 52 in 30 days. Huge seed 2412 grew from 100 to 202 in 12 days. Both matched daily reloads under fog with diplomacy and local stores. |
| M2 | The five-worker mining replay matched the earlier day-145 save. Four additional governments repeated the mining-to-farming change and 570 reloads. |
| M3, Living World B | An army completed 48 days with 35 deliveries and no missed meals. In six ordinary 20-nation starts under fog, 53 wars included six multi-defender wars. One ally left on day 84. Its principals made peace on day 91. No starvation deaths in these six runs. |
| M4, Living World D3 and E3 | Household, commercial freight and relief checks passed. A three-generation family replay matched 32 daily reloads. The blocked family and its two reserved beds survived the eight-day maritime interruption. |
| M5–M6, Living World D1–D2, E1–E2 and E5 | All six [Briar Crossing branches](Docs/Campaign/Briar-Crossing.md), four day-37 replies and the separate political crisis passed. Councils, intelligence, historical comparisons, treasury, mediation, independent peace and the retirement of outstanding motions passed. |
| M7, Living World E4 | Research freight, monument custody, naval repairs, blockade relief, island settlement, a return voyage and the next generation on day 166 passed. |
| M8 | A factory made ten steel batches by day ten after the train delivered 44 fuel. The 72-day international service, floods, diverted freight and interrupted signals passed. In a fresh 800-day game seed 19 opened a 186 m line on day 616 and paid for six food on each of days 678, 760 and 763. Earlier comparisons on the rail build found no international line on seeds 58 and 2412. |
| M9, Living World F | [Mossfield](Docs/Campaign/README.md) reached day 160 with 88 residents and 263.3 points. All twelve files matched the earlier record byte for byte. The manual branch, extra shipping permit, victories, loss and continuation passed. Separate fresh libraries reopened day 1,494 and day 25,585 exactly. Plain and compressed saves recovered from interrupted writes and simulated disk exhaustion. |

**Windows.** Godot 4.4.1 .NET passed project, staged export, installed headless and installed windowed smoke checks. The installed 1280×720 housing check passed with both inventory systems and the last button in a 30-company list at 110%. Eleven captures were inspected. The [vote](Docs/Campaign/Briar-vote.png) follows recorded scenario orders. The council uses a disposable day-123 story save and an added rationing proposal. The other captures are demonstrations or staged checks. The household, seller, railway, negotiation, successor standings, vote and council were 1280×720, repairs and the standings selector 1440×900, economy 1920×1080 and population density 2560×1080.

**Replay from PowerShell.** These commands run the main suites and connected campaigns separately. Each scenario uses a fresh directory. The local archives and the exported game are outside Git.

```powershell
$run = Join-Path '.tools' ('gameplay-' + [guid]::NewGuid().ToString('N'))
dotnet build Tests/SimulationChecks.csproj -c Release -o "$run/checks"
$checks = "$run/checks/SimulationChecks.dll"
dotnet $checks
foreach ($test in 'foundations','late-campaign','living-world','administration','governments','political-transition','naval-relief','rail-weather','family-crossings','town-governments','island-replay','observe-coalitions','export-opening') {
    dotnet $checks "--$test"
    if ($LASTEXITCODE) { throw "Failed $test" }
}
dotnet $checks --frontier-replay "$run/frontier"
dotnet $checks --campaign-story "$run/story"
dotnet $checks --campaign-access "$run/story"
dotnet $checks --campaign-overrides "$run/story"
dotnet $checks --mining-town "$run/town.json"
dotnet $checks --campaign --seed 42 --size Standard --nations 3 --days 30 --all-ai --diplomacy --reconnaissance --local-stores --compare --output "$run/standard.json"
dotnet $checks --campaign --seed 2412 --size Huge --nations 20 --days 12 --all-ai --diplomacy --reconnaissance --local-stores --compare --output "$run/huge.json"
```

**Remaining evidence.** The prepared drought and blockade establish that the AI can resolve these situations. Their frequency in ordinary campaigns remains unmeasured. For further playtesting, retain independent unmodified openings and record the starting population, local coverage, available ports and sighted enemies before interpreting a missing split or dispatch. Physical non-US keyboard testing from Q6 remains outstanding. The [scope table](#current-scope-and-next-checks) distinguishes these limits from paused performance work.

## 0.11.273 · Local food, flooded railways and harbour defence

**Living World B, D, E and F and M2–M8.** Workers in local storage games now use their town’s served meals for grievances. A failed food charter can lead to a new movement. A vacant governorship or lost electorate ends its mandate. Cession clears the old dispute. During reunification the former state's outstanding league matters are closed without payment.

**Political checks.** In the prepared Frontier drought on seed 2412, AI governments recognised independence on day 14 and reunited on day 28 after votes of 80–0 and 1–0. All 80 original district residents survived and 31 daily reloads matched. The initial third-party test lacked a funded league. The corrected `--political-transition` passed including a pending relief vote, a region without food, a controlled military refusal, five days of resistance, armed separation and peaceful withdrawal. These choices arose from staged conditions. They give no estimate of their frequency.

**Local government.** In `--town-governments`, four further five-worker openings switched from mining to agriculture and reached town rank on day 177. Monarchy and Theocracy retained their appointments. Pirate Republic and Mining Syndicate changed governor on days 186 and 190. The four runs matched 570 daily reload comparisons. The day-145 Commonwealth save in `--mining-town` still matches the earlier Ashforge file byte for byte.

**Connected campaign.** `--frontier-replay` completed six branches with zero deaths, two concessions and four recognised states. Each one-farm run also tested two actual replies to the new government on day 37. The seller began under its reserve. Refusal left the other suppliers to deliver 360 food. Acceptance in the trade branch shifted 30 of that 360 to the old government. In the disputed branch it never met the reserve. All four replies matched twelve daily reloads each. The new reserve display is seller-only. Debug Godot checked the pending offer and the signed contract at 1280×720.

**Naval and industrial.** `--naval-relief` verified five wood spent to restore 37 hull points with both stock systems, interruptions, supervision, AI reserve protection and paid construction. In the staged Large Archipelago blockade under fog, a warship lifted the blockade, a ship delivered 7.4 food and both returned by day six over a 175 m route. The independent `--island-replay` passed through day 166. In `--rail-weather`, two floods interrupted exports over 18 days. Three deliveries by train and 18 by land yielded 17 in duties. With land haulage unavailable, a ship took 496 ticks in calm weather and 504 in a storm. Loaded replays, permit loss and return without payment passed. `--rail-investment` ran 72 days with paid repair.

**Next.** Check the player’s view of a split, the exported Windows game and the combined campaign and save regressions. Optimisation and checkpoint advancement remain paused.

## 0.11.272 · Food and shelter during a naval blockade

**Living World D3, E3 and M4/M7.** Reproduced a lost booking when two blockades closed the only usable ports. The isolated Release `--family-crossings` check now keeps two beds reserved through eight days, transfers 7.8 food from an actual loaded ship and lands the parent and child at the original home when only the receiving berth reopens. Daily reloads and arrival matched. The fixture places hostile ships after boarding. It also tests paused automation, separation and foreign orders. Debug `--render-check --journey-check --family-aid` exercised the new order and cancellation at 1280×720. The optional relief ship ID is omitted on existing bookings. No version bump.

**Next.** Check political transitions and alternate governments, rail weather and naval AI. Run the connected campaigns and Windows export on the combined build. Optimisation and historical saves remain paused.

## 0.11.271 · National overview warnings and pending key swaps

**Administration and Quality of Life.** All six tracked sections have implementations and passing checks. The remaining device check is a physical non-US keyboard. P1–P6 and Living World C remain paused. Campaign data, nation presets, simulation rules and historical checkpoints are unchanged.

| Section | Evidence for 0.11.269–0.11.271 |
| --- | --- |
| Q1 Housing | The installed game accepted real viewport clicks, drags and interrupted releases at 85%, 100% and 110% UI scale with both inventory modes. The simulation checks included independent towns, migration, construction costs and paid sites across a reload. |
| Q2 Companies | The last management button in a 30-company roster was reachable at 110%. Recruitment limits, replacement, loss of barracks, travel, transferring members and merging under fire passed. |
| Q3 Supply | The supply planner selected a reachable seventh depot when six warehouses were behind walls. The moving siege completed 48 days with 35 deliveries and no missed meals. Starvation, unpaid military upkeep and combat had distinct reports. |
| Q4 Workforce | Both 20-nation scenarios passed, including the political transfer. Opening staff limits, protected cargo, worker filtering and returning a worker to automation passed. The manual campaign branch matched 48 daily reloads. |
| Q5 Overview | `View/AdministrationPanel.cs`, `View/OverviewCheck.cs` and `View/CapitalRecoveryPanel.cs` cover severity, early reporting, source identity and keyboard navigation. Before the fix, acknowledging one of two deliberately identical equipment notices hid both. The new test kept the second notice unread. The 500-report case checked the last row on page 21, undo, search, drill-down and mixed Latin, Greek and Cyrillic names at 1024×600 and 1280×720. A displaced government showed a red Urgent report and opened restoration. |
| Q6 Controls | `View/RtsControls.cs` and `View/KeyboardLayoutChecks.cs` now preserve the proposed swap through a conflict preview, Escape, both tabs and a layout change. The previous build lost the proposal after Check key. The installed editor passed at 1280×720, 1440×900, 1920×1080 and 2560×1080. Windows used a US layout. Alternate key labels and viewport events were simulated. Physical AZERTY and QWERTZ devices remain unverified. |

**Verification.** The eleven Release runs in 0.11.270 plus default, foundations, late-campaign and a 30-day seed-42 daily reload comparison all passed on unchanged simulation code. The twelve campaign files and the day-145 Ashforge save matched the reference bytes. Debug, staged Windows and installed headless smoke passed. The installed game also passed windowed smoke and the housing input check. This build is at `.tools/supply/SOVEREIGN.exe`.

**Repeat the new checks.** Run from the repository root after building the Windows game. These tests use temporary campaigns. The shortcut test uses a temporary preference file. The 0.11.268 section below lists the broader simulation checks.

```powershell
$game = '.\.tools\supply\SOVEREIGN.console.exe'
$out = Join-Path $PWD ('.tools/controls-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $out | Out-Null
& $game --audio-driver Dummy --resolution 1280x720 -- --housing-check
& $game --audio-driver Dummy --resolution 1024x600 -- --render-check --overview-check "--output=$out/overview.png"
& $game --audio-driver Dummy --resolution 1280x720 -- --render-check --restore-seat-check "--output=$out/seat.png"
& $game --audio-driver Dummy --resolution 1280x720 -- --render-check --keyboard-layout-check --preview-azerty --preview-modifier "--output=$out/keys.png"
& $game --audio-driver Dummy --resolution 1440x900 -- --render-check --keyboard-layout-check --preview-azerty --preview-swap "--output=$out/swap.png"
```

## 0.11.270 · Try group shortcuts without issuing orders

**Q6.** `View/RtsControls.cs` now uses the same modifier and classic speed rules in gameplay and the editor. `View/KeyboardLayoutChecks.cs` checks six single and combined modifiers, Alt recall after a swap, repeated key labels and a three-field legacy settings file with keypad speeds. These checks use isolated preferences.

**Windows.** Debug and Release built cleanly. Project, staged and installed headless smoke tests passed, as did the windowed smoke test. The installed editor passed viewport checks at 1280×720, 1440×900, 1920×1080 and 2560×1080. Six more installed captures covered housing plots, replacements, supply delivery, opening crews, filtered workers and the 500-alert overview. The 1280×720 housing check passed with both inventory modes, three UI scales and the last of 30 long company names reachable at 110%. The current Windows layout was US. Alternate legends were simulated.

**Gameplay.** All eleven Release checks passed, including 20-nation administration with and without a transfer, company routes, moving supplies, the 48-day siege with 35 deliveries and no missed meals, shelter, the Ashforge town and the three campaign story checks. All twelve campaign files and the day-145 town matched the reference bytes. No save or simulation changes. Next check acknowledgements for companies with identical equipment alerts and the urgency text on the national overview.

## 0.11.269 · Keyboard labels that follow your layout

**Q6.** The pause menu and editor now refresh with the HUD. The label preference is per user and defaults to Auto for older settings. The selected group, speed mode and proposed swap hold their physical IDs across a layout change. Controls are reachable with keyboard focus. The campaign schema and simulation are unchanged.

**Evidence.** Debug compiled cleanly. The 1280×720 Godot run with `--render-check --keyboard-layout-check --preview-azerty --preview-swap` passed the existing group checks and the new viewport test. Tab and Enter reached the shortcut editor and a group binding. An AZERTY conflict retained its assignments through a switch to QWERTZ. Applying the swap, reloading preferences, comparing the HUD hint, changing speed, rejecting AltGr and resetting all passed with identical campaign data. This used Godot-generated input and simulated alternate key legends. The actual Windows layout was US. A non-US hardware run is additional verification. Q6 does not prescribe a particular physical device. Next exercise modifier combinations in Check key, publish the Windows build and verify the installed controls.

## 0.11.268 · Windows build and gameplay verification

**Release.** Gameplay through `711faa7` is installed at `.tools/supply/SOVEREIGN.exe`. This entry records the verification. All 38 simulation runner invocations passed on the release code. Debug and Release compiled cleanly. The project, staged export and installed game passed their headless smoke checks. The installed game also passed a windowed smoke check with live camera polling, typing, control remapping, display modes and campaign recovery. P1–P6, Living World C and historical checkpoint advancement remain paused.

| Scope | Evidence |
| --- | --- |
| Q1–Q3 | Housing access, material delivery, recruitment and company routes passed. A mixed company merged under fire with supplies running and paused. A 48-day siege had eight marches, four pauses and 35 deliveries without a missed meal. |
| Q4–Q6 and Living World A | A staffed market opened with saved limits after a manual build, including a reload while hauling. Two workforce tests covered 20 nations with and without a political transfer. The day-99 campaign branch matched 48 daily reloads. Rail shortcuts, swaps, groups and speed controls passed live input checks. |
| Living World B and D | Six 120-day Huge games with 20 nations under reconnaissance produced 25 defence agreements and 53 wars. Six wars had several defenders and one ally negotiated an early exit. In seed 2412 the ally proposed terms on day 83, left on day 84 and the principals fought until day 91. No starvation deaths were logged in those six games. Controlled cases included occupation, leadership changes, secession, relief and exile. |
| Living World E and F | Six Briar Crossing branches passed. Three generations of one family matched 32 daily reloads. In the separate weather scenario a parent and child stayed together through successive warnings, rebooking, a change of government and the election of a new governor. |
| M1–M2 | An ordinary five-person player opening founded Ashforge around a mine and elected two governors. Its day-145 save matched the previous build byte for byte. All 110 daily comparisons from the founding checkpoint matched. |
| M3–M5 | Gate and formation movement, military supply, negotiated passage, two defending allies and settlement transfer passed. Extending a freight permit in a player branch added two sea deliveries and 12 food. |
| M6–M7 | 144 governments, 576 signature traits and 3,614 combinations passed. Tested succession, history, a loaded island voyage, blockade relief, a naval AI crossing and return and settlement of Juniperhaven. |
| M8 | Two unassisted starts used a Standard continent, three computer nations and five people each. Through day 550 seed 2 delivered 922 fuel by rail and paid for five repairs. A connected factory made 62 batches versus 58 in the closure branch. Through day 800 seed 19 built 186 m of international track and delivered 18 food by train in three paid loads. The prepared three-year iron service is a separate test. |
| M9 and compatibility | The [player story](Docs/Campaign/README.md) reached day 160 with 88 residents and 263.3 points. All twelve files matched the earlier story. Interrupted writes and recovery passed for plain and compressed saves. Fresh libraries loaded the original day 1,494 and day 25,585 archives. Both source hashes matched the prior record. |

**Installed interface.** Sixteen captures covered opening staff, town jobs and history, shortcut conflict and group views, company supplies and merger, international and domestic rail, repair supplies, allied relief, education, permit renewal, research loads, a separate truce and evacuation. Eleven ran at 1280×720, three at 1440×900, one at 1920×1080 and one at 2560×1080. The alternate-layout inputs were simulated. The two keyboards reported by Windows use US layouts. See [scope and next checks](#current-scope-and-next-checks) for the limits of these results.

**Repeat the checks.** Run in PowerShell from the repository root. The last replay uses a local university checkpoint from an earlier release. Leave that replay out on a fresh checkout without the file. The two older archive imports and Windows tests are separate.

```powershell
$run = Join-Path '.tools' ('gameplay-' + [guid]::NewGuid().ToString('N'))
dotnet build Tests/SimulationChecks.csproj -c Release -o $run
if ($LASTEXITCODE) { throw 'Test build failed' }
$runner = Join-Path $run 'SimulationChecks.dll'
function Invoke-SovereignGameplayCheck {
    dotnet $runner @args
    if ($LASTEXITCODE) { throw "Failed $args" }
}
Invoke-SovereignGameplayCheck
$checks = @(
    'opening-crew', 'export-opening', 'industrial-opening', 'station-links', 'industrial-fuel',
    'rail-investment', 'weather-shelter', 'research-freight', 'family-crossings', 'flood-relief',
    'freight-routes', 'social-policy', 'capital-recovery', 'administration', 'foundations',
    'living-world', 'late-campaign', 'observe-coalitions', 'supply-merge', 'mobile-siege',
    'company-routes', 'administration-soak', 'grain-partners', 'coalition-wars', 'allied-relief',
    'generations', 'governments', 'access-replay', 'island-replay'
)
foreach ($check in $checks) { Invoke-SovereignGameplayCheck "--$check" }
Invoke-SovereignGameplayCheck --mining-town "$run/ashforge.json"
Invoke-SovereignGameplayCheck --administration-soak --transfer
Invoke-SovereignGameplayCheck --save-interruption "$run/save-recovery"
Invoke-SovereignGameplayCheck --frontier-replay "$run/frontier"
Invoke-SovereignGameplayCheck --campaign-story "$run/story"
Invoke-SovereignGameplayCheck --campaign-access "$run/story"
Invoke-SovereignGameplayCheck --campaign-overrides "$run/story"
Invoke-SovereignGameplayCheck --industrial-replay .tools/ports25158/day-000366.json
```

## 0.11.267 · Plan staff before a workplace opens

**Administration Q1/Q4–Q6 and M1–M2.** Builder limits still apply during construction. A separate optional order on unfinished workplaces becomes the operating range once when construction finishes. A default range removes the order. Unchanged projects keep the old behaviour, with no new field written. Transfer clears the order. Assignment remains subject to the normal food, job, gathering, reserve, manual and pause rules.

**Checks.** `--opening-crew` passed with both national stores and local inventories. One manually assigned builder constructed a market while administration was paused. The saved local branch resumed with the worker carrying supplies. The market opened with the requested one-to-two staffing range. It waited through the pause and a crew lock, then accepted two workers. Checks also covered invalid limits, another nation, a handover, default restoration, a detached snapshot and deterministic completion. The 1280×720 editor passed linked sliders, zero cap, reset and reopening. The project smoke test passed. Next finish Windows and full regression verification and record any issues.

## 0.11.266 · Local jobs, commuters and town history

**Q4–Q5, M2 and M6.** The town report follows real workplace and home links. A worker based elsewhere does not count as a local resident. A person with no home is listed separately. History follows settlement IDs through renaming. Governor events use the locality in the related field. The reports are restricted to the owner and unrestricted spectator. They add no saved state.

**Ashforge.** `--mining-town` starts seed 42 with national stocks, diplomacy and the Commonwealth. Three nations have five residents each. This is a recorded player strategy, with no grants, placement overrides or population changes by the test. Builders completed an iron mine 43.6 metres from the capital. Automatic housing and paid building orders led to a hamlet on day 35, a mining specialisation on day 37, a village on day 53, mixed employment on day 59 and farming on day 71. At town rank on day 131, 76 residents included 30 local workers and six commuters working elsewhere. The first election selected citizen 222. Citizen 232 took office on day 141. The two share the name Bram Lark. All 110 daily comparisons from the founding save through day 145 matched.

**Reproduction.** Add a new output file to `--mining-town`, for example `--mining-town .tools/ashforge-new.json`, to save day 145. In Godot pass `--render-check --campaign-save=.tools/ashforge-new.json --town-records-check` and optionally `--town-history`. The 1280×720 jobs and 1440×900 history screens passed staffing navigation, paging, biography and unchanged save checks. Next separate the opening workforce plan from builder limits and repeat the release checks.

## 0.11.265 · Swap keys and check alternate layouts

**Administration Q6, Living World A2 and M1.** Conflict recovery works with both the dropdowns and press-to-bind. Exchanges require a free previous key and a valid destination for both assignments. The existing per-user file stores group and speed changes together. No campaign migration.

**Evidence.** Debug compiled without warnings. A real 1280×720 window passed `--group-keys-check` with and without `--preview-swap`. The latter shows a draft conflict between Groups 1 and 2. The check used an isolated preferences file, exchanged two groups, exchanged speed controls, remapped Faster and Group 3, reopened the file, issued orders and restored defaults. It covered typing, AltGr, focus loss, echoes, cancellation, reserved positions and repeated simulated AZERTY and QWERTZ labels. Both devices reported by Windows have US layouts. Physical non-US hardware remains untested. All 36 simulation checks passed on the current gameplay code. Next follow a mining community from an ordinary start and refresh the Windows build.

## 0.11.264 · International freight from ordinary starts

**Living World A/D and original industry, trade and diplomacy milestones.** A funded buyer with rail technology and non-negative trust can offer a year of grain purchases and two years of access. The buyer must be able to cover the daily price for every lot plus its reserve. Emergency shipments retain their short term. An importer may prefer a nearby staffed terminal. The seller needs actual sight, a surveyed pass, a contract and live passage. An optional saved signal request holds no supplies or money. The AI can move missing locomotive materials to a working station.

**Evidence.** In `--export-opening` three computer nations started with five people each on seed 19, Standard continent with reconnaissance, local stores, currency, seasons and diplomacy. No stations, agreements, orders or extra stock were supplied. The Crimson March financed 186 m of track to Aurelia on day 616. A train loaded six food on day 677, paid out four gold on day 678, and delivered again on days 760 and 763. Reloading mid-journey matched. Through day 800 the first service delivered 18 food. This is evidence for one start. Without waiting for a free signal the same start built the line but recorded no paid train trips.

**Checks.** Foundations covered waiting, revocation, timeout, single dispatch and round-trip costs after reload. The prepared three-year service delivered 21, 18 and 15 iron and funded repairs. Grain partners, industrial fuel, station links, weather shelter and investment refusals including a paused administration passed. For another seed run `--observe-exports 58 650 Standard true`. Next check keyboard conflict resolution and run the broader release checks.

## 0.11.263 · Keep checking for shelter through a warning

**Living World D3/E3/F1 and Administration Q4–Q6.** The saved daily order is optional and belongs to one forecast. It honours the Administration pause, protected jobs, whole household reservations and safe walking paths. It expires with the warning. The individual Evacuate button still works immediately. A newly threatened destination now invalidates a family’s walk before arrival. No change to old saves with no order.

**Evidence.** Release and Debug compiled cleanly. The 1280×720 Weather panel enabled and stopped the order, evacuated a family and followed their journey. `--weather-shelter` tested the first flood, simultaneous danger at the destination, rebooking and a later wildfire after the flood ended. In a controlled branch the same parent and child waited for new housing, left at the daily check and kept both beds through an appointment and a change to an elected governor. Interrupted runs matched, including before departure. Paused and cancelled branches stayed home. Living World and generations passed.

**Export baseline.** Added `--observe-exports 58 650 Standard true` to follow real contracts and station eligibility without issuing orders. On 0.11.262 the first 550 days had ten financed seller/buyer days with both ends staffed, one day with a visible destination and no valid survey. Both paths on that day crossed steep terrain. With the new weather behaviour, eight such staffed days occurred through day 650 and none coincided with visibility. Next address freight destination choice, scouting, surveys and delivery, keeping the same legal limits.

## 0.11.262 · Windows release and gameplay checks

**Build and scope.** The Windows game in `.tools/supply/SOVEREIGN.exe` includes gameplay through `333e3dc`. This entry updates documentation. Use **Play SOVEREIGN.cmd** or the installed executable. Administration Q1–Q6, Living World A–B and D–F, and M1–M9 remain the active scope. No optimisation, profiling or historical checkpoint advancement. The earlier percentage was an estimate. The [scope table](#current-scope-and-next-checks) records open checks.

**Regression results.** The Release test build and Debug project built with zero warnings and errors. All 35 main runner invocations passed, plus four further industrial campaigns and two archive imports. Project, staged export and installed game passed their smoke checks. Twelve installed checks passed across 1280×720, 1440×900, 1920×1080 and 2560×1080, covering keyboard bindings, company supply, merger, separate truce, allied relief, household education and shelter, permit renewal, research loads, international rail, local connections and repair parts. Each check used one resolution.

- **Administration.** The 48-day siege included eight marches, four pauses and 35 deliveries without missed meals. Loaded company mergers matched under fire with resupply running and paused. Both extended workforce checks passed, including the political transfer variant. Physical non-US keyboard testing remains open.
- **Living World.** Six 120-day Huge games with 20 nations, reconnaissance, diplomacy and no forced wars recorded 25 defence agreements, 53 wars, six wars with several defenders, one separate exit and no recorded starvation deaths. Seed 2412 reproduced the day-83 offer, day-84 exit and day-91 peace. The six Briar Crossing branches, family rebooking, three generations, flood relief, sovereignty changes and the saved campaign all passed.
- **Original milestones.** All 144 governments, 576 signatures and 3,614 combinations passed. [The player campaign](Docs/Campaign/README.md) again reached day 160, 88 residents and 263.3 points. Twelve saved files matched byte for byte. The day-99 manual branch matched 48 daily reloads and the longer permit moved 12 additional food. Plain and compressed saves recovered after partial, flushed, published and simulated disk-full interruptions. Fresh libraries reopened the unmodified day 1,494 and day 25,585 archives. The file hashes matched the earlier records.

**Ordinary industrial campaigns.** Each started with five citizens per nation, three AI nations, a Standard continent, diplomacy, reconnaissance, local inventories, currency, living communities and seasons. Each ran for 550 days. Fuel counts are unloaded train cargo. They exclude all road freight.

| Seed | Final residents | Station sites | Working lines | Fuel delivered | Repairs |
| --- | ---: | ---: | ---: | ---: | ---: |
| 2 | 836 | 5 | 2 | 1,014 | 4 |
| 19 | 800 | 3 | 1 | 307 | 1 |
| 42 | 813 | 0 | 0 | 0 | 0 |
| 58 | 825 | 6 | 3 | 1,728 | 1 |
| 2412 | 764 | 0 | 0 | 0 | 0 |

All six working lines were domestic. The separate prepared trade case began with stations and permission. The exporter paid for its track and engine, delivered 21, 18 and 15 iron by train in successive years, and paid for repairs. No unassisted international rail service was observed in the five ordinary games.

**Reproduction.** From the repository root in PowerShell, use a fresh runner and campaign directory. The longer observations can run independently.

```powershell
$run = Join-Path '.tools' ('checks-' + [guid]::NewGuid().ToString('N'))
dotnet build Tests/SimulationChecks.csproj -c Release -o $run
$runner = Join-Path $run 'SimulationChecks.dll'
dotnet $runner
foreach ($check in 'administration','station-links','weather-shelter','foundations','living-world','late-campaign','industrial-opening','rail-investment','observe-coalitions') {
    dotnet $runner "--$check"
    if ($LASTEXITCODE) { throw "Failed $check" }
}
dotnet $runner --administration-soak --transfer
dotnet $runner --frontier-replay "$run/frontier"
dotnet $runner --campaign-story "$run/story"
dotnet $runner --campaign-access "$run/story"
dotnet $runner --campaign-overrides "$run/story"
foreach ($seed in 19,42,58,2412) { dotnet $runner --observe-industry $seed 550 }
```

**Next verification.** On a physical non-US keyboard, use **Pause → Keyboard shortcuts → Check key**, inspect a labelled number key and a swapped letter, bind a speed and a group, apply, reopen and restore the original settings. For ordinary exports, start with seed 58 and record overlap among staffed stations, contractual demand, legal passage, track survey and visibility. Preserve fog and local costs. For weather, extend `--weather-shelter` across a second emergency and local leadership transition. Keep the historical saves untouched.

## 0.11.261 · Keep damaged railways supplied

**M4.2, M8.2, Living World E/F and Administration Q4–Q6.** In the 550-day seed 2 run on 0.11.260, both lines fell below 20% condition. Station 649 had no steel or tools nearby despite 132 steel and 110 tools nationally. Station 686 had no local tools despite 113 nationally. AI maintenance now uses the same physical deliveries as construction. The existing 35% maintenance threshold, material costs and staffing checks are unchanged. Commercial service still needs a viable contract window. Explicit orders carry an optional line ID and remain separate from automatic planning. The player authorises the repair after parts arrive.

**Results.** The first graphical check could place the order, but the simulation released the player’s worker on tick two. Fixed the automatic-only condition and advanced the simulation in the interface check. Release and Debug compiled cleanly. `--station-links` verified two tools from a distant depot, duplicate, altered and stale quotes, a foreign authority, paused planning, a closed line, the worker's release, a reload before and after pickup and exactly one payment. The 1280×720 project check followed the worker. Industrial fuel, rail investment, research and household shelter passed. Two runs of `--industrial-opening` agreed. Lines 800 and 840 opened on days 390 and 406. They were restored on days 452, 460, 527 and 540. Their trains delivered 481 and 533 fuel respectively. The first line served a power station that completed 75 cycles against 44 in the closure branch. No external supplies or opening orders. Twelve player campaign files remain identical.

## 0.11.260 · Evacuate families together during severe weather

**Living World D3/E3/F1, Administration Q5–Q6, M2.** The weather panel checks readiness without placing orders. The shelter plan gives households with children priority. A group larger than the usual six residents can travel as one wave. Co-residents must have a free adult and a safe path for everyone. Officers, workers on manual orders and people in transit stay on assignment. Parties stay together on foot, so an individual command or passenger train cannot leave dependents stranded. An optional weather ID and party leader link the residence moves until arrival. Existing migration saves need no conversion.

**Evidence.** Release `--weather-shelter` tested a parent and child sharing a two-bed house, a competing foreign reservation, a held parent, a closed shelter, replacement housing and identical reloads on both branches. Living World, generations and all three player campaign branches passed. All twelve campaign artifacts match the previous release. The 1280×720 project check opened Weather, evacuated both family members, opened their journey and returned to the forecast. The revised emergency decisions changed the later autonomous seed 2 economy. Two trains delivered 256 and 266 fuel by day 550, then both waited for repairs. Next trace the missing parts before changing maintenance.

## 0.11.259 · Connect trains to local workplaces

**Administration Q4/Q6, Living World F1, M4.2 and M8.2.** The new panel covers both ends of a domestic service, current stock, destination targets, demand, worker orders and building status. Local deliveries are independent walking routes. Pickups leave three units at a producing factory and the suggested fuel reserve at the receiving platform covers two departures at assignment. Subsequent timetable changes do not rewrite saved walking orders. No additional save state.

**Evidence.** Release and Debug compiled cleanly. `--station-links` used a staffed kiln route and foundry, protected held workers, supply assignments and army carriers, rejected duplicates and foreign commands, loaded 10 fuel from the receiving station, ended the route with a load on the road and observed steel production. A mid-trip reload matched. Industrial fuel, export investment, Administration and supply merger checks passed. Inspected the 1280×720 Godot view after opening, assigning, cancelling and navigating back. Next protect children during weather evacuation.

## 0.11.258 · A working railway from a five-citizen start

**M8.1–M8.2, Living World F2.** Five Standard continent campaigns with three AI nations, diplomacy, local stores, reconnaissance, currency, communities and seasons passed their day 366 checkpoint audits. The first 365 days yielded two stations but no lines. Follow-up tests retained the original opening and ran 550 days. Seed 58 had four station sites and no railway. Seed 2 had 833 residents, three stations and one working line.

**Evidence.** Run `--industrial-opening` with the Release runner. The Verdant League finished stations on days 379 and 435 and financed an 85.9 m railway on day 438. It opened on day 441. The first train carried 24 fuel on day 443. The save in transit matched uninterrupted play through unloading. The first observed delivery to mill 468 from station 857 was 10 fuel on day 445. The locomotive delivered 414 fuel in total. The mill received 219 fuel by road from the station, which also accepts other deliveries. It completed 191 more batches after the first handoff. Lifetime output was 450 batches with service and 428 in a separate branch closed with one legal order at completion. The difference applies to this campaign. No cargo attribution beyond observed transfers. Use `--observe-industry 58 550` for the contrasting seed. Industrial fuel, export investment, foundations, Living World and late campaign passed. Next expose the final delivery to the player in Railways.

## 0.11.257 · Bind and inspect keyboard shortcuts

**Administration Q6, Living World A2 and M1.2.** Added direct capture and a read-only key inspector. The editor and the loader share the same allowable keys. A typed character never substitutes for a physical position. Changes stay in the form until Apply. The game cancels capture before closing, losing focus or moving to another tab.

**Evidence.** Debug compiled without warnings. Smoke and the 1280×720 graphical check passed. The test detected the command and group assigned to a swapped letter, read an accented label behind a classic preset, selected punctuation by position, handled AltGr and repeats, cancelled on Escape and focus loss and reloaded F9. The Windows layout list included Australian English, US English and Japanese. A read-only check sampled physical scan codes on all three without changing the user's active language. Their ordinary letter and number mappings coincided. The hardware check remains open. Next follow the freight stations in continent seeds 2 and 58.

## 0.11.256 · Separate peace after a defence pact expires

**Living World B3–B4 and M5.2–M5.3.** Followed the ordinary campaigns through a real separate peace. The original six 120-day Huge campaigns produced no exits. In pooled seed 2412 the ally paid for service and lost receipts past its treaty term but the treasury stayed well funded. The decision now uses its own ledger after at least four recorded days. Weariness must reach 45. Service expense and receipt shortfall must each reach the gold reserve. The second figure compares receipts with the opening rate and does not establish causation. Strong trust, federation, an active alliance and relief missions prevent this new request. Protections and disputed occupations still bind. One optional offer flag carries the condition through counters and reloads.

**Matched evidence.** Repeated `--observe-coalitions` twice. Under fog with pooled stock and seed 2412, nation 3 proposed terms on day 83, nation 16 accepted on day 84 and war 28 continued until day 91. Reloading the pending offer matched uninterrupted play. Across the six 20-nation starts there were still 25 signatures, 53 wars and six multi-defender wars. One separate truce, no recorded starvation deaths. No prescribed dates, actors or war quota in gameplay. Coalition and relief tests passed including active obligations, renewed pact, high trust, private advice, payment and breach history. Living World, late campaign, all six Frontier branches and the player story passed. All twelve story files matched. The live 1280×720 embassy test opened the truce, cancelled, countered and settled. Next focus on remapping for alternate keyboards.

## 0.11.255 · Windows build and campaign verification

**Release evidence.** Gameplay through `36da573` is in `.tools/supply/SOVEREIGN.exe`. This entry updates documentation. The Release runner and Debug game compiled cleanly. Project, staged Windows export and installed game passed smoke tests. Eight installed interface checks passed across four viewport sizes from 1280×720 through 2560×1080. Checks cover control groups, following a carrier, rail advice, a defensive alliance, family languages, extending a permit, sending research supplies and transferring a loaded carrier.

**Combined verification.** All 26 runner invocations passed, including the default suite, Administration, the extended workforce run, Living World, foundations, late campaign, island and access replays, government compatibility, field supply, coalition, industrial, family and political checks. The government check covered 144 governments, 576 signatures and 3,614 combinations. All twelve player campaign files matched the previous release. The day-99 manual branch had 48 matching reloads. The permit branch delivered 12 more food. The six Briar Crossing branches covered negotiated trade and war, concessions and recognition.

**Autonomous campaigns.** `--observe-coalitions` repeated Huge 20-nation starts under fog, seeds 42, 2412 and 7193, with pooled stores and again with local stores and living communities. Across 120 days each there were 25 defensive signatures, 53 wars, six multiple-defender wars, zero separate withdrawals and zero recorded starvation deaths. Of 1,038 assessments on days 95–120, 1,001 lacked evidence for a dispute, 19 anticipated local iron and six cited purchases. No new declarations in that interval. Do not infer a required war frequency. Separate peace is demonstrated in the controlled scenario.

**Preservation.** Loaded fresh library copies of the day 1,494 and 25,585 slots and compared the entire state. Both matched and the original hashes were unchanged. Optimisation, profiling and long checkpoint advancement remain paused. The earlier informal percentage was not a verified requirement count.

**Resume.** See [current scope](#current-scope-and-next-checks). Rebuild with `dotnet build Tests/SimulationChecks.csproj -c Release -o .tools/next-checks`. Use `dotnet .tools/next-checks/SimulationChecks.dll` with one option per run. Start with `--supply-merge`, `--industrial-fuel`, `--research-freight`, `--rail-investment` and `--observe-coalitions`. The saved pre-fix university case is `--industrial-replay .tools/ports25158/day-000366.json`. Reproduce the island sample with `--campaign --days 365 --seed 58 --size Standard --nations 3 --geography Archipelago --all-ai --local-stores --diplomacy --reconnaissance --currency --communities --seasons --checkpoint .tools/next-islands58 --checkpoint-every 365 --audit-checkpoints`. Use a fresh output directory for each of 2, 19, 42, 58 and 2412. Check real inter-town demand and tariff eligibility before changing investment criteria. Use an alternate physical keyboard for the outstanding layout check if available.

## 0.11.254 · Keep supplies moving through a merger

**Administration Q2–Q4/Q6 and M3.2/M4.4.** Added an opt-out in the company merge dialog for eligible automatic food carriers. Both companies must have resupply enabled. Automatic deliveries keep the existing cart, stock, route and paid load. Paused orders are remapped without restarting them. Archiving removes stale paused references. Unloaded and manual assignments follow the existing release rules. The destination's personnel, history and limit remain intact. No save changes.

**Evidence.** `--supply-merge` started with a mixed infantry and archer unit, waited for actual enemy archer fire, merged into a second company and ordered the three soldiers to withdraw. The carrier had 5.2 food and delivered on tick 25 in both the active and paused branches. Both reloads matched. No missed meals. Full destination, player refusal, disabled supply, duplicate protection, control group and casualty checks passed. Mobile siege, company routes, Administration and its extended run passed. The 1280×720 project render pressed the confirmation and verified the original carrier arrived in the destination roster.

## 0.11.253 · Rail works and fuel deliveries

**Living World B/E and M4.1/M8.2.** AI track planning can stage distant, unreserved materials for a domestic or permitted export line. Freight orders carry an optional rail works flag. Available stock, access, food and finance checks still apply. Fuel deliveries now protect engine stock at stations. No rules or prices changed.

**Evidence.** `--industrial-fuel` begins with a kiln, foundry and two staffed platforms but no accessible tools at the planned origin. A low-stock branch declined rail. The funded branch sent one worker to a remote warehouse, built track, commissioned a train and brought fuel to the factory by rail and on foot. By day 10 the train had delivered 44 fuel and 10 steel batches had finished. The tool carrier was released. The save mid-haul matched. `--rail-investment` retained 21/18/15 annual train deliveries and paid repairs. Research, Administration and foundations passed. The five ordinary island runs on the initial 0.11.253 build were identical to 0.11.252 at day 366. No one built a platform. Most working industries were close to their suppliers or had full inventories. Keep these observations distinct from the controlled rail checks. Next exercise company merges while supplies are in the field.

## 0.11.252 · Supplies for industrial research

**Administration Q4, Living World B/E and M4.1/M7.1/M8.1.** Added industrial research deliveries using the existing freight and payment systems. The only new saved field is an optional project key on the order. Players confirm each material. AI takes a spare hauler only after checking the reserve and remaining ingredients. Research still spends the original full cost from stores near scholars.

**Reproduced and fixed.** Seed 58, day 366, nation 2 had 127 steel and 99 fuel but could reach zero steel and ten fuel. The old build made no advance in 32 days. Reopen the original snapshot with `--industrial-replay .tools/ports25158/day-000366.json`. The same AI discovered steam engines on day 375, rail engineering on day 381 and electricity on day 388. Each daily reload matched. `--research-freight` passed preview purity, reservations, pause before loading, cancellation after pickup, return to manual control, duplicate protection and one full payment of 64 gold, 12 steel and 16 fuel. At 1280×720 the game exercised both buttons and dispatched one worker.

**Matched starts.** Repeated the five 365-day island campaigns from 0.11.250 with unchanged settings. All survived. Two nations in seed 2 and one each in seeds 42, 58 and 2412 unlocked all 25 technologies including rail engineering. Seed 19 had none at that tier. No station, track or war. Investigate actual late-game demand and affordability before adjusting rail decisions. Administration, foundations, Living World, late campaign and rail investment passed. All twelve campaign files still matched 0.11.249 and both alternate decisions passed.

## 0.11.251 · Grain purchases under fog

**Living World B1/E5 and M4–M5.** The initial comparison changed only the hidden capitals and reproduced a different seller. Selection now checks contact, treaty availability, sanctions, prior payments, current offers and reported locations. `--grain-partners` passed the hidden-location comparison, visible report, embargo, outright refusal, alternative, pending order, recent supplier, no contacts and reload for both store modes.

**Checks.** Living World, late campaign, six Frontier branches, the player story and both alternate decisions, and foundations passed. All five 365-day island saves had identical final hashes before and after the selection fix. The normal campaigns did not reproduce the test conditions. Their industrial records show a separate obstacle. In seed 58 Crimson March has a staffed university and ample fuel, steel and tools nationwide but has yet to research steam engines. Check actual walking distance, local stock and physical freight before changing the planner.

## 0.11.250 · Keep trading permits in step with contracts

**Living World B/E/F and M4–M5.** In the [Mossfield trade branch](Docs/Campaign/README.md#keep-a-shipping-route-open), the seller accepted an extension of the grain sale to day 161. Previously the AI let passage expire on day 149. Now an accepted offer covers the gap. Ships delivered 12 more food in two loads. The untouched branch had no post-expiry deliveries. All twelve main story artifacts still match 0.11.249. A linked offer has one optional contract ID. The player remains in control of player agreements.

**Independent starts.** Ran five 365-day Standard Archipelago campaigns with seeds 2, 19, 42, 58 and 2412, three AI nations, reconnaissance, local stores, diplomacy, seasons, currency and living communities. Each completed the checkpoint audit. All 15 nations survived. On seed 58 the buyer requested four days on day 157. The active agreement delivered nine iron including a third shipment on day 161. The matched pre-change runner at 59da6b5 recorded six iron with the last shipment on day 156. No other linked renewal occurred. No international railway or war appeared in the five starts.

**Checks.** Release `--campaign-access .tools/story250a`, normal story, manual branch, six Frontier cases, foundations, late campaign, Administration, generations, allied relief, coalition wars, international rail and both moving supply checks passed. The Godot embassy at 1280×720 showed the pending offer and preserved the military border. Next review food import selection under fog and sanctions. Rebuild Windows after the next change.

## 0.11.249 · Mossfield campaign and release checks

**Release verification.** The installed Windows game is `.tools/supply/SOVEREIGN.exe`, built from the 0.11.248 sources. [Mossfield](Docs/Campaign/README.md) now includes the latest outcomes. All twelve artifacts were identical across two runs and all six screenshots were rendered from those checkpoints. The day-123 reload matched through day 160. The alternate orders branch matched for 48 days. The same starting strategy led to peace one day earlier, twelve sea deliveries instead of eleven, 435 food, 1,274 gold, 88 people and 263.3 points.

**Runner.** Built `Tests/SimulationChecks.csproj` in Release. Passed the default suite, governments, Administration, both administration soaks, Living World, foundations, late campaign, allied relief, coalition wars, rail investment, generations, company routes, mobile siege, access replay, island replay, both campaign runs, the manual branch and all six Frontier branches. The government suite checked 144 governments, 576 signatures and 3,614 combinations. The three access starts had no starvation. The six AI observation logs together match the 0.11.243 baseline byte for byte, including six multi-defender wars and no separate exits. The historical day 1,494 and day 25,585 libraries reopened exactly and their compressed hashes were unchanged. Neither archive was advanced. No optimisation work resumed.

**Remaining checks.** See [the scope table](#current-scope-and-next-checks). In particular, track how treaty interruption affects working commercial ports and test diplomatic recovery without forcing a conflict. Hardware confirmation of alternate keyboard layouts remains open.

## 0.11.248 · Remappable control groups

**Q6, Living World A2 and M1.** Control group overrides live in the separate preferences file. The number layout and bindings can be restored without touching a campaign. World input is ignored on text fields and modal screens. AltGr and auto-repeat cannot issue group orders. The smoke and render checks write isolated preferences only.

**Checks.** Compiled cleanly. The editor refused a group, railway, speed, panel and camera collision. Saved F9, read it back, tested the accented key label on physical 2, classic presets, Alt recall, Ctrl and Shift, auto-repeat, text entry and reset. All nine selectors fit the 1280×720 test. Windows smoke passed in the project, staging and installed build. Installed captures passed for keys, carrier location, rail terms, defensive relief and household language progress at four viewport sizes from 1280×720 through 2560×1080. The alternate keyboard events are simulated. No physical non-US device was tested. The two campaign replays agree and the historical saves are unchanged. Refresh the campaign report with the new outcomes.

## 0.11.247 · Governors and family languages

**Living World D3, M2.2, M4.3 and M6.3.** Previously an appointee could govern for life after electoral reform. National changes now review local offices when selection rules change. Existing campaigns with mismatched finite and indefinite terms reconcile at the next review. A household lesson uses existing language progress and an optional flag. If the town language still needs study it takes precedence.

**Checks.** `--generations` reproduced the appointment error and missing tuition before the changes. It now checks a controlled agricultural town under monarchy, a Commonwealth election, industrial work and a return to appointments. A second branch uses the actual family crossing, controlled language classes abroad, a return trip and 32 days of normal daily reviews with a third generation introduced after the return. All 32 reloads matched. Vale identity and beliefs remained intact, Orchard was learned once. Separation and hunger interrupted tuition. Debug and Release builds, Living World, late campaign, foundations, governments and Godot `--home-lesson-check` passed. These are controlled branches, not observed rates in a random campaign. Next check control groups and the classic speed layout.

## 0.11.246 · Building and keeping an export railway

**Living World B/E, Q4–Q5, M4.1, M5.2 and M8.2.** The original seller built a track without fuel. Requiring crews then exposed a schedule conflict. A check every third day always missed the origin worker. Review now coincides with the daily shipment decision. No save schema change.

**Checks.** `--rail-investment` starts with staffed industrial facilities, a spare unstaffed station, freight access and a supply contract, without rails or engines. No order to build, commission or repair. Over 72 days train deliveries by year were 21, 18 and 15 iron. Mixed transport settled 192 iron and retained 64 gold in duties. The scenario matched each daily reload, spent metal and tools on damage, suspended service during closure and loss of permission, and resumed after renewal. Seven refusal cases cover food, fuel, tools, payment, crew, permission and player control. Godot passed `--rail --export-rail-check` at 1280×720. Foundations, Living World, late campaign, Frontier, coalition, allied relief and route checks passed. The industrial market is prepared. Ordinary-start railway growth remains unproven. Next check local terms and multilingual families across a change of national government.

## 0.11.245 · Supply on the march

**Q2–Q5, Living World B and M3.2/M4.4.** A moving company left a courier walking toward an abandoned position. Cancelling automatic work also lost the loaded runner's assignment. The new optional paused delivery is cleared by a replacement order, completed deposit or cancelled permission. No second charge on resume. Estimates use remaining paths, road and cart speeds. They are snapshots and exclude future reroutes.

**Checks.** The new rotating siege initially missed meals on day nine. In the final 48-day run three infantry and a single budgeted replacement archer completed eight marches and four one-second pauses with 35 delivery ticks, 24 occupation days and no missed meals. Daily saves and mid-pause reloads matched. The existing two-carrier siege still passes 24 days and 12 delivery ticks. Release passed `--mobile-siege`, `--company-routes`, `--administration` and `--administration-soak --transfer`. Godot exercised `--supply-view --handoff-check` at 1280×720. Next check voluntary international investment and recovery after prolonged disruption.

## 0.11.244 · Relief of an occupied ally

**Living World B3–B4/E5, Q2 and M5.** `Core/AlliedRelief.cs` handles late entry into an existing defensive front. The signatory checks occupation evidence again at the deadline, considers its own reserves and visible forces, and keeps two eligible guards behind. A participating government receives its own ledger. The original principals retain settlement authority. A column returns when it loses evidence, the time limit expires, supply breaks down or peace is concluded. The new enum member is appended and optional IDs are omitted when zero.

**Verification.** Debug and Release compiled cleanly. `--allied-relief` passed the controlled day-240 warning, invitation to mediation, manual confirmation, opposing pact, hunger, insufficient free troops, guard withdrawal, peace, conflicting obligations, loss of authority, privacy and reloaded outcomes with and without fog. The mediation branch used an open map. Godot exercised cancellation and entry at 1280×720 with `--allied-relief-check`. Administration, Living World, foundations, late campaign, coalition wars and all six Frontier runs passed. The six autonomous games produced byte-identical observation logs before and after, with no additional late conflicts. The archive reviews still report no active incursion and unchanged hashes. There is no evidence of spontaneous late intervention in those six games. Next check moving siege supply and repeated manual override.

## 0.11.243 · Diplomatic restraint in established worlds

**Previous release.** 0.11.228–242 are in the installed Windows game at `.tools/supply/SOVEREIGN.exe`. 0.11.243 adds checks and findings only. Administration Q1–Q6, Living World A–F and the nine original milestones have outstanding acceptance work. Optimisation and checkpoint progression remain paused.

**Living World B3–B4/F1 and M5.** Six Huge 20-nation, 120-day AI games, seeds 42, 2412 and 7193 under reconnaissance, with pooled or local/living settings, produced 53 wars and six defensive coalitions. None declared during days 95–120. Of 1,038 regular reviews during that interval, 1,001 lacked a current dispute supported by local evidence, 19 could cover their iron needs from domestic production, seven had purchased iron, nine involved negotiations or pending responses and two declined on reserves, force quality or allies. The count covers living governments on the regular three-day rotation. It excludes additional intervening reviews of pending demands.

**Historical evidence.** `--review-borders` loads a disposable world and uses the normal assessment on the current day without advancing the clock. All 20 governments in each archive had the configured iron reserve and at least four armed troops. Neither had a confirmed incursion or a cut-off settlement. All seven governments due for review in each reported no current dispute. Day 1,494 had 43 active agreements and the latest war ended on day 103. Day 25,585 had 15 agreements and the latest war ended on day 94. Both files retained their original hashes. These observations explain the current restraint. They cannot explain every intervening day. The game has no requirement to declare a war.

**Verified.** Clean Release runner, `--coalition-wars`, `--late-campaign`, `--observe-coalitions` and both archive reviews. For the Windows smoke checks, saved-game comparisons and the latest gameplay changes, see 0.11.242 below. For the recorded player campaign, see [Mossfield](Docs/Campaign/README.md).

**Continue here.** Build the runner and compare the same evidence before changing incentives. From the repository root run the following commands.

```powershell
dotnet build Tests/SimulationChecks.csproj -c Release -o .tools/checks243
$checks = ".tools/checks243/SimulationChecks.dll"
dotnet $checks --observe-coalitions
foreach ($world in @("through1494","through1066")) {
    $archive = Get-ChildItem ".tools/$world/run-*/slot-1.json.gz" -File
    foreach ($save in $archive) { dotnet $checks --review-borders $save.FullName }
}
```

1. In `Core/StrategicDiplomacy.cs` and `Tests/CoalitionChecks.cs`, investigate a mature dispute involving loss of access to a staffed trading port or an occupied ally. Compare lawful access, relief, mediation, treaty restraint and an unresolved case before extending military decisions. Check fog and reloads. Preserve peaceful outcomes when there is no material dispute.
2. For Q2–Q5, exercise repeated player overrides through a mobile blockade longer than the existing siege test. Check reserved workers, company replacement limits, rations and route warnings in the same game. Verify remappable speed and group controls on a physical non-US keyboard when available.
3. Follow a settlement through a change of industry and governor, voluntary foreign railway investment and a later generation of resettled families. See [the scope table](#current-scope-and-next-checks) and [roadmap](ROADMAP.md). Keep performance work and the historical checkpoints paused.

## 0.11.242 · International rail service

**Q4–Q5, Living World B/E and M3/M7.** International freight now waits for unloading confirmation, reserves space against other incoming trains and carts and honours a one-day unloading window. Payments and receipts happen only at successful handover. Failed dispatch does not spend fuel. No additional saved properties. The current Windows build is installed at `.tools/supply/SOVEREIGN.exe`.

**Controlled 22-day comparison.** Run `--late-campaign` or `--foundations`. Both start with a staffed line, an iron agreement and one shipment already moving. The AI controls the exporter. The test closes the first and fourth loaded journeys and reopens the line on return. In the distant commuter branch only the first closure occurred after the fix. The earlier run sent 18 trains, made no rail deliveries and used 38 of 60 fuel including the final departure. Other carriers delivered 12 iron. With the fix there was one train and the other carriers delivered 63 iron. Fuel remaining increased from 22 to 58. Local housing and food allowed 15 paid rail trips and two unpaid returns, with the final trip underway. Rail delivered 45 of 60 total iron and the importer retained 20 in duties. Both daily reload series matched. The focused test also checked a shift change, one missed day, a timely return to work and one payment. This measures operations on an existing railway. Long-term foreign investment remains open.

**Verification.** Debug, Release, staging and installed smoke passed. Repeated foundations, late campaign, Living World, Administration, coalitions, family crossings, flood relief and company routes. All 12 story files still matched the prior run, as did 48 daily manual-order reloads. The day 1,494 and 25,585 archives reopened exactly in clean libraries. The installed game passed export closure and reopening at 1280×720 (`--rail --export-rail-check`), the domestic timetable at 1440×900, family journeys at 1920×1080 and a separate peace at 2560×1080. Captures used dummy audio. No physical keyboard layout or listening check.

**Follow-up.** See 0.11.243 for the separate observations of fresh campaigns and historical saves. Preserve voluntary diplomacy. Continue the open gameplay checks in [Current scope](#current-scope-and-next-checks). Optimisation and long checkpoint advancement remain paused.

## 0.11.241 · Passengers during a territorial transfer

**Living World B2, D3 and M4/M7.** A change of ownership used to leave people aboard while wiping their travel orders and packing their rations as ordinary cargo. Regional handovers now recall an active voyage or cancel a pending passage before changing rosters. The station, train, vessel, passengers and crew still transfer through the existing ownership rules. No schema changes.

**Verified.** The new `--family-crossings` case failed before the fix. Departure and arrival towns were each transferred before boarding and at sea. After transfer the checks closed the quay, checked released beds, passenger positions, rations and a seven-stone train on a closed domestic line, then reopened the routes and compared both continuations against reloads. A test setup that moved a clerk without clearing their previous route was corrected to use normal job release and construction completion. The new owner alone could reopen the line. One load arrived. The family came ashore together.

**Other checks.** Clean Release runner, Living World, Administration, foundations, late campaign, coalition wars, the day-160 campaign and all 48 manual-order reloads passed. Both historical archives still open identically in clean libraries. See 0.11.242 for the repeated international freight trial and Windows export. Optimisation stays paused.

## 0.11.240 · Allied decisions and wartime accounts

**Living World B3–B4, Q5 and M5.3.** The embassy adds advice for the player's own intervention. The daily observer and AI share the same assessment, including independent pressure tests, treaty restrictions and the cooldown. No change to the thresholds. Separate peace excludes a historical account from a later war's opening receipts. The original entry is preserved. No new save fields.

**Evidence.** Six unattended 20-nation, 120-day starts on Huge under fog, seeds 42, 2412 and 7193 with pooled or local/living rules. The 26 defensive signatures, 53 wars and six coalitions matched 0.11.239. Of 73 active ally observations at day boundaries, 24 were in the first four days, 48 had adequate meals and gold with weariness at most 70, and one had higher weariness but sufficient gold. No separate exits or starvation deaths. These are snapshots of ongoing wars, not a count of all offers or decisions. The controlled test triggered a food-driven request and verified the response to weariness and low reserves separately and together.

**Verified.** The Release runner passed `--coalition-wars`, `--observe-coalitions`, Administration, Living World, foundations and late campaign. All 12 files from the day-160 player story matched the earlier run byte for byte and all 48 manual-order daily reloads matched. Existing day 1,494 and 25,585 saves opened identically in temporary libraries. Debug, staged export and installed Windows smoke checks passed. The 1920×1080 packaged embassy check exercised a counteroffer and a separate truce. The installed game is `.tools/supply/SOVEREIGN.exe`. Optimisation remains paused.

**Follow-up.** See 0.11.241 for the transfer test. Continue the independent checks in the scope table. Do not force a diplomatic exit.

## 0.11.239 · The founding of Mossfield and manual orders

**Verified build.** Gameplay changes 0.11.228–238 and Windows checks 0.11.239 were published locally at `.tools/supply/SOVEREIGN.exe`. The project launcher remains available. Optimisation and checkpoint advancement remain paused. The three requested tracks still have open acceptance work. A complete playthrough alone does not certify them.

**Campaign.** Seed 42, local stores, Standard Archipelago. Both five-citizen starts through day 160 produced 12 identical files. Aurelia won with 263.3 points, two towns and 88 residents. Freight moved 90 grain, including eleven deliveries by sea. The day-123 crisis produced 38 identical daily states. Separate four-day continuations from the port and voyage also matched. A day-99 branch with two administration pauses, one held worker, an exact house order and one scout matched all 48 daily reloads through day 147. See the [orders, results and images](Docs/Campaign/README.md).

**Autonomous campaigns.** Final gameplay rules, seeds 42, 2412 and 7193. Six independent 120-day, 20-nation starts under reconnaissance produced 26 defensive signatures, 53 wars, six multi-defender wars, no separate exit and no starvation deaths. The pooled and local/living variants are different configurations. Six five-nation hostile starts produced five periods without a functioning seat and four restorations, all in pooled seed 42. In separate branches losing the founding hall on day 31, all six restored government by day 52. Separate peace is verified in a controlled scenario. A natural exit remains unobserved.

**Checks.** Debug and Release passed. Windows staging and the installed game passed smoke checks. Verified all 144 governments, 576 signatures, the default runner, Administration with both 20-nation transfer variants, Living World, foundations, late campaign, flooded freight, families, coalitions, recovery, routes, social policy, freight circuits, six Frontier branches, three access replays and the island replay through the next generation. The day 1,494 and day 25,585 saves opened exactly in clean temporary libraries. Packaged controls passed at 1280×720, 1440×900, 1920×1080 and 2560×1080. A native window at 1080 initially lost 19 pixels to its title bar. Borderless captures verified the exact requested dimensions. Interactive housing passed at 85%, 100% and 110% scale. The capture runs used dummy audio. No listening test or physical non-US keyboard test was performed.

**Reproduce from the repository root** using a fresh output directory.

```powershell
dotnet build Sovereign.csproj -c Debug
dotnet build Tests/SimulationChecks.csproj -c Release -o .tools/checks239
$checks = ".tools/checks239/SimulationChecks.dll"
dotnet $checks
foreach ($case in @("--administration","--administration-soak","--living-world","--foundations","--late-campaign","--governments","--access-replay","--island-replay","--observe-coalitions","--observe-recovery")) {
    dotnet $checks $case
    if ($LASTEXITCODE) { throw "Failed $case" }
}
dotnet $checks --administration-soak --transfer
dotnet $checks --campaign-story .tools/story-next
dotnet $checks --campaign-overrides .tools/story-next
dotnet $checks --frontier-replay .tools/frontier-next
& ./.tools/supply/SOVEREIGN.console.exe --headless -- --smoke
& ./.tools/supply/SOVEREIGN.console.exe --audio-driver Dummy --resolution 2560x1080 -- --render-check --capture-size=2560x1080 --restore-seat-check "--output=$PWD/.tools/seat-next.png"
```

**Follow-up.** See 0.11.240–243 for coalitions, family travel through a transfer, repeated international rail service and independent diplomatic observations.

## 0.11.238 · Emergency grain through floods

**Living World E3, E5 and M3.** A pledged land delivery uses a reachable food store, a free carrier and a depot inside the named settlement. A full or flooded stop can redirect the original load to a dry receiving depot, or hold it until one reopens. Access, town ownership and expiry still apply. The waiting flag is optional and both parties see shipment status.

**Verified.** Clean release build, focused flood regression, Living World, Administration and the full default campaign checks passed. The flood check saves a loaded 12-food shipment and tests reopening, diversion before the flood ends and loss of passage. Each successful branch matched its reloaded copy with one free delivery. The drought vote still beats the withheld aid branch. Godot verified the passage and relief controls. Both the day 1,494 and day 25,585 archives reopened identically in temporary libraries. Next refresh the published player campaign and packaged controls.

## 0.11.237 · Fixed service and veterans’ pay

**Q2, Living World B2, M4 and M6.2–3.** A term is assigned on completion of training. Service obligations survive changes to the law. The daily release review defers for war, combat, embarked soldiers, movement and foreign territory. Discharge uses the normal company, command succession and carried-ration rules. A separate funded bill covers eligible demobilisation. Older troops default to open service.

**Verified.** Release and Debug built cleanly. Social policy, Living World, Administration, foundations, late campaign, six frontier branches and the 160-day player story passed. The focused test graduated a trainee, let the law expire, delayed release during war, combat and embarkation, and verified replay, rations, pay and no double awards. Godot navigated from the register into both council measures using the day-99 campaign at 1280×720. Continue with emergency grain that encounters a flooded depot.

## 0.11.236 · Tax relief, industrial safeguards and refugee reception

**M3, M6.2, M8.1, Living World B2 and D3.** Three laws share the council, interest, debate and expiry systems. Effective tax reaches household budgets, labour disputes, town loyalty, service reserves and the HUD. AI proposals require funding, actual work or incoming families, a favourable vote and no higher-priority crisis. Wage relief also needs a mature economy with a year of payroll and upkeep available. Arrival grants debit the host when a displaced adult actually moves in. Paid dates survive reload.

**Verified.** Clean Debug and release builds. Social policy, foundations, Living World, Administration and late campaign passed. The focused fixture exercises all three votes, treasury cost, paid wages, the slider during an active measure, a protected reserve, duplicate movement, expiry, AI proposals and replay. Godot submitted wage tax relief through a day-one campaign at 1280×720. Seed 42 reached day 160 with 88 residents and 38 matching crisis comparisons. Continue with service terms and demobilisation.

## 0.11.235 · Community interpreters and further language study

**Living World D3 and M6.3.** Volunteers must be present, well fed, happy and speak both languages. Each may help one student per gathering. The household mentor is excluded from that student's interpreter choices. AI classes use the same rules, including for third-language learners. Progress in a completed language cannot grant a different language on arrival. Archived language lists are immutable and older saves omit the optional data.

**Verified.** Fixed a rejected mutable archive field found during the startup and snapshot tests. Both builds then passed. Living World, Administration, foundations, late campaign and all six frontier branches passed. Cases include switching communities, a competing pupil, a reserved instructor, reload during study, home and national headcounts and private reporting. At 1280×720 Godot selected classes and verified a named interpreter and improved forecast. Continue with the mature economy and public policy.

## 0.11.234 · Replacements by role

**Q2, Q4 and M4.** The per-role report and explicit request use the same eligibility rules as Maintain strength. A review queues at most one new recruit per company and can skip a blocked role. An explicit one-off request also works when automation is paused, respects the configured limits and leaves the switch alone. Automated enlistment skips civilians with queued work or ongoing missions.

**Verified.** Administration, Living World, foundations and late campaign passed. Cases include an iron shortage, an affordable archer, the next role blocked by today's spending, no duplicate orders, alternate-only training, foreign requests, a non-mutating preview and deterministic replay. Godot opened the company report, requested an archer and displayed the updated queue at 1280×720. Next compare both playable campaigns and check newer diplomatic responses.

## 0.11.233 · Choose a house plot

**Q1 and M2.** Housing drafts and the clickable survey use the same bounded sample, checking each displayed plot separately against the eligible crew and spendable materials. The bed estimate describes physical capacity within the limit. Ready locations are alternatives for a single order. The automatic planner continues to search the entire grid across planning turns.

**Verified.** Administration, foundations and Living World passed with a clean release build. Checked the last option, invalid ground, workers put on hold after preview, the limit, exact one-time payments and completion after reload in both inventory modes. Godot placed an actual site through the numbered survey and reopened the updated plan at 1280×720. The interactive housing test passed with local and pooled goods at 85%, 100% and 110%. Next address a blocked role preventing other replacements.

## 0.11.232 · Company supply through threatened territory

**Q3, Q4 and M4.** Automatic relief uses known firing positions, rechecks loaded trips and preserves actual stock through a detour. The preview uses the selected depot and an outbound walk at road-adjusted speed. It is a snapshot. Hidden enemies cannot influence the warning. Manual deliveries retain their orders.

**Verified.** Release build with zero warnings and errors. Company routes, Administration, Living World, foundations, late campaign and freight passed. Cases include a reachable seventh depot, en-route ambush, a forced exposed delivery, warning suppression, save replay and manual orders. Godot opened the panel and traced the plan at 1280×720. Continue with settlement-level access checks and reinforcement gaps.

## 0.11.231 · Rebuilding a displaced government

**Q4–Q5, Living World B4 and M5.3/M9.1.** `Core/CapitalRecovery.cs` checks the actual settlement, staff, route, siege, funds, doors and local materials. It creates a normal building project. A nation with a healthy seat does not use the emergency exception. Existing capital selection, office succession, exile and return still run in the daily review. Recovery labour uses spare workers and protects existing minima and manual orders.

**Verified.** Release `--capital-recovery`, `--living-world`, `--administration`, `--foundations` and `--late-campaign` passed. The controlled project restored a Civic Office on day 3 with pooled resources and day 5 with local supplies. Replay matched. Foreign orders, stale approvals, shortages, occupation, pause and manual staffing were tested. The staged 1280×720 `--restore-seat-check` passed preview, confirmation and staffing.

**Matched recovery cases.** `--observe-recovery` used seeds 42, 2412 and 7193, Standard, five AI nations, living population, diplomacy, hostile start and reconnaissance. In copies losing only nation 0's hall on day 31, one of six restored by day 56 before the emergency staffing and storage changes. Afterward all six did. Pooled recoveries were on days 42, 40 and 45. Local recoveries were on days 46, 52 and 47. Independent uninterrupted 100-day starts saw six periods without a seat and five recoveries, all on pooled seed 42. Loss of a functioning seat includes occupation. These observations give limited evidence for natural recovery on other maps.

**Next.** Check relief routes for cut-off companies, including more distant depots when the nearest stores are inaccessible and an ambush after departure. Continue to leave optimisation and long checkpoints paused.

## 0.11.230 · Defensive calls and separate truces

**Living World B3–B4/F1, Q5 and M5.3.** `Core/CoalitionWars.cs` handles contact at declaration, private notices, fatigue decisions, truce eligibility, separate withdrawal and war records. Participants receive names without explored terrain. The Chronicle hides location buttons for diplomatic entries in unknown terrain. Only the original parties can transfer territory or conclude the main war.

**Verified.** Release `--coalition-wars`, `--living-world`, `--administration`, `--foundations` and `--late-campaign` passed. The controlled case covers two defenders joining a third, hidden participation, bystander privacy, protected consent, a shortage-driven proposal, a rejected stale signature, a paid counteroffer, remaining hostilities and exact save replay. The staged `--coalition-check` verified in-game navigation, cancellation, counter and acceptance at 1280×720.

**Ordinary campaigns.** `--observe-coalitions` ran six Huge 20-AI starts for 120 days under fog without issuing orders. Seeds 42, 2412 and 7193 produced 2/7/6 defensive signatures, 9/11/11 wars and 2/1/1 multi-defender wars with pooled stores. With local stores and living population they produced 1/6/4 signatures, 6/7/6 wars and 0/1/0 multi-defender wars. In total 26 signatures and 5 coalition wars. Each first coalition per run passed a reload comparison. No separate withdrawals or starvation deaths were observed. Spontaneous withdrawal is unproven.

**Next.** Check the government after loss of the last hall and recovery from surviving settlements, including when only specialised stores remain. Keep optimisation paused.

## 0.11.229 · Households in transit

**Q1, Q4–Q5, Living World D3 and M4.1/M7.2.** Housing demand now accounts for movers. `Core/HouseholdJourneys.cs` groups active journeys and shows the shortest remaining provision cover. Relief at sea rechecks the sender, manifest, cargo, distance and clear water. A reservation for a ship blocks conflicting manual rail boarding.

**Verified.** Release and Debug built cleanly. `--family-crossings` exercised cross-border bed counts, cancellation, foreign privacy, blocked port warnings, unequal packs, partial transfer, distance, changed cargo, conservation and save replay. `--living-world`, `--administration`, `--foundations` and `--late-campaign` passed. The staged 1280×720 `--journey-check` passed Overview, accounts, return and Fleet links without changing the simulation. The graphical harness used silent audio.

**Next.** Make defensive calls and the consequences of intervention clear to every participant in fog. Check the effects of two allies, conflicts of interest and a separately negotiated peace. Optimisation stays paused.

## 0.11.228 · Evacuation by sea

**Q4–Q5, Living World D3 and M7.2.** `Core/FamilyCrossings.cs` links siege evacuation and return to the existing crew, navigation, assault, rescue, vision, food and residence systems. Ship and bed reservations survive saves as optional fields. Existing land journeys remain available. The shared pickup ledger accounts for provisions before evaluating available food at the destination.

**Verified.** Release and Debug compiled cleanly. `--family-crossings`, `--living-world`, `--foundations`, `--freight-routes`, `--administration` and `--late-campaign` passed. The two-island case covers a parent and child, hidden ports, stale approvals, occupied ship, cancellation, port capture and closure, loss of rights, reopening, crew transfer, sinking, exact replay at sea and return under reverse access. Godot `--family-sailing-check` exercised confirmation, cancellation and recall at 1280×720. Windows audio was unavailable during this visual check. Godot used its silent fallback.

**Next.** Make displaced and stranded families visible in Overview, including real reservations, routes and options to help. Then check supply and alliance behaviour under fog and capital recovery. Optimisation stays paused.

## 0.11.227 · Rail freight timetables

**Q4–Q5 and M8.2.** `Core/RailSchedules.cs` applies per-train stock targets, reserves, priorities and intervals at pickup. Timetables affect domestic freight only. Each priority level gives a one-day head start, ties use the existing deterministic order. The service leaves space for incoming road and rail loads. Editing a moving train never changes its cargo. The last five deliveries retain quantities and elapsed seconds. Existing campaigns without these optional fields continue with their original settings.

**Release checks for 0.11.218–0.11.227.** Release built with zero warnings and errors. The default suite, `--foundations`, `--freight-routes`, `--administration`, `--living-world`, `--late-campaign` and both 20-nation `--administration-soak` scenarios passed, including `--transfer`. The rail test covers shared signals, fuel, age, targets, pausing, receipts and reload. Debug, staged export and installed Windows smoke checks passed. The local executable is `.tools/supply/SOVEREIGN.exe`.

Ten staged graphical checks ran in the installed build without reported warnings or errors. At 1280×720 they covered the train timetable, active freight, town life, homecoming and siege confirmation. At 1440×900 they covered evacuation and automation. At 1920×1080 they covered the map route and company supply. At 2560×1080 they covered the closing review. These are scripted game interactions.

**Installed controls.** `--housing-check` passed at 1280×720 with national and local stores at 85%, 100% and 110% interface scale, including 30 maximum-length company names. `--workforce-check` verified filtered release, cancellation, protected cargo and queues. `--overview-check` at 1440×900 exercised 500 companies, duplicate names, search, paging, opening a company and restoring unread status. `--field-orders` at 1920×1080 verified selection, mouse shortcuts and queued orders.

**Save compatibility.** `--archive-slot-check` opened separate copies of day 1,494 and day 25,585 (1,066 elapsed years) in fresh campaign libraries and verified the exact saved state. Neither checkpoint was advanced. All changes use optional version 24 fields. The user-provided specifications remain outside version control.

**Continue here.** The three active workstreams still have open requirements. Optimisation, performance comparisons and long checkpoint runs remain paused. Start with a connected land and sea relief scenario in `Tests/RefugeeChecks.cs`, `Tests/HomecomingChecks.cs` and `Tests/RailScheduleChecks.cs`. Evacuation and return currently need a walkable route. Add a booked sea leg with real berths, crew, food and passengers in `Core/Refugees.cs`, `Core/Homecoming.cs` and the existing vessel system. Test a closed port, ownership change and mid-voyage reload before reopening access. Keep manual player consent for foreign movement. Follow with spontaneous alliance, capital recovery and sustained siege supply checks in the [scope table](#current-scope-and-next-checks). Physical non-US keyboard verification is still outstanding.

## 0.11.226 · Campaign results and closing events

**M3, M9 and Living World F1.** `Core/CampaignClosing.cs` captures per-nation records only at a new outcome, including the final qualifying day. Events are selected from witnessed history, prioritised by victory type and presented in chronological order. Exports and the result screen share `ResultFor`. Live and archived conditions are separate. Earlier completed campaigns keep their original outcome without fabricated snapshots.

**Verification.** Release `--foundations` recorded a concealed rival victory, a witnessed event, the final qualifying day of a shared diplomatic union, continued play, byte-identical reload and a legacy outcome. `--living-world`, `--administration`, `--late-campaign` and `--freight-routes` passed. The Debug `--closing-check` fixture at 1280×720 opened a report, returned, switched views and confirmed that the campaign was unchanged.

**Next.** Give players departure and priority controls for domestic rail freight with visible reasons for waiting. Keep standalone optimisation and long campaigns paused.

## 0.11.225 · Domestic evacuation controls

**Q4–Q5, Living World D3 and M4.3.** Added separate national permissions and per-town overrides for departure and return. Local settings survive save/load and do not change unrelated staffing preferences. Reviews report blocked journeys or departures. The player's delegated route search is domestic from the outset. AI-to-AI passage remains separate. Returns wait three days and require 95% meal coverage. Old saves have both controls off.

**Verification.** Release `--living-world`, `--administration`, `--foundations`, `--late-campaign` and `--freight-routes` passed. Added ownership, opt-in, override, last farmer, cross-border refusal, pause, saved decisions and return tests. Debug `--shelter-controls-check` at 1280×720 toggled national and local policy, paused, resumed and filtered the actual panel.

**Next.** Preserve campaign results at the deciding tick, provide a history of decisive events and check what a restricted viewer can see after continuing. Keep optimisation and endurance campaigns paused.

## 0.11.224 · Returning after a siege

**Q5, Living World D3 and M4.3.** `Core/Homecoming.cs` gives newly sheltered evacuees an optional record of their home town. After arrival abroad the current host can arrange repatriation. AI-to-AI and domestic AI returns use the same booking and meal rules. Returning citizens retain savings, relations and citizenship until the entire household reaches its home. The game checks a real land route and visible threats at planning and rechecks passage, housing and renewed siege en route. Historical refugees who had already completed a journey before the game recorded their origin are not guessed.

**Verification.** Release `--living-world`, `--foundations`, `--administration` and `--late-campaign` passed. The household tests cover domestic and international refuge, consent, reversed passage, a dependent, food, saved beds, AI, renewed siege, population and savings. Debug `--homecoming-check` at 1280×720 traversed Overview, Accounts, Back and Begin return.

**Next.** Offer explicit domestic emergency transport settings for the player, including per-town controls and a reason when the order cannot run. Leave optimisation paused.

## 0.11.223 · Scorched earth and siege recovery

**M4.4, Living World B4 and F1.** `Core/ScorchedEarth.cs` rechecks the defending nation, ongoing siege, tick, site, staff, civilians and inventory before an explicit order. Production and storage sites only. Pooled reserves are untouched. Standard destruction and rebuilding handle navigation and stock. Each ruin may reduce the loyalty target by up to 12, capped at 24 per town. Foreign observers other than the invader must know the owner and see the site. There is no automated destruction of player property.

**Verification.** Release `--living-world`, `--foundations`, `--administration` and `--late-campaign` passed. Both stock modes cover invalid or repeated orders, a lifted siege, employment, relation memory, save/load and rebuilding. Debug `--denial-check` at 1280×720 and 1440×900 verified preview, cancel, confirmed destruction and the resulting ruin.

**Next.** Give households that found refuge a route home when towns recover. Preserve household identity, active orders and both domestic and cross-border safeguards. Keep optimisation paused.

## 0.11.222 · Freight routes and escorts

**Q3, Q5 and M4.1.** Player route plans in `Core/FreightRoutes.cs` are optional. Each stop represents one pickup and delivery. Priority applies within a driver's plan. Orders rotate on unloading, subtract inbound freight from demand and recheck active depots before each trip. Loaded drivers keep their paid cargo on cancellation or conquest. Travel estimates cover the current leg at current road and hauling speeds before traffic delays. Only visible military units trigger the threat indicator.

**Verification.** Release `--freight-routes`, `--administration`, `--foundations`, `--living-world` and `--late-campaign` passed. Tests cover priority, material filters, reserve, duplicate and invalid orders, occupation, death, trip completion, save continuation and privacy. Reviewed Debug `--freight-check`, `--traffic-check` and `--freight-map-check` at 1280×720, including a completed wood shipment followed by stone.

**Next.** Add a confirmed wartime supply denial order and its domestic and diplomatic consequences. Continue Living World integration, keeping optimisation and endurance runs paused.

## 0.11.221 · Horse carts and supply teams

**Q3, M2.5 and M4.1.** Local freight and company food use a citizen, a paid trip and real inventory. A cart carries 28 plus shipping bonuses, a pack 10 plus bonuses. Gold is spent at pickup and covers upkeep. Automated teams keep at least 75 gold and company teams protect their recruiting reserve. Existing routes default to packs for human players. Military equipment and international trade retain their dedicated loading rules. Model fields default off, omitted from older saves.

**Verification.** Release `--freight-routes` and `--administration` cover simultaneous loads, capacity and reserve, a death including the driver's estate, actual arrival, byte-identical resume, low funds and company orders. `--foundations`, `--living-world` and `--late-campaign` passed on the same simulation code. Debug `--cart-check` and `--freight-check` rendered at 1280×720.

**Next.** Add player freight circuits with multiple stops, priorities, escorts and visible journey reports. Optimisation is paused.

## 0.11.220 · Field equipment and ammunition

**Administration Q3, M3 and M4.4.** In local store campaigns, successful attack attempts draw equipment durability and consume one arrow per ranged strike. `Core/FieldEquipment.cs` limits loads to free stock. Each wood supplies 12 arrows. One tool restores a kit and one iron repairs half. A fully worn kit loses 20% damage. Archers with an empty quiver fight in melee at 38% base damage. Legacy saves start with a full kit. Pooled inventories retain the prior rules. Escort and loss handling includes equipment. Pin a depot with the right material or place the company at its door.

**Verification.** Release `--administration`, `--foundations`, `--living-world` and `--late-campaign`. The new test covers the last arrow, range and melee, exact stock debits, carrier death, saved deliveries, equipment restoration, food priority and pooled campaigns. The 1440×900 Debug `--supply-view` exercised the critical warning, pinning, escorts and material links.

**Next.** Extend freight beyond individual pack loads. Keep optimisation paused.

## 0.11.219 · Residents and loyalty

**Q5, D3 and M2.2.** `Core/TownLife.cs` records the actual fraction of meals served at each home, the latest 24 daily reviews and completed changes of town. `View/TownLifePanel.cs` links food supply, communities, evacuation and biographies. The national census includes people travelling. Towns count people with addresses there. A change of ownership clears the local records. Older saves begin recording on their next review.

**Verification.** Release `--living-world`, `--administration` and `--foundations` passed. In a controlled test, two towns had the same national food coverage. The culturally distinct, fed town stayed loyal. Only the hungry town organised and passed an independence referendum. The test supplies local meal fractions and petitions directly. It also checks the 24-day limit, snapshot isolation, private census, changes of residence and reload. Inspected the read-only 1280×720 `--town-life-check` after eight simulated days.

**Next.** Extend actual field provisioning beyond meals. Keep optimisation and endurance runs paused.

## 0.11.218 · Shelter during a siege

**Q5, D3 and M4.3.** Towns under siege can evacuate a household using the same rules for player and computer nations. `Core/Refugees.cs` checks local homes before recognised passage partners, including the actual routes, free beds and food. Local stores are required for foreign shelter. `View/EvacuationPanel.cs` links Overview, town details and accounts. Departure and admission are separate. A household unable to return waits for safe housing. The optional origin town field preserves earlier saves.

**Verification.** Release `--living-world` and `--administration` plus the Debug 1280×720 `--evacuation-check`. Seed 42 covers a parent and child, a visible enemy at the destination, closed passage, return after the siege, pause, manual holds, saved reservations and reload. The graphical scenario stages siege pressure. Routing checks visible threats at planning time. No overseas civilian escape is provided yet.

**Next.** Give players a recent town history of actual moves, shortages and loyalty. Continue with field logistics. Keep standalone optimisation and long checkpoint runs paused.

## 0.11.217 · Household resettlement review

**Administration Q5, Living World D3 and M4.3.** In `View/Embassy.cs`, **Resettle household** now opens a review of the travellers, jobs, hunger, savings and food needed. Players can review access terms or open household accounts without committing to travel. `Core/LivingPopulation.cs` uses a shared eligibility and route check for previews and departures. The confirmation checks the exact membership, food, access, free beds and paths again. Automatic requests still choose the eligible household with the highest mean hunger. No new save fields.

**Verification.** Release `--living-world`, `--administration`, `--foundations` and `--late-campaign` passed. The tests cover held workers, changed membership, lost beds, revoked access, depleted provisions, selection of a second household and repeated confirmation. Debug `--departure-check` at 1280×720 covered access terms, cancellation, confirmation and family history. Debug, staged and installed Windows smoke tests passed. The installed `--shelter-check` at 1440×900 verified access review, navigation to household accounts and unchanged campaign state.

**Continue here.** Keep Administration, Living World and the original milestones first. Dedicated profiling and endurance runs are on hold. For D3 and M4, check `Core/Relocation.cs` and `Core/LivingPopulation.cs` for households displaced by war. Compare available safe destinations by housing, family ties, food, employment and access. Cover blocked routes and household continuity in `Tests/LivingWorldChecks.cs`. For Q5, follow up with a town report explaining migration and loyalty over time. The year 1,066 and day 1,494 continuation sources below remain unchanged.

## 0.11.216 · Family histories across borders

**M6.3–M6.4, Living World D3 and Q5.** The citizen register tracks current arrivals and former residents. When a household reaches a home abroad, the original nation retains a biography for each traveller. The receiving nation records the arrival. If a citizen returns, the register shows the live biography again. Death and succession continue to use the separate death register. Archived relatives now link to actual beneficiaries. Culture, second culture, affiliation and birthplace are saved at departure and death in Living communities. The optional fields keep version 24 compatible. Earlier saves have no retrospective departure records.

**Population accounting.** Campaign statistics and their exports now count births, starvation deaths and completed moves in each atlas interval. The campaign checker matches each departure and arrival by tick, person and countries. World population changes through births and deaths. The seed 42 passage test produced a child abroad, so it now verifies one traveller on the first leg, two on the return, and the child's parent, citizenship and birthplace after the move.

**Verification.** Release `--living-world`, `--administration`, `--foundations` and `--late-campaign` passed. Debug `--render-check --departure-check` passed at 1280×720 with the emigrant filter, family tree, inheritance, return to the filtered register, foreign privacy and read-only state. Fresh campaign libraries loaded the exact year 1,066 and local day 1,494 archives. Neither campaign was advanced. Debug, staged and installed Windows smoke tests passed. The installed Windows build passed the Workforce, Community life and departure screen checks at 1280×720.

**Follow-up.** The household review is covered in 0.11.217. The next work on refugees and loyalty is described above.

## 0.11.215 · Household and market language learning

**Living World D and F, M2.** Town details now link to a community report with per-person forecasts, barriers to learning, mentors, classes and meeting house staffing. Speakers are determined at the start of the daily review. A fluent adult in the same household and dwelling adds two percentage points a day. A market with staff and completed imports or exports yesterday adds 1.2 points. These paths can start learning without a workplace. The hunger and wellbeing requirements still apply. The report and simulation use the same calculation. Identity changes now appear in biographies and Life on map.

**Verification.** Release `--living-world` passed, including mixed households, a same-surname neighbour, a mentor at sea, last day's trade, inactive markets, hunger, citizenship, visibility and cold replay. The staged 1280×720 `--community-check` verified the read-only preview and the change in the forecast after scheduling classes. No changes to save fields. The mechanics require Living communities. Longer-run political and economic effects remain open.

## 0.11.214 · Workforce management

**Current focus.** Administration Q1–Q6, Living World and the original milestones take priority. Dedicated optimisation and endurance runs are paused. Retain the two verified 0.11.213 continuation sources below.

**Q4–Q5.** The Workforce roster links occupation reports, Automation, workplace staffing and individual biographies. Map selection respects the current filters. Batch release rechecks IDs on confirmation and keeps moving workers, active assignments, reservations, cargo, pending orders and foreign citizens out. No save schema changes.

**Verification.** Release `--administration` passed with repeated selection, pause, cargo and reload coverage. The Debug `--render-check --workforce-check` test passed at 1280×720 and the captured panel was inspected. It exercises search, cancellation, confirmation and selection on the map. The scenario uses staged orders.

## 0.11.213 · Farm deliveries in crowded towns

**Finding.** A 50,000-resident test starts with 42,000 food per capital and only 900 base storage. Automatic harvesting waits for space by design. A [separate test](PERFORMANCE.md) with more storage revealed a second obstruction. Workers could reach a valid service position and still queue to reach their own. An overdue AI food carrier can now use an adjacent clear position in the same row within the ordinary unloading distance. The change keeps receipts and travel separate. Neither starting resources nor storage changed in the game.

**Trials.** I tested replacing delayed farm workers with idle people already at the field. In the 25,000-person run, production fell from 19.36 to 15.08. Passing crops between workers made it worse. Neither experiment shipped. Opening alternate slots immediately changed the campaign story, with Crimson March declaring war over the iron mine on day 84. An eight-day delay preserved the player replay but lifting the row restriction disrupted a coastal expedition. Keeping the adjacent position in the same row restored the day 244 evacuation under fog. The player replay matched through day 160, including all 38 daily comparisons after the crisis. Tests cover physical obstruction, storage in both inventory modes, saved state, paused administration, returned stock, players and manual orders.

**Verification.** All 13 Release suites and the Debug, staged and installed Windows headless smoke tests passed. A fresh library reopened the year 1,066 archive on this build. All eight local year launchers and archive hashes from 1,059 through 1,066 match the endurance report. The expanded 50,000-resident test still had six loaded farmers and zero food receipts. The 25,000-person version delivered 19.36 food. Neither demonstrated economic self-sufficiency.

**Checkpoints.** [Year 1,066](Docs/Endurance/README.md) on 0.11.212 remains the national checkpoint. Local day 1,494 on 0.11.213 passed twelve daily reloads and a fresh library import. Five births and five deaths from old age left 6,429 residents. All 20 nations retained sovereignty and served full meals. No routes were waiting for recalculation. There were 101 overdue journeys and three carriers with the same load still nearby. Compressed SHA-256 `29B23EFCB8A6759B3D292757D5CEA36C83627BC5E8CC4D9E999F35264C72C6B5`.

**Continue here.** These runs reach year 1,067 and local day 1,506. Follow the wood shipment on 3527 and textile loads on 8157 and 8180. Use `.tools/through1494` as the local source. The similarly dated `.tools/after1482` and `.tools/verified1494` runs used experimental versions of the unloading rule. For stress testing, compare the first-rest count and completed deliveries with ordinary housing and with the expanded synthetic granaries. See [remaining work](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1066/run-1f3ee6f5602941e0b58aee3502226886 --days 24 --compare --profile --all-ticks --trace-citizens 111060,111440,110993,108495,110039,110611,112173,108526,108867,109057 --checkpoint .tools/through1067 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1067.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1494/run-0c3fa2f457b94c219c3464b475a744d3 --days 12 --compare --profile --all-ticks --trace-citizens 8197,6002,5140,4989,5469,7229,3527,3542,6142,6622,8157,8180 --checkpoint .tools/after1494 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1494.json
```

## 0.11.212 · Route recovery after construction

**Routing.** The 0.11.211 stress tests revealed a surge of invalidated paths as buildings finished. The [admission budget](ARCHITECTURE.md) now uses the number of eligible requests in the current tick. It grows from 12 to at most 48, retaining the same priority key. The regression case checks both thresholds, loads a pending queue with 1,537 walkers and verifies the exact admission set, older civilian priority, ID ties and resulting save. The [50,000-person trial](PERFORMANCE.md) reduced peak and final pending routes, with a slower median tick and higher worst day transition.

**Verification.** All 13 Release suites and the Debug, staged and installed Windows headless smoke tests passed. The player campaign still matched through day 160. The independent 50,000-resident run passed 12 daily reloads and reproduced both rotating archives byte for byte. The towns completed 55 buildings but still relied on their starting food.

**Campaigns.** [Year 1,066](Docs/Endurance/README.md) passed all 24 daily reloads. There were 88 births and 52 deaths from old age. All 20 nations remained sovereign and had full meals throughout. The year ended with 7,072 residents and 99 overdue journeys. The local world reached day 1,482 with nine births, zero deaths, 6,429 residents and 82 overdue journeys. All 12 daily reloads matched. Nation 6 had 99.69% meal coverage on day 1,472. Both final saves had zero pending replans, continuous marches or persistent loads and reopened exactly in fresh libraries. Local compressed SHA-256 `7F5FF301EE3D1AF80C10AF4DBB6AB8A7D7D9623E09934380E4764D7A1CA9317E`.

**Continue here.** The commands below reach year 1,067 and local day 1,494 from the verified checkpoints. Use new report names on retries. For the [crowd tests](PERFORMANCE.md), inspect journeys between farms, farmhouses and homes under congestion at 25,000 and 50,000 residents. Measure actual production and deliveries separately from starting reserves. See [remaining work](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1066/run-1f3ee6f5602941e0b58aee3502226886 --days 24 --compare --profile --all-ticks --trace-citizens 111060,111440,110993,108495,110039,110611,112173,108526,108867,109057 --checkpoint .tools/through1067 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1067.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1470/run-8f499146b28b47b39d17d5b39694807d --days 12 --compare --profile --all-ticks --trace-citizens 3518,5041,4244,4133,3275,6156,7186,4350,6518,3989 --checkpoint .tools/after1482 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1482.json
```

## 0.11.211 · Construction in crowded capitals

**Diagnosis.** On day 15 at the two largest stress sizes, each AI capital had eight workers assigned to construction. In the 25,000 case, 129 of 160 builders were still going to work and 31 were returning home. The staffing limits prevented any nearby idle worker from taking a place. A first pass that only relieved untouched sites started 53 of 60 projects but finished none.

**Rule.** Once a day an AI government may transfer one automatic construction assignment if the site is full, nobody is building, and a member of the crew is delayed by traffic. A replacement must be idle, eligible and already within the usual 0.7 m working distance of their own accessible position. A worker on the way home keeps that route. Assigned labour, materials and construction time still apply. The player, manual builds, active builders, orders, supplies, reserved citizens, blocked sites and paused administration are protected.

**Checks.** All 13 Release suites and the three Windows Godot smoke tests passed. Player campaign artifacts and the day 160 result matched. The [crowd tests](PERFORMANCE.md) went from no completed buildings to 40 and 55. A second 25,000-resident run passed all 12 daily reloads with the identical day 15 archive. SHA-256 `0617B44605C2B6B8EDE3660ACCEE753922D36FA1277348349C7CB744E71D2C6D`. The 50,000 start ended with 5,696 pending routes and zero measured food production. Inspect the processing budget after building completion and retain physical routes and deliveries in any follow-up.

**Local continuation.** Day 1,470 passed all 12 daily comparisons and a fresh library round trip. All 20 nations retained sovereignty and full meal coverage. Four births and zero deaths brought the total to 6,420 residents. The day ended with 83 overdue journeys but no queued replans, continuous marches or persistent loads. Compressed SHA-256 `DD813C2FB4E133A1C900DB74AC1981756870D029CEECEF6BDB718BAA9D5B18E5`.

**Continue here.** Use these official national and local saves to reach year 1,066 and day 1,482. Start from a fresh report name on retries. See the [remaining scope](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1065/run-8d48b1ff4c6d414d9adc901728f61a41 --days 24 --compare --profile --all-ticks --trace-citizens 109420,109143,108125,108946,109656,109714,111298,111440,107807,109912 --checkpoint .tools/through1066 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1066.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1458/run-6e2868c1d7784f39a0e60376991e7a99 --days 12 --compare --profile --all-ticks --trace-citizens 7363,5026,3155,6547,6555,3638,7178,3715,8167,3494 --checkpoint .tools/after1470 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1470.json
```

## 0.11.210 · Sustained headless tests

**Verification.** The campaign runner streams daily measurements with `--soak-log`. All four daily state checks from the local day 1,432 archive passed with logging on and off, and both rotating slots matched byte for byte between 0.11.209 and 0.11.210. Day counters, carried goods, short meals, timing, stale write fields, overwrite protection and unchanged simulation state have a regression check. The Release build, administration suite, both long administration scenarios and interrupted saves passed. This update changes tests and documentation only. The installed game is the verified 0.11.209 export.

**Results.** [Five serial tests](PERFORMANCE.md) covered 72 daily samples and 18 verified checkpoint writes. Daily population, route backlog, waits and tick times matched the aggregate reports. Moving crowds dominated the two largest synthetic starts. Neither completed construction. The town hall food reserve sustained them through the test. Keep the existing stress workload unchanged when comparing fixes. Trace the eight workers assigned in each capital through initial gathering, building and homecoming, including people who have never rested. Repeat with ordinary multi-town campaigns. Longer memory tests, graphical frame measurements, keyboard coverage and [other work](#current-scope-and-next-checks) remain open.

**Verified local continuation.** A separate run from day 1,432 passed 26 daily reloads and a fresh campaign library check. Local day 1,458 matched the measured run exactly. SHA-256 `128F3CCBF1B44174E1797C58306A598306DB83F6446C6E50F23D6D4093156CBD`. All 20 nations retained sovereignty and full meals. There were 20 births, three old-age deaths, six buildings completed, ten improvements and two settlements founded. The endpoint had 6,416 residents and 69 overdue travellers, with no continuous marches, persistent loads or pending replans.

**Continue here.** The official national save remains [year 1,065](Docs/Endurance/README.md). Continue the local campaign from `.tools/verified1458`. The two commands below generate year 1,066 and day 1,470. Use a fresh output name if retrying a trace.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1065/run-8d48b1ff4c6d414d9adc901728f61a41 --days 24 --compare --profile --all-ticks --trace-citizens 109420,109143,108125,108946,109656,109714,111298,111440,107807,109912 --checkpoint .tools/through1066 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1066.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/verified1458/run-f1bee76abcad4744a326ae7f4bcd1015 --days 12 --compare --profile --all-ticks --trace-citizens 5135,8166,4008,8033,5140,3386,3807,7284,3385,7075 --checkpoint .tools/after1458 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1458.json
```

## 0.11.209 · A way home before war

**Passage.** A settlement normally reviews its link to the capital every three days. When a foreign gate pass has expired, the AI now respects the four-day exit period and verifies that a town is actually cut off before issuing a demand. It records the town and checks the route during negotiations. An old demand with no stored town binds to the first still-eligible town when reviewed. No new field is written on unrelated demands. The embassy can locate the player's own disputed structure without changing permission.

**Checks.** The Living World suite ran nine outcomes in each combination of local and national stores with fog on and off. An expired pass blocked the only gate. With a still-valid reason, the AI declared war at the deadline. It withdrew on renewal, loss of residents, abandonment, transfer or when an opening elsewhere in the wall restored the route with the gate intact. A replacement town did not inherit the deadline. Older saves were tested both blocked and restored. Reloaded and uninterrupted decisions matched. All 13 Release suites and the Debug, staged and installed Windows smoke tests passed, including selecting a disputed gate. The day 160 player campaign retained its 262.4 score, 38 exact daily comparisons and original artifacts.

**Local continuation.** All 12 daily reloads and a fresh campaign library matched through day 1,432. Six births and two old-age deaths brought the population to 6,399. All nations ate full meals. The audit found 91 overdue travellers, no repeated loaded journeys and no queued replans. The 80 fresh strategic reviews found no active dispute. Compressed SHA-256 `4573979373D26536BA09F53C048426D96496656251681B3871F0684C1B7D74FB`.

**National continuation.** [Year 1,065](Docs/Endurance/README.md) passed 24 daily comparisons and a new campaign library round trip. There were 173 births, 115 old-age deaths and 11 structure improvements. All 20 nations retained sovereignty, had full meals and ended with a combined 7,036 residents. The audit found 131 overdue journeys, no queued replans, continuous marches or persistent loads. All 160 strategic reviews found no active dispute. The walled-town test is controlled evidence. No new natural conflict occurred here.

**Continue here.** Both runs used `.tools/p209b/SimulationChecks.dll`. Use the following commands for year 1,066 and day 1,444. Keep the official branches separate from timing tests. Investigate the long commutes, the development of frontier interests and the [remaining scope](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1065/run-8d48b1ff4c6d414d9adc901728f61a41 --days 24 --compare --profile --all-ticks --trace-citizens 109420,109143,108125,108946,109656,109714,111298,111440,107807,109912 --checkpoint .tools/through1066 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1066.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1420/run-2e7b22c5ec8842cd9c9d94a3203a296f --days 12 --compare --profile --all-ticks --trace-citizens 4657,4246,2820,4655,6977,6294,6659,4885,3502,3527 --checkpoint .tools/after1432 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1432.json
```

## 0.11.208 · Daily food access

**Performance.** Two baseline trials preceded the optimisation. A separate profile found 565 courtyard searches in eight measured days. The relief review now uses an already confirmed reachable source only when that source alone can cover the home from current unreserved food. Combined stores retain their summation order. A lower bound using the actual road sampling arithmetic skips unaffordable courtyard edges. Alternate pricing before the visibility check made no consistent improvement and was discarded.

**Evidence.** The [paired trials](PERFORMANCE.md) used the local day 1,420 checkpoint. The median worst day transition fell 24%, allocated bytes fell by 41.12 MB and 679 fresh store searches were avoided. The p99 tick median rose 4.06 ms. All eight day 1,430 archives and daily nation reports matched. These trials are disposable comparisons. Continue the official saves from [year 1,064 and day 1,420](#011207--freight-queues). All 13 Release suites and the Debug, staged and installed Windows smoke checks passed. The player campaign was byte-identical through its day 160 victory. The next checks include a sustained test with repeated saves, late diplomacy under fog and remaining [scope](#current-scope-and-next-checks).

## 0.11.207 · Freight queues

**Delivery replay.** Both runs began at the verified day 1,408 save and traced all 1,344 ticks. Worker 6064 took 18 food from farmhouse 2645 to warehouse 625. Worker 7539 carried eight textiles from mill 2408 to shop 761. Moving a guard earlier delayed the food until day 1,417 and left the textile arrival unchanged. That experiment was discarded.

| Load | Control on 0.11.206 | 0.11.207 | Ticks saved |
| --- | --- | --- | ---: |
| Food | Day 1,412 at tick 158,116 | Day 1,409 at tick 157,712 | 404 |
| Textiles | Day 1,418 at tick 158,803 | Day 1,409 at tick 157,715 | 1,088 |

**Limits.** After eight loaded days, an AI relief or retail carrier on a long detour can walk around the congested stretch. A blocked worker can deliver within 0.75 metres of another real receiving position in the same column. The segment to the slot and on to the door must be clear. No change to saves, manual orders, payouts or reserved stock. Tests cover the wrong column, recent loads, paused automation, human control, treaty freight, stock conservation and a loaded save.

**Local continuation.** Day 1,420 passed 12 daily reloads and a fresh campaign library round trip. The 20 nations ended with 6,395 residents after seven births and one old-age death. There were 72 overdue travellers, no persistent loads near one spot and no queued replans. In both runs nation 6 had 98.8% meal coverage on day 1,409. All other nation-days reached 100%. Compressed SHA-256 `FB3BF0576DB7868EB96C724CDA80DD4F9CFBB935EEAB63E00C312A9B950FD62E`. The published player campaign retained the same orders, chronicle and day 160 victory, including 38 matching daily saves.

**National continuation.** [Year 1,064](Docs/Endurance/README.md) passed 24 daily comparisons and a new campaign library round trip. There were 264 births and 262 old-age deaths. All 20 nations retained sovereignty and had full meals. The year ended with 6,978 residents, 122 overdue journeys, no queued replans, continuous marches or repeated loads. All 13 Release suites and the Debug, staged and installed Windows Godot smoke checks passed.

**Continue here.** The following commands use the official 0.11.207 checkpoints. Compare long trips and patrols, review the next food alerts in nation 6, and follow the [outstanding checks](#current-scope-and-next-checks). The control used `.tools/p206c/SimulationChecks.dll` with `--resume` at day 1,408, the same 12 days and citizen filter as the previous release and `--output .tools/base207.json`. The official run used `.tools/p207tests` with daily comparisons.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1064/run-3d6bc535982e4eacb5058ff815d6f4c0 --days 24 --compare --profile --all-ticks --trace-citizens 109231,107983,111858,109104,109591,112551,107764,109350,109623,111530 --checkpoint .tools/through1065 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1065.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1408/run-bd90e9b22b7e4c13ad848b931593f6d5 --days 12 --compare --profile --all-ticks --trace-citizens 6553,2476,6450,4556,5995,6622,4657,6376,3715,7179 --checkpoint .tools/after1420 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1420.json
```

## 0.11.206 · Returning home

**Home access.** On an overdue trip to a former home, a resident now requests a route to the current home through the normal bounded queue. Manual, recent, loaded and queued journeys keep their orders. A large guard group around a workplace can make way for someone who has missed a year of rest. The civilian still has to walk to the home. The first experiment changed routine journeys and failed the fogged naval test. Limiting the correction to the existing late-pedestrian rule restored the island scenario and the exact [published player campaign](Docs/Campaign/README.md).

**Comparison.** Worker 6574 was last rested on day 1,314. The 12-day control from day 1,396 stayed on the same trip. A corrected address alone was insufficient. The marketplace crowd prevented the worker from departing. With both changes, the worker reached home 6627 on day 1,398 and rested every other day through 1,406. The correction passed manual orders, reserved citizens, regular trips, shared entrances, carried resources, company and reload cases. All 13 Release runs passed, including the fogged naval return on day 244. Debug and both Windows smoke runs passed.

**Local continuation.** The day 1,408 save passed 12 daily comparisons and a fresh library round trip. It has 6,389 residents, seven births, three old-age deaths, 20 sovereign nations, full meals and 74 overdue trips. Two freight loads remained near their starting points. A further 12-day control confirmed worker 6064 delivered 18 food on day 1,412 and 7539 delivered eight textiles on 1,418. SHA-256 `0D5120201BAD6AC5B498EB1218B18522F331CEC0CB939C9F8771B531D04099EE`.

**National continuation.** [Year 1,063](Docs/Endurance/README.md) passed 24 daily save comparisons and an exact campaign library round trip. There were 112 births, 84 old-age deaths, 6,976 residents, 21 home improvements and 20 sovereign nations. Every meal was fully covered. At the end there were no queued replans, continuous marches or repeated loads, with 131 overdue trips left to investigate.

**Continue here.** Use the verified runs below. `.tools/through1063` and `.tools/after1396` were earlier experiments. The official runs used `.tools/p206c/SimulationChecks.dll`. The subsequent profiler in `.tools/p206report` adds conflict review counts. Compare staggered guard relief at busy freight stops against `.tools/base207` from day 1,408. Trace the food delivery near farmhouse 2645 and the textile delivery near market 761. See [remaining work](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/verified1063/run-b347b1fec7a54195b86ec2567152fd57 --days 24 --compare --profile --all-ticks --trace-citizens 107272,108978,111711,111858,107387,111985,108856,112008,107937,111530 --checkpoint .tools/through1064 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1064.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/verified1408/run-325bf5285f264924b67ef915065caaf7 --days 12 --compare --profile --all-ticks --trace-citizens 6064,7539,4246,6803,3925,3502,7354,4070,6553,4966,6962,3275 --checkpoint .tools/after1408 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1408.json
```

### Peacetime follow-up

All six [opening campaigns](#early-coalitions) continued from day 161 to day 366. All 20 nations in each campaign remained sovereign, with full meals and no new wars in these 205 days. The first 160 days used the 0.11.205 openings. The additional days used 0.11.206. Resume the respective `.tools/d205s<seed><fog|open>/run-…` folder with `--days 205 --checkpoint <new-folder> --checkpoint-every 205 --checkpoint-slots 2 --audit-checkpoints`. Local reports use `.tools/c206s<seed><fog|open>.json`.

| Seed | Fog | People on day 366 | Additional defensive signatures | Structure improvements | Overdue travellers |
| --- | --- | ---: | ---: | ---: | ---: |
| 42 | Off | 4,040 | 36 | 32 | 30 |
| 42 | On | 3,944 | 42 | 32 | 30 |
| 2412 | Off | 4,069 | 51 | 30 | 36 |
| 2412 | On | 3,915 | 47 | 28 | 46 |
| 7193 | Off | 3,913 | 39 | 39 | 32 |
| 7193 | On | 3,813 | 38 | 38 | 42 |

With `--profile`, the campaign runner now counts fresh decisions in `performance.conflictReviews`, excluding warm-up and repeated days with no review. The diplomacy-off control counted zero. A new 100-day seed 2412 Huge fogged run recorded 710 reviews with 11 declarations after negotiation failed. In both 0.11.204 checkpoints, using one warm-up day and six measured days, all 40 decisions per world found no current dispute backed by local evidence. This does not determine whether more territorial or economic competition would be justified. Investigate the incentives before changing the balance.

## 0.11.205 · Defence forecasts

**Diplomacy under fog.** War previews now list eligible allies and protectors only after contact. The AI applies the same filter and estimates each partner's strength from visible units or a current mission report, taking the larger estimate. Declaring war still calls every eligible partner. Pact warnings use the same active dates and treaty kinds as the declaration itself.

**Evidence.** The six [early coalition scenarios](#early-coalitions) repeated on this build with the same compressed day-161 archive hashes for each seed and fog setting. The change made a difference in controlled patrol disputes. A current report at 80% confidence with an upper estimate of 20 added 16 to opposition for a known ally and zero for an unknown partner. Both inventory modes and all 13 Release runs passed. The actual call, conflicting treaty, expiry, reload, war preview and cancellation tests passed. The day-160 player campaign was unchanged. Godot Debug, staging and installed Windows smoke runs passed.

**Continue here.** Use the 0.11.204 checkpoints below. The control for 6574 spent another 12 days heading for the old home and ended 44.4 metres away, last rested on day 1,314. Verify an automatic destination correction through the existing replan budget and protect manual orders and valid doorways.

## 0.11.204 · Neighbourhood deliveries

**Economic stability.** AI nations with local inventories and at least three days of food check residential access after serving meals. A neighbourhood unable to reach enough free food for another meal can request physical freight from up to three separate donors. Each route needs a different delivery point and a reachable idle adult. Paused administration, manual orders, existing relief and protected materials take priority. Donors retain a reserve of at least 75% of their uncommitted stock at the time of planning. The existing single-trip order stores the load on the worker.

**Controlled tests.** One carrier helped some households but worsened the minimum in the earlier window. Separate routes restored full coverage over all 24 days from the original day 1,348 save in `.tools/relief204.json` against three short days on 0.11.203. Overdue journeys rose from 73 to 79. From the original day 1,372 save, the previous 12-day control `.tools/base204l.json` had six short days and a 90.14% minimum. This build had two with a 99.33% minimum. The first day's result was identical. Carriers cannot repair yesterday's shortage.

**Local continuation.** The original day 1,372 campaign advanced through day 1,396. Four short days, all in Ravenford, with a low of 94.08% on day 1,388. There were five births, one old-age death, 6,385 residents, 72 overdue trips and no unresolved replans. Both 24-day local runs passed daily comparisons. A fresh library save matched the day 1,396 archive with SHA-256 `7A0BA85EA93A3D2C8CFCFBE6C28B530B279BC99A44056038E54AB251C6935C67`.

**Checks.** All 13 Release suites passed, including the new physical delivery, stock conservation, player ownership, protected supply and loaded replay test. The player's day-160 campaign was unchanged. Godot Debug and both Windows smoke checks passed.

**National continuation.** Year 1,062 passed 24 daily comparisons and a fresh library round trip. All 20 nations remained sovereign. There were 6,948 residents, 108 births, 49 old-age deaths, 29 structure improvements, 125 overdue trips and full meals. Both runs ended with no persistent cargo, continuous marches or queued replans. Use `.tools/supply/Explore Year 1062.cmd` to [open the archive](Docs/Endurance/README.md).

**Continue here.** Verify defence commitments under fog, including previously unknown protectors. Local worker 6574 moved from house 6431 to 6627 but still has the former home's destination. Check new moves and existing saves. Continue monitoring Ravenford's local deliveries and overdue journeys.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1062/run-7f88c675b339489dbe7b4ea7d450a6be --days 24 --compare --profile --all-ticks --trace-citizens 109777,111862,109187,111344,109656,109816,107241,108410,108452,109367 --checkpoint .tools/through1063 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1063.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1372/run-96e9896845bc489ba7327f4537ea6408 --days 12 --compare --profile --all-ticks --trace-citizens 6574,2350,3445,3540,4989,2588,4008,3464,6376,2999 --checkpoint .tools/after1396 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1396.json
```

## 0.11.203 · Access to shared food stores

**Local economy.** Eight residents at Ravenford house 4111 could reach two empty stores on days 1,343 and 1,348. No direct exchange could supply them. The new search follows chains of public draws and only switches claims up to the quantity actually replaced at the last reachable store. Full, partial and unavailable stock cases passed with disconnected food, a construction reservation and save/reload. No new persisted fields.

**Replay and continuation.** Replaying 12 days from day 1,336 in `.tools/meals203.json` restored full meals on all days. Continue from the original day 1,348 world, preserving its history. Over 24 more days, the 0.11.202 control in `.tools/base203l.json` recorded 11 days of short meals and a minimum of 92.09%. The revised build had three short days and a minimum of 97.79%. All 36 reload comparisons passed. Day 1,372 ended with 6,381 residents, 17 births, two old-age deaths, 20 sovereign nations, 73 overdue journeys and no queued replans, continuous marches or repeated loads. The checkpoint matched a fresh library save. SHA-256 `08F11CB60D5D4C5AC75FCCAAFF5314F0FFA9A1825A6A35883039C9BF33F97C35`.

**Verification.** All 13 Release suites passed. The player campaign matched the published day-160 run. Godot Debug, staged and installed smoke tests passed. National inventories do not use this local allocation code. The national checkpoint remains at year 1,061.

**Continue here.** Check whether an idle worker can deliver surplus to a reachable store for homes 5184 and 5557. On day 1,370 no further exchanges could help. Preserve manual workers, reservations and existing supply contracts.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1061/run-8b730be40cc742e9b2172d42bf160f7f --days 24 --compare --profile --all-ticks --trace-citizens 108951,107214,109257,109350,109518,110366,107483,107743,111147,111530 --checkpoint .tools/through1062 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1062.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1348/run-2c6635ee65364309b8d8dc85ed20ca25 --days 12 --compare --profile --all-ticks --trace-citizens 6574,6803,3502,6815,3253,5140,5416,4228,5227,5393 --checkpoint .tools/after1372 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1372.json
```

### Early coalitions

Six fresh Huge maps ran for 160 days from five citizens per nation with 20 AI nations, national stocks, diplomacy and peaceful starts. All 20 nations in every world remained sovereign and every day had full meals. The table counts defensive alliance signatures and wars with more than one defender. These are observations from three paired seeds, with no performance claims.

| Seed | Fog | End population | Wars | Last declaration day | Defensive signatures | Wars with allies | Combat deaths |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 42 | Off | 1,634 | 3 | 72 | 5 | 0 | 0 |
| 42 | On | 1,569 | 9 | 78 | 3 | 2 | 71 |
| 2412 | Off | 1,647 | 3 | 75 | 14 | 2 | 20 |
| 2412 | On | 1,532 | 11 | 76 | 14 | 1 | 112 |
| 7193 | Off | 1,595 | 2 | 67 | 15 | 1 | 7 |
| 7193 | On | 1,464 | 11 | 73 | 7 | 1 | 169 |

Fog runs recorded more wars on all three seeds. Every war had ended by day 161. Late-game diplomacy and the visibility of defence commitments still need investigation. Local files use `.tools/d203s<seed>open.json` or `.tools/d203s<seed>fog.json`. Repeat the following for each seed with a fresh output path, adding `--reconnaissance` for fog.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --seed 42 --size Huge --nations 20 --all-ai --days 160 --diplomacy --checkpoint .tools/repeat42open --checkpoint-every 160 --checkpoint-slots 2 --audit-checkpoints --output .tools/repeat42open.json
```

## 0.11.202 · Commuter housing

**Housing access and autonomous planning.** On a staggered six-day review, AI settlement and trade plans can now improve full homes near jobs. At least two workers must have missed eight days of rest with homes 29 or more metres from their job entrances. Existing reachable vacancies take precedence. The normal crew, construction cost and local route rules apply. Only upgrades without maintenance qualify, with two days of local meals, eight days of national food, payroll and building reserves protected.

**Room allocation.** The first experiment left new rooms for the next daily housing review. Unhoused residents had already taken all the local openings before that review. Now the longest waiting eligible workers can change address at completion, freeing their old beds. Arrival reservations are rechecked and nobody moves physically through this decision. No saved fields changed.

**Checks.** Both inventory modes passed new held-worker, disabled automation, food, pay, vacancy, priority, builder release and mid-upgrade reload cases. All 13 Release runs, Debug and the staged and installed Windows builds passed. The day-160 campaign matched the published daily results, orders, chronicle and saved states.

**Endurance.** Both checkpoints passed fresh campaign-library round trips and every daily reload matched. Year 1,061 ended with 6,889 residents, 97 births, 51 old-age deaths, 28 house upgrades, 20 sovereign nations and full meals. In a matched 24-day control there were no upgrades. Measured between home and job centres, civilian assignments at least 29 metres apart fell from 1,402 in the control to 1,266. Overdue trips fell from 169 to 147. The [archive](Docs/Endurance/README.md) has a local `.tools/supply/Explore Year 1061.cmd` launcher.

**Local comparison.** Day 1,348 had 6,366 residents, two births, one old-age death, 20 sovereign nations and six house upgrades. Long assignments fell from 769 to 763. Overdue travellers increased from 68 to 72. Neither run ended with a replan queue, persistent cargo or continuous marches. Ravenford had 99.28% and 97.94% meal coverage on days 1,343 and 1,348 respectively, identical to the control. SHA-256 `081F301DBF0B78208715B497A7F4C7A4EAE0BA2D3B02753EAE4AF71B9C0ED9BC`.

**Continue here.** Inspect the meal draws for house 4111 and the two empty stores 474 and 2318. Repeat the previous local segment before extending the current campaign. Watch travellers 6574 and 1681 between home and work. See the [remaining scope](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1061/run-8b730be40cc742e9b2172d42bf160f7f --days 24 --compare --profile --all-ticks --trace-citizens 108951,107214,109257,109350,109518,110366,107483,107743,111147,111530 --checkpoint .tools/through1062 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1062.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1336/run-1b1b94e6e0d940d9a6ee643a0f1806e3 --days 12 --compare --profile --all-ticks --trace-citizens 6574,1681,2350,2312,1836,2533,3422,1741,3460,7125 --checkpoint .tools/after1348 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1348.json
```

## 0.11.201 · Daily household costs

**P3 and P4.** Buyers are rebuilt per transaction in reusable storage. A single-account home bypasses a redundant grouping. Contact checks are now grouped by nation, with world visibility still redrawn for each viewer. Tests compare shared addresses and separate purchases, including equal balances and a payer at the cutoff. No persisted fields changed.

The [matched benchmark](PERFORMANCE.md) compared four runs of each version. All daily nation reports and final compressed states agreed. The median p95 fell from 15.39 to 14.53 ms. The median p99 increased from 48.67 to 49.72 ms. Investigate that tail separately from the faster visibility pass.

All 13 Release suites and all three Godot smoke runs passed. The preserved Release runner is in `.tools/g201tests`. Continue from the 0.11.200 commands below. The unmodified 24-day and 12-day controls in `.tools/base202n.json` and `.tools/base202l.json` ended with 169 and 68 overdue travellers. Of 784 houses in the national starting world, 781 are exactly full and none have received an upgrade.

## 0.11.200 · Guard traffic and endurance

**Q2, Q3 and P3.** A rotating retry lets a stalled guard find a clear approach even if previous sidesteps repeatedly reset the wait before its turn. A workshop or house can now request the same relief as a barracks. When movement is blocked on every side, one nearby free defender can yield after the existing worker and resupply checks. The affected guard retains the post. Movement, gates and collision still apply.

**Controlled comparison.** From the two exact starting files under 0.11.193, eight days on 0.11.199 left three national and three local soldiers marching on unchanged routes. All six reached guard duty on this build. The national trips for 105763, 109294 and 110016 ended within 319 ticks and each guard held the original position through day 25,441. Local archer 6242 had made no progress in 896 control ticks. The new route took the archer out of the queue beside the toolworks.

**Verification.** All 13 Release runs passed, including new workshop relief, manual orders, company protection, return trips, limited food and reload cases in both inventory modes. The day-160 player campaign matched the prior orders, daily reports, chronicle and all state files. Debug, staged and installed Windows smoke checks passed.

**Endurance.** Year 1,060 and local day 1,336 completed with 24 and 12 daily comparisons respectively. The national world has 6,843 residents after 68 births and 63 old-age deaths. The local world has 6,365 after two births and one old-age death. Both have full meals, 20 sovereign nations, no pending replans, no uninterrupted marches and no repeated nearby loads. There were still 146 and 80 overdue civilian trips respectively. Both checkpoints matched fresh library round trips. Local SHA-256 `E07225DB04CF2E717E339332A39DF38634C4F3F9D39F9902424E5EA5DFCFA0C1`. The [national archive](Docs/Endurance/README.md) is available through `.tools/supply/Explore Year 1060.cmd`.

**Continue here.** Profile the local meal and retail passes and compare the resulting saves. Check the oldest commuters independently of the cleared guards. No national structures were completed in this year. Inspect the causes of long-running frontier plans and the [other open checks](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1060/run-d064197f6493466c805f3955854ab7ea --days 24 --compare --profile --all-ticks --trace-citizens 107385,109004,107983,111617,107647,108838,108958,108998,111421,106838 --checkpoint .tools/through1061 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1061.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1324/run-8c259d6fb413455d85077f85b524aa33 --days 12 --compare --profile --all-ticks --trace-citizens 4989,6574,1681,6622,1565,2350,5886,2312,7777,3776 --checkpoint .tools/after1336 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1336.json
```

## 0.11.199 · Government dropdown

The Nation Designer loaded all 144 governments but an explicit zero maximum width left the popup just 1 × 450. It now opens at 260 × 450 for the full list, with a scrollbar. Smaller selections use less height.

**Verified.** The updated `--smoke` check opens the popup and checks its size, scrolls to the final entry, selects Writers' Republic with Enter and clicks Car Brand in the filtered Business list. It checks that each choice closes the popup and updates the government details. Both selections passed in Debug, the staged Windows build and the installed game at `.tools/supply/SOVEREIGN.exe`. Render checks at 1440 × 900 and 1280 × 720 showed the full list and the Fantasy filter, including the 20-nation layout at 110% scale for the full list at 720p. To inspect the open menu, use `--render-check --designer --government-popup` and add `--signature-check` for the filtered version. No simulation or save format changes.

## 0.11.198 · Governments and signature traits

The [government guide](Docs/Governments.md) lists all 144 choices, four signatures per government, leader rules and pair bonuses. The original government and trait identifiers remain in place. Profiles store the same two trait IDs as before. The catalog resolves signatures, shared traditions and the pair effect on load. Restore also handles old regime changes that carried a founding signature into a different government.

**Verification.** All 13 Release simulation runs passed. Run `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --governments` to check 576 distinct signature effects and 3,614 offered combinations, including 864 signature pairs. This also checks generation, legacy traits, all 144 saved successions, the three specialist electorates, champion selection and measured construction and research rates. A fresh temporary campaign library reloaded the year 1,059 archive with an exact state match.

**Windows.** Debug, staged and installed export smoke tests passed. The windowed check also passed with display and audio enabled. The [designer](Docs/Governments.png) was checked at 1440 × 900 and 1280 × 720, including a full 20-nation roster at 110% interface scale. To reproduce the pair preview use `--render-check --designer --signature-check` with an output path. Add `--huge --large-ui` for the compact layout. The checks exercise search, filtering, shared traits, the two-slot limit, the pair bonus and reusing a saved Pirate Republic preset with a custom flag.

**Handoff.** The Windows build is installed at `.tools/supply/SOVEREIGN.exe`. Both the year 1,048 and year 1,059 checkpoint hashes remain unchanged. Earlier campaigns retain their choices but use the new trait values. A newly generated roster can differ from the same seed in earlier versions. Campaign play balance across the entire roster has not been measured over long runs. The separate long-campaign investigation remains at the two commands under 0.11.193.

## 0.11.197 · Market streets, roads, coast and release verification

**Delivered.** The [capture gallery](Docs/Graphics/README.md) shows the Windows build. Opaque street details join the existing building mesh cache. Each pier bakes to a single mesh fitted to its berth. Lanterns use the same local coordinates as their posts and share the window mesh. The wind clock drives flicker and freezes with pause or reduced motion. Gate lighting follows the gate's transform. The road grade comparison and live map use the same paving material. The paving, water and mineral shaders reuse the terrain texture.

**Verification.** Debug and Windows release builds compiled and passed smoke checks, including the staged and installed game. Playback reached the Windows mixer, and the packaged assets include all 33 new WAV imports. The interactive housing check passed on Windows at 1280 × 720 and 1440 × 900 in the installed game. It covered three interface scales, both inventory modes, saved bounds, invalid releases, interrupted infrastructure drafts, five performance presets and campaign equality. All twelve simulation test runs passed. Seventeen Windows render checks passed, including the reversed, rotated and undersized housing previews, market day and night, road entrances, all five road grades and combat. The [matched benchmarks](PERFORMANCE.md) used the same battle and city scenes as the pre-change build.

**Performance follow-up.** Short-run frame rates varied substantially and the new medians were lower. A longer alternating test with the same day 1,146 save is the next useful performance check. Compare presentation, lighting and tick times across each of the eight camera phases before attributing the difference to one system.

**Handoff.** The three requested improvements are installed at `.tools/supply/SOVEREIGN.exe`. The year 1,048 and year 1,059 checkpoint hashes still match their pre-update values. The graphics and sound work did not advance either campaign. Resume the earlier gameplay investigation from the two commands under 0.11.193 when requested.

## 0.11.196 · Effects and environmental sound

The library gained 30 short mono cues and three stereo loops. All 33 were generated and mixed for SOVEREIGN at 24 kHz, including layers from existing effects. Audio choices run only in the view. The combat and work animations retain their contact markers and share the bounded spatial player pool. The listener samples known water and visible buildings every 380 ms, fades four beds and leaves the simulation random stream untouched. Levels live in `user://sound-levels.json` outside campaign saves.

**Verified.** All twelve Release simulation suites passed. Godot imported the assets and the Debug build compiled without warnings. The windowed Windows smoke test passed with real mixer output including the new save, reload, cancel and channel isolation checks in a disposable profile. `--render-check --sound-mix` captures the new menu. All 33 WAV files passed PCM format and peak checks. The stereo loop seams measured below each recording’s mean adjacent-sample difference.

**Next.** Finish the scenery work and publish the combined Windows build. The gameplay checkpoints and follow-up under 0.11.193 are unchanged.

## 0.11.195 · Housing placement clarity

The map canvas projects the four ground corners with the active strategy camera. It is below the controls and ignores pointer events. The preview and commit share the same bounds check. The shading and house icons use the existing plot sample. Counts are estimates. No housing or save format changes.

**Checks.** Debug built cleanly. The Windows viewport test passed at 1440 × 900 with 85%, 100% and 110% interface scales across national and local inventories. It checks forward and reverse drafts, undersized drags, release over the HUD, the exact saved bounds and reload. The five performance presets still produced identical campaigns. The render checks use `--render-check --district-drag` with optional `--reverse`, `--tiny` and `--rotated`.

**Next.** Complete the requested environmental graphics and effects mix, publish the combined Windows build, then repeat the viewport and performance checks. Gameplay investigation remains paused at the two checkpoints under 0.11.193.

## 0.11.194 · Graphics and animation

The player requested a visual pass before continuing the year 1,059 investigation. This is a presentation change. No simulation rules, saved fields, nations, government definitions, custom presets or campaign data changed. The zoom adjustment runs on new player starts only. The [gallery](Docs/Graphics/README.md) contains reproducible camera and motion checks.

**Rendering.** SurfaceDetail shares one mipmapped texture across terrain, buildings and foliage. A second texture marks shade and worn ground from currently visible plots. Clearing uses whole tree IDs, including offset crowns. Vegetation batches are split into 82-metre cells and swap silhouettes at map scale. BuildingParts stores material categories per face, reuses opaque meshes and keeps cloth, crops, livestock, gates and sails independent. Visible vessels have a smoothed pose and a separate wake. Reduced motion suppresses wind, roll and secondary movement.

**Motion.** UnitView interpolates the last simulation interval with no prediction. Feet plant in world space for the stance phase. Close-up poses add fitted footwear, cuffs, armour, fabric folds, contact shadows, dust and weapon trails. The simulation still resolves all movements and strikes. The frame captures use the same poses with a fixed presentation clock in disposable scenes.

**Verification.** All 12 Release suites passed. Debug, staged and installed Windows smoke tests passed, including four fractional positions with pauses between them and comparison of campaign data. The installed build rendered 12 still scenes and four 864 × 540 motion clips without warnings. Each clip decoded to 60 distinct frames covering 2.5 seconds. SHA-256 checks for both year 1,048 and 1,059 matched the original archives. The current Windows build is in `.tools/supply`.

**Performance.** The [Ultra comparison](PERFORMANCE.md) averaged 103.2 FPS in the battle and 81.2 in the mature city. The later .193 controls averaged 114.9 and 87.9. The city still has frame-time spikes, with a 309 ms worst frame in the final trials. All samples finished with no pending ticks or saves. Profile the camera transitions and save frames separately before any further rendering optimisation.

**Continue here.** The latest gameplay checkpoints remain national year 1,059 and local day 1,324. Resume the independent traveller investigations and use the two continuation commands under 0.11.193 when gameplay work resumes.

## 0.11.193 · Guard approaches across the posting area

Q2 / Q3 / P3. The garrison planner places guards as far as 10.5 metres from the barracks. Use the same distance for recovering a tangled route. A guard less than five metres from its assigned post with a bend left can test a short walk around a neighbour, checking free space along the exit. Straight approaches keep their route. Longer approaches still require seven remaining waypoints. No change to player orders, formations or arrival radius.

**Verification.** All 12 Release suites, Debug, staged and installed Windows smoke passed. The new cases walk the short approach in both storage modes and check the direct route stays intact. The [player campaign](Docs/Campaign/README.md) matched .192 across commands, daily results, chronicle, screenshot states, 38 crisis comparisons and the final save. Four-day port and voyage comparisons passed. From year 1,058 none of 11 traced soldiers reached guard duty in the eight-day control. Seven reached it in the first two days with the change, including 107713 and flag bearer 110579. They held their posts through year end. Soldier 105282 left the roster. Three stayed on the same march throughout.

**Endurance.** National day 25,417 had 6,838 residents, 1,099 soldiers, 72 births, 78 old-age deaths, full meals and 142 overdue travellers. Local day 1,324 had 6,364 residents, 1,612 soldiers, three births, one old-age death and 79 overdue travellers. Minimum coverage was 99.63% in Halcyon on day 1,314. Both carriers 4349 and 8144 cleared their 18 textiles. Soldier 7785 reached guard duty. Both worlds retained 20 sovereign nations with no pending replans or persistent nearby loads. Both fresh library checks passed. Local SHA-256 `520B552E22EBA882F214943917FC7B6A2D2C3F777DF86C2A338B8C918A2209A8`.

**From year 1,048.** The 11 national reports from days 25,153–25,417 and 13 local reports from days 1,168–1,324 have contiguous dates and populations. All 420 days used reload comparisons. The national world recorded 1,077 births and 1,078 old-age deaths with every meal served. The local world recorded 37 births and 16 old-age deaths. Its lowest daily meal coverage was 99.25%. The runs test save continuity across releases. Long-term diplomacy, field logistics and performance still need the independent checks below.

**Continue here.** Inspect the three uninterrupted national marches. Soldier 105763 covered 613 metres in a small area. Soldiers 109294 and 110016 barely changed position. Locally, archer 6242 stayed still near the toolworks, with a peak wait of 120. Check 2626, 4814, 5091 and 6182 for similar jams. Keep these two worlds separate and use the [remaining checks](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1059/run-5b91aafaa9c9445dae134e2a059fccf2 --days 24 --compare --profile --all-ticks --trace-citizens 106556,109546,107385,107396,109357,105763,109294,110016 --checkpoint .tools/through1060 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1060.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1312/run-ad803bcdb2a044b885ed6eac39a75634 --days 12 --compare --profile --all-ticks --trace-citizens 3502,5041,1436,3209,4629,2626,4814,5091,6182,6242 --checkpoint .tools/after1324 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1324.json
```

## 0.11.192 · Ending a successful AI supply trip

Q3 / M1. An independent AI guard could refill before reaching the service point, restore its stance and keep walking into other guards for days. A completed return now ends in a hold at the soldier's actual position. A previously saved ordinary move to an occupied approach can also end on a new physical issue at the same depot if a friendly guard is already posted within the normal arrival radius. Company, manual, queued, rally, raid and active operation handling remains separate. No new save fields.

**Verification.** Debug, staged and installed Windows smoke, all 12 Release suites and seven focused supply cases passed. The earlier story log comparison detected a change. Two independent replays matched daily reports, orders, chronicle, screenshot saves and final state byte for byte. The new [campaign guide](Docs/Campaign/README.md) records 86 citizens, 84 grain in 14 shipments, 11 sea deliveries, 38 crisis comparisons and four daily reload comparisons each from the port and voyage. The old player strategy reached peace on day 117, four days earlier.

**Local campaign.** Two runs from day 1,300 used the same local-supply save and no player intervention. One of 13 traced soldiers ended the control on guard duty and seven did on this build. All seven switched within two days. Halcyon's minimum meal coverage rose from 99.25% to 99.63% in this sample. Both runs had two old-age deaths. Day 1,312 had 6,362 residents, 1,612 soldiers, seven births, 72 overdue travellers, no pending replans and five nearby persistent marches. Twelve daily reload comparisons and a fresh library round trip passed. Local SHA-256 `113FF41210B00A11E95B7BD1F5E6EA14131C8381540C6934C208E43601A72CB6`.

**Continue here.** Follow textile carriers 4349 and 8144, guard 7785 and the five persistent marchers. Test the independent guards with fewer bends or a short distance to their post from year 1,058.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1058/run-ebee9ac324b248359f84918009e4e343 --days 24 --compare --profile --all-ticks --trace-citizens 107385,108263,111423,106519,106678,107713,110579,108327,105282,105763,108486,109286,109294,109468,110016,110428 --checkpoint .tools/through1059 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1059.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1300/run-bde510dc46ac4cd7b6fd4d8a02de926f --days 12 --compare --profile --all-ticks --trace-citizens 3743,3502,1380,3333,1322,4349,8144,2626,4814,5091,6182,6242,7785,3874,6190,6575,6676,7318,7556,7744 --checkpoint .tools/after1312 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1312.json
```

## 0.11.191 · Finding interrupted routes and measuring full marches

Q2 / P3 / M1. After eight blocked steps a guard with seven or more waypoints remaining near a friendly barracks can check for a short walk around the jam to rejoin the final post. Staggered every 32 ticks. Uses normal collision, road revision, route and cost limits. Covers AI units without companies, manual orders, objectives, deployments, raids or active operations. The new checkpoint audit tracks unchanged move orders tick by tick, including distance walked, displacement, peak traffic wait and manual control. Four metres is a screening threshold for inspection.

**Verification.** All 12 Release suites, both story logs, 38 crisis reloads and Debug, staged and installed Windows smoke passed. Tests cover both inventory modes, preserved orders, unobstructed segments, replay, interrupted marches and genuine progress. From 1,057, all six traced soldiers marched throughout eight control days. With the change 108617, 108910, 109042 and 109791 reached guard duty and held it through the end of year 1,058. Two remained blocked. Soldier 107713 walked 57.6 metres and flag bearer 110579 walked 9.5 metres with almost no net progress.

**Endurance.** All 36 daily reload comparisons and both fresh library tests passed. National day 25,393 had 6,844 residents, 1,088 soldiers, 76 births, 71 old-age deaths, full meals, 156 overdue civilians and no nearby persistent cargo. Eleven of 13 uninterrupted marches ended close to the start. Local day 1,300 had 6,357 residents, 1,613 soldiers, no births or deaths, a meal minimum of 99.99975%, 73 overdue travellers and one nearby load of 18 textiles on 4349. All six traced civilians rested. Thirteen of 14 uninterrupted marches ended nearby, including several soldiers targeting an occupied service point. Zero pending replans in both worlds. Local SHA-256 `76E31C1C81D5840E6BC68EE7A6A3CA0AFCB8D2865C1335B14729AACD88ECBCAF`.

**Continue here.** Investigate marches persisting after a successful ration pickup, then the short blocked detours and [remaining work](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1058/run-ebee9ac324b248359f84918009e4e343 --days 24 --compare --profile --all-ticks --trace-citizens 107385,108263,111423,106519,106678,107713,110579,108327,105282,105763,108486,109286,109294,109468,110016,110428 --checkpoint .tools/through1059 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1059.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1288/run-a0f54f912a764200b7354d9e0b48cfe5 --days 12 --compare --profile --all-ticks --trace-citizens 5041,1460,2412,3731,4657,4349,2626,3874,4814,5091,6182,6190,6242,6575,6676,7318,7556,7744,7785 --checkpoint .tools/after1300 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1300.json
```

## 0.11.190 · Large-population camera and save measurements

P1 / P4 / P6. Debug, staged and installed Windows smoke passed. One discarded pilot caught Godot handle errors in the pointer test. Stopped disposing injected mouse events immediately upon dispatch. With the viewport handling the reference, all 12 Release trials passed the same log, viewport, input, camera phase, memory and autosave checks. No engine warnings or errors in the accepted runs. The new flag is opt-in. Standard script workloads remain available.

Three serial 20-second trials at each of four population levels delivered 33 of 33 autosaves, with one active write at most, no unfinished writes at measurement end and no pending simulation ticks. The 50,000-person trials showed up to 22,268 people, 54.60 ms p95 frames and a peak sampled 594 MiB working set. Their slowest capture took 110.79 ms including 104.40 ms for the detached state. [Measurements, reproduction and interpretation](PERFORMANCE.md). These are short tests. Sustained large-world memory and limiting frame spikes remain open.

**Next.** Use the .189 commands below. Check the two stalled independent guards and record sustained march orders separately from commutes.

## 0.11.189 · Clearing a route through a garrison

Q2 / P3 / M1. Once every four planning reviews, one nearby AI resident or uncommitted guard can take an ordinary collision-checked step. With at least eight soldiers within six metres of a barracks, the search may check 32 people out to five metres if a blocker is within 1.1 metres. A year-old freight order is eligible near housing too. A lone post keeps the existing 24-step fallback. Opponents, protected orders, unprovisioned guards and roads still constrain the move.

**Verification.** All 12 Release suites, both updated story logs, 38 crisis reloads, Debug, staging and installed Windows smoke passed. Tests cover the ordinary post threshold, crowded garrison with seven manually posted soldiers, a loaded textile carrier, nearby residents with pending tasks, human control and identical reload. On ten-day probes of .187 the .188 AI left 108477 heading home, 109055 heading home and 4573 carrying 12 textiles. The new build let all three rest by days 25,349, 25,352 and 1,283 respectively.

**Endurance.** Both fresh library imports and 36 daily reload comparisons passed. Day 25,369 had 6,839 residents, 1,066 soldiers, 85 births and 84 old-age deaths. Full meals. All five tracked civilians rested. There were 138 overdue travellers and no nearby persistent cargo. Two independent marchers, 108910 and 109042, walked 115 and 98 metres but advanced no more than 0.2 metres over 24 days. Investigate the crowd beside barracks 687. National day 25,369 is the next baseline. Local day 1,288 had 6,357 residents, four births, one old-age death and 70 overdue travellers. Halcyon served 99.62% on day 1,279. Both food carrier 2350 and textile carrier 4573 cleared their old loads. Worker 1133 was harvesting repeatedly. Check 1264 with 0.924 food near the previous position. Both worlds had zero pending replans. Local SHA-256 `C7E476DFC8BD8599489F2D1D01F909262BB9DDBA84721425BF111AEAA34CBE87`.

**Continue here.** Reproduce the two delayed postings, inspect late journeys, and pursue the [remaining work](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1057/run-0907df34c21545049735733025e9e941 --days 24 --compare --profile --all-ticks --trace-citizens 109139,111225,111423,106551,107743,108910,109042,109772 --checkpoint .tools/through1058 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1058.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1276/run-306eed500e4342d3a4a2adc27edca87c --days 12 --compare --profile --all-ticks --trace-citizens 1133,3502,1436,5026,5436,1264 --checkpoint .tools/after1288 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1288.json
```

## 0.11.188 · Housing materials and long-term economic recovery

Q1 / A1 / M2. Once a day, after a year of overcrowding, a computer nation may fill a vacant quarry or lumber camp if it lacks the next house's stone or wood. Food, wage pressure and staffing limits take precedence. Check the actual resource and delivery routes, leave manual and queued orders alone and keep the leader, builders and cargo carriers at their jobs. No free materials or changes to save data.

**Matched recoveries.** Each run resumed the same day-366 .187 Archipelago checkpoint with all optional rules in the .186 matrix. The control ran for another 48 days on .187. The experimental run used the new staffing rule, including a daily reload comparison on seed 19. The affected nation is the third on each map except seed 58 where it is the second.

| Seed | Control people / beds | New people / beds | New stone | Control crowded days | New crowded days |
| --- | ---: | ---: | ---: | ---: | ---: |
| 2 | 35 / 34 | 54 / 58 | 242.58 | 328 | 0 |
| 19 | 29 / 26 | 46 / 50 | 229.53 | 346 | 0 |
| 42 | 29 / 26 | 48 / 50 | 189.84 | 352 | 0 |
| 58 | 39 / 34 | 56 / 58 | 331.80 | 340 | 0 |
| 2412 | 37 / 34 | 56 / 58 | 304.81 | 334 | 0 |

The five controls ended with zero stone. The changed runs had two to five quarry workers per affected country. Another nation on seed 58 served 97.82% of meals on day 409 and recovered on day 410. The same control stayed at full meals. The only deaths in both sets were from old age.

**Fresh 365-day campaigns.** Final populations in seed order were 196/186/157, 162/169/150, 194/178/142, 188/160/189 and 187/174/153. No country ended overcrowded. There were 24 island deliveries, no deaths and no wars. Minimum daily meals fell from 96.68% to 96.28% on 19 and improved from 90.86% to 93.16% on 42. The other three maps served full meals. Local evidence is in `.tools/prior*.json`, `.tools/recover*.json` and `.tools/p188-arch*.json`.

**Verification.** All 12 Release suites passed. The new tests cover both materials with each inventory model, manual and queued orders, carried goods, the leader, a food crisis, staffing limits and repeat reviews. The earlier day-160 log comparison detected a change. With a stronger Crimson March the war lasted 18 days, the enemy declined the first peace offer and Aurelia won with 261.7 points. Two replays matched orders, daily figures, history and final save bytes in addition to the 38 daily comparisons. Updated the [illustrated campaign](Docs/Campaign/README.md) and retained a link to the earlier edition.

**Next.** The two .187 archives and commands below remain current. On ten-day probes worker 2350 cleared the load and rested, 4573 was still carrying the same 12 textiles and 108477 still had not rested. Investigate repeated detours before the next continuation.

## 0.11.187 · Domestic sea relief, delivery routing and year 1,056

M7 / F3 / P3. A daily review checks how much food residents can reach on a separate shore. Under five days of food requests up to fourteen days of provision from a home port. The planner protects four days of food for the whole population on the departure shore, in addition to checking available dock stock, reservations, hold space, incoming storage and hostile vessels. An uncrewed ship or a closed port can still delay relief. Player ships remain manual.

**Verification.** All 12 Release suites, the two day-160 logs, 38 crisis reloads and Debug, staged and installed smoke passed. Exported 1280×720 Fleet checks covered raid, pickup, patrol avoidance, guard duty and stand down. The autonomous expedition replay also checks a loaded relief ship across reload, full and partially filled ports, reservation and home stock protection, loss of a port and manual diversion. [Matched timings](PERFORMANCE.md) isolate the delivery route change.

**Island observations.** From the unchanged day-366 .186 seed 19 save, ship 146 unloaded 72.47 at dock 204 on day 368 and 71.46 at dock 149 on day 374. Over 24 compared days the Verdant League had two short-meal days, down from 17. Starting over on all five .186 maps, seed 19 received ten deliveries, finished with populations 36, 162 and 29, and reached minimum meal coverage of 96.68%. Seed 2412 received four deliveries and finished with 190, 177 and 37, minimum 99.07%. The other three seeds retained their previous final populations and minimum meals. There were no wars or deaths in the five new runs. One country per map still had zero stone, an empty quarry and 280–304 consecutive days of overcrowding. Another 48 days from each endpoint left all five quarries idle and all five countries overcrowded. Test staffing recovery against these inputs next.

**Endurance.** All 36 daily comparisons and both fresh library imports passed. National day 25,345 had 6,838 people, 1,042 soldiers, 93 births, 89 old-age deaths, full meals and 158 overdue travellers. Four tracked people rested. Worker 108477 walked 109.9 m going home with 0.1 m net movement and last rested on day 25,301. Local day 1,276 had 6,354 people, two births, one old-age death and 67 overdue travellers. Halcyon served 99.97% on day 1,267 and 99.25% on day 1,273. All five tracked people rested. Investigate 2350 with food and 4573 carrying textiles since day 1,255. Both kept the same cargo near their starting position. Neither world had outstanding replans. Maximum individual treasury discrepancies were 0.026 and 0.017 gold. Local SHA-256 `D77CF19CD13DF5866DC6B88A4EC8A674F3D6B9873C80C201E7E85C122F318ED3`.

**Continue here.** The trace includes both local haulers. Recheck housing, recovery, meal access and long frames alongside the [remaining tests](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1056/run-e50cb851b26f4610a91666e9ac6b38c7 --days 24 --compare --profile --all-ticks --trace-citizens 108477,106504,109055,106260,111506 --checkpoint .tools/through1057 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1057.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1264/run-fc1a32e58c8548e0b9e4684b4acb5b9d --days 12 --compare --profile --all-ticks --trace-citizens 4400,888,2350,1133,2533,4573 --checkpoint .tools/after1276 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1276.json
```

## 0.11.186 · Budget continuity and island stress tests

E1 / F3. Added `nations[].budgetDays` to the optional checkpoint audit. Tested open spending, per-nation receipts, paired discrepancies and rollover into a second interval. No campaign schema change. All 12 Release suites passed. The campaign story matched both published logs and all 38 reload states.

Five unmodified Standard Archipelago maps ran for 365 days each, with three AI nations, fog, local stores, diplomacy, currency, seasons and communities. The three countries on each map began with five workers each. The table shows the lowest daily national meal coverage, summed days with missed pay across nations and the largest absolute per-nation treasury discrepancy over the entire run. Small rounding differences remain in the float flow counters.

| Seed | Final populations | Minimum meals | Nation-days in arrears | Largest gap in gold |
| --- | --- | ---: | ---: | ---: |
| 2 | 197, 184, 37 | 99.04% | 3 | 0.0221 |
| 19 | 37, 110, 29 | 95.17% | 3 | 0.0149 |
| 42 | 185, 177, 29 | 90.86% | 2 | 0.0239 |
| 58 | 184, 39, 191 | 100% | 1 | 0.0500 |
| 2412 | 188, 128, 37 | 95.00% | 3 | 0.0253 |

All 15 survived. None went to war. Every seed had at least one country below 40 people. On seed 19 the eight residents of house 209 had an empty dock 204 within reach. Over 6,000 food was held nationally, including 414 at dock 61. Transport 146 had been back since day 171. A further 24 days with daily comparisons reached 95.18% minimum coverage and zero voyages. Investigate post-settlement shipping next. Continue both main saves from the .185 commands below.

## 0.11.185 · Treasury statements and year 1,055

E1 / M4.2. Display the exact treasury including its fractional remainder. Both inventory models support the common gold statement independent of the currency setting. The new optional marker distinguishes missing payroll history from zero pay in standard campaigns. Existing pre-currency saves keep the last day's totals. Currency controls are unchanged. No migration of flag data, profiles or governments.

**Checks.** All 12 Release suites, both published logs, 38 crisis reloads and Debug, staged and installed Windows smoke passed. Tested all four inventory and currency combinations, opening and closing entries, 5,000,000.0625 gold, unauthorised viewers, standard saves with no payroll breakdown and recovery after a daily close. The exported `--render-check --treasury-check` selected a different spectator nation, opened household accounts and verified the selected nation and unchanged save on return at 1024×600 and 1280×720. [Aurelia's day 45 statement](Docs/treasury.png) shows 19.22 received and 20.70 spent. The currency panel was checked separately.

**Endurance.** All 36 daily comparisons and both fresh archive imports passed. Replaying from .184 in the previous build reproduced every daily nation row, events, deaths, wars, voyages, diplomacy, standings and victory for both periods. The new payroll fields intentionally differ in the standard save. Each endpoint had full meals, no pending replans, no identical cargo positions and no nearby loads without rest. All ten tracked people rested, including wood carrier 1080. National day 25,321 had 6,834 people, 1,040 soldiers, 98 births, 95 deaths from old age and 137 overdue travellers. Local day 1,264 had 6,353 people, four births, three deaths from old age and 57 overdue travellers. Local SHA-256 `AFB954658AF158FFFADAC7D5E76C5C2ABD1F814FCDA46F96BBC334DBC46145B3`.

The national treasury total declined from 61,721,118.55 to 61,695,698.30 gold this year. The last payroll was 3,053.70, wage tax 376.72 and military upkeep 732.95. No outside market earnings were recorded on that day. Local treasuries were 112,172.92 gold in total, with 2,389.00 in outside earnings on the last day. These worlds have different ages and rules. No new wars emerged in either continuation.

**Continue here.** Use the two verified archives below. Inspect the longest journeys, compare sovereign reserves and diplomatic activity across nations and investigate long frames at day transitions. Recheck concentrated naval defence, alliance coordination under fog, recovery of occupied capitals and [the rest of the open work](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1055/run-b48ca987f41b4646afc6569ea9ced340 --days 24 --compare --profile --all-ticks --trace-citizens 108477,109980,107571,106329,107162 --checkpoint .tools/through1056 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1056.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1252/run-baa5e3534e4c431c948838ced7097c5b --days 12 --compare --profile --all-ticks --trace-citizens 5041,2413,4989,3964,2650 --checkpoint .tools/after1264 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1264.json
```

## 0.11.184 · Residential traffic, shortcut labels and year 1,054

Q6 / P6 / M1. The lane check applies to a homebound AI worker after a year without rest. Only an idle adult ahead of them within 1.1 metres of the walker and within 0.65 metres of the route can yield outside their own dwelling. A ten-day comparison from day 25,273 had worker 108103 moving 51.8 m with 0.6 m net displacement and no rest on .183. They rested on days 25,274 and 25,282 on .184. The full replay reached another rest on 25,290.

**Checks.** All 12 Release suites, both campaign logs and 38 crisis comparisons passed. Verified the lane in both inventory modes, including the same order after a reload. Debug, staged, installed and graphical Windows smoke passed. Tested physical and logical key disagreements, symbol and letter labels and fallback with synthetic events. Inspected **Keyboard shortcuts** at 1024×600 and 1280×720. Testing actual non-US keyboard hardware remains open. See [the three current Windows trials](PERFORMANCE.md).

**Endurance.** All 48 daily reload checks matched, with full meals, zero pending replans and three fresh library imports. National day 25,297 had 6,831 residents, 1,039 soldiers, 103 births, 109 deaths from old age, 175 overdue travellers and no repeated cargo alerts. All five monitored people rested. The local campaign reached day 1,240 and then 1,252 with 6,352 people, a total of three births and two deaths from old age. Carriers 923, 1767 and 3776 were near the same spot on day 1,240. All cleared their loads before day 1,241 and rested by day 1,242. Day 1,252 had 65 overdue travellers and wood carrier 1080 near the previous position with 10.13 wood. Local day 1,240 SHA-256 `EB5480E6DFFE3DD1E22F600BC7835D0FF9204BC8B7AC6B937D9A6A36FA766C65`. Local day 1,252 SHA-256 `C3249997955A0C7B761B8542DB16A4BBD3873916864AF3DA23005E196DF24D56`.

**Continue here.** Check treasury sources and outgoings in both economies, follow 1080 and the oldest travellers, then continue [open checks](#current-scope-and-next-checks). Keep both archives separate.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1054/run-d88a23d8f09f46498107f84e41f774b0 --days 24 --compare --profile --all-ticks --trace-citizens 106953,110187,110279,106647,108838 --checkpoint .tools/through1055 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1055.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1240/run-f74ff0623ea24337bd2126c4b56c3b6a --days 12 --compare --profile --all-ticks --trace-citizens 2228,1080,1133,7462,1593 --checkpoint .tools/after1252 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1252.json
```

## 0.11.183 · Daily site lists

P4. Rebuild ownership groups before each daily pass. Read live stocks and budgets. Rebuild the same list storage on demand for civilian deliveries. The tests include a townhouse transferring to a nation with no treasury and a newly completed marketplace with and without local stores.

All 12 Release suites, published campaign logs, 38 crisis reloads, Debug, staged and installed Windows smoke passed. [Paired measurements](PERFORMANCE.md) include the initial checkpoint pair and three fresh timing pairs. The two initial saves matched byte for byte. The median daily economy stage improved, with slightly worse local p95 and a 152 ms maximum day boundary. These performance checks did not advance the main archives.

Use the .181 commands. In the next ten days of the unchanged national save, 108103 walked another 51.8 m with just 0.6 m net progress and no rest. Inspect the residents of house 5986 next to this path.

## 0.11.182 · Approaching a port under fog

A / M7.2. Of ten failed approaches on .181, six ships encountered patrols and four stopped behind terrain at the ordinary berth. A route must now lead to a plausible sightline before assembly. Charted alternate approaches use the same terrain calculation as live ship sight. A fresh sighting remains compulsory. After the one allowed diversion, the AI may decline a landing with at least as many visible threats as troops and more than one line of fire per soldier on average. A casualty or soldier at half health triggers extraction. The one-second and four-second reviews are mutually exclusive. Recovered soldiers retain their IDs and wounds.

**Checks.** All 12 Release suites, Debug, staged and installed Windows smoke, the two published logs and the 38 daily crisis comparisons passed. Added shoreline tests for a hidden change in port health, an obscured berth on seed 2, concentrated fire and immediate rescue across reload. Verified every phase of the normal raid and return.

**Island starts.** Repeated .181’s five 210-day runs with `--compare`. All 1,050 daily reload checks passed. Seed 2 landed and brought all three back, after losing all three in the intermediate build without prompt rescue. Seeds 42 and 58 also landed. Seed 19 launched no raid. On 2412, two patrols and two unsuitable beaches still prevented assaults. Total combat deaths went from four to two and losses at sea from nine to eight. Seed 58 alone gained a sea death. None used the optional second approach in ordinary play. These five starts are a limited sample.

Keep the year-1,053 and local day-1,228 commands below. Measure the daily economy, trace the long walk of worker 108103 and continue [open checks](#current-scope-and-next-checks).

## 0.11.181 · Landing parties and year 1,053

A / M7.2. The AI can approach a second beach after seeing defenders. Reuse the existing saved attempt flag and record the manoeuvre. A player keeps direct control of the hull. Current visibility gates the risk calculation. No changes to presets or save schema.

**Checks.** All 12 Release suites, both published logs and 38 daily comparisons, Debug, staged and installed Windows smoke passed. Exercised raid, recovery, escort and patrol controls at 1280×720. The seeded guarded landing reduced exposure from six lines of fire to four. Tests cover a full beach, spacing, unseen and remembered enemies, ration shortage, blockade, an unchanged fleet preview and replay during diversion. The autonomous raid came home on day 103. Local stores and fog reached evacuation by day 158.

**Ordinary campaigns.** Ran .180 and .181 for 210 days each with `--geography IslandRealms --size Standard --nations 3 --all-ai --reconnaissance --local-stores` for seeds 2, 19, 42, 58 and 2412. Both versions managed assaults on 42 and 58. Landings fell from three to two. Seed 42 had two fewer combat deaths and seed 58 one more. No spontaneous flanking. Ten .181 missions failed to confirm a hostile port on arrival. Investigate the sight and range checks using these seeds.

**Endurance.** Matched 36 daily reloads, full meals, no repeated cargo positions, no queued replans and both fresh libraries. National day 25,273 had 6,837 residents, 1,037 soldiers, 110 births and 109 deaths from old age. Overdue travellers rose from 150 to 188. Four of five monitored people rested. Worker 108103 walked 101.5 m toward home for 0.5 m net displacement. Local day 1,228 had 6,351 people, two births, one death from old age and 57 overdue journeys. All five rested. Local SHA-256 `19839DF9972450FC11CF2F14BE989D3602B1F25504AE7FF25E5E67C65CA3B1F6`.

Investigate the failed approaches, measure daily economy work and trace 108103. Continue [open checks](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1053/run-49b0f75a80ae46f8a159dc3dc7bf127c --days 24 --compare --profile --all-ticks --trace-citizens 108103,107214,106714,107318,108154 --checkpoint .tools/through1054 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1054.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1216/run-02e12efad2624e79bd3628bbd5aa00af --days 12 --compare --profile --all-ticks --trace-citizens 1796,2350,394,191,3445 --checkpoint .tools/after1228 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1228.json
```

## 0.11.180 · Combined workforce review

P4 / Living World C. RefreshAssignments optionally prepares per-nation lists and a building ID set. The scheduled pass clears them on every review. Ordinary refreshes leave legacy migrations alone. Tests cover cross-border reservations, a newly completed building changing hands, service cleanup, original iteration order, a removed house, a casualty and reload in both stock modes.

**Verification.** See the [matched measurements](PERFORMANCE.md). The 12 Release trials, including a baseline before implementation, showed less work and about 24 MB lower median allocations per six-day run. The national total was slower in these trials. Full 24- and 12-day replays matched the .179 compressed endpoints at year 1,052 and local day 1,216. This repeat does not advance the campaign. Passed all 12 Release suites, both published campaign logs, 38 crisis comparisons and the Debug, staged and installed Windows smoke tests.

Use the .179 commands below. Next address distinct landing positions and approaches to guarded ports under fog, then continue [the remaining work](#current-scope-and-next-checks).

## 0.11.179 · War accounts and year 1,052

B4 / M5.3. The opening daily rate includes market income and, under the currency rules, recorded exports. Below-reference receipts measure a shortfall. They cannot prove the cause. Daily weariness adds service paid relative to reserves, missed pay as a share of upkeep and the share of lost receipts. Default weights are 1, 1.5 and 1. Cap the sum at three, split across fronts and average alongside the other members of the side. Unchanged costs for deaths, campaign duration, hunger and low treasury still apply. Old closed wars remain untouched.

**Checks.** All 12 Release suites passed. War account checks covered overlapping wars, peace on one front, an allied defence, actual pay, restored receipts, missed pay and an older save, with local stores and currency toggled separately. Debug, staged and installed Windows smoke verified the player’s figures. Previewed the day-106 embassy. The two scripted replays agreed on all 38 crisis comparisons each, orders, daily data, chronicle and final bytes. Refreshed the [campaign report](Docs/Campaign/README.md). Crimson March sought peace on day 111 at 46.35 weariness, down from day 115. The final score for Aurelia stayed at 263.3.

**Ordinary starts.** Repeated the .177 ten-case matrix for .178 and .179. The same three iron wars began. Classic Island seed 901 ended its war on day 99 instead of 101, with 123 residents instead of 122 at the end. Archipelago seeds 42 and 2412 kept their original peace dates of 52 and 76. Daily nation data matched .178 in the other nine campaigns.

**Endurance.** All 36 daily reload comparisons, both fresh libraries and full meals passed. The year-1,052 world had 104 births, 101 deaths from old age, 6,836 people and 150 overdue trips. There were no new wars. All five monitored commuters rested and 107081 stayed on guard. Local day 1,216 had one birth, two deaths from old age, 6,350 people and 65 overdue trips. All five monitored workers rested. Local SHA-256 `B0A4F700669C78E68FE7A52E22C9C4AE11A9A40A15AEC0762875EC5471F5CD66`. Neither archive had repeated cargo positions or pending replans.

**Continue.** Measure workforce assignment scans from year 1,051 and local day 1,204 and verify the full endpoints before and after. Resume subsequent gameplay from the following independent saves. Further scope is in [open checks](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1052/run-936ea7d8966b4149a74d1a4699746088 --days 24 --compare --profile --all-ticks --trace-citizens 106414,108103,108773,105951,106480 --checkpoint .tools/through1053 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1053.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1204/run-db02a801d11941c0a69c9e36fa3454af --days 12 --compare --profile --all-ticks --trace-citizens 944,2231,1378,1767,3838 --checkpoint .tools/after1216 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1216.json
```

## 0.11.178 · Crowded home approaches and year 1,051

Q4 / P3 / Living World C. Compared six days from year 1,050 and local day 1,192 before and after the changes. Six of ten monitored commuters reached home under .177, all ten under .178. The .177 archer 107081 passed within 0.516 metres of the post but continued the detour. Under .178 the archer arrived on day 25,205 and was guarding at the checkpoint. Worker 106455 rested on day 25,205 for the first time since day 25,092. Workers 162 and 456 rested on days 1,192 and 1,195. These are selected journeys. Further delays occurred, including a later trip for 108415.

The additional search uses the original shared entrance distance, live spacing and walkable routes. A long wait near a working building can call an independent guard. An idle adult without a job can yield near the returnee’s home. The existing staggered AI review moves at most one. Tests cover both inventories, queues, manual holds, company orders, cargo, walking and reload.

**Verification.** Passed all 12 Release suites, Debug, staged and installed Windows smoke. Repeated the scripted day-160 scenario with unchanged player commands. Both new runs matched on daily totals, chronicle, orders and final bytes with 38 daily crisis comparisons each. The first daily change from .177 was day 138. The Windows result still shows 263.3, 246.0 and 129.5 points. Updated the campaign account, report and day-123 and day-160 captures.

**Endurance.** All 36 daily comparisons and both fresh library checks passed with full meals and no repeated cargo locations or pending replans. Year 1,051 has 6,833 residents, 110 births, 116 deaths from old age and 143 overdue journeys. Day 1,204 has 6,351 residents, four births, one death from old age and 57 overdue trips. Local archive SHA-256 `FF83116D215D1EB18EF4168C5BC0C414FB8303FE338428F56374EBEE33EA81A3`. Continue with B4 wartime costs, the independent campaigns and the [open checks](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1051/run-e95b282786264de7901ea7c58bfdc5d5 --days 24 --compare --profile --all-ticks --trace-citizens 108415,106504,111499,105955,107162,107081 --checkpoint .tools/through1052 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1052.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1192/run-60bf042136de44cea0a8c9d17e13df63 --days 12 --compare --profile --all-ticks --trace-citizens 4989,2788,5140,2236,3497 --checkpoint .tools/after1204 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1204.json
```

## 0.11.177 · Frontier disputes and year 1,050

Living World B3 / M5. The default threshold is three armed troops on the claimant’s land within 20 metres of a populated town, supported by a known military post within 60 metres. The four-day deadline, intelligence age, strength, reserve, route, truce and coalition checks apply. Automatic withdrawal uses available guards and normal movement. A refusal can lead to a single validated declaration aimed at the named post. Relief permits a peace offer. Existing save fields keep their meanings.

**Controlled checks.** Tested under both visibility and inventory settings, including stale reports under fog, lost contact with the post, empty towns, noncombatants, passage grace, a new passage agreement, truce, coalition, inadequate reserves, a manual order, queued orders and company membership. Guards walked home. An unresolved warning reloaded one tick before the deadline and led to one declaration. Moving the patrol away allowed a signed peace. Windows smoke exercised both Embassy buttons.

**Ordinary starts.** Ran .176 and .177 for 100 days each on Standard, three AI countries with five workers each, diplomacy, reconnaissance, peaceful start. Seeds 7, 42, 73, 901 and 2412. Classic Island with local stores had one iron war on 901. Archipelago with national stores had two on 42 and 2412. No patrol disputes in these ten starts. Daily nation data, events, standings, diplomacy, voyages, deaths and wars matched the prior release. Natural frontier escalation remains unverified.

**Endurance.** National year 1,050 had 118 births and 116 deaths from old age. Local day 1,192 had four births and two deaths from old age. All 36 daily comparisons matched, with full meals, no repeated cargo positions, no nearby unchanged loads and no outstanding replans. The local archive has SHA-256 `B36A539E0657580768C3F3149A950E2D78E5CBC5125D914ABE21500E0F8B0AC2`. Both saves reopened from fresh libraries. Passed 12 Release suites, both day-160 logs, 38 crisis reloads, Debug, staged and installed Windows smoke checks.

**Next.** National overdue journeys rose from 137 to 149. Commuter 106455 walked 120 metres with 0.1 metre of net movement. Archer 107081 walked 279 metres with 2.4 metres net. Local overdue journeys fell from 79 to 56. Hauler 1344 rested on day 1,190. Worker 162 still did not get home. Compare blocked arrival approaches, then resume B4 costs and the [open checks](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1050/run-52d5dd4bc51f422d8ea221eb95713e1d --days 24 --compare --profile --all-ticks --trace-citizens 106455,108415,105860,106870,105818,107081 --checkpoint .tools/through1051 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1051.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1180/run-dae524c9aafb49be8cdbbf6734729124 --days 12 --compare --profile --all-ticks --trace-citizens 162,456,313,3652,191 --checkpoint .tools/after1192 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1192.json
```

## 0.11.176 · Daily population counts

P4 / Living World C. Count living residents, including embarked residents, once between regional changes and the end of victory review. Invalidate on any regional asset transfer and at tick cleanup. Debug checks counts against the live population. Added coverage for passenger and casualty counts, cession during ratification, end of review and reload.

Three matched pairs per stock model are in [PERFORMANCE.md](PERFORMANCE.md). Replayed the .175 continuations from year 1,048 and local day 1,168. Both compressed endpoint files match .175 in full. No extra years credited. Passed all 12 Release suites, both day-160 logs and 38 daily reloads, Debug, staged and installed Windows smoke.

Continue with the two .175 commands below. Prioritise B3 and M5 frontier disputes, their peaceful alternatives, and the unresolved travellers.

## 0.11.175 · A blocked guard post and year 1,049

Q4 / P3. The year-1,048 archive matched the recorded SHA-256. The .174 baseline from that save showed none of the five longest overdue workers resting over 24 days. Only one of 20 nearby soldiers changed position. Repeated requests for hauler 106678 at Barracks 347 returned success without a usable post. A failed search now permits a short step for a delayed commuter later in the same review. Limit distant post searches to three candidates and two command attempts per review. Normal movement, manual orders, reserves, company duties and the one-guard limit remain intact.

**Reproduction.** With the same starting save, worker 106236 rested on day 25,157, 106351 on 25,161, 106302 and 106860 on 25,162, and 106052 on 25,166. The last worker is overdue on a later journey. Archer 107081 still walked over 220 metres with only six metres of net progress. Test a blocked military move separately. The occupied-post fixture in `Tests/GarrisonChecks.cs` checks real movement, spacing, the original civilian orders and reload with both stock models.

**Verification.** All 12 Release suites, both day-160 campaign logs, 38 crisis reloads, Debug, staged and installed Windows smoke tests passed. Both archives reopened exactly. The 24 national and 12 local daily comparisons matched with full meals. National stores had 108 births, 110 deaths from old age, 1,005 soldiers and 137 overdue journeys, down from 153. Local day 1,180 has 6,346 residents, 1,612 soldiers, no deaths and 79 overdue journeys, up from 54. No stationary loads in either run. Local food hauler 1344 moved only 0.94 metres between samples with the same load bound for 2262. Local archive SHA-256 `8EDED4B464A598738A5A161ACA0D8DC01BD5A6738D5F44D2754EEB44E6767213`.

**Continue here.** Profile population scans during daily treaty and council work with .175 and verify both endpoints after optimisation. Follow the oldest five journeys in each campaign plus 107081 and 1344. Review active wars, fiscal behaviour and the [open checks](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1049/run-826ea331a6ba4345a2a398da96a0cd7d --days 24 --compare --profile --all-ticks --trace-citizens 106455,106067,107405,106052,106335,107081 --checkpoint .tools/through1050 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1050.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1168/run-9e972c4e83c643be88b4e2a6ad9badaf --days 12 --compare --profile --all-ticks --trace-citizens 1344,5026,7766,2306,3502,162 --checkpoint .tools/after1180 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1180.json
```

## 0.11.174 · Loaded detours and year 1,048

P3 / Q4. On the previous local checkpoint, stone hauler 888 walked 76.5 metres in eight days, finishing only 0.6 metres away with the same 6.0218496 stone. A short exit could lead straight back through a busy gap at Quarry 327. The existing staggered review can now route an overdue automatic carrier around its starting position before rejoining the next leg. A broader trial disturbed unrelated journeys home. The final check only considers uncredited physical cargo with a destination store. No changes to collision spacing, player orders, the destination, stock accounting or the save format.

**Traces.** In the final replay worker 888 reached depot 634 on day 1,157 at tick 129513. The carried amount fell to 4.7486563 at 129516, then to zero at 129528. The worker left for the quarry at 129532 and rested on day 1,162. National food carriers 106656 and 106801 unloaded on days 25,135 and 25,144 at stores 5920 and 1570 after normal depot redirects. Both rested before the end. No stationary or nearby repeated loads at either checkpoint. Four of the five previously longest overdue national walkers still spent every tick going home. Investigate the remaining bottleneck before extending the change to commuters.

**Verification.** Both stock modes passed manual hold, physical backtracking, movement speed, obstacles, unchanged cargo, original goal and mid-detour reload. All twelve Release suites, Debug and staged and installed Windows smoke checks passed. Day 160 matched the two published logs, .173 chronicle and final save byte for byte, with all 38 daily reloads matching. [Windows scale measurements](PERFORMANCE.md) used 12 separate processes at native 1920×1080 with 30 measured seconds each. The mature day-1,146 campaign reached a median 84.83 FPS at 3.991× and a worst frame of 280.67 ms. The 50,000-citizen synthetic capital reached 53.32 FPS at 0.995× with 2,900 visible and up to 474 MiB working set at exit. No pending ticks in either case. Camera and preset differ. Continue with longer active-world trials and measure stutters at day boundaries.

**Shutdown and UI.** Verbose logs traced an intermittent benchmark shutdown warning to audio playback. Both frame and housing tests now use the same post-test audio drain as the smoke tests. Five short verbose 10,000-citizen trials, the interactive 1280×720 housing check and a five-second run of the updated 1080p script exited cleanly. Housing covered both inventory modes, 30 long company names at 110% and equality across five graphics presets, three observers and two frame caps.

**Endurance.** All 24 national and 12 local daily comparisons matched. Since year 1,038 and local day 1,048 the totals are 240 and 120. Both latest archives loaded exactly in fresh libraries. National stores had 80 births, 83 deaths from old age, 24 enlistments, 996 soldiers and 153 overdue journeys. Local day 1,168 reached 6,343 residents with 1,612 soldiers, 54 overdue journeys and no deaths. Both worlds had full meals and no pending replans at the end. Local SHA-256 `4F3721598150061B27774B15F80185D6FF95714E57F65E41D0D0ED04DE2DFEE2`.

**Political activity.** All 20 nations in the older world retained sovereignty, with 14–78 soldiers and a staffed barracks apiece. National reserves ranged from 15.3 to 50.5 days and treasuries from 1.09 to 6.71 million gold. The last year contained 13 non-aggression expiries and 12 signatures, two alliance expiries and three signatures, and a defence vote. The last war still ended on day 94. Local day 1,168 likewise has 20 sovereign nations but saw grain, freight and research agreements during its 12 days. Review strategic incentives separately from actual diplomatic activity.

**Continue here.** Compare the first four home journeys below around Barracks 347 with .174. Check whether a guard can actually leave the crowded area and whether somebody takes the vacated place first. Track actual rest and delivery alongside wait counters. Keep the two save lines separate. See [open checks](#current-scope-and-next-checks) for frame stalls, long-run memory, expeditions and peaceful late-game AI.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1048/run-fb1f5001e5904213b9eb2d3a7b922364 --days 24 --compare --profile --all-ticks --trace-citizens 106052,106351,106302,106860,106236 --checkpoint .tools/through1049 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1049.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1156/run-9cb934504bdc4fa18440e7a0744d5cae --days 12 --compare --profile --all-ticks --trace-citizens 3753,3776,1460,768,1533 --checkpoint .tools/after1168 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1168.json
```

## 0.11.173 · First ration pickup and year 1,047

Q3 / M4. At graduation an independent computer recruit without queued orders or a company can walk beyond the normal 12 metres to a local pickup point if travel at trainee speed would take until the next meal. Limit the search to 37 metres, the route cost to the greater of 18 and 70% of a day’s ordinary walking, and the wait to one day. Pausing or disabling supply still takes effect. Neither stock nor save format changed.

**Reproduction.** From the .170 local day-1,132 archive, archer 6435 at Ravenford Barracks 380 previously graduated 16 ticks before the next meal and coverage fell to 99.69%. With this change he was still walking at tick 127679, deployed at 127680 and Ravenford served full meals. All 12 days matched reloads with full coverage across the whole world. This is a separate diagnostic replay. The main local branch continues from the original .171 day 1,144.

**Verification.** Player and company timing, dawn, supply pause, a real depot debit and mid-walk reload passed. All 12 Release suites, Debug, staged and installed Windows smoke checks passed. Two new day-160 campaigns matched orders, daily reports, chronicle and final save byte for byte. The [replay guide](Docs/Campaign/README.md) records the changed daily totals from day 133 and five new 1440×900 captures. A third run matched both published logs and 38 daily reloads.

**Endurance.** The latest 24 national and 12 local days matched daily reloads, taking the two sequences since year 1,038 and day 1,048 to 216 and 108 comparisons respectively. Both archives reopened exactly from fresh libraries. National stores had 99 births, 97 deaths from old age, 21 enlistments, 975 soldiers, full meals and 175 overdue travellers. Local day 1,156 had 6,340 residents, 1,612 soldiers, 60 overdue travellers, no deaths and a minimum meal ratio of 0.999996. Local SHA-256 `149EB60555CCFC2CE2E1364F54D140DE70ECF24ACA788204D5609D187B9B6F4F`.

**Continue here.** No stationary cargo was recorded, but national haulers 106656 and 106801 are close to their earlier positions with the same food loads bound for 19 and 631. Local hauler 888 is in a similar position with stone bound for 634. Compare movement, handoffs and rest using the commands below. Keep the timelines separate. See [remaining checks](#current-scope-and-next-checks) for day-boundary performance, sustained supply and the long absence of new wars.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1047/run-e883a53577744ca6af3940f2b26c9e87 --days 24 --compare --profile --all-ticks --trace-citizens 106656,106801,106469,106052,106351,106302,106860 --checkpoint .tools/through1048 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1048.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1144/run-0620284361754bbb85ee42f8db5f98f4 --days 12 --compare --profile --all-ticks --trace-citizens 888,3925,3904,5026,1554 --checkpoint .tools/after1156 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1156.json
```

## 0.11.172 · Vacancy checks and exact replays

P4 / Q1. Check daily commuter housing against each nation's currently available beds, accounting for moves immediately in citizen order. No vacancy data survives the review. Replaced the settlement census grouping with one count per home. [Three matched pairs per stock model](PERFORMANCE.md) plus replays from year 1,045 and day 1,132 verified unchanged endpoints. The 24-day result matched the compressed year-1,046 save and the 12-day result matched day 1,144 byte for byte. Continue using the two .171 archives and their commands below. Both stock modes passed the chain of three moves, reserved bed and cancellation case. All 12 suites, day 160, both logs, 38 reloads and Debug and both Windows smoke tests passed.

**Next.** Archer 6435 was the sole missed meal on local day 1,141. In a replay from day 1,132 he began training at tick 127584, graduated at 127664, and set out for a depot about 17 metres away just 16 ticks before the next meal. Test a bounded longer provisioning walk for independent AI recruits. Keep player-controlled and company behaviour, actual stock debits and the one-day limit intact. Reproduce using the .170 local checkpoint, nine days and `--trace-citizens 6435`.

## 0.11.171 · Homeward journeys and year 1,046

Q3–Q4 / P3. An automatic resident walking home with no load or pending tasks can request a lane after missing a year of rest and waiting 24 consecutive steps. One independent AI guard walks 1.5 or 2.75 metres to clear ground, avoiding roads, occupied positions, doorways, combat and assigned duties. No teleport, instant rest, altered collision radius or new save fields. Guard tests caught a second route through the previous repositioning rule. It now also protects a hungry guard from a request by a homebound civilian.

**Verification.** Both inventory modes passed short and prolonged wait checks, explicit player orders, company commitments, field rations, physical movement and reload. All 12 Release suites and day-160 story passed including both logs and 38 reload comparisons. Debug and both Windows export smoke tests passed. From the same year 1,045 checkpoint, the five longest overdue civilians all rested by day 25,084. With .170 all five were still waiting on day 25,105. Over the same 24 days, total overdue journeys changed from 173 to 166, year-long delays from 17 to 10 and overdue travellers waiting at least 24 consecutive steps from 21 to 10. Both runs trained soldiers and served full meals. Investigate the remaining bottlenecks before declaring the crowd problem solved.

All 24 national and 12 local reload comparisons matched with no repeated cargo positions and both archives loaded through fresh libraries. Local day 1,144 has 6,338 residents, 52 overdue travellers, 1,612 soldiers, four deaths from old age and no hunger at the end. Ravenford reported 99.69% meal coverage on day 1,141 with 11.76 days of food. All other daily reports had full coverage. Local SHA-256 `173BCE8B1D3034C88436553A2E253EAE4DB1BD7EF0C1AEACCA49EAB206FEEDF0`.

**Continue here.** Compare daily settlement and vacancy checks with earlier saves byte for byte. Reproduce Ravenford's missed meal from the .170 local day-1,132 checkpoint and check individual rations against household access. Review the remaining delays around barracks 347 and use the [open checks](#current-scope-and-next-checks) for wider testing.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1046/run-55a914889077417ea4bae5a3a3624c25 --days 24 --compare --profile --all-ticks --trace-citizens 106469,106052,106351,106302,106145 --checkpoint .tools/through1047 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1047.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1132/run-aecfc4744c7646968cc415b19bc74abc --days 12 --compare --profile --all-ticks --trace-citizens 923,5041,1767,4929,5315 --checkpoint .tools/after1144 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1144.json
```

## 0.11.170 · Alternative iron suppliers and year 1,045

B3 / M5.1–5.2. Before a mine ultimatum the planner checks whether domestic net production covers the gap by the deadline. At mobilisation strength it can approach one trusted commercial partner, subject to contact, sanctions, observed mine age, access, pay and meal reserves. It uses the normal offer and delivery systems. A promise or a load still travelling does not settle an iron claim. Supply from a third party can resolve it on arrival. The standings show up to three ranked options with `--strategy-debug` for authorised viewers. No save changes.

**Tests.** All 12 Release suites passed. Checked contact, stale intelligence, domestic alternatives, pending offers, passage, completed sales, protected targets and reload in all four fog and stock configurations. The first experiment asked too early and had 14 iron refusals across five island starts. An intermediate experiment failed the scripted food interruption. Limited this alternative to credible mobilisation with spending reserves. The final build passed the original crisis and 38 daily reload comparisons. Two independent runs matched daily reports, orders, chronicle and final save byte for byte. See [the updated report](Docs/Campaign/README.md) for the intentional difference starting day 156. Debug, staged and installed Windows smoke checks passed. Captured victory and atlas at 1440×900 and checked the supply panel on local day 1,120 at 1280×720.

**Ordinary starts.** On both .169 and .170 ran seeds 42, 2412, 7, 73 and 901 for 100 days with `--size Standard --nations 3 --all-ai --diplomacy --reconnaissance` and either `--local-stores` or `--geography Archipelago`. All 30 nations per version survived from five citizens each. The five local results had identical event counts, diplomatic records, standings and wars. Seed 901 had one war. On the islands, both builds had one war on 42. Seed 2412 gained a war on days 70–76 ending in white peace after a two-day garrison. Total island refusals were five. These are outcomes from open play, separate from the staged diplomatic tests and both endurance worlds.

**Endurance.** All 168 national and 84 local daily reload comparisons since year 1,038 and local day 1,048 matched. Both latest archives opened through fresh libraries. Both served full meals with no repeated loads. The national run had 164 overdue journeys, 14 at least one year overdue. No new war and 922 soldiers. Local day 1,132 reached 6,340 residents, 59 overdue journeys, none a year overdue, 103 markets and 31.851 gold of commissions matched by staff receipts. Local archive SHA-256 `766F44180A047FA3F427F6AA57FF852F7E39D3B680432DD8DF2DB98EDE064BF6`.

**Continue here.** Inspect the five longest uninterrupted commutes, especially guards blocking the way home. Validate progress over entire years, the changing troop count and [open performance and campaign tests](#current-scope-and-next-checks). Keep these timelines independent.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1045/run-cf08e1e557c846d0a716053f3a443088 --days 24 --compare --profile --all-ticks --trace-citizens 107511,109223,105263,105229,105818 --checkpoint .tools/through1046 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1046.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1120/run-0f90a048c34a4932b24c98123001f635 --days 12 --compare --profile --all-ticks --trace-citizens 944,1401,1692,4928,3209 --checkpoint .tools/after1132 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1132.json
```

## 0.11.169 · Barracks posts and year 1,044

Q2–Q4 / P3. Independent defenders may walk to clear posts 6.5–10.5 metres from a barracks after emergency supply and cargo checks. Protect active operations, hostile contact, waiting deployments, manual orders, companies and ration runs. Stop dispersing below five eligible guards. An empty-handed automatic worker who has missed eight nights can also leave the last three metres of a blocked trip to work for a real trip home. No save changes.

**Verification.** Tested both stock models, retained orders, safe routes, small garrisons, insufficient rations, no instant rest and identical reloads. All 12 Release suites, the day-160 victory with both logs and 38 reload comparisons, Debug and staged and installed Windows smoke checks passed. Both campaign archives reopened through fresh libraries.

On the first 12 national days, the retained trial had 164 overdue and 19 enlistments against 166 and 12 previously. The first alternative had 174 overdue and another with longer detours had 173. Over all 24 days from year 1,043 the comparison changed. There were 313 independent troops within six metres of barracks instead of 440 and 53 enlistments instead of 28. Journeys at least one year overdue fell from 8 to 6 and sustained waits of at least 24 ticks among overdue residents fell from 11 to 6. Total eight-day overdue journeys increased from 148 to 180, including 113 walkers going home. Avoid assuming faster training reduces all delays. Resident 105801 rested on days 25,034 and 25,052. Check entrances at yards 699 and 230, ordinary commuting in nations 14, 3 and 8, and remaining field logistics. The last national war still ended on day 94. Compare alternative iron suppliers and treaty constraints in separate ordinary starts.

All 24 national and 12 local reloads matched. Both branches served full meals without stationary loads. The local branch reached 6,337 on day 1,120 with 55 overdue and 1,609 soldiers. SHA-256 `33ED1F7FDDC79F457F753C06DCFE9AB5BEC4D450AC74AECB1C3DD5EC1DEC4D09`.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1044/run-45c305b62e0f43d5b4dc1417145f8551 --days 24 --compare --profile --all-ticks --trace-citizens 107511,109223,105263,105229,105818,105801 --checkpoint .tools/through1045 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1045.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1108/run-23d147e778ec4a8fb469ba6031fd6209 --days 12 --compare --profile --all-ticks --trace-citizens 2126,3776,3753,901,1385 --checkpoint .tools/after1120 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1120.json
```

## 0.11.168 · Trace supply and fill grain orders

M4.2–M4.3 / D3 / Q5. The new resource report can be opened through Overview, Economy or Households. It reports the selected country's stock, production, consumption, personal loads, train and ship cargo, project claims, workshop inputs, retail demand and problems with links to the map. AI nations now use single-trip domestic freight for affordable unfilled grain orders after essential factory inputs. The market must be staffed, nearby and short of stock. A country with food pressure or inadequate meal coverage cannot start a trip. No save changes.

[Two one-minute Windows tests](PERFORMANCE.md) reached 84.65 and 60.28 FPS at 3.985× and 3.983×. Frames over 300 ms remain.

**Verification.** All 12 Release suites and day-160 victory including 38 daily comparisons and both logs passed. Tested viewer restrictions, read-only inspection for all goods with both inventories, unfilled orders, reservations, duplicate dispatch, cancellation, loaded freight through handover, delivery accounting and reload. Debug and both Windows export smoke tests passed. The Windows housing check included five presets, three viewpoints and both frame limits. Tested the new panel at 1152×648 on day 1,096 and 1280×720 on day 160. Filters, search, returning after removal of the old panel and campaign equality passed.

Local day 1,108 reached 6,335 residents. Against the same 12 days on .167, final-day grain sales rose from 426.953 to 488.376 units, unmet grain demand fell from 215.424 to 154.417 and overdue journeys increased from 46 to 49. Both served full meals. Shop commissions of 34.905 gold matched staff receipts. The local archive hash is `E69475E242C85C2053AC37B640612FBF298C86D80835E0C9B4DE3E986DD0616C`.

All 24 national and 12 local reload comparisons matched. Both archives reopened through fresh libraries. Year 1,043 reached 6,845 residents and 159 overdue journeys. No stationary loads. Resident 105859 rested on day 25,028. All 377 independent stationary defenders on Hold were within six metres of a barracks. There were 22 at yard 230 alone. Compare automatic defence posts without diverting player orders, companies, active campaigns or personal food runs. Keep the [remaining checks](#current-scope-and-next-checks) open.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1043/run-ccaddea4bf184b61a03cdcbd5923ea55 --days 24 --compare --profile --all-ticks --trace-citizens 105801,107511,107946,109223,105263,105859 --checkpoint .tools/through1044 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1044.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1096/run-914c311f0462435195dc676953795873 --days 12 --compare --profile --all-ticks --trace-citizens 1133,1460,3965,1814,1129 --checkpoint .tools/after1108 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1108.json
```

## 0.11.167 · Market prices and year 1,042

M4.2–M4.3 / D3. Daily quotes use unreserved quantities, recent demand, estimated labour and the measured loaded portion of completed worker freight. Price targets move 20% per review and have base bounds. Freight begun before the new optional pickup timestamp does not add an estimated fee. Paid staff commissions use the existing treasury and individual budget accounts. The [game guide](README.md) explains the rules. No schema bump.

**Verification.** Tested affordable orders at empty markets, a restored supply, rejected and accepted freight, price ceilings, split payments, no double commission, detached snapshots and reload. Matched controls from day 1,084 still showed three soldiers holding old bookings. The new runs released all three and kept the soldiers on guard. They had no new home assigned at day 1,096. The 101 local markets reported 32.672 gold of staff commissions that day, matching individual receipts. No grain freight arrived in this comparison. The first national trial found house 6181 full. Added reservation checks for births and island settlers, and interruption handling. In the verified year 109625 was resting at house 4608 with no hunger. The largest accounts now had 35 members in each campaign.

All 12 Release suites, day-160 victory including 38 daily comparisons and both logs, Debug and both exported Windows smoke checks passed. All 24 national and 12 local reload comparisons matched, with full meals, no repeat loads and 168 and 62 overdue journeys. Both archives passed fresh library checks. Local archive SHA-256 `B250B6C75A1AEB0F1496952D3364C4EBBAFEE65B6826EA1181EEE796A49E3331`.

**Continue here.** Let the player trace a shortage and let the AI fill grain orders with actual surplus freight. Check deferred journeys, supply costs and late-game strategy.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1042/run-53b5518ca5b64d1bae5b5662ddae4c84 --days 24 --compare --profile --all-ticks --trace-citizens 105801,107511,107946,105859,109223,109625 --checkpoint .tools/through1043 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1043.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1084/run-163d403dfeb7401ba491f9adaebfdf1e --days 12 --compare --profile --all-ticks --trace-citizens 1767,230,1317,2650,2959,550,831,2174 --checkpoint .tools/after1096 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1096.json
```

## 0.11.166 · Household formation and year 1,041

M4.2 / M6.1 / M6.3. Grouping is by existing account, nation and settled home. A family's founder or first surviving adult keeps its ID. The new account takes an unused citizen ID after a three-day residence check and a return home. A missing legacy ID represents an individual in budgets, voting, town counts and regional allegiance. No old campaign is rewritten on inspection.

**Verification.** Tested savings, unrelated co-tenants, children in separate beds, payment from a clothed parent, inheritance, ID collisions, migrating families and mid-review reload in both inventory modes. All 12 Release suites, 38 day-160 crisis comparisons and the two campaign logs passed. Debug and Windows export smoke passed. The 1280×720 housing and company controls and both household views passed, including paging and search at 1152×648. All 24 national and 12 local daily reloads matched. The local comparison with .165 put recent clothing coverage at 4,215 of 6,316 instead of 2,953 of 6,315. Local meal coverage dipped to 99.67% and was full at the end. Both recruits 6600 and 7778 now serve. 154 national and 56 local trips were overdue. Both archives passed fresh library checks. Local SHA-256 `61400978AEE923734C9E075F85F02561267CEFD22EA91CB83F909670CD056D85`.

**Continue here.** One domestic traveller can still hold up all branches of a large family. National 109625 left on day 24,947. Local 550, 831 and 2174 are soldiers carrying stale evacuation reservations from before .165. Repair those on simulation advance and check actual arrival. Continue with local prices, transport costs and merchant commissions.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1041/run-99aea23fed6441d0be26a6ff01a45636 --days 24 --compare --profile --all-ticks --trace-citizens 105801,107511,105850,106199,106331,109625 --checkpoint .tools/through1042 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1042.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1072/run-58c629f37ad441d2a4b0734b9d13af8e --days 12 --compare --profile --all-ticks --trace-citizens 6355,3965,1323,4681,923,550,831,2174 --checkpoint .tools/after1084 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1084.json
```

## 0.11.165 · Housing searches and year 1,040

M4.3 / D3. Removed the national-stock path that archived and erased a dissatisfied resident. An unsuccessful voluntary search leaves the person's current job, orders, money and identity intact. A new optional day on the citizen records the request. Entrants reserve actual beds in both inventory modes. Tested failed searches, saved requests, arrivals and mid-route saves with both rulesets. Tested an interrupted treaty and a successful crossing with local inventories. No rewrite of past emigration records.

**Checks.** All 12 Release suites, the day-160 campaign and both recorded logs, 38 crisis comparisons, Debug and both exported Windows smoke runs passed. All 24 national and 12 local daily comparisons matched. Both branches served full meals and finished without pending replans or repeated loads. National overdue journeys rose to 164 and local to 58. Local carrier 1436 rested on day 1,068 and had a different load. Recruits 6600 and 7778 still wait at barracks 611. Both archives loaded exactly. Local compressed SHA-256 `F976497439DDAA6EA75A8FDE12A16EE1060D381B53E5B911845D723A1E939CA3`.

**Continue here.** Investigate very large household groups in both campaigns. At local day 1,072 only 77 household accounts serve 6,302 residents. Review the training queue at 611 and the remaining tasks in the scope table.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1040/run-4f4d90941e024fe48daabffdefc19483 --days 24 --compare --profile --all-ticks --trace-citizens 105801,108074,104997,106024,105212,106702 --checkpoint .tools/through1041 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1041.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1060/run-818e11d69f0b4a0db24cd92df02e727a --days 12 --compare --profile --all-ticks --trace-citizens 4204,1100,456,2191,944,1436,6600,7778 --checkpoint .tools/after1072 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1072.json
```

## 0.11.164 · Store access and year 1,039

P3–P5. The traffic census stores each original position alongside the movement grid and reuses its citizen references for simultaneous construction. Gate checks create a closure once per nation. The bounded store cache holds local walking access only while the road revision is unchanged and no rampart or flood is present. See [matched replays](PERFORMANCE.md). Added coverage for flood, gate, new footprint, reload, population drop and original bucket order.

All 12 Release checks passed. Seed 42 matched both day-160 logs, including 38 daily comparisons. Debug, staged and installed Windows smoke passed. Both inputs matched their .163 hashes. Daily reloads matched all 24 national days and 12 local days. Fresh libraries loaded both checkpoints exactly. No pending replans at either endpoint. The national branch served all meals, recorded 77 enlistments and ended with 146 overdue travellers. Local coverage dipped to 99.62% with 50 overdue at the end. Carrier 1436 changed depots but kept the same load near the original position. Local archive SHA-256 `194FB4996B685C6002641F72829BD59623553AD7C7996A24EF440ED398CF89CD`.

**Continue here.** Follow 1436, 6600 and 7778. Fix national overcrowding removing residents without a real destination, then address household accounts spanning many homes. Compare force levels with supply and wages and continue the open work below.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1039/run-a9a37da3082942299448c916dcbb350b --days 24 --compare --profile --all-ticks --trace-citizens 105532,105521,105580,107558,106702,107353,107061,109592,110070 --checkpoint .tools/through1040 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1040.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1048/run-44aa82008b3e4677b90fa1a7d2b4583a --days 12 --compare --profile --all-ticks --trace-citizens 1264,1533,1378,3800,1436,6600,7778 --checkpoint .tools/after1060 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1060.json
```

## 0.11.163 · Barracks access, year 1,038 and local day 1,048

Q2 / P3 / M9.3. An AI barracks can redirect one unassigned guard when the first paid recruit is stuck at its entrance. Check the destination, queue, assignment, actual blockage and local threats first. After a short sidestep, a saved day of first obstruction allows another review after two days. The ordinary training distance, duration and payment rules still apply. No change to manual orders. The new field defaults to zero in version 24.

**Controls and replays.** On .162 the first four days left 107472 and 106365 at zero progress in yard 893. On the new build the scout and archer enlisted on day 24,891. A first attempt requiring 32 consecutive blocked steps did not help 109539 at yard 388. Tracking the day of obstruction let 109539 finish on day 24,894, followed by 108205 on day 24,895. All four were on guard with no hunger at year end. The local day-1,040 control and trial had byte-identical saves and 7107 had already taken a new load in both. Discarded the experimental change to marketplace access.

**Checkpoint verification.** Seed 2412 continued from year 1,031 and independently from local day 964. All 168 national and 84 local daily reload comparisons matched. In the [national run](Docs/Endurance/README.md) all 20 nations remained sovereign at day 24,913 with 6,848 residents. In the local run all 20 remained fed at day 1,048 with 6,287 residents. Both endpoints had no pending replans and no repeat or nearby loads without rest. Overdue journeys rose to 153 and 58 respectively. Both latest archives loaded exactly via fresh campaign libraries. Local day 1,048 compressed SHA-256 `41F40A45D7DBAFE0A3BF78AB41003BDA5EEC77AFEC8E5ECE0F76BACEF98696C2`. All earlier launchers and the original year 1,031 save remain local.

**Other checks.** The 12 Release checks passed, including interrupted writes, both inventory modes, both 20-nation administration soaks, access, island and all six frontier branches. All four day-160 files matched .162 exactly, including the final save after 38 daily crisis comparisons. Debug, staged and installed Windows smoke passed. The 1280×720 controls check verified both inventories, drawing, companies, borders, display presets and observer changes. The household view passed search, return and paging at 1152×648 on a separate 88-account fixture. The 1440×900 budget used the ordinary day-160 campaign. See [timings](PERFORMANCE.md) for the 1080p trial.

**Continue here.** Examine the oldest five national and local journeys in the commands below. For the national run, check fresh queues at 893 and 388. Local recruits 7136 and 7086 now serve, 7107 rested on day 1,047 and 6600 and 7778 are at yard 611. Audit the effects of more trained troops on supply, routes and wages in peacetime. The last war in the national campaign still ended on day 94. Compare incentives across natural starts. Continue day-boundary profiling and the [remaining checks](#current-scope-and-next-checks). Keep these independent timelines separate.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1038/run-a790af73ed934493bffab9b5c63c84ba --days 24 --compare --profile --all-ticks --trace-citizens 106357,105841,105792,105603,105909,107353,107061,109592,110070 --checkpoint .tools/through1039 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1039.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1036/run-38fde2e34c07451c826110c61656395f --days 12 --compare --profile --all-ticks --trace-citizens 923,5373,14,2662,2997,6600,7778 --checkpoint .tools/after1048 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1048.json
```

### Reproduce the final checks

Run from the project root with the .NET 8 SDK. The directories below are local to this checkout. Use a fresh output folder each time.

```powershell
$out = ".tools/verify-$([guid]::NewGuid().ToString('N'))"
dotnet build Tests/SimulationChecks.csproj -c Release -o "$out/checks"
$checks = "$out/checks/SimulationChecks.dll"
foreach ($suite in @('--administration','--foundations','--late-campaign','--living-world','--save-interruption','--administration-soak','--access-replay','--island-replay','--route-study')) {
    dotnet $checks $suite
    if ($LASTEXITCODE) { throw "$suite failed" }
}
dotnet $checks --administration-soak --transfer
dotnet $checks --frontier-replay "$out/frontier"
dotnet $checks
dotnet $checks --campaign-story "$out/story"
dotnet $checks --archive-slot-check .tools/supply/Year-1038.json.gz
dotnet $checks --archive-slot-check .tools/after1036/run-38fde2e34c07451c826110c61656395f/slot-1.json.gz
$godot = '.tools/Godot_v4.4.1-stable_mono_win64/Godot_v4.4.1-stable_mono_win64_console.exe'
dotnet build Sovereign.csproj -c Debug
& $godot --headless --path . -- --smoke
& ./Tests/Publish-Windows.ps1 -Godot $godot
$game = '.tools/supply/SOVEREIGN.console.exe'
& $game --headless -- --smoke
& $game --audio-driver Dummy --resolution 1280x720 -- --housing-check
& $game --audio-driver Dummy --resolution 1440x900 -- --render-check "--campaign-save=$PWD/$out/story/day-160.json" --person=2 --household-check --household-detail "--output=$PWD/$out/budget.png"
```

## 0.11.162 · Household accounts and year 1,037

M4.2 / F1. Each day's review records actual wages paid, tax, missed wages, short meals and individual payments for grain, clothes and furnishings. The household inspector groups current residents by the retail account key. It displays common gold, including on currency maps. Inherited wealth and free meal draws are excluded from the pay calculation. The private records stay hidden across transfers and observer changes. Nonempty daily records and a review date are additive to version 24. Old saves have no fabricated receipts. No economic decisions or payments were added.

Passed all 12 Release suites including the two 20-nation administration soaks, interruption, access, island and frontier replays. Verified two earners paying multiple sellers, separate tapestry receipts, shared savings with a child, 4% and 25% taxes, a missed payday, a day without food, privacy, old household IDs and reloads in both inventory modes. Seed 42 reached day 160, 88 residents, 90 imported grain, nine maritime deliveries and 38 matched crisis days. Daily, orders and chronicle files equal .160. The final save equals .160 after excluding only BudgetDay and LastBudget.

Debug, staged and installed builds passed smoke, including navigation without a simulation change. Installed 1280×720 controls passed in both inventory modes. Inspected [1280×720 accounts](Docs/household-accounts.png) and the [1152×648 statement](Docs/household-budget.png) on day 160. Verified paging on a separate 88-account fixture and checked a .160 campaign before its first review. Checked the 1440×900 spectator view on local day 1,036. This campaign includes a 134-person account because descendants retain the family ID across homes. Evaluate household splitting separately against retail, food and migration.

[Year 1,037](Docs/Endurance/README.md) reached day 24,889 with 6,849 residents, full meals and 149 overdue journeys, up from 139. No pending replans or stationary cargo. The local branch reached day 1,036 with 6,275 people, full meals and 56 overdue journeys, down from 76. Both latest checkpoints and the original year 1,036 archive reopened from fresh libraries. From year 1,031 and local day 964 all **144 national and 72 local** daily reload comparisons matched. The local launcher is `.tools/supply/Explore Year 1037.cmd`. The day 1,036 compressed local checkpoint SHA-256 is `B89F4B3FA162CC318C1A3F7C151D78565DFC45915A78396F1EF54547738BA0C1`.

Next inspect 107472 and 106365 at the nation 8 barracks and 109539 without a recorded rest. Worker 104954 reached home and rested on day 24,886. Local recruits 5901 and 6867 are guarding as infantry. Check their successors 7136 and 7086 at yard 611. Inspect carrier 7107 with four textiles for shop 404 from mill 2646, loaded on day 1,023. The carrier moved only 0.37 m between checkpoints. Continue profiling day changes, price formation, diplomacy, manual overrides and the rest of the [open work](#current-scope-and-next-checks). Resume these saves separately.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1037/run-dab7d79425d64addae86c23dc26d2705 --days 24 --compare --profile --all-ticks --trace-citizens 107472,106365,109539,107030,105801,105782,104590,106268 --checkpoint .tools/through1038 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1038.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1024/run-06dca90cbe0b476f89b39d2c5fe147ec --days 12 --compare --profile --all-ticks --trace-citizens 7107,456,2335,5241,1632,3215,7136,7086 --checkpoint .tools/after1036 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1036.json
```

## 0.11.161 · Historical save capture

P1 / P5 / M9.3. Detached captures share immutable historical records after recursively checking the field types. Mutable indexes, lists, map bytes, flags and frame arrays are copied. Heirs and town observers retain the array representation on disk. The rendered preview scales the private readback before cropping. No new campaign fields or save version.

Three before and three after trials each for the version 23 day-1,146 input and version 24 year-1,036 archive. The first harness compared the earlier save against the unmigrated input. Separate checks verified that the difference began at the expected version upgrade. The final harness compares with the post-migration state after advancing the live game. All 12 trials passed. The current archive also loaded byte-for-byte through a new library, 41,019,532 bytes on disk. All 12 Release suites, Debug, staged and installed Windows smoke passed, including replacing historical entries, changing map buffers during capture and rotating the save queue. At 1280×720 the viewport check decoded 288×180 JPEGs at all three UI scales in both inventory modes. See [matched timings](PERFORMANCE.md).

Continue both independent branches with the commands in 0.11.160. No elapsed years added for timing repeats. Prioritise the remaining day change costs. The M4.2 account view needs household take-home pay, spending, savings and unmet demand. The scope table tracks the requested agreements in M5.2 and naval outcomes in M7.2. The earlier suggestion of a prisoner exchange is optional.

## 0.11.160 · Barracks access and year 1,036

Q2–Q3 / P4 / B. AI recruits with a recorded rest at least eight days ago may detour around a crowd after repeated waits. Confirm the paid order at the destination barracks before trying the existing bounded detour. Exclude other tasks, supplies, cargo, crews, transfers and player orders. Keep the assigned entrance, training progress and price. Save version stays at 24.

From local day 1,012 the .159 control still had 7785 and 7637 waiting with zero progress 12 days later. On .160 both enlisted on day 1,013 and guarded with 7291. Each had 1.3 food and zero hunger. Citizen 6600 rested on day 1,022. Two runs reached the same day 1,024 compressed save, SHA-256 `48683DD0E024B8B5AF9972C4A2549E4904A50756B69050B5D8116DD9F549C55E`. Population 6,259 with full meals in every nation. Overdue journeys fell from 79 in the control to 76. No stationary freight or pending replans.

The [national checkpoint](Docs/Endurance/README.md) now holds 6,847 residents on day 24,865, with 139 overdue journeys, down from 146. No new war. From the year 1,031 and local day 964 sources all 120 national and 60 local daily reloads matched. Fresh libraries opened both latest saves. The local Windows launcher is `.tools/supply/Explore Year 1036.cmd`.

All 12 Release suites passed, including the stocked training queue regression, both administration soaks, interruption, access, frontier and island replays. All four day-160 story files matched .157 with 38 crisis comparisons. Debug, staged and installed Windows smoke passed. Verified both storage modes, interrupted roads and walls, 30 companies with long names, border controls, five presets, three observer views and 30/120 FPS caps at 1280×720. [1080p test results](PERFORMANCE.md) show slower frames than the historic .97 sample.

Continue from these independent archives. Inspect the trip home for 104954 since day 24,820, the approaches to nation 8's barracks for 107472 and 106365, and the missing rest record for 109539 before changing admission rules. Follow 5901 and 6867 at local yard 611. Profile slow day changes and save capture separately from rendering. See [open work](#current-scope-and-next-checks) for the remaining gameplay and validation tasks.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1036/run-5190b016e51148c382e47ad74569ed9d --days 24 --compare --profile --all-ticks --trace-citizens 104954,104662,105405,105608,104438,107472,106365,109539 --checkpoint .tools/through1037 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1037.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1012/run-89e902053ca946be9f23bc1aef1a1615 --days 12 --compare --profile --all-ticks --trace-citizens 5393,10,923,3549,230,5901,6867,7291 --checkpoint .tools/after1024 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1024.json
```

## 0.11.159 · Windows performance and installation

P1–P3. The current release keeps temporary construction geometry off finished structures, reuses the minimap's ordered building pixels, zeroes per-nation flag counts and releases the benchmark scene before engine shutdown. The collection and finalizer wait occur after the measured window and only in the benchmark. No campaign data changes in this patch.

All 12 Release checks passed, including both administration runs with 20 nations, three access replays, island settlement, all six frontier outcomes and save interruption. Debug, staged and installed Windows smoke passed, including construction phases, repair, release and UI submissions for customs-only counters. The installed 1280×720 controls check passed for both storage modes, interrupted roads and walls, long company names at 110%, borders and campaign equality across five presets and three observers. Captured the installed Embassy at 1280×720 and tariff screen at 1152×648. Three post-update Windows frame trials closed cleanly. [Exact results](PERFORMANCE.md) retain the baseline exit failure, higher input p95, higher median save capture and long frames.

Continue from .158's independent sources. Compare the 12 days from local day 1,012 for trainees 7785 and 7637. The first is reserved at a congested turn and excluded from ordinary civilian detours. Preserve paid training and fixed arrival positions. Also follow 6600 and 7291.

## 0.11.158 · Negotiated import duties and year 1,035

M5.2 / C. Signed grain and iron contracts can carry an integer import tariff. Chosen design limit 25%. The buyer retains the duty from the gross quote. Only the net amount must be available and moves across the border. Counters, acceptance, net minimum bulk price, extension, dispatch, ship investment, receipts, historical delivery and iron-price statistics use the same terms. Relief, tribute and reparations are exempt. All new state defaults to zero in earlier saves.

The four main suites, Debug and Godot smoke passed. Scoped tests cover tariff-only replies through the UI, AI requests for a smaller deduction, wrong signatures, repeated settlement, failed arrivals, renewal, currencies, conservation and all four delivery modes including replays with and without customs. Checked [1152×648](Docs/import-tariff.png). All four day-160 files matched .157.

The national run on .157 reached day 24,841 and 6,846 residents. All 96 national and 48 local reloads from .151 through the latest checkpoints matched. Both endpoints reopened from fresh libraries. There were 146 overdue national journeys, up from 133. No new war. Keep the local 1,035 launcher and prior archives. Resume each timeline independently with the commands below.

Next compare the Windows export with the installed .151 baseline. Baseline run 2 wrote its timings then hit an access violation inside GodotObject.Finalize on shutdown. Verify this separately from the timed section. Continue with [open work](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1035/run-6bbb4322d3464c9c9d435fc8c308a43a --days 24 --compare --profile --all-ticks --trace-citizens 104954,104261,106278,104357,104510 --checkpoint .tools/through1036 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1036.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1000/run-92082e4810ef461d95df915e16339d4f --days 12 --compare --profile --all-ticks --trace-citizens 6600,1385,944,7291,7785,7637 --checkpoint .tools/after1012 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1012.json
```

## 0.11.157 · Return unsold cargo, local day 1,012

Q3 / M4–5. The trapped shipment was still pursuing a grain contract that had expired on day 978. Civilian now checks the agreement before its moving wait. UnassignFreight preserves already-counted loads for ordinary delivery. Keep domestic export staging separate. Freight waiting eight days can try a walkable gap. Idle barracks guards that finished an automatic move can clear the lane unless assigned, under threat or under direct orders.

- From the .155 day 1,000 source all 12 reloads matched. An independent run produced the same compressed SHA-256 `40508F732482B0B058E7C0C00474981DD91E0B1753B52AC20CE0D7FE8D23F047`. A clean library loaded the endpoint exactly. There were 6,248 people, 66 overdue travellers, zero pending replans and no repeated or nearby freight. 7081 emptied the cart and rested on day 1,010, with zero paid grain recorded on 1011. 315 also rested on 1,010. 3774 and 6294 rested on 1,009. Meal coverage dipped below 100% in Halcyon on 1,005 and 1,009 and Briar Watch on 1,008. Check 6600, archer 7291 and Barracks 611.
- Administration, Living World, foundations and late campaign passed. New checks cover a moving iron shipment expiring before arrival, domestic restocking once after reload and the barracks guard exclusions. Two .157 story runs matched including day 160 and 38 daily reloads. Versus .156 the orders, daily report, chronicle, 90 grain and nine sea deliveries match. The final JSON differs in worker positions, inventories and consumption following the trade change.
- The national run through year 1,035 started under `.tools/through1035`. Check for a verified slot before running the first command below. The second is the independent local continuation. Next check negotiated trade tariffs, [performance and remaining scope](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1034/run-e9133af694d84a55bb41c7d28c684fe3 --days 24 --compare --profile --all-ticks --trace-citizens 106088,106331,106812,106556,105152 --checkpoint .tools/through1035 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1035.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1000/run-92082e4810ef461d95df915e16339d4f --days 12 --compare --profile --all-ticks --trace-citizens 6600,1385,944,7291,7785,7637 --checkpoint .tools/after1012 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1012.json
```

## 0.11.156 · Faster shelter searches

P3–P4 / D. ReservedBedsByHome builds one decision-local count for housing, relocation, cross-border shelter and weather. Evacuation immediately reserves successful moves. No retained cache. The new regression covers a foreign reservation, consecutive warnings, loss of a traveller and reuse of a single free bed. Administration, foundations, Living World, late campaign and story comparison passed.

[Warm benchmark](PERFORMANCE.md) reduced the average slowest day boundary by 48.2% in this window. Replaying the full twelve-day local interval from day 988 produced the same compressed day 1,000 archive SHA-256 `61BF5373BE43FC1C26CADD27A97C16AD5BE045E85F1F64EF55016BD788F52A5B`. Keep the two authoritative sources and commands in .155. Next address 7081 at Barracks 262. The stationary defenders finished automatic move orders and the existing barracks rule considers only Hold. Preserve players, companies, raids, delivery terms and exact stock.

## 0.11.155 · Physical overseas refuge, year 1,034 and local day 1,000

M7.2 / M9 / B. New optional Vessel.Passage holds the passenger and two port IDs. Standard citizen, crew and passenger records remain authoritative. Land travel keeps priority. Only known foreign docks can be selected. Ship orders, cargo, raids and passenger transfers respect the reservation. A cancelled journey leaves recognition in force. Both human and autonomous governments can use a protector as host.

Island Realms seed 42 fixture tested unknown and charted docks, loaded and short-crewed ships, AI departure, manual cancellation, recall in transit, loss of both ports, reopening, sinking, rescue and the full walk–sail–walk round trip. Mid-crossing save reproduced the same final state. The setup supplied the treaty, ports and vessel. Natural occurrence remains to verify. Administration, Living World, foundations, late campaign, Debug, Godot smoke and day-160 story comparison passed. No schema increment.

- [Year 1,034](Docs/Endurance/README.md) reached day 24,817 with 6,843 people, 133 overdue travellers and 24 matching comparisons. Local day 1,000 had 6,236 people, 64 overdue, one nearby load and 12 matching comparisons. Both started on the passage build before an extra check while waiting to board. Both final files reopened exactly with the final build in fresh libraries.
- Freight 7081 carrying six food for treaty 1011 moved only 0.09 m between day 988 and 1,000 near Farmhouse **198** and Barracks 262. Citizen 315 is at the other queue near 165. Barracks 611 still has two recruits. Investigate without crediting unfulfilled shipments.
- Next profile housing reservation scans in weather evacuation. Warm .154 attributed about 170 ms of one tick to weather during two wildfire warnings. Preserve identical outcomes. Then inspect stale freight and the [remaining checks](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1034/run-e9133af694d84a55bb41c7d28c684fe3 --days 24 --compare --profile --all-ticks --trace-citizens 106088,106331,106812,106556,105152 --checkpoint .tools/through1035 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1035.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after988/run-5e23ff83af5e4eea83f6e4243d089d85 --days 12 --compare --profile --all-ticks --trace-citizens 315,7081,3774,7291,7785,7637 --checkpoint .tools/after1000 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after1000.json
```

## 0.11.154 · Year 1,033 and local day 988

Q3 / P4. Only uncredited, automatic harvest cargo within 1.25 m over a clear path can cover a missing ration. Tests check eligibility, reserves, exact food removed and subsequent delivery across reload. Administration, Living World, Debug smoke and a 160-day story replay passed. Daily data, orders, chronicle and final save match .151. See [warm trials](PERFORMANCE.md).

- [National archive](Docs/Endurance/README.md) through day 24,793 on .153. All 20 nations remain. There were 6,840 people and 117 overdue trips. All 24 daily comparisons and the clean library check passed.
- A separate replay from day 964 at `.tools/supply976` prevented both missed meals of archer 7291. All 20 nations ate fully in the trial. Keep the original day 976 as the continuation source.
- The original local timeline continued through day 988. All 12 reloads matched and the archive reopened. Archer 7291 recovered from 44 hunger to zero. Halcyon reached 99.62% coverage on day 983. At the end there were 6,228 residents, 79 overdue journeys, no repeated loads and one nearby load. Check carrier 7081 with six food on treaty 1011 near the congestion at farm 165, and follow citizen 315. Preserve protected freight.
- Next implement physical passage for displaced leaders and verify the two independent continuations below. Review [remaining work](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1033/run-cdbe56ac2fad4cca87de815b650dd4fc --days 24 --compare --profile --all-ticks --trace-citizens 106885,104662,105927,105923,104356 --checkpoint .tools/through1034 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1034.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after976/run-88a233a917964e97a180f0926a7c6653 --days 12 --compare --profile --all-ticks --trace-citizens 315,7081,7291,6982,7785,7637 --checkpoint .tools/after988 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after988.json
```

## 0.11.153 · Treaties of protection

M5.2–M5.3 / B3–B4. Append two treaty kinds. The legal proposer is always the protector, including subject requests and counters. Validate both signatures against the current hierarchy, conflicting defence or tribute commitments and the exact war. Reject chains, cycles, duplicate guarantees and stale settlements. The existing tribute ledger handles one debit per day and arrears. An autonomy grant cancels arrears, restores control over military passage and keeps the defence guarantee. A subject cannot declare war or make independent defence and federation commitments. A petition resolves within four days unless withdrawn or contested through DeclareWar. AI protectors prefer compromise or release. Direction and notice fields default to zero in older saves.

Controlled checks passed for AI partnership offers and replies, defence and failed guarantees, blocked policy, treasury exhaustion, succession, counteroffers, duplicate responses, concessions, withdrawal, independence, war settlement and reload. Administration, Living World, foundations, late campaign and Debug smoke passed. Godot submitted and withdrew a petition through the Embassy. Checked [protector](Docs/protection-embassy.png) at 1280×720 and subject at 1152×648 using a staged treaty on day 99. The 160-day campaign matched the published run including all 38 crisis reloads. These diplomatic fixtures do not establish how often the agreements arise naturally.

Year 1,033 began in `.tools/through1033/run-cdbe56ac2fad4cca87de815b650dd4fc` using .153. Confirm its final audit and compare before continuing from the slot. The last verified archives and resume commands are under .152. Next inspect the meal and route failure of 7291 on local days 975–976, then review the remaining [scope](#current-scope-and-next-checks).

## 0.11.152 · National year 1,032 and local day 976

P3–P4. Rebuild the set of active combatants each combat pass and group sites in ID order only when a civilian requests a delivery check. No saved caches. Administration, foundations, Living World, late campaign, Debug build and Godot smoke passed. [Matched measurements](PERFORMANCE.md) include six identical saves and a day transition regression requiring a warm comparison.

Both continuations ran from the exact .151 archives before optimisation. All 24 national and 12 local reloads matched. Each endpoint reopened exactly in an empty library. National day 24,769 had 6,842 people and 124 overdue. No new war. Every nation in the starting archive had an iron mine and over 2,950 iron. All inhabited settlements had capital access. The last war ended on day 94. The two existing grounds for issuing a demand were absent. Investigate other political choices without manufacturing conflict.

The separate local campaign reached 6,216 people and 58 overdue travellers. No repeated loads, no pending replans. Flag bearer 4483 and infantry 7800 were guarding and fed. Archer 7291 had zero rations and 44 hunger after two short meals on days 975–976 at farmhouse 165. Follow the incoming crowd and relief traffic here. The M5.2 treaty list also needs protectorates and vassalage with defence, tribute and independence checks.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1032/run-c3e8686b8d5b41c5be3284337bd04ab8 --days 24 --compare --profile --all-ticks --trace-citizens 105262,105182,106656,106774,107276 --checkpoint .tools/through1033 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1033.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after964/run-6dc27220fd6544299e47c21d55ce6998 --days 12 --compare --profile --all-ticks --trace-citizens 7291,6982,1279,4483,7800,4911,6676 --checkpoint .tools/after976 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after976.json
```

## 0.11.151 · National year 1,031 and local day 964

Q3 / P3 / autonomous military logistics. Once per day a computer nation with local inventories can replace one automatic homebound instructor when every instructor is at least eight days overdue. A reserve worker must have rested recently, have no other assignment and find a real route around the blocked passage. The assignment preserves the original trip. Other automatic jobs and the draft wait for overdue travellers to get home. Training still checks physical attendance. A returning soldier can take a short detour to a clear pickup point. Before daily meal accounting, independent AI soldiers can pass surplus from their packs to a returning neighbour within 4.5 m on a clear line. Donors keep two effort-adjusted meals. No save schema change.

- [Year 1,031](Docs/Endurance/README.md) reached day 24,745 with 6,838 residents. There were 66 births and 65 deaths. All 20 nations had full meals. The 24 daily comparisons matched, making 288 consecutive days from year 1,019. There were 130 overdue journeys, up from 119, no repeated or nearby cargo, no pending replans and no new war. The archive reopened exactly in a fresh library. Keep the local anniversaries including the original year 1,025.
- Main local continuation from .150 day 952. On the unchanged build both recruits were still waiting after 12 more days. In the revised run instructor 3996 reached Barracks 611. Infantry 7838 graduated on day 953 and scout 6895 on day 955. Iona Moor 1857 rested on day 957. Relief alone left archer 6982 starving. With shared meals the entire segment had full coverage in all 20 nations. All 12 reloads matched. The fresh library loaded day 964 exactly with 6,210 people, 84 overdue trips (93 in the control), zero nearby or repeated loads and no pending replans.
- Separate regression branch from .148 day 928 via `.tools/relief940/run-21d81f05f3b94e0b908d0be361188154` to `.tools/relief952/run-e48ced0b9a5344deac25ddf3f75acf5f`. Full meals and exact reloads for all 24 days. Scout 7806 had no food left after day 940 but reached day 952 on guard with 1.95 rations and zero hunger. This branch had 6,192 people, two deaths from old age and one nearby wood load on 7768. Do not splice it into the main continuation.
- All twelve Release suites passed, including the new instructor, locked orders, reservation, obstruction, ration conservation and mid-walk reload checks. Debug, staged and installed Windows smoke, housing input at 1280×720, five presets and three perspectives passed. The [160-day campaign](Docs/Campaign/README.md) matched on two runs including 38 daily crisis reloads per run. The same commands produced nine seaborne deliveries and 263.3 points. All five screens were captured again.

Next trace 109335 and 104598 on the national map and the next training orders at Barracks 611 on the main local branch. Check how the arrival of flag bearer 4483 affects farmhouse 165. Review the absence of new wars against contact and treaty coverage before adjusting diplomacy. Long day transitions in the live Windows game and the [remaining scope](#current-scope-and-next-checks) are open.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1031/run-abf881b72c4d4a8eaffe62dc5bdd7d2e --days 24 --compare --profile --all-ticks --trace-citizens 109335,104598,105942,104919,105177 --checkpoint .tools/through1032 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1032.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/relief964/run-2fce2330236543d19bf23f95da4a8d38 --days 12 --compare --profile --all-ticks --trace-citizens 1857,2307,3996,6982,7291,7838,6895,4483,7800 --checkpoint .tools/after964 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after964.json
```

## 0.11.150 · Local day 952 and national year 1,030

Q3 / P3. Trained recruits consider usable pickup points within 12 metres. After one second blocked near a depot, the short pedestrian search can end at the first reachable point within 4.5 m with a clear line to the real door. All steps still check occupancy and terrain. This leaves normal route rejoining intact. A one-day timeout still releases the barracks. Tests cover nearby and distant doors, occupied spots and live inventory. No save format change.

- From .tools/prior935/run-720851e9f1664a7481c1f06de5ca56b5, the four-day comparison reproduced the original training schedule. Vela Aster 7889 received food at tick 104832 and had zero hunger. All four days had full meals. The initial wider search alone delayed a missed meal by a day. The final correction let her move around the waiting guards.
- The separate twelve-day comparison from day 928 reached .tools/stable940/run-a779034a16a6440d803e9fc7deb30b00. All twelve reloads matched. Nation 3 had 99.5392% meal coverage on day 940. Edric Aster 7806 went short after training. In the next segment he walked out of the queue and was guarding by tick 105224. He ended with 1.95 rations and zero hunger.
- Day 952 has 6,197 residents, 99 overdue journeys, no pending replans and zero repeated or nearby cargo. All twelve daily comparisons matched. All 20 nations had full meals throughout this segment. The installed game and simulation runner share save format 24. The year-1,030, day-940 and day-952 endpoints each reopened exactly in a fresh library. Checkpoints are local. Keep the original year-1,025 and earlier archives.
- All twelve Release suites passed. The 160-day player campaign passed twice with identical commands, daily report, chronicle and final save. Both repeated 38 crisis reload comparisons. Updated [results and screenshots](Docs/Campaign/README.md). Debug, staged and installed Windows smoke, all five player screens, observer geometry, housing and control input at 1280×720 passed. The installed Windows build is in `.tools/supply`.

Next check the long walk to Barracks 611. Trainees 7838 and 6895 were still waiting on day 952. Trace instructors 1857 and 2307 and the queues around farmhouse 165. Review 1460 and 1436 before changing routing. To reproduce the short scout ration, replay day 928 from .148 tracing 7806, 7889 and 739. Continue assessing late diplomatic stability without forced wars and measure day transitions in the live Windows build. The duration target is complete. [Other requirements and verification remain open](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1030/run-37832a01e4914d5dbd696f6579c1bb25 --days 24 --compare --profile --all-ticks --trace-citizens 104598,105596,105794,108379 --checkpoint .tools/through1031 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1031.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after940/run-8a3741d0b15345c88d73cdc3997439c1 --days 12 --compare --profile --all-ticks --trace-citizens 1460,1436,739,1857,2307,7838,6895,7806 --checkpoint .tools/after952 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after952.json
```

## 0.11.149 · Bilateral negotiations and year 1,030

M5.2 / B3–B4. A single binding counteroffer preserves the original legal direction and settlement clauses. A revised grain or iron price, tribute amount, peace payment or duration requires the original proposer's signature. Sending a revision invalidates its parent. Four-day deadlines are bounded by the existing expiry on extensions. An accepted extension changes only the expiry on the same contract. AI sellers or tribute payers near the acceptance threshold can quote another price. A buyer rechecks need and available cash. The new fields are optional for older offers.

The twelve Release suites, Debug and staged and installed Windows smoke checks passed. Verified rejection of invalid, expired and repeated signatures, directed freight, revocation, renewal, AI pricing and one-time reparations. The rendered [counteroffer](Docs/embassy-counteroffer.png) uses an injected tribute offer on the day-99 player save. The revised offer was checked at 1152×648 and the editor at 1280×720. The housing, display and observer checks passed. The full 160-day replay matched all published tables, its chronicle and final state.

The [year-1,030 archive](Docs/Endurance/README.md) and local day-940 archive both reopened exactly from new libraries. The national campaign had 78 births and 78 deaths, 6,837 people, 119 overdue trips, zero pending replans and all 24 daily comparisons matched. Citizen 108379 rested on day 24,719. Local day 940 had 6,188 people, 76 overdue trips, zero stationary cargo and twelve matching comparisons. Recruit 7291 enlisted on day 936. Nation 3 had 99.5327% meal coverage on day 937. Archer 7889 finished training at Barracks 363, just beyond the depot search radius. Replay from the day-928 source under .148 to investigate that approach. Further work is under [Current scope and next checks](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1030/run-37832a01e4914d5dbd696f6579c1bb25 --days 24 --compare --profile --all-ticks --trace-citizens 104598,105596,105794,108379 --checkpoint .tools/through1031 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1031.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after928/run-99d48f98173846728da1b596f5f866e0 --days 12 --compare --profile --all-ticks --trace-citizens 739,7889,7838,7291,2307 --checkpoint .tools/after940 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after940.json
```

## 0.11.148 · Ration approaches and local day 928

Q3. A congested approach can stop within 0.64 m of the destination with the depot hidden by a wall. Try a physical step up to three metres with both the final and short arrival points checked against terrain, the crowd and the door. The existing range, stock debit, reservations and one-day training deadline still apply. The regression fixture checks stock at both sides of a farmhouse corner.

The repeat from day 892 restored full meals across all 240 nation-days, including Halcyon. The twelve reloads matched, and the two independent day-904 archives were byte identical. Vela Voss and Edric Moor stayed in service. Orla Moor's instructors were still commuting. She enlisted on day 919. Through days 916 and 928 all 24 additional reloads matched. The three soldiers had zero hunger and 1.95, 2.60 and 2.60 rations respectively. The low points in those two segments were 99.9748% on day 909 for nation 0 and 99.9917% on day 927 for nation 1. At day 928 there were 6,169 residents, 69 overdue travellers, no nearby or repeated cargo and no pending replans. Check worker access to Barracks 611 and the oldest traveller 1385.

Administration, foundation, Living World, Debug and both Windows smoke tests passed. The installed housing check verified clicks, display scales, observers and campaign equality. Two independent player runs matched all tables and the day-160 save with 38 daily crisis comparisons. Orders and the day-99, 106 and 123 image sources were unchanged. Daily food first changed on day 142. Refreshed the [campaign evidence](Docs/Campaign/README.md). Year 1,029 remains the national source.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1029/run-ed9ff33e03e94ec3b20321e3646ebb74 --days 24 --compare --profile --all-ticks --trace-citizens 108379,106656,105596,105794 --checkpoint .tools/through1030 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1030.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after916/run-a7872148658345abb34f27f21a52b613 --days 12 --compare --profile --all-ticks --trace-citizens 1385,1857,2307,6575,7291,7838 --checkpoint .tools/after928 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after928.json
```

## 0.11.147 · Warehouse reception and day 904

M3 / Living World D. The generic navigation check could reject a warehouse with 20.0745 free stone capacity and a usable paved approach. Use the actual travel planner for automatic local deliveries and check that a harvest has a receiving route. If the ordinary slots fail after eight days without rest, try up to three compatible depots with real, unobstructed service positions. The saved destination must match the slot on arrival. Freight, claimed loads and manual orders remain separate.

The control ended with 30.7411 stone carried by the same five people after another twelve days. In the new branch all five rested and the entire quantity was accounted for between stock and the waiting platform. Day 904 had 6,148 people, 55 overdue journeys versus 52 on the control, zero repeated cargo positions versus five. All twelve daily reloads matched, and the independent second run matched the final archive. Release administration, Living World and foundation checks passed, as did the unchanged player campaign, chronicle and final save. To diagnose other stuck cargo, use `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --inspect-load .tools/after880/run-a80b0c4131fd470d8998a69ffd315762/slot-1.json.gz 888`. The final three columns count waypoints to the personal spot and public door using basic navigation, then to the personal spot using the travel planner.

The verified day-904 archive is .tools/after892/run-a828ba17eebe4d21bcabdbdf37d4e130. Both versions have short field rations in Halcyon on days 895–904. Three recruits stopped within the movement arrival radius but around a corner at farmhouse 165. Two demobilised on day 900. Return to day 892 and compare a local correction at the door before extending this branch.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1029/run-ed9ff33e03e94ec3b20321e3646ebb74 --days 24 --compare --profile --all-ticks --trace-citizens 108379,106656,105596,105794 --checkpoint .tools/through1030 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1030.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after880/run-a80b0c4131fd470d8998a69ffd315762 --days 12 --compare --profile --all-ticks --trace-citizens 3859,3915,6575,767,888,1263,1813,2692 --checkpoint .tools/recover904 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/recover904.json
```

## 0.11.146 · Border rendering and day 892

P4 / P6. Reused interpolation coordinates across influence fields and restricted triangle scans to each nation's possible visible area. Omniscient views ignore fog-only changes. National views refresh with scouting changes. Reused border, window and marker meshes and released temporary builders. See [all six live Windows runs](PERFORMANCE.md). The handle error did not recur in the four revised live trials. Durable 4× and consistently smooth frames remain open.

Release administration, foundations and 160-day campaign checks passed. Debug and Windows smoke passed. The additional graphical check at 1280×720 verified border arrays across three observers, matched campaign state at five presets and tested housing at all three UI scales. The original and revised local simulations both reached day 892 with 6,134 residents and the identical gzip SHA-256 `4F1C5F1576716681EB31698B0CCF5A63CD81C1EEC1A39CB26A7BB822FB831C3E`. All twelve daily reloads matched. Meal coverage was full except 99.9855% for nation 0 on day 888. Both tracked archers had food. Residents 729, 1460 and 7068 rested. There were 64 overdue journeys, six nearby loads and five repeated cargo positions at quarry 327. Check stone capacity and what happens to loaded workers when a quarry is full. The national checkpoint remains year 1,029.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1029/run-ed9ff33e03e94ec3b20321e3646ebb74 --days 24 --compare --profile --all-ticks --trace-citizens 108379,106656,105596,105794 --checkpoint .tools/through1030 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1030.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after880/run-a80b0c4131fd470d8998a69ffd315762 --days 12 --compare --profile --all-ticks --trace-citizens 767,888,1263,1813,2692,2812,2191 --checkpoint .tools/after892 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after892.json
```

## 0.11.145 · Recruit logistics and year 1,029

Q3 / M6. A new local training order can end with a safe, nearby walk to a stocked entrance. The recruit remains a resident until graduation. The one-day limit, depot and traveller survive a reload. Stock moves once within 4.5 m with clear access. Company supply, civilian reserves, real cargo claims and administration switches apply. Cancelling supply or confirming early release stops the walk immediately. Regression checks cover interruptions, the civilian reserve at two adjacent depots and a saved mid-walk order. Both new fields default to zero on old orders. Save version stays at 24.

Local day 868–880 matched all twelve reloads with 6,115 residents. Edric Voss 6982 and Sera Vale 7556 reached supplies in 16 ticks each. No short meals across 240 nation-days. There were 67 overdue trips versus 64 in .144, 2,387 recently clothed residents versus 2,462, and one nearby load (7068, textiles). No load was stationary at both endpoints. Watch 729, 1460 and 7068. The attack and deliberate food crisis in the 160-day player scenario still cause shortages. Two independent runs matched all tables and final save, including 38 crisis reloads. Refreshed all five images and both published tables.

Year 1,029 reached day 24,697, tick 2,765,952 with 6,837 citizens, 98 births and 95 deaths. All 20 nations had full meals. The 24 daily comparisons matched. There were 119 overdue travellers, no waiting replans, thirteen active non-aggression pacts, three defensive alliances and no new war. See the [archive checksum](Docs/Endurance/README.md). Both endpoints loaded exactly from fresh libraries. All twelve Release suites passed after correcting the adjacent-store test fixture. Debug, staged and installed Windows smoke and the 1280×720 embassy and election screens passed.

Next investigate the map rendering cost and intermittent Godot handle errors on the moving day-880 benchmark. For the next simulation runs use the two independent sources below. Track 108379 near the national home route and the local textile load. See [remaining work](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1029/run-ed9ff33e03e94ec3b20321e3646ebb74 --days 24 --compare --profile --all-ticks --trace-citizens 108379,106656,105596,105794 --checkpoint .tools/through1030 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1030.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/enlist145/run-2525c5a18a664d2a8ce3021ce82f72a4 --days 12 --compare --profile --all-ticks --trace-citizens 7068,729,1460,7556,6982 --checkpoint .tools/after880 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after880.json
```

## 0.11.144 · Domestic retail and local day 880

M4 / Living World D. Purchases now rank unit price, distance and site ID and require a valid route. Grain buyers pay in wealth and citizen order. Construction reservations remain protected. Households sharing a building remain distinct, including legacy records without household IDs. The twelve Release suites passed. The 160-day player scenario matched the .143 day and order logs, chronicle and final save with 38 crisis comparisons. Both game and runner compiled.

Matched local day 868–880 runs ended at 6,115 residents. Recently clothed residents increased from 2,438 to 2,462. Overdue journeys rose from 56 to 64. One nearby load remained, none repeated. Both runs had one short meal on day 879 in Sable Coast (99.66%). Archer 7556, Sera Vale, was enlisted on day 878 at Barracks 261, then reached supplies after missing the meal. The new campaign matched all twelve daily reloads. It is at .tools/after868/run-1974732a1d5747c9929eaf31c7d86e32. Retain both runs and go back to day 868 to verify an initial provisioning fix. The national world remains at year 1,028, with both earlier commands under .143.

## 0.11.143 · Diplomatic choices and year 1,028

B3 / M5.2. Every ninth day an eligible AI reviews known living contacts. It checks trust, grievances, recent breaches, strategic partner, delivered cargo and the location of recent observed structures. It can seek ratification at home, defence, commercial passage, study or a non-aggression pact through the usual offer and acceptance path. The other country retains its own decision. Respect pending offers, cooldowns and the direction of freight access. Explanations are optional on older saves. Tests include hidden rivals, a refused first choice, a second partner, funded study, freight direction, pending duplicates and reload.

National day 24,673 has 6,834 residents, 128 overdue journeys, full meals, twelve accepted non-aggression offers, two accepted guarantees and one pending guarantee. There was no new war. Local day 868 has 6,100 residents, 61 overdue and a low of 99.34% meal coverage on day 858. Nine new partner offers were accepted including three commercial corridors. Neither endpoint had pending replans, repeated or nearby cargo. All 24 and 12 reload comparisons matched, now 216 national and 135 local from year 1,019 and day 733. Fresh libraries reopened both archives exactly.

Administration, Living World, access, Frontier and foundations passed. The player campaign has unchanged day and command choices with two different diplomatic IDs and 18 updated food readings from day 143. Both rivals now score six diplomacy points. Two runs reproduced the new daily, commands, chronicle and day-160 save byte for byte, each with 38 reload comparisons. The [replay](Docs/Campaign/README.md) includes the updated embassy and scoreboard.

Continue with household purchasing and local meal checks. Keep studying strategic conflict without introducing a war quota. Use the independent sources below.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1028/run-8b79fa9b463f469888b6384bd28f0728 --days 24 --compare --profile --all-ticks --trace-citizens 106656,105596,105794,104794 --checkpoint .tools/through1029 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1029.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after856/run-e89aca13706949199c713006b9d80fc5 --days 12 --compare --profile --all-ticks --trace-citizens 729,1460,3445,1436 --checkpoint .tools/after868 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after868.json
```

## 0.11.142 · Dense traffic without changing movement decisions

P3. An obstruction hint names a temporary grid slot. Recheck the live occupant, nation, health, separation and direction each time. Fall back to the full query after movement, roster change or a different lane. Cache a clear static stride only for the identical origin, endpoint and travel revision. Bypass dynamic walls and floods. The hints contain no object references and never enter a save.

The 50k fixture spent over 90% of simulation time on movement. Mean elapsed simulation time dropped from 40.85 to 24.24 seconds. Both mature controls and all four stress saves matched their revised counterparts byte for byte. Administration verified wrapped cells, changing occupants and a released lane against full scans. Route study and the 160-day story passed, including 38 reloads and both published logs. [Timings](PERFORMANCE.md) show continuing p99 and day stalls. Continue .138’s day 24,649 and local 856 after diplomatic partner work.

## 0.11.141 · Directed diplomatic memory

M5.1 / Living World B3. Each directed relation retains twelve dated changes with actual clamped deltas, a separate last breach date and last meaningful contact. Repeat events coalesce within a day. Active agreements, hostilities and a recent betrayal prevent passive cooling. Existing undated saves keep their values. The [embassy capture](Docs/embassy-relations.png) shows both sides of the same three events. New checks cover refusal of an illegal declaration, real betrayal, following peace, separate national views, older relations, quiet periods, a bounded timeline, detached capture and deterministic reload.

Release administration, foundations, Living World, access, Frontier and late-campaign checks passed across the feature builds. The day-160 story retained both logs and 38 daily comparisons. The debug view opened on the day-123 save. Continue the separate .138 campaign branches after testing the crowded movement changes. Broader partner selection, frontier incidents and the [remaining scope](#current-scope-and-next-checks) are still open.

## 0.11.140 · Bounded paths on the two mature saves

P3. Compared .139 with the previous opt-in probe and a rolling set of 16,384 paths of up to 32 waypoints. The latter is now used for dry paths without ramparts. Direction, exact endpoints, nation and topology must match. The cache is disposable, per simulation, and a hit copies the waypoint array. The runner supports --no-route-cache for controls. The switch now applies before warm-up. Test cases cover edits to a returned path, reverse travel, permissions, flooding, new footprints, gates, cold loads and eviction.

Release administration, route study and Living World passed. Both 160-day logs and all 38 comparisons matched. [Performance results](PERFORMANCE.md) include ten byte-checked six-day runs and a short 50k pair. The latter reported no cache hits. Movement consumed over 90% of simulation time there. Investigate dense separation and crowd indexing. The six-day measurements are independent branches. Keep .138's year 1,027 and local day 856 as continuation sources.

## 0.11.139 · Succession safeguards and voluntary service

M6.1. The hereditary successor comes from the normal succession ranking, including recorded ancestors and the fallback dynasty. Ordinary enlistment, company reinforcements, ship construction and crew replacements exclude that person. Confirmation revalidates the office, heir, named volunteer, orders, site and ordinary training requirements. No new save fields. The service panel warns of death and shows current succession and normal costs.

All twelve Release suites passed. Both inventory modes covered a stale confirmation, held citizen, invalid substitution, volunteered ruler, training save and actual transmission of office to the serving heir. The [Windows debug capture](Docs/council-service.png) exercised review, cancellation without state changes, then review again. The day-160 replay matched the updated .138 daily and order logs with all 38 daily comparisons. The current campaign sources remain year 1,027 and local day 856 in .138. Next measure repeated trips on those exact saves, then investigate diplomatic partner choice and household access to food.

## 0.11.138 · Year 1,027 and local day 856

P3. Remove a second year-long gate after the ordinary late-walker checks. The fallback requires eight days since rest, eight blocked attempts, a nearby assigned spot and a clear walk to the same completed building. Release administration checks covered the exact thresholds, routes and reload in both inventory modes.

Citizen 105596 rested on days 24,625, 24,633 and 24,641. All four tracked citizens rested on both branches. The national run ended at day 24,649 with 6,833 residents, 138 overdue, full meals throughout and no pending reroutes. Local day 856 had 6,080 residents, 53 overdue and a minimum meal coverage of 99.60% over the twelve days. Neither endpoint showed repeated or nearby unreturned cargo. Fresh libraries reloaded both archives exactly. The 24 and 12 new matched daily reloads bring cumulative counts from year 1,019 and day 733 to 192 and 123. No new wars in the national year.

The unchanged 160-day order script passed 38 daily comparisons and retained the 259.7 outcome. Compared with .137, only day 159 and 160 food changed in the daily log. The day-159 increase matches citizen 101's 5.1222 load, delivered by the new run while the old run still had it in transit at the close. The final food difference was 0.00006. The published log records the revised run.

Continue the two campaigns independently. Trace 104794 near home 2410. Investigate the small local food shortfall, wider traffic and strategic diplomacy. See [current scope](#current-scope-and-next-checks).

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1027/run-11cf11ad8e1540379dbe14fce55dfed6 --days 24 --compare --profile --all-ticks --trace-citizens 104794,105596,105134,105794 --checkpoint .tools/through1028 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1028.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after844/run-94a730e41f2549b7a2dc4db7a4aa13d1 --days 12 --compare --profile --all-ticks --trace-citizens 1460,3445,1436,1767 --checkpoint .tools/after856 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after856.json
```

## 0.11.137 · Recorded national elections and legislative continuity

M6.1. Six ballot franchises and confidence elections retain the two latest slates, actual electorate totals and support for the winner in each constituency. Current needs and occupations influence voters and candidates. A coalition gives a five-point council preference to members of endorsing groups on the sponsored pledge. Enactment records the date and adds a two-point preference for continuity among those groups at the next ballot. Term, holder, start date, sponsor and submission date prevent stale credit. Summaries remain in office history. This is issue-based voting. Longer-term party behaviour remains to be measured.

Release administration, foundations and Living World passed. New checks exercise delegates, monarchy, family votes, group majorities, narrow margins, changed office, enactment, continuity, bounded history, detached saves and absent old fields. The campaign reproduced both published TSVs and 38 daily reloads. Debug and exported Windows smoke passed. The [day-123 capture](Docs/council-election.png) exercised Council → Leadership → Review policy → Leadership for 65 voters and six candidates.

The intact resume points are still day 24,625 and local day 844 in the previous entry. The next trial shortens the final home-entrance delay on those branches. Follow with succession protection, deliberate military service and the [wider scope](#current-scope-and-next-checks).

## 0.11.136 · Seasonal route preparation and year 1,026

P3 / P6. Group employed residents by home once per day in citizen order, compute access masks from live passes, allow dry seasonal travel preparation and skip foreign mine searches when reserves suffice. Flood onset, recovery and passage checks are covered. Release administration and Living World checks passed. The 160-day story reproduced both published logs and all 38 reload comparisons. Fresh libraries restored the complete national and local saves.

The unmodified 0.11.135 run reached day 24,625 and local day 844 with 21 and 12 new matching daily reloads respectively. The cumulative counts from year 1,019 and local day 733 are 168 and 111. All 20 nations ate full meals in the national branch. It ended with 127 overdue travellers and no recurring cargo. The local campaign reached 6,048 residents with 53 overdue, one nearby load and no repeats. All four [matched measurements](PERFORMANCE.md) reproduced its exact archive. Citizen 105596 rested, worked, then queued again. Check the minimum wait at the shared entrance and follow 105134 and 105794. The [remaining scope](#current-scope-and-next-checks) includes sustained load, political continuity and economic and diplomatic behaviour. Resume the branches separately.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1026/run-ea32b0cb481647778c2ff9a3ee4aeb8f --days 24 --compare --profile --all-ticks --trace-citizens 105596,105134,105794 --checkpoint .tools/through1027 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1027.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after832/run-031a33beca734767b8326567919c6f74 --days 12 --compare --profile --all-ticks --trace-citizens 1460,3445,1436 --checkpoint .tools/after844 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after844.json
```

## 0.11.135 · Shared entrances and continuation from day 24,604

P3. Citizen 105596 was still queued at the edge of Town Hall 79 on day 24,604 in the control. In the revised run she took a clear approach at tick 2,755,204, reached the shared entrance six ticks later and rested on day 24,601. She kept job 980 and hauled a load on day 24,603. The new fallback requires an automatic home trip, an unobstructed walk to the same building, at least a year since last rest, less than three metres to the usual spot and no cargo, outstanding reroute or conflicting job. Both inventories passed the focused tests. [Matched measurements](PERFORMANCE.md) cover the same two three-day workloads.

The latest continuations now have **147 national and 99 local daily comparisons** from year 1,019 and local day 733. Both had full meals for the last three days and no pending requests at the end. The national branch reached day 24,604 with 6,827 residents, 127 overdue trips and nine nearby loads without rest. The physical-stores branch reached day 832 with 6,016 residents, 61 overdue and 19 nearby loads. The original and revised local outputs were byte-identical. Both revised archives matched independent reload runs, and fresh save libraries restored both exactly. The year-1,025 launcher opens the full-year archive three days earlier. Its checksum and the original year-1,019 checksum still match their source runs.

All 12 Release suites passed. The 160-day campaign reproduced both published logs with 38 crisis reload comparisons. Windows debug, staged export and installed smoke passed. The installed game rendered the historical atlas from year 1,025 and accepted the 17-signature petition in a separate disposable campaign.

Use these two independent sources. The national run needs 21 days to finish year 1,026. Check the home trips of 105134 and 105794 and follow up on 105596. In the local world check 3445 and 1436 near depot 165. Compare the traffic audit over the longer interval before treating short-interval nearby loads as persistent. Longer-term work remains in [Current scope and next checks](#current-scope-and-next-checks), particularly day-boundary stalls, large populations, political continuity, fiscal growth and late-game diplomacy.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/sharedCheck135National/run-47e3f807e81d420fa23b350c6d5a32a7 --days 21 --compare --profile --all-ticks --trace-citizens 105596,105134,105794,103908 --checkpoint .tools/through1026 --checkpoint-every 21 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1026.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/sharedCheck135Local/run-dc4075f9acd642bd8e1159cc0afcca81 --days 12 --compare --profile --all-ticks --trace-citizens 3445,1436,1767,4246 --checkpoint .tools/after832 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after832.json
```

## 0.11.134 · Relief coalitions, year 1,025 and local day 829

M6.1–2. People with savings below two base wages petition across political interests. An accepted pledge grants a single base wage per eligible adult on enactment. People without a ballot can sign and receive relief. Preview, acceptance, payment and failure retain the government franchise. One pending or active package per nation prevents overlapping grants. The council keeps the original forecast, signature counts by group, grant, final number eligible and actual vote. Older saves omit the optional field. Coalition support is specific to a bill. Permanent parties and wider negotiation remain open.

The installed Windows build opened the [petition](Docs/council-petition.png) at 1280×720 and accepted it at both 1280×720 and 1440×900. In a disposable day-123 story world, 17 people from three groups signed. On day 124 the forecast changed from 57–9 to 59–7 and the cost from 9 to 24.3 gold. A separate controlled AI school vote gained a majority with relief and protected payroll after a funding cut. The day-817 to 829 run did not generate a natural AI petition. The complete set of twelve Release suites passed, as did the 160-day orders and daily log hashes, 38 crisis reload comparisons, Windows debug, staged export, installed smoke and historical atlas. Additional checks passed for a pending petition in a fresh quicksave library, one-vote monarchy, snapshot independence, changes in eligibility, rejection and single payment.

The national run matched every day to day 24,601, tick 2,755,200, with 20 AI nations and 6,827 residents. No route requests remained, but 117 journeys were overdue. All 144 comparisons starting at year 1,019 matched across this series of releases. Open `.tools/supply/Explore Year 1025.cmd` locally. Year 1,025 archive SHA-256 `D82C30B979EB12D4F11DD0A9C8FEED264246526D515641A17C780A805A1CCA06`. A fresh campaign library restored the exact archive after a 40,583,863 byte quicksave, 238 ms capture, 2,646 ms write, 58 ms cold list and 3,366 ms load.

The separate physical-stores campaign matched all 96 daily comparisons since day 733. On day 829 there were 6,014 residents, 51 overdue journeys, zero repeated or nearby loads and 99.63% minimum meal coverage over the last twelve days. The replan queue peaked at 32 and the oldest wait at seven ticks. Both earlier blocked shipments cleared. Worker 4911 unloaded eight textiles on day 818, and 1767 delivered 5.18 food to depot 1309 on day 820. A fresh library restored the day-829 save exactly.

Continue by tracing the approach to Town Hall 79. Iona Birch (105596) last rested on day 24,555. Idle resident 109620 stands between Iona and her destination near house 3053. Check local worker 4246 near home 7343. Keep these sources unchanged. Follow up on the maximum day-boundary cost, long-run fiscal growth, diplomacy in the mature world and the [remaining scope](#current-scope-and-next-checks). Use the repository root with .NET 8.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1025/run-35891679a2c34c33aa38a7fd5f62975d --days 24 --compare --profile --all-ticks --trace-citizens 105596,109620,105212,108132 --checkpoint .tools/through1026 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1026.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after817/run-95a144108ace4bc3b6f3c66cafd4d8c7 --days 12 --compare --profile --all-ticks --trace-citizens 4246,1767,4911,4771 --checkpoint .tools/after829 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after829.json
```

## 0.11.133 · Watchtower checks and campaign continuity

The national continuation matched daily reloads for all 120 days since year 1,019. Year 1,024 ended on day 24,577. Worker 105212 rested on days 24,555 and 24,576. All nations served full meals, 136 journeys were overdue, and no requests were queued. The verified copy for `.tools/supply/Explore Year 1024.cmd` has SHA-256 `CA4D35F58A905C5EBEEFB532F0A9C7B63BC01D5636FC2654C264D13EED29A5F4`. The 84-day local continuation reached day 817 with 5,982 residents and 61 overdue journeys. All four tracked citizens rested by day 816. Haulers 1767 and 4911 in nation 8 had moved less than a metre with food and textiles respectively. Check them and homebound citizen 4771. The peak replan queue was 25 and the oldest wait seven ticks. Disposable campaign libraries reproduced both endpoints exactly, with 40,623,740 and 3,061,060 byte quicksaves. Continue from these sources.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1024/run-86fe2de24bce4e44a6b8b00771b14639 --days 24 --compare --profile --all-ticks --trace-citizens 108132,105212,104435 --checkpoint .tools/through1025 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1025.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after805/run-840b160683d34a58b1adc75b40beb063 --days 12 --compare --profile --all-ticks --trace-citizens 1767,4911,4771,2412 --checkpoint .tools/after817 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after817.json
```

P3. Tower 7392 completed during the day-781 replay. Only a completed wall or gate of the same nation can form a barrier with it. A freestanding tower now uses the existing footprint or paved-approach check. The administration suite exercised a nearby unfinished wall, an isolated tower, a completed wall, a linked tower, stale routes and deferred orders. The late campaign suite passed. See [matched timings and outcomes](PERFORMANCE.md). The diagnostic replay under `.tools/towerMatch133` matched all 12 reloads and produced the same compressed save as the optimized benchmark. The original day-793 campaign continues independently.

Year 1,023 ended at tick 2,749,824 on 0.11.132. All 96 national days since year 1,019 and 72 local days since day 733 passed daily comparisons. Original year 1,019, local days 793 and 805, and year 1,023 each passed a disposable campaign-library save and restore. The last quicksave used 40,581,953 bytes and took 220 ms to capture, 2,494 ms to write, 58 ms to list cold and 3,354 ms to load. The archived gzip and launcher under `.tools/supply` are separate. Year 1,023 SHA-256 is `1E341CACEF45A8D6F8A4D2357ACD30DE1E86E7BBBE16FE230E93A26CA1E5E146`. The Windows debug, staging and installed tests passed. The installed game rendered the historical atlas and [council](Docs/council-votes.png). A verbose Dummy audio run identified two outstanding WAV playbacks on screenshot exit. Five debug runs were clean with a 120 ms timer, but one of six exported tests still warned. The screenshot and smoke checks now share a wall-clock wait of 350 ms while processing frames. All eight verbose render checks on the new Windows export closed cleanly.

The day-805 campaign has 5,941 residents, 60 overdue journeys, zero repeated or nearby loads, 99.14% minimum meal coverage and a peak of 24 waiting for at most seven ticks. Nation 8 submitted public works on day 792, passed it 129–9 on day 794 after restoring the pending motion and let it lapse on day 804. Follow 105212 going to workplace 579 in the national world and 1264 carrying food to store 1309 plus 5011 going home in the local world. The next legs use fresh output names.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1023/run-c57d9082d5af4d0291efd8a075b4893c --days 24 --compare --profile --all-ticks --trace-citizens 105212,107743,104435 --checkpoint .tools/through1024 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1024.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after793/run-1c10a10fc25b4b4dabd951bc43e9f549 --days 12 --compare --profile --all-ticks --trace-citizens 1264,5011,3218,7249 --checkpoint .tools/after805 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after805.json
```

## 0.11.132 · Long routes and pending council vote

P3 and M6. The blocked worker 107743 was taking the same first 32 ticks over and over. BypassTraffic trimmed the old prefix before rejecting a long detour and left the waypoint index unchanged. Rejecting now leaves the route intact. Tests exercise 9, 10 and 15 remaining legs. Worker 107743 reached home on day 24,530. A council variable name collided with an existing loop in the Godot build of 0.11.131. Renamed it and verified the debug build.

The local day-793 checkpoint `.tools/after781/run-91c58c5f938f4036aa1935b1612aed2b` matched 12 daily reloads. All four tracked workers delivered and rested, including 3218 at kiln 3727. The audit found 5,888 residents, 54 overdue journeys, no repeated or nearby loads, 99.13% minimum meal coverage and no obsolete military material assignments. Peak replan demand reached 1,410, oldest 56 ticks. No requests were pending at the end. This remains an open performance issue.

All twelve Release suites passed. The 160-day story matched both published logs and 38 crisis reloads. A fresh campaign library restored the exact day-793 checkpoint, including the pending public works vote due on day 794, and the original year-1,019 archive. Check the scheduled decision in the next local replay. Finish verification of the year-1,023 branch and the staged and installed Windows builds.

## 0.11.131 · Autonomous proposals and year 1,022

A, B and M6. Discretionary bills require a majority forecast, working crews, regional concerns or sustained funded research, and sufficient food and payroll reserves. Emergency rationing and air measures retain priority. An eight-day interval limits repeat motions. The tests cover player authority, minority opinions, a shortage at decision time, active research, a remote region, house crews and saved votes. Administration, foundations, Living World and the story passed.

Paired national run `.tools/through1022/run-a35e61f18a7342d0a729829b90a3fad3` matched all 24 days through 24,529 with 143 overdue trips and no backlog. SHA-256 `72352E52AFE70A232ADBF7237E57E1ED75FDD676B47F0AF0F86FC0E057A7BFF5`. Worker 107743 has repeated a 32-tick loop since the previous checkpoint. Check the path cursor after an unsuccessful bypass.

Paired local run `.tools/after769/run-90008faf39514fd79378ef5a21476cac` matched all 12 days to 781 with 5,859 people, 63 overdue trips, lowest coverage 99.62% and one nearby load, wood carrier 3218. Worker 7249 had unloaded and rested. Neither paired run saw a new discretionary initiative. A separate uninterrupted day-757 to 781 trial using this version, `.tools/councilTrial.json`, saw nation 3 enact public works on day 761 by 83 votes to zero after 649 crowded days. This trial is separate from the day-781 continuation.

## 0.11.130 · Recruits and workshop deliveries

Q1, Q2, P3 and M4. Nation 3 had 647 consecutive crowded days and 1,669 wood. Soldier 981 still held an uncollected reservation for 3.1620064 wood at hall 19. The control kept house 1432 at zero progress with 20.837994 wood and all five stone through day 769. Successful recruitment now releases the claim. Existing saves are repaired during play. The day-757 source was preserved. House 1432 completed on day 759 and house 7377 on day 764.

The 12 daily comparisons to day 769 matched. Local checkpoint `.tools/after757/run-8f1cee11264447e088f584d7dcb10d57` has 5,820 people and 64 overdue journeys versus 5,816 and 71 in the control. Worker 3468 rested on day 761. Freight worker 7249 delivered 16 fuel to mill 2317, which advanced from 319 to 327 batches. Four more fuel remained in transit. The remaining nearby load was 2246 with 5.34 food. Administration, both published story logs and 38 crisis comparisons passed. Updated the council shortcut in the player guide. Use this archive with a fresh destination for the next local leg. The national source remains year 1,021.

## 0.11.129 · National council and year 1,021

M6. The government franchise filters adults before vote scoring. Proposals save the opening group tallies and pivotal factors. The decision is recorded independently of later conditions. Previewing never spends funds or takes a motion ID. Existing version-24 saves omit absent polls. Tests cover four types of franchise, wealth, hunger, pollution, payroll, snapshot detachment, live reload and legacy totals. The Godot smoke test submitted an education bill. Render check `--campaign-save=<day-123.json> --council-check` submitted rationing and advanced one day in a disposable story world. See [the council](Docs/council-votes.png).

M9. All 24 national daily comparisons through day 24,505 and 12 local comparisons through day 757 passed. The council simulation was in use. A later display correction keeps the original totals on old resolved motions with no poll. National SHA-256 `2F89A8C13C2693EFC45D4132445734176A217E28F1353E02BDBAAFD71AF2A491`. All nations served full meals. Overdue journeys fell from 137 to 120. Local population 5,783, lowest meal coverage 99.61%, 85 overdue journeys. Orla Vale, Tess Lark and Orla Aster all unloaded and rested.

Continue with civic decisions by autonomous governments. Inspect 107743 near the national workplace 21159. On the local branch inspect 7249 with eight fuel and 3468 walking home. Keep the two source archives and use new output names.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1021/run-4bf409b580534f7c943fabce90f09ed5 --days 24 --compare --profile --all-ticks --trace-citizens 107743,105212,104435 --checkpoint .tools/through1022 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1022.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after745/run-7dc05b44b0af42b798d3373cc03f95dd --days 12 --compare --profile --all-ticks --trace-citizens 7249,3468,5448,1583 --checkpoint .tools/after757 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after757.json
```

## 0.11.128 · Day-boundary searches

P3 and P4. Profiling traced two large day-745 meal spikes to the store at (124.54, 223.87) in nation 7. Its blocked direct approaches triggered a road graph search with no finite cost limit before the normal corner fallback. Reverse search now checks entry clearance in the direction of travel. Kept the original static grid shortcut after a separate live-edge experiment found no additional isolated destinations.

Administration and route study passed, including one-way, closed and reopened approaches within 6.1 metres. The four paired runs and the day-745 comparison archive share SHA-256 `FC00E6D4EE455D2CC00A0A5CEF338DA20BE0450D697011F4811E32D28634ACB4`. See [timings](PERFORMANCE.md). Continue from the 0.11.127 checkpoints below. Next investigate the council electorate, vote reasons and pressure from local conditions.

## 0.11.127 · Year 1,020 and working routes

M1, P3 and M9. National day 24,481 is under `.tools/through1020/run-9e17ba07ae2740219df9a9662172d21f`. The identical `.tools/supply/Year-1020.json.gz` has SHA-256 `DFB14C77AC297CCAB858E9C5ABED04922BBD63541CF8320C9FBC54B03C06E524`. All 24 daily comparisons matched. Rian Vale (104435) got home on day 24,458 and last rested on day 24,480. A crowd had concealed a blocked leg. The six-day trial had 120 overdue trips versus 127 before. At the anniversary 137 were overdue. Inspect 105212 near home 85 next.

Local day 745 is under `.tools/after733/run-35afc949711b45cbb21b91a9af3b3d80`. All 12 daily comparisons matched and the final archive matched the independent uninterrupted trial byte for byte. Carrier 4825 returned 5.6806 food on day 734. Worker 5448 reached hall 25 for five stone on day 744 and left the load at project 6240. All three other tracked workers rested. Overdue trips fell from 94 in the earlier run to 84. One nearby load remains with 1583. Check whether 5448 gets home. The administration and foundations suites, both story logs and all 38 crisis comparisons passed. Profile the worst day during meal distribution and repeat with matching state checks.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/through1020/run-9e17ba07ae2740219df9a9662172d21f --days 24 --compare --profile --all-ticks --trace-citizens 105212,104435 --checkpoint .tools/through1021 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1021.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after733/run-35afc949711b45cbb21b91a9af3b3d80 --days 12 --compare --profile --all-ticks --trace-citizens 1583,5448,4825 --checkpoint .tools/after745 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after745.json
```

## 0.11.126 · Regional route checks

P3. Resumed the national year-1,019 and local day-733 checkpoints in separate output folders. Measured both with 0.11.125 before changing routing. See [matched trials](PERFORMANCE.md). Current single-pass outputs are .tools/quay126.json and .tools/house126.json. Keep using the original day-733 and day-24,457 archives below until the next paired run.

The first version changed small towns' routine corrections after detours. It disrupted the campaign withdrawal and the industrial train scenario. The revised optimisation applies when traffic exceeds the twelve-per-tick budget over one eligibility cycle. Administration, foundations, late campaign and Living World passed. Both published story logs matched, including 38 daily comparisons. Tests cover remaining bends, past segments, stale and queued paths, changes near a road and linked defences. Next check the blocked long leg on the national branch and farm traffic on the local branch.

## 0.11.125 · Windows build and current continuation

M1 and P3. A worker on automatic duty can now return previously counted cargo at a neighbouring slot of the same AI depot after eight days without rest. The test checks a free worker, loaded construction assignment, player orders, real distance and independent local, national and production totals. Carrier 6641 unloaded six food at farmhouse 6521 on day 703 and rested by day 713. The earlier replay still had the load at day 727.

The first 12-day trial ended with 91 overdue journeys versus 78 in the control. The next 12 ended with 82 versus 84 and one repeated cargo position versus two. The revised campaign had 5,717 residents versus 5,724. The revised day-715 checkpoint matched an uninterrupted replay byte for byte. Daily comparisons matched on all 30 days through day 733, with 5,732 residents and 75 overdue journeys. The 19 pending routes at day 727 cleared. A later peak of 1,396 requests and 52 ticks of delay remains a performance concern.

All 12 Release suites passed. The 160-day campaign matched both published logs and 38 daily crisis comparisons. Debug, staged Windows and installed Windows smoke checks passed. The exported game exercised the independent supply controls at 1280×720 and rendered the historical atlas at day 24,451 from the day-24,457 archive. Render tests used the dummy audio driver. A disposable 40,403,241-byte quicksave reopened with the full year-1,019 state intact. Use `--archive-slot-check .tools/supply/Year-1019.json.gz` to repeat. Launch the local export with `.tools/supply/Explore Year 1019.cmd`.

### Resume after 0.11.125

Use fresh destinations and preserve the source archives. In the national run, inspect worker 104435 near house 663. Citizens 104429, 105536 and 106371 were within a metre on day 24,445. On the local branch, 4825 still held 5.68 food at the same position on days 715, 727 and 733. Worker 5448 is still trying to collect five stone from hall 25 for project 6240. Keep reservations and physical transfers intact. Investigate the remaining nearby loads 1584, 1879 and 2957 and profile replan spikes. The [remaining scope](#current-scope-and-next-checks) includes sustained performance, geopolitical variety, political influence, overseas recovery and prisoner exchange.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/civic1019/run-f44f5054e49048e182a695b4e9230c3c --days 24 --compare --profile --all-ticks --trace-citizens 104435,104429,105536,106371 --checkpoint .tools/through1020 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1020.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/spare733/run-4637ad0d8b334bfbba9995617cf928f4 --days 12 --compare --profile --all-ticks --trace-citizens 4825,5448,1584,1879,2957 --checkpoint .tools/after733 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after733.json
```

## 0.11.124 · Year 1,019 and a stalled upgrade

M1, Q4 and Living World. The day-24,445 control left town hall 85 at level 2, with five walking crew members and zero progress. Sera Lark (105091) took a slot on day 24,434 in the revised run. The hall reached level 4 by day 24,445. Overdue trips were 133 versus 127, with 6,817 versus 6,812 residents. Tests covered payment, real work, crew capacity, loaded workers and queued orders in both inventory modes.

All 24 daily reloads matched. All 87 helpers from day 24,409 resumed work or rest. Continue from `.tools/civic1019/run-f44f5054e49048e182a695b4e9230c3c`. The launch copy under `.tools/supply` matches the original. Follow 104435 waiting outside house 663 since last resting on day 24,309. The local 12-day branch `.tools/partner715/run-776adb0d8051457bad5df0dcc16634d8` matched daily reloads and still has the six food carried by 6641. All 12 Release suites, published day-160 logs, Debug and Windows export smoke passed.

## 0.11.123 · Farmhouse access during shortages

Q3 and M4. A returning independent soldier can take priority in the AI service lane review after a short meal. The normal safety, route and duty checks still apply. The administration suite covered reserved and hungry guards, no shortage, no available food and a successful movement order without an immediate stock debit.

The two revised runs produced byte-identical day-703 saves, including all twelve daily reloads. The lowest daily coverage improved from 99.29% to 99.63%. Soldier 1985 carried 2.6 food and remained in service. The trial ended with 102 overdue journeys versus 121, three nearby loads versus two, one fewer completed building and no pending routes. Continue from `.tools/guardReload703/run-8dcfd6ca1fae4be59259075d377620b9`. Inspect 5448 collecting stone for site 6240 and food deliveries 6641, 1275 and 2669. For the national simulation use year 1,018 below.

## 0.11.122 · Year 1,018 and municipal crews

M1, Q4 and P6. All 87 old holds persisted in the six-day control. The revised simulation released 82 by day 24,415. All 82 rested by day 24,433. Worker 103491 rested on day 24,418 for the first time in 137 days. Five former helpers are still associated with active town hall 85 in nation 14. The upgrade has zero progress with five assigned builders still walking. Inspect the work positions, especially 105091 already at the hall and 105080 en route. Preserve the crew limit and avoid spending the cost again.

All 24 daily reloads matched. Continue the national run from `.tools/restored1018/run-d7b2c91fba7d42d8a1e81aa7b1668057` in a fresh directory. Worker 104435 is the longest overdue. The Windows launcher and verified anniversary copy are in `.tools/supply`. All twelve Release suites and the day-160 story passed with both published logs unchanged. Debug, staged and installed smoke passed. The installed Windows game exercised the independent soldier menu at 1280×720 and the 500-company overview at 1024×600.

The local run reached day 703 with 5,654 residents and twelve matching daily reloads at `.tools/return703/run-6c93f6b9f61048368cfc5037ca986370`. Rerun from the 0.11.121 branch to investigate infantry 1985, who deserted near occupied farmhouse 169 on day 696. The two Halcyon recruits remained in service. Carrier 5448 has an uncollected stone assignment and 6641 is carrying food close to depot 6521.

## 0.11.121 · Halcyon ration queues

Q3 and P3. Both recruits reached the far side of the farmhouse on day 684. On day 691 each still served and carried 1.3 food. Checking only the pickup points missed a queue in the middle of the lane. The detour now checks the first 12 metres and tests the actual corners with a temporary obstruction, while retaining the destination. The Release administration suite passed the empty street, queue, collision and stock tests.

All twelve daily reloads matched the uninterrupted run byte for byte. Continue the local run at `.tools/bypassReload691/run-607706d09f004d949031de931e7c96d3`. The 12-day replay ended with 5,605 residents versus 5,606, no desertions versus two, 91 overdue travellers versus 105, one nearby food load (6641) in both and no pending routes. Check the local meal dip in nation 15 on day 682.

In the six-day national control from 1,017, 87 idle civilians still had destinations at the exact town hall service positions for their IDs. Their last rest was between days 24,000 and 24,042. Three block worker 103491. Compare the unmodified day-24,415 result at `.tools/retiredBaseline/run-b3ad7d8f09394ec9a0cbbff1e0740728` against a fresh continuation from 0.11.120. Protect human holds, deliberate movement orders and reserved roles.

## 0.11.120 · Independent soldiers and year 1,017

Q3 and Q5. Independent supply orders are available in Companies, Overview and the movement warning. Tests verified cancelled and explicit orders, real stock, reserved workers, joining recruits, changing threats, pooled meals, debits on arrival and a mid-march reload. Godot `--render-check --ration-check` exercised the warning and both menus at 1024×600 and 1280×720. The 500-company overview and existing carrier escort checks passed.

All 24 national reloads and all 12 local reloads matched. The day-24,409 archive is in `.tools/through1017/run-3b063937afbc4e349065d9bafb5a1970` and the verified copy in `.tools/supply`. Resume there with a new destination. Check commuter 103491, still going home since day 24,281. Worker 3502 rested on day 688. The day-691 local run at `.tools/after679/run-da5963a362ef48b39fec8337b472e97b` ended with 105 overdue workers, one nearby load (6641) and no pending route checks.

The local run recorded two desertions on day 690 and a low of 99.04% meal coverage on day 685. Replay from the 0.11.119 day-679 source with fresh paths, following recruits 3701 and 3891. Both left barracks 611 on day 684 and became trapped behind stocked farmhouse 165. The mid-queue checkpoint is `.tools/newGuard685/run-ba9a8dd5649e475f88b2e9a3985db9e7`. Check paths between junctions and preserve door clearance, travel, movement priority and real inventory.

## 0.11.119 · Year 1,016 and local day 679

P3–P6. [Matched trials](PERFORMANCE.md) cut median chronicle capture from 362 to 191 ms and twelve days of household meal processing from 578 to 246 ms. All six library saves matched the original year 1,016 after reopening. The six meal trials and a seventh daily reload trial ended in byte-identical checkpoints. All twelve Release suites passed. Both published day-160 campaign logs matched, including 38 daily crisis comparisons.

The national run reached day 24,385 in two legs of six and eighteen days. All daily reloads matched. All meals were served, 6,808 people survived, 180 journeys were overdue and no routes were pending. The launcher and verified anniversary copy are in `.tools/supply`. Follow 103491 heading home, last rested on day 24,281.

The local run reached 5,555 residents, two new settlements, 103 overdue journeys and no pending routes. Nation 15 had the lowest meal coverage at 99.60% on day 674. Worker 1479 rested on day 669. Follow 5448, last rested on day 560, and the two nearby loads of food carried by 3502 and 6641. Neither load had stopped at a repeated position. Keep the existing archives and use fresh destinations.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/afterSolstice1016/run-a0d060b4b82d4d2d8f97d12412bc956e --days 24 --compare --trace-citizens 103491 --checkpoint .tools/through1017 --checkpoint-every 24 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1017.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/mealFinal679/run-7c105d79694346e89029c2f5764dc857 --days 12 --compare --trace-citizens 5448,3502,6641 --checkpoint .tools/after679 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after679.json
```

## 0.11.118 · Compressed campaign library and daily replay memory

P5 and M9. Reproduced the year-1,015 save failure before implementing the second slot format. Both archive checks loaded exactly the same world through a fresh library. [Measurements and commands](PERFORMANCE.md) cover capture time, save sizes and memory. Format 1 stays readable. Large new slots need 0.11.118 or later. The world schema has not changed. Foundations passed compressed rename, metadata, backup across formats, corruption, header truncation and legacy loading. The interruption suite passed partial, flushed, published and simulated full-disk failures in both formats.

The revised daily comparison matched both six-day trials byte for byte. Continue the 0.11.117 branches in fresh directories. Inspect the remaining 400 ms capture cost on very old worlds. Keep the manual save path, automatic rotation, backups, thumbnails and shutdown handling covered.

## 0.11.117 · Service access and repeated routes

M1, P3. Day 24,361 exposed a floating point collision. The whole route cleared a marketplace but the first 44 cm grazed its corner. Worker 105851 rested on day 24,362 after last resting on day 24,250. The national trial ended on day 24,367 with 6,806 residents, 175 overdue journeys in both versions and 23,776 route requests versus 24,430. The local trial ended on day 667 with 5,512 residents. Workers 779 and 1912 had rested by days 665 and 663 respectively. Overdue journeys fell from 97 to 93 and nearby loads from four to three. Worker 1479 still needs attention near the farmhouse.

Release administration passed the exact corner replay, walking budget, guard clearance and cargo checks. Both six-day daily reload runs matched their separate uninterrupted checkpoints byte for byte. Resume `.tools/cornerReloadNational/run-ada6355a80f94040bfb5e328c23bb19a` for 18 days through year 1,016 and `.tools/cornerReloadLocal/run-71e343bfe20b4689ac7227d8b7191786` for 12 days. Use separate new output paths and keep all previous saves. The large daily reload test itself uses multiple full JSON strings, so profile memory separately from normal gameplay.

## 0.11.116 · Physical access to monument stores

Q3 and M4. The fallback door was at the centre of a solid footprint. Every building with a footprint now passes the entrance check. The reservoir test checks access, stock and the carried pack. The original day-649 run lost 15 soldiers to desertion at the reservoir. The revised run had none. Scouts and standards 3908 and 5134 each held 2.6 food at day 661. Every daily reload matched the uninterrupted trial's checkpoint. The lowest meal coverage across all nations was 99.62% versus 95.41%. There were 88 overdue journeys versus 86, with two nearby loads in both. The revised population was 5,482 versus 5,483.

Release administration, foundations, Living World, late campaign and the day-160 story passed with both published logs unchanged. Resume `.tools/harvest661/run-aac87dfec610431ea32b530563804693`. Follow 779 and 1912 at town halls 31 and 73. Check guards at the edges of both frontages, preserving manual, company and combat assignments. Use the national run under 0.11.115 to investigate worker 105851 at the marketplace corner.

## 0.11.115 · Survey performance and checkpoint verification

P3–P6. Verified the year-1,014 launcher against its exact day-24,337 source and resumed from the six-day continuation on day 24,343. The local run resumed from day 649. See [matched measurements](PERFORMANCE.md). The baseline, optimised run and 12 daily reload comparisons reached day 661 with identical saves. Release foundations, Living World, access, island and frontier checks passed. The 5,000-observer test covers cache rollover, separation between nations, exploration and scout changes.

The local trial recorded 15 desertions in Ochre Hills at Terraced Reservoir 1874. Inspect its door and collision footprint before any supply rebalance. Replay the day-649 source below, comparing store debits, field rations and hunger. Keep the independent pre-change day-661 trial at `.tools/solsticeBase/run-ee61e29221dd4a6e868ca4ff39601031`.

Year 1,015 reached day 24,361. All 18 national daily reloads matched and the compressed checkpoint matched the 0.11.114 baseline. Resume `.tools/through1015/run-360ca051319e476e8d759289bf348e6b` with a fresh destination. Worker 105851 is still waiting. The checked anniversary copy and launcher are in `.tools/supply`.

## 0.11.114 · Preventing queues at busy passages

M1, Q3 and P3–P6. Automatic workers look five metres ahead for stationary queues. See [the four trials](PERFORMANCE.md) for the trade-offs. Worker 1479 returned home on day 645 after last resting on day 321. At the end of day 648 he was hauling 5.03 iron to Town Hall 49. Worker 2917 rested on day 647. Across the six-day trial, overdue trips ended at 103 versus 116. Four nearby loads remained versus 11. The final save matched an uninterrupted run byte for byte.

All 12 Release checks passed, including wrapped traffic cells, manual orders, cargo, movement and route safety. The day-160 story matched the published orders and daily results with all 38 crisis reload comparisons. Debug, staged export and installed Windows smoke passed. The national run reached day 24,343 with 6,809 residents, full meals, no nearby held loads and 156 overdue journeys. Both six-day continuations matched daily reloads. The year 1,014 launcher still opens the exact anniversary on day 24,337.

### Resume after 0.11.114

Keep the following two directories. Run the Release runner with separate fresh destinations. The next 18 national days finish year 1,015. Follow worker 105851, going to work after last resting on day 24,250. On the local branch, inspect 1912 near home and 779 holding 6.78 iron two metres from the destination at depot 31. Check the shortage in nation 18 on day 649 and the earlier field supplies in nation 14 using the day-643 and day-619 saves below. Keep physical access and delivery checks intact. The [remaining scope](#current-scope-and-next-checks) includes sustained performance and field supply, politics and overseas recovery.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/corridor1014/run-353ea546b4574194b3a4700243a7d2cd --days 18 --compare --trace-citizens 105851 --checkpoint .tools/through1015 --checkpoint-every 18 --checkpoint-slots 3 --audit-checkpoints --output .tools/through1015.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/crossing649/run-0d1e33bac5ac486d86de2ca389380d64 --days 12 --compare --trace-citizens 1912,779,1479 --checkpoint .tools/after649 --checkpoint-every 12 --checkpoint-slots 3 --audit-checkpoints --output .tools/after649.json
```

## 0.11.113 · Local depot access and day 643

Q3, M1 and Living World B. The revised household allocation served all of Juniper Vale on day 624. See [the comparison](PERFORMANCE.md) for food and travel outcomes. The day-631 checkpoint matched a separate uninterrupted run byte for byte. Both 12-day legs matched all daily reloads. Day 643 ended with 5,390 residents, 133 overdue travellers, six nearby loads, one repeated cargo position and no pending route checks. Minimum national meal coverage in the second leg was 99.36%. National stores remain at year 1,014.

All 12 Release suites, Debug and exported Windows smoke passed. The [Mossfield replay](Docs/Campaign/README.md) changed on day 118 with identical orders. Two independent runs matched the chronicle, daily report, commands and day-160 save. All 38 daily reloads from the crisis matched. The report and three affected screenshots have been refreshed.

### Resume after 0.11.113

Use separate new output directories for each trial. Keep the original saves. Worker 2917 rested on day 640. Trace worker 1479 near farmhouse 165, last rested on day 321. Compare access, queues and yield behaviour there before changing collision rules. For the earlier ration shortfall, replay day 619 from `.tools/porchAfterLocal/run-8ac7844fe79d4ab08201751445ebf1d7` and inspect nation 14's field packs on day 623 separately from household stock. See [current scope](#current-scope-and-next-checks) for remaining work.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/anvil1014/run-4acb00d11a314af88458a012afcbce8a --days 24 --compare --checkpoint .tools/after1014 --checkpoint-every 24 --checkpoint-slots 3 --output .tools/after1014.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/shared643/run-f0f9c15c5a544e169a9a3f58d4a687d6 --days 12 --compare --trace-citizens 1479,2917 --checkpoint .tools/after643 --checkpoint-every 12 --checkpoint-slots 3 --output .tools/after643.json
```

## 0.11.112 · Municipal streets and year 1,014

M1, P3–P6 and Living World B–C. In the first 12 days of AI street building ten nations completed 42 segments on the main branch and five completed 21 with local stores. See [the measured cost and remaining delays](PERFORMANCE.md). All 12 Release checks passed, as did the exact day-160 logs, Debug and exported Windows smoke. The final export ran without the previous editor warning after setting LOCALAPPDATA and APPDATA to the local tools folder. The 1280×720 atlas displayed 6,804 people on day 24,331. Launch the live day-24,337 save with `.tools/supply/Explore Year 1014.cmd`.

Both 12-day runs matched their uninterrupted controls and all daily reloads. The last six national days also matched. Start from the following directories with a rebuilt Release runner. Keep prior snapshots intact.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/anvil1014/run-4acb00d11a314af88458a012afcbce8a --days 24 --compare --checkpoint .tools/after1014 --checkpoint-every 24 --checkpoint-slots 3 --output .tools/after1014.json
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/streetVerifyLocal/run-c4ea39a7837e4b45b679572430d14e4c --days 12 --compare --trace-citizens 1479,2917 --checkpoint .tools/after631 --checkpoint-every 12 --checkpoint-slots 3 --output .tools/after631.json
```

Worker 2917 rested on day 628. Worker 1479 remains in traffic at farmhouse 165. For meal diagnosis, replay the day-619 branch from 0.11.111. Nation 7 had 13 local short meals on day 624. Nation 14 had seven short field packs on day 623. Check reachable depots, payroll and civilian reserves separately. Further scope remains in [Current scope and next checks](#current-scope-and-next-checks).

## 0.11.111 · Shared doors and guard clearance

M1 and Living World B. Starting at 24,313, residents 104952, 103531, 102639 and 106414 all reached rest by day 24,314 after missing every night on the earlier build. Overdue journeys ended at 96 versus 113, with no nearby held loads versus two. On day 619 the local branch had 110 overdue versus 136 and 18 nearby held loads versus 19. Worker 3127 rested on day 616. Both six-day runs matched every daily reload, and their compressed files matched independent uninterrupted runs. Release administration passed guard, player, company, cargo and arrival checks. The published 160-day campaign matched both logs.

Resume `.tools/porchAfterYear/run-492b8c4772df4f4482dd0e4aaa231d65` and `.tools/porchAfterLocal/run-8ac7844fe79d4ab08201751445ebf1d7`. Follow 104989 on the main branch and 2917 and 1479 with local stores. All 20 governments in the year-1,013 save had zero roads despite mature industry. Measure new investment against the same 12 days before changing AI spending.

## 0.11.110 · Benchmark cleanup and the year-1,013 archive

P5, P6 and M9. Local cleanup removed 344 automatic benchmark files and 48 superseded exports. Each of 1,568 dated and rolling files was verified byte for byte through gzip before retiring its plain copy. The local inventory is in `.tools/verified-archives.jsonl`. Thirteen older scratch reports already lacked their compressed slots. Leave those as diagnostics. Personal campaigns and presets are outside test cleanup.

Release foundations passed concurrent and abandoned session recovery, manual save retention, slot rotation, dated compression and old file links. Debug and Windows smoke passed. The Windows frame test made three automatic captures and left no slots. Use `Tests/Publish-Windows.ps1` for the verified export and `Tests/bin/Release/net8.0/SimulationChecks.dll` for future Release checks. The Godot editor reported a safe-save warning during export, but completed the build and the Windows game opened the archive.

The 18-day continuation from day 24,295 matched every daily reload through [year 1,013](Docs/Endurance/README.md#beyond-the-first-millennium). Resume `.tools/next1013/run-72749514b55844fdb2061953479ff3f5`. Check 104952 and 102639 near home. Local inventories continued through day 613 and all six reloads matched. Worker 2336 rested on day 611 and 3127 unloaded the wood. Resume `.tools/next613/run-cb3e35e696194a60ae62c7f06b9cd451` with a fresh destination and trace 2917, 1479, 4672 and 3127.

## 0.11.109 · Clearing town hall entrances

M1, P3 and M9. The local Windows build in `.tools/supply` opens the verified year-1,012 archive using `Explore Year 1012.cmd`. The most recent continuation is **day 24,295**, six days further, with 6,808 citizens. On 0.11.108, workers 102969, 103816 and 104320 all missed rest through this six-day comparison. On this release, all three rested by day 24,291. Overdue journeys fell from 214 to 192 and nearby held loads from two to zero. The local-store branch reached day 607 with 5,185 citizens. Overdue trips fell from 209 to 199 and nearby held loads from 43 to 33. These are matched comparisons with the old code on the same end dates.

Both continuations matched all six daily reloads. All twelve Release checks passed, including the amended administration test for long-route collision clearance. The published campaign orders and daily totals matched. Debug and Windows smoke, 1280×720 fleet controls and the exported historical atlas passed. The game still has open work in [Current scope and next checks](#current-scope-and-next-checks).

### Resume after 0.11.109

Use the local Release runner and the two separate branches below. The first command finishes the next 18 days through year 1,013. The second follows worker 2336 going home and carrier 3127, still holding 6.53 wood near depot 2262's approach after last resting on day 536. Worker 3617 rested on days 601 and 603. The revised town workforce changed the local results for 2336. Inspect the two-way crowd beside town hall 49 and farmhouse 165. Preserve manual orders, supplies, contract terms and collision checks.

```powershell
dotnet .tools/avenueFinal/checked/SimulationChecks.dll --campaign --resume .tools/returntrip/checks/run-5ec0070be4ec424388391a5fecb6f797 --days 18 --compare --checkpoint .tools/next1013 --checkpoint-every 18 --checkpoint-slots 3 --compress-checkpoints --audit-checkpoints --output .tools/next1013.json
dotnet .tools/avenueFinal/checked/SimulationChecks.dll --campaign --resume .tools/autumn/checks/run-113edff41f0c478ea83218c3ec080349 --days 6 --compare --trace-citizens 2336,3127 --checkpoint .tools/next613 --checkpoint-every 6 --checkpoint-slots 3 --compress-checkpoints --audit-checkpoints --output .tools/next613.json
```

The local runner and campaign files are excluded from Git. Rebuild the runner after edits. Check drive space before archiving more runs. The full checkpoint paths, tests and unresolved diagnostics are retained here.

## 0.11.108 · Year 1,012 and individual journey reports

P5, P6 and M9. [Year 1,012](Docs/Endurance/README.md#beyond-the-first-millennium) completed on 0.11.107 with all 24 daily save comparisons matching. Day 24,289 at tick 2,720,256 has 6,807 residents, 803,529 events, 98,689 biographies and 2,429 atlas frames. The Windows export loaded the compressed checkpoint and displayed the correct day-24,281 atlas snapshot. Launch locally with `.tools/supply/Explore Year 1012.cmd`. The original 1,011-year checkpoint is unchanged.

The audit counted 173 overdue journeys. Worker 102896 rested on day 24,287. Worker 104320 last rested on day 23,866 and repeated a 64-tick cycle between two blocked routes. The new trace also confirmed workers 2336 and 3617 reached home on the local branch by day 603. Continue from `.tools/newage/checks/run-b284f8bbfa234f6097cdbc0213901d4d`. Always set a fresh checkpoint directory.

## 0.11.107 · Woven tapestries for furnished homes

M4.2 and E1. Day 577 to 601 on the local-inventory, currency, reconnaissance, communities and weather campaign matched every daily reload. 5,167 people and 169 furnished homes in 16 nations at the end. The focused test exercised standard and monetary accounting, clothing priority, retained savings, stock, expiry and reload. All twelve Release checks passed and the day-160 story matched the published logs.

Resume the local campaign at `.tools/facets/checks/run-86337ac317e54946befc3e202e1c6c5a`. Of 238 overdue travellers, 15 carried loads near earlier positions. Workers 538 and 4656 rested on day 599. Follow up on 2336, 3127 and 3617. Worker 3127 was carrying 6.53 wood to depot 2262 and last rested on day 536. Compare loading positions and settlement routes before changing the walking rules.

## 0.11.106 · Less work in crowded campaigns

P3–P6. The two baseline and two retained candidate runs from day 24,265 produced identical compressed day-24,289 files. Average traffic indexing time dropped from 1,732 to 1,182 ms per simulated year. Whole-year simulation times varied from 14.92 to 16.62 seconds. See [matched runs](PERFORMANCE.md) for the discarded variant and limits. Added tests for replacing a citizen without changing population, same-tick offers and expiry, and keeping public history complete.

## 0.11.105 · Coastal reconnaissance and local shipyards

Living World B and M7. With local stores, reconnaissance, three AI nations and 200 days on seeds 1, 42 and 2412, losses at sea fell from 30 to four after scouts began rechecking their courses. Longer 355-day trials on those seeds plus 58 produced two landings, one each on 42 and 58. Many defended ports still turned transports back. The day-244 regression covers a real shore evacuation and a mid-delivery reload. The civilian expedition founded Flinthaven 2 and had eight residents on day 166. An early scout hauling change altered the scripted diplomatic crisis, so mainland scouts retain their normal supply. The integrated replay again matched daily.tsv and orders.tsv exactly.

## 0.11.104 · Island Realms and coastal raids

M7 and Living World B. Three Standard Island Realms trials on seeds 1, 42 and 2412 with open hostility, three AI nations and 200 days produced seven hostile landings and fourteen battle events. The pre-raid build had no battles. The unmodified seed 42 replay brought survivors home on day 112 with matching saves at every phase. The same manifest was checked for peace, blockades, empty field packs and duplicate pickup. The original civilian expedition still reached eight residents on day 166. Godot Debug and Windows smoke passed. The 1280×720 Windows fleet check exercised the new controls. Three more natural trials with local stores and reconnaissance produced scouts but no raids. Investigate stale sightings and yard supply.

## 0.11.103 · Regional leagues and border surveys

Living World B and C, M5 and M8. From the unmodified day-24,265 archive through 24,289, the previous build produced no discoveries. The revised run recorded 38, with 19 nations completing all 25 technologies. Four of seven regional leagues added a member, with no duplicate rosters. The year ended at 6,807 residents and 173 overdue journeys. The administration, Living World and island suites passed, including stale intelligence, defence and consent checks. Day-160 orders and totals matched the published replay. Use the original checkpoint again for final daily reload comparisons.

## 0.11.102 · Year 1,011 and faster research calculations

P3–P6 and M9. [Year 1,011](Docs/Endurance/README.md#beyond-the-first-millennium) is complete. Day 24,265 has 6,806 residents, 801,878 events, 98,452 biographies and 2,427 atlas snapshots. The new route rules left 130 overdue journeys, down from 902 on 0.11.100 for the same year. Carrier 104189 unloaded and last rested on day 24,259. The full interval had 228 births, 232 old-age deaths, full meals, no new war and just two strategy changes. Five-year audits and the original year-1,000 file are unchanged.

All 24 daily reloads matched. Repeating the year with the research optimisation matched all 491,006,934 uncompressed bytes. The end-of-year Windows atlas shows the previous ten-day snapshot correctly. [Matched timings](PERFORMANCE.md) show modest improvements in median tick cost and allocations. Slow day transitions, old queues and long periods of strategic inactivity remain open.

Resume with `--campaign --resume .tools/households/checks/run-291c9c81422348c5b08140fff1df271d --days 24 --compare --checkpoint .tools/next-year --checkpoint-every 24 --checkpoint-slots 3 --compress-checkpoints --audit-checkpoints --output .tools/next-year.json`. Inspect workers 102896 and 104320. For a player-facing inspection use `.tools/supply/Explore Year 1011.cmd`. The final Release runner is in `.tools/envoys/checked`.

## 0.11.101 · A way home through crowded streets

M4, P3 and M9. Resumed the original day-24,001 checkpoint through day 24,241 on 0.11.99. Its 6,810 residents included 874 automatic travellers still moving at least eight days after their last recorded rest. Carrier 104189 last rested on day 24,024. Its position changed by less than half a metre between the last two checkpoints while carrying the same food load. The same six days from day 24,241 ended with 870 overdue travellers before and 60 with the route changes. This is a snapshot of journeys, not a count of proven deadlocks.

The day-553 local-store branch ran to 577 with 24 matching reloads, 5,016 residents, 176 observed national basket prices and 33 nation-days below full meals. Worker 1606 rested on day 560. Audit five more loads and 235 overdue journeys in `.tools/nightshift`. The player campaign's original line attack lost Iona Alder in combat on day 104. The revised column attack kept all eight soldiers alive and verified their return without changing the assertion or battle rules. All 38 daily comparisons matched, as did four days from each freight checkpoint.

## 0.11.100 · Market earnings and national reserves

M4 and E1. Day 24,001 held 61,511,283 gold across public treasuries. Matched 48-day continuations ended at 61,579,081 before and 61,428,300 after, rounded to gold. Both ended with 6,804 residents, 95 old-age deaths and 64 upgrades. This measures treasury balances, not the purchasing power of households. The large archive uses the standard treasury. The reserve test covers both standard and monetary modes.

The 365-day five-nation trials on seeds 1, 42 and 2412 ended at 12,388, 10,205 and 15,732 combined treasury gold, down from 25,396, 25,299 and 23,697. All nations served full meals at the end, with no starvation deaths. See local `.tools/merchant`, `.tools/markets` and `.tools/provisions`. The campaign story preserved every order, 38 identical reloads and the day-160 victory. Food totals changed from day 145.

## 0.11.99 · Make room for overdue deliveries

Q3 and M4. Replayed day 529 to 553 from the dense trade save. The 0.11.98 branch in `.tools/guardpre` left carrier 2820 with 2.71 stone and last rest day 517. In `.tools/guardpost` this worker had rested on day 549 and was carrying a new load. The audit fell from one persistent nearby cargo to zero, with 4,849 residents and 24 daily reload matches. Workers 504, 1606 and 1706 also released their original loads. Worker 1606 still had a long trip home and last rested on day 495. The audit tracks loads only. The administration fixture protects recent arrivals, player orders, active units and cargo.

## 0.11.98 · A new direction for industrial nations

Living World A/B and M9. The same 20-nation archive ran from day 24,001 to 24,049 on 0.11.97 and 0.11.98. Changes of strategy rose from 1 to 94, completed improvements from 0 to 64 and final population from 6,489 to 6,804. Both branches recorded 95 old-age deaths. Of 20 halls, one reached level 2, two level 3, nine level 4 and eight level 5. Both new audits passed. This demonstrates a change in the decisions after industrialisation. Further stagnation after all upgrades remains possible.

Three matched 365-day Standard campaigns with five AI nations, diplomacy and seeds 1, 42 and 2412 produced 38, 60 and 50 strategy events against 20, 16 and 11 previously. Each retained its respective war count of 3, 1 and 0. No starvation deaths occurred. The administration suite covers the last missing production batch, reserves, manual orders, real construction costs and reload in both inventory modes. Local runners and results are in `.tools/horizon/checked`, `.tools/crownpre`, `.tools/crown` and `.tools/testera`.

## 0.11.97 · One thousand years on the historical atlas

M9.3 elapsed-time target complete. [The 20-nation campaign](Docs/Endurance/README.md) reached 1,000 years, day 24,001 and tick 2,688,000. Eighty consecutive five-year audits cover the entire continuation from year 600. The last archive contains 6,490 living people, 97,336 biographies, 787,979 events and 2,401 atlas frames. All 20 nations were sovereign. The final checkpoint then passed comparisons through day 24,007 on the updated simulation. The Windows export rendered the full archive. Debug and Windows smoke verified the census display in unrestricted and restricted views.

P1–P6. Six native 1080p Windows runs completed on the same day-1,146 input with zero pending ticks. Median trial throughput was 88.76 FPS before and 88.92 after. The p99 frame time increased from 37.93 to 39.35 ms. See [the matched measurements](PERFORMANCE.md). The 0.11.97 Windows export and Debug both passed the new atlas tests.

The endurance run completes the duration check only. This multi-version campaign cannot certify long-term inflation or strategic diversity. Only seven wars occurred and all ended by day 94. Remaining work and exact commands are under **Current scope and next checks**.

## 0.11.96 · Open a campaign checkpoint

M3, M9. The Windows build and Debug smoke opened a compressed campaign with a new ID and a stopped clock, rechecked the original and rejected damaged data without losing the active campaign. A plain checkpoint rendered successfully. The Release suites passed, including reloading plain and compressed rolling saves. The player replay matched both published logs and all 38 daily comparisons.

Starting from the 0.11.94 day-481 checkpoint, the 48-day freight test matched reloads and cleared both prior loads of cloth and fuel by day 505. The follow-up ended on day 529 with 4,659 people and two other flagged workers, 504 with wood and 1606 with iron. On a second branch the two flagged food loads cleared. Inspect dense two-way civilian traffic next. The 0.11.87 endurance run has reached year 985.

## 0.11.95 · Faster supply checks and map surveys

P1–P6. [Paired profiles](PERFORMANCE.md) on a 4,032-person world recorded a reduction of 49.7% in total time for a game year. The six-day median tick rose 29.8%, while the 24-day median fell 27.2%. Day-boundary stalls remain. The before and after saves were identical at day 487 and day 505. Release checks, including in-tick reservation invalidation and research, passed. Both soaks, Living World, island replay, Frontier, access, interrupted saves, the 38-day comparison, Debug and Windows smoke, atlas and victory renders passed.

M9.3. At year 950 the 50 audits since year 700 recorded 25,617 births, 25,633 deaths and 10,312 office events. No missed meals, battles or recurring loads appeared. The largest sampled working set was 897 MiB. The latest run has reached year 970. Complete the target and repeat native Windows measurements with no competing test. Follow up on AI freight near town halls in the separate local economy trial.

## 0.11.94 · From the mill to the marketplace

M3, M5 and Living World E1. Two 480-day runs used seed 2412, Huge, 20 AI nations, local inventories, currency, diplomacy, reconnaissance, communities and seasons. Comparing 0.11.93 to this release, the 400 year-end observations went from zero to 79 complete baskets and from zero to 19 daily changes. Both runs ended with 20 populated nations. The final population rose from 4,032 to 4,320 and recorded starvation deaths fell from 18 to zero. The lowest single-day meal coverage fell from 90.1% to 77.2%. Two loads stayed within four metres without rest on day 481, workers 3776 and 3954. More seeds and investigations into shortages are still needed. Multiple changes affect AI outcomes.

Resuming 0.11.93 day 481 for 24 days with daily comparisons cleared all three previously flagged loads and finished the watchtower. The audit counted 154 complete baskets in 480 possible observations across 15 nations, with 62 changes from the preceding day. Observed indices ranged from 86.36 to 111.10 with a peak absolute change of 17.07%. There were 20 observations below 99.9% meal coverage. This is too short to establish long-term stability.

Release checks, both administration soaks, island, six Frontier and three access branches, interrupted saves, 38 player campaign comparisons, both four-day port comparisons, Debug and Windows smoke and six renders passed. Next, profile the day transition with the day-481 local save. The separate national inventory run reached year 940.

## 0.11.93 · Full stores and the march home

M3, M4, M9. The day-193 save from 0.11.92 that had failed the ledger check on day 195 passed 24 days with matching reloads. A fresh 20-nation run with local stores, seasonal weather, currency, living population, diplomacy and reconnaissance passed 480 days and 20 archive audits. The day-193 count of similar loads near the previous position fell from 41 to zero. Three remain at day 481 including builder 1226 near guards in nation 8. Investigate those routes next. All 20 nations had residents, 4,032 in total. There were 30 battle events and 66 deaths from all causes. Exchange rates were reported but the price basket was absent at every sample.

The [updated player replay](Docs/Campaign/README.md) again passed all 38 daily reload comparisons plus both four-day port checks. Debug, Windows export, six renders, both soaks, Release checks, island, three access and six Frontier scenarios passed.

M9.3. The 0.11.87 endurance continuation reached year 900. The 40 audits since year 700 recorded 21,479 births, 21,471 deaths and 8,352 office events. No battles, missed meals or recurring cargo appeared in this leg. The highest sampled working set was 843 MiB.

## 0.11.92 · Life on the map and a complete player campaign

M9 final integrated scenario passed. [Seed 42 and the full order log](Docs/Campaign/README.md) cover ordinary construction from five residents, elections, farming research, a second town, negotiated access, land and sea trade, war, an accepted peace offer, a food crisis and Endurance victory. All 38 daily states including the crisis day matched after loading the day-123 file. Separate four-day checks after mid-haul and mid-voyage saves passed. The exported game rendered the crisis, a battle, a biography, the atlas, an Embassy and victory. Release checks, both soaks, six Frontier branches, three opening regressions, Debug and Windows smoke passed.

M9.3. Thirty additional audits from year 700 through 850 recorded 15,739 births, 15,710 deaths, 6,300 office events, no battle events, full meal coverage and no recurring stationary cargo. All 20 populations were positive. The largest sampled working set was 822 MiB. Continue to check long-run economic behaviour and the absence of conflict in this particular world.

## 0.11.91 · Choosing sea freight

M7 and Living World E. A human Commonwealth on Archipelago seed 42 started receiving grain from Verdant League on day 59 by land. The computer seller stocked a port and delivered its first sea shipment on day 72. By expiry it had shipped 78 grain including 10 loads by sea. Mid-voyage preference change, non-party refusal, payment once, revoked access, all Release suites, opening and Frontier replays, both soaks, daily comparisons and exported Windows Embassy rendering passed. The full player order replay and atlas changes follow separately.

## 0.11.90 · Meals before a recruit’s first order

Q3. In a five-citizen player campaign on seed 42, seven of eight unassigned recruits deserted while awaiting orders before this fix. All eight were available on the corrected run. Coverage includes a held post, manual interruption, rally, administration pause, disabled supply, stance, inventory conservation and mid-route reload. Default and specialised Release suites, both soaks, short daily comparisons, Debug, exported smoke and rendered supply controls passed. The end-to-end player campaign is still in development.

M9.3. Day 19,201 completed the first 800 years. All 20 audits since year 700 had full meal coverage and no nearby loads carried continuously between checks. This marathon uses national inventories and the 0.11.87 runner.

## 0.11.89 · Food access in crowded towns and station deliveries

Q1, P2 and Living World A/E. Matched 120-day Standard openings with five AI nations, diplomacy, reconnaissance and local stores on seeds 1–16, 19, 42, 58 and 2412. From 0.11.88 to this build, starvation deaths went from 35 to 0, survivors from 4,835 to 4,874, failed routes from 69 to 62 and surviving governments from 99 to 100. Wars rose from 20 to 21 and all-cause deaths from 172 to 184. This is evidence for food access, not an overall mortality improvement.

`--access-replay` passed with reloads on days 57, 81 and 61 for seeds 1, 4 and 42. Resuming three older affected games also avoided starvation. The stranded day-81 save of Copper Strand finished day 120 with no deaths across its five nations. Rail tests check the delivery, subsequent production and both repair expenses even when a train unloads on the repair tick. Release suites, both administration soaks, six Frontier runs, daily comparisons, Godot Debug, exported Windows smoke and three rendered control checks passed. The separate national-stock marathon passed year 775 on 0.11.87.

## 0.11.88 · Small transactions in large treasuries

Living World E1. Large wage, tax and refund sequences, a mid-payroll reload, overdraw, fractional independence and all Release suites passed. Both soaks, daily replays, Godot Debug, Windows smoke and the exile and supply renders passed. See the [year-700 accounting comparison](PERFORMANCE.md). The original marathon uses 0.11.87 throughout this leg and does not include the treasury correction. A wider local-store test exposed a separate crop failure on seed 4. Inspect `.tools/copper/checks` around days 65–89, then rerun seeds 1–16, 19, 42, 58 and 2412.

## 0.11.87 · Lower memory use in long campaign tests

P6 and M9.3. All three day-16,803 through 16,807 JSON snapshots matched 0.11.86 in full. Truncation, trailing bytes, an altered byte at 32 KiB, indexed recovery, all Release suites, both soaks, short daily comparisons, Debug and Windows smoke and exported exile, boarding and supply controls passed. The [matched trial](PERFORMANCE.md) measured lower memory use and longer verification. A new continuation from year 700 is running with the streaming 0.11.87 runner. The local directory is `.tools/years1000/checks/run-2ab64b28ba47487f97217fe714d81db5`. Check `.tools/years1000/years.log` and latest.json for progress before restarting. Never start two writers on one slot directory.

## 0.11.86 · A journey into exile and year 700

M6.3 and M9. Recognition without movement, civilian leader evacuation, autonomous departure, revocation, manual release, a mid-trip save, refuge and the walk home passed. The exported Victory conditions view verified departing, cancelling, restarting and the original atlas entry. All Release suites, both administration soaks, both short replay comparisons, Debug and Windows smoke and exported fleet and supply controls passed. This covers one civilian leader travelling by land. Larger delegations and sea evacuation remain open.

The original 20-nation branch reached [year 700](#continue-the-long-campaign) with full meals at every audit. All 10,264 deaths since year 600 were from old age. Daily reloads from day 16,801 through 16,807 matched on this build. Investigate checkpoint working sets before a longer continuation.

## 0.11.85 · Reaching food in crowded towns

P4, Q3 and Living World B. The 0.11.84 control reproduced all ten deaths at Silver Sound. The new route passed a two-way footprint test, stock debit and reload, all five local-store runs, the original day-61 rescue through day 121, all Release suites, both soaks, daily comparisons, Godot Debug and Windows smoke and supply controls. See [matched measurements](PERFORMANCE.md). The independent long campaign passed year 685 using 0.11.82.

## 0.11.84 · A diplomatic track record

Living World B3. Fresh contacts in seed 2412 had eight trust on a live pact. They previously needed ten to send a request. Verified new, honoured, expired, strained and stale-contact cases, including expiry before answering. In 120-day five-nation Standard runs on seeds 2, 19, 42, 58 and 2412 with diplomacy and no hostile start, fog gave two requests and two alliances, both in seed 2412, and seven wars overall. The same seeds previously gave no requests and seven wars. Without fog the new rules gave eight requests, eight alliances and four wars. Neither pooled series had starvation deaths. With local stores and fog there were five wars, two alliances and ten starvation deaths at house 157 on seed 42. The 0.11.83 baseline reproduced those deaths. Check its entrance and reachable depot routes using `.tools/housebaseline/checks/day-000061.json`. All Release suites, both soaks, daily replay comparisons, Godot Debug and exported Windows smoke and fleet controls passed.

## 0.11.83 · Boarding merchant ships and reaching year 650

M7.2 and M9.3. Verified a real iron shipment with war and peace, close and distant screens, passengers, insufficient crew, intact hull, AI boarding, manual opt-out, escape at sea and ashore, lost port, a replacement crew and a single unpaid three-unit unloading across reload. Release suites, both soaks, both daily comparisons, Godot Debug and Windows smoke passed. An initial render selected a disabled crew control on another ship. Ships without passengers now show boarding guidance. The exported 1280×720 Fleet test passed with both boarding and crew replacement. Passenger vessels, armed hulls and prisoner exchanges are outside this capture rule.

The original campaign reached [year 650](#continue-the-long-campaign). Six days of daily reloads from day 15,601 matched. The next 50-year leg is running on the 0.11.82 simulation under `.tools/years700/checks/run-74800ade3bb84752a53ea50b3dc18857`.

## 0.11.82 · Supply convoys under fire

Q3 and M5.3. The 24-day siege now includes two attackers, a wounded screening escort and a loaded worker, a replacement delivery, relief and a manual withdrawal. A second casualty pass and a reload agreed on one lost shipment and no additional stock debit. A separate branch checked a loaded worker after loss of the depot. All Release suites, both administration soaks, daily reload comparisons, Godot Debug, Windows smoke and the exported supply and surrender views passed. The endurance continuation from year 600 uses 0.11.81 in `.tools/years650/checks/run-c2f66874d48043c18abc3a496fd3677d` and passed year 620.

## 0.11.81 · Clearing a crowded corner and reaching year 600

P4 and M9.3. The original campaign is preserved through [year 600](#continue-the-long-campaign). All ten intervals from year 550 had full meal coverage. Investigated worker 62403, the sole continuous load flagged in that interval. From day 14,281 the old route finished on day 14,301 and the new route on day 14,287. Starting at day 14,161 the new route completed the same day. Continuous and daily reload tests matched from 14,281 through 14,288 and from 14,401 through 14,407 on the new runner. The earlier saves remain in slots 2 and 3.

Both inventory modes passed four cargo types, normal walking speed, stock retention, protected orders and reload. The Release suites, both soaks, 30-day local simulation, 5,000-person replay, Godot Debug, Windows smoke and exported supply, surrender and 500-report views passed. Resume the original campaign from day 14,401. Investigate high national treasuries and long periods of diplomatic inactivity separately from physical inventory and currency trials.

## 0.11.80 · Allies respond to border demands

Living World B3 and M5.2. A controlled mine dispute tested an autonomous guarantee, an unavailable ally bound by treaty and a willing seller. The pending alliance matched across reload, its acceptance deterred the aggressor and the alternate sale delivered iron. A separate test kept a human player's decision pending after a fresh warehouse sighting while rejecting stale and missing reports.

Five unmodified Standard campaigns with five nations, diplomacy, no hostile start, 120 days each and seeds 2, 19, 42, 58 and 2412 produced 11 wars on 0.11.79. The same starts produced 10 defensive requests, nine defensive alliances and four wars here. With reconnaissance on, seven wars and no defensive requests occurred. All 15 runs had zero starvation deaths. These small trials do not establish long-term balance or spontaneous coalition formation with fog. Release suites, daily reloads, both soaks, Godot Debug and Windows supply, overview and surrender checks passed.

## 0.11.79 · Breaking a siege

Q3, Living World B4 and M5.3. Four daily reviews behind an intact wall produced no claim. Opening the approach required three fresh reviews. During the 24-day garrison test, separate branches verified an accepted demand, a relieved siege, a missing meal, low health, a pending demand across reload and one AI demand after resupply. Release suites, both soaks, daily comparisons, Debug and Windows smoke passed. The exported 1280×720 town panel showed two days held and three ready soldiers, then opened the correct embassy. The remaining field trial needs a contested route with simultaneous relief and fighting.

## 0.11.78 · Smoother daily reviews and year 550

P1, P4 and M9.3. The continuation to day 13,201 has ten audited checkpoints and a separate six-day daily reload comparison through day 13,207. Both release endpoints in the performance comparison reproduced the same 232,908,483-byte day-12,007 state. The administration suite exercises one-way movement, 64 routes after an entrance reopens, gate bypass, partial preparation, a changed footprint and a cold reload. Release suites, both soaks, daily comparisons, Godot Debug and Windows overview checks passed. The year-600 continuation started from year 550 in `.tools/years600/checks/run-3ebe4afe28a441a3863e5d82a2543d0a`. The last war in this run ended on day 94. Investigate long-term diplomacy and treasury growth. The next gameplay target is siege control and relief.

## 0.11.77 · Food for long marches

Q3 and M5.3. The controlled 166-metre, 24-day siege in Tests/SiegeSupplyChecks.cs reproduced ten shortage days on 0.11.76. With the same two-carrier limit, three infantry and initial stocks, all 24 daily checks passed. A reload with two shipments underway matched uninterrupted play. A pause preserved both loads. A separate partial shipment respected the reserve. Release suites, both soaks, daily replay, Godot Debug, Windows smoke and the Supply render passed. The original endurance run continued from year 500 through at least year 530 under `.tools/years550/checks/run-3607d02d3e1f4724acf49b101f477530` on the original runner. Next check relief, fortifications and surrender decisions in this siege.

## 0.11.76 · Ration queues and a 500-year campaign

Q3, Living World A and M9.3. The original 20-nation campaign reached day 12,001. A six-day comparison matched daily reloads through day 12,007. In separate local supply tests all six affected soldiers across seeds 42, 58 and 2412 finished day 181 on duty with rations. Tested a blocked approach, retry delay, arrival tolerance, no early withdrawal and the final stock debit. Five fresh starts and four day-91 replays passed. [Measurements](PERFORMANCE.md) include settings and combat coverage.

Release checks, interrupted saves, both administration soaks, 30 days with local stores, the 5,000-person comparison, Godot Debug, Windows smoke and exported supply, overview and fleet controls passed. Continue from [year 500](#continue-the-long-campaign). Next verify supply across a prolonged siege with civilian reserves and manual orders, then measure daily review spikes again. The 1,000-year endurance target and full campaign demonstration remain open.

## 0.11.75 · Faster decisions in mature nations

P1, P4 and Living World A. Across three paired 896-tick trials at year 450, planning time fell by 85.8% and median p95 tick time fell from 19.61 to 15.87 ms. Slow daily reviews remain open. Day 10,809 matched byte for byte. The administration suite passed 2,262 placement and research comparisons. All Release checks, both soaks, continuous versus daily reload, Debug, Windows smoke and the Fleet render passed. Five 180-day Archipelago tests with communities, local stores, fog, seasons, currencies and hostile starts had no starvation deaths. Seed 42 had three independent soldiers desert near the capital. Reproduce from day 91 and check depot reach before treating the logistics work as finished.

## 0.11.74 · Detours around naval patrols

Living World B, M7.2. A ship on an initially clear course waited for actual sight, routed outside gun range and reached the exact destination. A separate day 80 branch of the organic Archipelago replay added a friendly escort and a hostile blockade after departure. All passengers returned on day 81, the hold emptied and the escort stood down identically across reload. Debug, Windows smoke, exported 1280×720 Fleet controls, Release suites and both soaks passed. This is a controlled blockade. Observe spontaneous hostile expeditions separately. Boarding, capture and diplomatic exchange remain open.

## 0.11.73 · Faster national reports and year 450

Q5 and P1. The 500-company graphical test exposed two reports disappearing from a single acknowledgement. Both Debug and Windows now retain 499, clamp the last page after a bulk action, search and open the correct company and restore a report. Release suites, interrupted saves, island replay, local and 5,000-person daily checks, both soaks and Windows smoke passed. M9.3 reached day 10,801 and matched six days of daily reloads on a separate branch. The first compressed long run continues from year 450.

## 0.11.72 · Smaller endurance checkpoints

P5 and M9.3. Rotating compression is opt-in for the test runner. The foundations suite verifies compressed and plain recovery, incomplete staging, a truncated publication, multi-buffer Unicode comparison and byte-identical continuation through a standalone file or directory. Day 9,602 measured 88.43% less disk usage for an identical payload. The in-game Windows build remains 0.11.71. Use the new runner for the next endurance continuation.

## 0.11.71 · Escorts and convoy raids

Q3, M3.2 and M4.4. New administration checks cover neutral carriers, manual orders, a saved AI escort, a focused assault, automatic release on delivery, one unit of food stolen, the balance returned to stores without new production, and an interrupted six-food treaty with no payment. The exported supply panel exercises the actual escort button. Extended wars, sustained escorts and blockade recovery still need coverage. The continuing year 400 branch uses the earlier ration build.

## 0.11.70 · Field rations and safer food deliveries

Q3, P3, M4.4 and M7.2. Verified a loaded convoy through day 19, shortage and discharge, proportional meals, isolated homes, construction reservations and a blocked bend. The seed 42 island replay now covers an aborted landing, a second charter, crew relief, resettlement, homecoming and eight residents in Flinthaven on day 166. In the 20-nation national-inventory campaign, year 400 passed all eight additional audits. The six-day comparison from day 9,601 on the field ration build also passed. All Release suites, both administration soaks, island and interrupted-save checks, 5,000-person and local daily reloads, Godot Debug and Windows export passed. The exported 1280×720 supply panel verified warning, automation and pin controls. Five 150-day AI Archipelago campaigns with diplomacy, hostile starts, fog and local stores (2, 19, 42, 58 and 2412) and two older day 76 branches (2 and 42) reached day 151 without starvation. Only two battle events occurred across the five new starts. Continue the long run from the verified slot below. Interception, longer sieges and hostile blockades remain open.

## 0.11.69 · Year 360 checkpoint

M9.3. The same day 6,025 campaign advanced to days 6,601, 7,201, 7,801, 8,401 and 8,641 on successive builds. All 29 intervals passed the rotating checkpoint audits. A separate 0.11.68 comparison from day 8,641 through day 8,647 matched after daily reloads. Resume the main run at day 8,641. The verification replay did not replace its checkpoint. Release game checks, foundations, administration, late campaign, Living World, both 20-nation soaks, interrupted saves, island replay, the 5,000-person daily comparison, Debug and Windows smoke passed. The executable remains 0.11.68. This entry updates the evidence only.

## 0.11.68 · Surrender and relief

M2 and M5. A new diplomatic war fixture covers demilitarisation of a capital, refusal, withdrawal, expiry, cooldown and identical decisions across a pending-offer reload. In a separate 20-nation campaign with local inventories and fog, an unsupplied attacker prevented the demand. Restoring the rations allowed five residents and 11 stored iron to transfer once. The exported Windows `--surrender-view` pressed the demand button and displayed ownership, reply deadline and 12-day demilitarisation. This verifies controlled scenarios. Long AI wars involving relief and active repairs still need observation.

## 0.11.67 · Settlement travel costs

P4. Three matched ten-day runs from day 7,801 per build. Settlement review took a median 238.15 ms total, previously 619.38 ms. The slowest review regressed from 106.96 to 114.94 ms. Day 7,811 matched byte for byte. Dedicated tests cover gate permissions, topology, reload, seasons and abandonment. All Release suites, island replay, save interruption, both administration soaks, 5,000-citizen daily reload, Debug and Windows smoke passed. Continue profiling strategy and the first review after a reload.

## 0.11.66 · Interrupted save recovery

P5. `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --save-interruption` passed all four cases, including a retry followed by deliberate damage to the disposable primary. The game compiled and Debug smoke passed. Child processes exit inside the real writer. The disk-full case uses an injected I/O error. Machine power failure and filesystem failure are outside this test.

## 0.11.65 · Battering rams and gate assaults

M2 and Q2. Both inventory modes passed the 48-tick gate breach, absent iron, duplicate issue, foreign command, unsupported carrier, decoy road, AI planning and mid-strike reload cases. The first exported capture showed the paused carrier pointing sideways. After correcting initial facing, the exported 1280×720 `--siege-view` verified the equipment button, readiness display and first impact. Debug, Windows, Release suites, island replay, both soaks and the 5,000-person comparison passed. Year 325 is verified on the preceding build. Prolonged supply, surrender and defence against an active repair crew remain separate tests.

## 0.11.64 · Island expeditions and a 300-year campaign

M7.2 and M9.3. Seed 42 progressed without scripted orders through freight on day 72, departure on 77, foundations on 80, housing on 87, return on 91 and eight residents on 166. The separate loss-of-crew branch recovered passengers and cargo. The first planner stalled on getting materials to the port. The revised planner completed seven inhabited towns across five local-store seeds. A separate national-store series yielded nine. The restored year 300 campaign matched through six more days. Release suites, both administration soaks, the 5,000-person reload comparison, Godot Debug and exported Windows smoke passed. Inspected the exported 1280×720 `--island-view` on day 77 with three passengers and 80 cargo. Hostile crossings still need extended coverage.

## 0.11.63 · Home ports and diverted shipping

M7.2. Reopened the day 6,025 checkpoint from 0.11.62 in a fresh rotating directory. Baseline Archipelago seeds 2, 19, 42, 58 and 2412, 100 days each, three normal AI starts, fog, diplomacy and local stores produced 13 scouts, no overseas settlements and no starvation. The AI lacked an expedition planner. The lost-port regression revokes passage with three iron underway, destroys the origin, then provides a replacement after waiting offshore. The restored and original campaigns both unload exactly once without paying the buyer. Living World checks and Godot Debug smoke passed. Next implement the autonomous voyage.

## 0.11.62 · Continuous freight checks

M9.3. The revised runner and earlier runner wrote byte-identical saves on days 6,013, 6,019 and 6,025. Repeated positions fell from 2, 1 and 1 to zero at all three checkpoints after excluding cargo that changed between samples. Two deliveries still warranted investigation and subsequently emptied. The foundations suite covers repeated trips and daily audit resets. [Performance evidence](PERFORMANCE.md) includes limits of this run. The latest Windows game is 0.11.61.

## Current scope and next checks

| Area | Verified gameplay | Limits of the evidence |
| --- | --- | --- |
| Administration Q1–Q6 | Housing, construction and opening crews, reinforcement, company supply and mergers, repairs, searchable alert severity, independent acknowledgements, control groups, modifier previews, key swaps, campaign overrides and direct staffing from town records. | US layout with Godot viewport events and simulated AZERTY and QWERTZ legends. Physical non-US keyboards were unavailable. |
| Living World A, B, D, E and F | Six Frontier branches with four additional grain replies, trade, reform, recognition, reunification, three generations, a separate peace, household relief and a naval response under fog. | Reunification, the garrison challenge and the blockades used prepared circumstances. The six coalition campaigns used ordinary AI starts. |
| Original M1–M9 | Five-worker victory, mining towns across five governments, sea supply, household budgets, siege, exile, industrial rail, flood detours, funded international rail and archived campaigns. | One of three export starts built an international line by day 800. This small sample cannot establish its prevalence. See [Briar Crossing](Docs/Campaign/Briar-Crossing.md) and [Mossfield](Docs/Campaign/README.md) for recorded decisions. |
| Optimisation P1–P6 and Living World C | [Before/after measurements](PERFORMANCE.md) on mature saves, synthetic worlds, Windows exports, automated input and checkpoint replays. | Short trials cannot establish long-term capacity. Concentrated starting crowds can still wait a long time for rest. GPU timings unavailable on the tested renderer. |

### Reopen the original 1,000-year checkpoint

[Endurance results and the 81 checkpoint rows](Docs/Endurance/README.md) cover the year-600 to year-1,000 continuation. The target is complete. The last day is **24,001** and its tick is **2,688,000**. The final leg ran on 0.11.87. Neither the long test nor its completion percentage measures completion of the remaining gameplay work.

The verified local run is in `.tools/years1000/checks/run-2ab64b28ba47487f97217fe714d81db5`. Its final file is `slot-3.json.gz`. A separate copy is in `.tools/supply/Year-1000.json.gz`. Use **Load campaign → Open checkpoint** in the exported Windows game. These files stay out of Git. A fresh checkout can use the command in the endurance report.

This command passed with six daily reload comparisons on 0.11.96, reaching day 24,007. It leaves the original archive alone.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/years1000/checks/run-2ab64b28ba47487f97217fe714d81db5 --days 6 --compare --output .tools/verify-millennium.json
```

### Next checks

1. Repeat the layout test with `--render-check --keyboard-layout-check --preview-azerty --preview-modifier` or use `--preview-swap` in place of `--preview-modifier`. For additional hardware coverage, open Keyboard shortcuts on a physical non-US keyboard. Inspect several labels with **Check key**. Exchange two groups and remap **Faster**. Apply, reopen and check recall, speed changes and typing in a name field. Reset the test preferences afterwards.
2. For broader campaign evidence, use the ordinary export observer on more seeds and compare permit coverage, visibility, available staff and paid receipts. Keep the results separate from the controlled three-year iron service.
3. Rerun the player story after future gameplay changes. Compare the twelve campaign files and refresh [the account](Docs/Campaign/README.md) if outcomes change. Keep optimisation and historical checkpoint advancement paused.

## 0.11.61 · Governments in exile

Living World B4, M6.3 and M9. Tested domestic seat loss, lapsed and active alliances, a witnessed mission, preservation of stock and citizen coordinates, save and reload, restoration and the prior atlas date. Six Release suites, two 20-nation soaks, both replay comparisons, Debug and Windows smoke passed. The Windows render checked the campaign results, historical atlas, shipwreck and service panels. Exile is diplomatic recognition by a treaty partner. Physical court evacuation and prisoner exchange remain open.

## 0.11.60 · Rescue at sea

M7 and M6.3. The convoy fixtures cover spare seats, preserving regular passengers, no distant rescue, real loss, blockade, survivor privacy, deterministic mid-rescue reload and landing. Six Release suites, both soaks and daily replay comparisons passed. Debug and Windows smoke passed. The exported fleet screen showed two of three seats occupied by rescued sailors after a guarded cargo ship went down. Capture and prisoner exchanges are still open.

## 0.11.59 · Lives and service records

M6.3 added personal work and land combat histories, retirement and family and service navigation. Thirty farmers, repeated harvests, retirement, passive defenders, one award across a mid-battle load and private records passed. All six simulation suites, transfer soak, both replay checks and Debug smoke passed. The older Huge day 5,425 checkpoint also matched daily reloads for six days with 1,943 employment records, 17 retirements and 29 deaths. The Windows check walks from an ID-filtered military register into family, service, engagement and commander panels. New service events cover land combat, with no reconstruction of past jobs or strikes. Naval rescue and exile remain open.

## 0.11.58 · Lines of succession

M6.3 now tracks office departures and preserves emigrants in the national inventory rules. The foundation regression saves after an intermediate generation dies, restores, then checks the grandchild beats an unrelated namesake and a line without relatives starts a new dynasty. Hidden archives remain private. Debug smoke and the simulation checks cover government behaviour and campaign compatibility. Existing saves have no retroactive emigrant data. Next add careers, service events and register navigation.

## 0.11.57 · Rotating endurance checkpoints

Seed 42, two slots with six audit reports, day 16 matched uninterrupted execution byte for byte after simulated interrupted writes. The foundations suite adds a stale-index case. The 200-year save passed daily reload comparisons over six more days, wrote three checkpoints into two slots and resumed through day 4,849. See `.tools/rolling/{huge,final}.json`. The latest full Windows build was tested before this runner-only update in `.tools/guard-lane`.

## 0.11.56 · Barracks access

Administration, M1.1 and M3.3. The same 20 days from seed 2412 day 4,418 showed five nearby loads without rest before and one after. Carrier 16,031 unloaded by day 4,448. On the subsequent ten-day checks the counts were 1, 2, 0 and 0 through day 4,478. See `.tools/native-test/inspection`, `.tools/guard-lane/inspection` and `.tools/guard-lane/follow`. This is a separate replay from the 200-year run below. Walking to the post, manual orders, company protection, the player branch, recent delays and a saved review passed the focused tests. All Release suites, both daily comparisons, Debug, Windows and both command panel checks passed.

## 0.11.55 · Full-resolution measurements and cargo checks

P1 and M9.3. Three verified trials at each resolution with 5,074–5,103 residents, Ultra and a 4× request. Median 81.72 FPS at 1920 × 1080 and 78.57 at 1280 × 720. Actual speeds 3.986× and 3.980×. Frame hitches remain. Full measurements and limitations are in [PERFORMANCE.md](PERFORMANCE.md). Debug and Windows smoke passed. The expanded audit flagged five nearby loads, including 15,532, over days 4,418–4,438 and the saved state matched the prior run byte for byte.

The Huge all-AI seed 2412 run reached **day 4,801, or 200 of 1,000 elapsed years**. All 20 founding nations retained populations. The last 323 days included 2,566 births, 2,612 old-age deaths, full meal coverage every day and a low of 1.86 days of reserves. At the last save there were 6,467 people, 125,940 events, 481 atlas frames and zero pending replans. File size 90,845,784 bytes, working set 1,996,787,712 bytes, time resolution 0.0078125 seconds. This campaign spans several releases. These results measure continuity across versions.

The latest save and its audit are local to this checkout. The remaining 19,200 days represent 2,150,400 ticks. Keep the checkpoint files on a volume with room for archive growth. The path below is local, and the output folder can be changed. For short checks use `--days 2 --compare` in place of `--until-day 24001`.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/timber/long/day-004801.json --until-day 24001 --checkpoint .tools/endurance-next --checkpoint-every 240 --checkpoint-slots 3 --output .tools/endurance-next.json
```

## 0.11.54 · Receiving lanes for raw materials

Administration and M4.1. Eight material and inventory combinations cover alternate storage, protected orders, capacity and reload. Release suites, both soaks, both daily comparisons, Debug and exported Windows smoke passed. The Windows field and fleet control checks both passed on the same export. At day 4,478 worker 19,885 carried the same wood as at day 4,418. The revised worker unloaded at depot 2,305 after 405 ticks from the later save. A 60-day replay from day 4,418 showed the worker resting without cargo on all three census dates. Another food carrier, 15,532, still appeared in two samples. Compare `.tools/timber/matched` with `.tools/sea-watch/long`. Investigate the crowded Barracks 347 in the day 4,298 save. The longest campaign continues from day 4,478.

## 0.11.53 · Escort workers and concentrate fire

M3.2. Target priority, flag bearer exclusion, friendly and unseen targets, tracked movement, hostile building damage, capture, loss of sight, demobilisation and an escort queued behind focus passed. Save and load matched for both orders. All Release suites, both freight soaks, two daily comparisons, Debug and Windows smoke passed. The exported `--render-check --field-orders` verified mouse input and queued actions in `.tools/field-orders/orders.png`.

M9.3. Continuing on 0.11.52, day 4,478 has 6,513 residents, 448 atlas frames, 112,190 historical events and an 82,996,388-byte save. Full meals every day despite reserves reaching 2.14 days. 950 births and 914 old-age deaths in 360 days. Investigate wood carrier 19,885 from `.tools/sea-watch/long/day-004418.json`. Resume with `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/sea-watch/long/day-004478.json --until-day 24001 --checkpoint .tools/later --checkpoint-every 120 --audit-checkpoints --output .tools/later.json`.

## 0.11.52 · Coastal patrols

M7.2. A crewed scout made a round trip and matched a reload at the turn. Ownership, invalid destinations, cancellation, reassignment and voyage log size passed. The Windows render fixture exercised Patrol, End patrol and Escort, captured at `.tools/sea-watch/orders.png`. All six Release suites, both daily save comparisons, Debug and exported smoke passed.

M9.3. The previous 0.11.50 build continued for 360 days to day 4,118 (4,117 of 24,000 elapsed). 1,123 births and 1,172 old-age deaths left 6,477 people. Daily meals stayed full. The minimum reserve dipped to 2.33 days. All six cargo comparisons were clear. The 78,261,862-byte checkpoint has 106,339 events and 412 frames. See `.tools/lane/long.json`. Continue with `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/lane/long/day-004118.json --until-day 24001 --checkpoint .tools/later --checkpoint-every 120 --audit-checkpoints --output .tools/later.json`.

## 0.11.51 · Naval escorts

M7.2 and Living World maritime trade. A controlled seed 42 island shipment tests ownership, rejected orders, manual release, automatic assignment, close interception and return fire, an out-of-range guard, sinking, changed allegiance and protected delivery with a mid-voyage reload. Debug and exported Windows smoke passed. The exported `--render-check --harbour --escort` verified the actual controls in `.tools/convoy/orders.png` at 1280×720. Exercise naturally produced escorts next. Endurance continues on the earlier build from day 3,758.

## 0.11.50 · Keep delayed harvests moving

Administration and endurance follow-up. The day 3,398 save reproduced a 16-tick loop beside Town Hall 25. Short sidesteps alone failed. Carrier 13,435 now reaches site 5,968 with the original 6.192 food after 171 ticks. At days 3,458, 3,518 and 3,578 the original run still had the carrier at the same spot. All three revised audits had zero repeated cargo positions. Across 180 days, 6,452 residents became 6,506 with 838 births, 784 old-age deaths, full meals and a minimum 14.03 days of reserves. Compare `.tools/lane/continuation.json` with the first 180 days under `.tools/atlas-dates`. The interrupted delivery fixture protects six exceptions and matches reloads. Six Release suites, both soaks, both daily save comparisons, Debug and Windows smoke passed. The main campaign continues separately from day 3,758 using the preceding command.

## 0.11.49 · Campaign comparisons and dated maps

M9.2. All six suites, both daily save comparisons and both Godot smoke runs passed, including the two-country comparison, restricted exports and map jump. Captures in `.tools/ledger/{statistics,atlas}.png` at 1280×720. In `.tools/ledger/seek.json` the 376-frame campaign matched daily loads through day 3,760. Twelve seek, decode and byte comparisons per sampled date averaged 0.0172, 0.0156 and 0.0140 ms on days 1, 1,881 and 3,751 respectively. This measures core lookup and verification, excluding rendering.

M9.3. The last continuous checkpoint is `.tools/atlas-dates/continuation/day-003758.json`. Across 360 more days all 20 nations reported full meals each day. There were 1,038 births and 964 deaths by age. At day 3,758 the save included 6,526 people, 98,874 events and 73,282,623 bytes. The first three checkpoints followed 13,435 repeating a 16-tick step-back cycle. The carrier moved on by day 3,638. Retest congestion from `.tools/receiving/continuation/day-003398.json`. Continue endurance with `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/atlas-dates/continuation/day-003758.json --until-day 24001 --checkpoint .tools/later --checkpoint-every 120 --audit-checkpoints --output .tools/later.json`.

## 0.11.48 · Campaign atlas bookmarks

M9.2 and M9.3. Foundation checks exercised campaign isolation, reopening and backup recovery. The UI smoke test reopened the panel and removed the bookmark. Six Release suites, Standard and Huge daily reload comparisons, Debug smoke and the Windows export smoke passed.

The Huge 20-nation campaign reached day 3,398 (3,397 of 24,000 elapsed days). Across 180 more days every daily meal report was full, with 1,521 births and 1,502 old-age deaths. The last checkpoint has 6,452 residents, 92,918 events, 340 atlas frames and 68,639,534 bytes. Six audited reloads had no pending replans. Two successive reports flagged different carriers. Citizen 13,585 unloaded by day 3,398. Follow 13,435 near the approach to store 182 on the next leg. See `.tools/receiving/later.json`. Resume with `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/receiving/continuation/day-003398.json --until-day 24001 --checkpoint .tools/later --checkpoint-every 120 --audit-checkpoints --output .tools/later.json`.

## 0.11.47 · Unload at full depots

Administration and M9 follow-up. A matched replay from .tools/mediation/ochre/day-003098.json compared 120 days before and after receiving changes. The old and new audit counts for repeated position, cargo and quantity were 866 → 1 on day 3,158, 827 → 4 on day 3,188 and 904 → 1 on day 3,218. Matching all four sample dates fell from 644 people to zero. At day 3,218 the number carrying goods fell from 1,557 to 84 and retirees with loads from 282 to 5. The revised run held 3,918 units across 126 receiving sites. Each branch recorded 1,217 deaths from age. Births changed from 1,213 to 1,192. All four census points had full meal coverage. The smallest final reserve changed from 14.14 to 4.05 days. This is an intentional behaviour change. See .tools/endurance-audit/continuation.json and .tools/receiving/continuation.json. The later campaign continues from .tools/receiving/continuation/day-003218.json. The administration fixture checks the retiring carrier, manual order, partial admission, detached snapshot and reload. All Release suites, both freight soaks, daily seed 42 Standard and Huge seed 2412 comparisons, Debug and Windows smoke passed.

## 0.11.46 · Long campaign checkpoint checks

M9.3. --until-day validates the calendar against the warm-up and rejects conflicting --days. The all-AI Standard seed 42 local, seasons, communities, currency, diplomacy and fog run matched its daily loads and its day 11 restart byte for byte at day 31. Checked ten saves apiece over 100 days at Briar Crossing, seed 19 with open hostility, and seed 58 with local inventories on Archipelago. Reports in .tools/endurance-audit. The day 3,038 Ochre Hills branch had full meals on every day through 3,098. Three seven-lot grain contracts were active on day 3,058. Workers recovered from 55 to 75 and reserves reached 3.6 days.

The next 120 days reached day 3,218 with 6,454 residents. All 1,217 deaths were attributed to age. The four audited saves had full meals, zero pending replans and float time resolution of 0.00390625 seconds. The last has 85,075 historical events, 322 atlas frames and 64,232,845 bytes. At day 3,218, 904 people matched the previous cargo sample. 644 matched across four samples. Investigate full stores and retirees using .tools/endurance-audit/continuation and the earlier .tools/mediation/ochre/day-003098.json. Resume endurance with `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/endurance-audit/continuation/day-003218.json --until-day 24001 --checkpoint .tools/later --checkpoint-every 120 --audit-checkpoints --output .tools/later.json`.

## 0.11.45 · Neutral peace talks

Living World E5. The --living-world seed 42 cases check conflict eligibility, duplicate motions, independent consent, refusal, expiry, withdrawal, AI sponsorship and war weariness. Saving one tick before the council session yields the same result. Godot smoke selects a war via the actual controls, checks sponsor restrictions and opens talks for a non-member. Reviewed the staged --render-check --mediation-demo at 1280×720 in .tools/mediation/status.png. Release suites, both soaks, daily save comparisons on Standard and Huge, Debug and Windows smoke passed.

The cumulative endurance run on 28bcb3e reached day 3,038, or 3,037 elapsed days. Latest 300 days had 633 births and 642 old age deaths. All 20 sovereign populations remained present, 6,468 residents and full meal service on the last day. The smallest reserve fell to 2.60 days. Check that shortage next. The 59,386,707-byte schema 24 checkpoint and 304 atlas samples are documented in .tools/rail-diversions/continuation.json. Resume with `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/rail-diversions/continuation/day-003038.json --days 20963 --checkpoint .tools/later --checkpoint-every 120 --output .tools/later.json`. The full 1,000-year goal is still open.

## 0.11.44 · Rail diversions and returned freight

M8.2 and Living World F3. The three-station diversion fixture uses two reverse links, damaged direct track, explicit closures, a coach, a second locomotive, an in-flight repair, a full depot branch and a mid-trip save. The trip uses the full fuel cost and both reservations. Excess steel comes back once without throughput credit. The staged 1280×720 panel in .tools/rail-diversions/status.png shows the 43 m bypass, 2 fuel and repair bill. Run --render-check --rail --coach --coach-panel --rail-diversion. Six Release suites, both freight soaks, 30-day Standard and 10-day Huge daily reloads, six Frontier replays, Debug and Windows smoke passed. Longer diversions and international rerouting remain unverified.

Repeated 30 unmodified five-worker starts for 100 days per run. Use --campaign --all-ai --size Standard --nations 3 --days 100 --all-ticks --seed N for each of 2, 19, 42, 58 and 2412, combining --diplomacy, --reconnaissance and --local-stores as listed. The last group also adds --geography Archipelago. Reports in .tools/rail-diversions/matrix. No starvation in any run. The three final losses in open hostilities were combat on seed 19 day 99 and seed 42 days 85 and 86. Without diplomacy, fighting does not create formal war records.

| World | Nations with residents | Formal wars | Combat and tower deaths |
| --- | ---: | ---: | ---: |
| Open hostilities | 12/15 | — | 361 |
| Reconnaissance | 15/15 | — | 323 |
| Diplomacy | 15/15 | 6 | 0 |
| Both | 15/15 | 2 | 0 |
| Both and local stores | 15/15 | 0 | 0 |
| Both and local stores on islands | 15/15 | 1 | 10 |

Endurance on b89f5a1 resumed the schema 24 national-inventory game at day 2,138. The 360-day run and its 240-day continuation reached day 2,738. All 20 had full meal coverage at both endpoints, with 6,477 residents in the latest census. All 1,736 deaths over the 600 days were old age. The final save was 55,618,595 bytes, with 71,482 events and 274 atlas frames. Three average decode samples for days 1, 1371 and 2731 were 0.028, 0.022 and 0.021 ms. Reports in .tools/step-grid/continuation.json and continuation2.json. Timings overlap other checks. This is 2,737 of 24,000 elapsed days. Resume from the local checkpoint with `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/step-grid/continuation/day-002738.json --days 21263 --checkpoint .tools/later --checkpoint-every 120 --output .tools/later.json`. The remaining duration and sustained extreme populations are open.

## 0.11.43 · Industrial freight planning

M8.2 and Living World economic follow-up. The seed 42 controlled start in --late-campaign supplies 28 citizens per nation, two stations, steel, a toolworks and the relevant technologies. No scripted track, train or freight order. Without fuel the AI made tools using worker delivery. With fuel it paid for a line and an engine, dispatched steel, unloaded it, staffed delivery from the destination to the plant, produced another batch after delivery, restored damaged track with local steel and continued byte-identically from a mid-trip save. In the original attempt 61 steel reached the platform and the factory starved because all 28 hands had jobs. Spare hands now cover this. The fixture starts with the two stations. Funding new stations from an ordinary five-person start remains unverified. Release suites, both administration soaks, 30-day Standard and 10-day Huge daily comparisons, Debug and Windows smoke passed. Inspected .tools/rail-investment/status.png at 1280×720.

## 0.11.42 · Movement through crowded towns

Administration P2–P4 follow-up. The 1,600-person crossing test compares each step with a full scan. The terrain test checks 52,992 locations across all geographies on Standard and Huge. The five mature and four synthetic checkpoints matched b08a9e7 byte for byte. The first Windows trial series revealed an exception in the field company panel when a selected soldier demobilised. The corrected build prunes the stale selection before rendering. Release suites, both 20-nation freight soaks, 30-day Standard and 10-day Huge daily reloads, Debug smoke and Windows smoke passed. See PERFORMANCE.md for timings, including the slower mature headless p95.

## 0.11.41 · Briar Crossing

Living World F2. Select the new Crossing role for the established-town variant. Run dotnet run --project Tests/SimulationChecks.csproj -c Release -- --frontier-replay .tools/crossing-repeat to write the six ledgers and terminal saves. For a hands-off run use --campaign --frontier-scenario --crossing --all-ai --days 100. Add --negotiated to open with the iron offer. The original Ironwood role still uses the smaller migrating household.

Testing used the same opening apart from the iron offer, with two AI neighbours and recorded orders for the human government. In every branch a petition emerged on day 28. Relief funded both petitions and ordered two farms. The vote path relieved the capital, ordered one local farm, ordered a second after the day 31 drought warning and recognised the vote on day 36. The one-farm path omitted the forecast order. No labour, governor, loyalty, recognition, war outcome or shipment was injected into a running campaign.

| Opening | Response | Nations at day 49 | Wars through day 49 | Residents at day 49 | Residents at day 101 |
| --- | --- | ---: | ---: | ---: | ---: |
| Dispute | Relief | 3 | 2 | 139 | 172 |
| Dispute | Vote | 4 | 2 | 141 | 165 |
| Dispute | One farm | 4 | 2 | 141 | 206 |
| Iron offer | Relief | 3 | 0 | 139 | 174 |
| Iron offer | Vote | 4 | 0 | 144 | 226 |
| Iron offer | One farm | 4 | 0 | 143 | 242 |

The iron agreement delivered 21 units by day 10 and 27 by day 28 at 7 gold for 3 iron. The dispute suspended mine access on day 9, reopened it on day 10 and led to another occupation from day 39. Ironwood still made 28 steel by day 10 in both branches using starting stock and staffed plants. There was no iron purchase price to report in the dispute. Local employment rose from 5 to 15 in the relief branches. Employment, payroll, coverage, hunger, health, trade, production and political measures are recorded daily.

In the original one-farm dispute all 80 residents died on day 38. The separating government now accounts for shared shortages and solicits outside suppliers at recognition. Two paid contracts delivered 360 food. All six revised paths reached day 101 with full meal service and no deaths. This is a controlled campaign. The separate 100 and 365 day AI matrices measure unprompted behaviour. The 48-day replay comparisons are in .tools/briar/final-cases, continuations in .tools/briar/recovery (one-farm was originally named unaided). The 1280×720 views in .tools/briar/final-menu.png and town.png show the menu and an elapsed petition with no interventions.

## 0.11.40 · Domestic passenger rail

All six Release checks, both administration soak variants, the daily Standard and Huge comparisons, Debug and the exported Windows smoke passed. The tested executable is .tools/rail-coaches/SOVEREIGN.exe.

M8.2. Covered real cost, ownership, duplicate selection, cargo, retaining a station crew, auto-boarding a migrant, passenger-only fuel, private population maps, a cancelled departure, closing during travel, a lost platform and casualty, and a mid-trip reload with onward walking and retained company membership. Inspected .tools/rail-coaches/rail.png and aligned.png at 1280×720. The first capture showed an orientation problem when paused, fixed by sampling the track directly.

The db2d7b4 campaign continued from day 2,018 through 2,138. All 20 nations served full meals at the endpoint, 6,496 residents survived, 220 births occurred and all 170 deaths were from old age. Nineteen power stations completed a paid cycle. History reached 60,449 entries. Median 9.444 ms, p95 18.281 ms over 2,688 samples with other processes running. Continue with --campaign --resume .tools/power-grid/continuation/day-002138.json --days 21863 --checkpoint .tools/continued --checkpoint-every 120 --output .tools/continued.json. The next tasks are a connected playable political branch, rerouting, industrial rail failure and recovery, sustained sieges and extreme-scale work.

## 0.11.39 · Electricity and the factory district

M8.1. Added electricity, industrial placement, service dispatch, staffed production, damage, loss of power and resumption tests. In both inventory modes, overlapping stations used one lot for one customer. A mid-cycle reload matched the uninterrupted run. All Release suites, transfer and ordinary administration soaks and Standard and Huge save comparisons passed. Debug and exported Windows smoke passed. Inspected .tools/power-grid/final.png.

The 0.11.38 endurance replay reached day 2,018 with all 20 nations, 6,447 residents, 58,439 reports, full meals and no starvation or pollution deaths over 240 days. Its p95 of 63.416 ms includes concurrent build contention. An old record for citizen 5178 still had a provisional unpaid upkeep cause despite positive health. Correcting that single field on day 1,978 and replaying 40 days on the original binary changed only History and CitizenArchive. The soldier died of old age on day 2,013. All 1,438 deaths in that period were age-related. Original and corrected checkpoints are in .tools/air-quality/beyond and .tools/power-grid/clean.

The updated 40-day branch started at the same day 1,978 save. All 20 AIs researched Electricity. Nineteen started construction, eighteen completed a plant and ran at least one paid cycle. The army record now reports old age on the same day. All 156 deaths were from age. The population reached 6,446. Resume with --campaign --resume .tools/power-grid/ai/day-002018.json --days 21983 --checkpoint .tools/continued --checkpoint-every 120 --output .tools/continued.json. 24,000 elapsed days remain an unverified target. Finish passenger and military transport, railway failure recovery and the connected political scenario.

## 0.11.38 · Industrial air and factory controls

M8.1 and Living World economic stability. In .tools/air-quality, replayed .tools/grain-validation/beyond/day-001748.json for 30 days from the same 6,368 residents. The control ran 4265d7f, the comparison includes Chronicle and filter changes. These concurrent runs measure campaign outcomes. They do not establish a performance improvement.

| Build | Pollution deaths | Other deaths | New batches | Closures | Filters fitted | Final residents |
| --- | --- | --- | --- | --- | --- | --- |
| Control | 4 | 282 | 524 | 47 | 0 | 6,378 |
| Updated | 0 | 281 | 664 | 15 | 10 | 6,383 |

Both ended with at least 99% meals served in every nation. Checked operator ownership, preflight with insufficient stock, cost in both inventory modes, paused saves, filtered smoke inputs, identical fuel output and emission reduction. The synthetic completion test initially skipped route invalidation. Replicating the real completion step fixed the test. Inspected the Industry panel at 1280×720 and ran the Godot smoke.

Separately, 4265d7f finished a new Huge 20-nation seed 2412 start with diplomacy and five residents per nation. After 730 elapsed days, all 20 survived, all served full meals, population reached 5,852, 50 died in combat, 27 of age and one from pollution. Zero starvation deaths across 81,760 ticks. Median 5.430 ms and p95 11.645 ms across 16,352 samples during other workloads. Checkpoint .tools/coast-recovery/endurance/day-000731.json. The established campaign continues separately from .tools/air-quality/after/day-001778.json.

## 0.11.37 · Chronicle context

Living World history and milestone 9. Verified both parties can read linked diplomatic reports while an uninvolved third nation cannot. Checked food recovery over reload and sparse sales. Inspected the Frontier declaration with six links at 1280×720. Debug smoke and Release suites passed including two administration soaks, daily reload comparisons at 30 days Standard and 10 days Huge with 5,004 starting residents.

Extended 4265d7f with diplomacy and reconnaissance on Standard, three nations with five residents each, seeds 2, 19, 42, 58, 2412. After 365 days each (40,880 ticks) all 15 nations survived with full meal service, no deaths and populations of 590, 594, 557, 588 and 589. Two wars ended in white peace, 113 nonaggression agreements and seven grain deals were concluded. Long-running contested borders still need testing. Reports are in .tools/coast-recovery/year-*.json.

## 0.11.36 · Field rations and safe routes home

Q3, P3 and F3. Setup for the 100-day matrix below was Standard, three autonomous nations starting with five citizens each, seeds 2, 19, 42, 58 and 2412 in that order. Each run used 11,200 ticks, .NET 8.0.15 Release on the same 20-thread Windows host. These are gameplay checks with concurrent workloads. Reports and terminal saves are in .tools/coast-recovery.

| Modes | End populations | Nations alive of 15 | Outcome |
| --- | --- | --- | --- |
| Open hostility | 77, 49, 48, 64, 72 | 12 | 361 military deaths, including tower fire |
| Reconnaissance | 79, 82, 60, 99, 62 | 15 | 323 military deaths |
| Diplomacy | 145, 148, 148, 147, 149 | 15 | Six wars and six white peace treaties, no deaths |
| Diplomacy and reconnaissance | 147, 148, 147, 148, 149 | 15 | Two wars and two white peace treaties, no deaths |
| Both with local stores | 112, 141, 118, 126, 124 | 15 | Zero deaths. The same seeds had 57 deaths from hunger before this patch |
| Both with local stores on Archipelago | 126, 125, 126, 105, 144 | 15 | 277 voyage events and ten combat deaths. Seed 2 declared over an iron mine on day 78 |

The isolated guard and rounding fixtures, player orders, a seeded terrain obstruction, saved return, full Release suites, both freight soaks, Standard and Huge daily comparisons, Debug and exported Windows smoke passed. The saved seed 19 scout from day 83 regained full health and rations and lived through day 95 with daily reloads. An island reproduction from day 92 also passed nine days of comparisons. The 365-day results belong in the next follow-up.

The separate 20-nation Huge endurance game on db45b2c ran 23,520 ticks from day 1,568 through day 1,778. Population rose from 6,263 to 6,377 with 2,089 births, 1,962 old-age deaths and 13 industrial pollution deaths. All 20 nations had full meals at the endpoint. 4,704 samples gave a 10.591 ms median and 64.929 ms p95 under concurrent loads. Managed peak 486 MB. The 41,480,130-byte save held 50,344 events and 178 atlas frames. Three sampled map decode means were 0.269, 0.020 and 0.019 ms. This is 74 years and one day elapsed. Resume with --campaign --resume .tools/grain-validation/beyond/day-001778.json --days 22223 --checkpoint .tools/from1778 --checkpoint-every 30 --output .tools/from1778.json. Keep the baseline and test the latest build on a copy. Next add observer-safe Chronicle context and investigate civilian industrial exposure.

## 0.11.35 · Civic skylines and working chimneys

M2.3–M2.5 and F. Captured the five levels and all seven themes with the same camera per comparison. Staged 1440×900 renders under .tools/architecture include review-grades.png, review-themes.png, final-workshops.png and final-chimneys.png. The first pass exposed hidden civic columns, flag overlap, indistinct factories, trees crossing walls and a misplaced window. Inspected corrected models. Debug and Windows smoke passed, then the last tower and roof material refinements passed a new Debug build and render. Repeat export with the next simulation patch.

On db45b2c all 105 days matched daily reloads from day 1,463 through day 1,568, population 6,266 → 6,263, 532 births, 535 old-age deaths and no deaths from hunger. Continue .tools/grain-validation/beyond from the new .tools/grain-validation/fixed/day-001568.json. The 100-day Standard matrix identified isolated troops with empty packs despite domestic grain. The local-store Archipelago seed 2412 reported -0.0000019073486 stone on day 93. Address both in the next update.

## 0.11.34 · Immediate staffing and capacity updates

P4 and F. The longer comparison on ab06bae diverged on day 1,472 at tick 164757. The last worker at mill 5453 retired but worker 3533 still got 6.454025 food on farm 1619 instead of 5.5638146. Compare .tools/grain-validation/d1463/continuous-164757.json and reloaded-164757.json. A controlled miller test now exercises the exact first post-retirement crop collection, including the 16% difference with a staffed mill. The replay of the original case passed day 1,478 with matching daily snapshots. Continue checking .tools/grain-validation/fixed.log through day 1,568, then use the new checkpoint in fixed for all further long runs. The Release suites, both soaks, 30-day Standard and 10-day Huge reload comparisons, Debug, Godot and Windows smoke passed. Next inspect civic and industry comparisons.

## 0.11.33 · Emergency grain purchases

B4, F and trade. On the depleted day 1,523 branch, Ochre Hills lost 264 people to hunger over 30 days without the change and three during the first three days with it. It reached full meals and 539 food in reserve. The earlier-start development replay from 1,463 through 1,568 (.tools/buy-grain/d1463) recorded 530 births and 535 deaths from age, zero starvation deaths and full meals for all 20 nations at the endpoint. This is one seed and does not rule out other famines. The Release default and focused checks, both freight soaks, daily seed 42 and Huge 5k comparisons, Debug and Windows smoke passed. A control without a sale isolates treaty income from the day's payroll. Checked the Embassy at 1280×720 in .tools/architecture/offer.png.

Continue the matched 105-day comparison in .tools/grain-validation/d1463 and inspect mortality through day 1,778 in .tools/grain-validation/beyond. To resume directly from the development replay use --campaign --resume .tools/buy-grain/d1463/day-001568.json --days 22433 --checkpoint .tools/from1568 --checkpoint-every 30 --output .tools/from1568.json. Next improve the visual distinction between civic upgrades and architectural styles at ports and factories.

## 0.11.32 · Relieving crowded harvest routes

B4, P3 and F. Huge 2412 reached day 1,523 on 41cdc3d with 144 deaths from age and 298 starvation deaths concentrated in Ashwood. Preserve .tools/service-budget/thru1523/day-001523.json as the failing case. From the day 1,463 checkpoint the short-step experiment served 76% of Ashwood meals on day 1,511. The full response in .tools/harvest-pay/famine reached 1,523 with 6,256 residents, 145 deaths from age and zero starvation deaths in the 60-day replay. Ashwood served all meals with 122 food remaining. Ochre Hills served only 54%. Investigate its ageing workforce before treating this as resolved. Preserve both branches. The new packed-ring fixture verifies 0.45 m separation and deterministic continuation with cargo. Release default and all focused suites, both freight soaks, 30-day seed 42 and Huge 5k daily comparisons, Debug and headless smoke passed. Next check .tools/harvest-pay/ochre.json and .tools/harvest-pay/d1433.json.

## 0.11.31 · Worker salvage and site history

M2.3. Three workers delivered a combined 12 wood and 7 stone from a destroyed civic office in both national and local inventory modes. Covered foreign orders, save in transit, interrupted restoration, cancellation, repeated attempts and depot reconciliation. Release default and all focused suites, both freight soaks, seed 42 and Huge reload comparisons, Debug, headless, Windows export and Windows smoke passed. Inspected .tools/salvage/ruins.png and site-history.png at 1280×720. Next capture the upgrade levels and extend cultural details to ports and factories.

## 0.11.30 · Paying the standing army

B, F and M3.3. Compared e458673 and the new budget for 36 days from .tools/districts-run/longrun/day-001217.json. On the control there were 28 enlistments, 29 demobilisations, two unpaid deaths and two deaths from age. On the new branch there were 13 enlistments, 11 demobilisations, zero unpaid deaths and two deaths from age. Both affected nations grew from two to six markets with 20 and 25 soldiers respectively. Population 5,926 vs 5,942 at day 1,253. See .tools/town-payroll/risk.json and .tools/service-budget/risk.json. These are paired gameplay outcomes, not a speed benchmark. Default, foundations, administration, late campaign, Living World, both soaks, both reload comparisons, Debug and Godot smoke passed. The focused check covers actual wages and unit costs, garrison release, retained rations, human control, nearby threats and reload.

Continuation from day 1,367. The 36-day --compare run ended on day 1,403 with 6,204 people, 63 births, two deaths from age and all nations at full meal coverage. Copper Strand fell to one guard on day 1,379 before recovering. On day 1,403 both affected nations had 17 soldiers and six markets. Their treasuries held roughly 4,217 and 1,876 gold. Continue using --campaign --resume .tools/service-budget/recovery/day-001403.json --days 22598 --checkpoint .tools/from1403 --checkpoint-every 30 --output .tools/from1403.json. Still verify defence during recovery in unscripted wars and inspect multi-seed behaviour.

## 0.11.29 · Town accounts and governor succession

M2.2. Controlled tests covered a farm-to-market employment shift across the cooldown, governor replacement on enlistment, full and unpaid payroll, and tax. A foreign station outside its capital catchment now has an explicit frontier settlement in the treaty fixture. Both ledgers credit three iron on arrival and zero on recall. A detached snapshot mutation leaves the live records untouched. Release default, administration, foundations, late campaign, Living World, both freight soaks and both daily comparisons passed. Debug and headless smoke passed. Windows export and smoke passed. The inspected 1280×720 town report is .tools/town-payroll/town2.png. Next implement finite worker salvage and exercise both inventory modes.

Long campaign on 893ed96, Huge seed 2412. Day 1,007 → 1,127, population 5,033 → 5,565, 536 births, four deaths. Median 7.072 ms and p95 14.388 ms on a sample of 2,688 of 13,440 ticks. Other tests ran concurrently. This is endurance evidence, separate from the matched performance runs.

A further 240 days on the same revision reached day 1,367 with 6,143 people and three new settlements. Six non-capitals remained inhabited and all 20 nations reported full meal coverage at the endpoint. Of 37 deaths, 26 were from age and 11 from unpaid military upkeep. Median 9.333 ms and p95 33.496 ms across 5,376 samples while builds and tests ran. Investigate the unpaid deaths using earlier 30-day checkpoints. To continue the 1,000-year goal use --campaign --resume .tools/districts-run/longrun/day-001367.json --days 22634 --checkpoint .tools/from1367 --checkpoint-every 30 --output .tools/from1367.json.

## 0.11.28 · Commuter districts

M2.1. The new Release fixture uses a controlled 25 + 5 population. The strike and owner override each prevented integration, and a save just before each transition matched uninterrupted execution. Names, homes, household IDs, positions, savings and national stock were conserved. Default, administration, foundations, late campaign, Living World, both soaks and both daily comparison runs passed. The Huge test grew from 5,004 to 5,094. Debug build, headless smoke, Windows export and Windows smoke passed. The long seed 2412 run from day 1,007 is separate from the controlled fixture. Next cover town payroll, freight, specialisation and governor replacement.

## 0.11.27 · Formations, placement and recovery

M1.1–M1.4. Tested successive gates with a mid-march reload, a narrow street, incoming fire and an occupied work slot. The Release default, administration, foundation, late campaign and Living World suites, both freight soaks, a 30-day seed 42 comparison and the 10-day Huge 5k comparison passed. Debug, Godot smoke, Windows export, corrupted primary and backup recovery checks and interrupted or underfunded road and wall drags passed. Windows captures of the 20-seat designer and Huge political map are in .tools/march-after-leagues/roster-*. Initial 1280×720 inspection exposed an offscreen final tab. After scrolling it into view all eight captures succeeded at 1280×720, 1440×900, 1920×1061 and 2560×1061. The desktop limited requested 1080 heights. Next exercise commuter-driven settlement changes under M2.1.

## 0.11.26 · Freight corridors and council sessions

E5 and F3. Release --living-world, Debug build and headless smoke passed. Covered one-use membership, chair succession, separate commercial acceptance without military access, withdrawal during a pending vote, sanctions and relief. The full 82ac541 default and focused suites passed, including both freight soaks and the 5,004-resident comparison. Windows repeated the full matched benchmark on that revision. See PERFORMANCE.md for the 71.95 and 67.45 FPS medians and frame spikes. Next verify successive gates and narrow streets under M1.1. Larger requirements still open include the multi-seed political evidence, more comprehensive event links, sustained strategic wars, the integrated player campaign and 24,000 elapsed days.

## 0.11.25 · Depot diversions and historic sites

B4, C, E4 and F3. Six days after the day 1,001 save, all 16 original overdue trips remained on the control branch. Nearest-alternative routing left 11. Rotating destinations left zero. The repeat with --compare matched daily through .tools/bays-d46d290/rotationCompare-save/day-001007.json. The single-world replay measured 672 ticks, median 6.91 ms, p95 29.62, and 5,000 → 5,033 residents. Next use --campaign --resume .tools/bays-d46d290/rotation-save/day-001007.json --days 22994 --checkpoint .tools/from1007 --checkpoint-every 30 --output .tools/from1007.json. Release Living World checks passed funded damage repair, ruin cancellation, direct placement, one restored claim across reload and transfer to a successor. Debug build, Godot headless, Windows export and graphical smoke passed. Next review organisation access and delegate privacy and repeat the mature graphics benchmark.

## 0.11.24 · Trade receipts and market prices

E1 and F3. Release tests passed changed exchange rates with cargo in transit, a second reload after payment, grain shortage, extra textile supply, monetary issuance at fixed stocks and a missing basket component. Debug build, Godot headless, Windows export and Windows smoke passed. Inspected both new panels at 1280×720 in .tools/accounts-8cf39ca. The capture showed five founding residents beside ten origins. Refreshed the opening census and reran the Living World suite.

Endurance at 4628141 from day 881 through 1001. Population 4,401 → 5,000 across 20 sovereign nations, 613 births and 14 deaths from age. All 2,040 sampled meal reports were full. Campaign schema 24, tick 112,000, 101 atlas frames, 24,008 events and 23,903,068 bytes. Median 10.303 ms, p95 47.852 ms over 13,440 ticks while other checks ran. Zero capped waits, but 16 harvest shifts in nations 17 and 19 were more than four days overdue. Next compare alternate delivery routes from .tools/passages-test/through1001/day-001001.json. For the 1,000-year goal use --campaign --resume .tools/passages-test/through1001/day-001001.json --days 23000 --checkpoint .tools/from1001 --checkpoint-every 30 --output .tools/from1001.json.

## 0.11.23 · Meeting houses and shared languages

D3. Release Living World checks passed the empty venue, foreign order denial, learning vs open forum, dual identity, all four speaker groups, food conservation and continuation cases. Debug build and headless smoke passed. At 4628141 the default, foundations, late campaign, administration, both mixed logistics soaks and Living World passed. Seed 42 with diplomacy, fog and local stores matched 30 daily reloads. Huge 5,004 residents matched ten days after two days of warmup. The six-day congested save also matched through day 881. Continue with `--campaign --resume .tools/passages-test/shoulder-save/day-000881.json --days 23120 --checkpoint .tools/resume881 --checkpoint-every 30 --output .tools/resume881.json`. Check longer-term integration, shortages, regional loyalties and fiscal flows.

## 0.11.22 · Crowded crossings and the frontier mine

Day 875 seed 2412 Huge, six days at 112 ticks per day. The same save on 9a50a63 and this change produced 62.9% → 100% average meal coverage in Gullhaven. End reserves rose from 0 to 2.36 days, capped waits fell from 113 to 0 and pre-day-875 harvest shifts still outstanding fell from 15 to 0. The intermediate one-step retreat still left six overdue shifts. Movement outcomes intentionally change. No schema change.

The two staged `--campaign --frontier-scenario --all-ai --days 24 --compare` runs with and without `--negotiated` both reloaded successfully. Day 25 checkpoints in `.tools/passages-test` show 21 vs 0 iron for Gullhaven, 13/17 vs 10/13 employed residents, loyalty 78.3 vs 75.3 and loan principal 0 vs 20. The national inventory mode has no observed retail basket. The dispute included a day 4 demand, day 5 refusal, day 8 war, day 12 occupation and day 13 mine reopening and white peace. Both retained Briar Crossing. The separate staged independence capture is not evidence of a natural split.

## 0.11.21 · Weather preparation and local intelligence

Release Living World checks, Debug build and headless smoke passed. Exported Windows and inspected eight captures under `.tools/forecast-91234e3` including 1280×720 and 2560×1061. Coverage includes staffed counterintelligence, contradictory observations, weather preparation and evacuation reloads. Seed 2412 continued from day 755 to 875 with 20 sovereign nations, 4,386 residents and no starvation deaths. One district had a serious backlog. From `.tools/harvest-3241904/through875/day-000875.json` reproduce with `--campaign --resume <save> --days 6 --all-ticks --profile`. Gullhaven averaged 62.9% meals with 15 overdue harvesters at the end. Next address crowd recovery and compare the same six days, then check the frontier scenario and outstanding acceptance runs.

## 0.11.20 · Food recovery in dense capitals

Living World B4 and C. Core/FoodSecurity, Nations, Model and Construction plus Tests/LivingWorldChecks. Release --living-world passed reserve recovery, direct orders and saved shifts. A six-day daily reload from day 731 also passed. From .tools/living-f26eba5/huge730-saves/day-000731.json, repeat --campaign --resume with --days 24 --all-ticks --profile. Control at 3241904, construction-only and the full change respectively recorded 144, 136 and 8 country-days under 99.9% meal coverage out of 480. Mean coverage rose from 94.31% to 99.70%. At day 755 the six initially hungry nations averaged 3.31 reserve days versus 0.04 in the control. All 20 reported full meals. Births increased from 7 to 35. Median ticks 5.60 → 5.94 ms, p95 17.33 → 15.23 ms over 2,688 ticks. Preserve this branch with --campaign --resume .tools/harvest-3241904/shifts-saves/day-000755.json --days 23246 --checkpoint .tools/harvest-endurance --checkpoint-every 30 --output .tools/harvest-endurance.json. Verify longer trends, local stores and other seeds. Next implement regional weather preparation and reconcile conflicting field reports.

## 0.11.19 · Treaty trains

Living World E1 and F3. Core/CommercialRail, Railways, CommercialFreight, Nations and StrategicDiplomacy, plus View/RailPanel. Release Tests/FoundationChecks --late-campaign passed real track construction, rejection without terms, the shared signal test, material restrictions, round-trip fuel, in-flight reload, one 3-iron delivery for 4 gold and a separate revoked shipment returning unpaid. Full default, --foundations, --living-world and --administration also passed. AI investment and relief by rail still need longer natural scenarios.

Endurance at fc0cf97 with --seed 2412 --size Huge --nations 20 --days 730 --all-ai --diplomacy --all-ticks --profile --checkpoint-every 30. All 20 remained sovereign, with 4,249 total residents, seven mine wars concluded, 46 combat deaths, 28 from age and five from pollution. No recorded starvation death. Six nations fell below full meal coverage on day 731. Address dense capitals and measure recovery from .tools/living-f26eba5/huge730-saves/day-000731.json. Schema 24, 81,760 ticks, 74 atlas frames, 17,981 events, 18,905,436 bytes. Median 4.82 ms, p95 9.71, p99 30.37, worst day boundary 76.76, 1,314 peak stale routes and zero at finish. This endurance run overlapped development checks and is unsuitable as an isolated throughput baseline. To continue this branch, use --campaign --resume .tools/living-f26eba5/huge730-saves/day-000731.json --days 23270 --checkpoint .tools/living-next --checkpoint-every 30 --output .tools/living-next.json.

## 0.11.18 · Leadership ballots and revolutions

Living World D1 and E5. Core/PoliticalTransitions, LabourDisputes, Settlements, RegionalMovements, InternationalOrganisations and View/SettlementDirectory now handle leadership ballots, government change and withdrawn sponsors. Tests/LivingWorldChecks passed four branches of a staged capital strike including reload before the decision, plus a 20 → 21 → reunification → 22 historical ID sequence with a closed line, train load, crew, passenger, hold and league motion. Release --living-world and Godot headless --smoke passed. The transport test stages the assets and checks ownership. Natural coups, repeated organic breakaways and historical government rendering still need observation. Next extend trade to physical rail delivery and check cancelled transfers.

## 0.11.17 · Naval diplomacy and blockades

Living World B and C resumed after the Administration pass. Verified the catalog still has 36 governments, 80 traits and seven architectural themes. Core/BlockadePlans, StrategicDiplomacy, CommercialVoyages, Diplomacy, LimitedConflicts, Doctrines, Fleets, OverseasSettlements, Data/balance.json, View/Embassy and FleetPanel cover the expedition and feedback. Tests/LivingWorldChecks --living-world reproduced the land-only refusal, then passed the armed, unarmed, damaged and deadline reload branches. The mine and crew in this fixture were staged. Godot --headless -- --smoke passed. See PERFORMANCE.md for the final matched Windows measurements.

Release simulation with --seed 42 --size Standard --nations 3 --all-ai --diplomacy --all-ticks --profile, under .tools/living-f26eba5. With --days 100 --geography Archipelago --local-stores --reconnaissance, 11,200 ticks took 3.91 s, median 0.200 ms, p95 0.858 ms, 15 → 108 citizens, three scouts and no wars. With --days 365, 40,880 ticks took 14.77 s, median 0.288 ms, p95 0.808 ms. All three nations remained fed with 203, 133 and 192 residents. Crimson March independently declared a mine war on day 51, held the site for two days and made peace on day 55. No spontaneous blockade confirmed. Next exercise political settlements, a rail and ship split, and the Huge replay.

## 0.11.16 · Shared routes and treaty transfers

Q1–Q6 and P1–P6 have working implementations. Core/Navigation, Footprints and Fortifications passed --route-study and five identical saved continuations. Core/RegionalMovements and Tests/AdministrationChecks passed both --administration-soak variants. With the border hamlet's four beds filled, 514 people finished 12 days with 115.45 freight and 42 ration delivery ticks. The earlier eight-bed fixture allowed the hauler to change citizenship. Release default, --foundations, --late-campaign, --living-world, --administration, seed 42 and 5,000-person daily reloads, Godot headless --smoke, Windows export and 1280 × 720 --housing-check passed. Tests/CampaignRunner and View/FrameBenchmark report reuse. PERFORMANCE.md covers route alternatives, simulation isolation and population scaling. Remaining limits include 50,000-person speed, worst-frame stalls, new search bursts outside the stale queue, device coverage and abrupt power loss. Resume Living World B with maritime operations and trade alternatives.

## 0.11.15 · Large settlements and fairer travel

P3 and P4 indexing matched all five pre-change checkpoints byte for byte. The new route scheduler intentionally changes congested scenarios. The day 1,152 mature checkpoint still matched. The Windows export passed all 24 housing combinations, four enlarged 30-company roster and report checks, and five presets at 30/120 FPS caps against an unrendered reference. Measured window sizes were 1280 × 720, 1440 × 900, 1920 × 1061 and 2560 × 1061. Release default, --foundations, --late-campaign, --living-world, --administration, --administration-soak with and without --transfer, the 30-day seed 42 reload, the 5,000-person 10-day daily reload, headless and Windows --smoke passed. See PERFORMANCE.md. Remaining tests include the larger stress ladder, route alternatives and simulation thread experiment.

## 0.11.14 · Strategic map and save performance

Release --administration and --foundations passed for the save changes. Windows Release --smoke passed the preview rollback, mixer, campaign switch with coalesced writes, concurrent manual save and deletion. The pilot at requested 1920 × 1080 recorded 53.6 FPS and 3.99× with 787 batched buildings and 5,038 peak draw calls. The 1280 × 720 synthetic clash staged 20 companies, 200 selected troops, 480 strikes and 36 simulated pointer events. Run --frame-benchmark --benchmark-battle --benchmark-input --benchmark-selection --citizens=5000 --speed=1 --seconds=7. Pending P3 and P4 comparisons and the complete matched trials.

## 0.11.13 · Workforce and project controls

Release --administration passed occupied farm repairs, independent town policy, manual repairs under pause, dedicated builder protection and move → build → harvest → deliver → move across a save. Debug --verbose --headless -- --smoke passed the settlement picker and staffing screen. The smoke shutdown uses a wall clock to let the audio mixer release playback. Next measure renderer and save phases and verify performance and strategic settings.

## 0.11.12 · Administration acceptance

From 156d437, reproduced the Windows housing drag at 1280 × 720 in both inventory modes and all three HUD scales. Release --administration and Debug Godot --smoke passed after correcting the corner preview. Added checks for lost garrisons, embarked soldiers, succession, pending recruits and a loaded convoy losing access after treaty revocation and war. Next verify repairs, staffing, mixed orders and the overview, then run matched measurements from .tools/command-156d437. Living World and master milestones remain queued behind Administration.

## 0.11.11 · Military command and combat

Added 15 recorded responses for each military role, seven battle cues, a bounded combat timeline and detailed weapon, shield and standard poses. Reproduce the staged encounter with `--render-check --combat-detail`. Living World remains paused. Administration work continues below.

Debug build and Windows Release export succeeded. Windows mixer, combat, key conflict, display and all 24 HousingCheck combinations passed at measured window sizes 1280 × 720, 1440 × 900, 1920 × 1061 and 2560 × 1061. The 39f4975 Windows release and day 1,146 checkpoint are the matched baseline under `.tools/muster`. The day 1,152 result matched byte for byte. Three scripted trials per build and size reached median 54.99 and 55.03 FPS, up from 44.52 and 46.54. The script pauses while Housing is open. See PERFORMANCE.md for interpretation.

The uninterrupted 15-second capital sample at 1920 × 1061 reached 3.998× and 47.11 FPS, up from 3.989× and 41.09 FPS. The 60 FPS goal remains open. Default, foundations, late campaign, Living World, Administration and seed 42 Standard three-AI daily reload checks passed.

Godot smoke now selects a real garrison post and verifies that switching back to rally defence clears it. Both 39f4975 and the first headless export reported two WAV playbacks at shutdown. Waiting for the mixer after stopping the looping streams cleared the warning in verbose Debug and Release smoke. The new `--benchmark-continuous` option skips the scripted Housing pause. Keep `measuredSpeed` for historical comparisons and report `speedOutsideHousing` separately.

AdministrationChecks now covers paid construction through a signed cession, a loaded carrier interrupted by a locked gate, two staffed barracks sharing a vacancy, a saved garrison order, independent enlistment limits, income and harvest reporting, a failed write and successful retry, and distinct named deaths from starvation, unpaid upkeep and combat. Schema 24 reads the new settings as optional. Garrison and automatic enlistment start off. Human daily accounting starts collecting harvest data on first load, so a legacy campaign loaded mid-day has a partial first report.

## 0.11.10 · Citizens and countryside

Presentation update only. Campaign schema 24, simulation rules and preset data are unchanged. The Godot smoke test now covers both voice banks, all four tool contacts, footsteps and paused worker motion. Use `--render-check --work-detail` to inspect the five worker poses, `--unit-detail` for soldiers and cargo, and `--harbour --archipelago` for coastal lighting. The earlier Administration benchmarks below predate these changes.

## Administration, command and performance

Living World paused at 0.11.8 and resumed at 0.11.17 after the twelve Administration sections had a functional pass. The Administration pass uses `8a3ecb0c46b2063434e346121edc512e30ca10a2`, Godot 4.4.1 .NET Compatibility rendering for Windows and the portable .NET 8 SDK. The Release baseline, executable and disposable day 1,146 input are under `.tools/qol-baseline-75443960f549434691fe15f4b3513d72`.

| Section | Status | Next verification |
| --- | --- | --- |
| Q1 Housing | HousingPanel, SettlementOverlays and Housing share district selection and catchments. The real drag, interrupted release, 8 m edge placement, single-site access preview, manual assignment, two towns and paid building through cession passed. | All four window sizes passed. The preview samples access at one candidate. |
| Q2 Companies | Reinforcements, Companies and Movement support alternate posts, protecting reserves, succession, manual override and captured garrisons. Merged trainees, embarked members and a 30-company enlarged roster passed. | Four window sizes passed at 110% scale. Monitor extreme company counts. |
| Q3 Supply | CompanySupply protects free and dedicated workers. Convoys passed cargo conservation, death, blocked and reopened gates, treaty loss during travel, reload and a single hungry member. | Local orders continue through an unrelated cession. Monitor longer mobile wars. |
| Q4 Workforce | Administration and Construction distinguish professional staff from repair crews, enforce competing minima and provide settlement overrides. Pausing preserves manual repairs. | Continue checking labour pressure under simultaneous supply and repair orders. |
| Q5 Overview | AdministrationPanel reports harvest, losses, wage and upkeep shortfalls, projects, free stocks and nearby sources with map focus. Severity text and source numbers are searchable. First-day meal and projection reports stay pending. | 500 alerts across 21 pages, independent acknowledgements, last-row keyboard focus, undo, filtering and drill-down passed at 1024×600 and 1280×720. The mixed-name case covered accented Latin, Greek and Cyrillic. |
| Q6 Controls | RtsControls and WorkerOrders preserve queue and camera shortcuts. Mixed move, construction, harvest, delivery and movement pass across reload. Godot viewport checks cover isolated saved remaps, modifier previews, keyboard navigation, duplicate labels, legacy speed preferences and default restoration. | Windows used a US layout. The AZERTY and QWERTZ checks used simulated legends and input. A physical alternate keyboard remains an additional device check. |
| P1 Measurement | FrameBenchmark now profiles terrain, shadow settings, minimap, save stages and a separate synthetic battle with input probes. GPU time and physical device latency are unmeasured. | See PERFORMANCE.md for matched 1061-height comparisons and the later verified 1920 × 1080 exclusive run. |
| P2 Rendering | WorldView batches distant homes and fields, merges shaded roof tiles and keeps detailed projects. SettlementDirectory shows visible army strength. Minimap caches a transparent marker layer. | Measured through the zoom cycle. Track the remaining worst-frame spikes. |
| P3 Routes | Movement grants up to twelve stale replans by age with a bounded head start for manual and cargo trips. Tick-level reload of forty applicants passed. Oldest synthetic wait fell from 966 to 257 ticks. | The end queue increased. Daily reloads passed. Regional edge invalidation and exact corridors matched five saves. Further reduce concentrated traffic at 50,000. |
| P4 Daily work | Bounded flat traffic and footprint buckets, a shared civilian slice, migration reservations, nearest-three settlement candidates, per-nation building counts and a single town census pass. Debug assertions compare selected indexes with full scans. | All five index-only checkpoints matched. See PERFORMANCE.md for the scheduler's first intentional divergences. |
| P5 Saves | Detached snapshots, compact format-1 encoding and verified replacement passed failure, retry and recovery. The Windows switch test coalesces obsolete slots, preserves a manual save and prevents deleted slots returning. | Keep single ownership after the isolation experiment. Abrupt writer exits are covered in 0.11.66 and compressed checkpoint continuity in 0.11.72. Real storage outages remain untested. |
| P6 Settings | PerformancePanel has dynamic zoom, animation range, shadow tiers, building detail, rollback and spectator labels. Five presets and 30/120 FPS caps matched an unrendered reference for 120 ticks. | 20× reached 19.97× and 50× reached 39.4× at 500 people in short samples. Compatibility stays at native resolution. |

### Verification and continuation

The follow-up passed the focused suite, including changed housing catchments, paid sites retained after loss of control, detached zones, limited delegation, defence override and exact border equivalence. All 24 combinations of national or local inventories, 85/100/110 percent HUD scale and four actual window sizes passed the real viewport check. The tested sizes were 1280 × 720, 1440 × 900, 1920 × 1061 and 2560 × 1061. One successful headless smoke printed an ObjectDB cleanup warning on exit. A verbose rerun passed without reproducing it. Keep watching exit logs.

Checkpoint `d05a545` was pushed to main. The follow-up optimises border sampling and updates carrier estimates, housing and crew details. Latest Debug and Release checks built with zero warnings or errors. Default, foundations, late campaign, Living World, administration, 30-day daily reload and Godot smoke passed again. The normalised 5,085-person checkpoint and all four scale cases matched. The optional cache also matched at day 1,152. The mature rendered path still misses the throughput target. Results and ranges are in PERFORMANCE.md.

The new `--administration-soak` exercised 12 daily snapshot writes across three slots and compared against an uninterrupted world. Twenty nations, 516 final citizens, 2 completed player houses, 134.3 food freight, 44 field-delivery ticks, 269 peak pending routes, 54 ticks oldest. Separate Administration fixtures passed for manual carrier diversion, exact return of the load and cargo lost with a dead carrier.

Repeat with `--administration-soak --transfer` to include war and a signed settlement transfer on day three. All 12 daily comparisons passed with 514 citizens, 2 homes, 40 freight, 40 delivery ticks, 276 peak replans and 61 ticks oldest.

Current comparison files are in `.tools/command-156d437`. The `indexed` runs predate queue prioritisation. The `fair` runs include it. The reference is `.tools/muster` at 156d437. The reference and candidate report the same mature save after 560 measured ticks. Keep the original specification files untracked.

The Debug build, Windows Release export, headless smoke, Release default, foundations, late campaign, Living World, administration and 30-day seed 42 Standard three-AI reload comparison passed during development. The graphical check uses Godot viewport events, which reproduce the drag reset independently of physical device state. The first remapping build failed at Game startup because PanelChoices referenced an uninitialised key array. Reordering static fields restored startup. Confirm the printed smoke and viewport success messages even if Godot exits with zero.

The reference directory above and candidate directory in `.tools/qol-after-dir.txt` hold the local reports. See [PERFORMANCE.md](PERFORMANCE.md) for exact commands and limits. Use the current checkpoints at the top of this file. Run `--administration` after Core changes and `--housing-check` for housing interactions. Rendered 10k–50k checks and the combined freight and transfer scenario have since run. Exact 1080p and physical input latency remain open. The short headless probes passed through 50,004 citizens, falling below 1× at 50,000.

## Earlier implementation history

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

The 0.8-era matrix ran 20 all-AI openings for 100 days each. Seeds 2412 and 58 used the earlier settlement build, and seeds 2–19 used 0.8.1. The 18 matching 0.8.1 runs ended with 42–96 residents. Separate 365-day 0.8.1 runs ended with 1 resident at seed 2, 10 at seed 19, and 0 at seed 42. Seed 42 recorded 108 military or tower deaths and 39 starvation deaths. Extended balance remains unresolved.

The 0.9 series uses scenario flags for experimental reconnaissance, local inventories and diplomacy. The seed 42 fixture suite verifies fog persistence, company orders, builder supplies, freight conservation, residential journeys and agreements. A 20-day three-nation run with the three development modes active finished 2,240 ticks with a population of 39 and matched daily save/reload states.

Checkpoint `1d21235` is on `main`. The full standalone suite and Windows Godot smoke passed. The historical atlas and research panels were inspected in graphical captures. The fleet fixtures include a saved voyage and conserved cargo. Schema 19 work extends this checkpoint with industry, rail freight, spectator controls, campaign results and historical statistics. The 0.10 standalone suite passed physical kiln-to-foundry delivery, production, pollution, schema 17 resource expansion, two trains sharing a block, freight retention during reload, paid track repair, observer isolation, federation ratification, and Endurance continuation. A graphical rail and industrial town fixture was reviewed at 1440×900.

Version 0.10.6 expands national government selection to 36 types. Regression checks cover generated profiles, exclusive traits, scheduled succession for all 24 additions, and deterministic continuation across saves. The Windows smoke applies government filters and starts a campaign from a saved Pirate Republic preset with both exclusive traits.

## Living World

Baseline `d4ed8a9f99e1e1877bd602aadc50134d7cbc93a6`, Windows x64, Intel Core i7-12700KF, .NET SDK 8.0.408, Godot 4.4.1 Mono. Verified 36 governments, 80 traits, and seven architectural themes. The debug game build and Release full, foundations, and late-campaign checks passed. The baseline headless Godot smoke passed and repeated the earlier ObjectDB exit warning. Reports and an unchanged Release runner are in `.tools/living-world-baseline-de0a0765a7a74fa99ddd82a7b337f944`.

The baseline combined run used seed 42, Standard, three AI nations, 30 days, diplomacy, reconnaissance, local stores, and daily reload comparisons. It ran 3,360 ticks in 3.61 seconds and grew from 15 to 54 residents. Median and p95 were 0.164 and 1.380 ms over 672 sampled ticks. Throughput includes comparison overhead.

In the schema 19 endurance report, seven surviving nations means seven entries had a positive population in the final daily sample. All 13 zero-population entries already had zero citizens at day 721, each still held a Town Hall, and each last recorded population loss was starvation. The report records 1,078 starvation deaths, 12 old-age deaths, five deaths attributed to unpaid military upkeep, and four overcrowding departures. The day 721 checkpoint contains no wars. This establishes the final cause of the recorded losses in that run. Economy and staffing causes still need a matched reproduction.

| Phase | State and evidence | Next concrete action |
| --- | --- | --- |
| A1 | Baseline captured. `Core/NationStanding.cs` and `Core/CampaignViability.cs` distinguish extinction, missing population, occupation, seat loss and ratified absorption. The matched 730-day run retained 20 sovereign nations compared with seven survivors in the earlier schema 19 run. | Repeat at more seeds and populations and establish the relative contribution of each food and diplomacy change. |
| A2 | Reproduced the E conflict with a failing Godot smoke assertion. `View/RtsControls.cs`, `View/Game.cs` and `View/StrategyCamera.cs` now share one input map. The Windows smoke exercises both inventory modes, rail remapping and collisions, and text focus. | Keep the held-key graphical regression in the Windows smoke. |
| B | Playable. `Core/StrategicPlans.cs`, `Core/Doctrines.cs`, `Core/StrategicDiplomacy.cs` and `Core/Diplomacy.cs` implement persisted planning, reserve-aware operations, iron and passage disputes, exhaustion, reparations and negotiated frontier ownership. Focused fixtures pass AI declaration, paid trade, an unaffordable war, treaty protection, coalition deterrence and a pre-declaration reload. | A funded autonomous naval approach, trade interruption, armistice and grain relief are covered. Measure unscripted island blockades, relief and wider territorial settlements. Audit remaining old views for information exposure and run doctrine-specific long scenarios. |
| C | `Core/SimulationProfile.cs` measures stage timing and routes. Traffic and footprint indexes preserved terminal checkpoints. Regional invalidation and shared corridors matched five saves. Stale requests are age ordered with twelve admissions per tick. | Profile mature active war, freight and idle workloads separately. Bound the 3,186 peak queued replans seen during the synthetic 5,000-person run, and repeat timings on the current build. |
| D | Playable partial. `Core/RegionalMovements.cs` conserves ownership and resources through peaceful independence at 21 nations. A contested movement with local military support can declare civil war, and `Core/Reintegration.cs` returns a successor state through bilateral ratification. Population maps, historical standings and household journeys retain the original identities. | Maritime and rail splits, repeated independence, ballots and military coups passed fixtures. Meeting houses now support lessons, shared meals and rotating speakers. Check natural reunification, long-term integration and regional loyalty under shortages. |
| E | Playable partial. Fiscal and weather mechanics, intelligence reports, four monuments, and funded sessions are implemented. Land and sea freight move real stock across borders, and funded relief votes can send grain to an affected settlement. Focused fixtures cover payment on arrival, a third-party blockade, a contested vote, and aid reaching a drought-affected town. | Paid and recalled train shipments, disaster preparation and counterintelligence now have focused cases. The fiscal ledger records both sides at settlement. Repairs, restoration and successor claims have focused coverage. Check organisation succession and more natural trade routes. |
| F | The playable Frontier and Crossing campaigns include economic, relief, war and independence branches. The six Crossing branches reached day 101. Linked Chronicle reports preserve observer privacy. The staged Windows views cover density, standings, economics, intelligence, negotiations, weather, community and succession. | Verify more scale and conflict cases. Exclusive fullscreen reporting verified native 1080p in 0.11.55. |

### Food recovery and settlement peace

`Core/FoodSecurity.cs` forecasts reserves from actual food consumption and deliveries. AI labour now responds through nearby farms, depots and markets, early timber access, council rationing and national-stockpile grain purchases. The same critical-hunger fixture survives after a full meal and dies when unfed. An early economy trial caused the full suite's recruitment check to fail after both rivals ran out of construction wood. Prioritising an accessible lumber camp once the first farm is placed restored the recruitment check.

`Core/Diplomacy.cs` and `Core/RegionalMovements.cs` now share the asset reconciliation used for regional independence with a signed territorial change. Original belligerents can demilitarise the named area, install a food charter and transfer an inhabited frontier town. The tests reject duplicate acceptance, compare signing from a pending save, preserve physical stocks and population, and enforce the demilitarised destination after reload. Reunification, whole-country absorption, multi-party peace terms and wartime relief shipments remain open.

The matched Standard diplomacy seed 42 reached day 366 with 456 residents in three sovereign nations, up from 191 in one surviving nation on 0.11.0. Starvation deaths fell from 228 to zero and combat deaths from 13 to 9. Industrial pollution deaths increased from 12 to 87. This is a single paired scenario. In the next economic pass, inspect industrial staffing and settlement exposure before generalising the result. Reports are in the 0.11.0 release folder and `.tools/living-world-cession-86eb309c8ba04325a6801f1730da5c43`. The updated full suite, foundations, late campaign, 30 days of combined-mode daily reloads, and the exported Windows smoke passed.

### Industrial recovery and trade

The next pass moved new industrial and housing sites apart where space and routes allowed, introduced AI shutdowns and restarts based on actual pollution at occupied homes, and added clean air motions. The fixture starts from elevated pollution, checks a logged temporary closure, and matches recovery across save/reload. Daily resident exposure now reuses each home's computed result. Factories still use the existing pollution formula and production recipes.

From the same Huge day 731 checkpoint, the 30-day continuation before the air changes ended with 3,986 residents and 97 pollution deaths. The revised run ended with 4,066 residents and five pollution deaths. Both recorded nine old-age deaths. All 20 countries survived the initial 730 days. The revised 30-day run recorded 259 factory closure or restart events and 34 civic policy events. Its final p95 was 22.518 ms over 672 samples, with 1,007 stale routes at the final sampled tick. Effects on long-run production and the route backlog remain open. The 30-day reports are `.tools/living-world-air-before-16283bcfa98c4ea696b34ba4bc7b25c9/huge.json` and `.tools/living-world-clean-air-a917cc04994f4d7780b4300406d09abc/huge.json`. The revised save `huge/day-000761.json` is 24,877,557 bytes and needs 23,240 additional days to reach day 24,001.

Local-inventory iron and grain treaties now use seller workers and physical cargo. The fixture reloads a loaded shipment, compares arrival and payment, and revokes passage in a parallel campaign to verify the buyer is never charged and the cargo remains with the seller. Land shipping uses a signed freight or military access agreement. Coherent maritime trade, wartime humanitarian access and disaster recovery deliveries remain follow-up work.

### Interruption checkpoint

- `main` and `origin/main` are both at `ec79ae6649d9f7eb81def665a10d3b3efb881ada` (0.11.1). The 0.11.2 factory, commercial freight, Frontier and Embassy smoke changes are in the working tree. `Core/CommercialFreight.cs` is new and must be included when committing. The two supplied specification files are untracked user files.
- The full, Living World, foundations, late-campaign and 30-day combined reload checks passed with factory safety and physical trade in `.tools/living-world-final-3845538adc4043fbb4c3d105298cfa04`. After the final Frontier adjustment, the focused checks passed and both 40-day Frontier branches matched daily reloads. The latest Godot game build compiled without warnings. The new interactive Embassy smoke adds a freight offer and a capital demilitarisation offer. The release export started, but a passing result from that final smoke was not collected before interruption. Run `.tools/windows-release/SOVEREIGN.console.exe --resolution 1280x720 -- --smoke` after confirming the export, and rerun the full standalone suite on the latest sources.
- In `.tools/living-world-frontier-df5b2b25963240f4908507e3d08fa715`, the disputed branch records a mine demand on day 4, rejected iron terms on day 5, an autonomous declaration on day 8 and occupation on day 15. Ironwood Works lost its final citizen to combat on day 17. At day 41 the branch had 47 residents in two surviving nations. The negotiated branch bought iron at opening, recorded no wars and reached day 41 with 68 residents. The staged results are distinct from the natural opening matrix. The two branches still lack the complete path from industrial disruption to a regional split or negotiated political recovery. Start by stopping the repeated AI white-peace offers from a defunct government and add an affordable recovery path for the contested scenario.
- The latest valid Huge continuation is `.tools/living-world-final-3845538adc4043fbb4c3d105298cfa04/reload/day-000763.json` (24,921,567 bytes, 4,076 residents, 762 elapsed days). The two days from the revised day 761 save matched the daily save/reload comparison. To continue, run `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/living-world-final-3845538adc4043fbb4c3d105298cfa04/reload/day-000763.json --days 23238 --checkpoint .tools/living-world-endurance-continuation --checkpoint-every 30 --output .tools/living-world-endurance-continuation/result.json`. The 1,000-year target remains day 24,001.
- The resumed verification repeated the full, foundations and late-campaign suites on the final 0.11.2 simulation sources. The Windows export printed passing results for the freight and settlement offer controls. Restricting creation of the settlement controls to the peace panel fixed the rendering resource leaks reported at exit in the first run. The corrected export passed at 1280×720 with no renderer warnings. Reports are in `.tools/living-world-resumed-verify-d9361fa88ccd446eb87efb7de5305a9e` and `.tools/living-world-resumed-windows-361efb16fd0f43b7919059bba7391f5f`.
- The remaining priorities are the connected Frontier recovery and split, naval operations and maritime trade, legal reunification and regime transitions, the mature route backlog, and the long-run acceptance tests.

### Limited conflicts and resumed endurance

The 0.11.2 trade, industrial recovery and Frontier opening were verified and pushed as `360af3da947b6864f14dd2363ed72504f2cc0c9c`. The follow-up adds sustained control of mine objectives without changing ownership. A limited expedition focuses on the objective and its military defenders. The clocked diplomacy review closes wars and expires agreements involving a defunct party. The surviving side's unrelated commitments remain active. The focused fixture checks the same transition after reloading.

The updated 40-day disputed Frontier branch recorded a declaration on day 8, suspended extraction under a sustained garrison on day 12, and signed an armistice on day 13. It reached day 41 with 65 residents across all three nations and no deaths, compared with 47 residents and extinction of Ironwood Works in the previous disputed opening. Later fixture coverage asserts the mine's ownership is preserved and workers can return after the armistice. The nested economic effects and a naturally emerging split at Briar Crossing remain open. Reports are in `.tools/living-world-limited-war-9befbee3268e41628e0c31dbacb61a2d`.

The full standalone suite, foundations, late campaign, focused Living World fixtures, Debug build and Godot headless smoke passed. Headless Godot printed the existing ObjectDB exit warning. In the isolated mature profile from day 883, two days warmed up before eight measured days. Across 896 ticks and 4,562–4,587 residents, movement took 6,709.9 ms, civilian work 4,293.9 ms and strategic planning 771.9 ms. Median, p95 and p99 were 12.378, 20.999 and 44.924 ms. The worst day boundary was 81.543 ms. The peak was 1,291 pending replans and the final tick had two. There were 20,950 route requests and 19 request failures. The baseline is `mature-profile.json` in the limited-war report folder.

### Exact terrain caching

`Core/Terrain.cs` now caches exact walkability results and avoids unused coast calculations for non-classic maps. Two pairs of Release runs used the same day 883 checkpoint, two warm-up days, eight measured days with per-tick profiling, and no simultaneous benchmark. Every ending save had SHA-256 `2F7304D309FBFB28C6190B7D4234A731511923C1584959FF19EC8B301B012EBE`. In each run there were 20,950 route requests, a peak of 1,291 pending replans and two pending on the final tick. The workload remained 4,562–4,587 residents. The four reports are in `.tools/living-world-travel-compare-51c5ada25074432cbc9197128e2b3120`.

| Pair | Median before → after | p95 before → after | p99 before → after | Worst day boundary before → after | Headless speed before → after |
| --- | --- | --- | --- | --- | --- |
| A | 11.847 → 8.346 ms | 20.934 → 17.422 ms | 47.920 → 44.159 ms | 85.393 → 82.384 ms | 8.99× → 11.70× |
| B | 12.293 → 8.217 ms | 22.351 → 16.923 ms | 51.130 → 42.446 ms | 103.451 → 79.399 ms | 8.57× → 11.82× |

Movement total fell from 6,569.7–6,763.2 ms to 4,284.8–4,367.6 ms. Measured allocations stayed near 565 MiB. This improvement does not resolve stale-route invalidation or measure renderer throughput.

The standalone suite passed. A separate 20-nation synthetic benchmark used seed 2412, two warm-up days, ten measured days and 1,120 tick samples. With 5,004–5,088 residents, median moved from 9.312 to 6.362 ms, p95 from 13.031 to 10.230 ms and p99 from 21.351 to 18.180 ms. Worst day-boundary time fell from 31.251 to 29.017 ms and headless throughput increased from 12.58× to 18.03×. Both runs requested 13,036 routes with the same peak queue of 3,177 and 1,258 pending on the final tick. The terminal saves were byte-identical. See `synthetic-before.json` and `synthetic-after.json` in the same folder.

### Ratified reunification

`Core/Reintegration.cs` and `Core/Diplomacy.cs` require 60% approval on each side for a recognised successor to rejoin its original state. Shared asset reconciliation preserves resident and household IDs, territory, stores and treasury. The surviving government takes over the returning state's external reserve loans. The old flag, national identifier and atlas frames remain available. The returning state has an absorbed standing and is no longer counted as a population failure. Unresolved wars of the returning state must be concluded before ratification.

The focused 21-state fixture rejects an unpopular charter and signs a supported charter after reloading a pending offer. It checks legal title, intact households and savings, real depot iron, conservation of treasury gold, reassignment of an actual third-party reserve loan, an ended access agreement and deterministic continuation. Reports are in `.tools/living-world-reunion-verify-562c328e4d3c419c82fb5fe95f69d09b`. Broader tests for active routes, several reunifications and a natural Frontier split remain open.

The full, foundations and late-campaign suites, Debug build and exported Windows smoke passed with reunification enabled in the build. The same Windows release rendered the 5,000-person synthetic opening at 1280×720 for 15 seconds after three seconds of warm-up. It measured 3.98× at the 4× setting and averaged 17.8 FPS across 269 frames. The sustained simulation target was closely approached while renderer headroom remains limited. See `frame-4x.json` in the reunion report folder.

### Endurance at day 1,013

The terrain-cache build advanced the Huge campaign from the matched day 893 save to day 1,013. All 20 nations remained sovereign, population increased from 4,587 to 4,882 and all 14 deaths were attributed to old age. The save contains 102 atlas frames, 38,382 events, 3,512 archived biographies and 279,975 compressed border bytes. The last sampled atlas frame averaged 0.016 ms to decode. The final save is 29,451,272 bytes. This run overlapped verification and reached a p95 of 37.325 ms across 2,688 sampled ticks. Its 1,329 peak queue and 1,174 final pending replans still warrant targeted work. The final save is `.tools/living-world-endurance-terrain-5a84878221964378a9253d69f399290b/huge/day-001013.json`. From 1,012 elapsed days, the 1,000-year target needs 22,988 more. Run `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/living-world-endurance-terrain-5a84878221964378a9253d69f399290b/huge/day-001013.json --days 22988 --checkpoint .tools/living-world-endurance-continuation --checkpoint-every 30 --output .tools/living-world-endurance-continuation/result.json`.

### Maritime supply contracts

`Core/CommercialVoyages.cs` gives iron and grain contracts a maritime fallback between stocked ports. The existing hold carries the actual cargo. A sale preserves goods while payment, port capacity and passage are revalidated. A revoked contract returns the cargo, and a blockaded arrival waits until the danger clears or the contract ends. The fleet panel distinguishes an outbound shipment from its return trip. Players can replace automated voyages with a manual sailing order.

The controlled detached-island fixture loads a real cargo hold, compares save and reload in transit, settles the same gold and ore balances once, and tests revoked passage. A third-party blockade prevents the same ship from selling. After a ceasefire, the ship delivers its original cargo. Test reports are in `.tools/living-world-sea-freight-b20089ce341f4af3b1d3385b232ab7be`. Rail trade, organic maritime trade adoption, strategic blockades, and shipments assigned by humanitarian organisations remain open.

Full, foundations, late-campaign and exported Windows checks passed. The 100-day Archipelago run enabled diplomacy, reconnaissance and local stores. It grew from 15 to 101 residents, kept all three states sovereign and recorded 59 voyage events and nine starvation deaths. The controlled fixture is the evidence for sea freight settlement. The natural run does not establish routine adoption of cross-border freight.

### Physical disaster relief

`Core/ReliefFreight.cs` addresses a one-time donation to a settlement with a recognised depot and freight access. Donors need real surplus. Commercial embargoes leave the donation legal, but blocked roads, port blockades and loss of passage still prevent delivery. A funded organisation motion pays its existing cash relief and can also pledge actual grain from the sponsor. The archive event is only recorded when the cargo reaches the town.

The focused fixture compares one drought-affected town with the same town after a defeated relief vote. The approved branch delivers 12 food to the local inventory, consumes the donor's real stock, charges the recipient no payment, and records a single delivered event. The defeated motion commits no shipment. The full, foundations, late-campaign and 30-day combined reload checks passed. The exported Windows smoke used the new emergency-grain action and passed without renderer warnings. Reports are in `.tools/living-world-relief-5b63364622994618a273331b81aca4e5`. Prepared-versus-unprepared disaster runs, disaster sessions with splitting members, and humanitarian passage negotiated directly between belligerents remain open.

### Endurance at day 1,133

The maritime build continued the mature Huge campaign another 120 days, from 4,882 to 5,059 residents. All 20 states remained sovereign. The 11 deaths were attributed to five cases of old age and six military-upkeep failures. The end save has 114 atlas frames, 40,179 events and 3,523 biographies. It is 30,951,586 bytes and the last sampled atlas frame averaged 0.024 ms to decode. While compilation and other verification continued, the run took 315.66 seconds and sampled median 14.616 ms, p95 70.748 ms and p99 170.023 ms. Its 1,324 peak and 1,245 final pending replans remain open. Use a separate quiet run for direct performance comparison.

The latest endurance save is `.tools/living-world-endurance-sea-5331a1741c934bdc93e08e9062c4e8ab/huge/day-001133.json`. The verified 1,132 elapsed days leave 22,868 additional days to day 24,001. Run `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/living-world-endurance-sea-5331a1741c934bdc93e08e9062c4e8ab/huge/day-001133.json --days 22868 --checkpoint .tools/living-world-endurance-continuation --checkpoint-every 30 --output .tools/living-world-endurance-continuation/result.json`.

### Route refresh after diplomacy

`Core/Diplomacy.cs` advances the travel revision only for a treaty that changes military access, a war transition or an ownership transfer. Routine trade, tribute and non-aggression agreements no longer discard available paths. The gate fixture covers signing an access grant, retaining existing paths through unrelated negotiations and closing the gate after the withdrawal window.

The matched mature benchmark resumed from day 1,133 with one warm-up day, ten measured days, 1,120 tick samples and 5,061–5,072 residents in both runs. Route requests fell from 30,112 to 24,439 and request failures from 29 to 17. Pending paths at the end fell from 1,132 to zero, while the peak increased from 1,294 to 1,317. Median and p95 fell from 15.874 and 58.088 ms to 15.600 and 48.242 ms. The p99 rose from 118.309 to 129.360 ms. Worst day-boundary time fell from 369.163 to 274.771 ms. The headless rate was 5.41× before and 5.51× after. The revision changes movement timing between builds, so the ending saves differ. The reports and checkpoints are in `.tools/living-world-route-revisions-cf1bfec49ede4440af76789c379ba4e7`.

### Paused after 0.11.8

The full standalone suite, foundations, late-campaign, Debug compile and Godot smoke passed. All twenty 100-day opening runs finished on the current simulation build. Final populations were 62–88 with open hostility, 51–83 with reconnaissance alone, 145–149 with diplomacy alone, and 147–149 with both. Reports are under `matrix` in the route-revision report folder. The 30-day combined check with local stores and daily reloads passed on 0.11.7. Its separate 100-day local-store Archipelago run finished with three sovereign nations and 101 residents.

The staged successor and community panels were captured and visually inspected in `.tools/living-world-faction-captures-c1d632e240054a9e8c75911c8ded4db2`. `staged-successor.png` shows Briar Crossing as the fourth nation in the day 11 standings at 1440×900. `staged-community.png` shows the recognised vote, cultural origins and beliefs at 1920×1061, the actual window size returned for the 1920×1080 request. The render uses a staged referendum to demonstrate presentation. The naturally emerging Frontier split remains a separate acceptance requirement.

The current build resumed day 1,144 and matched both daily save/reload comparisons through day 1,146. All 20 nations remained sovereign with 5,074 residents. The newest verified save is `.tools/living-world-route-revisions-cf1bfec49ede4440af76789c379ba4e7/reload/day-001146.json` (31,107,458 bytes). The 1,145 elapsed days leave 22,855 additional days to day 24,001. Resume with `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/living-world-route-revisions-cf1bfec49ede4440af76789c379ba4e7/reload/day-001146.json --days 22855 --checkpoint .tools/living-world-endurance-continuation --checkpoint-every 30 --output .tools/living-world-endurance-continuation/result.json`.

Stop at this checkpoint as requested. Continue from the phase table when work resumes. The outstanding integration case is a natural political split connected to the Frontier trade and war scenario. Naval strategic operations, better worst-case path workload and rendering headroom, the remaining political and disaster variants, and the 1,000-year verification also remain open.

The 0.11.2 endurance continuation reached day 883 after 120 further days. All 20 nations remained sovereign. Population went from 4,076 to 4,556, with five old-age deaths and one military-upkeep death. Over 2,688 sampled ticks, median, p95 and p99 were 12.266, 22.785 and 46.693 ms. The worst day boundary was 99.380 ms. The final checkpoint had 1,133 pending replans, a 27,396,910-byte save, 89 atlas frames and 35,975 events. Other verification ran during this campaign, so use the separate mature profile for matched timing. The checkpoint is `.tools/living-world-endurance-resumed-e4c0a3a433a947419982931ec0bb7998/huge/day-000883.json`. Resume the 882-day campaign with `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/living-world-endurance-resumed-e4c0a3a433a947419982931ec0bb7998/huge/day-000883.json --days 23118 --checkpoint .tools/living-world-endurance-continuation --checkpoint-every 30 --output .tools/living-world-endurance-continuation/result.json` to reach day 24,001.

Reference tick order in `Core/Simulation.cs` begins with scheduled assignment and crop work. Day boundaries run industrial air, the daily economy, settlement and occupation updates, labour disputes, treaties, council, victory, and sampled history. Combat ticks refresh spatial people data and survey before combat. Movement and staggered civilian work follow. Training, industry and other scheduled services run at simulation-second boundaries. Every four seconds borders update and nations develop. Trains advance last.

### Matched Release profiling

Seed 2412, normal geography, AI controllers, two warm-up days then five measured days, 560 samples in each run. Standard and three nations at 150, Huge and twenty at the other populations. `--profile --all-ticks --warmup-days 2 --days 5 --stress-citizens <population>`. This comparison measures the allocation and traffic changes on the same Phase B implementation. The runs exclude Godot rendering and save comparison.

| Actual residents | Median before → after | p95 before → after | p99 before → after | Peak pending replans |
| --- | --- | --- | --- | --- |
| 150–159 | 0.441 → 0.493 ms | 1.951 → 2.193 ms | 4.161 → 5.007 ms | 34 |
| 504–565 | 2.978 → 2.713 ms | 6.684 → 6.808 ms | 23.662 → 22.674 ms | 279 |
| 1,004–1,065 | 3.319 → 3.271 ms | 7.650 → 7.445 ms | 29.358 → 33.368 ms | 305 |
| 5,004–5,063 | 13.149 → 10.242 ms | 17.572 → 14.664 ms | 26.562 → 24.292 ms | 3,186 |

At the largest population, measured throughput increased from 9.16× to 11.35× headless. Measured allocations fell from 1,168.5 MiB to 229.9 MiB and movement fell from 6,657.6 to 5,139.4 ms. There were 4,587 requested routes and 43 failures in both runs. Worst day boundary rose from 32.721 to 37.854 ms. The smaller runs show mixed latency, while peak pending replans stayed the same. These results do not establish sustained graphical speed or the cost of mature active wars.

Profile folders `.tools/living-world-profile-before-792ac0895b244c56a6b47c52b44a13a7` and `.tools/living-world-profile-after-2de9bd9cfb5649f48ae5ac13961a1078` contain reports and matching day 8 checkpoints. The matrix and 30-day combined and Frontier runs are in `.tools/living-world-acceptance-72110cda023c44bfb26badc351de2d54`. The matrix was run before the additional passage dispute and contested secession paths. End populations were 58–88 in open hostility, 52–97 with fog alone, 92–150 with diplomacy alone, and 122–150 with both. Scripted fixtures establish why specific disputes escalated or settled. The natural opening outcomes vary by seed.

### Resume Living World

Run `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --living-world` for the new focused fixtures and run the full suite separately. Use the original spec's F3 flags for the long normal starts. Reproduce the scenario with `--campaign --frontier-scenario --days 30 --all-ai --compare` and repeat with `--negotiated`. Resume from the most recent valid expansion checkpoint using additional days, and retain the reference settings when diagnosing old famine outcomes. The previous master-milestone tracker below still applies to unfinished foundational work.

The schema 23 release checks are in `.tools/living-world-release-f69df5c853f84006a2469b559326948a`. Full, foundations, late campaign and exported Windows smoke passed. The focused fixture verified both recognition and civil war after refusal at a 20-nation start. The two 40-day staged Frontier branches both matched daily reloads. Negotiating ended with 68 residents and opening the dispute ended with 69. Neither staged all-AI branch declared war in that window. The independently controlled mine fixture did declare and also verified the trade, reserve, pact and coalition controls.

The 12-second exported 1280×720 benchmark after renderer batching measured 3.98× at the 4× setting, 15.8 FPS, and 8.75× at the 10× setting, 7.0 FPS, on the RX 5700 XT. This confirms close to 4× in a short early synthetic workload. It falls short of graphical headroom. The same build's isolated 5,004–5,084 headless run measured 7.597 ms median and 13.368 ms p95 over 1,120 ticks, with two warm-up days. The earlier exported density, negotiation, economy and standings captures are in `.tools/living-world-windows-d248882a6f8c40b88243c95d70b75f90`. The 1920×1080 window request captured 1920×1061 after Windows applied its windowed height limit.

The matched 0.11.0 Huge run finished 730 elapsed days at day 731. Seed 2412, 20 AI nations, normal five-person starts, diplomacy enabled and national inventories. It advanced 81,760 ticks in 822.75 wall seconds while other verification continued. All 20 nations remained sovereign with 3,885 total residents. The earlier schema 19 run retained seven nations and 1,126 residents. The 0.11.0 run recorded 3,308 industrial pollution deaths, 102 combat deaths, 46 military-upkeep deaths, 22 old-age deaths and zero starvation deaths. Median, p95 and p99 were 9.537, 18.543 and 34.628 ms over 16,352 samples. Worst day boundary was 148.487 ms, peak queue was 1,126 stale paths and 1,508 routes failed. The ending archive has 74 map frames, 31,929 events, 3,478 biographies and 199,392 compressed border bytes. The day 731 frame averaged 0.014 ms to decode over 12 repetitions. The final save is 23,917,011 bytes and wrote in 94.5 ms. The run and reference reports are machine-local and represent one seed.

The completed Huge run is `.tools/living-world-release-f69df5c853f84006a2469b559326948a/huge.json`. The terminal save is in the same folder under `huge/day-000731.json`. To continue toward the 1,000-year target, the remaining duration from that save is 23,270 days. Use `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/living-world-release-f69df5c853f84006a2469b559326948a/huge/day-000731.json --days 23270 --checkpoint .tools/living-world-endurance-continuation --checkpoint-every 30 --output .tools/living-world-endurance-continuation/result.json`. Recompute the remaining elapsed days from any later valid checkpoint. The full target is day 24,001.

| Item | Dependencies | State and evidence | Next concrete change |
| --- | --- | --- | --- |
| M1.1 Navigation | Existing road and gate systems | Partial. Solid footprints, service slots, bounded stale-route replans, shared gate waypoints and post-gate reforming. The depot, opposing traffic, gate-lock hauling and formation fixtures pass. | Successive crossings, narrow streets, occupied slots and under-fire fixtures passed in 0.11.27. Profile dense siege traffic. |
| M1.2 Controls | M1.1 | Playable. Saved groups, recall focus, idle cycling, remappable speed keys, building ghosts, and release-to-commit route drafts. The compact construction dock has seven categories, a queue, and placement feedback. Graphical smoke checks tab visibility, placement cancellation, research locks, farm and road placement, and display mode changes. Reviewed the nation designer at 960×540 and the HUD at 1024×768, 1280×720, and 2520×1050. | Interrupted drags and release-time stock reductions passed on Windows. |
| M1.3 Campaign saves | Schema 6 | Playable. Atomic named saves, recovery, rotation, metadata, UI, quicksave and legacy access. Standalone rotation and recovery pass. The Windows smoke exercises named save, live-map thumbnail, rename, load and deletion. | Corrupt primary, interrupted temporary file and corrupt backup UI checks passed. |
| M1.4 World sizing | M1.1, M1.3 | Playable. Four map sizes and 1–20 supported slots. Tested 1, 2, 3, 8, 12 and 20 and legacy geometry. Searchable directory. | Huge roster and map captures passed. Repeat at native 1080 and profile the full designer. |
| M1.5 Runner | M1.4 | Playable headless tool. Twenty 100-day openings, three 365-day runs, a 20-nation comparison and initial scale fixtures completed. | Isolate uncontended performance runs and address population collapse, crowded path costs and rendering at scale. |
| M2.1 Settlements | M1 | Partial. Persistent capitals, commute-driven hamlets, catchments, renaming, promotion and abandonment. Seed 42 mine fixture passes. | Sustained commuter mergers, split, strategic markers and district archives passed controlled checks in 0.11.28. Add town-tier service development and inspect an unscripted transition. |
| M2.2 Local government | M2.1 | Partial. Governors, specialisation, local priority trade-offs, Meeting House and Civic Office, loyalty breakdown and directory. Builds and smoke pass. | Governor replacement, specialisation shifts, wage losses and delivered freight passed in 0.11.29. Add production and retail breakdowns and post-occupation recovery. |
| M2.3 Upgrades | M2.1 | Partial. Five grades for housing, roads and civic buildings, paid upgrades and repairs, visible stages, and rebuildable ruins. Tests cover occupation during an upgrade, reload, repair and preserved paving. | Data includes technology gates. Finite worker salvage passed in 0.11.31. Verify all grade renders and late upgrade conditions. |
| M2.4 Architecture | M2.3 | Playable. Seven persisted styles and rotating designer previews. Generated factions carry styles and buildings retain their recorded architecture. | Strengthen recognisable silhouettes at wide camera zoom and extend styles to ports and industry once available. |
| M2.5 Working landscape | M2.3, M4.1 | Partial. Simulation-driven day/night, occupied windows, accessibility options, moving livestock and staffed mills. | Add chimney effects, commercial traffic, service animations and recovering battlefield effects. |
| M3.1 Visibility | M1.4, M2.1 | Experimental recon with terrain sight, forest concealment, scout exploration, remembered structures and map filtering. | Finish information leak audits, fog performance and default rollout. |
| M3.2 Companies | M1.1, M3.1 | Partial. Companies, rank, command, queues, patrol, stance, rally and demobilisation. Standalone scenarios pass. | Automatic replenishment and supply have passed focused and soak checks. Worker escorts and focus targets passed controlled tests. Add siege equipment and verify long escort journeys under attack. |
| M3.3 Military AI | M3.1, M3.2 | Partial. Dynamic recruitment budgeting and seven doctrines. Observed-target planning runs with the recon mode. | Verify doctrine scenarios and large forces, add defence, siege and withdrawal, and retire classic recurring raids. |
| M4.1 Local stock | M1.1, M2.1 | Experimental inventories, physical builder supply and worker freight. Prepaid work and freight conservation tests pass. | Add carts, multiple stops, interception, salvage and automatic balancing. |
| M4.2 Markets | M4.1 | Households form separate accounts. Local sellers track funded requests and fulfilled sales, smooth grain and textile prices with stock, labour and freight costs, and distribute commissions. | Extend physical distribution and resource tracing. Check recovery after a shortage. |
| M4.3 Migration | M2.1, M4.2 | Both stock systems keep residents alive during housing searches, reserve beds and support mid-trip reload. | Provisions, cross-border bookings and return on passage closure are tested. Continue family integration and interrupted trips on multiple islands. |
| M4.4 Supply | M3.2, M4.1 | Partial. Personal rations, depot collection, worker resupply, hunger and supply-dependent morale. A convoy fixture passed mid-trip reload and returned unused rations on demobilisation. | Automatic company deliveries and replacement are covered. Add ammunition, wagon transport and planned supply areas. |
| M5.1 Relations | M3.1, M4 | Known factions, directed diplomatic memory, aid, raids, occupation, combat deaths, alliances and fading grievances. | Study border incidents, broader trade dependence and default rollout. |
| M5.2 Treaties | M5.1 | Non-aggression, access with grace, defence, tribute, white peace, research partnerships, ratified charters and commercial road, rail and sea deliveries. | Review partner selection, counteroffers, guarantees and coalition behaviour. |
| M5.3 Wars and peace | M4.4, M5.2 | Partial. War goals, defensive calls, white peace, and military occupation by sustained garrisons. | Territorial cession and war exhaustion are playable. Verify capitulation and displaced governments across long wars. |
| M6.1 Constituencies | M2.2, M5 | Household delegates, occupational voting groups, candidate priorities, two detailed ballots, endorsements, fulfilled pledges, succession protection and deliberate military service. | Measure long-term voting patterns and continued coalition support across changes of office. |
| M6.2 Decisions and unrest | M6.1, M5.3 | Partial. Council votes, persistent grievances, petitions, labour withdrawal and paid peaceful concessions. The strike and reload fixture passes. | Ballots, coups, regional votes and negotiated independence and reunification are covered. Measure natural political transitions. |
| M6.3 Biography | M2.1, M4.3, M6.1 | Partial. Searchable citizens, known relatives, service records, final engagements, archived citizens and conserved inheritance. | Add occupation history, honours, emigration and a fuller family tree. |
| M6.4 Chronicle | M3 through M6.3 | Partial. Named engagements, saved casualty counts and command links, ten-day territorial snapshots and comparisons by viewpoint. | Add campaign objectives, withdrawal attribution, state changes and long-archive seek benchmarks. |
| M7.1 Research | M4.2, M5.2 | Partial. 24 technologies, staffed facilities, funded queues and bilateral contributions for known technologies. Tests cover work bounds and treaty cancellation. | Add workforce training, joint projects and more AI research cases. |
| M7.2 Overseas | M1.4, M4.1, M5, M7.1 | Partial. Classic, Continent and Archipelago maps. Five hull classes. Physical cargo, overseas landings, dock construction, wartime blockade and negotiated reopening pass in a detached-island fixture. AI coastal scouting, commercial escorts, interception, loss and mid-voyage reload passed controlled checks. | Exercise autonomous voyages in organic games and add disputed settlements and at-sea rescue. Two-way patrols passed in 0.11.52. |
| M8.1 Industry | M4.1, M7.1 | Staffed recipes, charcoal, steel, tools, textiles, retail, freight, emission controls and electricity are playable. Nineteen AIs generated power in the established campaign. | Trace a full industrial supply interruption, market recovery and household income in one scenario. |
| M8.2 Rail | M1.1, M4.1, M8.1 | Staffed stations, funded track, block reservation, trade, freight, passenger and military service, fuel, damage and repairs. The 0.11.43–44 cases cover a funded AI steel service, a damaged direct link, a third-station diversion, restored track and surplus return. | Exercise natural investment, longer routes, repeated closures and first and last legs. |
| M9.1 Victory | M2–M8 | Playable. Measured scenarios cover all five competitive victory modes, disqualifying openings, an empty-world loss, occupied capitals, shared federation victory and continuation after load. Sandbox remains available. | Extend negotiated surrender and exiled-government behaviour, and validate balance in natural long-running games. |
| M9.2 Spectator and replay | M1.4, M1.5, M6.4, M9.1 | Partial. All-AI setup, selectable perspective, citizen follow, 5×/10×/uncapped, ten-day maps, date jumps, persistent campaign bookmarks, event focus and pause. Graphical checks exercised the historical panels and CSV and JSON exports. | Two-nation comparisons, filtered exports and 376-frame seek verified in 0.11.49. Extend delayed intelligence comparisons and measure UI latency at the full horizon. |
| M9.3 Endurance and export | M1.5, M9.2 | The Windows x64 release exported and passed graphical smoke, including playback through the Windows audio mixer. Godot reported an ObjectDB warning at process exit. A Huge all-AI diplomacy branch reached day 4,849 (202 elapsed years). The last six audited saves reloaded with full meal service and no pending replans. | Continue endurance to the target and measure archive growth, long-run memory and late-game simulation speed. |

## Earlier checkpoints and reproduction

For the current save and command see the latest endurance entry near the top. The checkpoints below document earlier versions.

Read the master specification and this file. Review `git status --short` and `git diff`, then continue at the earliest unresolved item. Use `dotnet run --project Tests/SimulationChecks.csproj` and `dotnet build Sovereign.csproj`. Use the Godot .NET executable from `.tools` with `--headless --path . -- --smoke` and a unique output path for each graphical capture.

Use `dotnet run --project Tests/SimulationChecks.csproj -- --foundations` to reproduce the focused navigation, migration, scale-setup and remote settlement cases. For the earlier Huge run, resume with `dotnet run --project Tests/SimulationChecks.csproj -- --campaign --resume .tools/m1-huge-checkpoints/day-000011.json --days 15 --compare`. Checkpoints are machine-local verification files. On another checkout, regenerate with `--seed 2412 --size Huge --nations 20 --days 15 --all-ai --checkpoint .tools/m1-huge-checkpoints --compare`.

The longer 20-nation diplomacy run started from seed 2412 with normal five-person openings. The day 121 checkpoint contains 13,440 ticks, 1,212 citizens, 20 settlements, 13 atlas snapshots and 3,556 events. The file is 3,915,325 bytes. This is five elapsed campaign years of a 1,000-year target. The current build continued from that checkpoint for 224 ticks, matched both daily save/reload checks, and reached 1,228 citizens. The measured p95 was 56.258 ms across 44 samples, with other verification processes running. To resume toward the target from this checkpoint, run `dotnet run --project Tests/SimulationChecks.csproj -- --campaign --resume .tools/endurance-v19/day-000121.json --days 23880 --checkpoint .tools/endurance-v19-resumed --checkpoint-every 30`. Use `--days 2 --compare` for a short reproducibility check. To recreate from the beginning, use `--seed 2412 --size Huge --nations 20 --days 24000 --all-ai --diplomacy --checkpoint .tools/endurance-v19 --checkpoint-every 30`.

The same continuous run also checkpointed day 271 (`.tools/endurance-v19/day-000271.json`) at tick 30,240, with 1,363 citizens, 6,727 events and 28 atlas frames. That checkpoint is 5,808,025 bytes and represents 11 years and six elapsed days. Resume from it with `--days 23730` to target 1,000 years. The 0.10.1 synthetic 5,000-person stress check ran 224 ticks in 14.41 seconds with a 52.728 ms median and a 123.987 ms p95 across 44 samples. The preceding schema 19 check ran 224 ticks in 31.43 seconds, with a 49.309 ms median and a 329.224 ms p95. Both jobs overlapped other workloads. The final p95 still exceeds the 4× budget.

The schema 20 build also resumed the day 271 save, matched two daily save/reload checks, and advanced to 1,370 citizens. The continuous schema 19 run reached day 331, tick 36,960, with 1,502 citizens, 7,199 events and 34 atlas frames in `.tools/endurance-v19/day-000331.json` (6,377,167 bytes). Use `--days 23670` when resuming from day 331 to target 1,000 elapsed years.

The 0.10.2 suite verified a loaded voyage to a detached island, a hostile blockade that preserved both cargo and passengers, peace lifting that blockade, and the same colonists constructing a working port. A seed 42 three-nation Archipelago campaign with diplomacy ran 120 days from the normal five-person openings and ended with 120 residents. All three AI nations independently launched crewed coastal scouts. The chronicle recorded 71 completed scout voyages. The Windows x64 export passed the graphical smoke test, and the pier and vessel were inspected together in a 1440×900 harbour render.

The continuous Huge run reached day 391, tick 43,680, with 1,593 citizens, 7,576 events and 40 atlas frames. `.tools/endurance-v19/day-000391.json` is 6,863,656 bytes and represents 16 years and six days elapsed. To continue from this checkpoint toward the target, use `--resume .tools/endurance-v19/day-000391.json --days 23610 --checkpoint .tools/endurance-v19-resumed --checkpoint-every 30`.

The 0.10.2 build ran a fresh 20-nation Huge scenario with day-by-day save/reload comparisons for 15 days. It advanced 1,680 ticks in 11.52 seconds, grew from 100 to 218 residents and measured median 2.174 ms and p95 6.628 ms across 336 samples.

The continuous schema 19 Huge run completed 730 elapsed days, or 30 campaign years and ten days. It began with 20 AI nations and 100 citizens and ended on day 731 with 1,126 citizens in seven surviving nations. It advanced 81,760 ticks in 3,122.57 wall seconds while development and verification continued. Its median tick was 25.255 ms and p95 was 112.001 ms over 16,352 samples. The report is `.tools/endurance-v19/result.json`. The latest periodic checkpoint is `.tools/endurance-v19/day-000721.json` (7,710,275 bytes). Starting from that checkpoint, `--days 23280` reaches the 1,000-year target. Schema 22 also loaded the schema 19 day 691 checkpoint and matched both daily reload checks through day 693. The resumed run writes its terminal checkpoint even when the final day falls between intervals.

Release 0.10.3 adds schema 22 occupation, unrest, archived citizens, engagements and spectator options. Focused fixtures verified the full Dominion countdown from military occupation, negotiated relief, deterministic battle records, inheritance, Scientific Leadership, Prosperity and a shared Diplomatic Union result. Windows graphical smoke passed at 1280×720. The 0.10.4 graphical smoke also closed without the earlier ObjectDB warning after audio teardown and fog-node cleanup. Headless smoke passes and still reports a WAV playback instance during exit. The 1,000-year endurance target and full milestone acceptance remain open.

The migrated day 693 save lives at `.tools/v22-latest-resume/day-000693.json`. Its 70 sampled maps use 197,346 compressed border bytes across the archive. A twelve-decode sample of each of days 1, 351 and 691 averaged 0.200, 0.036 and 0.024 ms respectively, including the first-sample warmup. These measurements cover decoding only. Resume this schema 22 checkpoint with `--days 23308` to reach the 1,000-year target, or resume the later schema 19 checkpoint at day 721 with the command above to continue the established scenario.

Start the next implementation pass with route and economy profiling from a high-population checkpoint. Then work through the next-change column in dependency order. Keep tests for formation-through-gate travel, physical cargo and tax conservation, out-of-sight history, legacy resources, and every completed victory running while implementing settlement restructuring, siege, migration, territorial peace terms, political successor states, autonomous cargo fleets and passenger rail.
