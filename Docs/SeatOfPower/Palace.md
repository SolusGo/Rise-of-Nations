# Palace Aristocracy and Enlightened Despotism

Open **Government → Decisions**. Expand the appointment record or pilot register for the active case. Use **Cabinet** to inspect offices, **Accession** for the ceremony and **Prior reigns** for leadership history. Each court uses the ordinary daily decision allowance. The terms of a case stay fixed as Ages change.

## 016 · Palace Aristocracy

Sponsor a minister, keep rivalry below four and open a hearing. The court selects a willing challenger from another household. Check the current margin before ruling. A tie favours the incumbent. A practical test adds eight to the challenger’s case for four gold and uses a decision day. Confirming the minister leaves the appointment intact. Replacing them transfers the actual office and patronage.

You have four decision days after opening. A change of ruler or favourite ends an unresolved contest at dawn. A change of office can invalidate the original appointment even when the favourite still holds another post. Withdraw before the deadline to keep the current cabinet at the cost of two authority and one rivalry. When the hearing lapses, hear the opposition or mediate.

## 017 · Enlightened Despotism

Charter an academy and recruit a local volunteer. A rest trial can help an injured or tired resident. A housing trial gives an unhoused resident money immediately, then improves their morale as field observations proceed. The grant does not assign housing. The court ranks applicants by need and skips those without a nearby team, required supplies or eligible district. Keep participants near the same district, on the same shore and eligible through publication. A lost capital, occupation or resistance over four can block progress.

Decide within six days of opening. Local publication gives the district six loyalty and reduces resistance by three. A national directive lasts 7–11 days and costs five gold, three additional resistance and 5% influence while in force. Consult before publication if a national directive would provoke a blockade. A completed study can still lapse if no decision follows. Another pilot becomes available 9–13 days after publication, or four days after withdrawal or failure.

## Directive section 8 review

| Criterion | 016 Palace Aristocracy | 017 Enlightened Despotism |
| --- | --- | --- |
| 1. Institution | Palace factions and the appointments chamber | Reform salons and the academy field office |
| 2. Purpose | Decide which household should hold a contested ministry. | Choose whether to adopt a local reform across the nation. |
| 3. Background | A chamberlain relies on court patronage and competing houses. | Academy fellows test a ruler’s proposals against elite opposition. |
| 4. Persistent state | Sponsor, portfolio, appointment date, reign, households’ representatives, procedure, deadline, latest ruling and remaining mandate. | Academies, resistance, district, participants, protocol, observations, deadline, publication history and duration. |
| 5. Primary action | Sponsor a serving minister. | Charter an academy. |
| 6. Secondary action | Invite a challenge, then test the candidate or decide directly. | Select a rest trial or a housing grant, then publish the findings. |
| 7. Strategy | Follow the panel for two trust, eight minister loyalty, two less rivalry and 8% civic building for 6–10 days. Override to keep a preferred appointment. | Keep district benefits local or obtain +12% recovery or housebuilding nationally. |
| 8. Resources | Sponsored places, cabinet workload, minister loyalty and access to the sovereign. | Academies grant 5% research each. Field work adds five fatigue to the fellow per observation. |
| 9. Decisions | Staff, sponsor, hear, examine, confirm, replace, withdraw, mediate, purge or petition. | Charter, consult, review a statute, exchange studies, test breaks or grants, publish, enact or shelve. |
| 10. Drawback | Override costs five trust, eight minister loyalty and four extra rivalry. Removing a confirmed minister ends the mandate at the next review. | Inputs stay spent after failure. Shelving costs two trust. A missed deadline costs three trust and adds three resistance. |
| 11. Crisis | Four rivalry causes deadlock. Unresolved hearings can precipitate it. | Resistance over four blocks pilots. A missing fellow or resident can also halt observations. |
| 12. Recovery | Mediate for six gold or hear the opposition for four authority in deadlock. | Consult for five gold, guarantee privileges for eight authority or use a qualified statutory review. |
| 13. Honour | Court of equals requires at least three sponsored seats and zero rivalry. | Enlightened settlement requires at least three academies and zero resistance. |
| 14. National systems | Cabinet appointments, political standing and the Chamber of Patrons at a Civic Office. | District loyalty, material stocks, existing statutes, treaty partners and the Academy of Reform at a University. |
| 15. People | A willing civilian challenger from a different household, a serving minister and a presiding ruler. The loser and winner affect their respective interests. | Named civilian, researcher and optional verifier. Each observation restores up to ten fatigue and three health, or awards two happiness on a housing grant. |
| 16. Ages 1–4 | The challenger needs 70 fatigue or less and gains six fatigue on ruling. | Three dawns within 20 m of the district centre. Later protocols allow 42 m. |
| 17. Ages 5–8 | An inhabited district at 40 loyalty or more gains four loyalty for a supported ruling or loses six for an override. | Maintain 50 loyalty and complete two dawns. |
| 18. Ages 9–10 and Timeless | Three wood for written examination papers. | Two extra wood for records and two dawns. |
| 19. Ages 11–13 | Require 45% approval. Lower approval favours the challenger in the margin calculation. | Maintain 50% approval and complete two dawns. |
| 20. Ages 14–16 | A third household must witness the decision. The witness gains four happiness for agreement or loses six for an override. | An independent second researcher reduces observation time to one dawn. |
| 21. Delegation | Computer rulers can open funded hearings and follow the panel. Human delegation cannot initiate a contest or automatically transfer an office. | Prefer rest to grants where a qualifying volunteer exists. Prefer local publication during unrest, low approval or fragile loyalty. |
| 22. UI | Appointment, witness, loyalty, margin, test, deadlines and latest ruling. | Participant, district, fellow, verifier, deadline, current directive and previous publication. |
| 23. Tooltips | Toggle explains the record. Decisions show fees and whether the ruling overrides the panel. | Toggle explains the register. Decisions show grant, observation conditions, material bill and effects. |
| 24. History | Appointment notes, national minutes, personal honours, latest winner and loser, and counts for overrides, transfers and lapses. | National minutes, publication honours, latest pilot, fellow and town, plus local, national and failure counts. |
| 25. Migration | Earlier saves start without contests. Changing charter dissolves the hearing without a new appointment. | Earlier saves start without pilots. Charter changes close trials and keep delivered services. |
| 26. Checks | Six settings, paired reloads, appointments, loss of eligibility, invalid identities, deadlines, recovery and delegation. | Six settings, interrupted observations, materials, grants, invalid work counts, paired reloads, directives, local publication, expiry and delegation. |
| 27. Exclusive traits | Access Rolls, Court Apartments, Salon Debates, Privy Purse, Royal Pages, Chamber Factions, Palace Physician, Audience Hall. | Imperial Lectures, Mandated Schools, Public Demonstrations, Reform Commissions, Edicts of Toleration, Experimental Farms, Survey Monopoly, Royal Dispensaries. |
| 28. Default title | High Chamberlain | Royal Reformer |
| 29. Accession | Opening audience of the chamberlain under patrician succession. | Reading of the reform programme under hereditary succession. |
| 30. Distinction | A ruling changes an actual cabinet office, with a mandate tied to its holder. | A field trial delivers services before publication and lets the court decide their political reach. |

### Evidence and limits

[Scenario checks](../../Tests/SeatPalaceChecks.cs) use `--seat-palace`. The tests advance institutional dawns in controlled districts. They stage willing adults, distinct households and treasury balances. They do not estimate recruitment rates, long-run balance or the likelihood that people keep their positions through a full working day. See [appointment rules](../../Core/SeatPalace.cs), [field protocols](../../Core/SeatPalaceAcademy.cs) and [save checks](../../Core/SeatPalaceRules.cs).

The panel uses minister scores, cabinet loyalty, optional evidence and the confidence rule. It does not simulate a vote by every resident. Candidates come from the existing bounded civic sample. Volunteers retain their ordinary work and movement orders. A housing pilot consumes four wood and grants three personal wealth from a seven-gold base charge. A rest pilot costs four gold. A directive is temporary and does not enact a permanent statute or bypass legislative votes.
