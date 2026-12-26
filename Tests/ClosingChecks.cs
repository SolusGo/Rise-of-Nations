namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyClosingAccounts(Balance rules)
    {
        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException(why);
        }
        var game = New(rules, 42, world: WorldSettings.Standard with
            { Reconnaissance = true, Victory = VictoryMode.Endurance, EnduranceDay = 30 });
        game.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * 29);
        var winner = game.State.Nations[1];
        for (int i = 0; i < 10; i++) game.AddCitizen(1, winner.Capital, 23);
        game.Record(HistoricalEventKind.Technology, 1, 1, "Secret discovery", winner.Capital, "Classified record");
        game.Record(HistoricalEventKind.Diplomacy, 2, 2, "Aid", game.State.Nations[0].Capital, "Shared record", witnesses: [0, 2]);
        game.ReviewVictory();
        var local = game.ClosingAccountFor(0, 0)!;
        var foreign = game.ClosingAccountFor(-1, 1)!;
        Check(game.State.VictoryOutcome is { Winners: [1] } && game.ClosingAccountFor(0, 1) == null &&
            game.ResultFor(0) is { Winners.Length: 0 } && game.ResultFor(0)!.Reason != game.State.VictoryOutcome.Reason &&
            game.ResultFor(-1)!.Winners.SequenceEqual([1]), "Private winner totals, hidden nation and unrestricted outcome");
        Check(local.Events.All(e => e.Name != "Secret discovery") && local.Events.Any(e => e.Cause == "Shared record") &&
            foreign.Events.Any(e => e.Name == "Secret discovery"), "Each closing report contains witnessed history");
        string snapshot = game.Save();
        var resumed = Load(rules, snapshot);
        Check(resumed.Save() == snapshot, "Closing accounts round trip exactly");
        resumed.State.Tick++;
        resumed.State.History.Clear();
        resumed.State.Nations[0].Name = "New name";
        resumed.AddCitizen(0, game.State.Nations[0].Capital, 22);
        resumed.ReviewVictory();
        Check(resumed.ClosingAccountFor(0, 0) is { } saved && saved.Name == local.Name &&
            saved.Progress == local.Progress && saved.Standing == local.Standing && saved.Events.Length == local.Events.Length &&
            saved.Progress.Score != resumed.CampaignProgress(0).Score, "Continuing preserves totals and events at the winning tick");
        resumed.State.ClosingAccounts = null;
        var old = Load(rules, resumed.Save());
        Check(old.ClosingAccountFor(1, 1) == null && old.ResultFor(1)!.Reason == old.State.VictoryOutcome!.Reason,
            "Legacy results do not manufacture closing totals");
        Console.WriteLine("Closing totals, witness filtering, continuing after victory, exports and legacy endings passed.");
    }
}
