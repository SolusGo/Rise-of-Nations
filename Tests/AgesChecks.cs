using Sovereign.Core;
internal static partial class AgesChecks
{
    private static void Check(bool pass,string message)
    {
        if(!pass)throw new InvalidOperationException(message);
    }
    private static void Until(Simulation w,Func<bool> target,int days,string why)
    {
        int stop=w.Day+days;
        while(w.Day<stop&&!target())w.Advance();
        var k=w.Studies(0);
        Check(target(),$"{why} by day {stop}. {w.StudySummary(0)} {w.GateProgress(0).Summary} "+string.Join(",",w.State.Buildings.Values.Select(s=>s.Kind+" "+s.Progress))+" "+string.Join(" ",w.State.Citizens.Values.Take(8).Select(c=>$"{c.Id}={c.Activity}/{c.Workplace}")));
    }
    private static Building Build(Simulation w,BuildingKind kind)
    {
        var n=w.State.Nations[0];
        for(int j=0;j<300;j++)
        {
            var p=n.Capital+Point.Polar(j*2.39996f,9+MathF.Sqrt(j)*1.25f);
            if(!w.Place(0,kind,p,out _))continue;
            var b=w.State.Buildings.Values.Last();
            Check(w.AssignIdleCrew(b)>0,"No builders for "+kind);
            Until(w,()=>b.Complete,9,"Construction "+kind);return b;
        }
        throw new Exception("No location or funds for "+kind);
    }
    private static void LoneFounder(Balance rules,int seed,bool local)
    {
        var w=Era(rules,seed,1,local);
        var n=w.State.Nations[0];
        var seat=w.State.Buildings.Values.Single();
        var entry=w.BuildingEntrance(seat);
        var blocker=entry+new Point(0,.6f);
        var funds=n.Amount(Resource.Wood);
        Check(!w.Place(0,BuildingKind.House,blocker,out _)&&n.Amount(Resource.Wood)==funds&&
            w.TravelRoute(w.State.Citizens.Values.First().Position,entry,0).Count>0,
            "Entrance obstruction or failed placement charged materials");
        var worker=w.State.Citizens.Values.First(c=>w.CanOrder(c,0));
        foreach(var other in w.State.Citizens.Values.Where(c=>c!=worker))other.Health=0;
        Until(w,()=>w.State.Citizens.Count==1,2,"Single survivor");
        Array.Clear(n.Stock);
        if(local)Array.Clear(seat.Inventory!);
        Check(w.StartForaging(0,seat.Id)==null&&w.StartForaging(0,seat.Id)!=null,"Recovery assignment");
        Check(w.PlanStudy(0,"crop-selection"),"Plan food");
        Until(w,()=>w.Studies(0).ReliefSeconds>1,4,"Forager");
        Check(w.ResearchStaff(0,1)==0&&n.Research.Progress.Count==0,"Double labour");
        var clone=Simulation.Load(rules,w.Save());
        Until(w,()=>w.Studies(0).ReliefDays==1,3,"Forage shift");
        while(clone.Tick<w.Tick)clone.Advance();
        Check(w.Save()==clone.Save()&&n.Amount(Resource.Wood)==10&&n.Amount(Resource.Food)>0&&
            (!local||w.LocalStock(seat,Resource.Wood)==10),"Recovery receipt or reload");
        Until(w,()=>n.Research.Completed.Contains("crop-selection"),5,"Recovery lesson");
        Check(w.Studies(0).Bartered.Contains("crop-selection"),"Did not use hardship teaching");
        Console.WriteLine($"One founder with no initial stores completed recovery and the first hardship lesson, local={local}.");
    }
    private static void Opening(Balance rules,int seed,Geography land,bool local,bool ai)
    {
        var w=Simulation.New(rules,seed,[rules.Nations.Defaults[0]],new(Nations:1,Geography:land,LocalStores:local,Ages:new(1,2,Cost:.25f)),ai);
        var n=w.State.Nations[0];var k=w.Studies(0);
        Check(w.Population(0)==5&&w.State.Buildings.Count==1&&n.Research.Completed.Count==0,"Invalid founding");
        if(!ai)
        {
            Check(w.AppointLearner(0)==null,"No Hearth instructor");
            foreach(string key in new[]{"crop-selection","oral-tradition","stone-tools","clean-water","balanced-packs","hideworking","cave-painting","spearcraft","barter"})
                Check(n.Research.Queue.Contains(key)||k.Plan.Contains(key)||w.PlanStudy(0,key),"Cannot order "+key);
            Until(w,()=>w.GateProgress(0).Met,30,"Manual gate");
            Check(w.CommissionAge(0)==null,"Project");
            var other=Simulation.Load(rules,w.Save());
            Until(w,()=>k.Age==2,12,"Manual transition");
            while(other.Tick<w.Tick)other.Advance();
            Check(other.Save()==w.Save(),"Reload at transition");
            Check(w.PlanStudy(0,"cultivation"),"Cannot study farming");
        }
        Until(w,()=>n.Research.Completed.Contains("cultivation"),55,"Study cultivation");
        if(!ai)
        {
            var farm=Build(w,BuildingKind.Farm);
            var ids=w.State.Citizens.Values.Where(c=>c.Workplace==0&&w.CanOrder(c,0)).Select(c=>c.Id).ToArray();
            Check(w.OrderWorkers(0,ids,farm.Position,w.GatherAt(farm.Position,0))>0,"Gather harvest");
        }
        Until(w,()=>n.Production[(int)Resource.Food]>0&&w.State.Buildings.Values.Any(s=>s.Kind==BuildingKind.Farm&&s.Complete),32,"Harvest");
        Check(w.Population(0)>0&&k.Chronicle.Count(e=>e.Id=="entry")==1,"Lost founding");
        Console.WriteLine($"{land} local={local} AI={ai} harvested by day {w.Day}, {w.Population(0)} residents.");
    }
    private static string? _captureFolder;
    private static void Evidence(Simulation w,string label)
    {
        if(_captureFolder==null)return;
        string file=Path.Combine(_captureFolder,label+".json");
        using var save=File.Open(file,FileMode.CreateNew);
        System.Text.Json.JsonSerializer.Serialize(save,w.State,Balance.Json);
        Console.WriteLine($"Captured {label} on day {w.Day}.");
    }
    public static void Run(string[] args,Balance rules)
    {
        if(args is ["--ages-package",string assembly])
        {
            CheckPackage(assembly);
            return;
        }
        if(args.Length>=3&&args[^2]=="--evidence")
        {
            if(string.IsNullOrWhiteSpace(args[^1]))throw new ArgumentException("Supply a new evidence folder");
            _captureFolder=Path.GetFullPath(args[^1]);
            if(Directory.Exists(_captureFolder))throw new ArgumentException("Evidence folder already exists");
            Directory.CreateDirectory(_captureFolder);
            args=args[..^2];
        }
        if (args.Length!=1 && (args.Length!=3||args[1]!="--seed")) throw new ArgumentException("Use an Ages check with optional --seed N");
        int seed=args.Length==3?int.Parse(args[2]):42;
        switch(args[0])
        {
            case "--ages-governments":GovernmentOpenings(rules,seed);break;
            case "--ages-food-research":
                LearnedCatalogue(rules,seed,true);
                break;
            case "--ages-catalog":
                DamagedBooks();
                CatalogueLocks(rules,seed);
                Simulation.KnowledgeTrial.VerifySource();
                var book=AgeBook.Current;
                Check(book.ById.Count==281 && book.Technologies.Count(d=>d.Common)==256 && rules.Technologies.Count==25,"Incorrect graph");
                foreach(var profile in rules.Nations.Governments.Keys)
                {
                    var setup=rules.Nations.Defaults[0] with { Government=profile,Traits=rules.Nations.Governments[profile].Traits.Take(2).ToArray() };
                    var world=Simulation.New(rules,seed,[setup],new WorldSettings(Nations:1,Ages:new()));
                    Check(world.CurrentAge(0)==1 && world.Population(0)==5 && world.Availability(0,"stone-tools").Allowed && world.QueueTechnology(0,"stone-tools")==null &&
                        book.Technologies.Count(d=>d.Eligibility.StartsWith("group/") && world.Eligible(0,d))==1,"Invalid start "+profile);
                }
                var start=Simulation.New(rules,seed,world:new WorldSettings(Ages:new(6,6)));
                Check(start.Rules.Technologies.Count==281 && start.State.Nations[0].Research.Completed.Count==80 && rules.Technologies.Count==25,"Founding leakage");
                string data=start.Save();
                Check(Simulation.Load(rules,data).Save()==data,"Ages round trip");
                Check(System.Text.Json.JsonSerializer.Serialize(CampaignSnapshot.CaptureForWrite(start.State).Value,Balance.Json)==data,"Detached snapshot");
                Check(Simulation.New(rules,seed).State.World.Ages==null,"Timeless default");
                Console.WriteLine($"Verified 16 Ages, 281 discoveries, {rules.Nations.Governments.Count} governments, Timeless isolation, reload and capture.");
                break;
            case "--ages-integration":Simulation.CheckConnections(rules,seed,Evidence);break;
            case "--ages-identity":Identity(rules,seed);Simulation.CheckSuccessor(rules,seed);break;
            case "--ages-careers":Mentors(rules,seed);break;
            case "--ages-ai":Frontier(rules,seed);break;
            case "--ages-diplomacy":Exchange(rules,seed);Simulation.CheckCharters(rules,seed,Evidence);break;
            case "--ages-reload":Archives(rules,seed);break;
            case "--ages-food-story": Story(rules,seed,true);break;
            case "--ages-story": Story(rules,seed);break;
            case "--ages-victory":
                FoundationChecks.Victory(rules,new(15,16),seed);
                FoundationChecks.OccupationChecks(rules,new(8,16),seed);
                FoundationChecks.Prosperity(new(12,16),seed);
                for(int age=1;age<=16;age++)Scientific(rules,seed,age);
                var repeat=Simulation.New(rules,seed,world:new(Nations:1,Ages:new(6,6,Cost:.1f)),allComputer:true);
                Until(repeat,()=>repeat.Studies(0).Repeat>=3,120,"Repeat portfolio");
                var portfolio=repeat.Studies(0);
                Check(repeat.State.VictoryOutcome==null&&portfolio.Refinements!.Sum()==portfolio.Repeat&&
                    Simulation.CourseBonus(100)==Simulation.CourseBonus(16)&&Simulation.Load(rules,repeat.Save()).Save()==repeat.Save(),"Unlimited research rewards");
                Console.WriteLine("Medieval Sandbox repeat studies, diminishing returns and save continuity passed.");
                break;
            case "--ages-effects":Effects(rules,seed);break;
            case "--ages-research":Research(rules,seed);Simulation.CheckStudyShipment(rules,seed,Evidence);break;
            case "--ages-upgrades":Renovation(rules,seed);break;
            case "--ages-forces":Forces(rules,seed);Simulation.CheckEveryRefit(rules,seed);break;
            case "--ages-economy":Services(rules,seed);Simulation.CheckSurface(rules,seed);Simulation.CheckAutomation(rules,seed,Evidence);Simulation.CheckDistricts(rules,seed);Simulation.CheckSiteOrders(rules,seed);break;
            case "--ages-opening":
                foreach(bool local in new[]{false,true})LoneFounder(rules,seed,local);
                foreach(Geography land in Enum.GetValues<Geography>())
                foreach(bool local in new[]{false,true})
                foreach(bool ai in new[]{false,true})Opening(rules,seed,land,local,ai);
                break;
            case "--ages-gates":
                for(int first=1;first<=16;first++)for(int last=first;last<=16;last++)
                {
                    foreach(bool local in new[]{false,true})
                    foreach(bool independent in new[]{false,true})
                    {
                        var w=Simulation.New(rules,seed+last,[rules.Nations.Defaults[0]],new WorldSettings(Nations:1,LocalStores:local,Ages:new(first,last,independent,Diffusion:false)));
                        ResourceClosure(w,first,last);
                        var n=w.State.Nations[0];
                        Check(w.CurrentAge(0)==first && w.State.Buildings.Values.Any(s=>w.TeachingTier(s)>=Simulation.NeededTier(first)), "No class "+first);
                        Check(!w.GateProgress(0).Met && n.Research.Completed.Count==16*(first-1),"Unearned progress");
                        var goal=AgeBook.Current.Technologies.First(d=>d.Age==last);
                        Check(w.PlanStudy(0,goal.Id)&&n.Research.Queue.Count is >=1 and <=8,"Missing study path");
                        Check(w.Studies(0).Plan.Concat(n.Research.Queue).Contains(goal.Id),"Lost goal");
                        if(last<16)Check(!w.PlanStudy(0,AgeBook.Current.Technologies.First(d=>d.Age>last).Id),"Above ceiling");
                        if(first==last||last==16)Check(Simulation.Load(rules,w.Save()).Save()==w.Save(),"Progress restore");
                    }
                }
                Console.WriteLine("Verified all 136 start/ceiling pairs in four inventory and frontier configurations with inland production closure.");
                break;
            default: throw new ArgumentException("Unknown Ages test "+args[0]);
        }
    }
}
