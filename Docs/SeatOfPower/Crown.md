# 001 · Crowned Monarchy

## The royal household

An estate can pass to a new sovereign in good order while the districts still contest the crown. Conversely, even a fully recognised ruler can lose access to income if the witness to the inheritance disappears. The player manages the two claims separately.

Open **The Seat of Power → Unique mechanic**. Use **Succession** for the current line, deputy, ceremony and succession law. **Family tree** follows known parents, **Estates** explains the active form of deed and **Annals** recalls the most recent royal records. Decisions below the register use the same daily allowance as the rest of the government.

The optional [Dynastic victories](Legacy.md) setting gives the Crown a separate sustained objective. The household achievement for three generations can be earned with the setting off. The victory also requires qualifying reigns, marriage in that line, national standing and working estates.

### Decisions under delegation

The household reviews local residents every six days. One willing unrelated adult can appear alongside the regular delegation. A proposal checks both partners again when made. A change of household, civilian status, health or willingness can still prevent a union.

Hereditary courts prefer a recorded child to an unrelated nominee. An older sovereign aged 55 or more without a recorded child can consider a resident with descendants of their own. This nomination can provoke a petition and the new house can interrupt the legacy. An automatic fallback nomination can yield to a later royal child. A personal appointment in the ministry remains binding.

The delegate waits to recognise a fallback family until it can afford the peers above the cash reserve. It also gives a new sovereign time to qualify before starting optional succession disputes. An impoverished court can ask a signatory household to petition an independent district with at least 50 loyalty. This costs four authority. The usual three valid endorsements are still required to ratify the compact.

A delegate prioritises the first two estates. Collecting dues requires a cash shortage, at least 65 noble loyalty and twelve days since the previous collection. This leaves at least 50 loyalty after the rent. A player may still choose to collect sooner and risk interrupting the final streak.

### Retirement with a settled deed

After serving a full year, a hereditary sovereign aged 55 or older may give notice to retire in favour of a named adult child. Both parties must be willing civilians. The court needs an undisputed, working estate deed, the national seat, no mourning or suspended titles, at least 50 loyalty, 50 trust, 55 authority and 40% approval. The ordinary succession review makes the appointment the following day. In a computer nation a ruler aged 58 or older may initiate the handover. Delegating a player's court decisions leaves this choice to the player.

### Review against Directive section 8

| Item | Implementation and evidence |
| --- | --- |
| 1. Name | **The royal household** is the dedicated institution in `Core/SeatCourts.cs`. |
| 2. Description | Settle succession, build an estate portfolio and prepare a beneficiary. The law determines who takes office. The court then tests their claims. |
| 3. Background | A marriage can bind two independent households. A steward may have custody of estates while a minor is unable to govern. Districts and neighbouring courts can challenge or support recognition. |
| 4. Persistent state | `SeatState.Accounts` stores the bearer, founder, consecutive generations, living marriage pairs, settlement, witness, beneficiary, signatures, rival, deadlines, suspended estates and recognitions. The ministry stores deputy, ward, terms and skills. |
| 5. Primary interaction | Designate a citizen or retain ordinary hereditary priority. An adult descendant takes precedence over other relatives. The oldest eligible resident starts a new line when no family member qualifies. |
| 6. Secondary interaction | Offer a marriage for 12 gold before discounts. A voluntary six-gold settlement transfers funds to the consort. Descendants of that partner retain estate rights if a deed fails this reign. This right survives the death of the consort. |
| 7. Strategic choices | Prepare a named heir, risk a failed deed, forgo tuition by leaving estates unencumbered, or withdraw a nomination and its deed. A marriage settlement trades three public trust for six noble loyalty and protects one branch. |
| 8. Specific resources | Up to five estates provide three percentage points of harvest each while active. Collecting dues trades 15 noble loyalty for income. Noble loyalty below 30 triggers a court warning. |
| 9. Decisions | Endow an estate, collect rents, appoint a steward, nominate a child, seek a district hearing, negotiate a treaty witness, settle a deed, hold a funeral or commemorate a retirement. |
| 10. Drawbacks | Failed title suspends rent and the harvest bonus for the estates in the deed. A lapsed claim or disputed accession costs six percentage points of influence. |
| 11. Crisis | Displacing the presumptive claimant opens an eight-day petition. Missing the deadline costs 12 noble loyalty, six authority and three trust. A contested accession can remain unresolved after the ruler takes office. |
| 12. Recovery | Ratify three valid endorsements including at least one local household and district, convene the peers, or withdraw the disputed nomination before accession. Confirm suspended titles for four gold each or give up the land for four trust at a cost of five noble loyalty. |
| 13. Achievements | **An undisputed line** needs a living local consort, a named heir, 70 noble loyalty and no dispute. **Three generations of the Crown** needs two successive transfers to actual descendants. Temporary regents do not count. |
| 14. National systems | A live non-aggression, defensive, federation or research agreement can support a petition. Mutual contact, peace, trust and grievance are checked again on accession. The court never starts a war or concludes a treaty automatically. The Royal Palace is available through Projects. |
| 15. Citizens and leadership | Marriage requires separate households, no known common ancestor, civilian availability, ages 18+, health 50+, happiness 45+, hunger below 20 and freedom from detention, embarkation, court proceedings and pending migration. A living marriage bars another union even after abdication. An heir can inherit training in one leadership skill, capped at 100. |
| 16. Early Ages 1–4 | Spend one gold on an oath. The steward must still be a willing, available citizen when the beneficiary takes office. Success grants six Command and four noble loyalty. |
| 17. Middle Ages 5–8 | Three gold, two wood at the capital and four local loyalty secure a district charter. The inhabited district must retain 45 loyalty and independence. Success restores eight local loyalty and grants eight Administration. |
| 18. Industrial Ages 9–10 | Seven gold and five noble loyalty secure duplicate civil records. No living witness is needed. The heir receives ten Economics. Timeless campaigns use this form. |
| 19. Modern Ages 11–13 | A four-gold public investiture needs at least 50 approval at signing and succession. Success grants eight Diplomacy and five trust. |
| 20. Future Ages 14–16 | A ten-gold rehearsal costs six noble loyalty. Choose twelve Foresight or Integrity. Existing deeds retain their original terms when the Age changes. |
| 21. AI | The computer and delegated player court use the ordinary legal choices, treasury reserve and daily limit. They prioritise recognition, commemoration, stewardship for minors and disputed title recovery. Family nominees are reviewed every six days. Low trust favours an ethics rehearsal. |
| 22. Dedicated UI | `View/RoyalHouse.cs` adds a portrait, generation and stewardship summary plus four views within the institution. The family tree resolves living citizens, dead relatives and recorded emigrants. |
| 23. Tooltips | The government decision renderer shows the activity, consequences, adjusted gold cost and current refusal reason. The succession panel also exposes endangered witness, district and public approval requirements. |
| 24. History | Marriages, deeds, regencies, inheritance, title remedies and commemorations enter the campaign chronicle with the sovereign and a related citizen where applicable. National minutes retain 80 entries, ministry proceedings 32 and prior terms 64. |
| 25. Migration | Older accounts lacking the house fields begin with the incumbent as founder. The first daily review imports the existing union without a new fee. It preserves existing petition evidence. The ordinary save path validates the paired register, deed type, witness and estate totals. |
| 26. Functional tests | `Tests/SeatDynastyChecks.cs` runs under `--seat-dynasty`. It exercises refusal, local and treaty evidence, treaty withdrawal, crisis and late recovery, succession through archived parents, two future options, every Age tier, Timeless, spouse payment and protection, both title remedies, pre-register marriage migration and a delegated campaign replay. |
| 27. Exclusive traits | Royal Estates, Crown Levies, Palace Guard and Royal Mint are in `Data/nations.json`. Marriage Portions, Heralds of the Blood, Nursery Regents and Crown Wardships are in `Core/SeatSignatures.cs`. The marriage and peers discounts retain their original decision IDs. |
| 28. Titles | The default is **Crowned Sovereign**. The register uses the current term’s configured title and identifies temporary regents separately. |
| 29. Succession presentation | Coronation and previous reigns use the ministry’s ceremony and history. A royal funeral follows a death. A living former ruler receives a commemoration. Laws 121–130 permit constitutional changes to how the office is filled. |
| 30. Distinguishing feature | A real child, a consort’s child and a temporary steward have different rights. The right to govern, public recognition and the right to estate income can diverge and be restored independently. |

### Scope and verification limits

- The population model records one parent per person. The tree follows those links and displays up to 24 known relatives, including two descendant levels and up to four sibling branches. Marriage does not rewrite parentage, cause a birth, merge household balances or create a second biological parent. The ministry offers the complete eligible roster.
- The charter retains up to twelve living royal couples. Outside this charter, historical records survive but a change of government clears institution-specific accounts under the general transition rule. Older campaigns cannot recover unrecorded previous marriages.
- Estates are rights to production and income. No map parcel changes owner. Marriage proposals are domestic. International involvement uses diplomatic witnesses and existing treaties.
- The 0.16.4 baseline with seed 12164 reached term four in 64 years. The second ruler began a new line. By day 1,536 the Crown had three recognised sovereigns, five estates and a family union, but noble loyalty was 49. The diagnostic run observed 181 days below the loyalty threshold. The revised delegates preserve the original victory requirements. [Annual reload evidence](Testing.md#longer-campaigns) includes the earlier 64 in-memory checkpoints.
- The final 0.16.5 trial reached three recognised sovereigns under Aren Vale on day 1,191. The first ruler had 448 qualifying days, but the second began a new family line. The new line qualified over the second through fourth terms. The award survived another succession, reaching term five by day 1,536. The day 217 branch moved to parliamentary government with one active law, eight ministers, a consort and a named heir. The independent four-country campaign left the same charter at 1.75 gold after twelve years. See [the campaign evidence](Testing.md#longer-campaigns) for the difference in starting opposition.
- A preliminary 0.16.5 development run with seed 12164 and retirement enabled recorded the first dynastic award on day 1,273 under Neris Reed. The original line broke at its first transfer. The register subsequently recognised three rulers from the new line, including one with just 11 qualifying days and 69 interrupted days. The campaign completed 64 annual reload checks. This establishes a reachable result for one seed, without estimating the overall likelihood.
- The deterministic tests accelerate dates and create real citizens of specified ages for the generation, death and regency paths. A separate test advances normal ticks through a delegated campaign save and reload. Fixtures cover each Age band independently. They do not wait through an entire naturally ageing dynasty or certify UI layout on every display.
