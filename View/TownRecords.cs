using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowTownRecords(Settlement town, bool history = false, int page = 0)
    {
        int viewer = Sim.ObservationNation;
        if (Sim.TownJobs(viewer, town.Id) is not { } jobs) return;
        var body = CampaignPanel("Town records", 400, 280);
        var identity = Ui.Row(body, 10);
        NationFlags.Add(identity, new Vector2(42, 26), _view.Nations.Flag(town.Nation));
        NationText.Paragraph(identity, $"{town.Name}  ·  {town.Tier}  ·  {town.Residents} residents  ·  {Simulation.SpecialityName(town.Speciality)}",
            16, Ui.Paper).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var tabs = Ui.Row(body, 6);
        MenuButton(tabs, "Local jobs", () => ShowTownRecords(town), !history).Disabled = !history;
        MenuButton(tabs, "Town history", () => ShowTownRecords(town, true), history).Disabled = history;
        Ui.Space(tabs);
        MenuButton(tabs, "Back to town", () => ShowTownDetails(town));

        const int perPage = 8;
        var events = history ? Sim.TownChanges(viewer, town.Id).ToArray() : [];
        int count = history ? events.Length : jobs.Sites.Length;
        int pages = Math.Max(1, (count + perPage - 1) / perPage);
        page = Math.Clamp(page, 0, pages - 1);
        if (history)
        {
            NationText.Paragraph(body, $"Founded {new CampaignDate(town.FoundedDay)}  ·  {events.Length} recorded changes, newest first.", 14, Ui.Gold);
            var list = AdministrationRows(body);
            foreach (var entry in events.Skip(page * perPage).Take(perPage))
            {
                bool office = entry.Kind is HistoricalEventKind.Governor or HistoricalEventKind.LeftOffice;
                string subject = office ? $"  ·  {entry.Name} #{entry.Subject}" :
                    entry.Kind == HistoricalEventKind.SettlementRenamed ? $"  ·  {entry.Name}" : "";
                var row = Ui.Row(list, 8);
                var info = Ui.Column(row, 2);
                info.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                NationText.Paragraph(info, $"{new CampaignDate(entry.Day)}  ·  {EventLabel(entry.Kind)}{subject}", 15, Ui.Gold);
                string pop = entry.Kind == HistoricalEventKind.SettlementTier && entry.Value > 0 ? $"  ·  {entry.Value:0} residents" : "";
                string note = entry.Kind == HistoricalEventKind.SettlementRenamed ? $"Previously {entry.Cause}" : entry.Cause;
                NationText.Paragraph(info, note + pop, 14, Ui.Paper);
                if (office) MenuButton(row, "Biography", () => ShowBiography(entry.Subject));
            }
        }
        else
        {
            NationText.Paragraph(body, $"{jobs.Local} live and work here  ·  {jobs.Inbound} commute in  ·  {jobs.Outbound} commute out" +
                (jobs.Unsettled > 0 ? $"  ·  {jobs.Unsettled} without a home town" : ""), 15, Ui.Gold);
            int missing = jobs.Sites.Sum(s => s.Missing);
            string summary = missing > 0 ? $"{missing} assignments needed to meet staffing minimums." :
                jobs.Sites.Length == 0 ? "No workplaces or active construction." : "All staffing minimums met.";
            if (jobs.Gatherers > 0) summary += $" Gathering without a fixed workplace · {jobs.Gatherers}.";
            NationText.Paragraph(body, summary, 14, missing > 0 ? Ui.Red : Ui.Muted);
            var list = AdministrationRows(body);
            foreach (var work in jobs.Sites.Skip(page * perPage).Take(perPage))
            {
                var site = Sim.State.Buildings[work.Site];
                var row = Ui.Row(list, 8);
                var info = Ui.Column(row, 2);
                info.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                string name = Sim.Rules.Buildings[site.Kind].Name;
                string caption = $"{name} #{site.Id}  ·  {work.Assigned}/{Sim.StaffingLimit(site)} assigned";
                if (work.Missing > 0) caption += $"  ·  {work.Missing} below minimum";
                NationText.Paragraph(info, caption, 15, work.Missing > 0 ? Ui.Red : Ui.Paper);
                string detail = $"{work.Local} local  ·  {work.Inbound} commuting in";
                if (!site.Complete) detail += $"  ·  Building {site.Progress:P0}";
                if (site.BlockAutomaticCrew) detail += "  ·  Manual crew";
                NationText.Paragraph(info, detail, 13, Ui.Muted);
                if (!Spectating && town.Nation == 0)
                    MenuButton(row, "Staffing", () => ShowStaffing(site, () => ShowTownRecords(town, false, page)));
                MenuButton(row, "Locate", () => Locate(site));
            }
        }
        var footer = Ui.Row(body, 8);
        MenuButton(footer, "Previous", () => ShowTownRecords(town, history, page - 1)).Disabled = page == 0;
        Ui.Text(footer, $"{page + 1} / {pages}", 14);
        MenuButton(footer, "Next", () => ShowTownRecords(town, history, page + 1)).Disabled = page + 1 >= pages;
        Ui.Space(footer);
        MenuButton(footer, "Return to campaign", CloseOverlay, true);
    }

    private void VerifyTownRecords(bool history)
    {
        var town = Sim.State.Settlements.Values.First(t => t.Nation == 0 && !t.Capital && t.Governor != null);
        string before = Sim.Save();
        ShowTownDetails(town);
        Press(_overlay!, "Jobs and town history");
        Press(_overlay!, "Staffing");
        Press(_overlay!, "Back to local jobs");
        Press(_overlay!, "Town history");
        Press(_overlay!, "Next");
        Press(_overlay!, "Previous");
        Press(_overlay!, "Biography");
        ShowTownRecords(town, true);
        Press(_overlay!, "Back to town");
        Press(_overlay!, "Jobs and town history");
        if (history) Press(_overlay!, "Town history");
        if (Sim.Save() != before) throw new InvalidOperationException("Inspecting town records changed the campaign.");
        GD.Print($"Verified {town.Name} workplaces, staffing return, events, biography and save equality.");
    }
}
