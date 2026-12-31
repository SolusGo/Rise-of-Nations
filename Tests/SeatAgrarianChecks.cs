namespace Sovereign.Core;

internal static class SeatAgrarianChecks
{
    public static void Run(Balance rules)=>Simulation.CheckAgrarian(rules);
}

public sealed partial class Simulation
{
    private static Simulation RuralStart(Balance rules,int id,bool food=false,bool local=false,int age=0)
    {
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==id).Key,Traits=[]};
        var game=New(rules,42,profiles,new WorldSettings(LocalStores:local,Food:food?new FoodSettings():null,Ages:age==0?null:new AgesSettings(Start:age)));
        game.State.Nations[0].SetTreasury(500);
        return game;
    }

    private sealed class RuralTrial(Simulation game)
    {
        public Simulation Sim=>game;
        public Nation N=>game.State.Nations[0];
        public SeatState S=>N.Seat;
        public int R(string key)=>S.Read(key);
        public void Output(float amount)=>N.Production[(int)Resource.Food]=amount;
        public void Need(bool valid,string why)
        {if(!valid)throw new InvalidOperationException($"{S.Number} · day {game.Day} · {why}");}
        public void Act(string action)
        {
            string? issue=game.DecideSeat(0,action);
            Need(issue==null,action+" "+issue);
            Validate();
        }
        public void First(string prefix)
        {
            var found=game.SeatOptions(0).Choices.FirstOrDefault(x=>x.Id.StartsWith(prefix)&&x.Problem==null);
            Need(found!=null,"Missing "+prefix);Act(found!.Id);
        }
        public void Validate()=>S.Validate(game.Day,S.Number);
        public Building Build(BuildingKind kind,int dx=12,int dy=0)
        {
            var site=game.AddBuilding(0,kind,N.Capital+new Point(dx,dy),1);
            if(game.HasFood)game.RefreshHoldings();
            return site;
        }
        public void Warning(bool on=true)=>Need((game.SeatOptions(0).Crisis!=null)==on,"Unexpected pressure "+R(S.Number is >=331 and <=340?"delay":"stress"));
        public void Next(int count=1)
        {
            for(int i=0;i<count;i++)
            {
                game.State.Tick+=(long)(game.Rules.TickRate*game.Rules.SecondsPerDay);
                game.InstitutionDay(N);Validate();
            }
        }
        public void Deadline()=>Next(R(S.Number is >=331 and <=340?"until":"due")-game.Day);
    }

    private static void RuralReplay(Balance rules,int id,string opening,Action<RuralTrial> test)
    {
        var a=new RuralTrial(RuralStart(rules,id));a.First(opening);
        var z=new RuralTrial(Load(rules,a.Sim.Save()));
        test(a);test(z);
        a.Need(a.N.Stock.SequenceEqual(z.N.Stock)&&a.N.Treasury==z.N.Treasury&&a.S.Accounts.SequenceEqual(z.S.Accounts)&&
            a.S.Log.SequenceEqual(z.S.Log)&&a.Sim.State.Citizens.Values.Select(c=>c.Happiness).SequenceEqual(z.Sim.State.Citizens.Values.Select(c=>c.Happiness)),
            "Save replay diverged.");
    }

    internal static void CheckAgrarian(Balance rules)
    {
        RuralReplay(rules,291,"region",g=>{
            g.Next();g.Act("accord");g.Deadline();g.Warning();g.Act("mediate");g.Warning(false);
            g.Next();g.Output(3);g.Act("accord");g.Deadline();g.Need(g.R("harvests")==1,"No labour exchange.");
        });
        RuralReplay(rules,292,"plant",g=>{
            g.N.MealCoverage=.5f;g.Next(3);g.Warning();g.N.MealCoverage=1;
            g.Act("graft");g.Warning(false);g.Next();g.Act("pass");g.Next(15);
            g.Need(g.R("vintages")==0,"Premature fruit yield.");
            float old=g.N.Amount(Resource.Food);g.Next(20);
            g.Need(g.R("vintages")==1&&g.R("successions")==1&&g.N.Amount(Resource.Food)>old,"Orchard succession or fruit failed.");
        });
        RuralReplay(rules,293,"granary",g=>{
            g.Next();g.Act("rota");g.Deadline();g.Warning();g.Act("release");g.Warning(false);
            g.Next();g.Act("rota");g.Output(4);g.N.Store(Resource.Food,4,900);g.Deadline();
            g.Need(g.R("rounds")==1,"Granary missed a deposit.");
        });
        RuralReplay(rules,294,"permit",g=>{
            var a=g.Build(BuildingKind.Pasture);var z=g.Build(BuildingKind.Pasture,-12);
            g.Next();g.Act("pen"+a.Id);g.Next(7);g.Warning();g.Act("pen"+z.Id);g.Next();
            g.Warning(false);g.Need(g.R("moves")==1&&g.R("pen")==z.Id,"Seasonal pasture change failed.");
        });
        RuralReplay(rules,295,"floor5",g=>{
            g.Next();g.Act("embassy");g.Deadline();g.Warning();g.Act("suspend");g.Warning(false);g.Next();g.Act("embassy");
            g.Sim.State.Treaties[5000]=new Treaty{Id=5000,Kind=TreatyKind.GrainSupply,Proposer=g.R("partner")-1,Receiver=0,
                LastDeliveryDay=g.Sim.Day+1,GrainDelivered=3};
            g.Next();g.Need(g.R("shipments")==1,"Grain treaty did not clear.");
        });
        RuralReplay(rules,296,"sluice",g=>{
            var farm=g.Build(BuildingKind.Farm);
            g.Next();g.Act("flood"+farm.Id);g.Deadline();g.Warning();g.Act("pump");g.Warning(false);
            g.Next();g.Output(3);g.Act("flood"+farm.Id);g.Deadline();g.Need(g.R("cycles")==1,"Irrigated cycle failed.");
        });
        RuralReplay(rules,297,"region",g=>{
            g.Next();g.Act("press");g.Deadline();g.Warning();g.Act("compost");g.Warning(false);
            g.Next();g.Output(4);g.Act("press");g.Next(5);g.Act("tasting");
            g.Need(g.R("labels")==1,"Quality not recognised.");
        });
        RuralReplay(rules,298,"charter",g=>{
            g.Build(BuildingKind.Farm);g.Next();g.Act("lease1");g.Deadline();g.Warning();g.Act("charter");g.Warning(false);
            g.Next();g.Output(3);g.Act("lease1");g.Deadline();g.Need(g.R("leases")==1,"Workers rejected a fair compact.");
        });
        RuralReplay(rules,299,"hives",g=>{
            g.Next(3);g.Warning();g.Act("feed");g.Warning(false);g.Build(BuildingKind.Farm);g.Next(3);
            float old=g.N.Amount(Resource.Food);g.Act("extract");g.Next();
            g.Need(g.R("honey")==1&&g.N.Amount(Resource.Food)>old&&g.Sim.DecideSeat(0,"extract")!=null,"Repeated extraction.");
        });
        RuralReplay(rules,300,"calendar",g=>{
            var farm=g.Build(BuildingKind.Farm);g.Next();g.Act("shift"+farm.Id);g.Deadline();g.Warning();
            g.Act("service");g.Warning(false);g.Next();g.Output(2);g.Act("shift"+farm.Id);g.Deadline();
            g.Need(g.R("shifts")==1&&g.R("wear")==2,"Shared shift not completed.");
        });
        var f=new RuralTrial(RuralStart(rules,299,true,true));f.First("hives");f.Build(BuildingKind.Farm);f.Next(4);
        f.Act("extract");f.Need(f.Sim.FoodStock(0,f.R("hive"),FoodKind.Honey)==4,"Honey missing from the local pantry.");
        var p=new RuralTrial(RuralStart(rules,295,true,true));p.Act("floor10");
        p.Need(p.Sim.FoodPlan(0).Trade==FoodTrade.Protect&&p.Sim.FoodPlan(0).ReserveDays==10,"Export reserve disconnected.");
        AgrarianFollowup(rules);
        Console.WriteLine("Agrarian 291–300 · calendars, production, consent, local honey, grain protection, crises and save branches.");
    }
}
