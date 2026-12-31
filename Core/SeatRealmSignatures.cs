namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterRealmSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.AngelicOrder].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.RuneKingdom].PairBonus.Add(NationEffect.Construction, 0.11f);
        Governments[Government.CrystalCommonwealth].PairBonus.Add(NationEffect.Industry, 0.11f);
        Governments[Government.PhoenixDynasty].PairBonus.Add(NationEffect.Recovery, 0.12f);
        Governments[Government.KingdomOfDreams].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.MirrorRealm].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.KingdomOfShadows].PairBonus.Add(NationEffect.Scouting, 0.11f);
        Governments[Government.EternalWinterCourt].PairBonus.Add(NationEffect.Storage, 0.12f);
        Governments[Government.SunKingdom].PairBonus.Add(NationEffect.Industry, 0.12f);
        Governments[Government.MoonlitRepublic].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.RealmOfSpirits].PairBonus.Add(NationEffect.Training, 0.11f);
        Governments[Government.ElementalCouncil].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.KingdomOfBeasts].PairBonus.Add(NationEffect.Scouting, 0.11f);
        Governments[Government.FloatingCastleDominion].PairBonus.Add(NationEffect.Fortification, 0.11f);
        Governments[Government.ChronomancerAssembly].PairBonus.Add(NationEffect.Research, 0.12f);
        ReadSignatureGroup(additions,RealmSignatures);
    }

    private const string RealmSignatures = """
AngelicOrder|VowReaders|Vow Readers|Influence17 Training12 Industry-17|New members hear what they must protect before making their vow.|vows|1|Making a protective oath
AngelicOrder|HonouredRescues|Honoured Rescues|Recovery17 March12 Materials-17 Milestone:Happiness5|A completed rescue shows the community how a vow is kept.|rescues|After a rescue is completed
AngelicOrder|WingWardens|Wing Wardens|Scouting17 Recovery12 Damage-17 Displaced:Hauling16|Guardians search for isolated families and help them move their belongings.
AngelicOrder|HaloRooms|Halo Rooms|CivicBuilding17 Happiness4 Storage-17 LowTrust:Influence15|Residents meet the order in quiet rooms beneath a ring of light.
AngelicOrder|ProtectiveBells|Protective Bells|TowerDamage17 March12 Research-17 Mobilised:Recovery16|Watchers ring a different bell for each quarter of the town.
AngelicOrder|GiftsOfBread|Gifts of Bread|Food17 Recovery12 Trade-17 ShortMeals:Foraging17|Vowed households reserve bread for people who cannot reach a market.
AngelicOrder|VigilMentors|Vigil Mentors|Training17 Research12 Scouting-17 Veterans:Influence16|Returning guardians explain the choices they faced during long vigils.
AngelicOrder|GatehouseHosts|Gatehouse Hosts|Housebuilding17 Fortification12 Timber-17 CapitalLost:Growth16|The order prepares spare quarters within its outer walls.
RuneKingdom|InscriptionTutors|Inscription Tutors|Training17 Research12 Quarrying-17|Tutors teach the strokes used to inscribe the first building.|script|1|Opening an inscription school
RuneKingdom|RecordedCarvings|Recorded Carvings|Storage17 CivicBuilding12 Trade-17 Milestone:Construction16|A completed carving leaves a pattern for the next building crew.|carvings|After a carving is completed
RuneKingdom|LintelCutters|Lintel Cutters|Quarrying18 Repairs11 Industry-17 Tools:Housebuilding16|Craftspeople fit carved stone above heavily used doors.
RuneKingdom|RuneLedgers|Rune Ledgers|Research17 Materials12 Hauling-17 TeachingStaff:Training16|Students compare the material needs of different inscriptions.
RuneKingdom|ProtectiveGlyphs|Protective Glyphs|Fortification17 TowerDamage12 Growth-17 Steel:Repairs16|Wall builders set engraved metal plates beside the most exposed gates.
RuneKingdom|RoadsideInscriptions|Roadside Inscriptions|Roadworks17 March12 Timber-16 Early:Scouting16|Travellers learn to recognise the sign for the next settlement.
RuneKingdom|HarvestSigns|Harvest Signs|Harvest17 Food12 Hauling-17 FullMeals:Happiness5|Growers carve signs of plenty on the doors of their barns.
RuneKingdom|SharedAlphabets|Shared Alphabets|Influence17 Trade12 Research-16 CommercialStaff:Storage15|Merchants agree on simple marks for the contents of sealed cases.
CrystalCommonwealth|PrismTreasurers|Prism Treasurers|Storage17 Research12 Growth-16|Treasurers count prisms and reserve a chamber for their resonance.|prisms|1|Opening a crystal treasury
CrystalCommonwealth|HarmonicCycles|Harmonic Cycles|Training17 Industry12 Timber-17 Milestone:Research16|A completed cycle lets apprentices compare resonance between districts.|cycles|After a crystal cycle is completed
CrystalCommonwealth|CrystalCarriers|Crystal Carriers|Hauling18 Recovery11 Trade-17 LowReserves:Materials16|Carriers pack fragile crystals in reusable cases for difficult journeys.
CrystalCommonwealth|DistrictResonators|District Resonators|CivicBuilding17 Influence12 Materials-17 LowTrust:TaxDiscontent-16|Each district can demonstrate what its share of resonance supports.
CrystalCommonwealth|FacetingWheels|Faceting Wheels|Industry17 Repairs12 Research-16 Tools:Trade16|Makers maintain cutting wheels for precision fittings and decorative stones.
CrystalCommonwealth|PrismaticRoofs|Prismatic Roofs|Housebuilding17 Happiness5 Quarrying-17 Surplus:Growth15|Residents place spare crystal pieces in roof openings to scatter light.
CrystalCommonwealth|SharedRefractions|Shared Refractions|Research17 Training12 Hauling-16 TeachingStaff:Influence16|Tutors hold public demonstrations of the patterns seen through competing prisms.
CrystalCommonwealth|DeepCrystalGalleries|Deep Crystal Galleries|Quarrying17 IronMining12 Food-17 Steel:Construction16|Miners reinforce the chambers holding the oldest crystals.
PhoenixDynasty|AshCovenants|Ash Covenants|Influence17 Recovery12 Growth-17|Surviving officers agree which duties should return with the dynasty.|ashes|1|Making a renewal pact
PhoenixDynasty|FirstRebirth|First Rebirth|CivicBuilding17 Training12 Trade-17 Milestone:Recovery16|The first renewal gives officials a record of how services were restored.|rebirths|After a rebirth is completed
PhoenixDynasty|EmberShelters|Ember Shelters|Housebuilding17 Storage12 Timber-17 Displaced:Happiness5|Families keep rooms ready for those who return after a defeat.
PhoenixDynasty|RekindledWorkshops|Rekindled Workshops|Repairs18 Industry11 Research-17 Fuel:Materials15|Makers restore old hearths and sort the fittings that survived.
PhoenixDynasty|DynasticSurvivors|Dynastic Survivors|Training17 March12 Trade-17 CapitalLost:Influence17|Officials practise carrying essential records away from a threatened capital.
PhoenixDynasty|AshFieldCrops|Ash Field Crops|Harvest17 Food12 Industry-17 ShortMeals:Foraging16|Growers set aside a quick crop for the difficult weeks of renewal.
PhoenixDynasty|PhoenixBanners|Phoenix Banners|Influence17 Happiness4 Materials-16 Textiles:Training16|Families sew the colours of earlier reigns into the new banner.
PhoenixDynasty|RenewalReserves|Renewal Reserves|Storage18 Materials10 Scouting-17 LowReserves:Repairs15|The dynasty retains a supply of parts against a future rebuilding effort.
KingdomOfDreams|DreamCouncillors|Dream Councillors|Influence17 Research12 Harvest-17|Delegates gather residents' wishes before choosing a common project.|dreams|1|Convening a dream council
KingdomOfDreams|FulfilledWishes|Fulfilled Wishes|Growth17 Training12 Storage-17 Milestone:Happiness5|A fulfilled wish gives households reason to present their next ambition.|wishes|After a wish is fulfilled
KingdomOfDreams|DreamJournals|Dream Journals|Research17 Recovery12 March-17 TeachingStaff:Training16|Teachers help residents turn memories of dreams into proposals they can discuss.
KingdomOfDreams|DreamersRestChambers|Dreamers Rest Chambers|Housebuilding17 Recovery12 Research-17 LowTrust:Happiness5|Shared homes reserve a quiet room for residents who need rest.
KingdomOfDreams|ImaginedMarkets|Imagined Markets|Trade17 Industry12 Research-16 CommercialStaff:Influence16|Traders display samples of goods that residents hope to see made.
KingdomOfDreams|CloudArchitects|Cloud Architects|Construction17 CivicBuilding12 Timber-17 Tools:Repairs15|Builders work from sketches of halls first imagined in sleep.
KingdomOfDreams|DreamOrchards|Dream Orchards|Food17 Happiness5 Materials-17 FullMeals:Growth16|Gardeners recreate the orchards described by children at the council.
KingdomOfDreams|NightCompanions|Night Companions|Recovery18 Training11 Trade-17 Displaced:Influence16|Volunteers visit newly arrived families who struggle to rest away from home.
MirrorRealm|ReflectionChambers|Reflection Chambers|Research17 CivicBuilding12 March-17|Council members meet beside a mirrored record of their own decisions.|mirror|1|Establishing a reflection chamber
MirrorRealm|ConsideredReflections|Considered Reflections|Training17 Influence12 Trade-16 Milestone:Research16|A completed reflection gives students a second account of the same choice.|reflections|After a reflection is completed
MirrorRealm|ReversedMaps|Reversed Maps|Scouting17 Research12 Growth-17 Early:Roadworks16|Surveyors compare mirrored routes with the tracks they can see.
MirrorRealm|PolishedPanels|Polished Panels|Industry17 Repairs12 Quarrying-17 Tools:CivicBuilding16|Artisans keep the tall mirrors of the assembly free of damage.
MirrorRealm|TwinEstimates|Twin Estimates|TaxDiscontent-15 Materials12 Trade-17 HighTax:Influence15|Clerks set projected costs beside what the district actually pays.
MirrorRealm|MirroredCourtrooms|Mirrored Courtrooms|Influence17 Happiness5 March-17 LowTrust:Recovery16|Delegates repeat a dispute from the other household's point of view.
MirrorRealm|OppositeShorePilots|Opposite Shore Pilots|Sailing17 Scouting12 Storage-17 Veterans:Training16|Returning pilots compare the two sides of a waterway with new crews.
MirrorRealm|HouseholdDoubles|Household Doubles|Housebuilding17 Growth12 Research-17 Displaced:Storage16|Architects reverse a familiar plan to reuse fittings in replacement homes.
KingdomOfShadows|ShadowOffices|Shadow Offices|Influence17 Scouting12 Growth-17|Clerks mark the daylight hours available to the shadow court.|shades|1|Establishing a shadow office
KingdomOfShadows|VeilRecords|Veil Records|Research17 Training12 Food-17 Milestone:Influence16|A completed veil gives the court a reference for the next change of light.|veils|After a veil is completed
KingdomOfShadows|LongShadowPaths|Long Shadow Paths|March17 Foraging12 Industry-17 Early:Scouting15|Guides mark shaded paths for residents gathering food outside town.
KingdomOfShadows|TwilightMarkets|Twilight Markets|Trade17 Happiness4 Harvest-17 CommercialStaff:Hauling16|Market crews open an extra round of stalls as daylight fades.
KingdomOfShadows|ShadeGalleries|Shade Galleries|CivicBuilding17 Recovery12 Trade-17 Fuel:Research16|Readers use quiet galleries as the days grow short.
KingdomOfShadows|ShadowDials|Shadow Dials|Research17 Industry12 Materials-16 Tools:Training16|Apprentices measure changing shadows across carved stone faces.
KingdomOfShadows|DuskWatchers|Dusk Watchers|TowerDamage17 Scouting12 Hauling-17 Mobilised:Fortification15|Watchers learn which stretches of wall lose daylight first.
KingdomOfShadows|MorningPetitions|Morning Petitions|TaxDiscontent-15 March12 Research-17 LowTrust:Happiness5|Residents bring requests to the court while the square is still bright.
EternalWinterCourt|WinterProvisioners|Winter Provisioners|Storage18 Food11 Research-17|Keepers count supplies before the first long stretch of cold.|winter|1|Preparing winter stores
EternalWinterCourt|SurvivingWinters|Surviving Winters|Training18 Recovery12 Trade-17 Milestone:Growth16|A winter survived gives new households a proven way to organise the next one.|winters|After a winter is survived
EternalWinterCourt|SnowRoads|Snow Roads|Roadworks17 Hauling12 Industry-17 Tools:March16|Crews keep the busiest supply tracks passable after fresh snow.
EternalWinterCourt|InsulatedWalls|Insulated Walls|Housebuilding17 Repairs12 Timber-17 Textiles:Recovery16|Residents line shared walls to retain warmth through long nights.
EternalWinterCourt|FrostGardens|Frost Gardens|Harvest17 Research12 Materials-16 ShortMeals:Food16|Growers compare hardy crops for fields with a brief growing season.
EternalWinterCourt|WinterHearths|Winter Hearths|Happiness5 Recovery12 Timber-16 Fuel:Growth16|Neighbours share a heated room when household supplies run low.
EternalWinterCourt|ColdWeatherPatrols|Cold Weather Patrols|Scouting17 March12 Trade-17 Veterans:Training16|Experienced walkers teach recruits how to pace a long winter watch.
EternalWinterCourt|EmergencySledges|Emergency Sledges|Hauling18 Storage10 Timber-17 Displaced:Recovery16|Light sledges carry bedding and stores to newly arrived families.
SunKingdom|SunCompanies|Sun Companies|Industry17 Influence12 Timber-17|Workers and ceremonial officers agree how the company will share stored sunlight.|sun|1|Establishing a solar company
SunKingdom|FlareRecords|Flare Records|Research17 Storage12 Trade-16 Milestone:Industry16|The first recorded flare gives workshops an example for timing their next shift.|flares|After a solar flare is recorded
SunKingdom|DaylightKilns|Daylight Kilns|Materials17 Repairs12 Growth-16 Fuel:Industry16|Kiln workers use bright periods to prepare fittings for later repairs.
SunKingdom|SharedSundials|Shared Sundials|Training17 March12 Research-17 Early:Harvest16|Growers coordinate their work by the dial in the central square.
SunKingdom|GoldenCanopies|Golden Canopies|CivicBuilding17 Happiness4 Timber-17 Textiles:Influence16|Artisans hang sunlit cloth above civic gatherings.
SunKingdom|NoonReserves|Noon Reserves|Storage18 Materials11 Industry-17 LowReserves:Recovery15|Officials retain equipment for essential services before approving extra production.
SunKingdom|RadiantWorkshops|Radiant Workshops|Industry18 Training11 Trade-17 Tools:Repairs16|Apprentices practise fitting reflective surfaces to ordinary workshop equipment.
SunKingdom|CeremonialRest|Ceremonial Rest|Happiness5 Recovery12 Harvest-17 FullMeals:Growth16|Residents join a midday ceremony when stores can support time away from the fields.
MoonlitRepublic|LunarCalendars|Lunar Calendars|Research17 Influence12 Trade-17|Observers announce the nights reserved for production and celebration.|moon|1|Adopting a lunar calendar
MoonlitRepublic|FullMoonFestivals|Full Moon Festivals|Growth17 Recovery12 Materials-17 Milestone:Happiness5|A completed festival gives neighbours a shared memory of the lunar season.|festivals|After a festival is completed
MoonlitRepublic|MoonWatchCrews|Moon Watch Crews|Scouting17 Training12 Timber-17 Veterans:March15|Experienced watchers teach recruits to read the ground in changing light.
MoonlitRepublic|NightWeavers|Night Weavers|Industry17 Trade12 Research-17 Textiles:Happiness5|Weavers bring work to the public square on bright nights.
MoonlitRepublic|EveningDeliveries|Evening Deliveries|Hauling18 March11 Research-17 Fuel:Storage15|Carriers take late deliveries between storehouses along lit streets.
MoonlitRepublic|LunarSeedBeds|Lunar Seed Beds|Harvest17 Research12 Growth-17 ShortMeals:Food16|Growers compare planting dates across the lunar cycle.
MoonlitRepublic|QuietMorningRules|Quiet Morning Rules|Recovery18 Happiness4 Trade-17 LowTrust:TaxDiscontent-16|Markets open later to let night workers rest.
MoonlitRepublic|MoonlitHarbours|Moonlit Harbours|Sailing17 Scouting12 Industry-17 CommercialStaff:Trade16|Pilots guide visiting ships into harbour when moonlight marks the entrance.
RealmOfSpirits|AncestralTutors|Ancestral Tutors|Training17 Research12 Growth-16|Teachers invite families to share the stories of residents who have died.|ancestors|1|Opening an ancestral school
RealmOfSpirits|RecoveredMemories|Recovered Memories|Influence17 Storage12 Industry-17 Milestone:Happiness5|A recovered memory gives relatives a way to share an ancestor's achievements.|memories|After a memory is recovered
RealmOfSpirits|MemorialGardens|Memorial Gardens|CivicBuilding17 Recovery12 Quarrying-17 Displaced:Growth16|Families plant a memorial garden when they cannot return to a former home.
RealmOfSpirits|VoicesOfMakers|Voices of Makers|Industry17 Materials12 Research-17 Tools:Repairs16|Apprentices follow the workshop practices remembered by older households.
RealmOfSpirits|NamesAtHarvest|Names at Harvest|Harvest17 Food12 Research-17 FullMeals:Influence15|Growers remember earlier generations at a shared meal after the harvest.
RealmOfSpirits|OralMaps|Oral Maps|Scouting17 March12 Storage-17 Early:Roadworks16|Guides follow remembered landmarks to locate old paths.
RealmOfSpirits|CarvedFamilyTrees|Carved Family Trees|Timber17 Training12 Industry-17 TeachingStaff:Research16|Pupils carve branching records of the families who settled each district.
RealmOfSpirits|QuietVigils|Quiet Vigils|Recovery17 Happiness5 Hauling-17 LowTrust:Influence16|Residents set aside an evening to hear memories from households rarely represented.
ElementalCouncil|FourSchoolCharter|Four School Charter|CivicBuilding17 Training12 Research-17|The council agrees on space and staff for four competing schools.|circle|1|Establishing four schools
ElementalCouncil|BalancedAssemblies|Balanced Assemblies|Influence17 Recovery12 Trade-16 Milestone:Research16|A completed assembly lets the schools compare the effects of their studies.|assemblies|After an assembly is completed
ElementalCouncil|EarthApprentices|Earth Apprentices|Quarrying17 FarmBuilding12 Industry-17 Tools:Construction16|Earth students study stone foundations and the soil beneath growing plots.
ElementalCouncil|CurrentReaders|Current Readers|Sailing17 Food12 March-17 ShortMeals:Foraging16|Water students compare which shallows supply food through difficult seasons.
ElementalCouncil|CinderClasses|Cinder Classes|Industry18 Repairs12 Timber-17 Fuel:Materials16|Fire students learn how to keep their furnaces in working order.
ElementalCouncil|WindObservatories|Wind Observatories|Scouting17 Research12 Industry-16 Early:Sailing16|Air students record which winds carry vessels safely between ports.
ElementalCouncil|CommonElementsStore|Common Elements Store|Storage17 Materials12 Influence-17 LowReserves:Hauling16|The schools share supplies when no individual chamber can keep enough on hand.
ElementalCouncil|RotatingSchoolChairs|Rotating School Chairs|Training17 Influence12 Hauling-16 LowTrust:TaxDiscontent-16|Students take turns explaining the costs and benefits of each school.
KingdomOfBeasts|GuardianKeepers|Guardian Keepers|Training17 Foraging12 Trade-17|Keepers learn to recognise animals ready for a guardian bond.|pact|1|Training a keeper
KingdomOfBeasts|RecognisedBonds|Recognised Bonds|Recovery17 Scouting12 Research-17 Milestone:Influence16|A recognised guardian gives neighbouring families confidence in their keepers.|guardians|After a guardian is confirmed
KingdomOfBeasts|WildlifePaths|Wildlife Paths|March17 Scouting12 Timber-16 Early:Foraging15|Guides follow familiar tracks while leaving cover for the animals that use them.
KingdomOfBeasts|KeeperLodges|Keeper Lodges|Housebuilding17 Recovery12 Industry-16 Displaced:Happiness5|Keepers open spare rooms to households arriving from distant habitats.
KingdomOfBeasts|FeedingGrounds|Feeding Grounds|Food17 Harvest12 Growth-17 ShortMeals:Storage16|Farmers reserve suitable feed to keep guardian care separate from household meals.
KingdomOfBeasts|SignalRibbons|Signal Ribbons|Influence17 Training12 Research-17 Textiles:March16|Keepers use familiar colours to guide visitors around resting animals.
KingdomOfBeasts|PairedWatches|Paired Watches|TowerDamage17 Recovery12 Trade-17 Mobilised:Scouting16|Wardens work beside guardians during long watches at the settlement edge.
KingdomOfBeasts|BondHistories|Bond Histories|Research17 Happiness4 Storage-16 TeachingStaff:Training16|Tutors record what worked and what failed in earlier attempts at bonding.
FloatingCastleDominion|LevitationClerks|Levitation Clerks|CivicBuilding17 Hauling12 Research-17|The office checks each platform's planned load before assigning a crew.|lift|1|Establishing a levitation office
FloatingCastleDominion|SuccessfulFlights|Successful Flights|Scouting17 Training12 Industry-17 Milestone:Fortification16|A completed flight shows engineers which exposed sections need reinforcement.|flights|After a flight is completed
FloatingCastleDominion|SuspendedStores|Suspended Stores|Storage18 Hauling11 Materials-17 Tools:Repairs16|Crews keep essential stores beside the lifts serving the upper castle.
FloatingCastleDominion|SkyRamparts|Sky Ramparts|Fortification18 TowerDamage11 Trade-17 Steel:Construction16|Builders reinforce the walls facing the open sky.
FloatingCastleDominion|LiftWardens|Lift Wardens|Training17 March12 Trade-16 Mobilised:Hauling16|Wardens teach relief teams how to reach the castle's busiest landings.
FloatingCastleDominion|GroundQuarters|Ground Quarters|Housebuilding17 Growth12 Timber-16 Displaced:Recovery16|Residents maintain rooms below for families unable to join an ascent.
FloatingCastleDominion|AnchorMasons|Anchor Masons|Quarrying17 Repairs12 Research-16 LowReserves:Materials16|Masons salvage sound stone from anchor points taken out of service.
FloatingCastleDominion|CloudGardens|Cloud Gardens|Harvest17 Happiness4 Storage-17 ShortMeals:Food16|Castle households tend shallow growing beds above the walls.
ChronomancerAssembly|TimeSchoolFellows|Time School Fellows|Research17 Training12 Storage-16|Scholars agree which projects can benefit from a limited reserve of time.|clock|1|Opening a time school
ChronomancerAssembly|RecordedAdvances|Recorded Advances|Industry17 CivicBuilding12 Growth-17 Milestone:Research16|A completed advance gives scholars a measured result to compare with later projects.|advances|After time is advanced
ChronomancerAssembly|ClockcaseJoiners|Clockcase Joiners|Timber17 Repairs12 Trade-17 Tools:Industry16|Joiners prepare stable cases for the assembly's delicate instruments.
ChronomancerAssembly|DeferredDuties|Deferred Duties|Recovery17 Happiness5 Construction-17 LowTrust:TaxDiscontent-16|Residents can request rest before taking on an accelerated assignment.
ChronomancerAssembly|ProjectCalendars|Project Calendars|Training17 Construction12 Hauling-17 TeachingStaff:Influence16|Teachers compare a project's original timetable with its actual progress.
ChronomancerAssembly|SavedMoments|Saved Moments|Storage17 Research12 Industry-16 Surplus:Growth16|The school reserves its most promising work for periods of plenty.
ChronomancerAssembly|WorkshopSynchrony|Workshop Synchrony|Hauling17 Industry12 Influence-17 IndustrialStaff:Materials15|Crews arrange deliveries to match the stages of an accelerated project.
ChronomancerAssembly|TimekeeperDiaries|Timekeeper Diaries|Research17 March12 Food-17 Early:Training16|Travelling scholars compare how long similar projects take in different settlements.
""";
}
