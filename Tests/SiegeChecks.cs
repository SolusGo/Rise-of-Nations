using Sovereign.Core;

internal static class SiegeChecks
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    public static void Run(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var sim = Simulation.New(rules, 42, world: new WorldSettings(LocalStores: local));
            foreach (var country in sim.State.Nations)
            {
                country.Computer = false;
                country.ConstructionAutomation = false;
            }
            var nation = sim.State.Nations[0];
            var hall = sim.State.Buildings.Values.First();
            Building Finish(BuildingKind kind, Point at)
            {
                Check(sim.Place(0, kind, at, out string problem), problem);
                var site = sim.State.Buildings.Values.Last();
                site.Progress = 1;
                site.Health = rules.Buildings[kind].Health;
                site.SiteMaterials = null;
                sim.State.RoadRevision++;
                return site;
            }
            var yard = Finish(BuildingKind.Barracks, nation.Capital + new Point(-13, 0));
            Point gatePosition = hall.Position + new Point(0, 11);
            var gate = Finish(BuildingKind.Gate, gatePosition);
            for (int i = -3; i <= 3; i++)
                if (i != 0) Finish(BuildingKind.Wall, gatePosition + new Point(i * Simulation.WallSpacing, 0));
            foreach (var section in sim.State.Buildings.Values.Where(b => Simulation.IsRampart(b.Kind)))
                section.Nation = 1;
            gate.GateClosed = true;
            sim.State.RoadRevision++;
            var squad = sim.State.Citizens.Values.Where(c => c.Nation == 0).OrderBy(c => c.Id).Take(2).ToArray();
            int[] ids = squad.Select(c => c.Id).ToArray();
            for (int i = 0; i < squad.Length; i++)
            {
                var person = squad[i];
                person.Unit = UnitKind.Infantry;
                person.Stance = SoldierStance.Advance;
                person.Order = Order.Hold;
                person.Position = sim.BuildingEntrance(yard) + new Point(i, 1);
                person.Rations = 5;
            }
            Check(sim.EquipRam(0, ids) is not null, "A ram requires iron.");
            nation.Stock[(int)Resource.Iron] = 10;
            if (local) hall.Inventory![(int)Resource.Iron] = 10;
            var planning = Simulation.Load(rules, sim.Save());
            planning.State.Nations[0].Computer = true;
            planning.CheckGatePlan(ids, gate.Id);
            float wood = nation.Amount(Resource.Wood);
            Check(sim.EquipRam(0, [ids[0]]) is not null && sim.EquipRam(1, ids) is not null, "An invalid crew drew equipment.");
            string? issue = sim.EquipRam(0, ids);
            Check(issue is null, issue ?? "Unable to equip the crew.");
            Check(sim.EquipRam(0, ids) is not null && Math.Abs(nation.Amount(Resource.Wood) - (wood - 24)) < .001f &&
                nation.Amount(Resource.Iron) == 6 && (!local || sim.LocalStock(hall, Resource.Iron) == 6),
                "Issuing one ram must deduct supplies exactly once.");
            for (int i = 0; i < squad.Length; i++)
                squad[i].Position = squad[i].OrderPoint = gatePosition + new Point(i - .5f, 8);
            Check(sim.BlocksMovement(0, gatePosition), "A closed gate must block hostile soldiers.");
            var objective = new FieldTarget(gate.Id, 1, true);
            Check(sim.Command(0, ids, Order.Focus, gatePosition, Formation.Line, objective: objective) == 2,
                "The gate frontage is reachable.");
            string start = sim.Save();
            var plain = Simulation.Load(rules, start);
            plain.State.Citizens[ids[0]].RamBlows = 0;
            var roadTest = Simulation.Load(rules, start);
            var decoy = new Building { Id = roadTest.State.NextId++, Nation = 1, Kind = BuildingKind.Road,
                Position = gatePosition + new Point(0, 2), Health = 99, Progress = 1 };
            roadTest.State.Buildings.Add(decoy.Id, decoy);
            var attacker = roadTest.State.Citizens[ids[0]];
            attacker.Position = gatePosition + new Point(0, 2.5f);
            attacker.Order = Order.AttackMove;
            attacker.Objective = null;
            roadTest.State.Citizens[ids[1]].Stance = SoldierStance.Passive;
            for (int i = 0; i < rules.TickRate; i++) roadTest.Advance();
            Check(decoy.Health == 99 && roadTest.State.Buildings[gate.Id].Health < gate.Health,
                "Attack-move should strike the gate instead of the road underfoot.");
            var lone = Simulation.Load(rules, start);
            lone.State.Citizens[ids[1]].Stance = SoldierStance.Passive;
            Simulation? restored = null;
            int elapsed = 0;
            while (elapsed++ < 24 * rules.TickRate && sim.State.Buildings.ContainsKey(gate.Id))
            {
                sim.Advance();
                plain.Advance();
                lone.Advance();
                restored?.Advance();
                if (sim.State.Buildings.ContainsKey(gate.Id))
                    Check(squad.All(p => p.Position.Y > gatePosition.Y), "A melee attacker walked through an intact gate.");
                if (restored is null && squad[0].RamBlows < Simulation.RamLife)
                    restored = Simulation.Load(rules, sim.Save());
            }
            Check(restored is not null && restored.Save() == sim.Save(), "A supported ram must strike and replay identically.");
            Check(!sim.State.Buildings.ContainsKey(gate.Id) && !sim.BlocksMovement(0, gate.Position) &&
                plain.State.Buildings.ContainsKey(gate.Id), "The ram must open the crossing faster than ordinary infantry.");
            Check(lone.State.Citizens[ids[0]].RamBlows == Simulation.RamLife &&
                lone.State.Buildings[gate.Id].Health < rules.Buildings[gate.Kind].Health,
                "An unsupported carrier uses ordinary attacks and preserves the ram.");
            Console.WriteLine($"Closed gate, local stores {local}, breached in {elapsed - 1} ticks, " +
                $"{squad[0].RamBlows} blows left. Unassisted infantry still face {plain.State.Buildings[gate.Id].Health:0} gate health.");
        }
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal void CheckGatePlan(int[] ids, int gate)
        {
            var nation = State.Nations[0];
            var hall = State.Buildings.Values.First();
            var squad = ids.Select(id => State.Citizens[id]).ToArray();
            var doctrine = new DoctrineRule(.3f, .1f, .1f, .1f, .55f, 2, 3, .2f);
            StrategicOperation(nation, hall, 5, squad, [], doctrine);
            if (nation.Operation?.Target != gate || !squad.Any(person => person.RamBlows == RamLife))
                throw new InvalidOperationException($"AI must identify and prepare the gate assault. {nation.PlanningNote}");
        }
    }
}
