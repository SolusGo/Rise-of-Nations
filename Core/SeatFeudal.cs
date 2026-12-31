using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void FeudalBoard(Nation n,SeatBoard b)=>new FeudalCourt(this,n,b).Present();
    private void FeudalDay(Nation n)=>new FeudalCourt(this,n,null).Review();

    // This short-lived view holds no campaign state. References survive in
    // the seat ledger as IDs and are resolved again on each decision.
    private sealed partial class FeudalCourt
    {
        private readonly Simulation sim;
        private readonly Nation n;
        private readonly SeatState s;
        private readonly SeatBoard? board;
        private readonly int era;
        private int Day=>sim.Day;
        private GameState World=>sim.State;
        public FeudalCourt(Simulation game,Nation nation,SeatBoard? options)
        {
            sim=game;n=nation;s=n.Seat;board=options;era=sim.MandateEra(n);
        }
        private int R(string key)=>s.Read(key);
        private void Set(string key,int value)=>s.Set(key,value);
        private void Add(string key,int amount=1)=>s.Add(key,amount);
        private void Move(string key,int by,int maximum=12)=>Set(key,Math.Clamp(R(key)+by,0,maximum));
        private void Leg(int by)=>s.Legitimacy=Math.Clamp(s.Legitimacy+by,0,100);
        private void Trust(int by)=>s.Trust=Math.Clamp(s.Trust+by,0,100);
        private void Record(string title,string text,int trust=0)=>sim.Minute(n,title,text,trust);
        private Settlement? Town(string key="land")=>sim.MandateTown(n,R(key));
        private Citizen? Lord(string key="lord")=>sim.ServingDirector(n,R(key));
        private IEnumerable<Settlement> Towns()=>sim.VotingTowns(n);
        private List<Citizen>? _candidates;
        private IEnumerable<Citizen> Peers()=>(_candidates??=sim.Trials(n)).Where(c=>c.Id!=n.Leader?.Citizen && c.AgentMission==0);
        private bool Soldier(Citizen c)=>FieldFit(c,n.Id) && c.Field is not {Routed:true} && c.UnpaidServiceDays==0;
        private Citizen? SoldierNear(Point point,int except=0,HashSet<int>? serving=null,int exclude=0,int reserved=0)
        {
            float radius=16+era*3;
            foreach(var p in sim._people.Around(point,radius))
                if(p.Id!=except && p.Id!=exclude && p.Id!=reserved && serving?.Contains(p.Id)!=true && Soldier(p) && p.Position.DistanceTo(point)<=radius)return p;
            return null;
        }
        private bool War()=>World.Wars.Values.Any(w=>w.Ended==null && (w.Attackers.Contains(n.Id)||w.Defenders.Contains(n.Id)));
        private Building? Site(string key)
        {
            return World.Buildings.TryGetValue(R(key),out var b) && b.Nation==n.Id && b.Health>0 && b.Complete &&
                (sim.SettlementOf(b) is not {} t || sim.Occupant(t)==null)?b:null;
        }
        private void Show(string title,string text,string badge,bool won,string? crisis=null)
        {
            string register=sim.HasAges?era switch{0=>"Sworn witnesses",1=>"Sealed rolls",2=>"Printed records",3=>"National registry",_=>"Automated registry"}:"Household rolls";
            board!.Describe(title,register+" · "+text);board.Badge(badge,won);
            if(crisis!=null)board.Warn(crisis);
        }
        private void Offer(string id,string name,string detail,int cost,int priority,Action run,string? block=null)
            =>board!.Offer(id,name,detail,cost,block,priority,()=>{run();return detail;});
        // Succession is uncommon. Only search the national roster when a
        // title actually falls vacant. Never claim an unrelated stranger.
        private bool Succeed()
        {
            int last=R("lord");
            if(last==0)return false;
            Citizen? heir=null;
            foreach(var c in sim.ReviewRoster(n.Id))
            {
                if(c.Parent!=last || !CanServe(c,n.Id) || c.Id==n.Leader?.Citizen)continue;
                if(heir==null || c.Age>heir.Age || c.Age==heir.Age && c.Id<heir.Id)heir=c;
            }
            Set("lord",heir?.Id??0);
            if(heir==null)return false;
            Add("inheritances");
            Record("Hereditary service",$"{heir.PersonalName} inherited the estate and its obligations.",3);
            return true;
        }
        private int Works(Settlement t)
        {
            int count=0;
            foreach(var site in sim.ReviewSites(n.Id))
                if(site.Nation==n.Id && site.Complete && site.Health>0 &&
                    (site.Settlement==t.Id || site.Settlement==0 && site.Position.DistanceTo(t.Center)<=25) &&
                    site.Kind is B.Road or B.Dock or B.Marketplace or B.FreightStation or B.CivicOffice)count++;
            return count;
        }
        private static bool Keep(Building b)=>b.Kind is B.TownHall or B.Gate or B.Watchtower;
        private static bool InTown(Citizen c,Settlement t)=>c.Position.DistanceTo(t.Center)<=24;
        private bool Crisis()=>War() || n.MealCoverage<.90f || n.SeatLostDay>0 || n.MissedPay is {Count:>0} || s.Census.Hungry>0;
        private static bool Occupied(Citizen c)=>c.Workplace>0 || c.WorkOrder is WorkerOrder.Gather or WorkerOrder.Build or WorkerOrder.Freight;
        private int FarmCount()=>sim.ReviewSites(n.Id).Count(b=>b.Nation==n.Id && b.Complete && b.Health>0 &&
            b.Kind is B.Farm or B.Farmhouse or B.Pasture or B.Windmill);
        private static bool Equipped(Citizen c)=>Arm(c)!=null || Weapon(c)!=FieldWeapon.Standard;
        public void Present()
        {
            switch(s.Number)
            {
                case 121:Levy();break;
                case 122:Hold();break;
                case 123:Contract();break;
                case 124:March();break;
                case 125:Knight();break;
                case 126:Manor();break;
                case 127:Lease();break;
                case 128:Chapter();break;
                case 129:Beacons();break;
                case 130:Barons();break;
                case 131:Tributaries();break;
                case 132:Mortgage();break;
                case 133:Pioneers();break;
                case 134:Provinces();break;
                case 135:Diet();break;
            }
            FiefPetitions();
        }

        public void Review()
        {
            switch(s.Number)
            {
                case 121:FeudalMuster();break;
                case 122:ReviewHearths();break;
                case 123 when R("lord")!=0:
                {
                    if(Lord()==null && !Succeed())
                    {
                        Set("contract",0);Set("days",0);Move("breach",4);
                        Record("Extinct service line","No eligible child succeeded. Negotiate a new indenture.",-4);break;
                    }
                    if(R("contract")==0)break;
                    var sworn=Lord()!;
                    bool worked=R("contract")==1?Soldier(sworn) || SoldierNear(n.Capital)!=null:
                        Occupied(sworn) || n.Production[(int)Resource.Wood]+n.Production[(int)Resource.Food]>0;
                    if(worked)Move("earned",1,8);
                    Move("days",-1,8);
                    if(R("days")>0)break;
                    bool success=R("earned")>=3;
                    if(success){Add("fulfilled");Leg(4);Move("breach",-2);}
                    else Move("breach",4);
                    Set("contract",0);
                    Record("Indenture expired",$"{sworn.PersonalName} delivered {R("earned")} days of service. "+(success?"Terms honoured.":"The house is in breach."),success?3:-4);
                    break;
                }
                case 124:
                {
                    Move("survey",-1,12);
                    if(R("land")==0)break;
                    var t=Town();
                    if(t==null || Lord()==null)
                    {
                        Set("powers",0);Set("land",0);Set("lord",0);Move("overreach",4,15);
                        Record("March recalled","The frontier post fell vacant.",-3);break;
                    }
                    int growth=t.Residents-R("peak");
                    if(growth>0)
                    {
                        Add("grown",growth);Set("peak",t.Residents);MandateLoyalty(t,3);Move("overreach",-3,15);
                    }
                    if(R("powers")>0)Move("overreach",R("powers")+(t.CapitalAccess?0:1),15);
                    if(R("overreach")>=8)MandateLoyalty(t,-3);
                    break;
                }
                case 125 when R("lord")!=0:
                {
                    var knight=Lord();
                    if(knight==null && Town()!=null && Lord("page") is {} replacement && Soldier(replacement) && Equipped(replacement))
                    {
                        knight=replacement;Set("lord",replacement.Id);Set("page",0);Set("kit",0);Set("retainer",0);Add("handovers");
                        Record("Successor armed",$"{replacement.PersonalName} took over the fief and its military duty.",2);
                    }
                    if(knight==null || Town()==null)
                    {
                        Set("lord",0);Set("land",0);Set("kit",0);Set("retainer",0);Set("page",0);Move("lapse",3);
                        Record("Fief vacant","The knight or the estate is unavailable.",-2);break;
                    }
                    bool duty=Soldier(knight) && (Equipped(knight) || R("kit")>0);
                    if(duty)
                    {
                        Move("lapse",-1);Add("reviews");Move("retainer",1,8);
                        if(R("retainer")%3==0)sim.AddExperience(knight,1);
                    }
                    else {Move("lapse",1);Set("retainer",0);}
                    Move("kit",-1);
                    break;
                }
                case 126:
                {
                    Move("fair",-1,10);
                    var elder=Lord();
                    if(R("lord")>0 && elder==null){Set("lord",0);Set("load",0);Move("refusal",3);}
                    if(elder==null || R("load")==0)break;
                    int days=R("load");
                    if(s.Census.Hungry>0 || elder.Happiness<42 || days==3 && R("fair")==0)Move("refusal",2);
                    else if(days==1)Move("refusal",-1);
                    if(R("refusal")>=6)break;
                    if(Occupied(elder) || n.Production[(int)Resource.Food]>0)Move("labour",days,8);
                    if(R("labour")>=6)
                    {
                        Add("harvests");Move("labour",-6,8);elder.Happiness=Math.Max(0,elder.Happiness-days);
                        Record("Manor rotation",$"{elder.PersonalName} completed six household work shares.");
                    }
                    break;
                }
                case 127 when R("lease")>0:
                {
                    var t=Town();var merchant=Lord();
                    Move("lease",-1,14);
                    bool built=t!=null && merchant!=null && Works(t)>=R("baseline")+R("scope");
                    if(!built && R("lease")>0 && merchant!=null && t!=null)break;
                    int bond=R("escrow");
                    if(built)
                    {
                        merchant!.Wealth+=bond;Add("works",R("scope"));MandateLoyalty(t!,4);Move("default",-2);
                    }
                    else
                    {
                        n.Store(Resource.Gold,bond,float.PositiveInfinity);Move("default",5);
                    }
                    Record("Concession closed",built?$"{t!.Name} accepted the public works. {bond} gold returned.":$"Unfinished contract. {bond} gold forfeited.",built?3:-5);
                    Set("lease",0);Set("escrow",0);Set("lord",0);Set("land",0);break;
                }
                case 128 when R("deed")>0:
                {
                    int seat=R("deed");
                    if(seat!=2 && Lord("prior")==null || seat!=1 && Lord("reeve")==null)
                    {
                        Set("deed",0);Set("term",0);Record("Vacant benefice","The council lost its representative.",-3);break;
                    }
                    Move("chapter",seat==2?2:-1);Move("commons",seat==1?2:-1);
                    Move("term",-1,8);
                    if(R("term")==0)
                    {
                        if(seat==3){Add("benefices");Leg(3);}
                        Set("deed",0);
                    }
                    break;
                }
                default:ReviewEstates();break;
            }
        }
    }
}
