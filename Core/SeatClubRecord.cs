namespace Sovereign.Core;

// Every entry fits the existing charter register. Zero means no match in older
// campaigns. A foreign flag is stored as its nation index + 1, never a name.
internal static class SeatClubRecord
{
    internal const int Size=5;
    internal enum Stage { League=1, Cup, Scrim, International, Final, Meet, Open, ClimbingFinal }
    internal static void Result(SeatState s,int day,Stage stage,int rival,int home,int away)
    {
        int index=s.Read("recordHead");
        s.Set("contestDay"+index,day);
        s.Set("contestKind"+index,(int)stage);
        s.Set("contestRival"+index,rival);
        s.Set("contestScore"+index,Math.Clamp(home,0,999)*1000+Math.Clamp(away,0,999));
        s.Set("recordHead",(index+1)%Size);
    }
    internal static void Validate(SeatState s,int day)
    {
        int V(string k)=>s.Read(k);
        void Check(bool valid){if(!valid)throw new InvalidDataException("Invalid club register "+s.Number+".");}
        Check(V("recordHead") is >=0 and <Size);
        for(int i=0;i<Size;i++)
        {
            int when=V("contestDay"+i),kind=V("contestKind"+i),target=V("contestRival"+i),score=V("contestScore"+i);
            if(when==0){Check(kind==0&&target==0&&score==0);continue;}
            Check(when>=s.Founded&&when<=day&&score is >=0 and <=999999&&target is >=0 and <=WorldSettings.MaximumNations);
            Check(s.Number switch{357=>kind is 1 or 2,363=>kind is 6 or 7 or 8,381=>kind is 1 or 3 or 4 or 5,_=>false});
        }
        if(s.Number==357)
        {
            Check(V("leg") is 0 or 1 && V("drawn") is >=0 and <=WorldSettings.MaximumNations &&
                (V("leg")==0?V("drawn")==0&&V("legDue")==0:V("drawn")>0&&V("legDue")>0));
        }
        if(s.Number==363)
        {
            Check(V("round") is 0 or 1 && V("qualifier")>=0 && V("qualifier")<=WorldSettings.MaximumNations &&
                (V("round")==0?V("qualifier")==0&&V("roundDue")==0:V("roundDue")>0));
            Check(V("angleMask") is >=0 and <=63 && V("meetStyle") is >=0 and <=5);
        }
        if(s.Number==381)
        {
            Check(V("circuitRound") is 0 or 1 && V("opponent") is >=0 and <=WorldSettings.MaximumNations &&
                (V("circuitRound")==0?V("opponent")==0&&V("tournamentDue")==0:V("tournamentDue")>0));
            Check(V("community") is 0 or 1 && (V("community")==0||V("sponsor")>0) && V("finals")<=V("international"));
            Check(V("formerSlot") is >=0 and <3);
            for(int i=0;i<3;i++)Check(V("formerWon"+i)>=0&&V("formerWon"+i)<=V("formerPlayed"+i));
        }
    }
}

public sealed partial class Simulation
{
    private static void CloseCircuitRound(SeatState s)
    {
        s.Set("circuitRound",0);s.Set("opponent",0);s.Set("tournamentDue",0);
    }

    private void ReviewClubRounds(Nation n)
    {
        var s=n.Seat;
        bool relay=s.Number==381;
        int due=s.Read(relay?"tournamentDue":"roundDue"),guest=s.Read(relay?"opponent":"qualifier");
        if(due==0 || Day<=due && (guest==0 || guest<=State.Nations.Count && State.Nations[guest-1].AbsorbedBy==null &&
            KnowsNation(n.Id,guest-1) && (!HasDiplomacy||!MayFight(n.Id,guest-1))))return;
        if(relay)CloseCircuitRound(s);
        else {s.Set("round",0);s.Set("qualifier",0);s.Set("roundDue",0);}
        s.Add("forfeits",1);
        Minute(n,"Tournament withdrawal","The final expired or the visiting club became unavailable.",-1);
    }

    private static void PreserveClubCareer(SeatState s,int slot,int citizen)
    {
        int index=s.Read("formerSlot");
        s.Set("former"+index,citizen);s.Set("formerWon"+index,s.Read("wins"+slot));s.Set("formerPlayed"+index,s.Read("games"+slot));
        s.Set("formerSlot",(index+1)%3);
    }

    private static void RegisterRelay(SeatState s,int slot,int citizen,int lastDay)
    {
        SignAthlete(s,slot,citizen,lastDay);
        for(int j=0;j<3;j++)
            if(s.Read("former"+j)==citizen)
            {
                s.Set("games"+slot,s.Read("formerPlayed"+j));s.Set("wins"+slot,s.Read("formerWon"+j));
                s.Set("former"+j,0);s.Set("formerPlayed"+j,0);s.Set("formerWon"+j,0);
                break;
            }
    }

    private string ContestRival(int competitor,string local) => competitor>0&&competitor<=State.Nations.Count?
        State.Nations[competitor-1].Name:local;

    private int CircuitVisitor(Nation n,int salt)
    {
        int total=State.Nations.Count;
        for(int i=0;i<total;i++)
        {
            int index=(n.Id+1+salt+i)%total;
            if(index!=n.Id && State.Nations[index].AbsorbedBy==null && KnowsNation(n.Id,index) &&
                (!HasDiplomacy||!MayFight(n.Id,index)))return index+1;
        }
        return 0;
    }

    public IEnumerable<string> ClubResults(int nation)
    {
        var s=State.Nations[nation].Seat;
        for(int k=1;k<=SeatClubRecord.Size;k++)
        {
            int i=(s.Read("recordHead")+SeatClubRecord.Size-k)%SeatClubRecord.Size;
            int day=s.Read("contestDay"+i);if(day==0)continue;
            var kind=(SeatClubRecord.Stage)s.Read("contestKind"+i);
            int score=s.Read("contestScore"+i),home=score/1000,away=score%1000;
            string result=home>away?"Win":home==away&&s.Number==357?"Draw":home==away?"Win":"Loss";
            string label=kind switch
            {
                SeatClubRecord.Stage.Cup=>"International cup",
                SeatClubRecord.Stage.International=>"Relay qualifier",
                SeatClubRecord.Stage.Final=>"Relay final",
                SeatClubRecord.Stage.Open=>"Climbing qualifier",
                SeatClubRecord.Stage.ClimbingFinal=>"Climbing final",
                _=>kind.ToString()
            };
            string guest=ContestRival(s.Read("contestRival"+i),kind is SeatClubRecord.Stage.League or SeatClubRecord.Stage.Meet or SeatClubRecord.Stage.Scrim?
                "Local circuit":"Visiting club");
            yield return $"{new CampaignDate(day)} · {label} · {guest} · {home}–{away} · {result}";
        }
    }
}
