using Godot;
using Sovereign.Core;
namespace Sovereign.View;

internal sealed partial class WorldView
{
    private UnitView.Batch? _vines, _canopies;
    private float _cropTime;

    private void RenderHusbandry(float dt,int speed)
    {
        _vines ??= new UnitView.Batch(_root, Art.Shape("box",Vector3.One));
        _canopies ??= new UnitView.Batch(_root,Art.Shape("cone",new Vector3(.58f,.33f,1)));
        _vines.Begin();
        _canopies.Begin();
        if (!ClothFlags.ReducedMotion) _cropTime += dt*Math.Min(speed,2);
        Vector3 baseAt=default;
        void Box(Vector3 at,Vector3 scale,Color tint,float lean=0) =>
            _vines.Put(new Transform3D(Basis.Identity.Scaled(scale).Rotated(Vector3.Back,lean),baseAt+at),tint);
        void Leaf(Vector3 at,Vector3 scale,Color tint) =>
            _canopies.Put(new Transform3D(Basis.Identity.Scaled(scale),baseAt+at),tint);
        bool Detailed(int id)
        {
            if (!_sites.TryGetValue(id,out var view) || !view.Root.Visible || !view.Structure.Visible ||
                !_sim.State.Buildings.TryGetValue(id,out var site) || !site.Complete ||
                (_wide && _selectedSite!=id) || !_sim.CanSeeBuilding(_sim.ObservationNation,site) ||
                _camera.FocusPoint.DistanceTo(site.Position)>100) return false;
            baseAt = view.Root.Position;
            return true;
        }
        foreach (var (id,plot) in _sim.Food.Fields)
        {
            if (!Detailed(id)) continue;
            var crop = CropRule.For(plot.Crop);
            var field = _sim.State.Buildings[id];
            if (plot.Irrigated)
                for (int i=-1;i<=1;i++)
                    Box(new(i*1.7f,.28f,0),new(.12f,.04f,4.5f),new("#6aa4bf"));
            if (plot.Mechanised)
            {
                Box(new(0,.42f,-2.27f),new(4.8f,.36f,.45f),new("#b86827"));
                for(int i=-1;i<=1;i+=2) Leaf(new(i*2,.34f,-2.27f),new(.62f,.65f,.68f),Art.Dark);
            }
            if (plot.Stage is CropStage.Fallow or CropStage.Prepare or CropStage.Sow) continue;
            bool ripe = plot.Stage is CropStage.Ripen or CropStage.Harvest;
            float growth = ripe ? 1 : .12f+.88f*plot.Progress;
            float fraction = plot.Stage==CropStage.Harvest ? Mathf.Clamp(field.CropStock/Math.Max(.1f,plot.Yield),0,1) : 1;
            Color produce = new(crop.Colour);
            Color tint = new Color("#5e994d").Lerp(produce,ripe ? 1 : plot.Progress*.48f);
            bool orchard = crop.Kind==FoodKind.Fruits;
            bool rows = crop.Kind is FoodKind.Maize or FoodKind.Rice or FoodKind.Barley or FoodKind.Wheat or FoodKind.Fodder or FoodKind.SugarCrops;
            int width = orchard ? 3 : 7, length = orchard ? 2 : 6;
            for (int x=0;x<width;x++)
            for (int y=0;y<length;y++)
            {
                int index=x*length+y;
                if (!orchard && index>=width*length*fraction) continue;
                Vector3 at=new(((x+.5f)/width-.5f)*5.9f,.25f,((y+.5f)/length-.5f)*4.25f);
                if (orchard)
                {
                    Box(at+Vector3.Up*.58f,new(.22f,1.16f,.22f),Art.Wood);
                    Leaf(at+Vector3.Up*1.4f,new(1.55f,1.35f,1.58f),new("#547f3d"));
                    if (ripe && index<width*length*fraction)
                        for(int k=0;k<4;k++) Leaf(at+new Vector3(MathF.Cos(k*1.6f)*.68f,1.34f,MathF.Sin(k*1.6f)*.68f),new(.25f,.25f,.25f),produce);
                }
                else if (rows)
                {
                    float height=(crop.Kind is FoodKind.Maize or FoodKind.SugarCrops?1.35f:.84f)*growth;
                    float sway=MathF.Sin(_cropTime*1.8f+(x+y)*.55f+id)*.07f;
                    Box(at+Vector3.Up*(height*.5f),new(.32f,height,.38f),tint,sway);
                    Leaf(at+new Vector3(-sway*height,height,.03f),new(.34f,.32f*growth,.4f),tint.Lightened(.17f));
                }
                else
                {
                    Leaf(at+Vector3.Up*(growth*.21f),new(.68f,.5f*growth,.6f),new("#648c43"));
                    if (ripe) Leaf(at+new Vector3(.1f,.41f,.12f),new(.37f,.32f,.32f),produce);
                }
            }
        }
        foreach (var (id,herd) in _sim.Food.Herds)
        {
            if (!Detailed(id)) continue;
            var pen = _sim.State.Buildings[id];
            if (herd.Shelter)
            {
                Box(new(-1.7f,.72f,-1.4f),new(1.9f,1.45f,1.5f),Art.Wood);
                Box(new(-1.7f,1.6f,-1.4f),new(2.2f,.28f,1.77f),new("#9b5137"),.13f);
                Box(new(-1.7f,.58f,-.61f),new(.78f,1.14f,.1f),Art.Dark);
            }
            if (herd.Trough) Box(new(1.7f,.32f,-1.86f),new(1.6f,.46f,.65f),new("#638ba4"));
            if (herd.FeedRack) Box(new(.2f,.35f,-1.86f),new(.94f,.65f,.63f),new("#deb359"));
            if (herd.Count==0 && herd.Taming==0) continue;
            var zone=_sim.GrazingZone(pen);
            var extent=(zone.Max-zone.Min)*.5f;
            Point centre=zone.Center;
            if (extent.X>=4)
            {
                extent = new(extent.X*.5f,extent.Y);
                centre += new Point((herd.Turn%2==0?-1:1)*extent.X,0);
            }
            ShowLivestock(pen,herd.Species.ToString(),herd.Count+(herd.Taming>0?1:0),centre,extent);
        }
        foreach(var drive in _sim.Food.Drives)
        {
            if(drive.Position.DistanceTo(_camera.FocusPoint)>_camera.Size*1.4f ||
                _sim.VisibilityAt(_sim.ObservationNation,drive.Position)!=Sight.Visible)continue;
            var model=Wildlife.Species.FirstOrDefault(p=>p.Value.Domestic==drive.Species.ToString());
            _grazing.Add((drive.Position,new Point(1.1f,1.1f),model.Value==null?WildSpecies.Donkey:model.Key,drive.Count,drive.Origin));
        }
        _vines.End();
        _canopies.End();
    }
}
