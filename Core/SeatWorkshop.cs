using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // One designated line can run unmanned. Every other input, safety and stop check still applies.
    private bool AutomaticWorkshop(Building site)
    {
        var s=State.Nations[site.Nation].Seat;
        return s.Number==328 && s.Read("line")==site.Id && s.Read("service")>0 &&
            site.Design?.Paused!=true && (SettlementOf(site) is not {} town || Occupant(town)==null);
    }
    private void WorkshopBoard(Nation n,SeatBoard b)=>Workshop(n,b);
    private void WorkshopDay(Nation n)=>Workshop(n,null);
    private void Workshop(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int grade=ScienceGrade(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        Building? Site(int id)=>InstitutionSite(n,id);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>x.Nation==n.Id && Site(x.Id)!=null);
        bool Have(R item,int units)=>CanPayNearby(n.Id,new(){[item]=units},n.Capital);
        void Use(R item,int units)=>SpendNear(n.Id,item,units,n.Capital);
        void Head(string title,string text,string badge,bool done,string? warning=null)
        {
            string era=grade switch {0=>"Hand tools",1=>"Guild shops",2=>"Steam drives",3=>"Electric lines",_=>"Digital control"};
            b!.Describe(title,$"{era} · {n.Leader?.Name}\n{text}");b.Badge(badge,done);
            if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string name,string description,int cost,int priority,string? reason,Action callback)=>
            b!.Offer(id,name,description,cost,reason,priority,()=>{callback();return description;});
        switch(s.Number)
        {
            case 321:
            {
                if(b==null){Cool("order");Cool("kit");break;}
                int Gap(B kind)=>Sites().Where(x=>x.Kind==kind).Sum(x=>Math.Max(0,StaffingLimit(x)-Workers(x.Id)));
                int farms=Gap(B.Farm),quarries=Gap(B.Quarry);
                int need=quarries>farms?2:farms>0?1:3;
                string Tool(int t)=>t switch{1=>"sickles",2=>"picks",3=>"framing squares",_=>"none"};
                Head("The tool bench",$"Open jobs · {farms} farm, {quarries} quarry. Order · {Tool(V("trade"))} for {V("order")} days. Issued kits last {V("kit")} more days. Matched {V("supplied")}.",
                    "Tools for three shortages",V("supplied")>=3,V("misfits")>1?"Unused tools need regrinding.":null);
                Act("survey","Survey tool demand","Reserve an order for "+Tool(need)+" for five days.",3,7,V("order")>0?"Fill the current order first.":null,()=>{Set("trade",need);Set("order",5);});
                for(int i=1;i<=3;i++)
                {
                    int k=i;bool match=k==need && k==V("trade");
                    Act("tool"+i,"Issue "+Tool(i),"Spend 3 wood. "+(match?"Fill the most urgent shortage.":"Demand changed. A short trial only."),2,match?9:0,V("order")==0?"Survey first.":!Have(R.Wood,3)?"Gather 3 wood.":null,()=>{
                        Use(R.Wood,3);Set("kit",match?8+grade:2);Set("type",k);Set("order",0);Add(match?"supplied":"misfits");
                    });
                }
                Act("grind","Regrind rejects","Clear the unused inventory.",2,10,V("misfits")==0?"No surplus tools.":null,()=>Set("misfits",0));break;
            }
            case 322:
            {
                if(b==null){Cool("heat");Cool("sealed");if(V("jars")>0 && Day%6==0)Cool("jars");break;}
                Head("The potters' kiln",$"Heat {V("heat")}/4 · fired batches {V("fired")} · jars in stores {V("jars")}/12. One jar breaks every six days.",
                    "A jar for every shelf",V("jars")==12,V("cracks")>=2?"Repeated cold firings have damaged the moulds.":null);
                Act("kiln","Prepare a kiln","Heat the chamber and replace cracked moulds.",5,6,V("heat")>1?"Still hot.":null,()=>{Set("heat",4);Set("cracks",0);});
                Act("fire","Fire storage jars","Use 2 stone and 2 wood. Below two heat the batch cracks.",2,V("heat")>=2?9:0,V("jars")>=12?"The stores are full.":!Have(R.Stone,2)||!Have(R.Wood,2)?"Bring 2 stone and 2 wood.":null,()=>{
                    Use(R.Stone,2);Use(R.Wood,2);
                    if(V("heat")<2)Add("cracks");else{Add("fired");Set("jars",Math.Min(12,V("jars")+4+grade));}Set("heat",0);
                });
                Act("seal","Seal the granaries","Trade three jars for six days of crop protection.",1,4,V("jars")<3||V("sealed")>0?"Need three jars and an unsealed store.":null,()=>{Add("jars",-3);Set("sealed",6);});break;
            }
            case 323:
            {
                int coats=Math.Min(9,(CurrentSeason==Season.Winter?2:1)+s.Census.Unhoused/4);
                if(b==null)
                {
                    Cool("canvas");Cool("warm");
                    if(CurrentSeason==Season.Winter && V("warm")==0 && V("cut")>0)Set("cold",1);
                    break;
                }
                Head("The cloth exchange",$"{CurrentSeason} · {coats} bolts for coats · {V("bolts")}/12 in stock. Warm homes {V("warm")} days · factory orders {V("canvas")} days.",
                    "Homes and mills supplied",V("warm")>0 && V("canvas")>0,V("cold")==1?"Distribute coats before exposure worsens.":null);
                Act("pattern","Commission a clothing pattern","Start with four sample bolts.",4,9,V("cut")>0?"Pattern already filed.":null,()=>{Set("cut",1);Set("bolts",4);});
                Act("loom","Weave another run","Use one textile for eight bolts, or fund hand weaving for three.",Have(R.Textiles,1)?1:5,6,V("cut")==0||V("bolts")>4?"File a pattern and clear the racks.":null,()=>{
                    if(Have(R.Textiles,1)){Use(R.Textiles,1);Add("bolts",8);}else Add("bolts",3);
                });
                Act("coats","Distribute coats",$"Use {coats} bolts for six days of warmth.",1,10,V("warm")>0||V("bolts")<coats?"Wait until coats wear out and stock enough cloth.":null,()=>{
                    Add("bolts",-coats);Set("warm",6);Add("clothed");Set("cold",0);
                });
                Act("canvas","Supply the mills","Divert three bolts to drive belts for eight days.",2,7,V("canvas")>0||V("bolts")<3?"Require a new order and three bolts.":null,()=>{Add("bolts",-3);Set("canvas",8);});break;
            }
            case 324:
            {
                int demand=1+n.Ministry.Cabinet.Count/5;
                if(b==null)
                {
                    if(V("mill")>0 && Day%4==0)
                    {
                        if(V("paper")<demand)Add("backlog");else{Add("paper",-demand);Add("issued");Cool("backlog");}
                    }
                    break;
                }
                Head("The registry mill",$"{n.Ministry.Cabinet.Count} ministers need {demand} reams every fourth day. Paper {V("paper")}/20 · overdue filings {V("backlog")} · deliveries {V("issued")}.",
                    "Six cabinet dispatches",V("issued")>=6&&V("backlog")==0,V("backlog")>1?"Unfiled decisions slow administration.":null);
                Act("mill","Open a paper mill","Begin supplying cabinet offices.",5,6,V("mill")>0?"Mill established.":null,()=>Set("mill",1));
                Act("pulp","Pulp timber","Convert 3 wood to a fresh run of paper.",2,8,V("mill")==0||V("paper")>10?"Open the mill and clear room.":!Have(R.Wood,3)?"Gather 3 wood.":null,()=>{Use(R.Wood,3);Add("paper",6+grade);});
                Act("file","Clear overdue filings",$"Use {demand} reams to clear a missed delivery.",1,10,V("backlog")==0||V("paper")<demand?"Need paper and late filings.":null,()=>{Add("paper",-demand);Cool("backlog");Add("issued");});break;
            }
            case 325:
            {
                if(b==null)
                {
                    Cool("delivery");
                    Set("working",0);
                    if(V("fitted")>0)
                    {
                        if(Site(V("fitted")) is not {} machine){Set("life",0);Set("fitted",0);}
                        else if(SiteOperational(machine)){Set("working",1);Cool("life");}
                    }
                    break;
                }
                var sites=Sites().Where(x=>x.Kind is B.Farm or B.Quarry || Line(x)?.Product!=null).OrderBy(x=>x.Id).ToList();
                Head("Machine tenders",$"Delivery {V("delivery")} days · fitted site #{V("fitted")} · service life {V("life")} shifts · installations {V("upgrades")}.",
                    "Three installations",V("upgrades")>=3,V("fitted")>0&&V("life")==0?"The installed drive is worn out.":null);
                Act("order","Commission an upgrade","Order a new drive for delivery in two days.",6,7,V("order")>0||V("life")>0?"Finish the outstanding contract first.":null,()=>{Set("order",1);Set("delivery",2);});
                foreach(int type in new[]{1,2,3})
                {
                    var site=sites.FirstOrDefault(x=>type==1?x.Kind==B.Farm:type==2?x.Kind==B.Quarry:Line(x)?.Product!=null);
                    Act("fit"+type,type==1?"Install a thresher":type==2?"Fit a rock drill":"Install a flywheel",$"Use 3 wood to equip site #{site?.Id??0} for {12+grade} shifts.",3,5,site==null?"Build this industry first.":V("order")==0||V("delivery")>0?"Await a commissioned drive.":!Have(R.Wood,3)?"Deliver 3 wood.":null,()=>{
                        Use(R.Wood,3);Set("fitted",site!.Id);Set("type",type);Set("life",12+grade);Set("order",0);Add("upgrades");
                    });
                }
                Act("refit","Replace the bearings","Restore six working shifts.",3,4,V("life")>2||Site(V("fitted"))==null?"Requires worn machinery.":null,()=>Set("life",6));break;
            }
            case 326:
            {
                if(b==null){Cool("gauge");break;}
                int tolerance=V("gauge")+V("polish")+grade;
                Head("The inspection room",$"Gauge accuracy {V("gauge")}/8 · polish {V("polish")}/6 · reading {tolerance} · passed {V("certified")} · rejects {V("scrap")}.",
                    "Three high precision seals",V("certified")>=3,V("scrap")>1?"Repeated failures have frozen procurement.":null);
                Act("gauge","Calibrate a gauge","Restore accuracy to eight. One point is lost each day.",4,7,V("gauge")>4?"Gauge still aligned.":null,()=>Set("gauge",8));
                Act("blank","Turn a test blank","Use 2 stone for a component.",1,6,V("blank")>0?"Finish the current blank.":!Have(R.Stone,2)?"Deliver 2 stone.":null,()=>{Use(R.Stone,2);Set("blank",1);});
                Act("hone","Hone the faces","Raise precision by three.",2,tolerance<8?8:0,V("blank")==0||V("polish")>=6?"Need an unfinished component.":null,()=>Add("polish",3));
                Act("seal","Submit to testing","Require a reading of eight or scrap the component.",1,tolerance>=8?10:0,V("blank")==0?"Turn a blank first.":null,()=>{
                    if(tolerance>=8){Add("certified");Cool("scrap");}else Add("scrap");Set("polish",0);Set("blank",0);
                });break;
            }
            case 327:
            {
                if(b==null)break;
                Head("The reclamation yard",$"Debris {V("debris")}/30 · recovered timber {V("recovered")} · sorted sites {V("sites")}. Demolish completed timber structures after opening the depot.",
                    "A second life",V("sites")>0&&V("recovered")>=4,V("debris")==30?"Yard full. New debris will be lost.":null);
                Act("depot","Open a recycling depot","Collect one quarter of timber costs on future demolition.",4,8,V("open")>0?"Depot established.":null,()=>Set("open",1));
                Act("sort","Strip discarded fixtures","Spend one tool to sort three units of scrap.",2,4,V("open")==0||V("debris")>27?"Open a depot with three free slots.":!Have(R.Tools,1)?"Deliver one discarded tool.":null,()=>{Use(R.Tools,1);Add("debris",3);});
                int amount=Math.Min(V("debris"),4+grade);
                var yard=HasLocalInventories?Sites().Where(x=>DepotCapacity(x,R.Wood)-LocalStock(x,R.Wood)>=amount).OrderBy(x=>x.Position.DistanceTo(n.Capital)).ThenBy(x=>x.Id).FirstOrDefault():null;
                bool room=HasLocalInventories?yard!=null:Storage(n.Id,R.Wood)-n.Amount(R.Wood)>=amount;
                Act("recover","Reclaim timber",$"Return {amount} wood to storage.",1,9,amount==0?"Collect demolition debris or strip old tools.":!room?"Clear timber storage first.":null,()=>{
                    if(yard==null)n.Store(R.Wood,amount,Storage(n.Id,R.Wood));
                    else
                    {
                        yard.Inventory??=new float[Nation.ResourceCount];
                        yard.Inventory[(int)R.Wood]+=amount;n.Stock[(int)R.Wood]+=amount;n.ProducedToday[(int)R.Wood]+=amount;
                    }
                    Add("debris",-amount);Add("recovered",amount);
                });break;
            }
            case 328:
            {
                var active=Site(V("line"));
                if(b==null)
                {
                    if(active==null){Set("line",0);Set("service",0);break;}
                    if(V("service")>0 && active.Factory is {} operation)
                    {
                        Add("cycles",Math.Max(0,operation.Batches-V("last")));Set("last",operation.Batches);
                    }
                    Cool("service");break;
                }
                var next=Sites().Where(x=>Line(x)?.Product!=null && x.Id!=V("line")).OrderBy(x=>x.Id<V("line")).ThenBy(x=>x.Id).FirstOrDefault();
                Head("Unattended production",$"Factory #{V("line")} · {V("service")} days until service · {V("cycles")} batches. Supply its normal inputs and use staffing limits to reassign the crew.",
                    "Twenty automatic batches",V("cycles")>=20,V("line")>0 && V("service")==0?"The line needs staff until serviced.":null);
                Act("design","Design an automatic line","Draft controllers for one factory at a time.",5,8,V("design")>0?"Plans filed.":null,()=>Set("design",1));
                Act("connect","Connect the next factory",$"Move the controller to #{next?.Id??0}. Costs 2 tools and replaces the previous connection.",6,V("line")==0?9:0,V("design")==0?"Draw plans first.":next==null?"Requires another production factory.":!Have(R.Tools,2)?"Deliver 2 tools.":null,()=>{
                    Use(R.Tools,2);Set("line",next!.Id);Set("service",8+grade);Set("last",next.Factory?.Batches??0);
                });
                Act("maintain","Service the controller","Use one tool. Restart the line for a full service interval.",3,10,active==null||V("service")>2?"Wait for the final two days of service.":!Have(R.Tools,1)?"Deliver one tool.":null,()=>{
                    Use(R.Tools,1);Set("service",8+grade);Set("last",active!.Factory?.Batches??0);
                });break;
            }
            case 329:
            {
                var master=ScienceFellow(n,V("master"));
                if(b==null)
                {
                    Cool("rest");
                    if(master==null){Set("master",0);Set("skill",0);}
                    break;
                }
                var recruit=Trials(n).Where(ScienceWilling).OrderByDescending(x=>x.Happiness).ThenBy(x=>x.Id).FirstOrDefault();
                Head("The master’s mark",$"{master?.PersonalName??"Vacant"} · skill {V("skill")}/6 · pieces {V("pieces")} · in collection {V("gallery")}/3 · resting {V("rest")} days.",
                    "A master collection",V("gallery")==3,V("master")==0 && V("pieces")>0?"Appoint a successor to reopen the studio.":null);
                Act("studio","Establish a master workshop",$"Appoint {recruit?.PersonalName??"a willing craftsperson"} to learn the trade.",5,9,master!=null?"The studio is staffed.":recruit==null?"Need a willing craftsperson.":null,()=>Set("master",recruit!.Id));
                Act("train","Practise inlay","Use 2 wood to develop a technique.",2,7,master==null||V("skill")==6?"Need a developing artisan.":!Have(R.Wood,2)?"Deliver 2 wood.":null,()=>{Use(R.Wood,2);Add("skill",2);});
                Act("piece","Sign a masterpiece","Use 4 wood. The artist needs four days between works.",3,8,master==null||V("skill")<4?"Train to skill four.":V("gallery")==3?"Release a piece first.":V("rest")>0?"The master is resting.":!Have(R.Wood,4)?"Deliver 4 wood.":null,()=>{
                    Use(R.Wood,4);Add("pieces");Add("gallery");Set("rest",4);master!.Happiness=Math.Min(100,master.Happiness+4);
                });
                Act("gift","Donate to the public","Remove one piece from the collection to earn public trust.",1,V("gallery")==3?6:0,V("gallery")==0?"No pieces on display.":null,()=>{Cool("gallery");Minute(n,"Gift",master?.PersonalName??"Studio collection",3);});break;
            }
            case 330:
            {
                int stage=V("stages"),age=CurrentAge(n.Id);
                int target=Math.Min(State.World.Ages?.Ceiling??0,V("start")+stage);
                if(b==null)
                {
                    if(V("build")>0)
                    {
                        Cool("build");
                        if(V("build")==0){Add("stages");Minute(n,"Grand works",$"National aqueduct section {stage+1} opened.",4);}
                    }
                    else if(V("plan")>0 && age>=target && stage<4)Add("delay");
                    break;
                }
                string task=stage switch{0=>"Foundations",1=>"Arches",2=>"Conduits",3=>"Distribution towers",_=>"Complete"};
                int cost=4+2*stage;
                Head("The national aqueduct",$"{task} · sections {stage}/4 · construction {V("build")} days · idle {V("delay")} days. "+(HasAges?$"Age {age}, required {target}.":"All stages available in timeless play."),
                    "Water across the nation",stage==4,V("delay")>8?"The idle site needs a revised schedule.":null);
                Act("plan","Commission a master plan","Plan four stages, each in the next Age where possible.",8,6,V("plan")>0?"Plan approved.":null,()=>{Set("plan",1);Set("start",age);});
                Act("build","Build the next section",$"Use {cost} stone and 4 wood. Work takes four days.",4+stage,8,V("plan")==0||stage>=4?"Need an unfinished master plan.":V("build")>0?"Work underway.":age<target?$"Reach Age {target}.":!Have(R.Stone,cost)||!Have(R.Wood,4)?"Deliver stone and wood.":null,()=>{
                    Use(R.Stone,cost);Use(R.Wood,4);Set("build",4);Set("delay",0);
                });
                Act("shift","Hire another shift","Advance work by one day.",3,4,V("build")<2?"Need two days of work remaining.":null,()=>Cool("build"));
                Act("revise","Revise the schedule","Reset the idle clock.",2,9,V("delay")<=8?"The schedule is current.":null,()=>Set("delay",0));break;
            }
        }
        WorkshopOrders(n,b,grade);
    }
}

internal static class SeatWorkshopRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        bool ok=s.Accounts.Values.All(x=>x is >=0 and <=1000000) && WorkshopOrderRules.Valid(s) && (s.Number switch
        {
            321=>R("trade")<=3&&R("type")<=3&&R("kit")<=12&&R("order")<=5,
            322=>R("jars")<=12&&R("heat")<=4&&R("sealed")<=6,
            323=>R("cut")<=1&&R("bolts")<=12&&R("warm")<=6&&R("canvas")<=8&&R("cold")<=1,
            324=>R("mill")<=1&&R("paper")<=20,
            325=>R("order")<=1&&R("delivery")<=2&&R("life")<=16&&R("type")<=3,
            326=>R("gauge")<=8&&R("blank")<=1&&R("polish")<=6,
            327=>R("debris")<=30&&R("open")<=1,
            328=>R("service")<=12&&R("design")<=1&&(R("service")==0||R("line")>0),
            329=>R("skill")<=6&&R("gallery")<=3&&R("rest")<=4,
            330=>R("start")<=16&&R("build")<=4&&R("stages")<=4&&R("plan")<=1,
            _=>false
        });
        if(!ok)throw new InvalidDataException("Invalid workshop register.");
    }
}

public sealed partial class NationPolicy
{
    private static void WorkshopEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        if(V("orderDays")>0 && s.Number is 321 or 324 or 327 or 328 or 330)
            change(s.Number switch{321=>E.Repairs,324=>E.Influence,330=>E.Housebuilding,_=>E.Research},.08f);
        switch(s.Number)
        {
            case 321:if(V("kit")>0)change(V("type")==1?E.Harvest:V("type")==2?E.Quarrying:E.Construction,.14f);break;
            case 322:change(E.Storage,.015f*V("jars"));if(V("sealed")>0)change(E.Food,.08f);break;
            case 323:change(E.Happiness,V("warm")>0?4:-3*V("cold"));if(V("canvas")>0)change(E.Industry,.14f);break;
            case 324:change(E.CivicBuilding,.02f*Math.Clamp(V("issued")-V("backlog"),-6,8));break;
            case 325:if(V("life")>0 && V("working")>0)change(V("type")==1?E.Harvest:V("type")==2?E.Quarrying:E.Industry,.12f);break;
            case 326:change(E.Repairs,.03f*Math.Clamp(V("certified")-V("scrap"),-4,5));break;
            case 327:change(E.Construction,.005f*Math.Min(20,V("recovered")));break;
            case 328:if(V("line")>0 && V("service")==0)change(E.Industry,-.06f);break;
            case 329:change(E.Influence,.05f*V("gallery"));break;
            case 330:change(E.Growth,.04f*V("stages"));if(V("build")>0)change(E.Construction,-.08f);break;
        }
    }
}
