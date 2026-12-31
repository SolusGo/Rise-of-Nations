using B=Sovereign.Core.BuildingKind;
using F=Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void Bakers()
        {
            var town=Town();
            int style=R("bread");
            F[] dough=style==2?[F.Flour,F.Honey]:style==3?[F.Flour,F.Nuts]:[F.Flour,F.Flour];
            if(b==null)
            {
                if(!Booked)return;
                if(town==null||Worker("baker")==null){Outcome(false,"Oven closed","","The district or baker became unavailable.","batches");return;}
                if(Day<R("bake"))return;
                var aide=Worker("aide");var baker=Worker("baker")!;
                bool shared=aide!=null&&aide.Fatigue<60&&baker.Fatigue<60&&aide.Position.DistanceTo(town.Center)<=18+4*era&&
                    baker.Position.DistanceTo(town.Center)<=18+4*era&&sim.SameShore(aide.Position,baker.Position);
                if(Ingredients(dough)&&(shared||Has(Resource.Wood,1)))
                {
                    int where=Pantry;
                    Cook(dough);
                    if(shared){aide!.Fatigue+=8;baker.Fatigue+=8;Add("nightBakes");}else Pay(Resource.Wood,1);
                    if(sim.HasFood)sim.CreditFood(n.Id,where,F.Bread,2,1,n.Id,false);
                    else Serve(Willing().Where(c=>c.Position.DistanceTo(town.Center)<30).Take(2));
                    int local=1+town.Id%3;
                    MandateLoyalty(town,style==local?4:2);Set("styles",R("styles")|1<<(style-1));
                    Outcome(true,"Regional bake",town.Name+" completed its scheduled bread batch.","","batches");
                }
                else if(Due)Outcome(false,"Bread shortage","","The scheduled batch lacked ingredients or fuel.","batches");
                return;
            }
            string[] styles=["Unspecialised","Plain loaf","Honey bread","Nut bread"];
            var person=Willing().FirstOrDefault();
            Kitchen("District bread roster",$"{town?.Name??"No region"} · local favourite {styles[town==null?0:1+town.Id%3]} · {styles[style]} · bake day {R("bake")}\nSchedule a baker, then choose a loaf. Baking uses one timber and {Contents(dough)}. Food stores receive bread. Classic households receive immediate servings.",
                "Three regional loaves",R("styles")==7,"A bake was missed. Review oven shifts.");
            AgrarianTowns("town","Select a district and read its bread preference.",_=>{});
            Choice("roster","Set a bakery roster",$"Schedule {person?.PersonalName} for day {Day+2}. Delay the shift once if flour runs late.",3,town!=null&&Ingredients(dough)?12:0,
                ()=>{Set("aide",0);Set("baker",person!.Id);Set("bread",1);Set("bake",Day+2);Set("due",Day+3+era);Set("delay",0);},
                Booked||town==null||person==null?"Select a district and a consenting baker.":null);
            foreach(int kind in new[]{1,2,3})
                Choice("loaf"+kind,styles[kind],kind==1?"Two flour.":kind==2?"One flour and one honey.":"One flour and one portion of nuts.",0,
                    town!=null&&1+town.Id%3==kind&&(!sim.HasFood||kind==1)?11:0,()=>Set("bread",kind),!Booked||style==kind?"No change to the current roster.":null);
            Choice("delay","Delay the oven shift","Postpone the bake by two days. The deadline stays fixed.",0,0,()=>{Add("bake",2);Set("delay",1);},
                !Booked||R("delay")>0||R("bake")+2>R("due")?"No schedule flexibility.":null);
            Remedy("review","Review the oven shifts","Release the baker.");
        }

        void Coffee()
        {
            int roast=R("roast"),supplier=R("supplier");
            bool Partner(Treaty t)=>t.Kind==TreatyKind.GrainSupply&&t.Proposer==n.Id&&t.Ended==null&&t.Expires>Day&&t.NetPrice>0&&t.GrainDelivered>0&&t.LastDeliveryDay>0&&Day-t.LastDeliveryDay<=6+era;
            bool sourced=supplier==1||supplier>1&&sim.State.Treaties.TryGetValue(supplier-1,out var pact)&&Partner(pact);
            if(b==null)
            {
                if(Booked&&(Due||!sourced||Worker("host")==null))
                    Outcome(false,"Stale roast","","The roast went stale, or its supplier or host was lost.","cafes");
                return;
            }
            int favourite=1+(SeasonIndex+n.Id)%3;
            string[] names=["Unroasted","Light","Medium","Dark"];
            var host=Willing().FirstOrDefault();
            var guests=Willing().Where(c=>c.Id!=R("host")&&c.Position.DistanceTo(n.Capital)<25).Take(3).ToArray();
            Kitchen("Coffee sourcing and roast",$"Source {(supplier==1?"local growers":sourced?"import #"+(supplier-1):"none")} · roast {names[roast]} · seasonal taste {names[favourite]} · café guests {guests.Length}\nCoffee blends use {Contents(F.Nuts,F.Nuts)} as roasting stock. A recent paid grain shipment provides a trade connection. Repeat orders deepen the sourcing relationship.",
                "Roasters’ following",R("regulars")>=3&&R("imports")>=1,"The roast was lost. Clean the roaster.");
            void Supplier(int key){Set("supplier",key);Set("regulars",0);}
            Choice("local","Contract local growers","Use local roasting stock. Changing sources forfeits the current relationship.",0,!sourced?11:0,
                ()=>Supplier(1),Booked||supplier==1?"Finish the roast or choose another supplier.":null);
            foreach(var t in sim.State.Treaties.Values.Where(Partner).Take(6))
                Choice("source"+t.Id,"Source through "+sim.State.Nations[t.Receiver].Name,"The grain agreement must remain current through service. Earn extra Commerce standing.",1,!sourced?13:0,
                    ()=>Supplier(t.Id+1),Booked||supplier==t.Id+1?"Already selected or a roast is active.":null);
            Choice("roast","Roast a light blend",$"Prepare a fresh roast with {host?.PersonalName}. Serve within {4+era} days.",3,12,()=>{
                Cook(F.Nuts,F.Nuts);Set("taster",0);Set("host",host!.Id);Set("roast",1);Set("due",Day+4+era);
            },Booked||!sourced||host==null||!Ingredients(F.Nuts,F.Nuts)?"Requires a source, a willing host and roasting stock above reserve.":null);
            Choice("darken","Darken the blend","Burn one wood to move from light to medium or medium to dark.",0,roast<favourite?14:0,
                ()=>{Pay(Resource.Wood,1);Add("roast");},!Booked||roast>=3||!Has(Resource.Wood,1)?"No roast or no fuel.":null);
            Choice("cafe","Open the café","Serve at least two guests. A preferred roast grants extra happiness.",0,12,()=>{
                Serve(guests,roast==favourite?6:2);Add("regulars");
                if(supplier>1){Add("imports");MandateRelation(s,1,4);}
                Outcome(true,"Café culture",names[roast]+" roast served to "+guests.Length+" guests.","","cafes");
            },!Booked||!sourced||Worker("host")==null||guests.Length<2?"Needs a host, an active source and two local guests.":null);
            Remedy("clean","Clean the roaster","Discard the current batch.");
        }

        void Chefs()
        {
            var pupil=Worker("pupil");
            if(b==null)
            {
                if(!Booked)return;
                if(pupil!=null&&Worker("master")!=null&&Meals)Add("tuition");
                if(Due)Outcome(false,"Kitchen examination","","The chef missed the practical examination.","recipes");
                return;
            }
            var pair=Willing().OrderByDescending(c=>c.Age).Take(2).ToArray();
            Kitchen("Experimental kitchen",$"Teacher {Worker("master")?.PersonalName??"vacant"} · pupil {pupil?.PersonalName??"vacant"} · classes {R("tuition")}/2 · recipes {R("recipes")}/3\nTwo days of teaching unlock experimentation. Supply one of three combinations. Mastered dishes can be served to the community for improved morale.",
                "A national cookbook",R("recipes")==3,"A lesson expired. Offer a make-up class.");
            Choice("class","Open a teaching term",$"Pair an experienced cook and apprentice for {6+era} days.",3,R("recipes")<3?12:0,
                ()=>{Set("master",pair[0].Id);Set("pupil",pair[1].Id);Set("tuition",0);Set("due",Day+6+era);},
                Booked||pair.Length<2||R("recipes")>=3?"Needs two willing cooks and an unknown recipe.":null);
            void Test(int index,string title,F a,F z)
            {
                int mask=1<<index;
                bool known=(R("book")&mask)!=0;
                Choice("dish"+index,(known?"Serve ":"Invent ")+title,Contents(a,z)+(known?" to feed three residents.":" for the chef’s practical test."),0,
                    known?3:13,()=>{
                        Cook(a,z);
                        if(known){Serve(Willing().Take(3),5);Add("tables");return;}
                        Thank(pupil,6);Set("book",R("book")|mask);Outcome(true,"Original recipe",title+" entered the cookbook.","","recipes");
                    },!Ingredients(a,z)||(!known&&(!Booked||R("tuition")<2||pupil==null||Worker("master")==null))||known&&Booked?
                        "Supply the ingredients and complete tuition for new recipes. Serving requires an idle kitchen.":null);
            }
            Test(0,"ember root parcels",F.Roots,F.Nuts);Test(1,"golden orchard cakes",F.Fruits,F.Flour);Test(2,"sunlit garden broth",F.Vegetables,F.Beans);
            Remedy("retry","Offer a make-up class","Reopen enrolment.");
        }

        void Milk()
        {
            int amount=R("milk");
            if(b==null)
            {
                if(R("survey")>0)Move("survey",-1,24);
                if(!Booked)return;
                if(amount>0)Move("fresh",-(SeasonNow==Season.Summer?3:1)-1,20);
                if(Due||amount>0&&R("fresh")==0)
                {
                    Set("routePen",0);Set("milk",0);Outcome(false,"Milk spoiled","","The collection round or fresh milk expired.","dairies");
                }
                return;
            }
            int source=Pantry;
            float freshness=sim.HasFood&&source>=0?sim.FoodFreshness(n.Id,source,F.Milk):1;
            var agent=Willing().FirstOrDefault();
            Kitchen("Dairy collection round",$"Agent {Worker("agent")?.PersonalName??"vacant"} · collected {amount} · freshness {R("fresh")}/20 · source {freshness:P0}\nCollect {Contents(F.Milk,F.Milk,F.Milk)} and process at the original store. Summer doubles losses. Insulate before spoilage. Cheese requires more freshness than butter.",
                "Reliable dairy",R("dairies")>=4&&R("butter")>=1&&R("cheese")>=1,"Milk or a collection round expired. Sanitise the churn.");
            if(sim.HasFood)
            {
                bool DairyHerd(Building x)=>x.Kind==B.Pasture && Stock(x) is {} herd && Dairy(herd.Species);
                var fitted=Site("milkPen");
                var next=Sites().Where(x=>DairyHerd(x) && sim.SiteOpen(x)).OrderByDescending(x=>Stock(x)!.Adults)
                    .ThenBy(x=>x.Id).FirstOrDefault();
                bool installed=fitted!=null && DairyHerd(fitted);
                bool ready=sim.KnowsFood(n.Id,2,"domestication");
                string status=installed?$"Stalls at pasture #{fitted!.Id} · "+(Stock(fitted)!.Adults==0?"awaiting livestock":sim.SiteOperational(fitted)?"working":"awaiting staff"):
                    next==null?"Select a dairy species at a completed pasture.":$"Dairy pasture #{next.Id} · {Stock(next)!.Adults} adults";
                if(installed && fitted!=null && Stock(fitted) is {Count:0} empty)
                {
                    int reach=sim.StockSearchRange(fitted,empty.Species);
                    status+=$" · Waiting for {empty.Species}. Scout within {reach} m, switch to a visible dairy species or arrange a livestock drive.";
                    bool active=R("survey")>0 && R("surveyPen")==fitted.Id;
                    if(active)status+=$" Survey supplies last another {R("survey")} days.";
                    bool near=Enum.GetValues<StockKind>().Any(kind=>Dairy(kind) && sim.StockInReach(fitted,kind));
                    bool surplus=n.Amount(Resource.Wood)>=Simulation.PayrollStockFloor(n,Resource.Wood)+6;
                    bool automatic=sim.FoodPlan(n.Id) is {Automation:true,Herd:true} && !fitted.BlockAutomaticCrew &&
                        n.MealCoverage>=.99f && sim.FoodDays(n.Id,Math.Max(1,sim.Population(n.Id)))>=6;
                    Choice("scout-herd","Equip a livestock survey",
                        "Spend six local wood for 24 days of scouting within 160 m of these stalls. A herder must still locate, guide and tame a real animal. Wildlife refuges remain protected.",
                        0,automatic && surplus && R("surveys")<3?11:0,
                        ()=>{Pay(Resource.Wood,6,fitted);Set("surveyPen",fitted.Id);Set("survey",24);Add("surveys");},
                        active?"The survey is already equipped.":!ready?"Learn domestication first.":
                        Booked?"Finish the active milk round.":!empty.Capture || empty.Taming>0 || empty.Guide!=0 ||
                            sim.ReservedStalls(fitted.Id)>0?"Enable capture and finish any incoming drive.":
                        !sim.SiteOpen(fitted) || sim.Workers(fitted.Id)==0?"Assign a herder to the open pasture.":
                        near?"A milk animal is already visible within reach.":
                        !Has(Resource.Wood,6,fitted)?"Bring six wood to the pasture.":null);
                }
                b.Describe(b.Title,b.Briefing+"\n"+status);
                Choice("stalls","Fit milking stalls"+(next==null?"":$" · #{next.Id}"),
                    "Use three wood at the pasture. Extend the search for visible dairy animals from 65 to 100 m. Increase actual milk production there by 25% while the cooperative governs. The herd still needs care, feed, space and delivery.",
                    2,!Booked && n.MealCoverage>=.99f && n.Amount(Resource.Wood)>=20?9:0,
                    ()=>{Pay(Resource.Wood,3,next);Set("milkPen",next!.Id);Add("installations");},
                    !ready?"Learn domestication first.":installed?"The current herd already has stalls.":Booked?"Complete the open round first.":
                    next==null?"Select a dairy species at a completed pasture.":!Has(Resource.Wood,3,next)?"Needs three wood near the pasture.":null);
                if(!installed && !Booked && next!=null && ready)
                {
                    // Local joinery can supply the fittings instead of a
                    // cash purchase. Debit the actual pasture's store.
                    int floor=Simulation.PayrollStockFloor(n,Resource.Wood);
                    Choice("joinery","Build stalls from local timber",
                        $"Use eight wood instead of paying a fitter at pasture #{next.Id}. The same 25% milk bonus applies while the cooperative governs. No animals are supplied.",
                        0,n.MealCoverage>=.99f && n.Amount(Resource.Wood)>=floor+8 &&
                            n.Treasury<Simulation.RoutineReserve(n)+2?10:0,
                        ()=>{Pay(Resource.Wood,8,next);Set("milkPen",next.Id);Add("installations");},
                        !Has(Resource.Wood,8,next)?"Needs eight wood near the pasture.":null);
                }
            }
            if(sim.HasFood && Site("milkPen") is {} pen && Stock(pen) is {} herd && Dairy(herd.Species))
            {
                int depot=sim.FieldStore(pen);
                if (!Booked && sim.HasLocalInventories && depot >= 0 && R("rounds") > 0 &&
                    (R("routed") > 0 || herd.Workers > 0 && herd.Products.GetValueOrDefault(F.Milk)<3) &&
                    sim.FoodStock(n.Id,depot,F.Milk)<3)
                {
                    // The nearest food store may be full. A herder can already be
                    // unloading milk at a different door. Keep the next collection
                    // within the pasture's actual delivery range.
                    var other=Sites().Where(x=>x.Id!=depot && sim.SiteOpen(x) &&
                        x.Position.DistanceTo(pen.Position)<=LocalReach && sim.SameShore(pen.Position,x.Position) &&
                        sim.FoodStock(n.Id,x.Id,F.Milk)>=3 && sim.FactoryStock(x,Resource.Food)>=3)
                        .OrderBy(x=>x.Position.DistanceTo(pen.Position)).ThenBy(x=>x.Id)
                        .FirstOrDefault(x=>sim.StoreReachable(n.Id,sim.BuildingEntrance(pen),sim.BuildingEntrance(x),LocalReach));
                    if(other!=null)depot=other.Id;
                }
                // After learning to process the first delivery the cooperative
                // can finish a batch in the field. Nothing enters inventory
                // until a worker actually brings the butter to a store.
                if(sim.HasLocalInventories && R("routed")>0)
                {
                    float raw=herd.Products.GetValueOrDefault(F.Milk);
                    bool crew=herd.Adults>0 && sim.SiteOperational(pen) && herd.Workers>0;
                    bool plenty=Meals && n.Amount(Resource.Food)-3>=Math.Max(sim.LockedReserve(n.Id),sim.Rules.Meal*4*Math.Max(1,s.Census.Adults));
                    bool backlogged=depot>=0 && sim.FoodStock(n.Id,Booked?source:depot,F.Milk)<3;
                    Choice("pasture-butter","Churn butter at the pasture",
                        $"Use three milk at pasture #{pen.Id}. Leave two butter there for a carrier. Ends an unfilled round when the store has less than three milk. " +
                        $"Available milk {raw:0.#} · butter waiting {herd.Products.GetValueOrDefault(F.Butter):0.#}.",
                        0,backlogged?16:0,()=>{
                            if(raw<=3)herd.Products.Remove(F.Milk);
                            else herd.Products[F.Milk]=raw-3;
                            herd.Products[F.Butter]=2;
                            pen.CropStock=herd.Products.Values.Sum();
                            Set("routePen",0);Add("fieldButter");Add("butter");
                            Outcome(true,"Dairy processing","Two butter await collection at the pasture.","","dairies");
                        },Booked && (amount!=0 || R("routePen")!=pen.Id || !backlogged)?"Only an unfilled round can switch to field processing.":
                            !crew?"Needs a herder working at the fitted pasture.":
                            !plenty?"Protect meals and the four-day food reserve.":
                            herd.Products.GetValueOrDefault(F.Butter)>0?"Collect the previous butter first.":
                            raw<3?"Keep three milk at the pasture.":null);
                }
                bool ready=sim.SiteOperational(pen) && herd.Adults>0 && depot>=0;
                if(!Booked)
                {
                    bool waiting=herd.Products.GetValueOrDefault(F.Milk)>0 ||
                        depot>=0 && sim.FoodStock(n.Id,depot,F.Milk)>=3;
                    string destination=sim.HasLocalInventories?(depot<0?"no reachable depot":$"depot #{depot}"):"national stores";
                    bool priority=ready && Meals && (waiting || herd.Adults>=2 && sim.FoodDays(n.Id,Math.Max(1,sim.Population(n.Id)))>=8)
                        && (!Ingredients(F.Milk,F.Milk,F.Milk) || R("routed")==0);
                    string? block=agent==null?"Needs an available collector.":!ready?"Staff a working dairy herd with a reachable depot.":null;
                    void BookRoute()
                    {
                        Set("agent",agent!.Id);Set("milk",0);Set("wrap",0);Set("due",Day+8+era);
                        Set("routePen",pen.Id);Set("store",depot);Add("rounds");
                    }
                    Choice("milk-route","Prioritise milk at pasture #"+pen.Id,
                        $"Book {agent?.PersonalName??"a collector"} for {8+era} days. Carriers take milk first. Computer herders favour milk during a round with two adults and eight days of food. Collect three milk at {destination} after delivery. Feed, staffing, space and civilian reserves still apply.",
                        3,priority?12:0,BookRoute,block);
                    if(sim.HasLocalInventories && R("routed")==0)
                    {
                        bool built=R("cartPen")==pen.Id;
                        bool strained=n.Treasury<Simulation.RoutineReserve(n)+3 &&
                            n.Amount(Resource.Wood)>=Simulation.PayrollStockFloor(n,Resource.Wood)+8;
                        string cart=built?"Reuse the cart at this pasture at no extra cost.":
                            "Use eight local wood instead of three gold. If the round expires, keep the cart here until the first delivery.";
                        Choice("milk-cart",built?"Reuse the collection cart":"Build a collection cart",
                            $"{cart} Book {agent?.PersonalName??"a collector"} for {8+era} days. Bring three milk to {destination} before the deadline.",
                            0,priority && (built || strained)?13:0,()=>{
                                if(!built){Pay(Resource.Wood,8,pen);Set("cartPen",pen.Id);Add("carts");}
                                else Add("cartRetries");
                                BookRoute();
                            },block??(!built && !Has(Resource.Wood,8,pen)?"Bring eight wood to the pasture.":null));
                    }
                }
            }
            bool routing=R("routePen")>0;
            bool lost=routing && sim.HasLocalInventories && Site("store")==null;
            if(routing)
            {
                float received=lost?0:sim.FoodStock(n.Id,source,F.Milk);
                string status=lost?"Collection store lost. Cancel or wait for the deadline.":
                    amount>0?"Batch collected. Process it before spoilage.":
                    $"Milk at destination {received:0.#}/3 · if delivery stops, check workers and storage.";
                b.Describe(b.Title,b.Briefing+$"\nPasture #{R("routePen")} · {status}");
            }
            Choice("round","Book the milk round",$"Reserve {agent?.PersonalName} to collect and process a batch in {6+era} days.",3,Ingredients(F.Milk,F.Milk,F.Milk)?11:0,
                ()=>{Set("agent",agent!.Id);Set("milk",0);Set("wrap",0);Set("due",Day+6+era);},Booked||agent==null?"Needs an available agent.":null);
            Choice("collect","Collect fresh milk","Set aside three units from the source store. Freshness follows the oldest lot.",0,13,()=>{
                Cook(F.Milk,F.Milk,F.Milk);
                if(routing){Add("routed");Set("cartPen",0);}
                Set("source",source);Set("milk",3);Set("fresh",Math.Clamp((int)(freshness*20),1,20));
            },!Booked||lost||Worker("agent")==null||amount!=0||!Ingredients(F.Milk,F.Milk,F.Milk)?"Requires an unfilled round and three milk above reserve.":null);
            Choice("wrap","Insulate the churn","Use one timber to slow spoilage for this collection by raising remaining freshness by six.",0,R("fresh")<6 && sim.HasFood && sim.FoodSpace(n.Id,source)<2?15:0,
                ()=>{Pay(Resource.Wood,1);Set("wrap",1);Move("fresh",6,20);},amount==0||R("wrap")>0||!Has(Resource.Wood,1)?"Already insulated, empty or no timber.":null);
            foreach(F kind in new[]{F.Cheese,F.Butter})
            {
                bool cheese=kind==F.Cheese;
                string id=cheese?"cheese":"butter";
                Choice(id,"Make "+id,sim.HasFood?"Return two units to the collection store.":"Feed two residents directly.",0,cheese?14:R("cheese")>R("butter")?15:12,()=>{
                    if(sim.HasFood)sim.CreditFood(n.Id,source,kind,2,1,n.Id,false);
                    else Serve(Willing().Take(2));
                    Add(id);Set("routePen",0);Set("milk",0);Outcome(true,"Dairy processing",kind+" was ready before spoilage.","","dairies");
                },amount!=3||Worker("agent")==null||R("fresh")<(cheese?8:1)||source!=R("source")||sim.HasFood&&sim.FoodSpace(n.Id,source)<2?
                    "Requires fresh milk, the collector and two free storage spaces at the original store.":null);
            }
            Remedy("wash","Sanitise the churn","Cancel this round and discard any collected milk.",()=>{Set("routePen",0);Set("milk",0);});
        }
    }
}
