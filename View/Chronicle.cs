using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private int _followCitizen;
    private static readonly HistoricalEventKind[] PersonalEvents = [HistoricalEventKind.Birth, HistoricalEventKind.Adulthood,
        HistoricalEventKind.Death, HistoricalEventKind.Departure, HistoricalEventKind.Immigration, HistoricalEventKind.Office, HistoricalEventKind.Enlistment,
        HistoricalEventKind.Governor, HistoricalEventKind.Command, HistoricalEventKind.Promotion, HistoricalEventKind.Demobilisation,
        HistoricalEventKind.Relocation, HistoricalEventKind.Inheritance, HistoricalEventKind.LeftOffice,
        HistoricalEventKind.Employment, HistoricalEventKind.Retirement, HistoricalEventKind.MilitaryService, HistoricalEventKind.Honour,
        HistoricalEventKind.Rescue, HistoricalEventKind.Exile, HistoricalEventKind.HouseholdFounded, HistoricalEventKind.Community];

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
                if (entry.Kind != HistoricalEventKind.Diplomacy || !Sim.HasReconnaissance ||
                    Sim.ObservationNation < 0 || entry.Nation == Sim.ObservationNation ||
                    Sim.VisibilityAt(Sim.ObservationNation, entry.Position) != Sight.Unexplored)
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

    private Color[] AtlasTerrain(int size, float half)
    {
        var baseMap = new Color[size * size];
        Color hills = new("#88815f"), grass = new("#465f4f"), beach = new("#80795a");
        Color sea = new("#152330"), shallows = new("#2c4a57");
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var p = new Point(((x + .5f) * 2 / size - 1) * half, ((y + .5f) * 2 / size - 1) * half);
            float height = Sim.Terrain.Height(p);
            baseMap[y * size + x] = height <= 0 ? sea.Lerp(shallows, Math.Clamp(1 + height / 9, 0, 1)) :
                height < 2 ? beach.Lerp(grass, height / 2) : grass.Lerp(hills, Math.Clamp((height - 5) / 25, 0, 1));
        }
        return baseMap;
    }

    // Mark only the event recorded for this observer, never a live position.
    private static void MarkEvent(byte[] rgb, int size, float half, Point at)
    {
        int x = (int)((at.X / half * .5f + .5f) * size);
        int y = (int)((at.Y / half * .5f + .5f) * size);
        for (int j = -4; j <= 4; j++)
        for (int i = -4; i <= 4; i++)
        {
            int d = Math.Abs(i) + Math.Abs(j);
            if (d > 4 || d == 1 || (uint)(x + i) >= size || (uint)(y + j) >= size) continue;
            int offset = ((y + j) * size + x + i) * 3;
            (rgb[offset], rgb[offset + 1], rgb[offset + 2]) = d == 4
                ? ((byte)30, (byte)24, (byte)18) : ((byte)255, (byte)207, (byte)82);
        }
    }

    private void ShowAtlas() => ShowAtlas(-1);

    private void ShowAtlas(int initialDay, int person = 0)
    {
        var life = person <= 0 ? Array.Empty<HistoricalEvent>() : Sim.KnownHistory(Sim.ObservationNation)
            .Where(e => e.Subject == person && PersonalEvents.Contains(e.Kind)).ToArray();
        var title = life.Length == 0 ? "Historical atlas" : $"Historical atlas · {life[^1].Name} #{person}";
        var body = CampaignPanel(title, 486, 307);
        var options = Ui.Row(body, 8);
        var date = Ui.Text(options, "", 16, Ui.Gold);
        Ui.Space(options);
        var comparison = new CheckButton { Text = "Compare with preceding map" };
        options.AddChild(comparison);
        var geography = Ui.Row(body, 16);
        geography.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var atlas = NationFlags.Add(geography, life.Length > 0 ? new Vector2(310, 304) : new Vector2(420, 390));
        atlas.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        atlas.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        ItemList? milestones = null;
        int selected = 0;
        Label? eventDetail = null;
        if (life.Length > 0)
        {
            var journal = Ui.Column(geography, 7);
            journal.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var timeline = Ui.Row(journal);
            Ui.Text(timeline, "LIFE EVENTS", 15, Ui.Gold);
            Ui.Space(timeline);
            MenuButton(timeline, "Biography", () => ShowBiography(person));
            milestones = new ItemList { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            milestones.AddThemeFontSizeOverride("font_size", 15);
            milestones.AddThemeConstantOverride("v_separation", 5);
            journal.AddChild(milestones);
            foreach (var e in life)
            {
                string reference = e.Kind == HistoricalEventKind.MilitaryService && e.Related > 0 ? $" #{e.Related}" : "";
                milestones.AddItem($"{new CampaignDate(e.Day)} · {EventLabel(e.Kind)}{reference}");
                milestones.SetItemTooltip(milestones.ItemCount - 1, e.Cause);
            }
            selected = Math.Max(0, Array.FindLastIndex(life, e => e.Day <= initialDay));
            milestones.Select(selected);
            milestones.CallDeferred(ItemList.MethodName.EnsureCurrentIsVisible);
            initialDay = life[selected].Day;
            eventDetail = Ui.Text(journal, "", 14, Ui.Gold);
            eventDetail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        var terrain = new Dictionary<(int Size, float Half), Color[]>();
        var strip = new ScrollContainer { CustomMinimumSize = new Vector2(0, 40),
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(strip);
        var legend = Ui.Row(strip, 9);
        var results = Ui.Text(body, "", 14, Ui.Paper);
        results.AutowrapMode = TextServer.AutowrapMode.WordSmart;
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
                // Static terrain has no current unit, border or settlement
                // data. Decode supplies the historical visibility mask.
                var terrainKey = (size, snapshot.HalfExtent);
                if (!terrain.TryGetValue(terrainKey, out var land))
                    terrain[terrainKey] = land = AtlasTerrain(size, snapshot.HalfExtent);
                Color highlight = new("#f4c67d");
                int changed = 0;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int pixel = y * size + x;
                    int territory = field[pixel];
                    Color tint = territory == 0 ? land[pixel] : colours[territory];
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
                if (milestones is not null && eventDetail is not null)
                {
                    var moment = life[selected];
                    bool pinned = Sim.AtlasIndex(moment.Day) == index;
                    eventDetail.Text = pinned ? $"Gold marker · {moment.Cause}" : "Choose a life event to return to its nearest map.";
                    if (pinned) MarkEvent(rgb, size, snapshot.HalfExtent, moment.Position);
                }
                using var surface = Image.CreateFromData(size, size, false, Image.Format.Rgb8, rgb);
                atlas.Texture = ImageTexture.CreateFromImage(surface);
                Ui.Clear(legend);
                var visibleOwners = field.Where(cell => cell > 0 && cell < 255).Select(cell => cell - 1).ToHashSet();
                var missions = snapshot.Statistics.Where(s => s.ExileHost.HasValue &&
                        (observer < 0 || s.Nation == observer || s.ExileHost == observer))
                    .ToDictionary(s => s.Nation, s => s.ExileHost!.Value);
                foreach (var country in snapshot.Nations.Where(n => n.Id == observer || visibleOwners.Contains(n.Id) || missions.ContainsKey(n.Id)))
                {
                    byte[]? png = country.ImportedFlag is string key ? Sim.State.AtlasFlags.GetValueOrDefault(key) : null;
                    var flag = NationFlags.Texture(new NationProfile
                    {
                        Color = country.Color, Accent = country.Accent, FlagStyle = country.Style, FlagPng = png
                    });
                    NationFlags.Add(legend, new Vector2(36, 23), flag);
                    Ui.Text(legend, country.Name, 12, Ui.Muted);
                    if (missions.TryGetValue(country.Id, out int host) &&
                        snapshot.Nations.FirstOrDefault(n => n.Id == host) is { } abroad)
                        Ui.Text(legend, $"In exile · {abroad.Name}", 12, Ui.Gold);
                }
                // The settlement rolls and the living census are separate
                // historical measurements. Never reveal other nations' totals
                // to a player or a spectator following one nation's view.
                string census = Spectating && observer < 0 && snapshot.Statistics.Length > 0
                    ? $"{snapshot.Statistics.Sum(n => n.Population):N0} people worldwide · " : "";
                results.Text = $"{census}{settlements.Length} known settlements · {settlements.Sum(t => t.Residents):N0} on settlement rolls" +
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
        if (milestones is not null)
            milestones.ItemSelected += value =>
            {
                if (!timer.IsStopped()) Toggle();
                selected = (int)value;
                int target = Sim.AtlasIndex(life[selected].Day);
                if ((int)seek.Value == target) Show();
                else seek.Value = target;
            };
        seek.ValueChanged += _ => Show();
        comparison.Toggled += _ => Show();
        Show();
    }

    private void ShowEngagement(Engagement battle)
    {
        var frame = CampaignPanel(battle.Name, 478, 301);
        var scroll=new ScrollContainer {SizeFlagsVertical=Control.SizeFlags.ExpandFill,
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        frame.AddChild(scroll);
        var body=Ui.Column(scroll,8);
        body.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        string duration = battle.EndedDay is int day ? $"Ended {new CampaignDate(day)}" : "Fighting continues";
        Ui.Text(body, $"Began {new CampaignDate(battle.StartedDay)} · {duration} · {battle.Attacks} attacks", 15, Ui.Gold);
        if (Sim.ObservationNation < 0 || Sim.ObservationNation == battle.First.Nation || Sim.ObservationNation == battle.Second.Nation)
        {
            Ui.Text(body,$"{(battle.LastAction-battle.Began)*Sim.Step:0.#} s between first and last contact",13,Ui.Muted);
            if(battle.ControlAtContact is int opening && battle.ControlAtClose is int closing)
            {
                string Holder(int id)=>id>=0 && id<Sim.State.Nations.Count?Sim.State.Nations[id].Name:
                    id==-1?"Unclaimed":"Unobserved";
                var ground=Simulation.GroundReport(battle);
                var line=Ui.Text(body,$"Ground  ·  {Holder(opening)} → {Holder(closing)}"+(ground==null?"":"    ·    "+ground),13,Ui.Muted);
                line.MouseFilter=Control.MouseFilterEnum.Pass;
                line.TooltipText="A 3 × 3 grid at 12 m intervals around first contact. Only ground observed by both sides at entry and close counts.";
                if(battle.Objective!=null)
                    Ui.Text(body,$"Nearby position   {battle.Objective}   ·   {battle.ObjectiveResult}",13,Ui.Muted);
                if(battle.FollowUp is {Day:int reviewed,Control:{Length:9} sample} review)
                {
                    string changes=Simulation.GroundChange(battle.GroundAtClose,sample)??"No shared view of the same ground";
                    string centre=closing>=-1 && sample[4]>=-1?$"   ·   Centre {Holder(closing)} → {Holder(sample[4])}":"";
                    var later=Ui.Text(body,$"Since close   ·   {new CampaignDate(reviewed)}   ·   {changes}{centre}",13,Ui.Muted);
                    later.AutowrapMode=TextServer.AutowrapMode.WordSmart;
                    later.MouseFilter=Control.MouseFilterEnum.Pass;
                    later.TooltipText="The armies observed these positions again after one day. Other events may have changed control.";
                    if(review.Objective!=null)Ui.Text(body,"Later position report   ·   "+review.Objective,13,Ui.Muted);
                }
                else if(battle.FollowUp!=null)Ui.Text(body,"A second survey is due one day after close.",13,Ui.Muted);
            }
            if(!Spectating && battle.EndedDay!=null)
            {
                var rename=Ui.Row(body);
                var title=new LineEdit { Text=battle.Name, MaxLength=48, SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
                rename.AddChild(title);
                MenuButton(rename,"Rename battle",()=>{if(Sim.RenameBattle(battle.Id,title.Text))ShowEngagement(battle);});
            }
            var sides = Ui.Row(body, 14);
            foreach (var party in new[] { battle.First, battle.Second })
            {
                var column = Ui.Column(sides, 6);
                column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                NationFlags.Add(column, new Vector2(50, 30), _view.Nations.Flag(party.Nation));
                Ui.Text(column, Sim.State.Nations[party.Nation].Name, 18, Ui.Gold, true);
                if(battle.Trace.Count!=0)
                {
                    var verdict=Ui.Text(column,Simulation.BattleVerdict(battle,party),15,Ui.Gold,true);
                    verdict.MouseFilter=Control.MouseFilterEnum.Pass;
                    verdict.TooltipText="Military deaths plus surrenders as a share of engaged troops. Under 10 points apart is inconclusive. A 40 point lead with under 25% lost is decisive. Losing 30% makes victory costly. An ordered retreat by half the survivors with under half lost counts as withdrawal.";
                    Ui.Text(column,$"{party.Reinforcements} joined from outside · {party.Withdrawing} withdrawing",13);
                    if(Sim.ObservationNation<0 || party.Nation==Sim.ObservationNation)
                    {
                        Ui.Text(column,$"{party.Shots} ammunition spent · {party.Rations:0.##} food consumed",13);
                        if(party.Supplies is {} supply)
                        {
                            var handover=Ui.Text(column,$"Issued   ·   {supply.Food:0.##} food   ·   {(supply.Wood+supply.Steel)*Simulation.ArrowBundle} rounds   ·   {supply.Tools+supply.Iron} repairs",13,Ui.Muted);
                            handover.MouseFilter=Control.MouseFilterEnum.Pass;
                            handover.TooltipText=$"{supply.Wood} wood and {supply.Steel} steel for ammunition. {supply.Tools} tools and {supply.Iron} iron for repairs. Counts confirmed deliveries to combatants during this battle. Excludes ambiguous transfers.";
                            if(supply.ConvoyFood+supply.ConvoyAmmo+supply.ConvoyRepairs>0)
                            {
                                Ui.Text(column,$"By carrier   ·   {supply.ConvoyFood:0.##} food   ·   {supply.ConvoyAmmo} rounds   ·   {supply.ConvoyRepairs} repairs",13,Ui.Muted);
                                if(supply.DistantFood+supply.DistantAmmo+supply.DistantRepairs>0)
                                    Ui.Text(column,$"From beyond 24 m   ·   {supply.DistantFood:0.##} food   ·   {supply.DistantAmmo} rounds   ·   {supply.DistantRepairs} repairs",13,Ui.Muted);
                            }
                        }
                    }
                }
                Ui.Text(column, $"{party.Strength} soldiers present at contact", 14);
                Ui.Text(column,$"{party.Routs} routs · {party.PrisonersLost} surrendered · {party.LineBreaks} broken formations",13);
                Ui.Text(column,$"{party.MissileHits} missile hits ({party.BatteriesHit} artillery) · {party.MountedHits} mounted hits",13);
                if(party.FriendlyHits>0)
                    Ui.Text(column,$"{party.FriendlyHits} friendly hits · {party.FriendlyDeaths} friendly deaths included in losses",13);
                if(party.KitsLost+party.ShotsLost+party.MountedCasualties>0)
                    Ui.Text(column,$"{party.MountedCasualties} riders killed · {party.KitsLost} kits and {party.ShotsLost} shots lost",13);
                if(party.Engaged>0)
                {
                    Ui.Text(column,$"{party.Engaged} combatants recorded · {party.OfficersLost} officers killed",13);
                    if(battle.EndedDay!=null)Ui.Text(column,$"{party.Survivors} alive at close, including {party.WoundedAtClose} wounded",13);
                    void Roll(string label,Dictionary<int,string>? names)
                    {
                        if(names==null || names.Count==0)return;
                        var summary=Ui.Text(column,$"{label} ({names.Count})   {string.Join(", ",names.Values.Take(2))}",13,Ui.Muted);
                        summary.AutowrapMode=TextServer.AutowrapMode.WordSmart;
                        summary.MouseFilter=Control.MouseFilterEnum.Pass;
                        summary.TooltipText=string.Join("\n",names.Values);
                    }
                    Roll("Companies",party.Companies);
                    Roll("Formations",party.Formations);
                }
                Ui.Text(column, $"{party.MilitaryLosses} military deaths · {party.CivilianLosses} civilian deaths", 14);
                Ui.Text(column, $"{party.StructuresLost} structures lost", 14);
                if (party.Commander != 0) MenuButton(column, "Commander biography", () => ShowBiography(party.Commander));
            }
        }
        var buttons = Ui.Row(frame, 8);
        if(battle.Trace.Count!=0 && (Sim.ObservationNation<0 || Sim.ObservationNation==battle.First.Nation || Sim.ObservationNation==battle.Second.Nation))
            MenuButton(buttons,"Replay contacts",()=>ShowBattleTrace(battle));
        MenuButton(buttons, "Locate", () => { CloseOverlay(); Camera.Focus(battle.Position); }, true);
        MenuButton(buttons, "Chronicle", ShowChronicle);
    }

    private static string EventLabel(HistoricalEventKind type) => type switch
    {
        HistoricalEventKind.Departure => "Emigration", HistoricalEventKind.MilitarySupply => "Field supplies",
        HistoricalEventKind.LeftOffice => "Left office", HistoricalEventKind.MilitaryService => "Battle service",
        HistoricalEventKind.StructureCompleted => "Construction",
        HistoricalEventKind.HouseholdFounded => "New household",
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
