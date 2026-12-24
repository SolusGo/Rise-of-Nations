# SOVEREIGN

SOVEREIGN is an original real-time nation-building strategy prototype for Windows. Govern Aurelia or design your own nation on a continuous, seeded island alongside two rivals. Citizens walk to work, haul materials, build homes, raise families, and enter military service. Construction and military presence change territorial control as the campaign runs.

## Build and run on Windows

In File Explorer, double-click **Play SOVEREIGN.cmd** in this project folder. The launcher uses the portable Godot build in this checkout when available. If it cannot find Godot, it opens a file picker for your Godot .NET executable. A first launch builds the project if needed.

### Command line and editor

Install the [Godot 4.4.1 .NET Windows x64 editor](https://github.com/godotengine/godot/releases/tag/4.4.1-stable) and the [.NET 8 SDK for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/8.0). Extract the Godot archive with its **GodotSharp** directory beside the executable. The project uses Godot's Compatibility renderer and generates its art at runtime.

From PowerShell in the project root, set the first path to your extracted console executable.

    $godot = 'C:\Godot\Godot_v4.4.1-stable_mono_win64_console.exe'
    dotnet build .\Sovereign.csproj
    & $godot --path .

On the development machine, the verified Godot binary is also available under **.tools** in this checkout. With the project already built, launch it from the project root with the following command.

    & '.\.tools\Godot_v4.4.1-stable_mono_win64\Godot_v4.4.1-stable_mono_win64.exe' --path .

To use the editor, run **& $godot --editor --path .** and press **F5** after the project opens. The first standard build restores the Godot C# SDK. For offline builds, the Godot archive includes the matching NuGet packages under **GodotSharp/Tools/nupkgs**.

## Play

Choose **New campaign** to open the nation designer with a randomized player and rival lineup. Enter an integer or text seed for the map. **Shuffle presets** draws a fresh lineup from the starting and saved nations. **Generate nations** creates three new identities with distinct governments and colours. Edit any slot before clicking **Start campaign**. Each nation begins with five adult workers, a Town Hall with space for ten residents, 84 food, 300 wood, 200 stone, and 100 gold.

1. Left-click a worker or drag a selection box around several. Right-click berries for food, trees for wood, pale rock for stone, or rust-coloured rock for iron. The crew gathers and repeats the harvest and delivery loop.
2. Place a **Farm** for crops, a **Farmhouse** for food deliveries and extra food storage, and a marketplace for wages. Right-click unfinished construction with selected workers to build it. A completed farm can be harvested, and its crops regrow after picking. A lumber camp, quarry, and iron mine provide matching drop-offs near their deposits.
3. Keep the population fed and check the population and food figures in the HUD. Daily meals consume food. Reliable meals and spare beds support births, children mature into workers, and shortages can cause starvation. Unhappy residents can leave when the settlement stays overcrowded.
4. Build houses to add beds. Toggle **Auto housing** to let citizens start houses themselves. Choose **Housing area** and drag on the terrain to direct that construction into a designated area. Buildings you place always wait for a manual crew.
5. Build a Barracks to recruit, including a **Flag Bearer** that boosts nearby soldiers' morale and damage. Drag to place connected **Stone Walls** and assign workers to build the run. Walls can join nearby Watchtowers. Place a **Gate** in a gap or over a wall segment, then lock it from its inspection panel as needed.

The resource bar reports the last completed day's inflow and outflow. Treasury gold pays civilian wages and military upkeep. The wage tax returns a percentage of pay to the treasury and affects happiness.

| Action | Control |
| --- | --- |
| Pan, rotate, zoom | WASD or middle-drag, Q/E, mouse wheel |
| Focus a building or return to the capital | Double-click the building or press B |
| Inspect a citizen or building | Left-click |
| Place a building | Pick it in Construction, then click suitable ground |
| Place several copies or plan a road | Shift-click for repeated buildings. Click and drag with Road selected. Start or finish near a front entrance to snap onto its approach |
| Pave a connected road route | Select workers and right-click one segment. They continue along connected queued sections and stop when the route is complete |
| Designate a housing area | Click **Housing area** and drag a rectangle. Turn on **Auto housing** to let residents build within it |
| Fortify a settlement | Drag walls, assign builders, and place gates for friendly traffic. Select a gate to lock or reopen it |
| Cancel placement or open the pause menu | Esc |
| Pause, resume, or change speed | Space or 0–4. 1 is normal, 2 is double, and 3 or 4 is quadruple |
| Select a company or work crew | Drag a box around units and workers. Shift adds to the selection |
| Order workers | Right-click an unfinished building to build, a resource to gather, or walkable ground to move. X releases manual orders |
| Toggle sound effects | Use **Mute sound effects** or **Unmute sound effects** in the pause menu |
| Toggle the soundtrack | Use **Mute music** or **Unmute music** in the title screen or pause menu |
| Move, attack-move, hold | Right-click to move. T then click for attack-move. H holds position |
| Change formation | F cycles line, column, and wedge |
| Read territorial ownership | M toggles the political view. Click or drag the minimap to pan |
| Inspect nations | N or **Nations** shows flags, leaders, succession, traits and tax limits. **Locate capital** moves the camera |
| Save or load | Use the pause menu. F5 saves the active campaign |

The campaign uses one local save slot at **%APPDATA%\Godot\app_userdata\SOVEREIGN\sovereign-campaign.json**. The title screen can load that slot when it exists.

Workers and soldiers compare predicted travel time on normal ground and completed pavement. They can take a longer road route when it saves time, and replan while travelling when the paved network changes. A connected entrance adds a short paved approach to the building's front door.

## Custom nations

- Select one of the three nation slots. Set its name, motto, territorial colour, and flag. Choose from six flag patterns, set an accent colour, or use **Import flag…** to select a PNG, JPG, JPEG, or WebP image. Imports support files up to 16 MB and scale to a maximum of 480 pixels on the longest side.
- Choose from 12 governments and up to two traits from its list. Each government has two exclusive traits and several compatible shared traits. The effects pane shows the combined economic, civic, and military adjustments.
- A leader is selected from living citizens at campaign start. A monarchy passes to an eligible child, then a member of the ruling house. A parliamentary republic uses household delegates, a citizen assembly draws by lot, and other governments use rules such as guild elections, clan rotation, or officer appointment. The Nations screen shows who's in office and when the next term begins.
- The three starting nations are always in **Saved nations**. Click **Use** to apply one or save your own design with **Save as preset**. The custom library lives in **nation-presets.json** beside the campaign save.
- Presets and campaign saves embed imported flags. Version 1 campaigns reopen under the Neutral Charter with their original rates. Version 2 campaigns keep their chosen governments and traits and receive leaders on load.

## Verification

    dotnet run --project .\Tests\SimulationChecks.csproj
    dotnet build .\Sovereign.csproj
    & $godot --headless --path . -- --smoke

The simulation checks cover 53 world seeds, food and housing pressure, manual construction, navigation, separate farm storage, wall links, gate access, the Flag Bearer aura, and deterministic save continuation. Godot smoke checks cover housing designation, doorstep snapping, right-click orders, voiced acknowledgements, and the soundtrack. **Audio/** contains the original Sound foley, worker and soldier voices, and looping instrumental score.

The prototype has one campaign mode and save slot. Large-population performance, extended campaign balance, and Windows export packaging still need verification. See [ARCHITECTURE.md](ARCHITECTURE.md) and [ROADMAP.md](ROADMAP.md).
