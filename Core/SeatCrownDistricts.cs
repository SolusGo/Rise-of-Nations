using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CrownDistrictDay(Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 18:FederalDay(n);break;
            case 19:EstateDay(n);break;
            case 20 when V("warden")!=0&&V("rejected")==0&&
                (Noble(n,V("warden"))==null||MissionStop(n,V("district"))==null):
                s.Set("rejected",1);s.Set("inspection",0);s.Set("mandate",0);s.Set("pledgedBy",0);
                Minute(n,"Vacant commission","Recall the protector and appoint a new representative.",-3);break;
            case 22:
                for(int i=1;i<=V("fiefs");i++)
                {
                    if(V("holder"+i)==0||CrownCitizen(n,V("holder"+i))!=null)continue;
                    s.Set("holder"+i,0);s.Add("unassigned",1);s.Add("junior",1);
                    Minute(n,"Vacant share",$"Holding {i} reverted to the family.",-2);
                }
                break;
            case 23:
                if(n.Leader is {} newRuler&&V("examTerm")>0&&V("examTerm")!=newRuler.Sequence)
                {
                    s.Set("tuition",0);s.Set("passes",0);s.Set("failed",0);s.Set("examiner",0);s.Set("lastScore",0);
                    s.Set("examTerm",newRuler.Sequence);
                    Minute(n,"New candidate","Teaching chairs remain. The new ruler must earn personal qualifications.");
                }
                if(V("printDay")>0&&(Day>V("printDay")||Noble(n,V("editor"))==null))
                {
                    EndRoyalStudy(s);s.Set("censure",1);
                    Minute(n,"Unpublished research","The chair missed its publication commitment.",-6);
                }
                break;
            case 24 when V("procession")!=0:
                if(Day>V("festivalEnd")||Noble(n,V("host"))==null||MissionStop(n,V("procession"))==null||
                    V("guest")!=n.Leader?.Citizen)EndProcession(n,false);
                break;
            case 25 when V("titles")>0:
                int missing=HeldTitles(n).Count(t=>!t.Active);
                if(missing>V("suspendedTitles"))Minute(n,"Suspended title","A settlement left crown control. Its influence is suspended.");
                s.Set("suspendedTitles",missing);break;
        }
    }

    private void ReopenInheritance(Nation n,string reason)
    {
        var s=n.Seat;
        for(int i=1;i<=s.Read("fiefs");i++)s.Accounts.Remove("holder"+i);
        s.Set("unassigned",s.Read("fiefs"));s.Set("principal",0);s.Set("claimant",0);
        if(s.Read("fiefs")>0)Minute(n,"Open succession",reason,-3);
    }

    private static void AllocateInheritance(Nation n,Citizen[] heirs,bool concentrate)
    {
        var s=n.Seat;
        for(int i=1;i<=s.Read("fiefs");i++)
        {
            if(concentrate&&s.Read("holder"+i)!=0)continue;
            s.Set("holder"+i,heirs[concentrate?0:(i-1)%heirs.Length].Id);
        }
        s.Set("unassigned",0);s.Set("reign",n.Leader!.Sequence);
    }

    private void InheritanceBoard(Nation n,SeatBoard b,Citizen[] heirs,int stage)
    {
        var s=n.Seat;
        int lots=s.Read("fiefs"),vacant=s.Read("unassigned");
        if(lots==0)return;
        var rights=Enumerable.Range(1,lots).Select(i=>s.Read("holder"+i)).ToArray();
        var junior=heirs.Where(c=>c.Id!=s.Read("principal")).OrderBy(c=>rights.Count(x=>x==c.Id))
            .ThenByDescending(c=>c.Id==s.Read("claimant")).ThenBy(c=>c.Wealth).FirstOrDefault();
        int slot=Array.IndexOf(rights,s.Read("principal"))+1;
        if(s.Read("principal")>0&&slot!=0&&s.Read("junior")>0&&junior!=null)
            b.Offer("cedeShare","Transfer a disputed fief",
                $"Move holding {slot} to {junior.PersonalName}. Withdraw one junior claim without a cash payment. Lose two authority.",
                0,null,n.Treasury<12?12:0,()=>{
                    s.Set("holder"+slot,junior.Id);s.Add("junior",-1);s.Legitimacy=Math.Max(0,s.Legitimacy-2);
                    if(rights.Count(x=>x==s.Read("principal"))==1)s.Set("principal",0);
                    if(s.Read("junior")==0)s.Set("claimant",0);
                    RoyalMood(junior,5);RoyalHonour(n,junior,"Received an estate in lieu of a cash dower.");
                    return $"Holding {slot} now belongs to {junior.PersonalName}.";
                });
        var owners=rights.Select(i=>Noble(n,i)).OfType<Citizen>().ToArray();
        int amount=1+stage;
        int wait=s.Read("rentDay")+6-Day;
        b.Offer("rent","Call for estate rents",
            $"Each owner pays {amount} personal gold per fief. Receipts {amount*lots}. Each distinct owner loses 3 happiness. Six days between calls.",
            0,vacant!=0||s.Read("junior")!=0||owners.Length!=lots?"All shares need living beneficiaries and settled claims.":
            s.Read("rentDay")>0&&wait>0?$"Wait {wait} days before the next call.":
            owners.GroupBy(c=>c.Id).Any(g=>g.First().Wealth<amount*g.Count()+2)?"Each owner must retain two gold after paying.":null,
            n.Treasury<15?10:0,()=>{
                foreach(var owner in owners)owner.Wealth-=amount;
                foreach(var owner in owners.DistinctBy(c=>c.Id))RoyalMood(owner,-3);
                n.SetTreasury(n.Treasury+amount*lots);s.Set("rentDay",Day);s.Add("rents",amount*lots);
                return $"Collected {amount*lots} from {owners.DistinctBy(c=>c.Id).Count()} owners.";
            });
        if(vacant==0&&rights.Any(id=>id==0))
            b.Offer("survey","Survey historic estates","Old allocations have no recorded holders. Reopen the ledger for assignment without charging rent.",0,null,8,()=>{
                ReopenInheritance(n,"The names on old deeds could not be established.");return "Old deeds returned to the family.";
            });
    }

    private static void EndRoyalStudy(SeatState s)
    {
        s.Set("editor",0);s.Set("printDay",0);s.Set("printTerm",0);
    }
    private void PublishRoyalStudy(Nation n,string work)
    {
        var s=n.Seat;
        if(Day>s.Read("printDay")||Noble(n,s.Read("editor")) is not {} editor)return;
        RoyalHonour(n,editor,$"Edited {work} for the royal academy.");
        if(s.Read("printTerm")==n.Leader?.Sequence&&n.Ministry.Current is {} leader)
        {
            int skill=(int)LeadershipSkill.Intelligence;
            leader.Skills[skill]=Math.Min(100,leader.Skills[skill]+2);
        }
        RoyalMood(editor,6);s.Add("publications",1);EndRoyalStudy(s);
        Minute(n,"Published discovery",work+" appeared under the academy seal.",5);
    }
    private void ScholarBoard(Nation n,SeatBoard b,int stage)
    {
        var s=n.Seat;
        if(s.Read("censure")!=0)
        {
            b.Warn("The academy missed publication. Surrender a chair or commission a public correction.");
            b.Offer("errata","Print a correction","Lift the censure at public expense. The lost diploma stays spent.",5,null,16,()=>{
                s.Set("censure",0);return "The academy accepted the correction.";
            });
            b.Offer("vacate","Vacate a chair","Lose a teaching chair and its 4% research bonus to end censure.",0,
                s.Read("chairs")==0?"No chair to surrender.":null,12,()=>{
                    s.Add("chairs",-1);s.Set("censure",0);return "The faculty accepted the resignation.";
                });
            return;
        }
        if(s.Read("printDay")!=0)
        {
            b.Offer("recuse","Withdraw from publication","End the commission before the deadline. Lose four authority and the diploma.",0,null,
                Day>=s.Read("printDay")&&n.Research.Queue.Count==0?15:0,()=>{
                    s.Legitimacy=Math.Max(0,s.Legitimacy-4);EndRoyalStudy(s);return "The academy withdrew its promise.";
                });
            return;
        }
        var editor=Trials(n).Where(c=>c.Id!=n.Leader?.Citizen&&c.Id!=s.Read("examiner")&&DynasticVolunteer(n,c))
            .OrderByDescending(c=>c.CareerStudy!=null).ThenBy(c=>c.Id).FirstOrDefault();
        string? target=n.Research.Queue.FirstOrDefault();
        bool funded=target!=null&&n.Research.Funded.Contains(target)&&!n.Research.Paused;
        int term=6+stage;
        b.Offer("publish","Sponsor the next discovery",
            $"{editor?.PersonalName??"An independent editor"} receives 3 gold. Spend a diploma and finish a discovery in {term} days for 5 trust and 2 intelligence for the sponsoring ruler.",
            3,editor==null||s.Read("passes")==0||s.Read("chairs")==0?"Needs a diploma, a chair and an editor other than the private tutor.":
            !funded?"Fund an active research project first.":null,
            funded&&n.Research.Progress.GetValueOrDefault(target!)>=Rules.Technologies[target!].Work*.7f?14:0,()=>{
                s.Set("editor",editor!.Id);editor.Wealth+=3;s.Set("printTerm",n.Leader!.Sequence);
                s.Set("printDay",Day+term);s.Add("passes",-1);return $"Publish by day {Day+term}.";
            });
    }

    private void EndProcession(Nation n,bool done)
    {
        var s=n.Seat;
        if(!done){s.Set("crowd",Math.Max(0,s.Read("crowd")-2));Minute(n,"Empty reception","The promised appearance was cancelled.",-4);}
        s.Set("procession",0);s.Set("host",0);s.Set("guest",0);s.Set("festivalEnd",0);
        s.Orders?.Queue.RemoveAll(q=>q.Id=="attend");
    }
    private void ItineraryBoard(Nation n,SeatBoard b,Citizen? ruler,int stage)
    {
        var s=n.Seat;int radius=8+stage*2;
        if(s.Read("procession")==0)
        {
            var town=VotingTowns(n).Where(t=>t.Id!=s.Read("lastFeast")||Day>=s.Read("lastFeastDay")+8)
                .OrderBy(t=>t.Loyalty).FirstOrDefault();
            var host=town==null?null:DistrictDelegates(n,town,24).Where(c=>c.Id!=ruler?.Id&&MandateCivilian(c))
                .OrderByDescending(c=>c.Happiness).ThenBy(c=>c.Id).FirstOrDefault();
            b.Offer("announce","Announce a royal reception",
                $"{host?.PersonalName??"Local host"} in {town?.Name??"a district"} receives two gold. Bring the ruler and host within {radius} tiles in four days. Missing it costs 4 trust and 2 enthusiasm.",
                2,town==null||host==null||s.Read("strain")>1?"Needs a rested ruler and a local host outside the eight-day repeat limit.":null,
                town!=null&&ruler!=null&&ruler.Position.DistanceTo(town.Center)<=radius&&host!=null&&host.Position.DistanceTo(town.Center)<=radius&&
                    n.Amount(R.Food)>24&&s.Read("crowd")<5?9:0,()=>{
                    s.Set("procession",town!.Id);s.Set("host",host!.Id);s.Set("guest",ruler!.Id);s.Set("festivalEnd",Day+4);
                    host.Wealth+=2;return $"{town.Name} expects {ruler.PersonalName} by day {Day+4}.";
                });
            return;
        }
        var target=MissionStop(n,s.Read("procession"));var organiser=Noble(n,s.Read("host"));
        var audience=target==null?Array.Empty<Citizen>():DistrictDelegates(n,target,radius)
            .Where(c=>c.Id!=ruler?.Id&&c.Id!=organiser?.Id).OrderBy(c=>c.Happiness).ThenBy(c=>c.Id).Take(6).ToArray();
        int food=2+audience.Length;
        bool nearby=target!=null&&organiser!=null&&ruler!=null&&ruler.Id==s.Read("guest")&&
            Competitor(n,ruler.Id)!=null&&ruler.Position.DistanceTo(target.Center)<=radius&&
            organiser.Position.DistanceTo(target.Center)<=radius&&HomeTown(organiser.Home)==target.Id;
        b.Offer("attend","Receive the residents",
            $"{target?.Name} · {audience.Length} guests and two hosts. Use {food} food by day {s.Read("festivalEnd")}. Give each guest 5 happiness, add 3 enthusiasm and 2 strain.",
            0,!nearby||audience.Length==0?$"Needs ruler, host and a local guest within {radius} tiles.":
               !CanPayNearby(n.Id,new(){[R.Food]=food},target!.Center)?"More local food needed.":s.Read("strain")>3?"The ruler is exhausted.":null,
            n.MealCoverage>=.98f?20:0,()=>{
                SpendNear(n.Id,R.Food,food,target!.Center);
                foreach(var c in audience)RoyalMood(c,5);
                s.Add("strain",2);s.Add("guests",audience.Length);s.Set("crowd",Math.Min(8,s.Read("crowd")+3));
                s.Set("lastFeast",target.Id);s.Set("lastFeastDay",Day);s.Set("appearance",Day);
                MandateLoyalty(target,6);RoyalHonour(n,organiser,"Hosted the royal reception in "+target.Name+".");
                EndProcession(n,true);return $"{audience.Length} residents attended in {target.Name}.";
            });
    }

    private IEnumerable<(int Id,Settlement? Town,bool Active)> HeldTitles(Nation n)
    {
        foreach(var (key,value) in n.Seat.Accounts)
        {
            if(!key.StartsWith("title",StringComparison.Ordinal)||value!=1||!int.TryParse(key.AsSpan(5),out int id)||
                id==n.Seat.Read("pendingTitle"))continue;
            var t=State.Settlements.GetValueOrDefault(id);
            yield return (id,t,t!=null&&t.AbandonedDay==null&&(Occupant(t)==n.Id||MissionStop(n,id)!=null));
        }
    }
    private void ConquestBoard(Nation n,SeatBoard b,int stage)
    {
        if(n.Seat.Read("titles")==0)return;
        var s=n.Seat;
        var lost=HeldTitles(n).Where(t=>!t.Active).ToArray();
        if(lost.Length==0)return;
        b.Warn($"{lost.Length} heard titles are outside royal control. Renounce them or recover the districts.");
        foreach(var entry in lost.Take(4))
        {
            var t=entry.Town;
            string district=t?.Name??"Lost district #"+entry.Id;
            b.Offer("renounce-"+entry.Id,"Renounce "+district,
                $"Give up the title and clear two strain. Where contact allows, ease {2+stage} grievances with the current owner. Existing borders remain.",
                0,null,15,()=>{
                    s.Accounts.Remove("title"+entry.Id);s.Add("titles",-1);
                    s.Set("suspendedTitles",lost.Length-1);s.Set("burden",Math.Max(0,s.Read("burden")-2));
                    if(t!=null&&t.Nation!=n.Id&&HasDiplomacy&&ValidParties(t.Nation,n.Id)&&KnowsNation(t.Nation,n.Id))
                        ChangeRelation(t.Nation,n.Id,1,-(2+stage),"Renounced the disputed title");
                    return $"The chancery relinquished its claim to {district}.";
                });
        }
    }
}
