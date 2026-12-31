namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed class CulturalTrial(Balance rules)
    {
        public RuralTrial Start(int id,int age=0)
        {
            var g=new ScholarshipTrial(rules).Start(id,age);
            foreach(var c in g.Sim.Trials(g.N))c.Fatigue=0;
            return g;
        }
        public static void Play(RuralTrial g,params string[] ids)=>ScholarshipTrial.Play(g,ids);
        public static Citizen Person(RuralTrial g,string key)=>g.Sim.State.Citizens[g.R(key)];
        public void Replay(RuralTrial g,string id,Action<RuralTrial> check,Action<RuralTrial>? before=null,
            Action<RuralTrial>? fail=null,bool automatic=false)
        {
            const string due="encoreDays",counter="encoreCount";
            var pick=g.Sim.SeatOptions(0).Choices.Single(x=>x.Id==id);
            double cash=g.N.Treasury;
            if(automatic)ScholarshipTrial.Delegate(g,id);else g.Act(id);
            int days=g.R(due);
            g.Need(days>0 && g.N.Treasury==cash-pick.Gold && g.Sim.DecideSeat(0,id)!=null && g.N.Treasury==cash-pick.Gold,
                "Invalid quote, term or double debit "+id);
            g.S.Set(due,16);bool rejected=false;
            try{g.Validate();}catch(InvalidDataException){rejected=true;}
            g.Need(rejected,"Invalid term accepted "+id);g.S.Set(due,days);g.Validate();
            var file=g.Sim.Save();
            var copy=new RuralTrial(Load(rules,file));
            if(fail!=null)
            {
                var branch=new RuralTrial(Load(rules,file));fail(branch);
                branch.Need(branch.R(counter)==0 && branch.R(due)==0,"Interrupted work received credit "+id);
            }
            foreach(var trial in new[]{g,copy})
            {
                before?.Invoke(trial);trial.Next(days);
                trial.Need(trial.R(counter)==1 && trial.R(due)==0,"No settlement "+id+" · "+trial.S.Log.Last().Text);
                check(trial);
            }
            g.Need(g.S.Accounts.SequenceEqual(copy.S.Accounts) && g.S.Log.SequenceEqual(copy.S.Log) &&
                g.S.Trust==copy.S.Trust && g.S.Legitimacy==copy.S.Legitimacy && g.S.Relations.SequenceEqual(copy.S.Relations) &&
                g.N.Treasury==copy.N.Treasury && g.N.Stock.SequenceEqual(copy.N.Stock) &&
                g.Sim.State.Citizens.Values.Select(x=>(x.Id,x.Wealth,x.Happiness,x.Fatigue,x.Experience)).SequenceEqual(copy.Sim.State.Citizens.Values.Select(x=>(x.Id,x.Wealth,x.Happiness,x.Fatigue,x.Experience))),
                "Mid-review outcomes diverged on reload · "+id);
        }
    }


    private static void CheckGamingProjects(Balance rules)
    {
        var t=new CulturalTrial(rules);
        static void Play(RuralTrial g,params string[] ids)=>CulturalTrial.Play(g,ids);
        static Citizen Person(RuralTrial g,string key)=>CulturalTrial.Person(g,key);
        var a=t.Start(382);Play(a,"puzzle");a.Next(5);Play(a,"test","fix","release");
        t.Replay(a,"revision",g=>g.Need(g.R("releases")==1 && g.S.Relations[(int)PoliticalInterest.Commerce]>0,"Duplicate release or missing standing."),
            fail:g=>{Person(g,"encoreB").Fatigue=90;g.Next();});
        var b=t.Start(383);Play(b,"scout");
        foreach(string skill in new[]{"aim","pair"})
            for(int drill=0;drill<2 && b.R(skill)<4;drill++)Play(b,skill);
        Play(b,"promote","scout");
        int aim=b.R("aim"),pair=b.R("pair");
        t.Replay(b,"scrimmage",g=>g.Need(g.R("aim")==aim+1 && g.R("pair")==pair+1,"Mentoring did not reach both skills."));
        var c=t.Start(384);Play(c,"guild","split","joint");
        t.Replay(c,"intermission",g=>g.Need(g.R("noise")==0 && g.R("joint")==1,"Broadcast recovery."),fail:g=>{g.Next();g.Act("solo");g.Next();});
        foreach(int age in new[]{0,1,5,8,11,14})
        {
            var d=t.Start(385,age);d.Output(3);d.N.Production[(int)Resource.Wood]=8;Play(d,"clock");
            t.Replay(d,"rematch",g=>g.Need(g.R("practice")==2 && g.R("finishes")==1,"Extra run or missing practice."),
                before:g=>{g.Output(3);g.N.Production[(int)Resource.Wood]=4;},fail:g=>{g.Output(0);g.Next();});
        }
        var e=t.Start(386);Play(e,"draw","fixtures");
        t.Replay(e,"wildcard",g=>g.Need(g.R("bonus"+g.R("upper"))==6 && g.R("seasons")==0,"Exhibition decided the playoff."));
        var f=t.Start(387);Play(f,"study");Play(f,"answer"+(1+f.R("problem")%3));
        int term=f.R("duration");
        t.Replay(f,"exercise",g=>g.Need(g.R("duration")==term,"Miscalculated doctrine extension."),before:g=>g.Output(4));
        var h=t.Start(388);Play(h,"venue","social","session");
        t.Replay(h,"rotation",g=>g.Need(g.R("crowd")==0 && g.R("wear")==0,"Crowd flow."));
        var i=t.Start(389);Play(i,"chip","batch","batch","batch","ship");
        t.Replay(i,"thermal",g=>g.Need(g.R("heat")==0 && g.S.Relations[(int)PoliticalInterest.Industry]>0,"Unverified batch."));
        var j=t.Start(390);Play(j,"call","share");j.Next(5);Play(j,"publish");float wealth=Person(j,"previous").Wealth;
        t.Replay(j,"reprint",g=>g.Need(Person(g,"previous").Wealth==wealth+4 && g.R("releases")==1,"Reprint billing."),
            fail:g=>{Person(g,"previous").Happiness=10;g.Next();g.Need(Person(g,"previous").Wealth==wealth,"Paid an unavailable author.");});
    }
    private static void CheckGamesProjects(Balance rules)
    {
        var t=new CulturalTrial(rules);
        static void Play(RuralTrial g,params string[] ids)=>CulturalTrial.Play(g,ids);
        static Citizen Person(RuralTrial g,string key)=>CulturalTrial.Person(g,key);
        foreach(int age in new[]{0,1,5,8,11,14})
        {
            var a=t.Start(391,age);Play(a,"team");
            t.Replay(a,"sprint",g=>{g.Next();g.Act("launch");g.Need(g.R("grand")==1 && g.R("launches")==1,"No full independent game.");},
                fail:g=>{Person(g,"author").Fatigue=75;g.Next();},automatic:age==1);
        }
        var b=t.Start(392);Play(b,"rig","train");
        t.Replay(b,"labbook",g=>g.Need(g.R("skill")==4 && g.R("wear")==2,"Basic rig calibration."));
        var c=t.Start(393);Play(c,"rules","gather","round","round","round");
        t.Replay(c,"house",g=>{g.Act("gather");g.Need(g.R("supplies")==g.R("players")+1 && g.R("reserveCounters")==0,"Table credits.");});
        var d=t.Start(394);Play(d,"entries","seed","seed","seed","seed","draw");
        float mood=Person(d,"runnerUp").Happiness;
        t.Replay(d,"friendly",g=>g.Need(Person(g,"runnerUp").Happiness==mood+6 && g.R("brackets")==1,"Runner-up exhibition."));
        var e=t.Start(395);Play(e,"coach","discipline1");e.Next();Play(e,"discipline2");e.Next();Play(e,"graduate");
        float wage=Person(e,"alumnus").Wealth;
        t.Replay(e,"tutor",g=>g.Need(Person(g,"alumnus").Wealth==wage+2,"Unpaid placement."));
        var f=t.Start(396);Play(f,"hall","exhibit","announce","expo");
        t.Replay(f,"edition",g=>g.Need(g.S.Relations[(int)PoliticalInterest.Commerce]>0 && g.R("audience")==14,"Inflated attendance."));
        var h=t.Start(397);Play(h,"vault","collect","inspect","archive");
        t.Replay(h,"reading",g=>g.Need(g.R("restored")==1 && g.R("archive0")==g.R("original"),"Duplicate accession."));
        var i=t.Start(398);Play(i,"brief");i.Build(i.R("selected")==1?BuildingKind.House:BuildingKind.Farm);Play(i,"judge");
        t.Replay(i,"plaque",g=>g.Need(g.S.Relations[(int)PoliticalInterest.Regional]>0,"No recognition."),
            fail:g=>{g.Sim.State.Buildings[g.R("winner")].Health=1;g.Next();});
        var j=t.Start(399);Play(j,"proposal","peer","mod2");
        t.Replay(j,"monitor",g=>g.Need(g.R("term")==7 && g.R("active")==2,"Rule review."),
            fail:g=>{g.Next();g.Act("revert");g.Next();});
        var k=t.Start(400);Play(k,"ladder","match1");k.Next(4);int start=k.R("prestige");
        t.Replay(k,"defence",g=>g.Need(g.R("prestige")>start && g.R("played")==2,"Missing defence."),
            before:g=>{g.Next();g.Act("match1");g.Next();g.Act("match2");},fail:g=>g.Next(3));
    }
}
