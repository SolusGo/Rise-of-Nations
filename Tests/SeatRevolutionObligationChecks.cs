namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CivicReplay(Balance rules,RuralTrial g,string id,Action<RuralTrial> check,Action<RuralTrial>? before=null,
        Action<RuralTrial>? fail=null,bool automatic=false)
    {
        const string due="pledgeDays",counter="pledgeKept";
        if(g.S.Acted>=g.Sim.Day)g.Next();
        var pick=g.Sim.SeatOptions(0).Choices.Single(x=>x.Id==id);
        double cash=g.N.Treasury;
        if(automatic)ScholarshipTrial.Delegate(g,id);else g.Act(id);
        int days=g.R(due);
        g.Need(days>0 && g.N.Treasury==cash-pick.Gold && g.Sim.DecideSeat(0,id)!=null && g.N.Treasury==cash-pick.Gold,
            "Invalid quote, term or double debit "+id);
        g.S.Set(due,16);bool rejected=false;
        try{g.Validate();}catch(InvalidDataException){rejected=true;}
        g.Need(rejected,"Invalid term accepted "+id);g.S.Set(due,days);g.Validate();
        var file=g.Sim.Save();
        var copy=new RuralTrial(Load(rules,file));
        if(fail!=null)
        {
            var branch=new RuralTrial(Load(rules,file));fail(branch);
            branch.Need(branch.R(counter)==0 && branch.R(due)==0 && branch.R("pledgeBroken")==1,"Interrupted work received credit "+id);
        }
        foreach(var trial in new[]{g,copy})
        {
            before?.Invoke(trial);trial.Next(days);
            trial.Need(trial.R(counter)==1 && trial.R(due)==0,"No settlement "+id+" · "+trial.S.Log.Last().Text);
            check(trial);
        }
        g.Need(g.S.Accounts.SequenceEqual(copy.S.Accounts) && g.S.Log.SequenceEqual(copy.S.Log) &&
            g.S.Trust==copy.S.Trust && g.S.Legitimacy==copy.S.Legitimacy && g.S.Relations.SequenceEqual(copy.S.Relations) &&
            g.N.Treasury==copy.N.Treasury && g.N.Stock.SequenceEqual(copy.N.Stock) &&
            g.Sim.State.Citizens.Values.Select(x=>(x.Id,x.Wealth,x.Happiness,x.Fatigue,x.Experience)).SequenceEqual(copy.Sim.State.Citizens.Values.Select(x=>(x.Id,x.Wealth,x.Happiness,x.Fatigue,x.Experience))),
            "Mid-review outcomes diverged on reload · "+id);
    }

    private static void ReliefPreparations(Balance rules)
    {
        foreach(int age in new[]{0,1,5,9,11,14})
        {
            var g=new RuralTrial(RuralStart(rules,554,age:age));
            g.N.MealCoverage=1;
            foreach(var c in g.Sim.Trials(g.N)){c.Happiness=80;c.Health=100;c.Hunger=0;}
            g.Act("relief");g.Next();float wood=g.N.Amount(Resource.Wood);
            CivicReplay(rules,g,"readiness",x=>
            {
                x.Need(x.R("readiness")==12 && x.N.Amount(Resource.Wood)==wood-1 && x.R("liberations")==0,"Unfounded liberation or missing materials.");
                var town=x.Sim.State.Settlements.Values.First(s=>s.Nation==0);
                town.OccupyingNation=1;town.OccupationDays=4;town.Residents=5;
                x.Act("district"+town.Id);x.Next();
                float before=x.N.Amount(Resource.Food);x.Act("supply");
                x.Need(x.N.Amount(Resource.Food)==before-2 && x.R("readiness")==0,"Relief readiness was not spent exactly once.");
            },fail:x=>{x.N.MealCoverage=.4f;x.Next();},automatic:age==5);
        }
    }
}
