namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyPassageDecisions(Balance rules)
    {
        int ticks = (int)(rules.TickRate * rules.SecondsPerDay);
        foreach (bool fog in new[] { false, true })
        foreach (bool local in new[] { false, true })
        {
            var source = New(rules, 42, world: new WorldSettings(Diplomacy: true, Reconnaissance: fog,
                LocalStores: local, HostileStart: false));
            var country = source.State.Nations[0];
            source.State.Tick = 11 * ticks;
            source.State.LastDay = source.Day;
            source.State.Nations[1].Computer = source.State.Nations[2].Computer = false;
            country.Computer = true;
            country.MealCoverage = 1;
            country.Stock[(int)Resource.Iron] = 50;
            foreach (var soldier in source.State.Citizens.Values.Where(c => c.Nation == 0))
            {
                soldier.Unit = UnitKind.Infantry;
                soldier.Health = rules.Units[UnitKind.Infantry].Health;
                soldier.Experience = 150;
                soldier.Happiness = 90;
                soldier.Rations = rules.Meal * 5;
                soldier.Activity = Activity.Guarding;
                soldier.Order = Order.Hold;
            }

            // The gate facing the capital is the only entrance.
            var town = source.AddSettlement(0, country.Capital + new Point(0, 24), 0, "Riverside");
            town.Residents = 5;
            var gate = source.AddBuilding(1, BuildingKind.Gate, town.Center - new Point(0, 8), 1);
            for (int x = -4; x <= 4; x++)
            for (int y = -4; y <= 4; y++)
                if (Math.Max(Math.Abs(x), Math.Abs(y)) == 4 && (x != 0 || y != -4))
                    source.AddBuilding(1, BuildingKind.Wall, town.Center + new Point(x * 2, y * 2), 1);
            source.RefreshPeople();
            source.Survey();
            if (fog)
            {
                country.Intel.Structures[gate.Id] = source.Remember(gate);
                foreach (var nation in source.State.Nations) nation.Intel.Nations.UnionWith([0, 1, 2]);
            }
            var pass = new Treaty { Id = source.State.NextDiplomaticId++, Proposer = 0, Receiver = 1,
                Kind = TreatyKind.MilitaryAccess, Since = 1, Expires = 18, Ended = source.Day - 3 };
            source.State.Treaties.Add(pass.Id, pass);
            town.CapitalAccess = false;
            if (!source.HasCapitalRoute(town)) throw new InvalidOperationException("The gate did not honour withdrawal grace.");
            source.ReviewStrategicWars();
            if (country.Demand != null) throw new InvalidOperationException("Grace triggered a passage ultimatum.");
            source.State.Tick += 3 * ticks;
            source.State.LastDay = source.Day;
            if (source.HasCapitalRoute(town)) throw new InvalidOperationException("Expired gate access still reached Riverside.");
            source.ReviewStrategicWars();
            if (country.Demand is not { Purpose: DemandPurpose.RestorePassage } request ||
                request.PassageTown != town.Id || request.Mine != gate.Id || !request.Reason.Contains(town.Name))
                throw new InvalidOperationException($"No specific passage request, fog={fog}, local={local}. {source.WarAssessment(0)}");

            string pending = source.Save();
            foreach (string scenario in new[] { "blocked", "renewed", "empty", "abandoned", "transferred",
                         "opened", "replaced", "legacy", "legacy restored" })
            {
                var sim = Load(rules, pending);
                var owner = sim.State.Nations[0];
                var original = sim.State.Settlements[town.Id];
                if (scenario.StartsWith("legacy"))
                {
                    owner.Demand = request with { PassageTown = 0 };
                    if (sim.Save().Contains("\"PassageTown\"")) throw new InvalidOperationException("Legacy save shape changed.");
                }
                if (scenario == "renewed")
                {
                    var offer = sim.State.DiplomaticOffers.Values.Single(t => t.Kind == TreatyKind.MilitaryAccess);
                    if (sim.AnswerTreaty(1, offer.Id, true) is not null || !sim.HasCapitalRoute(original))
                        throw new InvalidOperationException("Passage renewal failed.");
                }
                if (scenario == "empty") original.Residents = 0;
                if (scenario == "abandoned") original.AbandonedDay = sim.Day;
                if (scenario == "transferred") original.Nation = 2;
                if (scenario is "opened" or "legacy restored")
                {
                    // Leave the known gate intact, and deliberately keep the
                    // old settlement report until the next loyalty sample.
                    foreach (var wall in sim.State.Buildings.Values.Where(b => b.Kind == BuildingKind.Wall &&
                                 b.Position.DistanceTo(original.Center + new Point(8, 0)) < 3)) wall.Health = 0;
                    sim.State.RoadRevision++;
                    if (original.CapitalAccess || !sim.HasCapitalRoute(original))
                        throw new InvalidOperationException("Opening the wall did not restore travel.");
                }
                if (scenario == "replaced")
                {
                    original.AbandonedDay = sim.Day;
                    var replacement = sim.AddSettlement(0, original.Center, 0, "Newford");
                    replacement.Residents = 3;
                    replacement.CapitalAccess = false;
                }
                if (scenario == "legacy")
                {
                    sim.ReviewStrategicWars();
                    if (owner.Demand?.PassageTown != town.Id) throw new InvalidOperationException("Legacy demand lost its town.");
                }
                sim.State.Tick = (request.Deadline - 1L) * ticks;
                sim.State.LastDay = sim.Day;
                var reload = Load(rules, sim.Save());
                foreach (var branch in new[] { sim, reload })
                {
                    branch.ReviewStrategicWars();
                    bool conflict = scenario is "blocked" or "legacy";
                    if (branch.MayFight(0, 1) != conflict || branch.State.Nations[0].Demand is not null ||
                        scenario is "opened" or "legacy restored" &&
                        branch.WarAssessment(0)?.Decision.StartsWith("No confirmed settlement") != true)
                        throw new InvalidOperationException($"Passage {scenario}, fog={fog}, local={local}. {branch.WarAssessment(0)}");
                }
                if (sim.Save() != reload.Save()) throw new InvalidOperationException($"Passage {scenario} diverged on load.");
            }
        }
        Console.WriteLine("Walled town, passage grace, renewed and restored access, legacy demands and deadline reload passed.");
    }
}
