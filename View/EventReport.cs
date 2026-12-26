using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private Settlement? VisibleHistoricalTown(int id)
    {
        if (!Sim.State.Settlements.TryGetValue(id, out var town)) return null;
        int viewer = Sim.ObservationNation;
        return viewer < 0 || town.Nation == viewer || Sim.VisibilityAt(viewer, town.Center) == Sight.Visible ? town : null;
    }

    private static string? ReportAdvice(HistoricalEvent entry) => entry.Kind switch
    {
        HistoricalEventKind.Diplomacy => "Compare the two nations’ earlier demands and replies. Check the Embassy for current agreements, expiry dates and peace terms.",
        HistoricalEventKind.FoodSupply when entry.Value >= .99f => "Compare the recovery with earlier shortages. Check reserves before expanding the army or exporting grain.",
        HistoricalEventKind.FoodSupply or HistoricalEventKind.PopulationFailure =>
            "Check farm staffing and food reserves. With local stores, inspect access to a stocked depot and assign supply carriers to distant companies.",
        HistoricalEventKind.Unrest or HistoricalEventKind.Occupation or HistoricalEventKind.Independence or HistoricalEventKind.Reintegration =>
            "Read the settlement’s earlier petitions and decisions. Compare the borders before and after this date in the atlas.",
        HistoricalEventKind.Relief => "Check whether meals recovered after delivery and whether the town still needs a regular supply route.",
        HistoricalEventKind.Fiscal or HistoricalEventKind.MarketPrices => "Compare grain and cloth prices with wages and recent issues of currency. A missing sale gives no price for that day.",
        HistoricalEventKind.IndustrialAir => "Inspect nearby homes and factory output. The Clean Air policy reduces new pollution while existing pollution dissipates.",
        HistoricalEventKind.Organisation => "Check membership, voting results and active measures before proposing another motion.",
        HistoricalEventKind.Weather => "Check the forecast, inspect exposed farms and roads, and move supplies while routes remain open.",
        _ => null
    };

    private void ShowEventReport(HistoricalEvent entry, Action back, string backLabel = "Back to chronicle")
    {
        int viewer = Sim.ObservationNation;
        if (viewer >= 0 && entry.Nation != viewer && entry.Witnesses?.Contains(viewer) != true) return;
        var body = CampaignPanel(EventLabel(entry.Kind), 420, 298);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var details = Ui.Column(scroll, 8);
        details.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        string subject = entry.Name;
        if (entry.Kind == HistoricalEventKind.Diplomacy && entry.Related >= 0 && entry.Related < Sim.State.Nations.Count &&
            (viewer < 0 || entry.Related == viewer || Sim.KnowsNation(viewer, entry.Related)))
            subject += $"   ·   {Sim.State.Nations[entry.Related].Name}";
        NationText.Paragraph(details, $"{new CampaignDate(entry.Day)}   ·   {subject}", 18, Ui.Gold);
        NationText.Paragraph(details, entry.Cause, 16, Ui.Paper);
        if (ReportAdvice(entry) is string advice)
            NationText.Paragraph(details, Spectating && entry.Kind == HistoricalEventKind.Diplomacy
                ? "Read the earlier demands and replies below. Use the atlas to compare the frontier before and after this date."
                : advice, 14, Ui.Muted);
        var actions = new HFlowContainer();
        details.AddChild(actions);
        MenuButton(actions, "Locate", () => { CloseOverlay(); Camera.Focus(entry.Position); });
        MenuButton(actions, "Atlas near this date", () => ShowAtlas(entry.Day));
        if (entry.Kind == HistoricalEventKind.Diplomacy && !Spectating && (entry.Nation == 0 || entry.Related == 0))
        {
            int other = entry.Nation == 0 ? entry.Related : entry.Nation;
            if (other > 0 && other < Sim.State.Nations.Count && Sim.KnowsNation(0, other))
                MenuButton(actions, "Embassy", () => ShowEmbassy(other), true);
        }
        if (entry.Kind is HistoricalEventKind.Independence or HistoricalEventKind.Unrest or HistoricalEventKind.Reintegration
            or HistoricalEventKind.Relief or HistoricalEventKind.Occupation &&
            VisibleHistoricalTown(entry.Kind == HistoricalEventKind.Reintegration ? entry.Related : entry.Subject) is { } town)
            MenuButton(actions, "Settlement", () => ShowTownDetails(town));
        if (!Spectating && entry.Nation == 0)
        {
            if (entry.Kind is HistoricalEventKind.FoodSupply or HistoricalEventKind.PopulationFailure or HistoricalEventKind.Relief)
            {
                MenuButton(actions, "Overview", ShowOverview);
                if (Sim.HasLocalInventories)
                {
                    MenuButton(actions, "Companies", ShowCompanies);
                    MenuButton(actions, "Freight", ShowFreight);
                }
            }
            if (entry.Kind == HistoricalEventKind.IndustrialAir)
            {
                MenuButton(actions, "Industry", ShowIndustry);
                MenuButton(actions, "Council", () => ShowCouncil());
            }
        }
        if (entry.Kind is HistoricalEventKind.MarketPrices or HistoricalEventKind.Fiscal && Sim.HasMonetaryEconomy)
            MenuButton(actions, "Economy", () => ShowEconomy());
        if (entry.Kind == HistoricalEventKind.Weather) MenuButton(actions, "Forecast", () => ShowWeather());
        if (entry.Kind == HistoricalEventKind.Organisation) MenuButton(actions, "Organisations", () => ShowOrganisations());

        var links = Sim.RelatedHistory(viewer, entry);
        Ui.Text(details, "Related reports   ·   within 45 days", 15, Ui.Gold);
        if (links.Count == 0) NationText.Paragraph(details, "No other reports are known for this period.", 14, Ui.Muted);
        foreach (var report in links)
        {
            var row = Ui.Row(details, 10);
            var text = Ui.Column(row, 2);
            text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            NationText.Paragraph(text, $"{new CampaignDate(report.Day)}   ·   {EventLabel(report.Kind)}   ·   {report.Name}", 14, Ui.Gold);
            NationText.Paragraph(text, report.Cause, 14, Ui.Paper);
            MenuButton(row, "Read", () => ShowEventReport(report, back, backLabel));
        }
        MenuButton(body, backLabel, back, true);
    }
}
