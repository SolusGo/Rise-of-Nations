namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyNavalRelief(Balance rules)
    {
        foreach (bool local in new[] { false, true }) CheckSlipway(rules, local);
        CheckIslandBlockade(rules);
    }

    private static void RequireSea(bool ok, string cause)
    {
        if (!ok) throw new InvalidOperationException(cause);
    }

    private Building ReliefPier(Point centre, BuildingKind kind = BuildingKind.Dock)
    {
        Point shore = Enumerable.Range(0, 10500).Select(i => centre + Point.Polar(i * 2.399963f, 6 + MathF.Sqrt(i) * .7f))
            .First(p => GroundProblem(kind, p, Rules.Buildings[kind].Radius) is null && Berth(p) is not null &&
                Navigation.ConnectedByLand(centre, p));
        var dock = AddBuilding(0, kind, shore, 1);
        dock.Inventory = new float[Nation.ResourceCount];
        return dock;
    }

    private void SeedPier(Building site, Resource material, float quantity)
    {
        site.Inventory ??= new float[Nation.ResourceCount];
        State.Nations[site.Nation].Stock[(int)material] += quantity - LocalStock(site, material);
        site.Inventory[(int)material] = quantity;
    }

    private static void CheckSlipway(Balance rules, bool local)
    {
        var game = New(rules, 42, world: new WorldSettings(LocalStores: local, Geography: Geography.IslandRealms));
        var site = game.ReliefPier(game.State.Nations[0].Capital);
        var water = game.Berth(site.Position)!.Value;
        var boat = game.PatrolFixture(0, VesselKind.CargoShip, water);
        boat.HomePort = site.Id;
        var other = game.PatrolFixture(0, VesselKind.CoastalScout, water);
        other.Health -= 5;
        var worker = game.AddCitizen(0, game.BuildingEntrance(site), 30);
        worker.Workplace = site.Id;
        worker.Activity = Activity.Working;
        game.RefreshPeople();
        game.RefreshAssignments();
        if (local)
        {
            game.SeedPier(game.CourtSeat(game.State.Nations[0])!, Resource.Wood, 0);
            game.SeedPier(site, Resource.Wood, 80);
        }
        boat.Health -= 37;
        boat.Hold[(int)Resource.Food] = 9;
        string before = game.Save();
        var quote = game.InspectHull(0, boat.Id, site.Id);
        RequireSea(quote.Problem is null && quote.Wood > 1 && game.OrderHullRepair(1, boat.Id, quote) != null &&
            game.OrderHullRepair(0, boat.Id, quote with { Wood = 1 }) != null && before == game.Save(),
            $"Quote or approval error. {quote}");
        RequireSea(game.OrderHullRepair(0, boat.Id, quote) == null &&
            game.InspectHull(0, other.Id, site.Id).Problem != null &&
            game.LayKeel(0, site.Id, VesselKind.CoastalScout) == "The slipway is occupied", "Double-booked slipway.");
        float stock = game.State.Nations[0].Amount(Resource.Wood), health = boat.Health;
        worker.Activity = Activity.Resting;
        game.AdvanceHullRepairs();
        RequireSea(boat.Health == health && game.State.Nations[0].Amount(Resource.Wood) == stock, "Repaired without a worker.");
        worker.Activity = Activity.Working;
        var hostile = game.PatrolFixture(1, VesselKind.Escort, water);
        game.AdvanceHullRepairs();
        RequireSea(boat.Health == health && boat.Repair == quote, "Blockaded port installed timber.");
        hostile.Crew = [];
        if (local)
        {
            var carrier = game.State.Citizens.Values.First(c => c.Nation == 0 && c.Embarked == 0 && c != worker);
            carrier.Supply = new SupplyAssignment { Source = site.Id, Material = Resource.Wood, Quantity = 80 };
            game.AdvanceHullRepairs();
            RequireSea(boat.Health == health && boat.Repair == quote, "Ship stole wood reserved for construction.");
            carrier.Supply = null;
        }
        game.AdvanceHullRepairs();
        RequireSea(boat.Health > health && game.State.Nations[0].Amount(Resource.Wood) == stock - 1,
            $"First repair failed. {game.RepairDelay(boat)}");
        var copy = Load(rules, game.Save());
        var interrupted = Load(rules, game.Save());
        RequireSea(interrupted.Sail(0, boat.Id, water) && interrupted.State.Vessels[boat.Id].Repair is null &&
            interrupted.State.Nations[0].Amount(Resource.Wood) == stock - 1, "Departure charged unused wood.");
        for (int i = 1; i <= quote.Wood; i++) { game.AdvanceHullRepairs(); copy.AdvanceHullRepairs(); }
        RequireSea(boat.Repair is null && boat.Health == rules.Vessels[boat.Kind].Health && boat.Hold[(int)Resource.Food] == 9 &&
            game.State.Nations[0].Amount(Resource.Wood) == stock - quote.Wood && game.Save() == copy.Save(),
            "Repair cost, manifest, cap or replay diverged.");
        var nation = game.State.Nations[0];
        nation.Computer = true;
        boat.Health = 70;
        boat.Hold[(int)Resource.Food] = 0;
        if (local) game.SeedPier(site, Resource.Wood, 40);
        else nation.Stock[(int)Resource.Wood] = 40;
        game.AdvanceHullRepairs();
        RequireSea(boat.Health == 70 && boat.Repair is null, "AI spent its emergency timber.");
        if (local) game.SeedPier(site, Resource.Wood, stock - quote.Wood);
        else nation.Stock[(int)Resource.Wood] = stock - quote.Wood;
        game.AdvanceHullRepairs();
        RequireSea(boat.Health > 70 && boat.Repair is not null, "AI failed to repair its idle damaged ship.");
        Console.WriteLine($"PASS local stores {local}, staffed repair, blockade, slipway, stale approval, departure, AI reserves and reload. {quote.Wood} timber.");
    }

    private static void CheckIslandBlockade(Balance rules)
    {
        var game = New(rules, 42, world: new WorldSettings(MapSize.Large, LocalStores: true,
            Reconnaissance: true, Diplomacy: true, Geography: Geography.Archipelago));
        var owner = game.State.Nations[0];
        var yard = game.ReliefPier(owner.Capital, BuildingKind.Shipyard);
        var island = game.Terrain.OffshoreIslandCentres.OrderBy(p => p.DistanceTo(yard.Position)).First(p =>
            Enumerable.Range(0, 2500).Select(i => p + Point.Polar(i * 2.399963f, 7 + MathF.Sqrt(i) * .6f))
                .Any(b => game.GroundProblem(BuildingKind.Dock, b, rules.Buildings[BuildingKind.Dock].Radius) is null &&
                    game.Berth(b) != null));
        var quay = game.ReliefPier(island);
        game.EstablishCoastalTown(quay);
        var house = game.AddBuilding(0, BuildingKind.House, island, 1);
        house.Settlement = quay.Settlement;
        var resident = game.AddCitizen(0, game.BuildingEntrance(house), 28);
        resident.Home = house.Id;
        for (int i = 0; i < 6; i++) game.AddCitizen(0, owner.Capital, 24);
        game.SeedPier(yard, Resource.Food, 125);
        game.SeedPier(quay, Resource.Food, 3);
        var home = game.Berth(yard.Position)!.Value;
        var remote = game.Berth(quay.Position)!.Value;
        var carrier = game.PatrolFixture(0, VesselKind.CargoShip, home);
        carrier.HomePort = yard.Id;
        var guard = game.PatrolFixture(0, VesselKind.Warship, home);
        guard.HomePort = yard.Id;
        var enemy = game.PatrolFixture(1, VesselKind.Escort, remote);
        int war = game.State.NextDiplomaticId++;
        game.State.Wars.Add(war, new War { Id = war, Declarer = 1, Defender = 0, Attackers = [1], Defenders = [0],
            Since = game.Day, Goal = "Blockade" });
        game.RefreshAssignments();
        game.RefreshPeople();
        game.Survey();
        var sites = game.State.Buildings.Values.Where(b => b.Nation == 0).ToList();
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        owner.Computer = true;
        game.ReviewHarbourDefence();
        RequireSea(game.VisibilityAt(0, remote) != Sight.Visible && !guard.Moving, "Guard dispatched through fog.");
        var lookout = Enumerable.Range(0, 40).Select(i => remote + Point.Polar(i * .23f, 21))
            .First(p => game.Water.Clear(p, remote));
        game.PatrolFixture(0, VesselKind.CoastalScout, lookout);
        game.Survey();
        owner.Computer = false;
        game.ReviewHarbourDefence();
        RequireSea(guard.DefendingPort == 0 && !guard.Moving, "AI requisitioned a player's ship.");
        owner.Computer = true;
        var investment = Load(rules, game.Save());
        investment.VerifyWarshipPurchase(guard.Id, yard.Id, quay.Id);
        game.ReviewIslandRelief(owner, sites, people);
        RequireSea(carrier.Commerce is null && carrier.Hold.Sum() == 0, "Loaded a blocked shipment.");
        guard.Health = 1;
        game.ReviewHarbourDefence();
        RequireSea(!guard.Moving, "Disabled warship was dispatched.");
        guard.Health = rules.Vessels[guard.Kind].Health;
        game.ReviewHarbourDefence();
        RequireSea(guard.DefendingPort == quay.Id && guard.Moving,
            $"Missing defence sortie. Visibility {game.VisibilityAt(0, remote)}, distance {home.DistanceTo(remote)}, shore {quay.Position}");
        var peace = Load(rules, game.Save());
        peace.State.Wars[war].Ended = peace.Day;
        peace.ReviewHarbourDefence();
        RequireSea(peace.State.Vessels[guard.Id].DefendingPort == 0 && peace.State.Vessels[guard.Id].Path[^1] == home,
            "Relief did not stand down on peace.");
        var replay = Load(rules, game.Save());
        int deadline = game.Day + 12;
        bool loaded = false;
        while (game.Day < deadline)
        {
            game.Advance();
            replay.Advance();
            if (!loaded && carrier.Commerce is { Relief: true, Returning: false })
            {
                RequireSea(carrier.Hold.Sum() > 0 && !game.NavalBlockade(0, remote) && game.Save() == replay.Save(),
                    "Shipment preceded safety or diverged after reload.");
                loaded = true;
                replay = Load(rules, game.Save());
            }
            if (loaded && carrier.Commerce is null && game.Docked(guard, yard.Id) != null) break;
        }
        var delivered = game.State.History.FirstOrDefault(e => e.Cause == "Food delivered to an island settlement" &&
            e.Subject == carrier.Id && e.Related == quay.Id);
        RequireSea(loaded && delivered?.Value > 0 && game.Docked(carrier, yard.Id) != null &&
            game.Docked(guard, yard.Id) != null && !game.State.Vessels.ContainsKey(enemy.Id) &&
            game.Save() == replay.Save(), $"Relief failed. Day {game.Day}, guard {guard.Health}, loaded {loaded}, delivery {delivered}.");
        Console.WriteLine($"PASS day {game.Day}, Large archipelago, {home.DistanceTo(remote):0} m, enemy blockade broken, {delivered!.Value:0.##} food unloaded, both ships home, matching replay.");
    }

    private void VerifyWarshipPurchase(int ship, int yardId, int portId)
    {
        var owner = State.Nations[0];
        var yard = State.Buildings[yardId];
        var port = State.Buildings[portId];
        State.Vessels[ship].Kind = VesselKind.Escort;
        State.Vessels[ship].Health = Rules.Vessels[VesselKind.Escort].Health;
        var worker = AddCitizen(0, BuildingEntrance(yard), 30);
        worker.Workplace = yardId;
        worker.Activity = Activity.Working;
        while (Population(0) < 25) AddCitizen(0, owner.Capital, 27);
        RefreshAssignments();
        RefreshPeople();
        Survey();
        ReviewHarbourDefence();
        RequireSea(State.Vessels[ship].DefendingPort == 0, "The escort sailed against equal opposition.");
        SeedPier(yard, Resource.Wood, 140);
        SeedPier(yard, Resource.Iron, 20);
        ConsiderReliefWarship(owner, [yard, port], Population(0));
        RequireSea(yard.VesselWork is null, "The AI spent its last iron.");
        SeedPier(yard, Resource.Iron, 45);
        float iron = owner.Amount(Resource.Iron);
        ConsiderReliefWarship(owner, [yard, port], Population(0));
        RequireSea(yard.VesselWork is { Kind: VesselKind.Warship } build &&
            build.Crew.Length == Rules.Vessels[VesselKind.Warship].Crew &&
            owner.Amount(Resource.Iron) == iron - Rules.Vessels[VesselKind.Warship].Cost[Resource.Iron],
            $"No funded hull with crew reserved. Ships {State.Vessels.Count}, workers {Workers(yard.Id)}, stocks {string.Join(",", owner.Stock)}");
        Console.WriteLine("PASS navy declined equal odds and protected iron before funding a crewed relief warship.");
    }
}
