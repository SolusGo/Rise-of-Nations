using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Enterprise
    {
        private static readonly FoodKind[] Produce=[FoodKind.Berries,FoodKind.WildFruits,FoodKind.Milk,
            FoodKind.Fruits,FoodKind.Fish,FoodKind.Bread,FoodKind.Vegetables,FoodKind.Roots,FoodKind.Nuts,FoodKind.Provisions];
        private int Floor=>Math.Max(1,s.Read("reserve",2));
        private bool Protected(int units)=>n.Amount(Resource.Food)-units<Math.Max(sim.LockedReserve(n.Id),
            sim.Rules.Meal*Floor*Math.Max(1,s.Census.Adults));
        private bool RetailSite(Building store)=>store.Kind is B.Marketplace or B.TownHall;
        private int Spare(Building? inn)=>inn==null?0:Math.Max(0,sim.Capacity(inn)-sim.Residents(inn.Id));
        private int Technology=>Math.Min(4,1+era);
        private void ReviewShops()
        {
            switch(s.Number)
            {
                case 198 when R("shop")!=0:
                {
                    var shop=Site("shop");
                    int satisfaction=s.Read("satisfaction",50);
                    if(shop==null)
                    {
                        Set("shop",0);Risk(6);Report("Shop closure","The counter can no longer trade.",-3);break;
                    }
                    var day=shop.Retail;
                    float sales=(day?.Sold??0)+(day?.Conditions?.GrainSold??0);
                    bool shortage=(day?.Conditions?.ClothWanted??0)+(day?.Conditions?.GrainWanted??0)>0;
                    if(sales>0)
                    {
                        Add("sales",(int)Math.Ceiling(sales));Set("last",Day);Risk(-1);
                        satisfaction+=4;
                    }
                    if(shortage || Day-R("last")>=3){Risk(2);satisfaction-=6;}
                    Set("satisfaction",Math.Clamp(satisfaction,0,100));
                    break;
                }
                case 199:
                {
                    if(R("cold")>0)Move("cold",-1,14);
                    if(R("hub")==0)break;
                    var hub=Site("hub");
                    if(hub==null){Set("hub",0);Risk(6);Report("Depot closure","The distribution contract needs a new depot.",-3);break;}
                    if(Day-R("last")>=4 && R("cold")==0)Risk(2);
                    break;
                }
                case 200 when R("stock")>0:
                    if(Day-R("made")>=4)Risk(2);
                    break;
                case 201 when R("stay")>0:
                {
                    var inn=Site("hotel"+R("room"));
                    bool foreign=R("origin")>0;
                    bool present=foreign?R("origin")<=World.Nations.Count && Available(World.Nations[R("origin")-1]):
                        Person("guest") is {} resident && resident.Wealth>=R("tariff")+1;
                    Move("stay",-1,6);
                    if(present && Spare(inn)>0 && n.MealCoverage>=.9f)
                    {
                        if(R("stay")>0)break;
                        if(foreign){sim.EarnMarketIncome(n,R("tariff"));Add("international");}
                        else Sale(Person("guest")!,R("tariff"),4);
                        Add("stays");Risk(-3);Report("Guest departure","Accommodation completed without displacing residents.",2);
                    }
                    else{Risk(6);Report("Booking cancelled","Bed capacity, food, patron or international access was lost.",-3);}
                    Set("stay",0);Set("origin",0);Set("guest",0);break;
                }
                case 202:
                    if(R("warranty")>0)Move("warranty",-1,10);
                    if(R("batch")>0 && R("testing")>0)Move("testing",-1,5);
                    if(R("batch")>0 && Day-R("built")>=6)Risk(2);
                    break;
            }
        }
        private void Retail()
        {
            var outlet=Site("shop");int price=s.Read("margin",2);
            var client=outlet==null?null:Buyer(price,outlet.Position);
            var bill=new Dictionary<Resource,float>{{Resource.Textiles,1}};
            Show("Neighbourhood shop network",$"Counter #{R("shop")} · price {price} · satisfaction {s.Read("satisfaction",50)}/100 · turnover {R("sales")} units\nOpen a neighbourhood counter at a market or the town hall. Real shop purchases, unfilled orders and local sales affect satisfaction. Three idle days raise risk.",
                "Everyday customers",R("sales")>=12 && R("satisfaction")>=75,"Orders are going unfilled. Restock, move nearer households or issue a service refund.");
            var shops=Sites().Where(RetailSite).OrderByDescending(x=>x.Kind==B.Marketplace).ThenBy(x=>x.Id).Take(10).ToArray();
            for(int i=0;i<shops.Length;i++)
            {
                var shop=shops[i];
                Offer(i==0?"fitout":"counter-"+shop.Id,"Fit out "+shop.Kind+" #"+shop.Id,
                    $"Open within {20+era*3} tiles of buyers. Moving leaves existing inventory at the original store.",5,
                    outlet==null || R("risk")>=6?8:0,()=>{Set("shop",shop.Id);Set("last",Day);Risk(-3);},
                    outlet==shop?"Current counter.":null);
            }
            Offer("ticket","Change the ticket price","Rotate prices between one, two and three gold. Lower prices increase satisfaction per sale.",0,client==null && price!=1?8:0,
                ()=>Set("margin",price%3+1));
            Offer("serve","Serve · "+(client?.PersonalName??"no local buyer"),"Sell one nearby textile to a customer. Transfer the actual price and restore satisfaction.",0,10,
                ()=>{
                    Pay(bill,outlet!.Position);Sale(client!,price,3);client!.LastClothedDay=Day;
                    Add("sales");Set("last",Day);Set("satisfaction",Math.Min(100,s.Read("satisfaction",50)+10-price*2));Risk(-3);
                },outlet==null || client==null || !Stock(bill,outlet.Position)?"Need one local textile and an eligible customer.":null);
            Offer("refund","Issue a service refund","Clear six risk and recover 12 satisfaction with a customer service budget.",4,R("risk")>=6?14:0,
                ()=>{Risk(-6);Set("satisfaction",Math.Min(100,s.Read("satisfaction",50)+12));},R("risk")==0?"No complaints.":null);
        }

        private (FoodKind Kind,float Freshness,bool Available) Batch(Building? hub)
        {
            if(hub==null || Protected(1))return default;
            if(!sim.HasFood)return (FoodKind.Provisions,1,Stock(new(){[Resource.Food]=1},hub.Position));
            int key=sim.HasLocalInventories?hub.Id:0;
            if(key!=0 && (sim.GetPantry(n.Id,key) is not {} pantry || pantry.Edible-sim.ReservedAt(key,Resource.Food)<1))return default;
            float oldest=2;FoodKind preferred=default;
            foreach(var item in Produce)
            {
                var batch=sim.InspectFood(n.Id,key,item);
                if(batch.Amount<1 || batch.Freshness>=oldest)continue;
                preferred=item;oldest=batch.Freshness;
            }
            return (preferred,oldest,oldest<=1);
        }
        private bool FreeCarrier(Citizen c)=>sim.CanOrder(c,n.Id) && c.Id!=n.Leader?.Citizen && c.Cargo==0 && c.Workplace==0 &&
            c.WorkOrder==WorkerOrder.Automatic && c.Activity==Activity.Idle && !c.Moving && c.Supply==null && c.Migration==null &&
            c.Resupply==null && c.PausedDelivery==null && c.AgentMission==0 && c.Court==null && c.Freight==null &&
            c.PendingTasks is not {Count:>0} && !c.PausedWorkQueue && c.IslandCamp==0 && c.RescuedFrom==0;
        private void Supermarket()
        {
            var hub=Site("hub");
            var lot=Batch(hub);
            var delivery=Person("carrier")?.Freight;
            string stock=lot.Available?$"{lot.Kind} · freshness {lot.Freshness:P0}":"no available produce above reserve";
            Show("Produce distribution desk",$"Hub #{R("hub")} · {stock} · reserve {Floor} days · dispatch cover {R("cold")} days\n"+
                (delivery!=null?$"Carrier #{R("carrier")} · {delivery.Origin} to {delivery.Destination}. ":"")+
                "A four-day gap in distribution raises risk. Lot tracking prioritises older produce. Physical campaigns can dispatch one real freight trip to another store.",
                "Fresh at the counter",R("portions")>=10 && R("risk")==0,"Stock is sitting too long. Run a clearance or reopen distribution.");
            var stores=Sites().Where(x=>sim.DepotCapacity(x,Resource.Food)>0).OrderBy(x=>x.Id).Take(12).ToArray();
            bool stranded=hub!=null && !lot.Available && sim.HasLocalInventories && R("risk")>=4;
            foreach(var store in stores)
            {
                bool relief=stranded && store!=hub && Batch(store).Available &&
                    Customers().Any(c=>c.Position.DistanceTo(store.Position)<=24);
                Offer("hub-"+store.Id,"Select hub · "+store.Kind+" #"+store.Id,
                    "Designate this depot for first-expiring stock and outbound trips. Existing freight continues."+
                    (relief?" Produce and customers are available here.":""),0,
                    hub==null?10:relief?13:0,()=>{Set("hub",store.Id);Set("last",Day);},hub==store?"Already selected.":null);
            }
            Offer("cold","Fund refrigerated handling",$"Dispatch support +9% hauling for {6+era} days. Clear four risk. Refrigeration of the actual lots still needs storage facilities.",6,
                R("risk")>=4?12:0,()=>{Set("cold",6+era);Risk(-4);},R("cold")>0?"Support already active.":null);
            var recipient=hub==null?null:Customers().Where(c=>c.Position.DistanceTo(hub.Position)<=24).MaxBy(c=>c.Hunger);
            Offer("clearance","Issue the oldest suitable lot",$"Distribute one {lot.Kind} to {recipient?.PersonalName??"a resident"}, clear eight risk and protect the food reserve.",0,
                lot.Freshness<.6f || R("risk")>=4?11:0,()=>{
                    IssueLot(hub!,lot.Kind);
                    recipient!.Hunger=Math.Max(0,recipient.Hunger-10);recipient.Happiness=Math.Min(100,recipient.Happiness+2);
                    Add("portions");Set("last",Day);Risk(-8);
                },!lot.Available || recipient==null?"Need a complete lot above reserve and a resident near the hub.":null);
            // Sell one real lot per customer. Recheck the remaining produce and
            // reserve before every sale, including the last partial batch.
            if(hub!=null)
            {
                var customers=Customers().Where(c=>c.Adult && c.Wealth>=16 && c.Id!=R("previousBuyer") &&
                    c.Position.DistanceTo(hub.Position)<=24).OrderByDescending(c=>c.Wealth).ThenBy(c=>c.Id).Take(6).ToArray();
                bool pressed=sim.HasLocalInventories && n.Knowledge is {Age:<=6} &&
                    n.Money.LastPaySale!=null && n.Treasury<PreviousPayday(n) && n.MealCoverage>=.99f &&
                    sim.FoodDays(n.Id,Math.Max(1,sim.Population(n.Id)))>=6;
                Offer("basket","Open a produce counter",
                    $"Sell up to one surplus portion each to {customers.Length} nearby adults for one gold apiece. Each keeps at least 15 gold. Clear two risk and improve customer happiness.",0,
                    pressed?12:0,()=>{
                        int sold=0;
                        foreach(var customer in customers)
                        {
                            var current=Batch(hub);
                            if(!current.Available)break;
                            IssueLot(hub,current.Kind);Sale(customer,1,2);
                            sold++;
                        }
                        Add("portions",sold);Set("last",Day);Risk(-2);
                    },!lot.Available?"Stock the hub above its food reserve first.":customers.Length==0?"No nearby adult can spare a gold coin.":null);
            }
            Offer("floor","Set protected stock",$"Retain {Floor%5+1} days for adult residents. Mandatory reserves always apply.",0,0,()=>Set("reserve",Floor%5+1));
            if(!sim.HasLocalInventories || hub==null)return;
            var worker=Customers().FirstOrDefault(FreeCarrier);
            foreach(var store in stores)
            {
                if(store==hub)continue;
                float have=sim.FactoryStock(store,Resource.Food);
                float from=sim.FactoryStock(hub,Resource.Food);
                float target=Math.Min(have+6,sim.DepotCapacity(store,Resource.Food));
                float reserve=Math.Max(2,from*.5f);
                b!.Offer("dispatch-"+store.Id,"Send local freight · #"+store.Id,
                    $"Assign {worker?.PersonalName??"an idle worker"} to a single trip of up to six food. The hub retains at least half of its stock.",
                    0,worker==null || delivery!=null || target<=have+.5f || from<reserve+1 || Protected(6)?"Need a free carrier, space at the destination and surplus at the hub.":null,
                    n.Computer && have<3 && from>16?8:0,()=>{
                        if(sim.BeginDelivery(worker!,new(hub.Id,store.Id,Resource.Food,reserve,target),false)!=1)
                            return "No viable route. The worker and cargo remain in place.";
                        Set("carrier",worker!.Id);Set("last",Day);Add("dispatches");
                        return $"{worker.PersonalName} assigned to supply depot #{store.Id}.";
                    });
            }
        }
        private Dictionary<Resource,float> FurnitureBill()
        {
            var bill=new Dictionary<Resource,float>{{Resource.Wood,2+R("frame")}};
            if(R("cushion")>0)bill[Resource.Textiles]=1;
            if(R("frame")==3)bill[Resource.Iron]=1;
            return bill;
        }
        private void Furniture()
        {
            int frame=R("frame"),stock=R("stock");
            int price=frame+R("cushion")+1;
            var client=Customers().Where(c=>c.Home>0 && c.Home!=R("previousHome") && c.Wealth>=price+1 &&
                World.Buildings.TryGetValue(c.Home,out var house) && Usable(house)).MaxBy(c=>c.Wealth);
            var bill=FurnitureBill();
            Show("Home furnishings catalogue",$"Frame {frame}/3 · upholstery {R("cushion")} · stock {stock} · completed interiors {R("homes")}\nA real household pays {price} gold per piece. Larger frames and upholstery add comfort but require more wood, iron or cloth. Four days of unsold inventory raise risk.",
                "Furnished neighbourhood",R("homes")>=6 && R("comfort")>=20,"Unsold inventory is filling the workshop. Donate a piece or complete the sale.");
            foreach(int type in new[]{1,2,3})
                Offer(type==1?"catalogue":"frame"+type,type==1?"Simple stool":type==2?"Dining table":"Reinforced cabinet",
                    "Publish this design. Finish or donate current stock before changing frames.",type==1?4:3,
                    frame==0 && type==1?8:0,()=>Set("frame",type),stock>0 || frame==type?"Cannot change an occupied line.":null);
            Offer("cushion","Toggle upholstery","Use one extra textile per piece for three additional comfort.",0,0,
                ()=>Set("cushion",1-R("cushion")),stock>0?"Sell existing stock first.":null);
            Offer("craft","Build a piece",$"Consume {Cost(bill)} in local materials.",0,client!=null && stock==0?10:0,
                ()=>{Pay(bill);if(stock==0)Set("made",Day);Move("stock",1,5);},frame==0 || stock>=5 || !Stock(bill)?"Select a design and provide its materials.":null);
            Offer("deliver","Furnish · "+(client?.PersonalName??"no customer"),"Deliver to an occupied home. Each piece serves a different address from the previous one.",0,12,
                ()=>{
                    int comfort=frame+3*R("cushion")+era;
                    Sale(client!,price,comfort);Set("previousHome",client!.Home);Add("comfort",comfort);Add("homes");Move("stock",-1,5);Risk(-4);
                },stock==0 || client==null?"Needs stock and a household able to pay.":null);
            Offer("donate","Donate surplus furniture","Release a piece without payment and clear six risk. Labour standing +3.",0,R("risk")>=6?14:0,
                ()=>{Move("stock",-1,5);Risk(-6);MandateRelation(s,(int)PoliticalInterest.Labour,3);},stock==0?"No furniture to donate.":null);
        }
    }
}
