# Travel decisions compared

Open **How to play** in the government browser or on the **Unique mechanic** page for the opening plan, costs and a checkpoint. The advice describes the rules. Use the live decision list to check the actual volunteers, costs and nearby supplies.

## What the overlap means

[Coverage.csv](Coverage.csv) flags 46 distinct pairs among these 17 governments. [SeatChecks.cs](../../Tests/SeatChecks.cs) compares the **names of all choices immediately after opening**, including unavailable choices. It removes text from the first ` · ` onward, counts each label once and flags a pair when at least half the smaller set appears in both. The fixture uses the same starting map and seed for each comparison.

- **31 pairs involve 596 or 602.** Each has four opening choices in the sample. Every board here includes **Pack a reserve ration** and **Regroup the travelling party**, enough to meet the threshold.
- **15 more pairs join 502, 504, 507, 510, 511 and 513.** All six also offer travel to the starting Town Hall. The shared destination brings the overlap to three labels against five or six choices in the smaller set.

These are genuine shared controls. Neither the comparison nor the help text measures balance or the time needed to earn an honour. The CSV's `Complete` column remains false. The strategic differences below come from the dispatch rules, the work required on arrival and what remains at risk after the journey.

## Before leaving

[SeatTransit.cs](../../Core/SeatTransit.cs) and [SeatNomad.cs](../../Core/SeatNomad.cs) handle appointments and travel. A volunteer needs idle time, automatic work, happiness of at least 45, hunger below 20 and no conflicting assignment or queue. The first destination must be at least five metres away on the same shore. It must be a reachable, completed national building in serviceable condition. The party travels to its entrance. A new player order can interrupt the trip.

The [candidate list](../../Core/SeatCompetition.cs) samples up to ten residents, including the ruler and census speakers where eligible. It can change from one day to the next. Nearby buyers and pupils must still qualify on arrival. A seasonal move uses a six-day period. If a list is empty, check the next review before committing more supplies.

Departure needs at least 95% meal coverage and surplus food above protected reserves. Packing two extra food buys two more days on the next leg. Six delay blocks departures and cuts hauling by 8%. Regrouping clears six delay and releases the temporary appointment. Spent supplies stay spent.

For 501–515, [SeatNomadReturns.cs](../../Core/SeatNomadReturns.cs) records the most recent successful visit. Act within four to eight days while the original site and delegate remain eligible and the party is idle. A new success replaces that opportunity. A successful follow-up generally grants +8% to a second activity for three to seven days. The Arctic extension pays only after two more reviews. The development stage comes from [MandateEra](../../Core/SeatMandates.cs), with the middle stage used when Ages are disabled.

## Choosing a government

The right column lists checks in [SeatNomadChecks.cs](../../Tests/SeatNomadChecks.cs) run through `--seat-nomad`. It describes what the existing scenarios exercise.

### Camps and seasonal services

[SeatNomadCamps.cs](../../Core/SeatNomadCamps.cs) defines the six arrival rules.

| Government | Decision that changes the outcome | Scenario coverage |
| --- | --- | --- |
| 501 Arctic Expedition | Rotate sites 14 m or more from the capital. Heating runs during travel and three observation days. In winter the optional scouting study needs six more fuel. | Blocks departure without fuel, checks three burns and the two extra reviews. |
| 502 Desert Caravan | Short routes preserve water for trade. Ordinary [market income limits](../../Core/Retail.cs) still apply. A marketplace lets you share three water for commerce support and local loyalty where a town exists. | Interrupts a crossing, regroups, refills and verifies the donation. |
| 503 Frontier Confederation | Survey near sites first. Each new radius must beat the recorded distance by more than five metres. Switching priorities changes the national bonus. The boundary report remembers the original priority. | Rejects a repeat survey and duplicate report. Checks follow-up timing and expiry at five starting Ages across reloads. |
| 504 Nomad Confederacy | Packing closes the active clinic or archive. Switch the next service without packing. Spend two service days on immediate relief or training, or keep the national bonus. | Opens an archive, deducts service time and removes benefits after host loss. |
| 505 Oasis Confederacy | A separate delegate negotiates for two days. The steward needs 45 happiness during negotiation. Access ends below 40. Early surrender compensates the steward and ends the lease. | Checks independent participants, loss of consent and the treasury-to-steward payment after reload. |
| 506 Steppe Khanate | Two riders alternate pastures across seasons. The second must be from a different household or have no assigned household. With Husbandry, check adult horses, health and grazing. The assembly uses ten grazing points and the follow-up supper uses two food. | Assembles two distinct volunteers and holds supper. The default fixture does not exercise the horse thresholds. |

### Courts, trade and contracts

[SeatNomadCourts.cs](../../Core/SeatNomadCourts.cs) uses the same travel order for six different commitments.

| Government | Decision that changes the outcome | Scenario coverage |
| --- | --- | --- |
| 507 Wandering Kingdom | Reserve the serving sovereign for the journey and two court days. A petition uses two session days. Succession can end the service. The capital stays put. | Preserves a ruler’s queued order, verifies the travelling ruler’s identity and checks the petition cost. |
| 508 Migratory Republic | A strict majority of at least three delegates authorises the destination. Send two representatives before expiry. Minutes of a contested success earn more regional support. | Exercises rejection, a unanimous approval, arrival and publication. |
| 509 Pastoral Confederacy | Negotiate the receiving pen before dispatch. Classic checks two inspection days. Husbandry moves a real adult between compatible herds. Recalling the herder leaves an existing drive intact. | Checks Classic inspection and a separate cattle drive, including animal conservation and grazing recovery. |
| 510 Travelling Merchants | Each departure consumes two timber. A buyer must keep one gold and cannot be the preceding buyer. Payment goes to the merchant. A sale of at least two gold can fund a rebate. | Checks the buyer and seller balances and one-coin refund. |
| 511 Wandering Scholars | Keep a spare bed and secure a new pupil. Two teaching days and a surplus meal complete the exchange. Two local timber fund an optional copy and experience for both people. | Checks the pupil’s identity and experience after leaving a copy. |
| 512 Mobile Workshop Guild | Take damaged sites without improvements in different settlements. Reserve two timber for repairs and two extra for a guarantee if damage remains. | Checks two repair stages and the four timber spent. |

### Shelter, fisheries and pilgrimage

[SeatNomadJourneys.cs](../../Core/SeatNomadJourneys.cs) handles these longer commitments.

| Government | Decision that changes the outcome | Scenario coverage |
| --- | --- | --- |
| 513 Refugee Caravan | Keep the guide near an unhoused applicant and cohesion at 40 or above. Existing residents and bed reservations take priority on arrival. | Verifies assignment of a real home and exercises the welcome meal. |
| 514 Seasonal Fisherfolk | Changing docks ends the old service. Classic needs positive food production outside winter. With food simulation, check an open fish population above both two fish and a third of capacity, then register a new national landing. | Checks Classic supply loss and voluntary closure. The landing counter is national, so this does not establish which dock landed a catch. |
| 515 Pilgrim Caravan | Commit five food to three different sites. Space consecutive stops at least 14 m apart. The same guide continues with renewed deadlines. Publishing the route needs all three sites and two timber. | Reloads on the second leg and compares the resulting journey and publication accounts. |

### Expeditions

[SeatFantasy.cs](../../Core/SeatFantasy.cs) and [SeatFantasyFollowup.cs](../../Core/SeatFantasyFollowup.cs) use the same dispatch controls. Both offer an extra decision **while travelling**. They do not offer the timed post-visit actions above.

| Government | Decision that changes the outcome | Scenario coverage under `--seat-fantasy` |
| --- | --- | --- |
| 596 Adventurers’ Guild | Collect four distinct quest titles. Difficulty rises at 30 and 60 m from the capital. A harder quest costs more food and time but earns more renown. One trail ration extends the deadline without counting as a day on site. | Checks a missed deadline, regrouping, a two-person expedition, story credit, renown and the two-food extension. |
| 602 Sky Monastery | Establish a retreat at elevation nine or higher. Three deliveries and a latest elevation of at least twelve earn the honour. Elevation thirteen adds a ration. Resupply the current retreat at ten days of stores or less. A sledge adds two days of stock on arrival. | Checks elevated delivery, store exhaustion, regrouping and the three-timber sledge. |

[SeatFantasyChecks.cs](../../Tests/SeatFantasyChecks.cs) and [SeatFantasyReviewChecks.cs](../../Tests/SeatFantasyReviewChecks.cs) exercise those branches. The [rural fixtures](../../Tests/SeatAgrarianChecks.cs) and [paired service fixtures](../../Tests/SeatMediaReviewChecks.cs) use controlled supplies and destinations, advance movement and daily reviews directly, and compare selected outcomes after load. They do not establish campaign-wide AI success rates, route availability on every map, or comparative difficulty over a full campaign.
