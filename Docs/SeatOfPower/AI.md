# How computer governments decide

A country can have a legal action on screen and still have a reason to wait. To investigate a quiet board, start with the leader and the current day's decision. Then check its queue, campaign rules, staffing, deadlines, required supplies and [affordability](FiscalAI.md).

## When a government waits

The [six-start survey](CampaignSurvey.csv) has one row per government. Use **QuietSeeds** for idle starts, **NoClearDaySeeds** for crises with no later clear day and **MissedPaySeeds** to investigate affordability. The [reproduction guide](Testing.md#reproduce-the-survey) gives the seed and inventory schedule. Observe the current board before changing resources.

For [Mountain Hold](Estates.md#122-mountain-hold), a fractional day of mining can leave the mine unstaffed even with a full warehouse. Review the independent families available to accept service. For [Military Industrial State](ServiceRegisters.md#183-military-industrial-state), compare recent production with the full quota and the number of remaining reviews. At delivery, check the capital’s stock separately.

A player can [reserve individual choices](Tasks.md#reserve-an-action-for-yourself) under delegation. A repeat approval authorises the same eligible offer on up to three reviews. A recommendation, an approval and an execution are separate events.

## Order of decisions

1. The [government review](../../Core/SeatOfPower.cs) checks the current term, foreign visits, pending events and existing coalition promises. It expires laws, updates the project and reviews standing orders.
2. The government updates its institution and prepares the decision list. It then reviews interest groups and takes an opinion poll. An absorbed government skips this work. A vacant office cannot spend a normal institutional decision.
3. The [decision handler](../../Core/SeatTasks.cs) checks the player's first queued task. If it cannot run, ordinary delegation waits too. Resolving the block or withdrawing that task can restore discretionary choices.
4. Computers and leaders with delegated authority consider entries with positive priority. Eligibility, order limits and reserves still apply. Pressure on supplies or a frugal ruler can favour a lower fee. A crisis changes those savings priorities. A zero-priority choice can remain available to the player.
5. Automatic law proposals have a separate seven-day schedule. A busy action board does not determine whether a bill passes. Check the sponsors, votes, opposition and [coalition terms](Coalitions.md).

For a player, **Government → Automation** controls delegation. The [early trading order](Payroll.md) is a separate choice in Treasury. **Protect cash** on the Decisions page changes the visible list only.

## Interpreting results

| Question | Trial or report | What to look for |
| --- | --- | --- |
| Can it act at founding? | [Coverage](Coverage.csv) and `--seat-matrix` | Opening costs, four slots, availability at each starting Age and persistence |
| Why did it wait? | `--seat-season`, [one-year audit](CampaignAudit.csv) and [conditional cases](Crises.md) | Compare the most frequent hold with the listed manual choice. A legal choice need not have positive priority. |
| Can people keep working? | `--seat-fiscal-ai`, `--seat-payroll` and `--seat-recovery` | First missing wage, net budget, food, protected materials, merchant staffing and the subsequent return to full pay |
| Does the state survive succession? | `--seat-generations`, `--seat-elective`, `--seat-royal` and `--seat-transfer` | Recheck living electors, titleholders, active duties, project status, terms of office and the [recorded line of descent](Testing.md#two-courts-across-84-years). |
| Can a nation respond to enemies? | `--seat-crisis`, `--seat-legion` and `--seat-defence` | Compare forced wartime conditions with unscripted campaigns. A successful defence against a declared war does not demonstrate willingness to start one. |

In the 0.16.6 annual survey 759 of 765 governments acted and 625 acted repeatedly. Six waited for opportunities. In the 12-year four-country trial, decisions ranged from 15 for the Crown to 286 for the esports club. Their play styles reward different cadences. Review what remains actionable between major events before assigning full strategic acceptance. The [scenario ledger](Acceptance.md) records where that evidence is still missing.
