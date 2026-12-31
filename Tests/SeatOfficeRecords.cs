namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckOfficeRecords(Balance rules)
    {
        var sample=new RuralTrial(RuralStart(rules,56));
        sample.S.Set("permits",9);sample.S.Legitimacy=40;
        sample.Act("waiver");
        var history=sample.S.Log;
        int index=history.FindLastIndex(x=>x.Decision!=null);
        var entry=history[index];
        sample.Need(entry.Decision is {Government:56,Fee:0,NetGold:0,Trust:0,Legitimacy:-4},"Waiver authority missing.");
        int count=history.Count;
        sample.Need(sample.Sim.DecideSeat(0,"registry")!=null&&count==history.Count,"Rejected decision added history.");
        history[index]=entry with{Decision=null};
        sample.Need(Load(rules,sample.Sim.Save()).State.Nations[0].Seat.Log[index].Decision==null,"Invented historical charges.");
        var original=entry.Decision!;
        foreach(var bad in new[]{original with{Government=0},original with{Term=0},original with{Leader=-1},
            original with{Trust=101},original with{Legitimacy=-101},original with{NetGold=1e19},original with{Fee=-4}})
        {
            history[index]=entry with{Decision=bad};bool refused=false;
            try{Load(rules,sample.Sim.Save());}catch(InvalidDataException){refused=true;}
            sample.Need(refused,"Invalid decision receipt reloaded.");
        }
        history[index]=entry;
        for(int i=0;i<92;i++)
        {
            sample.Next();sample.Act("route");
        }
        // Crisis minutes and reports of withdrawn appeals share the same 80 slots.
        var decisions=history.Where(x=>x.Decision!=null).ToArray();
        sample.Need(history.Count==80&&history[0].Day>entry.Day&&decisions.Length>0&&decisions[^1].Day==sample.Sim.Day&&
            decisions.All(x=>x.Decision!.Government==56&&x.Decision.Fee==0&&x.Decision.NetGold==0),"History did not evict the oldest minutes or retain the final decision.");
        sample.Need(Load(rules,sample.Sim.Save()).State.Nations[0].Seat.Log.SequenceEqual(history),"History changed on migration.");

        int worlds=0,records=0,skipped=0,governments=0;
        foreach(var batch in rules.Nations.Governments.OrderBy(x=>x.Value.CatalogueNumber).Chunk(20))
        {
            int seed=16940+worlds++;
            var profiles=rules.Nations.CampaignProfiles(batch.Length,seed,false);
            for(int i=0;i<batch.Length;i++)
                profiles[i]=profiles[i] with{Government=batch[i].Key,Traits=[batch[i].Value.SignatureTraits[0]]};
            var start=New(rules,seed,profiles,new WorldSettings(MapSize.Huge,batch.Length,LocalStores:worlds%2==0,Food:new FoodSettings(),Diplomacy:true));
            string state=start.Save();
            var manual=Load(rules,state);var delegated=Load(rules,state);
            governments+=batch.Length;
            for(int d=0;d<4;d++)
            {
                foreach(var nation in manual.State.Nations)
                {
                    var n=delegated.State.Nations[nation.Id];
                    var pick=manual.RecommendDecision(nation,manual.SeatOptions(nation.Id),out _);
                    if(pick!=null)
                    {
                        if(manual.DecideSeat(nation.Id,pick.Id)!=null)
                            throw new InvalidOperationException($"Manual choice rejected #{nation.Seat.Number} {pick.Id}.");
                        records++;
                    }
                    else skipped++;
                    bool prior=n.Seat.DelegateActions;n.Seat.DelegateActions=true;
                    delegated.RunDelegation(n,delegated.SeatOptions(n.Id));n.Seat.DelegateActions=prior;
                    if(!nation.Seat.Log.SequenceEqual(n.Seat.Log))
                        throw new InvalidOperationException($"History split #{n.Seat.Number}, day {manual.Day}, choice {pick?.Id}.");
                }
                for(int tick=0;tick<(int)(rules.SecondsPerDay*rules.TickRate);tick++){manual.Advance();delegated.Advance();}
                string current=manual.Save();
                if(current!=delegated.Save())throw new InvalidOperationException($"Campaign split on seed {seed}, day {manual.Day}.");
                if(d%2==1){manual=Load(rules,current);delegated=Load(rules,current);}
            }
        }
        if(governments!=765||records+skipped!=3060)throw new InvalidOperationException("Missing government histories.");
        Console.WriteLine($"Decision records · {worlds} paired worlds, {governments} governments, {records} decisions, {skipped} abstentions, four days, two reloads. Seven malformed receipts rejected.");
    }
}
