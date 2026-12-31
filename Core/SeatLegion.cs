using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void LegionBoard(Nation n,SeatBoard b)
    {
        var council=new MilitaryCouncil(this,n,b);
        council.Present();council.OperationalDecisions();
        OfferCompanyMuster(n,b);
    }
    private void LegionDay(Nation n)
    {
        var council=new MilitaryCouncil(this,n,null);
        council.Review();council.ReviewOperations();
    }

    // Appointments are separate from field orders. A commission follows an
    // existing company, respecting casualties, prisoner status and supply.
    private sealed partial class MilitaryCouncil
    {
        readonly Simulation sim;
        readonly Nation n;
        readonly SeatState s;
        readonly SeatBoard? board;
        readonly int era;
        int Day=>sim.Day;
        GameState World=>sim.State;
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        void Move(string key,int delta,int max=12)=>Set(key,Math.Clamp(R(key)+delta,0,max));
        void Trust(int delta)=>s.Trust=Math.Clamp(s.Trust+delta,0,100);
        void Leg(int delta)=>s.Legitimacy=Math.Clamp(s.Legitimacy+delta,0,100);
        void Report(string title,string body,int trust=0)=>sim.Minute(n,title,body,trust);
        void Offer(string id,string label,string detail,int cost,int priority,Action apply,string? block=null)
            =>board!.Offer(id,label,detail,cost,block,priority,()=>{apply();return detail;});
        void Show(string title,string text,string badge,bool earned,string crisis)
        {
            string eraName=sim.HasAges?era switch{0=>"Local drill",1=>"Standing ranks",2=>"Staff corps",3=>"Field communications",_=>"Integrated command"}:"Standing service";
            board!.Describe(title,$"{eraName} · strain {R("strain")}/12\n{text}");
            board.Badge(badge,earned);
            if(R("strain")>=6)board.Warn(crisis);
        }
        public MilitaryCouncil(Simulation game,Nation owner,SeatBoard? panel)
        {
            sim=game;n=owner;s=n.Seat;board=panel;era=game.MandateEra(n);
        }
        Company? Force()=>sim.ActiveCompany(n.Id,R("corps"));
        Citizen? Person(string key)=>World.Citizens.TryGetValue(R(key),out var c) && CanServe(c,n.Id)?c:null;
        Citizen? Member(int id)=>World.Citizens.TryGetValue(id,out var c) && FieldFit(c,n.Id)?c:null;
        Settlement? Town()=>sim.MandateTown(n,R("district"));
        IEnumerable<Company> Companies()=>World.Companies.Values.Where(c=>c.Nation==n.Id && !c.Archived && c.Members.Length>0);
        static bool Voluntary(Citizen c)=>c.Happiness>=45 && c.Hunger<25 && c.UnpaidServiceDays==0 && c.Health>=35 && c.Field is not {Routed:true};
        bool Ready(Citizen c)=>Voluntary(c) && FieldFit(c,n.Id) && c.ShortMeals==0 &&
            (!sim.HasLocalInventories || sim.FieldDays(c)>=1);
        bool Quiet(Citizen c)=>Ready(c) && !c.Moving && c.Activity!=Activity.Fighting && c.Orders.Count==0 &&
            !c.PauseOrders && c.Order==Order.Hold && c.Field is not {UnderOrders:true} && c.Position.DistanceTo(n.Capital)<=24;
        IEnumerable<Citizen> Patrol(Company? company)
        {
            if(company==null)yield break;
            foreach(int id in company.Members)if(Member(id) is {} c && c.Company==company.Id)yield return c;
        }
        IEnumerable<Citizen> Sample()
        {
            var known=new HashSet<int>();
            foreach(var company in Companies())
                foreach(var c in Patrol(company).Take(3))if(known.Add(c.Id))yield return c;
            foreach(var c in sim.Trials(n))if(known.Add(c.Id))yield return c;
            int count=0;
            foreach(var c in sim._people.Around(n.Capital,24))
                if(c.Nation==n.Id && c.Unit!=null && known.Add(c.Id)){yield return c;if(++count>=12)break;}
        }
        bool Majority(Company? force,Func<Citizen,bool> test)
        {
            if(force==null || force.Members.Length==0)return false;
            int needed=force.Members.Length/2+1;
            foreach(var c in Patrol(force))if(Ready(c) && test(c) && --needed==0)return true;
            return false;
        }
        static readonly string[] Compass=["Unassigned","East","South","West","North"];
        int Sector(Point p)
        {
            var d=p-n.Capital;
            return Math.Abs(d.X)>=Math.Abs(d.Y)?d.X>=0?1:3:d.Y>=0?2:4;
        }
        bool OnWatch(Company? force,int sector)=>Majority(force,c=>Sector(c.Position)==sector && c.Position.DistanceTo(n.Capital)>=24);
        bool Seasoned(Company company)=>Patrol(company).Any(c=>c.ServiceDays>=3 || sim.Rank(c)>SoldierRank.Recruit);
        bool SuppliedAt(Company? company,Point p,float distance)=>Majority(company,c=>c.Position.DistanceTo(p)<=distance);
        bool Materials(Resource material,int amount)=>sim.CanPayNearby(n.Id,new(){[material]=amount},n.Capital);
        void Spend(Resource material,int amount)=>sim.SpendNear(n.Id,material,amount,n.Capital);

        public void Present()
        {
            switch(s.Number)
            {
                case 166:Archers();break;
                case 167:Frontier();break;
                case 168:Fortress();break;
                case 169:Vows();break;
                case 170:Mercenaries();break;
                case 171:Militia();break;
                case 172:Guard();break;
                case 173:Siege();break;
                case 174:CommandVote();break;
                case 175:Patrols();break;
                case 176:Academy();break;
                case 177:Expedition();break;
                case 178:Veterans();break;
            }
        }

        public void Review()
        {
            var force=Force();
            switch(s.Number)
            {
                case 166 when R("school")>0:
                    if(R("marksman")>0 && Member(R("marksman")) is not {Unit:UnitKind.Archer})
                    {Set("marksman",0);Set("practice",0);Move("strain",3);Report("Vacant range","The competitor left archery service.",-2);}
                    if(Day-R("lastTrial")>=5)Move("strain",1);
                    break;
                case 167 when R("sector")>0:
                    Move("watch",-1,10);
                    if(OnWatch(force,R("sector")) && force!=null && Seasoned(force))
                    {
                        Move("days",1,20);Add("served");
                        Move("strain",R("days")>4?2:-1);
                    }
                    else {Set("days",0);if(R("watch")==0)Move("strain",2);}
                    break;
                case 168 when R("district")>0:
                {
                    int ready=Zone(Town());
                    Set("readiness",ready);
                    if(ready>=4){Add("ready");Move("strain",-2);}
                    else if(R("engineers")==0)Move("strain",ready<2?2:1);
                    Move("engineers",-1,10);
                    break;
                }
                case 169:
                {
                    Move("chapter",-1,10);
                    if(R("vow")==0)break;
                    bool met=R("vow") switch
                    {
                        1=>SuppliedAt(force,n.Capital,22),
                        2=>Majority(force,c=>c.Hunger<10 && c.EquipmentWear<40 && (!sim.HasLocalInventories || sim.FieldDays(c)>=2)),
                        _=>Majority(force,c=>c.Position.DistanceTo(n.Capital)>=30)
                    };
                    if(met)Move("progress",1,4);else Move("strain",2);
                    if(R("progress")>=3)
                    {
                        foreach(var person in Patrol(force).Where(Ready).Take(12))sim.AddExperience(person,1);
                        if(R("chapterForce")!=force!.Id){Set("chapterForce",force.Id);Set("duties",0);}
                        Set("duties",R("duties")|1<<(R("vow")-1));
                        Add("honours");Move("strain",-3);Set("vow",0);Set("progress",0);
                        Report("Company vow",$"{force!.Name} kept its oath for three days.",3);
                    }
                    else if(force==null || Day>=R("deadline"))
                    {Set("vow",0);Set("progress",0);Move("strain",4);Report("Broken company vow","The obligation lapsed before three days of service.",-3);}
                    break;
                }
                case 170 when R("term")>0:
                {
                    var client=Person("client");
                    bool retained=client!=null && Patron(client);
                    if(retained && SuppliedAt(force,client!.Position,15+era))Move("served",1,6);
                    Move("term",-1,10);
                    if(retained && R("served")<R("target") && R("term")>0 && force!=null)break;
                    bool earned=retained && R("served")>=R("target");
                    int payment=earned?Math.Clamp((int)client!.Wealth-1,0,R("price")):0;
                    if(payment>0){client!.Wealth-=payment;n.Store(Resource.Gold,payment,float.PositiveInfinity);Add("fees",payment);}
                    bool full=earned && payment==R("price");
                    if(full)
                    {
                        Add("contracts");
                        if(R("premium")>0 && force!=null && Member(force.Commander) is {} captain && Ready(captain) &&
                            captain.Position.DistanceTo(client!.Position)<=15+era)
                        {
                            n.Spend(Resource.Gold,1);captain.Wealth++;Add("shares");
                            Record(captain,"Contract bonus","Received one gold from the completed senior commission.");
                        }
                    }
                    Move("strain",full?-2:6);
                    Report("Guard contract",earned?$"Patron paid {payment} of {R("price")} gold for guard duty.":"The detail failed to meet its attendance requirement.",full?2:-3);
                    Set("term",0);Set("client",0);Set("corps",0);Set("premium",0);
                    break;
                }
                case 171:ReviewMilitia();break;
                case 172 when R("detail")>0:
                {
                    var ward=Person("ward");
                    bool protectedNow=ward!=null && ward.Embarked==0 && (ward.Id==n.Leader?.Citizen || ward.Id==n.Ministry.Deputy)
                        && Majority(force,c=>c.Id!=ward.Id && c.Position.DistanceTo(ward.Position)<=(R("screen")==1?8:18));
                    if(protectedNow)
                    {
                        Add("coverage");Move("elite",R("screen")==1?2:1,5);Move("strain",-1);
                        if(R("elite")==5 && force!=null && Member(force.Commander) is {} chief && chief.Id!=ward!.Id &&
                            chief.Position.DistanceTo(ward.Position)<=18 && Ready(chief))sim.AddExperience(chief,1);
                    }
                    else{Move("strain",2);Move("elite",-2,5);}
                    Move("detail",-1);
                    if(R("detail")==0){Set("elite",0);Set("ward",0);Set("corps",0);}
                    break;
                }
                default:ReviewField();break;
            }
        }
    }
}
