using Godot;
using Sovereign.Core;

namespace Sovereign.View;
internal sealed partial class WorldView
{
    private readonly Dictionary<ArmouredSupport,(Node3D Body,Node3D Gun)> _vehicles=[];
    private readonly HashSet<ArmouredSupport> _seenVehicles=[];
    private void RenderArmour()
    {
        _seenVehicles.Clear();
        foreach(var force in _sim.State.Companies.Values)
        {
            if(force.Armour is not {} a||force.Nation!=_sim.ObservationNation&&
                _sim.VisibilityAt(_sim.ObservationNation,a.At)!=Sight.Visible)continue;
            _seenVehicles.Add(a);
            if(!_vehicles.TryGetValue(a,out var rig))
            {
                var body=new Node3D();
                _root.AddChild(body);
                var trim=Nations.Color(force.Nation);
                var paint=new Color("6c7258").Lerp(trim,.31f);
                var under=new Color("262c29");
                Art.Box(body,new(1.32f,.49f,2.38f),new(0,.54f,0),paint);
                Art.Box(body,new(1.24f,.21f,2.12f),new(0,.82f,0),paint.Lightened(.16f));
                foreach(int side in new[]{-1,1})
                {
                    Art.Box(body,new(.32f,.46f,2.6f),new(side*.74f,.32f,0),under);
                    Art.Box(body,new(.34f,.12f,2.68f),new(side*.74f,.61f,0),paint);
                    for(int i=-4;i<=4;i++)
                        Art.Box(body,new(.35f,.08f,.14f),new(side*.74f,.14f,i*.28f),paint.Darkened(.32f));
                    Art.Box(body,new(.14f,.11f,.14f),new(side*.51f,.68f,1.19f),new("ffdb8e"));
                }
                Art.Cone(body,.63f,.46f,.46f,new(0,1.12f,-.13f),paint);
                Art.Cone(body,.48f,.45f,.12f,new(0,1.36f,-.13f),trim);
                var gun=new Node3D();
                body.AddChild(gun);
                Art.Box(gun,new(.14f,.14f,1.6f),new(0,1.16f,1.05f),under);
                Art.Box(gun,new(.2f,.21f,.38f),new(0,1.16f,1.71f),paint);
                _vehicles[a]=rig=(body,gun);
            }
            rig.Body.Position=Land.Ground(a.At,.05f);
            rig.Body.Rotation=new(0,a.Heading,0);
            float recoil=a.Fired==0||ClothFlags.ReducedMotion?0:Mathf.Max(0,1-(_sim.Tick-a.Fired)*.28f);
            rig.Gun.Position=new(0,0,-.25f*recoil);
        }
        if(_seenVehicles.Count==_vehicles.Count)return;
        foreach(var a in _vehicles.Keys.Where(a=>!_seenVehicles.Contains(a)).ToArray())
        { _vehicles[a].Body.QueueFree(); _vehicles.Remove(a); }
    }
}
