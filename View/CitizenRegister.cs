using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private static bool ServiceEvent(HistoricalEventKind kind) => kind is HistoricalEventKind.Enlistment or
        HistoricalEventKind.Promotion or HistoricalEventKind.Command or HistoricalEventKind.MilitaryService or
        HistoricalEventKind.Honour or HistoricalEventKind.Demobilisation;

    private void ShowRegister() => OpenRegister("", 0, 0);

    private void OpenRegister(string query, int category, int page)
    {
        int viewer = Sim.ObservationNation;
        var body = CampaignPanel("Citizen register", 434, 264);
        var controls = Ui.Row(body, 8);
        var search = new LineEdit { PlaceholderText = "Find a name or #ID", Text = query,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        controls.AddChild(search);
        var filter = new OptionButton();
        foreach (string title in new[] { "All records", "Residents", "Leaders", "Military service", "Archives" })
            filter.AddItem(title);
        filter.Selected = category;
        controls.AddChild(filter);
        var scroller = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroller);
        var rows = Ui.Column(scroller, 5);
        rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var navigation = Ui.Row(body);
        var previous = new Button { Text = "Previous" };
        var next = new Button { Text = "Next" };
        navigation.AddChild(previous);
        navigation.AddChild(next);
        var count = Ui.Text(navigation, "", 14, Ui.Muted);
        count.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MenuButton(navigation, "Chronicle", ShowChronicle, true);

        // Build the index once per visit. Search and paging never rescan the campaign.
        var names = new Dictionary<int, string>();
        var leaders = new HashSet<int>();
        var veterans = new HashSet<int>();
        foreach (var e in Sim.KnownHistory(viewer))
        {
            if (!PersonalEvents.Contains(e.Kind)) continue;
            names[e.Subject] = e.Name;
            if (e.Kind is HistoricalEventKind.Office or HistoricalEventKind.Governor or HistoricalEventKind.LeftOffice)
                leaders.Add(e.Subject);
            if (ServiceEvent(e.Kind)) veterans.Add(e.Subject);
        }
        var statuses = new Dictionary<int, string>();
        foreach (var c in Sim.State.Citizens.Values.Where(c => viewer < 0 || c.Nation == viewer))
        {
            names[c.Id] = c.PersonalName;
            statuses[c.Id] = Sim.Occupation(c);
            if (c.Unit.HasValue || c.ServiceDays > 0) veterans.Add(c.Id);
        }
        foreach (var c in Sim.State.CitizenArchive.Values.Where(c => viewer < 0 || c.Nation == viewer))
        {
            names[c.Id] = c.Name;
            if (c.ServiceDays > 0) veterans.Add(c.Id);
        }
        var ordered = names.OrderBy(e => e.Value, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.Key).ToArray();
        const int perPage = 25;
        void Search()
        {
            Ui.Clear(rows);
            scroller.ScrollVertical = 0;
            query = search.Text.Trim();
            category = filter.Selected;
            bool byNumber = int.TryParse(query.TrimStart('#'), out int number);
            var hits = ordered.Where(pair => (byNumber ? pair.Key == number :
                pair.Value.Contains(query, StringComparison.OrdinalIgnoreCase)) && (category switch
                {
                    1 => statuses.ContainsKey(pair.Key), 2 => leaders.Contains(pair.Key),
                    3 => veterans.Contains(pair.Key), 4 => Sim.KnownArchive(viewer, pair.Key) is not null, _ => true
                })).ToArray();
            int pages = Math.Max(1, (hits.Length + perPage - 1) / perPage);
            page = Math.Clamp(page, 0, pages - 1);
            previous.Disabled = page == 0;
            next.Disabled = page == pages - 1;
            count.Text = $"{page + 1} / {pages} · {hits.Length:N0} {(hits.Length == 1 ? "record" : "records")}";
            if (hits.Length == 0) Ui.Text(rows, "No matching citizens in these records.", 15, Ui.Muted);
            foreach (var (id, name) in hits.Skip(page * perPage).Take(perPage))
            {
                var row = Ui.Row(rows);
                string status = statuses.GetValueOrDefault(id) ?? (Sim.KnownArchive(viewer, id) switch
                {
                    { Emigrated: true } => "Emigrated", { } => "Deceased", _ => "Last known record"
                });
                var label = Ui.Text(row, $"{name} · #{id}   {status}", 15);
                label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                MenuButton(row, "Biography", () => ShowBiography(id, query, category, page));
            }
        }
        previous.Pressed += () => { page--; Search(); };
        next.Pressed += () => { page++; Search(); };
        search.TextChanged += _ => { page = 0; Search(); };
        filter.ItemSelected += _ => { page = 0; Search(); };
        Search();
    }

    private void ShowBiography(int id, string query = "", int category = 0, int page = 0)
    {
        int viewer = Sim.ObservationNation;
        Sim.State.Citizens.TryGetValue(id, out var person);
        if (person is not null && person.Nation != viewer && viewer >= 0) person = null;
        var retained = Sim.KnownArchive(viewer, id);
        var transitions = Sim.KnownHistory(viewer).Where(e => e.Subject == id && PersonalEvents.Contains(e.Kind)).ToArray();
        string name = person?.PersonalName ?? retained?.Name ?? transitions.LastOrDefault()?.Name ?? "Citizen";
        var body = CampaignPanel($"{name}  ·  #{id}", 434, 264);
        string status = person is not null
            ? $"{Sim.Occupation(person)} · Age {person.Age:0.#} · {person.Wealth:0.#} gold saved"
            : retained is not null
                ? $"{retained.Occupation} · Age {retained.Age:0.#} · {(retained.Emigrated ? "Departed" : "Died")} {new CampaignDate(retained.LastDay)} · {retained.Cause}"
                : "Only witnessed events are available.";
        var identity = Ui.Row(body, 10);
        if ((person?.Nation ?? retained?.Nation) is int nation)
        {
            NationFlags.Add(identity, new Vector2(42, 26), _view.Nations.Flag(nation));
            Ui.Text(identity, Sim.State.Nations[nation].Name, 15, Ui.Gold, true);
        }
        var summary = Ui.Text(identity, status, 15);
        summary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        summary.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var tabs = Ui.Row(body, 8);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var details = Ui.Column(scroll, 6);
        details.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var life = new Button { Text = "Life events" };
        var family = new Button { Text = "Family tree" };
        var service = new Button { Text = "Military service" };
        tabs.AddChild(life);
        tabs.AddChild(family);
        tabs.AddChild(service);
        life.Pressed += () => Show(0);
        family.Pressed += () => Show(1);
        service.Pressed += () => Show(2);
        void Show(int tab)
        {
            Ui.Clear(details);
            scroll.ScrollVertical = 0;
            life.Disabled = tab == 0;
            family.Disabled = tab == 1;
            service.Disabled = tab == 2;
            if (tab == 1)
            {
                int parent = person?.Parent ?? retained?.Parent ??
                    transitions.FirstOrDefault(e => e.Kind == HistoricalEventKind.Birth)?.Related ?? 0;
                var relatives = new Dictionary<int, (string Name, int Parent)>();
                foreach (var e in Sim.KnownHistory(viewer).Where(e => e.Kind == HistoricalEventKind.Birth))
                    relatives[e.Subject] = (e.Name, e.Related);
                foreach (var c in Sim.State.CitizenArchive.Values.Where(c => viewer < 0 || c.Nation == viewer))
                    relatives[c.Id] = (c.Name, c.Parent);
                foreach (var c in Sim.State.Citizens.Values.Where(c => viewer < 0 || c.Nation == viewer))
                    relatives[c.Id] = (c.PersonalName, c.Parent);
                void Link(int relative, string relation)
                {
                    string who = relatives.TryGetValue(relative, out var other) ? other.Name : "Unknown";
                    MenuButton(details, $"{relation}  ·  {who}  ·  #{relative}", () => ShowBiography(relative, query, category, page));
                }
                if (parent > 0)
                {
                    if (relatives.TryGetValue(parent, out var ancestor) && ancestor.Parent > 0)
                        Link(ancestor.Parent, "Grandparent");
                    Link(parent, "Parent");
                    foreach (var sibling in relatives.Where(p => p.Key != id && p.Value.Parent == parent).OrderBy(p => p.Key))
                        Link(sibling.Key, "Sibling");
                }
                var children = relatives.Where(p => p.Value.Parent == id).Select(p => p.Key).ToHashSet();
                foreach (int child in children.Order()) Link(child, "Child");
                foreach (var grandchild in relatives.Where(p => children.Contains(p.Value.Parent)).OrderBy(p => p.Key))
                    Link(grandchild.Key, "Grandchild");
                if (parent == 0 && children.Count == 0) Ui.Text(details, "No recorded relatives.", 15, Ui.Muted);
                return;
            }
            if (tab == 2)
            {
                int? days = person?.ServiceDays ?? retained?.ServiceDays;
                int battles = transitions.Count(e => e.Kind == HistoricalEventKind.MilitaryService);
                int honours = transitions.Count(e => e.Kind == HistoricalEventKind.Honour);
                static string Amount(int number, string unit) => $"{number} {unit}{(number == 1 ? "" : "s")}";
                string duration = days.HasValue ? $"{Amount(days.Value, "day")} served   ·   " : "";
                Ui.Text(details, $"{duration}{Amount(battles, "engagement")}   ·   {Amount(honours, "honour")}", 16, Ui.Gold);
            }
            if (tab == 0 && person is not null)
            {
                if (person.Migration is { } move)
                {
                    string destination = move.Destination > 0 ? $"Heading to home #{move.Destination}" : "Looking for another route or bed";
                    NationText.Paragraph(details, $"{move.Reason}   ·   {destination}   ·   Left {new CampaignDate(move.BeganDay)}", 15, Ui.Gold);
                }
                else if (person.SeekingHomeSince > 0)
                    NationText.Paragraph(details, $"Looking for housing since {new CampaignDate(person.SeekingHomeSince)}. Provide a reachable vacant bed.", 15, Ui.Gold);
            }
            var events = transitions.Reverse().Where(e => tab == 0 || ServiceEvent(e.Kind)).ToArray();
            foreach (var e in events)
            {
                var row = Ui.Row(details, 9);
                var description = Ui.Column(row, 2);
                description.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                Ui.Text(description, $"{new CampaignDate(e.Day)}  ·  {EventLabel(e.Kind)}", 14, Ui.Gold);
                Ui.Text(description, e.Cause, 15).AutowrapMode = TextServer.AutowrapMode.WordSmart;
                if (e.Kind is HistoricalEventKind.MilitaryService or HistoricalEventKind.Honour or HistoricalEventKind.Death &&
                    e.Related > 0 && Sim.BattleRecord(e.Related) is Engagement battle)
                    MenuButton(row, "Engagement", () => ShowEngagement(battle));
                if (e.Kind == HistoricalEventKind.Inheritance && e.Related > 0)
                    MenuButton(row, "Benefactor", () => ShowBiography(e.Related, query, category, page));
            }
            if (events.Length == 0) Ui.Text(details, "No events recorded here yet.", 15, Ui.Muted);
        }
        var actions = Ui.Row(body);
        if (person is not null)
        {
            MenuButton(actions, "Follow citizen", () => { _followCitizen = id; CloseOverlay(); }, true);
            MenuButton(actions, "Household", () => ShowHouseholds(person.Nation, () => ShowBiography(id, query, category, page), $"#{id}"));
        }
        if (transitions.Length > 0 && Sim.State.Atlas.Count > 0)
            MenuButton(actions, "Life on map", () => ShowAtlas(transitions[^1].Day, id));
        MenuButton(actions, "Register", () => OpenRegister(query, category, page));
        MenuButton(actions, "Chronicle", ShowChronicle);
        Show(0);
    }
}
