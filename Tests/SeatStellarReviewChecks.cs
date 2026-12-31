using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void StellarFollowup(Balance rules)
    {
        ServicePair(rules,626,"programme",g=>{
            g.N.Store(R.Iron,5,1000);g.Next();g.Act("fit1");g.Next();int rest=g.R("service");float iron=g.N.Amount(R.Iron);
            g.Act("refit");g.Need(g.R("type")==2&&g.R("service")==rest-2&&g.N.Amount(R.Iron)==iron-1,"Refit did not exchange service and iron.");
            g.Sim.State.Citizens[g.R("wearer")].Happiness=20;g.Next();g.Need(g.R("service")==0&&g.R("wearer")==0,"Withdrawal ignored.");
        });
        ServicePair(rules,627,"launch",g=>{
            g.N.Store(R.Iron,4,1000);g.Next();g.Act("frame");g.Next();g.Act("fly");g.Next();int days=g.R("flight");g.Act("survey");
            g.Need(g.R("flight")==days+1&&g.R("data")==0,"Observation skipped flight.");
            g.Next(days+1);g.Act("analyse");g.Need(g.R("study")==4&&g.R("missions")==1,"Observation not credited.");
        });
        ServicePair(rules,628,"core",g=>{
            g.Next();g.Act("factory");g.Next();g.Act("factory");g.Next();int tasks=g.R("tasks");g.Act("balance");g.Next();
            g.Need(g.R("factory")==1&&g.R("registry")==1&&g.R("tasks")==tasks+2&&g.R("outage")==0,"Load transfer lost capacity.");
        });
        ServicePair(rules,629,"pulse",g=>{
            var second=g.Sim.State.Citizens[g.R("second")];second.Happiness=53;g.Next();g.Act("vote1");g.Next();g.Act("listen");
            g.Need(second.Happiness==65&&g.R("link")==2,"Hearing cost wrong.");
            g.Next();g.Act("sync");g.Need(g.R("consensus")==1&&g.R("split")==0,"The hearing did not close the gap.");
        });
        ServicePair(rules,630,"council",g=>{
            var (pact,error)=g.Sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
            g.Need(pact!=null&&g.Sim.AnswerTreaty(1,pact.Id,true)==null,error??"No treaty.");
            g.Next();g.Act("admit");g.Next();g.Act("share");float stone=g.N.Amount(R.Stone);g.Next();g.Act("remove-0");
            g.Need(g.R("members")==0&&g.R("work")==0&&g.R("abandoned")==1&&g.N.Amount(R.Stone)==stone,"Vacated council retained shared project.");
            g.Next();g.Act("admit");g.Need(g.R("members")==1,"Council withdrawal cancelled treaty.");
        });
        ServicePair(rules,631,"survey",g=>{
            g.Next();g.Act("select");g.Next();g.Act("plan1");g.Next();g.Act("redirect");
            g.Need(g.R("focus")==2&&g.R("term")==3&&g.R("plans")==1,"Redirection counted twice.");
        });
        ServicePair(rules,632,"manifest",g=>{
            g.Next();g.Act("stock");g.Next();g.Act("tutor");int heir=g.R("heir");float before=g.Sim.State.Citizens[heir].Experience;
            g.Next();g.Act("stock");g.Next(4);g.Act("relay");
            g.Need(g.R("captain")==heir&&g.R("generations")==1&&g.R("trained")==1&&g.Sim.State.Citizens[heir].Experience==before+2,"Steward training lost.");
        });
        ServicePair(rules,633,"plot",g=>{
            var farm=g.Sim.WorksTestSite(B.Farm);farm.CropStock=1;g.Next();g.Act("adapt");g.Next();g.Act("beds");
            g.Need(g.R("days")==4&&farm.CropStock==3,"Extra restoration shift failed.");
            g.Next(4);g.Need(g.R("restored")==1&&farm.CropStock<=rules.Buildings[B.Farm].Crops,"Restoration exceeded field capacity.");
        });
        ServicePair(rules,634,"base",g=>{
            var station=g.Sim.WorksTestSite(B.School);g.Next();g.Act("link");g.Next();g.Act("service1");g.Next();
            var backup=g.Sim.WorksTestSite(B.School,10);station.Health=0;g.Next();
            g.Need(g.R("offline")==1&&g.R("days")==3,"Missed day counted as service.");
            g.Act("handoff");g.Need(g.R("windows")==1&&g.R("base")==backup.Id&&g.R("offline")==0,"Replacement station ignored.");
            g.Next(3);g.Need(g.R("services")==1,"Handoff did not resume service.");
        });
        ServicePair(rules,635,"house",g=>{
            g.Next();g.Act("plans");g.Need(g.R("survey")==0&&g.R("witness")!=g.R("founder")&&g.R("inheritance")==0,"Witness counted as succession.");
            g.Next();g.Act("works");g.Next();g.Act("dedicate");
        });
        ServicePair(rules,636,"compute",g=>{
            g.Next();g.Act("models");g.Next();g.Act("models");g.Next();g.Act("recycle");
            g.Need(g.R("models")==1&&g.R("pool")==3&&g.R("heat")==0,"Capacity reclamation created or lost work.");
        });
        ServicePair(rules,637,"convention",g=>{
            g.Next();g.Act("ratify");var delegateA=g.Sim.State.Citizens[g.R("worker")];delegateA.Happiness=54;g.Next();g.Act("withdraw");
            g.Need(g.R("term")==0&&delegateA.Happiness==62,"Delegate request was ignored.");
            g.Next();g.Act("ratify");delegateA.Happiness=20;g.Next();g.Need(g.R("term")==0&&g.R("lapses")==1,"Absent delegate kept authority.");
        });
        ServicePair(rules,638,"line",g=>{
            g.N.Store(R.Iron,4,1000);g.Next();g.Act("make1");g.Next(3);g.Act("use");
            var site=g.Sim.WorksTestSite(B.School);site.Health-=20;float old=site.Health;g.Next();g.Act("repair");
            g.Need(g.R("stock")==0&&site.Health==old+8&&g.R("batches")==1,"Repair consumed no component.");
        });
        ServicePair(rules,639,"consortium",g=>{
            g.Next();g.Act("fund");g.Next();g.Act("trip1");g.Next();double gold=g.N.Treasury;g.Act("recall");g.Next(7);
            g.Need(g.R("returns")==0&&g.R("cargo")==0&&g.N.Treasury==gold+3,"Recalled voyage returned twice.");
        });
        ServicePair(rules,640,"centre",g=>{
            g.Next();g.Act("rule2");g.Next();g.Act("governor");var governor=g.Sim.State.Citizens[g.R("governor")];governor.Happiness=20;g.Next();
            g.Need(g.R("autonomy")==0&&g.R("vacancies")==1,"Ineligible governor kept authority.");
            g.Next(4);g.Need(g.R("regions")==1,"Vacancy reset mandate.");
        });
        InstituteAges(rules,626,640);
    }
}
