namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterUtopiaSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.UtopianCommonwealth].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.EgalitarianRepublic].PairBonus.Add(NationEffect.TaxDiscontent, -0.11f);
        Governments[Government.PacifistFederation].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.ScientificUtopia].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.GardenCity].PairBonus.Add(NationEffect.Growth, 0.11f);
        Governments[Government.HappinessRepublic].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.PostWorkSociety].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.UniversalEducationState].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.CooperativeParadise].PairBonus.Add(NationEffect.Food, 0.11f);
        Governments[Government.OpenKnowledgeSociety].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.ArtisticUtopia].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.UniversalSanctuary].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.EcologicalUtopia].PairBonus.Add(NationEffect.Foraging, 0.11f);
        Governments[Government.CompassionateCommonwealth].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.FederationOfFriendship].PairBonus.Add(NationEffect.Influence, 0.12f);
        ReadSignatureGroup(additions,UtopiaSignatures);
    }

    private const string UtopiaSignatures = """
UtopianCommonwealth|LivingStandardsOffice|Living Standards Office|Influence17 Research12 March-16|Councillors compare wellbeing measures before proposing a national standard.|standards|1|Setting wellbeing standards
UtopianCommonwealth|SustainedReviews|Sustained Reviews|Storage17 Recovery11 Trade-16 Milestone:Happiness5|A full review period gives families confidence that promised services will last.|periods|After a review period is completed
UtopianCommonwealth|HouseholdGuarantees|Household Guarantees|Food17 Housebuilding12 Industry-17 ShortMeals:Foraging16|Local officials protect housing and meals before commissioning new workshops.
UtopianCommonwealth|HealthyRestDays|Healthy Rest Days|Recovery18 Happiness4 Industry-17 FullMeals:Growth15|Families have more time together when food stocks permit a common holiday.
UtopianCommonwealth|NeighbourhoodClinics|Neighbourhood Clinics|CivicBuilding17 Training12 Timber-17 Displaced:Recovery16|Visiting carers train local volunteers to welcome new households.
UtopianCommonwealth|LongTermSupplies|Long Term Supplies|Storage18 Materials11 Trade-16 LowReserves:Repairs15|Crews keep spare materials for upkeep even when prices favour selling them.
UtopianCommonwealth|WellbeingTutors|Wellbeing Tutors|Training16 Research13 Harvest-17 TeachingStaff:Influence16|Teachers help residents compare present conditions with the standards they adopted.
UtopianCommonwealth|AuditedCommitments|Audited Commitments|TaxDiscontent-15 Influence12 Growth-17 LowTrust:Trade14|Published service accounts explain what each household contribution supports.
EgalitarianRepublic|AccessAssessors|Access Assessors|Research17 Scouting12 Hauling-17|Field officers visit outlying homes to compare the services residents can reach.|access|1|Opening an equity audit
EgalitarianRepublic|ClosedGaps|Closed Gaps|Recovery17 Influence12 Research-17 Milestone:Happiness5|The first improvement in access encourages overlooked households to join later reviews.|gaps|After an access gap is closed
EgalitarianRepublic|CommonStoreKeys|Common Store Keys|Storage17 Food12 Industry-16 ShortMeals:Hauling16|Small districts can draw on shared food stocks before opening a store of their own.
EgalitarianRepublic|EqualJourneyFunds|Equal Journey Funds|March17 Trade11 Materials-16 Displaced:Recovery16|Travel grants help families far from a market reach the same suppliers.
EgalitarianRepublic|LocalAccessClassrooms|Local Access Classrooms|CivicBuilding17 Training11 Trade-16 TeachingStaff:Research15|Teachers bring lessons to districts with few places in established schools.
EgalitarianRepublic|HousingParity|Housing Parity|Housebuilding18 Growth10 March-16 LowTrust:TaxDiscontent-16|Housing officers assess requests from every district against the same rules.
EgalitarianRepublic|OpenToolStores|Open Tool Stores|Materials17 Repairs12 Storage-16 Tools:Industry16|Small workshops can borrow equipment once affordable only to large yards.
EgalitarianRepublic|DistrictComparisons|District Comparisons|Influence17 TaxDiscontent-12 Growth-17 HighTax:Research16|Officials publish how charges and services differ between neighbouring towns.
PacifistFederation|PeaceSecretaries|Peace Secretaries|Influence17 Research11 Damage-16|Representatives prepare a common record of grievances before meeting to mediate.|mediation|1|Establishing a peace office
PacifistFederation|WitnessedAccords|Witnessed Accords|Trade17 Happiness4 Siege-16 Milestone:Influence17|A confirmed accord gives other governments evidence of the federation's reliability.|accords|After an accord is reached
PacifistFederation|CivilianEscorts|Civilian Escorts|March17 Recovery12 Damage-16 Displaced:Hauling15|Experienced escorts help families reach settlements willing to receive them.
PacifistFederation|OpenLetters|Open Letters|Research17 Influence10 Fortification-15 LowTrust:TaxDiscontent-14|Mediators publish their terms for households to discuss before an agreement.
PacifistFederation|DemobilisationLessons|Demobilisation Lessons|Training17 Recovery11 Infantry-16 Veterans:Industry16|Returning soldiers learn trades suited to peaceful employment.
PacifistFederation|SharedFrontierMarkets|Shared Frontier Markets|Trade17 Food12 TowerDamage-17 CommercialStaff:Storage15|Border settlements maintain food markets for communities on both sides.
PacifistFederation|RepairPledges|Repair Pledges|Repairs18 Construction10 Siege-16 Tools:Materials15|Builders agree to restore common facilities as a first step towards reconciliation.
PacifistFederation|LanguageCircles|Language Circles|Training16 Happiness5 Damage-15 TeachingStaff:Influence16|Volunteer tutors bring residents together to practise unfamiliar languages.
ScientificUtopia|ScholarshipTrustees|Scholarship Trustees|Research17 Training13 Trade-16|Trustees review candidates from households unable to support extended study.|scholarship|1|Funding public scholarships
ScientificUtopia|DiscoveryCredits|Discovery Credits|Influence16 Industry13 Harvest-17 Milestone:Research16|A shared discovery gives the next team an example of successful collaboration.|discoveries|After a discovery is made
ScientificUtopia|OpenLaboratories|Open Laboratories|Research18 Recovery10 Storage-17 Tools:Industry15|Residents share instruments and divide laboratory access into manageable shifts.
ScientificUtopia|FieldBursaries|Field Bursaries|Scouting17 Training12 Hauling-16 Early:Foraging14|Students study useful plants in the country around new settlements.
ScientificUtopia|DiscoveryLectures|Discovery Lectures|CivicBuilding17 Happiness5 Industry-16 TeachingStaff:Influence16|Researchers show residents how a new observation can improve ordinary work.
ScientificUtopia|SharedInventions|Shared Inventions|Industry17 Repairs12 Trade-17 IndustrialStaff:Materials16|Workshops exchange patterns so each inventor can build on local experience.
ScientificUtopia|LateStudyGrants|Late Study Grants|Training18 Growth10 Materials-16 Late:Research16|Households receive help when experienced workers return to study.
ScientificUtopia|CommonInstruments|Common Instruments|Storage17 Research12 March-16 Steel:Repairs15|Specialists maintain a shared collection of equipment for visiting teams.
GardenCity|GardenPlans|Garden Plans|Housebuilding17 FarmBuilding12 Materials-16|Architects locate growing plots beside homes before designing larger streets.|garden|1|Commissioning garden plans
GardenCity|GreenDistricts|Green Districts|Harvest17 Recovery12 Industry-16 Milestone:Happiness5|The first garden district gives households a common place to grow food and meet.|districts|After a garden district is completed
GardenCity|FruitAlleys|Fruit Alleys|Food17 Roadworks11 Timber-16 ShortMeals:Foraging15|Road crews plant edible trees along established routes between homes.
GardenCity|SharedGardenTools|Shared Garden Tools|FarmBuilding17 Training12 Trade-16 Tools:Harvest16|Growers lend tools to beginners learning to cultivate small household plots.
GardenCity|CourtyardHomes|Courtyard Homes|Housebuilding18 Happiness4 Quarrying-16 Displaced:Growth16|Families share outdoor space so spare rooms can accommodate new arrivals.
GardenCity|GardenWalks|Garden Walks|March17 Recovery11 Hauling-16 FullMeals:Influence14|Footpaths join meeting places to quiet gardens away from heavy carts.
GardenCity|WateringCircles|Watering Circles|Training17 Food12 Research-16 LowReserves:Materials15|Neighbours agree on the order of watering and share supplies during shortages.
GardenCity|GreenRoofClasses|Green Roof Classes|Research17 CivicBuilding10 Storage-16 TeachingStaff:Harvest15|Public buildings provide growing space for lessons in intensive cultivation.
HappinessRepublic|WellbeingInterviewers|Wellbeing Interviewers|Research18 March11 Trade-16|Visiting interviewers include families who seldom attend public meetings.|survey|1|Chartering happiness reviews
HappinessRepublic|RenewedMandates|Renewed Mandates|Influence17 Training10 Growth-16 Milestone:Recovery16|A public mandate gives carers the backing to widen household support.|mandates|After a mandate is approved
HappinessRepublic|ListeningDays|Listening Days|Happiness5 Recovery12 Industry-17 LowTrust:Influence16|Officials reserve a day to hear concerns before proposing changes.
HappinessRepublic|MealDiaries|Meal Diaries|Food17 Research11 Hauling-16 ShortMeals:TaxDiscontent-16|Households record missed meals and question contributions when supplies run low.
HappinessRepublic|FamilyVisits|Family Visits|March17 Growth12 Harvest-16 Displaced:Recovery15|Volunteers help separated relatives travel between new homes.
HappinessRepublic|PublicRecreationRooms|Public Recreation Rooms|CivicBuilding17 Happiness5 Materials-17 FullMeals:Training15|Residents share recreation rooms and teach one another games when work permits.
HappinessRepublic|ShiftSurveys|Shift Surveys|Research16 Industry13 Trade-17 IndustrialStaff:Recovery15|Workers compare different timetables to find a more comfortable pace.
HappinessRepublic|HouseholdVotes|Household Votes|TaxDiscontent-15 Influence11 Hauling-16 HighTax:Happiness5|Families vote on the services they most want their contributions to support.
PostWorkSociety|EfficiencyStudies|Efficiency Studies|Industry17 Research12 Storage-17|Reviewers measure output across a full shift before recommending shorter hours.|productivity|1|Funding a productivity study
PostWorkSociety|EarnedRest|Earned Rest|Training17 Happiness4 Trade-17 Milestone:Recovery17|The first verified reduction gives workers time to recover between duties.|reductions|After working time is reduced
PostWorkSociety|ToolSharingRota|Tool Sharing Rota|Repairs17 Materials12 March-16 Tools:Industry16|Workshops stagger their shifts to make better use of shared equipment.
PostWorkSociety|TimeAccounts|Time Accounts|TaxDiscontent-14 Research12 Growth-16 LowTrust:Influence16|Published hours help residents see how much of a productivity gain reaches workers.
PostWorkSociety|ProtectedAfternoons|Protected Afternoons|Happiness5 Growth11 Industry-17 Surplus:Research16|Households reserve time for family and study once essential orders are filled.
PostWorkSociety|ShortDeliveryRoutes|Short Delivery Routes|Hauling17 Roadworks12 Trade-16 CommercialStaff:March15|Suppliers combine deliveries to finish their rounds earlier.
PostWorkSociety|CrossShiftTutors|Cross Shift Tutors|Training17 Recovery11 Storage-16 TeachingStaff:Industry16|Experienced workers show incoming teams how to resume unfinished jobs.
PostWorkSociety|MaintenanceMornings|Maintenance Mornings|Repairs18 Industry10 Construction-15 LowReserves:Materials16|Crews reserve time for maintenance to prevent wasted labour and materials.
UniversalEducationState|StudyAccessBoards|Study Access Boards|Training17 CivicBuilding12 Trade-16|School officers identify ages and districts with too few places.|school|1|Guaranteeing education access
UniversalEducationState|ContinuousTerms|Continuous Terms|Research17 Growth11 Materials-16 Milestone:Training16|An uninterrupted term gives teachers a model for supporting students of different ages.|terms|After a term is completed
UniversalEducationState|EarlyReadersClubs|Early Readers Clubs|Growth17 Happiness4 Research-15 TeachingStaff:Influence16|Adults share stories with young readers before formal lessons begin.
UniversalEducationState|WorkshopLessons|Workshop Lessons|Training16 Industry13 Harvest-17 Tools:Repairs16|Makers teach practical maintenance alongside classroom study.
UniversalEducationState|SeniorFellowships|Senior Fellowships|Research17 Recovery11 Trade-16 Veterans:Training16|Retired specialists teach from experience at a pace suited to their health.
UniversalEducationState|StudyMealGrants|Study Meal Grants|Food17 Training11 Industry-17 ShortMeals:Recovery15|School kitchens protect a meal for pupils when supplies are tight.
UniversalEducationState|DistanceTutors|Distance Tutors|March17 Scouting11 Hauling-17 Displaced:Research15|Teachers visit households that have moved beyond an established school route.
UniversalEducationState|PublicReadingRooms|Public Reading Rooms|CivicBuilding17 Research12 Growth-17 HighTrust:Happiness5|Residents share class materials in public rooms outside ordinary lesson hours.
CooperativeParadise|MutualAidRegisters|Mutual Aid Registers|Hauling17 Food11 Scouting-16|Neighbours list who can collect provisions before the next round of requests.|support|1|Opening mutual assistance
CooperativeParadise|MutualPantryExchanges|Mutual Pantry Exchanges|Storage17 Growth12 Industry-16 Milestone:Recovery16|A completed exchange helps carers pair families who can support one another again.|exchanges|After an exchange is completed
CooperativeParadise|SharedPantryRounds|Shared Pantry Rounds|Food17 March12 Trade-17 ShortMeals:Foraging16|Volunteers collect small surpluses before households have to go without a meal.
CooperativeParadise|SpareRoomNetwork|Spare Room Network|Housebuilding17 Happiness4 Timber-16 Displaced:Growth16|Residents prepare spare rooms for neighbours waiting for permanent housing.
CooperativeParadise|CommonRepairDays|Common Repair Days|Repairs18 Training11 Hauling-17 Tools:Materials16|Neighbours mend equipment together and pass on the techniques they use.
CooperativeParadise|ReciprocalChildcare|Reciprocal Childcare|Growth17 Recovery10 Industry-16 FullMeals:Happiness5|Families take turns caring for children so other adults can rest.
CooperativeParadise|LocalSurplusLists|Local Surplus Lists|Storage17 Research11 Trade-16 LowReserves:Hauling16|Residents publish lists of spare goods and identify nearby uses for them.
CooperativeParadise|ContributionCircles|Contribution Circles|TaxDiscontent-14 Influence13 Scouting-16 LowTrust:Recovery15|Families discuss whether the same households are asked to help too often.
OpenKnowledgeSociety|KnowledgeExchangeDesks|Knowledge Exchange Desks|Research17 Influence12 Materials-17|Clerks match visiting researchers with residents who share their interests.|exchange|1|Funding a knowledge office
OpenKnowledgeSociety|PublishedFindings|Published Findings|Training16 Trade13 Industry-17 Milestone:Research16|A published paper gives other scholars a starting point for follow-up work.|papers|After a paper is published
OpenKnowledgeSociety|PublicReferenceShelves|Public Reference Shelves|Storage17 CivicBuilding12 Timber-16 TeachingStaff:Training16|Teachers maintain a collection of reference works available beyond the school.
OpenKnowledgeSociety|CrossBorderLectures|Cross Border Lectures|March16 Influence13 Growth-16 CommercialStaff:Trade15|Visiting scholars travel with merchants to share findings in distant towns.
OpenKnowledgeSociety|TranslatedManuals|Translated Manuals|Repairs17 Training11 Trade-17 Tools:Industry15|Makers translate technical instructions into terms used in local workshops.
OpenKnowledgeSociety|CreditAgreements|Credit Agreements|TaxDiscontent-14 Research12 March-16 LowTrust:Influence15|Public agreements explain who contributed to work shared with other communities.
OpenKnowledgeSociety|CitizenReviewers|Citizen Reviewers|Training17 Happiness4 Storage-16 HighTrust:Research16|Residents compare published claims with their own observations.
OpenKnowledgeSociety|OpenCropNotes|Open Crop Notes|Harvest17 Research11 Food-16 Early:FarmBuilding16|Growers publish trial results before the next settlement breaks ground.
ArtisticUtopia|PublicStudios|Public Studios|CivicBuilding17 Industry11 Trade-16|Artisans prepare shared rooms for residents working on original pieces.|studio|1|Founding public studios
ArtisticUtopia|FirstExhibitionGrants|First Exhibition Grants|Influence16 Research13 Storage-17 Milestone:Happiness5|A completed piece gives residents something of their own to celebrate.|works|After a work is completed
ArtisticUtopia|ProtectedStudioHours|Protected Studio Hours|Recovery17 Training12 Industry-16 Surplus:Growth15|Families set aside time for making art once essential work is complete.
ArtisticUtopia|MaterialLibraries|Material Libraries|Materials17 Storage12 Research-16 LowReserves:Repairs15|Studios keep offcuts and reusable fittings for later projects.
ArtisticUtopia|NeighbourhoodStages|Neighbourhood Stages|CivicBuilding17 Influence12 Hauling-17 LowTrust:Happiness5|Small public stages give residents a chance to tell their own stories.
ArtisticUtopia|TextileResidencies|Textile Residencies|Industry17 Training11 Harvest-17 Textiles:Trade16|Experienced makers visit weaving communities to teach new designs.
ArtisticUtopia|TravellingDisplays|Travelling Displays|Trade17 March12 Materials-17 CommercialStaff:Influence16|Merchants bring finished works to towns without a permanent gallery.
ArtisticUtopia|PublicArtClasses|Public Art Classes|Training17 Happiness5 Trade-17 TeachingStaff:Research15|Teachers open studio sessions to residents with no previous instruction.
UniversalSanctuary|WelcomeCoordinators|Welcome Coordinators|Influence17 Housebuilding11 Trade-16|Coordinators check housing commitments before admitting new households.|sanctuary|1|Funding a welcome programme
UniversalSanctuary|ConfirmedPlacements|Confirmed Placements|Growth17 Training11 Industry-17 Milestone:Recovery16|A completed placement gives new residents a local source of continued support.|placements|After a placement is completed
UniversalSanctuary|ArrivalKitchens|Arrival Kitchens|Food17 Hauling12 Trade-16 ShortMeals:Foraging15|Cooks pool provisions for the busiest periods of arrival.
UniversalSanctuary|TemporaryClassrooms|Temporary Classrooms|CivicBuilding17 Research10 Timber-16 Displaced:Training16|Teachers hold short courses while new pupils wait for permanent places.
UniversalSanctuary|ArrivalRepairs|Arrival Repairs|Repairs18 Housebuilding10 Industry-16 Tools:Materials16|Builders make vacant homes safe for residents before beginning new work.
UniversalSanctuary|HostFamilyCircles|Host Family Circles|Happiness5 Growth12 March-17 LowTrust:TaxDiscontent-15|Hosts compare responsibilities so no household takes on every new request.
UniversalSanctuary|IntegrationGuides|Integration Guides|Training17 March12 Research-16 TeachingStaff:Influence15|Local residents introduce newcomers to routes between homes and public facilities.
UniversalSanctuary|MovingAllowances|Moving Allowances|Hauling17 Storage12 Trade-17 Displaced:Recovery16|Families share wagons and storage space while new homes are prepared.
EcologicalUtopia|EcosystemReviews|Ecosystem Reviews|Research17 Foraging12 Construction-17|Surveyors compare household demand with the time local resources need to return.|balance|1|Funding ecosystem reviews
EcologicalUtopia|RegenerationAccounts|Regeneration Accounts|Storage17 Harvest11 Industry-16 Milestone:Recovery15|A balanced season gives residents a reason to preserve rest periods for heavily used land.|seasons|After a season is completed
EcologicalUtopia|SelectiveTimberPlans|Selective Timber Plans|Timber17 Materials12 Hauling-17 Tools:Repairs16|Foresters choose useful sizes of timber before cutting and retain reusable pieces.
EcologicalUtopia|WildFoodCalendars|Wild Food Calendars|Foraging18 Research10 Trade-17 ShortMeals:Food16|Observers track which plants can be gathered without drawing down future supplies.
EcologicalUtopia|SharedGreenSpace|Shared Green Space|Happiness5 Growth12 Timber-17 FullMeals:Recovery16|Families keep common ground available for rest and recreation.
EcologicalUtopia|RestingPlotAgreements|Resting Plot Agreements|FarmBuilding17 Influence12 Trade-17 LowTrust:TaxDiscontent-16|Growers explain why recovering plots remain out of cultivation.
EcologicalUtopia|MaterialRecoveryTeams|Material Recovery Teams|Repairs17 Hauling12 Research-16 IndustrialStaff:Materials15|Workshop crews salvage serviceable material before requesting fresh supplies.
EcologicalUtopia|HabitatApprentices|Habitat Apprentices|Training17 Scouting12 Growth-16 TeachingStaff:Research16|Field workers help pupils recognise early signs of depleted habitat.
CompassionateCommonwealth|PriorityVisitors|Priority Visitors|Recovery17 March12 Research-16|Carers visit households least able to travel before opening the waiting list.|care|1|Establishing priority care
CompassionateCommonwealth|RecoveryVisits|Recovery Visits|Training16 Food13 Industry-17 Milestone:Happiness5|A resident's recovery gives neighbours a practical example of useful support.|recoveries|After a resident recovers
CompassionateCommonwealth|WarmRoomGrants|Warm Room Grants|Housebuilding17 Happiness5 Trade-16 Fuel:Recovery16|Hosts maintain warm rooms for residents struggling through cold nights.
CompassionateCommonwealth|MealCompanions|Meal Companions|Food17 Recovery12 Storage-17 ShortMeals:Influence15|Neighbours stay to share the meals they bring to isolated residents.
CompassionateCommonwealth|FamilyRespite|Family Respite|Growth17 Recovery11 March-16 Displaced:Happiness5|Volunteers cover care duties while newly arrived households settle in.
CompassionateCommonwealth|QuietConsultations|Quiet Consultations|TaxDiscontent-14 Research12 Trade-17 LowTrust:Influence16|Households can explain hardship privately before a public contribution is assessed.
CompassionateCommonwealth|MobilityRepairs|Mobility Repairs|Repairs18 Hauling11 Materials-17 Tools:March15|Workshop teams prioritise damaged transport equipment used by carers.
CompassionateCommonwealth|TrainedNeighbours|Trained Neighbours|Training17 Recovery12 Growth-16 TeachingStaff:Food15|Local tutors help residents recognise when a neighbour needs a meal or a visit.
FederationOfFriendship|FriendshipOffices|Friendship Offices|Influence17 Trade12 Hauling-17|Clerks match residents willing to make contact with people in another nation.|friendship|1|Opening a friendship office
FederationOfFriendship|LastingLinks|Lasting Links|Happiness5 March12 Industry-17 Milestone:Influence16|The first confirmed friendship gives visiting representatives a personal introduction.|links|After a friendship link is confirmed
FederationOfFriendship|ExchangeHomes|Exchange Homes|Housebuilding17 Growth11 Trade-16 Displaced:Recovery16|Families offer a spare room to friends arriving from a distant settlement.
FederationOfFriendship|FriendshipTutors|Friendship Tutors|Training17 Research12 March-16 TeachingStaff:Happiness5|Teachers introduce residents to the everyday language of a partner community.
FederationOfFriendship|TravellingHosts|Travelling Hosts|March17 Recovery11 Food-16 CommercialStaff:Trade15|Experienced travellers accompany first visits to unfamiliar markets.
FederationOfFriendship|CorrespondenceRooms|Correspondence Rooms|CivicBuilding17 Research11 Timber-16 Early:Influence15|Residents meet in a public room to write and interpret letters from abroad.
FederationOfFriendship|VisitingArtisans|Visiting Artisans|Industry17 Trade12 Storage-17 Tools:Repairs16|Makers exchange local techniques with guests from other workshops.
FederationOfFriendship|FriendshipMeals|Friendship Meals|Food17 Happiness4 Trade-17 FullMeals:Growth15|Neighbouring families share local dishes with visitors after the harvest.
""";
}
