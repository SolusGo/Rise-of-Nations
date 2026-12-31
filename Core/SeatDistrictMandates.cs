using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void DistrictMandates(Nation n,SeatBoard b,int age)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Offer(string key,string title,string detail,int cost,int rank,string? reason,Action act)=>
            b.Offer(key,title,detail,cost,reason,rank,()=>{act();return detail;});
        switch(s.Number)
        {
            case 46:
            {
                var ranger=RepublicVolunteers(n).Where(p=>State.Buildings.GetValueOrDefault(p.Workplace)?.Kind==B.LumberCamp)
                    .OrderBy(p=>p.Wealth).FirstOrDefault();
                Offer("ranger","Compensate a woodland worker",$"Pay {ranger?.PersonalName??"a forester"} three gold for the loss of production during protection. Gain five timber worker support and six personal happiness once per referendum.",3,9,
                    V("reserveDays")==0||V("budget")==0||V("compensation")>0||ranger==null?"Requires a funded reserve and a willing lumber worker. Once per pledge.":null,()=>{
                        Set("compensation",ranger!.Id);ranger.Wealth+=3;RoyalMood(ranger,6);
                        CollectiveSide(s,Interest(ranger),5);s.Add("rangers",1);
                    });
                break;
            }
            case 47:
            {
                var tenant=Trials(n).Where(p=>CareReceiver(n,p)&&p.Home==0).MinBy(p=>p.Wealth);
                var home=tenant==null?null:CommerceHosts(n).Where(x=>x.Kind==B.House&&Residents(x.Id)<Capacity(x)&&CanCommute(n.Id,tenant.Position,x))
                    .MinBy(x=>x.Position.DistanceTo(tenant.Position));
                Offer("place","Redeem a housing safeguard",$"Use one safeguard to place {tenant?.PersonalName??"the poorest applicant"} in house #{home?.Id??0}. The next census still checks the whole nation.",1,15,
                    V("compact")==0||V("fund")==0||home==null?"A funded compact, unhoused applicant and reachable bed are required.":null,()=>{
                        ChangeResidence(tenant!,home!);s.Add("fund",-1);Set("tenant",tenant!.Id);Set("residence",home!.Id);s.Add("placements",1);
                    });
                break;
            }
            case 48:
            {
                var rep=RepublicCitizen(n,V("delegate"));
                var member=rep==null?null:RepublicVolunteers(n).Where(p=>p.Id!=rep.Id&&p.Workplace==V("works")&&p.WorkOrder!=WorkerOrder.Build)
                    .MaxBy(p=>p.Happiness);
                Offer("relieve","Elect a relief delegate",$"{member?.PersonalName??"A co-worker"} may complete the term for a fatigued delegate. Retain the original renewal date and dividend limit. The retiring member recovers 12 fatigue.",1,13,
                    member==null||rep is not {Fatigue:>=24}||rep.Workplace!=V("works")||CollectiveSite(n,V("works"))==null||
                    V("reliefTerm")==V("terms")?"Requires a tired delegate and willing colleague in the same enterprise. One change per term.":null,()=>{
                        Set("retiree",rep!.Id);Set("delegate",member!.Id);Set("reliefTerm",V("terms"));rep.Fatigue-=12;
                    });
                break;
            }
            case 49:
            {
                var ship=State.Vessels.GetValueOrDefault(V("flag"));
                var sailor=ship!=null&&ship.Health>0&&ship.Nation==n.Id?LivingCrew(ship).Where(p=>p.Health<90).MinBy(p=>p.Health):null;
                Offer("surgeon","Pay the ship’s surgeon",$"Use two prize coins to treat {sailor?.PersonalName??"a wounded crew member"} for {8+age} health. This reduces the next distribution.",0,16,
                    V("purse")<2||sailor==null||V("commission")<Day?"Requires an active commission, a wounded crew member and two prize coins.":null,()=>{
                        s.Add("purse",-2);s.Add("surgery",2);Set("patient",sailor!.Id);sailor.Health=Math.Min(100,sailor.Health+8+age);
                    });
                break;
            }
            case 50:
            {
                var host=CollectiveTown(n,V("settlement"));
                var worker=host==null?null:RepublicVolunteers(n).Where(p=>CollectiveSite(n,p.Workplace) is {} site&&site.Settlement==host.Id&&
                    p.Position.DistanceTo(host.Center)<=28+6*age).MinBy(p=>p.Wealth);
                Offer("homestead","Award a frontier homestead",$"Commit a spare grant and three gold to {worker?.PersonalName??"a local worker"}. Add six district loyalty without counting an extra resident or job.",3,10,
                    V("grants")==0||host==null||host.Capital||worker==null||V("settler")==worker.Id?"Requires an unused grant and a different worker at a local enterprise.":null,()=>{
                        s.Add("grants",-1);Set("settler",worker!.Id);worker.Wealth+=3;MandateLoyalty(host!,6);s.Add("awards",1);
                    });
                break;
            }
            case 51:
            {
                int links=V("relay");
                Offer("prepay","Prepay the next network bill",$"Reserve {links} gold for up to {links} relay links on day {Day+4-Day%4}. Retiring a link forfeits its share. New links still need payment.",links,Day%4==3&&V("returns")>0?15:0,
                    links==0||V("prepaid")>0?"Requires a connected network without advance payment.":null,()=>Set("prepaid",links));
                break;
            }
            case 52:
            {
                var advocate=RepublicVolunteers(n).FirstOrDefault(p=>V("bill")!=0&&Interest(p)==SeatLaw.Book[V("bill")].Supporter);
                Offer("extend","Apply for more signature time",$"{advocate?.PersonalName??"A supporting resident"} carries the register for two extra days at a cost of six fatigue. This does not add signatures or raise the four-hearing limit.",1,
                    V("deadline")<=Day+1?12:0,V("bill")==0||V("canvass")==0||V("canvass")>=4||V("extension")!=0||advocate==null?
                    "Hold a hearing and find a volunteer in the supporting caucus. Once per petition.":null,()=>{
                        bool represented=V("sponsorDay")==V("deadline");
                        Set("extension",advocate!.Id);s.Add("deadline",2);advocate.Fatigue+=6;s.Add("extensions",1);
                        if(represented)Set("sponsorDay",V("deadline"));
                    });
                break;
            }
            case 53:
            {
                var last=CollectiveTown(n,V("previousHost"));var current=CollectiveTown(n,V("host"));
                Offer("reciprocity","Send the delegates home",$"Spend two accord to raise loyalty in {last?.Name??"the previous host"} by six and {current?.Name??"the current host"} by two. Once per rotation.",0,
                    last?.Loyalty<60?13:0,last==null||current==null||last.Id==current.Id||V("accord")<2||V("exchangeAt")==V("rotations")?
                    "Rotate between two free towns and save two accord.":null,()=>{
                        s.Add("accord",-2);Set("exchangeAt",V("rotations"));MandateLoyalty(last!,6);MandateLoyalty(current!,2);
                    });
                break;
            }
            case 54:
            {
                var critic=Trials(n).Where(p=>CareReceiver(n,p)&&p.Hunger>=12&&RecallDissent(n,p)).MaxBy(p=>p.Hunger);
                var meal=CollectiveMeal(n,critic,1);
                Offer("relief","Address a food grievance",$"Serve one local meal to {critic?.PersonalName??"a hungry petitioner"}. Preserve the petition and count dissent again tomorrow. A binding recall still goes ahead.",0,12,meal.Reason,()=>{
                    CollectiveServe(n,critic!,meal.Store,meal.Kind,"reliefMeals");Set("critic",critic!.Id);
                });
                break;
            }
            case 55:
            {
                var broker=V("deal")==0?null:RepublicVolunteers(n).FirstOrDefault(p=>(int)Interest(p)!=V("blocA")&&(int)Interest(p)!=V("blocB"));
                Offer("arbitrate","Seek a third caucus mediator",$"{broker?.PersonalName??"An independent mediator"} resets the imbalance. Both partners lose three support. Mediation cannot replace a missing concession.",2,
                    Math.Abs(V("balance"))==2?15:0,V("deal")==0||Math.Abs(V("balance"))<2||V("brokered")==V("treatyEnd")||broker==null?
                    "A strained agreement needs a volunteer from a third interest. Once per agreement.":null,()=>{
                        Set("mediator",broker!.Id);Set("brokered",V("treatyEnd"));Set("balance",0);
                        CollectiveSide(s,(PoliticalInterest)V("blocA"),-3);CollectiveSide(s,(PoliticalInterest)V("blocB"),-3);RoyalMood(broker,4);
                    });
                break;
            }
        }
    }
}
