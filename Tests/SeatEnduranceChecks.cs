using System.Text.Json;
using Sovereign.Core;

// No seed money, artificial treaties, handoffs or score edits. Step whole days
// including population, the labour planner, diplomacy and political reviews.
internal static class SeatEnduranceChecks
{
    public static void Run(Balance rules,bool generations)
    {
        var released=Campaign(rules,generations);
        // This measurement has no campaign variables in the stack frame. In
        // particular, a JIT root for the last Save() cannot inflate the result.
        long live=GC.GetTotalMemory(true);
        var memory=GC.GetGCMemoryInfo();
        long large=memory.GenerationInfo.Length>3?
            memory.GenerationInfo[3].SizeAfterBytes-memory.GenerationInfo[3].FragmentationAfterBytes:0;
        int held=released.Count(x=>x.IsAlive);
        Console.WriteLine($"After campaign release · {live} managed bytes · {large} live on large object heap · {held}/{released.Length} final references reachable.");
        if(held!=0)throw new InvalidOperationException("An annual checkpoint or final world survived campaign teardown.");
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference[] Campaign(Balance rules,bool generations)
    {
        const int seed=12164;
        int years=generations?96:12,checkpoints=0;
        int[] ids=generations?[1,121]:[1,121,381,736];
        var profiles=rules.Nations.CampaignProfiles(ids.Length,seed,false);
        for(int i=0;i<ids.Length;i++)
        {
            var entry=rules.Nations.Governments.Single(pair=>pair.Value.CatalogueNumber==ids[i]);
            profiles[i]=profiles[i] with {Government=entry.Key,Traits=[]};
        }
        var settings=new WorldSettings(MapSize.Large,ids.Length,Diplomacy:true,LivingPopulation:true,
            Ages:new AgesSettings(),RoyalLegacy:true,CharterVictories:true);
        var game=Simulation.New(rules,seed,profiles,settings,true);
        // Observe ownership across annual reloads without retaining worlds or save strings.
        // Skip the two newest iterations to exclude locals still live in the JIT frame.
        var oldWorlds=new Queue<(WeakReference World,WeakReference Snapshot)>();
        int checkedPairs=0,heldWorlds=0,heldSaves=0;
        void CheckRetention()
        {
            while(oldWorlds.Count>2)
            {
                var old=oldWorlds.Dequeue();checkedPairs++;
                if(old.World.IsAlive)heldWorlds++;
                if(old.Snapshot.IsAlive)heldSaves++;
            }
        }
        var activity=new int[ids.Length];
        var occupied=new int[ids.Length];
        var terms=new int[ids.Length];
        var age=new int[ids.Length];
        var families=new Dictionary<int,int>();
        int generation=0,maxAccounts=0,maxHistory=0;
        bool royalTransfer=false;
        int firstBytes=0,peakBytes=0,lastBytes=0;
        long peakManaged=0,peakRetained=0;
        static string Budget(Simulation game,Nation n)
        {
            if(game.InspectTreasury(-1,n.Id) is not {} p)return "";
            int Sites(BuildingKind kind)=>game.State.Buildings.Values.Count(b=>b.Nation==n.Id && b.Complete && b.Kind==kind);
            int traders=game.State.Buildings.Values.Where(b=>b.Nation==n.Id && b.Kind==BuildingKind.Marketplace).Sum(b=>game.Workers(b.Id));
            return $" · {game.StudySummary(n.Id)} · schools {Sites(BuildingKind.School)} {game.GateProgress(n.Id).Summary} "+
                $" · market {Sites(BuildingKind.Marketplace)} traders {traders} ledger {n.Research.Completed.Contains("ledger-books")} studying {n.Research.Queue.FirstOrDefault()} wood {n.Amount(Resource.Wood):0.#} camps {Sites(BuildingKind.LumberCamp)} stone {n.Amount(Resource.Stone):0.#} quarries {Sites(BuildingKind.Quarry)}"+
                $" · daily tax {p.WageTax:0.##} trade {p.OutsideSales:0.##} other income {p.OtherReceipts:0.##} payroll {p.Payroll:0.##} upkeep {p.Upkeep:0.##} other spending {p.OtherSpending:0.##} unpaid {n.MissedPay?.Sum(x=>x.Amount)??0:0.##} tax rate {n.Tax:0.##} approval {n.Ministry.Approval} buildings {game.State.Buildings.Values.Count(b=>b.Nation==n.Id)}";
        }
        var obstacles=new Dictionary<string,int>();
        string lastCourt="";
        static string Detail(SeatState s,params string[] keys)=>string.Join(" ",keys.Select(k=>k+"="+s.Read(k)));
        for(int day=0;day<years*CampaignDate.DaysPerYear;day++)
        {
            int before=game.Day;
            int ticks=(int)(rules.TickRate*rules.SecondsPerDay);
            for(int i=0;i<ticks;i++)game.Advance();
            if(game.Day!=before+1)throw new InvalidOperationException($"Day stalled at {before}.");
            foreach(var n in game.State.Nations.Take(ids.Length))
            {
                int i=n.Id;
                var seat=n.Seat;
                seat.Validate(game.Day,ids[i]);
                if(!double.IsFinite(n.Treasury) || n.Treasury<0 || game.CurrentAge(i)<age[i] ||
                    n.Ministry.History.Count>64 || n.AbsorbedBy==null && seat.Reviewed<before)
                    throw new InvalidOperationException($"Invalid treasury, progress or reviews at {before}, #{ids[i]}.");
                age[i]=game.CurrentAge(i);
                if(seat.Acted==before)activity[i]++;
                if(seat.Project is {Active:true})occupied[i]++;
                bool change=n.Leader!=null && terms[i]!=n.Leader.Sequence;
                if(n.Leader!=null)terms[i]=Math.Max(terms[i],n.Leader.Sequence);
                if(seat.Number==1 && game.LegacyProgress(i) is {} objective)
                {
                    if(change && lastCourt!="")Console.WriteLine("Final court · "+lastCourt);
                    string hold=objective.Obstacle??"clear";
                    obstacles[hold]=obstacles.GetValueOrDefault(hold)+1;
                    lastCourt=$"day {before} term {terms[i]} ruler {n.Leader?.Citizen} heir {n.Ministry.CrownHeir} · {objective.Milestones} · "+
                        $"{objective.Count} rulers, {objective.Days} days, {objective.ReignDays} this term, {objective.Streak} consecutive · {hold} · "+
                        Detail(seat,"consort","unions","nobles","claimPhase","houseBearer","mourning","sequestered");
                    if(change||before%CampaignDate.DaysPerYear==0)Console.WriteLine("Court · "+lastCourt+" · "+game.LegacyDiagnostic(i));
                }
                if(seat.Number==121 && (change||before%CampaignDate.DaysPerYear==0))
                    Console.WriteLine($"Fiefs · {before} · "+Detail(seat,"lord0","lord1","met0","met1","levies","default","ratifications","homage0","homage1","arrearsF0","arrearsF1"));
                if(seat.Number==381 && before%12==0)
                    Console.WriteLine($"Club · {before} · {n.Treasury:0.#} gold, reserve {seat.Reserve} · "+
                        Detail(seat,"fans","player0","player1","player2","sponsorsKept","income","fees","titles","international","wins","losses")+Budget(game,n));
                maxAccounts=Math.Max(maxAccounts,seat.Accounts.Count);
                maxHistory=Math.Max(maxHistory,seat.Log.Count);
            }
            foreach(var resident in game.State.Citizens.Values)
            {
                if(families.ContainsKey(resident.Id))continue;
                int depth=resident.Parent>0?families.GetValueOrDefault(resident.Parent)+1:0;
                families.Add(resident.Id,depth);
                generation=Math.Max(generation,depth);
            }
            if((day+1)%CampaignDate.DaysPerYear!=0)continue;
            var saved=game.Save();
            lastBytes=System.Text.Encoding.UTF8.GetByteCount(saved);
            if(firstBytes==0)firstBytes=lastBytes;
            peakBytes=Math.Max(lastBytes,peakBytes);
            peakManaged=Math.Max(peakManaged,GC.GetTotalMemory(false));
            var next=Simulation.Load(rules,saved);
            var sovereign=game.State.Nations[0];
            if(!royalTransfer && generations && sovereign.Ministry.CrownHeir>0 && sovereign.Seat.Read("consort")>0 &&
                sovereign.Seat.Statutes.Count>0 && game.CheckCharter(0,Government.Parliamentary)==null)
            {
                var fork=Simulation.Load(rules,saved);
                if(fork.AdoptCharter(0,Government.Parliamentary) is {} issue)throw new InvalidOperationException(issue);
                var other=Simulation.Load(rules,fork.Save()).State.Nations[0];
                var register=other.Seat.Transitions!.Last();
                if(register.Consort!=sovereign.Seat.Read("consort") || register.Heir!=sovereign.Ministry.CrownHeir ||
                    register.Citizen!=sovereign.Leader!.Citizen || other.Leader!.Citizen!=register.Citizen ||
                    other.Ministry.Current!.Title!=register.NewTitle || other.Seat.Read("consort")!=0 ||
                    !other.Seat.Statutes.SequenceEqual(sovereign.Seat.Statutes) ||
                    !other.Ministry.Cabinet.SequenceEqual(sovereign.Ministry.Cabinet) ||
                    Math.Abs(sovereign.Treasury-other.Treasury-Simulation.TransitionGold)>.001)
                    throw new InvalidOperationException("Unfunded constitutional branch lost an office or obligation.");
                Console.WriteLine($"Natural transfer branch · day {game.Day} · ruler {register.Citizen} · consort {register.Consort} · heir {register.Heir} · {other.Seat.Statutes.Count} laws · {register.Ministers} ministers.");
                royalTransfer=true;
            }
            static string Register(Nation n)=>JsonSerializer.Serialize(new {
                n.Leader,n.Seat.Legacy,n.Seat.Distinctions,n.Seat.WorksOrder,n.Seat.Project,
                n.Seat.Accounts,n.Seat.Log,n.Seat.Honours,n.Ministry.History,n.Seat.Office});
            foreach(var n in game.State.Nations.Take(ids.Length))
            {
                var other=next.State.Nations[n.Id];
                if(Register(n)!=Register(other) || next.CurrentAge(n.Id)!=game.CurrentAge(n.Id) ||
                    next.Population(n.Id)!=game.Population(n.Id))
                    throw new InvalidOperationException($"Changed institutions after day {day+1}, #{n.Seat.Number}.");
            }
            oldWorlds.Enqueue((new(game.State),new(saved)));
            game=next;
            checkpoints++;
            // Only the standalone endurance process forces collections. This
            // measures the managed heap including the checkpoint and harness.
            if(checkpoints==1 || checkpoints%8==0 || checkpoints==years || generations && terms.All(t=>t>=3) && game.LegacyProgress(0)?.Complete==true)
            {
                long retained=GC.GetTotalMemory(true);
                var memory=GC.GetGCMemoryInfo();
                // Report the large object heap separately. Save strings, arrays
                // and serializer buffers can dwarf the simulation's object graph.
                if(memory.GenerationInfo.Length>3)
                {
                    var large=memory.GenerationInfo[3];
                    Console.WriteLine($"Large object heap · year {checkpoints} · {large.SizeAfterBytes-large.FragmentationAfterBytes} live bytes · {large.FragmentationAfterBytes} fragmented · UTF8 checkpoint {lastBytes}.");
                }
                CheckRetention();
                peakRetained=Math.Max(peakRetained,retained);
                Console.WriteLine($"Live heap · year {checkpoints} · {retained} bytes · {game.State.Citizens.Count} residents.");
            }
            Console.WriteLine($"Day {day+1} · population {game.State.Citizens.Count} · ages {string.Join("/",age)} · "+
                $"decisions {string.Join("/",activity)} · terms {string.Join("/",terms)} · project days {string.Join("/",occupied)} · "+
                $"parent depth {generation} · treaties {game.State.Treaties.Count} · wars {game.State.Wars.Count}.");
            if(generations && terms.All(t=>t>=3) && game.LegacyProgress(0)?.Complete==true)break;
        }
        Console.WriteLine($"Annual observations · save UTF8 bytes first {firstBytes}, peak {peakBytes}, last {lastBytes} · peak sampled managed bytes {peakManaged} · peak after full collection {peakRetained}.");
        Console.WriteLine($"Old checkpoint probes · {checkedPairs} pairs · {heldWorlds} prior states and {heldSaves} save strings still reachable after collection.");
        if(generations && !royalTransfer)Console.WriteLine("No opportunity for a constitutional branch with an heir, consort and laws.");
        foreach(var pair in obstacles)Console.WriteLine($"Legacy days · {pair.Value} · {pair.Key}");
        if(generations && terms.Any(t=>t<2))throw new InvalidOperationException("Hereditary succession not observed for both rulers.");
        if(activity.Sum()==0)throw new InvalidOperationException("No institution acted.");
        foreach(var n in game.State.Nations.Take(ids.Length))
            Console.WriteLine($"#{n.Seat.Number:000} · {game.Population(n.Id)} citizens · {n.Treasury:0.##} gold · "+
                $"{n.Seat.Honours.Count} honours · {n.Seat.Legacy?.Victories.Count??0} dynastic and {n.Seat.Distinctions?.Awards.Count??0} charter victories.");
        Console.WriteLine($"{checkpoints} annual checkpoints · peak {maxAccounts} accounts and {maxHistory} minutes · {families.Count} individual residents observed.");
        // Include the final iteration and both years previously excluded as
        // possible stack roots. These handles cannot keep the targets alive.
        var handles=oldWorlds.SelectMany(x=>new[]{x.World,x.Snapshot}).ToList();
        handles.Add(new WeakReference(game));
        handles.Add(new WeakReference(game.State));
        if(generations)
        {
            // Limit instrumentation to two warm round trips once the timed
            // campaign has finished. The listener records only numeric IDs.
            using var probe=new CheckpointBuffers();
            for(int i=0;i<2;i++)
            {
                string checkpoint=game.Save();
                var fresh=Simulation.Load(rules,checkpoint);
                if(fresh.Day!=game.Day || fresh.State.Citizens.Count!=game.State.Citizens.Count)
                    throw new InvalidOperationException("Closing checkpoint changed on reload.");
                handles.Add(new WeakReference(checkpoint));
                handles.Add(new WeakReference(fresh.State));
            }
            probe.Report();
        }
        return handles.ToArray();
    }

    private sealed class CheckpointBuffers : System.Diagnostics.Tracing.EventListener
    {
        private readonly List<(int Id,int Size,string Name)> _large=new();
        protected override void OnEventSourceCreated(System.Diagnostics.Tracing.EventSource source)
        {
            if(source.Name=="System.Buffers.ArrayPoolEventSource")
                EnableEvents(source,System.Diagnostics.Tracing.EventLevel.Verbose);
        }
        protected override void OnEventWritten(System.Diagnostics.Tracing.EventWrittenEventArgs e)
        {
            // A base constructor can enable an existing source before our
            // fields are initialised. Do no formatting on this callback.
            if(_large==null || e.EventName is not ("BufferRented" or "BufferReturned" or "BufferAllocated") ||
                e.Payload is not {Count:>=2} data || data[0] is not int id || data[1] is not int size || size<1048576)return;
            lock(_large)if(_large.Count<1024)_large.Add((id,size,e.EventName));
        }
        public void Report()
        {
            (int Id,int Size,string Name)[] entries;
            lock(_large)entries=_large.ToArray();
            foreach(var group in entries.GroupBy(x=>x.Size).OrderBy(x=>x.Key))
            {
                int Count(string name)=>group.Count(x=>x.Name==name);
                Console.WriteLine($"Warm pooled buffers · {group.Key} elements · {group.Select(x=>x.Id).Distinct().Count()} IDs · "+
                    $"{Count("BufferRented")} rents · {Count("BufferReturned")} returns · {Count("BufferAllocated")} allocations.");
            }
        }
    }
}
