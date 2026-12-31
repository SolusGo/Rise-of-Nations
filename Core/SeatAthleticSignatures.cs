namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterAthleticSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.SportClimbingFederation].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.AthleticsFederation].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.SwimmingFederation].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.TennisAcademy].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.BadmintonClub].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.VolleyballClub].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.TableTennisAssociation].PairBonus.Add(NationEffect.Research, 0.11f);
        ReadSignatureGroup(additions,AthleticSignatures);
    }

    private const string AthleticSignatures = """
RugbyUnion|ForwardDrills|Forward Drills|Infantry16 Training12 March-15|Forwards practise bearing weight and responding to a shared call.|scrum|1|Organising forward drills
RugbyUnion|TryCelebrations|Try Celebrations|Happiness5 Trade11 Growth-14 Milestone:Influence16|The first try gives local supporters a story to share beyond the club.|tries|After a try is scored
RugbyUnion|BacklineAngles|Backline Angles|March17 Scouting11 Recovery-14 TeachingStaff:Research15|Coaches diagram how a running line can open space for a teammate.
RugbyUnion|ReplacementBenches|Replacement Benches|Recovery16 Training11 Trade-14 Veterans:Infantry15|Experienced players guide replacements through the demands of a close contest.
WrestlingLeague|RingsidePromotions|Ringside Promotions|Influence17 Trade10 Materials-14|Promoters advertise a developing rivalry before booking the arena.|promo|1|Promoting a wrestling match
WrestlingLeague|ChampionRoll|Champion Roll|Research15 Happiness5 Growth-14 Milestone:Influence15|Completed matches supply a record of championship contenders.|cards|After a wrestling match is completed
WrestlingLeague|RehearsalPartners|Rehearsal Partners|Training16 Recovery12 Trade-14 Veterans:Infantry15|Experienced partners help performers coordinate demanding routines.
WrestlingLeague|TouringCostumes|Touring Costumes|Industry15 Influence12 Storage-15 Textiles:Trade14|Local makers outfit visiting performers with distinctive colours.
SportClimbingFederation|BelayInstruction|Belay Instruction|Training16 Recovery12 Industry-14|Partners rehearse communication before attempting a longer climb.|belay|1|Opening a lead climbing course
SportClimbingFederation|FinalRouteRecords|Final Route Records|Research16 Influence11 Trade-15 Milestone:Training15|A completed final gives coaches a reference for qualifying standards.|finals|After a final climb is completed
SportClimbingFederation|EnduranceCircuits|Endurance Circuits|March16 Training11 Growth-14 FullMeals:Recovery15|Athletes alternate sustained movement with scheduled rest periods.
SportClimbingFederation|HoldWorkshops|Hold Workshops|Repairs16 Materials11 Industry-15 Tools:CivicBuilding14|Local fitters maintain the fittings used on climbing walls.
SportClimbingFederation|CliffSurveys|Cliff Surveys|Scouting17 Quarrying10 Construction-14 Veterans:March15|Survey teams identify usable routes before development begins.
SportClimbingFederation|RopeInventories|Rope Inventories|Storage16 Recovery12 Trade-14 Textiles:Repairs15|The federation records each rope assigned to a training group.
SportClimbingFederation|QualificationOpens|Qualification Opens|Influence16 Happiness4 Research-14 CommercialStaff:Trade15|Visiting merchants sponsor open events for aspiring competitors.
SportClimbingFederation|RouteReaders|Route Readers|Scouting16 Research13 March-15 TeachingStaff:Training14|Instructors teach climbers to plan a sequence before leaving the ground.
AthleticsFederation|TrackClinics|Track Clinics|Training17 March11 Trade-15|Specialist coaches compare starts and pacing with new runners.|clinic|1|Holding a track clinic
AthleticsFederation|MedalTables|Medal Tables|Influence16 Growth11 Materials-14 Milestone:Happiness6|A local medal gives families an occasion to celebrate shared training.|medals|After a medal is won
AthleticsFederation|ThrowingCircles|Throwing Circles|Training16 Archery11 Industry-15 Veterans:Scouting15|Range instructors help athletes judge distance and direction.
AthleticsFederation|RelayExchanges|Relay Exchanges|March16 Hauling12 Research-14 FullMeals:Recovery15|Runners practise handing over a baton at speed.
AthleticsFederation|FieldEquipmentCrews|Field Equipment Crews|Repairs18 Materials12 Trade-15 Tools:CivicBuilding14|Crews inspect and repair shared equipment between events.
AthleticsFederation|DistanceSquads|Distance Squads|March17 Recovery11 Growth-15 Displaced:Happiness5|Community running groups welcome newcomers on familiar routes.
AthleticsFederation|JumpingPits|Jumping Pits|Construction15 Training12 Quarrying-14 TeachingStaff:Research15|Coaches measure takeoff positions and compare practice jumps.
AthleticsFederation|ClubMeets|Club Meets|Trade16 Happiness4 Industry-15 CommercialStaff:Influence16|Local traders support fixtures between neighbouring clubs.
SwimmingFederation|LaneAllocation|Lane Allocation|Research14 Training12 Trade-15|Officials share pool time among individual swimmers and relay squads.|lanes|1|Reserving pool lanes
SwimmingFederation|RelayStandards|Relay Standards|Training16 Influence11 Growth-15 Milestone:Happiness5|A qualifying relay makes a local squad eligible for wider recognition.|relays|After a relay team qualifies
SwimmingFederation|PoolEngineers|Pool Engineers|Repairs16 CivicBuilding12 Materials-15 Tools:Construction15|Engineers maintain the shared facilities between training sessions.
SwimmingFederation|OpenWaterWatches|Open Water Watches|Scouting17 Sailing10 Trade-15 Veterans:Recovery15|Experienced observers keep watch over swimmers beyond the pool.
SwimmingFederation|RestIntervals|Rest Intervals|Recovery18 Training9 Industry-15 FullMeals:March14|Squads alternate effort and recovery across practice sessions.
SwimmingFederation|SwimSchools|Swim Schools|Growth16 Happiness4 Trade-13 TeachingStaff:Training16|Local instructors reserve introductory sessions for families.
SwimmingFederation|LaneMarkers|Lane Markers|Materials15 Scouting13 Storage-15 Textiles:Repairs14|Teams use visible cloth markers to separate training lanes.
SwimmingFederation|VisitingSquads|Visiting Squads|Influence16 Trade12 Food-15 Surplus:CivicBuilding14|Host communities set aside accommodation and meals for visiting teams.
TennisAcademy|PrivateCoaching|Private Coaching|Training16 Research11 Trade-15|Individual coaches build practice sessions around each player's recent results.|coach|1|Hiring a tennis coach
TennisAcademy|TitleHonours|Title Honours|Influence17 Happiness4 Materials-14 Milestone:Trade16|Winning a tournament brings new spectators to the academy.|titles|After a tournament title is won
TennisAcademy|TournamentCalendars|Tournament Calendars|March16 Recovery12 Storage-14 CommercialStaff:Trade15|Players reserve travel time between competitions and practice weeks.
TennisAcademy|StringingRooms|Stringing Rooms|Repairs16 Industry12 Trade-15 Textiles:Materials14|Technicians recover usable frames and replace worn strings.
TennisAcademy|CourtSurfaces|Court Surfaces|Construction16 Repairs11 Quarrying-14 Tools:Training15|Maintenance teams prepare several surfaces for regular practice.
TennisAcademy|MatchAnalysts|Match Analysts|Research16 Scouting11 Growth-15 TeachingStaff:Training14|Instructors compare service patterns with each player's preferred returns.
TennisAcademy|TravelScholarships|Travel Scholarships|Growth15 Influence10 TaxDiscontent15 LowReserves:Happiness5|Players with little money can still travel to qualifying events.
TennisAcademy|PracticePartners|Practice Partners|Training15 Happiness5 Industry-14 Veterans:Recovery14|Senior players mentor newcomers during regular practice sets.
BadmintonClub|PairSelection|Pair Selection|Research16 Training11 Influence-14|Coaches look for partners whose strengths cover different areas of the court.|pairs|1|Running doubles drills
BadmintonClub|DoublesHonours|Doubles Honours|Happiness5 Influence12 Industry-14 Milestone:Trade15|A winning partnership attracts local sponsors and new spectators.|wins|After a badminton victory
BadmintonClub|SinglesLadder|Singles Ladder|Training16 March12 Research-14 HighTrust:Growth15|Players challenge neighbours to improve their standing on an open ladder.
BadmintonClub|RacketServices|Racket Services|Repairs16 Materials11 Trade-14 Tools:Industry15|A shared workshop keeps lightweight equipment in use.
BadmintonClub|EveningHallSlots|Evening Hall Slots|CivicBuilding17 Happiness4 Training-14 Fuel:Recovery14|Extended hall access lets workers choose quieter practice hours.
BadmintonClub|ShuttleSupplies|Shuttle Supplies|Storage16 Trade12 Materials-15 Textiles:Hauling14|Merchants keep delicate match equipment packed between journeys.
BadmintonClub|PartnerRotations|Partner Rotations|March15 Recovery12 Industry-14 TeachingStaff:Training15|Instructors rotate learners through front and rear court responsibilities.
BadmintonClub|NeighbourhoodChallenges|Neighbourhood Challenges|Influence15 Growth12 Trade-14 Displaced:Happiness5|New residents can join a local pair for a friendly competition.
VolleyballClub|ReceptionDrills|Reception Drills|Training17 Recovery11 Industry-14|Players rehearse the first pass before changing positions.|receive|1|Training serve reception
VolleyballClub|SetLeaders|Set Leaders|Influence16 Training11 Research-15 Milestone:Happiness5|Winning a set raises confidence in the designated leaders.|sets|After a volleyball set is won
VolleyballClub|RotationCharts|Rotation Charts|Research16 March10 Trade-14 TeachingStaff:Training16|Coaches show players how responsibilities change as the team rotates.
VolleyballClub|BlockingPairs|Blocking Pairs|Infantry15 Recovery12 March-14 Veterans:Training15|Paired defenders learn to close space together.
VolleyballClub|SpecialistSetters|Specialist Setters|Scouting15 Training13 Growth-14 FullMeals:March14|Setters read their teammates' movement before choosing a pass.
VolleyballClub|NetWorkshops|Net Workshops|Repairs16 Materials12 Trade-14 Textiles:Industry15|Local makers keep nets stretched and ready for shared use.
VolleyballClub|CommunityLeagues|Community Leagues|Growth15 Happiness5 Industry-14 Displaced:Influence15|Teams invite new households into established neighbourhood competitions.
VolleyballClub|TournamentHalls|Tournament Halls|CivicBuilding17 Trade11 Timber-15 CommercialStaff:Hauling14|Visiting teams and market vendors share a covered venue.
TableTennisAssociation|SpinPractice|Spin Practice|Research16 Training12 Industry-15|Players compare how different strokes affect the returning ball.|spin|1|Organising spin drills
TableTennisAssociation|RubberRecords|Rubber Records|Influence16 Storage10 Trade-14 Milestone:Training16|A recorded win gives coaches a complete example of a favourable matchup.|rubbers|After a table tennis match is won
TableTennisAssociation|CounterattackClasses|Counterattack Classes|March15 Scouting12 Recovery-14 TeachingStaff:Research14|Instructors demonstrate how to recognise a change of pace.
TableTennisAssociation|DefensiveExchanges|Defensive Exchanges|Training16 Recovery13 Trade-15 FullMeals:Happiness5|Long practice rallies reward controlled movement and concentration.
TableTennisAssociation|TableMakers|Table Makers|Timber16 Industry12 Materials-15 Tools:Repairs15|A local workshop builds and levels tables for competition.
TableTennisAssociation|DistrictLadders|District Ladders|Happiness5 Influence11 Storage-14 CommercialStaff:Trade15|Neighbourhood rankings give small businesses a reason to sponsor fixtures.
TableTennisAssociation|PortableSets|Portable Sets|Hauling16 Growth11 Trade-14 Displaced:Recovery14|Portable tables bring organised recreation to recently settled districts.
TableTennisAssociation|UmpireSchools|Umpire Schools|Training16 TaxDiscontent-11 Research-14 LowTrust:Influence15|Independent officials explain rulings to disputing clubs.
""";
}
