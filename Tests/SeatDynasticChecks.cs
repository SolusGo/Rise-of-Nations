using R=Sovereign.Core.Resource;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;

internal static class SeatDynasticChecks
{
    public static void Run(Balance rules)=>Simulation.CheckDynasticRegisters(rules);
}

public sealed partial class Simulation
{
    internal static void CheckDynasticRegisters(Balance rules)
    {
        RuralTrial Start(int id,int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,id,age:age));
            var citizens=g.Sim.Trials(g.N);
            int holder=g.N.Leader!.Citizen;
            foreach(var c in citizens)
            {
                c.Wealth=20;c.Happiness=80;c.Fatigue=0;c.Hunger=0;c.Age=30;
                c.Household=c.Id;c.Parent=0;
            }
            var child=citizens.First(c=>c.Id!=holder);
            child.Parent=holder;child.Age=40;g.Sim.State.Citizens[holder].Age=61;
            g.S.Trust=75;g.S.Legitimacy=77;g.N.Ministry.Approval=75;
            g.N.Stock[(int)R.Wood]=100;g.N.Stock[(int)R.Stone]=100;
            var capital=g.Sim.VotingTowns(g.N).Single(t=>t.Capital);capital.Residents=5;capital.Loyalty=65;
            return g;
        }
        static void Reject(RuralTrial g,string action)
        {
            double cash=g.N.Treasury;
            var ledger=g.S.Accounts.ToArray();
            var savings=g.Sim.State.Citizens.Values.Select(c=>c.Wealth).ToArray();
            g.Need(g.Sim.DecideSeat(0,action)!=null&&g.N.Treasury==cash&&g.S.Accounts.SequenceEqual(ledger)&&
                g.Sim.State.Citizens.Values.Select(c=>c.Wealth).SequenceEqual(savings),"Invalid action affected assets · "+action);
        }
        static void Inherit(RuralTrial g)
        {
            var heir=g.Sim.PresumptiveHeir(0);
            g.Need(heir?.Parent==g.N.Leader!.Citizen&&g.Sim.RetireLeader(0)==null&&g.N.Leader?.Citizen==heir!.Id,
                "Expected the actual recorded child to inherit.");
            g.Next();
        }
        static void Work(RuralTrial g,H kind=H.Monument)
        {
            g.Sim.Record(kind,0,99,"Capital works",g.N.Capital,"Issued to the court for publication.");
            g.Act("annals");g.Next();
            g.Need(g.R("evidence")==1&&g.R("sourceKind")==ImperialCategory(kind),"Original evidence was lost.");
        }
        void Paired(RuralTrial g,Action<RuralTrial> play)
        {
            var replay=new RuralTrial(Load(rules,g.Sim.Save()));
            play(g);play(replay);
            g.Need(g.S.Accounts.SequenceEqual(replay.S.Accounts)&&g.S.Log.SequenceEqual(replay.S.Log)&&
                g.N.Stock.SequenceEqual(replay.N.Stock)&&g.N.Treasury==replay.N.Treasury&&
                g.N.Ministry.Current!.Skills.SequenceEqual(replay.N.Ministry.Current!.Skills)&&
                g.Sim.State.Citizens.Values.Select(c=>(c.Wealth,c.Happiness,c.Fatigue)).SequenceEqual(
                    replay.Sim.State.Citizens.Values.Select(c=>(c.Wealth,c.Happiness,c.Fatigue))),"A live commitment diverged on reload.");
        }
        void Malformed(RuralTrial g,string key,int value)
        {
            int old=g.R(key);g.S.Set(key,value);bool refused=false;
            try{Load(rules,g.Sim.Save());}catch(InvalidDataException){refused=true;}
            g.S.Set(key,old);g.Need(refused,"Invalid register accepted · "+key);
        }

        foreach(var (age,tier) in new[]{(1,1),(5,2),(9,3),(0,3),(11,4),(14,5)})
        {
            var g=Start(9,age);
            Reject(g,"commissionVolume");
            H kind=tier switch{1=>H.StructureCompleted,2=>H.SettlementFounded,3=>H.Technology,_=>H.Monument};
            Work(g,kind);
            g.Act("commissionVolume");
            g.Need(g.R("volumeForm")==tier&&g.N.Amount(R.Stone)==(tier==2?97:100)&&g.N.Amount(R.Wood)==(tier==3?96:100),
                "Incorrect publication medium or material bill.");
            Malformed(g,"folio",7);
            Paired(g,t=>{
                var scribe=t.Sim.State.Citizens[t.R("scribe")];
                if(tier==1||tier==5)
                {
                    int original=t.R(tier==1?"scribe":"coScribe");
                    t.Sim.State.Citizens[original].Happiness=10;t.Next();t.Warning();
                    t.Act("changeScribe");
                    t.Need(t.R("scribe")!=original&&t.R("coScribe")!=original,"An unwilling archivist was reappointed.");
                    scribe=t.Sim.State.Citizens[t.R("scribe")];
                }
                if(tier==4)
                {
                    t.N.Ministry.Approval=40;t.Next();t.Warning();
                    int authority=t.S.Legitimacy;t.Act("independentPress");t.N.Ministry.Approval=75;
                    t.Need(t.S.Legitimacy==authority-6&&t.R("volumeForm")==3,"Low approval bypassed editorial scrutiny.");
                }
                t.Next(t.R("folio"));
                t.Need(t.R("sealedDay")==t.Sim.Day&&t.R("volumes")==1&&t.R("transmissions")==0,"Edition skipped a review.");
                if(tier==1)t.Need(scribe.Fatigue==18,"Recital effort went missing.");
                if(tier==2)t.Need(t.Sim.State.Settlements[t.R("volumeTown")].Loyalty==69,"No district return.");
                Reject(t,"studyVolume");Reject(t,"readVolume");
                int first=t.N.Leader!.Citizen;
                Inherit(t);
                int skill=(int)ImperialSkill(ImperialCategory(kind)),old=t.N.Ministry.Current!.Skills[skill];
                if(age==0)
                {
                    t.Act("readVolume");t.Need(t.R("circulation")==8,"Access interval was not frozen.");
                    t.Next(8);t.Need(t.R("circulation")==0,"Exhibition never closed.");
                }
                else
                {
                    t.Act("studyVolume");t.Need(t.N.Ministry.Current!.Skills[skill]==Math.Min(100,old+12),"Inherited study affected the wrong skill.");
                }
                t.Need(t.R("from0")==first&&t.R("to0")==t.N.Leader!.Citizen&&t.R("transmissions")==1&&
                    t.R("evidence")==1&&!LegacyProof(t.N),"An inherited book became a new imperial accomplishment.");
                t.Next();Reject(t,"readVolume");Reject(t,"commissionVolume");
            });

            var m=Start(10,age);
            m.Act("house");m.Next();
            var trader=m.Sim.State.Citizens[m.R("factor")];float wealth=trader.Wealth;
            m.Act("bond");
            m.Need(m.R("bondRoute")==tier&&m.R("bondPerson")==trader.Id&&trader.Wealth==wealth-RoyalDeposit(tier),
                "Merchant did not personally post security.");
            Malformed(m,"bondStake",20);
            Paired(m,t=>{
                t.Next();Reject(t,"bondFee");
                if(tier==4)
                {
                    t.N.MissedPay=[new(t.R("bondPerson"),"Merchant","Trade",1,false)];
                    Reject(t,"bondCargo");t.N.MissedPay=null;
                }
                for(int order=0;order<2;order++)
                {
                    var (material,count)=CrownCargo(tier,order);
                    float stock=t.N.Amount(material);
                    t.N.Stock[(int)material]=0;Reject(t,"bondCargo");
                    t.N.Stock[(int)material]=stock;t.Act("bondCargo");
                    t.Need(t.N.Amount(material)==stock-count,"Delivery cost did not match the advertised lot.");
                    t.Next();
                }
                int before=t.R("receipts"),deposit=t.R("bondStake");double cash=t.N.Treasury;
                var owner=t.Sim.State.Citizens[t.R("bondPerson")];
                if(tier==2)t.Need(t.Sim.State.Settlements[t.R("bondTown")].Loyalty==69,"District supply gave no loyalty.");
                if(age==0||tier==5)
                {
                    t.Act("bondFair");
                    t.Need(t.R("charters")==0&&t.R("fairDays")==3+tier&&owner.Wealth==wealth&&t.N.Treasury==cash&&t.R("receipts")==before,
                        "Open charter duplicated the private deposit.");
                }
                else
                {
                    t.Act("bondFee");
                    t.Need(t.R("receipts")==before+deposit&&t.N.Treasury==cash+deposit&&owner.Wealth==wealth-deposit,
                        "Treasury settlement lacked a matching security debit.");
                }
                t.Next();Reject(t,"bondFee");Reject(t,"bond");
                t.Need(t.R("settledBonds")==1&&t.R("bondStake")==0,"Duplicate bond settlement.");
            });
        }

        var lapse=Start(9,1);Work(lapse);lapse.Act("commissionVolume");lapse.Next();lapse.Act("glorify");
        lapse.Next(lapse.R("volumeDue")-lapse.Sim.Day);
        lapse.Need(lapse.R("lostEditions")==1&&lapse.R("volumeOwner")==0&&lapse.R("evidence")==1,"Lost edition destroyed the underlying work.");
        lapse.Act("review");lapse.Next();lapse.Act("commissionVolume");

        foreach(string exit in new[]{"cancel","buyout","withdrawBond","reform","expiry"})
        {
            var g=Start(10);g.Act("house");g.Next();var factor=g.Sim.State.Citizens[g.R("factor")];
            float before=factor.Wealth;
            g.Act("bond");g.Next();
            g.Need(g.Sim.NationalBulletins(false).Any(x=>x.Route==BulletinRoute.Government&&x.Deadline==g.R("bondDue")-1),
                "The bond lost its last playable day.");
            if(exit=="reform")g.Need(g.Sim.AdoptCharter(0,Government.Parliamentary)==null,"Unable to transfer the charter.");
            else if(exit=="expiry")g.Next(g.R("bondDue")-g.Sim.Day);
            else g.Act(exit);
            g.Need(factor.Wealth==before&&g.R("bondStake")==0,"Deposit lost on "+exit);
            if(exit is "cancel" or "buyout" or "expiry")
            {
                g.Warning();g.Next();g.Act("bondHearing");g.Warning(false);
            }
        }

        var merchant=Start(10);
        merchant.Act("house");merchant.Next();merchant.Act("bond");Inherit(merchant);
        merchant.Need(merchant.R("bondTerm")==merchant.N.Leader!.Sequence,"Accession cancelled the outstanding account.");
        var stall=merchant.Build(BuildingKind.Marketplace);
        var clerk=merchant.Sim.Trials(merchant.N).First(c=>c.Workplace==0);
        merchant.Sim.Assign(clerk,stall);clerk.Activity=Activity.Working;clerk.Position=stall.Position;
        merchant.Sim.RefreshPeople();
        Reject(merchant,"bondSales");merchant.Sim.EarnMarketIncome(merchant.N,3);
        double proceeds=merchant.N.Treasury;merchant.Act("bondSales");
        merchant.Need(merchant.N.Treasury==proceeds&&merchant.R("bondSales")==1,"Certifying revenue minted new receipts.");

        foreach(int id in new[]{9,10})
        {
            var g=Start(id,5);g.N.Computer=true;
            if(id==9)g.Sim.Record(H.Monument,0,5,"Public monument",g.N.Capital,"Completed");
            for(int day=0;day<7;day++){g.Sim.RunDelegation(g.N,g.Sim.SeatOptions(0));g.Next();}
            g.Need(id==9?g.R("volumes")==1:g.R("settledBonds")>=1,"Delegation ignored a viable commitment.");
        }
        Console.WriteLine("Imperial editions and merchant bonds · six settings, paired loads, eligibility, real payments, succession, expiry, restitution and delegation.");
    }
}
