using Sovereign.Core;
using System.Diagnostics;

internal static class SeatMatrix
{
    internal static void Run(Balance rules)
    {
        var all=rules.Nations.Governments.OrderBy(pair=>pair.Value.CatalogueNumber).ToArray();
        var active=all.Where(pair=>Simulation.HasSeatMechanics(pair.Value.CatalogueNumber)).ToArray();
        var saved=new HashSet<Government>();
        var rites=new HashSet<string>();
        var waiting=new List<(int Number,string Government,int Age,string Requirements)>();
        int worlds=0, ageCases=0, ageActions=0;
        var followUp=new Dictionary<(int Number,int Age),(int Day,string Action,bool Staffed)>();
        var encoded=new List<double>();
        var decoded=new List<double>();
        double P(List<double> a,double p)=>a.Order().ElementAt((int)((a.Count-1)*p));
        void Batch(KeyValuePair<Government,GovernmentRule>[] entries,int age)
        {
            var setup=rules.Nations.CampaignProfiles(entries.Length,321,false);
            for(int i=0;i<entries.Length;i++)
            {
                var selected=new List<NationTrait>();
                foreach(var trait in entries[i].Value.SignatureTraits.Concat(rules.Nations.SharedTraits))
                {
                    if(selected.Count==NationProfile.TraitLimit)break;
                    if(!selected.Contains(trait) && selected.All(t=>rules.Nations.Compatible(t,trait)))selected.Add(trait);
                }
                setup[i]=setup[i] with {Government=entries[i].Key,Traits=selected.ToArray(),Name=$"Test {entries[i].Value.CatalogueNumber}"};
            }
            var world=new WorldSettings(MapSize.Huge,entries.Length,Diplomacy:true,
                Ages:age>0?new AgesSettings(age,age):null,Food:age>0?new FoodSettings():null);
            var sim=Simulation.New(rules,2412,setup,world,true);
            var started=Stopwatch.GetTimestamp();
            var data=sim.Save();
            encoded.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            started=Stopwatch.GetTimestamp();
            var copy=Simulation.Load(rules,data);
            decoded.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            var deferred=new List<int>();
            worlds++;
            foreach(var n in copy.State.Nations)
            {
                var expected=entries[n.Id];
                if(n.Seat.Number!=expected.Value.CatalogueNumber || n.Profile!.Government!=expected.Key ||
                    !n.Profile.Traits.SequenceEqual(setup[n.Id].Traits) || n.Ministry.Current==null ||
                    copy.CurrentAge(n.Id)!=age || copy.Policy(n.Id).Government.Name!=expected.Value.Name)
                    throw new InvalidOperationException($"Profile, leader or age lost: {expected.Key}, {age}.");
                saved.Add(expected.Key);
                rites.Add(n.Ministry.Current.Ceremony);
                if(age>0)
                {
                    var board=copy.SeatOptions(n.Id);
                    if(board.Choices.Count==0 || board.Achievement==null)
                        throw new InvalidOperationException($"No board at age {age} for {expected.Key}.");
                    ageCases++;
                    var pick=board.Choices.Where(c=>c.Problem==null).MaxBy(c=>c.Priority);
                    if(pick!=null)
                    {
                        double before=n.Treasury;
                        var signer=n.Leader!;
                        if(copy.DecideSeat(n.Id,pick.Id) is {} issue)
                            throw new InvalidOperationException($"Age {age} {expected.Key} refused {pick.Id} · {issue}");
                        if(n.Seat.Acted!=copy.Day || n.Seat.Log.Count==0 || n.Treasury<0 || !double.IsFinite(n.Treasury))
                            throw new InvalidOperationException($"Invalid first action for {expected.Key} at Age {age}.");
                        var receipt=n.Seat.Log.LastOrDefault(x=>x.Decision!=null);
                        if(receipt?.Decision is not {} d||receipt.Subject!=pick.Name||receipt.Day!=copy.Day||
                            !d.IsValid()||d.Fee!=pick.Gold||Math.Abs(d.NetGold-(n.Treasury-before))>.0001||
                            d.Leader!=signer.Citizen||d.Term!=signer.Sequence||d.Government!=expected.Value.CatalogueNumber)
                            throw new InvalidOperationException($"Invalid opening receipt for {expected.Key} at Age {age}.");
                        ageActions++;
                    }
                    else
                    {
                        string reasons=string.Join(" | ",board.Choices.GroupBy(c=>c.Problem)
                            .Select(group=>group.First().Name+" — "+group.Key));
                        deferred.Add(n.Id);
                        waiting.Add((n.Seat.Number,expected.Value.Name,age,reasons));
                    }
                }
            }
            if(age>0)
            {
                var resumed=Simulation.Load(rules,copy.Save());
                foreach(var n in resumed.State.Nations)
                {
                    var source=copy.State.Nations[n.Id].Seat;
                    if(n.Seat.Acted!=source.Acted || !n.Seat.Accounts.SequenceEqual(source.Accounts) ||
                        !n.Seat.Log.SequenceEqual(source.Log) || resumed.CurrentAge(n.Id)!=age)
                        throw new InvalidOperationException($"Lost decision after reload for {n.Seat.Number} at Age {age}.");
                    // Compare the actual decision board, including disabled and paid
                    // actions. The delegates capture different simulations on reload.
                    var original=copy.SeatOptions(n.Id);
                    var restored=resumed.SeatOptions(n.Id);
                    static (string,string,string,int,string?,int) Offer(SeatOption action)=>
                        (action.Id,action.Name,action.Detail,action.Gold,action.Problem,action.Priority);
                    if(original.Title!=restored.Title || original.Briefing!=restored.Briefing ||
                        original.Crisis!=restored.Crisis || original.Achievement!=restored.Achievement ||
                        original.Earned!=restored.Earned ||
                        !original.Choices.Select(Offer).SequenceEqual(restored.Choices.Select(Offer)))
                        throw new InvalidOperationException($"Changed decision board for {n.Seat.Number} at Age {age}.");
                    if(string.IsNullOrWhiteSpace(restored.Title) || string.IsNullOrWhiteSpace(restored.Briefing) ||
                        restored.Briefing.Contains("still in development",StringComparison.OrdinalIgnoreCase) ||
                        restored.Choices.Any(a=>string.IsNullOrWhiteSpace(a.Id) || string.IsNullOrWhiteSpace(a.Name) ||
                            string.IsNullOrWhiteSpace(a.Detail) || a.Gold<0))
                        throw new InvalidOperationException($"Incomplete decision text for {n.Seat.Number} at Age {age}.");
                }
                // Observe early play with normal staffing and treasury. AI can act on
                // its scheduled reviews. Attempt a legal choice at each dawn first.
                if(deferred.Count==0)return;
                var opened=new List<int>();
                int founding=resumed.Day;
                for(int d=1;d<=4 && deferred.Count>0;d++)
                {
                    while(resumed.Day<founding+d)resumed.Advance();
                    foreach(int id in deferred.ToArray())
                    {
                        var n=resumed.State.Nations[id];
                        var option=resumed.SeatOptions(id).Choices.Where(c=>c.Problem==null).MaxBy(c=>c.Priority);
                        bool automatic=n.Seat.Acted>=founding;
                        if(!automatic && option==null)continue;
                        if(!automatic && resumed.DecideSeat(id,option!.Id) is {} issue)
                            throw new InvalidOperationException($"Deferred action rejected at Age {age} · {n.Seat.Number} · {issue}");
                        bool staffed=resumed.State.Buildings.Values.Any(b=>b.Nation==id && b.Kind==BuildingKind.TownHall &&
                            resumed.Workers(b.Id)>0 && resumed.SiteOperational(b));
                        followUp[(entries[id].Value.CatalogueNumber,age)]=(n.Seat.Acted,
                            automatic?"Automatic decision":option!.Name,staffed);
                        deferred.Remove(id);
                        opened.Add(id);
                    }
                }
                var final=Simulation.Load(rules,resumed.Save());
                foreach(int id in opened)
                    if(final.State.Nations[id].Seat.Acted!=resumed.State.Nations[id].Seat.Acted ||
                        !final.State.Nations[id].Seat.Accounts.SequenceEqual(resumed.State.Nations[id].Seat.Accounts))
                        throw new InvalidOperationException($"Lost deferred action at Age {age} for nation {id}.");
            }
        }
        foreach(var group in all.Chunk(20)) Batch(group,0);
        foreach(int age in Enumerable.Range(1,16))foreach(var group in active.Chunk(20))Batch(group,age);
        Console.WriteLine($"{saved.Count} founding governments saved and reloaded in {worlds} worlds. {ageCases} age/interface combinations. {ageActions} immediate actions executed and reloaded with founding resources. {rites.Count} ceremony titles.");
        Console.WriteLine($"Traits {rules.Nations.Traits.Count}, exclusive {rules.Nations.Traits.Values.Count(t=>t.ExclusiveTo!=null)}, shared {rules.Nations.SharedTraits.Length}, synergies {rules.Nations.Synergies.Length}.");
        if(waiting.Count+ageActions!=ageCases)throw new InvalidOperationException("Incomplete Age coverage.");
        Console.WriteLine($"Save ms median {P(encoded,.5):F2} p95 {P(encoded,.95):F2} max {encoded.Max():F2}. Load median {P(decoded,.5):F2} p95 {P(decoded,.95):F2} max {decoded.Max():F2}.");
        static string Csv(string value)=>"\""+value.Replace("\"","\"\"").Replace("\n"," ").Replace("\r"," ")+"\"";
        Console.WriteLine("Number,Government,Age,OpeningRequirements,DecisionDay,Action,StaffedHall");
        foreach(var row in waiting.OrderBy(row=>row.Number).ThenBy(row=>row.Age))
        {
            var test=followUp.GetValueOrDefault((row.Number,row.Age));
            var outcome=test.Day==0?",,":$"{test.Day},{Csv(test.Action)},{test.Staffed}";
            Console.WriteLine($"{row.Number},{Csv(row.Government)},{row.Age},{Csv(row.Requirements)},{outcome}");
        }
    }
}
