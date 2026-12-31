using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static bool RecallDissent(Nation n,Citizen voter)=>CanServe(voter,n.Id) &&
        voter.Happiness+n.Ministry.Approval-voter.Hunger-(voter.Home==0?14:0)<86;
    private int RepublicCapacity(Nation n,int age,out int offices)
    {
        offices=0;
        foreach(var site in ReviewSites(n.Id))
        {
            if(site.Nation!=n.Id || site.Kind is not (B.CivicOffice or B.PrintingHouse or B.ComputingCentre) || !SiteOperational(site))continue;
            offices+=site.Kind==B.ComputingCentre?3:1;
        }
        return Math.Min(5,1+offices+age/2);
    }

    private void LocalOptions(Nation n,SeatBoard b,int age)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Show(string detail)=>RepublicTerms(n,b,detail);
        void Offer(string id,string title,string detail,int price,int score,string? block,Action apply)=>
            b.Offer(id,title,detail,price,block,score,()=>{apply();return detail;});
        switch(s.Number)
        {
            case 46:
            {
                int limit=4+2*age;
                Show($"Woodland surveys {V("groves")} · Remaining {V("rcDays")} days · Public support {V("rcAid")} days. Hold timber output under the voluntary ceiling while the reserve is funded.");
                if(V("rcRisk")>0)b.Warn("An audit lost funding, woodland or timber compliance. Publish the findings and reopen it.");
                foreach(var host in CommerceHosts(n).Where(x=>x.Kind is B.TownHall or B.MeetingHouse or B.LumberCamp or B.School &&
                    Terrain.NearDeposit(x.Position,DepositKind.Forest,30)).Take(4))
                    Offer("grove-"+host.Id,$"Survey woodland near #{host.Id}",$"Keep timber output at most {limit} per day and maintain the pledge for three reviews. Success earns 9% influence for {4+age} days.",1,
                        n.Production[(int)R.Wood]<=limit?9:0,V("rcDays")>0 || V("rcRisk")>0 || V("rcAid")>0 || V("reserveDays")<3 || V("budget")<3?
                        "Need a funded commitment with three days remaining and a clear audit.":null,()=>
                    {Set("forest",host.Id);Set("cutLimit",limit);Set("rcDays",3);});
                Offer("release","Publish audit findings","End the influence penalty and reopen audits.",0,99,V("rcRisk")==0?"No failed audit.":null,()=>Set("rcRisk",0));
                break;
            }
            case 47:
            {
                var recipient=Trials(n).Where(c=>CareReceiver(n,c) && c.Hunger>=12).MaxBy(c=>c.Hunger);
                var meal=CollectiveMeal(n,recipient,2);
                Show($"Safeguards reduce political penalties only. Actual meals, homes and wages are checked daily. Relief meals {V("meals")} · Recipients gain {age} additional happiness.");
                b.Offer("meal","Honour the meal guarantee",$"Serve {recipient?.PersonalName??"a hungry resident"} one full local meal while retaining a two-day reserve.",0,
                    V("compact")==0?"Agree a social contract.":meal.Reason,15,()=>
                {
                    int before=V("meals");
                    string receipt=CollectiveServe(n,recipient!,meal.Store,meal.Kind,"meals");
                    if(V("meals")>before)recipient!.Happiness=Math.Min(100,recipient.Happiness+age);
                    return receipt;
                });
                Offer("wage","Lower wage withholding","Lower the national tax to the contracted ceiling. Other wage levies may still apply.",0,14,
                    V("compact")==0 || n.Tax<=(V("compact")==1?.14f:.21f)?"No tax adjustment available.":null,
                    ()=>SetTax(n.Id,V("compact")==1?.14f:.21f));
                break;
            }
            case 48:
            {
                var representative=RepublicCitizen(n,V("delegate"));
                var enterprise=CollectiveSite(n,V("works"));
                Show($"Delegate {representative?.PersonalName??"vacant"} · Renewal day {V("renewal")} · Paid time for {2+age} employees. One workshop distribution is available per term.");
                if(representative==null || enterprise==null)break;
                var workers=ReviewRoster(n.Id).Where(c=>CanServe(c,n.Id) && c.Embarked==0 && c.Workplace==enterprise.Id &&
                    c.WorkOrder!=WorkerOrder.Build && c.AgentMission==0).OrderBy(c=>c.Wealth).ThenBy(c=>c.Id).Take(3+age).ToArray();
                Offer("distribution","Pay an employee dividend",$"Transfer one treasury gold per worker to the {workers.Length} least wealthy employees of this enterprise. Improve civilian labour relations by three.",workers.Length,
                    n.Treasury>s.Reserve+20?8:0,workers.Length==0 || V("lastDividend")==V("terms") || representative.Workplace!=enterprise.Id?
                    "Need an active delegation with a new term.":null,()=>
                {foreach(var worker in workers)worker.Wealth+=1;Set("lastDividend",V("terms"));s.Add("paid",workers.Length);CollectiveSide(s,PoliticalInterest.Labour,3);});
                break;
            }
            case 49:
            {
                int shipId=V("flag");
                var ship=State.Vessels.GetValueOrDefault(shipId);
                Show($"Voting window {8+age} days · Unrewarded voyages {V("failedVoyages")} · Last paid capture #{V("lastPrize")}. One purse pays actual crew, never the value of the cargo.");
                Offer("standdown","End prize authority","Close the commission early at a cost of three trust. Routes, escorts, holds and existing boarding instructions are retained.",0,
                    V("purse")==0?15:0,shipId==0?"No current expedition.":null,()=>
                {
                    if(ship!=null && ship.Nation==n.Id && V("wasTaking")==0)ship.TakePrizes=false;
                    Set("flag",0);s.Trust=Math.Max(0,s.Trust-3);if(V("captures")==V("atSea"))s.Add("failedVoyages",1);
                });
                break;
            }
            case 50:
            {
                var province=CollectiveTown(n,V("settlement"));
                Show($"Representation grace {6+age} days · Grant goals {V("jobs")} local jobs · Current {province?.ResidentsEmployed??0} · Delivered grants {V("delivered")}. A working charter earns loyalty.");
                Offer("hearing","Hear the frontier governor",$"Extend the representation deadline by three days. The governor must live in the country and the town must remain free.",2,
                    province?.Residents<5?13:0,province==null || RepublicCitizen(n,province.Governor?.Citizen??0)==null || V("hearing")==province.Id?
                    "One hearing per district with a serving governor.":null,()=>
                {Set("hearing",province!.Id);s.Add("chartered",3);CollectiveSide(s,PoliticalInterest.Regional,3+age);});
                break;
            }
            case 51:
                Show($"Contact quality +{age} voting points · Poll needs {V("links")} live links. Service losses before the return can invalidate a poll.");
                Offer("resend","Reopen a delayed return","Reissue a poll at reduced bandwidth after a network loss. Keep the original votes and allow six more days.",1,13,
                    V("returns")==0 || V("online")==0 || V("online")>=V("links")?"Requires a pending vote and fewer working relays.":null,()=>
                {Set("links",V("online"));Set("returns",Day+6);});
                break;
            case 52:
            {
                Show($"Campaign length {7+age} days · Hearings {V("canvass")}/4. Gather a third of the current electorate before the legislature can vote. Independent legislation earns no petition credit.");
                var measure=SeatLaw.Book.GetValueOrDefault(V("bill"));
                Offer("spokesperson","Seek a caucus spokesperson","Invite a serving representative for a hearing. Extend the deadline by two days and gain three support with the bill’s caucus.",2,
                    V("deadline")<=Day+2?11:0,measure==null || V("sponsorDay")==V("deadline") ||
                    RepublicCitizen(n,s.Census.Speaker[(int)measure.Supporter])==null?"Requires a pending proposal and a represented sponsor.":null,()=>
                {s.Add("deadline",2);Set("sponsorDay",V("deadline"));CollectiveSide(s,measure!.Supporter,3);});
                break;
            }
            case 53:
            {
                var town=CollectiveTown(n,V("host"));
                var visitor=town==null?null:_people.Around(town.Center,24+age*5).FirstOrDefault(c=>CareVolunteer(n,c.Id)!=null &&
                    c.Position.DistanceTo(town.Center)<=24+age*5 && c.Id!=V("lastSpeaker"));
                Show($"Host {town?.Name??"none"} · Local floor radius {24+age*5} m · Residents heard {V("voices")} · Grace {V("grace")} days.");
                Offer("floor","Open the public floor",$"Hear {visitor?.PersonalName??"a local speaker"} once this meeting. Add one accord and four support for their constituency.",1,
                    V("accord")<5?12:0,town==null || visitor==null || V("meeting")==V("publicDay") || Day>V("meeting")+2?
                    "Requires a new local speaker during the first three days after a meeting.":null,()=>
                {
                    Set("publicDay",V("meeting"));Set("lastSpeaker",visitor!.Id);s.Add("voices",1);
                    Set("accord",Math.Min(6,V("accord")+1));CollectiveSide(s,Interest(visitor),4);
                });
                break;
            }
            case 54:
                Show($"Hearing capacity {2+age} people · Heard {V("heard")}/12 this term. Only named dissenters heard this term leave the count. An early election may be called once per term.");
                break;
            case 55:
            {
                int a=V("blocA"),d=V("blocB");
                Show($"Legislative settlements {V("platforms")} · Keep a coalition bill in force through the agreement for {4+age} legitimacy. Concessions to both sides are still required.");
                if(V("deal")==0)break;
                foreach(var bill in SeatLaw.Book.Values.Where(x=>!x.Reform && ((int)x.Supporter==a || (int)x.Supporter==d))
                    .OrderByDescending(x=>s.Statutes.ContainsKey(x.Id)).Take(5))
                {
                    bool passed=s.Statutes.ContainsKey(bill.Id);
                    Offer("platform-"+bill.Id,"Back "+bill.Name,$"{bill.Supporter} receives four support. Use the legislature to enact the bill if needed.",1,passed?12:0,
                        V("programme")>0?"A coalition bill has been chosen.":null,()=>{Set("programme",bill.Id);CollectiveSide(s,bill.Supporter,4);});
                }
                break;
            }
        }
    }
}
