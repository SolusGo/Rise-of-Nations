# The Untamed World — Food & Survival

**SOVEREIGN v0.13.0** · [Play](../../Play%20SOVEREIGN.cmd) · [Implementation and test report](../../UNTAMED_STATUS.md) · [Recipes and facilities](Catalogue.md) · [Performance data](benchmarks.csv)

![Wildlife on the starting map](wildlife.jpg)

## Your first settlement

1. Double-click **Play SOVEREIGN.cmd** on Windows. Start a new nation. In the designer, open **Food · Standard**. Leave automatic food management on for your first settlement. Classic uses the earlier food rules. Survival, Abundant world, Realistic ecology and Sandbox change the starting conditions. Enable seasons for winter pressure. Local inventories add physical depot coverage and company supply routes.
2. Click the **Food** tile at the top of the map. The ledger counts only edible stock in the headline. Compare **Days in store** with the net daily change. Raw fish need cooking before they can feed anyone.
3. Open **Hunting → Mark Hunt**, then drag across visible game. Set a quota and a minimum surviving population. Use **Mark Forage** for plants or **Fishing → Mark Fish** on a coast. A crew needs a route to a store. To order a particular worker, select them and right-click a visible source. Scout the area first. A hunt may leave a carcass where the animals fled.
4. Check **Processing** for your community hearth. Watch a batch consume ingredients and return prepared food. Save extra game with a drying rack or smokehouse. Prefer a nearby depot for perishables. In the inventory, select a commodity to inspect the batches, remaining life and uses.
5. Research cultivation and build a farm near a farmhouse. **Agriculture** shows each plot's stage and available improvements. Leave some seed for next season. Rest tired soil or rotate in legumes. **Livestock** lets you paint pasture, set a herd goal, protect breeding adults and decide when to slaughter. Animals need feed and water even when grazing is poor.

![Edible food and population after twelve daily reports](overview.jpg)

[View the food setup dialog](setup.jpg) · [View the hunting controls](hunting.jpg)

## Change who does the work

**Food → Policies** offers three starting points. Fully manual hands food decisions back to you. Assisted runs existing sites. Fully automatic may also spend resources on farms and processing upgrades. Use the individual switches to customise it. The administration pause and existing orders still matter. **Auto work** remains the separate control for construction you place.

Open the map selector at the foot of the ledger and choose **Show on map**. Use soil, water, wildlife, fishing and grazing layers to choose sites. Check shortages, storage and routes if food exists but a district is hungry. Choose **No food overlay** to clear the map.

## A shortage, an expedition or a trade route

- **Food security** tracks the latest risk. Release locked reserves, shorten portions with Emergency allocation and review export rules. Local stores can dispatch an emergency delivery when there are supplies, an available carrier and a reachable destination.
- **Military supplies** shows local company orders. Set days of provisions, auto resupply, preferred foods and optional field gathering. Expeditions can request 21 days. Conservation saves food at a morale cost. Foraging requires an idle soldier close to a permitted source.
- **Trade** offers a paid shipment or a gift between peaceful partners. Keep an idle worker and enough storage at the destination. Local trade requires freight passage. A carrier takes a load, food ages in transit, and payment settles on delivery. Use existing sea agreements for islands.
- In later Ages, open a technology in the research panel for its food unlocks. Install a refrigerated warehouse where food is stored and keep the grid powered. Cold protection fades during an outage. The future production lines still require inputs and working facilities.

## Saves and launch

Existing Timeless and Ages campaigns keep their original food rules. To play with wildlife, start a new campaign and save in a fresh slot. Version 26 saves contain new data and should be opened with v0.13.0 or later. Keep an older copy before resaving an old campaign.

The local Windows package lives in `.tools/untamed-0130`. The prior v0.12.3 package stays in `.tools/ages-0123`. Executables and personal saves are excluded from Git. For a source checkout, use the [Windows setup instructions](../../README.md#build-and-run-on-windows).
