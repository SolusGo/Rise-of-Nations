namespace Sovereign.Core;

internal static class SeatMandateReview
{
    // Check only state internal to each mandate. A serving person or location
    // can disappear between a decision and the next dawn review.
    internal static void Validate(SeatState s)
    {
        int V(string key)=>s.Read(key);
        bool Partial(string a,string b)=>(V(a)>0)!=(V(b)>0);
        bool bad=s.Number switch
        {
            67=>V("mandateTerm") is <0 or >8||Partial("mandateFounder","mandateTerm"),
            68=>V("mandateNext") is <0 or >3||V("mandateValue") is <0 or >7||
                Partial("mandateNext","mandateWitness")||Partial("mandateNext","mandateValue")||
                V("mandateNext")>0&&(V("chair")==0||V("mandateNext")==V("chair")),
            69=>Partial("mandateOmbud","reviewDue"),
            70=>V("relayDays") is <0 or >7||Partial("mandateHost","mandateOutpost")||
                Partial("mandateHost","relayDays")||V("mandateHost")>0&&V("mandateHost")==V("mandateOutpost"),
            71=>Partial("mandateTrustee","exitDue")||V("mandateTrustee")>0&&V("mandateWard")==0,
            72=>V("sealedFiles") is <0 or >6||Partial("mandateClerk","sealedFiles")||Partial("mandateClerk","docketDue"),
            73=>V("extraTalks") is <0 or >1||V("mandateSpeaker")>0&&V("member")==0,
            74=>V("reserveUnits") is <0 or >13||V("reserveUnits")>0&&(V("days")!=1||V("reserveUnits")>V("goal")),
            75=>Partial("mandateReader","reportDay")||V("scrutinised")<0||V("scrutinised")>V("expedited"),
            76=>V("bondLeft") is <0 or >6||Partial("mandateSurety","bondLeft")||Partial("mandateSurety","bondDue")||
                V("mandateSurety")>0&&(V("mandateViceroy")==0||V("mandateViceroy")==V("mandateSurety")),
            77=>V("reopened") is <0 or >1||V("mandateObserver")>0&&V("election")==0||V("witnessed") is <0 or >1||V("discrepancy") is <0 or >1||
                V("openVotes")<0||V("openVotes")>V("reportedVotes")||V("reportedVotes")>V("ballots")||
                V("discrepancy")==1&&(V("witnessed")==0||V("claimant")<=0||V("countTerm")<=0),
            78=>V("streak") is <0 or >2||V("mandateInspector")>0&&V("pledge")==0||
                V("streak")>0&&V("mandateInspector")==0,
            79=>V("mandateMentor")>0&&(V("mandateVeteran")!=V("mandateMentor")||V("mandateTrainee")==0||
                V("mandateTrainee")==V("mandateMentor")),
            80=>V("confirmed") is <0 or >1||Partial("mandateCustodian","signedDay")||Partial("mandateCustodian","confirmed"),
            _=>false
        };
        if(bad)throw new InvalidDataException($"Invalid mandate review {s.Number:000}.");
    }
}
