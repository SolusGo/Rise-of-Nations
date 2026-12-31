namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterSportSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.GymnasticsFederation].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.MartialArtsAcademy].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.WeightliftingFederation].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.MarathonOrganisation].PairBonus.Add(NationEffect.March, 0.12f);
        Governments[Government.SurfingAssociation].PairBonus.Add(NationEffect.Scouting, 0.12f);
        Governments[Government.SkiResort].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.SkateboardingCulture].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.GolfClub].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.ArcheryFederation].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.MultiSportCommittee].PairBonus.Add(NationEffect.Influence, 0.12f);
        ReadSignatureGroup(additions,SportSignatures);
    }

    private const string SportSignatures = """
GymnasticsFederation|RoutineDesign|Routine Design|Research16 Training12 Trade-15|Coaches balance difficult elements against the time available for practice.|routine|1|Creating a routine
GymnasticsFederation|ExecutionScores|Execution Scores|Influence16 Happiness5 Materials-15 Milestone:Research16|A medal performance gives judges a reference for technical execution.|medals|After a gymnastics medal is earned
GymnasticsFederation|FloorSpecialists|Floor Specialists|Training17 Recovery11 Growth-15 FullMeals:March14|Specialists repeat sections of a floor exercise between rest periods.
GymnasticsFederation|ApparatusChecks|Apparatus Checks|Repairs16 Recovery12 Industry-15 Tools:Training15|Instructors inspect equipment before advancing a class.
GymnasticsFederation|LandingMats|Landing Mats|Materials15 Recovery12 Storage-14 Textiles:Happiness5|Additional padding reassures beginners and visiting families.
GymnasticsFederation|BalanceWorkshops|Balance Workshops|March16 Training10 Trade-14 TeachingStaff:Research15|Teachers compare different approaches to controlled movement.
GymnasticsFederation|DisplayTeams|Display Teams|Influence17 Trade10 Industry-15 CommercialStaff:Growth15|Touring performers attract merchants and prospective pupils.
GymnasticsFederation|CommunityGymnasia|Community Gymnasia|CivicBuilding16 Happiness5 Timber-15 Displaced:Recovery15|Shared halls give arriving families access to recreation.
MartialArtsAcademy|DojoKeepers|Dojo Keepers|CivicBuilding16 Training11 Materials-14|Resident instructors prepare a permanent space for supervised classes.|dojo|1|Opening a dojo
MartialArtsAcademy|GradeRegisters|Grade Registers|Research16 Influence10 Storage-15 Milestone:Training15|A completed promotion gives later classes a clear standard to meet.|promotions|After a grade promotion
MartialArtsAcademy|InstructorLineages|Instructor Lineages|Influence16 Training12 Growth-15 Veterans:Research14|Senior teachers record who taught each generation of instructors.
MartialArtsAcademy|PartnerEtiquette|Partner Etiquette|Happiness5 Recovery11 Trade-14 LowTrust:Influence16|New partners agree on boundaries and responsibilities before practice.
MartialArtsAcademy|FootworkPaths|Footwork Paths|March16 Scouting12 Industry-15 TeachingStaff:Training15|Instructors mark floor paths for controlled changes of direction.
MartialArtsAcademy|RestDays|Rest Days|Recovery18 Happiness4 Training-15 FullMeals:Growth14|Regular rest days leave practitioners time for their families.
MartialArtsAcademy|PracticeUniforms|Practice Uniforms|Industry16 Materials12 Storage-15 Textiles:Training15|Local makers fit durable clothing for regular classes.
MartialArtsAcademy|VisitingExaminers|Visiting Examiners|Research16 March11 Trade-14 HighTrust:Happiness5|Teachers travel between schools to observe independent grading.
WeightliftingFederation|CertifiedScales|Certified Scales|Research15 Repairs12 Trade-13|Officials compare competition scales with the same reference weights.|scales|1|Certifying the scales
WeightliftingFederation|RecordBooks|Record Books|Influence17 Storage10 Research-15 Milestone:Happiness5|An accepted record becomes a public achievement for the training hall.|records|After a lifting record is accepted
WeightliftingFederation|PlatformCarpenters|Platform Carpenters|Timber16 Construction12 Industry-15 Tools:Repairs15|Joiners maintain level platforms for repeated heavy loads.
WeightliftingFederation|EquipmentCrews|Equipment Crews|Hauling17 Training11 Growth-15 Steel:Materials14|Trained assistants organise the movement of heavy equipment between attempts.
WeightliftingFederation|RecoveryWeeks|Recovery Weeks|Recovery18 Happiness4 Industry-14 FullMeals:Training15|Lifters set aside quieter weeks between major competitions.
WeightliftingFederation|CategoryStewards|Category Stewards|TaxDiscontent-12 Research13 Influence-14 LowTrust:Happiness5|Independent officials publish the standards for entering each category.
WeightliftingFederation|DistrictChampionships|District Championships|Trade15 Influence13 Materials-14 CommercialStaff:CivicBuilding15|Merchants help secure covered venues for championship events.
WeightliftingFederation|CoachingApprentices|Coaching Apprentices|Training16 Growth12 Trade-15 TeachingStaff:Recovery15|New coaches learn to recognise when a competitor needs more rest.
MarathonOrganisation|CourseSurveyors|Course Surveyors|Scouting17 Roadworks11 Industry-14|Organisers measure distances and inspect difficult corners along the route.|route|1|Surveying a marathon route
MarathonOrganisation|FinishingTimes|Finishing Times|Research15 Influence12 Storage-14 Milestone:Happiness5|Published results give residents a shared record of a completed race.|finishes|After a marathon finish
MarathonOrganisation|WaterStations|Water Stations|Recovery16 Hauling12 Trade-14 ShortMeals:Food15|Carriers supply rest stops along the course and nearby households in need.
MarathonOrganisation|PaceGroups|Pace Groups|March16 Training12 Growth-15 Veterans:Recovery14|Experienced runners guide participants through a sustainable pace.
MarathonOrganisation|StreetClosures|Street Closures|Happiness6 Roadworks10 Trade-15 HighTrust:Influence14|Residents share the route during scheduled pauses in commercial traffic.
MarathonOrganisation|VolunteerMarshals|Volunteer Marshals|Scouting16 Recovery12 Industry-14 TeachingStaff:Training14|Course officials practise guiding large groups through busy junctions.
MarathonOrganisation|DistanceMarkers|Distance Markers|Materials16 March11 Timber-14 Tools:Roadworks15|Crews set durable markers that serve travellers between race days.
MarathonOrganisation|RaceVisitors|Race Visitors|Trade17 Growth9 Storage-14 CommercialStaff:Hauling16|Local merchants arrange accommodation and baggage collection for competitors.
SurfingAssociation|BreakInspections|Break Inspections|Scouting17 Research11 Sailing-14|Observers compare coastal conditions before approving a competition site.|beach|1|Inspecting the breaks
SurfingAssociation|ContestReports|Contest Reports|Influence17 Research10 Materials-14 Milestone:Trade16|A completed event makes the host settlement known to visiting competitors.|contests|After a surfing contest
SurfingAssociation|ShoreLookouts|Shore Lookouts|Recovery16 Sailing12 Trade-15 Veterans:Scouting15|Experienced crews keep watch over competition areas from the shore.
SurfingAssociation|BoardShapers|Board Shapers|Timber16 Industry11 Materials-14 Tools:Repairs15|Shapers repair damaged boards before cutting new timber.
SurfingAssociation|CoastalGuesthouses|Coastal Guesthouses|Housebuilding16 Happiness4 Storage-14 CommercialStaff:Trade16|Residents host visiting riders within walking distance of the shore.
SurfingAssociation|TideSchools|Tide Schools|Training16 Research10 Industry-13 TeachingStaff:Sailing15|Instructors explain how changing water conditions affect a course.
SurfingAssociation|BeachAccessPaths|Beach Access Paths|Roadworks16 March12 Timber-15 Displaced:Recovery15|Open paths connect seaside communities to shelter and supplies.
SurfingAssociation|SeasonalMeets|Seasonal Meets|Happiness5 Influence12 Trade-14 FullMeals:Growth15|Local households invite competitors during the most favourable season.
SkiResort|LodgePlans|Lodge Plans|Housebuilding16 CivicBuilding11 Timber-15|Resort builders divide limited timber between visitor rooms and public facilities.|lodge|2|Opening a ski lodge
SkiResort|GuestRegisters|Guest Registers|Storage15 Research13 Trade-14 Milestone:Influence16|A guest's arrival gives hosts evidence of the route's appeal.|visitors|After a visitor arrives
SkiResort|SnowPatrols|Snow Patrols|Scouting17 Recovery11 Harvest-14 Veterans:March15|Experienced patrols inspect approaches before opening a run.
SkiResort|SlopeMarkers|Slope Markers|Roadworks16 Scouting12 Materials-15 Tools:Repairs14|Crews mark route difficulty and maintain signs after heavy weather.
SkiResort|HeatingReserves|Heating Reserves|Storage18 Recovery10 Trade-15 Fuel:Happiness5|Lodge keepers reserve heating supplies for crowded winter nights.
SkiResort|RentalEquipment|Rental Equipment|Repairs17 Trade10 Industry-15 Textiles:Growth15|Rented clothing and equipment let more families visit the slopes.
SkiResort|MountainGuides|Mountain Guides|March16 Influence12 Trade-15 TeachingStaff:Training15|Guides teach new instructors how to choose routes suited to visitors.
SkiResort|SummerTrails|Summer Trails|Foraging17 Growth10 Construction-14 CommercialStaff:Trade15|When snow retreats, businesses serve walkers along the resort trails.
SkateboardingCulture|ParkCommittees|Park Committees|CivicBuilding16 Research11 Trade-15|Riders and residents agree on a design for shared public space.|park|1|Planning a skate park
SkateboardingCulture|FestivalFilms|Festival Films|Influence17 Happiness4 Industry-15 Milestone:Trade16|A completed festival gives neighbouring districts a reason to visit.|festivals|After a festival is held
SkateboardingCulture|RampBuilders|Ramp Builders|Construction16 Timber12 Materials-14 Tools:Repairs15|Local crews fit wooden surfaces and renew heavily used ramps.
SkateboardingCulture|WheelWorkshops|Wheel Workshops|Industry16 Repairs11 Storage-15 Steel:Materials15|Mechanics reclaim bearings before fitting replacement wheels.
SkateboardingCulture|OpenPracticeHours|Open Practice Hours|Training15 Growth12 Trade-14 Displaced:Happiness5|Drop-in sessions give new residents a place to meet local riders.
SkateboardingCulture|StreetArtPanels|Street Art Panels|Influence16 CivicBuilding10 Materials-15 HighTrust:Happiness5|Residents reserve space for artwork around the park.
SkateboardingCulture|RouteExchanges|Route Exchanges|Scouting16 March12 Growth-14 CommercialStaff:Trade15|Visiting riders share short routes between public practice spaces.
SkateboardingCulture|PeerJudges|Peer Judges|Research16 Training10 Influence-14 TeachingStaff:Recovery15|Experienced riders compare creative performances with control and consistency.
GolfClub|CourseArchitects|Course Architects|Scouting16 Construction12 Harvest-15|Course planners adapt their layout to existing contours and landmarks.|course|1|Laying out a golf course
GolfClub|TournamentHosts|Tournament Hosts|Trade16 Growth10 Food-15 Milestone:Influence16|A completed tournament puts local hospitality on display.|tournaments|After a golf tournament
GolfClub|GroundsCrews|Grounds Crews|Repairs17 FarmBuilding10 Materials-15 Tools:Harvest15|Experienced groundskeepers maintain equipment shared with nearby growers.
GolfClub|CaddieSchools|Caddie Schools|Training16 Scouting11 Industry-14 TeachingStaff:March15|Trainees learn to read terrain and carry equipment over long rounds.
GolfClub|ClubhouseFunctions|Clubhouse Functions|CivicBuilding16 Happiness5 Trade-15 HighTrust:Growth14|The club opens its meeting rooms to neighbourhood gatherings.
GolfClub|WaterStewardship|Water Stewardship|Food15 TaxDiscontent-12 Trade-14 ShortMeals:Harvest16|The club releases water for growers during food shortages.
GolfClub|VisitorCottages|Visitor Cottages|Housebuilding16 Trade12 Timber-15 CommercialStaff:Hauling15|Small cottages receive visitors and their equipment on tournament days.
GolfClub|PracticeGreens|Practice Greens|Research15 Recovery12 FarmBuilding-14 FullMeals:Happiness5|Residents practise precise movement in an unhurried setting.
ArcheryFederation|BowStandards|Bow Standards|Research16 Archery12 Materials-14|Officials compare draw equipment before approving a competition standard.|bows|1|Approving a bow standard
ArcheryFederation|CircuitHonours|Circuit Honours|Influence16 Trade12 Industry-14 Milestone:Training16|A finished circuit supplies examples for future coaching sessions.|circuits|After an archery circuit is completed
ArcheryFederation|TargetWorkshops|Target Workshops|Timber16 Repairs12 Trade-15 Tools:Materials14|Joiners repair frames so clubs can reuse target stands.
ArcheryFederation|RangeStewards|Range Stewards|Recovery16 Scouting12 March-15 Veterans:Training15|Experienced officials supervise clear approaches to the competition range.
ArcheryFederation|ScoringJudges|Scoring Judges|Research15 Influence11 Trade-15 LowTrust:Happiness5|Independent judges publish disputed results for public review.
ArcheryFederation|ClubQuivers|Club Quivers|Storage16 Industry11 Materials-14 Textiles:Hauling15|Local makers provide common carrying equipment for travelling teams.
ArcheryFederation|DistrictQualifiers|District Qualifiers|Growth15 Training12 Storage-14 TeachingStaff:Archery15|District coaches prepare new entrants for standardised events.
ArcheryFederation|TravellingRanges|Travelling Ranges|March16 CivicBuilding11 Timber-14 CommercialStaff:Trade15|Portable equipment brings competition to visiting markets.
MultiSportCommittee|SelectionCommittee|Selection Committee|Research16 Training12 Trade-14|Delegates compare qualification requirements across several disciplines.|committee|1|Convening the committee
MultiSportCommittee|NationalDelegations|National Delegations|Influence18 Happiness4 Storage-15 Milestone:Growth15|A qualified delegation encourages new families to join local clubs.|delegations|After a delegation qualifies
MultiSportCommittee|SharedTrainingCentres|Shared Training Centres|CivicBuilding16 Recovery12 Materials-15 TeachingStaff:Training15|Specialist coaches share facilities and rest schedules across disciplines.
MultiSportCommittee|TravelContingents|Travel Contingents|March17 Hauling11 Industry-14 Fuel:Trade15|Athletes and equipment travel in coordinated groups between venues.
MultiSportCommittee|AlternateCompetitors|Alternate Competitors|Training16 Recovery12 Growth-15 Veterans:Influence14|Experienced reserves advise new competitors during longer campaigns.
MultiSportCommittee|NationalColours|National Colours|Industry16 Happiness5 Trade-14 Textiles:Influence15|Local makers supply matching clothing to athletes from rival clubs.
MultiSportCommittee|IndependentAppeals|Independent Appeals|TaxDiscontent-12 Research12 Influence-14 LowTrust:Happiness5|An independent hearing reviews disputed selections before departure.
MultiSportCommittee|WelcomeParades|Welcome Parades|Happiness6 Trade10 Hauling-15 HighTrust:Growth15|Residents close a central street to welcome returning competitors.
""";
}
