using Sovereign.Core;

internal static partial class CampaignStory
{
    private const int Seed = 42, Crisis = 123, Finish = 160, Witness = 77;

    // Recorded map clicks in world coordinates. These go through normal
    // placement checks and local construction, including material deliveries.
    private static readonly (int Day, BuildingKind Kind, float X, float Y)[] Plans =
    [
        (1, BuildingKind.Farmhouse, -61.27237f, -59.27186f),
        (1, BuildingKind.Farm, -53.865837f, -58.893322f),
        (1, BuildingKind.Marketplace, -76.41377f, -49.29278f),
        (7, BuildingKind.LumberCamp, -79.169044f, -57.29773f),
        (11, BuildingKind.CivicOffice, -69.091194f, -65.443375f),
        (18, BuildingKind.Farm, -60.229298f, -66.74929f),
        (22, BuildingKind.Quarry, -67.47625f, -72.81224f),
        (27, BuildingKind.Dock, -100.29608f, -71.2894f),
        (34, BuildingKind.Barracks, -66.33163f, -46.47659f),
        (39, BuildingKind.IronMine, -44.344482f, -58.137466f),
        (52, BuildingKind.Farmhouse, -26.62166f, -57.65581f),
        (57, BuildingKind.Farm, -28.742489f, -49.376274f),
        (60, BuildingKind.House, -32.109352f, -56.001514f),
        (62, BuildingKind.House, -28.826538f, -62.842663f),
        (68, BuildingKind.Marketplace, -11.626749f, -55.685226f)
    ];

    private static void Require(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }

    internal static void Run(Balance rules, string folder)
    {
        Directory.CreateDirectory(folder);
        var profiles = rules.Nations.CampaignProfiles(3, Seed);
        profiles[0] = profiles[0] with { Government = Government.Commonwealth, Traits = [] };
        var settings = new WorldSettings(LocalStores: true, Diplomacy: true, Victory: VictoryMode.Endurance,
            EnduranceDay: Finish, Geography: Geography.Archipelago);
        var game = Simulation.New(rules, Seed, profiles, settings);
        var player = game.State.Nations[0];
        Require(!player.Computer && game.State.Nations.All(n => game.Population(n.Id) == 5),
            "The story needs a human player and the original five-citizen opening.");
        using var orders = new StreamWriter(Path.Combine(folder, "orders.tsv"));
        using var daily = new StreamWriter(Path.Combine(folder, "daily.tsv"));
        orders.WriteLine("Day\tTick\tOrder");
        daily.WriteLine("Day\tPopulation\tFood\tMealCoverage\tTowns\tSoldiers\tLeader\tGrain\tSeaDeliveries");
        Simulation? resumed = null;
        int comparisons = 0;
        bool portRun = false, ship = false;
        while (true)
        {
            int day = game.Day;
            var contract = game.Agreements(0, 1).FirstOrDefault(t => t.Kind == TreatyKind.GrainSupply);
            int towns = game.State.Settlements.Values.Count(t => t.Nation == 0 && t.AbandonedDay is null);
            daily.WriteLine(FormattableString.Invariant($"{day}\t{game.Population(0)}\t{player.Amount(Resource.Food):R}\t{player.MealCoverage:R}\t{towns}\t{Army(game).Length}\t{player.Leader?.Citizen}\t{contract?.GrainDelivered ?? 0}\t{contract?.SeaDeliveries ?? 0}"));
            if (day is 1 or 99 or 106 or Crisis or Finish)
                File.WriteAllText(Path.Combine(folder, $"day-{day}.json"), game.Save());
            if (day == Crisis)
            {
                Require(player.MealCoverage < .6f, "No material food disruption at the planned checkpoint.");
                Require(Army(game).Length == 8 && Army(game).All(id =>
                    game.State.Citizens[id].Position.DistanceTo(player.Capital) < 20),
                    "Peace interrupted the withdrawal or a member of Orchard Watch failed to return.");
                resumed = Simulation.Load(rules, File.ReadAllText(Path.Combine(folder, $"day-{Crisis}.json")));
            }
            if (resumed is not null)
            {
                Require(game.Save() == resumed.Save(), $"Crisis reload diverged on day {day}.");
                comparisons++;
            }
            if (day == Finish) break;
            Orders(game, orders);
            if (resumed is not null) Orders(resumed, null);
            while (game.Day == day)
            {
                game.Advance();
                resumed?.Advance();
                int ticksPerDay = (int)(rules.TickRate * rules.SecondsPerDay);
                if (day is 106 or Crisis && game.State.Tick % ticksPerDay == ticksPerDay / 2)
                    File.WriteAllText(Path.Combine(folder, $"day-{day}-noon.json"), game.Save());
                if (!portRun && game.State.Citizens.Values.Any(c => c.Freight is { ExportContract: > 0, Loaded: true }))
                {
                    portRun = true;
                    File.WriteAllText(Path.Combine(folder, "port-haul.json"), game.Save());
                }
                if (!ship && game.State.Vessels.Values.Any(v => v.Commerce is { Returning: false } voyage &&
                        voyage.TreatyId == contract?.Id && v.Hold[(int)Resource.Food] >= 6))
                {
                    ship = true;
                    File.WriteAllText(Path.Combine(folder, "voyage.json"), game.Save());
                }
            }
        }

        var state = game.State;
        var events = game.KnownHistory(0).Where(e => e.Nation == 0).ToArray();
        var grain = state.Treaties.Values.Single(t => t.Proposer == 0 && t.Receiver == 1 && t.Kind == TreatyKind.GrainSupply);
        Require(portRun && ship && grain.SeaDeliveries > 0 && grain.GrainDelivered >= 6 * grain.SeaDeliveries,
            "Expected a staffed export route, loaded ship and paid sea delivery.");
        Require(state.Settlements.Values.Count(t => t.Nation == 0 && t.AbandonedDay is null) >= 2 &&
            player.Research.Completed.Contains("crop-selection") && player.MealCoverage >= .99f &&
            !events.Any(e => e.Kind == HistoricalEventKind.Death && e.Cause == "Starvation"),
            "The second settlement, production upgrade or food recovery was lost.");
        Require(events.Where(e => e.Kind == HistoricalEventKind.Office).Select(e => e.Subject).Distinct().Count() >= 2 &&
            state.Wars.Values.Any(w => w.Declarer == 0 && w.Defender == 2 && w.Ended != null) &&
            events.Any(e => e.Kind == HistoricalEventKind.Battle), "Expected succession, combat and peace.");
        Require(state.VictoryOutcome is { Day: Finish, Mode: VictoryMode.Endurance } result && result.Winners.Contains(0),
            "Aurelia did not win the scheduled endurance contest.");
        Require(state.Citizens.ContainsKey(Witness) && events.Any(e => e.Subject == Witness &&
                e.Kind == HistoricalEventKind.Birth && e.Day < grain.Since) &&
            events.Any(e => e.Kind == HistoricalEventKind.MilitaryService && e.Subject == Witness) && state.Atlas.Count > 1,
            "The story needs a living witness to trade, settlement and battle.");
        File.WriteAllLines(Path.Combine(folder, "chronicle.tsv"),
            new[] { "Day\tEvent\tSubject\tName\tDescription" }.Concat(events.Select(e =>
                $"{e.Day}\t{e.Kind}\t{e.Subject}\t{e.Name}\t{e.Cause}")));
        Console.WriteLine($"Seed {Seed}, day {Finish}, {game.Population(0)} residents, {grain.GrainDelivered} imported grain, {grain.SeaDeliveries} sea deliveries.");
        Console.WriteLine($"{state.Citizens[Witness].PersonalName} #{Witness}, {state.Atlas.Count} atlas frames, {comparisons} identical daily states from day {Crisis}.");
        Console.WriteLine(state.VictoryOutcome!.Reason);
    }

    private static int[] Army(Simulation game) => game.State.Citizens.Values
        .Where(c => c.Nation == 0 && c.Unit is not null).Select(c => c.Id).ToArray();

    // No fixture creation, enemy commands, balance changes, grants or time skips.
    private static void Orders(Simulation game, TextWriter? log)
    {
        int day = game.Day;
        var player = game.State.Nations[0];
        var admin = player.Administration;
        var capital = player.Capital;
        IEnumerable<Building> Sites() => game.State.Buildings.Values.Where(b => b.Nation == 0);
        void Record(string text, string? problem = null)
        {
            Require(problem is null, $"Day {day}, {text} failed with {problem}");
            log?.WriteLine($"{day}\t{game.State.Tick}\t{text}");
        }
        void Build()
        {
            foreach (var (_, kind, x, y) in Plans.Where(plan => plan.Day == day))
            {
                Require(game.Place(0, kind, new Point(x, y), out string reason), $"Day {day}, {kind} placement failed. {reason}");
                Record(FormattableString.Invariant($"Place {kind} at {x:R}, {y:R}"));
            }
        }
        if (day == 1)
        {
            game.SetConstructionAutomation(0, true);
            game.SetManualConstructionStaffing(0, true);
            admin.DedicatedBuilders = 1;
            admin.ProduceFood = admin.Gather = true;
            Record("Enable auto housing, manual site staffing, farms and gathering. Reserve one builder.");
            Record("Research seed selection", game.QueueTechnology(0, "crop-selection"));
            Build();
            Require(game.DesignateHousing(0, capital + new Point(-22, 5), capital + new Point(20, 22)), "Housing zone rejected.");
            Record("Zone housing from (-22,5) to (20,22) relative to the capital");
        }
        foreach (var site in Sites().Where(b => b.Complete && b.MaximumWorkers is null))
        {
            int cap = site.Kind switch
            {
                BuildingKind.Farm or BuildingKind.LumberCamp => 2,
                BuildingKind.Marketplace => 3,
                BuildingKind.Quarry or BuildingKind.IronMine or BuildingKind.CivicOffice or
                    BuildingKind.Dock or BuildingKind.Barracks => 1,
                _ => 0
            };
            if (cap == 0) continue;
            site.MinimumWorkers = 1;
            site.MaximumWorkers = cap;
            Record($"Staff {site.Kind} #{site.Id} with 1 to {cap}");
            if (game.Workers(site.Id) > cap)
            {
                game.SetCrewLock(site, true);
                game.SetCrewLock(site, false);
                Record($"Lock and reopen #{site.Id} to apply the cap to existing staff");
            }
        }
        if (day == 12)
        {
            admin.DedicatedBuilders = 2;
            Record("Reserve two builders");
        }
        if (day != 1) Build();
        if (day == 38) Record("Offer Verdant League freight access for 110 days",
            game.ProposeTreaty(0, 1, TreatyKind.FreightAccess, 110).Problem);
        if (day == 54) Record("Offer five gold per shipment of grain for 90 days",
            game.ProposeTreaty(0, 1, TreatyKind.GrainSupply, 90, 5).Problem);
        if (day == 57)
        {
            int treaty = game.Agreements(0, 1).Single(t => t.Kind == TreatyKind.GrainSupply).Id;
            Require(game.SetSeaPreference(0, treaty, true), "Cannot prioritise shipping.");
            Record($"Prefer sea for treaty #{treaty}");
        }
        if (day is >= 75 and <= 96 && day % 3 == 0)
        {
            int barracks = Sites().Single(b => b.Kind == BuildingKind.Barracks).Id;
            var unit = day % 2 == 0 ? UnitKind.Archer : UnitKind.Infantry;
            Record($"Train {unit} at #{barracks}", game.Recruit(0, barracks, unit));
        }
        if (day == 99)
        {
            var troops = Army(game);
            Require(troops.Length == 8, "Undeployed recruits were lost.");
            var company = game.FormCompany(0, troops, "Orchard Watch") ?? throw new InvalidOperationException("Company rejected.");
            game.SetAutomaticSupply(company, true);
            Record($"Form Orchard Watch with {string.Join(", ", troops)} and enable automatic supply");
        }
        if (day == 103)
        {
            Record("Declare war on Crimson March", game.DeclareWar(0, 2, "Protect the eastern farms"));
            Require(game.Command(0, Army(game), Order.AttackMove, game.State.Nations[2].Capital, Formation.Column) == 8,
                "The whole company must march.");
            Record("Attack move in column towards the Crimson March capital");
        }
        if (day == 107)
        {
            Require(game.Command(0, Army(game), Order.Move, capital + new Point(6, 3), Formation.Column) > 0,
                "The company could not return.");
            Record("Return in column to (6,3) relative to the capital");
        }
        foreach (var offer in game.State.DiplomaticOffers.Values.Where(o => o.Receiver == 0 && o.Proposer == 2 &&
                     o.Kind == TreatyKind.WhitePeace && o.Status == OfferState.Pending).ToArray())
            Record($"Accept peace offer #{offer.Id}", game.AnswerTreaty(0, offer.Id, true));
        if (day == 116 && game.MayFight(0, 2))
            Record("Offer white peace", game.ProposeTreaty(0, 2, TreatyKind.WhitePeace, 60, 20).Problem);
        if (day == 114 || day == 124)
        {
            if (day == 124)
                foreach (var farm in Sites().Where(b => b.Kind == BuildingKind.Farm)) farm.MaximumWorkers = 4;
            admin.ProduceFood = day == 124;
            game.ReconcileWorkforce(0);
            Record(day == 114 ? "Suspend staffing on farms" : "Raise each farm limit to four and reopen farm staffing");
        }
    }
}
