namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterOriginSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.TheProtagonist].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.TheGenius].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.TheConqueror].PairBonus.Add(NationEffect.March, 0.11f);
        Governments[Government.TheImmortal].PairBonus.Add(NationEffect.Influence, 0.11f);
        ReadSignatureGroup(additions,OriginSignatures);
    }

    private const string OriginSignatures = """
TheProtagonist|OpeningChapters|Opening Chapters|Influence16 Training11 March-13|A public introduction gives the leader a place in the national story.|arc|1|Beginning a personal story
TheProtagonist|PersonalMilestones|Personal Milestones|Research16 Growth11 Trade-13 Milestone:Happiness5|A completed chapter gives households a memory to share.|chapters|After a chapter is completed
TheProtagonist|CivicStorytellers|Civic Storytellers|CivicBuilding16 Happiness4 Training-13 LowTrust:Influence15|Neighbours retell the founding story at local meetings.
TheProtagonist|BuilderBiographies|Builder Biographies|Construction16 Research11 Materials-13 Tools:Repairs15|The leader studies the builders behind important projects.
TheProtagonist|ExpeditionChapters|Expedition Chapters|Scouting16 March11 Harvest-13 Early:Foraging16|The first journeys become lessons in finding supplies.
TheProtagonist|PersonalEditions|Personal Editions|Storage16 Industry11 Growth-13 TeachingStaff:Research15|Writers preserve each version of the leader's account.
TheProtagonist|VeteransRecollections|Veterans Recollections|Training16 Recovery11 Storage-13 Veterans:Influence16|Former soldiers explain how they remember the same campaign.
TheProtagonist|UnfinishedStories|Unfinished Stories|Recovery16 Happiness4 Trade-13 CapitalLost:CivicBuilding15|Residents gather to decide how the story continues after a loss.
TheGenius|ForecastPublishers|Forecast Publishers|Research16 Influence11 Timber-13|The leader publishes predictions before choosing a response.|forecast|1|Publishing a forecast
TheGenius|AvertedCrises|Averted Crises|Storage16 Recovery11 Growth-13 Milestone:Research16|A successful response gives later forecasts a practical example.|prevented|After a predicted crisis is prevented
TheGenius|PantryChecks|Pantry Checks|Food16 Storage11 Trade-13 ShortMeals:Hauling15|Households check emergency food against current needs.
TheGenius|ConditionalEstimates|Conditional Estimates|Materials16 Training11 Industry-13 LowReserves:Repairs16|Planners keep a reserve for work that may become urgent.
TheGenius|EarlyWarningWalks|Early Warning Walks|March16 Scouting11 Growth-13 Early:Roadworks16|Travellers look for signs of strain in outlying districts.
TheGenius|ReserveDebates|Reserve Debates|TaxDiscontent-13 Influence11 Storage-13 LowTrust:Happiness5|Officials explain why funds must be held in reserve.
TheGenius|MerchantsPredictions|Merchants Predictions|Research16 Trade11 Training-13 CommercialStaff:Hauling16|Merchants compare their predictions with the national outlook.
TheGenius|ContingencyLectures|Contingency Lectures|Training16 CivicBuilding11 Recovery-13 TeachingStaff:Research16|Teachers rehearse possible answers to earlier crises.
TheConqueror|TerritorialRegisters|Territorial Registers|Scouting16 Influence11 Materials-13|Surveyors record the territory held before each campaign.|legacy|1|Establishing a campaign register
TheConqueror|ConfirmedGains|Confirmed Gains|Training16 Fortification11 Industry-13 Milestone:Influence16|A recorded gain gives the leader a basis for settlement talks.|gains|After a territorial gain is recorded
TheConqueror|CampaignRoads|Campaign Roads|Roadworks16 March11 Growth-13 Mobilised:Hauling16|Marching crews improve roads used by later supply parties.
TheConqueror|ReconciliationGrants|Reconciliation Grants|Recovery16 TaxDiscontent-11 Trade-13 LowTrust:Happiness5|New districts receive time to adjust to public obligations.
TheConqueror|BoundaryBuilders|Boundary Builders|Fortification16 Construction11 Harvest-13 Tools:Repairs16|Builders reinforce vulnerable borders after the campaign.
TheConqueror|VeteranCouncils|Veteran Councils|Infantry16 Training11 March-13 Veterans:CivicBuilding16|Experienced soldiers advise the new regional administration.
TheConqueror|FieldBaggage|Field Baggage|Hauling16 Storage11 Timber-13 LowReserves:Materials16|Crews preserve useful supplies between marches.
TheConqueror|RestoredHoldings|Restored Holdings|Housebuilding16 Repairs11 Scouting-13 Displaced:Growth15|Officials restore homes left empty during territorial conflict.
TheImmortal|EnduringTitles|Enduring Titles|Influence16 Research11 Hauling-13|The founder records an identity that later leaders can inherit.|identity|1|Establishing an enduring identity
TheImmortal|GenerationalWitnesses|Generational Witnesses|Storage16 Training11 Growth-13 Milestone:Influence16|The first passing generation leaves a record for successors.|generations|After a generation passes
TheImmortal|KeeperVigils|Keeper Vigils|Recovery16 Happiness4 Research-13 FullMeals:Training16|Households take turns hosting the guardian of the founding story.
TheImmortal|ContinuityChambers|Continuity Chambers|CivicBuilding16 Storage11 Timber-13 CapitalLost:Influence16|Successors preserve the title outside the original capital.
TheImmortal|LongApprenticeships|Long Apprenticeships|Training16 Research11 Trade-13 Late:Industry15|Specialists pass on methods learned across successive Ages.
TheImmortal|PersonalMemorials|Personal Memorials|Quarrying16 CivicBuilding11 Food-13 Tools:Construction15|Carvers make room for every generation beneath the founder's name.
TheImmortal|AncestralHoldings|Ancestral Holdings|Housebuilding16 Growth11 Industry-13 Displaced:Recovery16|Visitors can return to the homes remembered by their ancestors.
TheImmortal|FoundersQuestions|Founders Questions|Research16 Scouting11 Storage-13 TeachingStaff:Happiness5|Students revisit questions left unanswered by the first leader.
""";
}
