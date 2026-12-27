using Godot;
using Sovereign.Core;
namespace Sovereign.View;

public sealed partial class Game
{
    private void FlightOrders(Node panel,int station,Action<string> show)
    {
        var wing=Sim.Wing(0,station);
        bool deck=station<0;
        var from=Sim.FlightBase(0,station);
        if(!from.HasValue)return;
        void Details(string text)=>Ui.Text(panel,text,14,Ui.Muted);
        if(wing?.Plane!=true)
        {
            Details($"Requires {(deck&&wing==null?5:2)} steel, 1 tool and 4 gold"+(deck?" + deck fuel":""));
            MenuButton(panel,deck?"Equip at port":"Build aircraft",()=>show(Sim.EquipAir(0,station)??"Aircraft ready tomorrow."));
            return;
        }
        string state=wing.Flight is {} f?f.Returning?"Returning":"On mission":
            Sim.Day<wing.ReadyDay?"Servicing until day "+wing.ReadyDay:Sim.FlightBase(0,station,true)==null?"Needs crew":"Ready";
        Details($"Flight range {Sim.PatrolRadius(0)}   ·   {state}");
        Details($"{wing.Flights} sorties   ·   2 fuel per launch"+(deck?$"   ·   {wing.Fuel}/6 stored":""));
        if(wing.Flight is {} flight)
        {
            if(flight.Arrival>0)Details($"Runway {flight.Arrival}   ·   {flight.Passengers.Length} passengers   ·   {flight.Parcels} tools");
            return;
        }
        if(deck&&wing.Fuel<6)MenuButton(panel,"Refuel at port",()=>show(Sim.EquipAir(0,station)??"Deck tanks refilled."));
        if(wing.ReadyDay>Sim.Day)return;
        var row=Ui.Row(panel,4);
        var delta=new Point[]{new(0,-1),new(1,0),new(0,1),new(-1,0)};
        for(int i=0;i<4;i++)
        {
            var radius=Sim.PatrolRadius(0)-12;
            var p=from.Value+delta[i]*radius;
            MenuButton(row,"NESW"[i].ToString(),()=>show(Sim.LaunchAir(0,station,p)??"Reconnaissance launched.")).TooltipText=$"Patrol {radius} units in this direction.";
        }
        MenuButton(panel,"Support against visible troops",()=>show(Sim.LaunchAir(0,station)??"Sortie launched."));
        if(deck)return;
        var waiting=Sim.WaitingPassengers(0,station).ToArray();
        Details($"Civil service   ·   {Sim.AirSeats(0)} seats   ·   idle workers within 10 m");
        if(waiting.Length>0)Details(string.Join(", ",waiting.Select(c=>c.PersonalName)));
        foreach(var to in Sim.State.Buildings.Values.Where(b=>b.Id!=station&&b.Nation==0&&b.Kind==BuildingKind.Airfield&&b.Complete))
        {
            Details($"Airfield {to.Id}   ·   {from.Value.DistanceTo(to.Position):0} m");
            if(waiting.Length>0)MenuButton(panel,$"Fly {waiting.Length} workers to airfield {to.Id}",
                ()=>show(Sim.AirTransfer(0,station,to.Id,waiting.Select(c=>c.Id).ToArray())??"Boarding for two seconds."));
            if(Sim.HasLocalInventories&&Sim.State.Nations[0].Research.Completed.Contains("air-mail"))
                MenuButton(panel,$"Fly three tools to airfield {to.Id}",()=>show(Sim.AirTransfer(0,station,to.Id,[],true)??"Priority cargo loaded."));
        }
    }
}

internal sealed partial class WorldView
{
    private readonly Dictionary<AirStation,Node3D> _planes=[];
    private readonly HashSet<AirStation> _activePlanes=[];
    private void RenderFlights()
    {
        _activePlanes.Clear();
        foreach(var n in _sim.State.Nations)
        foreach(var wing in _sim.Studies(n.Id).Aviation)
        {
            var at=wing.Flight?.Position??_sim.FlightBase(n.Id,wing.Base);
            if(!wing.Plane||at is not Point p)continue;
            if(n.Id!=_sim.ObservationNation&&_sim.VisibilityAt(_sim.ObservationNation,p)!=Sight.Visible)continue;
            _activePlanes.Add(wing);
            if(!_planes.TryGetValue(wing,out var body))
            {
                _planes[wing]=body=new Node3D();
                _root.AddChild(body);
                var paint=Nations.Color(n.Id);
                var metal=new Color("c7cabb");
                Art.Box(body,new(.34f,.32f,2.24f),default,metal);
                Art.Box(body,new(.3f,.19f,.65f),new(0,.19f,.36f),new("294053"));
                Art.Box(body,new(3,.1f,.55f),new(0,.06f,.22f),paint);
                Art.Box(body,new(1.12f,.09f,.28f),new(0,.16f,-.85f),metal);
                Art.Box(body,new(.12f,.48f,.38f),new(0,.26f,-.88f),paint);
                foreach(int side in new[]{1,-1})
                {
                    Art.Box(body,new(.27f,.24f,.66f),new(.62f*side,-.05f,.36f),metal);
                    Art.Box(body,new(.14f,.14f,.52f),new(1.38f*side,.08f,.21f),metal);
                }
            }
            if(wing.Flight is {} flight)
            {
                body.Position=Land.Ground(p,Math.Min(8,.5f+flight.Distance*.6f));
                body.Rotation=new(0,flight.Heading,0);
            }
            else
            {
                body.Position=wing.Base<0?new(p.X,2.1f,p.Y):Land.Ground(p,.46f)+new Vector3(0,0,2);
                body.Rotation=new(0,Mathf.Pi/2,0);
            }
        }
        if(_planes.Count==_activePlanes.Count)return;
        foreach(var plane in _planes.Keys.Where(k=>!_activePlanes.Contains(k)).ToArray())
        { _planes[plane].QueueFree(); _planes.Remove(plane); }
    }
}
