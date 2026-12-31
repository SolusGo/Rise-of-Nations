using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckCollectiveDepth(Balance rules)
    {
        static Citizen[] Citizens(RuralTrial g)=>g.Sim.Trials(g.N).ToArray();
        static Citizen Person(RuralTrial g,string label)=>g.Sim.State.Citizens[g.R(label)];
        static double Wealth(RuralTrial g)=>Citizens(g).Sum(c=>(double)c.Wealth);
        static void Net(RuralTrial g,R item,int amount)
        {
            g.N.Production[(int)item]=amount;g.N.Consumption[(int)item]=0;
        }
        static Building Staff(RuralTrial g,B kind)
        {
            var building=g.Build(kind,11);
            var worker=Citizens(g).First(c=>c.Id!=g.N.Leader?.Citizen);
            worker.Workplace=building.Id;worker.Activity=Activity.Working;
            g.Sim.RefreshAssignments();g.Sim.RefreshPeople();
            return building;
        }
        RuralTrial Start(int number,int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,number,age:age));
            foreach(var c in Citizens(g)){c.Happiness=80;c.Health=100;c.Hunger=0;}
            return g;
        }
        List<string> failures=[];
        void Pair(int number,string opening,Action<RuralTrial> test)
        {
            try{Replay(number,opening,test);}
            catch(Exception e){failures.Add($"#{number:000} · {e.Message}");}
        }
        void Replay(int number,string opening,Action<RuralTrial> test)
        {
            var original=Start(number);
            original.First(opening);
            var loaded=new RuralTrial(Load(rules,original.Sim.Save()));
            test(original);test(loaded);
            original.Need(original.S.Accounts.SequenceEqual(loaded.S.Accounts)&&original.N.Treasury==loaded.N.Treasury&&
                original.N.Stock.SequenceEqual(loaded.N.Stock)&&original.S.Log.SequenceEqual(loaded.S.Log)&&
                Citizens(original).Select(c=>(c.Id,c.Health,c.Wealth,c.Happiness,c.Home)).SequenceEqual(
                Citizens(loaded).Select(c=>(c.Id,c.Health,c.Wealth,c.Happiness,c.Home))),"Collective replay diverged.");
        }
        Pair(81,"sign-",g=>{
            g.S.Reserve=500;g.Next();
            g.Need(g.R("pressure")==1,"Missed payroll left no arrears.");
            g.S.Reserve=0;double old=Wealth(g),gold=g.N.Treasury;
            g.First("backpay-");
            g.Need(g.R("paid")==1&&Math.Abs(Wealth(g)-old-1)<.00001&&g.N.Treasury==gold-1&&g.R("pressure")==0,"Arrears were not settled exactly once.");
        });
        Pair(82,"vote",g=>{
            Net(g,R.Gold,4);g.Next();double old=Wealth(g),gold=g.N.Treasury;
            var balances=Citizens(g).ToDictionary(c=>c.Id,c=>c.Wealth);
            g.Act("splitVote");
            var paid=Citizens(g).Where(c=>c.Wealth!=balances[c.Id]).ToArray();
            Console.WriteLine($"Split budget · personal change {Wealth(g)-old:R}, debit {gold-g.N.Treasury:R}, paid {paid.Length}, capital {g.R("capital")}, surplus {g.R("surplus")}.");
            g.Need(paid.Length==2 && HouseholdAccount(paid[0])!=HouseholdAccount(paid[1]) &&
                paid.All(c=>c.Wealth==balances[c.Id]+1f),"The distribution must credit two separate households one gold each.");
            g.Need(g.R("capital")==1&&g.R("surplus")==0&&Math.Abs(Wealth(g)-old-2)<.00001&&g.N.Treasury==gold-4,"Split budget misallocated revenue.");
        });
        Pair(83,"plan",g=>{
            Net(g,R.Food,0);g.Next(CampaignDate.DaysPerYear);
            int quota=g.R("quota");g.Act("catchUp");
            g.Need(g.R("mobilised")==4&&g.R("annual")==2&&g.R("quota")==quota,"First-year audit changed the target.");
            g.Next(4);g.Need(g.R("mobilised")==0&&g.Sim.DecideSeat(0,"catchUp")!=null,"Emergency drive renewed.");
        });
        Pair(84,"charter",g=>{
            g.Next();g.Act("enterpriseLease");var c=Person(g,"tenant");double old=c.Wealth;
            Net(g,R.Gold,0);g.Next();g.Need(c.Wealth==old,"Paid a lease from losses.");
            Net(g,R.Gold,3);g.Next(2);
            g.Need(g.R("tenant")==0&&g.R("leasePaid")==2&&c.Wealth==(float)old+1f+1f,"Lease did not mature.");
        });
        Pair(85,"pact",g=>{
            Net(g,R.Wood,0);Net(g,R.Iron,2);g.Next();float wood=g.N.Amount(R.Wood);
            g.Act("warehouseCall");
            g.Need(g.N.Amount(R.Wood)==wood-2&&g.R("pressure")==0&&g.R("links")==0,"Depot created production credit.");
        });
        Pair(86,"convene",g=>{
            g.Next();g.Act("grain");Net(g,R.Food,5);g.Next();
            var region=g.Sim.State.Settlements[g.R("lastCouncil")];region.ResidentsEmployed=1;region.Loyalty=60;
            Person(g,"delegate").Position=region.Center;
            g.Act("ratifyLocal");g.Need(region.Loyalty==65&&g.R("ratified")==1,"Host lost its ratification.");
        });
        Pair(87,"allot",g=>{
            g.N.LastHarvest=4;g.Next();float stock=g.N.Amount(R.Food);
            g.Act("allotmentMeal");g.N.LastHarvest=0;g.Next();
            g.Need(g.R("sharedMeals")==1&&g.N.Amount(R.Food)==stock-rules.Meal&&g.Sim.DecideSeat(0,"allotmentMeal")!=null,"Harvest share duplicated.");
        });
        Pair(88,"tender",g=>{
            Net(g,R.Gold,4);g.Next();g.Act("challenge");Net(g,R.Gold,0);Net(g,R.Tools,2);g.Next();
            g.Need(g.R("comebacks")==1&&g.R("challenge")==0&&g.R("profit")==2,"Tender comeback miscounted.");
        });
        Pair(89,"endorse-welfare",g=>{
            var person=Person(g,"endorser");g.N.Ministry.Approval=90;g.Next();g.Act("campaign");g.Next();
            float before=person.Happiness;g.Act("welfare");
            g.Need(g.R("kept")==1&&person.Happiness>before&&g.R("pledge")==0,"Named pledge not honoured.");
        });
        Pair(90,"store",g=>{
            g.Next();g.Act("cosign");int next=g.R("alternate");g.Next();g.Act("serve");
            g.Need(next>0&&g.R("family")==next&&g.R("alternate")==0&&g.R("served")==1,"Pantry skipped second signer.");
        });
        Pair(91,"network",g=>{
            var site=Staff(g,B.Toolworks);site.Factory??=new();g.Next();g.Act("join");
            site.Factory.Batches+=9;g.N.Stock[(int)R.Tools]=2;g.Next();
            g.Need(g.R("pressure")==3,"Missing maintenance backlog.");g.First("refit-");
            g.Need(g.R("pressure")==0&&g.R("batches")==9&&g.N.Amount(R.Tools)==1,"Unpaid maintenance was credited.");
        });
        Pair(92,"apply",g=>{
            g.Next();g.Act("apply");g.Next();float wood=g.N.Amount(R.Wood);
            Person(g,"applicant1").Position=Person(g,"applicant0").Position;
            g.Act("groupIssue");
            g.Need(g.R("waiting")==0&&g.R("issued")==2&&g.N.Amount(R.Wood)==wood-4,"Joint queue did not issue two grants.");
        });
        Pair(93,"register",g=>{
            var builders=Citizens(g);var hall=g.Sim.State.Buildings.Values.First(b=>b.Nation==0&&b.Kind==B.TownHall);
            foreach(var c in builders.Take(2))
                g.Sim.State.History.Add(new(g.Sim.Tick,g.Sim.Day,HistoricalEventKind.StructureCompleted,0,hall.Id,"Hall",hall.Position,"Construction",c.Id));
            g.Next();g.Act("book-"+builders[1].Id);g.Next();builders[1].Health=65;g.Act("redeem");
            g.Need(g.R("credits")==1&&g.R("holder")==builders[0].Id&&builders[1].Health==75,"A builder lost another worker’s credit.");
        });
        Pair(94,"commission",g=>{
            var plant=Staff(g,B.Farm);plant.Settlement=g.R("region");g.Next();double old=Wealth(g);int days=g.R("days");
            g.Act("shift");g.Need(g.R("days")==days+1&&Math.Abs(Wealth(g)-old-3)<.00001&&g.R("fulfilled")==0,"Extra shift skipped production.");
        });
        Pair(95,"wood",g=>{
            g.Next();foreach(var c in Citizens(g)){c.Workplace=0;c.Home=0;c.Wealth=0;}
            g.Act("amend");g.Next();foreach(var c in Citizens(g))c.Wealth=12;
            g.Act("ballot");Net(g,R.Wood,3);g.Next();
            g.Need(g.R("quota")==3&&g.R("met")==1,"Amended production quota did not close.");
        });
        Pair(96,"negotiate",g=>{
            Staff(g,B.Warehouse);g.Next();g.Act("link");g.Next();g.Act("inspectRoute");
            Person(g,"witness").Position=g.Sim.State.Buildings[g.R("destination")].Position;g.Next();
            g.Need(g.R("inspected")==1&&g.R("checks")==1&&g.R("witness")==0,"Receiving enterprise did not recognise the inspector.");
        });
        Pair(97,"guarantee",g=>{
            var home=g.Build(B.House);g.Next();
            foreach(var c in Citizens(g)){c.Home=0;c.WorkOrder=WorkerOrder.Automatic;c.Path.Clear();}
            g.Sim.RefreshAssignments();g.Sim.RefreshPeople();g.Act("offerHome");
            g.Need(g.R("placements")==1&&Citizens(g).Count(c=>c.Home==home.Id)==1,"House assignment failed.");
        });
        Pair(98,"clinic",g=>{
            var c=Citizens(g)[0];c.Health=60;g.Next();g.Act("ward");g.Next();
            g.Need(c.Health==65,"Home care missing.");Person(g,"helper").Hunger=40;g.Next();
            g.Need(c.Health==65&&g.R("visits")==0&&g.R("aftercare")==0,"Unavailable volunteer continued visiting.");
        });
        Pair(99,"automate",g=>{
            g.N.Stock[(int)R.Tools]=4;g.Next();g.Act("access");g.Next();
            g.Need(g.Sim.DecideSeat(0,"toolKit")!=null,"Workshop minimum spent.");
            g.N.Stock[(int)R.Tools]=5;g.Act("toolKit");g.Need(g.N.Amount(R.Tools)==4&&g.R("kits")==1,"Missing tool consumption.");
        });
        Pair(100,"coordinate",g=>{
            foreach(var c in Citizens(g))c.Wealth=0;
            Citizens(g)[0].Wealth=9;g.Next();g.Act("pledgeAid");var donor=Person(g,"donor");g.Next();
            donor.Happiness=10;g.Next();
            g.Need(donor.Wealth==8&&g.R("gifts")==1&&g.R("instalments")==0&&Wealth(g)==9,"Consent or savings lost.");
        });
        foreach(int age in new[]{1,5,8,11,16})
        for(int id=81;id<=100;id++)
        {
            var g=Start(id,age);g.S.DelegateActions=true;
            for(int review=0;review<2;review++)
            {
                g.Sim.State.Tick+=(long)(rules.SecondsPerDay*rules.TickRate);g.Sim.ReviewSeat(g.N);g.Validate();
            }
            g.Need(g.S.Acted==g.Sim.Day,"No delegated opening in Age "+age);
        }
        if(failures.Count>0)throw new InvalidOperationException(string.Join(Environment.NewLine,failures));
        Console.WriteLine("Collectives 081–100 · 20 paired campaign continuations, 100 delegated openings in five Age bands.");
    }
}
