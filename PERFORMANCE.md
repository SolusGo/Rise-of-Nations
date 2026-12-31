# Administration update measurements

See [v0.15.0 frame pacing and established campaign measurements](PACING.md) for the current Windows comparison.

## 0.11.277 · Windows frame pacing and autosaves

The mature Ultra camera run at 1080p held **4×** with more than 5,000 residents. The first series measured **58.3 FPS** on the new build. A second series alternating old and new measured **81.3 → 85.6 FPS**. The variation is too large to guarantee 60 FPS or infer a general speedup from either set alone. The repeatable improvements were lower unit upload volume and reliable catch-up. Day and save spikes remain visible.

On the default High preset the same route recorded a median 89.0 FPS at 3.998× (88.3–89.1 FPS). Three extra trials used the city command with only `--benchmark-preset=2` changed, plus fresh profiles and output files. Median p95 was 19.6 ms and the longest frame was 203.1 ms. No throttled time or outstanding ticks were recorded. These are final-build capacity checks. The matched comparisons below use Ultra.

The synthetic scale trials met the requested average frame rates at the indicated quality and approximately the requested speeds. The 50,000 trial recorded 46.9 FPS at 0.999× in Strategic spectator. Its worst frame lasted 432 ms. It included only one daily save and does not verify sustained capacity. The 20-company battle recorded the same 687 strikes on both builds, while the mature world selected just three eligible soldiers in the first series.

### Windows measurements

Reference `e375b4d` → final export on one desktop with a Radeon RX 5700 XT, OpenGL Compatibility, Godot 4.4.1 .NET and dummy audio. Measurements use the same saved game copies or the same synthetic generator as [the simulation comparison](#011275--movement-daily-work-and-save-capture). No simultaneous game benchmarks. Native scale was 1.0, verified from the viewport surface. All trials used exclusive 1920×1080 except **5k fixed** at windowed 1280×720. The mature 4×, Ultra, continuous camera path and the 5k stationary 4× opening each ran three times for 20 seconds after a separate three-second warm-up. Column medians are independent. Parentheses give run ranges. Remaining scale cases are indicative single 15-second moving trials. Requested speeds in population order are 10×, 10×, 4×, 2×, 1× and 1×. The 10× clock already crossed two days in warm-up.

Render-only and simulation-only trials use the mature save and camera script for ten seconds each. Render freezes the simulation, Sim suppresses live view updates while the Windows window is still present. The separate ten-second 1× battle begins after a paused warm-up and uses a synthetic 5,000-person world. A real campaign's latest battle marker can refer to a conflict that has already ended.

| World | Quality | Residents after | FPS (range) | Achieved × (range) | Peak due | Throttle s | Left |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Mature | Ultra | 5074–5108 | 91.2 (82.4–92.2) → 58.3 (58.1–60.2) | 3.981 (3.918–3.987) → 3.999 (3.999–4.060) | 11 | 0 | 0 → 0 |
| 5k fixed | Ultra | 5000–5043 | 106.9 (86.7–107.4) → 90.0 (88.6–92.1) | 3.999 (3.998–4.004) → 3.999 (3.999–4.003) | 4 | 0 | 0 → 0 |
| Render | Ultra | 5074–5074 | 118.1 → 105.1 | 0.000 → 0.000 | 0 | 0 | 0 → 0 |
| Sim | Ultra | 5074–5085 | 99.8 → 77.2 | 3.959 → 4.006 | 9 | 0 | 0 → 0 |
| Battle | Ultra | 4912–5000 | 81.4 → 78.7 | 0.975 → 0.987 | 1 | 0 | 0 → 0 |
| 500 | High | 503–605 | 133.0 → 120.1 | 9.986 → 9.995 | 7 | 0 | 0 → 0 |
| 1000 | High | 1003–1106 | 140.1 → 120.9 | 9.991 → 10.002 | 7 | 0 | 0 → 0 |
| 10000 | High | 10000–10003 | 100.3 → 79.8 | 1.999 → 1.999 | 3 | 0 | 0 → 0 |
| 25000 | Strategic spectator | 25000–25000 | 106.6 → 84.5 | 0.991 → 1.000 | 2 | 0 | 0 → 0 |
| 50000 | Strategic spectator | 50000–50000 | 52.5 → 46.9 | 0.981 → 0.999 | 3 | 0 | 0 → 0 |

### Alternating mature comparison

Both the new and old executables varied substantially between series. For the follow-up, each launch had its own clean profile. Run the same city command three more times per executable in the order old/new, new/old, old/new. Each trial contained six daily captures. The original build started the measured segment at tick 128,337. The elapsed-time clock started the new one between ticks 128,349 and 128,351, closer to the first boundary. This is a wall-time comparison. Individual frames do not cover exactly the same decisions. The reference save, camera schedule, graphics options and resolution stayed the same.

| Mature Ultra at 1080p | Alternating series, old → new |
| --- | --- |
| FPS | 81.3 (46.0–82.0) → 85.6 (59.7–86.5) |
| Rate × | 3.991 (3.951–4.012) → 3.998 (3.997–4.000) |
| Median frame ms | 11.16 (10.82–20.46) → 10.53 (10.36–14.65) |
| p95 frame ms | 22.60 (22.47–40.81) → 20.14 (20.03–30.47) |
| p99 frame ms | 47.54 (47.15–94.05) → 44.79 (44.32–82.05) |
| Worst frame ms | 212.8 (204.6–280.3) → 267.4 (239.8–296.1) |
| p95 tick ms | 11.04 (10.69–15.59) → 8.32 (7.51–10.67) |
| Input p95 ms | 8.20 (5.71–12.70) → 5.16 (4.47–12.90) |
| Allocation MiB | 311.2 (304.9–311.5) → 306.7 (303.6–307.8) |
| Peak RSS MiB | 652 (651–654) → 648 (643–664) |
| Unit KiB/frame | 599.8 (592.0–645.5) → 570.0 (544.4–588.8) |
| Snapshot median ms | 8.6 (8.2–17.5) → 8.5 (7.7–20.5) |
| Worst save frame ms | 212.8 (204.6–280.3) → 267.4 (239.8–296.1) |
| Peak replans | 2 (2–2) → 2 (2–2) |
| Oldest replan ticks | 7 (7–7) → 7 (7–7) |
| Ending debt | 0 (0–0) → 0 (0–0) |

In this series the new build recorded higher FPS in all three pairs. The median p95 input delay fell from 8.20 to 5.16 ms. The worst save frame increased in each pair. Peak day ticks ranged from 132 to 184 ms before and 156 to 185 after. Maximum snapshot copies ranged from 36 to 41 ms before and 41 to 46 after. The whole transition still includes daily decisions, thumbnail capture and view updates. The average time budget is compatible with 4×. A 16.67 ms frame budget is frequently exceeded.

The rolling reports measure completed ticks including any carried debt from warm-up. Short intervals can measure a rate slightly above the requested speed. In separate 720p trials with 500 residents, 20× reached **19.810×** and 126.3 FPS. At 50× the game achieved **47.485×** and 68.2 FPS. Both reached the 24-step limit during a long frame, slowed admission for a total of 0.076 / 0.413 real seconds and finished with zero outstanding steps.

### Frame times in the initial series

**Peak due** counts whole steps waiting before a batch starts. **Throttle s** records unadmitted real seconds when 24 steps are already due. Both show the maximum across new runs. **Left** counts pending whole steps at measurement end. Wall time includes pauses for writing and rendering, apart from draining the last saves after the timer. The rate counts completed ticks divided by elapsed seconds and eight. Timed trials share inputs and camera phases, not a fixed number of ticks. See the separate checkpoint equality results below.

| World | Median ms | p95 | p99 | Worst ms (range) | >50 | >100 | Input p95 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Mature | 9.6 → 13.0 | 20.8 → 37.0 | 43.8 → 68.7 | 230.3 (210.7–496.9) → 265.6 (120.8–319.6) | 12 → 23 | 2 → 6 | 4.69 → 11.62 |
| 5k fixed | 8.8 → 9.8 | 12.1 → 18.7 | 18.4 → 30.1 | 85.4 (79.0–102.2) → 114.4 (108.1–128.8) | 3 → 5 | 0 → 2 | – |
| Render | 8.2 → 8.4 | 13.4 → 19.6 | 17.0 → 28.5 | 19.1 → 34.6 | 0 → 0 | 0 → 0 | 0.07 → 0.12 |
| Sim | 8.4 → 9.7 | 21.7 → 30.6 | 37.1 → 41.8 | 245.0 → 290.6 | 5 → 6 | 1 → 2 | 4.79 → 7.48 |
| Battle | 11.3 → 10.5 | 15.3 → 23.9 | 25.1 → 37.0 | 235.0 → 222.6 | 3 → 4 | 2 → 2 | 3.06 → 5.61 |
| 500 | 6.9 → 7.1 | 11.0 → 14.0 | 29.0 → 34.3 | 84.8 → 88.3 | 5 → 6 | 0 → 0 | 1.65 → 0.95 |
| 1000 | 6.6 → 6.6 | 9.9 → 13.3 | 26.7 → 37.2 | 67.8 → 90.3 | 6 → 12 | 0 → 0 | 1.26 → 1.48 |
| 10000 | 9.1 → 10.1 | 19.2 → 30.8 | 25.4 → 37.4 | 138.2 → 198.9 | 3 → 3 | 1 → 2 | 5.16 → 7.37 |
| 25000 | 6.6 → 7.5 | 26.0 → 33.8 | 40.0 → 50.1 | 237.1 → 307.4 | 5 → 14 | 3 → 3 | 17.98 → 17.22 |
| 50000 | 10.3 → 11.5 | 64.3 → 70.6 | 87.3 → 98.4 | 354.5 → 432.0 | 99 → 100 | 5 → 7 | 38.77 → 34.53 |

| World | Median tick | p95 | p99 | Worst | Day max | Queue | Age |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Mature | 2.54 → 2.88 | 11.51 → 10.76 | 29.97 → 35.18 | 134.57 → 168.40 | 134.6 → 168.4 | 2 → 2 | 7 → 7 |
| 5k fixed | 1.93 → 2.24 | 4.33 → 4.34 | 10.19 → 12.43 | 72.08 → 94.37 | 72.1 → 94.4 | 0 → 0 | 0 → 0 |
| Render | – | – | – | – | – | 0 → 0 | 0 → 0 |
| Sim | 2.87 → 3.17 | 14.70 → 13.15 | 37.98 → 49.49 | 174.42 → 216.12 | 174.4 → 216.1 | 2 → 2 | 7 → 7 |
| Battle | 3.21 → 3.84 | 30.23 → 25.06 | 142.18 → 151.53 | 142.18 → 151.53 | – | 0 → 0 | 0 → 0 |
| 500 | 0.48 → 0.42 | 1.75 → 1.71 | 7.97 → 6.93 | 18.31 → 18.40 | 13.1 → 11.5 | 81 → 81 | 7 → 7 |
| 1000 | 0.54 → 0.55 | 1.86 → 2.07 | 7.35 → 7.99 | 24.08 → 27.58 | 24.1 → 27.6 | 83 → 83 | 10 → 10 |
| 10000 | 5.25 → 6.22 | 9.07 → 12.01 | 28.19 → 33.43 | 83.57 → 117.78 | 83.6 → 117.8 | 0 → 0 | 0 → 0 |
| 25000 | 16.84 → 17.74 | 32.92 → 36.74 | 75.72 → 91.45 | 132.30 → 176.65 | 132.3 → 176.7 | 0 → 0 | 0 → 0 |
| 50000 | 38.94 → 36.23 | 65.92 → 71.51 | 116.15 → 146.83 | 206.26 → 255.94 | 206.3 → 255.9 | 0 → 0 | 0 → 0 |

Frame and tick times are in milliseconds. The two frame counts use thresholds of 50 and 100 ms. Input times measure a synthetic pointer event to the game update, excluding physical input devices and display scanout. The day column records day-boundary tick maximums. The queue and age columns give peak replans and oldest wait in ticks **at frame samples**. All-tick queue measurements are in the headless section. A dash denotes a measurement without samples.

### Rendering and memory

| World | Allocation MiB | GC 0/1/2 | Peak RSS MiB | Draw calls | Visible | KiB/frame |
| --- | --- | --- | --- | --- | --- | --- |
| Mature | 313.1 → 302.3 | 21/9/2 → 21/10/2 | 617 → 617 | 3590 → 3149 | 2341 → 2349 | 596 → 539 |
| 5k fixed | 120.1 → 109.4 | 9/2/0 → 8/2/0 | 420 → 421 | 726 → 726 | 285 → 285 | 529 → 379 |
| Render | 18.2 → 17.4 | 1/0/0 → 1/0/0 | 552 → 559 | 2580 → 2521 | 2341 → 2339 | 682 → 474 |
| Sim | 133.5 → 130.8 | 9/4/1 → 9/4/1 | 573 → 577 | 4453 → 4372 | 410 → 410 | 0 → 0 |
| Battle | 41.7 → 40.1 | 4/2/1 → 4/2/1 | 496 → 468 | 636 → 636 | 450 → 450 | 604 → 634 |
| 500 | 227.2 → 222.4 | 10/3/1 → 10/4/2 | 565 → 547 | 2426 → 2407 | 257 → 255 | 64 → 48 |
| 1000 | 132.2 → 127.7 | 11/4/1 → 11/3/1 | 506 → 508 | 2583 → 2552 | 477 → 472 | 99 → 88 |
| 10000 | 145.9 → 134.2 | 12/5/1 → 10/3/0 | 509 → 515 | 1175 → 1190 | 4450 → 4440 | 887 → 678 |
| 25000 | 151.5 → 138.1 | 11/6/1 → 10/5/1 | 621 → 572 | 336 → 338 | 11158 → 11147 | 1102 → 751 |
| 50000 | 230.3 → 215.7 | 17/10/1 → 16/10/1 | 629 → 616 | 336 → 336 | 22114 → 22148 | 2313 → 1316 |

| World | Presentation | Pose | Upload | HUD | Minimap | Detail % after |
| --- | --- | --- | --- | --- | --- | --- |
| Mature | 4.39 → 7.09 | 2.60 → 2.99 | 0.98 → 1.19 | 1.99 → 2.58 | 1.26 → 1.68 | 44.2/55.8/0.0 |
| 5k fixed | 2.18 → 2.10 | 1.79 → 1.70 | 0.27 → 0.24 | 1.51 → 1.47 | 0.83 → 0.98 | 100.0/0.0/0.0 |
| Render | 2.75 → 2.89 | 2.23 → 2.30 | 1.02 → 0.49 | 1.98 → 2.41 | 0.13 → 0.15 | 51.4/48.6/0.0 |
| Battle | 2.48 → 2.35 | 1.99 → 1.75 | 0.35 → 0.41 | 1.72 → 1.51 | 1.24 → 1.33 | 100.0/0.0/0.0 |
| 500 | 1.03 → 0.95 | 0.51 → 0.45 | 0.10 → 0.09 | 0.79 → 0.65 | 0.96 → 0.90 | 38.1/61.9/0.0 |
| 1000 | 0.97 → 1.23 | 0.50 → 0.73 | 0.13 → 0.12 | 0.81 → 0.81 | 0.85 → 0.98 | 36.0/64.0/0.0 |
| 10000 | 5.07 → 4.44 | 3.42 → 3.30 | 1.48 → 1.02 | 2.53 → 3.38 | 1.09 → 1.45 | 41.9/58.1/0.0 |
| 25000 | 7.43 → 6.96 | 6.17 → 6.13 | 2.65 → 2.28 | 7.53 → 7.38 | 2.40 → 2.55 | 14.7/85.3/0.0 |
| 50000 | 14.40 → 15.87 | 10.68 → 12.78 | 5.16 → 5.03 | 11.16 → 16.46 | 3.04 → 4.63 | 14.7/85.3/0.0 |

The first table gives total managed allocation, collections by generation, peak sampled working set, peak draw calls, peak visible citizens and unit MultiMesh buffer volume per frame. The second table gives p95 CPU times in ms, plus the new share of visible citizen frames at full, simplified and distant detail. A flag bearer preserves a detailed standard. GPU execution time was unavailable. Buffer volume excludes terrain, flags submitted individually and driver overhead.

| Mature view | ms/frame | Worst ms |
| --- | --- | --- |
| Buildings | 0.316 → 0.489 | 15.72 → 24.86 |
| ShadowSettings | 0.005 → 0.006 | 0.66 → 0.97 |
| Terrain | 0.028 → 0.036 | 0.19 → 0.16 |
| Lighting | 0.175 → 0.277 | 9.78 → 8.73 |
| Citizens | 1.363 → 1.566 | 10.68 → 12.50 |
| Map | 0.124 → 0.231 | 16.65 → 21.36 |
| Reconnaissance | 0.001 → 0.001 | 0.02 → 0.05 |
| Transport | 0.005 → 0.006 | 0.04 → 0.07 |
| MarkersAndEffects | 0.012 → 0.017 | 0.37 → 0.47 |

| Phase | p95 ms | KiB/frame after |
| --- | --- | --- |
| 1 | 26.25 → 60.13 | 547 |
| 2 | 22.09 → 34.01 | 641 |
| 3 | 13.04 → 33.97 | 374 |
| 4 | 8.91 → 13.96 | 21 |
| 5 | 16.65 → 31.55 | 412 |
| 6 | 24.18 → 39.36 | 673 |
| 7 | 20.19 → 37.47 | 1611 |
| 8 | 20.82 → 35.57 | 1561 |

The last table follows the same eight wall-time segments for every trial. The camera starts at the capital, zooms closer, focuses the battle with a selection, looks toward the coast, zooms out, sweeps across the map, returns and holds. The runner now aligns its first presentation sample to the end of warm-up. All new reports validate the phase byte totals and the sum of the three detail counts.

### Save latency

| World | Captures | Copy | Thumbnail | Capture max | Worst save frame ms (range) | Queue | Left |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Mature | 6 → 6 | 14.4 → 9.2 | 5.3 → 9.0 | 46.5 → 44.8 | 210.7 (206.1–230.3) → 265.6 (120.8–319.6) | 1 → 1 | 0 → 0 |
| Sim | 3 → 3 | 15.6 → 14.1 | 6.3 → 7.7 | 58.2 → 54.3 | 245.0 → 290.6 | 1 → 1 | 0 → 0 |
| 500 | 10 → 10 | 1.2 → 1.2 | 6.0 → 6.2 | 11.1 → 8.8 | 70.0 → 84.2 | 1 → 1 | 0 → 0 |
| 1000 | 10 → 10 | 1.5 → 1.6 | 5.8 → 7.0 | 24.0 → 16.1 | 53.4 → 90.3 | 1 → 1 | 0 → 0 |
| 10000 | 2 → 2 | 36.4 → 50.6 | 6.1 → 8.9 | 42.4 → 59.5 | 138.2 → 198.9 | 1 → 1 | 0 → 0 |
| 25000 | 1 → 1 | 67.8 → 70.1 | 6.3 → 10.9 | 74.1 → 81.0 | 237.1 → 307.4 | 1 → 1 | 0 → 0 |
| 50000 | 1 → 1 | 103.4 → 113.2 | 6.9 → 7.9 | 110.3 → 121.1 | 354.5 → 432.0 | 1 → 1 | 0 → 0 |

| World | Encode | Verify | Disk | Drain |
| --- | --- | --- | --- | --- |
| Mature | 168.8 → 206.3 | 3.5 → 4.0 | 46.7 → 55.5 | 0.0 → 0.0 |
| Sim | 311.2 → 333.9 | 0.1 → 0.1 | 7.8 → 31.1 | 0.0 → 0.0 |
| 500 | 15.6 → 16.9 | 1.9 → 2.3 | 20.6 → 11.1 | 0.0 → 0.0 |
| 1000 | 13.9 → 16.7 | 0.5 → 0.6 | 10.2 → 12.2 | 0.0 → 0.0 |
| 10000 | 445.3 → 584.4 | 0.1 → 0.1 | 7.5 → 19.7 | 0.0 → 0.0 |
| 25000 | 675.5 → 932.5 | 0.1 → 0.1 | 61.7 → 10.7 | 0.0 → 0.0 |
| 50000 | 1068.7 → 1388.7 | 0.1 → 0.1 | 91.1 → 95.9 | 0.0 → 0.0 |

Copy and thumbnail columns give medians in ms. Capture max includes both operations. Save frame includes other work such as that day's economy and political decisions. Queue counts the active write and pending slots. Left is sampled before the final drain. The next table separates median encoding, verification and disk time from final drain time. A dash indicates no save. Render-only never advances the day.

See the [fixed-tick check](#011276--reusing-autosave-storage) for the first regression and the effect of reusing storage.

### Reproduction

Use `Tests/Publish-Windows.ps1 -Godot $godot` from the repository. Keep a copy of the earlier runtime, PCK and data directory together. Use a clean profile per executable and distinct output files. Run these independently.

```powershell
$save = (Resolve-Path .tools/p275/real.json.gz).Path
$game = '.tools/supply/SOVEREIGN.console.exe'
$run = (New-Item -ItemType Directory ".tools/frame-$([guid]::NewGuid())").FullName
$display = @('--audio-driver','Dummy','--resolution','1920x1080','--','--frame-benchmark','--benchmark-exclusive')
$path = @('--benchmark-camera-path','--benchmark-continuous','--benchmark-selection','--benchmark-input')
& $game @display @path --benchmark-mode=combined --seconds=20 --speed=4 --benchmark-preset=3 "--benchmark-save=$save" "--output=$run/city.json"
& $game --audio-driver Dummy --resolution 1280x720 -- --frame-benchmark --benchmark-mode=combined --seconds=20 --benchmark-preset=3 --speed=4 --citizens=5000 "--output=$run/fixed.json"
& $game @display --benchmark-battle --benchmark-input --benchmark-preset=3 --citizens=5000 --seconds=10 --speed=1 "--output=$run/battle.json"
./Tests/Measure-Scale.ps1 -Checkpoint $save -MovingCrowds -IncludeSmall -Seconds 15 -Repeats 1
```

For the two isolated runs use the city command with `--seconds=10` and `--benchmark-mode=render-only` or `--benchmark-mode=simulation-only`. The scale script includes a mature pass too. `-IncludeSmall` adds 500 and 1,000, and the default series preserves the former sizes. Additional 20× and 50× probes use the 720p command with `--seconds=8 --benchmark-preset=4 --citizens=500 --benchmark-input` and the chosen speed. See [the release record](IMPLEMENTATION_STATUS.md) for checks outside timing and remaining limitations.

## 0.11.276 · Reusing autosave storage

The first implementation allocated temporary row arrays with every large save. The day-1,494 test incurred a full collection in all three trials. The final writer rents and clears each array. With fresh pairs against the original copy, all three day-1,494 runs had zero full collections. The harness uses three warm-ups and 11 timed samples per launch. Ranges overlap on this larger campaign. Run the fixed-tick commands in the [comparison below](#011275--movement-daily-work-and-save-capture).

| Save day | Main capture ms (range) | Main allocation MiB | Deferred assembly ms |
| --- | --- | --- | --- |
| 1146 | 15.76 (13.67–15.93) → 8.13 (8.02–10.30) | 6.11 → 5.58 | 4.78 (2.55–4.82) |
| 1494 | 17.21 (15.99–17.40) → 16.11 (15.03–18.52) | 10.75 → 9.87 | 1.30 (1.22–1.32) |

## 0.11.275 · Movement, daily work and save capture

### Reading the comparison

The reference here is `e375b4d`, after the Administration and campaign changes. Both console builds used .NET 8.0.15 Release on the same Windows desktop (i7-12700KF, 20 logical processors, Windows build 26300). One game or benchmark ran at a time. Old → new gives the median for each column separately. Ranges are the minimum and maximum run values. The two mature worlds and the synthetic 5,000 opening had three trials per build in each series. Smaller scale checks and 50,000 had one per build.

All runs used seed 2412, Huge and 20 nations except the 150 case with three. The mature rows start from copies of day 1,146 (5,074 residents) and day 1,494 (6,429, local stores, fog and diplomacy). Numeric rows denote synthetic starting populations. Two full warm-up days preceded measurement. Each day has 112 ticks, with eight authoritative ticks per simulated second. All measured ticks contributed. **Advance** sums simulation calls. **Wall** also includes the final compressed checkpoint and reload verification. Standalone deterministic comparisons ran separately.

The first series completed every baseline before testing the candidate. Several stages slowed across the board, including unchanged code. To check for run-order effects, the second series alternated binaries within each workload, reversing the order on the middle repetition. Both series are below. The older build's own timing varied substantially between series. Attribute small differences cautiously.

### Alternating trials

| World | Residents | Ticks | Advance seconds (range) | Wall × | Advance × |
| --- | --- | --- | --- | --- | --- |
| Day 1,146 | 5080–5140 | 896 | 5.57 (5.06–5.66) → 4.94 (4.70–5.64) | 15.35 → 16.69 | 20.12 → 22.66 |
| Day 1,494 | 6423–6432 | 896 | 8.28 (8.22–9.47) → 7.22 (6.74–8.15) | 10.55 → 11.66 | 13.52 → 15.52 |
| 5000 | 5003–5098 | 1120 | 3.32 (3.07–3.43) → 3.04 (2.92–3.28) | 29.31 → 30.49 | 42.19 → 46.05 |

| World | Median ms | p95 | p99 | Worst day tick ms (range) | Mean ms |
| --- | --- | --- | --- | --- | --- |
| Day 1,146 | 3.49 → 3.07 | 16.17 → 14.19 | 49.55 → 52.61 | 128.0 (126.5–146.3) → 178.1 (160.6–186.2) | 6.21 → 5.52 |
| Day 1,494 | 5.17 → 4.74 | 23.96 → 19.00 | 81.30 → 69.21 | 183.6 (156.9–218.0) → 199.4 (183.7–217.4) | 9.24 → 8.05 |
| 5000 | 2.23 → 1.94 | 5.98 → 6.22 | 17.11 → 18.72 | 47.8 (37.3–57.6) → 48.9 (47.1–53.5) | 2.96 → 2.71 |

Median total milliseconds by subsystem. Traffic is part of movement. Services includes research. AI reports the Strategy stage.

| World | Movement | Traffic | Work | Vision | Services | AI | History | Borders |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Day 1,146 | 1982 → 1778 | 498 → 442 | 1524 → 1412 | 126 → 125 | 481 → 254 | 475 → 516 | 36 → 32 | 136 → 117 |
| Day 1,494 | 2367 → 2258 | 538 → 549 | 2112 → 1788 | 954 → 806 | 767 → 535 | 934 → 696 | 50 → 37 | 113 → 95 |
| 5000 | 2170 → 1932 | 359 → 369 | 318 → 322 | 77 → 87 | 95 → 103 | 129 → 130 | 18 → 21 | 101 → 43 |

| World | Alloc MiB | GC 0/1/2 | Peak managed MiB | End RSS MiB | Verified checkpoint ms | File MiB |
| --- | --- | --- | --- | --- | --- | --- |
| Day 1,146 | 263.3 → 259.1 | 22/5/1 → 22/6/1 | 47 → 48 | 152 → 143 | 1607 → 1677 | 3.53 |
| Day 1,494 | 652.9 → 587.2 | 52/8/0 → 46/9/0 | 64 → 63 | 177 → 175 | 2154 → 2144 | 5.95 |
| 5000 | 174.0 → 165.7 | 15/4/2 → 14/3/1 | 28 → 28 | 103 → 101 | 1328 → 1353 | 1.02 |

In these alternating runs the median simulation times fell by 11%, 13% and 8%. The worst day tick regressed, especially at day 1,146. There the first measured day was the slowest on all six runs. Median Strategy peaks rose from 51 to 67 ms while Services peaks fell from 26 to 13 ms. Daily operations overlap other profiled stages. These measurements do not isolate one cause or guarantee a smoother worst frame. Save capture also warrants another check. On the local-stores map the deferred path reduced main-thread allocation but the isolated capture median increased and all three runs had an additional full collection.

### Initial series and scale checks

| World | Residents | Ticks | Advance seconds (range) | Wall × | Advance × |
| --- | --- | --- | --- | --- | --- |
| Day 1,146 | 5080–5140 | 896 | 4.27 (4.08–4.49) → 5.03 (4.49–5.05) | 18.96 → 16.47 | 26.24 → 22.26 |
| Day 1,494 | 6423–6432 | 896 | 6.04 (5.96–6.18) → 7.12 (7.01–7.42) | 14.12 → 11.72 | 18.53 → 15.73 |
| 5000 | 5003–5098 | 1120 | 2.33 (2.04–2.58) → 2.92 (2.76–3.08) | 39.88 → 32.11 | 60.01 → 47.93 |
| 150 | 150–159 | 672 | 0.17 → 0.18 | 134.27 → 101.33 | 485.09 → 469.18 |
| 500 | 503–566 | 672 | 0.70 → 0.89 | 69.34 → 52.33 | 120.03 → 94.91 |
| 1000 | 1003–1066 | 672 | 0.82 → 0.89 | 59.09 → 49.32 | 102.52 → 94.14 |
| 50000 | 50003–50121 | 1344 | 57.73 → 60.06 | 2.70 → 2.55 | 2.91 → 2.80 |

| World | Median ms | p95 | p99 | Worst day tick ms (range) | Mean ms |
| --- | --- | --- | --- | --- | --- |
| Day 1,146 | 2.79 → 3.12 | 14.11 → 15.47 | 40.41 → 45.91 | 114.9 (103.1–155.5) → 151.3 (147.6–152.7) | 4.76 → 5.62 |
| Day 1,494 | 3.77 → 4.60 | 15.99 → 17.86 | 57.29 → 68.02 | 152.4 (118.0–160.1) → 173.4 (171.8–201.1) | 6.75 → 7.95 |
| 5000 | 1.32 → 1.90 | 4.52 → 5.71 | 14.59 → 16.19 | 37.6 (33.0–40.0) → 44.4 (43.2–45.2) | 2.08 → 2.61 |
| 150 | 0.12 → 0.13 | 0.79 → 0.67 | 3.72 → 3.84 | 5.5 → 5.8 | 0.26 → 0.27 |
| 500 | 0.61 → 0.76 | 2.10 → 3.56 | 14.53 → 14.45 | 12.4 → 14.4 | 1.04 → 1.32 |
| 1000 | 0.72 → 0.81 | 2.51 → 2.96 | 14.38 → 13.42 | 29.6 → 30.0 | 1.22 → 1.33 |
| 50000 | 38.41 → 39.39 | 64.09 → 75.06 | 99.29 → 132.58 | 239.5 → 289.4 | 42.95 → 44.69 |

| World | Movement | Traffic | Work | Vision | Services | AI | History | Borders |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Day 1,146 | 1557 → 1881 | 313 → 458 | 1299 → 1410 | 87 → 121 | 322 → 257 | 358 → 489 | 31 → 37 | 140 → 117 |
| Day 1,494 | 1750 → 2210 | 369 → 532 | 1575 → 1784 | 716 → 779 | 518 → 550 | 608 → 674 | 34 → 44 | 88 → 95 |
| 5000 | 1386 → 1784 | 230 → 366 | 217 → 301 | 67 → 82 | 83 → 103 | 130 → 130 | 18 → 20 | 144 → 43 |
| 150 | 58 → 62 | 10 → 13 | 48 → 51 | 2 → 3 | 7 → 9 | 21 → 25 | 0 → 0 | 19 → 5 |
| 500 | 208 → 278 | 31 → 56 | 203 → 256 | 8 → 13 | 17 → 27 | 141 → 202 | 1 → 2 | 66 → 29 |
| 1000 | 267 → 316 | 55 → 86 | 224 → 250 | 13 → 18 | 20 → 28 | 116 → 136 | 2 → 3 | 96 → 30 |
| 50000 | 50050 → 50439 | 4210 → 5879 | 1364 → 1790 | 1028 → 1131 | 1014 → 1331 | 536 → 686 | 131 → 224 | 532 → 301 |

### Memory, queues and completed work

Allocation counts include the checkpoint. RSS is sampled at the end. The checkpoint column includes writing and reopening the compressed file. Route failures count unsuccessful requests in the measured window. They can be retried. Daily snapshots describe the observed task counts on the first new-build run, including cargo still in transit. Atlas and event counts describe the final archive.

| World | Alloc MiB | GC 0/1/2 | Peak managed MiB | End RSS MiB | Verified checkpoint ms | File MiB |
| --- | --- | --- | --- | --- | --- | --- |
| Day 1,146 | 267.9 → 259.1 | 22/6/1 → 22/6/1 | 47 → 48 | 148 → 143 | 1406 → 1626 | 3.53 |
| Day 1,494 | 653.0 → 587.2 | 52/9/0 → 46/13/0 | 63 → 63 | 177 → 175 | 1677 → 1974 | 5.95 |
| 5000 | 174.9 → 165.7 | 16/5/2 → 14/3/1 | 28 → 27 | 98 → 101 | 1079 → 1285 | 1.02 |
| 150 | 26.1 → 25.4 | 2/1/0 → 2/1/0 | 18 → 19 | 80 → 80 | 437 → 627 | 0.04 |
| 500 | 64.9 → 62.0 | 5/1/0 → 5/1/0 | 22 → 19 | 85 → 85 | 486 → 687 | 0.16 |
| 1000 | 69.2 → 65.0 | 5/0/0 → 4/0/0 | 22 → 22 | 86 → 87 | 568 → 766 | 0.23 |
| 50000 | 1341.7 → 1265.7 | 107/31/2 → 100/28/1 | 100 → 102 | 199 → 233 | 2886 → 3585 | 6.92 |

| World | Requests | Failed requests | Peak pending | Oldest ticks | Left |
| --- | --- | --- | --- | --- | --- |
| Day 1,146 | 32531 → 32531 | 11 → 11 | 19 → 19 | 7 → 7 | 0 → 0 |
| Day 1,494 | 60091 → 60091 | 46 → 46 | 0 → 0 | 0 → 0 | 0 → 0 |
| 5000 | 2275 → 2275 | 92 → 92 | 72 → 72 | 6 → 6 | 0 → 0 |
| 150 | 1120 → 1120 | 0 → 0 | 33 → 33 | 7 → 7 | 0 → 0 |
| 500 | 5641 → 5641 | 0 → 0 | 81 → 81 | 7 → 7 | 0 → 0 |
| 1000 | 5147 → 5147 | 1 → 1 | 83 → 83 | 10 → 10 | 0 → 0 |
| 50000 | 16855 → 16855 | 2814 → 2814 | 2565 → 2565 | 96 → 96 | 0 → 0 |

| World | Moving | Vacancies | Building | Freight loads | Field loads | Awaiting first rest | Atlas | Events |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Day 1,146 | 1118–1415 | 0–3 | 1–23 | 0–0 | 127–188 | 5–21 | 116 | 44491 |
| Day 1,494 | 1727–1771 | 291–317 | 0–2 | 18–30 | 335–383 | 4–9 | 151 | 60436 |
| 5000 | 2453–2844 | 0–6 | 8–21 | 0–0 | 0–0 | 2242–2831 | 2 | 602 |
| 150 | 26–44 | 0–0 | 2–18 | 0–0 | 3–7 | 0–1 | 1 | 155 |
| 500 | 104–237 | 0–23 | 3–105 | 0–0 | 15–30 | 0–7 | 1 | 1069 |
| 1000 | 84–319 | 0–0 | 6–108 | 0–0 | 16–32 | 2–11 | 1 | 1035 |
| 50000 | 49705–49929 | 0–0 | 2–9 | 0–0 | 0–0 | 48922–49937 | 2 | 706 |

Every baseline and candidate pair finished with an identical compressed checkpoint, including the map archive. The first twelve SHA-256 digits in row order are `A4C0A0B597F6`, `1C064C184E0A`, `B54B6F138F4A`, `FB1E07374F2C`, `2130A644322A`, `105FBA41790A` and `7CE551B055A9`. The end-of-run replan backlog was zero on every map. This does not mean everyone arrived. In the day-1,494 branch, one loaded worker near a depot still needed rest and 90 travellers were overdue, as on the reference. In the 50,000 stress case all 20 national food stores were full, there was no food production and 48,922 adults had yet to rest by day 15. See the [separate storage experiment](#011213--measuring-harvest-delivery-under-heavy-traffic). The concentrated opening exercises collisions and queue handling. A long campaign supporting that many people remains unverified.

### Autosave capture at a fixed tick

Each process warmed three copies, then took 11 samples on the same tick. Three independent runs per build, alternating, with normal garbage collection. The old copy assembled every sorted map before returning. The new capture detaches every mutable value immediately and lets the writer build the large indexes later. This isolated probe times assembly on the calling thread after stopping the capture timer. The Windows trials include the actual asynchronous writer, thumbnail and IO.

| Save day | Main capture ms (range) | Main allocation MiB | Deferred assembly ms |
| --- | --- | --- | --- |
| 1146 | 13.72 (12.70–16.49) → 12.84 (9.97–13.47) | 6.11 → 5.69 | 4.99 (4.61–5.11) |
| 1494 | 17.09 (12.99–19.27) → 23.40 (20.96–25.03) | 10.75 → 10.06 | 1.35 (1.18–1.56) |

### Reproduction

Use two clean builds of `Tests/SimulationChecks.csproj` and fresh output paths for each trial. The local test directory is ignored. The two input copies came from `living-world-route-revisions-…/reload/day-001146.json.gz` and `through1494/run-…/slot-1.json.gz`. Use a copy of the same checkpoint on both builds. An arbitrary generated town does not reproduce those worlds.

```powershell
dotnet build Tests/SimulationChecks.csproj -c Release -o .tools/candidate
$dll = '.tools/candidate/SimulationChecks.dll'
$trial = ".tools/trial-$([guid]::NewGuid())"
$days = 8
$world = @('--resume','.tools/p275/real.json.gz')
# Substitute local.json.gz for the other mature run.
# For synthetic openings set $days and use the following argument array.
# $world = @('--seed',2412,'--size','Huge','--nations',20,'--all-ai','--stress-citizens',5000)
dotnet $dll --campaign @world --warmup-days 2 --days $days --profile --all-ticks --soak-log --checkpoint "$trial-save" --checkpoint-every $days --checkpoint-slots 2 --output "$trial.json"
Get-ChildItem "$trial-save/run-*/slot-1.json.gz" | Get-FileHash
dotnet $dll --profile-writer .tools/p275/real.json.gz
dotnet $dll --route-study
```

Use six days for 150, 500 and 1,000, ten for 5,000 and twelve for 50,000. Use `--profile-capture` for the old copy path. `--route-study` compares a grid, anchors, a sector prototype and a flow field over 240 arrivals. The flow field changed 236 routes. The sector result is specific to the fixture and does not justify replacing the live gate and access rules. The check also matched 864 town segments and 11,520 traffic probes against full tests, including 8,022 blocked steps.

## 0.11.213 · Measuring harvest delivery under heavy traffic

The original crowd workload scales town hall beds and food stock with population. Each capital at 50,000 residents starts with 42,000 food against just 900 base storage. The national harvesting rule suspends automatic extraction while there is no space. Zero production alone cannot distinguish full stores from workers unable to reach a field.

The optional `--stress-granaries` flag adds 20 units of dedicated food storage per starting resident to each synthetic town hall. It requires a new `--stress-citizens` run. It leaves the stock, general storage, population, positions, travel rules, collision tests and real campaign settings alone. Use the [crowd test loop](#011210--crowd-and-supply-measurements) with 25,000 and 50,000, separate output names and two passes, one with the flag and one without. Use `--compare` for a daily reload check. Recreate these synthetic starts from the command line because the altered rules are specific to the test runner.

**Day 15 observations.** These tests used seed 2412, 20 AI nations, two warm-up days, 12 measured days and three checkpoint writes. Builds and checks ran concurrently, so the results below concern simulation state only. The full-store count was constant in each run. The field and rest columns report the last daily sample. Production sums all 12 days.

| Initial population | Food storage | Full national stores | Field workers | Still carrying food | Food produced | Housed adult civilians yet to rest |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 25,000 | Standard | 20 | 70 | 0 | 0 | 23,995 |
| 25,000 | Expanded | 0 | 70 | 10 | 19.36 | 24,019 |
| 50,000 | Standard | 20 | 95 | 0 | 0 | 48,922 |
| 50,000 | Expanded | 0 | 95 | 6 | 0 | 49,010 |

The final expanded 25,000-person test passed 12 daily reload comparisons and reproduced both compressed saves byte for byte. Its day 15 SHA-256 was `ab85f456c25c792df65a3e8fc9963e474922f48c8e209201d9441f85de7347fb`.

The expanded 50,000-person run matched both rotating saves and every daily nation summary from the 12-day reload trial made before narrowing unloading to the same row. The day 15 compressed SHA-256 was `9cd3d18ef9b674e09ff5a2342e7230e04117d0cdb01b191a9f9e8cb12ef25dd5`. The standard-storage reports came from that earlier build. All four rows match their final archive counts for field staffing, cargo and adults waiting for rest.

At 50,000, carriers picked up food but no loads reached storage during the sample. This remains a congestion problem. Each capital has a single hall with 2,500 residents. The established local campaign has distributed housing and active production. The two workloads answer different questions.

`--soak-log` counts people assigned to live, completed farms and pastures. Gathering and cargo counts are snapshots of that group. `FullNationalFoodStores` is zero in local inventory mode, where individual depots govern intake. `AdultsAwaitingFirstRest` counts living, housed adult civilians with no recorded rest. It complements the overdue journey audit, which requires a previous rest date.

## 0.11.212 · Route requests after construction

The largest [crowd workload](#011210--crowd-and-supply-measurements) ran again with the same 50,000 starting residents, seed, 20 countries, two warm-up days, 12 measured days and three rotating checkpoint writes. Both runs were separate serial Windows Release trials. The change intentionally affects when each route is refreshed. Neither run used a second simulation during timing.

| Metric | 0.11.211 | 0.11.212 |
| --- | ---: | ---: |
| Peak pending replans | 6,667 | 2,565 |
| Oldest pending request, ticks | 358 | 96 |
| Pending at finish | 5,696 | 0 |
| Buildings completed | 55 | 55 |
| Population at finish | 50,122 | 50,121 |
| Tick median / p95 / p99, ms | 38.94 / 66.65 / 113.38 | 41.61 / 67.11 / 98.23 |
| Worst day transition, ms | 200.32 | 223.44 |
| Peak sampled process MB | 213.8 | 213.3 |
| Headless speed with writes | 2.56× | 2.42× |

The oldest wait fell from 44.75 to 12 simulated seconds. Median tick time and worst day transition rose. This measures queue recovery in a single severe congestion scenario. It does not establish a general speedup. These synthetic worlds continue to depend on starting food. Use the reproduction loop below with just the 50,000 entry. Add `--compare` and new output names for the independent daily reload check. This second run passed all 12 daily comparisons. Both compressed checkpoint slots were identical to the timed run. The day 15 slot had SHA-256 `7ce551b055a9fe492b8e9259ae4bd8c8159482c46ad40025b9fd1ae07f9cdfb4`.

## 0.11.211 · What the builders accomplished

Repeating the two largest [stress starts](#011210--crowd-and-supply-measurements) from scratch with the same world, warm-up, 12 measured days, two checkpoint slots and three writes produced the following results. These are separate single headless runs. The new staffing decisions intentionally change the city layouts, movements and population, so timing is diagnostic. Each test still had exactly the same starting crowd, building rates and collision rules.

| Starting people | Version | Final population | Buildings completed | Nations completing work | Peak / final pending replans | Oldest wait in ticks | p99 tick, ms | Headless rate |
| --- | --- | ---: | ---: | ---: | --- | ---: | ---: | ---: |
| 25,000 | 0.11.210 | 25,083 | 0 | 0 | 0 / 0 | 0 | 62.91 | 5.00× |
| 25,000 | 0.11.211 | 25,112 | 40 | 17 | 663 / 87 | 55 | 47.92 | 5.44× |
| 50,000 | 0.11.210 | 50,083 | 0 | 0 | 0 / 0 | 0 | 100.78 | 2.46× |
| 50,000 | 0.11.211 | 50,122 | 55 | 20 | 6,667 / 5,696 | 358 | 113.38 | 2.56× |

The largest group completed 20 houses, 19 farms and 16 farmhouses. All daily meal samples were full, but the large starts recorded no food production. Their reserve is still doing the work. Completing sites introduces real obstructions. The surge in route requests and tail latency warrants follow-up.

## 0.11.210 · Crowd and supply measurements

These five serial Windows .NET 8 Release trials were headless. They measured 12 consecutive days per synthetic start and 24 days in an established local economy after two warm-up days each. One trial per workload provides a capacity check. The paired timing comparison is [below](#011208--daily-food-access). Each run used two rotating compressed checkpoints, writing and verifying every fourth day. All 18 writes passed. No other builds or simulations ran concurrently.

**Workload.** All worlds used Huge, seed 2412 and 20 AI nations. Synthetic starts give each capital more inhabitants, town hall beds and food. Everyone still moves individually from the same small starting area. The mature day 1,432 save uses ordinary housing, local inventories, fog and active trade. Reported headless speed includes audit and synchronous checkpoint time. Tick percentiles cover the simulation itself. Measurements exclude rendering and player input.

| Start | Measured population | Peak moving at daily samples | Headless rate | Tick p50 / p95 / p99, ms | Worst day transition, ms | Peak pending / oldest ticks | Buildings finished |
| --- | --- | ---: | ---: | --- | ---: | --- | ---: |
| 5,000 synthetic | 5,003–5,111 | 2,857 | 32.08× | 1.47 / 3.78 / 13.76 | 33.87 | 40 / 6 | 63 |
| 10,000 synthetic | 10,003–10,094 | 7,935 | 14.67× | 5.31 / 11.77 / 22.38 | 41.33 | 61 / 7 | 18 |
| 25,000 synthetic | 25,003–25,083 | 24,754 | 5.00× | 19.08 / 32.98 / 62.91 | 121.88 | 0 / 0 | 0 |
| 50,000 synthetic | 50,003–50,083 | 49,993 | 2.46× | 40.69 / 67.86 / 100.78 | 313.42 | 0 / 0 | 0 |
| 6,399 mature | 6,400–6,416 | 1,808 | 13.63× | 4.15 / 15.02 / 39.49 | 114.47 | 0 / 0 | 6 |

**Interpretation.** The two densest worlds completed no construction despite an empty replan queue. Movement took 53.0 of the 60.3 simulated processing seconds at 50,000. The synthetic capitals had a large initial reserve. Their full meals do not demonstrate self-sufficiency. In the local campaign, each daily sample found 16–28 loaded freight workers. It recorded 99,667 food produced, six completed structures, full meals and zero soldiers reporting short meals at the daily samples.

Memory is sampled at daily boundaries after any checkpoint. The first and last samples below exclude write days. Peaks include them. Memory is in decimal MB. Managed heap samples include uncollected objects. These tests cannot establish long-term memory stability.

| Start | Managed first / last / peak | Process working set first / last / peak | Verified writes | Longest write including verification, ms |
| --- | --- | --- | ---: | ---: |
| 5,000 | 23.4 / 48.6 / 49.9 | 84.3 / 119.1 / 123.2 | 3 | 1,033 |
| 10,000 | 29.2 / 51.5 / 58.4 | 95.4 / 127.4 / 135.1 | 3 | 1,667 |
| 25,000 | 37.5 / 85.0 / 85.0 | 108.9 / 163.3 / 166.6 | 3 | 2,288 |
| 50,000 | 81.8 / 72.6 / 131.5 | 146.4 / 163.1 / 205.4 | 3 | 2,974 |
| Local | 54.1 / 61.3 / 99.5 | 137.7 / 150.3 / 188.2 | 6 | 1,507 |

**Reproduction.** Run from the repository root. Use separate output names for each repetition. The runner writes a new UTF-8 TSV next to the JSON report. The row for each day includes the peak route backlog and oldest wait seen during that day, elapsed tick time, worst tick, day transition, cumulative allocations since the previous sample, current memory and checkpoint cost. Free job slots count nominal capacity at completed sites. The count is independent of hiring policy.

```powershell
$run = ".tools/soak-" + [guid]::NewGuid().ToString("N")
foreach ($size in 5000,10000,25000,50000) {
    dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --seed 2412 --size Huge --nations 20 --all-ai --stress-citizens $size --warmup-days 2 --days 12 --profile --all-ticks --soak-log --checkpoint "$run-$size" --checkpoint-every 4 --checkpoint-slots 2 --output "$run-$size.json"
    if ($LASTEXITCODE) { break }
}
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1420/run-2e7b22c5ec8842cd9c9d94a3203a296f --warmup-days 2 --days 24 --profile --all-ticks --soak-log --checkpoint "$run-local" --checkpoint-every 4 --checkpoint-slots 2 --output "$run-local.json"
```

## 0.11.208 · Daily food access

Four pairs of serial Windows .NET 8 Release runs used the day 1,420 local campaign, seed 2412 on Huge with 20 AI nations. Each process ran two warm-up days and eight measured days (896 ticks), growing from 6,396 to 6,399 people over the measured period. Order was AB, BA, BA, AB, with A at 0.11.207 and B at 0.11.208. No other builds, games or simulations ran concurrently. These headless measurements cover simulation time. The table gives medians and ranges of four trials each.

| Metric | 0.11.207 | 0.11.208 |
| --- | ---: | ---: |
| Worst day transition, ms | 141.97 (135.72–148.02) | 108.04 (89.15–130.35) |
| Daily economy total, ms | 296.16 (275.74–303.82) | 225.41 (192.82–236.32) |
| Relief, population and money total, ms | 148.89 (137.90–152.30) | 62.77 (54.76–64.96) |
| Fresh store route queries | 2,304 | 1,625 |
| Median tick, ms | 4.34 (4.00–4.46) | 4.58 (3.65–4.93) |
| p95 tick, ms | 16.29 (14.45–16.99) | 16.15 (13.07–17.17) |
| p99 tick, ms | 49.52 (42.61–61.07) | 53.58 (44.12–59.15) |
| Total simulation, s | 6.43 (5.86–6.49) | 6.56 (5.44–7.10) |
| Achieved speed | 15.74× (15.46–17.03) | 15.35× (14.25–18.26) |
| Allocated MB | 698.22 (698.22–698.23) | 657.10 (657.10–657.10) |
| Peak sampled managed MB | 67.33 (66.70–67.87) | 63.85 (62.81–64.00) |
| Maximum pending routes / oldest wait | 1 / 6 ticks | 1 / 6 ticks |

Every new run had a shorter worst day transition than every baseline run. Overall throughput and p99 varied substantially, with worse medians. This does not establish a general speedup or a frame rate. `Daily.Relief` now separates the relief review from `Daily.Population and money`. Add both to compare with the earlier total. `Access.Courtyard` is nested within the calling stage. A separate instrumented baseline recorded 565 courtyard searches. All four updated runs recorded 266.

All daily per-nation reports and eight compressed day 1,430 archives matched exactly. SHA-256 `C9E8BCB8CE197F7D52EABF31C6D89E1F3BECAE8F2167063BB83ECF0A4CC8CBA5`. Use a new output directory and report name per trial.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1408/run-bd90e9b22b7e4c13ad848b931593f6d5 --warmup-days 2 --days 8 --profile --all-ticks --checkpoint .tools/repeat208 --checkpoint-every 8 --compress-checkpoints --output .tools/repeat208.json
```

## 0.11.201 · Household purchases and first contact

Four pairs of Windows .NET 8 Release campaign runs compared 0.11.200 (A) with 0.11.201 (B), in AB, BA, BA, AB order. The baseline preceded the code changes and the paired trials used the preserved baseline binary. All started from the same local day 1,336 checkpoint for seed 2412, Huge, with 20 AI nations, 6,365 people, local inventories, currency and fog. Two warm-up days preceded eight measured days (896 ticks). Each run used its own process, with no concurrent builds, game tests or rendering benchmark. These are medians across four runs per build.

| Measure | Before | After |
| --- | ---: | ---: |
| Simulation time over eight days | 6.174 s | 5.983 s |
| Median tick | 4.30 ms | 4.19 ms |
| p95 tick | 15.39 ms | 14.53 ms |
| p99 tick | 48.67 ms | 49.72 ms |
| Worst day boundary | 135.40 ms | 131.91 ms |
| Visibility including the spatial index | 810.22 ms | 721.42 ms |
| Meal processing | 46.56 ms | 45.55 ms |
| Retail processing | 45.28 ms | 41.58 ms |
| Allocations | 597.52 MB | 585.92 MB |
| Peak sampled managed memory | 62.94 MB | 63.22 MB |
| Maximum replan backlog | 0 | 0 |

Meals, retail and visibility are cumulative stage times. The visibility pass improved in all four pairs. Total runtime varied from 5.93 to 6.45 seconds before and 5.75 to 6.23 after. The p99 and peak managed memory medians increased slightly. These results do not establish a frame rate or eliminate day-boundary spikes. An earlier three-pair trial of just the shopping changes saved about 11.54 MB of allocations, with no reliable total time gain.

Daily population and every per-nation report matched across the eight final runs. All day 1,346 archives had SHA-256 `BA51DCAF84AF8A1B9956B35BB6309F2208907AD7ADB1C08E52FD0A4001073BEA`. To repeat with the archived day 1,336 folder and a fresh output folder per process, run the following in each checkout.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/after1324/run-8c259d6fb413455d85077f85b524aa33 --warmup-days 2 --days 8 --profile --all-ticks --checkpoint .tools/repeat201 --checkpoint-every 8 --compress-checkpoints --output .tools/repeat201.json
```

## 0.11.197 · Housing, scenery and audio

Before editing, the installed 0.11.194 game ran the two fixtures below. The initial 0.11.197 run used its replacement in the same folder. Both were Windows releases on the i7-12700KF and Radeon RX 5700 XT with Godot 4.4.1 Compatibility, 1440 × 900, Ultra, 100% scale. The combined test includes simulated pointer input. Each process used a fresh profile, a dummy audio driver and 12 seconds of measurement. No builds or other game tests ran alongside these measurements.

- Battle starts at 1× with 5,000 people and 20 staged companies.
- City starts from the same day 1,146 save with 5,074 citizens. It requests 4× with eight camera phases, selection and automatic saving.

Because the initial pair differed, two more comparisons ran with 0.11.194 first and 0.11.197 second each time. The control is an ExportRelease assembly rebuilt from `fdbe6a2` with the current Godot runtime and pack in an isolated folder. The control uses the old sound code and loads only assets it references. P95 and longest frame are in milliseconds. The last column counts saves still outstanding at the end of measurement, before draining.

| Scene | Build | Pair | FPS | P95 ms | Longest ms | Speed | Saves |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Battle | 0.11.194 | Initial | 86.31 | 14.99 | 214.03 | 0.99× | 0 |
| Battle | 0.11.197 | Initial | 74.70 | 18.02 | 343.64 | 0.98× | 0 |
| Battle | 0.11.194 | 1 | 67.81 | 19.28 | 415.17 | 0.97× | 0 |
| Battle | 0.11.197 | 1 | 80.27 | 16.54 | 335.63 | 0.98× | 0 |
| Battle | 0.11.194 | 2 | 94.90 | 13.93 | 207.89 | 0.99× | 0 |
| Battle | 0.11.197 | 2 | 91.32 | 14.27 | 197.91 | 0.99× | 0 |
| City | 0.11.194 | Initial | 80.53 | 24.20 | 208.82 | 3.99× | 0 |
| City | 0.11.197 | Initial | 63.66 | 30.54 | 290.66 | 3.93× | 0 |
| City | 0.11.194 | 1 | 57.45 | 30.99 | 901.28 | 3.64× | 1 |
| City | 0.11.197 | 1 | 61.77 | 30.80 | 418.15 | 3.90× | 0 |
| City | 0.11.194 | 2 | 81.51 | 24.13 | 248.78 | 3.98× | 0 |
| City | 0.11.197 | 2 | 92.74 | 20.54 | 204.78 | 3.98× | 0 |

All runs ended with zero pending simulation ticks. In the first city retest the old build still had a save to drain. The new build finished each measurement with zero saves outstanding. The direction of the frame rate difference changed between pairs. The three-run medians were 86.31 → 80.27 FPS in battle and 80.53 → 63.66 FPS in the city. These short samples varied widely even on the same build. They do not establish a consistent gain or rule out a slowdown. Long frames remain visible. Comparisons on other PCs should use the same save, resolution, camera phases and audio driver. Real Windows playback was checked separately.

## 0.11.194 · Countryside, buildings and unit motion

Windows, .NET 8, Godot 4.4.1 Compatibility, i7-12700KF and Radeon RX 5700 XT. Each sample was a separate 12-second combined run at 1440 × 900 windowed, Ultra, 100% scale and dummy audio. Each process used an isolated application data directory. The battle starts with 5,000 citizens and 20 staged companies at 1×. The city starts from the same 5,074-resident day 1,146 save at 4× with the eight camera phases, selection and autosaves. No build or simulation suite ran during the final trials.

Two runs per scene were recorded before editing. Results varied enough over the session to warrant a second comparison. The control used the 0.11.193 game assembly rebuilt from `9d0dab5` in a separate copy of the same Godot runtime. The order of the later pairs was control, new, control, new. Values below are the two individual runs. P95 is frame duration in milliseconds.

| Scene and build | FPS | P95 ms | Actual speed |
| --- | --- | --- | --- |
| Battle, initial .193 | 128.70 / 127.82 | 11.21 / 11.34 | 0.99× / 0.99× |
| Battle, .193 retest | 107.52 / 122.25 | 12.53 / 12.21 | 0.99× / 0.99× |
| Battle, .194 | 105.82 / 100.63 | 12.50 / 12.63 | 0.99× / 0.99× |
| City, initial .193 | 96.22 / 96.37 | 18.45 / 18.13 | 3.99× / 3.99× |
| City, .193 retest | 87.27 / 88.60 | 19.55 / 20.16 | 4.00× / 3.96× |
| City, .194 | 71.29 / 91.17 | 27.46 / 23.59 | 3.96× / 3.99× |

The new build averaged 103.2 FPS in the battle and 81.2 in the city. The retested control averaged 114.9 and 87.9. This puts the observed rendering cost at about 10% and 8% respectively against the later controls, with substantial run-to-run variation. Against the original baseline the differences were about 20% and 16%. No sample ended with a queued simulation tick or unfinished save. The slowest city frame on .194 took 309 ms. Zoom transitions, large camera jumps and save frames still merit profiling.

In development, giving the renderer smaller batches of vegetation to cull improved a Debug battle trial from 35.6 to 60.6 FPS. The final build also shares wheat geometry, reuses house meshes, swaps distant tree silhouettes and reserves the extra limb meshes for close views. High and Ultra building detail now include 2× MSAA. These trials compare the same preset across versions with the visual changes in place.

To repeat after publishing, use a fresh process for each command and repeat the pair. Substitute your path to the same city save if needed.

```powershell
$game = '.\.tools\supply\SOVEREIGN.console.exe'
$city = (Resolve-Path '.tools\living-world-route-revisions-cf1bfec49ede4440af76789c379ba4e7\reload\day-001146.json.gz').Path
$dir = (New-Item -ItemType Directory -Path (Join-Path .tools ([guid]::NewGuid().ToString('N')))).FullName
$oldRoaming = $env:APPDATA
$oldLocal = $env:LOCALAPPDATA
try {
    $env:APPDATA = $dir
    $env:LOCALAPPDATA = $dir
    $common = @('--audio-driver','Dummy','--resolution','1440x900','--','--frame-benchmark','--benchmark-mode=combined','--seconds=12','--benchmark-preset=3','--benchmark-input')
    & $game @common --benchmark-battle --citizens=5000 --speed=1 "--output=$dir\battle.json"
    & $game @common --benchmark-camera-path --benchmark-continuous --benchmark-selection --speed=4 "--benchmark-save=$city" "--output=$dir\city.json"
} finally {
    $env:APPDATA = $oldRoaming
    $env:LOCALAPPDATA = $oldLocal
}
```

## 0.11.190 · Moving-camera trials through 50,000 residents

Three serial Windows Release trials at each size. .NET 8, Godot 4.4.1 Compatibility, i7-12700KF and Radeon RX 5700 XT. Each fresh process warmed up for three seconds and measured 20 seconds of combined simulation and rendering, with exclusive fullscreen and a verified 1920×1080 viewport at 100%. The script checks all eight camera phases. There were no concurrent builds or campaign simulations. The initial pointer probe produced engine handle errors. That trial was discarded. The replay uses engine-owned mouse events and retains the strict log checks.

```powershell
.\Tests\Measure-Scale.ps1 -Checkpoint .tools/living-world-route-revisions-cf1bfec49ede4440af76789c379ba4e7/reload/day-001146.json.gz -MovingCrowds -Repeats 3 -Seconds 20
```

The first row used a mature save, day 1,146 of Huge seed 2412, with three soldiers selected during the camera pass. The other rows were separate Huge synthetic starts with 20 AI nations and the same seed. Synthetic starts change the initial population, food and housing. They have no comparable standing army at the selection phase. Each run requested a daily autosave and pushed pointer events every ten frames. These runs include more work than the earlier stationary synthetic trials. They are not a matched speed comparison.

Median and range for FPS and achieved speed. Columns for frame p95 and tick p95 are medians of the three reported percentiles. Visible counts and worst times are maxima.

| Residents | Preset / requested | Visible | FPS | Rate | Frame p95 ms | Tick p95 ms | Worst frame ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 5,074–5,107 | Ultra / 4× | 2,355 | 95.10 (93.21–95.44) | 3.997 (3.992–3.998) | 18.78 | 8.50 | 170.86 |
| 10,000–10,022 | High / 2× | 4,471 | 100.54 (100.16–100.68) | 1.999 (1.994–1.999) | 18.79 | 7.97 | 126.51 |
| 25,000 | Strategic spectator / 1× | 11,168 | 111.92 (111.19–112.62) | 0.994 (0.994–1.000) | 23.52 | 22.47 | 189.88 |
| 50,000 | Strategic spectator / 1× | 22,268 | 59.60 (57.94–60.09) | 0.993 (0.991–0.993) | 54.60 | 51.42 | 308.83 |

Counts below are totals across the three runs. Ordinary frames exclude day transitions. Input delay is measured from event handling to the game update. It excludes hardware and display latency.

| Starting group | Frames | Ticks | Over 16.67 ms | Over 50 ms | Over 100 ms | Ordinary p95 ms | Worst transition frame ms | Input p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 5,074 | 5,678 | 1,919 | 467 | 21 | 3 | 18.51 | 170.86 | 5.49 |
| 10,000 | 6,030 | 959 | 501 | 11 | 3 | 18.55 | 126.51 | 5.05 |
| 25,000 | 6,716 | 478 | 718 | 14 | 6 | 23.52 | 189.88 | 11.98 |
| 50,000 | 3,558 | 477 | 903 | 280 | 12 | 54.53 | 308.83 | 31.98 |

Save counts are totals across trials. Backlog includes the current writer. Allocation is the median cumulative allocation over the measured work including the final drain. Process working set is sampled about once a second. Peaks can occur between samples. A save capture is part of the frame that schedules it, so its time overlaps the day transition.

| Starting group | Captures / writes | Worst capture ms | Save backlog peak / exit | Route backlog / oldest ticks | Pending ticks | Allocated MiB | Peak sampled MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 5,074 | 18 / 18 | 33.48 | 1 / 0 | 2 / 7 | 0 | 294 | 576 |
| 10,000 | 9 / 9 | 39.28 | 1 / 0 | 0 / 0 | 0 | 188 | 464 |
| 25,000 | 3 / 3 | 61.43 | 1 / 0 | 0 / 0 | 0 | 167 | 529 |
| 50,000 | 3 / 3 | 110.79 | 1 / 0 | 0 / 0 | 0 | 256 | 594 |

The largest frame in each group contained a day transition and a capture. For the 50,000-person opening, the longest detached snapshot took 104.40 ms. Even outside a day transition, one frame took 180.9 ms. At 5,074 residents the game met the average 60 FPS goal in these short runs. Across 5,678 frames, 467 still took longer than 16.67 ms. There were no engine warnings or errors in the twelve accepted trials.

Reports are under `.tools/scale-e1c27ccca5724520bc68a32bb7570857`. GPU timing remains unavailable. A short synthetic test cannot establish long-term capacity or rule out leaks.

## 0.11.187 · Avoiding walking searches across the sea

Headless .NET 8.0.15 Release, Windows 10.0.26300, i7-12700KF, 20 logical cores. Three serial pairs in BA, AB, BA order. Both binaries included domestic relief. Only B rejected disconnected delivery sites before routing. Each process resumed the same .186 day-366 seed 19 Standard Archipelago checkpoint with three computer nations, fog, diplomacy, local stores, currency, communities and seasons. Each measured all 2,688 ticks of 24 days, from 176 to 197 residents, with no warm-up and no parallel reload. Each final uncompressed archive had SHA-256 beginning `b0b9365706043cca`. A separate comparison with daily reloads on the final build reached the same state.

| Metric, median of three runs (range) | A | B |
| --- | ---: | ---: |
| Failed walking searches in Deliver | 708 | 0 |
| Delivery route computation, ms | 6,661 (6,584–6,706) | 40 (38–44) |
| Simulation seconds | 8.08 (7.96–8.09) | 1.95 (1.95–1.96) |
| p95 tick, ms | 27.43 (27.31–27.43) | 1.39 (1.34–1.42) |
| Allocated MB | 1,206.7 (1,206.7–1,206.7) | 94.59 (94.59–94.59) |
| Worst day transition, ms | 174 (169–176) | 201 (200–206) |

This specific overloaded route improved. The worst day transition regressed in these cold-start trials. Recheck day transitions with warm-up. Local reports are `.tools/p187road1*.json`. Reproduce with `--campaign --resume .tools/p186-arch19/run-89433349a83b4f84a4e2474b1d668734 --days 24 --profile --all-ticks --audit-checkpoints` and a new checkpoint and output directory per run.

## 0.11.184 · Mature Windows campaign

Ran `Tests/Measure-Scale.ps1` with the day-1,146 checkpoint listed below, `-Maximum 5000 -Repeats 3 -Seconds 20`. Windows Release, RX 5700 XT, exclusive fullscreen 1920×1080, 100% viewport, Ultra preset, combined moving camera, selection, continuous simulation, daily autosaves and 4× requested. Each trial recorded 639 ticks, 5,074 to 5,106 residents and up to 2,354 visible.

| Trial | FPS | Rate | p95 frame ms | Worst frame ms | p95 tick ms | Worst tick ms | End working set MiB |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 89.42 | 3.9923× | 20.21 | 188.86 | 9.47 | 124.18 | 562.3 |
| 2 | 89.34 | 3.9933× | 19.95 | 186.96 | 8.89 | 112.38 | 546.8 |
| 3 | 88.67 | 3.9923× | 20.10 | 186.94 | 9.15 | 114.43 | 550.5 |

No engine warnings or pending ticks. The median 89.34 FPS and 3.992× cover a short run. The p95 frame time exceeds 16.67 ms. Extended stability and frame spikes remain open. Different durations preclude a direct speedup comparison with .174.

## 0.11.183 · Building ownership during the daily economy

Huge seed 2412 with 20 AI nations. National start at year 1,053 with 6,837 people. Independent local start at day 1,228 with 6,351. Each Release process used `--campaign --resume <run> --warmup-days 2 --days 6 --profile --all-ticks` (672 measured ticks). Use the inputs listed under .181 in the tracker. The initial baseline preceded implementation. A host interruption separated the initial checkpoint pair, so timings below are from three fresh uninterrupted pairs, run serially in order .183/.182, .182/.183, .183/.182. No simultaneous test workloads, save comparison or checkpoint writing during timing.

| Stores | Build | Daily economy ms, 6 days per run | Simulation s | p95 tick ms | Worst day ms, median / maximum | Allocated MB | Peak managed MB |
| --- | --- | --- | --- | --- | --- | --- | --- |
| National | .182 | 52.205 / 50.462 / 53.006 | 3.193 / 3.120 / 3.235 | 10.92 | 80.80 / 81.49 | 310.79 | 344.50 |
| National | .183 | 42.432 / 42.903 / 45.138 | 3.072 / 3.144 / 3.168 | 10.63 | 77.68 / 82.68 | 309.69 | 344.07 |
| Local | .182 | 127.960 / 124.048 / 124.771 | 3.915 / 3.863 / 3.938 | 12.52 | 125.89 / 128.35 | 402.48 | 56.01 |
| Local | .183 | 103.996 / 106.500 / 104.233 | 3.859 / 3.873 / 3.980 | 12.81 | 127.67 / 151.77 | 402.37 | 55.93 |

Medians for tick and memory figures. Median daily economy cost fell 17.8% nationally and 16.5% locally. Total simulation time fell 1.5% and 1.1%. Local p95 and the worst day regressed. No pending replans at peak or finish. No frame-rate claim from these headless tests.

The checkpoint pair added `--checkpoint <new directory> --checkpoint-every 6 --checkpoint-slots 3`. Both versions produced identical compressed bytes at national day 25,281 and local day 1,236. SHA-256 prefixes were `4495505e6e35676d` and `0cac82ce25c0f1f7`. The pair was slower overall on .183 (3.120 vs 2.545 seconds nationally, 3.945 vs 3.324 locally). All four pairs agreed on daily nation data, events, deaths, standings, diplomacy, voyages and wars.

## 0.11.180 · Workforce review

Seed 2412, Huge, 20 AI nations. National stores resumed from year 1,051. Local stores resumed from day 1,204. The first baseline preceded the optimisation. Three pairs ran serially in fresh Release processes with `--campaign --resume <run> --warmup-days 2 --days 6 --profile --all-ticks`. Order .179/.180, .180/.179, .179/.180. The first pair also saved on the last day. There were 84 workforce reviews over each measured 672 ticks.

| Stores | Build | Workforce ms across 84 reviews, all three runs | Simulation s, all three runs | p95 tick ms | Worst day ms (median / maximum) | Allocated MB | Peak managed MB |
| --- | --- | --- | --- | --- | --- | --- | --- |
| National | .179 | 239.70 / 218.23 / 227.10 | 2.665 / 2.586 / 2.579 | 9.30 | 67.71 / 68.29 | 332.34 | 342.84 |
| National | .180 | 150.08 / 144.08 / 140.32 | 2.662 / 2.685 / 2.608 | 9.60 | 72.63 / 72.95 | 307.61 | 342.33 |
| Local | .179 | 178.21 / 201.12 / 188.06 | 3.234 / 3.506 / 3.355 | 12.24 | 91.53 / 99.31 | 431.25 | 58.76 |
| Local | .180 | 110.19 / 104.56 / 109.28 | 3.196 / 3.148 / 3.163 | 11.43 | 82.58 / 98.17 | 406.90 | 57.54 |

Tick and memory columns are medians. The median review cost fell 36.6% nationally and 41.9% locally. Median allocations fell by about 24 MB per trial. The first run of each pair of builds includes checkpoint allocations. Overall national simulation time increased about 3%, with movement and civilian work taking longer. Local simulation took about 6% less time. Frame rates were outside this test. The slowest day still took 98 ms.

All trials had zero pending replans at peak and finish. Each pair matched daily nation data, standings, wars, deaths, events and diplomacy. Each first pair produced byte-identical compressed checkpoints. Replaying all 24 national and 12 local days also reproduced the archived year 1,052 and day 1,216 SHA-256 values.

## 0.11.176 · Daily review cost

Seed 2412, Huge, 20 AI nations. Started the national runs at year 1,048 and the independent local runs on day 1,168. Each trial used a new Release process, two warm-up days and six measured days (672 ticks) with `--days 6 --warmup-days 2 --profile --all-ticks`. Ran serially in order .175/.176, .176/.175, .175/.176 for each campaign. The first pair also wrote a checkpoint on the sixth measured day. The initial baseline preceded implementation. The treaty column includes organisations. Other columns are medians of three runs, including the median of each run's worst tick.

| Stock | Build | Treaty stage totals per trial (ms) | Council total (ms) | Simulation (s) | p95 tick (ms) | Worst tick (ms) |
| --- | --- | --- | --- | --- | --- | --- |
| National | .175 | 91.66 / 83.55 / 85.80 | 8.97 | 2.81 | 10.14 | 80.06 |
| National | .176 | 22.38 / 19.82 / 20.92 | 2.25 | 2.80 | 10.04 | 71.76 |
| Local | .175 | 58.93 / 63.87 / 62.44 | 6.04 | 3.49 | 12.06 | 118.37 |
| Local | .176 | 17.55 / 17.80 / 17.07 | 1.60 | 3.35 | 11.86 | 110.43 |

The median treaty stage fell 76% and 72%. Total simulation time changed by about 0.4% and 4%. Small overall differences may reflect timing noise. The first pairs produced identical compressed saves. All six pairs matched daily results, and independent 24-day national and 12-day local replays reproduced the previously archived year 1,049 and day 1,180 bytes. Long day transitions remain. These trials measured simulation only.

## 0.11.174 · Campaign and population scale on Windows

Run the [Windows scale script](Tests/Measure-Scale.ps1) against a Release export. This run used the same day-1,146 archive as 0.11.163. Each fresh process used the Radeon RX 5700 XT, Godot 4.4.1 Compatibility, dummy audio output and a private profile. Checked both the 1920×1080 exclusive fullscreen window and a readback of the rendered surface at scale 1. Three serial trials per row, three seconds of warm-up and 30 seconds measured per trial. No concurrent builds or other game benchmarks. GPU time was unavailable.

```powershell
$save = '.tools/living-world-route-revisions-cf1bfec49ede4440af76789c379ba4e7/reload/day-001146.json.gz'
./Tests/Measure-Scale.ps1 -Checkpoint $save -Repeats 3 -Seconds 30
```

The checkpoint is local. To test another campaign, substitute an archive with at least 5,000 residents. The first row uses a moving camera, close and strategic zooms, unit selection, a coast, continuous simulation and daily autosaves. The other rows are separate synthetic starts with 20 AI nations on Huge, seed 2412, a stationary capital view and no daily autosave workload. These rows measure different workloads. They do not establish a speedup over the previous 60-second trials.

Results show medians of three trials and the full range for FPS and achieved rate. Visible population, working set, worst times and peak queues use the highest reported figures across trials. Working set is measured at the end of each trial.

| Population | Preset / requested | Visible | FPS (range) | Speed (range) | Frame p50 / p95 / p99 ms | Maximum frame ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 5,074–5,130 | Ultra / 4× | 2,357 | 84.83 (73.73–85.78) | 3.991 (3.979–3.994) | 11.16 / 21.00 / 37.50 | 280.67 |
| 10,000–10,025 | High / 2× | 573 | 78.93 (67.58–80.60) | 1.999 (1.995–2.000) | 11.27 / 18.70 / 24.57 | 162.06 |
| 25,000–25,004 | Strategic spectator / 1× | 1,449 | 119.94 (118.36–121.12) | 1.000 (1.000–1.000) | 6.75 / 22.74 / 29.72 | 166.45 |
| 50,000–50,004 | Strategic spectator / 1× | 2,900 | 53.32 (51.99–54.05) | 0.995 (0.994–0.996) | 10.87 / 55.95 / 77.43 | 221.75 |

| Population | Tick p50 / p95 / p99 ms | Worst day tick ms | Allocated MiB | Working set MiB | Peak route queue / oldest ticks | Pending ticks at exit |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 5,074–5,130 | 2.50 / 10.19 / 31.13 | 198.18 | 582 | 594 | 22 / 7 | 0 / 0 / 0 |
| 10,000–10,025 | 5.41 / 9.70 / 23.01 | 148.72 | 206 | 416 | 0 / 0 | 0 / 0 / 0 |
| 25,000–25,004 | 15.41 / 29.00 / 73.29 | 129.37 | 166 | 463 | 0 / 0 | 0 / 0 / 0 |
| 50,000–50,004 | 36.60 / 67.49 / 134.23 | 205.65 | 255 | 474 | 0 / 0 | 0 / 0 / 0 |

The mature campaign recorded nine autosaves per run. The slowest capture took 51.53 ms. The slowest tick fell on a day boundary. All twelve trials finished with zero pending simulation ticks. Visible stutters remain even when the average meets the 60 FPS goal.

The largest case simulated 50,000–50,004 residents with at most 2,900 visible. Each run advanced 239 ticks and crossed two day boundaries. Movement alone took 8.38–8.73 seconds across each 30-second sample. This clears the 30 FPS average target in that view, but the 95th percentile frame took 55.95 ms and achieved speed fell slightly short of 1×. A larger active war, long-run memory use and a mature economy at this population remain unverified.

Five of the twelve processes logged a Godot ObjectDB warning after writing the report. A separate verbose 10,000-person reproduction identified five AudioStreamWAV and five AudioStreamPlaybackWAV objects. The final export now gives the audio mixer 350 ms to retire playback after writing all measurements, using the existing smoke and render check routine. The benchmark script also reports engine warnings in the CSV and stops on logged errors. After the change, five four-second verbose 10,000-person trials and the housing test at 1280×720 finished without the warning. The revised script passed a separate five-second campaign check at 1920×1080. The tables use the original twelve runs. Those timings ended before the shutdown step.

Local reports are in `.tools/scale-517918669c144429afe47e72504dc693`. The script creates a unique folder for each invocation. Its CSV lists one row per process. Keep the individual JSON files for frame, tick, queue and save breakdowns. Before going on to another trial it checks for a working set over 3,200 MiB, median tick over 150 ms, worst frame over four seconds or more than 32 pending ticks.

## 0.11.172 · Daily settlement review

Matched .171 against .172 in separate Release processes. Each read the same seed 2412 Huge, 20-nation save using `--campaign --resume <directory> --warmup-days 2 --days 6 --profile --all-ticks --output <report>`. No concurrent tests. Three pairs per campaign in old/new, new/old, old/new order. The first pair also used `--checkpoint <directory> --checkpoint-every 6 --checkpoint-slots 3` for byte comparisons. The table lists all three settlement review totals in run order and medians for other metrics. Simulation time excludes checkpoint I/O.

| Input / version | SettlementLinks total ms | Worst settlement review ms | Simulation s | Tick p95 ms | Worst day ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Year 1,045 .171 | 74.23 / 73.84 / 67.65 | 15.03 | 3.10 | 10.98 | 69.84 |
| Year 1,045 .172 | 48.44 / 53.23 / 54.67 | 11.38 | 3.08 | 11.64 | 76.20 |
| Local day 1,132 .171 | 53.17 / 56.35 / 57.52 | 14.60 | 4.41 | 16.07 | 118.14 |
| Local day 1,132 .172 | 50.35 / 50.51 / 43.95 | 14.84 | 4.45 | 15.79 | 113.64 |

The median daily settlement work fell 28% nationally and 11% locally. Whole-run changes were under 1% in either direction. The national worst day increased. All three endpoint comparisons matched events, standings and the final daily population and work records. The first pair's compressed saves matched byte for byte in both worlds. Separate full 24- and 12-day replays also reproduced the year-1,046 and day-1,144 archives exactly. Large frame stalls remain open.

## 0.11.168 · Windows campaign checks after market changes

Used the .163 Windows settings, hardware and input saves below. One 60-second run per save after warm-up, one process at a time. Confirmed 1920×1080, scale 1, Ultra, moving camera, selection and no pending simulation ticks at exit. New household and retail behaviour changes some outcomes between versions.

| Measurement | Day 1,146 | Local day 1,048 |
| --- | ---: | ---: |
| Residents | 5,074–5,190 | 6,287–6,300 |
| Frames / FPS | 5,080 / 84.65 | 3,617 / 60.28 |
| Ticks / rate | 1,913 / 3.985× | 1,912 / 3.983× |
| Frame p50 / p95 / p99 ms | 10.76 / 21.30 / 36.72 | 14.30 / 32.25 / 54.44 |
| Worst frame ms | 391.74 | 317.81 |
| Tick p50 / p95 / p99 ms | 2.41 / 9.34 / 29.14 | 4.01 / 16.65 / 37.52 |
| Day tick p50 / worst ms | 39.28 / 262.32 | 87.03 / 238.13 |
| Autosave capture p50 / worst ms | 13.82 / 74.67 | 18.36 / 47.36 |
| Allocated / working set MiB | 1,899 / 576 | 3,477 / 619 |
| Peak route queue / oldest ticks | 29 / 7 | 0 / 0 |

The first average rose from 76.44 FPS. The local average fell from 62.15. Both slowest frames were shorter, but the worst day tick in the first campaign took 21 ms longer. Single runs cannot establish a sustained speedup. Capture and daily work still produce visible stalls. These measurements cover one minute, not long-term memory growth.

## 0.11.164 · Traffic, local store access and daily meals

Two headless Release pairs with the same seed 2412, Huge, 20 nations, 12 days, all 1,344 ticks profiled in each process. National starts at year 1,038, local at day 1,048. Ran .163 then .164, then reversed the order. The table gives both measurements in run order within each version. Simulation seconds exclude checkpoint I/O.

| Branch / version | Allocated MB | Simulation s | Tick p95 ms | Worst day ms | Meals total ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| National .163 | 1843 / 1843 | 8.93 / 10.78 | 18.80 / 23.10 | 166 / 230 | <1 / <1 |
| National .164 | 1768 / 1768 | 8.82 / 8.90 | 19.12 / 19.19 | 169 / 165 | <1 / <1 |
| Local .163 | 1212 / 1208 | 11.25 / 12.45 | 26.05 / 24.51 | 449 / 335 | 289 / 256 |
| Local .164 | 1005 / 1005 | 10.65 / 12.38 | 23.90 / 26.33 | 326 / 361 | 160 / 173 |

All four final compressed files per branch matched byte for byte. Both local trials reused 10,662 access results. Allocations fell by about 4% nationally and 17% locally. Total time varied and some tails worsened, including the second local worst day. Large frame stalls remain open.

## 0.11.163 · One minute in each of two mature campaigns

Windows Release, Godot 4.4.1 Compatibility on RX 5700 XT, Ultra, 1920×1080 exclusive fullscreen, native scale. Requested 4×, combined simulation and presentation, moving camera, selection, no housing pause. Each campaign ran in a fresh process after all simulation tests completed. Three seconds of warm-up followed by 60 seconds of measurement. Different population, towns and enabled systems make this a capacity check. Use the earlier matched pairs for comparisons between builds. GPU duration unavailable.

| Measurement | Day 1,146 | Local day 1,048 |
| --- | ---: | ---: |
| Population | 5,074–5,190 | 6,287–6,299 |
| Frames / FPS | 4,587 / 76.44 | 3,731 / 62.15 |
| Ticks / achieved rate | 1,917 / 3.993× | 1,916 / 3.990× |
| Frame p50 / p95 / p99 ms | 12.05 / 23.58 / 41.98 | 13.71 / 31.28 / 59.95 |
| Slowest frame ms | 409.66 | 378.36 |
| Tick p50 / p95 / p99 ms | 2.90 / 11.75 / 31.72 | 3.84 / 16.55 / 50.24 |
| Day tick p50 / worst ms | 41.40 / 241.07 | 102.88 / 285.08 |
| Autosaves / capture p50 / worst ms | 17 / 16.11 / 103.96 | 17 / 18.94 / 49.48 |
| Thumbnail / snapshot p50 ms | 5.90 / 10.60 | 5.66 / 13.24 |
| Allocated / final working set MiB | 1,950 / 560 | 3,719 / 595 |
| Peak visible residents / draw calls | 2,379 / 2,425 | 2,682 / 2,289 |
| Peak route backlog / age in ticks | 30 / 7 | 0 / 0 |
| Pending simulation ticks | 0 | 0 |

In the local trial 87 units were selected. The longest daily economy pass took 71.8 ms. Strategy peaked at 54.9 ms. The most expensive settlement and treaty reviews in the other campaign took 48.1 and 44.7 ms. The day-1,146 test reached the requested average frame rate, but the 95th percentile exceeded the 16.67 ms frame budget. Selection was enabled, with one unit selected on the day-1,146 path. Longer camera phases change the work presented per frame. The one-minute result cannot be compared directly with the earlier 20-second trials.

The separate correctness runs recorded every tick in the continuation from year 1,037 and local day 1,036. National p50 / p95 / p99 were 3.83 / 15.87 / 50.17 ms over 2,688 ticks. Local p50 / p95 / p99 were 4.74 / 21.63 / 84.64 ms over 1,344 ticks. These included daily comparison against reloaded simulations and shared the machine with other tests. They verify continuity. They are unsuitable as isolated throughput measurements.

```powershell
$game = '.tools/supply/SOVEREIGN.console.exe'
$sources = @('.tools/living-world-route-revisions-cf1bfec49ede4440af76789c379ba4e7/reload/day-001146.json.gz','.tools/after1036/run-38fde2e34c07451c826110c61656395f/slot-1.json.gz')
foreach ($source in $sources) {
    $report = "$PWD/.tools/frames-$([guid]::NewGuid().ToString('N')).json"
    & $game --audio-driver Dummy --resolution 1920x1080 -- --frame-benchmark --benchmark-exclusive "--benchmark-save=$PWD/$source" --benchmark-camera-path --benchmark-selection --benchmark-continuous --benchmark-mode=combined --speed=4 --seconds=60 "--output=$report"
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath $report)) { throw 'Missing frame results' }
}
```

## 0.11.162 · Windows retest with household receipts

Three further fresh processes with the 0.11.160 command below. Exclusive 1920×1080 Ultra, RX 5700 XT, native scale, 20 seconds per run. The day-1,146 save had 5,074–5,107 residents and six daily autosaves per trial.

| Run | FPS | Speed | Frame p50 / p95 / p99 ms | Worst ms | Tick p50 ms | Day tick p50 ms | Capture p50 ms | Allocated / working set MiB |
| --- | ---: | ---: | --- | ---: | ---: | ---: | ---: | --- |
| A | 55.25 | 3.969× | 15.09 / 33.41 / 76.86 | 513.18 | 3.50 | 101.64 | 29.47 | 333 / 564 |
| B | 52.45 | 3.993× | 15.49 / 35.84 / 88.82 | 488.07 | 3.53 | 93.64 | 31.66 | 333 / 560 |
| C | 53.57 | 3.936× | 15.79 / 33.24 / 77.62 | 480.77 | 3.51 | 108.97 | 28.73 | 330 / 568 |

No pending simulation ticks at shutdown. Peak route backlog five and oldest request six ticks. Median of trial medians for thumbnails 10.09 ms, detached snapshots 21.52 ms. Slowest capture 108.59 ms. Slowest day tick 326.94 ms. The rate of 53.57 FPS at 3.969× remains short of the target. Results vary between sessions. No claim of a rendering improvement from accounting. Reports in `.tools/p162native{1,2,3}.json`.

## 0.11.161 · Separating the cost of a saved tick from its thumbnail

The 0.11.160 simulation and the new copier ran from the same Release test harness on .NET 8. Each trial loaded a fresh copy, warmed the copier three times, then recorded 11 captures of the same completed tick with normal garbage collection. Three trials per save per build in order A B B A A B. Each last snapshot matched the serialised live state after advancing the original. Day 1,146 upgrades version 23 to 24 on load, so comparison uses the migrated state. The newer archive also passed a separate exact on-disk check.

| Input | Build | Capture median ms | Run medians ms | Slowest ms | Allocated per copy MiB | Gen 2 collections per trial |
| --- | --- | ---: | --- | ---: | ---: | ---: |
| Day 1,146 · 3,526 biographies | .160 | 15.68 | 14.80 / 15.68 / 16.68 | 44.75 | 6.90 | 1 |
| Day 1,146 | .161 | 11.93 | 11.48 / 11.93 / 13.19 | 26.64 | 5.59 | 1 |
| Year 1,036 · 101,919 biographies | .160 | 147.86 | 153.57 / 147.86 / 143.44 | 279.90 | 72.33 | 3 |
| Year 1,036 | .161 | 52.07 | 50.13 / 54.61 / 52.07 | 112.25 | 32.66 | 1 |

Medians of trial statistics. Allocated bytes cover the calling thread. Capture fell 65% at year 1,036. Copying the historical indexes and map bytes still takes longer than a 60 FPS frame. The test excludes screenshots, encoding and disk writes.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --profile-capture .tools/supply/Year-1036.json.gz
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --profile-capture .tools/living-world-route-revisions-cf1bfec49ede4440af76789c379ba4e7/reload/day-001146.json.gz
```

### Windows retest

Repeated the .160 command below three times at the same 1920×1080 resolution, native scale, Ultra preset and 4× request on the same day-1,146 save. Six autosaves per run. Population 5,074–5,107, peak route backlog five, oldest six ticks and no pending simulation ticks at shutdown. Medians across three fresh processes per build.

| Build | FPS | Speed | Frame p50 / p95 / p99 ms | Slowest frame across runs ms | Tick p50 ms | Capture p50 ms | Max capture across runs ms | Allocated / working set MiB |
| --- | ---: | ---: | --- | ---: | ---: | ---: | ---: | --- |
| .160 | 62.15 | 3.959× | 14.41 / 29.47 / 57.08 | 430.50 | 2.91 | 41.58 | 105.11 | 338 / 564 |
| .161 | 50.45 | 3.937× | 17.06 / 34.99 / 80.02 | 493.53 | 3.47 | 29.45 | 108.80 | 328 / 564 |

On .161 the day-change tick took 105.91 ms at the median and 302.85 ms at worst. The thumbnail took 10.82 ms median, with 18.99 ms for the snapshot and slot metadata. Independently calculated medians need not add up. Median capture improved but the worst capture and frame times worsened. Runs were sequential by build. The session did not isolate why non-save ticks and frames were also slower. The sustained frame-rate target remains open. Local reports are `.tools/p160native{1,2,3}.json` and `.tools/p161native{1,2,3}.json`.

## 0.11.160 · Fullscreen retest with about 5,100 residents

Three fresh Windows Release processes, Godot 4.4.1 Compatibility on the RX 5700 XT. Exclusive 1920×1080, Ultra, scale 1.0. The mature day-1,146 input from the .97 trials ran with a moving camera, three selected units, continuous simulation and daily autosaves. Each process measured 20 seconds after warm-up. Population ranged from 5,074 to 5,107. All three exited cleanly with no pending ticks.

| Trial | Ticks | FPS | Speed | Frame p50 ms | p95 ms | p99 ms | Worst ms | Tick p50 ms | Save capture p50 ms | Working set MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 634 | 62.15 | 3.963× | 14.27 | 29.90 | 65.84 | 315.97 | 3.00 | 42.28 | 566 |
| B | 632 | 61.67 | 3.948× | 14.43 | 29.47 | 57.08 | 430.50 | 2.91 | 36.07 | 564 |
| C | 634 | 62.75 | 3.959× | 14.41 | 28.83 | 57.01 | 345.14 | 2.89 | 41.58 | 559 |

The median trial delivered 62.15 FPS at 3.959×. Frame p95 still exceeds 16.67 ms. Historical .97 reached 88.92 FPS and 20.06 ms p95 from this save. Many systems and the resulting population changed between versions. These sessions do not isolate a cause. The larger local-inventory workload below uses a different map state, input sequence and resolution.

Local reproduction with the day-1,146 archive and an unused output filename

```powershell
& .tools/supply/SOVEREIGN.exe --resolution 1920x1080 -- --frame-benchmark --benchmark-exclusive "--benchmark-save=$PWD/.tools/living-world-route-revisions-cf1bfec49ede4440af76789c379ba4e7/reload/day-001146.json.gz" --benchmark-camera-path --benchmark-selection --benchmark-continuous --benchmark-mode=combined --speed=4 --seconds=20 "--output=$PWD/.tools/native-repeat.json"
```

## 0.11.159 · Installed Windows build against .151

Three fresh processes per version. Windows Release, Godot 4.4.1 Compatibility, RX 5700 XT, 1280×720 Ultra, same seed-2412 Huge local day 964 file with 6,210 people. Moving camera, observer, synthetic pointer every tenth frame, daily autosaves and the housing panel in the final phase. Three-second warmup then 15 measured seconds at requested 4×. The effective rate includes around 1.88 seconds paused in housing. Wall-clock sampling gives different tick counts. GPU timing was unavailable. Compare whole releases, including the simulation changes.

| Build / run | FPS | Speed | Frame p50 ms | p95 ms | Worst ms | Tick p50 ms | Input p95 ms | Working set MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| .151 A | 15.70 | 3.21× | 58.46 | 102.56 | 514.05 | 6.13 | 45.42 | 713 |
| .151 B | 15.57 | 3.27× | 59.18 | 105.13 | 619.39 | 6.17 | 69.12 | 732 |
| .151 C | 15.73 | 3.41× | 58.58 | 105.48 | 547.87 | 5.76 | 43.68 | 715 |
| .159 A | 16.97 | 3.49× | 53.63 | 100.50 | 511.25 | 4.99 | 73.98 | 573 |
| .159 B | 17.50 | 3.44× | 51.23 | 89.68 | 556.56 | 4.90 | 41.81 | 567 |
| .159 C | 17.18 | 3.40× | 52.52 | 94.24 | 637.63 | 4.96 | 53.88 | 571 |

| Mean of run metrics | .151 | .159 |
| --- | ---: | ---: |
| FPS | 15.66 | 17.22 |
| Ticks | 396 | 414 |
| Tick p95 ms | 31.00 | 21.44 |
| Input to update p95 ms | 52.74 | 56.56 |
| Minimap median draw ms | 2.08 | 1.43 |
| Presentation median ms | 5.46 | 5.36 |
| Autosave capture median ms | 34.14 | 38.59 |
| Worst capture ms | 87.71 | 81.43 |
| Allocated MiB | 1,145.71 | 661.04 |
| Working set MiB | 719.83 | 570.19 |
| Peak pending routes / oldest ticks | 0 / 0 | 0 / 0 |
| Peak draw calls | 2,127 | 2,280 |

The second .151 process wrote its JSON and then reported an access violation in GodotObject.Finalize on exit. Its measurements are included. All three .159 processes exited successfully. A longer repetition is needed to rule out intermittent errors. The median frame improved but worst-frame and input results varied. The 1080p 60 FPS target remains open.

Use a fresh result filename each time. Local logs use `graphics151t1` through `graphics151t3` and `graphics159t1` through `graphics159t3` under `.tools`.

```powershell
$day964 = ".tools/relief964/run-2fce2330236543d19bf23f95da4a8d38/slot-1.json.gz"
& ./.tools/supply/SOVEREIGN.console.exe --audio-driver Dummy --borderless --resolution 1280x720 -- --frame-benchmark "--benchmark-save=$day964" --benchmark-camera-path --benchmark-mode=combined --benchmark-input --speed=4 --seconds=15 "--output=$PWD/.tools/frame-repeat.json"
```

## 0.11.156 · Evacuation on a day with two wildfire warnings

Repeat the day 964 setup below with .155 and .156. Three independent Release runs per version, three warm-up days and five measured days each. The average of each run's worst day tick fell 48.2%. The weather stage includes the local inventory recount. Two wildfire warnings on day 972 triggered shelter searches. On other days the cost and benefit vary.

| Build | Seconds | Median tick ms | p95 tick ms | Worst day ms | Weather total ms | Worst weather ms | Allocated MB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| .155 | 3.389 | 3.225 | 13.104 | 223.943 | 173.546 | 168.480 | 555.843 |
| .156 | 3.041 | 3.046 | 12.166 | 115.962 | 6.647 | 2.777 | 555.457 |

Worst daily ticks by run were 237.97, 221.42 and 212.44 ms before, then 112.09, 112.19 and 123.61 ms after. Every decompressed endpoint matched the .154 comparison below. The previous per-building scan also ran as a Debug assertion. The repeated-warning test now checks foreign and released beds directly. Large spikes remain on days with strategy and atlas work.

## 0.11.154 · Matched warm runs on the day 964 save

Three fresh Release processes per build, seed 2412, huge world, 6,210 people. Resume the same day 964 archive listed under .151 in IMPLEMENTATION_STATUS. Use `--warmup-days 3 --days 5 --profile --all-ticks --audit-checkpoints --checkpoint-every 5`. The following means cover 560 measured ticks per run. All six decompressed final saves had SHA-256 `0faec520ab4ce76158552ebc0c0e6e0ff7f663024bb6a784c5c669abf1db17db`.

| Build | Simulation seconds | Median ms | p95 ms | Worst day tick ms | Allocated MB | Civilian work ms | Combat ms | Movement ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| .151 | 4.351 | 3.764 | 18.401 | 233.981 | 1323.590 | 1278.118 | 768.573 | 853.157 |
| .154 | 3.342 | 3.171 | 12.718 | 228.949 | 555.842 | 976.494 | 43.653 | 847.695 |

Total simulation time fell 23.2% and allocation fell 58.0%. Combat and delivery scans account for most of the gain. Day-boundary spikes remain large. These are headless simulation measurements and give no FPS result.

## 0.11.152 · Peacetime combat and civilian deliveries

Six fresh Release processes on the same machine, each from the day-964 archive in .151. Six days and 672 samples per run, no warmup. No other campaign or build ran during the measurements. Headless simulation time excludes loading, saving and checkpoint auditing. Allocations are the runner's process measurements in decimal MB. The final uncompressed saves all have SHA-256 `217f5488f18c5aba1365c6f0cddb0408e188f25d9fd5f8666521e652a529b9fc`.

| Build | Simulation s | Tick median ms | Tick p95 ms | Slowest day change ms | Allocated MB | Combat ms | Civilian work ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| .151 A | 7.09 | 4.74 | 30.58 | 275.76 | 1605 | 1167 | 2207 |
| .151 B | 7.41 | 5.43 | 33.13 | 356.99 | 1605 | 1228 | 2225 |
| .151 C | 7.46 | 5.28 | 33.64 | 296.10 | 1605 | 1250 | 2287 |
| .152 A | 6.00 | 5.46 | 23.06 | 367.06 | 688 | 85 | 1791 |
| .152 B | 5.99 | 5.56 | 23.34 | 329.98 | 687 | 86 | 1817 |
| .152 C | 6.03 | 5.37 | 24.12 | 351.46 | 688 | 84 | 1821 |

Mean simulation time fell from 7.324 to 6.008 seconds. Average tick p95 fell from 32.45 to 23.51 ms. Median ticks rose from 5.15 to 5.46 ms and the mean of the worst day changes rose from 310 to 349 ms. These are cold runs in a world at peace. They cannot establish warm performance or frame rate. Replay from .151's local checkpoint with the following arguments and a distinct destination per trial.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --resume .tools/relief964/run-2fce2330236543d19bf23f95da4a8d38 --days 6 --profile --all-ticks --checkpoint .tools/deliveryTrial --checkpoint-every 6 --checkpoint-slots 3 --audit-checkpoints --output .tools/deliveryTrial.json
```

## 0.11.146 · Live borders on the mature local campaign

Installed Windows Release export on the RX 5700 XT, Godot Compatibility, 1280×720 Ultra. The two .145 and four .146 trials each loaded the original .144 day-880 save with 6,115 residents. The same moving camera, simulated pointer, selection, autosave and 4× request ran for 15 seconds after a three-second warmup. Each process ran separately. The map column is the elapsed time in the world map phase divided by its frame count. Presentation measures the entire scene update. Frame p95 includes gameplay and rendering. The wall-clock start tick varies with warmup.

| Build | FPS | Achieved | Map ms/frame | Median presentation ms | Frame p95 ms | Worst frame ms | Godot handle errors |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| .145 A | 14.36 | 3.99× | 7.88 | 16.41 | 99.88 | 391.78 | 24 |
| .145 B | 13.72 | 3.96× | 8.47 | 17.23 | 105.79 | 445.26 | 27 |
| .146 A | 12.82 | 2.98× | 1.21 | 7.05 | 120.80 | 833.02 | 0 |
| .146 B | 14.98 | 3.81× | 0.84 | 5.79 | 100.90 | 441.25 | 0 |
| .146 C | 15.97 | 4.01× | 0.76 | 5.25 | 99.01 | 443.88 | 0 |
| .146 D | 14.89 | 3.93× | 0.85 | 5.62 | 103.84 | 437.34 | 0 |

The large reduction in map work came from separating fog revisions from spectator geometry, bounding contour scans and sharing interpolation coordinates across nations. Mesh updates reuse a live ArrayMesh for each layer. The combined changes eliminated the observed errors in this sample. The isolated render-only control was 28.42 FPS before and 28.1 after. The first .146 run had slower simulation too, with a 7.92 ms median tick versus 4.98–5.22 ms before. Keep that run in the comparison. Day transitions, autosave captures and long frames remain open. These runs cannot establish sustained 4× or a general GPU speedup.

```powershell
$save = (Resolve-Path ".tools/after868/run-1974732a1d5747c9929eaf31c7d86e32/slot-1.json.gz").Path
& ./.tools/supply/SOVEREIGN.console.exe --audio-driver Dummy --borderless --resolution 1280x720 -- --frame-benchmark "--benchmark-save=$save" --benchmark-camera-path --benchmark-selection --benchmark-continuous --benchmark-input --benchmark-mode=combined --speed=4 --seconds=15 "--output=$PWD/.tools/local-live.json"
```

Use `--benchmark-mode=render-only` for the paused control. The 1280×720 housing check compared the actual political and outline vertices between observers. The world fill contained 10,668 vertices, the two nations 3,672 and 3,408. Restoring world observation reproduced both full arrays exactly. Campaign states matched an independent simulation across five visual presets and two frame caps.

## 0.11.142 · Repeated obstructions at 50,000 citizens

Windows Release headless, Huge, 20 AI, seed 2412, profile every tick. Fresh processes started with 50,000 citizens, warmed up for one day and ran five measured days (560 ticks) with one audited checkpoint. All four ended at day 7 with 50,046 residents and an identical compressed save. No changes to the movement schedule, separation radius, travel speed or simulation detail. Allocations are managed bytes during measurement in decimal MB.

| Build in run order | Movement s | Simulation s | p95 tick ms | p99 tick ms | Worst day ms | Allocated MB |
|---|---:|---:|---:|---:|---:|---:|
| .141 | 40.33 | 43.75 | 109.45 | 172.85 | 219.00 | 2,238 |
| .142 | 21.42 | 24.43 | 64.53 | 98.06 | 160.40 | 1,575 |
| .142 | 21.08 | 24.05 | 61.35 | 94.81 | 161.13 | 1,575 |
| .141 | 34.80 | 37.95 | 90.52 | 133.49 | 199.69 | 2,238 |

Mean simulation time fell 40.7% and movement time 43.4%. This artificial setup has 2,500 people per starting hall, including thousands waiting in tightly packed queues. It is a severe test of movement, not a normal city or a rendering measurement.

Matched six-day mature tests on the same two archives as .140 also produced identical compressed saves for each pair. National simulation time changed from 6.03 to 5.86 seconds, movement 1.86 to 1.66 s, p95 25.82 to 25.02 ms and p99 71.61 to 70.52 ms. Local time changed from 8.29 to 8.27 seconds, movement 1.68 to 1.64 s, p95 35.71 to 35.53 ms and p99 94.44 to 99.40 ms. These smaller differences warrant more trials.

## 0.11.140 · Exact routes on two mature worlds

Windows Release headless, Huge, seed 2412, 20 AI. Serial fresh processes resumed day 24,649 (national) or 856 (local) for six days with --profile --all-ticks and an audited archive. Each row covers 672 ticks and excludes save time. Run order was control, original .139 opt-in probe, rolling cache twice, control. Within each world all five compressed archives matched. The same requests occurred on all builds, 23,169 national and 36,923 local.

| World | Cache | Hits | Civilian work ms | p95 tick ms | p99 tick ms | Simulation seconds |
|---|---|---:|---:|---:|---:|---:|
| National | Off | 0 | 2,086 | 23.95 | 63.48 | 5.80 |
| National | Old probe | 133 | 2,038 | 25.88 | 64.68 | 5.82 |
| National | Rolling A | 9,701 | 1,824 | 26.71 | 63.67 | 5.57 |
| National | Rolling B | 9,701 | 1,904 | 28.68 | 67.43 | 5.99 |
| National | Off | 0 | 2,162 | 26.11 | 64.27 | 6.21 |
| Local | Off | 0 | 2,664 | 37.41 | 103.40 | 8.60 |
| Local | Old probe | 3,320 | 2,423 | 33.40 | 87.01 | 7.77 |
| Local | Rolling A | 10,643 | 2,517 | 34.07 | 100.03 | 8.31 |
| Local | Rolling B | 10,643 | 2,922 | 43.02 | 111.32 | 10.01 |
| Local | Off | 0 | 3,041 | 43.61 | 123.88 | 10.14 |

Mean simulation time fell 3.7% nationally and 2.2% locally. National p95 increased. Elapsed times varied enough that the strongest evidence is the work avoided and 20–27 MB lower allocations per run. Use --no-route-cache to compare with search on every trip. The earlier probe cleared all 2,048 entries when full.

A 50,000-person pair on the same seed with one warm-up day and five measured days finished at 50,046 in both runs. Both used the default during warm-up, then disabled or enabled reuse during measurement. No trips repeated in the 3,073 requests. Simulation time was 38.18 / 41.75 s, p95 90.34 / 111.83 ms, movement 35.07 / 38.41 s. This pair regressed and dense movement remains a priority.

## 0.11.136 · Matched seasonal and high-population trials

Windows Release, headless, seed 2412, Huge, 20 AI nations, profiling every tick. Local runs resumed the day-832 archive from 0.11.135 for 12 days (1,344 ticks) in old, new, new, old order. Each included one audited checkpoint. The stress pair started with 50,000 citizens, warmed up one day and measured five (560 ticks). All runs were serial. Times are milliseconds except the last column. Preparation is included in the combined settlement column.

| Campaign | Build | Labour total | Settlement links + preparation | p99 tick | Worst day change | Simulation seconds |
|---|---|---:|---:|---:|---:|---:|
| Local 1 | .135 | 91 | 524 + 0 | 95.84 | 345.08 | 13.80 |
| Local 1 | .136 | 18 | 127 + 273 | 81.10 | 249.51 | 13.74 |
| Local 2 | .136 | 19 | 126 + 252 | 80.97 | 389.01 | 13.69 |
| Local 2 | .135 | 83 | 596 + 0 | 93.07 | 487.42 | 13.80 |
| 50k | .135 | 266 | 143 + 0 | 124.82 | 234.83 | 33.66 |
| 50k | .136 | 14 | 143 + 0 | 117.68 | 169.79 | 33.68 |

The four local day-844 saves matched the independently replayed original byte for byte. Each revised run reused 11,328 prepared catchment entries. Both stress trials ended at 50,046 residents. Labour review and day changes improved. The stress pair is a short sample, total runtime was essentially unchanged and long frames remain. The wider rendering and sustained-load targets remain open.

## 0.11.135 · Last approach to a crowded home

Three days per Release process, 336 fixed ticks, seed 2412, identical traces and audited checkpoints from national day 24,601 and local day 829. Both new runs matched independent reload runs byte for byte. The local control also matched. The national change allowed a resident who had missed 46 days of rest to reach home and return to work.

| World | Shared approach | Overdue trips | Peak queue | Tick p99 ms | Worst day ms | Simulation s |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| National | Before | 128 | 15 | 77.38 | 159.99 | 3.78 |
| National | After | 127 | 15 | 77.12 | 153.96 | 3.87 |
| Local | Before | 61 | 0 | 112.35 | 396.71 | 4.74 |
| Local | After | 61 | 0 | 115.92 | 373.32 | 4.80 |

The short tests check travel behaviour. Both simulation totals increased slightly and each sample contains only three day transitions.

## 0.11.133 · Freestanding watchtowers

Release runs used the same day-781 local source, seed 2412, 20 nations, full tick samples, profile and one audited save on day 793. Each covered 1,344 ticks. A separate daily reload run produced a byte-identical archive to the second row.

| Tower completion | Peak waiting | Oldest wait, ticks | Route searches | Tick p99 ms | Worst day ms | Simulation s | Overdue at finish |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Full refresh | 1,410 | 56 | 75,253 | 104.96 | 311.46 | 14.87 | 54 |
| Local checks | 31 | 7 | 74,272 | 109.79 | 310.60 | 14.91 | 67 |

No requests remained queued in either trial. Preserving remote trips changes the order of arrivals. The second run ended with 5,890 residents versus 5,888 and minimum meal coverage of 99.57% versus 99.13%. Both recorded zero repeated or nearby loads. This addresses a route queue spike. These timings do not establish a throughput improvement.

## 0.11.128 · Blocked entrances during meals

Four fresh Release processes ran in the order shown with the same local day-733 checkpoint, traces, seed, 1,344 ticks, all-tick profiler and audited save at day 745. Each run made 12,228 store route requests. All four final archives were identical to the paired daily reload run. The ordinary path and corner fallback remained available.

| Trial | Slowest store route ms | Slowest nation meal pass ms | Total meal time ms | Worst day ms | Tick p99 ms | Simulation s |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.11.127 first | 176.12 | 352.04 | 651.04 | 493.61 | 91.08 | 14.82 |
| Revised first | 2.22 | 11.51 | 316.83 | 385.63 | 107.79 | 13.67 |
| Revised second | 0.34 | 8.65 | 284.40 | 317.78 | 89.79 | 13.33 |
| 0.11.127 second | 183.56 | 362.83 | 682.45 | 515.34 | 103.50 | 14.59 |

The mean simulation time fell from 14.71 to 13.50 seconds in this workload. The slowest day still took over 300 ms and tick p99 varied. These are CPU simulation measurements. They do not measure graphical frame rate.

## 0.11.126 · Regional route checks

Release builds ran seed 2412 from the same two source checkpoints before and after, with profiling, all tick samples, the same citizen traces and one audited checkpoint per run. Single runs include startup effects. Times in the table are measured simulation time. The national run had no backlog to remove.

| Trial | Ticks | Replan searches | Peak waiting | Oldest wait in ticks | p99 ms | Worst day ms | Total s | Allocated GB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Local day 733, before | 1,344 | 2,583 | 1,800 | 63 | 102.36 | 609.84 | 13.40 | 2.904 |
| Local day 733, after | 1,344 | 9 | 0 | 0 | 97.41 | 717.16 | 15.18 | 2.856 |
| National day 24,457, before | 672 | 8 | 0 | 0 | 79.00 | 153.84 | 5.76 | 1.700 |
| National day 24,457, after | 672 | 8 | 0 | 0 | 85.10 | 187.17 | 6.97 | 1.700 |

The local queue ended at 299 before and zero after. Total route searches fell from 72,084 to 69,421, with 94 overdue journeys in each run. The new run had one additional birth. Both national runs ended with 6,821 residents and 127 overdue travellers. Elapsed times increased on both workloads. Repeated timings and investigation of the worst day boundary remain necessary before claiming a throughput improvement.

## 0.11.119 · Chronicle capture and meal processing

Six fresh Release processes ran the year-1,016 archive check in the order old, new, new, old, old, new. The old version copied every event and its witness array. The revised version shares only immutable entries, copying the list and keeping all mutable game data detached. All six files matched the source after loading. Each capture includes initialising the copier, which the interactive game prepares before play.

| Year 1,016 slot check | Previous median (range), ms | Revised median (range), ms |
| --- | ---: | ---: |
| Capture | 362 (360–375) | 191 (184–197) |
| Write | 2,277 (2,117–2,291) | 2,201 (2,198–2,265) |
| Cold list | 52 (49–55) | 50 (49–53) |
| Load | 2,631 (2,629–2,646) | 2,765 (2,748–2,770) |

Loading took about 5% longer. The test replaced a live entry after capture and advanced the simulation during a background save. The captured state remained exact. A 191 ms capture can still be noticeable.

For meals, six separate processes profiled all 1,344 ticks from local day 667 through day 679 with the same settings, order of trials and no warm-up. Both versions used immutable history. All runs made 70,362 route requests and produced identical compressed saves. Advance the 0.11.117 day-667 branch with `--days 12 --profile --all-ticks --trace-citizens 1479` and a new output and checkpoint destination per run.

| Local food trial | Previous median (range) | Revised median (range) |
| --- | ---: | ---: |
| Meal processing, total ms | 578 (541–596) | 246 (244–257) |
| Worst day transition, ms | 387 (378–391) | 298 (294–326) |
| Simulation, seconds | 12.40 (12.20–12.42) | 12.04 (11.84–12.49) |
| Allocated, MiB | 2,484 (2,484–2,485) | 2,466 (2,466–2,466) |

The lookup is rebuilt per nation after maintenance and retail. It retains doors and building references for a single meal service. No stock balances, prices, customer claims or routes carry over to another household.

## 0.11.118 · Large campaign saves

The game could import year 1,015 but failed to save it. Nesting the entire world as one 266,793,434-character value exceeded the JSON writer's limit. Format 2 keeps slot metadata separate and serialises the world through gzip. The new library verifies both parts before displaying a slot. The content schema is unchanged. To reproduce the player slot check on a current canonical checkpoint, run the following command from this checkout.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --archive-slot-check .tools/supply/Year-1015.json.gz
```

The disposable quicksave took 40,148,102 bytes. Two trials measured 395–428 ms to capture, 2,270–2,424 ms to write, 52–54 ms for a cold listing and 2,798–2,827 ms to load. Both matched the imported checkpoint exactly. These are simulation-library measurements without Godot rendering. Capture can still cause a noticeable pause. Autosave encoding runs in the background.

### Daily reload verifier

Separate Release trials used the same six days on each branch, including a second simulation, daily reload, all ticks profiled, journey traces and one compressed audit. The new runner keeps two reusable UTF-8 buffers and checks the replica against the daily bytes. The local branch began on day 661 and the national branch on day 24,361. The compressed outputs matched both the original verifier and independent uninterrupted simulations. Memory samples are from the harness, including the second world. These are single comparisons.

| Stores and comparison | Wall s | Highest sampled managed MiB | Final process MiB | Allocated MiB |
| --- | ---: | ---: | ---: | ---: |
| National, strings | 58.86 | 10,799 | 7,754 | 25,553 |
| National, streamed comparison | 55.60 | 3,604 | 3,133 | 10,711 |
| Local, strings | 17.52 | 548 | 704 | 3,938 |
| Local, streamed comparison | 17.28 | 246 | 315 | 3,022 |

## 0.11.115 · Fog of war in a mature world

The 0.11.114 local save started at day 649 with 20 nations and 5,421 residents. Both Windows Release runs profiled every tick for 12 days with no warm-up or concurrent benchmark. Both traced citizens 779, 1479 and 1912 and wrote one compressed checkpoint. Simulation times exclude the checkpoint and audit. The visibility stage includes rebuilding the people index.

| Version | Visibility s | Simulation s | Allocated MiB | Median ms | p95 ms | p99 ms | Worst day change ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.11.114 | 4.65 | 17.22 | 3,688 | 4.77 | 39.19 | 118.92 | 281.16 |
| 0.11.115 | 1.28 | 13.79 | 2,503 | 4.71 | 28.97 | 110.49 | 376.80 |

The final survey included 3,998 distinct observer records summed across nations. The old cache flushed at 4,096 keys. The new grid retains the previous and current surveys, each capped at 16,384 keys and 2,097,152 cell indices. Overflow still receives full sight checks. Gathering observers, building cells and contact cells together avoids repeated lookups and sorting buffers.

The baseline, revised run and independent daily reload trial produced identical compressed day-661 files. All three made 69,181 route requests. The single worst day change took longer in this pair. Day-boundary stalls remain open.

## 0.11.114 · Diverting new arrivals at crowded passages

All four Windows Release runs began at day 643 with 5,390 residents and the same local inventories. Each measured all 672 ticks through day 649 without a concurrent benchmark and wrote one compressed checkpoint. Each variant was run once. The simulation column excludes the checkpoint and report. Nearby loads count the carriers still holding the same load close to their starting point without rest.

| Approach | Overdue travellers | Nearby loads | Minimum meals | Median ms | p95 ms | p99 ms | Simulation s | Allocated MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Existing response after blocking | 116 | 11 | 98.55% | 4.47 | 46.13 | 138.13 | 8.55 | 1,749 |
| Look four metres ahead | 103 | 4 | 99.26% | 4.40 | 45.55 | 130.73 | 8.48 | 1,775 |
| Look five metres ahead, wider detour | 95 | 3 | 98.15% | 4.70 | 46.92 | 137.96 | 8.87 | 1,783 |
| Five metres, cost limit and coarse traffic counts | 103 | 4 | 98.59% | 4.54 | 43.24 | 131.61 | 8.53 | 1,774 |

The shipped version caps the extra walking cost of each advance diversion at a quarter day. A small grid of counts skips detailed probes where fewer than six people could be blocked. The final median was slightly higher than the original and allocations rose about 25 MiB. The tail times fell in this sample. Total simulation time was similar. A longer run is needed to establish a speed change.

Worker 1479 missed rest throughout the first two trials. The wider diversion let him rest on day 646 and the capped version on day 645. The wider route left fewer delayed travellers but had the lowest meal coverage and highest time cost. The final checkpoint matched a separate daily reload run byte for byte.

## 0.11.113 · Access to local food

Two runs from day 619 compared the 0.11.112 street build and the revised meal distribution through day 631. On day 624 Juniper Vale had over 1,800 food, but the central households had exhausted the only stores some others could reach. Reassigning public meals where another store could supply the first household brought coverage there from 227 of 240 residents to 240 of 240. Across all 240 daily national observations the minimum rose from 94.58% to 99.52%, and the count below 99% fell from eight to zero.

The new run ended with 5,327 residents versus 5,321. Nearby held loads fell from nine to eight, while overdue journeys rose from 121 to 125. These results measure the outcome of the simulation, including changes to population and employment. They do not establish a speed improvement.

## 0.11.112 · AI streets and route updates

Each Release runner measured all 1,344 ticks of the same 12 days with `--profile --all-ticks`, a single compressed checkpoint at the end and no concurrent benchmark. National stores began on day 24,319 with 6,804 people. Local stores began on day 619 with 5,257. These are single headless trials per variant on Windows, .NET 8.0.15, without warm-up. The simulation column excludes checkpoint reads, writes, reports and reload comparisons. Use the 0.11.111 continuation paths in IMPLEMENTATION_STATUS.md.

| Stores and policy | Completed segments | Median ms | p95 ms | p99 ms | Worst day transition ms | Simulation s | Allocated MiB | Routes | Peak queue | Final queue |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| National, before AI streets | 0 | 3.73 | 18.53 | 53.62 | 228.13 | 8.72 | 1,667 | 42,766 | 0 | 0 |
| National, global route updates | 49 | 6.37 | 21.52 | 135.91 | 224.85 | 13.84 | 2,593 | 117,860 | 1,737 | 1,282 |
| National, local route updates | 42 | 5.04 | 19.61 | 62.51 | 186.03 | 10.66 | 2,016 | 53,741 | 42 | 0 |
| National, final | 42 | 4.78 | 18.75 | 60.43 | 178.74 | 10.19 | 1,968 | 53,741 | 42 | 0 |
| Local, before AI streets | 0 | 3.87 | 33.47 | 96.88 | 286.41 | 14.26 | 2,954 | 68,048 | 1,773 | 0 |
| Local, global route updates | 20 | 4.21 | 35.04 | 108.80 | 288.97 | 14.80 | 3,302 | 71,305 | 1,763 | 173 |
| Local, local route updates | 21 | 4.21 | 36.26 | 107.07 | 292.95 | 14.89 | 3,307 | 67,272 | 1,472 | 0 |
| Local, final | 21 | 4.12 | 36.55 | 103.93 | 276.55 | 14.85 | 3,245 | 67,272 | 1,472 | 0 |

Local updates changed which travellers reconsidered their routes, changing construction and employment. The final optimisation used a dense central road index and rejected uncompetitive detours before sampling the path. Both final saves matched the preceding local-update version and the separate daily reload trial byte for byte. Final populations ranged from 6,803 to 6,810 and 5,257 to 5,321.

New streets still cost time versus the original zero-road runs. The final national run had 167 overdue travellers versus 169. The local run had 121 versus 106, and its minimum national meal coverage was 94.58% versus 97.42%. Thirteen residents of nation 7 missed food on day 624. That nation had no completed roads. These runs cannot isolate the cause of the missed meals.

## 0.11.106 · Replaying the year after 1,011

Huge Classic Island, diplomacy, national inventory, seed 2412, 20 AI nations. Each new Release process started with the same 6,806 residents on day 24,265 and measured all 2,688 ticks through day 24,289. The 0.11.105 changes affect coastal campaigns and were also present in the first baseline. The comparison command was `--campaign --resume <year-1011-directory> --days 24 --profile --all-ticks --checkpoint <new-directory> --checkpoint-every 24 --checkpoint-slots 3 --compress-checkpoints --audit-checkpoints --output <report.json>`. Simulation seconds exclude loading, checkpoint writing and audit work.

| Run in execution order | Median ms | p95 ms | p99 ms | Worst day change ms | Traffic index ms | Treaty stage ms | Simulation s |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Baseline | 3.764 | 15.742 | 54.993 | 183.550 | 1,722 | 342 | 16.190 |
| Discarded grid clearing trial | 4.261 | 16.338 | 57.465 | 185.213 | 1,958 | 327 | 18.070 |
| Ordered roster and diplomacy | 3.834 | 15.972 | 54.885 | 185.975 | 1,254 | 302 | 16.421 |
| Baseline | 3.837 | 16.616 | 54.519 | 188.792 | 1,741 | 355 | 16.618 |
| Ordered roster and diplomacy | 3.475 | 13.084 | 52.074 | 180.320 | 1,110 | 305 | 14.922 |

Traffic index and treaty stage columns are totals. The retained version cut mean traffic indexing time by 32% and mean treaty work by 13%. Mean simulation time fell by about 4.5%. Individual whole-run timings overlap. Day transitions still exceed 180 ms and allocations were about 2,520 MiB per run. These are headless timings. Rendered frame rates were not measured here. All five archives matched byte for byte, including the 173 overdue travellers. The slower trial used a dense grid clear and did not yet reuse the citizen list.

## 0.11.102 · Research effects after 1,010 years

Release runner, Huge Classic Island, 20 AI countries, seed 2412, national inventories, diplomacy, day 24,241 with 6,810 residents. Each fresh process simulated the same 896 ticks in eight days. The two 0.11.101 runs bracketed two runs with per-tick research reuse. Each requested 28,532 routes. Times are headless simulation measurements, excluding archive loading and saves.

| Build in trial order | Median ms | p95 ms | p99 ms | Worst day change ms | Civilian work total ms | Allocated MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.11.101 | 4.366 | 22.146 | 74.61 | 189.55 | 1,784 | 604.7 |
| 0.11.102 | 4.246 | 19.606 | 67.88 | 191.20 | 1,681 | 591.0 |
| 0.11.102 | 4.247 | 21.891 | 73.64 | 188.72 | 1,735 | 591.0 |
| 0.11.101 | 4.444 | 20.075 | 63.71 | 180.08 | 1,754 | 604.3 |

The average of the two medians fell about 3.6%. Mean allocations fell 13.5 MiB. Worst day changes and p99 varied, with slightly higher averages in the new build. Two trials do not establish a GPU improvement or eliminate transition spikes. A separate experiment reusing building approaches showed little consistent gain and was discarded.

Reproduce from the day-24,241 save with `--campaign --resume <directory> --days 8 --all-ticks --profile --output <report.json>`. Local reports are in `.tools/furnish/{old1,new1,new2,old2}.json`. Separate 24-day continuations before and after the optimisation produced 491,006,934 identical bytes after decompression. See the [archive report](Docs/Endurance/README.md#beyond-the-first-millennium) for the input and full-year command.

## 0.11.97 · Matched Windows frame times

The exported game ran six full-screen 1920×1080 trials on the same mature day-1,146 save as the 0.11.55 native tests. Ultra, 1.0 scale, Compatibility renderer, RX 5700 XT. Each trial had three seconds of warm-up and 20 measured seconds at 4×, with selection, camera movement and daily saves. The order was old, new, new, old, old, new. Other campaign runs and builds were stopped. Every trial advanced 639 ticks, finished with zero pending ticks and covered 5,074–5,101 residents.

| Build | FPS | Achieved speed | Median frame (ms) | p95 (ms) | p99 (ms) | Worst frame (ms) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.11.94 | 88.76 | 3.992× | 10.47 | 20.41 | 37.93 | 175.87 |
| 0.11.97 | 88.92 | 3.992× | 10.44 | 20.06 | 39.35 | 171.48 |

Each entry is the median of three trial statistics. The single slowest frames were 187.84 and 175.31 ms. This is essentially unchanged average rendering throughput. The p99 frame time increased. Short stalls still exceed the 16.67 ms target. The local-inventory simulation improvements below were measured in a different campaign. They do not imply an equivalent FPS gain.

Reproduce with the exported console executable and `-- --frame-benchmark --benchmark-exclusive --benchmark-save=<day-1146.json> --benchmark-camera-path --benchmark-selection --benchmark-continuous --benchmark-mode=combined --speed=4 --seconds=20 --output=<report.json>`. The local results are in `.tools/frames097`. The starting file is `.tools/living-world-route-revisions-cf1bfec49ede4440af76789c379ba4e7/reload/day-001146.json`.

## 0.11.95 · Reservations and reconnaissance in a working economy

The paired builds used the same Release runtime, machine, instrumentation and starting file. Baseline 0.11.94 included the additional timing counters. Seed 2412, Huge, 20 AI nations, 4,032 residents on day 481. Diplomacy, local stores, seasonal weather, currency, reconnaissance and communities were on. A separate long campaign ran during these tests. Each process started cold without discarded days. All ticks were measured. The timing of `Advance` excludes checkpoint writes.

| Run | Median tick (ms) | p95 (ms) | p99 (ms) | Worst day transition (ms) | Simulation (s) | Allocated (MiB) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Before, 6 days | 4.010 | 38.479 | 179.361 | 861.271 | 9.935 | 1,048 |
| After, 6 days | 5.206 | 28.132 | 72.936 | 274.118 | 6.085 | 919 |
| Before, 24 days | 3.280 | 31.337 | 132.993 | 904.158 | 32.714 | 4,334 |
| After, 24 days | 2.389 | 18.142 | 54.923 | 247.104 | 16.460 | 3,819 |

The six-day rows are medians of three 672-tick trials per build. The middle tick regressed by 29.8% over those short runs even though the total time fell 38.8%. For the longer check one run per build covered an entire game year, 2,688 ticks. Total simulation time fell 49.7%, median tick time fell 27.2% and the slowest day transition fell 72.7%. The latter still produces a visible pause. Allocations are cumulative. Native rendering is measured separately.

The final saves matched byte for byte after decompression at both day 487 (21,468,096 bytes) and day 505 (22,019,450 bytes). The same workers, households, markets, scouts, soldiers and visibility masks were processed. Over the longer run total time spent serving meals changed from 4,970 to 554 ms, depot resupply from 5,125 to 153 ms and factories and shops from 3,330 to 100 ms. These subtotals are included in their parent stages. Read them from `performance.details` in a profiled report.

Reproduce with `--campaign --resume <day-481-directory> --days 24 --profile --all-ticks --checkpoint <fresh-directory> --checkpoint-every 24 --checkpoint-slots 3 --compress-checkpoints --audit-checkpoints --output <report.json>`. The local starting directory is `.tools/receipts/checks/run-1db3e08995fe4e4e9493a80b13273a1c`. To regenerate the original input use 0.11.93 with `--campaign --seed 2412 --size Huge --nations 20 --all-ai --diplomacy --local-stores --currency --communities --seasons --reconnaissance --days 480` and those checkpoint options. A new game on later code can diverge because routing and civilian trade have changed.

## 0.11.88 · Accounting for large balances

In the original year-700 world, 10 of the 20 treasuries had balances large enough to round a single deposit of 0.1 gold to zero. A 12-day continuation from day 16,801 to 16,813 recorded aggregate net receipts of 79,086.2047 gold. The change in actual balances was 76,876.4054 before and 79,086.1696 after retaining fractional payments. Both trials ended with 6,465 residents. The absolute discrepancy fell from 2,209.7993 to 0.0351 gold. The daily summary counters still use floats. The residual is observable in the audit.

Compare closed days by subtracting the current day's unclosed net flow from each treasury at both endpoints. The audit reports the sum of the daily production and consumption differences, the actual treasury change and the difference between them. Reproduce on 0.11.88 with the year-700 directory, `--days 12 --checkpoint <new-folder> --checkpoint-every 12 --checkpoint-slots 3 --compress-checkpoints --audit-checkpoints`. The local result is in `.tools/cash/checks`. This correction does not address the source of long-term surpluses or reconstruct past transactions.

## 0.11.87 · Streaming large checkpoints

Starting from the same day-16,801 archive in separate Release processes, both runners advanced six days and published three compressed checkpoints two days apart. All three pairs of decompressed JSON streams compared byte for byte, with lengths 334,978,818, 335,028,298 and 335,086,985. Both runs ended on day 16,807 with 6,469 residents. Run with `--days 6 --checkpoint <fresh-directory> --checkpoint-every 2 --checkpoint-slots 3 --compress-checkpoints --audit-checkpoints` after the year-700 resume argument. Reports are local under `.tools/archivecontrol` and `.tools/archivecandidate`.

| Measure | 0.11.86 | 0.11.87 |
| --- | ---: | ---: |
| Working set at audits, MiB | 3,237 / 4,095 / 4,741 | 500 / 703 / 508 |
| Managed memory at audits, MiB | 3,031 / 2,714 / 4,509 | 412 / 607 / 407 |
| Total allocated, bytes | 8,311,417,632 | 2,316,864,144 |
| Last verified checkpoint, seconds | 4.37 | 5.82 |
| Total measured seconds | 18.46 | 22.30 |

The highest of three working set samples fell 85%. These are audit samples, not process high-water marks. A second comparison against the file after streaming the reload increases verification time. This change affects the headless endurance runner. The player-facing campaign slot format and the interactive save path are unchanged.

## 0.11.86 · Year 700

The 0.11.82 runner continued day 15,601 through 16,801 on the original 20-nation branch. All 20 remained sovereign. Population grew from 6,448 to 6,463 with 4,312 births and 4,297 old-age deaths. All ten audits recorded full meals, at least 6.00 days of sampled reserves and no repeated nearby cargo. The seven historical wars remained unchanged and combined treasury balances reached 43.49 million gold. Household purchases and physical local inventories remain separate trials.

The 134,400 ticks took 699.28 seconds, median 3.384 ms and p95 11.242 ms over 26,880 samples. The runner reported 11,309 failed routes. At day 16,201 there were 194 pending replans with an oldest wait of 83 ticks. The other nine audits had zero pending. Sampled working sets ranged from 2,768 to 6,945 MiB. The campaign had 538,418 events, 66,789 biographies and 1,681 atlas frames. The 334,918,393-byte save compressed to 39,135,027 bytes. Clock precision remained 0.015625 s. Other checks ran concurrently. The 0.11.86 simulation separately matched daily reloads through day 16,807 with 6,469 residents.

## 0.11.85 · Walking to the local food store

Standard seed 42, five AI nations, diplomacy, fog, local stores, 120 days, checkpoints every four days. This reruns a failure from the five-seed matrix. The 0.11.84 control and the 0.11.85 candidate started with 25 residents and the same settings.

| Measure | Control | Corner routes |
| --- | ---: | ---: |
| Starvation deaths | 10 | 0 |
| Failed routes | 122 | 22 |
| Silver Sound residents on day 121 | 19 | 52 |
| Residents worldwide | 222 | 252 |
| Sampled median tick | 0.151 ms | 0.170 ms |
| Sampled p95 tick | 1.044 ms | 1.100 ms |

The control took 5.13 seconds and the candidate 5.22 seconds, with the endurance campaign running in the background. Populations and downstream decisions diverge, so these timings describe the two campaigns. The control's first six victims shared house 157. On day 61 its occupants had 2.12 health and 100 hunger. The nearby town hall had 816.3 food, but the grid could find no route from the door. The fixed simulation resumed that same day-61 save for 60 days, had no deaths and agreed with daily reloads at each boundary. A fresh run also had no starvation deaths on any of the five seeds 2, 19, 42, 58 and 2412. Five wars occurred across those runs. See local reports in `.tools/housecontrol`, `.tools/housefix`, `.tools/lane` and `.tools/lane-local`.

## 0.11.83 · Year 650 and maritime delivery

The 0.11.81 runner advanced the original national-inventory campaign from day 14,401 to 15,601. All 20 nations remained sovereign. The 5,912 births and 5,967 old-age deaths left 6,448 residents. All ten five-year samples had complete meal coverage, at least 2.58 food days, no continuous nearby load and no pending route delay. National treasuries together rose from 37.16 to 41.02 million gold. The seven recorded wars were unchanged. Treat the growing treasury as an open economy question. This world does not simulate consumer price inflation.

The 134,400 ticks took 683.61 s with median 3.287 ms and p95 10.989 ms from 26,880 samples. There were 8,801 failed routes. Checkpoint working sets ranged from 2,923 to 5,816 MiB. There were 499,013 events and 62,492 biographies. The 311,140,708-byte save compressed to 36,296,717 bytes. The seconds clock still resolved 0.015625 s. A separate six-day daily reload comparison with 0.11.83 reached day 15,607 with identical saves. These runs shared the computer with other tests and are unsuitable for attributing speed changes to a particular patch.

## 0.11.81 · Year 600 and a crowded warehouse approach

From year 550 to 600, seed 2412 continued on the 0.11.77 runner. The 20 sovereign nations grew from 6,482 to 6,503 residents through 5,398 births and 5,377 deaths from old age. Ten 120-day audits measured full meal coverage and a minimum sampled national reserve of 2.75 days. The combined treasury grew from 33.47 million at year 550 to 37.16 million at year 600. The newest war ended on day 94. This branch predates the new defensive diplomacy and uses pooled food. It does not exercise physical company supply or consumer price changes.

134,400 ticks took 743.17 s with median 3.614 ms and p95 12.062 ms across 26,880 samples. There were 10,387 failed route requests. Checkpoint working sets ranged from 2,663 to 4,770 MiB. Day 14,401 had 451,941 events, 56,525 biographies and 1,441 atlas frames. Its 284,211,706-byte save compressed to 33,134,593 bytes. The seconds clock had a resolution of 0.015625 s. More than 2.14 billion positive IDs remained. Continue to track memory and cash accumulation.

### Investigating a delayed food load

The day-14,281 audit found worker 62403 with the same 5.246138 food since day 14,161. The worker had moved 0.53 m between samples. Nine paths to nearby depots all shared the same first waypoint. In a replay from the second checkpoint, the prior code emptied the load on day 14,301. The updated worker reached a farmhouse on day 14,287. Restarting the new code at day 14,161 cleared the delivery that same day. The original day-14,401 slot showed an empty load and a recent rest. These replays were separate from the uninterrupted branch.

## 0.11.78 · Shorter searches and daily reviews

Three Release processes per build resumed Huge day 12,001 with 20 AI nations. Each ran 672 ticks through day 12,007 using `--days 6 --all-ticks --profile`. Trial one in each group wrote an audited compressed checkpoint. The baseline used 0.11.76. The interim build added a check for isolated destinations. The final build also spread cold settlement lookups over the last 24 ticks before review. The 0.11.77 ration changes are inactive in this national inventory world. A separate endurance campaign ran during the trials. Background load varies.

| Build | Median tick (ms) | p95 (ms) | p99 (ms) | Slowest day transition (ms) | Slowest civilian route (ms) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Baseline 1 | 3.67 | 16.95 | 69.04 | 173.67 | 102.45 |
| Baseline 2 | 3.48 | 18.29 | 66.08 | 191.88 | 108.97 |
| Baseline 3 | 3.77 | 19.69 | 70.21 | 185.12 | 110.10 |
| Final 1 | 3.83 | 18.48 | 53.40 | 135.48 | 6.01 |
| Final 2 | 3.86 | 19.49 | 55.66 | 147.42 | 6.88 |
| Final 3 | 3.66 | 17.71 | 52.70 | 126.59 | 6.21 |

The median worst day transition fell 26.8% and median p99 fell 22.7%. Median tick rose from 3.67 to 3.83 ms and p95 from 18.29 to 18.48 ms. This targets stalls, with some extra work between reviews. Starting immediately on load cost 245–272 ms in preparation across the run. Starting later used 90–107 ms across 19 ticks. The slowest settlement review fell from 94–100 ms to 34–42 ms. Four isolated searches ended early per run. All builds recorded 73 failed requests, and the baseline, interim and final checkpoints matched over 232,908,483 decompressed bytes. These are simulation timings. Native frame pacing still needs separate measurement.

### Year 550

The unmodified 0.11.76 runner continued from year 500 with 5,651 births and 5,666 old-age deaths in 1,200 days. All 20 nations remained sovereign. Day 13,201 had 6,482 residents. Ten audits had full meal coverage, no load stuck across the interval and a minimum sampled food reserve of 2.62 days. Aggregate treasury increased from 30.18 million at year 505 to 33.47 million at year 550. No new wars appeared in this interval. Investigate long-term surpluses and inactivity separately from starvation.

134,400 ticks took 755.89 s. The median was 3.683 ms and p95 was 12.260 ms across 26,880 samples. The runner reported 13,284 failed routes and checkpoint working sets from 2,009 to 3,479 MiB. The 258,314,385-byte save occupied 30,080,177 bytes compressed.

## 0.11.77 · Supplying an army at a distance

The administration suite now runs a controlled siege on seed 42 with three infantry 166 metres from their supply depot. The starting hall has 100 extra food for the trial, a reserve of 12 and a limit of two automatic carriers. The same 24 days on the earlier 0.11.76 supply code recorded at least one soldier with a meal shortage at ten daily checks. The new code recorded none, with 12 delivery ticks. A simultaneous reload with both carriers loaded finished in the same state. A separate low-stock branch made only one unit of food available. Two carriers collected one unit between them and no civilian reserve was spent.

This is a controlled supply test with passive infantry. Convoy raids and screening are tested separately. A moving front with a contested road can still suffer shortages.

## 0.11.76 · Ration access with local inventories

Five 180-day Standard Archipelago campaigns used seeds 2, 19, 42, 58 and 2412, three AI nations, diplomacy, reconnaissance, local stores, hostile starts, seasons, currency and communities. Prior to the change, seed 42 lost a scout, infantryman and archer to desertion on days 123 and 125. In the new fresh starts there were no starvation deaths or desertions. These new starts saw no battles. Changed troop movements affect later decisions, so the fresh starts alone cannot establish performance under fire.

Four daily reload comparisons resumed day 91 and ran to day 181. Seed 42 used the earlier release, and seeds 2, 58 and 2412 used saves from a development build that waited for visible queues before diverting guards. In seed 58 an old route failure blocked orders for a reachable farmhouse. In 2412 a scout counted as arrived just outside pickup range. All six previously affected guards in these three saves finished in service with food. The fourth replay, seed 2, recorded 34 battles and 35 combat deaths. None of the four recorded desertion or starvation.

## Year 500 · First compressed endurance interval

The year 450 save continued on the 0.11.72 Release runner through day 12,001. The ten new 120-day audits had full meal coverage and no carrier retained an unchanged load for a full interval. The lowest sampled reserve was 2.85 days. Across 1,200 days, 4,333 births and 4,300 old-age deaths took the population from 6,464 to 6,497. All 20 nations remained sovereign. No other cause of death was recorded in this branch.

The 134,400 ticks took 1,024.56 s, median 3.860 ms and p95 13.677 ms over 26,880 samples. There were 15,676 failed route requests. Checkpoint working sets ranged from 1,880 to 3,935 MiB. The last 232,834,313-byte save used 27,110,353 bytes on disk. The 0.11.75 and 0.11.76 runners each loaded the compressed slot and matched their daily reload branches for six days through 12,007. The second test finished with 6,499 residents. The 500-year run uses national inventories. See the separate local inventory trials for physical deliveries, hostile starts, seasons and currencies.

## 0.11.75 · Planning at year 450

Release, Huge Classic Island, 20 AI nations, national stores and diplomacy. All six processes resumed the same day 10,801 and measured all 896 ticks to day 10,809 with `--days 8 --all-ticks --profile`. Each process started with cold caches. The first process of each set also wrote an audited compressed slot at the end. The baseline used 0.11.74 decisions plus the new decision timers. Another long campaign ran concurrently, so absolute speeds include background load.

| Build | Total across 28 strategy passes (ms) | Slowest strategy pass (ms) | Median tick (ms) | p95 tick (ms) | p99 tick (ms) | Worst day boundary (ms) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Before 1 | 2,148.48 | 216.82 | 4.630 | 22.421 | 121.409 | 274.898 |
| Before 2 | 1,937.18 | 189.91 | 3.967 | 19.607 | 110.169 | 237.649 |
| Before 3 | 1,946.89 | 227.74 | 3.900 | 18.341 | 93.380 | 223.186 |
| After 1 | 276.31 | 34.95 | 3.682 | 15.874 | 55.568 | 238.013 |
| After 2 | 281.18 | 34.48 | 3.649 | 15.792 | 57.548 | 238.123 |
| After 3 | 268.01 | 33.12 | 3.512 | 16.080 | 54.495 | 251.736 |

Median total planning time dropped 85.8%. Its measured components include housing (587.39 to 79.89 ms), monuments (456.91 to 6.03 ms) and research and logistics (554.40 to 21.18 ms). These are nested in Strategy. The overall median p95 tick fell from 19.607 to 15.874 ms. Day-boundary spikes persist. Decompressed day 10,809 saves from the original, instrumented baseline and new planner matched across all 210,231,560 bytes. All ended with 6,460 residents.

## 0.11.73 · National overview and year 450

Godot 4.4.1 Debug, 1280×720, seed 42, local inventories. The synthetic `--render-check --overview-check` fixture adds 4,000 soldiers to 500 companies, one under a day of food in each, two companies sharing each name. Five timed opens follow a warm open. Paging includes 20 successive Next presses and input lookup. Measurements cover synchronous UI work and exclude subsequent rendering. The long campaign ran concurrently.

| Build | Open samples (ms) | Median open (ms) | 20 page turns (ms) | Unread after one acknowledgement |
| --- | --- | ---: | ---: | ---: |
| Before | 90.91, 89.01, 87.51, 78.65, 74.85 | 87.51 | 216.43 | 498 |
| Updated | 23.74, 22.71, 25.60, 22.51, 26.17 | 23.74 | 68.66 | 499 |

The original Huge campaign continued on the field-rations build from year 400 through 450. All ten 120-day intervals had full meal coverage. No cargo remained unchanged across an entire interval. Minimum sampled reserve was 3.36 days. There were 4,505 births and 4,514 old-age deaths. The 134,400 ticks ran in 1,052.53 seconds, median 3.996 ms and p95 13.893 ms from 26,880 samples. Checkpoint working sets ranged from 2,376 to 4,203 MiB. There were 14,384 failed route requests. The final uncompressed save was 209,999,639 bytes. The separate day 10,801 to 10,807 comparison using the updated runner matched daily reloads.

## 0.11.72 · Rotating checkpoint storage

One matched pair resumed year 400 with the original settings and wrote day 9,602 with two rotating slots and full auditing. The 0.11.71 runner wrote 186,021,045 bytes in 4,118 ms. The new runner wrote 21,525,756 bytes in 3,696 ms using `--compress-checkpoints`. A separate streaming comparison matched all 186,021,045 decoded bytes. This is an 88.43% disk saving. The wall times include serialisation, disk writes, reload and audit. They are individual observations with a long simulation running concurrently. More trials would be needed to establish a speed or memory change.

## 0.11.70 · Year 400

The year 360 national-inventory campaign continued for 960 days on the 0.11.68 runner. All eight 120-day intervals retained full meal coverage. No load remained unchanged for a complete interval. Minimum sampled food reserve was 3.41 days. There were 5,152 births and 5,156 deaths, all attributed to old age. The final population was 6,473 across 20 sovereign nations. A separate run with the new field logistics and junction changes matched uninterrupted play and daily reloads from days 9,601 to 9,607.

| Years | Ticks | Seconds | Median / p95 tick (ms) | Failed route requests | Checkpoint working set (MiB) | Ending save bytes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 360–400 | 107,520 | 810.15 | 3.794 / 13.214 | 11,151 | 1,893–4,261 | 186,004,486 |

Timings include concurrent development activity. The percentiles sample every fifth tick. Archive size grew by 22,062,992 bytes in this interval. Monitor resident memory separately from the archived save and compare under matched conditions before drawing speed conclusions.

## 0.11.69 · Year 360

Same original Huge seed 2412 campaign and settings as year 300 below. Five consecutive runs covering day 6,025 to day 8,641 recorded 11,962 births and 11,995 old-age deaths, ending at 6,477 residents. All 29 audit intervals had full daily meal coverage across all 2,616 new days. No worker carried an unchanged load for an entire audit interval. Shorter delays are possible. The lowest sampled food reserve in the last ten years was 1.83 days.

| Simulation build | Years | Ticks | Seconds | Median / p95 tick (ms) | Failed route requests | Checkpoint working set (MiB) | Ending save bytes |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.11.65 | 325–350 | 67,200 | 568.51 | 3.991 / 14.861 | 6,398 | 2,110–3,367 | 159,251,116 |
| 0.11.67 | 350–360 | 26,880 | 210.09 | 3.815 / 14.170 | 3,433 | 2,165–2,715 | 163,941,494 |

Both runs shared hardware with builds and other tests. Intervals and simulated circumstances differ. Use the matched profiles below to assess the optimisation. At year 360 the archive held 247,434 events, 31,512 biographies and 865 atlas frames. Save size increased by 55,193,235 bytes since year 251. Continue tracking archive growth, peak memory and route retries. The year 360 snapshot and its two immediate fallbacks are on the local machine only.

## 0.11.67 · Choosing between overlapping towns

Matched Release profiles used the year 325 save, seed 2412 and all 1,120 ticks over ten days. Each build ran three times. The first run of each wrote the final checkpoint. The next two only profiled. The identical day 7,811 saves were compared byte for byte. Measurements include first-use costs and other development activity. They describe headless simulation, not frame rate.

| Metric | Before | With reuse |
| --- | ---: | ---: |
| Settlement route searches per run | 28,630 | 2,863 |
| Previously computed costs used per run | 0 | 25,767 |
| Median total settlement review, ms | 619.38 | 238.15 |
| Median of slowest settlement review, ms | 106.96 | 114.94 |
| Median of slowest day boundary, ms | 272.7 | 247.3 |
| Median total run, seconds | 11.04 | 9.75 |

The first review still has to populate the cache. The worst individual settlement review regressed despite the lower total. Use `--profile --all-ticks --days 10` with the day 7,801 directory to reproduce. Inspect `performance.catchmentHits` and `performance.routeSources.RefreshSettlementLinks`. Review the strategy pass separately. The pre-change first run spent 2,756 ms there across 35 calls.

## 0.11.65 · Year 325 and the gate assault

Year 300 to 325 used 0.11.64. The same 20 nations reached day 7,801 with 6,455 residents. Across 600 days the run recorded 3,045 births, 3,082 old-age deaths, full meal coverage and a minimum 2.55 days of reserve. Six audits found no continuous loads. There were 5,619 failed route requests. The 67,200 ticks took 524.04 seconds under development load. The sampled median was 3.721 ms with p95 of 13.425 ms. The working set ranged from 2,061 to 2,338 MiB at the checkpoints. The final save took 148,142,399 bytes.

Separate controlled assault on seed 42 in both local and national inventory modes. At tick 48 a guarded ram had breached the linked closed gate using four supported blows. Ordinary infantry faced 209 gate health at that tick. An unsupported carrier preserved all twelve charges. The two supported runs matched their own mid-assault reloads. These are gameplay checks, independent of the endurance results.

## 0.11.64 · Year 300 and autonomous island campaigns

Continued the same seed 2412 campaign. Each of the 14 audit intervals recorded full daily meal coverage for all nations. No carrier held the same load across an entire interval. All recorded deaths were from old age. Timings include shared-machine contention and exclude the Windows renderer.

| Simulation build | Elapsed years | Ticks | Seconds | Median / p95 tick (ms) | Births / deaths | End population | Save bytes |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.11.62 | 251–275 | 64,512 | 502.19 | 3.788 / 13.287 | 4,182 / 4,194 | 6,498 | 124,257,930 |
| 0.11.63 | 275–300 | 67,200 | 511.63 | 3.685 / 13.495 | 1,573 / 1,579 | 6,492 | 133,919,968 |

The second leg logged 5,299 failed route requests. Checkpoint working sets ranged from 1,583 to 1,890 MiB. Save growth remains material. In 0.11.64 a second simulation with daily reloads matched six uninterrupted days from day 7,201.

A separate Archipelago series used three AI nations on Standard, diplomacy, reconnaissance and seeds 2, 19, 42, 58 and 2412. At 100 days with local stores, the previous release had no overseas towns and the new build had four. At 165 days, seven towns held 54 residents with local stores and nine held 61 with national inventories. Local seed 58 founded none. All ten runs finished without starvation. An earlier run lost a flag bearer on day 144 of seed 2. Replaying days 111–146 with the entrance fix and daily reload checks kept her alive. Use `--island-replay` for the separate uninterrupted and restored seed 42 checks, including a crew loss branch.

## 0.11.62 · 251 elapsed years on Huge

Seed 2412, 20 AI nations and a 24-day year. The campaign began from five people per nation and crosses multiple game revisions. The long leg used 0.11.57. The next six days used the 0.11.61 game with daily reload comparisons. The last 18 days were repeated with 0.11.62 diagnostics. There was no synthetic crowd. Diplomacy and national inventories were enabled. This was a headless endurance test, with other development jobs sharing the machine. Use the isolated Windows trials below for frame performance.

| Elapsed years | Day | Population | Save bytes | Evidence |
| ---: | ---: | ---: | ---: | --- |
| 202 | 4,849 | 6,468 | 91,989,925 | Verified starting checkpoint |
| 250 | 6,001 | 6,514 | 107,588,966 | 12 successful reload checks over 1,152 days |
| 251 | 6,025 | 6,510 | 108,748,259 | 603 atlas dates, 151,485 events, 19,517 archived citizens |

All 20 nations were sovereign at day 6,025. The last 49 years saw 3,571 births and 3,529 deaths, all attributed to old age. The 206 retained daily observations on the 48-year leg showed full meal coverage and a minimum reserve of 3.87 days. Some days were omitted by the sampling interval. All 24 daily observations in the final year showed full coverage. Local stores, prices, seasons and fog require separate runs.

The 48-year leg reported 10,412 failed route requests and no outstanding replans at its checkpoints. Working set at checkpoints increased from 1,229 MiB to 2,394 MiB with a high of 2,406 MiB. At day 6,001 treasury balances ranged from 213,271 to 1,378,569 gold. Only three structures were completed during that leg. These results warrant investigation of memory growth, wealth accumulation and late-game stagnation. They do not establish a 1,000-year capacity.

The same day 6,007 file produced identical saves on days 6,013, 6,019 and 6,025 with both versions of the runner. Four apparent repeats of identical loads at identical positions disappeared after checking continuity each tick. The revised audit still flagged two nearby loads in separate periods without rest. Both carriers later unloaded. All three revised reports covered six daily meal reviews each. Local evidence is in `.tools/quarter-world/years.json`, `.tools/restoration/{mature,follow}.json` and `.tools/carrier-watch/follow.json`.

## 0.11.55 · Verified native 1080p

Windows Release, Ultra, seed 2412 day 1,146, AMD Radeon RX 5700 XT, i7-12700KF, Compatibility renderer. The combined camera path, unit selection, 4× simulation and daily saves ran for 20 measured seconds after three seconds of warm-up. The six runs took place in sequence without competing builds or campaign tests. Each trial rendered 5,074–5,103 simulated residents with normal culling. All six finished with zero pending ticks, 637–639 ticks advanced. Reading an image after measurement confirmed the actual frame dimensions and 1.0 render scale.

| Three trials per setting | FPS (range) | Speed | Frame p50 / p95 / p99 / worst, ms | Tick p50 / p95 / p99 / worst, ms |
| --- | ---: | ---: | ---: | ---: |
| 1280 × 720 borderless window | 78.57 (76.42 to 85.77) | 3.980× | 9.99 / 25.64 / 74.33 / 216.66 | 3.08 / 12.48 / 49.88 / 118.28 |
| 1920 × 1080 exclusive | 81.72 (78.78 to 84.40) | 3.986× | 9.47 / 26.41 / 73.15 / 196.93 | 3.07 / 12.34 / 48.57 / 109.72 |

Table entries are medians of the three trial statistics. The single slowest frames were 221.72 and 217.81 ms respectively. Capture medians were 26.4 and 30.1 ms. Working sets were 1,298 and 1,343 MiB. Both sizes peaked at 1,493 queued routes and 58 ticks of age. At 720p the median FPS fell from 85.04 to 78.57 and the p95 frame rose from 20.51 to 25.64 ms versus 0.11.48. Display modes differ, so the FPS difference between the two new settings cannot be attributed to resolution. Earlier 1061-height comparisons are kept below. There is no exact pre-update 1080p baseline. These measurements establish average throughput over a short run. They still show interruptions beyond the 16.67 ms frame budget.

Reproduce in the exported Windows build with `-- --frame-benchmark --benchmark-exclusive --benchmark-save=<absolute-path> --benchmark-camera-path --benchmark-selection --benchmark-continuous --benchmark-mode=combined --speed=4 --seconds=20 --output=<absolute-path>`. For 720p omit the exclusive flag and add `--borderless --resolution 1280x720` before the separator. Local results are in `.tools/native-test/mature-*.json`.

## 0.11.48 · Windows follow-up

The same save and Windows procedure as 0.11.42 below, 5,074–5,101 residents, three trials per resolution, 638–639 ticks per measured run. Reports under `.tools/atlas-dates/mature-*.json`. Every run finished with zero pending ticks. The median of trial averages is shown alongside the full range.

| Actual window | FPS (range) | Speed | Frame p50 / p95 / p99 / worst, ms | Tick p50 / p95 / p99 / worst, ms |
| --- | ---: | ---: | ---: | ---: |
| 1280 × 720 | 85.04 (84.34 to 85.46) | 3.993× | 10.35 / 20.51 / 60.53 / 175.23 | 2.80 / 10.98 / 46.25 / 101.01 |
| 1920 × 1061 | 79.34 (78.26 to 79.60) | 3.987× | 11.40 / 21.28 / 61.24 / 182.37 | 2.71 / 10.73 / 41.59 / 101.28 |

Windows constrained the nominal 1080 height again. Median save capture took 24.4 and 26.7 ms respectively. Working sets were 1,332 and 1,343 MiB. Each resolution peaked at 1,456 pending routes and a 59-tick oldest request by median of trials. Long frames remain visible despite the improvement over the 0.11.41 comparison. These short trials cover a moving camera on the established save. They do not establish performance for every world or population.

## 0.11.42 · Traffic and terrain

Matched Release simulation runs against `b08a9e7`, local reports `.tools/{briar,step-grid}/base-*.json`. One warm-up day followed by every-tick profiling. The established seed 2412 Huge day 1,146 campaign ran for five measured days (560 ticks). Each synthetic population used the same seed, Huge, 20 AI nations and one measured day (112 ticks). One run per case. All nine daily JSON checkpoints matched their counterparts byte for byte by SHA-256. Each 50,000-person run ended with 50,004 residents.

| Population at setup | Median tick before → after, ms | p95 before → after, ms | Mean movement time before → after, ms |
| --- | ---: | ---: | ---: |
| Established campaign | 8.37 → 3.58 | 15.85 → 20.32 | 4.60 → 1.78 |
| 500 | 0.392 → 0.194 | 2.38 → 1.62 | 0.26 → 0.11 |
| 5,000 | 7.28 → 3.12 | 11.60 → 6.57 | 6.86 → 2.62 |
| 10,000 | 21.76 → 6.85 | 32.36 → 16.95 | 21.40 → 6.71 |
| 50,000 | 175.16 → 57.34 | 209.40 → 81.66 | 172.80 → 55.61 |

The synthetic cases crowd starting towns, favouring the terrain shortcut. The 50k simulation alone took 7.07 seconds for 112 ticks, down from 20.19. The established campaign's p95 increased in this sample despite faster median movement. These short tests don't establish long-run frame pacing.

Reproduce with `--campaign --all-ai --size Huge --nations 20 --seed 2412 --stress-citizens 50000 --warmup-days 1 --days 1 --profile --all-ticks --checkpoint <folder> --checkpoint-every 1 --output <report.json>` in the Release simulation runner. For the established case substitute `--resume <save> --days 5` for the world and population arguments and measured day count.

### Matched Windows comparison

Same seed 2412 save, Ultra, AMD Radeon RX 5700 XT, i7-12700KF, Compatibility renderer, combined camera path, selection, 4×, daily saves, three seconds of warm-up and 20 measured seconds. Three runs per size per version. No concurrent builds or benchmarks. Each figure is the median of the three trial statistics. Windows again capped 1080 at 1061. The population ranged from 5,074 to 5,105, with no pending simulation ticks at the end.

| Release and actual window | FPS (range) | Speed | Frame p50 / p95 / p99 / worst, ms | Tick p50 / p95 / p99 / worst, ms |
| --- | ---: | ---: | ---: | ---: |
| 0.11.41 · 1280 × 720 | 60.70 (59.72 to 62.11) | 3.986× | 14.20 / 28.48 / 87.44 / 206.68 | 8.15 / 16.29 / 66.12 / 125.59 |
| 0.11.42 · 1280 × 720 | 82.61 (82.35 to 83.61) | 3.992× | 10.55 / 21.09 / 60.33 / 174.94 | 3.36 / 10.66 / 44.46 / 97.38 |
| 0.11.41 · 1920 × 1061 | 58.15 (55.07 to 61.67) | 3.986× | 15.35 / 29.60 / 89.62 / 196.12 | 7.90 / 15.82 / 64.09 / 116.90 |
| 0.11.42 · 1920 × 1061 | 76.56 (76.11 to 77.35) | 3.985× | 11.56 / 21.83 / 62.26 / 194.89 | 3.30 / 11.02 / 45.09 / 109.58 |

| Release and actual window | Save capture p50 / worst, ms | Encode / verify / disk p50, ms | Allocated MiB | Final working set MiB | Peak requests / oldest wait in ticks |
| --- | ---: | ---: | ---: | ---: | ---: |
| 0.11.41 · 1280 × 720 | 21.5 / 49.8 | 275.6 / 27.4 / 475.6 | 1630.1 | 1240.7 | 1394 / 74 |
| 0.11.42 · 1280 × 720 | 24.7 / 44.6 | 278.1 / 26.5 / 678.6 | 1633.1 | 1337.3 | 1394 / 74 |
| 0.11.41 · 1920 × 1061 | 24.1 / 50.6 | 271.1 / 26.6 / 424.0 | 1630.0 | 1316.5 | 1394 / 74 |
| 0.11.42 · 1920 × 1061 | 28.1 / 52.9 | 270.3 / 26.4 / 547.3 | 1632.7 | 1342.6 | 1394 / 74 |

Logs for 0.11.41 showed a selection error after demobilisation. The traffic changes alone with the old panel still produced those errors and reached 80.24 and 75.63 FPS. All six final 0.11.42 runs completed with clean logs. Timing the entire patch includes the corrected HUD. The save capture is synchronous. Encoding, verification and disk figures describe the background job. High frame times around day changes remain an issue. Reports are in `.tools/{briar,step-grid,traffic-release}/mature-*.json`.

Single ten-second Windows checks using the stationary capital command below at 1920 × 1061. High at 10,000 reached 81.99 FPS, 1.987×, 566 visible, 18.49 ms p95 frames, 12.12 ms p95 ticks and 393 MiB. Strategic spectator at 50,000 reached 45.50 FPS, 0.985×, 2,972 visible, 75.10 ms p95 frames, 80.72 ms p95 ticks and 429 MiB. Both ended without tick debt. The latter had a 192.77 ms worst tick. These short synthetic runs establish neither sustained performance nor natural growth to this scale. See `.tools/traffic-release/travel-*.json`.

## 0.11.25 · Living World repeat

Windows Release at `82ac541`, same i7-12700KF, Radeon RX 5700 XT, Godot 4.4.1 Compatibility, .NET 8 and disposable seed 2412 day 1,146 input as the comparison below. Three runs per size with Ultra, continuous camera path, selection, combined rendering and simulation, daily autosaves, 3 seconds of warm-up and 20 seconds measured. No concurrent builds or other benchmarks. World progression now differs by design. Population ranged from 5,074 to 5,104. Local reports are `.tools/bays-d46d290/mature82-*.json`.

| Actual window | Frames per trial | FPS median (range) | Achieved | Frame p50 / p95 / p99 / worst, ms | Tick p50 / p95 / p99 / worst, ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1280 × 720 | 1428–1443 | 71.95 (71.39–72.11) | 3.987× | 10.91 / 25.47 / 76.77 / 206.35 | 7.55 / 15.11 / 57.53 / 127.27 |
| 1920 × 1061 | 1343–1353 | 67.45 (67.12–67.63) | 3.986× | 11.75 / 26.15 / 77.55 / 207.10 | 7.60 / 15.33 / 53.90 / 124.92 |

Each timing is the median of the three trial statistics, including the worst-frame column. Each trial finished with no pending ticks and measured 638–639 ticks. The larger window improved from 52.35 FPS at `156d437` and fell from 74.00 after the earlier batching pass. Day-boundary and save spikes remain visible. Windows again limited the requested height of 1080 to 1061. A separate five-day unrendered replay after one warm-up day measured 560 ticks, median 7.68 ms, p95 13.74 ms. The 1280×720 Windows housing and preset comparison passed for both inventory modes.

## 0.11.15 · Continuous mature campaign

Reference `156d437` and the candidate with map batching and route admission ran on the same Windows desktop, i7-12700KF, Radeon RX 5700 XT, .NET 8.0.15 and Godot 4.4.1 Compatibility. Each Windows Release run started from a disposable copy of day 1,146, seed 2412, Huge, 20 nations. This world has diplomacy enabled, pooled stores and 5,074–5,085 citizens in the measured interval. Ultra, requested 4×, three seconds of warm-up, 20 seconds of continuous camera playback, daily saves, one soldier selected during the battle visit. The later overview pagination and test controls were added after these measurements and are closed during this path.

Each row gives the median of each statistic across three runs. FPS includes the range. Windows limited the borderless 1920 × 1080 request to 1920 × 1061. The results clear 60 FPS at the tested sizes. True 1080p, device-to-display latency and GPU duration remain unverified. All times below are milliseconds unless specified. Every run finished with zero pending simulation ticks and zero peak stale routes on this mature workload.

| Window | FPS (range) | Speed | Frame p50 | p95 | p99 | Worst | Presentation p95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Before · 1280 × 720 | 54.40 (53.37–54.63) | 3.994 | 16.27 | 43.28 | 71.44 | 178.50 | 4.06 |
| Before · 1920 × 1061 | 52.35 (52.27–52.43) | 3.992 | 16.79 | 44.54 | 70.37 | 179.27 | 3.91 |
| After · 1280 × 720 | 79.05 (78.98–79.59) | 3.993 | 10.54 | 22.71 | 64.87 | 186.86 | 3.80 |
| After · 1920 × 1061 | 74.00 (73.42–74.93) | 3.991 | 11.27 | 23.84 | 66.88 | 195.07 | 4.01 |

| Window | Tick p50 | p95 | p99 | Worst | Peak draws | Peak visible | Upload MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Before · 1280 × 720 | 6.83 | 13.24 | 48.05 | 107.37 | 11856 | 2350 | 734.1 |
| Before · 1920 × 1061 | 6.79 | 13.64 | 47.81 | 102.86 | 12057 | 2377 | 717.9 |
| After · 1280 × 720 | 6.09 | 12.17 | 46.88 | 109.49 | 2278 | 2353 | 949.6 |
| After · 1920 × 1061 | 5.95 | 12.27 | 49.40 | 104.66 | 2318 | 2379 | 891.0 |

| Window | Allocated MiB | End working set MiB | Last save capture | Last background write |
| --- | ---: | ---: | ---: | ---: |
| Before · 1280 × 720 | 5799.7 | 2120.8 | 16.33 | 1700.79 |
| Before · 1920 × 1061 | 5799.8 | 2132.0 | 22.27 | 1802.59 |
| After · 1280 × 720 | 1590.4 | 1331.6 | 18.53 | 570.06 |
| After · 1920 × 1061 | 1589.9 | 1338.6 | 24.16 | 618.26 |

The background write includes JSON encoding, validation of the previous primary and durable disk replacement. Capture includes the thumbnail and the detached simulation copy. The reference recorded only the last write and capture per run. The new runner also collects distributions. The following are medians of per-run percentiles over the new samples.

| Window | Capture p50 | Capture p95 | Encoding p50 | Check p50 | Disk p50 | Minimap draw p95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| After · 1280 × 720 | 19.53 | 43.48 | 264.81 | 25.90 | 391.04 | 1.18 |
| After · 1920 × 1061 | 24.16 | 46.61 | 279.46 | 26.35 | 418.82 | 1.20 |

The pilot before replacing individual minimap circles reached 53.6 FPS and 5,038 peak draws in one 1920 × 1061 run. The final version draws a transparent layer over the terrain and a separate camera outline. Up to 787 buildings used distant batches. Total citizen uploads rose with the frame count. Mid-frame capture and the slowest frames still exceed 16.67 ms. At the larger size the typical worst frame **increased** from 179 to 195 ms. Watch autosave capture and day transitions before promising smooth 60 FPS.

### Simulation and queue checks

A separate Release run warmed up one day and measured 560 ticks over five days, from 5,076 to 5,085 people. Both builds made 10,992 route requests with eight failures. All 31,721,593 bytes in the day 1,152 JSON checkpoint matched. The synchronous test-runner checkpoint and the game's background slot write have different formats.

| Build | Tick p50 | p95 | p99 | Worst day | Headless speed | Allocated MiB | Working set MiB | Checkpoint ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Before | 6.54 | 11.66 | 48.24 | 85.68 | 14.15× | 391.47 | 299.05 | 267.87 |
| After | 5.73 | 11.34 | 48.01 | 96.01 | 15.33× | 339.21 | 300.06 | 274.17 |

Synthetic opening runs used two warm-up days followed by 1,120 measured ticks. Single trials are indicative. The intermediate version with spatial and daily indexes and the old admission policy matched every reference checkpoint byte for byte. Oldest wait compares this instrumented intermediate build with the new scheduler because the earlier runner did not report that metric. Stale routes can advance along legal segments during their wait.

| Start | Tick p50 before → after | p95 | Speed | Peak queue | End queue | Oldest wait in ticks |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 150 | 0.34 → 0.33 | 1.19 → 1.22 | 179.40× → 174.85× | 55 → 49 | 0 → 0 | 8 → 7 |
| 500 | 1.96 → 2.01 | 4.24 → 4.23 | 45.92× → 45.36× | 321 → 287 | 0 → 7 | 42 → 20 |
| 1,000 | 2.10 → 2.00 | 4.21 → 4.52 | 43.52× → 44.17× | 365 → 422 | 307 → 12 | 53 → 26 |
| 5,000 | 5.72 → 3.99 | 8.52 → 6.80 | 19.89× → 26.45× | 3,177 → 3,177 | 1,258 → 1,472 | 966 → 257 |

**Intentional change.** During contention the oldest eligible request now wins a place in the twelve-route budget, with up to one simulation second of priority for manual work and deliveries. This changes travel and construction timing. Two isolated Release assemblies ran the same starting scenarios. In ascending population order the first saved-state differences were ticks 770, 291, 303 and 379. Excluding the new optional RouteDeferredAt field, the first differences in routing were at 771, 291, 303 and 499. The 5,000-person run had 41 failed searches versus 29 previously. Daily reload verification in the new build passed all ten measured days. A scheduled request still checks the next segment for obstacles.

Two 20-nation, 1,344-tick soaks each ended at 515 citizens with two completed player houses. The normal case carried 134.3 freight, observed 44 ration delivery ticks, 261 peak replans, oldest 23 ticks, 23 peak vacancies and 153 MiB peak daily managed sample. The treaty transfer case carried 40 freight with 38 delivery ticks, 278 peak replans, oldest 23 ticks, 25 peak vacancies and 187 MiB. Both verified daily continuation across rotating slots.

### Population scaling and separate workloads

Single Windows Release samples from `765096e`, requested 1920 × 1080 and measured 1920 × 1061. Each synthetic opening has a stationary camera at the first capital, twenty AI nations and three seconds of warm-up followed by ten measured seconds. This is a short throughput check. The populations start concentrated near their town halls. Use `--frame-benchmark --citizens=10000 --benchmark-preset=2 --speed=2 --seconds=10 --benchmark-input` with the values below. Preset 2 is High and 4 is Strategic spectator. MiB is process working set at the end.

| Start | Preset | Simulated range | Peak visible | FPS | p95 ms | Speed requested → achieved | MiB |
| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 500 | High | 504–586 | 34 | 128.68 | 9.73 | 10 → 9.99 | 403 |
| 1,000 | High | 1,004–1,086 | 61 | 118.53 | 10.38 | 10 → 9.99 | 404 |
| 5,000 | High | 5,000–5,022 | 292 | 86.13 | 16.96 | 4 → 4.00 | 378 |
| 10,000 | High | 10,000 | 573 | 65.10 | 30.27 | 2 → 2.00 | 382 |
| 25,000 | High | 25,000 | 1,479 | 32.11 | 73.44 | 1 → 0.99 | 394 |
| 50,000 | Strategic | 50,000 | 2,970 | 6.74 | 252.15 | 1 → 0.88 | 410 |
| 500 | Strategic | 525–635 | 44 | 159.39 | 9.67 | 20 → 19.97 | 469 |
| 500 | Strategic | 528–635 | 47 | 46.57 | 43.63 | 50 → 39.40 | 466 |

The largest sample measured 8.30 seconds of movement over 71 ticks, a median tick of 118 ms and a 249.86 ms p99. Sustained 50,000-citizen play at 1× and 50× spectator speed remain unverified. The external test script would stop before the next size if any run exceeded 3,200 MiB working set, a 150 ms median tick or a four-second worst frame.

At 1280 × 720 with the mature checkpoint, Ultra, stationary camera, 4× request, `--seconds=10 --benchmark-input` and no scripted camera path, `--benchmark-mode=render-only` reported 104.4 FPS at pause. Simulation-only recorded 3.99× with an 11.70 ms p95 tick and no world presentation. Combined reached 69.9 FPS at 4.00× with 21.58 ms p95 frames. The final synthetic battle rerun reached 53.0 FPS, 0.96× and 18.91 ms p95 callback-to-update with the same 480 strikes. None of these single trials is a matched speedup estimate.

### Navigation comparison

Run the Release checks with `--route-study`. For 240 arrivals around a town hall, the median grid run took 53.90 ms, the shared anchor search 53.14 ms, the sector prototype 13.71 ms and the flow prototype 29.93 ms. Flow changed 236 paths. The other three agreed on this fixture. Sector routing restricts the search region, which could exclude cheaper approaches on other maps. Only the exact anchor reuse ships. Edited footprints also passed comparison with a cold search after construction and removal.

The five checkpoint replays before and after enabling corridor reuse produced identical final saves. The mature replay reused 2,978 of 10,992 requests. Synthetic populations of 150, 500, 1,000 and 5,000 reused 195, 1,445, 1,168 and 673 corridors respectively. The 560 measured ticks of the mature replay took 4.51 seconds end to end with a 5.74 ms median and 10.46 ms p95. This measures cache use and correctness. The timings alone cannot isolate a speedup from the cache.

### Windows rerun at f26eba5

Same mature save, continuous camera, selection, 4× and Ultra. Medians across three 20-second trials per size. Compare the original baseline and this version below. The final campaign at day 1,152 again matched byte for byte. The slowest frame still exceeded 180 ms.

| Size | FPS before → after | Final FPS range | Speed | p95 frame ms before → after | Final p99 / worst ms | Peak draws before → after | Working set MiB before → after |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1280 × 720 | 54.40 → 78.99 | 77.87–79.81 | 3.986× | 43.28 → 23.01 | 64.16 / 185.98 | 11,856 → 2,281 | 2,121 → 1,333 |
| 1920 × 1061 | 52.35 → 73.54 | 73.49–73.92 | 3.992× | 44.54 → 23.83 | 67.15 / 181.23 | 12,057 → 2,312 | 2,132 → 1,338 |

### Isolated simulation experiment

`dotnet $dll --isolation-check $inputSave` runs a serial simulation and a separate experimental simulation after two warm-up days. It checks two timestamped tax commands, 224 frames of immutable citizen data and the final saved state. The experiment uses at most two queued frames and a two-worker read-only count merged in a fixed order. Three runs matched exactly. Serial times were 1,788, 1,834 and 1,815 ms. Isolated times were 1,778, 1,764 and 1,742 ms. A 2.8% median difference in this small presentation workload does not demonstrate lower input latency in Godot. The live game retains a single simulation owner. Only detached autosave data crosses to the writer.

### How to reproduce

Use the same disposable input for both executables. The measured files are in `.tools/command-156d437` on the test machine. Replace the paths for another workstation. Run the first command three times for each requested size and build with distinct output files. The synthetic scale command uses Standard and three nations for 150, then Huge and twenty for 500, 1000 and 5000. Run the comparison separately to avoid double simulation in the timing samples.

```powershell
& $exe --borderless --resolution 1920x1080 -- --frame-benchmark "--benchmark-save=$inputSave" --benchmark-camera-path --benchmark-selection --benchmark-continuous --benchmark-mode=combined --speed=4 --seconds=20 "--output=$report"
dotnet $dll --campaign --resume $inputSave --warmup-days 1 --days 5 --profile --all-ticks --checkpoint $checkpoint --output $report
dotnet $dll --campaign --all-ai --seed 2412 --size Huge --nations 20 --stress-citizens 5000 --warmup-days 2 --days 10 --profile --all-ticks --checkpoint $checkpoint --output $report
dotnet $dll --campaign --all-ai --seed 2412 --size Huge --nations 20 --stress-citizens 5000 --warmup-days 2 --days 10 --compare --output $report
dotnet $dll --administration-soak
dotnet $dll --administration-soak --transfer
& $exe --resolution 1280x720 -- --frame-benchmark --benchmark-battle --benchmark-input --benchmark-selection --citizens=5000 --speed=1 --seconds=7 "--output=$report"
```

The separate pre-minimap battle trial at 1280 × 720 had 400 troops in 20 companies, 200 selected and 480 strike events. It reached 50.3 FPS and 0.96×. The 36 injected pointer events took 27.46 ms at p95 from input callback to game update. These probes measure software scheduling only.

## 0.11.11 combat and administration

The before build is `39f4975` (0.11.10). Both Windows releases ran with Godot 4.4.1 .NET Compatibility on the same Radeon RX 5700 XT desktop. Each run loaded the same disposable day 1,146 Huge campaign, seed 2412, with 20 computer nations and about 5,074 people. The scripted combined path uses Ultra, 4× requested, daily autosaves, a three-second warm-up and 20 measured seconds. It zooms, pans, visits the capital and opens Housing. Selection is off. This is a mature campaign test, separate from the staged combat scene. Each rendered result uses the median of three runs per build and size, with FPS ranges. Times are milliseconds. Windows constrained the requested 1920 × 1080 window to 1920 × 1061.

| Rendered size | Version | FPS (range) | Speed | Frame p95 | Frame p99 | Worst frame | Tick p95 | Presentation p95 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1280 × 720 | Before | 44.52 (43.80–47.19) | 3.48× | 53.08 | 80.73 | 187.91 | 16.88 | 7.80 |
| 1280 × 720 | After | 54.99 (52.35–57.54) | 3.50× | 44.33 | 72.00 | 179.30 | 13.53 | 3.85 |
| 1920 × 1061 | Before | 46.54 (45.54–47.65) | 3.49× | 52.28 | 82.30 | 208.21 | 16.96 | 8.95 |
| 1920 × 1061 | After | 55.03 (53.44–57.07) | 3.49× | 42.95 | 70.02 | 173.08 | 12.66 | 3.76 |

**The scripted path pauses simulation during the last eighth of each run.** FrameBenchmark opens Housing at phase 7. Game advances simulation only when the overlay is closed. Measured speed divides tick count by the full wall-clock duration, so a healthy 4× run of this script reports about 3.5×. No runs ended with pending simulation ticks. The speed column includes this pause and cannot measure uninterrupted throughput.

For future comparisons the benchmark records `housingPauseSeconds` and `speedOutsideHousing` alongside the existing wall-clock rate. Add `--benchmark-continuous` to `--benchmark-camera-path` to follow the same camera movements and keep playing in the last phase. Match these options across builds. These extra fields were added after the matched series above.

| Rendered size | Version | Citizen CPU ms/frame | Unit upload MiB/frame | Peak visible | Peak draw calls | Last capture ms | Last write ms | Allocated MiB | End working set MiB |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1280 × 720 | Before | 1.93 | 1.10 | 2,349 | 12,027 | 23.77 | 1,603 | 5,032 | 2,117 |
| 1280 × 720 | After | 1.48 | 0.72 | 2,348 | 11,898 | 21.22 | 1,665 | 5,003 | 2,128 |
| 1920 × 1061 | Before | 2.08 | 1.13 | 2,379 | 12,133 | 29.63 | 994 | 5,034 | 2,221 |
| 1920 × 1061 | After | 1.42 | 0.71 | 2,378 | 11,991 | 25.79 | 1,716 | 5,002 | 2,108 |

The main-thread capture improved at both sizes. Background writing was slower by the median, particularly at 1920 × 1061. Individual write times varied widely (990–1,892 ms before, 1,665–1,884 ms after at the larger size). Both sizes showed zero peak pending replans in this sample. See the separate crowd exercise below.

The dedicated Core comparison warmed up for one simulated day, then measured all 560 ticks for five days, from 5,076 to 5,085 people. These are single runs and susceptible to machine load. Both requested 10,992 routes with eight failed requests. The day 1,152 checkpoints matched byte for byte. The migrated-state comparison also matched all 31,721,593 characters.

| Version | Headless rate | Median tick | p95 tick | p99 tick | Worst daily boundary | Movement total | Civilian work total | Allocated MiB |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Before | 5.07× | 14.79 | 70.76 | 172.82 | 281.53 | 5,892 | 3,999 | 416.3 |
| After | 6.74× | 12.09 | 39.70 | 113.12 | 154.87 | 4,240 | 2,892 | 391.5 |

Simulation spikes and roughly 12,000 peak draw calls remain significant. The combined 60 FPS and 4× goal at exact 1080p is unverified. GPU timing was unavailable. Input-event counts varied with real device activity and do not support a matched input-latency claim. The old and new runs are stored locally under `.tools/muster` with the prefixes `base` and `final`.

### Uninterrupted capital view

Three interleaved before/after pairs at 1920 × 1061 used the same save and Ultra preset, with the camera stationary, ordinary autosave interval and no Housing panel. Each warmed up for three seconds and measured 15 seconds. Peak visible population was 430 in all six samples. The expected count was 480 simulation ticks. The comparison confirms near-4× simulation over this short sample, with substantial frame spikes still visible.

| Version | FPS (range) | Speed (range) | Median tick count | Frame p95 | Frame p99 | Worst frame | Tick p95 | End working set MiB |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Before | 41.09 (38.38–43.38) | 3.989× (3.988–3.990) | 479 | 49.99 | 73.92 | 168.84 | 15.33 | 1,267 |
| After | 47.11 (46.38–48.11) | 3.998× (3.990–3.998) | 480 | 45.92 | 73.96 | 158.91 | 12.47 | 1,263 |

For the matched scripted runs use `--borderless --resolution 1920x1080 -- --frame-benchmark --benchmark-mode=combined --benchmark-camera-path --speed=4 --seconds=20` with `--benchmark-save=<checkpoint>` and a distinct `--output=<file>`. For the uninterrupted pairs omit `--benchmark-camera-path` and use `--seconds=15`. Verify the emitted width and height each time.

### Field supply and autosave exercise

`--administration-soak` starts 480 people in 20 nations on Huge, with local stocks, diplomacy, automatic housing, a ten-soldier moving formation and manual inter-depot food freight. It ran 12 days (1,344 ticks). Every day the continuous run matched a second simulation restored from a detached write. Twelve writes rotated through three slots, retaining the final three days. The test waits for each write to validate that day's snapshot, so queue pressure and input latency are outside its scope. This is a synthetic correctness exercise.

The run ended with 516 citizens. The player's workers completed two houses, delivered 134.3 food by freight and made field deliveries on 44 ticks. Peak pending replans reached 269 and the oldest waited 54 ticks. Daily samples peaked at 30 open positions across all nations. Managed memory peaked at 208 MiB in the first run and 321 MiB on repeat. The sampled value includes memory awaiting garbage collection. Both runs had identical gameplay counts.

Running `--administration-soak --transfer` also started a war and transferred a populated border town by a signed settlement on day three. All 12 daily comparisons passed, with 514 final citizens, two completed player homes, 40 food moved by freight and field deliveries on 40 ticks. The queue peaked at 276 requests with a maximum wait of 61 ticks. Daily samples peaked at 24 openings and 267 MiB managed memory. Separate fixtures checked political transfer during paid construction, a blocked temporary file, intact primary and successful retry.

## Earlier Administration measurements

## Scope

Reference `8a3ecb0c46b2063434e346121edc512e30ca10a2` and candidate builds ran on the same Windows desktop with an i7-12700KF, Radeon RX 5700 XT, Godot 4.4.1 .NET Compatibility and .NET 8.0.15. The reference executable, Core build and a disposable copy of the Living World day 1,146 checkpoint were retained under the ignored `.tools` directory before optimisation. The earlier 17.8 FPS result used a different launch environment and is excluded.

## Windows Release

The matched stationary camera uses seed 2412, Huge, 20 computer nations, 5,000 initial citizens and requested 4×. Each borderless resolution ran three times for 60 seconds after a three-second warm-up. Each cell reports the median of that metric across runs. Windows clamped the 1920 × 1080 window to 1920 × 1061. Even fullscreen measured 1918 × 1078. **Exact 1080p remains unverified.**

| Rendered pixels | Reference FPS (range) | Update FPS (range) | p95 frame ms before → after | Speed before → after |
| --- | --- | --- | --- | --- |
| 1280 × 720 | 44.46 (40.91–65.06) | 80.57 (79.77–81.33) | 31.03 → 19.69 | 3.96× → 4.00× |
| 1920 × 1061 | 41.48 (41.29–49.25) | 69.82 (68.81–79.98) | 32.49 → 22.44 | 3.96× → 4.00× |

The 5,000-person opening reached 5,115 citizens. Both medians exceeded 60 FPS, but p95 remained above the 16.67 ms frame budget. These measurements use the detached-snapshot candidate, before the final minimap cache, reduced-effect rings, window lights toggle and housing search limits.

The first rendering pass, before the detached save snapshot, produced 80.61 FPS at 720p and 74.51 FPS at 1920 × 1061. Its single fullscreen pair ran at 43.88 → 84.78 FPS with p95 frame times of 32.51 → 18.47 ms. A single pair is exploratory. GPU duration was unavailable. The renderer still simulates every citizen. The matched camera used full citizen detail.

The reference runner lacks separate autosave timing, allocation and route counters. The intermediate capture serialized world JSON on the main thread. The later build copied the save model at a completed tick and serialized on the writer. Values below use the **last** capture per run. Writer time includes world JSON, wrapping, integrity and disk operations. Managed allocations are cumulative over 60 seconds. Working set is sampled at the end.

| Pixels | Intermediate capture ms | Detached capture ms | Background ms | Allocated MiB | Working set MiB | Peak replans |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1280 × 720 | 284.17 | 46.99 | 752.28 | 1201 | 741 | 3177 |
| 1920 × 1061 | 311.30 | 48.58 | 632.72 | 1201 | 742 | 3177 |

The oldest continuously pending replan lasted 1,221 simulation ticks during these runs. A stale route can still make progress while awaiting replanning. This value measures queue age, not time spent stationary. A main-thread snapshot can still exceed a frame budget.

## Core Release

The mature checkpoint used one warm-up day and five measured days to day 1,152. Synthetic runs used two warm-up days and ten measured days. The 150-person run used Standard and three nations. Higher synthetic loads used Huge and twenty nations. The following measurements are from the first optimised build. The mature row uses the median for each metric across three repeats. Synthetic rows each have one run. All five final checkpoints matched after loading both sides with schema 24 and comparing the entire serialized result.

| Start | Tick ms median / p95 / p99 before | After | Speed before → after | Allocated MiB | Working set MiB | Peak pending before → after |
| --- | --- | --- | --- | --- | --- | --- |
| Mature | 9.34 / 20.30 / 64.71 | 9.64 / 18.60 / 62.73 | 9.89× → 9.93× | 411.4 → 418.8 | 295.8 → 297.7 | 0 → 0 |
| 150 | 0.40 / 1.30 / 4.45 | 0.44 / 1.45 / 4.58 | 163× → 142.85× | 22.5 → 23.6 | 65.3 → 65.6 | 55 → 55 |
| 500 | 2.21 / 5.53 / 18.63 | 2.26 / 5.39 / 19.52 | 39.73× → 39.54× | 97.3 → 100.8 | 77.9 → 77.8 | 321 → 321 |
| 1,000 | 2.23 / 5.51 / 19.73 | 2.33 / 5.20 / 18.00 | 38.80× → 38.84× | 108 → 111 | 83.4 → 86.3 | 365 → 365 |
| 5,000 | 7.03 / 12.26 / 21.37 | 6.89 / 10.80 / 16.66 | 16.07× → 16.61× | 375.4 → 385.4 | 119.8 → 124.6 | 3177 → 3177 |

Mature p95 spread was 19.11–21.28 ms before and 17.31–19.02 ms after. Headless speed ranged from 9.37–10.04× before and 9.70–10.03× after. Median worst day boundary was 109.6 → 100.0 ms. Median synchronous checkpoint time was 311 → 336 ms. Allocations rose and the smallest workload regressed. In one mature candidate run movement took 3.23 of 6.66 simulation seconds and civilian work took 2.15 seconds. The 12-stale-replans budget did not remove the crowd backlog. These measurements do not establish sustainable capacity above 5,000 citizens.

## Mature camera path

The extended camera sequence used a copy of day 1,146, 1280 × 720, 4× requested, three warm-up seconds, 20 measured seconds, a zoomed city, battle location or capital fallback, shore, pan, distant zoom, housing panel and daily autosaves. This path was unavailable in 0.11.8. The first two rows are exploratory single runs on successive candidates. The last row uses three runs. It is a heavier workload than the stationary opening.

| Candidate | FPS | p95 frame ms | Speed | Peak draw calls |
| --- | ---: | ---: | ---: | ---: |
| Before combining static parts | 21.58 | 110.30 | 3.19× | 83,569 |
| Shared building meshes | 28.82 | 74.69 | 3.33× | 12,553 |
| Shared meshes and border sampling | 27.59 | 84.72 | 3.39× | 12,663 |

After sharing meshes the isolated render-only sequence ran at 57.70 FPS. The simulation-only window ran at 63.04 FPS and achieved 3.99×. After the border change, map CPU time dropped from 1,747 ms total to a median 318 ms. Combined performance ranged from 23.80 to 29.23 FPS and 3.39× to 3.56×. The median last autosave took 21.11 ms to capture and 2,284 ms to encode and write. Working set ranged from 1,587 to 1,664 MiB. These results fall short of both the mature 4× goal and the 60 FPS target. The next profiling pass should isolate daily serialization pressure and the cost of drawing the distant capital. The UI can still pause while draining an outstanding write.

## Later verification

The second Core series ran on the same machine with substantially more timing variation. Mature medians across three runs were 17.79 ms per tick and 72.21 ms p95 without a cache. With the optional `--route-cache` probe they were 14.38 ms and 68.78 ms. Cached run p95 ranged from 18.58 to 92.50 ms. All three cache runs reused 3,220 of 10,992 requests. A complete migrated save comparison matched at day 1,152. This probe is disabled during ordinary gameplay. The experiment keys exact endpoints and nation, clears on travel revision changes, bypasses ramparts and floods, and retains at most 2,048 paths of at most 64 waypoints. Run the mature command again with the flag and fresh output paths to assess it.

All five candidate checkpoints in the later series matched the corresponding migrated reference, including 31,721,593 characters for the mature campaign. The second 5,000-person synthetic run reached 5,088 citizens and measured 6.63 ms median and 10.89 ms p95. The divergent timing trends warrant fresh interleaved comparisons on an idle desktop.

## Larger opening stress probes

The final Core suite used one warm-up day and one measured day per population, with 112 timed ticks. Each run used all citizens and the normal 8 Hz simulation. There were four births per run. These short synthetic openings had no stale replan backlog. They cannot predict steady-state war, mature trade or rendered capacity.

| Initial citizens | Tick median / p95 / p99 ms | Achieved headless speed | End working set MiB |
| ---: | --- | ---: | ---: |
| 10,000 | 22.65 / 37.71 / 52.85 | 5.10× | 77.7 |
| 25,000 | 62.76 / 105.11 / 176.44 | 1.77× | 91.0 |
| 50,000 | 160.59 / 205.91 / 276.56 | 0.73× | 114.9 |

The highest tested opening ended at 50,004 people. Only the two smaller probes sustained real time in Core. Reproduce with the synthetic command below using each population in turn, `--warmup-days 1 --days 1`, no checkpoint option and distinct outputs. Stop increasing population if the previous run falls below 1×, exceeds 250 ms p95 or exceeds 750 MiB working set.

## Reproduction

Use the project root and Godot .NET console executable. Create separate output directories for each build and repetition. Use a copy of a raw Core checkpoint for `$inputSave`. Keep this separate from the synthetic test. Repeat the two main workloads three times in isolation.

```powershell
$run = Join-Path (Get-Location) ('.tools/run-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run | Out-Null
dotnet build Sovereign.csproj
dotnet build Tests/SimulationChecks.csproj -c Release -o "$run/checks"
$dll = "$run/checks/SimulationChecks.dll"
dotnet $dll
foreach ($suite in '--foundations','--late-campaign','--living-world','--administration') {
    dotnet $dll $suite
    if ($LASTEXITCODE) { throw $suite }
}
dotnet $dll --campaign --seed 42 --size Standard --nations 3 --days 30 --all-ai --diplomacy --reconnaissance --local-stores --compare --output "$run/reload.json"
dotnet $dll --campaign --resume $inputSave --warmup-days 1 --days 5 --all-ticks --profile --checkpoint "$run/mature" --output "$run/mature.json"
dotnet $dll --campaign --seed 2412 --size Huge --nations 20 --all-ai --stress-citizens 5000 --warmup-days 2 --days 10 --all-ticks --profile --checkpoint "$run/crowd" --output "$run/crowd.json"
dotnet $dll --compare-checkpoints $referenceCheckpoint $candidateCheckpoint
& $godot --headless --path . -- --smoke
& $godot --path . --resolution 1280x720 -- --housing-check
& $godot --headless --path . --export-release 'Windows Desktop' "$run/SOVEREIGN.exe"
& "$run/SOVEREIGN.console.exe" --borderless --resolution 1280x720 -- --frame-benchmark --citizens=5000 --speed=4 --seconds=60 "--output=$run/frames.json"
& "$run/SOVEREIGN.console.exe" --borderless --resolution 1280x720 -- --frame-benchmark "--benchmark-save=$inputSave" --benchmark-camera-path --benchmark-mode=combined --speed=4 --seconds=20 "--output=$run/path.json"
```

Repeat the frame run with `--resolution 1920x1080`. Check width, height, elapsed time and exit code in each new report. Confirm the printed success message for both Godot interaction tests. Camera path mode accepts `render-only` and `simulation-only`. The latter skips presentation updates but still has an active Godot window. The simulation-only Core runner is the better measure of raw simulation throughput.
