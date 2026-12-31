# 003 · Grand Duchy

## The ducal union

A Grand Duchess must decide whether a new household joins on its own terms today or waits for a stronger title through inheritance. Each patent identifies a local district, a steward, a charter and any outstanding work or customs exemption. More than one estate may exist within a district. The title governs local economic rights. Borders and the identity of the occupying power stay with the ordinary settlement and peace systems.

### Building the union

The **ducal patents** register in Government → Decisions shows who holds each title. The court offers the least loyal free district first. A survey can direct the next accession to another offered district. The court favours willing adults with fewer existing titles. A steward needs 35 happiness, 30 health, hunger below 20 and availability for local service.

| Decision | Cost and consequence |
| --- | --- |
| Arrange inheritance | Pay 9 gold. The steward files for a unified estate with no tax privilege. Inherited Orchards reduces the fee. |
| Countersign the entail | Pay 2 gold for a second household's seal. The witness can present a missing steward’s claim and protect the filing through a change of sovereign. |
| Recognise local privileges | Pay 1 gold. A new estate joins immediately. Gain 4 district loyalty and incur 4% tax discontent until this privilege ends. |
| Arbitrate or release | A disputed inheritance can enter under a charter for 3 gold. Waiver instead costs 4 authority. With no dispute, waiver returns one autonomous estate. |
| Buy back a charter | Pay 13 gold to cancel a privilege. Letters of Privilege reduces this fee. |
| Offer and complete district works | Supply wood near the district within three days to end its tax concession. Gain 6 district loyalty and 4 steward happiness. The work is recorded as a local agreement. It does not create a separate map building. |
| Collect customs | A unified estate can transfer 2 gold from a steward with at least 5 gold. Lose 3 steward happiness and 2 district loyalty. An eight-day exemption follows that title. |

Each working estate adds 2.5% hauling. The union can contain eight estates and four charters. More than two charters provoke opposition to taxation. Four or more active, unified estates with no dispute earn **United lands**.

### Broken titles

An unwitnessed change of ruler, an absent steward without a valid witness, or loss of local control can defeat a pending claim. Negotiate arbitration or abandon the filing. A late timber delivery leaves the concession in place, costs 4 trust and can cost the district 6 loyalty and the steward 4 happiness. Withdrawal before expiry costs 4 authority.

If a settled steward leaves office, becomes sovereign or loses access to the district, hauling from that estate stops. A willing direct child in the court’s available roster can inherit it, adding 6 loyalty and 4 happiness. A caretaker costs 2 gold and 3 local loyalty. A returning steward can restore service automatically. Relinquishing a suspended title costs 5 authority and closes any attached agreement. It cannot change national borders.

### Age and delegation

| Age | Probate in days | Local concession | Wood |
| --- | --- | --- | --- |
| Early | 7 | Ford | 7 |
| Middle | 6 | Causeway | 6 |
| Industrial or timeless | 5 | Freight bridge | 5 |
| Modern | 4 | Bypass | 4 |
| Late and future | 3 | Transit viaduct | 3 |

Delegation favours settlement of outstanding contracts, direct heirs and successful arbitration. It offers timber where locally affordable, files claims with witnesses and stops seeking accessions at four estates. Customs are a fallback below reserve when the steward and district can absorb the loss. Eligibility uses a bounded selection of citizens including census speakers. A distant adult child may only appear when the court hears that household.

### Thirty-point review

| Items | Implementation |
| --- | --- |
| 1–4 | Ducal union, consolidation by local agreement, registered owners and districts, probate and work commitments, customs dates and suspended offices. |
| 5–9 | Choose probate or negotiated privileges. Protect the filing, direct the district, withdraw rights or deliver local timber. Titles and franchises use separate limits. |
| 10–15 | Tax concessions, disputed inheritance, delayed works, succession, replacement, release, United lands, real timber and holder wealth, happiness and district loyalty. |
| 16–20 | Five probate windows and material quotes above. The contracted amount survives later Age changes. |
| 21–24 | Delegated choices, the patents register, action tooltips, blockers, the decision history and personal honours for stewards and successors. |
| 25–26 | Existing aggregate holdings retain their original concessions until surveyed. An older probate without a named witness or district remains valid. Eight slots bound the register. |
| 27–29 | Ducal Stables, Manor House, Crown Orchards, Court Festivals, Duchy Surveys, Inherited Orchards, River Duchies and Letters of Privilege. The hereditary Grand Duchess takes office at the Reading of the ducal patents. |
| 30 | A change of steward or ruler affects a specific title, while taxation, succession and local rights can each be resolved separately. |

`--seat-royal` runs `CheckDucalPatents` after the shared opening and recovery scenarios. It covers timed work at five Age stages, local spending, matched customs, an inherited claim with a missing steward, direct descent, a sovereign handover, occupied territory, automated unification, pooled historic titles, malformed state and restored continuations. The checks control the household and inventory fixtures.
