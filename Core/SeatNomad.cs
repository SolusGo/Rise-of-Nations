using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private void NomadBoard(Nation n,SeatBoard b)=>new TransitOffice(this,n,b).Nomads();
    private void NomadDay(Nation n)=>new TransitOffice(this,n,null).Nomads();

    // Travelling offices own a temporary appointment. The campaign's usual
    // orders, freight, settlement and stock-drive systems remain authoritative.
    private sealed partial class TransitOffice
    {
        bool SecureMeals=>n.MealCoverage>=.95f;
        Citizen[]? campTravellers;
        Citizen[] CampTravellers=>campTravellers??=Volunteers().ToArray();
        int SeasonCode=>1+(Day-1)/6;
        bool Spare(int quantity,Point near)=>SecureMeals&&n.Amount(Resource.Food)-quantity>=
            Math.Max(sim.LockedReserve(n.Id),sim.Rules.Meal*4*Math.Max(1,s.Census.Adults))&&
            sim.CanPayNearby(n.Id,new(){[Resource.Food]=quantity},near);
        void MoveCamp(int value)=>Set("cohesion",Math.Clamp(R("cohesion")+value,0,100));
        IEnumerable<Citizen> Hosts(Building place)=>sim.Trials(n).Where(c=>c.Id!=R("carrier")&&c.Id!=R("rider")&&
            c.Position.DistanceTo(place.Position)<18&&c.Happiness>=42&&MandateCivilian(c)&&c.Migration==null);
        static void Encourage(Citizen c,int points=3)=>c.Happiness=Math.Clamp(c.Happiness+points,0,100);
        int Charter=>R("charter");

        void CampBoard(string title,string body,string award,bool won,string permit,string label,int gold=3,Action? setup=null)
        {
            string stage=!sim.HasAges?"Mobile institutions":era switch{0=>"Foot parties",1=>"Seasonal caravans",2=>"Field services",3=>"Motor services",_=>"Long-range camps"};
            b!.Describe(title,$"{stage} · {sim.CurrentSeason} · delay {R("delay")}/12 · destination #{R("to")} · deadline {(Active?R("until").ToString():"none")}\n"+
                $"Delegate {Person("carrier")?.PersonalName??"unassigned"} · camp #{R("camp")} · visits {R("visits")} · stage days {R("rest")}\n"+body);
            b.Badge(award,won);
            if(Crisis)b.Warn("The itinerary broke down. Regroup before departure. Six delay reduces hauling by 8%.");
            Choice(permit,label,"Open this travelling institution. No one departs before a destination is chosen.",gold,14,
                ()=>{Set("charter",1);setup?.Invoke();},Charter>0?"Already commissioned.":null);
            Choice("reserve","Pack a reserve ration","Set aside two food above the protected reserve for two additional days on the next leg.",0,
                !Active&&Crisis?2:0,()=>{Use(Resource.Food,2);Set("reserve",2);},
                Charter==0||Active||R("reserve")>0||!Spare(2,n.Capital)?"Need unused cargo space, an idle camp and two surplus food.":null);
            Choice("regroup","Regroup the travelling party","Release temporary travel orders. Clear six delay. Committed provisions remain spent.",2,Crisis?18:0,()=>{
                ReleaseDispatch();Set("until",0);Set("rest",0);Risk(-6);
                if(s.Number==515)Set("leg",0);
                if(s.Number==513)MoveCamp(25);
            },!Active&&!Crisis?"No current journey or disruption.":null);
        }

        void Stage(Building place,string note,string? reason=null,int provisions=1,int term=6,bool pair=false,
            int priority=10,Action? depart=null,Citizen? traveller=null,Citizen? companion=null)
        {
            Point destination=sim.BuildingEntrance(place);
            bool Eligible(Citizen c)=>Idle(c)&&c.Position.DistanceTo(destination)>=5&&sim.SameShore(c.Position,destination);
            var person=traveller??CampTravellers.FirstOrDefault(Eligible);
            var rider=pair?companion??CampTravellers.FirstOrDefault(c=>c!=person&&Eligible(c)):null;
            int duration=term+era+R("reserve");
            Choice("go"+place.Id,"Travel to "+place.Kind+" #"+place.Id,$"{person?.PersonalName??"Volunteer"}"+(pair?" and "+(rider?.PersonalName??"companion"):"")+
                $" · {provisions} food · {duration} days. "+note,0,priority,()=>{
                    if(!Send(person!,place,duration,rider)){Report("Route closed","The party stayed home with its supplies.");return;}
                    sim.SpendNear(n.Id,Resource.Food,provisions,person!.Position);
                    Set("reserve",0);Set("rest",0);Set("start",Day);depart?.Invoke();
                },reason??(R("sample")>0?"Finish the extra observations.":Charter==0||Active||Crisis?"Commission the office and clear the previous journey.":person==null||!Eligible(person)||
                    pair&&(rider==null||person==rider||!Eligible(rider))?"Requires free participants at least five metres away on this shore.":
                    !Spare(provisions,person.Position)?"Bring surplus provisions within reach of the party.":null));
        }

        // A null result waits for on-site conditions, such as the arrival of
        // livestock, a complete lesson or an actual trade customer.
        void TravelDay(string key,string success,string failure,Func<Building,bool?> resolve,bool cancel=false)
        {
            if(!Active)return;
            var place=Site("to");var walker=Person("carrier");var partner=Person("rider");
            bool Free(Citizen? c)=>Ours(c)&&!c!.PausedWorkQueue&&c.PendingTasks is not {Count:>0};
            bool failed=cancel||place==null||!Free(walker)||R("rider")!=0&&!Free(partner);
            bool? result=failed?false:null;
            if(!failed&&AtDoor(walker,place)&&(partner==null||AtDoor(partner,place)))
            {
                Add("rest");
                result=resolve(place!);
            }
            if(result==null&&!Due)return;
            if(result==true)
            {
                Add("visits");Set("camp",place!.Id);Set("arrived",Day);Encourage(walker!);
                if(partner!=null)Encourage(partner);
                CampReceipt();
            }
            ReleaseDispatch();
            Finish(result==true,key,success,failure);
        }

        public void Nomads()
        {
            if(b==null)AfterCamp();
            switch(s.Number)
            {
                case 501:PolarCamp();break;case 502:Desert();break;case 503:Frontier();break;
                case 504:Institutions();break;case 505:Oasis();break;case 506:Steppe();break;
                case 507:RoyalCourt();break;case 508:Relocation();break;case 509:Grazing();break;
                case 510:Pedlars();break;case 511:Tutors();break;case 512:Workshops();break;
                case 513:Refuge();break;case 514:FishingCamp();break;case 515:Pilgrims();break;
            }
            if(b!=null)AfterCamp();
        }
    }
}
public sealed partial class NationPolicy
{
    internal static void NomadEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("sustain")>0)change(SeatNomadAfter.Effect(s),.08f);
        if(R("delay")>=6)change(E.Hauling,-.08f);
        switch(s.Number)
        {
            case 501:change(E.Research,.03f*Math.Min(4,R("reports")));break;
            case 502:change(E.Trade,.025f*Math.Min(4,R("crossings")));break;
            case 503:change(R("focus")==1?E.Harvest:E.Construction,.02f*Math.Min(5,R("districts")));break;
            case 504:if(R("service")>0)change(R("office")==1?E.Recovery:E.Research,.12f);break;
            case 505:if(R("access")>0)change(R("resource")==1?E.Food:E.Storage,.11f);break;
            case 506:change(E.March,.025f*Math.Min(4,R("assemblies")));break;
            case 507:if(R("session")>0)change(R("agenda")==1?E.CivicBuilding:E.Influence,.12f);break;
            case 508:change(E.Happiness,Math.Min(4,R("mandates")));break;
            case 509:change(E.Harvest,.025f*Math.Min(4,R("drives")));break;
            case 510:change(E.Trade,.025f*Math.Min(4,R("sales")));break;
            case 511:change(E.Research,.025f*Math.Min(4,R("lessons")));break;
            case 512:change(E.Industry,.025f*Math.Min(4,R("contracts")));break;
            case 513:change(E.Recovery,.025f*Math.Min(4,R("arrivals")));break;
            case 514:if(R("fishing")>0)change(E.Foraging,.12f);break;
            case 515:change(E.Influence,.04f*Math.Min(3,R("journeys")));break;
        }
    }
}
