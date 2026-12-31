# Government task queue

Choose **Government → Unique mechanic**. **Queue** adds one of the displayed decisions to the list for review. It records the target, terms, listed price and current term. It spends nothing. The queue holds twelve distinct actions for the current government. A manually completed action removes the matching task automatically.

**Government → Automation** shows the live queue. The top-left Decisions pennant also shows the first task and its current blocker.

1. Check the quoted price, target and effect. If they have changed, compare the current offer with the original.
2. Use **First** to move a task ahead of another one. A waiting first task holds all discretionary institutional decisions. Cabinet, law and petition switches work independently.
3. Use **Approve once** for one eligible execution at a daily review. The task remains pending until it can be performed. **Withdraw approval** returns it to manual review. **Remove** deletes the request. Neither action reverses completed work.
4. To act immediately, use **Choose decisions**. The ordinary institutional restrictions and one-decision-per-day rule still apply. Manual orders can use reserves that you protected from delegation.

| Preset | Effect |
| --- | --- |
| Manual | Cancels task approvals and turns off advice and all four routine switches |
| Assisted | Shows a recommendation and leaves all action to you. Withdraws existing approvals |
| Delegated | Enables institutional actions and recommendations. Leaves ordinary legislation, cabinet appointments and minor petitions to you |
| Automatic | Enables the four routine switches and recommendations. Major petitions, constitutional reforms and charter changes still need your attention |

Use [payday protection](FiscalAI.md#treasury-controls-in-0178) to set a variable budget alongside the fixed reserve. National programmes have a separate switch. Manual, Assisted and Delegated turn this switch off. Automatic leaves the existing programme permission unchanged.

Customise the four switches independently. A one-time approval is separate from ongoing authority. Selecting Manual or Assisted withdraws existing task, room-conversion and research and supply approvals. You can still approve an individual order afterwards. A new charter clears pending orders with a national history entry. Previously earned distinctions and ordinary laws follow their own transition rules.

## Reserve an action for yourself

Queue a choice and open **Government → Automation**. **Keep manual** blocks that action ID under both Delegated and Automatic. Its approval and queue entry are removed. You can still choose the action yourself. The restriction follows the choice even if its price or target changes. Check whether several decisions share the same action button before reserving one.

**Allow delegation** releases a reservation. A former task needs a new order. Up to 64 restrictions can be active. Changing the government clears them.

## Approve a limited series

Choose **Approve up to 3** on a routine offer in the queue. You authorise at most three separate executions over thirty days, including the approval day. Each use is charged separately, once per eligible review. A missing target, changed terms, new term of office, expired approval or lost priority stops execution. A waiting first task still holds the queue. Review the reason before renewing or removing it.

The limit on spending, minimum interval, wartime setting and emergency holds still apply. Repeated orders protect the wage and upkeep reserve. A manual execution removes the task and ends its remaining authority.

## Schedule institutional rooms

Open **Government → Projects → Institutional buildings**. One conversion can be scheduled alongside your decision queue. It has its own review, so a blocked first task or a long decision interval will still allow construction to start. The conversion and an institutional decision can both spend gold at the same dawn. The conversion is reviewed first.

1. Choose **Schedule** beside a national Town Hall or the listed specialist workplace. You can schedule while the host is being built. The quote saves the site and price. Gold, stock and workers remain available for other uses.
2. Choose **Approve conversion** to authorise one payment. The first possible review is the next dawn. The displayed last day includes time to approve, with one final attempt the following dawn. For example, a day 1 schedule accepts approval through day 14 and closes at dawn on day 15. Waiting for materials does not extend the deadline.
3. If the order waits, read its hold reason in **[Buildings → Institutions](Alerts.md)**. Finish the host and any earlier works, restore at least 70% health, reopen it, clear occupation and lift historical protection. With local inventories enabled, supply the materials within reach of the entrance.
4. Once commissioned, use **Assign idle builders** or send a construction crew. The schedule authorises payment only. It does not assign builders or guarantee a staffed workplace. The panel shows progress and service status.

| Rooms | Conversion price | Upkeep per four days | Base specialist benefit |
| --- | --- | --- | --- |
| Shared Town Hall | 6 wood, 3 stone, 4 gold | 1 gold | 1% with a serving leader |
| Dedicated workplace | 12 wood, 8 stone, 9 gold | 2 gold | 3% with staff |

A nation can have just one institutional conversion or installed project at a time. A new term requires fresh approval. **Withdraw approval** keeps the existing quote and deadline. **Cancel schedule**, loss of the site, expiry or a charter change clears an unstarted order without payment. A successful manual **Commission** replaces the schedule immediately. To undo paid work, use **Cancel conversion** for the unspent portion or **Return rooms to civilian use** after completion. The host survives. Completed rooms can remain dormant under another charter.

## Research and supply

Choose **Government → Automation → Research and supply**. Each of the following can have one pending proposal. Select the target, schedule it for review, check its price and conditions and use **Approve proposal**. Scheduling alone changes no assignments or stocks. The cabinet reviews these requests independently, in the order scheduled, after room conversions and before routine decisions. Several may take effect on the same dawn. The decision queue and its interval do not delay these reviews.

| Proposal | Authority and limits |
| --- | --- |
| Study funding | Launch and pay for one discovery when the ordinary queue and any Age plan are clear. Meet the prerequisites, staff the required institution and deliver materials within normal reach. A scholar still has to do the work. Manually queuing the target releases this proposal and uses the ordinary budget. |
| Research grant | In Ages, choose an unlocked programme at a compatible site. One payment commissions ordinary shifts there. A completed grant raises research output by 18% in the applicable field. Most use the field under study when the shifts finish. Power and Frontier Science grants have fixed fields. |
| Research freight | With local stores, authorise deliveries for the current unfunded first study. The ordinary research budget still applies. At dawn the first suitable idle automatic worker can collect the missing material. Only one research load travels at a time. A change at the head of the queue ends this mandate. Loaded carriers finish their trip before returning to automatic work. |
| Company supply | With local stores, choose a company without automatic deliveries. When its least supplied soldier on land falls below two days of rations, start automatic supply from a safe depot above the company’s civilian reserve. **Companies** then controls continuing service, carrier numbers and cart costs. |

The general treasury reserve and per-payment ceiling protect study funding and grant commissions. **Material reserve** sets how much of each ingredient must remain in national stock after these payments. Food bills also protect locked reserves and four days of meals. A freight mandate cannot prevent the normal research system paying for a study you already queued. Set cart reserves in **Companies** before requesting company supply.

A fourteen-day mandate ends at the displayed final dawn. Withdrawing approval stops future execution. Removal, expiry or a charter change leaves paid work and orders already issued intact. A new term requires a fresh approval. If prices or company terms change, remove the proposal and obtain a fresh quote. Unpaid wages, meal coverage under 95%, exile, loss of government and the optional wartime hold pause new assignments and payments.

When carriers cannot be found, use **Administration** to review paused dispatch, free workers and reserved builders. Keep an adult idle under automatic orders with no other task. The dispatch check tries the four nearest candidates. Move a willing worker closer or open a road if necessary. The company alert checks the preferred stocked depot, then the backup or nearest stocked depot. Select a different preference if the route is exposed. **Locate** buttons show the proposed sites and carrier. The cabinet rechecks their availability at dawn.

## Safeguards

- **Treasury reserve** starts at 20 gold. A paid automatic decision or approved conversion must leave at least this amount. With a reserve of 20, shared rooms require 24 gold and dedicated rooms require 29. The reserve also applies to delegated laws and paid petition responses. This setting does not lock funds against manual purchases, wages, upkeep or every later cost of a commitment.
- **Fee limit** applies separately to each listed decision fee and the gold portion of each scheduled conversion. A limit of 5 permits a shared conversion and blocks a dedicated one. Materials and recurring upkeep are separate.
- **Interval** counts days from the last institutional decision, including a manual one. **Hold during war** blocks automatic institutional choices and scheduled conversion payments in a declared conflict. Neither control stops construction already paid for.
- A new leader term, changed wording or target, higher price, missing candidate, current ineligibility, personal-only action or lack of funds prevents a queued order from executing. Review the new terms before approving them. If an action now requires personal discretion, open Decisions.
- Missed pay, losing the national seat or meal coverage below 95% puts one-time task execution and scheduled conversions on hold. Exile also pauses conversions. Use **National overview**, **Workplaces**, **Cabinet** and **Food reserves** to investigate. A queue does not move workers, build missing sites or research missing technologies on its own.
- Routine recommendations start from the priorities of the current institution. Frugal leaders and economic emergencies favour cheaper options among close choices. A national crisis restores the institution's own priorities. AI leaders also protect their strategic reserve during food, survival or reconstruction pressure outside a political crisis.

## Computer nations and verification

Computer nations can favour a missing specialist workplace when it fits their existing strategy and there is a surplus. They review conversion opportunities on staggered twelve-day cycles, seeking staffed premises first. A shared hall becomes a fallback after 24 days under the charter and progress on the listed activity. The review requires at least 20 adults, seven days of food, 97% meal coverage, 80 wood, 60 stone and 40 gold above the government reserve. War, active military operations, unpaid wages and urgent survival or rebuilding needs can defer the work. These rules do not authorise purchases for a player who chooses **Automatic**.

The `--seat-tasks` checks cover budget, war, hardship, queue precedence, changes of terms and leader, reload and charter replacement. The `--seat-projects` scenarios cover quoted prices, approval and withdrawal, reserves, last-day processing, expiry, local stocks, construction, reload, charter changes, computer investment and release of automatic crews. Additional `--seat-tasks` checks exercise study funding, research freight cancellation with loaded goods, return to civilian automation, company ration delivery, Age grants and expiry. These are controlled cases. They do not establish that every possible decision should be delegated or that an AI workforce can reach every site.
