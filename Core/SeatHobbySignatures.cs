namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterHobbySignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.AntKeepingSociety].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.RockClimbingClub].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.AquariumFederation].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.BirdwatchingSociety].PairBonus.Add(NationEffect.Scouting, 0.11f);
        Governments[Government.GardeningClub].PairBonus.Add(NationEffect.Harvest, 0.11f);
        Governments[Government.ModelRailwaySociety].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.AstronomyClub].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.HikingFederation].PairBonus.Add(NationEffect.March, 0.11f);
        Governments[Government.HistoricalReenactmentSociety].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.CollectorsRepublic].PairBonus.Add(NationEffect.Storage, 0.11f);
        Governments[Government.CampingCommonwealth].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.FishingClub].PairBonus.Add(NationEffect.Scouting, 0.11f);
        Governments[Government.CookingSociety].PairBonus.Add(NationEffect.Food, 0.11f);
        Governments[Government.PhotographyClub].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.BoardGameSociety].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.BookClubRepublic].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.CatLoversRepublic].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.DogTrainingFederation].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.FitnessRepublic].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.HobbyWorkshopGuild].PairBonus.Add(NationEffect.Industry, 0.11f);
        ReadSignatureGroup(additions,HobbySignatures);
    }

    private const string HobbySignatures = """
AntKeepingSociety|ColonyClassrooms|Colony Classrooms|Research13 CivicBuilding14 Trade-15 TeachingStaff:Training15|Teachers reserve a room for observing a simulated colony.|colony|1|Opening a colony classroom
AntKeepingSociety|CalmDisplays|Calm Displays|Recovery13 Training14 Industry-15 Milestone:Happiness5|A calm exhibition gives visitors time to watch.|displays|After a colony display is completed
AntKeepingSociety|ObservationTubes|Observation Tubes|Industry13 Repairs14 Timber-15 Tools:Research16|Makers repair the classroom's viewing equipment.
AntKeepingSociety|VolunteerGuides|Volunteer Guides|Training13 March14 Storage-15 Early:Influence15|Guides introduce visitors to the display.
AntKeepingSociety|QuietVisitorHours|Quiet Visitor Hours|Happiness4 Recovery14 Trade-15 FullMeals:Growth16|Small groups share the room between lessons.
AntKeepingSociety|KeeperDiaries|Keeper Diaries|Research13 Storage14 Growth-15 LowTrust:Influence16|Keepers display their daily observations for public review.
AntKeepingSociety|ColonyArtStudies|Colony Art Studies|Influence13 Training14 Materials-15 TeachingStaff:Research15|Students draw what they observe in the enclosure.
AntKeepingSociety|ProtectiveDisplayStands|Protective Display Stands|Construction13 Materials14 Hauling-15 Tools:Repairs15|Stable fittings protect the display during visits.
RockClimbingClub|CliffAccessCharters|Cliff Access Charters|Scouting13 Influence14 Timber-15|Climbers agree with local residents on access to natural rock.|climb|1|Chartering the climbing community
RockClimbingClub|ClimbingPartners|Climbing Partners|Training13 Recovery14 Trade-15 Milestone:Scouting16|Completed ascents help guides prepare the next approach.|ascents|After a climb is completed
RockClimbingClub|ApproachTrails|Approach Trails|Roadworks13 March14 Storage-15 Early:Foraging15|Volunteers improve the walk to the rock face.
RockClimbingClub|GearExchanges|Gear Exchanges|Storage13 Repairs14 Growth-15 Textiles:Materials16|Climbers check borrowed equipment before returning it.
RockClimbingClub|RestingLedges|Resting Ledges|Recovery13 Happiness4 Materials-15 Veterans:Training15|Experienced climbers explain how to manage effort.
RockClimbingClub|AccessStewards|Access Stewards|Influence13 March14 Quarrying-15 LowTrust:TaxDiscontent-15|Stewards protect routes where several groups share the rock.
RockClimbingClub|RouteSketches|Route Sketches|Research13 Scouting14 Industry-15 TeachingStaff:Training16|Visitors contribute drawings of the routes they tried.
RockClimbingClub|VisitorShelters|Visitor Shelters|Housebuilding13 Growth14 Timber-15 Displaced:Recovery16|Residents maintain modest lodgings near the club.
AquariumFederation|AquaticHabitatBoards|Aquatic Habitat Boards|Research13 CivicBuilding14 Storage-15|Keepers set welfare limits before displaying aquatic life.|aquarium|1|Founding the habitat federation
AquariumFederation|HealthyExhibits|Healthy Exhibits|Training13 Growth14 Industry-15 Milestone:Happiness5|A successful habitat gives visitors a lesson in care.|habitats|After a habitat meets its standards
AquariumFederation|FilterFitters|Filter Fitters|Repairs13 Industry14 Trade-15 Tools:Materials16|Workshop crews service the pumps between visits.
AquariumFederation|WaterTestingDays|Water Testing Days|Research13 Recovery14 Growth-15 TeachingStaff:Training16|Students compare conditions in separate displays.
AquariumFederation|FeedingRotations|Feeding Rotations|Storage13 Food14 Hauling-15 ShortMeals:Foraging16|Keepers plan feed separately from household meals.
AquariumFederation|SmallViewingGroups|Small Viewing Groups|Happiness4 Influence14 Trade-15 LowTrust:Research15|Guides keep visitor numbers within the agreed limit.
AquariumFederation|SharedTanks|Shared Tanks|CivicBuilding13 Materials14 Timber-15 LowReserves:Repairs16|Member displays share spare equipment and fittings.
AquariumFederation|AquariumHosts|Aquarium Hosts|Trade13 Training14 Research-15 CommercialStaff:Influence16|Hosts show visiting families how the exhibits are maintained.
BirdwatchingSociety|BirdwatchingRegisters|Birdwatching Registers|Scouting13 Research14 Hauling-15|Observers agree which features distinguish a reliable sighting.|bird|1|Establishing an observation society
BirdwatchingSociety|SeasonalSightings|Seasonal Sightings|Training13 March14 Food-15 Milestone:Research16|A recorded sighting guides the next seasonal walk.|sightings|After a sighting is recorded
BirdwatchingSociety|WoodlandHides|Woodland Hides|Construction13 Foraging14 Timber-15 Tools:Repairs16|Watchers maintain shelters away from nesting sites.
BirdwatchingSociety|MigratoryMaps|Migratory Maps|Research13 Sailing14 Storage-15 Early:Scouting16|Coastal observers compare the routes of returning birds.
BirdwatchingSociety|DawnWalks|Dawn Walks|March13 Happiness4 Industry-15 FullMeals:Recovery16|Small groups gather before the working day begins.
BirdwatchingSociety|FieldIdentificationClasses|Field Identification Classes|Training13 Scouting14 Trade-15 TeachingStaff:Research16|Older observers teach newcomers to distinguish similar birds.
BirdwatchingSociety|SightingExchanges|Sighting Exchanges|Influence13 March14 Growth-15 CommercialStaff:Trade16|Travellers confirm reports from other districts.
BirdwatchingSociety|LensCases|Lens Cases|Storage13 Materials14 Research-15 LowReserves:Repairs16|Observers repair cases before replacing scarce equipment.
GardeningClub|GardenPrizeCommittees|Garden Prize Committees|Harvest13 Influence14 Trade-15|Volunteers agree how competing plots will be judged.|garden|1|Opening community garden prizes
GardeningClub|PrizePlantings|Prize Plantings|Growth13 Happiness4 Materials-15 Milestone:Harvest16|The winning plot provides examples for neighbouring growers.|prizes|After a garden prize is awarded
GardeningClub|SeedSwaps|Seed Swaps|Food13 Storage14 Trade-15 ShortMeals:FarmBuilding16|Gardeners exchange spare seed before a difficult season.
GardeningClub|SpadeLibraries|Spade Libraries|Repairs13 Training14 Timber-15 Tools:Harvest16|New growers borrow tools and learn their care.
GardeningClub|NeighbouringBorders|Neighbouring Borders|FarmBuilding13 CivicBuilding14 Growth-15 Displaced:Happiness5|Adjacent plots share a path for public viewing.
GardeningClub|PlotJournals|Plot Journals|Research13 Harvest14 Storage-15 TeachingStaff:Training15|Students compare watering schedules from different gardens.
GardeningClub|FlowerDays|Flower Days|Trade13 Happiness4 Industry-15 FullMeals:Influence15|Visitors bring local produce to the garden festival.
GardeningClub|RaisedBeds|Raised Beds|Materials13 FarmBuilding14 Timber-15 LowReserves:Recovery16|Crews reuse old boards for accessible planting beds.
ModelRailwaySociety|ScaleRailwayClubs|Scale Railway Clubs|Research13 Industry14 Timber-15|Members choose a scale for modelling existing lines.|model|1|Chartering a model railway society
ModelRailwaySociety|FinishedLayouts|Finished Layouts|Training13 Storage14 March-15 Milestone:Influence16|A completed layout gives the public a view of the real route.|layouts|After a layout is completed
ModelRailwaySociety|MiniatureBridges|Miniature Bridges|Construction13 Repairs14 Hauling-15 Tools:Materials16|Builders reproduce the spans between stations.
ModelRailwaySociety|StationModels|Station Models|CivicBuilding13 Trade14 Timber-15 TeachingStaff:Research16|Students compare model station plans with working buildings.
ModelRailwaySociety|TrackMeasurements|Track Measurements|Scouting13 Roadworks14 Industry-15 Early:March15|Members measure the distance between endpoints.
ModelRailwaySociety|SpareWheelCastings|Spare Wheel Castings|Repairs13 IronMining14 Growth-15 Steel:Industry15|Fitters keep miniature rolling stock in working order.
ModelRailwaySociety|ModelTimberYards|Model Timber Yards|Timber13 Storage14 Trade-15 LowReserves:Materials16|Small offcuts supply the next model landscape.
ModelRailwaySociety|PublicLayoutDays|Public Layout Days|Happiness4 Influence14 Research-15 CommercialStaff:Trade16|Visitors gather for demonstrations of the completed route.
AstronomyClub|SkyClubFounders|Sky Club Founders|Research13 Training14 Timber-15|Residents agree how to stage a public observation night.|stars|1|Founding a public sky club
AstronomyClub|ObservationScores|Observation Scores|Scouting13 Influence14 Industry-15 Milestone:Research16|Recorded scores help observers compare different nights.|observations|After an observation is recorded
AstronomyClub|ObserversStarCharts|Observers Star Charts|Storage13 Training14 Growth-15 TeachingStaff:Scouting16|Tutors preserve marked charts for later sessions.
AstronomyClub|DarkViewingFields|Dark Viewing Fields|Recovery13 Happiness4 Trade-15 FullMeals:Growth16|Visitors rest outdoors while waiting for darkness.
AstronomyClub|PublicLenses|Public Lenses|Industry13 Research14 Materials-15 Tools:Repairs16|Makers maintain shared viewing equipment.
AstronomyClub|NightApproachPaths|Night Approach Paths|Roadworks13 March14 Timber-15 Early:Scouting16|Guides keep the walk to each observation point clear.
AstronomyClub|SkyCompetitionHosts|Sky Competition Hosts|Influence13 Trade14 Food-15 CommercialStaff:Hauling15|Hosts arrange supplies for long observing contests.
AstronomyClub|StarDiaryLessons|Star Diary Lessons|Training14 Research14 Industry-15 LowTrust:Influence15|Observers publish their methods alongside winning scores.
HikingFederation|ScenicTrailCharters|Scenic Trail Charters|Scouting13 Roadworks14 Timber-15|Hikers record the route between two visitor sites.|trail|1|Chartering scenic trails
HikingFederation|FinishedHikes|Finished Hikes|Recovery13 Training14 March-15 Milestone:Happiness5|Returning walkers help the next group set a manageable pace.|hikes|After a hike is completed
HikingFederation|TrailMarkers|Trail Markers|March13 Construction14 Materials-15 Tools:Repairs16|Workers renew signs at confusing junctions.
HikingFederation|HikingHosts|Hiking Hosts|Housebuilding13 Recovery14 Trade-15 Displaced:Influence16|Trail lodges keep spare rooms for unexpected arrivals.
HikingFederation|LocalWalkMaps|Local Walk Maps|Research13 Foraging14 Industry-15 Early:Scouting16|Guides identify useful landmarks beside the path.
HikingFederation|PackedLunchClubs|Packed Lunch Clubs|Food13 Hauling14 Storage-15 ShortMeals:Recovery16|Families share provisions before longer walks.
HikingFederation|VolunteerPathCrews|Volunteer Path Crews|Repairs13 March14 Research-15 Veterans:Roadworks16|Experienced walkers repair worn sections after each season.
HikingFederation|TrailheadMarkets|Trailhead Markets|Trade13 Growth14 Industry-15 CommercialStaff:Hauling16|Local sellers deliver supplies to the starting point.
HistoricalReenactmentSociety|LivingHistoryTroupes|Living History Troupes|Training13 Influence14 Trade-15|Performers select an event witnessed by their community.|play|1|Founding a living history troupe
HistoricalReenactmentSociety|StagedTestimony|Staged Testimony|Research13 Happiness4 Storage-15 Milestone:Influence15|An original performance gives witnesses a chance to respond.|shows|After a performance succeeds
HistoricalReenactmentSociety|CostumeRecords|Costume Records|Storage13 Research14 Growth-15 Textiles:Trade16|Tailors compare surviving accounts of local dress.
HistoricalReenactmentSociety|HistoricalProps|Historical Props|Industry13 Materials14 Timber-15 Tools:Repairs15|Makers adapt existing equipment for stage use.
HistoricalReenactmentSociety|WitnessRehearsals|Witness Rehearsals|Recovery14 Training14 Industry-15 Veterans:Influence16|Witnesses guide volunteers through remembered events.
HistoricalReenactmentSociety|PerformanceHalls|Performance Halls|CivicBuilding13 Happiness4 Growth-15 Displaced:Recovery15|Residents prepare rooms for visitors from former homes.
HistoricalReenactmentSociety|DistrictTours|District Tours|March13 Trade14 Storage-15 CommercialStaff:Hauling16|The troupe takes local stories to neighbouring towns.
HistoricalReenactmentSociety|AnnotatedScripts|Annotated Scripts|Research13 Training14 March-15 TeachingStaff:Influence16|Students distinguish remembered details from dramatic invention.
CollectorsRepublic|SpecialistCollections|Specialist Collections|Storage13 Industry14 Trade-15|Collectors select a material for the first display.|collection|1|Funding a specialist collection
CollectorsRepublic|ExhibitionExchanges|Exhibition Exchanges|Trade13 Training14 Materials-15 Milestone:Research16|An exhibit lets visitors compare the work of different makers.|exhibits|After an exhibit is completed
CollectorsRepublic|MaterialCatalogues|Material Catalogues|Research13 Materials14 Growth-15 TeachingStaff:Training16|Readers compare the origin of each object.
CollectorsRepublic|TravellingCases|Travelling Cases|Hauling13 Repairs14 Timber-15 Tools:Storage16|Carriers restore protective fittings between exhibitions.
CollectorsRepublic|ExhibitLoans|Exhibit Loans|Influence13 Trade14 Industry-15 LowTrust:Happiness5|Collectors publish the terms of temporary loans.
CollectorsRepublic|SpecialistCurators|Specialist Curators|Training13 Recovery14 Scouting-15 IndustrialStaff:Research16|Experienced makers explain the details of their craft.
CollectorsRepublic|SmallObjectRooms|Small Object Rooms|CivicBuilding13 Storage14 Trade-15 LowReserves:Materials16|Exhibitors share display space when supplies are limited.
CollectorsRepublic|ExchangeReceptions|Exchange Receptions|Happiness4 Growth14 Storage-15 CommercialStaff:Influence16|Visiting collectors meet residents after the exchange.
CampingCommonwealth|SeasonalCampRegisters|Seasonal Camp Registers|Scouting13 Storage14 Industry-15|Hosts reserve gathering places before each season.|camp|1|Registering seasonal camps
CampingCommonwealth|ReturnedCampers|Returned Campers|March13 Recovery14 Growth-15 Milestone:Happiness5|A successful camp encourages neighbours to join the next outing.|camps|After a camp is completed
CampingCommonwealth|CampFirewood|Camp Firewood|Timber13 Hauling14 Trade-15 Fuel:Recovery16|Crews collect supplies before leaving the settlement.
CampingCommonwealth|TentRepairs|Tent Repairs|Repairs13 Materials14 Industry-15 Textiles:Storage16|Campers patch worn equipment for the next season.
CampingCommonwealth|WoodlandWalks|Woodland Walks|Foraging13 Training14 March-15 Early:Scouting16|Guides teach visitors about local plants.
CampingCommonwealth|CommonCampMeals|Common Camp Meals|Food13 Happiness4 Storage-15 ShortMeals:Hauling16|Households pool provisions for longer stays.
CampingCommonwealth|QuietCampsites|Quiet Campsites|Recovery13 Scouting14 Timber-15 LowTrust:Influence16|Visitors agree which woodland areas to leave undisturbed.
CampingCommonwealth|ReturnShuttles|Return Shuttles|Hauling13 March14 Research-15 CommercialStaff:Trade15|Carriers help groups bring their equipment home.
FishingClub|FishingClubCharters|Fishing Club Charters|Scouting13 Sailing14 Trade-15|Organisers choose a venue for a non-harvest contest.|fish|1|Chartering a sustainable fishing club
FishingClub|DerbyScores|Derby Scores|Happiness4 Training14 March-15 Milestone:Influence16|Recorded results give new competitors a goal.|derbies|After a fishing derby is completed
FishingClub|WatersideGuides|Waterside Guides|Foraging13 Research14 Timber-15 TeachingStaff:Scouting16|Volunteers explain local habitats before events.
FishingClub|AnglingTimetables|Angling Timetables|Recovery13 March14 Trade-15 FullMeals:Growth16|Short sessions leave time for rest between contests.
FishingClub|TackleExchanges|Tackle Exchanges|Storage13 Repairs14 Research-15 Tools:Materials16|Competitors share and mend their equipment.
FishingClub|RiverbankAccess|Riverbank Access|Roadworks13 CivicBuilding14 Quarrying-15 Early:March15|The club keeps paths clear for visiting families.
FishingClub|DerbyMarshals|Derby Marshals|Influence13 Training14 Industry-15 LowTrust:Happiness5|Observers explain scoring rules before each round.
FishingClub|ShoreStalls|Shore Stalls|Trade13 Food14 March-15 CommercialStaff:Hauling16|Local cooks supply visitors independently of the catch.
CookingSociety|RecipeRegisters|Recipe Registers|Food13 Research14 Hauling-15|Households contribute a recipe to the common book.|recipe|1|Chartering a recipe exchange
CookingSociety|SharedFeasts|Shared Feasts|Happiness4 Recovery14 Storage-15 Milestone:Influence15|A shared meal brings a family tradition into public life.|feasts|After a feast is served
CookingSociety|GuestCooks|Guest Cooks|Training13 Growth14 Trade-15 Displaced:Food16|Arriving residents teach recipes from former homes.
CookingSociety|SeasonalMenus|Seasonal Menus|Harvest13 Trade14 Industry-15 FullMeals:Happiness5|Growers plan shared meals around ripe crops.
CookingSociety|SmallPantryClubs|Small Pantry Clubs|Storage13 Materials14 March-15 ShortMeals:Foraging15|Cooks combine small supplies into a common meal.
CookingSociety|KitchenFittings|Kitchen Fittings|Repairs13 CivicBuilding14 Timber-15 Tools:Industry16|Crews maintain public rooms used by visiting cooks.
CookingSociety|RecipeLessons|Recipe Lessons|Training13 Research14 Growth-15 TeachingStaff:Food16|Students adapt household methods for larger groups.
CookingSociety|DeliveryBaskets|Delivery Baskets|Hauling13 Trade14 Storage-15 CommercialStaff:Recovery15|Neighbours bring portions to people unable to attend.
PhotographyClub|LandscapeAlbums|Landscape Albums|Scouting13 Storage14 Trade-15|Organisers prepare an album for regional themes.|photo|1|Founding the landscape album
PhotographyClub|SelectedPictures|Selected Pictures|Research13 Influence14 Industry-15 Milestone:Happiness5|A finished picture gives residents a new view of familiar ground.|pictures|After a photograph is completed
PhotographyClub|FieldPhotographers|Field Photographers|March13 Scouting14 Storage-15 Early:Roadworks16|Volunteers walk beyond the usual routes to find compositions.
PhotographyClub|LensRepairs|Lens Repairs|Repairs13 Industry14 Materials-15 Tools:Research16|Members maintain shared viewing equipment.
PhotographyClub|SeasonalLandscapes|Seasonal Landscapes|Foraging13 Research14 Growth-15 FullMeals:Recovery15|Observers return to woodland scenes in different seasons.
PhotographyClub|PublicPrints|Public Prints|Trade13 CivicBuilding14 Timber-15 CommercialStaff:Influence15|Community halls display small editions for sale.
PhotographyClub|CaptionClasses|Caption Classes|Training13 Influence14 Storage-15 TeachingStaff:Research16|Students identify landmarks and explain their history.
PhotographyClub|MobileExhibitions|Mobile Exhibitions|Hauling13 Recovery14 Trade-15 Displaced:Happiness5|The album travels to communities without a gallery.
BoardGameSociety|BoardGameLeagues|Board Game Leagues|Training13 Research14 Trade-15|Players agree on the rules for a local league.|board|1|Founding a board game league
BoardGameSociety|RecordedGames|Recorded Games|Happiness4 Influence14 Industry-15 Milestone:Training15|A finished game supplies examples for practice.|games|After a game is played
BoardGameSociety|CounterCarvers|Counter Carvers|Timber13 Industry14 March-15 Tools:Repairs16|Makers prepare durable sets of playing pieces.
BoardGameSociety|PracticeOpenings|Practice Openings|Research14 Recovery14 Growth-15 TeachingStaff:Training15|Players compare their first moves after each match.
BoardGameSociety|GameNightHosts|Game Night Hosts|CivicBuilding13 Happiness4 Trade-15 FullMeals:Growth15|Hosts reserve a common room for local rivals.
BoardGameSociety|TravellingBoards|Travelling Boards|March13 Storage14 Timber-15 Displaced:Recovery16|Small sets let players continue a league between homes.
BoardGameSociety|LeagueTables|League Tables|Influence14 Training14 Materials-15 LowTrust:Research15|Organisers publish records of wins and losses.
BoardGameSociety|PlayingPieceMarkets|Playing Piece Markets|Trade13 Industry14 Hauling-15 CommercialStaff:Materials16|Local artisans exchange original game sets.
BookClubRepublic|ReadingCircles|Reading Circles|Training13 Storage14 Industry-15|Readers choose the first title in a collective programme.|reading|1|Chartering a reading circle
BookClubRepublic|DebateRecords|Debate Records|Research13 Influence14 Timber-15 Milestone:Training16|The completed debate gives new readers contrasting interpretations.|debates|After a debate is completed
BookClubRepublic|BorrowedVolumes|Borrowed Volumes|Storage13 Growth14 March-15 LowReserves:Materials15|Families share limited copies between meetings.
BookClubRepublic|VisitingReaders|Visiting Readers|March13 Recovery14 Storage-15 Displaced:Happiness5|Volunteers read aloud to residents between homes.
BookClubRepublic|DisputedEndings|Disputed Endings|Happiness4 Research14 Industry-15 LowTrust:Influence16|The circle makes room for conflicting views.
BookClubRepublic|LocalEditions|Local Editions|Industry13 Trade14 Timber-15 Tools:Storage16|Makers prepare durable copies of selected texts.
BookClubRepublic|PublicBookRooms|Public Book Rooms|CivicBuilding13 Training14 Food-15 TeachingStaff:Research15|Teachers host discussions outside ordinary lessons.
BookClubRepublic|ReadersPicnics|Readers Picnics|Food13 Happiness4 Trade-15 FullMeals:Growth16|Families share meals during longer discussions.
CatLoversRepublic|ShelterRegisters|Shelter Registers|Recovery13 CivicBuilding14 Storage-15|Volunteers prepare a place for one simulated cat at a time.|shelter|1|Founding a municipal cat shelter
CatLoversRepublic|AdoptionLetters|Adoption Letters|Happiness4 Growth14 Industry-15 Milestone:Influence16|An adoption gives future hosts a household to consult.|adoptions|After a cat is adopted
CatLoversRepublic|QuietCatRooms|Quiet Cat Rooms|Housebuilding13 Recovery14 Hauling-15 Displaced:Happiness5|Hosts prepare quiet space for a new companion.
CatLoversRepublic|BeddingMakers|Bedding Makers|Industry13 Materials14 Trade-15 Textiles:Storage16|Volunteers sew reusable bedding between placements.
CatLoversRepublic|CareLessons|Care Lessons|Training13 Research14 Storage-15 TeachingStaff:Recovery16|Keepers show prospective hosts how to recognise distress.
CatLoversRepublic|AdoptionVisits|Adoption Visits|March13 Influence14 Timber-15 LowTrust:Growth16|Visitors check that homes are ready for a companion.
CatLoversRepublic|ShelterSupplies|Shelter Supplies|Storage13 Food14 Trade-15 ShortMeals:Hauling16|Carers reserve supplies for animals awaiting adoption.
CatLoversRepublic|ScratchPostRepairs|Scratch Post Repairs|Repairs13 Timber14 Research-15 Tools:Materials16|Makers restore worn furniture between stays.
DogTrainingFederation|CompanionInstructors|Companion Instructors|Training13 Recovery14 Storage-15|Volunteer instructors prepare suitable assistance tasks.|training|1|Establishing companion training
DogTrainingFederation|TrainedCompanions|Trained Companions|Growth13 Influence14 Trade-15 Milestone:Happiness5|A trained companion gives residents confidence in the programme.|companions|After a companion completes training
DogTrainingFederation|PatientHandlers|Patient Handlers|Recovery14 Training14 March-15 FullMeals:Growth15|Handlers schedule quiet rest between short sessions.
DogTrainingFederation|WalkingPairs|Walking Pairs|March13 Scouting14 Industry-15 Displaced:Recovery16|Volunteers accompany residents learning unfamiliar routes.
DogTrainingFederation|HarnessFitters|Harness Fitters|Repairs13 Industry14 Timber-15 Textiles:Materials16|Makers adjust fittings for each companion.
DogTrainingFederation|AssistanceVisits|Assistance Visits|Influence13 Happiness4 March-15 LowTrust:Training16|Residents invite handlers to demonstrate civilian tasks.
DogTrainingFederation|PracticeCourses|Practice Courses|CivicBuilding13 Materials14 Trade-15 Tools:Construction16|Crews prepare accessible spaces for supervised sessions.
DogTrainingFederation|HandlerDiaries|Handler Diaries|Research14 Storage14 Growth-15 TeachingStaff:Training15|Instructors compare the progress of different pairs.
FitnessRepublic|ExerciseGroups|Exercise Groups|Recovery14 March14 Trade-15|Hosts choose activities that volunteers can sustain.|fitness|1|Opening public exercise groups
FitnessRepublic|FinishedClasses|Finished Classes|Training13 Growth14 Research-15 Milestone:Happiness5|Participants choose the next activity after a completed class.|classes|After an exercise class is completed
FitnessRepublic|LowImpactSessions|Low Impact Sessions|Recovery13 Happiness4 Hauling-15 Veterans:Training15|Residents returning from service choose a gentler pace.
FitnessRepublic|MovementAssessments|Movement Assessments|Research13 Training14 Industry-15 TeachingStaff:Recovery16|Instructors compare individual preferences and fatigue.
FitnessRepublic|WalkingClubs|Walking Clubs|March14 Influence14 Timber-15 Early:Scouting16|Organised walks introduce residents to the district.
FitnessRepublic|ExerciseHalls|Exercise Halls|CivicBuilding13 Recovery14 Growth-15 Tools:Repairs16|Crews maintain shared exercise equipment.
FitnessRepublic|SharedRefreshments|Shared Refreshments|Food13 Happiness4 Materials-15 FullMeals:Influence15|Neighbours gather after class for a meal.
FitnessRepublic|HomeSessions|Home Sessions|Housebuilding13 Training14 Trade-15 Displaced:Recovery16|Volunteers adapt familiar exercises to small rooms.
HobbyWorkshopGuild|CraftWorkshopCharters|Craft Workshop Charters|Industry13 Training14 Research-15|Makers agree how to share tools and workspaces.|craft|1|Opening a shared workshop
HobbyWorkshopGuild|FinishedCrafts|Finished Crafts|Trade13 Influence14 March-15 Milestone:Happiness5|A completed project gives neighbours a piece to display.|projects|After a craft project is completed
HobbyWorkshopGuild|SharedTimberStores|Shared Timber Stores|Storage13 Timber14 Growth-15 LowReserves:Materials16|Craft workers retain offcuts for smaller projects.
HobbyWorkshopGuild|ToolStewardships|Tool Stewardships|Repairs13 Materials14 Trade-15 Tools:Industry16|Members take turns servicing shared equipment.
HobbyWorkshopGuild|ForgeDemonstrations|Forge Demonstrations|Training13 IronMining14 Harvest-15 Steel:Research16|Smiths demonstrate techniques to visiting makers.
HobbyWorkshopGuild|LocalCraftFairs|Local Craft Fairs|Trade13 Happiness4 Timber-15 CommercialStaff:Hauling15|Exhibitors share delivery costs for public fairs.
HobbyWorkshopGuild|WorkshopAccessHours|Workshop Access Hours|CivicBuilding13 Influence14 Industry-15 LowTrust:TaxDiscontent-15|Residents can question how workspaces are assigned.
HobbyWorkshopGuild|MakerNotebooks|Maker Notebooks|Research13 Storage14 March-15 TeachingStaff:Training16|Students document original projects for future classes.
""";
}
