# AI budgets and early trade

## 0.18.1 payroll and food delivery

Computer governments with shared stores and the food system enabled can make one last sale from the capital in Ages 1–6. The treasury calculates the actual cash needed in pay order after meals, outside sales and voluntary pledges. When pledges alone fall short, a buyer offers one gold per unit of food. The order rounds up to a tenth of a unit and counts toward the existing 48-gold daily limit. Proceeds and the quantity sold appear on the treasury receipt. The game deducts the food from the national store and its food lots. It books the sale as an export, separate from meals and household donations.

The sale needs a functioning capital, active automation, adequate meal coverage and enough surplus to finish that payroll. After dinner, the town keeps at least seven days of food at the normal rate, any higher protected amount and enough for outstanding supply orders. A ban on exports, import mode or a paused administration blocks the sale. This leaves player controls, household savings limits and building materials unchanged.

In Ages 7 and later, the food sale closes. An AI treasury with shared stores may temporarily increase its normal wage tax if the full bill cannot be met through pledges. It calculates tax in payment order, so the first wage must be payable from cash on hand. The rate cannot exceed the government's limit or 30%. The change lapses on the next review. Wage relief, a custom tax rate, a paused administration and an unaffordable bill all block the adjustment.

With local stores, normal meals, swaps, couriers and returning residents still get first use of the available stock. If a house remains short, an available commuter or worker can collect up to five units. A second person can finish the trip when necessary. Every leg needs a route within local reach. Carriers with cargo, explicit orders, paused work or other deliveries are unavailable. The delivery keeps the resident's original movement order and reserves each carrier for one parcel.

### Matched campaign results

The [one-year audit](CampaignAudit0181.csv) covered 39 worlds. All 765 governments acted, making 6,665 decisions. Compared with the [release audit](CampaignAudit.csv), missed paydays fell from 43 in 21 countries to zero. Neither run recorded a national meal day below 98%. The total year-end population stayed at 14,348.

The longer test follows the same 160 governments on the eight original maps, including their neighbours. Every year-one result matched the new audit on placement, closing gold to the nearest cent, short paydays and meal gaps. The test reloads after every twelve days.

| Four years, same 160 starts | [Release baseline](PayrollFollowUp01723.csv) | [Development build](PayrollFollowUp0181.csv) |
| --- | ---: | ---: |
| Governments missing pay | 36 | 0 |
| Short paydays | 156 | 0 |
| Unpaid gold | 1,982.18 | 0 |
| National meal days below 98% | 0 | 0 |
| Gold contributed by households | 5,711.94 | 7,071.28 |
| Final population | 8,783 | 8,770 |

Households paid an additional 1,359.34 gold over four years. The final population was 13 smaller. These results apply to the sampled campaigns. National meal coverage can hide individual missed meals.

### Local food access

The [20-year business test](BusinessRecovery0181.csv) covers 40 governments in two different worlds with local stores and delegated management. Both versions paid all wages. [Previously](BusinessRecovery01723.csv) the Supermarket Chain on map 17263 reported national meal coverage below 98% on days 371 and 372. Neither map recorded a [national shortfall](MealShortfalls0181.csv) with the new delivery rules.

| Person-days with over 1% of a meal missing | Release baseline | Development build |
| --- | ---: | ---: |
| Civilians, all 40 governments | 34 | 1 |
| Military, all 40 governments | 45 | 41 |
| Civilians, #199 on map 17263 | 24 | 0 |
| Military, #199 on map 17263 | 9 | 12 |

One short civilian meal remained in #192. The national measure can stay high while soldiers in the field lack rations. The final populations totalled 9,752 and 9,751 respectively. The [annual samples](AnnualMemory0181.csv) record population and managed memory use throughout both runs.

## Voluntary payroll collections in 0.17.22

A government can now collect a shortfall after the ordinary sources of income and any resident loans. Computer administrations use this option. A player must opt in at **Treasury → Next payday**. The choice applies to subsequent daily reviews and is saved with the country. It has no upfront fee.

* A pledge requires a living civilian adult citizen of the country, off strike, ashore and below 10 hunger. At 65 happiness or above, a donor keeps 15 gold and offers at most two. At 55 to below 65, the reserve is 30 and the limit is one. Others keep all their savings.
* The government must hold the capital, remain in control and have an active administration. The previous and current meal coverages must reach 99%. Emergency help requires a civilian wage bill. The request cannot exceed gross civilian wages.
* The estimate follows the order in which workers receive gross pay and return their taxes. It includes upkeep for serving soldiers. The treasury uses actual funds after purchases and shopkeepers’ commissions. If the pledges cover the gap, each eligible donor gives in proportion to their offer. The ledger credits the gold deducted from residents. There is no partial levy or new debt. The standing terms for sales, repayment, tax and existing loans are unchanged.
* The last receipt records the day, donor count, proceeds and cumulative collections. Gifts appear separately from wages and purchases. They reduce household cash, so using them repeatedly can reduce the funds available for later purchases. Older campaigns start with player collections off and no receipt.

The [opening survey](CampaignSurvey01722.csv) covers 4,590 starts in 252 worlds with four reloads in each year. No country missed wages or upkeep or recorded meal coverage below 98%. The six historical failures were also replayed with their neighbours in a targeted 115-country run. The [separate audit](CampaignAudit.csv) uses different neighbours, ages and inventories. It went from 148 missed country-days in 53 governments to 43 in 21. Neither audit recorded a national meal shortfall.

### Four years in the shuffled worlds

The [matched recovery check](PayrollFollowUp01722.csv) follows the eight maps containing the 21 governments that missed pay in the 0.17.22 one-year audit. It also follows all their neighbours. Each release uses the same 160 starting governments, with a reload every twelve days. In the new build, placements, opening cash at year end, missed days and national meal shortages match the separate annual audit. The previous preview is replayed on these same maps. Its first-year figure excludes other worlds where the older build also missed payroll.

| Measure | 0.17.21 | 0.17.22 |
| --- | ---: | ---: |
| Countries with any short pay in 96 days | 100 | 36 |
| Country-days with short pay in the first year | 134 | 43 |
| Country-days with short pay in years two to four | 915 | 113 |
| Total country-days with short pay | 1,049 | 156 |
| Gold unpaid | 8,751.12 | 1,982.18 |
| Household gifts | 0 | 5,711.94 |
| Last short payday | 63 | 43 |
| End population | 8,802 | 8,783 |
| Country-days below 98% meal coverage | 0 | 0 |

No country missed more paydays on the new build. Fifteen of the 36 affected countries first missed pay after year one. All 160 continued without another short payday from day 44 through day 96. This is a selected group of eight worlds. The funding benefit comes at a cost to household savings and the final population was 19 lower.

### Two longer business campaigns

The [twenty-year accounts](BusinessRecovery01722.csv) follow the same 40 businesses on maps 17232 and 17263. In 0.17.20 they missed 112 paydays worth 810.43 gold. In 0.17.22 there were no missed paydays. Fifteen administrations received 609.478 gold over 84 country-days. The 40 businesses borrowed and repaid 4,309 gold in all. The final population reached 9,757.

The cost to residents matters. The old run recorded soldier deficits on 41 country-days and civilian deficits on two. The new one recorded 51 and 66 respectively. A deficit in one household can coexist with 98% national coverage. These counts refer to country-days, even when several people missed a meal.

[Two days](MealShortfalls01722.csv) also fell below the national threshold. On map 17263, #199 Supermarket Chain recorded 93.64% on day 371 and 90.99% on day 372. The administration had automatic distribution enabled, more than 800 food and five stocked farmhouses. Most affected homes were farther than 37 units from every stocked entrance at the morning check. Residents can change homes after service. That check alone cannot establish who was available at the time of delivery. National coverage returned to at least 98% on day 373.

Two available carriers can now relay a parcel to a home after direct service, swaps and individual carriers have failed. Each leg must be reachable, both carriers must be free for the task, and the first must take actual food from an eligible depot. The load is at most five units of food, or ten for a pair of clerks. Locked reserves and outstanding supply orders remain protected. In an earlier run without this change, #200 had a national shortfall on day 331. That shortfall disappeared. The new results for #199 show why a larger national stock alone cannot guarantee access.

## Opening markets in 0.17.20

Computer governors can now plan a first market from Age 5 with either inventory system. Timeless towns with shared stores can also prioritise trade after obtaining a food workplace. A town still needs to build, deliver materials, find a merchant and trade to earn money. In Ages 5 and 6 a qualifying town with Coinage can prioritise Ledger Books. It must finish the study. The governor defers the plan when food is under pressure, with less than six days of reserves or meal coverage below 99%.

[The matched trials](OpeningMarkets01720.csv) use the same 100 governments at each start with shared stores. Each column compares 0.17.19 with 0.17.20 over 24 days.

| Start | Missed paydays | Unpaid gold | Closing population | Days below 98% meals |
| --- | ---: | ---: | ---: | ---: |
| Timeless | 17 → 0 | 58.49 → 0 | 1,519 → 1,511 | 0 → 0 |
| Age 5 | 67 → 0 | 448.33 → 0 | 1,714 → 1,701 | 0 → 0 |
| Age 11 | 0 → 0 | 0 → 0 | 1,930 → 1,961 | 0 → 0 |

[The broader survey](CampaignSurvey01720.csv) used 765 governments at each of six starts. Missed paydays went from 291 across 146 starts to six across six starts. The Age 8 cases are #107, #278 and #397. The Timeless cases are #125, #245 and #500. No start recorded a national meal shortfall. The separate [single-year audit](CampaignAudit.csv) used different conditions and recorded 53 missed paydays.

[Both 20-year economies](BusinessRecovery01720.csv) matched the previous build on payroll. Sixteen of the forty countries missed pay, totalling 112 country-days and 810.43 gold. Of those days, 111 occurred by year 12. All 5,335 gold borrowed was repaid. The [national food log](MealShortfalls01720.csv) is empty apart from its header. Soldiers still recorded deficits on 41 country-days. Check #198 and #193 on 17232 for the most missed paydays and #191 on 17263 for the late miss on day 364.

An experimental change brought forward Market Days in Age 2. It caused thirteen national meal shortfalls by year 12. Limiting it to #192, #193 and #202 still caused one food shortfall and 152 missed paydays. The preview retains the original Age 2 research order.

## First markets and timber in 0.17.19

A computer-run town in Age 7 or later can prioritise its first marketplace in year one. This needs automatic construction, local stores, 5–23 residents, at least six food days, 99% meal coverage and market income below one payroll or one gold, whichever is greater. Food pressure takes priority. A paused administration, loss of the seat or exile prevents this opening.

Early trade can consume the timber needed for homes. When a town of at least twelve is within four places of its housing limit and has less wood than two houses cost, it can reserve a vacant lumber post on the capital's shore. This needs seven food days and three payrolls in cash. The rule respects manual assignments, staffing limits and disabled automatic hiring. On map 17208 an early version had only 21 places for 20 people on day 31. After the fix, the Architects' Guild reached 30 places by day 26 and housed 24 people on day 31.

### Matched openings

[Four groups of twenty governments](OpeningMarkets01719.csv) started in Ages 8 and 14 on both versions. Each ran for 24 days with a reload every six days. These 160 pairs are a subset of the campaign profiles and should be counted separately from the annual survey.

| Measure | 0.17.18 | 0.17.19 |
| --- | ---: | ---: |
| Average first market day | 11.86 | 6.31 |
| Average first trader day | 12.72 | 6.73 |
| Starts missing any pay | 69 | 0 |
| Country-days with missed pay | 218 | 0 |
| Country-days below 98% national meals | 0 | 0 |
| Residents on day 24 | 3,193 | 3,148 |

The earlier openings came with 45 fewer residents in total. Across [all 4,590 starts](CampaignSurvey01719.csv), 291 country-days still had missed pay, including 192 in Age 5, three in Age 8, 28 in Age 11 and 68 in Timeless. In the [two 20-year runs](BusinessRecovery01719.csv), all 5,335 gold of loans were repaid, but unpaid wages still totalled 810.43 gold across 112 country-days, matching 0.17.18. The Architects' Guild on 17263 missed day 364 and the Electronics Manufacturer on 17232 missed days 50, 51 and 53.

## Payroll and first markets in 0.17.18

A market plan is available in the Treasury when no surviving market exists. The quote checks ownership, construction rules, research, supplies, administration and access near the capital. A second check on confirmation can reject a stale plan. The site requests its own builders, then a small opening crew. The campaign’s global construction staffing preference stays unchanged.

In Ages 7–16, a computer-run business with local inventories, recent market receipts and at least 99% meal coverage can make a final adjustment after sales and resident loans. This applies only at the charter’s ordinary rate. The new tax must cover projected net wages and the largest wage margin within 30% and the charter ceiling. Existing temporary rates, manual overrides, paused administration, wage relief and a lost capital prevent a second adjustment. No cash enters the treasury from this calculation. A higher tax reduces household receipts.

An experimental version also adjusted earlier Ages. On 17263 it produced 97 missed paydays, nine days below 98% national meal coverage and 584 civilian deficit days. That version was discarded.

| Two 20-year business maps | 0.17.17 | 0.17.18 |
| --- | ---: | ---: |
| Country-days with unpaid wages | 113 | 112 |
| Unpaid gold | 815.80 | 810.43 |
| Days below 98% national meal coverage | 0 | 0 |
| Soldier-days below a full meal | 43 | 41 |
| Civilian-days below a full meal | 6 | 2 |
| Final loan principal | 0 | 0 |
| Population at year 20 | 9,796 | 9,739 |

On 17263 the Architects’ Guild covered day 388. It still missed day 364. #193 went from four civilian and two soldier deficit days to zero of both. #202 paid every wage and #207 had no individual meal deficit. On 17232 the earlier wage gaps persisted, including three at #202. The combined population was 57 lower at year 20. One change can alter unrelated outcomes in the same world. See the [previous](BusinessRecovery01717.csv) and [current](BusinessRecovery01718.csv) national accounts.

## Electronics payroll in 0.17.17

When #202 has delivered eight devices, an established computer-run business with local stores and 50 or more residents can anticipate a lean payday from Age 7 onward. The last account must show market income without an emergency sale. Previous shortfalls are no longer required for this office. The treasury needs the net wage bill plus unit upkeep, another half of that total for the next day, and room to pay the largest gross wage before tax comes back.

The administration restores the ordinary rate before each calculation. It divides the gap by gross wages, adds that fraction to the ordinary tax and caps the result at the lower of 30% and the charter limit. No cash arrives until actual wages are paid. This reduces take-home pay and may still leave a shortfall. The response stops when meals fall below 99%, Wage Relief applies, management pauses, the nation loses its seat or the ordinary reserve is funded. Manual rates are respected. Emergency commodity sales still end after Age 6.

## Market shifts and milk collections in 0.17.16

Once the Architects’ Guild reaches Age 6, a delegated nation with local food stores can fill more automatic market vacancies when income falls short. It needs at least 50 residents, six days of food, meal coverage of at least 99% and less cash than four previous wage bills. It aims for one trader per five gold of the previous bill, with a minimum of two and a maximum of eighteen across existing markets. Food pressure, exile, a lost seat, paused administration or disabled construction automation stop the extra shift. Traders still have to reach their jobs. The rule grants no gold or wages.

The [Guild ledger](GuildPay01716.csv) on 17263 shows a fourth market on day 386, 34 days earlier than in 0.17.15. The fifth opened on day 440. The last short payday was day 153. Over 480 days the Guild missed five paydays, down from 52. It finished with 188 people and 1,043.72 gold.

[Across both business maps](BusinessRecovery01716.csv), all 111 first-twelve-year misses remain. In the next eight years the combined count fell from 49 to 22. All 22 are at Electronics Manufacturer, which had none on the preceding build. The failures span days 340 through 473. Compare market attendance, sales, upkeep and spare positions before extending the rule. A market already at capacity cannot add a new shift.

The Dairy Cooperative can collect from an alternative store within delivery range when it has three available milk and the regular depot does not. Before the first successful routed collection this requires an attempted booking, a working herd and fewer than three milk waiting at the pen. An active round keeps its original store. A delegate can insulate a fading batch if there is no room to return the product. With two spaces, processing takes precedence.

[Six starting settings](DairyTrial01716.csv) and the [twelve-year comparison](DairyRounds01716.csv) cover the same maps as the preceding build. The Age 1 first pickup moved from day 188 to 117. Batches increased from one to six and missed paydays fell from 45 to 41. Two batches were made at the pasture. Each used three milk from the herd and left two butter there until collection. The [route log](MilkRoute01716.csv) separates churning from receipt.

## Builders and collection carts in 0.17.15

The Architects’ Guild on 17263 had three builders assigned to its fourth market. One brought eight wood to site 5346. After that, the crew queued outside depot 299. The site had 8.42 of 45 wood, no stone and no way to pay the crew from its future sales. Assigning another worker would have sent someone else to the same depot.

The [daily ledger](GuildPay01715.csv) shows the fourth market opening on day 420 and the fifth on day 442. Traders increased from 18 to 30. On day 480 market receipts reached 147.04 gold against payroll of 126. The treasury held 144.33 gold. The [previous trial](GuildPay01714.csv) still had three working markets. Wages remain vulnerable before buyers and sellers can reach a new market.

With local stores and missed payments, an automated builder waiting near a blocked pickup can try another depot at dawn. The new depot needs enough unreserved stock and usable routes in both directions. The crew tries producers first. The materials change hands on arrival. This rule leaves the construction site, manual orders, loaded carriers and paused administrations alone.

The [Age 1 dairy run](DairyTrial01715.csv) used one cart and eleven rebookings. The first collection moved from day 151 to 188. Missed paydays fell from 59 to 45. A reusable cart saves wood but does not guarantee enough milk, an available carrier or a clear path. Check production and collection time separately.

Longer testing found a [production regression](Testing.md#extended-dairy-comparison). The 12-year results were 45 missed paydays against 65, with only one processed batch against 13 in the earlier build. Check stock at the booked depot and keep two slots free for the finished product. The amount of milk at the pasture alone does not show whether a collector can process a batch.

## Food and payroll in 0.17.14

On map 17232, the Supermarket Chain relied on emergency sales. A small sale just before day 168 caused a temporary tax rate of 24% to fall back to 12% while cash was still below payroll. Trust had fallen to 37, three points short of the minimum for resident notes.

The budget check now compares ordinary receipts with the emergency sale and cash with the last payroll. When the government is still dependent on a sale, it can maintain the increase during a lean day. The rate is always calculated from the original base and stays at or below 30%. The government still checks meal coverage and administrative control.

If the selected hub has no saleable stock, a Supermarket Chain under pressure can favour a better supplied hub near customers. A produce counter transfers real stock and gold. The automated recommendation requires six days of food, adequate meals and recent emergency sales.

A Dairy Cooperative can fund up to three surveys automatically when meal coverage, food supply, wood reserves and staffing allow it. The search uses available animals and respects refuges. An empty pasture can still remain empty.

The six eight-year trials showed that an Age 1 start could have staff and animals but never book a delivery. When wages leave less than three spendable gold, an automatic cooperative can use eight local wood above reserve to equip a first collection cart. The normal route, collector, deadline, stock checks and spoilage still apply.

A separate problem surfaced after commodity sales ended. On 17263 the Architects’ Guild had three markets and eighteen traders in Age 7. Receipts fell short of wages on many days. After a missed wage, an automatic business government with local inventories can now calculate a temporary tax from 90% of the previous market receipts less upkeep. It respects the government limit and the 30% ceiling. A maintenance shortfall by itself cannot trigger it. The previous rate returns on the first review without a wage shortfall.

The [Guild ledger](GuildPay01714.csv) shows that tax alone could not cover wages while the fourth market stayed unfinished. From day 404 to day 480 three builders were assigned but the site made no progress. [Two controlled branches](GuildRecovery01714.csv) began at day 414. Over the next 66 days the control missed 63 paydays, cancellation alone missed 21 and a different location missed 17. These interventions used standard construction orders. The AI does not automatically abandon a stalled project.

## Food and payroll in 0.17.13

A household can have empty shelves while another depot holds food. With full national rations, automatic distribution tries the usual serving and swaps first. For a remaining shortfall, each available household member can collect up to five units from a reachable store near their current position. Both walks must pass the local reach test. A worker with cargo, queued tasks or a manual assignment stays on the job. The transfer draws only the missing amount from stock above the reserve.

When an computer town in Age 2 or 3 with at least eight residents has less than a day of food, up to three different camps can harvest until the town has a day and a half. Each camp needs two workers. Each successful trip costs two gold above the routine reserve or five unreserved timber at the hall while respecting the national timber floor. A depleted patch can prompt a wider search for a full load on explored, reachable land.

In Age 6 the payroll notice checks reliance on emergency sales. From Age 7 it checks ordinary market receipts alone. The notice appears when regular receipts fall short and cash covers less than one and a half net bills. Actual missed payments take priority. Treasury shows the gap when cash is below two bills or there are arrears. The recommended site favours vacancies, then closed markets and construction.

From Age 7, a growing computer town with six days of food and no vacancies can plan an extra market beyond its usual population limit. This requires positive receipts below 85% of the last bill, cash below two bills and spare materials. Markets still require construction, traders and time to earn income.

## Access to meals and market income in 0.17.12

A computer town with local inventories checks the walk from a proposed home to a food store. When people have missed meals despite two days of stock, the town can commission a farmhouse on a reachable route. This uses ordinary construction, crew and delivery rules. An empty depot still needs food. The nutrition notice distinguishes shortages in the field from missed household meals.

* In Ages 2 and 3 a gathering camp with two workers can bring in an extra wild harvest when reserves fall below four days. A successful trip costs two gold. If that would cut into protected cash and fewer than two days remain, the town can use five unreserved wood at its hall above the national stock floor. The camp needs real food on the same shore. Empty harvests cost nothing.
* A returning independent soldier short of rations may receive a meal through a nearby idle helper. Both legs need a clear path within handoff range. The transfer draws from the depot, respects civilian meals and leaves manual orders alone.
* From Age 6 a town of at least 50 people facing a payday gap can prioritise a second market if existing markets are fully staffed. It needs six days of food, at least 99% meal coverage, low cash, inadequate receipts and permission to build. A blocked or unfinished market stops expansion.
* A computer dairy can send a herder to look farther afield after fitting an empty pen. The search still depends on visibility and actual animals. The kitchen guide explains why milk may be unavailable.

## Wages, staffing and institutions in 0.17.11

For the first 24 days of a Timeless charter, a computer government protects at least two paydays when considering routine actions. It can still act for free or respond to an emergency. Players retain their own reserve settings.

When the market needs workers and cash falls below three paydays, the computer can reassign a spare timber or stone worker. It keeps a worker at the source. Automatic markets normally aim for two to five merchants. A town with at least 18 people and two weeks of food can target up to ten, allowing for time off and travel. A worker must still travel to the market and work before the treasury receives income.

A government with 12–19 adults can now plan a national facility if it has an honour and at least six paydays or 60 gold, whichever is higher, above the ordered reserve. It still needs peace, resources, food, current wages and automatic construction. The twelve-day planning review can use a suitable local building. With an honour and the relevant activity on record, the Town Hall can host the project from day twelve of the charter. Pausing administration also pauses these plans.

See [the player guide](Playing.md#telecommunications-company) for subscriptions and the difference between a portable relay and a household line.

## Trade and contracts in 0.17.10

A computer town in Timeless can recruit for the first market shift from seven residents. It must have less than five paydays in the treasury, market receipts below the last wage bill and at least 99% meal coverage. Food pressure, suspension, displacement and manual government block this policy. A transfer out of food work needs seven days of stock and leaves at least two workers or the site's higher minimum. No extra money enters the treasury from the assignment itself.

The Architects’ Guild looks for a builder on an actual contract in the awarded district. Housing, roads and civic works all count. The Car Brand administration can seek barracks staff after two civilian deliveries if the fleet still needs military buyers, there is a finished vehicle, the reserve covers eight extra paydays or forty gold, whichever is greater, and the country is current on wages. The proving ground still requires a working post or a real company before delivery.

A Telecommunications Company with a covered customer and a free line can fund repairs with one subscription. The customer contributes one gold directly, the treasury keeps none and the network offers up to two extra days to existing subscribers. The new line runs five days. One day of uninterrupted service for every current subscriber clears one complaint. Empty networks cannot clear complaints that way.

The Software Cooperative retains its legacy Industry classification and qualifies for the same local payroll loans as other businesses. This changes automatic borrowing eligibility only. Player consent, the household floor, the five percent premium and the sale ceiling stay in effect.

## Timeless budgets in 0.17.9

Computer governments in Timeless now set aside twelve recent paydays when considering a new national programme in the first two years of their charter. This covers one sponsorship cycle. The usual two-payday rule applies afterwards. Their other budget rules still apply, including the fixed reserve and regular approvals. This restriction has no effect on the player, including a player using automatic programmes. It leaves all games with Ages unchanged. See the [Timeless comparison](Testing.md#0179-campaign-results) for both the payroll gains and the reduced number of promises.

## Treasury controls in 0.17.8

All 765 governments can review a [payday forecast](../../View/EconomyPanel.cs) in **Treasury**. The estimate combines paid wages less tax, military upkeep and the unpaid portion of both. It shows the cash left after another bill of that size. The last close separates normal market earnings from emergency wood and stone sales. No future sales, changes to staffing or additional spending are assumed.

**Government → Automation → Protect wages and upkeep** gives four choices. The default keeps only your fixed gold reserve. Select one, two or four paydays to protect the larger of that amount and the fixed reserve. The estimate rounds up to whole gold. A net bill of 24 and missed payments of 3 give a 27-gold estimate. Four paydays protect 108. With 118 gold, a 10-gold decision is affordable.

This applies to listed fees for delegated decisions, approved tasks, ordinary laws, minor petitions and research grants. National programmes still protect at least two paydays. The player can still order a decision directly. Free actions remain available. The setting does not guarantee materials, protect all future costs or prevent other spending. The **Protect cash** decision filter checks at least one payday even when the fixed reserve is selected.

## Resident payroll notes

Open **Treasury → Allow payroll notes** after researching Market days in Ages 1–6. This is off by default for the player. The player can stop new borrowing without cancelling what the state owes. Computer Business governments with local stores consider borrowing automatically. Paused, occupied, exiled or absorbed administrations cannot borrow. A country needs 40 trust and 99% meal coverage.

* The ordinary payday sale runs first. The 48-gold sale limit, protected material stock and freight restrictions are unchanged.
* A loan is funded from household savings. Eligible residents are adult civilians with at least 65 happiness, hunger below ten, no active strike and at least 16 gold. Each keeps at least 15 gold and can subscribe at most four per day, up to 16 outstanding. The treasury can owe at most 64 subscribers, or 1,024 gold of principal.
* Subscriptions cover a predicted shortage in whole gold, up to the rounded gross wage bill. The forecast includes service costs and a margin for paying the largest gross wage before its tax comes back. Unfunded amounts still count as missed pay.
* A note costing one gold returns 1.05 once. There is no compounding. Automatic repayment uses surplus above the protected reserve and two current bills including the margin. Partial repayments are allowed. Borrowing and repayment cannot happen in the same review. Loans appear in other receipts and repayments in other spending. No merchant income is recorded for loans.
* The debt follows the country through succession and changes of charter. A creditor who emigrates retains the claim. When the creditor has died, the poorest surviving local resident receives the repayment. Leaving Age 6 stops issuance. Existing liabilities can still be repaid.

## Local food relief

In Ages 2 and 3 a computer town with fewer than four food days, a working hall and a staffed gathering camp can pay two gold for a supplementary wild harvest. It needs at least eight residents, local storage, farming and distribution automation, and room above the treasury reserve. A successful delivery removes up to five food from an actual nearby wild patch. Without produce or storage space there is no fee.

A country with at least two food days but less than 98% coverage can seek an automatic worker to carry food to a short depot when no unassigned porter is available. The ordinary reachability, inventory, origin reserve and delivery checks still apply. Explicit orders, minimum crews, the leader, high priority sites and existing cargo are protected. The worker returns to automatic staffing after the delivery.

## Unpaid wages in 0.17.7

Yesterday’s gross wage bill now includes the unpaid portion. The estimate takes the previous shortfalls before clearing the daily ledger and excludes unpaid upkeep. A nation owing ten gold of wages after issuing fifty therefore uses sixty as its gross bill, even if it also owes upkeep. The tax and sale ceilings are unchanged.

[Three matched campaigns](Testing.md#economic-results-in-0177) recorded worse aggregate payroll and food coverage than 0.17.6. Delaying optional programmes across the entire Business category improved food but made one map’s payroll substantially worse. That experiment is excluded from the preview.

## Business payroll in 0.17.6

Before arranging a payday sale, restore yesterday’s ordinary tax rate within the charter limit. Only a computer-controlled Business government still at its starting rate can raise it. A manual rate change cancels the stored restoration. The temporary rate and original rate survive a reload.

* Require local inventories, Age 1–6, a functioning administration at home, no wage relief, and at least 99% meal coverage.
* Require a previous payday sale worth at least 40 gold, at most 48 in total market income and a treasury below twice the last gross payroll.
* Aim for 46 gold in take-home wages using the previous gross payroll. The rate is capped at 30% or the charter limit, whichever is lower. Leave the rate alone if this calculation would lower it.
* Check again every day. Higher wages, an empty store or an unexpected expense can still leave a shortfall. No extra money enters the economy through the rate change.

## Earlier intervention in 0.16.8

An automatic government in Ages 1–6 can plan gathering shifts earlier when it holds less than four recent net paydays and either wood is less than 40 above the protected floor or stone is less than 30 above it. This forecast also allows the close-to-home site rule. It leaves the sale limits, prices and protected stocks intact. Research advice keeps the two-payday trigger.

From Age 7, emergency surplus sales have ended. A computer country without receipts from a market on the most recent day now looks ahead four paydays for its first market. The construction rule needs twelve residents, a food producer, adequate meals, legal technology, resources and a site. Staffing targets a first merchant and respects blocked automatic crews. Food emergencies take priority. Income requires a merchant working there.

[Matched campaign checks](Testing.md#ordinary-budgets-in-0168) show fewer missed payments overall with some individual regressions. Timeless and player-controlled nations retain their previous rules.

## What prompts a change

In an Ages campaign, a computer government looks at the most recent wage bill less wage tax, adds service costs and includes missed wages and upkeep. A day of missed payments therefore still matters when estimating the next payday. The estimate uses recorded amounts and can lag behind a new hiring round.

Routine institutional choices, automatic legislation, coalition bills and minor event replies protect at least that amount rounded up, or the existing treasury reserve if larger. A declared institutional crisis can use the extra allowance while respecting the configured reserve. Free institutional responses remain possible. An esports manager short of the new buffer plus 12 gold can favour willing trial players over signing fees, at the usual cohesion and fatigue cost. Human decision limits and Timeless play retain their own rules.

## From gathering to a staffed market

When wages went unpaid or the treasury holds less than two estimated paydays, an AI with enough food takes these steps.

* Through Age VI, available automatic workers get priority for one open market post, one suitable teaching post, a woodcutter and a stone gatherer. An existing staffed site wins over an empty duplicate. Explicit worker orders stay in place. When no hands are idle at dawn, the additional reassignment draws from surplus automatic staff at a completed workplace. Food shortages take priority.
* A fed town of at least eight with a food producer prioritises its first missing timber or stone site when wood falls below 140 or stone below 100. If a deposit is too far away or across water, the planner can use the normal hand-gathering site close to town. These are planning thresholds. The separate payday sale can only use eligible surplus after stock protections and requires an open capital.
* Where the campaign allows Age V, the research planner favours weighed trade after writing in Age III, coinage in IV and ledger books from V. The recommendation requires at least four days of food and 99% meal coverage. The normal prerequisites, research queue, labour and funding still apply.
* Once legal, a first marketplace moves ahead of other expansion at twelve residents. A crowded town can try an inhabited outlying location on the normal planning cadence. The market still needs land, materials, construction and a merchant actually working before outside receipts arrive.

Rebuilding, war, interrupted teaching, failed meals and inaccessible stores can still delay recovery. A standing offer for surplus goods cannot replace a steady source of income as a country grows. The budget estimate is a guard for selected discretionary decisions, not an escrow account or a promise that every wage will be paid.

## Checks

The 0.16.6 development run of `--seat-fiscal-ai` passed paid and missed wages, upkeep, a crisis and the explicit reserve, human and Timeless controls, staffing and food emergencies at each of the first six Ages, early research recommendations, merchant earnings and a paid market foundation replayed over one day after saving. The individual job tests use controlled vacancies. Long campaigns and local inventory constraints need separate checks.
