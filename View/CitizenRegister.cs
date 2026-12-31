using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private static bool ServiceEvent(HistoricalEventKind kind) => kind is HistoricalEventKind.Enlistment or
        HistoricalEventKind.Promotion or HistoricalEventKind.Command or HistoricalEventKind.MilitaryService or
        HistoricalEventKind.Honour or HistoricalEventKind.Demobilisation;

    private void StageHomeLessonCheck()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(LivingPopulation: true));
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).Take(2).ToArray();
        var learner = people[1];
        var parent = people[0];
        learner.Parent = parent.Id;
        learner.Household = parent.Household;
        learner.Home = parent.Home;
        parent.CommunityCulture = Enum.GetValues<Culture>().First(l => l != learner.Culture);
        parent.Happiness = learner.Happiness = 75;
        for (int i = 0; i < 4; i++) game.ReviewCommunities();
        parent.Hunger = 50;
        game.ReviewCommunities();
        Mount(game, true);
        SetSpeed(0);
        string previous = Sim.Save();
        ShowBiography(learner.Id);
        var labels = _overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Select(l => l.Text).ToArray();
        if (!labels.Any(l => l.Contains("at home") && l.Contains("20%")) ||
            !labels.Any(l => l.Contains("Needs food first")) || Sim.Save() != previous)
            throw new InvalidOperationException("The register did not show the paused family lesson.");
        GD.Print("Verified child biography, saved learning progress and paused language lesson.");
    }

    private void StageDepartureCheck(bool previewOnly)
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(Diplomacy: true, LocalStores: true, LivingPopulation: true));
        foreach (var nation in game.State.Nations) nation.Computer = false;
        Mount(game, true);
        SetSpeed(0);
        string noPass = game.Save();
        ShowEmbassy(1);
        Press(_overlay!, "Resettle household");
        Press(_overlay!, "Review access terms");
        Press(_overlay!, "Cancel");
        if (game.Save() != noPass) throw new InvalidOperationException("Reviewing terms sent an offer.");
        var access = game.ProposeTreaty(0, 1, TreatyKind.MilitaryAccess).Offer;
        if (access is null || game.AnswerTreaty(1, access.Id, true) is not null)
            throw new InvalidOperationException("Could not arrange passage.");
        string initial = game.Save();
        ShowEmbassy(1);
        Press(_overlay!, "Resettle household");
        Press(_overlay!, "Next household");
        Press(_overlay!, "Household details");
        Press(_overlay!, "Back");
        if (game.Save() != initial || !_overlay!.FindChildren("*", "Label", true, false).OfType<Label>()
            .Any(l => l.Text.StartsWith("Household 2 of "))) throw new InvalidOperationException("Shelter selection was lost.");
        if (previewOnly)
        {
            GD.Print("Resettlement verified household navigation, accounts and unchanged state.");
            return;
        }
        Press(_overlay!, "Cancel");
        if (game.Save() != initial) throw new InvalidOperationException("Previewing a household changed the campaign.");
        Press(_overlay!, "Resettle household");
        Press(_overlay!, "Confirm move");
        var emigrant = game.State.Citizens.Values.First(c => c.Migration?.AdmittedNation == 1);
        var relatives = game.State.Citizens.Values.Where(c => c.Nation == 0 && c.Migration is null &&
            c.Id != game.State.Nations[0].Leader?.Citizen).Take(2).ToArray();
        var parent = relatives[0];
        emigrant.Parent = relatives[1].Parent = parent.Id;
        for (int tick = 0; tick < _rules.TickRate * _rules.SecondsPerDay * 4; tick++) game.Advance();
        parent.Wealth = 15;
        parent.Health = 0;
        parent.DeathCause = "Old age";
        for (int tick = 0; tick < _rules.TickRate; tick++) game.Advance();
        Mount(Simulation.Load(_rules, game.Save()), true);
        SetSpeed(0);
        string before = Sim.Save();
        OpenRegister($"#{emigrant.Id}", 5, 0);
        Press(_overlay!, "Biography");
        Press(_overlay!, "Family tree");
        Press(_overlay!, "Parent  ·", false);
        Press(_overlay!, "Family tree");
        Press(_overlay!, $"Heir  ·  {relatives[1].PersonalName}  ·  #{relatives[1].Id}");
        Press(_overlay!, "Register");
        Press(_overlay!, "Biography");
        if (Sim.Save() != before ||
            _overlay!.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Follow citizen") ||
            !_overlay.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text.Contains("At departure")))
            throw new InvalidOperationException("Emigration record was changed, missing or offered foreign control.");
        GD.Print("Citizen register verified emigration, family and heir links, privacy and saved filters.");
    }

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
        foreach (string title in new[] { "All records", "Residents", "Leaders", "Military service", "Archives", "Emigrated", "Immigrated" })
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
        var arrivals = new HashSet<int>();
        foreach (var e in Sim.KnownHistory(viewer))
        {
            if (!PersonalEvents.Contains(e.Kind)) continue;
            names[e.Subject] = e.Name;
            if (e.Kind is HistoricalEventKind.Office or HistoricalEventKind.Governor or HistoricalEventKind.LeftOffice)
                leaders.Add(e.Subject);
            if (ServiceEvent(e.Kind)) veterans.Add(e.Subject);
            if (e.Kind == HistoricalEventKind.Immigration) arrivals.Add(e.Subject);
        }
        var statuses = new Dictionary<int, string>();
        foreach (var c in Sim.State.Citizens.Values.Where(c => viewer < 0 || c.Nation == viewer))
        {
            names[c.Id] = c.PersonalName;
            statuses[c.Id] = Sim.Occupation(c);
            if (c.Unit.HasValue || c.ServiceDays > 0) veterans.Add(c.Id);
        }
        foreach (var c in Sim.KnownArchives(viewer))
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
                    3 => veterans.Contains(pair.Key), 4 => Sim.KnownArchive(viewer, pair.Key) is not null,
                    5 => Sim.KnownArchive(viewer, pair.Key) is { Emigrated: true },
                    6 => statuses.ContainsKey(pair.Key) && arrivals.Contains(pair.Key), _ => true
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
                ? $"{retained.Occupation} · Age {retained.Age:0.#} · {(retained.Emigrated ? "Emigrated" : "Died")} {new CampaignDate(retained.LastDay)}" +
                    (retained.Emigrated ? "" : $" · {retained.Cause}")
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
        // Historical terms are domestic records. A witnessed event abroad
        // does not grant the viewer access to another state's ministry.
        var officeNation=(uint)viewer<Sim.State.Nations.Count?Sim.State.Nations[viewer]:null;
        var past=officeNation?.Ministry.History.Where(t=>t.Citizen==id).Reverse().ToArray()??[];
        var incumbent=officeNation?.Ministry.Current;
        if(incumbent?.Citizen!=id)incumbent=null;
        Button? offices=null;
        tabs.AddChild(life);
        tabs.AddChild(family);
        tabs.AddChild(service);
        if(past.Length!=0||incumbent!=null)
        {
            offices=new Button {Text="Public office"};
            tabs.AddChild(offices);
            offices.Pressed+=()=>Show(3);
        }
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
            if(offices!=null)offices.Disabled=tab==3;
            if(tab==3&&officeNation!=null)
            {
                if(incumbent!=null)
                {
                    SeatLine(details,$"Serving   ·   {incumbent.Title}   ·   since {new CampaignDate(incumbent.Day)}",Ui.Gold,17);
                    SeatLine(details,$"Term pledge   ·   {incumbent.Pledge}   ·   {incumbent.Personality}");
                    TermPanel(details,officeNation,incumbent,false,false,false);
                }
                foreach(var term in past)
                {
                    SeatLine(details,$"{term.Title}   ·   {new CampaignDate(term.Day)} — {new CampaignDate(term.End)}",Ui.Gold,16);
                    SeatLine(details,$"{term.Personality}   ·   {term.Departure}");
                    TermPanel(details,officeNation,term,false,false,true);
                }
                return;
            }
            if (tab == 1)
            {
                int parent = person?.Parent ?? retained?.Parent ??
                    transitions.FirstOrDefault(e => e.Kind == HistoricalEventKind.Birth)?.Related ?? 0;
                var relatives = new Dictionary<int, (string Name, int Parent)>();
                foreach (var e in Sim.KnownHistory(viewer).Where(e => e.Kind == HistoricalEventKind.Birth))
                    relatives[e.Subject] = (e.Name, e.Related);
                foreach (var c in Sim.KnownArchives(viewer))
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
                if (retained is { Emigrated: false, Estate: > 0 } estate)
                {
                    string recipient = estate.Heirs.IsEmpty ? "Transferred to the treasury" : "Inherited by";
                    NationText.Paragraph(details, $"Estate · {estate.Estate:0.##} gold   ·   {recipient}", 15, Ui.Gold);
                    foreach (int heir in estate.Heirs) Link(heir, "Heir");
                }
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
                if (person?.Unit != null) NationText.Paragraph(details, Sim.ServiceTerm(person), 15, Ui.Muted);
            }
            if(tab==0&&Sim.HasAges&&(person?.Nation??retained?.Nation) is int academicNation&&
                (viewer<0||viewer==academicNation))
            {
                if((AcademicRecord.From(person?.CareerStudy) ?? retained?.Academic) is {} career)
                {
                    NationText.Paragraph(details,$"{career.Rank} · {career.Field} · {career.Work:0.#} work · {career.Discoveries} discoveries · {career.ReviewWins} reviews won",15,Ui.Gold);
                    if(career.Mentor>0&&career.Mentor!=id)
                        MenuButton(details,$"Mentor #{career.Mentor}",()=>ShowBiography(career.Mentor,query,category,page));
                    if(person!=null&&!Spectating)MenuButton(details,"Research and appointments",()=>ShowAges());
                }
                foreach(var eventRecord in Sim.Studies(academicNation).Chronicle.Where(e=>e.Lead==id).Reverse().Take(12))
                {
                    if(!AgeBook.Current.ById.TryGetValue(eventRecord.Id,out var study))continue;
                    NationText.Paragraph(details,$"Day {eventRecord.Day} · {study.Name} · {study.Field} · site #{eventRecord.Site}",14,Ui.Green);
                }
            }
            if (tab == 0 && Sim.State.World.LivingPopulation &&
                (person is not null ? CitizenIdentity.From(person) : retained?.Identity) is { } record)
            {
                string when = person is not null ? "Community" : retained!.Emigrated ? "At departure" : "At death";
                string cultures = record.CommunityCulture is { } local ? $"{record.Culture} and {local}" : record.Culture.ToString();
                string origin = record.BirthNation is int birth && (uint)birth < Sim.State.Nations.Count &&
                    Sim.KnowsNation(viewer, birth) ? $"   ·   Born in {Sim.State.Nations[birth].Name}" : "";
                NationText.Paragraph(details, $"{when}   ·   {cultures}   ·   {Simulation.BeliefName(record.Belief)}{origin}", 15, Ui.Gold);
                if (record.FurtherLanguages is { IsDefaultOrEmpty: false } known)
                    NationText.Paragraph(details, $"Also speaks {string.Join(", ", known)}", 14, Ui.Green);
                if (person?.LearningLanguage is { } language)
                {
                    string context = person.LearningAtHome ? " at home" : "";
                    NationText.Paragraph(details, $"Learning {language}{context}   ·   {person.Integration * 100:0.#}%", 14, Ui.Muted);
                    if (person.LearningAtHome && Sim.FamilyLessonPause(person) is { } reason)
                        NationText.Paragraph(details, $"Paused · {reason}", 14, Ui.Gold);
                }
            }
            if (tab == 0 && person is not null)
            {
                if (person.Migration is { } move)
                {
                    string destination = move.AdmittedNation is int host && Sim.KnowsNation(viewer, host)
                        ? $"Heading to {Sim.State.Nations[host].Name}"
                        : move.Destination > 0 && move.AdmittedNation is null ? $"Heading to home #{move.Destination}"
                        : "Looking for another route or bed";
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
