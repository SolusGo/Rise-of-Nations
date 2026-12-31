namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterEnterpriseSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.LuxuryGoodsCompany].PairBonus.Add(NationEffect.Influence, 0.1f);
        Governments[Government.FarmingEquipmentCompany].PairBonus.Add(NationEffect.FarmBuilding, 0.1f);
        Governments[Government.RestaurantFranchise].PairBonus.Add(NationEffect.Food, 0.09f);
        Governments[Government.AuctionCorporation].PairBonus.Add(NationEffect.Trade, 0.1f);
        Governments[Government.ConsultingCompany].PairBonus.Add(NationEffect.Research, 0.09f);
        Governments[Government.RecruitmentAgency].PairBonus.Add(NationEffect.Training, 0.1f);
        Governments[Government.SecurityCompany].PairBonus.Add(NationEffect.Fortification, 0.09f);
        Governments[Government.AerospaceManufacturer].PairBonus.Add(NationEffect.Industry, 0.1f);
        Governments[Government.ShippingCorporation].PairBonus.Add(NationEffect.Sailing, 0.1f);
        Governments[Government.AnimationStudio].PairBonus.Add(NationEffect.Research, 0.09f);
        Governments[Government.CorporateConglomerate].PairBonus.Add(NationEffect.Trade, 0.1f);
        ReadSignatureGroup(additions,EnterpriseSignatures);
    }

    private const string EnterpriseSignatures = """
LuxuryGoodsCompany|SignatureAtelier|Signature Atelier|Trade15 Influence11 Materials-14|The atelier reserves unusual materials for a small run of prestigious pieces.|atelier|2|Opening an atelier
LuxuryGoodsCompany|NumberedEditions|Numbered Editions|Trade16 Storage8 Happiness-5 CommercialStaff:Influence12|Limited editions keep valuable stock off the shelves until merchants assemble a guest list.
LuxuryGoodsCompany|CraftProvenance|Craft Provenance|Research14 TaxDiscontent-11 Industry-13|Public accounts identify the makers behind each piece and explain the taxes charged.
LuxuryGoodsCompany|PrivateFittings|Private Fittings|Recovery13 Happiness4 Trade-12 Textiles:Growth11|Tailors take time away from ordinary sales to fit clients in their homes.
LuxuryGoodsCompany|CaravanSafeguards|Caravan Safeguards|Hauling14 Scouting12 Upkeep14|Paid guides follow valuable consignments between workshops and distant buyers.
LuxuryGoodsCompany|PreciousOffcuts|Precious Offcuts|Materials17 Repairs9 Trade-13 LowReserves:Industry12|The workshop keeps scraps for restoration and uses them in new work during lean years.
LuxuryGoodsCompany|PatronSalons|Patron Salons|Influence16 CivicBuilding8 Food-12 Surplus:Research11|Wealthy patrons host craftspeople over supper and finance research when money is plentiful.
LuxuryGoodsCompany|HeirloomService|Heirloom Service|Repairs17 Growth8 Industry-13 Tools:Trade12|Families return valuable pieces to specialist restorers before passing them to the next generation.
FarmingEquipmentCompany|FieldPrototypes|Field Prototypes|Harvest15 Research10 Industry-13 Tools:FarmBuilding12|Designers test machinery with growers and improve equipped farm buildings before ordering a production run.|prototype|1|Designing a prototype
FarmingEquipmentCompany|MobileThreshers|Mobile Threshers|Harvest17 Hauling8 Materials-14 Fuel:Food12|Moving threshers between distant fields consumes spare parts and makes extra fuel useful at harvest.
FarmingEquipmentCompany|PloughForgings|Plough Forgings|IronMining16 FarmBuilding10 Trade-13 Steel:Harvest12|The firm reserves metal for ploughs and supplies stronger blades when steel is available.
FarmingEquipmentCompany|RepairCallouts|Repair Callouts|Repairs18 Scouting8 Industry-13 ShortMeals:Harvest14|Service crews leave the factory to restore harvest equipment in districts facing shortages.
FarmingEquipmentCompany|CooperativeHireFleet|Cooperative Hire Fleet|Hauling15 Trade10 Storage-13|Growers hire machines when needed and the fleet occupies valuable sheltered space.
FarmingEquipmentCompany|DemonstrationFields|Demonstration Fields|Training14 Harvest11 Growth-13|Working farms offer practical courses on plots once set aside for new households.
FarmingEquipmentCompany|IrrigationAttachments|Irrigation Attachments|FarmBuilding16 Food9 Construction-13 IndustrialStaff:Materials11|Works staff adapt existing equipment to improve irrigation ahead of ordinary construction.
FarmingEquipmentCompany|SmallholderWarranty|Smallholder Warranty|Repairs16 Happiness4 Trade-14 LowTax:Growth11|Reduced charges for minor repairs help families start farms under light taxation.
RestaurantFranchise|FranchiseLicenceOffice|Franchise Licence Office|Trade16 Training8 Influence-13|Independent operators learn the house format and make local decisions under licence.|licence|2|Granting a franchise licence
RestaurantFranchise|RegionalRecipeTrials|Regional Recipe Trials|Food15 Research11 Storage-14 CommercialStaff:Happiness3|Managers draw ingredients from the stores to test menus with local customers.
RestaurantFranchise|KitchenFitoutGuides|Kitchen Fitout Guides|Construction14 Repairs12 Trade-13 Tools:Industry11|Licensed operators follow common specifications and repair equipment with shared tools.
RestaurantFranchise|InspectionVisits|Inspection Visits|Scouting14 Recovery12 Hauling-13|Inspectors travel between kitchens to review food service and occupy transport seats.
RestaurantFranchise|SharedIngredientOrders|Shared Ingredient Orders|Hauling15 Food10 Growth-13 ShortMeals:Storage13|Combined delivery shifts keep reserve shelves supplied even during meal shortages.
RestaurantFranchise|ApprenticeOperators|Apprentice Operators|Training15 Industry10 Food-13|Practice kitchens use real ingredients to teach new managers and equipment operators.
RestaurantFranchise|NeighbourhoodSeating|Neighbourhood Seating|Happiness4 Growth11 Housebuilding-13|Local dining rooms welcome families and reduce the space available for additional homes.
RestaurantFranchise|RoyaltyReinvestment|Royalty Reinvestment|CivicBuilding14 Materials10 Trade-13 Surplus:Recovery13|A share of licence fees finances public kitchens and care services when funds grow.
AuctionCorporation|LotPreparation|Lot Preparation|Trade15 Materials10 Industry-13|Specialists recover saleable equipment and test it before listing each lot.|lot|1|Listing an auction lot
AuctionCorporation|PublicBidRegisters|Public Bid Registers|TaxDiscontent-14 Influence11 Hauling-13 LowTrust:Happiness4|Open records reassure disappointed bidders but add paperwork before dispatch.
AuctionCorporation|InspectionDays|Inspection Days|Research14 Repairs12 Trade-14 Tools:Materials12|Buyers examine scarce equipment for defects and salvage potential before the bidding opens.
AuctionCorporation|WarehouseAuctions|Warehouse Auctions|Storage17 Hauling10 Growth-13|On-site bidding clears oversized consignments but requires large premises near town.
AuctionCorporation|SeasonalPlantSales|Seasonal Plant Sales|FarmBuilding16 Harvest8 Trade-13 Early:Food12|Growers acquire used machinery through low-priced sales that help young farms feed the settlement.
AuctionCorporation|CollectorPreviews|Collector Previews|Influence14 Happiness4 Storage-14|Rare objects leave storage for public viewing ahead of a sale.
AuctionCorporation|FreightGuarantees|Freight Guarantees|Hauling15 Repairs10 Upkeep13|The auction house pays escorts to deliver equipment and fix damage during transit.
AuctionCorporation|SmallBidderCredit|Small Bidder Credit|Growth11 Trade13 Materials-14 LowReserves:Industry11|Small workshops buy essential equipment on credit when immediate funds are scarce.
ConsultingCompany|AuditEngagements|Audit Engagements|TaxDiscontent-14 Research11 Industry-13|Advisers review operating expenses in sessions that temporarily remove staff from production.|audit|1|Commissioning an audit
ConsultingCompany|FixedTermTeams|Fixed Term Teams|Construction15 Training9 Recovery-13|Experienced consultants teach builders to complete milestones during a demanding engagement.
ConsultingCompany|ProcurementDiagnosis|Procurement Diagnosis|Materials15 Storage12 Trade-13 CommercialStaff:Hauling10|Specialists trace stock losses and work with merchants to shorten delivery routes.
ConsultingCompany|WorkshopPlacementStudy|Workshop Placement Study|Industry16 Research8 Construction-13 IndustrialStaff:Repairs13|Factory teams review machine access before approving new workshop layouts.
ConsultingCompany|InterimOperationsDesk|Interim Operations Desk|Hauling14 Repairs13 Influence-14 LowTrust:TaxDiscontent-11|External advisers take charge of stalled deliveries and explain the recovery budget.
ConsultingCompany|KnowledgeHandover|Knowledge Handover|Training15 Research11 Trade-14 TeachingStaff:CivicBuilding11|Advisers prepare local instructors to continue a project after their contract expires.
ConsultingCompany|IndependentForecasts|Independent Forecasts|Influence14 Storage11 Industry-13 ShortMeals:Food13|Consultants review reserve levels and direct workers to improve food supply during shortages.
ConsultingCompany|PerformanceFee|Performance Fee|Trade15 Construction10 Happiness-5|Contractors earn extra income for early completion and ask staff to work late.
RecruitmentAgency|VacancyNotices|Vacancy Notices|Training15 Trade9 Materials-13 CommercialStaff:Influence11|Public notices help employers reach more applicants and consume a steady supply of paper.|vacancy|1|Advertising a vacancy
RecruitmentAgency|ProbationSupport|Probation Support|Recovery15 Happiness4 Industry-14|Supervisors spend extra time helping new workers adjust to their posts.
RecruitmentAgency|PortableReferences|Portable References|Scouting14 March11 Research-13 Veterans:Training12|Service records travel with recruits and let returning veterans skip unnecessary lessons.
RecruitmentAgency|RegionalPlacementTravel|Regional Placement Travel|Hauling15 Growth11 Upkeep13 Displaced:Housebuilding13|Escorted carriers move families to available work and help those without homes find lodging.
RecruitmentAgency|SeasonalLabourLists|Seasonal Labour Lists|Harvest16 Food9 Construction-13 ShortMeals:FarmBuilding12|Recruiters place builders on farms when the harvest threatens to fall short.
RecruitmentAgency|SkillsAssessmentRooms|Skills Assessment Rooms|Research15 Training12 Storage-14 TeachingStaff:Industry11|Instructors use converted storerooms to assess applicants for workshop positions.
RecruitmentAgency|CommissionCaps|Commission Caps|TaxDiscontent-13 Happiness4 Trade-14 Arrears:Recovery13|Reduced placement charges protect workers and preserve access to care after missed wages.
RecruitmentAgency|ReturnPlacementPromise|Return Placement Promise|Industry15 Repairs10 Growth-13 Tools:Training11|Experienced mechanics return to service desks and teach applicants to use available tools.
SecurityCompany|ProtectionContracts|Protection Contracts|Fortification15 Trade10 Upkeep14|Settlements pay for protection and the company maintains salaried guards near public gates.|contract|2|Negotiating a protection contract
SecurityCompany|EscortRosters|Escort Rosters|Hauling15 Scouting11 Training-13|Experienced escorts leave training duties to guide valuable consignments.
SecurityCompany|WarehouseWatch|Warehouse Watch|Storage17 TowerDamage9 Trade-13|Gate inspections protect commercial stores and delay transactions at busy hours.
SecurityCompany|GuardReliefTeams|Guard Relief Teams|Recovery15 Infantry11 Upkeep14 Veterans:Training11|The company hires reserve teams and draws on former soldiers to train replacements.
SecurityCompany|CommunityReportingDesk|Community Reporting Desk|Influence14 Happiness4 Industry-13 LowTrust:TaxDiscontent-12|Residents bring service complaints to an open desk while production staff document disputed fees.
SecurityCompany|EmergencyWardContracts|Emergency Ward Contracts|Recovery16 Housebuilding10 Materials-14 Displaced:Hauling13|Guarded accommodation consumes building supplies and receives extra deliveries after displacement.
SecurityCompany|GateMaintenanceClause|Gate Maintenance Clause|Repairs16 Fortification10 Roadworks-13 Tools:TowerDamage11|Protection agreements keep gate and watchtower repairs ahead of ordinary road work.
SecurityCompany|CommercialPatrolCharter|Commercial Patrol Charter|Trade14 March10 Scouting-12 CommercialStaff:Influence12|Merchants set predictable patrol routes that leave fewer guards to explore unfamiliar ground.
AerospaceManufacturer|AssemblyJigs|Assembly Jigs|Industry16 Materials10 Construction-14 Tools:Repairs13|Fitters use precision fixtures to reduce waste and restore components in equipped workshops.|tooling|2|Equipping an assembly line
AerospaceManufacturer|AlloySupplyAgreements|Alloy Supply Agreements|IronMining16 Materials9 Trade-13 Steel:Industry14|The company reserves metal for specialised components and uses steel stocks to accelerate assembly.
AerospaceManufacturer|FlightTestSchool|Flight Test School|Training15 Research12 Recovery-14 Late:Scouting13|Extended trials prepare crews to observe distant terrain as aviation matures.
AerospaceManufacturer|ComponentCertification|Component Certification|Repairs16 Research10 Hauling-13|Specialists document and correct defects before releasing assemblies to carriers.
AerospaceManufacturer|PrecisionLogistics|Precision Logistics|Hauling16 Storage9 Roadworks-13 Fuel:Trade13|Dedicated carriers move fragile components on existing routes and accept outside cargo when fuel permits.
AerospaceManufacturer|ExperimentalWingShop|Experimental Wing Shop|Research17 Industry8 Materials-14 IndustrialStaff:Training11|Designers use full-sized samples to investigate new structures with factory apprentices.
AerospaceManufacturer|SupplierContinuityFund|Supplier Continuity Fund|Storage15 Trade11 Growth-13 LowReserves:Materials13|The firm maintains supply contracts through lean periods ahead of household expansion.
AerospaceManufacturer|SharedToolingSchool|Shared Tooling School|Training14 Repairs13 Research-14 TeachingStaff:Industry12|Senior technicians teach multiple assembly teams to maintain compatible tooling.
ShippingCorporation|FreightTimetables|Freight Timetables|Sailing15 Hauling11 Storage-14 CommercialStaff:Trade12|Merchants coordinate departure times to keep cargo moving directly through the port.|schedule|1|Publishing a sailing schedule
ShippingCorporation|BackhaulAgreements|Backhaul Agreements|Trade16 Materials9 Sailing-12|Ships wait for return consignments of raw materials before leaving an overseas port.
ShippingCorporation|PriorityFoodHolds|Priority Food Holds|Food15 Storage11 Trade-13 ShortMeals:Hauling15|Carriers protect space for staples and accelerate deliveries when kitchens report shortages.
ShippingCorporation|DrydockSlots|Drydock Slots|Shipbuilding17 Repairs9 Sailing-13 Tools:Industry12|Ships spend longer in dock so equipped workshops can restore fittings between voyages.
ShippingCorporation|PilotageRetainers|Pilotage Retainers|Sailing16 Scouting9 Upkeep14|Experienced pilots remain on the payroll to guide unfamiliar crews through coastal routes.
ShippingCorporation|PassengerCabins|Passenger Cabins|Growth13 Happiness4 Storage-14 Textiles:Recovery12|Passenger berths replace cargo holds and clean bedding improves conditions on longer journeys.
ShippingCorporation|PortTransferCranes|Port Transfer Cranes|Hauling17 Industry8 Materials-13 Steel:Shipbuilding11|Steel lifting equipment helps shipwrights handle parts alongside heavy cargo.
ShippingCorporation|EmergencyDiversions|Emergency Diversions|Recovery15 Sailing11 Trade-14 Displaced:Food13|Shipping routes change to carry relief workers and food to households in temporary shelter.
AnimationStudio|PitchRoom|Pitch Room|Research15 Influence11 Industry-14|Directors spend production time comparing proposals for original stories.|pitch|1|Approving an animation pitch
AnimationStudio|CharacterWorkshop|Character Workshop|Industry14 Research12 Materials-14 Tools:Trade11|Artists build trial models with available workshop tools before negotiating distribution.
AnimationStudio|BackgroundPainters|Background Painters|Happiness4 Influence12 Construction-13|The studio hires public decorators to create new landscapes and interiors.
AnimationStudio|FrameArchive|Frame Archive|Storage17 Research9 Trade-13|A dedicated vault preserves drawings and unfinished scenes before commercial release.
AnimationStudio|ProductionRelay|Production Relay|Hauling15 Industry11 Recovery-14 IndustrialStaff:Repairs11|Studio teams work long shifts moving sets and repairing equipment between departments.
AnimationStudio|PublicPreviewEvenings|Public Preview Evenings|Trade14 Happiness4 Training-13 LowTrust:Influence12|Local audiences can challenge creative choices and help restore confidence in the studio.
AnimationStudio|ApprenticeAnimators|Apprentice Animators|Training16 Growth9 Industry-13 TeachingStaff:Research12|Senior artists slow production to teach younger residents and test new drawing techniques.
AnimationStudio|CostumeReferenceWardrobe|Costume Reference Wardrobe|Research14 Trade10 Storage-13 Textiles:Happiness4|Artists borrow fabric samples to study movement and invite audiences to costume exhibitions.
CorporateConglomerate|AcquisitionDesk|Acquisition Desk|Trade16 Influence9 Storage-14 Surplus:Industry13|The parent company spends reserves on new subsidiaries and finances integration in prosperous years.|acquire|2|Acquiring a subsidiary
CorporateConglomerate|SharedCorporateServices|Shared Corporate Services|Upkeep-12 Hauling12 Influence-13|Divisions pool escorts and carriers under managers outside the central office.
CorporateConglomerate|SubsidiaryAutonomy|Subsidiary Autonomy|Industry15 Research11 Influence-14 IndustrialStaff:Trade12|Independent factories develop products and negotiate their own contracts.
CorporateConglomerate|IntegrationWorkshops|Integration Workshops|Training16 Repairs10 Construction-14 Tools:Materials12|New divisions learn common repair methods before replacing equipment and premises.
CorporateConglomerate|PortfolioReserves|Portfolio Reserves|Storage17 Materials10 Trade-14 LowReserves:Food12|The parent retains supplies across divisions and protects food deliveries during a cash shortage.
CorporateConglomerate|MergerReviewBoard|Merger Review Board|TaxDiscontent-14 Happiness4 Industry-13 LowTrust:Influence13|Public hearings delay integration while residents challenge the terms of an acquisition.
CorporateConglomerate|ManagementExchanges|Management Exchanges|Scouting14 Training12 Recovery-13 CommercialStaff:Trade11|Branch managers travel frequently to teach commercial teams in unfamiliar regions.
CorporateConglomerate|ConsolidatedPropertyRegister|Consolidated Property Register|Housebuilding14 CivicBuilding12 Research-13 Displaced:Recovery12|Surveyors locate surplus premises that can house residents and provide care after displacement.
""";
}
