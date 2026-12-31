using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Only builders working on the contracted segment can use the extra crew.
    // Normal delivery, progress, completion and cancellation still run.
    private bool LeagueCrew(Building site)
    {
        var n=State.Nations[site.Nation];var s=n.Seat;
        return s.Number==33&&s.Read("crew")==site.Id&&Day<s.Read("due")&&!site.Complete&&
            CollectiveTown(n,s.Read("delegate")) is {Loyalty:>=45}&&
            CollectiveTown(n,s.Read("partnerTown")) is {Loyalty:>=45};
    }
    private void CivicMandates(Nation n,SeatBoard b,int age)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Offer(string key,string title,string detail,int cost,int rank,string? reason,Action act)=>
            b.Offer(key,title,detail,cost,reason,rank,()=>{act();return detail;});
        switch(s.Number)
        {
            case 26:
            {
                string[] wards=["homes","yards","market"];
                string source=wards.MaxBy(V)!;
                int target=V("ward");
                var speaker=RepublicCitizen(n,V("speaker"));
                string dest=target is >=1 and <=3?wards[target-1]:"homes";
                Offer("reapportion","Enforce the hearing result",$"{speaker?.PersonalName??"The speaker"} transfers a seat from {source} to {dest}. The former majority loses four caucus backing.",2,15,
                    V("rcAid")==0||V("rcDays")!=0||V("allocation")==V("hearings")||speaker==null?"Requires a recent successful hearing with a serving speaker.":
                    V(source)<V(dest)+2?"The hearing ward must trail the largest by two seats.":null,()=>{
                        s.Add(source,-1);s.Add(dest,1);Set("allocation",V("hearings"));Set("petition",0);
                        CollectiveSide(s,source=="homes"?PoliticalInterest.Labour:source=="yards"?PoliticalInterest.Industry:PoliticalInterest.Commerce,-4);
                        RoyalHonour(n,speaker,"Carried a motion to redistribute one district seat.");
                    });
                break;
            }
            case 27:
            {
                var left=RepublicVolunteers(n).MinBy(p=>p.Wealth);
                var right=left==null?null:RepublicVolunteers(n).Where(p=>!CommonHouse(left,p)).MaxBy(p=>p.Wealth);
                Offer("cosign","Seek two household guarantees",$"{left?.PersonalName} and {right?.PersonalName} jointly guarantee the charter. Ratify with both present for four extra trust and four happiness each.",2,12,
                    V("clauses")==0||V("compact")!=0||V("sponsorA")>0?"Balance the unsigned clauses first.":right==null?"Requires two independent households.":null,
                    ()=>{Set("sponsorA",left!.Id);Set("sponsorB",right!.Id);});
                break;
            }
            case 28:
                foreach(var t in VotingTowns(n).Where(t=>!t.Capital&&MissionStop(n,t.Id)!=null).Take(5))
                {
                    int radius=18+age*3;
                    int here=_people.Around(t.Center,radius).Count(p=>CanServe(p,n.Id)&&p.Embarked==0&&p.Position.DistanceTo(t.Center)<=radius);
                    Offer("square-"+t.Id,"Convene at "+t.Name,$"{here} residents within {radius} m. A majority gives this district four loyalty. A defeat costs two.",3,
                        here>=Math.Clamp((s.Census.Adults+2)/3,1,30)&&t.Loyalty<65?10:0,V("convene")!=0?"A sitting is already in progress.":null,
                        ()=>{Set("convene",Day);Set("sitting",0);Set("square",t.Id);});
                }
                break;
            case 29:
            {
                var person=Trials(n).Where(p=>CareReceiver(n,p)&&p.Hunger>=12).MaxBy(p=>p.Hunger);
                var meal=CollectiveMeal(n,person,1);
                Offer("kitchen","Deliver a hot meal",$"Use two days of service and one local meal for {person?.PersonalName??"a hungry resident"}. Protect one meal per inhabitant.",0,16,
                    V("service")<2?"Need two service days.":meal.Reason,()=>{
                        CollectiveServe(n,person!,meal.Store,meal.Kind,"kitchens");Set("diner",person!.Id);
                        s.Add("service",-2);s.Add("spent",2);
                    });
                break;
            }
            case 30:
                Offer("repeal","Seek repeal of the "+(V("binding")==1?"housing":"guard")+" mandate","Reverse the current question. A majority with 60% turnout in three days removes both the benefit and the penalty.",3,
                    V("binding")==1&&s.Census.Unhoused==0&&n.Ministry.Approval<45?7:0,
                    V("binding")==0||V("issue")!=0?"Requires a binding result and an empty ballot.":null,()=>{
                        Set("issue",V("binding"));Set("repeal",V("binding"));Set("ballotDay",Day+3);Set("turnoutFloor",60);
                    });
                break;
            case 31:
            {
                bool fixedRate=V("variable")==0;
                Offer("index",fixedRate?"Index grants to wage tax":"Restore the fixed grant",
                    fixedRate?$"Pay half the last daily wage tax, rounded down, up to {V("share")} gold. No receipts means no new debt.":"Resume full payments every third day. Preserve existing debt.",
                    0,fixedRate&&n.Treasury>s.Reserve&&n.Treasury<s.Reserve+V("share")&&
                        Math.Floor(n.Money.LastTax*.5)<=n.Treasury-s.Reserve?13:0,
                    V("share")==0||CollectiveTown(n,V("member"))==null?"A participating member is required.":null,
                    ()=>Set("variable",fixedRate?1:0));
                break;
            }
            case 32:
            {
                var claimant=Trials(n).Where(p=>CareReceiver(n,p)&&p.Id!=V("justice")).MinBy(p=>p.Wealth);
                int relief=3+age;
                Offer("redress","Execute a judgement",$"Award {relief} gold and five happiness to {claimant?.PersonalName??"the poorest claimant"} under the latest judgement.",relief,10,
                    V("cases")<=V("remedy")||V("writ")!=0||V("taxRuling")==0||V("precedent"+((V("cases")+3)%4))!=V("taxRuling")||
                    V("taxRuling")==1&&n.Tax>.2f||claimant==null?"Requires an unsettled, compliant judgement and an eligible claimant.":null,()=>{
                        Set("remedy",V("cases"));Set("claimant",claimant!.Id);claimant.Wealth+=relief;RoyalMood(claimant,5);
                    });
                break;
            }
            case 33:
                if(V("due")>Day&&CollectiveTown(n,V("delegate")) is {} host)
                    foreach(var site in ReviewSites(n.Id).Where(x=>x.Nation==n.Id&&x.Kind==B.Road&&x.Id>=V("startId")&&!x.Complete&&
                        x.Health>0&&x.Position.DistanceTo(host.Center)<=45+age*5).Take(4))
                        Offer("crew-"+site.Id,"Co-fund road #"+site.Id,"Increase construction speed on this section by 35% while both towns retain 45 loyalty. The crew still needs builders and materials.",4,12,
                            V("crew")!=0||host.Loyalty<45||CollectiveTown(n,V("partnerTown")) is not {Loyalty:>=45}?"One crew per agreement. Secure both towns first.":null,
                            ()=>Set("crew",site.Id));
                break;
            case 34:
                foreach(var minister in n.Ministry.Cabinet.Values)
                {
                    if(RepublicCitizen(n,minister.Citizen) is not {} candidate)continue;
                    Offer("surety-"+candidate.Id,"Request supply from "+candidate.PersonalName,"Gain 12 votes per hundred if this minister remains in cabinet with 50 happiness and the coalition holds. Failure costs six authority and eight happiness.",1,
                        Confidence(n) is >=39 and <51?15:0,
                        s.Coalition<0||V("confidence")==0||V("surety")!=0||candidate.Happiness<50?"Requires a happy minister, a coalition and a pending unbacked vote.":null,
                        ()=>{Set("surety",candidate.Id);Set("underwriter",s.Coalition+1);});
                }
                break;
            case 35:
            {
                var elected=RepublicCitizen(n,V("senator"));
                var other=elected==null?null:RepublicVolunteers(n).Where(p=>p.Id!=V("lastLot")&&!CommonHouse(p,elected)&&Interest(elected)!=Interest(p))
                    .MinBy(p=>s.Census.Members[(int)Interest(p)]);
                Offer("rotate","Share the remainder of the term",$"Pass the floor to {other?.PersonalName??"a different occupation"} without extending the term. The retiring senator receives two gold. Hear the successor separately.",2,
                    other!=null&&s.Census.Members[(int)Interest(other)]<=1?8:0,
                    V("mandate")==0||V("rotated")==V("draws")||V("term")<Day+2||other==null?"Hear a proposal, find another household and occupation, and leave two days for a handover.":null,()=>{
                        elected!.Wealth+=2;Set("rotated",V("draws"));Set("lastLot",elected.Id);Set("senator",other!.Id);Set("mandate",0);s.Add("handoffs",1);
                    });
                break;
            }
        }
    }
}
