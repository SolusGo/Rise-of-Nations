namespace Sovereign.Core;

// A citizen may die, change allegiance or take office between the save and
// the next daily review. Validate the ledger itself, then recheck people
// and physical inventory at the point of execution.
internal static class SeatRegencyRules
{
    internal static void Validate(SeatState s,int day)
    {
        int V(string k)=>s.Read(k);
        if(s.Number==7)
        {
            int draft=V("unionDraft"),due=V("unionDue"),a=V("riverVoice"),b=V("hillVoice"),kind=V("unionKind"),until=V("unionUntil");
            if(V("river")>6||V("hill")>6||V("default") is <0 or >1||V("loan")==0&&V("default")!=0||
                V("cleared")<0||V("ratified")<0||V("lapsedDiets")<0||V("riverGrants")<0||V("hillGrants")<0||V("worksSessions")<0||
                draft is <0 or >3||kind is <0 or >3||draft==0&&(due!=0||a!=0||b!=0)||
                draft!=0&&(due<=0||due>day+7||a<=0||b<=0||a==b||a==V("guarantor")||b==V("guarantor")||kind!=0)||
                kind==0&&until!=0||kind!=0&&(until<=0||until>day+9||V("ratified")==0))
                throw new InvalidDataException("Invalid dual monarchy compact.");
        }
        if(s.Number==8)
        {
            int ward=V("ward"),guardian=V("guardian"),due=V("guardianDue"),seal=V("sealedWard");
            // A guardian can entrench before teaching a single lesson. All
            // four direct lessons can still be given before the council.
            if(V("lessons")>4||V("regent")>3+V("lessons")||V("orphan") is <0 or >1||V("handover")<0||
                V("heirStudy") is <0 or >2||V("accessionActive") is <0 or >1||V("regencyReigns")<0||V("wardAudits")<0||V("missedAudits")<0||
                guardian<0||guardian==0&&due!=0||guardian>0&&(ward<=0||ward==guardian||due<=0||due>day+7)||
                seal<0||seal>0&&(ward!=0||V("handover")==0||V("lessons")<2)||
                V("accessionActive")!=0&&(seal==0||V("regencyReigns")==0)||
                V("heirStudy")>0&&(V("lessons")==0||ward==0&&seal==0))
                throw new InvalidDataException("Invalid regency household.");
        }
    }
}
