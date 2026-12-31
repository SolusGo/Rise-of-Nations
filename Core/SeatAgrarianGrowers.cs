using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void Rice()
        {
            int water=R("water"),capacity=6+era;
            var bed=Site("bed");
            if(b==null)
            {
                if(R("sluice")==0)return;
                int rain=SeasonNow==Season.Spring?2:SeasonNow==Season.Summer?0:1;
                Move("water",rain,capacity);
                if(R("due")==0)return;
                int cost=R("lining")>0?1:2;
                if(bed!=null&&R("water")>=cost)
                {
                    Move("water",-cost);Add("flooded");
                    if(cost==1){Add("lining",-1);Add("saved");}
                    if(Plot(bed) is {} plot&&plot.Crop==FoodKind.Rice&&plot.Stage==CropStage.Grow)
                        plot.Progress=Math.Min(.98f,plot.Progress+.06f);
                }
                if(!Due)return;
                bool crop=bed!=null&&R("flooded")>=3&&Meals&&
                    (!sim.HasFood?Production>0:Plot(bed) is {Crop:FoodKind.Rice} rice&&rice.Workers>0);
                Outcome(crop,"Paddy rotation","A rice cycle received three flood days.","Too little water, output or rice labour.","cycles");return;
            }
            Show("Village paddy sluices",$"Reservoir {water}/{capacity} · paddy #{R("bed")} · flooded {R("flooded")}/3 · deadline {R("due")}\nFlood one field for four days at two water daily. Spring adds two, summer none, other seasons one. Keep one water in reserve for an 8% harvest bonus. Food campaigns need actual staffed rice.",
                "Water in every paddy",R("cycles")>=4,"Paddies went dry. Refill and reserve water.");
            Choice("sluice","Fit a paddy sluice","Consume four stone to establish a full reservoir.",3,10,
                ()=>{Pay(Resource.Stone,4);Set("sluice",1);Set("water",capacity);},R("sluice")>0||!Has(Resource.Stone,4)?"Already built or missing stone.":null);
            foreach(var farm in Sites().Where(x=>x.Kind==B.Farm).Take(10))
                Choice("flood"+farm.Id,"Flood farm #"+farm.Id,"Assign the next four days to this paddy. Active rice growth receives a daily boost.",0,
                    water>=5&&(!sim.HasFood||Plot(farm)?.Crop==FoodKind.Rice)?11:0,
                    ()=>{Set("lining",0);Set("lined",0);Set("bed",farm.Id);Set("flooded",0);Set("due",Day+4);},
                    R("due")>0||water==0||sim.HasFood&&Plot(farm)?.Crop!=FoodKind.Rice?"Need water and a free turn. Food campaigns require rice planted.":null);
            Choice("pump","Refill and repair channels","Consume two local timber. Add four water and clear six pressure.",1,Crisis||R("due")>0&&water<3?15:0,
                ()=>{Pay(Resource.Wood,2);Move("water",4,capacity);Risk(-6);},R("sluice")==0||water>=capacity&&!Crisis||!Has(Resource.Wood,2)?"Build a sluice, provide timber and leave room.":null);
            Choice("release","Release water to households","Reserve three units for domestic use. Gain two trust and clear three pressure.",0,0,
                ()=>{Move("water",-3);Risk(-3);Report("Domestic use","Households received priority.",2);},water<3?"Need three water.":null);
        }

        void Vineyard()
        {
            var region=Town();
            if(b==null)
            {
                if(R("due")==0)return;
                if(region!=null&&Meals&&Production>0&&Worker("grower")!=null)
                {
                    int grade=1+(SeasonNow==Season.Autumn?1:0)+(region.Speciality==SettlementSpeciality.Agriculture?1:0);
                    if(sim.CropWeather(region.Center)<.9f)grade--;
                    Move("quality",grade,20);
                }
                if(Due){Outcome(false,"Spoiled vintage","","A vintage missed its tasting window.","labels");Set("quality",0);}
                return;
            }
            var grower=Willing().OrderBy(c=>region==null?0:c.Position.DistanceTo(region.Center)).FirstOrDefault();
            Show("Regional appellations",$"{region?.Name??"Unassigned"} · speciality {region?.Speciality} · quality {R("quality")}/20 · expiry {R("due")} · labels {R("labels")}\nFood production, reliable meals and a willing grower increase quality. Autumn and agricultural regions each add a point. Poor weather reduces quality.",
                "Grand reserve",R("premium")>=2,"A vintage spoiled. Compost the batch and start again.");
            AgrarianTowns("region","Register a regional vineyard and its local speciality.",_=>Set("quality",0));
            Choice("press","Press the harvest",$"Use three food above reserve. Age the vintage for up to {7+era} days under {grower?.PersonalName}.",0,
                Production>0?10:0,()=>{Pay(Resource.Food,3);Set("blender",0);Set("grower",grower!.Id);Set("due",Day+7+era);Set("quality",0);},
                region==null||grower==null||R("due")>0||!Surplus(3)?"Requires a region, grower and surplus food.":null);
            Choice("tasting","Certify the vintage","At three quality certify a local label. At seven win a premium label and four regional loyalty. Both improve influence.",3,
                R("quality")>=7||R("due")<=Day+2?14:0,()=>{
                    if(R("quality")>=7){Add("premium");MandateLoyalty(region!,4);}
                    Outcome(true,"Regional label",region!.Name+" earned a label.","","labels");Thank(Worker("grower"));
                },region==null||Worker("grower")==null||R("due")==0||R("quality")<3?"Need a viable vintage at three quality.":null);
            Choice("compost","Compost the batch","Discard the vintage and clear six pressure.",1,Crisis?15:0,
                ()=>{Set("due",0);Set("quality",0);Risk(-6);},R("due")==0&&!Crisis?"No spoiled or active batch.":null);
        }

        void Estate()
        {
            var representative=Worker("representative");
            int size=R("size");
            if(b==null)
            {
                if(size==0)return;
                if(Sites().Where(x=>x.Kind==B.Farm).Take(size).Count()<size)
                {
                    Outcome(false,"Estate closure","","The leased acreage was no longer available.","leases");Set("size",0);return;
                }
                bool open=R("access")>0;
                Move("access",-1);
                if(representative==null||!Meals||!open)Risk(size);
                if(open&&representative!=null&&Meals&&Production>=size)Add("fair");
                if(!Due)return;
                bool kept=R("fair")>=4&&representative!=null&&!Crisis;
                if(kept)Thank(representative,4);
                Outcome(kept,"Estate review","Workers renewed the charter.","Access, output or working conditions fell short.","leases");
                Set("size",0);return;
            }
            var nominee=Willing().MinBy(c=>c.Wealth);
            var plots=Sites().Where(x=>x.Kind==B.Farm).Take(3).ToArray();
            Show("Estate access compact",$"Farms {plots.Length} · scale {size} · representative {representative?.PersonalName??"vacant"} · public access {R("access")} days · fair days {R("fair")}/4\nEach leased farm adds 5% harvest efficiency and slows housebuilding by 4%. Maintain public access, one food output per leased farm and worker consent over six days.",
                "A fair compact",R("leases")>=3&&R("stress")==0,"Workers have challenged the estate. Renew public access or surrender the lease.");
            Choice("charter","Renew the public charter",$"Name {nominee?.PersonalName} and guarantee local access for {4+era} days. Clear six pressure.",3,
                representative==null||Crisis||R("access")<=1&&size>0?15:0,
                ()=>{Set("representative",nominee!.Id);Set("access",4+era);Risk(-6);},nominee==null?"No consenting representative.":null);
            foreach(int scale in new[]{1,2,3})
                Choice("lease"+scale,"Lease "+scale+" farm plots","Commit this acreage to the compact. Ensure access throughout the lease.",scale,Production>=scale?9+scale:0,
                    ()=>{Set("size",scale);Set("fair",0);Set("due",Day+6);},
                    size!=0||representative==null||plots.Length<scale?"Need a charter, sufficient farms and no active lease.":null);
            Choice("relief","Provide worker meals","Distribute two surplus food, improve the representative’s happiness and clear four pressure.",0,
                representative?.Happiness<55?13:0,()=>{Pay(Resource.Food,2);Thank(representative,7);Risk(-4);},
                representative==null||!Surplus(2)?"Need a representative and a safe surplus.":null);
            Choice("surrender","Surrender the estate","Release all acreage, clear six pressure and lose three trust.",0,Crisis?14:0,
                ()=>{Set("size",0);Set("due",0);Risk(-6);Report("Estate surrender","Public access restored.",-3);},size==0&&!Crisis?"No lease or dispute.":null);
        }

        void Apiary()
        {
            var hive=Site("hive");
            int reach=18+era*4;
            if(b==null)
            {
                if(R("hive")==0)return;
                if(hive==null){Set("hive",0);Set("cover",0);Risk(6);return;}
                int farms=0;bool bees=false;
                foreach(var site in Sites())
                {
                    if(site.Position.DistanceTo(hive.Position)>reach)continue;
                    if(site.Kind==B.Farm)farms++;
                    if(Stock(site) is {Species:StockKind.Bees,Adults:>0})bees=true;
                }
                int cover=Math.Min(4,farms+(bees?1:0));
                Set("cover",Winter?0:cover);
                if(Winter||cover==0)
                {
                    if(R("feed")>0)Move("feed",-1);else Risk(2);
                }
                else if(Meals&&!Crisis)Move("nectar",cover);
                return;
            }
            Show("Pollination circuit",$"Apiary #{R("hive")} · radius {reach} · coverage {R("cover")}/4 · nectar {R("nectar")} · winter feed {R("feed")}\nEach nearby farm adds 3% harvest efficiency. Live bee herds extend coverage. One honey extraction per flowering season. Winter or missing flowers requires stored feed.",
                "Golden comb",R("honey")>=4,"The colonies lack forage. Refill feed or relocate.");
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.Farm or B.Pasture).Take(10))
                Choice(hive==null&&site.Kind==B.TownHall&&site.Position==n.Capital?"hives":"hive"+site.Id,"Set hives at "+site.Kind+" #"+site.Id,
                    "Use three timber to establish or relocate. Moving loses nectar.",4,hive==null?11:0,()=>{
                        Pay(Resource.Wood,3,site);Set("hive",site.Id);Set("nectar",0);Set("cover",0);
                    },site==hive||!Has(Resource.Wood,3,site)?"Needs a new site with three local timber.":null);
            Choice("feed","Store winter feed","Use two surplus food for six lean days. Clear eight pressure.",0,
                Crisis||(Winter||R("cover")==0)&&R("feed")==0?15:0,()=>{Pay(Resource.Food,2,hive);Set("feed",6);Risk(-8);},
                hive==null||!Surplus(2,4,hive)||R("feed")==6&&!Crisis?"Needs a hive and two surplus food nearby.":null);
            Choice("extract","Extract the comb",$"Turn three nectar into {2+era} honey and store the batch.",0,12,
                ()=>{if(Grow(hive,FoodKind.Honey,2+era)){Move("nectar",-3);Set("taken",SeasonIndex+1);Add("honey");Risk(-2);}},
                Winter||R("nectar")<3||R("taken")==SeasonIndex+1||hive==null||Space(hive)<2+era?"Needs a flowering season, nectar and storage room.":null);
        }

        void Machinery()
        {
            var farm=Site("farm");
            if(b==null)
            {
                if(R("due")==0)return;
                var assistant=Worker("assistant");
                if(farm==null||assistant==null||assistant.Fatigue>=65||assistant.Position.DistanceTo(farm.Position)>24+4*era||
                    !sim.SameShore(assistant.Position,farm.Position))assistant=null;
                if(Worker("operator")==null&&assistant!=null)
                {
                    Set("operator",assistant.Id);Set("assistant",0);Add("takeovers");assistant=null;
                    Report("Equipment rota","The relief operator inherited this shift.");
                }
                if(farm!=null&&Worker("operator")!=null&&Meals&&Production>0)Add("running");
                if(!Due)return;
                bool kept=R("running")>=2&&farm!=null&&Worker("operator")!=null;
                if(kept)Thank(Worker("operator"));
                Outcome(kept,"Equipment inspection","The cooperative returned the equipment on time.","Idle equipment failed inspection.","shifts");
                if(assistant!=null&&kept){assistant.Fatigue+=8;Add("overlaps");}
                Set("previous",R("farm"));Move("wear",assistant!=null&&kept?1:2,6);return;
            }
            var driver=Willing().MaxBy(c=>c.Worked);
            bool motor=era>=2&&sim.HasFood&&sim.KnowsFood(n.Id,9,"mechanised-farming");
            Show("Shared equipment calendar",$"Reservation mode {R("use")} · farm #{R("farm")} · service due {R("due")} · wear {R("wear")}/6 · shifts {R("shifts")}\nRotate access across farms. Complete two productive days with a willing operator. Mechanised farms can use real powered equipment. Other farms share hand tools.",
                "Equipment for all",R("shifts")>=4,"A shift failed. Repair the equipment and reopen the timetable.");
            Choice("calendar","Open the timetable","Use four nearby wood and schedule field preparation (+12% farm building).",3,R("use")==0?12:0,
                ()=>{Pay(Resource.Wood,4);Set("use",1);},R("use")>0||!Has(Resource.Wood,4)?"Already scheduled or missing four wood.":null);
            Choice("switch","Switch operating priority","Alternate field preparation and wagon haulage (+12% hauling).",0,0,
                ()=>Set("use",3-R("use")),R("use")==0||R("due")>0?"Needs a timetable and no active shift.":null);
            var farms=Sites().Where(x=>x.Kind==B.Farm).Take(10).ToArray();
            foreach(var site in farms)
            {
                bool engine=motor&&Plot(site)?.Mechanised==true;
                Resource material=engine?Resource.Fuel:Resource.Wood;
                Choice("shift"+site.Id,"Book farm #"+site.Id,$"Use one {material}. Reserve a {3+era}-day turn for {driver?.PersonalName}."+(engine?" Power this plot’s machinery.":""),0,Production>0?11:0,()=>{
                    Pay(material,1,site);Set("due",Day+3+era);Set("shared",0);Set("assistant",0);Set("operator",driver!.Id);Set("farm",site.Id);Set("running",0);
                    if(engine&&Plot(site) is {} plot)plot.MachineUntil=Math.Max(plot.MachineUntil,R("due"));
                },driver==null||R("use")==0||R("due")>0||R("wear")>=6||farms.Length>1&&site.Id==R("previous")||!Has(material,1,site)?
                    "Needs an available operator, serviceable equipment, local inputs and a different farm if possible.":null);
            }
            Choice("service","Service shared equipment","Consume two timber. Reset wear and clear six pressure.",1,Crisis||R("wear")>=6?15:0,
                ()=>{Pay(Resource.Wood,2);Set("wear",0);Risk(-6);},R("due")>0||R("wear")==0&&!Crisis||!Has(Resource.Wood,2)?"Needs idle, worn equipment and two timber.":null);
        }
    }
}
