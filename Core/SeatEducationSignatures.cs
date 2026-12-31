namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterEducationSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.PublicSchoolDistrict].PairBonus.Add(NationEffect.CivicBuilding, 0.12f);
        Governments[Government.PrivateAcademy].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.BoardingSchool].PairBonus.Add(NationEffect.Growth, 0.11f);
        Governments[Government.VocationalCollege].PairBonus.Add(NationEffect.Industry, 0.12f);
        Governments[Government.MilitaryBoardingAcademy].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.OpenUniversity].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.ApprenticeshipGuild].PairBonus.Add(NationEffect.Repairs, 0.12f);
        Governments[Government.LibraryCommonwealth].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.TeachersFederation].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        Governments[Government.InternationalUniversity].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.ScholarshipFoundation].PairBonus.Add(NationEffect.Growth, 0.12f);
        Governments[Government.StudentRepublic].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.LifelongLearningSociety].PairBonus.Add(NationEffect.Training, 0.11f);
        ReadSignatureGroup(additions,EducationSignatures);
    }

    private const string EducationSignatures = """
Meritocracy|AnonymousPapers|Anonymous Papers|Research15 TaxDiscontent-11 Influence-13|Markers see a number in place of each candidate's family name.|papers|1|Drafting examination papers
Meritocracy|AppointmentsList|Appointments List|CivicBuilding16 Training10 Trade-13 Milestone:Roadworks14|The first successful appointments put qualified surveyors in charge of public roads.|appointments|After an official is appointed
Meritocracy|PracticalExaminations|Practical Examinations|Repairs16 Industry11 Construction-14 Tools:Research13|Candidates repair real equipment under an examiner's eye.
Meritocracy|SecondSittings|Second Sittings|Happiness5 Growth10 Research-14 LowTrust:Influence15|A second chance at office restores confidence among overlooked families.
UniversitySenate|FacultySpeakers|Faculty Speakers|Influence15 Research12 Industry-13|Elected speakers carry departmental proposals into senate debates.|senate|1|Convening the faculty senate
UniversitySenate|RecordedResolutions|Recorded Resolutions|Research14 TaxDiscontent-12 Construction-15 Milestone:CivicBuilding16|A binding senate vote settles which teaching facilities to build first.|resolutions|After a faculty resolution passes
UniversitySenate|RotatingFellowships|Rotating Fellowships|Training14 Research13 Trade-14 TeachingStaff:Growth12|Scholars take turns supervising young colleagues across disciplines.
UniversitySenate|TownDelegates|Town Delegates|Happiness5 CivicBuilding11 Research-13 CommercialStaff:Trade15|Local delegates ask faculty to address the commercial needs of their district.
PublicSchoolDistrict|WalkingSurveys|Walking Surveys|Scouting15 Roadworks12 Trade-14|Surveyors follow the paths children take to school before drawing district lines.|district|1|Surveying catchments
PublicSchoolDistrict|NeighbourhoodClassrooms|Neighbourhood Classrooms|CivicBuilding17 Growth10 Materials-14 Milestone:Happiness5|Recognised catchments give families a dependable place to learn nearby.|districts|After a catchment is registered
PublicSchoolDistrict|SchoolCrossingPatrols|School Crossing Patrols|Roadworks16 Recovery11 Hauling-13|Patrols slow loaded carts beside school entrances.
PublicSchoolDistrict|SharedSchoolMeals|Shared School Meals|Food15 Happiness5 Storage-14 ShortMeals:Hauling16|During shortages local carriers prioritise deliveries to school kitchens.
PublicSchoolDistrict|FamilyEnrolmentCards|Family Enrolment Cards|Growth14 Research10 TaxDiscontent13 Displaced:Recovery14|Records travel with displaced families so children can rejoin classes.
PublicSchoolDistrict|BuildingCommittees|Building Committees|Construction16 Repairs10 Industry-15 Tools:CivicBuilding14|Parents and craftspeople maintain schoolrooms between terms.
PublicSchoolDistrict|EveningClassrooms|Evening Classrooms|Research15 Training12 Happiness-5 TeachingStaff:Industry15|Teachers stay late to offer practical training to working households.
PublicSchoolDistrict|SchoolGardens|School Gardens|FarmBuilding16 Harvest12 Timber-14|Pupils tend kitchen plots on land set aside from logging.
PrivateAcademy|EntrancePortfolios|Entrance Portfolios|Research14 Influence13 Trade-14|Applicants submit their best work for a public exhibition.|intake|1|Opening admissions
PrivateAcademy|GraduateSponsors|Graduate Sponsors|Trade16 Growth10 TaxDiscontent13 Milestone:Research15|Former pupils sponsor places for promising new researchers.|graduates|After a student graduates
PrivateAcademy|TuitionRemission|Tuition Remission|Happiness6 Research10 Storage-13 LowReserves:Growth14|The academy draws down reserves to keep struggling families enrolled.
PrivateAcademy|GuestMasters|Guest Masters|Training16 Repairs11 Trade-15 Tools:Industry14|Visiting craftspeople teach pupils on the academy's equipment.
PrivateAcademy|PrizeExhibitions|Prize Exhibitions|Influence17 Trade9 Research-15 CommercialStaff:Happiness5|Merchants host public exhibitions of accomplished pupils' work.
PrivateAcademy|PreparatoryTutors|Preparatory Tutors|Research16 Growth11 Industry-15 TeachingStaff:Training13|Tutors help new entrants acquire practical skills before term begins.
PrivateAcademy|PatronsGallery|Patrons Gallery|CivicBuilding17 Influence10 Housebuilding-15 Surplus:Materials12|Wealthy patrons commission a gallery to display student work.
PrivateAcademy|ScholarLodgings|Scholar Lodgings|Housebuilding16 Recovery11 Trade-15 Displaced:Happiness5|Scholarship lodgings offer a quiet refuge for students without a settled home.
BoardingSchool|ResidentialWardens|Residential Wardens|Housebuilding15 Recovery11 Industry-14|Resident staff arrange quiet sleeping quarters for incoming boarders.|house|2|Establishing a boarding house
BoardingSchool|AlumniLetters|Alumni Letters|Influence16 Happiness4 Storage-13 Milestone:Trade15|The first departing class connects school households to distant markets.|alumni|After a boarder becomes an alumnus
BoardingSchool|DormitoryWorkshops|Dormitory Workshops|Repairs17 Materials10 Research-14 Tools:Industry13|Boarders maintain furniture in a supervised workshop.
BoardingSchool|CommonSupper|Common Supper|Food16 Growth10 Trade-15 ShortMeals:Recovery16|The school serves an evening meal to residents who would otherwise go hungry.
BoardingSchool|VisitingWeekends|Visiting Weekends|Happiness6 Roadworks9 Training-14|Family visits keep local roads busy and interrupt scheduled drills.
BoardingSchool|HouseCompetitions|House Competitions|Training16 March12 Recovery-15 Veterans:Happiness5|Former soldiers referee friendly contests between residential houses.
BoardingSchool|LinenStores|Linen Stores|Storage16 Recovery12 Trade-15 Textiles:Housebuilding14|Clean bedding and curtains are held back for newly occupied rooms.
BoardingSchool|StudyHallDuty|Study Hall Duty|Research16 CivicBuilding10 Happiness-4 TeachingStaff:Influence13|Resident teachers supervise evening study and welcome visiting scholars.
VocationalCollege|EmployerSyllabuses|Employer Syllabuses|Research15 Industry12 Trade-16|Employers send experienced makers to design courses around open jobs.|course|1|Designing a training course
VocationalCollege|PlacementContracts|Placement Contracts|Growth14 Training12 Storage-15 Milestone:Industry16|Successful work placements persuade workshops to expand production.|placements|After a worker is placed
VocationalCollege|DayRelease|Day Release|Happiness5 Training13 Industry-14 TeachingStaff:Research14|Workers spend one shift each week studying with a tutor.
VocationalCollege|MachineShopPractice|Machine Shop Practice|Industry15 Repairs12 Materials-14 Tools:Training15|Students learn to maintain equipment before operating it on a paid shift.
VocationalCollege|BuilderPlacements|Builder Placements|Construction16 Housebuilding10 FarmBuilding-14 Displaced:Repairs15|Trainees work beside builders restoring damaged homes.
VocationalCollege|FieldQualifications|Field Qualifications|Harvest15 FarmBuilding12 Research-14 FullMeals:Trade14|Growers assess trainees on working farms and market their surplus.
VocationalCollege|TradeConversions|Trade Conversions|Repairs14 Growth13 Training-14 Veterans:Industry16|Former soldiers learn to apply maintenance skills in civilian workshops.
VocationalCollege|InstructorExchanges|Instructor Exchanges|Training15 Influence11 Trade-14 IndustrialStaff:Materials14|Factories lend instructors who know how to reduce wasted materials.
MilitaryBoardingAcademy|CadetIntake|Cadet Intake|Training17 Growth9 Industry-14|Residential places bring new recruits into supervised instruction.|cadre|1|Opening cadet training
MilitaryBoardingAcademy|ExerciseDebriefs|Exercise Debriefs|Research15 March11 Recovery-13 Milestone:Infantry15|Reviewing a finished exercise helps foot companies coordinate movement.|exercises|After a leadership exercise is completed
MilitaryBoardingAcademy|MapRoomDuty|Map Room Duty|Scouting16 Research12 Archery-14 TeachingStaff:March14|Instructors ask cadets to plan a march from incomplete maps.
MilitaryBoardingAcademy|CadetFirstAid|Cadet First Aid|Recovery18 Training10 Damage-14 Mobilised:Upkeep-12|Trainees support field care during large call-ups.
MilitaryBoardingAcademy|QuartermasterClasses|Quartermaster Classes|Hauling15 Storage13 March-14 Textiles:Upkeep-12|Cadets learn to account for uniforms and pack supplies efficiently.
MilitaryBoardingAcademy|VeteranHousemasters|Veteran Housemasters|Training15 Happiness5 Upkeep14 Veterans:Infantry14|Retired officers teach drill and supervise residential houses.
MilitaryBoardingAcademy|CommandRotations|Command Rotations|Infantry13 Archery13 Training-14 LowTrust:Influence14|Cadets take turns leading peers in different branches.
MilitaryBoardingAcademy|EngineeringExercises|Engineering Exercises|Fortification16 Repairs12 Industry-15 Tools:Siege14|Training companies build and dismantle practice defences.
OpenUniversity|CorrespondenceCourses|Correspondence Courses|Research15 Hauling10 Trade-13|Tutors send course materials with regular consignments to distant settlements.|distance|1|Launching a distance course
OpenUniversity|CompletionAwards|Completion Awards|Influence15 Growth10 Materials-13 Milestone:Industry16|A recognised adult qualification opens the workshop floor to new specialists.|completions|After a distance course is completed
OpenUniversity|WeekendTutorials|Weekend Tutorials|Training16 Happiness4 Harvest-14 TeachingStaff:Research15|Part-time students attend short tutorials between working weeks.
OpenUniversity|BorrowedClassrooms|Borrowed Classrooms|CivicBuilding15 Storage11 Influence-14 LowReserves:Research15|Local halls host courses when the university cannot afford new rooms.
OpenUniversity|HomeStudyGrants|Home Study Grants|Housebuilding15 Research12 TaxDiscontent14 Displaced:Growth13|Families receive support to make space for study in new homes.
OpenUniversity|PortableReadingCases|Portable Reading Cases|Hauling16 Research10 Storage-14 Textiles:Scouting14|Travelling students carry cloth cases of field guides.
OpenUniversity|CreditTransfers|Credit Transfers|Growth14 Training13 Trade-14 IndustrialStaff:Repairs15|Workers carry evidence of practical study from one workshop to another.
OpenUniversity|OpenDemonstrations|Open Demonstrations|Happiness5 Influence11 Industry-12 CommercialStaff:Trade14|Market crowds gather to watch demonstrations by adult learners.
ApprenticeshipGuild|ApprenticeRolls|Apprentice Rolls|Training16 Industry11 Trade-14|The register matches new hands with available master craftspeople.|register|1|Opening an apprenticeship register
ApprenticeshipGuild|JourneymanPieces|Journeyman Pieces|Repairs16 Influence11 Materials-15 Milestone:Industry16|A finished demonstration piece qualifies a new master to direct production.|masters|After an apprentice qualifies as a master
ApprenticeshipGuild|PairedWorkbenches|Paired Workbenches|Industry16 Training11 Storage-14 Tools:Repairs15|Two workers share tools while the apprentice learns each operation.
ApprenticeshipGuild|LodgingAllowance|Lodging Allowance|Housebuilding16 Growth10 TaxDiscontent14 Displaced:Happiness5|The guild helps apprentices find rooms near their mentors.
ApprenticeshipGuild|CraftLineages|Craft Lineages|Research15 Repairs12 Trade-16 TeachingStaff:Influence14|Experienced hands record who passed down each specialised technique.
ApprenticeshipGuild|SharedMistakes|Shared Mistakes|Materials16 Research10 Industry-14 LowReserves:Repairs15|Students learn from broken pieces before reaching for fresh materials.
ApprenticeshipGuild|RotatingMasters|Rotating Masters|Training16 March10 Construction-14 Veterans:Recovery14|Senior craftspeople move between worksites to supervise unfamiliar tasks.
ApprenticeshipGuild|WorkshopInheritance|Workshop Inheritance|Growth15 Storage10 Trade-14 Late:Industry16|Apprentices preserve tools and eventually take over established workshops.
LibraryCommonwealth|LibraryShelving|Library Shelving|Storage17 CivicBuilding11 Timber-15|Carpenters fit new public rooms with durable shelves.|shelves|1|Opening the first library
LibraryCommonwealth|InterlibraryLoans|Interlibrary Loans|Research15 Hauling12 Trade-14 Milestone:Influence16|A working loan network attracts readers from neighbouring settlements.|loans|After a library loan is recorded
LibraryCommonwealth|ChildrensCollections|Children's Collections|Growth16 Happiness4 Storage-14 TeachingStaff:Research15|Teachers select stories and reference books for growing families.
LibraryCommonwealth|RepairBindery|Repair Bindery|Repairs17 Storage10 Industry-14 Textiles:Materials13|A cloth binding workshop returns damaged volumes to circulation.
LibraryCommonwealth|MarketReadingRooms|Market Reading Rooms|Trade14 Research11 Influence-13 CommercialStaff:Happiness5|Readers consult catalogues and price records beside busy markets.
LibraryCommonwealth|DepositoryCopies|Depository Copies|Storage19 Research9 Hauling-14 CapitalLost:Recovery16|Duplicate reference works preserve essential instructions away from the capital.
LibraryCommonwealth|LibraryCouriers|Library Couriers|March16 Hauling11 Upkeep13|Paid runners carry requests between distant reading rooms.
LibraryCommonwealth|PracticalHandbooks|Practical Handbooks|Construction14 Repairs12 Research-13 Tools:Industry14|Illustrated loan copies help workers maintain equipment and buildings.
TeachersFederation|CircuitPlanners|Circuit Planners|Roadworks15 Scouting11 Trade-14|Organisers trace a teaching route through underserved settlements.|circuit|1|Planning a teaching circuit
TeachersFederation|TravellingLessons|Travelling Lessons|Research16 March10 Storage-14 Milestone:Growth15|A completed district visit brings teaching within reach of more families.|visits|After a teaching visit is completed
TeachersFederation|SubstituteRegisters|Substitute Registers|Training16 Recovery11 Industry-14 TeachingStaff:Happiness5|Stand-in teachers give exhausted staff a chance to rest.
TeachersFederation|SchoolhouseHosts|Schoolhouse Hosts|Housebuilding15 Happiness5 Trade-16 Displaced:Recovery14|Host families set aside rooms for travelling instructors and displaced pupils.
TeachersFederation|PortableBlackboards|Portable Blackboards|Materials14 Hauling11 Timber-13 Tools:Research15|Light frames make a classroom possible wherever teachers stop.
TeachersFederation|LocalTeachingStipends|Local Teaching Stipends|Growth14 Research12 TaxDiscontent15 LowTrust:Influence14|Small stipends keep trusted local tutors in isolated communities.
TeachersFederation|ReadingWagons|Reading Wagons|Hauling16 Storage11 March-15 Textiles:Research14|Canvas covers protect books and exercises on the longer circuits.
TeachersFederation|SeasonalLessons|Seasonal Lessons|Food14 Harvest13 Research-15 ShortMeals:Foraging15|Teachers adapt lessons to harvesting and gathering when meals run short.
InternationalUniversity|ExchangeSecretaries|Exchange Secretaries|Influence17 Trade10 Research-14|A permanent office handles applications from partner institutions.|exchange|2|Establishing an exchange office
InternationalUniversity|JointDegrees|Joint Degrees|Research16 Growth10 Industry-14 Milestone:Influence16|Completed exchanges establish qualifications recognised by both partners.|exchanges|After an academic exchange is completed
InternationalUniversity|VisitingScholarHomes|Visiting Scholar Homes|Housebuilding17 Happiness4 Materials-13 HighTrust:Research14|Local households make room for visiting scholars and their families.
InternationalUniversity|TranslationFellows|Translation Fellows|Research14 Trade12 Training-14 TeachingStaff:Influence15|Faculty translate lectures and commercial terms for foreign visitors.
InternationalUniversity|ArrivalBursaries|Arrival Bursaries|Sailing15 Recovery11 TaxDiscontent14 Displaced:Happiness5|New arrivals receive passage and time to settle after long voyages.
InternationalUniversity|InternationalColloquia|International Colloquia|CivicBuilding16 Influence12 Industry-15 Surplus:Trade14|A well-funded meeting hall brings scholars and merchants together.
InternationalUniversity|SharedFieldwork|Shared Fieldwork|Scouting16 March11 Trade-15 Tools:Research14|Mixed survey teams compare regional observations using common instruments.
InternationalUniversity|ReturningLecturers|Returning Lecturers|Training15 Research12 Sailing-14 CommercialStaff:Industry13|Scholars returning from abroad teach workshop methods they saw overseas.
ScholarshipFoundation|BursaryApplications|Bursary Applications|Research15 Happiness4 Trade-13|Applicants demonstrate promise without paying an entrance fee.|foundation|1|Opening scholarship applications
ScholarshipFoundation|AwardRegister|Award Register|Influence15 Training12 Storage-14 Milestone:Research17|An awarded scholarship lets a promising researcher continue studying.|awards|After a scholarship is awarded
ScholarshipFoundation|HardshipAllowances|Hardship Allowances|Recovery16 Growth11 TaxDiscontent15 LowReserves:Happiness6|Trustees support students whose households cannot meet living expenses.
ScholarshipFoundation|ToolScholarships|Tool Scholarships|Industry16 Repairs10 Trade-14 Tools:Training15|The foundation supplies equipment to students entering skilled trades.
ScholarshipFoundation|MealStipends|Meal Stipends|Food16 Happiness4 Storage-15 ShortMeals:Recovery16|A meal allowance keeps vulnerable learners fed through shortages.
ScholarshipFoundation|RuralPlaces|Rural Places|FarmBuilding15 Roadworks11 CivicBuilding-14 TeachingStaff:Harvest15|Rural scholars return to teach practical skills in farming districts.
ScholarshipFoundation|DonorMatches|Donor Matches|Trade14 Influence12 Construction-14 Surplus:Research15|Merchants match public contributions to the scholarship fund.
ScholarshipFoundation|EmergencyAccommodation|Emergency Accommodation|Housebuilding17 Recovery10 Industry-15 Displaced:Growth15|A reserve of rooms lets displaced students remain in education.
StudentRepublic|SocietyCharters|Society Charters|CivicBuilding16 Influence10 Research-14|Clubs gain meeting rooms and a place on the student council.|union|1|Registering student societies
StudentRepublic|StudentReferenda|Student Referenda|Happiness5 TaxDiscontent-12 Training-14 Milestone:Research15|A successful ballot releases funds for student research priorities.|ballots|After a student ballot is held
StudentRepublic|CampusNewspapers|Campus Newspapers|Research15 Influence10 Materials-14 LowTrust:Happiness5|Independent student reporters publish council proceedings and grievances.
StudentRepublic|CooperativeCanteens|Cooperative Canteens|Food15 Storage12 Trade-14 ShortMeals:Hauling15|Students pool provisions and organise deliveries when supplies fall short.
StudentRepublic|SportsSocieties|Sports Societies|Training15 Recovery12 Research-14 Veterans:March14|Former soldiers oversee endurance events and safe recovery sessions.
StudentRepublic|TenantAssemblies|Tenant Assemblies|Housebuilding16 Growth9 Industry-13 Displaced:Happiness5|Student tenants negotiate rooms for newcomers without accommodation.
StudentRepublic|DebatingUnions|Debating Unions|Influence17 Research10 Happiness-4 TeachingStaff:Training15|Tutors moderate public contests between competing student platforms.
StudentRepublic|WorkshopSocieties|Workshop Societies|Repairs15 Industry13 Trade-15 Tools:CivicBuilding14|Practical clubs repair classrooms and make fittings for public halls.
LifelongLearningSociety|RetrainingCentres|Retraining Centres|Training16 CivicBuilding12 Industry-15|Workers take time away from their old jobs to learn new skills.|retrain|1|Opening a retraining centre
LifelongLearningSociety|SecondCareers|Second Careers|Growth14 Research12 Trade-15 Milestone:Industry16|A successful career change gives employers a model for filling vacancies.|careers|After a worker changes careers
LifelongLearningSociety|PriorLearningCredits|Prior Learning Credits|Research15 Training11 Storage-13 Veterans:Repairs15|Service records count toward civilian maintenance qualifications.
LifelongLearningSociety|FlexibleShifts|Flexible Shifts|Happiness5 Growth11 Industry-15 TeachingStaff:Training14|Shorter shifts give adults time to attend scheduled classes.
LifelongLearningSociety|WorkTrials|Work Trials|Industry15 Repairs13 Research-14 Tools:Construction14|Workers try their skills on equipped maintenance and building crews.
LifelongLearningSociety|ReturnerGrants|Returner Grants|Recovery16 Training10 TaxDiscontent14 Arrears:Happiness5|Grants bridge the gap between jobs when wages are overdue.
LifelongLearningSociety|NeighbourhoodTutors|Neighbourhood Tutors|CivicBuilding15 Research11 Trade-14 Displaced:Growth14|Local tutors help newly settled families find suitable work.
LifelongLearningSociety|RetirementWorkshops|Retirement Workshops|Repairs16 Influence11 Growth-14 Late:Research16|Retired specialists preserve advanced techniques for later generations.
""";
}
