namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyFrontierPatrols(Balance rules)
    {
        int day = (int)(rules.SecondsPerDay * rules.TickRate);
        foreach (bool fog in new[] { false, true })
        foreach (bool local in new[] { false, true })
        {
            var source = New(rules, 42, world: new WorldSettings(Diplomacy: true, Reconnaissance: fog,
                LocalStores: local, HostileStart: false));
            source.State.Tick = 11 * day;
            source.State.LastDay = source.Day;
            var home = source.State.Nations[0];
            home.Computer = true;
            home.MealCoverage = 1;
            source.State.Nations[1].Computer = source.State.Nations[2].Computer = false;
            var post = source.AddBuilding(1, BuildingKind.Watchtower, home.Capital + new Point(34, 0), 1);
            source.State.RoadRevision++;
            var town = source.State.Settlements.Values.Single(t => t.Capital && t.Nation == 0);
            int[] group = source.State.Citizens.Values.Where(c => c.Nation == 1).Take(3).Select(c => c.Id).ToArray();
            foreach (var c in source.State.Citizens.Values)
            {
                if (c.Nation == 1 && !group.Contains(c.Id)) continue;
                c.Unit = UnitKind.Infantry;
                c.Health = rules.Units[UnitKind.Infantry].Health;
                c.Experience = c.Nation == 1 ? 0 : 150;
                c.Happiness = c.Nation == 1 ? 65 : 90;
                c.Rations = rules.Meal * 5;
                c.Activity = Activity.Guarding;
                c.Order = Order.Hold;
                if (c.Nation == 1) c.Position = c.OrderPoint = town.Center + Point.Polar(Array.IndexOf(group, c.Id) * 2, 10);
            }
            source.RefreshPeople();
            source.Survey();
            if (fog)
            {
                home.Intel.Structures[post.Id] = source.Remember(post);
                foreach (var n in source.State.Nations) n.Intel.Nations.UnionWith([0, 1, 2]);
            }
            string initial = source.Save();
            foreach (string test in new[] { "warning", "recall", "automated", "manual", "lost", "truce", "access", "grace",
                         "reserves", "coalition", "reported ally", "hidden ally", "distant", "standard", "embarked", "vacant", "stale", "unknown", "withdraw", "conflict" })
            {
                if (!fog && test is "unknown" or "stale" or "reported ally" or "hidden ally") continue;
                var sim = Load(rules, initial);
                var country = sim.State.Nations[0];
                var visitor = sim.State.Nations[1];
                var patrol = group.Select(id => sim.State.Citizens[id]).ToArray();
                void Check(bool ok, string reason)
                {
                    if (!ok) throw new InvalidOperationException($"Frontier {test}, fog={fog}, local={local}. {reason}. {sim.WarAssessment(0)}");
                }
                void Sign(int a, int b, TreatyKind kind)
                {
                    var offer = sim.ProposeTreaty(a, b, kind, 18).Offer;
                    Check(offer is not null && sim.AnswerTreaty(b, offer.Id, true) is null, "Fixture treaty failed");
                }
                switch (test)
                {
                    case "stale":
                        country.Intel.Structures[post.Id] = source.Remember(post) with { SeenDay = 1 };
                        break;
                    case "unknown": country.Intel.Nations.Remove(1); break;
                    case "reserves": country.Stock[(int)Resource.Gold] = 0; break;
                    case "truce": Sign(0, 1, TreatyKind.NonAggression); break;
                    case "access": Sign(1, 0, TreatyKind.MilitaryAccess); break;
                    case "grace":
                        Sign(1, 0, TreatyKind.MilitaryAccess);
                        sim.State.Treaties.Values.Single().Ended = sim.Day - 3;
                        break;
                    case "reported ally":
                    case "hidden ally":
                        Sign(1, 2, TreatyKind.DefensiveAlliance);
                        if (test == "hidden ally") country.Intel.Nations.Remove(2);
                        sim.State.Missions.Add(991, new IntelligenceMission
                        {
                            Id = 991, Nation = 0, Target = 2, Stage = MissionStage.Delivered,
                            Report = new(ReportSubject.Forces, 2, sim.Day, 15, 20, .8f, "Frontier")
                        });
                        break;
                    case "coalition":
                        Sign(1, 2, TreatyKind.DefensiveAlliance);
                        foreach (var ally in sim.State.Citizens.Values.Where(p => p.Nation == 2))
                            ally.Position = town.Center + new Point(0, 12);
                        break;
                    case "automated": visitor.Computer = true; break;
                    case "distant": patrol[0].Position = visitor.Capital; break;
                    case "standard": patrol[0].Unit = UnitKind.FlagBearer; break;
                    case "embarked": patrol[0].Embarked = 1; break;
                    case "vacant": sim.State.Settlements[town.Id].Residents = 0; break;
                }
                var start = patrol.Select(c => c.Position).ToArray();
                sim.ReviewStrategicWars();
                Check(sim.State.Wars.Count == 0, "First contact escalated immediately");
                if (test is "reported ally" or "hidden ally")
                {
                    var control = Load(rules, initial);
                    control.ReviewStrategicWars();
                    float extra = sim.WarAssessment(0)!.Opposition - control.WarAssessment(0)!.Opposition;
                    bool known = test == "reported ally";
                    Check(Math.Abs(extra - (known ? 16 : 0)) < .001f && (country.Demand is null) == known,
                        "Defence assessment ignored contact or counted a reported army twice");
                    continue;
                }
                if (test is not ("warning" or "recall" or "automated" or "manual" or "lost" or "withdraw" or "conflict"))
                {
                    Check(country.Demand is null, "Protected or insufficient pressure triggered a threat");
                    continue;
                }
                var pending = country.Demand;
                Check(pending is { Purpose: DemandPurpose.WithdrawPatrol } && pending.PressuredTown == town.Id &&
                    pending.Mine == post.Id && pending.Deadline == sim.Day + rules.Conflict.DemandDays &&
                    !sim.State.DiplomaticOffers.Values.Any(o => o.Kind is TreatyKind.IronSupply or TreatyKind.FreightAccess) &&
                    sim.FrontierPatrol(1, 0).SequenceEqual(group) && sim.FrontierPatrol(2, 0).Length == 0,
                    "Missing a specific patrol, post, or deadline");
                Check(patrol.Select(c => c.Position).SequenceEqual(start), "A diplomatic response teleported a soldier");
                if (test != "automated") Check(patrol.All(c => !c.Moving), "A player was forced to withdraw");
                switch (test)
                {
                    case "warning":
                        Sign(1, 0, TreatyKind.MilitaryAccess);
                        break;
                    case "manual":
                        patrol[0].ManualMilitaryOrder = true;
                        patrol[1].Company = 4;
                        patrol[2].Orders.Add(new(Order.Move, town.Center, Formation.Line));
                        Check(sim.RecallFrontierGuards(1, 0) == 0 && patrol.All(c => !c.Moving), "Recall overrode another order");
                        continue;
                    case "recall":
                    case "automated":
                        if (test == "recall") Check(sim.RecallFrontierGuards(1, 0) == group.Length, "No player withdrawal");
                        Check(patrol.All(c => c.Moving && c.Order == Order.Move) && sim.RecallFrontierGuards(1, 0) == 0,
                            "Repeated or missing withdrawal order");
                        for (int step = 0; step < day; step++) sim.AdvanceMovement(4);
                        Check(patrol.All(c => c.Position.DistanceTo(town.Center) > rules.Conflict.FrontierRadius),
                            "Guards failed to walk away");
                        break;
                    case "lost":
                        if (fog) country.Intel.Structures.Remove(post.Id);
                        else sim.State.Buildings[post.Id].Health = 0;
                        break;
                    case "withdraw": patrol[0].Position = visitor.Capital; break;
                    case "conflict":
                        sim.State.Tick = (pending!.Deadline - 1L) * day - 1;
                        sim.State.LastDay = sim.Day;
                        var replay = Load(rules, sim.Save());
                        sim.Advance();
                        replay.Advance();
                        Check(sim.Save() == replay.Save(), "Reload one tick before the decision changed the outcome");
                        sim.ReviewStrategicWars();
                        Check(sim.State.Wars.Count == 1 && sim.MayFight(0, 1) && country.Demand is null &&
                            sim.State.Wars.Values.Single().PressuredTown == town.Id &&
                            sim.State.Wars.Values.Single().ObjectiveSite == post.Id &&
                            sim.State.History.Count(e => e.Cause.StartsWith("War declared")) == 1, "Missing or duplicate limited war");
                        foreach (var c in patrol) c.Position = visitor.Capital;
                        sim.ReviewWarExhaustion();
                        var peace = sim.State.DiplomaticOffers.Values.SingleOrDefault(o => o.Kind == TreatyKind.WhitePeace);
                        Check(peace is { Proposer: 0, Receiver: 1 } && sim.AnswerTreaty(1, peace.Id, true) is null &&
                            !sim.MayFight(0, 1), "Relieving the frontier did not lead to a peace offer");
                        continue;
                }
                sim.State.Tick += day;
                sim.ReviewStrategicWars();
                Check(country.Demand is null && sim.State.Wars.Count == 0, "Warning stayed active without evidence");
            }
        }
        Console.WriteLine("Frontier patrols verified warning, access, restraint, recall, limited war, peace and reload in both stock and visibility modes.");
    }
}
