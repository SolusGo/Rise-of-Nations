using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private Citizen? ServingDirector(Nation n,int id) =>
        id>0 && id!=n.Leader?.Citizen && State.Citizens.TryGetValue(id,out var c) && CanServe(c,n.Id)?c:null;

    private int StaffReach(Nation n)=>MandateEra(n) switch{0=>16,1=>29,2=>45,3=>75,_=>125};
    private bool StaffConnected(Nation n,Citizen a,Citizen b)=>a.Embarked==0&&b.Embarked==0&&
        a.Field is not {Routed:true}&&b.Field is not {Routed:true}&&a.Position.DistanceTo(b.Position)<=StaffReach(n);
    private Citizen? SecondCommand(Nation n,int id,int primary)=>id!=primary&&ServingDirector(n,id) is {} c&&
        FieldFit(c,n.Id)&&c.Happiness>=45&&c.Hunger<20&&c.UnpaidServiceDays==0&&c.Field is not {Routed:true}&&
        InWing(c)?.Officer==id?c:null;

    // The inspectorate follows command of troops. A change in political
    // influence never silently overrides a player's field appointments.
    private Citizen? PrincipalCommander(Nation n,out int strength)
    {
        strength=0;
        Citizen? result=null;
        foreach(var w in FieldArmy.Wings.Values)
        {
            if(w.Nation!=n.Id || w.Members.Count<=strength || ServingDirector(n,w.Officer) is not {} officer ||
                !FieldFit(officer,n.Id) || officer.Field?.Wing!=w.Id)continue;
            result=officer;
            strength=w.Members.Count;
        }
        return result;
    }

    private bool HoldsAudience(Nation n) => n.SeatLostDay==0 && n.Leader is {} office &&
        State.Citizens.TryGetValue(office.Citizen,out var c) && CanServe(c,n.Id) &&
        c.Health>=35 && c.Embarked==0 && c.Position.DistanceTo(n.Capital)<=35;

    private void CommanderDay(Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int amount)=>s.Set(key,amount);
        switch(s.Number)
        {
            case 57:
            {
                if(V("operations")==0)break;
                var field=ServingDirector(n,V("operations"));
                var supply=ServingDirector(n,V("logistics"));
                if(field==null || supply==null)
                {
                    Set("operations",0);Set("logistics",0);Set("programme",0);Set("planDays",0);
                    Set("fieldLoyalty",0);Set("supplyLoyalty",0);Set("exerciseDay",0);
                    Minute(n,"Vacant command","A director left service. Reconstitute the joint staff.",-3);
                    break;
                }
                int Loss(Citizen c)=>1+(c.Hunger>=20 || c.UnpaidServiceDays>0?3:0)+(c.Happiness<40?2:0);
                Set("fieldLoyalty",Math.Max(0,V("fieldLoyalty")-Loss(field)));
                Set("supplyLoyalty",Math.Max(0,V("supplyLoyalty")-Loss(supply)));
                if(V("exerciseDay")>0&&V("exerciseDay")<=Day)
                {
                    bool joined=StaffConnected(n,field,supply)&&field.UnpaidServiceDays==0&&supply.UnpaidServiceDays==0;
                    Set("exerciseDay",0);
                    if(joined)
                    {
                        Set("fieldLoyalty",Math.Min(100,V("fieldLoyalty")+12));
                        Set("supplyLoyalty",Math.Min(100,V("supplyLoyalty")+12));
                        field.Happiness=Math.Min(100,field.Happiness+3);supply.Happiness=Math.Min(100,supply.Happiness+3);
                        s.Add("musters",1);
                    }
                    else Set("supplyLoyalty",Math.Max(0,V("supplyLoyalty")-8));
                    ExecutiveRecord(n,"Staff exercise",joined?$"{field.PersonalName} and {supply.PersonalName} completed a combined rehearsal.":"Separated or unpaid directors failed to muster. Supply loyalty −8.",field.Id,joined?2:-2);
                }
                if(V("planDays")>0)s.Add("planDays",-1);
                if(Math.Min(V("fieldLoyalty"),V("supplyLoyalty"))<30)
                {
                    Set("programme",0);Set("planDays",0);
                }
                break;
            }
            case 58:
            {
                if(V("oath")==0)break;
                var officer=PrincipalCommander(n,out int strength);
                if(V("rival")!=(officer?.Id??0))
                {
                    Set("counter",0);Set("watch",0);
                    Set("rival",officer?.Id??0);
                    Set("power",officer==null?0:Math.Min(40,10+strength));
                    if(officer!=null)Minute(n,"Command review",$"{officer.PersonalName} now commands the largest independent wing of {strength}.");
                }
                if(V("standDown")>0)s.Add("standDown",-1);
                if(officer==null)break;
                bool watched=V("watch")>0;
                if(watched&&SecondCommand(n,V("counter"),officer.Id)==null)
                {
                    watched=false;Set("watch",0);Set("counter",0);
                    ExecutiveRecord(n,"Countersignature withdrawn","The independent command is no longer able to supervise the staff.",officer.Id,-2);
                }
                if(watched){s.Add("watch",-1);if(V("watch")==0)Set("counter",0);}
                int loss=1+(officer.UnpaidServiceDays>0?5:0)+(officer.Hunger>=20?3:0)+(officer.Field!.Routed?4:0);
                Set("allegiance",Math.Max(0,V("allegiance")-loss));
                Set("power",Math.Clamp(V("power")+(watched?-4:2+Math.Min(6,strength/5)),0,100));
                if(V("power")>=75 && V("allegiance")<50)
                {
                    Set("standDown",5);Set("power",35);
                    s.Legitimacy=Math.Max(0,s.Legitimacy-10);
                    s.Add("mutinies",1);
                    ExecutiveRecord(n,"Mutiny in the staff",$"{officer.PersonalName} challenged the high command. Training is disrupted for five days.",officer.Id,-6);
                }
                else if(V("allegiance")>=60 && V("power")<55 && V("standDown")==0)s.Add("secureDays",1);
                break;
            }
            case 59:
            {
                int owner=V("sealHolder"),authority=V("authority");
                if(owner==0)break;
                bool covered=V("understudy")==n.Ministry.Deputy && ServingDirector(n,n.Ministry.Deputy)!=null;
                bool changed=n.Leader!=null && owner!=n.Leader.Citizen;
                bool present=HoldsAudience(n);
                int delay=V("backlog");
                if(V("warrants")>0&&(!covered||changed||Day>V("warrantEnd")))
                {
                    Set("warrants",0);
                    ExecutiveRecord(n,"Warrants returned",changed?"The old ruler’s instruments expired on transfer.":"The deputy’s remaining warrants lapsed.");
                }
                if(changed)
                {
                    int disruption=authority*(covered || n.Leader!.Citizen==V("understudy")?1:3);
                    delay+=disruption;
                    authority/=2;
                    Set("authority",authority);Set("sealHolder",n.Leader!.Citizen);Set("expedite",0);
                    if(!covered)Set("understudy",0);
                    ExecutiveRecord(n,"Transfer of the seal",$"The new executive inherited {disruption} days of delayed business.",trust:-disruption);
                }
                if(!present && authority>0)
                {
                    if(V("warrants")>0&&covered)
                    {
                        s.Add("warrants",-1);s.Add("authorised",1);delay=Math.Max(0,delay-1);
                        s.Trust=Math.Max(0,s.Trust-1);
                        ExecutiveRecord(n,"A deputy signed","One sealed warrant used during the ruler’s absence. Trust −1.",V("understudy"));
                    }
                    else delay+=Math.Max(0,authority-(covered?2:0));
                    Set("expedite",0);
                }
                else if(!changed && delay>0)delay-=covered?2:1;
                Set("backlog",Math.Clamp(delay,0,15));
                if(V("expedite")>0)s.Add("expedite",-1);
                if(V("backlog")==0 && present && V("authority")>=2)s.Add("orderly",1);
                break;
            }
        }
    }

    private void CommanderBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Shift(string key,int delta)=>Set(key,Math.Clamp(V(key)+delta,0,100));
        void Offer(string id,string label,string detail,int gold,int priority,Action apply,string? block=null)
            =>b.Offer(id,label,detail,gold,block,priority,()=>{apply();return detail;});
        switch(s.Number)
        {
            case 57:
            {
                var field=ServingDirector(n,V("operations"));
                var supply=ServingDirector(n,V("logistics"));
                bool vacant=field==null || supply==null;
                int f=V("fieldLoyalty"),p=V("supplyLoyalty"),low=Math.Min(f,p);
                Citizen? first=null,second=null;
                int high=-1,next=-1;
                // Pick senior field officers first, then soldiers, veterans
                // and founding civilians. Only seek nominees for a vacancy.
                if(vacant || V("programme")==0 && V("planDays")==0)
                foreach(var c in ReviewRoster(n.Id))
                {
                    if(!CanServe(c,n.Id) || c.Id==n.Leader?.Citizen)continue;
                    int rank=(InWing(c)?.Officer==c.Id?3000:c.Unit!=null?2000:c.ServiceDays>0?1000:0)+Math.Min(c.ServiceDays,999);
                    if(rank>high){next=high;second=first;high=rank;first=c;}
                    else if(rank>next){next=rank;second=c;}
                }
                b.Describe("Joint staff",
                    $"Field · {field?.PersonalName??"vacant"} ({f})    Supply · {supply?.PersonalName??"vacant"} ({p})\n"+
                    $"Plans {V("plans")} · defence days {V("planDays")}. Loyalty falls daily, faster with hunger, low happiness or arrears. Below 30 either director can halt work.");
                b.Badge("A united general staff",!vacant && V("plans")>=3 && low>=50);
                if(!vacant && low<30)b.Warn("Staff boycott. Mediate or fund the disaffected command.");
                if(!vacant)
                {
                    int range=StaffReach(n);
                    int due=V("exerciseDay");
                    Offer("rehearsal","Rehearse a combined defence",
                        $"Use two wood at the capital for practice equipment. In two days both directors must be paid, available and within {range} tiles of each other. Each gains 12 loyalty and three happiness. Failure costs eight supply loyalty and two trust.",
                        2,low<58?9:0,()=>{
                            SpendNear(n.Id,Resource.Wood,2,n.Capital);Set("exerciseDay",Day+2);
                        },due>0?$"Current exercise due day {due}.":!StaffConnected(n,field!,supply!)?"Bring the commanders into communication range.":
                            !CanPayNearby(n.Id,new(){[Resource.Wood]=2},n.Capital)?"Two wood required at the capital.":null);
                }
                Offer("staff","Commission the directors",
                    $"Appoint {first?.PersonalName??"—"} and {second?.PersonalName??"—"} at 55 loyalty each. Officers and veterans have precedence.",5,vacant?12:0,
                    ()=>{Set("operations",first!.Id);Set("logistics",second!.Id);Set("fieldLoyalty",55);Set("supplyLoyalty",55);Set("programme",0);Set("planDays",0);Set("exerciseDay",0);},
                    !vacant && (first==null || first.Id==field!.Id && second?.Id==supply!.Id)?"Staff in office.":second==null?"Two other adults required.":null);
                Offer("field","Prioritise field exercises","Field loyalty +18, supply −6. Training +10%, hauling −5% until priorities change.",4,
                    f<=p && f<65?7:0,()=>{Shift("fieldLoyalty",18);Shift("supplyLoyalty",-6);Set("programme",1);},vacant?"Staff required.":null);
                Offer("supply","Rebuild supply lines","Supply loyalty +18, field −6. Hauling +10%, training −5% until priorities change.",4,
                    p<f && p<65?7:0,()=>{Shift("supplyLoyalty",18);Shift("fieldLoyalty",-6);Set("programme",2);},vacant?"Staff required.":null);
                Offer("joint","Ratify a joint defence plan","Both loyalties −10. Replace priorities with six days of +10% fortification and +5% training.",6,10,
                    ()=>{s.Add("plans",1);Set("programme",0);Set("planDays",6);Shift("fieldLoyalty",-10);Shift("supplyLoyalty",-10);},
                    vacant || low<55 || Math.Abs(f-p)>15?"Both directors need 55 loyalty and a gap of 15 or less.":V("planDays")>0?"Plan in force.":null);
                Offer("mediate","Convene a truce","Equalise both loyalties at their average plus 10. End any one-sided priority.",7,low<40 || Math.Abs(f-p)>15?11:0,
                    ()=>{int accord=Math.Min(100,(f+p)/2+10);Set("fieldLoyalty",accord);Set("supplyLoyalty",accord);Set("programme",0);},vacant?"Staff required.":null);
                break;
            }
            case 58:
            {
                var officer=PrincipalCommander(n,out int strength);
                int loyalty=V("allegiance"),power=V("power");
                string? block=V("oath")==0?"Open the register.":officer==null?"Form a wing led by someone outside the executive.":
                    officer.Id!=V("rival")?"Command review at dawn.":null;
                b.Describe("Inspectorate of the army",
                    $"{officer?.PersonalName??"No independent command"} · {strength} troops · allegiance {loyalty} · rival power {power}\n"+
                    $"Inspections {V("inspections")} · secure days {V("secureDays")} · disrupted days {V("standDown")}. Larger wings build power faster. Routing, hunger and unpaid service erode allegiance. Training +8% at 60+ allegiance and under 55 power with a commander, −15% during disruption.");
                b.Badge("No rival to the marshal",V("secureDays")>=10 && V("inspections")>=2);
                if(V("standDown")>0)b.Warn("Training disrupted. Settle with the officers or wait for the secretariat to return.");
                else if(power>=65 && loyalty<55)b.Warn("At 75 power and under 50 allegiance a rival can challenge the marshal.");
                if(officer!=null)
                {
                    var second=FieldArmy.Wings.Values.Where(w=>w.Nation==n.Id&&w.Officer!=officer.Id)
                        .Select(w=>SecondCommand(n,w.Officer,officer.Id)).FirstOrDefault(c=>c!=null);
                    int duration=2+MandateEra(n);
                    Offer("countersign","Separate command accounts",
                        $"Assign {second?.PersonalName??"a second officer"} to countersign orders for {duration} days. Power falls by four each day while both independent commands remain. Pay two gold to the second officer and concede six allegiance. Troop orders remain intact.",
                        4,power>=42&&loyalty>=55?13:0,()=>{
                            Set("counter",second!.Id);Set("watch",duration);second.Wealth+=2;Shift("allegiance",-6);s.Add("divisions",1);
                        },block??(V("watch")>0?$"Oversight active for {V("watch")} more days.":second==null?"A second willing field officer must command a separate wing.":null));
                }
                Offer("oath","Open the oath register","Begin oversight at 65 allegiance. The largest independent command reports at dawn.",4,12,
                    ()=>{Set("oath",1);Set("allegiance",65);},V("oath")>0?"Register open.":null);
                Offer("patronage","Award a command stipend","Allegiance +22 and rival power +12. The officer receives two gold.",6,loyalty<61?9:0,
                    ()=>{Shift("allegiance",22);Shift("power",12);officer!.Wealth+=2;},block);
                Offer("inspect","Inspect command accounts","Reduce power by 22 at a cost of 5 allegiance.",3,power>=43?10:0,
                    ()=>{Shift("power",-22);Shift("allegiance",-5);s.Add("inspections",1);},block??(power<15?"No material influence to investigate.":null));
                Offer("rotate","Rotate the staff secretariat","Rival power −40, allegiance −12. Lose two days of training efficiency. Field orders remain intact.",0,power>=70?11:0,
                    ()=>{Shift("power",-40);Shift("allegiance",-12);Set("standDown",Math.Max(2,V("standDown")));},block??(power<35?"Needs 35 rival power.":null));
                Offer("amnesty","Settle with the officers","End disruption and restore allegiance to at least 65. Concede 10 power and lose four legitimacy.",7,12,
                    ()=>{Set("standDown",0);Set("allegiance",Math.Max(65,loyalty));Shift("power",10);s.Legitimacy=Math.Max(0,s.Legitimacy-4);},
                    V("standDown")==0 && loyalty>=40 || V("oath")==0?"No breakdown to resolve.":null);
                break;
            }
            case 59:
            {
                int authority=V("authority"),delay=V("backlog");
                bool present=HoldsAudience(n),pending=V("sealHolder")!=0 && V("sealHolder")!=n.Leader?.Citizen;
                var deputy=ServingDirector(n,n.Ministry.Deputy);
                var nominee=deputy;
                if(nominee==null)
                    foreach(var c in ReviewRoster(n.Id))
                        if(CanServe(c,n.Id) && c.Id!=n.Leader?.Citizen){nominee=c;break;}
                string? block=pending?"Await transfer of the seal at dawn.":!present?"The ruler must hold an audience.":null;
                b.Describe("The executive seal",
                    $"{n.Leader?.Name??"Vacant"} · {(present?"holding audience":"absent")} · deputy {deputy?.PersonalName??"none"}\n"+
                    $"Authority {authority}/3 · directives {V("directives")} · expedited days {V("expedite")} · backlog {delay}/15. Each absent day adds one delay per authority. Stay within 35 tiles of the capital with 35 health and a functioning seat.");
                b.Badge("An orderly secretariat",V("directives")>=3 && V("orderly")>=10 && delay==0);
                if(delay>=6)b.Warn("Delayed orders are obstructing construction. Devolve powers or restore the civil service.");
                int duration=MandateEra(n)+1;
                Offer("warrants","Leave sealed warrants",
                    $"Give the trained deputy {duration} warrants for the next seven days. Each absent day uses one, prevents delay and clears one backlog at the cost of one trust. Unused warrants lapse on succession.",
                    3,authority==3?7:0,()=>{Set("warrants",duration);Set("warrantEnd",Day+7);},
                    block??(authority<2?"Requires two authority.":deputy==null||V("understudy")!=deputy.Id?"Train a deputy first.":V("warrants")>0?$"{V("warrants")} warrants remain through day {V("warrantEnd")}.":null));
                Offer("seal","Centralise the seal","Gain one authority. Each level grants +3% construction while clear of delays and costs one happiness.",4,authority<2?8:0,
                    ()=>{Set("authority",authority+1);Set("sealHolder",n.Leader!.Citizen);},block??(authority>=3 || delay>0?"Requires room for authority and a clear desk.":null));
                Offer("directive","Issue a personal directive","Expedite construction and industry by 8% for four days. Lose two public trust.",3,9,
                    ()=>{s.Add("directives",1);Set("expedite",4);s.Trust=Math.Max(0,s.Trust-2);},
                    block??(authority<2 || delay>0 || V("expedite")>0?"Needs two authority, no backlog and no active directive.":null));
                Offer("deputy","Entrust a deputy",$"Train {nominee?.PersonalName??"—"} to cover two levels of absence, double recovery and cushion succession.",6,10,
                    ()=>{DesignateSuccessor(n.Id,nominee!.Id,true);Set("understudy",nominee!.Id);},
                    nominee==null?"Another adult required.":V("understudy")==nominee.Id && deputy!=null?"Deputy trained.":null);
                Offer("restore","Reopen the civil service","Clear six days of delayed business.",6,delay>=3?12:0,
                    ()=>Set("backlog",Math.Max(0,delay-6)),delay==0?"No delayed business.":null);
                Offer("devolve","Release local warrants","Surrender one authority, cancel directives and clear three days of delays.",0,!present || delay>=5?11:0,
                    ()=>{Set("authority",authority-1);Set("expedite",0);Set("backlog",Math.Max(0,delay-3));},authority==0?"No authority to release.":pending?"Transfer pending.":null);
                break;
            }
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void CommanderEffects(SeatState s,Action<E,float> change)
    {
        switch(s.Number)
        {
            case 57 when s.Read("operations")>0:
                if(s.Read("planDays")>0){change(E.Fortification,.10f);change(E.Training,.05f);}
                if(s.Read("programme")==1){change(E.Training,.10f);change(E.Hauling,-.05f);}
                if(s.Read("programme")==2){change(E.Hauling,.10f);change(E.Training,-.05f);}
                break;
            case 58:
                if(s.Read("standDown")>0)change(E.Training,-.15f);
                else if(s.Read("rival")>0 && s.Read("allegiance")>=60 && s.Read("power")<55)change(E.Training,.08f);
                break;
            case 59:
                change(E.Happiness,-s.Read("authority"));
                change(E.Construction,s.Read("backlog")>0?-.01f*s.Read("backlog"):.03f*s.Read("authority"));
                if(s.Read("expedite")>0){change(E.Construction,.08f);change(E.Industry,.08f);}
                break;
        }
    }
}
