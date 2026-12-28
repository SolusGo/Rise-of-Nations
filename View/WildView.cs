using Godot;
using Sovereign.Core;
namespace Sovereign.View;

internal sealed partial class WorldView
{
    private UnitView.Batch? _wildParts, _wildBodies;
    private readonly List<(Point Centre, Point Extent, WildSpecies Species,int Count,int Id)> _grazing = [];
    private readonly Dictionary<int,Point> _herdPose = [];
    private float _wildTime;
    private static readonly Color Hide = new("#98623e"), Hoof = new("#3f302a"), Horn = new("#efd4a4"),
        Down = new("#e3d6b7"), Stripe = new("#5d4333"), Bristle = new("#674b3b"), Foliage = new("#6f9546"),
        Berry = new("#b94548"), Foam = new("#b6e4df"), FishScale = new("#5d9088"), Feather = new("#394f4d");

    private void ShowLivestock(Building pasture,string species,int count,Point centre,Point extent)
    {
        var entry = Wildlife.Species.FirstOrDefault(pair=>pair.Value.Domestic==species);
        _grazing.Add((centre,extent,entry.Value==null ? WildSpecies.Donkey : entry.Key,count,pasture.Id));
    }

    private void RenderWild(float dt,int speed)
    {
        _wildParts ??= new UnitView.Batch(_root,Art.Shape("box",Vector3.One));
        _wildBodies ??= new UnitView.Batch(_root,new SphereMesh { Radius=.5f,Height=1,RadialSegments=8,Rings=4 });
        _wildParts.Begin();
        _wildBodies.Begin();
        if (!ClothFlags.ReducedMotion) _wildTime += dt * Math.Clamp(speed,0,2);
        float size = _camera.Size;
        bool close = size < 85;
        int observer = _sim.ObservationNation;
        foreach (var pen in _grazing)
        {
            for(int i=0;i<Math.Min(pen.Count,close ? 6 : 2);i++)
            {
                float angle = pen.Id+i*2.4f+_wildTime*.23f;
                var p=pen.Centre+new Point(MathF.Sin(angle)*pen.Extent.X,MathF.Cos(angle)*pen.Extent.Y)*.58f;
                Creature(p,pen.Species,angle,WildAction.Grazing,i,close);
            }
        }
        _grazing.Clear();
        foreach (var plan in _sim.Food.Plans.Values)
        foreach (var z in plan.Grounds)
        {
            if (z.Site is not Point site || site.DistanceTo(_camera.FocusPoint)>size*1.3f ||
                _sim.VisibilityAt(observer,site)!=Sight.Visible) continue;
            var ground = Land.Ground(site,.05f);
            void Box(Vector3 offset,Vector3 scale,Color colour,float roll=0) =>
                _wildParts.Put(new(new Basis(Vector3.Back,roll)*Basis.Identity.Scaled(scale),ground+offset),colour);
            Box(new(0,.14f,0),new(2.5f,.25f,2.1f),Stripe);
            for(int side=-1;side<=1;side+=2)
            {
                Box(new(.95f*side,.83f,-.91f),new(.13f,1.6f,.13f),Bristle);
                Box(new(.95f*side,.83f,.91f),new(.13f,1.6f,.13f),Bristle);
                if (z.Rank>0) Box(new(.66f*side,1.76f,0),new(1.55f,.19f,2.38f),z.Role==WildRole.Fish ? FishScale : Hide,-.42f*side);
            }
            if (z.Rank>1) Box(new(0,.69f,0),new(1.8f,.84f,1.7f),Bristle);
            if (z.Rank>2)
                for(int i=0;i<4;i++) Box(new(i*.39f-.61f,1.13f,.93f),new(.28f,.63f,.09f),z.Role==WildRole.Fish ? Foam : Horn);
        }
        foreach (var g in _sim.NearbyWild(_camera.FocusPoint,size*1.35f+12))
        {
            if (g.Crew != null)
                foreach (int id in g.Crew)
                    if (_sim.State.Citizens.TryGetValue(id,out var crew) && crew.Wild?.Boat is Point boat &&
                        crew.Wild.Target == g.Id && _sim.VisibilityAt(observer,boat)==Sight.Visible)
                        DrawSkiff(boat,crew,g);
            if (g.Carrion > 0 && _sim.VisibilityAt(observer,g.KillSite)==Sight.Visible)
            {
                var p = Land.Ground(g.KillSite,.19f);
                _wildBodies.Put(new(Basis.Identity.Scaled(new(.7f,.44f,1.19f)),p),Bristle);
                _wildParts.Put(new(Basis.Identity.Scaled(new(.55f,.32f,.22f)),p+Vector3.Back*.53f),Horn);
            }
            if (g.Count == 0 || _sim.VisibilityAt(observer,g.Position)!=Sight.Visible) { _herdPose.Remove(g.Id); continue; }
            if (g.Plant is { } crop)
            {
                bool tree = crop is FoodKind.WildFruits or FoodKind.Nuts or FoodKind.Honey;
                var basePoint=Land.Ground(g.Position);
                if (tree) _wildParts.Put(new(Basis.Identity.Scaled(new(.21f,2,.21f)),basePoint+Vector3.Up),Stripe);
                var crown=basePoint+Vector3.Up*(tree ? 2 : .58f);
                _wildBodies.Put(new(Basis.Identity.Scaled(tree?new(2.1f,2.2f,2.1f):new(1.44f,1.14f,1.44f)),crown),crop==FoodKind.Wheat ? Horn : Foliage);
                if (close)
                    for(int i=0;i<Math.Min(8,g.Count);i++)
                    {
                        var p=Point.Polar(i*2.39996f,tree?1:.68f);
                        var fruit=crown+new Vector3(p.X,.21f*(i%3),p.Y);
                        _wildBodies.Put(new(Basis.Identity.Scaled(Vector3.One*.22f),fruit),crop is FoodKind.Nuts or FoodKind.Honey ? Horn : Berry);
                    }
                continue;
            }
            Point centre = _herdPose.GetValueOrDefault(g.Id,g.Position);
            if (centre.DistanceTo(g.Position)>5 || _sim.VisibilityAt(observer,centre)!=Sight.Visible || ClothFlags.ReducedMotion)
                centre = g.Position;
            _herdPose[g.Id] = centre = Point.Lerp(centre,g.Position,1-MathF.Exp(-dt*6));
            int shown = Math.Min(g.Count,close ? 4 : 1);
            for (int i=0;i<shown;i++)
            {
                Point offset = i == 0 ? default : Point.Polar(i*2.4f+g.Id,(.68f+.65f*i)*g.Traits.Size);
                Point p = centre+offset;
                if (i>0 && (g.Traits.Aquatic ? !_sim.Water.Open(p) : !Land.Terrain.Walkable(p) || _sim.BlocksMovement(0,p))) continue;
                if (g.Traits.Aquatic && size>130) continue;
                Creature(p,g.Species,MathF.PI/2-g.Heading,g.Action,g.Id+i,close);
            }
        }
        _wildParts.End();
        _wildBodies.End();
    }

    private void DrawSkiff(Point p,Citizen crew,WildGroup target)
    {
        var job=crew.Wild!;
        Point dir = (job.Caught ? job.Launch : target.Position)-p;
        var boat = new Transform3D(new Basis(Vector3.Up,MathF.Atan2(dir.X,dir.Y)),
            new Vector3(p.X,.23f+.08f*MathF.Sin(_wildTime*3+crew.Id),p.Y));
        void Part(Vector3 offset,Vector3 scale,Color color,float angle=0) =>
            _wildParts!.Put(boat*new Transform3D(new Basis(Vector3.Right,angle)*Basis.Identity.Scaled(scale),offset),color);
        Part(default,new(1.36f,.32f,3.8f),Stripe);
        Part(new(0,.22f,0),new(1.27f,.16f,3.64f),Hide);
        Part(new(0,.74f,-.36f),new(.48f,.96f,.39f),Nations.Color(crew.Nation));
        Part(new(0,1.29f,-.36f),new(.38f,.36f,.35f),Horn);
        for (int sign=-1;sign<=1;sign+=2)
        {
            Part(new(sign*.66f,.36f,0),new(.12f,.42f,3.82f),Bristle);
            Part(new(sign*.99f,.04f,-1.46f),new(.11f,.04f,1.37f),Foam);
        }
        if (job.Catch > 0) Part(new(0,.54f,.9f),new(1,.43f,.84f),FishScale);
        if (job.Progress>0 && !job.Caught)
            for(int i=0;i<5;i++) Part(new(.43f*i-1,.1f,2.41f),new(.036f,.046f,2.4f),Horn);
    }

    private void Creature(Point p,WildSpecies species,float heading,WildAction action,int id,bool detail)
    {
        var animal=Wildlife.Species[species];
        float phase = _wildTime * (action is WildAction.Pursuit or WildAction.Fleeing ? 10 : 4.5f) + id;
        bool moving = action is WildAction.Roaming or WildAction.Fleeing or WildAction.Migration or WildAction.Pursuit;
        bool bird = animal.Form is WildForm.Duck or WildForm.Bird;
        bool rabbit = animal.Form == WildForm.Rabbit;
        bool large = animal.Form is WildForm.Bear or WildForm.Elephant or WildForm.Bovine;
        bool grazing = action is WildAction.Grazing or WildAction.Drinking or WildAction.Feeding;
        Color coat = species switch
        {
            WildSpecies.WildSheep or WildSpecies.Goose or WildSpecies.Alpaca => Down,
            WildSpecies.Elephant or WildSpecies.Wolf or WildSpecies.Rabbit or WildSpecies.Donkey => new("#8d8680"),
            WildSpecies.WildBoar or WildSpecies.Bear or WildSpecies.Bison or WildSpecies.Mammoth => Bristle,
            WildSpecies.Duck or WildSpecies.Crocodile => Feather,
            WildSpecies.WildCattle => Down, WildSpecies.Tiger or WildSpecies.Fox => new("#ba6834"),
            _=>Hide
        };
        float scale = Math.Max(.42f,animal.Size);
        float drop = action==WildAction.Resting ? .32f : 0;
        var baseAt = animal.Aquatic ? new Vector3(p.X,.06f+.064f*MathF.Sin(phase),p.Y) : Land.Ground(p,.02f);
        var root = new Transform3D(new Basis(Vector3.Up,heading).Scaled(Vector3.One*scale),baseAt);
        void Part(Vector3 at,Vector3 size,Color tint,float pitch=0,bool round=false) =>
            (round ? _wildBodies : _wildParts)!.Put(root*new Transform3D(new Basis(Vector3.Right,pitch)*Basis.Identity.Scaled(size),at),tint);
        if (animal.Aquatic)
        {
            Part(default,new(.42f,.24f,1.16f),FishScale,round:true);
            if (detail) Part(new(.09f*MathF.Sin(phase),0,-.61f),new(.07f,.46f,.25f),Foam);
            return;
        }
        bool low = animal.Form is WildForm.Crocodile or WildForm.Cat or WildForm.Dog or WildForm.Boar;
        float top = (low ? .58f : .89f)-drop+(moving?.065f*MathF.Sin(phase*2):0);
        if (rabbit && moving) top += .28f*Math.Max(0,MathF.Sin(phase));
        if(animal.Form==WildForm.Bee) { Part(new(0,2,.25f),Vector3.One*.63f,Horn,round:true); return; }
        float neck = animal.Form is WildForm.Horse or WildForm.Deer ? .72f : .28f;
        float feed = grazing ? .48f+.16f*MathF.Sin(phase*.52f) : 0;
        var head = new Vector3(0,top+neck-feed,.89f+feed*.29f);
        Part(new(0,top,0),new(large?.91f:.65f,large?.9f:.66f,1.56f),coat,round:true);
        Part(new(0,top+(neck-feed)*.5f,.69f),new(.42f,neck+.28f,.37f),coat,.44f+feed*1.4f);
        Part(head,new(.5f,.48f,.66f),coat,round:true);
        if (!detail) return;
        Part(head+new Vector3(0,-.075f,.32f),new(.31f,bird?.086f:.2f,bird?.43f:.27f),bird?Horn:Hoof);
        bool antlers = animal.Form is WildForm.Deer or WildForm.Bovine or WildForm.Goat;
        for(int side=-1;side<=1;side+=2)
        {
            Part(head+new Vector3(side*.222f,.04f,.11f),Vector3.One*.078f,Hoof);
            if (!bird) Part(head+new Vector3(side*.17f,rabbit?.46f:.22f,-.1f),new(.132f,rabbit?.77f:.23f,.15f),coat,-.34f);
            if (antlers)
            {
                Part(head+new Vector3(side*.33f,.32f,0),new(.108f,.56f,.095f),Horn,-.31f);
                Part(head+new Vector3(side*.26f,.23f,0),new(.24f,.095f,.08f),Horn);
            }
            if (animal.Form == WildForm.Elephant)
                Part(head+new Vector3(side*.25f,-.23f,.38f),new(.087f,.1f,.68f),Horn,.39f);
            for(int end=-1;end<=1;end+=2)
            {
                if (bird && end==1) continue;
                float stride = moving?.58f*MathF.Sin(phase)*side*end:0;
                float leg = Math.Max(.26f,top-.02f);
                Part(new(side*.184f,leg*.51f,bird ? -.064f : end*.49f+stride*.25f),new(large?.22f:.132f,leg,.16f),coat,-stride);
                Part(new(side*.184f,.082f+(moving?.1f*Math.Max(0,stride):0),bird ? .024f : end*.49f+stride*.43f),new(.14f,.127f,.21f),Hoof);
            }
        }
        if (animal.Form == WildForm.Elephant) Part(head+new Vector3(0,-.36f,.29f),new(.19f,.92f,.2f),coat,-.18f);
        if (animal.Form == WildForm.Horse) Part(new(0,top+.36f,.39f),new(.12f,.85f,.22f),Hoof,.57f);
        if (species==WildSpecies.WildCattle) Part(new(0,top+.12f,-.33f),new(.92f,.66f,.43f),Hoof,round:true);
        Part(new(0,top-.12f,-.8f),new(.16f,rabbit?.24f:.55f,.15f),rabbit?Down:Stripe,.5f+.21f*MathF.Sin(phase));
    }
}
