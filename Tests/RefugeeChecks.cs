namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyRefugees(Balance rules)
    {
        static void Require(bool valid, string reason)
        {
            if (!valid) throw new InvalidOperationException(reason);
        }
        var sim = New(rules, 42, world: new WorldSettings(LivingPopulation: true, Diplomacy: true, LocalStores: true));
        foreach (var nation in sim.State.Nations) nation.Computer = false;
        var town = sim.State.Settlements.Values.Single(t => t.Nation == 0);
        var adult = sim.State.Citizens.Values.First(p => p.Nation == 0 && sim.FreeToRelocate(p));
        var child = sim.AddCitizen(0, adult.Position, 5, adult);
        child.Home = adult.Home;
        child.MaturesOn = 40;
        var access = sim.ProposeTreaty(0, 1, TreatyKind.MilitaryAccess).Offer!;
        Require(sim.AnswerTreaty(1, access.Id, true) is null && sim.DeclareWar(0, 2, "Frontier raid") is null, "Shelter treaty and siege");
        town.OccupationDays = 1;
        town.OccupyingNation = 2;
        sim.RefreshAssignments();
        string before = sim.Save();
        var abroad = sim.PreviewEvacuation(0, town.Id)!;
        Require(abroad is { Host: 1, DomesticHome: 0, Problem: null } && abroad.People.SequenceEqual([adult.Id, child.Id]) &&
            sim.PreviewEvacuation(1, town.Id) is null && sim.Save() == before,
            $"No local room should select legal foreign shelter without exposing a house. {abroad}");
        var bounded = Load(rules, before);
        bounded.State.Nations[0].Administration.EvacuateFamilies = true;
        bounded.ReviewEvacuations();
        Require(!bounded.State.Citizens.Values.Any(p => p.Migration is not null) &&
            bounded.State.Settlements[town.Id].ShelterReview is { Nation: 0 },
            "A grant of passage never authorises automatic emigration");
        var interrupted = Load(rules, before);
        Require(interrupted.Evacuate(0, abroad) is null, "International evacuation under treaty");
        int target = interrupted.State.Citizens[adult.Id].Migration!.Destination;
        var first = interrupted.State.Citizens[adult.Id];
        first.Position = interrupted.HomePosition(interrupted.State.Buildings[target], first.Id);
        first.Path.Clear();
        interrupted.ContinueRelocation(first);
        Require(first.Nation == 0 && first.Home == 0, "An early arrival waits for the child");
        var admitted = Load(rules, interrupted.Save());
        var dependent = admitted.State.Citizens[child.Id];
        dependent.Position = admitted.HomePosition(admitted.State.Buildings[target], child.Id);
        admitted.ContinueRelocation(dependent);
        VerifyHomecoming(admitted, adult.Household, 1, town.Id);
        interrupted.State.Treaties.Values.Single().Ended = interrupted.Day;
        interrupted.ContinueRelocation(first);
        Require(abroad.People.All(id => interrupted.State.Citizens[id] is { Nation: 0, Migration.Destination: 0 }) &&
            !interrupted.State.History.Any(e => e.Kind == HistoricalEventKind.Departure), "Revoked passage displaces the whole family");
        var stranded = Load(rules, interrupted.Save());
        var capital = stranded.State.Settlements[town.Id];
        capital.OccupationDays = 0;
        capital.OccupyingNation = null;
        stranded.ContinueRelocation(stranded.State.Citizens[adult.Id]);
        Require(abroad.People.All(id => stranded.State.Citizens[id].Migration?.Destination == adult.Home),
            "After the siege the family can return to its home without a second booking abroad");

        var centre = town.Center;
        var location = Enumerable.Range(0, 50).Select(n => centre + Point.Polar(n * .4f, 29))
            .First(p => sim.Terrain.Walkable(p) && sim.TravelRoute(centre, p, 0).Count > 0);
        var house = sim.AddBuilding(0, BuildingKind.House, location, 1);
        house.HousingCapacity = 2;
        var refuge = sim.AddSettlement(0, location, house.Id, "Refuge");
        house.Settlement = refuge.Id;
        var local = sim.PreviewEvacuation(0, town.Id)!;
        Require(local is { Host: 0, Problem: null } && local.DomesticHome == house.Id,
            $"Safe domestic beds should take priority. {local}");
        var guard = sim.State.Citizens.Values.First(p => p.Nation == 2);
        guard.Unit = UnitKind.Infantry;
        var away = guard.Position;
        guard.Position = location;
        string unsafeState = sim.Save();
        Require(sim.Evacuate(0, local) is not null && sim.Save() == unsafeState, "An enemy occupied the approved refuge");
        guard.Position = away;
        guard.Unit = null;
        child.WorkOrder = WorkerOrder.Hold;
        Require(sim.Evacuate(0, local) is not null && adult.Migration is null, "Do not override a family's manual order");
        child.WorkOrder = WorkerOrder.Automatic;

        var player = Load(rules, sim.Save());
        var orders = player.State.Nations[0].Administration;
        player.ReviewEvacuations();
        Require(!player.State.Citizens.Values.Any(p => p.Migration is not null), "Emergency transport defaults off");
        orders.EvacuateFamilies = true;
        Require(!player.SetShelterOrders(1, town.Id, new(ShelterSetting.Allow, ShelterSetting.Allow)) &&
            player.SetShelterOrders(0, town.Id, new(ShelterSetting.Block, ShelterSetting.Allow)), "Owner controls shelter overrides");
        player.ReviewEvacuations();
        Require(!player.State.Citizens.Values.Any(p => p.Migration is not null) && player.PermitHouseholdTravel(0, town.Id, true),
            "Local policy takes priority independently");
        player.SetShelterOrders(0, town.Id, new(ShelterSetting.National, ShelterSetting.National));
        Require(orders.ShelterOrders is null, "Restore both defaults");
        var protectedCrew = Load(rules, player.Save());
        var farm = protectedCrew.AddBuilding(0, BuildingKind.Farm, centre + new Point(-12, 4), 1);
        protectedCrew.State.Citizens[adult.Id].Workplace = farm.Id;
        protectedCrew.RefreshAssignments();
        protectedCrew.ReviewEvacuations();
        Require(protectedCrew.State.Citizens[adult.Id].Workplace == farm.Id &&
            protectedCrew.State.Citizens[child.Id].Migration is null, "Keep last farmer and child together");
        player.SetAdministrationPause(0, true);
        player.ReviewEvacuations();
        Require(!player.State.Citizens.Values.Any(p => p.Migration is not null), "Pausing blocks departures");
        player.SetAdministrationPause(0, false);
        player.ReviewEvacuations();
        var restore = Load(rules, player.Save());
        Require(restore.State.Citizens[child.Id].Migration?.Destination == house.Id &&
            restore.State.Settlements[town.Id].ShelterReview is { Nation: 0 } &&
            restore.State.Nations[0].Administration.EvacuateFamilies, "Player domestic shelter, preferences and review survive reload");

        var autonomous = Load(rules, sim.Save());
        autonomous.State.Nations[0].Computer = true;
        autonomous.State.Nations[0].Administration.Paused = true;
        autonomous.ReviewEvacuations();
        Require(autonomous.State.Citizens[child.Id].Migration is null, "Paused administration");
        autonomous.State.Nations[0].Administration.Paused = false;
        autonomous.ReviewEvacuations();
        Require(autonomous.State.Citizens[child.Id].Migration?.Destination == house.Id, "AI domestic refuge");
        float food = sim.State.Nations[0].Amount(Resource.Food);
        Require(sim.Evacuate(0, local) is null && sim.ReservedBedsByHome()[house.Id] == 2 &&
            Math.Abs(food - sim.State.Nations[0].Amount(Resource.Food) - local.Food) < .001f, "Reserve real beds and provisions");
        var replay = Load(rules, sim.Save());
        for (int tick = 0; tick < rules.TickRate * rules.SecondsPerDay * 3; tick++)
        {
            sim.Advance();
            replay.Advance();
            if (child.Home == house.Id) break;
        }
        Require(adult.Home == house.Id && child.Home == house.Id && child.Parent == adult.Id &&
            adult.Nation == 0 && child.Nation == 0 && sim.Save() == replay.Save(),
            $"Family arrives physically together after reload. Homes {adult.Home}, {child.Home}, expected {house.Id}");
        VerifyHomecoming(sim, adult.Household, 0, town.Id);
        Console.WriteLine("Siege refugees passed domestic priority, host privacy, dependent arrival, blocked beds, recall, AI and reload.");
    }
}
