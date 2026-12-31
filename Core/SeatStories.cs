namespace Sovereign.Core;

public static partial class SeatDebates
{
    private sealed record Chapter(SeatTrigger Trigger,Portfolio Office,PoliticalInterest Side,PoliticalInterest Other,string Text);
    private static Chapter[] Chapters => [
        new(SeatTrigger.Rebuild,Portfolio.Infrastructure,PoliticalInterest.Regional,PoliticalInterest.Industry,"""
Damage assessment at the works office|ICommission a survey|KTrust the builder’s estimate
A call for voluntary repair crews|TTrain volunteer coordinators|BInvite independent offers
The order of reconstruction|PPublish priority assessments|CConsult the existing foremen
Emergency access to damaged premises|GSupport temporary access planning|EKeep dangerous areas closed
Reusing old foundations|IObtain engineering advice|VReject uncertain foundations
A collection for repair workers|GMatch a civic collection|LInvite voluntary contributions
Recognition for emergency builders|GFinance a public honour roll|BOffer letters of thanks
Who may inspect structural repairs|TTrain community inspectors|KRetain professional oversight
A register of salvaged materials|RSupport neighbourhood observers|CUse a common register
The appearance of rebuilt streets|POpen a design exhibition|KRetain the original style
"""),
        new(SeatTrigger.Generations,Portfolio.Education,PoliticalInterest.Scholarship,PoliticalInterest.Property,"""
An outgoing leader’s private papers|GFund a family archive|KObserve personal confidentiality
A handover manual for the new office|TPay a clerk to document practice|BAccept verbal advice
Which traditions should survive|PInvite a public debate|KKeep established custom
An assessment of the previous mandate|ICommission a retrospective|SAllow time for reflection
A courtesy title after office|LRecognise prior service|VKeep the title with the office
The display of former portraits|RSupport local exhibitions|CShare a single gallery
A programme for future officeholders|TTrain a younger cohort|KRetain informal mentoring
A place for widowed households in ceremonies|GSupport family attendance|BOffer a collective invitation
A new account of the succession|PRecord the transition publicly|CAppend a short chronicle entry
Learning from a predecessor’s mistakes|IFund a comparative study|SFocus on current responsibilities
"""),
        new(SeatTrigger.Honour,Portfolio.GovernmentAffairs,PoliticalInterest.Property,PoliticalInterest.Labour,"""
The custody of a national distinction|GProvide a public display|KKeep the award in the chamber
Who should receive individual credit|PInvite nominations|CRecognise a collective achievement
The distinction on official documents|TPrepare a new style guide|VKeep documents unchanged
A celebration outside the capital|RFund local recognition|BInvite regional delegates
An honorary speech for the youngest resident|GSupport a youth speaker|KObserve seniority
Preserving the achievement record|IAuthenticate supporting evidence|BAccept the national register
Sharing the winning method|PPublish a practical account|VKeep institutional knowledge private
A proposed annual award|GEstablish an administrative fund|SKeep recognition exceptional
A title for the achievement’s sponsors|LRecognise individual sponsors|VPrevent personal appropriation
The next institutional objective|TTrain a planning committee|CInvite voluntary proposals
"""),
        new(SeatTrigger.Windfall,Portfolio.Finance,PoliticalInterest.Industry,PoliticalInterest.Labour,"""
An opportunity for advanced training|GUnderwrite a training forum|SKeep funds for leaner years
A proposal for a public endowment|ISeek an independent valuation|VRetain control of the reserve
A design prize for practical inventions|GFund an exhibition|LOffer honorary recognition
A surplus allocation to districts|RPay for local investment plans|KRetain national oversight
Household input on future spending|PHold a public budget forum|BCollect family proposals
A long-term reserve strategy|TTrain fiscal planners|KPreserve existing safeguards
The merits of a one-time rebate|IExamine household effects|VReject a temporary concession
A celebration of fiscal recovery|GHost a national gathering|SDefer expenditure
An opportunity for civic apprentices|TCreate a training syllabus|CInvite employers to collaborate
A request to publish surplus projections|PShare the draft forecast|KWait for audited accounts
"""),
        new(SeatTrigger.Veterans,Portfolio.PublicWelfare,PoliticalInterest.Officers,PoliticalInterest.Labour,"""
An employment forum for former soldiers|GHost a service careers fair|BInvite employers to correspond
Recognition of noncombat service|LInclude supporting roles|KRetain existing eligibility
The rights of returning veterans|PRead the guarantees publicly|CSeek a common statement
A record of former units|ITrace archived postings|BAccept personal accounts
Transition from field to workshop|TFund a skills conversion course|SLeave training to employers
Veterans in local councils|RConsult regional representatives|VReject reserved positions
A proposed service memorial|GCommission a memorial plan|LRead names in public
Mediation over service credentials|TTrain independent reviewers|KAccept command records
The place of veterans at schools|GSupport visits to classrooms|CInvite letters to students
A public account of demobilisation|PPublish the service process|KKeep personal records confidential
"""),
        new(SeatTrigger.Regency,Portfolio.GovernmentAffairs,PoliticalInterest.Property,PoliticalInterest.Clergy,"""
The regent’s signing powers|IReview the instruments of authority|KRetain customary powers
The heir’s first public audience|GPrepare a supervised reception|SProtect the heir’s privacy
Choosing a tutor for a minor|TCommission a teaching plan|BInvite a trusted elder
An oath at the age of majority|PPublish the accession timetable|KObserve the traditional ceremony
Regency accounts at handover|IAppoint an independent auditor|ERequire sealed accounts
The heir’s contact with the districts|RFinance regional lessons|BInvite written descriptions
The custody of the personal seal|GProvide a neutral custodian|KLeave custody with the regent
A seat for the heir’s household|PInvite family testimony|VKeep family outside the chamber
The regent’s title after majority|LRecognise service to the crown|EReturn the title without honours
A disputed regency precedent|IReview earlier charters|CSeek a family settlement
"""),
        new(SeatTrigger.Deputy,Portfolio.InternalAffairs,PoliticalInterest.Regional,PoliticalInterest.Property,"""
The deputy’s right to chair meetings|LRecognise a rotating chair|KKeep the leader in charge
Who keeps the second seal|GProvide a secure office chest|ERequire central custody
A briefing for delegated duties|TPrepare a practical course|BUse an informal handover
The deputy’s travel obligations|RSupport settlement visits|SKeep the deputy in the capital
Confidential access to cabinet minutes|IReview access safeguards|VKeep restricted material sealed
The deputy’s public speaking role|PArrange a public address|KLimit statements to the leader
An oath of mutual loyalty|GHost a public ceremony|BExchange private letters
A disagreement over signatures|IExamine the warrant|CRequire a countersignature
The deputy’s role in emergency planning|TFund a succession exercise|SRetain existing instructions
Recognition of deputy service|LInclude service in the honours roll|VReserve distinction for leaders
"""),
        new(SeatTrigger.Restaurant,Portfolio.Agriculture,PoliticalInterest.Labour,PoliticalInterest.Commerce,"""
How to describe the house speciality|PInvite diners to suggest a name|KKeep the kitchen name
Credit for a shared recipe|ITrace the original ingredients list|BRecognise the kitchen collectively
The training of a junior cook|TFund a supervised service|CEncourage peer instruction
Fair access to the chef’s table|LOpen a household lottery|KRetain reservations
A guest appearance by the head cook|GHost a public demonstration|SProtect service hours
The order of tasting at inspections|ICommission blind assessments|KUse an announced visit
A place for grower stories on the menu|RCollect local accounts|VKeep the menu concise
Customer complaints after service|POpen a feedback session|BInvite private written comments
A standard for the final portion|TTrain the serving staff|CTrust the kitchen team
A record of popular dishes|GPay for a house recipe book|LInvite personal recollections
"""),
        new(SeatTrigger.Port,Portfolio.MaritimeAffairs,PoliticalInterest.Commerce,PoliticalInterest.Officers,"""
A harbour watch at night|TTrain a watch rota|KRetain ordinary supervision
Responsibility for the landing steps|RSurvey the waterfront|CShare upkeep by agreement
The priority of arriving cargo|PPublish a berthing guide|ELeave access to port officers
A pilot’s claim to local knowledge|IReview navigation records|BAccept crew testimony
A shelter for waiting passengers|GFinance a shelter study|SWait for more traffic
The right to speak for dock workers|LInvite elected representatives|KRecognise the established foreman
Inspection of cargo manifests|TTrain port clerks|EInsist on standard documents
A guide to safe mooring|GCommission a local chart|BAsk crews to share guidance
The naming of the quay|PInvite waterfront proposals|VKeep the existing designation
A dispute over the harbour bell|IHear both crews|CAdopt a common signal
"""),
        new(SeatTrigger.Recession,Portfolio.Trade,PoliticalInterest.Commerce,PoliticalInterest.Labour,"""
Weak demand in the market|GSupport a buyers’ forum|CEncourage small shared orders
A slowdown in household spending|IPay for a household survey|SWait for the next accounts
Shopkeepers ask for visibility|PPublish a trading directory|BShare notice boards
An appeal for shorter contracts|LBack flexible negotiation|KPreserve existing terms
A common exchange day|RFinance neighbourhood markets|CUse the regular meeting
Advice for families facing hardship|TTrain household advisers|BEncourage peer assistance
A dispute over delayed orders|IFund a commercial mediator|ERequire contract compliance
Confidence in a falling economy|PPresent the trend openly|KWait for audited figures
A petition for a recovery council|GFund a small secretariat|VUse the existing cabinet
Training for displaced trades|TSupport a conversion course|SLeave training to employers
"""),
        new(SeatTrigger.Roads,Portfolio.Transport,PoliticalInterest.Regional,PoliticalInterest.Commerce,"""
An incomplete road map|RSurvey local connections|KRetain the route ledger
Road shoulders for pedestrians|PPublish proposed markings|CSeek voluntary courtesy
Responsibility for washed-out crossings|TTrain response crews|BShare responsibility by agreement
A register of dangerous bends|GFund route reports|SAsk travellers to report hazards
Which roads need inspection first|IAssess physical conditions|KUse the ordinary schedule
The ownership of roadside markers|RSupport local stewards|EKeep a national standard
Movement through a crowded gate|TTeach traffic marshals|CInvite voluntary staggering
Claims for damaged wheels|ICommission a claims review|VRefuse public liability
A common measure for road distances|GPay for survey standards|KKeep familiar milestones
A road maintenance holiday|PHold a civic work assembly|VProtect normal trade hours
"""),
        new(SeatTrigger.Win,Portfolio.Culture,PoliticalInterest.Labour,PoliticalInterest.Commerce,"""
How to share credit for victory|PHonour every team member|KRecognise the starting roster
A champions’ reception|GHost a public gathering|BInvite a small delegation
The winning team’s training notes|TPrepare a coaching guide|VKeep competitive methods private
A trophy for the home crowd|GCommission a public replica|KKeep a single trophy
Public demonstrations by the winners|RSupport a local tour|SLeave the squad to recover
Recognition for substitute players|LInclude reserves on the roll|KApply participation criteria
A commemorative season record|PPublish a match account|CInvite personal recollections
A junior exhibition with champions|GPay for an academy day|BArrange a brief question session
Victory ceremonies and rest|TPlan a recovery programme|SPostpone the celebration
A seat for athletes at the annual review|LInvite a competing member|KLeave review to the board
"""),
        new(SeatTrigger.Defeat,Portfolio.Education,PoliticalInterest.Labour,PoliticalInterest.Commerce,"""
A call to explain the defeat|PHold an open review|KKeep tactical discussion private
Pressure to replace a competitor|ISeek an independent review|VReject a rushed dismissal
The team’s preparation after a loss|TFund targeted coaching|CAsk the squad to adapt
A supporter request for an apology|LAddress supporters directly|BRelease a joint statement
Claims about unfair preparation time|ICompare practice records|KTrust the existing schedule
A change in the review panel|TTrain independent analysts|SContinue with current staff
Rest after a difficult series|GSupport a recovery workshop|CInvite voluntary rest
Public access to the match breakdown|PShare a statistical summary|VProtect team tactics
Lessons for academy recruits|TPrepare a training session|SKeep the result out of class
A memorial to effort despite defeat|GReward team resilience|KReserve awards for wins
"""),
        new(SeatTrigger.Sponsor,Portfolio.Trade,PoliticalInterest.Commerce,PoliticalInterest.Labour,"""
The sponsor’s place on the uniform|PPublish naming terms|KKeep the team identity foremost
Commercial appearances during practice|GArrange separate sessions|VDecline extra appearances
Rights to the squad’s image|IReview consent provisions|BSeek individual agreements
A clause for substitute players|TPrepare a model rider|KRetain the signed deal
The sponsor’s access to the changing room|PDebate access rules|EProtect private spaces
Measuring the value of support|ICommission an exposure audit|CShare attendance estimates
A proposal for sponsored youth coaching|GFinance a supervised session|VKeep youth coaching independent
Public disclosure of sponsor targets|PRead the agreement publicly|KObserve confidentiality
Sponsor representation at team meetings|LAllow an observer|VExclude commercial interests
The handling of rival offers|TTrain negotiators|ERespect the existing exclusivity
"""),
        new(SeatTrigger.Company,Portfolio.Industry,PoliticalInterest.Industry,PoliticalInterest.Commerce,"""
A merger of administrative offices|IReview overlapping duties|KKeep separate reporting
Workers on the executive board|PInvite workforce nominations|VKeep the existing directors
The cost of changing the company name|GCommission an identity review|SRetain the current name
A separate purchasing division|TTrain procurement officers|CShare the current staff
A proposed management buyout|ISeek an independent valuation|VRefuse exclusive talks
Disclosure of executive compensation|PPublish the upper pay bands|KProtect contract privacy
A split between regional branches|RFund local consultations|BSeek a federation agreement
The role of former company founders|LInvite a founders’ advisory group|EEnforce board authority
A succession plan for senior posts|TPrepare internal candidates|BInvite competing applications
Reorganisation of shareholder meetings|GFinance a general assembly|CAllow written resolutions
"""),
        new(SeatTrigger.Character,Portfolio.GovernmentAffairs,PoliticalInterest.Labour,PoliticalInterest.Property,"""
A chapter in the leader’s life|GCommission an authorised account|LInvite the leader to speak
An invitation to mentor a successor|TFund a personal apprenticeship|BOffer informal guidance
The leader’s earliest ambition|PInvite public recollections|KKeep childhood records private
A personal test of endurance|GSupport a public challenge|SRespect the leader’s health
A rival account of the leader’s origins|IExamine conflicting stories|BAccept separate accounts
The leader’s private motto|PRead its meaning to the public|VKeep it a personal maxim
The burden of constant attention|TPrepare a delegation protocol|SReduce public appearances
A promise to the next generation|LMake a public dedication|KDecline a personal pledge
The question of a chosen epithet|RCollect suggestions locally|CInvite friends to propose one
The leader’s first public lesson|GHost a national discussion|BWrite an open letter
"""),
        new(SeatTrigger.Anniversary,Portfolio.Culture,PoliticalInterest.Clergy,PoliticalInterest.Labour,"""
The anniversary procession|GPay for public banners|LInvite handmade emblems
Who tells the founding story|PInvite family testimony|KRead the national chronicle
A day of remembrance for ordinary workers|GSupport community gatherings|BObserve a shared silence
The oldest civic oath|IExamine the first records|KRetain the familiar words
A commemorative foundation stone|GCommission an inscription|SUse the existing marker
Founding day lessons for children|TPrepare a teaching edition|CAsk elders to visit
An anniversary message abroad|PRead an open proclamation|KKeep the observance domestic
A rotating venue for celebrations|RFund a district festival|VKeep ceremonies at the capital
A register of changes since founding|ICommission a review|LPublish residents’ accounts
The next year’s public pledge|PPresent competing proposals|BInvite a joint declaration
"""),
        new(SeatTrigger.Victory,Portfolio.Defence,PoliticalInterest.Officers,PoliticalInterest.Labour,"""
A public review of the victorious force|GHost a parade|SAllow quiet recovery
Who receives the battle honours|IReview individual service records|CRecognise the entire force
A record of the commander’s decisions|PPublish the campaign account|KSeal operational details
Recognition for supply crews|LAcknowledge the carriers|KReserve honours for combatants
Lessons for the next cohort|TPrepare a battlefield study|BInvite voluntary accounts
The care of captured standards|GCommission a secure display|EKeep them in military custody
Families at the victory ceremony|RSupport district observances|BRead messages at headquarters
A request for a commander’s address|PHold a question session|VKeep politics out of command
An assessment of the cost of victory|IExamine military returns|KWait for ordinary accounts
The memory of the opposing force|GFinance a shared memorial|CObserve a general silence
"""),
        new(SeatTrigger.Loss,Portfolio.Defence,PoliticalInterest.Officers,PoliticalInterest.Regional,"""
An inquiry into the defeat|IInvite an independent officer|KAccept the field report
The fate of the unit colours|GCommission a replacement design|SRetain the worn colours
Support for withdrawn formations|TOffer recovery instruction|BAllow informal peer support
A public account for families|PRelease verified information|KProtect incomplete reports
Reassessment of command training|TPrepare a staff exercise|CSeek commanders’ suggestions
Debate over a defensive fallback|RSurvey threatened districts|ELeave positions to command
Who bears responsibility for lost ground|ICollect eyewitness accounts|VReject collective blame
An appeal to the national reserve|PHear the reservists|SAvoid a public mobilisation call
A petition to honour the defeated|GFund a remembrance ceremony|LRecognise service publicly
The effect of defeat on nearby towns|RHold local hearings|CAllow written reports
"""),
        new(SeatTrigger.Housing,Portfolio.Housing,PoliticalInterest.Labour,PoliticalInterest.Property,"""
Families without an address|GProvide a temporary mailing desk|BAccept a household witness
A waiting list for new homes|PPublish priority criteria|KKeep private referrals
The cost of moving into shelter|GSupport a relocation adviser|SLeave moving to households
Housing claims for separated families|ICommission family interviews|CRecognise a shared application
A room for seasonal workers|RSurvey spare rooms by district|LAsk hosts to volunteer
Disputes over shared access|TTrain door wardens|EInsist on common access
A vacant dwelling register|RAssess occupancy locally|VRespect household privacy
The most urgent housing requests|POpen a public appeal|BSeek independent witnesses
Proposed limits on lodgers|IReview crowding evidence|VReject a blanket limit
Sponsorship of unhoused apprentices|GSupport a host network|CRecognise in-kind arrangements
"""),
        new(SeatTrigger.Spending,Portfolio.Finance,PoliticalInterest.Property,PoliticalInterest.Labour,"""
A surplus in the accounts|IPay for an external review|KCarry the balance forward
Competitive bids for civic furnishings|PPublish supplier bids|VPostpone all purchases
A reserve for emergencies|TRun a budget exercise|KKeep the current reserve
Public access to spending minutes|PPublish itemised minutes|BRelease a joint summary
Delegates’ travel allowances|GReimburse documented journeys|SDecline the allowance
The cost of collecting taxes|IInspect administrative overhead|KAccept the annual return
A district budget conference|RHost ward hearings|CInvite one representative each
An annual audit prize|GReward accurate bookkeeping|LLetter of public thanks
Should officials entertain visitors|GFinance an official reception|VDecline hospitality expenses
Allocation of discretionary funds|TPrepare project costings|BSeek a consensus list
"""),
        new(SeatTrigger.Deficit,Portfolio.Finance,PoliticalInterest.Labour,PoliticalInterest.Commerce,"""
The order of overdue claims|PPublish a payment register|KRetain payroll order
An unpaid worker’s right to appeal|LAllow household testimony|ERequire a signed claim
Proof of service after missed pay|IAudit time sheets|BAccept supervisor statements
A timetable for clearing arrears|PExplain the shortfall in public|SWait for a reliable forecast
Petition for creditor priority|CSeek a shared queue|VProtect wage claims first
The meaning of a partial payment|TTrain pay clerks|KRetain the existing interpretation
Confidential wage grievances|GProvide an ombudsman|BInvite private submissions
The case for delaying ceremonial expenses|LCall for public restraint|KDefend existing commitments
A register for dependent households|ROpen local assessment desks|CAllow family declarations
A warning to future creditors|PPublish the deficit notice|VKeep payroll data private
"""),
        new(SeatTrigger.Treaty,Portfolio.ForeignAffairs,PoliticalInterest.Commerce,PoliticalInterest.Officers,"""
Translation of treaty terms|TCommission parallel texts|KUse the signed original
A foreign envoy’s speaking order|PInvite the envoy to address residents|EKeep domestic precedence
Disagreement over a boundary phrase|ISeek a neutral interpretation|BExchange clarifying letters
The cost of hosting negotiators|GProvide a guest household|SOffer a brief reception
A request for open treaty records|PPublish non-sensitive clauses|KKeep proceedings sealed
Recognition of visiting witnesses|RConsult the border settlements|BAccept reciprocal guarantees
Conflicting calendars at the frontier|TTrain liaison officers|CUse countersigned dates
A diplomatic gift under scrutiny|IEnter it in a public inventory|VDecline the gift
Local representation in a treaty review|RFund a district delegation|KUse national envoys
The protocol for emergency messages|GFinance a liaison desk|CShare existing couriers
"""),
        new(SeatTrigger.Scandal,Portfolio.InternalAffairs,PoliticalInterest.Labour,PoliticalInterest.Property,"""
A whispered promise of patronage|ITrace the appointment papers|VReject unsupported accusations
An unsigned account of favouritism|PInvite protected testimony|KRequire signed statements
A dispute over the leader’s expenses|ICommission an audit|LInvite a personal explanation
Political rumours at the market|POpen a public question hour|SDecline to dignify rumours
The provenance of a leaked memorandum|IReview custody of official papers|EEnforce archival restrictions
Use of the national seal at a private gathering|PPublish rules of use|VProhibit private display
A satirical account of cabinet business|GSupport an independent reply|BAllow a public rebuttal
A disputed quotation in the official record|IExamine witnesses’ notes|KPreserve the signed transcript
A councillor’s undisclosed connection|PCall for declarations of interest|CRecuse interested speakers
The leader’s private guest list|POpen the official register|VProtect personal correspondence
"""),
        new(SeatTrigger.Corruption,Portfolio.Justice,PoliticalInterest.Scholarship,PoliticalInterest.Property,"""
A tender with one bidder|IExamine the tender papers|KObserve the declared award
Households linked to public contracts|PRequire public declarations|CRecord confidential disclosures
Gifts to a minister’s clerk|ITrace the value of the gifts|EBan gifts to all clerks
An unusual consulting fee|IAudit the adviser’s invoices|SWait for a formal complaint
Allegations of paid introductions|GProvide a witness fund|VReject anonymous testimony
A contract signed by relatives|PInvite rival bids in public|KHonour the existing agreement
The missing page in an expense book|IReconstruct the page|BRequest a sworn account
A minister’s outside occupation|PPublish a register of employers|CExclude conflicted votes
Private use of the official stamp|TTrain independent custodians|ERestrict access immediately
A complaint against an investigator|IFund an external examiner|VKeep the inquiry in house
"""),
        new(SeatTrigger.Crown,Portfolio.GovernmentAffairs,PoliticalInterest.Property,PoliticalInterest.Clergy,"""
The royal household’s place in council|PInvite a public royal audience|KKeep the crown above debate
The spelling of the dynastic name|IExamine the oldest records|LAccept common usage
An oath for the next generation|TPrepare heir instruction|BSeek a family undertaking
The cost of a royal progress|GFinance a tour of settlements|SRemain at court
A petition for the sovereign’s birthday|GSupport a public celebration|KObserve it privately
Which branch guards the regalia|RInvite local noble witnesses|EKeep the keys with the crown
Advisers to the presumptive heir|TTrain a mixed household council|CAllow the family to nominate
The royal household’s accounts|IPay an independent comptroller|KRetain the privy purse
A dynastic history for ordinary readers|PPublish an abridged chronicle|VKeep family records sealed
A pledge to recognise adopted heirs|POpen a succession consultation|KPreserve the current custom
"""),
        new(SeatTrigger.Faith,Portfolio.Culture,PoliticalInterest.Clergy,PoliticalInterest.Scholarship,"""
The calendar of public observance|PInvite competing traditions|CShare the calendar
A sacred text in a civic lesson|GCommission a contextual edition|VExclude devotional readings
Civic oaths for dissenters|LRecognise a solemn affirmation|KRetain a common oath
Public care of a memorial place|RSupport neighbourhood custodians|BEncourage shared stewardship
A debate about religious exemptions|IReview individual cases|ERequire a common rule
The role of elders in education|TPrepare volunteer tutors|CInvite occasional speakers
Bells during a day of rest|PConsult neighbouring households|VRequire quiet observance
A petition for a pilgrimage guide|GFinance a route register|SLeave guides to volunteers
A disputed account of a founding ritual|IInvite historians to compare texts|KKeep the traditional account
Interfaith service in public ceremonies|GHost a forum of traditions|BAlternate invitations
"""),
        new(SeatTrigger.Science,Portfolio.Research,PoliticalInterest.Scholarship,PoliticalInterest.Industry,"""
Public ownership of a discovery|PRead findings in open session|KRetain institutional custody
A claim of independent discovery|IFund replication|BRecognise joint work
Credit for a laboratory assistant|LRecognise supporting authors|KKeep the lead author convention
The safety of an untested method|TPrepare a safety course|EInsist on a formal review
A request for access to research notes|GPrepare a public archive|VProtect unpublished notes
The ethics of a proposed experiment|IForm an independent panel|CRequire informed agreement
Publication in the local language|RCommission regional translations|KUse a specialist edition
An application for a visiting scholar|GPay the visitor’s expenses|BExchange correspondence
Priority between practical and theoretical work|PHold an open symposium|CSeek joint proposals
A permanent register of failed experiments|TTrain record keepers|SKeep only working designs
"""),
        new(SeatTrigger.Environment,Portfolio.Environment,PoliticalInterest.Regional,PoliticalInterest.Industry,"""
A petition about workshop smoke|ICommission air observations|KRetain current inspection practice
The shade of a roadside grove|RMap community trees|VDecline a new restriction
Noise beside family homes|POpen a neighbourhood hearing|CSeek voluntary quiet hours
An industrial landscape survey|GCommission a public map|SLeave records with employers
The right to examine waste practices|TTrain local observers|KUse existing overseers
Water sampling downstream|IFund an independent sample|BShare test results voluntarily
A common place for spent materials|RSurvey reuse sites|CEncourage workshop exchanges
The cost of restoring worked land|PInvite public estimates|KRespect existing licences
A buffer between homes and workshops|GPay for a planning study|VReject a uniform boundary
Community complaints about dust|TTeach safe handling|EEnforce a clean threshold
"""),
        new(SeatTrigger.Dispute,Portfolio.Justice,PoliticalInterest.Property,PoliticalInterest.Regional,"""
Two seals on the succession roll|IAuthenticate both seals|KTrust the existing roll
A hearing for the senior branch|POpen the chamber to claimants|VRefuse a new hearing
Recognition outside the capital|RSend witnesses to each district|KRequire one national oath
A challenge to the heir’s education|TCommission a tutor’s report|BPermit a public examination
The legitimacy of a private promise|IExamine the family papers|ERequire a witnessed deed
Seats for collateral relatives|GPay travel for the wider family|CAllow a single observer
The order of precedence|PRead the pedigree in public|KRetain the traditional order
Safeguarding the disputed insignia|GCommission a neutral custodian|SLeave the seals at court
An oath before investiture|LSeek consent from the assembly|EProclaim the succession directly
Mediation by an elder|TPrepare an arbitration panel|BInvite both households to dinner
"""),
        new(SeatTrigger.Election,Portfolio.InternalAffairs,PoliticalInterest.Labour,PoliticalInterest.Commerce,"""
Access to the poll book|POpen a supervised reading room|KRetain sealed records
An objection to the count|IInvite independent counters|VConfirm the certified total
Expense claims from canvassers|GReimburse documented journeys|SReject campaign expenses
Ballot access for shift workers|RConsult neighbourhood stewards|CKeep a common polling day
The losing candidate’s address|PProvide a public platform|BRead a joint statement
Photographic copies of vote rolls|GProduce archival copies|KStore only the original
Instructions for first-time voters|TTrain neutral guides|LAsk experienced voters to explain
Campaign notices on workshops|PPublish equal access rules|VKeep workplaces clear
An unsigned endorsement|ISeek a named witness|SExclude the endorsement
A pledge after the election|PRecord a public timetable|KLeave timing to council
"""),
        new(SeatTrigger.Cabinet,Portfolio.InternalAffairs,PoliticalInterest.Scholarship,PoliticalInterest.Property,"""
Resignation letters held in reserve|IReview voluntary terms|VDisallow undated resignations
Private clerks at public meetings|TTrain neutral secretaries|EExclude private assistants
A minister’s right to dissent|PPublish dissenting opinions|KRequire collective responsibility
An oath for temporary appointees|TProvide a formal induction|CUse a short undertaking
Gifts from former employers|IRegister every gift|EForbid personal gifts
Rotating the chair at cabinet|RInvite district chairs|KKeep a single chair
Release from ordinary duties|GCompensate employers directly|SKeep ministries part-time
Exit interviews for ministers|IUse an independent reviewer|BInvite voluntary testimony
A family seat at the cabinet table|POpen nominations to all|VReject hereditary appointments
Recognition for assistants|GProvide service awards|LRead names at the assembly
"""),
        new(SeatTrigger.Minister,Portfolio.Education,PoliticalInterest.Scholarship,PoliticalInterest.Labour,"""
A weak portfolio review|TOffer remedial training|VWithhold an endorsement
Unclear reporting duties|GCommission a handbook|CSimplify the brief
A mentor for the struggling office|TFund a senior adviser|BPair peers informally
Public questions about competence|PHold an open review|KWait for the next assessment
The burden of two occupations|GFinance relief clerks|SRetain current workloads
An appeal against a low score|ICommission a second assessment|EStand by the review
Sharing departmental notes|RSend guidance to local offices|CAllow voluntary exchanges
The minister’s resignation offer|PRequest a public explanation|BInvite a private apology
Practical examinations for office|TSet an examination syllabus|KKeep performance reviews
Recognition after recovery|GOffer a recovery award|VRequire sustained improvement
"""),
        new(SeatTrigger.Deadlock,Portfolio.GovernmentAffairs,PoliticalInterest.Regional,PoliticalInterest.Property,"""
The defeated motion’s sponsors|PReopen testimony|VClose the hearing
A narrower alternative bill|TDraft a limited version|KPreserve the original scope
Funding an unfunded promise|IExamine the estimates|SWait for better finances
Speakers from distant districts|GPay their travel costs|BRead written submissions
A late amendment|PPublish an amended text|EEnforce the filing deadline
Rules for tied divisions|ISeek a procedural opinion|KKeep existing practice
The right to present a minority report|RCommission local responses|CAppend a joint note
Cabinet responsibility for a defeat|PHold an open debate|BKeep internal discussions private
Extending the sitting|GPay for an additional hearing|VAdjourn on schedule
Order of the next debate|LInvite petitions first|KProtect the council agenda
"""),
        new(SeatTrigger.Coalition,Portfolio.GovernmentAffairs,PoliticalInterest.Commerce,PoliticalInterest.Regional,"""
An unwritten coalition promise|PRead it into the record|BRecognise an informal assurance
A junior partner’s speaking time|LGrant the opening address|KUse the established order
Reviewing coalition concessions|IAppoint a neutral reviewer|CExchange signed statements
A proposed split in the alliance|GFund a mediation conference|SAccept an orderly separation
The terms of coalition renewal|TCommission a new agreement|KKeep negotiations informal
Choosing a common spokesperson|PInvite nominations|BRotate the role
An independent vote for delegates|LRecognise a conscience clause|EInsist on a shared position
District consultations before expiry|RSend a negotiating team|CAsk for written views
A public countdown to the pledge|PPublish the remaining timetable|VDecline a public deadline
Who owns a coalition success|GCommission a joint memorial|BShare credit at the chamber
"""),
        new(SeatTrigger.Regions,Portfolio.RegionalDevelopment,PoliticalInterest.Regional,PoliticalInterest.Property,"""
The district’s share of public works|RSurvey neglected roads|KRetain the national queue
Petition for a visiting court|GPay for travelling hearings|CInvite written appeals
Local names on official records|RCommission a district register|KPreserve national spelling
A grievance over distance|PPublish travel times|BMeet representatives halfway
The right to keep local minutes|TTrain district clerks|ERequire central copies
Consultation over boundaries|RSurvey disputed edges|VKeep existing borders
Rural voices on the budget|PProvide a speaking session|CInclude a common statement
A separate civic holiday|GFund a district gathering|KKeep a shared calendar
Petition for a resident envoy|GSupport an envoy’s expenses|BInvite rotating volunteers
Rebuilding confidence in the governor|IExamine public complaints|LInvite a statement of confidence
"""),
        new(SeatTrigger.Strike,Portfolio.Labour,PoliticalInterest.Labour,PoliticalInterest.Industry,"""
A table for strike negotiations|GProvide a neutral meeting hall|BUse a public courtyard
Who may speak for the picket|PInvite an open selection|KRecognise existing delegates
Care duties during a stoppage|GFinance a family support desk|LAsk households to share care
Protection for replacement workers|IInvestigate intimidation claims|EInsist on equal access
Lost pay records|IReconcile the ledgers|CUse mutually agreed estimates
The length of a cooling-off period|TTrain mediators|BSeek a voluntary pause
Workplace grievances in public|PRead each petition aloud|KKeep negotiations confidential
Tools left behind the picket|GProvide supervised storage|VForbid removal during talks
Safe passage for food carriers|RConsult affected streets|EKeep access under central authority
A pledge against retaliation|PRequest public guarantees|COffer reciprocal assurances
"""),
        new(SeatTrigger.Hunger,Portfolio.Agriculture,PoliticalInterest.Labour,PoliticalInterest.Commerce,"""
An appeal for a relief register|GFinance household assessments|BRecognise neighbourhood lists
Priority for families with children|LAdvocate dependent allowances|KSeek equal shares
Public figures for meal coverage|PPublish daily counts|CReport weekly averages
A price hearing during hunger|IAudit current offers|VReject emergency price claims
Shared recipes for scarce supplies|TTrain kitchen volunteers|LExchange recipes in public
Rural access to relief decisions|RSurvey isolated households|BAsk growers to send reports
Petition for a hunger ombudsman|GPay an independent caseworker|SRefer complaints to the cabinet
The right to appeal a refused claim|POpen hearings for households|KUse the ordinary review
A common ration measure|TTrain local assessors|ERequire one standard measure
Private gifts to hungry neighbours|GRecord gifts through a public desk|CTrust household arrangements
"""),
        new(SeatTrigger.Supply,Portfolio.Logistics,PoliticalInterest.Officers,PoliticalInterest.Commerce,"""
Reports of short field rations|IAudit issue records|KTrust company returns
The last mile to the line|RSurvey alternate carrying routes|CConsult experienced carriers
A register of missed meals|TPay quartermasters to train clerks|ERequire a single field ledger
Priority between posts|PHear the affected companies|KLet command set priorities
Public claims of underfeeding|PPublish verified returns|SDefer disclosure until relief
Replacement of lost packs|GFinance a replacement fund|VRequire individual claims
Supply duty recognition|GReward the carrying parties|LRead a public commendation
The portion standard in the field|IInspect serving measures|KPreserve company discretion
Letters to soldiers’ households|GPay for a welfare desk|BAllow private messages
Handover at the supply point|TTeach a two-person check|CAsk crews to sign together
"""),
        new(SeatTrigger.Culture,Portfolio.Culture,PoliticalInterest.Labour,PoliticalInterest.Property,"""
Open-air stage|GFund a public stage|KReserve the courtyard for residents
Songs of the river|PInvite local singers|CCommission a shared refrain
Names of the founders|IResearch overlooked names|KKeep the traditional roll
Night of lanterns|GProvide lamps to each district|SKeep the streets dark
A mural for the hall|TTrain apprentices to paint it|KProtect the stone facade
Market theatre|RLet each ward host a performance|VKeep the market clear
The travelling choir|GUnderwrite the tour|BHost a single concert
Children’s procession|PInvite every household|KObserve a quiet holiday
The harvest dance|GPay the musicians|CAsk for volunteer players
A new civic emblem|PCall a design contest|KPreserve the seal
""")
    ];
    private const string Challenges = """
1|Valuing an unfinished homestead|ICommission independent land valuations
2|A merchant’s technical exemption|PPublish the exemption criteria
3|Deductions for seasonal pay|CFix a common averaging period
4|When does wartime end|KObserve the statutory sunset
5|Quarry receipts for shared seams|RFund separate district surveys
6|Rebates on returned goods|ITrace the return manifests
7|Which contributions qualify as tithes|BRecognise voluntary gifts
8|Rights to an apprentice’s invention|TTrain independent patent examiners
9|Writing down a rebuilt mill|KUse the original depreciation date
10|Overtime during the tax holiday|LInclude recorded overtime
11|Reletting furnished rooms|PInvite tenants to set a guide rent
12|A permit for a shared roof|CRecognise joint applications
13|Grazing tracks between houses|GPay to mark a common path
14|Inheriting an unfinished grant|BAllow the family to finish
15|Buried foundations on consecrated land|IOrder an independent site review
16|A winter place for travelling families|GUnderwrite a shelter register
17|Sunlight in the narrowest street|RCommission ward sunlight plans
18|The trust’s power to sell|VReject speculative transfers
19|Who may inspect sleeping rooms|TTrain resident inspectors
20|The price of a compulsory move|PNegotiate in public
21|Observance across shifts|CAccept rotating rest days
22|Apprentice tool deductions|LRequire transparent pay slips
23|Recognition of a minority union|BSeat a nonvoting observer
24|Rest between consecutive duties|EEnforce a minimum interval
25|Rain days on the harvest calendar|CCarry unused hours forward
26|Closing bells for night traders|KRetain a common closing time
27|Who covers a sick courier|GFinance an emergency relief list
28|Publishing during paid leave|POpen the findings to readers
29|Permit renewal without a sponsor|BAllow an independent appeal
30|Harvest work on reservist leave|CAllow voluntary seasonal work
31|Muster exemptions for sole carers|LRecognise care as public service
32|Crediting interrupted service|IReconstruct missing service records
33|Signing at the age of majority|KRetain adult consent safeguards
34|Renewal after an injury|GFund a medical review
35|The boundary of local defence|RSurvey the service district
36|Who provides a scout’s replacement mount|CAgree a shared obligation
37|Equipment taken on expedition|PRead the inventory publicly
38|Conscription of coastal pilots|VReserve essential pilots for harbour duty
39|Engineers recalled from civilian works|TTrain understudies
40|Returning emergency arms|ICommission a closing audit
41|Seed ownership after repayment|BRecognise grower selection rights
42|Gleaning beyond the last furrow|RSurvey shared field margins
43|A licence for a community cellar|TTrain volunteer refrigeration stewards
44|Who inherits farmstead debt|CShare liability across heirs
45|Priority in the kitchen queue|LProtect households with dependants
46|Hunting along the refuge boundary|EMaintain a closed strip
47|A family gift sent across the border|BRecognise subsistence gifts
48|Sharing a wagon with other goods|KReserve weight for grain first
49|An allowance for absent pupils|GUnderwrite take-home portions
50|The miller’s share of flour|PPublish a common toll table
51|Who provides writing materials|GCreate a shared supply chest
52|Bed places for civilian casualties|LAdmit urgent cases first
53|Recognition of experienced attendants|TProvide practical examinations
54|Preserving the fragile originals|GPay for reading copies
55|Fees for a shared drain|CSplit maintenance costs
56|Sponsors who move away|RAppoint ward guarantors
57|Night cover between clinics|TPrepare a rotating relief staff
58|Access for informal teams|PAccept applications in public
59|The fellowship’s teaching duties|CProtect a day for instruction
60|Residence evidence without a deed|BAccept neighbourhood witnesses
61|Inspection of sealed cargo|KRetain controlled access
62|Empty carts on toll roads|LExempt return journeys
63|Which district guarantees the bonds|PPublish the guarantor list
64|Bursary service after graduation|COffer a shorter local placement
65|A visiting pilot’s credentials|IFund independent verification
66|Property access during mobilisation|RMark local crossing points
67|A missing warehouse receipt|ITrace custody before replacement
68|Standards for neighbouring weights|TTrain customs assessors
69|Responsibility for private approaches|VKeep patrols on public routes
70|The escort’s duty at a fork|KProtect the principal caravan
71|Fallen trees in a protected stand|BPermit collection of deadwood
72|A sanctuary beside a working path|GMark a sheltered alternative
73|Certification for a small furnace|TTrain a shared evaluator
74|Who owns a reclaimed block|CKeep a joint salvage register
75|Testing at a stream crossing|IFinance independent samples
76|Rights to the annual coppice|RSurvey community lots
77|Shifts lost to a smoke closure|LRecognise shutdown time
78|A causeway through the buffer|VRefuse the permanent crossing
79|Dust monitoring at dawn|PPublish a dawn reading
80|The boundary of a trial plot|KPreserve an untreated comparison
81|Corrections to an official account|PPrint a public right of reply
82|Modern materials in a heritage wall|TTrain conservation apprentices
83|Diplomatic gifts and personal property|IRequire a register of gifts
84|Petitions during recess|BAccept emergency submissions
85|Access to a distant archive|GPay for visiting readers
86|Rebuttal time on the public channel|CAllocate equal speaking time
87|Travel time to the ballot box|LInclude the journey home
88|Competing names for one street|RCommission bilingual signs
89|Publishing household-level payments|KPreserve individual privacy
90|Whose names belong on the plinth|PConvene the families
91|Pricing an unusually rich seam|IOrder an independent assay
92|Recognition of a visiting inspector|BAccept reciprocal credentials
93|Sharing a subsidised lathe|CSplit access among workshops
94|A worker’s right to review automation|LGuarantee an individual hearing
95|Confidential data in an audit|KRetain sealed inspection
96|Allocation of orbital workshop time|PPublish the launch queue
97|Labelling blended staples|EEnforce origin disclosure
98|Components without a local equivalent|BAllow a documented exception
99|Civilian contracts during conversion|GFund an orderly handover
100|Dividend eligibility on coming of age|CProrate the first payment
""";
}

public sealed partial class Simulation
{
    private Engagement[]? _petitionBattles;
    private CouncilMotion[]? _petitionMotions;
    private int _petitionBattleCount, _petitionMotionCount;
    // Completed engagements and motions live in the historical archive.
    // Keep only recent records plus live motions. The snapshots hold live
    // objects, and the caller still checks the exact date, nation and outcome.
    private IEnumerable<Engagement> PetitionBattles()
    {
        if (!_inTick || State.Battles.Count < 32) return State.Battles.Values;
        if (_petitionBattles == null || _petitionBattleCount != State.Battles.Count)
        {
            _petitionBattleCount=State.Battles.Count;
            int cutoff=Day-12;
            _petitionBattles=State.Battles.Values.Where(b=>b.EndedDay>=cutoff).ToArray();
        }
        return _petitionBattles;
    }
    private IEnumerable<CouncilMotion> PetitionMotions()
    {
        if (!_inTick || State.Motions.Count < 32) return State.Motions.Values;
        if (_petitionMotions == null || _petitionMotionCount != State.Motions.Count)
        {
            _petitionMotionCount=State.Motions.Count;
            int cutoff=Day-6;
            _petitionMotions=State.Motions.Values.Where(m=>m.DecisionDay>=cutoff || m.Status==MotionStatus.Pending).ToArray();
        }
        return _petitionMotions;
    }
    private sealed record AgendaCause(SeatTrigger Kind,string Reason,bool Urgent=false,int Law=0);
    private List<AgendaCause> AgendaCauses(Nation n)
    {
        var result = new List<AgendaCause>();
        var s = n.Seat;
        var m = n.Ministry;
        var c = s.Census;
        var g = Policy(n.Id).Government;
        void Add(SeatTrigger trigger,string reason,bool urgent = false) => result.Add(new(trigger,reason,urgent));
        if (m.DisputeUntil>Day) Add(SeatTrigger.Dispute,$"The succession remains contested until day {m.DisputeUntil}.",true);
        if (CurrentElection(n) is {} vote && Day-vote.Day<=8)
            Add(SeatTrigger.Election,$"{vote.Franchise} {vote.WinningCandidate().Name} received {vote.WinningCandidate().Votes} of {vote.Turnout} votes.");
        if (m.Cabinet.Count>0)
        {
            var minister=m.Cabinet.MinBy(entry=>entry.Value.Score);
            if(State.Citizens.TryGetValue(minister.Value.Citizen,out var holder))
            {
                string role=$"{holder.PersonalName} holds {SeatPersonalities.Label(minister.Key)}.";
                Add(SeatTrigger.Cabinet,role);
                if (minister.Value.Score<45) Add(SeatTrigger.Minister,role+$" The latest score was {minister.Value.Score}/100.",true);
            }
        }
        if (PetitionMotions().Any(b=>b.Nation==n.Id && b.Status is MotionStatus.Rejected or MotionStatus.Unfunded && Day-b.DecisionDay<=6))
            Add(SeatTrigger.Deadlock,"A recent council proposal failed to pass or secure funding.");
        if (s.Coalition>=0) Add(SeatTrigger.Coalition,$"{(PoliticalInterest)s.Coalition} expects an act by day {s.CoalitionEnd}.");
        foreach(var place in State.Settlements.Values)
        {
            if(place.Nation!=n.Id || place.AbandonedDay!=null)continue;
            if(!place.Capital && place.Loyalty<55)Add(SeatTrigger.Regions,$"{place.Name} reports {place.Loyalty:0}% loyalty.");
            if(place.Labour.Stage==LabourStage.Strike)Add(SeatTrigger.Strike,$"A strike is active at {place.Name}.",true);
        }
        if(n.MealCoverage<.86f && c.Hungry>0)Add(SeatTrigger.Hunger,$"{c.Hungry} adults report hunger. Meal coverage is {n.MealCoverage:P0}.",true);
        if(c.Members[(int)PoliticalInterest.Officers]>0 && ReviewRoster(n.Id).Any(p=>p.Nation==n.Id && p.Unit!=null && p.Health>0 && p.ShortMeals>=2 &&
            Readiness(p) is SupplyCondition.Critical or SupplyCondition.Weakened))
            Add(SeatTrigger.Supply,"Military returns confirm weakened or critical ration levels.",true);
        if(c.Unhoused>0)Add(SeatTrigger.Housing,$"The last census counted {c.Unhoused} unhoused adults.");
        if(n.Treasury>s.Reserve+20)Add(SeatTrigger.Spending,$"The treasury has {n.Treasury-s.Reserve:0} gold above its reserve.");
        if(n.MissedPay is {Count:>0})Add(SeatTrigger.Deficit,"The payroll ledger records missed pay.",true);
        if(HasDiplomacy && TreatyCandidates.FirstOrDefault(t=>t.Ended==null && t.Expires>Day && (t.Proposer==n.Id || t.Receiver==n.Id)) is {} treaty)
            Add(SeatTrigger.Treaty,$"{TreatyName(treaty.Kind)} with {State.Nations[treaty.Receiver==n.Id?treaty.Proposer:treaty.Receiver].Name} remains active.");
        if(s.Trust<44)Add(SeatTrigger.Scandal,$"Public trust has fallen to {s.Trust}.");
        if(m.Cabinet.Count>0 && s.Legitimacy<50)Add(SeatTrigger.Corruption,$"A cabinet with {m.Cabinet.Count} filled posts faces scrutiny at {s.Legitimacy} legitimacy.");
        if(g.Succession==SuccessionMode.Hereditary)Add(SeatTrigger.Crown,$"House {m.Current?.Family} holds the hereditary office.");
        if(c.Members[(int)PoliticalInterest.Clergy]>0 || g.Succession==SuccessionMode.Synod)
            Add(SeatTrigger.Faith,"Religious representatives have a voice in the national institutions.");
        if(n.Research.Completed.Count>0)Add(SeatTrigger.Science,$"The national register contains {n.Research.Completed.Count} completed discoveries.");
        if(c.Members[(int)PoliticalInterest.Industry]>0)Add(SeatTrigger.Environment,$"The census records {c.Members[(int)PoliticalInterest.Industry]} industrial workers.");
        if(s.Polls.Count>=4 && s.Polls[^1].Prosperity<s.Polls[^4].Prosperity-5)
            Add(SeatTrigger.Recession,$"Prosperity fell from {s.Polls[^4].Prosperity} to {s.Polls[^1].Prosperity} in three reviews.");
        bool road=false,port=false;
        string? repair=null;
        foreach(var b in ReviewSites(n.Id))
        {
            if(b.Nation!=n.Id || !b.Complete || b.Health<=0)continue;
            if(b.Kind==BuildingKind.Road)road=true;
            if(b.Kind==BuildingKind.Dock)port=true;
            if(repair==null && b.Health<MaxStructureHealth(b)*.7f)repair=Rules.Buildings[b.Kind].Name;
            if(road && port && repair!=null)break;
        }
        if(road)Add(SeatTrigger.Roads,"The national works register includes completed roads.");
        if(port)Add(SeatTrigger.Port,"A working dock can host the maritime assembly.");
        if(repair!=null)Add(SeatTrigger.Rebuild,$"{repair} is below 70% structural health.");
        if(s.Number is 363 or 381)
        {
            int wins=s.Number==381?s.Read("wins"):s.Read("cups")+s.Read("medals");
            if(wins>0)Add(SeatTrigger.Win,$"{g.Name} has recorded {wins} competition victories.");
            if(s.Number==381 && s.Read("losses")>0)Add(SeatTrigger.Defeat,$"The team has recorded {s.Read("losses")} defeats.");
            if(s.Number==381 && s.Read("sponsor")>Day)Add(SeatTrigger.Sponsor,$"The sponsor requires {s.Read("target")} wins by day {s.Read("sponsor")}.");
        }
        if(g.Group==GovernmentGroup.Business || g.Succession==SuccessionMode.CorporateBoard)Add(SeatTrigger.Company,$"{g.Name} is reviewing its corporate charter.");
        if(s.Number is >=656 and <=695)Add(SeatTrigger.Character,$"{n.Leader?.Name} has led {g.Name} for {Day-n.Leader!.SinceDay} days.");
        int age=Day-s.Founded;
        if(age>=CampaignDate.DaysPerYear && age%CampaignDate.DaysPerYear<7)Add(SeatTrigger.Anniversary,$"The charter passed its {age/CampaignDate.DaysPerYear}-year anniversary.");
        foreach(var battle in PetitionBattles())
        {
            if(battle.EndedDay is not int end || Day-end>12 || battle.First.Nation!=n.Id && battle.Second.Nation!=n.Id)continue;
            string verdict=BattleVerdict(battle,battle.First.Nation==n.Id?battle.First:battle.Second);
            if(verdict.EndsWith("victory",StringComparison.OrdinalIgnoreCase))Add(SeatTrigger.Victory,$"{battle.Name} · {verdict}.");
            if(verdict.EndsWith("defeat",StringComparison.OrdinalIgnoreCase))Add(SeatTrigger.Loss,$"{battle.Name} · {verdict}.",true);
        }
        if(m.History.Count>0)Add(SeatTrigger.Generations,$"{m.History[^1].Name} has left national office.");
        if(s.Honours.Count>0)Add(SeatTrigger.Honour,$"Earned distinction · {s.Honours.Min}.");
        if(n.Treasury>=s.Reserve+100 && n.MissedPay is not {Count:>0})Add(SeatTrigger.Windfall,"The treasury is at least 100 gold above its reserve with no missed pay.");
        if(c.Veterans>0)Add(SeatTrigger.Veterans,$"{c.Veterans} former service members live in the nation.");
        if(m.RegentFor!=0 && State.Citizens.TryGetValue(m.RegentFor,out var heir))Add(SeatTrigger.Regency,$"{heir.PersonalName} is under the regent’s care.",true);
        if(m.Deputy>0 && State.Citizens.TryGetValue(m.Deputy,out var deputy))Add(SeatTrigger.Deputy,$"{deputy.PersonalName} holds the deputy’s seal.");
        if(s.Number==441 && s.Read("served")>0)Add(SeatTrigger.Restaurant,$"Kitchen records show {s.Read("served")} meals served.");
        if (n.Seat.Census.Adults>0) result.Add(new(SeatTrigger.Culture,$"{n.Name} has {n.Seat.Census.Adults} adult residents eligible to join a civic celebration."));
        foreach (int id in n.Seat.Statutes.Keys)
            if (id<=100 && (s.Statutes[id]==0 || s.Statutes[id]>Day))result.Add(new(SeatTrigger.Statute,$"{SeatLaw.Book[id].Name} is in force.",false,id));
        return result;
    }
}
