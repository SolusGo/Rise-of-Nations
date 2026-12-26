namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyServiceOaths(Balance rules)
    {
        var profiles = rules.Nations.CampaignProfiles(3, 42);
        profiles[0] = profiles[0] with { Government = Government.Monarchy, Traits = [] };
        profiles[1] = profiles[1] with { Government = Government.Commonwealth, Traits = [] };
        foreach (bool local in new[] { false, true })
        {
            var game = New(rules, 42, profiles, world: new WorldSettings(LocalStores: local));
            var nation = game.State.Nations[0];
            var office = nation.Leader!;
            var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
            var barracks = game.AddBuilding(0, BuildingKind.Barracks, hall.Position + new Point(12, 0), 1);
            var family = game.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != office.Citizen).ToArray();
            var heir = family[0];
            heir.Parent = office.Citizen;
            heir.Age = 22;
            foreach (var worker in family.Skip(1)) worker.WorkOrder = WorkerOrder.Hold;
            family[1].Workplace = barracks.Id;
            game.RefreshAssignments();
            if (game.PresumptiveHeir(0) != heir || game.PresumptiveHeir(1) is not null)
                throw new InvalidOperationException("Protection must follow the actual family line.");
            string? Volunteer(Citizen c) => game.ConfirmService(0, barracks.Id, UnitKind.Scout, c.Id, office, heir.Id);
            var king = game.State.Citizens[office.Citizen];
            string original = game.Save();
            if (game.Recruit(0, barracks.Id, UnitKind.Scout, enlist: true) is null ||
                game.Recruit(0, barracks.Id, UnitKind.Scout) is null || Volunteer(family[1]) is null ||
                game.ConfirmService(0, barracks.Id, UnitKind.Scout, king.Id, office, 0) is null ||
                game.Save() != original)
                throw new InvalidOperationException("An ordinary order, stale oath or substitution enlisted someone.");
            heir.WorkOrder = WorkerOrder.Hold;
            if (Volunteer(heir) is null) throw new InvalidOperationException("A direct order must take precedence.");
            heir.WorkOrder = WorkerOrder.Automatic;
            var royal = Load(rules, original);
            if (royal.ConfirmService(0, barracks.Id, UnitKind.Scout, king.Id, office, heir.Id) is not null ||
                royal.State.Buildings[barracks.Id].Queue.Single().Citizen != king.Id ||
                royal.State.Nations[0].Leader != office)
                throw new InvalidOperationException("The volunteered leader lost office or sent a substitute.");
            if (Volunteer(heir) is { } problem) throw new InvalidOperationException(problem);
            var restored = Load(rules, game.Save());
            if (restored.State.Buildings[barracks.Id].Queue.Single().Citizen != heir.Id ||
                !restored.State.Citizens[heir.Id].Reserved || game.Save() != restored.Save())
                throw new InvalidOperationException("A voluntary enlistment changed on reload.");
            foreach (var sim in new[] { game, restored })
            {
                sim.State.Citizens[king.Id].Health = 0;
                sim.ReviewLeadership();
                if (sim.State.Nations[0].Leader!.Citizen != heir.Id || sim.PresumptiveHeir(0)?.Id == heir.Id)
                    throw new InvalidOperationException("Serving heir lost succession rights.");
            }
            if (game.Save() != restored.Save()) throw new InvalidOperationException("Succession diverged on reload.");
        }
    }
}
