using Godot;
using Sovereign.Core;
using Resource=Sovereign.Core.Resource;
namespace Sovereign.View;

public sealed partial class Game
{
    private static readonly string[] FoodLayers=["No food overlay","Soil fertility","Agricultural suitability","Crop growth","Water availability",
        "Wildlife density","Hunting grounds","Predator activity","Fishing productivity","Grazing capacity","Food storage","Food shortages",
        "Supply coverage","Food transportation","Food security","Protected wildlife areas"];
    internal string? ActiveFoodLayer=>_view.FoodLayer;
    internal void ShowFoodMap(string layer)
    {
        CloseOverlay();
        _view.FoodLayer=layer==FoodLayers[0]?null:layer;
        _hud?.Refresh();
    }
    private void StageFood(string[] args)
    {
        SetSpeed(0);
        if(args.Contains("--untamed-check"))
        {
            string save=Sim.Save();
            foreach(string tab in FoodTabs)ShowFood(tab);
            CloseOverlay();
            if(save!=Sim.Save())throw new InvalidOperationException("Opening the food panel changed the world");
            GD.Print("All 16 food tabs opened without changing the campaign.");
        }
        if(args.Contains("--untamed-history"))
        {
            for(int i=0;i<Sim.Rules.TickRate*Sim.Rules.SecondsPerDay*12;i++)Sim.Advance();
            _hud?.Refresh(true);
        }
        if(args.FirstOrDefault(a=>a.StartsWith("--untamed-panel=")) is string panel)ShowFood(panel.Split('=')[1]);
        if(args.FirstOrDefault(a=>a.StartsWith("--untamed-map=")) is string map)ShowFoodMap(map.Split('=')[1]);
        if(args.Contains("--untamed-boat"))
        {
            var p=Sim.State.Nations[0].Capital;
            var water=Sim.Food.Wildlife.Where(g=>g.Species==WildSpecies.CoastalFish&&g.Beach!=null&&g.Count>3&&g.Position.DistanceTo(g.Beach.Value)>7)
                .MinBy(g=>g.Beach!.Value.DistanceTo(p))??throw new InvalidOperationException("No coastal fishing site");
            var fisher=Sim.State.Citizens.Values.First(c=>c.Nation==0&&!c.Reserved&&c.Unit==null);
            Sim.ReleaseWorkers(0,[fisher.Id]);
            fisher.Position=water.Beach!.Value;
            var net=Sim.SetWildZone(0,WildRole.Fish,fisher.Position-new Point(20,20),fisher.Position+new Point(20,20));
            net.Only=WildSpecies.CoastalFish;
            if(Sim.AssignWildZone(0,net,[fisher.Id])!=1)throw new InvalidOperationException("Fishing order rejected");
            for(int i=0;i<4*Sim.Rules.TickRate*Sim.Rules.SecondsPerDay&&fisher.Wild?.Catch is not >0;i++)Sim.Advance();
            if(fisher.Wild?.Catch is not >0||fisher.Wild.Boat is not Point boat)throw new InvalidOperationException("Fishing trip failed");
            Camera.Focus(boat,true);
            Camera.Zoom(10); Camera.Animate(1,Vector2.Zero,0);
            if(PickCitizen(Camera.UnprojectPosition(_view.PersonPoint(fisher)))!=fisher)
                throw new InvalidOperationException("Unable to select the fishing crew");
            GD.Print("Selected the returning fishing crew on the water.");
            _hud?.Refresh(true);
        }
        if(args.Contains("--untamed-close"))
        {
            var group=Sim.Food.Wildlife.Where(g=>g.Role==WildRole.Hunt&&!g.Traits.Dangerous&&g.Count>1&&g.Traits.Size>.6f&&Sim.VisibilityAt(0,g.Position)==Sight.Visible)
                .MinBy(g=>g.Position.DistanceTo(Sim.State.Nations[0].Capital));
            if(group!=null)
            {
                Camera.Focus(group.Position,true);
                Camera.Zoom(10); Camera.Animate(1,Vector2.Zero,0);
            }
        }
    }
}
internal sealed partial class WorldView
{
    private MeshInstance3D? _foodHints;
    private string? _foodCache;
    internal void RefreshFoodLayer()=>_foodCache=null;
    private int _foodObserver=-2;
    private long _foodStamp=-1;
    private Point _foodFocus;
    internal string? FoodLayer {get;set;}
    private void RenderFoodHints()
    {
        string? layer=FoodLayer;
        if(layer==null)
        {
            if(_foodHints!=null)_foodHints.Visible=false;
            _foodCache=null;
            return;
        }
        long second=_sim.Tick/_sim.Rules.TickRate;
        int viewer=_sim.ObservationNation;
        var focus=_camera.FocusPoint;
        if(_foodStamp==second&&_foodCache==layer&&viewer==_foodObserver&&focus.DistanceTo(_foodFocus)<8)return;
        _foodStamp=second;_foodCache=layer;_foodObserver=viewer;_foodFocus=focus;
        if(_foodHints==null)
        {
            _foodHints=new MeshInstance3D{MaterialOverride=Art.VertexPaint(false,true),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            _root.AddChild(_foodHints);
        }
        _foodHints.Visible=true;
        int owner=Math.Max(0,viewer);
        bool Seen(Point p)=>_sim.VisibilityAt(viewer,p)==Sight.Visible;
        using var mesh=new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        int marks=0;
        Color teal=new("#6febee"),gold=new("#ffca66"),purple=new("#e497ff");
        void Band(Point a,Point b,Color tint)
        {
            int segments=Math.Clamp((int)Math.Ceiling(a.DistanceTo(b)/2),1,200);
            for(int i=0;i<segments;i++)
            {
                var point=Point.Lerp(a,b,i/(float)segments);
                if(!Seen(point))continue;
                Land.Ribbon(mesh,point,Point.Lerp(a,b,(i+1f)/segments),.25f,.53f,tint);marks++;
            }
        }
        void Outline(Point low,Point high,Color color)
        {
            Point a=new(low.X,high.Y), b=new(high.X,low.Y);
            Band(low,a,color);Band(a,high,color);Band(high,b,color);Band(b,low,color);
        }
        void Dot(Point point,float strength,bool warning=false)
        {
            if(!Seen(point))return;
            Ring(mesh,point,.65f+Math.Clamp(strength,0,1)*2.8f,.28f,warning?purple:strength<.45f?gold:teal,warning?4:16);
            marks++;
        }
        if(layer is "Soil fertility" or "Agricultural suitability" or "Water availability")
        {
            int stride=_camera.Size>95?12:6;
            for(int x=-14;x<=14;x++)
            for(int y=-10;y<=10;y++)
            {
                var p=new Point((MathF.Round(focus.X/stride)+x)*stride,(MathF.Round(focus.Y/stride)+y)*stride);
                if(!Seen(p)||!_sim.Terrain.Walkable(p))continue;
                float fertility=_sim.Terrain.Fertility(p);
                float value=layer=="Water availability"?Math.Clamp(.18f+fertility*.56f+(_sim.Terrain.Height(p)<3?.22f:0),0,1):
                    layer=="Soil fertility"?fertility:fertility*(1-_sim.Terrain.Slope(p))*(1-Math.Abs(_sim.FarmHeat(p)-.55f));
                Dot(p,value);
            }
        }
        if(layer is "Wildlife density" or "Predator activity" or "Fishing productivity")
            foreach(var g in _sim.Food.Wildlife)
            {
                if(g.Count<=0||g.Role==WildRole.Forage||layer=="Predator activity"&&!g.Traits.Predator||
                    layer=="Fishing productivity"&&g.Role!=WildRole.Fish)continue;
                Dot(g.Position,g.Count/(float)Math.Max(1,g.Capacity),g.Traits.Dangerous);
            }
        if(layer is "Hunting grounds" or "Protected wildlife areas")
            foreach(var zone in _sim.FoodPlan(owner).Grounds)
                if(layer=="Hunting grounds"||zone.Protected)Outline(zone.Low,zone.High,zone.Protected?teal:gold);
        foreach(var r in _sim.Food.Reserves.Where(r=>r.Nation==owner))
            if(layer=="Grazing capacity"&&r.Use==LandUse.Grazing||layer=="Protected wildlife areas"&&r.Use is LandUse.Woodland or LandUse.Habitat||
                layer=="Agricultural suitability"&&r.Use==LandUse.Crops)Outline(r.Zone.Min,r.Zone.Max,teal);
        foreach(var b in _sim.State.Buildings.Values.Where(b=>b.Nation==owner&&b.Health>0&&b.Complete))
        {
            if(layer=="Crop growth"&&_sim.Food.Fields.TryGetValue(b.Id,out var field))Dot(b.Position,field.Progress);
            if(layer=="Grazing capacity"&&_sim.Food.Herds.TryGetValue(b.Id,out var herd))Dot(b.Position,herd.Pasture);
            if(layer is not ("Food storage" or "Food shortages" or "Food security" or "Supply coverage"))continue;
            float cap=_sim.DepotCapacity(b,Resource.Food);
            if(cap<=0||!Seen(b.Position))continue;
            float stock=_sim.HasLocalInventories?_sim.LocalStock(b,Resource.Food):_sim.State.Nations[owner].Amount(Resource.Food);
            if(layer=="Supply coverage")
            {
                if(stock>0){Ring(mesh,b.Position,37,.16f,teal,48);marks++;}
            }
            else if(layer!="Food shortages"||stock<5)Dot(b.Position,stock/cap,stock<5);
        }
        if(layer=="Food transportation")foreach(var c in _sim.State.Citizens.Values.Where(c=>c.Nation==owner&&c.CargoKind==Resource.Food&&c.Cargo>0))
        {
            Dot(c.Position,c.Cargo/10);
            if(c.Moving&&c.Path.Count>0)Band(c.Position,c.Path[^1],gold);
        }
        _foodHints.Mesh=marks>0?mesh.Commit():null;
    }
}
