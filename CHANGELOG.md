# Changelog

## 0.18.20 · Deliveries to production buildings

* Automatic deliveries follow the current production line. Factories accept at most five batches of ingredients. A lower player maximum takes precedence. Changing a recipe updates the limits.
* With Local inventories, **Redistribute stock** requests two batches of inputs. Idle or dedicated haulers can take output and excess to another store while preserving the working supply.
* The Storage panel shows automatic limits and disables unrelated inputs. Granaries, farmhouses, forges, airfields and spaceports also filter deliveries by use.
* Existing stock, explicit freight routes and save format 31 are preserved. Workers can redirect an old shipment or deliver a partial load and carry the remainder elsewhere.

## 0.18.19 · Worker spacing

* Workers can pass one another in tighter spaces. Their minimum centre-to-centre distance falls from 45 cm to 32 cm. A worker and a soldier need 38.5 cm.
* Barracks use the same spacing when checking whether someone can step aside. Soldiers in formation, mounted units, buildings, walls and selection targets keep their previous sizes.
* Existing saves use the new spacing automatically. Save format 31 is unchanged.

## 0.18.18 · Military uniforms

* Infantry, archers, scouts, flag bearers, militia, spearmen, slingers and clubmen have distinct coats, headgear and map silhouettes.
* All 16 ages change tailoring and armour finishes. Government traditions shape collars, shoulders, hems and trim. Each government has its own stud pattern on the back panel.
* Formations use lightweight models at distance. Mounted troops, special weapons, standards, officers and siege crews keep their equipment and animations.
* Existing armies change appearance when you load a campaign. The save format stays at 31.

## 0.18.17 · Storage priorities

* Select a completed store and open **Storage** to set Critical, High, Normal, Low or Disabled and choose which resources it accepts. Automatic workers can change destination on the way back from a harvest.
* With **Local inventories**, set a minimum and maximum for each resource. A partial delivery leaves the remainder with its carrier.
* Enable **Redistribute stock** to refill shortages and move surplus. Use idle workers or dedicate up to eight haulers per store. Stock rules, posts and trips persist when you save.
* Existing stores start at Normal, accept compatible goods and leave redistribution off.
* Idle automatic workers and dedicated haulers step away from a wall under construction so they can reach their next pickup.

## 0.18.16 · Forest lo-fi

* Nine new pieces bring 22 minutes and 41 seconds of soft piano, bells and quiet beats to the title screen and campaigns. Forest lo-fi is the default for new and existing players.
* Open **Menu → Sound mix → Playlist** to choose **Forest lo-fi**, **Original score** or **All tracks**. Tick individual songs to mix the two sets, or leave just one enabled to repeat it. Choose **Save playlist** to keep your selection.
* Music volume carries over from previous versions. If you deselect the current track, the next enabled piece fades in.

## 0.18.15 · Window lights and campaign music

* Night lights follow the window panes and lanterns on each model. The round Town Hall has framed windows set into its curved wall. Buildings without windows no longer show floating panes.
* Eight new instrumental tracks bring the campaign score to nine pieces and 21 minutes of music. The game shuffles the playlist, favours music that suits the time of day and crossfades between tracks.
* Open **Menu → Sound mix** to see the title and choose **Next track**. Skipping while muted keeps the music paused.

## 0.18.14 · Nation preset traits

* All 103 built-in nations now fill four trait slots. The three founders gain a government signature pair. Each of the other 100 keeps its two signatures and gains two shared traditions with an active synergy.
* Existing campaigns, remembered lineups and personal designs keep their chosen traits. Select a built-in nation under **Saved nations** and click **Use** to load its new combination.

## 0.18.13 · Forests and terrain

* Seeded hills form paired peaks and lower passes. New maps have irregular lakes, more woodland and impassable slopes at a grade of 0.78 or steeper. Existing campaigns keep their previous terrain and walking limits.
* A tree supplies four loads of wood. Manual gatherers and Lumber Camps draw from the same trees. Clearing a building or railway footprint also removes trees.
* Build a **Tree Farm** from **Construction → Economy**. Assign up to two foresters and right-click to move their planting area. Saplings mature in three days.
* The map, scouting cover and mounted movement respond to clearing and regrowth. Campaigns remember cut trees, saplings and planting areas.

## 0.18.12 · Flags, worker rallies and scout supplies

* Choose a **Flag background** in the nation designer for transparent and translucent parts of imported images. The original image stays editable.
* Set a **Free worker rally point** from a Town Hall, Meeting House, Civic Office or Elders’ Circle. Idle workers gather there and stay available for jobs and Auto work.
* Select land scouts near a friendly food store to open **Scout packs**. Fill to 15, 30 or 60 standard days. Ordinary recruitment and automatic refills keep their regular limits.
* Save format 31 is unchanged.

## 0.18.11 · Campaign setup and construction shortcuts

* **New campaign** remembers your last seed, map, world rules, progression, food settings and nations, including custom flags. Use **Defaults** for a fresh start or **Last setup** to undo edits. Uncheck **Remember setup** to play once without updating it.
* **Shuffle rivals** replaces opponents while keeping the first nation and world settings.
* Right-click a construction design to pin or unpin it. The **Pinned** tab and the construction catalogue share the same favourites in each campaign.
* Choose **Queue → Waiting only** to see which sites, upgrades and routes have no builders. Connected roads and walls count as grouped projects.
* Save format 31 is unchanged.

## 0.18.10 · Campaign interface and construction

* Click a resource to inspect its stock. **All items** now includes category tabs, quantities, search, sorting and an in-stock filter. Food still opens agriculture in campaigns with detailed food.
* Review housing, food and military upkeep in the national overview. The new top bar, alerts, selection bars and collapsible Build and dispatch panels keep more of the map visible.
* Read material costs, shortages and unlock requirements as you choose a design. Filter the construction catalogue by pinned or unlocked designs.
* Double-click a foundation to select only unfinished sites in view. Set priorities, assign crews or review a batch cancellation. Use **Ctrl+B** for a nationwide selection.
* Builders can follow connected wall projects and replace a friendly wall section with a watchtower. New building placements check road clearance and show where a road fits.
* Updated the title screen, pause menu, nation designer and campaign panels. Save format 31 and the shared nation library carry over.

## 0.18.9 · Building upgrades

* Select matching buildings and click **Upgrade all** in the inspector or Batch panel to order one level at each eligible site. Hover for the maximum cost.
* The game checks sites in building number order and only charges for accepted upgrades. When placing the order in the Batch panel, you can filter the selection to just the skipped buildings.
* Auto work now assigns free builders to upgrades, including houses. It respects manual orders, crew locks, automation pauses and worker reserves.
* Existing campaigns and shared nation designs carry over. Save format 31 is unchanged.

## 0.18.8 · Buildings and terrain

* Tiles overlap along the roofline, thatch shows bands of reeds and windows catch the sky. Timber braces frame the gables. Scaffolds have plank walkways and ladders during construction and repairs.
* Worn ground around town buildings reveals irregular paving. Grass varies across hillsides, rock breaks through on steeper slopes and wet sand meets pebbles along the shore.
* The renderer reuses scaffold meshes and stone textures. Dirt roads carry wheel marks in the road surface itself. The loading screen now also prepares the wide view when the game switches detail with distance.
* Graphics settings, simulation rules and save format 31 are unchanged.

## 0.18.7 · Map loading and battle frame pacing

* On High and Ultra, the game draws close and distant views under different lighting while the map loads. This reduces stalls on the first zoom and when lights come on at dusk.
* In large battles, the game can take an autosave preview just before dawn and copy the campaign data in parallel at dawn. The save still records the exact day change.
* The citizen and soldier models, shadows, effects and detail settings remain the same. Save format 31 is unchanged.

## 0.18.6 · Citizens and soldiers

* Citizens have more natural proportions, shaped faces, hair, hands and boots. Cloth gathers at the waist and follows the shape of the shoulders and arms.
* Workers wear creased caps, broad straw hats, fitted aprons and leather bags. Axes have flared edges, picks taper to a point and sickles curve around the grain.
* Soldiers wear lined hoods, crested helmets and overlapping shoulder plates. Look for a curved rim and raised boss on the shield.
* Distant ranks use the same geometry budget as before. As soldiers move, the light follows their stride, aim and weapon swings. Set **Performance → Citizen detail** to **High** or **Ultra** for the closest view.

## 0.18.5 · Lighting and materials

* On **High** and **Ultra**, soft contact shadows ground buildings and people, cloud shadows drift across the landscape, and nearby lanterns and occupied windows light the street after dark.
* Look closely for individual bricks and timber grain, weathered tiles, ivy, shutters, braced crates and barrels. Wheat bends in the wind with distinct stems, leaves and ears. Armour and blades pick up highlights.
* Pebbles and ruts catch the light on paths, wet sand darkens by the surf and waves break in the shallows. Water reflects nearby ships and scenery while they are in view.
* The game prepares close-up tree and character models, armour, cloth and shadow materials during map loading to reduce delays the first time you zoom in.

## 0.18.4 · Sound and scenery

* **Still Harbour** is a two-minute, ten-second campaign loop with felt piano, nylon-string guitar and a soft brushed beat. The existing music controls work on the title screen and in play.
* Zoom in on **High** or **Ultra** to see curved roof tiles, dressed stone, folded awnings, orchard fruit, layered tree branches and finer clothing and armour. Towns and units use simpler models at a distance. Ultra adds 4× multisample anti-aliasing.
* During map loading the game prepares nearby building models and the grass shader to reduce pauses when you first zoom in.
* Water ripples catch the light along the shore. Ships have smoother hulls, planked decks and finer rigging. The ground has more relief, bent grass and flowers.

## 0.18.3 · Indoor workplaces and age research

* Workers enter enclosed workplaces when their shifts begin. A lantern swings beside the entrance until the last worker leaves. Select a building to see how many people are inside.
* In the Ages research tree, select a reached age and press **Research all technology**. The plan keeps your existing orders, adds eligible discoveries and includes any missing earlier prerequisites. Normal research time, staffing and costs still apply.

## 0.18.2 · The Seat of Power performance patch

* The Windows executable defaults to a 60 FPS cap with VSync off. Existing frame limit preferences take precedence. See [display settings](Docs/SeatOfPower/Playing.md#display-settings) to enable VSync. [Performance measurements](Docs/SeatOfPower/Performance.md) cover 4× campaigns and battles with 5,000 soldiers.
* A large battle now checks estates once per group of casualties. The game can pause between batches without changing inheritance or the order of death notices.
* Pointer movement can show on the first frame after a stall. At 4×, the clock can hold one second of pending work while keeping the same limit on each frame.
* Large maps reclaim the temporary rehearsal world while loading. A resumed day change leaves more time to draw formations.
* Switching from player to spectator clears the previous command buttons and portrait references.
* Road checks, promotions and staffing create fewer temporary objects during movement, battles and daily updates. Large campaigns can copy government records alongside citizens when saving.
* At 4× the game adjusts how much simulation work it starts before drawing, using the time the last frames took to render. It keeps the catch-up budget when two or more ticks are due.
* Unit portraits stay in place as the selection shrinks during a battle. Clicking a reused portrait selects the soldiers currently shown.
* At 4×, more of a long update can run while the last complete map is drawing. The main thread still resolves strikes, publishes the result and applies queued orders in sequence.
* Movement reuses verified open ground for the end of a step. Scouting uses one map for terrain and unit visibility, with separate rules for seeing the land and detecting hidden soldiers.
* Large games prepare house meshes, construction and combat effects, selection graphics and roster icons when the map opens. At 4× the HUD can refresh on a cheaper frame between battle updates.
* The selection overlay and unit picking reuse the camera projection within each pass. New clicks and clock changes can show feedback at the next short pause in an update.
* Large campaigns allow background garbage collection during play and restore the previous setting when leaving the map.

## 0.18.1 · The Seat of Power patch

* Computer governments in Ages 1–6 can sell surplus food from shared stores to cover a civilian payroll gap. Later governments can temporarily adjust withholding within their tax limit. Player treasuries keep their existing settings.
* When the usual deliveries leave a house short, available commuters can carry a parcel or hand it to a second walker. Both routes need to be open. The game charges the pantry once and reserves both carriers.
* Daily reviews reuse citizen lists, building records and routes. The game checks for input between smaller batches of farms, herds and wildlife.
* At dawn, food deliveries, military resupply, construction planning and the historical atlas can pause between jobs. The AI checks research eligibility once per building design. Reassigning a building refreshes its owner for daily accounts.
* Large formations share terrain calculations and officer lookups. When a tick takes several frames, rank animations can continue up to the last confirmed position.
* The speed keys now respond during a long update, just like pause. Formation shortcuts and queued orders keep their priority.
* A fresh pointer movement can reach the screen before a new day starts. When the clock is catching up, an accepted input gets a frame after one tick while the game keeps track of the time still owed.
* While a large town or army waits for a tick to finish, the game can continue daily and movement jobs as the previous frame draws. Orders and saves still use a complete tick.
* The minimap draws each soldier and its outline together. The road view skips buildings hidden by fog. A large battle reserves more time for drawing fresh poses at 60 Hz.
* At 4×, a pointer movement can reach the screen while two ticks are due. The next movement allows catch-up to continue. Large battles can use the rest of a short frame to catch up when no order or input is waiting.
* At accelerated speeds the game can prepare a save thumbnail before dawn. A large campaign can copy its households and buildings while the renderer captures the image. The saved world still belongs to one completed tick.
* Armies can reuse terrain checks across nearby route samples on open ground. The game still checks barriers and destinations. Formation reviews and civilian jobs can use the time while the last completed scene draws.
* Sound and notice checks now use the current observer before asking the main thread to play audio or update the log. Hidden activity in other nations can continue without waiting for the frame to finish.
* The renderer shares vertices on distant soldiers and leaves more time for drawing an army at 4×. A routine HUD refresh can briefly wait for a new order to reach the screen.
* [Play 0.18.1](Play%20SOVEREIGN%200.18.1.cmd) with the regular campaign library and save format 31. The [development launcher](Play%20SOVEREIGN%200.18.1%20Dev.cmd) keeps its separate profile. See [Open a checkpoint](Docs/SeatOfPower/Playing.md#open-a-checkpoint) to bring a copy of a preview campaign into the release.

**Known performance limits** · In the [Windows tests](Docs/SeatOfPower/Performance.md#live-windows-results), 4× campaigns and battles kept pace without discarding time. Two campaign inputs took just over 200 ms. In the 1× battle, the second frame took 137 ms and the 95th percentile for input rose from 25.4 to 28.4 ms compared with preview G.

## 0.18.0 · The Seat of Power

* Choose from 765 governments in 35 categories, with eight signature traits per government, four trait slots, 300 synergies and 40 optional personal challenges.
* Manage elections, succession, cabinets, coalitions, public hearings, petitions and legislative promises. Review institutional decisions, compare costs and see which requirements block your next action.
* Track payroll and missed meals, plan marketplaces and request local food deliveries. Top-left alerts link to outstanding decisions and emergencies.
* This release includes The Art of War, battlefield commands, demolition and the 0.15.x performance work. The normal Windows launcher now opens 0.18.0.
* Save format 31 supports older campaigns. Keep a backup before upgrading. See the [player guide](Docs/SeatOfPower/Playing.md) for preview checkpoints and shared nation designs.
* [Known limitations](Docs/SeatOfPower/Progress.md) include early payroll shortfalls in some worlds, local food access, decisions that depend on map layout, and delayed inputs during large day changes. [Windows timing results](Docs/SeatOfPower/Performance.md) cover the final preview.

## 0.17.23 · The Seat of Power preview

* Added **Why blocked?** to the decision list. It groups choices by the unmet requirement, including choices hidden by filters.
* Eligible computer-controlled coastal governments can plan their first civilian vessel on connected coasts. Priority care now requires a volunteer on the client's shore.
* Returning residents can collect a parcel for their own household if the usual delivery routes fall short. The two long economy tests had no missed wages. Two days of low meal coverage remain.
* Added [decision evidence for the 100 outstanding governments](Docs/SeatOfPower/DecisionCoverage01723.csv), including [the action ledger](Docs/SeatOfPower/DecisionEffects01723.csv). The [testing guide](Docs/SeatOfPower/Testing.md) distinguishes prepared scenarios from ordinary campaign starts.
* Revised how the game presents a long day change and how a large formation recovers after a slow draw. See [Windows timings and limits](Docs/SeatOfPower/Performance.md).

## 0.17.22 · The Seat of Power preview

* Added optional payday collections to Treasury, with household receipts, protected savings and an account that survives reload. The AI uses this after ordinary funding. Players must switch it on.
* A peaceful Warrior Monarchy can appoint its first field attendant after a settled quarter. An Authoritarian Federation can consult its regions without surrendering control of a healthy capital.
* Two available neighbours can relay food to an outlying home when normal service fails. The trip uses actual stock, checks each walk and reserves both carriers.
* Buffered input can be acknowledged within a long simulation frame. A large town or battle can use more of a steady frame to finish work before drawing. Orders wait for a committed world.
* Added independent founding choices, repeated decision paths, historical payroll controls and checks for fast dawns in viewport replays. See the [verification report](Docs/SeatOfPower/Testing.md).

## 0.17.21 · The Seat of Power preview

* In large battles at 2× and 4×, the game now shows the result of a tick that took several frames before starting another. At a steady 40 Hz it can use spare time from recent inexpensive frames. The simulation still processes every admitted tick and releases queued orders in order.
* [Launch 0.17.21](Play%20SOVEREIGN%200.17.21%20Dev.cmd) for the campaign and career changes below plus the accelerated battle fix. This preview uses its own campaign folder and shares the existing nation library.

## 0.17.20 · The Seat of Power preview

* Added [play instructions for six personal victories](Docs/SeatOfPower/Playing.md#finishing-the-six-field-campaigns). The Rival can fund family grants. The Survivor can arrange recovery shifts and report on restored services. The General's adviser offers older battles first.
* Computer governors can plan their first marketplace from Age 5 and in Timeless campaigns with shared stores. Research, delivery, construction, meals and staffing still count.
* Updated movement near distant walls, local meal delivery and the time available for simulation on lightly loaded frames. Added 1×, 2× and 4× Windows replay comparisons and checks for decision board changes on reload.
* The [Windows preview](Play%20SOVEREIGN%200.17.20%20Dev.cmd) uses a separate campaign folder and the existing shared nation library. Save format 31 is unchanged.

## 0.17.19 · The Seat of Power preview

* Small computer-run towns in later Ages can build and staff a first market while they still have funds for wages. Urgent meals take priority.
* Added [career orders](Docs/SeatOfPower/Playing.md#personal-career-orders) for eight personal governments. Proposals show costs, replacements or job assignments and require confirmation. Public readings use completed chapters. New congress invitations allow time for three summits.
* Harvest and prototype reviews recognise work finished before the daily review. The Gamer and Judge show completed medals and rulings.
* Reused daily meal tables, changed movement checks and adjusted the time available for busy frames. See the [replay measurements](Docs/SeatOfPower/Performance.md#01719-windows-preview) and [acceptance limits](Docs/SeatOfPower/Acceptance.md).

## 0.17.18 · The Seat of Power preview

* Plan a first market from the Treasury. Confirming the order requests builders and traders for that market. Later computer-run businesses can bridge a small wage gap at the ordinary tax setting.
* Inspect constituency support and the effects of a proposed law, reform, replacement or repeal. Review the last 16 successful votes, including the leader and political groups at the time.
* Preview compatible traits before changing charter. Keep existing choices, see which links would be lost and cancel without spending.
* National history keeps 12 recent personal outcomes. The Explorer can follow a real walking order to an uncharted landscape.
* Settlement and political work can yield during an update. Unchanged companies retain their rosters. Large formations reuse facing calculations. Input arriving during a lengthy completed step can enter the current frame’s command queue.
* Read the [campaign results](Docs/SeatOfPower/Testing.md#01718-campaign-results) and [timing comparisons](Docs/SeatOfPower/Performance.md#01718-windows-preview).

## 0.17.17 · The Seat of Power preview

* An established, computer-run Electronics Manufacturer can temporarily retain a larger share of wages to carry half a payday into tomorrow. The Treasury shows both tax rates. The normal rate returns as reserves recover.
* A working merchant or warehouse clerk can bring one parcel to returning guards stuck together outside handoff range. The clerk needs two safe local routes and enough unreserved food after civilian deliveries.
* The business survey now counts individual daily food deficits even on days with at least 98% national coverage. A new [character survey](Docs/SeatOfPower/CharacterCareers.md) follows all 40 personal challenges from ordinary Age 1 openings.
* The Windows preview has its own campaign profile and uses the shared nation library. Save format 31 is unchanged.

## 0.17.16 · The Seat of Power preview

* The Dairy Cooperative can switch to a nearby store with milk on the next booking. A staffed pasture can churn a batch after the first routed collection. Carriers take the butter to storage.
* **Cooperative milk round** shows the store, delivery progress and the last day before spoilage. Delegates finish a usable batch before spending timber on insulation.
* Automated Architects’ Guild nations can staff existing market stalls as reserves fall, provided food is secure. The rule starts at Age 6.
* A returning guard stuck at a depot can help pass one meal through a short queue. Manual assignments, reserves, walls and the helper’s own food remain protected.
* Staffed markets and warehouses can carry food to an isolated house after family and neighbour deliveries fall short. A clerk handles at most one load and needs a clear route on both legs.
* Timeless towns with a full food buffer can fill a vacant barracks post from a farm with extra workers. The farm keeps at least two workers and any higher minimum you set. A lumber worker can take a fresh load to an accessible store when a staffed barracks cannot afford a militia kit locally.
* A new [campaign check](Tests/Measure-SeatDiplomacy.ps1) follows 20 governments from a peaceful start through demands, wars and peace agreements. The [verification report](Docs/SeatOfPower/Testing.md#01716-campaign-results) explains its limits.

## 0.17.15 · The Seat of Power preview

* Builders waiting at a congested market supplier can try another supplier during a payroll shortage. The top-left warning shows the material and depot and can locate the unfinished market.
* A Dairy Cooperative can keep its collection cart between failed bookings at the same pasture until it completes the first delivery.
* Each leader’s record separates coalition agreements kept, broken and repaired. A new leader can settle a previous cabinet’s breach.
* The Windows preview keeps its own campaign folder and shares nation designs. Keep a spare copy when upgrading an old save.

## 0.17.14 · The Seat of Power preview

* Check the term record for food and pay shortages, changes to laws, programme results and hearings. Imported records start with the first outcome observed in this version.
* Treasury shows how much trust is missing for a payroll loan. Delegated business governments can keep an existing temporary tax increase through a small emergency sale. After Age 6 they can respond to unpaid wages at a trading town.
* A nearby resident can bring food home when the family cannot collect it. Two helpers can pass a ration to a returning soldier near a crowded depot.
* Supermarket Chains can sell surplus produce directly to nearby residents. Dairy Cooperatives can spend six wood to extend a herder’s search for 24 days. They can also equip a first collection cart with eight wood.

## 0.17.13 · The Seat of Power preview

* Open the top-left payroll warning to see how far ordinary market income falls short. Treasury shows traders, staffing advice and a shortcut to the relevant market.
* Households with a reachable store can send an available resident to collect food after normal deliveries and swaps. During an early shortage, computer towns can pay several staffed camps to harvest nearby patches.
* Large computer towns can expand a fully staffed market network when regular sales cannot cover wages. The extra building still needs materials and workers.
* Under **445 Dairy Cooperative**, fitted stalls extend the search for visible dairy animals from 65 to 100 m.
* Updated movement checks and meal planning. Kept the existing time limits for day changes and large battles after comparing both versions. [Timing tests](Docs/SeatOfPower/Performance.md#01713-windows-preview) cover the simulation and headless Windows build.

## 0.17.12 · The Seat of Power preview

* Follow a food warning from the top left to the affected home or the person carrying provisions. Review supply routes and send an emergency delivery from Nutrition.
* Computer towns check access to food when planning housing. They can build a farmhouse for an isolated home, bring gathering crews out before the first crops mature and pay for an emergency harvest with spare wood when money is tight.
* A returning soldier can receive a depot meal from a nearby idle helper. This requires two clear, short handoffs, a safe route and enough food left for civilians.
* Large towns can add a staffed market when wages exceed trade income. Dairy cooperatives with empty fitted pens can scout farther for a herd. The dairy guide explains the next step.
* Movement checks use fewer allocations. Large towns adjust how much simulation work runs before the next input window. See [campaign results](Docs/SeatOfPower/Testing.md#01712-campaign-results) and [timing measurements](Docs/SeatOfPower/Performance.md#01712-windows-preview).

## 0.17.11 · The Seat of Power preview

* See the changes to starting rates and effective bonuses of a proposed trait pair before filling the last two slots.
* Connect a home to the telecommunications network. The line works while its resident travels. Keep at least two subscribers and provide everyone uninterrupted service with no complaints for three days to rebuild trust. A household that moves needs service at its new address.
* Both Research Collective circles can demonstrate progress on science programmes in Timeless. Dairy cooperatives can build milking stalls with eight wood when cash is tight. Empty automated pastures can look for nearby dairy animals.
* Computer governments in Timeless hold back more cash for wages and can transfer spare workers to local markets. Prosperous small towns with an honour can commission a government institution earlier.
* Day changes and troop movement reuse spatial and clearance data. Crowded scenes adjust simulation work to allow time for drawing and input. See [verification and limits](Docs/SeatOfPower/Testing.md#01711-campaign-results).
* [Play the preview](Play%20SOVEREIGN%200.17.11%20Dev.cmd) with a separate campaign profile and the shared nation library.

## 0.17.10 · The Seat of Power preview

* Choose two starting traits and preview a compatible shared pair for the remaining slots. Generated countries also consider their charter goals and existing bonuses.
* Government → Legislation now offers hearings on laws in force, four-day appeals after broken promises and joint inquiries with a charter exchange partner. A resident receives the fee. Political standing, trust and diplomatic relations depend on the evidence. Top-left notices follow the deadline and the review. Successors can inherit an open case.
* Timeless computer governments can staff markets before wages run out. Architects look for builders on the contracted work. Car Brand can staff a barracks for proving trials. The Software Cooperative can subscribe to local payroll notes. A new telecommunications customer can fund service credits for existing subscribers.
* Portraits have additional hair, spectacles and clasp variations from the recorded seed. New installations share the personal nation library and keep campaign profiles separate.
* Population reviews reuse the ordered roster. Meals use a list of pantries for each nation. Military movement narrows its collision search away from mounts and remembers exact terrain samples. Long ticks can acknowledge input before committing commands. See the [campaign results](Docs/SeatOfPower/Testing.md#01710-campaign-results), [performance measurements](Docs/SeatOfPower/Performance.md) and [remaining work](Docs/SeatOfPower/Progress.md).

## 0.17.9 · The Seat of Power preview

* In Timeless, computer governments now protect twelve paydays before taking on a national programme in the first two years of a charter. After that they return to the usual two. Player controls and Ages campaigns are unchanged.
* The [Timeless tests](Docs/SeatOfPower/Testing.md#0179-campaign-results) recorded fewer missed paydays and fewer completed pledges. The separate preview shares saved nation designs and keeps its own campaign folder.

## 0.17.8 · The Seat of Power preview

* Check the **Treasury** forecast, compare regular market income with emergency sales and follow the link to payday protection. All 765 governments support fixed reserves or protection for one, two or four paydays.
* [Resident payroll notes](Docs/SeatOfPower/FiscalAI.md#resident-payroll-notes) use actual household savings to cover early payroll shortages. Lenders retain 15 gold and receive a 5% premium on redemption. Borrowing is off by default for players.
* Computer towns can pay a gathering camp to bring in nearby edible plants during early shortages. Where food is available but households cannot reach it, a spare worker can make a single relief delivery.
* **Restaurant** menus predict the next rating. Delegates can return for training, replace staff at four stars and avoid poorly rated dishes after the third kitchen opens.
* Selecting manual or assisted control also stops new delegated national programmes. Existing promises still receive daily reviews.
* [Play the Windows preview](Play%20SOVEREIGN%200.17.8%20Dev.cmd) in its own campaign profile. See [campaign results](Docs/SeatOfPower/Testing.md#0178-campaign-results).

## 0.17.7 · The Seat of Power preview

* [All 35 government categories](Docs/SeatOfPower/Programmes.md) have legislative platforms, covering 765 governments. Leaders, ministers, factions, citizens, regional governors and institutions can back specific bills.
* The player can make a pledge on any of the 100 ordinary laws. Meet the goal on three of four daily reviews for six days of benefits. A failed promise costs trust and changes faction standing.
* Every signature pair and all 300 registered synergies can fund challenges. National programmes have a separate delegation switch and a dated reminder.
* Arrange an eight-day charter exchange with an ally or research partner. Benefits depend on what each country delivers. The embassy reports both sides.
* Early computer businesses include unpaid wages when reviewing their tax rate. Restaurant delegates can select an idle branch to replace a chef after reaching five stars.
* [Play the Windows preview](Play%20SOVEREIGN%200.17.7%20Dev.cmd). See the [test results and open issues](Docs/SeatOfPower/Testing.md#0177-campaign-results).

## 0.17.6 · The Seat of Power preview

* **193 Clothing Store** can mend work clothes for up to four local clients. Each repair pays two gold and delays the client’s next clothing purchase by five days.
* **194 Merchant Republic** can let each family fund one successful market day at the town hall. Earn endorsements before permanent markets unlock.
* **445 Dairy Cooperative** can book a priority milk round from a fitted pasture. The upper-left alert tracks collection and processing.
* Computer-controlled businesses can temporarily adjust income tax when early payroll outgrows daily sales. In [three twelve-year trials](Docs/SeatOfPower/Testing.md#0176-campaign-results), the Clothing Store missed 120 paydays, down from 192. One collection took longer to complete.
* [Play the Windows preview](Play%20SOVEREIGN%200.17.6%20Dev.cmd). It shares nation designs with linked builds and keeps a separate campaign folder.

## 0.17.5 · The Seat of Power preview

* Propose a royal marriage, offer refuge to a displaced court or request political asylum in [State visits](Docs/SeatOfPower/ForeignOffice.md).
* The [Software Cooperative](Docs/SeatOfPower/SoftwareCooperative.md) can use nearby timber and two willing residents for maintenance. The [Multinational Corporation](Docs/SeatOfPower/MultinationalCorporation.md) now works both overseas accounts and displays distributions by branch.
* Delegated countries with local stores can move a spare food worker to timber or stone when early wages are at risk. [Campaign results](Docs/SeatOfPower/Testing.md#0175-campaign-results) show the improvement in the three Guild worlds and the remaining wage and meal gaps.
* [Play the preview](Play%20SOVEREIGN%200.17.5%20Dev.cmd) with separate campaign storage and the shared nation library. Keep the old save when importing a copy.

## 0.17.4 · Shared saved nations

The [Windows preview](Play%20SOVEREIGN%200.17.4%20Dev.cmd) brings personal nations and flags forward from the original game and earlier Seat of Power profiles. Open **New campaign → Saved nations → Mine**. Newer previews share edits. Campaigns, bookmarks and settings stay in their own profiles. [Library details](Docs/NationPresets.md) cover conflicts and deletions.

## 0.17.3 · The Seat of Power development preview

* The [Architects’ Guild](Docs/SeatOfPower/Architects.md) reserves market labour against wages in struggling Timeless AI towns. Early settlements check the food supply before adding spare beds. Unavailable building plans no longer break a construction review.
* [Clothing Store](Docs/SeatOfPower/ClothingStore.md) adds hand weaving, a household purchase interval, advance collections, automatic seasonal launches and stock losses. The register shows eligible buyers, cloth and receipts.
* [Merchant Republic](Docs/SeatOfPower/MerchantRepublic.md) can obtain endorsements at a staffed inland market. Real wood and household investment pay for a two-customer expedition. Closing the market leaves the delivery clock running.
* Upper-left reminders show stock at risk, launch dates and expedition deadlines. The separate [Windows preview](Play%20SOVEREIGN%200.17.3%20Dev.cmd) retains save format 31. See [campaign and upgrade tests](Docs/SeatOfPower/Testing.md#0173-campaign-results) for observed limits.

## 0.17.2 · The Seat of Power development preview

* **[Car Brand](Docs/SeatOfPower/CarBrand.md)** can supply a civilian fleet before roads arrive. Pay for a two-day trial at one staffed market. An interrupted shift resets trial progress. An expired order leaves the vehicle in stock. Refit a stranded metal design for timber or service the latest accepted fleet.
* The **Vehicle proving deadline** reminder in the upper left opens the government desk. Inspect the site, requirements, stock and last day. Delegates weigh materials, pay, likely customers and upgrades.
* When a computer country has a [house short of timber](Docs/SeatOfPower/Architects.md#when-a-house-stops), an idle builder can restart a vacant lumber camp. Timeless countries with enough food can draw on surplus staff for market shifts after missing pay.
* **Dairy Cooperative** can prepare milking stalls after domestication. A cared-for herd produces 25% more milk there before storage limits. Warrior Monarchy, Authoritarian Federation, Stock Exchange and Venture Capital State consider additional conditions before acting.
* Crowded battles can use a maximum simulation allowance of 15 milliseconds per routine slice when several consecutive cheap draws show spare time. The original allowance returns on quicker frames, expensive drawing or a hitch. See [timing results and limits](Docs/SeatOfPower/Performance.md).
* The [company campaigns](Docs/SeatOfPower/CompanyCampaigns.csv) follow the Guild and the vehicle business over four years. [Verification](Docs/SeatOfPower/Testing.md#0172-campaign-results) includes the payroll regression in Timeless and the manual comparison on seed 17208. The [development launcher](Play%20SOVEREIGN%200.17.2%20Dev.cmd) uses a separate save library.

## 0.17.1 · The Seat of Power development preview

* **[Architects' Guild](Docs/SeatOfPower/Architects.md)** now keeps construction receipts for each award. Walk the site with a volunteer, accelerate the bid with a paid drawing, show a model or amend an undelivered brief when people need housing. Reopening old buildings cannot satisfy a new order.
* **[575 office registers](Docs/SeatOfPower/OfficeIndex.md)** complete the working reviews for 191–765. Read current obligations and the record signed at accession. Each charter has its own installation words, emblem and matching medal.
* The [upper-left reminders](Docs/SeatOfPower/Alerts.md) show the last day for a commission and 139 other government deadlines. Business due at dawn is brought forward to the last day a player can still act.
* [Checks](Docs/SeatOfPower/Testing.md#0171-campaign-results) cover the opening advice in 4,590 positions, direct and delegated orders, leadership changes, legacy contracts, delivery loss and multi-year starts. The larger panel test pauses between groups so the engine can release closed controls.
* Use the [separate Windows preview](Play%20SOVEREIGN%200.17.1%20Dev.cmd). Schema 31 remains in use. Preserve earlier campaigns. See [progress and outstanding tests](Docs/SeatOfPower/Progress.md) for remaining work.

## 0.17.0 · The Seat of Power development preview

* **[Mountain Hold](Docs/SeatOfPower/Estates.md#122-mountain-hold)** checks food, combined stone and iron, and a paid guard. Choose which household gets the last reserve, pay a relief speaker to take over one vacancy and follow unpaid shifts in Petitions.
* Governments 121–190 now have individual registers, accession records and ceremonies. Fifty-five new emblems and matching medals complete the set of individual designs through 190. The baronial moot, family chronicle and ordnance contracts have new timing or production rules.
* Queue a decision and select **Keep manual** to reserve it for yourself. For approved routine work, **Approve up to 3** allows a limited series of matching orders. A change of price or leader requires review.
* [Campaign survey](Docs/SeatOfPower/CampaignSurvey.csv) covers 4,590 country starts. The [test report](Docs/SeatOfPower/Testing.md#0170-campaign-results) lists payroll shortfalls and crisis outcomes.
* The [Windows preview](Play%20SOVEREIGN%200.17.0%20Dev.cmd) uses a separate save profile. No change to the stable launcher. Full campaign balance, graphical acceptance and physical input tests remain open.

## 0.16.9 · The Seat of Power development preview

* **[Imperial Bureaucracy](Docs/SeatOfPower/Ministries.md#056-imperial-bureaucracy)** can request more evidence on a live appeal, tying up a clerk for two reviews. The award requires a clear appeals register as well as empty queues. Each government from 057 through 080 has another way to handle a specific obligation.
* Governments 056–120 have individual registers, emblems, medals, accession ceremonies and handovers. Top-left reminders include the final playable day for hearings, orders, reviews and household promises.
* **National history** records the acting office, posted fee, actual treasury change, trust and legitimacy for new decisions across the roster. Existing saves retain format 31. Older decisions keep their original text.
* The [Windows preview](Play%20SOVEREIGN%200.16.9%20Dev.cmd) uses a separate profile. See [tests and measurements](Docs/SeatOfPower/Testing.md#0169-campaign-results) and [unfinished work](Docs/SeatOfPower/Progress.md).

## 0.16.8 · The Seat of Power development preview

* [Governments 018–055](Docs/SeatOfPower/Districts.md) gain new decisions and registers. Pledge a volunteer to the Federal Monarchy, defend a coalition’s majority or keep the network running until votes arrive in Digital Democracy.
* Inspect outstanding commitments under **Government → Unique mechanic**. Top-left reminders show deadlines. A new officeholder’s historical record includes public interests, coalition and law count. Older terms can have gaps.
* The [AI budget update](Docs/SeatOfPower/FiscalAI.md) starts gathering earlier and gives higher priority to opening a staffed market after Age 6. On 765 matched starts, missed paydays fell from 645 to 178. Fifteen starts got worse.
* The [separate Windows preview](Play%20SOVEREIGN%200.16.8%20Dev.cmd) has 111 emblems with accompanying medals and keeps save format 31. Use a copy of an older save. See [test results](Docs/SeatOfPower/Testing.md#0168-campaign-results) and [remaining work](Docs/SeatOfPower/Progress.md).

## 0.16.7 · The Seat of Power development preview

* In [Patrician Oligarchy](Docs/SeatOfPower/Patrician.md), rival households stake their own gold. Seat a patron for each guild, hear sealed bids and deliver local timber before the deadline. Rejecting the higher bid can cost public trust.
* [Fourteen courts from 004 through 017](Docs/SeatOfPower/Mechanics.md) have more choices and consequences. Amend royal budgets, oversee a regency, hear a regimental defeat, renegotiate an inherited vow or review a local academy trial.
* Search all 765 government guides by their advice. Open **How to play** during a campaign or before choosing a charter. **Compare decisions** shows two fees, requirements and the cash that each choice would leave.
* The [test report](Docs/SeatOfPower/Testing.md) covers 84 new court starts, 13 four-year wage records, save checks and outstanding balance issues. The [separate Windows launcher](Play%20SOVEREIGN%200.16.7%20Dev.cmd) uses its own profile.

## 0.16.6 · The Seat of Power development preview

* In Ages 1–6, the **Wages at risk** alert opens the treasury. You can cap sales of surplus wood and stone at 8, 24 or 48 gold per day. Computer governments prioritise paid work, food, teaching and a first market.
* **Elective Kingdom** now separates promises made to the diet from endorsements in the next royal ballot. In **Grand Duchy**, register district titles and settle inherited claims, customs and timber obligations.
* **Government → Projects → Institutional buildings** displays 3D previews of conversions. New map wings use the host building, service status, installed Age and national colours.
* **Decisions** can show only ready actions or fees that leave a payroll reserve. Search by effect or requirement. The 34 governments with similar action labels have individual strategy guides. The trait browser accepts exact numbers and keyboard paging.
* The [verification report](Docs/SeatOfPower/Testing.md) covers normal starting budgets, controls, AI, an 84-year campaign and remaining limits. Use [the separate development launcher](Play%20SOVEREIGN%200.16.6%20Dev.cmd). Earlier installations and save directories are unchanged.

## 0.15.6 · The Art of War

- Daily updates reuse research staffing data, road geometry and territory information. The game can pause between service jobs when an update needs more time.
- Crowded battles reuse poses for soldiers that remain in the same visible slot. The Windows build prepares input handlers while loading and uses a single compilation pass per method to reduce spikes during combat.
- Large formation orders show their receipt before assigning routes. Map commands in unlimited spectator mode can appear before the next scheduled refresh.
- The Windows benchmark clears its temporary Godot profiles and keeps measurement reports and screenshots.
- [Play v0.15.6](Play%20SOVEREIGN%200.15.6.cmd) opens the separate Windows package. The default launcher remains on v0.15.3. See the [timings and remaining limitations](PACING.md).

## 0.15.5 · The Art of War

- Large economies reuse carrier, depot and workshop information during the daily review. At normal speed the first part of a day change gets more time to finish.
- Soldiers spend less time checking friendly ranks for enemies. The game reuses formation headings and skips completed movement calculations. Construction sites wait until the relevant stage to build the detailed model.
- A fresh selection drag can show its rectangle during a busy update. Selection still uses a completed tick. Multi-frame formation orders get a frame to show their result before the next simulation update.
- [Play v0.15.5](Play%20SOVEREIGN%200.15.5.cmd) opens a separate Windows build. The default launcher remains on v0.15.3. Save format 30 is unchanged. See the [timings and remaining limitations](PACING.md).

## 0.15.4 · The Art of War

- The daily review reuses household and meal groups. Large visibility updates and food stock reviews can pause between smaller batches.
- Troop movement and crowd animation reuse terrain samples. Large formations spend less time on repeated speed and collision calculations.
- A click or keypress that follows mouse movement gets a chance to show feedback before a new update starts. Autosaves can prepare their thumbnail on an earlier quiet frame. Campaign snapshots still record the exact day change.
- Open [Play SOVEREIGN 0.15.4.cmd](Play%20SOVEREIGN%200.15.4.cmd) for the separate Windows package. The [background checks and limitations](PACING.md) cover the simulation and game engine. The default installation remains v0.15.3.

## 0.15.3 · The Art of War

- Select one of your completed buildings and choose **Demolish**. The game pauses while you review who will need a home or a new job and which goods and projects will be lost. Cancel keeps the site intact. Confirming clears the plot without a refund or salvage pile.
- Roads, gates and walls can be removed one segment at a time. Affected routes are checked again. Recruits and shipbuilding crews return to civilian life. Removing a house releases its residents to find other housing.
- Unfinished sites retain **Cancel site** and its refund. Finish or cancel repairs and upgrades before demolishing. The inspector explains any remaining restriction, including landmark protection, an active railway, a siege or a seat of government.
- The inspector keeps the building actions above scrolling details. The upgrade button shows the target level in its tooltip.
- Clicks and keyboard commands can receive a frame of feedback while the clock is catching up. The first day is rehearsed on a copy when a large world is mounted. Smaller slices leave more time to draw routine frames. Queued input gives an unfinished tick more time to finish.
- Large selections batch both formation and individual rings. The routine HUD refresh can wait one frame after a tick finishes. See the [Windows timing report](PACING.md).
- Save format remains 30.

## 0.15.2 · The Art of War

- During a long update, pause can stop the clock immediately. The current tick finishes before orders, selection changes or saves can read the world. Pending terrain clicks hold their camera angle. Wheel zoom, middle drag and selection rectangles can respond before the next tick finishes.
- The first dawn can reuse journeys prepared on an isolated copy of the loaded map. Gate access, floods and topology changes still govern each trip. Traders can confirm a reachable destination without constructing a full route for every candidate.
- Large formations check the time budget during movement preparation and route changes. Nearby ranks share formation lookups and uniform colours during display preparation. Combat rules and save format 30 are unchanged.
- Added viewport input checks, a headless input replay and a separate Windows trial for input through the drawing step. [Measurements and limits](PACING.md).

## 0.15.1 · The Art of War

- Combat initiative now varies by campaign seed and combat pulse. Enlisting earlier no longer guarantees the first blow in a tied exchange.
- A horse that reaches the enemy between strikes keeps the impact of its final forward stride. Bracing still depends on the direction of the charge. Losing a horse cannot shorten an existing stagger.
- Bolts and arrows carry their launch properties through a refit, death and reload. Moving shield screens can intercept a shot between combat pulses. Guns in and out of formations now use the same five-metre firing limit and can engage a more distant target beyond a nearby contact.
- Daily reviews yield between groups of residents, workshops and diplomatic decisions. Couriers reuse their checked route, road searches reuse scratch memory, and payment checks stop once reachable stock covers the bill.
- Existing campaigns remain on save format 30. An older missile already in flight uses the shooter's known weapon where available, or ordinary penetration if the shooter is gone.

## 0.15.0 · The Art of War — Battlefield Command

- Check the Chronicle for supply receipts, carrier deliveries from distant depots and changes to jointly observed ground one day after a battle.
- After combat, AI commanders return reserve and support troops to national orders. A resupplied archer can rejoin the next operation.
- Large selections use formation summaries and individual foot markers. Common soldiers at distance share animated meshes. The performance display includes time spent assigning routes.
- During established campaigns the simulation prepares likely household routes ahead of the next day. Prices, stock, pass rights and obstacles remain live.
- Plan up to eight phases. Assign group keys, store templates for other campaigns, follow officers and review a recorded battle without changing its outcome.
- Train specialist weapons, equip mounted scouts, choose battery crews, ration ammunition and control how officers respond to losses, requests and terrain. Friendly fire is optional and off by default.
- Open **F9 → Controls** for campaign rules, display layers, command defaults and the battlefield sound mix. The game reads format 29 and writes format 30.
- Open an Army dispatch to remedy empty quivers or disordered ranks. Review local control and defensive objectives in the Chronicle.
- Officers who can answer a group signal now act even when another officer is unavailable. Company alerts omit captives.
- Share validated paths on long retreats in open country. Check the positions of friendly standards directly when calculating morale.
- Share long orders and volleys across frames. Keep individual troops visible in crowds, batch formation markers and prepare the first day change on detached data during large campaign loads.
- Reuse exact routes and depot access in walled settlements. Check disconnected grid destinations before searching across an island. Spread long ticks across frames while retaining deterministic simulation order.
- Inspect slow frames, stage timings, the frame graph and JSON export in **Menu → Performance**. See [the measured comparison](PACING.md).
- Use **F12** to organise soldiers, drag formations, stage orders, appoint and delegate to officers, practise drills and manage reserves. Field combat adds facing, mounted impacts, morale breaks, missile flight, battery fire and casualty replacements. Ranks file through narrow terrain, and low-ammunition rules can send troops to a stocked depot. See [controls, coverage and remaining work](BATTLEFIELD_STATUS.md).
- Save format 30 reads version 29. Keep a separate older save for rollback. The v0.14.1 package cannot read new saves.

## 0.14.1 · Command & Control follow-up

- Large formation orders show a pending indicator before final route results. Route preparation starts during a steady drag and reuses the existing path cache. New orders and saves respect the original input sequence.
- Select a ship and open **Orders** to edit up to eight future stops. Drag numbered stops on water, reorder, pause or clear the route. Replacing an eligible active duty requires confirmation. Reserved crossings remain protected.
- Added 49 distinct command and status symbols, edge-aware cursor labels and distant company summaries. Each field badge is cached as one image. **Menu → Command & Control → Tactical** controls the new overlays.
- Active travel estimates now use the remaining route and current pace. The command log also records company changes, building batches and queue edits. **Ctrl+R** repeats the most recent eligible order.
- Updated the Windows build and both local launchers. Classic and Ages campaigns from 0.14.0 continue using save format 29.
- Added coverage for transfers and mergers during a march, interrupted routes, coastal boarding, naval queue editing, retained cargo and recovery from saved campaigns. [Controls and verification](COMMAND_CONTROL.md).

## 0.14.0 · Command & Control

- Filter mixed selections without losing the original group. Inspect units, companies and supply needs in **Command**.
- Right-drag to arrange a formation. See the assigned destinations, current routes, numbered waypoints and any failed orders. Click **Log** to select affected units.
- Right-click a completed workplace to fill real vacancies. Workers on manual jobs keep them through ordinary breaks. A full site leaves surplus workers on their previous orders.
- Use 13 formations and five cohesion settings. Retreat, escort, resupply, defend an area or bring stragglers back. Link control groups to a company so reinforcements are included.
- Save camera positions, track companies, command through the minimap, share rally points and manage multiple buildings together.
- Nearby routes share a line in groups of 100 or more. Hold Ctrl+Space for full paths. Formation ranges use a combined outline by default.
- Fixed command audio cutting off unrelated effects. Existing campaigns and key assignments can be used without resetting controls.
- Search and customise controls, tactical layers, command sounds and visibility in **Menu → Command & Control**. [Guide and validation](COMMAND_CONTROL.md).

## 0.13.7 · Larger worlds and a clearer minimap

- New campaigns have more than twice the world area at every size. [Map widths](README.md#play) now range from 440 m to 1,200 m. The default Standard map grew from 380 m to 600 m. Original sizes remain in the dropdown and existing campaigns keep their geography.
- Island Realms have larger home islands with sheltered bays within reach of the founding town. The new terrain leaves more space between capitals.
- The minimap now shows shaded terrain, distinct shorelines, woodland, high-contrast markers, political borders and a distance scale. Use the zoom button or mouse wheel over the minimap for 1x, 2x and 4x views. Click or drag to pan.
- The camera outline follows the world edge when a corner leaves the map. Zoom out farther to see the entire island. Long capital names wrap to fit the overview, and you can select terrain on both sides of very large worlds.

## 0.13.6 · 100 new nation presets

- Choose from [103 built-in nations](Docs/NationPresets.md) in Timeless or Ages of Humanity. The 100 new nations each have a different government, two signature traits, a motto and a distinct flag. Together they cover all 57 architectural styles and seven military doctrines.
- Search **Saved nations** by name, government, trait, architecture or doctrine. Browse flag thumbnails, press **Enter** to load a match or toggle **Mine** to see your personal designs.
- Assign presets to yourself or rivals, or use **Shuffle presets** for a lineup that favours distinct colours and flag patterns. Aurelia, Verdant League and Crimson March retain their founding discoveries. Existing campaigns and custom nations keep their save formats.
- Updated the Windows build and launcher.

## 0.13.5 · Timeless AI levies

- Timeless AI nations can now build Barracks with **zero gold** in Survival mode. When food is secure, an empty Barracks gets a builder or trainer ahead of extra marketplace jobs.
- Removed the three-soldier limit on Timeless AI levies. Nations can train Militia, Slingers, Spearmen and Clubmen as their workforce and food supply grow. [See recruitment costs](README.md#recruiting-without-gold).
- The AI counts trainees toward its army target, protects the last worker at each food job when recruiting levies and leaves at least four days of meals after paying for a levy. Paid troops still require gold. Ages recruitment rules and save version 29 are unchanged.
- Updated the Windows build and launcher.

## 0.13.4 · Gold-free Barracks

- Timeless Barracks now cost **65 wood and 31 stone**. We removed the 12-gold construction fee. Primitive Training Grounds still cost 16 wood and 5 stone.
- With an empty treasury, assign builders to the site, keep a trainer on duty and open **Levies** to recruit Militia, Spearmen, Slingers or Clubmen. [See the training costs](README.md#recruiting-without-gold). Regular soldiers still require gold.
- Updated the Windows build and launcher. Save version 29 is unchanged.

## 0.13.3 · Levies

- Train **Militia, Spearmen, Slingers and Clubmen** with no gold. Their only upkeep is food. At a staffed Barracks or Training Grounds, choose **Levies** for these recruits or **Regulars** for existing units.
- Militia brace behind shields on Hold, Spearmen counter Scouts, Slingers throw stones from range and Clubmen train in four seconds at base speed. [Training costs and tactics](README.md#recruiting-without-gold).
- Set levy targets in companies or enlist them through Staffing. Treasury reserves and daily gold limits apply to paid recruits. AI nations with adequate food and labour can raise a small home guard when regular soldiers are out of reach.
- Added new weapon models, attack animations and sling projectiles. The four roles use compatible orders and acknowledgements from the existing voice sets.
- The Windows launcher now targets v0.13.3. Earlier campaigns can load in this build. New saves use version 29 for the expanded roster. Use a separate slot if you also play v0.13.2.

## 0.13.2 · The Untamed World — From field to table

- **Local food production** moves specific ingredients, compost and fuel to the workshops that need them. Carriers keep cargo age and identity through travel and saves. AI planners site generators near kitchens, fill empty shifts and retry power after late deliveries without billing a second time.
- **Relief** protects the only food an outlying family can reach. A manually ordered delivery now survives pickup. The dispatcher checks for real space, including stores packed with raw goods. Convoy raids consume edible lots and leave seeds, compost and uncooked meat alone.
- **Auto food** now pauses and resumes your chosen services and remembers companies that opted out. The ledger keeps your place when inspecting lots, names ingredients in transit and fits longer names on small screens.
- **Wildlife and fishing** add species-specific poses, grazing, juveniles, animal calls and work sounds. Fishing crews row or pilot their boat, set nets and bring their catch home. Select the boat to inspect its worker. The same fisher no longer appears on shore during a trip.
- Food reviews reuse population counts within a stable phase. Checking a pantry no longer copies every batch. Withdrawals still use the earliest expiry first, including ties in large inventories.
- Animal calls rise more gradually, and oars now make a quieter wash as they leave the water. The field sound check covers 35 positional effects.
- **Campaigns** now use save version 28. Tested migration from versions 25, 26 and 27. Keep a separate slot to go back to an earlier build.
- **Validation** covered a three-year supply disruption scenario, 785 residents fed in both economies, 281 research projects and automated fabrication under both national and local storage.
- In a fixed 128-tick test at 10,000 citizens, median food processing time fell from 355 to 113 ms. Highly accelerated games can still have uneven frame times.
- **Play on Windows** using the updated SOVEREIGN shortcut or double-click **Play SOVEREIGN.cmd**. Read the [guide](Docs/Untamed/README.md) and [test results and limitations](UNTAMED_STATUS.md).

## 0.13.1 · The Untamed World — Food security and livestock trade

- **Nutrition** shows the last menu and locates households that missed food. **Vulnerable First** gives children, elders, injured people and severely hungry residents up to twice the ordinary share during a shortage. Only withdrawals for meals count toward the menu.
- **Food security** warns of crop disease, dry spells, locusts, herd disease and predator raids. Pay for precautions or let administrators act automatically. Disaster frequency and severity are separate setup options.
- **Livestock** sales now move herds over land. Follow or recall a drive. Payment waits for arrival. A blocked herd can return to shelter. **Trade** previews seasonal prices, travel time and freshness. Emergency buyers can request smaller affordable loads.
- Harvest workers account for raw goods filling a store. Automatic distribution leaves supplies for outlying homes when central families have other choices. Industries can plan advanced processing chains and recruit available builders.
- Fishing boats have moving oars, hull details and nets. More animals have distinct silhouettes and calls. Field jobs have new positional sounds. Wildlife updates reuse regional data.
- Well-fed AI nations can staff idle kilns, foundries, toolworks and power stations and send a spare worker for missing inputs. Power station planners account for active food workshops. In testing, an AI nation progressed from unstaffed factories to automated nutrient fabrication.
- New military companies inherit the same civilian reserve as existing companies. Changing policy preserves stock. Tested all six settings.
- The Windows launcher now opens v0.13.1. Checked all 281 research projects with food enabled, three ledger resolutions and 24 days of meals for up to 785 residents. See the [campaign and performance results](UNTAMED_STATUS.md).
- Saves now use schema 27. Earlier campaigns retain their original food rules. Keep an older copy if you intend to play in 0.13.0.

## 0.13.0 · The Untamed World — Food & Survival

- **Food** opens a 16-tab ledger with stock history, spoilage, farm and herd orders, military supplies, trade, policies and map overlays. The designer offers six starting presets and custom settings.
- Workers track and recover game, collect wild plants and fish from shore or from boats. Drag grounds on the map to set limits and protect populations.
- Cultivate 13 crops and keep 17 kinds of livestock. Fields and herds respond to soil, water, grazing pressure, seasons and labour. Automatic planting accounts for milled animal feed as well as fodder.
- Store food in batches. Process raw goods, preserve a surplus and keep refrigerated stores powered. The 58 recipes range from hearth cooking to advanced fabrication.
- Manage reserves, rations, field foraging, carrier deliveries, food aid and paid shipments. Auto food can move eligible automatic workers into understaffed farms during shortages.
- AI nations can briefly borrow a surplus worker to build a food workshop when everyone is employed. They keep farmers, workplace minimums and loaded carriers at their posts. Two 144-day AI campaigns verified that nations built upgrades and used the recipes.
- Version 26 keeps older campaigns on their original rules. The separate Windows package leaves v0.12.3 in place. See the [player guide](Docs/Untamed/README.md) and [verification report and limits](UNTAMED_STATUS.md).

## 0.12.3 · Auto work and the command interface

- **Auto work** beside **Idle workers** sends available workers to unfinished sites you placed. It fills open slots immediately and keeps checking for waiting sites as workers become free. Turn it off to release automatic builders. Manual crews keep their orders.
- The switch uses your campaign's existing construction staffing preference. New campaigns start with it off. **Auto housing** remains independent. Worker reserves, crew locks, town overrides and the automation pause still apply.
- Open **Queue** to see building icons, progress bars, crew sizes and sites waiting for builders. Select a row to jump to the site.
- The title screen now frames a live town hall. The nation designer, resource bar, building catalogue and campaign panels share a navy and gold theme. Hover over a large resource total for the exact amount and daily flows.
- [See the interface and controls](Docs/Graphics/Command/README.md).

## 0.12.2 · Architecture

- Added [50 architecture styles](Docs/Architecture/README.md) for a total of 57. From stepped Dutch gables to the glazed roof of Solar Modern, each addition pairs a roof profile with distinct façade details.
- Search by name or region under **Nation designer → Identity → Architecture**. Browse with the arrows, turn the models and preview buildings across all 16 Ages or Timeless without changing your campaign settings.
- Generated nations now draw from the full catalogue. The original seven style IDs and saved building designs are preserved. Early and late buildings keep their period features.
- Double-click **Play SOVEREIGN.cmd** or **Play Ages of Humanity.cmd** to start the local Windows build. Both retain a fallback for source checkouts.

## 0.12.1 · Seasons and soldiers

- Snow settles on roofs, fields and trees. Meadows bend in the wind, broadleaf trees turn gold in autumn and light moves across the shallows.
- Early halls have tied thatch, timber porches and a fire with drifting sparks. Watch for swallows by day and fireflies after dark. Later districts gain glazed façades, lit windows, rooftop collectors and antennas.
- Workers wave and swing their tools, scouts shield their eyes and flag bearers lift their standards. Zoom in to see satchels, crests, bedrolls, decorated sashes and cartridge belts.
- Gunners now move with the carriage, the wheels turn as it travels and the barrel recoils. Rifles, cannons, counterweights and bows have distinct launch and impact animations and sounds.
- Added 55 voiced takes for workers, infantry, scouts and archers, six flag-bearer combinations using the existing recordings and 12 effects. Ranged units call for the weapon they carry. Background sounds soften under speech.

[Watch the animations and hear the new clips](Docs/Graphics/Field/README.md)

## 0.12.0 · The Ages of Humanity

- New campaigns can progress across 16 Ages, set a permanent ceiling or select Timeless. Existing campaigns continue under classic rules.
- Added 281 research entries across 14 fields, a searchable map, longer prerequisite plans, scholar histories, research exchange and national directions.
- Introduced paid renovations, period architecture, specialist workshops, grid services, military equipment and orbital projects. AI nations can plan, staff and commission their own programmes.
- A lone founder can forage at the Hearth. Banks can cover physical road shipments. District power priorities, emergency cells and orbital cargo recovery are available through site orders.
- Added 130 site orders, thirteen shore, road, harvest and port services, passenger flights, new ship equipment, crew training, programmable production lines, orbital charters, shared town projects and floating habitats.
- Shore settlements can launch fishing parties. Send a courier with local news or dispatch a stone sledge from a quarry. Barracks can train counterweight crews and heavy gunners. Heavy guns need road or rail support.
- Scholar biographies retain their academic record after death or emigration. Restoring a ruin preserves its design and dedications without restoring lost inventory.
- Added early water and wind power, tools, warm clothing, local demand forecasts and household power metering. Commercial orders now account for cargo already in transit and restrict automatic shipments to approved sites.
- An apprentice can succeed a retiring faculty lead without losing their original mentor. A recruited scholar’s visiting term begins on arrival. Families can cross by ship and resume their journey after a save.
- Corrected the research panel’s shore fishing and courier requirements. Added checks for damaged discovery data, impossible research records and duplicate orders.
- Verified all 281 discoveries with national and local stock, including costs, attendance and a save round trip. The [coverage report](Docs/Ages/Catalogue.md) distinguishes those checks from discoveries seen in normal campaigns.
- Workshop orders show the line’s power source and explain how to resume interrupted training. The Bank uses the same 12-day or 18-day deposit term as the simulation.
- Restored sharing of completed biographies during background saves, including academic memorials. The writer still captures independent copies of live careers.
- Protected paid study, occupied housing, passenger manifests and cargo during closures and political transitions. Timeless retains its original rules when changing campaigns.
- Transfer freight from docks to scheduled trains and send the last leg by road. Wired offices report rail deliveries. Inspect construction reservations, berth staffing, audit savings and seasonal forecasts.
- Fixed travel through closed entrances, returning fishing crews, and howitzers firing with unusable tracks. Gun crews now explain what is missing. Radar interception, emergency diversion and mixed allied equipment have dedicated checks.
- Added named fieldwork credits, clearer AI research priorities and chronological keyboard navigation. Fixed discovery selection after changing views and handling of remapped shortcuts while searching.
- [Windows launch and campaign guide](Docs/Ages/README.md) · [Gallery](Docs/Ages/Gallery.md) · [Verification and limitations](Docs/Ages/Progress.md)

## 0.11.277 · Frame pacing and large crowds

- The speed indicator and catch-up clock use real elapsed time. Pausing, closing a menu or switching to fast spectator speeds no longer applies the new rate to the preceding interval.
- Crowds reuse height samples and motion calculations. Smaller instance buffers reduce data sent to the renderer while keeping equipment, flags and individual poses visible.
- Added per-phase upload totals, visible detail counts, peak scheduled ticks and slowdown time to the Windows benchmark. The scale script can include the 500 and 1,000 starts with `-IncludeSmall`.
- [Full results](PERFORMANCE.md) cover 720p, 1080p, mature campaign saves, a 20-company battle and synthetic openings up to 50,000. At 1080p Ultra the mature city held 4×. Frame rates varied and day-boundary autosaves can still cause long frames.

## 0.11.276 · Reusable autosave buffers and archive checks

- Large campaign saves reuse temporary storage for citizens and other indexed records. Each save holds its own buffers until the background writer finishes with them.
- Fixed the archive checker’s false alarm on older saves. It now verifies every byte after migration, and still compares current-format saves directly with the original files. Checked day 1,146, day 1,494 and the year-1,066 campaign.
- Save recovery passed interruption and full-disk tests for both formats. No change to the save format.

## 0.11.275 · Crowd movement, daily work and save capture

- Workers look up homes, jobs and receiving depots without repeatedly searching through unrelated buildings. Research crews, supply reservations, borders and scouting reuse information within each update.
- Crowds recheck likely blockers before searching neighbouring cells. Travellers still use the same gates, wait priorities and collision rules. Fixed a crash found in the garrison approach test.
- Large autosaves now hand detached rows to the background writer, which builds the ordered indexes. A worker moving or dying during the write cannot change the captured tick.
- [Matched tests](PERFORMANCE.md) cover two mature saves and synthetic starts up to 50,000. All seven reference checkpoints matched byte for byte. The largest opening still has severe crowding.

## 0.11.274 · What happens after an independence vote

- **Towns → Details** now compares the population, stored food, days of meals and farmland that each side would have after independence. The forecast follows the actual crew, recruitment and inventory rules. A national average could previously hide a shortage on one side.
- Both referendum choices now scroll into view together, including at 1280×720. A ship changing ownership drops the previous government's repair budget and harbour defence order.
- [Play the Briar Crossing branches](Docs/Campaign/Briar-Crossing.md) to see how to settle the petition or respond to an independent town’s first grain request.
- Refreshed the local Windows build. Existing campaign saves and custom nation presets remain compatible.

## 0.11.273 · Local food, flooded railways and harbour defence

- A food charter no longer silences a town indefinitely. Workers respond to local meal shortages, a new petition can lead to a vote, and AI governments consider whether both regions can feed themselves. Military governments with loyal troops outside town can contest a ballot.
- Reunification closes outstanding international votes about the former state. A transfer of government clears inherited petitions.
- Open the embassy to check your own food reserve before signing a grain sale or while waiting for dispatch. Signing moves no goods.
- Trains wait short of floodwater with their passengers, fuel payment and cargo intact. New departures can take a dry bypass or send exports by road or sea.
- Open the fleet with G and select a port to repair a damaged ship. AI fleets can repair at home, commission a warship and challenge a visible blockade when they have the advantage.

## 0.11.272 · Food and shelter during a naval blockade

- When hostile ships block both ends of a crossing, a household keeps its legal destination and reserved beds. If the receiving harbour reopens first, the family continues together. Manual recall, loss of access and port capture still take precedence.
- In **Overview → Journeys**, stop a loaded cargo ship within 6 m of a waiting transport. **Keep supplied** tops up the smallest packs first, using only food aboard the chosen ship. **Stop supplies** or moving away ends the order.

## 0.11.271 · National overview warnings and pending key swaps

- **Overview (F3)** labels alerts **Urgent**, **Warning** or **Notice**. Type a label in the search box to find it. Company equipment and town alerts include their source number, so reading one leaves a similar report from another source unread.
- Keyboard navigation scrolls to the selected report. Marking a single report read or unread keeps your place on the page. Searches match accented names even when the accent was typed separately.
- Meal coverage and three-day projections wait for a completed day. The opening overview no longer reports a full day of meals before anyone has eaten.
- In **Keyboard shortcuts**, checking a conflicting key, cancelling a binding or switching tabs preserves a proposed swap. Press Escape to return to the proposal.

## 0.11.270 · Try group shortcuts without issuing orders

- **Pause → Keyboard shortcuts → Check key** now shows what Ctrl, Shift and Alt will do with your draft bindings. Check which keys replace a group, add units, recall a group or change speed before you apply the changes.
- AltGr and other blocked combinations show **No command**. Checking keys leaves your game speed, selection, orders and saved groups untouched.
- Older speed settings keep their keypad bindings. The music toggle in the pause menu is now reachable with Tab.

## 0.11.269 · Keyboard labels that follow your layout

- **Keyboard shortcuts → Key labels** follows the current system layout. Switch to **US positions** to keep the same key names across layouts. Neither mode moves your commands.
- Changing layouts preserves the open tab, remaps and pending swaps. Conflicting labels include the physical key. Classic speed hints list all four positions.
- Use Tab and Enter to reach the shortcut editor, choose a group and bind a key. The editor scrolls with keyboard focus. You can also bind the key above Tab on a US keyboard and the keypad plus and minus keys.

## 0.11.268 · Windows build and gameplay verification

- The Windows game includes daily household evacuation, international freight, keyboard swaps, town records and opening crew plans. Use **Play SOVEREIGN.cmd** or open the installed **SOVEREIGN.exe**.
- All 38 simulation checks and 16 installed interface checks passed. Older campaign archives reopened unchanged. The [release record](IMPLEMENTATION_STATUS.md) includes the repeatable commands and remaining hardware check.

## 0.11.267 · Plan staff before a workplace opens

- In **Staffing**, set builder limits and choose a separate minimum and maximum under **After construction**. Set the maximum to zero to keep automatic hiring off. Reset restores the normal opening range.
- A saved plan follows the project through material deliveries. The new owner starts without it if the site changes hands. Automation pauses and manual crew locks still apply.
- The staffing panel keeps navigation in reach when the list scrolls. Local jobs shows the planned range on unfinished workplaces.

## 0.11.266 · Local jobs, commuters and town history

- Open **Towns → Details → Jobs and town history** to see local assignments, commuters, workers without settled homes and sites below their staffing minimum. Open Staffing for a workplace and return to the same page.
- Follow a settlement’s growth, industries, district changes and governors. Officeholders link to their biographies and display their citizen numbers so two people with the same name are distinguishable.

## 0.11.265 · Swap keys and check alternate layouts

- **Check key** now stays open for several key presses. Read the printed label, physical position, speed and group assignment. Press Esc to finish.
- When two actions share a key, **Swap keys** offers a compatible exchange. Both changes stay in the editor until you press **Apply**. Group number keys stay protected.

## 0.11.264 · International freight from ordinary starts

- Industrial towns can negotiate longer grain contracts when they can afford them. Road merchants can deliver to staffed stations near the buyer’s capital. Seeing the terminal gives the seller an opportunity to plan a railway.
- Foreign railway surveys can find a gentler way around a ridge on explored ground. Paused administrations leave new export investment alone.
- A ready export train can wait up to three quarters of a day for shared track. Freight stays at the station until departure. An expired wait gives other carriers a chance, and a revoked permit cancels the request.

## 0.11.263 · Keep checking for shelter through a warning

- **Weather → Check daily** retries evacuation from the following morning until the warning ends. Pause automation or use **Stop daily checks** to stop new departures. Families already travelling finish their journey.
- With Living communities, a new danger at a booked home now makes the household change course before reaching that home. AI towns can retry blocked flood and wildfire evacuations.
- Verified two successive emergencies for the same parent and child, including a change of government and a new local election during travel.

## 0.11.262 · Windows release and gameplay checks

- Updated the local Windows game with key binding, separate peace, family evacuations and station deliveries. Launch with **Play SOVEREIGN.cmd** or the existing Windows shortcut.
- Tested 12 installed panels across four resolutions. The recorded campaign, manual orders and extended freight permit still reproduce their earlier results. The archived day 1,494 and year 1,066 campaigns reopened with identical state.
- Followed five AI campaigns for 550 days each. Six domestic lines delivered 3,049 fuel and completed six repairs. International rail service passed in the prepared trade scenario.

## 0.11.261 · Keep damaged railways supplied

- **Railways** shows the repair cost and the steel and tools available nearby. Choose **Bring supplies** to send an idle worker for a missing load. Track them with **Follow carrier**, then use **Repair** when the origin crew has everything.
- Explicit repair orders work with automation paused. Workers skip unnecessary pickups and finish loaded deliveries.
- AI operators can now haul parts to worn track. In the repeated 550-day campaign, the two freight trains delivered 1,014 fuel after four repairs, compared with 522 before the fix.

## 0.11.260 · Evacuate families together during severe weather

- In Living communities, open **Weather** during a flood, wildfire or storm warning. The forecast counts residents and children who can leave and explains when orders, beds or routes prevent departure.
- Co-resident families leave together on foot. They reserve beds at one home, wait for everyone before moving in and look for a new home together if the first one closes. Open **Household journeys** from the warning to find them.
- AI flood and fire evacuations follow the same rules while keeping food workers on duty. Games without Living communities keep individual evacuation.

## 0.11.259 · Connect trains to local workplaces

- Open **Railways → Local deliveries** beside a domestic train. See what can supply its departure station and who can use the goods after they arrive. Pick **Feed station** or **Supply site** to put one free worker on that route.
- Follow the worker, check deliveries or end the route. A worker who is carrying goods finishes the trip first. Fuel deliveries leave a reserve at the station. A route with several stops remains under Freight.

## 0.11.258 · A working railway from a five-citizen start

- Added a reproducible 550-day campaign check. The Verdant League built two stations, paid for its railway and ran a fuel service. A worker carried the first observed load from the receiving platform to the textile mill on day 445.
- Added a second branch that closes the track when it opens. The mill completed 450 batches with service and 428 with the line closed. Both branches could still use roads. No changes to the economy or starting conditions.

## 0.11.257 · Bind and inspect keyboard shortcuts

- Choose **Check key** in the pause menu’s keyboard editor to see the printed key, physical position and assigned command. Classic speed and group recall are shown together.
- Choose **Bind** beside a control and press the new key. Escape, losing focus or changing tabs cancels capture. Conflicts name both commands. Existing key files and dropdowns still work.
- Expanded the available physical keys for panels, camera, speed, railways and orders. The number row still supports classic speeds and control groups.

## 0.11.256 · Separate peace after a defence pact expires

- The embassy shows when your defence commitment expires and explains why you might seek separate terms. A pact can end while the war continues.
- An AI ally can negotiate its own withdrawal after sustained service costs, falling receipts and high weariness. Strong trust, an active pact or an ongoing relief mission holds it back. Renewing the commitment invalidates outstanding conditional terms.
- Leaving after expiry still costs trust. Breaking a live alliance carries the larger penalty and a breach on the diplomatic record.

## 0.11.255 · Windows build and campaign verification

- Published the combined 0.11.244–254 gameplay changes to the local Windows launcher. Eight interface checks passed across 1280×720, 1440×900, 1920×1080 and 2560×1080.
- Replayed the [Mossfield campaign](Docs/Campaign/README.md) through victory. All twelve files matched. Both alternate decisions and all six Briar Crossing branches passed.
- Reopened the original day 1,494 and day 25,585 saves in separate libraries. Both matched exactly. No checkpoint was advanced.
- The [implementation tracker](IMPLEMENTATION_STATUS.md) distinguishes normal campaigns from prepared scenarios and lists the remaining checks. Optimisation stays paused.

## 0.11.254 · Keep supplies moving through a merger

- **Companies → Manage → Merge into…** now previews how many loaded carriers and how much food can follow the soldiers. Keep the deliveries or release the source company's carriers.
- The receiving company keeps its commander, template and carrier limit. A paused delivery stays paused, and a full company keeps its own carriers.
- Tested while withdrawing under archer fire, with and without an administration pause. Each path delivered the original food and matched a reload.

## 0.11.253 · Rail works and fuel deliveries

- Spare workers can fetch distant construction materials for a viable railway. Track and locomotives still cost the full amount at the origin platform. Workers return to other jobs after the delivery.
- AI trains can haul surplus kiln fuel to factories. Workers leave fuel for the locomotives. Short supplies stay on the road.
- A new scenario covers tools brought by road, a paid train, fuel unloaded at a second platform, onward delivery and actual steel production.

## 0.11.252 · Supplies for industrial research

- Research lists the missing quantities. Use **Find idle worker** and **Send selected worker** to bring an industrial ingredient to a store the scholars can reach. The worker waits for orders after delivery.
- AI nations can use spare labour for university deliveries. They check gold, meals, existing cargo, construction reservations and walking routes first. A paused or cancelled project lets loaded workers finish unloading.
- In five ordinary island campaigns, five of the 15 nations unlocked rail engineering. The same starts previously produced none. No railway opened in those campaigns.

## 0.11.251 · Grain purchases under fog

- Buyers now compare only known locations and their own trading records. A hidden capital no longer changes which government receives a request.
- Blocked or recently refused suppliers no longer crowd out other contacts. Buyers wait for a reply or an initial delivery before pursuing additional routine orders. Emergency bulk purchases keep their existing limits.

## 0.11.250 · Keep trading permits in step with contracts

- Embassies show when a permit runs out before an iron or grain agreement. The buyer can offer an extension or propose new access after a lapse. The seller can accept, decline or counter.
- AI buyers check recent deliveries, diplomatic relations and affordability before seeking more time. Commercial access covers road, rail and sea deliveries. Military borders stay under separate control.
- Added a playable campaign branch and a test covering renewal, refusal, cancellation, counteroffers, expiry and reload.

## 0.11.249 · Mossfield campaign and release checks

- Updated the campaign report, orders, 160 daily entries and screenshots using the current Windows game. Aurelia accepted peace on day 114, restored full meals on day 125 and won with 88 residents on day 160.
- Verified the alternative player orders and compatibility with the long-running campaigns.

## 0.11.248 · Remappable control groups

- Open Keyboard shortcuts → Control groups to change any of the nine keys. The editor checks for conflicts with commands, panels and speed controls. Existing preferences keep the original number keys.
- Classic speeds still use 1–4. Hold Alt with one of those keys to recall its group. Ctrl replaces the group and Shift adds selected units. The HUD now gives the correct hint for both layouts.
- Updated the local Windows game with releases 0.11.244 through 0.11.248.

## 0.11.247 · Governors and family languages

- A change between appointments and elections or a change in term length triggers fresh local selection. Towns show when the governor took office and when that term ends.
- Families can pass on languages learned abroad after returning home. A pupil who speaks the town language can learn another from a resident parent over time, keeping their existing culture and faith.
- The citizen register shows progress and explains interruptions such as hunger or a family member travelling.

## 0.11.246 · Building and keeping an export railway

- AI sellers consider other staffed stations when their first choice is unsuitable. They check access time, fuel, food, the buyer's ability to pay and the cost of both track and locomotive before investing.
- Commercial lines can receive paid maintenance. A crew's regular rest day no longer prevents an investment review indefinitely. Closures and lost access still stop shipments.
- Railways now lists shipment size, net price and days left for each export agreement. It flags access permits that run out first.

## 0.11.245 · Supply on the march

- Automatic carriers and replacement troops follow a company that moves away from its old position. A column can meet its food delivery on the road. Manual orders take priority.
- Long supply routes now stagger small top-ups and allow an extra shift inside staffing limits. A short pause in administration lets a loaded runner resume with the remaining food if still available.
- Open a company's supply panel to see the next runner, cargo and estimated arrival relative to mealtime. **Locate carrier** follows the delivery on the map.

## 0.11.244 · Relief of an occupied ally

- A defensive ally or federation partner can now come to an occupied town's aid after the war has begun. Open the ally’s embassy, choose **Relieve**, and confirm. Your army stays under your command.
- AI governments require a visible occupation, a valid pact, a route, a home guard, funds and supplies. They can seek mediation and warn the occupier before sending a relief column. A withdrawal or settlement can avert the intervention.
- Occupiers can select their garrison or recall idle guards from the warning. Existing manual orders and companies remain yours to control.

## 0.11.243 · Diplomatic restraint in established worlds

- Added a campaign check for quiet borders. Run `--review-borders path-to-save` with the simulation checks to read a disposable copy of a campaign and see known border pressure, reserves, isolated towns and the decisions due that day. The saved clock and file remain unchanged.
- The six autonomous campaigns now report declarations and regular AI assessments for days 95–120 separately. The investigation found no new declarations in that window. Diplomacy rules stay unchanged.

## 0.11.242 · International rail service

- Export trains confirm that both crews are on duty and allow for incoming freight before taking fuel. If a crew goes on break or the receiving depot fills after departure, the train waits for up to one day. A closed line or revoked permit still sends unpaid cargo home.
- The Railways panel explains blocked departures, shows recent international deliveries and tells you if a line cannot reopen. Local freight and other carriers can still serve the agreement when the railway is unavailable.

## 0.11.241 · Passengers during a territorial transfer

- If a transfer of territory changes who owns your family’s transport or their reserved home, the old booking is cancelled before boarding. Passengers already at sea remain together on the transport, keep their provisions and seek a friendly port.
- The former home reservation is released immediately. A closed home port leaves the passengers visible in **Overview → Journeys** until they can land.

## 0.11.240 · Allied decisions and wartime accounts

- Open the enemy embassy as a defensive ally to see how many meals your nation served, its available gold and whether the war is straining your reserves. This assessment leaves the timing of a truce up to you.
- Leaving a war now closes your share of the income comparison even while the original parties keep fighting. Your next war starts from current receipts. Concurrent fronts still share one baseline and earlier costs remain in the history.
- The coalition observer reports why allies stay in wars and counts each departing ally separately.

## 0.11.239 · The founding of Mossfield and manual orders

- Updated the [playable campaign walkthrough](Docs/Campaign/README.md), six Windows screenshots, exact orders and daily reports. Follow a supply detour, a peace offer, the day-123 food crisis and the recovery through victory.
- A second day-99 branch checks a manual housing order, a held worker and one scout through two years of daily reloads. Run `--campaign-overrides` with the output folder from `--campaign-story`.
- The service register now uses singular and plural service days correctly. The render checker can verify an exact borderless viewport with `--capture-size=1920x1080`. Player display preferences are preserved.

## 0.11.238 · Emergency grain through floods

- Emergency grain carriers can divert to another open depot in the promised settlement. If none can receive the cargo, the original carrier waits with the grain and retries. A flooded approach no longer ends a loaded relief trip.
- The Embassy shows when a pledge is waiting for freight access, in transit, waiting for a depot or delivered. The two parties can follow progress without exposing a foreign carrier's position.
- Dispatch checks available stores and free workers, preserves queued orders and still supports trains and cargo ships.

## 0.11.237 · Fixed service and veterans’ pay

- The National council can introduce one-year service terms for new military graduates. Existing soldiers keep their original commitments. A term remains valid after the recruitment law expires.
- **Companies → Service register** shows each soldier's service, release date, any delay and links to their location or biography. At peace, soldiers completing a term return to civilian life once stationary on friendly soil and out of combat. They must wait three days before re-enlisting.
- A separate veterans’ pay bill funds a discharge award of three base wages for 12 days of service since the previous award. The payroll reserve comes first. Deserters receive no award.

## 0.11.236 · Tax relief, industrial safeguards and refugee reception

- Three new proposals appear in the National council. The agenda scrolls on smaller screens. Each bill needs a sponsor, a winning vote and money at decision time.
- Wage tax relief halves the tax collected for ten days. You can still move the slider. The latest posted rate applies when relief ends.
- Industrial safeguards raise the pay of workers at active factories by 15% and halve their exposure to pollution. Nearby homes still need cleaner air.
- Refugee reception offers a one-time grant of two base wages to a displaced adult on arrival. It protects the next payroll and defence reserve.

## 0.11.235 · Community interpreters and further language study

- Settlers who move again can learn another local language while keeping their origin, adopted identity and previous languages.
- **Town details → Community life** identifies interpreters at staffed language classes. A bilingual volunteer can help one other learner each day. Household mentoring still works separately.
- The local and national census, life stories, private chronicle and archived records show what residents have learned.

## 0.11.234 · Replacements by role

- Companies can train an available replacement while another role is waiting for resources. For example, missing iron will no longer hold up archers.
- **Manage → Review replacements** shows the active, training, travelling and missing soldiers of each type, the next order's cost and any blockers. Use **Train one** to request a replacement while automatic orders are off. Staffing and freight links help resolve shortages.
- The alternate barracks can take requests when the primary is unavailable. Recruitment checks the daily budget, civilian reserve, current vacancies and the route to the barracks before payment.

## 0.11.233 · Choose a house plot

- Housing drafts mark each sampled house with a ready symbol or an amber cross. Readiness checks materials and a worker route for each option. Bed estimates respect the zone limit.
- Open **Housing → Survey plots**, pick a numbered location and select **Build here** to order one house there. The order rechecks the ground, limit, stock and available crew. Your Auto housing setting stays unchanged.
- A free worker with a route can take the job even if the first workers in the list cannot reach it.

## 0.11.232 · Company supply through threatened territory

- In company supply, use **Review supply route** to see the food available after reservations, the soldier most in need and the estimated walk. **Trace plan** marks the route on the map until you change selection.
- Automatic carriers can take a detour around visible enemy soldiers or towers, including enemies spotted during a delivery. If the only road through is exposed, a warning suggests an escort. Your manual orders stay in force.
- Supply searches now check beyond nearby inaccessible depots. This also helps recruits find their first meal and returning troops reach food.

## 0.11.231 · Rebuilding a displaced government

- **Overview → Restore seat** and **Campaign results** now show the cost, site and staffing of a replacement government. A staffed settlement can rebuild from houses and specialist depots after losing the last general store. Your construction settings still control staffing.
- Displaced AI governments check food, supplies, routes and enemy presence. They can move spare labour to quarries or camps and pay for a Civic Office in an inhabited town. A new Town Hall can also house displaced people.
- In national stock mode, a surviving specialist depot can receive its own material when all general storage is gone. A restored government’s Civic Office counts towards survival and control of strategic centres.

## 0.11.230 · Defensive calls and separate truces

- War declarations establish diplomatic contact for participants under fog. Allies receive a private call and an **Overview → War details** link. Attacking a defensive ally requires a breach decision.
- **Embassy → Separate truce** lets an intervening ally and the attacker negotiate withdrawal, duration and a one-time payment. The original parties keep fighting. Withdrawing ends the defensive alliance and hurts trust.
- Protectors cannot leave a protected country this way. Occupation and overlapping conflicts can block withdrawal. AI allies facing food shortages or prolonged war and low funds may ask for a way out.

## 0.11.229 · Households in transit

- **Overview → Journeys** groups travellers by household, shows their destination, reserved beds and the lowest food supply, and puts trips needing help first. Locate people on foot, by train or aboard a ship.
- **Housing** counts incoming and departing residents when planning beds. A domestic move within the same town counts once. Incoming foreign reservations show a total without revealing the travellers.
- Bring a stopped, crewed cargo ship with food within 6 m of a family transport. **Journeys** can transfer food from its hold, sharing scarce provisions among the lowest packs first. Contracted cargo remains protected.

## 0.11.228 · Evacuation by sea

- Families fleeing a siege or returning home can walk to a dock, board an idle troop transport together and walk to their reserved beds after landing. Longer passages pack more food from real stores. A shared depot cannot count provisions twice.
- Open **Fleet** to locate a crossing, check food, cancel boarding or recall a family. Closed ports can force diversion or a wait offshore. Bring another fully crewed empty transport within 6 m to take over from a crewless ship.
- Domestic automation can use empty transports. Player orders are still required for international moves. A foreign landing needs passage rights and a charted port.

## 0.11.227 · Rail freight timetables

- Open Railways → Timetable on a domestic train. Set its freight priority, days between loaded departures, origin reserve and destination target. Pause new freight without cancelling loaded trips or passenger service.
- Priority affects contention for shared track. Waiting time eventually outweighs even an urgent request. Inbound carts and trains both count toward the stock target.
- Review fuel at both stations, time until the next load and the five most recent deliveries. Existing trains keep continuous service unless you change their timetable.
- The installed Windows build includes the evacuation, field supply, freight, siege, homecoming, automation and victory changes from 0.11.218–0.11.227. Housing controls passed at three interface scales. The national overview passed selection and acknowledgement checks with 500 companies.

## 0.11.226 · Campaign results and closing events

- Campaign endings now keep each nation's score, survival status, population, qualifying streak and up to four witnessed events at the deciding tick. Open a report or the historical atlas directly from the end screen.
- Use Live conditions and Deciding day to compare the ongoing game with the result after continuing. Older campaigns without an archived result clearly label their live figures.
- Restricted observers and statistics exports no longer receive rival private victory figures. Ending a game no longer unlocks unrelated battle details.

## 0.11.225 · Domestic evacuation controls

- Search for “shelter” in Overview → Automation. Enable evacuation and return independently, then let each town follow the national setting, allow a task or block it. Both default off for players.
- Delegated travel stays within your borders. It respects manual orders, crew locks, staffing minimums, the last farmer or trainer and the global pause. Individual movements abroad still require a direct order.
- Read the last decision in the town's automation controls. A paused administration keeps your settings and lets journeys already underway finish.

## 0.11.224 · Returning after a siege

- Sheltered households remember the town they fled. Open Overview → Return home to review family members, savings, travel food and the receiving town's offer. Foreign street addresses stay private.
- Families can return together once roads are safe and the town has beds and food. Trips abroad require permission in the return direction. A renewed siege or lost passage releases the booking and triggers a search for shelter.
- Computer nations check for safe returns after three days. They respect paused administration, active orders and protected duties.

## 0.11.223 · Scorched earth and siege recovery

- During a siege, the defending player can review an owned farm, workshop or depot in Town details → Scorched earth. A separate confirmation shows inventory, jobs, civilians and the diplomatic cost. Cancelling leaves the town unchanged.
- The site becomes a ruin. Local stock is lost once and shipments already on the road survive. Workers lose their jobs, civilians lose happiness, and the besieger and foreign witnesses lose trust.
- Rebuild the ruin to reduce the loyalty penalty by three quarters. It fades over 12 days. The town report links visible ruins to rebuilding.

## 0.11.222 · Freight routes and escorts

- Give a worker up to six recurring shipments with a resource, reserve, target and priority for each. Urgent deliveries run first. Equal priorities take turns. Carriers skip empty sources, inaccessible stops and full receivers.
- Open Freight → Active routes to check traffic, guards, the last five deliveries and expected time to the next depot. Select soldiers first to assign an escort, or trace a driver on the map to see their route and visible threats.
- End a loaded route after its last delivery. Ownership changes preserve goods already picked up.

## 0.11.221 · Horse carts and supply teams

- In a local inventory campaign, select workers and open Freight to allow hired horse carts. One driver moves up to 28 units before research bonuses. A team costs 2 gold, including fodder, only when the load exceeds pack capacity.
- In Companies → Supply you can also authorise larger food shipments. This protects the company's treasury reserve. Automated nations can hire teams with surplus gold.
- Look for the horse, moving legs, rolling wheels, strapped goods and national colours. Carts gain speed on paving and lose speed off road. They can be escorted and lost. A dead driver's cargo stays out of stock.

## 0.11.220 · Field equipment and ammunition

- In local inventory campaigns archers start with 24 arrows. After the last shot they draw a sidearm and can only fight in close quarters. Weapons wear with use.
- Bring troops to a supply depot, or send a company carrier with wood, iron or tools. Company supply runs prioritise meals, use physical stock and track lost equipment separately.
- **Companies → Supply** and **Overview** identify worn kits and empty quivers. Find the affected soldier, check incoming supplies or trace missing materials.

## 0.11.219 · Residents and loyalty

- **Town details → Residents and loyalty** plots a year of meal coverage and loyalty. Check employment, the strongest penalty, completed moves and the biographies of residents still on the road.
- Compare the town and national censuses by birthplace, cultural identity and affiliation. Overview links local shortages and low loyalty to the affected town.
- In Communities campaigns with local stores, governors and loyalty now respond to the meals delivered to their own residents.

## 0.11.218 · Shelter during a siege

- Open **Overview → Evacuate** or **Town details → Civilian evacuation** to review households, available shelter and travel provisions. Families with children appear first. AI governments can arrange departures for their own residents.
- Refugees prefer a reachable home in their own country. Routes avoid visible attackers. Food, beds, work, relatives and the cost of travel help decide where to go.
- Travellers wait for their family before settling. If the border closes, they can look for a safe home together. Displaced households retain their identities and can draw emergency meals from nearby stores.

## 0.11.217 · Review household moves

- **Embassy → Resettle household** lets you choose which eligible family will leave. Review their names, jobs, hunger, savings, food cost and housing before confirming.
- Check household accounts and return to your selection. If the host has yet to grant passage, review military access terms without sending an offer.
- A new order, closed route, change in the family, lost bed or missing food can block the move. Nobody else leaves in their place. Cancelling leaves jobs, stores and homes unchanged.

## 0.11.216 · Family histories across borders

- In **Chronicle → Citizen register**, filter by **Emigrated** or **Immigrated**. A household that turns back keeps its live records. A completed move preserves the family's last local information without revealing private changes abroad.
- Biographies in Living communities show birthplace, culture and affiliation. Open a deceased relative's family tree to see where their savings went and visit an heir's biography.
- Campaign statistics and exports now separate births, starvation deaths, immigration and emigration. A move between countries leaves the world population unchanged.
- Existing saves begin collecting the new migration and identity records as people move or die.

## 0.11.215 · Community life

- Open **Towns → Details → Community life** to see who is learning the local language, how long it may take and who needs help. Schedule classes or check meeting house staffing from the report.
- Residents can learn from a fluent adult in their household. Staffed markets also offer practice after a day of trade. Residents keep their original cultural identity.
- Community events now lead to individual biographies and appear in their personal timelines.

## 0.11.214 · Workforce roster

- Open **Workforce** from Overview or Automation, or choose **View people** beside an occupation. The Staffing panel lists the crew at a specific site.
- Search names, citizen IDs, jobs, workplaces and towns. Filter by held workers, free workers, cargo or queued orders. Select every matching free worker on the map without interrupting jobs.
- Return finished holds to automation in one confirmed action. Loaded workers, active routes, recruits and pending orders stay protected. Paused automation stays paused.

## 0.11.213 · Unloading crops at busy depots

- After eight days without rest, an AI farmer blocked at a depot can unload at the adjacent spot in the same row if the way is clear. They keep their cargo until they reach the same depot. Player orders are unchanged.
- Added an optional [crowd test with extra food storage](PERFORMANCE.md). The daily log now distinguishes full stores, field workers, loads still on the road and adults who have yet to rest.
- The local inventory campaign reached day 1,494. All 20 nations served full meals throughout the 12-day segment. All daily comparisons and the fresh library import matched.

## 0.11.212 · Routing after a construction surge

- When hundreds of routes need updating at once, the game can process up to 48 per tick. Ordinary queues keep the 12-route limit. Manual orders and deliveries retain priority, and older requests still get their turn.
- In the [50,000-person test](PERFORMANCE.md), the oldest wait fell from 358 to 96 ticks. The run finished with no pending requests and 55 completed buildings. The median tick took longer.
- [Year 1,066](Docs/Endurance/README.md) and local day 1,482 passed all 36 daily reload comparisons. The Windows game can open the new local archive with `Explore Year 1066.cmd`.

## 0.11.211 · Construction in crowded capitals

- When an entire site has stopped building, an idle AI worker already within reach can take a blocked crew member's place. Governments can do this once a day. A builder heading home keeps their route. The site still needs its usual supplies and construction time.
- With the same crowded starts, AI nations finished 40 buildings at 25,000 residents and 55 at 50,000, up from zero in each case. Construction also caused [longer route queues](PERFORMANCE.md).
- Local day 1,470 passed all 12 daily reload checks with 6,420 residents and full meals in every nation.

## 0.11.210 · Long campaign diagnostics

- The campaign runner can stream a daily `--soak-log` to show delays, workloads, food, memory and checkpoint costs as the game runs.
- [Five headless tests](PERFORMANCE.md) completed 18 verified rotating writes. The mature world finished six buildings and served full meals. The 25,000 and 50,000 stress starts finished no construction, despite having no pending route requests.
- Local day 1,458 matched the independent performance run after 26 daily save checks. All 20 nations served full meals, and two new settlements formed.

## 0.11.209 · A way home before war

- Governments name the isolated town when requesting military access. They respect withdrawal grace and check the town's route to the capital again before escalating. Restoring a route or renewing the treaty can end the dispute. A different settlement cannot inherit a new demand's deadline.
- An embassy demand can now locate your gate, watchtower or iron mine. Inspecting a building leaves its orders and gate permissions alone.
- [Year 1,065](Docs/Endurance/README.md) reached 7,036 people. All 20 nations retained sovereignty and served full meals in both the national campaign and the separate local campaign through day 1,432.

## 0.11.208 · Faster food access checks

- Food relief can reuse a route checked during meal service when one depot still has enough unreserved food. Courtyard searches skip routes that could never reach the store in range, even at the fastest road speed.
- [Four paired trials](PERFORMANCE.md) cut the median worst day transition from 142 to 108 ms. All eight saves matched. Total runtime and p99 tick medians rose slightly.

## 0.11.207 · Freight queues

- Delayed AI relief and shop deliveries can walk around a long queue and unload at another service position in their assigned column at the receiving building. The carrier still needs a clear path and normal unloading range. Player commands, exports and treaty shipments retain their original rules.
- Two delayed shipments in the local campaign arrived on day 1,409. The same food and textiles arrived on days 1,412 and 1,418 in the comparison run.
- [Year 1,064](Docs/Endurance/README.md) and local day 1,420 passed daily reload and fresh library checks. The long campaign has 6,978 residents and all 20 nations remain sovereign.

## 0.11.206 · Getting home after a move

- A worker long overdue for rest can correct an automatic route that still points to a former address. Idle AI guards can also open a way through a packed workplace. Manual orders, company posts and cargo keep their destinations.
- The [six diplomacy campaigns](IMPLEMENTATION_STATUS.md#peacetime-follow-up) now cover 365 elapsed days each. Campaign profiling counts fresh strategic conflict reviews so the reasons for peace and escalation can be compared.
- All 20 nations served full meals in [year 1,063](Docs/Endurance/README.md) and in the separate local supply campaign through day 1,408. Both archives passed daily reload comparisons and fresh campaign library checks.

## 0.11.205 · Defence commitments before war

- **Nations → Embassy → Declare war** now lists known defence partners, their flags and the agreements you would break. Expired terms drop out. With fog enabled, uncontacted allies can still join the defence without being named in advance.
- AI governments now use the same contact check. They compare visible strength with recent intelligence for each known partner and avoid counting a reported force twice.
- The [six campaign comparisons](IMPLEMENTATION_STATUS.md#early-coalitions) matched their previous final saves. Targeted disputes also tested hidden commitments and newly delivered intelligence.

## 0.11.204 · Neighbourhood food deliveries

- AI towns can dispatch idle workers to deliver surplus to a neighbourhood facing a short meal. They use existing freight routes and carry the food in person. Each donor keeps a reserve and each destination accepts one assignment at a time.
- The day 1,348 replay served all meals for 24 days. In the next window, Ravenford still had four short days and no starvation deaths. [The tracker](IMPLEMENTATION_STATUS.md) records the controls and remaining issues.
- The [national campaign](Docs/Endurance/README.md) reached year 1,062 with 6,948 people and full meals for all 20 nations.

## 0.11.203 · Shared food stores

- Several households can now switch public meal allocations in sequence when one home cannot reach a stocked store. Each family still needs a real route, purchases remain final and construction reservations stay protected.
- Replaying days 1,337–1,348 restored full meals in Ravenford. Continuing the original save through day 1,372 reduced short-meal days from 11 to three. The remaining shortages need real deliveries.
- [Six new hands-off campaigns](IMPLEMENTATION_STATUS.md#early-coalitions) recorded how often AI nations went to war and called allies with and without fog of war.

## 0.11.202 · Homes near work

- AI towns pursuing settlement or trade can now improve full homes near jobs where several workers have repeatedly missed rest. They check for reachable vacancies, builders and materials first. They protect payroll, food, planned arrivals and existing work.
- When an upgrade finishes, eligible commuters who have waited longest get first choice of the extra beds. They keep their jobs and walk from their actual positions. Their previous beds open up for others.
- Player housing controls and manual orders are unchanged. Both inventory modes passed construction, reservation and mid-project save tests.
- The [year 1,061 replay](Docs/Endurance/README.md) completed 28 housing upgrades. National overdue journeys fell from 169 to 147 against the control. The local campaign saw four more overdue journeys and the same two short meals in Ravenford.

## 0.11.201 · Market purchases and first contact

- Citizens reuse a buyer list during a market visit. Shared homes still pay separately for each household, with the same spending order, stock reservations and receipts.
- Fog of war now skips redundant first-contact checks after two nations meet. Individual scouts, soldiers and ships still need line of sight to detect a unit.
- In [four matched pairs](PERFORMANCE.md), visibility took 11% less time and simulation allocations fell by 11.6 MB over eight days. The slowest 1% of ticks remain an open performance issue.

## 0.11.200 · Clearing crowded guard posts

- Independent AI guards caught between homes or workshops can take a clear route around the crowd. A free sentry can step aside when its neighbour has no way out. Carriers, recruits and workers retain priority.
- All six guards stuck in the comparison runs reached guard duty. The [national campaign](Docs/Endurance/README.md) reached year 1,060. The local supply campaign reached day 1,336. Every nation served full meals in both runs.

## 0.11.199 · Government dropdown

- Fixed the government list appearing as a thin vertical line in the nation designer. You can scroll through all 144 governments or filter the list and choose a result with the mouse or keyboard.

## 0.11.198 · Governments and signature traits

- Choose from [144 governments in 14 categories](Docs/Governments.md), up from 36. Lead a Medical College, Thieves' Guild, Dragon Court, Naval Arsenal, Game Studio or one of 103 other new governments.
- Every government now has four signatures. Each has at least two benefits and a drawback. Keep the two trait slots and mix in shared traditions, or take two signatures for a government bonus. For example, the Pirate Republic can combine Prize Crews and Smuggler Coves to sail 18% faster.
- Specialties now affect individual jobs and units. Improve field harvests or wild foraging, choose which materials to extract faster, train a stronger infantry line or focus on archers. Other choices affect healing, research, workshops, construction, repairs, scouting, hauling and fleets.
- Search the [nation designer](Docs/Governments.png) for a leader title, succession rule, trait or effect. **Roll** picks from the filtered governments. **Roll pair** picks two signatures. Hover to check trade-offs and see active bonuses in **Nations** during play.
- Teachers and researchers, food workers, or builders and artisans can elect leaders and vote in council. Some governments name a champion based on experience and service.
- Old saves and presets retain their selections and flags. Existing signatures gain the revised effects and eligible pairs receive their bonus. New generated rosters can differ from older versions for the same seed.

## 0.11.197 · Market streets and lamplight

- See the [new sights and the housing preview](Docs/Graphics/README.md). Lanterns now light the town hall, watchtowers, markets and gates. The light follows rotated gateposts and fades across sloping ground. Reduced motion stops the flicker.
- Find markets by their striped awnings and produce counters. Houses have shutters, flowers and rain barrels. Town halls carry patterned banners. Crates are stacked clear of warehouse doors and several flagpoles now clear their roofs.
- Dirt and gravel have finer surface texture. Cobblestones, paved avenues and decorated boulevards have different stone sizes and joints, including at intersections and building approaches.
- Piers have a wider landing, mooring posts and rope rails. Waves break up into foam over the shallows. Inland, look for meadow flowers and mineral veins in stone and iron deposits.
- The Windows build includes the live housing rectangle and the new sound mix from 0.11.195 and 0.11.196. Campaigns, checkpoints and nation presets keep their existing formats.
- [Three paired Windows tests](PERFORMANCE.md) varied widely. Median FPS fell from 86 to 80 in the battle and from 81 to 64 in the large city. The new build finished each run without pending simulation ticks or saves.

## 0.11.196 · Sounds of the settlement

- Added 33 effects and ambience recordings. Boots land differently on roads and open ground. Detailed workers split logs, break stone, chip iron, cut crops and hammer timber in time with their tools. Deliveries and finished buildings have distinct cues.
- Swords, shields, mail, knives, bows and arrow impacts have additional takes. Nearby sounds vary independently. Background sound softens during spoken replies.
- Move from a meadow through town to the coast to hear the mix change. Night brings insects in place of birds and daytime village activity.
- Paper opens when you pick Housing area. Listen for the corner pin, the seal on a saved district and a softer cancellation. Placing buildings has its own cue.
- **Menu → Sound mix** has separate levels for effects, ambience, voices and music. Preview the mix, cancel or save it for future sessions. Existing mute controls remain available.

## 0.11.195 · A clearer housing rectangle

- Drag in either direction to draw a bright, filled rectangle with four marked corners above trees and roofs. The floating label shows the size and estimated beds. Individual house icons mark sample sites.
- Mint shows potential plots, amber means the boundary fits but the sample found no plots, and red marks a blocked release or a zone smaller than 8 × 8 metres. Previously saved outlines use dashes.
- The pointer position used during a drag now comes from the input events. Saving a district briefly confirms the exact footprint. Releasing over a panel still cancels the drag.

## 0.11.194 · Towns, countryside and character animation

- Walk through a [before and after gallery](Docs/Graphics/README.md) with short clips captured in SOVEREIGN. New player campaigns open three zoom steps closer to the capital. Existing saves and spectator starts keep their camera setup.
- Roof tiles, masonry, wood grain, stairways, doors, belfries and leaded windows give towns more depth. Lamplight spills out at night. Connecting walls have stone courses and battlements.
- Woodland has layered boughs and clustered crowns. Ground cover moves in the wind, paths wear through the grass around entrances, wheat bends above the furrows and sheep graze. Visible farms and pastures clear the trees inside their plots.
- Waves break along the shore. Ships have shaped hulls, rigging, billowing canvas and a wake that follows the stern under way.
- Walkers take even steps between simulation updates, plant their boots, lean into turns and slow into a stop. Workers swing tools at different times and kick up small puffs of dust. Troops wear shaped armour, bracers and folding cloaks. Archers reach for an arrow, infantry alternate cuts and the blade trail follows the actual swing up close.
- High and Ultra building detail enable 2× edge smoothing. Woodland is drawn in sections and uses simpler shapes when zoomed well out. Reduced motion and lower effects settings remain available. [Performance measurements](PERFORMANCE.md) include the cost of the extra detail.

## 0.11.193 · The last few metres to a guard post and year 1,059

- Independent guards on short, obstructed approaches can now look for a clear way around the crowd across the full posting area. They still walk to the assigned post. Seven of the eleven soldiers under observation got there, including the flag bearer outside barracks 687.
- [Year 1,059](Docs/Endurance/README.md) and local-supply day 1,324 passed the archive checks. All 20 nations remained sovereign in both worlds. From year 1,048 and local day 1,168 these runs covered 420 daily reload comparisons. The national campaign served every meal. Halcyon still had brief shortages in the separate local world.

## 0.11.192 · Standing down after a ration pickup

- An independent AI soldier who has filled their pack can guard the spot where they picked up food. Older saves can clear a lingering order to an occupied pickup point when the soldier receives food there again. Normal stock, reach and access checks apply.
- Seven of 13 tracked local-supply soldiers ended the same 12 days on guard duty, up from one. Halcyon still had a shortfall on day 1,310.
- Updated the [playable example](Docs/Campaign/README.md) with the new orders, results and six Windows screenshots. Peace came on day 117. Aurelia won on day 160 with 262.4 points.

## 0.11.191 · Guards reaching their posts and year 1,058

- Independent AI guards can walk around a crowd at a barracks when repeated sidesteps have left a long zigzag. The assigned post stays the same. Player orders, companies and deployment routes keep their existing handling.
- The campaign report now distinguishes uninterrupted marches from guard duty and records actual distance walked. Four of six soldiers stuck in the previous year reached their posts during the replay.
- The new [year 1,058 checkpoint](Docs/Endurance/README.md) is available locally alongside the earlier saves. The separate local-supply world reached day 1,300.

## 0.11.190 · Moving-camera performance tests

- Added `-MovingCrowds` to the Windows scale script. It runs all eight camera phases with daily autosaves and pointer probes at all four population sizes. Reports now separate frames with day changes and count stalls, queued saves and sampled memory.
- The mature 5,074-person world ran at a median 95.10 FPS at 3.997×. The 50,000-person synthetic world reached 59.60 FPS at 0.993× in Strategic spectator. Its slowest frame took 309 ms. [Full timings and limitations](PERFORMANCE.md).

## 0.11.189 · Passage through crowded neighbourhoods and year 1,057

- Guards at a crowded barracks can step aside sooner for a resident who has missed a year of rest. Idle neighbours can also make room for a carrier stuck with the same freight for a year. They still need a clear, safe step. Company orders and player commands remain in place.
- The 20-nation campaign has reached year 1,057. All five tracked civilian commuters rested. In the local campaign the delayed textile carrier finished the trip and rested.

## 0.11.188 · Reopen idle quarries and lumber camps

- A computer government facing a year of overcrowding can send one spare worker to an empty quarry or lumber camp if it lacks the material for another house. The worker still has to reach the resource, harvest it and deliver it.
- All five towns that had been overcrowded for more than 280 days housed everyone within 48 more days. Their unchanged counterparts still had no stone.
- Updated [Tess Moor’s campaign](Docs/Campaign/README.md), including its logs and six screenshots. Crimson March declined peace on day 117 and signed four days later. Aurelia won at 261.7 points.

## 0.11.187 · Food for offshore homes and year 1,056

- Computer nations with local inventories can send food back to an established island in a crewed cargo ship. They protect home reserves, arrange a haul to the departure pier if needed, avoid sighted patrols and bring surplus cargo back. Ships under player control still sail on the player's orders.
- Haulers skip unreachable depots across water. In one congested 24-day replay, the change eliminated 708 failed delivery route searches while preserving the entire final save.
- Replayed five 365-day island campaigns. Fourteen deliveries reached homes on two maps. A previously stranded group of eight saw its nation go from 17 days of short meals in a 24-day continuation to two.

## 0.11.186 · National accounts for long campaigns

- Each checkpoint now shows how each treasury changed, how much went to wages and military upkeep, how much came from tax and outside sales, and how often payday fell short.
- A regression test moves equal amounts in opposite directions without booking them. The world total balances while the two individual audits flag both discrepancies.

## 0.11.185 · A treasury statement in every campaign

- Open [**Pause → Treasury**](Docs/treasury.png) to check how much gold came in, how much went out and what changed since the last daily review. See wages, tax, military upkeep and outside customers side by side.
- Switch to households, supply or currency accounts and return to the same nation. Spectators can compare treasuries. Standard campaigns keep their existing Households shortcut.
- Older saves keep their gold and existing totals. If past payroll detail is unavailable, the first new daily review fills it in.
- Verified the national campaign through year 1,055 and the separate local inventory campaign through day 1,264.

## 0.11.184 · Clearer walks home and keyboard labels

- Idle residents of AI towns can make room for an exhausted worker passing another house. They keep their own manual orders, queued tasks, work and cargo.
- **Keyboard shortcuts**, HUD labels, control group tips and key conflicts now show the active keyboard’s printed characters where supported. Saved bindings keep their positions.
- Reached year 1,054 and local day 1,252. Three 1080p Ultra trials on the separate mature save averaged 89.34 FPS in the median run at 3.992×. The worst frame still took 189 ms.

## 0.11.183 · Daily market and housing checks

- Maintenance, trade, meals and housing now share one list of each nation's buildings during the daily review. Ownership, orders and inventory are rechecked each day.
- In paired trials this reduced the daily economy stage by 18% nationally and 16% locally. Overall simulation time fell about 1–2%. Long frames remain under investigation.

## 0.11.182 · Safer harbour approaches and faster rescue

- AI nations check the view from a harbour approach before calling soldiers to the docks. They can plan around a headland and reconsider the crossing if a patrol cuts them off.
- A raiding party can withdraw from concentrated fire before landing. After landing, the AI checks casualties every second. It starts picking up survivors as soon as it orders a withdrawal.
- Manual raids still follow your orders. Fog, patrols, beach access, rations and rescue limits still apply.

## 0.11.181 · Room to land

- Troops now disembark together on separate patches of accessible shoreline. If there is too little room, the party stays aboard.
- Landing parties favour positions shielded from visible enemy guards and towers. **Fleet** shows nearby threats at a hostile port. A manual **Raid port** order keeps the ship in place. AI transports may sail once to a better approach.
- Verified the original campaign through year 1,053 and the local supply campaign through day 1,228.

## 0.11.180 · Fewer workforce scans

- Staffing and housing now reuse the same pass that counts residents, beds, work crews and available buildings. The review keeps citizen order and cross-border bed reservations.
- In [matched 20-nation tests](PERFORMANCE.md), workforce review time fell 37% nationally and 42% locally. Total simulation time rose about 3% nationally and fell about 6% locally. Both full campaign replays reproduced the previous saves byte for byte.

## 0.11.179 · The cost of war

- Open an opponent’s **Embassy** to see your military payments, missed upkeep, commercial income shortfall and contribution to war weariness. Financial pressure can bring peace talks forward. Overlapping wars divide one set of costs.
- An older active war begins recording costs at its first observed day close. No gold is deducted by the report.
- In the [campaign replay](Docs/Campaign/README.md), Crimson March offered peace four days earlier. Continued the 20-nation campaigns to year 1,052 and local day 1,216.

## 0.11.178 · Clearing crowded entrances

- Residents who have spent a year trying to get home can walk around the building or find a free spot by the shared door. In computer nations, an idle neighbour or an independent guard can step aside. People still have to walk there.
- An independent guard who reaches an assigned post during a detour can now stop there. Manual orders and company formations keep their paths.
- All ten tracked commuters made it home during the first six days of the comparison. Continued to year 1,051 and local day 1,204. Updated the [day-160 campaign guide](Docs/Campaign/README.md) with the revised delivery times, stock totals and screenshots.

## 0.11.177 · Frontier warnings and year 1,050

- A nation can now warn a neighbour about an armed patrol near a populated town. It needs evidence of a nearby military post and must keep the threat in sight. An agreement or a withdrawal can prevent a war.
- Open the sender’s **Embassy** and choose **Select patrol** or **Recall idle guards**. Independent guards walk home. Companies and soldiers already under orders stay under your control.
- Verified year 1,050 with 6,839 residents and local day 1,192 with 6,348. All 36 daily save comparisons matched.

## 0.11.176 · Faster daily decisions

- Diplomats and councillors now share one count of living residents during the daily review. A settlement transfer immediately retires that count.
- In matched 20-nation trials, treaty and organisation reviews took 76% less time with national stores and 72% less with local stores. Total simulation time fell by less than 1% and about 4% respectively. [See the measurements](PERFORMANCE.md). Both longer campaign replays produced identical saves.

## 0.11.175 · Clearing crowded barracks entrances

- When a delivery worker asks a guard to move but every distant post is occupied, the AI can now look for a safe short step in the same review. It still moves one independent defender at a time, respects manual orders and checks for nearby enemies.
- All five longest-delayed workers at year 1,048 reached home within 13 days. The Windows build includes `Explore Year 1049.cmd`.

## 0.11.174 · Getting deliveries out of a crowd

- A worker who has been carrying goods in a crowd and missed a year of rest can back out and go around the obstruction. This applies to automatic deliveries. Workers still carry the goods to a real receiving point and respect buildings, other people and walking speed.
- All three flagged carriers unloaded and later rested. The [year-1,048 campaign](Docs/Endurance/README.md) and the separate local day-1,168 campaign served full meals. The Windows build includes `Explore Year 1048.cmd`.
- Added [a Windows benchmark](Tests/Measure-Scale.ps1) for real campaigns and progressively larger synthetic crowds. It keeps tests separate from normal saves and records actual resolution, population, speed and frame times.
- The benchmark and housing tests now wait for audio playback to finish shutting down. This wait happens after timing ends.

## 0.11.173 · First meals for new soldiers

- An independent AI recruit who would miss the next meal can finish the walk to a nearby food store as a trainee. Rations still come from real stock. Player orders, company reinforcements and the one-day limit are unchanged.
- Replaying Ravenford’s archer from day 1,132 restored full meals through day 1,144. The [updated player campaign](Docs/Campaign/README.md) finished with the same winner and score, with 84 food imported and eleven deliveries by sea.
- The Windows build includes `Explore Year 1047.cmd`. All 20 nations are present with 6,842 residents.

## 0.11.172 · Faster searches for homes near work

- The daily housing review now checks homes with available beds and immediately offers newly vacant beds to other commuters. Travellers keep their reservations.
- In three matched trials, median settlement review time fell 28% with national stores and 11% with local stores. Overall simulation time changed by less than 1%. The year-1,046 and local day-1,144 saves stayed byte-identical.

## 0.11.171 · Give homebound workers a way past guards

- An independent AI guard blocking a worker’s return can walk a short distance to a clear spot. A guard who needs rations, belongs to a company or has player orders stays on duty. This also protects hungry defenders under the older rule for changing posts.
- All five longest-delayed workers at year 1,045 rested within four days. Previously none reached home in the following year. The local Windows build now includes `Explore Year 1046.cmd`.

## 0.11.170 · Trade before an iron ultimatum

- A country able to mobilise can first ask a trusted supplier for iron. It checks expected domestic supply, dated reports, existing trade rights, sanctions and cost. A shipment from a third country can now resolve an iron demand.
- Local suppliers need commercial access. A worker, train or ship must deliver the cargo for the deal to count. In the [day-160 campaign](Docs/Campaign/README.md), Crimson March obtained passage and bought nine iron from Verdant League. The player's orders and victory score stayed the same.
- Updated the campaign images and [resource supply guide](Docs/resource-supply.png). The separate national campaign reached year 1,045.

## 0.11.169 · Keep barracks entrances clear

- Computer nations can spread an idle garrison around the barracks, leaving guards at the entrance. Only one soldier moves per review. Guards keep player orders, company duties, rally points and supply runs.
- A worker blocked near the last bend on the way to work can now take a real route home after repeatedly missing rest. The worker keeps the job. Manual orders, pending tasks and loaded trips still take priority.
- Year 1,044 had 53 enlistments versus 28 under the previous rules. Fewer civilians went a year without rest, although more crossed the eight-day threshold. The new local launcher is `Explore Year 1044.cmd`.

## 0.11.168 · Find a shortage and restock grain markets

- Choose **Trace** beside a resource in Overview, or **Supply** in Economy or Households. Follow a resource from production to demand. Search for a worker, town or site, show only problems and use **Locate** to go there. The report includes reserved supplies, goods on the road, rail and ship loads, and unfilled orders.
- Computer nations with local stores and currency can send a worker to restock a staffed grain market. They protect food reserves and construction materials and finish loaded trips after a change of government control. In the matched day-1,108 comparison, unfilled grain demand fell from 215 to 154 units. All nations served full meals.
- The separate national campaign reached year 1,043. The local launcher is `Explore Year 1043.cmd`.

## 0.11.167 · Local prices, shopkeepers and booked beds

- Staffed markets register affordable orders they could not fill. Grain and textile prices adjust over several days to local supply, demand, labour and completed freight costs. Check **Economy**, the market inspector and household accounts.
- Staff working at the counter share 3% of completed sales. The money comes from the sale receipts. Free meals and unfunded requests pay no commission.
- Newborns and island settlers respect booked beds. A lost booking sends a resident looking again. Old military reservations are released on the next workforce review.
- [Year 1,042](Docs/Endurance/README.md) and local day 1,096 both served full meals. Resident 109625 reached a replacement house after a long delay.

## 0.11.166 · Establish a separate household

- In a large family, adults who settle in another house can form a new household. Parents with dependants can do the same in a smaller family. A three-day settling period and a visit home are required. Children stay on their parent’s account. No savings, jobs, beds or family ties change hands.
- See **Chronicle → New household** and open a founder’s biography. Household delegates and retail purchases use the new membership. A parent can buy clothes for a child even when the parent already has clothes.
- The [year 1,041 campaign](Docs/Endurance/README.md) went from 37 accounts to 1,096. In the independent local campaign, 4,215 people had recent clothing at day 1,084, compared with 2,953 in the same 12 days on the previous version.

## 0.11.165 · Find a home after overcrowding

- In both inventory modes, people can keep working while they wait for a bed. A housing shortage no longer removes someone from the campaign. See the request or journey in their biography.
- Residents compare actual routes, nearby family, jobs, stocked grain shops and local conditions. Commuters respect booked beds. Recruits finish relocating before they can join a training queue.
- Households seeking refuge can try another home when the first is unreachable. A cancelled border agreement now sends them back during travel.
- [Year 1,040](Docs/Endurance/README.md) reached 6,850 residents. The independent local game reached day 1,072 with 6,302.

## 0.11.164 · Faster food distribution

- Homes can reuse the result of a trip to a nearby food store. New buildings, floodwater and gate permissions still affect access. The game checks prices, reservations and stock for each purchase.
- The two [matched tests](PERFORMANCE.md) spent 32–45% less time on local meal distribution. Saved campaigns were identical in each comparison.
- [Year 1,039](Docs/Endurance/README.md) ended with 6,851 people and 20 sovereign nations. The separate local campaign reached day 1,060.

## 0.11.163 · Open the barracks entrance

- An idle AI defender can make room for the first recruit blocked at a barracks. A few steps around the crowd no longer erase the entire wait. Recruits still need to walk to the door and finish training.
- [Year 1,038](Docs/Endurance/README.md) reached 6,848 people across 20 sovereign nations. All four recruits followed at the two crowded barracks were on guard with no hunger. The separate local campaign reached day 1,048.
- Two [one-minute Windows checks](PERFORMANCE.md) at native 1080p Ultra averaged 76.4 and 62.2 FPS near 4×. Day changes still caused stutters. The slowest frames took 410 and 378 ms.

## 0.11.162 · Follow household spending

- Open **Menu → Households**, or **Economy → Households** with Currency enabled. Search for a resident or use the new **Household** button in their biography.
- See who missed a meal or payday, who needs clothing, and which families spent more than they took home. [Details](Docs/household-budget.png) shows wages, tax, grain, clothing and furnishings. Payments from multiple earners count once. Older campaigns begin reporting at the next review.
- [Year 1,037](Docs/Endurance/README.md) reached 6,849 residents across 20 nations. The separate local-inventory campaign reached day 1,036. All 36 additional daily reload checks matched. The [1080p retest](PERFORMANCE.md) reached 53.6 FPS with about 5,100 people.

## 0.11.161 · Saving long histories

- Saves can reuse completed biographies and historical statistics. New world events and map changes stay separate from the copy being written. Existing checkpoint files and campaign slots remain compatible.
- Copying year 1,036 in memory took 52 ms, down from 148 ms. In a different Windows test with about 5,100 people, median autosave capture including the thumbnail fell from 41.6 to 29.5 ms. Frame rate in those trials also fell from 62.2 to 50.4 FPS. [See the measurements](PERFORMANCE.md) for day changes, long frames and remaining work.

## 0.11.160 · Getting recruits through crowded towns

- AI recruits blocked on the way to their barracks can walk around crowds while keeping their paid place in line. They still need to reach the entrance and complete training. Player orders, sailors and provision runs keep their existing routes.
- In the local campaign, an infantry recruit and a flag bearer finished training the day after the fix. Both were still waiting 12 days later in the earlier build.
- [Year 1,036](Docs/Endurance/README.md) reached 6,847 residents. Thirty of the 40 recruits queued last year are now in uniform. The [fullscreen tests](PERFORMANCE.md) reached 62 FPS at 1080p with about 5,100 people. Larger towns and day changes still cause slow frames.

## 0.11.159 · Less hidden geometry in large towns

- Completed buildings release their stakes, frames, scaffolding and rubble. Construction, upgrades and repairs bring the appropriate models back. The minimap reuses building pixels while updating units, ownership and visibility.
- The Windows game averaged 17.2 FPS on the moving-camera test with 6,210 people, up from 15.7 on .151. Memory fell from 720 to 570 MiB. Some long frames and input delays remain. See [timings](PERFORMANCE.md) and the [guide to diplomacy, trade and refuge](README.md#diplomacy-trade-and-refuge).

## 0.11.158 · Customs at the border

- In **Nations → Embassy → Offer agreement**, choose iron or grain and set an import tariff from 0 to 25%. The [preview](Docs/import-tariff.png) shows the final price. With a four-gold quote and a 15% tariff, the buyer keeps 0.6 and transfers 3.4 to the seller.
- Either side can negotiate the rate. An AI seller considers the net payment and can ask for a smaller deduction. Extensions keep the signed rate. Existing deals stay at zero.
- National stock deliveries, carts, trains and ships settle customs only when the goods arrive. Check the agreement for cumulative duties, the monetary report for yesterday's deductions and the atlas for actual iron prices. Emergency aid remains free.
- [Year 1,035](Docs/Endurance/README.md) passed 24 more daily reload checks.

## 0.11.157 · Recall unsold freight

- A commercial cart checks trade permission while travelling. If the agreement expires, passage closes or the receiving depot is lost, the worker turns back with the unsold goods. Only an actual delivery can charge the buyer.
- For a load delayed eight days, the AI can seek a clear route out of the crowd and ask one idle barracks defender to step aside. Player commands, companies, raids and active objectives keep priority.
- In the 20-nation local campaign, carrier 7081 went home with no sale on the expired agreement. The day 1,012 check found no stationary loads.

## 0.11.156 · Faster wildfire and flood evacuations

- Shelter searches now count incoming residents once and reserve a bed as each traveller sets out. Families from across the border still have their beds when another warning arrives.
- In three matched runs with 6,210 people at the start, the slowest day change averaged 116 ms, down from 224 ms. All six final saves matched. [Measurements and limits](PERFORMANCE.md).

## 0.11.155 · Governments can cross the sea

- A recognised government can seek refuge with a protector, defensive ally or federation partner. **Evacuate leader** uses land when possible. For an island crossing, chart the host port and station an empty troop transport with its full crew at a home harbour. The same option is available to autonomous governments.
- The leader walks to the quay, sails as a passenger and walks to the host seat. Look for the ship in **Fleet** and the leader's progress in the campaign results. You can cancel on foot. Keep a transport at the allied quay for the journey home.
- Restoration or loss of refuge at sea sends the ship back to a safe domestic port. Passengers wait aboard if every quay closes. The crew steers around sighted patrols and survivors need real rescue vessels.
- All 20 nations ate fully in [year 1,034](Docs/Endurance/README.md) and the separate twelve-day test ending on day 1,000.

## 0.11.154 · Food at the farm gate

- Independent AI troops about to miss a meal can take the missing portion of a fresh harvest from an adjacent automatic farmer at a friendly depot. Civilians eat first. The farm must have a two-day reserve and the farmer keeps at least one meal for delivery. Manual orders, company supplies and treaty shipments stay protected.
- The [year 1,033 archive](Docs/Endurance/README.md) passed all 24 daily reload comparisons. [Warm simulation trials](PERFORMANCE.md) on a 6,210-person save took 23% less time and allocated 58% fewer bytes than 0.11.151. Day changes still need work.

## 0.11.153 · Protectorates, vassalage and independence

- Open **Nations → Embassy → Offer agreement**. Offer to defend a neighbour or select **Ask this country to protect us**. Both sides can negotiate the duration. A vassal pays daily tribute and cannot grant military access to third parties. A protectorate controls military access and pays no tribute.
- A protector joins the defence when a subject is attacked. A conflicting pact can prevent intervention, end the guarantee and damage trust. A government change preserves the agreement. Trade and research remain available.
- A subject can **Seek independence**. Its protector can grant release, restore autonomy or explicitly declare war to contest it. An unanswered petition takes effect within four days. **Vassal peace** ends a war only if both original parties sign.
- Computer nations consider guarantees for vulnerable partners. Under fog they need a current military report. Discontent, hardship and unpaid tribute can prompt a petition. [View the Embassy controls](Docs/protection-embassy.png).

## 0.11.152 · Quicker peaceful turns and year 1,032

- Peacetime soldiers still follow orders, patrol, explore and recover from fatigue. Only armies with legal enemies need to search for combat targets. Neutral watchtowers skip the same search.
- Workers share a list of their nation's buildings during each work update. They still check ownership, routes, available space and stock before delivering.
- Six matched local runs reached the exact same save. Mean simulation time fell 18% and allocated bytes fell 57%. The [measurements](PERFORMANCE.md) also show slower day transitions. The [20-nation campaign](Docs/Endurance/README.md) reached year 1,032.

## 0.11.151 · Relief instructors, shared field meals and year 1,031

- When a full barracks has no instructor on duty because the whole crew has been stuck for days, a computer nation can send a rested local around the queue. The original instructor continues home. The new instructor has to arrive before training resumes.
- A soldier returning for food can walk to another free spot at the same door. At mealtime independent AI soldiers can share carried food across a clear path. The donor keeps at least two meals adjusted for exertion. Company supplies, civilian stores and manual orders stay protected.
- Both recruits stuck at Barracks 611 graduated in the replay. All 20 nations had full meals for the 12 days through local day 964. The separate [national campaign](Docs/Endurance/README.md) reached 1,031 complete years. Updated the [player campaign report and screenshots](Docs/Campaign/README.md).

## 0.11.150 · Making room at a crowded depot

- Recruits now measure the distance to the pickup point. After a second in a blocked queue they can look for another opening at that entrance. They still need a clear path, available food and a real walk.
- In a replay starting on day 935, Vela Aster reached the town hall in time for her meal. A different scout missed one meal in the longer campaign. He recovered and all 20 countries had full meals on days 941–952.
- Updated the [160-day player campaign](Docs/Campaign/README.md) with two matching runs, all eight Orchard Watch soldiers home after the withdrawal and a peace deal on day 115.

## 0.11.149 · Counteroffers, renewals and year 1,030

- Choose **Nations → Embassy → Counter** to revise a proposed duration or payment. A live summary shows what you would pay or receive. The other government can accept or decline. Sending a counteroffer replaces the original terms.
- Computer sellers and tribute payers can suggest affordable alternatives. Eligible agreements can be extended before expiry without losing deliveries, payment dates or arrears.
- The [20-nation campaign](Docs/Endurance/README.md) reached 1,030 complete years and 6,837 people. All 24 daily reload checks passed.

## 0.11.148 · Clearing the corner for rations

- When a soldier or trainee stops around the corner from a food depot, they can take a short step onto open ground before making a longer trip. The pickup must have clear access, even if the walk ends slightly short.
- All three Halcyon recruits were serving with food and no hunger by day 928. This continuation matched 36 daily reloads. The [160-day campaign](Docs/Campaign/README.md) has updated final figures and images.

## 0.11.147 · Delivery routes into crowded warehouses

- Automatic local harvests check for a real route before extraction. Haulers can use the same roads, corners and gates as other travellers. If an assigned unloading position is cut off for days, they can walk to an accessible spot at the same entrance.
- Five workers at one quarry delivered their stone and returned home in the day-892 replay. The warehouse received 20.0745 stone and held the remaining 10.6666 on its platform. Player orders and commercial freight keep their own rules.

## 0.11.146 · Faster spectator borders

- World observation skips map rebuilds caused by individual nations' scouting. Political borders, selection markers and lit windows reuse their meshes. Map updates took 0.76–1.21 ms per frame in four live Windows trials, down from 7.88–8.47 ms. [Frame rates and remaining stalls](PERFORMANCE.md) are recorded separately.
- Switching back from two national perspectives restored the exact world outline and fill. The mature 12-day continuation reached day 892 with the same save bytes as .145.

## 0.11.145 · First field rations

- New soldiers in local inventory games can collect food on the way out of training. The barracks shows the destination. You can deploy early after a warning. Auto supply, civilian reserves, assigned shipments and actual walking distance all apply.
- Recruits can walk around a blocked approach. If a nearby store supplies only part of a meal, a second entrance in reach can make up the difference.
- Both archers reached supplies in the 12-day replay from day 868. All 20 nations had full meals each day. The [player campaign](Docs/Campaign/README.md) now shows the changed roster and the later peace agreement.
- The [national campaign](Docs/Endurance/README.md) completed year 1,029 with 6,837 residents and 24 matching daily reloads.

## 0.11.144 · Household market choices

- Adults in a household can pool their savings to buy food. Shoppers compare prices and walkable access to staffed markets. They can fill a grain order from multiple stores without taking reserved stock.
- Clothing buyers can use another affordable seller when the closest shop lacks material or access. Only one shop records the household's demand.
- Select one of your markets to check the price of cloth and, with currency enabled, the available grain and asking price.

## 0.11.143 · Choosing diplomatic partners

- Computer governments consider known contacts, relationships, delivered goods, recent location reports and their own plans. A refusal or an existing agreement can lead to an offer to someone else.
- The embassy explains the purpose of new overtures. Governments can seek a defensive guarantee, propose joint study for a funded project or open a freight route for deliveries to their own stores.
- The [new campaign replay](Docs/Campaign/README.md) shows both rivals gaining diplomatic points. [Year 1,028](Docs/Endurance/README.md) completed with all 24 daily reloads matching.

## 0.11.142 · Faster movement through crowds

- Blocked walkers check their last obstruction first. If it has moved, they search the live crowd again. They can reuse a short terrain check when the exact step and map are unchanged.
- The five-day 50,000-citizen stress test ran about 41% faster on average. All four runs produced byte-identical archives. Mature campaigns saw smaller improvements. [Measurements](PERFORMANCE.md)

## 0.11.141 · Diplomatic memory

- Nations now remember aid, an ally answering a call, first deliveries, tribute arrears, honouring or breaking pacts, raids, occupation, civilian deaths in land combat and detected agents.
- Compare both countries’ accounts under **Embassy → [Relations](Docs/embassy-relations.png)**. Dates and actual changes to trust, fear and grievances explain why the two countries can disagree.
- Attitudes drift toward neutral after long periods without contact or commitments. A pact breach prevents passive recovery for three years. Earlier campaigns retain their existing attitudes.

## 0.11.140 · Reusing familiar routes

- Travellers can reuse a path between the same two points with the same national permissions. Each person gets an independent path. Roads and construction invalidate the old routes. Gates, walls and moving floods bypass reuse.
- In the two mature campaigns this saved 9,701 and 10,643 searches over six days. Both archives matched the uncached runs exactly. The crowded 50,000-citizen start saw no reuse and ran slower. [Full results](PERFORMANCE.md)

## 0.11.139 · Serving leaders and succession

- Hereditary governments identify their next adult successor using the same family records and rules that transfer power. Routine barracks and crew selection protect both the heir and leader.
- **Council → Leadership → Military service** offers deliberate enlistment. Pick a person, barracks and role. Review training cost, upkeep, risk and succession before confirming.
- Volunteers walk to the barracks, train and serve as the same citizens. They can inherit during service. Cancelling the review costs nothing.

## 0.11.138 · A shorter wait at the last turn home

- Residents blocked close to their own front door can use the shared entrance after eight days without rest. They still walk the route. Manual orders, solid obstacles and cargo take priority.
- The [year 1,027 replay](Docs/Endurance/README.md) recorded three rests for the resident previously stuck at Town Hall 79. The wider network still has queues.
- Updated two food readings in the [160-day campaign](Docs/Campaign/README.md). A delivery arrived sooner. All orders and the final victory score stayed the same.

## 0.11.137 · Elections and campaign pledges

- Open **Council → [Leadership](Docs/council-election.png)** to compare the two most recent ballots, inspect biographies, see group turnout and check when the next term starts. Appointed leaders show how they came to office.
- Nominees campaign on food, housing, regional representation, education or clean air. Voters weigh these priorities alongside family ties and personal circumstances. The government still determines who votes.
- Win majorities in at least two groups to build a coalition. The groups can help pass the winner's pledge. Delivering it helps candidates with the same priority at the next election.
- Older saves start recording detailed results at the next ballot. Earlier offices remain in the chronicle.

## 0.11.136 · Smoother days in growing towns

- Towns now share one daily check of employed residents when reviewing petitions. On the 50,000-citizen test this reduced labour review time from 266 to 14 ms over five days.
- Settlements can prepare routes during dry weather in seasonal campaigns. Floods, gate permissions, withdrawal grace and hostilities still affect access. Well-supplied nations skip a redundant search for foreign iron.
- All four matched runs of the physical-stores campaign produced identical saves. The slowest 1% of ticks began around 81 ms, down from 93–96 ms. Total simulation time changed little. [Measurements](PERFORMANCE.md)
- Preserved the [year 1,026 archive](Docs/Endurance/README.md) with 6,830 residents across 20 nations.

## 0.11.135 · Getting home through a crowded street

- After a year without rest, a resident stuck near home can now walk to the shared entrance when the approach is clear. Cargo, military duties, queued orders and manual instructions keep priority.
- In the year-1,025 campaign, Iona Birch finally rested after 46 days and returned to work. The national and physical-stores campaigns matched three more daily reloads each. All twelve simulation checks and the Windows export passed.

## 0.11.134 · Joint petitions and year 1,025

- Open **V → a pending bill** to see a [joint relief petition](Docs/council-petition.png) when residents from two or more groups have low savings. Compare the extra cost and likely vote before accepting. The council reassesses eligibility on voting day. A failed or unfunded bill pays nothing.
- AI governments can negotiate for a majority on a discretionary bill while protecting payroll, military upkeep and reserves. Petition signatures never change who can vote.
- [Year 1,025](Docs/Endurance/README.md#beyond-the-first-millennium) ended with 6,827 residents and full meals. All 144 national and 96 local daily comparisons since the year-1,019 and day-733 checkpoints matched. The local campaign reached 6,014 residents on day 829.

## 0.11.133 · Watchtower routes and year 1,024

- Completing a freestanding watchtower keeps distant routes intact in busy towns. Walls, gates and potentially linked towers still trigger full checks. In a [12-day replay](PERFORMANCE.md), peak waiting fell from 1,410 to 31. Total time barely changed and 13 more journeys ended overdue.
- Finished [years 1,023 and 1,024](Docs/Endurance/README.md#beyond-the-first-millennium) with 6,832 and 6,831 residents respectively and full meals across 20 nations. The local campaign reached day 817. A saved public works proposal passed 129–9 after loading and expired on schedule.
- Screenshot checks now give the audio mixer time to release stopped clips before leaving the game.

## 0.11.132 · Reliable turns on long routes

- Declining a detour now keeps the whole remaining route. Previously a citizen could skip turns without moving, leaving a building directly in the way.
- AI guards can give an overdue harvest worker space to deliver to a workshop. The workshop must be the worker's actual destination.
- Fixed a build error in the council's proposal description. The full game builds again. All 12 simulation suites and the 160-day campaign passed.

## 0.11.131 · AI governments bring bills to the council

- Governments can now propose local representation for a discontented region, public works for active housing crews or education for a long research project. They check the likely majority and protect wages, troop upkeep and reserves before proposing and again before spending.
- A separate replay of the crowded town produced a public works debate and an 83–0 vote on day 761. Government payroll records now reflect missed wages for AI citizens as well.
- All 24 daily comparisons passed through [year 1,022](Docs/Endurance/README.md#beyond-the-first-millennium). The year ended with 6,831 residents and full meals.

## 0.11.130 · Homes held up by enlistment

- Recruits now release wood and stone they have yet to collect. The first labour review in an older game clears obsolete military reservations. Builders keep their own supplies and recruiting a scout still requires the normal payment and walk to the barracks.
- Independent AI guards can step away from a workshop after a domestic load has spent four days in transit. Freight from an older save starts its wait when play resumes.
- A stalled home finished on day 759. Its town built another home and researched six technologies by day 769. A blocked textile mill received 16 fuel and made eight more batches.

## 0.11.129 · National council and year 1,021

- Choose a policy in the [new council](Docs/council-votes.png) to see who gets a vote, likely support and what could change the result. Votes reflect actual residents, including industrial workers, and conditions such as missed meals, housing pressure, unpaid wages and pollution near home.
- New proposals keep the opening forecast and the final vote by group. You can revisit the latest decision after a rejection or expiry. Older saves keep their original totals.
- [Year 1,021](Docs/Endurance/README.md#beyond-the-first-millennium) reached 6,826 residents. All 24 daily save comparisons passed. Orla Vale finished her stone delivery and rested on the separate local inventory branch.

## 0.11.128 · Faster food deliveries in enclosed streets

- The road planner checks whether a nearby entrance can actually be reached from the last turn. A blocked ramp no longer sends households searching across the map before trying a local approach.
- In four [matched replays](PERFORMANCE.md), the slowest meal pass for one nation dropped from 352–363 ms to 9–12 ms. All four campaigns produced the same final save.

## 0.11.127 · Clear farmhouse entrances and year 1,020

- Idle AI guards can move off a busy farmhouse entrance for overdue carriers. The food still travels with the worker. Guards on orders, in companies or facing a threat keep their posts.
- Builders can walk around queues to collect reserved materials. A crowd hiding an obstructed path can now prompt an overdue commuter to ask for a new route.
- [Year 1,020](Docs/Endurance/README.md#beyond-the-first-millennium) passed 24 daily reload checks. All 20 nations served full meals. The local game includes an Explore Year 1020 launcher.

## 0.11.126 · Local changes and long journeys

- When traffic would overflow one round of route planning, completing an ordinary building now sends only affected journeys back through the queue. New road links and floods allow for possible shortcuts. Fortifications still trigger a full access check.
- In a 12-day replay with over 5,700 residents the peak queue fell from 1,800 to zero. The [timings](PERFORMANCE.md) show slower overall runs on this machine. This change addresses waiting for routes.

## 0.11.125 · Returning cargo at a busy depot

- A delayed AI worker returning goods can unload at the next position along the same platform. The worker still needs to reach the depot with a clear path. Active contracts, military supplies and building materials keep their assigned destinations.
- Iona Lark returned six food to farmhouse 6521 on day 703. In the earlier replay she still held the load on day 727. Returning stock adds no extra production.
- The Windows build opened [year 1,019](Docs/Endurance/README.md#beyond-the-first-millennium). A fresh campaign library reloaded the same world from a 40.4 MB quicksave. The [field rations panel](Docs/field-rations.png) is available in local inventory games.

## 0.11.124 · Relief for stalled upgrades

- An AI town can give a waiting builder at the hall a place on a stalled crew. The traveller who hands over the place must be overdue, carry no materials and have no queued orders. The town keeps its investment and builder limit.
- Towns use the number of builders on an improvement when checking for vacancies. Ordinary employees continue their regular work.
- Town Hall 85 advanced from level 2 to level 4 in the [year 1,019 replay](Docs/Endurance/README.md#beyond-the-first-millennium). All 87 former helpers from year 1,017 have now reached home.

## 0.11.123 · Room for returning troops

- If a returning soldier misses a meal near a stocked depot, an idle AI sentry can move to another defensive post. Guards with orders, assignments or too little food keep their positions.
- In the day-691 replay, Sera Birch got through the crowd at the farmhouse and remained in service with a full pack. Overdue journeys fell from 121 to 102. Three food loads still ended close to where they started, up from two.

## 0.11.122 · Returning idle builders to work

- AI nations can recover former town hall helpers left on hold before they reached an old project. Human orders, reserved duties and active work sites stay protected.
- In the [year 1,018 campaign](Docs/Endurance/README.md#beyond-the-first-millennium), 82 workers resumed automatic duties and reached home. A commuter trapped near three of them rested for the first time in 137 days.

## 0.11.121 · Clearer routes to food

- Soldiers automatically returning for rations look for queues along their first 12 metres of travel. They can round the other side of a building and reach the same pickup spot.
- In the Halcyon replay, both new recruits ate on time and stayed in service. The lowest meal coverage across the 20 nations rose from 99.04% to 99.61%. Overdue journeys fell from 105 to 91.

## 0.11.120 · Field rations for independent soldiers

- Choose **Find food** in Overview or **Independent soldiers** in Companies to check a soldier without a company. The low-rations movement warning also offers this option for selected soldiers.
- Compare up to three reachable depots by travel time and available food. **Send soldier** replaces only that soldier’s orders. **Hold here** waits for a nearby refill. Orders leave food in the depot until the soldier arrives.
- The [endurance campaign](Docs/Endurance/README.md#beyond-the-first-millennium) completed 1,017 years. All 24 daily reloads matched.

## 0.11.119 · Quicker meals and save capture

- Each nation now gathers stocked food depots once per meal service. Every purchase and ration still checks live stock, reservations and access. Median meal processing time fell by 57% in the [12-day trials](PERFORMANCE.md).
- Saves reuse immutable chronicle entries while keeping independent lists. At year 1,016, median capture time in a fresh process fell from 362 to 191 ms. Existing campaign records remain readable.
- The [endurance campaign](Docs/Endurance/README.md#beyond-the-first-millennium) reached 1,016 years with 6,808 residents and 117 road segments.

## 0.11.118 · Saving long campaigns

- Fixed a failure when saving a very large world. The year-1,015 campaign now quicksaves in 40.1 MB and reopens with the entire history intact.
- Large manual, quick and automatic saves use [compressed slots](README.md). They require version 0.11.118 or later. Existing saves and backups remain readable. The library can verify a compressed slot and display its thumbnail without unpacking the world.
- Daily replay checks now compare the same full JSON in chunks. The largest sampled managed memory fell from 10,799 to 3,604 MiB in a six-day continuation.

## 0.11.117 · Town hall unloading and tight corners

- Idle AI guards can make room across the full frontage of a town hall or warehouse, including the outer unloading positions. Company, garrison, combat and player orders stay protected.
- Walkers can sidestep a corner when rounding a short stride would clip a wall even though the planned leg is clear. Both parts of the detour must pass normal collision checks.
- The iron carrier at town hall 31 unloaded, a blocked commuter at hall 73 reached home and a worker stuck at a marketplace for 111 days escaped the repeated route search.

## 0.11.116 · Accessible monument entrances

- The Terraced Reservoir and other monuments now put their public entrance on the walkable side of the front wall. Roads, shopping, resupply and workers use the same entrance. A shoreline entrance can use its construction apron.
- In the day-649 replay, soldiers picked up real provisions from the reservoir. All 15 hunger desertions were prevented without changing food production, ration sizes or desertion rules. The lowest daily meal coverage across 20 nations rose from 95.41% to 99.62%.

## 0.11.115 · Faster fog of war

- Scouts, ships, citizens and buildings reuse terrain sight checks across surveys. Each nation still has its own visibility, forest detection and memory.
- The 20-nation [local inventory trial](PERFORMANCE.md) took 13.79 seconds of simulation time, down from 17.22. The final save was byte-identical to the previous version.
- The [endurance campaign](Docs/Endurance/README.md#beyond-the-first-millennium) completed year 1,015 with 6,809 residents and 100 road segments. Every daily reload matched.

## 0.11.114 · Keeping crowded passages open

- Automatic commuters and haulers now look ahead for queues where a resident has missed at least eight nights of rest. They can take a short detour before they enter the crowd. Manual orders, deliveries to a specific destination and collision checks remain in force.
- In the six-day [traffic trial](PERFORMANCE.md), the miner delayed since day 321 reached home on day 645 and resumed hauling iron. Overdue journeys fell from 116 to 103 and nearby stalled loads fell from 11 to four.

## 0.11.113 · Sharing food between neighbourhoods

- When an outlying home relies on one depot, a household closer to town can draw its meal from another reachable store. Both households need access to the shared depot. Reserved supplies, private purchases and field packs stay separate.
- All 240 residents of Juniper Vale ate on day 624, including the 13 who previously missed meals. The lowest daily meal coverage across 20 nations over 12 days rose from 94.58% to 99.52%.
- Updated the [Mossfield campaign](Docs/Campaign/README.md) with the new results and screenshots. The same orders led to 86 residents and a day-160 victory.

## 0.11.112 · AI street construction and year 1,014

- Established AI towns can survey short streets connecting entrances. Planners consider commute patterns, local jobs, national goals, supplies, nearby threats and spare builders. Workers have to build each segment.
- Opening or improving a road leaves distant journeys alone when the new route cannot be faster. Both 12-day trials finished without a queue of pending route checks. See [matched measurements](PERFORMANCE.md).
- The continuing campaign reached 1,014 complete years, 6,809 residents and 60 finished road segments. The headless runner reports road counts by nation.

## 0.11.111 · Easier access to crowded homes

- Residents delayed on the way home can rest at their own accessible front door when their usual spot is blocked. This preserves their position, cargo and manual orders.
- Idle AI guards can move off a blocked approach near homes and barracks after urgent deliveries have been considered. Guards under direct orders, assigned to a company or facing an enemy stay on duty.
- Six-day comparisons reduced overdue journeys from 113 to 96 with national stores and from 136 to 110 with local stores.

## 0.11.110 · Smaller test runs and year 1,013

- Frame benchmarks and smoke tests clean up their own automatic saves, including backups. An interrupted test can be cleaned up on the next run.
- Windows releases reuse one output folder after a smoke check. Rotating checkpoints now compress by default. Earlier JSON links can open their compressed copies.
- The original 20-nation campaign reached 1,013 complete years with 6,802 residents. All 24 daily reload checks matched across the two legs.

## 0.11.109 · Clearing town hall entrances

- AI maintenance and upgrade crews return to ordinary jobs after construction. Older AI towns can recognise former builders left waiting at their exact town hall work positions. Player-issued holds remain in place.
- Workers on long, severely delayed walks check that there is room beyond a detour before turning back toward the same crowd.
- In matched six-day continuations, overdue journeys fell from 214 to 192 with national stores and from 209 to 199 with local stores. All twelve daily save comparisons across the two runs matched.

## 0.11.108 · Year 1,012 and individual journey reports

- Continued the original 20-nation campaign through day 24,289. All 24 daily reloads matched. See [the atlas and census](Docs/Endurance/README.md#beyond-the-first-millennium).
- Added an optional campaign trace for comparing a citizen's orders, rest, position, cargo and next turn across ticks.

## 0.11.107 · Woven tapestries for furnished homes

- Staffed local markets can use surplus cloth to furnish nearby homes. A tapestry adds two points to residents' target happiness for one year.
- Merchants sell clothing first and keep a three-unit cloth reserve. Hunger, rationing, low savings and blocked routes can stop a luxury purchase.
- Select a marketplace to see the day's tapestry receipt or a house to see the remaining benefit. Luxury receipts stay out of the essential textile price.

## 0.11.106 · Less work in crowded campaigns

- Movement and visibility reuse citizens in the same order between changes to the population.
- Diplomatic decisions can skip settled offers and ended treaties. Historical reports still read the complete archive. Idle researchers skip the treaty scan.
- Replayed the same 2,688 ticks from year 1,011 before and after these changes. The compressed campaign files matched exactly. See [matched timings](PERFORMANCE.md).

## 0.11.105 · Coastal reconnaissance and local shipyards

- Sailors and ships now see across open water from sea level. Contact follows a visible vessel instead of its crew's last address on land.
- Island Realms scouts explore the edge of the chart, revisit dated harbour sightings and react to newly detected naval patrols.
- Shipyards request real timber and iron deliveries when nearby stores cannot cover a hull. Haulers return to normal work when the delivery finishes or the order expires. Mainland scouts continue using ordinary timber supplies.

## 0.11.104 · Island Realms and coastal raids

- Choose **Island realms** to give each nation its own home island. Existing maps retain their original geography.
- Troop transports now offer **Raid port** and **Pick up soldiers**. Watch for hostile escorts and load field rations before leaving port.
- AI captains can muster a raiding party, arrange escort, seek another beach, evacuate survivors and divert to another friendly port if the shipyard falls. Fleet commands wrap to fit smaller screens.

## 0.11.103 · Regional leagues and border surveys

- League delegates can invite trusted nearby treaty partners and propose mutual defence when their strategy calls for it. Members vote and the other nation can decline.
- Delegates skip redundant invitations and pause research motions when their programme is complete or suspended.
- Border calculations now include the influence benefits of surveying. AI nations can finish studying navigation even with the whole map revealed.

## 0.11.102 · Year 1,011 and faster research calculations

- The [continued world](Docs/Endurance/README.md#beyond-the-first-millennium) reached day 24,265 with 6,806 residents, 20 sovereign countries and 98,452 biographies. All 24 daily reloads in the final year matched.
- The same year ended with 130 overdue travellers, down from 902 on the old movement rules. Longer queues still occur. All 20 countries maintained full meals during this comparison.
- Workers and other systems reuse completed research effects during each tick. Discoveries and mergers still take effect immediately. In the [matched performance runs](PERFORMANCE.md), the average of the two median tick times fell from 4.41 to 4.25 ms. Peak delays remain.
- The entire year produced the same 491,006,934 bytes of uncompressed campaign data with and without this optimisation.

## 0.11.101 · A way home through crowded streets

- Late workers in both inventory modes can pass a crowded bend when the next leg is clear. Otherwise they can take a short detour. Empty-handed commuters who miss repeated nights can walk home and keep their job. Delivery destinations and explicit orders remain intact.
- Checkpoint reports now list overdue journeys even after unloading, including the oldest travellers, their positions and destinations. Each country also records outside earnings, the market reserve and its strategic goal.
- Replayed the [Mossfield campaign](Docs/Campaign/README.md) with Orchard Watch attacking in column. All eight soldiers came home and Aurelia won with 257.5 points. Updated both logs and all five Windows captures.

## 0.11.100 · Market earnings and national reserves

- Merchant work now earns outside income at full rate up to 75% of a national working reserve. Earnings then taper to zero as the reserve fills. Existing gold stays in the treasury. Spending restores demand.
- The treasury tooltip and economy panel show the reserve, current rate and last day's outside earnings. Real sales, taxes, loans and exports remain separate.
- Replayed the 20-nation economy for 48 days. The change removed 150,781 gold in outside income without changing population, deaths or building improvements. Three smaller campaigns retained full final meal coverage.

## 0.11.99 · Make room for overdue deliveries

- Idle AI defenders can step away from a congested town hall or warehouse even when a carrier keeps moving in tiny steps. Guards walk to another post nearby. Companies, deployment orders, retreats and player commands stay in place.
- Replayed the same crowded 20-nation economy through day 553 with daily reload comparisons. The trapped stone carrier resumed work and rested. All four previously flagged carriers were clear of their original loads.

## 0.11.98 · A new direction for industrial nations

- Nations now recognise when all four basic industries have produced goods. A full store no longer leaves the government pursuing industrialisation indefinitely.
- Prosperous AI nations can send available builders to improve a crowded town hall. They check food, payroll, materials, access and local eligibility before paying. Repairs come first.
- Governments can seek a trusted defensive partner even when their closest neighbour is hostile. Completed technology trees no longer attract research plans.
- In the same 48 days after year 1,000, all 20 capitals improved. The population reached 6,804. No new war broke out.

## 0.11.97 · One thousand years on the historical atlas

- The [20-nation campaign](Docs/Endurance/README.md) reached day 24,001 with 6,490 people and all 20 nations sovereign. See the [checkpoint measurements](Docs/Endurance/checkpoints.tsv) and the [final map](Docs/Endurance/atlas.png).
- Unrestricted observers now see the historical world census and the separate count on settlement rolls. Players and restricted observers still see only the settlements known to them.
- [Six matched 1080p trials](PERFORMANCE.md) held 3.99× game speed at roughly 89 FPS in both versions. Frame-time spikes remain.
- Verified six more days against daily reloads on the current simulation and opened the compressed archive in the exported Windows game. Remaining issues include late-game stagnation and growing treasury balances.

## 0.11.96 · Open a campaign checkpoint

- Choose **Load campaign → Open checkpoint** to explore a plain or compressed checkpoint from the simulation runner. The game opens it paused as a separate campaign. Use **Save as** to keep a copy.
- AI freight carriers can detour around crowds while keeping their cargo and original destination. This works for contracted deliveries too.
- The Windows renderer and frame benchmark can open compressed archives directly.

## 0.11.95 · Faster supply checks and map surveys

- Reduced repeated scans for building supplies during meal service, field resupply and factory work. Each scout and worker now has their map cell calculated once per survey. Detection still depends on the observing nation.
- In a 20-nation test with 4,032 starting residents, simulating a year took 16.46 seconds, down from 32.71 seconds. The slowest day change fell from 904 to 247 ms. The shorter six-day trials had a slower median tick. Both pairs of final saves matched byte for byte. See [the measurements](PERFORMANCE.md).

## 0.11.94 · From the mill to the marketplace

- AI nations can now send a worker to fetch cloth for a staffed shop when households want it. Food shortages take priority. The carrier completes one trip and is available for other jobs.
- Workers can take short detours around a crowded doorway and stop following an old route when already within unloading range. AI commanders can ask idle defenders to clear blocked warehouses and town halls. Posted guards and manual orders stay protected.
- Campaign audits now count days with grain sales, cloth sales, complete price baskets and comparable prices. Missing prices remain unknown.
- Replayed the [player campaign](Docs/Campaign/README.md) with the new routes. Aurelia received 78 grain including nine deliveries by sea and won with 255.8 points.

## 0.11.93 · Full stores and the march home

- Automatic workers wait to cut a new load until there is space. If the last store fills while a worker is already on the road, the load can wait at a receiving platform. People can return home without losing the delivery.
- Corrected small rounding errors that accumulated in national totals across hundreds of days with local stores.
- Accepting peace keeps a withdrawal order into friendly territory. All eight members of Orchard Watch now finish the march home in the [campaign replay](Docs/Campaign/README.md).
- Updated the replay, logs and screenshots for the new trade and food balances. The test suspends farm staffing two days earlier to exercise a sustained shortage.

## 0.11.92 · Life on the map and a complete player campaign

- Select **Life on map** from a biography to follow the citizen's history. The atlas now shows terrain, an event list and the recorded location on the nearest saved map. The date of the event and the date of the map are both visible.
- Reloaded games show the current date and a meal warning when appropriate. New games still show the opening instructions.
- [Replay Tess Moor's campaign](Docs/Campaign/README.md) from five citizens to victory on day 160. It includes the full orders, daily results, trade and war, a food crisis, a save and reload comparison and five exported game screenshots.
- The separate 20-nation campaign passed its 850th year.

## 0.11.91 · Choosing sea freight

- Either trading partner can now select **Prefer sea** for an active grain or iron agreement in the Embassy when local stores are enabled. The Embassy counts sea deliveries and records the first arrival.
- AI exporters can send a worker to stock a port and build a merchant ship for a sufficiently long, funded contract. A voyage needs an available crew, physical goods and an open route. Rail and walking remain available when a ship cannot sail.
- Changing the preference leaves loaded shipments intact. Supply and payment still change hands at delivery.

## 0.11.90 · Meals before a recruit’s first order

- With local stores and automatic supply enabled, new unassigned recruits can walk to safe, stocked depots before their first deployment. Explicit orders, barracks rallies and companies take priority.
- Pausing administration or disabling automatic supply stops an automatic ration trip. Existing guards retain their orders when loading old campaigns.
- The long-running seed 2412 world reached year 800 with 6,479 residents.

## 0.11.89 · Food access in crowded towns and station deliveries

- Automatic workers stuck facing a queue can take another legal path around it. Residents can reach nearby stores through courtyards even when the coarse route would put food out of range.
- A factory waits for an inbound train and gives its station up to a day to unload before sending a worker on a duplicate cross-town haul.
- Across twenty matched five-nation openings, starvation deaths fell from 35 to zero by day 121. All 100 nations survived. These are opening trials with local inventories. Other causes of death remain possible.

## 0.11.88 · Small transactions in large treasuries

- Wage deductions, tax receipts, refunds and other small payments now accumulate accurately when a nation's balance reaches millions. Hover over the treasury for the balance to two decimal places.
- Independence and reunification share the fractional balance along with the rest of the treasury.
- A 12-day comparison from year 700 reduced the gap between treasury changes and daily reports from 2,209.80 gold to under 0.04 gold. [Accounting results](PERFORMANCE.md) include the method.

## 0.11.87 · Lower memory use in long campaign tests

- Long-campaign checks now stream large checkpoints to disk and compare the complete saved and restored data before publishing each rotating slot.
- The highest sampled working set in the matched year-700 test fell from 4,741 to 703 MiB. Verification took longer. [Full measurements](PERFORMANCE.md) cover the tradeoff.
- All three pairs of restored saves matched byte for byte. The game still uses the same campaign slots.

## 0.11.86 · A journey into exile and year 700

- Open Victory conditions during a recognised exile to send an eligible civilian leader to an allied seat. The leader travels in person and returns when an unoccupied domestic seat is restored. AI leaders can make the same journey.
- Redirecting the leader ends the journey without cancelling recognition. The two governments see the journey in their chronicles.
- The original campaign reached day 16,801 with all 20 nations sovereign. [Year 700 results](PERFORMANCE.md) include a six-day save and reload comparison.

## 0.11.85 · Reaching food in crowded towns

- Citizens can find narrow paths around building corners when the main walking grid misses a gap. Walls, closed gates, terrain, food reserves and the local delivery radius still apply.
- In the matched Silver Sound test, failed routes fell from 122 to 22 and starvation deaths fell from ten to zero. The fix also saved the six residents who were one day from starvation in the original campaign save. [See the comparison](PERFORMANCE.md).

## 0.11.84 · A diplomatic track record

- Neighbours that honour a non-aggression pact through a full ultimatum period can build on it when requesting or considering a defensive alliance.
- A signed pact still needs positive trust and low grievances. An AI seeking aid needs an up-to-date report, a reachable contact and an ally free to help.
- Five 120-day trials with fog yielded two defensive alliances after ultimatums on seed 2412. A separate local-inventory run uncovered starvation at a single home on seed 42.

## 0.11.83 · Boarding merchant ships and reaching year 650

- Enable Boarding on a warship in Fleet. Two sailors can capture a damaged cargo ship at close range if the defending crew can escape. AI warships also look for opportunities.
- Captured ships fly the new flag and carry their original cargo to an open port. An escort can stop the capture. An intercepted sale pays nothing.
- Fill vacant crew positions with civilian passengers. Rescued sailors remain protected until they get home.
- The 20-nation campaign reached year 650. [Measurements and save checks](PERFORMANCE.md) include the latest census and treasury totals.

## 0.11.82 · Supply convoys under fire

- A carrier who has already collected food can finish the delivery if the supply depot falls.
- Companies now report food lost when a carrier dies, separately from rations stolen in a raid. The Chronicle records the carrier's name, cargo and position.
- Tested a sustained siege with a convoy ambush, replacement delivery, reinforcements and an ordered withdrawal across a save and reload.

## 0.11.81 · Clearing a crowded corner and reaching year 600

- An AI worker stuck on a harvest delivery can step out of the crowd before trying another depot. The worker still walks the route and carries the original load.
- The original 20-nation campaign reached year 600 with 6,503 residents. A worker flagged in the year-595 audit delivered food 14 days earlier in the replay.
- [Performance notes](PERFORMANCE.md) record the remaining day-transition, memory and economic concerns.

## 0.11.80 · Allies respond to border demands

- When an ultimatum arrives, the AI can request a defensive alliance from a trusted neighbour. It considers trade and renewed access first.
- A recent report of a friendly outpost can establish contact for this request. Stale reports and unreachable posts cannot. The player decides whether to sign.
- Military planners now check pact and ceasefire obligations when estimating who could join a war.

## 0.11.79 · Breaking a siege

- Walls, closed gates, serious wounds and an interrupted supply line can prevent occupation. A garrison that just ate its last meal has until the next meal to receive a delivery.
- Towns shows your siege progress, readiness and next demand date. The defending town warns of the siege, and the Chronicle records when it begins or is lifted.
- AI armies can reconsider surrender terms after resupply. Reinforcements and shortages can invalidate a pending demand.

## 0.11.78 · Smoother daily reviews and year 550

- Civilians can rule out a sealed destination without searching the whole island. Reopening a route restores normal travel.
- Large settlements prepare travel costs in small batches before the daily review. District assignments still change at review time.
- In three matched trials the worst day transition fell from a median 185 ms to 135 ms. Typical ticks cost slightly more. [Measurements](PERFORMANCE.md) include timings and the year-550 checkpoint.

## 0.11.77 · Food for long marches

- Automatic carriers plan for meals soldiers will eat before they arrive. A second carrier can set out while the first is returning. Food already on the road counts toward the order.
- A partial shipment gives nearby soldiers their next meal first. The Supply panel shows food in transit and suggests when to increase the carrier limit.
- In a controlled 24-day siege, shortage days fell from ten to zero. See the [test conditions](PERFORMANCE.md).

## 0.11.76 · Ration queues and a 500-year campaign

- Independent AI soldiers now approach food stores from a less crowded direction. They can take a verified route after an earlier trip failed and stop close enough to pick up food.
- Six soldiers who previously deserted in three saved campaigns stayed in service through day 181. Five fresh campaigns and four replays recorded no starvation deaths or desertions.
- The original 20-nation campaign reached year 500 with 6,497 people. All 20 nations remained sovereign. [Measurements and test settings](PERFORMANCE.md) distinguish the long campaign from the local supply trials.

## 0.11.75 · Faster decisions in mature nations

- AI builders skip occupied ground before expensive terrain and monument checks. Research planners use the current workforce once per review.
- In a matched year-450 test, the median time spent on 28 planning passes fell from 1,947 ms to 276 ms. All three tested builds produced the same day-10,809 save. [Full results](PERFORMANCE.md) include slow day transitions.

## 0.11.74 · Detours around naval patrols

- In Fleet, turn on **Avoid patrols** for an individual cargo ship or troop transport. A blocked manual course can stop safely for new orders. Ordinary sailing remains available.
- AI expeditions and merchant ships try to steer around sighted enemy guns. If no route remains, the ship looks for a safe harbour with room for the cargo. The Chronicle records diversions.
- Tested a hidden patrol, a mid-crossing change of route and an escorted expedition recalled after departure.

## 0.11.73 · Faster national reports and year 450

- The national overview distinguishes companies with identical names. **Read page** acknowledges only the visible page of filtered alerts. You can still mark individual reports unread.
- Filtering and paging reuse controls. In the 500-company Debug test, median overview opening fell from 87.51 ms to 23.74 ms.
- The original Huge campaign reached year 450 with 6,464 residents. [Performance notes](PERFORMANCE.md) record test settings and limitations.

## 0.11.72 · Smaller endurance checkpoints

- Long simulations can keep compressed rotating checkpoints with full, dated audits. The runner accepts old checkpoint folders, individual JSON saves and compressed slots.
- The same day-9,602 save shrank from 186.0 MB to 21.5 MB. Decompression reproduced every byte. This option leaves in-game campaign saves unchanged.

## 0.11.71 · Escorts and convoy raids

- Select soldiers and open Companies → Supply to assign an escort. Pick a carrier by name, load and current guard count. The main actions stay visible when the supply settings scroll.
- A nearby active escort can screen a carrier from a focused attack. AI nations can lend an available guard to a threatened food delivery and release the guard on arrival.
- In local-store games, infantry and scouts can seize carried provisions in melee. Recoverable surplus stays with the runner. Raids appear in the Chronicle and lost rations appear in the company report.

## 0.11.70 · Field rations and safer food deliveries

- Marching and combat increase a soldier’s next meal by up to 40% with local stores enabled. Companies → Supply shows the effect of missed meals. Restoring deliveries reverses the penalties. Prolonged isolation can lead to desertion, with the citizen and service history preserved.
- Households share scarce supplies from reachable stores. Smaller AI towns can borrow spare workers to gather a harvest. Workers can pass a crowded turn when there is a clear way to the next waypoint.
- Island expeditions keep return space at the home dock until landing. The Chronicle records why a landing was denied.
- The original Huge campaign reached year 400. [Measurements](PERFORMANCE.md) include the eight new checkpoint audits.

## 0.11.69 · Year 360 checkpoint

- Resumed the original 251-year world and verified 109 additional years. All 20 nations remained sovereign at day 8,641, with 6,477 residents. All 2,616 new daily meal checks passed.
- Reopened year 360 with the surrender update. Daily reloads matched uninterrupted play for six more days. The [continuation instructions](IMPLEMENTATION_STATUS.md) and [performance record](PERFORMANCE.md) include the remaining checks and limitations.

## 0.11.68 · Surrender and relief

- While fighting a diplomatic war, open **Towns → Details → Demand surrender** at a contested enemy town. The embassy shows who keeps the town, who transfers local assets and when the demand expires.
- Acceptance ends the war and demilitarises the town for 12 days. Capitals stay with their owners. A town eligible for transfer changes hands with its residents and local stocks, and receives a food charter.
- A defender can reject a demand. Relief troops, an interrupted supply line or withdrawal can invalidate the terms before signing. AI nations can demand surrender in a general war when occupation is established.

## 0.11.67 · Settlement travel costs

- Town assignment reuses matching travel costs while roads, buildings and gate access stay unchanged. Town eligibility and the preference for the current town are still evaluated daily.
- On the year 325 campaign, ten days required 2,863 settlement searches, down from 28,630. Final saves matched exactly. See [measurements](PERFORMANCE.md) for the first-review cost.

## 0.11.66 · Interrupted save recovery

- A failed write now releases the space used by the incomplete file when possible. The original error still reaches the save queue.
- Tested restart during writing, after flushing and immediately after publishing a replacement. Verified the last committed tick, slot listing, retry and backup recovery.

## 0.11.65 · Battering rams and gate assaults

- Open **Companies → Manage** with two infantry at the same barracks to buy a battering ram. The equipment travels with an individual soldier and wears out after twelve supported strikes.
- Infantry approach the near side of closed gates. Attack-move prefers a nearby gate, watchtower or productive building over a road. AI armies can muster for a breach if they know about the gate and can spare the supplies.
- Added a visible iron-capped ram, two-handed strike animation, impact sound, readiness display and service history.

## 0.11.64 · Island expeditions and a 300-year campaign

- Archipelago nations can scout a coast, organise freight, sail with settlers and supplies, build a port and settle a family. Spectators can follow each voyage from **Towns → Locate**.
- Island residents now look for reachable homes and jobs. A surviving passenger can take the helm on a disabled charter.
- Soldiers can approach a stocked entrance when their waiting position is around a blocked corner.
- Continued the existing 20-nation campaign from year 251 to year 300. See [measurements](PERFORMANCE.md) for map settings and the separate island tests.

## 0.11.63 · Home ports and diverted shipping

- A merchant returning from an interrupted trade can divert to another friendly port if the original berth is destroyed, full or blockaded.
- Ships keep their unsold cargo offshore when no port can receive it. Commercial escorts also look for a safe harbour when released.

## 0.11.62 · Continuous freight checks

- The campaign runner tracks each sampled load between checkpoints. A worker who unloads and returns with the same quantity no longer looks stuck.
- Checkpoint audits include the lowest meal coverage among populated nations for every day of the interval. The long campaign reached 251 elapsed years with 20 sovereign nations.

## 0.11.61 · Governments in exile

- A sustained occupation can force the government to move its seat to another inhabited, unoccupied Town Hall or Civic Office.
- When no domestic seat survives, a defensive ally or federation partner with a functioning capital can recognise the government in exile. Campaign results, the historical atlas and the leader's biography show the mission and its return.

## 0.11.60 · Rescue at sea

- Nearby ships can save passengers and crew when a vessel sinks. They need a living crew, a clear path across water and free seats.
- The fleet panel lists survivors aboard. They disembark at an unblocked port of their own nation. Personal histories show both rescue and landfall, and deaths free passenger seats.

## 0.11.59 · Lives and service records

- Search the entire register by name or exact citizen number, page through all results and filter by residents, leaders, military service or archives. Follow parents, siblings, grandparents, children and grandchildren.
- Biographies now record actual work, changes of trade, retirement, participation in land engagements and distinguished service. Open the battle from a service entry or the commander from a battle.
- The register keeps a previous resident's current status private after they move abroad.

## 0.11.58 · Lines of succession

- Hereditary governments can pass power through a deceased child to a living grandchild. Clan rotation follows recorded branches. Ballots recognise close family ties by identity.
- The chronicle records departures from national and local office. Emigrants in campaigns with national stores retain a distinct departure record. A past meeting with a foreign citizen no longer exposes their private death record.

## 0.11.57 · Rotating endurance checkpoints

- Use **--checkpoint-slots 3** to keep three recent headless saves and all dated audit reports in a new run directory. Resume directly from that folder.
- The Huge campaign passed 202 elapsed years. All 20 nations survived, with 6,468 residents at the latest checkpoint.

## 0.11.56 · Barracks access

- When workers are trapped near a barracks, the computer can move an unassigned guard to a nearby defensive position. Soldiers walk to the new post and keep roads and doors free.
- Player orders, company duties, field operations and nearby combat take priority.

## 0.11.55 · Full-resolution measurements and cargo checks

- Added an exclusive fullscreen option for frame tests. Reports include captured pixel dimensions, interface coordinates and render scale.
- Campaign audits now check the interval starting at the loaded save. Workers carrying an unchanged load within four metres of their previous location without resting appear in a separate list.
- The ongoing Huge campaign reached 200 elapsed years with residents in all 20 nations.

## 0.11.54 · Receiving lanes for raw materials

- AI workers carrying wood, stone and iron now look for a different receiving site when a route stays blocked.
- Respect the receiving site's capacity for the actual material, including in settlements with local stores.

## 0.11.53 · Escort workers and concentrate fire

- Select soldiers and choose **Orders → Escort or focus**. Click one of your workers to follow them or a visible enemy unit or building to concentrate fire.
- Ctrl + right-click issues the same order. Hold Shift to queue it. Check the current and queued targets under **Orders**.
- Lose sight of the target and the troops stop tracking it. Peace, capture and changes of allegiance also invalidate hostile targets.

## 0.11.52 · Coastal patrols

- Patrol a water route with a coastal scout, escort or warship. Choose **End patrol** to hold position, or assign a new voyage.
- Keep existing orders when the proposed point is inland, too close or unreachable. Fleet controls now use compact rows.

## 0.11.51 · Naval escorts

- Use **Fleet** to assign escorts and warships to cargo ships or troop transports. Both rows show the assignment, and the guard reports distance to its ship.
- Nearby guards can take incoming fire. A crewed guard needs a clear line across water and must be within six metres of the transport and within enemy firing range.
- AI merchants can leave with a healthy, available armed ship from a nearby berth. The escort covers the return voyage, then goes home.

## 0.11.50 · Keep delayed harvests moving

- Give AI harvesters another route when yielding to traffic resets their wait counter without clearing the road.
- Check receiving space before rerouting. Protect manual deliveries and freight already included in the national stock.

## 0.11.49 · Campaign comparisons and dated maps

- Compare two nations over the full campaign or the latest 1, 5 or 25 years. CSV and JSON now follow the selected nations and period.
- Track combat deaths, government changes, ready troops and active partners. Select a date on a graph to open the nearest recorded map.
- Scroll the atlas legend to see every known flag. Damaged or unsupported maps stop playback and clear the old image.

## 0.11.48 · Campaign atlas bookmarks

- Keep historical atlas bookmarks when you close the game or switch save slots in the same campaign. Earlier saves only show dates they have reached.
- Recover the previous list after a damaged bookmark file. A missing or unwritable list leaves the campaign playable.

## 0.11.47 · Unload at full depots

- Automatic harvesters pause when national storage is full. If a load is already on the way, the worker can leave it at a depot and return home. This also lets retired workers finish a last delivery.
- Select a depot to see goods waiting for storage. They enter the national stockpile and production figures only when space opens. Manual gathering, local freight and queued orders keep their previous handling.

## 0.11.46 · Long campaign checkpoint checks

- The campaign test runner can stop at a fixed calendar day and verify every saved checkpoint. Separate reports track population turnover, retirement, prices, reserves, occupied transports, route delays and repeated cargo positions.

## 0.11.45 · Neutral peace talks

- Council members can propose mediation between two known governments at war. Select the conflict and the government that should open talks.
- A successful vote gives the invited government six days to offer a 20-day white peace. It can decline. The other side must accept through normal diplomacy.
- AI delegates can initiate talks for a partner. Governments weigh the terms and their own war exhaustion.

## 0.11.44 · Rail diversions and returned freight

- A damaged domestic line can send freight and passengers over two working tracks through a third station. Railways shows the diversion, distance and fuel. Closing a line still halts its service.
- A full destination now holds goods at the source. If the depot fills in transit, the crew can bring excess cargo back after a day. Only accepted goods count as delivered.

## 0.11.43 · Industrial freight planning

- AI governments can fund domestic industrial railways, supply both platforms and pay for maintenance. For distant factories they can also plan new stations. Short or unfuelled trips can stay with workers.
- Factories waiting for supplies can send a spare hand to collect them. An active crew stays on duty.
- Railways shows departure fuel, stock at both domestic stations and repair costs.

## 0.11.42 · Movement through crowded towns

- Workers and soldiers now check their immediate neighbours as they move. Crowded streets and the level ground around capitals take less time to simulate.
- The field company panel drops soldiers who return to civilian life, change allegiance or board a transport. It also clears armed orders when no troops remain selected.

## 0.11.41 · Briar Crossing

- Choose **Lead Briar Reach instead** in the Frontier scenario to govern an established town with a strained harvest. The other two governments decide how to handle the mine.
- Towns can now issue one explicit order to place a farm and send idle builders. The referendum panel warns about food risk. New governments inherit the last meal coverage reading and can seek emergency imports immediately.
- The opening atlas includes the populated district. Check Campaign statistics for delivered iron and the average gold paid per unit. First deliveries now appear in the Chronicle with quantity and price.

## 0.11.40 · Domestic passenger rail

- Fit an eight-seat coach to a stopped domestic train. Board nearby workers and soldiers in Railways, or let relocating residents choose a faster service. Passengers step off on arrival and migrants walk the last leg.
- Passenger location, housing reservations and company membership survive a save in transit. The population map counts a rider once. Rail controls show seat counts, completed journeys and the current platform.
- Locomotives, wagons and coaches follow the track and slope individually, even in paused games. Visible tracks clear surrounding brush.

## 0.11.39 · Electricity and the factory district

- Research Electricity after Steam engines and Precision tools. A staffed Power Station uses three fuel per 14 seconds of service to accelerate up to four nearby factories by 35%. Multiple stations share work without stacking bonuses.
- The industrial panel and site inspector show local connections and capacity. AI nations look for active industry, available fuel and a safe reserve before funding a station.
- Fixed a surviving soldier's temporary cause of death lingering in an older save and being copied into the Chronicle years later.

## 0.11.38 · Industrial air and factory controls

- Industry shows input stocks, free output space, crews, batch progress and emissions. Follow the highest home exposure to its map location, pause individual plants and resume their unfinished work.
- Install chimney filters for 4 tools, 4 steel and 12 gold to cut new emissions by 65%. Filtered chimneys have lighter smoke. Existing pollution clears gradually.
- AI governments close contributing factories earlier when older or unwell residents are at risk, and pay for filters from spare supplies.

## 0.11.37 · Chronicle context

- Open a Chronicle entry to follow related reports, locate the event or visit the atlas near that date. Back returns to your filter and page.
- The Chronicle marks meal shortages and recoveries, and significant market changes when enough goods were traded to compare prices. Private reports stay with the nations that received them.

## 0.11.36 · Field rations and safe routes home

- Independent AI guards and explorers return to a reachable, stocked food depot before their packs run out. Orders from a player and automatic company supply remain separate. Scouts turn back earlier to allow for the longer journey.
- A traveller can now walk around a small patch of impassable ground missed between route samples. Each step still respects terrain, walls, closed gates and other people.
- When the last cargo leaves a depot, the nation reconciles tiny rounding differences with the remaining physical stock. This fixed a negative stone total in a 100-day island campaign.

## 0.11.35 · Civic skylines and working chimneys

- Civic buildings show their upgrades with raised galleries, stone columns, pediments and flanking towers. The finest residences have dormers and balconies.
- All seven architectural traditions extend to ports, factories, schools and freight stations. Shipyards have cranes, workshops have raised vents and watchtowers have embrasures.
- Nearby occupied houses occasionally emit smoke. A factory plume shows current production and stops during air-quality closures. Reduced effects and reduced motion turn off smoke.
- Trees clear from visible building footprints without changing the underlying resources.

## 0.11.34 · Immediate staffing and capacity updates

- Losing the last miller now ends the harvest bonus immediately. Retirement, recruitment, dock assignments and deaths update staffing between regular reviews.
- Finished buildings and upgrades make their capacity available immediately. Existing saves load without a format change.
- Campaign comparisons with a checkpoint folder now write both versions of the first divergent tick for diagnosis.

## 0.11.33 · Emergency grain purchases

- The Embassy now lets national-store campaigns negotiate up to seven lots of grain per delivery. Check the quantity and payment before sending. Large deliveries require a week of food left in the seller's stores.
- When a large country is within two days of exhausting its food, the AI can seek several suppliers. An ageing population can temporarily draw on idle home guards to fill vacant farm jobs. Manual orders, companies, expeditions and the last defenders stay protected.
- Physical deliveries still use real carriers. Opting into local stores converts outstanding bulk commitments to one lot at the agreed price per lot.

## 0.11.32 · Relieving crowded harvest routes

- Pedestrians can take a shorter step when a full stride would hit a neighbour. Long-delayed AI farm deliveries can seek another depot.
- Large towns facing an immediate food shortage can send more idle workers to nearby ripe fields. Preserve manual tasks and striking workers.
- Let a cash-starved AI fund a marketplace when two projects have stalled and it has enough spare builders.

## 0.11.31 · Worker salvage and site history

- Select workers and right-click your own ruins to recover a limited supply of wood, stone and iron. Crews carry it to a compatible depot before it enters stock.
- Open a ruin to see recoverable materials, the site’s history and the rebuild option. Rebuilding stops salvage. Clearing the last load leaves ordinary construction available.
- Keep unique world wonder restoration rights protected.

## 0.11.30 · Paying the standing army

- AI governments protect a civilian payday and two days of military upkeep when recruiting. Unpaid service blocks further enlistment until the debt pressure clears.
- Garrison troops missing two consecutive payments can return to civilian work when the capital is safe. Manual orders, field operations, embarked units and active combat are protected.
- When there is no room in the capital, AI planners look for market sites near occupied outlying homes.

## 0.11.29 · Town accounts and governor succession

- Inspect a town’s households, staffed services, food cover, gross pay, tax and take-home pay. Local inventories show delivered imports and exports by material.
- Trace loyalty losses to unpaid wages. A funded payroll clears the penalty. Completed freight adds evidence toward a trading centre.
- Replace governors who enlist, embark, leave or take national office. See the thresholds and remaining days before the next specialisation review.

## 0.11.28 · Commuter districts

- A small hamlet can share administration with a connected village or larger town after six days of sustained commuting. Local jobs can bring back its original name and administration.
- Follow the link on the strategic map or open Towns → Include archives. Choose Keep administration separate to opt out before a merger. A strike, dedicated housing area, staffing override or local charter also blocks a merger.
- Preserve district names, resident households and historic sites through changes of administration.

## 0.11.27 · Formations, placement and recovery

- March companies through successive gates and tight streets. Soldiers reform beyond the last bottleneck.
- Cancel interrupted road and wall drags when the window loses focus. Recheck available materials on release, including local stocks.
- Keep the active nation tab in view in a 20-nation designer. Check save recovery and the disabled Load action with damaged files in an isolated Windows library.

## 0.11.26 · Freight corridors and council sessions

- Approved trade corridors now offer freight access only. The partner must still accept before commerce can begin.
- A vote uses the delegates seated when the session opens. Invitations expire or close after use. Delegates and current motions are visible to members, with unknown parties concealed.
- AI delegates can propose relief, commercial corridors and research at scheduled sessions.

## 0.11.25 · Depot diversions and historic sites

- AI harvesters delayed more than a day after a temporary shift can take their existing load to another reachable depot. Manual, military and contract orders keep their destinations.
- Severely damaged wonders need repairs to resume service. New owners inherit local ruin rights and must fund their own upkeep. Restarting a cancelled restoration preserves the original world claim.

## 0.11.24 · Trade receipts and market prices

- National accounts show actual payroll, wage tax, paid military upkeep and separate grain and textile prices when markets make sales. Both sides of each shipment book their domestic amounts at delivery.
- Exchange rates respond to treasury reserves as well as trade and monetary pressure. Frontier now recounts its opening households before showing the town directory.

## 0.11.23 · Meeting houses and shared languages

- Towns can prioritise open forums, shared meals, guest speakers or language classes. Lessons preserve each resident’s cultural origins. Guest speakers rotate through local groups, including the unaffiliated.
- Review the last gathering, national and local identities and recent changes under Towns. AI settlements respond to hunger and language needs.

## 0.11.22 · Crowded crossings and the frontier mine

- Travellers caught in a crowd can back out of a bottleneck and let others through. Temporary harvesters finish their last delivery before returning to ordinary work.
- Haulers recheck depot ownership and construction status. Both Frontier choices now start with identical iron stocks and industrial buildings.

## 0.11.21 · Weather preparation and local intelligence

- Prepare threatened towns before storms, fire, drought and flooding. Evacuees need real beds and local crews need supplies.
- Fund eight days of counterintelligence at staffed civic offices and watchtowers. Ageing reports lose reliability, and conflicting observations show a range.

## 0.11.20 · Food recovery in dense capitals

- Developed AI settlements running low on food can use idle workers for three-day harvest shifts. They leave four free workers, honour direct orders and deliver actual crops before returning to other work.
- Rival planners look for fertile ground near storage and add staffed windmills where at least two working fields benefit. Projects still cost normal materials and labour.

## 0.11.19 · Treaty trains

- Freight access plus a supply contract unlocks surveyed links to a visible partner's freight station. Schedule iron, grain or emergency aid from the exporting end.
- The seller provides round-trip fuel. The buyer pays when the receiving crew unloads the shipment. A cancelled deal returns unpaid stock to the origin without counting a sale.
- AI partners with the technology and materials can invest in stations, track, loading crews and trains for active trade agreements.

## 0.11.18 · Leadership ballots and revolutions

- Sustained strikes in a disloyal capital can trigger a leadership challenge. Town details now show the spokesperson, supporters, military backing and review date.
- Fund relief to retain the leader, or call an early ballot to keep the current form of government. Ignoring an entrenched movement can bring civilian reform or a military takeover.
- An absorbed member's unresolved motions lapse. Crews, travellers, train cargo and vessels stay attached to real assets across repeated political splits.

## 0.11.17 · Naval diplomacy and blockades

- A rival that cannot reach an iron mine by land can negotiate deliveries and threaten a nearby port. Its fleet must be able to make the voyage, pay for it and withstand the opposition it can see.
- Shipyards can build escorts under AI control. Damaged ships, exhausted supplies or peace can bring an expedition home.
- The embassy reports control of the berth. A blockaded port suspends commercial unloading, including neutral imports, until the water is clear.

## 0.11.16 · Shared routes and treaty transfers

- Travellers can reuse the same clear stretch of ground while keeping their own destinations, road choices and collision checks. Construction refreshes nearby grid edges.
- A distant town changing hands no longer cancels unrelated freight, construction deliveries, military supply or moving households. Transferred recruits stop reporting to companies across the new border.
- Added route comparisons, a transfer regression and population tests up to 50,000 in PERFORMANCE.md.

## 0.11.15 · Large settlements and fairer travel

- The minimap draws building and unit contacts as one reusable layer. The overview shows 24 reports at a time. Long company names wrap, including at 110% HUD scale.
- Route requests keep their place during congestion and across a save. Manual orders and loaded carriers get a short head start. Travel times can change when many people request a new path together.
- The mature 5,000-person test reached median 79.05 FPS at 1280 × 720 and 74.00 at 1920 × 1061 at about 4× speed. Slow frames remain during saves and daily updates. See PERFORMANCE.md for the matched measurements.

## 0.11.14 · Strategic map and save performance

- Performance has a 15-second preview with automatic rollback. Choose building detail, animation range, shadow quality and automatic zoom detail. Strategic labels show visible company strength.
- Distant homes and fields share render batches. Roof tiles join each building's static mesh. Selected, damaged and active project sites retain their detailed models.
- Save files use compact JSON with the existing format and backup checks. The writer reports encoding, verification and disk time separately.

## 0.11.13 · Workforce and project controls

- Filter Automation by settlement, show only construction and repairs, or open a company's orders and supply settings. Use staffing sliders to balance minimum and maximum headcounts.
- Check a project's remaining materials and locate reachable depots with free stock. Repair crews now work alongside permanent staff. Automatic carriers respect dedicated builders.

## 0.11.12 · Administration acceptance

- Housing previews include edge plots and check access to a sample site. Review all current blockers and move a saved zone to the camera centre.
- Paid training and travelling replacements follow company mergers. Demobilise troops after disembarking. Guards stop marching to a post if it falls.

## 0.11.11 · Military command and combat

- Infantry, archers, scouts and flag bearers each have 15 new voice lines. Selection, movement, attacks, patrols, exploration, holding ground and stance changes have distinct replies. Flag bearers lead a group call.
- See infantry wind up and brace, scouts lunge, archers draw, loose and reload, and standards rise near fighting allies. Weapon trails, arcing arrows and hit reactions follow the attack. Seven spatial sounds cover swings, bow releases, shield and blade contact, knife strikes, arrow impacts and armour.
- Assign a company to guard a building. Request a limited number of recruits at each barracks, cap automatic training and keep control of manual orders.
- Find a hungry soldier and send them to a selected food depot from **Companies → Supply**. National Overview now reports actual harvests, missed wages and unpaid military upkeep. Death notices include the location and cause.
- Remap camera, combat and management keys under **Keyboard shortcuts**. Change two keys together to swap them, or restore the defaults.
- Distant units use simpler models at small screen sizes. Road, terrain and path checks reuse calculations. Existing saves, governments and presets remain compatible.
- The benchmark reports time spent in the Housing panel separately. Add `--benchmark-continuous` to the camera path to keep the simulation running throughout.

## 0.11.10 · Citizens and countryside

- Citizens have two brighter voices and 26 spoken replies. Send a worker to a forest, quarry, iron deposit or harvest to hear task-specific lines. Workers also acknowledge queued jobs and release orders.
- Hear nearby footsteps and tool strikes in time with the animation. A quiet outdoor soundscape fades with distance and nightfall. **Mute sound effects** silences voices, tools and ambience independently of the score.
- Zoom closer for a lower camera angle, detailed faces and clothing, a running stride, shifting loads, and distinct hammer, axe, pick and sickle motions. Archers now draw a visible arrow and infantry brace their shields on impact.
- Added wind in trees and grass, moving cloud shadows, textured roads, warmer sunrises and sunsets, and shallow water with waves along the shoreline. Use **Reduce decorative motion** for a calmer view.
- Existing campaign saves and presets work without conversion.

## 0.11.9 · Administration and command

- Reduced mature-world building draw calls and border sampling. The housing panel links to unfinished sites and their materials. Automatic carriers now account for recent delivery rates and competing depots and wait before releasing surplus capacity.
- Zones follow changes to nearby town boundaries. Detached and captured zones keep their records and explain why new construction is blocked.
- Fixed housing drags that ended before mouse release. Add, edit and pause individual zones, set town targets or request one paid house. Manual site staffing has its own switch.
- Manage named companies, templates and replacement budgets. Recruits travel to their unit. With local inventories, soldiers take real food and can receive deliveries from automatic carriers.
- Added a searchable national overview, workforce controls, low-ration warnings, worker queues and route inspection. New panel shortcuts default to F2–F4.
- Added detail presets, ground cover control, HUD scaling, a performance readout and faster spectator settings. Reduced off-camera unit work and moved automatic save encoding and writing off the main thread.
- Upgraded campaign saves to schema 24. See [performance results and limits](PERFORMANCE.md) and [implementation status](IMPLEMENTATION_STATUS.md) for outstanding expansion work.

## 0.11.8

- Signing or ending a treaty that leaves gate access unchanged no longer triggers a global route refresh. Military passage and its withdrawal window still update routes. The mature 5,000-person comparison requested about 19% fewer routes.

## 0.11.7

- Embassies and funded relief votes can pledge emergency grain to a named settlement. Workers or cargo ships deliver the food from actual donor stock. The receiving treasury pays nothing, and the chronicle links the delivery to the affected town.

## 0.11.6

- Iron and grain agreements can use crewed cargo ships between stocked ports when land deliveries are unavailable. Ships keep their cargo through reload and wait out a blockade. Revoking access sends a shipment back without charging the buyer.

## 0.11.5

- An independent successor can reunite with its original state through a charter approved by both electorates. Reunification transfers existing residents, property, savings and reserve-loan obligations. The former state's ID, flag and chronicle remain available in the campaign history.

## 0.11.4

- Cached repeated terrain walkability samples at their original coordinates. In two matched runs from a 4,562-resident campaign, median tick time fell from 11.85–12.29 ms to 8.22–8.35 ms. All four ending saves were byte-identical.

## 0.11.3

- AI forces in limited mine disputes focus on the objective and its military defenders. A sustained garrison can suspend extraction without transferring the mine's ownership. Peace reopens the mine and recalls the expedition.
- AI governments space peace proposals apart. A war ends when an original belligerent loses its last resident. Outstanding agreements with the defunct party expire, and unrelated wars continue.

## 0.11.2

- AI nations place new factories away from housing where possible. Plants that contribute to unsafe air at occupied homes pause until conditions improve. Councils can fund clean air standards, and the chronicle records closures and reopenings.
- In local-inventory campaigns, iron and grain contracts use worker shipments and payment on arrival. Offer freight access from the embassy to open trade without granting military gate access.
- The Frontier scenario now opens with a documented tariff grievance. A funded early iron contract can resolve it, and an ordinary AI demand can escalate if the seller declines.
- Reused each home's daily pollution calculation across its residents. Verified conservation when a shipment is saved in transit and when a trade route is revoked.

## 0.11.1

- AI nations anticipate food shortages, staff nearby farms and depots, build timber production earlier, and seek rationing or grain imports when supplies fall. Eating a meal reduces damage from ongoing hunger.
- Peace offers can include reparations, territorial transfer of an inhabited frontier settlement, a demilitarised area and a local food charter. Signed transfers move existing households and assets with the same settlement ID.
- Save and reload checks cover a settlement transfer, reparations, and a demilitarisation clause.

## 0.11.0

- Added a shared strategic planner for fogged and open maps. AI nations assign home reserves, choose targets from permitted observations, and reconsider operations when supplies or morale fall. The campaign overview shows the observer's strategic plans.
- Added a diplomatic mine dispute with a deadline, national-stockpile iron deliveries, coalition checks, war exhaustion and one-time reparations. The Frontier scenario offers a playable starting dispute.
- Added negotiated local food charters and peaceful recognition of regional referendum results. Existing maps retain founder-era identities, and a twenty-nation opening can gain a twenty-first state.
- Added resident and present population overlays, dated standings, revised charts and CSV/JSON statistics. Standings are separate from victory conditions.
- Added optional seasons and natural hazards, domestic currencies, grain purchases and household communities. Embassies support travelling intelligence agents and licensed relocation. Diplomatic leagues and the congress can vote on aid, admission, trade restrictions and treaty proposals.
- Added two world wonders and two national monuments with build costs, staffing, upkeep and functional effects.
- Moved the railways shortcut to remappable **C**. **Q/E** rotate the camera, and text fields and panels suppress world input.
- Reduced movement query allocations. Added optional stage and route profiling, population ranges, all-tick timing and headless throughput to the campaign runner. Campaigns use save schema 23.

## 0.10.6

- Added 24 government types and 48 exclusive traits. Competitive options include Esport Organization, Football Club, Motorsport Team, and Boxing Gym. New business options include Restaurant, Car Brand, Clothing Store, Banking House, Railway Company, Shipwright Guild, Mining Syndicate, and Architects' Guild.
- Added Pirate Republic, Free Port, Nomad Confederacy, Ranger Compact, Mountain Hold, University Senate, Workers' Cooperative, Research Collective, Municipal League, Agrarian Union, Trade Union, and Imperial Bureaucracy. The Temple Dominion appears in the designer as Theocracy.
- Added leadership rules for team boards, supporter elections, food-worker seniority, corporate boards, retail guilds, and port crews.
- The nation designer filters the 36 governments by category. Generated nations can use the complete roster, and presets and campaign saves keep the chosen policies and traits.

## 0.10.5

- Split construction into Civic, Food, Economy, Defence, Transport, and Industry tabs.
- Made the construction panel narrower and grouped it with worker orders, control groups, the queue, and placement feedback.
- Anchored the square minimap and its flag shortcuts above the bottom edge so they stay on screen.
- Expanded the HUD and map to fill the window across aspect ratios. The new Display menu saves windowed, maximized, and borderless fullscreen preferences.
- Centred the nation designer at smaller window sizes and preserved the map's proportions in save thumbnails.

## 0.10.4

- Campaign switches release their audio streams. The game only creates remembered-building scenes when fog of war is enabled.
- The graphical Windows smoke closes without Godot's instance-leak warning.

## 0.10.3

- Local grievances can prompt petitions and strikes. A negotiated relief payment transfers treasury funds to the workers and ends the stoppage.
- The chronicle groups nearby combat into named engagements, links commanders and biographies, and distinguishes military and civilian losses. Deceased citizens retain their final records and can pass savings to living children.
- Sustained garrisons can occupy inhabited settlements in wartime. Occupation affects local production and Dominion progress until the settlement is relieved or peace is signed.
- The atlas supports date jumps and bookmarks during play. Spectators can focus on major events or pause when they occur.
- The campaign save library keeps a thumbnail of the live map when saving from a menu.

## 0.10.2

- Added Continent and Archipelago settings. Existing saves keep the classic terrain generator.
- Cargo ships can carry settlers and dock supplies to an independent coast. The same passengers build a port and found a settlement.
- Crewed enemy warships can blockade nearby loading, unloading and landings until the ships depart or the war ends.
- Archipelago AI can build coastal docks, launch scout vessels and send them on exploration voyages.

## 0.10.1

- Companies form single file through friendly gates and spread back into formation beyond the passage.
- In local inventory campaigns, soldiers carry meals. Nearby depots supply them or you can assign workers to carry rations into the field.
- Households buy delivered textiles at staffed markets, using their savings. Market receipts go to the treasury.
- Research partnerships let staffed scholars share work on known technology and pay for contributions through their treasury.
- Reduced allocation during navigation and added labels to historical graphs. Statistics exports now have graphical smoke coverage.

## 0.10.0

- Added charcoal fuel, steel, tools and textiles. Workers run factories with real inputs, storage limits and local pollution. Clean air standards reduce emissions.
- Added freight stations, track surveys, repairs and scheduled trains with physical cargo and shared-block signals. Enable local inventories to build a freight railway.
- Added sandbox, Dominion, Prosperity, Scientific Leadership, Diplomatic Union and Endurance campaign settings. Federation charters require ratification by each government's eligible voters.
- Added all-AI spectator games, nation viewpoints, citizen follow, 5× and 10× speeds, and an uncapped option that displays achieved ticks per second.
- Added historical statistics and JSON/CSV exports. The atlas and statistics display the latest recorded ten-day samples.
- Added a Windows x64 export preset. Existing campaign saves preserve their original scenario settings and material balances.

## 0.9.0

- Added military companies, experienced commanders, fatigue, stances, rally points, queued orders and demobilisation.
- Added a national chronicle, citizen register, household representation and funded council motions.
- Added a read-only historical atlas and a staffed research programme with prerequisites, queues and upgrades across seven fields.
- Added coastal yards and five ship classes with citizen crews, passenger seats, cargo holds and water routes.
- Added development modes for reconnaissance, physical depots and freight, residential relocation, and diplomacy.

## 0.8.1

- Added five upgrade levels for houses, roads, Town Halls and Civic Offices. Workers can repair damage or rebuild historical ruins. Older paved roads retain their original speed.
- Replaced scaling construction models with foundations, framing and scaffolding. Road surfaces show their current level.
- Added seven cosmetic building styles with rotating previews in the nation designer. Architecture persists in presets, saves and individual structures.
- Added day and night lighting, occupied windows, pastures and staffed windmills, plus constant daylight and reduced motion and effects settings.

## 0.8.0

- Added solid building footprints, perimeter work positions, shared gate passages and rerouting when access changes.
- Added saved control groups, idle-worker cycling, configurable speed keys, and full construction previews with costs and road or wall drafts.
- Added named saves, campaign-specific quicksaves and autosave rotation, recoverable backups, and access to the original save slot.
- Added four map sizes, one-nation sandbox setup, up to 20 starting nations on Huge maps, and a searchable national directory.
- Added persistent named settlements, a town directory, local specialisation, loyalty breakdowns and governor priorities. Remote communities can form around sustained work and occupied housing.
- Added a headless campaign runner and structured records for births, offices, deaths, recruitment, raids and settlement changes.

## 0.7.0

- Rebalanced new campaigns around five starting workers per nation, food-supported births, starvation, and housing pressure.
- Added selectable housing areas, separate crop plots and farmhouses, and stone walls with friendly gates and watchtower links.
- Added a Flag Bearer with a nearby morale and damage bonus, more flag displays, and animated cloth banners.
- Added original worker and soldier acknowledgements for selection, movement, gathering, building, and military orders.

## 0.6.0

- Roads snap to front entrances and create paved approaches.
- Workers and military units compare road and off-road travel times and replan as roads are completed or removed.
- Added a double-click Windows launcher and an original looping campaign score with separate mute controls.

## 0.5.0

- Grouped connected road plans into paving routes. Assign workers to one segment to start a crew that continues along the route.
- Added continuous road surfaces, visible survey lines, and a route-level queue entry.
- Added class equipment and clothing, distance-driven walking, moving equipment, carried supplies, and distinct work and combat poses.

## 0.4.0

- Placed construction sites now wait for manual orders. Select workers and right-click an unfinished site to assign a crew.
- Made citizen-led housing opt-in and persisted automation settings and manual orders in campaign saves.
- Added original foley for unit orders, harvesting, deliveries, construction, infantry and archery, with an in-game mute control.

## 0.3.0

- Added the three starting nations to the preset selector, a shuffled setup lineup, and procedurally generated matchups.
- Expanded the government catalog to 12 and added exclusive traits, citizen leaders, hereditary succession, elections, and rotations.
- Added selectable work crews, repeated gathering and delivery, ore and food targeting, specialized drop-offs, and work order persistence.
- Updated terrain materials, ground cover, water lighting, roof tiling, buildings, and humanoid unit animation.

## 0.2.0

- Added a nation designer for the player and both rivals with custom names, mottos, colours, six flag patterns, and PNG, JPEG and WebP flag import.
- Added a reusable nation preset library and embedded imported flags in campaign saves.
- Added six governments and eight traits with playable trade-offs, government-specific tax limits, and rival priorities.
- Added flags to key buildings, the HUD, the minimap and the nation overview. Updated save migration and verification.

## 0.1.0

- Created the Godot 4 C# Windows project and original procedural terrain, buildings, foliage, water, and citizens.
- Added seed configuration, the RTS camera, a construction catalogue and queue, live inspection, a minimap, and campaign save and load.
- Implemented paid construction, housing and births, citizen jobs and hauling, five resources, and a taxable treasury.
- Added building, population, and military influence, political view, infantry, archers, scouts, and two autonomous rivals.
- Added a standalone simulation check and a Godot smoke test. Verified compilation and Windows rendering on Godot 4.4.1 .NET.
