using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowTownLife(Settlement town, int page = 0)
    {
        int viewer = Sim.ObservationNation;
        if (Sim.InspectTownLife(viewer, town.Id) is not { } report) return;
        var body = CampaignPanel("Residents and loyalty", 456, 278);
        var head = Ui.Row(body, 8);
        NationFlags.Add(head, new Vector2(42, 26), _view.Nations.Flag(town.Nation));
        var name = Ui.Text(head, town.Name, 18, Ui.Gold, true);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Ui.Text(head, $"{town.Loyalty:0.#}% loyalty  ·  {town.Residents} residents", 15);
        var tabs = Ui.Row(body, 5);
        string[] pages = ["Daily history", "Migration", "Town census", "National census"];
        for (int i = 0; i < pages.Length; ++i)
        {
            int target = i;
            MenuButton(tabs, pages[i], () => ShowTownLife(town, target), page == i).Disabled = page == i;
        }
        var rows = AdministrationRows(body);
        if (page == 0)
        {
            if (report.Days.Length == 0)
                NationText.Paragraph(rows, "The first report will appear after the next daily review.", 15, Ui.Muted);
            else
            {
                var last = report.Days[^1];
                float delta = last.Loyalty - report.Days[0].Loyalty;
                NationText.Paragraph(rows, $"Loyalty {delta:+0.#;-0.#;0} points in {report.Days.Length} reports  ·  Latest target {last.Target:0.#}%  ·  {last.Concern} {last.Impact:0.#}", 15, Ui.Gold);
                var plot = new StatisticsPlot { CustomMinimumSize = new Vector2(0, 145),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    Series = [(Ui.Gold, report.Days.Select(d => new Vector2(d.Day, d.Loyalty)).ToArray()),
                        (Ui.Green, report.Days.Where(d => d.Coverage.HasValue).Select(d => new Vector2(d.Day, d.Coverage!.Value * 100)).ToArray())] };
                rows.AddChild(plot);
                var legend = Ui.Row(rows, 12);
                Ui.Text(legend, "Loyalty %", 14, Ui.Gold);
                Ui.Text(legend, "Meal coverage %", 14, Ui.Green);
                Ui.Text(legend, "Up to one year of daily reviews", 14, Ui.Muted);
                NationText.Paragraph(rows, "Loyalty moves 24% of the way to its target each day. The target starts at 65. The largest penalty is listed for each day.", 14, Ui.Muted);
                foreach (var day in report.Days.Reverse())
                {
                    string food = day.Coverage.HasValue ? $"{day.Coverage:P0} meals served  ·  {day.ShortMeals} short" : "No meal record";
                    NationText.Paragraph(rows, $"{new CampaignDate(day.Day)}   ·   {day.Loyalty:0.#}% loyalty   ·   {day.Concern} {day.Impact:0.#}", 15, Ui.Gold);
                    NationText.Paragraph(rows, $"{day.Residents} residents  ·  {day.Jobs} working  ·  {food}", 14);
                }
            }
        }
        else if (page == 1)
        {
            int arrivals = report.Days.Sum(d => d.Arrivals) + report.NewArrivals;
            int leaving = report.Days.Sum(d => d.Departures) + report.NewDepartures;
            int sheltered = report.Days.Sum(d => d.SeekingRefuge) + report.NewRefugees;
            NationText.Paragraph(rows, $"{arrivals} arrived  ·  {leaving} left  ·  {sheltered} of the arrivals sought refuge", 16, Ui.Gold);
            NationText.Paragraph(rows, "Counts completed changes of town during the recorded period, including job-related moves. People still on the road are listed below.", 14, Ui.Muted);
            void Movement(string day, int incoming, int outgoing, int refugees)
            {
                if (incoming + outgoing > 0)
                    NationText.Paragraph(rows, $"{day}  ·  {incoming} in  ·  {outgoing} out  ·  {refugees} sheltered", 15);
            }
            Movement("Since last review", report.NewArrivals, report.NewDepartures, report.NewRefugees);
            foreach (var day in report.Days.Reverse())
                Movement(new CampaignDate(day.Day).ToString(), day.Arrivals, day.Departures, day.SeekingRefuge);
            NationText.Paragraph(rows, $"{report.Travellers.Length} travelling  ·  {report.Waiting.Length} waiting for a safe home", 16, Ui.Gold);
            foreach (int id in report.Waiting.Concat(report.Travellers))
            {
                var person = Sim.State.Citizens[id];
                var row = Ui.Row(rows);
                var label = Ui.Text(row, $"{person.PersonalName}   ·   {person.Migration!.Reason}", 14);
                label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                MenuButton(row, "Biography", () => ShowBiography(id));
            }
        }
        else if (Sim.Census(viewer, town.Nation, page == 2 ? town.Id : null) is { } population)
        {
            NationText.Paragraph(rows, $"{(page == 2 ? town.Name : Sim.State.Nations[town.Nation].Name)}   ·   {population.Population} people   ·   {population.BornAbroad} born abroad   ·   {population.Multilingual} with two cultures", 16, Ui.Gold);
            if (page == 3)
                NationText.Paragraph(rows, $"{population.Travelling} moving home   ·   {population.Unhoused} without housing", 15);
            else if (report.Days.Length > 0)
            {
                var start = report.Days[0];
                NationText.Paragraph(rows, $"At {new CampaignDate(start.Day)}   ·   {start.BornAbroad} born abroad   ·   {start.Multilingual} with two cultures", 14, Ui.Muted);
            }
            Ui.Text(rows, "Cultural identities and languages", 17, Ui.Gold, true);
            foreach (var culture in Enum.GetValues<Culture>())
            {
                int origin = population.Origins[(int)culture], second = population.SecondCultures[(int)culture];
                int further = population.FurtherSpeakers[(int)culture];
                if (origin + second + further > 0)
                    NationText.Paragraph(rows, $"{culture}    {origin} by origin  ·  {second} by adoption  ·  {further} further speakers", 15);
            }
            Ui.Text(rows, "Affiliations", 17, Ui.Gold, true);
            foreach (var belief in Enum.GetValues<Belief>())
                if (population.Affiliations[(int)belief] is > 0 and var count)
                    Ui.Text(rows, $"{Simulation.BeliefName(belief)}    {count}", 15);
            NationText.Paragraph(rows, "Residents keep their identities and can learn further languages. A multilingual resident can appear in several rows. Background and belief carry no loyalty penalty.", 14, Ui.Muted);
        }
        var actions = Ui.Row(body);
        MenuButton(actions, "Town details", () => ShowTownDetails(town));
        MenuButton(actions, "Food supply", () => ShowSupplyTrace(town.Nation, Sovereign.Core.Resource.Food, () => ShowTownLife(town, page)));
        MenuButton(actions, "Community life", () => ShowCommunityLearning(town));
        if (!Spectating && town.Nation == 0 && Sim.UnderSiege(town))
            MenuButton(actions, "Evacuate", () => ShowEvacuation(town), true);
    }

    private void StageTownLifeCheck()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(LivingPopulation: true, LocalStores: true, Diplomacy: true));
        foreach (var state in game.State.Nations) state.Computer = false;
        for (int i = 0; i < 8 * _rules.SecondsPerDay * _rules.TickRate; i++) game.Advance();
        Mount(Simulation.Load(_rules, game.Save()), true);
        SetSpeed(0);
        string initial = Sim.Save();
        var town = Sim.State.Settlements.Values.First(t => t.Nation == 0);
        ShowTownDetails(town);
        Press(_overlay!, "Residents and loyalty");
        Press(_overlay!, "Migration");
        Press(_overlay!, "Town census");
        Press(_overlay!, "National census");
        Press(_overlay!, "Daily history");
        if (Sim.Save() != initial || Sim.InspectTownLife(0, town.Id)!.Days.Length != 8)
            throw new InvalidOperationException("Unexpected census state.");
        GD.Print("Verified daily reports, local and national identities, migration and read-only navigation.");
    }
}
