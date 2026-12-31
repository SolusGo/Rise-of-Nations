using R=Sovereign.Core.Resource;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private Settlement? DefenceTown(Nation n,int id)=>State.Settlements.TryGetValue(id,out var t) &&
        t.Nation==n.Id && t.AbandonedDay==null?t:null;

    // A current agreement, not the gate withdrawal grace period, is required.
    // Do not disclose an ally's unknown settlement or troop dispositions.
    private bool DefenceConsent(Nation n,int partner,bool peace)=>
        HasDiplomacy && (uint)partner<State.Nations.Count && ValidParties(n.Id,partner) &&
        KnowsNation(n.Id,partner) && KnowsNation(partner,n.Id) && !MayFight(n.Id,partner) &&
        LiveTreaties(n.Id,partner,TreatyKind.DefensiveAlliance).Any() &&
        (!peace || LiveTreaties(n.Id,partner,TreatyKind.MilitaryAccess).Any(t=>t.Proposer==n.Id) &&
            !FightingWar(partner) && !FightingWar(n.Id));

    private bool DefenceWatch(Citizen c,Nation n,Point here,int radius)=>
        DefenceFit(c,n) && DefenceWilling(c) && c.Position.DistanceTo(here)<=radius && SameShore(c.Position,here) &&
        c.Activity!=Activity.Fighting && !c.Moving && (!HasLocalInventories || FieldDays(c)>=1);

    private void DefencePact(Nation n,SeatBoard b,bool peace)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string key,int x)=>s.Set(key,x);
        int grade=DefenceGrade(n),term=V("days"),id=V("ally")-1;
        var delegateNow=Competitor(n,V("liaison"));
        var volunteer=Trials(n).FirstOrDefault(c=>c.AgentMission==0 && c.Unit==null && c.Happiness>=45);
        var regions=State.Settlements.Values.Where(t=>t.AbandonedDay==null &&
            (peace?DefenceConsent(n,t.Nation,true) && (!HasReconnaissance || VisibilityAt(n.Id,t.Center)==Sight.Visible):t.Nation==n.Id)&&Occupant(t)==null).ToArray();
        var ally=State.Nations.FirstOrDefault(x=>DefenceConsent(n,x.Id,peace) && (!peace || regions.Any(t=>t.Nation==x.Id)));
        var region=term==0?regions.Where(t=>!peace || t.Nation==ally?.Id).OrderByDescending(t=>t.Capital).FirstOrDefault():
            regions.FirstOrDefault(t=>t.Id==V("region"));
        string duty=peace?"Deploy a supplied, halted soldier near the host in peacetime. Both treaties must remain valid.":
            "Staff the agreed home region with a supplied, halted soldier. A joint war strengthens the pact.";
        string partner=term>0 && (uint)id<State.Nations.Count?State.Nations[id].Name:ally?.Name??"none";
        DefenceDetail(n,b,peace?"The peacekeeping mandate":"Mutual defence districts",
            $"Liaison {delegateNow?.PersonalName??"vacant"} · Partner {partner} · Region {region?.Name??"unavailable"} · Term {term} days · Attendance {V("served")}/3 · Completed {V("missions")}\n"+
            $"{duty} Stay within {24+4*grade} m for three reviews. Access is checked daily. No army orders are issued.",
            peace?"Fulfil two peacekeeping mandates":"Staff two allied defence plans",V("missions")>=2,
            V("strain")>0?"An undertaking failed. Publish an after-action report before renewal.":null);
        b.Offer("liaison",peace?"Appoint a neutral liaison":"Name a defence liaison","A willing civilian supports diplomatic negotiations.",1,
            delegateNow!=null?"A liaison is serving.":volunteer==null?"No available volunteer.":null,74,()=>
            {Set("liaison",volunteer!.Id);return $"{volunteer.PersonalName} accepted the appointment.";});
        b.Offer(peace?"mandate":"coordinate",peace?"Accept the allied mandate":"Agree a regional plan",
            peace?"Requires a visible town in a peaceful ally granting military access.":"Requires a defensive ally. Home station maintenance diverts trade.",
            peace?4:3,term>0?"An undertaking is active.":delegateNow==null?"Choose a liaison.":V("strain")>0?"Conduct an inquiry.":
            ally==null || region==null?peace?"No peaceful ally with an access agreement and visible town.":"Need an active alliance and home settlement.":null,
            region!=null && _people.Around(region.Center,40).Any(c=>DefenceWatch(c,n,region.Center,24+4*grade))?85:0,()=>
            {
                Set("ally",ally!.Id+1);Set("region",region!.Id);Set("days",7+grade);Set("served",0);Set("assistance",0);
                return $"{ally.Name} · {region.Name} · {7+grade} days.";
            });
        b.Offer("withdraw","Withdraw the undertaking","Close the undertaking and lose three authority. Treaties remain intact.",0,term==0?"No active undertaking.":null,0,()=>
        {Set("days",0);Set("served",0);s.Legitimacy=Math.Max(0,s.Legitimacy-3);return "Deployment commitments released.";});
        b.Offer("report","Publish the inquiry","Accept responsibility and reopen the office at a cost of two authority.",0,V("strain")==0?"No outstanding inquiry.":null,94,()=>
        {Set("strain",0);s.Legitimacy=Math.Max(0,s.Legitimacy-2);return "Allied inquiry closed.";});
    }

    private void DefenceHome(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        int grade=DefenceGrade(n),days=V("days"),strain=V("strain");
        IEnumerable<Settlement> Towns()=>State.Settlements.Values.Where(t=>t.Nation==n.Id && t.AbandonedDay==null);
        switch(s.Number)
        {
            case 185:
            {
                var district=DefenceTown(n,V("district"));
                var town=Towns().OrderByDescending(t=>Occupant(t)!=null).ThenBy(t=>t.Loyalty).FirstOrDefault();
                var steward=Competitor(n,V("local"));
                var volunteer=Trials(n).FirstOrDefault(c=>c.AgentMission==0 && c.Unit==null && c.Happiness>=50 && c.Migration==null);
                DefenceDetail(n,b,"Civil resistance register",$"District {district?.Name??"vacant"} · Coordinator {steward?.PersonalName??"vacant"} · Relief funds {V("aid")}/9 · Occupied reviews {V("held")} · Strain {strain}/6\n"+
                    "A local network can protect loyalty under occupation. One grant is consumed daily during occupation. Four days of strain suspend support.",
                    "Protect an occupied district for four days",V("held")>=4,strain>=4?"Volunteers need respite. Suspend local activity.":null);
                b.Offer("network","Charter local resistance",$"Choose {town?.Name??"a district"} under a willing coordinator. Prioritise occupied towns. Seed two relief grants.",3,
                    town==null || volunteer==null?"Needs a volunteer and active district.":district!=null && steward!=null?"An active network exists.":null,73,()=>
                {Set("local",volunteer!.Id);Set("district",town!.Id);Set("aid",2);return $"{volunteer.PersonalName} undertook relief in {town.Name}.";});
                b.Offer("aid","Replenish relief funds",$"Reimburse volunteers for up to {3+grade} days of household support.",3,
                    district==null || V("aid")>=9?"Need an active district and room for grants.":null,V("aid")<=1?87:0,()=>
                {Set("aid",Math.Min(9,V("aid")+3+grade));return "Local relief funded.";});
                b.Offer("shift","Transfer to the threatened district","Retain remaining grants. Lose two loyalty in the former district.",1,
                    district==null || town==null || district==town?"No alternative district.":null,town!=null && Occupant(town)!=null?80:0,()=>
                {district!.Loyalty=Math.Max(0,district.Loyalty-2);Set("district",town!.Id);return $"Relief moved to {town.Name}.";});
                b.Offer("rest","Rest the district","Suspend support for two days to clear strain.",0,strain==0?"No strain.":null,strain>=4?97:0,()=>
                {Set("days",2);Set("strain",0);return "Civic volunteers took leave.";});
                break;
            }
            case 186:
            {
                var captain=DefenceCaptain(n,V("ship"),V("captain"));
                var fleet=State.Vessels.Values.Where(v=>v.Nation==n.Id && v.Health>0 && HasCrew(v)).OrderByDescending(v=>v.Kind==VesselKind.Warship).Take(3).ToArray();
                DefenceDetail(n,b,"The naval council",$"Captain {captain?.PersonalName??"vacant"} · Hull #{V("ship")} · Duties {V("seaDays")} days · Brief {V("brief")} · Inactivity {strain}/6\n"+
                    "Patrol, escort or sail a crewed flagship. After three active days the captain has first claim at officer succession. Brief 1 favours navigation, 2 favours trade.",
                    "Give a captain six days of active command",V("seaDays")>=6,strain>=4?"A grounded or lost command has discredited the council. Relieve the captain.":null);
                b.Offer("admiralty","Open the admiralty",$"Authorise a flagship and accelerate shipbuilding for {6+grade} days.",4,V("admiralty")>0?"Admiralty established.":null,71,()=>
                {Set("admiralty",1);Set("days",6+grade);return "Flag office established.";});
                foreach(var ship in fleet)
                {
                    var sailor=ship.Crew.Select(id=>DefenceCaptain(n,ship.Id,id)).OfType<Citizen>().MaxBy(c=>c.ServiceDays);
                    if(sailor==null)continue;
                    b.Offer("flag-"+ship.Id,$"Commission {sailor.PersonalName}",$"{ship.Kind} #{ship.Id} becomes politically responsible for fleet operations.",1,
                        V("admiralty")==0?"Open the admiralty.":V("captain")>0?"Relieve the previous captain.":null,80,()=>
                    {Set("captain",sailor.Id);Set("ship",ship.Id);Set("brief",1);Set("seaDays",0);Set("mate",0);return $"{sailor.PersonalName} chairs the fleet council.";});
                }
                b.Offer("brief","Change the captain’s brief","Switch between navigation and merchant protection. Trade and sailing compete for resources.",0,
                    captain==null?"Commission a captain.":null,0,()=>{Set("brief",3-V("brief"));return "The council revised its political priorities.";});
                b.Offer("relieve","Relieve the captain","End political duties and clear inactivity. Crew assignments and orders remain intact.",0,
                    V("captain")==0?"No appointment.":null,strain>=4?98:0,()=>{Set("captain",0);Set("ship",0);Set("brief",0);Set("strain",0);Set("seaDays",0);Set("mate",0);return "Command returned to the admiralty.";});
                break;
            }
            case 187:
            {
                int plans=V("plans");
                var town=Towns().FirstOrDefault(t=>Enumerable.Range(0,plans).All(i=>V("area"+i)!=t.Id));
                string name(int i)=>V("trigger"+i)==1?"siege":"food shortage";
                string plansNow=string.Join(" · ",Enumerable.Range(0,plans).Select(i=>$"{DefenceTown(n,V("area"+i))?.Name??"lost"} ({name(i)})"));
                DefenceDetail(n,b,"Theatre contingencies",$"Plans {plans}/3 · Reserve releases {V("reserves")}/9 · Responses {V("responses")} · {plansNow}\n"+
                    "Each plan checks its trigger daily. One reserve release protects four loyalty and activates repairs or hauling for three days.",
                    "Activate plans in two different theatres",V("theatres")>=2,strain>0?"Contingency exhausted. Replenish reserves or stand down.":null);
                foreach(bool siege in new[]{true,false})
                    b.Offer(siege?"plan":"scarcity",siege?"Draft a siege contingency":"Draft a supply contingency",
                        $"Assign {town?.Name??"a free district"}. Trigger on {(siege?"a local siege":"meal coverage below 95%")}. Include two reserve releases.",3,
                        town==null || plans==3?"No free theatre.":null,siege?80:71,()=>
                        {Set("area"+plans,town!.Id);Set("trigger"+plans,siege?1:2);Add("plans");Set("reserves",Math.Min(9,V("reserves")+2));return $"Plan approved in {town.Name}.";});
                b.Offer("supply","Fund contingency reserves",$"Purchase up to {3+grade} releases and clear any delivery crisis.",3,
                    V("reserves")==9?"Reserve full.":null,V("reserves")<2?89:0,()=>{Set("strain",0);Set("reserves",Math.Min(9,V("reserves")+3+grade));return "Contingency reserve replenished.";});
                b.Offer("standdown","Stand down the last theatre","Free one plan slot and surrender up to two reserves.",0,plans==0?"No plan.":null,0,()=>
                {if(V("priority")==V("area"+(plans-1)))Set("priority",0);Add("plans",-1);Set("reserves",Math.Max(0,V("reserves")-2));Set("strain",0);return "The last theatre stood down.";});
                break;
            }
            case 188:
            {
                var guard=DefenceOfficer(n,V("guard"));
                var nominee=V("guard")>0?null:ReviewRoster(n.Id).Where(c=>DefenceFit(c,n) && c.Id!=n.Leader?.Citizen).MaxBy(c=>c.Experience);
                DefenceDetail(n,b,"The watch of honour",$"Insignia {V("insignia")}/4 · Guard {guard?.PersonalName??"vacant"} · Days remaining {days} · Watches {V("watches")}/3 · Honours {V("honours")}\n"+
                    $"A supplied guard must halt outside combat within {18+grade*3} m of the capital for three reviews. A failed watch damages political standing.",
                    "Fulfil two watches of honour",V("honours")>=2,strain>0?"The watch failed. Account for the missed obligation.":null);
                b.Offer("insignia","Commission insignia","Prepare two awards for the guard.",2,V("insignia")>2?"Enough insignia.":null,V("insignia")==0?75:0,()=>
                {Add("insignia",2);return "Two insignia commissioned.";});
                b.Offer("investiture","Confer the capital sash",$"{nominee?.PersonalName??"A soldier"} receives the sash and a six-day obligation.",3,
                    days>0 || strain>0?"Settle the previous obligation.":nominee==null || V("insignia")==0?"Requires a soldier and an insignia.":null,
                    nominee!=null && DefenceWatch(nominee,n,n.Capital,18+grade*3)?84:0,()=>
                {Set("guard",nominee!.Id);Set("days",6);Set("watches",0);Set("substitute",0);Add("insignia",-1);return $"{nominee.PersonalName} assumed the watch.";});
                b.Offer("pardon","Pardon a missing watch","Recall the sash, losing four authority. An unfinished watch is cancelled.",0,
                    days==0 && strain==0?"No obligation.":null,strain>0?96:0,()=>{Set("days",0);Set("guard",0);Set("strain",0);s.Legitimacy=Math.Max(0,s.Legitimacy-4);return "The watch was pardoned.";});
                break;
            }
            case 189:DefencePact(n,b,true);break;
            case 190:
            {
                int layers=V("layers");
                var hall=SitesForTemple(n);
                var door=hall==null?n.Capital:BuildingEntrance(hall);
                float local=hall==null?0:HasLocalInventories?AvailableNearby(n.Id,R.Wood,door):n.Amount(R.Wood);
                var siege=Towns().FirstOrDefault(UnderSiege);
                DefenceDetail(n,b,"Fallback districts",$"Defence layers {layers}/3 · Reserve {V("supplies")}/9 · Threat {siege?.Name??(n.SeatLostDay>0?"seat lost":"none")} · Evacuees {V("evacuated")} · Spare beds {Math.Max(0,Beds(n.Id)-Population(n.Id))}\n"+
                    "Each layer improves fortification. During a siege supplies support repairs. Evacuation uses only permitted domestic journeys with available shelter and real food.",
                    "Prepare three layers and dispatch a household",layers==3 && V("evacuated")>0,strain>0?"Emergency stores depleted. Reopen shelter supplies.":null);
                b.Offer("shelter","Prepare a shelter layer","Consume four local wood. Strengthen fortifications and prepare two reserve days at a cost to trade.",4,
                    layers>=3?"All layers prepared.":local<4?"Deliver wood to the capital.":null,72,()=>
                    {
                        if(SpendNear(n.Id,R.Wood,4,door)<3.999f)return "Wood delivery interrupted.";
                        Add("layers");Set("supplies",Math.Min(9,V("supplies")+2));Set("strain",0);
                        return "A fallback layer was completed.";
                    });
                b.Offer("sustain","Restock emergency shelters",$"Fund up to {3+grade} additional days of repairs.",2,V("supplies")>=9?"Reserve full.":null,
                    strain>0?96:layers>0 && V("supplies")<2?78:0,()=>
                {Set("supplies",Math.Min(9,V("supplies")+3+grade));Set("strain",0);return "Emergency stores reopened.";});
                b.Offer("evacuate","Dispatch a household","Request an additional permitted household departure. Keep protected workers at their posts. A blocked route consumes the decision only.",0,
                    siege==null || layers==0 || V("supplies")==0?"Needs a supplied shelter and active siege.":!PermitHouseholdTravel(n.Id,siege.Id,false)?"Permit household evacuation in town administration.":null,89,()=>
                    {
                        var (plan,trip)=PlanEscape(siege!,0,domesticOnly:true);
                        if(trip==null)return plan.Problem??"No safe route.";
                        if(PreserveServices(trip.Family) is {} problem)return problem;
                        StartJourney(n.Id,trip,plan.Food,siege!);Add("supplies",-1);Add("evacuated",trip.Family.Length);
                        return $"Household #{plan.Household} set out from {siege!.Name}.";
                    });
                b.Offer("dismantle","Release a fallback layer","Remove one layer and its trade burden. Materials cannot be reclaimed.",0,layers==0?"No layer.":null,0,()=>
                {Add("layers",-1);if(layers==1){Set("strain",0);Set("haven",0);Set("days",0);}return "One fallback layer closed.";});
                break;
            }
        }
    }
}
