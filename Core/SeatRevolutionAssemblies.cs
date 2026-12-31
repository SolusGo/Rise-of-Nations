using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void GradualReform()
        {
            if(b==null)
            {
                if(Due)Outcome(false,"Legislative window closed","","The reform platform did not reach a vote.","reforms");
                return;
            }
            int bill=R("bill");
            int groups=Enumerable.Range(0,8).Count(i=>s.Census.Members[i]>0);
            int heard=System.Numerics.BitOperations.PopCount((uint)R("heard"));
            MovementBoard("Gradual reform platform",$"{(bill==0?"No reform":SeatLaw.Book[bill].Name)} · caucuses consulted {heard}/{groups} · acts {R("reforms")}\nSecure support from at least two represented groups when available. Public consultations improve their standing. Normal legal fees, cooldowns and vote thresholds still apply.",
                "Durable reforms",R("reforms")>=3,"Renew the consultation process.");
            Choice("forum","Open a reform forum",$"Allow {12+era} days to build public support for legislation.",3,11,
                ()=>{Set("heard",0);Set("bill",0);Set("due",Day+12+era);},Booked?"Forum already in session.":null);
            foreach(int law in new[]{101,113,141,151})
                Choice("law"+law,"Debate "+SeatLaw.Book[law].Name,"Changing proposals resets the consultation list.",0,bill==0?12:0,
                    ()=>{Set("bill",law);Set("heard",0);},!Booked||bill==law||s.Statutes.ContainsKey(law)?"Choose an unpassed reform during a forum.":null);
            foreach(int i in Enumerable.Range(0,8).Where(i=>s.Census.Members[i]>0))
                Choice("consult"+i,"Consult "+(PoliticalInterest)i,"First consultation adds twelve standing. Further hearings add four.",1,
                    (R("heard")&1<<i)==0?13:s.Relations[i]<25?9:0,()=>{
                        MandateRelation(s,i,(R("heard")&1<<i)==0?12:4);Set("heard",R("heard")|1<<i);
                    },!Booked||bill==0||s.Relations[i]>=30?"Choose a bill and a constituency open to discussion.":null);
            if(bill>0)AssemblyAct(bill,"reforms",!Booked||heard<Math.Min(2,groups)?"Consult the represented groups first.":null);
            ResetOffice("review","Renew consultations","Close the reform platform.");
        }
        void RuralCouncil()
        {
            var field=Site("field");var first=Worker("steward");var second=Worker("deputy");
            if(b==null)
            {
                if(!Booked)return;
                int duty=R("duty");
                if(field!=null&&Meals&&Production>0&&(duty==1?first:second)!=null)
                    Add("shift"+duty);
                if(!Due)return;
                bool met=field!=null&&first!=null&&second!=null&&R("shift1")>=2&&R("shift2")>=2;
                if(met)
                {
                    Thank(first,5);Thank(second,5);
                    if(Plot(field) is {} plot)plot.Soil=Math.Min(1,plot.Soil+.08f);
                    MandateRelation(s,0,5);
                }
                Outcome(met,"Rural rota","Stewardship was shared across two productive shifts.","Production or the voluntary handover failed.","rotations");
                return;
            }
            var pair=Willing().OrderByDescending(c=>c.Workplace!=0).Take(2).ToArray();
            MovementBoard("Shared farm stewardship",$"Farm #{R("field")} · {first?.PersonalName??"vacant"} {R("shift1")} days · {second?.PersonalName??"vacant"} {R("shift2")} days\nRotate management between two willing residents. Require two productive days for each steward. Effective stewardship improves field soil in husbandry campaigns. Existing farm orders stay intact.",
                "A rural partnership",R("rotations")>=3,"Reset the duties after a failed rota.");
            Choice("cohort","Elect two rural stewards","Open a voluntary agricultural committee.",3,first==null||second==null?13:0,
                ()=>{Set("steward",pair[0].Id);Set("deputy",pair[1].Id);},
                Booked||pair.Length<2||first!=null&&second!=null?"Requires two willing residents and an open seat.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.Farm or B.Pasture).Take(8))
                Choice("farm"+site.Id,"Adopt "+site.Kind+" #"+site.Id,$"Distribute duties for {7+era} days.",0,Production>0?11:0,
                    ()=>{Set("field",site.Id);Set("duty",1);Set("shift1",0);Set("shift2",0);Set("due",Day+7+era);},
                    Booked||first==null||second==null?"Requires two elected stewards and no active rota.":null);
            Choice("rotate","Hand over responsibility","The second steward takes over the remaining days.",0,R("shift1")>=2?15:0,
                ()=>Set("duty",2),!Booked||R("duty")!=1||second==null?"Only one handover is possible per term.":null);
            ResetOffice("reset","Reset the duties","Release the farm from this rota.");
        }
        void WorkersCouncil()
        {
            var site=Site("works");var worker=Worker("speaker");
            bool employed=site!=null&&worker!=null&&worker.Workplace==site.Id;
            if(b==null)
            {
                if(R("control")>0)
                {
                    if(!employed){Set("control",0);Risk(6);Report("Worker mandate lost","The elected worker no longer serves at the site.",-2);}
                    else Add("control",-1);
                }
                if(Booked&&Due)Outcome(false,"Assembly dispersed","","No handover before the workplace vote expired.","transfers");
                return;
            }
            MovementBoard("Worker management ballots",$"Workplace #{R("works")} · delegate {worker?.PersonalName??"vacant"} · control days {R("control")} · policy {(R("policy")==1?"production":"safety")}\nAn employed resident must represent the workshop. Each majority decides between industry and recovery. Losing the site or its elected worker ends the mandate.",
                "Worker control",R("transfers")>=2,"Review the union mandate.");
            Choice("union","Register a workplace union","Collect worker nominations from productive institutions.",3,12,
                ()=>Set("union",1),R("union")>0?"Union established.":null);
            var electorate=sim.ReviewRoster(n.Id).Where(c=>c.Workplace>0&&CanServe(c,n.Id)&&Consents(c)&&c.WorkOrder!=WorkerOrder.Build)
                .GroupBy(c=>c.Workplace).Where(g=>sim.State.Buildings.TryGetValue(g.Key,out var x)&&Usable(x)&&
                    x.Kind is B.Farm or B.Windmill or B.Toolworks or B.TextileMill or B.Foundry or B.CharcoalKiln).Take(8);
            foreach(var group in electorate)
            {
                var representative=group.OrderByDescending(c=>c.Happiness).ThenBy(c=>c.Id).First();
                int production=group.Count(c=>c.Happiness>=55&&c.Hunger<10);
                int votes=group.Count();int policy=production*2>votes?1:2;
                Choice("vote"+group.Key,"Worker vote at #"+group.Key,$"{production}/{votes} for production, remaining votes favour safety. Elect {representative.PersonalName}.",0,11,
                    ()=>{Set("works",group.Key);Set("speaker",representative.Id);Set("policy",policy);Set("due",Day+4+era);},
                    R("union")==0||Booked||R("control")>0?"Needs an uncommitted union.":null);
            }
            Choice("transfer","Recognise worker control",$"Apply the elected policy for {6+era} days while the delegate remains employed.",1,15,()=>{
                Set("control",6+era);Thank(worker,5);MandateRelation(s,0,6);MandateRelation(s,5,-3);
                Outcome(true,"Worker mandate","The workforce gained control of its production policy.","","transfers");
            },!Booked||!employed?"Complete an election with a serving worker.":null);
            ResetOffice("review","Review the mandate","Withdraw an unfinished vote.");
        }
        void StudentSenate()
        {
            var school=Site("school");var rep=Worker("student");
            if(b==null)
            {
                if(!Booked)return;
                if(school!=null&&rep!=null&&Meals)Add("lectures",school.Kind==B.University?2:1);
                if(Due)Outcome(false,"Student recess","","An unfinished proposal expired.","terms");
                return;
            }
            var nominee=Willing().OrderBy(c=>c.Age).FirstOrDefault(c=>c.Id!=n.Leader?.Citizen);
            MovementBoard("Student reform senate",$"Campus #{R("school")} · representative {rep?.PersonalName??"none"} · sessions {R("lectures")}/3\nAppoint the youngest willing representative and open a campus. Universities conduct two sessions a day. Choose a teaching grant or send an education measure to a national vote.",
                "Campus reform",R("terms")>=3,"Reopen the student senate.");
            Choice("faculty","Elect a student representative","Open the senate for a term of "+(8+era)+" days.",3,11,
                ()=>{Set("student",nominee!.Id);Set("lectures",0);Set("school",0);Set("due",Day+8+era);},
                Booked||nominee==null?"Requires a student and an open senate.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.School or B.University).Take(8))
                Choice("campus"+site.Id,"Seat the senate at #"+site.Id,"Hold discussions on educational policy.",0,school==null?12:0,
                    ()=>Set("school",site.Id),!Booked||site==school?"Requires a term and a new campus.":null);
            string? problem=!Booked||R("lectures")<3||school==null||rep==null?"Needs three sessions and a serving representative.":null;
            Choice("grant","Fund a student teaching grant","Transfer three gold to the elected student and improve Scholarship support by five.",3,14,()=>{
                rep!.Wealth+=3;Thank(rep,4);MandateRelation(s,2,5);Outcome(true,"Student grant",rep.PersonalName+" received a teaching grant.","","terms");
            },problem);
            AssemblyAct(51,"terms",problem);
            ResetOffice("review","Reopen the student senate","Close the current term.");
        }
    }
}
