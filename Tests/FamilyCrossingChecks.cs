namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyFamilyCrossings(Balance rules, bool generations = false)
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        int day = (int)(rules.TickRate * rules.SecondsPerDay);
        void Wait(Simulation sim, Func<bool> ready, string why)
        {
            for (int i = 0; i < 10 * day && !ready(); i++) sim.Advance();
            Check(ready(), why);
        }
        var game = New(rules, 42, world: new WorldSettings(Diplomacy: true, LocalStores: true,
            LivingPopulation: true, Reconnaissance: true, Geography: Geography.IslandRealms));
        var state = game.State;
        foreach (var n in state.Nations)
        {
            n.Computer = false;
            n.ConstructionAutomation = false;
            foreach (var other in state.Nations.Where(o => o != n)) n.Intel.Nations.Add(other.Id);
        }
        var town = state.Settlements.Values.Single(t => t.Nation == 0);
        var adult = state.Citizens.Values.First(p => p.Nation == 0 && game.FreeToRelocate(p));
        var child = game.AddCitizen(0, adult.Position, 5, adult);
        child.Home = adult.Home;
        child.MaturesOn = 40;
        var access = game.ProposeTreaty(0, 1, TreatyKind.MilitaryAccess, 24).Offer!;
        Check(game.AnswerTreaty(1, access.Id, true) == null && game.DeclareWar(0, 2, "Frontier raid") == null, "Treaty and siege");
        town.OccupationDays = 1;
        town.OccupyingNation = 2;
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
        Vessel Transport(int owner, Building dock)
        {
            var crew = state.Citizens.Values.Where(p => p.Nation == owner && p.Household != adult.Household &&
                p.Id != state.Nations[owner].Leader!.Citizen && game.CanOrder(p, owner)).Take(rules.Vessels[VesselKind.TroopTransport].Crew).ToArray();
            var boat = new Vessel { Id = state.NextId++, Nation = owner, Kind = VesselKind.TroopTransport,
                Health = 175, Position = game.Berth(dock.Position)!.Value, HomePort = dock.Id, Crew = [.. crew.Select(p => p.Id)] };
            state.Vessels.Add(boat.Id, boat);
            foreach (var p in crew) { game.Release(p); p.Embarked = boat.Id; }
            return boat;
        }
        var source = Port(0);
        var target = Port(1);
        game.RefreshAssignments();
        Check(game.PreviewEvacuation(0, town.Id)?.Problem != null, "Cannot walk between islands.");
        var ship = Transport(0, source);
        Check(game.PreviewEvacuation(0, town.Id)?.Problem != null, "Uncharted landing.");
        state.Nations[0].Intel.Structures[target.Id] = game.Remember(target);
        ship.Hold[0] = 1;
        Check(game.PreviewEvacuation(0, town.Id)?.Problem != null, "Loaded ship was commandeered.");
        ship.Hold[0] = 0;
        string before = game.Save();
        var plan = game.PreviewEvacuation(0, town.Id)!;
        Check(plan is { Host: 1, Problem: null, DomesticHome: 0 } && plan.People.SequenceEqual([adult.Id, child.Id]) &&
            plan.Crossing == new FamilyCrossing(ship.Id, source.Id, target.Id) && plan.Food >= 2 * game.RationCapacity &&
            game.Save() == before, $"Family crossing should be previewable without side effects. {plan}");
        Check(game.Evacuate(0, plan with { Crossing = null }) != null && before == game.Save(), "Stale approval charged for travel.");
        Check(game.Evacuate(0, plan) == null && child.Embarked == 0 && !game.CanOrder(adult, 0) &&
            !game.Sail(0, ship.Id, target.Position) && !game.SetPatrolAvoidance(0, ship.Id, false), "Transport reservation");
        int home = adult.Migration!.Destination;
        foreach (int owner in new[] { 0, 1 })
            Load(rules, game.Save()).VerifyJourneyTransfer(ship.Id, owner);
        var cancel = Load(rules, game.Save());
        Check(!cancel.RecallFamily(1, ship.Id) && cancel.RecallFamily(0, ship.Id) &&
            cancel.State.Vessels[ship.Id].Ferry == null && cancel.ReservedBedsByHome().GetValueOrDefault(home) == 0,
            "Cancel before boarding releases reservations.");
        var closed = Load(rules, game.Save());
        closed.State.Buildings[source.Id].Progress = .8f;
        Wait(closed, () => closed.State.Vessels[ship.Id].Ferry == null, "Berth unavailable");
        Check(closed.State.Citizens[adult.Id].Embarked == 0, "A closed quay allowed boarding.");
        Wait(game, () => adult.Embarked != 0, "The family never boarded.");
        Check(child.Embarked == ship.Id && ship.Moving && ship.Passengers.SequenceEqual(plan.People) &&
            game.ReservedBedsByHome().GetValueOrDefault(home) == 2 && adult.Nation == 0, "Travellers boarded separately.");
        Wait(game, () => ship.Position.DistanceTo(source.Position) > 18, "Stuck near berth.");
        string mid = game.Save();
        Load(rules, mid).VerifyFamilyBlockade(ship.Id, source.Id, target.Id, home);
        var hostNeeds = game.HousingNeeds(1, target.Settlement);
        var outgoing = game.HousingNeeds(0, 0);
        var manifests = game.HouseholdJourneys(0);
        Check(hostNeeds is { Incoming: 2, Reserved: 2 } &&
            hostNeeds.ProjectedSpare == hostNeeds.Beds + hostNeeds.QueuedBeds - hostNeeds.Residents - 2 &&
            outgoing is { Departing: 2, Reserved: 0 } && manifests is [{ Beds: 2, Problem: null }] &&
            manifests[0].Travellers.SequenceEqual(plan.People) && !manifests[0].Destination.Contains('#') &&
            game.HouseholdJourneys(1).Length == 0 && game.Save() == mid, "Forecast, anonymous holds or read-only manifests.");
        foreach (int owner in new[] { 0, 1 })
            Load(rules, mid).VerifyJourneyTransfer(ship.Id, owner);
        var recalled = Load(rules, mid);
        var boat = recalled.State.Vessels[ship.Id];
        Check(recalled.RecallFamily(0, boat.Id) && boat.Passengers.Length == 2 && !recalled.RecallFamily(0, boat.Id), "Recall at sea");
        Wait(recalled, () => boat.Ferry is null, "Recall failed.");
        Check(boat.Passengers.Length == 0 && recalled.State.Citizens[child.Id].Position.DistanceTo(source.Position) < 8 &&
            recalled.State.Citizens[adult.Id].Nation == 0, "Recall teleported a traveller.");
        var barred = Load(rules, mid);
        barred.State.Treaties.Clear();
        Wait(barred, () => barred.State.Vessels[ship.Id].Ferry == null, "Invalid treaty stranded family.");
        Check(barred.State.Citizens[adult.Id].Nation == 0 && barred.ReservedBedsByHome().GetValueOrDefault(home) == 0,
            "Expired passage failed to free the destination.");
        Check(barred.HousingNeeds(1, target.Settlement).Incoming == 0, "Withdrawn reservation still affects housing.");
        var seized = Load(rules, mid);
        seized.State.Buildings[target.Id].Nation = 2;
        Wait(seized, () => seized.State.Vessels[ship.Id].Ferry is null, "Captured port prevented recall.");
        Check(seized.State.Citizens[adult.Id].Nation == 0 && seized.State.Citizens[child.Id].Position.DistanceTo(source.Position) < 8,
            "A captured port accepted civilian passengers.");
        var lostPort = Load(rules, mid);
        lostPort.State.Buildings[target.Id].Progress = .6f;
        lostPort.State.Buildings[source.Id].Progress = .6f;
        for (int i = 0; i < rules.TickRate * 2; i++) lostPort.Advance();
        Check(lostPort.State.Vessels[ship.Id] is { Moving: false, Ferry.Recalled: true, Passengers.Length: 2 },
            "Closed ports should hold the family aboard.");
        Check(lostPort.HouseholdJourneys(0) is [{ Problem: "Waiting offshore", Beds: 0 }], "Closed port missing from alerts.");
        var emergency = Load(rules, lostPort.Save());
        var cargo = new Vessel { Id = emergency.State.NextId++, Nation = 0, Kind = VesselKind.CargoShip,
            Health = 175, Position = emergency.Berth(source.Position)!.Value, HomePort = source.Id };
        emergency.State.Vessels.Add(cargo.Id, cargo);
        var skipper = emergency.AddCitizen(0, cargo.Position, 26);
        skipper.Embarked = cargo.Id;
        cargo.Crew = [skipper.Id];
        var dock = emergency.State.Buildings[source.Id];
        dock.Progress = 1;
        dock.Inventory ??= new float[Nation.ResourceCount];
        dock.Inventory[(int)Resource.Food] += 3;
        emergency.State.Nations[0].Stock[(int)Resource.Food] += 3;
        float stock = emergency.State.Nations[0].Amount(Resource.Food);
        Check(emergency.TransferShipCargo(0, cargo.Id, dock.Id, Resource.Food, 1, true) == 1 &&
            emergency.FamilyRelief(0, ship.Id) == default, "Distant supply ship should not transfer.");
        var first = emergency.State.Citizens[adult.Id];
        var second = emergency.State.Citizens[child.Id];
        first.Rations = .2f;
        second.Rations = 0;
        var stranded = emergency.State.Vessels[ship.Id];
        cargo.Position = stranded.Position;
        var relief = emergency.FamilyRelief(0, ship.Id);
        Check(relief == new ReliefTransfer(cargo.Id, 1) && !emergency.RefillFamily(1, ship.Id, relief), "Owner and quantity");
        cargo.Hold[(int)Resource.Food] = .5f;
        Check(!emergency.RefillFamily(0, ship.Id, relief) && second.Rations == 0, "Stale relief order");
        cargo.Hold[(int)Resource.Food] = 1;
        var resumed = Load(rules, emergency.Save());
        Check(emergency.RefillFamily(0, ship.Id, relief) && resumed.RefillFamily(0, ship.Id, relief) &&
            !emergency.RefillFamily(0, ship.Id, relief) && emergency.Save() == resumed.Save() &&
            Math.Abs(first.Rations - .6f) < .001f && Math.Abs(second.Rations - .6f) < .001f &&
            cargo.Hold[(int)Resource.Food] == 0 && Math.Abs(emergency.State.Nations[0].Amount(Resource.Food) - stock + 1) < .001f,
            "Sharing relief after reload must conserve food and charge only the original pickup.");
        lostPort.State.Buildings[source.Id].Progress = 1;
        Wait(lostPort, () => lostPort.State.Vessels[ship.Id].Ferry is null, "Reopened home port ignored.");
        foreach (bool sunk in new[] { false, true })
        {
            var accident = Load(rules, mid);
            var wreck = accident.State.Vessels[ship.Id];
            var help = new Vessel { Id = accident.State.NextId++, Nation = 0, Kind = VesselKind.TroopTransport,
                Health = 175, Position = wreck.Position, HomePort = source.Id };
            accident.State.Vessels.Add(help.Id, help);
            for (int i = 0; i < rules.Vessels[help.Kind].Crew; i++)
            {
                var sailor = accident.AddCitizen(0, help.Position, 25);
                sailor.Embarked = help.Id;
                help.Crew = [.. help.Crew, sailor.Id];
            }
            if (sunk) wreck.Health = 0;
            else foreach (int id in wreck.Crew) accident.State.Citizens[id].Health = 0;
            Wait(accident, () => accident.State.Citizens[child.Id].Embarked == help.Id, "No rescue by nearby transport.");
            Check(accident.State.Citizens[adult.Id].Embarked == help.Id && wreck.Ferry == null, "Rescue split the household.");
            if (sunk)
                Check(help.Ferry == null && accident.SurvivorsAboard(help) >= 2 && accident.ReservedBedsByHome().GetValueOrDefault(home) == 0,
                    "Loss of hull left ghost reservations.");
            else
            {
                Check(help.Ferry != null && accident.State.Citizens[child.Id].Migration?.Transport == help.Id, "Missing relief booking.");
                Wait(accident, () => accident.State.Citizens[child.Id].Nation == 1, "Relief crew did not finish the crossing.");
            }
        }
        var replay = Load(rules, mid);
        Wait(game, () => adult.Migration == null, "No arrival.");
        while (replay.Tick < game.Tick) replay.Advance();
        Check(game.Save() == replay.Save() && adult.Nation == 1 && child.Nation == 1 && child.Home == home && adult.Home == home &&
            ship.Passengers.Length == 0 && ship.Ferry == null && child.Refuge?.Town == town.Id, "Arrival or replay diverged.");
        Wait(game, () => adult.Cargo == 0 && child.Cargo == 0, "Could not return surplus provisions.");
        if (generations) game.StudyInExile(adult, child);
        var reverse = game.ProposeTreaty(1, 0, TreatyKind.MilitaryAccess, 24);
        Check(reverse.Offer != null && game.AnswerTreaty(0, reverse.Offer.Id, true) == null, reverse.Problem ?? "Reverse passage");
        state.Nations[1].Intel.Structures[source.Id] = game.Remember(source);
        var back = Transport(1, target);
        var homecoming = game.ReviewHomecoming(1, adult.Household)!;
        Check(homecoming.Crossing?.Ship == back.Id && game.ReturnHousehold(1, homecoming) == null, $"Return denied. {homecoming}");
        Wait(game, () => adult.Migration == null, "Family did not get home.");
        Check(adult.Nation == 0 && child.Nation == 0 && adult.Refuge == null && child.Refuge == null &&
            adult.Home == child.Home && back.Ferry == null, "Return failed.");
        if (generations) game.FollowDescendants(adult, child);
        Console.WriteLine("PASS household ports, manifest, recall, loss of passage, replay and return");
    }
}
