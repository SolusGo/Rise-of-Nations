namespace Sovereign.Core;

internal static class SeatStandardChecks
{
    public static void Run(Balance rules)=>Simulation.CheckRoyalStandard(rules);
}

public sealed partial class Simulation
{
    internal static void CheckRoyalStandard(Balance rules)
    {
        RuralTrial Start(int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,11,age:age));
            foreach(var c in g.Sim.Trials(g.N))c.Happiness=80;
            g.S.Legitimacy=60;g.S.Trust=65;
            return g;
        }
        static Citizen Ruler(RuralTrial g)=>g.Sim.State.Citizens[g.N.Leader!.Citizen];
        static void Play(RuralTrial g,params string[] steps)
        {foreach(var id in steps){g.Act(id);g.Next();}}
        static void Reject(RuralTrial g,string id)
        {
            string before=g.Sim.Save();
            g.Need(g.Sim.DecideSeat(0,id)!=null&&before==g.Sim.Save(),"Rejected action affected the guard · "+id);
        }
        // Exercise the real participant map and battle-closing path. Set the
        // casualty counts explicitly so the two armies always get known verdicts.
        static Engagement Engage(RuralTrial g,bool win,bool personally=true)
        {
            var sim=g.Sim;
            var who=personally?Ruler(g):sim.Trials(g.N).First(c=>c.Id!=Ruler(g).Id);
            var foe=sim.State.Citizens[sim.State.Nations[1].Leader!.Citizen];
            who.Unit=foe.Unit=UnitKind.Infantry;
            sim.RecordCombat(0,who,who.Position,1,who.Position+new Point(1,1),foe,false);
            var battle=sim.State.ActiveBattles.Values.Single();
            battle.First.Engaged=battle.Second.Engaged=5;
            (win?battle.Second:battle.First).MilitaryLosses=4;
            sim.State.Tick+=sim.BattleGap+1;
            sim.CloseBattles();
            g.Need(sim.State.Battles.ContainsKey(battle.Id)&&battle.ServiceHits==null,"The fight did not close normally.");
            g.Validate();
            return battle;
        }
        foreach(var (age,stage) in new[]{(1,0),(5,1),(8,2),(11,3),(14,4),(0,2)})
        {
            var g=Start(age);Play(g,"infirmary");
            var staff=g.Sim.State.Citizens[g.R("campSurgeon")];
            var king=Ruler(g);king.Unit=UnitKind.Infantry;king.Health=15;king.Position=staff.Position;
            int food=6-stage;
            g.N.Stock[(int)Resource.Food]=food-1;Reject(g,"dressings");
            g.N.Stock[(int)Resource.Food]=food;
            Play(g,"dressings");Reject(g,"dressings");
            king.Position=staff.Position+new Point(15,0);Reject(g,"aidGuard");king.Position=staff.Position;
            Play(g,"aidGuard");Reject(g,"aidGuard");
            g.Need(king.Health==Math.Min(25+stage*3,rules.Units[UnitKind.Infantry].Health)&&g.N.Stock[(int)Resource.Food]==0&&g.R("dressingsUsed")==1,
                "Dressing cost, range, cap or treatment incorrect.");
            Play(g,"banner");
            var indirect=Engage(g,true,false);
            g.Sim.Record(HistoricalEventKind.MilitaryService,0,king.Id,king.PersonalName,king.Position,"Released from captivity",indirect.Id);
            Reject(g,"triumph");
            var dispatch=Engage(g,true);
            g.Need(g.R("dispatch")==dispatch.Id,"Direct service went unrecorded.");
            for(int i=0;i<260;i++)g.Sim.Record(HistoricalEventKind.Honour,0,staff.Id,staff.PersonalName,staff.Position,"Roll call");
            g=new(Load(rules,g.Sim.Save()));
            int before=g.S.Legitimacy;Play(g,"triumph");Reject(g,"triumph");
            g.Need(g.S.Legitimacy==before+7+stage&&g.R("victories")==1,"Lost a sealed victory or credited it twice.");
            before=g.S.Legitimacy;
            var defeat=Engage(g,false);int deadline=g.R("inquestDue");
            g.Need(g.R("inquest")==defeat.Id&&g.S.Legitimacy==before-9&&deadline==g.Sim.Day+5-stage/2&&
                g.Sim.NationalBulletins().Any(p=>p.Title=="Field inquiry"&&p.Deadline==deadline),"Personal defeat was not presented.");
            var copy=new RuralTrial(Load(rules,g.Sim.Save()));
            g.Next(deadline-g.Sim.Day);g.Act("inquiry");g.Warning(false);
            g.Need(g.R("honours")==0&&g.R("standard")==1,"Hearing did not preserve command at the cost of an honour.");
            copy.Next(deadline-copy.Sim.Day+1);copy.Warning();Reject(copy,"inquiry");
            copy.Need(copy.R("inquestDue")==0&&copy.Sim.NationalBulletins().All(p=>p.Title!="Field inquiry"),"Stale hearing.");
            copy.N.SetTreasury(0);copy.N.Computer=true;
            copy.Sim.RunDelegation(copy.N,copy.Sim.SeatOptions(0));
            copy.Need(copy.R("inquest")==0&&copy.R("standard")==0,"Insolvent AI did not accept responsibility.");
        }
        var rise=Start();Ruler(rise).Unit=UnitKind.Infantry;Play(rise,"banner");Engage(rise,false);
        rise.Need(rise.Sim.RetireLeader(0)==null,"Succession blocked with pending inquiry.");
        rise.Next();Reject(rise,"inquiry");Reject(rise,"banner");rise.Act("answer");
        rise.Need(rise.R("standard")==0&&rise.R("inquest")==0,"Successor inherited a personal command.");
        var peace=Start();
        for(int i=0;i<CampaignDate.DaysPerYear/4;i++)peace.Next();
        peace.N.Computer=true;peace.N.SetTreasury(100);peace.N.MealCoverage=1;
        foreach(var c in peace.Sim.Trials(peace.N)){c.Happiness=80;c.Hunger=0;}
        peace.Sim.RunDelegation(peace.N,peace.Sim.SeatOptions(0));
        peace.Need(peace.R("campSurgeon")>0 && peace.R("dressing")==0 && peace.R("standard")==0 &&
            peace.N.Treasury==97,"Peaceful monarch failed to prepare without mobilising.");
        var bot=Start();bot.N.Computer=true;
        var soldier=bot.Sim.Trials(bot.N).First(c=>c!=Ruler(bot));
        soldier.Unit=UnitKind.Infantry;soldier.Health=20;
        bot.Sim.RunDelegation(bot.N,bot.Sim.SeatOptions(0));
        bot.Need(bot.R("campSurgeon")>0,"Wounded guard ignored by the household.");
        var invalid=Start();invalid.S.Set("dressing",1);
        bool rejected=false;try{invalid.Validate();}catch(InvalidDataException){rejected=true;}
        invalid.Need(rejected,"The court retained an unassigned field kit.");
        Console.WriteLine("Warrior Monarchy · six periods, service and false claims, victory, battle losses, field dressings, hearing, AI and succession.");
    }
}
