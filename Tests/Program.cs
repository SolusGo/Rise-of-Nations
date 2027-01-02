using Sovereign.Core;

if (args is ["--seat-programmes" or "--seat" or "--seat-collections" or "--seat-guild-payroll" or "--seat-fleet" or "--seat-briefings" or "--seat-guild-years" or "--seat-architects" or "--seat-hold" or "--seat-highlands-campaigns" or "--seat-frontier-campaigns" or "--seat-ministry-campaigns" or "--seat-commons-campaigns" or "--seat-records" or "--seat-registry" or "--seat-handovers" or "--seat-community-cases" or "--seat-ballot-cases" or "--seat-ballot-campaigns" or "--seat-civic-cases" or "--seat-district-campaigns" or "--seat-districts" or "--seat-payroll" or "--seat-recovery" or "--seat-payroll-rules" or "--seat-fiscal-ai" or "--seat-elective" or "--seat-court-campaigns" or "--seat-standard" or "--seat-votive" or "--seat-house" or "--seat-palace" or "--seat-patrician" or "--seat-prerogative" or "--seat-regency" or "--seat-dynastic" or "--seat-audit" or "--seat-transfer" or "--seat-crisis" or "--seat-coalitions" or "--seat-envoys" or "--seat-endurance" or "--seat-generations" or "--seat-evolution" or "--seat-legacy" or "--seat-tasks" or "--seat-executive" or "--seat-attention" or "--seat-republic" or "--seat-royal" or "--seat-dynasty" or "--seat-absurd" or "--seat-season" or "--seat-hobby" or "--seat-personal-track" or "--seat-experiment" or "--seat-internet" or "--seat-persona" or "--seat-origin" or "--seat-characters" or "--seat-future" or "--seat-realm" or "--seat-fantasy" or "--seat-stellar" or "--seat-utopia" or "--seat-dystopia" or "--seat-revolution" or "--seat-maritime" or "--seat-ecology" or "--seat-nomad" or "--seat-exile" or "--seat-secret" or "--seat-outlaw" or "--seat-entertainment" or "--seat-hospitality" or "--seat-culinary" or "--seat-media" or "--seat-league" or "--seat-arts" or "--seat-games" or "--seat-gaming" or "--seat-network" or "--seat-athletics" or "--seat-sports" or "--seat-transit" or "--seat-workshop" or "--seat-works" or "--seat-harvest" or "--seat-education" or "--seat-agrarian" or "--seat-health" or "--seat-exam" or "--seat-science" or "--seat-finance" or "--seat-laboratory" or "--seat-commerce" or "--seat-enterprise" or "--seat-venture" or "--seat-defence" or "--seat-faith" or "--seat-legion" or "--seat-synod" or "--seat-feudal" or "--seat-kin" or "--seat-collective" or "--seat-mandate" or "--seat-corporate" or "--seat-leadership" or "--seat-matrix" or "--seat-branches" or "--seat-projects" or "--seat-adventure" or "--seat-competition" or "--seat-events" or "--seat-coverage", ..])
{
    if(args is [_, "--trace-decisions", string numbers])
        Simulation.TraceGovernments=numbers.Split(',').Select(int.Parse).ToHashSet();
    var seatBalance = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    if (args[0]=="--seat-programmes") Simulation.CheckProgrammes(seatBalance);
    else if (args[0] is "--seat-endurance" or "--seat-generations") SeatEnduranceChecks.Run(seatBalance,args[0]=="--seat-generations");
    else if (args[0] == "--seat-briefings") Simulation.CheckOfficeBriefings(seatBalance);
    else if (args[0] == "--seat-guild-years") Simulation.CheckCourtCampaigns(seatBalance,191,20,17200,4);
    else if (args[0] == "--seat-collections") Simulation.CheckCollections(seatBalance);
    else if (args[0] == "--seat-guild-payroll") Simulation.CheckGuildPayroll(seatBalance);
    else if (args[0] == "--seat-fleet") Simulation.CheckProvingGround(seatBalance);
    else if (args[0] == "--seat-architects") Simulation.CheckArchitects(seatBalance);
    else if (args[0] == "--seat-hold") Simulation.CheckHold(seatBalance);
    else if (args[0] == "--seat-highlands-campaigns") Simulation.CheckHighlandCampaigns(seatBalance);
    else if (args[0] == "--seat-frontier-campaigns") Simulation.CheckFrontierCampaigns(seatBalance);
    else if (args[0] == "--seat-districts") Simulation.CheckDistricts(seatBalance);
    else if (args[0] == "--seat-district-campaigns") Simulation.CheckDistrictCampaigns(seatBalance);
    else if (args[0] == "--seat-civic-cases") Simulation.CheckCivicCases(seatBalance);
    else if (args[0] == "--seat-ballot-campaigns") Simulation.CheckBallotCampaigns(seatBalance);
    else if (args[0] == "--seat-ballot-cases") Simulation.CheckBallotCases(seatBalance);
    else if (args[0] == "--seat-community-cases") Simulation.CheckCommunityCases(seatBalance);
    else if (args[0] == "--seat-ministry-campaigns") Simulation.CheckMinistryCampaigns(seatBalance);
    else if (args[0] == "--seat-commons-campaigns") Simulation.CheckCommonsCampaigns(seatBalance);
    else if (args[0] == "--seat-records") Simulation.CheckOfficeRecords(seatBalance);
    else if (args[0] == "--seat-registry") Simulation.CheckImperialDocket(seatBalance);
    else if (args[0] == "--seat-handovers") Simulation.CheckHandovers(seatBalance);
    else if (args[0] == "--seat-crisis") Simulation.CheckSeatCrises(seatBalance);
    else if (args[0] == "--seat-coalitions") SeatCoalitionChecks.Run(seatBalance);
    else if (args[0] == "--seat-elective") SeatElectiveChecks.Run(seatBalance);
    else if (args[0] == "--seat-court-campaigns") Simulation.CheckCourtCampaigns(seatBalance);
    else if (args[0] == "--seat-standard") SeatStandardChecks.Run(seatBalance);
    else if (args[0] == "--seat-votive") SeatVotiveChecks.Run(seatBalance);
    else if (args[0] == "--seat-house") SeatHouseChecks.Run(seatBalance);
    else if (args[0] == "--seat-palace") SeatPalaceChecks.Run(seatBalance);
    else if (args[0] == "--seat-patrician") SeatPatricianChecks.Run(seatBalance);
    else if (args[0] == "--seat-prerogative") SeatPrerogativeChecks.Run(seatBalance);
    else if (args[0] == "--seat-regency") SeatRegencyChecks.Run(seatBalance);
    else if (args[0] == "--seat-dynastic") SeatDynasticChecks.Run(seatBalance);
    else if (args[0] == "--seat-fiscal-ai") Simulation.CheckFiscalAi(seatBalance);
    else if (args[0] == "--seat-recovery") Simulation.CheckPayRecovery(seatBalance);
    else if (args[0] == "--seat-payroll-rules") Simulation.CheckPayrollRules(seatBalance);
    else if (args[0] == "--seat-payroll") Simulation.CheckPayrollCampaigns(seatBalance);
    else if (args[0] == "--seat-audit") Simulation.CheckSeatCampaigns(seatBalance);
    else if (args[0] == "--seat-transfer") Simulation.CheckSeatTransfers(seatBalance);
    else if (args[0] == "--seat-envoys") Simulation.CheckEnvoys(seatBalance);
    else if (args[0] == "--seat-leadership") SeatLeadershipChecks.Run(seatBalance);
    else if(args[0] == "--seat-corporate") Simulation.CheckCorporate(seatBalance);
    else if(args[0] == "--seat-mandate") SeatMandateChecks.Run(seatBalance);
    else if(args[0] == "--seat-collective") SeatCollectiveChecks.Run(seatBalance);
    else if(args[0] == "--seat-kin") SeatKinChecks.Run(seatBalance);
    else if(args[0] == "--seat-feudal") SeatFeudalChecks.Run(seatBalance);
    else if(args[0] == "--seat-synod") SeatSynodChecks.Run(seatBalance);
    else if(args[0] == "--seat-legion") SeatLegionChecks.Run(seatBalance);
    else if(args[0] == "--seat-faith") SeatFaithChecks.Run(seatBalance);
    else if(args[0] == "--seat-defence") SeatDefenceChecks.Run(seatBalance);
    else if(args[0] == "--seat-venture") SeatVentureChecks.Run(seatBalance);
    else if(args[0] == "--seat-enterprise") SeatEnterpriseChecks.Run(seatBalance);
    else if(args[0] == "--seat-commerce") SeatCommerceChecks.Run(seatBalance);
    else if(args[0] == "--seat-laboratory") SeatLaboratoryChecks.Run(seatBalance);
    else if(args[0] == "--seat-finance") SeatFinanceChecks.Run(seatBalance);
    else if(args[0] == "--seat-science") SeatScienceChecks.Run(seatBalance);
    else if(args[0] == "--seat-exam") SeatExamChecks.Run(seatBalance);
    else if(args[0] == "--seat-health") SeatHealthChecks.Run(seatBalance);
    else if(args[0] == "--seat-agrarian") SeatAgrarianChecks.Run(seatBalance);
    else if(args[0] == "--seat-education") SeatEducationChecks.Run(seatBalance);
    else if(args[0] == "--seat-harvest") SeatHarvestChecks.Run(seatBalance);
    else if(args[0] == "--seat-works") SeatWorksChecks.Run(seatBalance);
    else if(args[0] == "--seat-workshop") SeatWorkshopChecks.Run(seatBalance);
    else if(args[0] == "--seat-transit") SeatTransitChecks.Run(seatBalance);
    else if(args[0] == "--seat-sports") SeatSportsChecks.Run(seatBalance);
    else if(args[0] == "--seat-athletics") SeatAthleticsChecks.Run(seatBalance);
    else if(args[0] == "--seat-network") SeatNetworkChecks.Run(seatBalance);
    else if(args[0] == "--seat-gaming") SeatGamingChecks.Run(seatBalance);
    else if(args[0] == "--seat-games") SeatGamesChecks.Run(seatBalance);
    else if(args[0] == "--seat-arts") SeatArtsChecks.Run(seatBalance);
    else if(args[0] == "--seat-league") SeatLeagueChecks.Run(seatBalance);
    else if(args[0] == "--seat-media") SeatMediaChecks.Run(seatBalance);
    else if(args[0] == "--seat-culinary") SeatCulinaryChecks.Run(seatBalance);
    else if(args[0] == "--seat-hospitality") SeatHospitalityChecks.Run(seatBalance);
    else if(args[0] == "--seat-entertainment") SeatEntertainmentChecks.Run(seatBalance);
    else if(args[0] == "--seat-outlaw") SeatOutlawChecks.Run(seatBalance);
    else if(args[0] == "--seat-secret") SeatSecretChecks.Run(seatBalance);
    else if(args[0] == "--seat-exile") SeatExileChecks.Run(seatBalance);
    else if(args[0] == "--seat-nomad") SeatNomadChecks.Run(seatBalance);
    else if(args[0] == "--seat-ecology") SeatEcologyChecks.Run(seatBalance);
    else if(args[0] == "--seat-maritime") SeatMaritimeChecks.Run(seatBalance);
    else if(args[0] == "--seat-revolution") SeatRevolutionChecks.Run(seatBalance);
    else if(args[0] == "--seat-dystopia") SeatDystopiaChecks.Run(seatBalance);
    else if(args[0] == "--seat-utopia") SeatUtopiaChecks.Run(seatBalance);
    else if(args[0] == "--seat-stellar") SeatStellarChecks.Run(seatBalance);
    else if(args[0] == "--seat-fantasy") SeatFantasyChecks.Run(seatBalance);
    else if(args[0] == "--seat-realm") SeatRealmChecks.Run(seatBalance);
    else if(args[0] == "--seat-future") SeatFutureChecks.Run(seatBalance);
    else if(args[0] == "--seat-characters") SeatCharactersChecks.Run(seatBalance);
    else if(args[0] == "--seat-origin") SeatOriginChecks.Run(seatBalance);
    else if(args[0] == "--seat-persona") SeatPersonaChecks.Run(seatBalance);
    else if(args[0] == "--seat-internet") SeatInternetChecks.Run(seatBalance);
    else if(args[0] == "--seat-experiment") SeatExperimentChecks.Run(seatBalance);
    else if(args[0] == "--seat-personal-track") SeatPersonalTrackChecks.Run(seatBalance);
    else if(args[0] == "--seat-hobby") SeatHobbyChecks.Run(seatBalance);
    else if(args[0] == "--seat-season") SeatSeasonChecks.Run(seatBalance);
    else if(args[0] == "--seat-absurd") SeatAbsurdChecks.Run(seatBalance);
    else if(args[0] == "--seat-dynasty") SeatDynastyChecks.Run(seatBalance);
    else if(args[0] == "--seat-royal") SeatRoyalChecks.Run(seatBalance);
    else if(args[0] == "--seat-republic") SeatRepublicChecks.Run(seatBalance);
    else if(args[0] == "--seat-attention") SeatAttentionChecks.Run(seatBalance);
    else if(args[0] == "--seat-executive") SeatExecutiveChecks.Run(seatBalance);
    else if(args[0] == "--seat-tasks") SeatTasksChecks.Run(seatBalance);
    else if(args[0] == "--seat-legacy") SeatLegacyChecks.Run(seatBalance);
    else if(args[0] == "--seat-evolution") SeatEvolutionChecks.Run(seatBalance);
    else if(args[0] == "--seat-events") SeatEventsChecks.Run(seatBalance);
    else if(args[0] == "--seat-competition") SeatCompetitionChecks.Run(seatBalance);
    else if(args[0] == "--seat-adventure") SeatAdventureChecks.Run(seatBalance);
    else if(args[0] == "--seat-projects") SeatProjectChecks.Run(seatBalance);
    else if(args[0] == "--seat-branches") SeatChecks.Branches(seatBalance);
    else if(args[0] == "--seat-matrix") SeatMatrix.Run(seatBalance);
    else SeatChecks.Run(seatBalance, args[0] == "--seat-coverage");
    if(Simulation.TraceGovernments!=null)Console.WriteLine("TRACE OK "+args[0]);
    return;
}

if(args is ["--field-soak" or "--field-balance" or "--demolition" or "--construction" or "--rallies" or "--forestry", ..])
{
    var balance=Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"nations.json")));
    if(args[0]=="--forestry") ForestryChecks.Run(balance);
    else if(args[0]=="--rallies")RallyChecks.Run(balance);
    else if(args[0]=="--construction")ConstructionChecks.Run(balance);
    else if(args[0]=="--demolition")Simulation.VerifyDemolition(balance);
    else if(args[0]=="--field-balance")Simulation.VerifyFieldBalance(balance);
    else Simulation.VerifyFieldSoak(balance,args.Length>1?int.Parse(args[1]):26);
    return;
}

if (args is ["--field-weapons" or "--field-command" or "--pacing-checks" or "--pacing" or "--battlefield" or "--battle-sustain" or "--battle-scale" or "--command-edges" or "--naval-orders" or "--command-memory" or "--tactical-bench" or "--tactical" or "--workplaces" or "--charts" or "--ai-levies" or "--levies" or "--food-field" or "--food-openings" or "--food-wild" or "--food-industry" or "--food-husbandry" or "--food-districts" or "--food-profile" or "--food" or "--food-campaigns", ..])
{
    var foodBalance = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"nations.json")));
    switch(args[0])
    {
        case "--field-weapons": Simulation.VerifyFieldWeapons(foodBalance); break;
        case "--field-command": Simulation.VerifyFieldCommand(foodBalance); break;
        case "--pacing-checks": PacingTrial.CheckPacing(foodBalance); break;
        case "--pacing": PacingTrial.Run(foodBalance,args); break;
        case "--battlefield": Simulation.VerifyBattlefield(foodBalance); break;
        case "--battle-scale": Simulation.ScaleBattlefield(foodBalance); break;
        case "--battle-sustain": Simulation.ScaleBattlefield(foodBalance,60); break;
        case "--command-edges": CommandEdgeChecks.Run(foodBalance); break;
        case "--naval-orders": NavalOrderChecks.Run(foodBalance); break;
        case "--command-memory": CommandMemoryChecks.Run(foodBalance); break;
        case "--tactical-bench": TacticalChecks.Benchmark(foodBalance); break;
        case "--tactical": TacticalChecks.Run(foodBalance); break;
        case "--charts": ChartChecks.Run(foodBalance); break;
        case "--workplaces": WorkplaceChecks.Run(foodBalance); break;
        case "--ai-levies": TimelessLevyChecks.Run(foodBalance); break;
        case "--levies": LevyChecks.Run(foodBalance); break;
        case "--food-field": FieldFoodChecks.Run(foodBalance); Simulation.VerifyCompanyRoutes(foodBalance,true); break;
        case "--food-openings": FoodOpenings.Run(foodBalance); break;
        case "--food-wild": WildChecks.Run(foodBalance); break;
        case "--food-industry": IndustryChecks.Run(foodBalance); break;
        case "--food-profile": FoodLoadChecks.Run(foodBalance,int.Parse(args[1])); break;
        case "--food-districts": HusbandryDistrictChecks.Run(foodBalance); break;
        case "--food-husbandry": HusbandryChecks.Run(foodBalance); break;
        default: FoodChecks.Run(foodBalance,args); break;
    }
    return;
}

if (args.Length>0 && args[0].StartsWith("--ages-",StringComparison.Ordinal))
{
    AgesChecks.Run(args, Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"nations.json"))));
    return;
}

if (args is ["--political-transition"])
{
    Simulation.VerifyPoliticalTransition(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--naval-relief"])
{
    Simulation.VerifyNavalRelief(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--rail-weather"])
{
    Simulation.VerifyRailWeather(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--town-governments"])
{
    MiningTownChecks.CompareGovernments(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--expanded-worlds"])
{
    ExpandedWorldChecks.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--presets"])
{
    PresetChecks.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--governments"])
{
    GovernmentChecks.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--inspect-load", string sourceFile, string personId])
{
    var data = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    Simulation.LoadCheckpoint(data, sourceFile).ReportDelivery(int.Parse(personId));
    return;
}

if (args is ["--profile-capture" or "--profile-writer", string source])
{
    var data = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    var sim = Simulation.LoadCheckpoint(data, source);
    CampaignSnapshot.Prepare();
    bool writer = args[0] == "--profile-writer";
    var times = new double[11];
    var assembleMs = new double[times.Length];
    var allocated = new long[times.Length];
    GameState Copy(int i)
    {
        long before = GC.GetAllocatedBytesForCurrentThread();
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        var deferred = writer ? CampaignSnapshot.CaptureForWrite(sim.State) : null;
        var copy = writer ? null : CampaignSnapshot.Capture(sim.State);
        times[i] = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        allocated[i] = GC.GetAllocatedBytesForCurrentThread() - before;
        if (deferred is null) return copy!;
        long assembly = System.Diagnostics.Stopwatch.GetTimestamp();
        var detached = deferred.Value;
        assembleMs[i] = System.Diagnostics.Stopwatch.GetElapsedTime(assembly).TotalMilliseconds;
        return detached;
    }
    // Warm up generated methods. Let normal collections occur during the measured passes.
    for (int i = 0; i < 3; i++) GC.KeepAlive(Copy(0));
    var counts = Enumerable.Range(0, 3).Select(GC.CollectionCount).ToArray();
    for (int i = 0; i < times.Length - 1; i++) GC.KeepAlive(Copy(i));
    var detached = Copy(times.Length - 1);
    var report = System.Text.Json.JsonSerializer.Serialize(new {
        sim.Day, sim.Tick, times, allocated, assembleMs, collections = counts.Select((c, i) => GC.CollectionCount(i) - c),
        citizens = sim.State.Citizens.Count, biographies = sim.State.CitizenArchive.Count, atlas = sim.State.Atlas.Count
    });
    // Legacy input can change during migration. Compare the captured tick to
    // the live post-load state, even after taking another simulation step.
    using var expected = new MemoryStream();
    using (var zip = new System.IO.Compression.GZipStream(expected, System.IO.Compression.CompressionLevel.Fastest, leaveOpen: true))
        System.Text.Json.JsonSerializer.Serialize(zip, sim.State, Balance.Json);
    expected.Position = 0;
    sim.Advance();
    using var originalBytes = new System.IO.Compression.GZipStream(expected, System.IO.Compression.CompressionMode.Decompress);
    if (!CheckpointFile.Matches(originalBytes, detached))
        throw new InvalidDataException("The saved tick changed after advancing.");
    Console.WriteLine(report);
    return;
}

if (args is ["--archive-slot-check", string archive])
{
    var archiveRules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    var original = Simulation.LoadCheckpoint(archiveRules, archive);
    var campaign = Guid.NewGuid();
    string root = Path.Combine(Path.GetTempPath(), "Sovereign-archive-" + campaign.ToString("N"));
    var library = new CampaignSaves(root);
    try
    {
        string expected = archive;
        if (CheckpointFile.LegacyVersion(archive) is int legacy)
        {
            if (original.State.Version != Simulation.SaveVersion)
                throw new InvalidDataException("Legacy archive was not upgraded.");
            Directory.CreateDirectory(root);
            expected = Path.Combine(root, "migrated.json.gz");
            CheckpointFile.Write(expected, original.State, compressed: true);
            Console.WriteLine($"Archive v{legacy} migrated to v{original.State.Version} before capture.");
        }
        long allocated = GC.GetTotalAllocatedBytes(true);
        var timer = System.Diagnostics.Stopwatch.StartNew();
        var capture = library.Capture(original, campaign, "Archive check", SaveSlotKind.Quick, 0, [4, 9, 2]);
        long captureMs = timer.ElapsedMilliseconds;
        var written = library.WriteMeasured(capture);
        long savedMs = timer.ElapsedMilliseconds;
        long bytes = new FileInfo(Path.Combine(root, $"{written.Slot.Id:N}.save")).Length;
        var restart = new CampaignSaves(root);
        var listed = restart.List(archiveRules).Single().Slot;
        long listedMs = timer.ElapsedMilliseconds;
        var restored = restart.Load(archiveRules, written.Slot.Id);
        long loadedMs = timer.ElapsedMilliseconds;
        Console.WriteLine($"Day {original.Day}, {bytes} bytes. Capture {captureMs} ms, write {savedMs - captureMs} ms, " +
            $"cold list {listedMs - savedMs} ms, load {loadedMs - listedMs} ms, " +
            $"allocated {(GC.GetTotalAllocatedBytes(true) - allocated) / 1048576} MiB.");
        if (listed?.Name != "Archive check" || listed.Campaign != campaign || restored.Recovered ||
            listed.Thumbnail is not [4, 9, 2] || restored.World.Tick != original.Tick ||
            !CheckpointFile.Matches(expected, restored.World.State))
            throw new InvalidDataException("Campaign library changed an archived world or its slot.");
        Console.WriteLine("Fresh library discovered and loaded the exact archived state.");
    }
    finally
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
    return;
}

if (args is ["--compare-checkpoints", string reference, string candidate])
{
    var comparisonRules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    string prior = Simulation.LoadCheckpoint(comparisonRules, reference).Save();
    string current = Simulation.LoadCheckpoint(comparisonRules, candidate).Save();
    if (prior != current)
    {
        int first = 0;
        while (first < Math.Min(prior.Length, current.Length) && prior[first] == current[first]) first++;
        throw new InvalidDataException($"Gameplay differs at normalised character {first}.");
    }
    Console.WriteLine($"All {prior.Length} characters of the two migrated states match.");
    return;
}

if (args is ["--industrial-replay", string islandMarket])
{
    var technologyRules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    Simulation.Load(technologyRules, File.ReadAllText(islandMarket)).VerifyIslandResearch();
    return;
}

if (args.Contains("--supply-merge"))
{
    Simulation.VerifySupplyMerge(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--export-opening"])
{
    Simulation.ObserveExportOpening(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), 19, 800, MapSize.Standard, true, verify: true);
    return;
}

if (args is ["--export-replay", string exportFile, string endDay])
{
    Simulation.ObserveExportOpening(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), 0, int.Parse(endDay),
        MapSize.Standard, true, false, exportFile);
    return;
}

if (args is ["--observe-exports", string exportSeed, string exportDays, string exportSize, string fogMode, ..] && args.Length is 5 or 7)
{
    Simulation.ObserveExportOpening(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), int.Parse(exportSeed),
        int.Parse(exportDays), Enum.Parse<MapSize>(exportSize), bool.Parse(fogMode), false,
        args.Length == 7 ? args[5] : null, args.Length == 7 ? int.Parse(args[6]) : 0);
    return;
}

if (args is ["--industrial-opening"])
{
    Simulation.ObserveIndustry(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), 2, 550, verify: true);
    return;
}

if (args is ["--observe-industry", string industrySeed, string dayLimit])
{
    Simulation.ObserveIndustry(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), int.Parse(industrySeed), int.Parse(dayLimit));
    return;
}

if (args.Contains("--station-links"))
{
    Simulation.VerifyIndustrialFuel(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), player: true);
    return;
}

if (args.Contains("--industrial-fuel"))
{
    Simulation.VerifyIndustrialFuel(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--research-freight"))
{
    Simulation.VerifyResearchFreight(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--grain-partners"))
{
    Simulation.VerifyGrainPartners(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--campaign-access", string sourceFolder])
{
    CampaignStory.CheckFreightAccess(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), sourceFolder);
    return;
}

if (args is ["--campaign-overrides", string storyFolder])
{
    ManualCampaign.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), storyFolder);
    return;
}

if (args is ["--opening-crew"])
{
    Simulation.VerifyOpeningCrew(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--mining-town", ..] && args.Length <= 2)
{
    MiningTownChecks.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), args.Length == 2 ? args[1] : null);
    return;
}

if (args is ["--campaign-story", string folder])
{
    CampaignStory.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), folder);
    return;
}

if (args is ["--route-study"])
{
    var routeStudyRules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    Simulation.New(routeStudyRules, 42).CompareRoutes();
    return;
}

if (args is ["--isolation-check", string checkpoint])
{
    using var stream = Simulation.OpenCheckpointStream(checkpoint);
    using var reader = new StreamReader(stream);
    IsolationCheck.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), reader.ReadToEnd());
    return;
}

if (args.Contains("--administration-soak"))
{
    AdministrationChecks.Soak(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), args.Contains("--transfer"));
    return;
}

if (args.Contains("--observe-recovery"))
{
    Simulation.ObserveRecovery(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--weather-shelter"))
{
    Simulation.VerifyWeatherShelter(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--generations"))
{
    var legacyRules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    Simulation.VerifyLocalTransition(legacyRules);
    Simulation.VerifyFamilyCrossings(legacyRules, generations: true);
    return;
}

if (args.Contains("--rail-investment"))
{
    Simulation.VerifyRailInvestment(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--mobile-siege"))
{
    Simulation.VerifyMobileSiege(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--company-routes"))
{
    Simulation.VerifyCompanyRoutes(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--capital-recovery"))
{
    Simulation.VerifyCapitalRecovery(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--review-borders", string worldFile])
{
    var borderRules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    Simulation.ReviewArchivedBorders(borderRules, worldFile);
    return;
}

if (args.Contains("--observe-coalitions"))
{
    Simulation.ObserveCoalitions(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--allied-relief"))
{
    Simulation.VerifyAlliedRelief(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--coalition-wars"))
{
    Simulation.VerifyCoalitionWars(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--family-crossings"))
{
    Simulation.VerifyFamilyCrossings(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--flood-relief"))
{
    LivingWorldChecks.FloodRelief(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    return;
}

if (args.Contains("--social-policy"))
{
    Simulation.VerifySocialPolicies(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--freight-routes"))
{
    var freightRules = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    Simulation.VerifyFreightCarts(freightRules);
    Simulation.VerifyFreightRoutes(freightRules);
    Simulation.VerifyStoragePriority(freightRules);
    return;
}

if (args.Contains("--administration"))
{
    AdministrationChecks.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.FirstOrDefault() == "--save-interruption")
{
    InterruptedSaveChecks.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), args);
    return;
}

if (args is ["--access-replay"])
{
    AccessReplay.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args is ["--island-replay"])
{
    IslandReplay.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.FirstOrDefault() == "--frontier-replay")
{
    if (args.Length != 2) throw new ArgumentException("Supply a directory for the six Frontier replays.");
    FrontierReplay.Run(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))), args[1]);
    return;
}

if (args.FirstOrDefault() == "--campaign")
{
    CampaignRunner.Run(args[1..]);
    return;
}

if (args.Contains("--foundations"))
{
    FoundationChecks.Run(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    return;
}

if (args.Contains("--late-campaign"))
{
    FoundationChecks.LateCampaign(Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"))));
    return;
}

if (args.Contains("--living-world"))
{
    LivingWorldChecks.Run(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
    return;
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

int[] seeds = [..Enumerable.Range(-24, 48), 42, 2412, -98, int.MinValue, int.MaxValue];
foreach (int seed in seeds)
{
    var terrain = new Terrain(seed);
    var navigation = new Navigation(terrain);
    var copy = new Terrain(seed);
    Require(terrain.Capitals.SequenceEqual(copy.Capitals) && terrain.Deposits.SequenceEqual(copy.Deposits), "Seed replay");
    for (int i = 0; i < 3; i++)
    {
        var start = terrain.Capitals[i];
        Require(terrain.Walkable(start) && terrain.Slope(start) < 0.4f, $"Capital grade {seed}/{i}");
        Require(navigation.Route(start, terrain.Capitals[(i + 1) % 3]).Count != 0, $"Capital connectivity {seed}/{i}");
        foreach (var deposit in terrain.Deposits.Skip(i * 3).Take(3))
            Require(navigation.Route(start, deposit.Position).Count != 0, $"Home deposit connectivity {seed}/{i}");
    }
}

Console.WriteLine($"Terrain: deterministic generation, viable capitals, and routes to rivals and resources across {seeds.Length} seeds.");

var balanceText = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json"));
var nationText = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json"));
var rules = Balance.Read(balanceText, nationText);
var opening = Simulation.New(rules, 42);
var standingCheck = Simulation.New(rules, 42);
var firstHall = standingCheck.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
Require(standingCheck.Standing(0) is { Status: NationStatus.Sovereign, Population: 5 }, "Opening government is sovereign");
firstHall.Health = 0;
Require(standingCheck.Standing(0) is { Status: NationStatus.Displaced, Population: 5 }, "Destroying a capital does not eliminate its people");
foreach (var citizen in standingCheck.State.Citizens.Values.Where(c => c.Nation == 0))
{
    citizen.Health = 0;
    standingCheck.State.History.Add(new HistoricalEvent(0, 1, HistoricalEventKind.Death,
        0, citizen.Id, citizen.Name, citizen.Position, "Starvation"));
}
Require(Simulation.Load(rules, standingCheck.Save()).Standing(0) is { Status: NationStatus.Extinct, LastLoss: "Starvation" },
    "A recorded terminal death is distinct from a lost capital and persists through reload");
standingCheck.State.History.RemoveAll(entry => entry.Kind == HistoricalEventKind.Death);
Require(standingCheck.Standing(0) is { Status: NationStatus.Eliminated, LastLoss: null },
    "Historical records must establish extinction");
Require(opening.State.Citizens.Count == 15 && opening.State.Nations.All(n => opening.Population(n.Id) == 5) &&
    opening.State.Citizens.Values.All(c => opening.CanOrder(c, c.Nation)), "Each nation starts with exactly five controllable workers");
var faction = opening.State.Nations[0];
float openingFood = faction.Amount(Resource.Food);
Run(opening, 42);
Require(faction.Amount(Resource.Food) < openingFood && opening.Population(0) > 5, "Food is consumed and sufficient reserves support births");
Run(opening, 80);
Require(opening.State.Citizens.Values.Any(c => c.Nation == 0 && c.Parent != 0 && c.Adult), "Children mature into workers");
int beforeHunger = opening.Population(0);
faction.Stock[(int)Resource.Food] = 0;
Run(opening, 156);
Require(opening.Population(0) < beforeHunger, "Starvation reduces population");

// Established-settlement fixture for the economic and military integration campaign.
rules.StartingCitizens = 50;
rules.StartingStock[Resource.Food] = 500;
rules.Buildings[BuildingKind.TownHall].Housing = 32;
// The rival nations are building real armies. Keep the initial economy
// and training assertions independent of the timing of their first raid.
var game = Simulation.New(rules, 2412, world: WorldSettings.Standard with { Diplomacy = true });
foreach (var neighbour in new[] { 1, 2 })
{
    var pact = game.ProposeTreaty(0, neighbour, TreatyKind.NonAggression, 32).Offer;
    Require(pact != null && game.AnswerTreaty(neighbour, pact.Id, true) == null, "Truce during recruitment");
}
int playerStrikes = 0;
var deliveries = new List<Point>();
game.Sound += (cue, point, nation) => { if (cue == GameCue.Delivery && nation == 0) deliveries.Add(point); };
game.Strike += strike => { if (strike.Nation == 0) playerStrikes++; };
Require(game.State.Citizens.Count == 150 && game.State.Buildings.Count == 3, "Equal starting population and halls");
Require(game.State.Nations.All(n => n.Amount(Resource.Food) == 500 && n.Amount(Resource.Gold) == 100 &&
    n.Amount(Resource.Wood) == 300 && n.Amount(Resource.Stone) == 200 && n.Amount(Resource.Iron) == 0), "Equal starting stock");

Building Place(BuildingKind kind, Point focus)
{
    for (int i = 0; i < 440; i++)
    {
        var p = focus + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * 2.6f);
        if (game.Place(0, kind, p, out _))
            return game.State.Buildings.Values.Last();
    }
    throw new InvalidOperationException($"No site found for {kind}. Stock: {string.Join(", ", game.State.Nations[0].Stock)}");
}

void Run(Simulation sim, float seconds)
{
    int ticks = (int)(seconds * rules.TickRate);
    for (int i = 0; i < ticks; i++) sim.Advance();
}

int[] Staff(Simulation sim, Building site)
{
    int crew = rules.Buildings[site.Kind].Builders;
    var available = sim.State.Citizens.Values.Where(c => sim.CanOrder(c, 0) && c.Workplace == 0 && c.WorkOrder != WorkerOrder.Gather)
        .OrderBy(c => c.Position.DistanceTo(site.Position)).Take(crew).Select(c => c.Id).ToArray();
    Require(available.Length == crew && sim.OrderConstruction(0, available, site.Id) == crew, $"Manual crew for {site.Kind}");
    return available;
}

var capital = game.State.Nations[0].Capital;
var farm = Place(BuildingKind.Farm, capital);
Require(game.State.Nations[0].Amount(Resource.Wood) == 300 - rules.Buildings[BuildingKind.Farm].Cost[Resource.Wood],
    "Construction charges actual resources");
Require(game.PlacementProblem(0, BuildingKind.House, farm.Position) is not null, "Footprint collision");
Require(game.PlacementProblem(0, BuildingKind.Farm, new Point(185, 185)) is not null, "Water rejection");
var road = Place(BuildingKind.Road, capital);
Require(game.Cancel(0, road.Id) && game.State.Nations[0].Amount(Resource.Stone) == 200, "Unbuilt road cancellation refunds stone");
var farm2 = Place(BuildingKind.Farm, capital);
var marketplace = Place(BuildingKind.Marketplace, capital);
var camp = Place(BuildingKind.LumberCamp, game.Terrain.Deposits[0].Position);
Run(game, 8);
Require(farm.Progress == 0 && game.Workers(farm.Id) == 0 &&
    game.State.Buildings.Values.All(b => b.Nation != 0 || b.Kind != BuildingKind.House), "Manual mode leaves sites empty and does not place housing");
game.SetConstructionAutomation(0, true);
Run(game, 8);
Require(farm.Progress == 0 && game.Workers(farm.Id) == 0, "Automation does not staff player-placed buildings");
var residentHouse = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.House);
Require(residentHouse.AutoStaffConstruction && game.Workers(residentHouse.Id) > 0, "Opt-in housing queues a civic crew");
var crew = Staff(game, farm);
game.SetConstructionAutomation(0, false);
Require(game.Workers(residentHouse.Id) == 0 && crew.All(id => game.State.Citizens[id].WorkOrder == WorkerOrder.Build),
    "Turning off automation releases only automatic builders");
float pausedHouseProgress = residentHouse.Progress;
Run(game, 3);
Require(residentHouse.Progress == pausedHouseProgress && farm.Progress > 0, "Manual crew continues while automatic house is paused");
var activeSave = Simulation.Load(rules, game.Save());
Require(!activeSave.State.Nations[0].ConstructionAutomation &&
    activeSave.State.Citizens[crew[0]].WorkOrder == WorkerOrder.Build &&
    activeSave.State.Citizens[crew[0]].Workplace == farm.Id, "Saved automation setting and manual assignment restore");
game.SetConstructionAutomation(0, true);
Staff(game, farm2);
Staff(game, marketplace);
Staff(game, camp);
Run(game, 47);
Require(farm.Complete && farm2.Complete && game.Workers(farm.Id) == 0, "Farms finish and await direct harvesting orders");
Require(crew.All(id => game.State.Citizens[id].WorkOrder == WorkerOrder.Hold), "Finished manual crews await new orders");

int[] AssignGatherers(int count, Point sourcePoint)
{
    var source = game.GatherAt(sourcePoint, 0);
    Require(source is not null, "Resource can be targeted");
    var team = game.State.Citizens.Values.Where(c => game.CanOrder(c, 0) && c.WorkOrder is WorkerOrder.Automatic or WorkerOrder.Hold && c.Workplace == 0)
        .Take(count).Select(c => c.Id).ToArray();
    Require(team.Length == count && game.OrderWorkers(0, team, sourcePoint, source) == count, "Crew accepts direct gather orders");
    return team;
}
var farmhands = AssignGatherers(8, farm.Position);
AssignGatherers(7, farm2.Position);
AssignGatherers(4, game.Terrain.Deposits[0].Position);
Run(game, 127);
var player = game.State.Nations[0];
Require(farmhands.All(id => game.State.Citizens[id].WorkOrder == WorkerOrder.Gather && game.State.Citizens[id].Workplace == 0),
    "Gathering is persistent without building employment");
Require(camp.Complete && deliveries.Any(point => point == camp.Position), "Workers deliver wood to the matching camp");
Require(player.Production[(int)Resource.Food] > 0 && player.Consumption[(int)Resource.Food] > 0, "Food is hauled and eaten");
Require(player.Production[(int)Resource.Gold] > 0 && player.Consumption[(int)Resource.Gold] > 0, "Wages, taxes and gold production");
Require(game.Beds(0) >= 56 && game.State.Citizens.Values.Count(c => c.Nation == 0) > 50,
    $"Autonomous housing and births (beds {game.Beds(0)}, citizens {game.State.Citizens.Values.Count(c => c.Nation == 0)}, food {player.Amount(Resource.Food):0}, happiness {game.Wellbeing(0):0})");
Require(game.Borders.OwnerAt(capital) == 0 && game.Borders.OwnerAt(game.State.Nations[1].Capital) == 1, "National ownership");
Console.WriteLine("Economy: manual sites, saved construction crews, opt-in housing, gathering, treasury and births.");

var barracks = Place(BuildingKind.Barracks, capital);
var mine = Place(BuildingKind.IronMine, game.Terrain.Deposits[2].Position);
var frontier = Enumerable.Range(0, 120).Select(i => capital + Point.Polar(i * MathF.Tau / 120, 46))
    .First(p => game.Borders.OwnerAt(p) == -1 && game.PlacementProblem(0, BuildingKind.Watchtower, p) is null);
Require(game.Place(0, BuildingKind.Watchtower, frontier, out _), "Construction at the frontier");
Staff(game, game.State.Buildings.Values.Last());
Staff(game, barracks);
Staff(game, mine);
Run(game, 57);
AssignGatherers(4, game.Terrain.Deposits[2].Position);
Run(game, 49);
Require(barracks.Complete && game.Workers(barracks.Id) > 0, $"Staffed barracks ({barracks.Progress:P0}, {game.Workers(barracks.Id)} workers)");
Require(mine.Complete && player.Amount(Resource.Iron) >= 5,
    $"Miners produce and haul iron (construction {mine.Progress:P0}, stock {player.Amount(Resource.Iron):0.0})");
Require(game.Borders.OwnerAt(frontier) == 0, "Completed frontier buildings claim new territory");
int before = game.State.Citizens.Count;
Require(game.Recruit(0, barracks.Id, UnitKind.Scout) is null, "Queues a recruit");
var recruit = game.State.Citizens[barracks.Queue[0].Citizen];
Require(recruit.Reserved && recruit.Workplace == 0 && game.State.Citizens.Count == before, "Recruit leaves civilian employment");
Require(game.Recruit(0, barracks.Id, UnitKind.Infantry) is null, "Infantry spends iron");
Require(game.Recruit(0, barracks.Id, UnitKind.Archer) is null, "Archer spends wood");
Require(game.Recruit(0, barracks.Id, UnitKind.FlagBearer) is null, "Queues a Flag Bearer at the barracks");
Run(game, 64);
Require(recruit.Unit == UnitKind.Scout && !recruit.Reserved, "Training converts the same citizen");
Require(game.State.History.Where(e => e.Nation == 0 && e.Kind == HistoricalEventKind.Enlistment)
    .Select(e => e.Cause).Distinct().Count() == 4, $"All four military units complete training ({barracks.Queue.Count} still in queue)");
if (!game.MayFight(0, 1)) Require(game.DeclareWar(0, 1, "Border dispute", true) == null, "Begin the combat phase");
var rival = game.State.Citizens.Values.First(c => c.Nation == 1 && c.Health > 0);
Require(game.Command(0, [recruit.Id], Order.AttackMove, rival.Position, Formation.Wedge) == 1, "Military command accepted");
Run(game, 49);
Require(playerStrikes > 0 || recruit.Health <= 0, "Combat makes contact");
Require(game.State.Nations.Skip(1).All(n => game.State.Buildings.Values.Count(b => b.Nation == n.Id && b.Complete) > 4), "Both AIs develop");
Require(game.State.Citizens.Values.Any(c => c.Nation != 0 && c.Unit is not null), "AI recruitment on day " + game.Day + ": " +
    string.Join("; ", game.State.Nations.Skip(1).Select(nation => $"{nation.Name} food {nation.Amount(Resource.Food):0}, " +
        $"gold {nation.Amount(Resource.Gold):0}, population {game.Population(nation.Id)}, goal {nation.Strategy?.Goal}, " +
        string.Join(", ", game.State.Buildings.Values.Where(site => site.Nation == nation.Id).Select(site =>
            $"{site.Kind} {site.Progress:P0} ({game.Workers(site.Id)} workers, {site.Queue.Count} in training)")))));

string saved = game.Save();
var resumed = Simulation.Load(rules, saved);
Require(resumed.Save() == saved, "Save/load round-trip restores all state");
Run(game, 24);
Run(resumed, 24);
Require(resumed.Save() == game.Save(), "Deterministic continuation after load");
Console.WriteLine("Territory, military and rivals: frontier expansion, four unit classes, automatic combat, and deterministic save continuation.");
LivingWorldChecks.Run(balanceText, nationText);

var charter = rules.Nations.Defaults[0] with { Government = Government.Charter, Traits = [] };
var builders = charter with { Name = "Lantern Republic", Government = Government.Monarchy, Traits = [NationTrait.Artisans, NationTrait.Granaries] };
var standard = Simulation.New(rules, 42, [charter, rules.Nations.Defaults[1], rules.Nations.Defaults[2]]);
var tailored = Simulation.New(rules, 42, [builders, rules.Nations.Defaults[1], rules.Nations.Defaults[2]]);
Require(tailored.State.Nations[0].Name == builders.Name && standard.State.Nations[0].Name == charter.Name, "Independent nation profiles");
Require(tailored.Storage(0, Resource.Wood) > standard.Storage(0, Resource.Wood), "The storage trait increases actual capacity");
tailored.SetTax(0, 1);
standard.SetTax(0, 1);
Require(tailored.State.Nations[0].Tax == 0.50f && standard.State.Nations[0].Tax == 0.40f, "Government ceilings constrain tax collection");
var project = tailored.State.Nations[0].Capital + new Point(12, 1);
Require(standard.Place(0, BuildingKind.Farm, project, out _) && tailored.Place(0, BuildingKind.Farm, project, out _), "Compare identical projects");
Staff(standard, standard.State.Buildings.Values.Last());
Staff(tailored, tailored.State.Buildings.Values.Last());
Run(standard, 12);
Run(tailored, 12);
Require(tailored.State.Buildings.Values.First(b => b.Kind == BuildingKind.Farm && b.Nation == 0).Progress >
    standard.State.Buildings.Values.First(b => b.Kind == BuildingKind.Farm && b.Nation == 0).Progress,
    "Government and traits change worker construction speed");

var legacySave = System.Text.Json.Nodes.JsonNode.Parse(standard.Save())!.AsObject();
legacySave["Version"] = 1;
foreach (var nation in legacySave["Nations"]!.AsArray())
    nation!.AsObject().Remove("Profile");
var migrated = Simulation.Load(rules, legacySave.ToJsonString());
Require(migrated.State.Version == Simulation.SaveVersion && migrated.State.Nations.All(n => n.Profile is { Government: Government.Charter, Traits.Length: 0 }) &&
    migrated.Tick == standard.Tick, "Version 1 campaigns reopen with neutral rules");
Console.WriteLine("Nation policies: custom governments and traits change real taxes, storage and construction. Version 1 campaigns migrate.");
var successor = tailored.State.Citizens.Values.First(c => c.Nation == 0 && c.Id != tailored.State.Nations[0].Leader!.Citizen);
var lateKing = tailored.State.Nations[0].Leader!;
successor.Parent = lateKing.Citizen;
tailored.State.Citizens[lateKing.Citizen].Health = 0;
tailored.ReviewLeadership();
Require(tailored.State.Nations[0].Leader?.Citizen == successor.Id, "Hereditary succession chooses the heir");
var electoral = Simulation.New(rules, 42, [charter with { Government = Government.Commonwealth }, rules.Nations.Defaults[1], rules.Nations.Defaults[2]]);
var firstTerm = electoral.State.Nations[0].Leader!;
electoral.State.Tick = (long)(firstTerm.NextDay * rules.TickRate * rules.SecondsPerDay);
electoral.ReviewLeadership();
Require(electoral.State.Nations[0].Leader is { Sequence: 2 } elected && elected.Citizen != firstTerm.Citizen &&
    elected.NextDay > firstTerm.NextDay, "Scheduled election seats a successor");

GovernmentChecks.Run(rules);

int[] survivors = game.State.Citizens.Values.Where(c => game.CanOrder(c, 0)).Take(2).Select(c => c.Id).ToArray();
Point resource = game.Terrain.Deposits[0].Position;
int gathering = game.OrderWorkers(0, survivors, resource, game.GatherAt(resource, 0));
int moving = survivors.Length > 0 && gathering == survivors.Length ? game.OrderWorkers(0, [survivors[0]], capital + new Point(9, 2)) : 0;
Require(survivors.Length > 0 && gathering == survivors.Length && moving == 1 &&
    game.State.Citizens[survivors[0]].WorkOrder == WorkerOrder.Hold,
    $"Right-click movement overrides gathering ({survivors.Length} available, {gathering} gathering, {moving} moving)");
game.ReleaseWorkers(0, survivors);
Require(survivors.All(id => game.State.Citizens[id].WorkOrder == WorkerOrder.Automatic), "Players can release a work crew");
Console.WriteLine("Direct worker orders deliver to a matching building and survive reload. Verified hereditary succession and regular elections.");

var roads = Simulation.New(rules, 42);
Point roadCapital = roads.State.Nations[0].Capital;
Point roadStart = roadCapital + new Point(-12, 2);
for (int i = 0; i < 5; i++)
    Require(roads.Place(0, BuildingKind.Road, roadStart + new Point(i * -Simulation.RoadSpacing, 0), out _), "Queue connected road segment");
var route = roads.State.Buildings.Values.Where(b => b.Nation == 0 && b.Kind == BuildingKind.Road).ToArray();
Require(roads.Place(0, BuildingKind.Road, roadCapital + new Point(0, -13), out _), "Queue separate road");
var separateRoad = roads.State.Buildings.Values.Last();
Run(roads, 6);
Require(route.All(b => b.Progress == 0), "Road plans await a manual crew");
var roadworker = roads.State.Citizens.Values.First(c => roads.CanOrder(c, 0));
Require(roads.RoadRoute(route[0]).Count() == 5 && roads.OrderConstruction(0, [roadworker.Id], route[0].Id) == 1,
    "One order assigns a connected road route");
Run(roads, 12);
Require(route[0].Complete && roadworker.Workplace != route[0].Id && roadworker.WorkOrder == WorkerOrder.Build,
    "Crew continues automatically after paving its first segment");
var roadReload = Simulation.Load(rules, roads.Save());
Run(roads, 34);
Run(roadReload, 34);
Require(route.All(b => b.Complete) && separateRoad.Progress == 0 && roadworker.WorkOrder == WorkerOrder.Hold,
    "Crew finishes the connected route, then waits without starting a separate road");
Require(roads.Save() == roadReload.Save(), "Active road route continues deterministically after load");
Require(roads.Place(0, BuildingKind.Road, roadStart - new Point(5 * Simulation.RoadSpacing, 0), out _), "Extend a paved route");
var roadExtension = roads.State.Buildings.Values.Last();
Require(roads.OrderConstruction(0, [roadworker.Id], route[^1].Id) == 1, "Direct from existing pavement");
roads.ReleaseWorkers(0, [roadworker.Id]);
Run(roads, 12);
Require(roadExtension.Progress == 0, "Releasing the crew stops the route order");
Console.WriteLine("Roads: connected construction, disconnected plans, paved extensions, release and save continuation.");

var routing = Simulation.New(rules, 42);
var hall = routing.State.Buildings.Values.First(b => b.Nation == 0);
Point snapDoor = routing.BuildingEntrance(hall);
Point snapped = routing.RoadSnap(0, snapDoor) ?? throw new InvalidOperationException("The town hall door did not snap to a street approach.");
Require(routing.PlacementProblem(0, BuildingKind.Road, snapped) is null && snapped.DistanceTo(snapDoor) > 1,
    "The snapped road is outside the footprint and connects to the front door");
for (int i = -12; i <= 12; i++)
{
    Point segment = hall.Position + new Point(i * Simulation.RoadSpacing, 8);
    Require(routing.Place(0, BuildingKind.Road, segment, out _), $"Create the paved route at segment {i}");
    routing.State.Buildings.Values.Last().Progress = 1;
    routing.State.Buildings.Values.Last().Level = 3;
}
routing.State.RoadRevision++;
Require(routing.EntranceLinks().Any(link => link.Building.Id == hall.Id && link.Road.Complete && link.Door == snapDoor),
    "A paved street links to the actual entrance");
Point origin = hall.Position + new Point(-25, 3), destination = hall.Position + new Point(25, 3);
var direct = routing.Navigation.Route(origin, destination);
var quicker = routing.TravelRoute(origin, destination);
Require(quicker.Any(p => Math.Abs(p.Y - (hall.Position.Y + 8)) < 0.5f) &&
    routing.TravelCost(origin, quicker) + 1 < routing.TravelCost(origin, direct),
    "A longer road route wins when it arrives sooner");
Point crossingFrom = hall.Position + new Point(-16, 3), crossingTo = hall.Position + new Point(-16, 16);
Require(routing.TravelRoute(crossingFrom, crossingTo).Count == 1, "Skip detours that do not improve travel time");
var travelers = routing.State.Citizens.Values.Where(c => routing.CanOrder(c, 0)).Take(2).ToArray();
var workerTraveler = travelers[0];
var militaryTraveler = travelers[1];
workerTraveler.Position = militaryTraveler.Position = origin;
militaryTraveler.Unit = UnitKind.Infantry;
Require(routing.OrderWorkers(0, [workerTraveler.Id], destination) == 1 &&
    routing.Command(0, [militaryTraveler.Id], Order.Move, destination, Formation.Line) == 1 &&
    travelers.All(c => c.Path.Any(p => Math.Abs(p.Y - (hall.Position.Y + 8)) < 0.5f)),
    "The normal civilian and military commands both pick pavement");
foreach (var removedSegment in routing.State.Buildings.Values.Where(b => b is { Kind: BuildingKind.Road, Complete: true }))
    removedSegment.Health = 0;
routing.State.RoadRevision++;
Run(routing, 2.25f);
Require(travelers.All(c => c.Moving && c.RouteRoadRevision == routing.State.RoadRevision &&
    c.Path.Skip(c.Waypoint).All(p => !routing.BlocksMovement(c.Nation, p))),
    "In-flight travelers adapt when pavement disappears");
Console.WriteLine("Travel: doorway snaps and links, quicker paved detours, direct routes, both unit types, and in-flight rerouting.");

var smallRules = Balance.Read(balanceText, nationText);
var settlement = Simulation.New(smallRules, 42);
Point home = settlement.State.Nations[0].Capital;
var town = settlement.State.Buildings.Values.First(b => b.Nation == 0);
town.HousingCapacity = 5;
Require(settlement.DesignateHousing(0, home + new Point(10, -13), home + new Point(24, 5)), "Designate a valid housing area");
settlement.SetConstructionAutomation(0, true);
Run(settlement, 9);
var house = settlement.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.House);
Require(settlement.State.Nations[0].HousingArea!.Value.Contains(house.Position, smallRules.Buildings[BuildingKind.House].Radius),
    "Citizen-built homes stay inside the housing area");
settlement.SetConstructionAutomation(0, false);
town.HousingCapacity = 2;
foreach (var citizen in settlement.State.Citizens.Values.Where(c => c.Nation == 0))
    citizen.Happiness = 25;
Run(settlement, 70);
Require(settlement.Population(0) == 5 && settlement.State.Citizens.Values.Any(c => c.Nation == 0 && c.SeekingHomeSince > 0) &&
    !settlement.State.History.Any(e => e.Nation == 0 && e.Kind == HistoricalEventKind.Departure),
    "Severe overcrowding without a vacancy keeps residents in the campaign and looking for housing");

var works = Simulation.New(smallRules, 42);
Point center = works.State.Nations[0].Capital;
Building Finish(BuildingKind kind, Point point)
{
    Require(works.Place(0, kind, point, out var reason), $"Place {kind}: {reason}");
    var building = works.At(point)!;
    building.Progress = 1;
    building.CropStock = smallRules.Buildings[kind].Crops;
    works.State.RoadRevision++;
    return building;
}
var plot = Finish(BuildingKind.Farm, center + new Point(12, 1));
float originalFoodStorage = works.Storage(0, Resource.Food);
float originalWoodStorage = works.Storage(0, Resource.Wood);
var farmhouse = Finish(BuildingKind.Farmhouse, center + new Point(18.2f, 9));
Run(works, 1);
float addedStorage = smallRules.Buildings[BuildingKind.Farmhouse].FoodStorage * works.Policy(0).Factor(NationEffect.Storage);
Require(Math.Abs(works.Storage(0, Resource.Food) - originalFoodStorage - addedStorage) < 0.01f &&
    works.Storage(0, Resource.Wood) == originalWoodStorage,
    "Farmhouse adds food-only capacity");
var farmworker = works.State.Citizens.Values.First(c => works.CanOrder(c, 0));
var farmSource = works.GatherAt(plot.Position, 0);
Require(farmSource is { Resource: Resource.Food } && farmSource.Value.Farm == plot.Id &&
    (works.GatherAt(farmhouse.Position, 0)?.Farm ?? 0) == 0,
    "Crop plots can be harvested and farmhouses serve as depots");
Require(works.OrderWorkers(0, [farmworker.Id], plot.Position, farmSource) == 1, "Order a crop harvest");
Point? drop = null;
works.Sound += (cue, position, nation) => { if (cue == GameCue.Delivery && nation == 0) drop = position; };
Run(works, 20);
Require(drop == farmhouse.Position, "Farm harvests are delivered to the farmhouse");
var leftWall = Finish(BuildingKind.Wall, center + new Point(-12.2f, 12));
var wall = Finish(BuildingKind.Wall, center + new Point(-10.1f, 12));
Finish(BuildingKind.Wall, center + new Point(-8, 12));
var tower = Finish(BuildingKind.Watchtower, center + new Point(-15.8f, 12));
Require(works.DefenseLinks().Any(link => link.A.Id == leftWall.Id && link.B.Id == tower.Id), "Wall connects to a watchtower");
Require(works.BlocksMovement(0, wall.Position) && works.BlocksMovement(1, wall.Position), "Walls block both sides");
var gate = Finish(BuildingKind.Gate, wall.Position);
Require(gate.Id == wall.Id && !works.BlocksMovement(0, gate.Position) && works.BlocksMovement(1, gate.Position),
    "Gates replace walls and distinguish allied access");
Point nearGate = gate.Position + new Point(0, -3), beyondGate = gate.Position + new Point(0, 3);
Require(works.TravelRoute(nearGate, beyondGate, 0).Count == 1 &&
    works.TravelRoute(nearGate, beyondGate, 1).Count != 1, "Friendly movement routes through the open gate");
Require(works.ToggleGate(0, gate.Id) && works.BlocksMovement(0, gate.Position), "Locking a gate blocks friendly movement");
Require(works.TravelRoute(nearGate, beyondGate, 0).Count != 1, "Locking reroutes friendly movement");
var team = works.State.Citizens.Values.Where(c => c.Nation == 0).Take(2).ToArray();
team[0].Unit = UnitKind.FlagBearer;
team[1].Unit = UnitKind.Infantry;
team[0].Position = team[1].Position = center;
Run(works, 1);
Require(works.StandardNear(team[1]) is { StandardDamage: > 0, StandardMorale: > 0 } &&
    works.Morale(team[1]) > team[1].Happiness, "A nearby flag bearer boosts allied morale and damage");
team[0].Position = center + new Point(25, 0);
Run(works, 1);
Require(works.StandardNear(team[1]) is null, "The standard bonus ends out of range");
Console.WriteLine("Five-worker starts, food growth and starvation, overcrowding, housing areas, separate farm storage, connected fortifications, gates and standards passed.");

FoundationChecks.Run(balanceText, nationText);
