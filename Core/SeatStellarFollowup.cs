using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void StellarChoices(Nation n,SeatBoard b,int grade)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        IEnumerable<Citizen> Local(Point at)=>Trials(n).Where(c=>ScienceWilling(c)&&c.Fatigue<60&&c.Position.DistanceTo(at)<=25+grade*5&&SameShore(c.Position,at));
        void Note(string detail)=>b.Describe(b.Title,b.Briefing+"\n"+detail);
        switch(s.Number)
        {
            case 626 when Person("wearer") is {} wearer:
                b.Offer("refit","Request a different aid",
                    $"With {wearer.PersonalName}’s consent, use one local iron to switch aid type. Spend two remaining days of service. No extra fitting or maintenance credit.",0,
                    V("service")<3||wearer.Happiness<60||V("refit")!=0?"Requires consent, three days of service and no previous refit.":
                    !CanPayNearby(n.Id,new(){[R.Iron]=1},wearer.Position)?"One iron needed near the participant.":null,
                    V("type")==2&&wearer.Fatigue>=40?12:0,()=>{
                        SpendNear(n.Id,R.Iron,1,wearer.Position);s.Set("type",3-V("type"));s.Add("service",-2);s.Set("refit",1);s.Add("changes",1);
                        return wearer.PersonalName+" chose a new fitting.";
                    });
                break;
            case 627 when V("flight")>0:
            {
                var analyst=Local(n.Capital).MaxBy(c=>Aptitude(c.Id));
                b.Offer("survey","Commission a mid-flight observation",
                    $"Pay {analyst?.PersonalName} two gold and six fatigue for a second observation. Lengthen the mission by one day. Successful analysis grants {4+grade} study.",2,
                    V("observer")!=0||V("flight")>=7||analyst==null?"One rested observer per launched mission, after the first flight day.":null,
                    V("flight")>=3?11:0,()=>{
                        analyst!.Wealth+=2;analyst.Fatigue+=6;s.Set("observer",analyst.Id);s.Add("flight",1);s.Add("surveys",1);
                        return analyst.PersonalName+" registered an additional observation.";
                    });
                break;
            }
            case 628 when V("core")>0:
            {
                int a=V("factory"),z=V("registry");
                b.Offer("balance","Transfer processing capacity",
                    $"Move one unit from {(a>z?"factory to registry":"registry to factory")} without changing total load. A balanced division supports both sectors.",0,
                    Math.Abs(a-z)<2||a+z>V("core")?"Needs at least two units of imbalance within the installed capacity.":null,10,()=>{
                        s.Add("factory",a>z?-1:1);s.Add("registry",a>z?1:-1);s.Add("transfers",1);return "Capacity transferred without new tasks.";
                    });
                break;
            }
            case 629 when Person("first") is {} first&&Person("second") is {} second&&V("vote")!=0:
            {
                var speaker=first.Happiness<second.Happiness?first:second;
                b.Offer("listen","Hear the dissenting delegate",
                    $"Give {speaker.PersonalName} a hearing. Restore twelve happiness during this turn. Agreement still requires a gap of twenty or less.",1,
                    V("heard")!=0||V("link")<2||Math.Abs(first.Happiness-second.Happiness)<10?"Needs two days left, an unused hearing and a gap of ten or more.":null,
                    Math.Abs(first.Happiness-second.Happiness)>20?11:0,()=>{
                        speaker.Happiness=Math.Min(100,speaker.Happiness+12);s.Set("heard",speaker.Id);s.Add("hearings",1);
                        return speaker.PersonalName+" spoke before the vote.";
                    });
                break;
            }
            case 630 when V("members")>0:
            {
                int count=V("members");
                bool Active(int index)
                {
                    int partner=V("member"+index)-1;
                    return HasDiplomacy&&ValidParties(n.Id,partner)&&!MayFight(n.Id,partner)&&!TradeRestricted(n.Id,partner)&&
                        LiveTreaties(n.Id,partner,TreatyKind.ResearchPact).Any();
                }
                for(int i=0;i<count;i++)
                {
                    int slot=i;bool active=Active(i);
                    b.Offer("remove-"+slot,"Release seat "+(slot+1),
                        "Withdraw a council seat without ending the underlying pact. Releasing the final seat cancels any project without a refund.",0,null,
                        !active&&count>1?10:0,()=>{
                            for(int j=slot;j+1<count;j++)s.Set("member"+j,V("member"+(j+1)));
                            s.Set("member"+(count-1),0);s.Add("members",-1);s.Add("released",1);
                            if(count==1&&V("work")>0){s.Set("work",0);s.Add("abandoned",1);}
                            return "The seat was released. Diplomacy remains unchanged.";
                        });
                }
                break;
            }
            case 631 when V("term")>=3&&MissionStop(n,V("last")) is {} district:
            {
                var liaison=Local(district.Center).Where(c=>AtHomeIn(c,district)).MinBy(c=>c.Wealth);
                b.Offer("redirect","Redirect regional investment",
                    $"Pay {liaison?.PersonalName} two gold to change the focus for the remaining term. Lose two days in the transfer. Do not count another plan.",2,
                    V("redirected")>0||liaison==null?"One local liaison per active mandate.":null,
                    V("focus")==2&&s.Census.Unhoused>0?10:0,()=>{
                        liaison!.Wealth+=2;s.Set("focus",3-V("focus"));s.Add("term",-2);s.Set("redirected",1);s.Add("revisions",1);
                        return district.Name+" changed the investment mandate.";
                    });
                break;
            }
            case 632 when Person("captain") is {} captain:
            {
                var apprentice=Local(captain.Position).Where(c=>c!=captain).MinBy(c=>c.Age);
                b.Offer("tutor","Teach the vessel log",
                    $"Use one reserve ration for {apprentice?.PersonalName}. A willing pupil takes the next stewardship and earns two experience on transfer. Six supplied days still apply.",0,
                    apprentice==null||V("rations")==0||Person("heir")!=null?"Requires a willing understudy and a spare ration.":null,
                    V("rations")>=7?12:0,()=>{
                        s.Add("rations",-1);s.Set("heir",apprentice!.Id);apprentice.Fatigue+=6;return apprentice.PersonalName+" studied the log.";
                    });
                break;
            }
            case 633 when InstitutionSite(n,V("plot")) is {} plot&&V("days")!=0:
            {
                var farmer=Local(plot.Position).Where(c=>c.Workplace==plot.Id&&c.Activity==Activity.Working).MinBy(c=>c.Fatigue);
                b.Offer("beds","Run a staffed restoration shift",
                    $"Pay {farmer?.PersonalName} two gold and eight fatigue to complete one day of recovery on site. Maintain the normal stock limit.",2,
                    farmer==null||V("beds")>0||V("days")<2||!SiteOperational(plot)?"One working farmer at the active site before the final day.":null,
                    V("days")>3?11:0,()=>{
                        farmer!.Wealth+=2;farmer.Fatigue+=8;s.Set("beds",farmer.Id);s.Add("days",-1);s.Add("shifts",1);
                        plot.CropStock=Math.Min(Rules.Buildings[B.Farm].Crops,plot.CropStock+1+grade);
                        return "The team completed an additional restoration shift.";
                    });
                break;
            }
            case 634 when V("days")>0:
            {
                var backup=ReviewSites(n.Id).FirstOrDefault(x=>x.Nation==n.Id&&x.Id!=V("base")&&x.Kind is B.School or B.ResearchInstitute or B.University&&SiteOperational(x));
                if(V("offline")!=0)Note("The service bonus is suspended until staff return or another station takes over.");
                b.Offer("handoff","Transfer the ground link",
                    $"Use one remaining service window at staffed station #{backup?.Id}. Preserve completed days and clear one missed day. Resume the service bonus.",0,
                    backup==null||V("windows")==0||V("offline")==0?"Requires a suspended service, spare window and staffed second station.":null,
                    14,()=>{
                        s.Set("base",backup!.Id);s.Add("windows",-1);s.Set("offline",0);s.Set("missed",Math.Max(0,V("missed")-1));s.Add("handoffs",1);
                        return "The backup station restored service without completing it.";
                    });
                break;
            }
            case 635 when V("founder")>0&&V("survey")>0:
            {
                var archivist=Local(n.Capital).Where(c=>c.Id!=V("founder")).MaxBy(c=>c.Age);
                b.Offer("plans","Entrust the observatory plans",
                    $"Pay {archivist?.PersonalName} two gold for a copy of the ruler’s survey. Save one preparation day and record a witness without counting succession.",2,
                    V("witness")!=0||archivist==null?"One local witness per venture.":null,V("survey")>=3?11:0,()=>{
                        archivist!.Wealth+=2;s.Set("witness",archivist.Id);s.Add("survey",-1);s.Add("copies",1);return archivist.PersonalName+" witnessed the plans.";
                    });
                break;
            }
            case 636 when V("heat")>=2:
                b.Offer("recycle","Reallocate a research block",
                    "Give up one block of the larger programme to restore one capacity and reduce heat by two. Lose the allocated work.",0,
                    V("pool")>=8||V("models")==V("planning")?"Needs unequal programmes and a free capacity slot.":null,
                    V("heat")>=5&&Math.Max(V("models"),V("planning"))>2?12:0,()=>{
                        s.Add(V("models")>V("planning")?"models":"planning",-1);s.Add("pool",1);s.Add("heat",-2);s.Add("recycled",1);
                        return "The larger programme released a block.";
                    });
                break;
            case 637 when V("term")>0&&Person("worker") is {} speaker:
                b.Offer("withdraw","Withdraw delegated authority",
                    $"Hear {speaker.PersonalName}’s objection, release the current term and return to a one-quarter proposal. Recover eight delegate happiness.",0,
                    speaker.Happiness>=65?"The delegate has raised no objection.":null,11,()=>{
                        speaker.Happiness=Math.Min(100,speaker.Happiness+8);s.Set("term",0);s.Set("share",1);s.Add("withdrawals",1);
                        return "The convention reopened under a smaller delegation.";
                    });
                break;
            case 638 when V("stock")>0:
            {
                var site=ReviewSites(n.Id).Where(x=>x.Nation==n.Id&&SiteOpen(x)&&x.Health<MaxStructureHealth(x)).MinBy(x=>x.Health);
                b.Offer("repair","Fit a spare component",
                    $"Give up one stocked component to restore up to {8+grade*3} structural health at building #{site?.Id}. The active production bonus falls with stock.",1,
                    site==null?"No damaged domestic structure is open.":null,V("stock")>=6?12:0,()=>{
                        site!.Health=Math.Min(MaxStructureHealth(site),site.Health+8+grade*3);s.Add("stock",-1);s.Add("repairs",1);return "The component was fitted.";
                    });
                break;
            }
            case 639 when V("travel")>1:
                b.Offer("recall","Recall the expedition",
                    $"Settle the expedition early for {V("cargo")-2} gold. Forfeit two capital and all projected profit. No successful voyage is recorded.",0,null,
                    n.Treasury<s.Reserve?13:0,()=>{
                        n.Store(R.Gold,V("cargo")-2,float.PositiveInfinity);s.Set("cargo",0);s.Set("travel",0);s.Add("recalls",1);return "The fund settled early.";
                    });
                break;
            case 640 when V("term")>1&&V("autonomy")==0&&MissionStop(n,V("region")) is {} province:
            {
                var governor=Local(province.Center).Where(c=>AtHomeIn(c,province)&&c.Id!=n.Leader?.Citizen).MaxBy(c=>c.Experience);
                b.Offer("governor","Devolve the administration",
                    $"Appoint {governor?.PersonalName} for two gold. Relinquish central influence and receive the autonomous loyalty result while the governor remains eligible.",2,
                    governor==null||V("governor")!=0?"Requires an eligible local governor during a direct mandate.":null,
                    province.Loyalty<60?11:0,()=>{
                        governor!.Wealth+=2;s.Set("governor",governor.Id);s.Set("autonomy",1);s.Add("devolutions",1);
                        return province.Name+" accepted a resident governor.";
                    });
                break;
            }
        }
    }
}
