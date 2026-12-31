using E=Sovereign.Core.NationEffect;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Only age-related health loss is suspended. All other causes and succession rules still apply.
    private static bool EnduringOffice(Nation n,Citizen c)=>
        n.Seat.Number==659 && n.Seat.Read("vigil")>0 && n.Seat.Read("captain")==c.Id &&
        n.Leader?.Citizen==c.Id && c.Health>=25 && CanServe(c,n.Id);

    private void OriginBoard(Nation n,SeatBoard b)=>Origin(n,b);
    private void OriginDay(Nation n)=>Origin(n,null);
    private void Origin(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        int captain=n.Leader?.Citizen??0,owner=V("captain");
        bool current=owner!=0 && owner==captain;
        void Claim(){Set("captain",captain);Set("marker",State.History.Count);}
        int Find(Func<HistoricalEvent,bool> filter)
        {
            for(int i=State.History.Count;i>Math.Max(V("marker"),State.History.Count-512);i--)
                if(filter(State.History[i-1]))return i;
            return 0;
        }
        void Head(string title,string text,string badge,bool done,string? warning=null)
        {
            b!.Describe(title,$"{n.Leader?.Name} · {Policy(n.Id).Government.LeaderTitle}\n{text}");
            b.Badge(badge,done);
            if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string name,string description,int cost,int priority,string? reason,Action callback)=>
            b!.Offer(id,name,description,cost,reason,priority,()=>{callback();return description;});
        switch(s.Number)
        {
            case 656:
            {
                int path=V("path");
                if(b==null)
                {
                    Cool("inspire");
                    if(!current && path>0){Set("path",0);Minute(n,"Unfinished manuscript","The incoming leader can begin another story.");}
                    break;
                }
                int proof=current?Find(e=>e.Nation==n.Id && (path switch
                {
                    2=>e.Kind is H.StructureCompleted or H.SettlementFounded,
                    3=>e.Kind is H.Technology or H.StructureImproved,
                    _=>false
                })):0;
                string next=path switch{1=>"Choose a path.",2=>"Complete a building or found a town.",3=>"Discover technology or improve a building.",_=>"Begin a new chapter."};
                Head("The unfinished book",$"Published chapters {V("chapters")} · builder {V("built")} · scholar {V("learned")}\n{next} Inspiration lasts {V("inspire")} days.",
                    "Two lives in one",current&&V("built")>0&&V("learned")>0);
                Act("arc","Begin a personal story","Open a chapter under the present leader.",4,6,current&&path!=0?"Complete this chapter.":null,
                    ()=>{if(!current){Set("built",0);Set("learned",0);}Claim();Set("path",1);});
                Act("build","Take the builder path","Record new settlements or buildings after this choice.",0,V("built")==0?6:3,
                    !current||path!=1?"An uncommitted chapter is needed.":null,()=>{Claim();Set("path",2);});
                Act("study","Take the scholar path","Seek a discovery or an improved building after this choice.",0,V("learned")==0?5:2,
                    !current||path!=1?"An uncommitted chapter is needed.":null,()=>{Claim();Set("path",3);});
                Act("write","Publish the chapter",proof==0?"Each accomplishment counts once.":"Record "+State.History[proof-1].Name+" and inspire this field for six days.",1,9,
                    proof==0?"No qualifying event since the choice.":null,()=>{Set("marker",proof);Add(path==2?"built":"learned");Add("chapters");Set("inspire",6);Set("edition",path);Set("path",0);});
                Act("reading","Hold a public reading","Trade three days of inspiration for four trust. The chapter cannot be read again.",1,s.Trust<55?8:0,
                    !current || V("inspire")<3 || V("readings")>=V("chapters")?"Publish another live chapter with three days left.":null,
                    ()=>{Add("inspire",-3);Set("readings",V("chapters"));s.Trust=Math.Min(100,s.Trust+4);});
                Act("revise","Rewrite the outline","Discard earlier progress in this chapter and reopen both paths.",1,0,path<2?"No committed chapter.":null,
                    ()=>{Claim();Set("path",1);});
                break;
            }
            case 657:
            {
                int deadline=V("deadline"),fund=V("escrow");
                bool stress=n.Treasury<=15;
                bool hunger=n.MealCoverage<.90f;
                if(b==null)
                {
                    Cool("drive");
                    if(deadline==0)break;
                    bool hit=current && (fund>0 && stress || V("pantry")>0 && hunger);
                    if(hit || !current || Day>=deadline)
                    {
                        if(fund>0)n.SetTreasury(n.Treasury+fund);
                        if(hit)
                        {
                            if(fund==0)Set("drive",6);
                            Add("prevented");Minute(n,"Forecast resolved",fund>0?"The treasury reserve was released.":"The food emergency triggered six days of accelerated harvest.",3);
                        }
                        else {Add("missed");Minute(n,"Forecast lapsed","Unspent reserves returned. The planning fee is lost.",-2);}
                        Set("deadline",0);Set("escrow",0);Set("pantry",0);
                    }
                    break;
                }
                Head("The contingency desk",$"Responses {V("prevented")} · misses {V("missed")} · escrow {fund} gold · harvest drive {V("drive")} days\n"+
                    (deadline>0?$"Review until day {deadline}. "+(fund>0?"Release escrow at 15 gold.":V("pantry")>0?"Accelerate harvest below 90% meal coverage.":"Prepare one response."):"Forecast the next six days."),
                    "Prepared twice",V("prevented")>=2,deadline>0&&deadline-Day<=1?"Forecast window closing.":null);
                Act("debrief","Debrief a failed prediction","Acknowledge the unused contingency. Lose two authority to teach the leader four foresight. No change to escrow or the response count.",0,5,
                    V("missed")<=V("debriefs") || deadline>0 || n.Ministry.Current==null || s.Legitimacy<2?"Requires a closed, missed forecast and the serving leader.":null,
                    ()=>{Set("debriefs",V("missed"));s.Legitimacy-=2;var skills=n.Ministry.Current!.Skills;
                        skills[(int)LeadershipSkill.Foresight]=Math.Min(100,skills[(int)LeadershipSkill.Foresight]+4);});
                Act("forecast","Publish a forecast","Prepare two successful forecasts. Choose a response tomorrow. It only counts if the crisis occurs within the six-day window.",3,4,deadline>0?"Forecast still open.":null,
                    ()=>{Claim();Set("deadline",Day+6);});
                string? block=deadline==0||!current?"Open a forecast.":fund>0||V("pantry")>0?"Already prepared.":null;
                Act("fund","Reserve twelve gold","Deposit twelve gold. Release at 15 or less, or return on expiry.",0,n.Treasury<=40?7:3,
                    block??(n.Treasury<=27?"Needs over 27 gold so the deposit cannot trigger itself.":null),()=>{n.Spend(Resource.Gold,12);Set("escrow",12);});
                Act("pantry","Prepare a harvest drive","If meal coverage falls below 90%, food output rises for six days.",4,5,
                    block??(hunger?"Food emergency already in progress.":null),()=>Set("pantry",1));
                break;
            }
            case 658:
            {
                int phase=V("phase");
                if(b==null)
                {
                    Cool("service");
                    if(!current && phase>0)Set("phase",0);
                    break;
                }
                int proof=current && phase>0?Find(e=>
                    (e.Kind==H.Occupation && e.Related==n.Id && e.Cause=="Occupation established") ||
                    (e.Nation==n.Id && (e.Kind==H.Reintegration || phase==2 && e.Kind==H.SettlementFounded))):0;
                Head("The campaign register",$"Gains {V("gains")} · settlements {V("frontier")} · settlements reconciled {V("reconciled")} · service {V("service")} days\n"+
                    (phase==0?"Open the register before a campaign.":phase==1?"Establish an occupation or reintegrate territory.":"Found a town, establish an occupation or reintegrate territory."),
                    "A lasting frontier",V("gains")>=2&&V("reconciled")>0);
                Act("legacy","Establish a campaign register","Record two separate territorial gains under this leader and fund reconciliation for at least one. Reopen the register after each gain.",5,5,current&&phase!=0?"The register is open.":null,()=>{Claim();Set("phase",1);});
                Act("frontier","Include civilian frontiers",$"Found a town after opening this route. Keep a staffed farm at least {Rules.Settlements.IndependenceDistance:0.#} units from an existing centre and house {Rules.Settlements.ResidentsByTier[0]} people within {Rules.Settlements.NeighborhoodRadius:0.#} units of it for {Rules.Settlements.FoundingDays} days.",3,4,!current||phase!=1?"Open the register first.":null,
                    ()=>{Set("phase",2);Set("marker",State.History.Count);});
                Act("claim","Enter a gain",proof==0?"Record the newest qualifying campaign.":"Record "+State.History[proof-1].Name+" and grant four days of faster movement.",1,9,
                    proof==0?"No fresh territorial change.":null,()=>{if(State.History[proof-1].Kind==H.SettlementFounded)Add("frontier");Add("gains");Set("phase",0);Set("service",4);Set("marker",proof);});
                var district=VotingTowns(n).OrderBy(t=>t.Loyalty).ThenBy(t=>t.Id).FirstOrDefault();
                Act("relief","Redeploy the campaign staff",$"End marching support to restore five loyalty in {district?.Name??"a district"} after reconciliation.",2,
                    district?.Loyalty<60?9:0,district==null || !current || V("service")==0 || V("reconciled")<V("gains")?"Reconcile all current gains before service expires.":null,
                    ()=>{district!.Loyalty=Math.Min(100,district.Loyalty+5);Set("service",0);Add("missions");});
                Act("reconcile","Fund local reconciliation","Use one unrecognised gain to restore three trust.",5,6,V("gains")<=V("reconciled")?"No gains awaiting reconciliation.":null,
                    ()=>{Add("reconciled");Minute(n,"Reconciliation","The campaign register recognises local communities.",3);});
                break;
            }
            case 659:
            {
                int vigil=V("vigil");
                bool live=current && State.Citizens.TryGetValue(captain,out var ruler) && ruler.Health>=25 && CanServe(ruler,n.Id);
                if(b==null)
                {
                    if(vigil>0&&!live){Set("vigil",0);Minute(n,"Vigil broken","The founding identity has lost its protection.");}
                    else Cool("vigil");
                    if(live && vigil>0 && Find(e=>e.Nation==n.Id&&e.Kind==H.Adulthood) is >0 and var eventId)
                    {
                        Set("marker",eventId);Add("generations");
                        Minute(n,"A new generation",State.History[eventId-1].Name+" comes of age during the vigil.");
                    }
                    break;
                }
                bool founder=n.Ministry.History.Count==0&&n.Leader?.Sequence==1;
                Head("The enduring office",$"Coming-of-age days witnessed {V("generations")} · protection {vigil} days\n"+
                    "Only the original officeholder can resist age. Hunger, wounds, illness, elections and removal still apply. Below 25 health the vigil fails.",
                    "Across generations",live&&V("generations")>=2,vigil is >0 and <=3?"Renew soon or ageing resumes.":null);
                Act("identity","Establish an enduring identity","Protect the founder from old-age decline for twelve days. Civic works slow during the vigil.",5,6,
                    !founder||owner!=0?"Exclusive to the first founder, once.":null,()=>{Claim();Set("vigil",12);});
                Act("renew","Renew the vigil","Commit ten gold for twelve more days. Protection cannot pass to a successor.",10,7,
                    !live||vigil>3?"Requires the original leader with at most three days left.":null,()=>{if(vigil==0)Set("marker",State.History.Count);Add("vigil",12);});
                var reader=Trials(n).Where(c=>c.Id!=captain && ScienceWilling(c)).OrderBy(c=>c.Age).ThenBy(c=>c.Id).FirstOrDefault();
                Act("witness","Appoint a living witness",$"Spend two days of vigil to train {reader?.PersonalName??"a younger adult"} as archivist. Give them two gold and five experience. The protection stays with the founder.",2,3,
                    !live || vigil<3 || reader==null || V("witnessed")>=V("generations")?"Requires a new generation, a willing adult and three days of vigil.":null,
                    ()=>{Add("vigil",-2);Set("witnessed",V("generations"));Set("reader",reader!.Id);
                        reader.Wealth+=Policy(n.Id).ActionGold("witness",2);reader.Experience=Math.Min(100,reader.Experience+5);});
                Act("memorial","Teach the record","After succession commemorate a witnessed generation for two trust.",2,3,
                    current||V("memorials")>=V("generations")?"Needs a successor and an unrecorded generation.":null,
                    ()=>{Add("memorials");Minute(n,"Memorial","The records are read in public.",2);});
                b!.Offer("remove","Remove the founder","End the vigil and use normal succession. This cannot transfer protection.",0,
                    !current||n.Computer||n.Leader!.SinceDay>=Day||n.Ministry.LastElectionCall>0&&Day-n.Ministry.LastElectionCall<4||
                    !ReviewRoster(n.Id).Any(c=>c.Id!=captain&&CanServe(c,n.Id))?"Requires a settled mandate and an eligible successor.":null,0,
                    ()=>{string? error=RetireLeader(n.Id);if(error==null)Set("vigil",0);return error??"The founder leaves office.";});
                break;
            }
        }
    }
}

internal static class SeatOriginRules
{
    internal static void Validate(SeatState s)
    {
        int V(string key)=>s.Read(key);
        if(s.Accounts.Values.Any(v=>v<0)||!(s.Number switch
        {
            656=>V("readings")<=V("chapters")&&V("path")<=3&&V("edition")<=3&&V("inspire")<=6,
            657=>V("debriefs")<=V("missed")&&V("escrow") is 0 or 12&&V("pantry")<=1&&(V("escrow")==0||V("pantry")==0)&&
                (V("deadline")>0||V("escrow")+V("pantry")==0)&&V("drive")<=6,
            658=>V("missions")<=V("reconciled")&&V("phase")<=2&&V("reconciled")<=V("gains")&&V("frontier")<=V("gains"),
            659=>V("witnessed")<=V("generations")&&V("vigil")<=15&&(V("vigil")==0||V("captain")>0)&&V("memorials")<=V("generations"),
            _=>false
        })) throw new InvalidDataException("Invalid founding story.");
    }
}

public sealed partial class NationPolicy
{
    private static void OriginEffects(SeatState s,Action<E,float> change)
    {
        switch(s.Number)
        {
            case 656:if(s.Read("inspire")>0)change(s.Read("edition")==2?E.Construction:E.Research,.12f);break;
            case 657:if(s.Read("drive")>0)change(E.Food,.20f);break;
            case 658:if(s.Read("service")>0)change(E.March,.12f);break;
            case 659:if(s.Read("vigil")>0)change(E.CivicBuilding,-.08f);break;
        }
    }
}
