# The Untamed World — Food & Survival

**SOVEREIGN v0.13.4** · [Recruit levies](../../README.md#recruiting-without-gold) · [Play](../../Play%20SOVEREIGN.cmd) · [Implementation and test report](../../UNTAMED_STATUS.md) · [Recipes and facilities](Catalogue.md) · [Performance data](benchmarks-0.13.2.csv) · [Simulation data](simulation-0.13.2.csv)

![Wildlife on the starting map](wildlife.jpg)

## Your first settlement

1. Double-click **Play SOVEREIGN.cmd** on Windows. Start a new nation. In the designer, open **Food · Standard**. Leave automatic food management on for your first settlement. Classic uses the earlier food rules. Survival, Abundant world, Realistic ecology and Sandbox change the starting conditions. Enable seasons for winter pressure. Local inventories add physical depot coverage and company supply routes.
2. Click the **Food** tile at the top of the map. The ledger counts only edible stock in the headline. Compare **Days in store** with the net daily change. Raw fish need cooking before they can feed anyone.
3. Open **Hunting → Mark Hunt**, then drag across visible game. Set a quota and a minimum surviving population. Use **Mark Forage** for plants or **Fishing → Mark Fish** on a coast. A crew needs a route to a store. To order a particular worker, select them and right-click a visible source. Scout the area first. A hunt may leave a carcass where the animals fled.
4. Check **Processing** for your community hearth. Watch a batch consume ingredients and return prepared food. Save extra game with a drying rack or smokehouse. Prefer a nearby depot for perishables. In the inventory, select a commodity to inspect the batches, remaining life and uses.
5. Research cultivation and build a farm near a farmhouse. **Agriculture** shows each plot's stage and available improvements. Leave some seed for next season. Rest tired soil or rotate in legumes. **Livestock** lets you paint pasture, set a herd goal, protect breeding adults and decide when to slaughter. Animals need feed and water even when grazing is poor.

![Edible food and population after twelve daily reports](overview.jpg)

[View the food setup dialog](setup.jpg) · [View the hunting controls](hunting.jpg)

## Follow a fishing crew

Click a fishing boat to select its worker. The crew can return with fish visible on the deck. Check the **Fishing** page for boats at sea and successful landings. The catch only enters inventory when it reaches a store.

![A loaded boat on its return trip in the Windows game](fishing-crew.jpg)

## Change who does the work

**Food → Policies** offers three starting points. Fully manual hands food decisions back to you. Assisted runs existing sites. Fully automatic may also spend resources on farms and processing upgrades. Use the individual switches to customise it. The administration pause and existing orders still matter. **Auto work** remains the separate control for construction you place.

Use **Auto food** at the top of the ledger to pause and resume your custom settings, including company exceptions. Choosing a preset replaces the service switches. When automation is on but nothing moves, check whether administration is paused.

With local stores, leave **Process** and **Redistribute** on for automatic ingredient deliveries. Check the **Distribution** and **Processing** pages for incoming goods, available space, workers and electricity. A pantry full of seeds or compost has little room left for meals. Keep a path open from your workshops to the homes they serve. A generator needs staff and supplies, and the workshop must be within grid coverage.

Open the map selector at the foot of the ledger and choose **Show on map**. Use soil, water, wildlife, fishing and grazing layers to choose sites. Check shortages, storage and routes if food exists but a district is hungry. Choose **No food overlay** to clear the map.

## Protect the next meal

![The Nutrition page in the Windows game](nutrition.jpg)

**Nutrition** lists the last menu, missed meals and homes needing help. Choose **Policies → Meal allocation → Vulnerable First** to give children, elders, injured residents and severely hungry people up to twice the ordinary share. The full meal is the cap. People cannot draw food from an unreachable depot or a locked emergency reserve. With **Distribute** enabled, households that can reach several stores try to leave food for those with fewer options.

When a warning arrives, open **Food security** and locate the threatened field or pen. You have two days to pay for measures such as fencing, isolation or protective screens. The administrator will act when automatic precautions, Auto food and the relevant farming or herding service are on, administration is running and sufficient resources are available. A harvested crop collected before the damage arrives is safe. Rotation, irrigation, shelter and good pasture reduce risk. Change frequency and severity separately in the world designer.

Livestock travel in groups of up to six. Leave room at the buyer's pen. You can recall a drive before it arrives. If a route is cut, returning animals need a reachable compatible pen within four days. Drives cannot cross open water.

## A shortage, an expedition or a trade route

- **Food security** tracks the latest risk. Release locked reserves, shorten portions with Emergency allocation and review export rules. Local stores can dispatch an emergency delivery when there are supplies, an available carrier and a reachable destination.
- **Military supplies** shows local company orders. Set days of provisions, auto resupply, preferred foods and optional field gathering. Expeditions can request 21 days. Conservation saves food at a morale cost. Foraging requires an idle soldier close to a permitted source.
- **Trade** offers a paid shipment or a gift between known peaceful partners. Check the quote when changing the buyer, product or quantity. Winter prices rise and harvest-season prices fall. Keep an idle worker and enough storage at the destination. Local trade requires freight passage. A carrier takes a load, food ages in transit, and payment settles on delivery. Use existing sea agreements for islands.
- In later Ages, open a technology in the research panel for its food unlocks. Install a refrigerated warehouse where food is stored and keep the grid powered. Cold protection fades during an outage. The future production lines still require inputs and working facilities.

[View the trade screen at 1024×768](trade-compact.jpg)

## Saves and launch

Existing Timeless and Ages campaigns keep their original food rules. To play with wildlife, start a new campaign and save in a fresh slot. The updated build reads saves from versions 25 through 28. New version 29 saves require v0.13.3 or later. Keep an older copy before resaving an old campaign.

The local Windows package lives in `.tools/untamed-0134`. The earlier installations remain separate. Executables and personal saves are excluded from Git. For a source checkout, use the [Windows setup instructions](../../README.md#build-and-run-on-windows).
