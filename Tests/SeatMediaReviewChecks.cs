using H=Sovereign.Core.HistoricalEventKind;
using R=Sovereign.Core.Resource;
using F=Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void ServicePair(Balance rules,int number,string opening,Action<RuralTrial> branch,bool food=false)
    {
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==number).Key,Traits=[]};
        var g=new RuralTrial(New(rules,42,profiles,new WorldSettings(Diplomacy:number is 432 or 463 or 630 or 654,Food:food?new FoodSettings():null)));
        g.N.SetTreasury(500);g.N.Stock[(int)R.Wood]=100;
        if(!food)g.N.Stock[(int)R.Food]=145;
        foreach(var c in g.Sim.Trials(g.N)){c.Happiness=80;c.Health=100;c.Hunger=0;c.Fatigue=0;}
        if(number is 426 or 430 or 431 or 432 or 440)
        {
            g.Sim.Record(H.Fiscal,0,0,"Fiscal request",g.N.Capital,"First account");
            g.Sim.Record(H.Fiscal,0,0,"Fiscal review",g.N.Capital,"Second account");
            g.Sim.Record(H.Technology,0,g.N.Leader!.Citizen,"Research",g.N.Capital,"Field study");
        }
        g.First(opening);var replay=new RuralTrial(Load(rules,g.Sim.Save()));
        branch(g);branch(replay);
        static IEnumerable<(int,float,float,float,float)> People(RuralTrial t)=>t.Sim.State.Citizens.Values.Where(c=>c.Nation==0).Select(c=>(c.Id,c.Hunger,c.Happiness,c.Fatigue,c.Wealth));
        g.Need(g.S.Accounts.SequenceEqual(replay.S.Accounts)&&g.S.Log.SequenceEqual(replay.S.Log)&&g.N.Treasury==replay.N.Treasury&&
            g.N.Stock.SequenceEqual(replay.N.Stock)&&People(g).SequenceEqual(People(replay)),"Service branch diverged on reload.");
    }

    private static void MediaFollowup(Balance rules)
    {
        ServicePair(rules,426,"press",g=>{
            g.Next();g.Act("lead");g.Next();g.Act("issue");g.Next();g.Act("letters");
            g.Need(g.R("debate")==0&&g.R("errors")==0&&g.R("verified")==0&&g.R("letters")==1,"Readers’ response altered verification.");
        });
        ServicePair(rules,427,"schedule",g=>{
            g.Next();g.Act("sign");g.Next();g.Act("show2");var person=g.Sim.State.Citizens[g.R("creator")];
            float funds=person.Wealth;g.Next();g.Act("residual");
            g.Need(Math.Abs(person.Wealth-funds-2)<.001&&g.R("streams")==1&&g.R("slot")==2&&g.R("booked")==2,"Repeat airing consumed a slot.");
        });
        ServicePair(rules,428,"charter",g=>{
            g.Next();g.Act("arts");g.Next();g.Act("arts");g.Next();g.Act("news");g.Next();g.Act("hearing");
            g.Need(g.R("hours")==0&&g.R("bias")==0&&g.R("balanced")==0,"A hearing counted as a balanced cycle.");
        });
        ServicePair(rules,429,"licence",g=>{
            g.Next();g.Act("mast");var town=g.Sim.HealthTestTown();g.Next();g.Act("portable");g.Next();
            g.Need(g.R("relayTown")==town.Id&&g.R("regions")==2&&g.N.Amount(R.Wood)==97,"No directional link.");
            g.Next(8);g.Need(g.R("regions")==1,"Relay survived expiry.");
        });
        ServicePair(rules,430,"desk",g=>{
            g.Next();g.Act("case");g.Next();g.Act("respond");g.Next();g.Act("findings");
            g.Need(g.R("replies")==1&&g.R("confirmed")==0&&g.R("withdrawn")==1,"Reply substituted for corroboration.");
        });
        ServicePair(rules,431,"film",g=>{
            g.Next();g.Act("shoot");g.Next();int days=g.R("edit");g.Act("editor");g.Need(g.R("edit")==days-1,"Editing time unchanged.");
            g.Next(days);g.Act("screen");g.Need(g.R("films")==1,"Film never screened.");
        });
        ServicePair(rules,432,"agency",g=>{
            var (pact,error)=g.Sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
            g.Need(pact!=null&&g.Sim.AnswerTreaty(1,pact.Id,true)==null,error??"No partnership.");
            var partner=g.Sim.State.Nations[1];partner.SetTreasury(80);g.Sim.Attitude(1,0).Trust=75;
            g.Next();g.Act("offer");g.Next();var before=g.N.Treasury;g.Act("courtesy");
            g.Need(partner.Treasury==80&&g.N.Treasury==before&&g.R("sales")==0&&g.R("gifts")==1&&g.Sim.Attitude(1,0).Trust>75,"Courtesy wire charged the buyer.");
        });
        ServicePair(rules,433,"forum",g=>{
            g.Next();g.Act("thread2");g.Next();g.Act("chair");g.Next(2);
            g.Need(g.R("debates")==1&&g.R("heat")==2&&g.R("chaired")==2,"Chair did not intervene.");
        });
        ServicePair(rules,434,"host",g=>{
            g.Next();g.Act("interview2");g.Next();g.Act("preview");g.Next();g.Act("air");
            g.Need(g.R("previews")==1&&g.R("culture")==1,"Preview failed.");
        });
        ServicePair(rules,435,"paper",g=>{
            var person=g.Sim.Trials(g.N).First(c=>ScienceWilling(c));person.Wealth=100;g.Next();g.Act("sponsor");g.Next();g.Act("buyout");
            g.Need(g.R("control")==1&&person.Wealth==98&&g.R("reserve")==9,"Subscriber costs did not settle.");
        });
        ServicePair(rules,436,"rights",g=>{
            g.Next();g.Act("contract");g.Next();int days=g.R("rights");g.Act("duel");
            g.Need(g.R("events")==1&&g.R("rights")==days-1&&g.R("subscribers")>=12&&g.R("player")==0,"Paired exhibition failed.");
        });
        ServicePair(rules,437,"class",g=>{
            g.Next();g.Act("route");g.Next();g.Act("teach");g.Next();g.Act("workshop");
            g.Need(g.R("study")>=4&&g.R("lessons")==1&&g.R("stock")==1,"Workshop duplicated a lesson.");
        });
        ServicePair(rules,438,"local",g=>{
            g.Next();g.Act("post");g.Next();int turn=g.R("rotation");g.Act("byline");
            g.Need(g.R("rotation")==turn+1&&g.R("columns")==1&&g.R("byline")>0,"Local column failed.");
        });
        ServicePair(rules,439,"office",g=>{
            g.Next();g.Act("prepare");g.Next();g.S.Census.Hungry=1;g.Act("warn");
            var resident=g.Sim.Trials(g.N).First(c=>CareReceiver(g.N,c));resident.Hunger=20;g.Next();float stock=g.N.Amount(R.Food);g.Act("outreach");
            g.Need(g.R("ready")==1&&g.R("advisories")==1&&g.N.Amount(R.Food)<stock&&resident.Hunger<20,"Outreach missed its household.");
        });
        ServicePair(rules,440,"chronicle",g=>{
            g.Next();g.Act("recent");g.Next();g.Act("compare");g.Next();g.Act("volume");g.Next();g.Act("exhibit");g.Next();
            g.Need(g.R("readers")>=2&&g.N.Amount(R.Wood)==98&&g.Sim.DecideSeat(0,"exhibit")!=null,"Exhibit duplicated a volume.");
        });
        InstituteAges(rules,426,440);
    }

    private static void RestaurantFollowup(Balance rules)
    {
        ServicePair(rules,441,"chef",g=>{
            int pantry=g.Sim.FoodStoreNear(0,g.N.Capital);
            for(int k=0;k<3;k++){g.Next();g.Act("lesson");}
            g.Next();g.Act("apprentice");var student=g.R("apprentice");
            g.Sim.PutFood(0,pantry,F.Nuts,8);
            for(int k=0;k<4;k++){g.Next();g.Act("menu1");}
            g.Need(g.R("practice")==2&&g.R("reviews")==1&&g.R("requested")==2,"No supervised review.");
            g.Next();var stock=g.Sim.FoodStock(0,pantry,F.Nuts);var gold=g.N.Treasury;g.Act("reply");
            g.Need(g.R("served")==4&&g.R("reviews")==1&&g.N.Treasury==gold&&g.Sim.FoodStock(0,pantry,F.Nuts)==stock-1,"Paid service credited for a reply.");
            g.Sim.State.Citizens[g.R("chef")].Happiness=10;g.Next();g.Act("promote");
            g.Need(g.R("chef")==student&&g.R("skill")==2&&g.R("apprentice")==0,"Chef succession failed.");
        },true);
        InstituteAges(rules,441,441);
    }
}
