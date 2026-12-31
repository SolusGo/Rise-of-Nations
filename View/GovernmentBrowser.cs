using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private int _browsePage, _browseOffset;
    private string _browseQuery = "";
    private int _browseCategory, _browseOrder, _browseStyle, _browseTheme, _browseDifficulty, _browseScope;
    private readonly HashSet<string> _collapsed = [];

    private static string MechanicLabel(GovernmentRule g) =>
        (Simulation.HasSeatMechanics(g.CatalogueNumber) ? "" : "Planned mechanic · ") + g.Mechanic;

    private static Button Result(Node row, string text, Texture2D icon, Action choose)
    {
        var item = DeskButton(row, text, choose);
        item.Icon = icon;
        item.Alignment = HorizontalAlignment.Left;
        item.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        item.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        item.ToggleMode = true;
        item.FocusEntered += choose;
        return item;
    }

    internal void BrowseGovernments()
    {
        var dialog = Desk("GovernmentBrowser", "The Seat of Power · Government catalogue", "Use government", out var body);
        var current = Draft.Government;
        Government? compare = null;
        var top = Ui.Row(body);
        var search = Entry(top, 100, "Search governments, traits or play guides");
        search.Name = "CatalogueSearch";
        search.TooltipText = "Search rules and traits, or enter at least three characters from a play guide. Try higher bid or three connected roads.";
        search.ClearButtonEnabled = true;
        search.Text = _browseQuery;
        var category = Filter(top, "All categories", _categories, 192);
        category.Name = "CatalogueCategory";
        var scope = Filter(top, "Entire roster", ["Favourites", "Recent", "Recommended", "New in 0.16.2", "Personal goals", "Charter victories"], 127);
        scope.Name = "CatalogueScope";
        var order = Filter(top, "Alphabetical", ["Category", "Complexity", "Catalogue number"], 109);
        var filters = Ui.Row(body);
        var style = Filter(filters, "All playstyles", PlayStyles, 137);
        var theme = Filter(filters, "All themes", Themes, 110);
        var difficulty = Filter(filters, "All levels", Difficulties, 110);
        category.Select(_browseCategory);
        order.Select(_browseOrder);
        scope.Select(_browseScope);
        style.Select(_browseStyle);
        theme.Select(_browseTheme);
        difficulty.Select(_browseDifficulty);
        var cards = new CheckButton { Text = "Cards", ButtonPressed = _marks.Cards };
        filters.AddChild(cards);
        var columns = Ui.Row(body, 12);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var left = NationText.Section(columns, 416);
        var right = NationText.Section(columns, 500);
        var page = Ui.Row(left);
        var list = DeskScroll(left, out var scroll);
        var mast = Ui.Row(right);
        var emblem = NationFlags.Add(mast, new Vector2(39, 26));
        emblem.Texture = _textures[_seat];
        var title = Ui.Text(mast, "", 20, Ui.Gold, true);
        title.ClipText = true;
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var preview = DeskScroll(right, out var detailScroll);
        var actions = Ui.Row(right);
        var matches = Array.Empty<Government>();
        var visible = new Dictionary<Government, Button>();
        int PageSize() => cards.ButtonPressed ? 6 : 14;
        var previous = DeskButton(page, "‹");
        var count = Ui.Text(page, "", 13, Ui.Muted);
        Ui.Space(page);
        var next = DeskButton(page, "›");
        var roll = DeskButton(page, "Random result");
        var star = DeskButton(actions, "Favourite");
        var pin = DeskButton(actions, "Compare");
        previous.Pressed += () => Page(_browsePage - 1);
        next.Pressed += () => Page(_browsePage + 1);
        roll.Pressed += () => Jump(matches[Random.Shared.Next(matches.Length)]);
        roll.TooltipText = "Pick from every page of the current results. Select a category first to roll within it.";
        star.Pressed += () =>
        {
            if (!_marks.Favourites.Remove((int)current)) _marks.Favourites.Add((int)current);
            SaveBookmarks();
            if (scope.Selected == 1) Rebuild(false);
            else Preview(current);
        };
        pin.Pressed += () =>
        {
            compare = compare is null ? current : null;
            Preview(current);
        };
        DeskButton(actions, "Current nation", () => { Reset(); Jump(Draft.Government); });
        DeskButton(filters, "Reset filters", Reset);
        DeskButton(filters, "Random any", () => { Reset(); Jump(matches[Random.Shared.Next(matches.Length)]); });
        void Reset()
        {
            search.Text = "";
            foreach (var filter in new[] { category, scope, style, theme, difficulty, order }) filter.Select(0);
            _collapsed.Clear();
            Rebuild(true);
        }
        bool Match(Government id, string index)
        {
            var rule = _catalog.Governments[id];
            var tags = _styles[rule.CatalogueNumber];
            if (_browseCategory > 0 && rule.Category != _categories[_browseCategory - 1] ||
                _browseStyle > 0 && !tags.Contains(PlayStyles[_browseStyle - 1]) ||
                _browseTheme > 0 && !tags.Contains(Themes[_browseTheme - 1]) ||
                _browseDifficulty > 0 && Complexity(rule) != Difficulties[_browseDifficulty - 1] ||
                !index.Contains(_browseQuery, StringComparison.OrdinalIgnoreCase) && !Game.StrategyMatches(rule.CatalogueNumber,_browseQuery)) return false;
            return _browseScope switch
            {
                1 => _marks.Favourites.Contains((int)id),
                2 => _marks.Recent.Contains((int)id),
                3 => Simulation.HasSeatMechanics(rule.CatalogueNumber) &&
                    (rule.Complexity <= 2 || rule.Focus == (Draft.Focus ?? _catalog.Governments[Draft.Government].Focus)),
                4 => rule.CatalogueNumber is >=266 and <=765 and not (363 or 381 or 441 or 518 or >=660 and <=668 or 736),
                5 => rule.CatalogueNumber is >=656 and <=695,
                6 => CharterRecord.Title(rule.CatalogueNumber)!=null,
                _ => true
            };
        }
        void Rebuild(bool first)
        {
            _browseQuery = search.Text.Trim();
            (_browseCategory, _browseOrder, _browseStyle, _browseTheme, _browseDifficulty, _browseScope) =
                (category.Selected, order.Selected, style.Selected, theme.Selected, difficulty.Selected, scope.Selected);
            var query = _governmentIndex.Where(g => Match(g.Id, g.Search)).Select(g => g.Id);
            matches = (_browseOrder switch
            {
                1 => query.OrderBy(id => CategoryOf(_catalog.Governments[id])),
                2 => query.OrderBy(id => _catalog.Governments[id].Complexity),
                3 => query.OrderBy(id => _catalog.Governments[id].CatalogueNumber),
                _ when _browseScope == 2 => query.OrderBy(id => _marks.Recent.IndexOf((int)id)),
                _ => query
            }).ToArray();
            Page(first ? 0 : _browsePage);
        }
        void Jump(Government id)
        {
            int index = Array.IndexOf(matches, id);
            if (index < 0) return;
            current = id;
            _collapsed.Remove(_catalog.Governments[id].Category);
            Page(index / PageSize());
            if (visible.TryGetValue(id, out var button))
                scroll.CallDeferred(ScrollContainer.MethodName.EnsureControlVisible, button);
        }
        void Page(int number)
        {
            Ui.Clear(list);
            visible.Clear();
            int size = PageSize(), pages = Math.Max(1, (matches.Length + size - 1) / size);
            _browsePage = Math.Clamp(number, 0, pages - 1);
            count.Text = $"{matches.Length} results   ·   {_browsePage + 1} / {pages}";
            previous.Disabled = _browsePage == 0;
            next.Disabled = _browsePage == pages - 1;
            dialog.GetOkButton().Disabled = star.Disabled = pin.Disabled = roll.Disabled = matches.Length == 0;
            scroll.ScrollVertical = 0;
            if (matches.Length == 0)
            {
                NationText.Paragraph(list, "No matches. Reset filters or remove a search term.", 15);
                Ui.Clear(preview);
                title.Text = "No matching government";
                return;
            }
            var pageIds = matches.Skip(_browsePage * size).Take(size).ToArray();
            string? last = null;
            foreach (var id in pageIds)
            {
                var rule = _catalog.Governments[id];
                if (_browseOrder == 1)
                {
                    string key = rule.Category;
                    if (key != last)
                    {
                        last = key;
                        var toggle = DeskButton(list, (_collapsed.Contains(key) ? "+  " : "−  ") + key, () =>
                        {
                            if (!_collapsed.Add(key)) _collapsed.Remove(key);
                            Page(_browsePage);
                        });
                        toggle.AddThemeColorOverride("font_color", Ui.Gold);
                        toggle.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                    }
                    if (_collapsed.Contains(key)) continue;
                }
                var item = Result(list, $"{rule.CatalogueNumber:000}   {rule.Name}",
                    Heraldry.Icon(Emblem(rule), 20), () => Preview(id));
                item.TooltipText = $"{rule.Category} · {Complexity(rule)}\n{MechanicLabel(rule)}";
                if (_marks.Favourites.Contains((int)id)) item.AddThemeColorOverride("font_color", Ui.Gold);
                visible.Add(id, item);
                if (cards.ButtonPressed)
                {
                    NationText.Paragraph(list, $"{Complexity(rule)} · {rule.LeaderTitle}   /   {MechanicLabel(rule)}", 13);
                    list.AddChild(new HSeparator());
                }
            }
            if (visible.Count == 0)
            {
                dialog.GetOkButton().Disabled = star.Disabled = pin.Disabled = true;
                Ui.Clear(preview);
                title.Text = "Expand a category to select a government";
                return;
            }
            Preview(visible.ContainsKey(current) ? current : visible.Keys.First());
        }
        void Preview(Government id)
        {
            current = id;
            foreach (var row in visible) row.Value.SetPressedNoSignal(row.Key == current);
            var rule = _catalog.Governments[id];
            Ui.Clear(preview);
            detailScroll.ScrollVertical = 0;
            title.Text = rule.Name;
            title.TooltipText = title.Text;
            star.Text = _marks.Favourites.Contains((int)id) ? "Unfavourite" : "Favourite";
            pin.Text = compare is null ? "Compare" : "Stop comparing";
            if (compare is Government other)
            {
                if (other == current)
                    NationText.Paragraph(preview, "Choose another government to compare with this one.", 14, Ui.Green);
                else
                {
                    var pair = Ui.Row(preview, 12);
                    foreach (var gov in new[] { other, current })
                    {
                        var side = Ui.Column(pair, 5);
                        side.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                        NationText.Paragraph(side, _catalog.Governments[gov].Name, 16, Ui.Gold);
                        DescribeGovernment(side, gov);
                    }
                    return;
                }
            }
            DescribeGovernment(preview, id);
        }
        foreach (var filter in new[] { category, scope, style, theme, difficulty, order })
            filter.ItemSelected += _ => Rebuild(true);
        search.TextChanged += _ => Rebuild(true);
        search.TextSubmitted += _ => { if (matches.Length > 0) Jump(matches[0]); };
        cards.Toggled += active =>
        {
            _marks.Cards = active;
            SaveBookmarks();
            if (matches.Length > 0) Jump(current);
        };
        void Remember() => _browseOffset = scroll.ScrollVertical;
        dialog.Canceled += Remember;
        dialog.Confirmed += () =>
        {
            Remember();
            if (visible.ContainsKey(current))
            {
                _governmentSearch.Text = "";
                _governmentGroup.Select(0);
                ApplyGovernment(current);
                RefreshGovernmentPicker();
            }
            dialog.QueueFree();
        };
        int saved = _browseOffset;
        Rebuild(false);
        dialog.PopupCentered();
        scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, saved);
        search.GrabFocus();
    }

    internal static string? DecisionPreview(int number) =>
        OpeningMoves.GetValueOrDefault(number) ?? MandatePreview(number) ?? CollectivePreview(number) ??
        KinPreview(number) ?? FeudalPreview(number) ?? SynodPreview(number) ?? FaithPreview(number) ??
        LegionPreview(number) ?? DefencePreview(number) ?? EnterprisePreview(number) ?? CommercePreview(number) ??
        VenturePreview(number) ?? FinancePreview(number) ?? SciencePreview(number) ?? LaboratoryPreview(number) ??
        ExamPreview(number) ??
        EducationPreview(number) ??
        HealthPreview(number) ??
        AgrarianPreview(number) ??
        HarvestPreview(number) ??
        WorksPreview(number) ??
        WorkshopPreview(number) ??
        TransitPreview(number) ??
        AthleticsPreview(number) ??
        SportsPreview(number) ??
        NetworkPreview(number) ??
        GamingPreview(number) ??
        GamesPreview(number) ??
        ArtsPreview(number) ??
        LeaguePreview(number) ??
        MediaPreview(number) ??
        CulinaryPreview(number) ??
        EntertainmentPreview(number) ??
        HospitalityPreview(number) ??
        OutlawPreview(number) ??
        ExilePreview(number) ??
        SecretPreview(number) ??
        NomadPreview(number) ??
        EcologyPreview(number) ??
        MaritimePreview(number) ??
        RevolutionPreview(number) ??
        DystopiaPreview(number) ??
        UtopiaPreview(number) ??
        FantasyPreview(number) ??
        StellarPreview(number) ??
        RealmPreview(number) ??
        FuturePreview(number) ??
        OriginPreview(number) ??
        CharactersPreview(number) ??
        PersonaPreview(number) ??
        InternetPreview(number) ??
        ExperimentPreview(number) ??
        HobbyPreview(number) ??
        AbsurdPreview(number);

    private void DescribeGovernment(Node body, Government id)
    {
        var g = _catalog.Governments[id];
        void Line(string text, Color? color = null) => NationText.Paragraph(body, text, 14, color);
        var identity = Ui.Row(body, 9);
        SeatEmblems.Add(identity, g.CatalogueNumber);
        NationText.Paragraph(identity, $"{g.Category}  ·  {Complexity(g)}", 14, Ui.Gold)
            .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (g.Description != g.Mechanic) Line(g.Description, Ui.Paper);
        Line(MechanicLabel(g), Simulation.HasSeatMechanics(g.CatalogueNumber) ? Ui.Green : Ui.Red);
        if (DecisionPreview(g.CatalogueNumber) is {} example)
            Line($"In play   ·   {example}", Ui.Paper);
        Game.StrategyGuide(body,g.CatalogueNumber,Game.StrategyMatches(g.CatalogueNumber,_browseQuery));
        if(CharterRecord.Title(g.CatalogueNumber) is {} victory)
        {
            string setup=g.CatalogueNumber switch
            {
                194=>" Enable diplomacy and start with at least three nations for two export partners.",
                357=>" Enable diplomacy and start with a rival for the international cup.",
                441=>" Enable food inventories for meal service.",
                _=>""
            };
            Line($"Charter victory   ·   {victory}. Select Charter victories at founding.{setup}",Ui.Gold);
        }
        if(SeatFacilities.All.TryGetValue(g.CatalogueNumber,out var site))
            Line($"Project   ·   {site.Name}   ·   {site.Host}\n{site.Activity}",Ui.Muted);
        if(g.CatalogueNumber is >=656 and <=695)
            Line("Choose a founding portrait and story under Leadership. Start a personal goal in Government during play.",Ui.Gold);
        Line($"{g.LeaderTitle} · {Simulation.SuccessionSummary(g)}");
        Line("Playstyle   " + string.Join(" · ", _styles[g.CatalogueNumber]));
        foreach (var effect in NationText.Effects(g))
            Line($"{effect.Value} {effect.Name}", effect.Benefit ? Ui.Green : Ui.Red);
        Line($"Tax ceiling {g.MaxTax:P0} · AI focus {g.Focus}");
        Line(g.CatalogueNumber==691 ? "Enable diplomacy and at least five nations for the congress." :
            g.CatalogueNumber is 683 or 684 ? "Enable diplomacy and keep another leader in contact for the personal goal." :
            g.CatalogueNumber==441 ? "Enable food inventories to supply the restaurant and manage recipes." :
            _styles[g.CatalogueNumber].Contains("Maritime") ? "Start on an archipelago and develop a coastal settlement." :
            g.Focus == AiFocus.Military ? "Try Dominion. Expand your food stock before training a company." :
            g.Focus == AiFocus.Commerce ? "Try Prosperity. Connect suppliers to a staffed market." :
            g.Focus == AiFocus.Frontier ? "Enable fog of war and send scouts to locate expansion sites." :
            "Start with a standard map and three nations to learn the charter.");
        if(_historicInstitutions.HasValue)
            Line("Government overview currently overrides the founder’s presentation across campaigns.",Ui.Muted);
        InstitutionDisplay.Preview(body,id,g,_progression,_progression?.Start??0,
            _historicInstitutions ?? Draft.Anachronistic!=true);
        if (g.SignatureTraits.Length == 0) { Line("Exclusive traits pending.", Ui.Red); return; }
        Line($"Signatures   ·   {g.SignatureTraits.Length}   ·   Pair bonus {NationText.Pair(g)}", Ui.Gold);
        var recommended = CompatibleSet(g.SignatureTraits, 2);
        Line("Try together   " + string.Join(" + ", recommended.Select(t => _catalog.Traits[t].Name)), Ui.Green);
        foreach (var t in g.SignatureTraits) Line($"{_catalog.Traits[t].Name} · {_traitText[t]}", Ui.Paper);
    }

    private static readonly Dictionary<int, string> OpeningMoves = new()
    {
        [1] = "Seek support for a disputed heir from separate households and districts. A friendly treaty partner can witness the compact.",
        [2] = "Promise offices to secure votes. Fund each promise before asking the electors to ratify the result.",
        [3] = "Arrange an inheritance if you can wait four days. A faster grant raises tax discontent.",
        [4] = "Seat one patron from each guild. Invite sealed bids, choose a household and deliver timber before the contract expires.",
        [5] = "Reserve royal assent for influence. Return a power when the crown needs trust.",
        [6] = "Compel construction during a building push. Use amnesty to bring opposition down.",
        [7] = "Fund both realms before pooling their budget shares for a joint project.",
        [8] = "Nominate a ward, delegate lessons and transfer the seal to the trained deputy.",
        [9] = "Record a reign for influence. Commission a critical edition if the chronicles are challenged.",
        [10] = "Auction a monopoly for immediate cash. Redeem it when trade becomes more valuable.",
        [11] = "Raise the royal standard and review the guard after a fresh day of personal service.",
        [12] = "Teach navigation twice to make a chart ashore. Publish a chart to rebuild trust.",
        [13] = "Budget for sacred feasts as obligations accumulate. A blessing improves happiness.",
        [14] = "Register a successor before recognising a marriage alliance for population growth.",
        [15] = "Negotiate with a different household, then convene the houses to review succession.",
        [16] = "Sponsor a seat for faster civic building. Hold an audience before rivalry grows.",
        [17] = "Charter a research academy, then consult established interests to ease resistance.",
        [18] = "Call regional contingents for training. Settle their grants or fund a capital contingent.",
        [19] = "Repurchase an estate to speed up housing. Sell it back if trust becomes urgent.",
        [20] = "Fortify a march while local loyalty is high. Concede rights if support drops.",
        [21] = "Keep taxes at or below 20% for the Shield oath. The Hospice order favours recovery.",
        [22] = "Endow a fief for storage. Divide estates equally when junior claims accumulate.",
        [23] = "Hire a tutor, pass the state exam and spend the diploma on a research chair.",
        [24] = "Build enthusiasm on tour. Send a deputy when the ruler needs rest.",
        [25] = "Prepare a writ before registering an occupied title. Expand the chancery to ease strain.",
        [26] = "Assign the six district seats. An unhoused population needs at least one housing delegate.",
        [27] = "Pair a public guarantee with a private one before ratifying a neutral accord.",
        [28] = "Gather adult residents near the capital. Ring the bell when enough can stay for a vote.",
        [29] = "Recruit volunteers and spend accumulated service days on clinics or repair teams.",
        [30] = "Check household needs and campaign for a binding vote before the ballot closes.",
        [31] = "Fund the least loyal province and leave enough treasury for the next transfer.",
        [32] = "Choose between a tax ceiling and treasury discretion. An appeal can reopen the case.",
        [33] = "Invite a town to host a joint route. Keep its loyalty above 45 through completion.",
        [34] = "Find a coalition partner before risking a confidence vote.",
        [35] = "Draw a senator by lot and consider a proposal from their line of work.",
        [36] = "Campaign for a mandate and decide whether to veto a levy or sign a works order.",
        [37] = "Choose a premier, split responsibilities and negotiate a truce before tensions peak.",
        [38] = "Try equal town votes or population-weighted districts. Watch the smallest constituencies.",
        [39] = "Give residents a budget and fund the proposal that best matches their needs.",
        [40] = "Register a proxy for each issue. Split the appointments to avoid concentrating power.",
        [41] = "Bring the represented groups together and settle objections before the deadline.",
        [42] = "Appoint a citizen panel and review its recommendation before acting.",
        [43] = "Begin with a local delegate, then advance their proposal through the council tiers.",
        [44] = "Secure approval in both houses. The regional chamber may disagree with the popular vote.",
        [45] = "Secure 67% support for an amendment and uphold its commitments.",
        [46] = "Hold public hearings and finance the reserve before asking for a conservation vote.",
        [47] = "Choose a social guarantee you can meet and fund safeguards against a breach.",
        [48] = "Hold a workplace election. The winning delegate needs to stay employed.",
        [49] = "Commission a crewed warship and set aside a purse for distribution after a capture.",
        [50] = "Charter a new district. Grow it to five residents to earn its first seat.",
        [51] = "Staff civic offices and maintain relays for remote voting.",
        [52] = "Choose a measure and collect signatures from a third of the electorate.",
        [53] = "Move the meeting between towns on schedule to build accord.",
        [54] = "Read the petition count. Poor living conditions can trigger an early election.",
        [55] = "Offer each bloc a concession before the six-day agreement expires.",
        [56] = "Open registry offices and assign clerks to permits or relief claims before queues overwhelm the districts.",
        [57] = "Commission two directors, balance field and supply loyalties, then ratify joint defence plans.",
        [58] = "Monitor the largest command, trade patronage for allegiance and contain rival influence.",
        [59] = "Centralise authority, name a deputy and sustain the administration through succession.",
        [60] = "Canvass internal factions and resolve competing priorities at a party congress.",
        [61] = "Prepare contingency plans and give up emergency powers before they erode trust.",
        [62] = "Assign named officers to protection and oversight, then rotate tired staff.",
        [63] = "Route orders to distant towns and use relay posts to keep urgent messages moving.",
        [64] = "Set research or construction targets, then manage opposition to the development plan.",
        [66] = "Charter an operating industry. Add a worker trust to counter industrial action and broaden the board vote.",
        [65] = "Divide six votes among the president and two councillors to pass executive programmes.",
        [363] = "Build a wall, match its angle to a climber’s strengths and enter a meet after training.",
        [381] = "Sign three starters, scrimmage to scout your rival and choose a counter before league play.",
        [441] = "Hire a chef and protect civilian food reserves. Check the cover price before the fourth service.",
        [518] = "Appoint a quartermaster. Win a crew vote and leave hold space for your share of a captured cargo.",
        [660] = "Sponsor an unhoused resident and arrange shelter before the three-day review.",
        [661] = "Stage a challenge to gain notoriety. Reconcile before opposition grows too strong.",
        [662] = "Meet residents on tour and take a break when appearances cause scandal.",
        [663] = "Forecast treasury growth, then save five gold before the three-day review.",
        [664] = "Choose an apprentice and teach the skills they will inherit upon accession.",
        [665] = "Review the prophecy and decide whether a sacrifice is worth the cost.",
        [666] = "Appoint a minister, delegate authority and watch their ambition before recalling them.",
        [667] = "Share camp chores with a resident. Visit a workplace and a service member as the settlement grows.",
        [668] = "Found a colony, record observations and publish your findings when the colony grows.",
        [736] = "Add a storey for beds. Lay a transit line to relieve the pressure of denser housing."
    };
}
