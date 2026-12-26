namespace Sovereign.Core;

// One entry per participant. Gold is recorded here after payroll and
// settlement, never taken a second time. Receipts below the opening level
// are an indicator of strain, not an attribution of every loss to combat.
public sealed class WarAccount
{
    public float OpeningReceipts { get; init; }
    public int LastDay { get; set; }
    public int Days { get; set; }
    public double ServicePaid { get; set; }
    public double ServiceMissed { get; set; }
    public double ReceiptShortfall { get; set; }
    public float DailyPressure { get; set; }
}

public sealed partial class Simulation
{
    private float CommercialReceipts(int nation)
    {
        var money = State.Nations[nation].Money;
        return money.LastMarketIncome + (HasMonetaryEconomy ? money.LastTrade?.Exports ?? 0 : 0);
    }

    // Share a baseline across active fronts. Separate peace leaves a
    // historical account on the old front even while other parties fight.
    // This also avoids charging one lost shipment to two separate wars.
    private WarAccount OpenWarAccount(int nation)
    {
        foreach (var other in State.Wars.Values)
            if (other.Ended is null && (other.Attackers.Contains(nation) || other.Defenders.Contains(nation)) &&
                other.Accounts?.GetValueOrDefault(nation) is { } entry)
                return new WarAccount { OpeningReceipts = entry.OpeningReceipts };
        return new WarAccount { OpeningReceipts = CommercialReceipts(nation) };
    }

    private Dictionary<int, List<War>>? WartimeCommitments()
    {
        Dictionary<int, List<War>>? result = null;
        if (!HasDiplomacy) return null;
        foreach (var war in State.Wars.Values)
        {
            if (war.Ended is not null) continue;
            result ??= [];
            foreach (int id in war.Attackers.Concat(war.Defenders))
            {
                if (!result.TryGetValue(id, out var fronts)) result[id] = fronts = [];
                fronts.Add(war);
            }
        }
        return result;
    }

    private void CloseWarAccounts(Nation nation, List<War> fronts, float servicePaid)
    {
        int id = nation.Id;
        float missed = nation.MissedPay?.Where(line => line.Upkeep).Sum(line => line.Amount) ?? 0;
        float receipts = CommercialReceipts(id);
        float funds = Math.Max(1, Math.Max(nation.Amount(Resource.Gold) + servicePaid, Rules.Conflict.GoldReserve));
        float service = servicePaid / funds;
        float arrears = missed / Math.Max(1, missed + servicePaid);
        foreach (var war in fronts)
        {
            // Old wars begin accounting at the first recorded close. There
            // is no reconstruction of expenses from before the save.
            war.Accounts ??= [];
            if (!war.Accounts.TryGetValue(id, out var entry)) war.Accounts[id] = entry = OpenWarAccount(id);
            if (entry.LastDay >= Day) continue;
            entry.LastDay = Day;
            entry.Days++;
            entry.ServicePaid += (double)servicePaid / fronts.Count;
            entry.ServiceMissed += (double)missed / fronts.Count;
            float gap = Math.Max(0, entry.OpeningReceipts - receipts);
            entry.ReceiptShortfall += (double)gap / fronts.Count;
            float loss = gap / Math.Max(1, Math.Max(Rules.Conflict.GoldReserve, entry.OpeningReceipts));
            entry.DailyPressure = Math.Clamp(service * Rules.Conflict.ServicePressure +
                arrears * Rules.Conflict.ArrearsPressure + loss * Rules.Conflict.ReceiptPressure, 0, 3) / fronts.Count;
        }
    }
}
