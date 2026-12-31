namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CheckExperimentObligation(Balance rules,Simulation game)
    {
        var g=new RuralTrial(game);
        if(g.S.Acted>=game.Day)g.Next();
        switch(g.S.Number)
        {
            case 737:
                int time=g.R("active");
                CivicReplay(rules,g,"apprentice",x=>x.Need(x.R("active")==time && x.R("revivals")==2,"Apprentice extension."));
                foreach(int age in new[]{1,5,8,11,14})
                {
                    var m=new CulturalTrial(rules).Start(737,age);
                    CulturalTrial.Play(m,"archive","craft");
                    CivicReplay(rules,m,"apprentice",x=>x.Need(x.R("active")==3 && x.R("past")==age-1,"Historical practice mismatch."));
                }
                break;
            case 738:
                g.Act("ground");g.Next();int deadline=g.R("due");
                CivicReplay(rules,g,"estimate",x=>x.Need(x.R("due")==deadline+3 && x.R("stages")==1,"Estimator deadline."),
                    fail:x=>{x.Next();x.Act("swap");x.Next();});
                break;
            case 739:
                CivicReplay(rules,g,"amnesty",x=>x.Need(x.R("backlog")==0 && x.R("settled")==1,"Late petition duplicated."));break;
            case 740:
                int result=g.R("result");
                CivicReplay(rules,g,"replicate",x=>x.Need(x.R("result")==result && x.R("findings")==1 &&
                    x.S.Relations[(int)(result==3?PoliticalInterest.Industry:PoliticalInterest.Scholarship)]>0,"Result changed during review."));break;
            case 741:
                CivicReplay(rules,g,"publish",x=>x.Need(x.R("active")==5 && x.R("minutes")==1,"Minutes benefit."),
                    fail:x=>{x.Sim.State.Citizens[x.R("clerk")].Happiness=5;x.Next();});break;
            case 742:
                g.Act("feed");g.Next();float food=g.N.Amount(Resource.Food);int care=g.R("care");
                CivicReplay(rules,g,"groom",x=>x.Need(x.R("care")==care && x.N.Amount(Resource.Food)==food-1 && x.R("ceremonies")==1,"Court inspection."));break;
            case 743:
                CivicReplay(rules,g,"receipt",x=>x.Need(x.R("delivered")==2 && x.R("count")==0 &&
                    x.S.Relations[(int)PoliticalInterest.Scholarship]>0,"Priority recredited."));break;
            case 744:
                CivicReplay(rules,g,"deputy",x=>x.Need(x.R("rest")==0 && x.R("tours")==2,"Deputy tour credit."));break;
            case 745:
                int rolls=g.R("throws");
                CivicReplay(rules,g,"share",x=>x.Need(x.R("throws")==rolls && (x.R("accepted")>=4?x.R("active")==2:x.R("tokens")>=1),"Unpaid draw."));break;
            case 746:
                CivicReplay(rules,g,"counter",x=>x.Need(x.R("reversals")==1 && x.R("active")==5,"Inverted dividend."),
                    fail:x=>{x.N.MealCoverage=.4f;x.Next();});break;
            case 747:
                CivicReplay(rules,g,"overlap",x=>x.Need(x.R("rotations")==3 && x.Sim.State.Citizens[x.R("dawn")].Fatigue==0,"Overlapping shifts."),
                    fail:x=>{x.Sim.State.Citizens[x.R("dusk")].Fatigue=75;x.Next();});break;
            case 748:
                g.Act("menu");g.Next();g.Act("supply");g.Next();int covers=g.R("covers");
                CivicReplay(rules,g,"sitting",x=>x.Need(x.R("covers")==covers+16 && x.R("kitchen")==0,"Double counted service."),
                    fail:x=>{x.N.MealCoverage=.4f;x.Next();});break;
            case 749:
                CivicReplay(rules,g,"sample",x=>x.Need(x.R("reports")==1 && x.R("length")==2,"Poll recredited."),
                    fail:x=>{foreach(var person in x.Sim.Trials(x.N))person.Happiness=60;x.Next(2);});break;
            case 750:
                CivicReplay(rules,g,"continuity",x=>x.Need(x.R("votes")==1 && x.R("active")==4,"Service continuity."));break;
        }
    }
}
