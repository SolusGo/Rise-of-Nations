using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void InternetBoard(Nation n,SeatBoard b)=>new Stewardship(this,n,b).Internet();
    private void InternetDay(Nation n)=>new Stewardship(this,n,null).Internet();

    private sealed partial class Stewardship
    {
        // Communities use campaign residents and local records only. Their reach
        // follows the current period, including analogue services in early Ages.
        void CommunityBoard(string title,string details,string reward,bool achieved,string id,string open,Action? start=null)
        {
            string medium=!sim.HasAges?"Community network":era switch{0=>"Village gatherings",1=>"Courier circles",2=>"Print clubs",3=>"Broadcast links",_=>"Digital networks"};
            b!.Describe(title,$"{medium} · pressure {R("stress")}/12 · due {(Booked?R("due").ToString():"none")}\n"+details);
            b.Badge(reward,achieved);
            if(Crisis)b.Warn("The community has lost confidence. Review its concerns before a fresh project. Influence falls 8% at six pressure.");
            Choice(id,open,"Establish the community and open its public register.",3,15,()=>{Set("community",1);start?.Invoke();},R("community")!=0?"The register is open.":null);
            ResetOffice("review","Review community concerns","End the outstanding project. Spent supplies remain committed.");
        }
        bool AvailableChannel=>R("community")>0&&!Booked&&!Crisis;
        void CompleteChannel(string key,string detail)
        {
            Outcome(true,"Community news",detail,"",key);
            Set("replyDue",Day+2);
        }
        void LostChannel(string why)=>Outcome(false,"Community review","",why,"closed");
        public void Internet()
        {
            switch(s.Number)
            {
                case 696:TopicalJokes();break;case 697:ForumMotions();break;case 698:EditorialCalendar();break;case 699:ShortFilms();break;
                case 700:FanConvention();break;case 701:SellerNetwork();break;case 702:PublicReviews();break;case 703:WikiEditors();break;
                case 704:LiveEvent();break;case 705:RemoteGroups();break;case 706:SharedCafe();break;case 707:ArtCommissions();break;
                case 708:ModeratorPanel();break;case 709:MemberBenefits();break;case 710:Ambassadors();break;case 711:DistrictChallenges();break;
                case 712:ProgrammingChoices();break;case 713:OpenProjects();break;case 714:RemoteClasses();break;case 715:ServerProjects();break;
            }
            if(b!=null)CommunityResponse();
            else if(R("replyDue")>0 && (Day>R("replyDue") || Booked && s.Number!=709))Set("replyDue",0);
        }
        void TopicalJokes()
        {
            if(b==null)
            {
                if(Due)LostChannel("The topical joke went stale.");
                return;
            }
            string[] captions=["Choose a story","The new chair has already called a meeting.","The roofers insist the sky is an optional extra.","Our biggest discovery was where we left the notes.","No more medals until we commission a longer ribbon."];
            CommunityBoard("The topical joke book",$"Day {R("day")} · {captions[R("topic")]} · hits {R("hits")}\nChoose a national event and publish an original caption while it is still fresh. Consecutive jokes about the same subject need a fresh angle.",
                "A national running joke",R("hits")>=4,"jokes","Bind a public joke book");
            var log=sim.State.History;int shown=0;
            for(int i=log.Count-1;i>=Math.Max(0,log.Count-256)&&shown<7;i--)
            {
                var entry=log[i];int record=i+1;
                int topic=entry.Kind switch{HistoricalEventKind.Office=>1,HistoricalEventKind.StructureCompleted=>2,HistoricalEventKind.Technology=>3,HistoricalEventKind.Promotion or HistoricalEventKind.Honour=>4,_=>0};
                if(topic==0||entry.Nation!=n.Id||entry.Day<Day-14||record<=R("published"))continue;
                shown++;
                Choice("story"+record,"Caption "+entry.Name,captions[topic],0,topic==R("last")?9:13,()=>{
                    Set("topic",topic);Set("record",record);Set("day",entry.Day);Set("angle",0);Set("due",Day+3+era);
                },!AvailableChannel?"Complete the pending story.":null);
            }
            Choice("angle","Invite a second writer","Add a new angle for a repeat subject.",1,R("topic")==R("last")?16:0,
                ()=>Set("angle",1),!Booked||R("angle")>0||!Willing().Any()?"Requires an open story and another writer.":null);
            Choice("post","Publish the caption","Share the joke with four willing residents. A repeated subject without a second writer falls flat.",0,14,()=>{
                Set("published",R("record"));
                if(R("topic")==R("last")&&R("angle")==0){LostChannel("Readers already knew the punchline.");return;}
                foreach(var person in Willing().Take(4))Thank(person);
                Set("last",R("topic"));CompleteChannel("hits",captions[R("topic")]);
            },!Booked?"Choose a story first.":null);
        }

        void ForumMotions()
        {
            var left=Worker("left");var right=Worker("right");
            if(b==null)
            {
                if(!Booked)return;
                if(left==null||right==null||Due){LostChannel("Discussion closed without a vote.");return;}
                if(Meals)Add("sittings");
                return;
            }
            var pair=Willing().Take(2).ToArray();
            CommunityBoard("Competing discussion circles",$"Food proposal · {left?.PersonalName??"vacant"} · commerce proposal · {right?.PersonalName??"vacant"} · sittings {R("sittings")}/2\nInvite two residents, moderate the debate and put a proposal to a real community vote. Secure a strict majority or return to consultation.",
                "Open floor",R("motions")>=3,"forum","Launch the forum");
            Choice("debate","Open two competing proposals","Invite willing advocates for community meals and market services.",0,11,()=>{
                Set("left",pair[0].Id);Set("right",pair[1].Id);Set("sittings",0);Set("moderated",0);Set("due",Day+6+era);
            },!AvailableChannel||pair.Length<2?"Needs a free forum and two advocates.":null);
            Choice("moderate","Guarantee equal speaking time","Add fourteen support to each voter’s assessment.",1,14,()=>Set("moderated",1),
                !Booked||R("moderated")>0?"One moderated debate per vote.":null);
            if(!Booked)return;
            var voters=Willing().Take(24).ToArray();
            foreach(int side in new[]{0,1})
            {
                int votes=voters.Count(v=>v.Happiness+(sim.Interest(v)==(PoliticalInterest)side?10:0)+R("moderated")*14>=59);
                Choice("vote"+side,side==0?"Vote on community meals":"Vote on market services",$"{votes}/{voters.Length} in favour. The winning cause gains four standing and the other loses two.",0,
                    votes*2>voters.Length?13:0,()=>{
                        if(votes*2<=voters.Length){LostChannel("The forum rejected the proposal.");return;}
                        MandateRelation(s,side,4);MandateRelation(s,1-side,-2);Set("priority",side+1);
                        CompleteChannel("motions",side==0?"A meals proposal passed.":"Market services won the vote.");
                    },R("sittings")<2||left==null||right==null?"Requires two sittings with both advocates.":null);
            }
        }

        void EditorialCalendar()
        {
            int period=R("period");var creator=Worker("creator");
            if(b==null)
            {
                if(!Booked)
                {
                    if(R("fatigue")>0)Add("fatigue",-1);
                    if(R("loyalty")>0&&Day-R("last")>6)Add("loyalty",-1);
                    return;
                }
                if(creator!=null&&Meals&&R("fatigue")<6)Add("pages",1+era);
                if(Due){Move("loyalty",-10,100);LostChannel("An edition missed the calendar. Rest before resuming.");}
                return;
            }
            var volunteer=Willing().FirstOrDefault();
            CommunityBoard("Editorial calendar",$"Creator {creator?.PersonalName??"none"} · copy {R("pages")}/{2*(1+era)} · fatigue {R("fatigue")}/6 · loyalty {R("loyalty")}/100\nShort deadlines reward loyalty but tire creators. Take days off to clear fatigue. Missing a deadline costs ten loyalty.",
                "A loyal readership",R("editions")>=4&&R("loyalty")>=45,"schedule","Publish an editorial calendar",()=>Set("loyalty",20));
            foreach(int days in new[]{3,5})
                Choice("cadence"+days,days==3?"Fast edition":"Feature edition",days==3?"Three days, ten loyalty and four fatigue.":"Five days, six loyalty and one fatigue.",0,
                    days==3&&R("fatigue")<=1?13:10,()=>{
                        Set("creator",volunteer!.Id);Set("period",days);Set("pages",0);Set("due",Day+days);
                    },!AvailableChannel||volunteer==null||R("fatigue")>=6?"Requires a rested writer.":null);
            Choice("publish","Release the edition","Publish on the day before the deadline.",0,16,()=>{
                Move("loyalty",period==3?10:6,100);Move("fatigue",period==3?4:1,6);Set("last",Day);Thank(creator);
                CompleteChannel("editions","An edition reached its subscribers on time.");
            },!Booked||creator==null||R("pages")<2*(1+era)||Day!=R("due")-1?"Requires two days of copy and the publication date.":null);
        }

        void ShortFilms()
        {
            if(b==null)
            {
                if(Due)LostChannel("The festival deadline arrived before the premiere.");
                return;
            }
            string[] titles=["No production","The Clockwork Orchard","A Kite Above the Mill","The Very Small Parade"];
            CommunityBoard("Short film collective",$"{titles[R("film")]} · takes {R("takes")}/3 · latest audience {R("viewers")} · popular films {R("hits")}\nEach take uses one timber for the set and adds ten audience points. The premiere adds zero to 59 unpredictable points, plus two per media stage. Fifty earns a festival hit.",
                "Festival favourites",R("hits")>=3,"reel","Charter the film collective");
            foreach(int story in new[]{1,2,3})
                Choice("film"+story,titles[story],"Begin a new original production with a willing director.",1,10,()=>{
                    Set("film",story);Set("director",Willing().First().Id);Set("takes",0);Set("due",Day+6+era);
                },!AvailableChannel||!Willing().Any()||story==R("last")?"Choose an original project and a director.":null);
            Choice("take","Film a scene","Commit one timber to the set.",0,14,()=>{Pay(Resource.Wood,1);Add("takes");},
                !Booked||Worker("director")==null||R("takes")>=3||!Has(Resource.Wood,1)?"Requires a director, unfinished set and timber.":null);
            Choice("premiere","Premiere the short","Release at least one scene. More takes improve likely reach.",0,12,()=>{
                int score=10*R("takes")+era*2+sim.RandomInt(n.Id+Day*97+R("film")*41,60);
                Set("last",R("film"));Set("viewers",score);if(score>=50){Add("hits");Thank(Worker("director"),5);}
                CompleteChannel("releases",titles[R("film")]+" drew "+score+" audience points.");
            },!Booked||R("takes")==0||Worker("director")==null?"Film a scene with a director.":null);
        }

        void FanConvention()
        {
            var host=Site("hall");
            if(b==null)
            {
                if(!Booked)return;
                if(host!=null&&Worker("author")!=null&&Meals)Add("fans",1+era);
                if(Due)LostChannel("The unfinished convention lost its audience.");
                return;
            }
            string[] works=["No work","The Copper Orchard","Makers of the Tides","A Table for Tomorrow"];
            var author=Willing().FirstOrDefault();
            CommunityBoard("National fan conventions",$"{works[R("work")]} · creator {Worker("author")?.PersonalName??"none"} · host #{R("hall")} · fans {R("fans")}/{2*(1+era)}\nSponsor an original work. Open a convention at a civic hall and let its fan community grow for two days before presenting a collaborative display.",
                "Three fan communities",R("works")==7,"fandom","Open the fan club");
            foreach(int work in new[]{1,2,3})
                Choice("work"+work,works[work],"Supply two timber to a local creator for a new illustrated story.",0,(R("works")&1<<(work-1))==0?12:9,()=>{
                    Pay(Resource.Wood,2);Set("author",author!.Id);Set("work",work);Set("hall",0);Set("fans",0);Set("due",Day+7+era);
                },!AvailableChannel||author==null||!Has(Resource.Wood,2)?"Requires a free convention, creator and materials.":null);
            foreach(var place in Sites().Where(x=>x.Kind is B.TownHall or B.MeetingHouse).Take(6))
                Choice("host"+place.Id,"Host at "+place.Kind+" #"+place.Id,"Open the doors and invite local fans.",1,14,
                    ()=>Set("hall",place.Id),!Booked||host!=null?"Requires an unhosted work.":null);
            Choice("gather","Present the fan display","Celebrate the work and improve the creator’s happiness.",0,16,()=>{
                Set("works",R("works")|1<<(R("work")-1));Thank(Worker("author"),6);
                CompleteChannel("conventions","Fans celebrated "+works[R("work")]+".");
            },!Booked||host==null||Worker("author")==null||R("fans")<2*(1+era)?"Requires an author and an established audience.":null);
        }
    }
}
