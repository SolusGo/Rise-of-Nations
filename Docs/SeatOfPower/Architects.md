# 191 Architects' Guild

**Masterplan competition**  ·  Chief Architect  ·  Guild ballot  ·  *Presentation of the district model*

> I will walk the promised sites before I put my seal to a plan.

The district jury commissions work from a national guild. A town desperate for housing may need its next house before the guild can win the competition. Delaying the house to secure a receipt leaves families without shelter. A ruler who inherits a road contract may have to finish it while a different district needs attention.

## Play a commission

1. Inspect **Government → Unique mechanic → Inspect district commissions**. Look for unfinished jobs with builders allowed. A road tender needs two different segments. A civic tender accepts a school, meeting house, civic office or marketplace. A housing tender accepts one home.
2. Invite bids in a controlled district. The threshold is five plus the settlement tier, with two more points below 55 loyalty. Drafting a masterplan costs four gold. A site walk with a willing resident costs the day’s decision and earns one point without a fee. You may choose a new district before award, losing the old presentation.
3. Qualify with the jury. Bid before construction finishes. An award speeds the appropriate type of construction by 12%. The jury accepts work completed after the award in its own district. It recognises a site by its settlement record, or proximity within 24 units for an unassigned site. Restoring or reopening an old building earns no new receipt.
4. Keep the delivered sites standing, under the same nation and available through the dawn review. A second report for the same road cannot qualify as a second road. A destroyed delivery can be replaced by a different new completion. Removing an unrelated old building does not cancel a new receipt. The panel shows the filed IDs separately from the eligible total.
5. Use **Consult** once per award when a representative and materials are available. One gold and two local wood pay for the model. Gain two days up to the 14-day limit, two local loyalty and three happiness for the representative. Business risk drops by two.
6. If a resident lacks a home, petition to switch an undelivered civic or road award to housing. The petition costs three trust. Previous work cannot fill the new order. You inherit the deadline and any use of the consultation.
7. Check the upper-left **Architectural commission** reminder. At the next dawn, accepted work earns four local loyalty and reduces risk by three. Losing the district or running out of time without the work brings six risk. This triggers the trade penalty of 8% at six or more. **Submit revised drawings** spends three trust to remove six risk. Repeat if accumulated risk still blocks trade.

The guild's goal, **A portfolio of cities**, requires three accepted commissions. It does not require three different towns. The [corporate register](CompanyRegisters.md#191-architects-guild) lists the eight exclusive traits. A [Guild Design Studio](Mechanics.md) can occupy a school. The jury handles contracts independently of conversion.

## What changes across Ages

| Starting Ages | Jury score on invitation | Points per draft | Award duration |
| --- | ---: | ---: | ---: |
| 1–4 | 0 | 3 | 8 days |
| 5–8 | 1 | 4 | 9 days |
| 9–10 or Timeless | 2 | 5 | 10 days |
| 11–13 | 3 | 6 | 11 days |
| 14–16 | 4 | 7 | 12 days |

The delegate compares unfinished jobs first. A home in progress with unhoused residents scores 20. Two roads score 15, civic work 14 and another home 13. Housing demand alone scores 10 unless the last review was a refusal. In that case a genuine job is needed to restore confidence in advance bids. A first market can justify an initial civic brief at 6. The delegate can move an idle jury to a busy district before signing. It will not abandon a live award. In Ages 1–8 the delegate prefers a walk while the district has no qualifying construction. A job in progress makes the faster draft more attractive. From Age 9 and in Timeless a walk is a manual option. The national reserve, payroll and personal decision controls can rule out an otherwise attractive choice. A selected district and a qualified plan alone cannot create jobs.

## When a house stops

In a local inventory game, builders need the full material bill at the foundation before work starts. Inspect the house and check how much wood remains to be delivered. If the stores are empty, check whether a completed lumber camp has a worker. Move a free worker or an idle builder from another blocked job to the operating camp. Leave somebody to carry the last load and finish the home. A second unfinished camp may need the same scarce wood.

The daily review now checks computer-controlled countries with construction enabled, an intact seat and at least 99% meal coverage. If an automatic house is short on timber even after available stock and collected deliveries, it can reopen one vacant woodcutting shift. It prefers a free worker, respects explicit orders, priority and minimum crews, checks the worker’s route and leaves the last builder on the selected home. The rule applies across governments. It adds no resources and assigns no workers in the player’s country.

See the [matched construction check](Testing.md#one-last-load-of-wood) and the [four-year results](Testing.md#four-year-company-campaigns).

## Paying the builders

In Timeless, a computer-run town with its meals covered can protect market income when receipts are weak or cash will cover fewer than five payrolls. The staffing target is one trader for every four gold of the last payroll, rounded up and limited to one through five workers. A commissioned home can retain a builder. Food emergencies and explicit work orders take priority. This rule does not create wages, workers or a free market.

In Ages 1 and 2, a computer town with food and local stores enabled checks the cost of feeding more residents before building surplus housing. When everyone is already housed, it looks for twelve days of food for the existing and proposed beds. This rule leaves emergency housing and the player’s construction orders available.

Run `--seat-guild-payroll` for the six Timeless seeds. Across four years each, the Guild lost four paydays, down from twelve in 0.17.3 and 105 in 0.17.2. On 0.17.5 seed 17231 missed one and 17262 missed three. See the [Age 1 comparison](Testing.md#0175-campaign-results) for the effects on other countries. The separate ordinary company campaign shares seed 17200 with this comparison.

In [a twelve-year Age 1 campaign](Testing.md#continuous-arrears-in-the-age-1-guild) the Guild last met payroll on day 66. By day 72 it had 100 wood and 70 stone, the normal reserves protected from emergency sales. A permanent market remained unavailable on day 288. Check wood and stone production early, especially if construction is using the same supplies.

## Evidence and limits

The office book records district, jury, threshold, plan, remaining reviews and accepted commissions at accession. The new term retains the active delivery receipts. The live panel adds pending sites, deadlines, consultation status and results. **National history** records the signer, charges and immediate effects. A government change ends this contract. Old awards without receipts use the saved net baseline for their remaining term. See [compatibility](Compatibility.md).

Run `--seat-architects` for the six controlled starts at 1, 5, 9, 11, 14 and Timeless. The cases use known stocks and staged construction to isolate delivery, replacement, occupancy, eligibility, emergency amendments, succession, expiry, recovery and save validation. The separate `--seat-guild-years` trial runs six organic four-year campaigns with food, seasons and 19 neighbouring companies, alternating local and national inventories. It compares the saved state of each country every six days. Its third Age start is 8.

See [campaign results](Testing.md#0175-campaign-results) for the actual completions and pay shortfalls. The repeated starts use different seeds, neighbours' decisions and inventory rules. An unfilled portfolio after four years warrants investigation. It does not establish that a player who builds to order cannot meet the objective.
