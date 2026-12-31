# The Seat of Power • implementation map

## Changes in 0.17.20

[The last six career routes](Playing.md#finishing-the-six-field-campaigns) use the campaign's own residents, available beds, published battles, contacts and treasury. The General's adviser now spends the oldest eligible engagement first. The Rival can invest in families during a contest. The Survivor can fund a public accounting or a volunteer shift during an active recovery. The existing decisions and accounts carry their costs across reloads. The field runs start with normal founding resources. Initial conditions vary by objective.

## Systems added in 0.17.19

[Personal career orders](Playing.md#personal-career-orders) connect eight personal goals to ordinary player commands. [SeatCareerGuidance.cs](../../Core/SeatCareerGuidance.cs) checks the current ruler and term, recomputes the proposal at confirmation, then invokes the corresponding appointment, research, vote, assignment or construction command. Only the daily review or recorded achievement can award victory. A proposal carries no saved authority.

Gathering at the active test site or harvesting a linked garden records one qualifying load per daily review. Starting a different commission clears prior evidence. The Judge and Gamer prioritise missing rulings or medals. The Diplomat excludes pending invitations. Paid memoir readings draw on distinct completed chapters.

In local economies with food enabled, a computer town starting past Age 6 can bring forward its first market and request builders and traders during the founding year. It needs 5–23 residents, a working food site, at least six days of food, 99% meal coverage and insufficient recent market income. A second check can reserve a woodcutter when housing is almost full and stocks cover fewer than two new homes. It requires at least seven days of food and three paydays in reserve. Paused administration, loss of the capital, urgent food needs and player control take precedence.

Use [the full directive](Directive.md) for the numbered roster and acceptance criteria. [Coverage.csv](Coverage.csv) records first-action exercises for all 765 institutions. The second review covers 001–765. A working opening and a successful focused scenario establish different things. Neither alone certifies full campaign balance or every requirement in section 8.

## Systems added in 0.17.8

* [Treasury and delegation](FiscalAI.md) connect payroll forecasts to optional protected reserves, resident subscriptions, repayment and food relief.
* The [Restaurant](Restaurant.md) menu evaluates ingredient freshness and predicts the effect of service. Delegation handles training and branch recovery.
* The [business account audit](../../Tests/Measure-SeatEarlyTrade.ps1) compares payroll, outside earnings, meal gaps, debt and milestones by country.

## Systems added in 0.17.7

* [Public programmes](Programmes.md) give each of the 35 categories three legislative priorities and a daily goal. The player can also sponsor a personal motion for any of 100 ordinary laws.
* Teams of two signatures and registered trait synergies support funded challenges. The result enters national history. Law reviews also enter the interest groups’ records.
* The embassy now supports a bilateral charter exchange tied to a research pact or defensive alliance. The nations keep separate performance records. The exchange can outlive a leadership change.
* [Targeted campaigns](Testing.md#0177-campaign-results) cover daily fiscal reviews for businesses, restaurant staffing and automatic spending across the categories.

## Systems added in 0.17.6

* [Business payroll](FiscalAI.md#business-payroll-in-0176) allows an early computer government to tax a larger share of wages temporarily. The treasury shows both rates.
* [193 Clothing Store](ClothingStore.md#mend-work-clothes) can collect service fees between collections. The same customers must wait before buying a garment.
* [194 Merchant Republic](MerchantRepublic.md#a-market-day-at-the-town-hall) can earn early endorsements with privately financed hall stands. Two real customers must pay the same sponsor.
* [445 Dairy Cooperative](Playing.md) can book a collection from fitted stalls. Milk gets priority in the carrier’s preview and actual load. The named store must receive three portions before collection.

## Systems added in 0.17.5

* [Foreign offices](ForeignOffice.md) recognise royal spouses and time-limited protection for a displaced ruler. Recognition and evacuation are separate decisions.
* [Software Cooperative](SoftwareCooperative.md) uses two local contributors when a cash budget runs short. [Multinational Corporation](MultinationalCorporation.md) compares both branches before assigning export lots and records each branch’s distributions.
* In Ages 1–6 a delegated country can reassign one spare automatic food worker to accessible timber or stone as payroll stocks fall. The decision checks protected crews, eight days of food, meal coverage, standing orders and travel. A labour assignment generates no immediate income.

## Systems added in 0.17.3

* [Clothing Store](ClothingStore.md) tracks local textiles, weaving, five-day household demand, clearance prices, advance production, launch losses and matching sales. [Merchant Republic](MerchantRepublic.md) adds two paid deliveries at one market, private investment, customer identity and partial settlement. Both offices have [individual checks](TradeChecks.md) and [deadline reminders](Alerts.md).
* [Architects’ Guild](Architects.md) payroll experiments led to a Timeless staffing change. Early settlement growth also accounts for food when all residents are housed. See [the campaign results](Testing.md#0173-campaign-results) for the six-seed comparison and limits.

## Systems added in 0.17.2

* [Car Brand](CarBrand.md) can commission a two-shift market circuit. The trial checks the same staffed marketplace at consecutive dawns and preserves inventory on failure. A refit offers a way out of an unsupplied metal design. The AI weighs available materials, prior proof, cash, payroll and customer mix before upgrading. The register and a [deadline reminder](Alerts.md) cover open contracts.
* [Construction](Architects.md#when-a-house-stops) can restart a vacant local woodcutting post when a home lacks its last load. The daily AI review uses the existing workforce and assignment counts.
* The [Dairy Cooperative](Playing.md#dairy-cooperative) can install milking stalls after domestication, even while the first animal is still on its way. Automatic staffing gives the fitted pen priority for a first worker when food and pay are secure. Herd care and storage capacity still limit output. A stocked pantry is still required for processing.
* A Timeless AI country with unpaid workers can reopen a market shift using a spare food worker. A daily review requires a seven-day food buffer and 99% meal coverage. It leaves at least two workers and all minimum staff on the original site. A transfer generates no free income. The merchant must reach work and sell in the ordinary economy.
* Warrior Monarchy can prepare an attendant at a staffed garrison in peacetime. Authoritarian Federation can offer limited autonomy before an outlying town reaches 55 loyalty. Stock Exchange considers one rising share when a solvent buyer exists. Venture Capital State can back a working inventor from timber reserves.

## Systems added in 0.17.1

[Architects' Guild](Architects.md) follows new construction in a district, records actual delivery IDs and checks eligibility at review. An emergency housing amendment keeps the original term. An older agreement can complete under its saved rules. The delegate considers active work when choosing a district and checks its remaining commitments before moving.

The [remaining office registers](OfficeIndex.md) pair current office records with historical obligations for 191–765. A holder in office at the time of an upgrade keeps the words actually signed. New terms include the government's own installation, oath and office record. The designer, political panel and honours display share 765 seals and medal designs. See [dated alerts](Alerts.md) for the closing rules.

## Systems added in 0.17.0

[Estates](Estates.md), [religious institutions](SynodRegisters.md) and [military governments](ServiceRegisters.md) cover 122–190. These governments and [Feudal Empire](Feudal.md) have live registers, separate historical snapshots, accessions and individual emblems. Mountain Hold now checks three distinct working households each morning, including mergers, paid relief, priority for scarce reserves and a separate record of unpaid work. The baronial moot and family chronicle use different Age schedules. Military Industrial State accumulates fractional output before checking a whole shipment.

The [decision queue](Tasks.md) supports manual control of individual choices and limited repeat approvals. [CampaignSurvey.csv](CampaignSurvey.csv) aggregates six annual starts per government. See the [test report](Testing.md#0170-campaign-results) for sampling and limits.

## Systems added in 0.16.9

Start with [056 Imperial Bureaucracy](Ministries.md#056-imperial-bureaucracy). The same official cannot collect evidence on two appeals concurrently. Routine throughput, the admission of new cases, open appeals and a clear docket for the award are tracked separately. [057–080](Ministries.md) have decisions for withdrawing or revising specific commitments. [081–120](Commons.md) expose worker contracts, productive targets, household exchanges and other inherited business.

An office records a fixed snapshot on accession. Its live register can change each day. The decision receipt belongs to the authorising term, even for an action that changes the constitution. The national history uses the existing bounded log. The calendar distinguishes a hearing open through its last day from an automatic collection at dawn. The latter reminder ends the day before collection. A spent order can remain visible under Orders.

## Systems added in 0.16.8

[Thirty-eight institutions](Districts.md) have additional decisions, individual registers and commitments preserved at the transfer of office. See [regional crowns, 018–025](ProvincialCrowns.md), [assemblies, 026–040](Assemblies.md) and [citizen panels and local government, 041–055](Communities.md).

* A regional pledge can become a recruit in a staffed barracks. Restoration can change an applicant’s actual house. A paper requires completed research. Reception guests have to be present.
* Town assemblies can meet outside the capital. A tax compact can follow the last wage tax receipts. A joint crew builds only its chosen road. A minister can put their position behind a vote.
* A worker can finish the incumbent delegate’s term. A crew’s medical expenses compete with its prize payments. Remote elections need working, paid links.
* New handovers record the census, laws and coalition across the roster. A term that began in an earlier preview can lack this information.

See [AI finances](FiscalAI.md), [the survey](CampaignAudit.csv) and [reproduction instructions](Testing.md).

## Systems added in 0.16.7

The crown reviews below use the same decisions as the player and delegated governments. Each guide maps the thirty requirements in [section 8](Directive.md), including earlier saves, named actors, trade-offs and limits. **How to play** is available from the government browser and the live decision board. **Compare decisions** compares the displayed entries on the current page. It does not place orders or project later income.

| Court | Added consequences | Focused command |
| --- | --- | --- |
| [004 · Patrician Oligarchy](Patrician.md) | Rivals, personal deposits, local contracts and succession | `--seat-patrician` |
| [005–006 · Constitutional and Absolute Monarchy](Prerogatives.md) | Supply amendments, household grants, orders and opposition | `--seat-prerogative` |
| [007–008 · Dual Monarchy and Regency Kingdom](Regency.md) | Paired budgets, delegates, real regency and an heir's accession | `--seat-regency` |
| [009–010 · Imperial Dynasty and Merchant Crown](Dynastic.md) | Inherited editions, bonded orders and restitution | `--seat-dynastic` |
| [011 · Warrior Monarchy](Standard.md) | Personal victories, losses, hearings and treatment | `--seat-standard` |
| [012–013 · Maritime Kingdom and Sacred Kingship](Votive.md) | Island patents, patrols, ceremony hosts and inherited vows | `--seat-votive` |
| [014–015 · Matrilineal Kingdom and Rotating Crown](House.md) | Household settlements, marriage, competing lines and conditional rotations | `--seat-house` |
| [016–017 · Palace Aristocracy and Enlightened Despotism](Palace.md) | Cabinet contests and supervised district trials | `--seat-palace` |

Use `--seat-court-campaigns` for joint trials with ordinary starting resources. The scenarios run with daily decisions, wage payments, food, local or national inventories and regular in-memory reloads.

## Systems added in 0.16.6

* [Early trade and payroll](Payroll.md) connects the treasury, local storage, outside sales and four discoveries. [Computer budgets](FiscalAI.md) protect the last net payday and prioritise work, teaching and the first market.
* [Elective Kingdom](Elective.md) separates the current ruler's ratification from the next election. [Grand Duchy](Duchy.md) links a title to a district, an officeholder, customs and construction promises.
* [Institution architecture](InstitutionArt.md) shows converted workplaces on the map. The same model can be inspected before approving a project.

The [travel](TravelComparison.md), [civic](CivicComparison.md) and [community](CommunityComparison.md) reviews cover the 62 pairs with similar opening labels. A shared destination, action name or citizen can produce a match. The guides in **Browse & compare** and **Decisions** cover the 34 affected governments. A different tooltip alone is insufficient evidence of a different strategy.

## Systems added in 0.16.5

* [Leadership, confidence challenges and the historical gallery](Leadership.md) and [coalition agreements](Coalitions.md) use the existing voters, ministers and legislation.
* [State visits](ForeignOffice.md) use diplomacy, leaders, international agreements and recorded dealings. [Institutional reports](Reports.md) use active building projects, people and real research across five periods.
* [Restaurant](Restaurant.md) and [Pirate Republic](Piracy.md) have dedicated service and voyage controls. [Competition managers](Sports.md) share a chronological club register.
* [Research and supply approvals](Tasks.md) retain the quoted purpose, term and deadline. [Crisis checks](Crises.md) include mixed AI and a controlled military defeat.
* [CampaignAudit.csv](CampaignAudit.csv) records one year with ordinary starting resources for each government. [Campaign acceptance](Acceptance.md) distinguishes these observations from controlled transfer and crisis trials.

## Focused reviews

| Scope | Guide | Console check |
| --- | --- | --- |
| 001 | [Crowned Monarchy](Crown.md) · all 30 criteria, marriage settlements, entitlement, actual descent and regency | `--seat-dynasty` |
| 002–025 | [Royal courts](Royal.md) · electors, offices, voyages, household claims, rotating mandates and occupied titles | `--seat-royal` |
| 026–055 | [Republican governments](Republic.md) · assemblies, ballots, caucuses, local guarantees and recall | `--seat-republic` |
| 056–065 | [Executive institutions](Executive.md) · case files, rival commands, emergency relief, oversight and binding council votes | `--seat-executive` |
| 066 | [Corporate Dictatorship](Corporate.md) · investor bids, workers’ objections, changes to the electorate and refunds | `--seat-corporate` |
| 067–080 | [Mandates](Mandates.md) · civilian handovers, regional authority, review and accountability | `--seat-mandate` |
| 081–100 | [Collectives](Collectives.md) · bargaining, shared services, production and household commitments | `--seat-collective` |
| 101–120 | [Kinship](Kinship.md) · household obligations, leadership, resource use and local rights | `--seat-kin` |
| 121–135 | [Feudal Empire and territorial contracts](Feudal.md) | `--seat-feudal` |
| 136–165 | [Faith and service](Faith.md) | `--seat-synod`, `--seat-faith` |
| 166–190 | [Military command](Military.md) | `--seat-legion`, `--seat-defence` |
| 191–225 | [Business and trade](Commerce.md) | `--seat-enterprise`, `--seat-commerce`, `--seat-venture` |
| 226–265 | [Finance and scholarship](Scholarship.md) | `--seat-finance`, `--seat-laboratory`, `--seat-science` |
| 266–300 | [Education, health and land](Institutions.md) | `--seat-exam`, `--seat-education`, `--seat-health`, `--seat-agrarian` |
| 301–350 | [Harvest, industry and transport](Industry.md) | `--seat-harvest`, `--seat-works`, `--seat-workshop`, `--seat-transit`, `--seat-network` |
| 351–381 | [Sport and competition](Sports.md) | `--seat-league`, `--seat-athletics`, `--seat-sports`, `--seat-competition` |
| 382–425 | [Gaming and culture](Culture.md) | `--seat-gaming`, `--seat-games`, `--seat-arts`, `--seat-entertainment` |
| 426–465 | [Media, food and hospitality](Service.md) | `--seat-media`, `--seat-culinary`, `--seat-hospitality` |
| 466–500 | [Underworld](Underworld.md) | `--seat-outlaw`, `--seat-exile`, `--seat-secret` |
| 501–550 | [Nomads, sea and environment](Frontiers.md) | `--seat-nomad`, `--seat-adventure`, `--seat-maritime`, `--seat-ecology` |
| 551–595 | [Movements and social promises](SocialPromises.md) | `--seat-revolution`, `--seat-utopia`, `--seat-dystopia` |
| 596–655 | [Fantasy and science fiction](Legends.md) | `--seat-fantasy`, `--seat-realm`, `--seat-stellar`, `--seat-future` |
| 656–695 | [Character careers](CharacterCareers.md) | `--seat-origin`, `--seat-adventure`, `--seat-characters`, `--seat-persona`, `--seat-personal-track` |
| 696–735 | [Online communities and hobbies](Community.md) | `--seat-internet`, `--seat-hobby` |
| 736 and 22 other goals | [One City and charter victories](CharterVictories.md) | `--seat-legacy` |
| 737–765 | [Experimental charters](Experiments.md) | `--seat-experiment`, `--seat-absurd` |
| 001, 002 and 009 | [Dynastic victories](Legacy.md) · optional distinctions for sustained government across three reigns | `--seat-legacy` |
| Catalogue and campaign | [Institutional evolution](Evolution.md) · historical context, research and project prerequisites | `--seat-evolution` |
| Decision management | [Government tasks](Tasks.md) · advice, approval, queued actions and spending limits | `--seat-tasks` |
| Campaign notices | [Alerts](Alerts.md) · urgent matters, responses, deadlines and routes into the relevant screens | `--seat-attention` |

The shared services are in `Core/SeatLegacy.cs`, `Core/SeatEvolution.cs`, `Core/SeatTasks.cs` and `Core/SeatAttention.cs`. The institutional history describes how a charter is presented in an Age. Individual rules determine its costs, deadlines, reach and actual benefits. Those thresholds can differ by government. The dossier for each family gives the applicable ranges.

## Where to continue

The current **001 Crowned Monarchy** trial has a natural dynastic victory and a separate constitutional change with a consort and heir. Repeat the cash-poor four-country run in a second seed and compare player choices with delegated actions. Check the graphical record and dynasty branches. Apply this process in catalogue order. For 121, follow two fiefs through actual births, recruitment, succession and loss. Keep the remaining limitations for the reviewed groups in the linked guides. Check the existing government enum and mappings in `Core/SeatCatalogue.cs` before editing. Catalogue numbers are independent of save enum order.

1. Add the actual government rules to the board, day processing and effect dispatch in Core/SeatInstitutions.cs. Register a number in HasSeatMechanics only when a usable board exists. New per-nation state belongs to SeatState in Core/SeatOfPower.cs. Keep the set of stored keys bounded. Use a typed record for complex state. Validate new data, including indices, on restore.
2. Provide at least three distinct actions, ongoing decisions, a recoverable crisis, an achievement and named historical outcomes. Previews must be read-only. Re-evaluate requirements and prices at commit time. The simulation applies prices once. Adjust the separate record of any career or budget spending to use the same price. Use the existing inventory, reservation, political, occupation and leadership methods. Never mint stock when an action promises to transfer physical assets.
3. Supply the full exclusive traits and relevant synergies with Core/SeatSignatures.cs and SeatTraditions.cs. For a new project use the existing building and improvement system via Core/SeatProjects.cs. Check host availability and labour in the relevant Ages. Extend the constructor and catalogue tests with actual new IDs and data.
4. Add clear previews in View/GovernmentBrowser.cs. The dashboard lives in View/GovernmentPanel.cs and calls the dedicated ministry, elections, projects and petition views. Complex workflows still need specialised visual presentation beyond the text-and-action board.
5. Run the targeted family checks, the matrix and the save checks. Review similarities and the thirty requirements in section 8 manually. Regenerate the CSV only after tests pass. Leave a summary of unsupported interactions, including Age and AI gaps, in Progress.md.

## Implemented loops and differences

| IDs | Source | Real decisions and consequences |
| --- | --- | --- |
| 001 | SeatCourts, SeatDynasty, SeatDynastyHouse, SeatDynastyDeeds, RoyalHouse | Bind two families, settle petitions, assign a steward, transfer estates through a regency and preserve or lose rights at accession |
| 002–008 | SeatCourts | Fund an elector’s office, settle probate, deliver supplies through rival houses, face a parliamentary veto, support a supervisor, guarantee an advance or educate a ward |
| 009–017 | SeatCourts | Authenticate imperial history, issue licences, require a personal field victory, survey by ship, honour different beliefs, recognise descent, rotate the crown, sponsor ministers or publish a review |
| 018–025 | SeatCourts | Assess real wealth, place displaced tenants, keep a representative in a district, deliver a chapter’s duty, settle junior claims, defend a thesis, rest a host or register an occupied title |
| 026–035 | SeatAssembly | Hold ward hearings, obtain a treaty witness, gather a quorum, repair a building, run a referendum, pay a governor, resolve a writ, construct a road, face a confidence vote or serve by lot |
| 036–045 | SeatBallots | Exercise a veto, share a diplomatic visit, redraw constituencies, fund a winning proposal, delegate separate powers, resolve objections, hear a witness or negotiate across chambers |
| 046–055 | SeatLocalPolitics | Audit woodland, keep meal guarantees, pay a worker dividend, share captured prizes, grant frontier access, repair relays, petition on a bill, rotate meetings, face recall or keep a coalition promise |
| 056, 063 and 064 | SeatRegistry, SeatRegistryFiles | Rule on household and site appeals, obtain return receipts from districts or employ an examiner to certify a construction or research target |
| 057–059 | SeatCommanders | Rehearse a joint defence with two actual directors, limit the largest independent wing through a second command or leave sealed warrants to cover a ruler’s absence |
| 060–062 and 065 | SeatExecutive | Honour a named delegate’s amendment, distribute emergency aid from stocks, keep a patrol under independent review or secure four votes for an executive commitment |
| 066 | SeatCorporate | Essential sites confer votes on shareholders. Disruption suspends titles. Employee trusts, arbitration, transfer and dissolution change who votes on laws, council motions and succession |
| 067–080 | SeatMandates | Command rotation, monitored mandates, emergency protections, delegated production, executive decrees, tribute checks and transfer of powers |
| 081–100 | SeatCollectives | Profession bargaining, worker ballots, service agreements, joint reserves, local supply and actual wealth or meal transfers |
| 101–120 | SeatKinship | Household delegates, season councils, exile and travel, oaths, hunting quotas, forest protection and controlled access to fisheries |
| 121–135 | SeatFeudal | Land and office tenure, inheritance, tribute, service and loan settlement tied to actual people and sites |
| 136–150 | SeatSynod | Voluntary offices, shared teaching and service, outreach, orders, succession, treaty mediation and third-party peace |
| 151–165 | SeatFaith | Patron-funded stonework, elected assent, predictions and promises, evacuations, visits, seasonal sanctuaries, memorials and interfaith services |
| 166–178 | SeatLegion | Named companies and temporary levies, garrison coverage, contracts, field readiness and voluntary patrols with existing orders preserved |
| 179–190 | SeatDefence | Command trials, remounts, distinct gun crews, protection agreements, fleet captains, preparedness and demobilisation |
| 191–202 | SeatEnterprise | Production generations, foreign balance sheets, service and product commissions, civilian purchases and local freight |
| 203–214 | SeatCommerce | Publishing and brand contracts, subscriptions, underwriting, estate development, launch funding, audience and sponsorship |
| 215–225 | SeatVenture | Scarcity releases, farm machinery, regional licences, auctions, hiring, protection, airframes, sailing windows, film teams and subsidiary integration |
| 226–240 | SeatFinance | Development lending, competitive bids, currency management, cooperative votes, insurance claims, productive shares, bonds, savings, pensions and delivery contracts |
| 241–253 | SeatScience | Joint projects, engineering certifications, sky logs, regional surveys, research agreements, reconstruction, weather observations and practical geometry |
| 254–265 | SeatLaboratory | Reliability tests, pollution monitoring, paired crops, wildlife and colony records, field collections, interpreting, intellectual disputes, exploration and independent replication |
| 266 | SeatExam | Test applicants by portfolio, challenge first-place ties, commission an eligible finalist and manage an expiring shortlist |
| 267–280 | SeatEducation | Teachers, apprentices, visiting scholars, households, work experience and training with real citizens |
| 281–290 | SeatHealth | Care, coverage, treatment, medical rosters and available facilities |
| 291–310 | SeatAgrarian, SeatHarvest | Seasonal crops, pasture checks, quotas, reserves, processing and local delivery |
| 311–330 | SeatWorks, SeatWorkshop | Planning and production, real materials, salvage from demolition and staffing |
| 331–350 | SeatTransit, SeatNetwork | Dispatch, route assignments, journeys, supplies, communications and service reliability |
| 351–380 except 363 | SeatLeague, SeatAthletics, SeatSports | Select players and athletes, manage events, compete and recover |
| 382–400 | SeatGaming, SeatGames | Tournaments, competitive disciplines, records, team management and original games |
| 401–440 | SeatArts, SeatEntertainment, SeatMedia | Casting, rehearsal, production, programme choices, audiences and coverage of campaign events |
| 442–465 | SeatCulinary, SeatHospitality | Meal service, ingredient use, guest preferences, staff and outreach |
| 466–500 | SeatOutlaw, SeatExile, SeatSecret | Fictional rivalries, exile and return, concealed appointments, codes of office, testimony and discovery |
| 501–515 | SeatNomad | Escort volunteers, inspect new terrain and provision mobile institutions |
| 516–535 except 518 | SeatMaritime | Marine commerce, port access, transport and naval service |
| 536–550 | SeatEcology | Protected sites, harvesting limits, wildlife and industrial pollution |
| 551–565 | SeatRevolution | Petitions, public sittings, ballots, sovereignty and constitutional campaigns |
| 566–595 | SeatUtopia, SeatDystopia | Public service guarantees, social experiments and competing pressures on the administration |
| 596–625 | SeatFantasy, SeatRealm | Original fictional orders, quests, realm rituals, field expeditions and seasonal powers |
| 626–655 | SeatStellar, SeatFuture | Surveys, expeditions, fleets, resource-backed engineering, service shifts, political automation and projections |
| 656–659 | SeatOrigin | Branching chapters, conditional forecasts, occupation and frontier registers, and the founding vigil |
| 669–695 | SeatCharacters, SeatPersona | Personal records, research, trade, exploration, rivalry, voluntary teaching and congresses |
| 696–715 | SeatInternet | Fictional community proposals, publications, reviews, collaboration and creator audiences |
| 716–735 | SeatHobby | Exhibitions, ethical care, observations, hobby projects, clubs, workshops and competitions |
| 737–750 | SeatExperiment | Revivals, changing plans, deadlines, panels, a national queue, shifts, dining, surveys and elections |
| 751–765 | SeatAbsurd | Paperwork, local services, rotating offices, transport, challenges, international opposition and unusual events |
| 363 and 381 | SeatCompetition | Route setting, hold style, climbers and meets, or an original team competition with roles, signings, training, sponsorships, league and international play |
| 441 and 736 | SeatCity | Chefs, prices and real pantry withdrawals with reserve checks, or permanent founding restrictions and vertical capital development |
| 518 and 660–668 | SeatAdventure | Warship votes and transfer of existing captured cargo, and nine different personal objectives using the existing leaders and citizens |

## Review for overlap

The console check rejects duplicate institutional titles and exact duplicate opening action-ID sets. The CSV also flags pairs sharing at least half the smaller post-opening action-name set. This is a narrow smoke check. Review the mobile dispatch controls in 501–515, 596 and 602, the community meal programmes in 454 and 464, and the liaison missions in 182 Defensive Coalition and 189 Peacekeeping Directorate. The last two share an attendance period and withdrawal process. One protects a home region under an alliance. The other needs a visible foreign town, military access and peace.

Similar themes can produce different obligations. In 049, a crew vote commissions an expedition and distributes prize pay from a restricted purse. In 518 the ship’s mandate controls the transfer of captured cargo. In 034 a parliamentary confidence deadline can bring forward a leadership review. In 055 both blocs require concessions and can leave a coalition. In 041 the voter must resolve specific objections. The royal family cases distinguish a ward’s education in 008, descent and collateral claims in 014, and a pledge to rotate the throne in 015.

The executive tests now include named household and construction appeals in 056, a challenge by a 36-person command under arrears in 058, and a seventh regional destination and occupation in 063. Routine administrative demand still uses counts. The named appeal docket holds one to five files. Command challenges affect allegiance, authority and training. They preserve battlefield orders. Every controlled district appears in the courier list. Dispatch and confirmation use timed journeys.

The [signature ledger](Signatures.md) records which signatures change a decision price and which require a milestone. The financial charter's settlement runs before the accounts are cleared. Temporary militia obligations continue through the existing fixed service register. The Ranger Compact prioritises food and payroll before it buys new maps.

## Disputed succession

For 001 the succession law determines who takes office. Nominating an alternative heir can open an eight-day petition. A compact needs three endorsements including a household and a district. An occupied district cannot endorse the choice. Existing treaty partners may act as witnesses. The court checks recognition again at accession.

A separate deed governs training and estate income. A regent holds the deed in trust until the ward turns 16. A jointure transfers gold to a consenting partner and protects the consort’s descendants if a deed fails. The court records marriages, consecutive successions to descendants, changes of house, funerals and commemorations. The family tree follows a single recorded parent. [The Crown review](Crown.md) explains charter limits, restored saves, frozen estates and recovery. [Royal legacies](Legacy.md) describes the optional sustained objective across several reigns.

## Character campaigns

For 656–695 the optional challenge belongs to a single officeholder and term. Starting it is free and does not take the day's institutional action. It recognises the board's current earned condition after three days in office with at least 50 trust. It never ends the national campaign. A change of charter closes the challenge. Death, incapacity, capture, loss of office or national defeat end a pending attempt. A successor can try again if eligible. Prior campaign accomplishments can contribute to the new goal where the board retains them.

The Immortal's paid vigil protects only the original leader from age-related decline while healthy and in office. It does not cancel elections or combat losses. The marker counts days with a newly recorded adult, not an entire family tree. The Genius escrows actual gold, including a refund on constitutional change. The Protagonist and Conqueror consider the latest 512 history entries after opening the relevant chapter or register. A lost term does not erase published history.

## Remaining depth

Mobile charters send volunteers to real locations but do not move every household. Several Classic activities use simplified domestic records when optional resources or wildlife are disabled. Interstellar travel and experimental technologies use the national simulation and mission records. There is no separate playable galaxy. The Country With No Capital distributes offices and retains a logistics origin. The rotating duty rosters and personal appearance schedules augment existing work orders. The linked scenario tests use controlled fixtures to establish individual outcomes.

For 107 the game represents a named senior family office. The citizen model lacks the lineage and gender data for all succession rules. The travelling mission in 159 uses an itinerary with supply costs instead of physical movement orders. The aircraft trials in 222 produce research records, and the animation slate in 224 records completed productions. Neither adds a new vehicle model or playable film. The colony in 259 uses a population index in a surveyed grove. The expedition in 263 requires movement to a named coordinate, with no automatic pathfinding through unknown territory. The independent survey in 265 validates a nutrition finding. Applying replication to the wider discovery tree remains outstanding.

The reviewed governments still need broader campaign evidence across natural population changes, long wars, constitutional transitions and Age changes. The Restaurant needs more recipes, cooking facilities, regional preferences, critic history and tested branches. The climbing and esports dashboards need a complete graphical review, deeper opponent histories and longer competition trials. The One City charter blocks ordinary founding and overseas landings, while conquered-town dispositions need more player choices. Validate legacy saves, complex transfers, crisis recovery, active projects, AI neglect, victory routes and Age changes separately for every institution.
