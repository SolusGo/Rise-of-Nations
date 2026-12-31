using Sovereign.Core;

internal static class SeatSeasonChecks
{
    // Run real simulation ticks, including meals, AI orders, succession, laws and labour.
    // Keep each batch in memory, save after the first season and resume for a second.
    internal static void Run(Balance rules)
    {
        var all=rules.Nations.Governments.OrderBy(p=>p.Value.CatalogueNumber).ToArray();
        var noDecision=new List<int>();
        var faults=new List<string>();
        var holds=new Dictionary<int,Dictionary<string,int>>();
        void Observe(Nation n,string reason)
        {
            if(!holds.TryGetValue(n.Seat.Number,out var counts))holds.Add(n.Seat.Number,counts=new());
            counts[reason]=counts.GetValueOrDefault(reason)+1;
        }
        int worlds=0,checkedSeats=0,decisions=0,repeat=0,crises=0,turnovers=0;
        foreach(var group in all.Chunk(20))
        {
            try
            {
                int seed=853+worlds;
                var profiles=rules.Nations.CampaignProfiles(group.Length,seed,false);
                for(int i=0;i<profiles.Length;i++)
                {
                    var rule=group[i].Value;
                    var traits=new List<NationTrait>();
                    foreach(var id in rule.SignatureTraits.Reverse())
                        if(traits.Count<4 && traits.All(t=>rules.Nations.Compatible(t,id)))traits.Add(id);
                    profiles[i]=profiles[i] with { Government=group[i].Key, Traits=traits.ToArray(),
                        FounderPortrait=1+rule.CatalogueNumber%256,NationalStory="Founding entry "+rule.CatalogueNumber };
                }
                var world=new WorldSettings(MapSize.Huge,group.Length,Diplomacy:true,Food:new FoodSettings());
                var sim=Simulation.New(rules,seed,profiles,world,true);
                sim.OnDecisionHold=Observe;
                var actions=new int[group.Length];
                foreach(var n in sim.State.Nations)n.SetTreasury(120);
                for(int season=0;season<2;season++)
                {
                    for(int d=0;d<6;d++)
                    {
                        int before=sim.Day;
                        for(int tick=0;tick<(int)(rules.TickRate*rules.SecondsPerDay);tick++)sim.Advance();
                        if(sim.Day!=before+1)throw new InvalidOperationException("Incomplete day.");
                        foreach(var n in sim.State.Nations.Take(group.Length))
                        {
                            var s=n.Seat;
                            int id=group[n.Id].Value.CatalogueNumber;
                            s.Validate(sim.Day,id);
                            if(n.Treasury<0||!double.IsFinite(n.Treasury)||s.Reviewed<before && n.AbsorbedBy==null)
                                throw new InvalidOperationException($"#{id} unreviewed or invalid treasury on day {sim.Day}.");
                            if(s.Acted==before)actions[n.Id]++;
                            if(sim.SeatOptions(n.Id).Crisis!=null)crises++;
                        }
                    }
                    var copy=Simulation.Load(rules,sim.Save());
                    foreach(var n in copy.State.Nations.Take(group.Length))
                    {
                        var original=sim.State.Nations[n.Id];
                        if(n.Profile!.FounderPortrait!=profiles[n.Id].FounderPortrait||n.Profile.NationalStory!=profiles[n.Id].NationalStory ||
                           n.Seat.Acted!=original.Seat.Acted || !n.Seat.Accounts.SequenceEqual(original.Seat.Accounts) ||
                           !n.Seat.Honours.SetEquals(original.Seat.Honours) || !n.Seat.Log.SequenceEqual(original.Seat.Log))
                            throw new InvalidOperationException($"#{n.Seat.Number} lost personal or government history on reload.");
                    }
                    sim=copy;
                    sim.OnDecisionHold=Observe;
                }
                for(int i=0;i<group.Length;i++)
                {
                    if(actions[i]==0)noDecision.Add(group[i].Value.CatalogueNumber);
                    if(actions[i]>1)repeat++;
                    if(sim.State.Nations[i].Leader?.Sequence>1)turnovers++;
                    decisions+=actions[i];checkedSeats++;
                }
                worlds++;
            }
            catch(Exception e)
            {
                faults.Add($"#{group[0].Value.CatalogueNumber}–{group[^1].Value.CatalogueNumber} · {e}");
            }
        }
        Console.WriteLine($"AI review · {checkedSeats} governments in {worlds} worlds · twelve days and two reloads per world · {decisions} choices · {repeat} repeated · {turnovers} successions · {crises} crisis observations.");
        Console.WriteLine($"No decision within twelve days ({noDecision.Count}) · {string.Join(", ",noDecision)}");
        foreach(int id in noDecision)
        {
            var counts=holds.GetValueOrDefault(id);
            Console.WriteLine($"#{id:000} · {counts?.Values.Sum()??0} skipped reviews · "+
                (counts==null?"No delegation opportunity":string.Join(" / ",counts.OrderByDescending(x=>x.Value).Select(x=>$"{x.Value}× {x.Key}"))));
        }
        if(faults.Count>0)throw new InvalidOperationException(string.Join(Environment.NewLine,faults));
        if(checkedSeats!=765||repeat<all.Length/2)throw new InvalidOperationException("Too few governments made repeat decisions.");
        LongReview(rules);
    }

    private static void LongReview(Balance rules)
    {
        int[] ids=[266,1,659,765];
        var profiles=rules.Nations.CampaignProfiles(ids.Length,58,false);
        for(int i=0;i<ids.Length;i++)
            profiles[i]=profiles[i] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==ids[i]).Key,
                Traits=[],FounderName=$"Founder {ids[i]}",FounderPortrait=256,NationalStory="A town on the estuary."};
        var sim=Simulation.New(rules,58,profiles,new WorldSettings(MapSize.Huge,ids.Length,Diplomacy:true),true);
        int days=4*CampaignDate.DaysPerYear,actions=0,changes=0,peak=0;
        foreach(var n in sim.State.Nations)n.SetTreasury(150);
        for(int t=0;t<days;t++)
        {
            int today=sim.Day;
            while(sim.Day==today)sim.Advance();
            foreach(var n in sim.State.Nations.Take(ids.Length))
            {
                if(n.Ministry.History.Count>64 || n.Seat.Log.Count>80 || n.Seat.Polls.Count>30 || n.Seat.Accounts.Count>128)
                    throw new InvalidOperationException($"#{n.Seat.Number} exceeded the register limits on day {today}.");
                if(today==n.Seat.Acted)actions++;
                if(n.Leader?.SinceDay==today && n.Leader.Sequence>1)changes++;
                peak=Math.Max(peak,n.Seat.Log.Count);
                n.Seat.Validate(sim.Day,ids[n.Id]);
            }
            if((t+1)%CampaignDate.DaysPerYear==0)
            {
                var copy=Simulation.Load(rules,sim.Save());
                foreach(var n in sim.State.Nations.Take(ids.Length))
                {
                    var other=copy.State.Nations[n.Id];
                    if(!other.Seat.Log.SequenceEqual(n.Seat.Log)||other.Leader!=n.Leader ||
                        !n.Ministry.History.Select(a=>a.Citizen).SequenceEqual(other.Ministry.History.Select(a=>a.Citizen)))
                        throw new InvalidOperationException($"#{n.Seat.Number} succession or ledger drift after year {(t+1)/CampaignDate.DaysPerYear}.");
                }
                sim=copy;
            }
        }
        if(actions==0)throw new InvalidOperationException("No actions in the multi-year campaign.");
        Console.WriteLine($"Four years · {days} days, four annual reloads, {actions} decisions, {changes} changes of term, peak {peak} ledger entries, {sim.State.Citizens.Count} residents.");
    }
}
