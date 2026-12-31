using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using Rsrc=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class TransitOffice
    {
        // Keep the receipt separate from the next dispatch. An interrupted
        // party cannot collect the previous group's reward for itself.
        void CampReceipt()
        {
            Set("signed",R("visits"));Set("station",R("camp"));Set("delegate",R("carrier"));Set("escort",R("rider"));
            Set("window",4+era);
            switch(s.Number)
            {
                case 503:Set("brief",R("focus"));break;
                case 508:Set("consent",R("yes"));Set("voters",R("votes"));break;
                case 510:Set("paid",R("price"));break;
                case 515:for(int i=0;i<3;i++)Set("visited"+i,R("stop"+i));break;
            }
        }

        void AfterCamp()
        {
            if(b==null)
            {
                if(R("window")>0)Add("window",-1);
                if(R("sustain")>0)Add("sustain",-1);
                if(R("sample")>0)
                {
                    if(Site("station")==null||Person("delegate")==null||!SecureMeals)
                    {
                        Set("sample",0);Risk(2);Report("Samples lost","The original observer, camp or meal supply became unavailable.",-1);
                    }
                    else if(R("sample")==1)
                    {
                        Set("sample",0);Set("sustain",3+era);Add("fieldnotes");
                        Report("Long observations","The original team completed two additional reviews. Scouting +8%.",2);
                    }
                    else Add("sample",-1);
                }
                return;
            }
            var site=Site("station");
            Citizen? Participant(string key)=>Person(key) is {} c&&MandateCivilian(c)&&c.Happiness>=42&&c.Migration==null?c:null;
            var envoy=Participant("delegate");var escort=Participant("escort");
            var benefit=SeatNomadAfter.Effect(s);
            int duration=3+era;
            b.Describe(b.Title,b.Briefing+$"\nFollow-up window {R("window")} days · {benefit} +8% for {R("sustain")} days"+
                (R("sample")>0?$" · observing for {R("sample")} more days":""));
            if(s.Number==501&&R("sample")>0)return;
            void Act(string id,string name,string text,string? reason,Action work,int cost=0)
            {
                Choice(id,name,text+$" {benefit} +8% for {duration} days.",cost,15,()=>{
                    Set("window",0);Set("settled",R("signed"));
                    if(s.Number!=501)Set("sustain",duration);
                    work();
                },Active||R("window")==0||R("signed")<=R("settled")?"Complete a new journey and act before the window closes.":
                    site==null||envoy==null?"Requires the original station and willing delegate.":reason);
            }
            bool SpareAtCamp(int units)=>site!=null&&Spare(units,sim.BuildingEntrance(site));
            bool Pair()=>envoy!=null&&escort!=null&&envoy.Id!=escort.Id;
            void Record(string detail)=>sim.Record(HistoricalEventKind.Community,n.Id,envoy!.Id,envoy.PersonalName,site!.Position,detail);
            switch(s.Number)
            {
                case 501:
                {
                    int fuel=sim.CurrentSeason switch{Season.Winter=>6,Season.Autumn=>4,_=>2};
                    Act("sample","Extend the observations",$"Commit {fuel} fuel for two more reviews. Keep the camp, observer and meal supply. Delay the next journey.",
                        R("fuel")<fuel||!SecureMeals?"Pack additional heating supplies and restore meals.":null,()=>{
                            Add("fuel",-fuel);Set("sample",2);
                        });break;
                }
                case 502:
                    Act("well","Share the caravan’s water","Donate three water at the marketplace. Local loyalty +4.",
                        site?.Kind!=B.Marketplace||R("water")<3?"Reach a marketplace with three water or refill before the window closes.":null,()=>{
                            Add("water",-3);if(sim.SettlementOf(site!) is {} town)MandateLoyalty(town,4);
                            MandateRelation(s,(int)PoliticalInterest.Commerce,3);
                        });break;
                case 503:
                    Act("boundary","Mark the surveyed boundary","Use two timber on site to publish the survey. Win support for the original development plan.",
                        site==null||!Have(Rsrc.Wood,2,site)?"Bring two timber within reach of the survey site.":null,()=>{
                            Use(Rsrc.Wood,2,site);Record("Survey boundary · "+R("reach")+" metres.");
                            MandateRelation(s,(int)(R("brief")==1?PoliticalInterest.Labour:PoliticalInterest.Industry),4);
                        });break;
                case 504:
                {
                    bool clinic=R("office")==1;
                    var guest=sim.Trials(n).FirstOrDefault(c=>c.Id!=R("delegate")&&ScienceWilling(c));
                    Act("consult",clinic?"Schedule a consultation":"Prepare an archive copy",
                        "Use two service days for "+(guest?.PersonalName??"a second volunteer")+(clinic?" to recover ten fatigue.":" to gain two experience."),
                        guest==null||R("service")<2?"Require two service days and a willing participant.":null,()=>{
                            Add("service",-2);
                            if(clinic)guest!.Fatigue=Math.Max(0,guest.Fatigue-10);
                            else sim.AddExperience(guest!,2);
                        },1);break;
                }
                case 505:
                {
                    var steward=Participant("steward");
                    Act("surrender","Return the lease early","Give up remaining access. The original steward receives one gold. Regional support +4.",
                        R("access")==0||steward==null||steward.Happiness<45||steward==envoy?"Requires current rights and the consenting independent steward.":null,()=>{
                            Set("access",0);steward!.Wealth+=1;Encourage(steward);MandateRelation(s,(int)PoliticalInterest.Regional,4);
                        },1);break;
                }
                case 506:
                    Act("feast","Hold a household supper","Share two surplus food with both riders at the pasture. Their happiness rises by five.",
                        !Pair()||envoy!.Household!=R("family")||escort!.Household!=R("other")||!SpareAtCamp(2)?
                            "Both original rider households must agree and the pasture needs two surplus food.":null,()=>{
                                Use(Rsrc.Food,2,site);Encourage(envoy!,5);Encourage(escort!,5);
                                envoy!.Hunger=Math.Max(0,envoy.Hunger-5);escort!.Hunger=Math.Max(0,escort.Hunger-5);
                            });break;
                case 507:
                    Act("hear","Hear a local petition","Trade two court days for two legitimacy and an entry in the public record.",
                        R("session")<2||n.Leader?.Citizen!=R("presiding")||R("presiding")!=R("delegate")?"Require the presiding sovereign and two court days.":null,()=>{
                            Add("session",-2);s.Legitimacy=Math.Min(100,s.Legitimacy+2);
                            Record("Travelling court · "+(R("agenda")==1?"public works":"foreign affairs")+" petition.");
                        },1);break;
                case 508:
                {
                    int opposition=R("voters")-R("consent");
                    Act("minutes","Publish the ballot minutes",$"Record both delegates and {opposition} dissenting votes. A contested vote earns extra regional support.",
                        !Pair()||R("consent")*2<=R("voters")?"Retain both delegates of the successful ballot.":null,()=>{
                            Record($"Relocation ballot · {R("consent")} of {R("voters")} in favour. Second delegate {escort!.PersonalName}.");
                            MandateRelation(s,(int)PoliticalInterest.Regional,opposition>0?5:2);
                        },1);break;
                }
                case 509:
                {
                    var herd=sim.HasFood?sim.Food.Herds.GetValueOrDefault(R("station")):null;
                    Act("rest","Rest the receiving pasture","Spend three surplus food for a grazing rest. Restore up to 15 grazing points in Husbandry. No animals are moved.",
                        R("origin")!=R("station")||R("lease")!=0||!SpareAtCamp(3)||sim.HasFood&&(herd==null||herd.Nation!=n.Id||herd.Count==0)?
                            "Require three food, the original occupied pasture and no new lease.":null,()=>{
                                Use(Rsrc.Food,3,site);
                                if(herd!=null)herd.Pasture=Math.Min(1,herd.Pasture+.15f);
                                Encourage(envoy!,4);
                            });break;
                }
                case 510:
                {
                    var buyer=Participant("buyer");
                    Act("rebate","Return a spare coin","The merchant returns one coin to the last customer. Reduce net receipts and improve customer satisfaction.",
                        buyer==null||buyer==envoy||R("paid")<2||envoy?.Wealth<2||R("revenue")<1?"Require a sale of at least two gold, both parties and a spare coin.":null,()=>{
                            envoy!.Wealth-=1;buyer!.Wealth+=1;Add("revenue",-1);Encourage(buyer,6);
                        });break;
                }
                case 511:
                {
                    var student=Participant("pupil");
                    Act("copy","Leave a copy of the lesson","Two local timber supply teaching boards. Pupil gains three experience and tutor gains one.",
                        site==null||student==null||student==envoy||student.Position.DistanceTo(site.Position)>18||!Have(Rsrc.Wood,2,site)?
                            "The original pupil must still be nearby. Two timber required.":null,()=>{
                                Use(Rsrc.Wood,2,site);sim.AddExperience(student!,3);sim.AddExperience(envoy!,1);
                            });break;
                }
                case 512:
                {
                    float repair=site==null?0:Math.Min(6+2*era,sim.MaxStructureHealth(site)-site.Health);
                    Act("warranty","Fulfil the workshop guarantee",$"Use two more timber at the same building for up to {6+2*era} extra repairs.",
                        site==null||site.Improvement!=null||repair<=0||!Have(Rsrc.Wood,2,site)?"Requires further damage, two local timber and no active improvement.":null,()=>{
                            Use(Rsrc.Wood,2,site);site!.Health+=repair;
                        });break;
                }
                case 513:
                    Act("welcome","Settle the new household","Share two food at home. Resident recovers ten fatigue and the caravan gains ten cohesion.",
                        !Pair()||envoy!.Home!=R("station")||!SpareAtCamp(2)?"Keep the resident at the new address with the original guide and two spare food.":null,()=>{
                            Use(Rsrc.Food,2,site);envoy!.Fatigue=Math.Max(0,envoy.Fatigue-10);MoveCamp(10);
                            Encourage(escort!,4);
                        });break;
                case 514:
                    Act("close","Rest the seasonal camp","Close this camp early to study stocks. Release the remaining foraging benefit. Existing fishing orders continue.",
                        R("fishing")<2?"Keep an active fishing camp with two days remaining.":null,()=>{
                            Set("fishing",0);Record("Seasonal fishing report filed after voluntary rest.");
                            MandateRelation(s,(int)PoliticalInterest.Scholarship,4);
                        });break;
                case 515:
                    Act("guide","Publish the pilgrim’s itinerary","Spend two timber to record the three sites in order. The pilgrim receives a public commendation.",
                        Site("visited0")==null||Site("visited1")==null||Site("visited2")==null||!Have(Rsrc.Wood,2,site)?
                            "Require the three surviving sites and two timber near the final stop.":null,()=>{
                                Use(Rsrc.Wood,2,site);Encourage(envoy!,5);
                                Record($"Pilgrimage · #{R("visited0")} to #{R("visited1")} to #{R("visited2")}.");
                            });break;
            }
        }
    }
}

internal static class SeatNomadAfter
{
    internal static E Effect(SeatState s)=>s.Number switch
    {
        501=>E.Scouting,502 or 510=>E.Hauling,503 or 512=>E.Construction,504 or 511 or 515=>E.Influence,
        505 or 513=>E.Housebuilding,506 or 509=>E.Recovery,507 or 508=>E.CivicBuilding,514=>E.Research,_=>E.Trade
    };
    internal static bool Valid(SeatState s)
    {
        int V(string key)=>s.Read(key);
        return V("window")<=8&&V("sustain")<=7&&V("sample")<=2&&V("settled")<=V("signed")&&V("signed")<=V("visits")&&
            V("brief")<=2&&V("paid")<=4&&V("consent")<=V("voters")&&V("voters")<=10&&
            (V("signed")==0?V("window")==0&&V("sustain")==0&&V("sample")==0:V("station")>0&&V("delegate")>0&&V("delegate")!=V("escort"))&&
            (V("window")==0||V("signed")>V("settled"))&&(V("sample")==0||s.Number==501&&V("settled")>0)&&
            (V("sustain")==0||V("settled")>0);
    }
}
