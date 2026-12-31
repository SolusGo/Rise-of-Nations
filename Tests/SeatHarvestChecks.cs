namespace Sovereign.Core;

internal static class SeatHarvestChecks
{
    public static void Run(Balance rules)=>Simulation.CheckHarvest(rules);
}

public sealed partial class Simulation
{
    internal static void CheckHarvest(Balance rules)
    {
        RuralReplay(rules,301,"district",g=>{
            g.Next();g.Act("quota4");g.Deadline();g.Warning();g.Act("survey");g.Warning(false);
            g.Output(4);g.Next();g.Act("quota4");g.Next();
            float food=g.N.Amount(Resource.Food);
            g.N.MealCoverage=.8f;g.Need(g.Sim.DecideSeat(0,"sell")!=null,"Unsafe export.");
            g.N.MealCoverage=1;g.Act("sell");g.Need(g.R("quotas")==1&&g.N.Amount(Resource.Food)==food-4,"Export inventory mismatch.");
        });
        RuralReplay(rules,302,"mulch",g=>{
            var a=g.Build(BuildingKind.Farm);var b=g.Build(BuildingKind.Farm,12,10);
            g.Next();g.Act("patch"+a.Id);g.Next(6);g.Warning();g.Act("mulch");g.Warning(false);
            g.Next();g.Act("patch"+b.Id);g.Output(2);g.Next();
            g.Need(g.R("guilds")==1&&g.R("soil")>0,"Companion crops failed.");
        });
        RuralReplay(rules,303,"archive",g=>{
            var farm=g.Build(BuildingKind.Farm);farm.CropStock=0;
            g.Next();g.Act("save1");g.Next();g.Act("watch"+farm.Id);g.Next();
            g.Need(g.Sim.DecideSeat(0,"restore1")!=null,"Healthy farm accepted recovery.");
            g.N.MealCoverage=.6f;g.Next(3);g.Warning();g.Act("restore1");g.Warning(false);
            g.Need(farm.CropStock>0&&g.R("seeds")==0&&g.R("recoveries")==1,"Seed did not restore a failed farm.");
        });
        RuralReplay(rules,304,"market",g=>{
            var pen=g.Build(BuildingKind.Pasture);pen.CropStock=20;
            g.Next();g.Act("pen"+pen.Id);g.Next(3);g.Warning();g.Act("fodder");g.Warning(false);g.Next();g.Act("sell");
            g.Need(pen.CropStock==16&&g.R("sales")==1,"Pasture stock not removed.");
        });
        RuralReplay(rules,305,"rights",g=>{
            var a=g.Build(BuildingKind.Farm);var b=g.Build(BuildingKind.Farm,-12);g.Next();g.Act("link"+a.Id);
            g.Next();g.Act("link"+b.Id);g.Next();int first=g.R("turn");g.Next();
            g.Need(g.R("turns")==3&&g.R("turn")!=first,"Water access did not alternate.");
            g.Next(9);g.Warning();g.Act("dredge");g.Warning(false);
        });
        RuralReplay(rules,306,"glaze",g=>{
            g.Next();g.Act("bed1");g.Next(3);g.Warning();g.Act("stoke");g.Warning(false);
            float old=g.N.Amount(Resource.Food);g.Next(4);g.Need(g.R("batches")==1&&g.N.Amount(Resource.Food)==old+7,"Heated crop not harvested.");
        });
        RuralReplay(rules,307,"contour",g=>{
            var p=Enumerable.Range(1,48).Select(k=>g.N.Capital+Point.Polar(k*.61f,12+k*.35f))
                .Where(p=>g.Sim.Terrain.Walkable(p)).MaxBy(g.Sim.Terrain.Slope);
            var site=g.Sim.AddBuilding(0,BuildingKind.Farm,p,1);g.Next();g.Act("terrace"+site.Id);
            g.Deadline();g.Need(g.R("terraces")==1&&g.R("wall")==10,"Terrace commission failed.");
            g.Next(10);g.Warning();g.Act("repair");g.Warning(false);
        });
        RuralReplay(rules,308,"cellar",g=>{
            g.Next();g.Act("spawn");
            var gardener=g.Sim.State.Citizens[g.R("gardener")];gardener.Happiness=20;
            g.Deadline();g.Warning();g.Act("sterilise");g.Warning(false);gardener.Happiness=70;
            g.Next();g.Act("spawn");g.Next(2);g.Act("mist");g.Deadline();
            g.Need(g.R("flushes")==1,"Cellar humidity schedule failed.");
        });
        RuralReplay(rules,309,"elder",g=>{
            g.Next();g.Act("teach");g.Deadline();g.Warning();g.Act("reopen");g.Warning(false);
            g.Output(2);g.Next();g.Act("teach");int pupil=g.R("student");g.Deadline();g.Act("succeed");
            g.Need(g.R("graduates")==1&&g.R("master")==pupil,"Teaching rights not transferred.");
        });
        RuralReplay(rules,310,"invite",g=>{
            g.Output(2);g.N.Consumption[0]=3;g.Deadline();g.Warning();g.Act("apology");g.Warning(false);
            g.Next();g.Act("invite");g.Output(7);g.Next();float food=g.N.Amount(Resource.Food);g.Act("feast3");
            g.Need(g.R("feasts")==1&&g.N.Amount(Resource.Food)==food-3,"Feast supply mismatch.");
            g.Next();g.Need(g.Sim.DecideSeat(0,"invite")!=null,"Duplicate seasonal celebration.");
        });
        var seed=new RuralTrial(RuralStart(rules,303,true,true));
        seed.Act("archive");seed.Next();
        var hall=seed.Sim.State.Buildings.Values.First(x=>x.Kind==BuildingKind.TownHall&&x.Nation==0);
        float seeds=seed.Sim.FoodStock(0,hall.Id,FoodKind.Seeds);seed.Act("save2");
        seed.Need(seed.Sim.FoodStock(0,hall.Id,FoodKind.Seeds)==seeds-1,"Unbacked seed archive.");
        var farm=seed.Build(BuildingKind.Farm);seed.Next();seed.Act("watch"+farm.Id);
        var plot=seed.Sim.Food.Fields[farm.Id];plot.Soil=.2f;
        seed.Next();seed.Act("restore2");seed.Need(plot.SavedSeeds==1&&plot.Soil>.33f,"Physical recovery failed.");
        var market=new RuralTrial(RuralStart(rules,304,true,true));market.Act("market");
        var pasture=market.Build(BuildingKind.Pasture);var herd=market.Sim.Food.Herds[pasture.Id];
        herd.Adults=4;herd.Limit=3;herd.Goal=HerdGoal.Sell;market.Next();market.Act("pen"+pasture.Id);market.Next();market.Act("fodder");
        market.Next();market.Act("sell");market.Next();market.Need(herd.Adults==3&&market.Sim.DecideSeat(0,"sell")!=null,"Breeding floor ignored.");
        foreach(int age in new[]{1,5,9,11,14})
        {
            var t=new RuralTrial(RuralStart(rules,306,age:age));t.Act("glaze");t.Next();t.Act("stoke");t.Next();t.Act("bed2");
            float food=t.N.Amount(Resource.Food);t.Next(4);
            t.Need(t.N.Amount(Resource.Food)==food+5+t.Sim.MandateEra(t.N),"Age-specific greenhouse yield.");
        }
        var invalid=RuralStart(rules,303).State.Nations[0].Seat;invalid.Set("seeds",8);
        bool rejected=false;try{SeatHarvestRules.Validate(invalid);}catch(InvalidDataException){rejected=true;}
        if(!rejected)throw new InvalidOperationException("Invalid seed mask accepted.");
        CheckHarvestReserves(rules);
        Console.WriteLine("Harvest 301–310 · quotas, seed losses, herd protection, water, local production, celebrations, five Age tiers, save replay.");
    }

    private static void CheckHarvestReserves(Balance rules)
    {
        RuralReplay(rules,301,"district",g=>{
            g.Output(4);g.Next();g.Act("quota4");g.Next();
            var guest=g.Sim.Trials(g.N).First();guest.Hunger=30;
            float food=g.N.Amount(Resource.Food);g.Act("divert");g.Next();
            g.Need(guest.Hunger==18 && g.N.Amount(Resource.Food)==food-1 && g.Sim.DecideSeat(0,"sell")!=null,"Export pledge spent twice.");
        });
        RuralReplay(rules,302,"mulch",g=>{
            var a=g.Build(BuildingKind.Farm);var b=g.Build(BuildingKind.Farm,12,10);
            g.Next();g.Act("patch"+a.Id);g.Next();g.Act("patch"+b.Id);g.Output(2);g.Next();
            g.Act("strips");g.Next(3);g.Need(g.R("lessons")==1,"Lost companion demonstration.");
        });
        RuralReplay(rules,303,"archive",g=>{
            var farm=g.Build(BuildingKind.Farm);
            g.Next();g.Act("save1");g.Next();g.Act("watch"+farm.Id);g.Output(1);g.Next();g.Act("offsite");
            g.Need(g.R("seeds")==0,"Sample duplicated.");g.Output(0);g.N.MealCoverage=.5f;g.Next(2);
            g.Need(g.R("seeds")==1 && g.R("backup")==0 && g.R("returns")==1,"Seed recall failed.");
        });
        RuralReplay(rules,304,"market",g=>{
            var pen=g.Build(BuildingKind.Pasture);pen.CropStock=20;
            g.Next();g.Act("pen"+pen.Id);g.Next();g.Act("fodder");g.Next();g.Act("protect");g.Next(3);
            g.Need(g.R("protectedHerds")==1 && pen.CropStock==20,"Feed guarantee failed.");
        });
        RuralReplay(rules,305,"rights",g=>{
            var a=g.Build(BuildingKind.Farm);var b=g.Build(BuildingKind.Farm,-12);
            g.Next();g.Act("link"+a.Id);g.Next();g.Act("link"+b.Id);g.Next();int silt=g.R("silt");
            g.Act("gatehouse");g.Next(3);g.Need(g.R("savedTurns")==1 && g.R("silt")==silt,"No gate protection.");
        });
        foreach(int age in new[]{1,5,9,11,14})
        {
            var g=new RuralTrial(RuralStart(rules,306,age:age));g.Act("glaze");g.Next();g.Act("insulate");
            var z=new RuralTrial(Load(rules,g.Sim.Save()));
            foreach(var t in new[]{g,z})
            {
                int days=3+t.Sim.MandateEra(t.N);t.Need(t.R("insulated")==days,"Age mismatch.");
                int bound=32;do{t.Next();}while(t.Sim.CurrentSeason!=Season.Winter && --bound>0);
                t.Act("stoke");t.Next();t.Act("bed1");t.Next();
                t.Need(t.R("savedHeat")==1 && t.R("heat")==5 && t.R("insulated")==days-1,"Winter insulation mismatch.");
            }
        }
        RuralReplay(rules,307,"contour",g=>{
            var p=Enumerable.Range(1,48).Select(k=>g.N.Capital+Point.Polar(k*.61f,12+k*.35f))
                .Where(p=>g.Sim.Terrain.Walkable(p)).MaxBy(g.Sim.Terrain.Slope);
            var site=g.Sim.AddBuilding(0,BuildingKind.Farm,p,1);g.Next();g.Act("terrace"+site.Id);g.Deadline();
            g.Act("drain");g.Next(2);g.Need(g.R("wall")==10 && g.R("wear")>=2,"Drainage failed to prevent wear.");
        });
        RuralReplay(rules,308,"cellar",g=>{
            g.Next();g.Act("spawn");g.Next();g.Act("vent");g.Deadline();
            g.Need(g.R("flushes")==1 && g.R("screen")==0,"Screens did not regulate the crop.");
        });
        RuralReplay(rules,309,"elder",g=>{
            g.Build(BuildingKind.Farm);g.Build(BuildingKind.Farm,-12);g.Output(2);
            g.Next();g.Act("teach");g.Deadline();g.Act("visit");g.Next(2);g.Need(g.R("visits")==1,"Tutor visit failed.");
        });
        RuralReplay(rules,310,"invite",g=>{
            g.Output(8);g.N.Consumption[0]=2;g.Next();
            foreach(var person in g.Sim.Trials(g.N))person.Hunger=15;
            float food=g.N.Amount(Resource.Food);g.Act("baskets");
            g.Need(g.R("surplus")==4 && g.R("baskets")==2 && g.N.Amount(Resource.Food)==food-2,"Gift surplus duplicated.");
        });
    }
}
