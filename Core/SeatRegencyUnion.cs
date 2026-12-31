namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static string DietCharter(int kind)=>kind switch
    {
        1=>"Customs union",2=>"Mutual defence",3=>"Survey bureau",_=>"No charter"
    };
    private Citizen? DietVoice(Nation n,int id)=>Competitor(n,id) is {} c&&c.Id!=n.Leader?.Citizen&&
        MandateCivilian(c)&&c.Migration==null&&c.Happiness>=40&&c.Hunger<35?c:null;

    private static void ClearUnionSigners(SeatState s)
    {
        s.Set("riverVoice",0);s.Set("hillVoice",0);s.Set("unionDue",0);s.Set("unionDraft",0);
    }

    private void UnionReview(Nation n)
    {
        var s=n.Seat;
        if(s.Read("unionUntil")>0&&Day>=s.Read("unionUntil"))
        {
            Minute(n,"Renewal due",DietCharter(s.Read("unionKind"))+" expired. Convene both diets to negotiate a successor.");
            s.Set("unionKind",0);s.Set("unionUntil",0);
        }
        if(s.Read("unionDue")==0)return;
        bool overdue=Day>s.Read("unionDue");
        var river=DietVoice(n,s.Read("riverVoice"));var hill=DietVoice(n,s.Read("hillVoice"));
        if(!overdue&&river!=null&&hill!=null)return;
        if(overdue){RoyalMood(river,-3);RoyalMood(hill,-3);}
        ClearUnionSigners(s);s.Add("lapsedDiets",1);
        Minute(n,"Joint sitting abandoned",overdue?"Both diets withdrew their consent after the deadline.":"A delegate left office. Elect two new voices.",overdue?-5:-2);
    }

    private void UnionBoard(Nation n,SeatBoard b,int stage)
    {
        var s=n.Seat;int V(string k)=>s.Read(k);
        int due=V("unionDue"),kind=V("unionKind"),draft=V("unionDraft"),gap=V("river")-V("hill");
        int duration=5+stage,window=3+stage;
        bool divided=Math.Abs(gap)>=3,frozen=divided||V("default")>0;
        var river=DietVoice(n,V("riverVoice"));var hill=DietVoice(n,V("hillVoice"));
        if(due==0)
        {
            var list=Trials(n).Where(c=>c.Id!=V("guarantor")&&DietVoice(n,c.Id)!=null).ToList();
            // The diets send a property holder and a popular representative.
            river=list.MaxBy(c=>c.Wealth);
            hill=list.Where(c=>c!=river).MaxBy(c=>c.Happiness);
        }
        string names=$"{river?.PersonalName??"vacant"} and {hill?.PersonalName??"vacant"}";
        string status=kind>0?$"{DietCharter(kind)} until day {V("unionUntil")}"+(frozen?" · suspended":""):
            due>0?$"{DietCharter(draft)} · {names} · vote by day {due}":"Two diets · seats open";
        b.Describe(b.Title,b.Briefing+$"\n{status}   ·   Charters {V("ratified")}   ·   Withdrawals {V("lapsedDiets")}");
        if(due>0&&(river==null||hill==null||Day>due))b.Warn("Mandate lost. Release the delegates or await the next review.");
        string? reason=kind>0?"The current charter must expire first.":due>0?"The diets already have a draft.":
            frozen||V("loan")>0?"Restore balanced, debt-free accounts.":Math.Min(V("river"),V("hill"))==0?"Fund both budgets first.":
            river==null||hill==null?"Two willing civilian delegates are required.":null;
        // Players can plan around an incoming delivery. Delegation should
        // only start the clock with the means to carry the vote today.
        bool supplied=reason==null&&CanPayNearby(n.Id,new(){[Resource.Wood]=2},n.Capital);
        void Draft(int id,string benefit,int priority)
        {
            b.Offer("diet"+id,"Propose "+DietCharter(id).ToLowerInvariant(),
                $"Seat {names} for {window} days. Ratify for one share each and 2 capital wood. {benefit} for {duration} days.",
                0,id==3&&stage<2?"The survey bureau needs the industrial stage.":reason,supplied?priority:0,()=>{
                    s.Set("unionDraft",id);s.Set("riverVoice",river!.Id);s.Set("hillVoice",hill!.Id);s.Set("unionDue",Day+window);
                    return names+" will hear "+DietCharter(id)+" through day "+(Day+window)+". No shares reserved.";
                });
        }
        int interest=V("worksSessions")==0&&V("ratified")==0?7:10;
        Draft(1,"Trade +10%, roadworks +8%",interest);
        Draft(2,"Repairs +15%, training +8%",interest+(n.Profile?.Focus==AiFocus.Military?3:-1));
        Draft(3,"Research +10%, hauling +8%",interest+(V("ratified")%2==1?1:-1));
        string? ballot=due==0?"Choose a joint proposal first.":Day>due||river==null||hill==null?"The mandate has lapsed.":
            frozen||V("loan")>0?"Both diets require balanced, debt-free accounts.":Math.Min(V("river"),V("hill"))==0?"Restore one share in each budget.":
            !CanPayNearby(n.Id,new(){[Resource.Wood]=2},n.Capital)?"Needs 2 unreserved wood at the capital.":null;
        b.Offer("ratify","Ratify the joint charter",$"Spend one share each and 2 capital wood. {DietCharter(draft)} for {duration} days. Default or a three-share gap suspends benefits.",
            0,ballot,18,()=>{
                SpendNear(n.Id,Resource.Wood,2,n.Capital);
                s.Add("river",-1);s.Add("hill",-1);
                s.Set("unionKind",draft);s.Set("unionUntil",Day+duration);s.Add("ratified",1);
                RoyalMood(river,3);RoyalMood(hill,3);
                RoyalHonour(n,river,"Presented the river diet’s assent to "+DietCharter(draft)+".");
                RoyalHonour(n,hill,"Presented the hill diet’s assent to "+DietCharter(draft)+".");
                MandateRelation(s,(int)(draft==1?PoliticalInterest.Commerce:draft==2?PoliticalInterest.Officers:PoliticalInterest.Scholarship),5);
                MandateRelation(s,(int)PoliticalInterest.Regional,-3);
                ClearUnionSigners(s);
                return $"{names} signed {DietCharter(draft)}. Local autonomy lost 3 support. Charter ends on day {Day+duration}.";
            });
        b.Offer("standDown","Release both delegates","Withdraw the draft without losing shares. Authority −2.",0,due==0?"No sitting diets.":null,
            due<=Day||river==null||hill==null?15:0,()=>{
                ClearUnionSigners(s);s.Legitimacy=Math.Max(0,s.Legitimacy-2);
                return "The diets went home. No appropriations were made.";
            });

        // A single paid share buys relief instead of a common project. This
        // creates no treasury refund and does not redirect a civilian's work.
        void Grant(string side,Citizen? recipient,bool rich)
        {
            b.Offer(side+"Grant","Pay the "+side+" allowance",
                $"Spend one share to grant {recipient?.PersonalName??"a delegate"} 3 personal gold and +4 mood. Regional support +3, joint authority −2.",
                0,due>0?"Release the sitting diets first.":V(side)==0?"No funded share.":recipient==null?"No willing civilian representative.":
                    V("loan")>0?"Resolve the advance first.":null,divided&&rich?16:0,()=>{
                        s.Add(side,-1);s.Add(side+"Grants",1);recipient!.Wealth+=3;RoyalMood(recipient,4);
                        s.Legitimacy=Math.Max(0,s.Legitimacy-2);
                        MandateRelation(s,(int)PoliticalInterest.Regional,3);
                        return recipient.PersonalName+" received the "+side+" allowance in place of a shared project.";
                    });
        }
        Grant("river",river,gap>0);Grant("hill",hill,gap<0);
    }
}
