using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // The conclave nominates, but the normal leadership review still controls
    // eligibility, the date of accession and the outgoing term's history.
    private Citizen? SynodElect(Nation n,Citizen[] candidates)
    {
        var s=n.Seat;
        int winner=s.Read("elected");
        if(winner==0)return null;
        var next=candidates.FirstOrDefault(c=>c.Id==winner && SynodWilling(c));
        s.Set("elected",0);s.Set("electors",0);
        if(next!=null){s.Add("pontiffs",1);Minute(n,"Conclave",$"{next.Name} accepted election.",4);}
        else Minute(n,"Vacant nomination","The nominee was unavailable. Ordinary synod rules applied.",-2);
        return next;
    }

    private void SynodOrders(Nation n,SeatBoard b,Citizen[] willing,int grade)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        int days=V("days"),division=V("division");
        void Detail(string title,string report,string goal,bool earned,string? crisis=null)
        {
            b.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {SynodEra(grade)}\n{report}\nGoal · {goal}");
            b.Badge(goal,earned);
            if(crisis!=null)b.Warn(crisis);
        }
        void Act(string id,string title,string text,int gold,string? problem,int priority,Func<string> apply)=>
            b.Offer(id,title,text,gold,problem,priority,apply);
        switch(s.Number)
        {
            case 142:
            {
                int proposal=V("proposal"), rule=V("rule");
                int supporters=willing.Count(c=>proposal==1 ? c.Age<45 || Interest(c)==PoliticalInterest.Scholarship :
                    c.Happiness<70 || c.Health<90 || c.Age>=45);
                if(V("amended")>0)supporters=Math.Min(willing.Length,supporters+1+grade/2);
                bool carried=3*supporters>=2*willing.Length && supporters>0;
                Detail("Synod of reform",$"Lectern {(proposal==1?"Teaching":proposal==2?"Care":"empty")} · {supporters}/{willing.Length} supporters · Division {division}/12 · Reforms {V("reforms")}\n"+
                    "A two-thirds vote redirects the synod budget. Amending a proposal brings delegates across at the cost of a smaller programme.",
                    "Reform both education and care",V("history")==3 && division<=3,
                    division>=6?"A doctrinal split threatens the assembly. Reconcile before introducing a new text.":null);
                foreach(bool school in new[]{true,false})
                {
                    int choice=school?1:2;
                    Act(school?"debate":"care",school?"Debate free teaching":"Debate universal care",school?
                        "Propose a 14% research bonus and a 4% recovery penalty.":"Propose a 14% recovery bonus and a 4% research penalty.",3,
                        proposal!=0?"Finish the current debate.":rule==choice?"Already enacted.":division>=6?"The assembly is divided.":null,
                        V("history")==3 || V("riteDays")>0?0:school?78:75,()=>
                        {Set("proposal",choice);Set("amended",0);Add("debates");return "The text entered debate.";});
                }
                Act("amend","Amend the draft",$"Attract up to {1+grade/2} additional supporters. Reduce the benefit to 8%.",1,
                    proposal==0 || V("amended")>0?"Requires an unamended proposal.":null,!carried?90:0,()=>
                    {Set("amended",1);return "A conciliatory amendment was accepted.";});
                Act("ratify","Take the synod vote","An unamended reform adds three division. Defeat adds four. A compromise adds only one.",0,
                    proposal==0 || willing.Length==0?"Introduce a proposal and invite delegates.":null,84,()=>
                    {
                        if(carried)
                        {
                            Set("rule",proposal);Set("strength",V("amended")>0?8:14);Set("history",V("history")|proposal);Add("reforms");
                        }
                        Set("proposal",0);SynodDivision(s,carried?V("amended")==1?1:3:4);
                        return $"{supporters} of {willing.Length} voted in favour. Reform {(carried?"passed":"failed")}.";
                    });
                Act("unity","Call a unity meeting","Remove five division. The moderator spends four authority.",0,
                    division==0?"No division to resolve.":null,division>=4?96:0,()=>
                    {SynodDivision(s,-5);s.Legitimacy=Math.Max(0,s.Legitimacy-4);return "Both schools returned to the gathering.";});
                break;
            }
            case 143:
            {
                var heir=SynodVolunteer(n,V("nominee"));
                bool inheritance=Policy(n.Id).Government.Succession is SuccessionMode.Hereditary or SuccessionMode.Appointment;
                int attendance=willing.Count(c=>c.Id!=heir?.Id);
                Detail("Ceremonial succession",$"Nominee {heir?.Name??"none"} · Willing witnesses {attendance} · Recognition {(V("confirmed")>0?"sealed":"open")} · Recognised successions {V("successions")}\n"+
                    (inheritance?"The royal household designates an eligible heir.":"This charter allows a ceremonial deputy only. Its succession rule still applies."),
                    "Witness an heir’s actual accession",V("successions")>0,division>0?"The succession was contested. Hold a public recognition of the sitting ruler.":null);
                foreach(var resident in willing.Where(c=>c.Id!=n.Leader?.Citizen && c.Id!=heir?.Id)
                    .OrderByDescending(c=>c.Parent==n.Leader?.Citizen).ThenByDescending(c=>c.Age).Take(3))
                {
                    Act("nominate-"+resident.Id,"Nominate "+resident.Name,"Supersede the present nomination. Earlier witnesses must reconvene.",1,
                        null,heir==null?71:0,()=>
                        {
                            if(DesignateSuccessor(n.Id,resident.Id,!inheritance) is {} error)return error;
                            Set("nominee",resident.Id);Set("term",n.Leader!.Sequence);Set("confirmed",0);
                            return $"{resident.Name} accepted nomination.";
                        });
                }
                Act("witness","Gather succession witnesses",$"Two witnesses seal the nomination. Gain {4+grade} authority.",3,
                    heir==null || attendance<2?"Requires an eligible nominee and two witnesses.":V("confirmed")!=0?"Recognition sealed.":null,90,()=>
                    {Set("confirmed",1);Add("witnessed");s.Legitimacy=Math.Min(100,s.Legitimacy+4+grade);return $"{attendance} witnesses recognised {heir!.Name}.";});
                Act("affirm","Recognise the incumbent","Resolve a contested succession or affirm the opening ruler. Restore four trust.",3,
                    division==0 && V("affirmed")==n.Leader?.Sequence?"Incumbent already recognised.":null,division>0?97:30,()=>
                    {Set("affirmed",n.Leader!.Sequence);Set("division",0);s.Trust=Math.Min(100,s.Trust+4);return "The incumbent received public recognition.";});
                Act("release","Release the nominee","Withdraw ceremonial support and clear the matching designation.",0,
                    V("nominee")==0?"No nominee.":null,heir==null?96:0,()=>
                    {
                        if((inheritance?n.Ministry.CrownHeir:n.Ministry.Deputy)==V("nominee"))DesignateSuccessor(n.Id,0,!inheritance);
                        Set("nominee",0);Set("confirmed",0);return "The nominee was released.";
                    });
                break;
            }
            case 144:
            {
                string[] names=["Hearth","Tide","Lantern"];
                string[] benefits=["housebuilding","trade","research"];
                int[] grants=[V("shrine0"),V("shrine1"),V("shrine2")];
                int gap=grants.Max()-grants.Min();
                Detail("The three sanctuaries",$"Hearth {grants[0]} · Tide {grants[1]} · Lantern {grants[2]} · Patronage gap {gap}\n"+
                    $"Each grant earns 2% in its field. Matching voluntary worshippers double the grant. Independent endowments decay every {5+grade} days.",
                    "Maintain at least four grants in every shrine",grants.Min()>=4,gap>=5?"A sanctuary dominates the federation. Redistribute grants or sponsor smaller shrines.":null);
                for(int i=0;i<3;i++)
                {
                    int shrine=i;
                    var supporters=willing.Where(c=>(int)c.Belief==shrine+1).ToArray();
                    int award=Math.Min(10-grants[i],supporters.Length>0?2:1);
                    Act(i==0?"endow":"shrine-"+i,"Endow "+names[i],$"Gain {award} grants towards {benefits[i]}. {supporters.Length} volunteer patrons gain happiness.",4,
                        award==0?"Fully endowed.":null,grants[i]==grants.Min() && grants[i]<5?74:0,()=>
                        {
                            Add("shrine"+shrine,award);Add("gifts");
                            foreach(var c in supporters)c.Happiness=Math.Min(100,c.Happiness+2);
                            return $"{names[shrine]} received {award} grants.";
                        });
                }
                Act("redistribute","Balance shrine endowments","Move two grants from the richest to the poorest sanctuary. Lose two authority.",0,
                    gap<4?"No dominant shrine.":null,94,()=>
                    {Add("shrine"+Array.IndexOf(grants,grants.Max()),-2);Add("shrine"+Array.IndexOf(grants,grants.Min()),2);s.Legitimacy=Math.Max(0,s.Legitimacy-2);return "Endowments balanced.";});
                break;
            }
            case 145:
            {
                int stage=V("stage"), labour=V("labour"), cost=Math.Max(2,6-grade);
                var hall=SitesForTemple(n);
                Point entry=hall!=null?BuildingEntrance(hall):n.Capital;
                float stone=hall==null?0:HasLocalInventories?AvailableNearby(n.Id,Resource.Stone,entry):n.Amount(Resource.Stone);
                int hands=willing.Count(c=>c.Position.DistanceTo(n.Capital)<=30 && !c.Moving && c.Workplace==0);
                string[] stages=["Ground","Plinth","Courtyard","Sanctuary","Grand complex"];
                Detail("The temple precinct",$"{stages[stage]} · Available neighbours {hands} · Labour {labour}/30 · Strain {division}/12 · Rota {(V("rota")==1?"active":"closed")}\n"+
                    "Each stage requires real local stone. Healthy volunteers near the capital contribute spare time only while off duty.",
                    "Complete all four stages",stage==4,division>=6?"Construction fatigue has closed the work site. Release the volunteer rota.":null);
                Act("foundation","Lay the temple foundation",$"Consume {cost} local stone and open the voluntary rota.",5,
                    stage>0?"Foundation complete.":stone<cost?"Need local stone at a functioning capital hall.":null,87,()=>
                    {
                        if(SpendNear(n.Id,Resource.Stone,cost,entry)<cost-.001f)return "Stone supply interrupted.";
                        Set("stage",1);Set("rota",1);return "The foundation was laid.";
                    });
                Act("rota","Reopen the volunteer rota","Invite idle neighbours to contribute one labour per review.",0,
                    stage is 0 or 4 || V("rota")>0?"Needs an unfinished closed site.":null,76,()=>
                    {Set("rota",1);return "The volunteer rota reopened.";});
                Act("raise","Build the next precinct",$"Spend {stage*3} labour and {cost} local stone. Each stage adds 3% influence.",2,
                    stage is 0 or 4 || labour<stage*3?"Requires an unfinished precinct and sufficient labour.":stone<cost?"Need local stone.":division>=6?"The crew needs rest.":null,92,()=>
                    {
                        if(SpendNear(n.Id,Resource.Stone,cost,entry)<cost-.001f)return "Stone supply interrupted.";
                        Add("labour",-stage*3);Add("stage");if(stage==3){Set("rota",0);Set("division",0);}
                        return $"{stages[stage+1]} completed.";
                    });
                Act("release","Rest the volunteers","Close the rota and clear accumulated strain. Completed labour remains.",0,V("rota")==0?"No active rota.":null,division>=5?99:0,()=>
                {Set("rota",0);Set("division",0);return "The crew was released.";});
                break;
            }
            case 146:
            {
                var senior=willing.Where(c=>c.Id!=n.Leader?.Citizen).OrderByDescending(c=>Interest(c)==PoliticalInterest.Clergy)
                    .ThenByDescending(c=>c.Age).Take(3+grade).ToArray();
                var electors=Enumerable.Range(0,V("electors")).Select(i=>SynodVolunteer(n,V("elector"+i)))
                    .OfType<Citizen>().Where(c=>c.Id!=n.Leader?.Citizen).ToArray();
                var winner=SynodVolunteer(n,V("elected"));
                bool eligible=Policy(n.Id).Government.Succession==SuccessionMode.Synod;
                Detail("The electoral conclave",$"Senior electors {electors.Length} · Nominee {winner?.Name??"none"} · Ballots {V("ballots")} · Deadlocks {division}\n"+
                    "Clergy have precedence, then seniority. Two thirds of the sitting college must agree. The winner awaits the ordinary succession review.",
                    "Seat a pontiff elected in conclave",V("pontiffs")>0,division>=2?"The college is deadlocked. Seek a common candidate or reopen the conclave.":null);
                Act("conclave","Convene senior electors",$"Invite up to {3+grade} willing adult residents. A new meeting replaces any unresolved ballot.",3,
                    senior.Length<2?"Needs two willing electors.":winner!=null?"An election is settled.":null,electors.Length<2?91:0,()=>
                    {Set("electors",senior.Length);for(int i=0;i<senior.Length;i++)Set("elector"+i,senior[i].Id);
                     Set("division",0);Set("accord",0);return $"{senior.Length} senior electors convened.";});
                foreach(var candidate in electors)
                {
                    int yes=electors.Count(c=>c==candidate || c.Belief==candidate.Belief ||
                        candidate.Happiness+c.Happiness*.3f+candidate.Age*.2f+V("accord")>=94+(c.Id%7));
                    bool carried=3*yes>=2*electors.Length;
                    Act("ballot-"+candidate.Id,"Ballot · "+candidate.Name,$"{yes}/{electors.Length} votes. Failure adds deadlock. A winner succeeds at the end of the term.",0,
                        !eligible?"This charter does not use synod succession.":winner!=null?"Winner selected.":electors.Length<2?"Reopen the college.":null,V("riteDays")>0?0:carried?89:31,()=>
                        {
                            Add("ballots");
                            if(carried){Set("elected",candidate.Id);Set("division",0);}
                            else SynodDivision(s,1);
                            return $"{candidate.Name} received {yes}/{electors.Length} votes. "+(carried?"Election confirmed.":"No supermajority.");
                        });
                }
                Act("accord","Negotiate common terms","Improve every candidate’s case by ten. Spend three authority to resolve one deadlock.",1,
                    electors.Length<2 || winner!=null?"No open ballot.":V("accord")>=30?"Negotiations complete.":null,division>0 && V("riteDays")==0?98:0,()=>
                    {Add("accord",10);SynodDivision(s,-1);s.Legitimacy=Math.Max(0,s.Legitimacy-3);return "Common terms agreed.";});
                Act("close","Dismiss the college","Withdraw the proposed succession and require a new meeting. Lose three trust.",0,
                    V("electors")==0?"No college.":null,0,()=>
                    {Set("electors",0);Set("elected",0);Set("division",0);s.Trust=Math.Max(0,s.Trust-3);return "The college dissolved.";});
                break;
            }
            default: SynodMissions(n,b,willing,grade);break;
        }
    }

    private Building? SitesForTemple(Nation n) => ReviewSites(n.Id).FirstOrDefault(site=>site.Nation==n.Id &&
        site.Kind==B.TownHall && site.Position.DistanceTo(n.Capital)<20 && SynodHost(n,site.Id)!=null);
}
