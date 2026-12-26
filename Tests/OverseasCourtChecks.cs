namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyOverseasCourt(Balance rules)
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        var game = New(rules, 42, world: new WorldSettings(Diplomacy: true, Reconnaissance: true, Geography: Geography.IslandRealms));
        foreach (var country in game.State.Nations)
        {
            country.Computer = false;
            country.ConstructionAutomation = false;
        }
        var state = game.State;
        var nation = state.Nations[0];
        nation.Intel.Nations.Add(1);
        state.Nations[1].Intel.Nations.Add(0);
        var home = game.CourtSeat(nation)!;
        int leaderId = nation.Leader!.Citizen;
        var leader = state.Citizens[leaderId];
        var (offer, error) = game.ProposeTreaty(1, 0, TreatyKind.Protectorate, 24);
        Check(offer is not null && game.AnswerTreaty(0, offer.Id, true) is null, error ?? "Protector refused");
        Building Port(int owner)
        {
            var center = state.Nations[owner].Capital;
            var shore = Enumerable.Range(0, 250).Select(i => center + Point.Polar(i * 2.399963f, 22 + MathF.Sqrt(i) * 3))
                .First(p => game.Terrain.Walkable(p) && game.Berth(p) is not null &&
                    game.Terrain.Slope(p) <= .4f && game.Navigation.Route(center, p).Count > 0);
            var dock = game.AddBuilding(owner, BuildingKind.Dock, shore, 1);
            dock.Settlement = game.CourtSeat(state.Nations[owner])!.Settlement;
            return dock;
        }
        var source = Port(0);
        var target = Port(1);
        home.Progress = .5f;
        int day = (int)(rules.TickRate * rules.SecondsPerDay);
        for (int i = 0; i < 3 * day; i++) game.Advance();
        Check(nation.Exile?.Host == 1, "An island protector should recognise the displaced government.");
        game.ReleaseWorkers(0, [leaderId]);
        Check(game.EvacuateLeader(0) is not null && leader.Court is null, "Missing ship created a crossing.");
        var sailors = state.Citizens.Values.Where(c => c.Nation == 0 && c.Id != leaderId && game.CanOrder(c, 0))
            .Take(rules.Vessels[VesselKind.TroopTransport].Crew).ToArray();
        var ship = new Vessel { Id = state.NextId++, Nation = 0, Kind = VesselKind.TroopTransport,
            Health = 175, Position = game.Berth(source.Position)!.Value, HomePort = source.Id,
            Crew = sailors.Select(c => c.Id).ToArray() };
        state.Vessels.Add(ship.Id, ship);
        foreach (var person in sailors)
        {
            game.Release(person);
            person.Embarked = ship.Id;
        }
        ship.Hold[0] = 1;
        Check(game.EvacuateLeader(0) is not null, "Loaded ship commandeered.");
        ship.Hold[0] = 0;
        var hidden = Load(rules, game.Save());
        hidden.State.Nations[0].Intel.Structures.Remove(target.Id);
        Check(hidden.EvacuateLeader(0) is not null, "A hidden port offered a crossing.");
        hidden.State.Nations[0].Intel.Structures[target.Id] = hidden.Remember(target);
        Check(hidden.EvacuateLeader(0) is null, "A charted port should allow passage.");
        nation.Intel.Structures[target.Id] = game.Remember(target);
        var shortCrew = Load(rules, game.Save());
        shortCrew.State.Citizens[ship.Crew[0]].Embarked = 0;
        Check(shortCrew.EvacuateLeader(0) is not null, "A missing crew member was counted twice.");
        var automatic = Load(rules, game.Save());
        automatic.State.Nations[0].Computer = true;
        automatic.ReviewExile(automatic.State.Nations[0], false);
        Check(automatic.State.Vessels[ship.Id].Passage?.Leader == leaderId, "Autonomous passage missing.");

        var position = leader.Position;
        string? problem = game.EvacuateLeader(0);
        Check(problem is null && leader.Position == position && leader.Moving &&
            ship.Passage?.Leader == leaderId && !ship.Moving && ship.Passengers.Length == 0,
            $"No physical boarding order. {problem} Cargo {leader.Cargo}");
        Check(!game.Sail(0, ship.Id, game.Berth(target.Position)!.Value) && !game.ReadyTransport(0, ship.Id, out _) &&
            game.TransferShipCargo(0, ship.Id, source.Id, Resource.Food, 1, true) == 0, "Passage lost its ship.");
        var cancelled = Load(rules, game.Save());
        cancelled.ReleaseWorkers(0, [leaderId]);
        Check(cancelled.State.Vessels[ship.Id].Passage is null && cancelled.State.Nations[0].Exile is not null,
            "Cancellation lost recognition or stranded a reserved vessel.");

        void Until(Simulation run, Func<Citizen, bool> condition, string phase)
        {
            var holder = run.State.Citizens[leaderId];
            for (int i = 0; i < day * 6 && !condition(holder); i++) run.Advance();
            Check(condition(holder), $"Court failed at {phase} day {run.Day} at {holder.Position} {holder.Court} " +
                $"ship {run.State.Vessels[ship.Id].Position} {run.State.Vessels[ship.Id].Passage}.");
        }
        Until(game, c => c.Embarked == ship.Id, "embarkation");
        for (int i = 0; i < rules.TickRate; i++) game.Advance();
        Check(leader.Position == ship.Position && ship.Moving && ship.Passengers.SequenceEqual([leaderId]),
            "The leader should travel aboard the actual transport.");
        var saved = game.Save();
        var closed = Load(rules, saved);
        closed.State.Buildings[target.Id].Progress = .5f;
        closed.State.Buildings[source.Id].Progress = .5f;
        var waiting = closed.State.Vessels[ship.Id];
        for (int i = 0; i < rules.TickRate * 3; i++) closed.Advance();
        Check(!waiting.Moving && waiting.Passage?.Destination == 0 && waiting.Passengers.SequenceEqual([leaderId]) &&
            closed.State.Citizens[leaderId].Position == waiting.Position, "No safe quay should mean holding aboard.");
        closed.State.Buildings[source.Id].Progress = 1;
        Until(closed, c => c.Embarked == 0 && c.Court is null, "port reopened");
        foreach (string reason in new[] { "quay lost", "pact ended", "restored" })
        {
            var diverted = Load(rules, saved);
            if (reason == "quay lost") diverted.State.Buildings[target.Id].Health = 0;
            else if (reason == "pact ended") diverted.State.Treaties[offer!.Id].Expires = diverted.Day;
            else
            {
                diverted.State.Buildings[home.Id].Progress = 1;
                diverted.ReviewExile(diverted.State.Nations[0], true);
            }
            Until(diverted, c => c.Embarked == 0 && c.Court is null, reason);
            Check(diverted.SameShore(diverted.State.Citizens[leaderId].Position, home.Position) &&
                diverted.State.Vessels[ship.Id].Passengers.Length == 0, "Failed diversion to a safe domestic quay.");
        }
        var rescue = Load(rules, saved);
        var wreck = rescue.State.Vessels[ship.Id];
        var boat = rescue.PatrolFixture(0, VesselKind.TroopTransport, wreck.Position);
        wreck.Health = 0;
        rescue.AdvanceVessels(true);
        var rescued = rescue.State.Citizens[leaderId];
        Check(rescued.Court is null && rescued.Embarked == boat.Id && rescued.RescuedFrom == wreck.Id &&
            boat.Passengers.Count(id => id == leaderId) == 1, "Loss at sea bypassed rescue.");

        var replay = Load(rules, saved);
        foreach (var run in new[] { game, replay })
        {
            Until(run, c => c.Court?.Arrived == true, "safe seat");
            var vessel = run.State.Vessels[ship.Id];
            var person = run.State.Citizens[leaderId];
            Check(vessel.Passage is null && person.Embarked == 0 && person.Nation == 0 &&
                person.Position.DistanceTo(run.State.Nations[1].Capital) < 12, "Leader missing at refuge.");
            run.State.Buildings[home.Id].Progress = 1;
            Until(run, c => c.Embarked == vessel.Id && c.Court?.Returning == true, "homeward sailing");
            Until(run, c => c.Embarked == 0 && c.Court is null, "home restored");
            Check(person.Position.DistanceTo(home.Position) < 12 && vessel.Passage is null &&
                vessel.Passengers.Length == 0 && run.State.Nations[0].Exile is null, "Homeward delivery failed.");
        }
        Check(game.Save() == replay.Save(), "Mid-passage reload changed the outcome.");
        Console.WriteLine("Island exile verified crew eligibility, fog, recall, rescue and a complete return across reload.");
    }
}
