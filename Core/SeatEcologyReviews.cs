using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        bool WaterLink(Building? plant,Building? dock)=>plant?.Factory!=null&&dock?.Kind==B.Dock&&
            sim.Berth(plant.Position) is {} source&&sim.Berth(dock.Position) is {} end&&
            source.DistanceTo(end) is >5 and <=100&&sim.Water.Clear(source,end);

        bool VisibleStand(int id)=>id>0&&id<=sim.Terrain.Deposits.Count&&sim.Terrain.Deposits[id-1].Kind==DepositKind.Forest&&
            sim.ScienceVisible(n,sim.Terrain.Deposits[id-1].Position);

        // Only cases with an open follow-up need extra daily work.
        void ReviewEnvironment()
        {
            int term=3+era;
            if(b==null)
            {
                Decay("greenDays");
                if(R("observe")==0)return;
                bool intact=s.Number switch
                {
                    537=>Worker("keeper")!=null&&Meals&&(!sim.HasFood||sim.Food.Wildlife.Any(g=>g.Id==R("range")&&g.Count>0&&
                        g.Role==WildRole.Hunt&&sim.ScienceVisible(n,g.Position))),
                    547=>R("length")>=R("plots")&&R(R("plots")==1?"forest":"forest"+(R("plots")-1))==R("end")&&VisibleStand(R("end")),
                    548=>Site("insured")?.Factory is {Pollution:<1},
                    _=>false
                };
                if(!intact)
                {
                    Set("observe",0);Risk(3);Report("Review interrupted","The original site or staffing conditions changed. Materials remain spent.",-2);
                }
                else
                {
                    Decay("observe");
                    if(R("observe")==0)
                    {
                        if(s.Number==537)Thank(Worker("keeper"),5);
                        if(s.Number==548&&Site("insured")?.Factory is {} op)op.Pollution=Math.Max(0,op.Pollution-.25f);
                        Set("greenDays",term);Risk(-3);Add("reviews");
                        Report("Inspection passed",$"{SeatEcologyReviews.Effect(s.Number)} +8% for {term} days.",2);
                    }
                }
                return;
            }
            string metric=SeatEcologyReviews.Metric(s.Number);
            var effect=SeatEcologyReviews.Effect(s.Number);
            if(R("greenDays")+R("observe")>0)b.Describe(b.Title,b.Briefing+$"\nReview {R("observe")} days · {effect} +8% for {R("greenDays")} days.");
            void Renew(string key,string title,string text,int fee,string? reason,Action work,int observe=0)
            {
                Choice(key,title,text+(observe>0?$" Maintain conditions for {observe} days.":"")+$" {effect} +8% for {term} days.",fee,10,()=>{
                    Set("checked",R(metric));work();
                    if(observe>0)Set("observe",observe);
                    else{Set("greenDays",term);Add("reviews");}
                },R("checked")>=R(metric)?"Complete another qualifying case first.":R("observe")+R("greenDays")>0?"Finish the previous programme.":reason);
            }
            switch(s.Number)
            {
                case 536:
                    Renew("fallow","Prolong the woodland closure","Add two days to the rest period. Recover three cover and improve regional confidence.",1,
                        R("rest") is <1 or >4||!VisibleStand(R("forest"))?"Visit the protected stand during its initial four-day rest.":null,()=>{
                            Add("rest",2);Move("cover",3);MandateRelation(s,(int)PoliticalInterest.Regional,3);
                        });break;
                case 537:
                {
                    var group=sim.HasFood?sim.Food.Wildlife.FirstOrDefault(g=>g.Id==R("animal")&&g.Role==WildRole.Hunt&&g.Count>0&&sim.ScienceVisible(n,g.Position)):null;
                    Renew("track","Monitor the return to the range","Commit two surplus food. Keep the named keeper supplied and the enrolled group in sight. Monitoring leaves hunting orders unchanged.",1,
                        Booked||Worker("guide")==null||!Surplus(2)||sim.HasFood&&group==null?"Require a completed case, its keeper, two food and sight of any enrolled animals.":null,()=>{
                            Pay(Resource.Food,2);Set("keeper",R("guide"));Set("range",R("animal"));
                        },2);break;
                }
                case 538:
                {
                    var guide=Worker("guide");var donor=Worker("sponsor");
                    Renew("audit","Report the donation","Acknowledge the contributor and keeper in the national record. Each distinct participant gains four happiness.",1,
                        Booked||guide==null||donor==null?"Complete a case with donated funds and retain the contributing resident and keeper.":null,()=>{
                            Thank(donor,4);if(donor!=guide)Thank(guide,4);
                            sim.Record(HistoricalEventKind.Community,n.Id,donor!.Id,donor.PersonalName,donor.Position,"Shelter placement with "+guide!.PersonalName+".");
                        });break;
                }
                case 539:
                    Renew("rollover","Renew the same reserve","Keep extraction at 35% for six more days. The extension gives no extra agreement credit.",2,
                        R("active")+R("extension")>0||!VisibleStand(R("forest"))?"Finish the agreement and revisit the original woodland.":null,()=>{
                            Set("extension",1);Set("active",6);
                        });break;
                case 540:
                {
                    var ranger=Willing().FirstOrDefault();
                    Renew("ranger","Train a park ranger","Give up three tour days for a supervised restoration. Habitat +2 and ranger experience +2.",1,
                        R("tour")!=0||ranger==null||R("habitat")>=12?"Require a rested trail with visitor wear and a willing ranger.":null,()=>{
                            Set("tour",3);Move("habitat",2);sim.AddExperience(ranger!,2);Risk(-3);
                        });break;
                }
                case 541:
                    Renew("seedbank","Keep a seed reserve","Exchange four days of mature timber yield for one replacement seed batch.",1,
                        R("canopy")<4||R("seed")>=3||!VisibleStand(R("forest"))?"Need a visible mature stand with four days of canopy and nursery space.":null,()=>{
                            Add("canopy",-4);Add("seed");
                        });break;
                case 542:
                {
                    var prepared=sim.MandateTown(n,R("prepared"));
                    Renew("relief","Distribute seasonal supplies","Share two surplus food with the prepared region in the target season. Local loyalty +4.",1,
                        prepared==null||SeasonIndex!=R("seasonAt")||!Surplus(2)?"Use two surplus food in the region’s prepared season.":null,()=>{
                            Pay(Resource.Food,2);MandateLoyalty(prepared!,4);Risk(-6);MandateRelation(s,(int)PoliticalInterest.Regional,3);
                        });break;
                }
                case 543:
                    Renew("cistern","Fill the emergency cistern","Divert two water allocations today. Release them automatically on the next shortfall.",1,
                        R("water")<2||R("cistern")>0?"Save two water and empty the previous cistern first.":null,()=>{
                            Add("water",-2);Set("cistern",2);
                        });break;
                case 544:
                {
                    var plant=Site("plant");var dock=Site("outlet");
                    Renew("filter","Line the downstream outlet","Spend two stone at the receiving dock to halve the remaining upstream load.",1,
                        plant==null||plant.Id!=R("cleanSource")||plant.Factory is not {Pollution:>0 and <=1}||!WaterLink(plant,dock)||
                            !Has(Resource.Stone,2,dock)?"Require a clean shift at the same source, a connected dock, residual load and two local stone.":null,()=>{
                            Pay(Resource.Stone,2,dock);plant!.Factory!.Pollution*=.5f;Risk(-4);
                        });break;
                }
                case 545:
                {
                    var region=sim.MandateTown(n,R("last"));
                    var houses=region==null?0:Sites().Count(x=>x.Kind==B.House&&x.Settlement==region.Id&&x.Position.DistanceTo(region.Center)<=24);
                    Renew("public","Reserve central public space","Trade four certificate days for local works. Each central home adds one loyalty, up to six.",1,
                        region==null||houses==0||R("valid")<4?"Need central housing and four valid days in the certified district.":null,()=>{
                            Add("valid",-4);MandateLoyalty(region!,Math.Min(6,houses));
                        });break;
                }
                case 546:
                {
                    var mill=Site("mill");var shop=Site("shop");
                    Renew("bearing","Refit the drive bearings","Use two timber beside the workshop. The emissions benefit resumes after two staffed shifts.",0,
                        mill==null||shop==null||!sim.SiteOperational(mill)||!sim.SiteOperational(shop)||R("running")==0||!Has(Resource.Wood,2,shop)?
                        "Require both staffed sites, a working connection and two local timber.":null,()=>{
                            Pay(Resource.Wood,2,shop);Set("running",0);Set("lease",2);Set("refit",1);
                        });break;
                }
                case 547:
                {
                    int count=R("length"),end=R(count<=1?"forest":"forest"+(count-1));
                    Renew("census","Count at the corridor edge","Keep the last protected plot and retain sight of it. Timber restrictions continue.",2,
                        count==0||count<R("habitats")||!VisibleStand(end)?"Require the full surveyed corridor and a visible end plot.":null,()=>{
                            Set("plots",count);Set("end",end);
                        },2);break;
                }
                case 548:
                {
                    var factory=Site("district");
                    Renew("bond","Guarantee the clean district","Commit two stone at the factory. Hold pollution below one through two further inspections for a final cleanup.",1,
                        Booked||factory?.Factory is not {Pollution:<1}||R("passed")!=R("district")||!Has(Resource.Stone,2,factory)?
                        "Require the last passing factory, a low load and two local stone.":null,()=>{
                            Pay(Resource.Stone,2,factory);Set("insured",factory!.Id);
                        },2);break;
                }
                case 549:
                {
                    var region=Town();
                    int load=region==null?0:Sites().Where(x=>x.Settlement==region.Id).Sum(x=>(int)Math.Ceiling(x.Factory?.Pollution??0));
                    Renew("replicate","Repeat the regional measurement","Use one remaining paper to verify that measured loads stayed at or below the last result. Scholarship support +4.",1,
                        Booked||region==null||R("eligible")!=region.Id||R("papers")==0||load>R("result")?
                            "Keep the successful region and measured load. One paper required.":null,()=>{
                            Decay("papers");MandateRelation(s,(int)PoliticalInterest.Scholarship,4);
                            Report("Second measurement",region!.Name+" · measured load "+load,2);
                        });break;
                }
                case 550:
                {
                    var inspector=Willing().FirstOrDefault();
                    Renew("extend","Maintain the wildlife closure","Add two days to the hunting closure. Supply the inspector with two surplus food.",0,
                        R("ban") is <1 or >6||inspector==null||!Surplus(2)||R("inspected")!=R("closure")?
                            "Inspect this closure, keep a willing inspector available and reserve two food.":null,()=>{
                            Pay(Resource.Food,2);Add("ban",2);Thank(inspector,4);
                        });break;
                }
            }
        }
    }
}

internal static class SeatEcologyReviews
{
    internal static string Metric(int id)=>id switch
    {
        536=>"cycles",537=>"rescues",538=>"cared",539=>"agreements",540=>"tours",541=>"stands",542=>"seasons",
        543=>"savings",544=>"clean",545=>"districts",546=>"transitions",547=>"habitats",548=>"sites",549=>"studies",550=>"inspections",_=>""
    };
    internal static E Effect(int id)=>id switch
    {
        536 or 541=>E.Foraging,537 or 547=>E.Scouting,538 or 550=>E.Recovery,539 or 542=>E.Influence,
        540 or 549=>E.Research,543=>E.Storage,544 or 548=>E.Repairs,545=>E.CivicBuilding,546=>E.Industry,_=>E.Growth
    };
    internal static bool Valid(SeatState s)
    {
        int V(string k)=>s.Read(k);
        return V("greenDays")<=7&&V("observe")<=2&&V("checked")<=V(Metric(s.Number))&&V("reviews")<=V("checked")&&
            (V("greenDays")==0||V("reviews")>0)&&(V("observe")==0||V("checked")>0&&(s.Number switch
            {
                537=>V("keeper")>0,
                547=>V("plots") is >0 and <=6&&V("end")>0,
                548=>V("insured")>0,
                _=>false
            }))&&V("refit")<=1&&V("extension")<=1&&V("cistern")<=2&&V("inspected")<=V("closure");
    }
}
