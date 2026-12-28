using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // A disposable coast, mounted only by the rendered command check.
    private async Task NavalChecks(Func<Task> frame, Func<string,Task> shot)
    {
        static void Require(bool condition,string detail)
        {
            if (!condition) throw new InvalidOperationException("Naval orders · "+detail);
        }
        var ocean=Simulation.New(_rules,42,world:new WorldSettings(MapSize.Small,1));
        var shore=Enumerable.Range(0,24000).Select(i=>Point.Polar(2.399963f*i,MathF.Sqrt(i)*1.25f))
            .First(p=>ocean.Terrain.Walkable(p) && ocean.Berth(p) is Point berth &&
                ocean.State.Nations[0].Capital.DistanceTo(p)>22 &&
                Enumerable.Range(0,16).Any(i=>ocean.Water.Clear(berth,berth+Point.Polar(i*Mathf.Pi/8,12))));
        int dockId=ocean.State.NextId++;
        ocean.State.Buildings.Add(dockId,new Building { Id=dockId, Nation=0, Kind=BuildingKind.Dock, Position=shore,
            Progress=1, Health=ocean.Rules.Buildings[BuildingKind.Dock].Health });
        ocean=Simulation.Load(_rules,ocean.Save());
        var dock=ocean.State.Buildings[dockId];
        var origin=ocean.Berth(shore)!.Value;
        var residents=ocean.State.Citizens.Values.Where(c=>ocean.CanOrder(c,0)).Take(5).ToArray();
        Require(residents.Length>=5,"missing fixture crew");
        var ship=new Vessel { Id=ocean.State.NextId++, Nation=0, HomePort=dock.Id, Kind=VesselKind.CargoShip,
            Position=origin, Crew=[residents[0].Id,residents[1].Id], Health=ocean.Rules.Vessels[VesselKind.CargoShip].Health };
        ocean.State.Vessels.Add(ship.Id,ship);
        foreach (var sailor in ship.Crew) ocean.State.Citizens[sailor].Embarked=ship.Id;
        var soldier=residents[2]; var hand=residents[3]; var porter=residents[4];
        soldier.Unit=UnitKind.Infantry;
        soldier.Health=ocean.Rules.Units[soldier.Unit.Value].Health;
        soldier.Activity=Activity.Guarding;
        soldier.Order=Order.Hold;
        soldier.Position=hand.Position=porter.Position=ocean.BuildingEntrance(dock);
        porter.CargoKind=Sovereign.Core.Resource.Wood;
        porter.Cargo=2;
        Mount(ocean,true);
        SetSpeed(0);
        Camera.Focus(origin,true);
        Camera.Zoom(5);
        Camera.Animate(1,Vector2.Zero,0);
        await frame(); await frame();
        void Mouse(MouseButton button,bool pressed,Vector2 at,bool queue=false)
        {
            using var click=new InputEventMouseButton { Position=at,ButtonIndex=button,Pressed=pressed,ShiftPressed=queue };
            MouseButtonInput(click);
        }
        void Click(Vector2 at,bool queue=false,MouseButton button=MouseButton.Right)
        {
            Mouse(button,true,at,queue);
            Mouse(button,false,at,queue);
        }
        ChooseUnits([hand.Id,soldier.Id,porter.Id]);
        Click(SeaScreen(origin));
        Require(ship.Passengers.Length==2 && hand.Embarked==ship.Id && soldier.Embarked==ship.Id &&
            porter.Embarked==0 && porter.Cargo==2 && _history[^1].Rejected==1,"mixed boarding or cargo protection");
        await frame();
        Click(SeaScreen(origin),button:MouseButton.Left);
        Require(CommandVessel==ship,"vessel selection");
        MapOrder(shore,false);
        Require(ship.Passengers.Length==0 && hand.Embarked==0 && soldier.Embarked==0,"landing at friendly dock");
        var stops=new List<Point>();
        for (int i=0;i<256 && stops.Count<5;i++)
        {
            var p=origin+Point.Polar(i*2.399963f,6+i%7);
            if (!Sim.Water.Clear(origin,p) || !Sim.Water.Open(p+new Point(.5f,0)) ||
                !Sim.Water.Open(p+new Point(-.5f,0)) || stops.Any(s=>p.DistanceTo(s)<3) ||
                stops.Any(s=>!Sim.Water.Clear(s,p))) continue;
            stops.Add(p);
        }
        Require(stops.Count==5,"insufficient open water");
        Click(SeaScreen(stops[0]));
        Click(SeaScreen(stops[1]),true);
        MapOrder(stops[2],true);
        Require(ship.Moving && ship.Path[^1].DistanceTo(stops[0])<.4f && ship.SeaOrders?.Count==2,
            "append by map and minimap");
        await shot("course");
        var previous=ship.SeaOrders!.ToArray();
        MapOrder(Sim.State.Nations[0].Capital,false);
        Require(_history[^1].Rejected==1 && ship.SeaOrders.SequenceEqual(previous),"invalid replacement changed the queue");
        Mouse(MouseButton.Left,true,SeaScreen(previous[0]));
        Mouse(MouseButton.Left,false,SeaScreen(stops[3]));
        Require(ship.SeaOrders[0].DistanceTo(stops[3])<.4f,"dragging stop");
        ShowSelectedOrders();
        await shot("sea-orders");
        Press(_overlay!,"Down");
        Require(ship.SeaOrders[0]==stops[2],"reorder");
        Press(_overlay!,"Pause queue");
        Require(ship.PauseSeaOrders && ship.Moving,"pausing interrupted current leg");
        Press(_overlay!,"Insert before");
        Click(SeaScreen(stops[4]),button:MouseButton.Left);
        Require(ship.SeaOrders.Count==3 && ship.SeaOrders[0].DistanceTo(stops[4])<.4f,"inserting stop");
        Click(SeaScreen(ship.SeaOrders[0]));
        Require(ship.SeaOrders.Count==2,"right-click removal");
        ShowFleet(dock.Id);
        Press(_overlay!,"Course · 2 queued");
        Press(_overlay!,"Resume queue");
        Press(_overlay!,"Cancel current");
        Require(ship.Moving && ship.Path[^1]==stops[2] && ship.SeaOrders.Count==1,"cancel current or resume");
        Press(_overlay!,"Clear queue");
        Require(ship.Moving && ship.SeaOrders==null,"clear must keep the active leg");
        Press(_overlay!,"Stop vessel");
        Require(!ship.Moving && ship.Crew.Length==2 && porter.Cargo==2,"stop changed crew or cargo");
        Press(_overlay!,"Append stop");
        MapOrder(stops[0],false);
        MapOrder(stops[1],true);
        MapOrder(stops[2],true);
        Click(SeaScreen(stops[1]),button:MouseButton.Left);
        Press(_overlay!,"Replace");
        MapOrder(stops[4],false);
        Require(ship.SeaOrders?.First()==stops[4] && ship.Path[^1]==stops[0],"replace changed active leg");
        Mouse(MouseButton.Left,true,SeaScreen(stops[4]));
        Require(Sim.CancelSeaOrder(0,ship.Id)==null && ship.Path[^1]==stops[4],"failed to advance while dragging");
        Mouse(MouseButton.Left,false,SeaScreen(stops[3]));
        Require(_history[^1].Rejected==1 && ship.SeaOrders?.Single()==stops[2],"stale drag changed next stop");
        ShowSelectedOrders();
        Press(_overlay!,"Remove");
        Require(ship.SeaOrders==null && ship.Moving,"remove stopped the current leg");
        CloseOverlay();
        CommandKey("Stop");
        Require(!ship.Moving,"stop shortcut");
        ship.Commerce=new(0,dock.Id,dock.Id,true);
        ship.Hold[(int)Sovereign.Core.Resource.Wood]=8;
        MapOrder(stops[0],true);
        Require(ship.Commerce!=null && !ship.Moving && _history[^1].Rejected==1,"queued movement took over a cargo voyage");
        MapOrder(stops[0],false);
        Press(_overlay!,"Keep current orders");
        Require(ship.Commerce!=null && !ship.Moving,"cancelled takeover changed course");
        MapOrder(stops[0],false);
        Press(_overlay!,"Take command and sail");
        Require(ship.Commerce==null && ship.Moving && ship.Path[^1]==stops[0] &&
            ship.Hold[(int)Sovereign.Core.Resource.Wood]==8,"confirmed takeover lost cargo or failed to sail");
        GD.Print("PASS mixed boarding, cargo protection, landing, water/minimap orders, drag, insert, remove, rejection, pause, resume, reorder, cancel and confirmed takeover");
    }
}
