namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterArtsSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.TravellingCircus].PairBonus.Add(NationEffect.March, 0.11f);
        Governments[Government.OperaHouse].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.ArtistCommune].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.DanceAcademy].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.AnimationCollective].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.PhotographySociety].PairBonus.Add(NationEffect.Scouting, 0.11f);
        ReadSignatureGroup(additions,ArtsSignatures);
    }

    private const string ArtsSignatures = """
FashionHouse|CollectionSketches|Collection Sketches|Research15 Industry11 Trade-14|Designers compare sketches before cutters commit a new length of cloth.|design,style2,style3|1|Designing a collection
FashionHouse|RegionalStyles|Regional Styles|Influence16 Trade12 Materials-16 Milestone:Happiness5|A style adopted locally gives residents a shared visual identity.|collections|After a style is adopted
FashionHouse|RemnantPatterns|Remnant Patterns|Materials17 Growth10 Storage-15 Textiles:Industry16|Makers adapt small remnants to everyday household garments.
FashionHouse|TravellingFittings|Travelling Fittings|March16 Research12 Industry-15 CommercialStaff:Trade16|Assistants visit local markets to measure demand and adjust sizing.
FilmStudio|ScriptWorkshops|Script Workshops|Research16 Influence12 Trade-16|Writers rehearse dialogue with performers before scheduling a scene.|script|1|Preparing a script
FilmStudio|ScreenCredits|Screen Credits|Happiness5 Storage13 Industry-14 Milestone:Influence16|A completed production gives its crew public recognition.|films|After a film is completed
FilmStudio|SetSalvage|Set Salvage|Materials16 Repairs11 Construction-15 Tools:Timber16|Builders dismantle scenery for reuse in the next production.
FilmStudio|LocationCoordinators|Location Coordinators|Scouting17 March10 Trade-16 Fuel:Hauling15|Coordinators check routes to each location before equipment travels.
MuseumTrust|CuratorialSurveys|Curatorial Surveys|Research17 Scouting11 Trade-15|Curators seek local records for each object proposed for display.|curate,case1,case2,case3|1|Curating an exhibition
MuseumTrust|OpeningExhibitions|Opening Exhibitions|Influence17 Happiness5 Materials-16 Milestone:Trade16|The first public exhibition brings new visitors to neighbouring stalls.|shows|After an exhibition is held
MuseumTrust|CustodyRecords|Custody Records|Storage16 TaxDiscontent-11 Research-15 LowTrust:Influence16|Residents can inspect the terms under which collections are held.
MuseumTrust|ProtectiveMounts|Protective Mounts|Repairs17 Materials10 Timber-14 Tools:CivicBuilding15|Workshop staff construct supports for fragile pieces in public halls.
MusicConservatory|TeachingStudios|Teaching Studios|Training16 Research13 Growth-15|Teachers reserve small rooms for individual tuition and practical assessment.|lesson|1|Teaching a performer
MusicConservatory|StudentRecitals|Student Recitals|Happiness5 Influence12 Industry-16 Milestone:Training15|A completed recital gives instructors a performance to review with new pupils.|recitals|After a recital is performed
MusicConservatory|InstrumentRepairs|Instrument Repairs|Repairs17 Materials11 Storage-14 Tools:Industry16|Craftspeople restore the school's working instruments between terms.
MusicConservatory|CommunityRehearsals|Community Rehearsals|Growth16 Happiness4 Research-15 TeachingStaff:Influence16|Tutors invite families to observe local students rehearsing together.
TheatreRepublic|PlayCommissions|Play Commissions|Influence16 Research11 Trade-15|The republic chooses new scripts through public readings.|commission|1|Commissioning a play
TheatreRepublic|OpeningReviews|Opening Reviews|Research15 Happiness5 Storage-14 Milestone:Trade16|Public reaction to the first staging informs later bookings.|plays|After a play is staged
TheatreRepublic|RepertoryCostumes|Repertory Costumes|Storage17 Industry11 Materials-15 Textiles:Repairs15|A shared wardrobe keeps costumes available across different productions.
TheatreRepublic|StageCarpenters|Stage Carpenters|Timber16 Construction12 Trade-14 Tools:CivicBuilding16|Theatre crews build reusable scenery for civic stages.
WritersRepublic|WritersSalons|Writers Salons|Research17 Happiness4 Industry-15|Working authors meet readers to compare drafts and new forms.|salon|1|Organising a literary salon
WritersRepublic|FirstEditions|First Editions|Influence16 Trade12 Materials-14 Milestone:Research17|The first book gives later writers a model to study or challenge.|books|After a book is published
WritersRepublic|ManuscriptCopies|Manuscript Copies|Storage17 Materials10 Trade-16 CapitalLost:Influence16|Authors keep copies with colleagues outside the central district.
WritersRepublic|PublicReadingTours|Public Reading Tours|March16 Growth10 Research-14 TeachingStaff:Happiness5|Tutors share new work with households far from the publishing centre.
TravellingCircus|TourPermits|Tour Permits|March16 Trade12 Influence-15|Managers agree on dates and access with each host settlement.|tour|1|Arranging a touring permit
TravellingCircus|ReturningAttractions|Returning Attractions|Happiness5 Influence13 Storage-14 Milestone:Trade16|A completed stop makes it easier to attract sponsors for the next visit.|stops|After a tour stop is completed
TravellingCircus|TentMenders|Tent Menders|Repairs17 Hauling11 Timber-15 Textiles:Recovery16|The travelling crew repairs shelters before leaving for a new district.
TravellingCircus|WagonTeams|Wagon Teams|Hauling17 Materials10 Growth-15 Tools:March16|Mechanics prepare reusable transport frames for bulky equipment.
TravellingCircus|GuestArtists|Guest Artists|Influence15 Training12 Trade-14 HighTrust:Happiness5|Local residents join part of a visiting programme under experienced guidance.
TravellingCircus|SeasonalCamps|Seasonal Camps|Recovery17 Food10 Industry-15 Displaced:Housebuilding15|Portable quarters shelter performers and households in need between engagements.
TravellingCircus|RoadsidePosters|Roadside Posters|Trade16 Scouting12 Storage-14 CommercialStaff:Influence15|Advance parties display schedules at the next market.
TravellingCircus|SafetyRehearsals|Safety Rehearsals|Recovery16 Training12 Research-15 Veterans:Repairs14|Senior crew members review equipment and safe movement before public performances.
OperaHouse|ProductionScores|Production Scores|Research16 Training13 Materials-15|Conductors prepare working copies for each specialist group.|score|1|Preparing an opera
OperaHouse|OpeningProductions|Opening Productions|Influence17 Trade11 Growth-15 Milestone:Happiness6|The first complete production gives the ensemble a public audience.|operas|After an opera is completed
OperaHouse|SceneCrews|Scene Crews|Hauling16 Construction12 Industry-15 Tools:Repairs15|Trained crews move heavy scenery between acts and maintain its supports.
OperaHouse|CostumeRooms|Costume Rooms|Storage17 Repairs11 Trade-14 Textiles:Industry15|Dressers preserve fittings for later performances.
OperaHouse|UnderstudyLessons|Understudy Lessons|Training16 Recovery12 Influence-14 TeachingStaff:Research15|Teachers prepare replacements so lead performers can rest.
OperaHouse|OrchestraSeating|Orchestra Seating|CivicBuilding16 Materials11 Timber-15 Steel:Construction14|Builders adapt shared halls for larger groups of performers.
OperaHouse|GuestMatinees|Guest Matinees|Growth15 Happiness5 Storage-15 Displaced:Influence14|Host families welcome newcomers at daytime performances.
OperaHouse|PatronSubscriptions|Patron Subscriptions|Trade17 Influence10 Research-14 Surplus:CivicBuilding16|Patrons finance improvements to the hall in exchange for advance reservations.
ArtistCommune|SharedStudios|Shared Studios|CivicBuilding17 Industry10 Trade-15|Members prepare communal workrooms for makers without private space.|studio,space|1|Opening a studio
ArtistCommune|CollectiveExhibits|Collective Exhibits|Influence16 Growth12 Materials-15 Milestone:Happiness5|Residents celebrate the first completed work at an open studio.|works|After an artwork is completed
ArtistCommune|PigmentWorkshops|Pigment Workshops|Quarrying16 Research11 Timber-14 Tools:Materials15|Makers compare the colours of local stone before preparing materials.
ArtistCommune|NeighbourhoodMentors|Neighbourhood Mentors|Training16 Happiness4 Industry-15 TeachingStaff:Research15|Senior artists offer instruction to new members of the commune.
ArtistCommune|CommonSupplies|Common Supplies|Storage16 Materials13 Trade-15 LowReserves:Industry16|Shared reserves keep makers supplied when public funding is scarce.
ArtistCommune|VisitingExchanges|Visiting Exchanges|March16 Influence11 Growth-15 CommercialStaff:Trade15|Travelling artists exchange working methods at local markets.
ArtistCommune|MovableStudios|Movable Studios|Hauling16 Recovery11 Storage-14 Displaced:CivicBuilding15|Portable screens and benches turn unused halls into temporary workrooms.
ArtistCommune|PublicCritiques|Public Critiques|Research15 Influence13 Happiness-5 LowTrust:TaxDiscontent-14|Residents can question how public resources were used on emerging work.
DanceAcademy|EnsembleRehearsals|Ensemble Rehearsals|Training17 March10 Growth-14|Groups practise coordinated movement before appearing together.|rehearse,form2,form3|1|Organising dance rehearsals
DanceAcademy|RegionalDances|Regional Dances|Influence16 Happiness5 Research-15 Milestone:Trade15|A successful regional programme introduces visiting audiences to local traditions.|dances|After a regional dance performance
DanceAcademy|StudioFloors|Studio Floors|Timber17 Repairs12 Materials-15 Tools:CivicBuilding15|Joiners maintain even surfaces in shared practice rooms.
DanceAcademy|PartnerCoaching|Partner Coaching|Recovery16 Training11 Influence-14 TeachingStaff:Happiness5|Tutors help partners adapt demanding movements to each other's pace.
DanceAcademy|CeremonialDress|Ceremonial Dress|Industry16 Influence12 Trade-15 Textiles:Materials14|Makers adjust shared garments for performers in successive groups.
DanceAcademy|FestivalTravel|Festival Travel|March16 Hauling12 Food-14 CommercialStaff:Growth15|Organisers take wardrobe and equipment to visiting districts.
DanceAcademy|RestedEnsembles|Rested Ensembles|Recovery18 Growth10 Industry-14 FullMeals:Training15|Companies schedule meals and rest between intensive rehearsals.
DanceAcademy|OpenDanceHalls|Open Dance Halls|CivicBuilding15 Happiness6 Trade-15 Displaced:Influence14|New arrivals learn local traditions through community evenings.
AnimationCollective|StoryboardRooms|Storyboard Rooms|Research17 Training10 Materials-15|Artists plan the sequence of a short production on shared boards.|board|1|Preparing a storyboard
AnimationCollective|ScreeningCopies|Screening Copies|Storage16 Influence11 Industry-15 Milestone:Trade16|A completed short can travel to visiting venues in the next programme.|shorts|After an animated short is completed
AnimationCollective|BackgroundCrews|Background Crews|Industry16 Materials12 Research-15 Tools:Construction14|Specialist crews prepare reusable scenery and miniature sets.
AnimationCollective|DrawingExchanges|Drawing Exchanges|Hauling15 Training13 Trade-14 TeachingStaff:Research15|Tutors circulate drawings between separate groups for comparison.
AnimationCollective|TimingReviews|Timing Reviews|Research16 Recovery12 Industry-16 Late:Training16|Teams pause production to review movement and pacing together.
AnimationCollective|ColourLibraries|Colour Libraries|Storage17 Materials11 Growth-14 Textiles:Influence15|The collective keeps fabric swatches alongside approved colours.
AnimationCollective|SharedEquipmentPools|Shared Equipment Pools|Repairs17 Industry11 Trade-15 LowReserves:Materials16|Makers lend working tools to groups unable to replace damaged equipment.
AnimationCollective|CommunityScreenings|Community Screenings|Happiness6 Trade10 Research-15 HighTrust:Growth15|Local families gather to see finished work and offer suggestions.
PhotographySociety|AlbumEditors|Album Editors|Research16 Storage12 Materials-14|Editors arrange field records by date and place before opening an album.|album|1|Starting a photographic album
PhotographySociety|MilestonePlates|Milestone Plates|Influence18 Research10 Trade-14 Milestone:Happiness5|A documented public achievement gives residents a shared visual record.|plates|After a milestone is documented
PhotographySociety|PortableCameras|Portable Cameras|Scouting17 March11 Storage-14 Tools:Research16|Portable instruments let fieldworkers reach events outside the capital.
PhotographySociety|StudioBackdrops|Studio Backdrops|Industry16 Timber11 Growth-15 Textiles:Influence15|Local makers construct reusable settings for public portraits.
PhotographySociety|ArchiveCustodians|Archive Custodians|Storage18 Recovery10 Trade-14 CapitalLost:Research16|Duplicate albums preserve a record of institutions after a lost capital.
PhotographySociety|DistrictCorrespondents|District Correspondents|March16 Influence12 Trade-16 Displaced:Growth15|Local observers record the histories of recently settled families.
PhotographySociety|PublicDarkrooms|Public Darkrooms|CivicBuilding16 Training11 Materials-15 TeachingStaff:Industry15|Experienced makers share equipment and teach new members.
PhotographySociety|TravellingAlbums|Travelling Albums|Hauling16 Happiness5 Storage-15 CommercialStaff:Trade15|Portable albums travel between settlements with local merchants.
""";
}
