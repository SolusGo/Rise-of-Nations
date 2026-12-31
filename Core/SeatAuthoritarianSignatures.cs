namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterAuthoritarianSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.CorporateDictatorship].PairBonus.Add(NationEffect.Trade, 0.09f);
        Governments[Government.RevolutionaryDirectorate].PairBonus.Add(NationEffect.CivicBuilding, 0.09f);
        Governments[Government.MilitaryJunta].PairBonus.Add(NationEffect.March, 0.08f);
        Governments[Government.SurveillanceRepublic].PairBonus.Add(NationEffect.Scouting, 0.09f);
        Governments[Government.AuthoritarianFederation].PairBonus.Add(NationEffect.Roadworks, 0.09f);
        Governments[Government.EmergencyProtectorate].PairBonus.Add(NationEffect.Recovery, 0.09f);
        Governments[Government.BureaucraticAbsolutism].PairBonus.Add(NationEffect.TaxDiscontent, -0.09f);
        Governments[Government.NationalUnityState].PairBonus.Add(NationEffect.Happiness, 3f);
        Governments[Government.CommandEconomyState].PairBonus.Add(NationEffect.Industry, 0.09f);
        Governments[Government.ExecutivePresidency].PairBonus.Add(NationEffect.Construction, 0.09f);
        Governments[Government.ImperialViceroyalty].PairBonus.Add(NationEffect.Influence, 0.09f);
        Governments[Government.ManagedDemocracy].PairBonus.Add(NationEffect.TaxDiscontent, -0.08f);
        Governments[Government.StrongmanRepublic].PairBonus.Add(NationEffect.Influence, 0.1f);
        Governments[Government.PermanentMobilisationState].PairBonus.Add(NationEffect.Training, 0.09f);
        Governments[Government.DissolvingAutocracy].PairBonus.Add(NationEffect.CivicBuilding, 0.09f);
        ReadSignatureGroup(additions,AuthoritarianSignatures);
    }

    private const string AuthoritarianSignatures = """
CorporateDictatorship|FoundingShares|Founding Shares|Industry12 Trade9 Influence-9|New shareholders finance factories in return for seats once held by officials.|concession|1|Chartering a shareholder
CorporateDictatorship|EmployeeTrust|Employee Trust|Happiness4 Recovery8 Trade-8 HighTrust:Industry9|Employees pool shares to fund sick leave and reward a trusted board with extra shifts.|trustees|1|Forming the workers' trust
CorporateDictatorship|UtilitiesFranchise|Utilities Franchise|CivicBuilding14 Repairs8 TaxDiscontent10|A franchise fee keeps essential services running at the expense of subscribers.
CorporateDictatorship|WarehouseVotes|Warehouse Votes|Storage17 Hauling7 Growth-10|The warehouse bloc secures land for freight depots before new families can settle.
CorporateDictatorship|DividendWarrants|Dividend Warrants|Trade13 Growth7 Storage-9 Surplus:Happiness3|Shareholders release stocks to pay family dividends and share windfalls in prosperous years.
CorporateDictatorship|NonvotingResearchStock|Nonvoting Research Stock|Research14 Materials8 Influence-8|Labs buy specialist supplies with capital that gives investors no say in public policy.
CorporateDictatorship|ControllingInterest|Controlling Interest|Construction11 Industry11 Happiness-4|A majority owner can approve a new production line over local objections.
CorporateDictatorship|PortShareRegister|Port Share Register|Shipbuilding13 Sailing10 Roadworks-10|Shipowners on the governing board direct capital away from inland routes.
RevolutionaryDirectorate|CadreInstitutes|Cadre Institutes|Training11 CivicBuilding12 Industry-10|Experienced organisers leave the shop floor to teach the first generation of public officials.|cadres|1|Training revolutionary administrators
RevolutionaryDirectorate|FoundingPledges|Founding Pledges|TaxDiscontent-11 Growth8 Influence-9 HighTrust:Construction10|Honouring early promises limits central authority and recruits volunteers when the public approves.
RevolutionaryDirectorate|BarricadeReuse|Barricade Reuse|Materials12 Repairs10 Fortification-11|Work crews dismantle old barricades to rebuild damaged neighbourhoods.
RevolutionaryDirectorate|RevolutionaryPress|Revolutionary Press|Influence13 Research9 Timber-10|Publishing decrees and arguments for reform consumes the printers' wood supply.
RevolutionaryDirectorate|PublicKitchensCharter|Public Kitchens Charter|Food12 Happiness3 Trade-8 ShortMeals:Recovery10|Former relief committees reserve market produce for kitchens and nurse underfed neighbours.
RevolutionaryDirectorate|VeteransInOffice|Veterans in Office|Infantry10 TaxDiscontent-9 Training-8|Respected former fighters settle pay disputes while their units train without them.
RevolutionaryDirectorate|AssemblyWorkshops|Assembly Workshops|Industry13 Construction8 Research-10|Revolutionary committees turn meeting rooms into workshops before funding laboratories.
RevolutionaryDirectorate|OldGuardRetirement|Old Guard Retirement|Recovery13 Housebuilding8 Upkeep8|Retirement cottages reward early supporters and leave the treasury paying pensions.
MilitaryJunta|BranchSecretariat|Branch Secretariat|TaxDiscontent-9 Training12 Influence-10|Negotiators reconcile competing pay claims and surrender independent control over officer courses.|summit|1|Mediating service terms
MilitaryJunta|AdmiraltyRotation|Admiralty Rotation|Sailing14 Shipbuilding9 Fortification-11|A turn in the chair gives naval commanders first claim on defensive timber.
MilitaryJunta|GeneralStaffRotation|General Staff Rotation|Infantry13 March9 Sailing-9|Army officers transfer pilots and navigators to overland columns.
MilitaryJunta|EngineerRotation|Engineer Rotation|Roadworks14 Siege8 Training-10|Field engineers secure a season of bridge work before cadets return to drill.
MilitaryJunta|JointQuartering|Joint Quartering|Housebuilding11 Recovery10 Storage-11|Rival commands convert surplus storehouses into shared barracks and infirmaries.
MilitaryJunta|SeniorityCalendar|Seniority Calendar|Upkeep-10 Influence11 March-10 LowTrust:Training9|A published command order limits disputes and steadies instruction during unpopular transitions.
MilitaryJunta|BranchDepots|Branch Depots|Storage13 Hauling11 Industry-9|Each service keeps its own supply train and draws mechanics out of workshops.
MilitaryJunta|SharedRangeDays|Shared Range Days|Archery12 TowerDamage11 Food-9|Army and coastal crews practise together on ground previously used for cultivation.
SurveillanceRepublic|PublicWatchStations|Public Watch Stations|Scouting14 CivicBuilding9 Upkeep10|Staffed observation posts give residents a permanent place to report local hazards.|watch|1|Widening public coverage
SurveillanceRepublic|IndependentReviewers|Independent Reviewers|TaxDiscontent-10 Happiness4 Industry-8 LowTrust:Influence12|Reviewers hear appeals against public monitoring and help rebuild lost credibility.
SurveillanceRepublic|PublishedCoverageMaps|Published Coverage Maps|Influence10 Roadworks12 Scouting-9|Publishing district gaps attracts road crews but reduces the value of private reconnaissance.
SurveillanceRepublic|LimitedRetention|Limited Retention|Happiness4 Storage9 Research-8|Discarding old reports frees archive space and reassures residents while shortening the research record.
SurveillanceRepublic|MarketSafetyDesk|Market Safety Desk|Trade14 Recovery7 Hauling-9|Merchants welcome help for injured visitors despite longer waits at market entrances.
SurveillanceRepublic|HarbourLookouts|Harbour Lookouts|TowerDamage14 Sailing8 Shipbuilding-10|Coastal watchers signal hazards to passing ships and require berths that could serve shipwrights.
SurveillanceRepublic|CivicOmbudsman|Civic Ombudsman|TaxDiscontent-12 CivicBuilding8 Influence-10|An independent office checks official charges and can challenge central decisions.
SurveillanceRepublic|PublicIncidentTables|Public Incident Tables|Research12 Repairs11 Trade-10|Reported faults inform maintenance plans and bring unpopular closures at trading centres.
AuthoritarianFederation|TravellingInspectorate|Travelling Inspectorate|Scouting12 Repairs10 Upkeep9|Paid inspectors visit provincial offices and settle outstanding repair requests.|circuit|1|Sending an inspection
AuthoritarianFederation|DelegatedBuildingCodes|Delegated Building Codes|Construction13 Housebuilding9 Influence-11|Local officers approve housing outside the capital's chain of command.
AuthoritarianFederation|RegionalTaxWaivers|Regional Tax Waivers|TaxDiscontent-14 Growth7 Fortification-9|Temporary exemptions encourage settlement and leave less money for federal walls.
AuthoritarianFederation|CapitalInterventionFund|Capital Intervention Fund|CivicBuilding13 Hauling8 Trade-10 LowReserves:Repairs11|Federal agents requisition transport to restore district services when local funds run short.
AuthoritarianFederation|ProvincialRoadBoards|Provincial Road Boards|Roadworks14 Timber8 Research-10|Road boards award local timber contracts and curtail central surveys.
AuthoritarianFederation|ReservedDefencePowers|Reserved Defence Powers|Training11 TowerDamage12 TaxDiscontent10|The centre retains garrison training and bills the host provinces.
AuthoritarianFederation|IndependentGrainStores|Independent Grain Stores|Storage13 Food10 Influence-10 ShortMeals:Hauling12|Provinces guard their own reserves and exchange grain during widespread shortages.
AuthoritarianFederation|DualAppointments|Dual Appointments|Influence11 Research8 Industry-9|Officials posted to two administrations bring local records to the capital and spend less time supervising output.
EmergencyProtectorate|TerritorialReliefFund|Territorial Relief Fund|Recovery13 Housebuilding10 Trade-10|Regional funds pay for temporary homes and emergency care before subsidising merchants.|relief|2|Funding territorial relief
EmergencyProtectorate|InterimGarrison|Interim Garrison|Infantry11 Fortification12 Upkeep12|A temporary command maintains an expensive permanent guard until local defenders are ready.
EmergencyProtectorate|RestorationCalendar|Restoration Calendar|Happiness4 Growth9 Influence-11 HighTrust:CivicBuilding11|Publishing handover dates helps families plan and encourages trusted councils to rebuild.
EmergencyProtectorate|ProtectedConvoys|Protected Convoys|Hauling13 Food9 March-10|Escorts follow relief wagons at the pace of the slowest cart.
EmergencyProtectorate|LocalServiceExams|Local Service Exams|Training13 Research7 Construction-9|Local candidates study for public service instead of joining emergency building teams.
EmergencyProtectorate|RefugeeHostGrants|Refugee Host Grants|Housebuilding14 Recovery7 TaxDiscontent9|Receiving districts build quarters for displaced families with money raised by a special levy.
EmergencyProtectorate|HandoverSurveys|Handover Surveys|Scouting12 Roadworks11 Industry-10|Surveyors check roads and boundaries before returning local workshops to civilian use.
EmergencyProtectorate|MandateReview|Mandate Review|TaxDiscontent-12 Influence8 Training-9 LowTrust:Happiness4|A public mandate review interrupts drill and reassures households demanding a return to self-rule.
BureaucraticAbsolutism|UniformDockets|Uniform Dockets|CivicBuilding13 Trade9 Research-11|Common filing rules clear licence applications but leave little room for experimental projects.|forms|1|Standardising forms
BureaucraticAbsolutism|StampedReceipts|Stamped Receipts|TaxDiscontent-13 Materials9 Hauling-10|A receipt for every issue discourages waste and slows warehouse dispatch.
BureaucraticAbsolutism|PermitDeadlines|Permit Deadlines|Construction14 Housebuilding7 Repairs-9|Offices process new permits before reviewing outstanding maintenance.
BureaucraticAbsolutism|SalariedExaminers|Salaried Examiners|Research13 Training8 TaxDiscontent8|Permanent examiners teach administrators at public expense.
BureaucraticAbsolutism|CentralInspectionManual|Central Inspection Manual|Repairs13 Industry11 Scouting-10|Uniform factory inspections draw surveyors away from the frontier.
BureaucraticAbsolutism|AppealsLadder|Appeals Ladder|Happiness4 TaxDiscontent-8 March-9 LowTrust:Influence11|A formal route for appeals slows emergency orders and restores confidence in disputed rulings.
BureaucraticAbsolutism|ProcurementRegister|Procurement Register|Materials11 Storage12 Trade-9|Registered suppliers deliver predictable quantities and exclude independent sellers.
BureaucraticAbsolutism|CourierReturns|Courier Returns|Hauling12 Influence9 Upkeep9|Paid runners return signed copies of every provincial order.
NationalUnityState|UnityConvention|Unity Convention|Influence11 CivicBuilding10 Industry-9|Invited opposition organisers leave production committees to negotiate seats in the new assembly.|convention|1|Convening opposition delegates
NationalUnityState|MinorityServiceBoards|Minority Service Boards|Recovery12 TaxDiscontent-9 Influence-10 LowTrust:Happiness3|Independent boards resolve service complaints and calm communities suspicious of the coalition.
NationalUnityState|FarmersConcord|Farmers' Concord|Harvest13 Storage9 Trade-10|Farm delegates agree to support the government in return for protected grain reserves.
NationalUnityState|VeteransSettlement|Veterans' Settlement|Infantry11 Recovery10 Upkeep11|Former military associations win funded care for the units they represent.
NationalUnityState|SharedFestivalGrounds|Shared Festival Grounds|Happiness5 Trade8 FarmBuilding-11|Rival societies hold joint fairs on land once marked for farm buildings.
NationalUnityState|ProvincialInclusion|Provincial Inclusion|Roadworks12 Housebuilding10 TaxDiscontent9|An agreement with regional parties funds roads to new housing through national taxation.
NationalUnityState|MixedPlanningTeams|Mixed Planning Teams|Research11 Construction9 March-10|Civilian negotiators and military engineers share a design office while units await orders.
NationalUnityState|LabourGuarantees|Labour Guarantees|Industry13 Growth8 Training-11|A settlement with labour societies protects skilled parents from long training tours.
CommandEconomyState|ProtectedFoodShift|Protected Food Shift|Food12 Harvest9 Industry-11 ShortMeals:Hauling14|Central schedules reserve crews for grain production and call extra wagons during shortages.|ration|1|Reserving a food shift
CommandEconomyState|FoundryQuotas|Foundry Quotas|IronMining15 Industry8 FarmBuilding-10|Foundries fill metal orders before releasing tools for barns and pastures.
CommandEconomyState|DepotTimetables|Depot Timetables|Storage12 Hauling13 Trade-11|Timed depot deliveries give private carriers fewer loading windows.
CommandEconomyState|HousingAllocationOffice|Housing Allocation Office|Housebuilding14 Growth8 Happiness-4|An office assigns homes to larger families despite objections to compulsory relocation.
CommandEconomyState|MachineReplacementCycle|Machine Replacement Cycle|Repairs15 Materials8 Construction-10|Planners reserve new components to replace worn parts on a fixed timetable.
CommandEconomyState|ExportTargets|Export Targets|Trade14 Industry9 Food-10 Surplus:Research10|Export contracts claim food surpluses and pay for research once receipts accumulate.
CommandEconomyState|RegionalBufferStocks|Regional Buffer Stocks|Storage16 Recovery8 Hauling-10|Local reserves let clinics reopen quickly but decentralised deliveries take longer.
CommandEconomyState|PriorityRailbeds|Priority Railbeds|Roadworks15 Quarrying9 Housebuilding-11 Late:Hauling12|Stone goes into transport corridors that support mechanised freight in later ages.
ExecutivePresidency|LegislativeCounsel|Legislative Counsel|TaxDiscontent-10 Research11 Construction-9|Consulting representatives catches expensive errors before a decree can take effect.|consult|1|Consulting the legislature
ExecutivePresidency|ProvisionalDecrees|Provisional Decrees|Construction14 CivicBuilding10 Happiness-5|The president authorises public projects before residents can object.
ExecutivePresidency|TreasuryDirection|Treasury Direction|Storage13 Materials10 TaxDiscontent11|The executive buys supplies before legislators agree on the bill.
ExecutivePresidency|PublicJustification|Public Justification|Influence13 Happiness3 Industry-9 LowTrust:TaxDiscontent-10|Public hearings interrupt shifts and reduce anger when trust in the executive falls.
ExecutivePresidency|EmergencySignature|Emergency Signature|Recovery14 Food8 Trade-10 ShortMeals:Hauling12|A single signature diverts commercial supplies to clinics and dispatches carts when kitchens run short.
ExecutivePresidency|PresidentialWorksCorps|Presidential Works Corps|Roadworks13 Repairs11 Training-10|Engineers under direct executive control restore roads ahead of military exercises.
ExecutivePresidency|SunsetCommission|Sunset Commission|Research11 TaxDiscontent-10 Influence-10|Officials review temporary powers and challenge the president's spending authority.
ExecutivePresidency|MandateEnvoys|Mandate Envoys|Scouting13 Influence10 Upkeep10|A paid travelling staff explains executive decisions and reports regional concerns.
ImperialViceroyalty|TributeAuditorsOffice|Tribute Auditors' Office|Storage13 TaxDiscontent-10 Hauling-9|Independent auditors check tribute loads against inventories before releasing carts.|audit|1|Auditing the viceroy
ImperialViceroyalty|ViceregalProcession|Viceregal Procession|Influence14 Roadworks8 Food-9|Provincial households feed a travelling court that insists on adequate roads.
ImperialViceroyalty|TributeInTimber|Tribute in Timber|Timber15 Trade8 Housebuilding-10|Viceroys ship timber abroad before supplying local carpenters.
ImperialViceroyalty|ProvincialHostels|Provincial Hostels|Recovery12 Growth9 Storage-9|Rest houses attract families along the tribute road and displace public storehouses.
ImperialViceroyalty|LocalRetainers|Local Retainers|Infantry12 Scouting10 Influence-11|Viceroys recruit locally trained escorts whose loyalty belongs to the province.
ImperialViceroyalty|RevenueRemission|Revenue Remission|Harvest12 TaxDiscontent-10 Trade-9 ShortMeals:Food13|Remitting tribute after a poor harvest leaves local grain available for meals.
ImperialViceroyalty|CourtAppointees|Court Appointees|CivicBuilding12 Training10 Upkeep9|The capital pays experienced administrators to train provincial staff.
ImperialViceroyalty|PortCollectors|Port Collectors|Sailing13 Trade9 Hauling-10|Maritime collectors publish sailing schedules and require freight inspections on arrival.
ManagedDemocracy|OpenDebateHall|Open Debate Hall|Happiness4 Influence8 CivicBuilding-9 LowTrust:TaxDiscontent-11|Public debates take over assembly halls and ease pressure for electoral reform.|debate|1|Opening a public debate
ManagedDemocracy|DistrictCandidateLists|District Candidate Lists|Training12 Research8 Growth-10|Approved candidates spend long periods away from their households learning procedure.
ManagedDemocracy|IndependentBallotClerks|Independent Ballot Clerks|TaxDiscontent-11 CivicBuilding10 Trade-9|Local election officers hear fee complaints before processing market licences.
ManagedDemocracy|CampaignWorks|Campaign Works|Roadworks13 Construction9 TaxDiscontent11|Visible building programmes win district support and increase the cost of government.
ManagedDemocracy|RestrictedCanvassing|Restricted Canvassing|Scouting11 Upkeep-9 Happiness-4|Fixed campaign routes reduce escort expenses and limit the towns residents can visit.
ManagedDemocracy|RegisteredReformClubs|Registered Reform Clubs|Research12 Influence8 Industry-9|Reformers turn workshop meetings into policy study groups.
ManagedDemocracy|ElectionMarketDays|Election Market Days|Trade13 Food7 Training-9|Polling days include produce fairs that postpone military exercises.
ManagedDemocracy|PublicResultsLedger|Public Results Ledger|TaxDiscontent-10 Research10 Hauling-9 HighTrust:Influence12|Publishing detailed counts ties up carts but strengthens a result voters already accept.
StrongmanRepublic|ExtendedPledgeTour|Extended Pledge Tour|Influence12 March9 Recovery-10|The leadership travels further between pledge ceremonies and leaves little time to recover.|tour|1|Extending the pledge deadline
StrongmanRepublic|BreadPromise|Bread Promise|Food14 Happiness3 Storage-11 ShortMeals:Harvest10|Public bread pledges draw down stores and put extra hands in the fields during shortages.
StrongmanRepublic|MonumentDeadline|Monument Deadline|CivicBuilding15 Quarrying8 Housebuilding-10|Stonecutters fulfil a public construction promise before taking residential orders.
StrongmanRepublic|VictoryInspection|Victory Inspection|Training12 Infantry10 Industry-11|The leader demands full attendance at military demonstrations during working hours.
StrongmanRepublic|DemonstrationFarm|Demonstration Farm|Harvest13 FarmBuilding10 Timber-11|Public trials clear woodland to showcase a promised increase in crop output.
StrongmanRepublic|PatronsReliefPurse|Patron's Relief Purse|Recovery13 Growth9 Trade-10 Surplus:Happiness4|The leader sends market receipts to struggling households and shares larger windfalls publicly.
StrongmanRepublic|PersonalRoadCrew|Personal Road Crew|Roadworks14 Repairs10 Influence-9|A crew follows the leader's itinerary and leaves provincial administrators to govern alone.
StrongmanRepublic|PromiseAuditors|Promise Auditors|TaxDiscontent-10 Research10 Construction-10 LowTrust:Influence12|Independent accounts delay project announcements and lend credibility to a disputed record.
PermanentMobilisationState|CivilDefenceInstructors|Civil Defence Instructors|Training14 TowerDamage9 Industry-11|Instructors take workshop teams to the towers for regular exercises.|drill|1|Starting civil defence training
PermanentMobilisationState|HarvestLeave|Harvest Leave|Harvest15 Recovery7 March-10|Reserve companies return to the fields and take longer to assemble for a campaign.
PermanentMobilisationState|AlternatingShifts|Alternating Shifts|Industry12 Training11 Growth-10|Alternating factory and drill shifts leave households few days together.
PermanentMobilisationState|FamilyRationCards|Family Ration Cards|Food11 Happiness4 Upkeep10|Service households receive an additional provision allowance paid by the army.
PermanentMobilisationState|ReserveToolKits|Reserve Tool Kits|Repairs14 Materials9 Storage-10|Each reserve unit keeps repair tools in space formerly available for stores.
PermanentMobilisationState|TransportRehearsals|Transport Rehearsals|Hauling13 March10 Trade-11|Quartermasters practise moving whole companies with commercial carriers.
PermanentMobilisationState|RecuperationCycle|Recuperation Cycle|Recovery15 Growth7 Training-10 FullMeals:Infantry10|Regular home leave shortens drill and lets well-fed infantry return in fighting form.
PermanentMobilisationState|ReadinessBond|Readiness Bond|Fortification13 Storage9 TaxDiscontent10|A compulsory subscription maintains shelters and reserve provisions.
DissolvingAutocracy|CivilianSecretariat|Civilian Secretariat|CivicBuilding14 Research9 Influence-10|Training a civilian staff transfers practical authority from the ruler to public offices.|school|2|Training a civilian secretariat
DissolvingAutocracy|ReleasedCrownLands|Released Crown Lands|Housebuilding14 FarmBuilding10 Storage-11|Former estate granaries give way to smallholdings and private homes.
DissolvingAutocracy|RetiringGuard|Retiring Guard|Upkeep-14 Recovery9 Infantry-10|A gradual retirement scheme reduces the household guard and improves veterans' care.
DissolvingAutocracy|PublishedBudgets|Published Budgets|TaxDiscontent-14 Trade8 Construction-11 LowTrust:Happiness4|Open accounts delay spending and reassure families suspicious of the old court.
DissolvingAutocracy|InterimCharters|Interim Charters|Growth10 Trade11 Influence-10|Temporary local powers help families start businesses while the capital relinquishes control.
DissolvingAutocracy|TransferCommission|Transfer Commission|Research12 Repairs10 March-11|Civil servants inventory public assets for handover and requisition army transport.
DissolvingAutocracy|IndependentAppointments|Independent Appointments|Training12 TaxDiscontent-9 Industry-10 HighTrust:Influence11|Respected selection boards recruit skilled technicians away from private production.
DissolvingAutocracy|FormerPalaceClinics|Former Palace Clinics|Recovery15 CivicBuilding8 Fortification-10|Officials convert fortified residences into public treatment centres.
""";
}
