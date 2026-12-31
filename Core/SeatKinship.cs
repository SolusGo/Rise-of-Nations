using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Daily service receives no board. Opening or repainting the panel
    // cannot advance any terms, consume goods or roll a new outcome.
    private void KinInstitution(Nation n,SeatBoard? panel)
    {
        bool review=panel==null;
        var b=panel!;
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        Citizen? Member(string key)=>Competitor(n,V(key));
        static void Feel(Citizen member,int points)=>member.Happiness=Math.Clamp(member.Happiness+points,0,100);
        static void Support(Settlement t,int points)=>t.Loyalty=Math.Clamp(t.Loyalty+points,0,100);
        static string Who(Citizen? c)=>c?.PersonalName??"vacant";
        Settlement? Town(string key)=>State.Settlements.GetValueOrDefault(V(key)) is {} t &&
            t.Nation==n.Id && t.AbandonedDay==null && Occupant(t)==null ? t:null;
        int stage=CurrentAge(n.Id) switch {0=>2,<=3=>0,<=6=>1,<=9=>2,<=12=>3,_=>4};
        var center=n.Capital;
        int chief=n.Leader?.Citizen??0;
        void Offer(string id,string title,string detail,int price,int priority,Action action,string? issue=null) =>
            b.Offer(id,title,detail,price,issue,priority,()=>{action();return detail;});
        void Timed(string key){if(V(key)>0)Add(key,-1);}
        bool Stock(Resource r,int qty)=>CanPayNearby(n.Id,new(){[r]=qty},center);
        switch(s.Number)
        {
            case 101:
            {
                var left=Member("left");var right=Member("right");
                if(review)
                {
                    if(V("meeting")==0)break;
                    if(left==null || right==null || Day>V("meeting"))
                    {
                        Minute(n,"Unfinished negotiations","A seat emptied or the talks expired. Both families left.",-3);
                        Set("meeting",0);Add("feud");
                    }
                    break;
                }
                var houses=Trials(n).GroupBy(c=>c.Family).Select(g=>g.MaxBy(c=>c.Age)!).OrderBy(c=>c.Happiness).ToArray();
                var first=houses.FirstOrDefault();var second=houses.LastOrDefault();
                bool open=V("meeting")>0;
                b.Describe("Two-house accord",$"{Who(left)} · {Who(right)} · accords {V("accords")} · grievances {V("feud")}\n"+
                    (open?$"Negotiate through day {V("meeting")}. A settlement affects the two household spokespeople.":"Invite two resident families. Unsettled grievances lower happiness."));
                Offer("feast","Convene a feast",$"Invite {first?.Family} and {second?.Family} for {3+stage} days.",5,8,()=>{
                    Set("left",first!.Id);Set("right",second!.Id);Set("meeting",Day+3+stage);Set("concessions",0);},
                    open?"Talks are open.":houses.Length<2?"Needs two different family names.":null);
                string? wait=!open || left==null || right==null?"Convene two living speakers first.":null;
                Offer("accord","Share the harvest","Each speaker gains four happiness. Clear one grievance. Build a harvest agreement.",3,13,()=>{
                    Feel(left!,4);Feel(right!,4);Add("accords");Timed("feud");Set("harvest",1);Set("meeting",0);},
                    wait??(Math.Min(left!.Happiness,right!.Happiness)<45?"Both families need 45 happiness. Negotiate household grants.":null));
                Offer("seniority","Grant precedence",$"Give {Who(left)} first claim. Gain six authority. The other speaker loses six happiness and files a grievance.",0,5,()=>{
                    Feel(left!,6);Feel(right!,-6);Add("feud");s.Legitimacy=Math.Min(100,s.Legitimacy+6);Set("harvest",0);Set("meeting",0);},wait);
                Offer("reconcile","Return a family privilege","Forgo three authority to close two grievances.",0,V("feud")>0?14:0,()=>{
                    Set("feud",Math.Max(0,V("feud")-2));s.Legitimacy=Math.Max(0,s.Legitimacy-3);},V("feud")==0?"No outstanding grievance.":null);
                if(V("feud")>=2)b.Warn("Competing claims are undermining consent. Return a privilege.");
                b.Badge("Shared table",V("accords")>=3 && V("feud")==0);
                break;
            }
            case 102:
            {
                var town=Town("boundary");
                if(review)
                {
                    if(V("claim")==0)break;
                    if(town==null){Set("claim",0);break;}
                    if(Day>V("claim")){Support(town,-6);Set("claim",0);Add("disputes");Minute(n,town.Name,"An unanswered land claim cost six loyalty.",-2);}
                    break;
                }
                var target=State.Settlements.Values.Where(t=>t.Nation==n.Id && t.AbandonedDay==null && Occupant(t)==null)
                    .MaxBy(t=>t.Center.DistanceTo(center)+Terrain.Height(t.Center));
                bool claim=town!=null && V("claim")>0;
                b.Describe("Boundary hearing",$"Claim · {(claim?town!.Name:"none")} · hearing by day {V("claim")} · appeals {V("disputes")}\nThe most distant or elevated settlement has priority. Unresolved appeals slow roadworks.");
                Offer("survey","Survey a boundary",$"Hear {target?.Name??"a settlement"} within {3+stage} days.",4,7,()=>{
                    Set("boundary",target!.Id);Set("claim",Day+3+stage);},claim?"Hear the current claim.":target==null?"No free settlement.":null);
                string? need=claim?null:"Survey the contested land first.";
                Offer("commons","Recognise common ground","Raise local loyalty by eight. Settle one appeal and count a shared boundary.",4,12,()=>{
                    Support(town!,8);Add("boundaries");Set("claim",0);Timed("disputes");},need);
                Offer("enclose","Grant exclusive tenure","Gain five authority but lose four loyalty and incur one appeal.",0,4,()=>{
                    Support(town!,-4);s.Legitimacy=Math.Min(100,s.Legitimacy+5);Set("claim",0);Add("disputes");},need);
                Offer("appeal","Reopen an appeal","Clear a roadworks dispute. Surrender two authority.",0,14,()=>{
                    Timed("disputes");s.Legitimacy=Math.Max(0,s.Legitimacy-2);},V("disputes")==0?"No appeals.":null);
                if(V("disputes")>=2)b.Warn("Repeated appeals have stalled roadworks. Reopen an appeal.");
                b.Badge("Accepted boundaries",V("boundaries")>=3 && V("disputes")==0);
                break;
            }
            case 103:
            {
                bool winter=CurrentSeason==Season.Winter;
                int need=Math.Max(1,(s.Census.Adults+s.Census.Unhoused+9)/10);
                int warmth=V("shelters")*(1+stage/2);
                if(review)
                {
                    if(!winter){Timed("exposed");break;}
                    int fuel=Math.Min(V("fuel"),Math.Max(0,need-warmth));
                    Add("fuel",-fuel);
                    if(warmth+fuel>=need){Add("warmDays");Timed("exposed");}
                    else Set("exposed",Math.Min(10,V("exposed")+2));
                    break;
                }
                b.Describe("Winter lodge register",$"{CurrentSeason} · winter demand {need} · insulated capacity {warmth} · fuel {V("fuel")} · exposure {V("exposed")}/10\nEvery winter day consumes one fuel per uncovered place. Unhoused adults count twice. Exposure impairs recovery.");
                Offer("shelter","Insulate a shelter",$"Add {1+stage/2} permanent places for four local timber.",6,warmth<need?12:0,()=>{
                    SpendNear(n.Id,Resource.Wood,4,center);Add("shelters");},warmth>=need+2?"Enough space for growth.":!Stock(Resource.Wood,4)?"Bring four wood to the capital.":null);
                Offer("fuel","Stack winter fuel","Reserve three local wood as three lodge fuel.",0,V("fuel")<6 && warmth<need?8:0,()=>{
                    SpendNear(n.Id,Resource.Wood,3,center);Add("fuel",3);},V("fuel")>=30?"Fuel racks full.":!Stock(Resource.Wood,3)?"Bring three wood.":null);
                Offer("share","Share heated rooms","Reduce exposure by four, at the cost of two trust for crowding.",0,V("exposed")>=3?14:0,()=>{
                    Set("exposed",Math.Max(0,V("exposed")-4));s.Trust=Math.Max(0,s.Trust-2);},V("exposed")==0?"No exposed households.":null);
                Offer("drive","Organise a fuel drive","Purchase two fuel directly for the lodges. No timber enters general storage.",4,warmth<need && V("fuel")<4?4:0,
                    ()=>Add("fuel",2),V("fuel")>=30?"Fuel racks full.":null);
                if(V("exposed")>=4)b.Warn("Cold rooms are slowing recovery. Share rooms and refill fuel racks.");
                b.Badge("Through the long winter",V("warmDays")>=6);
                break;
            }
            case 104:
            {
                int plots=Math.Max(1,ReviewSites(n.Id).Count(x=>x.Nation==n.Id && x.Complete && x.Kind is B.Farm or B.Farmhouse or B.Pasture));
                if(review)
                {
                    int rainfall=CurrentSeason==Season.Spring?3:1;
                    int demand=V("irrigate")>0?Math.Min(plots,4):0;
                    int water=V("water")+rainfall-demand;
                    if(water<0){Add("dry");Set("irrigate",0);}
                    else if(demand>0){Add("watered");Timed("dry");}
                    if(water>6+V("levees")*2){Add("flood");water=3;}
                    Set("water",Math.Max(0,water));break;
                }
                b.Describe("Wetland sluices",$"Reservoir {V("water")}/{6+V("levees")*2} · daily draw {(V("irrigate")>0?Math.Min(plots,4):0)} · flooded channels {V("flood")} · dry fields {V("dry")}\nSpring brings three water per day, other seasons one. Irrigation improves harvest until the channel runs dry. Overflow damages roads.");
                Offer("levee","Build a levee","Raise capacity by two. Repair one flooded channel.",6,V("water")>=5?11:4,()=>{
                    Add("levees");Timed("flood");},V("levees")>=2+stage?"All available banks reinforced.":null);
                Offer("gates",V("irrigate")==0?"Open the gates":"Close the gates",V("irrigate")==0?$"Draw {Math.Min(plots,4)} water for a stronger harvest.":"Let the reservoir refill.",0,
                    V("irrigate")==0 && V("water")>=3 || V("irrigate")>0 && V("water")<2?10:0,()=>Set("irrigate",1-V("irrigate")));
                Offer("spill","Open the spillway","Release up to six water. Clear one flood and one dry field.",0,V("flood")>0 || V("water")>=5+V("levees")*2?15:0,()=>{
                    Set("water",Math.Max(0,V("water")-6));Timed("flood");Timed("dry");},V("water")==0?"No water to divert.":null);
                if(V("flood")>1 || V("dry")>1)b.Warn("Water distribution has failed. Refill or divert the reservoir.");
                b.Badge("Floodplain harvest",V("watered")>=10 && V("dry")+V("flood")==0);
                break;
            }
            case 105:
            {
                int soldiers=s.Census.Members[(int)PoliticalInterest.Officers];
                int volunteers=Math.Max(0,s.Census.Adults-soldiers);
                if(review)
                {
                    if(V("pledge")>0 && Day>=V("musterDay"))
                    {
                        bool met=V("pledge")<=soldiers+Math.Min(volunteers,V("auxiliaries"));
                        if(met){Add("honoured");Timed("arrears");Set("guard",4+stage);}
                        else Add("arrears");
                        Minute(n,"Defence muster",met?"Service obligation fulfilled.":"The promised strength failed to assemble.",met?3:-4);
                        if(V("oath")>0)
                        {
                            bool kept=met && CareVolunteer(n,V("oath"))!=null && CareVolunteer(n,V("otherClan"))!=null;
                            if(kept){Add("oathsKept");CollectiveSide(s,PoliticalInterest.Regional,5+stage);}
                            else Add("arrears");
                            Minute(n,"Ceremonial obligation",kept?"Both households witnessed a complete muster.":"The public oath was broken.",kept?3:-3);
                            Set("oath",0);Set("otherClan",0);
                        }
                        Set("pledge",0);Set("auxiliaries",0);
                    }
                    else Timed("guard");
                    break;
                }
                int target=Math.Max(2,(s.Census.Adults+5)/6);
                b.Describe("Mutual defence covenant",$"Serving {soldiers} · pledged {V("pledge")} · auxiliaries {V("auxiliaries")} · review day {V("musterDay")} · defaults {V("arrears")}\nHonour a muster to improve fortifications. Auxiliary duty diverts farm labour. Defaults weaken influence.");
                Offer("muster","Convene a muster",$"Pledge {target} defenders for inspection in four days.",5,V("guard")==0?8:0,()=>{
                    Set("pledge",target);Set("musterDay",Day+4);},V("pledge")>0?"A muster is underway.":null);
                Offer("aux","Call civilian auxiliaries","Pledge up to three non-soldiers to support duties. No troops are created.",1,V("pledge")>soldiers+V("auxiliaries")?14:0,
                    ()=>Set("auxiliaries",Math.Min(volunteers,V("auxiliaries")+3)),V("pledge")==0 || V("auxiliaries")>=volunteers?"Needs an open muster and available civilians.":null);
                Offer("revise","Renegotiate obligations","Reduce the muster by two, minimum one. Clear a past default. Lose two authority.",0,V("arrears")>0?11:0,()=>{
                    if(V("pledge")>0)Set("pledge",Math.Max(1,V("pledge")-2));Timed("arrears");s.Legitimacy=Math.Max(0,s.Legitimacy-2);},V("pledge")<=1 && V("arrears")==0?"No obligation to renegotiate.":null);
                if(V("arrears")>0)b.Warn("A default threatens the covenant. Renegotiate or complete a muster.");
                b.Badge("Common defence",V("honoured")>=3 && V("arrears")==0);
                break;
            }
            case 106:
            {
                var mentor=Member("elder");var pupil=Member("pupil");
                if(review)
                {
                    if(V("elder")!=0 && mentor==null)
                    {
                        Set("elder",0);Set("wisdom",V("notes"));Set("notes",0);Set("pupil",0);
                        Minute(n,"Knowledge at risk","Only the recorded lessons survived the vacancy.",-3);
                    }
                    else if(mentor!=null && mentor.Hunger<20 && mentor.Health>50)Set("wisdom",Math.Min(12,V("wisdom")+1));
                    break;
                }
                var pool=Trials(n);
                var candidate=pool.Where(c=>c!=mentor).MaxBy(c=>c.Age);
                var novice=pool.Where(c=>c!=mentor).MinBy(c=>c.Age);
                b.Describe("Living library",$"Elder {Who(mentor)} · apprentice {Who(pupil)} · wisdom {V("wisdom")}/12 · recorded {V("notes")}\nA healthy, fed elder adds one lesson per day. Unrecorded wisdom is lost if the seat becomes vacant. Lessons improve research.");
                Offer("elder","Invite a senior teacher",$"Invite {Who(candidate)}. Begin with knowledge based on years lived.",2,14,()=>{
                    Set("elder",candidate!.Id);Set("wisdom",Math.Clamp(V("wisdom")+(int)candidate.Age/15,1,12));},mentor!=null?"There is a serving teacher.":candidate==null?"No available teacher.":null);
                Offer("apprentice","Recruit an apprentice",$"Give {Who(novice)} responsibility for the teaching record.",4,11,()=>Set("pupil",novice!.Id),
                    mentor==null || novice==null || pupil!=null?"Needs a teacher, a second adult and a vacancy.":null);
                Offer("record","Preserve lessons",$"Copy up to {2+stage} lessons and train the apprentice.",1,9,()=>{
                    Set("notes",Math.Min(V("wisdom"),V("notes")+2+stage));Feel(pupil!,2);},pupil==null || mentor==null || V("notes")>=V("wisdom")?"Needs an apprentice and new lessons.":null);
                Offer("pass","Pass on the library","Promote the pupil. Retain recorded lessons and release the teacher.",0,V("notes")>=9?13:0,()=>{
                    Set("elder",pupil!.Id);Set("wisdom",V("notes"));Set("notes",0);Set("pupil",0);Add("transfers");Set("lesson",0);},mentor==null || pupil==null || V("notes")<3?"Record three lessons first.":null);
                if(mentor!=null && V("wisdom")-V("notes")>6)b.Warn("Many lessons depend on one teacher. Train an apprentice.");
                b.Badge("Across generations",V("transfers")>=2);
                break;
            }
            case 107:
            {
                var senior=Member("matriarch");var heir=Member("steward");
                if(review)
                {
                    if(senior==null && V("matriarch")!=0)
                    {
                        Set("matriarch",heir?.Id??0);Set("steward",0);
                        if(heir!=null){Add("lines");Minute(n,"Household succession",$"{Who(heir)} took the chair.",3);}
                        else{Set("divided",1);Minute(n,"Vacancy","The extended household lacks a representative.",-3);}
                    }
                    Timed("visits");
                    break;
                }
                // The national population model has no sex field. Matriarch
                // is a household office and follows the family's designation.
                var pool=Trials(n);
                var chair=pool.MaxBy(c=>c.Age);
                var next=pool.Where(c=>c!=senior).OrderByDescending(c=>c.Parent==senior?.Id).ThenByDescending(c=>c.Family==senior?.Family).ThenBy(c=>c.Age).FirstOrDefault();
                b.Describe("Matriarch’s household",$"Matriarch {Who(senior)} · nominated steward {Who(heir)} · visits {V("visits")} days\nThe designated senior speaks for the extended household. A trained steward inherits that office. Visits reduce housing costs.");
                Offer("circle","Convene the circle",$"Seat {Who(chair)} as senior household representative and reunite a divided household.",4,14,
                    ()=>{Set("matriarch",chair!.Id);Set("divided",0);},chair==null || senior!=null?"Requires a vacant chair and a resident adult.":null);
                Offer("steward","Designate a steward",$"Train {Who(next)}. Children and kin take precedence, then an adopted household member.",2,12,
                    ()=>Set("steward",next!.Id),senior==null || next==null || heir!=null?"Requires the matriarch and a vacant appointment.":null);
                Offer("visits","Visit the extended household",$"Spend {3+stage} days supporting housing and raising household happiness.",3,9,()=>{
                    foreach(var c in pool)if(c.Family==senior!.Family || c==heir)Feel(c,4);
                    Set("visits",3+stage);Add("circles");},senior==null || V("visits")>0?"A free matriarch is required.":null);
                Offer("handover","Confer the household office","Transfer the chair before a vacancy. End current visits.",0,V("circles")>V("lines")?7:0,()=>{
                    Set("matriarch",heir!.Id);Set("steward",0);Set("visits",0);Add("lines");},senior==null || heir==null?"Name a steward first.":null);
                if(V("divided")>0)b.Warn("A disputed chair is weakening family support. Convene the circle.");
                b.Badge("A continuous line",V("lines")>=2 && V("circles")>=2);
                break;
            }
            case 108:
            {
                var champion=Member("winner");
                if(review)
                {
                    Timed("honour");
                    if(V("contest")>0 && Day>=V("contest"))
                    {
                        var a=Member("challenger");var d=Member("defender");
                        int Rank(Citizen? c)=>c==null?int.MinValue:(int)(c.Health+c.Experience*4-c.Fatigue+c.Happiness*.2f)+Math.Min(40,c.ServiceDays);
                        if(a==null || d==null){Set("dispute",1);Minute(n,"Cancelled trial","A contestant left the field.",-2);}
                        else
                        {
                            var victor=Rank(a)>Rank(d)?a:d;
                            Set("winner",victor.Id);Set("honour",3+stage);Add("trials");
                            Feel(victor,5);Feel(victor==a?d:a,-3);Set("dispute",V("backed")!=0 && V("backed")!=victor.Id?1:0);
                            Minute(n,"Public trial",$"{Who(victor)} prevailed. Scores {Rank(a)} and {Rank(d)}.",V("dispute")==0?2:-3);
                        }
                        Set("contest",0);Set("backed",0);
                    }
                    break;
                }
                var pool=Trials(n).OrderByDescending(c=>c.Unit!=null).ThenByDescending(c=>c.Experience+c.ServiceDays).Take(2).ToArray();
                bool active=V("contest")>0;
                var challenger=Member("challenger");var defender=Member("defender");
                b.Describe("Open field trials",$"Champion {Who(champion)} · honour {V("honour")} days · next trial {V("contest")}\nService, experience, health and morale count. Fatigue hurts. Backing the loser causes a dispute.");
                Offer("trials","Open the trials",$"Invite {Who(pool.FirstOrDefault())} and {Who(pool.LastOrDefault())} to a non-lethal trial in three days.",6,V("honour")==0?10:0,()=>{
                    Set("challenger",pool[0].Id);Set("defender",pool[1].Id);Set("contest",Day+3);},active || pool.Length<2 || V("dispute")>0?"Need two contestants and no pending dispute or trial.":null);
                foreach(var key in new[]{"challenger","defender"})
                {
                    var c=key=="challenger"?challenger:defender;
                    Offer("back"+key,"Back "+Who(c),"Endorse this contestant. Raise their morale by eight and risk a dispute.",1,c==null?0:(int)c.Health,
                        ()=>{Set("backed",c!.Id);Feel(c,8);},!active || c==null || V("backed")!=0?"Requires an open trial without a favourite.":null);
                }
                Offer("truce","Settle the result","Resolve the dispute and end champion bonuses.",0,15,()=>{Set("dispute",0);Set("honour",0);},V("dispute")==0?"No disputed trial.":null);
                if(V("dispute")>0)b.Warn("The result has been challenged. Settle the dispute to resume trials.");
                b.Badge("Witnessed by all",V("trials")>=3 && V("dispute")==0);
                break;
            }
            case 109:
            {
                var herd=WildById(V("herd"));
                bool seen=herd!=null && CanTrack(n.Id,herd);
                if(review)
                {
                    if(V("rest")>0 && seen && herd!.Count>=V("baseline"))Add("recoveries");
                    Timed("rest");Timed("patrol");
                    if(V("huntDay")!=Day)Set("taken",0);
                    if(V("patrol")==0)Set("quota",0);
                    break;
                }
                var target=NearbyWild(center,35+stage*7).Where(g=>g.Role==WildRole.Hunt && CanTrack(n.Id,g) && g.Count>0 && !g.Traits.Predator)
                    .MaxBy(g=>g.Count-g.Pressure);
                b.Describe("Hunting ground census",$"{(seen?herd!.Name+" · "+herd.Count+" animals":"No visible herd under watch")} · quota {V("quota")} · taken {V("taken")} · rest {V("rest")} days\nCensus patrols support scouting. A herd can receive a stricter limit than the national plan. Existing refuges and conservation limits always apply.");
                Offer("survey","Survey wildlife",target==null?"Map hunting trails for scouting. Enable food and reveal a herd to regulate harvests.":$"Map trails around {target.Name}. Count {target.Count} animals.",3,V("patrol")<=1?13:0,()=>{
                    Set("herd",target?.Id??0);Set("baseline",target?.Count??0);Set("patrol",4+stage);Set("quota",0);Add("surveys");},V("rest")>0?"Let the herd rest first.":null);
                Offer("quota","Allocate hunting rights","Limit the surveyed herd to one animal per day for the rest of the patrol.",0,V("quota")==0?7:0,
                    ()=>Set("quota",1),!seen || V("patrol")==0 || V("rest")>0 || V("quota")==1?"Survey an accessible herd without a quota.":null);
                Offer("close","Rest the ground","Prohibit the harvest of this herd for three days. Count days without decline.",0,seen && herd!.Count<V("baseline")?16:0,
                    ()=>{Set("rest",3);Set("baseline",herd!.Count);Set("quota",0);},!seen || V("rest")>0?"Needs a visible herd outside a closure.":null);
                Offer("map","Share trail maps","End a patrol and share scouting knowledge for two trust. Does not cancel a closure.",0,!seen?5:0,
                    ()=>{Set("patrol",0);Set("quota",0);s.Trust=Math.Min(100,s.Trust+2);Add("maps");},V("patrol")==0?"Conduct a survey.":null);
                if(seen && herd!.Count*2<V("baseline"))b.Warn("The herd has fallen below half the original count. Rest the ground.");
                b.Badge("Returning herds",HasFood?V("recoveries")>=5:V("maps")>=4);
                break;
            }
            case 110:
            {
                var delegateNow=Member("collector");
                if(review)
                {
                    Timed("permit");
                    if(V("permit")==0){Timed("exhaustion");Set("harvested",0);break;}
                    if(delegateNow==null){Set("permit",0);break;}
                    if(V("harvested")>3)Add("exhaustion");
                    else if(V("harvested")>0 || !HasFood && n.Production[(int)Resource.Food]>0)Add("fair");
                    Set("harvested",0);break;
                }
                var replacement=Trials(n).Where(c=>c!=delegateNow && c.Unit==null).OrderBy(c=>c.Wealth).FirstOrDefault();
                b.Describe("Rotating gathering rights",$"Spokesperson {Who(delegateNow)} · permit {V("permit")} days · strain {V("exhaustion")} · collected {V("harvested")}\nRotation alternates access between eastern and western patches. Leave the other side to recover. More than three gathered units a day strain the land. In campaigns without wildlife, rotate the national forage bonus.");
                Offer("rotate","Rotate harvesting rights",$"Give {Who(replacement)} the {(V("east")==0?"eastern":"western")} half of the range for {4+stage} days. Ease one strain.",3,V("permit")==0 && V("restKeeper")==0?12:0,()=>{
                    Set("east",1-V("east"));Set("collector",replacement!.Id);Set("permit",4+stage);Set("harvested",0);Add("rotations");Timed("exhaustion");},replacement==null?"Needs a new civilian representative.":null);
                Offer("extend","Extend the current permit","Add two days of foraging. Add two strain.",0,V("permit")==1 && V("exhaustion")<2?6:0,
                    ()=>{Add("permit",2);Add("exhaustion",2);},V("permit") is 0 or >6?"Requires a short active permit.":null);
                Offer("fallow","Retire the permit","Release the regional restriction and lose the bonus. Remove four strain.",0,V("exhaustion")>=3?18:0,()=>{
                    Set("permit",0);Set("exhaustion",Math.Max(0,V("exhaustion")-4));Set("harvested",0);},V("permit")==0 && V("exhaustion")==0?"Grounds already resting.":null);
                if(V("exhaustion")>=4)b.Warn("The grounds are losing productivity. Retire or rotate rights.");
                b.Badge("Gather in turns",V("rotations")>=3 && V("fair")>=3);
                break;
            }
            case 111:
            {
                var t=Town("ford");
                if(review)
                {
                    if(V("ford")==0)break;
                    if(t==null){Set("ford",0);Set("maintenance",0);break;}
                    int wear=State.Weather.Values.Any(w=>w.Kind==WeatherHazard.Flood && w.Nation==n.Id && w.Starts<=Day && w.Ends>Day)?3:1;
                    Set("maintenance",Math.Max(0,V("maintenance")-wear));
                    if(V("maintenance")==0){Support(t,-2);break;}
                    if(t.CapitalAccess && V("boats")>0){Add("returns");Support(t,1);}
                    Timed("boats");break;
                }
                var shore=State.Settlements.Values.Where(x=>x.Nation==n.Id && x.AbandonedDay==null && Occupant(x)==null)
                    .MinBy(x=>Terrain.Height(x.Center)+(x.Capital?10:0));
                b.Describe("River crossing service",$"Landing {t?.Name??"unassigned"} · maintenance {V("maintenance")} · ferry days {V("boats")} · connected days {V("returns")}\nFloods cost three upkeep per day. An operating service improves loyalty when a route to the capital exists. Route planning remains under your control.");
                Offer("crossing","Establish a crossing",$"Assign the lowland landing at {shore?.Name}. Provide {6+stage} days of maintenance.",7,14,()=>{
                    Set("ford",shore!.Id);Set("maintenance",6+stage);},shore==null || t!=null?"Requires an available town and no crossing.":null);
                Offer("ferry","Fund the ferry","Order three days of ferry service. A connected landing gains one loyalty a day.",2,V("boats")==0?10:0,()=>Set("boats",3),
                    t==null || V("maintenance")==0 || V("boats")>0?"A maintained, available landing is required.":null);
                Offer("dredge","Clear the channel","Pay two timber for another six maintenance points.",0,V("maintenance")<=2?17:0,
                    ()=>{SpendNear(n.Id,Resource.Wood,2,center);Add("maintenance",6);},t==null || V("maintenance")>4 || !Stock(Resource.Wood,2)?"Needs a worn crossing and two local wood.":null);
                Offer("decommission","Withdraw the landing","Stop the service without further upkeep. Lose two trust.",0,V("maintenance")==0?7:0,()=>{
                    Set("ford",0);Set("maintenance",0);Set("boats",0);s.Trust=Math.Max(0,s.Trust-2);},t==null?"No landing assigned.":null);
                if(t!=null && V("maintenance")==0)b.Warn("A failed landing costs two loyalty a day. Clear the channel or withdraw.");
                b.Badge("Reliable passage",V("returns")>=8);
                break;
            }
            case 112:
            {
                if(review)
                {
                    if(V("vow")==0)break;
                    if(Member("custodian")==null && CareVolunteer(n,V("successor")) is {} heir)
                    {
                        Set("custodian",heir.Id);Set("vow",Day+2+stage);Set("successor",0);Set("succeeded",1);Add("inherited");
                        Minute(n,"Inherited vow",$"{heir.PersonalName} accepted the unfinished obligation. No payment has yet been made.",1);
                        break;
                    }
                    if(Member("custodian")==null || Day>V("vow"))
                    {
                        Set("vow",0);Set("successor",0);Add("obligations");Minute(n,"Inherited obligation","An unfulfilled family promise passed to the next custodian.",-2);
                    }
                    break;
                }
                var ancestor=State.CitizenArchive.Values.LastOrDefault(x=>x.Nation==n.Id && !x.Emigrated && x.Id!=V("record"));
                var witness=Trials(n).MaxBy(c=>c.Age);
                int person=ancestor?.Id??witness?.Id??0;
                var custodian=Trials(n).OrderByDescending(c=>c.Parent==person).ThenBy(c=>c.Age).FirstOrDefault(c=>c.Id!=person);
                string story=ancestor!=null?$"{ancestor.Name}, {ancestor.Occupation}, died on day {ancestor.LastDay}":$"founding witness {Who(witness)}";
                b.Describe("Household obligations",$"Next record · {story}\nCustodian {Who(Member("custodian"))} · vow due {V("vow")} · inherited debts {V("obligations")} · promises kept {V("kept")}\nAn unfulfilled vow impairs national influence.");
                Offer("archive","Record an ancestor",$"Record {story}. Entrust {Who(custodian)} with a family promise for {4+stage} days.",3,8,()=>{
                    Set("record",person);Set("custodian",custodian!.Id);Set("vow",Day+4+stage);Set("succeeded",0);Set("successor",0);},V("vow")!=0 || custodian==null?"Finish the active vow or find a second adult.":null);
                Offer("honour","Honour the promise","Transfer three gold to the custodian for household care. Gain three authority.",3,11,()=>{
                    Member("custodian")!.Wealth+=3;Set("vow",0);Set("successor",0);Add("kept");s.Legitimacy=Math.Min(100,s.Legitimacy+3);},V("vow")==0 || Member("custodian")==null?"Record a family obligation.":null);
                Offer("release","Resolve inherited debts","Discharge one inherited obligation at a cost of two authority.",0,15,()=>{
                    Timed("obligations");s.Legitimacy=Math.Max(0,s.Legitimacy-2);},V("obligations")==0?"No unpaid obligation.":null);
                if(V("obligations")>0)b.Warn("A family promise remains unsettled. Resolve inherited debts.");
                b.Badge("Keeper of promises",V("kept")>=4 && V("obligations")==0);
                break;
            }
            case 113:
            {
                int index=V("grove")-1;
                bool marked=(uint)index<Terrain.Deposits.Count && Terrain.Deposits[index].Kind==DepositKind.Forest;
                if(review)
                {
                    if(!marked)break;
                    var d=Terrain.Deposits[index];
                    int intrusion=ReviewSites(n.Id).Count(x=>x.Nation==n.Id && x.Kind==B.LumberCamp && x.Position.DistanceTo(d.Position)<d.Radius+4);
                    if(intrusion>0 && V("buffer")==0)Add("damage");
                    else {Add("protected");Timed("damage");}
                    Timed("buffer");break;
                }
                int forest=Terrain.Deposits.FindIndex(d=>d.Kind==DepositKind.Forest && d.Position.DistanceTo(center)<=45+stage*5 && VisibilityAt(n.Id,d.Position)!=Sight.Unexplored);
                b.Describe("Grove boundary",$"{(marked?"Protected forest "+(index+1):"No boundary marked")} · damage {V("damage")} · buffer {V("buffer")} days\nProtection suspends national timber gathering at the marked deposit. Nearby lumber camps create disputes unless buffered. A maintained grove supports recovery.");
                Offer("ward","Mark a grove","Reserve an eligible local forest. Felling there stops until the boundary is released.",4,12,
                    ()=>Set("grove",forest+1),marked || forest<0?"Reveal a forest near the capital or release the existing grove.":null);
                Offer("buffer","Maintain a buffer",$"Fund {5+stage} days of protection and remove one damage.",3,V("buffer")<=1?9:0,()=>{
                    Set("buffer",5+stage);Timed("damage");},!marked || V("buffer")>1?"A marked grove needs to be due for renewal.":null);
                Offer("remove","Release the boundary","Restore logging rights. Clear disputes and lose four trust.",0,V("damage")>3?13:0,()=>{
                    Set("grove",0);Set("damage",0);Set("buffer",0);s.Trust=Math.Max(0,s.Trust-4);},!marked?"No existing boundary.":null);
                Offer("outreach","Recruit local wardens","Gain two trust and ease one dispute. Survey duty is available every six days.",2,4,()=>{
                    Set("outreach",Day+6);s.Trust=Math.Min(100,s.Trust+2);Timed("damage");},V("outreach")>Day?"Wardens are on duty.":null);
                if(V("damage")>1)b.Warn("Forestry and stewardship conflict. Maintain a buffer or release the boundary.");
                b.Badge("A living sanctuary",V("protected")>=10 && V("damage")==0);
                break;
            }
            case 114:
            {
                var a=Member("guest");var d=Member("host");
                if(review)
                {
                    if(V("pledged")==0)break;
                    if(a==null || d==null || a.Happiness<30 || d.Happiness<30){Set("pledged",0);Set("breach",1);break;}
                    if(Day>=V("pledged"))
                    {
                        foreach(var member in new[]{a,d})
                        {
                            Feel(member,5);
                            if(State.Buildings.GetValueOrDefault(member.Home) is {} home && SettlementOf(home) is {} town && town.Nation==n.Id)Support(town,3);
                        }
                        Add("ties");Set("pledged",0);Minute(n,"Exchange complete","Both households renewed their bond.",3);
                    }
                    break;
                }
                var pool=Trials(n);
                var guest=pool.OrderBy(c=>c.Happiness).FirstOrDefault();
                int Place(Citizen c)=>State.Buildings.GetValueOrDefault(c.Home)?.Settlement??0;
                var host=pool.Where(c=>guest!=null && HouseholdAccount(c)!=HouseholdAccount(guest)).OrderByDescending(c=>Place(c)!=Place(guest!)).ThenByDescending(c=>c.Happiness).FirstOrDefault();
                bool paired=a!=null && d!=null;
                b.Describe("Visiting households",$"{Who(a)} and {Who(d)} · bond due {V("pledged")} · completed {V("ties")}\nTwo households (preferably from separate towns) exchange support. Each town gains loyalty on completion. The bond breaks if either visitor leaves or falls below 30 happiness.");
                Offer("visit","Arrange a visit",$"Invite {Who(guest)} and {Who(host)}. Both households must consent before a pledge.",3,8,()=>{
                    Set("guest",guest!.Id);Set("host",host!.Id);},host==null || V("pledged")!=0 || V("breach")>0?"Resolve any breach and find two households without an active bond.":null);
                Offer("pledge","Bind the households",$"Both speakers undertake {6-stage} days of support.",1,12,()=>Set("pledged",Day+6-stage),
                    !paired || V("breach")>0 || V("pledged")!=0 || Math.Min(a!.Happiness,d!.Happiness)<40?"Resolve any breach and invite two speakers with 40 happiness.":null);
                Offer("gifts","Exchange household gifts","Pay each visitor two gold and restore six happiness.",4,paired && Math.Min(a!.Happiness,d!.Happiness)<40?18:0,()=>{
                    a!.Wealth+=2;d!.Wealth+=2;Feel(a,6);Feel(d,6);Set("breach",0);},paired?null:"Arrange a visit first.");
                Offer("honour","Settle a breach","End a disputed bond. Lose three authority.",0,14,()=>{
                    Set("breach",0);s.Legitimacy=Math.Max(0,s.Legitimacy-3);},V("breach")==0?"No disputed bond.":null);
                if(V("breach")!=0)b.Warn("A household withdrew. Make gifts or settle the breach.");
                b.Badge("Kin across borders",V("ties")>=3);
                break;
            }
            case 115:
            {
                int season=(int)CurrentSeason;
                int next=(season+1)%4;
                if(review)
                {
                    if(V("season")==season+1 && Member("speaker")!=null)break;
                    Set("season",season+1);
                    var choice=Member("nominee"+season);
                    Set("speaker",choice?.Id??0);
                    if(choice!=null)
                    {
                        Set("nominee"+season,0);Add("seasons");
                        Minute(n,CurrentSeason.ToString(),$"{Who(choice)} opened the seasonal session.",3);
                    }
                    else if(DaysToNextSeason==6)Minute(n,CurrentSeason.ToString(),"The council has no representative.",-3);
                    break;
                }
                var interest=new[]{PoliticalInterest.Labour,PoliticalInterest.Commerce,PoliticalInterest.Industry,PoliticalInterest.Regional};
                Citizen? Nominee(int i)=>Trials(n).OrderByDescending(c=>Interest(c)==interest[i]).ThenByDescending(c=>c.Happiness).FirstOrDefault(c=>c.Id!=V("speaker"));
                var now=Nominee(season);var later=Nominee(next);
                b.Describe("Seasonal delegations",$"{CurrentSeason} · {Who(Member("speaker"))} · next session in {DaysToNextSeason} days · next delegate {Who(Member("nominee"+next))}\nSpring supports harvesting, summer trade, autumn industry and winter recovery. Representatives stand down at the change of season.");
                Offer("nominate","Nominate a speaker",$"Call {Who(now)} to serve until the season changes.",3,12,()=>{
                    Set("speaker",now!.Id);Set("season",season+1);},now==null || Member("speaker")!=null?"The current seat must be vacant.":null);
                Offer("slate","Prepare the next delegation",$"Nominate {Who(later)} for {(Season)next}. Planned appointments earn trust.",2,10,()=>Set("nominee"+next,later!.Id),
                    later==null || Member("nominee"+next)!=null?"A nominee is required and the slate must be empty.":null);
                Offer("recall","Recall the speaker","Dismiss the current representative. Lose two trust.",0,0,()=>{
                    Set("speaker",0);s.Trust=Math.Max(0,s.Trust-2);},Member("speaker")==null?"No speaker in office.":null);
                if(Member("speaker")==null && Day>s.Founded)b.Warn("Seasonal business suspended. Nominate a speaker.");
                b.Badge("A full calendar",V("seasons")>=4);
                break;
            }
            case 116:
            {
                if(review)
                {
                    if(V("date")==0)break;
                    int present=0;
                    foreach(var c in ReviewRoster(n.Id))if(CanServe(c,n.Id) && c.Embarked==0 &&
                        c.Position.DistanceTo(center)<=V("radius"))present++;
                    Set("attendance",Math.Max(present,V("attendance")));
                    if(Day>=V("date"))
                    {
                        bool met=V("attendance")>=V("quorum");
                        if(met){Add("gatherings");Timed("misses");Set("mandateEnd",Day+3+stage);}
                        else Add("misses");
                        Minute(n,"Gathering",$"{V("attendance")} present for a quorum of {V("quorum")}. "+(met?"Mandate granted.":"No decision reached."),met?4:-4);
                        Set("date",0);
                    }
                    break;
                }
                int need=1+s.Census.Adults/2;
                b.Describe("Great gathering",$"Capital · radius {V("radius")} · closing day {V("date")} · best attendance {V("attendance")}/{V("quorum")}\nA majority must physically attend on the same day. Move citizens near the capital before the review. Missed meetings erode influence.");
                Offer("invite","Summon the gathering",$"Invite {need} adults to the capital. Count attendance for three days within {20+3*stage} tiles.",7,8,()=>{
                    Set("attendance",0);Set("date",Day+3);Set("radius",20+3*stage);Set("quorum",need);Set("postponed",0);},V("date")!=0?"A gathering is in session.":null);
                Offer("camp","Open satellite camps","Increase the active radius by ten tiles for four local timber.",2,V("attendance")<V("quorum")?13:0,()=>{
                    SpendNear(n.Id,Resource.Wood,4,center);Add("radius",10);},V("date")==0 || V("radius")>=40 || !Stock(Resource.Wood,4)?"Needs four wood and an active gathering under 40 tiles.":null);
                Offer("postpone","Extend the session","Delay the deadline by two days. Lose two trust.",0,V("date")==Day+1 && V("attendance")<V("quorum")?12:0,()=>{
                    Add("date",2);Set("postponed",1);s.Trust=Math.Max(0,s.Trust-2);},V("date")==0 || V("postponed")>0?"One extension per active gathering.":null);
                Offer("hearing","Hold a local hearing","Rebuild confidence after a missed gathering. Remove one failure.",3,15,()=>Timed("misses"),V("misses")==0?"No recent failures.":null);
                if(V("misses")>0)b.Warn("Delegations arrived too late. Hold a local hearing.");
                b.Badge("In one place",V("gatherings")>=3);
                break;
            }
            case 117:
            {
                var station=Town("passTown");
                if(review)
                {
                    Set("transit",0);
                    if(station==null || V("supplies")==0)break;
                    int risk=CurrentSeason==Season.Winter?2:1;
                    Set("supplies",Math.Max(0,V("supplies")-risk));
                    if(station.CapitalAccess)
                    {
                        Add("crossings");Set("transit",1);Support(station,1);
                    }
                    else Add("closures");
                    break;
                }
                var high=State.Settlements.Values.Where(t=>t.Nation==n.Id && t.AbandonedDay==null && Occupant(t)==null)
                    .MaxBy(t=>Terrain.Height(t.Center)+t.Center.DistanceTo(center)/5);
                b.Describe("Pass and valley compact",$"{station?.Name??"Unassigned"} · packs {V("supplies")} · crossings {V("crossings")} · closures {V("closures")}\nA maintained station aids hauling along connected routes. Winter consumes two packs per day. A disconnected valley must restore capital access.");
                Offer("waystation","Establish a waystation",$"Support the highest or most remote valley at {high?.Name}. Provision {4+stage} packs.",6,12,()=>{
                    Set("passTown",high!.Id);Set("supplies",4+stage);Set("transit",0);},high==null || high==station?"Needs a new eligible valley.":null);
                Offer("pack","Restock the station","Turn four wood from the capital into six supply packs.",0,V("supplies")<=2?11:0,()=>{
                    SpendNear(n.Id,Resource.Wood,4,center);Add("supplies",6);},station==null || !Stock(Resource.Wood,4) || V("supplies")>6?"Needs a station, four timber and space.":null);
                Offer("escort","Organise a mountain escort","Clear two previous closures and supply two packs. Requires a serving soldier or veteran.",2,V("closures")>0?14:0,()=>{
                    Set("closures",Math.Max(0,V("closures")-2));Set("supplies",Math.Min(12,V("supplies")+2));},station==null || s.Census.Veterans+s.Census.Members[3]==0?"A station and experienced escorts are required.":null);
                Offer("close","Retire the route","Abandon station supplies and settle closure claims at a cost of three trust.",0,V("closures")>=4?17:0,()=>{
                    Set("supplies",0);Set("transit",0);Set("closures",0);Set("passTown",0);s.Trust=Math.Max(0,s.Trust-3);},station==null?"No open route.":null);
                if(V("closures")>=2 || station!=null && V("supplies")==0)b.Warn("Restock or close the pass. Inspect the valley road.");
                b.Badge("Year-round passage",V("crossings")>=12);
                break;
            }
            case 118:
            {
                if(review)
                {
                    Timed("watch");Timed("closure");
                    if(V("watch")>0 && V("closure")>0)Add("protected");
                    if(V("catch")>6)Add("pressure");else if(V("closure")>0)Timed("pressure");
                    Set("catch",0);break;
                }
                var ship=State.Vessels.Values.Where(x=>x.Nation==n.Id && x.Health>0 && x.Health<Rules.Vessels[x.Kind].Health &&
                    !x.Moving && x.Repair==null && x.Position.DistanceTo(center)<=60+stage*20).MinBy(x=>x.Health/Rules.Vessels[x.Kind].Health);
                b.Describe("Coastal watch",$"Watch {V("watch")} days · fishing closure {V("closure")} days · catch {V("catch")} · pressure {V("pressure")}\nA catch above six strains the local agreement. A closure blocks fishing nationwide and eases pressure. A watch can reach stationary vessels within {60+stage*20} tiles.");
                Offer("watch","Organise a shore watch","Maintain rescue readiness and improve sailing for six days.",5,8,()=>Set("watch",6),V("watch")>1?"Watch is already on duty.":null);
                Offer("sanctuary","Agree a fishing closure","Close fishing for three days. Existing fishing policies remain in force afterwards.",0,V("pressure")>0?14:0,
                    ()=>Set("closure",3),!HasFood || V("closure")>0?"Requires food inventories and open waters.":null);
                Offer("rescue","Send a repair launch",$"Spend three local timber to restore up to 20 hull to vessel #{ship?.Id}. Uses two watch days.",2,18,()=>{
                    SpendNear(n.Id,Resource.Wood,3,center);ship!.Health=Math.Min(Rules.Vessels[ship.Kind].Health,ship.Health+20);Add("watch",-2);Add("rescues");},
                    ship==null || V("watch")<2 || !Stock(Resource.Wood,3)?"Needs three timber, two watch days and a nearby damaged vessel at rest.":null);
                Offer("practice","Practise a rescue","Use two watch days for a training exercise. Gain one authority.",1,2,()=>{
                    Add("watch",-2);Add("drills");s.Legitimacy=Math.Min(100,s.Legitimacy+1);},V("watch")<2?"Two watch days required.":null);
                if(V("pressure")>2)b.Warn("Fishing rights are disputed. Agree a closure to restore confidence.");
                b.Badge("A watch in every harbour",V("rescues")>=2 || V("drills")>=5 && (!HasFood || V("protected")>=3));
                break;
            }
            case 119:
            {
                var teacher=Member("narrator");var pupil=Member("listener");
                if(review)
                {
                    if(teacher==null && V("narrator")>0)
                    {
                        Set("narrator",0);Set("forgotten",1);Set("verses",Math.Min(V("verses"),V("memory")));
                        Minute(n,"A voice falls silent","Only verses backed by a witnessed historical event survived.",-2);
                    }
                    if(V("narrator")>0 && Day-V("lastTelling")>5 && V("verses")>V("memory")){Timed("verses");Set("forgotten",1);}
                    break;
                }
                var speakers=Trials(n);
                var teller=speakers.Where(c=>c!=teacher).OrderByDescending(c=>c.Age+c.ServiceDays).FirstOrDefault();
                var learner=speakers.Where(c=>c!=teacher).OrderBy(c=>c.Age).FirstOrDefault();
                b.Describe("Chain of storytellers",$"Narrator {Who(teacher)} · listener {Who(pupil)} · verses {V("verses")}/6 · recitals {V("recitals")}\nA narrator transmits stories of the national record. After five days without a recital one verse fades each day. Teach a listener before passing the role.");
                Offer("train","Train a storyteller",$"Ask {Who(teller)} to carry the oral record. Recover the tradition.",4,12,()=>{
                    Set("narrator",teller!.Id);Set("listener",0);Set("lastTelling",Day);Set("forgotten",0);},teller==null || teacher!=null?"The position must be vacant.":null);
                Offer("listen","Choose a listener",$"Invite {Who(learner)} to learn the national account.",1,10,()=>Set("listener",learner!.Id),
                    teacher==null || learner==null || pupil!=null?"Needs a narrator and a different listener.":null);
                var history=s.Log.LastOrDefault(x=>x.Subject!="Retell the national record");
                Offer("recital","Retell the national record",$"Retell {history?.Subject??"the founding"} to {Who(pupil)}. Restore one verse and raise morale.",1,8,()=>{
                    Set("verses",Math.Min(6,V("verses")+1));Set("lastTelling",Day);Set("forgotten",0);Feel(pupil!,3);Add("recitals");},
                    teacher==null || pupil==null?"Choose both speakers.":null);
                Offer("relay","Hand on the story","The listener becomes narrator. Spend three verses to boost the leader’s diplomacy by one point.",0,V("verses")>=3?14:0,()=>{
                    Set("narrator",pupil!.Id);Set("listener",0);Add("verses",-3);Set("memory",Math.Min(V("memory"),V("verses")));Add("relays");
                    if(n.Ministry.Current is {} term){int i=(int)LeadershipSkill.Diplomacy;term.Skills[i]=Math.Min(100,term.Skills[i]+1);}},
                    V("verses")<3 || pupil==null || teacher==null?"Needs three preserved verses, a narrator and a listener.":null);
                if(V("forgotten")>0)b.Warn("The oral record is fading. Appoint a narrator or hold a recital.");
                b.Badge("Unbroken account",V("relays")>=3);
                break;
            }
            case 120:
            {
                var envoy=Member("envoy");var recipient=Member("recipient");
                if(review)
                {
                    if(V("due")==0 || Day<V("due"))break;
                    if(recipient!=null && recipient.Wealth>=2 && recipient.Happiness>=45)
                    {
                        recipient.Wealth-=2;
                        n.Store(Resource.Gold,2,Storage(n.Id,Resource.Gold));Add("returns");
                        if(envoy!=null)Feel(envoy,3);
                        Minute(n,"Reciprocal gift",$"{Who(recipient)} returned two gold to the public treasury.",3);
                    }
                    else {Add("breaches");Minute(n,"Unreturned gift","The household could not reciprocate.",-2);}
                    Set("due",0);break;
                }
                var pool=Trials(n);
                var bearer=pool.MaxBy(c=>c.Happiness);
                var target=pool.Where(c=>c!=envoy && c.Id!=V("recipient") &&
                    (envoy==null || HouseholdAccount(c)!=HouseholdAccount(envoy))).MinBy(c=>c.Wealth);
                b.Describe("Reciprocal gifts",$"Bearer {Who(envoy)} · recipient {Who(recipient)} · return due {V("due")} · gifts returned {V("returns")}\nThe treasury gives four gold. A household with at least two gold and 45 happiness returns two at maturity. Every transfer debits the giver.");
                Offer("envoy","Appoint a gift bearer",$"Appoint {Who(bearer)} to witness household transfers.",3,15,()=>Set("envoy",bearer!.Id),
                    bearer==null || envoy!=null?"Requires a vacant appointment.":null);
                Offer("give","Give a household gift",$"Transfer four gold to {Who(target)} and raise happiness by six. Request a return in {6-stage} days.",4,8,()=>{
                    target!.Wealth+=4;Feel(target,6);Set("recipient",target.Id);Set("due",Day+6-stage);Add("gifts");},
                    envoy==null || target==null || V("due")!=0?"Needs a bearer and a different household without an outstanding gift.":null);
                Offer("forgive","Waive the return","End the obligation early. Lose the return but gain three trust.",0,recipient?.Happiness<45?13:0,()=>{
                    Set("due",0);s.Trust=Math.Min(100,s.Trust+3);Add("waived");},V("due")==0?"No return is due.":null);
                Offer("clear","Forgive a failed exchange","Resolve one failed exchange at a cost of two authority.",0,16,()=>{
                    Timed("breaches");s.Legitimacy=Math.Max(0,s.Legitimacy-2);},V("breaches")==0?"No unsettled gift.":null);
                if(V("breaches")>0)b.Warn("The household could not reciprocate. Forgive the failed exchange.");
                b.Badge("Reciprocity",V("returns")>=3 && V("waived")>=1);
                break;
            }
        }
        if(review)KinReview(n,stage);
        else KinOptions(n,b,stage);
    }
}
