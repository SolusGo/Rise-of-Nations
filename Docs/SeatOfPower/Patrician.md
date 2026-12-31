# 004 · Patrician Oligarchy

The First Patrician chairs a six-seat council. Silk wants a cloth hall and Iron wants an ironworks. New patron nominations rank the eligible people on the court's current shortlist by personal wealth, then by citizen number. Household membership prevents the two guilds from installing members of the same account. In older saves, a missing household number means an individual account.

## Play a contested tender

1. Open **Government → Decisions**. Award one seat to Silk and another to Iron on separate days. Each seat has a base fee of six public gold. A Silk seat grants 3% trade and an Iron seat grants 3% industry. **Open the tender book** shows the proposed inspector, district, private wealth and pledges. A richer outsider can subsequently challenge an incumbent. A change of patron costs one public gold, three trust and four happiness for the outgoing patron. The guild keeps its seat count.
2. When both patrons have two or more personal gold, **Invite sealed bids**. The filing fee is three public gold. Each house posts half the patron's current personal wealth rounded down, subject to the Age limit. Neither bidder can serve as inspector. The order records the weakest eligible district and fixes the timber quote that day.
3. The petition in the upper-left alerts opens the hearing. Accept either offer within two days. Passing over a higher offer costs five trust. The loser immediately recovers their bond. The winner's gold stays on deposit.
4. Follow **Guild contract** to deliver wood within four more days. The final day counts. The district needs the quoted wood in reach when local inventories are enabled. The clerk receives two happiness and a personal honour. A cloth hall grants six trust. An ironworks grants seven loyalty to that district. A contested delivery also pays the treasury the winner's deposit and fills one remaining seat for the winner.
5. For a simpler contract, choose a direct tender for a seated guild. The same filing fee, delivery and inspection apply. There is no deposit or free seat. The order resolves a civic supply contract. It does not place a new building on the map. The Hall of Tenders conversion is separate.

For example, two Timeless patrons with 12 and 4 gold pledge three and two. Choosing the lower bidder returns three to the first patron and costs five trust. Delivering four wood transfers two to the treasury. The public balance falls by one after the filing fee, before other economic activity. Withdrawing returns both outstanding deposits, but loses the fee and three trust.

| Period | Starting Ages | Maximum pledge | Wood due |
| --- | --- | ---: | ---: |
| Early | 1–4 | 1 | 6 |
| Middle | 5–7 | 2 | 5 |
| Industrial or Timeless | 8–10 or off | 3 | 4 |
| Modern | 11–13 | 4 | 3 |
| Future | 14–16 | 5 | 2 |

### Trouble at the hearing

* A three-seat lead is a monopoly. Add opposition seats or audit the larger bloc. An audit vacates two seats and clears arrears. Resolve open procurement before changing membership.
* Accepting either award removes both bid choices from the approval queue. Closing the contract removes its remaining instructions. A later hearing needs fresh approval, even for an identical quote. A returning country settles private bids before its households rejoin the parent state.
* An expired hearing releases both deposits and costs three trust. A missed delivery releases the outstanding bond, costs four trust and four inspector happiness, and stops procurement. Settle for six trust or audit. Unresolved crisis warnings can also incur the ordinary court review penalty.
* If the inspector becomes unavailable or conflicted, appoint another independent clerk within the same deadline. Loss of the district can force a withdrawal. A merging household vacates Iron's chair. Losing a bonded patron closes their bid. Outstanding cash goes back to a living patron or to the public treasury for an unclaimed estate. A failed bonded award leaves supplier arrears.
* The founding succession favours the wealthiest eligible property holder. The **Roll call of the trading houses** marks accession. An incoming ruler must relinquish their patronage at review. A replacement fills the chair for free and inherits the seat count. A reformed franchise can change who succeeds.
* **An open market** requires one successful contested delivery, three seats each and clear arrears. Previously recorded honours remain in the national record.

## What happened in play tests

On [three identical-start comparisons](Testing.md#matched-tenders), the scripted council delivered on day 5. When it let the original contract fail, it settled the arrears on day 10 and supplied a second order on day 13. The delegated council completed three tenders by day 13. All three approaches exhausted the treasury in the Age 12 trial. The proceeds from bids alone cannot guarantee payroll.

On six maps with fourteen neighbouring courts, every Patrician government completed at least one sealed contract. Five earned **An open market**. In the larger Age 12 survey on seed 16628, the Patricians missed one payday and opened their first staffed market the next day. The test observed no further missed pay over the next 84 days.

## Section 8 evidence

| Criteria | Implementation and verification |
| --- | --- |
| 1–4 | Patrician tenders, rivalry, public office and private wealth. The existing account map saves patron and clerk IDs, seats, bonds, quotes, deadlines, receipts, challenges and awards. |
| 5–9 | Seat a bloc, hear a challenge, invite bids, award, supply, replace the clerk, withdraw, audit or settle. Public fees, private money and local material are separate. |
| 10–13 | Monopoly, supplier default, recovery, and a balanced council after a contested delivery. |
| 14–15 | Treasury, inventory reach, guild policy, district loyalty, inspection, household membership and a ruler's private interest. |
| 16–20 | The five periods above affect both credit and timber. A quote in progress retains its terms. |
| 21 | Delegation favours funded bids and the higher offer. Ties favour the smaller bloc then Silk. Completion outranks opening new work. Late shortages can trigger withdrawal. The ordinary strategic and wage reserves still apply. |
| 22–23 | Tender book, compare decisions, consequence text, grant conditions and dated notices. |
| 24–25 | Inspection honours, minutes and treasury receipts. Legacy direct contracts retain the old inspector, town and deadline, with current period wood if a quote is absent. Pooled seats need a patron before starting new work. Charter changes return outstanding deposits. |
| 26 | Run `--seat-patrician`, `--seat-royal` and `--seat-court-campaigns`. The focused fixtures cover both awards, a richer challenger, inaccessible supplies, replacement, a death, a merger, promotion to ruler, replay, invalid registers, defaults and dissolution. |
| 27 | Patrician Credit, Estate Managers, Private Estates, Patron Guard, Household Tenders, Clients of the Forum, Merchant Villas and Patrician Schooling. |
| 28–30 | First Patrician and the roll call. The household winning a public contract can acquire a governing seat. [Merchant Crown](Dynastic.md) sells monopoly rights and [Corporate Dictatorship](Corporate.md) transfers existing concessions. |

The citizen shortlist is bounded. These results do not establish optimum tactics on every map or final accessibility and balance.
