using System.Text.Json;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyFoodSecurity(Balance rules)
    {
        static void Check(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
        }
        foreach (bool local in new[]{false,true})
        {
            Simulation Start() => New(rules,42,[rules.Nations.Defaults[0]],new WorldSettings(Nations:1,
                LocalStores:local,Food:new(){Automatic=false,StartingFood=0,Protection=false,Spoilage=0}));
            foreach (var allocation in new[]{FoodDistribution.Balanced,FoodDistribution.VulnerableFirst})
            {
                var s=Start();
                var diners=s.State.Citizens.Values.ToArray();
                var nation=s.State.Nations[0];
                int site=s.FoodStoreNear(0,nation.Capital);
                diners[0].Health=55;
                foreach(var c in diners)c.Age=25;
                s.SetFoodDistribution(0,allocation);
                float amount=rules.Meal*diners.Length*.5f;
                s.PutFood(0,site,FoodKind.Nuts,1,.2f);
                s.PutFood(0,site,FoodKind.Bread,amount);
                s.SpendNear(0,Resource.Food,1,nation.Capital);
                string before=s.Save();
                Check(s.FoodStock(0,site,FoodKind.Nuts)<.001f&&Math.Abs(s.FoodStock(0,site,FoodKind.Bread)-amount)<.001f,
                    "Unposted withdrawal mispriced.");
                _=s.FoodFreshness(0,site,FoodKind.Bread);
                _=s.FoodSpace(0,site);
                Check(before==s.Save(),"A food query changed the simulation.");
                while(s.Day<2)s.Advance();
                float first=1-diners[0].MealDeficit, second=1-diners[1].MealDeficit;
                Check(Math.Abs(first-second*(allocation==FoodDistribution.Balanced?1:2))<.001f &&
                    Math.Abs(diners.Sum(c=>1-c.MealDeficit)*rules.Meal-amount)<.001f&&nation.Amount(Resource.Food)<.001f,
                    $"Rationing {allocation}, local {local}, first {first}, second {second}, stock {nation.Amount(Resource.Food)}.");
                Check(s.FoodPlan(0).LastMenu==Diet.Staple,"Non-food debit credited as a meal.");
                var restored=Load(rules,s.Save());
                Check(restored.State.Citizens[diners[0].Id].MealDeficit==diners[0].MealDeficit,"Lost short meal.");
                s.PutFood(0,site,FoodKind.Bread,rules.Meal*diners.Length);
                while(s.Day<3)s.Advance();
                Check(diners.All(c=>c.MealDeficit<.001f),"Missed recovery.");
            }
            var g=Start();
            VerifyFoodPolicies(g);
            CheckFoodPause(rules,Start());
            CheckFoodDrawOrder(Start());
            var n=g.State.Nations[0];
            var farm=g.AddBuilding(0,BuildingKind.Farm,n.Capital+new Point(9,0),1);
            var pen=g.AddBuilding(0,BuildingKind.Pasture,n.Capital+new Point(0,10),1);
            g.RefreshHoldings();
            var p=g.FoodPlan(0);
            var f=g.Food.Fields[farm.Id];
            f.Last=f.Crop; f.Soil=.35f; f.Stage=CropStage.Grow; f.Progress=.6f;
            var risk=g.ForecastFood(0) ?? throw new InvalidOperationException("Missing warning.");
            Check(risk.Threat=="Crop disease","Wrong forecast.");
            p.Warning=risk;
            var copy=Load(rules,g.Save());
            var saved=copy.FoodPlan(0).Warning;
            Check(saved==risk,"Lost warning during load.");
            float gold=n.Amount(risk.Material);
            g.ProtectFood(0);
            g.ProtectFood(0);
            Check(gold-n.Amount(risk.Material)==risk.Cost&&p.Warning!.Prepared,"Protection charged incorrectly.");
            g.ResolveFoodWarning(n,p.Warning!);
            copy.ResolveFoodWarning(copy.State.Nations[0],saved!);
            Check(f.Progress==.6f && Math.Abs(copy.Food.Fields[farm.Id].Progress-.42f)<.001f,"Wrong crop impact.");
            var h=g.Food.Herds[pen.Id];
            h.Adults=3; h.Health=.6f; h.Shelter=true;
            var disease=g.ForecastFood(0)!;
            Check(disease.Threat=="Livestock disease","Sick herd went unnoticed.");
            g.ResolveFoodWarning(n,disease);
            Check(h.Health<.5f,"No impact on herd.");
            p.Automation=p.Herd=true;
            p.Warning=disease;
            g.ReviewFoodRisks(n,p);
            Check(p.Warning!.Prepared,"Automatic protection failed.");
            Console.WriteLine($"Local {local}: weighted ration conservation, recovery, read-only queries, meal attribution, warnings and protection passed.");
        }
    }

    private static void CheckFoodPause(Balance rules,Simulation game)
    {
        var policy=game.FoodPlan(0);
        policy.Automation=policy.Hunt=policy.Military=true;
        policy.Fish=policy.Build=false;
        var soldiers=game.State.Citizens.Values.Where(c=>c.Nation==0&&!c.Reserved).Take(2).ToArray();
        foreach(var member in soldiers)member.Unit=UnitKind.Infantry;
        var first=game.FormCompany(0,[soldiers[0].Id],"First watch")!;
        var second=game.FormCompany(0,[soldiers[1].Id],"Second watch")!;
        game.SetAutomaticSupply(second,false);
        game.SetFoodAutomation(0,false);
        game.SetFoodAutomation(0,false);
        if(first.AutoResupply||second.AutoResupply||policy.Automation||!policy.PausedByPlayer)
            throw new InvalidOperationException("Failed to pause food management.");
        var replay=Load(rules,game.Save());
        replay.SetFoodAutomation(0,true);
        var p=replay.FoodPlan(0);
        if(!p.Automation || p.PausedByPlayer || p.Fish || p.Build || !p.Hunt || !p.Military ||
            replay.State.Companies[first.Id].AutoResupply!=game.HasLocalInventories || replay.State.Companies[second.Id].AutoResupply)
            throw new InvalidOperationException("Service preferences changed on resume.");
    }

    private static void CheckFoodDrawOrder(Simulation sim)
    {
        int site=sim.FoodStoreNear(0,sim.State.Nations[0].Capital);
        var store=sim.GetPantry(0,site)!;
        // Cross the small-buffer boundary and include exact expiry ties.
        FoodKind[] foods=[FoodKind.Nuts,FoodKind.Bread,FoodKind.Provisions];
        for(int i=0;i<193;i++)sim.CreditFood(0,site,foods[i%3],.25f,(i%7+1)/8f,100+i,false);
        if(store.Lots.Count<129)throw new InvalidOperationException("Insufficient lots.");
        foreach(bool military in new[]{true,false})
        {
            var expected=store.Lots.Where(l=>FoodCatalog.Get(l.Kind).Edible)
                .OrderByDescending(l=>military && FoodCatalog.Get(l.Kind).Military).ThenBy(Remaining).Take(43)
                .Select(l=>l.Origin).ToArray();
            var actual=sim.PackFood(0,site,10.75f,military);
            if(!expected.SequenceEqual(actual.Select(l=>l.Origin)) || actual.Sum(l=>l.Amount)!=10.75f)
                throw new InvalidOperationException("Out-of-order food withdrawal.");
            sim.ChangeProjection(store,-10.75f);
        }
    }

    private static void VerifyFoodPolicies(Simulation sim)
    {
        var n=sim.State.Nations[0];
        var plan=sim.FoodPlan(0);
        var before=n.Stock.ToArray();
        float daily=sim.Population(0)*sim.Rules.Meal;
        foreach(var trade in Enum.GetValues<FoodTrade>())
        {
            plan.Trade=trade;
            float floor=trade switch { FoodTrade.Free=>0, FoodTrade.Protect=>daily*plan.ReserveDays,
                FoodTrade.ExportBan=>float.MaxValue,_=>daily*5 };
            if(sim.FoodFloor(0)!=floor)throw new InvalidOperationException($"Trade reserve failed for {trade}.");
        }
        var group=new WildGroup{Position=n.Capital,Count=24,Capacity=24,Species=WildSpecies.Deer};
        foreach(var mode in Enum.GetValues<HuntMode>())
        {
            plan.Hunting=mode;
            bool allowed=mode is not (HuntMode.Conservation or HuntMode.PredatorControl);
            int floor=mode switch { HuntMode.Sustainable=>8,HuntMode.Emergency or HuntMode.Balanced=>4,_=>0 };
            if(sim.OpenSeason(0,group,null,true)!=allowed||sim.SafeCount(0,group,null)!=floor)
                throw new InvalidOperationException($"Hunt policy {mode}");
        }
        plan.Hunting=HuntMode.Emergency;
        n.MealCoverage=.4f;
        if(sim.SafeCount(0,group,null)!=0)throw new InvalidOperationException("Emergency hunt blocked.");
        n.MealCoverage=1;
        group.Species=WildSpecies.CoastalFish;
        foreach(var mode in Enum.GetValues<FishMode>())
        {
            plan.Fishing=mode;
            int floor=mode switch { FishMode.Sustainable=>8,FishMode.Balanced=>4,FishMode.Aquaculture=>2,_=>0 };
            if(sim.SafeCount(0,group,null)!=floor || sim.OpenSeason(0,group,null,true)!=(mode!=FishMode.ProtectedWaters))
                throw new InvalidOperationException($"Fish policy {mode}");
        }
        if(!before.SequenceEqual(n.Stock))throw new InvalidOperationException("Changing policies changed stocks.");
    }

    internal static void VerifyPreviousFood(Balance rules,string folder)
    {
        foreach(bool local in new[]{false,true})
        foreach(bool ages in new[]{false,true})
        {
            var json=File.ReadAllText(Path.Combine(folder,$"old-{local}-{ages}.json"));
            var original=JsonSerializer.Deserialize<GameState>(json,Balance.Json)!;
            var game=Load(rules,json);
            string Describe(GameState s)=>JsonSerializer.Serialize(new{s.Food,s.Citizens,s.Companies,s.Buildings,s.Nations},Balance.Json);
            if(!game.HasFood || game.HasAges!=ages || game.HasLocalInventories!=local || Describe(original)!=Describe(game.State))
                throw new InvalidOperationException($"Version {original.Version} content changed on load. Local {local}, Ages {ages}.");
            var reload=Load(rules,game.Save());
            while(game.Day<23){game.Advance();reload.Advance();}
            if(Describe(game.State)!=Describe(reload.State))throw new InvalidOperationException("Replay diverged.");
            Console.WriteLine($"v{original.Version}, local {local}, Ages {ages}: day 21 load and day 23 replay matched.");
        }
    }
}
