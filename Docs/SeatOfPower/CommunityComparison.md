# Choosing between governments with similar controls

These three pairs appear in the SimilarActions column of [Coverage.csv](Coverage.csv). The [coverage check](../../Tests/SeatChecks.cs) compares the names on two decision lists immediately after their founding actions. A match means at least half the names on the shorter list also appear on the longer list. It counts unavailable options and strips text after the first middle-dot separator. Decisions that appear only during a mission or after a successful placement can be absent from this comparison.

The figures below are base prices and contributions to national policy. Check the current decision for discounts. A temporary bonus can end before its maximum term if the undertaking closes early.

## 182 Defensive Coalition and 189 Peacekeeping Directorate

Choose **182** to fortify a home district. Choose **189** when you can keep a detachment in a peaceful ally’s town and want faster recovery.

Enable diplomacy for either charter. Both require a civilian liaison and a defensive alliance. The player moves the troops. One willing, paid, stationary soldier outside combat can earn one attendance per daily review within the displayed radius, on the same shore. Local inventories also require a day of field rations. Collect three attendances in 7–11 days, depending on the Age. The watches need not be consecutive. Both honours take two completed assignments.

| Decision | 182 | 189 |
| --- | --- | --- |
| Commit | A home plan costs three gold. Each qualifying watch adds two loyalty. | A mandate costs four gold. Request military access from the ally. Both sides must be at peace. The host town must remain visible when reconnaissance is enabled. |
| While active | +12% fortification work, −6% trade. Queue walls, gates or watchtowers while troops are present. | +12% recovery, −6% trade. Check both treaties and the host town before moving reinforcements. |
| Once per undertaking | Spend two gold with distinct watches at two qualifying home districts to restore six loyalty at the second. | Spend three gold to treat an injured peacekeeper on site. A second, rested soldier takes eight fatigue. |
| If service breaks down | Missing the deadline requires an inquiry costing two authority before renewal. | Losing access suspends the mandate and clears attendance. Restore access before taking another assignment. |

Neither additional service grants attendance. The inquiry also applies to an expired peacekeeping mandate. See [consent and offers](../../Core/SeatDefenceHome.cs), [attendance and effects](../../Core/SeatDefenceReview.cs) and [district and medical support](../../Core/SeatDefenceOperations.cs).

## 454 Community Kitchen Society and 464 Soup Kitchen Commonwealth

Both kitchens start with two credits. A regular pot spends one credit and two surplus food for two portions. Serve within the next three days. Each spoiled batch adds three pressure. Six pressure cuts trade by 8%. Review the rota to remove six pressure once a crisis opens. Meal coverage must reach 95% for preparation, with enough supplies left for the protected reserve and four days of adult meals.

**454 rewards serving many diners.** With named ingredients, stock bread and vegetables. A nearby willing cook below 55 fatigue can save a credit by taking 14 fatigue. Rotate cooks and use these portions within two serving days. A one-gold shared supper uses both portions for two different guests. The first five servings raise national happiness by one each. Ten earn the honour.

**464 rewards targeting need.** Stock roots and beans with named ingredients. Regular recipients need hunger, missed meals, no home or wealth below two. If nobody qualifies on the shortlist, a relief round searches the national roll and leaves the portion available if nobody qualifies there either. With a full pot, spend an extra credit to reach two nearby households with hunger of at least ten and ease four pressure. Five priority meals earn the honour. Each of the first seven adds 2% recovery.

These are supplementary servings that reduce individual hunger and improve happiness. The daily civilian food allocation still runs separately. See [public meals](../../Core/SeatHospitality.cs), [volunteer and household decisions](../../Core/SeatHospitalityFollowup.cs) and [ingredient checks](../../Core/SeatCulinary.cs).

## 537 Wildlife Sanctuary and 538 Animal Sanctuary

Both use the same three-day supervised placement. Each needs a willing keeper, two surplus food and ordinarily two gold. With Food enabled, both select a visible living hunt group within 90 metres of the capital. The country suspends harvesting that group during care. Without Food, the case represents local shelter animals. Three successful placements earn either honour.

**537 rewards continued observation.** Each of the first five rescues adds 2.5% foraging. Spend one gold and another two food to monitor the return. Keep the original keeper available, meal coverage at 95% or above and any enrolled group alive and visible for two more reviews. Success gives +8% scouting for 3–7 days. A failed review consumes the supplies and requires another qualifying case. Monitoring does not extend the hunting restriction.

**538 rewards donor continuity.** A willing resident with at least three wealth gives one gold to the shelter fund. Alternate contributors. One credit replaces the care fee. Report a donated case for one gold while the recorded donor and keeper are still available. Each distinct participant gains four happiness and the country gains +8% recovery for 3–7 days. A treasury-funded case still counts toward the honour and national happiness, but cannot support a donor report.

See [placements](../../Core/SeatEcology.cs), [monitoring and reporting](../../Core/SeatEcologyReviews.cs) and [hunting restrictions](../../Core/WildWork.cs).

## What the scenarios cover

* `--seat-defence` checks consent, a completed home watch and withdrawn access. [Paired continuations](../../Tests/SeatDefenceReviewChecks.cs) also check the second district and medical aid after a saved opening. The fixtures place troops directly.
* `--seat-hospitality` checks food expenditure, spoilage and separate service paths. [Follow-up scenarios](../../Tests/SeatHospitalityReviewChecks.cs) compare volunteer costs and two-household relief across a reload. These two kitchen cases use ordinary food equivalents.
* `--seat-ecology` reloads both openings and checks care, donation use and successful follow-ups in [the shelter cases](../../Tests/SeatEcologyChecks.cs). Those cases use the fallback without live wildlife. They do not establish hunting protection or lost visibility in a Food campaign.

The comparisons explain the existing choices. They do not measure how often opportunities arise in an autonomous campaign or certify balance between the paired governments.
