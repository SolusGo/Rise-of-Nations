namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void EndGuardian(SeatState s)
    {
        s.Set("guardian",0);s.Set("guardianDue",0);
    }

    // A caretaker is a tutor until the existing succession machinery seats
    // that citizen as an actual regent. Studying never installs a new ruler.
    private Citizen? CourtGuardian(Nation n,int id)=>DietVoice(n,id) is {} c&&c.Id!=n.Seat.Read("ward")?c:null;
    private void RegencyAccession(Nation n,Citizen heir)
    {
        var s=n.Seat;
        if(s.Read("accessionActive")>0)return;
        s.Set("accessionActive",1);s.Add("regencyReigns",1);
        RoyalHonour(n,heir,"Received the crown after a supervised handover.");
        Minute(n,"The seal and the crown",heir.PersonalName+" took office. Their practical training now shapes the reign.",5);
    }

    private void WardReview(Nation n)
    {
        var s=n.Seat;
        if(s.Read("sealedWard")>0)
        {
            var heir=CrownCitizen(n,s.Read("sealedWard"));
            if(heir!=null&&n.Leader?.Citizen==heir.Id)RegencyAccession(n,heir);
            else if(heir==null||s.Read("accessionActive")>0||
                n.Ministry.Deputy!=heir.Id&&n.Ministry.CrownHeir!=heir.Id)
            {
                s.Set("accessionActive",0);s.Set("sealedWard",0);s.Set("heirStudy",0);
                Minute(n,"Seal returned","The graduate no longer holds the crown or a succession office.");
            }
        }
        if(s.Read("ward")==0)return;
        var ward=CrownCitizen(n,s.Read("ward"));
        if(ward==null||n.Leader?.Citizen==ward.Id)
        {
            bool ready=ward!=null&&s.Read("lessons")>=2&&s.Read("regent")<=2&&Day>=s.Read("majority");
            s.Set("ward",0);s.Set("majority",0);s.Set("regent",0);s.Set("tutor",0);EndGuardian(s);
            if(ready)
            {
                s.Add("handover",1);s.Set("sealedWard",ward!.Id);RegencyAccession(n,ward);
            }
            else
            {
                s.Set("orphan",ward==null?1:0);s.Set("lessons",0);s.Set("heirStudy",0);
                Minute(n,"Wardship ended",ward==null?"The ward is no longer available for instruction.":
                    "Accession overtook training. The new sovereign must establish an independent mandate.",-3);
            }
            return;
        }
        if(s.Read("guardian")==0)return;
        var guardian=CourtGuardian(n,s.Read("guardian"));
        bool overdue=Day>s.Read("guardianDue");
        if(!overdue&&guardian!=null)return;
        EndGuardian(s);
        if(overdue)
        {
            s.Set("regent",Math.Max(3,s.Read("regent")));s.Add("missedAudits",1);RoyalMood(ward,-4);
            Minute(n,"Accounts withheld","A caretaker’s clients entrenched themselves. Convene the transfer council.",-5);
        }
        else Minute(n,"Empty schoolroom","The guardian left the household. Appoint another or teach directly.",-2);
    }

    private void WardBoard(Nation n,SeatBoard b,int stage,Citizen? ward,bool named)
    {
        var s=n.Seat;var m=n.Ministry;int V(string key)=>s.Read(key);
        int due=V("guardianDue"),term=3+stage;
        bool studying=ward!=null&&ward.Id!=n.Leader?.Citizen&&ward.Embarked==0;
        var guardian=CourtGuardian(n,V("guardian"));
        var candidate=studying&&due==0?Trials(n).Where(c=>CourtGuardian(n,c.Id)!=null).MaxBy(c=>c.Age):null;
        var graduate=Competitor(n,V("sealedWard"));
        string study=V("heirStudy") switch{1=>"Public works",2=>"Protocol",_=>"General studies"};
        string badge=V("accessionActive")==1?" · in office":"";
        string guardianLine=due>0?$"Guardian {guardian?.PersonalName??"absent"} · audit by day {due}":"No temporary guardian";
        b.Describe(b.Title,b.Briefing+$"\n{guardianLine}   ·   {study}   ·   Graduate {graduate?.PersonalName??"none"}{badge}");
        string? unavailable=!studying?"Choose an available ward.":V("regent")>2?"Convene the transfer council first.":null;
        b.Offer("guardian","Appoint a household guardian",
            $"Give {candidate?.PersonalName??"an adult civilian"} charge of the curriculum for {term} days. Audit on time or face an entrenched council.",
            2,unavailable??(due>0?"Already under supervision.":candidate==null?"Need an independent, willing civilian.":null),
            V("lessons")==0&&V("heirStudy")==0?13:0,()=>{
                s.Set("guardian",candidate!.Id);s.Set("guardianDue",Day+term);
                return candidate.PersonalName+" took responsibility for "+ward!.PersonalName+". Audit by day "+(Day+term)+".";
            });
        string? tutor=due==0||guardian==null||Day>due?"Appoint a serving guardian first.":null;
        string? practical=unavailable??tutor??(V("heirStudy")>0||V("lessons")>=4?"Only one practical course per ward and four lessons in total.":null);
        void Qualify(int subject)
        {
            s.Set("heirStudy",subject);s.Add("lessons",1);s.Add("regent",1);RoyalMood(ward,3);
            RoyalHonour(n,guardian,"Supervised "+ward!.PersonalName+" in "+(subject==1?"district works.":"court protocol."));
        }
        var town=practical==null?VotingTowns(n).MinBy(t=>t.Loyalty):null;
        int loyalty=4+stage;
        b.Offer("wardWorks","Study district works",
            $"Use 2 capital wood on a supervised model. {town?.Name??"District"} loyalty +{loyalty}. Counts as a lesson and +1 influence. Housebuilding +9% if the graduate rules.",
            0,practical??(town==null?"No autonomous district.":CanPayNearby(n.Id,new(){[Resource.Wood]=2},n.Capital)?null:"Needs 2 unreserved wood at the capital."),
            town?.Loyalty<80?16:13,()=>{
                SpendNear(n.Id,Resource.Wood,2,n.Capital);MandateLoyalty(town!,loyalty);Qualify(1);
                return ward!.PersonalName+" presented a model to "+town!.Name+". Regional confidence improved.";
            });
        int ally=practical==null?RoyalAlly(n):-1;
        string guest=ally>=0?State.Nations[ally].Name:"the regional caucus";
        b.Offer("wardProtocol","Host a protocol lesson",
            $"Receive {guest}. "+(ally>=0?"Treaty partner trust +4.":"Regional support +5.")+
            " Counts as a lesson and +1 influence. National influence +9% if the graduate rules.",3,practical,ally>=0?17:14,()=>{
                if(ally>=0)ChangeRelation(ally,n.Id,4,-2,"Royal ward hosted a diplomatic delegation");
                else MandateRelation(s,(int)PoliticalInterest.Regional,5);
                Qualify(2);return ward!.PersonalName+" received "+guest+" on behalf of the court.";
            });
        b.Offer("audit","Publish the guardian’s accounts","Discharge the guardian, remove one influence and gain 3 trust. No lesson lost.",2,
            tutor??(V("lessons")==0?"Complete one lesson first.":null),due<=Day+1?20:13,()=>{
                s.Set("regent",Math.Max(0,V("regent")-1));s.Trust=Math.Min(100,s.Trust+3);
                s.Add("wardAudits",1);EndGuardian(s);RoyalMood(guardian,3);
                return guardian!.PersonalName+" presented the accounts and left the household in good standing.";
            });
        b.Offer("discharge","Discharge without an audit","Avoid a missed audit. Authority −3 and influence +1.",0,
            due==0||Day>due?"No current appointment.":null,due<=Day?15:0,()=>{
                EndGuardian(s);s.Legitimacy=Math.Max(0,s.Legitimacy-3);s.Add("regent",1);
                return "The appointment ended without a statement of accounts.";
            });

        // RetireLeader performs the real succession, history and office changes.
        // Both paths have the same eligibility and cooldown as the ministry.
        string? vacancy=n.Leader==null||n.Leader.SinceDay>=Day||m.LastElectionCall>0&&Day-m.LastElectionCall<4?
            "Let the current mandate settle.":m.Challenge!=null?"Resolve the confidence challenge first.":null;
        bool protectedChild=ward is {Adult:false}&&m.CrownHeir==ward.Id&&Policy(n.Id).Government.Succession==SuccessionMode.Hereditary;
        b.Offer("entrust","Give the guardian the regency",
            "Replace the deputy and retire. The guardian governs until the protected heir is 16. The crown then passes even if lessons are unfinished.",
            0,unavailable??tutor??vacancy??(!protectedChild||m.RegentFor>0?"Requires the designated minor under hereditary succession, before a regent takes office.":
                V("lessons")<1?"Supervise at least one lesson first.":null),n.Computer?17:0,()=>{
                DesignateSuccessor(n.Id,guardian!.Id,true);
                EndGuardian(s);s.Set("tutor",guardian.Id);
                RetireLeader(n.Id);
                return guardian.PersonalName+" governs for "+ward!.PersonalName+" until age 16.";
            });
        b.Offer("accession","Yield the crown to the graduate",
            "Retire in favour of the trained, designated heir. The practical course benefits last during this reign.",
            0,vacancy??(!named||m.RegentFor>0||graduate==null||graduate.Id!=m.CrownHeir||graduate.Id==n.Leader?.Citizen?
                "Transfer the seal and retain the graduate as designated heir under appointment or heredity.":null),n.Computer?14:0,()=>{
                RetireLeader(n.Id);
                RegencyAccession(n,graduate!);
                return graduate!.PersonalName+" succeeded the retiring sovereign.";
            });
    }
}
