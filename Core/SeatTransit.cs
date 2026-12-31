using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void TransitBoard(Nation n,SeatBoard b)=>new TransitOffice(this,n,b).Open();
    private void TransitDay(Nation n)=>new TransitOffice(this,n,null).Open();
    private void CloseTransit(Nation n)=>new TransitOffice(this,n,null).ReleaseDispatch();

    private sealed partial class TransitOffice
    {
        readonly Simulation sim;
        readonly Nation n;
        readonly SeatState s;
        readonly SeatBoard? b;
        readonly int era;
        GameState World=>sim.State;
        int Day=>sim.Day;
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int delta=1)=>s.Add(key,delta);
        void Risk(int amount)=>Set("delay",Math.Clamp(R("delay")+amount,0,12));
        bool Crisis=>R("delay")>=6;
        bool Active=>R("until")!=0;
        bool Due=>Active&&Day>=R("until");
        public TransitOffice(Simulation game,Nation owner,SeatBoard? board)
        {sim=game;n=owner;s=n.Seat;b=board;era=sim.MandateEra(owner);}
        void Report(string name,string text,int trust=0)=>sim.Minute(n,name,text,trust);
        void Show(string title,string text,string award,bool won,string crisis)
        {
            string eraName=sim.HasAges?era switch{0=>"Foot trails",1=>"Coach roads",2=>"Industrial routes",3=>"Motor routes",_=>"Automated services"}:"Scheduled services";
            b!.Describe(title,$"{eraName} · disruption {R("delay")}/12 · deadline {(Active?R("until").ToString():"none")}\n"+text);
            b.Badge(award,won);
            if(Crisis)b.Warn(crisis+" At six disruption, hauling efficiency falls 8%.");
        }
        void Choice(string id,string title,string details,int price,int ai,Action act,string? problem=null)=>
            b!.Offer(id,title,details,price,problem,ai,()=>{act();return details;});
        void Finish(bool arrived,string key,string good,string bad)
        {
            if(arrived){Add(key);Receipt();}
            Risk(arrived?-3:6);Set("until",0);
            Report(arrived?"Service completed":"Service interrupted",arrived?good:bad,arrived?2:-3);
        }
        bool OpenSite(Building x)=>x.Nation==n.Id&&x.Complete&&x.Health>0&&x.Design?.Paused!=true&&
            (sim.SettlementOf(x) is not {} t||sim.Occupant(t)==null);
        Building? Site(int id)=>World.Buildings.TryGetValue(id,out var x)&&OpenSite(x)?x:null;
        Building? Site(string key)=>Site(R(key));
        IEnumerable<Building> Sites()=>sim.ReviewSites(n.Id).Where(OpenSite);
        Citizen? Person(string key)=>World.Citizens.TryGetValue(R(key),out var c)&&c.Nation==n.Id&&c.Health>0?c:null;
        bool Idle(Citizen c)=>sim.CanOrder(c,n.Id)&&c.WorkOrder==WorkerOrder.Automatic&&c.Activity==Activity.Idle&&
            !c.Moving&&c.Workplace==0&&c.Cargo==0&&c.Freight==null&&c.Supply==null&&c.Resupply==null&&c.PausedDelivery==null&&
            c.PendingTasks is not {Count:>0}&&!c.PausedWorkQueue&&c.Migration==null&&c.Court==null&&c.Embarked==0&&
            c.AgentMission==0&&(c.Id!=n.Leader?.Citizen||s.Number==507)&&c.IslandCamp==0&&c.RescuedFrom==0&&c.Happiness>=45&&c.Hunger<20&&c.StrikeUntilDay<=Day;
        IEnumerable<Citizen> Volunteers()=>sim.Trials(n).Where(Idle);
        bool Have(Resource material,int amount,Building? location=null)=>sim.CanPayNearby(n.Id,new(){[material]=amount},location==null?n.Capital:sim.BuildingEntrance(location));
        void Use(Resource material,int amount,Building? location=null)=>sim.SpendNear(n.Id,material,amount,location==null?n.Capital:sim.BuildingEntrance(location));
        bool Known(Nation partner)=>partner.Id!=n.Id&&partner.AbsorbedBy==null&&sim.KnowsNation(n.Id,partner.Id)&&
            (!sim.HasDiplomacy||!sim.MayFight(n.Id,partner.Id));
        public void Open()
        {
            switch(s.Number)
            {
                case 331:Rail();break;case 332:Air();break;case 333:Couriers();break;case 334:Truck();break;
                case 335:Taxi();break;case 336:Commute();break;case 337:Shipping();break;
                case 338:Postal();break;case 339:Canal();break;case 340:Crossing();break;
            }
            Returns();
        }
        // Only the exact temporary itinerary issued by this office can be
        // released. A newer movement order, queue or manual task wins.
        bool Ours(Citizen? c)=>c!=null&&R("appointed")>0&&c.WorkOrder==WorkerOrder.Hold&&
            c.Workplace==0&&c.Embarked==0&&c.Unit==null&&c.Freight==null&&c.Court==null&&c.Cargo==0&&
            c.Migration==null&&c.Supply==null&&c.Resupply==null&&c.AgentMission==0&&
            (int)MathF.Round(c.WorkPoint.X*1000)==R("x")-500000&&(int)MathF.Round(c.WorkPoint.Y*1000)==R("y")-500000;
        public void ReleaseDispatch()
        {
            if(R("appointed")==0)return;
            foreach(string key in new[]{"carrier","rider"})
            {
                var c=Person(key);
                if(!Ours(c))continue;
                c!.CartInUse=false;
                if(c.PendingTasks is not {Count:>0}&&!c.PausedWorkQueue)c.WorkOrder=WorkerOrder.Automatic;
            }
            Set("appointed",0);
        }
        bool Send(Citizen carrier,Building destination,int days,Citizen? rider=null)
        {
            Point target=sim.BuildingEntrance(destination);
            if(!Idle(carrier)||rider!=null&&(!Idle(rider)||rider==carrier)||carrier.Position.DistanceTo(target)<5)return false;
            var path=sim.TravelRoute(carrier.Position,target,n.Id);
            if(path.Count==0||path[^1].DistanceTo(target)>1)return false;
            var second=rider==null?null:sim.TravelRoute(rider.Position,target,n.Id);
            if(rider!=null&&(second!.Count==0||second[^1].DistanceTo(target)>1))return false;
            void Trip(Citizen c,List<Point> route)
            {
                sim.BeginWorkOrder(c,WorkerOrder.Hold,true);
                c.WorkPoint=target;sim.FollowRoute(c,target,route);c.Activity=Activity.GoingToWork;
                c.CartInUse=rider!=null;
            }
            Trip(carrier,path);if(rider!=null)Trip(rider,second!);
            Set("carrier",carrier.Id);Set("rider",rider?.Id??0);Set("to",destination.Id);
            Set("x",500000+(int)MathF.Round(target.X*1000));Set("y",500000+(int)MathF.Round(target.Y*1000));
            Set("appointed",1);Set("until",Day+days);return true;
        }
        bool AtDoor(Citizen? c,Building? site)=>site!=null&&Ours(c)&&
            c!.Position.DistanceTo(sim.BuildingEntrance(site))<=2.5f;
    }
}

public sealed partial class NationPolicy
{
    internal static void TransitEffects(SeatState s,Action<E,float> change)
    {
        int R(string k)=>s.Read(k);
        if(R("delay")>=6)change(E.Hauling,-.08f);
        if(R("serviceDays")>0 && s.Number is 331 or 332 or 334 or 336 or 337 or 339)
            change(s.Number switch{331=>E.Hauling,332=>E.Influence,334=>E.Storage,336=>E.Industry,_=>E.Sailing},.08f);
        switch(s.Number)
        {
            case 331:change(E.Industry,.02f*Math.Min(5,R("services")));break;
            case 332:change(E.Influence,.025f*Math.Min(4,R("connections")));break;
            case 333:change(E.Trade,.02f*Math.Min(5,R("contracts")));break;
            case 334:change(E.Hauling,.02f*Math.Min(6,R("hauls")));break;
            case 335:change(E.Happiness,Math.Min(4,R("fares")));break;
            case 336:change(E.Housebuilding,.02f*Math.Min(5,R("commutes")));break;
            case 337:change(E.Trade,.03f*Math.Min(4,R("sailings")));break;
            case 338:change(E.Influence,.02f*Math.Min(5,R("letters")));break;
            case 339 when R("depth")>0:change(E.Sailing,.02f*R("depth"));break;
            case 340 when R("safe")>0:change(E.Roadworks,.1f);break;
        }
    }
}
