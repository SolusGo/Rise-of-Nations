using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class ArtsCouncil
    {
        void Films()
        {
            var cast=Person("actor");var crew=Person("crew");
            if(b==null)
            {
                if(!Open)return;
                if(cast!=null&&crew!=null&&R("set")>0&&n.MealCoverage>=.95f)
                {
                    if(R("set")==2||sim.CropWeather(n.Capital)>=.9f)Add("scenes");
                    else Add("weather");
                }
                if(Expired)Close(false,"Over budget","films","","The shooting window closed before release.");
                return;
            }
            var actor=People().MaxBy(c=>Talent(c,1));
            var camera=People().Where(c=>c!=actor).MaxBy(c=>Talent(c,2));
            int duration=8+era;
            Show("Production slate",$"{Title(R("piece"))} · lead {cast?.PersonalName??"vacant"} · crew {crew?.PersonalName??"vacant"} · scenes {R("scenes")}/4 · weather delays {R("weather")}\nCommission a script, construct a set and release four complete scenes. Outdoor sets are cheaper. Indoor sets ignore bad weather. Both workers and adequate meals are required.",
                "Independent studio",R("films")>=3,"The project missed its premiere. Reconcile the production budget.");
            Decision("script","Commission an original script",$"Schedule {actor?.PersonalName} and {camera?.PersonalName} for {duration} days.",3,
                actor!=null&&camera!=null?10:0,()=>{
                    NewTitle();Set("actor",actor!.Id);Set("crew",camera!.Id);Set("scenes",0);Set("set",0);Set("weather",0);Set("due",Day+duration);
                },Open||camera==null?"Need two willing participants and an open schedule.":null);
            foreach(int kind in new[]{1,2})
            {
                int amount=kind==1?3:7;
                Decision("set"+kind,kind==1?"Shoot outdoors":"Build a soundstage",$"Consume {amount} timber to start shooting. Release before the deadline.",0,
                    (sim.State.World.Seasons?2:1)==kind?12:8,()=>{Pay(Resource.Wood,amount);Set("set",kind);},
                    !Open||R("set")!=0||!Has(Resource.Wood,amount)?"Requires an original script, timber and an empty stage.":null);
            }
            Decision("release","Release "+Title(R("piece")),"Reward both contributors. Strong casting and clean footage increase market proceeds.",1,15,()=>{
                int quality=Talent(cast!,1)+Talent(crew!,2)+R("scenes")-R("weather");
                sim.EarnMarketIncome(n,Math.Max(1,quality/4));Cheer(cast);Cheer(crew);
                Close(true,"Film premiere","films",$"{Title(R("piece"))} · {R("scenes")} scenes · quality {quality}.","");
            },!Open||cast==null||crew==null||R("scenes")<4?"Needs both contributors and four scenes.":null);
            Decision("reconcile","Reconcile the budget","Close the project without refunds and clear six pressure.",2,Crisis?16:0,
                ()=>{Set("due",0);Risk(-6);},!Crisis&&!Open?"No production or debt.":null);
        }

        void Conservatory()
        {
            var tutor=Person("tutor");var student=Person("student");
            if(b==null)
            {
                if(!Open)return;
                if(tutor!=null&&student!=null&&n.MealCoverage>=.95f)Add("practice");
                if(Expired)Close(false,"Recital cancelled","recitals","","Lessons lapsed before a public recital.");
                return;
            }
            var teacher=People().MaxBy(c=>Talent(c,2));
            var pupil=People().Where(c=>c!=teacher).OrderBy(c=>c.Age).FirstOrDefault();
            string[] traditions=["No programme","Choral tradition","Chamber tradition","Festival percussion"];
            Show("National conservatory",$"Teacher {tutor?.PersonalName??"vacant"} · pupil {student?.PersonalName??"vacant"} · practice {R("practice")}/3 · {traditions[R("tradition")]}\nChoose a tradition, educate a performer and premiere an original composition. Repeated recitals develop a school. No existing repertoire is used.",
                "Three traditions",R("schools")==7,"The term expired. Offer remedial tuition.");
            foreach(int kind in new[]{1,2,3})
                Decision("school"+kind,traditions[kind],"Set the next teaching programme. The performer’s aptitude determines the reception.",0,
                    R("tradition")==0?10:0,()=>Set("tradition",kind),Open||R("tradition")==kind?"Active or current programme.":null);
            Decision("lesson","Begin tuition",$"{teacher?.PersonalName} teaches {pupil?.PersonalName} over {6+era} days. Aim for three practice days.",3,12,
                ()=>{NewTitle();Set("tutor",teacher!.Id);Set("student",pupil!.Id);Set("practice",0);Set("due",Day+6+era);},
                Open||R("tradition")==0||pupil==null?"Requires a programme and two willing residents.":null);
            Decision("recital","Premiere "+Title(R("piece")),"Improve the student’s confidence and establish a national tradition.",1,15,()=>{
                int rating=Talent(student!,R("tradition"))+R("practice")+Math.Min(4,R("school"+R("tradition")));
                Set("schools",R("schools")|1<<(R("tradition")-1));Add("school"+R("tradition"));Cheer(student,rating/2);
                Close(true,"Original recital","recitals",$"{Title(R("piece"))} · {traditions[R("tradition")]} · reception {rating}.","");
            },!Open||student==null||tutor==null||R("practice")<3?"Require both performers and three practice days.":null);
            Decision("remedial","Remedial tuition","Clear six pressure and recover two practice days when the pair is available.",2,Crisis?16:0,
                ()=>{Risk(-6);if(Open&&tutor!=null&&student!=null)Add("practice",2);},!Crisis?"No lapsed tuition.":null);
        }

        void Theatre()
        {
            var writer=Person("writer");var player=Person("player");
            if(b==null)
            {
                if(!Open)return;
                if(writer!=null&&player!=null)Add("rehearsal");
                if(Expired)Close(false,"Dark stage","plays","","The production missed opening night.");
                return;
            }
            var author=People().MaxBy(c=>Talent(c,3));
            var performer=People().Where(c=>c!=author).MaxBy(c=>Talent(c,0));
            int audience=People().Count(c=>c!=player&&c!=writer);
            int demand=1+(int)sim.CurrentSeason%2;
            int score=(player==null?0:Talent(player,0))+Math.Min(5,R("rehearsal"))+audience+(R("genre")==demand?4:0);
            Show("Repertory company",$"{Title(R("piece"))} · writer {writer?.PersonalName??"vacant"} · actor {player?.PersonalName??"vacant"} · rehearsals {R("rehearsal")} · audience {audience} · reception {R("review")}\nThis season favours {(demand==1?"comedy":"drama")}. Local audiences require a score of 12. Adapt the script or sell tickets after two rehearsals.",
                "Sold out",R("plays")>=4&&R("review")>=16,"The company lost audience support. Offer a free reading.");
            Decision("commission","Commission a play",$"Appoint {author?.PersonalName} and {performer?.PersonalName} to a new comedy. Opening window {6+era} days.",4,10,
                ()=>{NewTitle();Set("writer",author!.Id);Set("player",performer!.Id);Set("genre",1);Set("rehearsal",0);Set("due",Day+6+era);},
                Open||performer==null?"Needs a playwright and performer.":null);
            Decision("rewrite","Change genre","Alternate comedy and drama at the expense of one rehearsal.",1,R("genre")!=demand?12:0,
                ()=>{Set("genre",3-R("genre"));Set("rehearsal",Math.Max(0,R("rehearsal")-1));},!Open||writer==null?"No commissioned text.":null);
            Decision("stage","Stage the production",$"Audience score {score}. A favourable reception earns outside income.",1,score>=12?14:0,()=>{
                Set("review",score);if(score>=12){Cheer(player);Cheer(writer);sim.EarnMarketIncome(n,Math.Min(6,audience));}
                Close(score>=12,"Theatre review","plays",Title(R("piece"))+" was well received.","The production failed to find an audience.");
            },!Open||writer==null||player==null||R("rehearsal")<2||audience==0?"Needs a writer, actor, two rehearsals and a live audience.":null);
            Decision("reading","Hold an open reading","Recover six pressure by giving a public reading without ticket sales.",2,Crisis?16:0,()=>Risk(-6),!Crisis?"No adverse review.":null);
        }

        void Opera()
        {
            string[] parts=["Conductor","Soloist","Chorus","Stage manager"];
            var cast=Enumerable.Range(0,4).Select(i=>Person("role"+i)).ToArray();
            if(b==null)
            {
                if(!Open)return;
                if(cast.All(c=>c!=null)&&R("stage")>0&&n.MealCoverage>=.95f)Add("ensemble");
                if(Expired)Close(false,"Opera postponed","operas","","An incomplete cast or missing stage delayed production.");
                return;
            }
            var candidates=People().ToList();
            var selected=new List<Citizen>();
            for(int i=0;i<4&&candidates.Count>0;i++)
            {
                var best=candidates.MaxBy(c=>Talent(c,i))!;selected.Add(best);candidates.Remove(best);
            }
            int blend=cast.Select((c,i)=>c==null?0:Talent(c,i)).Sum()+R("ensemble");
            Show("Opera production office",$"{Title(R("piece"))} · ensemble days {R("ensemble")}/4 · quality {blend}\n"+
                string.Join(" · ",parts.Select((p,i)=>p+" "+(cast[i]?.PersonalName??"vacant")))+
                "\nStaff four distinct roles. Build a stage, rehearse together, then perform before closing night. Grand staging requires real textiles.",
                "National opera",R("operas")>=3&&R("grand")>0,"An unfinished production forfeited its season. Reorganise the company.");
            Decision("score","Prepare an original opera",$"Engage four specialists for {8+era} days. Their individual aptitude determines production quality.",3,10,
                ()=>{NewTitle();for(int i=0;i<4;i++)Set("role"+i,selected[i].Id);Set("stage",0);Set("ensemble",0);Set("due",Day+8+era);},
                Open||selected.Count<4?"Need four willing residents.":null);
            int timber=5-R("scenery");
            foreach(int scale in new[]{1,2})
                Decision("stage"+scale,scale==1?"Chamber staging":"Grand staging",scale==1?$"Consume {timber} local timber.":$"Consume {timber} local timber and two textiles. Double commercial proceeds.",0,
                    scale==2?13:11,()=>{Pay(Resource.Wood,timber);Set("scenery",0);if(scale==2)Pay(Resource.Textiles,2);Set("stage",scale);},
                    !Open||R("stage")>0||!Has(Resource.Wood,timber)||scale==2&&!Has(Resource.Textiles,2)?"Needs an active commission, free stage and materials.":null);
            Decision("premiere","Open the production","Reward all performers. Proceeds scale with ensemble quality.",2,15,()=>{
                foreach(var c in cast)Cheer(c,4);
                if(R("stage")==2)Add("grand");sim.EarnMarketIncome(n,blend/8*R("stage"));
                Close(true,"Opera premiere","operas",Title(R("piece"))+" opened at quality "+blend+".","");
            },!Open||R("ensemble")<4||cast.Any(x=>x==null)?"Requires four rehearsals and every specialist.":null);
            Decision("recast","Reorganise the company","Release unfinished casting, write off the set and clear six pressure.",2,Crisis?16:0,
                ()=>{Set("due",0);Risk(-6);},!Open&&!Crisis?"Nothing to change.":null);
        }
    }
}
