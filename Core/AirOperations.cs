namespace Sovereign.Core;

// Positive stations refer to an airfield, negative ones to a flight deck.
// Each station has one landing slot. Deck fuel travels with the ship.
public sealed class AirStation
{
    public int Base {get;set;}
    public int Fuel {get;set;}
    public int ReadyDay {get;set;}
    public bool Plane {get;set;}
    public int Flights {get;set;}
    public Sortie? Flight {get;set;}
}
public sealed class Sortie
{
    public Point Position {get;set;}
    public Point Target {get;set;}
    public float Heading {get;set;}
    public float Distance {get;set;}
    public int Enemy {get;set;}
    public bool Returning {get;set;}
    public bool Damaged {get;set;}
    public int Arrival {get;set;}
    public int Boarding {get;set;}
    public int[] Passengers {get;set;}=[];
    public int Parcels {get;set;}
}
public sealed partial class Simulation
{
    public const float FlightRange=68;
    public float PatrolRadius(int owner)=>HasAges&&State.Nations[owner].Research.Completed.Contains("jet-travel")?94:FlightRange;
    public Point? FlightBase(int owner,int station,bool crew=false)
    {
        if(station>0&&State.Buildings.TryGetValue(station,out var field)&&field.Nation==owner&&
            field is {Kind:BuildingKind.Airfield,Complete:true,Health:>0,Design.Paused:false}&&(!crew||OnDuty(field)))return field.Position;
        if(station<0&&State.Vessels.TryGetValue(-station,out var ship)&&ship.Nation==owner&&
            ship is {Kind:VesselKind.Warship,Health:>0}&&(!crew||HasCrew(ship)))return ship.Position;
        return null;
    }
    public AirStation? Wing(int owner,int station)=>Studies(owner).Aviation.FirstOrDefault(a=>a.Base==station);
    public string? EquipAir(int owner,int station)
    {
        if(!HasAges||FlightBase(owner,station) is not Point source)return "Select your airfield or warship.";
        var n=State.Nations[owner];var wing=Wing(owner,station);
        if(!n.Research.Completed.Contains(station<0?"carriers":"aviation"))return station<0?"Develop Carriers.":"Develop Aviation.";
        if(wing?.Flight!=null)return "Wait for the aircraft.";
        if(station<0)
        {
            var ship=State.Vessels[-station];
            var dock=State.Buildings.Values.FirstOrDefault(b=>IsPort(b.Kind)&&Docked(ship,b.Id)!=null);
            if(dock==null)return "Dock at an unblocked friendly port.";
            source=BuildingEntrance(dock);
        }
        else source=BuildingEntrance(State.Buildings[station]);
        bool fit=wing?.Plane!=true;
        Dictionary<Resource,float> cost=[];
        if(fit){cost[Resource.Steel]=station<0&&wing==null?5:2;cost[Resource.Tools]=1;cost[Resource.Gold]=4;}
        int fuel=station<0?6-(wing?.Fuel??0):0;
        if(fuel>0)cost[Resource.Fuel]=fuel;
        if(cost.Count==0)return "Already equipped.";
        if(!CanPayNearby(owner,cost,source))return "Supply the base with steel, tools, gold and deck fuel.";
        foreach(var (key,amount) in cost)SpendNear(owner,key,amount,source);
        if(wing==null)Studies(owner).Aviation.Add(wing=new(){Base=station});
        wing.Plane=true;wing.Fuel+=fuel;
        if(fit)wing.ReadyDay=Day+1;
        return null;
    }
    private bool ValidStrike(int owner,Citizen c)=>c.Unit!=null&&c.Health>0&&c.Embarked==0&&
        c.Nation!=owner&&MayFight(owner,c.Nation)&&CanSeeCitizen(owner,c)&&(!HasDiplomacy||!Demilitarised(owner,c.Position));
    public string? LaunchAir(int owner,int station,Point? patrol=null)
    {
        if(!HasAges||Wing(owner,station) is not {Plane:true} wing)return "Fit an aircraft first.";
        if(wing.Flight!=null||wing.ReadyDay>Day)return "Landing slot is busy or servicing.";
        if(FlightBase(owner,station,true) is not Point origin)return "A crew must be at work.";
        var n=State.Nations[owner];
        int target=0;
        if(patrol==null)
        {
            if(!n.Research.Completed.Contains("air-support"))return "Study Air support.";
            var enemy=State.Citizens.Values.Where(c=>c.Position.DistanceTo(origin)<=PatrolRadius(owner)&&ValidStrike(owner,c))
                .OrderBy(c=>c.Position.DistanceTo(origin)).ThenBy(c=>c.Id).FirstOrDefault();
            if(enemy==null)return "No visible hostile troops within range.";
            patrol=enemy.Position;target=enemy.Id;
        }
        var dest=patrol.Value;
        if(!float.IsFinite(dest.X)||!float.IsFinite(dest.Y)||Math.Max(Math.Abs(dest.X),Math.Abs(dest.Y))>=Terrain.Half||
           origin.DistanceTo(dest)>PatrolRadius(owner))return "Outside the patrol radius.";
        if(station<0)
        {
            if(wing.Fuel<2)return "Return to port to take on fuel.";
            wing.Fuel-=2;
        }
        else
        {
            var door=BuildingEntrance(State.Buildings[station]);
            if(!CanPayNearby(owner,new(){{Resource.Fuel,2}},door))return "Deliver two fuel to the runway.";
            SpendNear(owner,Resource.Fuel,2,door);
        }
        wing.Flight=new(){Position=origin,Target=dest,Enemy=target};
        wing.Flights++;
        Sound?.Invoke(GameCue.Launch,origin,owner);
        return null;
    }
    public int AirSeats(int id)=>State.Nations[id].Research.Completed.Contains("jet-travel")?4:1;
    public IEnumerable<Citizen> WaitingPassengers(int owner,int station)
    {
        if(!HasAges||station<=0||FlightBase(owner,station) is not Point start)return [];
        return WaitingAt(owner,start,AirSeats(owner));
    }
    private IEnumerable<Citizen> WaitingAt(int owner,Point start,int seats)
    {
        return IdleWorkers(owner).Where(c=>c.Embarked==0&&c.Position.DistanceTo(start)<=10&&c.Workplace==0&&
            c.AgentMission==0&&c.IslandCamp==0&&c.Migration==null&&c.Court==null&&
            c.Freight==null&&c.Supply==null&&c.Resupply==null&&c.Cargo==0&&c.PendingTasks is not {Count:>0}&&
            c.Id!=State.Nations[owner].Leader?.Citizen).OrderBy(c=>c.Id).Take(seats);
    }
    public string? AirTransfer(int owner,int start,int end,int[] passengers,bool parcels=false)
    {
        if(!HasAges||start<=0||end<=0||start==end||FlightBase(owner,start,true) is not Point origin||
            FlightBase(owner,end,true) is not Point destination)return "Provide two operating, staffed airfields";
        var n=State.Nations[owner];
        if(!n.Research.Completed.Contains("aviation"))return "Develop Aviation";
        if(passengers.Length>AirSeats(owner))return "Insufficient seats";
        if(passengers.Length==0&&!parcels||passengers.Distinct().Count()!=passengers.Length||
            passengers.Except(WaitingAt(owner,origin,int.MaxValue).Select(c=>c.Id)).Any())return "Bring available workers within 10 m of the runway";
        if(parcels&&(passengers.Length!=0||!HasLocalInventories||!n.Research.Completed.Contains("air-mail")))
            return "Air mail needs local inventories and a free cabin";
        var source=State.Buildings[start];var target=State.Buildings[end];
        if(parcels&&(FactoryFreeSpace(target,Resource.Tools)<3||LocalStock(source,Resource.Tools)-ReservedAt(start,Resource.Tools)<3))
            return "Load three unreserved tools here and free three spaces at the destination";
        if(LaunchAir(owner,start,destination) is string problem)return problem;
        var flight=Wing(owner,start)!.Flight!;
        flight.Arrival=end;flight.Boarding=Rules.TickRate*2;flight.Passengers=[..passengers];
        foreach(int id in passengers)
        {
            var person=State.Citizens[id];
            Release(person);
            // Ship manifests have strictly positive IDs. Negative embarkation
            // identifies an airborne civilian while preserving their home.
            person.Embarked=-start;person.Activity=Activity.Resting;
            person.WorkOrder=WorkerOrder.Hold;person.Position=origin;
        }
        if(parcels)
        {
            source.Inventory![(int)Resource.Tools]-=3;
            TransferFromStores(owner,Resource.Tools,3);
            flight.Parcels=3;
        }
        return null;
    }

    private void UnloadFlight(Nation n,Sortie flight,int runway)
    {
        if(flight.Arrival==0)return;
        var landing=State.Buildings.GetValueOrDefault(runway);
        if(landing?.Nation!=n.Id||landing.Health<=0)landing=null;
        foreach(int id in flight.Passengers)
        {
            if(!State.Citizens.TryGetValue(id,out var c)||c.Embarked>=0)continue;
            c.Embarked=0;c.Activity=Activity.Idle;c.NextAction=Time+1;
            if(landing!=null)
            {
                c.Position=BuildingEntrance(landing);
                Record(HistoricalEventKind.Voyage,n.Id,c.Id,c.PersonalName,c.Position,"Passenger landed at airfield "+runway,runway);
            }
            else if(!Terrain.Walkable(c.Position)||BlocksMovement(n.Id,c.Position))
            {c.Health=0;c.DeathCause="Aircraft lost";}
            else c.Health=Math.Max(1,c.Health-35);
        }
        if(flight.Parcels>0)
        {
            if(landing==null)Tell(n.Id,"Priority cargo lost with the aircraft.");
            else
            {
                RestoreMaterials(n.Id,Resource.Tools,flight.Parcels,landing.Position);
                Tell(n.Id,"Air mail received at runway "+runway);
            }
            flight.Parcels=0;
        }
        flight.Passengers=[];flight.Arrival=0;
    }

    private void AirDay(Nation n,Building[] sites)
    {
        if(!n.Computer||n.Administration.Paused||!n.Research.Completed.Contains("aviation")||
            n.Amount(Resource.Food)<60||n.Amount(Resource.Fuel)<6)return;
        var airfield=sites.FirstOrDefault(b=>b.Kind==BuildingKind.Airfield&&OnDuty(b));
        var warship=State.Vessels.Values.FirstOrDefault(s=>s.Nation==n.Id&&s.Kind==VesselKind.Warship&&HasCrew(s));
        int station=airfield?.Id??-(warship?.Id??0);
        if(station==0||FlightBase(n.Id,station) is not Point at)return;
        var wing=Wing(n.Id,station);
        if(wing?.Plane!=true||station<0&&wing.Fuel<2)
        {
            if(n.Amount(Resource.Steel)>=7&&n.Amount(Resource.Tools)>=3&&n.Amount(Resource.Gold)>30)EquipAir(n.Id,station);
            return;
        }
        if(wing.Flight!=null||Day<wing.ReadyDay)return;
        if(station>0&&HasLocalInventories&&n.Research.Completed.Contains("air-mail")&&n.Amount(Resource.Fuel)>12&&
            LocalStock(airfield!,Resource.Tools)>=7)
            foreach(var to in sites.Where(s=>s.Kind==BuildingKind.Airfield&&s.Id!=station&&LocalStock(s,Resource.Tools)<2))
                if(AirTransfer(n.Id,station,to.Id,[],true)==null)return;
        if(LaunchAir(n.Id,station)!=null&&Day%5==n.Id%5&&n.Amount(Resource.Fuel)>14)
            LaunchAir(n.Id,station,at+Point.Polar(Day*.67f,52));
    }
    private void AirTraffic()
    {
        foreach(var n in State.Nations)
        {
            var slots=Studies(n.Id).Aviation;
            for(int i=slots.Count-1;i>=0;i--)
            {
                var slot=slots[i];var home=FlightBase(n.Id,slot.Base);
                if(slot.Flight is not {} f){if(home==null)slots.RemoveAt(i);continue;}
                if(home==null||f.Distance>PatrolRadius(n.Id)*2.5f)
                {
                    var alt=State.Buildings.Values.Where(b=>b.Kind==BuildingKind.Airfield&&FlightBase(n.Id,b.Id,true)!=null&&
                        Wing(n.Id,b.Id)?.Plane!=true&&f.Position.DistanceTo(b.Position)+f.Distance<=PatrolRadius(n.Id)*2.5f)
                        .OrderBy(b=>b.Position.DistanceTo(f.Position)).FirstOrDefault();
                    if(alt==null)
                    {
                        UnloadFlight(n,f,0);
                        slot.Flight=null;slot.Plane=false;
                        Tell(n.Id,"Aircraft lost. No open runway in fuel range.");
                        continue;
                    }
                    var diversion=Wing(n.Id,alt.Id);
                    if(diversion==null)slots.Add(diversion=new(){Base=alt.Id});
                    diversion.Flight=f;diversion.Plane=true;slot.Flight=null;slot.Plane=false;f.Returning=true;
                    Tell(n.Id,"Flight diverted to airfield #"+alt.Id);
                    continue;
                }
                if(f.Boarding>0){f.Boarding--;continue;}
                if(f.Arrival>0&&FlightBase(n.Id,f.Arrival,true)==null)f.Returning=true;
                var dest=f.Returning?home.Value:f.Target;
                var delta=dest-f.Position;
                float distance=delta.Length,step=Step*9;
                f.Heading=MathF.Atan2(delta.X,delta.Y);
                f.Distance+=Math.Min(step,distance);
                f.Position=distance<=step?dest:f.Position+delta*(step/distance);
                foreach(int id in f.Passengers)
                    if(State.Citizens.TryGetValue(id,out var passenger))passenger.Position=f.Position;
                if(!f.Damaged&&Tick%Rules.TickRate==0&&State.Buildings.Values.Any(b=>
                    b.Nation!=n.Id&&b.Kind==BuildingKind.Watchtower&&b.Health>0&&b.Complete&&
                    State.Nations[b.Nation].Research.Completed.Contains("radar")&&Connected(b)&&
                    b.Position.DistanceTo(f.Position)<=19&&MayFight(n.Id,b.Nation)&&OnDuty(b)))
                {
                    f.Damaged=true;f.Returning=true;
                    Tell(n.Id,"Air defence forced a withdrawal. Repairs take three days.");
                    continue;
                }
                if(distance>step)continue;
                if(f.Returning)
                {
                    UnloadFlight(n,f,slot.Base);
                    slot.Flight=null;slot.ReadyDay=Day+(f.Damaged?3:1);
                    continue;
                }
                if(f.Arrival>0&&(f.Parcels==0||FactoryFreeSpace(State.Buildings[f.Arrival],Resource.Tools)>=f.Parcels))
                    UnloadFlight(n,f,f.Arrival);
                if(f.Enemy!=0&&State.Citizens.TryGetValue(f.Enemy,out var foe)&&foe.Position.DistanceTo(dest)<6&&ValidStrike(n.Id,foe))
                {
                    foe.Health-=22;
                    if(foe.Health<=0)foe.DeathCause="Combat";
                    RecordCombat(n.Id,null,dest,foe.Nation,foe.Position,foe,false);
                    Strike?.Invoke(new CombatStrike(0,foe.Id,dest,foe.Position,n.Id,true,8));
                    Sound?.Invoke(GameCue.Archer,foe.Position,n.Id);
                }
                f.Returning=true;
            }
        }
    }
}
