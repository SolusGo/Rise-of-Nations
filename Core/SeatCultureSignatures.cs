namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterCultureSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.ArchitecturalMovement].PairBonus.Add(NationEffect.Construction, 0.12f);
        Governments[Government.SculptureGuild].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.NationalOrchestra].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.ComedyClub].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.FestivalFederation].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.TalentAgency].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.CulturalHeritageFoundation].PairBonus.Add(NationEffect.Repairs, 0.12f);
        Governments[Government.StreetArtRepublic].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.CreativeAdvertisingAgency].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.PuppeteersGuild].PairBonus.Add(NationEffect.March, 0.11f);
        Governments[Government.StorytellingLeague].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.ThemeParkCorporation].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.CulturalExportState].PairBonus.Add(NationEffect.Influence, 0.12f);
        ReadSignatureGroup(additions,CultureSignatures);
    }

    private const string CultureSignatures = """
ArchitecturalMovement|DistrictStandards|District Standards|Construction16 Research12 Trade-15|Architects compare the proportions and materials of buildings along the same street.|standards|1|Setting design standards
ArchitecturalMovement|CoherentDistricts|Coherent Districts|Influence16 CivicBuilding12 Industry-14 Milestone:Happiness5|A completed district gives residents a recognisable neighbourhood centre.|districts|After a district is completed
ArchitecturalMovement|FacadeManuals|Facade Manuals|Storage15 Training13 Construction-15 TeachingStaff:Repairs15|Apprentices use annotated drawings to restore existing street fronts.
ArchitecturalMovement|ResidentialPatterns|Residential Patterns|Housebuilding17 Materials11 Growth-15 Displaced:Construction16|Standard plans let builders repeat a proven design when families need shelter.
ArchitecturalMovement|PublicSquares|Public Squares|CivicBuilding16 Happiness5 Materials-15 CommercialStaff:Trade16|Designers leave space for gatherings and market days between public buildings.
ArchitecturalMovement|StonePalette|Stone Palette|Quarrying16 Construction12 Timber-14 Tools:Materials15|Builders select local stone to match adjoining structures.
ArchitecturalMovement|ConsultationModels|Consultation Models|Research16 Influence11 Industry-14 LowTrust:TaxDiscontent-15|Scale models let households examine proposals before crews begin.
ArchitecturalMovement|ProtectedRooflines|Protected Rooflines|Repairs16 Housebuilding12 Trade-15 Steel:Fortification15|Builders reinforce existing roofs while preserving the district silhouette.
SculptureGuild|MemorialCommissions|Memorial Commissions|Influence16 Research12 Materials-15|The guild records the public service of each proposed subject before work begins.|commission|1|Commissioning a monument
SculptureGuild|UnveilingDays|Unveiling Days|Happiness5 CivicBuilding12 Trade-16 Milestone:Influence16|The first completed statue draws residents to a public ceremony.|statues|After a statue is completed
SculptureGuild|BlockSelection|Block Selection|Quarrying17 Materials11 Industry-15 Tools:Construction14|Senior carvers examine stone for cracks before choosing a block.
SculptureGuild|FoundryCasts|Foundry Casts|Industry16 Repairs12 Timber-15 Steel:Materials16|Metalworkers recover mould fittings between public commissions.
SculptureGuild|PlinthBuilders|Plinth Builders|Construction16 Hauling12 Trade-15 Tools:CivicBuilding16|Teams lift heavy stone onto prepared supports at the chosen site.
SculptureGuild|InscriptionRegisters|Inscription Registers|Storage16 Research11 Industry-14 TeachingStaff:Influence15|Teachers preserve the names and dates engraved on public works.
SculptureGuild|PublicNominations|Public Nominations|Happiness5 TaxDiscontent-13 Research-15 LowTrust:Influence16|Residents can propose local figures alongside official nominees.
SculptureGuild|RelocationFrames|Relocation Frames|Hauling17 Repairs11 Materials-15 CapitalLost:Recovery16|Specialist crews secure vulnerable public works during a retreat.
NationalOrchestra|SeasonProgrammes|Season Programmes|Influence16 Training11 Materials-15|Directors plan rehearsal time around a complete season of original programmes.|season|1|Scheduling a concert season
NationalOrchestra|ConcertRegisters|Concert Registers|Research14 Trade12 Industry-14 Milestone:Happiness6|A completed concert provides a local record of the ensemble's work.|concerts|After a concert is performed
NationalOrchestra|SectionalTutors|Sectional Tutors|Training17 Recovery10 Trade-15 TeachingStaff:Research15|Separate rehearsal groups give each performer more time with a tutor.
NationalOrchestra|InstrumentCustodians|Instrument Custodians|Repairs17 Materials11 Storage-15 Tools:Industry16|Custodians keep shared equipment ready between rehearsals.
NationalOrchestra|TouringEnsembles|Touring Ensembles|March16 Influence12 Growth-14 CommercialStaff:Trade15|Organisers coordinate local performances with visiting merchants.
NationalOrchestra|SubscriberSeats|Subscriber Seats|Trade16 Growth10 CivicBuilding-14 Surplus:Influence15|Advance reservations help bring visiting performers to the venue.
NationalOrchestra|ConcertPlatforms|Concert Platforms|CivicBuilding16 Timber11 Materials-14 Steel:Repairs15|Builders fit adaptable platforms for groups of different sizes.
NationalOrchestra|CommunityAudiences|Community Audiences|Happiness6 Recovery10 Trade-15 Displaced:Growth15|Families settling nearby receive invitations to public performances.
ComedyClub|OpenMicrophones|Open Microphones|Happiness6 Influence10 Trade-14|The club makes time for first performances before established acts.|stage|1|Arranging an open microphone
ComedyClub|SatireReviews|Satire Reviews|Research16 Happiness5 Industry-15 Milestone:Influence16|A completed performance gives writers a chance to compare audience reaction.|shows|After a show is performed
ComedyClub|LocalObservers|Local Observers|Scouting17 Research12 Industry-15 LowTrust:Happiness5|Writers visit neighbourhood meetings to hear everyday concerns.
ComedyClub|TravellingComics|Travelling Comics|March17 Trade10 Storage-14 CommercialStaff:Influence15|Market organisers invite performers to neighbouring districts.
ComedyClub|LateShows|Late Shows|Trade16 Influence11 Recovery-14 Fuel:Happiness5|Clubs keep the lights on for audiences finishing evening work.
ComedyClub|ImprovClasses|Improv Classes|Training16 Growth11 Research-15 TeachingStaff:Happiness6|Performers learn to respond together to unscripted suggestions.
ComedyClub|CommunityHosts|Community Hosts|Growth15 Happiness5 Trade-15 Displaced:Recovery15|Local hosts welcome newcomers to share stories at a social evening.
ComedyClub|StageNotes|Stage Notes|Storage15 Research13 Materials-15 HighTrust:Influence15|Performers preserve short accounts of events that residents remember.
FestivalFederation|FestivalCalendars|Festival Calendars|Research15 Influence13 Trade-15|Host districts agree on dates before performers start travelling.|festival|1|Planning a festival
FestivalFederation|RotatingHosts|Rotating Hosts|CivicBuilding17 Growth12 Materials-15 Milestone:Trade16|A completed festival gives the next host a list of returning visitors.|festivals|After a festival is held
FestivalFederation|TravellingStalls|Travelling Stalls|Hauling16 Trade11 Timber-15 Textiles:Storage15|Merchants reuse covered stalls across several festival sites.
FestivalFederation|VolunteerKitchens|Volunteer Kitchens|Food16 Recovery12 Industry-15 ShortMeals:Hauling16|Local organisers reserve delivery time for neighbourhood kitchens.
FestivalFederation|ParadeRoutes|Parade Routes|Roadworks16 March12 Trade-15 Veterans:Scouting15|Experienced marshals plan safe routes through the host district.
FestivalFederation|BorrowedDecorations|Borrowed Decorations|Storage16 Materials12 Trade-14 LowReserves:Happiness5|Districts lend decorations to hosts with smaller budgets.
FestivalFederation|VisitingChildren|Visiting Children|Growth15 Happiness4 Research-14 TeachingStaff:Training15|Teachers invite families to demonstrate traditional crafts together.
FestivalFederation|GuestQuarters|Guest Quarters|Housebuilding16 Recovery11 Materials-15 Displaced:Happiness5|Unused accommodation can welcome displaced families after the festival.
TalentAgency|TalentAuditions|Talent Auditions|Scouting17 Research10 Trade-14|Agents compare a performer's abilities with the demands of an available role.|audition|1|Scouting performers
TalentAgency|CastingRecords|Casting Records|Storage16 Influence12 Trade-16 Milestone:Training15|A filled role gives future applicants an example to study.|roles|After a role is filled
TalentAgency|UnderstudyContracts|Understudy Contracts|Recovery16 Training12 Growth-14 Arrears:Happiness5|Alternates share work when a performer cannot meet a commitment.
TalentAgency|TouringRepresentatives|Touring Representatives|March16 Trade11 Industry-15 CommercialStaff:Influence16|Agents visit working venues to find new positions for their performers.
TalentAgency|YoungPerformersFund|Young Performers Fund|Growth16 Training11 TaxDiscontent15 LowReserves:Recovery14|An allowance helps new performers travel to supervised lessons.
TalentAgency|RehearsalRooms|Rehearsal Rooms|CivicBuilding16 Training12 Timber-14 TeachingStaff:Research16|Shared rooms give guest instructors a place to observe applicants.
TalentAgency|WardrobeAdvances|Wardrobe Advances|Materials15 Industry13 Storage-14 Textiles:Trade16|Local makers prepare garments for newly assigned performers.
TalentAgency|OpenCastingCalls|Open Casting Calls|Happiness6 Influence13 Research-14 Displaced:Growth15|Applicants can seek local work without established professional connections.
CulturalHeritageFoundation|RenovationAppeals|Renovation Appeals|Influence16 Materials11 Trade-14|Conservators invite residents to support a named historic building.|fund|1|Organising a renovation fund
CulturalHeritageFoundation|ProtectedSites|Protected Sites|Repairs17 Research12 Construction-16 Milestone:Happiness5|A completed restoration gives residents continued use of a familiar place.|conserved|After a building is conserved
CulturalHeritageFoundation|OriginalFittings|Original Fittings|Materials16 Storage12 Industry-15 Tools:Repairs16|Crews retain useful doors and fittings during major repairs.
CulturalHeritageFoundation|MasonryApprentices|Masonry Apprentices|Quarrying16 Training12 Growth-14 TeachingStaff:Construction15|Experienced masons show apprentices how to match surviving stonework.
CulturalHeritageFoundation|EmergencyBracing|Emergency Bracing|Fortification16 Recovery12 Trade-14 Steel:Repairs16|Temporary supports protect damaged heritage buildings.
CulturalHeritageFoundation|CommunityTrusteeBoards|Community Trustee Boards|TaxDiscontent-14 Happiness5 Construction-15 LowTrust:Influence15|Trustees invite residents to inspect the use of renovation funds.
CulturalHeritageFoundation|PublicHeritageRoutes|Public Heritage Routes|Roadworks17 Scouting10 Materials-15 CommercialStaff:Trade15|A signed route connects protected buildings to local markets.
CulturalHeritageFoundation|EvacuationInventories|Evacuation Inventories|Storage18 Research11 Trade-14 CapitalLost:Recovery15|Records of historic buildings stay available to returning residents.
StreetArtRepublic|WallPermits|Wall Permits|CivicBuilding15 Influence12 Trade-14|District officials open approved walls for community proposals.|mural|1|Preparing a mural permit
StreetArtRepublic|MuralDistricts|Mural Districts|Happiness6 Growth10 Materials-15 Milestone:Trade15|A finished mural gives visitors a landmark in a new district.|murals|After a mural is completed
StreetArtRepublic|NeighbourhoodPainters|Neighbourhood Painters|Training16 Happiness5 Industry-16 TeachingStaff:Research15|Local makers teach volunteers to prepare a shared surface.
StreetArtRepublic|MineralPigments|Mineral Pigments|Quarrying16 Materials12 Trade-14 Tools:Industry15|Small workshops prepare pigments from local stone.
StreetArtRepublic|CleaningCrews|Cleaning Crews|Repairs16 Recovery11 Industry-14 LowReserves:Materials15|Volunteers restore reusable panels and preserve leftover supplies.
StreetArtRepublic|CommunityVotes|Community Votes|TaxDiscontent-13 Influence12 Research-14 LowTrust:Happiness5|Residents agree on a subject before the district issues a permit.
StreetArtRepublic|PublicArtWalks|Public Art Walks|March16 Scouting11 Storage-14 CommercialStaff:Trade16|Guides link markets with neighbourhood walls on a walking route.
StreetArtRepublic|ArrivalPortraits|Arrival Portraits|Growth15 Influence11 Trade-14 Displaced:Happiness6|New households are invited to contribute to their district's next design.
CreativeAdvertisingAgency|CampaignPlanning|Campaign Planning|Research16 Trade11 Materials-15|An agency team studies the output of a real industry before proposing a campaign.|campaign|1|Planning a promotional campaign
CreativeAdvertisingAgency|ClientResults|Client Results|Influence17 Research11 Trade-15 Milestone:Industry15|A completed campaign gives manufacturers evidence of buyer interest.|campaigns|After a promotional campaign is completed
CreativeAdvertisingAgency|ProductDisplays|Product Displays|Trade17 Industry10 Storage-15 Tools:Influence16|Working samples show buyers how a product is made.
CreativeAdvertisingAgency|RegionalAgents|Regional Agents|March16 Scouting11 Growth-14 CommercialStaff:Hauling15|Representatives carry orders back from the towns they visit.
CreativeAdvertisingAgency|ClothBanners|Cloth Banners|Materials16 Influence11 Industry-15 Textiles:Trade16|Printers reuse cloth banners at successive markets.
CreativeAdvertisingAgency|TruthStandards|Truth Standards|TaxDiscontent-12 Research13 Trade-15 LowTrust:Happiness5|Customers can compare advertised promises with available stock.
CreativeAdvertisingAgency|SmallClientPool|Small Client Pool|Growth14 Happiness4 Storage-14 LowReserves:Trade16|Small suppliers share the cost of an otherwise unaffordable campaign.
CreativeAdvertisingAgency|WorkshopVisits|Workshop Visits|Training16 Influence11 Research-14 IndustrialStaff:Trade15|Manufacturers invite visiting buyers to see the production floor.
PuppeteersGuild|TroupeBookings|Troupe Bookings|March16 Training12 Trade-14|The guild assigns a travelling group to each distant settlement.|troupe|1|Booking a travelling troupe
PuppeteersGuild|RemoteShows|Remote Shows|Happiness6 Influence11 Storage-15 Milestone:Growth15|A completed visit encourages families in smaller settlements to stay.|visits|After a travelling show is completed
PuppeteersGuild|PortableTheatres|Portable Theatres|Hauling17 CivicBuilding10 Timber-14 Tools:Repairs15|Performers carry light stages that can be dismantled after a lesson.
PuppeteersGuild|CarvedFigures|Carved Figures|Timber16 Industry11 Materials-15 Textiles:Influence15|Carvers and weavers make reusable figures for travelling lessons.
PuppeteersGuild|SchoolProgrammes|School Programmes|Research16 Growth11 Trade-14 TeachingStaff:Training15|Teachers choose subjects that pupils can explore after the troupe leaves.
PuppeteersGuild|WayfindingGuides|Wayfinding Guides|Scouting16 March12 Food-14 Veterans:Recovery15|Guides mark safe stops along routes to isolated communities.
PuppeteersGuild|SharedTravelAccounts|Shared Travel Accounts|Storage16 Trade12 Industry-14 LowReserves:Hauling15|Several troupes pool transport supplies for their longest journeys.
PuppeteersGuild|ShelterPerformances|Shelter Performances|Recovery16 Happiness5 Influence-14 Displaced:Growth15|Performers bring short lessons to families waiting for homes.
StorytellingLeague|StoryCircles|Story Circles|Happiness5 Research13 Trade-14|Residents compare local memories before writing a fictional account.|story|1|Organising a story circle
StorytellingLeague|CollectedVolumes|Collected Volumes|Storage16 Influence12 Materials-15 Milestone:Research16|A finished volume gives future writers a record of earlier contributions.|volumes|After a volume is published
StorytellingLeague|RegionalNarrators|Regional Narrators|March16 Growth11 Research-14 Displaced:Influence15|New arrivals join travelling storytellers to describe the places they left.
StorytellingLeague|SharedIllustrations|Shared Illustrations|Industry16 Happiness4 Storage-14 Textiles:Materials15|Readers contribute illustrated covers made from local supplies.
StorytellingLeague|ContinuityReaders|Continuity Readers|Research16 Training11 Trade-16 TeachingStaff:Influence15|Teachers help groups reconcile conflicting drafts before publication.
StorytellingLeague|MarketReadings|Market Readings|Trade16 Influence12 Research-14 CommercialStaff:Happiness5|Merchants lend public space for readings from new chapters.
StorytellingLeague|NeighbourArchives|Neighbour Archives|Storage17 Growth11 Trade-15 CapitalLost:Recovery16|Independent copies preserve family stories away from the central archive.
StorytellingLeague|YoungAuthorsWorkshops|Young Authors Workshops|Training16 Research11 Materials-14 HighTrust:Growth15|Experienced writers help new authors turn remembered events into fiction.
ThemeParkCorporation|AttractionLicences|Attraction Licences|CivicBuilding16 Trade12 Research-15|Park planners compare available space before applying for a licence.|park|1|Obtaining a park licence
ThemeParkCorporation|VisitorSurveys|Visitor Surveys|Research16 Happiness5 Trade-15 Milestone:Influence15|A recorded visit helps planners judge which attractions draw a crowd.|visitors|After a visitor is entertained
ThemeParkCorporation|QueueMarshals|Queue Marshals|Training16 Recovery11 Industry-15 Veterans:March15|Marshals organise waiting groups around narrow approaches.
ThemeParkCorporation|RideInspectors|Ride Inspectors|Repairs17 Scouting10 Trade-15 Tools:Recovery16|Inspectors walk each attraction before guests enter.
ThemeParkCorporation|ParkTramways|Park Tramways|Hauling16 Roadworks12 Timber-15 Fuel:Growth14|Local transport crews connect distant attractions to entrances.
ThemeParkCorporation|ShadePavilions|Shade Pavilions|Recovery16 CivicBuilding12 Materials-15 Textiles:Happiness5|Covered rest areas give waiting families somewhere to sit.
ThemeParkCorporation|RefreshmentStalls|Refreshment Stalls|Food16 Trade12 Storage-14 FullMeals:Happiness5|Local vendors prepare a second service after residents have eaten.
ThemeParkCorporation|SeasonalHiring|Seasonal Hiring|Growth15 Industry12 Training-14 Displaced:Trade15|Visitors create temporary work for families settling in the district.
CulturalExportState|ExportCatalogues|Export Catalogues|Trade16 Research12 Storage-15|Representatives prepare a list of locally made works available for distribution.|catalogue|1|Preparing an export catalogue
CulturalExportState|ForeignLicences|Foreign Licences|Influence17 Trade11 Industry-15 Milestone:Research15|A signed international licence gives makers a reason to study new audiences.|exports|After an international licence is agreed
CulturalExportState|RightsRegistries|Rights Registries|Storage16 TaxDiscontent-12 Trade-14 LowTrust:Influence16|Authors can inspect the recorded terms of overseas distribution.
CulturalExportState|FestivalDelegates|Festival Delegates|March16 Influence12 Materials-14 CommercialStaff:Trade16|Representatives carry local works to events in partner settlements.
CulturalExportState|TranslationBureaux|Translation Bureaux|Research16 Training12 Growth-15 TeachingStaff:Trade15|Instructors prepare interpreters for unfamiliar cultural references.
CulturalExportState|ExportPackaging|Export Packaging|Materials16 Hauling12 Timber-15 Textiles:Storage15|Specialist wrappers protect original works on long journeys.
CulturalExportState|MaritimeDistribution|Maritime Distribution|Sailing17 Trade10 Industry-15 Fuel:Hauling15|Ship operators reserve space for consignments going to distant markets.
CulturalExportState|LocalPatronageReturns|Local Patronage Returns|Growth16 Happiness4 Trade-14 Surplus:CivicBuilding16|Public patrons direct part of a prosperous season toward new cultural spaces.
""";
}
