# SOVEREIGN 0.14.0 · Command & Control

Double-click **SOVEREIGN** or **Play SOVEREIGN.cmd** in the local installation. For a source checkout, see [Build and run](README.md#build-and-run-on-windows). Start a campaign or load an existing one. No restart of a campaign is required.

## First orders

1. Drag across workers and soldiers. Choose **Military** in the selection panel. Click a portrait to isolate a role or Shift-click it to remove that role. Switch **Roles** to **People** for individuals or to **Companies**. **Restore** brings back eligible members of the original group.
2. Right-drag across open ground. The line sets the frontage. Check the slot markers and facing, then release to issue the order or press Esc to cancel. Right-click the formation button to adjust spacing, rank layout and cohesion. A normal right-click still gives a single order.
3. Look for a pulse at the target and individual markers at the positions assigned by the simulation. For 100 or more units, nearby paths share a line with individual branches at their destinations. Hold Ctrl+Space for the full routes or turn on **Individual paths** under **Orders**. Shift-right-click to append a supported order. Numbered stops are pending instructions. Their routes resolve as they start. Drag a movement stop to change it. Use **Orders** to insert, reorder, pause or remove stops.
4. Click the result beside **Command** to review the log. Click a reason to select affected survivors. **Locate** takes you to the destination. Use **Previous** to recover your group. Right-click **Log** for alerts about workers, military units and buildings.
5. Choose **Civilians** or select an idle worker. Hover over a completed Hunting Camp, check vacancies, then right-click. If two posts are open and you send five workers, two become hunters and the other three keep their orders. Right-click the resource itself to gather directly. Use **Release** to return a manual worker to automation.

![Tactical view with 40 assigned positions and active routes](Docs/Command/orders-tactical.jpg)

[Mixed group](Docs/Command/orders-selection.jpg) · [Dragging a formation](Docs/Command/orders-placement.jpg) · [Issued move](Docs/Command/orders.jpg) · [Waypoints](Docs/Command/queue.jpg) · [Order history](Docs/Command/orders-history.jpg) · [Staffing a camp](Docs/Command/orders-work.jpg) · [Full workplace](Docs/Command/orders-rejected.jpg) · [Rally](Docs/Command/orders-rally.jpg)

## Default controls

**Menu → Command & Control → Shortcuts** searches commands, mouse modifiers and their descriptions. Change new bindings there. **Keyboard shortcuts** still edits legacy controls. Existing remaps, classic speed keys and group numbers retain priority. A conflicting action can be rebound. Left-drag with Alt still opens the building list. Double-clicking your own building now selects visible equivalents with that preference enabled.

| Task | Default input |
| --- | --- |
| Change selection | Shift-click toggles one, Shift-drag adds, Ctrl+Shift-drag subtracts. Ctrl-click or double-click for equivalents |
| Restrict a box | Shift+Alt-drag for military, Ctrl-drag for civilians |
| Filter or undo a filter | Tab cycles. Ctrl+Tab for military, Shift+Tab for civilians, Ctrl+Shift+Tab cycles types. Backspace restores the snapshot. Ctrl+Backspace recalls the previous selection |
| Find troops | Ctrl+A visible, Ctrl+Shift+A national, Alt+A idle, Alt+I next idle, Ctrl+Alt+I previous idle, Ctrl+I independent, Ctrl+K represented companies |
| Inspect portraits | Click isolates, Shift-click removes, Ctrl-click toggles, double-click centres, right-click opens commands |
| Act on a target | Right-click for context, Alt+right-click to force movement, Ctrl+Alt+right-click for choices. Shift+right-click appends. Right-click the minimap for distant orders |
| Form up | F cycles shapes. Right-drag sets placement, Ctrl+wheel changes spacing, Alt locks facing, Shift+F reverses, Ctrl+F reforms |
| Manage orders | F4 queue, Ctrl+S stop, Ctrl+R repeat, Ctrl+H home, X release workers |
| Manoeuvre | T attack-move, H hold, Ctrl+D defend, Ctrl+E escort, Alt+T retreat, Ctrl+U resupply, Alt+G regroup. Ctrl+Alt+right-click a friendly unit for follow and escort |
| Manage sites | Shift-click adds or removes a building, Ctrl+B selects equivalents nationally. **Batch** applies compatible actions. Right-click a destination for a selected barracks or port |
| Manage groups | Ctrl+1–9 replaces, Shift+1–9 adds, tap to recall, double-tap to centre, right-click slot to edit or link a company. In classic speed mode use Alt+1–4 for shared keys |
| Inspect the map | Hold Alt for health/status, Ctrl+G for ranges, Ctrl+Space for paths, backtick for tactical view. Ctrl+T toggles tactical view |
| Camera | Alt+B views, Ctrl+F1–F9 save, Shift+F1–F9 recall, Ctrl+period cycle, Ctrl+Shift+F2 rename, Ctrl+Delete clear, Alt+F follow, Alt+Space centre selection, Alt+K commander |
| Jump to events | Alt+J alert, Alt+M battle, Alt+L construction, Alt+R recruit, Ctrl+Shift+I nearest idle worker |
| Open panels | Ctrl+M Command, Ctrl+Y history, Ctrl+J alerts, Ctrl+/ settings, K companies. **Views** on the minimap opens navigation options |

## Choosing how much to automate

- **Command** filters idle, wounded and low-supply troops and opens the company desk. Dynamic groups follow changes in company membership. A group recalls eligible members. An order still has to pass ration, visibility, transport and access checks.
- Formation choices include line, column, wedge, automatic, box, square, staggered, loose, tight, defensive, marching, mixed arms and custom. Free, loose, standard, strict and protect-support cohesion affect how far faster units may pull ahead. Obstacles can change final slots. Pick the formation range display for a combined outline, or inspect individual ranges.
- **Batch** lets compatible sites share orders. Rally flags can be paused or cleared. A role-specific flag takes precedence over the common flag. Company assignments take precedence over recruitment building flags. Recruitment still requires a deliberate training order or an existing reinforcement policy.
- Manual staffing works with automatic food staffing off. Workers retain a valid post through normal breaks. Repair costs, locks, reservations, crew limits, food and cargo checks still apply. Choose how builders finish a project under **Workers**. Direct staffing and **Auto work** for unfinished sites are separate options.
- The queue holds up to eight pending instructions per unit. A future job reserves no vacancy or materials. It is checked again when it starts. Use the order book to save pending moves or loop a compatible military route. The recent log is bounded and session-only. Repeat rechecks availability.
- Choose Standard RTS, Classic, Competitive RTS, Tactical Commander, Cinematic or Custom. Classic disables several new gestures and overlays. In **Display** adjust contrast, colour cues, motion, flashes and marker sizes. Configure layers, health, labels, paths, warning thresholds, alerts, acknowledgements, voice levels and command sounds independently. Mouse and keyboard preferences are stored separately from campaigns.

## Implementation and validation record

**Assessment · about 94%**. All phases have working code in the game. This is an engineering estimate of feature and verification coverage. It is not a count of test cases. The controls are playable with remaining limitations below.

| Phase | Implemented | Evidence |
| --- | --- | --- |
| C0 | Baseline and compatibility review | Built 0.13.7 at e4349e6, ran Godot smoke and the matched benchmark before editing |
| C1–C3 | Selection snapshots, filters, chords, drag preview, portraits | 50 → 40 military → 10 civilians → 50. Filtered box, role subtraction, Shift toggle, equivalent type and ineligible IDs tested |
| C4–C6 | Context dispatch, per-unit results, movement and acknowledgement effects | Windows checks compared the formation preview, simulation endpoints and marker count for 40, 100 and 500 units while paused |
| C7 | Route display, queue editing, waypoint drag and saved routes | Queued moves, edit, invalid target retention, removal, load and dispatch. Manual posts, delivery conservation and fishing queue tested |
| C8–C9 | Formation planner, facing, spacing, cohesion and support | Rendered preview, cancel, release and operational ranges. Core tests include blocked targets, marching speeds and regrouping |
| C10–C11 | Manual employment, work after breaks, preview and context cursor | Workplace test suite. Rendered two vacancies filled from five workers with food staffing off. Selected the remaining three from the failure report |
| C12–C13 | Tactical orders, company desk, supply and reinforcement controls | Follow, escort, retreat, defence, home, regroup, resupply and existing company logistics tests. Opened the company desk in Godot |
| C14 | Shared recruitment flags, naval rally and batch orders | Two barracks staffed together, rally assigned and reselected from history, paused, resumed and cleared. Recruit followed a real rally |
| C15–C16 | Static and company groups, history, bookmarks, follow, minimap | Legacy group, membership changes and chart persistence tests. Rendered recall, follow, interruption, minimap move, append and attack-move |
| C17–C19 | Status, ranges, tactical layers, alerts, reports, presets, controls and sound | Rendered overlays, settings, conflict detection, keyboard and mouse capture, presets, failed selection and alerts. Smoke tests include action and combat cues |
| C20 | Additive campaign and configuration loading | Save format remains 29. Round-trips and legacy control, group and recovery checks passed in isolated profiles. No personal saves or presets used |
| C21 | Command benchmarks and large-group rendering | Combined range outlines, retained draw lists and shared path segments. Measurements below |
| C22 | Regression, Windows packaging and player documentation | Debug compile, release export, packaged smoke and command scenarios passed. Local launcher and shortcut target the 0.14.0 executable |

### Test coverage

30 simulation invocations passed. Run the test project once with no argument and once per switch below. The four new suites cover selection memory, tactical orders, workplace orders and campaign charts. After the final worker queue change the affected suites were repeated, including wildlife and freight.

```text
--command-memory --charts --workplaces --tactical --expanded-worlds
--presets --governments --ai-levies --food-wild --food-husbandry
--levies --administration --company-routes --food-field --food
--food-industry --food-openings --food-campaigns --ages-catalog --ages-economy
--ages-story --rail-weather --freight-routes --political-transition --naval-relief
--supply-merge --mobile-siege --food-districts --town-governments
```

Use `dotnet run --project Tests/SimulationChecks.csproj -c Release -- --tactical` for a single suite. Use the same project with `--tactical-bench` for the population drill. Use an isolated Godot user profile for game checks. The exported console executable accepts `--headless -- --smoke`. The rendered check uses `--windowed --audio-driver Dummy --resolution 1280x720 -- --render-check --capture-size=1280x720 --command-check --output=<absolute-jpg-path>`. Add `--layouts` or run separate cases with `--hundred --command-profile` and `--large-selection --command-profile`.

Rendered tests use staged campaigns, actual Godot controls and simulation state. Windowed checks enclosed the minimap and portrait buttons without overlap at 1280×720, 1366×768, 1600×900, 1920×1080, 2560×1440 and 2560×1080. The initial smoke run exposed a sound throttle that suppressed different cues played close together. The throttle now applies to repeated samples. Audio playback through speakers and subjective sound balance were not evaluated with the dummy driver.

### Measurements

Godot 4.4.1 .NET, Windows, OpenGL compatibility renderer, Radeon RX 5700 XT. For the matched background test use `--frame-benchmark --benchmark-selection --benchmark-input --citizens=1000 --seconds=7 --speed=1` at 1280×720 Ultra, seed 2412. Both samples ran at 1.00× with 120 route requests and zero failures. The recorded selection size was zero in this harness. It measures background work with synthetic pointer events. Use the separate formation tests for actual order timings.

| Short sample | FPS | Frame median / p95 / p99 / worst, ms | Input to update median / p95 / worst, ms | Allocated / peak working set, MiB |
| --- | ---: | --- | --- | --- |
| 0.13.7 | 103.9 | 9.19 / 11.83 / 13.82 / 174.64 | 0.12 / 0.16 / 3.42 | 8.04 / 479.8 |
| 0.14.0 | 144.9 | 6.64 / 8.03 / 8.87 / 92.14 | 0.10 / 0.71 / 43.92 | 10.97 / 460.2 |

The second sample drew 1,015 frames vs 728. Allocation per frame fell from about 11.3 to 11.1 KiB, while allocation per second and worst input latency grew. The runs are too short to infer a general speedup. One slow pointer sample warrants checking during sustained play.

The Windows build matched all preview positions, assigned orders and destination marker counts. Timings start at mouse release. Time to post-draw includes one rendered frame. It does not measure monitor latency. The last column is the mean of ten replacement moves. The 100- and 500-unit fixtures also confirmed the simulation advanced at the 4× setting.

| Selected | Resolution | Release handler | First post-draw | Replacement |
| ---: | --- | ---: | ---: | ---: |
| 40 | 1280×720 | 4.81 ms | 21.60 ms | — |
| 100 | 1600×900 | 5.41 ms | 33.13 ms | 0.90 ms |
| 500 | 1920×1080 | 62.82 ms | 131.67 ms | 20.48 ms |

Paused, 55 frames per mode in the order shown. These include the HUD and camera. The first mode includes warm-up. With so few samples p99 uses the worst frame. Camera follow took 1.3 µs per update across 100 paused updates in the 510-resident fixture.

| Selected | Mode | FPS | Median / p95 / p99 and worst, ms |
| ---: | --- | ---: | --- |
| 100 | Endpoints | 78.5 | 11.50 / 16.91 / 23.10 |
| 100 | Detailed paths | 103.6 | 8.65 / 12.87 / 13.50 |
| 100 | Tactical | 117.1 | 8.34 / 9.98 / 13.59 |
| 500 | Endpoints | 42.2 | 20.63 / 36.00 / 37.95 |
| 500 | Detailed paths | 56.3 | 16.77 / 22.26 / 36.00 |
| 500 | Tactical | 48.0 | 20.22 / 25.08 / 35.89 |

The 500-unit 1080p Debug tactical case improved from 14.9 FPS with overlapping range circles to 34.9 with range outlines, retained drawing and path grouping. The illustrated standard view grouped 442 nearby segments. Switching to individual paths restored every segment. All 500 orders still had a destination. [See the 500-unit drill](Docs/Command/army.jpg).

The separate Release CPU drill used seed 42, line formation, normal route caches and five alternating destinations. It covered 100, 1,000, 5,000 and 10,000 residents with group sizes up to 1,500 where possible. These measurements exclude rendering and input processing. The older line planner used different spacing. With 1,000 soldiers in the 10,000-resident world it accepted 395 and took 8.54 ms. The new one accepted 1,000 and took 8.45 ms, allocating 1,071 KiB. The first eight simulation ticks in this world had a median of 4.18 ms. Workplace preview and assignment took 0.013 and 0.012 ms.

| Selected in 10,000-resident world | Filter ms | Group recall ms | Preview ms | Dispatch ms | Append ms |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | .001 | <.001 | .001 | .002 | .002 |
| 10 | .002 | .001 | .010 | .022 | .013 |
| 50 | .009 | .004 | .056 | .110 | .069 |
| 100 | .019 | .008 | .114 | .193 | .134 |
| 250 | .055 | .028 | .247 | .544 | .359 |
| 500 | .110 | .050 | .920 | 2.210 | 1.069 |
| 1,000 | .326 | .144 | 3.230 | 8.454 | 2.226 |
| 1,500 | .173 | .089 | 4.767 | 18.828 | 4.298 |

### Limits and continuation

- **Partially verified** · Automated checks exercise the main interactions and representative failures. They do not exercise every button, modifier, mixed company, reservation, transport, language, terrain or accessibility combination. There is no usability study of discoverability. Tests cover ordinary legacy data, save recovery and simulated campaigns. They do not certify every historical modded save.
- **Unverified** · Sustained late-game frame pacing on other hardware, the full tactical HUD across every fullscreen and high-DPI setting, physical speaker output, extended high-speed warfare, every older personal campaign and every possible keyboard layout. The synthetic pointer timing includes normal input processing. Marquee and portrait rendering were checked in the running HUD but their individual CPU costs were not isolated.
- **Incomplete** · Very large first orders can still stall while formation slots and routes resolve synchronously. The press marker or drag preview can appear first. Acceptance waits for simulation results. Some related actions share icon artwork with text labels. Large formations use compact status markers and company summaries in the desk. Detailed route mode can be crowded. Ship courses support appending, while the full numbered queue editor applies to citizens. Some older management actions use their existing notifications. Arrival estimates cover resolved travel legs only.
- **Next checks** · Use the 500-unit profile above to separate first-route and first-draw costs, then verify results remain identical under rapid replacement and paused inputs. Extend the rendered fixture in `View/CommandChecks.cs` to mixed coastal boarding and obstruction after issue. Check company changes during transit and the remaining buttons at high DPI. Keep cost, cargo, fog and recruitment rules in the simulation. Run the four new suites and the packaged smoke and rendered checks after any changes.
