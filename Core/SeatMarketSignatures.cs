namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterMarketSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.ToyCompany].PairBonus.Add(NationEffect.Happiness, 3f);
        Governments[Government.PublishingCompany].PairBonus.Add(NationEffect.Research, 0.09f);
        Governments[Government.AgriculturalCorporation].PairBonus.Add(NationEffect.Harvest, 0.1f);
        Governments[Government.PharmaceuticalCorporation].PairBonus.Add(NationEffect.Recovery, 0.1f);
        Governments[Government.CosmeticsCompany].PairBonus.Add(NationEffect.Trade, 0.09f);
        Governments[Government.TelecommunicationsCompany].PairBonus.Add(NationEffect.Influence, 0.09f);
        Governments[Government.InsuranceCorporation].PairBonus.Add(NationEffect.Repairs, 0.1f);
        Governments[Government.RealEstateCompany].PairBonus.Add(NationEffect.Housebuilding, 0.1f);
        Governments[Government.ConstructionConglomerate].PairBonus.Add(NationEffect.Construction, 0.09f);
        Governments[Government.SpaceCorporation].PairBonus.Add(NationEffect.Research, 0.1f);
        Governments[Government.EntertainmentConglomerate].PairBonus.Add(NationEffect.Influence, 0.09f);
        Governments[Government.SportswearCompany].PairBonus.Add(NationEffect.Training, 0.09f);
        ReadSignatureGroup(additions,MarketSignatures);
    }

    private const string MarketSignatures = """
ToyCompany|CollectionDesigners|Collection Designers|Research15 Trade10 Materials-12|Designers compare sample sets with families before ordering materials for the season.|collection,puzzle|1|Designing a toy collection
ToyCompany|WoodenFigureSets|Wooden Figure Sets|Timber14 Industry11 Housebuilding-12 Tools:Trade12|Carvers divert wood from building orders and sell fine work when equipped for detail.
ToyCompany|SoftToyStudio|Soft Toy Studio|Happiness4 Trade11 Industry-13 Textiles:Growth12|Handmade gifts take time to sew and encourage families to settle near well-stocked shops.
ToyCompany|RepairablePlaySets|Repairable Play Sets|Repairs16 Materials11 Trade-13|Matching pieces let households mend broken sets before buying replacements.
ToyCompany|SchoolPlayRooms|School Play Rooms|Training13 Research12 Storage-12 TeachingStaff:Happiness4|Teachers turn store space into activity rooms where children learn through play.
ToyCompany|HolidayPackingCrews|Holiday Packing Crews|Hauling16 Trade8 Recovery-12|Extended shifts get seasonal orders to customers before the festivities.
ToyCompany|ToyLendingLibrary|Toy Lending Library|Growth11 Happiness5 Storage-13 Displaced:Recovery11|A common collection takes shelf space and helps displaced families feel at home.
ToyCompany|FamilyTestPanels|Family Test Panels|Research14 Growth11 Industry-13 FullMeals:Trade12|Parents take time to evaluate designs and spend more on favourites once meals are secure.
PublishingCompany|ManuscriptCommission|Manuscript Commission|Research15 Influence11 Trade-13|Editors pay writers to produce original works before seeking profitable orders.|manuscript|1|Commissioning a book
PublishingCompany|ClassroomEditions|Classroom Editions|Training14 Research12 Materials-12 TeachingStaff:Growth10|Affordable classroom sets draw young families to places with teaching staff.
PublishingCompany|TravellingBookstalls|Travelling Bookstalls|Hauling14 Trade11 Storage-12|Book carriers rotate stock between settlements without waiting for a permanent shop.
PublishingCompany|RecycledPaperMill|Recycled Paper Mill|Materials16 Industry8 Timber-11 Tools:Research13|The mill blends wood pulp with reclaimed pages to keep equipped print rooms supplied.
PublishingCompany|IllustratorsRoyalties|Illustrators' Royalties|Happiness4 Influence12 Trade-13|Artists retain a share of every edition and showcase local work beyond the capital.
PublishingCompany|HouseholdReadingRooms|Household Reading Rooms|Growth12 CivicBuilding10 Housebuilding-13|Reading rooms serve families but occupy sites otherwise available for homes.
PublishingCompany|CorrectionSlips|Correction Slips|Research14 TaxDiscontent-11 Hauling-13|Printed revisions clarify charges in public guides and add weight to deliveries.
PublishingCompany|RegionalBooksellers|Regional Booksellers|Trade15 Scouting9 Influence-12 CommercialStaff:Training11|Booksellers follow independent routes and teach clerks to establish new outlets.
AgriculturalCorporation|GrowerContracts|Grower Contracts|Harvest16 Trade8 TaxDiscontent12|Minimum purchase orders support growers while households contribute to the guarantee.|cultivate|1|Negotiating a cultivation contract
AgriculturalCorporation|AdvanceSeedOrders|Advance Seed Orders|FarmBuilding15 Storage10 Trade-12 Early:Harvest12|The first farms reserve space for contracted seed before offering any crop for sale.
AgriculturalCorporation|FieldEquipmentLeases|Field Equipment Leases|Materials14 Repairs12 Industry-13 Tools:FarmBuilding13|Repair teams keep leased machinery productive on farms equipped for maintenance.
AgriculturalCorporation|VariableCropDeliveries|Variable Crop Deliveries|Hauling16 Food8 Storage-13 ShortMeals:Recovery12|Buyers collect fresh food at short notice and serve kitchens with unmet demand first.
AgriculturalCorporation|SoilImprovementGrants|Soil Improvement Grants|Harvest15 Research11 Construction-13|Growers receive help restoring fields before land is released for construction.
AgriculturalCorporation|ContractorHousing|Contractor Housing|Housebuilding15 Growth10 Food-14|Workers moving between farms get temporary rooms and shared meals.
AgriculturalCorporation|ProduceInspectionTags|Produce Inspection Tags|Trade15 Food8 Hauling-12 CommercialStaff:Influence10|Merchants stand behind checked produce and hold carts for inspection.
AgriculturalCorporation|PoolingAgainstLoss|Pooling Against Loss|Storage16 Happiness3 Trade-13 LowReserves:Harvest13|Participating farms reserve seed for growers who cannot afford to replant.
PharmaceuticalCorporation|QualityAuditOffice|Quality Audit Office|Research15 Recovery10 Industry-13|Independent checks delay production while staff evaluate treatment quality.|quality|1|Auditing production quality
PharmaceuticalCorporation|AccessPartnerships|Access Partnerships|Recovery17 Growth8 Trade-13 LowReserves:Happiness4|Local partners offer subsidised care to families when public reserves are low.
PharmaceuticalCorporation|CommunityCareSchools|Community Care Schools|Training15 CivicBuilding9 Industry-12 TeachingStaff:Recovery13|Specialists leave workshops to teach practical care in district classrooms.
PharmaceuticalCorporation|PatientTransportGrants|Patient Transport Grants|Hauling14 Recovery12 Upkeep11 Displaced:Food10|Escorted carriers bring food and care to households without permanent addresses.
PharmaceuticalCorporation|HealthResearchCharter|Health Research Charter|Research16 Influence9 Trade-13|A public charter gives independent scholars access to findings before commercial release.
PharmaceuticalCorporation|ClinicRepairTeams|Clinic Repair Teams|Repairs17 Recovery9 Construction-13 Tools:CivicBuilding12|Equipped maintenance staff restore treatment rooms ahead of ordinary building work.
PharmaceuticalCorporation|PublicAccessReports|Public Access Reports|TaxDiscontent-13 Happiness4 Research-11 LowTrust:Influence12|Public accounts explain treatment charges and help restore confidence after disputed decisions.
PharmaceuticalCorporation|DistrictServiceAgreements|District Service Agreements|CivicBuilding15 Growth9 TaxDiscontent12|A local levy extends essential treatment to expanding residential districts.
CosmeticsCompany|HouseBrand|House Brand|Trade14 Influence11 Research-13|A single recognisable label attracts commissions and discourages experiments outside the collection.|brand|1|Developing a brand
CosmeticsCompany|BotanicalBuyingOffice|Botanical Buying Office|Foraging15 Materials10 Harvest-12|Specialist buyers commission wild plant collections instead of ordinary field crops.
CosmeticsCompany|ReusableGlassCounters|Reusable Glass Counters|Materials16 Repairs9 Hauling-12|Returning containers reduces waste while adding collection stops.
CosmeticsCompany|CulturalPreferencePanels|Cultural Preference Panels|Research15 Happiness4 Industry-13 CommercialStaff:Trade11|Shop staff ask visitors about local preferences before ordering the next range.
CosmeticsCompany|ScentedGiftPacks|Scented Gift Packs|Influence13 Trade12 Storage-14 Textiles:Happiness4|Customers reserve elaborate gift sets in cloth wrappers when textiles are available.
CosmeticsCompany|CraftColourWorkshops|Craft Colour Workshops|Industry14 Research10 Materials-12 IndustrialStaff:Trade12|Experienced makers explore colours for local customers with small runs of costly samples.
CosmeticsCompany|RegionalDemonstrators|Regional Demonstrators|Scouting14 Training11 Recovery-12|Travelling staff teach retailers across the region and spend little time at home.
CosmeticsCompany|TransparentSourcing|Transparent Sourcing|TaxDiscontent-12 Influence13 Trade-13 LowTrust:Happiness3|Open purchasing records help customers question charges even when confidence is low.
TelecommunicationsCompany|RelayPlanning|Relay Planning|Scouting15 CivicBuilding10 Timber-13|Surveyors mark sites and reserve timber for relay buildings.|relay|1|Establishing a relay
TelecommunicationsCompany|SubscriberServiceDesk|Subscriber Service Desk|Happiness4 Trade11 Research-13 CommercialStaff:Influence11|Clerks explain subscriptions and resolve charges before taking part in network studies.
TelecommunicationsCompany|MaintenanceVehicles|Maintenance Vehicles|Repairs16 Hauling10 Materials-13 Fuel:Roadworks12|Transport crews carry replacement equipment and inspect roads during extended service calls.
TelecommunicationsCompany|CommunityAccessPoints|Community Access Points|CivicBuilding15 Growth10 Trade-14|Shared access gives families an alternative to individual subscriptions.
TelecommunicationsCompany|SignalCoverageAtlas|Signal Coverage Atlas|Research15 Scouting11 Construction-13 Late:Influence10|Coverage surveys identify distant users before new links receive construction approval.
TelecommunicationsCompany|LineCrewApprentices|Line Crew Apprentices|Training16 Repairs9 Industry-13 Tools:Hauling12|Technicians take workshop staff into the field to learn repairs and equipment delivery.
TelecommunicationsCompany|PriorityPublicLine|Priority Public Line|Recovery13 March12 Trade-13 Displaced:Hauling14|Residents and relief units receive priority over commercial messages when homes are lost.
TelecommunicationsCompany|OpenEquipmentPorts|Open Equipment Ports|Industry14 Materials12 Influence-13 IndustrialStaff:Repairs12|Independent makers supply compatible components for local maintenance teams.
InsuranceCorporation|ClaimReserves|Claim Reserves|Storage18 Recovery8 Trade-14 SettledClaim:Housebuilding15|After the first successful payout, underwriters coordinate supplies for rebuilding homes.
InsuranceCorporation|LossAdjusters|Loss Adjusters|Scouting14 Repairs12 Construction-13|Adjusters visit damaged structures before contractors receive funds for unrelated sites.
InsuranceCorporation|BuilderRiskPool|Builder Risk Pool|Construction15 Materials10 TaxDiscontent13|Builders share replacement materials through a compulsory contribution.
InsuranceCorporation|MarinePolicies|Marine Policies|Sailing15 Shipbuilding10 Upkeep13|Paid examiners require regular hull work before covering commercial voyages.
InsuranceCorporation|SalaryProtection|Salary Protection|Growth12 Happiness4 Trade-14 Arrears:Recovery14|Premiums keep households afloat during a recorded payroll shortage.
InsuranceCorporation|FirePreventionSurveys|Fire Prevention Surveys|Research15 Repairs11 Industry-13 Tools:CivicBuilding13|Surveyors examine workshops and give equipped crews plans for safer public halls.
InsuranceCorporation|EmergencySettlementDesk|Emergency Settlement Desk|Hauling15 Recovery11 Storage-13 CapitalLost:Influence13|Mobile offices release stores and maintain public contact when the capital is lost.
InsuranceCorporation|PublishedPremiums|Published Premiums|TaxDiscontent-15 Trade9 Influence-12 LowTrust:Happiness4|A public rate schedule limits executive discretion over disputed claims.
RealEstateCompany|ResidentialEstates|Residential Estates|Housebuilding16 Growth10 FarmBuilding-14 Displaced:Construction11|Developers move crews from new barns into housing districts with unmet demand.|estate|1|Opening a housing estate
RealEstateCompany|VacancyExchange|Vacancy Exchange|Growth13 Trade10 Storage-12|Agents offer empty outbuildings to households seeking a lease.
RealEstateCompany|TenantRepairGuarantee|Tenant Repair Guarantee|Repairs17 Happiness4 Trade-14 Tools:Recovery10|Repair clauses keep rents affordable and give equipped crews priority access to unsafe homes.
RealEstateCompany|NeighbourhoodValuations|Neighbourhood Valuations|Research14 TaxDiscontent-11 Construction-12 CommercialStaff:Trade12|Market clerks publish comparable rents before the next development receives approval.
RealEstateCompany|MixedUseFrontages|Mixed Use Frontages|Trade15 CivicBuilding10 Housebuilding-13|Shops and public counters take ground floors that could hold more flats.
RealEstateCompany|CommuterCorridors|Commuter Corridors|Roadworks16 Hauling10 Timber-13|Housing developments require signed routes and paved approaches for regular deliveries.
RealEstateCompany|StarterTenancies|Starter Tenancies|Growth14 Happiness4 Trade-14 LowTax:Housebuilding12|Lower deposits help new families find homes where local charges are light.
RealEstateCompany|ConvertedWorkshops|Converted Workshops|Housebuilding15 Materials12 Industry-14|Developers recover useful fittings while converting idle workshops into flats.
ConstructionConglomerate|PublicWorksTenders|Public Works Tenders|Construction14 CivicBuilding11 TaxDiscontent13|Major bids keep several divisions employed under a public spending guarantee.|tender,works|1|Bidding on a public contract
ConstructionConglomerate|CivilEngineeringDivision|Civil Engineering Division|Roadworks16 Repairs10 Housebuilding-13 Tools:Construction11|Equipped crews restore road surfaces before accepting residential assignments.
ConstructionConglomerate|MaterialPurchasingDesk|Material Purchasing Desk|Materials16 Hauling9 Storage-12 CommercialStaff:Trade11|Buyers negotiate direct delivery to contracts without rebuilding warehouse stock.
ConstructionConglomerate|ContractorTrainingYard|Contractor Training Yard|Training15 Construction10 Research-13|Experienced staff supervise practical instruction and spend less time on new designs.
ConstructionConglomerate|RedeploymentClauses|Redeployment Clauses|Repairs17 March8 Industry-12 Displaced:Housebuilding15|Military engineers and contractors leave workshops to rebuild damaged homes during emergencies.
ConstructionConglomerate|QuarryPartnership|Quarry Partnership|Quarrying16 CivicBuilding10 Trade-12 Steel:Fortification11|Partners reserve blocks for civic sites and reinforce them where steel is available.
ConstructionConglomerate|IndependentSiteInspectors|Independent Site Inspectors|Recovery14 TaxDiscontent-11 Construction-13|Public inspection pauses works to check safety and clarify unexpected charges.
ConstructionConglomerate|MilestonePayments|Milestone Payments|Trade13 Construction13 Storage-13 Surplus:Roadworks12|Contractors receive payment at agreed stages and extend road contracts when funds permit.
SpaceCorporation|LaunchFinance|Launch Finance|Research16 Industry9 Trade-14 CompletedLaunch:Influence14|Patrons finance development work and publicise the first successful international launch.
SpaceCorporation|GroundStationLeases|Ground Station Leases|CivicBuilding15 Scouting10 Growth-13|Tracking stations need surveyed land that once supported settlement expansion.
SpaceCorporation|PayloadStandards|Payload Standards|Materials15 Hauling11 Research-13 Tools:Repairs12|Standard fittings let equipped crews maintain cargo modules between launches.
SpaceCorporation|ServiceAgreements|Service Agreements|Trade16 Influence9 Upkeep13 Late:Scouting13|Staffed observation services attract long contracts and guide advanced surveying teams.
SpaceCorporation|FlightReadinessReviews|Flight Readiness Reviews|Training15 Research11 Industry-14|Independent teams assess the launch crew before the next production run.
SpaceCorporation|OrbitalWeatherDesk|Orbital Weather Desk|Harvest14 Sailing11 Research-12 Late:Food12|Analysts give growers and sailors practical forecasts and refine food supply estimates as technology advances.
SpaceCorporation|FuelDeliveryWindows|Fuel Delivery Windows|Hauling16 Storage10 Growth-12 Fuel:Industry11|Shift crews work around scheduled deliveries to keep launch workshops supplied.
SpaceCorporation|PrecisionGroundworks|Precision Groundworks|Repairs15 Quarrying11 Construction-14 Steel:CivicBuilding13|Reinforced platforms require regular maintenance and take resources from routine construction.
EntertainmentConglomerate|OriginalStoryRights|Original Story Rights|Influence15 Trade10 Industry-13|New stories earn licensing income and draw skilled artists away from contract work.|rights|1|Commissioning an original story
EntertainmentConglomerate|SharedCostumeStores|Shared Costume Stores|Materials14 Storage13 Hauling-13 Textiles:Happiness4|Productions share costumes and draw larger audiences when textiles support a varied wardrobe.
EntertainmentConglomerate|RegionalPerformanceTours|Regional Performance Tours|Trade14 Happiness4 Recovery-13|A busy programme brings audiences to local shops and limits rest between shows.
EntertainmentConglomerate|AdaptationCouncil|Adaptation Council|Research15 Influence10 Construction-13 TeachingStaff:Training13|Writers invite teachers to adapt successful works and postpone new venue contracts.
EntertainmentConglomerate|PublicScreeningHalls|Public Screening Halls|CivicBuilding16 Growth8 Food-12|Large indoor venues attract households and require regular refreshments.
EntertainmentConglomerate|CastShareAgreements|Cast Share Agreements|Happiness4 Training12 Trade-13|Performers receive royalties for teaching new cast members to revive older works.
EntertainmentConglomerate|StudioEquipmentPool|Studio Equipment Pool|Repairs16 Industry10 Storage-13 Tools:Materials12|Technicians maintain shared equipment and reuse fittings on several productions.
EntertainmentConglomerate|ArchiveRestorations|Archive Restorations|Research14 Repairs12 Industry-13 LowTrust:Influence12|Restorers return familiar works to public view when audiences question the studio's direction.
SportswearCompany|AthleteSponsorship|Athlete Sponsorship|Influence14 Trade11 Upkeep13|Sponsored athletes compete for public attention and receive service allowances.|sponsor|1|Sponsoring an athlete
SportswearCompany|EnduranceShoeTrials|Endurance Shoe Trials|March14 Recovery11 Research-13 Textiles:Training12|Athletes evaluate supportive footwear on long marches and share their findings with equipped trainees.
SportswearCompany|TrainingKitOrders|Training Kit Orders|Industry14 Training12 Materials-13 Mobilised:Infantry10|Factories reserve durable practice equipment for service companies during mobilisation.
SportswearCompany|CompetitionTailors|Competition Tailors|Repairs15 Trade11 Recovery-13 Textiles:Influence10|Travelling tailors fit athletes just before events and display new fabrics to spectators.
SportswearCompany|FieldFeedbackSessions|Field Feedback Sessions|Research16 Scouting9 Training-13 Veterans:Recovery12|Former competitors describe how equipment performs across rough ground and during rest.
SportswearCompany|ClubUniformFund|Club Uniform Fund|Happiness4 Growth11 Trade-14|Local clubs supply uniforms to families unable to purchase new equipment.
SportswearCompany|WeatherproofFabricLab|Weatherproof Fabric Lab|Research15 Sailing10 Industry-13 Textiles:Recovery12|Boat crews test clothing designs away from the production line in wet conditions.
SportswearCompany|TeamEquipmentExchanges|Team Equipment Exchanges|Materials16 Hauling9 Storage-13 LowReserves:Repairs14|Teams return kit to be mended between competitions when money for replacements runs low.
""";
}
