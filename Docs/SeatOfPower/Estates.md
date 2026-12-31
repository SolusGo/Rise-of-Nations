# Estate registers and territorial service • 122–135

[Feudal Empire](Feudal.md) uses territorial grants and military musters. A conquered district, a missed levy or a new emperor can change which obligations survive. A Mountain Hold can lose a duty when two households join even if its territory and leadership stay the same.

The five figures in each Age rule apply from Ages 1, 5, 9, 11 and 14. Timeless uses the third figure. Run `--seat-hold` and `--seat-feudal` for service conditions, staged shortages, interruptions, expiry and recovery.

## Reading the records

The heading gives the institutional mechanic, default office, succession method and accession ceremony. A custom founding rule can change the ceremony. The quoted line belongs to that office. Select **Government → Unique mechanic → Inspect** to see the current commitments and the record signed at accession. Check prices, targets and consequences before acting. **National history** shows the acting term, charge and immediate changes. On [older saves](Compatibility.md), an unknown entry record stays blank.

These [section 8](Directive.md) reviews describe the choices, risks, recovery, Age changes and evidence for each design. Computer and delegated governments use the same eligible actions. They rank the live offers, skip restricted or unaffordable choices and can spend a day without an order. [The paired checks](Testing.md#0170-campaign-results) compare identical advice applied directly and through delegation for eight days in a separate funded world, with reloads. A match establishes consistent execution. Strategy and balance still need independent review.

[The annual survey](CampaignSurvey.csv) covers six ordinary starts per government, including Timeless, with four save comparisons per country. A missed payday means at least one worker went unpaid. A later clear day can precede another crisis. [Full acceptance](Acceptance.md) remains open.

## 122 Mountain Hold

**Household duty wheel**  ·  Keeper of the Hold  ·  clan rotation  ·  *Lighting of the three hearths*

> I will hear the supply families, the miners and the guard before opening the reserve.

One family keeps the granary, a second supplies ore and stone, and a third answers for the capital watch. Assign separate households before asking for service. Keep a paid soldier near the capital. Choose which duty gets first claim on scarce reserves and swear a relief speaker before a vacancy.

After a successful mining shift, commit three local stone to the winter vault. Subsidise the reserve to ease strain. Food must reach one unit and the combined stone and iron output must also reach one. Each review checks the work done that day. You can commission 4, 5, 6, 7 or 8 units of reserve at a time. The watch radius grows from 16 to 28 tiles in steps of three.

**Inspect fortress households** to check provisions, mines, guard, relief, reserve and strain. The objective is **Three hearths, one hold**.

* Exclusive traits include Stone Terraces, Deep Vaults, Tunnel Gangs, Pass Wardens, Household Bins, Ore Duty, Gate Families and Furnace Rotation.
* 6 of 6 starts acted, with 23 decisions and 4 missed paydays. No crisis was observed. The paired test matched 2 decisions over eight days.

### What happens at dawn

The [duty wheel](../../Core/SeatHold.cs) settles the family roster before asking for output. If a speaker becomes ineligible, the relief speaker takes the first vacancy in Provisions, Mines, Guard order. If two households merge, the earlier duty keeps its speaker. A relief speaker from a serving household stands down. Any further vacancy costs up to two strain. A new appointment is a separate decision. A new term preserves the previous ruler’s record of the three speakers and the relief oath.

**Swear a relief household** transfers the actual posted price to the speaker. The base price is two gold. Cancelling the appointment gives no refund. **First claim** determines the order for compensating missed duties, independently of the order for filling vacancies. With Guard first and just one reserve remaining, a failed watch gets it before Provisions or Mines. A compensated duty earns no service credit. An unpaid duty adds one strain and costs the speaker two happiness.

The three successes grant 8% to food, quarrying and fortification respectively while strain stays below six. A fully successful day lowers strain by two. At six the households refuse service bonuses and national happiness falls by three. A subsidy normally costs five gold, lowers strain by three and fills the reserve up to ten. Relieving a speaker lowers strain by two and removes that duty’s results. Four complete days and strain below four earn the distinction. The separate charter victory also needs more service and actual deposits.

### Decisions and checks

Routine delegation gives preference to a duty already supported by output or a paid guard. It can fund compensation at three strain, relieve an unsupported duty during refusal and pay a free household to stand by once all three posts are filled and strain is low. If only one reserve remains, a struggling household below 40 happiness can receive first claim. You can keep a decision under [personal control](Tasks.md).

[The focused checks](../../Tests/SeatHoldChecks.cs) cover household mergers, two vacancies on one oath, three invalid records, fractional output, unpaid soldiers, reserve ordering and the upper-left alert. [The victory trial](../../Tests/SeatCharterVictoryChecks.cs) assigns all three speakers and draws real stone from stock. In the six annual starts, 17108 and 17100 missed paydays. No start earned an honour in its first year. The controlled recovery and victory runs do not establish a natural completion rate.

## 123 Feudal Kingdom

**Indenture of service**  ·  High King  ·  hereditary  ·  *Reading of the indenture*

> The heir may inherit a promise. The household shall keep the days it already served.

Negotiate service contracts between sovereign and hereditary lords. Bind a lord by hereditary indenture and budget three days of military or civil service. Armed service aids training. Civil service aids building. Fulfil it through the lord’s work or national food or timber output.

In the last three days, commute unfinished military service to works. Keep earned days and gain time at a cost of two legitimacy. Three days of service fulfil the term. An armoured retinue is optional once an arms obligation is commuted to civil work. Complete three days of service in a window of 4, 5, 6, 7 or 8 days.

**Inspect service lines** to check lord, days left, served, breaches, inheritances and fulfilled. The objective is **Service across generations**.

* Exclusive traits include Service Indentures, Heritable Fees, Royal Arbitrators, Limited Host Duty, Lord's Equestrians, Tenure by Repair, Estate Armourers and Knight Service Registers.
* 6 of 6 starts acted, with 25 decisions and 8 missed paydays. No crisis was observed. The paired test matched 3 decisions over eight days.

## 124 Marcher Lordship

**Frontier commission**  ·  Marchlord  ·  hereditary  ·  *Presentation of the frontier census*

> When the settlement grows I shall call the residents to review our powers.

Grant frontier commanders exceptional authority over border settlement. Survey the frontier and commission a commander before delegating settlement or defence. Settlement grants 12% faster housebuilding and one overreach daily. Defensive command adds two overreach for 15% fortification.

After the settlement grows, return powers at a hearing. Limiting the commander outright clears seven overreach. Hold a public hearing after real growth. Relinquish exceptional authority to earn the frontier’s trust. Surveys cover 6, 7, 8, 9 or 10 days of frontier authority.

**Inspect frontier commissions** to check commander, settlement, peak residents, overreach, survey days and hearings. The objective is **Beyond the frontier**.

* Exclusive traits include March Survey Parties, Palatine Rights, Border Garrison Plots, Marcher Fair, Palisade Allotments, Forward Grain Wagons, Outrider Courts and Outpost Armouries.
* 6 of 6 starts acted, with 20 decisions and 5 missed paydays. No crisis was observed. The paired test matched 3 decisions over eight days.

## 125 Knightly Fiefdom

**Knight’s service inspection**  ·  Knight Commander  ·  hereditary  ·  *Inspection of the fief’s arms*

> Let the page witness the inspection before inheriting its burden.

Assign land in exchange for equipped military service. Endow a squire who can actually serve. Check the fief holder’s equipment before recording attendance. A field allowance costs three wood and covers equipment temporarily. The holder still needs to serve in arms.

Name an equipped soldier as successor. A successful inspection clears four lapses if the current holder can resume duty. An allowance can replace equipment for a limited time. A knight must still be on paid military service. An allowance lasts 6, 7, 8, 9 or 10 days.

**Inspect knightly service** to check knight, page, fief, equipment days, lapses and inspections. The objective is **A knight in good standing**.

* Exclusive traits include Squire Endowments, Armour Rents, Stable Acreage, Equipment Muster, Shield Tenant Privileges, Fallow Campaign Season, Forge Apprentices and Banner Tenure.
* 6 of 6 starts acted, with 34 decisions and 13 missed paydays. No crisis was observed. The paired test matched 3 decisions over eight days.

## 126 Manor Confederation

**Manorial labour fair**  ·  Lord of Manors  ·  clan rotation  ·  *Opening of the labour fair*

> No steward shall demand another rotation before the households can hear its terms.

Develop manor estates through negotiated labour obligations. Hold a labour fair and agree a daily share rate with the steward. Aim to finish each six-share rotation. Higher daily duties speed the harvest but invite refusal. Suspending duties forfeits the unfinished shares.

After a harvest, concede gleaning. A real meal lets the household return to light duties and reduces refusal by three. Review refusals before raising the labour share. A steward and sufficient productive workers must remain available. A labour fair recognises a working household for 5, 6, 7, 8 or 9 days.

**Inspect manor rotations** to check steward, fair days, daily shares, rotation, refusals and harvests. The objective is **Terms both sides can keep**.

* Exclusive traits include Hiring Fair Courts, Common Oven Days, Miller's Share, Tenant Improvement Rights, Agreed Cart Days, Hearth Repair Dues, Pasture Commons and Independent Bailiffs.
* 6 of 6 starts acted, with 32 decisions and 2 missed paydays. No crisis was observed. The paired test matched 2 decisions over eight days.

## 127 Merchant Fiefdom

**Merchant infrastructure concession**  ·  Merchant Lord  ·  patricians  ·  *Sealing of the public works bond*

> I shall release the deposit only after the district’s works are counted.

Lease regional trading rights in exchange for public infrastructure. Tender a corridor when the district can finish two new works. Lease a single work for a smaller trade gain. The merchant’s personal bond is at risk until completion. One extension buys two days and costs two legitimacy.

If just one work is ready, accept a shorter corridor to salvage the concession at reduced trade terms. Pay attention to the baseline. A bond is at risk until additional public infrastructure is complete. Allow 6, 7, 8, 9 or 10 days plus one per promised work before the lease expires.

**Inspect concession bonds** to check lessee, settlement, lease days, deposit, initial works and works delivered. The objective is **The merchant’s causeway**.

* Exclusive traits include Concession Bonds, Toll Bridge Charter, Market Well Clause, Pier Maintenance Lease, Warehouse Franchise, Open Bidding Season, Roadside Tenant Stalls and Lease Renewal Survey.
* 6 of 6 starts acted, with 23 decisions and 2 missed paydays. 4 starts had a crisis and 3 later had a clear day. The paired test matched 0 decisions over eight days.

## 128 Ecclesiastical Principality

**Chapter and commons**  ·  Prince-Bishop  ·  synod  ·  *Joint oath of prior and reeve*

> Both the chapter and the town shall have a voice when the benefice changes hands.

Administer religious estates and secular settlements through competing councils. Appoint a prior and reeve. Choose chapter stewardship for recovery or secular administration for housing. Each single council gives a 14% bonus to its field. A joint benefice gives 6% to each and shares power.

Seat the excluded council for the rest of a contested term. Mediate at a synod if both sides object. Check both delegates before promising another allocation. A settlement can benefit one council while alienating the other. Mediation can clear 4, 5, 6, 7 or 8 objections per side.

**Inspect benefice terms** to check prior, reeve, chapter objections, town objections, term days and benefices. The objective is **A shared benefice**.

* Exclusive traits include Mixed Synod, Parish Commons, Cathedral Precinct, Secular Market Rights, Estate Infirmaries, Disputed Rent Tribunal, Chapter Guest House and Joint Seal.
* 6 of 6 starts acted, with 79 decisions and 9 missed paydays. 3 starts had a crisis and 1 later had a clear day. The paired test matched 5 decisions over eight days.

## 129 Castle League

**Castellans’ beacon chain**  ·  Castellan  ·  clan rotation  ·  *Lighting of the watch beacons*

> We shall keep a signal keeper in every fortress before sounding the alarm.

Maintain a network of autonomous castle commanders. Appoint castellans to nearby forts. Keep each post at 60% health or better to carry a signal. Relay beacons add 32 tiles of reach for eight days. The shorter survey costs trust and leaves existing disruption in place.

Spend two nearby timber to drill a live chain. Keep both commanders at their posts throughout the exchange. A tower below sixty percent health cannot link the chain. Inspect its commander before extending signal range. Unassisted beacons reach 32, 40, 48, 56 or 64 tiles.

**Inspect beacon posts** to check first post, second post, third post, links, dark days and drill days. The objective is **Fire on three towers**.

* Exclusive traits include Castle Beacons, Independent Armouries, Shared Mason Trains, Visiting Officer Billets, Outer Bailey Fair, Castle Relief Route, Castellans' Moot and Common Cisterns.
* 6 of 6 starts acted, with 36 decisions and 8 missed paydays. No crisis was observed. The paired test matched 2 decisions over eight days.

## 130 Baronial Republic

**Territorial seals**  ·  First Baron  ·  patricians  ·  *Assembly of territorial seals*

> Let every baron see which privilege was exchanged for a seal.

Negotiate charters with powerful territorial barons. Convene the three wealthiest eligible representatives. Seek two seals before delay builds defiance. A tax ceiling is easier to pass at 16% tax or less. Guaranteed votes grant privileges that each cost 1% influence.

Buy back a privilege only after three additional days of compliance and unanimous support. An annulment still leaves privileges in place. Ratify with a fresh majority. Keep the agreed wage or tax terms after the vote to prevent defiance. An unresolved moot starts adding defiance after 4, 5, 6, 7 or 8 days. The last day to avoid it appears under Petitions.

**Inspect baronial charters** to check first baron, second baron, third baron, defiance, privileges and ratifications. The objective is **The three seals**.

* Exclusive traits include Moot Hosts, Chartered Town Seats, Consent to Levies, Seal of the Estates, Baronial Game Rights, Commons Arbitration, Ward Contributions and Charter Copies.
* 6 of 6 starts acted, with 22 decisions and 4 missed paydays. No crisis was observed. The paired test matched 2 decisions over eight days.

## 131 Tribute Empire

**Tributary settlements**  ·  Tribute Emperor  ·  hereditary  ·  *Delivery of the tributary accounts*

> The collectors will show what reached us and what the district was forgiven.

Extract negotiated tribute while managing tributary independence. Choose a light timber assessment when district loyalty is fragile. Collections fall every third day. Higher tribute adds separatist pressure. A tributary embassy eases current unrest and reduces pressure on later deliveries.

Remit one assessment to restore four loyalty. Recognise district autonomy to end collection and clear separatism. Collection requires actual timber. An exemption can protect relations while supplies recover. Each embassy offsets pressure on deliveries for 6, 7, 8, 9 or 10 days.

**Inspect tribute receipts** to check district, timber rate, separatism, deliveries, embassy days and waivers. The objective is **Tribute without revolt**.

* Exclusive traits include Tribute Embassy, Fixed Grain Share, Tributary Autonomy, Port Tribute Fleet, Gift of Stone, Remission Envoys, Host Court Residences and Tribute Escorts.
* 6 of 6 starts acted, with 12 decisions and 1 missed payday. No crisis was observed. The paired test matched 1 decision over eight days.

## 132 Landed Aristocracy

**Landed mortgage bank**  ·  Lord of Estates  ·  patricians  ·  *Return of the mortgaged deeds*

> Let the house see its balance before any parcel passes to the heir.

Consolidate agricultural estates through mortgages and inheritance. Finance a starter estate for a landholder with savings. Support rent payments with steady food production. Consolidating an agricultural holding adds a parcel and four gold of debt. Refinancing eases misses but keeps the principal.

Use early repayment only if two personal gold will remain. A planting holiday pauses rent at a cost of two legitimacy. A holiday postpones the next payment. Monitor the owner’s wealth and the outstanding balance before adding land. A planting holiday postpones collection by 3, 4, 5, 6 or 7 days.

**Inspect mortgaged holdings** to check owner, parcels, loan, missed payments, holiday days and redemptions. The objective is **A freehold at last**.

* Exclusive traits include Estate Mortgage Office, Consolidated Fields, Inheritance Trusts, Land Redemption Fund, Tenant Cottages, Rent in Produce, Boundary Hedges and Estate Tutors.
* 6 of 6 starts acted, with 25 decisions and 4 missed paydays. No crisis was observed. The paired test matched 3 decisions over eight days.

## 133 Frontier Principality

**Letters of settlement**  ·  Frontier Prince  ·  hereditary  ·  *Witnessing of the first homestead*

> I shall recognise the settler who lives on the land and welcomes the next household.

Reward successful settlers with local titles and development rights. Nominate a resident who can stay in the settlement for two days. Check for employment or at least five residents. Letters patent improve housebuilding by 12% while the settler remains. Subsidising the homestead also pays the settler.

Once the settlement grows, register the nominee’s occupied local home to extend the patent by three days. Keep the nominee in the district. A settlement patent depends on sustained residence and real population growth. A patent runs for 6, 7, 8, 9 or 10 days.

**Inspect settlement patents** to check nominee, district, residence, absent days, patent days and settlers. The objective is **A flourishing frontier**.

* Exclusive traits include Settler Patents, Titles by Cultivation, Pathfinder Estates, Frontier Court Days, Inherited Outposts, First Market Exemption, Surveyors' Cabins and Development Pledges.
* 6 of 6 starts acted, with 18 decisions and 6 missed paydays. No crisis was observed. The paired test matched 2 decisions over eight days.

## 134 Imperial Marches

**Council of margraves**  ·  Margrave  ·  hereditary  ·  *Exchange of the frontier standards*

> I will hear each district’s report before sending the convoy.

Coordinate semi-independent military provinces against common threats. Fund convoy shares and station separate soldiers near the provincial centres before calling a joint command. Joint exercises improve training. Common defence improves fortifications but failed coordination adds three discord.

For a guarded outpost, reserve two timber and one stone nearby for a depot. Restore separate commands to clear eight discord. Each district needs a separate force. Move available soldiers before the next convoy runs short. Each convoy adds up to 6, 7, 8, 9 or 10 shares within a twelve-share limit.

**Inspect march supplies** to check defended, convoy shares, discord, posts, joint reviews and campaigns. The objective is **Shoulder to shoulder**.

* Exclusive traits include Provincial Convoys, Shared Frontier Maps, Border Ironworks, Relief in Depth, Mutual Alarm Posts, Independent War Chests, Frontier Command School and Engineers on Loan.
* 6 of 6 starts acted, with 51 decisions and 4 missed paydays. No crisis was observed. The paired test matched 4 decisions over eight days.

## 135 Vassal Confederation

**Emergency diet**  ·  First Vassal  ·  clan rotation  ·  *Surrender of the temporary seal*

> When the need has passed the high lord shall return the seal to this diet.

Elect a temporary high lord during collective emergencies. During an emergency, call the diet to build majority support. Elect a relief steward for food and recovery. A wartime high lord gives six days of training and fortification bonuses. Trade falls by 6% and rivalry grows faster.

Check the steward’s last day for a limited extension. Return powers promptly once the emergency passes to earn recognition. Return power voluntarily once ordinary conditions resume. Waiting for the end of the term forfeits that opportunity. An emergency diet canvasses up to 2, 3, 4, 5 or 6 points.

**Inspect emergency powers** to check high lord, term days, rivalry, canvass days, service and releases. The objective is **Power returned freely**.

* Exclusive traits include Emergency Diet, Rotating Camp Seats, Common Defence Oath, Limited High Office, Separate Provision Trains, Siege Contributions, Crisis Hostels and Restored Local Charters.
* 6 of 6 starts acted, with 13 decisions and 12 missed paydays. No crisis was observed. The paired test matched 1 decision over eight days.
