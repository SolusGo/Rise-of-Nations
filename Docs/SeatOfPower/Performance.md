# The Seat of Power • Windows verification

## 0.18.8 Windows release

### Building and ground detail

The [new roofs and gables](Playing.md#buildings-and-terrain) share the building mesh. Removing hidden tile faces leaves room for timber braces and louvres. In the first Age, the highest detail town hall went from 21,038 to 20,966 triangles. Houses went from 8,500 to 8,472 and warehouses from 6,752 to 6,708. Each shell still uses a single surface. Construction and repairs use one scaffold mesh per site in place of six separate pieces.

The ground shader reads stone colour, joints and slopes together. The extra shared 512×512 RGBA texture takes about 1.33 MiB including mipmaps. It replaces a second sample of the gravel texture, keeping the detailed terrain path at nine texture reads. Dirt roads now shade their wheel tracks directly on the existing road surface.

### Windows comparison

Both versions ran on a Radeon RX 5700 XT at 1440×900, full render scale, Compatibility renderer, VSync off and muted audio. Every 14-second run used the same camera path, a new Godot profile and the normal processor count. The driver cache remained intact. The town tests used a paused copy of a 4,525-citizen campaign to isolate drawing costs. The skirmish ran at 1× in a 1,000-citizen world. The 4× battle staged 2,500 troops on each side.

The table uses a 60 FPS limit. Map preparation happens before the timed run. With dynamic detail enabled, the game now prepares a wide view as well as the closer ones during loading. First zoom is the worst frame in the initial zoom phase. Input measures synthetic pointer motion until the corresponding draw is committed, excluding hardware and display latency.

| Scene | Version | Map prep | Mean FPS | First zoom | Frame p95 | Longest frame | Over 50 ms | Input p95 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Town, High | 0.18.7 | 2.75 s | 60.00 | 16.83 ms | 16.68 ms | 16.83 ms | 0 | 4.90 ms |
| Town, High | 0.18.8 | 2.93 s | 60.00 | 17.29 ms | 16.68 ms | 17.29 ms | 0 | 4.67 ms |
| Town, Ultra | 0.18.7 | 2.47 s | 60.00 | 16.79 ms | 16.68 ms | 16.79 ms | 0 | 3.48 ms |
| Town, Ultra | 0.18.8 | 2.65 s | 60.00 | 17.05 ms | 16.72 ms | 17.07 ms | 0 | 4.81 ms |
| Skirmish, High | 0.18.7 | 2.01 s | 60.01 | 16.94 ms | 16.68 ms | 29.91 ms | 0 | 2.42 ms |
| Skirmish, High | 0.18.8 | 2.22 s | 60.01 | 16.82 ms | 16.72 ms | 32.58 ms | 0 | 2.76 ms |
| Battle, High | 0.18.7 | 1.86 s | 60.01 | 18.34 ms | 16.72 ms | 31.59 ms | 0 | 7.23 ms |
| Battle, High | 0.18.8 | 2.10 s | 60.00 | 28.02 ms | 16.71 ms | 33.37 ms | 0 | 8.55 ms |

At the default frame limit, all four 0.18.8 runs averaged 60 FPS and no frame exceeded 34 ms. The High and Ultra town runs each peaked at 2,713 draw calls, down from 2,733. Map preparation took an extra 0.17 to 0.25 seconds in these tests. Both battle runs recorded 2,171 strikes, up to 5,005 people visible and an average simulation speed of 3.99×.

### The first field

An earlier test build produced a 144 ms frame at tick 102 of the skirmish. A trace showed the first farm switching to its field and wheat meshes. The loading screen now draws both meshes with their actual vertex colours and materials under two lighting conditions. The final skirmish peaked at 17.53 ms in that last camera phase. An earlier build also took 18.23 seconds to prepare the High town once and 2.62 seconds on a repeat. The 2.93 seconds above is the final build. The cause of the 18.23-second load is uncertain.

### Sustained play

The longer 28-second battle selected 300 troops on High. It averaged 59.96 FPS at 3.995× with seven autosave captures. Frame time reached 16.87 ms at the 95th percentile and peaked at 39.10 ms. All 168 input probes reached a committed draw, with a 95th percentile of 15.65 ms. No saves remained queued at exit.

The High town test with a 240 FPS limit averaged 205.64 FPS in 0.18.7 and 208.66 FPS in the final 0.18.8 build. Both had a single frame above 50 ms. The slowest frames were 83.56 and 50.85 ms, respectively. Two earlier comparisons using the same shaders gave mixed results depending on run order. These short tests describe this machine and workload. They cannot establish identical performance on other systems.

In a second back-to-back 4× battle, both versions reached a 16.71 ms frame time at the 95th percentile. Input at the same percentile increased from 8.94 to 9.97 ms across 84 samples per run. In both versions the longest frame coincided with the first dawn autosave. Its duration went from 33.78 to 40.09 ms. Of that frame, the interval between the renderer’s pre-draw and post-draw signals took 1.81 ms in 0.18.7 and 1.56 ms in 0.18.8.

### Repeating the skirmish and battle tests

To run the synthetic camera checks from the repository root with both games closed, use the following commands. Each run creates disposable profiles. For the real campaign replay, use a copy of the same save in both versions.

```powershell
./Tests/Measure-Battlefield.ps1 -Build 0.18.7 -FirstZoom
./Tests/Measure-Battlefield.ps1 -Build 0.18.8 -FirstZoom
```

## 0.18.7 Windows release

### What moved to map loading

When citizen or building detail is High or Ultra, the game draws the map at several zoom levels under the [loading screen](Playing.md#preparing-the-map). The clock stays paused. The renderer prepares the close models, grass, crop, rank, impact, smoke and selection materials with daylight and local lighting before restoring the camera and time of day. The graphics settings, mesh detail and distance thresholds are unchanged.

Large campaigns can take an autosave thumbnail in a quiet frame up to four simulation ticks before the scheduled dawn at 4×. At eight ticks per second this is about 125 ms of play. The saved world still comes from the exact dawn tick. The snapshot can copy independent ranges of citizens concurrently, including on machines where .NET has just three logical processors available.

### First zoom with an empty game cache

The two Windows x64 installations ran sequentially on a Radeon RX 5700 XT using the Compatibility renderer, 1440×900 resolution, full render scale, muted audio, VSync off, a 60 FPS cap and the normal processor count. Each 14-second run started with an empty Godot profile. The system graphics driver cache was left intact. The town scene places a skirmish in a 1,000-citizen world. The 4× battle stages 2,500 troops on each side and reached 5,005 people in view.

**Map prep** measures the additional opening draws separately from gameplay. The zoom column shows the longest frame during the first zoom phase. Input measures synthetic pointer motion through the corresponding committed draw. The measurement excludes mouse polling and monitor latency.

| Scene | Version | Map prep | Mean FPS | First zoom | Frame p95 | Longest frame | Over 50 ms | Input p95 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Town, High, 1× | 0.18.6 | — | 59.27 | 94.21 ms | 16.68 ms | 94.21 ms | 3 | 2.52 ms |
| Town, High, 1× | 0.18.7 | 2.33 s | 60.01 | 16.78 ms | 16.69 ms | 31.62 ms | 0 | 2.55 ms |
| Battle, High, 4× | 0.18.6 | — | 59.06 | 238.88 ms | 16.69 ms | 238.88 ms | 1 | 7.37 ms |
| Battle, High, 4× | 0.18.7 | 1.93 s | 60.01 | 20.22 ms | 16.71 ms | 32.94 ms | 0 | 7.26 ms |
| Town, Ultra, 1× | 0.18.7 | 3.84 s | 60.00 | 23.53 ms | 16.69 ms | 31.01 ms | 0 | 2.48 ms |

Each 14-second High battle recorded 2,171 strikes. The new build sustained 3.99× speed. An additional pair of runs using the same game assembly as the export measured 16.76 ms for the first town zoom and 18.24 ms for the first battle zoom. Their longest frames were 31.88 ms and 31.19 ms. These short runs measure this PC and these scenes. They cannot establish a maximum frame time for every campaign.

### Selection during an autosave

The 42-second test used the High preset and selected 300 soldiers as the camera returned to the battle at dawn. The slowest frame took 49.34 ms, including 2.28 ms between the pre-draw and post-draw signals. A development build without the selection and combat material preparation spent 91.11 ms between the same signals on that frame. The final run averaged 59.94 FPS, processed 252 input samples and finished 11 autosave captures. No frame exceeded 50 ms.

This synthetic battle reached zero population and stopped at tick 1,232. The 42-second average of 3.67× includes the result screen. The run recorded no throttling or pending ticks. A separate 28-second run with the same settings ended before elimination. It averaged 3.99× and 59.94 FPS across 7 saves, with a 16.71 ms 95th percentile frame and a 46.72 ms longest frame.

### Repeating the first zoom check

Run these commands on an idle Windows desktop with both builds installed. The test runs offscreen, uses temporary profiles for each scene and writes its reports to a unique folder under `.tools`. Each report includes `openingViewMs`, phase timings, long frames, autosave activity and input samples.

```powershell
./Tests/Measure-Battlefield.ps1 -Build 0.18.6 -FirstZoom
./Tests/Measure-Battlefield.ps1 -Build 0.18.7 -FirstZoom
```

For the extended battle, use a fresh disposable profile as in [release checks](Testing.md#0187-windows-release). Change `--seconds=28` to `--seconds=42` to include the final result screen.

```powershell
$game = '.tools/seat-0187-final/SOVEREIGN.console.exe'
& $game --windowed --position '-7000,-4000' --resolution 1440x900 --audio-driver Dummy --max-fps 60 --disable-vsync -- `
    --frame-benchmark --benchmark-camera-path --benchmark-continuous --benchmark-battle --benchmark-player `
    --benchmark-selection --benchmark-input --benchmark-preset=2 --field-size=2500 --citizens=5000 `
    --seconds=28 --speed=4 "--output=$env:TEMP/battle-selection.json"
```

## 0.18.6 Windows release

[Citizens and soldiers](Playing.md#citizens-and-soldiers) use shared, indexed meshes for close views. The lighting follows the motion of distant soldiers using normals attached to their joints. The four crowd meshes still use 452 vertices and 632 triangles in total. The existing distance thresholds and level of detail settings stay in effect.

### Matched graphics runs

The Windows x64 builds ran in alternating order on a Radeon RX 5700 XT at 1280×800 with a 60 FPS cap, muted audio and synthetic pointer events. Each run lasted 14 seconds and used a moving camera, a staged battle and an existing graphics cache. The same headless release check ran in the background for both builds. The last two rows used 2,500 troops on each side, reached 5,005 visible people and sustained 3.99× simulation speed.

| Scene | Version | Mean FPS | 95th percentile frame | Longest frame | Frames over 50 ms | 95th percentile input to committed draw |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 1,000 citizens, High, 1× | 0.18.5 | 59.73 | 16.69 ms | 52.31 ms | 1 | 4.07 ms |
| 1,000 citizens, High, 1× | 0.18.6 | 59.74 | 16.69 ms | 48.77 ms | 0 | 4.53 ms |
| 1,000 citizens, Ultra, 1× | 0.18.5 | 59.64 | 16.69 ms | 50.55 ms | 1 | 4.18 ms |
| 1,000 citizens, Ultra, 1× | 0.18.6 | 59.58 | 16.69 ms | 51.99 ms | 2 | 4.00 ms |
| 5,000 troops, High, 4× | 0.18.5 | 56.91 | 23.27 ms | 94.37 ms | 4 | 31.04 ms |
| 5,000 troops, High, 4× | 0.18.6 | 58.26 | 21.97 ms | 82.33 ms | 3 | 22.32 ms |

The results show similar steady frame times on this machine. A single pair of short runs cannot establish a speedup. The input measurement covers the game's response through draw submission. Physical mouse latency, monitor refresh and GPU execution time remain unmeasured.

The first camera passes showed stalls. High peaked at 648 ms on 0.18.5 and 1,172 ms on 0.18.6. Ultra peaked at 487 ms and 810 ms respectively. The 0.18.6 first runs overlapped other tests, including compilation, so those peaks do not isolate the effect of the new models. Neither game maintained a constant 60 FPS in the 4× battle.

### Final runs without other game tests

The installed 0.18.6 build repeated the same camera paths after the other checks finished. The 1× runs had no frames over 50 ms. The first 4× run had three, including a 76.51 ms frame.

| Scene | Mean FPS | 95th percentile frame | Longest frame | Frames over 50 ms | 95th percentile input to committed draw |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1,000 citizens, High, 1× | 59.74 | 16.71 ms | 47.07 ms | 0 | 3.61 ms |
| 1,000 citizens, Ultra, 1× | 59.77 | 16.71 ms | 49.96 ms | 0 | 4.34 ms |
| 5,000 troops, High, 4×, first repeat | 58.59 | 21.19 ms | 76.51 ms | 3 | 16.42 ms |
| 5,000 troops, High, 4×, second repeat | 58.72 | 21.77 ms | 48.87 ms | 0 | 19.46 ms |

### Reproducing the scene

Use a disposable Windows profile. For the Ultra pass, change the preset to 3. For the large battle, use preset 2, replace `--speed=1 --citizens=1000` with `--speed=4 --citizens=5000 --field-size=2500` and choose a separate output file.

```powershell
$game = '.tools/seat-0186-final/SOVEREIGN.console.exe'
& $game --windowed --resolution 1280x800 --audio-driver Dummy -- --frame-benchmark --benchmark-camera-path --benchmark-continuous --seconds=14 --speed=1 --citizens=1000 --benchmark-battle --benchmark-input --benchmark-preset=2 "--output=$PWD/high.json"
```

The [4× headless replays](Testing.md#0186-windows-release) reproduced the prior version’s [320-tick battle](PlayerSpeeds0181.csv) and [960-tick campaign](#0183-windows-release) results. The battle reached 5,003 visible people. Both campaign runs reached the same final state with pointer intervals of 10 and 11 frames.

## 0.18.5 Windows release

[Play 0.18.5](../../Play%20SOVEREIGN%200.18.5.cmd) to use the [new lighting and materials](Playing.md#lighting-and-materials). The opening draw now prepares shared tree and character models and the materials for armour, cloth and ground shadows. The game still selects the visible models by distance.

The final preview used the same game assembly and rendering assets as the [Windows release](Testing.md#0185-windows-release). Each 14-second run followed a moving camera through a staged battle in a 1,000-citizen world. The tests used an AMD Radeon RX 5700 XT at 1280×800, 1× speed, a 60 FPS cap, muted audio and synthetic pointer events.

| Preset | Mean FPS | 95th percentile frame | Longest frame | Frames over 50 ms |
| --- | ---: | ---: | ---: | ---: |
| High | 60.0 | 16.72 ms | 31.2 ms | 0 |
| Ultra | 60.0 | 16.68 ms | 29.4 ms | 0 |

An earlier build stalled for 469 ms on High and 927 ms on Ultra during the first zoom. Repeating the test before the loading change brought those peaks down to 60 ms and 64 ms. The final tests used an existing graphics cache. A fresh driver cache, other resolutions and sustained large battles may give different results.

The installed executable passed three headless 4× replays. The battle reached 5,003 visible people and reproduced the [320-tick result](PlayerSpeeds0181.csv). Both campaign replays reached the same [960-tick result](#0183-windows-release), including the run with a different pointer interval. All 19 sampled dawn commands received a response and completed. These replay checks cover simulation and command handling. Display and physical mouse latency remain unmeasured.

## 0.18.4 Windows release

[Play 0.18.4](../../Play%20SOVEREIGN%200.18.4.cmd) opens [0.18.4](Testing.md#0184-windows-release). Nearby buildings and the instanced grass shader are prepared on the opening draw to reduce the first zoom delay. The game prepares at most 12 nearby building designs during this step.

The final preview ran a 14-second camera path on Windows with an AMD Radeon RX 5700 XT at 1280×800. The tests used 1,000 citizens, a staged battle, 1× speed, a 60 FPS cap, muted audio and synthetic pointer events. The release has the same game assembly and rendering assets.

| Preset | Mean FPS | 95th percentile frame | Longest frame | Frames over 50 ms |
| --- | ---: | ---: | ---: | ---: |
| High | 60.0 | 16.76 ms | 35.9 ms | 0 |
| Ultra | 60.0 | 16.76 ms | 32.8 ms | 0 |

Before loading the nearby models and grass shader early, two Ultra runs peaked at 264 ms and 272 ms on the first zoom. These short measurements cover this camera path only. Long campaigns, larger battles and physical input latency require separate measurements.

The installed 0.18.4 build also ran headless 4× replays. The 320-tick battle matched the [earlier reference](PlayerSpeeds0181.csv) and showed 5,003 people at peak. Both 960-tick campaign runs matched the [0.18.3 campaign result](#0183-windows-release), including the run with a different pointer interval. All nine sampled dawn inputs in each campaign and both in the battle received a response and completed. These replays measure simulation and input handling separately from the Windows graphics tests.

## 0.18.3 Windows release

[Play 0.18.3](../../Play%20SOVEREIGN%200.18.3.cmd) opens the [0.18.3 installation](Testing.md#0183-windows-release). It retains the 60 FPS default with VSync off. The [live Windows measurements below](#preview-h-on-windows) were taken on 0.18.2 preview H. The 0.18.3 replays check simulation and input handling headlessly. They do not measure display or mouse latency.

The installed game completed 320 battle ticks with 5,000 soldiers and 960 ticks of the copied campaign at 4×. All 10 sampled dawn commands gave a receipt and completed. Repeating the campaign with a different pointer interval produced the same final state. The battle matched the earlier [4× reference](PlayerSpeeds0181.csv).

The campaign changed from 0.18.2 because people walking past a workplace can now use the space where an indoor worker will reappear. Replacing only `Core/Movement.cs` with its 0.18.2 version in an isolated simulation build reproduced the old state. The release simulation build reproduced the new state. Both matched the corresponding Windows replays after 960 ticks.

| Campaign | Final state SHA-256 |
| --- | --- |
| 0.18.2 | `EAB73548734DFEF799BDA38221BFA653121EFF7F28CD233FE46A78C79B2E4A23` |
| 0.18.3 | `150D83E0BA011E85965713F70A1B2984A7A19A89B57F889296AFD40DDB0E06AA` |

## 0.18.2 Windows release

[Play 0.18.2](../../Play%20SOVEREIGN%200.18.2.cmd) opens the [0.18.2 release](Testing.md#0182-windows-release) with the regular campaign library. The Windows executable defaults to the 60 FPS cap and VSync setting used in the tests below. Saved frame limits still apply. [Preview H](../../Play%20SOVEREIGN%200.18.2%20Dev.cmd) keeps a separate settings profile and uses the shared nation library.

### Preview H on Windows

[Final measurements](LiveWindows0182h.csv) cover all five timed runs on a Radeon RX 5700 XT at 1440 × 900, High detail, full render scale and dummy audio. Each process used a separate profile and a three-second warm-up. The 60-second campaign began with 4,525 residents. Battles ran for 45 seconds at 1× and 22 seconds at 4× with 5,000 soldiers and 300 selected.

Day time measures the interval until a new day is available, including the frames drawn during an update. Input time starts with an in-game pointer event and ends after the first draw of the updated scene. It excludes mouse hardware and display scanout. The game can show feedback before a queued command takes effect.

| Settings | Scenario | Speed | Median day (ms) | FPS | Frame P95 (ms) | Frame P99 (ms) | Worst frame (ms) | Frames over 50 ms | Input P95 (ms) | Worst input (ms) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| H | Campaign 4× | 4.002× | 100.1 | 59.6 | 20.5 | 24.4 | 42.8 | 0 / 3578 | 14.3 | 144.3 |
| H repeat | Campaign 4× | 4.000× | 124.8 | 59.5 | 21.3 | 25.4 | 47.9 | 0 / 3568 | 31.5 | 135.1 |
| H | Battle 4× | 3.992× | 53.6 | 56.8 | 26.7 | 31.4 | 55.7 | 2 / 1251 | 33.5 | 48.2 |
| H repeat | Battle 4× | 3.992× | 49.4 | 57.9 | 24.9 | 30.7 | 48.2 | 0 / 1275 | 34.4 | 73.8 |
| H | Battle 1× | 0.997× | 36.2 | 59.9 | 19.2 | 23.5 | 40.5 | 0 / 2698 | 14.0 | 32.5 |

All 1,238 synthetic motion samples reached a committed draw. Both autosaves finished. The two campaigns and the first 4× battle ended with one tick still due. The other runs had none. No run discarded simulation time. Two of 12,370 frames exceeded 50 ms and none exceeded 100 ms. In 4× battles the longest training and casualty batch was 6.1 ms, down from 31.7 ms in the default-priority comparison on E.

**Remaining variation.** The 635.6 ms stall did not recur. The longest 4× battle frame took 55.7 ms and the longest battle draw interval was 16.7 ms. Across the two campaigns the longest day took 188.4 ms to publish and one input took 144.3 ms to reach a committed draw. The 4× frame P95 is still above the 20 ms target. The short runs do not establish that all driver or runtime stalls are gone.

### How the game handles a long frame

* **Casualties.** A list of deaths shares a single lookup for surviving children in the same nation. Estates still go to the eligible heirs in ID order. Every eight deaths, the game can yield between complete records if the current frame has run out of time. National reviews have additional stopping points.
* **The first autosave.** On entering a large playable map with at least 1,000 residents, the game collects the temporary population used to rehearse the next day. This moves collection work to loading. A save still copies a complete world and the writer verifies it before publication.
* **Input and catch-up.** After a frame of 100 ms or longer, motion can receive one frame before another update starts. A second motion cannot repeatedly postpone the next update. At 4× and eight ticks per simulated second, the queue holds up to 32 ticks. The per-frame limit remains 24, with separate time limits for drawing and input. Slowing down preserves already accepted ticks.
* **Dawn.** A large formation can continue an unfinished day during a draw. The main thread limits a resumed dawn slice to 8 ms when the clock is close and no order is waiting. Rendering always sees a completed world.

### The 636 ms outlier

[Preview E](LiveWindows0182e.csv) recorded a 635.59 ms frame in its second 4× battle. The pre-draw signal arrived at 15.89 ms and post-draw at 635.33 ms. There was no recorded garbage collection pause in that frame. The longest simulation handoff in the entire run was 1.77 ms. These signals locate the wait within the draw interval. They cannot distinguish graphics driver, GPU and OS scheduling time. E discarded 0.182 seconds of elapsed time at the old queue limit. A later comparison on G informed the launcher change below.

A deterministic check supplies 635.6 ms of elapsed time with 9.5 ticks already owed. That reproduces roughly 29.84 ticks of demand. It checks that the clock accepts all of it, that pointer movement gets one frame, that more movement cannot starve the clock and that a switch to 1× retains the debt. This exercises recovery without sleeping or stalling the user's display.

### Windows comparison

[Measurements from F and G](LiveWindows0182fg.csv) cover all eleven timing runs before the spectator fix. F added the casualty changes. G added the collection on load, the new catch-up limit, pointer priority after a stall, a smaller dawn budget and draw diagnostics. H clears the old Log button and portrait references on HUD replacement.

With default VSync on G, the 4× battle spent a median of 14.83 ms between draw signals. In two runs with VSync disabled and a 60 FPS cap, this fell to 2.80 and 2.76 ms. Battle input P95 fell from 45.5 ms to 29.2 and 31.3 ms. Campaign input P95 fell from 43.2 ms to 20.2 and 13.6 ms. The dev launcher applies the two options to the process. Disabling VSync can cause tearing. For preview H, set `SOVEREIGN_USE_VSYNC=1` before starting the dev launcher. For the release, see [Display settings](Playing.md#display-settings).

The first 4× campaign on F had a 146.17 ms frame with 124.50 ms of runtime pauses. G collected the disposable rehearsal during loading. The two G runs with the dev launch settings had worst campaign frames of 97.35 and 46.20 ms. These runs differ in rendering time and background load, so the measurements do not isolate the effect of collection alone.

### Changes in E

* At 4×, large maps reserve time for drawing when the recent render cost reaches 9 ms. This adjustment leaves daily publication, queued orders and catch-up work alone when two or more ticks are due. Selected units can change without rebuilding the portrait controls for the same layout.
* The road, staffing and promotion checks allocate less temporary data. In isolated .NET replays, managed allocations fell from 477.41 to 271.06 MiB across 960 campaign ticks and from 157.48 to 30.79 MiB across 320 battle ticks. These figures measure cumulative allocations during the simulation. They exclude the renderer and do not measure peak memory.
* When a campaign has at least eight nations and the runtime sees at least six logical processors, autosaves copy the nations on a worker while the owner copies the other records. All reads finish before the live simulation resumes.

### Earlier Windows results for preview D

The two 4× campaigns crossed 17 day boundaries each. Median time to publish a new day fell from 147–155 ms on 0.18.1 to 79–114 ms. The two 4× battles kept up with the clock, with 46–55 ms worst frames. Performance varied between launches. The first 4× battle on D took longer to respond to input than the fastest 0.18.1 run.

| Build | Scenario | Speed | Median day (ms) | FPS | Frame P95 (ms) | Worst frame (ms) | Frames over 33 ms | Input P95 (ms) | Worst input (ms) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.18.1 | Campaign 4× | 3.998× | 147.4 | 46.9 | 29.8 | 63.7 | 39 / 2,816 | 42.5 | 210.1 |
| 0.18.1 repeat | Campaign 4× | 3.997× | 155.3 | 43.4 | 30.5 | 60.8 | 51 / 2,603 | 44.1 | 208.3 |
| D | Campaign 4× | 3.999× | 113.9 | 50.2 | 28.5 | 82.7 | 23 / 3,013 | 22.5 | 132.4 |
| D repeat | Campaign 4× | 4.001× | 78.8 | 59.6 | 23.7 | 38.1 | 3 / 3,576 | 13.9 | 80.0 |
| 0.18.1 | Battle 1× | 0.997× | 34.2 | 55.0 | 27.1 | 136.6 | 19 / 2,478 | 28.4 | 133.9 |
| D | Battle 1× | 0.997× | 37.9 | 58.4 | 24.8 | 61.5 | 6 / 2,627 | 19.3 | 45.0 |
| 0.18.1 | Battle 4× | 3.994× | 34.3 | 52.5 | 27.0 | 49.7 | 6 / 1,155 | 18.8 | 47.8 |
| 0.18.1 repeat | Battle 4× | 3.992× | 59.1 | 39.9 | 36.4 | 78.0 | 98 / 878 | 48.3 | 69.3 |
| D | Battle 4× | 3.994× | 45.9 | 45.0 | 32.6 | 55.4 | 40 / 991 | 38.4 | 51.6 |
| D repeat | Battle 4× | 3.993× | 31.6 | 58.2 | 24.1 | 46.2 | 2 / 1,281 | 14.8 | 26.0 |

[0.18.2 measurements](LiveWindows0182.csv) include the diagnostic builds A–C. The 1× diagnostic on A was shortened to 16 seconds. The table compares the five full runs of D with [the five recorded runs of 0.18.1 J](LiveWindows0181j.csv). These are short tests on one Radeon RX 5700 XT at 1440 × 900, High detail, full scale, 60 FPS cap and dummy audio. Each process warmed up for three seconds. A 60-second campaign used a copy of a 4,525-citizen save. The 45-second 1× battle and 22-second 4× battle each started with 5,000 soldiers, 300 selected. Run order and driver caches can affect timings.

Day time includes all pauses until publication. Input measures simulated pointer motion every tenth frame until the first updated scene finishes drawing. It excludes the physical device and display. All 1,150 samples on D completed. No simulation time was discarded. One campaign ended with one tick due and all other runs ended with zero. Both campaign autosaves finished.

**Remaining stalls.** Six of the 11,488 frames exceeded 50 ms. The slowest campaign frame took 82.7 ms, including 68.4 ms between draw signals. An autosave frame reached 73.9 ms. The longest wait for a committed pointer update was 132.4 ms. A command can get immediate visual feedback while it waits for a whole tick to finish.

### Changes and checks

* More suspended simulation jobs can run during a draw. The simulation still returns to the owner before strikes, missile impacts and final publication. The longest battle day on D took 67.4 ms at 4×.
* A's first mass selection took 171.5 ms at 1×. D prepared materials at map load and drew that selection in 41.8 ms. B spent up to 56.8 ms preparing buildings in the 4× battle when a house reached its structure stage. D kept that work below 6 ms in the first 4× run.
* Movement uses the conservative terrain check on the final route sample. Scouting retains separate terrain and detection states in one byte. Four scheduling modes produced identical final saves for both the campaign and the battle. All 765 annual government audit rows matched the previous release.
* The input checks compared all 5,010 citizen locations against Godot's projection on three passes. Every difference was under 0.01 pixel. [Testing instructions](Testing.md) cover the windowed measurements and headless replays.

## 0.18.1 Windows replays

### Live Windows results

**Preview J** completed both 4× campaigns and both 4× battles at 3.992–3.998× with no time discarded. Compared with G, both campaigns finished a typical day sooner. Both 4× battles had fewer long frames and shorter waits between pointer motion and a completed draw. The 1× battle still had a slow second frame and a higher input P95.

A 4× campaign and two large battles ran in separate Windows processes on a Radeon RX 5700 XT. The campaigns used the same private checkpoint. All windows used 1440 × 900, High detail at full scale, a 60 FPS cap and dummy audio. The campaign ran for 60 seconds with 4,525 citizens at the checkpoint. Each battle began with 5,000 soldiers and a selection of 300. The 1× battle ran for 45 seconds and the 4× battle ran for 22 seconds. Each test had three seconds of warm-up. The campaign continued to advance during warm-up.

A pointer motion goes into the game's own viewport every tenth frame. Input time includes the wait for the first updated scene to finish drawing. It excludes the physical device and display. When several events share a draw the timer starts with the first. Day time includes gaps between slices. All table timings are in milliseconds. P95 is the 95th percentile.

The Windows release uses the same game assembly as J. The timings below were collected before packaging. G was the previous development launcher build. H and I were intermediate builds. J adds early filtering of hidden activity. The [measurement file](LiveWindows0181j.csv) contains every completed run and the assembly hash of each package. The first three sets ran in order G, H, I. The two 4× workloads then ran on I and G in reverse order. J ran the same three tests and repeated the 4× pair. These are short Windows runs on one computer. Load and startup effects can influence individual results.

| Build | Test | Speed | Time lost (s) | Median day | FPS | Frame P95 | Worst frame | Frames >33 / total | Median input | Input P95 | Worst input |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| G | Campaign 4× | 3.9955× | 0.000 | 169.7 | 42.4 | 30.7 | 72.2 | 48 / 2,547 | 20.2 | 56.8 | 180.7 |
| H | Campaign 4× | 3.9967× | 0.000 | 184.7 | 46.0 | 29.5 | 57.7 | 39 / 2,759 | 14.3 | 54.6 | 207.6 |
| I | Campaign 4× | 4.0000× | 0.000 | 169.5 | 45.4 | 30.0 | 70.3 | 48 / 2,725 | 14.9 | 59.5 | 209.7 |
| I repeat | Campaign 4× | 3.9971× | 0.000 | 195.6 | 42.8 | 30.7 | 107.1 | 52 / 2,567 | 17.7 | 56.2 | 173.6 |
| G repeat | Campaign 4× | 3.9943× | 0.000 | 173.5 | 42.2 | 31.0 | 147.3 | 57 / 2,531 | 20.7 | 79.9 | 179.3 |
| J | Campaign 4× | 3.9975× | 0.000 | 147.4 | 46.9 | 29.8 | 63.7 | 39 / 2,816 | 14.1 | 42.5 | 210.1 |
| J repeat | Campaign 4× | 3.9967× | 0.000 | 155.3 | 43.4 | 30.5 | 60.8 | 51 / 2,603 | 15.3 | 44.1 | 208.3 |
| G | Battle 1× | 0.9972× | 0.000 | 82.6 | 51.8 | 28.6 | 72.2 | 25 / 2,332 | 17.3 | 25.4 | 83.5 |
| H | Battle 1× | 0.9971× | 0.000 | 57.7 | 49.7 | 29.0 | 150.1 | 23 / 2,237 | 17.6 | 27.3 | 147.2 |
| I | Battle 1× | 0.9971× | 0.000 | 63.2 | 56.7 | 26.2 | 138.0 | 13 / 2,552 | 15.2 | 21.8 | 135.2 |
| J | Battle 1× | 0.9969× | 0.000 | 34.2 | 55.0 | 27.1 | 136.6 | 19 / 2,478 | 14.7 | 28.4 | 133.9 |
| G | Battle 4× | 3.9340× | 0.267 | 59.8 | 34.6 | 39.3 | 85.0 | 106 / 762 | 25.4 | 64.7 | 91.0 |
| H | Battle 4× | 3.9840× | 0.000 | 55.0 | 35.9 | 38.7 | 85.3 | 121 / 790 | 25.7 | 56.8 | 75.9 |
| I | Battle 4× | 3.9943× | 0.000 | 32.5 | 51.4 | 27.8 | 107.6 | 13 / 1,131 | 13.4 | 29.9 | 74.7 |
| I repeat | Battle 4× | 3.9926× | 0.000 | 62.3 | 40.0 | 37.0 | 76.5 | 91 / 881 | 20.9 | 58.5 | 73.3 |
| G repeat | Battle 4× | 3.9787× | 0.000 | 85.5 | 33.4 | 39.6 | 86.9 | 156 / 736 | 30.3 | 64.4 | 83.9 |
| J | Battle 4× | 3.9940× | 0.000 | 34.3 | 52.5 | 27.0 | 49.7 | 6 / 1,155 | 12.5 | 18.8 | 47.8 |
| J repeat | Battle 4× | 3.9922× | 0.000 | 59.1 | 39.9 | 36.4 | 78.0 | 98 / 878 | 20.2 | 48.3 | 69.3 |

**Campaign results**

Each J run crossed 17 day boundaries. Median time to finish a day fell from 169.7 and 173.5 ms on G to 147.4 and 155.3 ms on J. The corresponding median work times fell from 135.8 and 137.0 ms to 114.6 and 120.1 ms. Time recorded in civilian work includes waits for the main thread. It totalled 10.0 and 10.5 seconds on I and 7.2 and 7.7 seconds after the event filtering change on J. These totals measure elapsed time across jobs and cannot distinguish computing from waiting.

The slowest frame in each J campaign included the autosave at tick 59,360. The captures took 37.9 and 34.5 ms, down from 45.1 and 41.3 ms. One input in each J run took over 200 ms. The slowest waits for a completed update were 193.4 and 189.3 ms before drawing. A command arriving during a long tick can still wait for the whole tick. These measurements do not identify the exact tick of each delayed input. The runs ended with three and one ticks pending, no unpresented input and no outstanding saves.

**Large battles**

At 4× both J runs completed 703 ticks with no ticks pending. The share of frames over 33 ms went from 13.9% and 21.2% on G to 0.5% and 11.2% on J. The slower J run still had 98 long frames and a 36.4 ms frame P95. The first 4× battle on I recorded 169 samples from 113 test motions and additional viewport events. Both G and J recorded one sample per injected motion in all five runs per build.

At 1×, median input time fell from 17.3 to 14.7 ms but input P95 rose from 25.4 to 28.4 ms. The 136.6 ms frame was the second frame with the selection active and the simulation still at tick zero. Only one 1× run was recorded per build.

**Limits**

No J run maintained 60 FPS. The 20 ms frame P95 goal remains open in these stress tests. The benchmark measures time inside the engine, including the wait for a completed draw. Physical input latency and scanout need separate measurement.

**Simulation and rendering changes**

Long routes still check every barrier. On classic islands the navigation code can skip intermediate height and slope calculations when a bound on the terrain gradient proves that the entire two-metre square is open. Endpoints still use the original ground check. The simulation can resume visibility checks, formation reviews and civilian work while the previous scene draws. It returns control to the main thread before resolving strikes, running services or publishing the tick.

If the only listener is the player's view, the simulation checks the viewing nation and visibility at the instant each sound or notice occurs. An event the view would ignore no longer waits for the draw to finish. All HUD and audio calls still run on the main thread. If another listener is present it receives all events in order.

At 4×, a fresh battle tick leaves room for the measured cost of the next pose update. The clock can catch up during an unfinished frame. Packed soldier meshes share vertices across faces. The shader derives each visible face normal from the animated triangle. The game prepares the selection and roster code at load time. Periodic HUD updates can wait briefly when the player has just acted. Continuous pointer motion cannot defer those updates indefinitely.

An accelerated campaign can prepare the save image in a quiet frame before dawn. If no such frame occurs, a large world can copy the committed state while the renderer reads the image. All copy work finishes before another command or tick. The writer constructs its sorted indexes from private rows. Because the capture steps can overlap, their individual times can sum to more than the total capture time.

### Earlier Windows comparisons through G

**Preview G** ran the 4× campaign at 4.001× and cut median time to finish a day by 37% relative to D. In the large battle, G ran at 3.933× and discarded 0.29 seconds of wall time, down from 3.21 seconds. Battle input and frame timing still varied. Each scenario ran once per build on this machine.

The [Windows measurements](LiveWindows0181g.csv) compare preview D with preview G on a Radeon RX 5700 XT. Each window used 1440 × 900, full resolution, High detail, a 60 FPS cap, dummy audio and a private profile. The 60-second campaign starts from the same 4,525-person checkpoint. The 45-second 1× battle and the 22-second 4× battle start with 5,000 soldiers and select 300. Each run begins after a three-second warm-up. The campaign clock runs during warm-up. Both battles start at tick zero.

The benchmark sends a pointer move into its own viewport every tenth frame. Input time runs from Godot receiving the first event until the updated world reaches its post-draw signal. The measurement includes any wait for a tick. It excludes the physical mouse and monitor. Real viewport events can add samples, and overlapping events can share a draw. P95 is the 95th percentile. Day time includes the gaps between simulation slices. Times are in milliseconds.

| Preview | Scene | Speed reached | Median day elapsed | FPS | Frame P95 | Max frame | Frames >33 / total | Input P95 | Max input |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| D | Campaign 4× | 3.993× | 196.8 | 41.7 | 31.6 | 76.0 | 66 / 2,503 | 57.1 | 278.6 |
| G | Campaign 4× | 4.001× | 124.5 | 50.6 | 27.6 | 96.5 | 24 / 3,039 | 48.3 | 282.7 |
| D | Battle 1× | 0.997× | 59.2 | 52.6 | 29.0 | 83.0 | 18 / 2,367 | 26.0 | 80.1 |
| G | Battle 1× | 0.997× | 56.2 | 51.4 | 28.5 | 148.4 | 21 / 2,316 | 28.7 | 145.9 |
| D | Battle 4× | 3.283× | 83.7 | 33.7 | 41.2 | 106.7 | 142 / 741 | 66.7 | 81.2 |
| G | Battle 4× | 3.933× | 66.9 | 33.8 | 41.2 | 77.7 | 138 / 744 | 67.1 | 93.4 |

The two campaigns each completed 17 day changes without losing clock time. Median work per day fell from 122.4 to 99.3 ms. Total managed allocations fell from 2.55 to 1.35 GB. Of 304 pointer samples on G, one took more than 200 ms. The slowest frame was the autosave at tick 59,360. Capturing the thumbnail took 20.4 ms and copying the state took 46.2 ms. The report does not tie the slowest pointer sample to a specific frame.

At 1× the slowest battle frame was the second frame, with the army selected and the clock still at tick zero. At 4× G advanced 693 ticks to D's 578. G finished one tick behind, compared with 22 on D. Median input time fell from 32.2 to 29.3 ms, but the slowest samples were worse. Neither battle sustained 60 FPS.

**Changes to simulation and rendering**

When a large world has an unfinished tick, the renderer can use its last completed scene while a worker resumes a suspended daily or movement job. Only one thread advances the world. It yields before combat and before publishing a tick. A sound, notice or strike pauses the job until the main thread delivers the callback at the same point in the simulation. Systems with fewer than four logical processors and headless replays use the sequential path. The worker can stop at the next job boundary, so an individual job can still overrun its budget.

The road view skips hidden buildings and checks the actual winning road for visibility. The minimap draws each marker and outline in one pass. For armies with at least eight wings the renderer prepares both selection rings before they are needed. The game reserves time to draw fresh poses near 60 Hz. At 4× it can spend the rest of a short hold on catch-up when at least two more ticks are due and there is no waiting input.

**What happened during testing**

The file retains the earlier D and E measurements, a shorter diagnostic pair and the completed 4× battle on F. The short battle recorded additional viewport events, so its sample count exceeds the number of synthetic moves. F's separate 4× campaign became unresponsive before it could produce a timing report. Only that isolated benchmark was terminated. G removes F's extra startup draw and its request for a different garbage collection policy. These changes were removed together, so this test cannot identify which change, if either, caused the interruption.

### Earlier Windows comparisons through D

The [timing records](LiveWindows0181d.csv) cover the previous preview B, the new simulation in C and the final preview D. D retains C's simulation and adds a frame for accepted input during catch-up. A fresh pointer move before dawn can defer the update once. The next move cannot postpone the same tick again.

These were serial Windows runs on a Radeon RX 5700 XT at 1440 × 900, High, full render scale, a 60 FPS cap and dummy audio. Each used a private profile. The campaign used the same saved game. The 5,000-soldier battle started with 300 selected. Each test sent a pointer movement to its own Godot viewport every tenth frame. Input timing includes the wait for a completed world and Godot's post-draw signal. It excludes physical device and monitor delay. Overlapping pointer movements can share one measurement.

The test reports both time working on the day and elapsed time until the tick completes. The second includes the gaps between slices when the previous scene is still on screen. It first became available in C. The saved checkpoint is common to every campaign run. The three-second warm-up advances the simulation, so the first measured tick can differ. The CSV lists the starting tick and sample size of each run.

In the two-minute 1× comparison each build advanced 960 ticks across the same nine day changes. **Median daily work fell 20.1%, from 104.7 to 83.7 ms.** The longest day took 101.1 ms of work and up to 187.0 ms elapsed in D. Frames over 33 ms fell from 201 of 6,968 to 96 of 7,066. Inputs over 33 ms fell from 22 of 697 to 8 of 707. One tick remained due in D and neither run discarded clock time.

The table reports milliseconds except for counts and FPS. P95 is the 95th percentile. A dash means the earlier build did not measure elapsed time to commit. The two B rows at 4× are separate trials.

| Preview | Scene | Days | Median day work | Max day elapsed | FPS | Frame P95 | Max frame | Frames >100 | Input P95 | Max input | Inputs >200 / samples |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| B | Campaign 1× | 9 | 104.7 | — | 58.1 | 31.1 | 154.2 | 1 | 28.7 | 219.5 | 1 / 697 |
| D | Campaign 1× | 9 | 83.7 | 187.0 | 58.9 | 29.0 | 57.2 | 0 | 25.7 | 160.2 | 0 / 707 |
| B | Campaign 4× | 6 | 98.7 | — | 47.9 | 30.0 | 45.1 | 0 | 68.7 | 189.0 | 0 / 106 |
| B | Campaign 4× | 6 | 112.4 | — | 32.3 | 39.6 | 47.8 | 0 | 149.3 | 244.1 | 2 / 72 |
| D | Campaign 4× | 6 | 140.3 | 269.6 | 36.2 | 34.8 | 46.9 | 0 | 116.7 | 261.8 | 1 / 80 |
| B | Battle 1× | 2 | 34.4 | — | 46.7 | 31.8 | 157.8 | 1 | 31.6 | 155.0 | 0 / 145 |
| D | Battle 1× | 2 | 31.6 | 60.5 | 44.2 | 33.3 | 155.1 | 1 | 34.6 | 152.2 | 0 / 138 |

**Delays in D.** At 4× the campaign kept pace with the clock but D took longer for daily work than both B runs. One input waited 261.8 ms. In battle the slowest frame was 155.1 ms and 84 of 1,372 frames exceeded 33 ms, compared with 38 of 1,449 in B. Neither scene demonstrates stable 60 FPS.

The short 48-second 1× runs varied. B and C captured four days each, with median work of 138.6 and 91.8 ms. D started one tick later, captured three days and recorded 149.1 ms. Its worst input took 201.0 ms. The intermediate C trial at 4× had one 349.9 ms input. The CSV retains all 12 runs, including these slower samples. The [test commands](Testing.md#0181-windows-release) reproduce the short and long workloads.

### Daily simulation in preview C

Daily food relief, depot resupply, national planning and the ten-day atlas update now yield at smaller job boundaries. Construction searches check research eligibility once per design. Housing and workplace reviews use ordered lists, then refresh membership between decisions. The route cache checks the direction, nation, map revision and gate access before reusing a courtyard crossing. Floods bypass it.

The [paired simulation runs](DailyWork0181c.csv) replayed ticks 58,417–59,376 of the same 20-nation campaign, starting with 4,525 residents. The Windows export libraries ran in B, C, C, B order, in separate .NET 8 processes on the same two logical processors. Each process rehearsed the first dawn on a detached copy, advanced in 4 ms slices and timed nine day changes. Both builds ran alongside other verification work on separate processor pairs. Absolute times can vary with desktop load.

| Day change | Previous preview B | Preview C |
| --- | ---: | ---: |
| Median across 18 samples | 126.19 ms | 103.25 ms |
| Mean | 121.07 ms | 101.81 ms |
| Slowest | 185.98 ms | 158.26 ms |
| Mean daily economy | 42.16 ms | 37.10 ms |
| Mean strategy | 15.96 ms | 10.06 ms |
| Mean settlement links | 7.35 ms | 5.32 ms |
| Mean services | 18.97 ms | 16.95 ms |

The median fell 18.2%. Morning food work rose from 9.57 to 10.20 ms on average, while meal service and evening distribution fell. The CSV includes subtotals within the larger stages. Strategy ran on five of the nine days in each trial. The four final saves matched the earlier replay checksum. These measurements exclude time spent presenting frames and waiting between slices.

### Timing update in preview B

In the [updated Windows preview](../../Play%20SOVEREIGN%200.18.1%20Dev.cmd), pause and speed shortcuts can change the clock during a long simulation step. A group assignment or earlier world order keeps its place in the queue. Gameplay commands still wait for the current tick to finish. The input loop checks for buffered events after about 4 ms of work at safe job boundaries. A single job can take longer.

The daily review uses ordered lists of people and sites. A new unrelated order ID no longer forces a census. Births, casualties, migration, transfers and changes to buildings invalidate the affected lists. Wildlife, herd, farm and muster work can yield between groups. The battlefield looks up live soldiers by ID and evaluates four terrain samples together on supported processors in the interior of a classic island. Unit placement, collision and sight rules are unchanged.

The game can finish a rank's current step, hit reaction or attack from the last committed scene. It stops at the confirmed destination. These updates do not read partially changed units. At accelerated speeds the scheduler can show a completed tick before starting another when little time remains in the frame. It keeps the time owed.

The [six new replays](PlayerSpeeds0181b.csv) used the same scenarios, clock rates and input cadence as the [first 0.18.1 recordings](PlayerSpeeds0181.csv). The 4,525-resident campaign ran for 960 ticks at a 60 Hz cap. The 5,000-soldier battle ran for 320 ticks at 40 Hz with 300 selected. Each ran separately on two logical processors with dummy audio. The simulation hashes matched at every speed and with the console running uninterrupted, on a budget and yielding at every checkpoint. The latter used 202,802 campaign slices and 95,268 battle slices.

| Trial | Achieved | Median day (ms) | Full scene P95 / P99 (ms) | Full intervals over 33 ms, earlier → updated | Inputs over 33 ms | Worst input (ms) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Campaign 1× | 1.00× | 76.21 | 16.93 / 33.34 | 208 → 138 | 9 / 726 | 85.78 |
| Campaign 2× | 2.00× | 77.31 | 16.81 / 49.99 | 184 → 122 | 9 / 367 | 81.72 |
| Campaign 4× | 3.98× | 74.38 | 33.31 / 50.01 | 131 → 84 | 10 / 185 | 82.70 |
| Battle 1× | 1.00× | 19.19 | 25.27 / 49.80 | 99 → 17 | 0 / 145 | 17.90 |
| Battle 2× | 1.99× | 18.24 | 25.28 / 50.01 | 71 → 24 | 0 / 72 | 32.57 |
| Battle 4× | 3.95× | 16.83 | 50.00 / 50.02 | 86 → 26 | 0 / 37 | 18.61 |

There were 17, 23 and 20 additional rank updates at 1×, 2× and 4×. Full-scene intervals exclude those partial uploads. The longest full-scene interval after startup was 116.66 ms in the campaign and 62.06 ms in battle. Initial scene preparation cost 300–438 ms and is reported separately. These headless measurements cover the Windows executable, actual Godot viewport input and CPU scene work. They exclude hardware input, GPU presentation and the monitor.

A dawn key was acknowledged within 2.35 ms at the 95th percentile in every run. Acknowledgement and committed action are measured separately. Nine queued inputs per campaign still took over 33 ms to commit, with one more slow input at 4×. At that speed the earlier recording had nine slow inputs and a 73.16 ms median day. Campaign P99 still exceeds the 33 ms goal, and the 4× battle sometimes needs two 40 Hz frame periods to present a complete scene.

### Same-session comparison at 1×

Two [fresh runs of the original 0.18.1 build](PlayerBaseline0181b.csv) provide a closer comparison than the historical timings. The new and original packages ran serially on the same two logical processors. Desktop load can still vary. Each trial covers just nine campaign day changes or two battle day changes.

| Measurement | Original | Updated |
| --- | ---: | ---: |
| Campaign median day | 76.74 ms | 76.21 ms |
| Campaign 95th-percentile simulation slice | 8.55 ms | 5.07 ms |
| Campaign full-scene intervals over 33 ms | 153 / 6,964 | 138 / 6,970 |
| Campaign worst input to commit | 86.52 ms | 85.78 ms |
| Campaign inputs over 33 ms | 9 / 725 | 9 / 726 |
| Battle 95th-percentile tick | 22.99 ms | 16.92 ms |
| Battle full-scene intervals over 33 ms | 30 / 1,550 | 17 / 1,572 |
| Battle worst input to commit | 31.85 ms | 17.90 ms |

Shorter simulation slices gave the game more opportunities to handle input. The full campaign day and its slowest queued command took about the same time in both runs. A separate profile of the exported simulation library measured an average of 74.08 ms across nine days. Daily economy work took 25.84 ms, services 12.29 ms and strategy 7.63 ms. The strategy pass coincided with five of those day changes. A trial that checked three nearby stores at each home ahead of dawn saved little at the expense of additional work. That experiment is excluded from the build.

### Original 0.18.1 recording

Daily accounts read the home once for the citizen's meal, wages, pollution and services. Stores, shops and settlements can inspect a cached trip without copying the path. Commuting checks reuse an answer only for matching door, workplace, nation, map revision and gate rights. Floods bypass that cache. Large formations use a tick-local index of wings and discard distant groups outside the attacker's reach. Hits, deaths and target tie order are still resolved live. The viewport checks elapsed time across consecutive slices when polling for input. State-changing commands still wait for the tick to finish.

The [six Windows replays](PlayerSpeeds0181.csv) ran serially after the simulation checks, using the 0.18.1 ExportRelease executable and two logical processors. The 4,525-resident campaign covered 960 ticks at a 60 Hz cap. The battle covered 320 ticks at a 40 Hz cap with 5,000 soldiers and 300 selected. All final states matched the earlier simulation controls. All six reached the requested tick counts and none had a scene interval over 200 ms.

| Trial | Speed achieved | Median day change (ms) | Scene intervals over 33 ms | Inputs over 33 ms | Worst input (ms) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Campaign 1× | 1.00× | 108.29 | 208 | 11 | 128.24 |
| Campaign 2× | 2.00× | 81.93 | 184 | 9 | 85.38 |
| Campaign 4× | 3.98× | 73.16 | 131 | 9 | 85.81 |
| Battle 1× | 1.00× | 27.28 | 99 | 0 | 27.51 |
| Battle 2× | 1.98× | 28.77 | 71 | 1 | 51.38 |
| Battle 4× | 3.94× | 26.11 | 86 | 2 | 42.67 |

Compared with the [previous six replays](PlayerSpeeds01723.csv), the median campaign day took longer at 1× and less time at 2× and 4×. Battle scene intervals over 33 ms increased at all three speeds. Measurements vary with desktop load. The worst input time runs from arrival in the viewport to action commit. The 95th percentile time to acknowledge a dawn key was under 3 ms in every trial, but the next scene after the action could still take over 100 ms. These are headless measurements with dummy audio. They exclude the physical input device, graphics driver and display.

### Comparison with the installed release

After the six development runs, [0.18.0](PlayerControl0181.csv) replayed the 2× battle, 2× campaign and 1× battle. Two [repeat battles](BattleRepeat0181.csv) followed on 0.18.1. All five reached their expected tick counts and final states. The tests ran on the same two logical processors, with no other test job running against the simulation.

| Test | 0.18.0 | 0.18.1 first run | 0.18.1 repeat |
| --- | ---: | ---: | ---: |
| Battle 1×, intervals over 33 ms | 35 | 99 | 56 |
| Battle 1×, worst input (ms) | 32.03 | 27.51 | 19.35 |
| Battle 2×, intervals over 33 ms | 42 | 71 | 41 |
| Battle 2×, worst input (ms) | 52.10 | 51.38 | 21.16 |
| Campaign 2×, intervals over 33 ms | 196 | 184 | — |
| Campaign 2×, worst input (ms) | 92.62 | 85.38 | — |
| Campaign 2×, median day change (ms) | 77.82 | 81.93 | — |

The 2× campaign still delayed nine inputs over 33 ms in both versions. The 1× development battle had more late updates on both attempts. The 2× repeat was within one interval of the release. The input and frame results vary substantially between trials. Daily pauses and large-battle pacing remain open.

## 0.17.23 Windows replays

A large town can now present the result of a day that spanned several frames before starting the next tick. This only applies at player speeds, with 512 or more residents and fewer than three ticks of debt. The game keeps all outstanding simulation time. At 2× and 4×, a held day with an input waiting uses the same 60 Hz timing allowance as 1×. At normal battle speed, two clean frames allow the estimate of a past expensive draw to decay faster. The budget still reserves room for the latest measured draw.

Both Windows packages ran serially, with the verification processes limited to the same two logical processors. The [new preview](PlayerSpeeds01723.csv) ran battle then campaign at 1×, 2× and 4×. The [earlier preview](PlayerControl01723.csv) followed in reverse order. Other desktop load can change. Scene intervals include the time a scene is held while a tick is unfinished. Input time runs from viewport event arrival to command commit. The headless display and dummy audio driver exclude the physical mouse, keyboard, graphics driver, sound and screen.

Each pair reads 0.17.22 → 0.17.23. The campaign began with 4,525 residents and ran 960 ticks at a 60 Hz limit. The 40 Hz battle ran 320 ticks with 5,000 soldiers and 300 selected. All final states and tick counts matched their respective simulation controls.

| World | Speed | Median day ms | Scene gaps over 33 ms | Worst gap ms | Inputs over 33 ms | Worst input ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Campaign | 1× | 80.23 → 83.36 | 169 → 161 | 120.73 → 119.77 | 9/723 → 9/726 | 96.54 → 94.69 |
| Campaign | 2× | 74.26 → 85.90 | 202 → 195 | 113.42 → 122.82 | 9/367 → 9/365 | 89.51 → 99.00 |
| Campaign | 4× | 82.00 → 84.01 | 105 → 110 | 119.41 → 115.73 | 9/186 → 9/187 | 93.46 → 90.91 |
| Battle | 1× | 23.28 → 25.63 | 36 → 38 | 75.02 → 75.00 | 1/146 → 1/146 | 34.96 → 37.72 |
| Battle | 2× | 22.80 → 21.82 | 45 → 40 | 75.54 → 75.02 | 2/73 → 1/73 | 36.61 → 34.80 |
| Battle | 4× | 23.02 → 25.93 | 56 → 53 | 75.02 → 75.24 | 1/38 → 2/38 | 55.61 → 56.15 |

The 1× and 2× campaigns had fewer long gaps, while the 4× campaign had more. At 2× the worst campaign input wait rose from 89.51 to 99.00 ms. All six campaign runs delayed nine inputs beyond 33 ms. On 0.17.23 the largest reported 95th percentile delay to acknowledge a dawn key was 2.32 ms. The largest corresponding estimate to the following frame was 106.18 ms. No replay used the in-frame fallback. No scene interval exceeded 200 ms. A prompt acknowledgement does not guarantee a prompt response from the simulation.

### Repeating the 1× battle

The [four additional runs](BattleRepeat01723.csv) alternated which preview went first. Each row includes its initial comparison run and two repeats. Every run reached the same 320-tick state.

| Build | Gaps over 33 ms by run | Median count | Median worst gap ms | Median worst input ms |
| --- | --- | ---: | ---: | ---: |
| 0.17.22 | 36, 39, 39 | 39 | 75.02 | 35.61 |
| 0.17.23 | 38, 39, 38 | 38 | 75.03 | 35.93 |

A difference of one gap is within the run-to-run variation. There is no consistent improvement in normal-speed battle pacing or input delay. The 2× battle had fewer delayed inputs and a shorter worst wait. The 4× battle had more delayed inputs and a slightly longer worst wait.

### Day changes and population

All 60 [population](Scale01723.csv) and [small town](SmallTownScale01723.csv) trials finished. The two current previews reached the same final state on each size. For the six-day population runs, the average of two median day-change times fell from 15.13 to 14.08 ms at 500 residents. It rose from 14.84 to 16.03 ms at 2,000 and from 29.59 to 29.94 ms at 5,000. A fresh settlement and an established 20-country campaign have different daily workloads.

In a separate instrumented console run, the first day change of the established campaign took 649.74 ms at tick 58,464. The following eight took 67.36–133.96 ms. The first change included 3,279 route requests. The median of all nine changes was 103.24 ms. The highest measured slice took 46.22 ms. Those are simulation diagnostics in a separate process, outside the scene interval measurements. Research, the daily accounts, food distribution and routing still merit profiling. Displayed frames and physical input remain unverified.

## 0.17.22 input and simulation

The game now polls buffered input inside longer batches. When at least 10 ms remain, it asks the simulation to yield at a safe point after about 7 ms. Polling, simulation and any additional work still share the original time allowance. World commands retain their order and run on the first complete tick. If a new day would begin with under 7 ms left, a completed tick can be presented first. This deferral stops when the simulation owes three or more ticks.

At a steady 60 Hz the opening of a large town’s day can use up to 15.5 ms. A 40 Hz battle that already held a scene can resume with up to 20 ms, leaving room for its measured drawing cost. These limits apply between jobs. A single job, an operating system pause or an expensive draw can run longer.

### Reading the replay

The measurements come from injected viewport events with an isolated profile, a headless display and the dummy audio driver. The test waits for a real suspended dawn. If every earlier dawn fits in one frame, it submits the key between jobs on the last dawn and continues within that frame’s remaining budget. **InFrameDawnKeys** identifies that case. Both paths require an immediate acknowledgement, a delayed command, the requested number of ticks and the correct final state. A fast in-frame key is a different measurement from a key queued across frames.

Both releases ran on the same PC with the verification processes limited to two logical processors to leave the rest available during play. The [0.17.22 sample](PlayerSpeeds01722.csv) ran at 1×, 2× and 4×, alternating between battle and campaign. The [0.17.21 control](PlayerControl01722.csv) followed in reverse order. Each row is one replay per preview. No other verification suite was running during the timed passes. Other desktop load can vary. The timings cannot be compared directly with the older, unrestricted results below.

The copied 20-country campaign starts with 4,525 residents and runs 960 ticks at a 60 Hz limit. The 40 Hz formation test runs 320 ticks with 5,000 soldiers and 300 selected. All twelve results matched their respective simulation-only final states and tick counts. No scene interval exceeded 200 ms. Intervals measure the time between scene updates, including held scenes. Input delays below run from event arrival to commit.

| World | Speed | Median day ms | Scene gaps over 33 ms | Worst gap ms | Inputs over 33 ms | Worst input ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Campaign | 1× | 84.14 → 87.33 | 149 → 161 | 122.86 → 120.30 | 9/725 → 9/725 | 97.03 → 94.98 |
| Campaign | 2× | 96.55 → 86.45 | 235 → 209 | 147.99 → 122.54 | 9/366 → 9/364 | 118.56 → 95.62 |
| Campaign | 4× | 92.15 → 92.76 | 157 → 150 | 131.17 → 149.92 | 10/184 → 9/183 | 106.54 → 103.28 |
| Battle | 1× | 25.86 → 19.66 | 38 → 74 | 75.10 → 100.03 | 2/146 → 1/145 | 37.30 → 37.21 |
| Battle | 2× | 48.72 → 25.01 | 99 → 52 | 124.85 → 100.02 | 3/74 → 1/74 | 51.22 → 36.22 |
| Battle | 4× | 27.09 → 27.95 | 108 → 93 | 91.77 → 76.20 | 5/38 → 3/38 | 63.19 → 50.39 |

Each pair reads 0.17.21 → 0.17.22. At 2× both trials had shorter worst input waits, fewer long gaps and shorter worst gaps. At 4× the worst campaign interval increased to 149.92 ms. At 1× both trials had more intervals over 33 ms. These measurements do not show a consistent reduction in daily simulation work. The campaign still delayed nine inputs over 33 ms at each speed. The new build acknowledged dawn keys within 3.55 ms at the 95th percentile in all six replays, but the corresponding upper bound to the frame after the command reached 112.73 ms at 4×. All six used a key during a suspended tick. None used the in-frame fallback.

### Repeated 1× battles

The [four additional runs](BattleRepeat01722.csv) used 0.17.21 first, then 0.17.22, followed by the pair in the opposite order. All four matched the same 320-tick control. No interval exceeded 200 ms. Including the initial samples, 0.17.21 had 38, 39 and 35 gaps over 33 ms. The new preview had 74, 41 and 44. The median count rose from 38 to 44 and the worst single gap reached approximately 100 ms in both builds. The first new run was unusually slow, but all three still had more long gaps than any previous-build sample in this series. The input maxima overlapped, ranging from 34.70 to 37.30 ms on the prior preview and from 31.84 to 37.60 ms on the new one.

A separate diagnostic build retained the earlier frame scheduling for normal-speed large formations. It skipped the new mid-frame polls and extra continuation allowance in that case. Three 320-tick runs matched the battle control and produced 66, 57 and 34 gaps over 33 ms. That median of 57 exceeded 44 for the exported preview. The experiment was discarded. The variation across runs also prevents attributing the original increase to the new polling alone.

These trials leave 1× battle pacing open. The 2× and 4× results are encouraging single samples. Neither a headless pass nor a match on the final state verifies the experience of a physical mouse or keyboard on a rendered display.

### Scale and daily work

The [population series](Scale01722.csv) tests seven starting sizes over six days. The [small towns](SmallTownScale01722.csv) add ten warm-ups per size. Both series use identical 0.15.6 opening checkpoints, alternate build order and repeat each case twice. All 60 runs completed. The two previews reached identical final states at every size. The following values are the means of two runs’ median day-change times, in milliseconds.

| Residents | 0.17.21 | 0.17.22 |
| ---: | ---: | ---: |
| 5, warmed | 0.75 | 0.69 |
| 50, warmed | 1.07 | 0.93 |
| 113, warmed | 1.19 | 1.17 |
| 500 | 19.73 | 20.89 |
| 1,000 | 15.14 | 15.20 |
| 2,000 | 19.04 | 19.47 |
| 5,000 | 39.07 | 34.57 |

The separate simulation-only profile measured nine day changes in the copied campaign, with a median of 107.31 ms and a worst case of 682.28 ms. Jobs ran in slices with a 6.01 ms median and a 46.80 ms maximum. The battle simulation recorded two day changes and a worst slice of 46.62 ms. This profile includes instrumentation and initial work. The long day is a real delay in that run. It does not describe a single rendered frame. Further investigation should separate first-use work, food processing, pathfinding and individual jobs that can overrun the frame allowance.

### Reproduction

Use PowerShell 7. For each trial pipe the result to ConvertTo-SeatReplaySummary.ps1. Measure-SeatReplay.ps1 uses an isolated profile and the pre-existing copied test campaign. The processor restriction was local to the test processes on this PC.

```powershell
.\Tests\Measure-SeatScale.ps1 -Build 0.17.22 -Days 6 -Pairs 1
.\Tests\Measure-SeatScale.ps1 -Build 0.17.22 -Days 6 -Pairs 1 -SmallTowns
foreach ($v in '0.17.22','0.17.21') {
    $speeds = if ($v -eq '0.17.22') { 1,2,4 } else { 4,2,1 }
    $trials = if ($v -eq '0.17.22') { 'battle','campaign' } else { 'campaign','battle' }
    foreach ($speed in $speeds) {
        foreach ($trial in $trials) {
            .\Tests\Measure-SeatReplay.ps1 -Trial $trial -Build $v -Speed $speed -Spread:($trial -eq 'battle') |
                .\Tests\ConvertTo-SeatReplaySummary.ps1 -Trial $trial -Run 1
        }
    }
}
```

## 0.17.21 accelerated battles

The [Windows export](../../Play%20SOVEREIGN%200.17.21%20Dev.cmd) uses the campaign changes from 0.17.20. At 2× and 4×, a large formation now gets a scene update after a tick that spanned multiple frames. Outstanding simulation time stays on the clock. A recently completed, inexpensive draw can count towards the available time at 40 Hz even if that frame included a tick. A held scene cannot qualify.

### Results

The [ten completed trials](PlayerSpeeds01721.csv) all reached the same final state as their simulation-only controls. The copied campaign ran for 960 ticks at a 60 Hz limit. Each 5,000-soldier battle ran for 320 ticks with 300 selected. The table groups repeated tests at the same frame limit. Input times start when a viewport event arrives and end at commit. Timings exclude the display, graphics driver, physical devices and audio output.

| Scenario | Speed requested | Speed reached | Runs | Scene gaps over 33 ms per run | Worst scene gap (ms) | Inputs over 33 ms | Worst input (ms) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Battle at 40 Hz | 1× | 1.00× | 1 | 28 | 75.00 | 0 / 147 | 25.32 |
| Battle at 40 Hz | 2× | 1.99× | 2 | 30–31 | 75.03 | 0 / 146 | 16.91 |
| Battle at 40 Hz | 4× | 3.95–3.96× | 3 | 37–39 | 75.03 | 0 / 111 | 31.58 |
| Battle at 41 Hz | 2× | 1.99× | 1 | 35 | 73.18 | 0 / 76 | 16.57 |
| Campaign | 1× | 1.00× | 1 | 101 | 101.02 | 9 / 718 | 75.98 |
| Campaign | 2× | 2.00× | 1 | 158 | 103.08 | 9 / 358 | 78.27 |
| Campaign | 4× | 3.99× | 1 | 67 | 96.57 | 9 / 178 | 73.76 |

The 4× battle previously showed 325 intervals with a 300 ms worst gap. It now shows 346–348 intervals, including more gaps over 33 ms and none over 200 ms. At 2× the longest gap fell from 150 ms to about 75 ms at 40 Hz. The [earlier measurements](PlayerSpeeds01720.csv) have only one 2× and one 4× battle. These data do not guarantee a particular frame rate.

The 1× campaign result is consistent with the two 0.17.20 replays below. Daily simulation work remained expensive. Median day changes took 69.89 ms at 1×, 70.09 ms at 2× and 68.05 ms at 4×. Each campaign recorded nine delayed inputs. The [seven-size comparison](Scale01721.csv) and [warmed town runs](SmallTownScale01721.csv) had matching final states for the two previews at every size. A simple 113-person town took about one millisecond per day change after warm-up. Its workload differs substantially from the 20-country campaign.

### Sampling limits

The first two 2× and 4× battle samples came from the staged export. The identical assembly was verified again after installation. Two extra installed 2× battle attempts at 40 Hz failed the complete-input check. Neither yielded a usable report. The harness requires motion, a recorded delay and a queued dawn command paired with the following update. The failure message does not identify which condition was missing. The installed 41 Hz run is listed separately. One 1× campaign attempt timed out during a test host interruption and was repeated in a fresh profile. The table includes only completed runs. The observed maximum is not a guaranteed bound.

```powershell
foreach ($trial in 'battle','campaign') {
    foreach ($speed in 1,2,4) {
        .\Tests\Measure-SeatReplay.ps1 -Build 0.17.21 -Trial $trial -Speed $speed -Spread:($trial -eq 'battle') |
            .\Tests\ConvertTo-SeatReplaySummary.ps1 -Trial $trial
    }
}
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.21 -Trial battle -Speed 2 -Spread -BattleHz 41
.\Tests\Measure-SeatScale.ps1 -Build 0.17.21 -Days 6 -Pairs 1
.\Tests\Measure-SeatScale.ps1 -Build 0.17.21 -Days 6 -Pairs 1 -SmallTowns
```

## 0.17.20 Windows preview

The [1× results](HeadlessReplay01720.csv) cover two replays per build and scenario in opposite build orders. The [speed series](PlayerSpeeds01720.csv) also covers 2× and 4×. All replays ran serially, with temporary profiles, the dummy audio driver and viewport events confined to the headless game. The campaign used a copy of the year 22 world with 4,525 people, 20 countries and 113 residents in the player's nation. The battle had 5,000 soldiers, including 300 selected. The campaign used a 60 Hz limit and the battle used 40 Hz with the spread input pattern.

Input time runs from the first received viewport event to the committed action. The scene interval includes held frames. Neither measure includes the display, GPU, audio output or physical input devices. Earlier 0.17.19 replays had no final-state field. Every 0.17.20 replay finished on the same tick and with the same serialised simulation state as its Release simulation-only control.

### Matched Windows runs at normal speed

| Trial | Version | Median day change (ms) | Scene P95 (ms) | Intervals over 33 ms | Inputs over 33 ms | Worst input (ms) |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| battle 1 | 0.17.19 | 21.97 | 25.03 | 28 / 1556 | 0 / 146 | 16.40 |
| battle 1 | 0.17.20 | 19.20 | 25.03 | 28 / 1558 | 0 / 146 | 26.14 |
| battle 2 | 0.17.19 | 19.79 | 25.03 | 26 / 1559 | 0 / 146 | 15.77 |
| battle 2 | 0.17.20 | 22.57 | 25.03 | 27 / 1558 | 0 / 146 | 15.80 |
| campaign 1 | 0.17.19 | 74.39 | 16.69 | 275 / 6846 | 9 / 718 | 80.06 |
| campaign 1 | 0.17.20 | 68.39 | 16.68 | 100 / 7050 | 9 / 718 | 77.46 |
| campaign 2 | 0.17.19 | 68.27 | 16.69 | 269 / 6857 | 9 / 718 | 84.80 |
| campaign 2 | 0.17.20 | 69.07 | 16.68 | 104 / 7046 | 9 / 718 | 77.98 |

Campaign intervals above 33 ms fell from 544 to 204 across the same 1,920 simulated ticks, a 62.5% reduction in the count. The worst recorded input improved from 84.80 to 77.98 ms. Both builds still had 18 out of 1,436 inputs above 33 ms. Median day changes improved in one pair and were slower in the other. Each build committed all 292 battle inputs within 33 ms. Battle intervals over 33 ms went from 54 to 55.

At steady 60 Hz a large town can use up to 12 ms for ordinary simulation work when recent scene updates have been cheap. The budget subtracts recent scene time and leaves another two milliseconds for the engine. A waiting command or an unfinished day change keeps the existing limits. At 40 Hz, three inexpensive frames can restore the higher battle budget if the previous tick occupied two frames.

### Speed checks

| Scenario | Requested | Achieved | Ticks | Worst interval (ms) | Intervals over 200 ms | Inputs over 33 ms | Worst input (ms) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| battle | 2× | 1.99× | 320 | 150.00 | 0 | 0 / 74 | 27.93 |
| battle | 4× | 3.95× | 320 | 300.00 | 2 | 0 / 38 | 29.75 |
| campaign | 2× | 2.00× | 960 | 104.32 | 0 | 8 / 358 | 81.11 |
| campaign | 4× | 3.99× | 960 | 98.51 | 0 | 9 / 178 | 75.76 |

The faster runs cover the same simulated duration and fewer wall-clock inputs. The 4× battle had two gaps longer than 200 ms. One reached 300 ms, although the slowest individual simulation tick took about 40 ms. Starting another tick before publishing the previous result can hold several consecutive scene updates.

### Simulation and scale

[The paired .NET runs](SimulationReplay01720.csv) use the same 0.17.20 gameplay on both sides. The update reuses the morning store list, avoids boxing the carrier enumerator, reuses one serving pass's gate permissions and skips redundant building checks on short steps in empty cells far from defences. Gates, terrain, floods and live carrier orders still constrain movement and deliveries. Final states matched in both orders. These fresh processes include initial compilation and use separate timing from the Windows replays.

* Across 960 campaign ticks, allocations fell from about 661.5 to 657.4 MiB. Mean tick times changed from 10.46 and 10.50 ms to 10.59 and 10.59 ms. Median day changes went from 99.56 and 89.59 ms to 92.96 and 92.94 ms. Day changes showed no consistent improvement.
* Across 320 battle ticks, average times changed from 12.24 and 12.18 ms to 12.28 and 12.22 ms. Allocations remained at 284.85 MiB. Each simulation recorded 2,157 strikes and 140 military deaths.
* [Seven scale tests](Scale01720.csv) cover 5, 50, 113, 500, 1,000, 2,000 and 5,000 founders with two runs per version. The [warmed single-town trials](SmallTownScale01720.csv) cover the three smallest cases. The two Seat previews finished with matching states at each size. At 113 founders the warmed 0.17.20 town had median day changes of 1.00 and 1.07 ms. At 5,000 founders the medians were 22.10 and 29.36 ms. The simple founding tests exclude the copied campaign's decades of trade, military activity and settlement history.

### Repeat the measurements

Run from the workspace root with the .NET 8 SDK and the copied trial checkpoint. Keep timing runs sequential. The scale script compares 0.15.6, the preceding Seat preview and the requested preview.

```powershell
.\Tests\Measure-SeatScale.ps1 -Build 0.17.20 -Days 6 -Pairs 1
.\Tests\Measure-SeatScale.ps1 -Build 0.17.20 -Days 6 -Pairs 1 -SmallTowns
foreach ($trial in 'campaign','battle') {
    $runs = foreach ($speed in 1,2,4) {
        .\Tests\Measure-SeatReplay.ps1 -Trial $trial -Build 0.17.20 -Speed $speed -Spread:($trial -eq 'battle') |
            .\Tests\ConvertTo-SeatReplaySummary.ps1 -Trial $trial
    }
    if (@($runs | Group-Object FinalState).Count -ne 1) { throw "Different outcomes in $trial" }
    $runs
}
```

## 0.17.19 Windows preview

### Scope

The Windows tests use isolated profiles, the dummy audio driver and events sent to the test viewport. The [eight headless trials](HeadlessReplay01719.csv) ran one at a time, in both build orders. Each version ran twice per scenario at 1×. The campaign starts in year 22 with 20 countries, 4,525 people, 1,513 buildings and 164 walls. The player's Age 5 nation has 113 residents, seven farms, local stores and housing automation. The battle has 5,000 troops with 300 selected. Each battle covers 320 ticks at a 40 Hz cap, each campaign 960 ticks at 60 Hz.

Near 60 Hz, a resumed town update with waiting input can use up to 15.5 ms, leaving at least 1.25 ms of the measured interval. At 40 Hz the formation budget can reach 20 ms after four stable frames. It accounts for the measured scene cost and reserves two milliseconds for the engine. The simulation still completes the pending tick before applying a queued order.

### Windows scene and input results

The scene interval measures the time between updates in the headless game. The input timer runs from the first viewport event to the action being committed. The separate dawn key test measures receipt and the following update after the action. These tests exclude the physical device, display, graphics driver and audio.

| Test | Build | Median dawn (ms) | Scene P95 (ms) | Intervals over 33 ms | Inputs over 33 ms | Worst input (ms) |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| battle 1 | 0.17.18 | 23.90 | 25.05 | 29 / 1555 | 0 / 146 | 31.64 |
| battle 1 | 0.17.19 | 20.00 | 25.04 | 28 / 1557 | 0 / 146 | 16.35 |
| battle 2 | 0.17.18 | 21.92 | 25.05 | 27 / 1558 | 0 / 146 | 15.55 |
| battle 2 | 0.17.19 | 19.87 | 25.05 | 29 / 1557 | 0 / 146 | 26.53 |
| campaign 1 | 0.17.18 | 68.79 | 16.73 | 277 / 6839 | 9 / 718 | 87.44 |
| campaign 1 | 0.17.19 | 68.90 | 16.73 | 285 / 6834 | 9 / 718 | 77.95 |
| campaign 2 | 0.17.18 | 67.77 | 16.74 | 280 / 6836 | 9 / 718 | 88.24 |
| campaign 2 | 0.17.19 | 68.82 | 16.73 | 271 / 6862 | 9 / 718 | 81.49 |

In battle both versions committed all 292 inputs within 33 ms. The 0.17.19 worst input improved in one run and worsened in the other. The number of intervals above 33 ms went from 56 to 57. Each battle has only two day changes, so the reported median is sensitive to either sample.

In the campaign, the slowest command fell from 88.24 to 81.49 ms across the two runs. At dawn, the 95th percentile to the next update after acting was 84.91 and 87.84 ms, down from about 100 ms in both controls. Each build still had 18 of 1,436 events over 33 ms. The new build received 11 inputs during unfinished ticks on the first pass and 180 on the second. Its overall input P95 rose from 0.09 to 14.65 ms between those runs. The campaign saw 556 long intervals compared with 557 on the previous build. Neither scenario had an interval above 200 ms. Neither the dawn duration nor the frequency of long intervals shows a consistent improvement.

### Simulation changes

The [paired simulations](SimulationReplay01719.csv) compare the same 0.17.19 gameplay with and without the changes to meal distribution, household ordering, traffic checks, movement budget checks and research priority tests. The control retains the new founding trade and timber rules. The movement loop checks its budget every 32 travellers. The meal calculation reuses tables and skips redundant sorting of ordered families.

Each runner starts a new process with one logical processor available to .NET. The two passes reverse the runner order. They include first-use compilation costs and exclude the Windows scene. Both passes must produce matching final campaign and battle state hashes.

Both comparisons passed. In battle each ended with 2,157 strikes and 140 military deaths. The cold campaign's earliest day change dominated its maximum. The campaign allocated 0.74 and 0.82 MiB less per run. Its average tick took 1.2% and 1.5% longer. Only one of the two campaign runs showed a shorter median day change. The battle's 95th percentile work slice fell in both passes, with slightly higher peaks.

| Test | Runner | Mean tick (ms) | Median day (ms) | Largest slice (ms) | Allocated MiB |
| --- | --- | ---: | ---: | ---: | ---: |
| campaign 1 | Control | 10.289 | 96.14 | 42.03 | 661.98 |
| campaign 1 | Updated | 10.414 | 89.70 | 43.22 | 661.24 |
| campaign 2 | Control | 10.255 | 93.00 | 42.61 | 662.08 |
| campaign 2 | Updated | 10.412 | 93.14 | 42.91 | 661.26 |
| battle 1 | Control | 12.269 | 23.17 | 41.50 | 284.84 |
| battle 1 | Updated | 12.188 | 23.04 | 41.98 | 284.85 |
| battle 2 | Control | 12.171 | 22.99 | 40.38 | 284.85 |
| battle 2 | Updated | 12.335 | 24.14 | 41.27 | 284.85 |

### Population comparison

[Measure-SeatScale.ps1](../../Tests/Measure-SeatScale.ps1) creates seven temporary checkpoints in the pre-expansion 0.15.6 release with seed 2412. Each test uses automatic play, living population, seasons, diplomacy, local stores, food and Ages. Initial food and town hall capacity scale with population. These are synthetic founding conditions. The year 22 campaign above provides the separate established economy.

All three packaged assemblies load the same seven checkpoints with the workspace balance and nation files. One day of warm-up runs on a discarded copy. Each measured copy starts again at tick zero and advances six days as fast as possible. The second pass reverses both build and population order. [Raw measurements](Scale01719.csv) include the ordinary tick P95, median and worst day changes, final population, allocation on the simulation thread and final state. Each build must repeat its own final state for each size. Different government rules can lead to different campaigns across releases.

The table shows mean milliseconds per tick over four passes per version and size. Passes three and four repeated the first two in fresh test hosts. All 42 repeat outcomes matched the corresponding final states.

| Starting residents | Countries | 0.15.6 | 0.17.18 | 0.17.19 | 0.17.19 allocation (MiB) |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 5 | 1 | 0.0549 | 0.0890 | 0.0918 | 4.10 |
| 50 | 1 | 0.0780 | 0.0814 | 0.0829 | 4.95 |
| 113 | 1 | 0.0714 | 0.0700 | 0.0694 | 5.40 |
| 500 | 20 | 0.8537 | 0.8296 | 0.8245 | 54.12 |
| 1,000 | 20 | 1.0313 | 0.9321 | 0.9376 | 59.80 |
| 2,000 | 20 | 1.0603 | 0.9792 | 0.9934 | 66.72 |
| 5,000 | 20 | 3.2663 | 3.1654 | 3.1041 | 87.17 |

At 5,000 residents, the six-day test averaged 3.104 ms per tick in 0.17.19, 3.165 ms in 0.17.18 and 3.266 ms before the expansion. Allocation averaged 87.17 MiB against 109.21 MiB before the expansion. Across the seven sizes, the largest increase in mean tick duration versus 0.17.18 was 3.1% in the smallest opening.

The five- and fifty-resident tests exceeded the 5% investigation threshold versus 0.15.6. Startup effects were large enough to affect these short runs. The [additional four passes](SmallTownScale01719.csv) used the same saves with a longer warm-up. Mean tick times in milliseconds were 0.0349, 0.0611 and 0.0684 for 5, 50 and 113 residents, against 0.0381, 0.0675 and 0.0705 in 0.15.6. The higher cost in short openings did not persist after warm-up. This test does not isolate a particular cause of the startup cost.

### Reproduction

Use PowerShell 7 from the repository root. For the Windows trials, run the two builds in both orders. The campaign uses the copied trial checkpoint. The small-town test runs ten warm-up campaigns of six days for each size on discarded copies. Both scripts clean up temporary profiles.

```powershell
.\Tests\Measure-SeatScale.ps1 -Days 6 -Pairs 2
.\Tests\Measure-SeatScale.ps1 -Days 6 -Pairs 2 -SmallTowns
foreach($run in 1,2){
    $order=if($run -eq 1){'0.17.18','0.17.19'}else{'0.17.19','0.17.18'}
    foreach($build in $order){
        .\Tests\Measure-SeatReplay.ps1 -Build $build -Trial battle -Spread |
            .\Tests\ConvertTo-SeatReplaySummary.ps1 -Trial battle -Run $run
    }
    foreach($build in $order[1..0]){
        .\Tests\Measure-SeatReplay.ps1 -Build $build -Trial campaign |
            .\Tests\ConvertTo-SeatReplaySummary.ps1 -Trial campaign -Run $run
    }
}
```

A free desktop is still required for the [displayed frame test](../../Tests/Measure-Battlefield.ps1), physical keyboard and pointer response, camera motion and audio. The 1× headless trials leave paused, 2× and 4× screen pacing unverified.

## 0.17.18 Windows preview

### Simulation comparison

The control and updated runners share 0.17.18 gameplay. The update splits work at settlement routes, political reviews, wages, leadership and company service. It reuses household and settlement storage and keeps a company's roster when membership is unchanged. The two builds produced identical final simulation states in each scenario on every run. Both recorded 2,157 strikes and 140 military deaths in two contacts. A scheduling change can alter the number of cache lookups even when the world state matches.

The [runner results](SimulationReplay01718.csv) include the first pair, which ran alongside other tests. Heavy scheduling delays affected both builds. For example, the campaign took 714 and 1,322 ms per median day in that pair. The initial 20 MiB campaign and 26 MiB battle allocation differences did not hold in isolation. The table uses the two subsequent pairs after the other jobs stopped. The first of these ran the update before the control and the second reversed the order. Times include the cold start of the measured simulation. They exclude loading the world.

| Scenario | Runner | Allocated MiB | Median day change (ms) | Largest work slice (ms) |
| --- | --- | ---: | ---: | ---: |
| 20 countries and 4,525 residents | Control | 663.97, 664.17 | 92.98, 91.87 | 42.85, 42.64 |
| 20 countries and 4,525 residents | Update | 662.03, 662.05 | 97.51, 99.53 | 41.73, 43.50 |
| 5,000 soldiers | Control | 285.51, 285.51 | 25.28, 25.19 | 83.95, 85.79 |
| 5,000 soldiers | Update | 284.84, 284.84 | 23.25, 22.09 | 40.45, 41.13 |

The largest battle work slice roughly halved. The 95th percentile remained close to 10 ms. Campaign day changes in the simulation runner regressed in both pairs. The first day in each campaign exceeded 560 ms. These timings include initial method compilation. The packaged game has its own warm-up and clock and needs a separate test.

### Windows input and scene comparison

The game now checks for buffered events after a completed step taking at least 6 ms. It holds orders in sequence until the clock and simulation have committed, then delivers them before scene preparation. Large armies reuse a soldier’s previous yaw only when the angle is identical. The smoke test compared rotations with articulated poses, exercised motion and key ordering, and rendered 4,781 visible figures including 226 at full detail.

The [headless Windows replays](HeadlessReplay01718.csv) compare the two installed releases in both orders. The copied campaign ran for 960 ticks at 60 Hz with nine day changes. The 320-tick battle ran at 40 Hz with 300 soldiers selected and 5,000 on the field. Input time measures a virtual viewport event through game action. Scene intervals measure gaps between scene updates. Neither measures the physical display, GPU or mouse.

| Trial | Run | Version | Median day (ms) | Scene P95 (ms) | Input P95 (ms) | Inputs above 33 ms | Worst input (ms) |
| --- | ---: | --- | ---: | ---: | ---: | ---: | ---: |
| battle | 1 | 0.17.17 | 20.78 | 25.05 | 0.43 | 0 / 146 | 16.52 |
| battle | 1 | 0.17.18 | 21.61 | 25.05 | 0.74 | 0 / 146 | 15.35 |
| battle | 2 | 0.17.17 | 23.00 | 25.04 | 0.13 | 0 / 147 | 28.57 |
| battle | 2 | 0.17.18 | 19.73 | 25.04 | 1.56 | 0 / 146 | 15.57 |
| campaign | 1 | 0.17.17 | 71.98 | 16.75 | 6.89 | 9 / 718 | 90.42 |
| campaign | 1 | 0.17.18 | 67.14 | 16.73 | 0.10 | 9 / 719 | 90.56 |
| campaign | 2 | 0.17.17 | 68.54 | 16.73 | 17.39 | 10 / 718 | 84.44 |
| campaign | 2 | 0.17.18 | 66.59 | 16.73 | 16.61 | 10 / 718 | 88.74 |

The battle runs showed 28 and 29 scene intervals above 33 ms in each version. All 292 inputs in the new battle runs completed within 33 ms. The slowest took 15.57 ms. This sample shows no improvement to the 95th percentile of scene intervals. A shorter peak simulation slice does not guarantee smoother displayed motion.

The Windows campaign median day change was 1.95–4.84 ms lower in the new build. The worst day change was slightly longer in both pairs. Each version still had 19 inputs above 33 ms. The first new run received only 15 commands during an unfinished tick, compared with 187 in the second run. The overall input percentile depends on when those commands arrive. In both versions it took about 100 ms at the 95th percentile from a dawn key to the next frame after its action. No measured scene interval exceeded 200 ms. Longer day changes, response during a busy tick and displayed battle pacing remain unresolved.

Use the [replay script](../../Tests/Measure-SeatReplay.ps1) with PowerShell 7. It now resolves the chosen package and checks its assembly version before launching a 0.17.x replay. Repeat in the opposite order to check sensitivity to background activity. The [displayed benchmark](../../Tests/Measure-Battlefield.ps1) still needs a free desktop.

```powershell
foreach ($build in '0.17.17','0.17.18') {
    .\Tests\Measure-SeatReplay.ps1 -Build $build -Trial battle -Spread |
        .\Tests\ConvertTo-SeatReplaySummary.ps1 -Trial battle -Run 1
    .\Tests\Measure-SeatReplay.ps1 -Build $build -Trial campaign |
        .\Tests\ConvertTo-SeatReplaySummary.ps1 -Trial campaign -Run 1
}
```

## 0.17.13 Windows preview

### Simulation work and allocations

Both builds of the simulation runner include the same 0.17.13 gameplay. The update checks short strides inside a single grid cell with one footprint scan and avoids sorting homes to choose a nearby door for meal planning. The regular navigation check still handles longer strides, crossings between cells and barriers. We compared 960 sample strides with the regular path. The two trials ran in opposite order. The second pair ran after all campaign and compatibility tests ended.

Times are in milliseconds. Allocation is cumulative managed allocation during the run. The campaign covered 960 ticks with 20 countries, 4,525 residents and nine day changes. The battle had 5,000 soldiers and 320 ticks.

| Run | Allocated MiB | Tick mean / P95 | Day median / worst | Slice P95 / worst |
| --- | ---: | ---: | ---: | ---: |
| Campaign control | 641.53 | 10.09 / 21.64 | 101.10 / 123.68 | 8.73 / 31.70 |
| Campaign update | 641.10 | 10.31 / 21.71 | 102.03 / 127.77 | 8.35 / 27.57 |
| Campaign update repeat | 641.10 | 9.61 / 21.34 | 95.73 / 118.76 | 9.07 / 29.24 |
| Campaign control repeat | 641.65 | 9.50 / 20.17 | 101.42 / 116.52 | 8.41 / 29.02 |
| Battle control | 285.46 | 12.18 / 31.22 | — | 9.28 / 18.03 |
| Battle update | 285.46 | 12.30 / 31.13 | — | 9.12 / 18.62 |
| Battle update repeat | 285.46 | 11.67 / 30.85 | — | 9.08 / 18.05 |
| Battle control repeat | 285.46 | 11.65 / 30.28 | — | 9.38 / 17.19 |

Campaign allocation fell less than one MiB. Battle allocation matched. The day median moved in opposite directions across the two comparisons. Both updated runs had marginally higher mean tick times. The timing evidence is insufficient to claim faster simulation. All four runs per workload ended with the same state hash.

* Campaign `C7D6536D042183DD08A38E1373FD4B5E40E6805AEF63BB062E2DD9CFABF42BD6`
* Battle `6B96720699DC2A46C5A1EFEEDAA378D11AD33473FC09CCD87571F9683694CEAB`

```powershell
dotnet $runner --pacing $checkpoint 120 warm budget final
dotnet $runner --pacing battle-2500 40 warm budget final
```

### Windows scheduling

The experimental build gave a large town up to 15 ms for the first heavy slice and 15.5 ms when resuming at 60 Hz. It let a held battle use up to 19 ms at 40 Hz after allowing for recent scene work. We discarded both changes. The installed build retains the previous 12 ms first dawn budget, 14 ms cap when resuming a town with queued input, and up to 14 ms for battle catch-up unless a higher allowance already applies. It keeps the movement and meal code tested above.

### Packaged scene and input replays

The first eight Windows tests ran sequentially after the simulation suite. Each trial marked experimental used the discarded scheduling budgets. The last two trials used the installed build after its own smoke check. Each replay used a disposable profile, dummy audio and a headless 1440 × 900 viewport. The battle ran for 40 seconds with 5,000 soldiers, 300 selected, a 40 Hz cap and 320 ticks. The copied campaign ran for 120 seconds with a 60 Hz cap, 960 ticks and nine day changes. Input timing runs from a synthetic event in the viewport to its effect in the simulation. A scene interval measures time between updates inside the game. Display and physical input delay are outside the measurement.

| Windows run | Speed | Input P95 | Worst input | Inputs over 33 ms | Scene P95 | Worst interval | Intervals over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.12 battle | 0.996× | 3.55 | 37.93 | 1 / 147 | 25.21 | 100.05 | 51 / 1519 |
| 0.17.13 experimental battle | 0.997× | 6.36 | 19.45 | 0 / 146 | 25.06 | 125.02 | 31 / 1545 |
| 0.17.12 battle repeat | 0.996× | 8.35 | 34.26 | 1 / 147 | 25.49 | 100.14 | 68 / 1498 |
| 0.17.13 experimental battle repeat | 0.996× | 5.61 | 52.70 | 1 / 147 | 25.33 | 150.06 | 65 / 1488 |
| 0.17.12 campaign | 0.999× | 0.13 | 107.92 | 9 / 726 | 33.32 | 133.30 | 421 / 6648 |
| 0.17.13 experimental campaign | 0.999× | 0.25 | 115.48 | 9 / 727 | 33.32 | 142.56 | 451 / 6593 |
| 0.17.13 experimental campaign repeat | 0.999× | 3.25 | 112.36 | 9 / 712 | 33.33 | 882.14 | 465 / 6524 |
| 0.17.12 campaign repeat | 0.999× | 0.19 | 120.02 | 9 / 727 | 33.31 | 149.94 | 402 / 6661 |
| 0.17.13 installed campaign | 0.999× | 2.63 | 118.66 | 9 / 717 | 33.32 | 147.29 | 417 / 6626 |
| 0.17.13 installed battle | 0.996× | 3.61 | 42.39 | 2 / 147 | 49.96 | 100.00 | 82 / 1482 |

| Campaign | Day median | Worst day | Queued events | Queued P95 | Ready P95 | Dawn receipt P95 | Next scene after action P95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.12 campaign | 93.39 | 115.19 | 10 | 107.92 | 0.12 | 2.28 | 116.64 |
| 0.17.13 experimental campaign | 92.87 | 127.17 | 34 | 111.95 | 0.15 | 2.80 | 126.16 |
| 0.17.13 experimental campaign repeat | 101.18 | 124.39 | 94 | 93.22 | 0.13 | 3.44 | 121.11 |
| 0.17.12 campaign repeat | 96.02 | 120.80 | 10 | 120.02 | 0.18 | 3.25 | 133.33 |
| 0.17.13 installed campaign | 102.56 | 116.70 | 76 | 106.01 | 0.13 | 2.16 | 130.61 |

### Findings

Both experimental campaigns had more queued inputs than the reference (34 and 94 versus ten each), more intervals over 33 ms (451 and 465 versus 421 and 402) and a higher scene P99 (49.73 and 49.91 ms versus 33.40 and 33.44). Each replay had nine inputs above 33 ms. One update interval reached 882 ms. The longest subsequent scene took 863.61 ms and the peak building phase took 861.06 ms. Phase peaks include initialisation and lack per-frame timestamps, so we cannot establish a cause from those peaks alone.

In battle the experiment reduced the number of intervals over 33 ms in both comparisons, but the worst interval grew from 100 to 125 ms and from 100 to 150 ms. The worst order time moved in opposite directions. These results did not justify keeping the larger budgets. The PC was in use during testing. Allow for other workloads and scheduling noise.

In the installed build, the 4,525-resident campaign had no interval above 200 ms. The longest interval was 147.29 ms and scene P99 was 36.32 ms. The day median of 102.56 ms exceeded both reference runs. Nine of 717 orders took longer than 33 ms and 76 arrived while a tick was in progress. In battle, 82 of 1,482 intervals and two of 147 inputs exceeded 33 ms. Scene P95 was 49.96 ms, higher than either reference. One retest per workload on a busy machine cannot establish the source of the differences. Day changes, scene stalls and queued orders remain open.

The CSV identifies the earlier build as **reference**, the discarded budgets as **experimental**, and the final 0.17.13 runs as **installed**. It preserves the first scene, worst later scene, and the building, terrain and citizen phase peaks.

See the [compact replay records](HeadlessReplay01713.csv) for the full tick and event counts, the 99th percentile of scene intervals and the split between immediate and queued input. To keep a summary without retaining raw logs, pipe a replay into the [summary script](../../Tests/ConvertTo-SeatReplaySummary.ps1).

```powershell
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.13 -Trial campaign |
    .\Tests\ConvertTo-SeatReplaySummary.ps1 -Trial campaign -Run 1
```

To run each headless trial again, pass either version to the [replay script](../../Tests/Measure-SeatReplay.ps1). Reserve [displayed measurements](../../Tests/Measure-Battlefield.ps1) for a free desktop.

```powershell
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.13 -Trial battle -Spread
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.13 -Trial campaign
```

## 0.17.12 Windows preview

### Simulation work and allocations

The control includes all 0.17.12 gameplay changes. The update adds direct bucket reads for building and wall tests, an early rejection for strides moving away from a building and a single bed count per town during daily accounts. The first updated run overlapped the export. We repeated both in reverse order after the other checks finished. Timings are milliseconds. Allocation totals in MiB measure traffic through the managed allocator over a trial, not the amount of memory retained.

| Run | Allocated MiB | Tick mean / P95 | Day median / worst | Slice P95 / worst |
| --- | ---: | ---: | ---: | ---: |
| Campaign control | 1,018.11 | 10.34 / 23.50 | 93.56 / 118.39 | 8.38 / 25.13 |
| Campaign update | 641.50 | 11.12 / 25.76 | 112.08 / 169.67 | 9.50 / 26.58 |
| Campaign update repeat | 641.64 | 9.25 / 20.08 | 90.86 / 111.76 | 9.03 / 31.05 |
| Campaign control repeat | 1,018.01 | 9.42 / 20.38 | 86.95 / 111.84 | 8.83 / 26.55 |
| Battle control | 306.84 | 12.83 / 33.11 | — | 9.19 / 15.53 |
| Battle update | 285.46 | 13.23 / 32.73 | — | 9.27 / 17.08 |
| Battle update repeat | 285.46 | 11.49 / 31.20 | — | 9.19 / 18.15 |
| Battle control repeat | 306.84 | 11.58 / 30.31 | — | 9.28 / 15.08 |

The campaign used 20 countries, 4,525 residents, 960 ticks and nine day changes. The battle lasted 320 ticks with 2,500 troops per side. The day sample was too small to summarise in battle. No simulation slice exceeded 33 ms. Campaign allocations fell by about 37% and battle allocations by about 7% in both comparisons. Collection pauses in the repeated campaign fell from 152.86 to 121.92 ms in total. Median day work rose in both runs, even though the second run had a slightly faster mean tick. The tests support a reduction in allocation volume. They do not establish faster day changes.

Final simulation hashes agreed across all four runs of each workload. Campaign `C7D6536D042183DD08A38E1373FD4B5E40E6805AEF63BB062E2DD9CFABF42BD6`. Battle `6B96720699DC2A46C5A1EFEEDAA378D11AD33473FC09CCD87571F9683694CEAB`.

```powershell
dotnet $runner --pacing $checkpoint 120 warm budget final
dotnet $runner --pacing battle-2500 40 warm budget final
```

At normal speed with at least 512 residents, no active battle and fewer than eight field wings, a 14–19 or 29–36 ms interval now allows seven milliseconds for a fresh routine tick and eleven for a resumed one. The simulation gets at most 14 ms of scheduled work when a command is waiting on an incomplete tick. A single operation can exceed this target. Orders remain buffered until a complete tick is available. The separate formation budget still applies during battles.

### Packaged scene and input replays

The Windows tests ran sequentially after the simulation suite. Each replay used a disposable profile, dummy audio and a headless 1440 × 900 viewport. The battle ran for 40 seconds with 5,000 soldiers, 300 selected, a 40 Hz cap and 320 ticks. The copied campaign ran for 120 seconds with a 60 Hz cap, 960 ticks and nine day changes. Input timing runs from a synthetic event in the viewport to its effect in the simulation. A scene interval measures time between updates inside the game. Display and physical input delay are outside the measurement.

| Windows run | Speed | Input P95 | Worst input | Inputs over 33 ms | Scene P95 | Worst interval | Intervals over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.11 battle | 0.997× | 0.14 | 15.95 | 0 / 146 | 25.03 | 75.04 | 28 / 1558 |
| 0.17.12 battle | 0.997× | 1.23 | 16.65 | 0 / 146 | 25.03 | 75.02 | 29 / 1556 |
| 0.17.11 battle repeat | 0.997× | 0.10 | 15.48 | 0 / 146 | 25.03 | 75.03 | 28 / 1557 |
| 0.17.12 battle repeat | 0.997× | 0.11 | 27.67 | 0 / 147 | 25.03 | 75.02 | 32 / 1554 |
| 0.17.11 campaign | 0.999× | 10.96 | 81.73 | 9 / 718 | 33.33 | 104.69 | 539 / 6538 |
| 0.17.12 campaign | 0.999× | 3.06 | 90.08 | 9 / 718 | 16.70 | 116.67 | 279 / 6839 |
| 0.17.12 campaign repeat | 0.999× | 17.19 | 89.05 | 9 / 718 | 16.70 | 116.65 | 262 / 6859 |
| 0.17.11 campaign repeat | 0.999× | 10.32 | 77.01 | 9 / 718 | 33.33 | 100.16 | 539 / 6538 |

| Campaign | Day median | Worst day | Queued events | Queued P95 | Ready P95 | Dawn receipt P95 | Next scene after action P95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.11 campaign | 68.23 | 91.92 | 80 | 62.39 | 0.08 | 1.96 | 88.03 |
| 0.17.12 campaign | 70.23 | 90.44 | 39 | 86.27 | 0.08 | 1.77 | 99.99 |
| 0.17.12 campaign repeat | 72.07 | 91.68 | 176 | 39.92 | 0.08 | 1.87 | 99.98 |
| 0.17.11 campaign repeat | 67.86 | 87.36 | 85 | 57.78 | 0.08 | 2.04 | 83.49 |

Each campaign run sustained 0.999× speed and recorded 718 events. Scene intervals above 33 ms fell from 539 in each control to 279 and 262. Scene P95 went from 33.33 to 16.70 ms. Median day processing rose from about 68 to 70–72 ms. Each run had nine inputs over 33 ms. In the first pair the number of queued inputs dropped from 80 to 39. In the reverse comparison it rose from 85 to 176. The subset that queues changes between runs, so its percentile alone can be misleading. The P95 from an injected dawn key to the next scene after its action rose from 83–88 ms to about 100 ms. The results show more regular routine updates alongside persistent day delays and inconsistent command timing.

The repeated 5,000-soldier battles sustained 0.997× speed. Both builds had a scene P95 near 25 ms, a P99 near 50 ms and a worst interval near 75 ms. The control had 28 intervals above 33 ms both times. The new build had 29 and 32. The slowest recorded command in the new build took 27.67 ms. All four battles stayed under 33 ms for event-to-action delay. Scene pacing still needs work.

See the [compact replay records](HeadlessReplay01712.csv) for the full tick and event counts, the 99th percentile of scene intervals and the split between immediate and queued input. To keep a summary without retaining raw logs, pipe a replay into the [summary script](../../Tests/ConvertTo-SeatReplaySummary.ps1).

```powershell
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.12 -Trial campaign |
    .\Tests\ConvertTo-SeatReplaySummary.ps1 -Trial campaign -Run 1
```

To run each headless trial again, pass either version to the [replay script](../../Tests/Measure-SeatReplay.ps1). Reserve [displayed measurements](../../Tests/Measure-Battlefield.ps1) for a free desktop.

```powershell
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.12 -Trial battle -Spread
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.12 -Trial campaign
```

## 0.17.11 Windows preview

### Matched simulation trials

Both runners used the same 0.17.11 gameplay, production rules and Release tests. The control preceded the spatial and clearance changes. The second pair ran in reverse order. The campaign replay used a copied 20-nation checkpoint with 4,525 residents for 960 ticks. Each run observed the same nine day changes after warm-up. The battle ran 320 ticks with 2,500 soldiers per side. Times are in milliseconds. A slice is one block of simulation work before returning control to the host.

| Workload | Day median / worst | Tick mean / P95 | Slowest tick | Slice P95 / worst |
| --- | ---: | ---: | ---: | ---: |
| Campaign control | 157.90 / 226.15 | 15.25 / 33.91 | 226.15 | 9.36 / 30.63 |
| Campaign updated | 118.71 / 127.85 | 10.95 / 22.98 | 127.85 | 8.58 / 28.69 |
| Campaign updated repeat | 117.20 / 152.82 | 12.27 / 26.41 | 152.82 | 8.89 / 29.46 |
| Campaign control repeat | 136.51 / 196.75 | 13.78 / 27.64 | 196.75 | 9.07 / 35.95 |
| Battle control | — | 15.81 / 41.00 | 78.93 | 9.74 / 19.00 |
| Battle updated | — | 13.83 / 34.54 | 65.89 | 9.48 / 17.99 |
| Battle updated repeat | — | 14.95 / 38.85 | 69.20 | 9.29 / 18.22 |
| Battle control repeat | — | 16.91 / 41.82 | 83.90 | 9.37 / 19.81 |

Each set of four runs reached an identical final state. The campaign digest started with `C7D6536D042183DD` and the battle digest with `6B96720699DC2A46`. Campaign allocations fell from about 1,045 to 1,018 MiB. CPU time and allocation describe work across the replay. They do not predict the duration of a displayed frame.

The updated code uses bounded spatial tables with sparse storage outside the main area. Troops check minimum separation before looking up mounted clearance. Reusing a static movement check requires the same endpoints, an unchanged obstacle revision and matching access. Nearby moving people still affect movement. At slower frame cadences the Windows scene can give more time to simulation when the crowd is inexpensive to draw. High refresh rates keep the smaller budget.

To repeat the simulation run, use the [Release runner](Testing.md) with a copied checkpoint. The control here isolates the code change. The packaged comparison below also includes changes in government behaviour.

```powershell
dotnet $runner --pacing $checkpoint 120 warm budget final
dotnet $runner --pacing battle-2500 40 warm budget final
```

### Packaged scene and input replays

The Windows tests ran sequentially after the simulation suite. Each replay used a disposable profile, dummy audio and a headless 1440 × 900 viewport. The battle ran for 40 seconds with 5,000 soldiers, 300 selected, a 40 Hz cap and 320 ticks. The copied campaign ran for 120 seconds with a 60 Hz cap, 960 ticks and nine day changes. Input timing runs from a synthetic event in the viewport to its effect in the simulation. A scene interval measures time between updates inside the game. Display and physical input delay are outside the measurement.

| Windows run | Speed | Input P95 | Worst input | Inputs over 33 ms | Scene P95 | Worst interval | Intervals over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.10 battle | 0.996× | 7.76 | 26.06 | 0 / 147 | 49.87 | 125.17 | 77 / 1482 |
| 0.17.11 battle | 0.997× | 1.73 | 34.91 | 1 / 147 | 25.13 | 75.06 | 55 / 1524 |
| 0.17.10 battle repeat | 0.996× | 15.59 | 64.60 | 1 / 147 | 50.02 | 125.08 | 113 / 1412 |
| 0.17.11 battle repeat | 0.995× | 11.82 | 32.89 | 0 / 146 | 50.01 | 125.10 | 118 / 1416 |
| 0.17.10 campaign | 0.999× | 10.96 | 141.84 | 11 / 720 | 33.49 | 304.68 | 932 / 5795 |
| 0.17.11 campaign | 0.999× | 13.28 | 131.98 | 15 / 721 | 33.38 | 158.72 | 934 / 5934 |
| 0.17.11 campaign repeat | 0.998× | 4.93 | 153.88 | 10 / 721 | 33.40 | 181.83 | 920 / 5858 |
| 0.17.10 campaign repeat | 0.999× | 5.11 | 149.91 | 9 / 721 | 33.85 | 175.60 | 944 / 5757 |

| Campaign | Day median | Worst day | Queued events | Queued P95 | Ready P95 | Dawn receipt P95 | Next scene after action P95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.10 campaign | 121.15 | 150.82 | 156 | 74.97 | 0.22 | 3.43 | 154.55 |
| 0.17.11 campaign | 116.77 | 140.80 | 128 | 87.27 | 0.23 | 3.75 | 142.07 |
| 0.17.11 campaign repeat | 125.79 | 162.88 | 100 | 118.46 | 0.22 | 3.50 | 165.16 |
| 0.17.10 campaign repeat | 128.02 | 158.45 | 144 | 75.16 | 0.23 | 2.39 | 158.86 |

The test order was 0.17.11 battle, 0.17.10 battle, 0.17.10 campaign and 0.17.11 campaign. We repeated both battles in the same order and the campaigns in reverse. Both builds sustained approximately normal speed. In battle, overall input P95 was lower on the new build in each pair. The first scene P95 improvement did not repeat. Intervals above 33 ms fell from 77 to 55 on the first comparison and rose from 113 to 118 on the second.

The campaign median day improved by 4.38 ms and 2.24 ms. The worst day improved in the first pair and worsened in the second. Fewer commands arrived while simulation work was pending, yet queued input P95 regressed in both comparisons. It rose from 74.97 to 87.27 ms and from 75.16 to 118.46 ms. Ready events took less than 0.24 ms at P95 throughout. For the next timing investigation, separate the wait for a pending simulation slice from the time spent applying the command. Retest with displayed frames and physical input before claiming a responsiveness improvement.

To run each headless trial again, pass either version to the [replay script](../../Tests/Measure-SeatReplay.ps1). Reserve [displayed measurements](../../Tests/Measure-Battlefield.ps1) for a free desktop.

```powershell
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.11 -Trial battle -Spread
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.11 -Trial campaign
```

## 0.17.10 Windows preview

### Windows scene and input replays

Both [0.17.10](../../Play%20SOVEREIGN%200.17.10%20Dev.cmd) and 0.17.9 ran sequentially with the simulation checks finished. The order was 0.17.10 battle and campaign, 0.17.9 battle and campaign, then a repeat battle on 0.17.10. The last two campaigns ran in reverse order, 0.17.9 followed by 0.17.10. The desktop remained in use. Each run used a fresh headless profile with dummy audio at 1440 × 900. The frame caps were 40 Hz in battle and 60 Hz in the campaign. Timings below are milliseconds. Input measures the time from a synthetic viewport event until the command took effect. Scene intervals do not measure display refresh or physical input latency.

| Version and trial | Speed | Input P95 | Worst input | Inputs over 33 ms | Interval P95 | Worst interval | Intervals over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.9 battle | 0.996× | 13.14 | 59.61 | 2 / 147 | 50.01 | 151.43 | 109 / 1,424 |
| 0.17.10 battle | 0.994× | 14.21 | 55.42 | 3 / 147 | 50.04 | 151.70 | 110 / 1,400 |
| 0.17.10 repeat battle | 0.996× | 4.53 | 39.35 | 1 / 147 | 49.97 | 100.02 | 88 / 1,478 |
| 0.17.9 campaign | 0.999× | 11.12 | 181.96 | 12 / 720 | 33.37 | 209.28 | 919 / 5,910 |
| 0.17.10 campaign | 0.999× | 5.59 | 146.64 | 9 / 721 | 33.44 | 174.20 | 938 / 5,810 |
| 0.17.9 repeat campaign | 0.999× | 9.36 | 152.59 | 12 / 724 | 33.37 | 179.88 | 923 / 5,903 |
| 0.17.10 repeat campaign | 0.999× | 9.22 | 162.58 | 11 / 719 | 33.36 | 194.74 | 903 / 5,947 |

The 320-tick battle simulated 5,000 soldiers with 300 selected. Timing varied substantially on the repeat. The P95 scene interval stayed around 50 ms in all three trials. The two new battle runs had 18 and 11 events arrive during pending work, compared with 17 on the previous build.

The campaign started with 20 nations and 4,525 residents. Each run covered 960 ticks and nine day changes. Queued events arrived during pending work. Ready events could be processed immediately. The last two columns follow a key press at dawn until the game acknowledged it and until the first scene update after the command took effect.

| Campaign run | Median day | Worst day | Queued events | Queued input P95 | Ready input P95 | Receipt P95 | Next scene P95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.9 first | 100.03 | 190.31 | 185 | 44.97 | 0.17 | 2.65 | 192.94 |
| 0.17.10 first | 118.80 | 155.19 | 155 | 79.72 | 0.20 | 2.79 | 157.55 |
| 0.17.9 repeat | 95.91 | 162.08 | 134 | 77.50 | 0.16 | 2.60 | 163.19 |
| 0.17.10 repeat | 90.32 | 170.35 | 170 | 58.40 | 0.17 | 2.11 | 178.07 |

Overall input P95 was lower on 0.17.10 in both pairs. The difference narrowed to 0.14 ms on the repeat. Median day cost, peak day cost and queued input P95 each changed direction between pairs. Both versions sustained normal simulation speed. The two comparisons do not establish a repeatable reduction in day stalls or queued input delay. Collect more paired trials on an idle desktop with displayed frames and physical input.

### Simulation before and after the performance changes

Both Release runners include the same gameplay changes. The control preceded the movement, pantry and census changes. Each run warmed up before collecting measurements. The machine was in use. Timings below are milliseconds and describe this run only. These checks omit the renderer and command input.

| Trial | Mean tick | Tick P95 | Peak tick | Slice P95 | Longest slice |
| --- | ---: | ---: | ---: | ---: | ---: |
| 960 campaign ticks, control | 14.49 | 31.85 | 197.41 | 9.43 | 41.40 |
| Same campaign, revised | 14.41 | 29.62 | 186.28 | 9.05 | 31.03 |
| 320 battle ticks, control | 16.83 | 40.94 | 83.26 | 9.14 | 21.36 |
| Same battle, revised | 15.90 | 37.17 | 72.18 | 9.32 | 18.19 |

The nine campaign day boundaries took 125.53 ms median before and 143.84 ms after. The peak fell but the median rose. Both campaign runs allocated about 1,045 MiB cumulatively. Overall movement cost fell from 5,671 to 5,455 ms in the campaign and 3,679 to 3,477 ms in battle. Campaign meal costs barely moved. Both battle runs recorded 2,796 routes, 2,157 strikes and 140 deaths. Campaign route requests differed by 32. Final state checksums matched for each pair.

* The spatial grid tracks districts within one cell of a mount. Infantry can use the smaller clearance search outside those districts. The exact live obstruction check still decides each step. Soldiers retain a slope only for exact coordinates from the same terrain.
* A day’s pantry lists preserve the order of withdrawals and rebuild when a store is added. The population and payroll counts reuse the movement roster.
* The Windows view can receive buffered events on unfinished slices of at least six milliseconds. Gameplay orders wait for the completed tick. A held battle frame can use more simulation time if the scene was cheap to draw. After that tick the view presents before starting another.

```powershell
dotnet $runner --pacing $checkpoint 120 warm budget final
dotnet $runner --pacing battle-2500 40 warm budget final
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.10 -Trial battle -Spread
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.10 -Trial campaign
```

## 0.17.9 Windows preview

The installed [0.17.9 build](../../Play%20SOVEREIGN%200.17.9%20Dev.cmd) ran headlessly with dummy audio and separate profiles after the simulation suite finished. The desktop was in use. No benchmark window opened. Timing is in milliseconds. The earlier paired 0.17.7 and 0.17.8 tests below had another simulation check running, so direct comparisons cannot attribute the timing differences to code changes.

| Workload | Ticks | Speed | Input P95 | Worst input | Inputs over 33 ms | Interval P95 | Worst interval | Intervals over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 5,000 soldiers, 300 selected, 40 s | 320 | 0.995× | 9.63 | 37.90 | 1 / 147 | 49.98 | 125.05 | 103 / 1,456 |
| Copied checkpoint, 20 nations, 4,525 residents, 120 s | 960 | 0.999× | 13.11 | 169.82 | 12 / 717 | 33.42 | 194.33 | 935 / 5,849 |

The nine campaign day changes took a median of 100.53 ms and peaked at 179.55 ms. Of 717 inputs, 152 arrived behind other work. Those took 74.16 ms at P95 against 0.18 ms for ready inputs. Dawn key P95 was 2.66 ms to receipt and 177.67 ms through the next scene update after action. Simulation speed remained close to the target in both tests. The long intervals and input delays remain unresolved. Repeat on an idle desktop. Displayed frame times and physical input latency require a graphical test.

```powershell
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.9 -Trial battle -Spread
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.9 -Trial campaign
```

## 0.17.8 Windows preview

The [new export](../../Play%20SOVEREIGN%200.17.8%20Dev.cmd) ran both headless replays first, followed by 0.17.7 under comparable background load. One replay ran at a time with dummy audio, normal simulation speed and a disposable profile. A separate simulation test worker ran at idle priority. The desktop was in use. These numbers measure event receipt to command acceptance and the interval between scene updates. They cannot measure physical input, displayed frames or high-DPI rendering.

| Version and workload | Speed | Input P95 ms | Worst ms | Inputs over 33 ms | Interval P95 ms | Worst ms | Intervals over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.8 battle | 0.994× | 25.16 | 51.45 | 4 / 146 | 74.94 | 153.30 | 153 / 1,323 |
| 0.17.7 battle | 0.994× | 23.78 | 79.08 | 5 / 146 | 74.82 | 175.00 | 154 / 1,321 |
| 0.17.8 campaign | 0.998× | 15.27 | 158.45 | 16 / 719 | 33.81 | 185.25 | 941 / 5,734 |
| 0.17.7 campaign | 0.998× | 14.54 | 152.52 | 15 / 720 | 49.87 | 179.48 | 940 / 5,729 |

The 40-second battle ran 320 ticks with 5,000 soldiers and 300 selected. The 120-second copied checkpoint ran 960 ticks with 20 nations and 4,525 residents. Across nine day changes, the new build took 135.92 ms median and 169.45 ms peak against 131.71 and 162.27 ms. Inputs arriving behind queued work numbered 179 versus 162, with P95 waits of 77.41 versus 74.71 ms. Ready inputs took 0.23 versus 0.24 ms at P95. Dawn key P95 was 3.24 ms to receipt and 168.67 ms through the next scene update after action, compared with 2.92 and 162.73 ms.

The new campaign median was 3.2% slower in this pair. Both runs were materially slower than the earlier 0.17.7 session below. One pair cannot establish causation. Daily work, queueing and long intervals remain unresolved. Repeat on an idle desktop before release, alternating build order. The windowed command was checked with `-WhatIf` only.

```powershell
foreach ($version in '0.17.8','0.17.7') {
    .\Tests\Measure-SeatReplay.ps1 -Build $version -Trial battle -Spread
    .\Tests\Measure-SeatReplay.ps1 -Build $version -Trial campaign
}
.\Tests\Measure-Battlefield.ps1 -Build 0.17.8 -WhatIf
```

## 0.17.7 Windows preview

The installed [Windows build](../../Play%20SOVEREIGN%200.17.7%20Dev.cmd) ran headlessly at normal speed with dummy audio, one workload at a time. The [replay](../../Tests/Measure-SeatReplay.ps1) measures in-process event receipt through command acceptance and scene update intervals. Times are in milliseconds. No test window was opened.

| Workload | Ticks | Speed | Input P95 | Worst input | Inputs over 33 ms | Interval P95 | Worst interval | Intervals over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 5,000 soldiers, 300 selected, 40 s | 320 | 0.997× | 5.72 | 16.66 | 0 / 146 | 25.05 | 75.05 | 55 / 1,525 |
| Copied checkpoint, 20 nations, 4,525 residents, 120 s | 960 | 0.999× | 2.17 | 96.48 | 9 / 722 | 33.34 | 121.31 | 773 / 6,182 |

The nine day changes required 74.98 ms median work and 106.05 ms at the peak. Of 722 inputs, 41 arrived behind queued work and their P95 was 75.57 ms. Ready inputs had a P95 of 0.10 ms. Dawn key P95 was 2.02 ms to receipt and 104.64 ms until the next scene frame after action. The previous paired 0.17.6 run also had nine inputs over 33 ms. This single comparison cannot show whether the reduction in median daily work is repeatable. Visible frame presentation, high DPI and physical input still need a desktop trial.

```powershell
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.7 -Trial battle -Spread
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.7 -Trial campaign
```

## 0.17.6 Windows preview

These [headless replays](../../Tests/Measure-SeatReplay.ps1) use the installed Windows exports, dummy audio and temporary profiles at normal speed. They measure in-process input events through command acceptance and intervals between scene updates. The 40 Hz battle used 5,000 soldiers with 300 selected for 40 seconds. The 60 Hz campaign used a copied checkpoint with 20 countries and 4,525 residents for 120 seconds. Each campaign contained nine day changes.

| Workload | Ticks | Speed | Input P95 | Worst input | Inputs over 33 ms | Interval P95 | Worst interval | Intervals over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Battle 0.17.6 | 320 | 0.996× | 3.96 | 30.31 | 0 / 147 | 49.94 | 100.03 | 77 / 1494 |
| Campaign 0.17.6 first | 960 | 0.999× | 12.14 | 134.23 | 11 / 721 | 33.35 | 166.70 | 921 / 5978 |
| Campaign 0.17.5 paired | 960 | 0.999× | 3.23 | 113.55 | 9 / 726 | 33.34 | 140.84 | 874 / 6050 |
| Campaign 0.17.6 paired | 960 | 0.999× | 0.15 | 98.04 | 9 / 724 | 33.34 | 122.62 | 786 / 6168 |

Times are milliseconds. The first campaign replay prompted a comparison using 0.17.5 immediately followed by 0.17.6. Both used the same checkpoint and replay settings after the other simulations finished. Queued inputs arrived while earlier work was pending. The dawn key test records the time until receipt and until the next scene frame after executing the order.

| Campaign | Daily median | Daily peak | Queued inputs | Queued P95 | Ready P95 | Dawn receipt P95 | Dawn next frame P95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.6 first | 97.61 | 143.32 | 168 | 50.67 | 0.14 | 2.50 | 145.25 |
| 0.17.5 paired | 91.50 | 122.66 | 99 | 81.75 | 0.10 | 2.07 | 124.16 |
| 0.17.6 paired | 80.55 | 107.83 | 29 | 84.33 | 0.10 | 1.91 | 105.97 |

The earlier 0.17.5 daily median was 76.31 ms. The control here measured 91.50 ms. Background load can affect individual runs. Neither these trials nor an average speed near 1× certify stable displayed frame times, physical input response or the absence of a regression. Daily work and large battle pacing still need attention.

The paired run improved on the control in both daily median and peak. Nine input events exceeded 33 ms on each build. The paired 0.17.6 P95 includes only 29 queued inputs in 724 events, so the overall P95 hides most of the wait. Compare the separate queued P95 when diagnosing stalls.

```powershell
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.6 -Trial battle -Spread
foreach ($v in '0.17.6','0.17.5','0.17.6') {
    .\Tests\Measure-SeatReplay.ps1 -Build $v -Trial campaign
}
```

## 0.17.5 Windows preview

Both trials used the [headless replay](../../Tests/Measure-SeatReplay.ps1) against the installed Release export at 1× after the regression suite. The 40 Hz spread battle lasted 40 seconds with 5,000 soldiers and 300 selected. The 60 Hz campaign lasted 120 seconds with 20 countries and 4,525 inhabitants in a copied checkpoint. Both used dummy audio and disposable profiles. Times are in milliseconds. Input measures the first simulated viewport event through command acceptance.

| Scenario | Version | Ticks | Input P95 | Worst input | Scene interval P95 | Worst interval | Peak scene CPU after setup | Intervals over 33 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Battle | 0.17.5 | 320 | 3.82 | 50.96 | 49.99 | 150.01 | 18.48 | 81 / 1489 |
| Campaign | 0.17.5 | 960 | 2.49 | 106.74 | 33.34 | 134.37 | 26.84 | 739 / 6219 |

The battle sustained 0.996×. Two of 146 inputs exceeded 33 ms. Ten arrived during pending work. The campaign sustained 0.999×. Nine of 727 inputs exceeded 33 ms. Of these 727 inputs, 126 arrived during pending work and that group had a P95 of 59.63 ms. The other inputs had a P95 of 0.09 ms. The median of nine daily updates was 76.31 ms and the slowest took 116.06 ms.

The previous campaign recorded 96.96 ms median daily work and a 125.56 ms peak. Input P95 rose from 0.15 ms to 2.49 ms. Daily delays and large battle intervals remain observable. These single runs cannot separate simulation changes from background load. The tests do not measure physical input, rendering or display latency. Leave windowed benchmarks for an idle machine.

```powershell
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.5 -Trial battle -Spread
.\Tests\Measure-SeatReplay.ps1 -Build 0.17.5 -Trial campaign
```

## 0.17.3 verified preview

The [Windows preview](Testing.md#0173-windows-preview) ran headless at 1×, with dummy audio, below-normal priority and one .NET processor. The 122 simulation commands finished before these trials. Each [spread battle](Testing.md#repeating-the-headless-measurements) ran 40 seconds at 40 Hz with 5,000 soldiers and 300 selected. The 60 Hz campaign replayed 120 seconds from a 20-country checkpoint with 4,525 residents. A separate Age 1 comparison ran between the campaign and the final two consecutive battles. Times are in milliseconds.

| Scenario | Version | Ticks | Input P95 | Worst input | Scene interval P95 | Worst interval | Peak scene CPU after setup | Intervals over 33 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| First battle | 0.17.3 | 320 | 3.40 | 55.26 | 49.93 | 100.14 | 16.15 | 79 / 1489 |
| Campaign | 0.17.3 | 960 | 0.15 | 115.92 | 33.35 | 142.79 | 12.81 | 889 / 6003 |
| Control battle | 0.17.2 | 320 | 10.08 | 38.25 | 49.99 | 125.10 | 15.90 | 87 / 1481 |
| Repeat battle | 0.17.3 | 320 | 2.69 | 39.01 | 49.86 | 100.16 | 18.13 | 78 / 1495 |

Each battle delivered 320 simulation ticks and 147 input samples. Each had one sample over 33 ms. The two 0.17.3 battles had ten samples arriving during pending work apiece. The 0.17.2 control had thirteen. Input P95 varied from 2.69 to 10.08 ms, while all three scene interval P95s were close to 50 ms. The earlier 0.17.2 runs below recorded intervals close to 25 ms at P95. The variability affects both versions. A single pair cannot separate machine load from a change to the game.

The campaign sustained 0.999× with 960 simulation ticks. Of 727 input bursts, 19 arrived during pending work and nine exceeded 33 ms. Input P99 was 67.86 ms. The other 708 bursts had P95 of 0.14 ms. Daily work over nine changes of day took a median 96.96 ms and peaked at 125.56 ms. The earlier 0.17.2 run measured 88.68 and 115.81 ms. No individual simulation slice exceeded 33 ms in the new campaign, but 31 whole ticks did. A command can still wait for several slices to complete.

The preview retains the earlier pacing rules. Timing ends at a consistent game state. Display presentation, audio playback, device latency, different game speeds and the worst daily delays remain open. Only the windowed command preview ran. Repeat on an idle desktop before drawing a release conclusion.

## 0.17.2 verified preview

The [Windows preview](Testing.md#0172-windows-preview) ran at 1× in disposable profiles with dummy audio, below-normal priority and one .NET processor. The simulation suite had finished. The 40 Hz spread battle used 5,000 soldiers and 300 selected for 40 seconds. The 60 Hz campaign replayed 120 seconds from a 20-country checkpoint with 4,525 residents. The last two battles used the same spread settings in successive runs. See the [replay instructions](Testing.md#repeating-the-headless-measurements). All times below are milliseconds.

At 1× with at least 950 citizens visible and eight army wings, four qualifying intervals can increase the routine budget for simulation work. An interval qualifies after a cheap draw without simulation work, with 22–35 ms between frames and a draw costing at most 8 ms. With a scene estimate of at most 8 ms, the game then permits up to 15 ms for the simulation within a combined allowance of 21 ms. The normal allowance returns when the timing conditions break. Existing allowances for input, dawn and catching up still apply. Neither budget is a guarantee of a particular frame time.

| Scenario | Version | Ticks | Input P95 | Worst input | Scene interval P95 | Worst interval | Peak scene CPU after setup | Intervals over 33 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| First battle | 0.17.2 | 320 | 2.33 | 41.19 | 25.22 | 100.00 | 16.32 | 68 / 1511 |
| Campaign | 0.17.2 | 960 | 2.61 | 105.79 | 33.34 | 131.34 | 11.07 | 837 / 6102 |
| Paired battle, earlier build | 0.17.1 | 320 | 6.94 | 58.10 | 50.00 | 124.99 | 14.86 | 94 / 1461 |
| Paired battle, new build | 0.17.2 | 320 | 1.84 | 41.48 | 25.25 | 75.34 | 15.94 | 63 / 1514 |
| Campaign repeated on earlier build | 0.17.1 | 960 | 4.89 | 97.96 | 33.34 | 123.47 | 10.90 | 887 / 6044 |

The two paired battles each ran at 0.996× and produced 146 input samples. Input P95 fell from 6.94 to 1.84 ms. The new build recorded nine inputs with work queued, down from 13. Both had one input over 33 ms. Scene interval P95 fell from 50.00 to 25.25 ms, with 63 intervals above 33 ms compared with 94. The scene still stalled for up to 75.34 ms.

The simulation did more work in each long slice. Slice P95 rose from 11.78 to 15.28 ms as the slice count fell from 449 to 396. Maximum scene CPU after setup rose from 14.86 to 15.94 ms. The higher allowance helped in these two spread tests. Keep checking slow draws, high-refresh displays and busy frames outside the headless workload.

The first battle ran at 0.996×. Seven of 146 simulated inputs arrived while work was queued and one took over 33 ms. Tick work had a median of 6.30 ms and a P95 of 23.96 ms. Its 399 simulation slices had a P95 of 15.25 ms and a maximum of 18.11 ms. A tick can span several slices.

The campaign ran at 0.999× and completed all 960 ticks. Typical input was faster than the previous recorded sample. The P95 fell from 3.96 to 2.61 ms. The worst case rose from 96.67 to 105.79 ms and nine of 727 inputs took over 33 ms. The 85 inputs arriving with work queued had a P95 of 78.85 ms. The other 642 had a P95 of 0.12 ms. There were 2,032 simulation slices. Slice P95 was 8.07 ms and the longest was 22.41 ms.

Across nine day changes the median daily work rose from 87.835 to 88.682 ms and the peak from 106.56 to 115.81 ms. The longest wait for the game to acknowledge the dawn key was 2.71 ms. The next frame after the requested action took 87.15 ms at the median and up to 114.68 ms from the key event. Quick acknowledgement still leaves a perceptible delay in the result. The campaign was repeated on 0.17.1 after the two paired battles. This same-session comparison measured 83.51 ms median and 108.23 ms peak daily work for 0.17.1, against 88.68 and 115.81 ms for 0.17.2. The earlier build had 9 simulated inputs above 33 ms and 219 arrivals with work queued. Each build has only nine day changes here. This evidence is too limited to establish a lasting change in daily work. The previous-session numbers above remain useful for judging variation. Repeat these measurements under comparable idle conditions.

Input timing ends at the game committing the simulated event. Scene intervals measure the game loop. The runs do not capture physical input, GPU presentation or audible playback. The graphical benchmark received a command preview only.

### Yielding and repeatability

The separate console diagnostic used the final Release runner. Set `$copy` to the file returned by `Get-Item` on the read-only campaign copy in the [test setup](Testing.md#repeating-the-headless-measurements). The runs overlapped other checks and include extra instrumentation. Use these to locate slow work and check determinism. Compare release latency using the Windows replays above.

```powershell
dotnet $runner --pacing $copy.FullName 120 warm budget final
dotnet $runner --pacing $copy.FullName 120 warm slice final
```

Both advanced 960 ticks across nine day changes and returned the same final state hash, `F1D84C5817FB49DE4541E846028054AC5002B34F12EEDD77DE0A46539BEF85A1`. The timed run took 2,611 slices, with a 9.13 ms P95 and 36.12 ms maximum. Fourteen ran over 20 ms and one over 33 ms. Forcing yields took 164,530 slices, with a 0.24 ms P95 and 28.08 ms maximum. Four ran over 20 ms. The scheduler can divide work without changing this final state. Repeated yields still leave long individual operations.

The timed diagnostic measured 151.01 ms median day work and 176.05 ms worst. The forced yields measured 138.61 and 188.12 ms. Daily economy, strategy, food, services and research each appeared among the slowest stages on at least one of the nine timed boundaries. One delivery route took 30.12 ms. Profile that route and the daily phases separately before changing the scheduler again. The [progress report](Progress.md) tracks the remaining verification.

## 0.17.1 verified preview

The [Windows package](Testing.md#0171-windows-preview) ran headlessly in disposable profiles at below-normal priority, with one .NET processor, dummy audio and 1× speed. The other simulation checks had finished. The first two runs were the 40 Hz spread battle with 5,000 soldiers and 300 selected, then the 60 Hz campaign with 20 countries and 4,525 residents at the checkpoint. A second comparison ran the previous battle package immediately before the new one. Run the [replay commands](Testing.md#repeating-the-headless-measurements) sequentially. Use the spread switch for both battle versions. Times below are milliseconds.

| Scenario | Version | Ticks | Input P95 | Worst input | Scene interval P95 | Worst interval | Peak scene CPU after setup | Intervals over 33 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| First battle | 0.17.1 | 320 | 8.93 | 55.38 | 50.00 | 124.96 | 14.78 | 97 / 1455 |
| Campaign | 0.17.1 | 960 | 3.96 | 96.67 | 33.34 | 121.03 | 15.44 | 822 / 6119 |
| Paired battle, earlier build | 0.17.0 | 320 | 5.80 | 56.01 | 50.00 | 125.03 | 14.65 | 98 / 1447 |
| Paired battle, new build | 0.17.1 | 320 | 13.19 | 50.20 | 50.01 | 125.03 | 16.70 | 124 / 1410 |

The first battle measured 0.996×. Of 146 simulated inputs, 14 encountered queued work and 1 took more than 33 ms. The earlier published P95 was 6.78 ms. In the back-to-back comparison, the earlier build recorded 15 inputs with queued work and the newer build 18. Both 0.17.1 samples showed higher P95 than the earlier version. Treat this as a possible regression until repeated on an idle desktop. The two paired runs each had two simulated inputs above 33 ms. The interval distribution still contains long frames.

The campaign ran at 0.999×. Across nine day changes, median work was 87.835 ms and peak work 106.56 ms. The previous sample measured 91.52 and 110.46 ms. Of 727 simulated inputs, 9 exceeded 33 ms. P95 was 54.06 ms for the 141 inputs with work queued and 0.11 ms for the others. Overall P95 increased from 3.09 to 3.96 ms, while the worst wait decreased from 100.87 to 96.67 ms.

The endpoint is the game committing a simulated viewport event. Physical input, Windows presentation timing and audio playback remain unmeasured. The graphical benchmark received a command preview only. The [next checks](Progress.md) include repeating the measurements on an idle desktop.

## 0.17.0 verified preview

The [isolated x64 release](Testing.md#0170-windows-preview) ran the spread battle at 40 Hz for 40 seconds and the 20-country campaign at 60 Hz for 120 seconds. Each used dummy audio, one .NET processor, below-normal priority, 1× speed and a fresh disposable profile. The simulation test runner was idle during both measurements. These are single headless samples. Times are milliseconds.

| Workload | Ticks | Input to commit P95 | Worst input wait | Scene interval P95 | Worst interval | Peak scene CPU after setup |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 5,000 soldiers, 300 selected | 320 | 6.78 | 55.08 | 50.00 | 100.13 | 15.54 |
| 20 countries, 4,525 residents | 960 | 3.09 | 100.87 | 33.34 | 125.63 | 8.80 |

Of 146 battle events, 13 arrived with earlier work still queued. One event exceeded 33 ms. The other 133 events had a P95 of 0.13 ms. The overall P95 was 6.78 ms compared with 7.15 in 0.16.9. The worst input wait increased from 54.39 to 55.08. Of 1,458 scene intervals, 95 exceeded 33 ms, compared with 97 of 1,457 previously.

For nine campaign day changes, median work rose from 85.22 to 91.52 and peak work fell from 119.11 to 110.46. The input P95 was 3.09 across 725 events, compared with 3.11 previously. The 118 events with work queued had a P95 of 68.02. The other 607 had a P95 of 0.11. Nine events took longer than 33 ms. There were 854 scene intervals above 33 ms out of 6,083. Measured speed was 0.999× in the campaign and 0.996× in the battle.

The campaign still shows delays while work is queued. Timing varies with host activity and sampling phase. The endpoint is a consistent simulation state. No physical input or displayed frame timing was measured. The windowed test was checked with `-WhatIf` only. See [memory and retention](Testing.md#audit-and-long-campaign) for the separate 84-year managed memory checks.

## 0.16.9 verified preview

The [Windows release](Testing.md#0169-windows-preview) ran the 40 Hz spread battle, followed by the 60 Hz campaign. Replays used the installed x64 build at 1× speed, one .NET processor, below-normal priority, dummy audio and disposable profiles. The simulation tests finished before these measurements. Times are milliseconds. Each row is one run.

| Workload | Simulation ticks | First input to commit P95 | Worst input wait | Scene interval P95 | Worst interval | Peak scene CPU after setup |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 5,000 soldiers, 300 selected | 320 | 7.15 | 54.39 | 50.00 | 125.02 | 16.57 |
| 20 countries, 4,525 residents | 960 | 3.11 | 109.69 | 33.34 | 134.03 | 8.97 |

Battle input P95 was 7.15 compared with 12.76 in 0.16.8. Of 146 events, 12 arrived with work queued and 1 exceeded 33 ms. Of 1,457 scene intervals, 97 exceeded 33 ms. The previous run had 127 out of 1,385.

The campaign recorded 9 day changes. Median work was 85.22 and peak work 119.11, compared with 98.33 and 136.25 in 0.16.8. Of 722 injected events, 97 arrived with work queued. Their P95 was 74.85 compared with 0.13 for the other 625. Overall P95 was 3.11 compared with 13.79.

These measurements end at a consistent simulation update. Host activity and sampling phase can affect timings. Daily stalls remain visible in the data. The headless setup cannot certify GPU frame pacing, physical clicks or the presentation time of a displayed frame. The windowed test command was checked with `-WhatIf` to preserve the current session.

## 0.16.8 verified preview

The [Windows x64 release](Testing.md#0168-windows-preview) ran first a 40 Hz spread battle, then the copied 60 Hz campaign. A disposable profile, dummy audio, one .NET processor and below-normal priority kept both headless replays separate from the live game. Events originated inside Godot. All times below are milliseconds.

| Workload | Simulation ticks | First input to commit P95 | Worst input wait | Scene interval P95 | Worst interval | Peak scene CPU after setup |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 5,000 soldiers, 300 selected | 320 | 12.76 | 58.84 | 50.05 | 125.28 | 23.25 |
| 20 countries, 4,525 residents | 960 | 13.79 | 127.15 | 33.35 | 156.28 | 20.81 |

The campaign recorded nine day changes. Median work fell from 104.58 to 98.33 and peak work from 159.65 to 136.25. Of 721 simulated events, 193 arrived with work queued. Their P95 was 42.33 compared with 0.14 for the other 528. The overall P95 rose from 12.14 to 13.79. The longest wait fell from 153.81 to 127.15.

The battle recorded 147 events, including 24 queued. Two waits exceeded 33 ms. P95 was between the two previous 0.16.7 measurements of 20.84 and 12.33. Scene updates were more than 33 ms apart in 127 of 1,385 intervals. These trials cannot establish how the displayed frames or physical controls feel. Repeat on an idle desktop before attributing differences to this update.

The [84-year simulation](Testing.md#long-run-repeat) sampled 56,927,416 managed bytes after full collection in year 48 with 1,027 living residents and 80,458,232 in year 80 with 1,029 residents. Peak post-collection memory in the previous preview was 46,810,440 bytes. Reproduce this increase under the same runtime and inspect retained objects across checkpoints. The cause remains open.

## 0.16.7 verified preview

The [separate Windows build](Testing.md#0167-windows-preview) ran the spread battle first, then the copied campaign. Both used the console executable with a disposable profile, dummy audio, headless mode, one .NET processor and below-normal priority. The simulated events enter inside Godot. Display refresh, GPU time and physical input lag require separate graphical tests. Timings are in milliseconds.

The 20-nation campaign completed 960 ticks including 9 day changes. The previous preview recorded 102.62 ms median day work and 142.25 ms peak. This run recorded 104.58 and 159.65 ms. Input waits at P95 and maximum were 12.14 and 153.81 ms, compared with 6.62 and 133.23 ms last time. 134 events arrived during unfinished work and waited 87.92 ms at P95. The P95 for the other 586 events was 0.15 ms.

The 5,000-soldier battle had 300 selected. Input waits at P95 and maximum measured 20.84 and 76.03 ms. The 0.16.6 figures were 12.24 and 51.35 ms. Scene work after the first update peaked at 25.74 ms. The samples were collected in different sessions. Repeat on an idle desktop before attributing the differences to a code change.

In the separate matrix, founding save times were 6.83 ms median, 15.20 ms P95 and 848.14 ms maximum. Load times were 40.68, 53.84 and 248.93 ms respectively. The 84-year campaign reached 46,810,440 managed bytes after full collection at peak. Daily delays and long-term memory growth still require investigation.

### Same-session battle comparison

After the first battle and the campaign, the same 40 Hz spread battle ran again in the previous build, followed by the new build. Each trial started with 300 selected soldiers. The event times include wait during ongoing simulation work. CPU scene measurements exclude the first update.

| Build and order | Ticks | Events | Input P95 | Worst input | Scene CPU P95 | Interval P95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.16.7 initial | 320 | 147 | 20.84 | 76.03 | 8.56 | 75.00 |
| 0.16.6 control | 320 | 147 | 10.15 | 41.10 | 6.85 | 50.00 |
| 0.16.7 repeat | 320 | 146 | 12.33 | 64.96 | 8.18 | 50.04 |

The difference between the two 0.16.7 samples is 8.51 ms at P95. The small sample and background load limit conclusions about either build. Further work should separate time waiting on the simulation from drawing and event handling.

### 0.16.7 campaign at 60 Hz

960 ticks, 714 pointer events, 0.998× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 104.58 | 159.65 | 159.65 | 159.65 |
| Simulation slices | 2169 | 5.02 | 11.61 | 20.90 | 39.50 |
| Input event to commit | 720 | 0.08 | 12.14 | 57.44 | 153.81 |
| Dawn key acknowledgement | 9 | 0.06 | 2.47 | 2.47 | 2.47 |
| Dawn key to next pass after action | 9 | 102.11 | 167.68 | 167.68 | 167.68 |
| Arrived during unfinished work | 134 | 5.89 | 87.92 | 147.16 | 153.81 |
| Arrived with a committed world | 586 | 0.08 | 0.15 | 0.25 | 24.74 |
| CPU scene work | 5951 | 1.44 | 4.73 | 6.87 | 586.08 |
| CPU scene work after first update | 5950 | 1.44 | 4.72 | 6.85 | 14.65 |
| Scene intervals | 5950 | 16.67 | 33.36 | 66.63 | 184.27 |

### 0.16.7 spread battle at 40 Hz

320 ticks, 145 pointer events, 0.995× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 34.92 | 34.92 | 34.92 | 34.92 |
| Simulation slices | 577 | 8.00 | 10.76 | 16.29 | 20.39 |
| Input event to commit | 147 | 0.11 | 20.84 | 34.52 | 76.03 |
| Dawn key acknowledgement | 2 | 2.31 | 2.31 | 2.31 | 2.31 |
| Dawn key to next pass after action | 2 | 65.45 | 65.45 | 65.45 | 65.45 |
| Arrived during unfinished work | 28 | 6.78 | 34.52 | 76.03 | 76.03 |
| Arrived with a committed world | 119 | 0.10 | 0.19 | 0.25 | 20.84 |
| CPU scene work | 1331 | 6.41 | 8.56 | 10.60 | 408.08 |
| CPU scene work after first update | 1330 | 6.41 | 8.56 | 10.58 | 25.74 |
| Scene intervals | 1330 | 25.01 | 75.00 | 90.48 | 150.04 |

## 0.16.6 verified preview

The separate Windows x64 preview matches the [tested runtime and DLL](Testing.md#0166-windows-preview). The 12,240 Age openings used the existing simulation runner. Founding saves took 7.91 ms median, 13.00 ms P95 and 737.12 ms maximum. Loads took 46.84 ms median, 74.81 ms P95 and 554.06 ms maximum. The [long campaign](Testing.md#two-courts-across-84-years) showed continuing growth in live managed memory.

This build reuses household work lists for shop purchases, preserves individual legacy accounts and skips wage-sale work when the national inventory has no eligible surplus. Local sales check freight routes once per proposed sale. The institution layer visits a single project per country, builds models on demand and reuses them when zoom changes. These design changes have no isolated performance estimate.

Both trials used the exported console executable, one .NET processor, below-normal priority, dummy audio and a separate disposable profile. The replay dispatches events inside Godot. Its timings do not measure monitor refresh, displayed frames, GPU load or hardware input. Day work includes several simulation slices. All table times are milliseconds.

The 20-nation replay completed 960 ticks and 9 day changes. Comparing the recorded 0.16.5 and 0.16.6 runs, median day work went from 105.91 to 102.62 ms and peak day work from 145.64 to 142.25 ms. The 95th percentile input wait went from 19.65 to 6.62 ms, with the maximum changing from 136.76 to 133.23 ms. Of 720 incoming events, 89 arrived before the current work was committed. Within that group P95 was 92.24 ms, up from 47.65 ms in the previous preview. The smaller share of arrivals during unfinished work helped lower the overall P95. The other 631 had a P95 of 0.13 ms.

The 40 Hz battle had 5,000 soldiers and 300 selected. Input P95 of 12.24 ms and worst wait of 51.35 ms fell within the previous preview's range. Scene CPU time after startup peaked at 25.08 ms, compared with 19.42 and 21.52 ms in the two previous runs. The workloads ran serially, with the battle first. Samples came from different sessions. Repeat paired measurements on an idle desktop before assigning a change to the simulation or renderer.

### 0.16.6 campaign at 60 Hz

960 ticks, 717 pointer events, 0.999× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 102.62 | 142.25 | 142.25 | 142.25 |
| Simulation slices | 2191 | 5.02 | 8.90 | 20.26 | 35.89 |
| Input event to commit | 720 | 0.08 | 6.62 | 70.65 | 133.23 |
| Dawn key acknowledgement | 9 | 0.06 | 2.28 | 2.28 | 2.28 |
| Dawn key to next pass after action | 9 | 101.41 | 143.94 | 143.94 | 143.94 |
| Arrived during unfinished work | 89 | 4.27 | 92.24 | 133.23 | 133.23 |
| Arrived with a committed world | 631 | 0.07 | 0.13 | 0.18 | 19.56 |
| CPU scene work | 5935 | 1.36 | 4.62 | 6.48 | 550.39 |
| CPU scene work after first update | 5934 | 1.36 | 4.61 | 6.47 | 13.85 |
| Scene intervals | 5934 | 16.67 | 33.36 | 50.79 | 160.60 |

### 0.16.6 spread battle at 40 Hz

320 ticks, 145 pointer events, 0.995× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 34.88 | 34.88 | 34.88 | 34.88 |
| Simulation slices | 537 | 8.00 | 11.07 | 16.07 | 20.09 |
| Input event to commit | 147 | 0.10 | 12.24 | 34.40 | 51.35 |
| Dawn key acknowledgement | 2 | 2.56 | 2.56 | 2.56 | 2.56 |
| Dawn key to next pass after action | 2 | 54.76 | 54.76 | 54.76 | 54.76 |
| Arrived during unfinished work | 24 | 8.93 | 34.40 | 51.35 | 51.35 |
| Arrived with a committed world | 123 | 0.09 | 0.22 | 0.24 | 18.55 |
| CPU scene work | 1373 | 5.83 | 9.05 | 11.40 | 345.76 |
| CPU scene work after first update | 1372 | 5.83 | 9.04 | 11.23 | 25.08 |
| Scene intervals | 1372 | 25.01 | 50.02 | 100.06 | 150.05 |

## 0.16.5 verified preview

The Windows x64 DLL matches SHA-256 `44D44024B998210940F1AD23BB5B8C9BCE9EF5D538B16AEA45F636557C721711`. The export and smoke checks used 853 matching source and data inputs. Both tiering switches remained disabled. All 83 simulation checks used 850 matching inputs. The founding matrix recorded in-memory save times of 5.07 ms median, 11.88 ms P95 and 731.33 ms maximum. Loads were 33.91 ms median, 44.23 ms P95 and 195.43 ms maximum. These are small founding worlds. See [longer campaign memory and checkpoint sizes](Testing.md#0165-campaign-results).

The installed releases ran serially, with below-normal priority, one .NET processor, a dummy audio driver and disposable profiles. These headless measurements cover CPU work, scene intervals and input inside the game. A day change spans multiple slices. Its duration is distinct from the time spent on a single frame. The tests cannot measure monitor refresh, GPU frame delivery or physical input latency. Times in the tables are milliseconds.

### Daily simulation and input

At 60 Hz and 1×, the copied 20-nation campaign completed 960 ticks and nine day changes. Compared with the published 0.16.4 result, median day work rose from 98.98 to 105.91 ms, peak day work from 129.04 to 145.64 ms and peak input wait from 119.87 to 136.76 ms. The simulation stayed near the target real-time rate. The previous campaign measurement was made in another session. Repeat paired trials on an idle machine before attributing the difference to a particular change.

The P95 wait across all input events rose from 3.13 to 19.65 ms. There were 222 arrivals during unfinished work out of 719, compared with 78 of 724 previously. For arrivals on a committed world, P95 was 0.17 ms versus 0.14 ms previously. For the unfinished group, P95 was 47.65 ms versus 98.07 ms previously. This mix makes the aggregate input measure sensitive to the timing of arrivals. A high-priority remaining check is how often an event arrives during an unfinished day, alongside the duration of those days.

### 0.16.5 campaign

960 ticks, 715 pointer events, 0.999× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 105.91 | 145.64 | 145.64 | 145.64 |
| Simulation slices | 2187 | 5.02 | 12.72 | 20.43 | 29.30 |
| Input event to commit | 719 | 0.10 | 19.65 | 76.51 | 136.76 |
| Dawn key acknowledgement | 9 | 0.06 | 2.58 | 2.58 | 2.58 |
| Dawn key to next pass after action | 9 | 106.85 | 146.79 | 146.79 | 146.79 |
| Arrived during unfinished work | 222 | 5.04 | 47.65 | 112.29 | 136.76 |
| Arrived with a committed world | 497 | 0.08 | 0.17 | 0.25 | 19.68 |
| CPU scene work | 5941 | 1.49 | 4.94 | 7.47 | 515.58 |
| CPU scene work after first update | 5940 | 1.49 | 4.94 | 7.38 | 25.49 |
| Scene intervals | 5940 | 16.67 | 33.38 | 50.98 | 163.45 |

### Large battle comparison

Each 40 Hz spread replay placed 2,500 soldiers on each side with 300 selected. Run order was the new battle, the new campaign, a 0.16.4 battle and the repeated 0.16.5 battle. The prior DLL matched its published hash. The 0.16.5 input P95 was 16.23 ms initially and 11.02 ms on repeat. The intervening 0.16.4 control reached 13.54 ms. The current samples bracket the previous build. Worst waits ranged from 35.31 to 62.48 ms versus 56.40 ms for the control. CPU scene work after startup peaked at 19.42 and 21.52 ms versus 19.32 ms. Each run includes just two day changes and 147 input measurements. This is insufficient evidence of a consistent battle pacing improvement or regression.

### 0.16.5 initial battle

320 ticks, 145 pointer events, 0.995× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 33.88 | 33.88 | 33.88 | 33.88 |
| Simulation slices | 538 | 7.74 | 11.10 | 16.12 | 20.04 |
| Input event to commit | 147 | 0.08 | 16.23 | 39.49 | 62.48 |
| Dawn key acknowledgement | 2 | 3.34 | 3.34 | 3.34 | 3.34 |
| Dawn key to next pass after action | 2 | 66.81 | 66.81 | 66.81 | 66.81 |
| Arrived during unfinished work | 22 | 8.96 | 39.49 | 62.48 | 62.48 |
| Arrived with a committed world | 125 | 0.08 | 0.19 | 0.57 | 21.27 |
| CPU scene work | 1370 | 5.87 | 8.38 | 10.51 | 381.49 |
| CPU scene work after first update | 1369 | 5.87 | 8.38 | 10.40 | 19.42 |
| Scene intervals | 1369 | 25.00 | 50.07 | 100.00 | 153.44 |

### 0.16.4 comparison battle

320 ticks, 145 pointer events, 0.995× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 29.35 | 29.35 | 29.35 | 29.35 |
| Simulation slices | 511 | 7.67 | 11.03 | 16.05 | 19.76 |
| Input event to commit | 147 | 0.08 | 13.54 | 32.64 | 56.40 |
| Dawn key acknowledgement | 2 | 2.47 | 2.47 | 2.47 | 2.47 |
| Dawn key to next pass after action | 2 | 50.33 | 50.33 | 50.33 | 50.33 |
| Arrived during unfinished work | 18 | 13.24 | 56.40 | 56.40 | 56.40 |
| Arrived with a committed world | 129 | 0.08 | 0.15 | 0.32 | 20.57 |
| CPU scene work | 1397 | 5.61 | 7.98 | 10.50 | 390.77 |
| CPU scene work after first update | 1396 | 5.61 | 7.98 | 10.27 | 19.32 |
| Scene intervals | 1396 | 25.00 | 50.05 | 99.96 | 125.02 |

### 0.16.5 repeated battle

320 ticks, 145 pointer events, 0.995× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 31.93 | 31.93 | 31.93 | 31.93 |
| Simulation slices | 521 | 7.77 | 11.09 | 16.01 | 19.38 |
| Input event to commit | 147 | 0.08 | 11.02 | 32.33 | 35.31 |
| Dawn key acknowledgement | 2 | 2.18 | 2.18 | 2.18 | 2.18 |
| Dawn key to next pass after action | 2 | 55.72 | 55.72 | 55.72 | 55.72 |
| Arrived during unfinished work | 17 | 9.98 | 35.31 | 35.31 | 35.31 |
| Arrived with a committed world | 130 | 0.08 | 0.21 | 0.53 | 20.46 |
| CPU scene work | 1389 | 5.72 | 8.01 | 9.43 | 339.31 |
| CPU scene work after first update | 1388 | 5.72 | 8.00 | 9.42 | 21.52 |
| Scene intervals | 1388 | 25.01 | 50.06 | 75.42 | 150.05 |


## 0.16.4 verified preview

The installed Windows x64 assembly has SHA-256 `63D43CA07E3B74F1BC57C3AAECB34D04B0C4254553D59D05513A3B4F2BA79ABD`. The export matched 833 checked inputs. Both release tiering switches remained disabled. The 76 original console checks matched 827 inputs and the two additional long-campaign checks matched 828. Small in-memory saves in the founding matrix measured 5.51 ms median, 10.64 ms P95 and 732.87 ms maximum. Loads measured 35.61 ms median, 51.79 ms P95 and 195.62 ms maximum. These timings exclude disk writes.

All scene measurements used the installed previews headlessly with one .NET processor, below-normal priority and separate temporary profiles. They used 1× speed during an active desktop session. The 40 Hz spread battle replay has 2,500 soldiers on each side with 300 selected. The 60 Hz campaign uses the copied 20-nation checkpoint. Times below are milliseconds. Input begins with an in-process viewport event and ends at a committed simulation state. The GPU, real mouse and keyboard latency, display refresh and visual frame delivery are outside this test. See [how to repeat the tests](Testing.md#repeating-the-headless-measurements).

### Battle comparison

| Trial | Input P95 | Input P99 | Input max | CPU scene max after startup | Scene interval max |
| --- | ---: | ---: | ---: | ---: | ---: |
| 0.16.4 initial | 15.12 | 40.89 | 52.63 | 17.65 | 150.06 |
| 0.16.3 control | 6.12 | 32.80 | 56.72 | 17.57 | 124.99 |
| 0.16.4 repeat | 7.57 | 33.03 | 51.12 | 15.81 | 100.05 |

Run order was 0.16.4 battle, 0.16.4 campaign, 0.16.3 battle and 0.16.4 battle. The control assembly matched the prior release hash. The original 0.16.3 battle reported 9.03 ms P95 input and a worst wait of 54.26 ms. This session measured 6.12 ms P95 on 0.16.3 and 15.12 then 7.57 ms on 0.16.4. Both current samples were slower at P95 than the immediately comparable control and shorter at the maximum. The repeat showed a smaller peak for CPU scene work after startup. The variation between repeats and the small number of delayed inputs make it unsafe to claim a consistent improvement in battle pacing. Each battle included only two day changes.

### Campaign delays

The new replay recorded 9 day changes with a median of 98.98 ms and a maximum of 129.04 ms. The two published 0.16.3 runs measured 111.99–121.04 ms median and 144.92–179.61 ms maximum. In 0.16.4 the 78 arrivals during pending work waited 98.07 ms at P95. The 646 arrivals on a committed world waited 0.14 ms at P95. The sample is too small to certify a sustained improvement. Daily work and delayed input still need attention. Repeat on an idle desktop before attributing a change to the expansion.

### 0.16.4 initial battle

320 ticks, 145 pointer events, 0.996× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 28.91 | 28.91 | 28.91 | 28.91 |
| Simulation slices | 481 | 7.29 | 11.57 | 16.06 | 17.53 |
| Input event to commit | 147 | 0.08 | 15.12 | 40.89 | 52.63 |
| Dawn key acknowledgement | 2 | 2.10 | 2.10 | 2.10 | 2.10 |
| Dawn key to next pass after action | 2 | 54.39 | 54.39 | 54.39 | 54.39 |
| Arrived during unfinished work | 13 | 15.12 | 52.63 | 52.63 | 52.63 |
| Arrived with a committed world | 134 | 0.07 | 0.12 | 0.17 | 18.85 |
| CPU scene work | 1429 | 5.13 | 7.35 | 9.34 | 329.72 |
| CPU scene work after first update | 1428 | 5.13 | 7.35 | 9.32 | 17.65 |
| Scene intervals | 1428 | 25.01 | 50.01 | 75.04 | 150.06 |

### 0.16.4 campaign

960 ticks, 717 pointer events, 0.999× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 98.98 | 129.04 | 129.04 | 129.04 |
| Simulation slices | 2160 | 5.01 | 9.13 | 20.64 | 28.00 |
| Input event to commit | 724 | 0.07 | 3.13 | 69.11 | 119.87 |
| Dawn key acknowledgement | 9 | 0.06 | 2.74 | 2.74 | 2.74 |
| Dawn key to next pass after action | 9 | 106.13 | 130.28 | 130.28 | 130.28 |
| Arrived during unfinished work | 78 | 2.77 | 98.07 | 119.87 | 119.87 |
| Arrived with a committed world | 646 | 0.07 | 0.14 | 0.25 | 17.65 |
| CPU scene work | 5970 | 1.34 | 4.45 | 6.97 | 445.73 |
| CPU scene work after first update | 5969 | 1.34 | 4.45 | 6.96 | 79.14 |
| Scene intervals | 5969 | 16.67 | 33.35 | 50.06 | 167.22 |

### 0.16.3 control battle

320 ticks, 144 pointer events, 0.996× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 28.24 | 28.24 | 28.24 | 28.24 |
| Simulation slices | 463 | 6.26 | 11.52 | 14.67 | 17.52 |
| Input event to commit | 146 | 0.08 | 6.12 | 32.80 | 56.72 |
| Dawn key acknowledgement | 2 | 2.04 | 2.04 | 2.04 | 2.04 |
| Dawn key to next pass after action | 2 | 54.36 | 54.36 | 54.36 | 54.36 |
| Arrived during unfinished work | 16 | 5.54 | 56.72 | 56.72 | 56.72 |
| Arrived with a committed world | 130 | 0.08 | 0.13 | 0.21 | 16.94 |
| CPU scene work | 1448 | 4.95 | 6.48 | 7.52 | 308.20 |
| CPU scene work after first update | 1447 | 4.95 | 6.48 | 7.45 | 17.57 |
| Scene intervals | 1447 | 25.00 | 50.00 | 75.03 | 124.99 |

### 0.16.4 repeat battle

320 ticks, 144 pointer events, 0.996× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 27.74 | 27.74 | 27.74 | 27.74 |
| Simulation slices | 456 | 6.33 | 11.73 | 13.96 | 17.63 |
| Input event to commit | 146 | 0.07 | 7.57 | 33.03 | 51.12 |
| Dawn key acknowledgement | 2 | 1.90 | 1.90 | 1.90 | 1.90 |
| Dawn key to next pass after action | 2 | 50.14 | 50.14 | 50.14 | 50.14 |
| Arrived during unfinished work | 14 | 7.57 | 51.12 | 51.12 | 51.12 |
| Arrived with a committed world | 132 | 0.07 | 0.10 | 0.24 | 17.72 |
| CPU scene work | 1455 | 4.82 | 6.25 | 7.62 | 308.90 |
| CPU scene work after first update | 1454 | 4.82 | 6.24 | 7.50 | 15.81 |
| Scene intervals | 1454 | 25.01 | 50.00 | 75.01 | 100.05 |

## 0.16.3 verified preview

The Windows x64 assembly has SHA-256 `14DC0B980E61D735CD80B50C5C1E17E72A1BB1E46AEF49068C1B400936319036`. Both release tiering switches remained off. The export matched 764 source and data files, and the test build matched 734 inputs. The founding matrix covered 663 generated worlds. Small in-memory saves took 6.96 ms at the median, 12.31 ms at P95 and 842.62 ms at the maximum. Loads took 44.62 ms at the median, 63.83 ms at P95 and 391.38 ms at the maximum. A single outlier can still cause a noticeable delay. These figures exclude disk writes and loading older large saves.

These are individual headless replays of the installed preview using a disposable profile and one .NET processor at below-normal priority. Both ran at normal game speed. The 40-second, 40 Hz battle uses spread sampling every eleven passes and 2,500 soldiers on each side. The two-minute campaign uses the copied 20-nation checkpoint at a 60 Hz cap. Input starts with a simulated viewport event. The measured endpoint is the committed world state. Displayed frames, GPU time and physical input remain unmeasured. All table times are milliseconds. See [Testing.md](Testing.md).

Battle input-to-commit P95 was 9.03 ms, between the 7.38 and 18.74 ms results from 0.16.2. The worst sample reached 54.26 ms, above both previous peaks. Scene CPU time after the first pass peaked at 16.55 ms. Two day changes are too few to draw conclusions about sustained battle pacing.

The first campaign replay had longer day changes than the previously recorded 0.16.2 trial. To compare recent builds under similar conditions, a second pair used the same copied checkpoint, the same 60 Hz settings and separate processes. The 0.16.2 assembly hash matched its recorded release below. Each run samples only nine day changes. A busy desktop, independent process startup and the phase of synthetic input can affect these results.

| Campaign in run order | Day median | Day worst | Input P95 | Input P99 | Input worst | Busy input P95 | Scene CPU worst after startup |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.16.3 initial | 111.99 | 144.92 | 12.16 | 78.03 | 138.38 | 90.48 | 65.64 |
| 0.16.2 comparison | 134.53 | 167.42 | 6.83 | 80.59 | 158.74 | 124.32 | 16.60 |
| 0.16.3 repeat | 121.04 | 179.61 | 7.44 | 87.69 | 172.47 | 106.84 | 19.69 |

The two preview versions ran at roughly the requested speed. The 0.16.3 repeat had a shorter median day than the comparison, yet its worst day was longer, its P99 input wait was higher and more work was spent preparing the scene. The repeated 0.16.3 trial saw 112 inputs arrive with simulation work pending. Their P95 wait was 106.84 ms. For 611 others the P95 was 0.21 ms. The first run also saw one 65.64 ms scene update after startup. Isolate the cost of end-of-day work and site and government UI refreshes on an idle desktop before attributing the difference to an individual feature. These runs show unresolved stalls. They cannot establish a consistent gain or rule out a regression.

### 0.16.3 battle with 300 selected

320 ticks, 145 pointer events, 0.995× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 30.48 | 30.48 | 30.48 | 30.48 |
| Simulation slices | 493 | 7.44 | 11.29 | 16.08 | 18.48 |
| Input event to commit | 147 | 0.11 | 9.03 | 36.20 | 54.26 |
| Dawn key acknowledgement | 2 | 2.09 | 2.09 | 2.09 | 2.09 |
| Dawn key to next pass after action | 2 | 56.35 | 56.35 | 56.35 | 56.35 |
| Arrived during unfinished work | 13 | 9.03 | 54.26 | 54.26 | 54.26 |
| Arrived with a committed world | 134 | 0.10 | 0.22 | 0.34 | 18.45 |
| CPU scene work | 1417 | 5.62 | 7.63 | 8.99 | 336.63 |
| CPU scene work after first update | 1416 | 5.62 | 7.61 | 8.98 | 16.55 |
| Scene intervals | 1416 | 25.01 | 50.01 | 75.13 | 125.10 |

### 0.16.3 first campaign replay

960 ticks, 715 pointer events, 0.999× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 111.99 | 144.92 | 144.92 | 144.92 |
| Simulation slices | 2256 | 5.03 | 11.23 | 20.47 | 32.26 |
| Input event to commit | 719 | 0.10 | 12.16 | 78.03 | 138.38 |
| Dawn key acknowledgement | 9 | 0.06 | 2.02 | 2.02 | 2.02 |
| Dawn key to next pass after action | 9 | 114.43 | 150.69 | 150.69 | 150.69 |
| Arrived during unfinished work | 124 | 6.58 | 90.48 | 129.18 | 138.38 |
| Arrived with a committed world | 595 | 0.09 | 0.21 | 0.36 | 20.22 |
| CPU scene work | 5869 | 1.65 | 5.15 | 7.38 | 520.58 |
| CPU scene work after first update | 5868 | 1.65 | 5.14 | 7.37 | 65.64 |
| Scene intervals | 5868 | 16.67 | 33.44 | 66.63 | 167.34 |

### 0.16.2 campaign comparison

960 ticks, 716 pointer events, 0.998× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 134.53 | 167.42 | 167.42 | 167.42 |
| Simulation slices | 2425 | 5.05 | 10.44 | 20.80 | 38.86 |
| Input event to commit | 721 | 0.11 | 6.83 | 80.59 | 158.74 |
| Dawn key acknowledgement | 9 | 0.09 | 3.97 | 3.97 | 3.97 |
| Dawn key to next pass after action | 9 | 138.97 | 168.82 | 168.82 | 168.82 |
| Arrived during unfinished work | 105 | 4.81 | 124.32 | 149.53 | 158.74 |
| Arrived with a committed world | 616 | 0.11 | 0.28 | 0.39 | 28.44 |
| CPU scene work | 5698 | 1.03 | 4.17 | 5.78 | 548.76 |
| CPU scene work after first update | 5697 | 1.03 | 4.17 | 5.77 | 16.60 |
| Scene intervals | 5697 | 16.68 | 49.87 | 66.80 | 185.60 |

### 0.16.3 repeated campaign

960 ticks, 716 pointer events, 0.998× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 121.04 | 179.61 | 179.61 | 179.61 |
| Simulation slices | 2336 | 5.04 | 10.00 | 20.35 | 35.93 |
| Input event to commit | 723 | 0.10 | 7.44 | 87.69 | 172.47 |
| Dawn key acknowledgement | 9 | 0.07 | 3.88 | 3.88 | 3.88 |
| Dawn key to next pass after action | 9 | 124.41 | 185.63 | 185.63 | 185.63 |
| Arrived during unfinished work | 112 | 3.29 | 106.84 | 155.60 | 172.47 |
| Arrived with a committed world | 611 | 0.09 | 0.21 | 0.35 | 22.87 |
| CPU scene work | 5785 | 1.74 | 5.39 | 7.54 | 607.50 |
| CPU scene work after first update | 5784 | 1.74 | 5.38 | 7.47 | 19.69 |
| Scene intervals | 5784 | 16.67 | 33.49 | 66.67 | 202.18 |

## 0.16.3 before the Town Hall correction and reviews of 066–120

The isolated Windows x64 Release export matched 754 source and data inputs. The earlier assembly SHA-256 was `F78D47347B3ED0CC292FA834A08FBD2D6475785D5BDED0BCF904CDAAF05A3530`. Both tiered compilation settings remained disabled. The automated test build matched 720 inputs. The Age matrix ran in 663 generated worlds. On the full-suite run, founding save time was 4.80 ms median, 10.70 ms P95 and 600.79 ms maximum. Load time was 31.79 ms median, 39.65 ms P95 and 165.37 ms maximum. These small in-memory snapshots do not model an old campaign on disk.

The alert strip has a fixed pool of seven buttons. It reuses the existing dispatch scan for worker and military conditions, batch-checks buildings over subsequent committed updates and normally reuses the daily decision summary. Each building batch checks at most ten candidate sites and yields after a completed site if 0.30 ms elapsed. An individual site's eligibility checks can take longer. This is a scheduling target only.

Both release replays used a disposable profile, a single .NET processor, below-normal scheduling and normal game speed. Results are milliseconds. The full scene ran headless. The controls used simulated viewport events. These timings exclude physical input, desktop compositing, GPU rendering and panel response. They cannot establish a consistent change in visible frame pacing. See [Testing.md](Testing.md) for reproduction.

The 40-second battle used 2,500 soldiers per side, 300 selected, a 40 Hz cap and a pointer event every eleven passes. Input-to-commit P95 was 5.68 ms, below both prior preview runs (7.38 and 18.74 ms). The worst input waited 52.45 ms, above both prior peaks (39.17 and 40.57 ms). The first scene pass cost 295.74 ms. Subsequent CPU work peaked at 28.45 ms. The 124.98 ms peak interval between scene updates remains a concern. Two dawns cannot establish sustained performance.

### 0.16.3 battle, spread sampling

320 ticks, 144 pointer events, 0.996× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 26.62 | 26.62 | 26.62 | 26.62 |
| Simulation slices | 454 | 5.76 | 11.76 | 13.85 | 17.21 |
| Input event to commit | 146 | 0.07 | 5.68 | 33.21 | 52.45 |
| Dawn key acknowledgement | 2 | 1.88 | 1.88 | 1.88 | 1.88 |
| Dawn key to next pass after action | 2 | 48.29 | 48.29 | 48.29 | 48.29 |
| Arrived during unfinished work | 14 | 5.68 | 52.45 | 52.45 | 52.45 |
| Arrived with a committed world | 132 | 0.07 | 0.12 | 0.32 | 17.58 |
| CPU scene work | 1457 | 4.71 | 6.32 | 8.19 | 295.74 |
| CPU scene work after first update | 1456 | 4.71 | 6.31 | 8.12 | 28.45 |
| Scene intervals | 1456 | 25.01 | 50.00 | 75.02 | 124.98 |


The 120-second campaign used the same copied 20-nation checkpoint at a 60 Hz cap. Across nine day changes the median was 78.17 ms and the maximum was 101.08 ms, compared with 94.47 and 114.78 ms in 0.16.2. Input-to-commit P95 fell from 14.56 ms to 1.88 ms while P99 rose from 50.70 to 56.38 ms. The 76 input groups arriving during unfinished work had a P95 of 77.49 ms. The other 648 had a P95 of 0.09 ms. The worst dawn acknowledgement was 2.11 ms and the longest wait for a subsequent pass was 98.15 ms. A fast receipt still leaves room for a perceptible stall.

### 0.16.3 copied campaign

960 ticks, 718 pointer events, 0.999× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 78.17 | 101.08 | 101.08 | 101.08 |
| Simulation slices | 1988 | 5.01 | 7.82 | 20.24 | 33.28 |
| Input event to commit | 724 | 0.07 | 1.88 | 56.38 | 91.02 |
| Dawn key acknowledgement | 9 | 0.05 | 2.11 | 2.11 | 2.11 |
| Dawn key to next pass after action | 9 | 77.69 | 98.15 | 98.15 | 98.15 |
| Arrived during unfinished work | 76 | 1.76 | 77.49 | 91.02 | 91.02 |
| Arrived with a committed world | 648 | 0.07 | 0.09 | 0.13 | 17.12 |
| CPU scene work | 6149 | 1.21 | 3.94 | 5.36 | 404.47 |
| CPU scene work after first update | 6148 | 1.21 | 3.93 | 5.35 | 12.09 |
| Scene intervals | 6148 | 16.67 | 33.34 | 50.01 | 114.81 |


## 0.16.2 development

A Windows x64 Godot .NET 4.4.1 preview was exported separately with tiered compilation disabled. The Release console suite matched 699 files. The export matched 733 inputs. Both compiled with zero warnings or errors. The SHA-256 of Sovereign.dll is `2F981CD0EA1B948C70CB653BBFAD6FFA131D1B63437ED43176EA6621B088F9FC`. The tests did not attach to the live game window, player input, running world or save library.

The 663 worlds in the founding and Age test used in-memory campaign snapshots. Save time was 5.24 ms median, 11.55 ms P95 and 646.21 ms worst. Load time was 34.39 ms median, 45.84 ms P95 and 176.89 ms worst. These are small founding worlds. Long-lived games and disk-backed saves need their own tests.

Use [Testing.md](Testing.md) to reproduce the isolated full-scene runs. Each table reports milliseconds. These measurements include CPU scene work and synthetic input inside the headless application. They cannot measure display timing, desktop input or GPU latency. Variability between single runs under concurrent desktop work can be substantial.

### What the battle samples show

The 40-second battle used 2,500 soldiers per side, 300 selected, a 40 Hz cap and a pointer event every eleven passes. The sequence was the new preview, a fresh comparison on 0.16.1 and the new preview again. Each run had two day changes. Each used one .NET processor and below-normal scheduling priority. Input-to-commit P95 was 18.74, 13.76 and 7.38 ms respectively. The two 0.16.2 peaks were 39.17 and 40.57 ms. Both exceed the 33.87 ms comparison peak. Between-run variation is too large to establish a speedup or isolate a regression. The more expensive first scene update, CPU scene work and sporadic waits for an unfinished simulation step still warrant profiling. Keep displayed frame and input testing for an idle desktop.

### 0.16.2 battle, first run

320 ticks, 144 pointer events, 0.996× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 29.04 | 29.04 | 29.04 | 29.04 |
| Simulation slices | 492 | 7.73 | 11.54 | 16.03 | 18.42 |
| Input event to commit | 146 | 0.07 | 18.74 | 33.49 | 39.17 |
| Dawn key acknowledgement | 2 | 2.52 | 2.52 | 2.52 | 2.52 |
| Dawn key to next pass after action | 2 | 53.53 | 53.53 | 53.53 | 53.53 |
| Arrived during unfinished work | 20 | 13.86 | 39.17 | 39.17 | 39.17 |
| Arrived with a committed world | 126 | 0.07 | 0.15 | 0.22 | 21.74 |
| CPU scene work | 1420 | 5.29 | 7.52 | 9.66 | 279.06 |
| CPU scene work after first update | 1419 | 5.29 | 7.52 | 9.64 | 17.58 |
| Scene intervals | 1419 | 25.00 | 50.01 | 75.03 | 125.07 |

### 0.16.1 battle, comparison run

320 ticks, 144 pointer events, 0.996× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 23.87 | 23.87 | 23.87 | 23.87 |
| Simulation slices | 490 | 7.29 | 11.56 | 14.26 | 17.60 |
| Input event to commit | 146 | 0.07 | 13.76 | 26.02 | 33.87 |
| Dawn key acknowledgement | 2 | 1.91 | 1.91 | 1.91 | 1.91 |
| Dawn key to next pass after action | 2 | 45.12 | 45.12 | 45.12 | 45.12 |
| Arrived during unfinished work | 17 | 10.71 | 33.87 | 33.87 | 33.87 |
| Arrived with a committed world | 129 | 0.07 | 0.13 | 0.20 | 18.28 |
| CPU scene work | 1422 | 5.26 | 7.25 | 8.95 | 279.56 |
| CPU scene work after first update | 1421 | 5.26 | 7.25 | 8.82 | 15.78 |
| Scene intervals | 1421 | 25.00 | 50.01 | 75.05 | 125.02 |

### 0.16.2 battle, repeat

320 ticks, 145 pointer events, 0.996× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 26.11 | 26.11 | 26.11 | 26.11 |
| Simulation slices | 452 | 6.32 | 11.61 | 14.38 | 18.01 |
| Input event to commit | 147 | 0.07 | 7.38 | 30.33 | 40.57 |
| Dawn key acknowledgement | 2 | 1.85 | 1.85 | 1.85 | 1.85 |
| Dawn key to next pass after action | 2 | 48.18 | 48.18 | 48.18 | 48.18 |
| Arrived during unfinished work | 15 | 7.19 | 40.57 | 40.57 | 40.57 |
| Arrived with a committed world | 132 | 0.07 | 0.11 | 0.19 | 17.75 |
| CPU scene work | 1461 | 4.91 | 6.53 | 7.43 | 261.27 |
| CPU scene work after first update | 1460 | 4.91 | 6.53 | 7.42 | 15.56 |
| Scene intervals | 1460 | 25.00 | 50.00 | 75.01 | 125.00 |

### Day changes and input delay

The 120-second campaign replay used the same copied 20-nation checkpoint at a 60 Hz cap. Normal speed reached 0.999×. Across nine day changes, median daily work rose from 92.27 ms in the previous 0.16.1 session to 94.47 ms, while the peak fell from 122.14 to 114.78 ms. Input event to commit P95 rose from 5.59 to 14.56 ms. Its peak fell from 112.69 to 105.52 ms. These observations are from separate sessions. They do not establish a consistent performance gain.

Of 719 measured input groups, 118 arrived while work was pending. Their P95 wait was 66.95 ms, compared with 0.12 ms for the other 601. Dawn commands were acknowledged within 2.03 ms but the longest wait for the next pass after an action was 112.26 ms. Keep diagnosing time to the next consistent world state. A fast command receipt can still precede a visible hitch. A live windowed run was deliberately skipped to protect the active campaign.

### 0.16.2 copied campaign

960 ticks, 717 pointer events, 0.999× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 94.47 | 114.78 | 114.78 | 114.78 |
| Simulation slices | 2047 | 5.01 | 8.95 | 20.23 | 25.62 |
| Input event to commit | 719 | 0.07 | 14.56 | 50.70 | 105.52 |
| Dawn key acknowledgement | 9 | 0.06 | 2.03 | 2.03 | 2.03 |
| Dawn key to next pass after action | 9 | 92.77 | 112.26 | 112.26 | 112.26 |
| Arrived during unfinished work | 118 | 4.79 | 66.95 | 97.49 | 105.52 |
| Arrived with a committed world | 601 | 0.07 | 0.12 | 0.17 | 16.81 |
| CPU scene work | 6093 | 0.71 | 3.14 | 4.46 | 376.80 |
| CPU scene work after first update | 6092 | 0.71 | 3.14 | 4.42 | 10.87 |
| Scene intervals | 6092 | 16.67 | 33.34 | 50.01 | 128.90 |

## 0.16.1 development

The separate preview was exported with Godot .NET 4.4.1 for Windows x64. The export matched 520 source and data files. The Release simulation suite matched 484 test, source and data files. The last compiler runs reported zero warnings and errors. Both tiering settings remain disabled. The 0.16.1 Sovereign.dll SHA-256 is `6D58A96233FD1FD5417850DE5F881A0FEECF72727106AAFABD9FFBFB3A8980B5`. The export and the smoke test completed without logged warnings or errors.

The headless smoke verified all 279 preview bindings. It selected 066 Corporate Dictatorship, 175 Ranger Compact, 226 Banking House and 265 Experimental Method Society through the actual designer, then tested the pending filter. It also exercised government, input, demolition and formation commands. The formation fixture recorded 4,781 visible, 4,555 simplified and 226 full-detail units. The windowed command was checked only with `-WhatIf`.

The catalogue matrix used 263 worlds. Median save time was 9.24 ms, P95 was 13.39 ms and the maximum was 662.38 ms. Median load time was 40.57 ms, P95 was 49.51 ms and the maximum was 186.22 ms. These are the serialisation fixture's timings, separate from active campaign work.

### Replays

The 40-second battle used 2,500 troops per side, 300 selected, a 40 Hz cap and pointer input every eleven passes. The 120-second campaign used the existing copied 20-nation checkpoint at 60 Hz. Both used normal game speed and isolated temporary profiles under below-normal scheduling priority with one .NET processor. Durations are in milliseconds. The results are single observations on a shared PC. Headless timings exclude the GPU, physical input and display.

The battle's median input-to-commit time was 0.07 ms. P95 rose from 8.21 to 12.19 ms against the 0.16.0 spread run. The worst sample fell from 51.65 to 19.76 ms. The first scene update was expensive at 244.85 ms. Later CPU scene work peaked at 15.55 ms, but the longest headless scene interval was 124.93 ms. Two dawns are too few to certify sustained battle pacing.

The copied campaign achieved 0.999× speed and acknowledged nine dawn commands. Median day work rose from 90.27 to 92.27 ms and the maximum rose from 118.02 to 122.14 ms. P95 input-to-commit fell from 10.32 to 5.59 ms. The peak reached 112.69 ms, up from 109.27 ms. The 115 input groups arriving during unfinished work waited up to 112.69 ms. The other 606 had a P95 of 0.14 ms. A quick receipt can precede a long wait for the next consistent state. Day changes remain a performance concern. These samples cannot establish a sustained improvement or isolate the cost of individual institutions.

### 0.16.1 battle, spread interval

320 ticks, 145 pointer events, 0.996× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 24.83 | 24.83 | 24.83 | 24.83 |
| Simulation slices | 448 | 6.63 | 11.62 | 12.56 | 14.64 |
| Input event to commit | 147 | 0.07 | 12.19 | 17.54 | 19.76 |
| Dawn key acknowledgement | 2 | 2.84 | 2.84 | 2.84 | 2.84 |
| Dawn key to next pass after action | 2 | 43.19 | 43.19 | 43.19 | 43.19 |
| Arrived during unfinished work | 14 | 12.19 | 19.76 | 19.76 | 19.76 |
| Arrived with a committed world | 133 | 0.07 | 0.13 | 0.20 | 17.54 |
| CPU scene work | 1466 | 4.96 | 6.70 | 7.82 | 244.85 |
| CPU scene work after first update | 1465 | 4.96 | 6.69 | 7.71 | 15.55 |
| Scene intervals | 1465 | 25.00 | 49.99 | 75.00 | 124.93 |

### 0.16.1 copied campaign

960 ticks, 718 pointer events, 0.999× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 92.27 | 122.14 | 122.14 | 122.14 |
| Simulation slices | 2112 | 5.01 | 8.18 | 20.32 | 25.51 |
| Input event to commit | 721 | 0.08 | 5.59 | 51.55 | 112.69 |
| Dawn key acknowledgement | 9 | 0.06 | 1.96 | 1.96 | 1.96 |
| Dawn key to next pass after action | 9 | 88.92 | 120.89 | 120.89 | 120.89 |
| Arrived during unfinished work | 115 | 2.56 | 70.52 | 109.61 | 112.69 |
| Arrived with a committed world | 606 | 0.07 | 0.14 | 0.20 | 17.94 |
| CPU scene work | 6026 | 0.78 | 3.30 | 4.61 | 396.03 |
| CPU scene work after first update | 6025 | 0.78 | 3.30 | 4.61 | 13.56 |
| Scene intervals | 6025 | 16.67 | 33.35 | 50.03 | 137.56 |

## Earlier 0.16.0 measurements

The Windows release was built from the isolated staging project using Godot .NET 4.4.1. The final comparison matched all 435 staged inputs against the source tree. The console tests matched 398 source, data and test files. The exported assembly reports 0.16.0 and both runtime tiering flags remain disabled. Its SHA-256 is `B2D5CC3B0126D49F3D9875016A53CD2CDF8210F0D8060E9951CCF57C852B94B5`. The final build had no compiler warnings or errors. The export log and headless smoke log had no errors or warnings on the final retry.

The first publish exposed an unassigned label in the advanced preferences callbacks. A subsequent editor run logged a settings access at shutdown. The final export and smoke completed cleanly. The first unattended campaign replay stalled after leadership changes could open an interactive panel. Only that isolated headless test was stopped. The final version separates interactive accession panels from benchmark and smoke profiles. Diagnostic recording during regular play no longer suppresses ceremonies. No interaction with the player's original process was needed.

## Isolated simulation checks

These two forced-slice profiles were recorded on the earlier 69-institution build. They predate the new census yield points and do not certify the final 79-institution export. Release console runner, below-normal process priority, one .NET processor, existing copied 4,525-person world and a staged 2,500-per-side battle. Both use `--pacing` with `warm slice`. This forces interruptions and includes scheduler overhead. The rehearsal compares the serialized live state before and after the detached trial. The new day work is spread across ticks using nation slots. Citizen interests share a daily population pass. The rehearsed copy now processes the first active political reviews as well as dawn. The first cold battle run had a 67.52 ms national review. After rehearsal the largest was 7.34 ms, with 16.40 ms spent across six political calls. The corresponding campaign profile counted 174 calls totalling 68.65 ms, with a 13.84 ms maximum.

| Simulation measure | Campaign | Battle |
| --- | ---: | ---: |
| Ticks | 960 | 320 |
| Tick mean / P95 / P99 / worst, ms | 13.08 / 28.10 / 69.62 / 187.37 | 15.17 / 36.74 / 64.88 / 73.65 |
| Forced-slice median / P95 / P99 / worst, ms | 0.02 / 0.22 / 0.96 / 25.96 | 0.02 / 0.21 / 0.55 / 14.27 |
| Managed allocations, MiB | 1,038.99 | 308.79 |
| GC generations 0 / 1 / 2 | 83 / 16 / 1 | 25 / 5 / 0 |
| Total GC pause, ms | 184.46 | 35.80 |
| Detached rehearsal, ms | 3,199.6 | 2,360.4 |

The suite used a mix of older 30-series data and new worlds. The updated 79-institution founding matrix saved and loaded 103 worlds, including 1,264 Age checks. Save median 9.49 ms, P95 14.41 ms, maximum 665.92 ms. Load median 36.85 ms, P95 46.67 ms, maximum 191.68 ms. These include startup costs and describe new, small nations. They do not establish throughput for a late-game save.

## Exported Windows replay results

All times below are milliseconds. The program ran at 1× with headless Windows console output, Dummy audio, disposable profile data and in-process viewport events. The campaign uses the same copied checkpoint for 120 seconds at a 60 Hz processing cap. The 40-second battles ran at 40 or 41 Hz, with 300 selected and 5,003 visible. Scene tests use the actual CPU-side interface, poses and instance buffers at 1440×900. The interval measures time between CPU scene updates. This does not establish GPU presentation, display latency or physical input response. The tests ran at below-normal process priority on a shared desktop. No attempt was made to hold system load constant. Do not infer statistical significance from one run or from two to nine dawn commands.

### Comparisons on the same machine

Early refers to 69 active institutions. Final identifies the 79-institution development package. The 0.15.6 figures here come from fresh runs against the same copied campaign and battle settings. Cap is the requested process limit in Hz. Day times sum simulation slices per day-changing tick. The sample window uses the upper rank at a percentile, so the reported median for a pair of days is the larger value.

| Build and trial | Cap | Input samples | Day median / worst | Input P95 / P99 / worst | Scene CPU P95 | Scene gap P99 / worst |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.15.6 campaign | 60 | 727 | 86.80 / 111.70 | 2.69 / 56.69 / 101.94 | 3.24 | 50.01 / 126.12 |
| 0.16.0 early campaign | 60 | 726 | 90.66 / 135.09 | 3.87 / 56.90 / 125.92 | 3.44 | 50.05 / 150.97 |
| 0.16.0 final campaign | 60 | 718 | 90.27 / 118.02 | 10.32 / 64.57 / 109.27 | 3.07 | 50.01 / 133.47 |
| 0.15.6 battle | 40 | 162 | 23.34 / 23.34 | 0.12 / 16.67 / 22.37 | 7.43 | 75.05 / 125.00 |
| 0.16.0 early battle 1 | 40 | 159 | 33.04 / 33.04 | 37.29 / 59.31 / 61.50 | 7.87 | 75.01 / 100.09 |
| 0.16.0 early battle 2 | 40 | 159 | 37.51 / 37.51 | 38.60 / 54.47 / 56.79 | 7.94 | 75.02 / 100.05 |
| 0.16.0 early battle 3 | 40 | 159 | 29.43 / 29.43 | 40.77 / 63.16 / 77.29 | 7.68 | 75.04 / 125.11 |
| 0.16.0 final battle | 40 | 162 | 25.80 / 25.80 | 0.15 / 20.95 / 24.33 | 7.40 | 75.05 / 124.97 |
| 0.15.6 battle | 41 | 165 | 26.37 / 26.37 | 14.91 / 27.95 / 36.68 | 7.80 | 73.22 / 122.03 |
| 0.16.0 early battle | 41 | 165 | 30.03 / 30.03 | 9.39 / 29.32 / 34.21 | 7.47 | 73.23 / 122.03 |
| 0.16.0 final battle | 41 | 166 | 27.46 / 27.46 | 4.94 / 27.04 / 27.77 | 6.66 | 73.21 / 121.96 |
| 0.16.0 final, 11-pass interval | 40 | 147 | 34.70 / 34.70 | 8.21 / 35.10 / 51.65 | 6.53 | 75.03 / 125.04 |

### What still needs attention

The final campaign sustained 0.999× and accepted all nine dawn commands. Its worst day fell from the earlier preview’s 135.09 ms to 118.02 ms after adding census yield points. One paired 0.15.6 reference measured 111.70 ms and the archived reference in [PACING.md](../../PACING.md) measured 107.24 ms. The medians were 90.27 ms on the new package, 86.80 ms on the fresh reference and 76.72 ms in the archive. The final sample shows a possible regression in day speed and the long tail of command delivery. The new interval checks interrupt the population scan roughly every 256 citizens when the slice has run out. They preserve processing order. They do not eliminate the cost of that work. The two preview versions also differ in content and the machine was shared.

The final campaign's P95 time from input to commit increased from 2.69 ms on the same-session reference to 10.32 ms. The P99 rose from 56.69 to 64.57 ms. The 150 samples arriving during unfinished work had a 64.57 ms P95 against 0.09 ms for the 568 arriving with a committed scene. Acknowledgement of a dawn key took up to 2.78 ms. The following process signal after the action took up to 116.79 ms. There is still a visible risk of stalls even while simulation time tracks real time.

In the battle, ten process passes at a 40 Hz cap coincide with two 8 Hz simulation ticks. A missed frame can move a run of pointer samples to a very different part of the tick. In three early tests P95 was 37–41 ms. The final export measured 0.15 ms, with only 2 of 162 input groups arriving during unfinished work. Changing the cap to 41 Hz gave 15 of 166 groups in that state and a P95 of 4.94 ms. This timing sensitivity prevents treating either single figure as a general latency improvement. At 40 Hz the worst gap between scene updates remained close to 125 ms in both versions. The 40 Hz and 41 Hz trials on 0.16.0 spent 281 and 269 ms on the first scene alone.

An additional 40 Hz test used a pointer every eleven passes. It recorded 15 of 147 groups during unfinished work. P95 was 8.21 ms overall, 51.65 ms in the waiting group and 0.15 ms for ready arrivals. This is an extra diagnostic and is not included in the historical comparisons as an equivalent probe.

Retest on an idle desktop with multiple runs and controlled inputs before accepting G34. Keep tracking both time to acknowledgement and time to a complete state. Recheck graphics, scene intervals, late saves, memory growth and other speeds. See [reproduction instructions](Testing.md).

## Detailed measurements

### Final campaign with scene updates

960 ticks, 717 pointer events, 0.999× achieved, 0 selected, 114 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 90.27 | 118.02 | 118.02 | 118.02 |
| Simulation slices | 1997 | 5.01 | 9.25 | 20.36 | 25.50 |
| Input event to commit | 718 | 0.07 | 10.32 | 64.57 | 109.27 |
| Dawn key acknowledgement | 9 | 0.06 | 2.78 | 2.78 | 2.78 |
| Dawn key to next pass after action | 9 | 98.88 | 116.79 | 116.79 | 116.79 |
| Arrived during unfinished work | 150 | 2.28 | 64.57 | 105.24 | 109.27 |
| Arrived with a committed world | 568 | 0.07 | 0.09 | 0.13 | 17.87 |
| CPU scene work | 6142 | 0.68 | 3.07 | 4.32 | 373.80 |
| CPU scene work after first update | 6141 | 0.68 | 3.07 | 4.28 | 12.73 |
| Scene intervals | 6141 | 16.67 | 33.34 | 50.01 | 133.47 |

### Final battle at 40 Hz

320 ticks, 160 pointer events, 0.995× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 25.80 | 25.80 | 25.80 | 25.80 |
| Simulation slices | 485 | 6.91 | 11.48 | 12.63 | 13.91 |
| Input event to commit | 162 | 0.07 | 0.15 | 20.95 | 24.33 |
| Dawn key acknowledgement | 2 | 2.90 | 2.90 | 2.90 | 2.90 |
| Dawn key to next pass after action | 2 | 47.18 | 47.18 | 47.18 | 47.18 |
| Arrived during unfinished work | 2 | 24.33 | 24.33 | 24.33 | 24.33 |
| Arrived with a committed world | 160 | 0.07 | 0.14 | 0.41 | 20.95 |
| CPU scene work | 1428 | 5.13 | 7.40 | 9.27 | 280.88 |
| CPU scene work after first update | 1427 | 5.13 | 7.39 | 9.19 | 21.64 |
| Scene intervals | 1427 | 25.00 | 50.01 | 75.05 | 124.97 |

### Final battle at 41 Hz

320 ticks, 164 pointer events, 0.996× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 27.46 | 27.46 | 27.46 | 27.46 |
| Simulation slices | 467 | 6.43 | 11.50 | 12.44 | 16.10 |
| Input event to commit | 166 | 0.07 | 4.94 | 27.04 | 27.77 |
| Dawn key acknowledgement | 2 | 2.60 | 2.60 | 2.60 | 2.60 |
| Dawn key to next pass after action | 2 | 50.79 | 50.79 | 50.79 | 50.79 |
| Arrived during unfinished work | 15 | 4.94 | 27.77 | 27.77 | 27.77 |
| Arrived with a committed world | 151 | 0.07 | 0.13 | 0.22 | 18.62 |
| CPU scene work | 1486 | 4.89 | 6.66 | 8.36 | 269.18 |
| CPU scene work after first update | 1485 | 4.88 | 6.66 | 8.30 | 20.89 |
| Scene intervals | 1485 | 24.39 | 48.79 | 73.21 | 121.96 |

### Final battle with the additional eleven-pass probe

320 ticks, 145 pointer events, 0.996× achieved, 300 selected, 5003 visible at peak.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 2 | 34.70 | 34.70 | 34.70 | 34.70 |
| Simulation slices | 456 | 6.42 | 11.93 | 13.81 | 20.04 |
| Input event to commit | 147 | 0.07 | 8.21 | 35.10 | 51.65 |
| Dawn key acknowledgement | 2 | 2.58 | 2.58 | 2.58 | 2.58 |
| Dawn key to next pass after action | 2 | 61.72 | 61.72 | 61.72 | 61.72 |
| Arrived during unfinished work | 15 | 7.90 | 51.65 | 51.65 | 51.65 |
| Arrived with a committed world | 132 | 0.07 | 0.15 | 0.19 | 17.54 |
| CPU scene work | 1457 | 4.84 | 6.53 | 7.78 | 256.55 |
| CPU scene work after first update | 1456 | 4.84 | 6.53 | 7.78 | 15.58 |
| Scene intervals | 1456 | 25.00 | 50.00 | 75.03 | 125.04 |

### Earlier preview campaign without scene updates

960 ticks, 721 pointer events, 0.999× achieved.

| Measure | Samples | P50 | P95 | P99 | Worst |
| --- | ---: | ---: | ---: | ---: | ---: |
| Day changes | 9 | 101.60 | 123.68 | 123.68 | 123.68 |
| Simulation slices | 2170 | 5.02 | 8.51 | 20.26 | 25.46 |
| Input event to commit | 730 | 0.08 | 4.56 | 64.94 | 113.89 |
| Dawn key acknowledgement | 9 | 0.07 | 2.05 | 2.05 | 2.05 |
| Dawn key to next pass after action | 9 | 95.15 | 117.85 | 117.85 | 117.85 |
