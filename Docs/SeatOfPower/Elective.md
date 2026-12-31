# 002 · Elective Kingdom

## College of electors

A high king can command a majority in the diet and still lose the succession to a rival house. A promise buys a hearing for a particular citizen. Honouring it earns a temporary seat. Ratifying three seats confirms the **current** reign and admits the contributing households to the college. The college proposes candidates for the **next** reign.

### Playing a reign

In Government → Decisions, expand **Show the electoral roll** to compare the available speakers, their interests, diet seats and endorsements. A summons changes the next petitioner. It takes a day without committing the treasury. Households with wealth or service usually speak first. A previous petitioner and houses already represented yield priority. A household may return to the diet more than once.

| Decision | Consequence |
| --- | --- |
| Promise a lesser office | Reserve up to two seats. Fund the office for 9 gold by the deadline. Sealed Promises reduces this fee. Gain 4 authority and give the petitioner 3 happiness. |
| Guarantee a district hearing | Reserve one seat. Visit the chosen district by the deadline for 3 authority. Its loyalty rises by 7 and the petitioner gains 3 happiness. |
| Release a petition | Lose its pending seats. An unavailable speaker or lost district costs 2 authority. Otherwise lose 6 authority and 3 personal happiness. Existing settled seats remain. |
| Ratify a mandate | Spend the three oldest settled seats for 14 authority and 4 trust. Their houses can sponsor candidates under parliamentary succession. Each settled seat contributes 2% influence until spent. |
| Nominate | Each ratified house may back one willing candidate from a different household. The nominee gets a place on the slate and a preference bonus from that house alone. |
| Pay reparations | Restore the injured petitioner's 6 lost happiness and reopen talks for 12 gold. Electors’ Lodgings reduces this fee. Lost seats stay withdrawn. |
| Withdraw the claim | Clear the default for 9 authority. There is no compensation to the petitioner. |

Five settled seats earn **Unanimous diet**. Ratify earlier if you need legitimacy, a nomination or a mandate for the optional multigenerational victory. A default costs 4 trust and 6 personal happiness, empties the entire diet and ends every nomination. An unresolved crisis can further erode trust at reviews. Changing the charter closes outstanding obligations with a trust penalty. A reform away from parliamentary succession releases sponsors but leaves open petitions due.

### Choosing a ruler

Under the founding law, the title is High King, the term lasts 18 days and a regular ballot returns a new sovereign. Up to five different houses may sponsor rivals or agree on a common candidate. Each household still casts one ballot. Where an endorsement remains valid, its speaker represents the house in place of its happiest adult. The household preference bonus works alongside ordinary family, age, wealth, happiness and policy preferences. The normal voting method resolves the count. Personal nominations confer no extra ballots and never appoint the winner directly.

A speaker or nominee must be a domestic adult in serviceable condition, with at least 30 health and 35 happiness, hunger below 20, no court or migration order, and neither captured nor aboard a ship. A prospective elector may also reject a distant match in age, wealth or standing. The vote rechecks eligibility and separate households. If a candidate disappears, a surviving sponsor may propose another after review. A change of voting law can remove the college’s authority entirely. A confidence challenge uses its own electorate and two-candidate slate.

An incoming ruler inherits unfinished deadlines, including the opportunity to fulfil or publicly release a promise. Settled spare seats and nominations expire. The previous mandate cannot satisfy the incoming ruler’s personal requirement. The term archive, regular election results, decisions log and recent return on the electoral roll record the outcome. The succession rite is **Return of the royal electors** under the household franchise.

| Age | Record | Fulfilment window | Bonus to sponsor preference |
| --- | --- | --- | --- |
| Early | Personal oaths | 3 days | 10 |
| Middle | Sealed writs | 4 days | 9 |
| Industrial | Printed rolls | 5 days | 8 |
| Modern | Public debates | 6 days | 7 |
| Late and future | Audited returns | 7 days | 6 |
| Ages disabled | Charter rolls | 5 days | 8 |

The crown gains time to settle promises as the personal influence of an endorsement declines. Delegated governments prioritise redress and pending promises, use hearings to conserve funds, avoid new commitments immediately before a term ends and nominate willing candidates after securing their own mandate. A bounded pool of local adults, census speakers and already recorded participants supplies the court. The election itself uses all eligible households.

### Coverage of the thirty requirements

| Items | Implementation |
| --- | --- |
| 1–4 | Named college, rivalry between houses, standing, five diet seats, named speakers, endorsements, deadlines and succession results in the existing national accounts and records. |
| 5–9 | Choose a petitioner, negotiate the office or hearing, ratify or save seats and nominate a successor. Timed obligations, scarce seats and the appointments above determine the choices. |
| 10–15 | Default, release, reparations, public reprimand, Unanimous diet, district loyalty, treasury, influence, happiness and actual electoral consequences. |
| 16–20 | Five changing settlement periods and five preference weights shown above. |
| 21–24 | Delegation, the roll, contextual decision tooltips and blockers, history and the royal return. |
| 25–26 | Existing unnamed votes can ratify but cannot manufacture sponsors. Existing office promises remain payable. The bounded register rejects inconsistent pending seats and endorsements without electors. |
| 27–29 | Royal Moot, Knightly Orders, Burgher Rights, Royal Post, Electors’ Lodgings, Travelling Diet, Knight Electors and Sealed Promises. High King, household return rite, franchise and counts follow the selected constitution. |
| 30 | A petitioner whose office provides two diet seats still casts just one household ballot at succession. Current legitimacy and the next ballot can diverge. |

### Verification scope

`--seat-elective` compares an endorsed succession with an unendorsed control, checks reload parity, all four voting methods with a withdrawn endorsement, five Age bands, defaults, absent speakers, constitutional transfer, poor AI, legacy votes and invalid data. It uses controlled adult households to isolate voting effects. `--seat-royal` includes legacy office fulfilment. `--seat-legacy` checks repeated and multigenerational mandates. These scenarios do not estimate the natural frequency of a particular candidate winning.
