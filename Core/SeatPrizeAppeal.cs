namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A safe return may require unloading the boarding vessel. Both crews
    // must assent, and ordinary movement and unloading commands are preserved.
    private void PrizeAppeal(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        if(s.Read("prizeDay")<=0 || Day-s.Read("prizeDay")>3 || s.Read("appealed")==s.Read("prizes"))return;
        bool Valid(int key,VesselKind kind)=>State.Vessels.TryGetValue(key,out var v) && v.Health>0 && v.Kind==kind && v.Nation==n.Id;
        int flag=s.Read("prizeFlag"),capture=s.Read("prizeShip");
        if(!Valid(flag,VesselKind.Warship) || !Valid(capture,VesselKind.CargoShip))return;
        var raider=State.Vessels[flag];var prize=State.Vessels[capture];
        var a=LivingCrew(raider);var p=LivingCrew(prize);
        int Voters(Citizen[] crew)=>crew.Count(c=>c.Happiness>=45 && c.UnpaidServiceDays==0);
        int first=Voters(a),second=Voters(p);
        int index=Enumerable.Range(0,raider.Hold.Length)
            .Where(i=>(Resource)i is not (Resource.Gold or Resource.Food) && raider.Hold[i]>=1 && s.Read("flagHold"+i)>=100)
            .OrderByDescending(i=>s.Read("flagHold"+i)).FirstOrDefault(-1);
        int amount=index<0?0:Math.Min(s.Read("flagHold"+index)/100,(int)Math.Min(6,Math.Min(raider.Hold[index],Math.Max(0,CargoLimit(prize)-prize.Hold.Sum()))));
        string article=index<0?"dry cargo":((Resource)index).ToString();
        b.Offer("ballast","Hold a return-cargo ballot",
            $"Ship #{flag} supports {first}/{a.Length}, prize #{capture} supports {second}/{p.Length}. Return {amount} {article} from the warship to the prize for transport. Free deck space in return for one authority. One vote per prize.",
            0,raider.Position.DistanceTo(prize.Position)>5?"Bring both ships within five tiles.":
            s.Legitimacy<1?"Need one authority.":amount==0?"Need spare prize capacity and captured dry cargo on the boarding ship.":
            first*2<=a.Length || second*2<=p.Length?"A majority of paid, willing sailors on each ship must consent.":null,
            raider.Hold.Sum()>=CargoLimit(raider)-1 && s.Legitimacy>55?85:0,()=>{
                raider.Hold[index]-=amount;prize.Hold[index]+=amount;s.Set("appealed",s.Read("prizes"));s.Add("returned",amount);
                PrizeMovement(s,index,amount,true);
                s.Legitimacy=Math.Max(0,s.Legitimacy-1);
                return $"Both crews agreed to stow {amount} {article} on prize #{capture}. No cargo has been landed.";
            });
    }
}
