# 005 and 006 · The limits of royal power

## 005 · Royal assent

The Lord Protector needs the Commons for a six-day appropriation. Reserving royal powers improves influence but costs trust and makes assent harder. Parliamentary guarantees ease taxation and make passage easier. The constitutional question is whether to surrender a power, negotiate terms or veto the bill.

### Winning supply

In Government → Decisions, open **Commons register**. The base score averages approval, trust and authority, rounded down. Each power removes five points and gives 3% influence. Each guarantee adds five and reduces tax discontent by 3%. The crown can hold up to three of each. Two more powers than guarantees cause an impasse regardless of the score. Earn **Settlement of powers** with three guarantees and exactly one power.

* Lay a bill for 3 gold with a named sponsor. Resolve it within four days. Assent costs 2 gold, gives 5 trust and adds 10% civic building for six days.
* Seek another household’s signature for two authority. It adds six points while its member remains available with at least 40 happiness. Losing authority can also affect the base score.
* Offer at most one binding condition. A tax ceiling adds ten points. Assent cuts the tax rate to 12% if higher. A later review above 12% while the agreement is active cuts off supply. The original rate does not automatically return.
* Alternatively, reserve 4 gold for two civilian households. This adds fourteen points. Following assent, use two separate decisions to deliver 2 gold to each recipient before expiry. Each payment adds four personal happiness and two Labour support. A missing or ineligible recipient can be replaced for two authority. The treasury pays only when the fund is established.
* Discharging either condition gives three authority and three trust at expiry. Veto instead spends a power to gain five authority at a cost of six trust and three happiness for the sponsor.

A missed vote, an unpaid balance at expiry or a breached tax ceiling costs four trust and five sponsor happiness. Call a confidence debate for five authority. Unspent money returns after a veto, defeat or change of charter. Paid grants stay with the recipients. Closing a charter with an unfinished ratified condition costs four trust.

The founding constitution selects the Lord Protector through Parliament every 15 days. A new sovereign must reintroduce a pending bill. This costs two authority, clears the second signature and extends the vote by one day, once per bill. The same procedure replaces a missing sponsor. Ratified commitments survive succession. The Commons score represents political support in aggregate. Only the named sponsor, second signature and fund recipients are individual participants.

Delegation seeks a balanced settlement, prefers affordable assent, considers a second signature when close, and avoids pledging a tax cut without an already low rate. It checks for enough treasury to fund both the household condition and assent. Paying outstanding grants takes priority. Ordinary repeat bills have a twelve-day interval unless confidence is weak.

## 006 · Decree book

The hereditary Sovereign can order construction or military training immediately. Each order costs 3 gold, gives the chosen activity 18% and adds three opposition. The supervisor loses three happiness. Each point of opposition reduces national happiness by one. **An obedient court** requires four issued orders and zero opposition. The register separately counts fulfilled orders, revocations and lapses.

Open **Orders and petitions** to see wages, the supervisor’s condition, the petition deadline and the status of the royal seal. The sovereign may assign one additional detail per decree. Each adds twelve fatigue to the supervisor and one opposition. The supervisor needs hunger below 20 and fatigue no higher than 70.

| Detail | Consequences |
| --- | --- |
| Dispatch the royal builders | Spend three timber near an accessible damaged structure. Restore structural health up to the building’s normal limit. |
| Run a field inspection | Spend one unreserved food on a halted eligible field soldier. Improve drill up to 20 and add ten fatigue. |
| Teach a civilian reserve | Spend one unreserved food. The civilian gains up to two experience and eight fatigue without enlisting. |

Paying wages once per order spends 4 gold and two food to restore four supervisor happiness and reduce opposition by two. Replacing an absent supervisor costs 1 gold and adds one opposition. A successor must apply a new seal for three authority before the original expiry. Confirmation cannot duplicate wages or details. Completion requires a supervisor, a valid seal and no open resistance.

### Opposition and recovery

At six opposition the workforce petitions. The court selects an available civilian outside the current leadership and supervision. A hearing transfers 3 gold to the petitioner, restores five happiness, improves Labour support by three, costs two authority and removes four opposition. If the petitioner leaves or no civilian can speak, the crown can still pay eligible wages, suspend a current order for two authority to halve opposition or concede six authority for amnesty.

A missed deadline costs five trust, five Labour support and five happiness for a present petitioner. Open resistance cancels decree bonuses and cuts influence by 8% until opposition falls below six. Changing the charter with a public petition or resistance unresolved costs four trust and three petitioner happiness. Opposition can outlive an expired order.

Delegation checks available cash, payroll, meals and the likely supervisor. It gives damaged structures or available soldiers priority and spaces orders apart. It prefers to pay for redress and wages, but can revoke an order or grant amnesty when short of funds. Once four orders have been issued, another needs a practical use and adequate reserves.

## Age consequences

| Age | Commons score needed | Decree days | Petition window in days | Maximum repair | Drill gain before cap |
| --- | --- | --- | --- | --- | --- |
| Early | 56 | 3 | 2 | 18 | 2 |
| Middle | 53 | 4 | 3 | 24 | 3 |
| Industrial or timeless | 50 | 5 | 4 | 30 | 4 |
| Modern | 47 | 6 | 5 | 36 | 5 |
| Late and future | 44 | 7 | 6 | 42 | 6 |

## Thirty-point review

| Requirements | Royal assent | Decree book |
| --- | --- | --- |
| 1–4 | Constitutional consent, powers, guarantees, bill deadlines, signatures, conditional accounts and the previous decision. | Personal rule, orders, named supervisors, outstanding details, resistance, seal and expiry. |
| 5–9 | Table, bargain, assent, veto, pay, reassign and review confidence. | Issue, repair, inspect, teach, pay, suspend and grant relief. |
| 10–15 | Impasse and defeated supply, confidence recovery, Settlement of powers, tax rates, real payments and sponsor consequences. | Personal opposition, remonstrance and amnesty, An obedient court, real supplies, repairs, fatigue and military drill. |
| 16–20 | Five Commons thresholds above. | Five durations, deadlines and outcomes above. |
| 21–24 | Delegation, the register, decision tooltips, supply minutes and personal honours. | Delegation, the petition register, tooltips, order outcomes and supervisor honours. |
| 25–26 | Earlier bills without a filing term remain eligible. Unfunded, inconsistent or duplicate grants fail validation. | Earlier opposition receives a fresh petition window. Existing orders without an issuing term remain valid. Impossible details fail validation. |
| 27 | Civil List, Royal Assent, Peer Review, Free Subjects, Supply Votes, Petitions to the Crown, Civil Engineers’ Warrant, Commons Escort. | Royal Command Labour, Secret Chancery, State Arsenals, Edict of Plenty, Palace Watchtowers, Personal Treasury, Compulsory Academies, Royal Amnesty. |
| 28–29 | Lord Protector, parliamentary term and reintroduction of the bill. | Sovereign, hereditary handover and personal confirmation of an inherited command. |
| 30 | A conditional legislative majority creates a binding national obligation. | Direct orders take effect first and can provoke a later refusal. |

## Verification scope

`--seat-prerogative` exercises the five Age bands, tax obligations, partial and returned grants, sponsor handover, real repair costs, paid work, drill caps, missed petitions, inherited orders, older accounts, invalid records, delegated decisions and paired save continuations. `--seat-royal` retains the original unconditional assent and suspension paths. The scenarios control starting health, households, wealth and approval. They establish the individual consequences under those conditions without measuring political balance across whole campaigns.

Both courts use a bounded citizen sample. Repair selection examines at most 32 buildings per board, including a rotating sample, so another damaged site may only appear on a later day. Existing institutional logs and the national accounts retain recent decisions and cumulative totals.
