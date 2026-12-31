using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void AssemblyOptions(Nation n,SeatBoard b,int age)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        bool busy=V("rcDays")>0;
        void Show(string text)=>RepublicTerms(n,b,text);
        void Option(string id,string title,string detail,int price,int score,string? blocked,Action apply)=>
            b.Offer(id,title,detail,price,blocked,score,()=>{apply();return detail;});
        if(V("rcRisk")>0)
        {
            b.Warn("A public undertaking failed. Publish the outcome before trying again.");
            Option("explain","Publish the outcome","Close the failed review and clear the influence penalty.",0,99,null,()=>Set("rcRisk",0));
        }
        switch(s.Number)
        {
            case 26:
            {
                string[] names=["homes","yards","market"];
                Show($"Speaker {RepublicCitizen(n,V("speaker"))?.PersonalName??"vacant"} · Hearings {V("hearings")} · Review {V("rcDays")} days · Civic works bonus {V("rcAid")} days. Hearings gain {age} points from wider access.");
                for(int index=0;index<3;index++)
                {
                    int ward=index+1;
                    var speaker=RepublicVolunteers(n).MaxBy(c=>ward==1?(c.Home==0?100:c.Happiness):ward==2?(c.Workplace!=0?100:c.Happiness):Math.Min(100,c.Wealth*10));
                    Option("hear-"+ward,"Hear the "+names[index]+" delegation",$"{speaker?.PersonalName} · Keep a seat and reach 60 support from happiness, seats and local demand in three days. Gain six caucus backing and 9% civic building.",1,3+V(names[index]),
                        busy || V("rcRisk")>0 || V("rcAid")>0 || speaker==null || V(names[index])==0?"Requires a represented ward and a free hearing.":null,()=>
                    {Set("speaker",speaker!.Id);Set("ward",ward);Set("rcDays",3);});
                }
                break;
            }
            case 27:
                Show($"Verified agreements {V("witnessed")} · Observation {V("rcDays")} days · Trade dividend {V("rcAid")} days. A treaty witness gains {3+age} trust.");
                foreach(var country in State.Nations.Where(x=>RepublicPartner(n,x.Id)).Take(5))
                {
                    var pact=LiveTreaties(n.Id,country.Id,TreatyKind.NonAggression).FirstOrDefault();
                    if(pact==null)continue;
                    Option("witness-"+pact.Id,"Invite "+country.Name,"Maintain neutrality and a signed non-aggression agreement for four days. Ease grievances and improve trade.",1,13,
                        busy || V("rcRisk")>0 || V("accords")<=V("witnessed") || V("compact")!=0 || pact.Id<=V("witness")?
                        "Need a new domestic accord and an unused non-aggression pact.":null,()=>
                    {Set("neutral",country.Id+1);Set("guarantee",pact.Id);Set("rcDays",4);});
                }
                break;
            case 28:
                Show($"Accessible radius {18+age*3} m · Extended by {V("sitting")} days. No worker will leave a manual assignment.");
                Option("recess","Extend the sitting","Keep the assembly open for two additional days while delegates travel.",1,11,
                    V("convene")==0 || V("sitting")>0?"Only once per sitting.":null,()=>Set("sitting",2));break;
            case 29:
            {
                Show($"Daily accrual cap {6+age} · Completed direct services {V("direct")} · Repair teams {V("teams")}/5 · Clinics {V("clinics")}/4.");
                foreach(var site in CommerceHosts(n).Where(x=>x.Kind!=B.Road && x.Improvement==null && x.Health<MaxStructureHealth(x)-1).Take(3))
                {
                    float restore=Math.Min(12+4*age,MaxStructureHealth(site)-site.Health);
                    Option("works-"+site.Id,"Repair "+site.Kind+" #"+site.Id,$"Use four service days and two nearby timber for {restore:0} structural health.",0,12,
                        V("service")<4 || !WorksLocal(site,R.Wood,2)?"Need four service days and two timber at this site.":null,()=>
                    {
                        SpendNear(n.Id,R.Wood,2,BuildingEntrance(site));site.Health+=restore;s.Add("service",-4);s.Add("spent",4);s.Add("direct",1);
                    });
                }
                var resident=Trials(n).Where(c=>CareReceiver(n,c) && (c.Health<95 || c.Fatigue>18)).MinBy(c=>c.Health-c.Fatigue);
                Option("visit","Send a care visitor",$"Spend three service days to help {resident?.PersonalName??"a resident"} recover {4+age} health and ten fatigue.",0,13,
                    resident==null || V("service")<3?"Need a resident in need and three service days.":null,()=>
                {CareBenefit(resident!,4+age,10);s.Add("service",-3);s.Add("spent",3);s.Add("direct",1);});
                Option("reserve","Return unused service days","Retire ten unused days to relieve pressure without counting them as completed work.",0,V("service")>=45?10:0,
                    V("service")<10?"Need ten unused days.":null,()=>s.Add("service",-10));
                break;
            }
            case 30:
                Show($"Expected turnout {ReferendumTurnout(n)}% · Minimum {V("turnoutFloor")}% · Last vote {V("support")}% on {V("participation")}% turnout. Outreach competes with debate time.");
                Option("outreach","Reach absent voters",$"Add {14+age*3} turnout points without changing preferences.",2,ReferendumTurnout(n)<50?14:0,
                    V("issue")==0 || V("outreach")>0?"Once per pending referendum.":null,()=>Set("outreach",14+age*3));
                break;
            case 31:
            {
                var member=CollectiveTown(n,V("member"));
                Show($"Member {member?.Name??"none"} · Local authority {V("autonomy")}/2 · Recoverable loyalty {3+age}. Shares are paid to a local representative. Debt stays with the member.");
                if(V("vacant")>0 && V("share")>0)b.Warn("The province lacks a local representative. Appoint a governor, settle a resident or withdraw.");
                foreach(int mode in new[]{1,2})
                    Option("powers-"+mode,mode==1?"Delegate local powers":"Centralise revenue powers",
                        mode==1?"Gain two happiness and two extra loyalty per transfer at the cost of 6% trade.":"Improve trade by 8% at the cost of two happiness and four local loyalty.",1,
                        mode==1 && V("autonomy")==0?6:0,V("share")==0 || member==null || V("autonomy")==mode?"Need a current member and a change of powers.":null,()=>
                    {Set("autonomy",mode);if(mode==2)member!.Loyalty=Math.Max(0,member.Loyalty-4);});
                Option("renegotiate","Negotiate a debt release",$"Write off remaining arrears. The member loses {7-age} loyalty and the cabinet loses six trust. End sharing.",0,
                    member==null || n.Treasury<V("arrears")?12:0,V("arrears")==0?"No arrears.":null,()=>
                {if(member!=null)member.Loyalty=Math.Max(0,member.Loyalty-7+age);s.Trust=Math.Max(0,s.Trust-6);Set("share",0);Set("variable",0);Set("autonomy",0);Set("arrears",0);Set("vacant",0);});
                break;
            }
            case 32:
            {
                var justice=RepublicVolunteers(n).MaxBy(c=>c.Age);
                Show($"Bench {RepublicCitizen(n,V("justice"))?.PersonalName??"vacant"} · Cases upheld {V("cases")} · Influence {V("rcAid")} days · Successful review earns {4+age} faction backing.");
                Option("bench","Submit a constitutional challenge",$"{justice?.PersonalName} will review fiscal compliance for three days. Keep the same precedent in force and end any contempt before judgement.",2,
                    V("writ")==0?8:0,busy || V("rcRisk")>0 || V("rcAid")>0 || justice==null || V("taxRuling")==0?"Need a precedent, justice and an open docket.":null,()=>
                {Set("justice",justice!.Id);Set("reviewLaw",V("taxRuling"));Set("rcDays",3);});
                break;
            }
            case 33:
                Show($"Partner {CollectiveTown(n,V("partnerTown"))?.Name??"none"} · Bilateral routes {V("joint")} · Search radius {45+age*5} m. Use construction controls to build a road.");
                foreach(var partner in VotingTowns(n).Where(t=>t.Id!=V("delegate")).Take(4))
                    Option("joint-"+partner.Id,"Invite "+partner.Name,"Require both municipalities to keep 45 loyalty. A successful route raises partner loyalty by three.",1,
                        partner.Loyalty>=50?8:0,V("due")==0 || V("partnerTown")>0?"Need an active host without a partner.":null,()=>Set("partnerTown",partner.Id));
                break;
            case 34:
                Show($"Coalition caucus {(s.Coalition<0?"none":((PoliticalInterest)s.Coalition).ToString())} · A successful vote adds {3+age} caucus backing.");
                Option("platform","Bind the vote to legislation","Pledge the coalition’s programme. Gain eight confidence points only while a law supporting the caucus is active.",0,9,
                    s.Coalition<0 || V("pledge")==s.Coalition+1?"Requires an unpledged governing coalition.":null,()=>Set("pledge",s.Coalition+1));break;
            case 35:
                Show($"Term {6+age} days · Draws {V("draws")} · Heard {V("heard")} · Excused absences {V("pardons")} · Completing a term gives {3+age} caucus backing.");
                Option("pardon","Review missed hearings","Publish an explanation for one vacant term. No proposal or attendance is credited.",1,13,
                    V("senator")>0 || V("draws")+V("handoffs")<=V("heard")+V("pardons")?"Only an unrepresented, closed term can be reviewed.":null,()=>s.Add("pardons",1));
                break;
        }
    }
}
