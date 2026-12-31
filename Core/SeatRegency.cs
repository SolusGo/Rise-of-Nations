namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void RegencyBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;var m=n.Ministry;
        int stage=RoyalStage(n);
        var ruler=State.Citizens.GetValueOrDefault(n.Leader?.Citizen??0);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int delta=1)=>s.Add(key,delta);
        void Leg(int delta)=>s.Legitimacy=Math.Clamp(s.Legitimacy+delta,0,100);
        void Trust(int delta)=>s.Trust=Math.Clamp(s.Trust+delta,0,100);
        Citizen? Officer(string key)=>Competitor(n,V(key));
        List<Citizen>? shortlist=null;
        List<Citizen> Pool()=>shortlist??=Trials(n);
        void Honour(Citizen? c,string reason)=>RoyalHonour(n,c,reason);
        void Decision(string id,string name,string effect,int price,int priority,Action apply,string? block=null)=>
            b.Offer(id,name,effect,price,block,priority,()=>{apply();return effect;});
        void CourtTitle(string title,string display,string achievement,bool earned,string? warning=null)
        {
            string period=stage switch{0=>"Early",1=>"Middle",2=>HasAges?"Industrial":"Timeless",3=>"Modern",_=>"Future"};
            b.Describe(title,display+$"\nAuthority {s.Legitimacy}   ·   Trust {s.Trust}   ·   {n.Leader?.Name??"Vacant"}   ·   {period} · {Policy(n.Id).Government.Succession}");
            b.Badge(achievement,earned);
            if(warning!=null)b.Warn(warning);
        }
        switch(s.Number)
        {
            case 7:
            {
                int gap=V("river")-V("hill"),loan=V("loan"),bridge=4+stage;
                var delegateFrom=Pool().FirstOrDefault(c=>c.Id!=ruler?.Id&&c.Id!=V("riverVoice")&&c.Id!=V("hillVoice"));
                CourtTitle("Twin exchequers",$"River treasury {V("river")}   ·   Hill treasury {V("hill")}   ·   Joint works {V("common")}\nAdvance due {V("repay")}   ·   Guarantor {Officer("guarantor")?.PersonalName??"None"}   ·   Repaid {V("cleared")}",
                    "Union by consent",V("common")>=2&&V("default")==0,V("default")>0?"A missed advance split the diets. Reconcile their accounts.":Math.Abs(gap)>=3?"Fiscal secession. Balance both treasuries.":null);
                foreach(string side in new[]{"river","hill"})
                    Decision(side,"Fund the "+side+" realm","Allocate one budget share. Matching shares finance joint works.",6,Math.Abs(gap)>=2&&V(side)==Math.Min(V("river"),V("hill"))?14:6-V(side),()=>Add(side),V(side)>=6?"The reserve is full.":null);
                Decision("join","Finance joint works","Spend a share in each realm for improved public construction. One project expires every fifth day.",0,V("common")==0||V("unionUntil")>0?9:4,()=>{
                    Add("river",-1);Add("hill",-1);Add("common");Add("worksSessions");},Math.Min(V("river"),V("hill"))==0||V("default")>0||Math.Abs(gap)>=3?"Both treasuries must contribute and consent.":null);
                Decision("advance","Arrange a treasury advance",$"Move a share to the poorer realm. {delegateFrom?.PersonalName} guarantees repayment within {bridge} days.",0,Math.Abs(gap)>=3?12:0,()=>{
                    Add(gap>0?"river":"hill",-1);Add(gap>0?"hill":"river");Set("loan",gap>0?1:2);Set("repay",Day+bridge);Set("guarantor",delegateFrom!.Id);
                },Math.Abs(gap)<2||loan>0||V("default")>0||delegateFrom==null?"Needs two unmatched shares, a guarantor and no outstanding loan.":null);
                Decision("reconcile","Reconcile the two diets","Restore one share to the lender if there is room. Default adds 4 gold and forfeits the guarantor’s honour.",V("default")>0?9:5,13,()=>{
                    var signer=Officer("guarantor");if(V("default")==0)Honour(signer,"Guaranteed the interrealm budget.");else RoyalMood(signer,2);
                    string lender=loan==1?"river":"hill";if(V(lender)<6)Add(lender);
                    Set("loan",0);Set("repay",0);Set("default",0);Set("guarantor",0);Add("cleared");Trust(3);},loan==0?"No advances.":null);
                Decision("dissolve","Dissolve the joint commission","Forfeit excess shares and cancel advances at the cost of eight authority.",0,V("default")>0&&n.Treasury<9?12:0,()=>{
                    Set(gap>0?"river":"hill",Math.Min(V("river"),V("hill")));Set("loan",0);Set("repay",0);Set("default",0);Set("guarantor",0);Leg(-8);
                },loan==0&&Math.Abs(gap)<3?"No debt or fiscal dispute.":null);
                UnionBoard(n,b,stage);
                break;
            }
            case 8:
            {
                var ward=CrownCitizen(n,V("ward"));
                var youth=Pool().Where(c=>c.Id!=ruler?.Id&&c.Id!=m.Deputy).MinBy(c=>c.Age)??Pool().FirstOrDefault(c=>c.Id!=ruler?.Id);
                bool hereditary=Policy(n.Id).Government.Succession==SuccessionMode.Hereditary;
                bool named=hereditary||Policy(n.Id).Government.Succession==SuccessionMode.Appointment;
                int majority=V("majority"),term=6-stage;
                CourtTitle("Ward of the realm",$"Ward {ward?.PersonalName??"None"}   ·   Lessons {V("lessons")}   ·   Regent influence {V("regent")}\nCouncil majority day {majority}   ·   Handover count {V("handover")}   ·   Education {term} days",
                    "Peaceful handover",V("handover")>0,V("regent")>2?"Entrenched regent. Call the transfer council.":V("orphan")>0?"The ward cannot serve. Open a new wardship or dissolve the household.":null);
                void Nominate(Citizen c)
                {
                    EndGuardian(s);Set("accessionActive",0);Set("sealedWard",0);Set("heirStudy",0);Set("ward",c.Id);Set("lessons",0);Set("orphan",0);Set("majority",Day+term);Set("regent",0);Set("tutor",ruler!.Id);
                }
                Decision("ward","Nominate the youngest courtier",$"Prepare {youth?.PersonalName} for office over {term} days. Two lessons qualify them as deputy.",2,V("sealedWard")>0?0:8,()=>Nominate(youth!),
                    m.RegentFor>0?"Raise the protected heir instead.":youth==null||ward!=null?"Needs an open wardship and a candidate.":null);
                var child=CrownCitizen(n,m.CrownHeir);
                Decision("minor","Raise the named heir","Educate the minor named by a hereditary charter. Both adulthood and training must be complete before transfer.",2,10,()=>Nominate(child!),
                    !hereditary||child==null||child.Adult||ward!=null?"Designate a minor under a hereditary charter.":null);
                Decision("teach","Delegate a state lesson","Teach the ward. Regent influence rises, happiness +2 and recovery +3%.",4,V("lessons")<2?10:0,()=>{
                    Add("lessons");Add("regent");RoyalMood(ward,2);},ward==null||ward.Id==ruler?.Id||ward.Embarked!=0||V("lessons")>=4?"Select a ward with fewer than four lessons.":null);
                Decision("council","Convene the transfer council","Dismiss the regent's clients for 4 authority. The ward retains all training.",0,15,()=>{Set("regent",0);Leg(-4);},V("regent")<=2?"No entrenched regent.":null);
                Decision("transfer","Transfer the seal","Name the trained ward as deputy and, when permitted, heir. End regency influence.",0,12,()=>{
                    DesignateSuccessor(n.Id,ward!.Id,true);
                    if(named)DesignateSuccessor(n.Id,ward.Id);
                    Set("sealedWard",ward.Id);Set("tutor",0);EndGuardian(s);
                    Set("regent",0);Set("ward",0);Set("majority",0);Add("handover");Leg(5);Honour(ward,"Received the seal after completing the regency curriculum.");
                },V("guardian")>0?"Audit or discharge the guardian first.":m.RegentFor>0&&m.RegentFor!=ward?.Id?"The crown is held for a different heir.":ward==null||ward.Id==ruler?.Id||!ward.Adult||ward.Embarked!=0||Day<majority||V("lessons")<2||V("regent")>2?"Requires an eligible adult, two lessons, the majority date and an unopposed council.":null);
                Decision("dismiss","Dissolve the wardship","Return the seal and abandon the lessons. Authority −4.",0,V("orphan")>0?12:0,()=>{
                    EndGuardian(s);Set("tutor",0);Set("heirStudy",0);Set("orphan",0);Set("majority",0);Set("ward",0);Set("lessons",0);Set("regent",0);Leg(-4);},V("ward")==0&&V("orphan")==0?"No wardship.":null);
                WardBoard(n,b,stage,ward,named);
                break;
            }
        }
    }

    // Constitution changes retire local appointments. A ministry's legal
    // heir or deputy is governed by the succession charter, independently.
    private void CloseRegency(Nation n)
    {
        var s=n.Seat;
        if(s.Number==7&&(s.Read("unionDue")>0||s.Read("unionUntil")>0||s.Read("loan")>0))
            n.Ministry.Note(Day,"The joint commission closed. Its appropriations and credit lapsed without refunds.");
        if(s.Number==8&&s.Read("ward")>0)
            n.Ministry.Note(Day,"The court closed its wardship. The succession charter governs the seal.");
    }

    private void RegencyDay(Nation n)
    {
        var s=n.Seat;
        if(s.Number==7)
        {
            if(s.Read("common")>0&&Day%5==0)s.Add("common",-1);
            if(s.Read("loan")!=0&&s.Read("default")==0&&Day>s.Read("repay"))
            {
                s.Set("default",1);RoyalMood(Competitor(n,s.Read("guarantor")),-5);
                Minute(n,"Joint credit frozen","The lending diet rejected further projects.",-5);
            }
            UnionReview(n);
        }
        else WardReview(n);
    }
}

public sealed partial class NationPolicy
{
    private static void RegencyEffects(SeatState s,Action<NationEffect,float> change)
    {
        if(s.Number==7)
        {
            change(NationEffect.CivicBuilding,.05f*s.Read("common"));
            if(s.Read("default")>0||Math.Abs(s.Read("river")-s.Read("hill"))>=3)return;
            if(s.Read("unionKind")==1){change(NationEffect.Trade,.1f);change(NationEffect.Roadworks,.08f);}
            if(s.Read("unionKind")==2){change(NationEffect.Repairs,.15f);change(NationEffect.Training,.08f);}
            if(s.Read("unionKind")==3){change(NationEffect.Research,.1f);change(NationEffect.Hauling,.08f);}
        }
        else
        {
            change(NationEffect.Recovery,.03f*s.Read("lessons"));
            if(s.Read("ward")>0||s.Read("sealedWard")==0||s.Read("accessionActive")==0)return;
            if(s.Read("heirStudy")==1)change(NationEffect.Housebuilding,.09f);
            if(s.Read("heirStudy")==2)change(NationEffect.Influence,.09f);
        }
    }
}
