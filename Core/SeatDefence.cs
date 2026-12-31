using R=Sovereign.Core.Resource;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Keep incomplete deliveries at thousandth precision. Never round a
    // partial shift into a whole unit or count the founding stock as output.
    private static int NewOrdnance(Nation n,R supply)=>
        (int)MathF.Floor(Math.Clamp(n.Production[(int)supply],0f,6f)*1000f);
    private int DefenceGrade(Nation n)=>CurrentAge(n.Id) switch {>=14=>4,>=11=>3,>=8=>2,>=5=>1,_=>0};
    private void DefenceDetail(Nation n,SeatBoard b,string title,string report,string goal,bool earned,string? crisis=null)
    {
        string era=DefenceGrade(n) switch {0=>"Messengers",1=>"Relay posts",2=>"Printed orders",3=>"Radio",_=>"Satellite links"};
        b.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era}\n{report}\nGoal · {goal}");
        b.Badge(goal,earned);
        if(crisis!=null)b.Warn(crisis);
    }
    private static bool DefenceFit(Citizen c,Nation n)=>FieldFit(c,n.Id) && c.Adult && c.Field is not {Routed:true} &&
        c.Hunger<45 && c.Health>=40 && c.AgentMission==0;
    private Citizen? DefenceOfficer(Nation n,int id)=>Competitor(n,id) is {} c && DefenceFit(c,n)?c:null;
    private bool DefenceCommander(Nation n,Citizen c)=>DefenceFit(c,n) &&
        State.Companies.TryGetValue(c.Company,out var company) && !company.Archived && company.Nation==n.Id && company.Commander==c.Id;
    private Citizen? DefenceCaptain(Nation n,int hull,int person)=>State.Vessels.TryGetValue(hull,out var ship) &&
        ship.Nation==n.Id && ship.Health>0 && ship.Crew.Contains(person) && State.Citizens.TryGetValue(person,out var c) &&
        c.Embarked==hull && CanServe(c,n.Id)?c:null;
    private Citizen? DefenceNominee(Nation n,IEnumerable<Citizen> candidates)
    {
        var s=n.Seat;
        return s.Number switch
        {
            179 when s.Read("wins")>=2=>candidates.FirstOrDefault(c=>c.Id==s.Read("victor") && DefenceCommander(n,c)),
            186 when s.Read("seaDays")>=3 && DefenceCaptain(n,s.Read("ship"),s.Read("captain")) is {} captain=>
                candidates.FirstOrDefault(c=>c.Id==captain.Id),
            _=>null
        };
    }

    private (Building? Pen,Herd? Horses) DefenceStud(Nation n)
    {
        if(!HasFood)return default;
        var s=n.Seat;
        foreach(var pair in Food.Herds)
        {
            if(s.Read("pen")>0 && s.Read("pen")!=pair.Key || pair.Value.Nation!=n.Id ||
                pair.Value.Species!=StockKind.Horses || pair.Value.Adults<2 || pair.Value.Health<=.45f ||
                !State.Buildings.TryGetValue(pair.Key,out var pen) || pen.Nation!=n.Id || !SiteOperational(pen) ||
                Workers(pen.Id)==0 || SettlementOf(pen) is {} town && Occupant(town)!=null)continue;
            return (pen,pair.Value);
        }
        return default;
    }

    private void DefenceBoard(Nation n,SeatBoard b)
    {
        DefenceRegister(n,b);
        DefenceOperations(n,b);
        OfferCompanyMuster(n,b);
    }

    private void DefenceRegister(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        if(s.Number>=185){DefenceHome(n,b);return;}
        int V(string key)=>s.Read(key);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int amount=1)=>s.Add(k,amount);
        int grade=DefenceGrade(n),days=V("days"),strain=V("strain");
        // Formation and company orders remain the player's. These permissions
        // only affect training, political appointments and audited expenditure.
        switch(s.Number)
        {
            case 179:
            {
                var teams=State.Companies.Values.Where(x=>x.Nation==n.Id && !x.Archived)
                    .Select(x=>DefenceOfficer(n,x.Commander)).OfType<Citizen>()
                    .Where(c=>DefenceCommander(n,c) && DefenceHalt(n,c))
                    .OrderByDescending(c=>c.Id==V("victor")).ThenBy(c=>c.Id).Take(5).ToArray();
                var first=teams.FirstOrDefault();
                var rival=teams.Length>=2?teams[1+V("games")%(teams.Length-1)]:null;
                float Score(Citizen c)=>c.Experience/4+(c.Field?.Drill??0)+(100-c.Fatigue)/4+
                    Math.Min(15,State.Companies[c.Company].Members.Length)+RandomInt(c.Id+Day*17,12);
                DefenceDetail(n,b,"The company games",$"Eligible commanders {teams.Length} · Champion {Competitor(n,V("victor"))?.PersonalName??"none"} · Consecutive wins {V("wins")} · Rivalry {strain}/6\n"+
                    "Company strength, experience, drill and fitness decide the games. Two wins confer first claim at officer succession.",
                    "Win three consecutive games with one commander",V("wins")>=3,strain>=4?"Feuding companies refuse the games. Exchange standards.":null);
                b.Offer("charter","Charter the company games","Open the games and fund a five-day recruitment drive.",1,
                    V("charter")>0?"Games already chartered.":null,71,()=>{Set("charter",1);Set("days",5);return "The federation opened registration.";});
                b.Offer("exercise","Compete for the war staff",$"{first?.PersonalName??"First commander"} and {rival?.PersonalName??"challenger"} gain fatigue. The victor earns experience and an electoral claim.",4,
                    V("charter")==0?"Charter the games.":rival==null?"Two rested company commanders must halt outside combat.":strain>=4?"End the feud.":null,90,()=>
                    {
                        var winner=Score(first!)>=Score(rival!)?first!:rival!;
                        first!.Fatigue+=14;rival!.Fatigue+=14;
                        AddExperience(winner,5+grade);Set("wins",winner.Id==V("victor")?V("wins")+1:1);
                        Set("victor",winner.Id);Set("runner",winner==first?rival!.Id:first!.Id);Add("games");Add("strain",2);Set("days",4+grade);
                        return $"{State.Companies[winner.Company].Name} won under {winner.PersonalName}.";
                    });
                b.Offer("standards","Exchange standards","End feuds and rest the commander corps. Lose two political authority.",0,strain==0?"No rivalry.":null,99,()=>
                {Set("strain",0);s.Legitimacy=Math.Max(0,s.Legitimacy-2);foreach(var c in teams)c.Fatigue=Math.Max(0,c.Fatigue-8);return "Rivalries put aside.";});
                break;
            }
            case 180:
            {
                var (pen,horses)=DefenceStud(n);
                int spare=horses==null?0:Math.Max(0,horses.Adults-Math.Max(2,horses.Protected)-V("reserve"));
                var rider=pen==null?null:ReviewRoster(n.Id).FirstOrDefault(c=>DefenceFit(c,n) &&
                    c.Field is {Horse:0,Dismounted:true,Training:0,WeaponTicks:0} && !HeavyGun(c) && !FootWeapon(Weapon(c)) &&
                    c.Kit?.Equipped!="motor-logistics" && !c.Moving && c.Activity!=Activity.Fighting &&
                    c.Position.DistanceTo(pen.Position)<=35 && SameShore(c.Position,pen.Position));
                DefenceDetail(n,b,"The remount register",$"Programme {days} days · Stud {pen?.Id.ToString()??"unavailable"} · Spare adults {spare} · Remounts {V("remounts")} · Mounted tradition {V("tradition")}/6\n"+
                    "Two healthy adult horses and a staffed pasture advance breeding. Reserve counts exclude protected stock. A mounted parade maintains tradition.",
                    "Maintain six tradition and supply a remount",V("tradition")==6 && V("remounts")>0,strain>=3?"The stud lacks healthy horses. Reassign the programme.":null);
                b.Offer("breed","Fund the breeding programme",$"Support breeding for {6+grade} days. A stud may join later. Demand for timber slows civilian housebuilding.",5,
                    days>0?"Programme funded.":null,pen!=null?76:V("programmes")==0?35:0,()=>
                    {Set("days",6+grade);Set("pen",pen?.Id??0);Add("programmes");return "The stud book opened.";});
                b.Offer("remount","Release a reserve horse","Use one unprotected adult for a halted rider who lost a mount within 35 m. They remain dismounted until ordered.",0,
                    days==0 || spare==0?"Requires an active stud with a spare horse.":rider==null?"No eligible rider near the stud.":null,93,()=>
                    {horses!.Adults--;rider!.Field!.Horse=rider.Field.Wind=100;Add("remounts");return $"New horse issued to {rider.PersonalName}.";});
                var standard=ReviewRoster(n.Id).FirstOrDefault(c=>DefenceFit(c,n) && Rider(c) && c.Fatigue<60 && !c.Moving && c.Activity!=Activity.Fighting);
                b.Offer("parade","Hold the mounted parade","A rested, halted rider gains two tradition at ten fatigue.",1,
                    standard==null?"Requires a mounted standard bearer.":V("tradition")==6?"Tradition at peak.":null,66,()=>
                    {standard!.Fatigue+=10;Set("tradition",Math.Min(6,V("tradition")+2));return $"{standard.PersonalName} led the parade.";});
                b.Offer("release","Close the stud book","Release the grant, clear the shortage and choose another stud later.",0,days==0 && strain==0?"No grant or shortage.":null,strain>=3?99:0,()=>
                {Set("days",0);Set("pen",0);Set("strain",0);Set("reserve",0);return "Breeding grant closed.";});
                break;
            }
            case 181:
            {
                Citizen? gun=null,partner=null;Detachment crew=default;
                var allocated=new HashSet<int>();
                foreach(var wing in FieldArmy.Wings.Values)
                {
                    if(wing.Nation!=n.Id || wing.Packed || wing.DrillMode==BatteryDrill.GunnerOnly)continue;
                    foreach(int id in wing.Members)
                    {
                        if(DefenceOfficer(n,id) is not {} person || !HeavyGun(person) || person.Moving || person.Fatigue>=75 ||
                            person.Activity==Activity.Fighting || person.Field is not {UnderOrders:true} || !ArtilleryReady(person))continue;
                        var loaders=GatherCrew(person,wing,allocated);
                        if(loaders.Count==0)continue;
                        if(gun!=null){partner=person;break;}
                        gun=person;crew=loaders;
                        // A second loader may run the adjacent gun. Reserve
                        // one distinct assistant for each deployment.
                        if(crew.Second!=null)allocated.Remove(crew.Second.Id);
                    }
                    if(partner!=null)break;
                }
                DefenceDetail(n,b,"Battery school",$"Lesson kits {V("kits")}/7 · Gunner {gun?.PersonalName??"none deployed"} · Loaders {crew.Count} · Coordinated days {days} · Strain {strain}/6\n"+
                    "Unpack a wing with a deployed gun and nearby foot soldiers on loading duty. Two eligible guns unlock coordinated practice.",
                    "Certify three crews and coordinate two guns",V("crews")>=3 && V("salvos")>0,strain>=4?"Range fatigue. Suspend drills and inspect the equipment.":null);
                b.Offer("tables","Prepare range tables",$"Prepare {3+grade/2} lesson kits for later use.",2,V("kits")>=3?"Finish existing kits.":null,V("kits")==0?73:0,()=>
                {Add("kits",3+grade/2);return "Range tables prepared.";});
                b.Offer("drill","Certify a gun team","Consume one kit. The deployed gunner and up to two available loaders gain drill and eight fatigue each.",4,
                    V("kits")==0?"Prepare tables.":days>0?"Complete the coordinated exercise.":gun==null?"Deploy a crewed gun.":strain>=4?"Inspect the range.":null,78,()=>
                    {
                        foreach(var c in new[]{gun!,crew.First,crew.Second}.OfType<Citizen>())
                        {c.Field!.Drill=Math.Min(20,c.Field.Drill+3+grade);c.Fatigue=Math.Min(100,c.Fatigue+8);}
                        Set("gun",gun!.Id);Add("kits",-1);Add("crews");Add("strain");
                        return $"{gun.PersonalName} qualified with {crew.Count} loaders.";
                    });
                b.Offer("battery","Coordinate deployed batteries","Spend two lesson kits to increase siege effectiveness for four days. Coordination adds two strain.",2,
                    partner==null || V("gun")!=gun?.Id?"Certify the lead gun and deploy two guns with distinct loaders.":V("kits")<2?"Need two kits.":strain>=4 || days>0?"Rest before the next exercise.":null,86,()=>
                    {Set("pair",partner!.Id);Set("days",4);Add("salvos");Add("strain",2);Add("kits",-2);return "The firing tables were synchronised.";});
                b.Offer("inspect","Inspect the range","Clear drill strain. Current firing tables are withdrawn.",0,strain==0?"No strain.":null,strain>=4?99:0,()=>
                {Set("days",0);Set("strain",0);return "Range certified safe.";});
                break;
            }
            case 182:DefencePact(n,b,false);break;
            case 183:
            {
                var hall=SitesForTemple(n);
                var entry=hall==null?n.Capital:BuildingEntrance(hall);
                R supply=V("material")==0?R.Wood:R.Steel;
                int quota=supply==R.Wood?6:2;
                float stock=hall==null?0:HasLocalInventories?AvailableNearby(n.Id,supply,entry):n.Amount(supply);
                int progress=V("made")*1000+V("partMade");
                bool forecast(int target,R kind)=>NewOrdnance(n,kind)*(4+grade)>=target*1000;
                string schedule=days==0?$"No order · latest daily wood {NewOrdnance(n,R.Wood)/1000f:0.###}, steel {NewOrdnance(n,R.Steel)/1000f:0.###}":
                    $"Deliver through day {Day+days-1} · new production {progress/1000f:0.###}/{quota} {supply} · at capital {stock:0.###}";
                DefenceDetail(n,b,"Ordnance contracts",$"{schedule} · Contracts {V("filled")} · Kits {V("kits")}/12\n"+
                    "Production must be new. Deliver from capital stores before expiry. Tooling slows housebuilding until the order closes.",
                    "Complete three contracts and issue four kits",V("filled")>=3 && V("issued")>=4,strain>=2?"Production promises broken. Renegotiate the backlog.":null);
                foreach(bool steel in new[]{false,true})
                    b.Offer(steel?"steel":"contract",steel?"Order steel fittings":"Contract wooden hafts",steel?$"Supply two newly made steel in {4+grade} reviews for six kits.":$"Supply six newly produced wood in {4+grade} reviews for three kits.",4,
                        days>0?"Finish the open order.":strain>=2?"Renegotiate.":V("kits")>(steel?6:9)?"Issue existing kits.":steel && grade<2?"Needs printed specifications.":null,
                        steel && forecast(2,R.Steel)?80:!steel && forecast(6,R.Wood)?71:0,()=>
                        {Set("days",5+grade);Set("made",0);Set("partMade",0);Set("overtime",0);Set("material",steel?1:0);Add("orders");return "A new production run was commissioned.";});
                if(days>0)
                {
                    int gap=quota*1000-progress,rate=NewOrdnance(n,supply);
                    b.Offer("extend-shift","Authorise two extra shifts",
                        "Extend the open contract by two reviews at a cost of three authority. The tooling penalty continues. Existing output is retained, and the full local shipment is still required.",0,
                        V("overtime")>0?"Already extended this contract.":days>2?"Available in the last two days.":progress==0?"Start production first.":
                        gap==0&&stock>=quota?"The shipment can be accepted now.":s.Legitimacy<3?"Requires three authority.":null,
                        gap>rate*(days-1)&&gap<=rate*(days+1)&&s.Legitimacy>=30?83:0,()=>{
                            Add("days",2);Set("overtime",1);s.Legitimacy-=3;return $"New last delivery day {Day+days+1}. The production target is unchanged.";
                        });
                }
                b.Offer("deliver","Accept the shipment",$"Consume {quota} local {supply} and book service kits.",0,
                    days==0 || V("made")<quota?"Meet the production quota.":stock<quota?"Deliver material to the capital.":null,97,()=>
                    {
                        if(SpendNear(n.Id,supply,quota,entry)<quota-.001f)return "Local deliveries interrupted.";
                        Set("days",0);Set("overtime",0);Add("filled");Add("kits",supply==R.Wood?3:6);return "Ordnance stores accepted the shipment.";
                    });
                var recruit=V("kits")==0?null:_people.Around(n.Capital,24).FirstOrDefault(c=>DefenceFit(c,n) &&
                    c.Position.DistanceTo(n.Capital)<=24 && SameShore(c.Position,n.Capital) && c.Experience<75 && !c.Moving && c.Activity!=Activity.Fighting);
                b.Offer("issue","Issue a mobilisation kit","A halted soldier near the capital below 75 experience gains eight experience.",0,
                    recruit==null?"Requires a kit and an eligible recruit.":null,80,()=>{AddExperience(recruit!,8);Add("kits",-1);Add("issued");return $"{recruit!.PersonalName} trained with a new kit.";});
                b.Offer("settle","Renegotiate the backlog","Close outstanding claims at four political authority.",0,strain==0?"No delayed orders.":null,95,()=>
                {Set("strain",0);s.Legitimacy=Math.Max(0,s.Legitimacy-4);return "Late claims settled.";});
                break;
            }
            case 184:
            {
                var person=State.Citizens.GetValueOrDefault(V("service"));
                var candidate=V("service")>0?null:ReviewRoster(n.Id).FirstOrDefault(c=>DefenceFit(c,n) && c.Id!=n.Leader?.Citizen);
                int debt=V("arrears");
                DefenceDetail(n,b,"The career roll",$"Academy {V("academy")} · {person?.PersonalName??"No career appointment"} · Paid days {V("paid")} · Pension days {days} · Arrears {debt} gold\n"+
                    "A career post supplements normal wages by two gold daily. After three paid days, grant a five-day pension at one gold daily. Treasury reserves are respected.",
                    "Complete a pension in good standing",V("retired")>0 && debt==0,debt>0?"Pay arrears or release future duties.":null);
                b.Offer("academy","Endow the career academy","Authorise one salaried post and reduce the time needed to train troops.",5,V("academy")>0?"Academy established.":null,74,()=>
                {Set("academy",1);return "One career appointment opened.";});
                b.Offer("post","Offer the career post",$"Offer {candidate?.PersonalName??"a soldier"} professional training and supplementary wages.",0,
                    V("academy")==0?"Endow the academy.":candidate==null?"Need an open post and an eligible soldier.":null,n.Treasury>=s.Reserve+12?78:0,()=>
                {Set("service",candidate!.Id);Set("paid",0);Set("promoted",0);Set("frozen",0);return $"{candidate.PersonalName} joined the career roll.";});
                b.Offer("advance","Advance a career","After two paid days grant experience. Salary commitments continue.",2,
                    person==null || !DefenceFit(person,n) || debt>0 || days>0 || V("promoted")>0 || V("paid")<2?"Needs two paid days in active service.":null,82,()=>
                {Set("promoted",1);AddExperience(person!,12+grade);return $"{person!.PersonalName} received advanced instruction.";});
                b.Offer("pension","Convert the post to a pension","Close professional instruction without changing military orders or enlistment.",0,
                    person==null || V("paid")<3 || days>0 || debt>0?"Need three paid days and settled accounts.":null,83,()=>
                {Set("days",5);return "The five-day pension begins tomorrow.";});
                b.Offer("arrears","Pay outstanding arrears",$"Transfer {debt} gold to the named recipient. This may draw down reserves.",0,
                    debt==0 || person==null?"No open claim.":n.Treasury<debt?"Insufficient gold.":null,n.Treasury>=debt+s.Reserve?97:0,()=>
                {n.Spend(R.Gold,debt);person!.Wealth+=debt;Set("arrears",0);Set("frozen",0);return $"Settled {debt} gold.";});
                b.Offer("release","Release future commitments","Close the post and waive remaining claims at a loss of eight political authority.",0,
                    V("service")==0?"No post.":null,debt>=5?93:0,()=>
                {Set("days",0);Set("service",0);Set("arrears",0);Set("paid",0);Set("frozen",0);s.Legitimacy=Math.Max(0,s.Legitimacy-8);return "Career appointment closed early.";});
                break;
            }
        }
    }
}
