namespace Sovereign.Core;

public sealed record ClosingAccount(string Name, VictoryProgress Progress, NationStanding Standing, HistoricalEvent[] Events);

public sealed partial class Simulation
{
    private void CaptureClosingAccounts(VictoryProgress[] progress)
    {
        var outcome = State.VictoryOutcome!;
        State.ClosingAccounts = progress.Select(progressAtReview =>
        {
            int nation = progressAtReview.Nation;
            // ReviewVictory has already committed today's qualifying day.
            var final = progressAtReview with { SustainedDays = State.VictoryStreak.GetValueOrDefault(nation) };
            var highlights = KnownHistory(nation).Where(entry => entry.Tick <= outcome.Tick &&
                    ClosingRelevance(outcome.Mode, entry.Kind) > 0)
                .OrderByDescending(entry => entry.Tick).DistinctBy(entry => entry.Kind)
                .OrderByDescending(entry => ClosingRelevance(outcome.Mode, entry.Kind))
                .ThenByDescending(entry => entry.Tick).Take(4).OrderBy(entry => entry.Tick).ToArray();
            return new ClosingAccount(State.Nations[nation].Name, final, Standing(nation), highlights);
        }).ToArray();
    }

    private static int ClosingRelevance(VictoryMode mode, HistoricalEventKind kind) => (mode, kind) switch
    {
        (VictoryMode.Dominion, HistoricalEventKind.Occupation or HistoricalEventKind.Battle or HistoricalEventKind.Reintegration) => 3,
        (VictoryMode.Scientific, HistoricalEventKind.Technology or HistoricalEventKind.StructureCompleted or HistoricalEventKind.Monument) => 3,
        (VictoryMode.DiplomaticUnion, HistoricalEventKind.Diplomacy or HistoricalEventKind.Organisation) => 3,
        (VictoryMode.Prosperity, HistoricalEventKind.SettlementTier or HistoricalEventKind.MarketPrices or HistoricalEventKind.FoodSupply) => 3,
        (_, HistoricalEventKind.Independence or HistoricalEventKind.PopulationFailure or HistoricalEventKind.Exile or
            HistoricalEventKind.Occupation or HistoricalEventKind.SettlementAbandoned or HistoricalEventKind.Reintegration) => 2,
        (_, HistoricalEventKind.SettlementFounded or HistoricalEventKind.SettlementTier or HistoricalEventKind.Battle or
            HistoricalEventKind.Diplomacy or HistoricalEventKind.Office or HistoricalEventKind.Technology or HistoricalEventKind.Relief or
            HistoricalEventKind.Monument or HistoricalEventKind.Organisation or HistoricalEventKind.Unrest or HistoricalEventKind.Weather) => 1,
        _ => 0
    };

    public ClosingAccount? ClosingAccountFor(int viewer, int nation) =>
        State.VictoryOutcome is null || viewer >= 0 && viewer != nation ? null :
        State.ClosingAccounts?.FirstOrDefault(account => account.Progress.Nation == nation);

    // Shares and closing totals are private to a nation even after the
    // campaign continues. The JSON statistics export uses the same view.
    public VictoryOutcome? ResultFor(int viewer)
    {
        var result = State.VictoryOutcome;
        if (result is null || viewer < 0 || result.Winners.Length == 0) return result;
        var known = result.Winners.Where(id => id == viewer || KnowsNation(viewer, id)).ToArray();
        string reason = result.Winners.Contains(viewer)
            ? ClosingAccountFor(viewer, viewer)?.Progress.Status ?? (result.Winners[0] == viewer ? result.Reason : "Shared victory.")
            : "Another nation met the victory conditions. Rival accounts remain private.";
        return result with { Winners = known, Reason = reason };
    }
}
