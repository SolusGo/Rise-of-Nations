namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class UtopiaOffice
    {
        void KeepCase()
        {
            // Pin the latest successful cohort. A failed later review cannot
            // lend its applicants the authority of the previous decision.
            (int x,int y,int z)=S.Number switch
            {
                566=>(V("target"),0,0),567=>(V("recipient"),V("site"),0),
                568=>(V("mediator"),V("partner"),V("agreement")),569=>(V("first"),V("second"),n.Research.Completed.Count),
                570=>(V("site"),V("farm"),Residents().FirstOrDefault(c=>c.Home==V("site"))?.Id??0),571=>(V("target"),V("low"),0),
                572=>(V("baseline"),0,0),573=>(V("tutor"),V("site"),V("class")),
                574=>(V("helper"),V("recipient"),0),575=>(V("writer"),V("partner"),V("translate")),
                576=>(V("artist"),V("site"),V("audience")),577=>(V("guest"),V("site"),0),
                578=>(V("seasons"),V("wild"),V("base")),579=>(V("client"),V("carer"),0),
                580=>(V("delegate"),V("guest"),V("partner")),_=>(0,0,0)
            };
            Set("awardA",x);Set("awardB",y);Set("awardC",z);
        }
    }

    private sealed partial class CivicObligation
    {
        int AverageMood=>S.Census.Adults>0?(int)(S.Census.Mood.Sum()/S.Census.Adults):0;
        int Friendship(int host,int guest,int other)
        {
            for(int i=0;i<4;i++)
                if(V("host"+i)==host && V("friend"+i)==guest && V("nation"+i)==other && V("term"+i)>0)return i;
            return -1;
        }
        bool SharedStudy(int p)=>sim.HasDiplomacy && Contact(p) && !sim.TradeRestricted(n.Id,p) && sim.LiveTreaties(n.Id,p,TreatyKind.ResearchPact).Any();
        internal void Utopia()
        {
            if(board==null){ReviewStandard(Last());return;}
            int x=V("awardA"),y=V("awardB"),z=V("awardC");
            bool open=V("days")==0 && V("risk")==0;
            switch(S.Number)
            {
                case 566:
                    Offer("sustain","Recheck the living standard","Meet the original food, housing and mood requirements every day. Keep two more influence days. A failed recheck ends the current dividend.",1,AverageMood>=x?80:0,
                        open && x>=60 && V("benefit")>=2,"Meet a living standard with two influence days remaining.",V("periods"),x);
                    break;
                case 567:
                    Offer("travel","Fund continued service access","Retain the original provider, housing and local access. Two gold from the fee go to the enrolled resident for travel.",2,80,
                        open && sim.CareResident(n,x)!=null && Site(y)!=null,"Close an access gap and retain the participant and provider.",V("gaps"),x,y);
                    break;
                case 568:
                    Offer("watch","Extend bilateral observation","Retain the same non-aggression pact and mediator. Both sides lose two grievance. A breach removes the active mediation bonus.",2,82,
                        open && Volunteer(x)!=null && Contact(y-1) && z>0 && V("benefit")>=3,"Observe a new pact and retain three days of benefit.",V("accords"),x,y,z,days:3,avoid:["observe-*"]);
                    break;
                case 569:
                    Offer("repeat","Repeat the discovery","Mentor and student check the completed research together. Both take six fatigue. Confirmation gives the student experience and adds study credits.",2,82,
                        open && Volunteer(x)!=null && Volunteer(y)!=null && z>0,"Share a completed discovery and retain the researchers.",V("discoveries"),x,y,z);
                    break;
                case 570:
                    Offer("footpath","Lay a garden footpath","Commit one stone and retain the occupied home, nearby working farm and food output. A public walking route improves resident happiness.",1,80,
                        open && z>0 && Has(Resource.Stone,1) && Site(x)!=null && Site(y)!=null && n.Production[(int)Resource.Food]>0,
                        "Complete a garden district and retain local stone and food output.",V("districts"),x,y,z,pay:()=>Pay(Resource.Stone,1));
                    break;
                case 571:
                    var hearing=Listener();
                    Offer("minority","Hear a low-morale resident","Meet a resident whose happiness is no higher than the last survey target plus ten. Maintain the survey’s minimum public mood. The resident earns four happiness and trust rises.",1,81,
                        open && x>0 && hearing!=null,"Win a public mandate and invite someone near or below its target.",V("mandates"),x,hearing?.Id??0,y);
                    Citizen? Listener()=>Volunteers().Where(p=>p.Happiness<=x+10).MinBy(p=>p.Happiness);
                    break;
                case 572:
                    Offer("timeuse","Audit protected rest","Keep output per adult at the improved baseline. Automatic workers must actually benefit from leave. Earn Labour support while preserving manual orders.",1,81,
                        open && x>0 && V("rests")>0,"Prove shorter hours with at least one beneficiary.",V("reductions"),x,days:3,avoid:["trial"]);
                    break;
                case 573:
                    Offer("refresher","Invite a returning class","Retain the teacher, venue and an attendee of the same age group. Restore at least five coverage days and deliver new education credits.",1,
                        V("fresh"+z)<6?85:0,open && Volunteer(x)!=null && Site(y)!=null && V("fresh"+z)<6,
                        "Complete a term and wait until its age group has fewer than six days of coverage.",V("terms"),x,y,z,avoid:["teach-*"]);
                    break;
                case 574:
                    Offer("thanks","Recognise a pantry helper","Keep both households nearby and fed. The original helper receives two gold from the public fee. No additional meal is removed.",2,82,
                        open && Volunteer(x)!=null && sim.CareResident(n,y)!=null,"Complete a household meal exchange and retain both participants.",V("exchanges"),x,y);
                    break;
                case 575:
                    Offer("seminar","Convene a joint seminar","Maintain the research pact and unrestricted exchange. A translated paper includes more readers. The original editor gains experience and diplomatic trust grows.",2,82,
                        open && Volunteer(x)!=null && SharedStudy(y-1),"Publish research with a continuing treaty partner.",V("papers"),x,y,z);
                    break;
                case 576:
                    Offer("catalogue","Prepare the gallery catalogue","Use a timber and retain the artist and public venue. The last exhibition audience determines Commerce support. No extra work leave is granted.",1,83,
                        open && Volunteer(x)!=null && Site(y)!=null && z>0 && Has(Resource.Wood,1),"Complete a residency with a public audience and one timber.",
                        V("works"),x,y,z,pay:()=>Pay(Resource.Wood,1));
                    break;
                case 577:
                    var guide=Volunteers().FirstOrDefault(c=>c.Id!=x);
                    Offer("welcomeclass","Introduce a local guide","Retain suitable housing, a volunteer guide and meals. An arrival studying a language makes progress without giving up their established origin.",1,79,
                        open && guide!=null && sim.CareResident(n,x)!=null && Site(y)!=null,"Secure a placement and retain a local volunteer.",
                        V("placements"),x,y,guide?.Id??0);
                    break;
                case 578:
                    Offer("buffer","Protect a renewal margin","Maintain a surplus above consumption or increase the observed wildlife count while factories stay below four pollution. Earn two more dividend days.",1,82,
                        open && V("benefit")>=3 && x>0 && (y!=0 || n.Production[(int)Resource.Food]>n.Consumption[(int)Resource.Food]),
                        "Complete an ecological season and preserve a positive margin.",V("seasons"),x,y,z,days:3);
                    break;
                case 579:
                    Offer("respite","Support the returning carer","Keep the recovering household sheltered and supplied. Confirm the care volunteer remains nearby, then relieve twelve fatigue and pay two gold for the completed visits.",2,83,
                        open && sim.CareResident(n,x)!=null && Volunteer(y)!=null,"Complete a recovery with the same carer.",V("recoveries"),x,y);
                    break;
                case 580:
                    Offer("penfriend","Exchange a second letter","Keep the original pair willing and mutually protected by a friendly pact. Continue visible correspondence and increase the link by three days, up to fourteen.",1,82,
                        open && x>0 && Friendship(x,y,z)>=0,"Complete an exchange and maintain the friendship.",V("links"),x,y,z,avoid:["renew"]);
                    break;
            }
        }

        void ReviewStandard(bool last)
        {
            switch(S.Number)
            {
                case 566:
                    if(S.Census.Adults<=0 || AverageMood<A || (int)MathF.Round(100*n.MealCoverage)<20+A || S.Census.Unhoused*100>S.Census.Adults*(75-A))
                    {Set("benefit",0);Result(false,"One of the three living standards fell below the pledge.");}
                    else if(last){Set("benefit",Math.Min(10,V("benefit")+2));Result(true,"The wellbeing standard held for two more days.");}
                    break;
                case 567:
                    if(sim.CareResident(n,A) is not {} resident || resident.Home<=0 || resident.Hunger>=15 || Site(B) is not {} site ||
                       resident.Position.DistanceTo(site.Position)>18+Grade*6)
                        Result(false,"The outreach service or the resident was out of reach.");
                    else if(last){resident.Wealth+=2;Result(true,"The resident earned a two-gold travel grant.");}
                    break;
                case 568:
                    if(Volunteer(A)==null || !sim.HasDiplomacy || !Contact(B-1) || !sim.LiveTreaties(n.Id,B-1,TreatyKind.NonAggression).Any(t=>t.Id==C))
                    {Set("benefit",0);Result(false,"The original observer or pact was lost.");}
                    else if(last)
                    {
                        sim.ChangeRelation(n.Id,B-1,1,-2,"Extended peace observation");sim.ChangeRelation(B-1,n.Id,1,-2,"Extended peace observation");
                        Result(true,"Both governments confirmed the continuing peace.");
                    }
                    break;
                case 569:
                    if(Volunteer(A) is not {} mentor || Volunteer(B) is not {} student || n.Research.Completed.Count<C)
                        Result(false,"The researchers could not verify the discovery.");
                    else if(last)
                    {
                        Work(mentor,6);Work(student,6);student.Experience=Math.Min(100,student.Experience+2);S.Add("credits",3+Grade);
                        Result(true,"The original discovery was confirmed without claiming another technology.");
                    }
                    break;
                case 570:
                    if(Site(A) is not {} home || Site(B)==null || sim.Workers(B)==0 || !sim.State.Citizens.TryGetValue(C,out var tenant) || tenant.Nation!=n.Id || tenant.Home!=A || tenant.Health<=0 || n.Production[(int)Resource.Food]<=0)
                        Result(false,"The district lost its occupied home, farm or food production.");
                    else if(last)
                    {
                        foreach(var neighbour in sim.CareNeighbours(n,home.Position,24+Grade*3).Where(c=>c.Home==A).Take(12))Mood(neighbour,5);
                        Back(PoliticalInterest.Regional,3);Result(true,"The footpath opened to the garden district.");
                    }
                    break;
                case 571:
                    if(Volunteer(B) is not {} listener || S.Census.Adults==0 || AverageMood<C)
                        Result(false,"The listener withdrew or public mood fell below the recorded low.");
                    else if(last){Mood(listener,4);Result(true,$"{listener.PersonalName} completed the hearing.",4);}
                    break;
                case 572:
                    float goods=0;
                    for(int i=0;i<n.Production.Length;i++)if(i!=(int)Resource.Gold)goods+=n.Production[i];
                    if(V("rests")==0 || (int)(100*goods/Math.Max(1,S.Census.Adults))<A)Result(false,"Rest or per-person productivity fell short.");
                    else if(last){Back(PoliticalInterest.Labour,4+Grade);Result(true,"Shorter working time survived a fresh productivity review.");}
                    break;
                case 573:
                    if(Volunteer(A) is not {} tutor || Site(B)==null){Result(false,"The tutor or teaching venue was lost.");break;}
                    var learner=sim._people.Around(tutor.Position,24+Grade*9).FirstOrDefault(c=>c.Id!=A && c.Nation==n.Id && c.Health>0 && c.Embarked==0 && c.Field is not {Captor:>=0} && c.AgentMission==0 && c.Migration==null && c.Happiness>=30 && c.Position.DistanceTo(tutor.Position)<=24+Grade*9 && c.Unit==null && c.Hunger<35 &&
                        (c.Adult?c.Age<sim.Rules.RetirementAge?1:2:0)==C);
                    if(learner==null)Result(false,"No member of the original age group could attend.");
                    else if(last)
                    {
                        Set("fresh"+C,Math.Max(5,V("fresh"+C)));S.Add("credits",2+Grade);Mood(learner,3);
                        Result(true,"Refresher attendance renewed this age group’s education coverage.");
                    }
                    break;
                case 574:
                    if(Volunteer(A) is not {} helper || sim.CareResident(n,B) is not {} family || helper.Hunger>=15 || family.Hunger>=15 ||
                        (helper.Household!=0 && helper.Household==family.Household) || helper.Position.DistanceTo(family.Position)>18+Grade*6)
                        Result(false,"The households separated, merged or faced renewed hunger.");
                    else if(last){helper.Wealth+=2;Mood(family,3);Result(true,"The original helper received recognition for one meal.");}
                    break;
                case 575:
                    if(Volunteer(A) is not {} editor || !SharedStudy(B-1))Result(false,"The pact or editorial partnership ended.");
                    else if(last)
                    {
                        editor.Experience=Math.Min(100,editor.Experience+1+C);Back(PoliticalInterest.Scholarship,2+2*C);
                        sim.ChangeRelation(B-1,n.Id,1+C,0,"Research seminar");Result(true,"The seminar concluded without counting another paper.");
                    }
                    break;
                case 576:
                    if(Volunteer(A)==null || Site(B)==null)Result(false,"The gallery or its artist became unavailable.");
                    else if(last){Back(PoliticalInterest.Commerce,1+C/5);Result(true,$"The catalogue reached the original audience of {C}.");}
                    break;
                case 577:
                    if(sim.CareResident(n,A) is not {} guest || guest.Home!=B || Site(B) is not {} shelter || Volunteer(C) is not {} guide ||
                        sim.Residents(B)>sim.Capacity(shelter) || guest.Hunger>=20 || n.MealCoverage<.9f)
                        Result(false,"Housing, meals or the volunteer guide became unavailable.");
                    else if(last)
                    {
                        if(guest.LearningLanguage is {} language && !guest.Speaks(language))guest.Integration=Math.Min(.99f,guest.Integration+.05f);
                        Mood(guest,4);Mood(guide,3);Result(true,"The host and arrival completed the welcome programme.");
                    }
                    break;
                case 578:
                    bool margin=B==0?Meals && n.Production[(int)Resource.Food]>n.Consumption[(int)Resource.Food]:
                        sim.HasFood && sim.Food.Wildlife.Any(w=>w.Id==B && sim.VisibilityAt(n.Id,w.Position)==Sight.Visible && w.Count>C && w.Count*3>=2*w.Capacity);
                    if(!margin || sim.CommerceHosts(n).Any(p=>p.Factory is {Pollution:>3}))Result(false,"Resource use or pollution consumed the margin.");
                    else if(last){Set("benefit",Math.Min(10,V("benefit")+2));Result(true,"Regeneration exceeded consumption for three consecutive days.");}
                    break;
                case 579:
                    if(sim.CareResident(n,A) is not {} client || client.Home==0 || client.Hunger>=20 || Volunteer(B) is not {} carer ||
                        client.Position.DistanceTo(carer.Position)>18+Grade*5 || !sim.SameShore(client.Position,carer.Position))
                        Result(false,"Household need returned or contact with the carer was lost.");
                    else if(last){Work(carer,-12);carer.Wealth+=2;Result(true,"The volunteer received rest and compensation.");}
                    break;
                case 580:
                    int slot=Friendship(A,B,C);
                    if(slot<0 || !Contact(C-1) || Volunteer(A)==null || sim.CareVolunteer(sim.State.Nations[C-1],B) is not {} friend ||
                        !sim.CanSeeCitizen(n.Id,friend))Result(false,"The friendship lost visibility, consent or diplomatic protection.");
                    else if(last){Set("term"+slot,Math.Min(14,V("term"+slot)+3));Result(true,"The exchange continued under the same agreement.");}
                    break;
            }
        }
    }
}
