using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class RealmOffice
    {
        void Petitions()
        {
            IEnumerable<Citizen> At(Point p)=>Pool().Where(c=>c.Fatigue<55&&c.Position.DistanceTo(p)<=22+Grade*4&&sim.SameShore(c.Position,p));
            switch(S.Number)
            {
                case 611 when Busy&&Member("keeper") is {} keeper&&sim.CareResident(n,V("ward")) is {} ward:
                {
                    var relief=At(ward.Position).Where(c=>c!=ward&&c!=keeper).MinBy(c=>c.Fatigue);
                    Offer("handover","Give the guardian a rest",
                        $"Pay {relief?.PersonalName} two gold for the remaining visits. Restore fourteen fatigue to {keeper.PersonalName}. The vigil debt carries over.",2,
                        relief==null||V("relief")>0?"One replacement by a rested neighbour per vow.":null,
                        keeper.Fatigue>50||keeper.Position.DistanceTo(ward.Position)>20+Grade*5?91:0,()=>{
                            CareBenefit(keeper,0,14);relief!.Wealth+=2;Set("keeper",relief.Id);Set("relief",keeper.Id);Add("handovers");
                            return relief.PersonalName+" accepted the vow.";
                        });
                    break;
                }
                case 612 when Busy&&Site() is {} site:
                    Offer("inlay","Reinforce the carving",
                        "Use three timber beside the marked building to extend the inscription by two days. The site must remain operational.",0,
                        V("inlay")>0||!sim.WorksLocal(site,R.Wood,3)?"One reinforcement per carving using three local timber.":null,
                        site.Health<sim.MaxStructureHealth(site)?82:0,()=>{
                            sim.SpendNear(Id,R.Wood,3,sim.BuildingEntrance(site));Add("days",2);Set("inlay",1);Add("reinforced");
                            return "The inscription will remain for two extra days.";
                        });
                    break;
                case 613 when Busy&&sim.CollectiveTown(n,V("rival")) is {} rival:
                    Offer("split","Share the crystal channel",
                        $"Spend four resonance and restore two loyalty at {rival.Name}. The former district loses no further loyalty during this allocation.",0,
                        V("charge")<4?"Gather four resonance first.":null,V("charge")>=V("days")+4?89:0,()=>{
                            Add("charge",-4);MandateLoyalty(rival,2);Set("rival",0);Add("splits");return "The former channel received a settlement.";
                        });
                    break;
                case 614 when Busy&&Site() is {} hall:
                    Offer("shelter","Stabilise the council hall",
                        "Use four local stone to restore up to twelve structural health and allow two extra days for renewal. The council must still sit twice.",0,
                        V("extension")>0||!sim.WorksLocal(hall,R.Stone,4)?"One extension per ember and four local stone required.":null,
                        V("days")<=2&&V("sittings")<2?94:0,()=>{
                            sim.SpendNear(Id,R.Stone,4,sim.BuildingEntrance(hall));hall.Health=Math.Min(sim.MaxStructureHealth(hall),hall.Health+12);
                            Set("extension",1);Add("days",2);Add("shelters");return "The council received a temporary extension.";
                        });
                    break;
                case 615 when Busy&&V("theme")==2:
                {
                    var recipient=sim.CareResident(n,V("dreamer"));var meal=sim.CollectiveMeal(n,recipient,3);
                    Offer("breakfast","Offer a harvest breakfast",
                        $"Use one surplus meal for {recipient?.PersonalName}. Hunger may improve, but the national harvest must still cover consumption.",0,
                        V("breakfast")!=0||recipient?.Hunger<15?"One serving for an active harvest wish.":meal.Reason,91,()=>{
                            Set("breakfast",1);return sim.CollectiveServe(n,recipient!,meal.Store,meal.Kind,"breakfasts");
                        });
                    break;
                }
                case 616 when Busy&&V("changes")>0:
                    Offer("reverse","Reverse the mirror’s interpretation",
                        "Switch between popular and treasury reflection for future decisions. Keep confidence already earned and give up one day of observation.",1,
                        V("reverse")>0||V("days")<2?"Once per session before its final day.":null,
                        Math.Abs(V("reflection")-S.Trust)>15?78:0,()=>{
                            Set("mode",3-V("mode"));Set("reverse",1);Add("days",-1);Add("reversals");return "The parallel assembly changed its rules.";
                        });
                    break;
                case 617 when Busy:
                {
                    var liaison=At(n.Capital).MinBy(c=>c.Happiness);
                    Offer("window","Open a market window",
                        $"Use four shadow to suspend the trade penalty for the remainder of this veil. Pay {liaison?.PersonalName} two gold to coordinate the opening.",2,
                        V("window")>0||liaison==null||V("shade")<4?"Needs four shadow and a local liaison.":null,
                        V("shade")>=12?85:0,()=>{
                            liaison!.Wealth+=2;Set("window",1);Add("shade",-4);Add("windows");return "Trade may resume during this veil.";
                        });
                    break;
                }
                case 618 when Busy&&Site() is {} hearth:
                    Offer("insulate","Insulate the winter hearth",
                        "Spend two timber beside the hall. Save one fuel on each of the next three winter reviews. The court still requires two real winter days.",0,
                        V("lined")>0||!sim.WorksLocal(hearth,R.Wood,2)?"One lining per heating cycle with two nearby timber.":null,
                        sim.CurrentSeason==Season.Winter&&V("fuel")<3*V("days")?86:0,()=>{
                            sim.SpendNear(Id,R.Wood,2,sim.BuildingEntrance(hearth));Set("insulation",3);Set("lined",1);
                            return "The hall was insulated.";
                        });
                    break;
                case 619 when Busy&&V("use")==2:
                {
                    var volunteers=At(n.Capital).OrderBy(c=>c.Happiness).Take(2+Grade).ToArray();
                    Offer("share","Share a workshop flare",
                        $"Use four light to give {volunteers.Length} nearby residents five happiness. This does not count as a ceremony.",0,
                        V("share")>0||V("light")<4||volunteers.Length<2?"A workshop flare requires four light and two volunteers.":null,
                        volunteers.Any(c=>c.Happiness<60)?82:0,()=>{
                            Add("light",-4);Set("share",1);Add("attendees",volunteers.Length);
                            foreach(var c in volunteers)c.Happiness=Math.Min(100,c.Happiness+5);return "The workshop opened to local visitors.";
                        });
                    break;
                }
                case 620 when Busy&&Site() is {} workshop&&Member("artisan") is {} artisan:
                    Offer("extra","Run an extra night shift",
                        $"Pay {artisan.PersonalName} two gold. Make one lantern at ten fatigue during a productive night. The festival still requires the correct lunar phase.",2,
                        V("extra")>0||!Night||artisan.Fatigue>=55||artisan.Activity!=Activity.Working||artisan.Workplace!=workshop.Id||
                        n.Production[V("product")]<=0||V("lanterns")>=8?"Requires a willing, rested worker on an active night shift.":null,
                        V("lanterns")<3?85:0,()=>{
                            artisan.Fatigue+=10;artisan.Wealth+=2;Add("lanterns");Set("extra",1);Add("overtime");return "One extra lantern was prepared.";
                        });
                    break;
                case 621 when Busy&&Site() is {} archive&&Member("narrator") is {} narrator:
                {
                    var student=At(archive.Position).Where(c=>c!=narrator).MinBy(c=>c.Age);
                    var record=sim.State.CitizenArchive.GetValueOrDefault(V("person"));
                    Offer("copy","Copy the ancestral account",
                        $"Use two timber beside the hall for {student?.PersonalName} to study {record?.Name}’s occupation. Gain {3+Grade} study without closing the memorial.",0,
                        student==null||record==null||record.Emigrated||record.Nation!=Id||V("copy")!=0||!sim.WorksLocal(archive,R.Wood,2)?
                        "A domestic record, local learner, two timber and an unused copy slot are required.":null,74,()=>{
                            sim.SpendNear(Id,R.Wood,2,sim.BuildingEntrance(archive));Set("copy",student!.Id);Add("study",3+Grade);student.Fatigue+=5;
                            if(sim.HasAges){var book=student.CareerStudy??=new(){Field=record!.ServiceDays>0?ResearchField.Military:ResearchField.Culture};
                                book.Work=Math.Min(1000000,book.Work+3+Grade);book.TrainedDay=sim.Day;}
                            return student.PersonalName+" copied an account of "+record!.Occupation+".";
                        });
                    break;
                }
                case 622 when Busy&&V("mask")!=15:
                {
                    var envoy=At(n.Capital).MaxBy(c=>c.Experience);
                    Offer("adjourn","Negotiate more assembly time",
                        $"Pay {envoy?.PersonalName} two gold and six fatigue for three extra days to find the remaining landscapes. All seats still require distinct hosts.",2,
                        envoy==null||V("adjourned")>0?"One rested envoy per assembly.":null,
                        V("days")<=3?88:0,()=>{
                            envoy!.Wealth+=2;envoy.Fatigue+=6;Set("adjourned",1);Add("days",3);Add("extensions");return "Each school received three more days.";
                        });
                    break;
                }
                case 623 when Busy&&Member("keeper") is {} watcher&&sim.HasFood:
                {
                    var herd=sim.Food.Wildlife.FirstOrDefault(g=>g.Id==V("wild"));
                    Offer("fieldbook","Keep an observation journal",
                        "Spend two timber near the keeper after a confirmed sighting. Gain three scholarship standing for an uninterrupted watch at a cost of six fatigue.",0,
                        V("journal")>0||V("observed")==0||watcher.Fatigue>=60||herd==null||herd.Claim!=0||herd.Count<V("base")||
                        watcher.Position.DistanceTo(herd.Position)>35+7*Grade||sim.VisibilityAt(Id,herd.Position)!=Sight.Visible||
                        !sim.CanPayNearby(Id,new(){[R.Wood]=2},watcher.Position)?"Needs a rested observer, two local timber and an undisturbed visible herd.":null,
                        V("observed")>=2?80:0,()=>{
                            sim.SpendNear(Id,R.Wood,2,watcher.Position);Set("journal",watcher.Id);watcher.Fatigue+=6;return "The keeper started a journal.";
                        });
                    break;
                }
                case 624 when Free&&Site("yard") is {} yard:
                    Offer("brace","Fit a timber counterweight",
                        "Use four timber at the anchor yard for three lift. Once per stone installation. A patrol still needs a staffed elevated tower.",0,
                        V("brace")>0||V("lift") is <1 or >13||!sim.WorksLocal(yard,R.Wood,4)?"Needs an idle anchor, four timber and room for three lift.":null,
                        V("lift")<12&&n.Amount(R.Stone)<6?91:0,()=>{
                            sim.SpendNear(Id,R.Wood,4,sim.BuildingEntrance(yard));Add("lift",3);Set("brace",1);Add("braces");return "The counterweight was fitted.";
                        });
                    break;
                case 625:
                {
                    var volunteer=Pool().Where(c=>c.Fatigue>=20).MaxBy(c=>c.Fatigue);
                    Offer("rest","Return a borrowed hour",
                        $"Release four moments to give {volunteer?.PersonalName} twenty rest. Stabilise the reservoir and pause collection for two days.",0,
                        V("moments")<4||V("cool")>0||volunteer==null?"Needs four moments, no cooling period and a tired volunteer.":null,
                        V("risk")!=0?92:0,()=>{
                            Add("moments",-4);Set("risk",0);Set("cool",2);CareBenefit(volunteer!,0,20);Add("hours");
                            return volunteer!.PersonalName+" received rest without a change to the clock.";
                        });
                    break;
                }
            }
        }
    }
}
