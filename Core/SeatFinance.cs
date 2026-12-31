using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void FinanceBoard(Nation n,SeatBoard board)=>new Finance(this,n,board).Process();
    private void FinanceDay(Nation n)=>new Finance(this,n,null).Process();
    private void CloseFinance(Nation n)=>new Finance(this,n,null).Close();

    // Only whole gold changes hands. Household claims are senior to returning
    // unused public funds. Money lent out or invested is never also liquid.
    private sealed partial class Finance
    {
        readonly Simulation sim;
        readonly Nation n;
        readonly SeatBoard? b;
        readonly SeatState s;
        readonly int era;
        int Day=>sim.Day;
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int delta=1)=>s.Add(key,delta);
        void Risk(int amount)=>Set("risk",Math.Clamp(R("risk")+amount,0,12));
        bool Crisis=>R("risk")>=6;
        int Pool=>R("pool");
        void Deposit(int amount)=>Add("pool",amount);
        void Credit(int amount)=>n.Store(Resource.Gold,amount,float.PositiveInfinity);
        void Income(int amount)=>sim.EarnMarketIncome(n,amount);
        void Report(string subject,string text,int impact=0)=>sim.Minute(n,subject,text,impact);
        public Finance(Simulation game,Nation nation,SeatBoard? board)
        {sim=game;n=nation;s=n.Seat;b=board;era=game.MandateEra(n);}
        Citizen? Owner(string key)=>sim.State.Citizens.TryGetValue(R(key),out var c)&&c.Health>0?c:null;
        Citizen? Local(string key)=>Owner(key) is {} c && c.Nation==n.Id?c:null;
        IEnumerable<Citizen> Members()=>sim.Trials(n).Where(c=>MandateCivilian(c) && c.Migration==null && c.Hunger<20);
        IEnumerable<Building> Buildings()=>sim.ReviewSites(n.Id).Where(x=>x.Nation==n.Id && x.Complete && x.Health>0);
        Settlement? Town()=>sim.MandateTown(n,R("town"));
        bool Has(Resource item,int amount)=>sim.CanPayNearby(n.Id,new(){[item]=amount},n.Capital);
        void Use(Resource item,int amount)=>sim.SpendNear(n.Id,item,amount,n.Capital);
        bool Output(Resource item)=>n.Production[(int)item]>=1;
        bool Due()=>R("due")!=0 && Day>=R("due");
        void Show(string title,string report,string trophy,bool won,string warning)
        {
            string age=sim.HasAges?era switch{0=>"Tally sticks",1=>"Guild ledgers",2=>"Clearing houses",3=>"Digital accounts",_=>"Automated settlements"}:"National ledger";
            b!.Describe(title,$"{age} · risk {R("risk")}/12 · liquid fund {Pool} gold\n"+report);
            b.Badge(trophy,won);
            if(Crisis)b.Warn(warning+" Market confidence costs 9% trade until risk falls below six.");
        }
        void Choice(string id,string name,string text,int price,int priority,Action execute,string? reason=null)
            =>b!.Offer(id,name,text,price,reason,priority,()=>{execute();return text;});
        void Open(int amount=6)=>Choice("capital","Capitalise the fund",$"Move {amount} treasury gold into the liquid fund. Unspent funds return on constitutional change.",amount,Pool<amount?10:0,()=>Deposit(amount),Pool>=30?"Cash reserve adequate.":null);
        void ProcessDay(int value,string title,string good,string bad,string metric)
        {
            bool won=value>0;
            if(won)Add(metric);
            Risk(won?-3:6);Set("due",0);
            Report(title,won?good:bad,won?2:-3);
        }
        void ResolveClaim(string key,int amount)
        {
            if(amount==0)return;
            Deposit(-amount);
            if(Owner(key) is {} c)c.Wealth+=amount;
            else Credit(amount); // unclaimed estate
        }
        public void Close()
        {
            if(s.Number==226)ResolveClaim("saver",R("deposit"));
            if(s.Number==235 && R("debt")>0)
            {
                int due=R("debt");
                int payment=(int)Math.Min(due-Pool,Math.Floor(n.Treasury));
                if(payment>0){n.Spend(Resource.Gold,payment);Deposit(payment);}
                int loss=due-Pool;ResolveClaim("bondholder",Pool);
                Report("Bond settlement",$"Repaid {due-loss} gold. Unfunded default {loss}.",loss>0?-15:0);
            }
            if(s.Number==236)for(int i=0;i<3;i++)ResolveClaim("member"+i,R("share"+i));
            if(Pool>0){Report("Liquidation",$"{Pool} unspent gold returned to the treasury.");Credit(Pool);Set("pool",0);}
        }
        public void Process()
        {
            switch(s.Number)
            {
                case 226:Bank();break;case 227:Auction();break;case 228:Mint();break;
                case 229:Portfolio();break;case 230:Cooperative();break;case 231:Mutual();break;
                case 232:Merchant();break;case 233:Development();break;case 234:Stock();break;
                case 235:Bonds();break;case 236:Union();break;case 237:Venture();break;
                case 238:Sovereign();break;case 239:Pension();break;case 240:Futures();break;
            }
            if(b!=null)ContractBoard();
            else if(R("caseDays")>0)ContractDay();
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void FinanceEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("risk")>=6)change(E.Trade,-.09f);
        switch(s.Number)
        {
            case 226 when R("due")>0:change(E.Materials,.1f);break;
            case 227:change(E.Trade,.01f*Math.Min(6,R("auctions")));break;
            case 228:change(E.Industry,.002f*Math.Clamp(R("notes")-2*R("pressure"),-50,40));break;
            case 229:change(E.Timber,.03f*R("units1"));change(E.Harvest,.03f*R("units2"));change(E.Roadworks,.03f*R("units3"));break;
            case 230 when R("due")>0:change(R("policy")==1?E.Harvest:E.Housebuilding,.1f);break;
            case 231:change(E.Repairs,.03f*Math.Min(5,R("claims")));break;
            case 232 when R("due")>0:change(E.Sailing,.12f);break;
            case 233 when R("due")>0:change(R("project")==1?E.Roadworks:E.Housebuilding,.15f);break;
            case 234:change(E.Industry,.01f*(s.Read("quote",5)-5));break;
            case 235 when R("debt")>0:change(E.CivicBuilding,.1f);break;
            case 236:change(E.Happiness,Math.Min(4,R("grants")));break;
            case 237:change(E.Research,.015f*Math.Min(8,R("rights")));break;
            case 238:change(E.FarmBuilding,.02f*Math.Min(5,R("estate1")));change(E.Industry,.02f*Math.Min(5,R("estate2")));break;
            case 239:change(E.Happiness,Math.Min(5,R("pensions")/2));break;
            case 240:change(E.Hauling,.02f*Math.Min(5,R("delivered")));break;
        }
    }
}
