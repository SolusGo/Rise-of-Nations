namespace Sovereign.Core;

// Legacy courts have none of the new counters. Empty commitments remain empty
// until the player accepts a petition. Liveness is resolved at review time.
internal static class SeatRoyalRules
{
    internal static void Validate(SeatState s)
    {
        int V(string k)=>s.Read(k);
        bool invalid=s.Number switch
        {
            2=>SeatElectiveRules.Invalid(s),
            3=>SeatDuchyRules.Invalid(s),
            4=>V("silk")<0 || V("iron")<0 || V("silk")+V("iron")>6 || V("contract") is <0 or >2,
            5=>V("powers") is <0 or >3 || V("rights") is <0 or >3 || V("bill") is <0 or >2,
            6=>V("edict") is <0 or >2 || V("opposition")<0,
            7=>V("river")<0 || V("hill")<0 || V("common")<0 || V("loan") is <0 or >2,
            8=>V("ward")<0 || V("lessons")<0 || V("regent")<0 || V("majority")<0,
            9=>V("annals")<0 || V("generations")<0 ||
                (V("workRuler")!=0||V("workTerm")!=0||V("workDay")!=0||V("workKind")!=0)&&
                (V("workRuler")<=0||V("workTerm")<=0||V("workDay")<=0||
                 (HistoricalEventKind)V("workKind") is not (HistoricalEventKind.StructureCompleted or
                 HistoricalEventKind.Technology or HistoricalEventKind.Monument or HistoricalEventKind.SettlementFounded)),
            10=>V("charters") is <0 or >3 || V("receipts")<0,
            11=>V("standard") is <0 or >1 || V("honours")<0,
            12=>V("charts")<0 || V("losses")<0,
            13=>V("obligations")<0 || V("blessings")<0,
            14=>V("claims")<0 || V("alliances")<0,
            15=>V("turn")<0 || V("extensions")<0,
            16=>V("patrons")<0 || V("rivalry")<0,
            17=>V("academies") is <0 or >4 || V("reaction")<0,
            18=>V("levies")<0 || V("arrears")<0,
            19=>V("homes") is <0 or >3 || s.Read("lost",3)+V("homes")!=3,
            20=>V("marches") is <0 or >4,
            21=>V("vow") is <0 or >2 || V("breach") is <0 or >1,
            22=>V("fiefs") is <0 or >6 || V("unassigned")<0 || V("unassigned")>V("fiefs"),
            23=>V("tuition")<0 || V("passes")<0 || V("chairs")<0,
            24=>V("crowd") is <0 or >8 || V("strain")<0,
            25=>V("writ") is <0 or >3 || V("titles")<0 || V("burden")<0 ||
                V("pendingTitle")>0&&(V("titles")==0||V("title"+V("pendingTitle"))!=1||V("petitionDay")<=0),
            _=>false
        };
        if(invalid)throw new InvalidDataException($"Invalid royal register for {s.Number:000}.");
    }
}

public sealed partial class Simulation
{
    private int RoyalStage(Nation n)=>HasAges?ScienceGrade(n):2;
    private int RoyalAlly(Nation n)=>HasDiplomacy?
        State.Nations.Where(p=>ValidParties(n.Id,p.Id)&&p.AbsorbedBy==null&&KnowsNation(n.Id,p.Id)&&KnowsNation(p.Id,n.Id)&&
            !MayFight(n.Id,p.Id)&&!TradeRestricted(n.Id,p.Id)&&ActiveAgreements(n.Id,p.Id).Any())
            .Select(p=>p.Id).DefaultIfEmpty(-1).First():-1;

    // Only the recorded participant is eligible. A commander's proximity or a
    // faction-wide victory elsewhere does not establish personal service.
    private Engagement? RoyalVictory(Nation n,Citizen? ruler)
    {
        var seat=n.Seat;
        if(ruler==null||seat.Read("standard")==0||seat.Read("champion")!=ruler.Id)return null;
        if(seat.Read("dispatch")>seat.Read("lastVictory")&&
            State.Battles.GetValueOrDefault(seat.Read("dispatch")) is {} dispatch&&
            RoyalVerdict(n,dispatch).EndsWith("victory",StringComparison.OrdinalIgnoreCase))return dispatch;
        var log=State.History;
        for(int i=log.Count-1;i>=0&&i>=log.Count-256;i--)
        {
            var e=log[i];
            if(e.Kind!=HistoricalEventKind.MilitaryService||e.Subject!=ruler.Id||e.Nation!=n.Id||
               e.Related<=n.Seat.Read("lastVictory")||e.Related<n.Seat.Read("campaignFrom",State.NextBattleId)||
               !State.Battles.TryGetValue(e.Related,out var battle))continue;
            // Older field records used just the unit caption. Other military
            // events may carry a company or captor number equal to a battle ID.
            if(e.Day<battle.StartedDay||e.Day>battle.EndedDay||
                !e.Cause.EndsWith(" · "+battle.Name,StringComparison.Ordinal)&&
                !Rules.Units.Keys.Any(unit=>e.Cause==UnitName(unit)))continue;
            var side=battle.First.Nation==n.Id?battle.First:battle.Second;
            if(side.Nation==n.Id&&BattleVerdict(battle,side).EndsWith("victory",StringComparison.OrdinalIgnoreCase))
                return battle;
        }
        return null;
    }
    private static void RoyalMood(Citizen? citizen,int amount)
    {
        if(citizen!=null)citizen.Happiness=Math.Clamp(citizen.Happiness+amount,0,100);
    }
    private void RoyalHonour(Nation n,Citizen? subject,string cause)
    {
        if(subject!=null)
            Record(HistoricalEventKind.Honour,n.Id,subject.Id,subject.PersonalName,subject.Position,cause);
        n.Ministry.Note(Day,cause);
    }
}
