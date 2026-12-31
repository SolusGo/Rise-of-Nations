namespace Sovereign.Core;

public sealed partial class NationCatalog
{
    private void RegisterSecretSignatures(Dictionary<Government,List<NationTrait>> additions)
    {
        Governments[Government.IlluminatedCouncil].PairBonus.Add(NationEffect.Scouting, 0.12f);
        Governments[Government.MaskedRepublic].PairBonus.Add(NationEffect.TaxDiscontent, -0.11f);
        Governments[Government.HiddenLibrary].PairBonus.Add(NationEffect.Research, 0.11f);
        Governments[Government.SilentBrotherhood].PairBonus.Add(NationEffect.Recovery, 0.11f);
        Governments[Government.OrderOfTheCompass].PairBonus.Add(NationEffect.Scouting, 0.12f);
        Governments[Government.VeiledCourt].PairBonus.Add(NationEffect.Influence, 0.11f);
        Governments[Government.PhilosophersCircle].PairBonus.Add(NationEffect.Research, 0.12f);
        Governments[Government.SecretAcademy].PairBonus.Add(NationEffect.Training, 0.12f);
        Governments[Government.AncientOrder].PairBonus.Add(NationEffect.Influence, 0.12f);
        Governments[Government.SocietyOfWitnesses].PairBonus.Add(NationEffect.TaxDiscontent, -0.11f);
        Governments[Government.KeeperOfSeals].PairBonus.Add(NationEffect.Storage, 0.12f);
        Governments[Government.CouncilOfMasks].PairBonus.Add(NationEffect.Happiness, 5f);
        Governments[Government.ForgottenBrotherhood].PairBonus.Add(NationEffect.Growth, 0.11f);
        Governments[Government.SocietyOfTheLastDoor].PairBonus.Add(NationEffect.Research, 0.12f);
        ReadSignatureGroup(additions,SecretSignatures);
    }

    private const string SecretSignatures = """
ShadowCabinet|CaucusRecorders|Caucus Recorders|Research16 Influence12 Trade-15|Clerks compare the proposals of rival institutions before the caucus meets.|caucus|1|Convening the caucus
ShadowCabinet|MotionArchives|Motion Archives|Storage17 Happiness5 Industry-15 Milestone:Research15|An approved motion lets scholars compare the final text with earlier drafts.|motions|After a motion is approved
ShadowCabinet|ShadowEstimates|Shadow Estimates|TaxDiscontent-14 Materials11 CivicBuilding-16 HighTax:Growth15|An independent estimate keeps the public informed about the cost of competing proposals.
ShadowCabinet|OppositionTutors|Opposition Tutors|Training15 CivicBuilding12 Industry-13 LowTrust:Influence16|Junior officials train to defend unpopular projects under questioning.
IlluminatedCouncil|ClueCollectors|Clue Collectors|Scouting17 Research11 Trade-16|Collectors visit old settlements to trace the origins of historical fragments.|clue|1|Seeking the first clue
IlluminatedCouncil|IlluminatedVolumes|Illuminated Volumes|Research15 CivicBuilding12 Hauling-15 Milestone:Influence16|Public readings celebrate the council's first successful reconstruction.|solved|After a mystery is solved
IlluminatedCouncil|RiddleChambers|Riddle Chambers|CivicBuilding17 Training11 Trade-14 Early:Research14|Meeting houses set aside rooms where novices practise reasoning with fragments.
IlluminatedCouncil|DisputedDates|Disputed Dates|Influence14 Research13 Happiness-4 TeachingStaff:Training15|Scholars use conflicting accounts to train a new generation of examiners.
IlluminatedCouncil|MarginIllustrators|Margin Illustrators|Industry16 Research12 Materials-15 Tools:CivicBuilding15|Illustrators use fine pigments to reproduce details missing from the written account.
IlluminatedCouncil|TorchlitSurveys|Torchlit Surveys|Scouting16 Roadworks13 Industry-16 Fuel:March14|Lantern crews follow old tracks and identify roads worth restoring.
IlluminatedCouncil|ReplicaCollections|Replica Collections|Storage16 Training13 Growth-16 IndustrialStaff:Influence16|Workshops keep models of recovered objects for travelling exhibitions.
IlluminatedCouncil|CouncilCorrespondents|Council Correspondents|March16 Influence11 Harvest-14 Late:Research15|Messengers carry transcripts between the council and distant collectors.
MaskedRepublic|PublicMaskMakers|Public Mask Makers|Industry17 Influence11 Materials-16|A dedicated workshop prepares the public face of the incoming office.|mask|1|Choosing a public mask
MaskedRepublic|SuccessorHandbooks|Successor Handbooks|Training18 Storage11 Trade-16 Milestone:TaxDiscontent-14|A settled transfer sets a precedent for explaining the next change of office.|successions|After a successor is confirmed
MaskedRepublic|AnonymousHearings|Anonymous Hearings|Happiness5 TaxDiscontent-12 Influence-15 LowTrust:Recovery15|Residents bring complaints to an office without regard to the name behind its mask.
MaskedRepublic|OfficeRegalia|Office Regalia|CivicBuilding16 Industry12 Hauling-14 Textiles:Influence15|Tailors furnish public chambers with colours particular to the office.
MaskedRepublic|CeremonialGuards|Ceremonial Guards|Infantry17 Recovery12 Trade-15 Veterans:Influence15|Veteran escorts keep the public ceremonies familiar through changes of leadership.
MaskedRepublic|HouseholdPetitions|Household Petitions|Housebuilding17 Growth10 Research-16 Displaced:TaxDiscontent-15|Building officers consider household needs before the identity of a sponsor.
MaskedRepublic|QuietHandover|Quiet Handover|Repairs16 Storage13 Scouting-16 CapitalLost:Influence15|Caretakers retain the ledgers and keep essential offices open between appointments.
MaskedRepublic|MaskExhibitions|Mask Exhibitions|Trade16 Happiness4 Training-14 Surplus:Industry15|Retired masks attract visitors and commissions for local artisans.
HiddenLibrary|ArchiveLocators|Archive Locators|Scouting17 Research12 Harvest-16|Readers compare local histories with the landmarks that still stand.|archive|1|Charting an archive
HiddenLibrary|HiddenFolios|Hidden Folios|Storage17 Training11 Hauling-15 Milestone:Research17|The first recovered archive gives scholars original accounts to compare.|finds|After a concealed archive is found
HiddenLibrary|RaisedShelving|Raised Shelving|CivicBuilding17 Storage10 Timber-16 Tools:Repairs15|Carpenters fit dry shelving above the floor of each reading room.
HiddenLibrary|TravellingCopyists|Travelling Copyists|March15 Training12 Industry-16 TeachingStaff:Research16|Teachers visit small settlements to copy fragile records before they are lost.
HiddenLibrary|LibraryCourtyards|Library Courtyards|CivicBuilding16 Happiness4 Food-13 LowTrust:Influence16|Residents bring family histories to compare with the public collection.
HiddenLibrary|DocumentRestorers|Document Restorers|Repairs17 Research11 Materials-16 Textiles:Storage17|Restorers make protective sleeves to preserve damaged manuscripts.
HiddenLibrary|SiteInterpreters|Site Interpreters|Scouting16 Influence12 Roadworks-16 Early:Training15|Local guides interpret ancient landmarks while roads are still sparse.
HiddenLibrary|IndexExchanges|Index Exchanges|Research16 Trade11 Growth-14 CommercialStaff:Influence15|Merchants circulate finding lists between settlements in return for access to copies.
SilentBrotherhood|OathConvenors|Oath Convenors|Influence17 March10 Trade-16|Ceremonial stewards arrange a common gathering day across distant settlements.|oath|1|Calling a gathering
SilentBrotherhood|CeremonialVows|Ceremonial Vows|TaxDiscontent-14 Recovery12 Training-15 Milestone:Influence15|The first completed ceremony gives local delegates a recognised agreement.|ceremonies|After a ceremony is completed
SilentBrotherhood|QuietWorkParties|Quiet Work Parties|Construction17 Hauling12 Scouting-15 IndustrialStaff:Repairs16|Craft teams agree on their division of labour before the work begins.
SilentBrotherhood|MutualRations|Mutual Rations|Food16 Storage12 Trade-17 ShortMeals:Foraging16|Households set aside part of the harvest for neighbours who miss a gathering.
SilentBrotherhood|VowKeepers|Vow Keepers|Training16 Infantry11 Growth-14 Mobilised:Recovery15|Veteran members train companies to support each other through long campaigns.
SilentBrotherhood|SharedToolsheds|Shared Toolsheds|Storage18 Repairs12 Industry-15 Tools:Housebuilding15|Members deposit tools in a common shed for families building a home.
SilentBrotherhood|SeasonalPromises|Seasonal Promises|Harvest17 Recovery11 Research-14 FullMeals:Happiness5|Harvest gatherings pair large farms with households short of labour.
SilentBrotherhood|SilentProcessions|Silent Processions|March16 Happiness4 Hauling-15 LowTrust:TaxDiscontent-15|Members walk together to renew promises after disagreements over contributions.
OrderOfTheCompass|BearingTables|Bearing Tables|Scouting16 Sailing12 Research-14|Navigators keep tables of bearings taken from known coastal landmarks.|compass|1|Setting a bearing
OrderOfTheCompass|LandmarkJournals|Landmark Journals|Research17 March11 Trade-16 Milestone:Influence15|A confirmed discovery earns the order an audience for its travel journals.|discoveries|After a geographic mystery is solved
OrderOfTheCompass|RidgeGuides|Ridge Guides|March16 Scouting12 Timber-14 Early:Roadworks15|Surveyors follow ridgelines to find passes between early settlements.
OrderOfTheCompass|ChartCabinets|Chart Cabinets|Storage17 Sailing12 Materials-14 Tools:Research15|Navigators store marked charts flat so that repeated measurements can be compared.
OrderOfTheCompass|CompassGraduations|Compass Graduations|Industry15 Scouting12 IronMining-14 Steel:Sailing16|Fine graduations on metal instruments improve confidence on long voyages.
OrderOfTheCompass|ExplorerRestHouses|Explorer Rest Houses|Recovery16 Housebuilding12 Trade-15 Displaced:Growth15|Old expedition huts shelter new arrivals between surveys.
OrderOfTheCompass|MilestoneCutters|Milestone Cutters|Quarrying17 Roadworks11 Food-14 IndustrialStaff:Hauling15|Crews carve permanent distance markers along newly surveyed roads.
OrderOfTheCompass|MapReaders|Map Readers|Training17 Sailing11 Harvest-15 TeachingStaff:Scouting16|Teachers introduce recruits to coastal charts before they set out inland.
VeiledCourt|BriefWriters|Brief Writers|Research16 Influence11 Industry-16|Advisers compare the court's private priorities with its public commitments.|brief|1|Preparing a secret brief
VeiledCourt|SignedUnderstandings|Signed Understandings|Trade17 TaxDiscontent-11 Training-15 Milestone:Influence14|An agreement gives court representatives a common position at the next meeting.|accords|After an accord is reached
VeiledCourt|PublicAudiences|Public Audiences|Influence17 Happiness4 Scouting-16 LowTrust:TaxDiscontent-15|Petitioners question the court about the cost of its diplomatic commitments.
VeiledCourt|PrivateStudyRooms|Private Study Rooms|CivicBuilding17 Research10 Hauling-15 TeachingStaff:Training15|Advisers train new delegates to weigh conflicting public and private demands.
VeiledCourt|EnvoyStables|Envoy Stables|March17 Recovery10 Food-16 CommercialStaff:Trade15|Court riders share fresh mounts with merchants carrying news from distant partners.
VeiledCourt|GuestChambers|Guest Chambers|Housebuilding16 Influence13 Industry-16 Textiles:Happiness5|Households furnish rooms to receive visitors when negotiations run late.
VeiledCourt|PublicAccountsHearings|Public Accounts Hearings|TaxDiscontent-14 Trade12 Research-16 HighTax:Influence14|Officials explain the expense of keeping promises made to other courts.
VeiledCourt|CompromiseCouncils|Compromise Councils|Recovery17 Training11 Damage-14 Mobilised:Happiness5|Delegates seek terms that will let exhausted families and companies recover.
PhilosophersCircle|EssayPatrons|Essay Patrons|Research17 CivicBuilding11 Trade-14|Patrons give writers a quiet room in which to develop a position.|essay|1|Commissioning a manuscript
PhilosophersCircle|OpenManuscriptReadings|Open Manuscript Readings|Happiness5 Training11 Industry-16 Milestone:Influence16|The first reading brings the circle's ideas to a wider audience.|readings|After a manuscript is read
PhilosophersCircle|OpposingSchools|Opposing Schools|Research17 Training12 Influence-16 TeachingStaff:CivicBuilding15|Teachers sustain competing schools by reserving space for rival arguments.
PhilosophersCircle|HouseholdEthics|Household Ethics|Growth15 Happiness5 Research-14 ShortMeals:Food15|Local study groups discuss the division of food between households.
PhilosophersCircle|TreatisesOnLabour|Treatises on Labour|Industry16 Materials12 March-14 IndustrialStaff:Hauling15|Writers observe workshop routines and publish improvements to the division of work.
PhilosophersCircle|TheCommonPurse|The Common Purse|TaxDiscontent-15 Influence11 Trade-14 LowTrust:Happiness4|Readers debate the purpose of public contributions after a loss of trust.
PhilosophersCircle|GardenDialogues|Garden Dialogues|FarmBuilding17 Recovery11 CivicBuilding-14 FullMeals:Research15|Growers invite members to discuss practical ideas outside the lecture hall.
PhilosophersCircle|LettersOnPeace|Letters on Peace|Recovery15 Influence13 Damage-15 Veterans:Training16|Veterans exchange letters about settling disputes and training young officers.
SecretAcademy|ApprenticeSponsors|Apprentice Sponsors|Training17 Growth11 Trade-15|Sponsors introduce new candidates to the academy and cover the cost of assessment.|recruit|1|Admitting an apprentice
SecretAcademy|GraduationPortfolios|Graduation Portfolios|Research16 Industry11 Materials-15 Milestone:Training16|Graduates leave examples of successful work for the next intake.|graduates|After an apprentice graduates
SecretAcademy|BlindMarking|Blind Marking|Training16 TaxDiscontent-12 Influence-14 LowTrust:Research15|Examiners read work without family names to keep assessment independent.
SecretAcademy|FieldExaminers|Field Examiners|Scouting16 March11 Industry-15 Early:Training15|Tutors accompany apprentices into unfamiliar country to assess navigation skills.
SecretAcademy|MasterworkTrials|Masterwork Trials|Industry17 Repairs10 Storage-15 Tools:Materials15|Candidates repair worn instruments as a practical test of craftsmanship.
SecretAcademy|ArchiveExercises|Archive Exercises|Storage16 Research12 Harvest-16 TeachingStaff:Influence15|Advanced pupils organise old papers into a collection usable by public officers.
SecretAcademy|TravellingFellowships|Travelling Fellowships|Sailing17 Research10 Growth-15 CommercialStaff:Trade14|Senior apprentices join merchant voyages to complete their studies.
SecretAcademy|PatientMentors|Patient Mentors|Recovery17 Happiness4 Industry-13 Displaced:Training15|Tutors help uprooted families find a suitable apprenticeship after resettlement.
AncientOrder|TraditionSeekers|Tradition Seekers|Research17 Scouting10 Trade-15|Members compare household memories with accounts kept in surviving institutions.|tradition|1|Tracing a lost tradition
AncientOrder|RenewalCharters|Renewal Charters|CivicBuilding17 Training10 Hauling-16 Milestone:Influence16|A revived tradition gives the order a recognised role in public life.|renewals|After a tradition is renewed
AncientOrder|AncestralCraftNotes|Ancestral Craft Notes|Industry16 Repairs12 Research-17 Tools:Materials16|Craftspeople test the methods recorded in old workshop manuals.
AncientOrder|EarlyLaws|Early Laws|TaxDiscontent-14 Influence12 Growth-16 Early:Happiness5|Elders teach the reasoning behind the first rules of settlement.
AncientOrder|AntiqueMasonry|Antique Masonry|Quarrying17 Repairs11 Trade-15 Steel:Fortification16|Builders restore earlier stonework with the help of modern tools.
AncientOrder|GenerationalTutors|Generational Tutors|Growth16 Training10 March-15 TeachingStaff:Research16|Senior teachers ask new pupils to re-examine traditions inherited from other Ages.
AncientOrder|HarvestCustoms|Harvest Customs|Harvest16 Food12 Industry-16 FullMeals:Recovery16|Families reinstate communal meals and rest days after the harvest.
AncientOrder|OldAssemblyGrounds|Old Assembly Grounds|CivicBuilding15 Recovery11 Trade-15 CapitalLost:Influence16|The order retains former gathering sites for use when the capital changes hands.
SocietyOfWitnesses|WitnessAppointments|Witness Appointments|Influence16 Training12 Trade-16|Local assemblies recommend residents familiar with the history of disputed claims.|witness|1|Appointing a witness
SocietyOfWitnesses|PublishedVerdicts|Published Verdicts|Storage16 Influence13 Research-15 Milestone:TaxDiscontent-14|A recorded verdict gives future claimants a precedent for settling disputes.|verdicts|After a verdict is reached
SocietyOfWitnesses|SeparateTestimonies|Separate Testimonies|Research17 Happiness5 Industry-15 LowTrust:Influence15|Witnesses give independent accounts before the society compares their stories.
SocietyOfWitnesses|SurvivingLandmarks|Surviving Landmarks|Repairs17 Scouting10 Quarrying-14 Early:Roadworks15|Local wardens maintain the features used to describe old boundaries.
SocietyOfWitnesses|WitnessLodgings|Witness Lodgings|Housebuilding17 Recovery10 Trade-13 Displaced:Growth14|Families provide rooms for residents who travel far to give evidence.
SocietyOfWitnesses|ComparativeLedgers|Comparative Ledgers|Storage18 Research10 Materials-14 TeachingStaff:Training16|Instructors teach new witnesses to check dates against several independent records.
SocietyOfWitnesses|VeteranStatements|Veteran Statements|Infantry15 Recovery12 Influence-14 Veterans:Happiness5|Former soldiers record their experiences for companies returning from service.
SocietyOfWitnesses|PublicRestitution|Public Restitution|Repairs16 TaxDiscontent-13 Industry-15 Arrears:Influence15|Residents work together to restore homes affected by disputed decisions.
KeeperOfSeals|SealFounders|Seal Founders|Industry17 Storage10 IronMining-14|Local metalworkers prepare the seal used to authenticate an archive.|seal|1|Establishing the archive
KeeperOfSeals|OpeningRegisters|Opening Registers|Research16 Training11 Trade-13 Milestone:Influence16|The first opening establishes a public record of access to sensitive materials.|openings|After an archive is opened
KeeperOfSeals|CustodianElections|Custodian Elections|Influence17 TaxDiscontent-11 March-15 HighTrust:Research15|Voters select trusted readers to decide which records may be consulted.
KeeperOfSeals|VaultMasonry|Vault Masonry|Fortification17 Quarrying11 Industry-16 Tools:Repairs15|Stoneworkers reinforce archive chambers and restore older vaults.
KeeperOfSeals|SealImpressions|Seal Impressions|Research17 Industry11 Materials-14 TeachingStaff:Training15|Pupils compare early impressions with modern copies to understand how records changed.
KeeperOfSeals|ArchiveGallery|Archive Gallery|CivicBuilding16 Happiness4 Storage-16 LowTrust:Influence15|Visitors observe the release of important records from a public gallery.
KeeperOfSeals|ArchiveCarriers|Archive Carriers|Hauling17 March11 Harvest-16 Displaced:Storage16|Carriers keep document cases ready for the relocation of a collection.
KeeperOfSeals|CustodialTerms|Custodial Terms|Training15 Growth11 Research-15 Late:TaxDiscontent-14|Retiring custodians prepare successors to explain restrictions on access.
CouncilOfMasks|OfficeCostumiers|Office Costumiers|Industry16 CivicBuilding12 Materials-16|Costumiers create a distinctive public appearance for each anonymous office.|office|1|Creating a masked office
CouncilOfMasks|IdentityRecords|Identity Records|Storage16 Research13 Trade-17 Milestone:Influence16|The first public disclosure gives residents a record of the official's service.|reveals|After an identity is revealed
CouncilOfMasks|RotatingStewardships|Rotating Stewardships|Training17 TaxDiscontent-10 Industry-15 LowTrust:Happiness5|Short terms give households more opportunities to take responsibility for public funds.
CouncilOfMasks|HandoverRehearsals|Handover Rehearsals|March16 Training13 Research-15 Mobilised:Recovery15|Company officers practise the transfer of commands before a scheduled rotation.
CouncilOfMasks|AnonymisedPetitions|Anonymised Petitions|Growth15 Happiness4 Influence-14 Displaced:Housebuilding16|Officials assess household applications without knowing the names of the applicants.
CouncilOfMasks|MaskFittings|Mask Fittings|Industry17 Training10 March-15 Textiles:Trade16|Young artisans learn to tailor garments for a public role shared by several people.
CouncilOfMasks|TermReviews|Term Reviews|Research15 Influence13 Storage-14 TeachingStaff:TaxDiscontent-14|Lecturers compare an office's public promises with its completed term.
CouncilOfMasks|RetiredBearers|Retired Bearers|Recovery16 CivicBuilding11 Trade-13 HighTrust:Training16|Former office holders return to advise the council after their identities are public.
ForgottenBrotherhood|ScatteredRegisters|Scattered Registers|Research17 Scouting11 Industry-16|Members look through old records for names missing from the register.|register|1|Reassembling the register
ForgottenBrotherhood|ReunionPledges|Reunion Pledges|Happiness5 Housebuilding12 Storage-15 Milestone:Growth15|A successful reunion encourages families to settle beside their former neighbours.|reunions|After a reunion is completed
ForgottenBrotherhood|ForwardingHouses|Forwarding Houses|Hauling16 March12 Food-14 CommercialStaff:Influence16|Merchants carry news of lost contacts between houses maintained by the brotherhood.
ForgottenBrotherhood|NamesInStone|Names in Stone|Quarrying16 CivicBuilding12 Trade-14 Tools:Research15|Carvers preserve names from fragile records on tablets in public places.
ForgottenBrotherhood|ReturnCompanions|Return Companions|Recovery17 March12 Industry-17 Displaced:Happiness5|Returning members travel beside neighbours who remember the old settlement.
ForgottenBrotherhood|BranchHistories|Branch Histories|Training16 Research13 Harvest-16 TeachingStaff:Influence15|Teachers use surviving accounts to explain how each branch became separated.
ForgottenBrotherhood|CommonWorkbenches|Common Workbenches|Repairs16 Industry13 Growth-14 LowReserves:Materials16|Craftspeople pool tools when a returning household has lost its workshop.
ForgottenBrotherhood|RestoredMeetingHouses|Restored Meeting Houses|CivicBuilding17 Repairs12 Scouting-14 CapitalLost:Recovery16|Members rebuild local halls to receive families separated from the capital.
SocietyOfTheLastDoor|ThresholdGuides|Threshold Guides|Scouting17 Influence10 Trade-14|Experienced guides accompany the first delegation to the door.|door|1|Approaching the door
SocietyOfTheLastDoor|FinalTestaments|Final Testaments|Storage18 Research11 Training-16 Milestone:Happiness5|A written resolution settles old arguments about the final choice.|endings|After a mystery reaches its conclusion
SocietyOfTheLastDoor|PathsUntaken|Paths Untaken|Research16 Scouting13 Influence-15 TeachingStaff:Training16|Readers preserve alternative interpretations so that pupils can challenge the accepted outcome.
SocietyOfTheLastDoor|DoorframeCarvers|Doorframe Carvers|Timber16 Industry12 Harvest-14 Tools:CivicBuilding16|Artisans reproduce the symbols of the door on the entrances to public buildings.
SocietyOfTheLastDoor|LastProvisions|Last Provisions|Storage17 Food12 Trade-17 ShortMeals:Foraging15|Travellers keep a final reserve for routes that prove longer than expected.
SocietyOfTheLastDoor|WitnessesAtTheThreshold|Witnesses at the Threshold|Recovery16 Influence12 Damage-14 LowTrust:TaxDiscontent-15|Representatives hear competing recommendations before a final choice is made.
SocietyOfTheLastDoor|RemoteInscriptions|Remote Inscriptions|March17 Scouting11 Industry-16 Early:Research15|Parties set out on foot to compare inscriptions from scattered settlements.
SocietyOfTheLastDoor|ClosingFeast|Closing Feast|Happiness5 Harvest10 Storage-16 Surplus:Growth15|Households agree to share surplus food when the national mystery is resolved.
""";
}
