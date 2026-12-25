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
            var recipe = rule.Recipe!;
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

    internal void ShowResearch(string? message = null)
    {
        if (!_playing) return;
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
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var catalogue = Ui.Column(scroll, 7);
        catalogue.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MenuButton(body, "Return to campaign", CloseOverlay, true);

        void Refresh()
        {
            if (programme.Queue.FirstOrDefault() is string active)
            {
                var def = Sim.Rules.Technologies[active];
                float spent = programme.Progress.GetValueOrDefault(active);
                string blockage = Sim.ResearchProblem(0, active);
                float speed = Sim.ResearchRate(0, active);
                current.Text = $"{def.Name} · {spent / def.Work:P0} · " +
                    (speed > 0 ? $"{Math.Ceiling((def.Work - spent) / speed):0} simulation seconds at current staffing" : blockage);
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

    internal void ShowCouncil(string? message = null)
    {
        if (!_playing) return;
        var body = CampaignPanel("National council", 456, 267);
        var nation = Sim.State.Nations[0];
        Ui.Text(body, $"{Sim.Policy(0).Government.Name} · Treasury {nation.Amount(Resource.Gold):0.#} gold", 16, Ui.Gold);
        var note = Ui.Text(body, message ?? "", 14, Ui.Muted);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var policies = Ui.Column(scroll, 8);
        policies.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (var (kind, rule) in Sim.Rules.CivicPolicies.OrderBy(pair => pair.Key))
        {
            var row = Ui.Row(policies, 10);
            var text = Ui.Column(row, 4);
            text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var motion = Sim.State.Motions.Values.LastOrDefault(m => m.Nation == 0 && m.Policy == kind);
            Ui.Text(text, rule.Name, 19, Ui.Gold, true);
            Ui.Text(text, rule.Description, 14).AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (motion is { Status: MotionStatus.Pending })
            {
                var (yes, no) = Sim.CouncilForecast(motion);
                Ui.Text(text, $"Expected vote {yes} to {no} · Decision {new CampaignDate(motion.DecisionDay)} · {rule.Cost:0} gold if enacted", 13, Ui.Muted);
            }
            else if (motion is { Status: MotionStatus.Enacted })
                Ui.Text(text, $"In force until {new CampaignDate(motion.EndDay)} · Vote {motion.Yes} to {motion.No}", 13, Ui.Green);
            else
            {
                Ui.Text(text, $"{rule.Duration} days · {rule.Cost:0} gold if enacted", 13, Ui.Muted);
                MenuButton(row, "Propose", () =>
                {
                    var (_, problem) = Sim.ProposePolicy(0, kind);
                    if (problem is not null) note.Text = problem;
                    else ShowCouncil("Motion submitted to your government's decision process.");
                });
            }
        }
        MenuButton(body, "Return to campaign", CloseOverlay, true);
    }
}
