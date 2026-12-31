namespace Sovereign.Core;

internal static class SeatExecutiveRules
{
    internal static void Validate(SeatState s)
    {
        int R(string k)=>s.Read(k);
        bool Roster(string prefix,int count)
        {
            var seen=new HashSet<int>();
            for(int i=0;i<count;i++)
                if(R(prefix+i)==0||!seen.Add(R(prefix+i)))return false;
            return true;
        }
        if(s.Number is <56 or >65)return;
        bool invalid=s.Accounts.Values.Any(x=>x<0)||(s.Number switch
        {
            56=>R("offices")>5||R("claims")>60||R("permits")>60||R("reliefFirst")>1||R("inspectionDays")>2||R("clerkDays")>2||
                Enumerable.Range(0,5).Any(i=>R("adjourned"+i)>1||R("adjourned"+i)>0&&R("due"+i)==0||
                    ((R("parcel"+i)>0?1:0)+(R("person"+i)>0?1:0))!=(R("due"+i)>0?1:0)),
            57=>R("fieldLoyalty")>100||R("supplyLoyalty")>100||R("programme")>2||R("planDays")>6||
                (R("operations")>0)!=(R("logistics")>0)||R("operations")>0&&R("operations")==R("logistics"),
            58=>R("oath")>1||R("allegiance")>100||R("power")>100||R("standDown")>5||R("watch")>6||
                (R("watch")>0)!=(R("counter")>0)||R("counter")>0&&R("counter")==R("rival"),
            59=>R("authority")>3||R("expedite")>4||R("backlog")>15||R("warrants")>5||R("warrants")>0&&R("warrantEnd")==0,
            60=>R("lateSitting")>1||R("dissent")>10||R("programme")>3||R("term")>6||R("worksVotes")>R("delegates")||
                R("rider")>2||(R("rider")>0)!=(R("speaker")>0)||R("rider")>0&&(R("convened")==0||R("concession") is <1 or >5),
            61=>R("strain")>10||R("powers") is not (0 or 1 or 2 or 4)||R("powers")>0&&R("expires")==0||R("prepared")>1||R("paid")>1,
            62=>R("staff")>3||R("inspectors")>R("staff")||R("strain")>10||R("backlog")>10||R("offDuty")>1||
                !Roster("guard",R("staff"))||R("patrolEnd")>0&&(R("district")==0||R("warden")==0||R("examiner")==0||R("warden")==R("examiner")),
            63=>R("posts")>4||R("arrival")>0&&R("destination")==0||R("receiptDay")>0&&R("receiptTown")==0||
                R("foodOrder")>1||R("expedited")>1||!Enum.IsDefined((LocalPriority)R("receiptPolicy"))||!Enum.IsDefined((LocalPriority)R("signedPolicy")),
            64=>R("revised")>1||R("plan")>2||R("dissent")>12||R("plan")>0&&(R("target")==0||R("deadline")==0)||R("examiner")>0&&R("plan")==0,
            65=>R("extendedMotion")>1||R("councillors")>2||R("rivalry")>10||R("term")>5||R("seal0")+R("seal1")>5||
                !Roster("member",R("councillors"))||R("sponsor")>0&&(R("brief") is not (1 or 2)||R("pledged")==0||R("voteEnd")==0),
            _=>false
        });
        if(invalid)throw new InvalidDataException("Inconsistent executive register "+s.Number+".");
    }
}
