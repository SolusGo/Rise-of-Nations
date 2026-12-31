using System.Text.Json;

namespace Sovereign.Core;

// The release game has no implementation of these partial methods. Only the
// test runner can opt into observing the public decision and its receipt.
public sealed partial class Simulation
{
    internal static HashSet<int>? TraceGovernments;
    private static readonly HashSet<(int,string)> TracedCommands = [];
    private (int Government,double Cash,int Trust,int Legitimacy,Dictionary<string,int> Accounts)? _traceStart;

    partial void TraceSeatStart(Nation nation,SeatOption option)
    {
        if(TraceGovernments?.Contains(nation.Seat.Number)!=true) return;
        if(option.Problem!=null || nation.Seat.Acted>=Day || nation.Treasury<option.Gold)
            throw new InvalidDataException("Cannot trace an unavailable decision.");
        _traceStart=(nation.Seat.Number,nation.Treasury,nation.Seat.Trust,nation.Seat.Legitimacy,new(nation.Seat.Accounts));
    }

    partial void TraceSeatFinish(Nation nation,SeatOption option)
    {
        if(_traceStart is not {} initial)return;
        _traceStart=null;
        int number=initial.Government;
        var s=nation.Seat;
        if(s.Log.LastOrDefault(e=>e.Decision!=null)?.Decision is not {} receipt || receipt.Government!=number ||
            !receipt.IsValid() || s.Acted!=Day || receipt.Fee!=option.Gold || nation.Treasury<0 ||
            s.Trust-initial.Trust!=receipt.Trust || s.Legitimacy-initial.Legitimacy!=receipt.Legitimacy ||
            Math.Abs(nation.Treasury-initial.Cash-receipt.NetGold)>.0001)
            throw new InvalidDataException($"Unsettled decision {number}/{option.Id}.");
        if(!TracedCommands.Add((number,option.Id)))return;
        var keys=s.Accounts.Keys.Union(initial.Accounts.Keys).Where(k=>s.Read(k)!=initial.Accounts.GetValueOrDefault(k)).Order().ToArray();
        var restored=JsonSerializer.Deserialize<SeatState>(JsonSerializer.SerializeToUtf8Bytes(s,Balance.Json),Balance.Json)!;
        if(s.Number!=restored.Number || s.Acted!=restored.Acted || s.Trust!=restored.Trust || s.Legitimacy!=restored.Legitimacy ||
            !s.Accounts.SequenceEqual(restored.Accounts) ||
            !s.Log.SequenceEqual(restored.Log))throw new InvalidDataException($"Lost ledger {number}/{option.Id}.");
        Console.WriteLine("EVIDENCE "+JsonSerializer.Serialize(new {Number=number,Day,option.Id,option.Name,option.Detail,
            Fee=option.Gold,receipt.NetGold,receipt.Trust,receipt.Legitimacy,Keys=string.Join(" ",keys),
            Changes=string.Join(", ",keys.Select(k=>$"{k} {initial.Accounts.GetValueOrDefault(k)} to {s.Read(k)}"))}));
    }
}
