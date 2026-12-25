using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private int _followCitizen;
    private static readonly HistoricalEventKind[] PersonalEvents = [HistoricalEventKind.Birth, HistoricalEventKind.Adulthood,
        HistoricalEventKind.Death, HistoricalEventKind.Departure, HistoricalEventKind.Office, HistoricalEventKind.Enlistment,
        HistoricalEventKind.Governor, HistoricalEventKind.Command, HistoricalEventKind.Promotion, HistoricalEventKind.Demobilisation,
        HistoricalEventKind.Relocation, HistoricalEventKind.Inheritance];

    internal void ShowChronicle()
        => ShowChronicleForSite(null);

    private void ShowChronicleForSite(int? site, int initialFilter = 0, string initialQuery = "", int initialPage = 0)
    {
        if (!_playing) return;
        var body = CampaignPanel(site is null ? "National chronicle" : "Site history", 479, 276);
        var header = Ui.Row(body, 8);
        var filter = new OptionButton();
        filter.AddItem("All events");
        foreach (var kind in Enum.GetValues<HistoricalEventKind>()) filter.AddItem(EventLabel(kind), (int)kind + 1);
        filter.Select(initialFilter);
        header.AddChild(filter);
        var search = new LineEdit { PlaceholderText = "Search names, places or causes", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        search.Text = initialQuery;
        header.AddChild(search);
        MenuButton(header, "Historical atlas", ShowAtlas, true);
        MenuButton(header, "Citizen register", ShowRegister);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var rows = Ui.Column(scroll, 6);
        rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var change = Ui.Row(body, 8);
        int page = initialPage;
        var previous = new Button { Text = "Newer" };
        var later = new Button { Text = "Older" };
        change.AddChild(previous);
        change.AddChild(later);
        var pageLabel = Ui.Text(change, "", 14, Ui.Muted);
        MenuButton(change, "Return to campaign", CloseOverlay);
        const int perPage = 25;

        void Refresh()
        {
            Ui.Clear(rows);
            string query = search.Text.Trim();
            var data = Sim.KnownHistory(Sim.ObservationNation).Where(entry =>
                (site is null || entry.Subject == site && entry.Kind is HistoricalEventKind.StructureDestroyed or
                    HistoricalEventKind.StructureImproved or HistoricalEventKind.StructureCompleted or HistoricalEventKind.Salvage ||
                    entry.Related == site && entry.Kind == HistoricalEventKind.StructureImproved && entry.Cause == "Rebuilding a historic ruin") &&
                (filter.Selected == 0 || filter.GetSelectedId() == (int)entry.Kind + 1) &&
                $"{entry.Name} {entry.Cause} {EventLabel(entry.Kind)}".Contains(query, StringComparison.OrdinalIgnoreCase))
                .Reverse().ToArray();
            int pages = Math.Max(1, (data.Length + perPage - 1) / perPage);
            page = Math.Clamp(page, 0, pages - 1);
            previous.Disabled = page == 0;
            later.Disabled = page >= pages - 1;
            pageLabel.Text = $"{page + 1} / {pages} · {data.Length} events";
            foreach (var entry in data.Skip(page * perPage).Take(perPage))
            {
                var row = Ui.Row(rows, 8);
                var details = Ui.Column(row, 2);
                details.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                Ui.Text(details, $"{new CampaignDate(entry.Day)}  ·  {EventLabel(entry.Kind)}  ·  {entry.Name}", 15, Ui.Gold)
                    .AutowrapMode = TextServer.AutowrapMode.WordSmart;
                Ui.Text(details, entry.Cause, 13, Ui.Paper).AutowrapMode = TextServer.AutowrapMode.WordSmart;
                if (ReportAdvice(entry) is not null)
                    MenuButton(row, "Context", () =>
                    {
                        int category = filter.Selected;
                        ShowEventReport(entry, () => ShowChronicleForSite(site, category, query, page));
                    });
                if (PersonalEvents.Contains(entry.Kind)) MenuButton(row, "Biography", () => ShowBiography(entry.Subject));
                if (entry.Kind == HistoricalEventKind.Battle && Sim.BattleRecord(entry.Subject) is Engagement battle)
                    MenuButton(row, "Engagement", () => ShowEngagement(battle));
                if ((entry.Kind is HistoricalEventKind.Unrest or HistoricalEventKind.Occupation or HistoricalEventKind.Independence or HistoricalEventKind.Relief) &&
                    VisibleHistoricalTown(entry.Subject) is { } town)
                    MenuButton(row, "Settlement", () => ShowTownDetails(town));
                if (entry.Kind == HistoricalEventKind.Reintegration && VisibleHistoricalTown(entry.Related) is { } reunitedTown)
                    MenuButton(row, "Former capital", () => ShowTownDetails(reunitedTown));
                if (entry.Kind == HistoricalEventKind.Diplomacy && !Spectating &&
                    (entry.Nation == 0 || entry.Related == 0))
                {
                    int partner = entry.Nation == 0 ? entry.Related : entry.Nation;
                    if (partner > 0 && partner < Sim.State.Nations.Count && Sim.KnowsNation(0, partner))
                        MenuButton(row, "Embassy", () => ShowEmbassy(partner));
                }
                if (entry.Kind == HistoricalEventKind.Weather) MenuButton(row, "Forecast", () => ShowWeather());
                MenuButton(row, "Locate", () =>
                {
                    CloseOverlay();
                    Camera.Focus(entry.Position);
                });
            }
            if (data.Length == 0) Ui.Text(rows, "No matching events are known.", 15, Ui.Muted);
            scroll.ScrollVertical = 0;
        }
        previous.Pressed += () => { page--; Refresh(); };
        later.Pressed += () => { page++; Refresh(); };
        filter.ItemSelected += _ => { page = 0; Refresh(); };
        search.TextChanged += _ => { page = 0; Refresh(); };
        Refresh();
    }

    private void ShowAtlas() => ShowAtlas(-1);

    private void ShowAtlas(int initialDay)
    {
        var body = CampaignPanel("Historical atlas", 486, 307);
        var options = Ui.Row(body, 8);
        var date = Ui.Text(options, "", 16, Ui.Gold);
        Ui.Space(options);
        var comparison = new CheckButton { Text = "Compare with preceding map" };
        options.AddChild(comparison);
        var atlas = NationFlags.Add(body, new Vector2(420, 390));
        atlas.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var strip = new ScrollContainer { CustomMinimumSize = new Vector2(0, 40),
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(strip);
        var legend = Ui.Row(strip, 9);
        var results = Ui.Text(body, "", 14, Ui.Paper);
        var frames = Sim.State.Atlas;
        int initial = initialDay > 0 && frames.Count > 0
            ? Sim.AtlasIndex(initialDay) : Math.Max(0, frames.Count - 1);
        var seek = new HSlider { MinValue = 0, MaxValue = Math.Max(0, frames.Count - 1), Value = initial,
            Step = 1, Editable = frames.Count > 1 };
        body.AddChild(seek);
        SortedSet<int> savedDates;
        try
        {
            savedDates = _campaignSaves.ReadBookmarks(_campaignId, out bool recovered);
            if (recovered) _hud?.Log("Atlas bookmarks restored from the last backup.");
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            savedDates = [];
            _hud?.Log($"Atlas bookmarks could not be read. {error.Message}");
        }
        var availableDates = frames.Select(frame => frame.Day).ToHashSet();
        var dates = Ui.Row(body, 8);
        var day = OptionNumber(dates, "Seek to day", frames.ElementAtOrDefault(initial)?.Day ?? 1, 1);
        var bookmarks = new OptionButton();
        dates.AddChild(bookmarks);
        var bookmark = MenuButton(dates, "Bookmark date", () => { });
        bookmark.Pressed += () =>
        {
            if (frames.Count == 0) return;
            int selectedDay = frames[(int)seek.Value].Day;
            var updated = new SortedSet<int>(savedDates);
            if (!updated.Add(selectedDay)) updated.Remove(selectedDay);
            try
            {
                _campaignSaves.SaveBookmarks(_campaignId, updated);
                savedDates = updated;
                RefreshBookmarks();
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error))
            {
                _hud?.Log($"Atlas bookmark could not be saved. {error.Message}");
            }
        };
        MenuButton(dates, "Go", () => SeekDate((int)day.Value));
        bookmarks.ItemSelected += index => { if (index > 0) SeekDate(bookmarks.GetSelectedId()); };
        RefreshBookmarks();
        void RefreshBookmarks()
        {
            bookmarks.Clear();
            bookmarks.AddItem("Bookmarked dates");
            foreach (int value in savedDates.Where(availableDates.Contains)) bookmarks.AddItem(new CampaignDate(value).ToString(), value);
            bookmarks.Select(0);
            bookmark.Disabled = frames.Count == 0;
            bookmark.Text = frames.Count > 0 && savedDates.Contains(frames[(int)seek.Value].Day) ? "Remove bookmark" : "Bookmark date";
        }
        void SeekDate(int target)
        {
            if (frames.Count == 0) return;
            seek.Value = Sim.AtlasIndex(target);
        }
        var actions = Ui.Row(body, 7);
        MenuButton(actions, "Earlier", () => seek.Value = Math.Max(seek.MinValue, seek.Value - 1));
        var play = MenuButton(actions, "Play", () => { });
        MenuButton(actions, "Later", () => seek.Value = Math.Min(seek.MaxValue, seek.Value + 1));
        var rate = new OptionButton();
        rate.AddItem("1× playback", 1);
        rate.AddItem("2× playback", 2);
        rate.AddItem("4× playback", 4);
        rate.Select(0);
        actions.AddChild(rate);
        Ui.Space(actions);
        MenuButton(actions, "Chronicle", ShowChronicle);
        MenuButton(actions, "Return to live map", CloseOverlay, true);
        var timer = new Godot.Timer { WaitTime = .9 };
        body.AddChild(timer);
        void Toggle()
        {
            if (!timer.IsStopped())
            {
                timer.Stop();
                play.Text = "Play";
            }
            else if (frames.Count > 1)
            {
                if (seek.Value >= seek.MaxValue) seek.Value = 0;
                timer.Start(.9 / rate.GetSelectedId());
                play.Text = "Pause";
            }
        }
        play.Pressed += Toggle;
        timer.Timeout += () =>
        {
            if (seek.Value >= seek.MaxValue) Toggle();
            else seek.Value++;
        };
        rate.ItemSelected += _ => { if (!timer.IsStopped()) timer.Start(.9 / rate.GetSelectedId()); };
        void Show()
        {
            if (frames.Count == 0) return;
            int index = (int)seek.Value;
            var snapshot = frames[index];
            date.Text = $"{new CampaignDate(snapshot.Day)} · Snapshot every {Simulation.AtlasIntervalDays} days";
            day.SetValueNoSignal(snapshot.Day);
            bookmark.Text = savedDates.Contains(snapshot.Day) ? "Remove bookmark" : "Bookmark date";
            try
            {
                int observer = Sim.ObservationNation;
                byte[] field = snapshot.Decode(observer);
                byte[]? preceding = comparison.ButtonPressed && index > 0 ? frames[index - 1].Decode(observer) : null;
                if (preceding?.Length != field.Length) preceding = null;
                int size = snapshot.Resolution;
                var rgb = new byte[field.Length * 3];
                var colours = new Color[256];
                Array.Fill(colours, new Color("#4e655e"));
                colours[255] = new Color("#152330");
                foreach (var country in snapshot.Nations)
                    if (country.Id is >= 0 and < 254) colours[country.Id + 1] = new Color(country.Color);
                Color highlight = new("#f4c67d");
                int changed = 0;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int pixel = y * size + x;
                    int territory = field[pixel];
                    Color tint = colours[territory];
                    if (preceding is not null && territory != 255 && preceding[pixel] != 255 && preceding[pixel] != territory)
                    {
                        tint = tint.Lerp(highlight, .60f);
                        changed++;
                    }
                    rgb[pixel * 3] = (byte)tint.R8;
                    rgb[pixel * 3 + 1] = (byte)tint.G8;
                    rgb[pixel * 3 + 2] = (byte)tint.B8;
                }
                var settlements = snapshot.Settlements.Where(t => observer < 0 || t.KnownBy.Contains(observer)).ToArray();
                foreach (var town in settlements)
                {
                    int x = Math.Clamp((int)((town.Position.X / snapshot.HalfExtent * .5f + .5f) * size), 0, size - 1);
                    int y = Math.Clamp((int)((town.Position.Y / snapshot.HalfExtent * .5f + .5f) * size), 0, size - 1);
                    rgb.AsSpan((y * size + x) * 3, 3).Fill(255);
                }
                using var surface = Image.CreateFromData(size, size, false, Image.Format.Rgb8, rgb);
                atlas.Texture = ImageTexture.CreateFromImage(surface);
                Ui.Clear(legend);
                var visibleOwners = field.Where(cell => cell > 0 && cell < 255).Select(cell => cell - 1).ToHashSet();
                foreach (var country in snapshot.Nations.Where(n => n.Id == observer || visibleOwners.Contains(n.Id)))
                {
                    byte[]? png = country.ImportedFlag is string key ? Sim.State.AtlasFlags.GetValueOrDefault(key) : null;
                    var flag = NationFlags.Texture(new NationProfile
                    {
                        Color = country.Color, Accent = country.Accent, FlagStyle = country.Style, FlagPng = png
                    });
                    NationFlags.Add(legend, new Vector2(36, 23), flag);
                    Ui.Text(legend, country.Name, 12, Ui.Muted);
                }
                results.Text = $"{settlements.Length} known settlements · {settlements.Sum(t => t.Residents)} recorded residents" +
                    (observer >= 0 && snapshot.KnownBorders.Count > 0 ? " · Last observed borders" : "") +
                    (preceding is not null ? $" · {changed} sampled areas changed control" : "");
            }
            catch (InvalidDataException error)
            {
                if (!timer.IsStopped()) Toggle();
                atlas.Texture = null;
                Ui.Clear(legend);
                results.Text = error.Message;
            }
        }
        seek.ValueChanged += _ => Show();
        comparison.Toggled += _ => Show();
        Show();
    }

    private void ShowRegister()
    {
        var body = CampaignPanel("Citizen register", 418, 257);
        var search = new LineEdit { PlaceholderText = "Find a living or recorded citizen" };
        body.AddChild(search);
        var scroller = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroller);
        var rows = Ui.Column(scroller, 5);
        rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MenuButton(body, "Chronicle", ShowChronicle, true);
        var records = Sim.KnownHistory(Sim.ObservationNation).Where(e => PersonalEvents.Contains(e.Kind))
            .GroupBy(e => e.Subject).ToDictionary(g => g.Key, g => g.Last().Name);
        foreach (var citizen in Sim.State.Citizens.Values.Where(p => Sim.ObservationNation < 0 || p.Nation == Sim.ObservationNation))
            records[citizen.Id] = citizen.PersonalName;
        void Search()
        {
            Ui.Clear(rows);
            var names = records.Where(entry => entry.Value.Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.Value, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.Key).Take(100);
            foreach (var person in names)
            {
                bool alive = Sim.State.Citizens.ContainsKey(person.Key);
                var row = Ui.Row(rows);
                Ui.Text(row, $"{person.Value} · #{person.Key}{(alive ? "" : " · Archived")}", 15)
                    .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                MenuButton(row, "Biography", () => ShowBiography(person.Key));
            }
        }
        search.TextChanged += _ => Search();
        Search();
    }

    private void ShowBiography(int id)
    {
        Sim.State.Citizens.TryGetValue(id, out var person);
        var transitions = Sim.KnownHistory(Sim.ObservationNation).Where(e => PersonalEvents.Contains(e.Kind) && e.Subject == id).ToArray();
        if (person is not null && !Sim.CanSeeCitizen(Sim.ObservationNation, person)) person = null;
        var retained = Sim.State.CitizenArchive.GetValueOrDefault(id);
        if (retained is not null && Sim.ObservationNation >= 0 && retained.Nation != Sim.ObservationNation && transitions.Length == 0)
            retained = null;
        string name = person?.PersonalName ?? retained?.Name ?? transitions.LastOrDefault()?.Name ?? $"Citizen {id}";
        var body = CampaignPanel(name, 422, 254);
        if (person is not null)
            Ui.Text(body, $"{Sim.Occupation(person)} · Age {person.Age:0.#} · {person.Wealth:0.#} gold saved", 15, Ui.Gold);
        else if (retained is not null)
            Ui.Text(body, $"{retained.Occupation} · Age {retained.Age:0.#} · Died {new CampaignDate(retained.LastDay)} · {retained.Cause}", 15, Ui.Gold);
        else Ui.Text(body, "Archived citizen", 15, Ui.Gold);
        var family = Ui.Row(body, 7);
        int parent = person?.Parent ?? retained?.Parent ?? transitions.FirstOrDefault(e => e.Kind == HistoricalEventKind.Birth)?.Related ?? 0;
        if (parent > 0) MenuButton(family, "Parent", () => ShowBiography(parent));
        foreach (var child in Sim.KnownHistory(Sim.ObservationNation).Where(e => e.Kind == HistoricalEventKind.Birth && e.Related == id).Take(5))
            MenuButton(family, child.Name, () => ShowBiography(child.Subject));
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var details = Ui.Column(scroll, 5);
        details.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (var entry in transitions.Reverse())
            Ui.Text(details, $"{new CampaignDate(entry.Day)} · {EventLabel(entry.Kind)} · {entry.Cause}", 14)
                .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if (transitions.Length == 0) Ui.Text(details, "No recorded life events yet.", 15, Ui.Muted);
        var actions = Ui.Row(body);
        if (person is not null)
            MenuButton(actions, "Follow citizen", () => { _followCitizen = id; CloseOverlay(); }, true);
        if (retained is { Battle: > 0 } && Sim.BattleRecord(retained.Battle) is Engagement battle)
            MenuButton(actions, "Final engagement", () => ShowEngagement(battle));
        MenuButton(actions, "Register", ShowRegister);
        MenuButton(actions, "Chronicle", ShowChronicle);
    }

    private void ShowEngagement(Engagement battle)
    {
        var body = CampaignPanel(battle.Name, 415, 233);
        string duration = battle.EndedDay is int day ? $"Ended {new CampaignDate(day)}" : "Fighting continues";
        Ui.Text(body, $"Began {new CampaignDate(battle.StartedDay)} · {duration} · {battle.Attacks} attacks", 15, Ui.Gold);
        if (Sim.ObservationNation < 0 || Sim.ObservationNation == battle.First.Nation || Sim.ObservationNation == battle.Second.Nation ||
            Sim.State.VictoryOutcome is not null)
        {
            var sides = Ui.Row(body, 14);
            foreach (var party in new[] { battle.First, battle.Second })
            {
                var column = Ui.Column(sides, 6);
                column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                NationFlags.Add(column, new Vector2(50, 30), _view.Nations.Flag(party.Nation));
                Ui.Text(column, Sim.State.Nations[party.Nation].Name, 18, Ui.Gold, true);
                Ui.Text(column, $"{party.Strength} soldiers present at contact", 14);
                Ui.Text(column, $"{party.MilitaryLosses} military deaths · {party.CivilianLosses} civilian deaths", 14);
                Ui.Text(column, $"{party.StructuresLost} structures lost", 14);
                if (party.Commander != 0) MenuButton(column, "Commander biography", () => ShowBiography(party.Commander));
            }
        }
        var buttons = Ui.Row(body, 8);
        MenuButton(buttons, "Locate", () => { CloseOverlay(); Camera.Focus(battle.Position); }, true);
        MenuButton(buttons, "Chronicle", ShowChronicle);
    }

    private static string EventLabel(HistoricalEventKind type) => type switch
    {
        HistoricalEventKind.StructureCompleted => "Construction",
        HistoricalEventKind.StructureDestroyed => "Structure lost",
        HistoricalEventKind.Salvage => "Ruins cleared",
        HistoricalEventKind.StructureImproved => "Repairs and upgrades",
        HistoricalEventKind.SettlementFounded => "Settlement founded",
        HistoricalEventKind.SettlementRenamed => "Settlement renamed",
        HistoricalEventKind.SettlementTier => "Settlement growth",
        HistoricalEventKind.SettlementAbandoned => "Settlement abandoned",
        HistoricalEventKind.SettlementDistrict => "District changed",
        HistoricalEventKind.LocalPriority => "Local priorities", HistoricalEventKind.Unrest => "Civil unrest",
        HistoricalEventKind.FoodSupply => "Meal service", HistoricalEventKind.MarketPrices => "Market prices",
        HistoricalEventKind.PopulationFailure => "Population loss",
        HistoricalEventKind.IndustrialAir => "Industrial air quality", HistoricalEventKind.Reintegration => "Reunification",
        HistoricalEventKind.Relief => "Relief delivery", _ => type.ToString()
    };
}
