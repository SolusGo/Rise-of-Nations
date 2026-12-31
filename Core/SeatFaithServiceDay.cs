namespace Sovereign.Core;

public sealed partial class Simulation
{
    // The primary decision is reviewed first. Only a work day, fulfilled oath or
    // serving recorded at that review may advance its dependent undertaking.
    private void FaithServiceDay(Nation n,int era,bool worked,int guest,bool oathKept)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        int a=V("riteA"),b=V("riteB");
        s.Add("riteDays",-1);
        bool last=V("riteDays")==0;
        Citizen? Volunteer(int id)=>SynodVolunteer(n,id);
        void Stop(string subject,string reason,int trust=0)=>ServiceResult(n,subject,reason,false,trust);
        void Finish(string subject,string result,int trust=0)=>ServiceResult(n,subject,result,true,trust);
        void Support(PoliticalInterest interest,int gain)
        {
            int i=(int)interest;
            s.Relations[i]=Math.Clamp(s.Relations[i]+gain,-30,30);
        }
        switch(s.Number)
        {
            case 151:
                if(V("site")!=a || !worked || Volunteer(b) is not {} patron || patron.Wealth<12)
                    Stop("Masons’ guild","Stonework or patronage stopped. No private donation taken.");
                else if(last)
                {
                    patron.Wealth-=2;
                    s.Add("fund",2);int extra=(2+era)*(V("generations")>0?2:1);
                    s.Set("work",Math.Min(36,V("work")+extra));
                    Finish("Masons’ guild",$"{patron.PersonalName} donated two gold to the continuing works.",2);
                }
                break;
            case 152:
                if(V("end")!=0 || V("guide")!=a || Volunteer(a) is not {} guide || Volunteer(b) is not {} pupil)
                    Stop("Teaching","A participant withdrew or a new retreat began.");
                else if(last)
                {
                    ServiceMood(guide,3+era);ServiceMood(pupil,3+era);
                    if(V("tradition")==1)Support(PoliticalInterest.Scholarship,5);
                    Finish("Teaching",$"{pupil.PersonalName} passed on a lesson from {guide.PersonalName}.",V("tradition")==2?3:0);
                }
                break;
            case 153:
                if(V("accord")==0 || V("senior")!=a || V("delegate")!=b || Volunteer(a) is not {} senior ||
                    Competitor(n,b) is not {} deputy || senior.Happiness+deputy.Happiness<120)
                {
                    s.Add("division",1);Stop("Joint circuit","The members could not deliver the compact. Mediation is available.");
                }
                else if(last)
                {
                    var first=Interest(senior);var second=Interest(deputy);
                    Support(first,4);if(first!=second)Support(second,4);
                    if(V("division")>0)s.Add("division",-1);
                    Finish("Joint circuit",$"{senior.PersonalName} and {deputy.PersonalName} heard their constituents.");
                }
                break;
            case 154 when last:
                if(V("due")!=0 || V("claim")!=a)Stop("Open test","The original test did not conclude.");
                else if(V("verified")>b)
                {
                    s.Legitimacy=Math.Min(100,s.Legitimacy+5);
                    Finish("Open test","The evidence held and restored five authority.");
                }
                else
                {
                    if(V("doubt")>0)s.Add("doubt",-1);
                    Stop("Open test","The evidence failed. Prior disclosure removed one doubt.");
                }
                break;
            case 155:
                int present=0;
                if(V("meeting")==0 && V("sealedCouncil")==b)
                    for(int i=0;i<4;i++)
                        if((a&(1<<i))!=0 && Volunteer(V("voice"+i)) is {} member && (int)member.Belief==i && member.Happiness>=60)
                            present|=1<<i;
                if(present!=a)Stop("Signatories","Participation changed. No community may speak for an absent representative.");
                else if(last)
                {
                    for(int i=0;i<4;i++)if((a&(1<<i))!=0)ServiceMood(Volunteer(V("voice"+i))!,3);
                    if(V("walkouts")>0)s.Add("walkouts",-1);
                    Finish("Signatories","Every invited community took part in the visits.",System.Numerics.BitOperations.PopCount((uint)a));
                }
                break;
            case 156:
                if(!last && V("oath")!=a || last && !oathKept || Competitor(n,b) is not {} resident)
                    Stop("Covenant bond","The promise or eligibility ended. Administrative costs consumed the bond.");
                else if(last)
                {
                    resident.Wealth+=4;
                    Finish("Covenant bond",$"{resident.PersonalName} received the four gold previously reserved.");
                }
                break;
            case 157:
                if(V("vault")!=a && V("vault")!=0)Stop("Custody agreement","The collection already moved.");
                else if(InstitutionSite(n,b) is not {} fallback || !FaithFallback(n,fallback))
                    Stop("Custody agreement","The alternative site ceased to be safe.");
                else if(V("atRisk")>0 || V("vault")==0)
                {
                    s.Set("vault",b);s.Set("atRisk",0);s.Set("guard",3);s.Add("rescued",1);
                    Finish("Custody agreement",$"The collection moved to safe site #{b} before the next review.",2);
                }
                else if(last)
                {
                    s.Set("guard",Math.Min(9,V("guard")+2));
                    Finish("Custody agreement","The collection stayed safe. Two guard days assigned.");
                }
                break;
            case 158:
                if(guest==0 || V("cook")!=a || Volunteer(b)==null)
                    Stop("Second table","The first table could not open or the additional volunteer withdrew.");
                else
                {
                    var extra=Trials(n).Where(c=>c.Id!=a && c.Id!=b && c.Id!=guest && c.Hunger>2).MaxBy(c=>c.Hunger);
                    var meal=CollectiveMeal(n,extra,2);
                    if(extra==null || meal.Reason!=null)Stop("Second table",meal.Reason??"No second guest.");
                    else
                    {
                        int meals=V("meals");
                        string detail=CollectiveServe(n,extra,meal.Store,meal.Kind,"meals");
                        if(V("meals")>meals)Finish("Second table",detail,1);else Stop("Second table",detail);
                    }
                }
                break;
            case 159:
                if(MissionStop(n,a) is not {} town || Volunteer(b) is not {} local || local.Position.DistanceTo(town.Center)>30)
                    Stop("Town liaison","The host or local contact is no longer available.");
                else if(last)
                {
                    town.Loyalty=Math.Min(100,town.Loyalty+3+era);
                    Finish("Town liaison",$"{local.PersonalName} continued the visit in {town.Name}.");
                }
                break;
            case 160:
                if(n.Leader?.Citizen!=a || V("figure")!=a || Volunteer(b)==null)
                    Stop("Open audience","A change of leader or listener ended the meeting.");
                else if(last)
                {
                    if((n.Ministry.Current?.Standing??0)+n.Ministry.Approval<105)
                        Stop("Open audience","The figurehead failed to win over the audience.",-2);
                    else
                    {
                        s.Set("following",Math.Min(100,V("following")+10+era));s.Set("fatigue",0);
                        Finish("Open audience","The leader prevailed. Public appearances resumed.");
                    }
                }
                break;
            case 161:
                if(V("falseAlarms")>b || V("deadline")!=0 || V("drills")==a && V("panic")==0)
                    Stop("Neighbourhood kit","The warning did not lead to an emergency. Supplies used in training.");
                else
                {
                    s.Set("panic",0);s.Set("response",Math.Min(8,V("response")+2));
                    Finish("Neighbourhood kit","The outpost provided relief and calmed local panic.",2);
                }
                break;
            case 162:
                if(V("festival")!=a || Volunteer(b)==null)Stop("Night vigil","Observation stopped before the chosen date.");
                else if(last && Day==a)
                {
                    s.Set("charts",Math.Min(4,V("charts")+1));s.Set("seasonal",Math.Max(V("seasonal"),2));
                    Finish("Night vigil","The observer confirmed the alignment. Hold the public gathering today.");
                }
                else if(last)Stop("Night vigil","The date no longer matches the observation.");
                break;
            case 163:
                if(V("reserve")!=a || !last && V("stewardship")==0 || Volunteer(b) is not {} watcher ||
                    watcher.Position.DistanceTo(n.Capital)>a)
                    Stop("Seasonal count","Coverage lapsed or the observer left the sanctuary.");
                else if(last)
                {
                    bool seen=NearbyWild(n.Capital,a).Any(g=>CanTrack(n.Id,g) && g.Position.DistanceTo(n.Capital)<=a);
                    Finish("Seasonal count",seen?"Visible wildlife confirmed during the count.":"No sightings confirmed. The survey is complete.",seen?4:2);
                }
                break;
            case 164:
                var past=State.CitizenArchive.GetValueOrDefault(a);
                var founder=State.Citizens.GetValueOrDefault(a);
                string? family=past!=null && past.Nation==n.Id && !past.Emigrated?past.Family:founder!=null && founder.Nation==n.Id?founder.Family:null;
                if(V("record")!=a || V("caretaker")!=b || Volunteer(b) is not {} keeper || family==null)
                    Stop("Family chronicle","The record, family or attendant changed.");
                else if(last)
                {
                    bool related=family.Length>0 && keeper.Family==family;
                    if(V("riteWins")<32)Record(HistoricalEventKind.Honour,n.Id,b,keeper.PersonalName,keeper.Position,
                        $"Preserved the memorial of {past?.Name??founder?.PersonalName}",a);
                    Finish("Family chronicle",$"{keeper.PersonalName} preserved a {(related?"family":"community")} record.",related?5:2);
                }
                break;
            case 165:
                if(V("institution")==0 || V("a")!=a || V("b")!=b)Stop("Joint outreach","The shared service closed.");
                else if(last)
                {
                    var patient=V("institution")==1?Trials(n).Where(c=>c.Id!=a && c.Id!=b && c.Unit==null && c.AgentMission==0).MinBy(c=>c.Health):null;
                    if(patient!=null)patient.Health=Math.Min(100,patient.Health+8+era);
                    if(V("institution")==2)Support(PoliticalInterest.Scholarship,5);
                    if(V("disputes")>0)s.Add("disputes",-1);
                    Finish("Joint outreach",V("institution")==2?"The travelling library won scholarly support.":"The clinic concluded its public health visits.",2);
                }
                break;
        }
    }
}
