using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowIndustry() => ShowIndustry(null);

    private void ShowIndustry(string? message, int offset = 0)
    {
        if (!_playing || Spectating) return;
        var body = CampaignPanel("Industry", 450, 300);
        var nation = Sim.State.Nations[0];
        var stocks = new HFlowContainer();
        body.AddChild(stocks);
        foreach (var material in Enum.GetValues<Resource>().Where(r => r > Resource.Gold))
        {
            var totals = Ui.Column(stocks, 3);
            totals.CustomMinimumSize = new Vector2(185, 0);
            Ui.Text(totals, $"{material}   {nation.Amount(material):0.#}", 16, Ui.Gold);
            Ui.Text(totals, $"+{nation.Production[(int)material]:0.#} / −{nation.Consumption[(int)material]:0.#} last day", 13, Ui.Muted);
        }
        string policy = Sim.PolicyActive(0, CivicPolicy.CleanAir) ? "Clean air policy active" : "Clean air policy inactive";
        NationText.Paragraph(body, message ?? $"{policy}   ·   Filters cut new emissions by 65%. Home exposure above 3 harms health.");
        var air = Sim.ResidentialAir(0);
        if (air.Home is { } home)
        {
            var warning = Ui.Row(body, 8);
            Ui.Text(warning, $"Peak home exposure {air.Peak:0.00}   ·   {air.Endangered} homes above 3", 14, Ui.Gold);
            MenuButton(warning, "Locate worst exposure", () => { CloseOverlay(); FocusSite(home.Id); });
        }
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var facilities = Ui.Column(scroll, 8);
        facilities.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (var site in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && Sim.Rules.Buildings[b.Kind].Recipe is not null))
        {
            var rule = Sim.Rules.Buildings[site.Kind];
            var recipe = Sim.Line(site)!;
            var op = site.Factory;
            var card = Ui.Column(facilities, 4);
            var row = Ui.Row(card, 8);
            Ui.Text(row, $"{rule.Name}  #{site.Id}", 17, Ui.Gold);
            Ui.Space(row);
            if (site.Complete) Ui.Text(row, $"{Sim.Workers(site.Id)}/{Sim.StaffingLimit(site)} staff", 14);
            MenuButton(row, "Locate", () => { CloseOverlay(); FocusSite(site.Id); });
            if (!site.Complete || site.Health <= 0)
            {
                NationText.Paragraph(card, site.Health <= 0 ? "Facility unavailable" : $"Under construction  ·  {site.Progress:P0}");
                continue;
            }
            string inputs = string.Join("   +   ", recipe.Inputs.Select(i => $"{i.Value:0.#} {i.Key} ({Sim.FactoryStock(site, i.Key):0.#} available)"));
            string output = recipe.Product is { } product ?
                $"{product} ({Math.Max(0, Sim.FactoryFreeSpace(site, product)):0.#} space)" : "s of power   ·   4 factories within 32 m";
            NationText.Paragraph(card, $"{inputs}   →   {recipe.Output:0.#} {output}");
            string status = Sim.FactoryStatus(site, findSource: true);
            if (status.Length == 0) status = "Operating";
            string progress = $"Batch {(op?.Work ?? 0) / recipe.Work:P0}   ·   {op?.Batches ?? 0} finished";
            if (site.Kind == BuildingKind.PowerStation)
            {
                int served = Sim.State.Buildings.Values.Count(b => b.Nation == 0 && Sim.PowerSource(b) == site.Id);
                if (op is { PowerSeconds: > 0 }) progress = $"{op.PowerSeconds}s of power left";
                progress += $"   ·   Serving {served}/4";
            }
            if (Sim.PowerSource(site) is > 0 and var station) progress += $"   ·   +35% from station #{station}";
            NationText.Paragraph(card, $"{status}   ·   {progress}", 14, Ui.Gold);
            var actions = new HFlowContainer();
            card.AddChild(actions);
            bool paused = op?.OperatorPause ?? false;
            MenuButton(actions, paused ? "Resume" : "Pause", () =>
            {
                bool success = Sim.SetFactoryPause(0, site.Id, !paused);
                ShowIndustry(success ? null : "This facility is unavailable.", scroll.ScrollVertical);
            });
            if (op?.FilterInstalled != true)
                MenuButton(actions, "Fit filter  ·  4 Tools + 4 Steel + 12 Gold", () =>
                {
                    bool success = Sim.InstallFilter(0, site.Id);
                    ShowIndustry(success ? $"Filter installed at {rule.Name} #{site.Id}. Existing pollution dissipates over time." :
                        "Check the treasury and unreserved supplies near this facility.", scroll.ScrollVertical);
                });
            string filter = op?.FilterInstalled == true ? "Filtered" : "Unfiltered";
            Ui.Text(actions, $"  {filter}   ·   Pollution {op?.Pollution ?? 0:0.0}   ·   Today +{op?.EmissionsToday ?? 0:0.0}", 14, Ui.Muted)
                .SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            card.AddChild(new HSeparator());
        }
        if (facilities.GetChildCount() == 0)
            NationText.Paragraph(facilities, "Research Charcoal ovens to turn wood into fuel at a Charcoal Kiln. Steelmaking adds the Foundry.");
        if (offset > 0) scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, offset);
        var buttons = new HFlowContainer();
        body.AddChild(buttons);
        MenuButton(buttons, "Return to campaign", CloseOverlay, true);
        MenuButton(buttons, "Research", () => ShowResearch());
        MenuButton(buttons, "Council", () => ShowCouncil());
        if (Sim.HasLocalInventories) MenuButton(buttons, "Freight", ShowFreight);
        if (Sim.HasLocalInventories) MenuButton(buttons, $"Railways [{RailwaysShortcut}]", () => ShowRailways());
    }

    private void StageResearchLoadCheck()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(LocalStores: true));
        var nation = game.State.Nations[0];
        var campus = nation.Capital + new Point(0, 12);
        var school = Add(BuildingKind.University, campus);
        var source = Add(BuildingKind.Warehouse, campus + new Point(48, 0));
        source.Inventory = new float[Nation.ResourceCount];
        foreach (var material in new[] { Resource.Fuel, Resource.Steel })
            source.Inventory[(int)material] = nation.Stock[(int)material] = 30;
        nation.Stock[(int)Resource.Gold] = 150;
        nation.Research.Completed.UnionWith(_rules.Technologies["steam-engines"].Requires);
        var scholar = game.State.Citizens.Values.First(p => game.CanOrder(p, 0));
        scholar.Workplace = school.Id;
        scholar.Position = campus;
        scholar.Activity = Activity.Working;
        game.QueueTechnology(0, "steam-engines");
        Mount(Simulation.Load(_rules, game.Save()), true);
        SetSpeed(0);
        string snapshot = Sim.Save();
        ShowResearch();
        Press(_overlay!, "Find idle worker");
        if (Sim.Save() != snapshot || Workers.Count != 1) throw new InvalidOperationException("Preview changed research or worker orders.");
        Press(_overlay!, "Send selected worker");
        if (Sim.State.Citizens[Workers.First()].Freight is not { ResearchProject: "steam-engines", Material: Resource.Fuel } ||
            Sim.NextResearchLoad(0) != null) throw new InvalidOperationException("Research delivery was not assigned once.");
        GD.Print("Verified research preview, idle selection and one explicit freight order.");

        Building Add(BuildingKind kind, Point position)
        {
            var site = new Building { Id = game.State.NextId++, Nation = 0, Kind = kind, Position = position,
                Progress = 1, Health = _rules.Buildings[kind].Health };
            game.State.Buildings.Add(site.Id, site);
            return site;
        }
    }

    internal void ShowResearch(string? message = null)
    {
        if (!_playing) return;
        if (Sim.HasAges) { ShowAges(); return; }
        var body = CampaignPanel("Research", 491, 297);
        var top = Ui.Row(body, 8);
        var filter = new OptionButton();
        filter.AddItem("All fields");
        foreach (var branch in Enum.GetValues<ResearchField>()) filter.AddItem(branch.ToString(), 1 + (int)branch);
        filter.Select(0);
        top.AddChild(filter);
        Ui.Space(top);
        var programme = Sim.State.Nations[0].Research;
        var pause = new CheckButton { Text = "Pause research", ButtonPressed = programme.Paused };
        top.AddChild(pause);
        var notice = Ui.Text(body, message ?? "", 14, Ui.Muted);
        var current = Ui.Text(body, "", 14, Ui.Gold);
        current.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var supply = Ui.Column(body, 4);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var catalogue = Ui.Column(scroll, 7);
        catalogue.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MenuButton(body, "Return to campaign", CloseOverlay, true);

        void Refresh()
        {
            Ui.Clear(supply);
            if (programme.Queue.FirstOrDefault() is string active)
            {
                var def = Sim.Rules.Technologies[active];
                float spent = programme.Progress.GetValueOrDefault(active);
                string blockage = Sim.ResearchStatus(0, active);
                float speed = Sim.ResearchRate(0, active);
                current.Text = $"{def.Name} · {spent / def.Work:P0} · " +
                    (speed > 0 ? $"{Math.Ceiling((def.Work - spent) / speed):0} simulation seconds at current staffing" : blockage);
                if (Sim.HasLocalInventories && !Spectating)
                {
                    var carrier = Sim.State.Citizens.Values.FirstOrDefault(p => p.Nation == 0 && p.Health > 0 &&
                        p.Freight?.ResearchProject == active);
                    if (carrier?.Freight is { } trip)
                    {
                        string action = trip.Loaded ? $"carrying {carrier.Cargo:0.##}" : "collecting";
                        Ui.Text(supply, $"{carrier.PersonalName} · {action} {trip.Material} · #{trip.Origin} → #{trip.Destination}", 14, Ui.Green);
                    }
                    else if (Sim.NextResearchLoad(0) is { } load)
                    {
                        string Depot(int id) => $"{Sim.Rules.Buildings[Sim.State.Buildings[id].Kind].Name} #{id}";
                        var actions = new HFlowContainer();
                        supply.AddChild(actions);
                        Ui.Text(actions, $"Bring {load.Quantity:0.##} {load.Material} · {Depot(load.Origin)} → {Depot(load.Destination)}  ", 14, Ui.Gold)
                            .SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                        MenuButton(actions, "Find idle worker", () =>
                        {
                            CycleIdleWorker();
                            notice.Text = Workers.Count == 1 && Sim.IdleWorkers(0).Any(p => Workers.Contains(p.Id))
                                ? $"Selected {Sim.State.Citizens[Workers.First()].PersonalName}. Confirm to send." : "No idle worker available.";
                            Refresh();
                        });
                        MenuButton(actions, "Send selected worker", () =>
                        {
                            notice.Text = Workers.Count == 1 && Sim.SendResearchLoad(0, Workers.First(), load)
                                ? "Delivery ordered. The worker will wait after supplying this material."
                                : "Choose one idle worker who can walk to the source.";
                            Refresh();
                        }).Disabled = Workers.Count != 1;
                    }
                }
            }
            else current.Text = "No research queued. Scholars need a staffed Civic Office, School or University.";
            Ui.Clear(catalogue);
            foreach (var (key, definition) in Sim.Rules.Technologies.Where(item =>
                filter.Selected == 0 || (int)item.Value.Field + 1 == filter.GetSelectedId()))
            {
                var line = Ui.Row(catalogue, 10);
                var details = Ui.Column(line, 3);
                details.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                bool complete = programme.Completed.Contains(key);
                bool queued = programme.Queue.Contains(key);
                Ui.Text(details, $"{definition.Name} · {definition.Field}" + (complete ? " · Completed" : queued ? " · Queued" : ""),
                    17, complete ? Ui.Green : Ui.Gold, true);
                Ui.Text(details, $"{Simulation.FacilityName(definition.Facility)} · {definition.Work:0} work · {Ui.Cost(definition.Cost)}", 13, Ui.Muted);
                var effects = definition.Effects.Select(e => $"{e.Key} {e.Value:+0%;-0%}").ToList();
                if (definition.Sight > 0) effects.Add($"Scout vision +{definition.Sight:0} m");
                if (definition.Capacity > 0) effects.Add($"Freight load +{definition.Capacity:0}");
                effects.AddRange(Sim.Rules.Buildings.Values.Where(building => building.Technology == key).Select(b => $"Unlocks {b.Name}"));
                Ui.Text(details, string.Join(" · ", effects), 14, Ui.Paper).AutowrapMode = TextServer.AutowrapMode.WordSmart;
                if (definition.Requires.Length > 0)
                    Ui.Text(details, "Requires " + string.Join(" and ", definition.Requires.Select(id => Sim.Rules.Technologies[id].Name)), 13, Ui.Muted);
                if (queued)
                {
                    MenuButton(line, "Prioritise", () =>
                    {
                        notice.Text = Sim.PrioritiseTechnology(0, key) ? "Moved to the front of the queue." : "Complete its prerequisites first.";
                        Refresh();
                    });
                    MenuButton(line, "Remove", () => { Sim.RemoveTechnology(0, key); Refresh(); });
                }
                else if (!complete)
                    MenuButton(line, "Queue", () =>
                    {
                        notice.Text = Sim.QueueTechnology(0, key) ?? "Research queued.";
                        Refresh();
                    });
            }
        }
        pause.Toggled += value => { Sim.PauseResearch(0, value); Refresh(); };
        filter.ItemSelected += _ => Refresh();
        Refresh();
    }

    internal void ShowCouncil(string? message = null) => CouncilAgenda(null, false, message);

    private void CouncilAgenda(CivicPolicy? selected, bool history = false, string? message = null)
    {
        if (!_playing || Spectating) return;
        var body = CampaignPanel("National council", 493, 293);
        var nation = Sim.State.Nations[0];
        var motions = Sim.State.Motions.Values.Where(m => m.Nation == 0)
            .GroupBy(m => m.Policy).ToDictionary(g => g.Key, g => g.Last());
        var policy = selected ?? motions.Values.Where(m => m.Status == MotionStatus.Pending)
            .OrderBy(m => m.DecisionDay).ThenBy(m => m.Id).FirstOrDefault()?.Policy ?? CivicPolicy.Rationing;
        var motion = motions.GetValueOrDefault(policy);
        bool pending = motion?.Status == MotionStatus.Pending;
        bool active = motion?.Status == MotionStatus.Enacted;
        bool decided = active || history;
        var rule = Sim.Rules.CivicPolicies[policy];
        var header = Ui.Row(body, 10);
        NationFlags.Add(header, new Vector2(42, 27), _view.Nations.Flag(0));
        var government = Sim.Policy(0).Government;
        Ui.Text(header, government.Name, 17, Ui.Gold);
        Ui.Text(header, nation.Leader?.Name ?? "Vacant office", 15);
        Ui.Space(header);
        MenuButton(header, "Leadership", () => ShowLeadership());
        Ui.Text(header, $"Treasury   {nation.Amount(Resource.Gold):0.#} gold", 16, Ui.Gold);

        var content = Ui.Row(body, 20);
        content.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var list = new ScrollContainer { CustomMinimumSize = new Vector2(282, 0),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        content.AddChild(list);
        var agenda = Ui.Column(list, 8);
        agenda.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        Ui.Text(agenda, "LEGISLATIVE AGENDA", 13, Ui.Muted);
        foreach (var (key, item) in Sim.Rules.CivicPolicies.OrderBy(pair => pair.Key))
        {
            var last = motions.GetValueOrDefault(key);
            string state = last?.Status switch
            {
                MotionStatus.Pending => $"Vote on {new CampaignDate(last.DecisionDay)}",
                MotionStatus.Enacted => $"Active until {new CampaignDate(last.EndDay)}",
                _ => $"{item.Cost:0} gold   ·   {item.Duration} days"
            };
            var tab = MenuButton(agenda, $"{item.Name}\n{state}", () => CouncilAgenda(key), key == policy);
            tab.Alignment = HorizontalAlignment.Left;
            tab.CustomMinimumSize = new Vector2(0, 55);
            if (key == policy) list.CallDeferred(ScrollContainer.MethodName.EnsureControlVisible, tab);
            tab.AddThemeFontSizeOverride("font_size", 15);
        }

        var scroll = new ScrollContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        content.AddChild(scroll);
        var inset = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        inset.AddThemeConstantOverride("margin_right", 12);
        scroll.AddChild(inset);
        var detail = Ui.Column(inset, 7);
        void Line(string value, Color? colour = null, int size = 15) =>
            Ui.Text(detail, value, size, colour).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Ui.Text(detail, rule.Name, 23, Ui.Gold, true);
        Line(rule.Description);
        var restriction = Sim.PolicyEligibility(0, policy);
        if (!decided && !pending && restriction != null) Line(restriction, Ui.Red);
        if (policy == CivicPolicy.WageRelief)
            Line($"Posted tax {nation.Tax:P0}   ·   During relief {nation.Tax * .5f:P1}   ·   Saving on the last payroll {nation.Money.LastPayroll * nation.Tax * .5f:0.##} gold", Ui.Gold);
        if (policy == CivicPolicy.RefugeeReception)
            Line($"Grant per adult   ·   {2 * Sim.Rules.DailyWage:0.##} gold at arrival", Ui.Gold);
        if (!decided && Simulation.CurrentElection(nation) is { EnactedDay: 0 } term &&
            term.WinningCandidate().Priority == policy && (!pending || term.Matches(motion!)))
            Line(term.Coalition ? "Election pledge   ·   Endorsing groups gain 5 support points." :
                "Election pledge   ·   No joint endorsement.", Ui.Gold, 14);
        if ((pending || decided) && motion?.Initiative is { } purpose) Line(purpose, Ui.Gold, 14);
        var poll = decided ? motion?.Decision : pending ? Sim.PollCouncil(motion!) : Sim.PreviewCouncil(0, policy);
        var opening = pending || decided ? motion?.Opening : null;
        int yes = poll?.Yes ?? motion!.Yes, no = poll?.No ?? motion!.No;
        string heading = decided ? $"{motion!.Status}   ·   {new CampaignDate(motion.DecisionDay)}" :
            pending ? $"Vote on {new CampaignDate(motion!.DecisionDay)}" : "If proposed today";
        var totals = Ui.Row(detail, 12);
        Ui.Text(totals, heading, 17, Ui.Paper);
        Ui.Space(totals);
        Ui.Text(totals, $"{yes} for", 18, Ui.Green);
        Ui.Text(totals, $"{no} against", 18, Ui.Red);
        var bar = new ProgressBar { MaxValue = Math.Max(1, yes + no), Value = yes, ShowPercentage = false,
            CustomMinimumSize = new Vector2(0, 9), MouseFilter = Control.MouseFilterEnum.Ignore };
        bar.AddThemeStyleboxOverride("background", Ui.Style(yes + no == 0 ? Ui.Muted : Ui.Red, Ui.Red, 0, 0, 0));
        bar.AddThemeStyleboxOverride("fill", Ui.Style(Ui.Green, Ui.Green, 0, 0, 0));
        detail.AddChild(bar);
        if (opening is not null)
            Line($"Opening forecast   {opening.Yes} for, {opening.No} against      ·      Change in support   {yes - opening.Yes:+0;-0;0}", Ui.Muted, 14);
        if (poll is null)
            Line("This vote was recorded before group totals were available.", Ui.Muted);
        else
        {
            if (!decided) Line(ElectorateDescription(government.Succession), Ui.Muted, 14);
            string Signatures(ReliefPetition proposal) => string.Join("   ·   ",
                proposal.Groups.Select(g => $"{InterestName(g.Interest)}  {g.Signatures}"));
            if ((pending || decided) && motion?.Relief is { } relief)
            {
                Ui.Text(detail, $"RELIEF PLEDGED   ·   {new CampaignDate(relief.Day)}", 13, Ui.Gold);
                Line(Signatures(relief), Ui.Paper, 14);
                int recipients = Sim.ReliefRecipients(motion);
                Line(pending
                    ? $"On passage, each adult with less than {2 * relief.Grant:0.##} gold gets {relief.Grant:0.##}. " +
                      $"Today {recipients} qualify. The council checks savings again on voting day."
                    : motion.Status is MotionStatus.Enacted or MotionStatus.Lapsed
                        ? $"{recipients} adults received {recipients * relief.Grant:0.##} gold in total."
                        : "No relief was paid.", Ui.Muted, 14);
            }
            else if (pending && Sim.PreviewRelief(0, motion!.Id) is { } offer)
            {
                var petition = offer.Petition;
                Ui.Text(detail, $"JOINT PETITION   ·   {petition.Signatures} signatures", 13, Ui.Gold);
                Line(Signatures(petition), Ui.Paper, 14);
                Line($"If the bill passes, give {petition.Grant:0.##} gold to each adult with less than " +
                    $"{2 * petition.Grant:0.##} gold on voting day. The cost may change as people earn or spend.", Ui.Muted, 14);
                var terms = Ui.Row(detail, 10);
                var accept = MenuButton(terms, $"Pledge relief   +{offer.AdditionalCost:0.##} gold", () =>
                    CouncilAgenda(policy, false, Sim.AcceptRelief(0, motion.Id) ? null : "Petition unavailable"));
                accept.Disabled = nation.Amount(Resource.Gold) < rule.Cost + offer.AdditionalCost;
                Ui.Text(terms, $"With relief   {offer.Forecast.Yes} for, {offer.Forecast.No} against", 14, Ui.Paper);
                if (accept.Disabled) Line("The treasury cannot cover both the bill and relief.", Ui.Red, 14);
            }
            var table = new GridContainer { Columns = opening is null ? 3 : 4 };
            table.AddThemeConstantOverride("h_separation", 24);
            table.AddThemeConstantOverride("v_separation", 3);
            detail.AddChild(table);
            void Cell(string value, Color colour, bool first = false)
            {
                var label = Ui.Text(table, value, 14, colour);
                if (first) label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                else label.HorizontalAlignment = HorizontalAlignment.Right;
            }
            Cell("VOTING GROUP", Ui.Gold, true);
            Cell("FOR", Ui.Gold);
            Cell("AGAINST", Ui.Gold);
            if (opening is not null) Cell("CHANGE IN SUPPORT", Ui.Gold);
            var groups = poll.Groups.Select(g => g.Interest).Union(opening?.Groups.Select(g => g.Interest) ?? []);
            foreach (var interest in groups)
            {
                var group = poll.Groups.FirstOrDefault(g => g.Interest == interest);
                Cell(InterestName(interest), Ui.Paper, true);
                Cell(group.Yes.ToString(), Ui.Green);
                Cell(group.No.ToString(), Ui.Red);
                if (opening is not null)
                {
                    int change = group.Yes - opening.Groups.FirstOrDefault(g => g.Interest == interest).Yes;
                    Cell(change.ToString("+0;-0;–"), change > 0 ? Ui.Green : change < 0 ? Ui.Red : Ui.Muted);
                }
            }
            if (yes + no == 0) Line("No eligible voters. A tie cannot pass.", Ui.Red);
            if (poll.Reasons.Length > 0 || opening is { Reasons.Length: > 0 })
            {
                Ui.Text(detail, "WHAT SWAYS THE VOTE", 13, Ui.Gold);
                foreach (var reason in poll.Reasons.Select(e => e.Reason).Union(opening?.Reasons.Select(e => e.Reason) ?? []))
                {
                    var effect = poll.Reasons.FirstOrDefault(e => e.Reason == reason);
                    var before = opening?.Reasons.FirstOrDefault(e => e.Reason == reason);
                    string shift = before is { } old && old != effect ? $"   (was {old.For} for, {old.Against} against)" : "";
                    Line($"{ReasonName(reason)}   ·   {effect.For} for, {effect.Against} against{shift}", Ui.Paper, 14);
                }
                Line("Each count shows votes that would flip without that factor. A voter can appear more than once.", Ui.Muted, 14);
            }
        }
        var actions = Ui.Row(body, 9);
        MenuButton(actions, "Return to campaign", CloseOverlay);
        Ui.Space(actions);
        if (!pending && !active && motion is not null)
            MenuButton(actions, history ? "New proposal" : "Last decision", () => CouncilAgenda(policy, !history));
        if (pending || decided)
            Ui.Text(actions, message ?? (active ? $"In force until {new CampaignDate(motion!.EndDay)}" :
                pending ? $"{Sim.CouncilCost(motion!):0.##} gold if enacted" : "Recorded decision"), 15, Ui.Gold);
        else
        {
            Ui.Text(actions, message ?? (nation.Amount(Resource.Gold) < rule.Cost ? "Funding shortfall" :
                "Majority required in two days"), 14, message is null ? Ui.Muted : Ui.Red);
            MenuButton(actions, $"Propose for {rule.Cost:0} gold", () =>
            {
                var (_, problem) = Sim.ProposePolicy(0, policy);
                CouncilAgenda(policy, false, problem ?? "Submitted for a vote");
            }, true).Disabled = restriction != null;
        }
    }

    private static string InterestName(PoliticalInterest interest) => interest switch
    {
        PoliticalInterest.Industry => "Industrial workers",
        PoliticalInterest.Property => "Property holders",
        PoliticalInterest.Officers => "Armed forces",
        PoliticalInterest.Regional => "Regional residents",
        _ => interest.ToString()
    };

    private static string ElectorateDescription(SuccessionMode process) => process switch
    {
        SuccessionMode.Appointment or SuccessionMode.Hereditary => "The serving leader decides.",
        SuccessionMode.Parliament => "Each household sends its happiest adult representative.",
        SuccessionMode.Patricians or SuccessionMode.GuildBallot => "Commerce and property groups vote, plus adults with over 10 in savings.",
        SuccessionMode.Officers => "Serving troops and the national leader vote.",
        SuccessionMode.Synod => "Clergy and adults aged 47 or older vote.",
        SuccessionMode.ShopkeeperBallot => "Retail and textile workers vote. All adults vote until the guild forms.",
        SuccessionMode.CrewBallot => "Port, shipyard and military crews vote. All adults vote until a crew forms.",
        _ => "Every living adult has one vote."
    };

    private static string ReasonName(VoteReason reason) => reason switch
    {
        VoteReason.Occupation => "Group interests", VoteReason.Shortages => "Missed meals",
        VoteReason.Prices => "High food prices", VoteReason.Housing => "Housing pressure",
        VoteReason.LocalVoice => "Regional grievances", VoteReason.Tax => "Wage tax",
        VoteReason.Pay => "Unpaid wages", VoteReason.Service => "Short field rations",
        VoteReason.Pollution => "Pollution near home", VoteReason.Treasury => "Insufficient funding",
        VoteReason.Preference => "Personal preference", VoteReason.Relief => "Relief pledge",
        VoteReason.Coalition => "Election coalition", _ => reason.ToString()
    };
}
