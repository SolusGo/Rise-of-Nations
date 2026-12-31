using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void AgrarianBoard(Nation n,SeatBoard b)=>new Stewardship(this,n,b).Agrarian();
    private void AgrarianDay(Nation n)=>new Stewardship(this,n,null).Agrarian();

    // Administration appoints civic volunteers. It never replaces a resident's
    // current work order, picks up goods in transit or enters a foreign holding.
    private sealed partial class Stewardship
    {
        readonly Simulation sim;
        readonly Nation n;
        readonly SeatState s;
        readonly SeatBoard? b;
        readonly int era;
        int Day=>sim.Day;
        int SeasonIndex=>(Day-1)/6;
        Season SeasonNow=>sim.CurrentSeason;
        bool Winter=>SeasonNow==Season.Winter;
        int R(string key)=>s.Read(key);
        void Set(string key,int v)=>s.Set(key,v);
        void Add(string key,int v=1)=>s.Add(key,v);
        void Move(string key,int v,int cap=12)=>Set(key,Math.Clamp(R(key)+v,0,cap));
        bool Crisis=>R("stress")>=6;
        void Risk(int v)=>Move("stress",v);
        bool Due=>R("due")!=0&&Day>=R("due");
        float Production=>n.Production[(int)Resource.Food];
        bool Meals=>n.MealCoverage>=.95f;
        public Stewardship(Simulation game,Nation owner,SeatBoard? board)
        {sim=game;n=owner;s=owner.Seat;b=board;era=game.MandateEra(owner);}
        bool Consents(Citizen c)=>MandateCivilian(c)&&c.Happiness>=45&&c.Hunger<20&&c.Migration==null&&
            c.Age<sim.Rules.RetirementAge&&c.StrikeUntilDay<=Day;
        IEnumerable<Citizen> Willing()=>sim.Trials(n).Where(Consents);
        Citizen? Worker(string key)=>sim.Competitor(n,R(key)) is {} c&&Consents(c)?c:null;
        static void Thank(Citizen? c,int amount=3)
        {if(c!=null)c.Happiness=Math.Clamp(c.Happiness+amount,0,100);}
        Settlement? Town()=>sim.MandateTown(n,R("town"));
        bool Usable(Building x)=>x.Nation==n.Id&&x.Complete&&x.Health>0&&x.Design?.Paused!=true&&
            (sim.SettlementOf(x) is not {} t||sim.Occupant(t)==null);
        IEnumerable<Building> Sites()=>sim.ReviewSites(n.Id).Where(Usable);
        Building? Site(string key)=>sim.State.Buildings.TryGetValue(R(key),out var x)&&Usable(x)?x:null;
        FarmPlot? Plot(Building? x)=>sim.HasFood&&x!=null&&sim.Food.Fields.TryGetValue(x.Id,out var p)&&p.Nation==n.Id?p:null;
        Herd? Stock(Building? x)=>sim.HasFood&&x!=null&&sim.Food.Herds.TryGetValue(x.Id,out var h)&&h.Nation==n.Id?h:null;
        int Depot(Building? x)=>!sim.HasLocalInventories?0:x==null?-1:sim.DepotCapacity(x,Resource.Food)>0?x.Id:sim.FieldStore(x);
        Point Near(Building? site)=>site==null?n.Capital:sim.BuildingEntrance(site);
        bool Has(Resource material,int units,Building? site=null)=>sim.CanPayNearby(n.Id,new(){[material]=units},Near(site));
        void Pay(Resource material,int units,Building? site=null)=>sim.SpendNear(n.Id,material,units,Near(site));
        bool Surplus(int units,int days=4,Building? site=null)=>Meals&&n.Amount(Resource.Food)-units>=
            Math.Max(sim.LockedReserve(n.Id),sim.Rules.Meal*days*Math.Max(1,s.Census.Adults))&&Has(Resource.Food,units,site);
        float Space(Building? x)
        {
            int depot=Depot(x);
            if(depot<0)return 0;
            if(sim.HasFood)return sim.FoodSpace(n.Id,depot);
            if(!sim.HasLocalInventories)return sim.Storage(n.Id,Resource.Food)-n.Amount(Resource.Food);
            var target=sim.State.Buildings[depot];return sim.DepotCapacity(target,Resource.Food)-sim.LocalStock(target,Resource.Food);
        }
        bool Grow(Building? x,FoodKind kind,int amount)
        {
            if(x==null||Space(x)<amount)return false;
            int depot=Depot(x);
            if(sim.HasFood)return sim.PutFood(n.Id,depot,kind,amount)>=amount-.001f;
            if(!sim.HasLocalInventories)return n.Store(Resource.Food,amount,sim.Storage(n.Id,Resource.Food))>=amount-.001f;
            var store=sim.State.Buildings[depot];
            store.Inventory??=new float[Nation.ResourceCount];
            store.Inventory[0]+=amount;n.Stock[0]+=amount;n.ProducedToday[0]+=amount;
            return true;
        }
        void Report(string topic,string text,int trust=0)=>sim.Minute(n,topic,text,trust);
        void Outcome(bool success,string topic,string good,string bad,string counter)
        {
            if(success)Add(counter);
            Set("due",0);Risk(success?-3:6);Report(topic,success?good:bad,success?2:-3);
        }
        void Show(string title,string description,string medal,bool won,string warning)
        {
            string stage=sim.HasAges?era switch{0=>"Hand cultivation",1=>"Village husbandry",2=>"Industrial farms",3=>"Precision farming",_=>"Automated agriculture"}:"Seasonal cultivation";
            b!.Describe(title,$"{stage} · {SeasonNow} · food produced {Production:0.#} · pressure {R("stress")}/12\n"+description);
            b.Badge(medal,won);
            if(Crisis)b.Warn(warning+" The disruption reduces harvests by 8% at six pressure or more.");
        }
        void Choice(string id,string label,string note,int cost,int ai,Action apply,string? block=null)=>
            b!.Offer(id,label,note,cost,block,ai,()=>{apply();return note;});
        void AgrarianTowns(string id,string note,Action<Settlement> select)
        {
            foreach(var t in sim.VotingTowns(n).Take(12))
                Choice(id+t.Id,"Select "+t.Name,note,0,Town()==null?10:0,()=>{Set("town",t.Id);select(t);},
                    R("due")>0||Town()==t?"Finish the current commitment or choose another district.":null);
        }
        public void Agrarian()
        {
            switch(s.Number)
            {
                case 291:Union();break;case 292:Orchard();break;case 293:Commune();break;
                case 294:Pastoral();break;case 295:Grain();break;case 296:Rice();break;
                case 297:Vineyard();break;case 298:Estate();break;case 299:Apiary();break;case 300:Machinery();break;
            }
            if(b!=null)RuralFollowup();
            else if(s.Number==294)
            {
                GrazingWatch();
            }
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void AgrarianEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("stress")>=6)change(E.Harvest,-.08f);
        switch(s.Number)
        {
            case 291 when R("due")>0:change(E.Harvest,.12f);break;
            case 292:change(E.Food,.02f*Math.Min(5,R("vintages")));break;
            case 293:change(E.Storage,.03f*Math.Min(4,R("rounds")));break;
            case 294:change(E.Hauling,.025f*Math.Min(4,R("moves")));break;
            case 295:change(E.Trade,.025f*Math.Min(4,R("shipments")));break;
            case 296 when R("water")>0:change(E.Harvest,.08f);break;
            case 297:change(E.Influence,.03f*Math.Min(4,R("labels")));break;
            case 298 when R("size")>0:change(E.Harvest,.05f*R("size"));change(E.Housebuilding,-.04f*R("size"));break;
            case 299:change(E.Harvest,.03f*R("cover"));break;
            case 300 when R("due")>0:change(R("use")==1?E.FarmBuilding:E.Hauling,.12f);break;
        }
    }
}
