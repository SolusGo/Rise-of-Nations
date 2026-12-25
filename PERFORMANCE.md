# Administration update measurements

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
