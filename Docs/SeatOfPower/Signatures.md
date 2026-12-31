# Signature trait ledger

## Coverage across all 765 governments

`Core/Seat*Signatures.cs` adds 5,544 signatures to the 576 existing exclusives. All 765 governments have eight exclusive traits each. The catalogue holds 6,120 exclusives and 208 shared traits, or 6,328 choices in total. The table uses catalogue numbers, independent of saved enum values.

| Governments | Rosters | Retained | Added | Traits with rebates |
| --- | ---: | ---: | ---: | ---: |
| 001–065 and fourteen listed below | 79 | 80 | 552 | 63 |
| 066–080 | 15 | 0 | 120 | 16 |
| 081–100 | 20 | 8 | 152 | 20 |
| 101–120 | 20 | 16 | 144 | 20 |
| 121–135 | 15 | 8 | 112 | 15 |
| 136–165 | 30 | 40 | 200 | 30 |
| 166–190 | 25 | 40 | 160 | 25 |
| 191–225 | 35 | 20 | 260 | 33 |
| 226–240 | 15 | 8 | 112 | 15 |
| 241–253 | 13 | 28 | 76 | 13 |
| 254–265 | 12 | 0 | 96 | 12 |
| 266–280 | 15 | 8 | 112 | 15 |
| 281–290 | 10 | 4 | 76 | 10 |
| 291–310 | 20 | 8 | 152 | 20 |
| 311–330 | 20 | 28 | 132 | 20 |
| 331–350 | 20 | 12 | 148 | 20 |
| 351–362 and 364–380 | 29 | 48 | 184 | 29 |
| 382–400 | 19 | 4 | 148 | 19 |
| 401–425 | 25 | 24 | 176 | 25 |
| 426–440 | 15 | 8 | 112 | 15 |
| 442–465 | 24 | 32 | 160 | 24 |
| 466–475 | 10 | 24 | 56 | 10 |
| 476–485 | 10 | 0 | 80 | 10 |
| 486–500 | 15 | 4 | 116 | 15 |
| 501–515 | 15 | 24 | 96 | 15 |
| 516–517 and 519–535 | 19 | 44 | 108 | 19 |
| 536–550 | 15 | 4 | 116 | 15 |
| 551–565 | 15 | 8 | 112 | 15 |
| 566–580 | 15 | 0 | 120 | 15 |
| 581–595 | 15 | 0 | 120 | 15 |
| 596–610 | 15 | 36 | 84 | 15 |
| 611–625 | 15 | 0 | 120 | 15 |
| 626–640 | 15 | 8 | 112 | 15 |
| 641–655 | 15 | 0 | 120 | 15 |
| 656–659 and 669–681 | 17 | 0 | 136 | 17 |
| 682–695 | 14 | 0 | 112 | 14 |
| 696–715 | 20 | 0 | 160 | 20 |
| 716–735 | 20 | 0 | 160 | 20 |
| 737–750 | 14 | 0 | 112 | 14 |
| 751–765 | 15 | 0 | 120 | 15 |
| Total | 765 | 576 | 5,544 | 748 |

The fourteen rosters in the first batch outside 001–065 are 363, 381, 441, 518, 660–668 and 736. The table counts each government once. Several actions can share one rebate, so the last column counts traits with a rebate. Institutional scenarios and campaign coverage are tracked separately.

## Billing and deposits

`NationPolicy.ActionGold` checks exact action IDs before numbered targets, keeping the two edicts distinct. Free actions stay free. Paid actions cost at least one gold. The board quotes the adjusted charge. Writers, growers, rights holders and athletes in 204, 205, 213 and 214 receive the same amount the treasury pays.

Assurance reserves in 209 and launch escrow in 212 take the full six gold. Claim Reserves grants 15% more housebuilding after a successful payout (`settled`). Launch Finance grants 14% more influence after a completed international launch (`launches`). Depositing gold alone activates neither benefit.

The Time Capsule Society in 650 discounts the trust's opening fee. Both capsule choices reserve the full six gold. Honouring a promise after a campaign year returns that amount once and starts eight days of teaching or housing support. Breaking the seal or changing government forfeits the deposit.

## Saves and transitions

Append new trait IDs after `PerfectlyOrdinaryHolidays` (6327). Existing saves keep their selections and empty slots. Policy reconstruction reads current national conditions and saved institutional accounts. Changing charters closes the outgoing accounts.

The 526 governments from 226–765 outside the fourteen early rosters each add one fee rebate and one distinct milestone. The financial governments in 226–240 discount administrative fees only. Numbered targets include technical appointments, grain agreements, apiary sites, airline partners and studio rooms. Each milestone reads a positive counter under the matching government number. Two institutions can therefore use the same counter name without sharing progress. A benefit tied to a current state can lapse. In 754 the introductions benefit applies to the current social circle and resets when members retire it.

The Constitution panel previews lost signatures and offers seven replacement choices per page. Search covers shared traits and incoming signatures. Selections persist across pages. Unrestricted campaigns can select foreign signatures. Their base effects apply, while owner-specific rebates and milestones show as inactive. Two native signatures activate one government pair bonus. The panel cannot refit the current government in place.

## Verification

Use `--governments` for `GovernmentChecks.Run`, including 21,420 native signature pairs, `ExerciseTraditions` and `ExerciseDiscounts`. `ExerciseInstitutionMilestones` checks quoted prices, foreign ledgers and reloads with supplied counter values. It acquires a local record before checking museum curation. It does not play through each milestone.

`ExerciseExamSignatures` commissions an official through the examination board. Anonymous Papers lowers the drafting charge from four gold to three. Appointments List adds 14% to roadworks only after appointment. Use `--seat-exam` for the civil service scenarios and `--seat-matrix` for founding and reload coverage. See [Testing.md](Testing.md) for recorded runs.

`--seat-gaming` exercises governments 382–390 in timeless mode and Ages 1 and 14. Game Studio and Game Publisher retain their six latest original titles. Open Calls reduces advertising fees. The maker keeps the full advance and receives the agreed payment upon publication.

`--seat-future` and `--seat-absurd` each exercise 15 governments in timeless mode and Ages 1 and 14. The scenarios cover programme interruptions, material accounting, archive redundancy, capsule escrow, district autonomy, consecutive road inspections, waiting times, deadline expiry and save parity.
