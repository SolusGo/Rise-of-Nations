namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyWarAccounts(Balance rules)
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }

        int ticks = (int)(rules.TickRate * rules.SecondsPerDay);
        foreach (bool local in new[] { false, true })
        foreach (bool currency in new[] { false, true })
        {
            var game = New(rules, 42, world: new WorldSettings(Nations: 4, Diplomacy: true, LocalStores: local,
                MonetaryEconomy: currency));
            foreach (var country in game.State.Nations) country.Computer = false;
            var home = game.State.Nations[0];
            var force = game.State.Citizens.Values.First(c => c.Nation == 0);
            force.Unit = UnitKind.Infantry;
            force.Rations = rules.Meal * 4;
            force.Activity = Activity.Guarding;
            force.Order = Order.Hold;
            float due = rules.Units[UnitKind.Infantry].Upkeep * game.Policy(0).Factor(NationEffect.Upkeep);
            home.Money.LastMarketIncome = 12;
            home.Money.MarketIncomeToday = 4;
            if (currency)
            {
                home.Money.LastTrade = new TradeReceipts { Exports = 3 };
                home.Money.Receipts = new TradeReceipts { Exports = 1 };
            }
            float lost = currency ? 10 : 8;
            var alliance = game.ProposeTreaty(1, 3, TreatyKind.DefensiveAlliance).Offer!;
            Check(game.AnswerTreaty(3, alliance.Id, true) is null && game.DeclareWar(0, 1, "Defensive call") is null &&
                game.DeclareWar(0, 2, "Second front") is null, "Could not open two simultaneous conflicts.");
            var first = game.State.Wars.Values.First();
            var second = game.State.Wars.Values.Last();
            Check(first.Defenders.Contains(3) && first.Accounts!.ContainsKey(3) && second.Accounts!.Count == 2,
                "War accounts must cover actual participants, including a called ally.");
            game.State.Tick = ticks - 1;
            var copy = Load(rules, game.Save());
            var legacy = Load(rules, game.Save());
            foreach (var old in legacy.State.Wars.Values) old.Accounts = null;
            var oldSave = legacy.Save();
            legacy = Load(rules, oldSave);
            Check(legacy.Save() == oldSave, "Opening an older war changed the archived state.");
            float before = home.Amount(Resource.Gold);
            game.Advance();
            copy.Advance();
            legacy.Advance();
            Check(game.Save() == copy.Save(), "Wartime payments changed after a daily reload.");
            Check(Math.Abs(before - due - home.Amount(Resource.Gold)) < .001 && (!currency || home.Money.LastUpkeep == due),
                "The account changed the normal military debit.");
            var one = first.Accounts![0];
            var two = second.Accounts![0];
            Check(one.Days == 1 && one.LastDay == game.Day && Math.Abs(one.ServicePaid * 2 - due) < .0001 &&
                one.ServiceMissed == 0 && one.ReceiptShortfall * 2 == lost && one.DailyPressure > 0 &&
                first.AttackerExhaustion > first.DefenderExhaustion && first.AttackerExhaustion == second.AttackerExhaustion &&
                two.ServicePaid == one.ServicePaid && two.ReceiptShortfall == one.ReceiptShortfall,
                "One paid soldier and one shortfall must be divided between both wars.");
            var oldWar = legacy.State.Wars.Values.First();
            Check(oldWar.Accounts![0].Days == 1 && oldWar.Accounts[0].ReceiptShortfall == 0 &&
                oldWar.AttackerExhaustion < first.AttackerExhaustion && oldWar.AttackerExhaustion > .8f,
                "Older wars need an observed baseline without invented historic losses.");
            var peace = game.ProposeTreaty(0, 1, TreatyKind.WhitePeace).Offer!;
            Check(game.AnswerTreaty(1, peace.Id, true) is null, "Failed to close one front.");
            home.Stock[(int)Resource.Gold] = 0;
            home.TreasuryRemainder = 0;
            home.Money.MarketIncomeToday = 20;
            game.State.Tick = 2 * ticks - 1;
            copy = Load(rules, game.Save());
            game.Advance();
            copy.Advance();
            Check(game.Save() == copy.Save() && one.Days == 1 && two.Days == 2 && two.ServicePaid == one.ServicePaid &&
                Math.Abs(two.ServiceMissed - due) < .0001 && two.ReceiptShortfall == one.ReceiptShortfall &&
                two.DailyPressure > one.DailyPressure && force.UnpaidServiceDays == 1,
                "A closed front, restored receipts, or an unpaid soldier were counted incorrectly.");
        }
        Console.WriteLine("Wartime costs verified paid and missed service, falling and restored receipts, allies, two fronts, peace and legacy reload.");
    }
}
