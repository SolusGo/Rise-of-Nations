namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterCareSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.HospitalNetwork].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.PublicHealthAuthority].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.EmergencyResponseService].PairBonus.Add(NationEffect.March, 0.11f);
        Governments[Government.RehabilitationInstitute].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.RuralHealthcareUnion].PairBonus.Add(NationEffect.Hauling, 0.12f);
        Governments[Government.VolunteerAmbulanceState].PairBonus.Add(NationEffect.March, 0.12f);
        Governments[Government.VeterinaryCouncil].PairBonus.Add(NationEffect.Food, 0.11f);
        Governments[Government.MentalWellnessFoundation].PairBonus.Add(NationEffect.Happiness, 6f);
        Governments[Government.UniversalHealthcareRepublic].PairBonus.Add(NationEffect.Recovery, 0.12f);
        ReadSignatureGroup(additions,CareSignatures);
    }

    private const string CareSignatures = """
MedicalCollege|ClinicalTutors|Clinical Tutors|Training16 Research12 Industry-14|Qualified tutors accompany new students through supervised practice.|enrol|1|Enrolling a clinical student
MedicalCollege|GraduatePhysicians|Graduate Physicians|Recovery16 Influence12 TaxDiscontent14 Milestone:Growth15|Graduates bring supervised care to more households.|graduates|After a clinical student graduates
MedicalCollege|WardLibraries|Ward Libraries|Research16 Storage10 Trade-14 TeachingStaff:Training15|Instructors keep reference copies close to the teaching wards.
MedicalCollege|SupervisedPlacements|Supervised Placements|Recovery15 March11 Training-14 Displaced:Happiness5|Students travel with experienced staff to serve displaced households.
HospitalNetwork|FacilityRegisters|Facility Registers|CivicBuilding16 Research12 Trade-15|Planners record what each building can offer before joining the network.|register|1|Registering a care facility
HospitalNetwork|ReferralTeams|Referral Teams|Recovery17 Hauling11 Growth-14 Milestone:Happiness5|A completed referral reassures families that distant facilities can cooperate.|referrals|After a referral is completed
HospitalNetwork|TransportWardens|Transport Wardens|March15 Roadworks12 Trade-14 Fuel:Hauling15|Wardens maintain access routes and arrange onward transport.
HospitalNetwork|ReliefStaffPools|Relief Staff Pools|Training16 Recovery12 Industry-15 TeachingStaff:Research14|Experienced workers train colleagues to cover absences across the network.
HospitalNetwork|RegionalLinenService|Regional Linen Service|Storage16 Hauling12 Materials-15 Textiles:Recovery16|A shared laundry delivers clean bedding to busy facilities.
HospitalNetwork|FamilyWaitingRooms|Family Waiting Rooms|Happiness5 CivicBuilding12 Storage-15 Displaced:Growth15|Waiting rooms provide a sheltered meeting place for separated families.
HospitalNetwork|MaintenanceRotations|Maintenance Rotations|Repairs17 Materials10 Construction-14 Tools:Recovery14|Crews maintain occupied buildings before opening new wings.
HospitalNetwork|SharedBedLists|Shared Bed Lists|Recovery15 TaxDiscontent-11 Influence-14 Mobilised:Hauling14|Districts publish spare capacity and share transport during large call-ups.
PublicHealthAuthority|DistrictPreventionTeams|District Prevention Teams|Recovery15 Scouting11 Trade-13|Local teams survey which neighbourhoods have gone longest without a visit.|prevention|1|Organising regional prevention
PublicHealthAuthority|CoverageReviews|Coverage Reviews|Research15 Influence12 Industry-15 Milestone:Growth16|A completed round identifies where additional family services will help.|rounds|After a service round is completed
PublicHealthAuthority|CleanWaterBoards|Clean Water Boards|CivicBuilding16 Recovery12 TaxDiscontent15 HighTrust:Happiness5|Residents oversee the upkeep of shared water points.
PublicHealthAuthority|SchoolOutreach|School Outreach|Training15 Growth11 Research-14 TeachingStaff:Recovery16|Teachers make space for community service visits during the school day.
PublicHealthAuthority|MarketInspectors|Market Inspectors|Storage17 Research10 Trade-15 CommercialStaff:Food15|Inspectors check storage arrangements at busy food markets.
PublicHealthAuthority|CommunityKitchens|Community Kitchens|Food16 Recovery11 Storage-14 ShortMeals:Hauling15|Kitchen staff call for additional deliveries before districts miss meals.
PublicHealthAuthority|OpenServiceMaps|Open Service Maps|Scouting16 Happiness4 Influence-14 LowTrust:Research14|Public coverage maps let residents point out gaps in district records.
PublicHealthAuthority|HousingSurveys|Housing Surveys|Housebuilding16 Repairs11 Trade-14 Displaced:Recovery15|Surveyors refer families living in damaged homes to repair crews.
EmergencyResponseService|StandbyTeams|Standby Teams|March16 Recovery12 Upkeep14|Paid reserve teams keep equipment packed between calls.|readiness|1|Preparing a rescue team
EmergencyResponseService|RescueCitations|Rescue Citations|Influence16 Training11 Trade-14 Milestone:Happiness5|A completed rescue gives volunteers a public example to follow.|responses|After a rescue is completed
EmergencyResponseService|EmergencyLanes|Emergency Lanes|Roadworks16 March12 Hauling-15 Mobilised:Recovery15|Civil traffic yields space to rescue parties during mobilisation.
EmergencyResponseService|RapidShoring|Rapid Shoring|Repairs17 Fortification10 Construction-14 Tools:Recovery14|Crews stabilise damaged works before starting new construction.
EmergencyResponseService|ShelterStores|Shelter Stores|Storage18 Food10 Trade-14 Displaced:Hauling16|Stored provisions travel first to households without shelter.
EmergencyResponseService|VolunteerSpotters|Volunteer Spotters|Scouting17 Influence10 Harvest-14 Veterans:Training15|Former soldiers teach volunteers to identify distant calls for help.
EmergencyResponseService|ReserveVehicles|Reserve Vehicles|Hauling17 March11 Storage-14 Fuel:Recovery16|Reserve vehicles move supplies and carry injured residents to safety.
EmergencyResponseService|CapitalContingencies|Capital Contingencies|CivicBuilding15 Storage12 Growth-15 CapitalLost:Influence17|Alternate command posts keep emergency work visible if the seat falls.
RehabilitationInstitute|ReturnPlans|Return Plans|Recovery16 Training12 Trade-14|Workers and instructors agree on a manageable path back to employment.|programme|1|Opening a rehabilitation programme
RehabilitationInstitute|SupportedPlacements|Supported Placements|Growth15 Happiness4 Industry-14 Milestone:Repairs16|A successful return to lighter duties helps maintain local equipment.|returns|After a worker returns to employment
RehabilitationInstitute|AdaptedBenches|Adapted Benches|Repairs16 Industry12 Materials-15 Tools:Recovery15|Craftspeople fit benches to the needs of returning workers.
RehabilitationInstitute|ShorterJourneys|Shorter Journeys|Roadworks15 Housebuilding12 Trade-15 Displaced:Happiness5|Planners arrange nearby rooms and shorter routes to suitable workplaces.
RehabilitationInstitute|SkillsAssessments|Skills Assessments|Research14 Training13 Industry-15 Veterans:Recovery15|Instructors identify civilian roles that make use of former service skills.
RehabilitationInstitute|CompanionShifts|Companion Shifts|Happiness5 Recovery13 Harvest-14 TeachingStaff:Training14|A more experienced worker accompanies each new returner.
RehabilitationInstitute|IncomeBridges|Income Bridges|Growth14 Recovery12 TaxDiscontent15 Arrears:Happiness5|Temporary support protects households during interruptions to earnings.
RehabilitationInstitute|RecreationHalls|Recreation Halls|CivicBuilding16 Happiness5 Storage-14 HighTrust:Influence13|Shared recreation space keeps returning workers involved in local life.
RuralHealthcareUnion|MobileClinicRoutes|Mobile Clinic Routes|Hauling16 Roadworks12 Trade-15|Rural teams plan a regular route between outlying settlements.|clinic|1|Establishing a mobile clinic
RuralHealthcareUnion|RemoteVisits|Remote Visits|Recovery16 Scouting11 Industry-14 Milestone:Growth15|Completed visits give distant families confidence in continued coverage.|visits|After an outlying district receives a visit
RuralHealthcareUnion|FieldLodgings|Field Lodgings|Housebuilding15 Recovery12 Timber-14 Displaced:Happiness5|Rural hosts share spare accommodation with visitors and displaced residents.
RuralHealthcareUnion|SupplyMules|Supply Mules|Hauling17 Foraging10 March-14 ShortMeals:Food14|Pack handlers gather extra provisions on journeys through hungry districts.
RuralHealthcareUnion|VillageLiaisonPosts|Village Liaison Posts|Influence15 CivicBuilding11 Research-14 LowTrust:Recovery16|Residents can request a visit through a familiar village contact.
RuralHealthcareUnion|PortableScreens|Portable Screens|Recovery15 Happiness5 Materials-14 Textiles:Hauling13|Cloth screens give visiting teams a lightweight way to offer privacy.
RuralHealthcareUnion|FarmVisitCalendars|Farm Visit Calendars|Harvest15 Growth12 Trade-14 FullMeals:Training13|Growers arrange visits around busy working seasons.
RuralHealthcareUnion|RovingRepairCrews|Roving Repair Crews|Repairs16 March11 Construction-14 Tools:Roadworks15|Mechanics travel with each circuit to keep remote access routes usable.
VolunteerAmbulanceState|VolunteerDrivers|Volunteer Drivers|Training16 March12 Industry-14|Volunteers rehearse the routes between homes and response stations.|team|1|Organising a transport team
VolunteerAmbulanceState|CompletedTransfers|Completed Transfers|Recovery15 Influence12 Storage-14 Milestone:Happiness5|A safe transfer encourages more families to rely on volunteer crews.|transfers|After a transfer is completed
VolunteerAmbulanceState|NeighbourCallTrees|Neighbour Call Trees|Scouting16 Recovery10 Research-14 HighTrust:March15|A chain of neighbours alerts the closest available responders.
VolunteerAmbulanceState|DepotGarages|Depot Garages|CivicBuilding16 Repairs11 Trade-14 Fuel:Hauling16|Volunteer mechanics maintain vehicles beside community supply depots.
VolunteerAmbulanceState|DonationDrives|Donation Drives|Storage16 Happiness4 Influence-14 LowReserves:Materials15|Neighbours donate spare materials when the treasury cannot supply the fleet.
VolunteerAmbulanceState|RouteMarshals|Route Marshals|Roadworks17 Scouting11 Harvest-15 Veterans:March14|Veterans mark common obstacles and guide new drivers.
VolunteerAmbulanceState|ComfortPacks|Comfort Packs|Recovery16 Food11 Trade-14 Textiles:Happiness5|Volunteers pack meals and blankets for residents facing long journeys.
VolunteerAmbulanceState|RespiteRotas|Respite Rotas|Happiness5 Recovery12 March-15 Mobilised:Training14|Rested drivers instruct new volunteers during prolonged mobilisation.
VeterinaryCouncil|WelfareInspectors|Welfare Inspectors|Scouting15 Recovery11 Harvest-13|Inspectors visit pastures and woodland margins to record animal welfare.|welfare|1|Organising animal care
VeterinaryCouncil|HerdReviews|Herd Reviews|Research16 Food10 Trade-15 Milestone:Growth14|Completed reviews reassure households that depend on well-kept herds.|reviews|After an animal welfare review is completed
VeterinaryCouncil|PastureShelters|Pasture Shelters|FarmBuilding16 Repairs12 Timber-15 Tools:Recovery15|Caretakers maintain shelter frames around working pastures.
VeterinaryCouncil|WildlifeCorridors|Wildlife Corridors|Foraging17 Scouting12 Quarrying-15 HighTrust:Influence13|Councils ask quarry crews to leave known wildlife paths undisturbed.
VeterinaryCouncil|FeedAudits|Feed Audits|Storage16 Harvest11 Trade-14 ShortMeals:Food16|Keepers compare feed reserves with household food needs before allocating grain.
VeterinaryCouncil|DroversSchools|Drovers Schools|Training15 March12 Industry-14 TeachingStaff:Scouting15|Trainees learn to guide animals across unfamiliar ground.
VeterinaryCouncil|DraftAnimalRest|Draft Animal Rest|Recovery16 Happiness4 Hauling-14 FullMeals:Growth14|Households share the work of resting and feeding transport animals.
VeterinaryCouncil|MarketPens|Market Pens|Trade14 FarmBuilding12 Materials-14 CommercialStaff:Recovery15|Market hosts build sheltered enclosures for visiting stock.
MentalWellnessFoundation|ListeningCircles|Listening Circles|Happiness6 Recovery10 Industry-14|Residents set aside working time for voluntary peer meetings.|circle|1|Opening a support circle
MentalWellnessFoundation|CommunityFacilitators|Community Facilitators|Training15 Influence11 Research-14 Milestone:Recovery16|An experienced group can help neighbours organise further meetings.|sessions|After a support circle meets
MentalWellnessFoundation|QuietCourtyards|Quiet Courtyards|CivicBuilding15 Happiness5 Hauling-14 Displaced:Recovery15|Sheltered courtyards offer respite away from heavily travelled freight routes.
MentalWellnessFoundation|NeighbourVisits|Neighbour Visits|Growth14 Recovery13 Trade-15 LowTrust:Happiness5|Residents visit isolated neighbours when public confidence falls.
MentalWellnessFoundation|WorkerRestAgreements|Worker Rest Agreements|Recovery16 Happiness5 Industry-17 IndustrialStaff:Repairs15|Workshops schedule regular pauses and set aside time for equipment checks.
MentalWellnessFoundation|FamilySupportHours|Family Support Hours|Growth16 Happiness4 Research-14 Arrears:Recovery14|Households can request company and practical help during pay delays.
MentalWellnessFoundation|GardenGatherings|Garden Gatherings|Foraging15 Recovery13 Construction-14 FullMeals:Happiness5|Families preserve garden paths and share time outdoors after meals.
MentalWellnessFoundation|VeteranDiscussionGroups|Veteran Discussion Groups|Training15 Recovery11 Trade-14 Veterans:Influence15|Returning service members share practical experience with local organisers.
UniversalHealthcareRepublic|CoverageNegotiators|Coverage Negotiators|TaxDiscontent-14 Research10 Influence-13|Negotiators compare district requests with the staff available to fulfil them.|proposal|1|Making a coverage proposal
UniversalHealthcareRepublic|GuaranteedTerms|Guaranteed Terms|Recovery16 Growth11 TaxDiscontent14 Milestone:Happiness6|A fulfilled coverage promise builds confidence in the next agreement.|terms|After a coverage commitment is fulfilled
UniversalHealthcareRepublic|SharedFundingFormula|Shared Funding Formula|TaxDiscontent-12 Storage15 Trade-14 HighTax:Recovery16|Districts direct a larger share of contributions toward essential supplies.
UniversalHealthcareRepublic|TrainingGuarantees|Training Guarantees|Training16 CivicBuilding11 Industry-14 TeachingStaff:Research15|A portion of the service budget equips new teaching rooms.
UniversalHealthcareRepublic|AccessPasses|Access Passes|March15 Happiness5 Trade-14 Displaced:Recovery16|Portable service records let families seek support after moving.
UniversalHealthcareRepublic|WaitingTimeReports|Waiting Time Reports|Research16 Influence10 Growth-14 LowTrust:Happiness5|Residents can compare reported delays across districts.
UniversalHealthcareRepublic|MinimumSupplyLists|Minimum Supply Lists|Storage17 Materials11 Trade-15 Textiles:Recovery14|Facilities hold basic reserves including clean cloth for busy periods.
UniversalHealthcareRepublic|NegotiatedOvertime|Negotiated Overtime|Recovery17 Training10 Upkeep14 Mobilised:Happiness5|Service staff receive additional support for covering extended shifts.
""";
}
