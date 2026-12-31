namespace Sovereign.Core;

internal static class SeatEnterpriseChecks
{
    public static void Run(Balance rules)
    {
        Simulation.CheckEnterpriseInstitutions(rules);
        Simulation.CheckMarketExpeditions(rules);
        Simulation.BusinessScenarios(rules,191,202);
    }
}

public sealed partial class Simulation
{
    internal static void CheckEnterpriseInstitutions(Balance rules)
    {
        static void Require(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException(message);
        }
        Simulation Start(int number,bool local=false,bool food=false,int age=0)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==number).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(LocalStores:local,Food:food?new FoodSettings():null,Ages:age==0?null:new AgesSettings(Start:age)));
            var country=sim.State.Nations[0];
            country.SetTreasury(500);
            foreach(var c in sim.State.Citizens.Values.Where(p=>p.Nation==0))c.Wealth=15;
            return sim;
        }
        static void Dawn(Simulation g,int count=1)
        {
            var country=g.State.Nations[0];
            for(int i=0;i<count;i++)
            {
                g.State.Tick+=(long)(g.Rules.SecondsPerDay*g.Rules.TickRate);
                g.EnterpriseDay(country);g.CheckInstitution(country,true);SeatEnterpriseRules.Validate(country.Seat);
            }
        }
        string[] starts=["site-","chassis","pattern","houses","module","office","roadmap","fitout","hub-","catalogue","reception","circuit"];
        for(int id=191;id<=202;id++)
        {
            var game=Start(id);
            string start=starts[id-191];
            string option=game.SeatOptions(0).Choices.First(x=>x.Id.StartsWith(start) && x.Problem==null).Id;
            Require(game.DecideSeat(0,option)==null,$"Enterprise {id} did not open.");
            var loaded=Load(rules,game.Save());
            foreach(var sim in new[]{game,loaded})
            {
                var state=sim.State;var n=state.Nations[0];var s=n.Seat;
                var hall=state.Buildings.Values.First(x=>x.Nation==0 && x.Kind==BuildingKind.TownHall);
                int R(string key)=>s.Read(key);
                void Next(int days=1)=>Dawn(sim,days);
                void Act(string action)
                {
                    if(sim.DecideSeat(0,action) is {} issue)throw new InvalidOperationException($"{id} · {action} · {issue}");
                    SeatEnterpriseRules.Validate(s);
                }
                void Crisis(bool yes=true)=>Require((sim.SeatOptions(0).Crisis!=null)==yes,$"Unexpected enterprise risk in {id} on day {sim.Day} (risk {R("risk")}).");
                Next();
                switch(id)
                {
                    case 191:
                        Act("blueprint");Next();Act("bid1");Next(10);Crisis();Act("revise");Crisis(false);
                        Next();Act(option);Next();Act("blueprint");Next();Act("bid1");
                        var house=sim.AddBuilding(0,BuildingKind.House,n.Capital+new Point(12,0),1);house.Settlement=R("town");
                        Next();Require(R("commissions")==1,"Completed house did not win architectural commission.");break;
                    case 192:
                        Act("order1");Next(7);Crisis();Act("warranty");Crisis(false);Next();
                        float wood=n.Amount(Resource.Wood);Act("assemble");Require(n.Amount(Resource.Wood)==wood-4,"Vehicle assembled without timber.");
                        sim.AddBuilding(0,BuildingKind.Road,n.Capital+new Point(12,0),1);
                        Next();Act("order1");Next();Require(R("civilian")==1 && R("parts")==0,"Civilian customer received no vehicle.");break;
                    case 193:
                        Require(sim.DecideSeat(0,"sew")!=null && R("rack")==0,"Clothes cut without textiles.");
                        n.Stock[(int)Resource.Textiles]=4;Act("sew");Next();
                        double cash=n.Treasury;Act("sell");Require(n.Treasury==cash+2 && R("sold")==1,"Household sale not recorded.");
                        Next();Act("sew");Next(5);Crisis();Act("clear");Crisis(false);
                        Require(n.Amount(Resource.Textiles)==0 && R("rack")==0,"Unsold stock duplicated.");break;
                    case 194:
                        var sponsor=state.Citizens[R("family1")];float stake=sponsor.Wealth;
                        Act("voyage");Require(sponsor.Wealth==stake-1,"Merchant did not invest personal gold.");
                        Next(8);Crisis();Act("mediate");Crisis(false);
                        Next();Act("voyage");n.Money.LastTrade=new(){Exports=3};Next();Act("endorse1");
                        Require(R("journeys")==1 && s.Relations[(int)PoliticalInterest.Commerce]==12,"Successful commerce did not influence legislation.");break;
                    case 195:
                        Act("module4");Next(3);Crisis();Act("support");Next();Act("bridge");Next();Crisis(false);
                        Require(R("active")==5 && R("credit")<12,"Bridge did not restore funded operation.");
                        double funding=n.Treasury;float lumber=n.Amount(Resource.Wood);int before=R("credit");
                        Act("peer");
                        Require(n.Treasury==funding && n.Amount(Resource.Wood)==lumber-4 && R("credit")>=before+6 &&
                            R("repairs")==1 && R("repairA")!=R("repairB") && R("rest")==3,"Peer shift accounting failed.");
                        var repair=Load(rules,sim.Save());Dawn(repair,2);
                        Require(repair.DecideSeat(0,"peer")!=null,"Peer rest was lost on loading.");
                        Next(3);n.Stock[(int)Resource.Wood]=3;
                        Require(sim.DecideSeat(0,"peer")!=null && R("repairs")==1,"Repairs drew wood from nowhere.");
                        n.Stock[(int)Resource.Wood]=4;Act("peer");
                        Require(R("repairs")==2 && n.Amount(Resource.Wood)==0,"Second repair failed.");break;
                    case 196:
                        Act("ship0");Next();Act("ship0");Next();
                        Require(R("turnover0")==6 && R("cash0")==8,"Branch income or maintenance diverged.");
                        double gold=n.Treasury;Act("dividend0");Require(n.Treasury==gold+3 && R("cash0")==5 && R("paid0")==3,"Dividend was not a transfer.");
                        Next();Act("office-2");Require(R("cash1")==4 && R("cash0")==5 && R("paid1")==0 && R("paid0")==3,"Branch accounts were not independent.");
                        Next(13);Crisis();Act("rescue");Crisis(false);break;
                    case 197:
                        Act("sample");n.Production[(int)Resource.Wood]=2;Next(3);Act("launch");
                        Require(R("generation")==1 && R("released")==1,"Tested product did not launch.");
                        Next();Act("roadmap2");Next(10);Crisis();Act("refocus");Crisis(false);break;
                    case 198:
                        n.Stock[(int)Resource.Textiles]=1;Act("serve");
                        Require(R("sales")==1 && n.Amount(Resource.Textiles)==0,"Shop sold without consuming local stock.");
                        Next(5);Crisis();Act("refund");Crisis(false);break;
                    case 199:
                        float food=n.Amount(Resource.Food);
                        Act("clearance");Require(n.Amount(Resource.Food)==food-1 && R("portions")==1,"Clearance created food.");
                        Next(6);Crisis();Act("clearance");Crisis(false);break;
                    case 200:
                        Act("cushion");Next();Require(sim.DecideSeat(0,"craft")!=null,"Upholstery without textiles.");
                        n.Stock[(int)Resource.Textiles]=2;Act("craft");Next();Act("deliver");
                        Require(R("homes")==1 && R("comfort")>=4,"Upholstery failed to change household comfort.");
                        Next();Act("craft");Next(6);Crisis();Act("donate");Crisis(false);break;
                    case 201:
                        Act("property-"+hall.Id);Next();Act("foreign-1");Next(3);
                        Require(R("international")==1 && sim.Residents(hall.Id)==5,"Delegation displaced local residents.");
                        Act("local");n.MealCoverage=.5f;Next();Crisis();Act("apology");Crisis(false);break;
                    case 202:
                        Act("assemble");Next();Act("deliver");Require(R("devices")==1,"Device delivery failed.");
                        Next(7);Crisis();Act("recall");Crisis(false);break;
                }
            }
            var left=game.State.Nations[0];var right=loaded.State.Nations[0];
            Require(left.Seat.Accounts.SequenceEqual(right.Seat.Accounts) && left.Seat.Log.SequenceEqual(right.Seat.Log) &&
                left.Treasury==right.Treasury && left.Stock.SequenceEqual(right.Stock),$"Enterprise save divergence {id}.");
        }
        // National availability alone cannot pay a local bill.
        var local=Start(193,true);var country=local.State.Nations[0];
        var store=local.State.Buildings.Values.First(x=>x.Nation==0 && x.Kind==BuildingKind.TownHall);
        Require(local.DecideSeat(0,"pattern")==null,"No local pattern.");Dawn(local);
        country.Stock[(int)Resource.Textiles]=5;
        Require(local.DecideSeat(0,"sew")!=null,"Unreachable material paid a local bill.");
        store.Inventory![(int)Resource.Textiles]=5;
        Require(local.DecideSeat(0,"sew")==null && store.Inventory[(int)Resource.Textiles]==3 && country.Amount(Resource.Textiles)==3,
            "Clothing did not use reachable textiles.");
        var grocer=Start(199,true,true);
        var hub=grocer.State.Buildings.Values.First(x=>x.Nation==0 && x.Kind==BuildingKind.TownHall);
        Require(grocer.DecideSeat(0,"hub-"+hub.Id)==null,"Physical pantry not selectable.");
        Dawn(grocer);
        var counter=Load(rules,grocer.Save());
        var buyer=counter.State.Citizens.Values.First(c=>c.Nation==0 && c.Unit==null && c.Adult);
        buyer.Wealth=17;buyer.Position=counter.State.Buildings[hub.Id].Position;
        var shop=counter.State.Nations[0];
        double counterCash=shop.Treasury,savings=counter.State.Citizens.Values.Sum(c=>(double)c.Wealth);
        float pantry=shop.Amount(Resource.Food);
        Require(counter.DecideSeat(0,"basket")==null,"Funded produce sale refused.");
        int sold=shop.Seat.Read("portions");
        Require(sold is >=1 and <=6 && Math.Abs(counterCash+sold-shop.Treasury)<.001 &&
            Math.Abs(savings-sold-counter.State.Citizens.Values.Sum(c=>(double)c.Wealth))<.001 &&
            Math.Abs(pantry-sold-shop.Amount(Resource.Food))<.001 &&
            counter.DecideSeat(0,"basket")!=null && Load(rules,counter.Save()).State.Nations[0].Seat.Read("portions")==sold,
            "Produce sale created money, bypassed stock or repeated.");
        float available=grocer.State.Nations[0].Amount(Resource.Food);
        Require(grocer.DecideSeat(0,"clearance")==null && Math.Abs(available-grocer.State.Nations[0].Amount(Resource.Food)-1)<.001,
            "Food lot and projected inventory disagree.");
        Dawn(grocer);
        var branch=grocer.AddBuilding(0,BuildingKind.Warehouse,hub.Position+new Point(18,0),1);
        Require(grocer.DecideSeat(0,"dispatch-"+branch.Id)==null && grocer.State.Citizens.Values.Any(c=>
            c.Nation==0 && c.Freight is {FinishTrip:true,Stops.Length:1,Material:Resource.Food} order && order.Destination==branch.Id),
            "The distribution centre did not send a one-trip carrier.");
        var carrier=grocer.State.Citizens[grocer.State.Nations[0].Seat.Read("carrier")];
        var run=carrier.Freight!;
        carrier.Position=grocer.Entrance(hub,carrier.Id);
        grocer.CarryFreight(carrier,run);
        Require(run.Loaded&&carrier.Cargo>0,"Distribution pickup failed.");
        carrier.Position=grocer.Entrance(branch,carrier.Id);
        grocer.CarryFreight(carrier,run);
        Require(carrier.Freight==null&&carrier.Cargo==0&&carrier.WorkOrder!=WorkerOrder.Freight&&
            run.Delivered>0&&grocer.LocalStock(branch,Resource.Food)==run.Delivered,"The completed delivery retained its driver or lost cargo.");
        foreach(int age in new[]{1,5,9,11,14})
        {
            var sim=Start(192,age:age);
            Require((sim.SeatOptions(0).Choices.Single(x=>x.Id=="chassis3").Problem==null)==(age>=9),"Industrial design gate mismatch.");
        }
        var invalid=Start(196).State.Nations[0].Seat;invalid.Set("host0",2);invalid.Set("host1",2);
        bool rejected=false;
        try{SeatEnterpriseRules.Validate(invalid);}catch(InvalidDataException){rejected=true;}
        Require(rejected,"Duplicate foreign branch host accepted.");
        foreach(var (id,key,value) in new[]{(195,"rest",4),(195,"repairs",1),(196,"paid0",3),(196,"paid1",1)})
        {
            var corrupt=Start(id).State.Nations[0].Seat;corrupt.Set(key,value);
            try{SeatEnterpriseRules.Validate(corrupt);}catch(InvalidDataException){continue;}
            throw new InvalidOperationException($"Invalid {id} register accepted {key}.");
        }
        Console.WriteLine("Enterprise 191–202 · household and subsidiary cash, stock, real freight, commissions, risk recovery, trade, save branches, five Ages.");
    }
}
