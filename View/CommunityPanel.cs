using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowCommunityLearning(Settlement town)
    {
        var report = Sim.InspectCommunity(Sim.ObservationNation, town.Id);
        if (report is null) return;
        var body = CampaignPanel("Community life", 420, 264);
        var head = Ui.Row(body);
        var title = Ui.Text(head, town.Name, 18, Ui.Gold, true);
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Ui.Text(head, $"{report.Present} nearby residents   ·   {report.Plural} with two cultures", 14);
        var rows = AdministrationRows(body);
        var active = report.Students.Count(s => s.DailyGain > 0);
        if (report.Language is Culture language)
            Ui.Text(rows, $"{language}   ·   {active} learning   ·   {report.Students.Length - active} waiting", 17, Ui.Gold);
        else NationText.Paragraph(rows, "A local language emerges when at least three residents are present.", 15);
        string programme = report.Hosted ? Simulation.ProgrammeName(report.Programme) : "No active gathering";
        string school = report.Teaching ? "School in session" : "No staffed school";
        string market = report.MarketExchange ? "Trade exchange active" : "No trade exchange";
        NationText.Paragraph(rows, $"{programme}   ·   {school}   ·   {market}", 14, Ui.Muted);
        NationText.Paragraph(rows, "Residents keep their origins. A fluent adult in the same household and home can help. A staffed market offers practice after a day with imports or exports.", 14);
        var hall = Sim.State.Buildings.Values.Where(b => b.Nation == town.Nation && b.Settlement == town.Id &&
            b.Health > 0 && b.Kind == BuildingKind.MeetingHouse).OrderByDescending(b => b.Complete).ThenBy(b => b.Id).FirstOrDefault();
        if (!report.Hosted)
            NationText.Paragraph(rows, Sim.Occupant(town) is not null ? "Gatherings are suspended during occupation." :
                hall is null ? "Build a meeting house to host language classes." :
                hall.Complete ? "An attendant needs to be on duty for the daily gathering." : "Finish building the meeting house to hold classes.", 14, Ui.Gold);
        if (report.Students.Length > 0 && report.Hosted)
            NationText.Paragraph(rows, "In language classes, each bilingual volunteer can interpret for one learner who shares another language. Residents keep previous languages when they move.", 14, Ui.Muted);
        if (report.Students.Length > 0)
            Ui.Text(rows, "Learning progress   ·   Estimates assume conditions stay the same", 14, Ui.Muted);
        foreach (var student in report.Students.OrderBy(s => s.Blocker == null).ThenByDescending(s => s.Progress).ThenBy(s => s.Citizen))
        {
            var person = Sim.State.Citizens[student.Citizen];
            var row = Ui.Row(rows, 9);
            var details = Ui.Column(row, 3);
            details.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var line = Ui.Row(details);
            var label = Ui.Text(line, $"{person.PersonalName}   ·   {person.Culture}   ·   {student.Progress:P0}", 15);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            string help = student.Mentor > 0 ? $"   ·   Mentor {Sim.State.Citizens[student.Mentor].PersonalName}" : "";
            if (student.Interpreter > 0) help += $"   ·   Interpreter {Sim.State.Citizens[student.Interpreter].PersonalName}";
            int days = student.DailyGain > 0 ? Math.Max(1, (int)Math.Ceiling((1 - student.Progress) / student.DailyGain)) : 0;
            string note = student.Blocker ?? $"+{student.DailyGain * 100:0.#} points per day   ·   About {days} {(days == 1 ? "day" : "days")}{help}";
            NationText.Paragraph(details, note, 14, student.Blocker == null ? Ui.Green : Ui.Gold);
            var bar = new ProgressBar { MaxValue = 1, Step = .001, Value = student.Progress,
                ShowPercentage = false, CustomMinimumSize = new Vector2(0, 6) };
            bar.AddThemeStyleboxOverride("background", Ui.Style(new Color("#0d151a"), Colors.Transparent, 0, 0, 0));
            bar.AddThemeStyleboxOverride("fill", Ui.Style(student.Blocker == null ? Ui.Green : Ui.Gold, Colors.Transparent, 0, 0, 0));
            details.AddChild(bar);
            MenuButton(row, "Biography", () => ShowBiography(person.Id));
        }
        if (report.Language != null && report.Students.Length == 0)
            NationText.Paragraph(rows, "All nearby residents already speak the local language.", 14, Ui.Green);
        var actions = Ui.Row(body);
        if (!Spectating && town.Nation == 0 && Sim.Occupant(town) is null)
        {
            if (hall != null)
            {
                MenuButton(actions, "Meeting house staff", () => ShowStaffing(hall));
                if (town.Programme != CommunityProgramme.LanguageClasses)
                    MenuButton(actions, "Schedule classes", () =>
                    {
                        if (Sim.SetCommunityProgramme(0, town.Id, CommunityProgramme.LanguageClasses))
                            ShowCommunityLearning(town);
                    }, true);
            }
            MenuButton(actions, "Workforce", () => ShowWorkforce());
        }
        MenuButton(actions, "Town details", () => ShowTownDetails(town));
        MenuButton(actions, "Close", CloseOverlay);
    }

    private void StageCommunityCheck()
    {
        var sim = Simulation.New(_rules, 42, world: new WorldSettings(LivingPopulation: true));
        var town = sim.State.Settlements.Values.First(t => t.Nation == 0);
        for (int step = 0; step < 160; step++)
            if (sim.Place(0, BuildingKind.MeetingHouse, town.Center + Point.Polar(step * 2.399963f, MathF.Sqrt(step) * 1.6f), out _)) break;
        var hall = sim.State.Buildings.Values.Single(b => b.Nation == 0 && b.Kind == BuildingKind.MeetingHouse);
        hall.Progress = 1;
        hall.Settlement = town.Id;
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        for (int i = 0; i < people.Length; i++)
        {
            people[i].Position = sim.BuildingEntrance(hall);
            people[i].Culture = i < 3 ? Culture.Vale : Culture.Heath;
        }
        people[1].Culture = Culture.Heath;
        people[1].CommunityCulture = Culture.Vale;
        people[1].Happiness = 80;
        people[0].Workplace = hall.Id;
        people[0].Activity = Activity.Working;
        people[3].Household = people[0].Household;
        people[3].Integration = .37f;
        people[4].Hunger = 45;
        Mount(Simulation.Load(_rules, sim.Save()), true);
        SetSpeed(0);
        town = Sim.State.Settlements[town.Id];
        string before = Sim.Save();
        ShowTownDetails(town);
        Press(_overlay!, "Community life");
        var first = Sim.InspectCommunity(0, town.Id)!;
        if (Sim.Save() != before || !first.Hosted || first.Students.Count(s => s.Blocker != null) != 1)
            throw new InvalidOperationException("Invalid community preview.");
        Press(_overlay!, "Schedule classes");
        var after = Sim.InspectCommunity(0, town.Id)!;
        if (after.Students.Count(s => s.Interpreter == people[1].Id) != 1 ||
            after.Students.Single(s => s.Mentor > 0).DailyGain <= first.Students.Single(s => s.Mentor > 0).DailyGain)
            throw new InvalidOperationException("Classes did not change the forecast.");
        GD.Print("Community life verified town navigation, mentors, hunger, read-only preview and class scheduling.");
    }
}
