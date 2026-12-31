namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterFaithSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.CathedralState].PairBonus.Add(NationEffect.CivicBuilding, 0.1f);
        Governments[Government.MysticalFellowship].PairBonus.Add(NationEffect.Research, 0.09f);
        Governments[Government.ClericalRepublic].PairBonus.Add(NationEffect.TaxDiscontent, -0.09f);
        Governments[Government.PropheticMovement].PairBonus.Add(NationEffect.Influence, 0.09f);
        Governments[Government.SacredCouncil].PairBonus.Add(NationEffect.Happiness, 3f);
        Governments[Government.CovenantSociety].PairBonus.Add(NationEffect.Influence, 0.09f);
        Governments[Government.TempleGuardians].PairBonus.Add(NationEffect.Fortification, 0.1f);
        Governments[Government.ReligiousCommonwealth].PairBonus.Add(NationEffect.Recovery, 0.09f);
        Governments[Government.WanderingMission].PairBonus.Add(NationEffect.March, 0.1f);
        Governments[Government.CultOfPersonality].PairBonus.Add(NationEffect.Influence, 0.1f);
        Governments[Government.ApocalypticFellowship].PairBonus.Add(NationEffect.Storage, 0.1f);
        Governments[Government.AstralPriesthood].PairBonus.Add(NationEffect.Research, 0.1f);
        Governments[Government.NatureFaith].PairBonus.Add(NationEffect.Foraging, 0.1f);
        Governments[Government.AncestorVenerationState].PairBonus.Add(NationEffect.Influence, 0.09f);
        Governments[Government.InterfaithRepublic].PairBonus.Add(NationEffect.Happiness, 3f);
        ReadSignatureGroup(additions,FaithSignatures);
    }

    private const string FaithSignatures = """
CathedralState|PatronsFoundationGuild|Patrons' Foundation Guild|CivicBuilding17 Quarrying8 Housebuilding-12|Donors reserve stone and labour for the first courses of a cathedral.|foundation|2|Laying cathedral foundations
CathedralState|MasterMasonLineages|Master Mason Lineages|Construction14 Research11 Industry-13|Master builders train their successors on the site before taking workshop commissions.
CathedralState|MemorialWindows|Memorial Windows|Influence15 Trade9 Materials-12|Patrons commission coloured glass that draws visitors and consumes costly minerals.
CathedralState|ChoirSchool|Choir School|Happiness4 Training11 Food-12|Choristers receive meals and disciplined instruction in return for public performances.
CathedralState|StoneDeliveryPledges|Stone Delivery Pledges|Quarrying15 Hauling10 Roadworks-13|Teams deliver a fixed number of blocks before attending to the roads.
CathedralState|GenerationalBequests|Generational Bequests|Storage16 Growth10 Trade-12 Surplus:CivicBuilding13|Families keep materials in trust and release extra funds for the next stage when wealth permits.
CathedralState|ScaffoldInspectors|Scaffold Inspectors|Repairs17 Recovery8 Construction-12|A pause between lifts gives inspectors time to replace dangerous platforms.
CathedralState|PilgrimPrecinctInns|Pilgrim Precinct Inns|Housebuilding14 Trade11 FarmBuilding-13|Accommodation for visiting patrons displaces stores and sheds near the precinct.
MysticalFellowship|ContemplationGardens|Contemplation Gardens|Recovery15 Research11 Timber-13|Retreat hosts protect quiet woodland where visitors rest and develop new ideas.|retreat|1|Hosting a retreat
MysticalFellowship|PhilosophersWalks|Philosophers' Walks|Scouting14 Research12 March-13|Guides stop to discuss the landscapes and natural processes along their path.
MysticalFellowship|SeasonOfSilence|Season of Silence|Recovery16 Happiness3 Trade-11 LowTrust:Influence13|A break from public disputes helps unpopular leaders regain a hearing.
MysticalFellowship|OpenReflectionCircles|Open Reflection Circles|Happiness4 Influence11 Training-12|Meetings welcome competing interpretations and take the place of regular drill.
MysticalFellowship|RetreatProvisions|Retreat Provisions|Storage16 Foraging9 Hauling-12|Hosts gather and preserve provisions locally to avoid deliveries during quiet hours.
MysticalFellowship|IllustratedMeditations|Illustrated Meditations|Research14 Industry10 Materials-12|Artisans use special pigments to explain difficult ideas through illustration.
MysticalFellowship|ReturnToService|Return to Service|CivicBuilding13 Repairs12 Growth-12 HighTrust:Recovery11|Returning members volunteer at public buildings and trusted retreats attract more carers.
MysticalFellowship|SmallHermitages|Small Hermitages|Housebuilding15 Foraging10 Influence-13|Independent dwellings near gathering grounds allow study outside the central school.
ClericalRepublic|SeniorBenchRules|Senior Bench Rules|Influence13 Research12 Construction-13|A senior bench studies proposed works before elected officials can commission them.|bench|1|Convening the senior bench
ClericalRepublic|PublicQuestionsSession|Public Questions Session|TaxDiscontent-14 Happiness4 Industry-12|Representatives bring household expenses before the bench during working hours.
ClericalRepublic|LayScholarshipFund|Lay Scholarship Fund|Research15 Growth10 Trade-12|Market income supports students whose families could otherwise afford little time for study.
ClericalRepublic|JointFinanceCommittee|Joint Finance Committee|Storage14 Materials12 CivicBuilding-12|Both chambers reserve supplies before approving spending on public halls.
ClericalRepublic|ParishReturningOfficers|Parish Returning Officers|Scouting12 Influence14 Training-13|Regional officials travel to verify electoral returns during the service calendar.
ClericalRepublic|EmergencyConsent|Emergency Consent|Food14 Hauling11 Influence-12 ShortMeals:Recovery15|Local representatives release deliveries without waiting for the bench when residents go hungry.
ClericalRepublic|BenchRotation|Bench Rotation|Training14 TaxDiscontent-10 Research-12|New officials learn how charges are set while experienced members supervise instead of studying.
ClericalRepublic|CivicPulpits|Civic Pulpits|Happiness4 CivicBuilding11 Trade-12 HighTrust:Influence12|Trusted speakers give public accounts in meeting halls that would otherwise host merchants.
PropheticMovement|PublicForecasts|Public Forecasts|Influence15 Scouting9 Research-11|Travellers bring reports to public declarations before scholars can finish evaluating them.|proclaim,claim2,claim3|1|Announcing a prediction
PropheticMovement|UncertainHarvestReserve|Uncertain Harvest Reserve|Storage17 Harvest8 Trade-12 ShortMeals:Food14|Families prepare grain against conflicting predictions and release it when meals fail.
PropheticMovement|WitnessedDeadlines|Witnessed Deadlines|Training14 Research9 Happiness-4|Observers work to strict deadlines to check the movement's predictions.
PropheticMovement|FailedPromiseHearings|Failed Promise Hearings|TaxDiscontent-13 Happiness4 Influence-11 LowTrust:Research12|Open discussions of missed predictions prompt renewed investigation during a loss of confidence.
PropheticMovement|TravellingProclaimers|Travelling Proclaimers|March14 Influence11 Food-12|Host families provision speakers carrying announcements to outlying settlements.
PropheticMovement|RecordOfFulfilments|Record of Fulfilments|Research15 CivicBuilding9 Timber-11|Scribes preserve public declarations and expand their archive with covered wooden galleries.
PropheticMovement|PracticalContingencies|Practical Contingencies|Repairs15 Hauling11 Construction-13|Crews carry tools to threatened districts before beginning fresh construction.
PropheticMovement|IndependentObservers|Independent Observers|Scouting14 Research11 Influence-13 HighTrust:Trade10|Independent readings can challenge a leader and guide merchants who trust the reports.
SacredCouncil|AssemblyHosts|Assembly Hosts|CivicBuilding14 Growth10 Food-12|Hosts prepare places for visiting representatives and feed their families during deliberations.|assembly|1|Bringing communities together
SacredCouncil|CommonObservanceDays|Common Observance Days|Happiness5 Recovery9 Industry-13|Communities agree on days when members can rest together instead of taking separate shifts.
SacredCouncil|DissentingSeat|Dissenting Seat|TaxDiscontent-13 Research11 March-13|Minority representatives review new obligations before approving a mobilisation.
SacredCouncil|SharedSanctuaryFund|Shared Sanctuary Fund|Repairs16 Materials9 Trade-13 Surplus:CivicBuilding14|Communities pool contributions to maintain shared buildings and expand them when funds permit.
SacredCouncil|IntercommunityKitchens|Intercommunity Kitchens|Food15 Growth10 Storage-13 ShortMeals:Hauling13|Representatives share staples and arrange emergency deliveries between kitchens with different needs.
SacredCouncil|CouncilInterpreters|Council Interpreters|Research13 Influence13 Training-12|Fluent residents leave service courses to explain proposals across communities.
SacredCouncil|IndependentCalendars|Independent Calendars|Happiness4 Trade10 Influence-12|Communities host markets on their own observance schedules without council approval.
SacredCouncil|MediatorsOath|Mediators' Oath|Influence14 Recovery9 Upkeep11 LowTrust:TaxDiscontent-11|Paid mediators stay through difficult talks and settle disputed contributions during unrest.
CovenantSociety|RenewalWitnesses|Renewal Witnesses|Influence14 TaxDiscontent-10 Hauling-11|Witnesses visit households to record renewed promises and clarify contributions before deliveries resume.|renew|1|Renewing the covenant
CovenantSociety|MutualCareClause|Mutual Care Clause|Recovery16 Growth9 Industry-12|Families promise days away from the workshop to care for sick neighbours.
CovenantSociety|MaintenanceCovenant|Maintenance Covenant|Repairs18 Materials8 Construction-13|Each generation promises to restore existing public works before proposing new ones.
CovenantSociety|GranaryUndertaking|Granary Undertaking|Storage16 Harvest10 Trade-13 ShortMeals:Food15|Growers pledge a share of their harvest to neighbours who cannot obtain a meal.
CovenantSociety|AnnualReckoning|Annual Reckoning|Research13 TaxDiscontent-13 March-12|Households examine the year's promises before renewing service obligations.
CovenantSociety|PledgedRescueCrews|Pledged Rescue Crews|Sailing15 Recovery9 Training-12|Every coastal signatory keeps a rested boat crew available for rescue duty.
CovenantSociety|TransferOfPromises|Transfer of Promises|Growth11 Housebuilding12 Influence-12 HighTrust:Trade11|Trusted neighbours inherit housing obligations by agreement and can arrange exchanges independently.
CovenantSociety|VoluntaryRelease|Voluntary Release|Happiness4 Recovery11 Roadworks-12|A family in difficulty can ask its neighbours for a season away from public road duty.
TempleGuardians|RescueVaults|Rescue Vaults|Storage17 Fortification10 Housebuilding-14|Guardians line underground rooms with stone that might otherwise supply new homes.|vault|2|Preparing a vault
TempleGuardians|EmergencyCarriers|Emergency Carriers|Hauling16 March9 Recovery-13|Trained bearers move important objects quickly at the expense of long rests.
TempleGuardians|RestorersCircle|Restorers' Circle|Repairs16 Research11 Materials-13|Specialists test replacement materials before restoring damaged objects.
TempleGuardians|NightCourtyardGuard|Night Courtyard Guard|TowerDamage15 Infantry9 Upkeep12|A permanent watch protects the entrances and keeps sentries on the towers after dark.
TempleGuardians|CatalogueOfFragments|Catalogue of Fragments|Research16 Materials8 Construction-12 LowReserves:Repairs15|Recorded fragments can replace costly materials during a shortage of funds.
TempleGuardians|SiteEvacuationMaps|Site Evacuation Maps|Scouting15 Hauling10 Trade-12|Keepers reserve transport routes and mark exits for moving endangered collections.
TempleGuardians|CeremonialEscortSchool|Ceremonial Escort School|Training14 Archery10 CivicBuilding-13|The guard uses public halls to teach recruits how to protect processions.
TempleGuardians|OpenCollections|Open Collections|Happiness4 Influence12 Storage-12 HighTrust:Research13|Trusted custodians make objects available for study in galleries converted from storerooms.
ReligiousCommonwealth|CharityKitchens|Charity Kitchens|Food16 Recovery8 Trade-13 ShortMeals:Hauling15|Voluntary kitchens recruit extra carriers to feed households missed by ordinary trade.|kitchen|2|Opening a charity kitchen
ReligiousCommonwealth|ServicePledges|Service Pledges|CivicBuilding13 Repairs13 Industry-12|Members contribute workshop days to maintaining community halls.
ReligiousCommonwealth|SharedAlmshouses|Shared Almshouses|Housebuilding16 Happiness3 Materials-12|Households contribute usable materials to secure lodging for neighbours in need.
ReligiousCommonwealth|VolunteerDispensaries|Volunteer Dispensaries|Recovery17 Research7 Training-12|Volunteers learn basic care and set aside service courses to staff treatment rooms.
ReligiousCommonwealth|SchoolroomGifts|Schoolroom Gifts|Research14 Growth11 Storage-12|Donated tools and books pass from the public stores into family classrooms.
ReligiousCommonwealth|HouseholdVisitation|Household Visitation|Scouting13 Recovery12 March-11|Visitors learn remote routes while allowing time for care at every stop.
ReligiousCommonwealth|TransparentGiving|Transparent Giving|TaxDiscontent-12 Influence12 Trade-11 HighTrust:CivicBuilding12|Accountable gifts draw support for public halls from trusted households with money to spare.
ReligiousCommonwealth|HarvestForOthers|Harvest for Others|Harvest16 Food8 Industry-12|Volunteers leave crafts to bring in crops on behalf of households unable to work.
WanderingMission|MissionPackers|Mission Packers|Hauling15 March10 Storage-13|The travelling household leaves bulky reserves behind and packs only what carriers can manage.|provisions|1|Equipping the mission
WanderingMission|HostingCircuit|Hosting Circuit|Growth12 Influence10 Food-13|Host towns feed the visiting leadership and welcome families who travel with it.
WanderingMission|PortableSchool|Portable School|Research14 Training11 Materials-12|Teachers equip students with tools that can move between settlements.
WanderingMission|RiversideMeetings|Riverside Meetings|Sailing13 Trade13 Roadworks-13|Leaders follow navigable routes to meet market communities before funding inland roads.
WanderingMission|VisitingHealers|Visiting Healers|Recovery16 Scouting9 Growth-12 ShortMeals:Food13|Healers travel away from home to bring care and essential meals to isolated households.
WanderingMission|RoadsideHearings|Roadside Hearings|TaxDiscontent-14 Influence10 March-13 LowTrust:Happiness4|Leaders pause to hear local grievances and reassure communities that distrust the mission.
WanderingMission|ItinerantRepairs|Itinerant Repairs|Repairs16 Hauling11 Industry-13|Travelling craftsmen bring spare parts from their workshops to each stop on the circuit.
WanderingMission|ReturnInvitations|Return Invitations|Happiness4 Trade12 CivicBuilding-13|Repeat visits draw merchants and give residents an alternative to building a permanent meeting hall.
CultOfPersonality|PublicRallies|Public Rallies|Influence16 Happiness3 Industry-13 HighTrust:Training12|Crowds leave their workshops to hear the leader and popular speeches encourage recruitment.|rally|1|Holding a rally
CultOfPersonality|PersonalEmblems|Personal Emblems|Industry15 Influence9 Materials-13|Public commissions keep craft shops busy making insignia from valuable materials.
CultOfPersonality|LeadersWelcomeRoad|Leader's Welcome Road|Roadworks16 Trade9 FarmBuilding-13|Ceremonial roads draw visitors and displace agricultural buildings near town.
CultOfPersonality|SponsorsClinics|Sponsor's Clinics|Recovery15 Happiness4 TaxDiscontent13|Public fees pay for treatment rooms bearing the leader's name.
CultOfPersonality|OfficialBiography|Official Biography|Research12 Influence15 Trade-14|Scribes collect testimony for the authorised biography before handling commercial records.
CultOfPersonality|LoyaltyDecorations|Loyalty Decorations|Training14 Infantry11 Upkeep13|Service distinctions come with allowances for experienced instructors and soldiers.
CultOfPersonality|ReputationHearings|Reputation Hearings|TaxDiscontent-13 Research10 Influence-14 LowTrust:Happiness4|Opening disputed claims to public examination can calm residents who doubt the leader.
CultOfPersonality|PersonalReliefTrain|Personal Relief Train|Hauling15 Food9 Storage-13 ShortMeals:Recovery12|The leader's household empties its stores to carry relief to districts missing meals.
ApocalypticFellowship|ContingencyCaches|Contingency Caches|Storage18 Food8 Trade-13 ShortMeals:Hauling16|Remote food stores stay closed to merchants and release supplies when meals fail.|cache|1|Preparing emergency stores
ApocalypticFellowship|ShelterRehearsals|Shelter Rehearsals|Training15 March10 Industry-13|Households leave work to practise reaching shelter together.
ApocalypticFellowship|EvacuationTrails|Evacuation Trails|Scouting15 Roadworks11 Timber-13|Crews mark reserve routes and reinforce crossings with timber.
ApocalypticFellowship|SeedPreservationVaults|Seed Preservation Vaults|Harvest14 Storage12 Materials-13|Durable containers protect seed for planting after a failed crop.
ApocalypticFellowship|CommunityReassurance|Community Reassurance|Happiness5 TaxDiscontent-8 Influence-12 LowTrust:Recovery11|Listening to frightened households limits the leadership's discretion and improves care during a crisis of confidence.
ApocalypticFellowship|RedundantWaterworks|Redundant Waterworks|Repairs15 Fortification11 CivicBuilding-13|A second set of pipes and cisterns protects walled shelters before other public works proceed.
ApocalypticFellowship|PostponementReviews|Postponement Reviews|Research15 TaxDiscontent-9 March-13|When a forecast changes, members examine spending again before mobilising.
ApocalypticFellowship|RebuildingTeams|Rebuilding Teams|Construction14 Recovery11 Trade-13 LowReserves:Materials13|Trained volunteers reuse damaged supplies to rebuild homes when relief money runs low.
AstralPriesthood|ObservationCalendar|Observation Calendar|Research16 Influence8 Recovery-12|Nightly observations establish a calendar recognised by distant communities and cost observers sleep.|observe|1|Organising an observation
AstralPriesthood|StarPilotExchange|Star Pilot Exchange|Sailing16 Scouting9 Trade-13|Pilots compare bearings from different coasts before returning to cargo voyages.
AstralPriesthood|SolsticeFields|Solstice Fields|Harvest15 FarmBuilding10 Timber-13|Long sight lines between field markers determine the planting days and restrict timber planting.
AstralPriesthood|MoonlitGatherings|Moonlit Gatherings|Happiness5 Growth8 Training-12|Public gatherings after sunset bring households together and postpone early drill.
AstralPriesthood|ObservatoryMasonry|Observatory Masonry|Quarrying16 CivicBuilding9 Housebuilding-13|Specialist stonecutters prepare stable observation platforms before accepting residential work.
AstralPriesthood|StarRecordCopies|Star Record Copies|Research14 Storage12 Materials-13 Late:Sailing12|Duplicate observation books survive the loss of an instrument and inform advanced navigation.
AstralPriesthood|RevisedPlantingTables|Revised Planting Tables|Harvest16 Research9 Influence-13|Researchers amend seasonal instructions when measurements disagree with authority.
AstralPriesthood|PublicSkyLessons|Public Sky Lessons|Training13 Happiness4 Industry-11 HighTrust:Research11|Trusted observers recruit residents to help record the sky after shorter workshop shifts.
NatureFaith|SeasonalReserves|Seasonal Reserves|Foraging16 Research9 Timber-13|Protected groves support wild foods and allow repeated studies of plant recovery.|reserve|1|Establishing a nature reserve
NatureFaith|RiverRestDays|River Rest Days|Food14 Recovery11 Sailing-13|Quiet stretches of water protect food sources and give boat crews a rest.
NatureFaith|SacredOrchardDuty|Sacred Orchard Duty|Harvest15 Growth10 Construction-13|Families tend culturally important fruit trees during days set aside from building work.
NatureFaith|HabitatSurveyWalks|Habitat Survey Walks|Scouting16 Research9 March-12|Community guides stop to record changes along protected trails.
NatureFaith|TimberRenewalPromise|Timber Renewal Promise|Timber14 Foraging11 Industry-12 Early:Harvest11|Residents gather seedlings and tend mixed woodland before joining workshop shifts.
NatureFaith|LowImpactShelters|Low Impact Shelters|Housebuilding14 Repairs11 Quarrying-13|Light frames can be mended locally and allow communities to limit quarrying.
NatureFaith|CeremonialSeedExchange|Ceremonial Seed Exchange|Trade12 Harvest14 Storage-13 FullMeals:Growth12|Families exchange seed from their stores and help newcomers plant when meals are abundant.
NatureFaith|RestorationPilgrims|Restoration Pilgrims|Recovery13 Influence13 Materials-13|Visitors contribute building supplies to restore damaged trails and springs.
AncestorVenerationState|MemorialDedications|Memorial Dedications|Influence15 CivicBuilding10 Quarrying-13|Families take stone workers away from quarries to carve public memorials.|memorial|2|Dedicating a memorial
AncestorVenerationState|FamilyWitnessAccounts|Family Witness Accounts|Research14 Happiness4 Training-13|Residents compare memories of relatives in sessions held during regular drill hours.
AncestorVenerationState|InheritedHomeGrants|Inherited Home Grants|Growth14 Housebuilding9 TaxDiscontent13|Public grants help descendants maintain homes connected to their family history.
AncestorVenerationState|DaysOfRemembrance|Days of Remembrance|Happiness5 Recovery8 Industry-12 HighTrust:Influence11|Households pause work to visit memorials and trusted leaders speak on behalf of the community.
AncestorVenerationState|NamedGardenPlots|Named Garden Plots|Harvest14 Foraging12 Housebuilding-13|Households preserve old fruit and herb gardens against residential expansion.
AncestorVenerationState|LineageApprentices|Lineage Apprentices|Training14 Industry10 Research-13|Students reproduce family techniques before experimenting with new methods.
AncestorVenerationState|MemorialRepairDuties|Memorial Repair Duties|Repairs17 Materials9 Trade-12 LowReserves:Quarrying11|Relatives give tools and cut replacement stone when memorial funds run short.
AncestorVenerationState|ReturningHouseholdRoutes|Returning Household Routes|Hauling14 Growth11 Food-13|Families share carts and meals with relatives returning to ancestral homes.
InterfaithRepublic|InterfaithForum|Interfaith Forum|Influence13 Happiness4 Industry-13|Community representatives leave their regular work to mediate disputes in public.|forum|1|Opening a dialogue
InterfaithRepublic|CommonSchoolCharter|Common School Charter|Research15 Training10 TaxDiscontent13|Communities share the cost of classrooms and a jointly chosen syllabus.
InterfaithRepublic|RotatingQuietDays|Rotating Quiet Days|Recovery15 Growth9 Trade-13|Households can observe different days of rest at the expense of common market hours.
InterfaithRepublic|SharedKitchenStandards|Shared Kitchen Standards|Food15 Recovery10 Storage-14 ShortMeals:Hauling14|Separate cooking needs take extra supplies and prompt joint deliveries when meals run short.
InterfaithRepublic|NeutralCivicHalls|Neutral Civic Halls|CivicBuilding16 Trade8 Influence-13|Public halls host markets and meetings without granting a central authority control of observance.
InterfaithRepublic|MinorityPetitions|Minority Petitions|TaxDiscontent-14 Research9 March-12 LowTrust:Happiness4|Proceedings pause for disputed service obligations and public hearings reassure minority communities.
InterfaithRepublic|NeighbouringCelebrationFund|Neighbouring Celebration Fund|Growth11 Happiness5 Storage-14|Participating households pool provisions for festivals that welcome new residents.
InterfaithRepublic|JointCustodianship|Joint Custodianship|Repairs16 Training10 Construction-13 HighTrust:CivicBuilding11|Trusted custodians train one another to maintain shared buildings before starting new projects.
""";
}
