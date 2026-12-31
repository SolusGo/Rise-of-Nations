namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void RoyalHouseBoard(Nation n,SeatBoard b,Citizen[] candidates)
    {
        if(n.Leader is not {} office)return;
        var s=n.Seat;var m=n.Ministry;
        int R(string key)=>s.Read(key);
        int nobles=s.Read("nobles",50),frozen=R("sequestered"),active=R("estates")-frozen;
        bool regency=m.RegentFor>0;
        if(frozen>0)
        {
            b.Offer("confirmTitles","Confirm the disputed deeds",$"Return {frozen} estates to service. Each resumes harvest and rental income.",4*frozen,
                regency?"The regent must hold the estates in trust.":null,18,()=>{
                    s.Set("sequestered",0);
                    RoyalRecord(n,$"{frozen} suspended estates returned to the Crown.");
                    return "Royal title restored.";
                });
            b.Offer("releaseTitles","Release the land",$"Permanently surrender {frozen} estates. Recover four public trust but lose five noble loyalty.",0,
                regency?"Only the sovereign can release an estate.":null,12,()=>{
                    s.Set("sequestered",0);s.Set("estates",active);s.Set("nobles",Math.Max(0,nobles-5));s.Trust=Math.Min(100,s.Trust+4);
                    RoyalRecord(n,$"{frozen} suspended estates returned to the districts.");
                    return "The districts accepted release from royal dues.";
                });
        }
        if(regency)return;
        if(CrownCitizen(n,R("consort")) is {} spouse && CrownCitizen(n,office.Citizen) is {} sovereign && R("jointure")==0)
        {
            b.Offer("jointure","Sign a marriage settlement",
                $"Pay the consort six gold. Protect {spouse.PersonalName}’s descendants from estate suspension this reign, even if the consort dies. Noble loyalty +6, trust −3.",
                6,!WillSign(sovereign)||!WillSign(spouse)?"Both partners must still be free, willing, present and healthy.":null,
                R("juniorChild")!=0||nobles<65?9:2,()=>{
                    spouse.Wealth+=Policy(n.Id).ActionGold("jointure",6);
                    s.Set("jointure",spouse.Id);s.Set("nobles",Math.Min(100,nobles+6));s.Trust=Math.Max(0,s.Trust-3);
                    RoyalRecord(n,$"{spouse.PersonalName} secured inheritance rights for the consort’s branch.",spouse.Id);
                    return "The consort accepted a lifetime settlement. The order of succession is unchanged.";
                });
        }
        if(Policy(n.Id).Government.Succession is not (SuccessionMode.Appointment or SuccessionMode.Hereditary))return;
        bool hereditary=Policy(n.Id).Government.Succession==SuccessionMode.Hereditary;
        var heir=CrownCitizen(n,m.CrownHeir);
        var deputy=CrownCitizen(n,m.Deputy);
        int era=MandateEra(n);
        if(deputy==null||!WillSign(deputy)||deputy.Id==m.CrownHeir)
        {
            foreach(var steward in candidates.Where(c=>WillSign(c)&&c.Id!=m.CrownHeir).Take(2))
                b.Offer("steward"+steward.Id,"Appoint steward · "+steward.PersonalName,
                    "Name the ministry deputy. A willing steward can witness an oral settlement and may govern for a child until age 16.",0,
                    null,heir is {Adult:false}?19:era==0&&heir!=null?9:0,
                    ()=>DesignateSuccessor(n.Id,steward.Id,true)??steward.PersonalName+" accepted the stewardship.");
        }
        // A previously delegated fallback cannot displace a later direct
        // child. A player's own appointment, including a cadet, stays binding.
        bool fallback=heir!=null&&heir.Id==R("courtChoice");
        bool pendingLegacy=State.World.RoyalLegacy&&s.Legacy is {Track:1} register&&
            register.Victories.All(v=>v.Government!=1)&&
            (register.Holder!=office.Citizen||register.Term!=office.Sequence||
             register.ReignDays<SeatLegacy.MinimumReign||
             register.Roll.Count>=2&&register.Streak<SeatLegacy.FinalStreak);
        if(hereditary&&heir==null&&R("royalChild")==0&&CrownCitizen(n,R("cadet")) is {} cadet&&
            cadet.Id!=office.Citizen&&R("consort")!=cadet.Id&&CrownCitizen(n,R("cadetLink")) is {} link&&
            link.Parent==cadet.Id&&CrownCitizen(n,office.Citizen) is {} head&&head.Age>=55&&
            WillSign(cadet)&&MandateCivilian(cadet))
        {
            b.Offer("cadet"+cadet.Id,"Recognise a new house · "+cadet.PersonalName,
                $"Parent of {link.PersonalName}. An unrelated successor starts a new line. The presumptive heir may contest this choice.",
                0,null,!pendingLegacy&&n.Treasury>=s.Reserve+9?6:0,()=>{
                    if(DesignateSuccessor(n.Id,cadet.Id) is {} problem)return problem;
                    if(n.Computer||s.DelegateActions)s.Set("courtChoice",cadet.Id);
                    return cadet.PersonalName+" was nominated as a fallback.";
                });
        }
        foreach(bool junior in new[]{false,true})
        {
            var child=CrownCitizen(n,R(junior?"juniorChild":"royalChild"));
            if(child==null||child.Id==m.CrownHeir||child.Id==office.Citizen||!hereditary&&!child.Adult)continue;
            string source=junior?"Consort’s child":"Sovereign’s child";
            string regent=child.Adult?"The heir can take office immediately.":"A deputy or the next eligible adult will govern until age 16.";
            int priority=!junior&&(heir==null||fallback)&&(!pendingLegacy||heir==null&&child.Adult)?17:0;
            b.Offer("branch"+child.Id,source+" · "+child.PersonalName,
                $"Designate the eldest recorded child, age {(int)child.Age}. {regent} Displacing an existing claimant can open a petition.",
                0,null,priority,()=>DesignateSuccessor(n.Id,child.Id)??source+" nominated.");
        }
        int form=R("deedForm");
        if(form!=0)
        {
            string? risk=RoyalDeedRisk(n);
            // A long-lived ruler and a trained adult heir can consent to
            // handover before both are elderly. Leave the actual appointment
            // to ordinary leadership review, including any intervening loss.
            if(hereditary&&heir!=null&&R("deedHeir")==heir.Id&&heir.Parent==office.Citizen&&
               CrownCitizen(n,office.Citizen) is {} senior&&senior.Age>=55)
            {
                string? issue=office.NextDay!=0?"An accession is already scheduled.":
                    Day-office.SinceDay<CampaignDate.DaysPerYear?"Serve one full year first.":
                    !WillSign(senior)||!WillSign(heir)||!MandateCivilian(senior)||!MandateCivilian(heir)?
                        "Both must be willing, healthy civilian residents aged 18 or over.":
                    nobles<50||s.Trust<50||s.Legitimacy<55||m.Approval<40?"Restore loyalty 50, trust 50, authority 55 and approval 40.":
                    DynastyContested(s)||R("mourning")>0||frozen>0||m.DisputeUntil>Day||n.SeatLostDay>0?
                        "Recover the seat and settle mourning, title and succession disputes.":risk;
                b.Offer("retirement","Retire in favour of "+heir.PersonalName,
                    $"At age {(int)senior.Age} the ruler can give notice. The court reviews {heir.PersonalName} and the deed tomorrow under normal succession law.",
                    0,issue,n.Computer&&senior.Age>=58&&!pendingLegacy?14:0,()=>{
                        n.Leader=office with {NextDay=Day+1};
                        RoyalRecord(n,$"{office.Name} and {heir.PersonalName} consented to a transfer of the crown.",heir.Id);
                        return "The sovereign will retire tomorrow. The heir must remain eligible.";
                    });
            }
            b.Offer("revokeDeed","Cancel the inheritance deed",
                $"Withdraw {RoyalDeedName(form)}. Recover no fees and forgo training. The heir remains nominated.",0,null,
                risk!=null&&form==1?11:0,()=>{
                    EndRoyalDeed(s);return "The estates will pass under ordinary title.";
                });
            return;
        }
        string? block=heir==null?"Name an heir before settling the estates.":active==0?"Endow an estate first.":null;
        void OfferDeed(int kind,string id,int price,string terms,int witness=0,string? problem=null)
        {
            string label=RoyalDeedName(kind);
            string training=$"{DeedSkill(kind)} +{DeedTuition(kind)}";
            string effect=$"Settle {active} estates on {heir?.PersonalName??"a named heir"}. {terms} On success, {training}. A failed transfer suspends harvest and rent on these estates.";
            b.Offer(id,label,effect,price,block??problem,kind==6&&s.Trust<55?11:8,()=>{
                s.Set("deedHeir",heir!.Id);s.Set("deedCount",active);s.Set("deedForm",kind);s.Set("deedWitness",witness);
                if(kind==2)
                {
                    SpendNear(n.Id,Resource.Wood,2,n.Capital);
                    MandateLoyalty(State.Settlements[witness],-4);
                }
                if(kind is 3 or 5 or 6)s.Set("nobles",Math.Max(0,nobles-(kind==3?5:6)));
                RoyalRecord(n,$"{label} signed for {heir.PersonalName} covering {active} estates.",heir.Id);
                return label+" entered for "+heir.PersonalName+".";
            });
        }
        switch(era)
        {
            case 0:
                OfferDeed(1,"oathDeed",1,"A steward must remain available through succession. Success restores four noble loyalty.",
                    deputy?.Id??0,deputy==null||deputy==heir||!WillSign(deputy)?"Appoint a willing adult steward other than the heir.":null);
                break;
            case 1:
                var districts=VotingTowns(n).Where(t=>t.Residents>0).OrderByDescending(t=>t.Loyalty).ThenBy(t=>t.Id).Take(4).ToArray();
                if(districts.Length==0)
                    OfferDeed(2,"charterDeed",3,"Requires two wood and a populated district.",0,"Settle an independent district first.");
                foreach(var town in districts)
                    OfferDeed(2,"charterDeed"+town.Id,3,$"{town.Name} supplies the witnesses. Spend two wood and four district loyalty. Retain 45 loyalty through accession to recover eight.",town.Id,
                        town.Loyalty<49?"Requires at least 49 district loyalty.":!CanPayNearby(n.Id,new(){[Resource.Wood]=2},n.Capital)?"Two wood needed at the capital.":null);
                break;
            case 2:
                OfferDeed(3,"civilDeed",7,"Duplicated civil records survive loss of a witness. Noble loyalty −5.");
                break;
            case 3:
                OfferDeed(4,"publicDeed",4,"Public approval must remain at least 50 at accession. Success earns five public trust.",0,
                    m.Approval<50?"Restore public approval to 50 first.":null);
                break;
            default:
                OfferDeed(5,"strategyDeed",10,"Rehearse succession crises with the heir. Noble loyalty −6.");
                OfferDeed(6,"ethicsDeed",10,"Rehearse ethical dilemmas with the heir. Noble loyalty −6.");
                break;
        }
    }
}
