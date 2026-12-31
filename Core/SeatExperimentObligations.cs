namespace Sovereign.Core;

internal static partial class SeatCivicObligation
{
    internal static void ValidateExperiment(SeatState s)
    {
        Validate(s);
        int a=s.Read("pledgeA"),b=s.Read("pledgeB"),c=s.Read("pledgeC");
        if(s.Read("pledgeDays")>0 && (s.Number switch
        {
            737=>a>2 || b==0 || c>15,738=>a>2 || b==0,739=>b==0,
            740=>a>3 || b==0,741 or 747=>b==0 || a==b,742=>a>12 || b==0,
            743=>b is <1 or >3 || c==0,744=>b==0 || a==b,745=>a>6 || b==0,
            746=>a>2 || b==0,748=>a>6 || b==0,749=>a>5 || b>100,750=>b>3,
            751=>a>2 || b==0,752 or 754 or 757 or 760 or 761 or 762=>b==0 || b==a ||
                s.Number==752 && c>1 || s.Number==757 && c is <1 or >3 || s.Number==760 && c==0,
            753=>b==0 || c>2,755=>b==0 || c==0,763=>b==0,756=>b==0 || a==b,758=>a>24 || b==0,
            759=>b==0 || c>1,764=>b==0 || a>5,765=>a>5 || b==0,_=>false
        }))throw new InvalidDataException($"Invalid experimental follow-up #{s.Number}.");
    }
}

public sealed partial class Simulation
{
    private sealed partial class CivicObligation
    {
        bool Receipt(int index,int category)
        {
            if(index<=0 || index>sim.State.History.Count)return false;
            var record=sim.State.History[index-1];
            return record.Nation==n.Id && (category switch
            {
                1=>record.Kind is HistoricalEventKind.StructureCompleted or HistoricalEventKind.StructureImproved,
                2=>record.Kind==HistoricalEventKind.Technology,
                _=>record.Kind is HistoricalEventKind.CivicPolicy or HistoricalEventKind.Relief or HistoricalEventKind.Rescue
            });
        }
        internal void Experiment()
        {
            if(board==null){ReviewExperiment(Last());return;}
            bool free=V("due")==0;
            switch(S.Number)
            {
                case 737:
                    var scribe=Volunteers().FirstOrDefault();
                    Offer("apprentice","Teach yesterday’s practice","Use one timber and keep the restored practice active. The apprentice gains experience and extends the practice and its research cost by two days.",1,10,
                        V("active")>=3 && V("technique")!=0 && scribe!=null && Has(Resource.Wood,1),
                        "Revive an old practice with an apprentice, one timber and at least three active days.",
                        V("revivals"),V("technique"),scribe?.Id??0,V("past"),avoid:["archive"]);
                    break;
                case 738:
                    var foreman=Volunteers().FirstOrDefault(c=>c.Fatigue<55);
                    Offer("estimate","Cost the next wing","Keep the current blueprints and the foreman until estimates are ready. The foreman takes eight fatigue. Add three days to the current wing deadline.",2,10,
                        V("due")>sim.Day+2 && foreman!=null,"Complete a wing and leave three days before the next deadline.",V("stages"),V("plan"),foreman?.Id??0,V("stages"),avoid:["swap","deliver"]);
                    break;
                case 739:
                    var clerk=Volunteers().FirstOrDefault();
                    Offer("amnesty","Clear an overdue petition","After a last-minute resolution, hire a clerk to clear one outstanding file. Two gold pay the clerk. Do not open another docket during the review.",2,12,
                        V("backlog")>0 && free && clerk!=null,"Resolve a deferred case on its final day and retain an outstanding backlog.",
                        V("lastMinute"),V("backlog"),clerk?.Id??0,avoid:["docket"]);
                    break;
                case 740:
                    var critic=Volunteers().FirstOrDefault();
                    Offer("replicate","Review the strange idea","Use one stone for a second inspection by a citizen. A failed trial yields a lesson in repairs. A promising one earns research support without another random draw.",1,10,
                        free && V("result")>0 && critic!=null && Has(Resource.Stone,1),"Complete a trial and retain a reviewer and one stone.",
                        V("findings"),V("result"),critic?.Id??0,pay:()=>Pay(Resource.Stone,1));
                    break;
                case 741:
                    Offer("publish","Publish the minutes","Keep the original chair and rotating clerk out of meetings. Both gain six fatigue completing the schedule. Extend the road programme by two days.",1,10,
                        free && V("active")>=3 && Volunteer(V("chair"))!=null && Volunteer(V("clerk"))!=null,
                        "Close a committee session with the original officers and three programme days remaining.",
                        V("minutes"),V("chair"),V("clerk"),avoid:["convene"]);
                    break;
                case 742:
                    var keeper=Volunteers().FirstOrDefault();
                    Offer("groom","Arrange a court inspection","Dedicate one surplus food and keep the original ceremonial seats provisioned. The keeper gains morale and two additional days of animal care.",1,9,
                        V("court")>0 && V("care")>=2 && keeper!=null && Food(1),"Award ceremonial seats and retain care provisions and spare food.",
                        V("ceremonies"),V("court"),keeper?.Id??0,pay:()=>Pay(Resource.Food,1),avoid:["crown"]);
                    break;
                case 743:
                    var assessor=Volunteers().FirstOrDefault();
                    Offer("receipt","Examine the completion receipt","Retain a reader and the original domestic achievement. Support goes to the sector served. No advancement or additional queue credit is granted.",1,11,
                        Receipt(V("proof"),V("task")) && assessor!=null,"Serve a priority with a verifiable new event.",V("delivered"),V("proof"),V("task"),assessor?.Id??0);
                    break;
                case 744:
                    var deputy=Volunteers().FirstOrDefault(c=>c.Id!=V("chosen"));
                    Offer("deputy","Train a substitute","Keep the returning champion on leave for two days with a second volunteer. The deputy gains experience and the champion sheds twelve fatigue.",1,11,
                        V("rest")==2 && deputy!=null && Volunteer(V("chosen"))!=null,"Finish a national tour and retain a second volunteer.",
                        V("tours"),V("chosen"),deputy?.Id??0,avoid:["appoint","rest","markets","work"]);
                    break;
                case 745:
                    var host=Volunteers().FirstOrDefault();
                    Offer("share","Share the festival draw","Stand by the accepted roll for two days. A losing roll returns a chance within the three-token cap. A winning roll extends the festival by a day.",1,10,
                        V("roll")==0 && V("accepted")>0 && host!=null,"Accept a festival result with an available host.",V("throws"),V("accepted"),host?.Id??0,avoid:["chance"]);
                    break;
                case 746:
                    var observer=Volunteers().FirstOrDefault();
                    Offer("counter","Inspect the inverted goal","A household witness reviews the completed reversal. Outreach needs continuing meal coverage. A savings reversal requires the treasury reserve. Success extends the happiness dividend.",1,11,
                        V("active")>=3 && V("inverted")!=0 && observer!=null,"Achieve an inverted objective with at least three active days.",
                        V("reversals"),V("inverted"),observer?.Id??0);
                    break;
                case 747:
                    Offer("overlap","Arrange a shift overlap","Keep both original volunteers on two more rotations. Spend one surplus food to reduce each volunteer’s fatigue by ten after both handovers.",1,11,
                        V("due")>=sim.Day+2 && Volunteer(V("dawn"))!=null && Volunteer(V("dusk"))!=null && Food(1),
                        "Complete a handover and retain two more shifts with spare food.",V("rotations"),V("dawn"),V("dusk"),V("rotations"),pay:()=>Pay(Resource.Food,1),avoid:["relief"]);
                    break;
                case 748:
                    var server=Volunteers().FirstOrDefault();
                    Offer("sitting","Hold a community sitting","Keep the same dining rooms stocked through two services. A server earns two gold from the fee and four guests gain morale. Only normal kitchen supplies count.",2,11,
                        V("tables")>0 && V("kitchen")>=4*V("tables") && server!=null && Meals,
                        "Serve a meal and stock all rooms for two more days.",V("covers"),V("tables"),server?.Id??0,V("covers"),avoid:["expand","reduce"]);
                    break;
                case 749:
                    Offer("sample","Recheck the public sample","Suspend new interviews and compare the approved report with current volunteers. A difference within eight points relieves three survey fatigue and improves trust.",1,11,
                        free && V("opinion")>0 && V("recordLength")>0,"Finish a report with enough willing respondents.",V("reports"),V("recordLength"),V("opinion"),avoid:["survey"]);
                    break;
                case 750:
                    Offer("continuity","Protect the incoming term","Keep the elected leader and voting procedure, with reliable meals and treasury reserve. An uninterrupted transition extends public service benefits by two days.",2,11,
                        V("active")>=3 && free && n.Leader!=null && Meals,"Hold a successful ballot without a break in service.",
                        V("votes"),n.Leader?.Sequence??0,(int)n.Ministry.Voting,avoid:["ballot"]);
                    break;
            }
        }
        void ReviewExperiment(bool last)
        {
            switch(S.Number)
            {
                case 737:
                    if(V("technique")!=A || V("past")!=C || Volunteer(B) is not {} scribe)Result(false,"The restored technique or instructor changed.");
                    else if(last){scribe.Experience=Math.Min(100,scribe.Experience+2);S.Add("active",2);Result(true,"The apprentice preserved two additional days of the old practice.");}
                    break;
                case 738:
                    if(V("plan")!=A || V("due")==0 || V("stages")!=C || Volunteer(B) is not {} foreman || foreman.Fatigue>=65)
                        Result(false,"The plans changed or the foreman left.");
                    else if(last){Work(foreman,8);S.Add("due",3);Result(true,"The re-estimate extended this wing by three days.");}
                    break;
                case 739:
                    if(V("due")>0 || V("backlog")!=A || Volunteer(B) is not {} clerk)Result(false,"The clerk lost access to the original file.");
                    else if(last){S.Add("backlog",-1);clerk.Wealth+=2;Result(true,"One overdue petition was cleared and the clerk was paid.");}
                    break;
                case 740:
                    if(Volunteer(B) is not {} critic)Result(false,"The reviewer withdrew.");
                    else if(last){critic.Experience=Math.Min(100,critic.Experience+2);Back(A==3?PoliticalInterest.Industry:PoliticalInterest.Scholarship,4);Result(true,"A second opinion was filed without rerolling the trial.");}
                    break;
                case 741:
                    if(Volunteer(A) is not {} chair || Volunteer(B) is not {} secretary || V("due")>0 || V("active")==0)
                        Result(false,"The members dispersed or another session opened.");
                    else if(last){Work(chair,6);Work(secretary,6);Set("active",Math.Min(8,V("active")+2));Result(true,"Minutes circulated and the road programme was extended.");}
                    break;
                case 742:
                    if(Volunteer(B) is not {} keeper || V("court")!=A || V("cats")<A || !Meals)Result(false,"The keeper or original court was lost.");
                    else if(last){Mood(keeper,4);Set("care",Math.Min(10,V("care")+2));Result(true,"Inspections secured two days of further care.");}
                    break;
                case 743:
                    if(!Receipt(A,B) || Volunteer(C)==null)Result(false,"The source or reader was unavailable.");
                    else if(last)
                    {
                        Back(B switch{1=>PoliticalInterest.Industry,2=>PoliticalInterest.Scholarship,_=>PoliticalInterest.Regional},4);
                        Result(true,"One original achievement was verified. The queue still follows arrival order.");
                    }
                    break;
                case 744:
                    if(Volunteer(A) is not {} champion || Volunteer(B) is not {} deputy || V("chosen")!=A || V("active")>0)Result(false,"The champion resumed duties or lost a deputy.");
                    else if(last){Work(champion,-12);deputy.Experience=Math.Min(100,deputy.Experience+1+Grade);Result(true,"The champion rested and the deputy completed training.");}
                    break;
                case 745:
                    if(Volunteer(B)==null || V("roll")!=0 || V("throws")!=V("pledgeEntry"))Result(false,"The community draw changed.");
                    else if(last)
                    {
                        if(A>=4)Set("active",Math.Min(8,V("active")+1));else Set("tokens",Math.Min(3,V("tokens")+1));
                        Result(true,A>=4?"An extra festival day was earned.":"One chance was returned within the cap.");
                    }
                    break;
                case 746:
                    if(V("active")==0 || Volunteer(B)==null || (A==1?!Meals:!Solvent))Result(false,"The reversal could not sustain its obligation.");
                    else if(last){Set("active",Math.Min(8,V("active")+2));Result(true,"Two more days of public benefit followed the reversal.");}
                    break;
                case 747:
                    if(V("dawn")!=A || V("dusk")!=B || Volunteer(A) is not {} early || Volunteer(B) is not {} late || V("rotations")<C+(last?2:1))
                        Result(false,"The original shift pair missed a handover.");
                    else if(last){Work(early,-10);Work(late,-10);Result(true,"Both shifts qualified for fatigue relief.");}
                    break;
                case 748:
                    if(V("tables")!=A || V("covers")<C+8*A*(last?2:1) || Volunteer(B) is not {} host)
                        Result(false,"The server, room count or serving schedule changed.");
                    else if(last)
                    {
                        host.Wealth+=2;foreach(var diner in sim.CareNeighbours(n,n.Capital,30).Take(4))Mood(diner,3);
                        Result(true,"The two sittings paid the original server.");
                    }
                    break;
                case 749:
                    if(V("due")>0){Result(false,"New interviews interrupted the cross-check.");break;}
                    if(!last)break;
                    var sample=Volunteers().Take(14).ToArray();
                    bool sound=sample.Length>=A && Math.Abs(sample.Average(c=>c.Happiness)-B)<=8;
                    if(sound)Set("fatigue",Math.Max(0,V("fatigue")-3));
                    Result(sound,sound?"The sample supports the recorded mood.":"Respondents no longer support the result.");
                    break;
                case 750:
                    if(n.Leader?.Sequence!=A || V("due")>0 || (int)n.Ministry.Voting!=B || !Solvent || !Meals || V("active")==0)
                        Result(false,"A change of office, service or ballot terms interrupted continuity.");
                    else if(last){Set("active",Math.Min(8,V("active")+2));Legitimacy(3);Result(true,"Services remained uninterrupted.");}
                    break;
            }
        }
    }
}
