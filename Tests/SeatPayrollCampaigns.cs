namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckPayrollCampaigns(Balance rules)
    {
        int[] ids=[1,121,381,736];
        int totalMissed=0,totalHungry=0,marketsOpen=0;
        foreach(int seed in new[]{12164,12189})
        foreach(int age in new[]{1,4,5,6})
        {
            var profiles=rules.Nations.CampaignProfiles(ids.Length,seed,false);
            for(int i=0;i<ids.Length;i++)
                profiles[i]=profiles[i] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==ids[i]).Key,Traits=[]};
            var world=new WorldSettings(MapSize.Large,ids.Length,Diplomacy:true,LivingPopulation:true,
                Ages:new AgesSettings(age),RoyalLegacy:true,CharterVictories:true);
            var game=New(rules,seed,profiles,world,true);
            int days=age==1?288:48;
            int[] first=new int[4],shorts=new int[4],hunger=new int[4],opening=new int[4],recovery=new int[4],streak=new int[4];
            double[] lost=new double[4];
            for(int d=1;d<=days;d++)
            {
                for(int t=0;t<(int)(rules.TickRate*rules.SecondsPerDay);t++)game.Advance();
                if(game.Day!=d+1)throw new InvalidOperationException("Stalled payroll trial.");
                foreach(var n in game.State.Nations.Take(4))
                {
                    int i=n.Id;
                    if(n.MealCoverage<.98f)hunger[i]++;
                    double miss=n.MissedPay?.Sum(x=>x.Amount)??0;
                    if(!double.IsFinite(n.Treasury)||n.Treasury<0 || n.Stock.Any(q=>!float.IsFinite(q)||q<-.01f))
                        throw new InvalidOperationException($"Invalid stock at {seed}/{age}/{ids[i]}/{d}.");
                    if(n.Money.LastPaySale is {} sale)
                    {
                        ValidatePaySales(n.Money,game.Day);
                        if(sale.Day!=game.Day || sale.Gold>n.Money.LastMarketIncome+.001f)
                            throw new InvalidOperationException("Sale omitted from the current statement.");
                    }
                    if(miss>0)
                    {
                        if(first[i]==0)first[i]=d;
                        shorts[i]++;streak[i]=0;lost[i]+=miss;
                    }
                    else if(first[i]!=0 && ++streak[i]==6 && recovery[i]==0)recovery[i]=d;
                    var market=game.State.Buildings.Values.Where(b=>b.Nation==i && b.Kind==BuildingKind.Marketplace && b.Complete).ToArray();
                    int merchants=market.Sum(b=>game.Workers(b.Id));
                    if(merchants>0 && opening[i]==0)opening[i]=d;
                    if(i==0 && age==1 && seed==12164 && (d==first[i]||d%12==0 || d<16 || d==opening[i]))
                        Console.WriteLine($"Crown {d} gold {n.Treasury:0.##} missing {miss:0.##} paid {n.Money.LastPayroll:0.##} sales {n.Money.LastMarketIncome:0.##} wood {n.Amount(Resource.Wood):0.#} (+{n.Production[(int)Resource.Wood]:0.#}) stone {n.Amount(Resource.Stone):0.#} (+{n.Production[(int)Resource.Stone]:0.#}) markets {market.Length}/{merchants} · {game.StudySummary(i)}");
                    if(d==days || d==24)
                        Console.WriteLine($"PAIR {seed},{age},{ids[i]},{d},{first[i]},{shorts[i]},{lost[i]:0.##},{hunger[i]},{opening[i]},{recovery[i]},{game.CurrentAge(i)},{n.Treasury:0.##},{game.Population(i)}");
                }
                if(d%24==0)
                {
                    var reload=Load(rules,game.Save());
                    foreach(var n in game.State.Nations.Take(ids.Length))
                    {
                        var saved=reload.State.Nations[n.Id];
                        if(saved.Treasury!=n.Treasury || saved.Money.LastPaySale!=n.Money.LastPaySale ||
                            !(saved.Stock.SequenceEqual(n.Stock)))throw new InvalidOperationException("Payday ledger changed on reload.");
                    }
                    game=reload;
                }
            }
            totalMissed+=shorts.Sum();
            totalHungry+=hunger.Sum();
            if(age==1)
            {
                marketsOpen+=opening.Count(d=>d!=0);
                if(shorts[0]>24 || opening[0]==0 || game.CurrentAge(0)<5)
                    throw new InvalidOperationException("Crown failed to establish regular employment and a staffed market.");
            }
        }
        Console.WriteLine($"Matched starts · {totalMissed} missed payroll days · {totalHungry} short meals · {marketsOpen} first-Age starts with traders.");
        // Compare to 2,194 missed paydays and 7 short meal days on the original runs.
        if(totalMissed>219 || totalHungry>7 || marketsOpen<7)
        {
            throw new InvalidOperationException("More than one tenth of baseline payroll failures, a food regression or a missing market.");
        }
    }
}
