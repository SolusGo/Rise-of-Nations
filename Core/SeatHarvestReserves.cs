using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void Reserves()
        {
            if(b==null)
            {
                if(R("reserveDays")>0)Add("reserveDays",-1);
                switch(s.Number)
                {
                    case 302 when R("pairTerm")>0:
                    {
                        bool good=Site("anchor")!=null && Site("neighbour")!=null &&
                            (R("anchor")==R("pairA") && R("neighbour")==R("pairB") || R("anchor")==R("pairB") && R("neighbour")==R("pairA")) &&
                            Production>0 && R("soil")>=Math.Min(12,R("soilMark")+1);
                        if(!good){Set("pairTerm",0);Risk(3);Report("Demonstration failed","The companion fields lost output or fertility.",-2);}
                        else
                        {
                            Set("soilMark",R("soil"));Add("pairTerm",-1);
                            if(R("pairTerm")==0)
                            {
                                Add("lessons");Set("reserveDays",4+era);Risk(-3);
                                Report("Companion demonstration","Both fields sustained productive growth. Farm construction +8%.",3);
                            }
                        }
                        break;
                    }
                    case 303 when R("backup")>0:
                        if(R("loss")>=2 && Site("field") is {} farm && R("escrowField")==farm.Id && (R("seeds")&R("backup"))==0)
                        {
                            Set("seeds",R("seeds")|R("backup"));Set("backup",0);Add("returns");
                            Report("Seed recall","The offsite sample returned to the vault. Choose whether to reseed the failed plot.",1);
                        }
                        break;
                    case 304 when R("coverage")>0:
                        if(Site("pen")==null || R("pen")!=R("insuredPen") || R("feed")==0 || R("sales")!=R("priorSales"))
                        {Set("coverage",0);Risk(3);Report("Herd protection failed","The fair sold stock, the pen changed or feed ran out.",-2);}
                        else
                        {
                            Add("coverage",-1);
                            if(R("coverage")==0)
                            {
                                Add("protectedHerds");Set("reserveDays",4+era);
                                if(Stock(Site("pen")) is {} herd)herd.Health=Math.Min(1,herd.Health+.08f);
                                Report("Protected pasture","Three reviews passed with feed and no sale. Food +8%.",2);
                            }
                        }
                        break;
                    case 309 when R("visiting")>0:
                    {
                        var educator=Worker("visitor");
                        if(educator==null || Site("grove")==null || !Meals || Production<1)
                        {Set("visiting",0);Risk(3);Report("Orchard visit cancelled","A working field, willing graduate and continuing harvest are required.",-2);}
                        else
                        {
                            Add("visiting",-1);
                            if(R("visiting")==0)
                            {
                                Add("visits");Thank(educator,6);Set("reserveDays",4+era);
                                if(Plot(Site("grove")) is {} orchard)orchard.Soil=Math.Min(1,orchard.Soil+.1f);
                                Report("Visiting grower","A graduate taught at another orchard. Harvest +8%.",3);
                            }
                        }
                        break;
                    }
                }
                return;
            }
            void Note(string text)=>b.Describe(b.Title,b.Briefing+"\n"+text);
            if(R("reserveDays")>0)Note($"Benefit remaining · {R("reserveDays")} days");
            switch(s.Number)
            {
                case 301:
                {
                    var region=Town();var depot=region==null?null:sim.State.Buildings.GetValueOrDefault(region.AnchorBuilding);
                    var guest=depot==null?null:sim.Trials(n).Where(c=>sim.CareResident(n,c.Id)!=null && c.Position.DistanceTo(depot.Position)<=20+era*4 && c.Hunger>=12).MaxBy(c=>c.Hunger);
                    Note($"Domestic diversions {R("diversions")} · no export income");
                    Choice("divert","Redirect the pledge · "+guest?.PersonalName,
                        "Cancel the export pledge and issue one unit to a hungry local household. Keep the seven-day reserve, reduce hunger by 12 and improve local loyalty by four.",0,guest?.Hunger>=25?18:5,()=>{
                            Pay(Resource.Food,1,depot);guest!.Hunger=Math.Max(0,guest.Hunger-12);MandateLoyalty(region!,4);
                            Set("due",0);Set("gathered",0);Add("diversions");Risk(-4);
                        },depot==null || !Usable(depot) || R("due")==0 || R("gathered")==0 || guest==null || !Surplus(1,7,depot)?
                            "Need an active, productive pledge, seven days of meals and a local resident with at least 12 hunger.":null);break;
                }
                case 302:
                    Note($"Field demonstrations {R("lessons")} · days due {R("pairTerm")}");
                    Choice("strips","Demonstrate companion fields",$"Keep these two fields productive and increasing fertility for three days. Gain 8% farm construction for {4+era} days.",2,Production>0?12:0,()=>{
                        Set("pairA",R("anchor"));Set("pairB",R("neighbour"));Set("soilMark",R("soil"));Set("pairTerm",3);
                    },Site("anchor")==null || Site("neighbour")==null || R("pairTerm")>0 || R("reserveDays")>0?"Needs two fields and no previous term running.":null);break;
                case 303:
                {
                    int bit=R("seeds")&-R("seeds");
                    Note($"Offsite sample {R("backup")} · recalled {R("returns")}");
                    Choice("offsite","Move a sample offsite","Remove one vault variety and store it against two days of crop failure in the monitored field. Holding it elsewhere temporarily reduces the diversity benefit.",1,
                        R("seeds")==7?13:0,()=>{Set("seeds",R("seeds")-bit);Set("backup",bit);Set("escrowField",R("field"));},
                        bit==0 || Site("field")==null || R("backup")>0 || R("loss")>0?"Need a healthy monitored field, one sample and an empty offsite slot.":null);
                    Choice("retrieve","Close the offsite store","Return the original sample to the vault. If that variety was replaced, donate the duplicate for two scholarship standing.",0,
                        Site("field")==null || R("field")!=R("escrowField")?15:0,()=>{
                            if((R("seeds")&R("backup"))>0)MandateRelation(s,(int)PoliticalInterest.Scholarship,2);
                            Set("seeds",R("seeds")|R("backup"));Set("backup",0);
                        },R("backup")==0?"No offsite sample.":null);break;
                }
                case 304:
                {
                    var pasture=Site("pen");int animals=Stock(pasture)?.Count??(int)((pasture?.CropStock??0)/4);
                    Note($"Protected herds {R("protectedHerds")} · days without sale due {R("coverage")}");
                    Choice("protect","Suspend auctions voluntarily",$"Keep feed above zero at the same pasture and refrain from sales for three days. Gain 8% food for {4+era} days and improve live herd health.",2,
                        animals is >0 and <=3?14:5,()=>{Set("insuredPen",R("pen"));Set("priorSales",R("sales"));Set("coverage",3);},
                        animals<2 || R("feed")<4 || R("coverage")>0 || R("reserveDays")>0?"Requires a fed breeding pair and no active protection term.":null);break;
                }
                case 305:
                {
                    var outlet=Site("second");
                    Note($"Protected turns {R("gates")} · avoided deposits {R("savedTurns")}");
                    Choice("gatehouse","Fit a settling gate",$"Use three stone at the second outlet. Prevent the next {2+era} silt deposits while both outlets remain open. Existing silt still requires dredging.",1,12,()=>{
                        Pay(Resource.Stone,3,outlet);Set("gates",2+era);
                    },Site("first")==null || outlet==null || R("gates")>0 || !Has(Resource.Stone,3,outlet)?"Need both outlets and three local stone.":null);break;
                }
                case 306:
                {
                    var house=Site("frame");
                    Note($"Insulated winter days left {R("insulated")} · heat conserved {R("savedHeat")}");
                    Choice("insulate","Add winter shutters",$"Use two timber at the frame. Reduce winter heat use from two to one on the next {3+era} active winter days.",1,Winter?16:6,
                        ()=>{Pay(Resource.Wood,2,house);Set("insulated",3+era);},house==null || R("insulated")>0 || !Has(Resource.Wood,2,house)?"Need an uninsulated growing frame and two timber.":null);break;
                }
                case 307:
                {
                    var hill=Site("slope");
                    Note($"Drainage protection {R("drain")} days · wall wear avoided {R("wear")}");
                    Choice("drain","Drain the terrace",$"Spend two stone at a finished terrace to absorb the next {2+era} days of wall wear. Releasing the terrace ends protection.",1,R("wall")>=4?12:0,
                        ()=>{Pay(Resource.Stone,2,hill);Set("drain",2+era);},hill==null || R("wall")==0 || R("due")>0 || R("drain")>0 || !Has(Resource.Stone,2,hill)?"Requires a finished sound wall and two local stone.":null);break;
                }
                case 308:
                {
                    var cellar=Site("cellar");
                    Note($"Timber screens {R("screen")} days left · excess moisture vented {R("vented")}");
                    Choice("vent","Regulate rack moisture","Spend one timber to install screens for this cycle. On each remaining day move moisture one point toward four before evaluating growth.",0,
                        R("moisture") is <3 or >5?16:6,()=>{Pay(Resource.Wood,1,cellar);Set("screen",4);},
                        cellar==null || R("due")==0 || R("screen")>0 || !Has(Resource.Wood,1,cellar)?"Need an active crop, one local timber and no existing screens.":null);break;
                }
                case 309:
                {
                    var tutor=Worker("graduate");var orchard=Sites().FirstOrDefault(x=>x.Kind==B.Farm && x.Id!=R("orchard") && (!sim.HasFood || Plot(x)?.Crop==FoodKind.Fruits));
                    Note($"Guest lessons {R("visits")} · days remaining {R("visiting")}");
                    Choice("visit","Send a visiting tutor",$"Fund a graduate at another farm for two productive days to improve soil and gain 8% harvest for {4+era} days.",2,Production>0?15:0,
                        ()=>{Set("visitor",tutor!.Id);Set("grove",orchard!.Id);Set("cohort",R("graduates"));Set("visiting",2);},
                        tutor==null || orchard==null || R("graduates")==R("cohort") || R("visiting")>0 || R("reserveDays")>0?"Need a new graduate and a second fruit farm or Classic field.":null);break;
                }
                case 310:
                {
                    var participants=sim.Trials(n).Where(c=>sim.CareResident(n,c.Id)!=null && c.Hunger>=8 && c.Position.DistanceTo(n.Capital)<=24+era*3)
                        .OrderByDescending(c=>c.Hunger).DistinctBy(HouseholdAccount).Take(3).ToArray();
                    Note($"Community baskets {R("baskets")} · eligible households {participants.Length}");
                    Choice("baskets","Offer take-home baskets","Use two verified surplus and two actual food to reach two hungry households. Reduce hunger by eight and add labour standing. The invitation remains open.",0,
                        participants.Length>=2?18:0,()=>{
                            Pay(Resource.Food,2);Add("surplus",-2);Add("baskets",2);
                            foreach(var c in participants.Take(2))c.Hunger=Math.Max(0,c.Hunger-8);
                            MandateRelation(s,(int)PoliticalInterest.Labour,3);
                        },participants.Length<2 || R("due")==0 || R("surplus")<2 || !Surplus(2,7)?"Need two hungry households, verified output, live invitations and seven days of reserves.":null);break;
                }
            }
        }
    }
}

internal static class HarvestReserves
{
    internal static void Validate(SeatState s)
    {
        int V(string k)=>s.Read(k);
        bool ok=s.Accounts.Count<=128 && s.Accounts.Values.All(v=>v is >=0 and <=1000000) && V("reserveDays")<=8 && (s.Number switch
        {
            302=>V("pairTerm")<=3 && V("soilMark")<=12 && (V("pairTerm")==0 || V("pairA")>0 && V("pairB")>0 && V("pairA")!=V("pairB")),
            303=>V("backup") is 0 or 1 or 2 or 4 && (V("backup")==0 || V("escrowField")>0),
            304=>V("coverage")<=3 && (V("coverage")==0 || V("insuredPen")>0),
            305=>V("gates")<=6,
            306=>V("insulated")<=7,
            307=>V("drain")<=6,
            308=>V("screen")<=4,
            309=>V("visiting")<=2 && V("cohort")<=V("graduates") && (V("visiting")==0 || V("visitor")>0 && V("grove")>0),
            _=>true
        });
        if(!ok)throw new InvalidDataException($"Invalid reserve agreement #{s.Number}.");
    }
}
