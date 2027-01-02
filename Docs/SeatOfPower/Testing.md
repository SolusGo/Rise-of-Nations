# Verification and continuation

Run these commands from the repository root with the existing .NET 8 SDK. The simulation runner links the actual Core sources. It needs no installed game. For an isolated run, copy Core, Data and Tests into a temporary directory and build there. Set APPDATA, LOCALAPPDATA, TEMP and TMP to empty directories in the scratch workspace. The portable SDK and package cache are under .tools.

```powershell
$env:DOTNET_ROOT = "$PWD\.tools\dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:NUGET_PACKAGES = "$PWD\.tools\packages"
$env:DOTNET_CLI_HOME = "$PWD\.tools"
$env:DOTNET_PROCESSOR_COUNT = '1'
dotnet build Tests/SimulationChecks.csproj -c Release -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false
if ($LASTEXITCODE) { throw 'Build failed' }
$runner = 'Tests/bin/Release/net8.0/SimulationChecks.dll'
foreach ($name in 'seat-programmes','seat-briefings','seat-collections','seat-guild-payroll','seat-architects','seat-fleet','seat-guild-years','food-husbandry',
    'seat-hold','seat-highlands-campaigns','seat-frontier-campaigns',
    'seat-registry','seat-records','seat-ministry-campaigns','seat-commons-campaigns',
         'seat-districts','seat-civic-cases','seat-ballot-cases','seat-community-cases',
    'seat-district-campaigns','seat-ballot-campaigns','seat-handovers','seat-patrician','seat-prerogative','seat-regency','seat-dynastic',
    'seat-standard','seat-votive','seat-house','seat-palace','seat-court-campaigns',
    'seat-payroll-rules','seat-elective','seat-royal','seat-fiscal-ai','seat-payroll','seat-recovery','administration','ages-ai','ages-integration','ages-identity',
    'seat-envoys','seat-coalitions','seat-transfer','seat-crisis','seat-tasks','seat-executive','seat-legacy',
    'seat-evolution','seat-republic','seat-attention','seat-dynasty','governments','seat-season','seat-endurance','seat-generations','seat-exam',
    'seat-education','seat-health','seat-agrarian','seat-harvest',
    'seat-works','seat-workshop','seat-transit','seat-network',
    'seat-league','seat-athletics','seat-sports','seat-gaming',
    'seat-games','seat-arts','seat-entertainment','seat-media',
    'seat-culinary','seat-hospitality','seat-outlaw','seat-exile',
    'seat-secret','seat-nomad','seat-maritime','seat-ecology',
    'seat-revolution','seat-utopia','seat-dystopia','seat-fantasy',
    'seat-realm','seat-stellar','seat-future','seat-origin',
    'seat-characters','seat-persona','seat-internet','seat-hobby',
    'seat-experiment','seat-absurd','seat-personal-track','seat-science',
    'seat-finance','seat-laboratory','political-transition','seat',
    'seat-corporate','seat-mandate','seat-collective','seat-kin',
    'seat-feudal','seat-synod','seat-faith','seat-legion',
    'seat-defence','seat-enterprise','seat-commerce','seat-venture',
    'seat-matrix','seat-leadership','seat-projects','seat-competition',
    'seat-adventure','seat-events','town-governments','demolition',
    'tactical','food-wild','presets','company-routes','family-crossings',
    'battlefield','food-industry','expanded-worlds','food-districts',
    'naval-orders','command-edges','workplaces','command-memory','coalition-wars',
    'ai-levies','field-command','food-field','field-weapons','living-world','allied-relief') {
    if ($name -eq 'seat-matrix') {
        $matrix = dotnet $runner "--$name"
        if ($LASTEXITCODE) { throw "Failed $name" }
        $matrix | Select-Object -First 3
        if ($matrix.Count -gt 4) {
            $matrix | Select-Object -Skip 3
            throw "At least one founding position had no immediate decision"
        }
    } else {
        dotnet $runner "--$name"
        if ($LASTEXITCODE) { throw "Failed $name" }
    }
}
$branches = dotnet $runner --seat-branches
if ($LASTEXITCODE -or $branches.Count -ne 766) { throw 'Incomplete founding choices' }
$branches | Set-Content -Encoding utf8 Docs/SeatOfPower/OpeningBranches01722.csv
$worlds = dotnet $runner --seat-audit
if ($LASTEXITCODE) { throw 'Year audit failed' }
$audit = @($worlds | Where-Object { $_.StartsWith('AUDIT ') } | ForEach-Object { $_.Substring(6) })
if ($audit.Count -ne 766) { throw 'Incomplete data' }
$audit | Set-Content -Encoding utf8 Docs/SeatOfPower/CampaignAudit.csv
$worlds | Select-Object -Last 2
$report = dotnet $runner --seat-coverage
if ($LASTEXITCODE -or $report.Count -ne 766) { throw 'Coverage run incomplete' }
$report | Set-Content -Encoding utf8 Docs/SeatOfPower/Coverage.csv
```

Use the Windows Desktop preset in the existing Godot .NET 4.4.1 editor. In an isolated staging directory include the same Core, View, Data, Audio, scenes and resource imports as the original project. Keep development packages in new versioned locations. Keep the original export template directory available to the editor. Run the resulting console executable with a disposable profile for `--headless --audio-driver Dummy -- --smoke`. Check its log for both a success message and errors. A package must include the console and graphical executables, pack, Sovereign.dll, GodotSharp.dll, coreclr.dll and runtime settings. Match exported input hashes against working sources. The C# compiler can fail while the exporter still produces a pack and executable. Do not rely on export exit status alone.

## 0.18.20 Windows release

[Play 0.18.20](../../Play%20SOVEREIGN%200.18.20.cmd) applies the [automatic delivery limits](Playing.md#deliveries-to-production-buildings) to existing and new campaigns. It keeps save format 31.

Godot 4.4.1 .NET exported the Windows x64 build from 1,863 matching inputs. The pack contains 1,472 resources. The three JSON files, four shaders and 18 music streams matched their staged assets. All 189 installed files matched the export byte for byte.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.20-Windows-x64.zip | `1A2909F15665A41D23D6889FFF41DE64EF625DD15DD748137032CB7A9B0ED4F4` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `588640372E22824E3F29900390F6D5BC1F97071153D770E3F960FFE63C403BF4` |
| Sovereign.dll | `F96FCBFC085FF6BBAADCF885895B1E5E20249F7F3AA73501E864F6691E8E1D2F` |

### Delivery rules and save compatibility

* `Tests/SimulationChecks.csproj` with `--freight-routes` covered both inventory modes, a partial arrival, a full receiver, an older platform load, ingredient reserves, finished goods, idle workers, dedicated haulers, manual freight and a production line change while loaded. The tests checked stock conservation and identical continuation after a reload.
* A staffed Steel Foundry in an isolated local campaign ran for 195 simulation seconds with redistribution enabled. Using idle workers, it made 16 batches (64 steel). With two dedicated haulers it made 17 batches (68 steel). Both runs delivered output to the Town Hall, accounted for all steel in storage and in transit, and peaked at 10 iron and 6 fuel. No other inputs arrived.
* Three test saves written by 0.18.19 had a wood delivery bound for a Steel Foundry. The shared harvest, local harvest and loaded warehouse trip all found a suitable store in 0.18.20. Stored stone, priorities, staffing settings and carried wood survived the upgrade. Replaying each test from a new save produced identical campaign data.
* `Tests/Measure-SeatCarryover.ps1 -From 0.18.19 -To 0.18.20` checked four campaigns through the next dawn. `Tests/Measure-NationLibrary.ps1 -Build 0.18.20` verified shared designs. An additional seven-wood delivery in each inventory mode reached a newly prioritised warehouse exactly once after a reload.
* The administration, workplace, construction, rally, food industry, industrial fuel, station link, research freight, grain partner and foundation checks passed.
* The installed EXE passed `--smoke` with `--storage-check`, `--auto-work-check`, `--rally-check` and `--workplace-check` individually. The Storage panel accepted iron and fuel for the standard foundry, disabled other inputs, showed the local caps and retained filters for inactive recipes.
* The full Windows `--smoke` suite passed, including all 748 district registers, campaign recovery, combat, formation orders, demolition and worker animation.

## 0.18.19 Windows release

[Play 0.18.19](../../Play%20SOVEREIGN%200.18.19.cmd) uses [smaller worker collision radii](Playing.md#worker-spacing) in new and existing campaigns. The save format remains at version 31.

Godot 4.4.1 .NET exported the Windows x64 build from 1,863 matching inputs. The pack contains 1,472 resources. Its three JSON files, four shaders and 18 music streams matched the staged assets. All 189 files extracted to `.tools/seat-01819-final` matched the export byte for byte.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.19-Windows-x64.zip | `936C9B0FFD30986525CA92581D1A205D52D32332815FBBFD0F30DE883BB36A5B` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `CC20476DA4822716E91D5F502AFA800820DE0A7EC86773C51276395941FED5FC` |
| Sovereign.dll | `0AA071FA76D8DE7DF33D3B0CA7E414AF4D792BD9F68F7F7A03EC1397A684B4F1` |

### Worker traffic and campaign continuity

* In the same 0.18.18 save, a hauler carrying four wood approached two workers standing 72 cm apart. On the first step the 0.18.18 hauler waited. The 0.18.19 hauler moved 72.5 cm straight ahead with the cargo intact.
* `--route-study` verified the entire crossing, including a reload. All 11,520 mixed worker and soldier traffic checks agreed with a full scan, both with and without cached results.
* The simulation suites for administration, workplaces, construction, freight routes, rallies, battlefields and foundations also passed. The mountain pass test uses the original terrain generator for its recorded coordinates. New campaigns keep their usual terrain.
* `Tests/Measure-SeatCarryover.ps1 -From 0.18.18 -To 0.18.19` verified orders, stocks, the following day and a new save in four campaigns. `Tests/Measure-NationLibrary.ps1 -Build 0.18.19` verified shared nations. With local inventories both on and off, a redirected delivery from the older build survived a reload and delivered exactly seven wood.
* The installed EXE passed the headless workplace, auto-work, rally, storage and input checks. The formation test confirmed immediate order receipt and deferred route assignment with 4,781 visible soldiers.
* The full Windows `--smoke` run passed, including all 748 district registers, campaign recovery, worker movement and animation, combat, formation controls and demolition.

## 0.18.18 Windows release

[Play 0.18.18](../../Play%20SOVEREIGN%200.18.18.cmd) uses the standard campaign library. [Military uniforms](Playing.md#military-uniforms) are drawn from data already in version 31 saves.

Godot 4.4.1 .NET exported the Windows x64 build from 1,863 matching inputs. The pack contains 1,472 resources. The checks compared the three JSON files, four shaders and 18 music streams to the staged assets. All 189 files extracted to `.tools/seat-01818-final` matched the export byte for byte.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.18-Windows-x64.zip | `7D67EC9808EF6ED47D23A4758BF9F7A19645609D488DADF5EFB9F9C58368BB52` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `3D80259CBCB333E2378D45F699DEBB74BAFEE24520C54A98640101ADD1D58134` |
| Sovereign.dll | `7594D8B06CA7423E760514882917042D9ADB4226E10F87A0804171E9CCC91354` |

### Uniforms and campaign continuity

* `--smoke --uniform-check` compared all eight roles at map, normal and close detail. It checked 765 government patterns across 16 ages, a mid-game change of government and age, the classic campaign fallback and identical save data before and after drawing. Close coats and headgear used at most 736 and 316 triangles respectively. Map models used at most 56 triangles.
* `--smoke --scenery-check` exercised all four detail levels. The four packed formation rigs retained 452 vertices and 632 triangles combined. `--smoke --input-only` verified the pose buffers and command path with 4,781 visible soldiers.
* `--render-check --uniform-check --showcase --era=3 --dress-government=Monarchy` produced the [Bronze Age lineup](../Graphics/regiments-bronze.jpg). Compare the [Space Age lineup](../Graphics/regiments-space.jpg) using `--era=15 --dress-government=Directorate`.
* `--render-check --command-check --field-uniforms` exercised mounted reaction, special weapons, officers, a shield transition, signals, gun loading, projectiles and pause. It verified unchanged simulation data and complete effects cleanup without moving the desktop pointer.
* `Tests/Measure-MilitaryCarryover.ps1` made four 0.18.17 campaigns with all eight roles, a veteran infantryman and a mounted scout. Two late campaigns also used plated armour. Saves from both releases matched byte for byte after loading and again after saving, reloading and advancing five seconds. Coverage included classic campaigns and ages 3, 9 and 16. The installed Windows renderer then loaded each legacy save, ran at 4× for at least 160 ticks and completed a camera path with no synthetic input left pending.
* `Tests/Measure-SeatCarryover.ps1 -From 0.18.17 -To 0.18.18` verified orders, stocks and the following day in four campaigns. `Tests/Measure-NationLibrary.ps1 -Build 0.18.18` checked the shared nation library. The installed build also passed `--smoke --storage-check`. In both inventory modes an old delivery was redirected, saved and reloaded, and the worker delivered seven wood exactly once.
* The complete Windows `--smoke` suite passed, including all 748 district registers, saved campaigns, combat, formation controls, worker animation and demolition.

### Windows battle comparison

These runs used the same Radeon RX 5700 XT, 1440×900 window, High preset, VSync off and a 60 FPS limit. The game ran two 2,500-soldier armies at 4× with synthetic pointer events. The camera path ran for 14 seconds and the battle with 300 soldiers selected for 22 seconds. Input time measures synthetic input to the committed draw. It excludes physical mouse and display latency.

| Scenario | Build | FPS | 4× speed | Frame p95 | Slowest frame | Input p95 | Peak draw calls |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Zoom | 0.18.17 A | 59.94 | 3.99× | 16.75 ms | 38.71 ms | 20.93 ms | 1,370 |
| Zoom | 0.18.17 B | 59.95 | 3.99× | 16.73 ms | 42.52 ms | 11.10 ms | 1,370 |
| Zoom | 0.18.18 release | 59.94 | 3.99× | 16.72 ms | 38.59 ms | 18.01 ms | 1,388 |
| Battle | 0.18.17 A | 59.98 | 3.99× | 18.84 ms | 37.46 ms | 21.54 ms | 1,141 |
| Battle | 0.18.17 B | 60.01 | 3.99× | 18.10 ms | 29.22 ms | 6.96 ms | 1,138 |
| Battle | 0.18.18 release | 60.01 | 3.99× | 17.68 ms | 27.97 ms | 7.02 ms | 1,152 |

The table compares two reference runs with the final export. Both release scenarios reached 5,005 visible people and finished with no pending input. More distinct silhouettes added up to 18 peak draw calls in these comparisons. Frame rates stayed near the cap. Timing varies with background load and the cap limits what can be inferred about unused GPU capacity. An earlier 0.18.17 run during development averaged 50 FPS on the camera path and 41 FPS in battle.

## 0.18.17 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.17](../../Play%20SOVEREIGN%200.18.17.cmd) use the standard campaign library and save format 31. [Storage guide](Playing.md#storage-priority)

The Godot 4.4.1 .NET Windows x64 export matched 1,860 project inputs. The 1,469-resource pack matched all 18 music streams, three JSON files and four shaders checked against those inputs. Extracting the ZIP to `.tools/seat-01817-final` reproduced all 189 exported files byte for byte.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.17-Windows-x64.zip | `3B867EE286BA85F769B8B9084676D18310A605C56153AE68BCC451FBF1DB4F3F` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `E53772316D24F48CDDC1B0DC37AD0B3B439D7734E3146E444B0A0BE9E6E3ACDC` |
| Sovereign.dll | `21E81C575DC3E98F0269FE0020AC04418667772F8936FC056D9C708F1D7F429C` |

These checks used disposable profiles and synthetic campaigns.

* The full Windows `--smoke` suite passed, including all 748 district registers, Auto Work, campaign saves, formation orders, demolition, spectator controls and music.
* Both the export and the extracted EXE passed `--smoke --storage-check`. In shared and local modes, automatically assigned farm workers chose the Critical warehouse. Other cases covered changing orders while walking, filters, closed platforms, a one-unit cap, split wood and food loads, stock conservation, reserves, excess, idle and dedicated haulers, saving in transit, demolition and the menu controls.
* The installed EXE passed `--smoke --auto-work-check`. The `--render-check --storage-check` and `--render-check --storage-check --shared` captures showed the correct options for each inventory mode at 1280×720. All eight resources fit in the [local inventory panel](../Graphics/storage-priority.jpg).
* The simulation runner passed `--freight-routes`, `--construction`, `--demolition`, `--workplaces`, `--research-freight`, `--food-husbandry`, `--seat-culinary`, `--forestry` and `--administration`. Checks included competing warehouses, pausing dispatch, protected orders, inaccessible islands, closed perimeter walls and a posted worker walking clear of a new wall. The terrain tests check both grade limits. A recorded scout route uses its original terrain.
* `Tests/Measure-NationLibrary.ps1 -Build 0.18.17` verified shared nations. `Tests/Measure-SeatCarryover.ps1 -From 0.18.16 -To 0.18.17` loaded, advanced and resaved four old campaigns. In both inventory modes an additional 0.18.16 save with a delivery in progress was redirected to the new priority store, saved and reloaded. Each worker delivered exactly seven wood and both continuations matched.

## 0.18.16 Windows release

[Play 0.18.16](../../Play%20SOVEREIGN%200.18.16.cmd) uses the standard campaign library and save format 31.

The Godot 4.4.1 .NET Windows x64 export matched 1,856 project inputs. All 18 music streams, three JSON files and four shaders in the 1,465-resource pack matched the build inputs. Extracting the ZIP to `.tools/seat-01816-final` reproduced all 189 exported files byte for byte.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.16-Windows-x64.zip | `F298AC8F7DB8455F947CD8C87861D902FFD022FF656B9A65CB1771DD5F3AEAF7` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `21DD29D63CF270A9ED77F44033B93CF2305FC78C0B0499C96645CA45231EC7DC` |
| Sovereign.dll | `3C451D40E0465C01D6B1FB8B3D31937B16B0885C9437C97A9659B7F0FA16E3E2` |

The following checks used disposable profiles, synthetic campaigns and silent audio output.

* `--smoke --sound-check` exercised the three presets, removal of the current song, single-track protection, saving a custom playlist, cancelling changes, mute, volume and battlefield sound controls.
* `--smoke --scenery-check` verified both nine-track rotations, the combined shuffle, queue changes during preloading, fallback when all IDs are unknown, and automatic crossfades.
* `--render-check --opening --sound-mix --playlist` captured the [installed playlist](../Graphics/forest-playlist.jpg). All 18 choices and the save button fit at 1280×720.
* Forest lo-fi totals 1,361.20 seconds before crossfades. The mixer registered audio at the opening and midpoint of every new piece. A profile with no playlist kept its 50% level. On restart with two selected tracks at that level, **Where Fireflies Sleep** began at 153.16 seconds of **The Hidden Glade** (157 seconds). Both players contributed to the transition.
* `Tests/Measure-NationLibrary.ps1 -Build 0.18.16` verified the shared library. `Tests/Measure-SeatCarryover.ps1 -From 0.18.15 -To 0.18.16` loaded, advanced and resaved four campaigns.
* The full `--smoke` suite passed, including music controls, campaign loading, all 748 district registers, construction, formation orders and spectator controls.

## 0.18.15 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.15](../../Play%20SOVEREIGN%200.18.15.cmd) use the standard campaign library and save format 31.

The Godot 4.4.1 .NET Windows x64 export matched 1,838 source inputs. The pack contains 1,447 resources. All nine imported music streams, three JSON files and four shaders matched the build inputs. Extracting the ZIP to `.tools/seat-01815-final` reproduced all 189 exported files byte for byte.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.15-Windows-x64.zip | `C13A216277372F8F99F0D2A660CD6EC97978F3176ED36BD2EEB6E394CAC5A667` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `9F56CC79EAF620479C6D229D362C39EF646D003A51F179C09D60A58C40B95156` |
| Sovereign.dll | `858D06AC9150CF9435ABE5B5A93987AA36A7B161332101EB743433EBAB9F60AD` |

Verification used isolated profiles and synthetic campaigns.

* The full `--smoke` run passed, including 748 district registers, the **Next track** control and title, music mute state, saved sound levels, campaign controls and government navigation.
* `--smoke --scenery-check --architecture-check` checked cached light positions and mesh detail, including 2,280 models across 57 architectural styles. The music test played a full rotation of nine distinct entries by skipping between tracks, muted and resumed during fades, then triggered an automatic transition near the end of a track.
* The nine pieces total 1,277.24 seconds before crossfades. Godot’s mixer registered audio at the start and midpoint of each packaged piece with the dummy output driver. During uninterrupted title screen playback in the installed EXE, **Copper and Linen** started at 139.6 seconds of **Harvest Tables** (143.5 seconds). Both players contributed to the fade and the new track reached the default −9 dB level.
* `--render-check --night --era=1 --close-capital` captured the [round Town Hall](../Graphics/round-hall-night.jpg). Close views of the Age 5 and Age 14 halls showed the lights within their window frames. `--render-check --sound-mix --opening` showed the title and **Next track** at 1280×720.
* `--smoke --workplace-check` verified the indoor work indicator and age research. `--smoke --input-only` checked camera controls, unit selection and orders with 4,781 visible units.
* `Tests/Measure-NationLibrary.ps1 -Build 0.18.15` verified the shared library. `Tests/Measure-SeatCarryover.ps1 -From 0.18.14 -To 0.18.15` loaded, advanced and resaved four campaigns.

## 0.18.14 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.14](../../Play%20SOVEREIGN%200.18.14.cmd) use the standard campaign library and save format 31.

The Godot 4.4.1 .NET Windows x64 export matched 1,822 source inputs. The pack contains 1,431 resources. All three packaged JSON files and four shaders matched their sources. All 189 installed files in `.tools/seat-01814-final` matched the ZIP.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.14-Windows-x64.zip | `82CCFCC88D697FEA750E45FB068634667A20A41BE7336F301C42C79DC2FFB68F` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `B7836174AFD1132C4DC82CAB4F17006023F7E18A03253C3048FA6750F9A18BC7` |
| Sovereign.dll | `DE91785C40E857F7973DF3CA8FCAA3783797D0B390FA253FE2D8AA41FCCC9D48` |

Verification used isolated profiles and synthetic campaigns.

* `dotnet $runner --presets` started and reloaded all 103 built-in nations in Timeless and Ages of Humanity. Each has two government signatures and two shared traditions. All 100 non-founding presets also activate a shared synergy.
* The general simulation suite, `--governments` and `--forestry` passed. The nation picker verified all 103 entries, thumbnails, search and selection. Campaign setup recalled saved choices.
* The complete Windows smoke run passed, including 748 district registers, all 765 government cards, trait controls, campaign navigation and input.
* A comparison using the installed 0.18.13 and 0.18.14 builds loaded, advanced and resaved campaigns for every built-in nation in both modes. All 206 old profiles kept the original two choices. New profiles kept those same first two choices, added two more and matched all other profile fields.
* `Tests/Measure-NationLibrary.ps1 -Build 0.18.14` verified the shared library. `Tests/Measure-SeatCarryover.ps1 -From 0.18.13 -To 0.18.14` advanced and resaved four older campaigns.

## 0.18.13 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.13](../../Play%20SOVEREIGN%200.18.13.cmd) use the standard campaign library and save format 31. Existing worlds retain their terrain and movement limits.

The Godot 4.4.1 .NET Windows x64 export matched 1,822 source inputs. The pack contains 1,431 resources. All three packaged JSON files and four shaders matched their sources. All 189 installed files in `.tools/seat-01813-final` matched the ZIP.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.13-Windows-x64.zip | `B465460EDC04CB34B84572EFDF3670B6ED0D1EA411BCAC4EDDE839E379602BA7` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `BAF75D037C3D0503F1F5EBD1C6F8B7BCC009B0ED60AE78ECEBA608CEBB33F3C4` |
| Sovereign.dll | `276999BECECE990F6C321C4B5B4A008CE9FC2831EEF5140791FD9FD1D8648465` |

Windows verification used temporary profiles and synthetic campaigns.

* The installed game passed Tree Farm placement, resetting and moving the planting area, planting, growth and cutting. The render checks captured each stage at 1280 × 720 and 1440 × 900.
* Other checks covered construction, batch upgrades, Auto work, indoor workers, age research, scenery, campaign setup, flags, worker rallies, scout packs and input for large formations.
* The full Windows smoke run verified 748 district registers, government decisions, campaign navigation, demolition and checkpoint import.
* `Tests/Measure-NationLibrary.ps1 -Build 0.18.13` checked shared designs and flags. `Tests/Measure-SeatCarryover.ps1 -From 0.18.12 -To 0.18.13` checked paid orders, stock, the next dawn and saving again in four older campaigns.
* `Tests/Measure-SeatMigration.ps1 -From 0.18.12 -To 0.18.13` advanced and reloaded 39 worlds covering 765 governments and 1,530 traits. All 26,775 named adjustments matched. The preview host reads the balance and nation files from each build’s own resource pack so older builds can create saves with their original rules.

### Forestry and terrain checks

* Run `dotnet $runner --forestry` to compare tree density with the previous generation on seed 42, test all four geographies and check that a scout reaches its destination by going around an impassable ridge. The AI scenario starts with a depleted camp and requires a staffed Tree Farm to restore harvestable trees.
* The same check follows individual cuts, delivery, exhaustion, construction, planting, growth and logging the replacement grove. It runs with both inventory systems, both food models and with and without Ages. A separate reload checks a campaign without the new relief setting.
* `--expanded-worlds` checks all map sizes, initial resources, docks and island separation. `--pacing-checks` compares terrain shortcuts to direct height and slope samples.
* In an isolated Windows profile, run `--smoke --forestry-check` for planting controls. Use `--render-check --command-check --forestry-check --output=<path>.jpg` to capture the designated area, young trees, felled tree and regrowth.

## 0.18.12 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.12](../../Play%20SOVEREIGN%200.18.12.cmd) use the standard campaign library. Save format 31 is unchanged.

The Godot 4.4.1 .NET Windows x64 export matched 1,821 source inputs. The pack contains 1,430 resources. All 189 installed files in `.tools/seat-01812-final` matched the ZIP.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.12-Windows-x64.zip | `DE492D8D0E51DC9EBC1AE719F413B5B2A528B9142A0AF1C757B4DB00D4BC316E` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `242FF0C8FB5097C7D3F77C0BEBA973713169D9332ED8027D4686A4313F717E4F` |
| Sovereign.dll | `8C688760B6450E11665E3D6019E425B95FE5DF9B5E08F2FAB013F9A1B3275398` |

Verification used temporary profiles and synthetic campaigns.

* `--smoke --setup-check` checked fully transparent, translucent and opaque pixels, thumbnails, the original PNG and campaign setup recall.
* `--smoke --rally-check` checked setting, pausing, resuming and clearing a civic flag and supplying scouts in a mixed selection. Both this and the setup check also ran with `--render-check --command-check` at 1280 × 720 and 1440 × 900.
* The simulation runner's `--rallies` check covered idle workers, held workers, Auto work during travel, retargeting and reload with shared and local stores. It checked scout pack limits, partial refills, emergency reserves and daily meals with both Classic and detailed food.
* Other checks covered construction, upgrades, indoor work, research, command queues, input, scenery, overview reports, housing, field supply, administration, demolition, military and naval rallies. The campaign interface passed at both resolutions, including 110% UI scale.
* `Tests/Measure-NationLibrary.ps1 -Build 0.18.12` checked shared designs and flags. `Tests/Measure-SeatCarryover.ps1 -From 0.18.11 -To 0.18.12` loaded four campaigns, advanced to the next dawn and saved each again.
* The full Windows smoke run checked 748 district registers, government controls and campaign navigation.

## 0.18.11 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.11](../../Play%20SOVEREIGN%200.18.11.cmd) use the standard campaign library. The designer keeps one local setup independently of campaign saves and the shared nation library. Save format 31 is unchanged.

The Godot 4.4.1 .NET Windows x64 export matched 1,819 source inputs. All 189 files matched the ZIP after extraction and installation in `.tools/seat-01811-final`. The pack contains 1,428 resources. All four shaders and the imported campaign theme matched their source files.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.11-Windows-x64.zip | `08283C0C527F901E18EC2A501A26EFDEF798F77BACA75D179D58BD5EB88F2DEF` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `E156CCA59BBC37DF267306E5F91CD9B0ADB1932DC63D6AFE493290C9EF2DAFF3` |
| Sovereign.dll | `862D70F956B9D4A0F44EDD0C88F78CD8D79CF753BC674735B6B80EBEBFC2C42C` |

Verification used temporary profiles and synthetic campaigns.

* The full Godot `--smoke` run passed all 748 district registers, preset reuse, save and checkpoint operations, diplomacy, input and demolition checks.
* `--smoke --setup-check` and `--render-check --command-check --setup-check` covered text seeds, imported flags, original and expanded maps, rivals, progression, food, spectator and victory settings. They also checked Defaults, Last setup, cancellation, rejected starts, one-off campaigns and damaged or incompatible settings.
* A fresh Windows process read the setup from a separate test campaign. Opening the designer restored seed 42, Timeless progression, three nations and the custom flag. The setup file stayed byte-for-byte identical.
* `--render-check --command-check --construction-check` verified right-click pinning, selection, catalogue synchronisation and save reload. A manually staffed wall run and a waiting house verified project counts and the waiting filter.
* The campaign interface passed at 1440 × 900 and 1280 × 720, including 110% UI scale. Other checks covered command queues, overview reports, housing, viewport input, Auto work, upgrades, indoor work, research, scenery, construction, workplaces, command edges and demolition.
* `Tests/Measure-NationLibrary.ps1 -Build 0.18.11` checked shared designs and flags. `Tests/Measure-SeatCarryover.ps1 -From 0.18.10 -To 0.18.11` verified four synthetic campaigns through the next day and a new save.

## 0.18.10 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.10](../../Play%20SOVEREIGN%200.18.10.cmd) open the standard campaign library. Save format 31 is unchanged.

The Windows x64 export used Godot 4.4.1 .NET. All 1,817 project inputs matched the source checkout. All 189 files matched after ZIP extraction and installation in `.tools/seat-01810-final`. The resource pack contains 1,426 entries. The four graphics shaders and the imported campaign theme matched their sources.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.10-Windows-x64.zip | `815607D82C23B29BC7F0BB476BD939E7ED9F031E5A4B160050D4AA7AFC2C7ED1` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `1F30CA4050B377EE2F7636774DEFA6E9CC20678A80EEA33CF276A1F3E8B40B90` |
| Sovereign.dll | `E7F774F651D5B22690418C99F5865EEBABC1F7E91A44E7AD1F344DB7065F333D` |

The installed Windows build passed these checks with temporary profiles.

* `--render-check --command-check --interface-check` verified the designer, campaign HUD, collapsible panels, resource clicks, filters, pause and spectator controls at 1440 × 900 and 1280 × 720, including 110% interface scale.
* `--render-check --command-check --construction-check` checked 105 inventory entries, stock searches, wall placement, site selection, priority, filtering and cancellation. The separate command check covered selection, orders, workplace, rally and queue controls.
* `--render-check --overview-check` checked 500 reports, duplicate names, keyboard scrolling, acknowledgement and multilingual search. `--housing-check` checked Food and hunting clicks, placement and both inventory modes.
* Targeted headless checks covered construction, upgrade crews, indoor work, age research, input, formation buffers and scenery. The simulation runner passed `--construction`, `--workplaces`, `--command-edges` and `--demolition`.

## 0.18.9 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.9](../../Play%20SOVEREIGN%200.18.9.cmd) open the standard campaign library. The game keeps save format 31.

The Godot 4.4.1 .NET export used 1,814 verified project inputs. All 189 files in the local Windows x64 archive matched the export after extraction and installation in `.tools/seat-0189-final`. The pack contains 1,423 resources. The four standalone graphics shaders and the imported music sample matched their sources.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.9-Windows-x64.zip | `8C78A24DB26E4D33E3F1E99E3915C22FEE4EF1D7A71D60C3CF64981C7601E3E6` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `0915A59C3490013F0973E5CC8373616C02959499F0AFC4A9698307FD1AC0A4CF` |
| Sovereign.dll | `5F9DAA55603AB98389A597DCA858EBA277CC03585251683F80BD2EA91B883B9E` |

Targeted Windows checks ran in temporary profiles. The installed executable passed the following checks.

* `--smoke --auto-work-check` covered the inspector, nationwide selection, limited resources, skips, repeated orders, completion and single buildings. The crew tests covered house upgrades, local stores, reload, locks, pause, reserves and manual orders.
* `--render-check --command-check` exercised the command panels, batch staffing, rally placement, queues and inspection at 1440 × 900.
* `--smoke --workplace-check` covered indoor work and age research. `--smoke --input-only` covered viewport input, spectator controls and formation buffers with 4,781 visible units.
* `--smoke --scenery-check --architecture-check` covered all four detail settings and 2,280 models at both mesh detail levels.

Migration from the locally patched 0.18.8 installation passed for 765 governments in 39 worlds. All 26,775 named adjustments matched. Carryover checks for #191–194 verified paid orders, stock, the next dawn and a fresh save. Shared nation checks passed for flags, conflicts, edits, deletions, isolated profiles and damaged files.

## 0.18.8 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.8](../../Play%20SOVEREIGN%200.18.8.cmd) open the standard campaign library. The game keeps save format 31.

The Godot 4.4.1 .NET export used 1,814 verified project inputs. All 189 files in the local Windows x64 archive matched the export after extraction and installation in `.tools/seat-0188-final`. The pack contains 1,423 resources. The four standalone graphics shaders and the imported music sample matched their sources.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.8-Windows-x64.zip | `223A69EDF93734651F33C541CCDA07C1DFB4BDA04A4B7ECA87CF4EED005F56F7` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `2CA0F49E88EC42258EB3FB3B1175E626078725CBEB8F91932AA20C7C69693578` |
| Sovereign.dll | `BF3EBE2700CF1C120CFA453BDF3CC00A8D24A89FF4BE972F5F045C4D56A8C250` |

### Scenery and gameplay checks

The full game test passed, including 748 district registers, construction and repairs, all eight combat roles, worker animations, controls, spectator mode, save handling and demolition.

The installed game passed the scenery tests at all four detail levels. Additional checks covered 2,280 building models across 57 styles, five vessel types and the campaign music loop. The new checks cover the shared 512×512 rock texture, its mipmap levels, material coordinates and reuse of the scaffold mesh for repairs. The loading screen now submits an actual farm. The tests verify the furrows and check that two opening fields share a single wheat mesh. Indoor work, research, viewport input and formation tests passed. Of the 4,781 people visible in the formation test, 4,555 used simplified models and 226 used full detail.

The Windows renderer produced seven 1280×800 views at a fixed animation rate. The same campaign checkpoint showed the scaffolding, thatch and roads up close, from district height and in snow. The market showed stonework, grass and window lighting in daylight and at night. The remaining views covered the harbour and workers in the meadow.

The upgrade checks advanced and reloaded 39 generated worlds from 0.18.7, covering 765 governments and 1,530 distinct traits. All 26,775 named adjustments matched. Governments 191–194 retained paid orders and stock. Shared nation designs passed flag, conflict, editing, deletion and damaged library tests.

Both 960-tick campaign replays at 4× ended with the same state as 0.18.7, including the run with staggered input. The 320-tick battle at 4× also matched, with a peak of 5,003 people visible. See the [Windows measurements](Performance.md#0188-windows-release) for the real-time tests.

To repeat the release checks, use the disposable profile above. The campaign replays read a copied checkpoint in `.tools/pacing` or the file specified with `-Checkpoint`.

```powershell
$game = '.tools/seat-0188-final/SOVEREIGN.console.exe'
& $game --headless --audio-driver Dummy -- --smoke
& $game --headless --audio-driver Dummy -- --smoke --scenery-check --architecture-check
& $game --headless --audio-driver Dummy -- --smoke --workplace-check
& $game --headless --audio-driver Dummy -- --smoke --input-only
./Tests/Measure-SeatMigration.ps1 -From 0.18.7 -To 0.18.8
./Tests/Measure-SeatCarryover.ps1 -From 0.18.7 -To 0.18.8
./Tests/Measure-NationLibrary.ps1 -Build 0.18.8
./Tests/Measure-SeatReplay.ps1 -Build 0.18.8 -Trial battle -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.8 -Trial campaign -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.8 -Trial campaign -Speed 4 -Spread
```

## 0.18.7 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.7](../../Play%20SOVEREIGN%200.18.7.cmd) open the standard campaign library. The game keeps save format 31.

The Godot 4.4.1 .NET export used 1,814 verified project inputs. All 189 files in the local Windows x64 archive matched the export after extraction and installation in `.tools/seat-0187-final`. The pack contains 1,423 resources. The four standalone graphics shaders and the imported music sample matched their sources.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.7-Windows-x64.zip | `13FE476E006D9DF8391900EC4697AA946C25B5C2328E2D31B5080CD041DC9067` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `F2B68985527CAFAEB599687E9B3CF7EEB6F46A40550D62704818DB49D77054D8` |
| Sovereign.dll | `1214C7C4F88433462831B08033528FA5034EF425A0CD0BE245452152C8D65043` |

The exported game passed the full smoke test, including 765 government cards and decision previews, 748 district registers, worker animations, all eight combat roles, diplomacy, save handling, spectator controls and demolition.

The installed game passed the scenery checks, 2,280 building models in 57 styles, five vessel types, workplace and research checks, viewport input and formation checks. With 4,781 people visible in the formation test, 4,555 used simplified models and 226 used full detail. The four crowd meshes still total 452 vertices and 632 triangles.

With `--fixed-fps 60`, the 1280×800 citizen, soldier, battle and formation PNGs were byte-for-byte identical to 0.18.6. These captures use the in-game models at a matched animation time. To compare two installations, run the following checks in the disposable profile with both games closed.

```powershell
foreach ($build in '0186','0187') {
    $game = ".tools/seat-$build-final/SOVEREIGN.console.exe"
    foreach ($scene in 'work','levy','combat','portrait') {
        & $game --windowed --position '-7000,-4000' --resolution 1280x800 --fixed-fps 60 --audio-driver Dummy -- `
            --render-check --showcase "--$scene-detail" "--output=$($env:TEMP)/$build-$scene.png"
        if ($LASTEXITCODE) { throw "Capture failed for $build $scene" }
    }
}
foreach ($scene in 'work','levy','combat','portrait') {
    if ((Get-FileHash "$env:TEMP/0186-$scene.png").Hash -ne (Get-FileHash "$env:TEMP/0187-$scene.png").Hash) {
        throw "Image differs for $scene"
    }
}
```

The upgrade checks advanced and reloaded 39 generated worlds from 0.18.6, covering 765 governments and 1,530 distinct traits. All 26,775 named adjustments matched. Governments 191–194 retained paid orders and stock. Shared nation designs passed flag, conflict, editing, deletion and damaged library tests.

To repeat the release checks, use the disposable profile above. The campaign replays read a copied checkpoint in `.tools/pacing` or the file specified with `-Checkpoint`.

```powershell
$game = '.tools/seat-0187-final/SOVEREIGN.console.exe'
& $game --headless --audio-driver Dummy -- --smoke
& $game --headless --audio-driver Dummy -- --smoke --scenery-check --architecture-check
& $game --headless --audio-driver Dummy -- --smoke --workplace-check
& $game --headless --audio-driver Dummy -- --smoke --input-only
./Tests/Measure-SeatMigration.ps1 -From 0.18.6 -To 0.18.7
./Tests/Measure-SeatCarryover.ps1 -From 0.18.6 -To 0.18.7
./Tests/Measure-NationLibrary.ps1 -Build 0.18.7
./Tests/Measure-SeatReplay.ps1 -Build 0.18.7 -Trial battle -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.7 -Trial campaign -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.7 -Trial campaign -Speed 4 -Spread
```

The input checks cover thumbnail timing at different speeds, fractional day lengths and save rotation. With three and eight processors available to .NET, `--pacing-checks` verified independent snapshots of 3,100 citizens and 700 buildings, including reverse-order reads after mutating the live world.

At 4× the 320-tick battle matched the 0.18.6 result, with a peak of 5,003 citizens. Both 960-tick campaign runs ended with the same state as 0.18.6. See [Windows measurements](Performance.md#0187-windows-release) for first zoom, autosaves and large battles.

## 0.18.6 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.6](../../Play%20SOVEREIGN%200.18.6.cmd) open the standard campaign library. This version keeps save format 31.

The Godot 4.4.1 .NET export used 1,813 verified project inputs. All 189 files in the local Windows x64 archive matched the original export after extraction and installation in `.tools/seat-0186-final`. The pack contains 1,422 resources. The four standalone graphics shaders and the imported music sample matched their sources.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.6-Windows-x64.zip | `D28C7E1613A3BBF25FF66BEEA03A599257F8D90414CD9243D1F4874047CF4741` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `06842B4B60F821D8DBC727515CB8F5DCA0D9E2C7B559F44FE270AFDD28611BEF` |
| Sovereign.dll | `4A71B41202E6E6D257DA356F9CE1F514DEE4DDB844A725249D0F55D3B552DCC7` |

The scenery check validates the positions, normals, triangle indices and surface count of the new character meshes. It checks both levels of detail for eleven parts and cycles through all four graphics settings while comparing the serialized world. See [Windows performance](Performance.md#0186-windows-release) for frame times and replay results.

The graphical executable rendered five 1280×800 scenes. For a visual check, run the following commands in a disposable profile. The five scenes use in-game models, lighting and animations.

```powershell
$game = '.tools/seat-0186-final/SOVEREIGN.console.exe'
foreach ($scene in 'portrait','work','levy','combat','unit') {
    & $game --windowed --resolution 1280x800 --audio-driver Dummy -- --render-check --showcase "--$scene-detail" "--output=$PWD/$scene.png"
}
```

The complete export passed the headless smoke test, including 765 government cards and decision previews, 748 district registers, worker animations, all eight combat roles, diplomacy, save handling, spectator controls and demolition.

The installed game passed the scenery checks, 2,280 building models in 57 styles, five vessel types, workplace and research checks, viewport input and formation checks. With 4,781 people visible in the formation test, 4,555 used simplified models and 226 used full detail. The four crowd meshes still total 452 vertices and 632 triangles.

The upgrade checks advanced and reloaded 39 generated worlds from 0.18.5, covering 765 governments and 1,530 distinct traits. All 26,775 named adjustments matched. Governments 191–194 retained paid orders and stock. Shared nation designs passed flag, conflict, editing, deletion and damaged library tests.

To repeat the release checks, use the disposable profile above. The campaign replays read a copied checkpoint in `.tools/pacing` or the file specified with `-Checkpoint`.

```powershell
$game = '.tools/seat-0186-final/SOVEREIGN.console.exe'
& $game --headless --audio-driver Dummy -- --smoke
& $game --headless --audio-driver Dummy -- --smoke --scenery-check --architecture-check
& $game --headless --audio-driver Dummy -- --smoke --workplace-check
& $game --headless --audio-driver Dummy -- --smoke --input-only
./Tests/Measure-SeatMigration.ps1 -From 0.18.5 -To 0.18.6
./Tests/Measure-SeatCarryover.ps1 -From 0.18.5 -To 0.18.6
./Tests/Measure-NationLibrary.ps1 -Build 0.18.6
./Tests/Measure-SeatReplay.ps1 -Build 0.18.6 -Trial battle -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.6 -Trial campaign -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.6 -Trial campaign -Speed 4 -Spread
```

## 0.18.5 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and [Play 0.18.5](../../Play%20SOVEREIGN%200.18.5.cmd) use the standard campaign library and format 31. The [preview](../../Play%20SOVEREIGN%200.18.5%20Dev.cmd) keeps its own campaigns and settings.

Godot 4.4.1 .NET exported the Windows x64 package from 1,812 verified project inputs. All 189 files matched after extraction and installation in `.tools/seat-0185-final`. The game assembly matched the preview. Of 1,421 packed resources, only Godot's generated UID cache differed. The four shaders and the imported music sample matched their source files. The installed graphical executable rendered a 1280×800 market scene that matched the final preview pixel for pixel.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.5-Windows-x64.zip | `24FD15812A7B9E7A0136D676576E82CC5382F8952218C37EF13B40EE30F81E9C` |
| SOVEREIGN.exe | `00B78800DEF67EFEBF60AA3CDFB52C9F8D2DF89E5AD6096E95D7F8AA8A06606F` |
| SOVEREIGN.pck | `BEAC168686C72C0BD52C12BCFD78B885649210224E680B76F7CE9057891DD900` |
| Sovereign.dll | `C84CF0A3F62FA639169E33F548EF0258226150FF49A38C57DC5DA8C21385DF6B` |

The exported game passed the full headless smoke test. Coverage included 765 government cards and decision previews, 748 district registers, diplomacy, combat, save handling, spectator controls and demolition.

The installed game passed checks for 2,280 building designs across 57 styles, five ship types, the 130-second stereo loop and all four graphics settings. Zooming a field switched between 2,184 and 8,960 triangles on a single surface. Changing graphics quality preserved the simulation state. Indoor shifts, age research, viewport input, spectator controls and formation buffers also passed. See [graphics measurements and 4× replays](Performance.md#0185-windows-release).

The upgrade checks loaded 39 worlds from 0.18.4, advanced them a day and reloaded them. The results covered 765 governments and 1,530 distinct traits. All 26,775 named adjustments matched. Governments 191–194 retained paid orders and stock. Synthetic nation designs passed the flag, conflict, edit, deletion and damaged library tests.

To repeat these checks, use a disposable Windows profile. The two campaign replays require a copied trial checkpoint in `.tools/pacing` or a copy supplied with `-Checkpoint`.

```powershell
$game = '.tools/seat-0185-final/SOVEREIGN.console.exe'
& $game --headless --audio-driver Dummy -- --smoke
& $game --headless --audio-driver Dummy -- --smoke --scenery-check --architecture-check
& $game --headless --audio-driver Dummy -- --smoke --workplace-check
& $game --headless --audio-driver Dummy -- --smoke --input-only
./Tests/Measure-SeatMigration.ps1 -From 0.18.4 -To 0.18.5
./Tests/Measure-SeatCarryover.ps1 -From 0.18.4 -To 0.18.5
./Tests/Measure-NationLibrary.ps1 -Build 0.18.5
./Tests/Measure-SeatReplay.ps1 -Build 0.18.5 -Trial battle -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.5 -Trial campaign -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.5 -Trial campaign -Speed 4 -Spread
```

## 0.18.4 Windows release

[Play 0.18.4](../../Play%20SOVEREIGN%200.18.4.cmd) uses the regular campaign library. The [development build](../../Play%20SOVEREIGN%200.18.4%20Dev.cmd) retains its own campaigns and settings. Both use save format 31.

The Godot 4.4.1 .NET Windows x64 export used 1,800 verified project inputs. All 189 files matched after extraction from the local ZIP and installation in `.tools/seat-0184-final`. The assembly matches the tested preview. Of 1,413 packed resources, only Godot’s generated UID cache differed. The embedded music sample matched the imported recording.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.4-Windows-x64.zip | `E80BCE72F9E18F29BD6341A152D79D61126F832FBE3CABDCF65EC5DC4EB7B774` |
| SOVEREIGN.pck | `6695DC64B7E2B6C5099168DCF67E0833630331B3C219E9AE63E4CEF19DF9D57C` |
| Sovereign.dll | `4AF04192630D1EE464EB71F3A8FB4B3ABED7BE166B1969FACADF7CF7A8D3ED48` |

The full headless smoke test passed on the exported game, including 765 government entries, 748 district registers, diplomacy, checkpoint recovery, formation input and demolition.

The installed game verified the 130-second stereo loop, mute and resume, both detail levels on 2,280 building designs across 57 styles, all five vessel types and unchanged simulation state when switching graphics quality. Indoor shifts, research by age, viewport input, spectator controls and formation buffers passed. See [Windows graphics measurements](Performance.md#0184-windows-release).

Upgrading from 0.18.3 covered 39 generated worlds, 765 governments and 1,530 traits. All 26,775 named adjustments matched. Each world advanced a day and reloaded. Governments 191–194 retained paid orders and stock. The shared library checks used synthetic nation designs and tested flag data, conflicts, edits, deletion and recovery from damaged files.

Use a disposable profile for the Windows checks. For the two campaign replays, keep one copied trial checkpoint in `.tools/pacing` or pass the path to a copy with `-Checkpoint`.

```powershell
$game = '.tools/seat-0184-final/SOVEREIGN.console.exe'
& $game --headless --audio-driver Dummy -- --smoke
& $game --headless --audio-driver Dummy -- --smoke --scenery-check --architecture-check
& $game --headless --audio-driver Dummy -- --smoke --workplace-check
& $game --headless --audio-driver Dummy -- --smoke --input-only
./Tests/Measure-SeatMigration.ps1 -From 0.18.3 -To 0.18.4
./Tests/Measure-SeatCarryover.ps1 -From 0.18.3 -To 0.18.4
./Tests/Measure-NationLibrary.ps1 -Build 0.18.4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.4 -Trial battle -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.4 -Trial campaign -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.4 -Trial campaign -Speed 4 -Spread
```

## 0.18.3 Windows release

[Play 0.18.3](../../Play%20SOVEREIGN%200.18.3.cmd) opens `.tools/seat-0183-final` with the standard Windows profile. The [development launcher](../../Play%20SOVEREIGN%200.18.3%20Dev.cmd) keeps separate campaigns and settings. Save format 31 is unchanged. The ZIP stays local.

The Godot 4.4.1 .NET Windows x64 export used 1,797 verified project inputs. All 189 files matched after ZIP extraction and installation. The game assembly matches the 0.18.3 preview.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.3-Windows-x64.zip | `D8EB6EB857BF7A2DE4FA3A6782E310489304A2D34C087BF2A991ED0100533BAF` |
| Sovereign.dll | `0C7C02ECFF769AE4FF52E65099D88D1B8BDE342BF4856659DF74F8600B13FB24` |

The installed executable passed the indoor worker and research tree check. It selects a locked age, orders and cancels a full age, follows a worker to the town hall and checks the lamp in the drawing buffer. It also checks pause, reduced motion, selection and leaving work. The extracted game passed the input, spectator and formation checks. These tests run headlessly.

The full installed smoke test passed all 765 government cards and 748 district registers, campaign recovery, worker and combat animations, diplomacy, formation input and demolition. The [4× replays](Performance.md#0183-windows-release) also passed with the new movement rules.

The simulation checks covered all 16 ages and 281 discoveries, normal paid progression, saved queues, reloading a shift and walking past an occupied workplace. The packaged assembly contained all 154,951 bytes of the released Ages catalogue.

The upgrade test loaded 39 generated worlds from 0.18.2 covering 765 governments and 1,530 traits. All 26,775 named adjustments matched. Every world advanced one day and loaded again. Paid orders and stock for governments 191–194 survived the next dawn and another save. Shared nation tests covered flags, conflicts, edits, deletions and damaged files.

Run these commands in a disposable profile. The campaign replay uses a single copied trial checkpoint in `.tools/pacing` or a copy supplied with `-Checkpoint`.

```powershell
$game = '.tools/seat-0183-final'
& "$game/SOVEREIGN.console.exe" --headless --audio-driver Dummy -- --smoke
& "$game/SOVEREIGN.console.exe" --headless --audio-driver Dummy -- --smoke --workplace-check
& "$game/SOVEREIGN.console.exe" --headless --audio-driver Dummy -- --smoke --input-only
dotnet $runner --workplaces
dotnet $runner --ages-research
dotnet $runner --ages-catalog
dotnet $runner --ages-package "$game/data_Sovereign_windows_x86_64/Sovereign.dll"
./Tests/Measure-SeatMigration.ps1 -From 0.18.2 -To 0.18.3
./Tests/Measure-SeatCarryover.ps1 -From 0.18.2 -To 0.18.3
./Tests/Measure-NationLibrary.ps1 -Build 0.18.3
./Tests/Measure-SeatReplay.ps1 -Build 0.18.3 -Trial campaign -Speed 4
./Tests/Measure-SeatReplay.ps1 -Build 0.18.3 -Trial campaign -Speed 4 -Spread
./Tests/Measure-SeatReplay.ps1 -Build 0.18.3 -Trial battle -Speed 4
```

## 0.18.2 Windows release

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) and the [0.18.2 launcher](../../Play%20SOVEREIGN%200.18.2.cmd) open `.tools/seat-0182-final`. The release uses the regular Windows campaign library and save format 31. The preview still has its own settings and campaigns. Git tracks the launchers, source, assets, tests and reports. The ZIP stays local.

Godot 4.4.1 .NET and .NET 8 built the x64 release from 1,797 verified project files. All 189 installed files matched the export after ZIP extraction. The executable and game assembly match [preview H](Performance.md#preview-h-on-windows), which ran the live Windows tests. Only the resource pack changed. Of 1,410 entries, the project settings and Godot's generated identifier cache differed. The extracted application reported a 60 FPS cap with VSync off. A separate [override test](Playing.md#display-settings) enabled VSync while retaining the cap.

| File | SHA-256 |
| --- | --- |
| SOVEREIGN-0.18.2-Windows-x64.zip | `CDC070241891F3D980F20448C55C72A82FEA439126F6CBC8FF2F7D190BBC9B14` |
| Sovereign.dll | `1E5A8801E45CDB36B4D517ED0E3FC082FBDE9A1C17F7A0D9B63F0145AA9D76AE` |

The extracted game passed the viewport input, spectator HUD and formation checks. The installed 4× replays matched the reference saves after 960 campaign ticks and 320 battle ticks. All 11 dawn commands received feedback and completed. These checks ran headlessly. The [live frame and input measurements](LiveWindows0182h.csv) were collected on preview H.

Upgrading 39 generated 0.18.1 worlds covered 765 governments and 1,530 traits. All 26,775 named adjustments matched, and all worlds advanced one day and reloaded. Paid orders and inventory for #191–194 survived the next dawn and another save. Shared nation tests covered flags, conflicts, edits, deletions and damaged files in an isolated profile.

```powershell
./Tests/Measure-SeatMigration.ps1 -From 0.18.1 -To 0.18.2
./Tests/Measure-SeatCarryover.ps1 -From 0.18.1 -To 0.18.2
./Tests/Measure-NationLibrary.ps1 -Build 0.18.2
```

## 0.18.2 development checks

The 0.18.2 tests use the release installation. The `-UseVSync` comparison uses preview H, which has the same game assembly and starts with VSync on. For a manual comparison, set `SOVEREIGN_USE_VSYNC=1` before starting the 0.18.2 dev launcher. The [release setting](Playing.md#display-settings) is separate.

Use a copied checkpoint in `.tools/pacing` or pass `-Checkpoint` with the copy's path. Run the Windows measurements on an idle desktop. Compare the results with [the previous release](LiveWindows0181j.csv) at the same speed, resolution, detail and army size.

```powershell
dotnet $runner --pacing-checks
foreach ($speed in 1,2,4) {
    ./Tests/Measure-SeatReplay.ps1 -Build 0.18.2 -Trial campaign -Speed $speed -Spread
    ./Tests/Measure-SeatReplay.ps1 -Build 0.18.2 -Trial battle -Speed $speed -Spread
}
./Tests/Measure-Battlefield.ps1 -Build 0.18.2 -Pacing
./Tests/Measure-Battlefield.ps1 -Build 0.18.2 -Pacing -UseVSync
```

Preview H matched the expected final save in all six packaged viewport replays. Each speed completed 960 campaign ticks and 320 battle ticks. Of 1,200 input samples, 448 arrived during an update. All 33 dawn probes received feedback and completed their actions. The slowest dawn acknowledgement took 5.54 ms. These headless tests check event delivery and final state. See [Windows measurements](Performance.md) for frame and draw times.

The input checks press a reused portrait after its unit group changes and verify the current selection. The snapshot test captures 20 nations, 3,100 citizens and 700 buildings. It changes visibility, survey records, movement and buildings between captures, then reads the snapshots in reverse order. The first snapshot must still match a synchronous copy byte for byte.

Preview H passed the packaged viewport check for an artificial 635.6 ms frame. With 9.5 ticks already due, the 4× clock retained the entire interval. The first mouse movement received a frame, a second one could not defer the simulation again, and switching to 1× preserved all admitted work.

The casualty check processes 17 deaths continuously and again with two handoffs. It checks notice order, the resulting save, child eligibility, estate shares and the rounding remainder. The 120-second campaign and 40-second battle each matched the corresponding preview E save under all four schedules. The default suite and 19 distinct focused commands covered 36 engagements, all 765 transfers, the annual audit, 800,000 ground samples and 86,940 slope comparisons. All 765 rows of the annual audit matched [0.18.1](CampaignAudit0181.csv) exactly.

Two packaged viewport checks passed after the HUD fix. The input check replaces the player's HUD with a spectator HUD, requires the old HUD to be detached immediately and checks that the Log button and portrait list are cleared. The housing check mounts a spectator campaign after a player campaign, refreshes the HUD, switches observers and graphics presets, and compares saves. Treat any runtime exception as a failure even if a later check prints a success message.

The pacing checks cover the last job of a real suspended tick. A draw can reach the end of the work but must leave publication to the owner. The test compares the resulting save with an uninterrupted tick. A separate threaded test checks the order of notices, sounds and strikes.

The Windows report records the opening frames, the first twelve stalls over 50 ms, the slowest frame and a summary of intervals between draw signals. These intervals include work on the renderer thread and possible waits. They are not GPU timings. Times ending in `AtMs` start at the preceding frame signal. A value of −1 means that stage did not run during this frame. Pointer latency ends at the first completed draw of the updated scene. It excludes mouse hardware and display scanout.

### 0.18.2 simulation commands

The default suite and the following commands ran against the simulation sources in H. Use the isolated build directory for this part.

```powershell
dotnet $runner
if ($LASTEXITCODE) { throw 'Default simulation checks failed' }
foreach ($test in 'field-balance','field-command','field-weapons','battlefield','command-edges','command-memory',
                   'tactical','naval-orders','company-routes','food-field','freight-routes','demolition','capital-recovery',
                   'levies','workplaces','seat-transfer','seat-payroll-rules','pacing-checks','seat-audit') {
    dotnet $runner "--$test"
    if ($LASTEXITCODE) { throw "Failure in $test" }
}
```

To compare schedules, use the same checkpoint as the live test. The last line for each scenario should match across all four runs. The draw run also checks that orders and events stay on the owner thread.

```powershell
$checkpoint = @(Get-ChildItem -LiteralPath .tools/pacing -File -Filter '*.trial.json')
if ($checkpoint.Count -ne 1) { throw 'Select one isolated campaign checkpoint.' }
foreach ($mode in 'continuous','slice','budget','draw') {
    dotnet $runner --pacing $checkpoint[0].FullName 120 warm final $mode
    if ($LASTEXITCODE) { throw "Campaign replay failed in $mode mode" }
    dotnet $runner --pacing battle-2500 40 warm final $mode
    if ($LASTEXITCODE) { throw "Battle replay failed in $mode mode" }
}
```

## 0.18.1 Windows release

The Windows x64 package is `SOVEREIGN-0.18.1-Windows-x64.zip`. It installs in `.tools/seat-0181-final` and uses the standard Windows campaign library with save format 31. The development launcher retains its original profile. Git tracks source, assets, launchers, tests and reports. The ZIP is a local build artifact.

The release was rebuilt with Godot 4.4.1 .NET and .NET 8. All 189 installed files matched the staged export after ZIP extraction. The game assembly matches preview J, which ran the [live Windows comparison](Performance.md#live-windows-results). The only resource difference was Godot's generated cache of C# identifiers. Resource paths, scene data and all other packed files matched.

| File | SHA-256 |
| --- | --- |
| Windows x64 ZIP | `0FA45BDAE7AFFF59DAD3685E2C6344D49737B962D270411062E4DAA2927DFE62` |
| Sovereign.dll | `DDF98E6273E3E17B51774059F765E442C51E62332A5F3C4F21872BB11EA7C912` |

The 0.18.0 upgrade passed in 39 generated worlds with all 765 governments and 1,530 traits. All 26,775 named adjustments matched. Four paid orders at #191–194 survived the next dawn and a new save. The 0.15.6 upgrade passed in 32 worlds with 144 governments and 584 traits. The same four legacy trade adjustments differed as in the earlier compatibility checks. Shared nation tests covered flags, conflicts, edits, deletions and damaged files in an isolated profile.

```powershell
./Tests/Measure-SeatMigration.ps1 -From 0.18.0 -To 0.18.1
./Tests/Measure-SeatMigration.ps1 -From 0.15.6 -To 0.18.1
./Tests/Measure-SeatCarryover.ps1 -From 0.18.0 -To 0.18.1
./Tests/Measure-NationLibrary.ps1 -Build 0.18.1
```

### Simulation checks

Run the 0.18.1 checks against an isolated test profile. Leave player campaigns and the development profile untouched.

```powershell
dotnet $runner --pacing-checks
dotnet $runner --seat-payroll-rules
dotnet $runner --seat-recovery
dotnet $runner --seat-audit
dotnet $runner --food-districts
dotnet $runner --battlefield
./Tests/Measure-SeatRecovery.ps1 -Build 0.18.1
./Tests/Measure-SeatEarlyTrade.ps1 -Build 0.18.1 -Accounts -Nutrition -TrackMemory -Strategy Delegate -Years 20 -Seed 17263,17232
```

The recovery cohort comes from the earlier [annual audit](CampaignAudit.csv). Keep the original selection even when no government misses pay in the new year-one audit. The runs reload every twelve days. Compare seed, position, day-24 treasury to the nearest cent, missed paydays and national meal coverage with the corresponding annual result. The separate Windows checks use the shipped executable with a disposable test profile, dummy audio and a headless display.

### What passed in 0.18.1

Both the .NET 8 Release simulation runner and the Godot 4.4.1 ExportRelease build compiled with zero warnings or errors. The Windows export matched 1,797 staging inputs and passed the headless smoke test. Coverage included command receipts, input during held frames, the government catalogue, formation rendering, route dispatch, demolition and saves. The [economic report](FiscalAI.md#matched-campaign-results) compares the original annual, four-year and twenty-year cohorts. The local-store runs used the first Release runner. The subsequent changes concerned shared-store pay only.

Preview J passed the default gameplay suite and 28 focused checks. Those included 36 engagements, 765 transfers and every row of the [annual audit](CampaignAudit0181.csv). The 6,665 decisions included no missed paydays or national meal shortfalls in this audit. The checks used 941 simulation and test inputs verified against the workspace.

All four simulation modes produced the same final state as G for both the 960-tick campaign and the 320-tick battle. All four battle runs had 2,157 strikes and 140 military deaths. The terrain checks covered 86,940 slope comparisons and 800,000 additional route samples around capitals and tile boundaries. The snapshot test copied 3,100 citizens and 700 buildings at two different ticks, changed and removed live records, then read both snapshots in reverse order. An earlier comparison of 90,000 minimap markers across five image sizes found identical pixels.

A controlled draw test verifies that the simulation can reject private notices, distant deliveries hidden by fog and irrelevant combat cues before the main thread finishes its draw. It checks the order and thread of visible events, another subscriber that receives every event, switching the observed nation and spectator mode.

The full smoke test on J verified 748 district registers and 765 government cards, command receipts, demolition and formation buffers. The four packed meshes had 452 vertices and 632 triangles with valid indices and joint attributes. The packaged campaign and battle runs at 1×, 2× and 4× all reached their [reference states](PlayerSpeeds0181b.csv). Of 1,358 input samples in these six headless runs, 265 arrived during an update. All 31 dawn keys received both an acknowledgement and an action frame. The slowest acknowledgement took 9.40 ms. This covers receipt of a key only. The [live window measurements](Performance.md#live-windows-results) time motion through the completed draw.

The Windows checks default to `.tools/seat-0181-final`. Use a disposable JSON checkpoint on an idle desktop. The pacing check runs a 60-second campaign at 4×, a 45-second battle at 1× and a 22-second battle at 4×. Each battle starts with 5,000 soldiers and 300 selected. Each test uses High detail, a 60 FPS cap, 1440 × 900 and a private profile. The script checks for another game or editor before each launch. Use `-PreviewG` for the most recent baseline or `-PreviewD` for the earlier comparison.

```powershell
./Tests/Measure-Battlefield.ps1 -Build 0.18.1 -Pacing -PreviewD -Checkpoint $copy
./Tests/Measure-Battlefield.ps1 -Build 0.18.1 -Pacing -PreviewG -Checkpoint $copy
./Tests/Measure-Battlefield.ps1 -Build 0.18.1 -Pacing -Checkpoint $copy
```

The shorter three-window comparison remains available. The first command selects preview B. The second selects the current build. Each opens three windows in sequence with a private profile, checks for a running game before every launch and sends synthetic pointer events to its own viewport. Add `-LongCampaign` to either command to run only the two-minute 1× campaign comparison. Campaign checks run for 48 seconds at 1× and 22 seconds at 4×. The battle runs for 31 seconds at 1×.

```powershell
./Tests/Measure-Battlefield.ps1 -Build 0.18.1 -DayTiming -Previous0181 -Checkpoint $copy
./Tests/Measure-Battlefield.ps1 -Build 0.18.1 -DayTiming -Checkpoint $copy
```

On a Windows renderer with at least four logical processors, `drawWork` samples jobs resumed while the renderer submits the held scene. `drawJoin` includes the time to regain ownership at the post-draw signal. These intervals overlap frame time. The headless scene replay uses the sequential fallback.

In the current build, `dayBoundaryTicks` measures simulation work and `dayCommitTiming` includes time spent waiting between slices. Both end at the completed tick. `inputToCommittedDraw` ends at Godot's post-draw callback after that input is applied. Hardware input and monitor latency fall outside this test.

The full smoke run on C passed all 748 district registers, 765 government cards, input and formation tests. D uses the same simulation code. It adds an input check before dawn and publishes an accepted action before starting another catch-up tick. The D export matched all 1,797 inputs and passed the viewport and formation tests again. To repeat just these tests, run the Windows console executable with `--headless --audio-driver Dummy -- --smoke --input-only` in a disposable profile.

For the [three-speed headless replays](Performance.md#0181-windows-replays), add `-Original0181` to select the first preview in `.tools/seat-0181-dev`. The simulation runner accepts `slice` to yield at every available checkpoint, `budget` for timed slices and `draw` for a simulated rendering interval. The draw check compares road choices with the original sorted query for all observers and verifies the ownership of callbacks. Compare each final checksum with its scenario's uninterrupted replay. The `--pacing-checks` case also forces a nested notification, sound and hit at known points within a held job.

```powershell
dotnet $runner --pacing $copy 120 final
dotnet $runner --pacing battle-2500 40 final
foreach ($mode in 'budget','slice','draw') {
    dotnet $runner --pacing $copy 120 $mode final
    dotnet $runner --pacing battle-2500 40 $mode final
}
foreach ($speed in 1,2,4) {
    ./Tests/Measure-SeatReplay.ps1 -Build 0.18.1 -Trial battle -Speed $speed -Spread
    ./Tests/Measure-SeatReplay.ps1 -Build 0.18.1 -Trial campaign -Speed $speed -Checkpoint $copy
}
```

The daily update passed 28 simulation checks, including 36 combat engagements, all 765 government transfers and the annual audit. All 765 rows matched the [earlier annual results](CampaignAudit0181.csv), with 6,665 decisions and zero days with payroll or national meal shortfalls. The campaign and battle matched the earlier checksums when run uninterrupted, on a time budget and yielding at every checkpoint. The forced runs used 217,431 and 95,274 slices respectively. The administration checks include 2,262 planning and preview comparisons, same-size ownership changes, courtyard access, consumption and reload. The treaty test compares the same serialized census with and without cached population counts. The 144-check suite below describes the previous release.

```powershell
$patchChecks = @(
    'seat-payroll-rules', 'seat-fiscal-ai', 'seat-audit', 'seat-recovery', 'seat-payroll',
    'food-districts', 'food-husbandry', 'food-field', 'seat-collections', 'battlefield',
    'field-command', 'command-edges', 'tactical', 'freight-routes', 'company-routes',
    'town-governments', 'field-balance', 'ages-integration', 'ages-ai', 'field-weapons',
    'access-replay', 'pacing-checks', 'living-world', 'seat-transfer', 'demolition',
    'workplaces', 'command-memory', 'administration'
)
foreach ($check in $patchChecks) {
    dotnet $runner "--$check"
    if ($LASTEXITCODE) { throw "Failed $check" }
}
```

## 0.18.0 Windows release

The official release promotes the gameplay from 0.17.23 to 0.18.0. The [144-command results](#01723-campaign-results) and [timing comparisons](Performance.md#01723-windows-replays) are from that preview. The release changes the version and launcher, keeps schema 31 and adds the release path to the validation tools.

For a Windows release check, run the installed console executable with `--headless --audio-driver Dummy -- --smoke` in a disposable profile. Use an empty temporary directory for each of `APPDATA`, `LOCALAPPDATA`, `TEMP` and `TMP`. Keep the original stable and preview packages for migration comparisons. The PowerShell 7 tests below generate their own inputs.

```powershell
./Tests/Measure-SeatMigration.ps1 -From 0.17.23 -To 0.18.0
./Tests/Measure-SeatMigration.ps1 -From 0.15.6 -To 0.18.0
./Tests/Measure-SeatCarryover.ps1 -From 0.17.23 -To 0.18.0
./Tests/Measure-NationLibrary.ps1 -Build 0.18.0
```

For packaging, use the Windows Desktop preset in Godot 4.4.1 .NET with matching export templates. Export to a new directory. Keep all files under `data_Sovereign_windows_x86_64`, both executables and the resource pack together. The release package is a local build artifact. The Git checkout contains the source, assets and launchers.

## 0.17.23 campaign results

**All 144 Release commands passed**, including 115 Seat of Power commands and 29 wider game checks. All 941 simulation build inputs were checked against the runner. The Release and Windows builds each reported zero warnings and errors. Every one of the 1,797 staged project inputs matched its source. The exported Windows assembly `Sovereign.dll` has SHA-256 `985426767A987926B4023161C8B46C61BEFB450B932CE37C0B5D66C7067118A4`.

The isolated Windows smoke test passed. It covered the new grouped decision requirements and hidden actions, 765 strategy guides and emblem sets, 748 registers after decisions, demolition, input ordering, camera controls, and 4,781 visible troops. The [migration checks](Compatibility.md) used copies of generated worlds and a temporary nation library. The [performance report](Performance.md) explains the boundaries of the headless checks. No player saves were used for migration.

### What the decision checks established

All [100 governments](DecisionCoverage01723.csv) had three independently effective commands in the targeted scenarios. Across the 38 groups, 446 recorded actions included 440 with changes to institutional accounts. After folding numeric targets, the per-government counts summed to 417 distinct command families with account changes. The other effects remain visible in [the full ledger](DecisionEffects01723.csv). A confidence report in Recall Democracy, for instance, changes trust and legitimacy without changing an institutional account. A separate honour earned by a decision can give additional trust. The ledger captures the action before that reward posts.

Recall Democracy now has a separate test of the voluntary referendum and the election deadline on reload, alongside the forced majority case. The Compassionate Commonwealth tests a real pantry debit, the client's hunger dropping from 24 to 12 and rejection of a second decision that day. The Free Port and Admiralty cases exercise staffed ports, material costs, blocking automatic crew, and limits on computer control. The first port on a connected coast remains subject to placement, supplies and construction capacity.

### Reproduce the 100 decision checks

The fixed group consists of the 100 Age 1 rows with fewer than three cumulative command IDs in [the earlier follow-up](DecisionFollowUp01722.csv). These are the same governments on every run. To test them after the Release build above, use PowerShell 7.

```powershell
$rows = & ./Tests/Measure-SeatDecisionCoverage.ps1 -Runner $runner
$rows | Select-Object Number,Government,Examples
$ids = $rows.Number
foreach ($islands in $false,$true) {
    foreach ($version in '0.17.22','0.17.23') {
        & ./Tests/Measure-SeatChoicePaths.ps1 -Build $version -Age 8 -Days 48 -Number $ids -IslandRealms:$islands -ReportAccess
    }
}
```

The first command runs 38 scenario groups. Add `-Details` for the individual [action ledger](DecisionEffects01723.csv). With stored logs from that runner, use `-InputDirectory` in place of `-Runner`. The reader requires a completion marker on each trace. The test hook only exists in the simulation runner. It checks the open offer, current decision day, issuing government, fee, actual treasury change, trust, legitimacy and a JSON round trip of the institutional state. It records the first instance of each command ID in each scenario group. The [summary](DecisionCoverage01723.csv) counts numeric target variants as one command and requires three commands with three distinct, nonempty sets of changed institutional accounts. A payment, a text entry or a change to trust alone cannot satisfy this test.

Some scenarios prepare stock, staff, clients, petitions, rival nations or vessels. Examples for one government can come from different worlds. They establish that each action works in its tested circumstances. The [campaign comparison](DecisionAccess01723.csv) separately starts from the usual resources with the first four signature traits. The test picks legal, less-used choices daily and leaves construction and staffing to the AI. Every third day it reloads the world and checks the decision record. `LegalIds` includes offers passed over, and `DistinctIds` counts executed identifiers, including different targets. Port and vessel days are the first observed mornings with a completed port or a live vessel. Zero means there was no such observation. A blocking reason counts once per day even when several options report it. The three most frequent reasons are shown.

### Roster and campaigns

The 765 [opening boards](OpeningBranches01723.csv) contained 4,129 choices. Tests used separate copies of the opening state, executed and restored 1,054 choices and checked that 3,075 blocked choices changed nothing. There were 1,048 distinct outcomes after excluding the fee and decision history. On 153 boards the player could produce multiple different outcomes immediately. The Age checks tested all 12,240 government and starting-Age combinations.

The [annual survey](CampaignSurvey01723.csv) ran 4,590 starts in 252 worlds. 4,584 starts recorded an action, and every government acted in at least one start. There were 42,524 decisions, 1,897 starts with honours and 187 later clearances among 293 starts with crises. No missed paydays or national meal coverage below 98% were recorded. The opening and survey files matched 0.17.22.

The [shuffled audit](CampaignAudit.csv) changes the Age, neighbours and seed. It recorded 6,665 decisions across all 765 governments. Twenty-one countries missed a combined 43 paydays. Of 58 countries with a crisis, 27 later cleared one. National meal coverage stayed at or above 98%. In the [four-year follow-up](PayrollFollowUp01723.csv), the 160 countries in the eight affected worlds missed 156 paydays. The last was on day 43 of 96. These accounts matched [the prior preview](PayrollFollowUp01722.csv) on the same maps.

### Access from starting resources

| 0.17.23 test | Sample | Used three or more command IDs | Completed a port¹ | Had a vessel¹ |
| --- | ---: | ---: | ---: | ---: |
| Huge, Island Realms, 48 days | 100 | 18 | 18 | 13 |
| Huge, Classic Island, 48 days | 100 | 3 | 0 | 0 |
| Small, Classic Island, 72 days | 18 | 6 | 14 | 3 |

¹ Port and vessel counts refer to the same 18 maritime governments in every row, #517 and #519–535. The [large-map results](DecisionAccess01723.csv) matched the earlier build. Nineteen of the 100 used three command IDs on at least one of these two maps. A second run with the [18 maritime governments on smaller maps](SmallCoasts01723.csv) kept the Age and signature choices but changed the map size, grouping and duration. Within that matched comparison, 0.17.22 recorded 161 decisions with no ports, vessels or governments using three IDs. This build recorded 256 decisions, with the first port on day 21. The three vessels served #519, #523 and #533. A completed port does not guarantee staffing, materials, sufficient reserves or any particular decision.

To repeat the small-map comparison, run the second command in the decision test with `-Number (@(517) + (519..535)) -Size Small -Days 72 -Age 8 -ReportAccess` and the chosen build. Omit `-IslandRealms`.

### The two long economies

The [40 accounts](BusinessRecovery01723.csv) cover the same 20 governments on seeds 17263 and 17232 for 480 days each. Both 20-year simulations used the Release console build of the gameplay sources. The test host loaded the linked simulation assembly in place of a packaged Windows assembly. It recorded [annual memory](AnnualMemory01723.csv) and a [separate entry](MealShortfalls01723.csv) on every day below 98% national meal coverage. Cumulative allocation counters span both worlds, starting with 17263. A deficit person-day is one living citizen with a recorded meal deficit above 0.01 at the daily sample.

A first experiment let a returning resident collect food before the usual neighbourhood service. That produced three missed paydays on 17232 and three national coverage gaps on 17263. It was discarded. The retained rule gives couriers and relays priority. Only an available resident already walking to the affected house may collect the remaining food. Both legs require valid routes. The parcel debits actual stock and the person cannot also deliver field rations that day.

| Measure across both maps | 0.17.22 | 0.17.23 |
| --- | ---: | ---: |
| Country-days with short pay | 0 | 0 |
| Civilian deficit person-days | 66 | 34 |
| Military deficit person-days | 51 | 45 |
| Country-days under 98% meal coverage | 2 | 2 |
| Citizens affected in #199 on day 371 | 26 | 16 |
| Citizens affected in #199 on day 372 | 15 | 8 |

The two remaining shortfalls were in the Supermarket Chain on seed 17263. National food stocks exceeded 800 on both days. Three houses were affected on the first day and one on the second. National stocks alone do not guarantee a local delivery. No country ended with outstanding principal. These two seeds cannot establish balance on all maps.


## 0.17.22 campaign results

**All 144 Release commands passed**, including 115 Seat of Power commands and 29 wider simulation checks. The final pass used the same gameplay and test inputs throughout. This includes the updated recovery assertions, the two-carrier delivery test, the founding branches and the seven annual campaign groups.

The SHA-256 of the Windows Release assembly Sovereign.dll is `9BE6A4E922FE502379B41EFF8A08606DE82DC9C8172B7BCBC665E6C624AFB5BA`. All 1,797 staging inputs matched the working files. The Release simulation build linked the original sources, with 940 inputs including the project and data. It compiled with no warnings or errors. The import-only editor process reported two settings errors at shutdown. The completed Windows package ran the headless smoke test without runtime errors. It checked the voluntary payroll switch, 748 registers after decisions, five alert buttons, demolition, clock and camera input, queued orders, 4,781 visible troops and formation feedback.

### Founding decisions and recovery

* The [Age matrix](Coverage.csv) covers 765 governments at all 16 starting Ages. The 12,240 available actions executed and the decision boards matched on reload. A separate [founding test](OpeningBranches01722.csv) tries every offer independently with the opening funds and signatures. It checks that unavailable offers do nothing, records the changed accounts, checks the receipt, rejects repeats and compares the restored state. Its distinct outcome count omits the fee and decision history. Multiple targets can produce different outcomes for the same action.
* The [six annual starts](CampaignSurvey01722.csv) per country used 252 worlds, 4,590 starts and 42,524 decisions. There were 4,584 active starts, 1,897 with honours and 187 with a later clearance among 293 starts with crises. Nobody missed payday or fell below 98% national meal coverage. Offices #183, #233, #246 and #445 waited through one or more starts. Each acted in another start.
* The [one-year audit](CampaignAudit.csv) uses different seeds, Ages and neighbours. Every government acted. The audit recorded 43 missed paydays in 21 countries, compared with 148 in 53 countries in the previous audit. Count affected countries separately from the total number of missed days. There were no national meal shortages.
* The old recovery assertions still run against 0.17.21. At day 24, #570, #101, #416 and #196 had 6, 7, 5 and 0 missed paydays. The new runner checks for 2, 5, 3 and 0 with matching populations, treasury balances and both dividend streams in #196. Each of the three changed countries had to receive funds from willing residents. See [long-term results](FiscalAI.md#voluntary-payroll-collections-in-01722) and [individual meal gaps](MealShortfalls01722.csv).

### Repeated decisions, careers and upgrades

The [twelve-day rehearsal](DecisionPaths01722.csv) uses local inventories, Timeless rules and the first four signatures. It chooses the least tried currently legal command, breaking ties by priority. It checks the signing government before any transition, the actual treasury change against the receipt and the accounts after each three-day reload. All 765 governments acted, 678 on more than one day. There were 6,834 actions, 2,346 waiting days and 52 observed crisis clearances. In 591 runs at least three command IDs appeared. A different target can generate another ID. The count measures paths taken. It cannot establish how many designs are strategically distinct.

The [follow-up](DecisionFollowUp01722.csv) starts with 112 governments that used fewer than three distinct command IDs across the founding branches, twelve-day exercise, six annual starts and shuffled audit. The same 112 entered a hostile Age 14 opening and a peaceful Age 1 opening for 24 days each. The runs recorded 629 and 538 actions. Twelve more governments reached three IDs, leaving 63 with one and 37 with two. All 100 had at least three offers on the founding board, counting blocked actions. Their available actions still need review in the relevant game conditions. For example, 18 were maritime governments and 12 were military. The filter for these 100 cases is Age 1 and CumulativeIds below three. CumulativeIds includes the earlier hostile trial.

The [18 field campaigns](FieldGoals01722.csv) had 15 wins across all six goals, three open runs, 97 reloads and no missed pay. The same 90 days below 98% meal coverage occurred as in [the previous field sample](FieldGoals01720.csv). The only recorded differences were the number of trading days for #674 on seed 42 and #689 on seed 17. These are deliberate challenge scenarios with different conditions from the annual opening survey.

[Upgrade checks](Compatibility.md) exercised 39 worlds from 0.17.21, 32 from 0.15.6, four paid orders and an isolated shared nation library. The previous preview retained all 26,775 named adjustments. Four older esports trade values differed by 0.02.

### Reproducing the additional checks

Run these with PowerShell 7 and the isolated development packages. Use the first block above to generate the current audit before measuring the four-year recovery.

```powershell
$build = '0.17.22'
.\Tests\Measure-SeatLegacyRecovery.ps1
foreach ($v in '0.17.21',$build) {
    .\Tests\Measure-SeatOpenings.ps1 -Build $v -PayrollCases
    .\Tests\Measure-SeatRecovery.ps1 -Build $v
}
.\Tests\Measure-SeatChoicePaths.ps1 -Build $build -Days 12 -Age 0
# After generating the breakdown from the seven annual campaign logs
$root = 'Docs/SeatOfPower'
$survey = Import-Csv "$root/CampaignSurvey01722.csv"
$paths = Import-Csv "$root/DecisionPaths01722.csv"
$opening = Import-Csv "$root/OpeningBranches01722.csv"
$audit = Import-Csv "$root/CampaignAudit.csv"
$cases = foreach ($i in 0..764) {
    $ids = ($survey[$i].CommandIds,$paths[$i].Choices,$opening[$i].Actions,$audit[$i].ActionIds) -join ' '
    if (@($ids.Split(' ') | Where-Object { $_ } | Sort-Object -Unique -CaseSensitive).Count -lt 3) { $i+1 }
}
.\Tests\Measure-SeatChoicePaths.ps1 -Build $build -Days 24 -Number $cases -Age 14 -Hostile
.\Tests\Measure-SeatChoicePaths.ps1 -Build $build -Days 24 -Number $cases -Age 1
foreach ($seed in 17232,17263) {
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Seed $seed -Years 20 -Strategy Delegate -Accounts -Nutrition -TrackMemory
}
foreach ($v in '0.17.21','0.15.6') {
    .\Tests\Measure-SeatMigration.ps1 -From $v -To $build
}
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.21 -To $build
.\Tests\Measure-NationLibrary.ps1 -Build $build
.\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -FieldCampaigns -StartAge 0 -OpenMarket -Years 4 -Seed 42,17,17232
```

See the [paired performance checks](Performance.md#01722-input-and-simulation) for the 60 population samples, two simulation-only profiles, twelve Windows replays and four extra 1× trials. Every timed replay ended on the expected tick with the expected simulation state. Pacing results were mixed.

## 0.17.21 presentation checks

The Windows Release assembly Sovereign.dll has SHA-256 `9EF88C2B945B1667A0BD0834D6704B2BF5331B63088AEF2EFF3509467D757E2B`. All 1,797 export inputs matched the staged project. The runtime change is confined to [Game.cs](../../View/Game.cs) with viewport checks in [InputChecks.cs](../../View/InputChecks.cs). The 940 inputs to the simulation runner are unchanged from the 143-command verification below. No gameplay rule or save schema changed after those checks.

The new Windows export passed the full headless smoke test, including the accelerated battle checks and 748 register inspections. Imports from 0.17.20 preserved all 26,775 named adjustments across 765 governments. Four pending orders survived the next day and reload. The library passed its tests in an isolated profile. All 18 field campaign results matched 0.17.20, including the decisions and reload counts. See [accelerated battle results](Performance.md#01721-accelerated-battles) for measured performance and the limits of the test.

```powershell
.\Tests\Measure-SeatMigration.ps1 -From 0.17.20 -To 0.17.21
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.20 -To 0.17.21
.\Tests\Measure-NationLibrary.ps1 -Build 0.17.21
.\Tests\Measure-SeatCharacterGoals.ps1 -Build 0.17.21 -FieldCampaigns -StartAge 0 -OpenMarket -Years 4 -Seed 42,17,17232
```

## 0.17.20 campaign results

The Windows Release assembly Sovereign.dll has SHA-256 `A82533AF9042F508AE63AA876649C1BE3808657FCF8B3EB67F2874E03118DB3D`. The export matched the staged copies of all 1,797 game inputs. The linked .NET 8 Release runner used 940 source, project and data files. Compilation completed without errors or warnings. All 143 simulation commands passed, including 114 Seat commands. The Windows smoke test inspected 748 registers after decisions and exercised paid orders, alerts, construction, demolition, paused and queued input, selection and large formations. The profiles used dummy audio and headless windows.

### Government and upgrade checks

* All 765 governments could act with founding resources at all 16 starting Ages. After each of the 12,240 actions, the test compared the restored decision board with the live one. This covers text, choice order, prices, disabled reasons, priorities, crisis and award state. The [opening report](Coverage.csv) keeps the individual final approval field separate.
* The [annual survey](CampaignSurvey01720.csv) ran 4,590 starts with four reloads each. Of these, 4,572 took action, 1,897 earned an honour and 187 of the 293 starts that experienced a crisis later had a clearance. The comparison build recorded 276 clearances in 408 affected starts. Fewer crises occurred but the fraction with a later clearance also fell, from 67.6% to 63.8%.
* The [separate one-year audit](CampaignAudit.csv) recorded 6,663 decisions and 53 missed paydays. Offices #011 and #070 took no action. The two four-year guild checks each ran 120 starts with 16 reloads per country. The generation and endurance checks retained none of the final campaign references in ten and six trials respectively.
* The 0.15.6 import covered 144 governments, 576 nations, 584 traits and 32 reloads. Four of the 20,160 adjustments changed, all in esports trade. The 0.17.19 import covered 765 governments, 1,530 traits, 39 reloads and 26,775 unchanged adjustments. Paid orders and inventories for #191–194 survived the next dawn and another save. The disposable nation-library test checked flags, conflicts, edits, deletion, isolation and corrupt files.

### Personal goals and long campaigns

The [160 initial runs](CharacterOrders01720.csv) yielded 115 wins covering 30 different goals. [120 follow-ups](CharacterFollowUp01720.csv) yielded 41 wins covering four more. The [18 field campaigns](FieldGoals01720.csv) won 15 times, covering the final six. Across the 298 runs there were **171 wins, 12 losses and 115 open attempts**, with 1,493 reloads. The results establish at least one route per personal objective. These are selected starts with specific orders, so the win fraction does not estimate ordinary player success.

The field tests start with the regular founding budget and use real orders. The Genius sends funded aid ahead of a forecast. The Conqueror uses shared stores and settles outlying homes. The Hero treats actual injuries. The General requires a hostile opening, troops and three different battle records. The Rival uses four compatible traits and challenges a long-serving ruler. The Survivor wins on day 43 on seed 42. The Conqueror on 42 and the Survivor on 17 and 17232 remained open. The test continues for seven days after a verdict and verifies the stored leader, term, dates and objective after reload.

The [shared-store comparison](OpeningMarkets01720.csv) and [20-year accounts](BusinessRecovery01720.csv) are described in [AI budgets](FiscalAI.md#opening-markets-in-01720). The [annual memory samples](AnnualMemory01720.csv) ended at 184 and 182 MiB of managed memory with 4,966 and 4,773 residents. The [diplomatic run](Diplomacy01720.csv) on seed 17263 finished eight years with five wars ended, one battle, three missed paydays and no nationwide meal shortfalls.

### Reproducing these runs

Use the simulation commands above. [Windows tests](Performance.md#01720-windows-preview) cover simulation time, scene and input measurements. These commands run the packaged assembly against generated campaigns.

```powershell
$build = '0.17.20'
foreach ($previous in '0.15.6','0.17.19') {
    .\Tests\Measure-SeatMigration.ps1 -From $previous -To $build
}
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.19 -To $build
.\Tests\Measure-NationLibrary.ps1 -Build $build
foreach ($v in '0.17.19','0.17.20') {
    .\Tests\Measure-SeatOpenings.ps1 -Build $v -SharedStores -Age 0,5,11 -First 331,451,531,611,631
}
foreach ($seed in 17232,17263) {
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Nutrition -TrackMemory -Strategy Delegate -Years 20 -Seed $seed
}
foreach ($age in 0,14) {
    .\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -StartAge $age -Guided -OpenMarket
}
.\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -FollowUp -StartAge 0 -Years 3 -OpenMarket
foreach ($age in 0,1) {
    .\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -FollowUp -StartAge $age -Years 4
}
.\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -FollowUp -StartAge 14 -Years 4 -OpenMarket
.\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -FollowUp -StartAge 8 -Years 4 -OpenMarket -Seed 17263,17,2026,2027
.\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -FieldCampaigns -StartAge 0 -Years 4 -OpenMarket -Seed 42,17,17232
.\Tests\Measure-SeatDiplomacy.ps1 -Build $build -Years 8 -StartAge 0 -Seed 17263
```

## 0.17.19 campaign results

The Windows release assembly Sovereign.dll has SHA-256 `367CD8C35AE71896577FEB0C60A5D305F67A2B11C5D77F978CECCCC37770E8C8`. All 1,797 export inputs matched the staged files. The independent .NET 8 Release runner matched all 940 simulation inputs, including tests and data. The build produced zero errors and warnings. All 143 distinct simulation commands passed on the corrected sources, including 114 Seat commands. The packaged headless smoke test checked all 765 government cards, emblems and medals, 748 district registers, command handling and a career appointment that required confirmation.

### Simulation and save checks

* The [founding matrix](Coverage.csv) covered 765 charters in 663 worlds. All 12,240 charter and starting Age pairs executed an immediate action using founding resources and reloaded successfully. An initial four-year test found a housing shortfall on 17208. After [reserving a timber worker](FiscalAI.md#first-markets-and-timber-in-01719), all 120 guild starts passed with 16 reloads each. The final package and full suite include the correction.
* The [six-start survey](CampaignSurvey01719.csv) covered 4,590 starts. The change from 0.17.18 took decisions from 37,110 to 39,081 and active starts from 4,573 to 4,572. There were 291 missed paydays across 146 starts, down from 2,234 across 838 starts. National meal coverage never dropped below 98%. Of 408 starts with a crisis, 276 later recorded a clearance. At least one honour was earned in 1,722 starts and by 399 distinct governments.
* In the separate [annual audit](CampaignAudit.csv), 763 governments acted and #011 and #070 were quiet. The [eight-year diplomacy trial](Diplomacy01719.csv) recorded 18 active offices, five wars, one battle, five settlements, three days of short pay and no national meal gaps. The generational check reached day 1,680, population 835 and family depth 19.
* The [matched opening test](OpeningMarkets01719.csv) compared #191–210, #311–330, #531–550 and #731–750 in Ages 8 and 14. All 160 new openings met payroll. The [two 20-year business trials](BusinessRecovery01719.csv) still had 112 missed paydays. Both repaid their debts by year 16. The [meal report](MealShortfalls01719.csv) contains just the header because no country fell below 98% coverage. Individual deficits still affected soldiers on 41 country-days and civilians on two. The [annual samples](AnnualMemory01719.csv) ended at 184 and 182 MiB of managed memory with 4,966 and 4,773 residents. The separate release checks found no surviving final campaign references out of ten in the generations test and six in endurance.
* Upgrading 0.15.6 covered 576 countries across 32 worlds, 144 governments and 584 traits. Four of 20,160 comparisons differed, all in trade. From 0.17.18, 39 worlds covered all 765 charters, 1,530 traits and 26,775 unchanged adjustments. Both sets survived an extra day and reload. Paid orders at #191–194 survived dawn and another save. Disposable shared-library tests covered flags, conflicts, edits, deletions, isolation and damaged files.

### Personal objectives

[Guided campaigns](CharacterOrders01719.csv) used seeds 42 and 17232 with Timeless and Age 14 openings. In 160 runs there were 115 wins across 30 distinct goals, 45 open attempts, no losses, 95 confirmed career orders, 12 journeys and 604 reloads. These runs recorded 11 days below the national meal threshold and no missed paydays.

[Follow-up campaigns](CharacterFollowUp01719.csv) tested ten selected goals under different starting conditions, including remote settlement attempts and starts without an opening market. The 120 runs recorded 41 wins, 67 open attempts, 12 losses, 792 reloads, 1,374 missed paydays and 662 days below the national meal threshold. The Pacifist completed the peaceful exchange route with diplomacy disabled. Wartime mediation remains a separate scenario. Where a charter changed during a challenge, the check followed the original record into the archive.

Together these runs won 34 of the 40 personal objectives. #657 Genius, #658 Conqueror, #660 Hero, #674 General, #684 Rival and #689 Survivor still need ordinary victories. Controlled checks of their decision and victory rules do not establish completion in a fresh campaign.

### Reproduce the package checks

```powershell
$build='0.17.19'
.\Tests\Measure-SeatMigration.ps1 -From 0.15.6 -To $build
.\Tests\Measure-SeatMigration.ps1 -From 0.17.18 -To $build
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.18 -To $build
.\Tests\Measure-NationLibrary.ps1 -Build $build
foreach($v in '0.17.18','0.17.19'){
    .\Tests\Measure-SeatOpenings.ps1 -Build $v
}
foreach($seed in 17232,17263){
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Nutrition -TrackMemory -Strategy Delegate -Years 20 -Seed $seed
}
foreach($age in 0,14){
    .\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -StartAge $age -Guided -OpenMarket
}
.\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -FollowUp -StartAge 0 -Years 3 -OpenMarket
foreach($age in 0,1){
    .\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -FollowUp -StartAge $age -Years 4
}
.\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -FollowUp -StartAge 14 -Years 4 -OpenMarket
.\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -FollowUp -StartAge 8 -Years 4 -OpenMarket -Seed 17263,17,2026,2027
.\Tests\Measure-SeatDiplomacy.ps1 -Build $build -Years 8 -StartAge 0 -Seed 17263
```

Use `-Breakdown` on [the survey script](../../Tests/Measure-SeatSurvey.ps1) to aggregate the seven annual campaign logs. See [Windows timing results](Performance.md#01719-windows-preview) for the campaign and formation replays.

## 0.17.18 campaign results

The Windows export uses Sovereign.dll SHA-256 `A9053871A5A2728B127CA6E1BE3ABC74FD52180EB4C00386D79607E7A50755C1`. All 1,796 staged inputs matched. The isolated .NET 8 Release build compiled 939 inputs including test sources and data with zero warnings or errors. All 143 distinct commands passed, including 114 Seat commands. Godot opened all 765 government cards and verified 748 district registers. An initial smoke run under load failed the group selection and double-tap focus check. A fresh profile passed the entire smoke run using the identical binary and unchanged 400 ms window. The test does not establish why the first attempt failed.

### What the campaign tests show

* The roster test founded and reloaded 765 charters in 663 worlds. All 12,240 charter and Age combinations could afford an immediate action, execute it and reload. The trait adviser preserved the selected traits in all five slot counts per charter. The tests exercised replacement, rejected votes, immutable recorded positions, interrupted goals, save validation and travel by the serving explorer.
* The [six-start survey](CampaignSurvey01718.csv) covers 252 worlds. It recorded 37,110 decisions in 4,573 active starts, 2,234 missed paydays in 838 starts, no day below 98% national meal coverage, and 1,626 starts with honours. Of 467 starts with a crisis, 333 recorded a later clearance. At least one start earned an honour in 386 governments. These aggregate results match 0.17.17. The new breakdown includes command counts, missed pay, days in crisis, clearances and honours in Ages 1, 5, 8, 11, 14 and Timeless. Distinct commands can include different targets for the same action.
* In a separate [annual audit](CampaignAudit.csv), 763 governments acted. The [Warrior Monarchy and Authoritarian Federation](Crises.md) both had quiet openings. The independent [eight-year diplomacy run](Diplomacy01718.csv) on 17263 produced five wars, one battle and five peace settlements. Twenty countries started independently. Eighteen offices had acted by the end of the eighth year.
* The [business trials](BusinessRecovery01718.csv) loaded the packaged assembly on two 20-nation maps for 480 days each. The [annual memory readings](AnnualMemory01718.csv) sample the managed heap after collection, before every fourth scheduled reload. A growing population and history make these unsuitable as a leak test on their own. At year 20 the hosts held 184 MiB at 4,966 residents and 182 MiB at 4,773 residents. The separate generational run reached day 1,680, family depth 19, 835 residents and Age 16. All ten weak references checked after releasing the world had cleared.
* The [character tests](CharacterMarkets01718.csv) used the same two maps and Timeless and Age 14 starts as [the previous market survey](CharacterMarkets01717.csv). The player confirmed a market plan in each of 160 starts. Markets opened on day three or four. All 160 outcomes matched, with 76 wins across 19 offices, zero missed paydays and zero days below 98% national meal coverage. Four further #672 runs explicitly ordered field travel. All four won on day seven after three journeys. The 164 runs include 667 reloads.
* Migration covered 32 worlds from 0.15.6, 144 governments and 584 traits. Four trade modifiers differed. From 0.17.17, 39 worlds covered all 765 charters, 1,530 traits and 26,775 unchanged modifier comparisons. Four paid orders at #191–194 survived the next dawn and another save. Shared nation tests covered flags, conflicts, edits, deletion, isolation and damaged files in disposable profiles.

### Reproducing the packaged checks

```powershell
$build='0.17.18'
.\Tests\Measure-SeatMigration.ps1 -From 0.15.6 -To $build
.\Tests\Measure-SeatMigration.ps1 -From 0.17.17 -To $build
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.17 -To $build
.\Tests\Measure-NationLibrary.ps1 -Build $build
foreach($seed in 17232,17263){
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Nutrition -TrackMemory -Strategy Delegate -Years 20 -Seed $seed
}
foreach($age in 0,14){
    .\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -StartAge $age -OpenMarket
    .\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -StartAge $age -OpenMarket -SurveyTravel
}
.\Tests\Measure-SeatDiplomacy.ps1 -Build $build -Years 8 -StartAge 0 -Seed 17263
```

Pass `-Breakdown` to [Measure-SeatSurvey.ps1](../../Tests/Measure-SeatSurvey.ps1) when aggregating the seven campaign logs. See [Windows timing results](Performance.md#01718-windows-preview) for the paired campaign and formation replays. Neither the smoke test nor the timing replays certify a displayed frame, audible playback or a physical keypress.

## 0.17.17 campaign results

Sovereign.dll SHA-256 `57119BE1746980BBD218E7E1A81A1CD4CF23B666C260F5C9AF8E22ECDD0E6242` identifies the Windows export. All 1,793 staged inputs matched the final source. The Release checks used 937 inputs and the same Core and Data files. The regression suite passed 143 of 143 commands, including 114 Seat commands. The headless Windows run checked 765 government cards, emblems and medals, 748 registers, priority alerts, site clearance and HUD demolition. Displayed frames, physical input, audio quality and graphical acceptance have separate checks.

### Reproduce the campaign comparisons

The probes use disposable hosts and generated nations. They do not open player saves. Use the workspace's .NET 8 SDK as above. The diplomacy report returns one row per engagement. A peaceful run can have no rows.

```powershell
$build='0.17.17'
foreach ($v in '0.17.16',$build) {
    foreach ($map in 17232,17263) {
        .\Tests\Measure-SeatEarlyTrade.ps1 -Build $v -Seed $map -Strategy Delegate -Years 20 -Accounts -Nutrition
    }
}
.\Tests\Measure-SeatDairy.ps1 -Build $build -Years 8
.\Tests\Measure-SeatDairy.ps1 -Build $build -Years 12 -StartAge 1 -Daily
foreach ($age in 0,1,14) {
    .\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -StartAge $age
}
foreach ($age in 0,14) {
    .\Tests\Measure-SeatCharacterGoals.ps1 -Build $build -StartAge $age -OpenMarket
}
.\Tests\Measure-SeatCareers.ps1 -Build $build
.\Tests\Measure-SeatDiplomacy.ps1 -Build $build -Years 12
.\Tests\Measure-SeatDiplomacy.ps1 -Build $build -Years 8 -StartAge 14 -LocalStores
.\Tests\Measure-SeatDiplomacy.ps1 -Build $build -Years 8 -Seed 17263
.\Tests\Measure-SeatDiplomacy.ps1 -Build $build -Years 4 -Seed 17263 -BattleReport
.\Tests\Measure-SeatMigration.ps1 -From 0.15.6 -To $build
.\Tests\Measure-SeatMigration.ps1 -From 0.17.16 -To $build
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.16 -To $build
.\Tests\Measure-NationLibrary.ps1 -Build $build
```

### Business payroll and food

The [paired results](PayrollAndMeals01717.csv) use 20 financial and trade offices on each of two maps, 480 days per country. Both runs use the Delegate strategy. The old build reproduced the saved accounts for cash, resident count, age, honours, misses, unpaid amount, meal gaps and loan balances. The [new accounts](BusinessRecovery01717.csv) count missed paydays once per nation-day including maintenance, irrespective of the number of unpaid workers.

| Measure | 0.17.16 | 0.17.17 |
| --- | ---: | ---: |
| Missed paydays | 133 | 113 |
| Misses through year 12 | 111 | 111 |
| Unpaid gold | 1,203.37 | 815.80 |
| Included unpaid upkeep | 6 | 0 |
| Nation-days with meals below 98% | 1 | 0 |
| Soldier-days with a food deficit | 56 | 43 |
| Civilian-days with a food deficit | 2 | 6 |

Individual counts include every living resident with a deficit above 0.01 at dawn. One person can appear on successive days. The [national shortfall ledger](MealShortfalls01717.csv) has no rows below 98% in the new campaigns. At #193 on 17263 the survey still found four civilian and two soldier deficit days. On map 17232 #202 missed payroll three times on days 50–53 before Market Days research. The new reserve applies only from Age 7.

The [checkpoint comparison](FactoryAndGuards01717.csv) starts at the end of day 327 on 17263 in 0.17.16 and uses the same six-day restart interval. It follows both builds to day 342 and the new build through day 390. At #207 four guards were short on day 331 and six on day 332 in the original timeline. The latter cut coverage to 95.97%. Both days reached 100% on replay. The new #202 closed day 340 with 61.33 gold, compared with a 29.13 shortfall. Its 20-year run used 23 temporary late rates and returned to 12%, with no missed wages. The old run missed 22 paydays. At #191, eight and nine traders were working at the two new shortfalls, 15.86 gold on day 364 and 5.37 on day 388. Different decisions can affect neighbouring economies and later outcomes.

The administration checks exercise a group of six, a partly filled pack, an unavailable clerk, a prior civilian delivery, paused distribution, distance limits, manual orders, repeated calls and exact local and national food debits. The fiscal checks cover manual and paused management, first deliveries, Wage Relief, missing receipts, rate caps, a partial adjustment, repeated reviews and reserve recovery.

Of the 113 missed paydays, 69 preceded Market Days research and 38 more happened with trust below 40. The [accounts](BusinessRecovery01717.csv) show 5,335 gold issued and repaid in resident notes. By year 16 all principal had cleared. Final population was 9,796 versus 9,803 before, with 34 honours in each run.

In the [six dairy starts](DairyTrial01717.csv) all first routed pickups occurred by day 117 and none recorded a meal gap over eight years. Age 1 still had 41 missed paydays, Age 8 had four and Age 14 had six. The [separate twelve-year Age 1 replay](DairyRounds01717.csv) matched the earlier 10 bookings, three routed deliveries, six products and two pasture batches. The low output remains unresolved.

### Character careers

The [survey](CharacterGoals01717.csv) follows 40 governments, two seeds and three starting conditions. It recorded 8,799 days, 1,862 actions, 1,017 verified reloads, 93 wins, 147 open attempts and no losses. All 80 Age 1 results repeated. Thirteen offices won in every setting and 17 won at least once. This policy chooses positive priority actions and leaves other activities alone. It does not search for an optimal strategy or play an entire lifetime. The observation stops after 48 days or one week after resolution, whichever comes first.

| Start | Attempts | Victories | Offices with wins | Observed days | Missed paydays |
| --- | ---: | ---: | ---: | ---: | ---: |
| Timeless | 80 | 34 | 17 | 2,875 | 858 |
| Age 1 | 80 | 28 | 14 | 3,040 | 6 |
| Age 14 | 80 | 31 | 16 | 2,884 | 1,315 |

The [market comparison](CharacterMarkets01717.csv) repeats all 160 Timeless and Age 14 starts with one player construction order and a request for at least two traders. Every market opened by day four, every office recorded a working trader and none of the 5,502 observed days missed payroll. Those starts without a market order had 2,173 missed paydays in 5,759 observed days. Both market groups had 38 victories. The eleven additional wins included the first wins for #673 and #677. The two settings together with the ordinary Age 1 runs reached 19 distinct personal victories across 40 tracks. End dates vary with victory. Building a market changes the action opportunities and the surrounding economy, so this comparison cannot isolate a single cause.

In the two manual career checks the climbing clinic returned the athlete one day earlier than rest, on days 11 and 13. Both Immortal founders won on day 10, left a memorial on day 12 and retained the victory after succession. Removal before completion ended the attempt. Neither successful vigil required renewal.

### Autonomous governments and migration

The [4,590-start survey](CampaignSurvey01717.csv) found 4,573 active starts, 37,110 decisions, 2,234 missed payroll days in 838 starts, no meal shortfalls below the survey threshold, 467 starts with crises, 333 later clearances and 1,626 starts with honours. The separate annual audit recorded 6,099 decisions. #011 and #070 were quiet in that audit. The across-Age check exercised 12,240 opening actions and reloads in 663 saved founding worlds. These are separate from individual thirty-item approval.

In [scenario H](Diplomacy01717.csv) the 20 AI governments on 17263 began at peace. They recorded five wars and five settlements in eight Timeless years. The four-year [engagement replay](Engagement01717.csv) recorded #001 and #441 fighting over the Ochre Hills barracks from day 77 to day 80. There were 24 attacks, 24 shots and no reported civilian or military deaths. Ochre Hills retained the objective. Battle identity, participants, dates, attacks, action time, objective and military losses survived the checked reloads. This does not establish large-scale or allied combat. On map 2412 the Timeless campaign recorded a war from day 70 to 74 and no battle over 12 years. In eight years from Age 14 with local stores the same map had no wars, 20 missed paydays and two days with meals below 98%.

Upgrades passed for 144 governments, 584 traits and 32 worlds from 0.15.6 and 765 governments, 1,530 traits and 39 worlds from 0.17.16. Four trade adjustments differed from the stable version. None of 26,775 named comparisons changed from 0.17.16. Four paid orders at #191–194 survived upgrade, the next daily review and another save. A temporary host file briefly remained locked after the preview migration. Cleanup now retries Windows I/O errors while checking the same isolated path and remaining contents each time. The rerun passed. The shared nation library was tested with isolated files. Private saves were excluded.

## 0.17.16 campaign results

The Windows preview uses Sovereign.dll SHA-256 `1CE93C4E9B3B6F12A56FDA5B0AEDE4BD064466473F5B520EBCC3A18BC4906537`. The export staged 1,793 inputs and the regression build checked 937 files. Both use the same Core sources and game data. All 143 regression commands passed, including all 114 Seat commands. The Windows smoke test ran headlessly with dummy audio, a disposable profile and no live saves. It opened 765 government cards, exercised 748 district registers and checked the payday, recruitment, control group and demolition interfaces. This run cannot measure physical input, displayed frame times or audible playback.

### Reproduction

Run the main simulation commands above and the additional group below. The [progress report](Progress.md) links the Windows launcher and outstanding checks. Use PowerShell 7 with the packaged builds installed. The preview host builds a disposable command line client against each Windows assembly and removes it after use. A measurement day is the count of completed day transitions. The dates of declarations and peace come from each war record.

```powershell
foreach ($case in 'company-routes','coalition-wars','allied-relief','naval-orders','family-crossings','ai-levies') {
    dotnet $runner "--$case"
    if ($LASTEXITCODE) { throw "Failed $case" }
}
$build='0.17.16'
.\Tests\Measure-SeatDairy.ps1 -Build $build -Years 8
.\Tests\Measure-SeatDairy.ps1 -Build $build -Years 12 -StartAge 1 -Daily
foreach ($map in 17232,17263) {
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Seed $map -Strategy Delegate -Years 20 -Accounts -Nutrition
}
.\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Seed 17263 -Strategy Delegate -Years 20 -GuildLedger -Daily
.\Tests\Measure-SeatDiplomacy.ps1 -Build $build -Years 12
.\Tests\Measure-SeatDiplomacy.ps1 -Build $build -Years 8 -StartAge 14 -LocalStores
.\Tests\Measure-SeatMigration.ps1 -From 0.15.6 -To $build
.\Tests\Measure-SeatMigration.ps1 -From 0.17.15 -To $build
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.15 -To $build
.\Tests\Measure-NationLibrary.ps1 -Build $build
```

### Milk and market access

The [dairy results](DairyTrial01716.csv) cover six starting settings and eight years each. The [longer comparison](DairyRounds01716.csv) follows the Age 1 cooperative on 17441 for twelve years, using the same reload interval. Check the first eight year ends against the short run. The [delivery record](MilkRoute01716.csv) keeps changed bookings, collections, completed batches and year ends. The pasture count is a subset of butter batches. A routed pickup is a collection, and the product count includes both store and pasture batches. Neither measure indicates how many people ate the output.

In the Age 1 run the first routed pickup moved from day 188 to day 117. The first product followed on day 118. The cooperative booked ten rounds and collected three routed loads. Two of the six batches were churned in the field on days 202 and 237. Missed paydays fell from 45 to 41. There were no country-days below 98% meal coverage on that map. Output remains below the thirteen batches in 0.17.14, which had 65 missed paydays. In a separate comparison the more aggressive store-switching strategy also processed six batches, but caused eight days below the meal threshold. It was discarded.

An earlier route saved the day 221 pickup by finishing on day 222. The final booking logic changes the earlier path of that campaign. On the final build a comparable second delivery reaches the store on day 220 and finishes on day 221. A focused test covers the decision with two freshness remaining. It checks a last-day notice, read-only inspection, a recommendation to churn, an unstaffed pasture, exact product conversion, physical pickup, reload and rejection of excess pasture credit.

The [business comparison](BusinessRecovery01716.csv) uses two independent 20-country worlds, each running for 480 days. A missed payday counts one country with outstanding pay on one day. The [nutrition register](MealShortfalls01716.csv) counts days below 98% meal coverage. It also records residents with a deficit at dawn. A household allocation can leave several residents partly fed. Compare affected people as well as the number of days.

The two worlds recorded 133 missed paydays across 19,200 country-days, down from 160. All three changes were on 17263. The Architects’ Guild fell from 52 to 5, #209 fell from 2 to 0 and Electronics Manufacturer rose from 0 to 22. The 111 interruptions through year 12 did not improve. Debt issued and repaid each totalled 5,335 gold, with 10 gold still due at year 16 and none at year 20. Both versions recorded 34 honours. Combined year 20 population changed from 9,880 to 9,803.

Two meal shortfalls in 0.17.15 became one. On 17263 on day 332, six soldiers from the Cosmetics Company lacked a full meal. The country had 668.53 food and 95.972% coverage. Alternative depot routes were excluded after a comparison caused new civilian shortages.

### Relief and Timeless recruitment

On 17263 one experimental route cleared the original soldier shortages but led to four days below the coverage target. Discarding the route and keeping the local handoff resolved the shortage on 17232. In the next run, day 408 on 17263 left 28 civilians short at three houses. Their nearest stocked farmhouses were outside the local walk. The new check uses the existing delivery corridor and changes the middle post into a warehouse. It verifies that explicit orders, existing cargo and disabled distribution prevent the clerk from helping. The successful transfer costs exactly two meals for the two diners. The clerk retains the same position and workplace.

The zero-gold check sets each treasury to zero before each simulation step. It requires each of three computer nations to build barracks and field four fed levies while maintaining 97% meal coverage. It replays the first completed barracks and repeats the trial with 5, 16 and 38 founders using both storage models. Both the previous installed build and the first candidate reached only 6, 3 and 4 fed levies by day 64 with five founders and local stores. The middle town, Merchant Republic, had enough timber nationally. After the trainer returned, the town still held 143 timber with none close enough to pay for the kit. Automatic lumber workers can now choose a reachable receiving store within the barracks catchment. The route carries an actual load. The local five-founder trial reached 4, 4 and 4 by day 37 with the original limits.

### Independent governments

The [six starting conditions per government](CampaignSurvey01716.csv) produced 4,573 active starts out of 4,590, 37,110 decisions, 2,234 missed paydays across 838 starts and zero days below 98% meal coverage. Of the 467 starts that encountered a crisis, 333 saw a later clearance. The annual test recorded honours in 1,626 starts. These totals match 0.17.15. A day of wages missing and a country with missing wages use separate counters.

The [Timeless audit](CampaignAudit.csv) separately recorded 6,099 decisions, 80 governments with crises, 47 with a clearance, 69 missed paydays, one working institution, 619 later terms, 268 honoured and no wars. #011 and #070 did not act in that audit. The longer comparison uses one selected world and does not establish a roster-wide likelihood of war.

[Diplomacy](Diplomacy01716.csv) extends scenario H with the same twenty starting governments on seed 2412. The observer makes no declarations, injects no forces and issues no orders. All columns after Year are cumulative except Open, which records unresolved office warnings at year end. Reviews count fresh AI assessments observed at day boundaries. The unfavourable balance category includes financial reserves, food, defensive alliances and relative force quality. Demands use the claimant, target and start day. A war can end before the engine registers a battle. The test compares the participants, objectives, dates, office activity, terms, demands, cash and treaty counts after loading on day 12 and each year end. It does not infer the outcome of an unobserved negotiation.

The first year matched the existing H scenario with 17 active offices, four goals, 29 changes of term, 14 treaties and no wars. The first six years matched the initial replay on every shared measure. After twelve years the count was 18 active offices, nine goals, 402 term changes and 13 distinct demands. The Pirate Republic (#518) declared war against the Restaurant (#441) over iron on day 70. It ended on day 74. There were no registered battles. A separate controlled defence branch still completed three battles. Of 1,935 Timeless reviews, 1,502 found no current dispute and 330 ruled out escalation on reserves or the military balance.

The eight-year comparison started at Age 14 with local stores. It observed 19 active offices, two demands, two office crises that cleared, 20 missed paydays and two days of meal shortfalls. No war occurred. This comparison changes both starting Age and inventory rules, so it cannot isolate either effect.

### Compatibility

The 0.15.6 upgrade covered 144 governments, 576 countries and 584 distinct traits over 32 generated worlds. Four of the 20,160 named rate adjustments changed in Trade. The 0.17.15 upgrade covered all 765 governments and 1,530 distinct traits in 39 worlds. All 26,775 named adjustments matched. Both tests advanced a day and reloaded every world. Paid commitments for #191–194 kept their costs and stock through the next dawn and another save. The shared nation library was checked with isolated data. The preview uses schema 31. Earlier installations and live campaigns were excluded.

## 0.17.15 campaign results

The [Windows preview](../../Play%20SOVEREIGN%200.17.15%20Dev.cmd) uses Sovereign.dll SHA-256 `84D9A63F1DFA75A0947C84609978CB0418EC03CA360350065880E8C9C040C1A1`. All 959 core, view, data and project files checked against the export copy matched. The build passed all 137 regression commands, including 114 Seat commands. The packaged Windows library reproduced both business reports and the dairy report byte for byte against the chosen simulation candidate.

### Market recovery and payroll

On seed 17263 the original replay showed marketplace 5346 receiving no further supplies after the builders queued at warehouse 299. The comparison used a generated 0.17.14 checkpoint after day 408. Each branch ran through day 480 with a reload every six days.

| Supplier selection | Five working markets by day | Missed paydays in 72 days | Days below 98% meals | Final gold |
| --- | ---: | ---: | ---: | ---: |
| Nearest available alternative | 456 | 41 | 0 | 13.5 |
| Producer first, packaged replay | 444 | 30 | 0 | 73.3 |

The [fresh Guild replay](GuildPay01715.csv) took a different path because it could change supplier before that checkpoint. Market four opened on day 420 and market five on day 442. Missed paydays fell from 98 to 52. Payroll was fully covered from day 445 through 480. The [construction cases](../../Tests/FieldSupplyChecks.cs) check reservations, automatic and manual work, paused orders, a loaded carrier, pickup, delivery and save continuity.

The [two business worlds](BusinessRecovery01715.csv) used 20 countries per map, delegated decisions and 480 days. Count one missed payday per country-day with any unpaid amount. The 17232 run stayed at 77. The 17263 run fell from 129 to 83. The combined total fell from 206 to 160 with the first twelve years unchanged at 111. Both builds recorded 34 honours, 5,335 gold in principal issued and repaid, and zero final debt. [Two national meal gaps](MealShortfalls01715.csv) remained. Four soldiers went short on day 400 in #197 and six on day 332 in #207. The national meal threshold is 98%.

All [six dairy campaigns](DairyTrial01715.csv) collected milk within eight years. The Age 1 cooperative built one cart for eight wood and reused it eleven times. Missed paydays fell by 14 but the first collection was 37 days later. Other starting Ages collected on days 30–98. No run fell below the national meal threshold.

### Extended dairy comparison

The [12-year run](DairyRounds01715.csv) compares the same Age 1 world on 0.17.14 and 0.17.15. Each daily report reproduced its build’s first eight annual booking, collection, wage and meal totals. By day 288 missed paydays were down from 65 to 45 but completed batches were down from 13 to one. Both had zero national meal gaps. The report counts staffing, active routes, production goals and stock thresholds per year. Booking, collection, finished product, wage and meal counts are cumulative.

The [daily sample](MilkRoute01715.csv) follows what happened at pasture 895. During days 92–187, the pasture held three milk on 71 end-of-day samples. Store 85 had fewer than three on all 96 samples. Another store held three or more on 27 of them. These readings cannot rule out deliveries used during the day. From days 193–288 the selected store had no free space on 47 samples. On day 221 the collector took three milk from store 2459. The batch was insulated on day 222. Space was exhausted on day 223 and freshness fell to two on day 224. The batch cleared on day 225 without producing cheese or butter. The observations do not isolate a single cause.

A separate experiment tried another depot on a repeat booking when the usual store held less than three milk. It required three milk above the civilian reserve in a working depot on the same shore, with a path within the normal field range. It preferred the nearest qualifying store and checked the building ID for ties. This moved the first collection to day 101 and produced ten batches by day 288, but missed paydays rose to 61 and output stayed below the original 13. The preview retains its existing depot selection. Test the fiscal effect of rebooking after the first delivery before changing the rule.

For the extended run, use the two installed assemblies. The daily flag reports delivery and inventory values without issuing orders.

```powershell
foreach ($version in '0.17.14','0.17.15') {
    .\Tests\Measure-SeatDairy.ps1 -Build $version -StartAge 1 -Years 12 -Daily
}
```

### Government, diplomacy and compatibility

* All [765 Timeless term surveys](TermAccounts01715.csv) covered 24 days each across 1,843 recorded terms. The ledgers matched 68 observed missed paydays. They counted 1,525 laws, one repeal, one reform, 30 delivered programmes, one failed programme and no hearings. #034 recorded one coalition agreement kept, one broken and one repaired. The separate [coalition tests](../../Tests/SeatCoalitionChecks.cs) check that saving preserves those counts.
* The [six-start survey](CampaignSurvey01715.csv) had 4,573 active starts, 37,110 decisions, 838 starts with missed pay, 2,234 missed paydays, no national meal gaps, 467 crisis starts, 333 later clearances and 1,626 honoured starts. No government’s missed payday total changed from 0.17.14.
* The [independent audit](CampaignAudit.csv) recorded 6,099 decisions, 69 missed paydays, one working institution and no wars. The mixed 20-nation case had 14 treaties and no spontaneous wars. The controlled alliance fought three battles in 24 days. Neither case establishes natural wartime balance.
* [Upgrade results](Compatibility.md#verifying-imported-bonuses) include the original 584 traits, all preview governments and active bonuses across six source releases. The isolated nation library passed flag, edit, deletion, conflict and damaged-file cases.
* The Windows headless run checked 765 cards, guides, emblems and decision previews, 748 district registers, Treasury guidance, legislation, hearings, damaged imports, demolition and selection. The market alert’s logic was tested in simulation. Its placement and click behaviour still need an on-screen review. No timing or physical input claims are made from this run.

### Repeating the packaged checks

Use the local SDK and the versioned exports. Each host creates and clears its own test profile. The two campaign runs use normal delegation. Keep the daily Guild ledger separate from the counterfactual branch.

```powershell
foreach ($seed in 17232,17263) {
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build 0.17.15 -Accounts -Strategy Delegate -Years 20 -Seed $seed -Nutrition
}
.\Tests\Measure-SeatEarlyTrade.ps1 -Build 0.17.15 -GuildLedger -Daily -Strategy Delegate -Years 20 -Seed 17263
.\Tests\Measure-SeatDairy.ps1 -Build 0.17.15 -Years 8
.\Tests\Measure-SeatPlatforms.ps1 -Build 0.17.15 -Timeless -AllGovernments -Survey -Years 1 -Terms
foreach ($from in '0.15.6','0.17.14') {
    .\Tests\Measure-SeatMigration.ps1 -From $from -To 0.17.15
}
foreach ($from in '0.15.6','0.16.0','0.16.9','0.17.0','0.17.4','0.17.14') {
    .\Tests\Measure-SeatMigration.ps1 -From $from -To 0.17.15 -Sample -SourceDays 24 -TargetDays 24
}
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.14 -To 0.17.15
.\Tests\Measure-NationLibrary.ps1 -Build 0.17.15
```

## 0.17.14 campaign results

The [Windows preview](../../Play%20SOVEREIGN%200.17.14%20Dev.cmd) uses Sovereign.dll SHA-256 `39D49B2DE18390359123D4EAF8A8D65167E2649914800C0C9F0C032C1F7AD7D8`. The preview keeps a separate user profile and shares nation designs. Tests used generated accounts. We compared the initial export’s 1,793 source and asset inputs with the working tree, then checked the two changed simulation sources and two changed test files against the corrected build. The packaged one-year term survey matched the earlier ExportRelease survey byte for byte. The corrected simulation runner supplied the business and dairy comparisons.

### Comparing economic results

* In [two business campaigns](BusinessRecovery01714.csv), 20 countries each had 480 daily reviews per map. Play used Age 1, local inventories, seasons, ordinary reserves and delegated decisions. Count a missed payday once per country per day when anything is unpaid. A meal gap means national meal coverage below 98%. The term report instead counts any individual below 99% and separates field and local shortages.
* [0.17.13](BusinessRecovery01713.csv) had 221 missed paydays, 201 in the first twelve years. This version had 206, with 111 in those twelve years. On map 17232 short paydays fell from 162 to 77. On 17263 they rose from 59 to 129. Both trials finished with 34 honours and zero principal outstanding. Loans issued and repaid rose from 3,195 to 5,335 gold.
* The [two remaining meal gaps](MealShortfalls01714.csv) affected four soldiers in #197 on day 400 and six in #207 on day 332. No civilian was below the meal threshold on either day. A gap-free national average cannot prove every resident ate.
* Both Supermarket Chains paid every day, after 50 and 20 misses. The Architects’ Guild on 17232 improved from three to zero. On 17263 it went from four to 98, with 93 after year twelve. The initial candidate recorded 102. In the [corrected Windows replay](GuildPay01714.csv), the fourth market was still unfinished on day 480. The temporary rate hit 30% and the Guild was still short 42.77 gold. The same site had three assigned builders and 0% progress on all 77 daily samples from day 404 to day 480. The crew often reported hauling about 29 m away. The daily samples alone cannot distinguish a blocked pickup, a missed delivery or a pathfinding problem.
* In the [market recovery comparison](GuildRecovery01714.csv), the control and two copies started on day 414 with three markets. The experiment recorded only new missed paydays from days 415–480. The control missed 63. Cancelling the stalled site cut this to 21 and a fourth market opened on day 432. Cancelling and placing a replacement at least 10 m from the old site cut this to 17. The replacement opened on day 428. The two branches finished with five markets each. The original campaign matched its independent accounting replay for all 480 days. These were explicit orders in a generated test. The ordinary AI result remains 98 missed paydays over the whole campaign.
* In the [six eight-year dairy campaigns](DairyTrial01714.csv), all six delivered. The Age 1 cooperative equipped stalls on day 82, booked on day 92, and made its first routed collection on day 151. Its eight-year short paydays rose from 37 before the cart to 59. Repeated rounds can tie up resources before delivery. None of these six countries used a survey. A separate fixture verifies the six-wood survey, the range change, no free animals, expiry countdown and duplicate rejection on reload.

### Political and save checks

* [Term accounts](TermAccounts01714.csv) cover 18,360 days across 765 Timeless governments. Each retained all 24 days across current and historic leaders. Totals were 1,843 terms with reports, 68 short paydays, 1,525 laws passed, one reform, one repeal and 31 concluded programmes. Daily observation confirmed the 68 short paydays. The run contained no hearings. The focused tests checked 100 law challenges and both hearing verdicts. The 765 signature and 300 synergy challenges produced 376 kept and 689 broken promises on the corrected build.
* The migration tests loaded 32 generated worlds from 0.15.6 with 144 governments and 584 traits, and 39 from 0.17.13 with 765 governments and 1,530 traits. All survived a day and another save and reload. Paid orders for #191–194 retained stock and the next day’s outcome. Real player archives remain untested.
* All 137 release checks passed, including 114 Seat commands. The [annual survey](CampaignSurvey01714.csv) recorded 37,110 decisions, 4,573 active starts out of 4,590, 2,234 short paydays across 838 starts and no national meal gaps below 98%. The separate [audit](CampaignAudit.csv) observed 80 crises and no wars. Handovers matched 748 snapshots and ceremonies, including 710 transfers.
* Headless Windows checks passed for 765 government cards, the district registers, emblems, four-slot recommendations, hearing and programme controls, the meal and income warnings, subscriber eligibility, large formation orders and demolition. The isolated nation library checks covered flags, conflicts, edits, deletion and damaged files. The tests leave displayed frame timing, physical input, audio playback and graphical accessibility open.

### Repeat the 0.17.14 packaged checks

```powershell
$build = '0.17.14'
.\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Nutrition -Strategy Delegate -Years 20 -Seed 17232,17263
.\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -GuildLedger -Daily -CompareMarkets -Strategy Delegate -Years 20 -Seed 17263
.\Tests\Measure-SeatDairy.ps1 -Build $build -Years 8
.\Tests\Measure-SeatPlatforms.ps1 -Build $build -Timeless -AllGovernments -Survey -Years 1 -Terms
foreach ($v in '0.15.6','0.17.13') {
    .\Tests\Measure-SeatMigration.ps1 -From $v -To $build
}
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.13 -To $build
.\Tests\Measure-NationLibrary.ps1 -Build $build
```

## 0.17.13 campaign results

The [Windows preview](../../Play%20SOVEREIGN%200.17.13%20Dev.cmd) uses Sovereign.dll SHA-256 `0E74D9DDA280EFD822D1F214A38CB4982E8C613BA7C4B4CAC7CFBC07F7EBC0B5`. The economic, save and migration trials used the first export, `A342D13C33124C0BE9EDF9B91D5DE634D49C0DC1F86E02813BEC8BBDD245653B`. We then removed two experimental scheduling changes from View/Game.cs and updated their checks in View/InputChecks.cs. Simulation and economy sources were unchanged. Both exports passed the Windows smoke checks. The [performance report](Performance.md#01713-windows-preview) identifies the runs on each export. We checked 1,793 project inputs and 937 simulation inputs against the working files. The preview has a separate profile. The tests used isolated accounts.

### Food and pay over twenty years

Each map starts with 20 business governments, normal resources, delegated decisions, local inventories, seasons and Age 1. Over 480 days per country, we count one meal gap per country per day below 98% meal coverage. A short payday means at least one unpaid wage or upkeep bill in a country that day. Both maps use the same starting seeds in the [previous accounts](BusinessRecovery01712.csv) and [new accounts](BusinessRecovery01713.csv). Changes in one nation can alter its neighbours' results.

| Seed | Meal gaps | Short paydays | Final residents | Honours |
| --- | ---: | ---: | ---: | ---: |
| 17232 | 11 → 1 | 101 → 162 | 4,932 → 4,922 | 18 → 17 |
| 17263 | 20 → 6 | 184 → 59 | 4,697 → 4,906 | 18 → 17 |
| Total | 31 → 7 | 285 → 221 | 9,629 → 9,828 | 36 → 34 |

* On 17232, #208 cleared all eleven short days that had affected twelve residents in days 35–45. The previous nearby patches were depleted while fruit remained farther away. The early emergency harvest can now use separate paid camps. #191 went from 16 short paydays to three and #210 from 25 to zero. But #208 went from seven to 22 and #198, #199 and #206 went from none to 23, 50 and 15 respectively.
* #199 Supermarket Chain missed payroll every day from 168 to 217. All 50 occurred with low trust, 27 at the emergency sale limit and 47 before trade began. Markets became available on day 211. First receipts arrived on day 215. The unpaid total was 898.46 gold. The country went on to finish with 2,203.56 gold and no outstanding principal.
* On 17263, #207 cleared all 18 former household gaps. #206 went from 83 missed paydays to one. #210 went from 47 to eleven but had five new days below the meal target. We compared all twenty accounts for this map with a separate run before the movement and meal optimisations. All non-diagnostic fields matched.
* The [seven remaining gaps](MealShortfalls01713.csv) account for 32 observations of hungry soldiers and 19 of housed civilians. #203 on 17232 had seven soldiers affected on day 378. On 17263, #200 had 18 housed civilians affected on day 460 and #210 had five short days from 332–336. All seven had more than 490 units of national food after meals. Check local and field access separately. Repeated observations can include the same people.
* Across both maps the first twelve years had 201 short paydays, up from 200. The final eight years had 20, down from 85. Year twelve loan principal rose from 190 to 414. All 3,195 gold of principal issued in this release was repaid by the end. The early wage problem remains.

### Coverage beyond the two maps

* The [annual survey](CampaignSurvey01713.csv) checked 4,590 starts, six per government with four reloads per run. There were 4,573 active starts, 37,109 decisions, 2,235 short paydays across 838 starts, zero meal gaps, 1,626 starts with an honour and 333 later clearances among 467 starts with a crisis. The aggregate gained one decision. No government changed its total missed paydays in this survey.
* The separate [annual audit](CampaignAudit.csv) observed 6,099 decisions, 627 repeat actors, 69 countries missing payroll and one active institution. #011 and #070 were quiet in the audit and all their survey starts. The 20-country mixed scenario saw 17 active institutions and 14 treaties. Neither trial produced a spontaneous war. A prepared defensive alliance completed three battles over 24 days.
* The [Timeless roster](TimelessRoster01713.csv) repeated 68 short paydays across 35 countries with 12 still short on day 24. The [35 representatives](TimelessPlatforms01713.csv) recorded 24 short paydays, three meal gaps and 24 honours in four years. The [120 business starts](TimelessBusiness01713.csv) recorded eleven short paydays, no meal gaps and 87 honours over four years. All three samples matched the previous release on these measures.
* We extended [every Timeless country to four years](TimelessFourYears01713.csv) in its original world. The 42 worlds kept their initial neighbours, ordinary budgets, non-local inventories and a reload every six days. All 765 matched the one-year roster on first-year pay incidents and day 24 status. In total 154 missed at least one payday, including 119 that first missed after day 24. They lost 779 paydays across 73,440 country-days, 711 of those after the first year. There were zero meal gaps. Twenty-eight countries ran an institution. #070 alone remained inactive on government decisions.
* The [17-country comparison](PayrollFollowUp01713.csv) recorded 147 missed paydays in each release. Every one of the twelve short on day 24 paid in full by day 30. None of those seventeen was short at day 96. The wider trial exposed five other countries still short on day 96. In the [eight-year retest](TimelessEightYears01713.csv) all five paid in full at day 192. #125 missed 26 more paydays up to day 179. #577 missed 20 more up to day 121, with a longest run of 29 consecutive short days. Across all five there were 61 more short paydays and zero meal gaps.
* The [six dairy starts](DairyTrial01713.csv) installed stalls. In the [eight-year extension](DairyFollowUp01713.csv), #445 starting at Age 8 collected on day 79 after no collection in the previous build, made ten butter and six cheese and earned an honour. Age 11 collected on day 98 after day 81 in the previous release. It earned its honour but produced less. Age 1 still had no booked round or routed collection by day 192. The three extended starts recorded 41 missed paydays, down from 56, and no meal gaps. All 24 overlapping annual observations matched their four-year controls across both builds.

### Integration and compatibility

All 137 release checks passed, including 114 Seat commands. The food checks include actual harvest costs, insufficient supplies, a reserve, held cargo, paused automation and exact household debits. The fiscal tests cover market posts, payroll warnings and real construction. The Windows smoke checked the meal warning, emergency delivery, payday notice, receipt gap, trader advice, hearings, all 765 cards and emblem pairs, and 748 district registers. Headless tests leave displayed rendering, sound and human input unverified. See the [timing report](Performance.md#01713-windows-preview).

Generated 0.15.6 campaigns covered 32 worlds, 576 countries, 144 governments and 584 traits. Upgrades from 0.17.12 covered 39 worlds, all 765 governments and 1,530 traits. Both sets passed dawn and reload. Paid orders and supplies for #191–194 survived the upgrade and resave. An isolated shared-library test checked flags, conflicts, edits, deletions and damaged files. These checks do not cover every historical player save.

### Repeat the 0.17.13 packaged checks

Use PowerShell 7 at the repository root. Add `-Nutrition` to the account test to return a daily record for every gap. The diagnostic is read-only and checks that the number of rows agrees with the daily account.

```powershell
$build = '0.17.13'
.\Tests\Measure-SeatMigration.ps1 -From 0.15.6 -To $build
.\Tests\Measure-SeatMigration.ps1 -From 0.17.12 -To $build
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.12 -To $build
.\Tests\Measure-NationLibrary.ps1 -Build $build
.\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Strategy Delegate -Nutrition -Years 20 -Seed 17263,17232
.\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Strategy Delegate -Years 4 -Timeless
.\Tests\Measure-SeatDairy.ps1 -Build $build -Years 4
.\Tests\Measure-SeatPlatforms.ps1 -Build $build -Timeless -Years 4
.\Tests\Measure-SeatPlatforms.ps1 -Build $build -Timeless -AllGovernments -Survey -Years 1
$ids = 70,153,265,288,358,491,541,555,598,629,640,646,652,737,741,760,764
foreach ($v in '0.17.12','0.17.13') {
    .\Tests\Measure-SeatPlatforms.ps1 -Build $v -Timeless -AllGovernments -Survey -Years 4 -FollowUp $ids
    .\Tests\Measure-SeatDairy.ps1 -Build $v -StartAge 1,8,11 -Years 8
}
.\Tests\Measure-SeatPlatforms.ps1 -Build $build -Timeless -AllGovernments -Survey -Years 4 -FollowUp (1..765)
.\Tests\Measure-SeatPlatforms.ps1 -Build $build -Timeless -AllGovernments -Survey -Years 8 -FollowUp 125,139,177,409,577
```

## 0.17.12 campaign results

Use the [0.17.12 Windows preview](../../Play%20SOVEREIGN%200.17.12%20Dev.cmd). Its installed Sovereign.dll SHA-256 is `1BA0D2B567B76F2A6EB8658DD0DB606593B712268AE85F7EACCDA2A193BC5F7F`. The packaged trial assembly and installed assembly matched. The 1,793 project and 937 runner inputs matched the working files. Campaign data for this version stays separate from other builds. No player profile was used.

### Household and field shortages

We ran two maps for 480 days each, with 20 business governments per map, normal starting resources, Age 1, seasons, local inventories and delegated decisions. We count one gap per nation per day with meal coverage below 98%. Paydays measure a separate outcome. The [0.17.11 accounts](BusinessRecovery01711.csv) and [0.17.12 accounts](BusinessRecovery01712.csv) use the same worlds.

| Seed | Meal gaps | Missed paydays | Final residents | Honours |
| --- | ---: | ---: | ---: | ---: |
| 17232 | 69 → 11 | 172 → 101 | 4,748 → 4,932 | 17 → 18 |
| 17263 | 30 → 20 | 109 → 184 | 4,815 → 4,697 | 17 → 18 |
| Total | 99 → 31 | 281 → 285 | 9,563 → 9,629 | 34 → 36 |

* On 17232, #193 Clothing Store and #194 Merchant Republic previously missed the meal threshold on 27 and 30 days. Both now cleared it on every day. #191 Architects’ Guild missed 16 paydays, down from 40. #210 missed 25 after none. All 11 remaining food gaps occurred in #208 on days 35–45. Twelve housed civilians were affected each day and one unit remained in stock after meals.
* On 17263, #206 missed 83 paydays between days 264 and 354, up from zero. There was no emergency sale on those days. #210 went from 52 to 47, with its last missed payday moving from day 311 to day 227. Neither world had unpaid loan principal at the end. The decline in food shortages came with mixed payroll outcomes.
* The [daily observations](MealShortfalls01712.csv) count living residents with a deficit above 0.01 at the end of the day. They separate soldiers and housed and unhoused civilians. Stocks are national totals at that checkpoint. Local routes, edible stocks and reservations can restrict access. All 31 observations affected housed civilians, with 359 affected person-days. On 17263, #207 Cosmetics Company had 18 gaps between days 289 and 431 with between 468.70 and 695.19 food in national stock. #199 and #201 each had one. A separate 20-year replay on this seed reproduced every reported account field for all 20 governments.

### Roster and long campaigns

* The [six-start survey](CampaignSurvey01712.csv) covered 4,590 starts in 252 worlds with four reloads per country. It reproduced the prior totals of 4,573 active starts, 37,108 decisions, 2,235 missed paydays across 838 starts, no meal gaps and 1,626 starts with an honour. Of 467 starts with a crisis, 333 recorded a later clearance. These one-year checks did not expose the later shortages in the business trials.
* The independent [annual audit](CampaignAudit.csv) saw 6,099 decisions, 627 repeat actors, 69 countries with missed pay and no wars. #011 and #070 made no decisions there or across their six survey starts. In `--seat-crisis` a serving ruler and a disloyal province triggered the relevant responses. The prepared defensive alliance fought three battles in 24 days.
* The [Timeless roster](TimelessRoster01712.csv) recorded 68 missed paydays, 12 countries short on day 24 and 318 honours, unchanged. This is a subset of the survey. The [four-year business runs](TimelessBusiness01712.csv) also repeated their 11 missed paydays, zero meal gaps and 87 honours across 120 starts. The [35 category representatives](TimelessPlatforms01712.csv) had three meal gaps after four. Four additional missed paydays for #056 brought the total from 20 to 24.
* The [four-year follow-up](PayrollFollowUp01712.csv) retained the same 17 countries for comparison. Both versions missed 147 paydays. All 12 short on day 24 paid in full by day 30, with nobody short on day 96. An additional eight-year test of #491 in its original world on 17500 found the same 36 misses in each version. The longest run lasted 15 days. After day 77 it paid on time through day 192, ending with 54 residents and 415.22 gold.
* The [four-year dairy test](DairyTrial01712.csv) installed stalls in all six settings. Ages 5, 11 and 14 and Timeless made routed collections and earned an honour. Age 11 first collected on day 81 and Timeless on day 41. Ages 1 and 8 still had no collection by day 96. None of these six trials had a meal gap.
* The 70-year test ended with 835 residents, 142 treaties and no wars. Both countries reached Age 16. A dynastic victory was recorded on day 1,657. None of the ten final sampled references survived campaign release. This check does not establish an upper bound on memory use.

### Build and compatibility

All 137 Release checks passed, including 114 Seat commands. Run the [Release list](#final-release-checks) with `--living-world` and `--food-districts`. In the canceled trade check a separate petition spent five gold on day nine. The test now schedules the next petition beyond the observation period for that branch. The full buyer balance, zero delivered iron and all 18 unsold units remain required.

* All 765 governments saved and reloaded in the founding matrix with 12,240 immediate actions across 16 Ages. The 765 transfers preserved 383 active projects and 382 completed sites. The handover check covered 748 ceremonies and 710 inherited obligations.
* The headless Windows smoke passed the new household warning and delivery controls, decision cards, emblems, 748 district registers, dynamic treasury reserves, demolition, input scheduling and formation orders. The [performance report](Performance.md#01712-windows-preview) distinguishes internal event timing from physical input and displayed frames.
* Generated saves from 0.15.6 covered 32 worlds, 144 governments and 584 traits. The 0.17.11 set covered 39 worlds, all 765 governments and 1,530 traits. Both upgraded through a dawn and a reload. Paid orders for #191–194 survived. The isolated shared library checked flags, conflicts, editing, deletion and damaged files.

### Repeat the 0.17.12 packaged checks

Use PowerShell 7 at the repository root. Add `-Nutrition` to the account test to return a daily record for every gap. The diagnostic is read-only and checks that the number of rows agrees with the daily account.

```powershell
$build = '0.17.12'
.\Tests\Measure-SeatMigration.ps1 -From 0.15.6 -To $build
.\Tests\Measure-SeatMigration.ps1 -From 0.17.11 -To $build
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.11 -To $build
.\Tests\Measure-NationLibrary.ps1 -Build $build
.\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Strategy Delegate -Nutrition -Years 20 -Seed 17263,17232
.\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Strategy Delegate -Years 4 -Timeless
.\Tests\Measure-SeatDairy.ps1 -Build $build -Years 4
.\Tests\Measure-SeatPlatforms.ps1 -Build $build -Timeless -Years 4
.\Tests\Measure-SeatPlatforms.ps1 -Build $build -Timeless -AllGovernments -Survey -Years 1
$ids = 70,153,265,288,358,491,541,555,598,629,640,646,652,737,741,760,764
foreach ($v in '0.17.11','0.17.12') {
    .\Tests\Measure-SeatPlatforms.ps1 -Build $v -Timeless -AllGovernments -Survey -Years 4 -FollowUp $ids
    .\Tests\Measure-SeatPlatforms.ps1 -Build $v -Timeless -AllGovernments -Survey -Years 8 -FollowUp 491
}
```

## 0.17.11 campaign results

The [Windows preview](../../Play%20SOVEREIGN%200.17.11%20Dev.cmd) uses its own campaign profile and the shared personal nation library. The SHA-256 of the installed Sovereign.dll is `39AC7454DCF91425593C851C345DAC7C429DFDA21933410BB0B25769DC8CC951`. We compared 1,793 staged project inputs and 937 runner inputs with the working files. The trade, platform and dairy tests started against the staged export. Its assembly matched the installed copy. All 135 [Release checks](#final-release-checks) passed, including all 114 Seat commands.

* [Coverage](Coverage.csv) and the founding matrix checked 765 governments and all 12,240 government and starting Age combinations. The runner exercised all 53,550 native four-signature sets and 21,420 recommended completions of signature pairs, including seven with multiple links. These checks cover compatibility, limits and ordering. They cannot establish long-term strategic balance.
* The first Windows smoke exposed a test ordering problem. The recommendation check left four selected traits for a later test expecting two. Resetting the test draft to the two original signatures corrected the fixture. The fresh export passed the government cards, 765 emblems and medals, 748 district registers, hearings, treasury, 16 focusable sections at seven logical sizes, demolition, combat, animation and sound triggers. No display or audible playback was tested.
* Government transfers preserved 383 projects in progress and 382 completed sites. The handover trial checked 748 ceremonies and 710 transfers of obligations. In a prepared #656 career the 81-year-old protagonist died of old age on day 24. The successor had a fresh goal after reload. A separate defensive alliance branch saw three completed battles in 24 days. The ordinary 20-country run had 14 treaties and no war.
* The 70-year trial reached Age 16 for both governments. At day 1,680 there were 835 residents, 142 treaties and no wars. A dynastic victory occurred on day 1,657. After release, none of ten sampled references remained reachable. Long-run memory and actual displayed frame times still need measurement.
* Generated upgrade tests used 32 worlds from 0.15.6 with 144 governments and 584 traits, then 39 worlds from 0.17.10 with 765 governments and 1,530 traits. Each upgraded save crossed a dawn and reloaded. Four paid orders from #191–194 also survived. The shared library passed flag, conflict, edit, deletion, isolation and damage checks in a temporary home. No player save was used.

### Matched campaign outcomes

The [six-start survey](CampaignSurvey01711.csv) ran 4,590 starts, four reloads each, across 252 worlds. Against [0.17.10](CampaignSurvey01710.csv), the number of starts with an action rose from 4,570 to 4,573 and decisions from 37,050 to 37,108. Missed paydays fell from 2,255 to 2,235 and affected starts from 844 to 838. Sixteen governments improved and eight worsened. No day fell below 98% meal coverage. Both versions had 1,626 starts with an honour. Of 467 starts in crisis, 333 later cleared. #011 and #070 did not act in any of these six settings. The independent [annual audit](CampaignAudit.csv) found 6,099 decisions, 627 repeat actors, 69 governments with short pay and two active institution days for #019.

| Timeless sample | Missed paydays, old → new | Meal gaps | Honours | Other outcomes |
| --- | ---: | ---: | ---: | --- |
| [765 governments for a year](TimelessRoster01711.csv) | 88 → 68 | 0 → 0 | 318 → 318 | 35 missed pay, 12 were short on day 24, down from 14. #288 had no short pay. |
| [35 representatives for four years](TimelessPlatforms01711.csv) | 105 → 20 | 3 → 4 | 24 → 24 | 113 kept promises, up from 93. Five working institutions across 155 days. #241 kept three promises after none previously. Residents fell from 1,291 to 1,256. |
| [20 businesses on six four-year maps](TimelessBusiness01711.csv) | 90 → 11 | 0 → 0 | 88 → 87 | #192 on 17200 improved from 15 to one. #195 on that map went from three to six. Residents fell from 4,552 to 4,543. |

All three comparisons use 0.17.10 as the earlier version. The roster is the Timeless portion of the six-start survey. Avoid adding those paydays together. An active institution day counts a day in service. The same building can accrue many days.

The [four-year payroll follow-up](PayrollFollowUp01711.csv) covers the 17 countries that ended day 24 short in either release. It uses the complete original worlds and six-day reloads. For both builds the 17 first-year totals and day 24 flags exactly matched the full survey. Across this selected group, missed paydays fell from 252 to 147, including 216 to 120 after year one. All twelve governments still short on day 24 in 0.17.11 had a full payday by day 30 and none was short at day 96. #288 still missed nine later payments. #491 went from 21 to 36 total missed paydays. A zero in FirstPaidAfterShort means no day 24 shortfall or no later recovery. Use ShortDay24 to distinguish them.

[Twenty-year businesses](BusinessRecovery01711.csv) started in Age 1. On seed 17263 the [prior preview](BusinessRecovery01710.csv) missed 129 paydays and had 26 meal gaps. The new run had 109 and 30. #208 went from 71 missed paydays to 11 and last missed on day 65. #191 dropped from 11 to three and had no meal gaps. #210 went from three to 52. On 50 of those days there was no emergency payroll sale. Its last short payday was day 311 and it redeemed the remaining principal on day 331. #192 had ten meal gaps after none. The world finished with 4,815 residents, 17 honours and all 1,426 borrowed principal repaid.

On 17232 we also replayed [the released 0.17.10 assembly](BusinessControl01711.csv) with the same script. Across 20 years, missed paydays fell from 261 to 172, while meal gaps rose from 24 to 69 and residents fell from 4,890 to 4,748. #193 and #194 had 27 and 30 meal gaps after none in the control. At year twelve there were 132 missed paydays compared with 209 and 13 meal gaps compared with eight. Both ended with 17 honours and no unpaid loan principal. The new run repaid 1,299 principal. BusinessControl01711 identifies the comparison batch. Its rows describe 0.17.10. These are interacting economies and changes in a particular country's outcome can also reflect its neighbours.

In the [four-year dairy trial](DairyTrial01711.csv), all six starting settings installed stalls. Ages 5 and 14 made routed collections and earned the award. Timeless reached a routed collection on day 83 and made one cheese. Ages 1, 8 and 11 still had no collection by day 96. The earlier [diagnostic run](DairyTrial01710.csv) used a pre-release build.

### Repeat the 0.17.11 checks

Run the Release suite above with the [additional commands](#final-release-checks). Keep the seven campaign logs under the corresponding command names without leading dashes, such as `seat-court-campaigns.log`, in a disposable directory for Measure-SeatSurvey. Use PowerShell 7 from the workspace root for packaged checks.

```powershell
$build = '0.17.11'
.\Tests\Measure-SeatMigration.ps1 -From 0.15.6 -To $build
.\Tests\Measure-SeatMigration.ps1 -From 0.17.10 -To $build
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.10 -To $build
.\Tests\Measure-NationLibrary.ps1 -Build $build
.\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Strategy Delegate -Years 20 -Seed 17263,17232
.\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Strategy Delegate -Years 4 -Timeless
.\Tests\Measure-SeatDairy.ps1 -Build $build -Years 4
.\Tests\Measure-SeatPlatforms.ps1 -Build $build -Timeless -Years 4
.\Tests\Measure-SeatPlatforms.ps1 -Build $build -Timeless -AllGovernments -Survey -Years 1
$ids = 70,153,265,288,358,491,541,555,598,629,640,646,652,737,741,760,764
foreach ($v in '0.17.10','0.17.11') {
    .\Tests\Measure-SeatPlatforms.ps1 -Build $v -Timeless -AllGovernments -Survey -Years 4 -FollowUp $ids
}
```

See the [timing comparison](Performance.md#01711-windows-preview) for simulation delays, battle pacing and command latency.

## 0.17.10 campaign results

The final simulation build passed all 12,240 Age and government openings, including an enacted decision and reload in every case. The [coverage file](Coverage.csv) lists five choices after opening the Telecommunications Company. The founding advice run covered 4,590 starts. All 765 transfers passed, including 383 works in progress. The paired handover run checked 748 ceremonies and 710 transferred obligations over eight days each.

The crown and feudal courts reached Age 16 and recorded dynastic victory on day 1,657. At day 1,680 the simulation held 835 residents, four and three terms, 142 treaties and no wars. The retention check found zero of ten sampled references still reachable after release. The competition and commercial checks cover paid orders, failed deliveries and repairs. The programme run exercised 2,295 leader proposals, 765 signature and 300 shared challenges. All 765 tested recommendations preserved the original signature pair. Hearing cases covered offers for 100 active laws, original commitment failures, replays, changed costs, expiration, repeated orders, qualification, rejection and stale treaty partners.

Three diagnostic runs inform the changes. They used isolated builds before final tuning and must be distinguished from measurements of the packaged release.

* In [two 20-year Age 1 worlds](BusinessBaseline01710.csv) the 40 businesses borrowed 4,218 principal and repaid all of it. The year twelve and sixteen balances totalled 821 and 73. Electronics on 17232 cleared its principal on day 357, Real Estate on 17263 on day 388. Six-day reloads checked claims. The Guild still missed 28 late payments on 17263. The Software Cooperative had 35 shortfalls and the Telecommunications Company had 64, including 58 with trust below 40 after Market days. Those observations predate the cooperative and relay changes.
* In the [eight-government campaign](MixedCampaign01710.csv) on 17232, the Restaurant earned its award on tick 29,237, day 262, with three active kitchens, five stars and 46 reviews. The once-daily sample first observed qualifying conditions on day 314. The new probe checks for the first award after each tick. All eight governments earned an honour over twenty years. The Immortal never changed officeholder in this run.
* In the [dairy trial](DairyTrial01710.csv) an Age 14 start made two bookings, routed one collection and produced nine butter and four cheese by year four. Ages 1, 8 and Timeless had no stalls. Age 11 opened stalls but had no routed collection. Ages 5 and 14 earned the award. These results precede the final Car Brand and trading adjustments.

Use the same seeds and run the commands against a newly installed package to compare any tuning changes.

```powershell
.\Tests\Measure-SeatEarlyTrade.ps1 -Build 0.17.10 -Accounts -Strategy Delegate -Years 20 -Seed 17263,17232
.\Tests\Measure-SeatMixed.ps1 -Build 0.17.10 -Years 20 -Seed 17232
.\Tests\Measure-SeatDairy.ps1 -Build 0.17.10 -Years 4
.\Tests\Measure-SeatPlatforms.ps1 -Build 0.17.10 -Timeless -Years 4
.\Tests\Measure-SeatPlatforms.ps1 -Build 0.17.10 -Timeless -AllGovernments -Survey -Years 1
```

### Final Release checks

All 135 commands passed, including all 114 Seat commands. Run the 121 commands at the start of this file and the following 14 checks to repeat the suite.

```powershell
foreach ($test in 'field-command','battlefield','tactical','command-edges','food-field','food-industry','food-wild','workplaces','field-weapons','seat-coverage','seat-audit','expanded-worlds','presets','command-memory') {
    dotnet $runner "--$test"
    if ($LASTEXITCODE) { throw $test }
}
```

The independent annual audit recorded 6,099 decisions, 627 governments making repeat decisions, 81 crises with 48 later clearances and 69 governments missing pay. It observed 619 later terms, 268 honours, zero active institutions and no wars. Only 011 and 070 made no decisions. Controlled tests of institutions and wartime mechanics are separate from naturally occurring outcomes.

### Annual survey and long trials

The [six-start survey](CampaignSurvey01710.csv) ran 4,590 starts in 252 seeded worlds. Ages 1, 8 and 14 used local stores. Ages 5 and 11 and Timeless used national stores. Each country had four reloads. The [0.17.8 survey](CampaignSurvey0178.csv) used the same settings. Across starts, 4,570 took an institutional decision in each version. The number of decisions rose from 36,028 to 37,050 and the number of starts with an honour rose from 1,564 to 1,626. Short paydays fell from 4,514 to 2,255 and starts with short pay fell from 1,440 to 844. Compared with 0.17.8, 635 governments missed fewer paydays across their six starts, 130 were unchanged and none missed more. The results for longer campaigns and individual settings differ. Neither survey recorded a day below 98% meal coverage. Of 469 crisis starts in the new run, 333 later had a clear day.

* Warrior Monarchy and Authoritarian Federation made no decision in their six survey settings. Military Industrial State had no decision in two. Development Bank and Inventors’ Union each had one quiet start.
* For Warrior Monarchy, track the ruler’s service, the health of the army and whether an operational barracks exists. The [field attendant](../../Core/SeatStandard.cs) can be recommended in peacetime with a willing civilian, current wages, meal coverage of at least 99% and at least 20 gold above the reserve. [Controlled tests](../../Tests/SeatStandardChecks.cs) exercised casualties, an inquiry and succession.
* For Authoritarian Federation, compare a healthy capital with loss of access, loyalty below 55 or strain above two. The [recommendation test](../../Tests/SeatMandateReviewChecks.cs) verifies deliberate inaction in a healthy town and a charter recommendation for each of the three pressures. The survey records outcomes only. It cannot identify the condition behind any single quiet start.
* Dairy Cooperative took decisions only in Ages 5 and 14. Its four quiet seeds are 17441, 17448, 17451 and 17440. Inspect pasture staffing, cattle and warehouse access before interpreting the absence of a decision.
* The 12-year endurance trial observed 639 residents and retained none of its six sampled references after the simulation was released. The 14 payroll recovery controls passed. The six-setting business test also reconciled all 24 year-end reports with the detailed vehicle, Guild, Clothing Store and Merchant Republic ledgers.

### Windows package and campaign comparison

The side-by-side [launcher](../../Play%20SOVEREIGN%200.17.10%20Dev.cmd) uses a separate campaign profile. The package passed the headless smoke test with dummy audio. The first staging pass omitted the console wrapper. The matching Godot 4.4.1 Mono template, identical to the prior release's wrapper, was included before running smoke and installing. The 937 simulation inputs and 1,793 project inputs matched the workspace. The packaged Sovereign.dll SHA-256 is `DB37B6EBF44F446ABD1907D8E3CDD727DBC14024A5183940C7DFBAF639081D95`.

* The package opened 765 designs and guides, 765 decision previews, 748 registers after decisions, 16 focusable sections at seven logical sizes, local and joint hearing controls, signature motions, immediate command receipts, deferred routes and demolition safeguards. This cannot certify displayed controls, a physical mouse, audio output or a sustained desktop session.
* Migration from 0.15.6 covered 32 worlds, 144 governments, 576 countries and 584 traits. Migration from 0.17.9 covered 39 worlds with all 765 governments and 1,530 distinct traits. Each test advanced through dawn and another save. The four commitments in 191–194 kept the original orders and stock. The shared library handled flags, conflicts, edits, deletion and malformed inputs.
* [The Timeless survey](TimelessRoster01710.csv) found 88 missed paydays, 318 honours, 69 starts and 30 kept promises in the first year. Of 765 governments, 65 initiated a programme. The [35 four-year campaigns](TimelessPlatforms01710.csv) recorded 106 starts, 93 kept promises, three failures and ten pending reviews. The [six Timeless business maps](TimelessBusiness01710.csv) finished with 4,552 residents, 88 honours, 90 missed paydays and no days below 98% meals. The trial before the new subscription remedy had 85 short paydays.
* The [20-year final package run on 17263](BusinessRecovery01710.csv) recorded 129 short paydays and 26 meal gaps, down from 163 and 66 in the [development baseline](BusinessBaseline01710.csv). At year twelve the count was 111 and eleven, compared with 135 and seven. The Software Cooperative cleared its 17 gold on day 162 and had zero short paydays. Telecommunications missed 48 by day 216 and another 23 by day 239. It finished seven worse than the baseline. The Guild finished at eleven compared with 28. All 1,181 principal was repaid. The final population and honours were 4,792 and 17, down from 4,860 and 18. These are paired worlds and later outcomes include interactions between countries.

```powershell
.\Tests\Measure-SeatMigration.ps1 -From 0.15.6 -To 0.17.10
.\Tests\Measure-SeatMigration.ps1 -From 0.17.9 -To 0.17.10
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.9 -To 0.17.10
.\Tests\Measure-NationLibrary.ps1 -Build 0.17.10
```

## Meaning of each check

* `--seat-guild-payroll` runs six Timeless salary trials for four years alongside the Guild's neighbours. `--seat-guild-years` instead varies the starting Age and reports the Guild, Car Brand, Clothing Store and Merchant Republic each year.
* `--seat-collections` checks hand weaving, prices, old inventory, launches, the winter boundary and invalid saves. `--seat-enterprise` includes the two-house market trade, personal investment, partial loss, market interruption and recovery.

* `--seat-fleet` compares manual orders and delegation at all six manufacturing settings. It checks the named market, interrupted shifts, changing buyers, inventory, refitting, service, costs, invalid orders and five damaged saves. `--seat-culinary` now compares actual milk output after a reload with and without the stalls. Run `--food-husbandry` for the underlying livestock rules.

* `--seat-architects` exercises paid bids, alternative ways to qualify, delivery identities, older contracts, destruction, occupation, amendments and transfer. `--seat-guild-years` keeps 191–210 in play through four years. Each Guild row records seed, day, commissions, rejections, models, amendments, decisions, missed paydays, crisis days, gold, term, active brief, delivered, required, honours, days qualified without pending work, days qualified with work, days awaiting approval, district, score and threshold.
* `--seat-briefings` reads the opening advice twice, across a reload, in 234 twenty-country or smaller worlds. The first six columns after the ID cover Ages 1, 5, 8, 11, 14 and Timeless. The last two give the Timeless reason and a sample of board labels. It compares complete choice IDs, names, detail, prices, priorities, blockers and recommended decisions. It checks that inspection leaves the original save unchanged.

* `--seat-hold` exercises the duty wheel, protected shifts, vacancies, succession, shortages and relief. It includes invalid data checks. `--seat-feudal` includes changes of service and a delayed baronial agreement. `--seat-faith` includes the family chronicle under all five stages and Timeless. `--seat-defence` checks fractional output, deadlines, overtime and delivery. `--seat-tasks` covers limited repeat orders and personal control.
* `--seat-highlands-campaigns` runs 001–003 and 121–190. `--seat-frontier-campaigns` runs 191–765. The five earlier regional commands supply the other 117. See [the six-start survey](#0170-campaign-results) for the exact seeds and report commands.

* `--seat-registry` forces an active appeal, the last hearing date, the limit on extensions, lost processing capacity, succession, reload, expiry and government change. `--seat-executive`, `--seat-corporate` and `--seat-mandate` exercise the other [executive decisions](Ministries.md). `--seat-collective` and `--seat-kin` exercise [contracts and household promises](Commons.md).
* `--seat-records` runs matched manual and delegated decisions for all 765 governments and checks saved decision receipts and invalid input. `--seat-handovers` also checks the full eight-day sequence for 018–765, transfer with business pending for 056–765 and both inclusive and dawn deadlines.
* `--seat-ministry-campaigns` and `--seat-commons-campaigns` report catalogue number, starting Age, seed, local storage, decisions, fees, closing treasury, missed pay and meal days, crisis days, clearances, honours, population and action IDs. See [the six starts per government](#0169-campaign-results).

* `--seat-districts` covers 018–025. `--seat-civic-cases`, `--seat-ballot-cases` and `--seat-community-cases` cover 026–035, 036–045 and 046–055 respectively. Each tests a branch after founding. See [the registers](Districts.md) for the intended choices.
* `--seat-district-campaigns` and `--seat-ballot-campaigns` use the same columns as the earlier court trials below. `--seat-handovers` compares manual and delegated choices in paired worlds. The [campaign report](#district-campaigns) gives seeds, settings, outcomes and limits.

* [Courts 004–017](Mechanics.md#systems-added-in-0167) have eight focused commands. Each includes eligibility, effects and save or replay checks. The new fixtures include real household and minister IDs, controlled votes, deliberate hardship and prepared local supplies. They test the rules separately from ordinary economic outcomes.
* `--seat-patrician` includes three [matched tender starts](#matched-tenders) and checks both phases of an auction with a recognised returning nation. `--ages-identity` separately checks a 21st country, research and a passenger in flight across absorption and reload.
* `--seat-court-campaigns` runs 14 neighbouring courts through 24 days in six separate worlds. Seed 16700 plus starting Age. Timeless uses 16700. Ages 1, 8 and 14 use local inventories. Ages 5, 11 and Timeless use national stores. First four compatible signatures, food, seasons, living population, AI control and optional victories. Every six days, compare government state, offices, inventory, treasury, population and Age across a reload. Output columns are charter, starting Age, seed, local inventory, decisions, fees, ending gold, missed paydays, low meals, crisis days, clearances, honours, population and unique choices.
* `--seat-recovery` follows 13 governments over four years in six ordinary survey worlds. It repeats the three original day-24 stress checks on 101, 416 and 570. Report rows give charter, seed, elapsed days, misses, last miss, misses with both export materials at their floor, cumulative unpaid gold, low meals, first staffed market, wage-sale days, current Age, treasury and population. A zero day means the event was absent.

* `--seat-payroll-rules` runs the [treasury checks](Payroll.md) in both inventory modes and with both monetary systems. `--seat-fiscal-ai` checks [staffing, discretionary fees](FiscalAI.md) and a reused household roster. `--administration`, `--ages-ai` and `--ages-integration` exercise existing purchase, logistics, research and Age progression rules.
* `--seat-payroll` compares four governments on two seeds across Ages 1, 4, 5 and 6. `PAIR` rows show seed, starting Age, government, elapsed days, first missed payday, days with missed pay, unpaid gold, days below 98% meal coverage, first staffed market, first six-day recovery after a miss, current Age, treasury and population. A zero day means the event was absent by that checkpoint.
* `--seat-elective` checks the [electors and the royal ballot](Elective.md). `--seat-royal` includes the [ducal inheritance and customs](Duchy.md) scenarios. The Windows smoke also opens their registers.

* **seat-audit** runs a year in each of 39 worlds with 20 governments in the first 38 and five in the final world. Seed 16601 onwards, catalogue order permuted by multiplication by 137 modulo 765. Each nation selects the first four compatible signatures. Starting Ages cycle from 1 to 16. Food, living population, seasons, diplomacy and optional objectives are enabled. No treasury changes are made by the test. On days 12 and 24 it saves and resumes, comparing political state, leader, national stores, queue, population and Age. The console observer records distinct choice IDs and posted fees. Posted fees exclude payments made inside individual actions. Timings use whole game days.
* **seat-transfer** changes the founding government to a parliament or, for the parliamentary starting identity, a monarchy. A funded decision, an active building project, a patrol in a company, a research queue and cabinet appointment precede each transfer. The comparison includes stores, liquidation, titles, officer history, nontransferable signatures, previously named heirs and dormant project effects. It finishes incomplete construction on a reloaded copy.
* **seat-envoys** checks all thirteen [state visits](ForeignOffice.md), reciprocal marriage records, expiry and restoration of refuge, missing requirements, consent, AI reception, reserves, signed reloads, payment, broken pacts, expired offers, recall, war, changes of government and rejection of malformed appointments.
* **seat-coalitions** exercises opposition, regional returns, changes of priority, promises, deadlines, repeal, reconciliation and AI. **seat-crisis** checks seven conditional decisions plus a 20-nation campaign, an alliance and legal war in a fork, military defeat, hunger and assisted recovery. See [crisis evidence](Crises.md).
* **seat-projects**, **seat-leadership**, **seat-tasks**, **seat**, **seat-adventure** and **seat-competition** now include report use, confidence votes, standing proposals, kitchen operations, prize receipts and club records respectively.

* **governments** covers catalogue identifiers, generated profiles, legal combinations, exclusive signatures, synergies, leadership/trait settings, older profiles, selection and loading. Retain all old government-specific checks when changing counts.
* **seat** covers a distinct opening decision, repeatable previews, rejection of unknown actions and unaffordable priced openings, duplicate action prevention, reload and three staggered daily reviews per implemented institution. It also covers all 200 enactments and repeals using controlled constituencies, voluntary charter constraints, actual recipe consumption, a referendum in progress, a hunger caucus, detached political history, saved succession reform, schema 30 migration and malformed data.
* **seat** also plays decisions on consecutive days with intermediate reloads for the new executive family 056–065. Cases include appointment and mediation, an oath register, personal decrees, a congress, the surrender of emergency powers, reassignment of officers, delivery of a courier order exactly once, withdrawal of a construction quota and the six-vote council. These are scripted opening routes.
* **seat-corporate** checks #066 with industrial shareholders, employee representation, blocked concessions, council participation, legislative and leadership votes, a strike, arbitration, ownership transfer and rejection of duplicate holdings. The tender checks use seven starts across Timeless and the five Age bands. A pending purchase is restored before testing settlement, forced transfer, arbitration, withdrawal, expiry, vacancy, executive replacement, loss of the workplace and constitutional reform.
* The updated **seat-mandate**, **seat-collective** and **seat-kin** commands cover the additional scenarios through 120. The full set of family commands covers the roster through 765. They use controlled conditions to test follow-up decisions, resource changes, failure or recovery, and selected persistence and Age paths. Some scenarios advance only the institution clock. They complement the simulation loop in **seat**. See [the implementation map](Mechanics.md) for boundaries.
* **seat-dynasty** covers a recognised succession and a contested accession with real signatories. **seat-exam** exercises appointment, forced ties, expiry, empty pools and recovery in Timeless and five starting Ages. **seat-personal-track** checks all 40 character goals under suitable world settings. It supplies earned thresholds for most goals and tests the live handover, death and retirement paths separately.
* **seat-season** starts 39 all-computer worlds with 765 national profiles, four selected traits where compatible, 120 gold per nation, food inventories and diplomacy. It advances the real simulation for 12 days per world with two in-memory reloads. A separate four-year run exercises 001, 266, 659 and 765 in one world with annual reloads. The checks bound the political ledgers and compare decisions and histories after restoring. This does not certify balanced outcomes or total memory usage.
* **political-transition** exercises the AI crisis in Briar Crossing, including an actual referendum, split, reunification, deferred recognition, military refusal and 31 daily save comparisons. The Ranger Compact now defers discretionary map spending when residents need food, pay is missing or suitable patrols are unavailable.
* **seat-dynasty**, **seat-royal**, **seat-republic** and **seat-executive** run the focused scenarios for 001–065. **seat-legacy** checks the three optional multi-reign victories, including interrupted reigns, automated decisions, controlled transfers and active play after a win.
* **seat-tasks** checks approval, order, budget, hardship, leader and charter changes. **seat-attention** checks alerts, price and research restrictions, gated contacts, resolutions and reloads. **seat-evolution** verifies contextual labels, the esports timeline, Classic mode and that presentation changes do not confer research or change costs.
* **seat-matrix** creates 20-nation batches and partial final batches for all 765 identities in Timeless. It then starts each supported institution in each of 16 Ages and queries its action board after loading. It executes the highest priority available opening with the original resources at that starting Age, then reloads the whole batch and compares institutional accounts, minutes, action dates and Ages. It cannot verify the graphics or the full progression between Ages.
* **seat-coverage** reruns the institution openings and save checks before emitting a row for every catalogue ID. The SaveReload column records a save with an action applied. DecisionAlert and TaskReload check the initial prompt, a pending unapproved task across a save, and clearance after the manual action. The matrix separately covers founding saves.
* **seat-leadership**, **seat-competition**, **seat-adventure**, **seat-events** and **seat-projects** check targeted election, ministry, competition, character, prize, political identity, event and physical construction paths. Event responses share effect rules. The exhaustive fixture tests all response paths under controlled conditions. Trigger frequency and story quality still require campaign testing.
* **Godot smoke** covers the actual scene tree including keyboard and pointer handling, government browsing, comparison, favourites, four choices, leadership preferences, navigation with no campaign mutation, building, orders, field and save regressions. Headless tests cannot assess final visual layout, displayed latency or GPU performance.

Use [the pacing notes](../../PACING.md) for the copied-checkpoint workflow. A 120-second campaign or 40-second battle replay uses the headless release console executable, never the active player's process. Graphical and desktop-level tests require an idle desktop. Do not direct simulated input at the player. Purge generated profile directories, test worlds, intermediate binaries and build logs after each run. Retain the versioned deliverable and checked reports.

## Repeating the headless measurements

In PowerShell, the [replay runner](../../Tests/Measure-SeatReplay.ps1) uses the separate preview by default. It creates an isolated profile, checks the sample counts, returns the full report through the pipeline and clears successful test files. Use a copy of a JSON checkpoint with the same population and settings. Without an explicit path, the campaign requires exactly one *.trial.json in .tools/pacing. Run the trials sequentially. For 0.17.3, run the spread battle and then the campaign. Use the other calls for historical comparisons and optional 41 Hz battle runs. The 0.16.4 report starts with the spread battle and one current campaign run, then repeats the same spread test on 0.16.3 and 0.16.4. The other commands are available for comparisons.

```powershell
$reference = .\Tests\Measure-SeatReplay.ps1 -Build 0.15.6 -BattleHz 41
$current = .\Tests\Measure-SeatReplay.ps1 -BattleHz 41
$spread = .\Tests\Measure-SeatReplay.ps1 -BattleHz 40 -Spread
$campaign = .\Tests\Measure-SeatReplay.ps1 -Trial campaign
$controlBattle = .\Tests\Measure-SeatReplay.ps1 -Build 0.16.3 -BattleHz 40 -Spread
$repeatBattle = .\Tests\Measure-SeatReplay.ps1 -Build 0.16.4 -BattleHz 40 -Spread
$oldCampaign = .\Tests\Measure-SeatReplay.ps1 -Build 0.16.2 -Trial campaign
$priorCampaign = .\Tests\Measure-SeatReplay.ps1 -Build 0.16.3 -Trial campaign
$current.firstEventToCommit
$spread.queuedOnArrival
$controlBattle.firstEventToCommit
$repeatBattle.firstEventToCommit
$campaign.dayWork
$oldCampaign.dayWork
$priorCampaign.dayWork
```

The historical battle probe uses 40 Hz and an input every ten passes. Use the default arguments for that probe. At an eight-tick simulation rate this can repeatedly sample the same phase. The Spread switch uses eleven passes in 0.16.0 through 0.17.3 so a stable clock visits all five phases. The 41 Hz setting keeps the older ten-pass interval and works in each build. A dawn key has priority over a simultaneous pointer event. A burst counts as one sample starting with its earliest event. Every sampled burst belongs to exactly one arrival group. These numbers end when a consistent game state is available. They exclude GPU rendering and desktop input.

For the opt-in Windows graphical trial, first inspect `.\Tests\Measure-Battlefield.ps1 -Build 0.17.3 -WhatIf`. The live game must be closed and the desktop free before executing the windowed trials. The existing script retains its 0.15.6 default. The 0.17.3 windowed option has only received a command preview.

## Following up the AI campaign

The 0.16.4 twelve-day sample recorded no institutional actions for 011, 031, 070 and 445. Each reached ten delegation reviews. A test-only observer inspected the actual decision board at each review. In all 40 cases there was at least one legal manual choice with zero priority and no recommended action. A zero priority deliberately keeps a choice out of delegation under its current conditions. A legal action can be premature or expose the nation to a deadline before it can perform the work.

The test prints the leading hold reason, with one available manual choice for each group of identical observations. These are two different pieces of information. For example, the AI can lack arrears to repay while a federal transfer is legal but low priority. Check the following conditions to distinguish appropriate caution from an AI unable to create its own opportunities.

The table retains the original 16 cases from 0.16.3 for future spot checks. Twelve of them acted in the new sample.

| Catalogue IDs | Decision | Follow-up conditions |
| --- | --- | --- |
| 011 | Royal standard | Put the ruler into field service and review after a fresh day |
| 031, 070 | Transfers and jurisdiction | Compare a province below 70 loyalty in 031 with one below 55 in 070. Also check strain above two and broken capital access in 070 |
| 167, 170 | Border and guard service | Place a supplied experienced company near the border or a consenting patron |
| 175, 176, 221 | Patrols, officer class and protection | Check fit personnel, pay, food, movement orders and field attendance |
| 223, 232 | Timely shipping and overseas credit | Enable inventories and arrange a paid supply treaty with a viable sea route |
| 260 | Archaeological fieldwork | Use a documented lost structure and a rested available guide |
| 271, 280 | Vocational placement and retraining | Leave a staffed trade vacancy near the learner. For retraining, use someone with a different trade on record |
| 277 | Visiting scholars | Complete a research pact with a friendly nation and arrange a visiting appointment |
| 445 | Dairy collection | Supply a store with three fresh milk units and keep an agent free |
| 660 | Personal relief | Check eligible emergencies or public trust below 50 and follow the actual outcome for three days |

## Longer campaigns

Run `--seat-endurance` for a four-nation, twelve-year simulation or `--seat-generations` for hereditary courts. Both use normal simulation ticks from seed 12164 on a large map, with diplomacy, living population, Ages 1–16 and both optional victory settings enabled. They use the ordinary starting resources, Classic food and no national traits. All seats are computer-controlled. There are no forced deaths, opponents, leadership changes, extra funds or manufactured match results.

Both tests verify the treasury, review date, institutional accounts and register bounds every day. An annual in-memory reload checks leaders, political history, accounts, minutes, honours, projects, approvals, both victory registers, population and Age. Output order follows the catalogue numbers in the test. Terms report the highest term serial observed. Project days count days with an active institution. Parent depth follows recorded parent links, including accelerated childhood. It cannot measure the number of generations that have actually held office.

The hereditary sample ends at an annual checkpoint when both governments have reached at least their third term and the Crown has earned the dynastic award, or after 96 years. At least one succession per court is required. Three different terms do not establish eligibility for a dynastic victory. Neither test checks frame timing, physical memory use or user input.

## 0.17.9 campaign results

[Play the Windows preview](../../Play%20SOVEREIGN%200.17.9%20Dev.cmd). The only new gameplay rule since 0.17.8 concerns automatic sponsorship by Timeless computer governments. During the first two years after a charter is founded, they protect twelve recent net paydays before accepting a new programme. Previously they protected two. After the opening window they use two again. The fixed reserve and normal affordability tests still apply. No current pledge is cancelled. The rule does not change player choices, player delegation or campaigns with Ages.

The [765 Timeless starts](TimelessRoster0179.csv) used the 42 government groups, seeds and national inventories of the earlier six-start survey. Each country played one year. The packaged assembly reloaded every six days. Short pay fell 7.9% from 2,347 to 2,161. Of 765 countries, 170 improved, 554 were unchanged and 41 missed more paydays. At the last observation 25 were still short. Vocational College went from two to seven and Virtual Nation from four to eight. Meal gaps stayed at zero. Population went from 11,810 to 11,809 and honours rose from 256 to 261. 52 countries made 55 promises. Of these, 24 were kept, none missed and 31 pending. The early restriction delays some pledges.

### Compare the Timeless trials

Use the release setup above, then run the following checks. For a comparison with an earlier Windows export, keep its separate development folder.

```powershell
foreach ($name in 'seat-programmes','seat-fiscal-ai','seat-payroll-rules','seat-tasks','seat-attention','seat-collections','seat-architects','seat-coalitions','seat-season','seat','seat-coverage','seat-guild-payroll') {
    dotnet $runner "--$name"
    if ($LASTEXITCODE) { throw "Failed $name" }
}
foreach ($version in '0.17.8','0.17.9') {
    .\Tests\Measure-SeatPlatforms.ps1 -Build $version -Timeless -Years 4
    .\Tests\Measure-SeatPlatforms.ps1 -Build $version -Timeless -AllGovernments -Years 1 -Survey
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build $version -Timeless -Accounts -Strategy Delegate -Years 4
}
.\Tests\Measure-SeatMigration.ps1 -From 0.17.8 -To 0.17.9
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.8 -To 0.17.9
.\Tests\Measure-NationLibrary.ps1 -Build 0.17.9
```

The [six Timeless maps](TimelessBusiness0179.csv) each ran for 96 days with national stores. Missed paydays fell from 643 to 415 (35.5%). Of 120 starts, 48 improved, 60 were unchanged and 12 worsened. The Guild fell from 48 to four short paydays and earned all six honours. Car Brand fell from 69 to 22, Clothing Store from seven to three and Merchant Republic stayed at two. Neither version had a meal gap. Total honours fell from 86 to 84 and residents from 4,532 to 4,437. One business world is shared with the wider one-year survey. Do not add the two sets together.

The [35 Timeless representatives](TimelessPlatforms0179.csv) played for four years with local stores. A trial that kept twelve paydays in reserve indefinitely cut short paydays to 493, but only 12 of 35 governments began a programme. It was discarded. With a two-year limit 32 started, matching the previous build. Governments 266, 426 and 696 did not start one. The reduced number of pledges is a cost of protecting the early treasury.

| Rule | Started | Kept | Missed | Pending | Short paydays | Meal gaps | Honours |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.8 | 117 | 105 | 3 | 9 | 547 | 6 | 24 |
| Permanent reserve trial | 31 | 24 | 2 | 5 | 493 | 6 | 23 |
| 0.17.9 | 88 | 74 | 3 | 11 | 533 | 4 | 23 |

The 12 release checks above passed against the same Core sources used for export. Their inputs matched all 936 files in the isolated test project. All 1,792 export inputs matched as well. The assembly version is 0.17.9.0 and its SHA-256 is `E62A36D97BA28A56CB81B6F7EFE66F7B2CD6C1BCBB52DC4FDFFB326C15CF8FBB`. The preceding 123-command run applies to 0.17.8. See the [headless replay timings](Performance.md) for timing and load caveats.

The installed Windows export passed headless smoke without reported errors or warnings, including all 765 cards and 748 district registers, payroll and programme controls, alert navigation, demolition, input dispatch and large formations. The Windows package reproduced all 35 four-year category rows from the isolated trial. In 39 generated 0.17.8 worlds all 765 countries and 1,530 distinct traits survived the upgrade, the next dawn and reload. Paid work for 191–194 retained stock and order state. Shared nation tests passed with imported flags, conflicting names, edits, deletions, isolation and damaged files.

## 0.17.8 campaign results

[Play the Windows preview](../../Play%20SOVEREIGN%200.17.8%20Dev.cmd). See the [payday forecast and local relief rules](FiscalAI.md) and [Restaurant guide](Restaurant.md). The tests use separate profiles and generated countries. The before and after comparisons keep the same campaigns, seeds and settings. An annual test below is 24 game days.

### Reproduce the batch

Run the build at the start of this document in a disposable workspace. The Windows probes below use the assemblies from the installed preview folders. Use PowerShell 7 at the repository root.

```powershell
foreach ($name in 'seat-payroll-rules','seat-fiscal-ai','seat-tasks','seat-attention','seat-programmes',
    'seat-collections','seat-architects','seat-coalitions','seat-events','seat-envoys',
    'seat','governments','seat-legacy','seat-evolution','seat-leadership',
    'seat-transfer','seat-crisis','seat-coverage') {
    dotnet $runner "--$name"
    if ($LASTEXITCODE) { throw "Failed $name" }
}
foreach ($build in '0.17.7','0.17.8') {
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build $build -Accounts -Strategy Delegate -Years 12 -Seed 17263,17201,17232
}
.\Tests\Measure-SeatPlatforms.ps1 -Build 0.17.8 -Years 1 -AllGovernments
.\Tests\Measure-SeatPlatforms.ps1 -Build 0.17.8 -Years 4
.\Tests\Measure-SeatMixed.ps1 -Build 0.17.8 -Years 16 -Seed 17232 -StartAge 1
.\Tests\Measure-SeatMigration.ps1 -From 0.17.7 -To 0.17.8
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.7 -To 0.17.8
.\Tests\Measure-NationLibrary.ps1 -Build 0.17.8
```

### Fiscal and government checks

The Release build produced no warnings or errors. All 936 simulation runner inputs and 1,792 exported project inputs matched the working sources. The Windows assembly version is 0.17.8.0 with SHA-256 `5CBE7B27A485E50E20DDE1C1FBF1EF98A61F6341250FD752D45D3B3A177B6EC7`.

* All 18 commands above passed. The [765-row coverage report](Coverage.csv) was unchanged. Every government took an opening decision and passed a save round trip and three daily reviews. All 765 charter changes succeeded with 382 finished sites and 383 active jobs. These checks do not grant full design approval.
* Fiscal cases checked player consent, actual transfers from residents, daily and household limits, available cash at a fee boundary, partial repayment, the one-time premium, stopping new issues, reload and corrupt accounts. The reserve checks covered Timeless and Ages, manual control, crises and an approved decision. The existing wood and stone sale tests passed for all four combinations of currency and local stores.
* Programme tests covered 2,295 leader proposals, 765 signature challenges and all 300 registered synergies. Other checks covered 500 petitions, 1,000 resolutions, 200 enactments and repeals, 14 visits, 150 personalities, four voting systems, 25 cabinet roles, three dynastic courts and 23 charter objectives. A 20-nation crisis test reached 17 active institutions, 29 changes of term, 13 treaties and no wars. The separate ruler-loss trial ended with five survivors and full meals.

### Full simulation suite

All 123 commands passed across release runs of 0.17.8. The initial 18 were followed by 104 immediate passes and a successful recovery rerun. The only test source changed during the extended run was `Tests/SeatPayrollRecovery.cs`. All 936 inputs to its separate rebuild were verified again. The old 0.17.5 sample expected 21 residents for Council of Clans and four missed paydays for Comedy Club. Both 0.17.7 and 0.17.8 independently produced 19 residents and five missed paydays. The test now checks those exact values. Dividend, meal and treasury checks remain in place. The separate [day-24 audit](CampaignAudit0178.csv) agreed on year-end cash, population, missed payroll and meal gaps for all 14 recovery cases. Over four years the 14 countries missed 154 paydays with 1,520.35 gold unpaid. The last miss was on day 56. No meal gaps occurred and four still had no staffed market at the end.

Across 39 worlds with different starting Ages, 763 of 765 governments made 6,099 decisions. Only 011 and 070 stayed quiet. 627 acted repeatedly. Of 81 with a crisis, 48 had a later clear day. There were 188 short paydays across 69 countries and 268 countries with honours. No working institutions or wars were observed. This audit uses different placements and rules from the six-start survey.

The opening matrix passed all 12,240 combinations. Save time had a median of 6.70 ms, P95 of 15.41 and maximum of 872.97. Load time had a median of 40.15, P95 of 52.86 and maximum of 277.24 ms. The eight-day comparison matched 2,955 decisions and 3,029 abstentions with 748 handovers and 710 transfers.

### Economic comparison

The business test starts governments 191–210 at Age 1 with seasons, local inventories, living population, diplomacy, food, charter victories and royal legacy. Each row covers 288 days for one government. One short payday means at least one worker or soldier missed payment that day. Meal gaps count days under 98% coverage. The amount unpaid includes upkeep. First trade means market income above the emergency sale. The store's collection and the republic’s two endorsements are recorded on their own rows. Zero for an event date means it was never observed.

The 0.17.7 reference had 709 short paydays. Of these, 680 came before the first ordinary market receipts and 322 coincided with the emergency sale limit. These groups overlap. The [accounts](../../Tests/Measure-SeatEarlyTrade.ps1) separate wages from upkeep and record six-day save checks.

In development, aiming for six paydays of cash by selling more materials produced 1,324 short paydays. Giving commercial research extra staff produced 753. Both trials kept the existing 48-gold ceiling. Neither rule shipped. The loan experiment alone recorded 400 missed paydays and 39 meal gaps. A four-year harvesting trial that moved more helpers onto ripe fields still recorded 30 early meal gaps. On 17263, the Guild ran out of stock on day 45. On days 53–56 its coverage stayed near 68% despite 62–106 food left at the end of each day. The combination of paid gathering and a spare relief carrier reduced first-four-year gaps across the three maps to 23, including seven in the Guild.

The [sixty paired accounts](BusinessAccounts0178.csv) record the following results. Debt columns show principal, in gold. The premium is due on redemption and does not compound.

| Seed | Short paydays before → after | Meal gaps before → after | Issued | Repaid | Still owed |
| --- | ---: | ---: | ---: | ---: | ---: |
| 17263 | 161 → 135 | 14 → 7 | 1,084 | 846 | 238 |
| 17201 | 224 → 121 | 8 → 8 | 713 | 713 | 0 |
| 17232 | 324 → 185 | 8 → 8 | 3,134 | 2,422 | 712 |
| Total | 709 → 441 | 30 → 23 | 4,931 | 3,981 | 950 |

Missed paydays fell 37.8% and meal gaps fell 23.3%. The pre-trade count fell from 680 to 397. The Guild missed five paydays across the three runs, down from 16. Clothing Store missed 39, down from 151. It completed the collection on days 196, 261 and 219 in table order, previously 195, 280 and 232. Six-day reloads checked cash and resident accounts on the new build. The old build had no note ledger.

Of 60 starts, 26 missed fewer paydays, 23 were unchanged and 11 missed more. On 17263 Software Cooperative went from 11 to 35 and Telecommunications Company went from 41 to 64. Across all three runs Telecommunications rose from 147 to 155. Total missed payments fell from 10,299.97 to 6,702.46 gold, but unpaid upkeep increased from 0.90 to 33.32. Population finished at 8,477 instead of 8,479 and 49 honours were earned instead of 50. Real Estate Company on 17263 owed 238 and Electronics Manufacturer on 17232 owed 712. Redeeming both costs 997.50 with the 5% premium. The debt comes from resident wealth, so assess recovery alongside the payroll improvement.

### Longer business trials

Run the [early trade probe](../../Tests/Measure-SeatEarlyTrade.ps1) for the two year-twelve debtors and use the six Timeless maps for the separate four-year comparison.

```powershell
.\Tests\Measure-SeatEarlyTrade.ps1 -Build 0.17.8 -Accounts -Years 16 -Seed 17263,17232 -Strategy Delegate
.\Tests\Measure-SeatEarlyTrade.ps1 -Build 0.17.7 -Accounts -Timeless -Years 4 -Strategy Delegate
foreach ($version in '0.17.6','0.17.7') {
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build $version -GuildLedger -Timeless -Daily -Years 4 -Strategy Delegate
}
dotnet $runner --seat-guild-payroll
dotnet $runner --seat-guild-years
```

The [40 follow-up accounts](BusinessRecovery0178.csv) used the final export. At day 288 all 40 matched the earlier runs for short pay, meal gaps and principal. By day 384 the two countries still owed 235 gold, down from 950. Real Estate owed 73 after repaying 165. Electronics owed 162 after repaying a further 550. The last redemptions were on days 383 and 384, both in Age 7. Peak outstanding amounts were 238 and 1,024. Principal was outstanding for 318 and 177 days respectively. Redemptions continued after the borrowing window closed. The simulation did not demonstrate full repayment.

On the same maps, total missed paydays rose from 320 to 350 over years 13–16. The Guild on 17263 missed another 28, last on day 330. Government 203 missed two on 17232. Meal gaps rose from 15 to 32. None of these figures includes the third business map.

The six four-year Timeless campaigns used national stock and seeds 17200, 17231, 17262, 17293, 17324 and 17355. All 120 country rows matched between 0.17.7 and 0.17.8 for short pay, meals, honours and population. They recorded 643 missed paydays, zero meal gaps, 86 honours and 4,532 residents. The Guild missed 13, 12, four, zero, 16 and three paydays, 48 in total. The 0.17.6 report recorded four for the Guild and 441 across the whole sample. Timeless has no resident lending. The [daily comparison](TimelessGuild0178.csv) independently reproduced the four and 48 missed paydays in 0.17.6 and 0.17.7 respectively. The first visible difference in cash occurred on day twelve in every case. Each Guild had just started a programme and had 8.41 to 8.81 less gold. Market staffing first differed between days 16 and 32. The table records accepted commissions as orders. Across the maps these fell from 38 to 35.

On seed 17324, day eleven had identical cash, two traders and 8.12 gold in market income. By day 43 the 0.17.6 Guild had seven traders and earned 29.78 gold against one trader earning 4.38 for the 0.17.7 Guild. The latter missed 7.02 gold in payments that day. These observations identify when the campaigns diverged. They cannot isolate programme fees from changes to laws, production, staffing and other countries.

In the separate four-year starts at Ages 1, 5, 8, 11, 14 and Timeless, the 120 countries recorded 188 missed paydays and eight meal gaps. The Guild earned six honours, Car Brand three, Clothing Store five and Merchant Republic six. The Timeless map with seed 17200 also appears in the preceding group.

### Restaurant and mixed campaign

In the [16-year trial](MixedCampaigns0178.csv) on 17232 all eight countries earned honours under delegation, up from [seven](MixedCampaigns0177.csv). There were 150 missed paydays, down from 203, and zero days below 98% meals, down from one. The Restaurant missed 40 paydays, down from 98. It served 219 meals, received 54 reviews and finished with five stars. The previous figures were 136, 34 and one. Three kitchens were active together at 65 dawns, up from 39. Nine also had five stars, up from zero. No staff orders were injected. The first recorded honour was on day 262. Daily snapshots first observed the joint condition on day 314. The snapshots sample after the simulation advances and do not identify the precise moment of award. None of the 16 annual reloads failed. The climbers suffered no injury and no war started.

### Government categories

* [All 765 governments](PlatformRoster0178.csv) played one year from Age 5 in 39 worlds. 761 took decisions, 4,771 in total. All 35 categories started programmes, with 166 governments taking 169 promises. Of these, 98 were kept, six missed and 65 pending, unchanged from 0.17.7. Missed paydays fell from 72 to 70 across the whole roster. Of 31 governments that missed pay, 20 were still short on the last day. Fourteen gold was borrowed and repaid.
* In the [four-year trials](PlatformCampaigns0178.csv) all 35 representatives started programmes. Of 165 promises, 151 were kept, three missed and 11 pending. The prior run counted 167 promises, 152 kept, four missed and 11 pending. Both runs earned 26 honours. The new run had 31 short paydays, down from 34. All four affected countries met payroll on the last day. All 33 gold of principal was repaid.
* Neither new trial recorded a day below 98% meal coverage. Annual reloads passed and each row balances kept, missed and pending commitments against starts and principal outstanding against issues less repayments. The number of decisions counts days the government acted. These are distinct samples from the early trade campaigns.

The business and mixed runs used the first 0.17.8 package. Only an outdated smoke assertion in `View/BulletinChecks.cs` changed before the final export. The government category runs used the final package.

### Six starting conditions per government

The [new survey](CampaignSurvey0178.csv) combines 4,590 starts across 252 worlds. It uses the seven campaign commands and the [survey script](../../Tests/Measure-SeatSurvey.ps1) described below. Keep the versioned report separate from [the older reference](CampaignSurvey.csv). All 765 governments played one year in each row. Local inventories applied at Ages 1, 8 and 14. National inventories applied at Ages 5 and 11 and in Timeless. Four six-day reloads per world checked the office, leadership, ministry, national stock and population.

| Starting rules | Decisions | Short paydays | Starts with honours |
| --- | ---: | ---: | ---: |
| Age 1 | 4,360 | 0 | 172 |
| Age 5 | 5,479 | 192 | 220 |
| Age 8 | 6,610 | 982 | 307 |
| Age 11 | 6,925 | 28 | 309 |
| Age 14 | 6,676 | 965 | 300 |
| Timeless | 5,978 | 2,347 | 256 |
| All | 36,028 | 4,514 | 1,564 |

In both surveys 4,570 starts took decisions. No day fell below 98% meal coverage. Of 506 starts with a crisis, 360 later had a clear day. In the earlier survey those counts were 505 and 358. Missed paydays increased by 285 from 4,229. Timeless accounted for 217 of the additional misses. Across all six starts, 78 governments missed fewer paydays and 226 missed more. Cricket Board went from 11 to 20. These measures cover separate campaigns from the Age 5 platform audit and the three early Business worlds. They do not isolate the change between 0.17.7 and 0.17.8.

### Extended campaign checks

The ordinary four-country trial reached 179 residents, 125 decisions and 16 changes of term. The 12-year trial observed 639 distinct residents. The Crowned Monarchy and Feudal Empire campaign reached Age 16 for both, with 835 residents, 142 treaties, no wars and one dynastic victory by day 1,680. All 70 annual reloads matched. It observed 998 individual residents. None of the 68 earlier pairs of states and save strings survived collection. The largest checkpoint was 7,110,061 UTF-8 bytes. Sampled managed memory reached 157,423,832 bytes and peaked at 42,728,160 bytes after collection. After releasing the campaign it was 21,502,304 bytes with zero of ten tracked references still reachable. Native and graphics memory are outside this test.

### Player recovery and succession

Run `.\Tests\Measure-SeatCareers.ps1 -Build 0.17.8` from the repository root. The [script](../../Tests/Measure-SeatCareers.ps1) starts three nations at Age 1 with living residents, food, seasons and local inventories. Only the player government and traits are chosen. No currency, residents, records, fatigue or injuries are injected.

* In the Bouldering Gym the player built one wall, increased difficulty to V4 and kept the same climber attempting the route without a coach. On 42, five attempts caused an injury on day nine. On 17232, seven attempts caused one on day eleven. Two copies of each injured gym compared the clinic to ordinary rest. The first allowed another attempt on days 11 and 13 respectively. The other rejected early attempts without changing the register, then allowed a return on days 12 and 14. Both retained the original climber.
* In The Immortal the player accepted the personal challenge and paid for the founding identity. Both founders recorded two actual coming-of-age days and won on day ten. The player removed each founder, confirmed the victory survived and verified the successor could neither claim nor renew the vigil. Each successor paid to commemorate a generation on day twelve. Reload preserved the new ruler, career result, former ruler and memorial. Separate copies taken on day two removed the founder early. Both lost the challenge and neither successor could retry. This was an ordered succession. It did not exercise founder death or renewal beyond the initial twelve days.

### Preview upgrade and interface

The first export failed when an old test looked for an unpaid-wage alert under Overview. Cleanup after the failed test reported an access violation. The corrected test opens the dedicated Payroll alert, checks its emergency status and verifies navigation. The new export passed the complete headless smoke without warnings or errors, including 765 government guides, 765 emblem and medal pairs, 748 district registers, bill pledges, the payday forecast, reserve settings, five separate alerts, formation commands and demolition. A dry run checked the graphical benchmark command. No desktop window was opened.

The fresh package loaded 39 generated 0.17.7 worlds containing 765 governments and 1,530 distinct traits, advanced one dawn and reloaded. Paid work for 191–194 carried over with stock and obligations intact. The shared nation library passed synthetic tests for flags, conflicting names, edits, deletion, damaged files and profile isolation. No player campaign or nation was opened.

## 0.17.7 campaign results

[Play 0.17.7](../../Play%20SOVEREIGN%200.17.7%20Dev.cmd) in a separate campaign profile. See [the 35 platforms](Programmes.md) for conditions and controls. The full list above now includes `--seat-programmes`. This build ran 14 targeted simulation commands. Use the build and runner settings above and PowerShell 7 for the Windows probes.

```powershell
foreach ($name in 'seat-programmes','seat-envoys','seat-fiscal-ai','seat-coalitions','seat-events','seat-attention','seat',
    'governments','seat-evolution','seat-leadership','seat-legacy','seat-transfer','seat-crisis','seat-coverage') {
    dotnet $runner "--$name"
    if ($LASTEXITCODE) { throw "Failed $name" }
}
.\Tests\Measure-SeatPlatforms.ps1 -Build 0.17.7 -Years 4
.\Tests\Measure-SeatPlatforms.ps1 -Build 0.17.7 -Years 1 -AllGovernments
.\Tests\Measure-SeatEarlyTrade.ps1 -Build 0.17.7 -Years 12 -Strategy Delegate -Seed 17263,17201,17232
.\Tests\Measure-SeatMixed.ps1 -Build 0.17.7 -StartAge 1 -Years 16 -Seed 17232
.\Tests\Measure-SeatMigration.ps1 -From 0.17.6 -To 0.17.7
.\Tests\Measure-SeatCarryover.ps1 -From 0.17.6 -To 0.17.7
.\Tests\Measure-NationLibrary.ps1 -Build 0.17.7
```

### Public promises and international visits

* The controlled opening test used 54 worlds with extra gold, trust and approval. It checked three distinct leader bills for each of 765 charters, the first signature pair for each charter and all 300 registered synergies. It charged once, rejected duplicate attempts, reloaded three times per world and checked expiry. Starting every challenge immediately yielded 376 fulfilled and 689 missed promises. These are deliberately forced openings.
* All 100 ordinary laws supported a player pledge. Separate checks covered six other sponsors, a departed minister, replacement, early repeal, vote and treasury checks, malformed saves and duplicate rewards. All 14 visits passed their checks, including reciprocal delivery, interruption and withdrawal of a charter exchange. The other checks included 500 political cases with 1,000 resolutions, coalition terms, fiscal decisions, alerts, 765 opening decisions with three daily reviews and 200 enactments and repeals.
* The government validator checked 6,120 exclusive signatures, 21,420 native signature pairs and 36,775 combinations. The 765-row [coverage file](Coverage.csv) matched exactly. Evolution checks covered the five historical periods and the circuit through all Ages and Classic. Leadership checks covered 150 personalities, 25 cabinet roles and four ballot methods. Three dynastic courts and 23 charter objectives passed controlled legacy checks. All 765 funded transfers proceeded with 382 completed sites and 383 active jobs. The 20-country crisis scenario recorded 17 active institutions, 29 changes of term, 13 treaties and zero wars. The ruler-loss trial left five survivors with full meals.
* The [one-year roster audit](PlatformRoster0177.csv) used all 765 governments in catalogue order across 39 additional Age 5 worlds. Under ordinary budgets, 166 countries across all 35 categories started 169 programmes. Of these, 153 were bills and 16 were trait programmes. Countries fulfilled 98 promises, missed six and carried 65 into the next year. The six misses came from 236, 237, 364, 377, 385 and 397. The sample recorded 571 benefit days, 72 short paydays, no meal gaps and 183 honours. Annual reloads matched. This measures first-year uptake. The four-year trial used different neighbours and covered only the category representatives.
* In [four years with normal resources](PlatformCampaigns0177.csv), seeds 77701 and 78141 used the first charter of each category in two Age 5 worlds with local stores, seasons, living population and diplomacy. Every representative started at least one programme. Of 167 starts, 95 were sponsored laws and 72 were trait challenges. Countries kept 152 promises, missed four and had 11 still under review. They recorded 876 benefit days, 26 honours, 34 short paydays and zero days below 98% meals. Each annual reload compared treasury, trust, statutes, programmes, the next sponsorship date and foreign office.

### Economic results in 0.17.7

The [twelve-year business runs](TradeCampaigns0177.csv) repeat the [previous maps](TradeCampaigns0176.csv) under ordinary delegation. Count a short payday once per affected nation per day. A meal gap means coverage under 98%. The arrows compare 0.17.6 with 0.17.7.

| Seed | Guild short pay | Store short pay | All 20 short pay | All meal gaps | First complete collection, day |
| --- | ---: | ---: | ---: | ---: | ---: |
| 17263 | 5 → 7 | 29 → 1 | 210 → 161 | 1 → 14 | 267 → 195 |
| 17201 | 4 → 1 | 47 → 88 | 146 → 224 | 5 → 8 | 232 → 280 |
| 17232 | 1 → 8 | 44 → 62 | 249 → 324 | 5 → 8 | 217 → 232 |
| Total | 10 → 16 | 120 → 151 | 605 → 709 | 11 → 30 | |

The first store paid on 287 of 288 days. All 14 meal gaps on that map were in the Guild. The other two maps had worse overall payroll, food and collection timing. All six merchant stands finished. No store used mending. The comparison changes multiple rules at once and cannot attribute the regression to any single change.

A separate **unshipped experiment** deferred optional programmes for computer Business governments with local stores in Ages 1–6 until the previous day's market income exceeded the 48-gold payday sale ceiling. It kept the other 0.17.7 rules. Totals fell to 689 short paydays and nine meal gaps. By seed, the totals were 289 and zero on 17263, 156 and four on 17201, and 244 and five on 17232. The first world lost 128 additional paydays versus 0.17.7. The Guild also missed 26 paydays across the three worlds, versus 16 in the preview. This change was rejected. A blanket delay did not protect both budgets and food. To repeat in an isolated source copy, add the following guard just before the reserve calculation in `ProgrammeDay` and run the same twelve-year early trade scenarios against that copy.

```csharp
if (n.Computer && n.Knowledge is {Age: <= 6} && HasLocalInventories &&
    Policy(n.Id).Government.Group == GovernmentGroup.Business &&
    n.Money.LastMarketIncome <= PaySaleLimit) return;
```

In the [16-year eight-country run](MixedCampaigns0177.csv) on 17232, all 16 annual reloads passed. Short paydays fell from 251 to 203 and meal gaps from two to one. The Restaurant itself missed 98 paydays, up from 46. Its first branch opened on day 295, up from 241. Three kitchens worked together on 39 days, up from 20. None of those days coincided with five stars. It finished on one star after 34 reviews and 136 meals. Seven countries earned honours. The Restaurant missed its honour again. This trial did not observe a war or a climbing injury.

### Export and compatibility

The Release runner compiled with zero errors or warnings. All 935 runner inputs matched working files. The export used 1,791 staged inputs. The Windows export passed headless Godot checks with dummy audio, including 765 cards, 765 previews, 765 emblems and medals, 6,328 trait controls, 748 district registers, sponsor choices, pledge controls and separate delegation. The Windows assembly version is 0.17.7.0 with SHA-256 `3996F6434834E3928C39DC27DB7CCD6945F57CE1249478054FA2AEAD596257F5`. See [headless measurements](Performance.md). On-screen layout, audible playback and physical input remain unverified.

From 0.17.6, 39 synthetic worlds carried 765 countries, 765 governments and 1,530 distinct traits through upgrade, dawn and reload. The four paid orders for 191–194 retained stock and commitments through the next dawn and a fresh save. Shared nation tests passed for flags, conflicts, edits, deletion, profile isolation and damaged files. The probes used disposable profiles.

## 0.17.6 campaign results

[Launch the Windows preview](../../Play%20SOVEREIGN%200.17.6%20Dev.cmd) or run these checks from the workspace in PowerShell 7. The probes use packaged game assemblies, disposable profiles and synthetic campaigns. They do not upgrade personal saves.

```powershell
foreach ($v in '0.17.5','0.17.6') {
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build $v -Years 12 -Strategy Delegate -Seed 17263,17201,17232
    .\Tests\Measure-SeatEarlyTrade.ps1 -Build $v -Years 12 -Strategy Delegate -Seed 17263 -ShopLedger |
        Where-Object Day -in 130,137,144,192,193,214,221,222,267
}
.\Tests\Measure-SeatDairy.ps1 -Build 0.17.6 -Years 4
.\Tests\Measure-SeatDairy.ps1 -Build 0.17.5 -Years 4 -StartAge 5,14
.\Tests\Measure-SeatMixed.ps1 -Build 0.17.6 -StartAge 1 -Years 16
.\Tests\Measure-SeatMixed.ps1 -Build 0.17.6 -StartAge 1 -Years 16 -Seed 17232 -StaffKitchens
.\Tests\Measure-NationLibrary.ps1 -Build 0.17.6
foreach ($from in '0.15.6','0.17.5') {
    .\Tests\Measure-SeatMigration.ps1 -From $from -To 0.17.6
}
foreach ($from in '0.17.0','0.17.1','0.17.2','0.17.3','0.17.4','0.17.5') {
    .\Tests\Measure-SeatCarryover.ps1 -From $from -To 0.17.6
}
```

### Business payroll and early trade

The [same three Age 1 worlds](TradeCampaigns0176.csv) were generated in both releases, with 20 delegated businesses and 288 days each. Arrows compare 0.17.5 with 0.17.6. Shortfalls count nation-days with some unpaid wages or upkeep. The meal column counts nation-days below 98% coverage. All-country totals include the Guild and the shop. Time to both endorsements is measured when both caucuses have received backing.

| Seed | 191 shortfalls | 193 shortfalls | All shortfalls | Meals below 98% | Four seasons by day | Both houses backed by day |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 17263 | 5 → 5 | 50 → 29 | 572 → 210 | 1 → 1 | 211 → 267 | 240 → 69 |
| 17201 | 22 → 4 | 71 → 47 | 462 → 146 | 13 → 5 | 232 → 232 | 193 → 72 |
| 17232 | 30 → 1 | 71 → 44 | 637 → 249 | 5 → 5 | 219 → 217 | 194 → 63 |
| Total | 57 → 10 | 192 → 120 | 1,671 → 605 | 19 → 11 | | |

Every shop and Guild met or exceeded the meal threshold. The government obtains more tax from issued wages when the [temporary rate](FiscalAI.md#business-payroll-in-0176) applies. Households then receive less. No shop used mending under delegation. Focused checks cover the tailor, stock, payment, five-day wait and reloading on both inventory settings. These runs provide no evidence that mending caused the improvement. On 17263 the shop sold 39 garments instead of 60 and its market unlocked on day 214 instead of 182.

Each Merchant Republic paid for two permits through its sponsors and completed one stand per house. The first fair opened on days 62, 64 and 56 respectively. Permanent markets unlocked on days 180, 175 and 187. Checks include both distinct customers, a lost venue, a timed-out booking, retry, refusal of a duplicate success and a corrupt house assignment. Software risk finished at 0, 0 and 3, compared with zero throughout the previous closing records. Both corporate accounts still distributed 186 and 48 gold respectively.

### The remaining shortfall on 17263

Compare [the earlier failure](#day-137-at-the-clothing-store). Payroll below is the amount issued before tax. The missing amount is separate. On day 137 the shop met all 58.50 due. It held enough timber and stone on day 193 but could sell only 48 gold of materials. The 30% rate ceiling left a gap. The first six traders began earning on day 221. All 29 shortfalls occurred on consecutive days 193–221. Recheck the timing of research and market construction before adjusting either cap.

| Day | Tax rate | Tax received | Issued | Missing | Market income | Closing cash | Traders |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 137 | 20.14% | 11.78 | 58.50 | 0 | 48 | 21.07 | 0 |
| 144 | 24.84% | 14.75 | 59.40 | 0 | 43.88 | 22.97 | 0 |
| 192 | 30% | 22.95 | 76.50 | 0 | 48 | 1.84 | 0 |
| 193 | 30% | 21.36 | 71.21 | 5.29 | 48 | 1.75 | 0 |
| 214 | 17.34% | 10.07 | 58.07 | 23.83 | 48 | 0 | 0 |
| 221 | 17.34% | 15.97 | 92.10 | 0.60 | 76.18 | 0.05 | 6 |
| 222 | 10% | 9.27 | 92.70 | 0 | 101.53 | 17.90 | 6 |
| 267 | 10% | 9.99 | 99.90 | 0 | 117.52 | 249.71 | 12 |

In the [four-year sample](CompanyCampaigns.csv), the Guild accepted 39 commissions and refused two, with four missed paydays and six honours. The six Timeless maps still produced four Guild shortfalls and 441 across all countries. One seed overlaps. Car Brand delivered 67 civilian and 17 army vehicles with three honours. Clothing Store sold 202 garments with five honours. Merchant Republic delivered 128 bundles with all six honours. The Age 1 shop still earned only summer credit.

### Milk rounds under delegation

The [dairy trial](../../Tests/Measure-SeatDairy.ps1) and its [annual results](DairyCampaigns0176.csv) cover the six 431–450 survey worlds with ordinary stocks and no manual orders. Four years include sixteen reloads per map. A zero first day means the milestone was never observed. The Age 5 cooperative fitted stalls on day 23, booked a priority round on day 28, collected on day 34 and made its first product on day 46. It finished with three butter batches, three cheese batches and an honour. At Age 14 the cooperative fitted stalls on day 16 and booked on day 22. That round ended without collection. Ordinary rounds later delivered two batches of each product and an honour. Ages 1, 8, 11 and Timeless never installed stalls. The Age 1 nation had 13 missed paydays and one meal shortfall. Focused tests exercise both inventory modes, carrier loading, delivery to a local store, crediting national stock, premature collection, expiry and reload.

The older build on the two maps with fitted stalls produced nine batches on 17445 and zero on 17454. The new totals were six and four. Check why the Age 14 priority booking ended before collection and why the other four starts had no stalls.

### Windows build and roster checks

All 122 simulation commands passed. The Release test build had zero warnings and errors. All 931 test inputs and 1,788 export inputs including audio and import metadata matched their staged copies. The Windows smoke test passed with 765 government cards, emblems, medals, guides and previews, 748 register inspections, focusable sections at seven logical sizes, demolition and large formation orders. This is a headless exercise. See [performance](Performance.md) for the limits of engine timings.

* All 12,240 starting Age actions saved and reloaded. The four-day record comparison matched 1,899 decisions and 1,161 abstentions. The eight-day comparison matched 2,955 decisions and 3,029 abstentions, with 748 handovers and 710 transfers. The register checker matched 575 reports and 4,590 advice positions.
* The [six-start survey](CampaignSurvey.csv) had 4,570 active starts, 36,322 decisions, 54,430 listed gold, 4,229 missed paydays, no days under 98% meals and 1,579 starts with honours. Of 505 starts with a crisis, 358 later cleared. Only 194 and 445 changed survey rows. The [one-year audit](CampaignAudit.csv) recorded 6,124 decisions, 629 repeat actors and 274 governments with honours.
* The 84-year trial ended with 1,041 residents and both courts at Age 16. All 82 older checkpoint pairs and ten final tracked references were collectible. Live managed memory grew from 26.44 MB to 48.38 MB, and measured 21.36 MB after release. Native allocations and long-running displayed games still need review.
* 32 synthetic 0.15.6 worlds with 144 governments and 584 distinct traits and 39 synthetic 0.17.5 worlds with 765 governments and 1,530 distinct traits passed upgrade, dawn and reload. The isolated nation library passed flags, conflicts, edits, deletions and damaged records.

The four paid company orders from each release 0.17.0 through 0.17.5 also survived migration, duplicate attempts, the next day and a second reload. That covers 24 commitments in total.

### Mixed campaigns in 0.17.6

[Annual records](MixedCampaigns0176.csv) cover 48 reloads in three normal 16-year campaigns using the same eight offices and seeds as the [previous trial](#mixed-campaigns-with-ordinary-funds). The slash-separated values follow 381, 363, 441, 659, 034, 001, 195 and 196. Counts of underpaid days fell from 652 to 543 across all 24 starts. Days below 98% meal coverage rose from 16 to 18.

| Seed | Honours | Shortfalls | Meal gaps | Wins | Cups | Visits | Wars at last checkpoint |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 17263 | 8 | 172 | 14 | 115 | 3 | 55 | 1 |
| 17201 | 8 | 120 | 2 | 125 | 3 | 58 | 0 |
| 17232 | 7 | 251 | 2 | 119 | 3 | 43 | 0 |

Restaurant on 17232 missed the honour earned on the previous build. A peak of three active kitchens and five stars at the last checkpoint are separate observations. The award requires all three active at once with five stars and two reviews. A repeat on 17232 reproduced every annual field. On 20 days all three kitchens were active. None coincided with five stars. At five stars with both branches open, the game recorded 55 branch-days without an available chef. The fourteenth through sixteenth years ended with 28, 31 and 34 reviews. With `-StaffKitchens` on 17232, the player selected kitchen 3 on day 310 and hired a replacement on day 311 for five gold. Both commands used the standard decision limits. The honour appeared on day 311 and the trial ended with all eight. Across the full 16 years the three kitchens were active together for 75 days, including 28 at five stars with sufficient reviews. The restaurant still had 46 shortfalls and no days below 98% meals. The whole world went from 251 to 242 shortfalls and from two to seven days below 98% meals. Compare delegated staffing before adopting a wider change. The optional test waits for five stars, two reviews, both branches, at least 99% meal coverage, paid wages and enough cash to keep ten gold after the order. It stops issuing decisions once the honour is recorded.

No natural gym injury or succession for the Immortal occurred. A war count alone does not verify sustained wartime behaviour.

## 0.17.5 campaign results

[Launch the Windows preview](../../Play%20SOVEREIGN%200.17.5%20Dev.cmd). It uses its own campaign profile and shares nation designs. The previous launchers and game sessions are independent.

Run these checks in PowerShell 7 from the workspace root. They build temporary console hosts against the installed Windows assemblies and remove those hosts after use. The migration commands also need the specified source builds. They use generated campaigns.

```powershell
.\Tests\Measure-NationLibrary.ps1 -Build 0.17.5
.\Tests\Measure-SeatSoftware.ps1 -Build 0.17.5
.\Tests\Measure-SeatEarlyTrade.ps1 -Build 0.17.5 -Years 12 -Strategy Delegate -Seed 17263,17201,17232
.\Tests\Measure-SeatMixed.ps1 -Build 0.17.5 -Years 8 -Seed 17263,17201,17232
.\Tests\Measure-SeatMigration.ps1 -From 0.15.6 -To 0.17.5
.\Tests\Measure-SeatMigration.ps1 -From 0.17.4 -To 0.17.5
foreach ($from in '0.17.0','0.17.1','0.17.2','0.17.3','0.17.4') {
    .\Tests\Measure-SeatCarryover.ps1 -From $from -To 0.17.5
}
```

### Payroll and the four companies

The [previous run](#continuous-arrears-in-the-age-1-guild) found 222 consecutive shortfalls on seed 17263. On day 67 the food sites had eighteen workers, the timber camp one and the quarry none. Even with food in reserve, there was little production to sell above the protected floors. A computer government in the first six Ages can now use a spare automatic food worker to restaff accessible production. Local stores, protected food shifts, delivery jobs, manual assignments, meal coverage and a stock of at least eight days matter. A market vacancy can take precedence. The change creates no resources.

The three 20-country Age 1 worlds used normal funds, living residents, seasons and local stores. Each ran 288 days under delegation. Shortfalls count days with any unpaid wages or upkeep for the named country. The last column counts all countries, including the two shown.

| Seed | Guild before → now | Guild residents | Guild days below 98% meals | Clothing Store before → now | Collection day | Both houses backed by day | All shortfalls now |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 17263 | 222 → 5 | 83 | 0 | 34 → 50 | 211 | 240 | 572 |
| 17201 | 40 → 22 | 132 | 0 | 55 → 71 | 232 | 193 | 462 |
| 17232 | 46 → 30 | 140 | 0 | 70 → 71 | 219 | 194 | 637 |

The Guild improved on all three maps, from 308 to 57 shortfalls. The Clothing Store went from 159 to 192. On the separate six Timeless maps the Guild went from 12 days to four, but the full set of 120 countries rose from 437 to 441. Recheck the neighbours and their reserves when changing staffing.

In the [four-year ledgers](CompanyCampaigns.csv), the Guild won 39 commissions with two refusals, four shortfalls and six honours. Car Brand delivered 67 civilian and 17 army vehicles and earned three honours. Clothing Store sold 202 garments. Merchant Republic sold 124 bundles. Both earned five honours. The ledger verifier accepted 24 annual observations and rejected nine altered or incomplete inputs.

[Software Cooperative](SoftwareCooperative.md) earned the manual award on day nine at Ages 1, 5, 9, 11, 14 and Timeless. The new peer shifts ran 48, 49 and 66 times in the three twelve-year worlds above. All three finished at zero software risk. [Multinational Corporation](MultinationalCorporation.md) distributed 186 gold from its first account and 48 from the second in each world. The enterprise checks include insufficient wood, a reload during rest, second shifts, independent cash balances and damaged registers.

### Day 137 at the Clothing Store

Run the [daily shop ledger](../../Tests/Measure-SeatEarlyTrade.ps1) on the two builds. The new first shortfall on this seed occurs on day 137. The older build paid everyone through day 144. Both had six timber workers and five quarry workers, two textiles and fourteen garments cut by day 137. The shop had sold twelve on the older build and thirteen on the new one. Neither had unlocked a permanent market. No meal coverage fell below 98%.

| Build | Day | Residents | Closing gold | Paid | Unpaid | Market receipts | Wood / stone |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0.17.3 | 130 | 67 | 21.61 | 54.00 | 0 | 46.47 | 110 / 73 |
| 0.17.5 | 130 | 66 | 24.10 | 54.00 | 0 | 48 | 140 / 74 |
| 0.17.3 | 137 | 71 | 10.46 | 55.80 | 0 | 48 | 142 / 78 |
| 0.17.5 | 137 | 70 | 0 | 55.77 | 2.73 | 48 | 118 / 121 |
| 0.17.3 | 144 | 75 | 10.68 | 54.00 | 0 | 48 | 135 / 78 |
| 0.17.5 | 144 | 74 | 2 | 53.33 | 7.87 | 48 | 149 / 82 |

The new country missed eight consecutive days through 144. Receipts on day 137 already equalled the 48-gold daily emergency sales limit. Stock counts alone do not demonstrate that more workers could have closed the gap. Trace other spending, household receipts and study choices before adjusting sale constraints.

```powershell
foreach ($v in '0.17.3','0.17.5') {
    .\Tests\Measure-SeatEarlyTrade.ps1 -ShopLedger -Build $v -Seed 17263 -Strategy Delegate -Years 6 |
        Where-Object Day -ge 130 | Format-Table Day,Residents,Cash,Payroll,Missing,Income,MarketLocked,Wood,Stone,TimberCrew,StoneCrew,Cloth,Cut,Sold
}
```

### Mixed campaigns with ordinary funds

The [eight-government trial](../../Tests/Measure-SeatMixed.ps1) runs 381, 363, 441, 659, 034, 001, 195 and 196 together and compares policy, people, finance and office records across each annual reload. All 24 comparisons passed. A visit counts an outgoing invitation observed on the day of dispatch. Treaty and war counts are records at the final checkpoint.

| Seed | Team wins / losses | Sponsor days | Gym best / flashes | Kitchen meals / stars | Coalition days | Invitations / treaties / wars |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 17263 | 50 / 9 | 156 | V4 / 25 | 103 / 5 | 112 | 2 / 45 / 0 |
| 17201 | 56 / 14 | 157 | V4 / 23 | 64 / 5 | 112 | 3 / 47 / 0 |
| 17232 | 50 / 12 | 155 | V4 / 4 | 82 / 0 | 112 | 2 / 38 / 0 |

At year eight all three clubs had reached Age 6. No gym had won a cup or recorded an injury yet. Restaurants peaked at one active kitchen each. The Immortal witnessed five coming-of-age days in every run without succession. Parliament held one statute at the end of each run. On 17263 the Immortal and corporation had four and eight days below 98% meal coverage respectively. The other two worlds recorded none.

Repeating the Age 1 campaigns for **16 years** reproduced all 24 earlier annual records and added a further 24 matching reloads. By year 16 all eight governments had earned an honour on every map. Each parliament had four statutes. On 17232 the restaurant recorded four days below 98% meals by the end. No world recorded a gym injury, a war or succession for the Immortal. The [annual records](MixedCampaigns.csv) retain the order of countries above. The cup and kitchen years below are the first annual observations with a cup and with three kitchens active at some point.

| Seed | Team record | Gym grade / cups | First cup year | Three kitchens by year | Meals served | Coming-of-age days | Treaty records |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 17263 | 115–28 | V6 / 3 | 9 | 9 | 156 | 67 | 237 |
| 17201 | 124–32 | V6 / 3 | 9 | 9 | 100 | 86 | 199 |
| 17232 | 118–30 | V4 / 1 | 16 | 12 | 127 | 52 | 181 |

The Age 1 wall extension was legally available at 153, 154 and 128 of the first 192 daily observations. A branch opening was available at just one, zero and zero observations respectively. A legal option for the player may be below the delegate’s wage reserve. Reading the options each morning reproduced all earlier eight-year results.

Starting in Age 8 instead, every gym reached V6 and three cups within eight years. Wall extensions came on days 14, 15 and 19. The first cups came on days 36, 49 and 44. The first branch opened on days 164, 20 and 19. All three restaurants again reached three active kitchens. These are different starting economies. The result identifies a timing difference without attributing it to a single cause.

Reproduce with `Tests/Measure-SeatMixed.ps1 -StartAge 1 -Years 16` and `Tests/Measure-SeatMixed.ps1 -StartAge 8 -Years 8`. The saved annual file contains the Age 1 outcome columns. The runner also reports action availability and cash for separate diagnosis.

### Campaign survey and recovery

The [annual survey](CampaignSurvey.csv) had 4,570 active starts in 4,590 across 252 worlds. A later clear day occurred in 358 of 505 starts that encountered a crisis. It records no meal gaps below 98%. There were 1,578 honoured starts and 388 governments without an honour in any of their six first years.

| Start | Active | Decisions | Countries short | Days short | Crises | Later clear | Honoured |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Age 1 | 760 | 4,419 | 0 | 0 | 111 | 25 | 176 |
| Age 5 | 762 | 5,509 | 84 | 187 | 102 | 75 | 222 |
| Age 8 | 761 | 6,650 | 329 | 946 | 69 | 60 | 307 |
| Age 11 | 762 | 6,946 | 21 | 29 | 65 | 62 | 312 |
| Age 14 | 763 | 6,707 | 341 | 937 | 64 | 61 | 301 |
| Timeless | 762 | 6,082 | 603 | 2,130 | 94 | 75 | 260 |

The separate [one-year audit](CampaignAudit.csv) recorded 180 shortfalls across 74 countries, up from 178 across 73. Only seed 16604 changed its shortfall counts. Security State, Council of Clans and Sports Broadcasting Network missed one more day each and Dragon Court missed one fewer. The first recovery run caught a stale reference for Council of Clans, which ended day 24 with zero gold and seven shortfalls instead of 7.69 gold and six. Its neighbour 196 now served two branches. The updated test checks the new exact opening amounts, populations, meals and both dividend streams. The gameplay assembly was unchanged. A separate comparison matched seed, population, gold, meal gaps and shortfall days for all fourteen recovery countries against the audit. The Council's last missed day was 34. By day 96 it had 76 residents and 160.13 gold. Across all fourteen, the last missed day was 55.

### Compatibility and export

The [migration check](../../Tests/Measure-SeatMigration.ps1) uses the actual source builds to create synthetic worlds. Across 32 old 0.15.6 worlds, 576 countries covered all 144 original governments and all 584 original trait identifiers. A further 39 worlds covered the 765 governments and 1,530 distinct selected traits of 0.17.4. Names, numeric identities, selected trait order and the government used by the policy were checked after loading, advancing a day and saving again. This checks identity and loading. It does not compare every numerical modifier. A separate 20 paid commitments from 0.17.0 through 0.17.4 survived import, review and another save. Temporary homes passed the saved-nation and flag tests.

The 122 simulation commands passed including the corrected recovery rerun. Both Release compiles had zero errors and warnings. All 957 current source, data and project files compared against the Windows export staging copy matched. The exported game passed headless smoke including 765 cards, 765 emblems and medals, 748 registers, the thirteen visit buttons, an incoming invitation, accepted payment, five alert buttons and demolition. The 575 later office reviews matched their registers and advice. The 84-year trial retained none of the 82 old checkpoint pairs or ten tracked final references. Managed memory after collection grew from 26.43 MB to 81.93 MB, with 54.92 MB after release. The final live large object heap alone was 34.38 MB after release. Investigate retained buffers and profile native memory separately. See [performance](Performance.md) and [outstanding scenarios](Acceptance.md).

## 0.17.4 shared nation library

[Start the Windows preview](../../Play%20SOVEREIGN%200.17.4%20Dev.cmd). In **New campaign → Saved nations**, turn on **Mine**. Only personal nations are shared. Keep a campaign in its original profile or import a separate copy as before. See [compatibility](Compatibility.md) for migration rules.

Run `.\Tests\Measure-NationLibrary.ps1 -Verbose` from PowerShell 7. The [test](../../Tests/Measure-NationLibrary.ps1) uses the installed 0.17.4 assembly and synthetic profiles under a fresh test directory. It checks standard and versioned profiles, duplicate IDs, conflicting names, embedded flags, later imports, deletion, stale edits, unrelated saves, damaged originals, a damaged shared file and smoke-test isolation. It checks that the shared file stays unchanged on a repeat import and the old records are untouched. The test host removes the disposable files.

The Windows export matched 956 source, data and project inputs. The complete headless Godot smoke exercised saving and reusing a custom nation under a disposable filename. Designer loading was also checked against two versioned profile paths with a populated library. No campaign migration or simulation rules changed in this update. The 122 simulation tests and timing measurements below belong to 0.17.3.

## 0.17.3 campaign results

All **122** simulation commands passed in three groups of 37, 46 and 39 on a single Release build. The compiler reported no warnings or errors. All 929 runner inputs matched the workspace. Checks ran below normal priority with one .NET processor per process. The Windows export and the headless trials used separate temporary profiles. No player campaign was used for the upgrade or AI tests.

### Guild wages across six Timeless worlds

Run `dotnet $runner --seat-guild-payroll`. Each Huge map has twenty computer countries numbered 191–210 with ordinary starting funds, national stocks, food, seasons and living residents. The day-96 records below compare the earlier 0.17.2 sample and the new build on the same seeds. Shortfalls are days with at least one unpaid person in that country, counted once per country. The last two columns include the Guild. These are distinct campaign histories. A change to one country's decisions can affect all its neighbours.

| Seed | Guild shortfalls before | Now | Accepted | Refused | Residents / beds | All shortfalls before | Now |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 17200 | 29 | 0 | 7 | 0 | 42 / 50 | 105 | 40 |
| 17231 | 34 | 4 | 6 | 1 | 38 / 42 | 81 | 71 |
| 17262 | 4 | 0 | 9 | 0 | 49 / 58 | 91 | 111 |
| 17293 | 0 | 0 | 10 | 0 | 49 / 58 | 79 | 89 |
| 17324 | 31 | 6 | 5 | 1 | 35 / 34 | 95 | 79 |
| 17355 | 7 | 2 | 8 | 0 | 46 / 50 | 80 | 47 |
| Total | 105 | 12 | 45 | 2 | | 531 | 437 |

The Guild protects market staff when it risks falling behind on wages and can give a builder priority on a commissioned house. No meal shortfalls appeared across the six new Timeless worlds. Two worlds had more unpaid country-days overall. Inspect the fourth and fifth columns alongside pay to see what the staffing change did to delivery. A separate test tries planning a Granary in Timeless after a missing definition interrupted an early run on 17324. It must decline the plan. A human-controlled country must receive no automatic Guild allocation.

### Four businesses over four years

```powershell
$history = dotnet $runner --seat-guild-years
if ($LASTEXITCODE) { throw 'Company trial failed' }
$rows = @($history | .\Tests\Measure-SeatCompanies.ps1)
if ($rows.Count -ne 24) { throw 'Incomplete company history' }
$rows | Where-Object Day -eq 96 | Format-Table
```

[Annual accounts](CompanyCampaigns.csv) record four businesses from the same twenty-country group. There were 96 reloads at six-day intervals and 1,920 country comparisons. Ages 1, 8 and 14 use local stores. Ages 5, 11 and Timeless pool inventory. The opening year is also part of the annual survey. Timeless 17200 repeats the payroll experiment. Treat them as overlapping evidence. All 24 annual records matched, and nine corrupt or incomplete histories were rejected.

| Start | Seed | Guild accepted / refused | Vehicles civilian / army | Sold / donated | Credited seasons | Shop missed pay | Inland started / finished | Charters |
| --- | ---: | ---: | ---: | ---: | --- | ---: | ---: | ---: |
| 1 | 17201 | 3 / 2 | 0 / 1 | 9 / 1 | Summer | 18 | 0 / 0 | 0 |
| 5 | 17205 | 7 / 0 | 12 / 6 | 37 / 1 | All four | 0 | 13 / 13 | 5 |
| 8 | 17208 | 5 / 0 | 11 / 0 | 39 / 1 | All four | 3 | 14 / 13 | 5 |
| 11 | 17211 | 5 / 0 | 11 / 2 | 39 / 1 | All four | 0 | 12 / 12 | 5 |
| 14 | 17214 | 6 / 0 | 11 / 11 | 39 / 1 | All four | 2 | 10 / 10 | 4 |
| Timeless | 17200 | 7 / 0 | 4 / 0 | 38 / 0 | All four | 0 | 12 / 12 | 5 |

* **191** earned six honours with 33 approvals, two refusals and no short pay. Previously it earned five and missed 55 paydays. Age 8 had one fewer approval. Seed 17200 advanced from two to seven approvals.
* **192** supplied 49 civilian and 20 army vehicles. All civilian deliveries used market circuits. There were 36 services, four lapses and five short-pay days. Three mixed fleets earned honours, down from four.
* **193** wove 218 textiles and cut 214 garments. The shop sold 201, donated five and ended with four sealed pairs. No pieces were written off in these six campaigns. The controlled cases test losses independently. There were 23 unpaid days and no meal gaps at the shops. Five earned the award.
* **194** completed 60 of 61 inland expeditions with 120 paid deliveries and no cargo loss. One expedition was open at the last checkpoint. Five republics earned the award. Seed 17201 registered houses but recorded no expedition.
* Across all 120 country starts, the four-year sample recorded 246 short-pay days, four meal gaps and 80 honoured starts. In 0.17.2 these were 491, 26 and 71. The Age 1 world accounted for 145 shortfalls and all four meal gaps in the new build. The Age 1 shop finished with 47 residents. A twelve-day food check before adding spare beds followed an intermediate run where this town lost its population. Test more seeds before projecting that outcome to other towns.

### Early trade

The [Age 1 comparison](../../Tests/Measure-SeatEarlyTrade.ps1) runs the installed 0.17.3 assembly with ordinary resources, living population, local stores and seasons. It starts 191–210 on the same three Huge maps for each strategy. It checks the garment balance daily and compares the Clothing Store inspection before and after each six-day reload. Only the shop's manual orders vary at the outset. Later outcomes in other countries can diverge.

```powershell
$trials = .\Tests\Measure-SeatEarlyTrade.ps1 -Verbose
$trials | Format-Table Seed,Strategy,Orders,Sales,FirstFullSet,ShortPay,MealGaps,Residents,MarketLocked
```

Use `-Seed 17201 -Strategy Delegate,Cautious` for a shorter comparison. The automatic case matches the existing company survey for this seed. **Delegate** leaves the shop alone. **Early** enters the ordinary paid packing order whenever the rack is empty, the coming season has no credit and the decision is available. **Cautious** uses the same trigger after year one, with at least nine gold before the fee, at least 99% meal coverage and nobody currently short of pay. No command overrides the price or stock rule. Decisions other than those packing orders are delegated throughout.

| Seed | Strategy | Days manually packed | Sales | Seasons with matching sales | Short-pay days | Meal gaps | Final residents |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| 17201 | Delegate | — | 9 | 1 | 18 | 0 | 47 |
| 17201 | Early | 5, 10, 16, 22 | 14 | 4 | 42 | 4 | 20 |
| 17201 | Cautious | 42, 71, 82 | 19 | 4 | 17 | 0 | 47 |
| 17232 | Delegate | — | 10 | 1 | 9 | 0 | 47 |
| 17232 | Early | 5, 10, 16, 22 | 11 | 4 | 11 | 0 | 47 |
| 17232 | Cautious | 40, 46, 58 | 18 | 4 | 15 | 0 | 46 |
| 17263 | Delegate | — | 9 | 1 | 0 | 0 | 46 |
| 17263 | Early | 5, 10, 17, 22 | 13 | 4 | 14 | 0 | 47 |
| 17263 | Cautious | 42, 46, 58 | 17 | 4 | 0 | 0 | 47 |

The first summer was the only credited season on automatic orders. At the start of 70 of the 96 days in each automatic run the shop had no matching pattern. It lacked an eligible buyer on zero, zero and five days respectively. Both manual strategies earned all four credits on all seeds. Waiting reduced short pay from 67 to 32 days, compared with 27 for delegation. The cautious orders still cost six additional short-pay days on 17232. Keep the paid manual option available and test more seeds before changing automatic spending.

The Merchant Republic could not legally build a permanent marketplace on any of the 96 observation days in any branch. The final build requirement was entry to the Classical Age. In each delegated trial, house one's market order asked for a sponsor on three days and a staffed market on 93. No expedition completed. This is an access issue for the early republic. It does not explain the shop's mismatches, since a town hall can also support weaving.

### Twelve years from Age 1

Run `.\Tests\Measure-SeatEarlyTrade.ps1 -Years 12 -Strategy Delegate` in PowerShell 7. Each branch uses the same opening as the four-year sample and extends it to day 288 with 48 reloads. Dates count elapsed campaign days. Market access is the first day the build menu allowed a permanent market. The first expedition and its second paid delivery are separate observations. Both backed means both caucuses received an endorsement.

| Seed | Market access | First inland order | Second delivery | Both backed | Completed / started | Four seasons credited | Shop missed pay | Guild missed pay |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 17201 | 194 | 203 | 205 | 210 | 14 / 14 | 208 | 55 | 40 |
| 17232 | 173 | 180 | 182 | 187 | 18 / 19 | 235 | 70 | 46 |
| 17263 | 185 | 192 | 195 | 213 | 7 / 10 | 205 | 34 | 222 |

Each republic completed an expedition within eleven days of unlocking its market, and all three backed both houses by day 213. All three shops earned all four season credits by day 235 under delegation. Thus the missing four-year honours are delayed on these seeds. The comparison does not establish acceptable first-year pacing or a sustainable wage bill. The shops had no meal gaps in these longer trials.

### Continuous arrears in the Age 1 Guild

```powershell
$years = .\Tests\Measure-SeatEarlyTrade.ps1 -Years 12 -Strategy Delegate -Seed 17263 -GuildLedger
$years | Format-Table Day,Age,Residents,ShortDays,LastPaidDay,YearUnpaid,Markets,Wood,Stone
```

The Guild and the Merchant Republic are different countries in the same simulation. The Guild was still in Age 4 at day 288 with a permanent market locked. The Republic had reached Age 7. The Guild's last fully paid day was **66**. Its annual positive shortfalls sum to 222 days, matching the original daily count. Each daily payroll clears the previous list before recording the new shortages. The rounded annual amounts sum to 3,488.84 gold of missed payments. This cumulative total covers twelve years of separate payroll runs.

| Day | Age | Residents | Short-pay days this year | Year's unpaid gold | Workers short today | Wood | Stone |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 48 | 2 | 18 | 0 | 0 | 0 | 342 | 314 |
| 72 | 2 | 19 | 6 | 80.42 | 17 | 100 | 70 |
| 96 | 2 | 20 | 24 | 337.16 | 18 | 93 | 70 |
| 144 | 3 | 20 | 24 | 379.08 | 18 | 77 | 69 |
| 192 | 4 | 20 | 24 | 360.70 | 18 | 90 | 68 |
| 240 | 4 | 20 | 24 | 392.22 | 19 | 48 | 68 |
| 288 | 4 | 20 | 24 | 410.40 | 19 | 48 | 68 |

The normal emergency sale preserves at least 100 wood and 70 stone. The selected checkpoints from day 72 have no surplus above either threshold. At the final review the treasury and gross payroll were zero, and nineteen people missed 17.10 gold in total. Inspect local production, freight commitments and the crews assigned to wood and stone between days 48 and 72 before changing the sale floor. A market staffing change alone cannot cover the period before market access. The Timeless comparison uses different rules.

### Software Cooperative

Run `.\Tests\Measure-SeatSoftware.ps1 -Verbose` against the installed Windows preview. The [test](../../Tests/Measure-SeatSoftware.ps1) starts a three-country game on seed 42 with no national traits for the player, ordinary founding cash, food, seasons and living population. Ages 1, 9 and 14 use local inventories. Ages 5 and 11 and Timeless use national stores. Wait for the daily government review before reading each result.

The [day-nine sequence](SoftwareCooperative.md) succeeded in all six settings. Each bought Freight, funded support, guaranteed service and finished with Research and Construction operating alongside Freight. All six saved with two reviews pending. A separate reload removed Freight, failed the audit and reached four risk. Keeping the promised service restored six credits and gave a research boost for four, five, six, seven, eight or six days respectively. A second guarantee during this period was rejected without changing the save. Each successful run restored a pending Construction installation, reached eight days of uptime and preserved the earned honour through a final reload. Final balances were 9, 11, 13, 15, 17 and 13 credits.

The opening uses 23 public gold in total. It does not by itself test the cost of maintaining three programmes over several years. The first-year survey still has an unresolved crisis on 17201.

### Annual and opening surveys

[Six openings per government](CampaignSurvey.csv) gave 4,590 starts on 252 generated worlds with four reloads per year. Each row covers 765 governments. A later clear day need not mean lasting recovery. Meal coverage stayed at or above 98% throughout this first-year sample.

| Start | Acted | Decisions | Countries missing pay | Short-pay days | Crisis | Later clear | Honoured |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 760 | 4416 | 0 | 0 | 112 | 25 | 175 |
| 5 | 762 | 5503 | 84 | 191 | 103 | 76 | 221 |
| 8 | 761 | 6647 | 329 | 945 | 70 | 61 | 306 |
| 11 | 762 | 6947 | 21 | 29 | 65 | 62 | 311 |
| 14 | 763 | 6707 | 341 | 937 | 64 | 61 | 300 |
| Timeless | 762 | 6080 | 602 | 2128 | 94 | 75 | 259 |
| All | 4570 | 36300 | 1377 | 4230 | 508 | 360 | 1572 |

The larger survey recorded seven more missed paydays than 0.17.2. Six governments had quiet starts (011, 070, 183, 233, 246, 445). A total of 389 governments had no honoured start. In the separate [one-year audit](CampaignAudit.csv), 762 took an action, 628 repeated, 82 experienced a crisis and 47 later had a clear day. There were 178 shortfalls across 73 countries. No active institutional room or war was observed by day 24.

* The founding matrix saved 765 governments on 663 worlds. All 12,240 government and starting Age combinations executed an immediate decision and reloaded. There were 765 accession titles, 6,120 exclusive traits, 208 shared traits and 300 synergies. Save median, P95 and maximum were 6.69, 15.51 and 858.39 ms. Load times were 37.91, 56.17 and 262.34 ms. These include concurrent checks and warm-up.
* The four-day comparison covered 765 governments, 1,899 decisions and 1,161 abstentions. Eight days for 018–765 gave 748 handovers, 748 ceremonies, 710 transfers, 2,955 decisions and 3,029 abstentions. The 765 funded changes also passed. Founding advice covered 4,590 positions in 234 worlds, with 85 holds and 26 governments varying the opening or fee. All [575 office reports](OfficeIndex.md) matched.
* The twelve-day trial recorded 3,870 choices, 601 repeat actors, 426 later terms and 61 crisis observations. The twelve-year trial reached 627 residents. In the hereditary test both courts reached Age 16 over 84 years with 1,041 living residents. Live managed memory after collection moved from 26.35 MB to 48.30 MB and fell to 21.28 MB after release. No tracked final references survived. Native and graphics allocations remain outside the test.

### 0.17.3 Windows preview

[Launch the isolated build](../../Play%20SOVEREIGN%200.17.3%20Dev.cmd). The export matched 955 source, data and project inputs. Total package size was 200,882,851 bytes. The SHA-256 of `Sovereign.dll` was `C982BAFC79416DD65482E16656EA97C211E9F87EA2B55B1BB0A8DE8200602C4F`. Headless Godot checked all 765 cards, emblems and medals, 748 district registers, government controls, deadline reminders, viewport commands, large formations, demolition and damaged checkpoint recovery. The export and smoke logs were free of warnings and errors. See [performance](Performance.md) for headless timing and untested physical input.

```powershell
foreach ($from in '0.17.2','0.17.1','0.17.0') {
    .\Tests\Measure-SeatCarryover.ps1 -From $from
}
```

The [upgrade script](../../Tests/Measure-SeatCarryover.ps1) uses the installed versioned assemblies. For each old version it generated four synthetic campaigns. An architectural award, vehicle order, unsold pair and commercial expedition each retained the original obligation, stock and cash across the upgrade. Repeating a paid decision on the same day failed without changing the save. All twelve advanced and saved again. No historical player saves were examined. The windowed benchmark received a `-WhatIf` command check only.

## 0.17.2 campaign results

All 120 distinct simulation commands passed across isolated Release builds. The first two groups ran 113 and seven commands. After the last workforce change, 28 checks ran again, including the six-start survey, the audit, the 12-day campaigns, handovers, payroll, the endurance trial and the four-year company trials. The final runner matched all 925 source, project and data files. Its build had no warnings or errors. The founding matrix and 91 other commands were from the earlier build. Each run had a single .NET processor at below-normal priority. The game in use and the player's saves remained separate.

### Opening and succession results

* The [founding matrix](Coverage.csv) saved and reloaded 765 governments in 663 worlds. Every government took an action with its own resources and reloaded successfully in all 16 starting Ages, giving 12,240 combinations. Counts include 765 ceremony titles, 6,120 exclusive traits, 208 shared traits and 300 synergies. Save time was 6.58 ms median, 14.33 ms at P95 and 690.51 ms at worst. Load time was 36.84, 48.69 and 225.56 ms respectively. These samples include cold starts under concurrent load.
* The four-day comparison for 765 governments matched 1,896 decisions and 1,164 abstentions in 39 pairs of worlds. The eight-day comparison for 018–765 matched 2,949 decisions and 3,035 abstentions. There were 748 distinct signed entries and ceremony titles, 710 transfers with business pending, 415 dated notices and 31 last-day notices. The separate transfer trial changed all 765 governments with 382 finished sites, 383 active jobs and three heirs recorded.
* All 4,590 founding positions across 234 worlds matched after reload. There were 85 holds and 26 governments with a different recommended order or price across the six starts. The [office check](../../Tests/Measure-SeatOffices.ps1) reconciled [575 reviews](OfficeIndex.md) with the handovers, advice and six-start results.
* The [company report](../../Tests/Measure-SeatCompanies.ps1) accepted all 24 annual rows. It rejected a truncated history, a duplicate row, inconsistent delivery accounting, an omitted first observation and an unearned honour.

### Six first years per government

The [survey](CampaignSurvey.csv) used 252 worlds and 4,590 country starts. A crisis counts as cleared if there was at least one clear day later in the same run. It can return. Short pay counts country-days. Every row below covers 765 countries.

| Opening | Acted | Decisions | Countries missing pay | Short-pay days | Crisis | Later clear | Honoured |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 760 | 4432 | 0 | 0 | 110 | 26 | 174 |
| 5 | 762 | 5487 | 84 | 191 | 103 | 76 | 221 |
| 8 | 761 | 6621 | 329 | 942 | 70 | 61 | 305 |
| 11 | 762 | 6924 | 20 | 28 | 65 | 62 | 310 |
| 14 | 763 | 6678 | 340 | 935 | 64 | 61 | 299 |
| Timeless | 762 | 6060 | 602 | 2127 | 94 | 75 | 258 |
| Total | 4,570 | 36,202 | 1,375 | 4,223 | 506 | 361 | 1,567 |

The previous preview had 4,564 starts with decisions and 4,482 days with short pay, including 2,385 in Timeless. Across the 0.17.2 samples, countries posted 54,384 gold for decisions. None had a day below 98% meal coverage. There were 391 governments with no first-year honour in any setting. For 191–765, 3,445 of 3,450 starts acted, making 27,152 decisions. These countries missed pay on 2,978 days. Of 367 starts with a crisis, 252 later recorded a clear day.

Five governments had a quiet start. Warrior Monarchy and Authoritarian Federation made no decision in any of the six settings. Military Industrial State was quiet at Ages 1, 5 and 8. Inventors' Union was quiet at Age 1. Dairy Cooperative was quiet in Ages 1, 8 and 11 and Timeless. Its other two starts opened stalls without completing a paid round by day 24. Use the seed fields in the CSV to reproduce these conditions. The [39-world audit](CampaignAudit.csv) is a different set of starts. Only 011, 070 and 183 made no decision there.

### One last load of wood

The first investigation ran 20 corporate governments on seed 17208 using the previous rules with extra observations in a disposable copy. The second home, site 627, received eight wood on day 22 and a ninth on day 23. Its bill required ten. Both builders had a job, the stores had no wood and the operating lumber camp 181 had nobody. One idle builder at the unfinished camp 660 was waiting for the same resource.

A fork on day 23 used the ordinary workplace command to move that worker from 660 to 181. Both sides started from the same stock. The first wood reached stores by day 28. On day 30 the house finished and capacity rose from 20 to 30. On day 31 the jury had recorded its second acceptance. In the original run, site 627 still held nine wood on day 96. The first isolated workforce change repeated the completion and acceptance dates. It yielded seven approvals, no refusals and no missed paydays over four years. This was an intermediate result. Changes to neighbouring companies alter later outcomes.

The current `--seat-guild-years` regression checks for at least 30 beds and two acceptances by day 31 on that seed. For a manual inspection, observe `Building.SiteMaterials`, `Workers(site.Id)`, `Citizen.Supply`, the country’s wood and treasury, `MissedPay` and `InspectGuild(0)`. Use the unfinished house and vacant camp in the generated world. Entity numbers can change. The automatic rule applies only to computer countries.

### Four-year company campaigns

Use the same Release runner as above. In PowerShell 7 the following checks the complete 120-country report, both annual ledgers, cumulative values and award conditions. It writes only the 24 compact annual observations. Each row is cumulative through the stated day. StartAge 0 means Timeless.

```powershell
$history = dotnet $runner --seat-guild-years
if ($LASTEXITCODE) { throw 'Company trial failed' }
$rows = @($history | .\Tests\Measure-SeatCompanies.ps1)
if ($rows.Count -ne 24) { throw 'Incomplete company history' }
$rows | Export-Csv Docs/SeatOfPower/CompanyCampaigns.csv -UseQuotes AsNeeded -Encoding utf8
```

Use [the annual observations](CompanyCampaigns.csv) to trace both decisions in the same world. Each of the six Huge maps started with 191–210 and ordinary stocks. Ages 1, 8 and 14 used local stores. Ages 5 and 11 and Timeless used national inventories. Each world reloaded every six days, giving 96 reloads and 1,920 comparisons across the 20 neighbours. The opening year is part of this series. Do not add it to the first-year survey as an independent observation.

| Start and seed | Guild accepted | Rejected | Guild missed pay | Generation / proven | Civilian | Army | Via market | Lapsed | Fleet missed pay |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Age 1 · 17201 | 5 | 0 | 26 | 1 / 1 | 0 | 1 | 0 | 0 | 0 |
| Age 5 · 17205 | 7 | 0 | 0 | 7 / 7 | 14 | 6 | 14 | 1 | 0 |
| Age 8 · 17208 | 6 | 0 | 0 | 7 / 6 | 9 | 4 | 9 | 1 | 2 |
| Age 11 · 17211 | 5 | 1 | 0 | 6 / 6 | 13 | 3 | 13 | 0 | 0 |
| Age 14 · 17214 | 7 | 0 | 0 | 7 / 7 | 11 | 11 | 10 | 0 | 3 |
| Timeless · 17200 | 2 | 1 | 29 | 4 / 4 | 4 | 0 | 4 | 0 | 0 |

The Guild earned five honours over 32 accepted commissions and two rejections. On seed 17208, the final build recorded six acceptances, no rejections and no missed paydays. The prior preview had one acceptance, five rejections and 35 short-pay days there. The Age 1 Guild still missed 26 paydays and had four days below 98% meal coverage. Timeless missed 29 paydays compared with 13 in 0.17.1. It ended with 94.13 gold and two acceptances, one short of the honour. On day 96 it had a qualified jury and no active commission.

Car Brand delivered 51 civilian units, including 50 via markets, and 25 military units. It serviced 36 deliveries. Two orders lapsed. Four starts earned **Fleet supplier**. Age 1 reached only one military sale, while Timeless found no military buyer. The Age 8 and Age 14 companies missed two and three paydays respectively. Because the two offices and their neighbours share a world, the results reflect interactions among choices, construction and the economy.

### Timeless payroll investigation

In an intermediate run on seed 17200 the Guild had 589 food, two empty markets and 16 unpaid workers on day 86. The first staffing adjustment treated eight gold per market post as available income. Observation showed two nominal staff with only 3.3 gold of receipts on day 40. Travel and rest matter. The revised estimate uses four gold per post and a limit of five. Only one surplus worker can transfer at a daily review.

| Build under test | Timeless Guild days with missed pay | Missed days for its 20 countries | Missed days across all 120 starts | Meal shortfall days | Countries earning an honour |
| --- | ---: | ---: | ---: | ---: | ---: |
| First integration | 70 | 227 | 616 | 26 | 72 |
| First staffing and design changes | 47 | 178 | 564 | 26 | 70 |
| Final staffing change | 29 | 105 | 491 | 26 | 71 |

The last two runs used the same changes to dairy and vehicle decisions. The difference in missed pay between them came from the Timeless world. The other five worlds retained their aggregate pay totals. These runs use one seed per setting. A larger sample is needed to identify long-run food and staffing risks.

### One worker in Ashwood

In the final Timeless world, Ashwood started house 599 on day 26. The Guild bid on day 27. The deadline changed from 37 to 39 on day 28. At the close of every day from 27 through 37 the house had zero workers. At the close of day 32, three builders were working on iron mine 552. By day 38 there was a builder at the house. The jury refused the commission on day 39. The town gained eight beds on day 69. It had already lost its commission.

For a controlled comparison, rebuild the 20-country Timeless world from `CheckCourtCampaigns` with seed 17200. Advance one day at a time and reload every sixth day. Just after day 27, take the citizen with workplace 552 (538 in this run) and use `sim.AssignWorkplace(0, new[] { 538 }, target)` once. Use 599 for the house and 201 for the operating market, in separate runs. Let the normal government and workplace AI run throughout. Confirm the site IDs, nation and job before assigning. Count days with any missed wage and record market income daily. The three runs shared three short-pay days before the fork.

| Single order | First day at 26 beds | Third approval | Market receipts on days 28–38 | Missed paydays in four years | Approvals / refusals | Closing gold | Residents / beds |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| None | 69 | None | 36.2 | 29 | 2 / 1 | 94.1 | 26 / 26 |
| House | 29 | 30 | 44.4 | 40 | 4 / 1 | 0.0 | 35 / 34 |
| Market | 30 | 31 | 72.7 | 28 | 4 / 1 | 144.7 | 38 / 42 |

Market receipts sum the daily readings rounded to one decimal. With the market order, the next daily snapshot showed one worker at the market and one at the house. The new order did not pin the worker indefinitely. Both interventions moved the approval forward. Sending the builder straight to the house produced 11 more short-pay days over four years. The single market order saved just one short-pay day relative to the automatic run. Test the trade-off on other seeds before introducing a general rule. These interventions are diagnostic trials and are excluded from the ordinary campaign totals.

### 0.17.2 Windows preview

The staged project matched 952 source, scene, configuration and data files. The export and headless smoke logs had no warnings or errors. The installed [separate preview](../../Play%20SOVEREIGN%200.17.2%20Dev.cmd) occupies 200,861,075 bytes of package files. Its Sovereign.dll version is 0.17.2.0 with SHA-256 `0E261DFEEE002378C50CA665BF7627E2A292851464A413B5CD9196BD784BBD41`. The launcher keeps its campaigns in a separate SeatOfPower-0172 profile.

Godot opened 765 government cards, 765 strategy guides and decision previews, 6,328 trait buttons on 422 pages and 748 registers after decisions. The checks covered emblem and medal pairs, dismissal, unchanged saves, inspection without issuing orders, construction, workers, demolition, formation handling, queued commands and input ordering. The windowed benchmark was inspected with `-WhatIf` only. See the [timing evidence](Performance.md) for the separate headless runs.

## 0.17.1 campaign results

All 118 distinct simulation commands passed across isolated Release builds, including repeats after changes. The final runner matched 923 source, project and data files. The handover check initially disagreed with Examination State's established accession title. The five existing named rituals now agree with the new officer registers. Test builds use a single .NET processor and below-normal priority. The active game and its saves remained separate.

### Coverage and advice

* The founding matrix opened 765 governments in 663 generated worlds. All 12,240 Age and government combinations chose an available action with the founding resources and reloaded successfully. There were 765 different ceremony titles, 6,120 exclusive traits, 208 shared traits and 300 registered synergies. Save time was 5.71 ms median, 13.72 ms at P95 and 592.95 ms at worst. Load time was 34.46, 47.73 and 194.25 ms respectively. These samples include cold starts under concurrent load.
* In the eight-day comparison for 018–765, the same decisions applied directly and through delegation gave matching state on 2,949 actions and 3,035 abstentions. All 748 registers had different signed entries and ceremony titles. A transfer with business pending preserved the outgoing and incoming terms across a reload for 056–765. The reminder checks observed 415 dated government notices, including 31 on the last day. Dedicated tests distinguished the four inclusive closing dates from dawn settlement.
* Across the whole roster the four-day trial matched 1,894 decisions and 1,166 abstentions in 39 paired worlds. A separate transfer test changed all 765 governments with 382 completed sites, 383 active projects and three heirs recorded.
* The [register check](../../Tests/Measure-SeatOffices.ps1) reconciled the headings, officer titles, installations, signature traits, example choices, advice, decisions, missed paydays and honours in [575 new reports](OfficeIndex.md). The founding advice sample used seed 2412 and up to four compatible signature traits, with 765 countries under six settings. All 4,590 positions matched after reload, including 85 holds. Only 26 governments changed their recommended opening label or price between these starts. Similar starting advice can precede very different gameplay. Later strategic diversity still requires a longer comparison.

### District commissions

Run [the guild cases](Architects.md) at Ages 1, 5, 9, 11, 14 and Timeless. The short tests compare direct and delegated orders, dates, two distinct road segments, an old building returned to service, a destroyed or replaced delivery, an emergency amendment, succession, a government change in the transfer matrix, an occupied district and completion of a contract from an older save. They reject invalid delivery IDs. The player can still bid ahead of construction. After a refusal, the delegate waits for an actual site before another advance bid.

The [four-year runs](Architects.md#evidence-and-limits) exercise ordinary construction and budgets. Use `--seat-guild-years`. Each starts with 20 governments numbered 191–210 on a Huge map. Each country uses up to four compatible signatures in catalogue order. Local stores apply at 1, 8 and 14. Across 96 days per world, 96 world reloads compared the institutions, leaders, ministries, stocks, treasury remainders, populations and Ages of all 20 countries. The table follows only 191. Approval wait counts days with a selected district, no award and an unqualified score. Pay and meal counts are country-days. Meal coverage below 98% counts as a shortfall.

| Start and seed | Accepted | Rejected | Decisions | Missed pay | Meal shortfalls | Crisis days | Approval wait | Closing gold | Honour |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Age 1 · 17201 | 5 | 0 | 43 | 26 | 4 | 0 | 33 | 16.09 | Yes |
| Age 5 · 17205 | 7 | 0 | 51 | 0 | 0 | 0 | 33 | 233.28 | Yes |
| Age 8 · 17208 | 1 | 5 | 45 | 35 | 0 | 5 | 30 | 0 | No |
| Age 11 · 17211 | 5 | 1 | 26 | 0 | 0 | 0 | 7 | 615.19 | Yes |
| Age 14 · 17214 | 5 | 0 | 22 | 0 | 0 | 0 | 8 | 493.84 | Yes |
| Timeless · 17200 | 4 | 1 | 25 | 13 | 0 | 0 | 16 | 235.48 | Yes |

On seed 17201, the first version with delivery receipts and no walks stayed below the jury threshold for 82 days and finished with no accepted work. Giving paid drawings priority over walks led to three acceptances and 35 missed paydays. Preferring walks while there was no qualifying construction gave five acceptances and 26 missed paydays. That preference produced 51 missed paydays in Timeless, compared with 13 without automatic walks. The final policy uses the free option automatically during the first two production stages, with the faster draft first when work is underway. Other stages keep the manual option. The observed change in payroll includes changes in population and the construction timeline. The test cannot attribute it solely to fees.

Seed 17208 finished with an active housing award and no delivery against it. Five earlier awards were refused. It recorded 35 missed paydays and five days in crisis. The final rule protects against repeated advance bids but cannot staff an active site. In Timeless a civic building was delivered on the last simulated day and still awaited the next jury review. The tally excludes that pending award.

### Reproduce the register checks

In PowerShell 7, use the runner defined above. The review check needs the current [annual survey](CampaignSurvey.csv) and [opening coverage](Coverage.csv) in the repository. To rebuild the survey, follow [the survey recipe](#reproduce-the-survey). The two logs below contain short records for each charter. They are removed on exit.

```powershell
$folder = New-Item -ItemType Directory -Path (Join-Path '.tools' ('offices-' + [guid]::NewGuid().ToString('N')))
$created = [System.Collections.Generic.List[string]]::new()
try {
    foreach ($test in 'seat-handovers','seat-briefings') {
        $path = Join-Path $folder.FullName "$test.log"
        $created.Add($path)
        dotnet $runner "--$test" | Set-Content -LiteralPath $path -Encoding utf8
        if ($LASTEXITCODE) { throw "Incomplete office check $test" }
    }
    .\Tests\Measure-SeatOffices.ps1 -InputDirectory $folder.FullName
} finally {
    foreach ($file in $created) {
        if (Test-Path -LiteralPath $file -PathType Leaf) { Remove-Item -LiteralPath $file }
    }
    if (!$folder.GetFileSystemInfos().Count) { $folder.Delete($false) }
}
```

### Annual survey across the full roster

[CampaignSurvey.csv](CampaignSurvey.csv) covers the same 252 seeded worlds and settings as the [earlier six-start survey](#six-annual-starts-for-all-governments). Each country had four reload comparisons. One missed payday means at least one worker went unpaid during that country-day. A clearance counts any later day without the crisis. A government can face it again.

| Start | Acted | Decisions | Starts missing pay | Missed paydays | Crisis starts | Later clear | Earned honours |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Age 1 | 759 | 4,428 | 0 | 0 | 110 | 26 | 173 |
| Age 5 | 760 | 5,476 | 85 | 193 | 103 | 76 | 220 |
| Age 8 | 761 | 6,611 | 329 | 941 | 70 | 61 | 305 |
| Age 11 | 761 | 6,909 | 20 | 28 | 65 | 62 | 309 |
| Age 14 | 761 | 6,664 | 340 | 935 | 64 | 61 | 298 |
| Timeless | 762 | 6,018 | 602 | 2,385 | 94 | 72 | 258 |
| All starts | 4,564 | 36,106 | 1,376 | 4,482 | 506 | 358 | 1,563 |

The first year had no days below 98% meal coverage. Of 506 starts with a crisis, 148 lacked a later clear day. Across 765 governments, 392 earned no honour within the first year. The six first-year Architects' Guild starts took 67 decisions with 43 gold in total posted fees and six missed paydays, all in Timeless. The longer sample above is separate.

The [39-world audit](CampaignAudit.csv) recorded 6,073 decisions, 625 repeat participants, 619 changes into later terms and 271 countries with an honour. Of 82 with a crisis, 47 recorded a later clear day. Across 73 countries, 178 country-days had missed pay. Ages 1–5 accounted for 156 of those, with 36 of 300 nations closing below one gold. Governments 011, 070, 183, 234, 237 and 445 abstained. No wars or operating national institutions were observed within its short window.

### 0.17.1 Windows preview

The [separate Windows launcher](../../Play%20SOVEREIGN%200.17.1%20Dev.cmd) uses its own profile. The exported inputs matched all 951 staged source, data and project files. The package totals 200,840,979 bytes. `Sovereign.dll` reports 0.17.1.0 with SHA-256 `71BD65CA5A26B0CF123CE010860DF4D3E0A06D83C6446309B4540709029D21FC`.

Opening hundreds of panels within a single frame hit the engine’s object limit during an initial isolated test. The smoke check now yields every eight registers so queued controls can be freed. The full repeat and the final export passed without warning or error. The checks exercised all 765 government cards and guides, 6,328 trait buttons on 422 pages, 16 sections at seven logical sizes, 765 different emblem and medal pairs and 748 register panels after actions. They also checked demolition, transfers, remapping and battlefield orders. See [pacing](Performance.md) for headless measurements. The windowed command was previewed with `-WhatIf` only. Displayed motion, human input latency and live audio still require desktop testing.

## 0.17.0 campaign results

All 115 distinct simulation commands passed across isolated Release builds. The last build matched 910 simulation sources, test sources, project and data files. There were 150 executions, including repeats. An old victory fixture set service bits without assigning households. The corrected test earns service and consumes its own stone. Paired handovers exposed twelve mismatches between ceremony defaults and the earlier succession rules. The new records now use each government's actual rule. A chronicle test now compares against an ordinary attendant on the same days, including a scheduled family visit during the longer research period.

The founding matrix covered 765 governments across 663 worlds, all 12,240 choices of charter and starting Age, 216 ceremony titles, 6,120 exclusive signatures, 208 shared traits and 300 synergies. Every founding position could execute an action with its own resources and reload. The save median, P95 and largest time were 4.81, 10.03 and 580.97 ms. Loads took 31.95, 47.80 and 186.05 ms. These times include cold starts.

### Mountain Hold and inherited duties

* [Mountain Hold](Estates.md#122-mountain-hold) ran at Ages 1, 5, 9, 11, 14 and Timeless. The tests rejected half a unit of food, unpaid guards and three malformed records. They checked actual compensation, the speaker’s personal payment, one oath for two vacancies, merged households, the first claim on supplies and a new leader inheriting the household oath. In 48 additional paired reviews, identical instructions produced identical saves, including a mid-shortage reload. Seven actions were authorised. The tests use controlled production.
* [Baronial Republic](Estates.md#130-baronial-republic) gained defiance on the first overdue day, cleared its reminder, ratified by majority and recovered under the agreed tax terms. [Ancestor Veneration State](SynodRegisters.md#164-ancestor-veneration-state) completed a chronicle in five to one days with the same visit count and date as a family keeping no chronicle. Both checks include Timeless and reloads.
* [Military Industrial State](ServiceRegisters.md#183-military-industrial-state) carried fractional production forward, checked actual stock on delivery and allowed a single paid extension. Direct administration and delegated authority also share the new controls for [personal decisions and bounded approvals](Tasks.md).
* All 173 governments in 018–190 had distinct entry records and ceremonies. On seed 42, eight days apiece matched over 704 decisions and 680 abstentions. The two sides used equal instructions and reloaded after four and eight days. The controlled term changes for 056–190 preserved business in progress across 135 transfers. The independent four-day comparison of all 765 governments matched 1,894 choices and 1,166 abstentions in 39 paired worlds.

### Six annual starts for all governments

[CampaignSurvey.csv](CampaignSurvey.csv) condenses 4,590 country starts in 252 independently seeded worlds. There were 1,008 world reloads, with 18,360 comparisons of national state, population and current Age. The runner checks for two decisions on one day, invalid institutions, negative or non-finite treasuries and calendar drift. The funded decision comparison uses different worlds.

The trial uses Huge maps, diplomacy, food, seasons, living populations, charter victories and royal legacies. It takes up to four compatible signature traits in catalogue order. The tests use ordinary opening resources. Each world runs for 24 days. Local stores are enabled at Ages 1, 8 and 14. Ages 5, 11 and Timeless use national stores. Maps, neighbours and inventories vary with the seed. Differences between rows cannot be attributed solely to Age.

| Start | Acted out of 765 | Decisions | Starts missing pay | Missed paydays | Crisis starts | Later clear | Earned honours |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Age 1 | 759 | 4,421 | 0 | 0 | 110 | 26 | 173 |
| Age 5 | 760 | 5,469 | 85 | 193 | 103 | 76 | 220 |
| Age 8 | 761 | 6,607 | 329 | 941 | 70 | 61 | 305 |
| Age 11 | 761 | 6,912 | 20 | 28 | 65 | 62 | 308 |
| Age 14 | 761 | 6,667 | 340 | 935 | 64 | 61 | 298 |
| Timeless | 762 | 6,015 | 602 | 2,384 | 94 | 72 | 258 |
| All starts | 4,564 | 36,091 | 1,376 | 4,481 | 506 | 358 | 1,562 |

One missed payday is a country-day with at least one unpaid worker. Meal coverage never fell below 98%. Posted prices totalled 54,160 gold. This figure excludes payments embedded in decisions and refunds. A later clear day means a crisis was followed by at least one day without a warning. It can return. There were 148 starts with no observed clearance, including 84 at Age 1.

Governments 011, 070 and 445 took no decisions on all six starts. Government 183 abstained at Ages 1, 5 and 8, 234 at Ages 5, 11 and 14, and 237 and 246 at Age 1. The controlled `--seat-crisis` scenarios change eligibility or resources and check the response. They cannot establish the reason for every abstention on a different map.

For 121–190, 417 of 420 starts acted, with 2,277 decisions. Of 40 starts with crises, 26 subsequently had a clear day. The 14 unresolved examples were 127 at 17101, 128 at 17101 and 17100, 137 and 138 at 17121, 163 at 17141, 17145 and 17148, 165 at 17141, 166 at 17161 and 17165, and 168 at 17161, 17165 and 17160. These are priorities for longer campaigns. There were 469 missed paydays in 140 starts.

### Reproduce the survey

Add the starting Age to the seed base, with zero for Timeless. Seed bases by first catalogue number are 001 → 17060, 004 → 16700, 018 → 16800, 036 → 16820, 056 → 16900, 067 → 16920, 081 → 17000, 101 → 17020, 121 → 17100, 136 → 17120, 151 → 17140, 166 → 17160 and 179 → 17180. From 191 onward, use consecutive blocks of twenty, ending at 765. Start at 17200 and add twenty for each subsequent block.

In PowerShell 7 use the runner above and save just the output of the seven campaign commands in a fresh temporary directory. The [survey script](../../Tests/Measure-SeatSurvey.ps1) checks identities, world count, completion messages and unique Age samples. It returns one row per government. The following script removes the logs it created after processing. It preserves any unexpected files.

```powershell
$folder = New-Item -ItemType Directory -Path (Join-Path '.tools' ('survey-' + [guid]::NewGuid().ToString('N')))
$created = [System.Collections.Generic.List[string]]::new()
try {
    foreach ($group in 'court','district','ballot','ministry','commons','highlands','frontier') {
        $file = Join-Path $folder.FullName "seat-$group-campaigns.log"
        $created.Add($file)
        dotnet $runner "--seat-$group-campaigns" | Set-Content -LiteralPath $file -Encoding utf8
        if ($LASTEXITCODE) { throw "Incomplete $group survey" }
    }
    $rows = .\Tests\Measure-SeatSurvey.ps1 -InputDirectory $folder.FullName
    $rows | Export-Csv -LiteralPath Docs/SeatOfPower/CampaignSurvey.csv -Encoding utf8 -UseQuotes AsNeeded
} finally {
    foreach ($file in $created) {
        if (Test-Path -LiteralPath $file -PathType Leaf) { Remove-Item -LiteralPath $file }
    }
    if (!$folder.GetFileSystemInfos().Count) { $folder.Delete($false) }
}
```

### Audit and long campaign

The [separate audit](CampaignAudit.csv) remains a one-year sample in 39 worlds with different seeds. Its 765 country rows matched 0.16.9. Of 759 governments taking action, 625 did so repeatedly. There were 6,066 decisions and 619 later terms. Of 82 crisis starts, 47 subsequently cleared for at least one day. There were 178 missed paydays in 73 countries. No war or active institutional project was observed. The twelve-day funded sample recorded 3,859 choices, 601 repeat users, 426 successions and 61 crisis observations.

The 84-year run reached 1,041 residents, six terms for the Crown and five for Feudal Empire. Bram Reed qualified on day 2,013. The simulation continued through day 2,016. All 84 annual reloads passed. Of 82 earlier checkpoint pairs, no old state or save string remained reachable after full collection. Peak observed managed memory was 225,961,216 bytes. Live managed memory after collection reached 81,858,448 bytes, up from 48,330,928 in the preceding preview. The peak UTF-8 checkpoint was 9,319,209 bytes. The runner now samples large object heap size and fragmentation separately.

| Year | Residents | Live managed bytes | Live bytes on large object heap | Fragmented bytes there |
| --- | ---: | ---: | ---: | ---: |
| 48 | 1,027 | 57,021,664 | 31,689,672 | 4,457,720 |
| 80 | 1,029 | 80,550,312 | 53,673,184 | 36,492,312 |
| 84 | 1,041 | 81,858,448 | 54,662,072 | 16,900,880 |

The 12-year, four-country run released its last six tracked references, leaving 38,045,080 managed bytes in the test process. For the 84-year run, two further save and load cycles of the final world matched the day and population. The buffer listener observed one buffer identifier at each capacity of 1,048,576, 2,097,152, 4,194,304, 8,388,608 and 16,777,216 elements. At each size it recorded two rentals, two returns and no new allocation events. This measures reuse for the warm cycles only.

After releasing the 84-year campaign and collecting in a separate stack frame, all ten tracked final references were gone. Managed memory stood at 54,843,712 bytes, including 34,376,216 live bytes on the large object heap. The two latest checkpoints, their prior worlds, the final simulation and the two additional save and load pairs were checked. These measurements exclude native allocations, the engine and GPU memory. They show buffer reuse and no surviving tracked states or strings. They cannot attribute every retained byte or establish the cause of the difference between versions. The extra collections and buffer listener are confined to the test process.

### 0.17.0 Windows preview

The [Windows development launcher](../../Play%20SOVEREIGN%200.17.0%20Dev.cmd) uses a private profile and a separate x64 export. The release totals 200,421,715 bytes. Its staged inputs matched 939 project, source and data files. `Sovereign.dll` reports 0.17.0.0 and SHA-256 `26C1F3867FB57560149B0B981AA42A3585BD4A19DC79D18A60E7DBDDF564FB82`. The first export caught fifteen duplicate device entries. The corrected export retained the existing individual art and added 55 missing devices. Final export and smoke logs contained no errors or warnings.

The headless game opened 765 government cards and their guides, exercised all 6,328 trait buttons on 422 pages, rasterised 225 emblems and 225 medals and checked 173 registers after real decisions. It checked 16 focusable sections at seven logical sizes, inspected task controls and tested alert routing, demolition, battlefield selection and checkpoint recovery. See [the release replays](Performance.md#0170-verified-preview). The windowed benchmark was previewed with `-WhatIf` only. Desktop input, audio, visible rendering and manual accessibility remain open.

## 0.16.9 campaign results

The isolated Release build matched 906 simulation, test and data files. The first pass exposed a stale 063 decision reminder for a courier in transit. The fix retains the deadline under Orders after the decision has been used. The focused executive case and the roster-wide opening check passed after the fix. All 112 distinct commands passed across the builds, including a final set of 22 on the expanded handover and alert code.

The founding matrix saved and reloaded 765 governments in 663 worlds and exercised 12,240 government and Age openings against founding resources. It counted 146 ceremony titles, 6,120 exclusive traits, 208 shared traits and 300 synergies. Save times in milliseconds were 4.91 median, 12.08 P95 and 603.50 maximum. Loads were 32.59 median, 43.95 P95 and 189.20 maximum. These are simulation tests and include cold starts.

### Business carried into a new term

* **056 Imperial Bureaucracy** gained two days once per appeal. The clerk’s absence reduced throughput by two routine cases on each of two reviews. All six starting conditions retained the extension on succession and reload. The test rejected a second extension and an orphaned flag. Separate cases exercised expiry, household losses, recovery and voluntary constitutional change.
* **018–120** recorded 103 distinct commitment descriptions and ceremonies. Seed 42 uses three nations, Timeless, 500 gold for the tested country and local inventories for even numbers. The manual run took each recommended choice and the delegated run invoked the normal decision code. The saves matched through two four-day intervals per government, with 497 decisions and 327 abstentions. In a separate controlled transfer each government from 056 to 120 carried its current business across a change of leader and reload. Checks included unpaid bargaining agreements, the last day of a feast or family vow and the day before a gift falls due.
* **All 765** ran in 39 paired worlds starting at seed 16940. Over four days, 1,894 decisions and 1,166 abstentions agreed through two reloads. A missing historical receipt remained absent. Seven corrupt receipts were rejected. The transfer matrix separately exercised funded orders, appointments, jobs and research across all 765 changes of government.

### Six starts per government

For each group below, use the seed base plus 1, 5, 8, 11, 14 or 0 for Timeless. Each Huge world has the listed governments as neighbours, the first four compatible signatures, ordinary starting funds, seasons, food, diplomacy, living residents, charter and dynasty objectives. Ages 1, 8 and 14 use local stores. At days 6, 12, 18 and 24, compare each country’s institution, leader, ministry, stock, treasury remainder, population and Age across a reload. All 1,560 country comparisons passed. A crisis counts a start with one or more warnings. A clearance means at least one later day without a warning.

| Range | Seed base | Starts | Acted | Decisions | Missed paydays | Crises | Cleared |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 056–066 | 16900 | 66 | 66 | 507 | 76 | 2 | 2 |
| 067–080 | 16920 | 84 | 78 | 653 | 96 | 0 | 0 |
| 081–100 | 17000 | 120 | 120 | 1,244 | 126 | 10 | 7 |
| 101–120 | 17020 | 120 | 120 | 1,139 | 123 | 21 | 16 |
| Total | All | 390 | 384 | 3,543 | 421 | 33 | 25 |

* [056–080](Ministries.md) includes 90 decisions for 056, with no missed wages or meals for that government. All six quiet starts were 070. A healthy capital did not need intervention. Loyalty at 49, loss of capital access or strain at four prompted a charter in separate checks.
* [081–120](Commons.md) includes the eight starts with no later clear day. Repeat 085 in Age 1 and Timeless, 086 in Timeless, 106 in Age 5, 109 in Ages 8 and 14 and 119 in Ages 1 and 5. These observations do not establish that recovery is impossible.
* There were no meal deficits. Across 136 affected starts, missed paydays by starting condition were 0, 18, 84, 2, 102 and 215 respectively. The highest was ten days for 093 Labour Commonwealth on seed 17014. Investigate the dependence on storage and starting conditions with matched seeds before changing the wage rules.

### Roster and long-run checks

The [one-year audit](CampaignAudit.csv) reproduced the [previous totals](#ordinary-budgets-in-0168), including 178 unpaid days across 73 governments. Of 300 starts in Ages 1–5, 62 missed 156 paydays and 36 finished under one gold. One event reference changed for 687 The Historian. No financial measure changed. The paired payroll test still reported 12 missed paydays and no meal deficits.

The 84-year test completed 2,016 days with 1,041 living residents and 1,642 individuals observed. The last save was 9,318,504 UTF-8 bytes. The peak managed sample was 247,178,016 bytes. After full collections the year 48, 80 and 84 readings were 40,269,592, 47,022,784 and 48,330,928 bytes. Weak references to 82 earlier pairs of world states and save strings found none reachable after collection. The last two pairs are excluded to avoid counting the current checkpoint. Growing history, the live population, native memory and displayed frame times need separate review.

### 0.16.9 Windows preview

The [separate Windows launcher](../../Play%20SOVEREIGN%200.16.9%20Dev.cmd) points to an x64 release of 200,325,619 bytes. The staging copy matched 936 project, source and data inputs. The exported `Sovereign.dll` has version 0.16.9.0 and SHA-256 `D1F1AB82C4D173B92FF14028873012168D4D0DDED58555C4B20BD56740ADB11A`. The editor and headless smoke logs were free of warnings and errors.

The packaged game opened all 765 cards and guides and exercised 6,328 trait buttons on 422 pages. It rasterised 173 emblems and the 173 corresponding medals, tested 103 registers after real decisions, and opened National history for the 65 new registers. The controls and inspection checks left campaign state unchanged. The smoke run also tested alert routes, demolition, input ordering, government navigation at seven logical sizes, combat and checkpoint recovery. See [replay measurements](Performance.md#0169-verified-preview). Visible gameplay, audio quality, physical input and manual accessibility remain open.

## 0.16.8 campaign results

The isolated Release build matched 902 simulation, test and data inputs. The 108 commands above passed across the development builds. Two of the first 107 commands caught regressions. Chapter duty for 021 remained actionable after the daily decision. A regional payment for 031 could consume protected cash at the reserve boundary. Both were corrected and retested. The final set of 24 included the new handover check and repeated campaign, transition and save tests. The final 84-year repeat completed all checkpoints after an interrupted test session.

The matrix saved and reloaded all 765 governments in 663 worlds and exercised an opening and reload for each of 12,240 founding Age combinations. It counted 82 ceremony titles, 6,120 exclusive and 208 shared traits and 300 synergies. Save times in milliseconds were 4.53 median, 11.01 P95 and 956.65 maximum. Load times were 30.96, 42.65 and 1,010.84. The [coverage report](Coverage.csv) still flags 32 governments in 58 similar pairs. No government has completed the full presentation, balance and accessibility review.

### District campaigns

The four sets of targeted cases cover [regional crowns](ProvincialCrowns.md), [assemblies](Assemblies.md) and [public obligations](Communities.md). They exercise a change of ruler with a military pledge, handling of local supply, contested offices and remedies when a commitment fails. See the [register guide](Districts.md) for specific rules and comparisons.

The two neighbouring groups started in Ages 1, 5, 8, 11, 14 and Timeless, with local stocks in 1, 8 and 14. The seeds were 16800 and 16820 plus the starting Age, with zero for Timeless. Each country chose four signatures and used ordinary founding funds. All 228 country starts acted. Four reload comparisons per country, every six days, gave 912 matches. No country missed a meal.

| Catalogue | Starts | Decisions | Countries with a missed payday | Missed paydays |
| --- | ---: | ---: | ---: | ---: |
| 018–035 | 108 | 967 | 38 | 157 |
| 036–055 | 120 | 1,275 | 43 | 133 |
| Total | 228 | 2,242 | 81 | 290 |

The handover comparison used three nations, Timeless, seed 42 and 500 gold per test country. Even catalogue numbers used local stocks. For each of 018–055 a direct decision followed the same recommendation as a delegated decision, including occasions to abstain. Over eight days with four-day reloads, the two paths had identical saves across 220 decisions and 84 abstentions. Each government had a distinct opening ceremony title and entry record. The checks also exercised four malformed records and an old term with no entry information. The test measures agreement under identical instructions. A player choosing independently may find other strategies.

### Ordinary budgets in 0.16.8

In the [39-world audit](CampaignAudit.csv), 759 governments made 6,066 decisions and 625 acted repeatedly. Numbers 011, 070, 183, 234, 237 and 445 stayed quiet. Of 82 governments with a crisis, 47 later had a clear day. There were 619 governments with a change of term, 272 with honours and no wars or active national project days. No one missed a meal.

| One-year comparison | 0.16.7 | 0.16.8 |
| --- | ---: | ---: |
| Governments with unpaid wages out of 765 | 266 | 73 |
| Missed paydays | 645 | 178 |
| Ages 1–5 with unpaid wages out of 300 | 70 | 62 |
| Missed paydays in Ages 1–5 | 191 | 156 |
| Ages 1–5 ending below one gold | 40 | 36 |

Of the 765 matched starts, 224 improved, 526 held steady and 15 got worse. Eleven of those 15 had previously paid every day. These are 150, 243, 291, 301, 407, 453, 463, 511, 542, 558 and 701. [Earlier gathering and market staffing](FiscalAI.md) left protected stocks and sale prices intact. The separate two-seed test recorded 12 missed payments over 3,456 country-days, down from 25.

All 13 follow-up countries reproduced their day 24 observations. They missed 97 paydays across four years, the last on day 55. All paid in full on days 56–96. Numbers 005, 006, 016 and 407 ended without a staffed market. Number 005 missed 22 payments in total. Number 042 missed 16 after a clean first year.

The separate 12-day test with 120 gold recorded 3,859 decisions, 761 active governments, 601 acting repeatedly, 426 changes of term and 61 crisis observations. The four-country follow-up ran 96 days and ended with 194 residents, 123 decisions and 16 later terms.

### Long-run repeat

The two courts ran 2,016 days and reloaded annually. The founding pair reached Age 16 with 1,041 living residents and 1,642 individuals observed. The Crown won on day 2,013. The transfer branch on day 217 preserved the ruler, consort, heir, three laws and eight ministers. Counts reached 40 account keys and 80 minutes. The last save was 9,310,903 bytes. Peak sampled managed memory reached 225,818,552 bytes before full collection and 80,458,232 bytes after collection. The year 80 observation exceeded earlier runs and needs investigation.

### 0.16.8 Windows preview

The [separate Windows launcher](../../Play%20SOVEREIGN%200.16.8%20Dev.cmd) points to an x64 release package of 200,187,635 bytes. The staging copy matched all 934 project, source and data inputs. The exported `Sovereign.dll` has file version 0.16.8.0 and SHA-256 `F4A83401F4B5D0AC22D98E80D8CF02A836ECD8C963F751E6AC5930C58F037600`. The editor export and headless run completed without errors or warnings. The launcher points at a new save profile. The normal game launcher is unchanged.

The packaged smoke test opened all 765 government cards and guides, checked 6,328 trait buttons on 422 pages, 111 emblem and medal pairs, 16 government sections at seven logical canvas sizes and all 38 new registers after decisions. Closing the registers left saves unchanged. Checks also covered ownership and demolition, damaged import, viewport selection and queued orders. [Headless performance](Performance.md) measures simulated input. A displayed UI review and physical latency tests remain open.

## 0.16.7 campaign results

### Six court campaigns

The 14 neighbouring courts made 733 decisions across 84 starts, spending 2,245 public gold on decision fees. Each started six times. The courts made decisions in 78 starts. Warrior Monarchy stayed quiet in six peaceful openings. Its controlled service and defeat tests are separate. Across 2,016 nation-days there were 157 missed paydays in 46 starts, 30 days of crisis and no days with meals below 98%. The 16 clearances include repeated recoveries. Matrilineal Kingdom accounts for 27 of the crisis days.

| Charter | Acted | Decisions | Starts missing pay | Missed days | Low meals | Crisis days | Clearances | Starts with honours |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 004 | 6 | 71 | 1 | 2 | 0 | 0 | 0 | 5 |
| 005 | 6 | 38 | 4 | 14 | 0 | 1 | 1 | 6 |
| 006 | 6 | 48 | 4 | 11 | 0 | 0 | 0 | 0 |
| 007 | 6 | 80 | 3 | 7 | 0 | 0 | 0 | 1 |
| 008 | 6 | 42 | 4 | 17 | 0 | 0 | 0 | 6 |
| 009 | 6 | 19 | 4 | 6 | 0 | 0 | 0 | 0 |
| 010 | 6 | 93 | 3 | 8 | 0 | 0 | 0 | 0 |
| 011 | 0 | 0 | 2 | 8 | 0 | 0 | 0 | 0 |
| 012 | 6 | 33 | 4 | 21 | 0 | 0 | 0 | 0 |
| 013 | 6 | 50 | 4 | 17 | 0 | 1 | 1 | 0 |
| 014 | 6 | 55 | 3 | 9 | 0 | 27 | 13 | 2 |
| 015 | 6 | 87 | 3 | 7 | 0 | 0 | 0 | 6 |
| 016 | 6 | 56 | 3 | 9 | 0 | 1 | 1 | 1 |
| 017 | 6 | 61 | 4 | 21 | 0 | 0 | 0 | 4 |

In all six cases 004 used both guilds and fulfilled a contested tender. In the Age 1 world, 004 remained without an honour and finished with 5.76 gold. The Age 14 start missed two payments. A successful AI tender does not prove that the country has balanced its finances. Each of the six worlds was reloaded four times, with 336 individual country comparisons.

### Matched tenders

`--seat-patrician` forks three ordinary, human-led starts with three nations each. Seed 16741 starts in Age 1, 16752 in Age 12 and 16740 in Timeless. Local stores are on in the two Age campaigns. Both scripted branches use the public decision API and wait for legal choices. Supply aims to fulfil one Iron award. Default deliberately misses Silk's delivery date, settles the arrears and attempts a new Iron order. Delegate leaves institutional choices to the court for the full year. All three branches keep the original assets and the other player responsibilities unchanged. The results measure institutional decisions with an unattended economy. They cannot establish the results of active human play.

| Seed | Method | Contested deliveries | Deposits collected | Trust | Closing gold | Missed days | Low meals | People |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 16741 | supply | 1 | 1 | 55 | 62.34 | 0 | 0 | 10 |
| 16741 | default | 1 | 1 | 55 | 59.34 | 0 | 0 | 10 |
| 16741 | delegate | 3 | 3 | 58 | 52.34 | 0 | 0 | 10 |
| 16752 | supply | 1 | 1 | 55 | 0 | 2 | 0 | 11 |
| 16752 | default | 1 | 3 | 51 | 0 | 2 | 0 | 11 |
| 16752 | delegate | 3 | 8 | 55 | 0 | 3 | 0 | 11 |
| 16740 | supply | 1 | 1 | 56 | 20.49 | 0 | 0 | 10 |
| 16740 | default | 1 | 2 | 56 | 18.49 | 0 | 0 | 10 |
| 16740 | delegate | 3 | 5 | 62 | 12.49 | 0 | 0 | 10 |

On all three seeds the scripted branches seated Silk on day 1 and Iron on day 2, then opened the auction on day 3. With immediate supply they accepted Iron on day 4 and delivered on day 5. With default they accepted Silk on day 4, let the day 8 deadline pass, settled on day 10 and delivered a new Iron order on day 13. The delegated branches completed three orders each on days 7, 10 and 13. All three Age 12 branches ended at zero gold. The delegated one missed three paydays compared with two in each scripted branch. Each line includes five reloads.

### Ordinary budgets in 0.16.7

The [39-world survey](CampaignAudit.csv) repeats the same identities, nation slots, seeds, starting Ages and four compatible traits as the 0.16.6 audit with two reloads per world. The 765 governments made 6,024 choices over 24 days. 759 acted, 625 repeatedly. There were 619 later terms and 270 governments earned honours. Of 82 countries with a crisis warning, 47 subsequently had at least one clear day. Governments 011, 070, 183, 234, 237 and 445 did not act. No war was declared and no national project operated in that first year. No country fell below 98% meal coverage.

266 governments missed at least one payment over 645 days of shortfalls. The previous preview recorded 264 over 642. In the first five Ages, 70 of 300 countries missed pay over 191 days, compared with 67 over 186 previously. The number finishing below one gold rose from 37 to 40. Four countries on the Age 4 map at seed 16620 had new shortfalls. Numbers 042 and 645 each missed two days, 081 and 109 one day each. In other worlds, 004, 013 and 407 each had one fewer missed payday. These correlated differences do not identify a single cause.

| Starting Age | Governments | Acted | Missed pay | ≥6 shortfall days | Mean shortfall days | Ended below 1 gold | Saw crisis | Honoured |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 60 | 59 | 0 | 0 | 0 | 0 | 7 | 12 |
| 2 | 60 | 60 | 18 | 0 | 0.78 | 12 | 8 | 16 |
| 3 | 60 | 59 | 22 | 0 | 1.03 | 12 | 10 | 20 |
| 4 | 60 | 60 | 23 | 3 | 1.02 | 12 | 14 | 12 |
| 5 | 60 | 59 | 7 | 0 | 0.35 | 4 | 5 | 14 |
| 6 | 60 | 59 | 0 | 0 | 0 | 0 | 7 | 24 |
| 7 | 45 | 45 | 30 | 0 | 1.53 | 0 | 6 | 21 |
| 8 | 40 | 40 | 17 | 1 | 0.9 | 0 | 1 | 14 |
| 9 | 40 | 40 | 17 | 1 | 1.2 | 0 | 3 | 20 |
| 10 | 40 | 40 | 19 | 1 | 1.13 | 0 | 5 | 16 |
| 11 | 40 | 39 | 24 | 0 | 1.48 | 0 | 2 | 18 |
| 12 | 40 | 40 | 21 | 0 | 1.4 | 0 | 5 | 20 |
| 13 | 40 | 40 | 21 | 2 | 1.1 | 0 | 3 | 11 |
| 14 | 40 | 39 | 15 | 0 | 0.95 | 0 | 4 | 18 |
| 15 | 40 | 40 | 17 | 0 | 0.75 | 0 | 1 | 17 |
| 16 | 40 | 40 | 15 | 1 | 0.72 | 0 | 1 | 17 |

### Four years of wages

`--seat-recovery` uses the same positions as the ordinary survey. A day with both materials at the protected stock floor is counted only if pay was also short. The amount unpaid is cumulative, independent of later recovery. A zero in a date column means the event was absent.

| Government | Seed | Misses by day 24 | Misses by day 96 | Last miss | At floor | Unpaid gold | Low meals | First staffed market | Final gold | Residents |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 004 | 16628 | 1 | 1 | 12 | 0 | 5.75 | 0 | 13 | 1283.02 | 69 |
| 005 | 16635 | 4 | 21 | 46 | 20 | 278.38 | 0 | 0 | 20.87 | 57 |
| 006 | 16603 | 5 | 26 | 49 | 24 | 238.15 | 0 | 0 | 12.09 | 45 |
| 014 | 16620 | 0 | 0 | 0 | 0 | 0 | 0 | 46 | 276.34 | 67 |
| 016 | 16634 | 1 | 10 | 37 | 9 | 106.87 | 0 | 0 | 18.72 | 51 |
| 042 | 16620 | 2 | 20 | 52 | 20 | 190.35 | 0 | 52 | 907.46 | 55 |
| 081 | 16620 | 1 | 10 | 40 | 10 | 74.22 | 0 | 57 | 175.03 | 55 |
| 101 | 16604 | 7 | 12 | 31 | 12 | 118.89 | 0 | 59 | 271.63 | 74 |
| 109 | 16620 | 1 | 3 | 35 | 3 | 15.4 | 0 | 52 | 175.63 | 61 |
| 407 | 16634 | 0 | 39 | 67 | 38 | 350.34 | 0 | 0 | 12.93 | 36 |
| 416 | 16620 | 6 | 9 | 29 | 8 | 53.31 | 0 | 43 | 387.66 | 59 |
| 570 | 16604 | 6 | 16 | 38 | 16 | 186.79 | 0 | 52 | 288.97 | 62 |
| 645 | 16620 | 2 | 18 | 67 | 17 | 152.52 | 0 | 67 | 283.85 | 49 |

All 13 first-year observations matched the audit on missed days, meal shortfalls, treasury and population. The follow-up recorded 185 shortfall days. Both materials were at or below their protected floors on 177 of those days. No country missed a payment after day 67. Countries 005, 006, 016 and 407 still had no staffed market by day 96. The Travelling Circus (407) went from no missed days in the first year to 39 cumulatively by day 96, with 350.34 gold unpaid. Its late trouble would be missed by a first-year check alone. The Patrician Oligarchy missed 5.75 gold on day 12, staffed its market on day 13 and recorded no more shortfalls.

### Other simulations

* The twelve-day funded trial produced 3,853 choices, 601 repeat users, 426 successions and 60 crisis observations. All but 011, 031, 070 and 445 acted. The four-country 96-day check reached 194 residents, 123 decisions and 16 term changes.
* The 32 matched payroll cases recorded 25 missed paydays and no low meals. The twelve-year endurance run ended with 627 residents. The 84-year Crown and Feudal Empire run again reached Age 16 for both with 1,041 residents. There were 54 and 116 decisions, 1,821 and 1,818 active days, six and five terms, 208 treaties and no wars. All 84 annual checkpoints passed. UTF-8 save size grew from 271,559 to 9,305,020 bytes. Peak managed memory sampled was 246,787,424 bytes and the peak after full collection was 46,810,440 bytes.
* The 765 government changes included 382 finished conversions and 383 construction jobs. The founding run checked 765 saved governments in 663 worlds, 12,240 Age decisions with reloads and 45 distinct ceremony titles. The 6,328 traits include 6,120 signatures and 208 common choices. All 300 synergies were present.

### 0.16.7 Windows preview

The suite passed 101 distinct commands across isolated Release builds. The initial 100-command run passed 96. Two fixtures needed the correct district and a genuinely unhoused volunteer. A resolved succession could still offer an alert. Warrior Monarchy could hire an attendant with no current need. After those corrections and a compiler naming fix, all 30 affected commands passed. The 765-government survey, Age matrix and long campaigns record the runs described above. A final subset covered patrician vacancies, approvals, reunification and mixed campaigns after the additional fixes. `--ages-identity` extended the total to 101. The runner checked 889 Core, test and data inputs against its isolated copy. These were staged runs. The long samples were not all repeated after the final targeted fixes.

The Windows x64 package matches 924 exported source and data inputs. The first export caught missing class braces in four guide files. The corrected export compiled without diagnostics and passed Godot's headless smoke checks without errors or warnings. The packaged `Sovereign.dll` has SHA-256 `A933BF00EBB22CB7AC8206DD5F531AD451C6A635A52F07404ABF17E00E3F5C3E`. Package size is 199,997,475 bytes. [Play 0.16.7](../../Play%20SOVEREIGN%200.16.7%20Dev.cmd) has a separate profile.

The automated Godot run opened all 765 preview cards, expanded each guide, checked eight trait labels per card and closed the guide. It also searched by a procurement consequence, compared decisions, exercised the 14 registers and followed both upper-left tender alerts through an award and timber delivery. Detached cards and programmatically activated controls do not measure visibility, clipping, pointing accuracy, live audio or accessibility. See [performance evidence](Performance.md) for the two headless input replays.

## 0.16.6 campaign results

The four-government [matched trials](Payroll.md) and the 765-government [ordinary-budget survey](CampaignAudit.csv) answer different questions. The latter retained the same catalogue identities, nations, seeds and starting Ages as 0.16.5. The audit uses 39 worlds and two reloads in each. A payment failure means one or more workers or soldiers went short at that day's close. A crisis clearance means the government board no longer reported a crisis on a subsequent day. Neither measure tracks repayment or permanent recovery.

The survey recorded 6,030 decisions. Of 765 governments, 759 acted and 625 acted more than once. There were 617 later terms and 270 governments with at least one honour. Of 83 with an observed crisis, 48 later recorded a clear board. The six quiet governments were 011, 070, 183, 234, 237 and 445. No wars or operating charter rooms appeared in 24 days. See [the conditional trials](Crises.md) for additional triggers and [the longer runs](#longer-campaigns) for active institutions.

Across the roster, 264 governments missed payroll at least once, compared with 532 previously. Missed-pay days fell from 3,556 to 642. The 300 Ages 1–5 starts accounted for 186 of the 642, down from 3,011, with 37 finishing below one gold instead of 179. In Age 6 the number of missed payments fell to zero. There were still 197 governments affected across Ages 7–16. No surveyed nation fell below 98% meal coverage.

### 0.16.6 ordinary starting funds by Age

| Starting Age | Governments | Acted | Missed pay | ≥6 shortfall days | Mean shortfall days | Ended below 1 gold | Saw crisis | Honoured |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 60 | 59 | 0 | 0 | 0 | 0 | 7 | 12 |
| 2 | 60 | 60 | 19 | 0 | 0.8 | 11 | 8 | 16 |
| 3 | 60 | 59 | 22 | 0 | 1.03 | 12 | 10 | 20 |
| 4 | 60 | 60 | 19 | 3 | 0.92 | 10 | 14 | 12 |
| 5 | 60 | 59 | 7 | 0 | 0.35 | 4 | 5 | 14 |
| 6 | 60 | 59 | 0 | 0 | 0 | 0 | 7 | 24 |
| 7 | 45 | 45 | 30 | 0 | 1.53 | 0 | 6 | 21 |
| 8 | 40 | 40 | 17 | 1 | 0.9 | 0 | 1 | 14 |
| 9 | 40 | 40 | 17 | 1 | 1.2 | 0 | 3 | 20 |
| 10 | 40 | 40 | 19 | 1 | 1.13 | 0 | 5 | 16 |
| 11 | 40 | 39 | 24 | 0 | 1.48 | 0 | 2 | 18 |
| 12 | 40 | 40 | 21 | 0 | 1.43 | 0 | 5 | 19 |
| 13 | 40 | 40 | 22 | 2 | 1.13 | 0 | 3 | 12 |
| 14 | 40 | 39 | 15 | 0 | 0.95 | 0 | 4 | 18 |
| 15 | 40 | 40 | 17 | 0 | 0.75 | 0 | 2 | 17 |
| 16 | 40 | 40 | 15 | 1 | 0.72 | 0 | 1 | 17 |

Three Age 4 countries account for all six-day or longer shortfalls in the first six Ages. Use `--seat-recovery` to repeat seeds 16604 and 16620 with the same 20 countries and four traits each, then continue past the opening year. It checks replay of 101 Council of Clans, 416 Comedy Club and 570 Garden City on day 24 before reporting further results. Stock floor observations use the end of the day, after any intervening expenditure.

[Ninety-six days of follow-up](Payroll.md#recovery-after-the-first-year) recorded the final shortfall in those three countries on days 26, 31 and 38. The `Recovery` columns are government, seed, elapsed days, cumulative shortfall days, last missed payday, shortfall days ending at both material floors, unpaid gold, short-meal days, first staffed market, days with sales, current Age, treasury and population.

### Twelve years with four governments

The world reached 627 residents by day 288 with 43 treaties and no wars. In order 001, 121, 381, 736 the final Ages were 10, 9, 8, 10. The governments took 15, 17, 286 and 22 actions and spent 102, 100, 82 and 103 days in active institutional service. The difference in actions warrants a review of repeatable choices in mature governments. The club earned its charter victory and recorded 82 wins, 19 losses, 18 titles, 18 international wins, 25 completed sponsor commitments, three markets and 18 traders. One City also earned a charter victory. Gold and first market dates for both seeds are in [Payroll](Payroll.md).

The runner retained the harness and annual checkpoint when measuring the managed heap after full collections. This is a process-wide observation including the test's own state. Measurements in years 1, 8 and 12 were 24,984,488, 30,929,280 and 35,120,552 bytes with 62, 401 and 627 residents. The uncollected sample peaked at 73,183,568 bytes. The save grew from 577,171 to 4,415,880 UTF-8 bytes. Production play never triggers these forced test collections.

### Simulation verification record

The 91 commands passed across two Release builds. The initial run verified 859 input files and passed 89 of 90 commands. The first Grand Duchy occupation fixture supplied a controlling nation without the three required occupation days. The corrected fixture checks both an unoccupied two-day siege and the takeover on the third day. The second run verified 860 inputs, passed the complete `--seat-royal` command and the new `--seat-recovery` follow-up. Between runs the only changes were the ducal test, the new recovery test and the command dispatcher. The simulation and data file hashes matched.

### Founding and opening checks

The founding matrix recorded 765 governments across 663 generated worlds and 32 ceremony titles. All 12,240 Age and government combinations took an opening decision with starting resources and reloaded. These are individual founding trials. The government validator checked 6,120 exclusive signatures, 36,775 combinations and 21,420 signature pairs. The separate survey with 120 opening gold recorded 3,854 decisions in twelve days, 601 repeat governments, 424 successions and 63 crisis observations. The four quiet governments were 011, 031, 070 and 445. The 96-day follow-up produced 123 decisions, 16 later terms and 194 residents.

### Two courts across 84 years

The 0.16.6 run with the Crown and Feudal Empire ended on day 2,016. Both reached Age 16. The Crown reached its sixth term and earned a dynastic victory under Bram Reed on day 2,013. The Feudal Empire reached its fifth term and secured a charter victory. The courts logged 54 and 116 decisions, 1,821 and 1,818 active project days and 208 treaties in total. No war was declared. The world observed 1,642 individual citizens and ended with 1,041 living residents. At most 40 account keys and 80 minutes were observed per government. All 84 annual checkpoints passed.

A parallel constitutional branch on day 217 retained the ruler, a consort, an heir, eight ministers and three laws. The main run continued under the original charter. A certified term ended on day 1,638 without a recorded descendant succeeding. The dynastic counter restarted. The eventual award required a new line.

| Year | Residents | Managed bytes after collection |
| ---: | ---: | ---: |
| 1 | 29 | 24,041,928 |
| 8 | 196 | 26,698,376 |
| 16 | 450 | 30,582,272 |
| 24 | 683 | 34,130,352 |
| 32 | 871 | 36,654,488 |
| 40 | 958 | 38,665,888 |
| 48 | 1,027 | 40,028,440 |
| 56 | 1,044 | 40,832,992 |
| 64 | 1,049 | 42,047,608 |
| 72 | 1,051 | 44,528,208 |
| 80 | 1,029 | 46,776,816 |

The sample before forced collection peaked at 160,251,152 managed bytes. The UTF-8 checkpoint grew from 271,559 to 9,305,020 bytes. Years 48 and 80 had almost the same population. The test process retained an extra 6.44 MiB at year 80. This includes legitimate additions to diplomatic history, departed citizens, the test's ancestry dictionary and its checkpoint strings. Measure the individual collections in a fixed-size world before drawing a conclusion about leaks or a memory bound.

### 0.16.6 Windows preview

The Windows x64 export matched 871 source and data inputs. The first export found a compile error in the new trait navigation handler. Moving the handler below the two button declarations fixed it. The rebuilt export produced no compiler diagnostics or runtime warnings. SHA-256 of the installed `Sovereign.dll` is `9DD285963B050958568736CC134ADCF7839777838B6B044A37CBB9997C29EDB1`. The package measures 199,216,883 bytes. The stable launcher and existing development folders are separate. [Play 0.16.6](../../Play%20SOVEREIGN%200.16.6%20Dev.cmd) uses the new profile.

Godot ran the exported executable in headless mode with a dummy audio driver and a fresh profile. It walked all 422 pages of the unrestricted trait browser, checked identity, names, tooltip IDs and focus settings for 6,328 entries, and sampled exact-number searches. It verified 765 decision previews, 103 presets, comparison, favourites, founder setup and four selected traits. It constructed 61 emblems and medal variants and checked 16 government sections at seven logical canvas sizes.

The [institution preview](InstitutionArt.md) checks resolved 765 plans covering 39 silhouettes and 186 combinations of host and roof. The sampled Timeless dedicated designs reached 1,374 triangles at close detail and 204 at distance. The layer accepted an extra country beyond the founding limit. The smoke test also exercised service and ownership states, view controls, 34 strategy guides, the new decision filters and the Treasury, payroll reminder and court registers. It compared save state around read-only checks.

Existing checks passed for task approval, leadership history, vassals, competition, restaurant, naval, coalition and embassy controls, alert routing, viewport input, formation assignment, checkpoint import and demolition. The headless run verifies controls and state changes. It cannot establish contrast, visual overlap in a displayed scene, actual speaker output, monitor timing or physical input response. See [performance measurements](Performance.md).

The build and validation process cleared 572,654,221 bytes (546.13 MiB) of disposable inputs, assemblies, isolated profiles, export work and logs in total. This is cumulative across repeated runs. The two replay tools also removed their own reports and profiles. The installed package, supplied checkpoints, previous builds and user campaigns were retained.

## 0.16.5 campaign results

The Release snapshot matched 850 input files. The 765 transfers, 765 ordinary-budget trials in mixed worlds and 12,240 starting-Age action and reload pairs have separate purposes. The controlled transfer test used 500 gold, supplied wood and stone, one signature and approval of 88. It completed 382 institutions before transfer and resumed 383 construction orders after loading. Three transitions recorded heirs. Every tested opening could transfer. Outstanding debts and approval failures have separate controlled checks.

During the ordinary [campaign year](CampaignAudit.csv), 759 governments acted. The survey recorded 6,041 actions, 628 governments with multiple actions, 617 that ended in a later term and 272 with an honour. Of 84 governments with an observed crisis, 50 subsequently had a day with no board crisis. The observation does not establish permanent recovery. The six quiet boards were 011, 070, 183, 234, 237 and 445. The targeted [crisis trials](Crises.md) also cover 031 from the shorter campaign.

Pay shortfalls include both wages and upkeep. There were 532 governments with a shortfall on one or more days, including all 300 starting at Ages 1–5. Of those 300, 179 finished with less than one gold. The survey detected no day below 98% meal coverage. No national institution was in active service by day 24. The AI checks for a surplus before starting conversion. The longer trials reached working institutions. No war was declared in the sample. The trials with a forced declaration use the existing legal requirements.

### Ordinary starting funds by Age

Each line summarises the 24-day [campaign audit](CampaignAudit.csv). A shortfall day means at least one person or service missed some pay. The mean includes all governments in that row. Six shortfall days may be non-consecutive. Crisis counts refer to the national institution warning, which is distinct from payroll. Honours count governments earning at least one.

| Starting Age | Governments | Acted | Missed pay | ≥6 shortfall days | Mean shortfall days | Ended below 1 gold | Saw crisis | Honoured |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 60 | 59 | 60 | 60 | 10.58 | 44 | 7 | 12 |
| 2 | 60 | 60 | 60 | 60 | 10.75 | 43 | 8 | 16 |
| 3 | 60 | 59 | 60 | 60 | 11.15 | 51 | 10 | 20 |
| 4 | 60 | 60 | 60 | 60 | 11.88 | 33 | 14 | 12 |
| 5 | 60 | 59 | 60 | 26 | 5.82 | 8 | 6 | 14 |
| 6 | 60 | 59 | 35 | 2 | 1.48 | 0 | 7 | 26 |
| 7 | 45 | 45 | 30 | 0 | 1.53 | 0 | 6 | 21 |
| 8 | 40 | 40 | 17 | 1 | 0.9 | 0 | 1 | 14 |
| 9 | 40 | 40 | 17 | 1 | 1.2 | 0 | 3 | 20 |
| 10 | 40 | 40 | 19 | 1 | 1.12 | 0 | 5 | 16 |
| 11 | 40 | 39 | 24 | 0 | 1.48 | 0 | 2 | 18 |
| 12 | 40 | 40 | 21 | 0 | 1.43 | 0 | 5 | 19 |
| 13 | 40 | 40 | 22 | 2 | 1.12 | 0 | 3 | 12 |
| 14 | 40 | 39 | 15 | 0 | 0.95 | 0 | 4 | 18 |
| 15 | 40 | 40 | 17 | 0 | 0.75 | 0 | 2 | 17 |
| 16 | 40 | 40 | 15 | 1 | 0.72 | 0 | 1 | 17 |

All 240 starts in Ages 1–4 missed payments on six or more days. This fell to 26 of 60 at Age 5, then two of 60 at Age 6. The Age 5 route to marketplaces is a candidate for further testing. These are different governments, traits, seeds and neighbours in each row. A controlled comparison should repeat the same governments and seeds on both sides of this transition. This survey cannot attribute the difference to a specific Age technology.

### Longer and funded comparisons

The separate, 120-gold twelve-day sample recorded 3,853 decisions, 601 repeat actors, 424 governments reaching a new term and 63 crisis observations. Its four-year follow-up recorded 123 decisions, 16 changes of term and 194 residents. Neither the sample nor its follow-up uses the same configuration as the one-year audit.

| Trial and charter | Age | Decisions | Term | Project days | Citizens | Gold | Victories |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 12 years · 001 | 5 | 5 | 1 | 0 | 142 | 1.75 | None |
| 12 years · 121 | 8 | 31 | 1 | 69 | 156 | 2,686.76 | None |
| 12 years · 381 | 5 | 286 | 37 | 13 | 138 | 2,409.50 | Charter |
| 12 years · 736 | 7 | 22 | 42 | 35 | 151 | 2,673.25 | Charter |
| 64 years · 001 | 16 | 38 | 5 | 1,310 | 616 | 131.96 | Dynastic |
| 64 years · 121 | 16 | 67 | 3 | 1,293 | 336 | 956.50 | None |

In the two-court run, the first heir was outside the recorded line. The next dynasty qualified on day 1,191 and remained recognised at the next transfer. The unmodified campaign continued after the award. A separate day 217 fork adopted a parliamentary charter with ruler 5, consort 2, heir 184, one statute and eight cabinet members on record. The ordinary campaign and fork shared the same checkpoint up to the choice. The 64 annual reloads observed 979 different people. The maximum counts per government were 33 account keys and 80 minutes.

The twelve-year annual checkpoint sizes grew from 573,091 to 3,711,316 UTF-8 bytes. The two-court run grew from 271,642 to 6,547,011. The largest managed heap samples before annual reloads were 72,703,000 and 138,178,384 bytes respectively. These are samples of the console process with live test objects, including the save string, without forcing a collection. They cannot measure retained game memory or establish the absence of a leak. No checkpoint files were written by either campaign.

## 0.16.5 release checks

All **83 simulation commands** passed in one isolated Release run. The compiler reported zero errors and warnings. All 850 source, project and data files matched before and after the run. The matrix executed 12,240 immediate actions with unmodified founding resources. The coverage check identified 34 governments with shared action labels. The broader one-year test is described above. See [performance](Performance.md) for the separate Windows results.

Godot 4.4.1 .NET exported Windows x64 with 853 matching inputs. The first export found two UI binding mistakes and a declaration order issue. After correction the exported application reported version 0.16.5, no compiler warnings or errors, and a clean headless smoke run. The installed assembly SHA-256 is `44D44024B998210940F1AD23BB5B8C9BCE9EF5D538B16AEA45F636557C721711`. The separate launcher uses a private profile. The standard game and previous development previews were preserved.

The installed version was checked against the staged assembly. Its interface test exercised 765 decision previews, 103 presets, 61 government emblems and medals, all five tabs on each of the restaurant and pirate desks, invitation and recall, an incoming alert and acceptance fee, the public career tab, ceremony presentation, research proposals, coalition and constitutional history, charter search, the treasury warning and the eleven-measure opinion chart. The chart and payroll cases use controlled entries and restore the previous state. The test also ran demolition, viewport input, large formation and save recovery checks.

For keyboard layout, the headless test sized the overlay canvas to 1,280 × 720, 1,366 × 768, 1,600 × 900, 1,920 × 1,080, 2,560 × 1,440, 3,440 × 1,440 and a compact 1,100 × 660. It checked the focus mode of all 16 sections, moved focus to the last and first items and verified the dashboard and final button bounds. This cannot certify the visual result, legibility, every control in the right pane, operating-system DPI behaviour, controller operation or display frame times.

## 0.16.4 simulation checks

The two new commands passed separately on the extended Release runner. Its 828 inputs included the extra test source and the command registration. No game logic changed between these runs.

| Run and government | Final Age | Decisions | Highest term | Active project days | Population | Treasury | Earned optional victory |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 12 years · 001 | 7 | 58 | 1 | 48 | 154 | 2,090.99 | None |
| 12 years · 121 | 8 | 59 | 1 | 57 | 158 | 2,775.23 | None |
| 12 years · 381 | 4 | 122 | 37 | 0 | 145 | 2.00 | None |
| 12 years · 736 | 7 | 23 | 42 | 50 | 157 | 2,418.17 | Charter |
| 64 years · 001 | 16 | 1,314 | 4 | 1,286 | 590 | 12,223.63 | None |
| 64 years · 121 | 16 | 81 | 4 | 1,268 | 426 | 2,230.92 | Charter |

The longer trial made 64 annual reloads over 1,536 days. It observed 1,050 unique citizens and finished with 1,016 living residents. At most 24 account keys and 80 minutes were retained per government in that sample. The 12-year trial reached 46 account keys and 80 minutes. Both worlds ended with treaty records and no recorded wars. In 121, routine musters count as service, independently of decisions. In 001, peers and estate dues remain repeatable decisions. A tally of 1,314 actions does not establish their variety. The balance review must also explain why the funded esports trial and the world campaign finished so differently.

The 76 existing commands passed in one isolated Release run. All 827 input files matched the workspace before and after the run. The coverage CSV confirms 765 starting actions, three subsequent reviews, task persistence, decision alerts, unique titles, eight exclusive traits per government and an associated national project. 34 rows are flagged for overlapping action labels. The independent matrix executed and reloaded 12,240 actions at the available founding budgets. The simulations identified 6,328 selectable traits, 300 synergies, 21,420 pairs of native signatures and 36,775 tested combinations.

In the 39 mixed AI worlds, 761 governments acted and 601 acted repeatedly. The survey counted 3,858 decisions, 424 changes of term and 62 observations of crisis. The four-year sample reached 194 residents, 188 decisions, 15 changes of term and an 80-entry ledger. The new building checks cover manual permission, reserves, a change of ruler, final-day approval, material loss, cancellation and release of automatically assigned builders.

The three [club managers](Sports.md) earned one charter victory each over 120 controlled decision reviews with a save and load at the midpoint. Football recorded 12 league titles, one cup and two graduates. It lost the combined starter and fan condition by day 120 and retained its earlier award. Bouldering reached V6, 29 flashes and three cups. Esports recorded seven national titles, five international wins and eight successful sponsorships. The fee, staffing and treaty setup is in `Tests/SeatManagers.cs`. The other [charter victories](CharterVictories.md) have targeted eligibility tests and prepared thresholds. Full world campaigns may give different outcomes.

### Windows export and interface

The isolated 0.16.4 Windows x64 export matched all 833 checked source and data files before and after export. The Godot 4.4.1 .NET export and headless smoke test completed with no logged warnings or errors. The installed development assembly has SHA-256 `63D43CA07E3B74F1BC57C3AAECB34D04B0C4254553D59D05513A3B4F2BA79ABD`. The launcher assigns its own development profile. The ordinary launcher and prior packages keep their original targets.

The smoke test checked the catalogue examples, all 35 category filters, victory filter and eligibility previews, 61 distinct rasterized devices and matching medal variants, the vassal register, muster preview, victory panel and club navigation. It opened all tabs in the three competition desks and compared the save before and after browsing. It scheduled, approved, withdrew and cancelled a conversion, followed the building and task alerts, resolved an urgent petition and checked five non-overlapping alert controls. The existing examination, government, construction, demolition, formation, input, sound level, checkpoint and embassy checks also ran. These are headless control and state tests. The regular Windows benchmark received only a `-WhatIf` preview while the play session was protected.

## Verified 0.16.3 snapshot

All 76 commands passed across the isolated Release run and a targeted rerun. The full run passed 75. An exact equality check on the sum of floating-point household balances failed in 082. Both before and after a reload, the observed increase was 2.0000001192092896. The corrected collective test verifies a four-gold debit, two distinct households gaining exactly one gold each, a single equipment level and zero unallocated revenue. Its aggregate check allows a difference below 0.00001. The game code stayed unchanged for this rerun. The 20 paired continuations and 100 delegated openings passed. Its 734 test, project, source and data files matched the workspace. The Windows x64 export matched 764 inputs. The final C# builds and runtime logs were clean. A prior export left the old DLL in place after a compilation error. That smoke run was discarded. The final DLL has SHA-256 `14DC0B980E61D735CD80B50C5C1E17E72A1BB1E46AEF49068C1B400936319036`.

The 765-row report confirms one offer, an unapproved task across reload, manual completion, removal of the task and three political reviews per identity. Its funded opening uses 500 treasury gold. The independent starting-Age matrix uses the scenario's own founding resources. All 12,240 combinations had boards and an immediately eligible choice. Each action ran successfully and survived a reload. This does not test continuous progression through all sixteen Ages in one campaign.

The [pre-fix report](StartingConditions.csv) records the original 147 blocked starts. Thirteen had a decision within four more days. In later Ages an optional teaching job could make the capital Town Hall unavailable for government business. The current rules let a serving ruler host civic business in an otherwise open capital. The project test checks Ages 4, 9, 12 and 16, actual material payments, the empty teaching slot and the effect of pausing or requiring a worker. The matrix prints a diagnostic row for each blocked start if the issue recurs.

The three optional royal goals passed with prepared reigns and succession conditions. The AI survey recorded 3,683 actions in 39 worlds. Sixteen governments had no action, as listed above. The 96-day campaign had 126 decisions and 15 term changes. Stable results in these scenarios cannot establish a natural win rate.

The headless Windows test expanded the Age timeline, opened the dynastic tracker, traversed four family tabs, checked the researched Stone tools construction bonus, used the keyboard shortcut and tested queue approvals and cancellation. It checked five non-overlapping alert controls in the test layout, opened a petition and institution project, compared save contents before and after navigation and confirmed the resolved petition cleared. Other controls, viewport input, combat, demolition, save recovery and diplomacy still passed. Headless geometry checks leave rendered clipping and physical input latency open.

## Verified 0.16.2 snapshot

The 69 commands from the previous preview passed in Release with zero build warnings or errors. The isolated test copy matched 699 source, project and data files. The catalogue checked 36,775 combinations, 21,420 native signature pairs and 765 founding identities. All 765 institutions exercised a decision, duplicate prevention, reload and three reviews. All 12,240 independent Age starts retained a decision board and an achievement. The event fixture tested 1,000 responses with supplied conditions. The project fixture checked 765 conversion plans and representative construction, cancellation, payment, damage, charter change and replay cases.

The automated headless smoke tested the Windows export. It exercised all 35 category filters, checked 765 government preview bindings and selected 15 of those entries through the browser, plus the character and new-opening filters. It also exercised the portrait and story editor, leadership, the examination desk with 25 subjects, appointment, political preferences, navigation, comparison, favourites, signatures, presets, campaign saves, diplomacy, command groups, formation feedback and demolition. The preview sits beside the earlier builds. Testing did not interact with a running player session. Visual clipping, GPU frame pacing, physical input latency, full long campaigns per charter and final balancing need separate verification.

[Compatibility notes](Compatibility.md) explain the preview library and transition behaviour. [Performance results](Performance.md) document outstanding issues.
