using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowIndustry()
    {
        if (!_playing || Spectating) return;
        var body = CampaignPanel("Industry", 417, 236);
        var nation = Sim.State.Nations[0];
        foreach (var material in Enum.GetValues<Resource>().Where(r => r > Resource.Gold))
            Ui.Text(body, $"{material} · {nation.Amount(material):0.#} in stock · +{nation.Production[(int)material]:0.#} / −{nation.Consumption[(int)material]:0.#} last day", 15);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var facilities = Ui.Column(scroll, 8);
        facilities.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (var site in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && Sim.Rules.Buildings[b.Kind].Recipe is not null))
        {
            var row = Ui.Row(facilities, 8);
            string status = Sim.FactoryStatus(site, findSource: true);
            Ui.Text(row, $"{Sim.Rules.Buildings[site.Kind].Name} #{site.Id} · {(status.Length == 0 ? "Operating" : status)}", 14)
                .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            MenuButton(row, "Locate", () => { CloseOverlay(); FocusSite(site.Id); });
        }
        var buttons = Ui.Row(body, 8);
        MenuButton(buttons, "Return to campaign", CloseOverlay, true);
        MenuButton(buttons, "Research", () => ShowResearch());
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
