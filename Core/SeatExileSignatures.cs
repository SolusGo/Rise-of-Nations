namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterExileSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.RogueTraders].PairBonus.Add(NationEffect.Sailing, 0.11f);
        Governments[Government.ExiledBrotherhood].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.CrimeFamily].PairBonus.Add(NationEffect.Growth, 0.12f);
        Governments[Government.OutcastColony].PairBonus.Add(NationEffect.Growth, 0.11f);
        Governments[Government.RenegadeMercenaries].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.FenceNetwork].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.HiddenBazaar].PairBonus.Add(NationEffect.Trade, 0.12f);
        Governments[Government.RebelTraders].PairBonus.Add(NationEffect.Hauling, 0.11f);
        Governments[Government.DisgracedNobility].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.ReformedOutlawRepublic].PairBonus.Add(NationEffect.Trade, 0.11f);
        ReadSignatureGroup(additions,ExileSignatures);
    }

    private const string ExileSignatures = """
RogueTraders|ExpeditionCharters|Expedition Charters|Trade17 Sailing10 Storage-14|Partners agree on the extent of a commercial expedition before committing supplies.|expedition|1|Chartering a trade expedition
RogueTraders|ReturningExpeditions|Returning Expeditions|Influence16 Materials12 Trade-15 Milestone:Research16|A completed voyage gives future crews a record of the markets they encountered.|voyages|After a trade expedition is completed
RogueTraders|IndependentCarriers|Independent Carriers|Hauling17 March11 Influence-15 CommercialStaff:Storage15|Carriers arrange their own loads and claim space at participating warehouses.
RogueTraders|ContingencyCargo|Contingency Cargo|Storage18 Food10 Hauling-15 ShortMeals:Recovery15|A reserve of basic provisions protects crews from uncertain journeys.
RogueTraders|OuterMarketSurveys|Outer Market Surveys|Scouting17 Research11 Trade-14 Tools:March15|Travellers compare distant market conditions with recorded expectations.
RogueTraders|VolunteerNavigators|Volunteer Navigators|Training16 Sailing12 Growth-15 Veterans:Scouting15|Experienced navigators share their knowledge with new expedition crews.
RogueTraders|ReturnAllowances|Return Allowances|Recovery17 Growth10 Trade-15 Arrears:Happiness5|Families receive assistance while crews wait for unsettled commercial accounts.
RogueTraders|RemoteRepairBenches|Remote Repair Benches|Repairs16 Shipbuilding12 Industry-15 Tools:Materials15|Small repair teams maintain visiting vessels with locally available equipment.
ExiledBrotherhood|PardonPetitions|Pardon Petitions|Influence16 Research12 Trade-15|Delegates gather evidence of public service before requesting a pardon.|petition|1|Submitting a pardon petition
ExiledBrotherhood|ReconciledHouseholds|Reconciled Households|Happiness5 Growth12 Storage-15 Milestone:Influence16|A negotiated pardon gives a displaced family a route back into public life.|pardons|After a pardon is negotiated
ExiledBrotherhood|ReturneeLodges|Returnee Lodges|Housebuilding17 Recovery11 Timber-15 Displaced:Growth16|Members prepare rooms for those waiting to return home.
ExiledBrotherhood|HostCouncilSeats|Host Council Seats|CivicBuilding16 Influence12 Growth-15 LowTrust:TaxDiscontent-14|Hosts invite displaced representatives to discuss the cost of resettlement.
ExiledBrotherhood|AssistanceJourneys|Assistance Journeys|March17 Hauling11 Trade-15 ShortMeals:Food16|Volunteers deliver provisions to families waiting outside their old district.
ExiledBrotherhood|ServiceReferences|Service References|Training16 Research12 Materials-15 Veterans:Influence15|Former officials document the work of residents seeking reinstatement.
ExiledBrotherhood|SharedRebuilding|Shared Rebuilding|Repairs17 Growth10 Trade-14 Tools:Construction16|Returning members contribute equipment and labour to damaged neighbourhoods.
ExiledBrotherhood|CorrespondenceCircles|Correspondence Circles|Storage16 Influence11 Research-15 CapitalLost:Happiness5|Duplicate family records help members stay in contact after losing their seat.
CrimeFamily|FamilyCompacts|Family Compacts|TaxDiscontent-12 Influence13 Trade-15|Household representatives set down the responsibilities of a prospective successor.|compact|1|Drafting a family compact
CrimeFamily|RecognisedHeirs|Recognised Heirs|Growth16 Happiness5 Industry-16 Milestone:Influence16|An acknowledged succession gives the family a public representative.|successions|After an heir is acknowledged
CrimeFamily|BranchCouncils|Branch Councils|CivicBuilding16 Research11 Influence-15 LowTrust:Happiness5|Branches can bring competing claims to a shared hearing.
CrimeFamily|IndependentTrustees|Independent Trustees|Storage17 TaxDiscontent-11 Growth-15 Arrears:Recovery16|Trustees reserve household supplies for dependants during pay disputes.
CrimeFamily|SupporterVisits|Supporter Visits|March16 Recovery12 Research-14 Displaced:Influence15|Delegates visit households forced to move away from the family seat.
CrimeFamily|HouseholdApprenticeships|Household Apprenticeships|Training16 Trade12 Industry-15 TeachingStaff:Growth15|Family members learn public trades from tutors outside the household.
CrimeFamily|CommonPropertyRegister|Common Property Register|Storage16 Housebuilding12 Trade-15 Tools:Repairs16|A shared register identifies rooms and equipment that require attention.
CrimeFamily|FamilyFeasts|Family Feasts|Happiness6 Influence10 Storage-15 FullMeals:Growth15|Households meet over shared meals to settle disputes about succession.
OutcastColony|WelcomeOffices|Welcome Offices|CivicBuilding16 Recovery12 Industry-15|Local staff receive newcomers and direct them to available services.|welcome|1|Opening a welcome office
OutcastColony|NeighbourIntroductions|Neighbour Introductions|Growth16 Training11 Trade-14 Milestone:Happiness6|A settled household gives future arrivals a familiar point of contact.|integrated|After a resident is integrated
OutcastColony|TemporaryWorkshops|Temporary Workshops|Industry16 Repairs12 Growth-15 Tools:Training16|Arrivals demonstrate existing skills while waiting for a permanent position.
OutcastColony|SharedLanguageLessons|Shared Language Lessons|Research16 Happiness5 Trade-16 TeachingStaff:Influence15|Teachers help families explain what they need in an unfamiliar settlement.
OutcastColony|StarterPlots|Starter Plots|FarmBuilding17 Foraging11 Timber-15 Displaced:Food16|Families without homes receive access to growing and gathering space.
OutcastColony|CommunityRepairPacts|Community Repair Pacts|Repairs17 Housebuilding11 Materials-15 LowReserves:Growth15|Neighbours help newly arrived households prepare spare rooms.
OutcastColony|OpenMarketPlaces|Open Market Places|Trade16 Influence11 Storage-16 CommercialStaff:Hauling14|Market hosts arrange introductions between new sellers and local carriers.
OutcastColony|HistoryExchanges|History Exchanges|Research15 Growth12 Influence-14 HighTrust:Happiness5|Residents compare the histories of their former settlements at public meetings.
RenegadeMercenaries|ServiceRegistries|Service Registries|Training16 Influence12 Materials-15|Independent companies record the commitments they can honour before accepting work.|contract|1|Registering a contract
RenegadeMercenaries|HonouredCommissions|Honoured Commissions|Recovery16 Trade12 Upkeep15 Milestone:Influence16|A fulfilled assignment gives partners a reference for future negotiations.|services|After an assignment is honoured
RenegadeMercenaries|ReleaseClauses|Release Clauses|Growth15 TaxDiscontent-12 Training-14 Arrears:Happiness5|Service members can return to civilian duties when wages fall behind.
RenegadeMercenaries|CompanyProvisions|Company Provisions|Hauling16 Storage13 Trade-16 Mobilised:Upkeep-13|Joint purchasing limits the expense of supporting several active companies.
RenegadeMercenaries|CivilianQualifications|Civilian Qualifications|Research15 Repairs12 Industry-15 Veterans:Growth15|Returning members gain recognition for practical maintenance skills.
RenegadeMercenaries|ContractHearings|Contract Hearings|Happiness5 Influence12 March-15 LowTrust:TaxDiscontent-14|A public hearing explains how an external commitment serves local interests.
RenegadeMercenaries|SharedTrainingGrounds|Shared Training Grounds|Training17 Fortification11 Construction-15 Tools:Recovery14|Companies maintain a common practice facility and rest quarters.
RenegadeMercenaries|ForeignLiaisonStaff|Foreign Liaison Staff|Trade16 March12 Upkeep15 CommercialStaff:Influence16|Paid representatives coordinate with recognised commercial partners.
FenceNetwork|ClaimsRegisters|Claims Registers|Storage16 Research12 Trade-16|Clerks record disputed ownership before considering a sale.|claims|1|Registering disputed goods
FenceNetwork|RestitutionNotices|Restitution Notices|Happiness5 Influence12 Storage-15 Milestone:Trade15|A settled claim restores confidence in the exchange of ordinary goods.|settled|After a claim is settled
FenceNetwork|TemporaryCustody|Temporary Custody|Storage18 Materials10 Industry-15 Displaced:Recovery15|Unclaimed property stays available to households that have moved away.
FenceNetwork|LocalMediators|Local Mediators|TaxDiscontent-13 Trade12 Research-15 LowTrust:Happiness6|Residents meet with independent witnesses before accepting a settlement.
FenceNetwork|ConditionReports|Condition Reports|Research16 Repairs12 Influence-15 Tools:Materials15|Inspectors describe the state of disputed items before returning them.
FenceNetwork|ClaimantTransport|Claimant Transport|Hauling17 March10 Storage-15 LowReserves:Recovery15|Shared carriers return goods to residents unable to arrange delivery.
FenceNetwork|DocumentReaders|Document Readers|Training16 Research12 Trade-17 TeachingStaff:Influence15|Tutors help residents understand competing ownership records.
FenceNetwork|RepairedReturns|Repaired Returns|Repairs18 Happiness4 Trade-14 IndustrialStaff:Growth14|Workshops restore the use of damaged household goods after settlement.
HiddenBazaar|BazaarCharters|Bazaar Charters|Trade17 Growth11 Influence-15|Sellers agree on temporary market rights and a common set of charges.|bazaar|1|Preparing a market charter
HiddenBazaar|MarketDayRegisters|Market Day Registers|Storage17 Research10 Materials-14 Milestone:Trade15|A completed market day supplies evidence of demand for the next session.|markets|After a market day is completed
HiddenBazaar|VisitorDelegates|Visitor Delegates|Influence16 March12 Industry-15 CommercialStaff:Hauling15|Delegates arrive before market day to coordinate visiting traders.
HiddenBazaar|DisputeTables|Dispute Tables|Happiness5 TaxDiscontent-14 Trade-15 LowTrust:Recovery15|Buyers can bring complaints to a public hearing during market closures.
HiddenBazaar|SeasonalCourtyards|Seasonal Courtyards|CivicBuilding16 Trade12 Timber-15 Textiles:Storage15|Vendors share the expense of temporary covers and secure storage.
HiddenBazaar|SupplierGuarantees|Supplier Guarantees|Materials16 Hauling12 Influence-15 ShortMeals:Food15|Reserved carriage protects essential deliveries during political uncertainty.
HiddenBazaar|TemporaryStalls|Temporary Stalls|Construction16 Storage11 Trade-14 Tools:Repairs15|Merchants assemble reusable counters when a new session opens.
HiddenBazaar|ArtisanGuestPlaces|Artisan Guest Places|Industry16 Training12 Storage-15 Displaced:Growth15|Visiting makers demonstrate their work and teach newly settled residents.
RebelTraders|TradeReliefLists|Trade Relief Lists|Hauling17 Food11 Trade-15|Delegates record which isolated communities have requested ordinary provisions.|relief|1|Opening the trade relief register
RebelTraders|VerifiedSupplies|Verified Supplies|Recovery17 Influence10 Growth-15 Milestone:Happiness6|A confirmed delivery shows contributors their supplies reached residents.|supplies|After a delivery is verified
RebelTraders|MutualReserves|Mutual Reserves|Storage17 Materials12 Growth-16 ShortMeals:Food16|Partner communities retain provisions for periods of interrupted access.
RebelTraders|SettlementEnvoys|Settlement Envoys|Influence16 Sailing12 Trade-16 CommercialStaff:Research15|Envoys compare market conditions with reports from isolated settlements.
RebelTraders|RepairDeliveries|Repair Deliveries|Repairs16 Hauling11 Trade-15 Tools:Housebuilding15|Repair crews accompany agreed equipment deliveries for damaged homes.
RebelTraders|PublicContributions|Public Contributions|TaxDiscontent-13 Happiness4 Research-15 LowTrust:Influence15|Public records explain how household contributions support relief agreements.
RebelTraders|TransportVolunteers|Transport Volunteers|March16 Training12 Industry-15 Veterans:Hauling15|Experienced carriers help volunteers prepare consignments for recognised partners.
RebelTraders|ProvisionalLodging|Provisional Lodging|Housebuilding16 Growth12 Storage-15 Displaced:Recovery16|Local households offer temporary accommodation while deliveries resume.
DisgracedNobility|LineageRegisters|Lineage Registers|Storage16 Research12 Growth-15|Families collect surviving records before claiming an inherited distinction.|lineage|1|Preparing a family record
DisgracedNobility|RestoredHonours|Restored Honours|Influence18 Happiness4 Trade-15 Milestone:Growth15|An independently verified achievement restores standing to an overlooked family.|honours|After a distinction is verified
DisgracedNobility|PublicServiceTerms|Public Service Terms|CivicBuilding16 Training12 Trade-15 Veterans:Influence15|Service records give former officials a place in civic works.
DisgracedNobility|AncestralHomes|Ancestral Homes|Housebuilding16 Repairs12 Industry-16 Displaced:Recovery15|Owners reopen unused family rooms for households without shelter.
DisgracedNobility|IndependentGenealogists|Independent Genealogists|Research17 Influence11 Materials-15 TeachingStaff:Training14|Trained readers compare family accounts with surviving public sources.
DisgracedNobility|PatronageHearings|Patronage Hearings|TaxDiscontent-14 Happiness5 Influence-16 LowTrust:Research15|Councils examine whether a claim to public support remains justified.
DisgracedNobility|EstateRestoration|Estate Restoration|Construction16 Timber11 Trade-15 Tools:Repairs16|Estate owners supply timber to crews restoring historic buildings.
DisgracedNobility|CeremonialWitnesses|Ceremonial Witnesses|March16 Influence12 Storage-15 HighTrust:Happiness5|Regional witnesses travel to public occasions recognising service.
ReformedOutlawRepublic|ReformProgrammes|Reform Programmes|Research16 TaxDiscontent-12 Trade-16|Representatives establish public rules for admitting legitimate enterprises.|reform|1|Establishing a reform programme
ReformedOutlawRepublic|RegisteredEnterprises|Registered Enterprises|Industry16 Growth12 Storage-15 Milestone:Trade16|A newly registered business introduces regular work and recognised income.|enterprises|After an enterprise opens
ReformedOutlawRepublic|CivilianToolGrants|Civilian Tool Grants|Repairs16 Training12 Materials-16 Tools:Industry16|Returning workers receive equipment for a recognised civilian trade.
ReformedOutlawRepublic|OpenBudgetHearings|Open Budget Hearings|TaxDiscontent-14 Influence12 Research-15 LowTrust:Happiness5|Neighbours can review the changing sources of public income.
ReformedOutlawRepublic|ReintegrationLodgings|Reintegration Lodgings|Housebuilding17 Growth11 Industry-15 Displaced:Recovery16|The republic reserves temporary rooms for workers entering regular employment.
ReformedOutlawRepublic|LocalPurchasing|Local Purchasing|Trade16 Materials12 Storage-15 CommercialStaff:Hauling15|Licensed suppliers take over public orders from irregular sellers.
ReformedOutlawRepublic|CivicServicePlacements|Civic Service Placements|CivicBuilding16 Recovery12 Trade-16 Veterans:Training15|Former service members supervise residents returning to public work.
ReformedOutlawRepublic|ReserveWageFund|Reserve Wage Fund|Storage17 Happiness4 Industry-15 Arrears:Growth15|A limited reserve supports families between an old income and a new wage.
""";
}
