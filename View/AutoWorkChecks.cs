using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void VerifyAutoWork(Building foundation)
    {
        int count = Sim.State.Buildings.Count;
        Press(_hud!.Root, "Auto work · Off");
        var owner = Sim.State.Nations[0];
        if (!owner.StaffManualConstruction || owner.ConstructionAutomation || Sim.Workers(foundation.Id) == 0 ||
            Sim.Workers(foundation.Id) > Sim.StaffingLimit(foundation) || count != Sim.State.Buildings.Count)
            throw new InvalidOperationException("Auto work did not fill only the requested building slots.");

        var copy = Simulation.Load(_rules, Sim.Save());
        var site = copy.State.Buildings[foundation.Id];
        if (!copy.State.Nations[0].StaffManualConstruction || !copy.CanAutoStaff(site))
            throw new InvalidOperationException("Auto work was lost on reload.");
        for (int i = 0; i < 120 * _rules.TickRate && !site.Complete; i++) copy.Advance();
        if (!site.Complete) throw new InvalidOperationException("An automatic crew never finished the farm.");

        Press(_hud.Root, "Auto work · On");
        if (owner.StaffManualConstruction || Sim.Workers(foundation.Id) != 0)
            throw new InvalidOperationException("Disabling Auto work left an automatic crew at the foundation.");

        copy = Simulation.Load(_rules, Sim.Save());
        site = copy.State.Buildings[foundation.Id];
        var policy = copy.State.Nations[0].Administration;
        copy.SetCrewLock(site, true);
        copy.SetManualConstructionStaffing(0, true);
        if (copy.Workers(site.Id) != 0) throw new InvalidOperationException("Auto work ignored a crew lock.");
        copy.SetCrewLock(site, false);
        copy.SetManualConstructionStaffing(0, false);
        var idle = copy.IdleWorkers(0).ToArray();
        idle[0].WorkOrder = WorkerOrder.Hold;
        policy.FreeWorkers = idle.Length - 2;
        copy.SetManualConstructionStaffing(0, true);
        if (copy.Workers(site.Id) != 1 || idle[0].Workplace != 0)
            throw new InvalidOperationException("Auto work ignored a held worker or free worker reserve.");
        copy.SetManualConstructionStaffing(0, false);
        if (copy.OrderConstruction(0, [idle[0].Id], site.Id) != 1)
            throw new InvalidOperationException("Could not send a manual builder.");
        policy.FreeWorkers = 0;
        copy.SetManualConstructionStaffing(0, true);
        copy.SetManualConstructionStaffing(0, false);
        if (copy.Workers(site.Id) != 1 || idle[0].Workplace != site.Id)
            throw new InvalidOperationException("The toggle cancelled a manual construction order.");

        foreach (bool local in new[] { false, true })
        {
            copy = Simulation.New(_rules, DefaultSeed, world: WorldSettings.Standard with { LocalStores = local });
            copy.SetAdministrationPause(0, true);
            copy.SetManualConstructionStaffing(0, true);
            PlaceWorkQueue(copy);
            var sites = copy.State.Buildings.Values.Where(b => b.Nation == 0 && !b.Complete).ToArray();
            void AdvanceSeconds(int seconds)
            {
                for (int i = 0; i < _rules.TickRate * seconds; i++) copy.Advance();
            }
            AdvanceSeconds(2);
            if (sites.Length != 3 || sites.Any(b => copy.Workers(b.Id) != 0 || b.Progress != 0))
                throw new InvalidOperationException("Paused automation staffed a new site.");
            copy.SetAdministrationPause(0, false);
            AdvanceSeconds(2);
            if (!sites.Any(b => copy.Workers(b.Id) > 0) || !sites.Any(b => copy.Workers(b.Id) == 0))
                throw new InvalidOperationException("Expected a partial construction queue when resuming Auto work.");
            for (int i = 0; i < 180 && sites.Any(b => !b.Complete); i++) AdvanceSeconds(1);
            if (sites.Any(b => !b.Complete))
                throw new InvalidOperationException($"Auto work stalled with local stores {local} at " +
                    string.Join(", ", sites.Select(b => $"{b.Kind} {b.Progress:P0} ({copy.Workers(b.Id)})")));
        }
        VerifyUpgradeCrews();
        GD.Print("Auto work passed placement, persistence, completion, locks, reserves and manual orders.");
    }

    private void VerifyUpgradeCrews()
    {
        foreach (bool local in new[] { false, true })
        {
            var world = Simulation.New(_rules, DefaultSeed, world: WorldSettings.Standard with { LocalStores = local });
            world.SetManualConstructionStaffing(0, true);
            var at = world.State.Nations[0].Capital + new Point(-10, -6);
            if (!world.Place(0, BuildingKind.House, at, out string why)) throw new InvalidOperationException(why);
            var house = world.At(at)!;
            void RunUntil(Func<bool> done)
            {
                for (int i = 0; i < _rules.TickRate * 120 && !done(); i++) world.Advance();
            }
            RunUntil(() => house.Complete && world.SettlementOf(house)?.Residents >= 5 && world.IdleWorkers(0).Count() >= 2);
            house.AutoStaffConstruction = true; // The original build policy must not control a paid upgrade.
            world.SetConstructionAutomation(0, false);
            if (world.StartImprovement(0, house.Id, ImprovementKind.Upgrade) is string issue)
                throw new InvalidOperationException($"Could not order house upgrade with local stores {local}. {issue}");
            int slots = _rules.Buildings[BuildingKind.House].Builders;
            if (world.Builders(house) != slots || world.Workers(house.Id) != 0)
                throw new InvalidOperationException($"Expected {slots} builders on an occupied house. Found {world.Builders(house)}.");
            world = Simulation.Load(_rules, world.Save());
            house = world.State.Buildings[house.Id];
            world.SetCrewLock(house, true);
            if (world.Builders(house) != 0) throw new InvalidOperationException("Lock did not release the upgrade crew.");
            world.SetCrewLock(house, false);
            world.SetAdministrationPause(0, true);
            for (int i = 0; i < 2 * _rules.TickRate; i++) world.Advance();
            if (world.Builders(house) != 0) throw new InvalidOperationException("Paused upgrade acquired builders.");
            world.SetAdministrationPause(0, false);
            RunUntil(() => house.Level == 2);
            if (house.Level != 2 || house.Improvement != null || world.Builders(house) != 0 ||
                world.State.Citizens.Values.Any(c => c.Nation == 0 && c.AutomaticUpgrade))
                throw new InvalidOperationException("Auto work failed to resume and complete the house upgrade.");
        }
        var game = Simulation.New(_rules, DefaultSeed);
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        if (game.StartImprovement(0, hall.Id, ImprovementKind.Upgrade) != null || game.Builders(hall) != 0)
            throw new InvalidOperationException("An upgrade should wait when Auto work is off.");
        int builder = game.IdleWorkers(0).First().Id;
        if (game.OrderConstruction(0, [builder], hall.Id) != 1) throw new InvalidOperationException("Manual builder unavailable.");
        game.State.Nations[0].Administration.FreeWorkers = game.IdleWorkers(0).Count() - 1;
        game.SetManualConstructionStaffing(0, true);
        if (game.Builders(hall) != 2) throw new InvalidOperationException("Upgrade ignored the reserve or manual crew.");
        game.SetManualConstructionStaffing(0, false);
        if (game.Builders(hall) != 1 || game.State.Citizens[builder].Workplace != hall.Id)
            throw new InvalidOperationException("Auto work changed a manual upgrade order.");
        GD.Print("Upgrade crews passed house completion, local stores, reload, lock, pause, reserves and manual orders.");
    }

    private void VerifySelectedUpgrades()
    {
        static void Require(bool pass, string reason)
        {
            if (!pass) throw new InvalidOperationException("Upgrade selection · " + reason);
        }

        Mount(Simulation.New(_rules, DefaultSeed), true);
        SetSpeed(0);
        var nation = Sim.State.Nations[0];
        var hall = Sim.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var homes = new List<Building>();
        for (int i = 0; i < 128 && homes.Count < 4; i++)
        {
            var p = nation.Capital + Point.Polar(i * Mathf.Pi / 16, 10 + i / 32 * 3);
            if (!Sim.Place(0, BuildingKind.House, p, out _)) continue;
            var home = Sim.State.Buildings.Values.Last();
            home.Progress = 1;
            home.Settlement = hall.Settlement;
            homes.Add(home);
        }
        Require(homes.Count == 4, "Four homes needed");
        var ids = homes.Select(b => b.Id).ToArray();
        var wood = Sovereign.Core.Resource.Wood;
        var stone = Sovereign.Core.Resource.Stone;
        var price = Sim.ProjectCost(homes[1], ImprovementKind.Upgrade);

        // A max-level anchor must not hide the action for the remaining houses.
        homes[0].Level = _rules.BuildingLevels[BuildingKind.House].Length;
        Sim.SetManualConstructionStaffing(0, true);
        ChooseSites([ids[0], ids[2], ids[1], ids[1]]);
        float timber = nation.Amount(wood), rock = nation.Amount(stone);
        Press(_hud!.Root, "Upgrade all · 3 selected");
        Require(_history[^1] is { Kind: Participants.Buildings, Accepted: 2, Rejected: 1 } &&
            homes[0].Improvement == null && homes[3].Improvement == null && hall.Improvement == null &&
            homes.Skip(1).Take(2).All(b => b.Improvement?.Kind == ImprovementKind.Upgrade && Sim.Builders(b) > 0),
            "Wrong targets or builders. " + _history[^1].Message);
        Require(nation.Amount(wood) == timber - 2 * price[wood] && nation.Amount(stone) == rock - 2 * price[stone],
            "Incorrect material charge");

        EquivalentSites(homes[0], false);
        Require(_sites.SetEquals(ids), "Nationwide selection");
        ShowSites();
        Press(_overlay!, "Upgrade all · 4 selected");
        Require(_history[^1] is { Accepted: 1, Rejected: 3 } && homes[3].Improvement?.Kind == ImprovementKind.Upgrade &&
            nation.Amount(wood) == timber - 3 * price[wood], "Repeated click charged a busy site");
        Press(_overlay!, "Inspect 3 skipped");
        Require(_sites.SetEquals(ids.Take(3)), "Skipped sites filter");
        CloseOverlay();
        for (int i = 0; i < 90 * _rules.TickRate && homes.Skip(1).Any(b => b.Level != 2); i++) Sim.Advance();
        Require(homes.Skip(1).All(b => b.Level == 2 && b.Improvement == null), "Auto work did not finish the group");

        Sim.SetManualConstructionStaffing(0, false);
        ChooseSites([hall.Id]);
        Press(_hud.Root, "Upgrade");
        Require(hall.Improvement?.Kind == ImprovementKind.Upgrade && Sim.Builders(hall) == 0, "Single site or manual policy");
        foreach (var home in homes) home.Level = 1;
        homes[3].Progress = .2f;
        nation.Stock[(int)wood] = price[wood];
        var orders = Sim.CommandBuildings(0, [ids[2], ids[1], ids[1], ids[3], -1], BuildingCommand.Upgrade);
        Require(orders.Count == 4 && orders.Single(o => o.Applied).Site == ids[1] &&
            nation.Amount(wood) == 0 && homes[2].Improvement == null && homes[3].Improvement == null,
            "Insufficient resources, duplicates or invalid targets");
        GD.Print("Selection upgrades passed inspector, nationwide batch, budget, skips, completion and single site.");
    }

    private static void PlaceWorkQueue(Simulation world)
    {
        Point capital = world.State.Nations[0].Capital;
        foreach (var (kind, offset) in new[] { (BuildingKind.House, new Point(-10,-6)),
                     (BuildingKind.Farm, new Point(12,1)), (BuildingKind.Farmhouse, new Point(10,-9)) })
            if (!world.Place(0, kind, capital + offset, out string reason))
                throw new InvalidOperationException(reason);
    }

    private void StageAutoWork()
    {
        Point capital = Sim.State.Nations[0].Capital;
        PlaceWorkQueue(Sim);
        _hud!.Refresh(true);
        Press(_hud.Root, "Auto work · Off");
        for (int i = 0; i < _rules.TickRate * 6; i++) Sim.Advance();
        SetSpeed(0);
        Camera.Focus(capital + new Point(-4, 0), true);
        Camera.Zoom(5);
        Camera.Animate(1, Vector2.Zero, 0);
        _hud.Refresh(true);
        Press(_hud.Root, "Queue (", exact: false);
    }
}
