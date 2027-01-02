using B=Sovereign.Core.BuildingKind;
using F=Sovereign.Core.FoodKind;
namespace Sovereign.Core;

internal static class SeatCulinaryChecks
{
    public static void Run(Balance rules)=>Simulation.CheckCulinary(rules);
}

public sealed partial class Simulation
{
    internal static void CheckCulinary(Balance rules)
    {
        RestaurantFollowup(rules);CulinaryFollowup(rules);
        RuralReplay(rules,442,"town",g=>{
            g.Next();g.Act("roster");g.N.MealCoverage=.2f;g.Deadline();g.Warning();g.Act("review");g.Warning(false);
            g.N.MealCoverage=1;g.Next();g.Act("roster");
            float food=g.N.Amount(Resource.Food);g.Next();g.Act("loaf2");g.Next();
            g.Need(g.R("batches")==1&&g.R("styles")==2&&g.N.Amount(Resource.Food)==food-2,"District honey bread schedule failed.");
        });
        RuralReplay(rules,443,"local",g=>{
            g.Next();g.Act("roast");g.Deadline();g.Warning();g.Act("clean");g.Warning(false);
            g.Next();g.Act("roast");g.Next();g.Act("darken");g.Next();g.Act("cafe");
            g.Need(g.R("cafes")==1&&g.R("regulars")==1&&g.R("roast")==2,"No medium roast café.");
        });
        RuralReplay(rules,444,"class",g=>{
            g.Deadline();g.Warning();g.Act("retry");g.Warning(false);g.Next();g.Act("class");
            g.Next();g.Need(g.Sim.DecideSeat(0,"dish0")!=null,"Apprentice skipped tuition.");
            g.Next();g.Act("dish0");g.Next();g.Act("dish0");
            g.Need(g.R("tables")==1&&g.R("recipes")==1&&g.R("book")==1,"Recipe unlock or repeat service incorrect.");
        });
        RuralReplay(rules,445,"round",g=>{
            g.Next();g.Act("collect");g.Deadline();g.Warning();g.Act("wash");g.Warning(false);
            g.Next();g.Act("round");g.Next();g.Act("collect");g.Next();g.Act("cheese");
            g.Need(g.R("dairies")==1&&g.R("cheese")==1&&g.R("milk")==0,"Unprocessed milk remained.");
        });
        RuralReplay(rules,446,"rights",g=>{
            var dock=g.Build(B.Dock);g.Output(0);g.Next();g.Act("port"+dock.Id);g.Deadline();g.Warning();
            g.Act("close");g.Warning(false);g.Next();
            g.Need(g.Sim.DecideSeat(0,"port"+dock.Id)!=null,"Ignored fishing closure.");
            g.Next(2);g.Output(2);g.Act("port"+dock.Id);g.Deadline();
            g.Need(g.R("hauls")==1&&g.R("landed")>0,"The port missed a productive fishing licence.");
        });
        RuralReplay(rules,447,"guild",g=>{
            var buyer=new Treaty{Id=5000,Kind=TreatyKind.GrainSupply,Proposer=1,Receiver=0,Tribute=3,Expires=100};
            g.Sim.State.Treaties.Add(buyer.Id,buyer);g.Next();g.Act("route5000");
            buyer.LastDeliveryDay=g.Sim.Day;buyer.GrainDelivered=3;
            g.Deadline();g.Warning();g.Need(g.R("routes")==0,"An earlier shipment was counted.");
            g.Act("inspect");g.Warning(false);g.Next();g.Act("route5000");
            g.Next();buyer.LastDeliveryDay=g.Sim.Day;buyer.GrainDelivered+=3;g.Next();
            g.Need(g.R("routes")==1&&g.R("exports")==1,"A new paid delivery was missed.");
        });
        RuralReplay(rules,448,"town",g=>{
            g.Next();g.First("house");g.Next();g.Act("tea");g.N.MealCoverage=.45f;
            g.Deadline();g.Warning();g.Act("invite");g.Warning(false);g.N.MealCoverage=1;
            g.Next();g.Act("tea");g.Next();g.Act("tea");g.Next();
            g.Need(g.R("sessions")==2&&g.R("taste"+g.R("town")%4)==1,"Repeat gatherings did not affect district taste.");
        });
        RuralReplay(rules,449,"press",g=>{
            g.Next();g.Output(0);g.Need(g.Sim.DecideSeat(0,"harvest")!=null,"Vintage pressed without harvest.");
            g.Output(3);g.Act("harvest");g.Deadline();g.Warning();g.Act("clean");g.Warning(false);
            g.Next();g.Act("harvest");g.Next();g.Act("seal");g.Next(8);g.Act("release");
            g.Need(g.R("vintages")==1&&g.R("reserves")==1,"Long-term storage did not improve the cellar lot.");
        });
        RuralReplay(rules,450,"manual",g=>{
            g.Next();g.Act("pack");g.Deadline();g.Warning();g.Act("reset");g.Warning(false);
            g.Next();g.Act("pack");g.Next();g.Act("serve");g.Need(g.R("orders")==1&&g.R("streak")==1,"Counter order failed.");
            g.Next();g.Act("switch");g.Need(g.R("streak")==0,"Recipe change preserved the chain.");
        });
        RuralReplay(rules,451,"menu",g=>{
            g.Next();g.Act("plate1");g.Warning();g.Next();g.Act("retrain");g.Warning(false);g.Next();g.Act("menu");
            g.Next(4);g.Act("plate1");g.Need(g.R("stars")==1&&g.R("rating")>=7,"Chef did not recover from a bad review.");
        });
        RuralReplay(rules,452,"permit",g=>{
            var empty=g.Build(B.School,40);g.Next();g.Act("pitch"+empty.Id);g.Deadline();g.Warning();g.Act("permit");g.Warning(false);
            var busy=g.Sim.State.Buildings.Values.First(x=>x.Nation==0&&x.Kind==B.TownHall);
            g.Next();g.Act("pitch"+empty.Id);g.Next();g.Act("pitch"+busy.Id);g.Next();
            g.Need(g.R("stalls")==1&&g.R("previous")==busy.Id,"Relocation did not follow demand.");
        });
        RuralReplay(rules,453,"kitchen",g=>{
            var point=Enumerable.Range(0,80).Select(i=>g.N.Capital+Point.Polar(i*2.4f,18+i%10))
                .First(x=>g.Sim.Terrain.Walkable(x)&&g.Sim.Terrain.Slope(x)<.34f&&g.Sim.Navigation.Route(g.N.Capital,x).Count>0);
            var stop=g.Sim.AddBuilding(0,B.School,point,1);
            g.Next();g.Act("stop"+stop.Id);g.Deadline();g.Warning();g.Act("recall");g.Warning(false);
            g.Next();g.Act("stop"+stop.Id);var c=g.Sim.State.Citizens[g.R("carrier")];
            g.Need(g.R("appointed")==1&&c.CartInUse,"Driver did not depart.");
            var visitor=g.Sim.Trials(g.N).First(x=>x.Id!=c.Id);visitor.Position=stop.Position;
            for(int i=0;i<300&&c.Moving;i++)g.Sim.Move(c,g.Sim.Step);
            g.Next();g.Need(g.R("stops")==1&&g.R("served")>0&&!c.CartInUse&&g.R("appointed")==0,"The kitchen failed to arrive or to release its driver.");
        });

        var milk=new RuralTrial(RuralStart(rules,445,food:true,local:true));
        var hall=milk.Sim.State.Buildings.Values.First(x=>x.Nation==0&&x.Kind==B.TownHall);
        milk.Act("round");milk.Next();
        milk.Need(milk.Sim.DecideSeat(0,"collect")!=null,"Substituted pantry food for missing milk.");
        milk.Need(milk.Sim.PutFood(0,hall.Id,F.Milk,3)==3,"Missing fixture milk.");
        milk.Act("collect");milk.Next();milk.Act("butter");
        milk.Need(milk.Sim.FoodStock(0,hall.Id,F.Milk)==0&&milk.Sim.FoodStock(0,hall.Id,F.Butter)==2,"Milk was duplicated or lost.");

        var dairy=new RuralTrial(RuralStart(rules,445,food:true));
        var pen=dairy.Sim.CommerceFixtureSite(B.Pasture,staff:true);
        dairy.Sim.RefreshHoldings();
        var herd=dairy.Sim.Food.Herds[pen.Id];
        herd.Adults=2;herd.Trough=true;herd.Species=StockKind.Chickens;
        dairy.Need(dairy.Sim.DecideSeat(0,"stalls")!=null,"Poultry supplied a dairy.");
        herd.Species=StockKind.Goats;
        var plain=new RuralTrial(Load(rules,dairy.Sim.Save()));
        float wood=dairy.N.Amount(Resource.Wood);
        var workshop=new RuralTrial(Load(rules,dairy.Sim.Save()));
        workshop.N.SetTreasury(0);
        workshop.Act("joinery");
        workshop.Need(workshop.N.Amount(Resource.Wood)==wood-8 && workshop.N.Treasury==0 &&
            workshop.R("milkPen")==pen.Id && workshop.R("installations")==1,"Carpenters did not pay for stall fittings.");
        workshop=new RuralTrial(Load(rules,workshop.Sim.Save()));workshop.Next();
        workshop.Need(workshop.Sim.DecideSeat(0,"joinery")!=null && workshop.Sim.DecideSeat(0,"stalls")!=null &&
            workshop.R("installations")==1,"Duplicate fittings after reload.");
        dairy.Act("stalls");
        dairy.Need(dairy.N.Amount(Resource.Wood)==wood-3 && dairy.R("milkPen")==pen.Id,"Unfunded dairy stalls.");
        var fitted=new RuralTrial(Load(rules,dairy.Sim.Save()));
        fitted.Need(plain.Sim.StockSearchRange(plain.Sim.State.Buildings[pen.Id],StockKind.Goats)==65 &&
            fitted.Sim.StockSearchRange(fitted.Sim.State.Buildings[pen.Id],StockKind.Goats)==100 &&
            fitted.Sim.StockSearchRange(fitted.Sim.State.Buildings[pen.Id],StockKind.Chickens)==65,
            "The longer search must require a fitted dairy and eligible stock after reload.");
        var survey=new RuralTrial(Load(rules,dairy.Sim.Save()));
        survey.Next();
        var field=survey.Sim.State.Buildings[pen.Id];
        var empty=survey.Sim.Food.Herds[pen.Id];
        empty.Adults=empty.Young=empty.Taming=empty.Guide=0;empty.Products.Clear();empty.Capture=true;
        bool VisibleHerd()=>Enum.GetValues<StockKind>().Any(t=>Dairy(t) && survey.Sim.StockInReach(field,t));
        float lumber=survey.N.Amount(Resource.Wood);
        if(VisibleHerd())
        {
            survey.Need(survey.Sim.DecideSeat(0,"scout-herd")!=null && survey.N.Amount(Resource.Wood)==lumber,
                "Unnecessary survey charged for an animal in normal range.");
            // Leave one animal per nearby group. A herder cannot take the last breeding animal.
            foreach(var group in survey.Sim.NearbyWild(field.Position,100))
                if(group.Plant==null && group.Count>1)group.Count=1;
        }
        survey.Need(!VisibleHerd(),"A local animal is still available.");
        survey.Act("scout-herd");
        survey.Need(survey.N.Amount(Resource.Wood)==lumber-6 && empty.Count==0 &&
            survey.Sim.StockSearchRange(field,StockKind.Goats)==160 &&
            survey.Sim.StockSearchRange(field,StockKind.Chickens)==65,"Survey created livestock or widened other captures.");
        var savedSurvey=new RuralTrial(Load(rules,survey.Sim.Save()));
        savedSurvey.Next();
        savedSurvey.Need(savedSurvey.R("survey")==23 && savedSurvey.Sim.DecideSeat(0,"scout-herd")!=null,
            "Survey lost time or renewed twice after reload.");
        Console.WriteLine("Dairy survey paid from timber, timed and reloaded.");
        static float Yield(RuralTrial trial,int id)
        {
            var game=trial.Sim;var stock=game.Food.Herds[id];
            game.TendHerd(game.State.Buildings[id],stock);
            return stock.Products.GetValueOrDefault(F.Milk);
        }
        float standard=Yield(plain,pen.Id),improved=Yield(fitted,pen.Id);
        dairy.Need(standard>0 && Math.Abs(improved-standard*1.25f)<.0001f,"Wrong dairy output after reload.");
        fitted.Next();
        fitted.Need(fitted.Sim.DecideSeat(0,"stalls")!=null,"Duplicated the milking stalls.");

        foreach(bool local in new[]{false,true})
        {
            var route=new RuralTrial(RuralStart(rules,445,food:true,local:local));
            var sim=route.Sim;
            var pasture=sim.CommerceFixtureSite(B.Pasture,staff:true);
            sim.RefreshHoldings();
            var stock=sim.Food.Herds[pasture.Id];
            stock.Species=StockKind.Goats;stock.Adults=2;stock.Trough=true;
            stock.Products[F.Honey]=1;stock.Products[F.Milk]=3;pasture.CropStock=4;
            foreach(var c in sim.Trials(route.N)){c.Happiness=80;c.Hunger=0;}
            route.Need(sim.HarvestLot(pasture,4)==1 && sim.DecideSeat(0,"milk-route")!=null,"Unbooked herd gave priority.");
            route.Act("stalls");route.Next();
            if(local)
            {
                var cart=new RuralTrial(Load(rules,route.Sim.Save()));
                cart.N.SetTreasury(0);
                float logs=cart.N.Amount(Resource.Wood);
                cart.Act("milk-cart");
                cart.Need(cart.N.Amount(Resource.Wood)==logs-8 && cart.N.Treasury==0 &&
                    cart.R("routePen")==pasture.Id && cart.R("rounds")==1 && cart.R("milk")==0,
                    "The first collection cart must use local timber and wait for delivery.");
                var reload=new RuralTrial(Load(rules,cart.Sim.Save()));reload.Next();
                reload.Need(reload.R("rounds")==1 && reload.Sim.DecideSeat(0,"milk-cart")!=null &&
                    reload.Sim.DecideSeat(0,"milk-route")!=null,"Overlapping collection rounds after reload.");
                reload.Deadline();reload.Next();
                var retry=new RuralTrial(Load(rules,reload.Sim.Save()));
                float remaining=retry.N.Amount(Resource.Wood);
                retry.Act("milk-cart");
                retry.Need(retry.R("carts")==1 && retry.R("cartRetries")==1 && retry.R("rounds")==2 &&
                    retry.R("cartPen")==pasture.Id && retry.R("milk")==0 && retry.N.Amount(Resource.Wood)==remaining,
                    "An expired delivery lost its cart, produced milk or charged for construction twice.");
            }
            route.Act("milk-route");route.Next();
            int destination=sim.FieldStore(pasture);
            route.Need(route.R("store")==destination && sim.HarvestLot(pasture,4)==3 &&
                sim.DecideSeat(0,"collect")!=null,"Milk appeared before delivery.");
            var expired=new RuralTrial(Load(rules,sim.Save()));
            expired.Deadline();
            expired.Need(expired.R("routePen")==0 && expired.Sim.HarvestLot(expired.Sim.State.Buildings[pasture.Id],4)==1,
                "Expired order still took priority.");
            var porter=sim.Trials(route.N).First(c=>c.Id!=route.R("agent"));
            sim.LoadHarvest(porter,pasture,3);
            route.Need(porter.FoodLoad==F.Milk && pasture.CropStock==1 && stock.Products[F.Honey]==1 &&
                sim.DecideSeat(0,"collect")!=null,"Loading diverted another product or credited undelivered milk.");
            if(local)
            {
                porter.Cargo=3;
                route.Need(sim.DepositHarvest(porter,sim.State.Buildings[destination],porter.Cargo)==3,"Milk not deposited.");
                porter.Cargo=0;
            }
            else route.Need(sim.PutFood(0,0,F.Milk,3)==3,"National milk delivery failed.");
            porter.FoodLoad=null;porter.FoodFreshness=0;
            var branch=new RuralTrial(Load(rules,sim.Save()));
            foreach(var run in new[]{route,branch})
            {
                run.Act("collect");run.Next();
                if(local)
                {
                    var spoiling=new RuralTrial(Load(rules,run.Sim.Save()));
                    spoiling.S.Set("fresh",2);
                    var inspector=spoiling.Sim;
                    string start=inspector.Save();
                    var notice=inspector.NationalBulletins().Single(x=>x.Title=="Cooperative milk round");
                    spoiling.Need(notice.Urgent && notice.Deadline==inspector.Day &&
                        notice.Detail.Contains("butter") && inspector.Save()==start,
                        "Churn warning changed the game or hid the last usable day.");
                    spoiling.Need(inspector.DecisionAdvice(0,inspector.SeatOptions(0)).Action=="Make butter",
                        "Fresh milk was wrapped when the collector could finish the batch.");
                }
                run.Act("butter");
                run.Need(run.R("dairies")==1 && run.R("routePen")==0 && run.R("routed")==1 &&
                    run.Sim.FoodStock(0,destination,F.Butter)>=2,"Delivery did not reach the original churn.");
            }
            route.Need(route.Sim.Save()==branch.Sim.Save(),"Milk delivery diverged after reloading.");
            if(local)
            {
                var fieldBatch=new RuralTrial(Load(rules,route.Sim.Save()));
                fieldBatch.Next();
                var dairyGame=fieldBatch.Sim;
                var fieldPen=dairyGame.State.Buildings[pasture.Id];
                var dairyHerd=dairyGame.Food.Herds[fieldPen.Id];
                dairyHerd.Products[F.Milk]=3;
                fieldPen.CropStock=dairyHerd.Products.Values.Sum();
                dairyHerd.Workers=0;
                fieldBatch.Need(dairyGame.DecideSeat(0,"pasture-butter")!=null,"An unattended pen churned butter.");
                dairyHerd.Workers=1;
                float stores=fieldBatch.N.Amount(Resource.Food);
                fieldBatch.Act("pasture-butter");
                fieldBatch.Need(fieldBatch.R("fieldButter")==1 && fieldBatch.R("butter")==2 &&
                    fieldBatch.R("dairies")==2 && fieldBatch.R("routed")==1 &&
                    fieldBatch.N.Amount(Resource.Food)==stores && fieldPen.CropStock==3 &&
                    dairyHerd.Products[F.Butter]==2 && !dairyHerd.Products.ContainsKey(F.Milk) &&
                    dairyHerd.Products[F.Honey]==1,"Field churning duplicated food, lost another lot or faked delivery.");
                var reloaded=new RuralTrial(Load(rules,dairyGame.Save()));
                var savedPen=reloaded.Sim.State.Buildings[fieldPen.Id];
                reloaded.Need(reloaded.R("fieldButter")==1 && savedPen.CropStock==3 &&
                    reloaded.Sim.HarvestLot(savedPen,4)==2,"A butter shipment lost its place after reload.");
                var carrier=reloaded.Sim.Trials(reloaded.N).First();
                reloaded.Sim.LoadHarvest(carrier,savedPen,2);
                reloaded.Need(carrier.FoodLoad==F.Butter && savedPen.CropStock==1,"A carrier lost the butter shipment.");
                reloaded.S.Set("fieldButter",3);
                bool invalid=false;
                try{reloaded.Validate();}catch(InvalidDataException){invalid=true;}
                reloaded.Need(invalid,"Accepted more field batches than butter.");
            }
            branch.S.Set("routed",2);
            bool refused=false;
            try{branch.Validate();}catch(InvalidDataException){refused=true;}
            route.Need(refused,"Accepted an extra milk round.");
        }
        var fish=new RuralTrial(RuralStart(rules,446,food:true));fish.Act("rights");fish.Next();
        var shoal=new WildGroup{Id=fish.Sim.Food.Wildlife.Count+1,Species=WildSpecies.LakeFish,Capacity=24,Count=10,
            Region=WildRegion.Lake,Position=fish.N.Capital,Home=fish.N.Capital};
        fish.Sim.Food.Wildlife.Add(shoal);fish.Sim.IndexWild();
        fish.Act("licence"+shoal.Id);
        fish.Need(fish.Sim.WildAllowance(0,shoal)==1,"Licence did not constrain real fishing.");
        fish.Sim.HarvestWild(0,shoal,1);
        fish.Need(fish.Sim.WildAllowance(0,shoal)==0&&fish.R("landed")==1&&shoal.Count==9,"Catch not recorded.");
        fish.Next();fish.Need(fish.Sim.WildAllowance(0,shoal)==1,"Daily quota did not reset.");
        fish.Sim.HarvestWild(0,shoal,1);fish.Next();fish.Need(fish.Sim.WildAllowance(0,shoal)==0,"Conservation floor breached.");
        fish.Deadline();fish.Need(fish.R("hauls")==1,"Completed sustainable catch was not credited.");
    }
}
