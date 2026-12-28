using Sovereign.Core;

internal static partial class AgesChecks
{
    // Branch from the real Age entry without changing the victory replay's orders.
    private static void RenewCapital(Balance rules,Simulation original)
    {
        var w=Simulation.Load(rules,original.Save());
        var hall=w.State.Buildings.Values.Single(b=>b.Kind==BuildingKind.TownHall);
        var houses=w.State.Buildings.Values.Where(b=>b.Kind==BuildingKind.House).OrderBy(b=>b.Id).ToArray();
        Check(houses.Length>=3,"Missing the founding residential district");
        if(w.HasFood)
        {
            w.SetTax(0,.3f);
            w.State.Nations[0].Administration.Gather=false;
            foreach(var market in w.State.Buildings.Values.Where(s=>s.Kind==BuildingKind.Marketplace))
                market.MinimumWorkers=6;
            w.ReconcileWorkforce(0);
            w.SetFoodDistribution(0,FoodDistribution.Emergency);
            Until(w,()=>w.State.Nations[0].Amount(Resource.Gold)>=55&&w.FoodDays(0,w.Population(0))>=6,90,"Funding the housing renovation");
            w.SetFoodDistribution(0,FoodDistribution.Balanced);
        }
        int before=w.Beds(0);
        int orders=w.RenewDistrict(0,houses[0],true);
        Check(orders>0,"No funded housing renewals");
        foreach(var house in houses.Where(b=>b.Improvement!=null))
        {
            if(w.HasFood)
            {
                int[] hands=w.State.Citizens.Values.Where(c=>w.CanOrder(c,0)&&c.WorkOrder==WorkerOrder.Automatic&&c.Cargo==0)
                    .OrderBy(c=>c.Position.DistanceTo(house.Position)).Take(2).Select(c=>c.Id).ToArray();
                Check(w.OrderConstruction(0,hands,house.Id)>0,"No renovation crew");
                continue;
            }
            var builders=w.State.Citizens.Values.Where(c=>c.Workplace!=0&&
                w.State.Buildings.GetValueOrDefault(c.Workplace)?.Kind==BuildingKind.LumberCamp)
                .Take(1).Select(c=>c.Id).ToArray();
            if(builders.Length>0)w.OrderConstruction(0,builders,house.Id);
        }
        Until(w,()=>houses.All(b=>b.Improvement==null),12,"Housing district renovation");
        Check(hall.Design is {Protected:true,Installed:1}&&w.Beds(0)>before&&
            houses.Count(b=>b.Design!.Installed==16)>=orders,"Renewal lost the Hearth or occupants");
        Console.WriteLine($"Renewed {orders} houses around the protected Hearth. Capacity {before} to {w.Beds(0)}.");
        Evidence(w,"modern-district");
    }

    // Only commands available to a founding player. Replaying a seed reuses
    // each order at the same prerequisite, placement and roster boundaries.
    private static void Story(Balance rules,int seed,bool food=false)
    {
        var w=Simulation.New(rules,seed,[rules.Nations.Defaults[0]],new(Nations:1,Victory:VictoryMode.Scientific,Food:food?new():null,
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
        var landmark=w.State.Buildings.Values.Single(b=>b.Kind==BuildingKind.TownHall);
        landmark.Design!.Protected=true;
        bool insightSeen=false,resultSeen=false;
        var diary=_captureFolder==null?null:new AgesDiary(w);
        var headTicks=new Dictionary<string,int>();
        var timing=new List<string>{"technology,technology_age,national_age,completion_day,queue_head_ticks,queue_head_days"};
        int last=0,stagnant=0;
        string? task=null;
        while(w.State.VictoryOutcome==null&&w.Day<=1500)
        {
            if(!insightSeen&&k.Chronicle.LastOrDefault(e=>e.Id=="breakthrough") is {} award)
            {
                var teacher=w.State.Citizens[award.Lead];
                Check(teacher.CareerStudy?.AwardDay==award.Day&&award.Day<=w.Day&&teacher.PersonalName==award.Name,"Missing breakthrough credit");
                Evidence(w,"fieldwork");insightSeen=true;
            }
            if(!resultSeen&&k.Chronicle.Any(e=>e.Source.StartsWith("Fieldwork by ")))
            { Evidence(w,"insight-complete");resultSeen=true; }
            if(k.Age!=last)
            {
                last=k.Age;
                Check(landmark.Design.Protected&&landmark.Design.Built==1&&w.State.Buildings.ContainsKey(landmark.Id),"Lost the founding district");
                if(last is 1 or 2 or 5 or 6 or 9 or 10 or 13 or 14 or 16)Evidence(w,"enter-"+last);
                Console.WriteLine($"Day {w.Day} {AgeBook.Name(last)} {w.Population(0)} people {n.Research.Completed.Count} discoveries {n.Amount(Resource.Gold):0} gold");
                if(food) Console.WriteLine($"Food days {w.FoodDays(0,w.Population(0)):0.0}, wood {n.Amount(Resource.Wood):0.0}, stone {n.Amount(Resource.Stone):0.0}, meal {n.MealCoverage:P0}, food {n.Production[0]:0.0}/{n.Consumption[0]:0.0}, fields {w.Food.Fields.Count}.");
                if(food&&k.Age==16)Console.WriteLine("Stored supplies "+string.Join(", ",w.Food.Stores.Values.SelectMany(s=>s.Lots).GroupBy(l=>l.Kind).Select(g=>$"{g.Key} {g.Sum(l=>l.Amount):0.0}")));
                if(seed==42&&k.Age==16)RenewCapital(rules,w);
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
                else if(food&&k.Age>=6&&n.Amount(Resource.Gold)<55&&w.State.Buildings.Values.Count(s=>s.Kind==BuildingKind.Marketplace)<2)
                    Order(BuildingKind.Marketplace);
                else if(w.Beds(0)<32&&w.Population(0)>=w.Beds(0)-1&&n.Amount(Resource.Food)>36)Order(BuildingKind.House);
                else if(n.Amount(Resource.Food)<36&&w.State.Buildings.Values.Count(b=>b.Kind==BuildingKind.Farm)<3)Order(BuildingKind.Farm);
            }
            int next=w.Day+1;
            while(w.Day<next)
            {
                // Include blocked time at the front of the queue, even across interruptions.
                string? head=_captureFolder==null?null:n.Research.Queue.FirstOrDefault();
                if(head!=null)headTicks[head]=headTicks.GetValueOrDefault(head)+1;
                int before=n.Research.Completed.Count;
                diary?.BeforeTick();
                w.Advance();
                diary?.AfterTick();
                if(_captureFolder==null||n.Research.Completed.Count==before)continue;
                // A late campus may select and finish an early topic inside a single tick.
                // Such work spent zero full intervals at the head before the tick began.
                var completed=k.Chronicle.Last(e=>n.Research.Completed.Contains(e.Id));
                var study=AgeBook.Current.Technologies.Single(t=>t.Id==completed.Id);
                int ticks=headTicks.GetValueOrDefault(completed.Id);
                double days=(double)ticks/(w.Rules.TickRate*w.Rules.SecondsPerDay);
                timing.Add(FormattableString.Invariant($"{completed.Id},{study.Age},{k.Age},{completed.Day},{ticks},{days:F4}"));
            }
        }
        Console.WriteLine($"End day {w.Day}, {w.Population(0)} people. {w.StudySummary(0)} {w.GateProgress(0).Summary} "+
            string.Join(" ",n.Stock.Select(x=>Math.Round(x)))+" "+string.Join(" ",w.State.Buildings.Values.Select(b=>$"{b.Kind}/{w.Workers(b.Id)}")));
        Check(w.State.VictoryOutcome is {Mode:VictoryMode.Scientific}&&k.Age==16&&k.Capstone,"No player victory");
        if(seed==42)Check(insightSeen&&resultSeen,"Earned breakthrough not applied");
        Evidence(w,"victory");
        if(_captureFolder!=null)
        {
            Check(timing.Count==1+n.Research.Completed.Count&&
                timing.Skip(1).Select(row=>row.Split(',')[0]).ToHashSet().SetEquals(n.Research.Completed),"Incomplete research timing");
            File.WriteAllLines(Path.Combine(_captureFolder,"study-time.csv"),timing);
            File.WriteAllText(Path.Combine(_captureFolder,"diary.json"),System.Text.Json.JsonSerializer.Serialize(diary!.Report(),Balance.Json));
        }
        Console.WriteLine($"Finished with {n.Research.Completed.Count} discoveries, {k.OperatingDays} operating days and {k.Milestones.Count} sources of inspiration.");
    }
}
