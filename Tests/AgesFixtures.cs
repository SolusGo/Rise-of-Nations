using Sovereign.Core;

internal static partial class AgesChecks
{
    private static Simulation Era(Balance rules,int seed,int first,bool local=false)=>Simulation.New(rules,seed,
        [rules.Nations.Defaults[0]],new(Nations:1,LocalStores:local,Ages:new(first,16,Cost:.25f)));
    private static void Scientific(Balance rules,int seed,int age)
    {
        var w=Simulation.New(rules,seed,[rules.Nations.Defaults[0]],new(Nations:1,Victory:VictoryMode.Scientific,
            Ages:new(age,age,Cost:.1f,Independent:age%2==0)),true);
        Check(!w.CampaignProgress(0).Qualifies,"Spawn victory");
        Until(w,()=>w.State.VictoryOutcome!=null,135,"Scientific "+age);
        Check(w.Studies(0).Capstone&&w.Studies(0).OperatingDays>=10,"Operation streak "+age);
        Console.WriteLine($"Fixed {AgeBook.Name(age)} won day {w.Day} with {w.Population(0)} people.");
    }
    private static void Effects(Balance rules,int seed)
    {
        var book=AgeBook.Current;
        var w=Simulation.New(rules,seed,world:new(Ages:new()));
        var nation=w.State.Nations[0];
        var rows=new List<string>{"age,id,system,before,after,neighbour_delta"};
        var probe=new Simulation.KnowledgeTrial(w);
        foreach(var d in book.Technologies)
        {
            var original=nation.Profile!;
            if(!d.Common)
            {
                var p=d.Eligibility.Split('/');
                nation.Profile=original with {Government=p[0] switch{
                    "government"=>Enum.Parse<Government>(p[1]),
                    "group"=>rules.Nations.Governments.First(k=>k.Value.Group.ToString()==p[1]).Key,_=>original.Government},
                    OriginId=p[0]=="origin"?p[1]:null};
            }
            Check(w.Eligible(0,d),"No eligible body "+d.Id);
            w.Studies(0).Age=d.Age;
            foreach(var dep in d.Requires)nation.Research.Completed.Add(dep);
            Check(w.Availability(0,d.Id).Allowed,"Unavailable "+d.Id);
            var before=d.Effects.Keys.ToDictionary(x=>x,x=>w.ResearchFactor(0,x));
            var neighbour=d.Effects.Keys.ToDictionary(x=>x,x=>w.ResearchFactor(1,x));
            var actual=d.Effects.Keys.ToDictionary(x=>x,x=>probe.Measure(x));
            float sight=probe.Sight,pack=w.PackCapacity(0);
            nation.Research.Completed.Add(d.Id);
            Check(Math.Abs(probe.Sight-sight-d.Sight)<.001&&Math.Abs(w.PackCapacity(0)-pack-d.Capacity)<.001,
                "Sight or capacity "+d.Id);
            foreach(var (effect,value) in d.Effects)
            {
                Check(Math.Abs(w.ResearchFactor(0,effect)-before[effect]-value)<.0001f,"Effect missing "+d.Id);
                float delta=w.ResearchFactor(1,effect)-neighbour[effect];
                Check(delta==0,"Effect leaked "+d.Id);
                float result=probe.Measure(effect);
                Check(float.IsFinite(result)&&result>actual[effect]+.000001f,$"{d.Id} had no operational effect on {effect}. {actual[effect]} to {result}");
                rows.Add(FormattableString.Invariant($"{d.Age},{d.Id},{effect},{actual[effect]:R},{result:R},{delta:R}"));
            }
            foreach(var (kind,requirement) in book.Unlocks.Where(x=>x.Value==d.Id))
            {
                w.Studies(0).Age=Math.Max(d.Age,kind==BuildingKind.Foundry?9:1);
                Check(w.BuildLock(0,kind)==null&&w.BuildLock(1,kind)!=null,"Permit failure "+requirement);
            }
            nation.Research.Completed.Clear();nation.Profile=original;
        }
        if(_captureFolder!=null)File.WriteAllLines(Path.Combine(_captureFolder,"effects.csv"),rows);
        Console.WriteLine($"Measured {rows.Count-1} changes in 14 game systems across all 281 entries.");
        Console.WriteLine($"Verified {book.Technologies.Length} isolated modifier deltas and {book.Unlocks.Count} building permits. Bespoke effects need separate behavioural checks.");
        LearnedCatalogue(rules,seed);
    }

    private static void LearnedCatalogue(Balance rules,int seed,bool food=false)
    {
        // Found at each legal Age with its standard starting campus. Prior
        // common knowledge never counts as observed work in these fixtures.
        HashSet<(string Key,bool Local)> learned=[];
        var diary=new List<string>{"age,id,stock,government,day,site,lead,contributors,credited_work,required_work,hardship"};
        int trials=0;
        HashSet<(FoodFacility Kind,bool Local)> facilities=[];
        foreach(bool local in new[]{false,true})
        {
        void Study(NationProfile profile,int age,Discovery[] targets)
        {
            var w=Simulation.New(rules,seed,[profile],new(Nations:1,LocalStores:local,Ages:new(age,age,Cost:.1f),Food:food?new FoodSettings():null));
            if(food)
                foreach(var (kind,rule) in FoodWorks.Facilities)
                    if(rule.Age>age || targets.Any(d=>d.Id==rule.Technology))
                        Check(!w.FoodUnlocked(0,kind),$"Early food access to {kind} in Age {age}.");
            var n=w.State.Nations[0];var k=w.Studies(0);
            Check(w.AppointLearner(0)==null,"Campus "+age);
            if(targets.Length>1)
            {
                n.Administration.ProduceFood=true;
                Build(w,BuildingKind.GatheringCamp);
                w.ResumeHeldWorkers(0,w.State.Citizens.Keys.ToArray());
            }
            foreach(var d in targets)
            {
                Check(w.Eligible(0,d)&&!n.Research.Completed.Contains(d.Id),"Unexpected eligibility or baseline "+d.Id);
                if(!k.Plan.Contains(d.Id)&&!n.Research.Queue.Contains(d.Id))
                    Check(w.PlanStudy(0,d.Id),"Cannot queue "+d.Id);
            }
            bool handover=targets.Length==1&&targets[0].Eligibility.StartsWith("government/");
            var queued=handover?w.Save():null;
            Until(w,()=>targets.All(d=>n.Research.Completed.Contains(d.Id)),54,
                $"Research {targets[0].Id}, local={local}");
            if(queued!=null)
            {
                // Replay to the last tick of the real project. Change institutions before
                // credit is awarded, then reload while that country's specialty is dormant.
                var trial=Simulation.Load(rules,queued);
                while(trial.Tick<w.Tick-1)trial.Advance();
                string key=targets[0].Id;
                var nation=trial.State.Nations[0];
                var held=nation.Research;
                var initial=nation.Profile!;
                float paid=held.Progress.GetValueOrDefault(key);
                Check(!held.Completed.Contains(key)&&paid>0&&held.Funded.Contains(key),"Expected funded work before handover "+key);
                var other=rules.Nations.Governments.First(g=>g.Key!=initial.Government);
                nation.Profile=initial with {Government=other.Key,Traits=other.Value.Traits.Take(2).ToArray()};
                trial.Advance();
                Check(held.Progress[key]==paid&&!held.Completed.Contains(key)&&held.Funded.Contains(key),"Lost or completed dormant study "+key);
                trial=Simulation.Load(rules,trial.Save());
                nation=trial.State.Nations[0];
                nation.Profile=initial;
                if(!nation.Research.Queue.Contains(key)&&!trial.Studies(0).Plan.Contains(key))
                    Check(trial.PlanStudy(0,key),"Resuming study "+key);
                Until(trial,()=>nation.Research.Completed.Contains(key),3,"Restoring "+key);
                Check(trial.Studies(0).Chronicle.Count(e=>e.Id==key)==1,"Duplicate transition award "+key);
            }
            var saved=w.Save();
            var reopened=Simulation.Load(rules,saved);
            Check(saved==reopened.Save(),"Completed project reload "+targets[0].Id);
            if(food && targets.Length>1)
                foreach(var (kind,rule) in FoodWorks.Facilities)
                {
                    if(rule.Age>age || rule.Technology!=null && AgeBook.Current.ById[rule.Technology].Age>age)continue;
                    Check(reopened.FoodUnlocked(0,kind),$"Missing {kind} after Age {age} studies.");
                    facilities.Add((kind,local));
                }
            foreach(var d in targets)
            {
                Check(n.Research.Funded.Contains(d.Id)&&n.Research.Progress[d.Id]==w.Rules.Technologies[d.Id].Work&&
                    k.Credits[d.Id].Values.Sum()>0&&k.Chronicle.Any(e=>e.Id==d.Id&&e.Lead>0&&e.Site>0),"No attendance "+d.Id);
                var entry=k.Chronicle.Single(e=>e.Id==d.Id);
                var credits=k.Credits[d.Id];
                Check(entry.Day>0&&entry.Day<=w.Day&&entry.Era==age&&credits.ContainsKey(entry.Lead)&&
                    w.TeachingTier(w.State.Buildings[entry.Site])>=d.Facility,"Wrong discovery credit "+d.Id);
                Check(learned.Add((d.Id,local)),"Duplicate attendance "+d.Id);
                diary.Add(FormattableString.Invariant($"{age},{d.Id},{(local?"local":"national")},{n.Profile!.Government},{entry.Day},{entry.Site},{entry.Lead},{credits.Count},{credits.Values.Sum():R},{n.Research.Progress[d.Id]:R},{k.Bartered.Contains(d.Id)}"));
            }
            trials++;
        }
        var book=AgeBook.Current;
        for(int age=1;age<=16;age++)
            Study(rules.Nations.Defaults[0],age,book.Technologies.Where(d=>d.Common&&d.Age==age).ToArray());
        foreach(var d in book.Technologies.Where(d=>!d.Common))
        {
            var parts=d.Eligibility.Split('/');
            var profile=rules.Nations.Defaults[0];
            if(parts[0]=="origin")profile=rules.Nations.Defaults[Array.IndexOf(AgeBook.Origins,parts[1])];
            else
            {
                var govt=parts[0]=="group"?rules.Nations.Governments.First(g=>g.Value.Group.ToString()==parts[1]).Key:Enum.Parse<Government>(parts[1]);
                profile=profile with {Government=govt,Traits=rules.Nations.Governments[govt].Traits.Take(2).ToArray()};
            }
            Study(profile,d.Age,[d]);
        }
        }
        if(food)
        {
            Check(facilities.Count==FoodWorks.Facilities.Count*2,"Incomplete food facility coverage");
            Console.WriteLine($"All {facilities.Count/2} food facilities reached through Age and study gates in both stock modes.");
        }
        Check(learned.Count==562&&trials==82,"Incomplete catalogue attendance");
        if(_captureFolder!=null)File.WriteAllLines(Path.Combine(_captureFolder,"attendance.csv"),diary);
        Console.WriteLine($"Commissioned 281 distinct projects in both stock modes over {trials} starting packages. All were funded, staffed, credited, dated and reloaded.");
    }
    private static void Research(Balance rules,int seed)
    {
        CheckAgeOrders(rules,seed);
        var w=Era(rules,seed,1);
        var n=w.State.Nations[0];var k=w.Studies(0);
        Check(w.PlanStudy(0,"synthesis")&&k.Plan.Count>8,"Lost cross-age plan");
        var active=n.Research.Queue[0];
        Check(w.AppointLearner(0)==null,"Cannot appoint");
        Until(w,()=>n.Research.Progress.ContainsKey(active),5,"First payment");
        float paid=n.Research.Progress[active];int tick=w.Rules.TickRate;
        w.PauseResearch(0,true);
        for(int i=0;i<tick*2;i++)w.Advance();
        Check(n.Research.Progress[active]==paid&&k.Credits[active].Count>0,"Paused");
        w.CancelStudyPlan(0);w.PauseResearch(0,false);
        Check(w.PlanStudy(0,active)&&n.Research.Funded.Contains(active)&&n.Research.Progress[active]==paid,"Lost funding");
        Until(w,()=>n.Research.Completed.Contains(active),4,"Resume");
        float? firstShift=null;
        foreach(float speed in AgesSettings.Multipliers.Append(.1f).Append(32f))
        {
            var settings=new AgesSettings(Cost:speed);
            var world=Simulation.New(rules,seed,world:new(Ages:settings));
            Check(AgeBook.Current.Technologies.All(d=>world.Rules.Technologies[d.Id].Work==Math.Max(1,MathF.Round(d.Work*speed,MidpointRounding.AwayFromZero))),"Invalid work");
            var opening=world.State.Nations[0].Research;
            Check(world.AppointLearner(0)==null&&world.PlanStudy(0,"stone-tools"),"Study command");
            Until(world,()=>opening.Progress.Count>0,4,"First shift");
            var project=opening.Progress.Keys.First();
            float work=opening.Progress[project];
            firstShift??=work;
            Check(Math.Abs(Math.Min(firstShift.Value,world.Rules.Technologies[project].Work)-work)<.001f,"Speed changed attendance rate");
            Console.WriteLine($"Cost {speed}x, first staffed review {work:0.###} / {world.Rules.Technologies[project].Work}");
        }
        Console.WriteLine("Paid progress, pause, research credit, plan cancellation, speed and resumption passed.");
    }
    private static void CheckAgeOrders(Balance rules,int seed)
    {
        var book=AgeBook.Current;
        foreach(var era in book.Ages)
        {
            var w=Era(rules,seed,era.Number);
            var r=w.State.Nations[0].Research;
            var k=w.Studies(0);
            var eligible=book.Technologies.Where(d=>d.Age==era.Number&&w.Eligible(0,d)&&!r.Completed.Contains(d.Id))
                .Select(d=>d.Id).ToHashSet();
            Check(eligible.Count>8 && w.PlanStudy(0,eligible.First()),"Opening order");
            var prefix=r.Queue.Concat(k.Plan).ToArray();
            w.PauseResearch(0,true);
            var before=w.Save();
            var preview=w.PlanAgeResearch(0,era.Number,true);
            Check(preview.Technologies>0 && w.PlanAgeResearch(0,0).Problem!=null &&
                w.PlanAgeResearch(0,era.Number+1).Problem!=null && before==w.Save(),"Preview or age lock changed a plan");
            Check(w.PlanAgeResearch(0,era.Number)==preview && r.Paused && r.Queue.Count==8,"Eight active slots or pause lost");
            var orders=r.Queue.Concat(k.Plan).ToArray();
            Check(orders.Take(prefix.Length).SequenceEqual(prefix) && orders.Distinct().Count()==orders.Length &&
                eligible.IsSubsetOf(orders),"Missing, duplicated or replaced orders");
            var available=r.Completed.ToHashSet();
            foreach(var key in orders)
            {
                var d=book.ById[key];
                Check(d.Age<=era.Number && w.Eligible(0,d) && d.Requires.All(available.Contains) && available.Add(key),
                    "Invalid order "+key);
            }
            string saved=w.Save();
            Check(w.PlanAgeResearch(0,era.Number).Technologies==0 && saved==w.Save(),"Repeated order changed plan");
            var restored=Simulation.Load(rules,saved);
            Check(restored.State.Nations[0].Research.Queue.Concat(restored.Studies(0).Plan).SequenceEqual(orders),
                "Age plan lost on reload");
        }
        var later=Era(rules,seed,2);
        var studies=later.State.Nations[0].Research;
        var missing=book.Technologies.Where(d=>d.Age==2 && d.Common)
            .SelectMany(d=>d.Requires).First(studies.Completed.Contains);
        studies.Completed.Remove(missing);
        Check(later.PlanAgeResearch(0,2).Prerequisites==1 && studies.Queue.Concat(later.Studies(0).Plan).Contains(missing),
            "Missed an earlier prerequisite");
        later.CancelStudyPlan(0);
        Check(later.PlanAgeResearch(0,1).Technologies>0 &&
            studies.Queue.Concat(later.Studies(0).Plan).All(key=>book.ById[key].Age==1),"Older age included later work");
        var game=Simulation.New(rules,seed,[rules.Nations.Defaults[0]],new(Nations:1,Ages:new(1,1,Cost:.1f)));
        var nation=game.State.Nations[0];
        Check(game.AppointLearner(0)==null,"No age scholar");
        nation.Administration.ProduceFood=true;
        Build(game,BuildingKind.GatheringCamp);
        game.ResumeHeldWorkers(0,game.State.Citizens.Keys.ToArray());
        var result=game.PlanAgeResearch(0,1);
        var all=nation.Research.Queue.Concat(game.Studies(0).Plan).ToArray();
        Check(result.Technologies>8 && nation.Research.Completed.Count==0 && nation.Research.Progress.Count==0,
            "Instant learning");
        Until(game,()=>all.All(nation.Research.Completed.Contains),60,"Age queue did not refill");
        Check(all.All(nation.Research.Funded.Contains)&&nation.Research.Queue.Count==0&&game.Studies(0).Plan.Count==0,
            "Unpaid or unfinished technology");
        Console.WriteLine("All 16 age plans, eligibility, order, pause, save and paid completion passed.");
    }
    private static void Renovation(Balance rules,int seed)
    {
        var w=Era(rules,seed,9);
        w.Studies(0).PreserveDesigns=true;
        var hut=Build(w,BuildingKind.House);
        int old=w.Capacity(hut);
        Evidence(w,"heritage");
        hut.Design!.Protected=true;
        Check(w.StartImprovement(0,hut.Id,ImprovementKind.Renovate)!=null,"Lost protection");
        hut.Design.Protected=false;
        Check(w.StartImprovement(0,hut.Id,ImprovementKind.Renovate)==null,"Renovation");
        Check(w.OrderConstruction(0,w.State.Citizens.Values.Where(c=>c.Workplace==0).Select(c=>c.Id).ToArray(),hut.Id)>0,"No builders for retrofit");
        Until(w,()=>hut.Improvement is {Progress:>0},5,"Partial renovation");
        var copy=Simulation.Load(rules,w.Save());
        Until(w,()=>hut.Improvement==null,8,"Work");
        while(copy.Tick<w.Tick)copy.Advance();
        Check(hut.Design.Installed==9&&w.Capacity(hut)>old&&w.Save()==copy.Save(),"Partial renovation replay");
        hut.Design.Protected=true;
        hut.Design.Charge=2;
        hut.Design.Kits=3;
        var heritage=SiteHeritage.From(hut.Design);
        hut.Health=0;
        Until(w,()=>w.State.Ruins.ContainsKey(hut.Id),1,"Rubble");
        var lost=Simulation.Load(rules,w.Save());
        Check(lost.State.Ruins[hut.Id].Heritage==heritage,"History lost in rubble");
        var error=lost.Rebuild(0,hut.Id);
        Check(error==null,error??"Rebuild");
        var restored=Simulation.Load(rules,lost.Save()).At(hut.Position)!;
        Check(restored.Id!=hut.Id&&!restored.Complete&&restored.Design is {Kits:0,Charge:0}&&
            SiteHeritage.From(restored.Design)==heritage,"Restoration duplicated supplies or lost history");
        Console.WriteLine("Preservation, paid retrofit, mid-job save, added beds, ruin and restoration passed.");
    }
    private static void Forces(Balance rules,int seed)
    {
        var w=Era(rules,seed,10);
        var b=Build(w,BuildingKind.Barracks);
        w.ResumeHeldWorkers(0,w.State.Citizens.Keys.ToArray());
        Until(w,()=>w.Workers(b.Id)>0,4,"Barracks");
        var error=w.Recruit(0,b.Id,UnitKind.Archer);
        Check(error==null,error??"Recruit");
        Until(w,()=>w.State.Citizens.Values.Any(c=>c.Unit==UnitKind.Archer),7,"Recruit");
        var soldier=w.State.Citizens.Values.Single(c=>c.Unit==UnitKind.Archer);
        var rifle=AgeBook.Current.Armaments.Single(a=>a.Id=="rifling");
        int home=soldier.Home;
        Evidence(w,"archer");
        Check(w.BeginRefit(0,soldier,rifle),w.RefitProblem(0,soldier,rifle)??"Refit");
        Check(!w.BeginRefit(0,soldier,rifle)&&Simulation.Arm(soldier)==null,"Duplicate charge or instant");
        var copy=Simulation.Load(rules,w.Save());
        Until(w,()=>Simulation.Firearm(soldier),6,"Refit");
        while(copy.Tick<w.Tick)copy.Advance();
        Check(soldier.Home==home&&soldier.Unit==UnitKind.Archer&&w.Save()==copy.Save(),"Lost veteran");
        Evidence(w,"rifle");
        Console.WriteLine("Working barracks, archer recruitment, delayed rifle refit, veteran identity and reload passed.");
        FlightCheck(rules,seed);
        Simulation.CheckFlightDeck(rules,seed);
        Simulation.CheckPassengerService(rules,seed);
        Evidence(Simulation.CheckArmour(rules,seed),"armour");
        Evidence(Simulation.CheckAmmunition(rules,seed),"cartridges");
    }
    private static void FlightCheck(Balance rules,int seed)
    {
        var w=Era(rules,seed,14);
        var n=w.State.Nations[0];
        var field=Build(w,BuildingKind.Airfield);
        int id=field.Id;
        w.ResumeHeldWorkers(0,w.State.Citizens.Keys.ToArray());
        float steel=n.Amount(Resource.Steel);
        string? error=w.EquipAir(0,id);
        Check(error==null&&w.EquipAir(0,id)!=null&&n.Amount(Resource.Steel)==steel-2,error??"Double fit");
        var slot=w.Wing(0,id)!;
        Until(w,()=>w.Day>=slot.ReadyDay&&w.FlightBase(0,id,true)!=null,9,"Staffed runway");
        Evidence(w,"hangar");
        Check(w.PatrolRadius(0)==94,"Jet patrol radius");
        Check(w.LaunchAir(0,id)!=null&&w.LaunchAir(0,id,field.Position+new Point(99,0))!=null,"Invalid target");
        float fuel=n.Amount(Resource.Fuel);
        Point p=Point.Lerp(field.Position,default,.3f);
        if(p.DistanceTo(field.Position)>65||p.DistanceTo(field.Position)<5)p=field.Position+new Point(21,0);
        Check(w.LaunchAir(0,id,p)==null&&w.LaunchAir(0,id,p)!=null&&n.Amount(Resource.Fuel)==fuel-2,"Air fuel or landing capacity");
        for(int j=0;j<4;j++)w.Advance();
        Evidence(w,"patrol");
        var saved=w.Save();
        var copy=Simulation.Load(rules,saved);
        Until(w,()=>slot.Flight==null,3,"Aircraft landing");
        while(copy.Tick<w.Tick)copy.Advance();
        Check(w.Save()==copy.Save()&&slot.Plane&&w.LaunchAir(0,id,p)!=null,"Return or cooldown");
        var damage=Simulation.Load(rules,saved);
        damage.State.Buildings[id].Health=0;
        damage.Advance();
        Check(damage.Wing(0,id)?.Plane!=true,"Aircraft returned to a lost base");
        Console.WriteLine("Air patrol, landing slot, finite fuel, range, base loss, cooldown and mid-flight replay passed.");
    }
    private static void Services(Balance rules,int seed)
    {
        foreach(bool local in new[]{false,true})
        {
            var w=Era(rules,seed,5,local);var n=w.State.Nations[0];
            var forge=Build(w,BuildingKind.Forge);
            var cast=Simulation.Works.First(x=>x.Study=="bronze-casting");
            var before=n.Amount(Resource.Wood);
            Check(w.OrderWorks(0,forge,cast)==null&&w.OrderWorks(0,forge,cast)!=null,"Duplicate or missing commission");
            Check(Math.Abs(before-n.Amount(Resource.Wood)-4)<.001,"Material accounting");
            var copy=Simulation.Load(rules,w.Save());
            Until(w,()=>forge.Design!.Operations==1,12,"Metalworking");
            while(copy.Tick<w.Tick)copy.Advance();
            Check(n.Amount(Resource.Tools)>=1&&copy.Save()==w.Save(),"Forge output");
        }
        Console.WriteLine("Paid forge, reservation, delivery to stock and reload passed in both inventory modes.");
        GridTest(rules,seed);
        InsuredRoad(rules,seed);
        Simulation.CheckCare(rules,seed);
        Simulation.CheckTradeDeposits(rules,seed);
    }

    private static void InsuredRoad(Balance rules,int seed)
    {
        var w=Era(rules,seed,10,true);
        var n=w.State.Nations[0];
        var k=w.Studies(0);
        var home=w.State.Buildings.Values.Single(s=>s.Kind==BuildingKind.TownHall);
        var bank=Build(w,BuildingKind.Bank);
        var store=Build(w,BuildingKind.Warehouse);
        w.ResumeHeldWorkers(0,w.State.Citizens.Keys.ToArray());
        k.CoverFreight=true;
        Until(w,()=>w.State.Citizens.Values.Any(c=>c.Workplace==bank.Id&&c.Activity==Activity.Working),8,"Bank attendance");
        var worker=w.State.Citizens.Values.First(c=>c.Workplace!=bank.Id&&w.CanOrder(c,0));
        Check(w.AssignFreight(0,[worker.Id],home.Id,store.Id,Resource.Wood,0,32)==1,"Road order");
        Until(w,()=>worker.Freight?.Cover>0,5,"Insurance registration");
        var prior=n.Amount(Resource.Gold);
        var clone=Simulation.Load(rules,w.Save());
        worker.Health=0;
        clone.State.Citizens[worker.Id].Health=0;
        Until(w,()=>!w.State.Citizens.ContainsKey(worker.Id),2,"Carrier loss");
        while(clone.Tick<w.Tick)clone.Advance();
        Check(k.Claims==1&&k.Policies==1&&k.Premiums==0&&k.ClaimsPaid==1&&n.Amount(Resource.Gold)==prior+1&&
            clone.Save()==w.Save(),$"Shipment loss {k.Claims}/{k.Policies}, balance {k.Premiums}, paid {k.ClaimsPaid}, gold {prior} to {n.Amount(Resource.Gold)}, equal {clone.Save()==w.Save()}, alive {w.State.Citizens.ContainsKey(worker.Id)}");
        Console.WriteLine("Bank received a premium for a registered load. Loss paid once within fund balance after reload.");
    }
    private static void GridTest(Balance rules,int seed)
    {
        // Isolate a paid launch in a final-Age start with ample commissioning stock.
        var w=Era(rules,seed,16);
        var n=w.State.Nations[0];
        n.Stock[(int)Resource.Steel]+=20;n.Stock[(int)Resource.Tools]+=10;
        var port=w.State.Buildings.Values.Single(b=>b.Kind==BuildingKind.Spaceport);
        var plant=Build(w,BuildingKind.PowerStation);
        w.ResumeHeldWorkers(0,w.State.Citizens.Keys.ToArray());
        Check(w.SetFactoryPause(0,plant.Id,true),"Power station pause");
        var launch=Simulation.Works.Single(o=>o.Study=="satellites");
        float fuel=n.Amount(Resource.Fuel);
        var error=w.OrderWorks(0,port,launch);
        Check(error==null&&n.Amount(Resource.Fuel)==fuel-6,error??"Fuel reservation");
        int day=w.Day;
        Until(w,()=>w.Day>=day+2,3,"Blackout");
        Check(port.Design!.Steps==0&&!w.Connected(port)&&port.Design.Order==launch.Study,"Outage lost funds or granted power");
        Evidence(w,"blackout");
        Check(w.SetFactoryPause(0,plant.Id,false),"Restore supply");
        Until(w,()=>port.Design.Steps==1,8,"Power return");
        Evidence(w,"powered");
        var cancelled=Simulation.Load(rules,w.Save());
        var treasury=cancelled.State.Nations[0];
        float paidFuel=treasury.Amount(Resource.Fuel);
        Check(!cancelled.CancelWorks(1,port.Id)&&cancelled.CancelWorks(0,port.Id)&&!cancelled.CancelWorks(0,port.Id)&&
            treasury.Amount(Resource.Fuel)==paidFuel+4.5f&&cancelled.Studies(0).RelayUntil==0,"Paid partial shift cancellation");
        var clone=Simulation.Load(rules,w.Save());
        Until(w,()=>w.Studies(0).RelayUntil>w.Day,12,"Launch window");
        while(clone.Tick<w.Tick)clone.Advance();
        Check(port.Design.Order==""&&w.Studies(0).RelayUntil==w.Day+24&&w.Save()==clone.Save(),"Orbital service");
        Evidence(w,"orbit");
        n.Stock[(int)Resource.Fuel]+=75;
        n.Stock[(int)Resource.Iron]+=14;
        void Operate(string key)
        {
            // This isolated grid has no farms. Keep the crew supplied for each trial.
            n.Stock[(int)Resource.Food]=100;
            var why=w.OrderWorks(0,port,Simulation.Works.Single(o=>o.Study==key));
            Check(why==null,key+" "+why);
            Until(w,()=>port.Design.Order=="",10,key);
        }
        var raw=n.Amount(Resource.Iron);
        Operate("orbital-construction");
        Operate("orbital-freight");
        Evidence(w,"pod");
        var returnPath=Simulation.Load(rules,w.Save());
        var pad=returnPath.State.Buildings[port.Id];
        Check(returnPath.RecoverPod(0,pad)==null&&returnPath.RecoverPod(0,pad)!=null&&
            returnPath.State.Nations[0].Amount(Resource.Iron)==raw,"Double cargo return");
        Check(w.WorksProblem(0,port,Simulation.Works.Single(o=>o.Study=="orbital-freight"))!=null,"Double load");
        var steel=n.Amount(Resource.Steel);
        Operate("orbital-industry");
        Check(n.Amount(Resource.Steel)==steel+3&&w.RecoverPod(0,port)!=null&&n.Amount(Resource.Iron)==raw-4,"Cargo accounting");
        Check(w.InstallCell(0,port)==null&&w.InstallCell(0,port)!=null,"Cell construction");
        Operate("orbital-solar");
        var standby=Simulation.Load(rules,w.Save());
        var offline=standby.State.Buildings[port.Id];
        offline.Design!.SolarUntil=standby.Day;
        Check(standby.SetFactoryPause(0,plant.Id,true),"Disconnect cell");
        int start=standby.Day;
        Until(standby,()=>standby.Day>start,2,"On cell");
        Check(standby.Connected(offline)&&offline.Design.Charge==0,"Stored supply");
        Until(standby,()=>standby.Day>start+1,2,"Run-down");
        Check(!standby.Connected(offline),"Infinite reserve");
        Check(w.SetFactoryPause(0,plant.Id,true),"Second shutdown");
        day=w.Day;
        Until(w,()=>w.Day>=day+2,3,"Solar service");
        Check(w.Connected(port)&&port.Design.SolarUntil>w.Day,"No solar power");
        Console.WriteLine("Orbital platform, limited payload, recall, refining and solar back-up passed.");
        Console.WriteLine("Paid relay paused in blackout, resumed after power return and launched for 24 days. Reload matched.");
    }
}
