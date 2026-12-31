using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using F=Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CulinaryFollowup(Balance rules)
    {
        ServicePair(rules,442,"town",g=>{
            g.Next();g.Act("roster");g.Next();g.Act("nightOven");g.Next();
            g.Need(g.R("nightBakes")==1&&g.R("batches")==1&&g.N.Amount(R.Wood)==100,"Shared oven consumed new fuel.");
        });
        ServicePair(rules,443,"local",g=>{
            g.Next();g.Act("roast");g.Next();g.Act("darken");g.Next();float food=g.N.Amount(R.Food);g.Act("cup");
            g.Need(g.R("roast")==1&&g.N.Amount(R.Food)==food-1&&g.R("cafes")==0,"Tasting became a full service.");
            g.Next();g.Act("cafe");
        });
        ServicePair(rules,444,"class",g=>{
            g.Next();float food=g.N.Amount(R.Food);g.Act("test");
            g.Need(g.R("tuition")==2&&g.R("recipes")==0&&g.N.Amount(R.Food)==food-1,"Lesson bypassed exam.");
            g.Next();g.Act("dish1");g.Need(g.R("book")==2,"Recipe failed.");
        });
        ServicePair(rules,445,"round",g=>{
            g.Next();g.Act("collect");g.Next();
            foreach(var c in g.Sim.Trials(g.N))if(c.Id!=g.R("agent"))c.Hunger=12;
            g.Act("share");g.Next();
            g.Need(g.R("milk")==0&&g.R("served")==3&&g.R("dairies")==0&&g.Sim.DecideSeat(0,"cheese")!=null,"Milk duplicated across uses.");
        });
        ServicePair(rules,446,"rights",g=>{
            var dock=g.Build(B.Dock);g.Output(3);g.Next();g.Act("port"+dock.Id);g.Next();g.Act("sanctuary");g.Next(4);
            g.Need(g.R("closures")==1&&g.R("hauls")==0&&g.Sim.DecideSeat(0,"port"+dock.Id)!=null,"Closure did not protect the fishery.");
        });
        ServicePair(rules,447,"guild",g=>{
            var sale=new Treaty{Id=5000,Kind=TreatyKind.GrainSupply,Proposer=1,Receiver=0,Tribute=3,Expires=100};
            g.Sim.State.Treaties.Add(sale.Id,sale);g.Next();g.Act("route5000");int due=g.R("due");g.Next();g.Act("crate");
            g.Need(g.R("due")==due+3&&g.N.Amount(R.Wood)==97,"Crate cost wrong.");
            g.Next(due-g.Sim.Day);sale.LastDeliveryDay=g.Sim.Day;sale.GrainDelivered=3;g.Next();
            g.Need(g.R("exports")==1,"Extended delivery missed.");
        });
        ServicePair(rules,448,"town",g=>{
            g.Next();g.First("house");g.Next();g.Act("guide");
            g.Need(g.R("taste"+g.R("town")%4)==3&&g.R("sessions")==0,"Tasting did not update local preference.");
            g.Next();g.Act("blend3");g.Next();g.Need(g.R("served")==4,"Honey session unrecorded.");
        });
        ServicePair(rules,449,"press",g=>{
            g.Output(2);g.Next();g.Act("harvest");g.Next(3);
            int quality=g.R("quality"),due=g.R("due");g.Act("rack");
            g.Need(g.R("quality")==quality-2&&g.R("due")==due+3,"Racking did not exchange quality for time.");
            g.Next(2);g.Act("release");g.Need(g.R("vintages")==1&&g.R("reserves")==0,"Short lot earned reserve status.");
        });
        ServicePair(rules,450,"manual",g=>{
            g.Next();g.Act("pack");g.Next();
            foreach(var c in g.Sim.Trials(g.N))if(c.Id!=g.R("cook"))c.Hunger=24;
            g.Act("voucher");g.Need(g.R("vouchers")==2&&g.R("packed")==0&&g.R("orders")==0,"Counter voucher duplicated meals.");
        });
        ServicePair(rules,451,"menu",g=>{
            g.Next();g.Act("panel");g.Next(2);var critic=g.Sim.State.Citizens[g.R("panel")];
            int taste=1+((int)critic.Culture+(int)g.Sim.CurrentSeason)%2;
            g.Act("plate"+taste);g.Need(g.R("stars")==1&&g.R("rating")>=8,"Second critic ignored their preference.");
        });
        ServicePair(rules,452,"permit",g=>{
            var point=g.Build(B.School,40);g.Next();g.Act("pitch"+point.Id);
            var visitor=g.Sim.Trials(g.N).First(c=>c.Id!=g.R("vendor"));visitor.Position=point.Position;g.Next();
            g.Act("lastCall");g.Need(g.R("singles")==1&&g.R("stalls")==0&&g.R("due")==0,"Single sale earned busy-pitch credit.");
        });
        ServicePair(rules,453,"kitchen",g=>{
            var point=Enumerable.Range(0,80).Select(i=>g.N.Capital+Point.Polar(i*2.4f,18+i%10))
                .First(x=>g.Sim.Terrain.Walkable(x)&&g.Sim.Terrain.Slope(x)<.34f&&g.Sim.Navigation.Route(g.N.Capital,x).Count>0);
            var stop=g.Sim.AddBuilding(0,B.School,point,1);
            g.Next();g.Act("box");g.Next();float stock=g.N.Amount(R.Food);g.Act("stop"+stop.Id);
            var driver=g.Sim.State.Citizens[g.R("carrier")];
            g.Need(g.R("box")==0&&g.R("packed")==3&&g.N.Amount(R.Food)==stock-3,"Third portion missing.");
            foreach(var c in g.Sim.Trials(g.N).Where(c=>c!=driver).Take(3))c.Position=stop.Position;
            for(int i=0;i<300&&driver.Moving;i++)g.Sim.Move(driver,g.Sim.Step);
            g.Next();g.Need(g.R("served")==3&&g.R("stops")==1&&!driver.CartInUse,"Mobile service count or driver release failed.");
        });
        InstituteAges(rules,442,453);
    }
}
