using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void AgrarianFollowup(Balance rules)
    {
        InstitutePair(rules,291,"region",g=>{
            g.Output(3);g.Next();g.Act("accord");g.Next();
            var old=g.Sim.State.Citizens[g.R("planter")];old.Happiness=20;g.Next();
            g.Need(g.R("days")==1,"Withdrawing planter contributed.");
            g.Act("relief");g.Need(g.R("planter")!=old.Id&&g.R("days")==1,"Agreement dates reset.");
            g.Deadline();g.Need(g.R("harvests")==1,"Replacement labour not recognised.");
        });
        InstitutePair(rules,292,"plant",g=>{
            g.Next();g.Act("graft");g.Next();g.Act("trellis");
            g.Need(g.R("supports")==2&&g.N.Amount(R.Wood)==89,"Nursery materials missing.");
            g.Next(36);g.Need(g.R("trained")==1&&g.R("supports")==1,"Trellis skipped the annual harvest.");
            g.Act("pass");g.Need(g.R("supports")==0&&g.R("successions")==1,"Trellis persisted after handover.");
        });
        InstitutePair(rules,293,"granary",g=>{
            g.Output(3);g.Next();g.Act("rota");g.N.Store(R.Food,4,900);g.Next(2);
            var person=g.Sim.Trials(g.N).First(c=>c.Id!=g.R("keeper")&&CareReceiver(g.N,c));person.Hunger=16;
            float stock=g.N.Amount(R.Food);g.Act("portion");
            g.Need(g.R("round")==1&&g.N.Amount(R.Food)<stock&&person.Hunger<16,"Custody lost no stock or delivery day.");
            g.Deadline();g.Need(g.R("rounds")==1,"Aftercare blocked recovery.");
        });
        InstitutePair(rules,294,"permit",g=>{
            var pen=g.Build(B.Pasture);
            var herd=g.Sim.Food.Herds[pen.Id]=new(){Nation=0,Adults=4,Species=StockKind.Sheep,Pasture=.4f,Health=.6f};
            g.Next();g.Act("pen"+pen.Id);g.Next();g.Act("watch");g.Next();
            g.Need(herd.Health>.61f&&herd.Adults==4&&g.R("watched")==1,"Night watch missed the herd.");
            g.Sim.State.Citizens[g.R("drover")].Happiness=20;g.Next();g.Need(g.R("guard")==0&&g.R("watched")==1,"Unwilling herder continued.");
        });
        InstitutePair(rules,295,"floor5",g=>{
            g.Next();g.Act("embassy");int due=g.R("due");var person=g.Sim.Trials(g.N).First(c=>CareReceiver(g.N,c));person.Hunger=18;
            g.Next();g.N.Stock[0]=1;g.Need(g.Sim.DecideSeat(0,"issue")!=null,"Protected reserve was released.");
            g.N.Stock[0]=120;g.Act("issue");
            g.Need(g.R("due")==due+1&&g.N.Amount(R.Food)<120&&g.R("shipments")==0,"Domestic provision credited exports.");
        });
        InstitutePair(rules,296,"sluice",g=>{
            g.Output(3);var farm=g.Build(B.Farm);g.Next();g.Act("flood"+farm.Id);g.Next();
            float stone=g.N.Amount(R.Stone);g.Act("line");g.Deadline();
            g.Need(g.N.Amount(R.Stone)==stone-2&&g.R("saved")==2&&g.R("cycles")==1,"Lining failed to conserve water.");
        });
        InstitutePair(rules,297,"region",g=>{
            g.Output(3);g.Next();g.Act("press");g.Next();
            int quality=g.R("quality"),due=g.R("due");float food=g.N.Amount(R.Food);g.Act("blend");
            g.Need(g.R("quality")>=quality+2&&g.R("due")==due-2&&g.N.Amount(R.Food)==food-2,"Blending failed to consume time or food.");
            g.Next();g.Act("tasting");g.Need(g.R("labels")==1,"Blended vintage not accepted.");
        });
        InstitutePair(rules,298,"charter",g=>{
            var first=g.Build(B.Farm);g.Build(B.Farm,-12);g.Output(1);g.Next();g.Act("lease2");g.Next();
            g.Act("returnPlot");g.Need(g.R("size")==1&&g.R("fair")==0,"Released acreage retroactively credited output.");
            g.Deadline();g.Need(g.R("leases")==1,"Downsized estate failed.");
            g.Act("charter");g.Next();g.Act("lease2");first.Health=0;g.Next();
            g.Need(g.R("size")==0&&g.R("leases")==1,"Damaged farm kept an open lease.");
        });
        InstitutePair(rules,299,"hives",g=>{
            g.Build(B.Farm);g.Build(B.Farm,-12);g.Next(3);
            float old=g.N.Amount(R.Food);g.Act("comb");g.Next();
            g.Need(g.N.Amount(R.Food)==old&&g.R("feed")>0&&g.R("nectar")>=3&&g.Sim.DecideSeat(0,"extract")!=null,"Comb counted as a second harvest.");
        });
        InstitutePair(rules,300,"calendar",g=>{
            g.Output(2);var farm=g.Build(B.Farm);g.Next();g.Act("shift"+farm.Id);g.Next();g.Act("overlap");g.Deadline();
            g.Need(g.R("shifts")==1&&g.R("wear")==1&&g.R("overlaps")==1,"Shared maintenance left full wear.");
            g.Act("shift"+farm.Id);g.Next();g.Act("overlap");var relief=g.R("assistant");
            g.Sim.State.Citizens[g.R("operator")].Happiness=20;g.Deadline();
            g.Need(g.R("operator")==relief&&g.R("shifts")==2&&g.R("wear")==3,"Substitute also earned maintenance credit.");
        });
        InstituteAges(rules,291,300);
    }
}
