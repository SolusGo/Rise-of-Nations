namespace Sovereign.Core;

public sealed record DucalTitle(int Number,string District,string Steward,bool Chartered,string Custom,bool Vacant);
public sealed record DucalRegister(string Law,string Filing,string? Dispute,DucalTitle[] Titles);

internal static class SeatDuchyRules
{
    internal static bool Invalid(SeatState s)
    {
        int V(string k)=>s.Read(k);
        int count=V("duchies"),rights=V("privileges"),work=V("bridge");
        if(count is <0 or >8||rights is <0 or >4||rights>count||V("inherit")<0||V("contested") is <0 or >1||
           V("inherit")>0&&(count>=8||V("contested")!=0)||V("steward")<0||V("probateDistrict")<0||
           V("witness")<0||V("petitionTerm")<0||V("witness")>0&&(V("inherit")==0||V("witness")==V("steward"))||
           work<0||work>count||V("workDue")<0||V("timber") is <0 or >7||V("suspended")<0||
           work==0&&(V("workDue")!=0||V("timber")!=0)||
           work>0&&(V("workDue")<=0||V("timber")<3||V("freedom"+work)!=1||V("duke"+work)==0))return true;
        int registered=0,charters=0,disputes=0;
        for(int i=1;i<=8;i++)
        {
            int duke=V("duke"+i),county=V("county"+i),right=V("freedom"+i),vacant=V("vacant"+i);
            if(duke<0||county<0||right is <0 or >1||vacant is <0 or >1||V("toll"+i)<0||
               duke>0&&(county==0||i>count)||
               duke==0&&(county!=0||right!=0||vacant!=0||V("toll"+i)!=0))return true;
            if(duke>0)registered++;
            charters+=right;disputes+=vacant;
        }
        // Old, pooled duchies occupy the unregistered slots until surveyed.
        return charters>rights||rights-charters>count-registered||disputes!=V("suspended");
    }
}

public sealed partial class Simulation
{
    private static readonly string[] DucalColumns=["duke","county","freedom","toll","vacant"];
    private static int FreeDucalCharters(SeatState s)
    {
        int rights=s.Read("privileges");
        for(int i=1;i<=s.Read("duchies");i++)rights-=s.Read("freedom"+i);
        return rights;
    }
    private static int DucalHolding(SeatState s,int citizen)
    {
        int count=0;
        for(int i=1;i<=s.Read("duchies");i++)if(s.Read("duke"+i)==citizen)count++;
        return count;
    }
    private static int FindTitle(SeatState s,Func<int,bool> eligible)
    {
        for(int i=1;i<=s.Read("duchies");i++)if(eligible(i))return i;
        return 0;
    }
    private Citizen? Duke(Nation n,int id)=>id!=n.Leader?.Citizen?Competitor(n,id):null;
    private static bool DucalConsent(Citizen c)=>c.Happiness>=35&&c.Hunger<20&&c.Health>=30&&c.Migration==null&&
        c.Court==null&&c.AgentMission==0;
    private static void EndDucalConcession(SeatState s)
    {
        s.Set("bridge",0);s.Set("workDue",0);s.Set("timber",0);
    }
    private static void EndProbate(SeatState s)
    {
        s.Set("inherit",0);s.Set("contested",0);s.Set("steward",0);
        s.Set("witness",0);s.Set("petitionTerm",0);s.Set("probateDistrict",0);
    }
    private void RegisterDuchy(Nation n,Citizen holder,Settlement district,bool privilege,int old=0)
    {
        var s=n.Seat;
        int i=old>0?old:s.Read("duchies")+1;
        if(old==0)
        {
            s.Set("duchies",i);
            if(privilege)s.Add("privileges",1);
        }
        s.Set("duke"+i,holder.Id);s.Set("county"+i,district.Id);s.Set("freedom"+i,privilege?1:0);
        s.Set("vacant"+i,0);s.Set("toll"+i,0);
        Minute(n,"Ducal patent",$"{holder.PersonalName} holds the {(privilege?"chartered":"unified")} estate at {district.Name}.");
    }
    private static void RemoveDuchy(SeatState s,int slot,bool privilege)
    {
        int count=s.Read("duchies");
        if(privilege)s.Add("privileges",-1);
        if(s.Read("vacant"+slot)!=0)s.Add("suspended",-1);
        foreach(string column in DucalColumns)
        {
            if(slot!=count)s.Set(column+slot,s.Read(column+count));
            s.Set(column+count,0);
        }
        if(s.Read("bridge")==slot)EndDucalConcession(s);
        else if(s.Read("bridge")==count)s.Set("bridge",slot);
        s.Set("duchies",count-1);
    }
    private static int DucalTimber(int stage)=>7-stage;
    private static string DucalCharter(int stage)=>stage switch
    {
        0=>"Ford",1=>"Causeway",2=>"Freight bridge",3=>"Bypass",_=>"Transit viaduct"
    };
    private void DuchyDay(Nation n)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        if(V("inherit")>0&&Day>=V("inherit"))
        {
            var steward=Duke(n,V("steward"));
            var deputy=Duke(n,V("witness"));
            var district=MissionStop(n,V("probateDistrict"));
            bool succession=V("petitionTerm")>0&&V("petitionTerm")!=n.Leader?.Sequence;
            bool missing=district==null&&V("probateDistrict")>0;
            bool signed=deputy!=null&&DucalConsent(deputy);
            if(missing||(steward==null&&V("steward")!=0||succession)&&!signed)
            {
                s.Set("inherit",0);s.Set("contested",1);s.Set("witness",0);
                Minute(n,"Disputed inheritance",missing?"The district is outside local control.":
                    succession?"A change of ruler defeated an unwitnessed claim.":"The steward left no available witness.",-4);
            }
            else
            {
                var heir=steward??deputy;
                if(district!=null&&heir!=null)RegisterDuchy(n,heir,district,false);
                else s.Add("duchies",1); // a pre-register probate
                EndProbate(s);
                if(steward==null&&heir!=null||succession)s.Add("rescued",1);
                Minute(n,"Inheritance",district==null?"The archived claim brought a duchy into the union.":
                    $"{heir!.PersonalName} presented the title at {district.Name}.");
                RoyalHonour(n,heir,"Witnessed the inheritance of a duchy.");
            }
        }
        for(int i=1;i<=V("duchies");i++)
        {
            if(V("duke"+i)==0)continue;
            var holder=Duke(n,V("duke"+i));
            var town=MissionStop(n,V("county"+i));
            bool suspended=V("vacant"+i)!=0;
            if((holder==null||town==null)==suspended)continue;
            s.Set("vacant"+i,suspended?0:1);s.Add("suspended",suspended?-1:1);
            if(suspended)Minute(n,"Estate restored",$"{holder!.PersonalName} resumed duties in {town!.Name}.");
            else Minute(n,"Estate suspended",town==null?"The union lost access to a district.":$"{town.Name} needs a new steward.");
        }
        int work=V("bridge");
        if(work!=0&&Day>V("workDue"))
        {
            var town=MissionStop(n,V("county"+work));
            if(town!=null)MandateLoyalty(town,-6);
            RoyalMood(Duke(n,V("duke"+work)),-4);
            EndDucalConcession(s);s.Add("failedWorks",1);
            Minute(n,"Privilege retained","The timber never reached the district. The charter and its tax concession stand.",-4);
        }
    }

    public DucalRegister DuchyRoll(int nation)
    {
        var n=State.Nations[nation];var s=n.Seat;
        int V(string k)=>s.Read(k);
        var titles=new List<DucalTitle>(8);
        int pooled=FreeDucalCharters(s);
        for(int i=1;i<=V("duchies");i++)
        {
            int owner=V("duke"+i);
            string place=owner==0?"Unsurveyed":MissionStop(n,V("county"+i))?.Name??"Outside local control";
            string holder=owner==0?"Archived title":Duke(n,owner)?.PersonalName??"Office vacant";
            string duty=V("bridge")==i?$"{V("timber")} wood due day {V("workDue")}":
                V("toll"+i)>Day?$"Customs reopen day {V("toll"+i)}":"";
            titles.Add(new(i,place,holder,owner==0?pooled-- > 0:V("freedom"+i)>0,duty,V("vacant"+i)!=0));
        }
        string law=$"{Policy(n.Id).Government.LeaderTitle} · {Policy(n.Id).Government.Succession} · {V("customs")} gold collected";
        string filing=V("inherit")==0?"No pending probate":
            $"Probate day {V("inherit")} · {Duke(n,V("steward"))?.PersonalName??"Steward absent"} · witness {Duke(n,V("witness"))?.PersonalName??"none"}";
        string? dispute=V("contested")!=0?"Settle the displaced claim or waive it.":V("suspended")>0?
            "A suspended estate grants no hauling bonus. Restore its office or release it.":null;
        return new(law,filing,dispute,titles.ToArray());
    }

    private void DuchyCourt(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int v)=>s.Set(k,v);
        void Leg(int amount)=>s.Legitimacy=Math.Clamp(s.Legitimacy+amount,0,100);
        void Decision(string id,string label,string detail,int price,int priority,Action action,string? reason=null)=>
            b.Offer(id,label,detail,price,reason,priority,()=>{action();return detail;});

        int stage=RoyalStage(n),days=7-stage,duchies=V("duchies"),rights=V("privileges");
        int pending=V("inherit"),work=V("bridge");
        bool dispute=V("contested")>0;
        var towns=VotingTowns(n).OrderBy(t=>t.Loyalty).ThenBy(t=>t.Id).Take(4).ToArray();
        var town=MissionStop(n,V("surveyTown"))??towns.FirstOrDefault();
        var committee=Trials(n).Where(c=>c.Id!=n.Leader?.Citizen&&DucalConsent(c))
            .OrderBy(c=>DucalHolding(s,c.Id)).ThenByDescending(c=>c.Happiness).ThenBy(c=>c.Id).ToArray();
        var steward=committee.FirstOrDefault(c=>c.Id!=V("steward")&&c.Id!=V("witness"))??committee.FirstOrDefault();
        var probate=Duke(n,V("steward"));
        var witness=committee.FirstOrDefault(c=>c.Id!=V("steward")&&(probate==null||!CommonHouse(c,probate)));
        var district=MissionStop(n,V("probateDistrict"))??town;
        string? require=town==null?"Needs a free district.":steward==null?"Needs a willing, healthy steward.":null;
        string? crisis=dispute?"Contested inheritance. Arbitrate with the estates or abandon the claim.":
            V("suspended")>0?"A suspended estate needs an heir, a replacement steward or release.":
            rights>2?"The estates oppose taxation. Buy back privileges or negotiate district works.":null;
        string workLine=work!=0?$"Duchy {work} · {V("timber")} wood due day {V("workDue")}":
            $"{DucalCharter(stage)} · offer {DucalTimber(stage)} wood in return for a charter";
        b.Describe("Ducal union",$"Duchies {duchies}/8 · Charters {rights}/4 · Suspended {V("suspended")}\n"+
            $"Next district {town?.Name??"None"} · Probate {days} days · {workLine}\n"+
            $"Authority {s.Legitimacy}   ·   Trust {s.Trust}   ·   {n.Leader?.Name??"Vacant"}");
        b.Badge("United lands",duchies>=4&&rights==0&&!dispute&&V("suspended")==0);
        if(crisis!=null)b.Warn(crisis);

        Decision("entail","Arrange inheritance",$"{steward?.PersonalName??"A steward"} files a claim in {town?.Name??"a district"} for {days} days. A witness protects against a succession or missing steward.",9,
            duchies<4?7:0,()=>{
                Set("inherit",Day+days);Set("steward",steward!.Id);Set("probateDistrict",town!.Id);
                Set("petitionTerm",n.Leader!.Sequence);Set("surveyTown",0);
            },require??(pending>0||dispute||duchies>=8?"Needs an open claim and fewer than eight duchies.":null));
        Decision("witness","Countersign the entail",$"{witness?.PersonalName??"A second household"} may present the title if the original steward becomes unavailable. A second seal also protects the filing through a change of ruler.",2,8,()=>{
            Set("witness",witness!.Id);
        },pending==0?"No pending inheritance.":witness==null?"Needs another household.":Duke(n,V("witness"))!=null?"Already signed.":null);
        Decision("grant","Recognise local privileges",$"Admit {steward?.PersonalName??"a steward"} in {town?.Name??"a district"} now. Local loyalty +4, hauling +2.5%, tax discontent +4% until renegotiated.",1,
            duchies==0?8:duchies<4&&pending==0&&n.Treasury<s.Reserve+9?5:0,()=>{
                RegisterDuchy(n,steward!,town!,true);MandateLoyalty(town!,4);Set("surveyTown",0);
            },require??(rights>=4||duchies+(pending>0||dispute?1:0)>=8?"No available franchise.":null));
        Decision("mediate","Arbitrate a disputed inheritance",$"Recognise the claim in {district?.Name??"the district"} under {steward?.PersonalName??"a steward"}. The estate keeps one local privilege.",3,19,()=>{
            RegisterDuchy(n,steward!,district!,true);EndProbate(s);
        },!dispute||rights>=4||duchies>=8||district==null||steward==null?"Needs a disputed claim, an eligible steward, a free district and an open charter.":null);

        int unmapped=FindTitle(s,i=>V("duke"+i)==0);
        int charter=FindTitle(s,i=>V("freedom"+i)>0&&i!=work);
        if(charter==0&&FreeDucalCharters(s)>0)charter=unmapped;
        if(unmapped>0)
            Decision("survey","Survey an archived estate",$"Register duchy {unmapped} at {town?.Name??"a district"} under {steward?.PersonalName??"a steward"}. No change in ownership totals or tax rates.",0,9,()=>{
                RegisterDuchy(n,steward!,town!,FreeDucalCharters(s)>0,unmapped);
            },require);
        foreach(var t in towns.Where(t=>t!=town))
            Decision("seat"+t.Id,"Survey "+t.Name,"Direct the next inheritance or immediate accession here. No title changes hands today.",0,0,()=>Set("surveyTown",t.Id));

        void RemoveRight(int slot)
        {
            Set("freedom"+slot,0);s.Add("privileges",-1);
        }
        Decision("buy","Buy back a charter",$"End the tax concession on duchy {charter} immediately. An open works contract must be finished or withdrawn first.",13,
            rights>2?12:4,()=>RemoveRight(charter),charter==0?"No uncommitted privilege.":null);
        Decision("waive","Release the estate",dispute?"Abandon the disputed claim. Lose 4 authority.":
            $"Return autonomous duchy {charter} to the estates. Lose 4 authority and its hauling bonus.",0,
            dispute?13:rights>2&&work==0?2:0,()=>{
                if(dispute)EndProbate(s);else RemoveDuchy(s,charter,true);Leg(-4);
            },!dispute&&charter==0?"No disputed claim or uncommitted privilege.":null);

        int compact=FindTitle(s,i=>V("freedom"+i)==1&&V("vacant"+i)==0&&Duke(n,V("duke"+i))!=null&&MissionStop(n,V("county"+i))!=null);
        int timber=DucalTimber(stage);
        var stop=MissionStop(n,V("county"+compact));
        bool supplied=stop!=null&&CanPayNearby(n.Id,new(){[Resource.Wood]=timber},stop.Center);
        Decision("compact","Offer district works",$"{DucalCharter(stage)} in {stop?.Name??"a chartered district"}. Deliver {timber} wood there within 3 days in exchange for a privilege. A missed delivery costs 4 trust, 6 loyalty and 4 happiness.",0,
            supplied?13:0,()=>{Set("bridge",compact);Set("workDue",Day+3);Set("timber",timber);},
            work>0||compact==0?"Needs a chartered district with a steward and no works in progress.":null);
        var destination=MissionStop(n,V("county"+work));
        var clerk=Duke(n,V("duke"+work));
        bool ready=work>0&&destination!=null&&clerk!=null&&CanPayNearby(n.Id,new(){[Resource.Wood]=V("timber")},destination.Center);
        Decision("deliver","Complete the district works",$"Use {V("timber")} wood near {destination?.Name??"the works"}. Remove its tax concession and gain 6 local loyalty. The steward gains 4 happiness.",0,23,()=>{
            SpendNear(n.Id,Resource.Wood,V("timber"),destination!.Center);RemoveRight(work);
            MandateLoyalty(destination,6);RoyalMood(clerk,4);EndDucalConcession(s);s.Add("works",1);
            RoyalHonour(n,clerk,$"Negotiated the return of a privilege in {destination.Name}.");
        },!ready||Day>V("workDue")?"Requires a timely contract, local timber and an available steward.":null);
        Decision("cancelWorks","Withdraw the works offer","Keep the privilege. Lose 4 authority and avoid a late delivery.",0,
            Day>=V("workDue")?16:0,()=>{Leg(-4);EndDucalConcession(s);},work==0||Day>V("workDue")?"No active contract.":null);

        int vacancy=FindTitle(s,i=>V("vacant"+i)>0);
        if(vacancy>0)
        {
            int previous=V("duke"+vacancy);
            var districtSeat=MissionStop(n,V("county"+vacancy));
            var child=committee.FirstOrDefault(c=>c.Parent==previous);
            var substitute=committee.FirstOrDefault(c=>c.Id!=previous);
            void Replace(Citizen successor,bool inherited)
            {
                Set("duke"+vacancy,successor.Id);Set("vacant"+vacancy,0);s.Add("suspended",-1);
                MandateLoyalty(districtSeat!,inherited?6:-3);RoyalMood(successor,inherited?4:1);
                if(inherited)s.Add("lines",1);
                RoyalHonour(n,successor,$"Succeeded to the estate at {districtSeat!.Name}.");
            }
            Decision("descendant","Confirm a direct heir",$"{child?.PersonalName??"A willing adult child"} succeeds to duchy {vacancy}. Local loyalty +6 and personal happiness +4.",0,22,()=>{
                Replace(child!,true);
            },districtSeat==null||child==null?"Requires local control and an available adult child of the steward.":null);
            Decision("replace","Appoint a caretaker",$"{substitute?.PersonalName??"A willing steward"} takes charge of duchy {vacancy}. Local loyalty −3, caretaker happiness +1.",2,17,()=>{
                Replace(substitute!,false);
            },districtSeat==null||substitute==null?"A free district and a willing new steward are required.":null);
            Decision("releaseTitle","Relinquish the title",$"Remove duchy {vacancy}, its tax rights and any attached works. Lose 5 authority. The settlement remains with its present owner.",0,12,()=>{
                RemoveDuchy(s,vacancy,V("freedom"+vacancy)>0);Leg(-5);
            });
        }

        int payer=FindTitle(s,i=>V("freedom"+i)==0&&V("vacant"+i)==0&&V("toll"+i)<=Day&&
            Duke(n,V("duke"+i)) is {Wealth:>=5}&&MissionStop(n,V("county"+i))!=null);
        var merchant=Duke(n,V("duke"+payer));
        var gate=MissionStop(n,V("county"+payer));
        Decision("customs","Collect customs",$"Transfer 2 gold from {merchant?.PersonalName??"a steward"} to the treasury. Personal happiness −3 and local loyalty −2. The title is exempt for eight days.",0,
            n.Treasury<s.Reserve&&gate?.Loyalty>=65&&merchant?.Happiness>=60?3:0,()=>{
                merchant!.Wealth-=2;n.SetTreasury(n.Treasury+2);Set("toll"+payer,Day+8);
                s.Add("customs",2);MandateLoyalty(gate!,-2);RoyalMood(merchant,-3);
            },payer==0?"Needs a unified estate with a steward holding at least 5 gold, outside the exemption period.":null);
    }
}
