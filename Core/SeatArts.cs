using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void ArtsBoard(Nation n,SeatBoard b)
    {
        new ArtsCouncil(this,n,b).Present();
        new CulturalWork(this,n,b).Arts();
    }
    private void ArtsDay(Nation n)
    {
        new ArtsCouncil(this,n,null).Present();
        if(n.Seat.Read("encoreDays")>0)new CulturalWork(this,n,null).Arts();
    }

    private sealed partial class TransitOffice
    {
        public Citizen? AvailableArtist()=>Volunteers().FirstOrDefault();
        public bool StartTour(Citizen c,Building venue,int days)=>Send(c,venue,days);
        public bool TourArrival(Building? venue)=>AtDoor(Person("carrier"),venue);
    }

    private sealed partial class ArtsCouncil
    {
        readonly Simulation sim;
        readonly Nation n;
        readonly SeatState s;
        readonly SeatBoard? b;
        readonly int era;
        int Day=>sim.Day;
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        bool Open=>R("due")!=0;
        bool Expired=>Open&&Day>=R("due");
        bool Crisis=>R("strain")>=6;
        public ArtsCouncil(Simulation game,Nation owner,SeatBoard? board)
        {sim=game;n=owner;s=owner.Seat;b=board;era=sim.MandateEra(owner);}
        void Risk(int delta)=>Set("strain",Math.Clamp(R("strain")+delta,0,12));
        void Report(string title,string message,int trust=0)=>sim.Minute(n,title,message,trust);
        void Decision(string id,string label,string note,int price,int ai,Action apply,string? block=null)=>
            b!.Offer(id,label,note,price,block,ai,()=>{apply();return note;});
        void Show(string name,string status,string award,bool earned,string problem)
        {
            string age=sim.HasAges?era switch{0=>"Oral tradition",1=>"Guild workshops",2=>"Mass publication",3=>"Public broadcasting",_=>"Immersive media"}:"National arts";
            b!.Describe(name,$"{age} · pressure {R("strain")}/12 · public approval {n.Ministry.Approval}% · deadline {(Open?R("due").ToString():"none")}\n"+status);
            b.Badge(award,earned);
            if(Crisis)b.Warn(problem+" Public confidence reduces influence by 8% at six pressure or higher.");
        }
        static bool Volunteer(Citizen c)=>MandateCivilian(c)&&c.Hunger<20&&c.Happiness>=43&&c.Migration==null&&c.Health>=55;
        Citizen? Person(string key)=>sim.Competitor(n,R(key)) is {} c&&Volunteer(c)?c:null;
        IEnumerable<Citizen> People()=>sim.Trials(n).Where(Volunteer);
        int Talent(Citizen c,int role)=>4+sim.RandomInt(c.Id*173+role*13+s.Number,6)+((int)Disposition(c).Skill%4==role?2:0);
        static void Cheer(Citizen? c,int delta=3)
        {if(c!=null)c.Happiness=Math.Clamp(c.Happiness+delta,0,100);}
        bool Usable(Building x)=>x.Nation==n.Id&&x.Complete&&x.Health>0&&x.Design?.Paused!=true&&
            (sim.SettlementOf(x) is not {} t||sim.Occupant(t)==null);
        IEnumerable<Building> Sites()=>sim.ReviewSites(n.Id).Where(Usable);
        Building? Site(string key)=>sim.State.Buildings.TryGetValue(R(key),out var x)&&Usable(x)?x:null;
        Settlement? Region()=>sim.MandateTown(n,R("region"));
        Point Door(Building? x)=>x==null?n.Capital:sim.BuildingEntrance(x);
        bool Has(Resource item,int qty,Building? x=null)=>sim.CanPayNearby(n.Id,new(){[item]=qty},Door(x));
        void Pay(Resource item,int qty,Building? x=null)=>sim.SpendNear(n.Id,item,qty,Door(x));
        void Close(bool met,string topic,string metric,string success,string failure)
        {
            Set("due",0);Risk(met?-3:6);
            if(met){Add(metric);Remember();}
            Report(topic,met?success:failure,met?3:-3);
        }
        void ChooseRegion(string note)
        {
            foreach(var town in sim.VotingTowns(n).Take(12))
                Decision("region"+town.Id,"Work in "+town.Name,note,0,Region()==null?14:0,()=>Set("region",town.Id),
                    Open||Region()==town?"Finish active work or choose a different district.":null);
        }
        string Title(int key)
        {
            if(key<=0)return "Untitled";
            string[] lead=["Lanterns","A Garden","The Last Ferry","Six Windows","A Thread","Footsteps","The Orchard","Two Voices"];
            string[] end=["at Low Tide","in Winter","across the Vale","before Dawn","under Glass","by the River","in the Mist","on the Hill"];
            return lead[(key-1)%8]+" "+end[(key-1)/8%8];
        }
        void NewTitle()=>Set("piece",1+sim.RandomInt(Day*23+s.Number*7+n.Id,64));
        public void Present()
        {
            switch(s.Number)
            {
                case 401:Fashion();break;case 402:Films();break;case 403:Museum();break;case 404:Conservatory();break;
                case 405:Theatre();break;case 406:Authors();break;case 407:Circus();break;case 408:Opera();break;
                case 409:Studios();break;case 410:Dance();break;case 411:Animation();break;case 412:Photography();break;
            }
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void ArtsEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("strain")>=6)change(E.Influence,-.08f);
        switch(s.Number)
        {
            case 401:change(E.Trade,.025f*Math.Min(4,R("collections")));break;
            case 402:change(E.Influence,.025f*Math.Min(4,R("films")));break;
            case 403:change(E.Research,.02f*Math.Min(5,R("shows")));break;
            case 404:change(E.Happiness,Math.Min(4,R("recitals")));break;
            case 405:change(E.Influence,.025f*Math.Min(4,R("plays")));break;
            case 406:change(E.Research,.02f*Math.Min(6,R("books")));break;
            case 407:change(E.Trade,.02f*Math.Min(6,R("stops")));break;
            case 408:change(E.Happiness,Math.Min(5,R("operas")));break;
            case 409:change(E.Industry,.02f*Math.Min(5,R("works")));break;
            case 410:change(E.Recovery,.025f*Math.Min(4,R("dances")));break;
            case 411:change(E.Research,.03f*Math.Min(4,R("shorts")));break;
            case 412:change(E.Influence,.02f*Math.Min(5,R("plates")));break;
        }
    }
}
