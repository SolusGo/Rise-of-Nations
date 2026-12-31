using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void EnterpriseBoard(Nation n,SeatBoard b)=>new Enterprise(this,n,b).Present();
    private void EnterpriseDay(Nation n)=>new Enterprise(this,n,null).Review();

    // A board is rebuilt just before execution. No materials, customers or
    // routes are reserved by opening it. Finished batches live in Accounts.
    private sealed partial class Enterprise
    {
        readonly Nation n;
        readonly Simulation sim;
        readonly SeatState s;
        readonly SeatBoard? b;
        readonly int era;
        GameState World=>sim.State;
        int Day=>sim.Day;
        public Enterprise(Simulation game,Nation owner,SeatBoard? board)
        {
            sim=game;n=owner;s=n.Seat;b=board;era=game.MandateEra(n);
        }
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        void Move(string key,int delta,int max=12)=>Set(key,Math.Clamp(R(key)+delta,0,max));
        void Risk(int change)=>Move("risk",change);
        void Trust(int change)=>s.Trust=Math.Clamp(s.Trust+change,0,100);
        void Report(string title,string text,int trust=0)=>sim.Minute(n,title,text,trust);
        void Offer(string id,string name,string effect,int cost,int priority,Action apply,string? block=null)
            =>b!.Offer(id,name,effect,cost,block,priority,()=>{apply();return effect;});
        void Show(string title,string details,string badge,bool earned,string crisis)
        {
            string period=sim.HasAges?era switch{0=>"Craft production",1=>"Guild workshops",2=>"Industrial methods",3=>"Modern production",_=>"Automated production"}:"Standing industry";
            b!.Describe(title,$"{period} · business risk {R("risk")}/12\n{details}");b.Badge(badge,earned);
            if(R("risk")>=6)b.Warn(crisis+" Lost confidence costs 8% national trade.");
        }
        bool Stock(Dictionary<Resource,float> bill,Point? location=null)=>sim.CanPayNearby(n.Id,bill,location??n.Capital);
        void Pay(Dictionary<Resource,float> bill,Point? location=null)
        {
            foreach(var (item,qty) in bill)sim.SpendNear(n.Id,item,qty,location??n.Capital);
        }
        static string Cost(Dictionary<Resource,float> bill)=>string.Join(", ",bill.Select(p=>$"{p.Value:0.#} {p.Key}"));
        void Credit(int amount)=>n.Store(Resource.Gold,amount,float.PositiveInfinity);
        Settlement? Town()=>sim.MandateTown(n,R("town"));
        Citizen? Person(string key)=>sim.Competitor(n,R(key));
        IEnumerable<Building> Sites()=>sim.ReviewSites(n.Id).Where(Usable);
        bool Usable(Building site)=>site.Nation==n.Id && site.Complete && site.Health>0 && site.Design?.Paused!=true &&
            (sim.SettlementOf(site) is not {} t || sim.Occupant(t)==null);
        Building? Site(string key)=>World.Buildings.TryGetValue(R(key),out var site) && Usable(site)?site:null;
        IEnumerable<Citizen> Customers()=>sim.Trials(n).Where(c=>c.Unit==null && c.Hunger<20 && c.AgentMission==0 && !c.Reserved);
        Citizen? Buyer(int price,Point? counter=null)=>Customers().Where(c=>c.Wealth>=price+1 && c.Id!=R("previousBuyer") &&
            (counter==null || c.Position.DistanceTo(counter.Value)<=20+era*3)).MaxBy(c=>c.Wealth);
        void Sale(Citizen buyer,int price,int happiness)
        {
            buyer.Wealth-=price;Credit(price);Set("previousBuyer",buyer.Id);
            buyer.Happiness=Math.Min(100,buyer.Happiness+happiness);
        }
        bool Available(Nation host)=>host.Id!=n.Id && host.AbsorbedBy==null && sim.KnowsNation(n.Id,host.Id) &&
            (!sim.HasDiplomacy || !sim.MayFight(n.Id,host.Id));
        Nation? Host(int slot)
        {
            int index=R("host"+slot)-1;
            return (uint)index<World.Nations.Count?World.Nations[index]:null;
        }
        public void Present()
        {
            switch(s.Number)
            {
                case 191:Architecture();break;
                case 192:Vehicles();break;
                case 193:Clothing();break;
                case 194:Families();break;
                case 195:Software();break;
                case 196:Subsidiaries();break;
                case 197:Roadmap();break;
                case 198:Retail();break;
                case 199:Supermarket();break;
                case 200:Furniture();break;
                case 201:Hospitality();break;
                case 202:Devices();break;
            }
            Partners();
        }
        int Built(Settlement t,int plan)=>Sites().Count(x=>(x.Settlement==t.Id || x.Settlement==0 && x.Position.DistanceTo(t.Center)<=24) &&
            (plan switch{1=>x.Kind==B.House,2=>x.Kind==B.Road,_=>x.Kind is B.School or B.MeetingHouse or B.CivicOffice or B.Marketplace}));
        bool Proof(int order)=>order==1?
            Sites().Any(x=>x.Kind is B.Road or B.FreightStation or B.VehiclePlant) ||
                Customers().Any(c=>c.CartInUse || c.Freight!=null):
            World.Companies.Values.Any(c=>c.Nation==n.Id && !c.Archived && c.Members.Length>=2) ||
                Sites().Any(x=>x.Kind==B.Barracks && sim.SiteOperational(x));
        bool Connected()
        {
            if(World.Vessels.Values.Any(v=>v.Nation==n.Id && v.Health>0 && v.Crew.Length>0 &&
                v.Position.DistanceTo(n.Capital)>36 && v.Hold.Any(x=>x>0)))return true;
            return sim.VotingTowns(n).Any(t=>!t.Capital && t.CapitalAccess && (t.Accounts?.LastImports?.Count>0 || t.Accounts?.LastExports?.Count>0)) ||
                n.Money.LastTrade?.Exports>0;
        }
        bool Clash()=>R("bridge")==0 && (R("modules")&5)==5;
        int Modules()=>System.Numerics.BitOperations.PopCount((uint)R("modules"));
        public void Review()
        {
            switch(s.Number)
            {
                case 191 when R("days")>0:ReviewPlan();break;
                case 192 when R("order")>0:ReviewFleet();break;
                case 193:ReviewCollection();break;
                case 194 when R("fair")>0:ReviewFair();break;
                case 194 when R("caravan")>0:
                {
                    Move("caravan",-1,10);
                    var sponsor=Person("family"+R("house"));
                    if(sponsor!=null && Connected())
                    {
                        Add("journeys");Add("vote"+R("house"));Risk(-2);
                        Set("caravan",0);Set("investment",0);Set("house",0);
                        Report("Merchant expedition",$"{sponsor.PersonalName} earned a legislative endorsement from a loaded voyage or commercial delivery.",3);
                    }
                    else if(sponsor==null || R("caravan")==0)
                    {
                        Set("caravan",0);Set("house",0);Set("investment",0);Risk(6);
                        Report("Expedition failed","The sponsor or freight was unavailable. The investment was spent.",-3);
                    }
                    break;
                }
                case 195:
                {
                    Move("rest",-1);Move("bridge",-1);int modules=Modules();
                    if(modules==0)break;
                    int bill=modules+(Clash()?2:0);
                    if(R("credit")>=bill)
                    {
                        Move("credit",-bill,20);Set("active",Clash()?0:R("modules"));
                        if(!Clash()){Add("uptime");Risk(-1);}else Risk(2);
                    }
                    else{Set("active",0);Risk(2);}
                    break;
                }
                case 196:
                {
                    for(int i=0;i<2;i++)
                    {
                        string cash="cash"+i,goods="goods"+i;
                        if(Host(i) is not {} host)continue;
                        bool connected=Available(host);
                        if(!connected){Risk(2);continue;}
                        if(R(goods)>0 && R(cash)<9995)
                        {
                            int sale=2+Math.Min(2,era/2)+(sim.HasDiplomacy && sim.Agreements(n.Id,host.Id).Any()?1:0);
                            Move(goods,-1,20);Move(cash,sale,10000);Add("turnover"+i,sale);
                        }
                        if((Day+i)%2!=0)continue;
                        if(R(cash)>0){Move(cash,-1,10000);Add("cost"+i);}
                        else Risk(2);
                    }
                    break;
                }
                case 197 when R("track")>0:
                {
                    if(R("prototype")!=0 && TrialWork())Move("trials",1,5);
                    Move("lab",-1,15);
                    if(R("lab")==0)
                    {Risk(6);Set("prototype",0);Set("track",0);Report("Roadmap expired","The prototype missed its launch window.",-3);}
                    break;
                }
                default:ReviewShops();break;
            }
            ReviewPartners();
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void EnterpriseEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("risk")>=6)change(E.Trade,-.08f);
        if(R("businessDays")>0)change(s.Number switch{
            192 when R("fleet")==1=>E.Hauling,192=>E.March,194=>E.Trade,201=>E.Influence,_=>E.Research},.06f);
        switch(s.Number)
        {
            case 191 when R("days")>0:
                change(R("plan") switch{1=>E.Housebuilding,2=>E.Roadworks,_=>E.CivicBuilding},.12f);break;
            case 192 when R("customer")>0:
                change(R("customer")==1?E.Hauling:E.March,.02f*Math.Min(6,R("proven")));break;
            case 193:change(E.Happiness,Math.Min(4,R("sold")/2));break;
            case 194:change(E.Sailing,.03f*Math.Min(4,R("journeys")));break;
            case 195:
                if((R("active")&1)>0)change(E.Hauling,.1f);
                if((R("active")&2)>0)change(E.Research,.08f);
                if((R("active")&4)>0)change(E.Construction,.1f);
                break;
            case 196:change(E.Trade,.01f*Math.Min(10,R("dividends")));break;
            case 197 when R("released")>0:
                change(R("released") switch{1=>E.Timber,2=>E.Harvest,_=>E.Research},.03f*Math.Min(5,R("generation")));break;
            case 198:change(E.Trade,.001f*(s.Read("satisfaction",50)-50));break;
            case 199 when R("cold")>0:change(E.Hauling,.09f);break;
            case 200:change(E.Happiness,Math.Min(5,R("homes")/2));break;
            case 201:change(E.Influence,.02f*Math.Min(5,R("international")));break;
            case 202:change(E.Industry,.02f*Math.Min(6,R("devices")));break;
        }
    }
}
