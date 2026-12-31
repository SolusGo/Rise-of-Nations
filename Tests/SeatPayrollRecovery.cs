namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Retain the three original early-Age stress controls. Also follow the
    // new household tender, the working granaries and neighbouring courts
    // whose first-year pay outcomes changed in the ordinary campaign survey.
    internal static void CheckPayRecovery(Balance rules)
    {
        const int first=16601;
        var worlds=rules.Nations.Governments.OrderBy(g=>g.Value.CatalogueNumber*137%765).Chunk(20).ToArray();
        var placements=new Dictionary<int,(int Index,int Number)[]>
        {
            [16604]=[(0,570),(7,101),(17,196)],
            [16620]=[(2,416),(8,14),(19,42),(7,81),(18,109),(10,645)],
            [16628]=[(8,4)],
            [16634]=[(2,16),(19,407)],
            [16635]=[(5,5)],
            [16603]=[(17,6)]
        };
        foreach(var (seed,targets) in placements)
        {
            var group=worlds[seed-first];
            var profiles=rules.Nations.CampaignProfiles(group.Length,seed,false);
            for(int i=0;i<group.Length;i++)
            {
                var traits=new List<NationTrait>();
                foreach(var id in group[i].Value.SignatureTraits)
                    if(traits.Count<4 && traits.All(t=>rules.Nations.Compatible(t,id)))traits.Add(id);
                profiles[i]=profiles[i] with {Government=group[i].Key,Traits=traits.ToArray()};
            }
            var settings=new WorldSettings(MapSize.Huge,group.Length,Diplomacy:true,Seasons:true,
                LivingPopulation:true,Food:new FoodSettings(),Ages:new AgesSettings(Start:1+(seed-first)%16),RoyalLegacy:true,CharterVictories:true);
            var game=New(rules,seed,profiles,settings,true);
            int[] misses=new int[20],lastMiss=new int[20],traders=new int[20],hungry=new int[20],sold=new int[20],depleted=new int[20];
            double[] unpaid=new double[20];
            for(int day=1;day<=96;day++)
            {
                for(int tick=0;tick<rules.SecondsPerDay*rules.TickRate;tick++)game.Advance();
                if(game.Day!=day+1)throw new InvalidOperationException("Stalled recovery world.");
                foreach(var (i,expected) in targets)
                {
                    var n=game.State.Nations[i];
                    int id=group[i].Value.CatalogueNumber;
                    n.Seat.Validate(game.Day,id);
                    if(day==1 && id!=expected)
                        throw new InvalidOperationException("Unexpected campaign placement.");
                    if(!double.IsFinite(n.Treasury)||n.Treasury<0)throw new InvalidOperationException("Invalid treasury.");
                    if(n.MissedPay is {Count:>0} payments)
                    {
                        misses[i]++;
                        unpaid[i]+=payments.Sum(p=>p.Amount);
                        lastMiss[i]=day;
                        if(n.Amount(Resource.Wood)<=PayrollStockFloor(n,Resource.Wood)+.01 &&
                           n.Amount(Resource.Stone)<=PayrollStockFloor(n,Resource.Stone)+.01)depleted[i]++;
                    }
                    if(n.MealCoverage<.98f)hungry[i]++;
                    if(n.Money.LastPaySale!=null)sold[i]++;
                    if(traders[i]==0 && game.State.Buildings.Values.Any(b=>b.Nation==i && b.Kind==BuildingKind.Marketplace &&
                        b.Complete && b.Health>0 && game.Workers(b.Id)>0))traders[i]=day;
                    if(day%24==0)
                        Console.WriteLine($"Recovery {id},{seed},{day},{misses[i]},{lastMiss[i]},{depleted[i]},{unpaid[i]:0.##},{hungry[i]},{traders[i]},{sold[i]},{game.CurrentAge(i)},{n.Treasury:0.##},{game.Population(i)}");
                    // Formerly short by 5, 3 and 2 paydays respectively. Keep
                    // the independent audit's cash and population checks.
                    // Measure-SeatLegacyRecovery.ps1 retains the old assertions
                    // against the last preview without resident gifts.
                    if(day==24 && id is (570 or 101 or 416 or 196))
                    {
                        var (shortfalls,gold,people)=id switch
                        {
                            101=>(0,.07,19), 196=>(0,6.05,15), 416=>(0,.11,17), _=>(0,.11,17)
                        };
                        if(misses[i]!=shortfalls || Math.Abs(n.Treasury-gold)>=.01 || game.Population(i)!=people || hungry[i]!=0)
                            throw new InvalidOperationException($"Opening {id} differs from the ordinary campaign survey.");
                        if(id!=196 && n.Money.Collection is not {Total:>0})
                            throw new InvalidOperationException($"Opening {id} lost its resident funding.");
                        if(id==196 && (n.Seat.Read("paid0")==0 || n.Seat.Read("paid1")==0))
                            throw new InvalidOperationException("The corporation lost a dividend stream.");
                    }
                }
                if(day%12==0)game=Load(rules,game.Save());
            }
        }
    }
}
