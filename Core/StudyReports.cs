namespace Sovereign.Core;

public sealed partial class Simulation
{
    public IEnumerable<string> InventoryReservations(Building depot)
    {
        if(!HasAges||!HasLocalInventories||!HasService(State.Nations[depot.Nation],"warehouse-inventory"))yield break;
        foreach(var c in ProjectCarriers().Where(p=>p.Nation==depot.Nation&&p.Health>0&&
            p.Supply is {Collected:false} trip&&trip.Source==depot.Id).OrderBy(p=>p.Id))
        {
            var slot=c.Supply!;
            yield return $"{slot.Quantity:0.#} {slot.Material} reserved for site #{slot.Site} · {c.PersonalName}";
        }
    }

    public string StudySummary(int id)
    {
        var country=State.Nations[id];var k=Studies(id);var r=country.Research;
        var header=AgeBook.Name(k.Age)+"   ·   ";
        if(r.Paused)return header+"Research paused";
        if(k.Ready)return header+"Waiting for the shared frontier";
        if(k.Commissioned)
        {
            if(k.Advancement==AdvancementPolicy.Hold)return header+"Project on hold";
            var count=ResearchStaff(id,NeededTier(k.Age));
            return header+ProjectTitle(id)+"   ·   "+(count==0?"Staff "+StudySiteName(NeededTier(k.Age)):
                Estimate(count,ResearchOutput(id,count),ProjectWork(id)-k.Transition));
        }
        if(r.Queue.Count==0)return header+(k.Advancement==AdvancementPolicy.Hold?"Advancement on hold":
            GateProgress(id).Met?"Ready for "+ProjectTitle(id):"Choose a discovery");
        var key=r.Queue[0];var rule=Rules.Technologies[key];
        var problem=ResearchStatus(id,key);
        return header+rule.Name+"   ·   "+(problem.Length!=0?problem:
            Estimate(ResearchStaff(id,rule.Facility),ResearchRate(id,key),rule.Work-r.Progress.GetValueOrDefault(key)));
        string Estimate(int staff,float rate,float work)
        {
            var daily=rate*Rules.SecondsPerDay;
            return daily>0?$"{staff} studying   ·   {daily:0.#} work/day   ·   ~{Math.Max(.1,work/daily):0.0} days":"No work today";
        }
    }
    public string[] DependentOrders(int id,string remove)
    {
        HashSet<string> lost=[remove];
        var r=State.Nations[id].Research;
        return r.Queue.Concat(Studies(id).Plan).Where(key=>Rules.Technologies[key].Requires.Any(lost.Contains)&&lost.Add(key)).ToArray();
    }
    public string? StudyAdvice(int id)=>NextGoal(State.Nations[id],GateProgress(id))?.Id;
    public string? ActiveBlock(int id)
    {
        var k=Studies(id);
        if(State.Nations[id].Research.Queue.FirstOrDefault() is {} key && !k.Commissioned)
        {
            string reason=ResearchStatus(id,key);
            if(reason.Length>0)return reason;
        }
        if(k.Commissioned&&ResearchStaff(id,NeededTier(k.Age))==0)return "Staff "+StudySiteName(NeededTier(k.Age));
        return null;
    }
}
