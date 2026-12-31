namespace Sovereign.Core;

// Empty registers from earlier campaigns remain valid. People may have left
// office between reviews, so validate the contract here and availability live.
internal static class SeatPalaceRules
{
    internal static void Validate(SeatState s,int day)
    {
        int V(string key)=>s.Read(key);
        bool Office(int id)=>id>0&&Enum.IsDefined((Portfolio)(id-1));
        void Need(bool valid)
        {
            if(!valid)throw new InvalidDataException($"Invalid court commitment for {s.Number:000}.");
        }
        if(s.Number==16)
        {
            int due=V("palaceDue"),tier=V("palaceTier"),a=V("palaceInc"),b=V("palaceRival"),w=V("palaceWitness");
            if(due==0)Need(tier==0&&a==0&&b==0&&w==0&&V("palaceOffice")==0&&V("palaceTown")==0&&
                V("palaceTerm")==0&&V("palaceAppointed")==0&&V("palaceTest")==0);
            else Need(due>0&&due<=day+5&&tier is >=1 and <=5&&a>0&&b>0&&a!=b&&V("palaceTerm")>0&&
                Office(V("palaceOffice"))&&V("palaceAppointed")>=0&&V("palaceAppointed")<=day&&V("palaceTest") is 0 or 1&&
                (tier==2?V("palaceTown")>0:V("palaceTown")==0)&&(tier==5?w>0&&w!=a&&w!=b:w==0));
            int rulings=V("palaceRulings"),service=V("palaceService");
            Need(V("palaceLapses")>=0&&V("palaceRotations")>=0&&V("palaceRotations")<=rulings&&
                V("palaceOverrides")>=0&&V("palaceOverrides")<=rulings&&service is >=0 and <=10&&(due==0||service==0));
            if(rulings==0)Need(V("lastOffice")==0&&V("lastWinner")==0&&V("lastLoser")==0&&V("lastRuling")==0&&service==0);
            else Need(Office(V("lastOffice"))&&V("lastWinner")>0&&V("lastLoser")>0&&V("lastWinner")!=V("lastLoser")&&
                V("lastRuling")>0&&V("lastRuling")<=day);
        }
        else if(s.Number==17)
        {
            int due=V("reviewDue"),tier=V("pilotTier"),a=V("pilotPerson"),b=V("pilotFellow"),w=V("pilotPeer");
            if(due==0)Need(tier==0&&a==0&&b==0&&w==0&&V("pilotTown")==0&&V("pilotKind")==0&&V("pilotWork")==0);
            else Need(due>0&&due<=day+7&&tier is >=1 and <=5&&a>0&&b>0&&a!=b&&V("pilotTown")>0&&V("academies")>0&&
                V("pilotKind") is 1 or 2&&V("pilotWork")>=0&&V("pilotWork")<=(tier==1?3:tier==5?1:2)&&
                (tier==5?w>0&&w!=a&&w!=b:w==0)&&V("pilotDays")==0);
            int duration=V("pilotDays");
            Need(duration is >=0 and <=11&&V("pilotDelay")>=0&&V("pilotDelay")<=day+13&&
                V("localPilots")>=0&&V("failedPilots")>=0&&V("enactedPilots")>=0&&
                (duration==0?V("pilotLaw")==0:V("pilotLaw")==V("lastPilot")&&V("enactedPilots")>0));
            if(V("enactedPilots")+V("localPilots")==0)Need(V("lastPilot")==0&&V("lastPilotDay")==0&&V("lastPilotTown")==0&&V("lastFellow")==0);
            else Need(V("lastPilot") is 1 or 2&&V("lastPilotDay")>0&&V("lastPilotDay")<=day&&V("lastPilotTown")>0&&V("lastFellow")>0);
        }
    }
}
