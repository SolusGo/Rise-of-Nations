using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void FutureFollowup(Balance rules)
    {
        static Citizen Volunteer(RuralTrial g)=>g.Sim.Trials(g.N).First(ScienceWilling);
        ServicePair(rules,641,"frontier",g=>{
            var scout=Volunteer(g);scout.Position=g.N.Capital+new Point(5,0);scout.Fatigue=50;g.Next();int days=g.R("days");
            g.Act("trail");g.Need(scout.Fatigue==25&&g.R("days")==days+2&&g.R("records")==0&&g.N.Amount(R.Wood)==98,"Camp counted as arrival.");
            g.Next();scout.Position=g.N.Capital+new Point(8,0);g.Act("record");
            g.Need(g.R("camp")==0&&g.R("records")==1,"Frontier did not close.");
        });
        ServicePair(rules,642,"rights",g=>{
            g.Next();g.Act("path1");g.Next(3);int member=g.R("member");g.Act("switch");
            g.Need(g.R("member")==member&&g.R("known")==1&&g.R("study")==3&&g.R("path")==2,"Second reflection skipped.");
            g.Next(3);g.Act("leave");g.Need(g.R("known")==3&&g.R("choices")==2,"Identity choices were not voluntary.");
        });
        ServicePair(rules,643,"network",g=>{
            g.Next();g.Act("service1");int host=g.R("host");g.Next();g.Act("reroute");
            g.Need(g.R("service")==2&&g.R("host")==host&&g.R("days")==1&&g.R("power")==3,"Switch created power.");
            g.Next(3);g.Act("connect");g.Need(g.R("rerouted")==0,"Reconnect retained old switch.");
        });
        ServicePair(rules,644,"panel",g=>{
            g.Output(0);g.Next();g.Act("accept2");g.Next();g.Act("veto");
            g.Need(g.R("policy")==0&&g.R("term")==0&&g.R("dissent")==0&&g.R("orders")==1&&g.R("decisions")==1,"Suspended policy kept taking effect.");
        });
        ServicePair(rules,645,"span",g=>{
            g.Next();g.Act("deliver1");g.Next();g.Act("deliver2");g.Next();
            g.N.Production[(int)R.Wood]=g.N.Production[(int)R.Stone]=0;g.Act("assemble");g.Next();g.Act("lift");
            g.Need(g.R("build")==4&&g.Sim.State.Citizens[g.R("lift")].Fatigue==18&&g.N.Amount(R.Wood)==89,"Construction shift was free.");
            g.Next(4);g.Need(g.R("works")==1&&g.R("lift")==0,"Span completion repeated.");
        });
        ServicePair(rules,646,"collector",g=>{
            var worker=Volunteer(g);worker.Fatigue=50;g.Next();g.Act("ring");g.Next(g.R("work")+3);g.Act("warm");
            g.Need(g.R("light")==0&&worker.Fatigue==35&&g.R("dispatches")==0&&g.R("grid")==0,"Household light powered industry.");
        });
        ServicePair(rules,647,"candidate",g=>{
            g.Next();g.Act("crew");g.Next();g.Act("seal");g.Next();g.Act("fly");
            var founder=g.Sim.State.Citizens[g.R("founder")];founder.Fatigue=70;g.Next();g.Act("relief");founder.Fatigue=90;
            g.Need(g.R("founder")!=founder.Id&&g.R("flight")==4&&g.R("sealed")==1,"Relief reused the tired steward.");
            g.Next(4);g.Need(g.R("launches")==1&&g.R("relief")==0&&g.N.Amount(R.Wood)==94,"Relief manifest duplicated.");
        });
        ServicePair(rules,648,"archive",g=>{
            g.Sim.Record(HistoricalEventKind.Office,0,g.N.Leader!.Citizen,"Archivist",g.N.Capital,"Reading room");g.Build(B.School,6);
            g.Next();g.Act("index");g.Next();g.Act("mirror");g.Next();g.Act("read");var reader=g.Sim.State.Citizens[g.R("reader")];
            g.Need(reader.Fatigue==8&&g.R("read")==g.R("saved")&&g.R("copies")==1,"Reading duplicated the archive.");
            g.Next();g.Need(g.Sim.DecideSeat(0,"read")!=null,"The same volume granted repeated study.");
        });
        ServicePair(rules,649,"optics",g=>{
            g.Next();int band=g.Sim.Day%3+1;g.Act("aim"+band);g.Next();g.Act("observe");g.Next(3);g.Act("repeat");
            g.Need(g.R("verified")==g.R("catalogue")&&g.R("observations")==1&&g.N.Amount(R.Wood)==98,"A confirmation counted as a discovery.");
        });
        ServicePair(rules,650,"trust",g=>{
            g.Next();double balance=g.N.Treasury;g.Act("seal1");g.Next();g.Act("nominate");var c=g.Sim.State.Citizens[g.R("beneficiary")];
            float experience=c.Experience;g.Next(g.R("wait"));g.Act("open");
            g.Need(g.R("beneficiary")==0&&g.R("grants")==1&&g.N.Treasury==balance-1&&c.Experience==experience+3,"Escrow or named benefit incorrect.");
            g.Next(8);g.Act("seal2");g.Next();g.Act("nominate");g.Sim.State.Citizens[g.R("beneficiary")].Happiness=25;
            g.Next(g.R("wait"));g.Act("open");g.Need(g.R("grants")==1&&g.R("unclaimed")==1&&g.R("opened")==2,"Ineligible beneficiary collected.");
        });
        ServicePair(rules,651,"bench",g=>{
            g.Next();g.Act("pattern2");g.Next();g.Act("copy");g.Next();g.Act("fit");g.Next();g.Act("reinforce");
            g.Need(g.R("input")==3&&g.R("used")==2&&g.R("kits")==1&&g.R("service")==4,"Material conservation failed.");
            g.Next(4);g.Need(g.R("paired")==0,"Expired service held its option.");
        });
        ServicePair(rules,652,"fleet",g=>{
            g.Next();g.Act("rotate");g.Next();g.Need(g.Sim.DecideSeat(0,"make")!=null,"Rotation changed mid-shift.");
            g.Next();g.Need(g.R("wear")==4&&g.R("cargo")==3&&g.R("output")==1&&g.R("rest")==0,"Resting unit produced output.");
            g.Next();g.Need(g.R("wear")==6&&g.R("output")==2,"Rested unit never returned.");
        });
        ServicePair(rules,653,"mandate",g=>{
            var hut=g.Build(B.House,17);var keeper=Volunteer(g);keeper.Position=hut.Position;
            g.Next();g.Act("station");g.Next();g.Act("depot");g.Next(2);
            g.Need(g.R("run")==2&&g.R("local")==0&&keeper.Fatigue==10&&g.N.Amount(R.Wood)==99,"Depot bypassed self-government.");
            g.Next();g.Need(g.R("run")==0,"Empty depot counted as supplied.");
        });
        ServicePair(rules,654,"custody",g=>{
            g.Sim.Record(HistoricalEventKind.Technology,0,g.N.Leader!.Citizen,"Public history",g.N.Capital,"Catalogue");
            g.Next();g.Act("record");g.Next();g.Act("reserve");g.Next();
            var (pact,error)=g.Sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
            g.Need(pact!=null&&g.Sim.AnswerTreaty(1,pact.Id,true)==null,error??"Pact failed.");
            g.Act("joint");g.Next();g.Act("publish");g.Need(g.R("published")==0,"Publication paid trust in advance.");
            g.Next(5);g.Need(g.R("published")==1&&g.R("report")==0&&g.R("agreements")==1&&g.N.Amount(R.Wood)==97&&
                g.Sim.State.Relations["1/0"].Memory!.Changes.Any(c=>c.Event=="Joint stewardship catalogue"),"Joint publication missing.");
        });
        ServicePair(rules,655,"assembly",g=>{
            var witness=Volunteer(g);witness.Happiness=54;g.S.Trust=90;g.S.Legitimacy=g.N.Ministry.Approval=100;g.Next();g.Act("trial1");g.Next();g.Act("minority");
            g.Need(g.R("good")==0&&witness.Happiness==62&&g.R("trial")==4,"Witness extended the legal deadline.");
            g.Next(4);g.Need(g.R("transitions")==1&&g.R("minority")==0,"Transition did not close.");
        });
        InstituteAges(rules,641,655);
    }
}
