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
            string meals = plan.Food > 0 ? $"{plan.Food:0.##} food for four days" : "Meals from national stores";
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
            NationText.Paragraph(rows, plan.Host == 0
                ? "The family keeps its citizenship and savings. They leave their jobs and travel together."
                : "No safe home here. The household leaves its jobs and changes citizenship once everyone reaches the host.", 15);
        }
        NationText.Paragraph(rows, "Families with children have priority. Only known threats can be checked. Roads and access can change.", 14, Ui.Muted);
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
