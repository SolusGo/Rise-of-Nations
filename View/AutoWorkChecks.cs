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
        GD.Print("Auto work passed placement, persistence, completion, locks, reserves and manual orders.");
    }

    private static void PlaceWorkQueue(Simulation world)
    {
        Point capital = world.State.Nations[0].Capital;
        foreach (var (kind, offset) in new[] { (BuildingKind.House, new Point(-8,-6)),
                     (BuildingKind.Farm, new Point(12,1)), (BuildingKind.Farmhouse, new Point(10,-8)) })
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
