namespace Sovereign.Core;

public sealed partial class Simulation
{
    // The fixture controls supplies, census candidates and the day boundary.
    // Both branches execute the ordinary decision board and institution review.
    private sealed class ScholarshipTrial(Balance rules)
    {
        public RuralTrial Start(int id,int age=0)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:id==245,Seasons:id==251,
                Food:id==258?new FoodSettings():null,Ages:age==0?null:new AgesSettings(Start:age)));
            var g=new RuralTrial(sim);
            g.N.SetTreasury(500);g.N.MealCoverage=1;
            g.N.Stock[(int)Resource.Wood]=20;g.N.Stock[(int)Resource.Stone]=20;
            foreach(var c in sim.Trials(g.N)){c.Happiness=80;c.Health=100;c.Hunger=0;c.Wealth=16;}
            g.Validate();return g;
        }
        public static void Play(RuralTrial g,params string[] ids)
        {
            foreach(var id in ids)
            {
                if(id.EndsWith('*'))g.First(id[..^1]);else g.Act(id);
                g.Next();
            }
        }
        public static void Delegate(RuralTrial g,string id)
        {
            g.S.DelegateActions=true;
            var board=g.Sim.SeatOptions(0);
            var wanted=board.Choices.Single(a=>a.Id==id);
            g.Sim.RunDelegation(g.N,board);
            g.Need(g.S.Log.Any(x=>x.Day==g.Sim.Day && x.Subject==wanted.Name),"Delegation ignored "+id);
            g.Validate();
        }
        public void Replay(RuralTrial g,string id,Action<RuralTrial> check,Action<RuralTrial>? before=null,
            Action<RuralTrial>? fail=null,bool automatic=false)
        {
            string prefix=g.S.Number<=240?"case":"proof";
            string due=prefix+"Days",counter=prefix+"Wins";
            var pick=g.Sim.SeatOptions(0).Choices.Single(x=>x.Id==id);
            double cash=g.N.Treasury;
            if(automatic)Delegate(g,id);else g.Act(id);
            int days=g.R(due);
            g.Need(days>0 && g.N.Treasury==cash-pick.Gold && g.Sim.DecideSeat(0,id)!=null && g.N.Treasury==cash-pick.Gold,
                "Invalid quote, term or double debit "+id);
            g.S.Set(due,16);bool rejected=false;
            try{g.Validate();}catch(InvalidDataException){rejected=true;}
            g.Need(rejected,"Invalid term accepted "+id);g.S.Set(due,days);g.Validate();
            var file=g.Sim.Save();
            var copy=new RuralTrial(Load(rules,file));
            if(fail!=null)
            {
                var branch=new RuralTrial(Load(rules,file));fail(branch);
                branch.Need(branch.R(counter)==0 && branch.R(due)==0,"Interrupted work received credit "+id);
            }
            foreach(var trial in new[]{g,copy})
            {
                before?.Invoke(trial);trial.Next(days);
                trial.Need(trial.R(counter)==1 && trial.R(due)==0,"No settlement "+id+" · "+trial.S.Log.Last().Text);
                check(trial);
            }
            g.Need(g.S.Accounts.SequenceEqual(copy.S.Accounts) && g.S.Log.SequenceEqual(copy.S.Log) &&
                g.S.Trust==copy.S.Trust && g.S.Legitimacy==copy.S.Legitimacy && g.S.Relations.SequenceEqual(copy.S.Relations) &&
                g.N.Treasury==copy.N.Treasury && g.N.Stock.SequenceEqual(copy.N.Stock) &&
                g.Sim.State.Citizens.Values.Select(x=>(x.Id,x.Wealth,x.Happiness)).SequenceEqual(copy.Sim.State.Citizens.Values.Select(x=>(x.Id,x.Wealth,x.Happiness))),
                "Mid-review outcomes diverged on reload · "+id);
        }
    }

    internal static void CheckFinanceContracts(Balance rules)
    {
        var t=new ScholarshipTrial(rules);
        static void Play(RuralTrial g,params string[] ids)=>ScholarshipTrial.Play(g,ids);
        static Citizen Holder(RuralTrial g,string key)=>g.Sim.State.Citizens[g.R(key)];
        var bank=t.Start(226);Play(bank,"capital","save","appraise","lend");
        t.Replay(bank,"amortise",g=>{
            g.Need(g.R("early")==2 && g.R("pool")==6,"Early payments not credited.");
            g.N.Production[(int)Resource.Wood]=2;g.Next(g.R("due")-g.Sim.Day);
            g.Need(g.R("repaid")==1 && g.R("pool")==9 && Holder(g,"borrower").Wealth==15 && g.R("deposit")==2,"Double collection or deposit loss.");
        },fail:g=>{Holder(g,"borrower").Wealth=2;g.Next();g.Need(g.R("early")==0 && g.R("pool")==4,"Household floor lost.");});
        var auction=t.Start(227);int wood=(int)auction.N.Amount(Resource.Wood);
        t.Replay(auction,"sealed",g=>{
            g.Need(g.R("auctions")==1 && g.N.Amount(Resource.Wood)==wood-2 && Holder(g,"last").Wealth==16-g.R("price") &&
                g.N.Treasury==499+g.R("price"),"Auction accounting.");
        },fail:g=>{g.N.Stock[(int)Resource.Wood]=0;g.Next(2);g.Need(g.R("auctions")==0 && g.N.Treasury==499,"Nonexistent timber sold.");});
        foreach(int age in new[]{0,1,5,9,11,14})
        {
            var mint=t.Start(228,age);Play(mint,"print","print");int notes=mint.R("notes"),term=2+mint.Sim.MandateEra(mint.N);
            t.Replay(mint,"corridor",g=>g.Need(g.R("notes")==notes-2*term && g.N.Treasury==498,"Notes or gold, age "+age),
                g=>g.S.Census.Begin());
        }
        var fund=t.Start(229);Play(fund,"buy1","buy2");
        t.Replay(fund,"pair",g=>g.Need(g.S.Relations[(int)PoliticalInterest.Industry]==5,"Paired output not recognised."),
            g=>{g.Output(2);g.N.Production[(int)Resource.Wood]=2;},
            g=>{g.Output(0);g.Next();});
        var voters=t.Start(230);Play(voters,"district*","ballot","regional");
        t.Replay(voters,"hearing",g=>g.Need(g.Sim.State.Settlements[g.R("town")].Loyalty==64,"No loyalty from members."),
            g=>{var town=g.Sim.State.Settlements[g.R("town")];town.Loyalty=60;town.Residents++;g.Output(2);},
            g=>{g.Sim.State.Settlements[g.R("town")].OccupyingNation=1;g.Next();});
        var mutual=t.Start(231);Play(mutual,"insure");
        int home=mutual.R("home");mutual.Sim.State.Buildings[home].Health-=10;float prior=mutual.Sim.State.Buildings[home].Health;
        mutual.Next();Play(mutual,"survey");
        t.Replay(mutual,"shore",g=>g.Need(g.Sim.State.Buildings[home].Health>prior && g.R("claim")==5 && g.N.Amount(Resource.Wood)==18,"Repairs erased a claim or created supplies."),
            fail:g=>{g.Sim.State.Buildings[home].Health=0;g.Next();});
        var merchant=t.Start(232);ScholarshipTrial.Delegate(merchant,"directory");merchant.Next();
        t.Replay(merchant,"survey-route",g=>{
            g.Need(g.R("insured")==1 && g.R("voyages")==0 && g.N.Treasury==496 && g.N.Amount(Resource.Wood)==18,"Survey invented a voyage.");
            g.Act("bill1");g.Next(g.R("due")-g.Sim.Day);
            g.Need(g.R("voyages")==0 && g.N.Treasury==494,"The covered voyage paid more than salvage.");
        },fail:g=>{Holder(g,"caseParty").Hunger=40;g.Next();},automatic:true);
        var works=t.Start(233);var project=works.Build(BuildingKind.House);project.Progress=.3f;
        Play(works,"scheme2");
        t.Replay(works,"surety",g=>g.Need(g.R("works")==1 && g.S.Relations[(int)PoliticalInterest.Industry]==6,"Milestone was not tied to repayment."),
            g=>g.Sim.State.Buildings[project.Id].Progress=1,g=>{g.Sim.State.Buildings[project.Id].Health=0;g.Next();});
        var exchange=t.Start(234);Play(exchange,"bid");
        t.Replay(exchange,"limit",g=>g.Need(g.R("shares")==0 && g.R("trades")==1 && g.N.Treasury>=500,"Limit trade failed."),
            g=>{g.Output(2);g.N.Production[(int)Resource.Wood]=2;g.S.Trust=64;},
            g=>{Holder(g,"caseParty").Wealth=0;g.Next(3);g.Need(g.R("shares")==1,"Unsold share disappeared.");});
        var treasury=t.Start(235);Play(treasury,"issue","sink");
        t.Replay(treasury,"call",g=>g.Need(g.R("debt")==0 && g.R("redeemed")==1 && g.R("pool")==0 &&
            Holder(g,"bondholder").Wealth==17 && g.N.Treasury==498,"Bond call paid twice."));
        var circle=t.Start(236);Play(circle,"collect");
        t.Replay(circle,"priority",g=>g.Need(g.R("members")==0 && g.R("grants")==1 && Holder(g,"last").Wealth==17 && g.R("pool")==0,"Unfunded grant."),
            fail:g=>{g.Next();g.Act("refund");g.Next();g.Need(g.R("members")==0 && g.R("pool")==0,"Grant survived refund.");});
        var venture=t.Start(237);Play(venture,"seed3");
        t.Replay(venture,"partner",g=>g.Need(g.R("proof")>=4 && g.R("rights")==0 && g.N.Amount(Resource.Wood)==17,"Unlicensed validation or bad inputs."),
            g=>g.N.Production[(int)Resource.Wood]=2,g=>{Holder(g,"caseParty").Hunger=50;g.Next();});
        var estate=t.Start(238);estate.Output(3);estate.Act("asset1");estate.Next(estate.R("due")-estate.Sim.Day);
        t.Replay(estate,"deed",g=>g.Need(g.R("estate1")==0 && g.S.Relations[(int)PoliticalInterest.Regional]==6,"Deeded estate still earning private benefits."),
            fail:g=>{g.N.MealCoverage=0;g.Next();});
        var pension=t.Start(239);Play(pension,"enrol");int held=pension.R("pool");
        t.Replay(pension,"match",g=>g.Need(g.R("pool")==held+4 && g.N.Treasury==498,"Pension match not backed by contributions."),
            g=>Holder(g,"worker").Worked=1,g=>{Holder(g,"worker").Worked=1;g.N.SetTreasury(g.S.Reserve);g.Next(2);g.Need(g.N.Treasury==g.S.Reserve,"Match breached reserve.");});
        var forward=t.Start(240);Play(forward,"future1");
        t.Replay(forward,"wagon",g=>g.Need(g.R("delivered")==1 && g.R("pool")==0 && g.N.Amount(Resource.Wood)==12,"Cart failed to settle physical margin."),
            fail:g=>{g.N.Stock[(int)Resource.Wood]=0;g.Next();g.Need(g.R("pool")==3 && g.R("due")>0,"Cart released margin without freight.");});
        Console.WriteLine("Financial agreements · 15 controlled settlements and in-flight replays, including quiet trade starts and age bands.");
    }
}
