namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void SynodServiceDay(Nation n,int era,bool witnessed)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        int a=V("riteA"),b=V("riteB");
        s.Add("riteDays",-1);
        bool last=V("riteDays")==0;
        Citizen? Volunteer(int id)=>SynodVolunteer(n,id);
        void Stop(string subject,string reason,int trust=0)=>ServiceResult(n,subject,reason,false,trust);
        void Finish(string subject,string result,int trust=0)=>ServiceResult(n,subject,result,true,trust);
        switch(s.Number)
        {
            case 136:
                bool certain=a switch {1=>n.MealCoverage>=.99f,2=>s.Census.Unhoused==0,_=>EffectiveWageTax(n.Id)<=.14f};
                if(!certain || last)
                {
                    s.Set("authority",Math.Clamp(s.Read("authority",55)+(certain?8:-7),0,100));
                    if(certain)Finish("Daily scrutiny","The passage was honoured every day. Eight extra spiritual authority.");
                    else Stop("Daily scrutiny","The daily standard lapsed. Seven spiritual authority lost. The original reading still runs to its deadline.");
                }
                break;
            case 137:
                if(Volunteer(a) is not {} reader || V("copies")<b || !last && V("days")==0)
                    Stop("Public recital","A reader, protected shelf or volume was lost.");
                else if(last)
                {
                    s.Set("days",Math.Min(14,V("days")+3+era));SynodDivision(s,-2);ServiceMood(reader,3);
                    Finish("Public recital",$"{reader.PersonalName} completed the reading. Preservation extended.",2);
                }
                break;
            case 138:
                if(Competitor(n,a) is not {} patient || !SynodCareRange(n,patient,b,era))
                    Stop("Bedside care","The patient left the hospice catchment or the site closed.");
                else
                {
                    patient.Health=Math.Min(100,patient.Health+3+era);
                    if(last || patient.Health>=100)Finish("Bedside care",$"{patient.PersonalName} left aftercare with {patient.Health:0} health.");
                }
                break;
            case 139:
                if(V("abbot")!=a || V("discipline")!=1 || Volunteer(b)==null)
                    Stop("Garden class","The abbot, discipline or apprentice changed.");
                else if(last)
                {
                    s.Add("service",2+era);
                    Finish("Garden class",$"A second gardener trained. Earned {2+era} service days.");
                }
                break;
            case 140 when last:
                if(a==1?n.MealCoverage<.95f:n.Ministry.Approval<55)
                {s.Add("averted",1);Finish("Second sign","The auxiliary contingency covered an actual danger.",3);}
                else Stop("Second sign","The second contingency went unused.",-1);
                break;
            case 141:
                if(V("station")!=a || SynodHost(n,a) is not {} site || Volunteer(b) is not {} guide ||
                    guide.Position.DistanceTo(site.Position)>20+era*3)
                    Stop("Pilgrim escort","The guesthouse or volunteer is no longer available.");
                else if(last)
                {
                    SynodDivision(s,V("shrine")>0?-2:-1);ServiceMood(guide,3);
                    Finish("Pilgrim escort",$"{guide.PersonalName} relieved the guesthouse staff.");
                }
                break;
            case 142:
                if(V("proposal")!=0 || V("rule")!=a || Volunteer(b) is not {} moderator)
                    Stop("Minority report","New debate or withdrawal ended the hearing.");
                else if(last)
                {
                    SynodDivision(s,-3);ServiceMood(moderator,3+era);
                    Finish("Minority report",$"{moderator.PersonalName} brought dissenting concerns before the assembly.",2);
                }
                break;
            case 143:
                if(Volunteer(b)==null || !witnessed && (V("nominee")!=a || V("confirmed")==0))
                    Stop("Entrusted seal","The witness or recognised succession changed.");
                else if(witnessed || last)
                {
                    int authority=(3+era)*(witnessed?2:1);
                    s.Legitimacy=Math.Min(100,s.Legitimacy+authority);
                    Finish("Entrusted seal",witnessed?$"The heir took office before the witness. Gained {authority} authority.":$"The witness secured the seal. Gained {authority} authority.");
                }
                break;
            case 144 when last:
                string from="shrine"+(a-1),to="shrine"+(b-1);
                if(V(from)<=V(to))Stop("Shared tithe","The shortfall disappeared. No grant changed hands.");
                else
                {
                    s.Add(from,-1);s.Add(to,1);
                    Finish("Shared tithe","The senior shrine transferred a grant without intervention.",1);
                }
                break;
            case 145:
                if(V("rota")==0 || SynodHost(n,a)==null)
                    Stop("Work shelter","The rotation ended or the host hall closed.");
                else if(last)Finish("Work shelter","The temporary shelters have been dismantled.");
                break;
            case 146:
                if(V("electors")<2 || V("elector0")!=a || V("elector1")!=b || V("elected")>0 || Volunteer(a)==null || Volunteer(b)==null)
                    Stop("Disputation","The college changed or a winner was already selected.");
                else if(last)
                {
                    s.Set("accord",Math.Min(30,V("accord")+10));SynodDivision(s,-1);
                    Finish("Disputation","Electors agreed common terms without a political concession.");
                }
                break;
            case 147:
                if(V("envoy")!=a || V("guest")!=b || !last && V("days")==0 || last && !witnessed)
                    Stop("Common text","Publication stopped with the exchange. No new contact authorised.");
                else if(last)
                {
                    int partner=V("partner")-1;
                    ChangeRelation(n.Id,partner,2,0,"Common text");ChangeRelation(partner,n.Id,2,0,"Common text");
                    Finish("Common text","The teacher and host approved a bilingual account. Mutual trust improved.");
                }
                break;
            case 148:
                if(Volunteer(a) is not {} companion || !last && V("days")==0 || last && V("kept")<=b)
                    Stop("Shared observance","The vigil ended without a shared pledge.");
                else if(last)
                {
                    ServiceMood(companion,4+era);
                    Finish("Shared observance",$"{companion.PersonalName} celebrated a promise kept.",2);
                }
                break;
            case 149:
                if(V("chair")!=a || V("days")>0 || Volunteer(V("prior"+(a-1)))==null || Volunteer(V("prior"+(b-1)))==null)
                    Stop("Exchange of priors","The chair, common service or availability of the orders changed.");
                else if(last)
                {
                    s.Set("chair",b);s.Set("run",0);s.Add("duties"+(b-1),2+era);SynodDivision(s,-3);
                    Finish("Exchange of priors","The visiting order completed service and assumed the chair.");
                }
                break;
            case 150:
                if(Volunteer(b)==null || V("observer")!=b || !SynodPeace(n,a))
                {SynodDivision(s,1);Stop("Armistice watch","Neutral observation ended early. Publish a review to restore confidence.");}
                else if(last)
                {
                    var war=State.Wars[a];
                    ChangeRelation(war.Declarer,n.Id,3,0,"Observed armistice");
                    ChangeRelation(war.Defender,n.Id,3,0,"Observed armistice");
                    s.Set("standing",Math.Min(8,V("standing")+2));
                    Finish("Armistice watch","The peace held during independent observation. Regained two standing.",2);
                }
                break;
        }
    }
}
