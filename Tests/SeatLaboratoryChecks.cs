namespace Sovereign.Core;

internal static class SeatLaboratoryChecks
{
    public static void Run(Balance rules)=>Simulation.CheckLaboratoryInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckLaboratoryInstitutions(Balance rules)
    {
        string[] actions=["bench","monitor","sample","plots","watch","survey","team","lexicon","school","expedition","challenge","protocol"];
        for(int id=254;id<=265;id++)
        {
            void Verify(bool ok,string why)
            {
                if(!ok)throw new InvalidOperationException($"{id} · {why}");
            }
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Food:id==258?new FoodSettings():null));
            var n=sim.State.Nations[0];var s=n.Seat;
            n.SetTreasury(300);
            int R(string key)=>s.Read(key);
            void Act(string act)
            {
                var pick=sim.SeatOptions(0).Choices.Single(x=>x.Id==act);
                double before=n.Treasury;
                string? problem=sim.DecideSeat(0,act);
                Verify(problem==null && n.Treasury==before-pick.Gold,$"{act} · {problem}");
                Verify(sim.DecideSeat(0,act)!=null && n.Treasury==before-pick.Gold,"repeat allowed");
            }
            void Dawn(int days=1)
            {
                while(days-->0)
                {
                    sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                    sim.InstitutionDay(n);
                    SeatLaboratoryRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n))c.Happiness=90;
            Act(actions[id-254]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 254:
                    Act("cycle");Dawn(5);Act("handling");Verify(R("certified")==1 && R("mode")==1,"certification");
                    Dawn();Act("cycle");sim.State.Buildings[R("host")].Health=1;Dawn();Verify(R("fault")==1 && R("mode")==0,"unsafe rig");break;
                case 255:
                    var factory=sim.State.Buildings[R("post")].Factory=new FactoryOperation{Pollution=4};Dawn();
                    Verify(R("alert")==1,"pollution alarm");Act("restore");Dawn();
                    Verify(factory.Pollution<3 && R("restorations")==1,"site remediation");Act("clear");Verify(R("alert")==0,"all-clear");break;
                case 256:
                    float wood=n.Amount(Resource.Wood);Act("timber");Dawn(2);Act("report");
                    Verify(R("wood")==1 && R("reports")==1 && n.Amount(Resource.Wood)==wood-2,"test specimens");break;
                case 257:
                    var farmer=sim.Trials(n).Where(c=>c.Unit==null).Take(2).ToArray();
                    for(int i=0;i<2;i++)sim.Assign(farmer[i],sim.AddBuilding(0,BuildingKind.Farm,n.Capital+new Point(8+i*5,0),1));
                    Act("start");sim.State.Buildings[R("a")].CropStock+=5;Dawn(6);
                    Verify(R("result")==3 && R("comparisons")==1,"paired change");Act("advice");Verify(R("method")==3,"farm adoption");break;
                case 258:
                    Act("track");var subject=sim.WildById(R("wild"))!;int count=subject.Count;Dawn(3);Act("record");
                    Verify(R("records")==1 && subject.Count==count,"non-invasive count");break;
                case 259:
                    Act("locate");Dawn();Act("protect");int ants=R("ants");Dawn(5);Act("note");
                    Verify(R("notes")==1 && R("ants")>ants && R("buffer")>0,"colony seasons");break;
                case 260:
                    int ruin=sim.State.NextId++;
                    sim.State.Ruins[ruin]=new RuinedSite(ruin,0,BuildingKind.House,n.Capital,1,ArchitectureTheme.Imperial,1);
                    Act("dig");Dawn(2);Act("display");
                    Verify(R("collection0")==ruin && sim.State.Ruins.ContainsKey(ruin) && sim.DecideSeat(0,"dig")!=null,"provenance");break;
                case 261:
                    Act("document");Verify(R("entries")==1 && R("languages")>0,"glossary");
                    Dawn();Verify(sim.DecideSeat(0,"translate")!=null,"interpretation without research pact");break;
                case 262:
                    Act("debate");Dawn();Act("duty");Verify(R("position")==1 && R("debates")==1,"public judgement");
                    Dawn();Act("debate");Dawn(9);Verify(R("schism")==1,"abandoned debate");break;
                case 263:
                    Act("assign");Dawn();Verify(R("returns")==0,"instant remote survey");
                    sim.State.Citizens[R("scout")].Position=new Point(R("east")-10000,R("north")-10000);
                    Dawn();Verify(R("returns")==1 && R("end")==0,"field survey");break;
                case 264:
                    var winner=sim.State.Citizens[R("entry1")];float funds=winner.Wealth;Act("workshop");
                    Verify(winner.Wealth==funds+5 && R("awards")==1 && R("patent")==1,"prize transfer");break;
                case 265:
                    Verify(sim.DecideSeat(0,"adopt")!=null,"unverified adoption");Act("repeat");
                    Verify(R("author")!=R("reviewer"),"self certification");
                    n.MealCoverage=.25f;Dawn(7);Verify(R("failed")==1 && R("passed")==0,"drift");
                    Act("protocol");Dawn();Act("repeat");Dawn(7);Act("adopt");
                    Verify(R("adopted")==1 && R("replications")==1 && R("failed")==0,"independent adoption");break;
            }
            SeatLaboratoryRules.Validate(s);
        }
        CheckApplications(rules,false);
        Console.WriteLine("Laboratory · 12 decision, persistence and consequence scenarios passed.");
    }
}
