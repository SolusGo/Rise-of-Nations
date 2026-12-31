# Restaurant · 441

Start with **food inventories enabled**. Open **Government → Decisions** and hire a chef in **Dining room**. Select **Menu** to serve a nearby resident. The capital kitchen uses the seat of government. Its chef must remain willing, rested and close enough to work there. The desk uses the usual one decision per day.

## Three kitchens, five stars

The honour requires three active kitchens, five stars and at least two reviews at the same time. Check each branch for a working venue, a willing local chef and a reachable pantry. Appoint a replacement or select a new pantry if a branch goes idle. The best kitchen count from an earlier season cannot satisfy the requirement later. In **Kitchens**, choose **Manage kitchen** for the affected branch. On the next available decision, open **Dining room** and use **Replace branch chef** for five gold. A replacement needs a willing, rested resident near the venue who is outside the existing brigade. For the capital kitchen use **Hire a chef**, which also resets training. On seed 17232 in the [mixed campaigns](Testing.md#mixed-campaigns-in-0176), selecting kitchen 3 on day 310 and hiring a replacement on day 311 earned the honour. Other maps and hiring dates can differ.

Each dish now shows the expected change to the rating if served immediately. Check the least fresh ingredient, the local and seasonal favourites, the guest’s preference, the cover charge, training and waiting time. A competition or an expiring booking may take precedence.

Once the third kitchen opens, the delegate prefers dishes expected to earn a star and can return to the main kitchen for training. At four or five stars after two reviews, the delegate can switch to an idle branch if a willing replacement is available. It checks meals, current wages, available money, bookings and requests before switching. Hiring still takes a separate decision. The five-star honour requirements are unchanged.

## Plan a service

- **Menu** shows each ingredient, available units and the freshness of the least fresh eligible lot. The twelve standard recipes include seasonal dishes and regional specialities. Combine a main ingredient and accompaniment on the chef’s plate. Each kitchen keeps its own house special. Training opens mixed dishes.
- **Dining room** sets the cover price for the selected kitchen and protects one to six days of civilian meals nationally. Any higher locked food reserve wins. Paying guests retain one personal gold. A resident short of funds receives a free meal. Food leaves inventory once and receipts come from the guest. There is no automatic payout per branch.
- Book a table to hold a guest’s preference. The booking commits no food. Serving another dish or making the guest wait over a day hurts quality. An expired booking costs a star. A guest who leaves the service area releases the table. A visiting customer must already be present and visible, with peaceful commercial access and sufficient personal funds.
- A trained chef can turn two berries or roots and one timber into a single stored preserve. It uses the ordinary food inventory and spoilage rules. Preserving creates no production credit.

## Build a network

Open **Kitchens** after reaching four stars. A branch needs another working venue, a separate local chef, two nearby timber and the posted licence fee. Eligible venues include marketplaces, meeting houses, farmhouses and additional town halls. Existing branch licences from older saves waive the fee when assigned a venue. Switch the active kitchen to set its own price, plan dishes and serve. Closing a branch leaves its host building, stores and civilian orders intact.

With local stores enabled, choose a nearby pantry on the same shore. A kitchen request can bring a featured ingredient, seasonal staple or nuts from a separate depot. A free worker carries a single shipment. The source keeps two food and national reserves apply again at pickup. A lost route or cancelled order can interrupt delivery. Selecting the pantry alone transfers nothing. With shared inventories each location draws from the same national stock.

## Reputation and succession

**Reviews** keeps the latest four local critics’ results. Every fourth service looks for a willing reviewer outside the kitchen brigade. Return to that venue before the deadline and spend one requested ingredient on a complimentary tasting to restore a star. The tasting awards no revenue or service credit. A prolonged break gradually reduces reputation.

Three workshops qualify the main chef to train an apprentice. Two supervised services qualify the apprentice for promotion, including after a chef leaves. **Contest** alternates seasonal and regional themes. Enter with a trained chef and local judge, then serve the named dish before the deadline. At least 70% freshness and three quality earn a cup. The original chef and judge must be present. Competitions reuse the served plate.

The charter objective checks three operating kitchens, five reviews, a trained chef, five stars and a sustainable reserve. The normal charter victory rules still apply.

## Verification limits

The restaurant scenarios run under `--seat`. They exercise ingredient consumption, reservations, preservation, freight, access, competing dishes, five Age starts and save restoration. The focused freight case places the carrier at each entrance to isolate loading and unloading. Visitor tests supply a local customer and a commercial agreement. Dine-in service resolves within a local radius. Reservations do not issue movement orders or generate visitors. These controlled checks do not establish long-run branch profitability or visitor frequency on every map.
