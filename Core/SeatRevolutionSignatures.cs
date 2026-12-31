namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterRevolutionSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.RevolutionaryState].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.LiberationFront].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.ReformistMovement].PairBonus.Add(NationEffect.TaxDiscontent, -0.11f);
        Governments[Government.PeasantRepublic].PairBonus.Add(NationEffect.Harvest, 0.11f);
        Governments[Government.WorkersRevolution].PairBonus.Add(NationEffect.Industry, 0.12f);
        Governments[Government.StudentRevolution].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.ConstitutionalConvention].PairBonus.Add(NationEffect.CivicBuilding, 0.11f);
        Governments[Government.IndependenceMovement].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.TransitionalCouncil].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.RestorationMovement].PairBonus.Add(NationEffect.CivicBuilding, 0.12f);
        Governments[Government.AntiCorruptionRepublic].PairBonus.Add(NationEffect.TaxDiscontent, -0.11f);
        Governments[Government.DecentralisationMovement].PairBonus.Add(NationEffect.CivicBuilding, 0.12f);
        Governments[Government.NationalReconciliationCouncil].PairBonus.Add(NationEffect.Happiness, 5f);
        ReadSignatureGroup(additions,RevolutionSignatures);
    }

    private const string RevolutionSignatures = """
ExilesCouncil|RecognitionPetitioners|Recognition Petitioners|Influence16 March13 Trade-17|Delegates carry the council's request for recognition to every community it represents.|petition|1|Opening a homeland petition
ExilesCouncil|HomelandRecords|Homeland Records|Housebuilding17 Storage12 Industry-17 Milestone:Growth16|A permanent settlement gives scattered families an address to which they can return.|homelands|After a permanent settlement is established
ExilesCouncil|DispersedCouncils|Dispersed Councils|CivicBuilding17 Research12 Growth-15 CapitalLost:Influence16|Regional assemblies preserve the records needed to continue government from a new seat.
ExilesCouncil|LettersOfWelcome|Letters of Welcome|Training16 Happiness5 Trade-17 Displaced:Recovery16|Residents teach arriving families where to find work and support in unfamiliar towns.
UndergroundRepublic|RestoredRolls|Restored Rolls|Research16 Influence13 Storage-16|Representatives check surviving registers against the households now living in each district.|assembly|1|Reopening the representative roll
UndergroundRepublic|ReopenedBallots|Reopened Ballots|Training17 Happiness4 Trade-16 Milestone:Influence16|A restored ballot gives representatives a public mandate to rebuild institutions.|elections|After a ballot is restored
UndergroundRepublic|ReclaimedHalls|Reclaimed Halls|Repairs17 CivicBuilding12 Materials-16 Tools:Construction14|Carpenters return former assembly rooms to public use before new halls are built.
UndergroundRepublic|OpenDeliberation|Open Deliberation|TaxDiscontent-15 Recovery11 Research-16 LowTrust:Happiness5|Residents hear the reasons for contributions after years without a public vote.
RevolutionaryState|AssemblyMarshals|Assembly Marshals|Influence17 March12 Hauling-16|Volunteers lay out meeting places and organise arrivals for the next public rally.|rally|1|Holding a public rally
RevolutionaryState|LastingCharter|Lasting Charter|Training17 Storage11 Research-17 Milestone:TaxDiscontent-15|A permanent charter gives officers a common explanation of new public charges.|charters|After a permanent charter is adopted
RevolutionaryState|VolunteerStewards|Volunteer Stewards|CivicBuilding16 Growth13 Trade-16 Early:Construction16|Neighbours staff public offices while a permanent administration takes shape.
RevolutionaryState|FoundingSpeeches|Founding Speeches|Happiness4 Influence12 Industry-16 LowTrust:Recovery14|Speakers revisit the original promises when public enthusiasm begins to fade.
RevolutionaryState|TransitionKitchens|Transition Kitchens|Food17 Hauling12 Research-17 ShortMeals:Foraging16|Volunteers take meals to households unable to attend the new public markets.
RevolutionaryState|NewTradeRules|New Trade Rules|Trade16 Research13 Industry-17 CommercialStaff:Storage15|Merchants compare the provisional rules with the contracts they need to fulfil.
RevolutionaryState|ReturnedVolunteers|Returned Volunteers|Recovery17 Training10 Harvest-15 Veterans:Housebuilding16|Former volunteers help households build homes as they return to ordinary work.
RevolutionaryState|CharterSchools|Charter Schools|Training16 CivicBuilding13 Materials-17 TeachingStaff:Influence15|New teachers explain how lasting institutions differ from a temporary assembly.
LiberationFront|ReliefMandates|Relief Mandates|Hauling17 Influence12 Research-16|Public officers coordinate deliveries to districts preparing for local administration.|relief|1|Opening a relief mandate
LiberationFront|DistrictRestitution|District Restitution|Repairs18 Growth10 Trade-16 Milestone:CivicBuilding15|A restored district provides experienced clerks for the next local council.|liberations|After a district is restored
LiberationFront|RestoredSupplyRoads|Restored Supply Roads|Roadworks17 Hauling11 Industry-16 Tools:Repairs17|Crews clear the approach to the district before rebuilding its main streets.
LiberationFront|FamilyReturnFunds|Family Return Funds|Housebuilding16 Recovery13 Trade-17 Displaced:Happiness5|Households pool savings to help displaced neighbours find rooms near their former homes.
LiberationFront|DistrictBakers|District Bakers|Food16 Industry13 Timber-17 ShortMeals:Recovery15|Working ovens reserve part of the day for households awaiting public relief.
LiberationFront|ServiceRegisters|Service Registers|Training17 Research10 March-15 LowTrust:Influence16|Clerks compare earlier service lists with current requests for assistance.
LiberationFront|TemporaryCouncillors|Temporary Councillors|TaxDiscontent-13 CivicBuilding12 Growth-16 CapitalLost:Influence15|Officials from restored districts take turns hearing urgent petitions.
LiberationFront|SharedLabourTeams|Shared Labour Teams|Construction16 Materials13 Trade-17 Veterans:Recovery15|Former soldiers join local crews to restore essential buildings at a manageable pace.
ReformistMovement|ReformPlatforms|Reform Platforms|Influence16 Research13 March-17|Neighbourhood groups bring written proposals to an open discussion before seeking supporters.|forum|1|Opening a reform forum
ReformistMovement|AdoptedClauses|Adopted Clauses|CivicBuilding17 Training12 Growth-16 Milestone:Influence15|The first adopted reform gives campaigners evidence that public consultation works.|reforms|After a reform is adopted
ReformistMovement|NeighbourhoodCanvassers|Neighbourhood Canvassers|March16 Happiness5 Trade-14 LowTrust:TaxDiscontent-16|Delegates visit overlooked households before seeking wider agreement.
ReformistMovement|TrialBylaws|Trial Bylaws|Research17 Materials11 CivicBuilding-16 Early:Industry15|Officials test a limited change before requiring every workshop to adopt it.
ReformistMovement|ReformCostHearings|Reform Cost Hearings|TaxDiscontent-15 Trade12 Hauling-16 HighTax:Influence16|Merchants and residents examine the charge needed for each proposed reform.
ReformistMovement|ReformTutors|Reform Tutors|Training17 Research11 Storage-14 TeachingStaff:Happiness5|Teachers walk residents through the practical consequences of new rules.
ReformistMovement|GradualRepairs|Gradual Repairs|Repairs18 Recovery10 Construction-16 LowReserves:Materials15|Districts restore worn buildings in small stages so services can stay open.
ReformistMovement|HouseholdCommittees|Household Committees|Growth16 CivicBuilding12 Industry-17 Displaced:Housebuilding16|New arrivals join established residents to propose changes to local accommodation.
PeasantRepublic|HarvestRotas|Harvest Rotas|Harvest17 Training12 Trade-16|Farm households assign the busiest tasks before the collective shift begins.|cohort|1|Electing two rural stewards
PeasantRepublic|CompletedRotations|Completed Rotations|Recovery17 Food11 Industry-17 Milestone:Growth15|A completed work rotation gives families dependable time for their own plots.|rotations|After a shift is completed
PeasantRepublic|CommonPloughs|Common Ploughs|FarmBuilding17 Materials12 Scouting-17 Tools:Harvest16|Households lend implements to neighbours whose fields are ready before their own.
PeasantRepublic|BarnAssemblies|Barn Assemblies|Storage17 Influence11 Timber-15 LowTrust:TaxDiscontent-16|Growers inspect shared reserves before agreeing what each household should contribute.
PeasantRepublic|SeasonalMeals|Seasonal Meals|Food17 Happiness5 Trade-17 ShortMeals:Foraging16|The republic feeds teams working beyond the reach of their own kitchens.
PeasantRepublic|VillageThreshers|Village Threshers|Industry16 Harvest13 Hauling-16 IndustrialStaff:Storage14|Teams process grain beside the field before it travels to the common barn.
PeasantRepublic|NightPastureWatches|Night Pasture Watches|Scouting16 Recovery13 Research-16 Early:Growth15|Neighbours share the work of checking livestock so families can rest between shifts.
PeasantRepublic|LabourCredits|Labour Credits|TaxDiscontent-15 March11 Industry-16 FullMeals:Influence15|Workers record extra journeys between fields when deciding the next division of labour.
WorkersRevolution|UnionRegisters|Union Registers|Training17 Influence12 Timber-16|Workshop delegates agree who represents each trade before taking responsibility for the yard.|union|1|Registering a workplace union
WorkersRevolution|WorkerHandoverNotes|Worker Handover Notes|Repairs17 Research12 Growth-17 Milestone:Industry16|The first completed handover leaves workers a record of what the next yard needs.|transfers|After a worker handover is completed
WorkersRevolution|ElectedForemen|Elected Foremen|Influence16 Industry13 March-16 LowTrust:Happiness5|Workers choose the person responsible for explaining each shift's output.
WorkersRevolution|ToolLibrarians|Tool Librarians|Storage17 Materials12 Trade-16 Tools:Repairs16|Union members maintain a common list of tools available between shifts.
WorkersRevolution|SharedYardMeals|Shared Yard Meals|Food17 Recovery10 Hauling-14 ShortMeals:TaxDiscontent-15|Workshops reserve common meals for households affected by a change of management.
WorkersRevolution|WorkshopAuditors|Workshop Auditors|Research16 Training13 Industry-17 IndustrialStaff:Materials16|Experienced makers examine the yard's stores before agreeing a new production target.
WorkersRevolution|ShorterShifts|Shorter Shifts|Recovery17 Happiness5 Industry-17 Surplus:Growth15|Workers use a comfortable stock of goods to take more regular time away from the yard.
WorkersRevolution|UnionHousingClubs|Union Housing Clubs|Housebuilding16 Growth13 Materials-16 Displaced:Hauling15|Members help new workers move into homes close to the workshop.
StudentRevolution|SenateOrganisers|Senate Organisers|Influence17 Training11 Trade-17|Students agree how each faculty will send representatives to the new senate.|faculty|1|Electing a student representative
StudentRevolution|ReformedTerms|Reformed Terms|Research17 CivicBuilding12 Hauling-16 Milestone:Training17|The first completed reform gives teachers an example for the next academic term.|terms|After a reform is completed
StudentRevolution|StudentKitchens|Student Kitchens|Food17 Storage11 Trade-16 ShortMeals:Happiness5|Volunteers serve inexpensive meals to residents who attend evening classes.
StudentRevolution|LibraryHours|Library Hours|Research18 Training10 Industry-16 TeachingStaff:Influence15|Students take turns staffing the library for readers outside ordinary teaching hours.
StudentRevolution|OpenLecterns|Open Lecterns|CivicBuilding17 Happiness4 March-16 LowTrust:TaxDiscontent-14|Residents may question university officials about spending on public education.
StudentRevolution|TermHousing|Term Housing|Housebuilding17 Growth12 Timber-17 Displaced:Recovery15|Local hosts provide temporary rooms during a change of teaching site.
StudentRevolution|CampusWorkshops|Campus Workshops|Industry16 Training13 Trade-16 Tools:Repairs15|Students learn practical skills by maintaining the equipment used in public classes.
StudentRevolution|VisitingDelegates|Visiting Delegates|March17 Influence12 Harvest-16 Early:Research15|Representatives travel in person to compare the needs of widely separated schools.
ConstitutionalConvention|ConventionSecretaries|Convention Secretaries|CivicBuilding17 Research12 Industry-17|Secretaries arrange meeting space and prepare draft papers for the delegates.|convene|1|Convening a constituent assembly
ConstitutionalConvention|RatifiedArticles|Ratified Articles|Training17 Influence12 Hauling-17 Milestone:TaxDiscontent-15|A ratified draft gives local officers a common reference for future decisions.|drafts|After a draft is ratified
ConstitutionalConvention|DelegateLodgings|Delegate Lodgings|Housebuilding16 Recovery13 Research-15 Displaced:Happiness5|Hosts take in representatives from districts unable to afford a lengthy stay.
ConstitutionalConvention|RegionalAmendments|Regional Amendments|Influence17 March11 Trade-17 LowTrust:TaxDiscontent-14|Delegates return home between sessions to explain changes requested by other regions.
ConstitutionalConvention|MinorityOpinions|Minority Opinions|Research17 Happiness4 Training-16 TeachingStaff:Influence15|The convention preserves dissenting accounts alongside the adopted text.
ConstitutionalConvention|ConventionPrinters|Convention Printers|Storage17 Industry12 Timber-16 Tools:Research15|Clerks prepare duplicate copies for the public offices of every district.
ConstitutionalConvention|RulesOfDebate|Rules of Debate|Training17 Recovery10 March-14 Early:CivicBuilding16|Delegates rehearse the procedure for resolving disputes before permanent halls open.
ConstitutionalConvention|CompactGuarantees|Compact Guarantees|TaxDiscontent-14 Trade13 Growth-17 HighTax:Happiness5|Merchants and households agree on how proposed contributions must be explained.
IndependenceMovement|RecognitionDelegates|Recognition Delegates|Influence17 March12 Industry-17|Representatives carry the new nation's case to neighbouring governments.|mission|1|Opening a recognition mission
IndependenceMovement|AcknowledgedMissions|Acknowledged Missions|Trade17 Research10 Storage-15 Milestone:Influence16|Formal recognition gives trade representatives a public record of diplomatic standing.|recognitions|After recognition is secured
IndependenceMovement|ProvisionalMinistries|Provisional Ministries|CivicBuilding17 Training12 Timber-16 Early:Construction15|Small offices train the officials who will later staff permanent ministries.
IndependenceMovement|DomesticMarketDays|Domestic Market Days|Trade16 Food13 Scouting-17 FullMeals:Growth15|Households bring local produce to market while external relationships develop.
IndependenceMovement|PublicSubscriptionBooks|Public Subscription Books|TaxDiscontent-14 Storage11 Research-17 LowTrust:Influence16|The movement publishes an account of contributions received for its work.
IndependenceMovement|IndependentShipyards|Independent Shipyards|Shipbuilding17 Industry10 Materials-16 Tools:Sailing16|Local workshops teach crews how to service vessels without waiting for distant supplies.
IndependenceMovement|NationalSchoolRegisters|National School Registers|Training17 Research11 March-17 TeachingStaff:Happiness5|Teachers agree how to recognise previous study when a new system opens.
IndependenceMovement|RestoredCapitals|Restored Capitals|Housebuilding17 Repairs12 Trade-16 CapitalLost:CivicBuilding16|Officials make the restoration of housing and public services their first priority after relocation.
TransitionalCouncil|InterimMandates|Interim Mandates|Influence18 Research10 Growth-15|Officers define a limited set of responsibilities before the council takes office.|mandate|1|Beginning a limited mandate
TransitionalCouncil|HandoverMinutes|Handover Minutes|Storage18 Training10 Industry-16 Milestone:Recovery16|A recorded transfer of office lets new officials restore interrupted services.|handoffs|After a transfer of office is completed
TransitionalCouncil|CaretakerCrews|Caretaker Crews|Repairs17 Materials12 Construction-17 Tools:Roadworks15|Maintenance teams finish urgent repairs before proposing additional building work.
TransitionalCouncil|TermNotices|Term Notices|Happiness5 Influence11 Research-17 LowTrust:TaxDiscontent-16|Residents receive regular notice of when provisional authority will end.
TransitionalCouncil|OfficerShadowing|Officer Shadowing|Training17 CivicBuilding11 Hauling-17 TeachingStaff:Research15|Incoming staff spend part of each day learning the duties of the current council.
TransitionalCouncil|LimitedEstimates|Limited Estimates|TaxDiscontent-14 Trade11 Growth-16 HighTax:Materials15|Officers publish a cost estimate for the remainder of their mandate.
TransitionalCouncil|ContinuityStores|Continuity Stores|Storage18 Food10 Industry-16 ShortMeals:Recovery16|The council keeps food available across the final days of a transfer.
TransitionalCouncil|DistrictCustodians|District Custodians|CivicBuilding16 March13 Trade-16 CapitalLost:Influence17|Regional officers keep local government running when central records must move.
RestorationMovement|RestorationCommittees|Restoration Committees|Influence17 Repairs11 Trade-17|Surviving institutions nominate representatives to consider the old government's claim.|restore|1|Opening the restoration committee
RestorationMovement|EndorsedClaims|Endorsed Claims|Research16 CivicBuilding13 Hauling-17 Milestone:Influence16|An endorsed claim gives former officials a recognised basis for rebuilding institutions.|restorations|After a claim is endorsed
RestorationMovement|FormerOfficeRolls|Former Office Rolls|Training17 Storage10 Growth-15 Veterans:March15|Experienced clerks record the skills of officers returning from service.
RestorationMovement|SurvivingCharters|Surviving Charters|Research17 TaxDiscontent-11 Industry-15 LowTrust:Happiness5|Public readings compare old obligations with what residents remember paying.
RestorationMovement|RecoveredFurnishings|Recovered Furnishings|Materials16 Repairs13 Timber-17 Tools:CivicBuilding15|Carpenters restore surviving fittings before ordering new ones for public chambers.
RestorationMovement|HeritageQuarters|Heritage Quarters|Housebuilding17 Recovery12 Trade-16 Displaced:Growth15|Former administrative households prepare spare rooms for the returning community.
RestorationMovement|PublicEndorsements|Public Endorsements|Influence16 Happiness5 Scouting-17 HighTrust:Training15|Local institutions explain what they expect in return for acknowledging the old title.
RestorationMovement|OldRoadMasters|Old Road Masters|Roadworks17 Hauling12 Research-17 CapitalLost:March15|Retired surveyors trace the roads once used to connect offices across the nation.
AntiCorruptionRepublic|AuditAppointments|Audit Appointments|Research16 Influence13 Timber-17|Independent clerks reserve time to review the public books before holding hearings.|audit|1|Appointing an oversight panel
AntiCorruptionRepublic|ResolvedCases|Resolved Cases|Storage17 Training12 Industry-16 Milestone:TaxDiscontent-16|A resolved hearing gives residents a public explanation of where funds went.|cases|After a hearing is resolved
AntiCorruptionRepublic|OpenPurchases|Open Purchases|Materials17 Trade11 Research-16 CommercialStaff:Hauling15|Suppliers list the price and quantity of goods offered to public offices.
AntiCorruptionRepublic|IndependentWeighers|Independent Weighers|Storage17 Hauling11 Scouting-17 Tools:Materials16|Market officers check deliveries against their recorded weight before accepting them.
AntiCorruptionRepublic|PublicReviewPanels|Public Review Panels|Happiness5 Influence12 Hauling-16 LowTrust:TaxDiscontent-15|Residents attend hearings in rotation to keep findings open to scrutiny.
AntiCorruptionRepublic|OfficeRotations|Office Rotations|Training17 March11 Growth-16 TeachingStaff:Research15|Clerks learn the duties of neighbouring offices before taking a temporary posting.
AntiCorruptionRepublic|RepairReceipts|Repair Receipts|Repairs18 Materials10 Trade-16 IndustrialStaff:Construction15|Builders record the parts actually used in maintaining public property.
AntiCorruptionRepublic|BudgetExplanations|Budget Explanations|TaxDiscontent-15 Research11 Trade-17 HighTax:Influence17|Officers publish a plain account of public spending when contributions increase.
DecentralisationMovement|DevolutionCharters|Devolution Charters|CivicBuilding17 Influence11 Growth-16|Local delegates agree which responsibilities their district can take on.|devolve|1|Ratifying a devolution framework
DecentralisationMovement|CouncilPowers|Council Powers|Training16 Research13 Materials-16 Milestone:Recovery16|The first local authority teaches neighbouring councils how to resume services.|councils|After a local council gains authority
DecentralisationMovement|WardRepairFunds|Ward Repair Funds|Repairs17 Roadworks12 Trade-16 Tools:Materials16|Districts control the tools and small purchases needed to keep local roads open.
DecentralisationMovement|ResidentAssessors|Resident Assessors|TaxDiscontent-14 Happiness4 March-15 LowTrust:Influence15|Residents assess the effect of public charges on nearby households.
DecentralisationMovement|LocalPlotOffices|Local Plot Offices|Housebuilding17 Growth11 Storage-17 Displaced:Recovery15|A district office can assess local housing needs before families travel to the capital.
DecentralisationMovement|DistributedFoodRooms|Distributed Food Rooms|Food16 Storage13 Research-16 ShortMeals:Hauling15|District officers maintain smaller stores close to the households that use them.
DecentralisationMovement|SharedRegionalServices|Shared Regional Services|Hauling17 Trade11 Industry-16 CommercialStaff:Roadworks16|Neighbouring councils agree how to share the cost of connecting markets.
DecentralisationMovement|RegionalApprentices|Regional Apprentices|Training17 Industry12 Influence-16 CapitalLost:CivicBuilding16|Apprentices train with local makers so essential skills remain outside the capital.
NationalReconciliationCouncil|MediationTables|Mediation Tables|Influence16 Recovery13 Materials-17|Representatives choose a common venue and agree when each delegation can speak.|table|1|Opening the reconciliation table
NationalReconciliationCouncil|RecordedSettlements|Recorded Settlements|Research16 Training13 March-17 Milestone:Happiness5|A recorded settlement gives former rivals an example of a workable agreement.|accords|After a settlement is reached
NationalReconciliationCouncil|MixedWorkCrews|Mixed Work Crews|Construction17 Repairs11 Industry-16 Veterans:Recovery15|Former opponents rebuild community facilities in supervised mixed teams.
NationalReconciliationCouncil|ReturningNeighbours|Returning Neighbours|Growth17 Housebuilding11 Storage-16 Displaced:Influence16|Local representatives help returning households resolve competing claims to vacant homes.
NationalReconciliationCouncil|SharedRemembrance|Shared Remembrance|CivicBuilding16 Happiness5 Trade-17 LowTrust:Recovery16|Families contribute memories to a public record that includes experiences from each side.
NationalReconciliationCouncil|NeutralAssessors|Neutral Assessors|TaxDiscontent-14 Influence12 Scouting-16 HighTax:Happiness5|Independent representatives examine the effect of proposed charges on each community.
NationalReconciliationCouncil|JointHarvestDays|Joint Harvest Days|Harvest17 Food12 March-17 ShortMeals:TaxDiscontent-15|Neighbouring groups share labour on fields where the harvest is at risk.
NationalReconciliationCouncil|SchoolExchanges|School Exchanges|Training17 Research12 Materials-16 TeachingStaff:Influence16|Students visit neighbouring communities and bring their accounts back to class.
""";
}
