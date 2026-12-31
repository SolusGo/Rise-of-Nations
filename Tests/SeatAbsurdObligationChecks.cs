namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CheckAbsurdObligation(Balance rules,Simulation sim)
    {
        var g=new RuralTrial(sim);
        if(g.S.Acted>=sim.Day)g.Next();
        static Citizen Person(RuralTrial t,string key)=>t.Sim.State.Citizens[t.R(key)];
        switch(g.S.Number)
        {
            case 751:
                CivicReplay(rules,g,"stamp",x=>x.Need(x.R("forms")==1 && x.R("permits")==1 && x.Sim.DecideSeat(0,"issue1")!=null,"Missing permit attachments."),
                    fail:x=>{x.Next();x.Act("form");x.Next();});break;
            case 752:
                float mood=Person(g,"remedied").Happiness;
                CivicReplay(rules,g,"appeal",x=>x.Need(Person(x,"remedied").Happiness==Math.Min(100,mood+3) && x.R("settled")==1,"Remedy repeated."));break;
            case 753:
                g.Act("link");g.Next(Math.Max(1,g.R("quiet")));g.Act("post");g.Next();
                int quiet=g.R("quiet");
                CivicReplay(rules,g,"reply",x=>x.Need(x.R("quiet")==quiet && x.R("letters")==2,"Postal consultation window."),
                    fail:x=>{x.Sim.State.Buildings[x.R("pledgeA")].Health=0;x.Next();});break;
            case 754:
                CivicReplay(rules,g,"picnic",x=>x.Need(x.R("links")==1 && Person(x,"newA").Fatigue==0 && Person(x,"newB").Fatigue==0,"Reunion duplicated a link."));break;
            case 755:
                CivicReplay(rules,g,"inspect",x=>x.Need(x.R("wins")==1 && x.S.Relations[(int)PoliticalInterest.Regional]>0,"District inspection."),
                    fail:x=>{x.Sim.State.Buildings[x.R("pledgeC")].Health=0;x.Next();});break;
            case 756:
                g.Act("appoint1");g.Next();var capital=g.N.Capital;
                CivicReplay(rules,g,"dispatch",x=>x.Need(x.N.Capital==capital && x.R("seat1")!=x.R("seat2"),"Capital relocated."),
                    fail:x=>{x.Next();x.Act("release1");x.Next();});break;
            case 757:
                CivicReplay(rules,g,"brief",x=>{x.Need(x.R("ready")==1 && x.R("left")==2,"Handover briefing.");x.Next(2);
                    x.Need(x.R("misses")==1 && x.R("rotations")==3,"Deadline or transfer cost changed.");});break;
            case 758:
                CivicReplay(rules,g,"waymarks",x=>x.Need(x.R("certified")==1 && x.R("chain")==3 && x.S.Relations[(int)PoliticalInterest.Regional]>0,"Road continuity."),
                    fail:x=>{x.Sim.State.Buildings[x.R("start")].Health=0;x.Next();});break;
            case 759:
                CivicReplay(rules,g,"audit",x=>x.Need(x.R("celebrations")==1 && x.R("today")<=40 && x.R("mode")==1,"Cap check."),
                    fail:x=>{x.Next();x.Act("mode");x.Next();});break;
            case 760:
                float previous=Person(g,"last").Wealth;
                CivicReplay(rules,g,"apology",x=>x.Need(x.R("wait")==4 && x.R("served")==2 && Person(x,"last").Wealth==previous+2,"Waiting-time settlement."));break;
            case 761:
                float helper=Person(g,"assisted").Wealth;
                CivicReplay(rules,g,"repay",x=>x.Need(x.R("favours")==1 && Person(x,"assisted").Wealth==helper+1,"Volunteer reward."));break;
            case 762:
                float xp=Person(g,"runner").Experience;
                CivicReplay(rules,g,"interview",x=>x.Need(x.R("wins")==1 && Person(x,"runner").Experience==Math.Min(100,xp+1),"Interview awarded an extra win."));break;
            case 763:
                CivicReplay(rules,g,"graduate",x=>x.Need(x.R("lessons")==3 && x.R("lesson")==5,"Graduation eligibility."),
                    fail:x=>{x.Sim.State.Buildings[x.R("pledgeA")].Health=0;x.Next();});break;
            case 764:
                int pressure=g.R("pressure");
                CivicReplay(rules,g,"assurance",x=>x.Need(x.R("claims")==0 && x.R("pressure")==pressure && x.R("waves")==1,"Retroactive pressure change."),
                    fail:x=>{x.N.MealCoverage=.2f;x.Next();});break;
            case 765:
                int odd=g.R("oddity");
                CivicReplay(rules,g,"register",x=>x.Need(x.R("wrong")==0 && x.R("normal")==1 && x.R("unexplained")==1 && x.R("days")==3 && x.R("oddity")==odd,
                    "The explanation interrupted the calendar."));break;
        }
    }
}
