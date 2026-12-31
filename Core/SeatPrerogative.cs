using E=Sovereign.Core.NationEffect;

namespace Sovereign.Core;

// Existing crowns have no supplementary clauses, issuer or petitions. Honour
// those records without inventing a new debtor, recipient or past payment.
internal static class SeatPrerogativeRules
{
    internal static void Validate(SeatState s,int day)
    {
        int V(string key)=>s.Read(key);
        bool invalid;
        if(s.Number==5)
        {
            int bill=V("bill"),supply=V("supply"),rider=V("rider"),fund=V("supplyFund");
            bool open=bill!=0||supply!=0;
            invalid=V("powers") is <0 or >3 || V("rights") is <0 or >3 || bill is <0 or >2 ||
                V("close")<0 || V("close")>day+5 || supply<0 || supply>day+6 || supply!=0&&bill!=0 ||
                rider is <0 or >2 || rider!=0&&!open || V("refusal") is <0 or >1 ||
                V("billTerm")<0 || V("billTerm")>0&&bill==0 || V("bench")<0 ||
                V("bench")>0&&(bill==0||V("bench")==V("sponsor")) ||
                V("carried") is <0 or >1 || V("carried")>0&&bill==0 ||
                V("floorScore") is <0 or >100 || V("lastDivision")<0||V("lastDivision")>day ||
                V("resolution") is <0 or >4 ||
                (rider==2 ? V("grantee1")<=0||V("grantee2")<=0||V("grantee1")==V("grantee2")||
                    fund is not (0 or 2 or 4)||bill!=0&&fund!=4||V("paidGrants")!=(4-fund)/2 :
                    fund!=0||V("paidGrants")!=0||V("grantee1")!=0||V("grantee2")!=0);
        }
        else
        {
            int edict=V("edict"),due=V("petitionDue"),strike=V("resistance");
            invalid=edict is <0 or >2 || V("expires")<0 || V("expires")>day+7 ||
                V("opposition")<0 || V("paidDecree")<0 || V("paidDecree")>V("issued") ||
                V("orderTerm")<0 || V("orderTerm")!=0&&edict==0 || V("sealNeeded") is <0 or >1 ||
                V("sealNeeded")!=0&&(edict==0||V("orderTerm")==0) ||
                V("detail") is <0 or >3 || V("detail")!=0&&edict==0 ||
                V("detail")==1&&edict!=1 || V("detail")>1&&edict!=2 ||
                V("detail")!=0&&V("target")<=0 || V("detail")==0&&V("target")!=0 ||
                V("petitionName")<0 || due<0 || due>day+6 || strike is <0 or >1 ||
                due>0&&strike!=0 || (due>0||strike>0)&&V("opposition")<6 ||
                V("petitionName")>0&&due==0&&strike==0 || V("latestOrder")<0 || V("latestOrder")>day;
        }
        if(invalid)throw new InvalidDataException($"Invalid royal proceedings for charter {s.Number:000}.");
    }
}

public sealed partial class NationPolicy
{
    private static void PrerogativeEffects(SeatState s,Action<E,float> change)
    {
        if(s.Number==5)
        {
            change(E.Influence,.03f*s.Read("powers"));
            change(E.TaxDiscontent,-.03f*s.Read("rights"));
            if(s.Read("supply")>0)change(E.CivicBuilding,.10f);
            return;
        }
        if(s.Read("edict")!=0&&s.Read("sealNeeded")==0&&s.Read("resistance")==0)
            change(s.Read("edict")==1?E.Construction:E.Training,.18f);
        if(s.Read("resistance")>0)change(E.Influence,-.08f);
        change(E.Happiness,-s.Read("opposition"));
    }
}

public sealed partial class Simulation
{
    private void PrerogativeBoard(Nation n,SeatBoard b)
    {
        if(n.Seat.Number==5)SupplyBoard(n,b);
        else DecreeBoard(n,b);
    }
    private void PrerogativeDay(Nation n)
    {
        if(n.Seat.Number==5)SupplyReview(n);
        else DecreeReview(n);
    }

    private void ClosePrerogative(Nation n)
    {
        var s=n.Seat;
        if(s.Number==5)
        {
            int unspent=s.Read("supplyFund");
            if(unspent>0)ReturnSupplyFund(n);
            if(s.Read("supply")>0&&(s.Read("rider")==1||unspent>0))
                Minute(n,"Unfinished appropriation","The outgoing crown ended a ratified undertaking before discharge.",-4);
            else if(s.Read("bill")>0)Minute(n,"Prorogation","The charter change closed the pending supply bill.");
        }
        else if(s.Read("resistance")!=0||s.Read("petitionDue")!=0)
        {
            RoyalMood(Competitor(n,s.Read("petitionName")),-3);
            Minute(n,"Unanswered petition","The old decree book closed without hearing the remonstrance.",-4);
        }
        else if(s.Read("edict")>0)Minute(n,"Decree withdrawn","The old crown relinquished the order before completion.");
    }

    private static void RoyalAuthority(SeatState s,int amount)=>s.Legitimacy=Math.Clamp(s.Legitimacy+amount,0,100);
    private static void RoyalTrust(SeatState s,int amount)=>s.Trust=Math.Clamp(s.Trust+amount,0,100);
    private static string CourtPeriod(int stage,bool ages)=>stage switch
    {
        0=>"Early",1=>"Middle",2=>ages?"Industrial":"Timeless",3=>"Modern",_=>"Future"
    };

    private Citizen? ParliamentaryMember(Nation n,int citizen)=>
        Competitor(n,citizen) is {} c&&c.Id!=n.Leader?.Citizen?c:null;
    private static bool HouseImpasse(SeatState s)=>s.Read("powers")>s.Read("rights")+1;
    private static bool BillTransferred(Nation n)=>n.Seat.Read("billTerm")>0&&n.Seat.Read("billTerm")!=n.Leader?.Sequence;
    private int ParliamentarySupport(Nation n)
    {
        var s=n.Seat;
        int rider=s.Read("bill")==0?0:s.Read("rider") switch {1=>10,2=>14,_=>0};
        int bench=ParliamentaryMember(n,s.Read("bench")) is {} c&&c.Happiness>=40?6:0;
        return Math.Clamp(BallotSupport(n)+5*(s.Read("rights")-s.Read("powers"))+rider+bench,0,100);
    }
    private static void ClearHouseBill(SeatState s)
    {
        s.Set("bill",0);s.Set("close",0);s.Set("billTerm",0);s.Set("bench",0);s.Set("carried",0);
    }
    private static void ClearSupplyClause(SeatState s)
    {
        s.Set("rider",0);s.Set("grantee1",0);s.Set("grantee2",0);s.Set("paidGrants",0);s.Set("supplyFund",0);
    }
    private void ReturnSupplyFund(Nation n)
    {
        var s=n.Seat;
        int remaining=s.Read("supplyFund");
        if(remaining==0)return;
        s.Set("supplyFund",0);n.SetTreasury(n.Treasury+remaining);
        Minute(n,"Unspent supply",$"{remaining} unspent gold returned to the treasury. Delivered grants remain with the recipients.");
    }
    private void SupplyDivision(Nation n,int result)
    {
        var s=n.Seat;
        s.Set("floorScore",ParliamentarySupport(n));s.Set("lastDivision",Day);s.Set("resolution",result);
    }
    private void SupplyDefeat(Nation n,string reason)
    {
        var s=n.Seat;
        SupplyDivision(n,4);
        ReturnSupplyFund(n);ClearHouseBill(s);ClearSupplyClause(s);
        s.Set("refusal",1);s.Set("supply",0);s.Add("defeats",1);
        RoyalMood(Competitor(n,s.Read("sponsor")),-5);
        Minute(n,"Supply defeated",reason,-4);
    }
    private void SupplyReview(Nation n)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        if(V("bill")>0&&Day>V("close"))
        {
            SupplyDefeat(n,"The four-day vote closed without assent.");
            return;
        }
        if(V("supply")==0)return;
        if(Day>=V("supply"))
        {
            if(V("supplyFund")>0){SupplyDefeat(n,"The promised household grants were not delivered before the appropriation expired.");return;}
            if(V("rider")!=0)
            {
                s.Add("undertakings",1);RoyalAuthority(s,3);
                Minute(n,"Supply discharged",V("rider")==1?"The crown observed the tax ceiling.":"Both households received their grants.",3);
            }
            s.Set("supply",0);ClearSupplyClause(s);
        }
        else if(V("rider")==1&&n.Tax>.12f)
            SupplyDefeat(n,"Tax rose above 12% while the undertaking was in force. The Commons cut off supply.");
    }

    private void SupplyBoard(Nation n,SeatBoard board)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Offer(string id,string name,string detail,int price,int priority,Action action,string? reason=null)=>
            board.Offer(id,name,detail,price,reason,priority,()=>{action();return detail;});
        int stage=RoyalStage(n),threshold=56-3*stage,support=ParliamentarySupport(n),bill=V("bill");
        bool introduced=bill!=0,impasse=HouseImpasse(s),defeated=V("refusal")!=0,transferred=BillTransferred(n);
        bool active=V("supply")>Day;
        int powers=V("powers"),rights=V("rights"),clause=V("rider"),paid=V("paidGrants");
        bool close=introduced&&Day>=V("close");
        var people=Trials(n).Where(c=>c.Id!=n.Leader?.Citizen).ToArray();
        var sponsor=ParliamentaryMember(n,V("sponsor"));
        var presenter=people.FirstOrDefault(c=>c.Id!=V("sponsor")&&c.Id!=V("bench"))??people.FirstOrDefault();
        var witness=people.Where(c=>c.Id!=V("sponsor")&&c.Happiness>=40&&
            (sponsor==null||!CommonHouse(sponsor,c))).OrderByDescending(c=>sponsor!=null&&Interest(c)!=Interest(sponsor))
            .ThenByDescending(c=>c.Happiness).FirstOrDefault();
        var households=people.Where(c=>c.Id!=V("sponsor")&&MandateCivilian(c))
            .OrderBy(c=>c.Wealth).ThenBy(c=>c.Id).DistinctBy(HouseholdAccount).ToArray();
        var one=Competitor(n,V("grantee1"));var two=Competitor(n,V("grantee2"));
        var current=paid==0?one:two;
        var other=paid==0?two:one;
        bool eligible=current!=null&&current.Id!=n.Leader?.Citizen&&MandateCivilian(current)&&
            (other==null||!CommonHouse(current,other));
        var substitute=households.FirstOrDefault(c=>c.Id!=V("grantee1")&&c.Id!=V("grantee2")&&(other==null||!CommonHouse(other,c)));
        string? problem=!introduced?"Lay a bill first.":Day>V("close")?"The order paper has closed.":null;
        string? amend=problem??(clause!=0?"One binding condition per bill.":null);
        int shortfall=threshold-support;
        bool valid=sponsor!=null&&!transferred;
        bool lowTrust=s.Trust<45||s.Legitimacy<50;
        bool schedule=V("assents")==0||lowTrust||Day>=V("lastDivision")+12;
        bool pledge=active&&V("supplyFund")>0;
        string condition=clause switch{1=>"12% tax ceiling",2=>$"{V("supplyFund")} gold held · {paid}/2 grants paid",_=>"No condition"};
        board.Describe("Royal assent",$"Reserved powers {powers}/3 · Parliamentary guarantees {rights}/3 · Assents {V("assents")}\n"+
            $"Commons {support}/{threshold} · {(introduced?$"Vote by day {V("close")}":active?$"Supply expires day {V("supply")}":"No pending bill")} · {condition}\n"+
            $"Authority {s.Legitimacy} · Trust {s.Trust} · {n.Leader?.Name??"Vacant"} · {CourtPeriod(stage,HasAges)}");
        board.Badge("Settlement of powers",rights>=3&&powers==1);
        if(impasse)board.Warn("Parliament refuses supply. Return a power or guarantee parliamentary time.");
        else if(defeated)board.Warn("Supply defeated. Call a confidence debate to reopen the Commons.");
        else if(introduced&&!valid)board.Warn("This bill needs a fresh sponsor or confirmation from the incoming crown.");
        else if(pledge&&V("supply")-Day<=2-paid)board.Warn("Vote of confidence at risk. Disburse the remaining grants before expiry.");

        Offer("reserve","Reserve royal assent","Take a power for 3% influence. Lose 4 trust and five points in the Commons.",0,
            powers==0&&!introduced&&!defeated&&!pledge?6:0,()=>{s.Add("powers",1);RoyalTrust(s,-4);},powers>=3?"All powers reserved.":null);
        Offer("rights","Guarantee parliamentary time","Tax discontent −3%, Commons support +5. Prevent an impasse by balancing reserved powers.",10,
            introduced&&shortfall>0&&shortfall<=5&&!close?12:7,()=>s.Add("rights",1),rights>=3?"Powers codified.":null);
        Offer("return","Return a power","Give up 3% influence to gain 7 trust and five points in the Commons.",0,
            impasse?25:introduced&&shortfall>0&&!close?8:0,()=>{s.Add("powers",-1);RoyalTrust(s,7);},powers==0?"No reserved powers.":null);
        Offer("table","Lay the supply bill",$"{presenter?.PersonalName??"A member"} sponsors a four-day vote for civic works. Approval, trust and authority all count.",3,
            schedule&&n.Treasury>=s.Reserve+5&&support+14>=threshold?5:0,()=>{
                Set("bill",1);Set("sponsor",presenter!.Id);Set("close",Day+4);Set("billTerm",n.Leader!.Sequence);
            },introduced||impasse||defeated||presenter==null||V("supply")!=0?"Needs a sponsor, confidence and an open supply year.":null);

        Offer("carry","Reintroduce the bill",$"{presenter?.PersonalName??"Another member"} takes responsibility under the current sovereign. Lose two authority. Extend the vote by one day.",0,24,()=>{
            Set("sponsor",presenter!.Id);Set("billTerm",n.Leader!.Sequence);Set("carried",1);
            Set("close",V("close")+1);Set("bench",0);RoyalAuthority(s,-2);
        },problem??(valid||V("carried")!=0||presenter==null?"Requires a change of ruler or missing sponsor. Once per bill.":null));
        Offer("bench","Seek a second signature",$"{witness?.PersonalName??"Another household"} offers six points while available with at least 40 happiness. Cede two authority.",0,
            !close&&shortfall>0&&shortfall<=6?16:0,()=>{
                Set("bench",witness!.Id);RoyalAuthority(s,-2);RoyalHonour(n,witness,"Countersigned a supply bill.");
            },problem??(!valid||witness==null||V("bench")!=0?"Needs a sponsor and a willing second household. Once per bill.":null));
        Offer("ceiling","Offer a tax ceiling","Gain ten points. Assent lowers tax to at most 12%. Raising it during the six days cuts off supply and forces a confidence debate.",0,
            !close&&shortfall>0&&shortfall<=10&&n.Tax<=.12f?15:0,()=>Set("rider",1),amend);
        string pair=households.Length>=2?$"{households[0].PersonalName} and {households[1].PersonalName}":"two civilian households";
        Offer("purse","Endow a household fund",$"Set aside 4 gold for {pair}. Gain 14 points. Pay each 2 gold before supply expires. Unspent gold returns if the bill falls.",4,
            !close&&shortfall>0&&shortfall<=14&&n.Treasury>=s.Reserve+6?13:0,()=>{
                Set("rider",2);Set("grantee1",households[0].Id);Set("grantee2",households[1].Id);Set("supplyFund",4);
            },amend??(households.Length<2?"Needs two different civilian households besides the sponsor.":null));

        Offer("assent","Sign the appropriation","Authorise six days of civic works at +10%. Gain five trust and recognise the sponsor."+
            (clause==1?" Reduce tax to 12% if higher.":clause==2?" Both grants become due.":""),2,28,()=>{
                SupplyDivision(n,1);ClearHouseBill(s);s.Add("assents",1);Set("supply",Day+6);RoyalTrust(s,5);
                if(clause==1&&n.Tax>.12f)SetTax(n.Id,.12f);
                RoyalHonour(n,sponsor,"Secured parliamentary supply.");
            },problem??(!valid?"Reintroduce this bill under the present ruler and sponsor.":impasse?"Resolve the impasse.":
                shortfall>0?$"Short by {shortfall} points. Seek a signature, add a condition or guarantee parliamentary time.":null));
        Offer("veto","Withhold royal assent","Spend one reserved power to cancel the vote. Regain 5 authority, lose 6 trust and return unspent gold.",0,close?18:0,()=>{
            SupplyDivision(n,2);ClearHouseBill(s);ReturnSupplyFund(n);ClearSupplyClause(s);s.Add("powers",-1);
            RoyalAuthority(s,5);RoyalTrust(s,-6);RoyalMood(sponsor,-3);s.Add("vetoes",1);
        },problem??(powers==0?"Requires a reserved power.":null));
        Offer("confidence","Call a confidence debate","Reopen supply at the cost of five authority.",0,23,
            ()=>{Set("refusal",0);RoyalAuthority(s,-5);},defeated?null:"No defeated bill.");

        if(pledge)
        {
            Offer("disburse","Release the next grant",$"Pay {current?.PersonalName??"the recipient"} 2 gold from the fund. Happiness +4 and Labour support +2. No further treasury debit.",0,31,()=>{
                current!.Wealth+=2;RoyalMood(current,4);s.Add("paidGrants",1);s.Add("supplyFund",-2);
                MandateRelation(s,(int)PoliticalInterest.Labour,2);s.Add("grants",1);
            },eligible?null:"Replace the missing or no longer independent recipient before release.");
            Offer("reassign","Transfer the unpaid grant",$"{substitute?.PersonalName??"Another civilian"} inherits the unpaid share. Publish an amendment for two authority.",0,30,()=>{
                Set("grantee"+(paid+1),substitute!.Id);RoyalAuthority(s,-2);
            },eligible||substitute==null?"Requires an ineligible recipient and a different available household.":null);
        }
    }
}
