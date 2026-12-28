using Sovereign.Core;
public static class FieldFoodChecks
{
    public static void Run(Balance rules) => Simulation.VerifyFieldFood(rules);
}
namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal static void VerifyFieldFood(Balance rules)
        {
            static void Check(bool condition,string text)
            {
                if(!condition) throw new InvalidOperationException(text);
            }
            var sim=New(rules,42,world:new WorldSettings(LocalStores:true,Food:new FoodSettings()));
            var unit=sim.State.Citizens.Values.First(c=>c.Nation==0);
            unit.Unit=UnitKind.Infantry;
            sim.SetFoodDistribution(0,FoodDistribution.CiviliansFirst);
            var company=sim.FormCompany(0,[unit.Id],"Home guard")!;
            float day=sim.Rules.Meal*sim.Population(0);
            Check(company.CivilianFoodReserve==4*day,"New company ignored civilian priority");
            var initial=sim.State.Nations[0].Stock.ToArray();
            foreach(var policy in Enum.GetValues<FoodDistribution>())
            {
                sim.SetFoodDistribution(0,policy);
                var other=sim.State.Citizens.Values.First(c=>c.Nation==0&&c.Unit==null);
                other.Unit=UnitKind.Infantry;
                var next=sim.FormCompany(0,[other.Id],policy.ToString())!;
                float days=policy switch { FoodDistribution.CiviliansFirst=>4,FoodDistribution.EqualRations=>.5f,
                    FoodDistribution.MilitaryFirst=>0,_=>1 };
                Check(company.CivilianFoodReserve==next.CivilianFoodReserve && next.CivilianFoodReserve==days*day,
                    $"New and existing company reserves diverged under {policy}");
                sim.RemoveCompanyMembers(0,next.Id,[other.Id]);
                other.Unit=null;
            }
            sim.SetFoodDistribution(0,FoodDistribution.Balanced);
            Check(initial.SequenceEqual(sim.State.Nations[0].Stock),"Policy changes created or spent food.");
            company.ProvisionDays=14;
            var options=company.FieldFood=new FieldOrders { Forage=true };
            var patch=sim.Food.Wildlife.First(g=>g.Plant!=null);
            sim.Food.Wildlife.Clear();
            patch.Position=unit.Position;
            patch.Plant=FoodKind.Berries;
            patch.Count=patch.Capacity=18;
            sim.Food.Wildlife.Add(patch);
            sim.IndexWild();
            unit.Rations=0;
            float stock=sim.State.Nations[0].Amount(Resource.Food);
            void Review()
            {
                options.LastDay=0;
                sim.ReviewFieldFood();
            }
            unit.ManualMilitaryOrder=true;
            Review();
            Check(unit.Rations==0 && patch.Count==18,"Manual guard foraged without consent.");
            unit.ManualMilitaryOrder=false;
            Review();
            Check(unit.Rations>0 && unit.Rations==18-patch.Count && sim.State.Nations[0].Amount(Resource.Food)==stock,
                $"Unbalanced forage {unit.Rations} and {patch.Count}. {options.Status}");
            int count=patch.Count;
            unit.Rations=0;
            sim.ReviewFieldFood();
            Check(patch.Count==count,"Repeated camp harvest on the same day.");
            options.Forage=false;
            options.Hunt=true;
            patch.Plant=null;
            patch.Species=WildSpecies.Rabbit;
            unit.Activity=Activity.Fighting;
            Review();
            Check(unit.Rations==0 && patch.Count==count,"Hunted during battle.");
            unit.Activity=Activity.Guarding;
            Review();
            Check(unit.Rations>0 && patch.Count==count-1 && unit.Rations<=patch.Traits.Meat,"No real game consumed.");
            float standard=sim.FieldMeal(unit);
            options.Conserve=true;
            Check(sim.FieldMeal(unit)<standard && sim.PackTarget(unit)==14*rules.Meal,"Ration size or target did not change.");
            var hall=sim.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
            sim.PutFood(0,hall.Id,FoodKind.Berries,5);
            float berries=sim.FoodStock(0,hall.Id,FoodKind.Berries);
            Check(sim.CollectRations(hall,1,0,company)==1 && sim.FoodStock(0,hall.Id,FoodKind.Berries)==berries,
                "Preserved supplies bypassed.");
            options.SoonestExpiry=true;
            Check(sim.CollectRations(hall,1,0,company)==1 && sim.FoodStock(0,hall.Id,FoodKind.Berries)==berries-1,
                "Fresh food priority ignored.");
            unit.Rations=0;
            options.ReturnHungry=true;
            unit.ManualMilitaryOrder=true;
            sim.ReviewDefence(company,true);
            Check(!unit.ReturningToSafety,"Return overrode explicit military order.");
            unit.ManualMilitaryOrder=false;
            sim.ReviewDefence(company,true);
            Check(unit.ReturningToSafety,"Idle soldier did not return to stocked depot.");
            var loaded=Load(rules,sim.Save());
            Check(loaded.State.Companies[company.Id].FieldFood is { Hunt:true, Conserve:true, ReturnHungry:true, SoonestExpiry:true },
                "Lost field orders on reload.");
            Console.WriteLine("Supplies, pack target, gathering, hunting, returning, manual orders, conservation and reload passed.");
        }
    }
}
