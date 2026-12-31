using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Take only willing, idle adults in automatic mode. Evaluate all paths
    // before moving anybody. Ordinary movement and new player orders retain
    // control of the journey. No household membership or job is changed.
    private bool HealthJourney(Nation n,Point destination,params Citizen[] people)
    {
        if(n.Administration.Paused || people.Distinct().Count()!=people.Length)return false;
        var plans=new List<(Citizen Resident,Point Target,List<Point> Route)>();
        foreach(var c in people)
        {
            if(!HealthAvailable(n,c) || !CareReceiver(n,c) || !SameShore(c.Position,destination))return false;
            var target=AccessiblePoint(n.Id,destination,6,c.Position);
            if(target.DistanceTo(destination)>8 || VisibilityAt(n.Id,target)==Sight.Unexplored)return false;
            var route=TravelRoute(c.Position,target,n.Id);
            if(route.Count==0 && target.DistanceTo(c.Position)>1)return false;
            plans.Add((c,target,route));
        }
        foreach(var (resident,target,route) in plans)
        {
            FollowRoute(resident,target,route);
            resident.Activity=Activity.GoingToWork;
            resident.NextAction=Time+Rules.SecondsPerDay*1.15f;
        }
        return true;
    }

    private int CareStaff(Nation n)
    {
        int total=0;
        foreach(var site in CommerceHosts(n))
        {
            if(site.Kind is B.Clinic or B.Hospital)total+=Workers(site.Id);
            if(site.Kind is B.School or B.MeetingHouse && Workers(site.Id)>=1)total++;
            if(total>=6)return 6;
        }
        return total;
    }

    private void HealthOutreach(Nation n,SeatBoard b,Citizen[] pool,int grade)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string k,int v)=>s.Set(k,v);
        void Add(string k,int d=1)=>s.Add(k,d);
        int days=V("days"),risk=V("risk");
        switch(s.Number)
        {
            case 286:
            {
                var worker=CareVolunteer(n,V("worker"));
                var recruit=pool.FirstOrDefault(c=>HealthAvailable(n,c));
                var candidate=worker!=null && HealthAvailable(n,worker)?worker:recruit;
                var stops=HealthTowns(n).Where(t=>!t.Capital && t.Center.DistanceTo(n.Capital)>=25)
                    .OrderByDescending(t=>V("last")!=t.Id).ThenByDescending(CareNeed).Take(3).ToArray();
                var stop=DefenceTown(n,V("stop"));
                HealthBrief(n,b,"The rural clinic circuit",$"Mobile clinic {V("clinic")} · Courier {worker?.PersonalName??"vacant"} · Stop {stop?.Name??"none"} · Supply {V("visitsLeft")}/9 · Visits {V("visits")} · Travel window {days} days\n"+
                    "Supply an idle volunteer to travel to an outlying settlement. Only a real arrival assists nearby residents. Additional or interrupted orders remain in effect.",
                    "Reach two separate rural settlements",V("districts")>=2,risk>0?"The circuit missed a stop. Review the route or release the assignment.":null);
                b.Offer("clinic","Fund a mobile clinic","Provide three outreach visits. A willing, idle volunteer is needed to travel.",4,
                    V("visitsLeft")>6?"Sufficient mobile supplies.":null,V("visitsLeft")==0?75:0,()=>
                {Set("clinic",1);Add("visitsLeft",3);return "A mobile clinic was stocked.";});
                b.Offer("recruit","Invite a rural volunteer",$"Appoint {recruit?.PersonalName??"an idle volunteer"} without changing current work.",1,
                    days>0 || recruit==null || worker==candidate?"No open assignment.":null,worker==null?74:0,()=>
                {Set("worker",recruit!.Id);return $"{recruit.PersonalName} agreed to join the next circuit.";});
                foreach(var town in stops)
                    b.Offer("travel-"+town.Id,$"Travel to {town.Name}",$"Spend one visit. {candidate?.PersonalName??"A volunteer"} must reach the district within {4+grade} days. Keep travel routes open.",0,
                        days>0 || risk>0 || V("visitsLeft")==0?"Need supplies and an open circuit.":n.Administration.Paused || candidate==null ||
                        !SameShore(candidate.Position,town.Center)?"Need an available volunteer on the same shore and active administration.":null,V("last")!=town.Id?86:51,()=>
                    {
                        if(!HealthJourney(n,town.Center,candidate!))return "No safe overland route. Supplies retained.";
                        Add("visitsLeft",-1);Set("stop",town.Id);Set("worker",candidate!.Id);Set("days",4+grade);Set("extended",0);
                        return $"{candidate.PersonalName} departed for {town.Name}.";
                    });
                b.Offer("review","Review the circuit","Close a failed assignment. No traveller is recalled or reassigned.",0,risk==0?"No failed assignment.":null,95,()=>
                {Set("risk",0);Set("stop",0);Set("worker",0);return "The circuit reopened.";});
                break;
            }
            case 287:
            {
                int team=V("team");
                var first=CareVolunteer(n,V("lead"));var second=CareVolunteer(n,V("partner"));
                var willing=pool.Where(c=>HealthAvailable(n,c) && c.Health>=90).OrderBy(c=>c.Fatigue).Take(2).ToArray();
                var destination=CommerceHosts(n).Where(HealthSite).OrderByDescending(t=>t.Kind is B.Hospital or B.Clinic).ThenBy(t=>t.Id).FirstOrDefault();
                var patient=first==null || second==null || destination==null?null:CareNeighbours(n,first.Position,26+grade*5)
                    .Where(c=>c!=first && c!=second && c.Health<85 && HealthAvailable(n,c) && c.Position.DistanceTo(second.Position)<=26+grade*5 &&
                        c.Position.DistanceTo(destination.Position)>8 && SameShore(c.Position,destination.Position)).MinBy(c=>c.Health);
                HealthBrief(n,b,"Volunteer ambulance roster",$"Team {first?.PersonalName??"vacant"} and {second?.PersonalName??"vacant"} · Transfers {V("transfers")} · Kits {V("kits")}/6 · Journey {days} days\n"+
                    "Two free volunteers escort an injured, willing adult to a staffed care point. All three must arrive for a successful transfer. Destinations with specialised staff offer extra recovery.",
                    "Complete three volunteer transfers",V("transfers")>=3,risk>0?"A transfer was interrupted. Release the duty roster and invite a new pair.":null);
                b.Offer("team","Organise a volunteer team","Recruit two healthy adults on automatic duty and fund two emergency transfers.",3,
                    willing.Length<2 || days>0 || team>0?"Need an open roster and two eligible idle volunteers.":null,81,()=>
                {Set("lead",willing[0].Id);Set("partner",willing[1].Id);Set("team",1);Set("kits",Math.Min(6,V("kits")+2));return $"{willing[0].PersonalName} and {willing[1].PersonalName} volunteered.";});
                b.Offer("kits","Prepare transport kits","Prepare two field kits without changing anyone’s duties.",2,V("kits")>4?"Kits fully stocked.":null,V("kits")==0?70:0,()=>
                {Add("kits",2);return "Two emergency kits were packed.";});
                b.Offer("dispatch","Offer an escorted journey",$"Escort {patient?.PersonalName??"a patient"} to {destination?.Kind.ToString()??"a care site"}. Start only when all three routes are available.",0,
                    days>0 || risk>0 || V("kits")==0?"Requires supplies and an open roster.":n.Administration.Paused || patient==null || destination==null ||
                    first==null || second==null || !HealthAvailable(n,first) || !HealthAvailable(n,second)?"Need two idle volunteers, a willing injured resident beyond the care point and active administration.":null,93,()=>
                {
                    if(!HealthJourney(n,BuildingEntrance(destination!),first!,second!,patient!))return "The team found no shared route. No kit was used.";
                    Set("patient",patient!.Id);Set("centre",destination!.Id);Set("days",4+grade);Add("kits",-1);
                    return $"{patient.PersonalName} left for care with two volunteers.";
                });
                b.Offer("release","Release the roster","End the appointment. Current journeys and player orders continue.",0,
                    team==0 || days>0?"No free team.":null,risk>0 || first==null || second==null?97:0,()=>
                {Set("team",0);Set("lead",0);Set("partner",0);Set("patient",0);Set("centre",0);Set("risk",0);return "The volunteers were released.";});
                break;
            }
            case 288:
            {
                var vet=CareVolunteer(n,V("vet"));var nominee=pool.FirstOrDefault();
                int range=38+grade*10;
                var stock=HasFood && vet!=null?Food.Herds.Where(pair=>pair.Value.Nation==n.Id && pair.Value.Count>0 && pair.Value.Health<.98f &&
                    CollectiveSite(n,pair.Key) is {} pen && pen.Kind==B.Pasture && vet.Position.DistanceTo(pen.Position)<=range && SameShore(vet.Position,pen.Position))
                    .OrderBy(pair=>pair.Value.Health).FirstOrDefault().Value:null;
                var wild=HasFood && vet!=null?Food.Wildlife.Where(g=>g.Plant==null && g.Count>0 && g.Pressure>.05f &&
                    g.Position.DistanceTo(vet.Position)<=range && VisibilityAt(n.Id,g.Position)==Sight.Visible &&
                    (Borders.OwnerAt(g.Position)<0 || Borders.OwnerAt(g.Position)==n.Id) && g.Crew is not {Count:>0})
                    .MaxBy(g=>g.Pressure):null;
                HealthBrief(n,b,"The animal welfare circuit",$"Steward {vet?.PersonalName??"vacant"} · Welfare grants {V("grants")}/9 · Care reviews {V("reviews")} · Workload {risk}/6\n"+
                    $"Within {range} m, support unwell livestock on working pastures or relieve pressure on visible wildlife. {(HasFood?"Herd counts remain unchanged.":"Enable Food simulation for live animal cases.")}",
                    "Serve both livestock and wildlife",V("herd")>0 && V("wild")>0,risk>=4?"The steward needs leave. Pause the welfare circuit.":null);
                b.Offer("welfare","Fund a welfare grant",$"Appoint {nominee?.PersonalName??"a steward"} and provide up to three animal care visits.",3,
                    nominee==null || V("grants")>=9 && vet!=null?"No available steward or capacity.":null,V("grants")==0 || vet==null?77:0,()=>
                {Set("grants",Math.Min(9,V("grants")+3));Set("vet",vet?.Id??nominee!.Id);return "Animal welfare services funded.";});
                b.Offer("herd","Support a livestock enclosure",stock==null?"Check staffed pastures for eligible livestock.":$"Use a grant for {stock.Species} with welfare {stock.Health:P0}.",0,
                    stock==null || V("grants")==0 || risk>=4?"Requires a nearby herd, grant and rested steward.":null,87,()=>
                {stock!.Health=Math.Min(1,stock.Health+.08f+.01f*grade);Add("grants",-1);Add("reviews");Add("herd");Add("risk",2);return $"{stock.Species} welfare improved.";});
                b.Offer("wild","Relieve wildlife pressure",wild==null?"Survey nearby wildlife without an active hunting party.":$"Use one grant to relieve pressure on {wild.Name}.",0,
                    wild==null || V("grants")==0 || risk>=4?"No visible eligible wildlife or available grant.":null,84,()=>
                {wild!.Pressure=Math.Max(0,wild.Pressure-.4f-.08f*grade);Add("grants",-1);Add("reviews");Add("wild");Add("risk",2);return $"{wild.Name} received habitat support.";});
                b.Offer("leave","Rest the steward","Clear circuit workload. Current herd management and hunting orders continue.",0,risk==0?"No workload.":null,risk>=4?97:0,()=>
                {Set("risk",0);return "The steward took leave.";});
                break;
            }
            case 289:
            {
                var facilitator=CareVolunteer(n,V("host"));var nominee=pool.MaxBy(c=>c.Happiness);
                var clients=facilitator==null?Array.Empty<Citizen>():CareNeighbours(n,facilitator.Position,24+4*grade)
                    .Where(c=>c!=facilitator && !c.Moving && c.Activity is Activity.Idle or Activity.Resting)
                    .OrderByDescending(c=>c.Fatigue+100-c.Happiness).Take(3+grade).ToArray();
                int stress=clients.Length==0?0:(int)clients.Average(c=>Math.Clamp((100-c.Happiness+c.Fatigue)/2,0,100));
                HealthBrief(n,b,"Voluntary support circles",$"Facilitator {facilitator?.PersonalName??"vacancy"} · Attendees {clients.Length} · Local stress {stress}/100 · Sessions {V("sessions")} · Host strain {risk}/6\n"+
                    "Only willing adults on a break may attend. Choose quiet rest for fatigue or a neighbourhood gathering for confidence. The facilitator needs regular time off.",
                    "Run both kinds of support and reach six sessions",V("sessions")>=6 && V("formats")==3,risk>=4?"The facilitator is exhausted. Schedule a break.":null);
                b.Offer("circle","Fund a support circle",$"Invite {nominee?.PersonalName??"a local volunteer"} to host support sessions.",3,
                    nominee==null || facilitator!=null?"Requires a willing host and a vacancy.":null,72,()=>
                {Set("host",nominee!.Id);Add("circles");return $"{nominee.PersonalName} established a support circle.";});
                foreach(bool rest in new[]{true,false})
                    b.Offer(rest?"quiet":"gather",rest?"Offer quiet rest":"Convene a neighbourhood gathering",
                        rest?"Help participants recover fatigue without altering jobs.":"Improve participants’ happiness. Two consecutive sessions require a break.",1,
                        clients.Length==0 || risk>=4?"Need attendees and a rested host.":null,
                        stress>15 && (rest?clients.Any(c=>c.Fatigue>20):clients.Any(c=>c.Happiness<75))?84:0,()=>
                    {
                        foreach(var c in clients)
                            if(rest)CareBenefit(c,0,12+grade);else c.Happiness=Math.Min(100,c.Happiness+4+grade);
                        Add("sessions");Add("risk",2);Set("formats",V("formats")|(rest?1:2));
                        return $"{clients.Length} neighbours attended by choice.";
                    });
                b.Offer("break","Offer the facilitator a break","Clear strain and let the host recover fatigue.",0,risk==0?"No recent sessions.":null,risk>=4?97:0,()=>
                {Set("risk",0);if(facilitator!=null)CareBenefit(facilitator,0,12);return "The facilitator took a break.";});
                break;
            }
            case 290:
            {
                int coverage=V("coverage"),staff=CareStaff(n);
                var delegateNow=CareVolunteer(n,V("delegate"));var nominee=pool.OrderBy(c=>c.Wealth).FirstOrDefault();
                HealthBrief(n,b,"The universal service agreement",$"Delegate {delegateNow?.PersonalName??"vacant"} · Care staff {staff} · Agreed places {coverage} · Term {days} days · Reviews honoured {V("honoured")} · Shortfalls {risk}/3\n"+
                    "The delegate covers one place, supported by staffed schools, meeting houses and care facilities. Each place costs one gold per review. Treasury reserves take precedence.",
                    "Honour two agreements",V("terms")>=2,risk>=2?"Funding or staff fell short. Renegotiate to basic coverage or end the agreement.":null);
                b.Offer("proposal","Negotiate a service proposal",$"Ask {nominee?.PersonalName??"a resident"} to represent service users. Choose coverage after the proposal.",3,
                    delegateNow!=null || nominee==null?"No vacant seat or willing delegate.":null,85,()=>
                {Set("delegate",nominee!.Id);Add("proposals");return $"{nominee.PersonalName} opened negotiations.";});
                foreach(int target in new[]{1,3,5})
                    b.Offer("cover-"+target,$"Promise {target} daily places",$"Provide {target} care places for six reviews at {target} gold daily. Basic coverage can replace a failing agreement.",0,
                        delegateNow==null || days>0 && !(risk>0 && target==1) || staff+1<target || n.Treasury<s.Reserve+target?"Needs a delegate, available staff and funding above reserve.":null,
                        n.Treasury>=s.Reserve+6*target?(risk>0 && target==1?98:75+target):0,()=>
                    {Set("coverage",target);Set("honoured",0);Set("risk",0);Set("days",6);Set("focus",0);return $"The delegate agreed to {target} daily places.";});
                b.Offer("end","Reopen negotiations","End the agreement and clear the service crisis at five authority.",0,days==0 && risk==0?"No active agreement.":null,risk>=2?96:0,()=>
                {Set("coverage",0);Set("days",0);Set("risk",0);Set("delegate",0);s.Legitimacy=Math.Max(0,s.Legitimacy-5);return "The service agreement ended.";});
                break;
            }
        }
    }
}
