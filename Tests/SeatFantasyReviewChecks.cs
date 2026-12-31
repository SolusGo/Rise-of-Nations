using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void FantasyFollowup(Balance rules)
    {
        static void Travel(RuralTrial g,bool mountain)
        {
            var sim=g.Sim;
            var point=Enumerable.Range(0,2400).Select(i=>g.N.Capital+Point.Polar(i*2.4f,18+i%64)).First(p=>
                (!mountain||sim.Terrain.Height(p)>=9)&&sim.Terrain.Walkable(p)&&sim.Terrain.Slope(p)<.34f&&sim.Navigation.Route(g.N.Capital,p).Count>0);
            var site=sim.AddBuilding(0,B.School,point,1);
            var volunteers=sim.Trials(g.N).Where(c=>c.Id!=g.N.Leader?.Citizen).ToArray();
            var meeting=volunteers[0].Position;
            foreach(var c in volunteers)c.Position=meeting;
            sim.RefreshPeople();g.Next();g.Act("go"+site.Id);g.Next();
            int due=g.R("until");float supplies=g.N.Amount(mountain?R.Wood:R.Food);
            g.Act(mountain?"sledge":"bivouac");
            g.Need(g.R("until")==due+(mountain?0:2)&&g.N.Amount(mountain?R.Wood:R.Food)==supplies-(mountain?3:2)&&g.R("visits")==0,"Supply order fabricated an arrival.");
            foreach(string key in new[]{"carrier","rider"})
            {
                if(g.R(key)==0)continue;var c=sim.State.Citizens[g.R(key)];
                for(int i=0;i<1300&&c.Moving;i++)sim.Move(c,sim.Step);
            }
            g.Next(Math.Max(g.R("difficulty"),1));
            g.Need(g.R("visits")==1&&g.R("appointed")==0&&(mountain?g.R("stores")==9:g.R("quests")==1),"Resupplied party failed.");
        }
        ServicePair(rules,596,"quest",g=>Travel(g,false));
        ServicePair(rules,597,"lodge",g=>{
            g.Next();g.Act("offer1");g.Next();g.Act("gloss");g.Next();g.Act("lodge");
            g.Need(g.R("due")==g.Sim.Day+9&&g.R("gloss")==0&&g.R("light")==2&&g.R("study")==5,"Folio annotation failed.");
        });
        ServicePair(rules,598,"audience",g=>{
            g.Next();g.First("land");g.Next();g.Act("tribute");g.Next();int ward=g.R("ward");g.Act("oath");
            g.Need(g.R("ward")==ward-2&&g.R("assemblies")==1,"District assembly left ward unchanged.");
        });
        ServicePair(rules,599,"hall",g=>{
            g.Next();g.First("dig");g.Next();g.Act("forge");g.Next();float stone=g.N.Amount(R.Stone);g.Act("inlay");
            g.Need(g.R("work")==4&&g.N.Amount(R.Stone)==stone-2,"Smith did not use the material.");
            g.Next(3);g.Act("display");
        });
        ServicePair(rules,600,"grove",g=>{
            g.Next();g.Act("pact1");int due=g.R("due");
            g.N.Production[(int)R.Wood]=50;g.Next(2);g.Act("renewal");g.Need(g.R("due")==due+3&&g.R("quiet")==0,"Extension falsely credited quiet days.");
            g.N.Production[(int)R.Wood]=0;g.Deadline();g.Need(g.R("compacts")==1,"Extended pledge failed.");
        });
        ServicePair(rules,601,"trial",g=>{
            g.Next();g.Act("test0");g.Next();g.Act("test1");g.Next();g.Act("rematch");
            g.Need(g.Sim.State.Citizens[g.R("retrial")].Fatigue==10&&g.R("victories")==0,"Rematch advanced judgement.");
            g.Next();g.Act("judge");g.Need(g.R("victories")==1,"Rematch prevented judgement.");
        });
        ServicePair(rules,602,"retreat",g=>Travel(g,true));
        ServicePair(rules,603,"memorial",g=>{
            g.Sim.Record(HistoricalEventKind.Death,0,90501,"Sela",g.N.Capital,"Old age");
            g.Next();g.Act("honour90501");g.Next();g.Act("echo");g.Next();int days=g.R("memory");g.Act("vigil");
            g.Need(g.R("memory")==days-2&&g.R("echoes")==1,"Vigil repeated a memorial.");
        });
        ServicePair(rules,604,"school",g=>{
            g.Next();g.Act("topic1");g.Next(3);g.Act("record");g.Next();g.Act("topic2");g.Next();g.Act("colloquium");
            g.Need(g.R("notes")==0&&g.R("rivalry")==0&&g.R("disciplines")==1,"Study exchange duplicated a discipline.");
            g.Next(3);g.Act("record");
        });
        ServicePair(rules,605,"monument",g=>{
            g.Next();g.First("site");g.Next();float stone=g.N.Amount(R.Stone);g.Act("convoy");
            g.Need(g.N.Amount(R.Stone)==stone-12&&g.N.Amount(R.Wood)==90&&g.R("stone")==1&&g.R("timber")==1,"Double material delivery failed.");
            g.Next();g.Act("timber");g.Next();g.Act("stone");g.Next();g.Act("stone");g.Next(3);g.Need(g.R("monuments")==1,"Monument failed.");
        });
        ServicePair(rules,606,"parley",g=>{
            g.Next();int demand=g.R("demand");g.Act("pledge");g.Next();
            g.Need(g.Sim.DecideSeat(0,"appeal")!=null,"Two appeals accepted.");g.Act("offer");
            g.Need(g.R("demand")==demand-1&&g.R("favour")==demand,"Negotiated price or favour wrong.");
        });
        ServicePair(rules,607,"assembly",g=>{
            g.S.Trust=80;g.N.Ministry.Approval=70;g.Next();g.Act("code1");g.Next();g.Act("hearing");g.Next();g.Act("license");
            g.Next();int keeper=g.R("keeper"),permit=g.R("permit");g.Act("deputy");
            g.Need(g.R("keeper")!=keeper&&g.R("permit")==permit-2,"Supervision handover lost licence conditions.");
        });
        ServicePair(rules,608,"listen",g=>{
            g.N.Production[(int)R.Wood]=50;g.Next();g.Act("watch");g.Next(2);
            g.Need(g.R("bonding")==1&&g.R("interventions")==2,"Watch failed to mitigate excess harvest.");
            g.Next();g.Warning();
        });
        ServicePair(rules,609,"guild",g=>{
            var elder=g.Sim.Trials(g.N).First(c=>MandateCivilian(c));elder.Age=50;g.Next();g.Act("hero"+elder.Id);g.Next();g.Act("deed1");g.Deadline();
            g.Act("relay");g.Need(g.R("hero")!=elder.Id&&g.R("level")==1&&g.R("deedsMask")==0&&g.R("deeds")==1,"New champion inherited completed deeds.");
        });
        ServicePair(rules,610,"ledger",g=>{
            g.Next();g.Act("pact2");g.Next();int due=g.R("due");float stone=g.N.Amount(R.Stone);double treasury=g.N.Treasury;
            g.Act("barter");g.Need(g.R("due")==due-2&&g.N.Amount(R.Stone)==stone-12&&g.N.Treasury==treasury,"Barter failed.");
            g.Deadline();g.Need(g.R("settled")==1&&g.N.Treasury==treasury,"Barter charged again.");
        });
        InstituteAges(rules,596,610);
    }
}
