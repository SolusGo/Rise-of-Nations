using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void Greenhouse()
        {
            var glass=Site("frame");
            int heat=R("heat"),need=Winter&&R("insulated")==0?2:1;
            if(b==null)
            {
                if(R("frame")==0)return;
                if(glass==null){Set("frame",0);Set("crop",0);Set("heat",0);Set("insulated",0);Risk(6);return;}
                if(R("crop")==0)return;
                if(heat<need||Worker("tender")==null){Risk(2);return;}
                Move("heat",-need,16);
                if(Winter&&R("insulated")>0){Add("insulated",-1);Add("savedHeat");}
                Move("growth",1,5);
                if(R("growth")<4)return;
                int size=5+era;
                if(Grow(glass,R("crop")==1?FoodKind.Vegetables:FoodKind.Roots,size))
                {
                    Thank(Worker("tender"));Add("batches");Set("crop",0);Set("growth",0);Risk(-4);
                    Report("Glasshouse harvest",$"{size} food entered the nearest store.",2);
                }
                else Risk(2);
                return;
            }
            var tender=Willing().FirstOrDefault();
            var hall=Sites().FirstOrDefault(x=>x.Kind==B.TownHall);
            Show("Heated growing house",$"Frame #{R("frame")} · heat {heat}/16 · use {need} daily · crop progress {R("growth")}/4 · batches {R("batches")}\nBuild with local timber and stone. Heat for four days to supply {5+era} fresh produce. Winter doubles fuel demand. A consenting tender and space in stores are required.",
                "A winter garden",R("batches")>=4,"Low heat, a vacant post or full stores disrupted growth. Refill or replace the tender.");
            Choice("glaze","Glaze a growing frame","Build a protected plot at the hall with six timber and four stone.",4,12,
                ()=>{Pay(Resource.Wood,6,hall);Pay(Resource.Stone,4,hall);Set("frame",hall!.Id);},
                hall==null||glass!=null||!Has(Resource.Wood,6,hall)||!Has(Resource.Stone,4,hall)?"Needs a hall, six local wood and four stone.":null);
            foreach(bool fuel in new[]{false,true})
            {
                Resource input=fuel?Resource.Fuel:Resource.Wood;
                int units=fuel?1:4,credit=fuel?12:6;
                Choice(fuel?"fuel":"stoke",fuel?"Run furnace":"Stoke the stove",$"Use {units} {input} for {credit} heat. Clear six pressure.",0,
                    heat<need*4||Crisis?fuel?15:14:0,()=>{Pay(input,units,glass);Move("heat",credit,16);Risk(-6);},
                    glass==null||fuel&&era<2||!Has(input,units,glass)||heat>=16?"Needs a frame and local fuel. Furnaces start in industrial production.":null);
            }
            foreach(int crop in new[]{1,2})
                Choice("bed"+crop,crop==1?"Plant vegetables":"Plant roots","Commit one surplus food as planting stock and assign "+tender?.PersonalName+".",0,
                    heat>=4*need?10:0,()=>{Pay(Resource.Food,1,glass);Set("crop",crop);Set("growth",0);Set("tender",tender!.Id);},
                    glass==null||R("crop")>0||tender==null||!Surplus(1,4,glass)?"Need an empty frame, tender and surplus food.":null);
            Choice("replace","Replace the tender","Invite an eligible replacement to tend this crop and clear six pressure.",2,Crisis?16:0,
                ()=>{Set("tender",tender!.Id);Risk(-6);},R("crop")==0||Worker("tender")!=null||tender==null?"No vacant tending post.":null);
        }

        void Terraces()
        {
            var slope=Site("slope");
            var builder=Worker("mason");
            if(b==null)
            {
                if(R("slope")==0)return;
                if(slope==null){Set("slope",0);Set("due",0);Set("wall",0);Set("drain",0);Risk(6);return;}
                if(R("due")>0)
                {
                    if(builder!=null&&Meals)Add("work");
                    if(!Due)return;
                    bool built=R("work")>=3;
                    if(built){Set("wall",10);Thank(builder);if(Plot(slope) is {} plot)plot.Soil=Math.Min(1,plot.Soil+.12f);}
                    Outcome(built,"Slope inspection","A retaining wall secured the terrace.","The retaining wall failed its inspection.","terraces");
                    return;
                }
                if(R("wall")==0){Risk(2);return;}
                int wear=sim.CropWeather(slope.Position)<.8f?2:1;
                if(R("drain")>0){Add("drain",-1);Add("wear",wear);}
                else Move("wall",-wear);
                if(R("wall")>0&&Production>0&&Plot(slope) is {} field)field.Soil=Math.Min(1,field.Soil+.01f);
                if(R("wall")<=2)Risk(2);
                return;
            }
            var mason=Willing().MaxBy(c=>c.Worked);
            Show("Slope engineering corps",$"Survey {R("survey")} · farm #{R("slope")} · grade {R("grade")}% · wall {R("wall")}/10 · work days {R("work")}\nSelect sloping farmland. Steeper slopes use more stone. A mason must oversee three days. Bad weather increases erosion. Maintained terraces restore soil.",
                "Hillside engineer",R("terraces")>=2&&R("wall")>=6,"A retaining wall needs repair or a new survey.");
            Choice("contour","Survey farm contours","Survey the next hillside and clear six pressure. A new commission needs a different field.",4,
                R("survey")==0&&R("due")==0?12:0,()=>{Set("survey",1);Risk(-6);},R("due")>0||R("survey")==1&&!Crisis?"Survey completed or work ongoing.":null);
            foreach(var farm in Sites().Where(x=>x.Kind==B.Farm).Take(12))
            {
                int grade=Math.Clamp((int)(sim.Terrain.Slope(farm.Position)*100),0,100);
                int stone=5+grade/8;
                Choice("terrace"+farm.Id,$"Terrace farm #{farm.Id} · {grade}%",$"Use {stone} local stone and four wood to secure the slope in {4+era} days. Previous maintenance rights lapse.",0,grade>2?10:0,
                    ()=>{Pay(Resource.Stone,stone,farm);Pay(Resource.Wood,4,farm);Set("survey",0);Set("grade",grade);Set("mason",mason!.Id);
                        Set("slope",farm.Id);Set("due",Day+4+era);Set("wall",0);Set("work",0);Set("drain",0);},
                    grade<2||R("survey")==0||slope==farm||mason==null||!Has(Resource.Stone,stone,farm)||!Has(Resource.Wood,4,farm)?
                        "Needs a surveyed grade of at least 2%, local materials and a willing mason.":null);
            }
            Choice("repair","Rebuild the retaining wall","Use three stone for structural repairs and clear eight pressure.",0,R("wall")<=3||Crisis?16:0,
                ()=>{Pay(Resource.Stone,3,slope);Set("wall",10);Risk(-8);},slope==null||R("due")>0||R("work")<3||!Has(Resource.Stone,3,slope)?
                    "Requires completed terrace and three stone.":null);
            Choice("release","Release the hillside","Discontinue the commission, clear six pressure and lose two trust.",0,Crisis&&R("work")<3?15:0,
                ()=>{Set("slope",0);Set("due",0);Set("wall",0);Set("drain",0);Risk(-6);Report("Terrace closure","The hillside was released.",-2);},
                slope==null&&!Crisis?"No commission.":null);
        }

        void Mushrooms()
        {
            var cellar=Site("cellar");
            if(b==null)
            {
                if(R("due")==0)return;
                if(R("screen")>0)
                {
                    Add("screen",-1);
                    if(R("moisture")>4)Add("vented");
                    Move("moisture",Math.Sign(4-R("moisture")),8);
                }
                if(cellar!=null&&R("moisture") is >=2 and <=5&&Worker("gardener")!=null)Add("fruiting");
                Move("moisture",SeasonNow==Season.Summer?-2:-1,8);
                if(!Due)return;
                int yield=4+era+(cellar?.Kind==B.Warehouse?2:0);
                bool ok=R("fruiting")>=3&&Grow(cellar,FoodKind.Mushrooms,yield);
                Set("screen",0);
                Outcome(ok,"Cellar inspection",$"{yield} fresh mushrooms stored.","Beds dried out, became saturated or lacked a usable cellar.","flushes");return;
            }
            var worker=Willing().OrderBy(c=>c.Worked).FirstOrDefault();
            Show("Sheltered mushroom beds",$"Cellar #{R("cellar")} · moisture {R("moisture")}/8 · growing days {R("fruiting")}/3 · deadline {R("due")}\nHumidity between two and five supports growth. Summer dries beds twice as fast. Warehouse cellars produce two extra mushrooms. Harvest requires storage capacity.",
                "Cellar master",R("flushes")>=4,"The culture failed. Sterilise the growing beds.");
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.Warehouse or B.Granary).Take(8))
                Choice("cellar"+site.Id,"License "+site.Kind+" #"+site.Id,"Prepare sheltered racks. Existing stored goods are untouched.",0,cellar==null?11:0,
                    ()=>Set("cellar",site.Id),site==cellar||R("due")>0?"Already selected or growing.":null);
            Choice("spawn","Inoculate timber beds","Use three nearby wood as substrate, start at four moisture and grow for four days.",3,
                cellar!=null&&Space(cellar)>=6+era?11:0,()=>{Pay(Resource.Wood,3,cellar);Set("gardener",worker!.Id);Set("due",Day+4);Set("moisture",4);Set("fruiting",0);},
                cellar==null||R("due")>0||worker==null||!Has(Resource.Wood,3,cellar)?"Needs a cellar, three local timber and a willing gardener.":null);
            Choice("mist","Mist the beds","Add three moisture. Overwatering also stops growth.",0,R("moisture")<=2?13:0,()=>Move("moisture",3,8),
                R("due")==0?"No growing culture.":null);
            Choice("sterilise","Sterilise failed beds","Use one local timber to clean the beds and clear six pressure.",0,Crisis?16:0,
                ()=>{Pay(Resource.Wood,1,cellar);Risk(-6);},R("due")!=0||!Crisis||!Has(Resource.Wood,1,cellar)?"Requires a failed culture and one timber.":null);
        }

        void Apprentices()
        {
            var teacher=Worker("master");var pupil=Worker("student");
            if(b==null)
            {
                if(R("due")==0)return;
                if(teacher!=null&&pupil!=null&&Production>=1&&Meals)Add("practice");
                if(!Due)return;
                bool success=teacher!=null&&pupil!=null&&R("practice")>=3;
                if(success)
                {
                    Thank(teacher);Thank(pupil,6);Set("graduate",pupil!.Id);
                    if(Site("orchard") is {} plot&&Plot(plot) is {Crop:FoodKind.Fruits} fruit)fruit.Soil=Math.Min(1,fruit.Soil+.15f);
                }
                Outcome(success,"Orchard school","The apprentice can now teach the next generation.","A tutor or three practical harvest days were missing.","graduates");
                return;
            }
            var volunteers=Willing().OrderByDescending(c=>c.Age).ToArray();
            var junior=volunteers.LastOrDefault(c=>c!=teacher&&c.Id!=R("graduate"));
            var field=Sites().FirstOrDefault(x=>x.Kind==B.Farm&&(!sim.HasFood||Plot(x)?.Crop==FoodKind.Fruits));
            Show("Orchard apprenticeship",$"Master {teacher?.PersonalName??"vacant"} · apprentice {pupil?.PersonalName??"vacant"} · practice {R("practice")}/3 · examination {R("due")}\nTwo willing residents pair for practical cultivation. Produce food on three days. Fruit plots receive extra soil improvement. Graduates can teach later cohorts.",
                "Unbroken lineage",R("graduates")>=3&&R("transfers")>=1,"Lessons lapsed. Reopen admissions.");
            Choice("elder","Invite a senior grower","Appoint the eldest willing resident without replacing their occupation.",0,teacher==null?11:0,
                ()=>Set("master",volunteers[0].Id),volunteers.Length<2||teacher!=null||R("due")>0?"Needs two volunteers and a vacant teaching post.":null);
            Choice("teach","Train "+junior?.PersonalName,$"Use two surplus food for practical training over {5+era} days.",3,Production>0?12:0,
                ()=>{Pay(Resource.Food,2);Set("orchard",field?.Id??0);Set("student",junior!.Id);Set("practice",0);Set("due",Day+5+era);},
                teacher==null||junior==null||R("due")>0||!Surplus(2)?"Needs a willing instructor and pupil, time and supplies.":null);
            Choice("succeed","Promote the graduate","Transfer teaching rights to the graduate and improve scholarship standing by five.",0,14,
                ()=>{Set("master",R("graduate"));Set("graduate",0);Add("transfers");MandateRelation(s,(int)PoliticalInterest.Scholarship,5);},
                Worker("graduate")==null||R("due")>0?"Needs an available graduate outside lessons.":null);
            Choice("reopen","Reopen admissions","Clear six pressure. Keep the tutor if still willing.",1,Crisis?15:0,()=>Risk(-6),!Crisis?"No lapsed curriculum.":null);
        }

        void Festival()
        {
            if(b==null)
            {
                Move("joy",-1);
                if(R("due")==0)return;
                if(Meals&&Production>0)Move("surplus",Math.Max(0,(int)Math.Floor(Production-n.Consumption[(int)Resource.Food])),24);
                if(Due||!Meals){Set("surplus",0);Outcome(false,"Harvest festival","","Invitations expired or meals were insufficient.","feasts");}
                return;
            }
            var guests=Willing().Take(4+era).ToArray();
            Show("Seasonal harvest assembly",$"Season {SeasonNow} · verified surplus {R("surplus")} · guests {guests.Length} · invitation expiry {R("due")} · happiness +{R("joy")}\nOnly production above daily consumption counts. Protect seven days of meals and pay the food cost from stores. Host at most one event per season.",
                "The four celebrations",R("seasons")==15,"The assembly was cancelled. Apologise to the guests.");
            Choice("invite","Invite the district",$"Collect verified production until day {Day+5+era}. Keep meals reliable.",3,
                Production>n.Consumption[0]&&Surplus(3,7)?9:0,()=>{Set("due",Day+5+era);Set("surplus",0);},
                R("due")!=0||R("last")==SeasonIndex+1||guests.Length<2?"Need a new season, two willing residents and no outstanding invitation.":null);
            foreach(int amount in new[]{3,6})
                Choice("feast"+amount,amount==3?"Neighbourhood supper":"Grand harvest festival",
                    $"Serve {amount} surplus food. National happiness starts at +{amount} and falls by one each day.",0,
                    amount==6?13:11,()=>{
                        Pay(Resource.Food,amount);foreach(var c in guests)Thank(c,amount);
                        Set("joy",amount);Set("last",SeasonIndex+1);Set("seasons",R("seasons")|1<<(int)SeasonNow);Set("surplus",0);
                        Outcome(true,"Harvest assembly",$"{guests.Length} residents celebrated the {SeasonNow} harvest.","","feasts");
                    },R("due")==0||R("surplus")<amount||guests.Length<2||!Surplus(amount,7)?"Requires invitations, actual surplus, two guests and seven days of meals.":null);
            Choice("apology","Apologise to the guests","Settle cancellation costs and clear six pressure.",2,Crisis?15:0,()=>Risk(-6),!Crisis?"No outstanding cancellation.":null);
        }
    }
}
