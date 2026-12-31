namespace Sovereign.Core;

// No observer state goes into the campaign or the release assembly.
public sealed partial class Simulation
{
    internal Action<Nation,string>? OnDecisionHold;

    partial void ObserveDelegation(Nation n,SeatBoard board)
    {
        if(OnDecisionHold==null || !n.Computer || RecommendDecision(n,board,out string why)!=null)return;
        var manual=board.Choices.FirstOrDefault(a=>a.Priority<=0 && a.Problem==null);
        string detail=manual!=null?$"Manual option: {manual.Name}": "No legal manual option";
        OnDecisionHold(n,why+" "+detail);
    }
}
