namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void BallotRemedies(Nation n,SeatBoard b,int age)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Offer(string key,string title,string detail,int cost,int rank,string? reason,Action act)=>
            b.Offer(key,title,detail,cost,reason,rank,()=>{act();return detail;});
        switch(s.Number)
        {
            case 36:
            {
                var applicant=Trials(n).Where(p=>CareReceiver(n,p)).MinBy(p=>p.Wealth);
                Offer("commute","Commute the remaining levy",$"Spend one mandate and pay {applicant?.PersonalName??"the poorest resident"} four gold. End both the training boost and the tax burden early. Preserve the veto.",4,
                    n.Tax>.2f&&V("levy")>Day+1?12:0,
                    V("levy")<=Day||V("mandate")==0||V("term")!=n.Leader?.Sequence||applicant==null?"Requires an enacted levy, a current mandate and an eligible household.":null,()=>{
                        s.Add("mandate",-1);Set("levy",0);Set("compensated",applicant!.Id);applicant.Wealth+=4;
                        RoyalMood(applicant,4);s.Add("commuted",1);
                    });
                break;
            }
            case 37:
            {
                var premier=RepublicCitizen(n,V("premier"));
                Offer("resign","Accept the premier’s resignation",$"{premier?.PersonalName} leaves office. Lose both portfolios and three trust. Clear the rift and require a different premier.",0,
                    V("rift")>=5?14:0,premier==null||V("rift")<2||V("accord")>0?"Requires a serving premier, two points of tension and no active accord.":null,()=>{
                        Set("retired",premier!.Id);Set("premier",0);Set("division",0);Set("rift",0);
                        s.Trust=Math.Max(0,s.Trust-3);RoyalMood(premier,-5);s.Add("departures",1);
                    });
                break;
            }
            case 38:
            {
                var district=CollectiveTown(n,V("canvassed"));
                var checker=district==null?null:RepublicVolunteers(n).Where(p=>p.Id!=V("organiser")&&p.Position.DistanceTo(district.Center)<=28+6*age).MaxBy(p=>p.Happiness);
                Offer("observe","Invite a district observer",$"{checker?.PersonalName??"An independent observer"} must remain near {district?.Name??"the canvassed district"}. Surrender half the canvassing bonus. A certified count earns five local loyalty even if you lose.",1,
                    district?.Loyalty>=60?10:0,checker==null||V("election")==0||V("observer")>0?"Canvass first and find an independent local observer.":null,
                    ()=>Set("observer",checker!.Id));
                break;
            }
            case 39:
            {
                var backer=RepublicCitizen(n,V("sponsor"+V("winner")));
                Offer("match","Accept a matching contribution",$"{backer?.PersonalName??"The winning sponsor"} contributes three personal gold toward the ten-gold proposal. The treasury pays seven. Keep ten gold in the sponsor’s purse.",7,
                    n.Treasury<RoutineReserve(n)+15?14:0,V("winner")==0||backer is not {Wealth:>=13,Happiness:>=55}?"The winning sponsor must be willing and hold at least 13 gold.":null,()=>{
                        backer!.Wealth-=3;Set("donor",backer.Id);s.Add("matched",3);
                        Set("programme",V("winner"));Set("winner",0);s.Add("grants",1);
                    });
                break;
            }
            case 40:
                foreach(string office in new[]{"civil","security"})
                {
                    string keep=office=="civil"?"security":"civil";
                    Offer("sever-"+office,"Recall only the "+(office=="civil"?"works":"defence")+" proxy",
                        "Break the concentration of power. The other vote stays delegated until its original expiry.",1,
                        V("control")>=2&&office=="security"?16:0,
                        V(office)==0||V(office)!=V(keep)?"Both votes must be held by the same proxy.":null,()=>{
                            Set("recalled",V(office));Set(office,0);Set("until"+office,0);Set("control",0);s.Add("partial",1);
                        });
                }
                break;
            case 41:
            {
                var pair=RepublicVolunteers(n).Where(p=>(V("objections")&(1<<(int)Interest(p)))!=0)
                    .DistinctBy(Interest).Take(2).ToArray();
                Offer("exchange","Trade two concessions",pair.Length==2?
                    $"{pair[0].PersonalName} and {pair[1].PersonalName} settle the {Interest(pair[0])} and {Interest(pair[1])} objections. Both lose five happiness. No caucus gains backing.":
                    "Two objecting interests can settle together at a personal cost to their negotiators.",2,13,
                    V("negotiating")==0||pair.Length!=2?"Requires willing negotiators from two different objecting groups.":null,()=>{
                        foreach(var p in pair){RoyalMood(p,-5);Set("objections",V("objections")&~(1<<(int)Interest(p)));}
                        Set("broker",pair[0].Id);Set("counterpart",pair[1].Id);s.Add("exchanges",1);
                    });
                break;
            }
            case 42:
            {
                int vacancy=Enumerable.Range(0,3).FirstOrDefault(i=>RepublicCitizen(n,V("juror"+i))==null,-1);
                var alternate=RepublicVolunteers(n).FirstOrDefault(c=>c.Id!=V("witness")&&Enumerable.Range(0,3).All(i=>c.Id!=V("juror"+i)));
                Offer("substitute","Swear a replacement juror",$"{alternate?.PersonalName??"A willing resident"} fills one vacancy without delaying the report. The witness cannot judge the case.",2,18,
                    V("hearings")==0||vacancy<0||alternate==null?"Requires an active panel, an unavailable juror and a separate volunteer.":null,()=>{
                        Set("juror"+vacancy,alternate!.Id);Set("alternate",alternate.Id);s.Add("substitutions",1);
                    });
                break;
            }
            case 43:
            {
                var town=CollectiveTown(n,V("town"));var member=RepublicCitizen(n,V("delegate"));
                Offer("remit","Return the motion to the district",$"Give up the national vote. {member?.PersonalName??"The delegate"} returns to {town?.Name??"the host"} with a local grant of three gold and {7+age} loyalty.",3,
                    town?.Loyalty<40?15:0,V("tier")!=2||town==null||member==null||member.Position.DistanceTo(town.Center)>26+age*6?"Requires a regional delegate physically present in the host town.":null,()=>{
                        MandateLoyalty(town!,7+age);member!.Wealth+=3;Set("remitted",town!.Id);s.Add("returns",1);
                        Set("tier",0);Set("town",0);Set("delegate",0);
                    });
                break;
            }
            case 44:
                Offer("recommit","Reopen the full freight bill","Drop conference terms and discard both readings. The original deadline remains. Each house must reach 55% again for the full five points.",1,
                    BallotSupport(n)>=55&&VotingTowns(n).All(t=>t.Loyalty>=55)?11:0,
                    V("conference")==0||V("deadline")<=Day+3||V("reopened")==V("deadline")?"Requires a compromise and three more sitting days. Once per bill.":null,()=>{
                        Set("conference",0);Set("land",0);Set("people",0);Set("reopened",V("deadline"));s.Add("revisions",1);
                    });
                break;
            case 45:
            {
                var needy=Trials(n).Where(p=>CareReceiver(n,p)&&p.Hunger>=12).MaxBy(p=>p.Hunger);
                var meal=CollectiveMeal(n,needy,1);
                Offer("enforce","Enforce an individual meal claim",$"Serve a real meal to {needy?.PersonalName??"a hungry resident"} under the guarantee. Individual relief does not certify national compliance.",0,17,
                    V("article")!=2||V("breach")==0?"Requires a breached meal article.":V("claimDay")==Day?"Already heard today.":meal.Reason,()=>{
                        CollectiveServe(n,needy!,meal.Store,meal.Kind,"claims");Set("beneficiary",needy!.Id);Set("claimDay",Day);
                        RoyalHonour(n,needy,"Received relief under the constitutional meal guarantee.");
                    });
                break;
            }
        }
    }
}
