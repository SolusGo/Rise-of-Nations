namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void ReleaseCircuitDeputy(Nation n)
    {
        var s=n.Seat;
        // An intervening ministry appointment always wins.
        if(s.Read("partner")!=0&&n.Ministry.Deputy==s.Read("partner"))
        {
            var prior=Competitor(n,s.Read("priorDeputy"));
            n.Ministry.Deputy=prior!=null&&prior.Id!=n.Leader?.Citizen?prior.Id:0;
        }
    }

    private void ClearCircuitPact(Nation n)
    {
        var s=n.Seat;
        ReleaseCircuitDeputy(n);
        s.Set("partner",0);s.Set("nextHouse",0);s.Set("rotationDay",0);s.Set("priorDeputy",0);
        s.Set("circuitDistrict",0);s.Set("circuitClerk",0);s.Set("circuitPromise",0);
    }

    private void CircuitAccession(Nation n,Office incoming)
    {
        var s=n.Seat;
        int outgoing=s.Read("houseHolder");
        int previous=outgoing==0?s.Read("lastClan"):Lineage(outgoing).Last();
        int clan=Lineage(incoming.Citizen).Last();
        int promise=s.Read("circuitPromise");
        bool changed=clan!=previous;
        s.Set("houseOffice",0);
        if(changed)
        {
            s.Add("turn",1);
            int earlier=s.Read("formerClan");
            if(earlier>0&&previous>0&&earlier!=clan&&earlier!=previous)s.Add("circuits",1);
            s.Set("formerClan",previous);
        }
        s.Set("lastClan",clan);
        if(s.Read("nextHouse")==0)return;
        // The election can predate the staggered court review. Judge the
        // promised day against the real start of office.
        bool kept=changed&&s.Read("reneged")==0&&clan==s.Read("nextHouse")&&
            (s.Read("rotationDay")==0||incoming.SinceDay<=s.Read("rotationDay"));
        var district=MandateTown(n,s.Read("circuitDistrict"));
        var clerk=Competitor(n,s.Read("circuitClerk"));
        bool ready=promise switch
        {
            1=>district!=null,
            2=>clerk!=null&&clerk.Id!=incoming.Citizen&&MandateCivilian(clerk)&&WillSign(clerk),
            _=>true
        };
        if(kept)
        {
            s.Add("accords",1);s.Set("extensions",0);
            RoyalHonour(n,Competitor(n,incoming.Citizen),"The promised house took its turn.");
            Minute(n,"Transfer of the crown","The houses recognised the promised term.",8);
            if(ready&&promise>0)
            {
                s.Set("houseOffice",promise);s.Add("deliveredTerms",1);
                if(promise==1)
                {
                    MandateLoyalty(district!,9);
                    MandateRelation(s,(int)PoliticalInterest.Regional,4);
                    Minute(n,"Crown circuit",district!.Name+" received the handover and gained 9 loyalty. Roadworks +13% for this term.");
                }
                else
                {
                    if(n.Ministry.Current is {} term)
                    {
                        int skill=(int)LeadershipSkill.Administration;
                        term.Skills[skill]=Math.Min(100,term.Skills[skill]+7);
                    }
                    RoyalMood(clerk,4);RoyalHonour(n,clerk,"Delivered the archives to "+incoming.Name+".");
                    Minute(n,"Travelling archive",clerk!.PersonalName+" tutored the incoming court. Administration +7, research +11% for this term.");
                }
            }
            else if(!ready)
            {
                s.Set("reneged",1);s.Add("lostTerms",1);
                Minute(n,"Unfulfilled undertaking","The house took office, but the district or archivist was unavailable. Renegotiate the breach.",-6);
            }
        }
        else
        {
            s.Set("reneged",1);s.Add("lostTerms",1);
            RoyalMood(Competitor(n,s.Read("partner")),-4);
            Minute(n,"Succession disputed","The crown passed without honouring the promised rotation.",-6);
        }
        ClearCircuitPact(n);
    }

    private void CrownCircuitDay(Nation n)
    {
        var s=n.Seat;
        if(s.Read("rotationDay")==0||s.Read("reneged")!=0)return;
        if(Day>s.Read("rotationDay"))
        {
            s.Set("reneged",1);RoyalMood(Competitor(n,s.Read("partner")),-5);
            Minute(n,"Broken rotation","The house was denied its hearing.",-5);
        }
    }

    private void CircuitBoard(Nation n,SeatBoard b,int stage)
    {
        var s=n.Seat;var m=n.Ministry;int V(string k)=>s.Read(k);
        var ruler=n.Leader;
        int clan=ruler==null?0:Lineage(ruler.Citizen).Last();
        int target=V("nextHouse"),limit=6+stage,due=V("rotationDay"),promise=V("circuitPromise");
        bool disputed=V("extensions")>1||V("reneged")>0;
        var people=Trials(n);
        // A pact follows a lineage, so a new elder of the same house
        // may take the crown. The ordinary charter determines the result.
        var options=people.Where(c=>c.Id!=ruler?.Citizen).Select(c=>(Citizen:c,Root:Lineage(c.Id).Last()))
            .Where(x=>x.Root!=clan).OrderBy(x=>x.Root<clan).ThenBy(x=>x.Root)
            .ThenByDescending(x=>x.Citizen.Age).ThenBy(x=>x.Citizen.Id).ToList();
        var next=options.FirstOrDefault();
        var successor=next.Citizen;
        var partner=Competitor(n,V("partner"));
        bool missing=target!=0&&(partner==null||Lineage(partner.Id).Last()!=target);
        var substitute=missing?options.FirstOrDefault(x=>x.Root==target).Citizen:null;
        bool hearing=ruler!=null&&ruler.NextDay>0&&ruler.NextDay<=Day+1;
        string condition=promise switch{1=>"District circuit",2=>"Travelling archive",_=>"Plain rotation"};
        b.Describe("Crown rotation",$"Rotations {V("turn")}   ·   Partner {partner?.PersonalName??"None"}   ·   Extensions {V("extensions")}\nPromised line {target}   ·   Settlement due {due}   ·   Honoured terms {V("accords")}\n{condition}   ·   Three-house circuits {V("circuits")}   ·   Commitments delivered {V("deliveredTerms")}");
        b.Badge("Three houses in office",V("circuits")>0&&V("accords")>0);
        if(disputed)b.Warn("Houses reject a broken rotation. Renegotiate or make concessions.");
        else if(missing)b.Warn("The representative is unavailable. Seat a substitute or relinquish the turn.");
        void Offer(string id,string name,string detail,int fee,int priority,string? issue,Action action)=>
            b.Offer(id,name,detail,fee,issue,priority,()=>{action();return detail;});
        Offer("pact","Negotiate a rotation pact",$"Make {successor?.PersonalName??"a representative"} deputy. Promise House {successor?.Family} the next term within {limit} days. The charter decides who rules.",
            5,target==0?7:0,successor==null||target>0&&!disputed?"Needs another household and an open negotiation.":null,()=>{
                if(target>0)ClearCircuitPact(n);
                s.Set("priorDeputy",m.Deputy);s.Set("partner",successor!.Id);s.Set("nextHouse",next.Root);s.Set("rotationDay",Day+limit);
                s.Set("reign",ruler!.Sequence);s.Set("houseHolder",ruler.Citizen);s.Set("extensions",0);s.Set("reneged",0);m.Deputy=successor.Id;
            });
        Offer("extend","Extend this reign","Postpone the rotation three days. The pact deadline stays fixed. Two extensions break confidence.",
            0,0,V("extensions")>=2?"Settle the dispute first.":null,()=>{
                n.Leader=ruler! with{NextDay=Math.Max(Day,ruler!.NextDay)+3};s.Add("extensions",1);
            });
        string? live=target==0||disputed?"Negotiate a live pact first.":missing?"Find a new representative first.":
            hearing?"Succession is already scheduled.":Day>=due?"The next hearing will fall after the deadline.":null;
        Offer("convene","Convene the houses","Schedule succession tomorrow. Delivering the promised line earns 8 trust. A different house may contest it.",
            4,due<=Day+2?19:8,live,()=>n.Leader=ruler! with{NextDay=Day+1});
        Offer("redress","Relinquish the disputed turn","Return naming rights to the assembly. Release the representative and forfeit any commissioned work. Authority −6.",
            0,disputed?18:substitute==null?13:0,!disputed&&!missing?"No dispute.":null,()=>{
                s.Set("extensions",0);s.Set("reneged",0);ClearCircuitPact(n);s.Legitimacy=Math.Max(0,s.Legitimacy-6);
            });
        Offer("substitute","Seat a substitute",$"Ask {substitute?.PersonalName??"another elder"} to represent the promised house. Keep the original deadline and terms.",
            2,16,!missing||substitute==null||disputed||due<=Day?"Requires a free elder of the same line before the hearing.":null,()=>{
                if(m.Deputy==V("partner"))m.Deputy=substitute!.Id;
                s.Set("partner",substitute!.Id);RoyalHonour(n,substitute,"Accepted responsibility for an existing rotation pact.");
            });

        string? commission=live??(promise!=0?"A transfer condition is already attached.":null);
        var town=commission==null?VotingTowns(n).MinBy(t=>t.Loyalty):null;
        int wood=6-stage;
        var clerk=commission==null?people.Where(c=>c.Id!=ruler?.Citizen&&c.Id!=partner?.Id&&
            Lineage(c.Id).Last()!=target&&MandateCivilian(c)&&WillSign(c)).MaxBy(c=>c.Age):null;
        Offer("circuit","Commission a district circuit",
            $"Use {wood} capital wood. Keep {town?.Name??"the district"} autonomous until transfer. A kept pact grants 9 local loyalty and +13% roadworks for the incoming term.",
            0,town?.Loyalty<85?13:9,commission??(town==null?"No autonomous district.":
                !CanPayNearby(n.Id,new(){[Resource.Wood]=wood},n.Capital)?"Restore the capital timber supply.":null),()=>{
                SpendNear(n.Id,Resource.Wood,wood,n.Capital);
                s.Set("circuitPromise",1);s.Set("circuitDistrict",town!.Id);
            });
        Offer("archive","Entrust the travelling archive",
            $"Assign the records to {clerk?.PersonalName??"a clerk outside the incoming house"}. Keep the clerk available until transfer for +7 administration and +11% research in the incoming term.",
            5,11,commission??(clerk==null?"Needs a willing adult clerk aged 18+ outside the incoming house.":null),()=>{
                s.Set("circuitPromise",2);s.Set("circuitClerk",clerk!.Id);
            });
        var appointed=Competitor(n,V("circuitClerk"));
        bool risk=promise==1&&MandateTown(n,V("circuitDistrict"))==null||
            promise==2&&(appointed==null||!WillSign(appointed)||!MandateCivilian(appointed));
        if(risk&&!disputed)b.Warn("The pledged district or archivist is unavailable. Withdraw that condition before the handover.");
        Offer("unburden","Release the transfer condition","Withdraw the undertaking without refunding timber or fees. Keep the house and date. Lose 4 authority.",
            0,risk?20:0,promise==0?"No transfer condition.":null,()=>{
                s.Set("circuitPromise",0);s.Set("circuitDistrict",0);s.Set("circuitClerk",0);s.Legitimacy=Math.Max(0,s.Legitimacy-4);
            });
    }
}
