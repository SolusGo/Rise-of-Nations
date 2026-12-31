namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void ResolveSocialPledge(Nation n,int choice)
    {
        var s=n.Seat;
        if(s.Read("pledge")==0)return;
        var citizen=CollectiveWorker(n,s.Read("endorser"));
        bool fulfilled=choice==s.Read("pledge");
        if(citizen!=null)
        {
            citizen.Happiness=Math.Clamp(citizen.Happiness+(fulfilled?7:-9),0,100);
            CollectiveSide(s,Interest(citizen),fulfilled?5:-8);
        }
        if(fulfilled)s.Add("kept",1);
        else s.Legitimacy=Math.Max(0,s.Legitimacy-4);
        CollectiveRecord(n,citizen,"Campaign pledge",fulfilled?"The promised policy was delivered.":"A named electoral promise went unfulfilled.",fulfilled?3:-4);
        s.Set("endorser",0);s.Set("pledge",0);
    }

    private void CollectiveBenefits(Nation n,SeatBoard b,Citizen[] local,int grade)
    {
        var s=n.Seat;
        int R(string k)=>s.Read(k);
        int days=R("days"),pressure=R("pressure");
        switch(s.Number)
        {
            case 88:
            {
                if(days<=0||R("trade")==R("industry"))break;
                bool workshop=R("industry")<R("trade");
                int goal=workshop?1:2;
                int baseline=R(workshop?"industry":"trade");
                string sector=workshop?"workshops":"trading house";
                b.Offer("challenge","Finance the trailing "+sector,
                    $"Spend two realised profits. The {sector} must win another day before the tender ends. Success restores four trust. Failure adds three loss points.",2,
                    R("challenge")!=0?"An enterprise already has a recovery target.":R("backed")>0?"One recovery grant per tender.":R("profit")<2?"Requires two realised profits.":null,
                    days>=2&&pressure>0?92:0,()=>{
                        s.Add("profit",-2);s.Set("challenge",goal);s.Set("behind",baseline);s.Set("backed",1);
                        return "Recovery capital was committed to the "+sector+".";
                    });
                break;
            }
            case 89:
            {
                if(R("pledge")>0)
                    CollectiveDetail(b,$"Pledge to {CollectiveWorker(n,R("endorser"))?.PersonalName??"the electorate"} · {(R("pledge")==1?"welfare":"ownership")}. A different policy costs four authority and four trust.");
                if(days>0||R("pledge")>0)break;
                foreach(bool welfare in new[]{true,false})
                {
                    var citizen=local.Where(c=>c.Id!=n.Leader?.Citizen&&CollectiveVolunteer(c))
                        .MinBy(c=>welfare?c.Wealth:-c.Wealth);
                    int bonus=6+grade*2;
                    string key=welfare?"welfare":"ownership";
                    b.Offer("endorse-"+key,"Seek a "+key+" endorsement",
                        $"Promise {citizen?.PersonalName??"a resident"} a {key} mandate for {bonus} points of backing. An honoured promise earns three trust. Changing or missing the pledge costs four authority and four trust.",1,
                        citizen==null?"No willing supporter.":R(key)>=4?"No further expansion available.":null,
                        n.Ministry.Approval+R("canvas")<51?88:0,()=>{
                            s.Set("endorser",citizen!.Id);s.Set("pledge",welfare?1:2);s.Set("canvas",Math.Min(60,R("canvas")+bonus));
                            return citizen.PersonalName+" endorsed the campaign.";
                        });
                }
                break;
            }
            case 90:
            {
                var signer=CollectiveWorker(n,R("family"));
                if(signer==null)break;
                var next=local.Where(c=>HouseholdAccount(c)!=HouseholdAccount(signer)).MaxBy(c=>c.Hunger);
                if(CollectiveWorker(n,R("alternate")) is {} second)
                    CollectiveDetail(b,"The next serving is reserved for "+second.PersonalName+" after the current agreement closes.");
                else b.Offer("cosign","Reserve the next serving",
                    $"Name {next?.PersonalName??"another household"} as the second signer. If the first signer leaves or receives a serving, the second household inherits the next turn. Neither claim overrides reserves.",0,
                    next==null?"A different household must be present.":null,next?.Hunger>=20&&pressure==0?98:0,()=>{
                        s.Set("alternate",next!.Id);return next.PersonalName+" joined the pantry agreement.";
                    });
                break;
            }
            case 91:
            {
                for(int i=0;i<R("members");i++)
                {
                    var factory=CollectiveSite(n,R("plant"+i));
                    if(factory==null)continue;
                    int load=3+grade;
                    var door=BuildingEntrance(factory);
                    b.Offer("refit-"+factory.Id,"Recondition machinery · "+factory.Id,
                        $"Use a locally available tool to clear {load} overdue batches. Unused repair capacity is lost. Service credits are preserved.",0,
                        pressure==0?"No maintenance debt.":!CanPayNearby(n.Id,new(){[Resource.Tools]=1},door)?"Deliver an unreserved tool to this factory.":null,
                        pressure>=3&&n.Amount(Resource.Tools)>1?105:0,()=>{
                            SpendNear(n.Id,Resource.Tools,1,door);
                            int repaired=Math.Min(pressure,load);
                            s.Add("pressure",-repaired);s.Add("repaired",repaired);s.Add("batches",repaired);
                            return $"Plant #{factory.Id} closed {repaired} outstanding maintenance claims.";
                        });
                }
                break;
            }
            case 92:
            {
                if(R("waiting")<2)break;
                var first=CollectiveWorker(n,R("applicant0"));var second=CollectiveWorker(n,R("applicant1"));
                int distance=8+grade*4;
                b.Offer("groupIssue","Open a shared fuel counter",
                    $"Distribute four local wood to the first two households at the first applicant’s location. Keep ticket order. The second household must be within {distance} tiles on the same shore.",0,
                    first==null||second==null||HouseholdAccount(first)==HouseholdAccount(second)?"Two separate households required.":
                    first.Position.DistanceTo(second.Position)>distance||!SameShore(first.Position,second.Position)?"The households are too far apart.":
                    !CanPayNearby(n.Id,new(){[Resource.Wood]=4},first.Position)?"Four eligible wood needed at the counter.":null,
                    n.Amount(Resource.Wood)>=15?96:0,()=>{
                        SpendNear(n.Id,Resource.Wood,4,first!.Position);
                        first.Happiness=Math.Min(100,first.Happiness+6);second!.Happiness=Math.Min(100,second.Happiness+6);
                        CollectiveDequeue(s,0);CollectiveDequeue(s,0);s.Add("issued",2);
                        return first.PersonalName+" and "+second.PersonalName+" collected two wood each.";
                    });
                break;
            }
            case 93:
            {
                int holder=R("holder");
                var owners=Enumerable.Range(0,R("credits")).Select(i=>s.Read("creditOwner"+i,holder)).GroupBy(x=>x);
                foreach(var entry in owners)
                {
                    int id=entry.Key;
                    var owner=CollectiveWorker(n,id);
                    string name=owner?.PersonalName??"Vacant claim #"+id;
                    CollectiveDetail(b,name+" · "+entry.Count()+" personal credits");
                    if(id==holder)continue;
                    b.Offer("book-"+id,"Select "+name,"Review this holder’s earned services without transferring anyone else’s credits.",0,null,
                        owner!=null&&owner.Health<75?81:0,()=>{
                            for(int i=0;i<R("credits");i++)s.Set("creditOwner"+i,s.Read("creditOwner"+i,holder));
                            s.Set("holder",id);return name+" selected.";
                        });
                }
                break;
            }
            case 94:
            {
                if(days<=0)break;
                var region=CollectiveTown(n,R("region"));
                var worker=region==null?null:local.Where(c=>CollectiveVolunteer(c)&&c.Workplace!=0&&
                    CollectiveSite(n,c.Workplace)?.Settlement==region.Id).MinBy(c=>c.Wealth);
                b.Offer("shift","Sponsor an extra regional shift",
                    $"Pay {worker?.PersonalName??"an employed resident"} three gold. Extend this schedule by {1+grade/2} days. The three production days remain compulsory.",3,
                    R("shift")!=0?"One extension per plan.":worker==null?"Needs a willing worker at an operating regional site.":null,
                    days<=3-R("met")?94:0,()=>{
                        worker!.Wealth+=Policy(n.Id).ActionGold("shift",3);s.Set("shift",worker.Id);s.Add("days",1+grade/2);
                        return worker.PersonalName+" agreed to support a longer schedule.";
                    });
                break;
            }
        }
    }
}
