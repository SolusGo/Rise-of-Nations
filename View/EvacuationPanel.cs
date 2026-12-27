using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowEvacuation(Settlement town, int index = 0, string? notice = null)
    {
        if (Spectating || town.Nation != 0) return;
        var plan = Sim.PreviewEvacuation(0, town.Id, index);
        if (plan is null) { ShowTownDetails(town); return; }
        var body = CampaignPanel("Civilian evacuation", 426, 268);
        var title = Ui.Row(body, 8);
        NationFlags.Add(title, new Vector2(44, 29), _view.Nations.Flag(0));
        var heading = Ui.Text(title, $"{town.Name}  ·  Siege day {town.OccupationDays}", 17, Ui.Gold, true);
        heading.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        heading.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (plan.Choices > 0)
        {
            var select = Ui.Row(body, 8);
            MenuButton(select, "Previous", () => ShowEvacuation(town, index - 1)).Disabled = plan.Index == 0;
            Ui.Text(select, $"Household {plan.Index + 1} of {plan.Choices}", 14, Ui.Muted);
            MenuButton(select, "Next", () => ShowEvacuation(town, index + 1)).Disabled = plan.Index + 1 == plan.Choices;
        }
        var rows = AdministrationRows(body);
        if (notice is not null) NationText.Paragraph(rows, notice, 15, Ui.Gold);
        if (plan.People.Length > 0)
        {
            string meals = plan.Food > 0 ? TravelMeals(plan.Food, plan.People.Length) : "Meals from national stores";
            string people = plan.People.Length == 1 ? "One traveller" : $"{plan.People.Length} travelling together";
            NationText.Paragraph(rows, $"{people}   ·   {meals}", 16, Ui.Gold);
            foreach (int id in plan.People)
            {
                var person = Sim.State.Citizens[id];
                NationText.Paragraph(rows, $"{person.PersonalName}   ·   Age {person.Age:0.#}   ·   {Sim.Occupation(person)}   ·   Hunger {person.Hunger:0}%", 15);
            }
        }
        if (plan.Problem is { } problem) NationText.Paragraph(rows, problem, 15, Ui.Red);
        else
        {
            var destination = Ui.Row(rows, 9);
            NationFlags.Add(destination, new Vector2(38, 24), _view.Nations.Flag(plan.Host));
            string name = plan.DomesticHome == 0 ? Sim.State.Nations[plan.Host].Name :
                $"{Sim.SettlementOf(Sim.State.Buildings[plan.DomesticHome])?.Name ?? "Local shelter"} · Home #{plan.DomesticHome}";
            var label = Ui.Text(destination, name, 16, Ui.Gold, true);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            NationText.Paragraph(rows, plan.Advice, 15);
            if (plan.Crossing is { } crossing) DescribeCrossing(rows, crossing);
            NationText.Paragraph(rows, plan.Host == 0
                ? "The family keeps its citizenship and savings. They leave their jobs and travel together."
                : "No safe home here. The household leaves its jobs and changes citizenship once everyone reaches the host.", 15);
        }
        NationText.Paragraph(rows, "Families with children have priority. Only known threats can be checked. Roads and access can change.", 14, Ui.Muted);
        if (plan.Problem != null && Sim.State.World.Geography == Geography.IslandRealms)
            NationText.Paragraph(rows, IslandAdvice, 14, Ui.Muted);
        var controls = Ui.Row(body, 8);
        MenuButton(controls, "Town details", () => ShowTownDetails(town));
        if (plan.People.Length > 0)
            MenuButton(controls, "Accounts", () => ShowHouseholds(0, () => ShowEvacuation(town, index), $"#{plan.People[0]}"));
        if (plan.Problem is null)
            MenuButton(controls, "Evacuate household", () =>
            {
                string? blocked = Sim.Evacuate(0, plan);
                if (blocked is null) ShowTownDetails(town);
                else ShowEvacuation(town, 0, blocked);
            }, true);
    }

    private const string IslandAdvice = "For island trips, berth an empty troop transport with a full crew at your port. Chart the landing and supply enough food for the crossing.";
    private string TravelMeals(float amount, int count) =>
        $"{amount:0.##} food for {amount / (count * Sim.Rules.Meal):0} days";

    private static void DescribeCrossing(Control rows, FamilyCrossing trip) =>
        NationText.Paragraph(rows, $"Transport #{trip.Ship}   ·   Port #{trip.Origin} → #{trip.Landing}\nThe ship waits for the whole family and avoids visible patrols. Open Fleet to cancel boarding or recall them.", 15, Ui.Gold);

    private void StageFamilySailingCheck()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(Diplomacy: true, LocalStores: true,
            LivingPopulation: true, Geography: Geography.IslandRealms));
        var state = game.State;
        foreach (var n in state.Nations) { n.Computer = false; n.ConstructionAutomation = false; }
        Building Port(int owner)
        {
            var center = state.Nations[owner].Capital;
            var shore = Enumerable.Range(0, 250).Select(i => center + Point.Polar(i * 2.399963f, 22 + MathF.Sqrt(i) * 3))
                .First(p => game.Terrain.Walkable(p) && game.Berth(p) != null && game.Terrain.Slope(p) <= .4f &&
                    game.Navigation.Route(center, p).Count > 0);
            var dock = new Building { Id = state.NextId++, Kind = BuildingKind.Dock, Health = 250, Progress = 1,
                Nation = owner, Position = shore, Settlement = state.Settlements.Values.First(t => t.Nation == owner).Id };
            state.Buildings.Add(dock.Id, dock);
            return dock;
        }
        var source = Port(0);
        Port(1);
        var town = state.Settlements[source.Settlement];
        var offer = game.ProposeTreaty(0, 1, TreatyKind.MilitaryAccess, 24).Offer!;
        if (game.AnswerTreaty(1, offer.Id, true) != null || game.DeclareWar(0, 2, "Frontier") != null)
            throw new InvalidOperationException("No passage.");
        town.OccupationDays = 1;
        town.OccupyingNation = 2;
        var available = state.Citizens.Values.Where(c => c.Nation == 0 && c.Id != state.Nations[0].Leader?.Citizen).ToArray();
        var sailors = available.TakeLast(_rules.Vessels[VesselKind.TroopTransport].Crew).ToArray();
        available[1].Household = available[0].Household;
        var ship = new Vessel { Id = state.NextId++, Health = 175, Nation = 0, Kind = VesselKind.TroopTransport,
            Position = game.Berth(source.Position)!.Value, HomePort = source.Id, Crew = [.. sailors.Select(c => c.Id)] };
        state.Vessels.Add(ship.Id, ship);
        foreach (var c in sailors) c.Embarked = ship.Id;
        Mount(Simulation.Load(_rules, game.Save()), true);
        SetSpeed(0);
        ShowEvacuation(Sim.State.Settlements[town.Id]);
        Press(_overlay!, "Evacuate household");
        ShowFleet(source.Id);
        var snapshot = Sim.Save();
        Press(_overlay!, "Cancel boarding");
        if (Sim.State.Vessels[ship.Id].Ferry != null) throw new InvalidOperationException("Cancellation failed.");
        var voyage = Simulation.Load(_rules, snapshot);
        var active = voyage.State.Vessels[ship.Id];
        for (int i = 0; !active.Moving && i < 4 * _rules.SecondsPerDay * _rules.TickRate; i++) voyage.Advance();
        if (!active.Moving || active.Passengers.Length != 2) throw new InvalidOperationException("Did not board together.");
        Mount(voyage, true);
        SetSpeed(0);
        var before = voyage.Save();
        ShowOverview();
        Press(_overlay!, "Journeys");
        Press(_overlay!, "Accounts");
        Press(_overlay!, "Back");
        Press(_overlay!, "Fleet");
        Press(_overlay!, "Journey");
        if (Sim.Save() != before) throw new InvalidOperationException("Inspecting a voyage changed it.");
        if (OS.GetCmdlineUserArgs().Contains("--journey-check"))
        {
            if (OS.GetCmdlineUserArgs().Contains("--family-aid"))
            {
                active.Path.Clear();
                active.Waypoint = 0;
                var owner = voyage.State;
                var cargo = new Vessel { Id = owner.NextId++, Nation = 0, Kind = VesselKind.CargoShip,
                    Health = 145, HomePort = source.Id, Position = active.Position };
                owner.Vessels.Add(cargo.Id, cargo);
                var sailor = new Citizen { Id = owner.NextId++, Nation = 0, Name = "Rowan", Age = 32,
                    Embarked = cargo.Id, Health = 100, Position = active.Position };
                owner.Citizens.Add(sailor.Id, sailor);
                cargo.Crew = [sailor.Id];
                cargo.Hold[(int)Sovereign.Core.Resource.Food] = 12;
                foreach (var passenger in active.Passengers) owner.Citizens[passenger].Rations = _rules.Meal;
                ShowJourneys(transport: active.Id);
                Press(_overlay!, "Keep supplied from ship", false);
                if (active.Ferry?.ReliefShip != cargo.Id) throw new InvalidOperationException("Standing supply failed.");
                Press(_overlay!, "Stop supplies from ship", false);
                if (active.Ferry?.ReliefShip != 0) throw new InvalidOperationException("Supply cancellation failed.");
                GD.Print("Verified temporary family supply and cancellation from the journey manifest.");
            }
            GD.Print("Verified household journeys, accounts, overview and fleet links.");
            return;
        }
        Press(_overlay!, "Fleet");
        string sailing = voyage.Save();
        Press(_overlay!, "Recall family");
        if (active.Ferry?.Recalled != true) throw new InvalidOperationException("No recall.");
        Mount(Simulation.Load(_rules, sailing), true);
        SetSpeed(0);
        Camera.Focus(active.Position, true);
        ShowFleet(source.Id);
        GD.Print("Verified household evacuation, boarding cancellation, sailing, recall and reload.");
    }

    private void StageEvacuationCheck()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(Diplomacy: true, LocalStores: true, LivingPopulation: true));
        foreach (var state in game.State.Nations) state.Computer = false;
        var town = game.State.Settlements.Values.Single(t => t.Nation == 0);
        var offer = game.ProposeTreaty(0, 1, TreatyKind.MilitaryAccess).Offer!;
        if (game.AnswerTreaty(1, offer.Id, true) is not null || game.DeclareWar(0, 2, "Frontier") is not null)
            throw new InvalidOperationException("Could not arrange evacuation.");
        town.OccupationDays = 1;
        town.OccupyingNation = 2;
        Mount(game, true);
        SetSpeed(0);
        string before = game.Save();
        ShowOverview();
        Press(_overlay!, "Evacuate");
        Press(_overlay!, "Accounts");
        Press(_overlay!, "Back");
        Press(_overlay!, "Town details");
        Press(_overlay!, "Civilian evacuation");
        if (game.Save() != before) throw new InvalidOperationException("A preview moved a household.");
        Press(_overlay!, "Evacuate household");
        if (!game.State.Citizens.Values.Any(c => c.Migration?.FleeingTown == town.Id))
            throw new InvalidOperationException("No one left the siege.");
        Press(_overlay!, "Civilian evacuation");
        GD.Print("Verified Overview, evacuation, account and town links, preview and physical departure.");
    }
}
