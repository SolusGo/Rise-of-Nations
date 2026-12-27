using Sovereign.Core;

internal static partial class AgesChecks
{
    // Only commands available to a founding player. Replaying a seed reuses
    // each order at the same prerequisite, placement and roster boundaries.
    private static void Story(Balance rules,int seed)
    {
        var w=Simulation.New(rules,seed,[rules.Nations.Defaults[0]],new(Nations:1,Victory:VictoryMode.Scientific,
            Ages:new(Cost:.25f,Management:StudyManagement.Automatic,Advancement:AdvancementPolicy.Automatic)));
        var n=w.State.Nations[0];var k=w.Studies(0);
        n.Administration.ProduceFood=true;n.Administration.Gather=true;
        n.Administration.DedicatedBuilders=1;
        w.SetManualConstructionStaffing(0,true);
        Check(!n.Computer&&w.AppointLearner(0)==null,"Human opening");
        Check(w.PlanStudy(0,"crop-selection")&&w.PlanStudy(0,"cultivation"),"Farm plan");
        bool Placed(BuildingKind kind)=>w.State.Buildings.Values.Any(s=>s.Kind==kind);
        bool Order(BuildingKind kind)
        {
            if(w.BuildLock(0,kind)!=null||!n.CanAfford(w.Rules.Buildings[kind].Cost))return false;
            for(int i=0;i<350;i++)
            {
                var at=n.Capital+Point.Polar(i*2.399963f,9+MathF.Sqrt(i)*1.5f);
                if(!w.Place(0,kind,at,out _))continue;
                Console.WriteLine($"Day {w.Day} order {kind} plot {i}.");
                return true;
            }
            return false;
        }
        int last=0,stagnant=0;
        string? task=null;
        while(w.State.VictoryOutcome==null&&w.Day<=1500)
        {
            if(k.Age!=last)
            {
                last=k.Age;
                if(last is 2 or 9 or 14 or 16)Evidence(w,"enter-"+last);
                Console.WriteLine($"Day {w.Day} {AgeBook.Name(last)} {w.Population(0)} people {n.Research.Completed.Count} discoveries {n.Amount(Resource.Gold):0} gold");
                if(k.Age==2)w.ChooseDirection(0,0,1);
                if(k.Age==5)w.ChooseDirection(0,1,2);
            }
            var order=n.Research.Queue.FirstOrDefault()??w.ProjectTitle(0);
            if(order==task)stagnant++;else stagnant=0;
            task=order;
            if(stagnant==35)Console.WriteLine($"Day {w.Day} {w.StudySummary(0)}");
            if(stagnant>85||w.Population(0)==0)break;
            int tier=Simulation.NeededTier(k.Age);
            if(!w.State.Buildings.Values.Any(s=>!s.Complete))
            {
                if(!Placed(BuildingKind.GatheringCamp))Order(BuildingKind.GatheringCamp);
                else if(!Placed(BuildingKind.Farm)&&n.Research.Completed.Contains("cultivation"))Order(BuildingKind.Farm);
                else if(!Placed(BuildingKind.Farmhouse)&&Placed(BuildingKind.Farm))Order(BuildingKind.Farmhouse);
                else if(tier>1&&!Placed(Simulation.College(tier)))Order(Simulation.College(tier));
                else if(!Placed(BuildingKind.LumberCamp)&&w.Population(0)>=9)Order(BuildingKind.LumberCamp);
                else if(!Placed(BuildingKind.Quarry)&&w.Population(0)>=10)Order(BuildingKind.Quarry);
                else if(!Placed(BuildingKind.Marketplace)&&k.Age>=5)
                {
                    if(!n.Research.Completed.Contains("ledger-books"))
                    {
                        if(!k.Plan.Contains("ledger-books")&&!n.Research.Queue.Contains("ledger-books"))w.PlanStudy(0,"ledger-books");
                    }
                    else Order(BuildingKind.Marketplace);
                }
                else if(w.Beds(0)<32&&w.Population(0)>=w.Beds(0)-1&&n.Amount(Resource.Food)>36)Order(BuildingKind.House);
                else if(n.Amount(Resource.Food)<36&&w.State.Buildings.Values.Count(b=>b.Kind==BuildingKind.Farm)<3)Order(BuildingKind.Farm);
            }
            int next=w.Day+1;
            while(w.Day<next)w.Advance();
        }
        Console.WriteLine($"End day {w.Day}, {w.Population(0)} people. {w.StudySummary(0)} {w.GateProgress(0).Summary} "+
            string.Join(" ",n.Stock.Select(x=>Math.Round(x)))+" "+string.Join(" ",w.State.Buildings.Values.Select(b=>$"{b.Kind}/{w.Workers(b.Id)}")));
        Check(w.State.VictoryOutcome is {Mode:VictoryMode.Scientific}&&k.Age==16&&k.Capstone,"No player victory");
        Evidence(w,"victory");
        Console.WriteLine($"Finished with {n.Research.Completed.Count} discoveries, {k.OperatingDays} operating days and {k.Milestones.Count} sources of inspiration.");
    }
}
