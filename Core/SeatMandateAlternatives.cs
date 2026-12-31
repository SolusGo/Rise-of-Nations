namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void MandateAlternatives(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Shift(string key,int delta,int max)=>Set(key,Math.Clamp(V(key)+delta,0,max));
        void Leg(int delta)=>s.Legitimacy=Math.Clamp(s.Legitimacy+delta,0,100);
        void Trust(int delta)=>s.Trust=Math.Clamp(s.Trust+delta,0,100);
        void Choice(string key,string label,string detail,int fee,int priority,Action apply,string? reason=null)
            =>b.Offer(key,label,detail,fee,reason,priority,()=>{apply();return detail;});
        switch(s.Number)
        {
            case 67 when V("mandateFounder")>0:
            {
                var founder=Competitor(n,V("mandateFounder"));
                if(founder==null||!MandateCivilian(founder)||founder.Hunger<10)break;
                Choice("bureau-meal","Supply the civilian delegate",
                    $"Provide two food from the capital to reduce {founder.PersonalName}’s hunger by 15. A special ration costs two Labour standing.",
                    0,founder.Hunger>=24?18:0,()=>{
                        SpendNear(n.Id,Resource.Food,2,n.Capital);founder.Hunger=Math.Max(0,founder.Hunger-15);
                        MandateRelation(s,(int)PoliticalInterest.Labour,-2);
                    },CanPayNearby(n.Id,new(){[Resource.Food]=2},n.Capital)?null:"Needs two food near the capital.");
                break;
            }
            case 68 when V("mandateNext")>0:
            {
                var incoming=V("mandateNext");
                Choice("void-pact","Negotiate release from rotation",
                    $"Release the witness and cancel the promise to the {MandateBranches[incoming]}. Add two exclusion to that branch and lose three authority. The current term keeps running.",
                    2,0,()=>{
                        Shift(MandateGrievances[incoming],2,12);Leg(-3);
                        Set("mandateNext",0);Set("mandateWitness",0);Set("mandateValue",0);
                    },s.Legitimacy<3?"Requires three authority.":null);
                break;
            }
            case 69 when V("mandateOmbud")>0:
                Choice("disclose","Open the complaints archive",
                    "Publish the aggregate complaints during the inquiry. Spend two authority, reduce protests by two and surrender two days of warrants. Keep enough time for the report.",
                    0,V("protests")>=6?16:0,()=>{
                        Shift("warrant",-2,9);Shift("protests",-2,10);Leg(-2);MandateRelation(s,(int)PoliticalInterest.Commerce,4);
                    },V("protests")<2?"At least two protests required.":V("warrant")-2<V("reviewDue")-Day?
                        "This would let warrants lapse before the report.":s.Legitimacy<2?"Requires two authority.":null);
                break;
            case 70 when V("relayDays")>0:
            {
                var host=MandateTown(n,V("mandateHost"));var town=MandateTown(n,V("mandateOutpost"));
                if(host==null||town==null)break;
                Choice("end-relay","Recall the travelling clerks",
                    $"Return administration of {town.Name} to the capital. Restore two loyalty in {host.Name} and lose three in {town.Name}. No relay credit or timber refund.",
                    0,host.Loyalty<40&&V("strain")==0?18:0,()=>{
                        MandateLoyalty(host,2);MandateLoyalty(town,-3);
                        Set("mandateHost",0);Set("mandateOutpost",0);Set("relayDays",0);
                    });
                break;
            }
            case 71 when V("mandateTrustee")>0:
            {
                var ward=MandateTown(n,V("mandateWard"));var delegatePerson=ActiveMandateCivilian(n,V("mandateTrustee"));
                if(ward==null||delegatePerson==null)break;
                Choice("ward-meeting","Hear the local successor",
                    $"Use one prepaid aid day to hold a meeting with {delegatePerson.PersonalName} in {ward.Name}. Gain six loyalty, add two petitions and retain the return deadline.",
                    1,ward.Loyalty<60&&V("petition")<=6?18:0,()=>{
                        Shift("aid",-1,12);Shift("petition",2,15);MandateLoyalty(ward,6);
                    },V("aid")<2?"Keep one aid day after the meeting.":ward.Loyalty>=75?"The ward is already ready for return.":null);
                break;
            }
            case 72 when V("mandateClerk")>0:
                Choice("recall-file","Reopen a sealed case",
                    "Return one case to the ordinary queue for a fresh hearing. Remove two graft now, leaving one fewer file for verification.",
                    2,V("graft")>=9?14:0,()=>{
                        Shift("sealedFiles",-1,6);s.Add("delays",1);Shift("graft",-2,20);
                    },V("sealedFiles")<2||V("delays")>=40||V("graft")<2?"Needs two sealed cases, two graft and space in the ordinary queue.":null);
                break;
            case 73 when V("mandateSpeaker")>0:
                Choice("extend-accord","Keep the minority delegation seated",
                    "Extend negotiations by two reviews once. The co-chair retains the same legislative demand. Lose two authority and add one walkout pressure.",
                    2,V("accord")==1&&V("estranged")<6?10:0,()=>{
                        s.Add("accord",2);Set("extraTalks",1);Leg(-2);Shift("estranged",1,12);
                    },V("extraTalks")>0||V("accord")>7||V("funded")>0||s.Statutes.ContainsKey(V("demand"))||
                        Competitor(n,V("mandateSpeaker"))==null||s.Legitimacy<2?
                        "An unsettled accord, a serving speaker, two authority and at most seven days left are required. One extension only.":null);
                break;
            case 74 when V("shift")!=0&&V("nextShift")!=0:
                Choice("drop-next","Cancel the queued shift",
                    $"Cancel the next {MandateGoods[V("nextShift")]} schedule and keep the current quota, output and any reserve. Lose two trust for the late change.",
                    0,0,()=>{Set("nextShift",0);Trust(-2);});
                break;
            case 75 when V("mandateReader")>0:
                Choice("yield-writs","Surrender unused writs at the hearing",
                    "Return all unused writs to the chamber. Recover two trust per writ. The independent report and its deadline remain in force.",
                    0,s.Trust<40?11:0,()=>{
                        Trust(2*V("writs"));s.Add("returnedWrits",V("writs"));Set("writs",0);
                    },V("writs")==0?"No unused writs.":null);
                break;
            case 76 when V("mandateSurety")>0&&V("arrears")>0:
            {
                var province=MandateTown(n,V("mandateProvince"));
                var signer=ActiveMandateCivilian(n,V("mandateSurety"));
                Choice("settle-arrears","Apply the guarantee to an old debt",
                    $"Collect one gold from {signer?.PersonalName??"the guarantor"} against existing arrears. Reduce both the debt and remaining guarantee by one. The guarantor loses two happiness.",
                    0,V("arrears")>=3&&V("bondLeft")>=2?9:0,()=>{
                        signer!.Wealth-=1;MandateMood(signer,-2);n.SetTreasury(n.Treasury+1);
                        s.Add("covered",1);s.Add("receipts",1);s.Add("arrears",-1);s.Add("bondLeft",-1);
                        if(V("bondLeft")==0)CloseMandateSurety(s);
                    },signer==null||province==null||signer.Wealth<2||V("bondLeft")<1||Day>V("bondDue")||V("grace")>0?
                        "Requires a live guarantee, a collecting province and two personal gold.":null);
                break;
            }
            case 77 when V("election")>0&&V("filter")>0:
                Choice("reopen-poll","Restore one ballot channel",
                    "Reverse one restriction and add one voting day for newly eligible voters. One reopening per ballot. The existing observer remains.",
                    2,V("unrest")>4?13:0,()=>{
                        Set("reopened",1);s.Add("election",1);s.Add("filter",-1);
                    },V("reopened")>0?"This ballot was already reopened.":V("election")>=4?"Allow one day of voting.":null);
                break;
            case 78 when V("pledge")>0&&V("mandateInspector")>0:
                Choice("concede","Admit the shortfall before inspection",
                    "Retract the pledge. Lose eight trust and three authority and add two lost face. The inspector records no achievement.",
                    0,0,()=>{
                        Set("streak",0);Set("mandateInspector",0);Set("pledge",0);Set("tour",0);
                        Shift("stigma",2,12);Leg(-3);Trust(-8);s.Add("retractions",1);
                    },n.Leader?.Citizen!=V("mandateMaker")||Day>=V("deadline")||MandateNeed(n,V("pledge"))>=V("target")?
                        "Only a serving sponsor with a current shortfall may retract the promise.":null);
                break;
            case 79 when V("mandateVeteran")>0&&V("mandateTrainee")==0:
            {
                var veteran=ActiveMandateCivilian(n,V("mandateVeteran"));
                if(veteran==null)break;
                Choice("mentor-rest","Reserve a recovery day for the mentor",
                    $"Pay three gold to reduce {veteran.PersonalName}’s fatigue by twelve. Retain the veteran for mentoring. Suspend the next call-up for two days.",
                    3,veteran.Fatigue>75?12:0,()=>{
                        veteran.Fatigue=Math.Max(0,veteran.Fatigue-12);Set("leave",2);
                    },veteran.Fatigue<12||V("leave")>0?"Needs twelve fatigue and a completed leave period.":null);
                break;
            }
            case 80 when V("confirmed")!=0:
            {
                var civil=MandateDelegate(n,V("mandateCustodian"));
                Choice("change-custodian","Transfer the civil record",
                    $"Entrust the charter to {civil?.PersonalName??"another civilian"}. Lose two public trust and retain the original date of assent.",
                    2,0,()=>{
                        Set("mandateCustodian",civil!.Id);Trust(-2);
                        MandateCredit(n,civil,"Accepted custody of the ratified charter.");
                    },civil==null||V("grants")!=7||V("vacuum")!=0||ActiveMandateCivilian(n,V("mandateCustodian"))==null?
                        "Requires a complete transfer and both civilian custodians.":null);
                break;
            }
        }
    }
}
