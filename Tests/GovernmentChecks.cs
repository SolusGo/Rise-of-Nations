using Sovereign.Core;

internal static class GovernmentChecks
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static void Run(Balance rules)
    {
        var catalog = rules.Nations;
        var seedProfile = catalog.Defaults[0] with { Traits = [] };
        Check(catalog.Governments.Count == 765 && catalog.Traits.Count == 6328, "Incomplete government roster.");
        Check(catalog.Governments.Values.Select(g => g.CatalogueNumber).Order().SequenceEqual(Enumerable.Range(1,765))
            && catalog.Governments.Values.Select(g => g.Category).Distinct().Count() == 35 &&
            catalog.Governments.Values.All(g => g.Complexity is >=1 and <=5 && g.LeaderTitle.Length > 0 && g.Mechanic.Length > 0),
            "Missing or duplicate catalogue numbers, groups, leadership or briefs.");
        Check((int)Government.ImperialBureaucracy == 35 && (int)NationTrait.ImperialWorks == 79 &&
            (int)Government.AdventurersGuild == 143 && (int)NationTrait.PotionPouches == 583 &&
            (int)Government.AbsoluteMonarchy == 144 && (int)NationTrait.Industrious == 584 && (int)NationTrait.OneMoreTurn == 783 &&
            (int)NationTrait.ConfidenceReserve == 1263 && (int)NationTrait.DocketClerks == 1264 && (int)NationTrait.ClosedRetreat == 1335 &&
            (int)NationTrait.FoundingShares == 1336 && (int)NationTrait.FormerPalaceClinics == 1455 &&
            (int)NationTrait.ShopFloorArbitration == 1456 && (int)NationTrait.VoluntarySubscriptions == 1607 &&
            (int)NationTrait.FeastMediators == 1608 && (int)NationTrait.PublicForgiveness == 1751 &&
            (int)NationTrait.ScutageRolls == 1752 && (int)NationTrait.RestoredLocalCharters == 1863 &&
            (int)NationTrait.MandateReaders == 1864 && (int)NationTrait.SummitKitchens == 1943 &&
            (int)NationTrait.PatronsFoundationGuild == 1944 && (int)NationTrait.JointCustodianship == 2063 &&
            (int)NationTrait.RangeTutors == 2064 && (int)NationTrait.BorderSettlerCompanies == 2127 &&
            (int)NationTrait.CompanyTrials == 2128 && (int)NationTrait.ContinuityCouncil == 2223 &&
            (int)NationTrait.MasterplanStudio == 2224 && (int)NationTrait.ConsumerServiceSchools == 2299 &&
            (int)NationTrait.CollectionDesigners == 2300 && (int)NationTrait.TeamEquipmentExchanges == 2395 &&
            (int)NationTrait.SignatureAtelier == 2396 && (int)NationTrait.ConsolidatedPropertyRegister == 2483 &&
            (int)NationTrait.LoanAppraisers == 2484 && (int)NationTrait.SettlementMargins == 2595 &&
            (int)NationTrait.VisitingFellows == 2596 && (int)NationTrait.PublicConjectures == 2671 &&
            (int)NationTrait.ReliabilityRigs == 2672 && (int)NationTrait.EvidenceHearings == 2767 &&
            (int)NationTrait.AnonymousPapers == 2768 && (int)NationTrait.RetirementWorkshops == 2879 &&
            (int)NationTrait.ClinicalTutors == 2880 && (int)NationTrait.NegotiatedOvertime == 2955 &&
            (int)NationTrait.FieldAgreements == 2956 && (int)NationTrait.LeftoverParcels == 3107 &&
            (int)NationTrait.ConcessionSurveys == 3108 && (int)NationTrait.SalvageAuctions == 3159 &&
            (int)NationTrait.ToolDemandSurveys == 3160 && (int)NationTrait.PublicProgressDays == 3239 &&
            (int)NationTrait.RouteConcessions == 3240 && (int)NationTrait.PublicPassageCharters == 3307 &&
            (int)NationTrait.RouteClassifications == 3308 && (int)NationTrait.ArrivalHalls == 3387 &&
            (int)NationTrait.PitchingCharts == 3388 && (int)NationTrait.SaddleTrials == 3427 &&
            (int)NationTrait.ForwardDrills == 3428 && (int)NationTrait.UmpireSchools == 3491 &&
            (int)NationTrait.RoutineDesign == 3492 && (int)NationTrait.WelcomeParades == 3571 &&
            (int)NationTrait.DesignBriefs == 3572 && (int)NationTrait.BacklistEditions == 3639 &&
            (int)NationTrait.IndieTeams == 3640 && (int)NationTrait.LocalLeaderboards == 3719 &&
            (int)NationTrait.CollectionSketches == 3720 && (int)NationTrait.TravellingAlbums == 3791 &&
            (int)NationTrait.DistrictStandards == 3792 && (int)NationTrait.LocalPatronageReturns == 3895 &&
            (int)NationTrait.NewsroomDesks == 3896 && (int)NationTrait.FamilyHistories == 4007 &&
            (int)NationTrait.OvenSchedules == 4008 && (int)NationTrait.RotatingDrivers == 4071 &&
            (int)NationTrait.KitchenStewards == 4072 && (int)NationTrait.EmergencyCancellations == 4167 &&
            (int)NationTrait.CampCharters == 4168 && (int)NationTrait.VenueRepairs == 4223 &&
            (int)NationTrait.ExpeditionCharters == 4224 && (int)NationTrait.ReserveWageFund == 4303 &&
            (int)NationTrait.CaucusRecorders == 4304 && (int)NationTrait.ClosingFeast == 4419 &&
            (int)NationTrait.InsulatedStudyTents == 4420 && (int)NationTrait.TravellingHistorians == 4515 &&
            (int)NationTrait.HullDraughtsmen == 4516 && (int)NationTrait.CommonLandingDays == 4623 &&
            (int)NationTrait.ForestPlans == 4624 && (int)NationTrait.PublicCareReviews == 4739 &&
            (int)NationTrait.RecognitionPetitioners == 4740 && (int)NationTrait.SchoolExchanges == 4851 &&
            (int)NationTrait.LivingStandardsOffice == 4852 && (int)NationTrait.FriendshipMeals == 4971 &&
            (int)NationTrait.DepartmentHeads == 4972 && (int)NationTrait.ContingencyTeams == 5091 &&
            (int)NationTrait.QuestNotices == 5092 && (int)NationTrait.UnboundArtisans == 5175 &&
            (int)NationTrait.VowReaders == 5176 && (int)NationTrait.TimekeeperDiaries == 5295 &&
            (int)NationTrait.AugmentationAdvisers == 5296 && (int)NationTrait.LongServiceLeave == 5407 &&
            (int)NationTrait.FrontierCommissions == 5408 && (int)NationTrait.IndependentAssessments == 5527 &&
            (int)NationTrait.OpeningChapters == 5528 && (int)NationTrait.FoundersQuestions == 5559 &&
            (int)NationTrait.SpeedRecorders == 5560 && (int)NationTrait.ClimbingExhibitions == 5663 &&
            (int)NationTrait.CompetitionCalendars == 5664 && (int)NationTrait.RememberedBeginnings == 5775 &&
            (int)NationTrait.TopicalNotebooks == 5776 && (int)NationTrait.ExchangeNotices == 5935 &&
            (int)NationTrait.ColonyClassrooms == 5936 && (int)NationTrait.MakerNotebooks == 6095 &&
            (int)NationTrait.YesterdayRegisters == 6096 && (int)NationTrait.BallotRepairs == 6207 &&
            (int)NationTrait.FormAClerks == 6208 && (int)NationTrait.PerfectlyOrdinaryHolidays == 6327,
            "Legacy enum IDs were renumbered.");
        ExerciseTraditions(rules);
        ExerciseDiscounts(catalog);
        ExerciseExamSignatures(rules);
        ExerciseInstitutionMilestones(rules);
        Check(catalog.Governments.Values.Select(g => g.Name).Distinct().Count() == 765 &&
            catalog.Traits.Values.Select(t => t.Name).Distinct().Count() == catalog.Traits.Count, "Duplicate display names.");
        Check(catalog.Traits.Values.Select(t => t.Description).Distinct().Count() == catalog.Traits.Count,
            "Each trait should have its own description.");
        var combinations = new List<NationProfile>();
        var mechanics = new HashSet<string>();
        int tested = 0, pairs = 0;
        foreach (var (government, rule) in catalog.Governments)
        {
            var bare = (seedProfile with { Name = rule.Name[..Math.Min(rule.Name.Length,NationProfile.NameLimit)], Government = government }).Clean(catalog);
            var signatures = rule.Traits.Where(t => catalog.Traits[t].ExclusiveTo == government).ToArray();
            Check(signatures.SequenceEqual(rule.SignatureTraits) && rule.Traits.Length >= signatures.Length + 2 &&
                (government > Government.AdventurersGuild || signatures.Length >= 4),
                $"{government} lost its original signatures or shared choices.");
            combinations.Add(bare with { Traits = signatures.Length >= 2 ? signatures.TakeLast(2).ToArray() : rule.Traits[..2] });
            foreach (var trait in signatures)
            {
                var entry = catalog.Traits[trait];
                bool Benefit(KeyValuePair<NationEffect, float> e) =>
                    e.Key is NationEffect.Upkeep or NationEffect.TaxDiscontent ? e.Value < 0 : e.Value > 0;
                Check(entry.Effects.Count >= 3 && entry.Effects.Count(Benefit) >= 2 && entry.Effects.Any(e => !Benefit(e)) &&
                    !string.IsNullOrWhiteSpace(entry.Description), $"{trait} needs a documented trade-off.");
                Check(mechanics.Add(string.Join('/', entry.Effects.OrderBy(e => e.Key))), $"{trait} duplicates another signature.");
                var other = bare with { Government = government == Government.Charter ? Government.Monarchy : Government.Charter,
                    Traits = [trait] };
                bool refused = false;
                try { other.Clean(catalog); }
                catch (InvalidDataException) { refused = true; }
                Check(refused, $"Unrelated government accepted {trait}.");
            }

            for (int a = 0; a < rule.Traits.Length; a++)
            for (int b = a + 1; b < rule.Traits.Length; b++)
            {
                var profile = (bare with { Traits = [rule.Traits[a], rule.Traits[b]] }).Clean(catalog);
                var policy = new NationPolicy(catalog, profile);
                bool paired = profile.Traits.All(signatures.Contains);
                Check(policy.SignaturePair == paired, $"Wrong signature state for {government}.");
                foreach (var effect in Enum.GetValues<NationEffect>())
                {
                    float expected = rule.Effects.GetValueOrDefault(effect) +
                        profile.Traits.Sum(t => catalog.Traits[t].Effects.GetValueOrDefault(effect)) +
                        (paired ? rule.PairBonus.GetValueOrDefault(effect) : 0) +
                        policy.ActiveSynergies.Where(s => s.Effect == effect).Sum(s => s.Amount);
                    Check(MathF.Abs(expected - policy.Adjustment(effect)) < .0001f, $"Incorrect {effect} for {government}.");
                    if (effect != NationEffect.Happiness)
                        Check(expected is >= -.7f and <= 1, $"{government} hits the factor clamp for {effect}.");
                }
                tested++;
                if (paired) pairs++;
            }
        }
        Check(pairs == 21420 && mechanics.Count == 6120 &&
            pairs == catalog.Governments.Values.Sum(g => g.SignatureTraits.Length * (g.SignatureTraits.Length-1)/2) &&
            mechanics.Count == catalog.Traits.Values.Count(t => t.ExclusiveTo != null),
            "Every signature and signature pair must be tested.");
        var seen = new HashSet<Government>();
        for (int seed = 0; seed < catalog.Governments.Count; seed++)
        {
            var entries = catalog.CampaignProfiles(20, seed, foundings: false);
            var repeat = catalog.CampaignProfiles(20, seed, foundings: false);
            Check(entries.Select(n => n.Government).Distinct().Count() == entries.Length,
                "Generated governments should differ across the roster.");
            for (int i = 0; i < entries.Length; i++)
            {
                var n = entries[i].Clean(catalog);
                seen.Add(n.Government);
                Check(n.Traits.Length == NationProfile.TraitLimit &&
                    (catalog.Governments[n.Government].SignatureTraits.Length == 0 ||
                    n.Traits.Any(t => catalog.Traits[t].ExclusiveTo == n.Government)) &&
                    n.Government == repeat[i].Government && n.Traits.SequenceEqual(repeat[i].Traits),
                    "A generated nation must have a repeatable signature.");
            }
        }
        Check(seen.Count == catalog.Governments.Count, "Generated roster skipped governments.");
        var inherited = (seedProfile with { Government = Government.Commonwealth, Traits = [NationTrait.RoyalEstates] }).Restore(catalog);
        Check(inherited.Clean(catalog).Traits.Single() == NationTrait.RoyalEstates, "Legacy political transfer lost its inherited trait.");
        var legacy = Simulation.New(rules, 42, [inherited, catalog.Defaults[1], catalog.Defaults[2]]);
        Check(Simulation.Load(rules, legacy.Save()).Save() == legacy.Save(), "Legacy transferred traits failed reload.");
        ExerciseSpecialties(catalog);
        ExerciseLeadership(rules);
        ExerciseConstruction(rules);
        foreach (var group in combinations.Chunk(WorldSettings.Standard.Nations))
            Succession(rules, group);
        Console.WriteLine($"Verified {combinations.Count} governments, {mechanics.Count} unique signatures, {tested} combinations, " +
            $"{pairs} signature pairs, seeded generation, legacy profiles and saved succession.");
    }

    private static void ExerciseDiscounts(NationCatalog catalog)
    {
        void CheckRates(NationTrait id,int price,int discount,params string[] decisions)
        {
            var owner = catalog.Traits[id].ExclusiveTo!.Value;
            var native = new NationProfile { Government=owner,Traits=[id] }.Clean(catalog);
            var policy = new NationPolicy(catalog,native);
            var other = new NationPolicy(catalog,(native with { Government=Government.Charter,UnrestrictedTraits=true }).Clean(catalog));
            foreach(string decision in decisions)
            {
                Check(policy.ActionGold(decision,price)==price-discount &&
                    policy.ActionGold(decision,0)==0 && policy.ActionGold(decision,1)==1 &&
                    other.ActionGold(decision,price)==price,$"Wrong decision discount for {id}/{decision}.");
            }
            Check(policy.ActionGold("unrelated-42",price)==price,$"{id} discounted an unrelated action.");
        }
        CheckRates(NationTrait.FoundingShares,6,1,"concession","concession7","concession1000");
        CheckRates(NationTrait.MandateReaders,3,1,"interpret","shelter","restraint");
        CheckRates(NationTrait.PublicDisputationsHall,3,1,"debate","care");
        CheckRates(NationTrait.PatronageLedger,4,1,"endow","shrine-1","shrine-2");
        CheckRates(NationTrait.PublicForecasts,3,1,"proclaim","claim2","claim3");
        CheckRates(NationTrait.ProjectDraughtsmen,6,2,"design");
        CheckRates(NationTrait.ProjectDraughtsmen,9,2,"counterweight");
        CheckRates(NationTrait.ProcurementContracts,4,1,"contract","steel");
        CheckRates(NationTrait.TheatrePlans,3,1,"plan","scarcity");
        CheckRates(NationTrait.ChassisPrototypes,6,2,"chassis");
        CheckRates(NationTrait.ChassisPrototypes,8,2,"chassis2");
        CheckRates(NationTrait.ChassisPrototypes,10,2,"chassis3");
        CheckRates(NationTrait.SeasonalPatternCutters,4,1,"pattern","season1","season2","season3","season4");
        CheckRates(NationTrait.FamilyExpeditionBonds,5,1,"voyage","rival");
        CheckRates(NationTrait.ModuleMaintainers,4,1,"module","module2","module4");
        CheckRates(NationTrait.ForeignBranchOffices,6,2,"office","office-0","office-13");
        CheckRates(NationTrait.RoadmapReview,5,1,"roadmap","roadmap2","roadmap3");
        CheckRates(NationTrait.ShopRefitCrews,5,1,"fitout","counter-19");
        CheckRates(NationTrait.FurnitureCatalogue,4,1,"catalogue");
        CheckRates(NationTrait.FurnitureCatalogue,3,1,"frame2","frame3");
        CheckRates(NationTrait.CollectionDesigners,3,1,"collection","puzzle");
        CheckRates(NationTrait.PublicWorksTenders,3,1,"tender","works");
        CheckRates(NationTrait.DemonstrationModels,4,1,"prototype","drill");
        CheckRates(NationTrait.PracticalAppointments,3,1,"appointment","appoint-1","appoint-2");
        CheckRates(NationTrait.GrainEnvoys,4,1,"embassy","negotiation2","negotiation14");
        CheckRates(NationTrait.ApiaryGrants,4,1,"hives","hive15","hive193");
        CheckRates(NationTrait.AllianceOffices,4,1,"alliance","partner1","partner14");
        CheckRates(NationTrait.DesignBriefs,4,1,"puzzle");
        CheckRates(NationTrait.DesignBriefs,6,1,"campaign");
        CheckRates(NationTrait.OfficialTimekeepers,3,1,"clock");
        CheckRates(NationTrait.OfficialTimekeepers,4,1,"relay");
        CheckRates(NationTrait.DesignBench,4,1,"chip");
        CheckRates(NationTrait.DesignBench,9,1,"performance");
        CheckRates(NationTrait.CollectionSketches,3,1,"design","style2","style3");
        CheckRates(NationTrait.CuratorialSurveys,4,1,"curate","case1","case2","case3");
        CheckRates(NationTrait.SharedStudios,3,1,"studio","space17");
        CheckRates(NationTrait.EnsembleRehearsals,3,1,"rehearse","form2","form3");
        CheckRates(NationTrait.TeaService,3,1,"tea","blend2","blend3");
        var publisher=new NationPolicy(catalog,new NationProfile
            { Government=Government.GamePublisher,Traits=[NationTrait.OpenCalls] }.Clean(catalog));
        Check(publisher.ActionGold("call",3)==2 && publisher.ActionGold("share",4)==4 &&
            publisher.ActionGold("buy",6)==6 && publisher.ActionGold("publish",5)==5,
            "A publishing rebate changed a creator's payment.");
        void CheckFunding(NationTrait id,string action,string milestone)
        {
            var trait=catalog.Traits[id];
            var owner=trait.ExclusiveTo!.Value;
            var policy=new NationPolicy(catalog,new NationProfile{Government=owner,Traits=[id]}.Clean(catalog));
            var nation=new Nation{Seat=new(){Number=catalog.Governments[owner].CatalogueNumber}};
            var condition=trait.Conditional!;
            Check(policy.ActionGold(action,6)==6 && !condition.Active(nation),$"{id} reduced a deposit or awarded an unearned bonus.");
            nation.Seat.Accounts[milestone]=1;
            Check(condition.Active(nation),$"{id} ignored a completed institutional milestone.");
            nation.Seat.Number=1;
            Check(!condition.Active(nation),$"{id} activated on a different government's ledger.");
        }
        CheckFunding(NationTrait.ClaimReserves,"capitalise","settled");
        CheckFunding(NationTrait.LaunchFinance,"finance","launches");
        var edicts=new NationPolicy(catalog,new NationProfile{Government=Government.AbsoluteMonarchy,
            Traits=[NationTrait.RoyalCommandLabour]}.Clean(catalog));
        Check(edicts.ActionGold("edict1",3)==2 && edicts.ActionGold("edict2",3)==3,
            "Numbered decisions were treated as equivalent targets.");
    }

    private static void ExerciseExamSignatures(Balance rules)
    {
        var game = WithGovernment(rules,Government.Meritocracy,NationTrait.AnonymousPapers,NationTrait.AppointmentsList);
        var n = game.State.Nations[0];
        n.SetTreasury(200);
        var role = Portfolio.GovernmentAffairs;
        float initial = game.Policy(0).Adjustment(NationEffect.Roadworks);
        void Decide(string action,int price)
        {
            double before = n.Treasury;
            var quote = game.SeatOptions(0).Choices.Single(c=>c.Id==action);
            Check(quote.Gold==price && game.DecideSeat(0,action)==null && n.Treasury==before-price,
                $"Examination fee or decision failed for {action}.");
            game.State.Tick += (long)(rules.SecondsPerDay*rules.TickRate);
        }
        Decide("papers",3);
        Decide("tuition",3);
        Decide("sit-"+(int)role,0);
        if (n.Seat.Read("tied")!=0) Decide("appeal",1);
        int finalist = n.Seat.Read("candidate0");
        Check(finalist>0 && game.ExamMark(n,role,finalist)>=50 && n.Seat.Read("papers")==2 &&
            n.Seat.Read("appointments")==0 && game.Policy(0).Adjustment(NationEffect.Roadworks)==initial,
            "A civil service examination granted an appointment bonus before a commission.");
        Decide("appoint-"+finalist,0);
        var copy = Simulation.Load(rules,game.Save());
        Check(n.Seat.Read("appointments")==1 && copy.State.Nations[0].Ministry.Cabinet[role].Citizen==finalist &&
            Math.Abs(game.Policy(0).Adjustment(NationEffect.Roadworks)-initial-.14f)<.0001f &&
            copy.Policy(0).Adjustment(NationEffect.Roadworks)==game.Policy(0).Adjustment(NationEffect.Roadworks),
            "A qualified civil service appointment did not retain its signature bonus.");
    }

    private static void ExerciseInstitutionMilestones(Balance rules)
    {
        // The action ID, published base fee and account key are independent of the trait catalogue.
        (Government Owner,string Decision,int Price,int Discount,string Counter)[] cases =
        [
            (Government.BankingHouse,"appraise",3,1,"repaid"),
            (Government.AuctionExchange,"catalogue",3,1,"auctions"),
            (Government.CentralBank,"audit",4,1,"stable"),
            (Government.InvestmentFund,"rebalance",3,1,"yields"),
            (Government.CooperativeBank,"ballot",3,1,"ratified"),
            (Government.InsuranceMutual,"survey",3,1,"claims"),
            (Government.MerchantBank,"underwrite",4,1,"voyages"),
            (Government.DevelopmentBank,"inspect",3,1,"works"),
            (Government.StockExchange,"disclose",3,1,"trades"),
            (Government.TreasuryRepublic,"refinance",4,1,"redeemed"),
            (Government.CreditUnion,"organise",3,1,"grants"),
            (Government.VentureCapitalState,"mentor",4,1,"patents"),
            (Government.SovereignWealthFund,"hedge",3,1,"vested"),
            (Government.PensionCommonwealth,"review",3,1,"pensions"),
            (Government.CommodityExchange,"broker",3,1,"delivered"),
            (Government.ResearchCollective,"fellowship",3,1,"projects"),
            (Government.AcademyOfEngineers,"certify",3,1,"certificates"),
            (Government.AstronomersCircle,"observatory",4,1,"campaigns"),
            (Government.BotanicalSociety,"garden",4,1,"varieties"),
            (Government.CartographersGuild,"survey",3,1,"exchanges"),
            (Government.InventorsUnion,"prototype",4,1,"licences"),
            (Government.Technocracy,"appointment",3,1,"tenures"),
            (Government.PhysicsInstitute,"instrument",4,1,"replications"),
            (Government.ArchaeologicalSociety,"excavate",4,1,"restored"),
            (Government.GeologicalInstitute,"geology",3,1,"deposits"),
            (Government.MeteorologicalBureau,"station",3,1,"forecasts"),
            (Government.OceanographicInstitute,"expedition",4,1,"voyages"),
            (Government.MathematicalAcademy,"seminar",3,1,"proofs"),
            (Government.RoboticsInstitute,"bench",5,1,"certified"),
            (Government.EnvironmentalInstitute,"monitor",4,1,"restorations"),
            (Government.MaterialsLaboratory,"sample",4,1,"reports"),
            (Government.AgriculturalResearchInstitute,"plots",5,1,"comparisons"),
            (Government.WildlifeResearchSociety,"watch",4,1,"records"),
            (Government.MyrmecologicalSociety,"survey",3,1,"seasons"),
            (Government.ArchaeologicalExpedition,"team",6,2,"exhibits"),
            (Government.LinguisticAcademy,"lexicon",4,1,"dialogues"),
            (Government.PhilosophyInstitute,"school",5,1,"debates"),
            (Government.ScientificExpeditionaryState,"expedition",6,2,"returns"),
            (Government.InnovationRepublic,"challenge",4,1,"awards"),
            (Government.ExperimentalMethodSociety,"protocol",3,1,"replications"),
            (Government.Meritocracy,"papers",4,1,"appointments"),
            (Government.UniversitySenate,"senate",4,1,"resolutions"),
            (Government.PublicSchoolDistrict,"district",3,1,"districts"),
            (Government.PrivateAcademy,"intake",4,1,"graduates"),
            (Government.BoardingSchool,"house",6,2,"alumni"),
            (Government.VocationalCollege,"course",4,1,"placements"),
            (Government.MilitaryBoardingAcademy,"cadre",5,1,"exercises"),
            (Government.OpenUniversity,"distance",4,1,"completions"),
            (Government.ApprenticeshipGuild,"register",3,1,"masters"),
            (Government.LibraryCommonwealth,"shelves",5,1,"loans"),
            (Government.TeachersFederation,"circuit",3,1,"visits"),
            (Government.InternationalUniversity,"exchange",6,2,"exchanges"),
            (Government.ScholarshipFoundation,"foundation",4,1,"awards"),
            (Government.StudentRepublic,"union",3,1,"ballots"),
            (Government.LifelongLearningSociety,"retrain",4,1,"careers"),
            (Government.MedicalCollege,"enrol",3,1,"graduates"),
            (Government.HospitalNetwork,"register",4,1,"referrals"),
            (Government.PublicHealthAuthority,"prevention",3,1,"rounds"),
            (Government.EmergencyResponseService,"readiness",3,1,"responses"),
            (Government.RehabilitationInstitute,"programme",3,1,"returns"),
            (Government.RuralHealthcareUnion,"clinic",4,1,"visits"),
            (Government.VolunteerAmbulanceState,"team",3,1,"transfers"),
            (Government.VeterinaryCouncil,"welfare",3,1,"reviews"),
            (Government.MentalWellnessFoundation,"circle",3,1,"sessions"),
            (Government.UniversalHealthcareRepublic,"proposal",3,1,"terms"),
            (Government.AgrarianUnion,"accord",3,1,"harvests"),
            (Government.OrchardLeague,"graft",4,1,"vintages"),
            (Government.FarmingCommune,"rota",3,1,"rounds"),
            (Government.PastoralKingdom,"permit",3,1,"moves"),
            (Government.GrainRepublic,"embassy",4,1,"shipments"),
            (Government.RiceFederation,"sluice",3,1,"cycles"),
            (Government.VineyardConfederacy,"tasting",3,1,"labels"),
            (Government.PlantationCouncil,"charter",3,1,"leases"),
            (Government.BeekeepersCommonwealth,"hives",4,1,"honey"),
            (Government.AgriculturalCooperative,"calendar",3,1,"shifts"),
            (Government.AgriculturalExportState,"survey",3,1,"quotas"),
            (Government.PermacultureSociety,"mulch",3,1,"guilds"),
            (Government.SeedPreservationUnion,"archive",4,1,"recoveries"),
            (Government.LivestockRepublic,"market",3,1,"sales"),
            (Government.IrrigationKingdom,"rights",3,1,"turns"),
            (Government.GreenhouseFederation,"glaze",4,1,"batches"),
            (Government.MountainFarmingLeague,"contour",4,1,"terraces"),
            (Government.MushroomCultivationGuild,"spawn",3,1,"flushes"),
            (Government.OrchardMonastery,"teach",3,1,"graduates"),
            (Government.HarvestFestivalRepublic,"invite",3,1,"feasts"),
            (Government.MiningSyndicate,"rights",3,1,"concessions"),
            (Government.ConstructionFirm,"development",4,1,"contracts"),
            (Government.EnergyUtility,"grid",3,1,"restored"),
            (Government.GlassmakersGuild,"glass",4,1,"panes"),
            (Government.SteelConsortium,"steel",4,1,"deliveries"),
            (Government.TimberCompany,"concession",3,1,"harvests"),
            (Government.VolcanicEnclave,"geology",3,1,"cycles"),
            (Government.FactoryRepublic,"line",4,1,"runs"),
            (Government.IndustrialFederation,"district",4,1,"chains"),
            (Government.ShipbreakingCompany,"yard",4,1,"retired"),
            (Government.ToolmakersCouncil,"survey",3,1,"supplied"),
            (Government.CeramicGuild,"kiln",5,1,"fired"),
            (Government.TextileFederation,"pattern",4,1,"clothed"),
            (Government.PaperMillState,"mill",5,1,"issued"),
            (Government.MachineryWorks,"order",6,2,"upgrades"),
            (Government.PrecisionEngineeringGuild,"gauge",4,1,"certified"),
            (Government.RecyclingCommonwealth,"depot",4,1,"recovered"),
            (Government.IndustrialAutomationState,"design",5,1,"cycles"),
            (Government.ArtisanRepublic,"studio",5,1,"pieces"),
            (Government.MegaprojectAuthority,"plan",8,2,"stages"),
            (Government.RailwayCompany,"concession",4,1,"services"),
            (Government.AirlineAlliance,"alliance",4,1,"connections"),
            (Government.CourierCompany,"dispatch",3,1,"contracts"),
            (Government.TruckingFederation,"depot",4,1,"hauls"),
            (Government.TaxiCooperative,"licence",3,1,"fares"),
            (Government.PublicTransitAuthority,"timetable",3,1,"commutes"),
            (Government.MaritimeFreightCompany,"manifest",4,1,"sailings"),
            (Government.NationalPostalService,"stamps",3,1,"letters"),
            (Government.CanalAuthority,"passage",3,1,"passages"),
            (Government.BridgeBuildersUnion,"plans",4,1,"crossings"),
            (Government.HighwayAuthority,"classify",3,1,"inspections"),
            (Government.LogisticsCorporation,"contract",4,1,"contracts"),
            (Government.AirportAdministration,"slots",3,1,"arrivals"),
            (Government.CaravanCompany,"caravan",4,1,"convoys"),
            (Government.FerryOperator,"ferry",4,1,"crossings"),
            (Government.RailwayEngineeringGuild,"survey",3,1,"projects"),
            (Government.BicycleCourierRepublic,"courier",3,1,"drops"),
            (Government.FreightBrokerage,"broker",3,1,"matches"),
            (Government.InternationalTransportUnion,"corridor",4,1,"corridors"),
            (Government.SpaceTransitAuthority,"timetable",4,1,"flights"),
            (Government.BaseballFranchise,"rotation",3,1,"seasons"),
            (Government.BasketballClub,"plays",3,1,"games"),
            (Government.BoxingGym,"camp",4,1,"wins"),
            (Government.ChessFederation,"open",3,1,"events"),
            (Government.CricketBoard,"tour",4,1,"series"),
            (Government.CyclingFederation,"support",3,1,"stages"),
            (Government.FootballClub,"academy",4,1,"graduates"),
            (Government.IceHockeyClub,"rink",3,1,"fixtures"),
            (Government.MotorsportTeam,"chassis",4,1,"races"),
            (Government.RacingStable,"stable",4,1,"starts"),
            (Government.RugbyUnion,"scrum",3,1,"tries"),
            (Government.WrestlingLeague,"promo",3,1,"cards"),
            (Government.SportClimbingFederation,"belay",3,1,"finals"),
            (Government.AthleticsFederation,"clinic",3,1,"medals"),
            (Government.SwimmingFederation,"lanes",4,1,"relays"),
            (Government.TennisAcademy,"coach",3,1,"titles"),
            (Government.BadmintonClub,"pairs",3,1,"wins"),
            (Government.VolleyballClub,"receive",3,1,"sets"),
            (Government.TableTennisAssociation,"spin",3,1,"rubbers"),
            (Government.GymnasticsFederation,"routine",4,1,"medals"),
            (Government.MartialArtsAcademy,"dojo",5,1,"promotions"),
            (Government.WeightliftingFederation,"scales",3,1,"records"),
            (Government.MarathonOrganisation,"route",5,1,"finishes"),
            (Government.SurfingAssociation,"beach",4,1,"contests"),
            (Government.SkiResort,"lodge",6,2,"visitors"),
            (Government.SkateboardingCulture,"park",5,1,"festivals"),
            (Government.GolfClub,"course",5,1,"tournaments"),
            (Government.ArcheryFederation,"bows",4,1,"circuits"),
            (Government.MultiSportCommittee,"committee",5,1,"delegations"),
            (Government.GameStudio,"puzzle",4,1,"releases"),
            (Government.EsportsAcademy,"scout",3,1,"promotions"),
            (Government.StreamingGuild,"guild",4,1,"joint"),
            (Government.SpeedrunningCommunity,"clock",3,1,"finishes"),
            (Government.CompetitiveGamingLeague,"draw",4,1,"seasons"),
            (Government.StrategyGamingClub,"study",3,1,"studies"),
            (Government.ArcadeNation,"venue",5,1,"sessions"),
            (Government.GamingHardwareCompany,"chip",4,1,"generations"),
            (Government.GamePublisher,"call",3,1,"releases"),
            (Government.IndieGameCollective,"team",4,1,"launches"),
            (Government.VirtualRealityFederation,"rig",6,2,"finals"),
            (Government.TabletopGamingSociety,"rules",3,1,"campaigns"),
            (Government.TournamentOrganiser,"entries",4,1,"brackets"),
            (Government.ProfessionalCoachingNetwork,"coach",5,1,"graduates"),
            (Government.GamingConvention,"hall",5,1,"conventions"),
            (Government.GamePreservationSociety,"vault",5,1,"restored"),
            (Government.SandboxBuildersUnion,"brief",3,1,"challenges"),
            (Government.ModdingCommunity,"proposal",3,1,"adoptions"),
            (Government.RankedLadderRepublic,"ladder",4,1,"seasons"),
            (Government.FashionHouse,"design",3,1,"collections"),
            (Government.FilmStudio,"script",3,1,"films"),
            (Government.MuseumTrust,"curate",4,1,"shows"),
            (Government.MusicConservatory,"lesson",3,1,"recitals"),
            (Government.TheatreRepublic,"commission",4,1,"plays"),
            (Government.WritersRepublic,"salon",3,1,"books"),
            (Government.TravellingCircus,"tour",4,1,"stops"),
            (Government.OperaHouse,"score",3,1,"operas"),
            (Government.ArtistCommune,"studio",3,1,"works"),
            (Government.DanceAcademy,"rehearse",3,1,"dances"),
            (Government.AnimationCollective,"board",3,1,"shorts"),
            (Government.PhotographySociety,"album",3,1,"plates"),
            (Government.ArchitecturalMovement,"standards",3,1,"districts"),
            (Government.SculptureGuild,"commission",4,1,"statues"),
            (Government.NationalOrchestra,"season",4,1,"concerts"),
            (Government.ComedyClub,"stage",3,1,"shows"),
            (Government.FestivalFederation,"festival",4,1,"festivals"),
            (Government.TalentAgency,"audition",3,1,"roles"),
            (Government.CulturalHeritageFoundation,"fund",4,1,"conserved"),
            (Government.StreetArtRepublic,"mural",3,1,"murals"),
            (Government.CreativeAdvertisingAgency,"campaign",4,1,"campaigns"),
            (Government.PuppeteersGuild,"troupe",3,1,"visits"),
            (Government.StorytellingLeague,"story",3,1,"volumes"),
            (Government.ThemeParkCorporation,"park",4,1,"visitors"),
            (Government.CulturalExportState,"catalogue",3,1,"exports"),
            (Government.NewspaperSyndicate,"press",4,1,"issues"),
            (Government.StreamingNetwork,"schedule",4,1,"streams"),
            (Government.NationalBroadcaster,"charter",4,1,"broadcasts"),
            (Government.RadioRepublic,"licence",3,1,"regions"),
            (Government.InvestigativeJournalismGuild,"desk",4,1,"inquiries"),
            (Government.DocumentaryStudio,"film",6,2,"films"),
            (Government.NewsAgency,"agency",4,1,"sales"),
            (Government.SocialMediaCompany,"forum",4,1,"debates"),
            (Government.PodcastFederation,"host",4,1,"episodes"),
            (Government.IndependentPressRepublic,"paper",4,1,"editions"),
            (Government.SportsBroadcastingNetwork,"rights",5,1,"events"),
            (Government.EducationalBroadcastingUnion,"class",4,1,"lessons"),
            (Government.LocalMediaCooperative,"local",4,1,"reports"),
            (Government.PublicInformationBureau,"office",4,1,"advisories"),
            (Government.HistoricalChronicleSociety,"chronicle",5,1,"histories"),
            (Government.BakersGuild,"roster",3,1,"batches"),
            (Government.CoffeeRoasters,"roast",3,1,"cafes"),
            (Government.CulinaryAcademy,"class",3,1,"recipes"),
            (Government.DairyCooperative,"round",3,1,"dairies"),
            (Government.FisherfolkCouncil,"rights",3,1,"hauls"),
            (Government.SpiceCompany,"guild",4,1,"routes"),
            (Government.TeaHouse,"tea",3,1,"sessions"),
            (Government.VineyardRepublic,"press",3,1,"vintages"),
            (Government.FastFoodChain,"manual",3,1,"orders"),
            (Government.FineDiningRepublic,"menu",4,1,"stars"),
            (Government.StreetFoodFederation,"permit",3,1,"stalls"),
            (Government.FoodTruckNation,"kitchen",4,1,"stops"),
            (Government.CommunityKitchenSociety,"kitchen",4,1,"servings"),
            (Government.HotelAndRestaurantLeague,"hotel",6,2,"stays"),
            (Government.SeafoodRestaurantState,"menu",3,1,"plates"),
            (Government.VegetarianCommonwealth,"garden",3,1,"menus"),
            (Government.ChocolateCompany,"source",5,1,"batches"),
            (Government.IceCreamFederation,"freezer",5,1,"scoops"),
            (Government.FoodPreservationGuild,"preserve",5,1,"deliveries"),
            (Government.AgriculturalRestaurantCommune,"farm",5,1,"harvests"),
            (Government.CulinaryCompetitionLeague,"contest",4,1,"contests"),
            (Government.InternationalCuisineRepublic,"exchange",4,1,"cuisines"),
            (Government.SoupKitchenCommonwealth,"relief",4,1,"recipients"),
            (Government.NationalCateringCompany,"cater",5,1,"contracts"),
            (Government.BanditKingdom,"camp",3,1,"pacts"),
            (Government.BountyHunters,"writ",3,1,"returns"),
            (Government.FreebootersLeague,"articles",3,1,"shares"),
            (Government.SalvageSyndicate,"licence",3,1,"claims"),
            (Government.SmugglerRing,"broker",3,1,"settlements"),
            (Government.ThievesGuild,"oath",3,1,"tasks"),
            (Government.OutlawConfederacy,"summit",4,1,"truces"),
            (Government.BlackMarketRepublic,"permit",3,1,"sessions"),
            (Government.PirateSyndicate,"flags",4,1,"convoys"),
            (Government.UndergroundArena,"rules",3,1,"bouts"),
            (Government.RogueTraders,"expedition",4,1,"voyages"),
            (Government.ExiledBrotherhood,"petition",3,1,"pardons"),
            (Government.CrimeFamily,"compact",3,1,"successions"),
            (Government.OutcastColony,"welcome",3,1,"integrated"),
            (Government.RenegadeMercenaries,"contract",4,1,"services"),
            (Government.FenceNetwork,"claims",3,1,"settled"),
            (Government.HiddenBazaar,"bazaar",4,1,"markets"),
            (Government.RebelTraders,"relief",3,1,"supplies"),
            (Government.DisgracedNobility,"lineage",3,1,"honours"),
            (Government.ReformedOutlawRepublic,"reform",4,1,"enterprises"),
            (Government.ShadowCabinet,"caucus",4,1,"motions"),
            (Government.IlluminatedCouncil,"clue",3,1,"solved"),
            (Government.MaskedRepublic,"mask",4,1,"successions"),
            (Government.HiddenLibrary,"archive",4,1,"finds"),
            (Government.SilentBrotherhood,"oath",3,1,"ceremonies"),
            (Government.OrderOfTheCompass,"compass",4,1,"discoveries"),
            (Government.VeiledCourt,"brief",4,1,"accords"),
            (Government.PhilosophersCircle,"essay",4,1,"readings"),
            (Government.SecretAcademy,"recruit",4,1,"graduates"),
            (Government.AncientOrder,"tradition",3,1,"renewals"),
            (Government.SocietyOfWitnesses,"witness",4,1,"verdicts"),
            (Government.KeeperOfSeals,"seal",5,1,"openings"),
            (Government.CouncilOfMasks,"office",3,1,"reveals"),
            (Government.ForgottenBrotherhood,"register",4,1,"reunions"),
            (Government.SocietyOfTheLastDoor,"door",5,1,"endings"),
            (Government.ArcticExpedition,"research",3,1,"reports"),
            (Government.DesertCaravan,"water",3,1,"crossings"),
            (Government.Confederation,"survey",3,1,"districts"),
            (Government.NomadConfederacy,"pack",3,1,"moves"),
            (Government.OasisConfederacy,"council",3,1,"leases"),
            (Government.SteppeKhanate,"saddle",3,1,"assemblies"),
            (Government.WanderingKingdom,"court",4,1,"sessions"),
            (Government.MigratoryRepublic,"register",3,1,"mandates"),
            (Government.PastoralConfederacy,"circuit",4,1,"drives"),
            (Government.TravellingMerchants,"caravan",3,1,"sales"),
            (Government.WanderingScholars,"books",3,1,"lessons"),
            (Government.MobileWorkshopGuild,"kit",3,1,"contracts"),
            (Government.RefugeeCaravan,"shelter",3,1,"arrivals"),
            (Government.SeasonalFisherfolk,"nets",3,1,"camps"),
            (Government.PilgrimCaravan,"map",4,1,"journeys"),
            (Government.ShipwrightGuild,"design",4,1,"contracts"),
            (Government.FreePort,"privilege",3,1,"visits"),
            (Government.Admiralty,"theatre",3,1,"promotions"),
            (Government.FloatingCity,"office",4,1,"sessions"),
            (Government.HanseaticLeague,"league",3,1,"deliveries"),
            (Government.IslandFederation,"federation",3,1,"votes"),
            (Government.LighthouseCompact,"beacon",4,1,"passages"),
            (Government.NavalArsenal,"arsenal",4,1,"launches"),
            (Government.PearlPrincipality,"pearl",3,1,"harvests"),
            (Government.RiverRepublic,"river",3,1,"legs"),
            (Government.WhalingFleet,"transition",4,1,"surveys"),
            (Government.CoastalTradingLeague,"schedule",3,1,"voyages"),
            (Government.OceanicExplorationState,"discovery",4,1,"returns"),
            (Government.MaritimeRescueUnion,"rescue",3,1,"rescues"),
            (Government.HarbourRepublic,"dock",3,1,"calls"),
            (Government.FishingFleetFederation,"fishing",3,1,"catches"),
            (Government.MarineResearchCommonwealth,"observe",4,1,"missions"),
            (Government.NavalEngineeringAcademy,"academy",4,1,"graduates"),
            (Government.ArchipelagoCommonwealth,"services",3,1,"rounds"),
            (Government.ForestWardens,"plan",4,1,"cycles"),
            (Government.WildlifeSanctuary,"refuge",5,1,"rescues"),
            (Government.AnimalSanctuary,"shelter",4,1,"cared"),
            (Government.ConservationRepublic,"target",4,1,"agreements"),
            (Government.NationalParkAuthority,"park",5,1,"tours"),
            (Government.ReforestationCommonwealth,"nursery",5,1,"stands"),
            (Government.ClimateCouncil,"climate",4,1,"seasons"),
            (Government.WaterConservationLeague,"water",3,1,"savings"),
            (Government.RiverGuardians,"basin",4,1,"clean"),
            (Government.SustainableCityState,"standard",4,1,"districts"),
            (Government.RenewableEnergyFederation,"power",6,2,"transitions"),
            (Government.WildernessPreservationOrder,"corridor",5,1,"habitats"),
            (Government.EcologicalRestorationGuild,"restore",5,1,"sites"),
            (Government.EnvironmentalResearchRepublic,"field",4,1,"studies"),
            (Government.AnimalWelfareCommonwealth,"welfare",4,1,"inspections"),
            (Government.ExilesCouncil,"petition",3,1,"homelands"),
            (Government.UndergroundRepublic,"assembly",3,1,"elections"),
            (Government.RevolutionaryState,"rally",3,1,"charters"),
            (Government.LiberationFront,"relief",4,1,"liberations"),
            (Government.ReformistMovement,"forum",3,1,"reforms"),
            (Government.PeasantRepublic,"cohort",3,1,"rotations"),
            (Government.WorkersRevolution,"union",3,1,"transfers"),
            (Government.StudentRevolution,"faculty",3,1,"terms"),
            (Government.ConstitutionalConvention,"convene",4,1,"drafts"),
            (Government.IndependenceMovement,"mission",4,1,"recognitions"),
            (Government.TransitionalCouncil,"mandate",3,1,"handoffs"),
            (Government.RestorationMovement,"restore",4,1,"restorations"),
            (Government.AntiCorruptionRepublic,"audit",3,1,"cases"),
            (Government.DecentralisationMovement,"devolve",3,1,"councils"),
            (Government.NationalReconciliationCouncil,"table",3,1,"accords"),
            (Government.UtopianCommonwealth,"standards",3,1,"periods"),
            (Government.EgalitarianRepublic,"access",3,1,"gaps"),
            (Government.PacifistFederation,"mediation",3,1,"accords"),
            (Government.ScientificUtopia,"scholarship",4,1,"discoveries"),
            (Government.GardenCity,"garden",4,1,"districts"),
            (Government.HappinessRepublic,"survey",3,1,"mandates"),
            (Government.PostWorkSociety,"productivity",4,1,"reductions"),
            (Government.UniversalEducationState,"school",3,1,"terms"),
            (Government.CooperativeParadise,"support",3,1,"exchanges"),
            (Government.OpenKnowledgeSociety,"exchange",4,1,"papers"),
            (Government.ArtisticUtopia,"studio",4,1,"works"),
            (Government.UniversalSanctuary,"sanctuary",3,1,"placements"),
            (Government.EcologicalUtopia,"balance",3,1,"seasons"),
            (Government.CompassionateCommonwealth,"care",3,1,"recoveries"),
            (Government.FederationOfFriendship,"friendship",3,1,"links"),
            (Government.MinistryRepublic,"departments",4,1,"budgets"),
            (Government.EndlessBureaucracy,"desk",3,1,"cleared"),
            (Government.CorporateMegacity,"tower",6,2,"projects"),
            (Government.AlgorithmicState,"model",5,1,"forecasts"),
            (Government.RationCardRepublic,"cards",4,1,"redemptions"),
            (Government.ConcreteCommonwealth,"plan",5,1,"blocks"),
            (Government.PerpetualEmergencyState,"order",3,1,"terms"),
            (Government.MinistryOfHappiness,"poll",3,1,"audits"),
            (Government.ScheduledSociety,"roster",3,1,"shifts"),
            (Government.MeritRankingState,"rank",4,1,"promotions"),
            (Government.VerticalCity,"foundation",6,2,"tiers"),
            (Government.ConsumptionRepublic,"market",4,1,"sales"),
            (Government.DebtSociety,"credit",4,1,"settlements"),
            (Government.MechanicalBureaucracy,"intake",5,1,"cases"),
            (Government.ThePerfectPlan,"plan",5,1,"plans"),
            (Government.AdventurersGuild,"quest",3,1,"quests"),
            (Government.AlchemistsLodge,"lodge",3,1,"discoveries"),
            (Government.DragonCourt,"audience",4,1,"pacts"),
            (Government.DwarvenKingdom,"hall",4,1,"masterworks"),
            (Government.ElvenCourt,"grove",3,1,"compacts"),
            (Government.OrcWarband,"trial",3,1,"victories"),
            (Government.SkyMonastery,"retreat",3,1,"deliveries"),
            (Government.UndeadDominion,"memorial",3,1,"echoes"),
            (Government.WizardCouncil,"school",3,1,"disciplines"),
            (Government.KingdomOfGiants,"monument",4,1,"monuments"),
            (Government.FairyCourt,"parley",3,1,"bargains"),
            (Government.ArcaneRepublic,"assembly",3,1,"licences"),
            (Government.EnchantedForest,"listen",3,1,"cycles"),
            (Government.GuildOfHeroes,"guild",3,1,"deeds"),
            (Government.DemonCourt,"ledger",3,1,"settled"),
            (Government.AngelicOrder,"vows",3,1,"rescues"),
            (Government.RuneKingdom,"script",3,1,"carvings"),
            (Government.CrystalCommonwealth,"prisms",4,1,"cycles"),
            (Government.PhoenixDynasty,"ashes",3,1,"rebirths"),
            (Government.KingdomOfDreams,"dreams",3,1,"wishes"),
            (Government.MirrorRealm,"mirror",4,1,"reflections"),
            (Government.KingdomOfShadows,"shades",3,1,"veils"),
            (Government.EternalWinterCourt,"winter",3,1,"winters"),
            (Government.SunKingdom,"sun",4,1,"flares"),
            (Government.MoonlitRepublic,"moon",3,1,"festivals"),
            (Government.RealmOfSpirits,"ancestors",3,1,"memories"),
            (Government.ElementalCouncil,"circle",3,1,"assemblies"),
            (Government.KingdomOfBeasts,"pact",3,1,"guardians"),
            (Government.FloatingCastleDominion,"lift",4,1,"flights"),
            (Government.ChronomancerAssembly,"clock",4,1,"advances"),
            (Government.CyberneticRepublic,"programme",5,1,"upgrades"),
            (Government.SpaceAgency,"launch",6,2,"missions"),
            (Government.MachineIntelligence,"core",5,1,"tasks"),
            (Government.HiveMind,"pulse",4,1,"consensus"),
            (Government.GalacticFederation,"council",5,1,"projects"),
            (Government.PlanetaryDirectorate,"survey",3,1,"plans"),
            (Government.GenerationShip,"manifest",5,1,"generations"),
            (Government.TerraformingAuthority,"plot",4,1,"restored"),
            (Government.OrbitalRepublic,"base",6,2,"services"),
            (Government.StellarMonarchy,"house",5,1,"ventures"),
            (Government.QuantumCouncil,"compute",4,1,"solutions"),
            (Government.SyntheticCommonwealth,"convention",4,1,"charters"),
            (Government.NanotechnologyCooperative,"line",6,2,"batches"),
            (Government.InterstellarTradingLeague,"consortium",5,1,"returns"),
            (Government.GalacticEmpire,"centre",4,1,"regions"),
            (Government.SpaceExplorersUnion,"frontier",3,1,"records"),
            (Government.PostHumanRepublic,"rights",3,1,"choices"),
            (Government.VirtualNation,"network",4,1,"days"),
            (Government.ArtificialIntelligenceCouncil,"panel",4,1,"decisions"),
            (Government.MegastructureCollective,"span",5,1,"works"),
            (Government.DysonInitiative,"collector",5,1,"dispatches"),
            (Government.ExoplanetFoundation,"candidate",5,1,"launches"),
            (Government.GalacticArchive,"archive",4,1,"copies"),
            (Government.AstralResearchUnion,"optics",4,1,"observations"),
            (Government.TimeCapsuleSociety,"trust",4,1,"opened"),
            (Government.ReplicationDirectorate,"bench",4,1,"used"),
            (Government.DroneCommonwealth,"fleet",5,1,"shifts"),
            (Government.FrontierSpaceColony,"mandate",4,1,"councils"),
            (Government.GalacticCustodians,"custody",4,1,"records"),
            (Government.SingularityAssembly,"assembly",5,1,"transitions"),
            (Government.TheProtagonist,"arc",4,1,"chapters"),
            (Government.TheGenius,"forecast",3,1,"prevented"),
            (Government.TheConqueror,"legacy",5,1,"gains"),
            (Government.TheImmortal,"identity",5,1,"generations"),
            (Government.TheSpeedrunner,"clock",3,1,"records"),
            (Government.ThePhilosopher,"journal",3,1,"decisions"),
            (Government.TheScientist,"lab",3,1,"papers"),
            (Government.TheExplorer,"atlas",3,1,"discoveries"),
            (Government.TheMerchant,"charter",3,1,"ventures"),
            (Government.TheGeneral,"staff",3,1,"doctrines"),
            (Government.ThePacifist,"mission",3,1,"settlements"),
            (Government.TheGambler,"table",3,1,"rounds"),
            (Government.TheCollector,"cabinet",3,1,"exhibits"),
            (Government.ThePerfectionist,"standards",3,1,"seals"),
            (Government.TheComedian,"troupe",3,1,"shows"),
            (Government.TheArchitect,"blueprint",3,1,"landmarks"),
            (Government.TheClimber,"wall",3,1,"ascents"),
            (Government.TheGamer,"contest",3,1,"disciplines"),
            (Government.TheUnderdog,"challenge",3,1,"upsets"),
            (Government.TheRival,"rival",3,1,"duels"),
            (Government.TheTeacher,"lessons",3,1,"alumni"),
            (Government.TheInventor,"workshop",4,1,"patents"),
            (Government.TheHistorian,"chronicle",3,1,"records"),
            (Government.TheDreamer,"vision",4,1,"visions"),
            (Government.TheSurvivor,"endurance",3,1,"crises"),
            (Government.TheJudge,"court",3,1,"precedents"),
            (Government.TheDiplomat,"congress",4,1,"summits"),
            (Government.ThePhilanthropist,"cause",3,1,"gifts"),
            (Government.TheGardener,"grounds",3,1,"gardens"),
            (Government.TheRevolutionary,"reform",3,1,"phases"),
            (Government.TheNobody,"memoir",3,1,"achievements"),
            (Government.MemeRepublic,"jokes",3,1,"hits"),
            (Government.OnlineForum,"forum",3,1,"motions"),
            (Government.ContentCreatorNation,"schedule",3,1,"editions"),
            (Government.ViralVideoCollective,"reel",3,1,"releases"),
            (Government.FanCommunity,"fandom",3,1,"conventions"),
            (Government.OnlineMarketplace,"market",3,1,"sales"),
            (Government.ReviewSiteRepublic,"reviews",3,1,"reports"),
            (Government.WikiCommonwealth,"archive",3,1,"pages"),
            (Government.LivestreamRepublic,"stream",3,1,"broadcasts"),
            (Government.VirtualCommunity,"network",3,1,"links"),
            (Government.InternetCafeFederation,"cafe",3,1,"matches"),
            (Government.DigitalArtCollective,"canvas",3,1,"exhibitions"),
            (Government.CommunityModeratorCouncil,"rules",3,1,"rulings"),
            (Government.SubscriptionSociety,"club",3,1,"renewals"),
            (Government.InfluencerRepublic,"bureau",3,1,"campaigns"),
            (Government.ViralChallengeLeague,"league",3,1,"challenges"),
            (Government.RecommendationEngineState,"engine",3,1,"cycles"),
            (Government.OpenSourceRepublic,"commons",3,1,"releases"),
            (Government.OnlineEducationNetwork,"campus",3,1,"graduates"),
            (Government.CommunityServer,"server",3,1,"projects"),
            (Government.AntKeepingSociety,"colony",3,1,"displays"),
            (Government.RockClimbingClub,"climb",3,1,"ascents"),
            (Government.AquariumFederation,"aquarium",4,1,"habitats"),
            (Government.BirdwatchingSociety,"bird",3,1,"sightings"),
            (Government.GardeningClub,"garden",3,1,"prizes"),
            (Government.ModelRailwaySociety,"model",4,1,"layouts"),
            (Government.AstronomyClub,"stars",3,1,"observations"),
            (Government.HikingFederation,"trail",3,1,"hikes"),
            (Government.HistoricalReenactmentSociety,"play",3,1,"shows"),
            (Government.CollectorsRepublic,"collection",4,1,"exhibits"),
            (Government.CampingCommonwealth,"camp",3,1,"camps"),
            (Government.FishingClub,"fish",3,1,"derbies"),
            (Government.CookingSociety,"recipe",3,1,"feasts"),
            (Government.PhotographyClub,"photo",3,1,"pictures"),
            (Government.BoardGameSociety,"board",3,1,"games"),
            (Government.BookClubRepublic,"reading",3,1,"debates"),
            (Government.CatLoversRepublic,"shelter",4,1,"adoptions"),
            (Government.DogTrainingFederation,"training",4,1,"companions"),
            (Government.FitnessRepublic,"fitness",3,1,"classes"),
            (Government.HobbyWorkshopGuild,"craft",3,1,"projects"),
            (Government.TheGovernmentOfYesterday,"archive",3,1,"revivals"),
            (Government.TheEternalConstructionSite,"ground",5,1,"stages"),
            (Government.TheNationOfProcrastination,"docket",2,1,"settled"),
            (Government.TheMinistryOfBadIdeas,"idea",3,1,"findings"),
            (Government.TheRepublicOfMeetings,"convene",4,1,"minutes"),
            (Government.TheNationOfCats,"census",2,1,"ceremonies"),
            (Government.TheInfiniteQueue,"queue",3,1,"delivered"),
            (Government.TheEmpireOfOne,"appoint",4,1,"tours"),
            (Government.TheRepublicOfLuck,"chance",2,1,"wins"),
            (Government.TheGovernmentOfOpposites,"invert",3,1,"reversals"),
            (Government.TheNationThatNeverSleeps,"roster",4,1,"rotations"),
            (Government.TheWorldsLargestRestaurant,"menu",4,1,"covers"),
            (Government.TheMinistryOfHappinessSurveys,"design",3,1,"reports"),
            (Government.TheCountryOfElections,"ballot",4,1,"votes"),
            (Government.TheKingdomOfPaperwork,"form",2,1,"permits"),
            (Government.TheRepublicOfComplaints,"desk",3,1,"settled"),
            (Government.TheNationOfIntroverts,"mail",3,1,"served"),
            (Government.TheExtrovertCommonwealth,"club",3,1,"links"),
            (Government.TheCompetitiveQueue,"queue",3,1,"wins"),
            (Government.TheCountryWithNoCapital,"compact",3,1,"appointments"),
            (Government.TheRotatingGovernment,"rotation",3,1,"rotations"),
            (Government.TheEmpireOfRoads,"route",3,1,"certified"),
            (Government.TheKingdomOfSmallThings,"ledger",2,1,"celebrations"),
            (Government.TheNationalWaitingRoom,"tickets",2,1,"served"),
            (Government.TheRepublicOfSideQuests,"board",3,1,"favours"),
            (Government.TheMainCharacterRepublic,"stage",3,1,"wins"),
            (Government.TheTutorialNation,"guide",2,1,"lessons"),
            (Government.TheFinalBossEmpire,"challenge",3,1,"waves"),
            (Government.TheCompletelyNormalCountry,"routine",2,1,"normal"),
        ];
        var catalog = rules.Nations;
        foreach (var batch in cases.Chunk(WorldSettings.Standard.Nations))
        {
            var profiles = catalog.CampaignProfiles(WorldSettings.Standard.Nations,42);
            for (int i=0;i<batch.Length;i++)
            {
                var row = batch[i];
                var roster = catalog.Governments[row.Owner].SignatureTraits;
                var rebate = roster.Single(id => catalog.Traits[id].DiscountAction != null);
                var milestone = roster.Single(id => catalog.Traits[id].Conditional?.Condition == TraditionCondition.Milestone);
                profiles[i] = profiles[i] with { Government=row.Owner, Traits=[rebate,milestone] };
            }
            var game = Simulation.New(rules,42,profiles);
            float[] expected = new float[batch.Length];
            for (int i=0;i<batch.Length;i++)
            {
                var row = batch[i];
                var nation = game.State.Nations[i];
                var benefit = catalog.Traits[profiles[i].Traits[1]].Conditional!;
                if (row.Owner == Government.MuseumTrust)
                {
                    // An exhibition is quoted per accession. Acquire a local public record first.
                    var accession = game.SeatOptions(i).Choices.FirstOrDefault(c=>c.Id.StartsWith("acquire",StringComparison.Ordinal));
                    Check(accession!=null && game.DecideSeat(i,accession.Id)==null && nation.Seat.Read("items")==1,
                        "The museum could not acquire its first local record.");
                }
                var choices = game.SeatOptions(i).Choices;
                Check(choices.Count(c=>c.Id==row.Decision)==1,
                    $"#{nation.Seat.Number} {row.Owner} needs one '{row.Decision}' decision. " +
                    $"Available [{string.Join(", ",choices.Select(c=>$"{c.Id} ({c.Gold})"))}].");
                var quote = choices.Single(c => c.Id == row.Decision);
                Check(quote.Gold == row.Price-row.Discount && !benefit.Active(nation) && benefit.RequiresInstitution &&
                    !string.IsNullOrWhiteSpace(benefit.When), $"#{nation.Seat.Number} {row.Owner} {row.Decision} quoted {quote.Gold}, expected {row.Price-row.Discount}. Milestone '{row.Counter}' already active = {benefit.Active(nation)}.");
                var foreign = new Nation { Seat=new() { Number=1 } };
                foreign.Seat.Accounts[row.Counter] = 1;
                Check(!benefit.Active(foreign), $"Foreign ledger qualified for {row.Owner}.");
                expected[i] = game.Policy(i).Adjustment(benefit.Effect)+benefit.Amount;
                // Maintain the same supporting records as each institution's completed work.
                if (row.Owner == Government.BotanicalSociety) nation.Seat.Accounts["plant0"] = 1;
                if (row.Owner == Government.VeterinaryCouncil) nation.Seat.Accounts["herd"] = 1;
                if (row.Owner == Government.CulinaryAcademy) nation.Seat.Accounts["book"] = 1;
                if (row.Owner == Government.RogueTraders) nation.Seat.Accounts["attempts"] = 1;
                if (row.Owner == Government.ReformedOutlawRepublic) nation.Seat.Accounts["legacy"] = 3;
                if (row.Owner == Government.WanderingScholars) nation.Seat.Accounts["visits"] = 1;
                if (row.Owner == Government.AlchemistsLodge) nation.Seat.Accounts["book"] = 1;
                if (row.Owner == Government.WizardCouncil) nation.Seat.Accounts["mastered"] = 1;
                if (row.Owner == Government.PhoenixDynasty) nation.Seat.Accounts["spent"] = 1;
                if (row.Owner == Government.SunKingdom) nation.Seat.Accounts["rites"] = 1;
                if (row.Owner == Government.AstralResearchUnion) nation.Seat.Accounts["catalogue"] = 1;
                if (row.Owner == Government.ThePhilanthropist) nation.Seat.Accounts["personal"] = 1;
                if (row.Owner == Government.TheNobody) nation.Seat.Accounts["story"] = 1;
                if (row.Owner == Government.BoardGameSociety) nation.Seat.Accounts["wins"] = 1;
                if (row.Owner == Government.CatLoversRepublic) nation.Seat.Accounts["rescued"] = 1;
                if (row.Owner == Government.TheExtrovertCommonwealth)
                {
                    var guests=game.State.Citizens.Values.Where(c=>c.Nation==i).Take(2).ToArray();
                    Check(guests.Length==2,"The introductions fixture needs two volunteers.");
                    nation.Seat.Accounts["open"]=nation.Seat.Accounts["mask"]=1;
                    nation.Seat.Accounts["members"]=2;
                    nation.Seat.Accounts["guest0"]=guests[0].Id;
                    nation.Seat.Accounts["guest1"]=guests[1].Id;
                }
                if (row.Owner == Government.TheKingdomOfSmallThings) nation.Seat.Accounts["total"] = 100;
                if (row.Owner == Government.TheTutorialNation) nation.Seat.Accounts["step"] = 2;
                if (row.Owner == Government.ReplicationDirectorate)
                {
                    nation.Seat.Accounts["bench"] = nation.Seat.Accounts["pattern"] = 1;
                    nation.Seat.Accounts["input"] = 3;
                    nation.Seat.Accounts["kits"] = 2;
                }
                if (row.Owner == Government.GeologicalInstitute)
                {
                    int index=game.Terrain.Deposits.FindIndex(d=>d.Kind is DepositKind.Iron or DepositKind.Stone);
                    Check(index>=0,"Missing geological fixture.");
                    nation.Seat.Accounts["ore0"]=index+1;
                }
                nation.Seat.Accounts[row.Counter] = 1;
                Check(benefit.Active(nation) && Math.Abs(game.Policy(i).Adjustment(benefit.Effect)-expected[i]) < .0001f,
                    $"Incomplete milestone binding for {row.Owner}.");
                // Real decisions also refresh separate institutional effects on the same counter.
                game.Policy(i).UpdateLegislation(nation.Seat);
                expected[i] = game.Policy(i).Adjustment(benefit.Effect);
            }
            string save = game.Save();
            var restored = Simulation.Load(rules,save);
            Check(restored.Save()==save, $"Milestone account reload changed the campaign for {batch[0].Owner}.");
            for (int i=0;i<batch.Length;i++)
            {
                var row = batch[i];
                var benefit = catalog.Traits[profiles[i].Traits[1]].Conditional!;
                Check(Math.Abs(restored.Policy(i).Adjustment(benefit.Effect)-expected[i]) < .0001f &&
                    restored.Policy(i).ActionGold(row.Decision,row.Price)==row.Price-row.Discount,
                    $"Lost {row.Owner} terms after reload.");
            }
        }
    }

    private static void ExerciseTraditions(Balance rules)
    {
        var catalog = rules.Nations;
        var shared = catalog.SharedTraits.Where(t => t is >= NationTrait.Industrious and <= NationTrait.OneMoreTurn)
            .GroupBy(t => catalog.Traits[t].Category).ToArray();
        Check(catalog.SharedTraits.Length >= 208 && shared.Length == 10 && shared.All(group => group.Count() == 20),
            "Missing shared traditions or categories.");
        Check(catalog.Governments.Values.All(g => g.SignatureTraits.Length == 8),
            "Each government needs exactly eight signature traits.");
        Check(catalog.Synergies.Length >= 300 && catalog.Synergies.Select(p => p.Name).Distinct().Count() == catalog.Synergies.Length,
            "Missing or repeated trait combinations.");
        foreach (var pair in catalog.Synergies)
        {
            var government = catalog.Traits[pair.First].ExclusiveTo ?? catalog.Traits[pair.Second].ExclusiveTo ?? Government.Charter;
            var combined = new NationProfile { Government = government, Traits = [pair.Second,pair.First] }.Clean(catalog);
            var policy = new NationPolicy(catalog,combined);
            float expected = catalog.Governments[government].Effects.GetValueOrDefault(pair.Effect) +
                combined.Traits.Sum(t => catalog.Traits[t].Effects.GetValueOrDefault(pair.Effect)) + pair.Amount;
            Check(policy.ActiveSynergies.Single() == pair && pair.Amount != 0 &&
                MathF.Abs(expected - policy.Adjustment(pair.Effect)) < .0001f, $"Inactive synergy {pair.Name}.");
        }
        var monarch = new NationProfile { Government = Government.Monarchy, Traits = [NationTrait.MarriagePortions,
            NationTrait.HeraldsOfTheBlood, NationTrait.FamilyOriented, NationTrait.EmergencyForaging],
            FounderName = "  Else  ", LeaderTitle = "  Captain  ", Adjective = "  Aurelic  ",
            Succession = SuccessionMode.PopularVote, Focus = AiFocus.Frontier, Anachronistic = true }.Clean(catalog);
        var original = catalog.Governments[Government.Monarchy];
        var court = new NationPolicy(catalog,monarch);
        Check(monarch.FounderName == "Else" && monarch.Adjective == "Aurelic" && court.Government.LeaderTitle == "Captain" &&
            court.Government.Focus == AiFocus.Frontier && court.Government.Succession == SuccessionMode.PopularVote &&
            court.Government.TermDays > 0 && original.Succession == SuccessionMode.Hereditary,
            "A leadership override was ignored or changed another player's charter.");
        Check(court.SignaturePair && court.ActiveSynergies.Single().Name == "Household dowries" &&
            court.ActionGold("wed42",12) == 10 && court.ActionGold("wed42",1) == 1 &&
            court.ActionGold("grant",15) == 15, "Four-slot policy lost a signature, rebate or interaction.");
        var game = Simulation.New(rules, 42, [monarch,catalog.Defaults[1],catalog.Defaults[2]]);
        var player = game.State.Nations[0];
        player.MealCoverage = 1;
        float normal = game.Policy(0).Adjustment(NationEffect.Foraging);
        player.MealCoverage = .8f;
        string saved = game.Save();
        var restored = Simulation.Load(rules,saved);
        float emergency = game.Policy(0).Adjustment(NationEffect.Foraging);
        Check(MathF.Abs(emergency - normal - .17f) < .0001f && restored.Save() == saved &&
            restored.Policy(0).Adjustment(NationEffect.Foraging) == emergency, "Live emergency bonus diverged after reload.");
        player.MealCoverage = 1;
        Check(game.Policy(0).Adjustment(NationEffect.Foraging) == normal, "Expired emergency bonus persisted.");
        void Reject(NationProfile candidate)
        {
            try { candidate.Clean(catalog); }
            catch (InvalidDataException) { return; }
            throw new InvalidOperationException("Invalid nation design accepted.");
        }
        Reject(monarch with { Traits = [..monarch.Traits,NationTrait.Curious] });
        Reject(monarch with { Traits = [NationTrait.Industrious,NationTrait.Industrious] });
        Reject(monarch with { Traits = [NationTrait.Centralised,NationTrait.Decentralised] });
        Reject(monarch with { LeaderTitle = new string('a',41) });
        Reject(monarch with { FounderName = "Invalid\nTitle" });
        Reject(monarch with { FounderPersonality = "Unknown personality" });
        var foreign = monarch with { Government = Government.Charter };
        Reject(foreign);
        var custom = new NationPolicy(catalog,(foreign with { UnrestrictedTraits = true }).Clean(catalog));
        Check(!custom.SignaturePair && custom.ActionGold("wed42",12) == 12,
            "A custom signature triggered a different government's special action.");
        string[] milestones = ["rescues", "infamy", "popularity", "correct", "graduates", "fulfilled", "delegate", "practice0", "papers"];
        for (int i = 0; i < milestones.Length; i++)
        {
            int number = 660+i;
            var entry = catalog.Governments.Single(g => g.Value.CatalogueNumber == number);
            var trait = entry.Value.SignatureTraits.Single(t => catalog.Traits[t].Conditional is {Condition: >=TraditionCondition.Rescued});
            var conditional = catalog.Traits[trait].Conditional!;
            var subject = new Nation { Seat = new() { Number=number } };
            Check(!conditional.Active(subject), $"Unmet {entry.Key} requirement gave a bonus.");
            subject.Seat.Accounts[milestones[i]] = number is 661 or 662 ? 65 : 1;
            Check(conditional.Active(subject), $"Milestone had no effect on {trait}.");
            subject.Seat.Number = 26;
            Check(!conditional.Active(subject), "A different government retained a character milestone.");
        }
        var keeper = new NationPolicy(catalog,new NationProfile { Government = Government.TheAntKeeper,
            Traits = [NationTrait.FoundingChamber,NationTrait.ObservationJournal] }.Clean(catalog));
        Check(keeper.ActionGold("colony-3",3) == 2 && keeper.ActionGold("publish-0",2) == 1,
            "Targeted colony or publication discount was lost.");
        var reserve = new Nation();
        bool Active(NationTrait id) => catalog.Traits[id].Conditional!.Active(reserve);
        Check(!Active(NationTrait.RangeTutors) && !Active(NationTrait.FrontierSupplyStations) &&
            !Active(NationTrait.BackPayFund) && !Active(NationTrait.NeighboursRedoubt) &&
            !Active(NationTrait.RelocationEscort), "An idle garrison earned a conditional reward.");
        reserve.Seat.Census.Adults = 8;
        reserve.Seat.Census.Members[(int)PoliticalInterest.Officers] = 1;
        Check(!Active(NationTrait.FrontierSupplyStations), "The mobilisation threshold was ignored.");
        reserve.Seat.Census.Members[(int)PoliticalInterest.Officers]++;
        reserve.Seat.Census.Veterans = reserve.Seat.Census.Unhoused = reserve.SeatLostDay = 1;
        reserve.MissedPay = [new(1,"Test","Service",1f,true)];
        Check(Active(NationTrait.RangeTutors) && Active(NationTrait.FrontierSupplyStations) &&
            Active(NationTrait.BackPayFund) && Active(NationTrait.NeighboursRedoubt) &&
            Active(NationTrait.RelocationEscort), "A service, relief or payroll condition failed.");
        (Resource resource,int threshold,NationTrait trait)[] inventory =
        [
            (Resource.Textiles,5,NationTrait.SeasonalPatternCutters),
            (Resource.Tools,4,NationTrait.MasterplanStudio),
            (Resource.Steel,5,NationTrait.ChassisPrototypes),
            (Resource.Fuel,10,NationTrait.CivilianFleetLeasing)
        ];
        foreach (var (resource,threshold,trait) in inventory)
        {
            reserve.Stock[(int)resource] = threshold;
            Check(Active(trait), $"Stock threshold for {trait} did not activate.");
            reserve.Stock[(int)resource] -= .1f;
            Check(!Active(trait), $"Stock bonus for {trait} outlasted available inventory.");
        }
        (PoliticalInterest interest,NationTrait trait)[] staffing =
        [
            (PoliticalInterest.Commerce,NationTrait.FamilyExpeditionBonds),
            (PoliticalInterest.Industry,NationTrait.MaterialLibrary),
            (PoliticalInterest.Scholarship,NationTrait.ModuleMaintainers)
        ];
        foreach (var (interest,trait) in staffing)
        {
            Check(!Active(trait), $"{trait} was active without {interest} representation.");
            reserve.Seat.Census.Members[(int)interest] = 1;
            Check(Active(trait), $"{trait} ignored {interest} representation.");
        }
    }

    private static void ExerciseSpecialties(NationCatalog catalog)
    {
        NationPolicy Policy(Government id, params NationTrait[] traits) =>
            new(catalog, (catalog.Defaults[0] with { Government = id, Traits = traits }).Clean(catalog));
        var fields = Policy(Government.Restaurant, NationTrait.BatchCooking, NationTrait.SignatureMenu);
        Check(fields.YieldFactor(Resource.Food, true) > fields.YieldFactor(Resource.Food),
            "Field bonuses should not multiply wild foraging.");
        var works = Policy(Government.ArchitectsGuild, NationTrait.ModelDistricts, NationTrait.PatternBooks);
        Check(works.BuildingFactor(BuildingKind.House, false) > works.BuildingFactor(BuildingKind.Warehouse, false),
            "Housebuilding specialty should apply only to housing.");
        var bow = Policy(Government.ArcherBrotherhood, NationTrait.LongDraw, NationTrait.VolleyPractice);
        Check(bow.StrikeFactor(UnitKind.Archer, false) > bow.StrikeFactor(UnitKind.Infantry, false),
            "Archery must not increase infantry damage.");
        var guild = Policy(Government.SiegeGuild, NationTrait.Counterweight);
        Check(guild.StrikeFactor(UnitKind.Infantry, true) > guild.StrikeFactor(UnitKind.Infantry, false),
            "Siege damage must be specific to structures.");
    }

    private static Simulation WithGovernment(Balance rules, Government government, params NationTrait[] traits)
    {
        var profiles = rules.Nations.CampaignProfiles(3, 42);
        profiles[0] = profiles[0] with { Government = government, Traits = traits };
        return Simulation.New(rules, 42, profiles);
    }

    private static void ExerciseLeadership(Balance rules)
    {
        foreach (var (government, job) in new[] { (Government.MedicalCollege, BuildingKind.University),
            (Government.OrchardLeague, BuildingKind.Farm), (Government.SiegeGuild, BuildingKind.Toolworks) })
        {
            var game = WithGovernment(rules, government, rules.Nations.Governments[government].Traits[2],
                rules.Nations.Governments[government].Traits[3]);
            var nation = game.State.Nations[0];
            var adults = game.State.Citizens.Values.Where(c => c.Nation == 0 && c.Adult).ToArray();
            Check(Simulation.CurrentElection(nation)?.Turnout == adults.Length,
                $"{government} needs a founding vote when it has no specialists.");
            var member = adults.First(c => c.Id != nation.Leader!.Citizen);
            var site = new Building { Id = game.State.NextId++, Nation = 0, Kind = job, Progress = 1, Health = 100,
                Position = nation.Capital + new Point(12, 1) };
            game.State.Buildings.Add(site.Id, site);
            member.Workplace = site.Id;
            member.Activity = Activity.Working;
            var poll = game.PreviewCouncil(0, CivicPolicy.Education);
            Check(poll.Yes + poll.No == 1, $"{government} council should use its professional electorate.");
            nation.Leader = nation.Leader! with { NextDay = game.Day };
            game.ReviewLeadership();
            Check(Simulation.CurrentElection(nation) is { Turnout: 1 } result && result.Winner == member.Id,
                $"{government} did not elect its sole eligible specialist.");
            if (government == Government.MedicalCollege)
            {
                string key = rules.Technologies.First(p => p.Value.Requires.Length == 0).Key;
                nation.Research.Funded.Add(key);
                Check(MathF.Abs(game.ResearchRate(0, key) - 1.30f) < .0001f,
                    "Clinical Trials and the Medical College pair should provide 30% extra research per scholar.");
            }
        }
        var contest = WithGovernment(rules, Government.ArcherBrotherhood);
        var guild = contest.State.Nations[0];
        var challenger = contest.State.Citizens.Values.Last(c => c.Nation == 0 && c.Id != guild.Leader!.Citizen);
        challenger.Experience = 50;
        guild.Leader = guild.Leader! with { NextDay = contest.Day };
        contest.ReviewLeadership();
        Check(guild.Leader.Citizen == challenger.Id, "The most experienced challenger should be champion.");
    }

    private static void ExerciseConstruction(Balance rules)
    {
        float Progress(params NationTrait[] traits)
        {
            var sim = WithGovernment(rules, Government.BakersGuild, traits);
            var project = sim.State.Nations[0].Capital + new Point(12, 1);
            Check(sim.Place(0, BuildingKind.Farm, project, out _), "Cannot start specialty farm test.");
            var farm = sim.State.Buildings.Values.Last();
            var crew = sim.State.Citizens.Values.Where(c => sim.CanOrder(c, 0))
                .Take(rules.Buildings[BuildingKind.Farm].Builders).Select(c => c.Id).ToArray();
            Check(sim.OrderConstruction(0, crew, farm.Id) == crew.Length, "Farm crew failed to start.");
            for (int i = 0; i < rules.TickRate * 12; i++) sim.Advance();
            return farm.Progress;
        }
        float standard = Progress();
        float specialist = Progress(NationTrait.DawnOvens);
        Check(standard > 0 && specialist < 1 && MathF.Abs(specialist / standard - 1.16f) < .001f,
            "Dawn Ovens should accelerate farm construction by 16% in a live campaign.");
    }

    private static void Succession(Balance rules, NationProfile[] group)
    {
        var campaign = Simulation.New(rules, 42, group);
        var offices = campaign.State.Nations.Select(nation => nation.Leader!).ToArray();
        foreach (var nation in campaign.State.Nations)
        {
            var profile = group[nation.Id];
            var office = offices[nation.Id];
            int term = rules.Nations.Governments[profile.Government].TermDays;
            Check(nation.Profile!.Government == profile.Government && nation.Profile.Traits.SequenceEqual(profile.Traits) &&
                office.NextDay == (term == 0 ? 0 : 1 + term) && campaign.State.Citizens[office.Citizen].Adult &&
                !string.IsNullOrWhiteSpace(office.Name), $"{profile.Government} needs a named adult leader with the configured term.");
            if (term == 0) campaign.State.Citizens[office.Citizen].Health = 0;
        }
        campaign.State.Tick = (long)((Math.Max(1, offices.Max(office => office.NextDay)) - 1) * rules.TickRate * rules.SecondsPerDay);
        string before = campaign.Save();
        var reloaded = Simulation.Load(rules, before);
        Check(reloaded.Save() == before, "Government profiles and offices must survive a save round-trip.");
        campaign.ReviewLeadership();
        reloaded.ReviewLeadership();
        foreach (var nation in campaign.State.Nations)
        {
            Check(nation.Leader is { Sequence: 2 } office && office.Citizen != offices[nation.Id].Citizen &&
                (office.NextDay == 0 || office.NextDay > campaign.Day), $"{nation.Profile!.Government} succession failed.");
        }
        Check(campaign.Save() == reloaded.Save(), "Election or succession diverged on reload.");
    }
}
