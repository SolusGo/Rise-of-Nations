namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterPressSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.NationalBroadcaster].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.RadioRepublic].PairBonus.Add(NationEffect.Scouting, 0.11f);
        Governments[Government.InvestigativeJournalismGuild].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.DocumentaryStudio].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.NewsAgency].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.SocialMediaCompany].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.PodcastFederation].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.IndependentPressRepublic].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.SportsBroadcastingNetwork].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.EducationalBroadcastingUnion].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.LocalMediaCooperative].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.PublicInformationBureau].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.HistoricalChronicleSociety].PairBonus.Add(NationEffect.Research, 0.12f);
        ReadSignatureGroup(additions,PressSignatures);
    }

    private const string PressSignatures = """
NewspaperSyndicate|NewsroomDesks|Newsroom Desks|Research17 Influence10 Trade-15|Editors assign public events to reporters before setting the next edition.|press|1|Opening a newsroom
NewspaperSyndicate|IssueRegisters|Issue Registers|Storage16 Research11 Materials-14 Milestone:Influence16|A published issue gives residents a dated source for public debate.|issues|After an issue is published
NewspaperSyndicate|LocalDeliveryRuns|Local Delivery Runs|Hauling16 March12 Storage-16 CommercialStaff:Trade15|Early carriers deliver reports to public markets before trading begins.
NewspaperSyndicate|ReadersLetters|Readers Letters|Happiness5 Growth12 Research-14 LowTrust:TaxDiscontent-14|Residents can challenge a published account in the following issue.
StreamingNetwork|ProgrammeBookings|Programme Bookings|Trade16 Research12 Growth-14|Schedulers pair available creators with open performance times.|schedule|1|Booking a schedule
StreamingNetwork|AudienceAccounts|Audience Accounts|Influence16 Storage12 Materials-15 Milestone:Trade15|A completed broadcast gives supporters a record of actual attendance.|streams|After a programme is broadcast
StreamingNetwork|CreatorStandbys|Creator Standbys|Recovery16 Training12 Trade-16 Arrears:Happiness5|Reserve presenters cover a programme when ordinary staff cannot continue.
StreamingNetwork|SharedRelays|Shared Relays|Hauling16 Influence12 Industry-14 Fuel:Research16|Venues coordinate equipment and transmission times across districts.
NationalBroadcaster|ServiceCharters|Service Charters|CivicBuilding16 TaxDiscontent-12 Trade-14|The public charter sets aside time for practical information.|charter|1|Adopting a broadcast charter
NationalBroadcaster|NationalBulletins|National Bulletins|Recovery16 Influence11 Industry-15 Milestone:Happiness6|A completed broadcast gives residents a regular source of national updates.|broadcasts|After a public broadcast
NationalBroadcaster|IndependentEditors|Independent Editors|Research16 Growth11 Trade-15 LowTrust:Influence16|Editors invite local witnesses to review disputed claims before transmission.
NationalBroadcaster|PublicLeisureHours|Public Leisure Hours|Happiness6 Growth10 Research-15 FullMeals:Recovery15|Shared entertainment leaves time for families to gather after supper.
NationalBroadcaster|RemoteRelayCrews|Remote Relay Crews|Hauling16 Repairs11 Industry-15 Tools:Scouting15|Travelling crews maintain equipment serving distant communities.
NationalBroadcaster|EmergencyInterruptions|Emergency Interruptions|March16 Recovery12 Trade-15 CapitalLost:Influence16|Backup presenters carry urgent announcements if the central office closes.
NationalBroadcaster|SchoolBroadcasts|School Broadcasts|Training16 Research12 Influence-15 TeachingStaff:Happiness5|Tutors adapt public lessons to the questions children ask at school.
NationalBroadcaster|LocalTalentHours|Local Talent Hours|Influence15 Training13 Trade-14 Displaced:Growth15|The schedule includes new residents who want to introduce their work.
RadioRepublic|RegionalLicences|Regional Licences|Influence16 Scouting12 Materials-14|District operators apply for space on the shared transmission schedule.|licence|1|Issuing a radio licence
RadioRepublic|CoverageMaps|Coverage Maps|Research16 Roadworks11 Trade-15 Milestone:Influence16|A district receiving its first signal gains a place on the national coverage map.|regions|After a region receives coverage
RadioRepublic|SignalSurveys|Signal Surveys|Scouting17 March11 Growth-15 Tools:Research14|Technicians test reception along routes between settlements.
RadioRepublic|TransmitterCrews|Transmitter Crews|Repairs18 Industry10 Storage-14 Fuel:Influence15|Power and spare equipment let repair teams maintain distant transmitters.
RadioRepublic|FieldAnnouncers|Field Announcers|Training15 Recovery13 Trade-14 Veterans:Scouting15|Experienced observers teach new announcers how to describe local conditions.
RadioRepublic|MarketFrequencies|Market Frequencies|Trade16 Hauling12 Research-15 CommercialStaff:Storage15|Buyers and carriers reserve time for stock and delivery reports.
RadioRepublic|LocalLanguageHours|Local Language Hours|Happiness5 Growth11 Influence-15 TeachingStaff:Research15|Teachers prepare district programmes for listeners using different languages.
RadioRepublic|ReserveMasts|Reserve Masts|CivicBuilding16 Materials12 Trade-15 Steel:Recovery15|Reinforced supports keep emergency equipment available outside the main station.
InvestigativeJournalismGuild|InquiryDesks|Inquiry Desks|Research17 Scouting10 Influence-15|Investigators trace a public question to the earliest available evidence.|desk|1|Opening the investigations desk
InvestigativeJournalismGuild|VerifiedInquiries|Verified Inquiries|TaxDiscontent-14 Influence12 Trade-15 Milestone:Happiness5|A completed inquiry lets residents judge an official account against its sources.|inquiries|After an inquiry is completed
InvestigativeJournalismGuild|RecordRequests|Record Requests|Storage16 Research11 CivicBuilding-14 LowTrust:Influence16|Clerks take time away from routine duties to retrieve contested records.
InvestigativeJournalismGuild|WitnessExpenses|Witness Expenses|March16 Recovery11 TaxDiscontent14 Displaced:Research15|Support for travel helps displaced witnesses give their own account.
InvestigativeJournalismGuild|IndependentReaders|Independent Readers|Training16 Research12 Industry-15 TeachingStaff:Influence15|An uninvolved colleague checks the evidence before publication.
InvestigativeJournalismGuild|CorrectionsDesk|Corrections Desk|Happiness5 TaxDiscontent-12 Research-15 HighTrust:Influence14|Prompt corrections show readers how an earlier report changed.
InvestigativeJournalismGuild|DistrictInvestigators|District Investigators|Scouting16 Hauling12 Growth-15 CommercialStaff:Trade15|Travelling reporters compare supply records from different markets.
InvestigativeJournalismGuild|DuplicateEvidence|Duplicate Evidence|Storage18 Materials10 Trade-14 CapitalLost:Research16|Secondary records safeguard an investigation after an evacuation.
DocumentaryStudio|DocumentaryBriefs|Documentary Briefs|Research16 Influence12 Trade-14|A producer selects a recorded campaign event before committing a crew.|film|2|Commissioning a documentary
DocumentaryStudio|HistoricalPremieres|Historical Premieres|Influence17 Happiness4 Industry-16 Milestone:Research16|After the first screening, witnesses can compare the account with their memories.|films|After a documentary is completed
DocumentaryStudio|WitnessInterviews|Witness Interviews|Research15 Recovery12 Trade-15 Veterans:Influence16|Former service members describe the places where recorded events occurred.
DocumentaryStudio|ArchiveAccess|Archive Access|Storage16 Research13 Materials-14 TeachingStaff:Training15|Curators teach visiting crews how to handle original sources.
DocumentaryStudio|LocationEquipment|Location Equipment|Hauling16 Scouting11 Industry-14 Tools:Repairs15|Crews carry portable equipment to the locations named in their records.
DocumentaryStudio|NarratorWorkshops|Narrator Workshops|Training16 Happiness4 Research-15 HighTrust:Growth15|Residents practise presenting their own memories to a public audience.
DocumentaryStudio|TravellingScreenings|Travelling Screenings|March16 Influence12 Storage-14 Displaced:Happiness5|Mobile crews take historical programmes to recently settled districts.
DocumentaryStudio|ReconstructionSets|Reconstruction Sets|Construction16 Materials12 Trade-15 Tools:Repairs14|Builders fit temporary scenes with reusable equipment for historical demonstrations.
NewsAgency|AgencyRegisters|Agency Registers|Research16 Trade11 Influence-15|Agents identify which reports can be offered to a willing foreign partner.|agency|1|Registering a news agency
NewsAgency|VerifiedSales|Verified Sales|Influence16 Hauling11 Research-15 Milestone:Trade16|A completed sale establishes a relationship with an international reader.|sales|After a report is sold
NewsAgency|ForeignCorrespondents|Foreign Correspondents|Scouting17 Sailing11 Growth-14 CommercialStaff:Influence15|Travelling correspondents gather local accounts along established routes.
NewsAgency|TranslationTeams|Translation Teams|Training15 Research13 Trade-14 TeachingStaff:Happiness5|Bilingual staff check names and measurements for overseas readers.
NewsAgency|SourceReceipts|Source Receipts|Storage16 TaxDiscontent-11 Trade-15 LowTrust:Research16|Readers can request the original record behind a disputed sale.
NewsAgency|CourierRetainers|Courier Retainers|March17 Hauling11 TaxDiscontent15 Fuel:Trade16|Paid carriers reserve capacity for time-sensitive reports.
NewsAgency|IndependentDispatches|Independent Dispatches|Influence16 Research12 CivicBuilding-15 CapitalLost:Recovery15|Regional offices continue reporting when the national seat changes hands.
NewsAgency|SubscriberBulletins|Subscriber Bulletins|Trade17 Storage11 Materials-15 Surplus:Influence15|Longer subscriptions support additional editions for distant readers.
SocialMediaCompany|DiscussionForums|Discussion Forums|Influence16 Happiness4 Research-15|A shared discussion space lets residents propose subjects for public debate.|forum|1|Opening a forum
SocialMediaCompany|DebateSummaries|Debate Summaries|Research15 Storage13 Influence-14 Milestone:Happiness5|Summaries help residents follow a discussion after it closes.|debates|After a debate is completed
SocialMediaCompany|CommunityModerators|Community Moderators|Training16 TaxDiscontent-12 Trade-15 LowTrust:Recovery15|Local moderators explain decisions and give participants time to cool off.
SocialMediaCompany|NeighbourhoodGroups|Neighbourhood Groups|Growth16 Influence10 Research-15 Displaced:Happiness6|Residents direct newcomers to nearby groups with shared interests.
SocialMediaCompany|ExpertSessions|Expert Sessions|Research17 Training11 Trade-16 TeachingStaff:Influence15|Teachers host short question sessions on specialist subjects.
SocialMediaCompany|MarketListings|Market Listings|Trade16 Hauling11 Storage-14 CommercialStaff:Growth15|Sellers list available goods before assigning a delivery route.
SocialMediaCompany|PrivateBreaks|Private Breaks|Recovery17 Happiness5 Influence-15 FullMeals:Growth15|Scheduled quiet hours protect family time between intense debates.
SocialMediaCompany|AppealPanels|Appeal Panels|TaxDiscontent-14 Research11 Industry-15 HighTrust:Happiness5|Members can ask an independent group to reconsider a contested decision.
PodcastFederation|HostAppointments|Host Appointments|Influence16 Research12 Growth-14|A host studies the records of prospective guests before arranging an interview.|host|1|Appointing a host
PodcastFederation|EpisodeIndex|Episode Index|Storage16 Influence11 Trade-15 Milestone:Research16|An indexed conversation gives researchers a record of competing views.|episodes|After an episode is recorded
PodcastFederation|GuestIntroductions|Guest Introductions|Training15 Growth12 Industry-15 TeachingStaff:Influence15|Local tutors help listeners understand each guest's work.
PodcastFederation|RegionalInterviews|Regional Interviews|March17 Scouting12 Industry-14 Veterans:Research15|Interviewers visit former officials and service members where they live.
PodcastFederation|PublicQuestions|Public Questions|TaxDiscontent-13 Happiness5 Trade-15 LowTrust:Influence16|Residents nominate questions for the next conversation with an official.
PodcastFederation|ListeningRooms|Listening Rooms|CivicBuilding16 Happiness5 Storage-15 Displaced:Growth15|Community rooms welcome households unable to follow a programme at home.
PodcastFederation|EquipmentSharing|Equipment Sharing|Repairs17 Materials11 Trade-14 Tools:Industry15|Small programmes share equipment maintenance between sessions.
PodcastFederation|SponsorNotices|Sponsor Notices|Trade16 Storage12 Influence-15 CommercialStaff:Hauling15|Local sponsors announce supplies and delivery times between interviews.
IndependentPressRepublic|EditorialCharters|Editorial Charters|Research17 TaxDiscontent-12 Influence-14|A charter separates editorial decisions from the interests of patrons.|paper|1|Chartering an independent paper
IndependentPressRepublic|SubscriptionEditions|Subscription Editions|Trade16 Growth12 Materials-15 Milestone:Influence16|A published edition gives prospective subscribers a chance to judge the paper.|editions|After an edition is published
IndependentPressRepublic|PublicAccountsDesk|Public Accounts Desk|Storage16 Research12 Industry-14 LowTrust:TaxDiscontent-15|Readers can compare the publication's finances with its editorial decisions.
IndependentPressRepublic|NeighbourSubscriptions|Neighbour Subscriptions|Happiness5 Growth12 Trade-14 LowReserves:Recovery15|Residents share subscriptions with households facing a temporary shortage.
IndependentPressRepublic|FreelanceColumns|Freelance Columns|Influence16 Research11 Growth-14 TeachingStaff:Training15|Independent authors guide trainees through the work of writing a column.
IndependentPressRepublic|PaperCooperatives|Paper Cooperatives|Materials16 Storage12 Trade-15 Textiles:Industry16|Editors share recycled fibre and paper supplies between editions.
IndependentPressRepublic|ReaderAssemblies|Reader Assemblies|Happiness5 Influence12 Research-16 HighTrust:Growth15|Subscribers elect representatives to question publication policy.
IndependentPressRepublic|IndependentDistribution|Independent Distribution|March17 Hauling10 Industry-14 CapitalLost:Influence16|Local delivery routes keep editions circulating if the main office closes.
SportsBroadcastingNetwork|CoverageBids|Coverage Bids|Trade16 Influence12 Research-16|Producers reserve a place at an event before confirming presenters.|rights|1|Bidding for coverage rights
SportsBroadcastingNetwork|EventArchives|Event Archives|Storage17 Research11 Trade-14 Milestone:Influence16|Completed coverage gives organisers a record to use in future negotiations.|events|After an event is covered
SportsBroadcastingNetwork|SpecialistCommentators|Specialist Commentators|Training16 Influence11 Industry-15 Veterans:Research15|Former competitors explain the decisions that shaped each event.
SportsBroadcastingNetwork|FieldPositions|Field Positions|Scouting16 March12 Materials-14 Tools:Hauling15|Crews compare viewpoints before moving equipment to a venue.
SportsBroadcastingNetwork|SubscriberClubs|Subscriber Clubs|Growth15 Happiness5 Trade-14 Displaced:Influence15|Local viewing groups invite supporters who recently moved districts.
SportsBroadcastingNetwork|SharedScreens|Shared Screens|CivicBuilding16 Trade12 Materials-15 Fuel:Happiness6|Powered public venues admit residents without private access.
SportsBroadcastingNetwork|ReplaySessions|Replay Sessions|Research16 Training13 Influence-15 TeachingStaff:Recovery15|Coaches review key moments with competitors during recovery.
SportsBroadcastingNetwork|AwayCoverage|Away Coverage|Sailing16 Influence12 Storage-15 CommercialStaff:Trade15|Visiting reporters travel with merchants to cover distant events.
EducationalBroadcastingUnion|LessonCommissions|Lesson Commissions|Research16 Training12 Trade-16|Teachers prepare a shared lesson for residents beyond normal school routes.|class|1|Commissioning a lesson
EducationalBroadcastingUnion|RemoteLessons|Remote Lessons|Growth16 Influence11 Materials-15 Milestone:Research16|A lesson received in an underserved district brings new contributors to local study.|lessons|After a lesson is delivered
EducationalBroadcastingUnion|TeacherFeedback|Teacher Feedback|Training16 Happiness5 Industry-14 TeachingStaff:Research15|Local teachers collect questions for the next programme.
EducationalBroadcastingUnion|PrintedSupplements|Printed Supplements|Materials15 Research12 Trade-16 Textiles:Storage14|Learners keep printed exercises between scheduled lessons.
EducationalBroadcastingUnion|TravellingDemonstrators|Travelling Demonstrators|March16 Scouting12 Trade-16 Displaced:Growth15|Tutors repeat practical demonstrations for families who missed the broadcast.
EducationalBroadcastingUnion|ClassroomRelays|Classroom Relays|CivicBuilding16 Hauling12 Research-14 Fuel:Training15|Coordinated venues pass a lesson between distant groups.
EducationalBroadcastingUnion|EquipmentLoans|Equipment Loans|Repairs16 Storage12 Trade-16 Tools:Industry15|Shared demonstration equipment returns to a central repair bench.
EducationalBroadcastingUnion|AdultStudyHours|Adult Study Hours|Happiness5 Growth11 Trade-16 LowReserves:Training15|Households working long hours can attend a second lesson without an extra fee.
LocalMediaCooperative|TownBureaux|Town Bureaux|CivicBuilding17 Research11 Trade-15|Local editors establish a reporting desk beside each participating council.|local|1|Opening a local bureau
LocalMediaCooperative|DistrictReports|District Reports|Influence16 Happiness5 Industry-15 Milestone:Research16|A completed report gives other districts a record of local priorities.|reports|After a report is filed
LocalMediaCooperative|RotatingEditors|Rotating Editors|Training16 Influence11 Trade-15 LowTrust:Happiness5|Different neighbourhoods take turns setting the lead subject.
LocalMediaCooperative|MarketCorrespondence|Market Correspondence|Trade16 Scouting12 Industry-15 CommercialStaff:Hauling15|Agents check which market deliveries reached the intended district.
LocalMediaCooperative|PublicMeetingNotes|Public Meeting Notes|Storage16 TaxDiscontent-12 Materials-14 TeachingStaff:Research15|Teachers help residents preserve and compare council proceedings.
LocalMediaCooperative|RovingJournalists|Roving Journalists|March17 Research10 Growth-15 Displaced:Recovery15|Reporters record the experiences of households settling in unfamiliar districts.
LocalMediaCooperative|PrintingShares|Printing Shares|Industry16 Trade11 Materials-15 Tools:Storage15|Neighbouring bureaux share equipment and distribute surplus copies.
LocalMediaCooperative|LocalNotices|Local Notices|Happiness5 Influence12 Trade-16 HighTrust:Growth15|Residents post events and vacancies through their own reporting office.
PublicInformationBureau|InformationOffices|Information Offices|CivicBuilding16 Training12 Materials-14|A public desk coordinates briefings before the next emergency.|office|1|Opening an information bureau
PublicInformationBureau|IssuedAdvisories|Issued Advisories|Influence17 Recovery12 Industry-15 Milestone:Happiness5|A completed advisory gives residents a common account of urgent conditions.|advisories|After an advisory is issued
PublicInformationBureau|ShelterDirectories|Shelter Directories|Storage16 Scouting12 Trade-14 Displaced:Housebuilding16|Teams map available shelter and identify districts needing additional rooms.
PublicInformationBureau|FieldMessengers|Field Messengers|March17 Hauling10 Research-15 CapitalLost:Influence16|Runners carry official notices between surviving district offices.
PublicInformationBureau|ReliefBulletins|Relief Bulletins|Food16 Recovery11 Trade-15 ShortMeals:Hauling16|Carriers learn which communities need the next delivery of essential food.
PublicInformationBureau|ConfirmedUpdates|Confirmed Updates|Research16 TaxDiscontent-11 Trade-15 LowTrust:Influence15|Officials cross-check public statements with the latest district records.
PublicInformationBureau|BackupEquipment|Backup Equipment|Repairs17 Materials12 Growth-15 Tools:Recovery15|Technicians maintain reserve equipment for emergencies.
PublicInformationBureau|AssemblyPointMaps|Assembly Point Maps|Roadworks16 Scouting11 Timber-14 Veterans:March15|Former patrol members mark approach routes to public gathering points.
HistoricalChronicleSociety|ChronicleFoundations|Chronicle Foundations|Storage17 Research12 Trade-15|Curators establish a record of dates and sources before assembling the first history.|chronicle|1|Establishing the chronicle
HistoricalChronicleSociety|HistoricalVolumes|Historical Volumes|Influence16 Happiness5 Materials-14 Milestone:Research16|A completed history gives later authors a record to compare with new evidence.|histories|After a history is completed
HistoricalChronicleSociety|WitnessRegisters|Witness Registers|Storage16 Recovery12 Trade-16 Veterans:Influence15|Former service members preserve the local context of recorded campaigns.
HistoricalChronicleSociety|ComparativeSeminars|Comparative Seminars|Research17 Training11 Industry-14 TeachingStaff:Happiness5|Readers compare different accounts of the same public event.
HistoricalChronicleSociety|RegionalCopies|Regional Copies|Hauling16 Growth11 Storage-15 CapitalLost:Recovery16|Independent copies keep national history accessible after a political crisis.
HistoricalChronicleSociety|PublicCollections|Public Collections|CivicBuilding16 Influence11 Materials-15 CommercialStaff:Trade16|Collectors bring local records to a public reading hall.
HistoricalChronicleSociety|RestorationTables|Restoration Tables|Repairs17 Research12 Industry-15 Tools:Materials15|Curators restore surviving documents and prepare them for long storage.
HistoricalChronicleSociety|FamilyHistories|Family Histories|Growth16 Happiness5 Research-14 Displaced:Influence15|Displaced residents contribute local records to the national chronicle.
""";
}
