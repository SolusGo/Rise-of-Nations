namespace Sovereign.Core;

public sealed partial class Simulation
{
    public string? ProvisionVessel(int owner,int id,bool armour)
    {
        if(!HasAges||!State.Vessels.TryGetValue(id,out var ship)||ship.Nation!=owner||ship.Health<=0||!HasCrew(ship))
            return "Choose a crewed vessel";
        var n=State.Nations[owner];
        if(!HasService(n,armour?"steel-hulls":"maritime-health"))return armour?"Study Steel hulls":"Study Maritime health";
        if(armour?ship.Plating>0:ship.MedicalStores>0)return "Supplies still on board";
        var port=State.Buildings.Values.FirstOrDefault(b=>IsPort(b.Kind)&&Docked(ship,b.Id)!=null);
        if(port==null)return "Dock at an open friendly port";
        Dictionary<Resource,float> price=armour?new(){{Resource.Steel,3},{Resource.Tools,1}}:
            new(){{Resource.Food,4},{Resource.Gold,2}};
        Point door=BuildingEntrance(port);
        if(!armour&&FoodDays(owner,Math.Max(1,Population(owner)))<4)return "Keep four days of food in reserve";
        if(!CanPayNearby(owner,price,door))return armour?"Bring three steel and a tool to port":"Bring four food and two gold";
        foreach(var (r,v) in price)SpendNear(owner,r,v,door);
        if(armour)ship.Plating=60;
        else ship.MedicalStores=4;
        return null;
    }
    private static float NavalImpact(Vessel target,float damage)
    {
        if(target.Plating<=0)return damage;
        float absorbed=Math.Min(target.Plating,damage*.4f);
        target.Plating-=absorbed;
        return damage-absorbed;
    }
    private void InfirmaryAtSea(Vessel vessel)
    {
        if(vessel.MedicalStores<=0||vessel.TreatmentDay>=Day)return;
        foreach(int id in vessel.Crew.Concat(vessel.Passengers))
        {
            if(!State.Citizens.TryGetValue(id,out var c)||c.Health<=0||c.Embarked!=vessel.Id)continue;
            float maximum=c.Unit is {} kind?Rules.Units[kind].Health:100;
            if(c.Health>=maximum-2)continue;
            c.Health=Math.Min(maximum,c.Health+12);vessel.TreatmentDay=Day;vessel.MedicalStores--;
            return;
        }
    }
    private void ReviewMarineStores(Nation n)
    {
        if(n.Amount(Resource.Gold)<45)return;
        foreach(var ship in State.Vessels.Values.Where(s=>s.Nation==n.Id&&!s.Moving&&s.Health>0))
        {
            if(ship.Plating==0&&ship.Kind is VesselKind.Warship or VesselKind.Escort&&n.Amount(Resource.Steel)>12&&
                n.Amount(Resource.Tools)>8&&ProvisionVessel(n.Id,ship.Id,true)==null)break;
            if(ship.MedicalStores==0&&ship.Passengers.Length>0&&ProvisionVessel(n.Id,ship.Id,false)==null)break;
        }
    }

    private void FinishDesign(Building b)
    {
        if(b.Design is not {} d||d.Installed==1)return;
        var known=State.Nations[b.Nation].Research.Completed;
        bool Fits(string key)=>known.Contains(key)&&AgeBook.Current.ById[key].Age<=d.Installed;
        if(b.Kind==BuildingKind.Road)
            d.Pavement=Fits("highways")?3:Fits("paving")?2:Fits("roadbeds")?1:0;
        if(b.Kind is BuildingKind.House or BuildingKind.TownHall or BuildingKind.Warehouse)
            d.Frame=Fits("structural-steel")?3:Fits("masonry")?2:Fits("mud-brick")?1:0;
        if(b.Kind is BuildingKind.Watchtower or BuildingKind.Wall or BuildingKind.Gate)
            d.Frame=Fits("fortified-towns")?3:Fits("masonry")?2:Fits("lashings")?1:0;
    }
}
