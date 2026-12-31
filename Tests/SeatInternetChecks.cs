using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

internal static class SeatInternetChecks
{
    public static void Run(Balance rules)=>Simulation.CheckInternet(rules);
}

public sealed partial class Simulation
{
    internal static void CheckInternet(Balance rules)
    {
        static void Miss(RuralTrial g)
        {
            g.Deadline();g.Warning();g.Act("review");g.Warning(false);g.Next();
        }
        static Settlement Outpost(RuralTrial g)
        {
            var state=g.Sim.State;
            var outpost=new Settlement{Id=state.NextSettlementId++,Nation=0,Name="Willow",Center=g.N.Capital+new Point(56,0),
                Residents=7,CapitalAccess=false};
            state.Settlements.Add(outpost.Id,outpost);return outpost;
        }
        static void Event(RuralTrial g,string title)=>g.Sim.Record(HistoricalEventKind.Technology,0,3,title,g.N.Capital,"Discovery");
        static void Respond(RuralTrial g,string id)
        {
            if(g.S.Acted==g.Sim.Day)g.Next();
            int prior=g.R("responses");
            g.Act(id);g.Need(g.R("responses")==prior+1 && g.R("replyDue")==0,id+" did not close the opportunity.");
            g.Next();g.Need(g.Sim.DecideSeat(0,id)!=null,id+" repeated.");
        }
        RuralReplay(rules,696,"jokes",g=>{
            Event(g,"Weather charts");g.Next();g.First("story");Miss(g);g.First("story");g.Next();g.Act("post");
            Event(g,"Measuring rods");g.Next();g.First("story");g.Next();g.Act("angle");g.Next();g.Act("post");
            g.Need(g.R("hits")==2&&g.R("last")==3,"The topical joke failed to follow domestic events.");
            Respond(g,"annotate");
        });
        RuralReplay(rules,697,"forum",g=>{
            g.Next();g.Act("debate");Miss(g);g.Act("debate");g.Next();g.Act("moderate");g.Next();g.Act("vote0");
            g.Need(g.R("motions")==1&&g.S.Relations[0]>0&&g.S.Relations[1]<0,"Forum vote did not change public priorities.");
            Respond(g,"minority");
        });
        RuralReplay(rules,698,"schedule",g=>{
            g.Next();g.Act("cadence3");Miss(g);int loyalty=g.R("loyalty");
            g.Act("cadence5");g.Next(2);g.Need(g.Sim.DecideSeat(0,"publish")!=null,"The calendar allowed an early feature.");
            g.Next(2);g.Act("publish");g.Need(g.R("editions")==1&&g.R("loyalty")==loyalty+6,"Publication lost loyalty.");
            g.Next();g.Need(g.R("fatigue")==0,"The creator did not rest.");
            Respond(g,"reprint");
        });
        RuralReplay(rules,699,"reel",g=>{
            g.Next();g.Act("film1");Miss(g);g.Act("film2");float before=g.N.Amount(Resource.Wood);
            for(int i=0;i<3;i++){g.Next();g.Act("take");}
            g.Next();g.Act("premiere");g.Need(g.R("viewers") is >=34 and <=93&&g.R("releases")==1&&g.N.Amount(Resource.Wood)==before-3,
                "The film ignored its materials or audience range.");
            Respond(g,"showing");
        });
        RuralReplay(rules,700,"fandom",g=>{
            g.Next();g.Act("work1");Miss(g);g.Act("work2");g.Next();g.First("host");g.Next(2);g.Act("gather");
            g.Need(g.R("conventions")==1&&g.R("works")==2,"Missing fan community.");
            Respond(g,"signing");
        });
        RuralReplay(rules,701,"market",g=>{
            var market=g.Build(B.Marketplace);foreach(var c in g.Sim.Trials(g.N))c.Wealth=6;
            g.Next();g.Act("list"+market.Id);Miss(g);g.Act("list"+market.Id);g.Next();g.Act("verify");g.Next();
            var seller=g.Sim.State.Citizens[g.R("seller")];var buyer=g.Sim.Trials(g.N).First(c=>c!=seller);
            g.Act("sale"+buyer.Id);g.Need(seller.Wealth==7&&buyer.Wealth==5&&g.R("rating")>=48&&g.R("sales")==1,"Bad settlement of personal sale.");
            Respond(g,"guarantee");
        });
        RuralReplay(rules,702,"reviews",g=>{
            g.Next();g.First("assess");Miss(g);g.First("assess");g.Next();g.First("ask");g.Next();
            g.Need(g.Sim.DecideSeat(0,"ask"+g.R("first"))!=null,"One resident filed both reviews.");
            g.First("ask");g.Next();g.Act("report");g.Need(g.R("reports")==1&&g.R("stars") is >=1 and <=5,"Missing public review.");
            Respond(g,"reply");
        });
        RuralReplay(rules,703,"archive",g=>{
            Event(g,"Town plan");g.Next();g.First("entry");Miss(g);g.First("entry");g.Next(2);g.First("edit");g.Next();g.Act("publish");
            g.Need(g.R("pages")==1&&g.R("writer")!=g.R("editor"),"Unverified archive entry.");
            Respond(g,"proofs");
        });
        RuralReplay(rules,704,"stream",g=>{
            g.Next();g.Act("slot3");g.N.MealCoverage=.4f;Miss(g);g.N.MealCoverage=1;
            g.Act("slot3");g.Next();g.Act("guest");g.Next();g.Act("ask");g.Next();
            g.Need(g.R("broadcasts")==1&&g.R("audience")>=g.R("need"),"Live event ignored its participants.");
            Respond(g,"questions");
        });
        RuralReplay(rules,705,"network",g=>{
            var district=Outpost(g);g.Next();g.Act("link"+district.Id);g.Next();g.Act("circle2");Miss(g);
            float before=district.Loyalty;g.Act("link"+district.Id);g.Next();g.Act("circle1");g.Next();g.Act("courier");g.Deadline();
            g.Need(g.R("links")==1&&district.Loyalty==before+5&&g.S.Relations[0]==3,"The courier link did not help the remote town.");
            Respond(g,"post");
        });
        RuralReplay(rules,706,"cafe",g=>{
            var school=g.Build(B.School);g.Next();g.Act("fit"+school.Id);g.Next();g.Act("meet");Miss(g);
            g.Act("meet");g.Next(2);g.Act("play");
            g.Need(g.R("matches")==1&&(g.R("winner")==g.R("first")||g.R("winner")==g.R("second")),"Unknown puzzle winner.");
            Respond(g,"runner-up");
        });
        RuralReplay(rules,707,"canvas",g=>{
            g.Next();g.Act("piece1");Miss(g);double funds=g.N.Treasury;g.Act("piece2");
            var actor=g.Sim.State.Citizens[g.R("artist")];g.Next(3);g.Act("show2");
            g.Need(g.N.Treasury==funds-2&&actor.Wealth>=4&&g.R("shown")==2&&g.S.Relations[2]==5,"The exhibition lost its artist or scholarly benefit.");
            Respond(g,"print");
        });
        RuralReplay(rules,708,"rules",g=>{
            g.Next();g.Act("case1");g.Next();g.Act("hear1");g.Next();g.Act("hear2");g.Next();g.Act("rule2");g.Warning();
            g.Next();g.Act("review");g.Warning(false);g.Next();g.Act("case2");g.Next();g.Act("hear2");g.Next();g.Act("hear1");g.Next();g.Act("rule2");
            g.Need(g.R("resolved")==2&&g.R("rulings")==1,"A contradictory decision counted as a successful ruling.");
            Respond(g,"mediate");
        });
        RuralReplay(rules,709,"club",g=>{
            foreach(var c in g.Sim.Trials(g.N)){c.Wealth=7;c.Happiness=70;}
            g.Next();g.First("join");Miss(g);g.First("join");var person=g.Sim.State.Citizens[g.R("member")];double treasury=g.N.Treasury;
            g.Next();g.Act("prepare");g.Deadline();
            g.Need(g.R("renewals")==1&&person.Wealth==6&&g.N.Treasury==treasury+1,"Membership paid without a reciprocal exchange.");
            Respond(g,"rebate");
            g.Act("leave");g.Next(8);g.Need(person.Wealth==7&&g.R("due")==0,"Cancelled subscription renewed.");
        });
        RuralReplay(rules,710,"bureau",g=>{
            g.Next();g.First("face");g.Next();g.First("host");Miss(g);g.First("host");g.Next();g.Act("disclose");g.Deadline();
            g.Need(g.R("campaigns")==1&&g.R("face")==g.R("last"),"Sponsor disclosure failed.");
            Respond(g,"disclosure");
        });
        RuralReplay(rules,711,"league",g=>{
            var district=Outpost(g);g.Next();g.Act("invite"+district.Id);Miss(g);
            g.Act("invite"+district.Id);g.Next();g.Act("event3");g.Deadline();
            g.Need(g.R("events")==4&&g.R("winner")>0&&g.R("challenges")==1,"Challenge did not award a real district.");
            Respond(g,"cup");
        });
        RuralReplay(rules,712,"engine",g=>{
            g.Next();g.Act("season");for(int i=0;i<3;i++){g.Next();g.Act("feature0");}Miss(g);
            g.Act("season");for(int i=0;i<3;i++){g.Next();g.Act("feature"+i);}g.Deadline();
            g.Need(g.R("topics")==7&&g.R("cycles")==1&&g.R("reach")>=9,"Diversity was not rewarded.");
            Respond(g,"airtime");
        });
        RuralReplay(rules,713,"commons",g=>{
            g.Next();g.Act("project1");Miss(g);g.Act("project2");g.Next(3);
            g.Need(g.Sim.DecideSeat(0,"release")!=null,"Published without peer review.");
            g.Act("check");g.Next();g.Act("release");g.Need(g.R("library")==2&&g.R("releases")==1,"Unrecorded public release.");
            Respond(g,"release-notes");
        });
        RuralReplay(rules,714,"campus",g=>{
            g.Next();g.First("pupil");Miss(g);g.First("pupil");var student=g.Sim.State.Citizens[g.R("student")];float start=student.Experience;
            g.Next(3);g.Act("submit");g.Next();g.Act("certify");
            g.Need(student.Experience==start+2&&g.R("graduates")==1,"No verified graduate.");
            Respond(g,"bursary");
        });
        RuralReplay(rules,715,"server",g=>{
            g.Next();g.Act("channel1");Miss(g);g.Act("channel2");g.Next();g.Act("elect");g.Next();g.First("pledge");g.Next();g.First("pledge");
            g.Next(2);g.Act("finish");g.Need(g.R("votes")>=2&&g.R("channels")==2&&g.S.Relations[1]==3,"The channel vote or project had no result.");
            Respond(g,"confidence");
        });
    }
}
