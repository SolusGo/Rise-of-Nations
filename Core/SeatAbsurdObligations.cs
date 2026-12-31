namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class CivicObligation
    {
        int OfficeDistrict(int id)=>Enumerable.Range(1,3).FirstOrDefault(i=>V("seat"+i)==id && District(id)!=null);
        Building? PublicSite(BuildingKind kind,int district=0)=>sim.ReviewSites(n.Id).FirstOrDefault(site=>site.Nation==n.Id && site.Kind==kind &&
            (district==0 || site.Settlement==district) && Site(site.Id)!=null);
        internal void Absurd()
        {
            if(board==null){ReviewAbsurd(Last());return;}
            int level=sim.HasAges?Grade:2;
            switch(S.Number)
            {
                case 751:
                    var clerk=Volunteers().FirstOrDefault();
                    Offer("stamp","Certify the expired permit","Keep the file closed for two days while the registrar checks the recorded authorisation. Prefill form A for the next request. Attachments remain mandatory.",1,10,
                        V("valid")==0 && V("forms")==0 && V("service")!=0 && clerk!=null,
                        "Let a permit lapse and keep the register idle.",V("permits"),V("service"),clerk?.Id??0,avoid:["form"]);
                    break;
                case 752:
                    var officer=Volunteers().FirstOrDefault(p=>p.Id!=V("remedied"));
                    Offer("appeal","Review the promised remedy","Meet the same complainant and an independent volunteer. Retain the remedy below 25 fatigue. A late resolution recovers extra trust.",1,10,
                        Applicant(V("remedied")) is {Fatigue:<25} && officer!=null,"Resolve a complaint and retain a rested applicant and a second reader.",
                        V("settled"),V("remedied"),officer?.Id??0,V("late"));
                    break;
                case 753:
                    int branch=Enumerable.Range(0,3).FirstOrDefault(i=>(V("active")&(1<<i))!=0 && Site(V("site"+i))!=null,-1);
                    var postmaster=Volunteers().FirstOrDefault();
                    Offer("reply","Fund written replies","Retain the original collection point and a clerk. Pay two gold to the clerk and extend the quiet consultation by two days.",2,11,
                        branch>=0 && V("quiet")>=3 && postmaster!=null,"Send a written consultation and leave three days of service.",
                        V("letters"),branch<0?0:V("site"+branch),postmaster?.Id??0,branch<0?0:branch);
                    break;
                case 754:
                    Offer("picnic","Invite the pair back","Provide one surplus food for a small reunion with the last two guests. Reduce both participants’ fatigue and improve morale without duplicating introductions.",1,12,
                        V("links")>0 && Applicant(V("newA"))!=null && Applicant(V("newB"))!=null && Food(1),
                        "Introduce two willing guests and retain a spare serving.",V("links")+V("retired"),V("newA"),V("newB"),pay:()=>Pay(Resource.Food,1),avoid:["renew"]);
                    break;
                case 755:
                    int area=V("last");
                    var house=PublicSite(BuildingKind.House,area);var lane=PublicSite(BuildingKind.Road,area);
                    Offer("inspect","Inspect the winning district","Keep a house and road in the winning district intact. Commit one stone to gain Regional support and district loyalty.",1,11,
                        District(area)!=null && house!=null && lane!=null && Has(Resource.Stone,1),"Complete the district challenge and retain its infrastructure and one stone.",
                        V("wins"),area,house?.Id??0,lane?.Id??0,pay:()=>Pay(Resource.Stone,1));
                    break;
                case 756:
                    var offices=Enumerable.Range(1,3).Select(i=>V("seat"+i)).Where(i=>i!=0 && District(i)!=null).ToArray();
                    Offer("dispatch","Exchange office dispatches","Keep the same two settlements in charge. Use a timber to copy the register. Both gain loyalty and the operational capital stays in place.",1,11,
                        offices.Length>=2 && Has(Resource.Wood,1),"Seat two distinct offices and provide a timber.",
                        V("appointments"),offices.ElementAtOrDefault(0),offices.ElementAtOrDefault(1),pay:()=>Pay(Resource.Wood,1));
                    break;
                case 757:
                    var delegates=Volunteers().Take(2).ToArray();
                    Offer("brief","Prepare an overlapping handover","Have two delegates serve together until the papers are ready. Both take five fatigue. The next scheduled transfer is prepared without moving the deadline.",1,12,
                        V("left")>=3 && V("ready")==0 && delegates.Length==2,
                        "Complete one rotation with three days remaining and two delegates.",V("rotations"),delegates.ElementAtOrDefault(0)?.Id??0,delegates.ElementAtOrDefault(1)?.Id??0,V("current"),avoid:["handover"]);
                    break;
                case 758:
                    Offer("waymarks","Add road waymarks","Commit one timber. Retain the certified number of connected roads from the same starting point. Earn regional goodwill without another certificate.",1,11,
                        V("chain")>=3 && Site(V("start"))!=null && Has(Resource.Wood,1),
                        "Certify a continuous route and supply one timber.",V("certified"),Math.Min(24,3*V("certified")),V("start"),pay:()=>Pay(Resource.Wood,1),avoid:["mark"]);
                    break;
                case 759:
                    var recorder=Volunteers().FirstOrDefault();
                    Offer("audit","Check a hundred small things","Keep an independent counter and the same counting rule. Observe the daily cap over two reviews. Grant experience without crediting extra accomplishments.",1,11,
                        V("celebrations")>0 && recorder!=null,"Celebrate a real hundred and retain a witness.",
                        V("celebrations"),V("celebrations"),recorder?.Id??0,V("mode"),avoid:["mode"]);
                    break;
                case 760:
                    var judge=Volunteers().FirstOrDefault(c=>c.Id!=V("last"));
                    Offer("apology","Acknowledge the wait","Invite the last applicant and a reader to verify the actual waiting period. Transfer one gold from the fee for each day waited up to three.",Math.Clamp(V("lastWait"),1,3),10,
                        V("lastWait")>0 && Applicant(V("last"))!=null && judge!=null,
                        "Serve an applicant after at least one day and retain a reader.",V("served"),V("last"),judge?.Id??0,V("lastWait"));
                    break;
                case 761:
                    int helper=V("assisted");
                    Offer("repay","Return a volunteer’s favour","Keep the original resident and helper available. Pay the helper one gold and remove eight fatigue. The original favour remains the only quest credit.",1,12,
                        Applicant(V("helped"))!=null && Applicant(helper)!=null,"Complete a shared favour and retain both participants.",
                        V("favours"),V("helped"),helper);
                    break;
                case 762:
                    Offer("interview","Interview both contenders","Retain the winner and runner-up. The runner-up gains confidence and experience after the contest, without awarding any new titles.",1,11,
                        V("days")==0 && Applicant(V("winner"))!=null && Applicant(V("runner"))!=null,
                        "Complete a contest with an outright winner and both contenders available.",V("wins"),V("winner"),V("runner"),avoid:["enter"]);
                    break;
                case 763:
                    var school=PublicSite(BuildingKind.School);var pupil=Volunteers().FirstOrDefault();
                    Offer("graduate","Hold a graduation class",$"Keep the school, an instructor and three completed roads. The instructor gains {level+2} experience and the nation regains two training days.",1,10,
                        V("lessons")==3 && school!=null && pupil!=null,
                        "Complete the national tutorial and retain the school and instructor.",V("lessons"),school?.Id??0,pupil?.Id??0);
                    break;
                case 764:
                    var envoy=Volunteers().FirstOrDefault();
                    Offer("assurance","Seek assurances","Give back one dominance claim under civilian oversight. Keep meals and reserves, and avoid new claims until talks end. The active confrontation keeps its published pressure.",2,11,
                        V("claims")>0 && V("strain")==0 && envoy!=null && n.Treasury>=S.Reserve+2 && Meals,
                        "Survive a round with a claim to retire, no strain and a willing envoy.",
                        V("waves"),V("claims"),envoy?.Id??0,avoid:["claim"]);
                    break;
                case 765:
                    var archivist=Volunteers().FirstOrDefault();
                    Offer("register","File an ordinary explanation","Have a clerk review the last correctly explained incident over two days. Clear one wrong answer from the backlog. The calendar and live incidents continue as normal.",1,11,
                        V("explained")!=0 && archivist!=null,"Correctly explain an incident with an available clerk.",
                        V("normal"),V("explained"),archivist?.Id??0);
                    break;
            }
        }
        void ReviewAbsurd(bool last)
        {
            switch(S.Number)
            {
                case 751:
                    if(Volunteer(B)==null || V("forms")!=0 || V("service")!=A)Result(false,"A new application displaced the expired file.");
                    else if(last){Set("forms",1);Result(true,"Form A was prepared. File its attachments before another permit.");}
                    break;
                case 752:
                    if(Applicant(A) is not {Fatigue:<25} resident || Volunteer(B)==null)Result(false,"The complaint returned or the reader withdrew.");
                    else if(last){Mood(resident,3);Result(true,"The original remedy held through review.",C==1?4:2);}
                    break;
                case 753:
                    if(Site(A)==null || (V("active")&(1<<C))==0 || V("site"+C)!=A || Volunteer(B) is not {} postmaster)
                        Result(false,"The counter closed or the clerk left.");
                    else if(last){postmaster.Wealth+=2;Set("quiet",Math.Min(9,V("quiet")+2));Result(true,"Written replies earned two further consultation days.");}
                    break;
                case 754:
                    if(V("links")==0 || Applicant(A) is not {} first || Applicant(B) is not {} second)Result(false,"The guest list or original pairing was lost.");
                    else if(last){Work(first,-4);Work(second,-4);Mood(first,2);Mood(second,2);Result(true,"The reunion strengthened an existing friendship.");}
                    break;
                case 755:
                    if(District(A) is not {} town || Site(B)?.Settlement!=A || Site(C)?.Settlement!=A)Result(false,"The winning district lost its infrastructure.");
                    else if(last){MandateLoyalty(town,3);Back(PoliticalInterest.Regional,3);Result(true,"Both structures passed the inspection.");}
                    break;
                case 756:
                    if(OfficeDistrict(A)==0 || OfficeDistrict(B)==0)Result(false,"An office moved before the dispatch arrived.");
                    else if(last){MandateLoyalty(District(A)!,2);MandateLoyalty(District(B)!,2);Result(true,"Both regional offices acknowledged receipt.");}
                    break;
                case 757:
                    if(Volunteer(A) is not {} one || Volunteer(B) is not {} two || V("current")!=C || V("ready")>0)
                        Result(false,"The published schedule or preparation changed.");
                    else if(last){Work(one,5);Work(two,5);Set("ready",1);Result(true,"The next scheduled handover is prepared.");}
                    break;
                case 758:
                    if(V("start")!=B || V("chain")<A)Result(false,"The marked route was interrupted.");
                    else if(last){Back(PoliticalInterest.Regional,3);Result(true,$"The marks cover {A} connected roads.");}
                    break;
                case 759:
                    if(Volunteer(B) is not {} counter || V("mode")!=C || V("total")<A*100 || V("today")>(C==0?30:40))
                        Result(false,"The register changed before verification.");
                    else if(last){counter.Experience=Math.Min(100,counter.Experience+2);Result(true,"The cumulative count passed its cap check.");}
                    break;
                case 760:
                    if(Applicant(A) is not {} applicant || Volunteer(B)==null)Result(false,"The applicant or reader could not attend.");
                    else if(last){int refund=Math.Min(3,C);applicant.Wealth+=refund;Result(true,$"A wait of {C} days earned {refund} gold.");}
                    break;
                case 761:
                    if(Applicant(A)==null || Applicant(B) is not {} helper)Result(false,"The volunteer pair was unavailable.");
                    else if(last){helper.Wealth+=1;Work(helper,-8);Result(true,"The volunteer received rest and one gold.");}
                    break;
                case 762:
                    if(V("days")!=0 || Applicant(A)==null || Applicant(B) is not {} runner)Result(false,"A contestant left or a new competition began.");
                    else if(last){runner.Experience=Math.Min(100,runner.Experience+1);Mood(runner,5);Result(true,"The runner-up shared the story of the contest.");}
                    break;
                case 763:
                    if(Site(A)?.Kind!=BuildingKind.School || Volunteer(B) is not {} tutor ||
                        sim.ReviewSites(n.Id).Where(s=>s.Nation==n.Id && s.Kind==BuildingKind.Road && Site(s.Id)!=null).Take(3).Count()<3)
                        Result(false,"The graduation lost a teacher, school or road.");
                    else if(last)
                    {
                        tutor.Experience=Math.Min(100,tutor.Experience+2+(sim.HasAges?Grade:2));
                        Set("lesson",Math.Min(6,V("lesson")+2));Result(true,"The instructor completed the graduation course.");
                    }
                    break;
                case 764:
                    if(V("claims")!=A || Volunteer(B)==null || !Meals || !Solvent || V("strain")>0)Result(false,"The assurances failed before the claim could be retired.");
                    else if(last){S.Add("claims",-1);Result(true,"The retired claim will reduce pressure on future rounds.");}
                    break;
                case 765:
                    if(Volunteer(B)==null)Result(false,"The ordinary clerk was unavailable.");
                    else if(last){Set("wrong",Math.Max(0,V("wrong")-1));Result(true,$"Explanation {A} was filed. The next incident remains on schedule.");}
                    break;
            }
        }
    }
}
