using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static RuralTrial InstituteStart(Balance rules,int number,int age=0)
    {
        var g=new RuralTrial(RuralStart(rules,number,food:number is 288 or 294,age:age));
        g.N.Stock[(int)R.Wood]=100;
        if(!g.Sim.HasFood)g.N.Stock[(int)R.Food]=120;
        foreach(var c in g.Sim.Trials(g.N))
        {
            c.Health=100;c.Hunger=0;c.Fatigue=0;c.Happiness=80;
            if(number==279)c.Age=25;
            if(number is 278 or 279)c.Wealth=1;
            if(number==280)c.LastTrade="Miner";
        }
        return g;
    }

    private static void InstitutePair(Balance rules,int number,string opening,Action<RuralTrial> scenario)
    {
        var g=InstituteStart(rules,number);g.First(opening);
        var clone=new RuralTrial(Load(rules,g.Sim.Save()));
        scenario(g);scenario(clone);
        static IEnumerable<(int,float,float,float,float,float)> People(RuralTrial t)=>
            t.Sim.State.Citizens.Values.Where(c=>c.Nation==0).Select(c=>(c.Id,c.Health,c.Wealth,c.Happiness,c.Fatigue,c.Hunger));
        g.Need(g.N.Treasury==clone.N.Treasury&&g.N.Stock.SequenceEqual(clone.N.Stock)&&g.S.Accounts.SequenceEqual(clone.S.Accounts)&&
            g.S.Log.SequenceEqual(clone.S.Log)&&People(g).SequenceEqual(People(clone)),"Institution continuation diverged on reload.");
        g.Validate();
    }

    private static void InstituteAges(Balance rules,int from,int to)
    {
        foreach(int age in new[]{1,5,9,11,16})
        for(int number=from;number<=to;number++)
        {
            var g=InstituteStart(rules,number,age);
            g.S.DelegateActions=true;
            for(int i=0;i<2;i++)
            {
                g.Sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                g.Sim.ReviewSeat(g.N);g.Validate();
            }
            if(number is 271 or 277 or 280)
            {
                g.Need(g.S.Acted==g.Sim.Day&&((number is 271 or 280&&g.R("seats")==2)||g.R(number==271?"prepared":number==277?"translations":"clinics")>0),"No preparatory decision in Age "+age);
                g.Need(g.R("placements")+g.R("exchanges")+g.R("careers")==0,"Preparation earned completion credit.");
            }
            var replay=new RuralTrial(Load(rules,g.Sim.Save()));
            g.Need(g.S.Accounts.SequenceEqual(replay.S.Accounts)&&g.Sim.SeatOptions(0).Briefing==replay.Sim.SeatOptions(0).Briefing,
                "Age "+age+" lost its reviewed register.");
        }
    }

    private static void EducationFollowup(Balance rules)
    {
        static void Farm(RuralTrial t)
        {
            t.N.Administration.Paused=false;t.N.Administration.AllocateJobs=true;t.N.Administration.ProduceFood=true;t.Build(B.Farm,9);
        }
        InstitutePair(rules,267,"senate",g=>{
            var before=Enumerable.Range(0,3).Select(i=>g.R("faculty"+i)).ToArray();
            g.Next();g.Act("rotate");
            g.Need(Enumerable.Range(0,3).Count(i=>before[i]!=g.R("faculty"+i))==1,"Lecturer rotation failed.");
            g.Next();g.Act("joint");g.Need(g.R("resolutions")==1,"Reconstituted senate could not vote.");
        });
        InstitutePair(rules,268,"district",g=>{
            g.Next();g.Act("zone");g.Next();var hall=g.Sim.HealthTestSite(B.School);g.Act("annex");g.Next();
            g.Need(g.R("annex")==hall.Id&&g.R("within")<=g.R("eligible"),"Catchment duplication.");
            hall.Health=0;g.Next();g.Need(g.R("annex")==0,"Closed school kept annex.");
        });
        InstitutePair(rules,269,"intake",g=>{
            var group=g.Sim.Trials(g.N).ToArray();foreach(var c in group)c.Wealth=20;
            group[0].Wealth=1;
            g.Next();g.Act("bursary");int date=g.R("end");g.Next();g.Act("patron");
            g.Need(group[0].Wealth==4&&g.Sim.State.Citizens[g.R("sponsor")].Wealth==17&&g.R("end")==date-1,"Patron transfer failed.");
        });
        InstitutePair(rules,270,"house",g=>{
            g.Next();g.Act("enrol");var pupil=g.Sim.State.Citizens[g.R("boarder")];
            g.Sim.Trials(g.N).First(c=>c!=pupil).Home=pupil.Home;
            g.Next();g.Act("residentTutor");pupil.Fatigue=70;g.Next();
            g.Need(pupil.Fatigue==58&&g.R("evenings")==1,"Evening care failed.");
            g.Sim.State.Citizens[g.R("tutor")].Home=0;g.Next();g.Need(g.R("support")==0&&g.R("evenings")==1,"Absent tutor provided support.");
        });
        InstitutePair(rules,271,"workshop",g=>{
            g.Need(g.N.Amount(R.Wood)==98,"Kit timber missing.");
            g.Next();g.Act("course");Farm(g);g.Next();g.Act("practice");
            g.Need(g.R("classes")==5-g.Sim.ScienceGrade(g.N)&&g.R("kits")==0&&g.R("placements")==0,"Kit manufactured a placement.");
        });
        InstitutePair(rules,272,"cadre",g=>{
            g.Next();g.Act("team");var c=g.Sim.State.Citizens[g.R("partner")];
            g.Need(c.Fatigue==6&&c.Unit==null&&g.R("course")==1,"Joint cadet exercise failed.");
        });
        InstitutePair(rules,273,"distance",g=>{
            g.Sim.State.Citizens[g.R("distance0")].Fatigue=68;g.Next();g.Act("peer");
            g.Need(g.R("credit0")==1&&g.Sim.State.Citizens[g.R("peer")].Fatigue==8,"Catch-up failed.");
        });
        InstitutePair(rules,274,"register",g=>{
            g.Sim.Trials(g.N).First().LastTrade="Farmer";g.Next();g.Act("bind");
            var learner=g.Sim.State.Citizens[g.R("apprentice")];learner.Position=g.Sim.State.Citizens[g.R("master")].Position;
            g.Next();g.Act("workpiece");g.Next(2);g.Act("letters");
            g.Need(g.R("masters")==1&&g.N.Amount(R.Wood)==98&&learner.Fatigue==6,"Practical work missing.");
        });
        InstitutePair(rules,275,"shelves",g=>{
            g.Next();g.Act("circle");g.Next();g.Act("loan");g.Next(4);
            g.Need(g.R("copies")==2&&g.R("readers")>=2&&g.R("loans")==1,"Reference volume returned to circulation.");
        });
        InstitutePair(rules,276,"circuit",g=>{
            int teacher=g.R("teacher");g.Next();g.Act("relief");
            g.Need(g.R("teacher")!=teacher&&g.R("tickets")==3,"Relief altered tickets.");
            g.Next();g.Act("lesson");g.Sim.State.Citizens[g.R("teacher")].Position=g.Sim.State.Settlements[g.R("town")].Center;g.Next();
            g.Need(g.R("visits")==1,"Replacement missed class.");
        });
        InstitutePair(rules,277,"translate",g=>{
            double before=g.N.Treasury;g.Next();g.Act("exchange");g.Next();
            g.Need(g.N.Treasury==before-3&&g.R("glossary")==0&&g.Sim.DecideSeat(0,"seminar")!=null,"Translation bypassed pact or incorrect fee.");
        });
        InstitutePair(rules,278,"foundation",g=>{
            g.Next();g.Act("need");var pupil=g.Sim.State.Citizens[g.R("pupil")];pupil.Hunger=18;g.Next();
            float start=g.N.Amount(R.Food);g.Act("maintenance");
            g.Need(g.N.Amount(R.Food)<start&&pupil.Hunger<18&&g.R("served")==1,"Unfunded maintenance meal.");
        });
        InstitutePair(rules,279,"union",g=>{
            g.Next();g.Act("poll");g.Next();g.Act("coalition");g.Next();int term=g.R("term");g.Act("budget");
            g.Need(g.R("term")==term-1&&g.Sim.Trials(g.N).Count(c=>c.Wealth==3)==1&&g.R("credits")>0,"Budget was not split.");
        });
        InstitutePair(rules,280,"adviser",g=>{
            g.Next();g.Act("retrain");Farm(g);g.Next();g.Act("switch");
            g.Need(g.R("expiry")==g.Sim.Day+22&&g.R("careers")==0,"Counselling bypassed training.");
        });
        InstituteAges(rules,267,280);
    }
}
