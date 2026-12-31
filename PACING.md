# SOVEREIGN · Campaign frame pacing

For the profiling and input measurements behind 0.18.0, see [The Seat of Power timing report](Docs/SeatOfPower/Performance.md). The launcher paths and measurements below describe the earlier Battlefield Command builds.

**Reproduced on a copy of the reported campaign.** Both Windows launchers originally targeted `.tools/command-0141`, assembly 0.14.1+6cd372b2. It predates the working tree's military changes. The freeze was present in that executable. The manual save still has its original hash. All writes during testing used isolated profiles and copies.

Seed 2412, Huge, Classical, year 22 day 18, tick 58,416. The player had 113 residents and 113 places, automatic housing and staffing enabled, 164 walls and three gates. The entire world had 4,525 residents, 19 AI nations plus the player, 1,513 buildings, nine projects, 2,332 wildlife groups and 1,023 soldiers. There were no active wars.

## v0.15.6 background checks

[Play v0.15.6](Play%20SOVEREIGN%200.15.6.cmd) opens the separate Windows release. The default launcher and the active session stayed on v0.15.3. Save format remains 30. The tests ran at below-normal priority in isolated profiles with a copied campaign or a synthetic battle.

### What changed

- Teaching credits reuse the staff already counted for that research pass. National service and freight checks use smaller rosters. The scheduler can yield after resupply, after research and before a costly border update.
- Border queries check which nations contributed to the four surrounding cells. A 32-bit mask preserves the original low-to-high order at ties. Larger nation counts fall back to a full scan. The tests compare both methods at grid points and interpolated positions after changes of residence, service, ownership and building removal.
- Movement reuses fixed road geometry, traffic grid coordinates and compatible formation speeds. The scene reuses the prior pose only for the same actor in the same slot. It still checks visibility and advances animation on every scene update.
- Orders for at least 64 formation members get an immediate receipt, then route assignment starts in the processing loop. This avoids spending two route slices before a single draw. Unlimited spectator mode can display a discrete command immediately instead of waiting for the 130 ms batching interval.

### Simulation checks

All 23 Release checks passed. They include administration, food, freight, work assignments, research, exchange, command edge cases, demolition, combat balance and four 26-day campaigns. The exported game passed the headless smoke test, including camera movement across a dense crowd, pose identity, input order, unlimited spectator controls and submission of a large order on a single simulation tick.

The warm, budgeted simulation runs matched the previous saved-world digests for 960 campaign ticks and 320 battle ticks. The battle again had 2,796 successful routes, 2,157 strikes and 140 military deaths. These tests use the Release simulation runner and exclude scene work. The v0.15.5 numbers come from the preceding run. Small changes can reflect background activity.

| Work in ms unless noted | Campaign 0.15.5 | Campaign 0.15.6 | Battle 0.15.5 | Battle 0.15.6 |
|---|---:|---:|---:|---:|
| Mean tick | 12.77 | 12.26 | 14.86 | 14.21 |
| P95 tick | 25.60 | 25.88 | 37.84 | 35.71 |
| P99 tick | 77.17 | 59.76 | 58.75 | 60.75 |
| Median day change | 127.94 | 122.19 | 32.10 | 28.89 |
| Worst day change | 186.45 | 155.08 | 38.04 | 29.98 |
| P99 slice | 16.50 | 16.77 | 11.72 | 10.83 |
| Worst slice | 32.64 | 29.17 | 16.17 | 17.32 |
| Managed allocations, MiB | 1,077.35 | 1,032.72 | 350.97 | 303.55 |

The campaign's 30 border updates took 55.90 ms in total, compared with 220.78 ms in the preceding profile. The main costs still include movement, civilian work and periodic AI decisions. The new results include a slightly higher campaign P95 tick and P99 slice, as well as a higher battle P99 tick and worst slice.

### Battle compilation experiment

Four headless runs of the same v0.15.5 binary compared its normal runtime with tiered compilation disabled only for the test process. The second pair reversed the order. Each ran 320 ticks in the 5,000-soldier battle at 1× with 300 selected and a 40 Hz processing cap. Each run saw up to 5,003 figures.

| Time in ms | Normal first | Single compilation first | Single compilation repeat | Normal repeat |
|---|---:|---:|---:|---:|
| P95 poses | 15.44 | 5.04 | 5.78 | 14.49 |
| P95 scene update | 17.29 | 6.96 | 7.76 | 16.07 |
| P99 scene update | 19.64 | 8.72 | 9.54 | 18.20 |
| Worst map key receipt | 1.19 | 5.75 | 7.23 | 1.17 |
| P99 input to commit | 19.17 | 22.38 | 22.16 | 14.91 |

The steadier scene times came with more initial work on a code path's first use. Windows v0.15.6 disables tiered compilation in the exported runtime settings and prepares input handlers on the first campaign load. Development builds retain their prior settings. No system-wide runtime setting was changed.

### Windows exports in headless mode

These are CPU measurements at 1440 × 900, 1× with no desktop window, GPU presentation or physical input. The replay sends a pointer event every ten process passes and a map toggle during suspended day changes. Input to commit starts at the earliest event in a group and ends at the first complete world update. Receipt time ends when the game acknowledges a queued command. The time to the next pass after the action includes waiting for that process signal. The new interval timer includes any passes skipped while a tick is unfinished. The first scene is included in overall scene costs.

**Copied campaign** · 120 seconds at a 60 Hz processing cap. Both runs reached 0.999×, completed 960 ticks and acknowledged all nine map commands. The camera saw at most 114 figures. The campaign ran on the first v0.15.6 export. The subsequent battle scheduling experiment requires at least 950 visible figures and eight formations, so it does not activate in this campaign.

| Headless time in ms | Campaign 0.15.5 | Campaign 0.15.6 |
| --- | ---: | ---: |
| Process passes | 7182 | 7181 |
| Scene updates | 6275 | 6141 |
| Median day change | 92.33 | 76.72 |
| Worst day change | 139.96 | 107.24 |
| P99 simulation slice | 20.32 | 20.32 |
| Worst simulation slice | 22.49 | 24.84 |
| P95 poses | 1.25 | 0.75 |
| Median scene update | 0.63 | 0.71 |
| P95 scene update | 3.25 | 2.96 |
| P99 scene update | 5.03 | 4.06 |
| Worst scene update | 368.84 | 379.18 |
| Input samples | 718 | 718 |
| P95 input to commit | 18.61 | 9.99 |
| P99 input to commit | 56.16 | 52.58 |
| Worst input to commit | 135.13 | 98.01 |
| Worst map key receipt | 1.15 | 2.12 |
| Worst map key to next pass after action | 145.64 | 105.54 |

The v0.15.6 run had faster day changes and input commits but a larger worst simulation slice and 134 fewer completed scene updates. The first scene took 379.18 ms. The slowest subsequent scene update took 10.33 ms. The interval between completed scenes reached 33.35 ms at P95, 50.01 ms at P99 and 122.23 ms at worst.

**Battle** · Four 40-second v0.15.6 replays at 40 Hz with 300 selected and up to 5,003 visible figures. Each achieved approximately 0.996× and completed both dawn commands. All timings include the first scene unless explicitly labeled. Intervals start after the first scene.

| Headless time in ms | Initial 1 | Initial 2 | Adaptive 1 | Adaptive 2 |
| --- | ---: | ---: | ---: | ---: |
| Process passes | 1595 | 1594 | 1594 | 1594 |
| Scene updates | 1359 | 1378 | 1443 | 1452 |
| Median day change | 30.42 | 21.15 | 25.60 | 24.54 |
| Worst day change | 30.42 | 21.15 | 25.60 | 24.54 |
| P99 simulation slice | 12.04 | 11.17 | 13.14 | 12.53 |
| Worst simulation slice | 18.28 | 14.16 | 17.52 | 13.81 |
| P95 poses | 6.05 | 4.92 | 5.02 | 4.89 |
| Median scene update | 5.34 | 4.88 | 5.04 | 4.99 |
| P95 scene update | 7.91 | 6.72 | 6.78 | 6.69 |
| P99 scene update | 9.96 | 8.35 | 8.25 | 7.70 |
| Worst scene update | 248.07 | 253.18 | 253.76 | 282.04 |
| Input samples | 162 | 162 | 162 | 162 |
| P95 input to commit | 0.15 | 0.14 | 0.12 | 0.19 |
| P99 input to commit | 19.90 | 16.81 | 17.23 | 17.83 |
| Worst input to commit | 29.27 | 19.09 | 24.06 | 23.48 |
| Worst map key receipt | 3.01 | 2.32 | 2.80 | 2.95 |
| Worst map key to next pass after action | 55.53 | 42.34 | 50.62 | 45.62 |
| First scene | 248.07 | 253.18 | 253.76 | 282.04 |
| Worst later scene | 19.84 | 18.12 | 15.73 | 14.90 |
| P95 interval | 74.84 | 50.06 | 50.01 | 50.00 |
| P99 interval | 100.01 | 75.09 | 75.03 | 75.01 |
| Worst interval | 200.00 | 200.01 | 125.02 | 125.03 |
| Intervals above 33 ms | 134 | 121 | 99 | 98 |

The released build uses adaptive scheduling. At 1× with at least 950 figures visible and eight formations, light scene work can leave room for a longer simulation slice, up to 12 ms for ordinary work. Dawn, pending input and emergency catch-up keep their own allowances. A completed tick after a held frame can reach the screen before the next tick starts unless the clock is at least three ticks behind. The two adaptive runs recorded fewer gaps above 33 ms and shorter worst intervals. The longer slices slightly increased P99 simulation work per slice. The first scene still took 254–282 ms. Input P99 varied between runs, and a 125 ms worst interval remains noticeable.

### Verification and cleanup

[Measure-Battlefield.ps1](Tests/Measure-Battlefield.ps1) defaults to v0.15.6 and retains v0.15.3–v0.15.5 as comparison options. All four command previews passed. The regular game was still running, so graphical tests remain pending. The headless results cannot establish displayed FPS or end-to-end input latency.

The benchmark now checks and removes its disposable Godot profile after each trial. It keeps the report, screenshots and main log. The cleanup test removed four previous benchmark profiles containing only shader caches and Godot logs, and rejected both an unknown file and an unrelated path. The separate playable package occupies 179.44 MiB in `.tools/war-0156-final`.

## v0.15.5 background checks

[Play v0.15.5](Play%20SOVEREIGN%200.15.5.cmd) opens the separate Windows package in `.tools/war-0155-release`. The main launcher and shortcut still select v0.15.3. All three builds read save format 30. Only disposable profiles and checkpoint copies were used for testing.

The daily review now reuses carrier and depot lists when comparing food shipments, and workshop recipes share facility checks. Large economies at 1× can use up to 12 ms for the first slice of a new day, with checks between jobs. Routine large-world slices outside major battles target 5 ms initially and 7 ms on continuation. These are scheduling targets. An individual job or an OS scheduling delay can exceed them.

During a combat pass, target searches can skip friendly soldiers at the ends of dense grid cells. Formation reviews combine repeated passes over the same ranks. The scene caches exact facing inputs, avoids recalculating completed moves and builds detailed structures only as each stage becomes visible. Animation accounts for time spent waiting for a committed tick, capped at 120 ms in ordinary play. A drag begun with no units selected can display a rectangle while the simulation is busy. Selection waits for the complete tick. Completed multi-frame orders get a chance to appear before another simulation pass.

### Simulation checks

The 16 Release checks passed, including four 26-day campaigns. The exported Godot smoke test covered construction, demolition, camera controls, both selection drag start times, queued command ordering, formation completion and 4,924 visible figures. The two Release replays ended with identical serialized worlds to v0.15.4 and v0.15.3. The 5,000-soldier run recorded 2,157 strikes, 140 military deaths and 2,796 successful routes.

The following compares the earlier saved v0.15.4 Release results with a new v0.15.5 run of the same warm, budgeted simulation workloads below normal priority. These trials had no deliberate sleeps. Background load varied. The campaign covers 960 ticks and nine days, the battle 320 ticks and two days.

| Work in ms unless noted | Campaign 0.15.4 | Campaign 0.15.5 | Battle 0.15.4 | Battle 0.15.5 |
|---|---:|---:|---:|---:|
| Mean tick | 14.54 | 12.77 | 17.16 | 14.86 |
| P95 tick | 30.61 | 25.60 | 42.98 | 37.84 |
| P99 tick | 78.72 | 77.17 | 70.05 | 58.75 |
| Median day change | 142.39 | 127.94 | 40.92 | 32.10 |
| Worst day change | 180.51 | 186.45 | 43.66 | 38.04 |
| P99 slice | 17.13 | 16.50 | 10.84 | 11.72 |
| Worst slice | 29.77 | 32.64 | 20.89 | 16.17 |
| Total managed allocations, MiB | 1,085.12 | 1,077.35 | 488.37 | 350.97 |

Both median day times fell. The worst campaign day and slice increased, as did the battle P99 slice. Allocations count bytes created throughout a run. They do not measure peak RAM or disk usage.

### Headless scene and input

Both Windows exports ran with Godot's headless driver at 1440 × 900 and 1× speed. Each replay included camera, HUD, unit poses, scene updates and instance uploads. A synthetic pointer event went through the viewport every tenth process pass, with a map toggle during suspended day changes. Input to commit measures the earliest event in a group through the first complete world update. The map toggle interval includes waiting for the next process signal after the action. These measurements exclude desktop display, GPU presentation and physical input latency.

**Campaign at 60 Hz processing cap** · 120 seconds per build, 114 visible at peak. Both achieved 0.999× speed and acknowledged all nine map toggles.

| Headless time in ms | 0.15.4 | 0.15.5 |
| --- | ---: | ---: |
| Process passes | 7182 | 7183 |
| Scene updates | 5756 | 6256 |
| Median day change | 85.90 | 99.37 |
| Worst day change | 155.22 | 133.95 |
| P99 simulation slice | 20.13 | 20.72 |
| Worst simulation slice | 23.84 | 26.82 |
| P95 poses | 1.38 | 1.03 |
| Median scene update | 0.77 | 0.66 |
| P95 scene update | 3.47 | 3.11 |
| P99 scene update | 5.51 | 4.82 |
| Worst scene update | 369.91 | 348.42 |
| Input samples | 718 | 722 |
| P95 input to commit | 19.78 | 13.78 |
| P99 input to commit | 64.16 | 53.01 |
| Worst input to commit | 153.94 | 123.79 |
| Worst map key receipt | 1.02 | 1.99 |
| Worst map key to next pass after action | 165.04 | 131.40 |

The v0.15.5 replay spent fewer frames waiting on unfinished ticks. It completed 500 additional scene updates in almost the same number of process passes. The worst day and the P95, P99 and worst input times improved. The median day change was 13.47 ms slower, and the median time from a dawn map command to the next pass after execution increased from 89.91 to 96.23 ms. Events taking more than 33 ms to commit increased from 16 to 17. One scene update per build still exceeded 200 ms.

**Battle at 40 Hz processing cap** · two 40-second runs per build with 2,500 soldiers per side and 300 selected. The second pair ran in reverse order to check variability.

| Headless time in ms | 0.15.4 first | 0.15.5 first | 0.15.4 repeat | 0.15.5 repeat |
| --- | ---: | ---: | ---: | ---: |
| Process passes | 1596 | 1597 | 1597 | 1597 |
| Scene updates | 1294 | 1296 | 1253 | 1327 |
| Median day change | 42.07 | 36.34 | 41.89 | 40.38 |
| Worst day change | 42.07 | 36.34 | 41.89 | 40.38 |
| P99 simulation slice | 12.28 | 12.07 | 14.00 | 12.03 |
| Worst simulation slice | 20.03 | 20.02 | 20.02 | 20.01 |
| P95 poses | 16.67 | 9.18 | 7.86 | 14.38 |
| Median scene update | 10.36 | 4.72 | 5.66 | 5.57 |
| P95 scene update | 18.51 | 10.59 | 9.29 | 15.83 |
| P99 scene update | 20.76 | 13.72 | 11.48 | 18.12 |
| Worst scene update | 226.14 | 215.53 | 225.78 | 220.37 |
| Input samples | 162 | 162 | 162 | 162 |
| P95 input to commit | 1.49 | 4.44 | 4.22 | 4.44 |
| P99 input to commit | 20.02 | 14.86 | 21.76 | 14.50 |
| Worst input to commit | 43.23 | 35.69 | 43.61 | 38.16 |
| Worst map key receipt | 1.20 | 1.40 | 1.19 | 1.35 |
| Worst map key to next pass after action | 79.07 | 61.03 | 68.76 | 70.62 |

All four battle replays reached 5,003 visible figures, ran at approximately 0.996× and completed both dawn commands. The median CPU scene update was lower in both pairs. The P95 and P99 scene results reversed in the second pair. Pose cost accounts for much of the variation. These runs do not establish a consistent frame pacing improvement. The P99 and worst times from input to commit improved in both pairs, but P95 input time rose. Each run still had one scene update over 200 ms.

### Remaining verification and storage

The player's v0.15.3 process stayed open. At the time [Measure-Battlefield.ps1](Tests/Measure-Battlefield.ps1) selected v0.15.5 by default and also accepted `-Build 0.15.4` or `-Build 0.15.3`. Only the command previews ran for the graphical test. It needs an idle Windows desktop to measure frame intervals and input to committed draw. The last completed graphical runs were on [v0.15.3](#v0153-on-windows).

The separate playable package takes 179.43 MiB. After recording these results, the cleanup removed 143.81 MiB of temporary files, including the replay profiles, copied export project, test build, export logs and raw measurements. The playable package remains installed.

## v0.15.4 background checks

[Play v0.15.4](Play%20SOVEREIGN%200.15.4.cmd) starts the separate Windows installation in `.tools/war-0154-release`. The regular launcher and shortcut remain on v0.15.3. The running game was left alone. Save format remains 30. This release has passed headless tests during play. The [previous Windows results](#v0153-on-windows) remain the last full measurements of presentation on the desktop.

The day change now groups families and diners in first-seen order and sorts only the meal offers that require a comparison beyond the closest depot. Visibility work can yield between nations. Movement uses cached exact terrain samples, including the slope at an accepted step. A key or click immediately following pointer motion can get feedback before a new tick starts. The next frame must allow a due tick to advance. On a quiet 1× frame just before a scheduled autosave the game can take its preview image early. The saved simulation still uses the exact committed day and tick. The smoke test checks scheduling and invalidation. The actual image readback and its effect on the duration of an autosave frame still require a graphical test.

### Matched Release simulation replays

These are in-process measurements of simulation work using the same checkpoint and battle as the Windows trials. Both versions ran the same detached warmup, 960 campaign ticks and 320 battle ticks with a slice budget and no deliberate sleeps. A command for each is `--pacing <copied.save> 120 warm budget final` and `--pacing battle-2500 40 warm budget final` with the Release SimulationChecks runner. The final serialized world digests agreed across versions for both workloads. All 2,796 battle routes succeeded. The battle had 2,157 strikes and 140 military deaths. The tests ran at lower priority than the player's game on a busy machine. Times include any scheduling delays and collections.

| Work in ms | Campaign 0.15.3 | Campaign 0.15.4 | Battle 0.15.3 | Battle 0.15.4 |
|---|---:|---:|---:|---:|
| Mean tick | 14.31 | 14.54 | 22.06 | 17.16 |
| P95 tick | 31.15 | 30.61 | 53.98 | 42.98 |
| P99 tick | 90.61 | 78.72 | 90.72 | 70.05 |
| Worst tick | 178.49 | 180.51 | 112.76 | 89.62 |
| Median day change | 144.56 | 142.39 | 49.14 | 40.92 |
| Worst day change | 178.49 | 180.51 | 52.10 | 43.66 |
| P99 slice | 18.34 | 17.13 | 12.93 | 10.84 |
| Worst slice | 62.41 | 29.77 | 29.74 | 20.89 |

The largest change was in battle simulation work. The campaign had a lower P99 tick and worst slice but a slightly higher mean tick and worst day. Each battle run includes only two day changes. Separate paced tests at idle priority showed much larger outliers. In particular, the v0.15.4 campaign recorded 1.75 s in civilian work and 2.06 s in daily history. A v0.15.3 input run had an 8.39 s slice. These runs do not isolate scheduling or disk pressure from simulation work. The matched trials did not reproduce those delays. Their cause remains unconfirmed.

### Input and scene checks

The headless Godot viewport replay used a 60 Hz processing cap and a pointer event every ten frames. It also sent a map command during every suspended day transition. Across nine campaign and two battle day changes, v0.15.4 showed every receipt and delivered every command. Campaign P99 input to a committed update measured 55.29 ms versus 82.59 ms previously. Battle P99 was 15.93 ms versus 17.38 ms. The v0.15.4 campaign's worst completed update after input took 161.61 ms. The slowest map receipt took 1.22 ms in code. Busy runs can have very different scheduling delays. There was no display output in these tests.

An additional `--input-replay --replay-scene --field-size=2500 --seconds=40` test used `--headless --audio-driver Dummy --max-fps 40 --resolution 1440x900` with `--frame-benchmark --benchmark-player --speed=1` after the Godot argument separator. It ran the real CPU scene code including character poses, the HUD and instance buffers. The v0.15.3 reference used a temporary copy with the same test harness. All three runs selected 300 soldiers and reached 5,003 visible people.

| Headless scene work, ms | 0.15.3 | 0.15.4 | 0.15.4 repeat |
|---|---:|---:|---:|
| Median pose update | 6.26 | 8.94 | 4.77 |
| Median scene update | 7.60 | 9.99 | 5.75 |
| P95 scene update | 11.76 | 20.85 | 17.93 |
| Worst scene update | 221.77 | 251.09 | 225.08 |
| P99 input to committed update | 44.13 | 29.79 | 30.55 |

The slower scene updates regressed in these samples. Neither the median nor the lower simulation times establish a frame pacing improvement. The tests ran with the existing game open and competing workloads varied. The Windows graphical test should run on an idle desktop. [Measure-Battlefield.ps1](Tests/Measure-Battlefield.ps1) at that time defaulted to the v0.15.4 package and accepted `-Build 0.15.3` for comparison. The new benchmark stops injecting events at the cutoff, measures up to three extra seconds for a pending probe and reports this time. The script rejects undrained v0.15.4 trials. It passed a command preview only. Displayed frame times and physical input latency remain unverified on v0.15.4.

The exported smoke check and 16 Release checks passed. They cover camera and input order, crowd poses, demolition, administration, households, meal allocation, food, trade, formations, field orders, weapons, command edge cases, combat balance, age progression, navigation charts and four 26-day campaigns. Compact logs and two cleanup manifests remain in `.tools/quiet0154`. Temporary test exports, old automated replay slots and the two v0.15.4 build folders were removed after verification.

## v0.15.3 on Windows

The current [Windows launcher](Play%20SOVEREIGN.cmd) and the project shortcut target `.tools/war-0153-final/SOVEREIGN.exe`. The previous [v0.15.0 package](Play%20SOVEREIGN%200.15.0.cmd) is unchanged. The final export used Godot 4.4.1 .NET, Release, x86-64, with the same game data and save format 30. The application identified itself as v0.15.3 in both test windows.

### Test conditions

[Measure-Battlefield.ps1](Tests/Measure-Battlefield.ps1) ran after the player's game closed. Each trial had its own disposable profile. The 120-second campaign used the copied checkpoint described above. The 60-second stress test used 2,500 soldiers on each side and selected 300. Both used High, 1440 × 900, the Radeon RX 5700 XT, diagnostics and 1× speed. Audio used the dummy driver. Loading, warmup and the subsequent demolition checks are outside the frame sample. The v0.15.0 columns use the corresponding earlier standalone trials from `.tools/pacing/verifiedplayer.json` and `verified5000.json`.

The viewport received a synthetic pointer motion every tenth process frame. One sample runs from the first queued event through a committed world update. A second ends at Godot's first post-draw signal after submitting that world. Events waiting together share the earliest timestamp. The probes measure software response in the windowed game. Physical mouse hardware, operating-system dispatch before Godot receives input, compositor delay and monitor scanout are outside the measurement. A simulation tick may span several displayed frames. Timing the combined work of its slices excludes the intervals between slices.

| Measure | Campaign 0.15.0 | Campaign 0.15.3 | Battle 0.15.0 | Battle 0.15.3 |
|---|---:|---:|---:|---:|
| Frames / simulation ticks | 8056 / 960 | 8118 / 960 | 2326 / 479 | 2641 / 479 |
| Mean FPS / median frame, ms | 67.13 / 13.25 | 67.65 / 13.66 | 38.76 / 22.89 | 44.01 / 20.55 |
| P95 / P99 frame, ms | 22.39 / 29.19 | 20.25 / 28.58 | 41.14 / 48.82 | 32.39 / 37.22 |
| P99.9 / worst frame, ms | 44.01 / 74.87 | 36.87 / 81.69 | 55.96 / 104.21 | 53.17 / 149.68 |
| Frames above 33 / 50 / 100 / 200 ms | 53 / 5 / 0 / 0 | 21 / 2 / 0 / 0 | 369 / 18 / 1 / 0 | 90 / 4 / 2 / 0 |
| Measured rate / throttled seconds | 1.000× / 0 | 1.000× / 0 | 0.998× / 0 | 0.998× / 0 |
| Peak / final ticks owed | 4 / 0 | 3 / 0 | 4 / 0 | 2 / 0 |
| P95 / P99 / worst tick work, ms | 36.89 / 83.03 / 263.04 | 28.59 / 83.00 / 195.48 | 81.19 / 153.90 / 191.65 | 56.62 / 82.13 / 120.83 |
| Day changes / over 200 ms of work | 9 / 4 | 9 / 0 | 4 / 0 | 4 / 0 |
| Median / worst day change, ms | 178.53 / 263.04 | 146.43 / 195.48 | 169.59 / 174.50 | 70.85 / 82.13 |
| P95 / worst simulation slice, ms | 15.99 / 63.54 | 11.96 / 70.22 | 14.57 / 31.98 | 16.00 / 22.09 |
| Input to update P95 / P99, ms | 28.67 / 86.48 | 9.75 / 68.04 | 166.40 / 298.92 | 40.41 / 67.71 |
| Worst wait for update, ms | 417.51 | 199.27 | 334.68 | 118.84 |
| Updates over 200 ms / samples | 2 / 804 | 0 / 812 | 7 / 229 | 0 / 264 |
| Input to draw P95 / P99, ms | — | 26.82 / 85.96 | — | 67.80 / 143.10 |
| Worst wait for draw, ms | — | 217.49 | — | 149.16 |
| Draws over 200 ms / samples | — | 1 / 812 | — | 0 / 264 |
| Peak route queue / oldest wait in ticks | 1 / 1 | 1 / 1 | 43 / 7 | 200 / 16 |
| Working set at start / peak / end, MiB | 611.9 / 625.5 / 625.5 | 658.5 / 658.5 / 631.9 | 500.7 / 519.5 / 498.9 | 496.3 / 506.2 / 471.5 |
| Managed allocations, MiB/s | 18.5 | 17.4 | 14.7 | 14.0 |
| Gen 0 / 1 / 2 collection counts | 177 / 40 / 1 | 167 / 35 / 2 | 72 / 16 / 2 | 67 / 12 / 0 |
| Total managed GC pause, ms | 409.12 | 468.30 | 97.20 | 91.09 |

### What changed and what still takes time

An initial v0.15.3 campaign run measured 67.05 FPS, 22.40 ms P95 frames and 7.38 / 80.14 / 261.91 ms P95 / P99 / maximum input to a committed update. One of 805 batches took over 200 ms. In the final build ordinary work at 1× can yield after 4.5 ms while a queued input gives an unfinished tick up to 16 ms per pass, or 20 ms across a day change. Jobs can overrun a slice. A click or key can now get one frame before a new catch-up tick. Continuous motion cannot starve the clock. A periodic HUD refresh can wait until the next frame, with a 260 ms fallback on successive commits.

The final campaign met the mean FPS and P99 goals and had no frame over 100 ms. P95 missed the below-20 ms target by 0.25 ms. There were more frames above 33 ms than in the first pass (21 versus 13) and fewer than in v0.15.0 (53). The median day improved over v0.15.0 but increased slightly from the first pass (145.20 ms). The slower input tail improved, though the final P95 input was higher than the first pass. One of 812 batches reached the draw signal after 217.49 ms.

Movement and civilian work were the largest cumulative simulation costs (4.70 s and 4.31 s). The longest single slice included a 70.21 ms daily economy interval, with 55.34 ms in maintenance and households. The one autosave captured in 36.47 ms during a 66.96 ms frame. A committed action can wait through several slices and intervening draws. These aggregate timings cannot attribute that one slow input to a particular job or separate scheduling and collection pauses from CPU work. The short samples cannot establish long-term memory stability. No graphics preset or simulation rules were reduced.

### Large battle

The first v0.15.3 pass measured 39.31 FPS, 40.56 / 47.92 ms P95 / P99 frames and 79.13 / 133.25 ms P95 / P99 input to update. Two draws exceeded 200 ms after input. The worst day took 263.80 ms of work. The final version rehearses the first day on a detached copy for every newly mounted world of at least 512 people, including new large armies. This adds loading work. It also batches the larger selection rings when soldiers leave a formation and avoids rebuilding an empty marker mesh. Ground-following standard auras and individual poses remain active. The marker and effect phase fell from 4.49 to 0.26 ms per updated scene. This is a combined change, so the trial cannot isolate the gain from each part.

The final trial peaked at 5,005 visible people and recorded 2,171 strikes. There were 90 frames over 33 ms, down from 369 on the previous installation. Two exceeded 100 ms versus one previously. The worst frame increased to 149.68 ms. The longest building pass took 63.63 ms. The busiest simulation stages were movement (7.45 s) and combat (2.83 s). Updating character poses and their buffers cost 13.94 s across 1,806 submitted scenes. These measurements include time waiting on other work. The renderer sometimes presents the previous scene while a tick is unfinished. The test does not establish a GPU bottleneck or the cause of each outlier.

All 4,925 battle route requests succeeded, but the peak replan queue and oldest wait increased relative to v0.15.0. The 200 requests and 16-tick wait match the preceding simulation replay. Neither timed workload finished with simulation debt. In the battle, 264 of 265 pointer probes had both an update and draw sample. Probe 265 was submitted at the last process signal (frame 2,641) and was still pending at the cutoff. It has no measured latency. The campaign completed all 812 probes.

### Simulation and regression checks

Separate Release replays used the same starting worlds. In 960 campaign ticks, nine day changes had a median of 102.56 ms and a worst case of 132.51 ms. P95 / P99 / maximum slice durations were 9.89 / 16.27 / 27.86 ms. The 320-tick battle had a worst day of 163.05 ms and slices of 9.98 / 18.43 / 26.97 ms at the same percentiles. It recorded 2,157 strikes and 140 deaths. Both serialized worlds matched v0.15.2 byte for byte by digest. The display scheduler changes leave these simulation rules intact.

The [gameplay report](BATTLEFIELD_STATUS.md) describes 12 passing simulation suites, the exported Godot smoke checks and the demolition rules. The windowed confirmation and cancellation checks ran on a separate test settlement after measuring the copied campaign. Both console logs and raw timing reports are retained locally in `.tools/battlefield-frames-7c2c8ca236be4532a738b1b7efde52f1` (first pass) and `.tools/battlefield-frames-36950344f18e44f7896bec4aa83ec145` (final). Headless logs are in `.tools/quiet0153`.

## v0.15.2 input and simulation

The [Windows build](Play%20SOVEREIGN%200.15.2.cmd) is separate from the two prior installations. The trials ran sequentially at below-normal priority with one .NET processor and disposable profiles. Only the previously copied campaign and synthetic battles were used. The timings include OS scheduling and GC pauses. The workstation was in use, so differences in timing include background variation.

### What changed

- Loading already rehearsed the next day on a detached campaign. A trace showed 3,899 routes at the original road revision and long searches repeated after loading. The simulation now keeps valid routes, local access and settlement costs if that revision survived the rehearsal. Only terrain samples can survive a changed map. They use the original directed grid edge and 30 cm sampling. Buildings, gates and current permissions still govern travel. A flood disables shared trips.
- The trader can prove that an unbounded grid search would reach a distant destination. It uses the same directed edges and corner rules. A failed proof falls back to the complete search. Actual carriers route as before. Age reviews reuse ordered national rosters and skip redundant staffing checks.
- Large formations can yield while indexing movement and after individual route changes. Actors reuse a slope only at identical terrain coordinates. The crowd renderer reuses wing lookups and the five existing uniform tints. The checks cover formation identity, officer and standard detail, tint arithmetic and upload counts. They cannot check pixels on the monitor.
- Pause stops admission of new ticks immediately when the shortcut is free. Earlier orders, focused controls, field bindings and modified keys keep their normal priority. The current job can finish. Wheel zoom, camera drag and marquee feedback can proceed while simulation state is incomplete. A pending left or right click holds the camera until the game can resolve its position. A delivered input can defer a fresh tick by one frame when the clock has room. Continuous motion cannot defer consecutive frames.

### Release simulation trials

The campaign ran from tick 58,416 for 960 ticks, including nine day changes. The battle ran 320 ticks with 2,500 soldiers per side. As in v0.15.1, the runner slept between ticks and excluded those deliberate sleeps from the timings. A slice is one call to the simulation. A tick can span multiple slices and multiple displayed frames.

| Simulation work in ms | Campaign 0.15.1 | Campaign 0.15.2 | Battle 0.15.1 | Battle 0.15.2 |
|---|---:|---:|---:|---:|
| Median day change | 126.57 | 108.08 | 48.42 | 30.77 |
| Worst day change | 222.56 | 157.58 | 203.48 | 166.32 |
| Mean tick | 11.90 | 10.75 | 20.30 | 14.79 |
| P95 / P99 tick | 34.87 / 75.45 | 26.17 / 79.31 | 54.98 / 85.17 | 43.71 / 72.44 |
| P95 / P99 slice | 10.75 / 18.70 | 10.75 / 17.22 | 11.84 / 25.62 | 9.85 / 19.89 |
| Worst slice | 62.81 | 29.31 | 34.64 | 29.49 |
| Slices over 33 ms | 2 | 0 | 1 | 0 |
| Cumulative GC pause | 199.63 | 177.10 | 45.99 | 38.44 |

The first v0.15.2 trial preceded the last civic services and heritage changes. It measured a median day of 91.51 ms, a maximum of 196.73 ms and a longest slice of 27.92 ms. The table uses the final source. The detached loading rehearsal took 3.45 seconds. The two trials and the earlier 960-tick reference all produced the same serialized campaign digest shown below. The final replay allocated 1,045.77 MiB, made 67,647 route requests with 39 failures and had a peak replan wait of one tick. Of 1,953 slices, six exceeded 20 ms and none exceeded 33 ms.

Some timing results went the other way. The P99 campaign tick increased from 75.45 to 79.31 ms. Seven ticks exceeded 100 ms, up from six. The final replay spent 370 ms on daily economy work versus 348 ms previously. The two slowest non-daily ticks both coincided with strategy work. The longest individual slice and the worst day both fell, but the runs cannot establish that every campaign or first dawn will stay below 200 ms.

The battle produced 2,157 strikes and 140 military deaths across two contacts. All 2,796 route requests succeeded. Its replan queue peaked at 200 and the maximum wait was 16 ticks, unchanged. The final serialized world matched the v0.15.1 battle digest `9185CA6093DF566B9AE8861B41E6BF4EA76A01B718A9BB382C29594BDFDE83BF`. A separate 360-tick campaign run forced every yield, skipped warmup and disabled shared trips and corridors. It matched the reference digest below. Its cold first day took 797.98 ms and the longest individual slice took 61.59 ms. This intentionally cold configuration is a correctness test.

### Godot viewport and Windows verification

The exported game ran the real Godot input queue and tick scheduler at 1× with a 60 Hz process cap and drawing disabled. The test sent a pointer motion every ten process frames and toggled the political map during each suspended day change. All 11 shortcuts raised a queue receipt before the current update finished and were applied after it. The key timer ends at the first process signal after the change was observed. It includes the wait for that signal. The receipt timer ends when the label is marked visible in code.

| Headless viewport measurement | Campaign | Battle |
|---|---:|---:|
| Ticks / simulated seconds | 960 / 120 | 320 / 40 |
| Achieved simulation speed | 0.999× | 0.996× |
| Motion events / day-change shortcuts | 721 / 9 | 241 / 2 |
| Completed input batches | 729 | 242 |
| Input to committed update P95 / P99, ms | 1.18 / 57.63 | 18.00 / 34.58 |
| Worst input to committed update, ms | 179.38 | 164.53 |
| Batches over 33 / 200 ms | 9 / 0 | 3 / 0 |
| Worst shortcut to receipt, ms | 1.67 | 1.03 |
| Worst shortcut to next process signal after action, ms | 185.37 | 174.02 |

Each batch starts at the first event waiting for a completed update. Overlapping events share its timer. The slowest cases occurred around a day change. An order requiring a consistent world can still wait through the remainder of a tick. There were only two battle day changes in this test. Input delivery on the desktop and actual displayed frames remain unmeasured on this build. The headless results exclude render work, window-system input and display latency.

The two longer input runs preceded a HUD wheel guard and a Windows timer correction. The guard gives visible panels priority when the player moves and scrolls before hover can refresh. The draw timer now waits for an actual world submission. Neither change affects the pointer-motion and political-map workload. A further run on the final package (`releaseInput.json`) covered 184 ticks, two suspended day changes and 140 input batches. Its longest wait to a completed update was 180.66 ms, with an upper bound of 187.44 ms to the process signal after a shortcut took effect. The final smoke test also exercised HUD scrolling protection.

To repeat the viewport tests, use a disposable profile and the console executable with `--headless --max-fps 60 --audio-driver Dummy -- --frame-benchmark --input-replay --benchmark-player --speed=1`. Append `--benchmark-save=<copy.trial.json> --seconds=120` or `--field-size=2500 --seconds=40`. Use `--output=<result.json>` for separate reports. A run must include a suspended day change.

The windowed trial uses [Tests/Measure-Battlefield.ps1](Tests/Measure-Battlefield.ps1) on an idle Windows desktop. It checks for a running SOVEREIGN process, uses separate profiles and writes to a fresh directory under `.tools`. The script uses the single copied `*.trial.json` in `.tools/pacing` or accepts a copied JSON checkpoint via `-Checkpoint`. It runs a 120-second campaign and a 60-second battle at High, 1440 × 900, 1×. The Windows benchmark retains `inputToUpdate` and also records `inputToCommittedDraw` at Godot's first post-draw signal after a committed update. Neither timer includes the physical mouse or panel scanout. The v0.15.2 work ended with a dry run during play. The v0.15.3 results above are from the same test after the player exited.

Local evidence is in `.tools/quiet0152`. The simulation logs are `campaign.log`, `finalcampaign.log`, `battle.log` and `forced.log`. The packaged smoke test is in `release.log`. The exported game's headless viewport results are in `input.json` and `clash.json`.

## v0.15.1 simulation comparison

The previous Windows build remains available through the original launcher. After closing that game, use [Play SOVEREIGN 0.15.1.cmd](Play%20SOVEREIGN%200.15.1.cmd) for the update. The v0.15.1 package is staged separately in `.tools/war-0151-final`. The tests below used `DOTNET_PROCESSOR_COUNT=1` at below-normal priority and a copy of the reported save. They did not open a game window. For the earlier rendered results, see [v0.15.0 on Windows](#v0150-on-windows).

All three simulation trials started on tick 58,416. Each ran the detached first-day rehearsal, then 960 ticks in order with a pause between ticks to keep the replay at or below 1×. Each work slice requested 6 ms under ordinary load or 15 ms during an unfinished day change. A slice ends at the next checkpoint. The durations exclude deliberate sleeps and include any time Windows spent scheduling the test. Work per tick can span multiple frames in play.

| Simulation measure | v0.15.0 | v0.15.1 trial | v0.15.1 final |
|---|---:|---:|---:|
| Day changes | 9 | 9 | 9 |
| Median / maximum day change, ms | 148.00 / 341.64 | 121.53 / 202.17 | 126.57 / 222.56 |
| Day changes over 200 ms | 2 | 1 | 1 |
| Mean / P95 / P99 tick work, ms | 14.12 / 37.61 / 94.41 | 11.56 / 33.28 / 72.43 | 11.90 / 34.87 / 75.45 |
| P95 / P99 / maximum slice, ms | 15.11 / 23.88 / 73.49 | 11.06 / 18.52 / 59.49 | 10.75 / 18.70 / 62.81 |
| Slices over 20 / 33 / 100 ms | 41 / 8 / 0 | 18 / 2 / 0 | 16 / 2 / 0 |
| Route requests / failed requests | 77,227 / 39 | 69,649 / 39 | 69,764 / 39 |
| Oldest replan, ticks | 1 | 1 | 1 |
| Allocated over the replay, MiB | 1,197.08 | 1,084.24 | 1,084.79 |
| GC counts by generation | 97 / 24 / 1 | 88 / 20 / 1 | 88 / 20 / 1 |
| Total GC pauses, ms | 186.56 | 196.91 | 199.63 |
| Detached first day, seconds | 2.76 | 3.34 | 3.70 |

The serialized state after 960 ticks had the same SHA-256 digest in all three runs, `AA0E274D6A0A9813A66FCEA320D9924724C8A90CFC6D99AC449B559CFF9DB8C0`. The checkpoint was at peace. A further 360 ticks from the original checkpoint with shared trips and corridors disabled and a yield at every available boundary matched the established 360-tick reference digest, `7B042D440DFED0EA4D1F12F9E23B04D3BE7002ADE8FC14011E0045CFFC636001`. The combat changes deliberately alter outcomes once opponents engage. These runs are a small sample taken while other applications could be active. The median improved and the worst day still exceeded 200 ms. Both v0.15.1 trials spent more time in the rehearsal and GC pauses despite fewer allocations.

- Daily economy time across the nine days went from 523 to 348 ms in the final comparison. National workshop reviews now use the ordered list of local sites. A materials check can stop once reachable and unreserved supplies cover a purchase. It retains the original order and rounding. Household, industry, settlement and treaty reviews can yield without exposing partial state.
- Delivery route requests fell from 13,231 to 6,743. An automatic delivery can reuse the route checked for the exact final door. Road searches reuse their queue and scratch arrays. Fixed segment costs are bound to one road revision. Access keys include gate permissions and expire with topology changes. Floods and temporary blockages bypass route sharing.
- The release runtime skips quick compilation of loops. The detached warmup exercises these code paths during loading. The switch changes first-use cost. It does not reduce the frequency of simulation work. The game still runs every scheduled movement, civilian, combat and AI update.

To repeat the comparison in a Release simulation build, pass `--pacing <copy.save> 120 warm budget paced final`. Keep the original save filename inside a separate folder. The project also supports `slice` for forced interruption and `uncached` to disable shared trips and corridors. The 5,000-soldier test uses `--pacing battle-2500 40 budget paced final` and waits twice as long between ticks to limit contention.

### v0.15.1 mass combat

Two 40-second mixed battles used 2,500 soldiers per side and no renderer. Each waited between ticks to limit background CPU usage. The final run includes the additional collision and moving-screen checks. Both ended with 2,157 strikes, 140 military deaths and the same serialized world. There were 2,796 route requests with zero failures. The replan queue peaked at 200 requests, with a maximum wait of 16 ticks.

| Measure | First run | Final run |
|---|---:|---:|---:|
| P95 / P99 slice, ms | 11.78 / 27.72 | 11.84 / 25.62 |
| Maximum slice, ms | 38.38 | 34.64 |
| Slices above 33 / 100 ms | 1 / 0 | 1 / 0 |
| Mean / P95 / P99 tick work, ms | 19.74 / 53.84 / 96.78 | 20.30 / 54.98 / 85.17 |
| Maximum tick, ms | 161.70 | 203.48 |

The final run's slowest tick coincided with the first day change. A slice excludes graphics, input dispatch, presentation and waits between frames. A player command can wait for an entire tick. These results cannot establish Windows FPS, input latency or whether every visible freeze is gone.

Local evidence is under `.tools/quiet0150/`. Compare `control.log`, `release.log` and `finalcampaign.log` for the campaign and `battle.log` and `finalbattle.log` for the battles. The additional `forced.log` is a correctness check with all optional yields forced, shared routes disabled and no detached warmup. Its 758 ms cold first day is outside the release timing comparison. The first v0.15.1 trial preceded the last combat and bounded-search fixes. The second two-minute campaign replay in `finalcampaign.log`, the 360-tick forced replay and the second battle used the final source.

## v0.15.0 on Windows

Both two-minute standalone campaign tests used the same year 22 checkpoint, High graphics preset, 1440 × 900 window, diagnostics and 1× speed. Loading and a three-second warmup precede the timer. Both builds are v0.15.0. The comparison uses the previous installation in `.tools/war-0150-sovereign` and the new one in `.tools/war-0150-verified`. Measurements used the Windows export and the AMD Radeon RX 5700 XT. No other builds or tests ran during these measurements.

| Measure | Previous | Current |
|---|---:|---:|---:|
| Frames per second | 61.9 | 67.1 |
| Measured simulation speed | 1.000× | 1.000× |
| Median / P95 / P99 frame, ms | 14.1 / 24.6 / 32.0 | 13.3 / 22.4 / 29.2 |
| P99.9 / maximum frame, ms | 50.5 / 81.1 | 44.0 / 74.9 |
| Frames above 33 / 50 / 100 / 200 ms | 63 / 8 / 0 / 0 | 53 / 5 / 0 / 0 |
| Median / P95 / P99 / maximum tick work, ms | 10.3 / 44.8 / 118.6 / 456.1 | 8.8 / 36.9 / 83.0 / 263.0 |
| Median daily transition work, ms | 378.0 | 178.5 |
| Daily transitions over 200 ms | 9 of 9 | 4 of 9 |
| P95 / P99 / maximum pointer to completed update, ms | 61.8 / 328.0 / 616.0 | 28.7 / 86.5 / 417.5 |
| Pointer samples over 200 ms | 9 of 730 | 2 of 804 |
| Peak / final ticks owed | 7 / 0 | 4 / 0 |

**What still delays commands.** The run recorded 8,056 frames and 960 ticks with 0.0 seconds throttled. Daily work is distributed over several frames. The longest single simulation slice took 63.5 ms. The camera can move while the renderer shows the last complete world. A world command waits for a consistent state. The probes use synthetic pointer movement and time the next complete world update. No probes took over 500 ms. GPU timing and physical click-to-screen latency were not measured. This run met the 33 ms P99 goal and missed the 20 ms P95 goal.

**What changed.** Household route checks start on earlier ticks using previous destinations. Only paths are prepared. Actual stock, payment and food access are checked when used. A change of road revision invalidates prepared paths, passage rights remain part of the route key and floods bypass reuse. The per-tick military access index retains references through withdrawal grace. The national rosters keep live references in ID order within food and study reviews. Dense ordered tables replace tree traversal for citizens and buildings. A partially processed day has a larger CPU allowance before giving the renderer another frame. Time spent assigning orders now counts in the displayed simulation rate.

The detached first-day rehearsal took 3.31 seconds in a 360-tick simulation-only run. It supplies likely visits for the first day. Three replays using forced interruptions, no route reuse and normal warm-up produced byte-identical state. The gate test verifies closed and open access with and without a shared map revision. The meal-route test covers preparation, flooding, construction and reload.

The Windows run allocated 2,214 MiB cumulatively, counted 177 / 40 / 1 collections by generation and measured 409.1 ms of GC pause time. Process memory started at 612 MiB and ended at 625 MiB. Autosave capture peaked at 36.1 ms, including a 27.7 ms snapshot. Background encoding and disk work peaked at 1131.3 and 103.5 ms. Maximum save backlog was 1. Of 75,338 route requests, 39 failed. The oldest replan waited one tick. The extra 1,180 route checks include advance preparation. A two-minute run does not establish long-term stability.

## v0.15.0 rendered battlefield stress test

Each 60-second run used 2,500 troops a side in 30 formations with 300 initially selected soldiers. The isolated scenario exercises formation, navigation, combat and rendering in the campaign engine. It has a small civilian economy. This is a different workload from the year 22 save.

| Build | FPS | Speed | P95 / P99 / worst frame, ms | Frames >100 ms | Worst tick work, ms | Worst pointer wait, ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| Before retreat changes | 28.4 | 0.860× | 56.1 / 111.1 / 388.0 | 19 | 1,311 | 1,597 |
| Shared withdrawal paths, first run | 31.4 | 0.998× | 43.4 / 49.0 / 65.8 | 0 | 148.6 | 303 |
| Shared paths with dispatch alerts | 26.6 | 0.970× | 57.5 / 68.6 / 102.5 | 1 | 259.9 | 642 |
| Prior Battlefield Command | 25.6 | 0.994× | 62.1 / 71.1 / 113.0 | 2 | 175.6 | 399.2 |
| **v0.15.0 Windows export** | **38.8** | **0.998×** | **41.1 / 48.8 / 104.2** | **1** | **191.7** | **334.7** |

Both runs recorded 2,183 strikes and up to 5,005 visible people. Frames over 50 ms fell from 297 of 1,535 to 18 of 2,326. Median pose work fell from 13.63 to 7.65 ms, and median instance upload work fell from 2.45 to 0.55 ms. Distant common ranks share animated geometry. Specialist gear, officers, nearby troops and individual movement remain visible. There is a [capture of the stress test](Docs/Battlefield/large-battle.jpg).

Simulation debt peaked at four ticks and ended at zero with no throttling. The P95 pointer wait fell from 246.5 to 166.4 ms. Seven of 229 probes exceeded 200 ms. None exceeded 500 ms. The worst tick cost went up from 175.6 to 191.7 ms even though frame pacing improved. Extreme unit counts still produce frames above the normal campaign targets. Individual results vary with load. The preceding runs in the table illustrate that variation.

See [the field manual](BATTLEFIELD_STATUS.md) for controls and verification. In the local `.tools/pacing` directory, compare `verifiedplayer.json` with `shipplayer.json`, and `verified5000.json` with `ship5000.json`. The campaign replays are in `indexedslice.log`, `indexeduncached.log` and `indexedwarm.log`. The regression results are in `campaign-suite-0.txt`, `campaign-suite-1.txt` and `campaign--administration.log`. To run the isolated battle, launch the console executable with `--windowed --resolution 1440x900 -- --frame-benchmark --field-size=2500 --benchmark-selection --benchmark-input --benchmark-diagnostics --benchmark-preset=2 --benchmark-continuous --speed=1 --seconds=60` using a disposable profile.

## Earlier runs and original diagnosis

Windows, Godot 4.4.1 .NET, RX 5700 XT, compatibility renderer, 1440 × 900 window, High, dummy audio, stationary camera, no selection, 1×, three seconds of warmup, 120 seconds requested. The original stalled into 121.37 seconds. The first two rows use equivalent checkpoints and the spectator benchmark with the original nation flags. The last three rows use exported player builds with HUD, diagnostics and pointer probes. All times below are milliseconds.

| Build | FPS | Actual speed | Median frame | P95 | P99 | Worst | >100 | >200 | Tick median / P95 / P99 / worst |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| Installed 0.14.1 | 2.0 | 0.277× | 38.1 | 1949.7 | 6788.4 | 16313.6 | 43 | unavailable | 17 / 1878.8 / 6770.4 / 16292.6 |
| Matched 0.15 development export | 67.2 | 1.013× | 13.1 | 23.2 | 30.5 | 133.1 | 1 | 0 | 9.6 / 42.5 / 113.6 / 1105.3 |
| 0.15.0 player build before final field changes | 64.3 | 1.015× | 13.6 | 24.6 | 32.3 | 88.5 | 0 | 0 | 10.4 / 45.1 / 112.6 / 1183.8 |
| 0.15.0 field preview, concurrent tests | 60.7 | 1.011× | 14.0 | 25.1 | 34.0 | 89.7 | 0 | 0 | 11.0 / 51.7 / 133.4 / 1199.5 |
| **0.15.0 field preview, standalone** | **60.7** | **1.010×** | **14.0** | **25.4** | **34.7** | **100.9** | **1** | **0** | **10.6 / 53.3 / 143.9 / 1145.7** |

The installed counter lacked >200. An instrumented v0.14.1 source replay at 2317043 recorded **37** such frames, 43 over 100 and a 16,043 ms maximum. Paused camera motion on the installed build peaked at 29.6 ms over 30 seconds.

The following historical analysis uses the field preview in the final row. The final run used the same executable without any other builds or tests running. The lone frame above 100 ms occurred outside the autosave capture frame. No single cause was isolated for that outlier.

**Responsiveness remains uneven.** The player run had 7,280 frames, 96 above 33 ms and 17 above 50 ms. P99.9 was 57.3 ms. Both the 20 ms P95 and 33 ms P99 goals were missed. A complete tick can span frames. Its accumulated work differs from elapsed latency. The largest slice was 88.8 ms. Peak debt was 17 ticks, ending at zero with no throttling. Synthetic pointer to next completed update measured 85.7 ms P95, 389 ms P99 and 1,853 ms worst, with 19 of 811 samples above 200 ms. These are not click-to-display measurements. The camera can respond while the world holds its last completed state and simulation commands wait.

## Diagnosis and changes

- **Navigation dominated.** Repeated failed searches around walled endpoints could flood the map. In the installed run 8,897 nearby-store requests took 72.36 seconds and 3,137 delivery requests took 27.63 seconds. Individual searches took up to 1.79 seconds. In the player release 5,674 store requests took 261 ms and 13,360 deliveries took 724 ms total. The runs advanced different numbers of ticks. The simulation checks incoming edges for isolation, indexes wall segments, avoids allocating per lookup, skips distant defences and reuses route and depot access results with revision and access checks. Road and portal alternatives remain available.
- **Replanning was not the original bottleneck.** Release recorded 75,248 requests, 39 failures, 37,227 route cache hits, 19,783 store hits, 48 isolation detections and one long search. Peak replan queue and oldest wait were both one. Forced gate closures in a separate control produced 1,308 queued requests and a 45-tick wait. Budgets bound processing, not that delay.
- **Daily work still clustered** after the navigation fix. Before slicing, five frames exceeded 200 ms in 65 seconds, worst 1,335 ms. Movement, combat, nation and daily work now yield between jobs on the simulation thread. The game keeps job order, defers world edits and saves during incomplete ticks and continues presenting frames. A single expensive job can still overrun.
- **Housing and staffing** were minor in the comparison. Mean tick time over 45 simulated seconds was 20.67 ms with both on, 20.90 without housing and 20.82 without staffing. Each still had three ticks above 200 ms. These controls do not justify turning automation off.
- **AI, territory and food.** In 300 simulated seconds of campaign replay, 75 strategy passes took 1,823 ms combined, worst 115 ms. Borders took 215 ms, worst 8.5. Player housing took 119 ms, worst 14.5. Wildlife took 636 ms across 300 updates, worst 15.4. Services and daily economy were heavier at 4,110 and 2,264 ms total, peaking at 336 and 326 ms. Movement peaked at 116 ms. These measurements can overlap. In young worlds with 0/2/5/10/19 AI, mean ticks were 0.71/0.96/1.04/1.21/1.44 ms. The 19-AI legacy food control averaged 1.20 ms. Young worlds substantially understate mature campaign load.
- **Allocation and GC.** Installed → matched export → player release allocated 28,001 → 2,254 → 2,256 MiB over 269 → 972 → 970 ticks. Gen 0/1/2 collections were 2246/37/1 → 181/44/1 → 181/49/1. Release measured 399 ms cumulative GC pause and 545 → 620 MiB process memory. A two-minute run cannot establish memory stability.
- **Autosaves.** The matched run's outlier included a 107 ms capture. Initialising snapshot code during large campaign load cut the observed first player capture from 101 to 42 ms, including 33 ms snapshot time. Encoding took 1,266 ms and disk writing 15 ms off-thread, peak backlog one. A separate pre-release nine-save stress run peaked at 175 ms with one frame above 100 ms. The original freeze occurred even without a save.

## Earlier stress and regression checks

A fixed 360-tick simulation replay reduced mean / P95 / P99 / maximum work from 285.65 / 2071 / 3190 / 10972 to 23.88 / 58.84 / 190 / 1069 ms. Allocation fell from 36,299 to 498 MiB and measured GC pauses from 869 to 64 ms. A forced-yield replay and an unsliced replay with route reuse disabled produced identical final state hashes on the new code. This compares scheduling and cache behaviour within the new version. A 2,400-tick run still had 22 daily ticks above 200 ms of work.

Short 35-second player runs achieved 1.96× and 3.60× at requested 2× and 4×. The latter throttled for 3.5 seconds and ended 24 ticks behind. Four 30-second player camera paths with daily saves had worst frames of 303 / 267 / 91 / 53 ms on Low / Medium / High / Ultra. Low and Medium each had one frame over 200 ms. A 30-second rendered synthetic world with 5,000 citizens, 20 staged companies, 200 selected and 1,713 strikes averaged 56.8 FPS, P95 24.9, P99 29.8 and worst 535 ms. Some tests shared the machine with other checks. These are single observations, unsuitable for ranking presets or attributing isolated spikes to the GPU. No direct GPU timing.

All 30 regression runs and an additional one-minute combat suite passed, including campaign, food, AI, Ages, command, military, transport and relief coverage. Windows smoke, rendered battle controls, regular command controls, queue reload and diagnostics passed. The existing military work was retained and extended. See [Battlefield Command](BATTLEFIELD_STATUS.md) for controls, coverage and outstanding work.

**Historical installation.** [Play SOVEREIGN 0.15.0.cmd](Play%20SOVEREIGN%200.15.0.cmd) targets `.tools/war-0150-verified/SOVEREIGN.exe`. Verified the Godot Windows export with updated assemblies and resources, the running version and an isolated direct launch. Format 29 loads and new saves use 30. Keep the old save for the v0.14.1 fallback. Under Menu → Performance, use Frame diagnostics and recording to inspect spikes and export JSON. Timing covers instrumented CPU work only. Local trial logs under `.tools/pacing` are excluded from source control. The earlier benchmark files are `before.json`, `oldcounts2.json`, `after.json`, `fieldplayer.json` and `solo.json`. The last row used `--frame-benchmark --benchmark-player --benchmark-input --benchmark-diagnostics --benchmark-preset=2 --benchmark-continuous --speed=1 --seconds=120` with the copied checkpoint and an isolated profile.
