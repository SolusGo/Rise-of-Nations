namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CheckEstatePetitions(Balance rules)
    {
        static Citizen Person(RuralTrial g,string key="lord")=>g.Sim.State.Citizens[g.R(key)];
        static Settlement Capital(RuralTrial g)=>g.Sim.VotingTowns(g.N).First(t=>t.Capital);
        RuralTrial Start(int number,int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,number,age:age));
            g.N.Stock[(int)Resource.Food]=200;g.N.Stock[(int)Resource.Wood]=70;g.N.Stock[(int)Resource.Stone]=70;
            foreach(var p in g.Sim.Trials(g.N)){p.Happiness=85;p.Wealth=10;p.Hunger=0;}
            return g;
        }
        void Pair(int number,string first,Action<RuralTrial> run)
        {
            var g=Start(number);g.First(first);
            var copy=new RuralTrial(Load(rules,g.Sim.Save()));
            run(g);run(copy);
            g.Validate();copy.Validate();
            g.Need(g.S.Accounts.SequenceEqual(copy.S.Accounts) && g.S.Log.SequenceEqual(copy.S.Log) &&
                g.N.Stock.SequenceEqual(copy.N.Stock) && g.N.Treasury==copy.N.Treasury &&
                g.Sim.State.Citizens.Values.Select(c=>(c.Id,c.Wealth,c.Happiness,c.Experience)).SequenceEqual(
                copy.Sim.State.Citizens.Values.Select(c=>(c.Id,c.Wealth,c.Happiness,c.Experience))),"Feudal follow-up diverged.");
            Load(rules,g.Sim.Save());
        }
        Pair(122,"house1",g=>{
            g.N.Production[(int)Resource.Stone]=1;g.Next();
            float stone=g.N.Amount(Resource.Stone);g.Act("stonebank");g.Next();
            g.Need(g.N.Amount(Resource.Stone)==stone-3&&g.R("stores")==4&&g.Sim.DecideSeat(0,"stonebank")!=null,"Invalid winter reserve.");
        });
        Pair(123,"indenture",g=>{
            g.Next();g.Act("service1");
            int lastDay=g.Sim.NationalBulletins(false).Single(b=>b.Title=="Indenture expiry").Deadline;
            g.Next(3);g.Act("substitute");
            g.Need(g.Sim.NationalBulletins(false).Single(b=>b.Title=="Indenture expiry").Deadline==lastDay+2,
                "Commutation did not extend the service reminder.");
            g.Need(g.R("days")==5 && g.R("contract")==2,"Commuted term.");
            g.Output(3);g.Next(5);g.Need(g.R("fulfilled")==1,"Civil commutation failed.");
        });
        Pair(124,"survey",g=>{
            g.Next();g.Act("commission");g.Next();g.Act("march1");Capital(g).Residents++;g.Next();
            g.Act("hearing");g.Need(g.R("hearings")==1 && g.R("powers")==0,"Settlement hearing ignored.");
        });
        Pair(125,"squire",g=>{
            var holder=Person(g);holder.Unit=UnitKind.Infantry;holder.Field=new(){Weapon=FieldWeapon.ShortSpear};
            var page=g.Sim.Trials(g.N).First(c=>c.Id!=holder.Id&&c.Id!=g.N.Leader!.Citizen);
            page.Unit=UnitKind.Infantry;page.Field=new(){Weapon=FieldWeapon.ShortSpear};
            g.Next(2);g.Act("page");holder.Health=0;g.Next();
            g.Need(g.R("handovers")==1 && g.R("lord")==page.Id,"Equipped successor lost the fief.");
        });
        Pair(126,"fair",g=>{
            g.Output(4);g.Next();g.Act("shares3");g.Next(2);float food=g.N.Amount(Resource.Food);
            g.Act("glean");g.Next();
            g.Need(g.R("load")==1 && g.N.Amount(Resource.Food)==food-rules.Meal && g.Sim.DecideSeat(0,"glean")!=null,"Duplicate harvest share.");
        });
        Pair(127,"corridor",g=>{
            var sponsor=Person(g);var road=g.Build(BuildingKind.Road);road.Settlement=Capital(g).Id;g.Next();g.Act("reduce");
            g.Next();g.Need(g.R("works")==1 && sponsor.Wealth==10 && g.R("escrow")==0,"Revised corridor bond.");
        });
        var merchant=Start(127);merchant.Act("concession");var old=Person(merchant);merchant.N.Ministry.Approval=85;
        merchant.Need(old.Wealth<10 && merchant.Sim.AdoptCharter(0,Government.Parliamentary)==null &&
            old.Wealth==10 && merchant.R("escrow")==0,"Charter discarded a private bond.");
        Pair(128,"deed1",g=>{
            g.Next();g.Act("concord");g.Next(2);
            g.Need(g.R("benefices")==1 && g.R("commons")==0,"Joint income failed.");
        });
        Pair(129,"castle-",g=>{
            var gate=g.Build(BuildingKind.Gate);g.Next();g.Act("castle-"+gate.Id);g.Next();
            g.Act("relay");g.Next(2);g.Need(g.R("exchanges")==1 && g.R("range")==6,"Drill did not extend the chain.");
        });
        foreach(var (age,grace) in new[]{(1,4),(5,5),(9,6),(11,7),(14,8),(0,6)})
        {
            var peers=Start(130,age);
            peers.Act("moot");peers.Next(grace-1);
            peers.Need(peers.R("defiance")==0 && peers.Sim.NationalBulletins(false).Any(x=>x.Title=="Baronial moot"),
                "Missing final day at the baronial moot.");
            var other=new RuralTrial(Load(rules,peers.Sim.Save()));
            foreach(var court in new[]{peers,other})
            {
                court.Next();
                court.Need(court.R("defiance")==1 && !court.Sim.NationalBulletins(false).Any(x=>x.Title=="Baronial moot"),
                    "Moot expiry changed after reload.");
                court.N.Tax=.1f;court.Act("compact1");court.Next();
                court.Need(court.R("defiance")==0 && court.R("honoured")==1,"Agreed tax terms did not restore trust.");
            }
        }
        Pair(130,"moot",g=>{
            g.N.Tax=.1f;g.Next();g.Act("seal1");g.Next();g.Act("compact1");g.Next(3);
            g.Act("surrender");g.Need(g.R("privilege")==0 && g.R("charter")==1,"Charter buyback.");
        });
        Pair(131,"timber3",g=>{
            float wood=g.N.Amount(Resource.Wood);g.Next();g.Act("remit");g.Next(2);
            g.Need(g.N.Amount(Resource.Wood)==wood && g.R("deliveries")==0 && g.R("waived")==1,"Fictitious timber.");
            g.Next(3);g.Need(g.N.Amount(Resource.Wood)==wood-3 && g.R("deliveries")==1,"Remission lasted more than one collection.");
        });
        Pair(132,"mortgage",g=>{
            g.Output(0);g.Next();double gold=g.N.Treasury;float balance=Person(g).Wealth;
            g.Act("prepay");g.Need(Person(g).Wealth==balance-2 && g.N.Treasury==gold+2 && g.R("loan")==1,"Principal failed to clear.");
        });
        Pair(133,"nominate-",g=>{
            var town=Capital(g);town.Residents=5;
            var house=g.Build(BuildingKind.House);house.Settlement=town.Id;Person(g).Home=house.Id;g.Next(2);
            g.Act("patent");town.Residents++;g.Next();g.Act("freehold");g.Next();
            g.Need(g.R("freeholds")==1 && g.Sim.DecideSeat(0,"freehold")!=null,"Duplicate homestead.");
        });
        Pair(134,"convoy",g=>{
            var house=g.Build(BuildingKind.House,4,6);house.Settlement=g.Sim.AddSettlement(0,house.Position,house.Id,"North").Id;
            g.Sim.TrialRanks(0,2,g.N.Capital+new Point(0,8),UnitKind.Infantry,2);g.Next();g.Act("front1");g.Next(2);
            float stone=g.N.Amount(Resource.Stone);g.Act("depot");
            g.Need(g.R("depots")==1 && g.N.Amount(Resource.Stone)==stone-1,"Missing local convoy cost.");
        });
        Pair(135,"diet",g=>{
            g.N.MealCoverage=.5f;g.Next();g.Act("elect1");g.Next(3);g.Act("mandate");g.Next(2);
            g.Need(g.R("term")==1 && g.Sim.DecideSeat(0,"mandate")!=null,"Unbounded emergency extension.");
        });
        foreach(int age in new[]{0,1,5,9,11,14})
        for(int id=121;id<=135;id++)
        {
            var g=Start(id,age);
            g.Sim.SetDecisionControl(0,DecisionControl.Delegated);
            for(int i=0;i<2;i++){g.Sim.State.Tick+=(long)(rules.SecondsPerDay*rules.TickRate);g.Sim.ReviewSeat(g.N);}
            g.Need(g.S.Acted==g.Sim.Day || g.Sim.DecisionAdvice(0,g.Sim.SeatOptions(0)).Action==null,"Missed a recommended opening.");
            g.Validate();
        }
        Console.WriteLine("Estate petitions 122–135, new grants, escrow, repayment, convoy, 90 delegated reviews and paired reloads.");
    }
}
