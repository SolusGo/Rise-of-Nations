using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void RealmFollowup(Balance rules)
    {
        static Citizen Resident(RuralTrial g)=>g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader?.Citizen&&CareReceiver(g.N,c));
        ServicePair(rules,611,"vows",g=>{
            var person=Resident(g);person.Fatigue=40;g.Next();g.Act("guard-"+person.Id);g.Next();int first=g.R("keeper");
            g.Act("handover");g.Need(g.R("keeper")!=first&&g.R("debt")==1,"Handover erased the vigil.");
            g.Next();g.Act("vigil");g.Next(2);g.Need(g.R("rescues")==1,"Transferred vow failed.");
        });
        ServicePair(rules,612,"script",g=>{
            var tower=g.Sim.WorksTestSite(B.Watchtower);tower.Health-=25;float health=tower.Health;
            g.Next();g.Act("root-3");g.Next();g.Act("mark-"+tower.Id);g.Next();g.Act("inlay");g.Next(5);
            g.Need(g.R("carvings")==1&&tower.Health==health+6&&g.N.Amount(R.Wood)==97,"Extended Crest repairs failed.");
        });
        ServicePair(rules,613,"prisms",g=>{
            var first=g.Sim.HealthTowns(g.N).First();var second=g.Sim.HealthTestTown();
            g.Next(6);g.Act("focus-"+first.Id);g.Next(4);g.Act("focus-"+second.Id);g.Next();
            g.Act("split");float standing=first.Loyalty;g.Next();
            g.Need(g.R("rival")==0&&first.Loyalty==standing&&g.R("splits")==1,"Former district continued to lose loyalty.");
        });
        ServicePair(rules,614,"ashes",g=>{
            g.S.Legitimacy=20;g.Next();g.Act("ignite");g.Next(3);int days=g.R("days");g.Act("shelter");
            g.Need(g.R("spent")==1&&g.R("days")==days+2,"Extension returned the ember.");
            g.Next();g.Act("convene");g.Next(3);g.Need(g.R("rebirths")==1,"Late restoration failed.");
        });
        ServicePair(rules,615,"dreams",g=>{
            var person=Resident(g);person.Hunger=18;g.Next();g.Act("wish-"+person.Id);g.Next();
            float stock=g.N.Amount(R.Food);g.Act("breakfast");g.Next();
            g.Need(person.Hunger<15&&g.R("wishes")==0&&g.N.Amount(R.Food)<stock,"Breakfast bypassed the harvest.");
            g.Output(20);g.Next();g.Need(g.R("wishes")==1,"Served dreamer missed the new harvest.");
        });
        ServicePair(rules,616,"mirror",g=>{
            g.Next();g.Act("lens-1");g.N.Tax=.25f;g.S.Legislated=g.Sim.Day;g.Next();int first=g.R("reflection");
            g.Act("reverse");g.Need(g.R("mode")==2&&g.R("reflection")==first&&g.N.Tax==.25f,"Mirror changed the real tax.");
            g.N.Tax=.35f;g.Next();g.Need(g.R("reflection")>first,"Reversal did not affect the next tax decision.");
        });
        ServicePair(rules,617,"shades",g=>{
            g.Next(3);g.Act("veil");g.Next();int shade=g.R("shade");g.Act("window");
            g.Need(g.R("shade")==shade-4&&g.R("window")==1,"Opening missed the shade cost.");
            g.Next(2);g.Need(g.R("veils")==1,"Market window prevented completion.");
        });
        ServicePair(rules,618,"winter",g=>{
            for(int i=0;i<3;i++){g.Next();g.Act("fuel");}
            g.Next(15);g.First("heat-");g.Next();g.Act("insulate");g.Next(5);
            g.Need(g.R("winters")==1&&g.R("saved")==3&&g.N.Amount(R.Wood)==86,"Hearth insulation failed to balance.");
        });
        ServicePair(rules,619,"sun",g=>{
            g.Next(5);g.Act("sun-2");g.Next();int light=g.R("light");g.Act("share");
            g.Need(g.R("light")==light-4&&g.R("attendees")>=2,"Workshop did not spend light.");
            g.Next(2);g.Need(g.R("shifts")==1&&g.R("rites")==0,"Visitors created a second flare.");
        });
        ServicePair(rules,620,"moon",g=>{
            var farm=g.Sim.WorksTestSite(B.Farm);g.Output(10);g.Next();g.Act("night-"+farm.Id);g.Next();g.Act("extra");
            g.Need(g.R("lanterns")==2&&g.R("overtime")==1,"Extra shift did not record one lantern.");
            g.Next();g.Act("festival");g.Need(g.R("festivals")==1&&g.R("lanterns")==0,"Moon fair failed.");
        });
        ServicePair(rules,621,"ancestors",g=>{
            var person=Resident(g);person.Health=0;g.Sim.ArchiveCitizen(person);g.Next();g.Act("remember-"+person.Id);g.Next();g.Act("copy");
            g.Need(g.R("study")==3&&g.R("memories")==0&&g.N.Amount(R.Wood)==98,"Copy advanced the memorial.");
            g.Next(2);g.Need(g.R("book0")==person.Id,"Copied account lost its subject.");
        });
        ServicePair(rules,622,"circle",g=>{
            g.Sim.Terrain.Deposits.Add(new(DepositKind.Stone,g.N.Capital,4));g.Sim.WorksTestSite(B.Farm);g.Sim.WorksTestSite(B.Windmill,5);g.Sim.WorksTestSite(B.Foundry,10);
            g.Next();g.Act("school-0");g.Next();int days=g.R("days");g.Act("adjourn");
            g.Need(g.R("days")==days+3&&g.R("mask")==1,"Adjournment created a new school.");
            for(int i=1;i<=3;i++){g.Next();g.Act("school-"+i);}
            g.Next();g.Need(g.R("assemblies")==1,"Extended assembly failed.");
        });
        ServicePair(rules,623,"pact",g=>{
            var person=Resident(g);
            var herd=new WildGroup{Id=910012,Species=WildSpecies.Deer,Count=9,Capacity=12,Position=person.Position,Home=person.Position};
            g.Sim.Food.Wildlife.Insert(0,herd);g.Next();g.Act("bond-"+herd.Id);g.Next();g.Act("fieldbook");g.Next(4);
            g.Need(g.R("journals")==1&&g.R("guardians")==1&&herd.Count==9&&herd.Claim==0&&g.N.Amount(R.Wood)==98,"Guardian journal altered the herd.");
        },true);
        ServicePair(rules,624,"lift",g=>{
            var yard=g.Sim.WorksTestSite(B.Quarry);g.Next();g.Act("anchor-"+yard.Id);g.Next();g.Act("brace");
            g.Need(g.R("lift")==9&&g.N.Amount(R.Wood)==96&&g.R("flights")==0,"Counterweight generated a flight.");
            g.Next();g.Need(g.Sim.DecideSeat(0,"brace")!=null,"Anchor brace duplicated.");
        });
        ServicePair(rules,625,"clock",g=>{
            var person=Resident(g);person.Fatigue=35;g.Next(4);
            long tick=g.Sim.State.Tick;g.Act("rest");
            g.Need(g.R("moments")==0&&person.Fatigue==15&&g.Sim.State.Tick==tick,"Borrowed hour altered global time.");
            g.Next(2);g.Need(g.R("moments")==0,"Cooling period credited more moments.");
        });
        InstituteAges(rules,611,625);
    }
}
