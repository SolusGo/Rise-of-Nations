# Imperial Dynasty and Merchant Crown

Open **Government → Decisions** and expand the imperial collection or franchise ledger. Both courts use one decision per day. Prices below are base charges. Read the current quote before committing. Terms agreed before an Age change keep their original form.

## 009 · Imperial Dynasty

Record an accession early or wait until a work can go straight into the annals. An inscription without evidence can receive an annotation later. An eligible achievement creates one opportunity for an edition. Prepare it before the sovereign leaves office. A commissioned edition can finish after a succession. Check the named archivists and publication conditions before the deadline.

A different sovereign decides whether to teach the court from the sealed volume or display it publicly. The former benefits a direct descendant most. Public access helps research and trust while reducing influence. Either choice consumes the book. The incoming sovereign still needs a fresh achievement for a verified reign. See [royal legacies](Legacy.md) for the optional dynastic victory.

## 010 · Merchant Crown

A new franchise can support a private deposit. Keep three clear decision days after signing, two to fulfil orders and one to settle. A further auction may extend the ordinary monopoly, but the bond retains its deadline. At settlement choose between pocketing the pledged fee as treasury revenue and refunding it to open a route. The latter releases a charter and helps hauling.

When the term is too short, wait for another franchise. If delivery becomes impossible, release the merchant before the deadline for four authority. Lapse, loss of the holder or withdrawal of the last concession triggers a boycott. Refunds follow the living holder after migration, then the first living recorded child if the holder died, then the treasury if nobody remains. Goods already delivered remain spent.

## Directive section 8 review

| Criterion | 009 Imperial Dynasty | 010 Merchant Crown |
| --- | --- | --- |
| 1. Institution | Imperial annals and the imperial collection | Royal monopolies and the franchise ledger |
| 2. Purpose | Carry a verified work into a later reign. | Finance the court by selling exclusive rights and settling bonded licences. |
| 3. Background | A royal chronicler can preserve evidence that outlives its author. | Markets accept exclusion in exchange for predictable contractual terms. |
| 4. Persistent state | Source category, author and term, medium, staff, district, proofs, seal, circulation and last three readings. | Holder, stake, charter receipts already pledged, order types, district, term, trade grounds, forfeited opportunities and refunds. |
| 5. Primary decision | Record a reign and commission a verified work. | Auction a monopoly or sell a local or export licence. |
| 6. Secondary decision | Replace staff, open the collection or tutor the next ruler. | Invite security, deliver two lots, certify sales where eligible or release the merchant. |
| 7. Strategic choice | Private study costs three trust for up to 12 skill points for a descendant or six for another successor. Public reading gives four trust, +10% research and −4% influence for 6–10 days. | Keep the fee and licence, or release a charter for four trust and +10% hauling for 4–8 days. |
| 8. Resources | One active volume, dated evidence and the archivists’ availability. | A resident deposits 2–5 personal gold and must retain at least two. Held gold is excluded from receipts. |
| 9. Actions | Record, annotate, exchange copies, commission, replace staff, study or exhibit. | Auction, licence, export, redeem, bond, supply, certify, settle or refund. |
| 10. Drawback | Inputs stay spent after failure. A lost edition costs four trust. | Each open charter costs 5% trade. A broken bond adds a further 8% trade and two happiness penalty. |
| 11. Crisis | Rewriting history disputes the record. An unavailable editor or district can delay the proofs. | Three concessions provoke opposition. Breach freezes new bonding and damages trust. |
| 12. Recovery | Commission a critical edition, replace missing witnesses or district, or abandon the work and recommission while eligible. | Buy out an excess franchise. Resolve the bond boycott by a hearing or district tribunal. |
| 13. Honour | Three reigns remembered requires three entries, two transfers and no dispute. | Crown without debt requires 45 gross receipts and no open charter. |
| 14. Systems | Building, settlement, monument and discovery records supply evidence. A treaty partner can receive a copy. Imperial Archive uses a Civic Office. | Capital stocks, staffed markets, outside receipts and treaties affect decisions. Chartered Exchange uses a Marketplace. |
| 15. Citizens | Willing civilian editors, a real author, serving successor and recorded ancestry. | A willing merchant, district residents and actual market staff. |
| 16. Ages 1–4 | One gold for three recitals. Each adds six fatigue. Witness fatigue must stay at or below 70 before each recital. | Two gold held. Each material order consumes three wood. |
| 17. Ages 5–8 | Two gold, three stone and two reviews in an independent inhabited district at 45 loyalty. Success adds four loyalty. | Three gold held. Each order takes two stone and restores two loyalty in a district starting at 40 or more. |
| 18. Ages 9–10 and Timeless | Four gold and four wood print the edition in one review. | Four gold held. Two wood per lot. This and later forms allow a staffed market and one gold of current outside receipts to certify a lot. |
| 19. Ages 11–13 | Three gold launches two broadcasts at 50% approval. Independent publication after a fall costs three gold and six authority. | Four gold held. One wood per lot. Require paid wages and at least 95% meal coverage. |
| 20. Ages 14–16 | Five gold and two different archivists verify the work at the next review. | Five gold held. The material orders alternate two wood and two stone. |
| 21. Delegation | Favour verified works while fed and paid, replace editors, prefer a descendant’s lesson when trust permits. | Avoid repeatedly renewing profitable monopolies. Favour staffed sales, sufficient stocks, collection when cash is short and reopening when funded. |
| 22. UI | Collection, author, archivists, latest readings, skill guide and succession links. | Ledger separates gross receipts, security, certified shifts, delivered lots and collected fees. |
| 23. Tooltips | Publication terms and current refusals appear on the decision buttons. | Deposit return and withdrawal consequences appear before cancellation. |
| 24. History | National minutes, ministry notes, personal honours and a bounded three-reading register. | Deposits, inherited terms and settlements enter national minutes. The merchant receives a recorded honour. |
| 25. Migration | Earlier proof lacking a category teaches Foresight. No publication or retrospective skill is granted. A charter change closes the collection. | Older licences start without deposits. A charter change refunds the holder before clearing accounts. |
| 26. Checks | Six settings, paired continuations, true succession, interruption, publication, private skills, public expiry, forgery and invalid saves. | Six settings, paired transfers, physical lots, market certification, missed wages, cancellation, expiry, charter change and invalid deposits. |
| 27. Exclusive traits | Dynastic Annals, Dynastic Post Riders, Ancestor Mausoleums, Imperial Foundries, Banner Households, Grand Canal Census, Imperial Academicians, Mandate of Abundance. | Chartered Monopolies, Customs Houses, Crown Customs Bond, Crown Convoys, Merchant Marriages, Port Apprentices, Royal Factors, Guild Redemption. |
| 28. Default title | Dynast | Crown Merchant |
| 29. Accession | Opening of the imperial archives under hereditary rule. The register identifies the sovereign, author and successor. A regent cannot consume an edition. | Reading of the merchant privileges under hereditary rule. A successor receives notice of the outstanding private obligation with its original deadline. Both desks link to the accession ceremony. |
| 30. Distinction | Verified evidence outlives its author. The next reign must decide who benefits. | The licence raises revenue immediately, while settlement allocates a named resident’s actual money later. |

### Evidence and limits

The [scenario suite](../../Tests/SeatDynasticChecks.cs) runs with `--seat-dynastic`. Existing royal and legacy suites exercise original decisions. The controlled cases stage evidence, succession, balances and staff. They do not measure the natural frequency of these opportunities. [Publication](../../Core/SeatDynastic.cs) uses the population model’s recorded parent chain. It creates no additional relatives or discoveries. The original annals and auction terms retain their own progression thresholds, including their change at Age 8.

[Merchant contracts](../../Core/SeatDynasticTrade.cs) certify a national sales total alongside an active market. They cannot identify which customer generated a particular receipt. Standard auctions still use the existing abstract bidder. Material orders consume reachable stock immediately and do not create a building or schedule a carrier. The extra decisions use the ordinary daily allowance and remain subject to eligibility and delegation settings.
