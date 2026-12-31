namespace Sovereign.Core;

internal static class SeatFinanceChecks
{
    public static void Run(Balance rules)=>Simulation.CheckFinanceInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckFinanceInstitutions(Balance rules)
    {
        static void Require(bool valid,string message)
        {
            if(!valid)throw new InvalidOperationException(message);
        }
        Simulation Start(int number,int age=0,bool money=false,bool local=false)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==number).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(LocalStores:local,MonetaryEconomy:money,Ages:age==0?null:new AgesSettings(Start:age)));
            sim.State.Nations[0].SetTreasury(500);
            foreach(var c in sim.State.Citizens.Values.Where(c=>c.Nation==0))c.Wealth=15;
            return sim;
        }
        static void Dawn(Simulation g,int days=1)
        {
            var nation=g.State.Nations[0];
            for(int i=0;i<days;i++)
            {
                g.State.Tick+=(long)(g.Rules.TickRate*g.Rules.SecondsPerDay);
                g.FinanceDay(nation);g.CheckInstitution(nation,true);SeatFinanceRules.Validate(nation.Seat);
            }
        }
        string[] opening=["capital","lotWood","print","buy1","district","insure","bill1","scheme1","bid","issue","collect","seed1","asset1","enrol","future1"];
        for(int id=226;id<=240;id++)
        {
            var game=Start(id);
            var board=game.SeatOptions(0);
            string prefix=opening[id-226];
            var choice=board.Choices.FirstOrDefault(c=>c.Id.StartsWith(prefix)&&c.Problem==null);
            Require(choice!=null&&game.DecideSeat(0,choice.Id)==null,$"Could not open {id}, {prefix}.");
            var saved=Load(rules,game.Save());
            foreach(var sim in new[]{game,saved})
            {
                var state=sim.State;var n=state.Nations[0];var s=n.Seat;
                int R(string key)=>s.Read(key);
                Citizen CitizenAt(string key)=>state.Citizens[R(key)];
                void TickDays(int count=1)=>Dawn(sim,count);
                void Mature()=>TickDays(R("due")-sim.Day);
                void Act(string action)
                {
                    if(sim.DecideSeat(0,action) is {} error)throw new InvalidOperationException($"{id} · {action} on {sim.Day} · {error}");
                    SeatFinanceRules.Validate(s);
                }
                void Warning(bool expected=true)=>Require((sim.SeatOptions(0).Crisis!=null)==expected,$"Financial crisis {id} at day {sim.Day}, risk {R("risk")}.");
                void Ensure(bool valid,string detail)=>Require(valid,$"{id} · {detail}");
                switch(id)
                {
                    case 226:
                        TickDays();Act("save");var saver=CitizenAt("saver");
                        Ensure(saver.Wealth==13&&R("pool")==8,"Deposit not backed by actual gold.");
                        TickDays();Act("appraise");TickDays();Act("lend");
                        Ensure(R("pool")==4&&CitizenAt("borrower").Wealth==19,"Advance duplicated money.");
                        n.Production[(int)Resource.Wood]=1;Mature();Ensure(R("repaid")==1&&R("pool")==9,"Loan recovery diverged.");
                        Act("return");Ensure(saver.Wealth==15&&R("pool")==7,"Depositor shorted.");
                        TickDays();Act("save");TickDays();Act("appraise");TickDays();Act("lend");
                        n.Production[(int)Resource.Wood]=0;Mature();Warning();Act("appraise");Warning(false);break;
                    case 227:
                        Ensure(R("auctions")==1&&n.Amount(Resource.Wood)==rules.StartingStock[Resource.Wood]-2&&
                            CitizenAt("last").Wealth==15-R("price"),"Lot or payment missing.");
                        foreach(var buyer in state.Citizens.Values.Where(c=>c.Nation==0))buyer.Wealth=2;
                        TickDays();Act("lotStone");Warning();
                        Ensure(n.Amount(Resource.Stone)==rules.StartingStock[Resource.Stone],"Unsold lot consumed.");
                        TickDays();Act("catalogue");Warning(false);break;
                    case 228:
                        TickDays();Act("print");TickDays(6);Warning();Act("audit");Warning(false);
                        Ensure(R("pressure")==0&&n.Treasury==496,"Abstract issuance created gold.");break;
                    case 229:
                        TickDays(3);Warning();Act("rebalance");Warning(false);
                        n.Production[(int)Resource.Food]=2;TickDays();Ensure(R("yields")==1&&R("units2")==1,"Inactive investment paid.");
                        Act("exit2");Ensure(R("units2")==0,"Asset still held.");break;
                    case 230:
                        TickDays();Act("ballot");TickDays();Act("regional");Mature();Warning();Act("ballot");Warning(false);
                        TickDays();Act("regional");n.Production[(int)Resource.Food]=2;state.Settlements[R("town")].Residents++;
                        Mature();Ensure(R("ratified")==1,"Member priority not honoured.");break;
                    case 231:
                        var insured=CitizenAt("insured");Ensure(insured.Wealth==14,"Premium missing.");
                        TickDays();Ensure(R("claim")==0,"Invented damage.");
                        state.Buildings[R("home")].Health-=10;TickDays(4);Warning();Act("survey");
                        TickDays();Act("capital");TickDays();Act("indemnify");Warning(false);
                        Ensure(insured.Wealth==19&&R("claims")==1&&R("pool")==2,"Incorrect indemnity.");break;
                    case 232:
                        Mature();Warning();Act("underwrite");Warning(false);TickDays();Act("bill1");
                        state.Treaties[5000]=new Treaty{Id=5000,Proposer=1,Receiver=0,Kind=TreatyKind.IronSupply,Tribute=3,LastDeliveryDay=sim.Day,IronDelivered=2};
                        TickDays();Ensure(R("voyages")==1&&R("due")==0,"Confirmed export ignored.");break;
                    case 233:
                        Mature();Warning();Act("inspect");Warning(false);TickDays();Act("scheme2");
                        var contractor=CitizenAt("builder");float wealth=contractor.Wealth;
                        sim.AddBuilding(0,BuildingKind.House,n.Capital+new Point(12,0),1);
                        TickDays();Ensure(R("works")==1&&contractor.Wealth==wealth-4,"Milestone did not recover the advance.");break;
                    case 234:
                        TickDays(4);Warning();Act("disclose");Warning(false);
                        n.Production[(int)Resource.Food]=1;n.Production[(int)Resource.Wood]=1;TickDays();
                        double price=n.Treasury;Act("ask");Ensure(n.Treasury==price+R("quote")&&R("shares")==0,"Share transaction not settled.");break;
                    case 235:
                        var lender=CitizenAt("bondholder");Ensure(lender.Wealth==9&&n.Treasury==504&&R("pool")==2,"Bond issue unbalanced.");
                        n.SetTreasury(0);Mature();TickDays();Warning();n.SetTreasury(20);Act("sink");
                        TickDays();Warning(false);Ensure(R("redeemed")==1&&lender.Wealth==16&&R("pool")==0,"Bond redemption unbalanced.");break;
                    case 236:
                        TickDays(9);Warning();Act("refund");Warning(false);
                        Ensure(CitizenAt("member0").Wealth==15,"Savings not restored.");
                        TickDays();Act("collect");TickDays();Act("grant0");
                        Ensure(CitizenAt("member0").Wealth==16&&R("pool")==0,"Grant not funded by members.");break;
                    case 237:
                        Mature();Warning();Act("mentor");Warning(false);TickDays();Act("seed3");
                        n.Production[(int)Resource.Wood]=1;Mature();
                        Ensure(R("rights")==3&&R("patents")==1,"Inventor not rewarded.");Act("licence");
                        Ensure(R("rights")==2,"Sold licence retained.");break;
                    case 238:
                        Mature();Warning();Act("hedge");Warning(false);TickDays();Act("asset2");
                        n.Production[(int)Resource.Wood]=2;Mature();Ensure(R("vested")==1&&n.Treasury>=491,"Productive asset failed to vest.");break;
                    case 239:
                        var contributor=CitizenAt("worker");contributor.Worked=1;TickDays();
                        Ensure(contributor.Wealth==14&&R("pool")==1,"Worker premium mismatch.");
                        contributor.Age=rules.RetirementAge;TickDays(3);Warning();Act("capital");TickDays();Warning(false);
                        Ensure(R("pensions")==1&&contributor.Wealth==16,"Retirement entitlement missing.");break;
                    case 240:
                        TickDays();Ensure(sim.DecideSeat(0,"deliver")!=null,"Premature delivery accepted.");
                        Mature();Warning();Act("broker");Warning(false);TickDays();Act("future2");TickDays(2);
                        float stone=n.Amount(Resource.Stone);Act("deliver");
                        Ensure(n.Amount(Resource.Stone)==stone-6&&R("pool")==0&&R("delivered")==1,"Physical settlement mismatch.");break;
                }
            }
            var a=game.State.Nations[0];var z=saved.State.Nations[0];
            Require(a.Seat.Accounts.SequenceEqual(z.Seat.Accounts)&&a.Seat.Log.SequenceEqual(z.Seat.Log)&&
                a.Stock.SequenceEqual(z.Stock)&&a.Treasury==z.Treasury&&game.State.Citizens.Values.Select(c=>c.Wealth)
                .SequenceEqual(saved.State.Citizens.Values.Select(c=>c.Wealth)),$"Finance save divergence in {id}.");
        }
        foreach(int id in new[]{226,235,236})
        {
            var g=Start(id);var n=g.State.Nations[0];
            Require(g.DecideSeat(0,id==226?"save":id==235?"issue":"collect")==null,"Failed to initialise redemption.");
            g.CloseFinance(n);
            Require(n.Seat.Read("pool")==0&&g.State.Citizens.Values.Where(c=>c.Nation==0).Sum(c=>c.Wealth)+n.Treasury==575,
                $"Lost private money on charter change {id}.");
        }
        foreach(int age in new[]{1,5,9,11,14})
        {
            var g=Start(228,age);var n=g.State.Nations[0];
            Require(g.DecideSeat(0,"print")==null&&n.Seat.Read("notes")==12+g.MandateEra(n),"Age issue limit.");
        }
        var monetary=Start(228,money:true);var bank=monetary.State.Nations[0];
        Require(monetary.DecideSeat(0,"emergency")==null&&bank.Money.Issued>0&&bank.Treasury>500,"National monetary ledger disconnected.");
        var local=Start(240,local:true);var localCountry=local.State.Nations[0];
        Require(local.DecideSeat(0,"future1")==null,"No physical forward contract.");Dawn(local,2);
        var store=local.State.Buildings.Values.First(x=>x.Nation==0&&x.Kind==BuildingKind.TownHall);
        store.Inventory![(int)Resource.Wood]=0;
        Require(local.DecideSeat(0,"deliver")!=null&&localCountry.Seat.Read("pool")==3,"Unreachable stock used.");
        var invalid=Start(236).State.Nations[0].Seat;invalid.Set("pool",3);
        bool rejected=false;
        try{SeatFinanceRules.Validate(invalid);}catch(InvalidDataException){rejected=true;}
        Require(rejected,"Unbacked private claims accepted.");
        CheckFinanceContracts(rules);
        Console.WriteLine("Finance 226–240 · private transfers, maturity, losses, recovery, local deliveries, monetary campaign, five Ages, charter close and save replay.");
    }
}
