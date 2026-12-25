using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowIntelligence(int target, string? message = null)
    {
        var body = CampaignPanel($"Intelligence · {Sim.State.Nations[target].Name}", 407, 245);
        if (message is not null) NationText.Paragraph(body, message, 14, Ui.Gold);
        NationText.Paragraph(body, "Agents travel on the map and leave their normal job. Reports cover the surveyed district and arrive after the agent returns.");
        if (Sim.State.Nations[0].CounterWatchUntil > Sim.Day)
            Ui.Text(body, $"Counterintelligence funded until {new CampaignDate(Sim.State.Nations[0].CounterWatchUntil)}", 14, Ui.Gold);
        else
            MenuButton(body, $"Fund local counterintelligence · {Simulation.CounterWatchCost} gold · {Simulation.ReportLifetime} days",
                () => ShowIntelligence(target, Sim.FundCounterWatch(0) ?? "Staffed watchtowers and civic offices now check for agents nearby."));
        if (Sim.CurrentMilitaryReport(0, target) is IntelligenceReport assessment)
            NationText.Paragraph(body, $"{assessment.Area} · {assessment.Lower:0}–{assessment.Upper:0} troops " +
                $"· {assessment.Confidence:P0} current confidence from returning agents", 14, Ui.Gold);
        var options = Ui.Row(body, 8);
        var subject = new OptionButton();
        foreach (ReportSubject kind in Enum.GetValues<ReportSubject>()) subject.AddItem(kind.ToString(), (int)kind);
        options.AddChild(subject);
        var workers = new OptionButton();
        var eligible = Sim.State.Citizens.Values.Where(person => Sim.CanOrder(person, 0) && person.Cargo <= .001f)
            .OrderByDescending(person => Workers.Contains(person.Id)).ThenBy(person => person.Id).ToArray();
        foreach (var person in eligible) workers.AddItem(person.PersonalName, person.Id);
        options.AddChild(workers);
        var send = MenuButton(options, $"Send agent · {Simulation.IntelligenceCost:0} gold", () =>
        {
            string? error = Sim.SendIntelligenceMission(0, target, workers.GetSelectedId(), (ReportSubject)subject.GetSelectedId());
            ShowIntelligence(target, error ?? "The agent has departed.");
        }, true);
        send.Disabled = eligible.Length == 0 || Sim.MayFight(0, target);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var reports = Ui.Column(scroll, 7);
        foreach (var mission in Sim.State.Missions.Values.Reverse().Where(mission => mission.Nation == 0 && mission.Target == target).Take(30))
        {
            var row = Ui.Row(reports, 8);
            var column = Ui.Column(row, 3);
            column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            Ui.Text(column, $"{mission.Subject} · {mission.Stage}", 16, Ui.Gold);
            if (mission.Stage == MissionStage.Delivered && mission.Report is IntelligenceReport record)
            {
                bool stale = Sim.Day - record.ObservedDay > Simulation.ReportLifetime;
                NationText.Paragraph(column, $"{record.Area} · {record.Lower:0.#}–{record.Upper:0.#} estimated · {record.Confidence:P0} confidence " +
                    $"on {new CampaignDate(record.ObservedDay)}{(stale ? " · Stale" : "")}", 14);
            }
            if (mission.Stage is MissionStage.Travelling or MissionStage.Observing)
                MenuButton(row, "Recall", () => ShowIntelligence(target, Sim.RecallIntelligenceMission(0, mission.Id) ? "Recalled." : "Mission unavailable."));
        }
        MenuButton(body, "Back to embassy", () => ShowEmbassy(target));
    }
}
