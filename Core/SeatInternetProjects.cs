using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void DistrictChallenges()
        {
            var challenger=Town();var home=sim.VotingTowns(n).FirstOrDefault(t=>t.Capital);
            if(b==null)
            {
                if(!Booked)return;
                if(challenger==null||home==null||challenger.Residents<=0){LostChannel("An outpost withdrew from the league.");return;}
                if(Meals&&R("event")>0)Add("days");
                if(!Due)return;
                if(R("days")<3){LostChannel("The festival needed three preparation days.");return;}
                int Score(Settlement t)=>Math.Min(10,t.Residents)+(int)(t.Loyalty/10)+sim.RandomInt(t.Id*419+Day*31+R("event"),12);
                int local=Score(challenger),capital=Score(home);var winner=local>=capital?challenger:home;
                Set("winner",winner.Id);Set("events",R("events")|1<<(R("event")-1));MandateLoyalty(winner,4);
                CompleteChannel("challenges",$"{winner.Name} won. Outpost {local} · capital {capital}.");return;
            }
            CommunityBoard("Friendly district challenges",$"Outpost {challenger?.Name??"none"} · event {R("event")} · rehearsal days {R("days")}/3 · winning district #{R("winner")}\nInvite another inhabited town to a harmless creative challenge against the capital. Score combines residents, local loyalty and a seeded jury. Ties go to the visitor.",
                "Three friendly challenges",R("events")==7,"league","Start a challenge league");
            foreach(var district in Outposts())
                Choice("invite"+district.Id,"Invite "+district.Name,"Prepare a friendly challenge against the capital.",0,10,
                    ()=>{Set("town",district.Id);Set("event",0);Set("days",0);Set("due",Day+6+era);},!AvailableChannel||home==null?"Requires a capital and an open league.":null);
            foreach(int kind in new[]{1,2,3})
                Choice("event"+kind,kind==1?"Paper flags":kind==2?"Riddle exchange":"Community sketchbook","Supply one timber for shared materials.",0,
                    (R("events")&1<<(kind-1))==0?13:10,()=>{Pay(Resource.Wood,1);Set("event",kind);},
                    !Booked||R("event")!=0||!Has(Resource.Wood,1)?"Choose one event with shared supplies.":null);
        }
        void ProgrammingChoices()
        {
            if(b==null)
            {
                if(Due)
                {
                    if(R("topics")!=7||R("audience")<9){Move("reach",-6,100);LostChannel("The programme did not sustain a diverse audience.");}
                    else{Move("reach",R("audience"),100);CompleteChannel("cycles","Three different interests shared the programme.");}
                }
                return;
            }
            CommunityBoard("Recommendation priorities",$"Programme {R("topics")}/7 · audience {R("audience")}/9 · long-term reach {R("reach")}/100\nGive workers, traders and scholars a place in each cycle. A first feature earns three points plus up to three for actual supporters. Repeats earn one. One feature per day.",
                "Broad discovery",R("cycles")>=3&&R("reach")>=30,"engine","Establish a community catalogue");
            Choice("season","Begin a four-day programme","Fill three daily slots and account for every interest.",0,11,
                ()=>{Set("topics",0);Set("audience",0);Set("due",Day+4);},!AvailableChannel?"Finish the previous programme.":null);
            foreach(int i in new[]{0,1,2})
            {
                int flag=1<<i;bool novel=(R("topics")&flag)==0;
                int points=novel?3+Math.Min(3,s.Census.Members[i]):1;
                Choice("feature"+i,"Feature "+(PoliticalInterest)i,$"Earn {points} audience points this cycle.",0,novel?13+points:5,
                    ()=>{Set("topics",R("topics")|flag);Add("audience",points);},!Booked?"Start a programme first.":null);
            }
        }
        void OpenProjects()
        {
            var writer=Worker("writer");var reviewer=Worker("reviewer");
            if(b==null)
            {
                if(!Booked)return;
                if(writer!=null&&Meals)Add("progress",1+era);
                if(Due)LostChannel("The shared project expired before publication.");
                return;
            }
            var team=Willing().Take(2).ToArray();
            CommunityBoard("Shared project register",$"Contributor {writer?.PersonalName??"none"} · reviewer {reviewer?.PersonalName??"none"} · work {R("progress")}/{3*(1+era)} · checked {R("checked")}\nTwo different residents prepare and verify plans that anyone may use. Publish after three work days and a separate review. Each completed design improves the corresponding national service.",
                "Public works library",R("library")==7,"commons","Found the public repository");
            foreach(int kind in new[]{1,2,3})
                Choice("project"+kind,kind==1?"Open housing plans":kind==2?"Open care handbook":"Open study guide",
                    "Provide two timber to prepare public copies.",0,12,()=>{
                        Pay(Resource.Wood,2);Set("writer",team[0].Id);Set("reviewer",team[1].Id);Set("kind",kind);
                        Set("progress",0);Set("checked",0);Set("due",Day+8+era);
                    },!AvailableChannel||team.Length<2||!Has(Resource.Wood,2)||(R("library")&1<<(kind-1))!=0?"Requires two contributors, materials and an unpublished project.":null);
            Choice("check","Conduct peer review","The independent reviewer checks the public plans.",0,14,()=>Set("checked",1),
                !Booked||writer==null||reviewer==null||writer==reviewer||R("checked")>0||R("progress")<3*(1+era)?"Complete three days of work with both contributors.":null);
            Choice("release","Release the reviewed design","Both contributors receive credit. Activate a 5% national service improvement.",0,16,()=>{
                Thank(writer);Thank(reviewer);Set("library",R("library")|1<<(R("kind")-1));CompleteChannel("releases","Published a verified public design.");
            },!Booked||R("checked")==0||writer==null||reviewer==null?"Requires both contributors and a completed review.":null);
        }
        void RemoteClasses()
        {
            var tutor=Worker("tutor");var student=Worker("student");
            if(b==null)
            {
                if(!Booked)return;
                if(student!=null&&tutor!=null&&Meals)Add("lessons",1+era);
                if(Due)LostChannel("A learner did not complete the assessed course.");
                return;
            }
            var teacher=Willing().OrderByDescending(c=>c.Age).FirstOrDefault();
            CommunityBoard("Remote learning records",$"Tutor {tutor?.PersonalName??"none"} · student {student?.PersonalName??"none"} · lessons {R("lessons")}/{3*(1+era)} · work submitted {R("submitted")}\nPair a resident with a senior tutor. Supply written work after three teaching days. Independent assessment requires the learner to remain above fifty happiness. Graduates receive two experience.",
                "A class of graduates",R("graduates")>=3,"campus","Open the distance learning network");
            foreach(var pupil in Willing().Where(c=>c!=teacher&&c.Id!=R("last")).OrderByDescending(c=>teacher==null?0:c.Position.DistanceTo(teacher.Position)).Take(10))
                Choice("pupil"+pupil.Id,"Teach "+pupil.PersonalName,"Pair with "+teacher?.PersonalName+" for a distance course.",1,12,()=>{
                    Set("student",pupil.Id);Set("tutor",teacher!.Id);Set("lessons",0);Set("submitted",0);Set("due",Day+8+era);
                },!AvailableChannel||teacher==null?"Requires an available tutor and a different learner.":null);
            Choice("submit","Submit the learner’s work","Commit one timber for the work sheet and improve motivation by three.",0,14,
                ()=>{Pay(Resource.Wood,1);Set("submitted",1);Thank(student);},
                !Booked||student==null||R("submitted")>0||R("lessons")<3*(1+era)||!Has(Resource.Wood,1)?"Requires three teaching days and one timber.":null);
            Choice("certify","Assess and certify","Recognise the learner and their tutor.",0,16,()=>{
                sim.AddExperience(student!,2);Thank(tutor);Set("last",student!.Id);CompleteChannel("graduates",student.PersonalName+" earned a course certificate.");
            },!Booked||student==null||student.Happiness<=50||tutor==null||R("submitted")==0?"Needs a motivated learner, tutor and submitted work.":null);
        }
        void ServerProjects()
        {
            var moderator=Worker("moderator");
            if(b==null)
            {
                if(!Booked)return;
                if(moderator!=null&&Meals&&R("pledges")>=2)Add("work");
                if(Due)LostChannel("The community project lost its mandate.");
                return;
            }
            var electors=Willing().Take(24).ToArray();
            CommunityBoard("Community channels",$"Channel {R("channel")} · moderator {moderator?.PersonalName??"none"} · pledges {R("pledges")}/2 · project days {R("work")}/2\nChoose a channel and hold a resident ballot between two volunteers. Voters prefer shared interests and public standing. Two other members must pledge support. Complete two days of community work.",
                "Three active channels",R("channels")==7,"server","Open a community server");
            foreach(int i in new[]{1,2,3})
                Choice("channel"+i,i==1?"Neighbourhood workshop":i==2?"Local exchange":"Study group","Open a channel for its own project and ballot.",0,
                    (R("channels")&1<<(i-1))==0?13:10,()=>{
                        Set("channel",i);Set("moderator",0);Set("pledges",0);Set("first",0);Set("work",0);Set("due",Day+9+era);
                    },!AvailableChannel?"Complete the previous channel project.":null);
            Choice("elect","Elect a channel moderator","Select two candidates and count every willing resident’s vote, up to twenty-four.",0,14,()=>{
                var a=electors[0];var z=electors[1];
                float Appeal(Citizen v,Citizen c)=>c.Happiness+(sim.Interest(v)==sim.Interest(c)?10:0)+sim.RandomInt(v.Id*83+c.Id*37+Day,12);
                int yes=electors.Count(v=>Appeal(v,a)>=Appeal(v,z));var winner=yes*2>=electors.Length?a:z;
                Set("moderator",winner.Id);Set("votes",Math.Max(yes,electors.Length-yes));
                Report("Channel ballot",$"{winner.PersonalName} won {R("votes")} of {electors.Length} votes.");
            },!Booked||electors.Length<3||moderator!=null?"Requires three residents and a vacant channel office.":null);
            foreach(var volunteer in electors.Where(c=>c!=moderator&&c.Id!=R("first")).Take(6))
                Choice("pledge"+volunteer.Id,"Accept "+volunteer.PersonalName,"Register a voluntary project pledge.",0,13,()=>{
                    if(R("pledges")==0)Set("first",volunteer.Id);Add("pledges");
                },!Booked||moderator==null||R("pledges")>=2?"Requires an elected moderator and an open place.":null);
            Choice("finish","Present the community project","Reward the corresponding interest with three support.",0,16,()=>{
                MandateRelation(s,R("channel")-1,3);Thank(moderator);Set("channels",R("channels")|1<<(R("channel")-1));
                CompleteChannel("projects",moderator!.PersonalName+" presented the project.");
            },!Booked||moderator==null||R("work")<2?"Requires two completed days and an elected moderator.":null);
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void InternetEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("stress")>=6)change(E.Influence,-.08f);
        switch(s.Number)
        {
            case 696:change(E.Happiness,Math.Min(4,R("hits")));break;
            case 697:if(R("priority")>0)change(R("priority")==1?E.Harvest:E.Trade,.07f);break;
            case 698:change(E.Influence,.0012f*R("loyalty"));break;
            case 699:change(E.Influence,.03f*Math.Min(4,R("hits")));break;
            case 700:change(E.Happiness,Math.Min(4,R("conventions")));break;
            case 701:if(R("community")>0)change(E.Trade,(R("rating")-50)*.002f);break;
            case 702:change(E.Influence,.02f*R("stars"));break;
            case 703:change(E.Research,.02f*Math.Min(5,R("pages")));break;
            case 704:change(E.Influence,.002f*Math.Min(50,R("reach")));break;
            case 705:change(E.Hauling,.03f*Math.Min(3,R("links")));break;
            case 706:change(E.Happiness,Math.Min(3,R("matches")));break;
            case 707:change(E.Research,.025f*Math.Min(4,R("exhibitions")));break;
            case 708:change(E.Influence,.03f*Math.Min(3,R("rulings")));break;
            case 709:change(E.Recovery,.03f*Math.Min(3,R("renewals")));break;
            case 710:change(E.Influence,.03f*Math.Min(4,R("campaigns")));break;
            case 711:change(E.Happiness,Math.Min(4,R("challenges")));break;
            case 712:change(E.Influence,R("reach")*.001f);break;
            case 713:if((R("library")&1)!=0)change(E.Housebuilding,.05f);if((R("library")&2)!=0)change(E.Recovery,.05f);
                if((R("library")&4)!=0)change(E.Research,.05f);break;
            case 714:change(E.Training,.03f*Math.Min(4,R("graduates")));break;
            case 715:change(E.CivicBuilding,.03f*Math.Min(3,R("projects")));break;
        }
    }
}
