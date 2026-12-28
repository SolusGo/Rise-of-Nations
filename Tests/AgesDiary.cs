using Sovereign.Core;

// Opt-in observation only. Nothing in the world, including its random streams,
// depends on a report. Capture the same boundaries in scripted and AI campaigns.
internal sealed class AgesDiary
{
    private sealed class Entry
    {
        public int Day, FirstAge, Lag, UnfundedIntervals;
        public double Cash, Work;
        public Dictionary<string,long> FirstQueued=new();
        public Dictionary<string,int> Idle=new();
        public HashSet<string> Known=[];
        public HashSet<string> Paid=[];
        public List<double> FundingDays=[];
        public List<int> Ages=[];
    }

    private readonly Dictionary<int,Entry> entries=[];
    private readonly HashSet<string> known=[];
    private readonly List<object> days=[];
    private readonly double dayTicks;
    private readonly int start;
    private readonly Simulation world;

    public AgesDiary(Simulation w)
    {
        if(!w.HasAges)throw new ArgumentException("A campaign diary requires an Ages world.");
        world=w;
        dayTicks=w.Rules.TickRate*w.Rules.SecondsPerDay;
        start=w.Day;
        foreach(var n in w.State.Nations)Register(n);
    }

    private Entry Register(Nation n)
    {
        var e=new Entry {Day=world.Day,FirstAge=world.CurrentAge(n.Id),Cash=n.Amount(Resource.Gold),
            Work=n.Research.Progress.Values.Sum(),Known=[..n.Research.Completed],Paid=[..n.Research.Funded]};
        e.Ages.Add(e.FirstAge);
        known.UnionWith(e.Known);
        entries.Add(n.Id,e);
        return e;
    }

    public void BeforeTick()
    {
        foreach(var n in world.State.Nations)
        {
            var e=entries.GetValueOrDefault(n.Id)??Register(n);
            if(n.Research.Queue.FirstOrDefault() is not {} key||n.Research.Funded.Contains(key))continue;
            e.FirstQueued.TryAdd(key,world.Tick);
            if(!n.Research.Paused)e.UnfundedIntervals++;
        }
    }

    public void AfterTick()
    {
        int highest=world.State.Nations.Max(n=>world.CurrentAge(n.Id));
        bool boundary=false;
        foreach(var n in world.State.Nations)
        {
            var e=entries.GetValueOrDefault(n.Id)??Register(n);
            var r=n.Research;
            if(r.Funded.Count!=e.Paid.Count)
            {
                foreach(string id in r.Funded)
                    if(e.Paid.Add(id))
                        e.FundingDays.Add((world.Tick-e.FirstQueued.GetValueOrDefault(id,world.Tick))/dayTicks);
                e.Paid.IntersectWith(r.Funded);
            }
            if(e.Day==world.Day)continue;
            boundary=true;
            var k=world.Studies(n.Id);
            var key=r.Queue.FirstOrDefault();
            int age=k.Age,lag=highest-age;
            e.Ages.Add(age);
            e.Lag+=lag;
            var learned=r.Completed.Except(e.Known).ToArray();
            var firsts=learned.Where(id=>!known.Contains(id)).ToArray();
            string? cause=world.ActiveBlock(n.Id);
            double work=r.Progress.Values.Sum();
            if(work==e.Work&&learned.Length==0)
            {
                var reason=r.Paused?"Paused":k.Commissioned||k.LastAttendance==e.Day?"Commission":
                    cause??(key==null?"No queued project":"No credited work");
                e.Idle[reason]=e.Idle.GetValueOrDefault(reason)+1;
            }
            var troops=world.State.Citizens.Values.Where(c=>c.Nation==n.Id&&c.Unit!=null&&c.Health>0).ToArray();
            var companies=world.State.Companies.Values.Where(c=>c.Nation==n.Id).ToArray();
            var treasury=n.Amount(Resource.Gold);
            days.Add(new
            {
                day=world.Day,n.Id,age,entered=k.Entered[age],lag,residents=world.Population(n.Id),n.MealCoverage,
                scholars=world.ResearchStaff(n.Id,Simulation.NeededTier(age)),current=key,cause,work=work-e.Work,
                unfundedDays=e.UnfundedIntervals/dayTicks,treasury,net=treasury-e.Cash,learned,firsts,
                field=r.Completed.GroupBy(t=>AgeBook.Current.ById[t].Field).OrderByDescending(g=>g.Count())
                    .ThenBy(g=>g.Key).Select(g=>g.Key.ToString()).FirstOrDefault(),
                upgrades=world.State.Buildings.Values.Count(b=>b.Nation==n.Id&&b.Improvement?.Kind==ImprovementKind.Renovate),
                rationReceipts=companies.Count(c=>c.LastRationDelivery>0&&world.Tick-c.LastRationDelivery<dayTicks),
                failedDeliveries=companies.Sum(c=>c.FailedDeliveries),soldiers=troops.Length,
                fedAndDeployed=troops.Count(c=>c.Rations>0&&world.ArtilleryReady(c)),
                k.MissionStages,k.Capstone,k.Repeat,k.OperatingDays,victory=world.CampaignProgress(n.Id).Status
            });
            e.Known=[..r.Completed];e.Cash=treasury;e.Day=world.Day;e.Work=work;e.UnfundedIntervals=0;
        }
        // Countries that finished on the same date share the first.
        if(boundary)foreach(var e in entries.Values)known.UnionWith(e.Known);
    }

    public object Report()=>new
    {
        world.State.Seed,world.State.Version,world.State.World,start,through=world.Day,
        nations=entries.Select(pair=>
        {
            var e=pair.Value;
            var ordered=e.Ages.Order().ToArray();
            return new {id=pair.Key,e.FirstAge,medianAge=(ordered[(ordered.Length-1)/2]+ordered[ordered.Length/2])/2.0,
                lastAge=e.Ages[^1],meanLag=(double)e.Lag/Math.Max(1,ordered.Length-1),e.Idle,
                funded=e.FundingDays.Count,meanDaysToPayment=e.FundingDays.Count==0?(double?)null:e.FundingDays.Average()};
        }).ToArray(),days
    };
}
