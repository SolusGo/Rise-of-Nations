using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private int ScienceGrade(Nation n)=>CurrentAge(n.Id) switch{>=14=>4,>=11=>3,>=8=>2,>=5=>1,_=>0};

    private static bool ScienceWilling(Citizen c)=>c.Embarked==0 && c.AgentMission==0 && c.Hunger<35 && c.Migration==null &&
        c.Health>=55 && c.Happiness>=48 && !c.Reserved && c.Unit==null;
    private Citizen? ScienceFellow(Nation n,int id)=>Competitor(n,id) is {} c && ScienceWilling(c)?c:null;
    private bool ScienceVisible(Nation n,Point at)=>VisibilityAt(n.Id,at)==Sight.Visible;
    private static string ScienceLocation(Point p)=>$"({p.X:0}, {p.Y:0})";
    private void ScienceBrief(Nation n,SeatBoard b,string title,string details,string goal,bool earned,string? crisis=null)
    {
        string age=ScienceGrade(n) switch {0=>"Field notes",1=>"Written proceedings",2=>"Printed journals",3=>"Research networks",_=>"Shared simulations"};
        b.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {age}\n{details}\nGoal · {goal}");
        b.Badge(goal,earned);
        if(crisis!=null)b.Warn(crisis);
    }

    private static int ScienceDiscipline(B kind)=>kind switch
    {
        B.Farm or B.Pasture or B.Windmill or B.GatheringCamp=>1,
        B.Toolworks or B.Foundry or B.Quarry or B.IronMine or B.Forge or B.PowerStation=>2,
        B.University or B.School or B.Observatory or B.ComputingCentre or B.ResearchInstitute or B.EldersCircle=>3,
        _=>0
    };
    private int ScienceMerit(Nation n,Citizen c)
    {
        if(!CanServe(c,n.Id) || c.Workplace==0 || !ScienceWilling(c) || CollectiveSite(n,c.Workplace) is not {} site ||
            ScienceDiscipline(site.Kind)==0 || c.LastTrade!=TradeAt(site.Kind))return 0;
        return 1+(c.Activity==Activity.Working?1:0)+Math.Min(3,(int)((c.CareerStudy?.Work??0)/40))+
            Math.Min(2,c.CareerStudy?.Discoveries??0);
    }

    // Projects use spare time. Nationally funded technology queues retain
    // their staff, funding, completion rules and course of study.
    private void ScienceBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int grade=ScienceGrade(n);
        var people=Trials(n).Where(ScienceWilling).ToArray();
        if(s.Number>=248){ScienceFieldwork(n,b,people,grade);new FieldEvidence(this,n,grade,b).Science(people);return;}
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        int days=V("days"),risk=V("risk");
        switch(s.Number)
        {
            case 241:
            {
                int count=V("fellows"),split=V("split");
                var next=people.Where(c=>Enumerable.Range(0,count).All(i=>V("scholar"+i)!=c.Id))
                    .OrderByDescending(c=>c.CareerStudy?.Work??0).ThenByDescending(c=>StaffedTier(c)).FirstOrDefault();
                string roll=string.Join(", ",Enumerable.Range(0,count).Select(i=>(ScienceFellow(n,V("scholar"+i))?.PersonalName??"vacant")+(i<split?" · soil":" · structures")));
                ScienceBrief(n,b,"Two research circles",$"Fellows {count}/4 · {roll}\nSoil studies {V("soil")}/12 · Structures {V("structures")}/12 · Joint publications {V("projects")} · Dispute {risk}/6\n"+
                    "Move the dividing line to allocate fellows. Trained scholars earn double credit. A neglected circle may suspend collaboration. A joint paper needs six points from each.",
                    "Publish three joint papers",V("projects")>=3,risk>=4?"A circle has lost representation. Share the next review or hold mediation.":null);
                b.Offer("fellowship","Offer a fellowship",$"{next?.PersonalName??"A willing resident"} joins the smaller group. Jobs and research orders remain unchanged.",3,
                    count==4 || next==null?"No open fellowship or volunteer.":null,count<2?95:count<4?61:0,()=>
                {Set("scholar"+count,next!.Id);Add("fellows");if(split*2<=count)Add("split");return $"{next.PersonalName} accepted the fellowship.";});
                foreach(bool soil in new[]{true,false})
                    b.Offer(soil?"soil":"structures",soil?"Shift one fellow to soil":"Shift one fellow to structures","One fellow changes projects. Existing research credit stays with each project.",0,
                        (soil?split==count:split==0)?"No transferable fellow.":null,(soil?split<count-split:split>count-split) && count>=2?82:0,()=>
                    {Add("split",soil?1:-1);return "The scholars agreed to reallocate work.";});
                b.Offer("publish","Publish the joint paper",$"Use six points from each group. Improve harvest and building for {5+grade} days.",1,
                    risk>=4 || V("soil")<6 || V("structures")<6?"Settle disputes and finish both studies.":null,88,()=>
                {Add("soil",-6);Add("structures",-6);Add("projects");Set("days",5+grade);return "The two circles published a joint paper.";});
                b.Offer("mediate","Mediate a research dispute","Spend two authority and clear the dispute.",0,risk==0?"No dispute.":null,risk>=4?96:0,()=>
                {Set("risk",0);s.Legitimacy=Math.Max(0,s.Legitimacy-2);return "Collaboration resumed.";});
                break;
            }
            case 242:
            {
                int tier=Math.Min(3,1+V("certificates"));
                bool Qualifies(Building x)=>tier switch
                {
                    1=>x.Kind is not (B.Road or B.Wall or B.Gate),
                    2=>Rules.Buildings[x.Kind].Seconds>=24,
                    _=>Rules.Buildings[x.Kind].Seconds>=38
                };
                var site=ReviewSites(n.Id).Where(x=>x.Nation==n.Id && x.Health>0 && !x.Complete && Qualifies(x)).MinBy(x=>x.Id);
                var examiner=ScienceFellow(n,V("examiner"));
                string target=tier switch{1=>"a new building",2=>"a project of 24 seconds or more",_=>"a project of 38 seconds or more"};
                ScienceBrief(n,b,"Engineering practicals",$"Examiner {examiner?.PersonalName??"vacancy"} · Stage {tier} · Enrolled site #{V("site")} · Inspection window {days} days · Certificates {V("certificates")}\n"+
                    $"Enrol {target} while unfinished. Preserve the building and its normal construction requirements. Finish with at least 90% structural integrity.",
                    "Pass the advanced engineering practical",V("certificates")>=3,risk>0?"An inspection failed. Conduct a safety review before enrolling another site.":null);
                var candidate=people.MaxBy(c=>ScienceMerit(n,c));
                b.Offer("examiner","Select a practical examiner",$"Appoint {candidate?.PersonalName??"a willing examiner"} for the next project.",1,
                    examiner!=null || candidate==null?"No vacancy or available examiner.":null,79,()=>
                {Set("examiner",candidate!.Id);return $"{candidate.PersonalName} will inspect the works.";});
                b.Offer("certify","Enrol a practical project",$"Inspect {site?.Kind.ToString()??target} within {12+grade-tier} days. Delayed completion suspends certification.",3,
                    examiner==null || days>0 || risk>0?"A free examiner and an open register are required.":site==null?"Begin construction of "+target+".":null,86,()=>
                {Set("site",site!.Id);Set("days",12+grade-tier);Set("extended",0);return $"{site.Kind} #{site.Id} enrolled for certification.";});
                b.Offer("extension","Authorise a second inspection","Allow three additional days and give up two authority.",1,days==0 || V("extended")!=0?"No eligible inspection.":null,days<=2?92:0,()=>
                {Set("extended",1);Add("days",3);s.Legitimacy=Math.Max(0,s.Legitimacy-2);return "A final inspection window opened.";});
                b.Offer("review","Conduct a safety review","Clear the suspension and elect a new examiner.",0,risk==0?"No failed project.":null,98,()=>
                {Set("risk",0);Set("examiner",0);return "Review completed. A new examiner may take office.";});
                break;
            }
            case 243:
            {
                int stations=V("stations");
                var site=CommerceHosts(n).Where(x=>x.Kind is B.TownHall or B.University or B.MeridianObservatory or B.Observatory &&
                    Enumerable.Range(0,stations).All(i=>V("sky"+i)!=x.Id)).OrderByDescending(x=>x.Kind is B.Observatory or B.MeridianObservatory).FirstOrDefault();
                var observer=people.MaxBy(c=>c.CareerStudy?.Work??0);
                var timber=CommerceStock(n,R.Wood,2);
                ScienceBrief(n,b,"The celestial almanac",$"Observatories {stations}/3 · Observer {ScienceFellow(n,V("observer"))?.PersonalName??"vacant"} · Nights {days} · Readings {V("readings")}/12 · Completed {V("campaigns")} · Drift {risk}/6\n"+
                    "Build rooftop observatories or use dedicated observatory sites for double readings. Nearby storms interrupt observations. Instruments drift after four watches.",
                    "Finish two celestial campaigns",V("campaigns")>=2,risk>=4?"The instruments have drifted. Recalibrate before the campaign expires.":null);
                b.Offer("observatory","Establish an observatory",$"Install instruments at {site?.Kind.ToString()??"a working site"} using two local wood.",4,
                    site==null || stations==3?"No unused host or station capacity.":timber.Problem,77,()=>
                {if(!timber.Debit())return "Instrument delivery interrupted.";Set("sky"+stations,site!.Id);Add("stations");return $"Observatory opened at {site.Kind} #{site.Id}.";});
                b.Offer("watch","Begin a long observation campaign",$"{observer?.PersonalName??"An observer"} gathers twelve readings over {17+grade} days.",2,
                    stations==0 || observer==null || days>0?"A free observatory and observer are needed.":null,82,()=>
                {Set("observer",observer!.Id);Set("days",17+grade);Set("readings",0);return "A celestial survey began.";});
                b.Offer("calibrate","Recalibrate instruments","Clear drift without losing readings.",1,risk==0?"No drift.":null,risk>=3?96:0,()=>
                {Set("risk",0);return "Instruments aligned.";});
                b.Offer("defer","Defer the campaign","Return the observer and abandon unfinished readings.",0,days==0?"No current campaign.":null,
                    V("observer")>0 && ScienceFellow(n,V("observer"))==null?94:0,()=>{Set("observer",0);Set("days",0);Set("readings",0);return "The observer was released.";});
                break;
            }
            case 244:
            {
                int count=V("varieties");
                var gardener=people.FirstOrDefault();
                var plot=CommerceHosts(n).Where(x=>x.Kind is B.Farm or B.TownHall).OrderByDescending(x=>x.Kind==B.Farm).FirstOrDefault();
                var garden=CollectiveSite(n,V("garden"));
                var record=SciencePlants(n).FirstOrDefault(p=>Enumerable.Range(0,count).All(i=>V("plant"+i)!=p.Key));
                string labels=string.Join(", ",Enumerable.Range(0,count).Select(i=>SciencePlantName(V("plant"+i))));
                ScienceBrief(n,b,"Conservation gardens",$"Garden #{V("garden")} · Collections {count}/10 · Stress {risk}/6 · {labels}\n"+
                    "Catalogue observed woodland, forage and real farm crops. Keep a willing gardener and healthy host. Mature collections protect soil on the host farm.",
                    "Conserve three kinds of plant",count>=3 && risk<4,risk>=4?"The garden needs tending. Restore its host or appoint a new gardener.":null);
                b.Offer("garden","Open a conservation garden",$"{gardener?.PersonalName??"A gardener"} manages a plot at {plot?.Kind.ToString()??"a local site"}.",4,
                    garden!=null || plot==null || gardener==null?"Needs a free plot at a farm or town hall and a willing gardener.":null,78,()=>
                {Set("garden",plot!.Id);Set("gardener",gardener!.Id);Set("risk",0);return $"{gardener.PersonalName} opened a conservation plot.";});
                b.Offer("catalogue","Catalogue a plant",record.Key>0?$"Document {SciencePlantName(record.Key)} at {ScienceLocation(record.Point)}.":"Survey woodland, forage or a working farm.",1,
                    garden==null || risk>=4?"Restore the garden.":record.Key==0 || count>=10?"No new visible specimen.":null,82,()=>
                {Set("plant"+count,record.Key);Add("varieties");return $"{SciencePlantName(record.Key)} entered the collection.";});
                b.Offer("tend","Tend the collection",$"Choose a willing gardener and protect the plot for {5+grade} days.",1,
                    garden==null || gardener==null || days>0 && risk==0?"No available plot or current protection has not expired.":null,risk>=3?95:0,()=>
                {Set("gardener",gardener!.Id);Set("risk",0);Set("days",5+grade);return "The garden received care.";});
                break;
            }
            case 245:
            {
                int sheets=V("sheets"),verified=V("verified");
                var cartographer=people.FirstOrDefault();
                Point? station=null;int sector=-1;
                for(int i=0;i<12;i++)
                {
                    var at=n.Capital+Point.Polar(i*MathF.Tau/12,14+6*(i%3));
                    if((V("surveyed")&(1<<i))==0 && ScienceVisible(n,at)){station=at;sector=i;break;}
                }
                var partner=State.Nations.FirstOrDefault(other=>HasDiplomacy && ValidParties(n.Id,other.Id) && KnowsNation(n.Id,other.Id) &&
                    KnowsNation(other.Id,n.Id) && !MayFight(n.Id,other.Id) && LiveTreaties(n.Id,other.Id,TreatyKind.ResearchPact).Any() &&
                    !TradeRestricted(n.Id,other.Id) && KnownCapital(n.Id,other.Id)!=null && KnownCapital(other.Id,n.Id)!=null);
                ScienceBrief(n,b,"The verified atlas",$"Sheets {sheets}/12 · Verified {verified} · Next survey {(station is {} p?ScienceLocation(p):"none")} · Exchanges {V("exchanges")} · Backlog {risk}/4\n"+
                    "Survey visible ground. Publish verified sheets locally or exchange topographic notes under a research pact with mutually known capitals. No foreign position is disclosed.",
                    "Exchange two verified regional maps",V("exchanges")>=2,risk>=3?"Unverified drafts are overwhelming the guild. Verify the sheets.":null);
                b.Offer("survey","Commission a map survey","A volunteer records elevation and slope in one visible sector of the capital district.",3,
                    station==null || cartographer==null?"Scout the district or find a volunteer.":risk>=3?"Verify outstanding sheets.":null,79,()=>
                {
                    var pt=station!.Value;Set("surveyed",V("surveyed")|(1<<sector));Add("sheets");Add("risk");
                    return $"{cartographer!.PersonalName} · {ScienceLocation(pt)}, elevation {Terrain.Height(pt):0.0} m, slope {Terrain.Slope(pt):P0}.";
                });
                b.Offer("verify","Verify survey sheets","Cross-check all unpublished drafts against recorded observations.",1,risk==0?"No unverified sheets.":null,risk>=2 || station==null?90:0,()=>
                {Add("verified",risk);Set("risk",0);return $"{risk} sheets verified.";});
                b.Offer("exchange","Exchange regional maps",$"Share two verified sheets with {partner?.Name??"a research partner"}. Improve relations and academic navigation.",0,
                    verified<2 || partner==null?"Requires two verified sheets, a research pact and mutually known capitals.":null,95,()=>
                {
                    Add("verified",-2);Add("exchanges");Set("days",5+grade);Set("atlasPartner",partner!.Id+1);
                    ChangeRelation(partner!.Id,n.Id,4,-1,"Topographic exchange");
                    ExchangeLead(n.Id,partner.Id,"Survey exchange",.12f,ResearchField.Navigation);
                    ExchangeLead(partner.Id,n.Id,"Survey exchange",.12f,ResearchField.Navigation);
                    if(HasAges)foreach(var party in new[]{n,partner})Studies(party.Id).MappingUntil=Math.Max(Studies(party.Id).MappingUntil,Day+5+grade);
                    return $"{partner.Name} and {n.Name} exchanged navigation notes.";
                });
                b.Offer("publish","Publish a domestic atlas",$"Spend two verified sheets to support roadwork and scouting for {5+grade} days.",0,
                    verified<2 || days>0?"Requires two verified sheets and no active edition.":null,partner==null?86:0,()=>
                {Add("verified",-2);Set("days",5+grade);return "A new public atlas entered circulation.";});
                break;
            }
            case 246:
            {
                int stage=V("prototype");
                var maker=people.MaxBy(c=>ScienceMerit(n,c));
                var parts=CommerceStock(n,R.Wood,3);
                string design=stage==1?"Lifting frame":stage==2?"Seed drill":"None";
                ScienceBrief(n,b,"The invention register",$"Prototype {design} · Trials {V("trials")}/2 · Failed tests {risk}/3 · Licensed designs {V("licences")} · Licence {days} days\n"+
                    "Prototypes require real materials. A lifting frame needs a working quarry, a seed drill needs a farm. Choose a limited production licence or release the design publicly.",
                    "License both inventions",V("licensed")==3,risk>=2?"The prototype failed inspection. Withdraw the design.":null);
                foreach(bool frame in new[]{true,false})
                    b.Offer(frame?"prototype":"drill",frame?"Prototype a lifting frame":"Prototype a seed drill",$"Consume three local wood. {maker?.PersonalName??"A volunteer"} will oversee practical trials.",4,
                        stage!=0 || maker==null?"Requires a vacant workshop and a volunteer.":parts.Problem,
                        days==0 && CommerceHosts(n).Any(t=>t.Kind==(frame?B.Quarry:B.Farm))?
                            (V("licensed")&(frame?1:2))==0?82:61:0,()=>
                    {if(!parts.Debit())return "Parts delivery interrupted.";Set("prototype",frame?1:2);Set("maker",maker!.Id);Set("trials",0);return "A new prototype entered trials.";});
                foreach(bool open in new[]{false,true})
                    b.Offer(open?"public":"licence",open?"Release the design publicly":"Issue a production licence",
                        open?"Share both benefits at half strength and earn three trust.":"Grant full benefits to the chosen sector at the expense of the other.",1,
                        V("trials")<2 || days>0 || risk>=2?"Complete two successful trials with a free licence slot.":null,open?71:84,()=>
                    {
                        Set("licensed",V("licensed")|stage);Set("line",open?3:stage);Set("days",7+grade);Add("licences");
                        Set("prototype",0);Set("trials",0);Set("risk",0);if(open)s.Trust=Math.Min(100,s.Trust+3);
                        return $"{design} entered production.";
                    });
                b.Offer("withdraw","Withdraw the prototype","Discard unfinished trials and clear inspection failures. Materials are spent.",0,
                    stage==0?"No prototype.":null,risk>=2?98:0,()=>{Set("prototype",0);Set("risk",0);Set("trials",0);return "The prototype was withdrawn.";});
                break;
            }
            case 247:
            {
                var expert=ScienceFellow(n,V("expert"));
                // Keep only the three leading candidates and preserve roster
                // order for equal scores. A filled post needs no roster scan.
                var nominees=new (Citizen? Worker,int Score)[3];
                if(V("expert")==0 && V("register")>0)
                    foreach(var c in ReviewRoster(n.Id))
                    {
                        int score=ScienceMerit(n,c);
                        if(score<=nominees[2].Score)continue;
                        int index=2;
                        while(index>0 && score>nominees[index-1].Score){nominees[index]=nominees[index-1];index--;}
                        nominees[index]=(c,score);
                    }
                ScienceBrief(n,b,"The evidence commission",$"Technical office {expert?.PersonalName??"vacant"} · Merit {V("merit")}/7 · Term {days} days · Completed mandates {V("tenures")}\n"+
                    "Recorded employment matching a working site is required. Academic work and discoveries raise merit. Auditors suspend a mandate if its evidence lapses.",
                    "Complete two technical tenures",V("tenures")>=2,risk>0?"Credentials lapsed. Release the appointee and reopen the register.":null);
                b.Offer("register","Open a register of expertise","Recognise proven work in agriculture, industry or scholarship. No job changes.",1,
                    V("register")>0?"Register open.":null,72,()=>{Set("register",1);return "The commission opened its register.";});
                for(int i=0;i<nominees.Length && (i==0 || nominees[i].Worker!=null);i++)
                {
                    var (nominee,merit)=nominees[i];
                    b.Offer(i==0?"appointment":"appoint-"+i,"Appoint "+(nominee?.PersonalName??"a technical expert"),
                        $"{nominee?.LastTrade??"A proven career"} · merit {merit}/7 · Serve {5+grade} days in the expert’s sector.",3,
                        V("register")==0 || V("expert")>0?"Open the register and free the post.":nominee==null?"Need a recorded trade matching a staffed workplace.":null,83+merit,()=>
                    {Set("expert",nominee!.Id);Set("sector",ScienceDiscipline(State.Buildings[nominee.Workplace].Kind));Set("merit",merit);Set("days",5+grade);return $"{nominee.PersonalName} took a technical portfolio.";});
                }
                b.Offer("release","Release the portfolio","Recall credentials without dismissing the worker. Lose two authority.",0,V("expert")==0?"Vacant office.":null,
                    risk>0?99:0,()=>{Set("expert",0);Set("risk",0);Set("days",0);Set("merit",0);s.Legitimacy=Math.Max(0,s.Legitimacy-2);return "Technical office reopened.";});
                break;
            }
        }
        new FieldEvidence(this,n,grade,b).Science(people);
    }

    private IEnumerable<(int Key,Point Point)> SciencePlants(Nation n)
    {
        foreach(var d in Terrain.Deposits)
            if(d.Kind is DepositKind.Forest or DepositKind.Forage && ScienceVisible(n,d.Position) &&
                d.Position.DistanceTo(n.Capital)<=75+ScienceGrade(n)*15)yield return (d.Kind==DepositKind.Forest?1:2,d.Position);
        foreach(var site in CommerceHosts(n))
            if(site.Kind==B.Farm && ScienceVisible(n,site.Position))
            {
                if(!HasFood)yield return (3,site.Position);
                else if(Food.Fields.TryGetValue(site.Id,out var plot) && plot.Stage is CropStage.Grow or CropStage.Ripen or CropStage.Harvest)
                    yield return (4+(int)plot.Crop,site.Position);
            }
    }
    private static string SciencePlantName(int id)=>id switch {1=>"Woodland",2=>"Wild forage",3=>"Field crops",_=>((FoodKind)(id-4)).ToString()};
}
