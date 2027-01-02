# Playing The Seat of Power · 0.18.20

Use [Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) in the installed checkout. If you have the Windows archive, extract the entire folder before starting **SOVEREIGN.exe**.

### Worker spacing

A hauler can now walk straight between two workers standing 72 cm apart without dropping cargo or waiting for them to move. Workers still need a clear route around buildings, walls and impassable ground. The smaller movement radius leaves the area you can click unchanged.

### Military uniforms

Zoom in on a company to see the differences. Infantry wear overlapping waist plates. Archers have a swept hood, scouts a broad brim and short coat, and standard bearers a high cap and split tails. Militia wear a leather jerkin. Look for a pointed helm on spearmen, a tied headband on slingers and a heavy shoulder wrap on clubmen.

Each nation dresses for its own age. Compare Bronze Age armour with the tall hats of the Industrial Age or the visors of the Space Age. A government change can alter the cut, facing colours and insignia. The flag and national colours still identify your side. Equipment, ranks and combat values stay the same until you change them through play.

The two rows below show the eight roles in the order listed above. Compare the [Space Age military directorate](../Graphics/regiments-space.jpg) with this Bronze Age monarchy.

![Bronze Age troops on parade](../Graphics/regiments-bronze.jpg)

### Deliveries to production buildings

Workers check the building's current recipe before dropping off a harvest or a warehouse shipment. A Steel Foundry accepts iron and fuel. It can produce and hold steel, but automatic haulers won't bring steel back to it. **Storage** shows **Off** for materials the site doesn't need. With Local inventories, **Auto cap** shows the most a site accepts through automatic deliveries. Any lower **Maximum** you set still applies.

| Standard production line | Inputs for one batch | Automatic delivery cap |
| --- | --- | --- |
| Steel Foundry | 5 iron, 3 fuel | 25 iron, 15 fuel |
| Charcoal Kiln | 6 wood | 30 wood |
| Toolworks | 3 steel, 2 wood | 15 steel, 10 wood |
| Textile Mill | 5 wood, 2 fuel | 25 wood, 10 fuel |
| Power Station | 3 fuel | 15 fuel |

For a self-supplied foundry, select the finished building, open **Storage**, enable **Redistribute stock** and click **Apply storage**. Leave **Dedicated haulers** at **0** to use spare workers. They'll bring enough for two batches from accessible stores, subject to reserves and limits. A higher priority or minimum can bring in more, up to the cap. Haulers can collect steel and other surplus without taking back the working supply of iron and fuel.

A change of recipe updates the limits. If a shipment no longer fits, the worker keeps the spare goods for another destination. Existing supplies remain usable. Manual freight routes keep their own targets. In shared stockpile campaigns, the same filters guide drop-offs and supplies remain available nationwide.

### Storage priority

Select your preferred warehouse and open **Storage · Normal**. Choose **Critical**, tick the resources you want and click **Apply storage**. Leave the other stores at Normal. You can change this while a worker is on the way back with a harvest.

![Storage rules for a Critical warehouse](../Graphics/storage-priority.jpg)

Workers try **Critical → High → Normal → Low**. They skip **Disabled** stores and unticked resources. If a store is full or unreachable, they try another one. Within a priority they favour shortages, suitable drop-offs and short trips. If there is nowhere to unload, they keep their goods until space opens. You can still use stock already in a disabled store. Gold goes directly to the treasury.

**Shared stockpile** campaigns use priorities and filters to choose drop-off points. With **Local inventories**, each depot has its own supplies and these additional controls.

* **Minimum** protects an amount from automatic transfers and gives shortages first claim on incoming goods. Residents and builders can still use it.
* **Maximum** limits incoming harvests and redistribution. Enter 0 to use the building's automatic limit or the full capacity of a general store. Lowering a limit leaves the goods intact. A worker carrying more than will fit can deliver the rest elsewhere.
* **Redistribute stock** lets a store draw from other stores to meet minimums, collect surplus from lower priorities and send away excess. Your regular warehouses, Town Halls, farmhouses, granaries and resource camps can supply the goods. Specialised buildings such as ports only join if you enable redistribution there. Manual freight follows its own route and limits.
* **Dedicated haulers** reserves up to eight workers for trips to or from this store. Set it to 0 to borrow idle workers. The assigned count can take time to rise if people are busy. Leave **Redistribute stock** off if you only want to direct new harvests.

For example, to keep a building district supplied with wood, give its warehouse High priority. Set a minimum of 20 and a maximum of 90. Set a minimum at the Town Hall too if you want to keep supplies there. Turn on redistribution at the warehouse and assign two haulers. To undo the settings, choose **Reset defaults → Apply storage**.

### Built-in nation traits

In **New campaign → Saved nations**, choose one of the [103 built-in nations](../NationPresets.md) and click **Use**. Each starts with four traits. If a remembered lineup shows two, loading the built-in preset again applies its new traits to that slot. Choose **All traits** to customise the combination.

### Forests and Tree Farms

A mature tree yields **four loads** of wood before it falls. Right-click a tree with workers selected to start chopping. They look for another nearby tree after the last load. A **Lumber Camp** serves trees within 22 m. Select it to check remaining timber.

Build a **Tree Farm** in **Construction → Economy** for 8 food. Up to two foresters plant a circle with a 10 m radius, starting around the farm. To move the circle, select the farm and right-click open ground within 36 m, or choose **Set planting area**. **Plant around farm** restores the default. Existing saplings keep growing when you move the circle.

Foresters replant cleared roots first, then fill gaps. Keep the green circle inside a Lumber Camp’s range for a renewable wood supply. A sapling needs three in-game days to mature. The site panel shows mature trees, saplings and remaining loads.

New maps mark steep slopes with exposed rock. Units must take a pass or go around where the land rises by 0.78 m or more per horizontal metre. Older campaigns retain their original hills, deposits and movement limits.

### Flags, workers and scouts

**Flag background** appears in the nation designer when you import an image. Pick a colour for the transparent areas and check the preview. You can save that choice with the nation. **Use designed flag** brings the pattern and its accent back.

**Free worker rally point** is available on completed Town Halls, Meeting Houses, Civic Offices and Elders’ Circles. Select one, then right-click accessible ground or use **Place on map**. The green flag gathers available workers. If several buildings have flags, workers favour the one from the building nearest their home. You can pause, resume, move or clear each point. Workers remain available for jobs while walking. A worker on hold stays put until released. Deliveries, queued orders and rest take priority.

**Scout packs** appears when you select a land scout. Move within 4.5 m of a friendly Town Hall or food store entrance. Choose 15, 30 or 60 standard days of rations. An empty 60-day pack takes 39 food. The panel shows the maximum cost for the scouts in reach. Top-ups draw only the difference and respect emergency reserves. With local inventories on, the nearby store must have food. With shared supplies, the scout eats from the pack before returning to shared meals. Riding, exertion and ration policies can change how long supplies last.

### New campaign settings

**New campaign** recalls your last seed, map, victory rules, simulation options, progression, food settings and nations. To try another map with the same rules, choose **Randomize**. Use **Shuffle rivals** to keep the first nation and draw new opponents.

Choose **Defaults** to reset the rules and lineup or **Last setup** to undo edits. **Remember setup** updates the stored choices when a campaign starts. Uncheck it for a one-off game. **Back** leaves your previous setup intact.

### Campaign controls

Right-click a construction tile to pin or unpin it. Open **Pinned** to build from the same favourites as the construction catalogue. **Queue → Waiting only** shows projects with no crew. A connected wall or road run counts as one project.

Open **All items** to search national resources, food, livestock and supplies. Use the arrow beside **Chronicle** to fold dispatches. **Build** folds and restores the construction palette. [See the updated controls](../Graphics/Command/README.md#read-the-campaign-map).

Double-click a foundation to select unfinished sites in view. Choose **Assign crews**, **Prioritise all** or **Cancel sites**. Review the affected sites before confirming cancellation. Blue lines in the placement preview show road clearance. Aim a watchtower at an existing friendly wall to replace that section.

### Building upgrades

[Play 0.18.20](../../Play%20SOVEREIGN%200.18.20.cmd) and double-click a building to select matching buildings in view. To select matching buildings across your nation, use **Ctrl+B**. Hover over **Upgrade all** to check the maximum cost, then click once to order one level at each eligible site.

With **Auto work** on, free builders take the orders as crews become available. To review just the skipped sites, place the order in the [Batch panel](../Graphics/Command/README.md#upgrade-several-buildings) and choose **Inspect** beside the skipped count.

### Buildings and terrain

For the closest view, choose **High** or **Ultra** under **Performance → Buildings**. You can keep your current **Citizen detail** setting.

Zoom in on a market to see the uneven edges of the paving stones, rows of roof tiles and timber braces under the eaves. At night, lamps light the stall and nearby windows. Start an improvement to see the carpenters’ platform. Outside town, follow the grass up a rocky slope or look for a dark strip of wet sand where waves reach the shore.

### Preparing the map

When citizen or building detail is set to **High** or **Ultra**, you may see **Preparing the map…** for a few seconds. The clock stays still while the game prepares close and distant views, including lighting, crops and dust. Your camera returns to its starting view before you take control.

In a large campaign the autosave preview may show the scene just before dawn. Loading the save still takes you to the start of the new day.

### Citizens and soldiers

[Play 0.18.6](../../Play%20SOVEREIGN%200.18.6.cmd) and open a saved campaign or start a new one. In **Performance**, set **Citizen detail** to **High** or **Ultra**. Zoom in on a woodcutter or a soldier to see faces, fingers around a tool, folds in sleeves and overlapping armour. Try a farm during harvest for straw hats, curved sickles and baskets of produce.

As you pull the camera back, the game switches to simpler models for large groups. You can adjust **Citizen detail** independently of **Buildings**.

### Lighting and materials

[Play 0.18.5](../../Play%20SOVEREIGN%200.18.5.cmd) with your regular campaign library and settings. If you started a campaign in the [0.18.5 preview](../../Play%20SOVEREIGN%200.18.5%20Dev.cmd), use [Open checkpoint](#open-a-checkpoint) to continue a copy. Both versions share your nation designs.

Choose **Performance → Buildings → High** or **Ultra**. Zoom in at a marketplace for brick, wood and ivy detail, at a harbour for wave reflections, or at a farm for moving wheat. At night, turn on window lights to see lanterns light the ground and nearby walls. Ultra adds more shadow and reflection samples. If you need a lighter GPU load, set **Buildings** to **Medium**.

### Sound and scenery

The default **Forest lo-fi** score plays on the title screen and during campaigns. Open **Menu → Sound mix → Playlist** to change what plays.

| Mood | Pieces |
| --- | --- |
| Enchanted woodland | The Hidden Glade, Where Fireflies Sleep, Moonlit Water |
| Wind through tall grass | Wind in the Clover, Watching Clouds Drift, Dandelion Wishes |
| Childhood memories | Paper Kites, Rain on My Old Window, The Long Way Home |

![Playlist showing the nine Forest lo-fi tracks selected](../Graphics/forest-playlist.jpg)

Choose **Original score** for the nine earlier pieces, or **All tracks** for all 18. Tick or untick individual songs to make your own mix. Leave one selected to play it on repeat. **Next track** skips a song without removing it. The game shuffles the enabled tracks and favours unplayed pieces that fit the time of day.

Changes play immediately. **Save playlist** remembers your selection and levels for future launches. **Cancel** restores the previous settings. **Defaults** restores Forest lo-fi and all volume sliders. Use **General → Music** to adjust the level. **Mute music** pauses playback, including an ongoing crossfade.

At night, the window lights follow the shape of the building. On the round Town Hall, look for the two small windows either side of the doorway.

![Night lights fitted to the round Town Hall](../Graphics/round-hall-night.jpg)

New profiles start on **High**. Zoom in on a town or harbour to see the new models. In **Performance**, set **Buildings** to **Ultra** for 4× multisample anti-aliasing. **Citizen detail** controls faces, clothes and armour separately. For a lighter GPU load, try **Medium**.

### Indoor work and research

Workers walk inside once they arrive for a shift at an enclosed building. Look for the swinging lantern beside the entrance. Schools and research sites have blue lights, medical buildings have green lights and hot workshops throw sparks. With **Reduced motion**, the lantern stays still. It shows that workers are present. Check the production panel for shortages or stalled batches.

Select a workplace to see the number inside. Use **Staffing → View assigned workers** to find and reassign staff. Farming, gathering, deliveries, construction and outdoor market work stay visible.

In the research tree, click an age number or a technology card. The age beside **Research all technology** shows which age the order covers and how many technologies it will add. Choose the current age or return to an earlier one. The button covers all eligible fields, even when search is active. It keeps your current queue and automatically refills the eight active slots from the plan. Existing pause, research management and age advancement settings stay in effect.

### Display settings

On a fresh Windows profile, 0.18.10 caps the game at 60 FPS and turns VSync off. If you have saved performance settings, the game uses your saved frame limit. Choose **60 FPS** under **Frame limit** to match the Windows tests.

If you see screen tearing, close the game and add these lines to `override.cfg` next to `SOVEREIGN.exe`. If the file already contains a `[display]` section, add the setting there. Restart the game to apply it.

```ini
[display]
window/vsync/vsync_mode.windows=1
```

Remove that setting to restore the release default. The separate **0.18.2 Dev** launcher supports `SOVEREIGN_USE_VSYNC=1` for preview H.

### Open a checkpoint

The official build uses the regular Windows campaign library under `%APPDATA%\Godot\app_userdata\SOVEREIGN\campaigns`. Keep copies of older saves before writing in format 31. Earlier builds may be unable to read an upgraded campaign.

To continue a preview world, use **Open checkpoint** in the campaign library. Choose a copy of the saved JSON or compressed JSON file. For the 0.18.5 preview, look under `%LOCALAPPDATA%\SOVEREIGN\SeatOfPower-0185\Godot\app_userdata\SOVEREIGN\campaigns`. For the 0.18.4 development build, look under `%LOCALAPPDATA%\SOVEREIGN\SeatOfPower-0184\Godot\app_userdata\SOVEREIGN\campaigns`. For 0.18.3, look under `%LOCALAPPDATA%\SOVEREIGN\SeatOfPower-0183\Godot\app_userdata\SOVEREIGN\campaigns`. For 0.18.2, look under `%LOCALAPPDATA%\SOVEREIGN\SeatOfPower-0182\Godot\app_userdata\SOVEREIGN\campaigns`. For 0.18.1, look under `%LOCALAPPDATA%\SOVEREIGN\SeatOfPower-0181\Godot\app_userdata\SOVEREIGN\campaigns`. For 0.17.23, look under `%LOCALAPPDATA%\SOVEREIGN\SeatOfPower-01723\Godot\app_userdata\SOVEREIGN\campaigns`. The checkpoint opens paused as a separate campaign. [Personal nation designs](../NationPresets.md) already use the shared library.

### Find the next available decision

Open **Government → Unique mechanic**. On the action list, choose **Why blocked?** to see which choices share an unmet requirement. The number on the button counts blocked choices on this page, including ones hidden by search, **Ready now** or **Protect cash**. Meeting one requirement can reveal another. Opening or closing the list spends nothing and leaves your orders alone.

* **Recall Democracy (#054)** has three ways to handle dissent. Hear petitioners who have yet to speak this term. Publish a confidence report to gain three trust at a cost of two legitimacy. Once signatures exceed one third of voters, refer the matter for a binding election tomorrow. A majority can force the vote after the opening two days.
* **Compassionate Commonwealth (#579)** needs a nearby volunteer on the same shore as the client. Open priority care, choose a helper and keep them close for two visits. If hunger reaches 12 during the case, **Arrange nutritional support** draws from a local pantry. Secure housing, reduce need by ten and bring hunger below 20 before the five-day case expires.
* **Maritime governments** can need a staffed dock and a vessel even on a continuous coastline. After opening their charter, eligible computer nations can plan a first civilian vessel on a connected map. They check wages, stocks, food supply, personnel and routes. The player keeps control of their own ports.

### When local deliveries fall short

With food automation and distribution enabled, neighbours, staff and relay teams make their usual deliveries first. If a home still needs food, an available resident walking back there can collect a small parcel. Both walks must be possible and a store must have food to spare. A manual order, existing cargo or a paused plan prevents this collection.


### Cover a short payday

Open **Treasury** and look under **Next payday**. Choose **Allow payday collections** if you want eligible residents to help cover missing wages. This starts off. No money moves when you press the button. You can stop future collections at any time.

The treasury first settles sales, eligible loans, shopping and commissions. If the payroll still comes up short, willing adults may give up to two gold. Donors keep at least 15 gold, or 30 if their happiness is below 65. No one gives if the pledges cannot cover the gap. Look under **Households** for individual gifts and under **Treasury** for the last collection and lifetime total. These are gifts. Only payroll notes earn repayment.

For repeated shortfalls, check the number of traders at work, the route to the marketplace, current fees and the reserve for your next payroll. A collection depends on residents still having savings.

### Designing a nation

With two traits selected, **Fill last two slots** offers a compatible shared pair. Hover over the button to compare starting rates after bonuses and limits. Selecting it keeps your first two choices. In a campaign, open **Government → Legislation** to review a law in force or appeal a failed promise. The top-left notice opens the relevant page. See [public hearings](Programmes.md#hear-a-case) for deadlines, witness fees, joint reviews and the effect on political support.

### Personal career orders

Start a personal goal under **Government → Unique mechanic**. Choose **Review next career order** after selecting your path or taking a decision. Read the cost and who will be affected. **Confirm career order** applies the indicated order, while **Cancel** returns to the board. If the offer changes before confirmation, open a fresh preview. Only one step is shown at a time. You can still use the normal construction, labour, research, cabinet and legislative controls.

| Government | Playing the goal |
| --- | --- |
| #656 The Protagonist | Choose the builder or scholar path before starting work. Publish each chapter when the corresponding completion appears in national history. |
| #682 The Gamer | Collect food, building and discovery medals. The adviser prioritises missing medals. The building must open after the round begins. |
| #685 The Teacher | Teach a civilian, review the proposed ministry and any minister who would be replaced, then keep the graduate in office until the next review. Two graduates must serve. |
| #686 The Inventor | Build and staff a farm, lumber camp and quarry. The adviser can suggest a specific automatic worker for a vacant workshop. Return that worker to automatic work when ready. Three productive days are needed per design. |
| #688 The Dreamer | Choose the vision before placing the site. Prepare food and building materials first. An unfinished site at the deadline still fails. |
| #693 The Gardener | Keep a grower working at the source, harvest on three days and connect four gardens. A worker who leaves to haul a harvest still receives credit. |
| #694 The Revolutionary | Complete hearings and build confidence. In the final phase you can review a bill with sufficient support that leaves existing laws in place. Enact it through a regular vote. |
| #695 The Nobody | Save completed chapters for public readings. Each reading costs two gold and requires 95% meals and no unpaid wages. Readings grant six trust each, and trust moves back towards 55 at each review. |

The Judge marks rulings already in the casebook. The Diplomat proposes 36-day non-aggression agreements during a challenge so that partners have time to attend three summits. The other nation can decline. The Explorer still uses **Send leader on survey** and **Return leader to automatic work**.

Construction orders request idle builders for that site only. Local deliveries, staffing limits and existing player controls still apply. A site that lacks workers can miss a deadline. Check the food stock before starting another project.

### Finishing the six field campaigns

* **The Genius (#657)** — Choose **Publish a forecast** before a lean period. A treasury above 27 gold can put twelve into escrow. A balance of fifteen or less at review releases the reserve. The harvest alternative responds to meal coverage below 90%. Complete two forecasts. A debrief teaches foresight without counting as a response.
* **The Conqueror (#658)** — Open a campaign register and include civilian frontiers before founding a town. Place a farm beyond the existing town's boundary. Build a nearby house, select workers, assign residents to that house and staff the farm. Maintain five residents for three reviews. Enter the gain and fund reconciliation. Reopen the register before the second campaign.
* **The Hero (#660)** — Look for existing cases of hunger, injury or homelessness. Select **Injury relief** to arrange immediate treatment, or supply the food or shelter needed by a resident. The named resident must recover within three days. Resolve three emergencies.
* **The General (#674)** — Establish the general staff. Study completed battles involving your nation, starting with the oldest eligible record. A new doctrine closes earlier records. Keep people fed and paid during three study days. Publish a lesson from each of three engagements. Formation training is always available once the study is ready.
* **The Rival (#684)** — Challenge a visible leader likely to remain in office for three six-day contests. The free contest and the paid family grants both compare real population growth. Grants cost nine gold, increase growth by 25% and reduce trade by 8% during the contest. Start with four free beds, five days of food and at least 99% meals. Ties break a streak. Both leaders must stay in office and maintain contact.
* **The Survivor (#689)** — Establish the field school. Meal coverage below 85% cost up to five trust per day until trust reaches 30. Start each recovery while the crisis is active. Restore meals to 95%, trust to 52 and health to 85 in separate plans. With wages paid and meals restored, a public accounting costs four gold and two authority. A recovery shift costs five gold and twelve fatigue for a volunteer. Each plan requires two consecutive successful reviews. Use the two-day extension before the deadline if needed.

### Opening a first market

Open **Treasury** and choose **Plan first market**. Check the price, distance from the capital and any requirements. The plan spends nothing. **Confirm market construction** places a single site and takes you there. Idle builders can take this job even if you have automatic construction staffing turned off. The order requests a minimum of two traders where capacity allows. It leaves the rest of your construction settings alone. Watch material deliveries and compare the number of traders assigned with those actually at work.

In Age 7 and later, a computer-run business with regular market sales can raise its normal wage tax temporarily to cover a narrow shortfall. It must be able to cover the bill with a margin, stay within both the charter limit and 30%, and feed its population. The adjustment leaves less pay in household hands. Pausing administration, wage relief, low meal coverage or setting a custom rate prevents it.

### Changing government

Open **Government → Constitution**. Pick the next government and choose **Suggest compatible traits** to fill the remaining slots. The adviser keeps retained traits and your manual picks. It favours the incoming government's signatures, matching pairs and goals. Review the rate changes and lost links. The comparison excludes laws and conditional benefits. **Clear replacements** removes the draft picks. Cancelling preserves the original charter.

### Reviewing a vote

Under **Government → Legislation** or **Reforms**, choose **Review vote and effects**. Read support, the cost after reserving wages and the new rates, including any law being withdrawn. In **Politics**, open **Recorded votes** to see the last 16 successful decisions. These are weighted positions at the time of the vote. The groups and parties in power today may differ.

### Character openings

**National history** lists up to 12 resolved personal challenges. A change of charter closes an active attempt. Your next leader or government can still read the result.

For #672, bind the atlas and start a field survey. Choose **Send leader on survey** for a normal civilian walking order to a known landscape within 100 m. The leader must be free of other assignments and stay provisioned. Survey work is checked at dawn. Use **Return leader to automatic work** when finished, then start another survey. You can issue a manual movement order for more distant landscapes.

See [the tested opening](CharacterCareers.md#an-opening-that-paid-wages) for The Merchant and The Collector.

### Electronics Manufacturer (#202)

When the computer runs the nation, open **Treasury** to compare the temporary wage tax with the ordinary rate. From Age 7, after eight device deliveries and with at least 50 residents, a short reserve can raise the rate for the coming payroll. Households take home less. The target is enough cash for today and half the next payday. The rate cannot rise above 30% or the charter limit. The computer reviews it each day. A human player keeps control of taxes.

### Returning guards

After households have eaten, independent guards on their way back to safety can still run out of provisions while stuck in traffic. Ordinary sharing and short handoffs come first. A computer-run town can then send a free market or warehouse clerk to a stalled group. Keep food distribution and supply automation enabled. The clerk needs an accessible store with unreserved food, a safe route to the group and at least two days of national food. Only the missing parts of the current meals leave the store.

### Dairy Cooperative (#445)

Fit a pasture with milking stalls. Keep a herder working there and leave space at a nearby store. If a booking failed, check **Prioritise milk** again. After the first attempt a new booking can target a reachable store that already holds three available milk. Until your first routed collection, this fallback needs a working herder and less than three milk still at the pen. The current round stays at the store you booked.

Open **Cooperative milk round** at the top left to see where the delivery is due and how much has arrived. Collect three milk above your reserve. Keep two places free at the original store. Cheese needs at least 8 freshness. Butter needs 1. The warning advances to today if the milk will spoil overnight. If the store fills up, you can spend one timber to add six freshness once. Insulation cannot extend the deadline.

After a successful routed pickup with local stores, choose **Churn butter at the pasture**. A working herd with three milk can produce two butter if the food reserve is safe. An unfilled order at this pasture ends when you switch. A carrier must bring the butter to a store before it feeds anyone. Collect the previous batch before churning again.

### Household deliveries

With local stores and food automation on, enable distribution to let a market or warehouse clerk help a household that could not reach food. Family members and idle neighbours get the first chance to collect. The clerk needs a walkable route to the house and to actual supplies. A staffed shop between outer housing and a full but distant farm can cover that last gap. Held orders, existing cargo, occupied sites and food reserves can block delivery.

### Guards and trainers

A returning AI guard held up in traffic can help hand one meal down a short queue. Every link must be within reach, with an open path, no fighting nearby and enough stock above the civilian reserve. Manual orders, companies, cargo and active assignments take priority.

In a Timeless AI town, an empty barracks can borrow a trainer from a farm with spare workers when food is secure. At least two farm workers and the required minimum must stay. When the town has less than four gold and lacks timber for a militia kit nearby, an automatic lumber delivery can favour a store within reach of a staffed barracks. The recruit still needs the full kit.

**If market construction stops during a payroll shortage**, choose **Locate market** on the top-left alert. It names the builder, material, quantity and depot. Check the path to that depot and the route back to the building. With local inventories, automatic construction and automatic staffing on, one delayed builder per morning can try a different supplier before pickup. Producers get first choice. Leave the site in place. Manual orders and loads already in transit stay with their carriers.

**Dairy Cooperative (#445)** can use eight wood at the pasture to build a collection cart for its first delivery. If the booking expires, select the same pasture and choose **Reuse the collection cart**. This books another collector without spending the wood again. The crew still has to deliver three milk before the new deadline.

**Coalition history** appears in the leader’s term record when there is an agreement to report. A broken promise stays on the original leader’s record. A successor who repairs it gets credit for the repair.

**If the meal warning appears at the top left**, open it to see **Food → Nutrition**. Use **Locate** to find a household, soldier or traveller. A high national food total can hide a blocked walk from a house to the nearest depot. In a local inventory game, check **Supply routes** and **Send emergency delivery**. If a house has no path to a store, put a farmhouse within walking distance and allow a porter to stock it. For a soldier, check **Military supplies**, the route home and the provisions carried.

When ordinary deliveries and swaps leave a home short despite adequate national stock, a resident on automatic work can pick up food on the way home. Leave food automation and distribution on. The resident needs free hands and a walkable route to both the store and the house. The parcel uses real supplies and leaves protected food alone.

A nearby idle resident on automatic work can deliver a parcel when the family cannot make the trip. Returning troops under automatic control can also receive a ration through two helpers near a depot. Each handoff needs a clear path. Blocked routes and protected stocks still matter.

If **Market income below payroll** appears, open **Treasury**. Compare the last market receipts with the next net bill. The panel shows how many traders are assigned and where the next worker could help. **Locate market** takes you to the suggested site when one exists. Traders earn income after arriving. Emergency sales end in Age 7.

Check the borrowing conditions in **Treasury**. New payroll notes need at least 40 trust, 99% meal coverage and Market days research before Age 7. The government must be active and residents need savings. Each lender keeps at least 15 gold.

With **199 Supermarket Chain**, check which hub has both fresh produce and customers. **Open a produce counter** sells one surplus portion for one gold to each of up to six nearby adults. A customer needs at least 16 gold.

If a marketplace has a full construction crew but stays at zero progress for several days, check the builders’ route to the depot. Try clearing access first. If deliveries remain blocked, save a separate copy before cancelling the unfinished site. Place the replacement near an accessible supply route. In an [Architects’ Guild replay](GuildRecovery01714.csv), the replacement opened 14 days after the order. Results depend on the town.

With **445 Dairy Cooperative**, fit the stalls and scout farther around the pen. Farmers can bring in visible milk animals up to 100 m away. The extra range only applies to the fitted pen. Keep feed, space and a route to the receiving store available.

If the fitted pasture is empty, enable capture and assign a herder. Once domestication is available, use **Equip a livestock survey** when no milk animal is visible in normal range and no drive is on its way. Six local wood buys 24 days of searching within 160 m. You still need a reachable animal.

With local stores, use **Build a collection cart** at the fitted pasture if you have animals and need your first delivery. Eight wood pays for the round in place of three gold. You need a collector and a working herd. Deliver three milk to the named store and set them aside before the deadline.

Open the full term record to compare missed pay, local meals and field rations. The report counts days with shortages, so a day can appear in several columns. Laws, reforms, repeals, public promises and hearing decisions count towards the leader in office when they take effect. A successor can therefore inherit a hearing and receive credit for resolving it.

Open **Treasury** to check next payday, review outstanding debts and opt into [resident payroll notes](FiscalAI.md#resident-payroll-notes). Under **Government → Automation**, protect one, two or four paydays from delegated spending. Your fixed reserve still applies.

Try [public programmes and charter exchanges](Programmes.md). Use **Government → Legislation → Sponsored legislation** for proposals, or **Show optional pledges on bills** for personal motions. Use **National traits** to fund a challenge. **Automation → National programmes** lets the delegate start eligible programmes. Leave it off for personal control.

Under **New campaign → Saved nations**, choose **Mine**. Your [saved nations and their flags](../NationPresets.md) carry forward across linked previews. Clear the search field if a design seems to be missing.

1. Open **Browse & compare** in the nation designer. Use **New in 0.16.2** to see the 486 new openings or **Personal goals** to find all 40 character governments. Search by name or catalogue number. Select **Use government**.
2. Pick up to four national traits. Open **Leadership** to adjust the founding government. For a Restaurant, turn on food inventories before starting.
3. During play, choose **Government** or press **Home**. Pick **Decisions** on the overview or **Unique mechanic** in the sidebar. Check the cost and requirements beside each choice. A leader must be in office. You can take one institutional action per game day.
4. Close the dashboard and let time advance. **Public opinion** shows the latest daily review. **National history** records decisions. **Projects** opens the conversion of a suitable national building. In **Automation**, use **Institution decisions** to delegate and adjust the treasury reserve. Leave it off to make the decisions yourself.

If your capital Town Hall has an empty teaching post in an Ages campaign, the serving ruler can still conduct government business there. This gives no free teacher, research or production. Reopen a paused hall and check any minimum staffing requirement, worker cap, occupation or exile if a decision is unavailable.

## Clothing Store

Choose [193 Clothing Store](ClothingStore.md). Design a pattern, use **Hand loom** if local textiles run short, then **Cut a pair**. Sell to a resident who can keep one gold after paying. If nobody qualifies, drop the price or give away a piece. With a pattern and one textile, **Mend work clothes** brings in two gold per client. Clients wait five days before buying again. Repairs earn no seasonal credit. In the last three days of a season, use two more local textiles and three gold to pack a launch. Empty the old rack before the deadline in the upper left. Earn the medal by selling a matching garment in all four seasons.

## Merchant Republic

Choose [194 Merchant Republic](MerchantRepublic.md). Register two families. While markets are locked, learn **Market days**. A sponsor with three gold can pay two to run a four-day stand at an open hall with three wood. Each family can complete one stand. Once you can build a market, staff one near the capital, bring two wood nearby and choose **Market expedition**. Deliver to a different resident on each of two days before time runs out. Use the house’s endorsement to back its caucus, or get a second endorsement from the other family and negotiate a joint charter.

## Software Cooperative

Choose [195 Software Cooperative](SoftwareCooperative.md). Install Freight, fund support and promise three uninterrupted reviews. Wait for the audit to finish before expanding. Activate a compatibility bridge, then add Research and Construction. Check wages and remaining credits as you go.

## Car Brand

1. Choose **192 Car Brand**. Open **Government → Unique mechanic**. Design a timber carriage and assemble it with four wood near the capital.
2. Choose **Civilian fleet order** if a road, freight station, vehicle plant or active carrier is ready. With a staffed marketplace you can instead pay one gold, one wood and two stone for **Run a market circuit**.
3. Keep that market staffed at two consecutive dawns. The upper-left **Vehicle proving deadline** reminder shows the outstanding requirement. Check the register for the trial progress and last day.
4. Deliver all stock before redesigning. A staffed barracks or active company with two members lets you supply the army. Reach generation three and complete at least two deliveries of each type to earn **Fleet supplier**. See [the proving ground](CarBrand.md) for costs, service and lost orders.

## Telecommunications Company

Choose **208 Telecommunications Company**. In **Government → Unique mechanic**, install a relay at a suitable site for four gold. **Connect a household** requires a free line and a willing resident with at least three gold in a covered home. They pay one gold for five days. They can go to work or travel without losing service. Check the top-left notice if they move, the building is lost or the relay goes offline. Portable relays help mobile subscribers only.

Full service clears one complaint per day. Keep at least two customers connected, serve everyone and finish each review with no outstanding complaints for three days running. The exchange can then recover up to five trust, to a maximum of 55. A missed connection or an empty book breaks the streak.

## Research Collective

With **241 Research Collective**, divide the fellows between the soil and structures circles. Keep disagreements below four and maintain output in both groups or an active joint result. This satisfies the [science programme](Programmes.md) test even in Timeless. Review wages and the delegate's reserve if a programme has yet to start.

## Dairy Cooperative

Choose **445 Dairy Cooperative** with detailed food. After learning domestication, set a pasture to a dairy species such as cattle or goats. You can prepare the pen before animals arrive. **Fit milking stalls** spends two gold and three wood near that pasture for 25% more milk before storage limits. **Build stalls from local timber** gives the same bonus for eight wood and no gold. You still need adult animals. Capture or trade for them when the pasture is empty. Feed and water the animals and keep a worker tending them. For three gold, **Prioritise milk** gives carriers priority for milk for eight days plus your production era. Check the **Cooperative milk round** alert, wait for delivery and collect three portions from the named store. A regular round still works if you already have milk. Process cheese while freshness is at least eight, or butter while at least one remains. Leave two spaces free for the product. Classic food uses the standard food equivalent and omits livestock equipment.

## Architects' Guild

1. Pick **191 Architects' Guild**. In **Government → Unique mechanic**, inspect **district commissions**. Check which jobs are already underway in the district.
2. Invite the jury. **Walk the site** with a willing resident for one free point or **Draft a masterplan** for four gold to qualify faster. Bid before the work finishes. A housing commission takes one new house. A road commission takes two different completed segments. A civic commission takes a school, civic office, market or meeting house.
3. Keep the works standing and available through the next review. The register lists receipt numbers and the eligible total. Look for **Architectural commission** at the upper left to see the last day.
4. A district model buys two days for one gold and two timber. If someone is unhoused, you can petition to replace a road or civic commission with a home before delivering any work. You give up three trust and keep the same deadline.
5. Build a portfolio of three accepted commissions. If a jury rejects the work, submit revised drawings to recover your trade bonus. See the [jury rules](Architects.md) and the [remaining government registers](OfficeIndex.md).

## Mountain Hold

Start as **[122 Mountain Hold](Estates.md#122-mountain-hold)**. Open **Government → Unique mechanic → Inspect fortress households**. Aim for four days with all three hearths working and finish with fewer than four strain.

1. Assign Provisions on a day with at least one food produced. Assign Mines when stone and iron output together reach one. National stock alone cannot satisfy either duty.
2. Station a fit, paid soldier near the capital and assign Guard. Check the current radius on the duty wheel. Give each duty a different household.
3. Open **First claim** to decide who gets the last unit of reserve. One unit of compensation protects the speaker’s happiness. Only actual service earns credit. After a good mining day, three local stone can go into the winter vault.
4. **Swear a relief household** to pay an independent speaker to cover a vacancy. They can take one assignment if a speaker dies, becomes ruler or joins another serving household. Swear another relief speaker after the transfer.
5. At six strain, duty bonuses stop and happiness falls. Subsidise the reserve or relieve a struggling household. Check the top-left **Unpaid household duty** reminder after the next review.

Try [the synods](SynodRegisters.md) to manage an undertaking with a deadline, or [military service](ServiceRegisters.md) to follow production orders, pensions and watches. For 121–765, compare the current register with the commitments recorded at accession.

Queue an action, then choose **Keep manual** in Automation to reserve it for your own decisions under delegation. **Approve up to 3** in the [task queue](Tasks.md) gives permission to repeat the same routine offer within thirty days.

## Introduced in 0.16.9

Try **[056 Imperial Bureaucracy](Ministries.md#056-imperial-bureaucracy)**. Open **Home → Unique mechanic → Inspect imperial docket**. Spend six gold to open an office. That raises routine capacity from one case to four per day. A working Civic Office makes room for a further registry. Prioritise permits when construction slows or claims when households are struggling.

An unfinished building or a household in trouble can also generate an individual appeal. Use the top-left reminder to find it. **Request more evidence** once to gain two days at the cost of two routine cases per day for two days. **Hear file** before the last hearing day ends. For **No petition unanswered**, process at least twenty cases and keep both queues and all appeals clear for three daily reviews.

* In **063**, follow the courier under **Orders** once you have used today’s decision. You can check the arrival deadline without spending another order.
* In **[081 Trade Union](Commons.md#081-trade-union)**, sign a contract and watch the reserve before payroll. Back pay belongs to the named worker.
* In **[120 Gift Economy Society](Commons.md#120-gift-economy-society)**, choose a bearer and send a gift. If the household is unlikely to return two gold, waive the claim before the last playable day ends to gain three trust.

Open **National history** after deciding. The fee and the actual treasury change can differ. A settlement may also transfer money. The receipt shows which government and leader authorised it and the immediate changes in trust and legitimacy. Previous decisions without receipts keep their old text.

The [ministries](Ministries.md) and [collectives and kinship councils](Commons.md) have 65 new registers. See the sitting leader’s record for what was inherited at accession, then use **Inspect** for the live figures.

## Earlier district registers

Press **Home** and open **Unique mechanic**. In governments 018–055, choose **Inspect** above the action list to see the people, terms and commitments behind your next decision. The top-left alerts take you back to the decision page. A deadline can stay visible after you have used today’s decision.

* For a short first game, choose **030 Direct Democracy**. Debate to change preferences or reach absent voters to improve turnout. A repeal needs 60% turnout and a majority.
* For **018 Federal Monarchy**, equip the capital contingent. Settle a district with its own staffed barracks before pledging a volunteer. After succession, countersign the inherited call. Keep supplies for militia training.
* In **034 Parliamentary Republic**, form a coalition and seek confidence. A minister can cover a narrow shortfall. Losing their support can cost authority and bring an early review.
* In **051 Digital Democracy**, prepay before the fourth-day network bill. If you lose a service point while returns are in transit, a majority can still fail.

Replay a new term from the leadership history for its opening census and coalition. Check the current decision panel for live commitments. See [all 38 governments](Districts.md) and [early wages](Payroll.md).

## Introduced in 0.16.7

* Open **How to play** on any of the 765 government previews or in its decision panel. Each guide suggests an opening, explains its trade-off and names a condition to check. Prices in the guide are before trait discounts. Check the live choice for the current price.
* Search **Browse & compare** for **passing over a higher bid**. The guide for [004 Patrician Oligarchy](Patrician.md) explains the decision. In a campaign, award Silk and Iron a seat each, invite bids and check the two upper-left reminders in turn. The award is due within two days. The winner then needs timber in the named district within four days.
* In **Decisions**, choose **Compare decisions** to check two actions from the current page before spending. The preview subtracts each fee from the same starting balance without spending gold. The cash target uses your reserve and last net payday. The comparison includes blocked options so you can see missing requirements. It ignores future revenue, material deliveries and subsequent upkeep.
* The [fourteen revised courts](Mechanics.md#systems-added-in-0167) have individual registers and guides. A minister can lose a cabinet contest, a guardian can be audited and a sovereign can be called to account for a defeat.

## Also available

* In **All traits**, type `#` followed by the number in a trait's tooltip to find that exact entry. With the search box focused, Page Up and Page Down change pages. Enter focuses the first matching trait. **Unrestricted** includes signatures from other governments. It does not give those signatures your own government's pair bonus.

* In an Ages game, choose **Treasury → Payday sales** to authorise up to 8, 24 or 48 gold a day from surplus timber and stone. Sales are off for the player until selected. Check the latest receipt and change the limit or **Stop sales** at any time. The offer ends after Age 6. The [payroll guide](Payroll.md) explains the reserves and the effect of discoveries.
* In **002 Elective Kingdom**, open **Government → Decisions → Show the electoral roll**. Compare the households, promise a hearing or office and meet the deadline. Confirm the diet and nominate the next sovereign. [The electoral guide](Elective.md) explains how a household can vote against the person who secured its seat.
* In **003 Grand Duchy**, review the [ducal patents](Duchy.md) in **Decisions**. Choose between a negotiated privilege and slower inheritance. Check who should witness a new title, who collects the customs and when promised timber is due.
* Open **Government → Projects → Institutional buildings** and choose **Preview architecture**. Compare the host building and its conversion, rotate the model and inspect its appearance in other Ages. [The design guide](InstitutionArt.md) explains how shutters, reliefs and porticoes indicate service on the map.

### Find a decision

In **Government → Decisions**, search for an action, effect or missing requirement. **Ready now** hides blocked entries. **Protect cash** shows free entries and fees that leave enough gold for the larger of your reserve and last net wage and upkeep bill. It changes only the list on screen. A new crew, bill or construction order can still change your costs.

In **Browse & compare** or **Decisions**, select **How to play** for an opening plan. Searching at least three characters of guide text in the browser opens the matching advice. The opening plan, costs and follow-up checks draw on the actual government rules. Read [travelling governments](TravelComparison.md), [community services](CommunityComparison.md) and [civic and personal choices](CivicComparison.md) for the comparisons and known overlap.

## Earlier features

* Open **Government → Overview** to review the current term, promises, current projects and deadlines. The sidebar accepts arrow keys, Home and End while focused. Under **Public opinion**, pick one of eleven measures. Click a date, move with the arrow keys or read the daily figures.
* Try [Politics](Coalitions.md) to negotiate a pledge or [Leader](Leadership.md) to review the latest accession. A close or unpopular elected government may face a confidence challenge. The **Public office** tab in a citizen biography records service.
* Open **Constitution** and search by catalogue number, name, title, category or mechanic. Enter opens the sole matching preview. Review the effects and charges before confirming. The last 24 changes appear in **National history**.
* Use **Automation → Research and supply** for [proposals](Tasks.md). Review the terms, then approve. Follow the top-left [payment warning](Alerts.md) to see unpaid workers and market staffing.
* Apply an [institutional report](Reports.md) from **Projects**. During a diplomatic campaign use **Embassy → State visits** to [send an invitation](ForeignOffice.md). With a willing royal partner, propose a marriage. When a seat falls, use the same screen to offer or request refuge. The sheltering country pays six gold.
* In **Government → Unique mechanic**, the [Software Cooperative](SoftwareCooperative.md) can fund a repair with four wood. The [Multinational Corporation](MultinationalCorporation.md) tracks distributed gold separately for each branch.
* Try the [Restaurant](Restaurant.md) to plan a menu from local ingredients. For a [Pirate Republic](Piracy.md), choose an island or coastal map and manage the crew vote, captured cargo and claim at port.

## Start with 121 Feudal Empire

Filter **Browse & compare** by **Charter victories** to see the 23 eligible governments. Choose **Feudal Empire** and tick **Charter victories** in the nation designer. Press **Home → Unique mechanic**. Grant the first district and check its muster day. Arrange for a paid soldier to be in range. The lord can promise one soldier a private fee. Keep a second soldier near the other district when both are due together. Use the register to settle arrears or confirm a new oath after succession. The [Feudal guide](Feudal.md) explains what happens if the lord dies, is taken captive or loses the district.

Each of the [23 optional objectives](CharterVictories.md) tracks days in good standing and live requirements. You can keep playing after earning a distinction. Try the [club dashboards](Sports.md) for football, bouldering or esports. Turn on diplomacy for a football campaign and food inventories for Restaurant.

To plan a government building, open **Projects**, select **Schedule** at a suitable host, then **Approve conversion**. Unapproved plans cost nothing. Check the building pennant for a hold. When the order starts, assign builders as usual. Use [construction approval and queue controls](Tasks.md) to change your mind before payment.

## Start with 001 Crowned Monarchy

Enable **Dynastic victories** in the designer to track a multi-reign goal alongside your chosen campaign victory. In **Unique mechanic**, inspect **Succession**, **Family tree**, **Estates** and **Annals**. Choose a marriage proposal, confirm your heir and check any rival claim. A disputed succession can use a negotiated compact or a meeting of peers. The [Crown guide](Crown.md) explains when witnesses matter and what transfers to the next generation. [Dynastic victories](Legacy.md) also cover Elective Kingdom and Imperial Dynasty.

Open **Overview → Age timeline** for historical forms, current research gates and the campaign ceiling. Choose whether to follow the founder's presentation or override it. See [Evolution](Evolution.md). The [court](Royal.md), [republic](Republic.md) and [executive](Executive.md) guides cover 002–065.

## See what needs attention

Look at the pennants immediately beneath the top bar. Hover for deadlines and reasons. Open a pennant to review its cases, or press **Ctrl+Shift+J** to see [all national alerts](Alerts.md). Check **Buildings** for a depot annex, a repair, a specialist room or a time-limited local benefit. Use **Preferences** to hide routine suggestions.

Select **Queue** beside a decision to hold it for review. In **Automation**, check the fee, current target, order and timing before using **Approve once**. A request you have only queued cannot spend resources. [The task guide](Tasks.md) explains holds and the four presets.

## Try 266 Examination State

Choose **Draft examination papers**. Four gold before discounts buys three sittings. When another day begins, examine a portfolio such as Government Affairs. The academic route uses a 50-point pass mark. The practical route counts work and service and requires 60. Preparatory tuition adds 12 points to one sitting.

Commission an eligible finalist before the date shown. If two applicants share first place, call an independent oral review. This settles their order by service and seniority and uses your extension opportunity. A failed sitting leaves serving ministers in place. Unfilled posts eventually slow civic construction. **Fill seats** respects the certification requirement.

## Try a character campaign

Open **Leadership** and then **Portrait and story**. Use the arrows for a portrait or choose the citizen's automatic appearance. Apply the portrait and leadership changes. The chosen cloak uses the national accent colour. Set the title, founder name, personality, motto and national colours in the designer.

Open **Government → Unique mechanic** to opt in. Meet the listed achievement with 50 trust after at least three days in the same term. Personal victory preserves national play. Death, incapacity, retirement and defeat end an attempt. Read the national history for the reason. Under **The Immortal**, pay to sustain the original founder's protection from ageing and use **Remove the founder** to step down. No successor receives that protection.

For **The Diplomat**, enable diplomacy and use at least five nations. **The Rival** and **The Underdog** need other national leaders and diplomacy. **The Protagonist** can take the builder route and record a new construction, then the scholar route for a discovery or building improvement.

## Revisit 066 Corporate Dictatorship

Search for **066** and choose **Corporate Dictatorship**. Open **Government** and choose **Unique mechanic**. Look for **Charter Distribution** at a functioning Town Hall or another available sector. The decision lists the site, proposed owner and actual cost. If the sector is unavailable, restore the building, make sure it has its required staff or choose a different industry.

Let a day pass. Check who now controls the vote. A working concession gives its owner a controlling vote in the industrial electorate. A workers’ trust gives a representative a voice and relieves opposition. A suspended concession loses voting power. Restore the site or dissolve the title. Arbitration eases opposition at an authority cost. Try the same council proposal before and after changing representation.

Invite a bid for the licence and watch **Decisions** for the hearing deadline. The buyer commits personal savings. Try a negotiated transfer, an override or a withdrawal. See [Corporate Dictatorship](Corporate.md) for the cost, political consequences and refund rules.

## First campaigns to try

| Government | Opening | Decision to watch |
| --- | --- | --- |
| 056 Imperial Bureaucracy | Open an office and check the docket after a day. | Prioritising permits helps construction. Unheard relief claims hurt happiness. New Civic Offices provide room for more clerks. |
| 065 Supreme Council | Appoint two councillors over two days. Delegate one additional vote to each. | A session at two votes apiece shares influence, works and education. Concentrating power raises rivalry. |
| 153 Clerical Republic | Convene the senior bench and elect a delegate. | Joint assent lowers the threshold for ordinary legislation by five points while the sitting lasts. |
| 163 Nature Faith | Enable wildlife and establish a sanctuary. | Renew stewardship each season. Hunting and fishing are blocked within the protected radius. |
| 175 Ranger Compact | Commission maps and enrol two fit scouts, archers or slingers. | Order the patrols at least 18 tiles from the capital in different directions. Reports depend on coverage, food and pay. |
| 220 Recruitment Agency | Advertise a vacancy and enable automatic staffing at a suitable site. | An idle civilian receives a two-gold bonus on placement. Keep the post filled through probation. |
| 226 Banking House | Fund the bank and inspect deposits and available cash before making a loan. | Outstanding credit and withdrawals compete for liquidity. Review settlement before changing government. |
| 265 Experimental Method Society | Register a nutrition survey and ask another civilian to repeat it. | Wait for a result within five percentage points before adopting the findings. |
| 363 Bouldering Gym | Build a climbing wall. Check the setter, grade, angle and the climbers’ preferences before attempting a route. | Change the problem as interest drops. Let tired climbers recover before difficult attempts. |
| 381 Esport Organization | Sign residents to fill roles, practise, then scrimmage to learn about your rival. | A sponsor pays up front. Two wins in nine days earn the rest. A missed target costs trust. |
| 441 Restaurant | Hire a chef and serve a dish from the capital pantry on another day. | Each service consumes local stock. Seasonal ingredients, training and lower prices can help when the critic visits every fourth service. |
| 518 Pirate Republic | Appoint a quartermaster and prepare a crewed ship. | A prize requires a successful capture. Pay attention to the crew vote and the choice of returning cargo or dividing it. |
| 736 The One City Republic | Add storeys to housing and build transit as pressure rises. | The restriction on new towns remains after a charter change. |

This is a development build. The opening tests do not cover full campaigns, all succession events, every victory condition or graphical layout on every screen. See [progress](Progress.md) and [compatibility](Compatibility.md).
