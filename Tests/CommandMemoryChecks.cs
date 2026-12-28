namespace Sovereign.Core;

internal static class CommandMemoryChecks
{
    public static void Run(Balance balance)
    {
        void Expect(bool value,string issue)
        {
            if(!value) throw new InvalidOperationException("Selection: "+issue);
        }
        int old=balance.StartingCitizens;
        balance.StartingCitizens=50;
        var sim=Simulation.New(balance,42);
        balance.StartingCitizens=old;
        var memory=new SelectionMemory(sim);
        var people=sim.State.Citizens.Values.Where(c=>c.Nation==0).ToArray();
        var army=people.Take(40).ToArray();
        foreach(var c in army)
        {
            c.Unit=UnitKind.Infantry;
            c.Health=balance.Units[UnitKind.Infantry].Health;
            c.Activity=Activity.Guarding;
            c.Order=Order.Hold;
        }
        memory.Remember(people.Select(c=>c.Id));
        int Count(UnitFilter f=UnitFilter.All)=>memory.Filter(c=>sim.Matches(c,f)).Length;
        Expect(Count(UnitFilter.Military)==40 && Count(UnitFilter.Civilians)==10 && Count()==50,"lost original");
        Expect(Count(UnitFilter.Idle)==50 && Count(UnitFilter.Independent)==40,"independent/idle");
        army[0].Health*=.4f;
        Expect(Count(UnitFilter.Wounded)==1,"relative health");
        army[0].Health=0;
        army[1].Nation=1;
        army[2].Embarked=42;
        army[3].Reserved=true;
        army[4].Unit=null;
        sim.State.Citizens.Remove(army[5].Id);
        memory.Prune();
        Expect(Count(UnitFilter.Military)==34 && Count(UnitFilter.Civilians)==11 && Count()==45,"unsafe ID in filter");
        army[2].Embarked=0;
        army[3].Reserved=false;
        Expect(Count()==47,"temporary absence");
        memory.Remember([army[6].Id]);
        Expect(memory.Previous().Length==47,"history");
        memory.Remember([army[6].Id,army[7].Id]);
        memory.Filter(c=>c.Id==army[7].Id);
        memory.Remember([army[7].Id]);
        Expect(Count()==1,"genuine single selection kept old source");
        var target=army[7].Position;
        var actual=sim.DispatchTactic(0,[army[7].Id,people[49].Id],Tactic.AttackMove,target,new());
        Expect(actual.Single(r=>r.Id==people[49].Id).Problem!=null && people[49].WorkOrder==WorkerOrder.Automatic,
            "civilian ordered into combat");
        Console.WriteLine("PASS selection memory, eligibility, reclassification, mixed combat and history.");
    }
}
