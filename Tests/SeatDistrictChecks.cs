using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static RuralTrial ProvinceTrial(Balance rules,int id,int age=0,bool local=false)
    {
        var g=new RuralTrial(RuralStart(rules,id,age:age,local:local));
        var town=g.Sim.VotingTowns(g.N).Single(t=>t.Capital);
        town.Residents=5;town.Loyalty=70;
        foreach(var p in g.Sim.Trials(g.N))
        {
            p.Happiness=75;p.Household=p.Id;p.Wealth=40;p.Fatigue=0;p.Hunger=0;p.Age=32;
        }
        g.N.Ministry.Approval=90;g.S.Trust=60;
        return g;
    }

    private static void ProvincePlay(RuralTrial g,params string[] actions)
    {
        foreach(var id in actions){g.Act(id);g.Next();}
    }
    private static void ProvinceReject(RuralTrial g,string id)
    {
        string before=g.Sim.Save();
        g.Need(g.Sim.DecideSeat(0,id)!=null&&before==g.Sim.Save(),"A blocked action changed the world · "+id);
    }
    private static void ProvinceInvalid(RuralTrial g,string k,int bad)
    {
        bool existed=g.S.Accounts.TryGetValue(k,out int prior);
        g.S.Set(k,bad);
        bool rejected=false;
        try{g.Validate();}catch(InvalidDataException){rejected=true;}
        if(existed)g.S.Set(k,prior);else g.S.Accounts.Remove(k);
        g.Need(rejected,"Invalid account accepted · "+k);
    }
    private static void RunProvinceCases(IEnumerable<(string Name,Action Run)> checks)
    {
        var errors=new List<Exception>();
        foreach(var (name,run) in checks)
        {
            try{run();Console.WriteLine("Passed · "+name);}
            catch(Exception ex){Console.WriteLine("FAILED · "+name+" · "+ex.Message);errors.Add(ex);}
        }
        if(errors.Count!=0)throw new AggregateException(errors);
    }
    internal static void CheckDistricts(Balance rules)
    {
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        void TestFederal()
        {
            var g=ProvinceTrial(rules,18);
            var home=g.Build(B.House,6,5);var district=g.Sim.AddSettlement(0,home.Position,home.Id,"East crown");
            home.Settlement=district.Id;district.Residents=5;district.Loyalty=75;
            var post=g.Build(B.Barracks,9,5);post.Settlement=district.Id;
            var instructor=g.Sim.AddCitizen(0,post.Position,30);instructor.Workplace=post.Id;
            instructor.Activity=Activity.Working;instructor.Home=home.Id;g.Sim.CountWorker(instructor);
            for(int i=0;i<3;i++)
            {
                var c=g.Sim.AddCitizen(0,home.Position+new Point(1,0),30+i);
                c.Home=home.Id;c.Happiness=80;c.Wealth=12;
            }
            g.Sim.RefreshPeople();g.N.Stock[(int)R.Food]=40;g.N.Stock[(int)R.Wood]=40;
            ProvincePlay(g,"muster","pledge-"+district.Id);
            int recruit=g.R("banner");int cost=g.R("bannerFee");
            g.Need(g.R("levies")==0&&recruit>0&&g.Sim.NationalBulletins(false).Any(a=>a.Title=="Regional enlistment"),
                "No pledge or alert.");
            ProvinceInvalid(g,"bannerSite",0);
            var dead=Copy(g);
            dead.Sim.State.Citizens[recruit].Health=0;
            ProvinceReject(dead,"federalService");dead.Next();dead.Warning();dead.Act("peaceGrant");dead.Warning(false);
            var late=Copy(g);late.Next(late.R("bannerDue")-late.Sim.Day+1);
            late.Warning();late.Act("releasePledge");late.Warning(false);
            var inherited=Copy(g);inherited.Need(inherited.Sim.RetireLeader(0)==null,"Retirement blocked.");
            ProvinceReject(inherited,"federalService");inherited.Act("reconfirm");
            inherited.Need(inherited.R("bannerTerm")==inherited.N.Leader?.Sequence,"Pledge stayed with the old crown.");
            var unpaid=Copy(g);unpaid.N.Stock[(int)R.Food]=0;ProvinceReject(unpaid,"federalService");
            foreach(var t in new[]{g,Copy(g)})
            {
                var person=t.Sim.State.Citizens[recruit];var site=t.Sim.State.Buildings[post.Id];
                double wealth=person.Wealth,gold=t.N.Treasury;
                t.Act("federalService");ProvinceReject(t,"federalService");
                t.Need(person.Reserved&&site.Queue.Single().Citizen==person.Id&&t.R("arrears")==2&&
                    person.Wealth==wealth+cost&&t.N.Treasury==gold-cost&&t.N.Amount(R.Food)==34&&t.N.Amount(R.Wood)==38,
                    "Militia, stipend or materials do not balance.");
                var changed=Copy(t);changed.Next();changed.Act("grant");changed.Next();
                changed.Need(changed.Sim.AdoptCharter(0,Government.GrandDuchy)==null&&
                    changed.Sim.State.Buildings[post.Id].Queue.Single().Citizen==person.Id,"Training lost on reform.");
                var trained=Copy(t);
                for(int i=0;i<500&&trained.Sim.State.Citizens[recruit].Unit==null;i++)trained.Sim.Advance();
                trained.Sim.FederalDay(trained.N);trained.Sim.FederalDay(trained.N);
                trained.Need(trained.R("companiesRaised")==1&&trained.R("cadet")==0&&
                    trained.Sim.State.Citizens[recruit].Unit==UnitKind.Militia,"The levy did not complete exactly once.");
            }
        }
        void TestEstate()
        {
            var g=ProvinceTrial(rules,19);
            var home=g.Build(B.House,4,5);
            var person=g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader!.Citizen);person.Home=0;person.Wealth=0;
            ProvincePlay(g,"return","settle");
            g.Need(g.R("tenant1")==person.Id,"Wrong lease holder.");
            foreach(var test in new[]{g,Copy(g)})
            {
                var t=test.Sim.State.Citizens[person.Id];test.N.Stock[(int)R.Wood]=2;
                ProvinceReject(test,"deed-"+person.Id);test.N.Stock[(int)R.Wood]=3;
                test.Act("deed-"+person.Id);
                test.Need(t.Home==home.Id&&test.Sim.Residents(home.Id)==1&&test.N.Amount(R.Wood)==0,"Bed or deed was free.");
                test.Next();test.Act("return");test.Need(test.R("claimant")!=person.Id,"Duplicate tenant.");
                ProvinceInvalid(test,"settled",4);
            }
        }
        void TestProtector()
        {
            var g=ProvinceTrial(rules,20);ProvincePlay(g,"protector","localSeal");
            var copy=Copy(g);ProvinceInvalid(g,"pledgedBy",g.R("warden"));
            g.Sim.State.Citizens[g.R("pledgedBy")].Happiness=30;
            g.Next(g.R("inspection")-g.Sim.Day);g.Warning();g.Act("recall");
            var town=copy.Sim.State.Settlements[copy.R("district")];town.Loyalty=42;
            copy.Next(copy.R("inspection")-copy.Sim.Day);
            copy.Need(town.Loyalty==54&&copy.R("autonomies")==1,"Local seal failed to change inspection.");
            var force=ProvinceTrial(rules,20);ProvincePlay(force,"protector");
            var guard=force.Sim.Trials(force.N).First(c=>c.Id!=force.R("warden")&&c.Id!=force.N.Leader?.Citizen);
            guard.Unit=UnitKind.Militia;force.Act("watchSeal");force.Next();ProvinceReject(force,"march");
            force.Next(force.R("inspection")-force.Sim.Day);
            force.Need(force.R("marches")==1&&guard.Experience==1,"Missed garrison service.");
        }
        void TestChapters()
        {
            var g=ProvinceTrial(rules,21);g.N.Tax=.1f;g.Act("vow");
            var notices=g.Sim.NationalBulletins();
            g.Need(notices.Any(a=>a.Title=="Chapter duty"&&a.Group==BulletinGroup.Petition&&a.Deadline==g.R("duty"))&&
                !notices.Any(a=>a.Route==BulletinRoute.Government&&a.Group==BulletinGroup.Decisions),"Chapter alert obscured or advertised a completed action.");
            g.Next();
            var people=g.Sim.Trials(g.N).Where(c=>c.Id!=g.R("prior")&&c.Id!=g.N.Leader?.Citizen).ToArray();
            people[0].Unit=UnitKind.Militia;people[1].Fatigue=45;
            g.N.Stock[(int)R.Wood]=3;g.N.Stock[(int)R.Food]=3;
            ProvincePlay(g,"watch");ProvinceReject(g,"watch");ProvincePlay(g,"hospice","care");
            g.Need(people[0].Experience==2&&people[1].Fatigue==30&&g.N.Amount(R.Wood)==0&&g.N.Amount(R.Food)==0,"Order service effects missing.");
            var joined=Copy(g);joined.Act("concord");joined.Need(joined.R("concord")==1,"No concord.");
            ProvinceInvalid(joined,"cared",0);
        }
        void TestInheritance()
        {
            var g=ProvinceTrial(rules,22);
            ProvincePlay(g,"fief","fief","fief","eldest","cedeShare");
            g.Need(g.R("holder1")!=g.R("holder2")&&g.R("junior")==2,"Share was not reassigned.");
            ProvincePlay(g,"dower");
            var owner=g.Sim.State.Citizens[g.R("holder2")];owner.Wealth=7;ProvinceReject(g,"rent");owner.Wealth=8;
            var t=Copy(g);double cash=t.N.Treasury;t.Act("rent");t.Next();ProvinceReject(t,"rent");
            t.Need(t.N.Treasury==cash+9&&t.Sim.State.Citizens[owner.Id].Wealth==2,"Rents did not balance.");
            t.Need(t.Sim.RetireLeader(0)==null,"Unable to retire.");t.Next();
            t.Need(t.R("unassigned")==3&&t.R("holder1")==0,"Previous grant survived succession.");
            ProvinceInvalid(t,"holder1",owner.Id);t.Act("divide");
            t.Need(t.R("holder1")>0&&t.R("holder1")!=t.R("holder2"),"Partition did not assign individual heirs.");
        }
        void TestScholar()
        {
            var g=ProvinceTrial(rules,23);g.N.Ministry.Current!.Skills[(int)LeadershipSkill.Intelligence]=75;
            ProvincePlay(g,"exam","chair","exam");
            var nation=g.N;var programme=nation.Research;
            var project=g.Sim.Rules.Technologies.First(k=>k.Value.Facility==1&&k.Value.Requires.Length==0&&!programme.Completed.Contains(k.Key));
            programme.Paused=false;programme.Queue.Clear();programme.Queue.Add(project.Key);
            ProvinceReject(g,"publish");programme.Funded.Add(project.Key);
            programme.Progress[project.Key]=project.Value.Work-.01f;
            var teacher=g.Sim.Trials(nation).First(c=>c.Id!=nation.Leader?.Citizen);
            var campus=g.Build(B.CivicOffice,7,6);
            g.Sim.LeaveWorkplace(teacher);teacher.Workplace=campus.Id;teacher.Activity=Activity.Working;g.Sim.CountWorker(teacher);
            g.Need(g.Sim.ResearchRate(0,project.Key)>0,"Staffed civic office did not qualify.");
            g.Act("publish");ProvinceInvalid(g,"editor",0);
            var stale=Copy(g);stale.Next(stale.R("printDay")-stale.Sim.Day+1);stale.Warning();stale.Act("errata");stale.Warning(false);
            g.Sim.CompleteStudies();
            g.Need(programme.Completed.Contains(project.Key)&&g.R("publications")==1&&g.R("printDay")==0&&
                nation.Ministry.Current!.Skills[(int)LeadershipSkill.Intelligence]==77,"A real discovery failed to publish.");
            var retired=Copy(g);retired.Next();retired.Act("exam");retired.Next();
            retired.Need(retired.Sim.RetireLeader(0)==null,"Cannot retire scholar.");retired.Next();
            retired.Need(retired.R("passes")==0&&retired.R("chairs")==1,"A ruler inherited the previous ruler's diploma.");
        }
        void TestTour()
        {
            var g=ProvinceTrial(rules,24);ProvincePlay(g,"announce");
            var missed=Copy(g);missed.Next(4);
            missed.Need(missed.R("procession")==0&&missed.S.Trust==56,"No cost for breaking a reception promise.");
            g.N.Stock[(int)R.Food]=0;ProvinceReject(g,"attend");
            g.N.Stock[(int)R.Food]=30;var guests=Copy(g);guests.Act("attend");
            guests.Need(guests.R("guests")>0&&guests.N.Amount(R.Food)==28-guests.R("guests")&&
                guests.Sim.NationalBulletins(false).All(a=>a.Title!="Royal reception"),"Attendance, meal or alert mismatch.");
            guests.Next();ProvinceReject(guests,"announce");ProvinceInvalid(guests,"festivalEnd",guests.Sim.Day+1);
        }
        void TestTitles()
        {
            var g=ProvinceTrial(rules,25);
            var t=g.Sim.State.Settlements.Values.First(t=>t.Nation==1);
            t.OccupyingNation=0;t.OccupationDays=3;t.Residents=4;ProvincePlay(g,"writ","integrate");
            g.Need(g.Sim.NationalBulletins(false).Any(a=>a.Title=="Occupied title"),"Missing hearing.");
            ProvincePlay(g,"hearing");t.OccupyingNation=null;g.Next();g.Warning();
            g.Need(g.R("suspendedTitles")==1,"Lost title retained influence.");
            t.OccupyingNation=0;t.OccupationDays=3;g.Next();g.Warning(false);
            g.Need(g.R("suspendedTitles")==0&&g.R("titles")==1,"Recovery duplicated the title.");
            t.OccupyingNation=null;g.Next();var loaded=Copy(g);loaded.Act("renounce-"+t.Id);
            loaded.Need(loaded.R("titles")==0&&loaded.Sim.State.Settlements[t.Id].Nation==1,"Renunciation altered ownership.");
            ProvinceInvalid(loaded,"suspendedTitles",1);
        }
        RunProvinceCases([("018 Regional call",TestFederal),("019 Tenancy",TestEstate),("020 Commission",TestProtector),
            ("021 Chapters",TestChapters),("022 Rents",TestInheritance),("023 Publication",TestScholar),
            ("024 Reception",TestTour),("025 Reconciliation",TestTitles)]);
    }
}
