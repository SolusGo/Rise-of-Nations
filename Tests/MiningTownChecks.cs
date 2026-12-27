using Sovereign.Core;

// A human campaign with placement and job policies. No resident, capital,
// founding date, industry, cargo, election or town tier is set by the test.
internal static class MiningTownChecks
{
    private static void Check(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }

    public static void Run(Balance rules, string? snapshot)
    {
        const int seed = 42;
        var profiles = rules.Nations.CampaignProfiles(3, seed);
        profiles[0] = profiles[0] with { Government = Government.Commonwealth, Traits = [] };
        var game = Simulation.New(rules, seed, profiles, new WorldSettings(Diplomacy: true));
        Check(game.State.Nations.All(n => game.Population(n.Id) == 5) && !game.State.Nations[0].Computer,
            "Use an ordinary player start.");
        int id = 0, mining = 0, farming = 0, governor = 0, successor = 0, checks = 0;
        bool village = false;
        Simulation? replay = null;
        string previous = "";
        while (true)
        {
            int day = game.Day;
            if (replay != null)
            {
                Check(replay.Save() == game.Save(), $"Town replay diverged on day {day}.");
                checks++;
            }
            if (id == 0 && game.State.Settlements.Values.FirstOrDefault(s => s.Nation == 0 && !s.Capital) is { } founded)
            {
                id = founded.Id;
                var anchor = game.State.Buildings[founded.AnchorBuilding];
                Check(anchor.Kind == BuildingKind.IronMine && anchor.Complete && founded.Tier == SettlementTier.Hamlet &&
                    anchor.Position.DistanceTo(game.State.Nations[0].Capital) >= rules.Settlements.IndependenceDistance,
                    "A remote working mine must found the hamlet.");
                replay = Simulation.Load(rules, game.Save());
            }
            if (id != 0)
            {
                var town = game.State.Settlements[id];
                Check(town.Nation == 0 && town.AbandonedDay == null && !town.Capital, "Lost the original hamlet.");
                var jobs = game.TownJobs(0, id)!;
                Check(jobs.Sites.Sum(s => s.Assigned) == jobs.Local + jobs.Inbound + jobs.Unsettled &&
                    jobs.Sites.Sum(s => s.Local) == jobs.Local && jobs.Sites.Sum(s => s.Inbound) == jobs.Inbound,
                    "Local and commuter assignment totals disagree.");
                Check(game.TownJobs(1, id) == null && !game.TownChanges(1, id).Any(), "Leaked a foreign town report.");
                if (town.Tier == SettlementTier.Village) village = true;
                if (town.Speciality == SettlementSpeciality.Mining && mining == 0 &&
                    jobs.Sites.Any(s => s.Site == town.AnchorBuilding && s.Assigned > 0)) mining = day;
                if (town.Speciality == SettlementSpeciality.Agriculture && farming == 0) farming = day;
                if (town.Governor is { } office)
                {
                    Check(town.Tier >= SettlementTier.Town && office.NextDay > 0 &&
                        game.State.Buildings[game.State.Citizens[office.Citizen].Home].Settlement == id,
                        "The elected governor must be a town resident.");
                    if (governor == 0) governor = office.Citizen;
                    else if (office.Citizen != governor) successor = office.Citizen;
                }
                string status = $"{town.Name} #{id} {town.Tier} · {town.Speciality} · governor {town.Governor?.Citizen}";
                if (previous != status)
                    Console.WriteLine($"Day {day} · {status} · {town.Residents} residents · {jobs.Local} local jobs, {jobs.Inbound} in, {jobs.Outbound} out.");
                previous = status;
            }
            if (day == 145) break;
            Orders(game, rules, true);
            if (replay != null) Orders(replay, rules, false);
            while (game.Day == day)
            {
                game.Advance();
                replay?.Advance();
            }
        }
        var events = game.TownChanges(0, id).ToArray();
        Check(mining > 0 && farming >= mining + rules.Settlements.SpecialityCooldown && village &&
            game.State.Settlements[id].Speciality == SettlementSpeciality.Agriculture &&
            events.Count(e => e.Kind == HistoricalEventKind.Speciality) >= 2 &&
            events.Count(e => e.Kind == HistoricalEventKind.SettlementTier) >= 2 &&
            events.Any(e => e.Kind == HistoricalEventKind.SettlementFounded) &&
            governor > 0 && successor > 0 && events.Any(e => e.Kind == HistoricalEventKind.Governor && e.Subject == successor) &&
            events.Any(e => e.Kind == HistoricalEventKind.LeftOffice && e.Subject == governor) && checks > 0,
            "Expected a sustained change of industry and a recorded election after town promotion.");
        if (snapshot != null)
        {
            using var stream = File.Open(snapshot, FileMode.CreateNew, FileAccess.Write);
            using var writer = new StreamWriter(stream);
            writer.Write(game.Save());
        }
        Console.WriteLine($"Seed {seed}, day 145 · mining from {mining}, agriculture from {farming}, governor #{governor} to #{successor}, {checks} matching days.");
    }

    private static void Orders(Simulation game, Balance rules, bool log)
    {
        int day = game.Day;
        var player = game.State.Nations[0];
        var home = player.Capital;
        Point Deposit(DepositKind kind) => game.Terrain.Deposits.Where(d => d.Kind == kind)
            .OrderBy(d => d.Position.DistanceTo(home)).First().Position;
        var ore = Deposit(DepositKind.Iron);
        var centre = Point.Lerp(home, ore, 46 / ore.DistanceTo(home));
        if (day == 1)
        {
            game.SetConstructionAutomation(0, true);
            game.SetManualConstructionStaffing(0, true);
            player.Administration.DedicatedBuilders = 1;
            player.Administration.ProduceFood = player.Administration.Gather = true;
            Check(game.DesignateHousing(0, centre - new Point(18, 18), centre + new Point(18, 18)), "Invalid housing zone.");
        }
        IEnumerable<Building> Sites() => game.State.Buildings.Values.Where(b => b.Nation == 0 && b.Health > 0);
        void Place(BuildingKind kind, Point anchor, int count, int builders, bool remote = false)
        {
            if (Sites().Count(b => b.Kind == kind) >= count || !player.CanAfford(rules.Buildings[kind].Cost)) return;
            for (int i = 0; i <= 600; i++)
            {
                Point target = anchor + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * 1.2f);
                if (remote && target.DistanceTo(home) < 42) continue;
                if (!game.Place(0, kind, target, out _)) continue;
                var site = Sites().Last();
                if (builders > 0)
                {
                    site.MinimumWorkers = builders;
                    site.MaximumWorkers = builders;
                }
                if (log) Console.WriteLine($"Day {game.Day} · {kind} #{site.Id} at {target.X:0.#}, {target.Y:0.#}.");
                return;
            }
        }
        Place(BuildingKind.Farmhouse, home, 1, 0);
        Place(BuildingKind.Farm, home, 1, 2);
        if (day >= 5) Place(BuildingKind.LumberCamp, Deposit(DepositKind.Forest), 1, 2);
        if (day >= 12) player.Administration.DedicatedBuilders = 2;
        if (day >= 14) Place(BuildingKind.Quarry, Deposit(DepositKind.Stone), 1, 1);
        if (day >= 21) Place(BuildingKind.IronMine, centre, 1, 2, true);
        if (day >= 25) Place(BuildingKind.House, centre, Math.Min(16, day / 10), 0, true);
        if (day >= 45) Place(BuildingKind.Farmhouse, centre, 2, 0, true);
        if (day >= 48) Place(BuildingKind.Farm, centre, Math.Min(7, (day - 8) / 20), 3, true);
    }
}
