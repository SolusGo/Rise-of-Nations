namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyAlliedRelief(Balance rules)
    {
        int day = (int)(rules.SecondsPerDay * rules.TickRate);
        foreach (bool fog in new[] { false, true })
        {
            var game = New(rules, 42, world: new WorldSettings(Nations: 4, Diplomacy: true, Reconnaissance: fog));
            var state = game.State;
            state.Tick = 236L * day;
            state.LastDay = game.Day;
            foreach (var n in state.Nations)
            {
                n.Computer = false;
                if (n.Id != 3) n.Intel.Nations.UnionWith([0, 1, 2]);
            }
            static void Sign(Simulation sim, int a, int b, TreatyKind kind)
            {
                var request = sim.ProposeTreaty(a, b, kind, 30);
                if (request.Offer == null || sim.AnswerTreaty(b, request.Offer.Id, true) != null)
                    throw new InvalidOperationException(request.Problem ?? "Failed to sign fixture agreement.");
            }
            // The aggressor began its war before the defensive pact existed.
            if (game.DeclareWar(1, 2, "Coastal dispute") != null) throw new InvalidOperationException("Missing dispute.");
            var war = state.Wars.Values.Single();
            Sign(game, 0, 2, TreatyKind.DefensiveAlliance);
            var ally = state.Nations[0];
            ally.Computer = true;
            var town = state.Settlements.Values.Single(s => s.Nation == 2);
            town.Center = ally.Capital + new Point(34, 0);
            town.OccupationDays = 3;
            town.OccupyingNation = 1;
            state.Tick += 3 * day;
            state.LastDay = game.Day;
            ally.Stock[(int)Resource.Iron] = 40;
            ally.Stock[(int)Resource.Food] = 600;
            for (int i = 0; i < 5; i++) game.AddCitizen(0, ally.Capital + Point.Polar(i * 1.25f, 5), 24);
            var patrol = state.Citizens.Values.Where(p => p.Nation == 1).Take(3).ToArray();
            foreach (var p in state.Citizens.Values.Where(p => p.Nation == 0).Concat(patrol))
            {
                game.Release(p);
                p.Unit = UnitKind.Infantry;
                p.Order = Order.Hold;
                p.Activity = Activity.Guarding;
                p.Health = rules.Units[UnitKind.Infantry].Health;
                p.Experience = p.Nation == 0 ? 175 : 0;
                p.Happiness = 92;
                if (p.Nation == 1) p.Position = p.OrderPoint = town.Center + Point.Polar(p.Id * 2, 6);
            }
            var scout = state.Citizens.Values.First(c => c.Nation == 0);
            scout.Position = town.Center + new Point(-9, 0);
            scout.ManualMilitaryOrder = true;
            game.RefreshPeople();
            game.Survey();
            string initial = game.Save();
            foreach (string branch in new[] { "pact", "mediation", "hunger", "hidden", "deployed", "ceasefire",
                "withdrawal", "appeal", "stale", "join", "manual" })
            {
                if (!fog && branch == "hidden" || fog && branch == "mediation") continue;
                var sim = Load(rules, initial);
                var owner = sim.State.Nations[0];
                var front = sim.State.Wars[war.Id];
                var place = sim.State.Settlements[town.Id];
                void Check(bool ok, string why)
                {
                    if (!ok) throw new InvalidOperationException($"Relief {branch}, fog={fog}. {why} · {sim.WarAssessment(0)}");
                }
                switch (branch)
                {
                    case "pact": Sign(sim, 0, 1, TreatyKind.NonAggression); break;
                    case "mediation": sim.FoundOrganisation(0, OrganisationKind.RegionalLeague); break;
                    case "hidden":
                        sim.State.Citizens[scout.Id].Position = owner.Capital;
                        place.Center = sim.State.Nations[2].Capital;
                        foreach (var p in patrol) sim.State.Citizens[p.Id].Position = place.Center;
                        sim.RefreshPeople();
                        sim.Survey();
                        break;
                    case "hunger": owner.MealCoverage = .6f; break;
                    case "deployed":
                        foreach (var soldier in sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(7))
                            soldier.ManualMilitaryOrder = true;
                        break;
                    case "manual":
                        owner.Computer = false;
                        string before = sim.Save();
                        Check(sim.ReliefCalls(0, 2).Count() == 1 && sim.Save() == before, "Preview changed the world");
                        Check(sim.JoinRelief(0, front.Id, place.Id) == null && owner.Operation == null &&
                            sim.JoinRelief(0, front.Id, place.Id) != null && sim.MayFight(0, 1), "Manual intervention");
                        continue;
                }
                sim.ReviewStrategicWars();
                if (branch is "pact" or "mediation" or "hidden" or "hunger" or "deployed")
                {
                    Check(owner.Demand == null && !sim.MayFight(0, 1), "Spurious warning");
                    if (branch == "mediation")
                        Check(sim.State.Organisations.Values.Single().Motions.Values.Single().MediationWar == war.Id, "Failed mediation");
                    if (branch is "pact" or "hidden")
                        Check(sim.JoinRelief(0, front.Id, place.Id) != null, "Invalid manual relief");
                    continue;
                }
                Check(owner.Demand is { Purpose: DemandPurpose.LiftOccupation } notice && notice.ReliefWar == war.Id &&
                    notice.PressuredTown == town.Id && !sim.MayFight(0, 1), "Missing warning");
                if (branch == "withdrawal")
                {
                    sim.State.Citizens[patrol[0].Id].ManualMilitaryOrder = true;
                    Check(sim.OccupationGuards(1, 0).Length == 3 && sim.WithdrawOccupationGuards(1, 0) == 2 &&
                        !sim.State.Citizens[patrol[0].Id].Moving, "Withdrawal commandeered guards");
                    place.OccupyingNation = null;
                }
                if (branch == "ceasefire")
                {
                    Sign(sim, 1, 2, TreatyKind.WhitePeace);
                    Check(front.Ended != null, "Ceasefire failed");
                }
                if (branch == "stale") sim.State.Treaties.Values.Single().Ended = sim.Day;
                if (branch == "appeal") Sign(sim, 1, 0, TreatyKind.NonAggression);
                sim.State.Tick += rules.Conflict.DemandDays * day;
                var restored = Load(rules, sim.Save());
                sim.ReviewStrategicWars();
                restored.ReviewStrategicWars();
                Check(sim.Save() == restored.Save() && owner.Demand == null, "Deadline replay");
                if (branch != "join")
                {
                    Check(!sim.MayFight(0, 1), "Relief survived a resolution");
                    continue;
                }
                Check(sim.State.Wars.Count == 1 && front.Defenders.SetEquals([0, 2]) && front.Accounts!.ContainsKey(0) &&
                    owner.Operation?.ReliefWar == war.Id && !owner.Operation.Participants!.Contains(scout.Id) &&
                    sim.State.Citizens[scout.Id].ManualMilitaryOrder && sim.MayFight(0, 1) && !sim.MayFight(0, 2),
                    "Wrong parties, commands, or accounts");
                Check(!sim.KnownHistory(3).Any(e => e.Cause.Contains("joined the defence")), "Bystander notification");
                var continuation = Load(rules, sim.Save());
                place.OccupyingNation = continuation.State.Settlements[place.Id].OccupyingNation = null;
                sim.ReviewStrategicWars();
                continuation.ReviewStrategicWars();
                Check(sim.Save() == continuation.Save() && owner.Operation == null && sim.MayFight(1, 2), "Mission recall");
                Sign(sim, 1, 2, TreatyKind.WhitePeace);
                Check(!sim.MayFight(0, 1) && !sim.MayFight(2, 1), "War survived peace between principals");
            }
        }
        Console.WriteLine("PASS allied occupation, warning, mediation, truce, recall, manual orders, fog and reloaded coalition");
    }
}
