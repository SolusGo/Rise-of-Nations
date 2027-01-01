using Godot;
using Sovereign.Core;
namespace Sovereign.View;

internal sealed partial class WorldView
{
    private UnitView.Batch? _wildParts, _wildBodies;
    private readonly record struct VisibleHerd(Point Centre,Point Extent,StockKind Kind,int Count,int Young,int Id,Point? Destination=null);
    private readonly List<VisibleHerd> _grazing = [];
    private readonly Dictionary<int,(Point Centre,float Angle)> _herdPose = [];
    private Dictionary<int,(Point Centre,float Yaw)> _boatsLast = [], _boatsNow = [];
    private float _wildTime;
    private static readonly Color Hide = new("#98623e"), Hoof = new("#3f302a"), Horn = new("#efd4a4"),
        Down = new("#e3d6b7"), Stripe = new("#5d4333"), Bristle = new("#674b3b"), Foliage = new("#6f9546"),
        Berry = new("#b94548"), Foam = new("#b6e4df"), FishScale = new("#5d9088"), Feather = new("#394f4d");

    private void HerdInView(VisibleHerd pen,bool close,int observer)
    {
        int shown=Math.Min(pen.Count,close ? 6 : 2);
        if (shown==0 || pen.Centre.DistanceTo(_camera.FocusPoint)>_camera.Size*1.45f) return;
        int young=pen.Young==0 ? 0 : Math.Clamp((int)MathF.Round((float)shown*pen.Young/pen.Count),1,shown);
        var species=Wildlife.Model(pen.Kind);
        for(int i=0;i<shown;i++)
        {
            float seed=pen.Id%91+i*2.4f;
            Point p;
            float heading;
            WildAction action;
            if (pen.Destination is Point next)
            {
                // Follow the actual drive instead of grazing around its moving centre.
                var direction=next-pen.Centre;
                heading=MathF.Atan2(direction.X,direction.Y);
                p=pen.Centre-Point.Polar(MathF.PI/2-heading,(i/2)*1.17f)
                    +Point.Polar(-heading,(i%2-.5f)*.95f);
                action=WildAction.Migration;
            }
            else
            {
                float cycle=_wildTime*.61f+seed;
                float angle=seed+.27f*(cycle-MathF.Sin(cycle));
                float radius=i%2==0 ? .71f : .44f;
                p=pen.Centre+new Point(MathF.Sin(angle)*pen.Extent.X,MathF.Cos(angle)*pen.Extent.Y)*radius;
                heading=MathF.Atan2(MathF.Cos(angle)*pen.Extent.X,-MathF.Sin(angle)*pen.Extent.Y);
                action=MathF.Cos(cycle)<-.2f ? WildAction.Roaming : WildAction.Grazing;
            }
            if (!Land.Terrain.Walkable(p) || _sim.VisibilityAt(observer,p)!=Sight.Visible) continue;
            Creature(p,species,heading,action,pen.Id+i,close,pen.Kind,i>=shown-young);
        }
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
        float delta=dt*Math.Clamp(speed,0,3);
        _boatsNow.Clear();
        int observer = _sim.ObservationNation;
        foreach (var pen in _grazing) HerdInView(pen,close,observer);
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
                        crew.Wild.Target == g.Id && VisiblePerson(crew))
                        DrawSkiff(boat,crew,g,delta,close);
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
            float targetAngle=MathF.PI/2-g.Heading;
            if (!_herdPose.TryGetValue(g.Id,out var pose) || pose.Centre.DistanceTo(g.Position)>5 ||
                _sim.VisibilityAt(observer,pose.Centre)!=Sight.Visible || ClothFlags.ReducedMotion)
                pose=(g.Position,targetAngle);
            bool fast=g.Action is WildAction.Pursuit or WildAction.Fleeing;
            float blend=1-MathF.Exp(-delta*(fast?5.4f:2.6f));
            Point centre=Point.Lerp(pose.Centre,g.Position,blend);
            float angle=Mathf.LerpAngle(pose.Angle,targetAngle,Math.Min(1,blend*2));
            _herdPose[g.Id]=(centre,angle);
            var action=g.Action;
            if ((centre-g.Position).LengthSquared<.003f && action is WildAction.Roaming or WildAction.Migration)
                action=g.Traits.Predator ? WildAction.Resting : WildAction.Grazing;
            int shown = Math.Min(g.Count,close ? 4 : 1);
            for (int i=0;i<shown;i++)
            {
                Point offset = i == 0 ? default : Point.Polar(i*2.4f+g.Id,(.68f+.65f*i)*g.Traits.Size);
                Point p = centre+offset;
                if (i>0 && (g.Traits.Aquatic ? !_sim.Water.Open(p) : !Land.Terrain.Walkable(p) || _sim.BlocksMovement(0,p))) continue;
                if (g.Traits.Aquatic && size>130) continue;
                Creature(p,g.Species,angle,action,g.Id+i,close);
            }
        }
        (_boatsNow,_boatsLast)=(_boatsLast,_boatsNow);
        _wildParts.End();
        _wildBodies.End();
    }

    // The simulation keeps the return beach as the worker's land position.
    // Picking, following and highlighting use the same boat as the renderer.
    internal bool VisiblePerson(Citizen crew) => crew.Wild?.Boat is Point boat
        ? crew.Nation==_sim.ObservationNation || _sim.VisibilityAt(_sim.ObservationNation,boat)==Sight.Visible
        : _sim.CanSeeCitizen(_sim.ObservationNation,crew);

    // Keep the inspector and follow camera on staff who step indoors, but
    // allow clicks and drag selections to pass through to the building.
    internal bool CanPickPerson(Citizen crew) => VisiblePerson(crew) && _sim.IndoorWorkplace(crew) == null;

    private bool TryPersonPosition(int id,out Point position)
    {
        if(_sim.State.Citizens.TryGetValue(id,out var crew) && crew.Wild?.Boat!=null &&
            _boatsLast.TryGetValue(id,out var skiff) && VisiblePerson(crew))
        {
            position=skiff.Centre;
            return true;
        }
        return _units.TryPosition(id,out position);
    }

    private void DrawSkiff(Point p,Citizen crew,WildGroup target,float delta,bool close)
    {
        var job=crew.Wild!;
        Point dir = (job.Caught ? job.Launch : target.Position)-p;
        bool fishing = job.Progress>0 && !job.Caught && dir.LengthSquared<.45f;
        float yaw=MathF.Atan2(dir.X,dir.Y);
        if (!ClothFlags.ReducedMotion && _boatsLast.TryGetValue(crew.Id,out var old) &&
            old.Centre.DistanceTo(p)<4 && _sim.VisibilityAt(_sim.ObservationNation,old.Centre)==Sight.Visible)
        {
            p=Point.Lerp(old.Centre,p,1-MathF.Exp(-delta*12));
            yaw=fishing ? old.Yaw : Mathf.LerpAngle(old.Yaw,yaw,1-MathF.Exp(-delta*6));
        }
        _boatsNow[crew.Id]=(p,yaw);
        float swell=MathF.Sin(_wildTime*3+crew.Id);
        var boat = new Transform3D(new Basis(Vector3.Up,yaw)*new Basis(Vector3.Right,swell*.031f),
            new Vector3(p.X,.23f+.064f*swell,p.Y));
        void Part(Vector3 offset,Vector3 scale,Color color,float angle=0) =>
            _wildParts!.Put(boat*new Transform3D(new Basis(Vector3.Right,angle)*Basis.Identity.Scaled(scale),offset),color);
        bool trawler = _sim.KnowsFood(crew.Nation,10);
        float stroke = MathF.Sin(_wildTime*4.5f+crew.Id);
        Color paint=Nations.Color(crew.Nation);
        Part(default,new(1.36f,.34f,3.22f),trawler?paint:Stripe);
        Part(new(0,.22f,0),new(1.27f,.16f,3.21f),Hide);
        _wildBodies!.Put(boat.TranslatedLocal(new(0,.12f,1.51f)).ScaledLocal(new(1.33f,.56f,1.63f)),trawler?paint:Hide);
        float lean=fishing ? .33f+.14f*stroke : trawler ? 0 : -.14f*stroke;
        Part(new(0,.78f,-.36f),new(.48f,.96f,.39f),paint,lean);
        Part(new(0,1.36f,-.36f+lean*.5f),new(.38f,.36f,.35f),Horn);
        if (close) Part(new(0,1.56f,-.36f+lean*.5f),new(.49f,.12f,.49f),Hide);
        for (int sign=-1;sign<=1;sign+=2)
        {
            Part(new(sign*.66f,.36f,0),new(.12f,.42f,3.25f),trawler?paint:Bristle);
            if (!fishing)
            {
                var spray=boat.TranslatedLocal(new(sign*.95f,-.14f,-1.33f));
                spray.Basis*=new Basis(Vector3.Up,-sign*.23f);
                _wildParts!.Put(spray.ScaledLocal(new(.081f,.055f,1.64f+.46f*stroke)),Foam);
            }
            if (close)
            {
                Part(new(sign*.28f,.94f,-.14f+lean*.34f),new(.12f,.15f,.61f),Horn,.32f+lean);
                Part(new(sign*.64f,.59f,.03f),new(.09f,.06f,3.17f),Down);
            }
            if (!trawler)
            {
                float reach = fishing ? 0 : .5f*stroke;
                var oar = boat*new Transform3D(new Basis(Vector3.Up,-sign*reach)*
                    new Basis(Vector3.Back,-sign*.39f),new(sign*1.07f,.46f,-.26f+reach));
                _wildParts!.Put(oar.ScaledLocal(new(1.9f,.07f,.088f)),Horn);
                _wildParts.Put(oar.TranslatedLocal(new(sign*.88f,0,0)).ScaledLocal(new(.46f,.12f,.32f)),Hide);
            }
            else Part(new(.52f*sign,1.06f,-1.15f),new(.11f,1.56f,.18f),Horn);
        }
        if (trawler)
        {
            Part(new(0,1.85f,-1.28f),new(1.36f,.15f,1.21f),Nations.Color(crew.Nation));
            Part(new(0,1.08f,-1.48f),new(1.15f,1.43f,.68f),FishScale);
            Part(new(0,2.26f,-1.43f),new(.15f,.73f,.16f),Stripe);
            if (close)
            {
                Part(new(.23f,2.44f,-1.49f),new(.41f,.24f,.05f),paint);
                Part(new(0,1.43f,-1.12f),new(.92f,.42f,.05f),Feather);
                for (int side=-1;side<=1;side+=2)
                    Part(new(side*.59f,1.37f,-1.45f),new(.05f,.52f,.41f),Feather);
            }
        }
        if (job.Catch > 0)
        {
            Part(new(0,.54f,.9f),new(1,.43f,.84f),Stripe);
            if (close)
                for(int i=-1;i<=1;i++)
                    _wildBodies.Put(boat.TranslatedLocal(new(i*.28f,.77f,.9f)).ScaledLocal(new(.24f,.22f,.74f)),FishScale);
        }
        if (fishing)
            for(int i=0;i<6;i++)
            {
                float rise=.1f+.14f*MathF.Sin(_wildTime*2+i*.45f);
                Part(new(.43f*i-1,rise,2.41f),new(.036f,.046f,2.4f),Horn);
                Part(new(.07f,rise,1.43f+.42f*i),new(2.15f,.046f,.036f),Horn);
            }
    }

    private void Creature(Point p,WildSpecies species,float heading,WildAction action,int id,bool detail,
        StockKind? domestic=null,bool young=false)
    {
        var animal=Wildlife.Species[species];
        float beat = Math.Clamp(1.22f-animal.Size*.23f,.64f,1.3f)*(young?1.28f:1);
        float phase = _wildTime * beat * (action is WildAction.Pursuit or WildAction.Fleeing ? 10 : 4.5f) + id;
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
            WildSpecies.Duck => Feather, WildSpecies.Crocodile => new("#66784b"),
            WildSpecies.WaterBuffalo => new("#494949"), WildSpecies.Buffalo => new("#57463b"),
            WildSpecies.Camel => new("#c89563"), WildSpecies.Moose => new("#684533"),
            WildSpecies.Hare or WildSpecies.Antelope => new("#c79e67"), WildSpecies.WildCat => new("#ad8f6a"),
            WildSpecies.Reindeer => new("#827262"), WildSpecies.Elk => new("#9f754c"),
            WildSpecies.WildCattle => Down, WildSpecies.Tiger or WildSpecies.Fox => new("#ba6834"),
            _=>Hide
        };
        if (domestic==StockKind.Pigs) coat=new("#cb9185");
        if (domestic==StockKind.Dogs) coat=id%2==0 ? Down : Hide;
        if (domestic==StockKind.Mules) coat=Stripe;
        float scale = Math.Max(.42f,animal.Size)*(young?.62f:1);
        float drop = action==WildAction.Resting ? .32f : 0;
        var baseAt = animal.Aquatic ? new Vector3(p.X,.06f+.064f*MathF.Sin(phase),p.Y) : Land.Ground(p,.02f);
        var root = new Transform3D(new Basis(Vector3.Up,heading).Scaled(Vector3.One*scale),baseAt);
        void Part(Vector3 at,Vector3 size,Color tint,float pitch=0,bool round=false) =>
            (round ? _wildBodies : _wildParts)!.Put(root*new Transform3D(new Basis(Vector3.Right,pitch)*Basis.Identity.Scaled(size),at),tint);
        if (animal.Aquatic)
        {
            if (animal.Form==WildForm.Shell)
            {
                bool crab=species==WildSpecies.Crustacean;
                Part(default,new(.99f,.46f,.81f),crab?Berry:Down,round:true);
                if (detail)
                    for (int i=-1;i<=1;i+=2)
                    {
                        if (!crab) Part(new(.12f*i,.18f,0),new(.08f,.1f,.61f),Stripe);
                        else
                        {
                            Part(new(.48f*i,.08f,.49f),new(.3f,.31f,.4f),Berry,.25f*MathF.Sin(phase));
                            for (int j=0;j<3;j++) Part(new(.45f*i,0,-.38f+j*.22f),new(.5f,.07f,.09f),Bristle);
                        }
                    }
                return;
            }
            Color scales=species switch
            {
                WildSpecies.RiverFish=>new("#80a893"), WildSpecies.LakeFish=>new("#bd9f64"),
                WildSpecies.DeepWaterFish=>new("#47739b"), _=>FishScale
            };
            float tailWave=MathF.Sin(phase*(species==WildSpecies.RiverFish ? 2.5f : 1.42f));
            Part(default,new(.42f,species==WildSpecies.LakeFish?.32f:.24f,1.16f),scales,round:true);
            if (detail)
            {
                var tail=new Basis(Vector3.Up,tailWave*.56f);
                _wildParts!.Put(root*new Transform3D(tail*Basis.Identity.Scaled(new(.072f,.44f,.31f)),
                    new(-.12f*tailWave,0,-.61f)),Foam);
                Part(new(0,.13f,-.09f),new(.06f,.18f,.24f),Feather,.5f);
                Part(new(0,.12f,.34f),new(.28f,.048f,.07f),Hoof);
            }
            return;
        }
        if (animal.Form==WildForm.Crocodile)
        {
            float sway=moving ? .21f*MathF.Sin(phase) : .025f*MathF.Sin(phase*.5f);
            Part(new(0,.28f,0),new(.69f,.42f,1.81f),coat,round:true);
            Part(new(0,.27f,1),new(.41f,.21f,.95f),coat);
            for(int i=0;i<4;i++)
                Part(new(sway*i*.61f,.24f-i*.029f,-.79f-i*.29f),new(.45f-.095f*i,.29f-.052f*i,.41f),coat);
            if (!detail) return;
            for(int i=0;i<7;i++) Part(new(0,.46f,-.57f+i*.18f),new(.27f,.13f,.072f),Feather);
            for(int side=-1;side<=1;side+=2)
            {
                Part(new(.17f*side,.38f,.83f),new(.08f,.083f,.1f),Horn);
                for(int end=-1;end<=1;end+=2)
                    Part(new(side*.35f,.15f,end*.45f+side*end*sway*.55f),new(.35f,.2f,.19f),coat);
            }
            return;
        }
        bool low = animal.Form is WildForm.Cat or WildForm.Dog or WildForm.Boar;
        float top = (low ? .58f : .89f)-drop+(moving?.065f*MathF.Sin(phase*2):0);
        bool roo=species==WildSpecies.Kangaroo;
        if (rabbit && moving) top += (roo?.52f:.28f)*Math.Max(0,MathF.Sin(phase));
        if (animal.Form==WildForm.Bee)
        {
            float height=2+.35f*MathF.Sin(phase*2);
            Part(new(0,height,.25f),new(.44f,.4f,.65f),Horn,round:true);
            if (detail)
            {
                Part(new(0,height,.22f),new(.45f,.41f,.14f),Hoof,round:true);
                for(int i=-1;i<=1;i+=2) Part(new(.35f*i,height+.12f*MathF.Sin(phase*5),.22f),
                    new(.53f,.073f,.37f),Foam,round:true);
            }
            return;
        }
        bool flying=bird && moving && species!=WildSpecies.Chicken;
        if (flying) top+=.9f+.21f*MathF.Sin(phase);
        if (action==WildAction.Defence) top+=.16f*Math.Abs(MathF.Sin(phase));
        float neck = species switch
        {
            WildSpecies.Llama or WildSpecies.Camel => 1.02f, WildSpecies.Alpaca => .86f,
            WildSpecies.Goose or WildSpecies.Kangaroo => .72f, WildSpecies.Duck => .36f,
            _=>animal.Form is WildForm.Horse or WildForm.Deer ? .72f : .28f
        };
        float feed = grazing && !low ? (.44f+.18f*MathF.Sin(phase*(bird?1.5f:.51f)))*(.72f+neck) : 0;
        var head = new Vector3(.042f*MathF.Sin(phase*.5f),top+neck-feed,(roo?.51f:.89f)+feed*.29f);
        bool fleece=species is WildSpecies.WildSheep or WildSpecies.Alpaca;
        Part(new(0,top,0),new(large||fleece?.91f:.65f,large||fleece?.9f:.66f,rabbit?1.1f:1.56f),coat,roo?-.79f:0,true);
        Part(new(0,top+(neck-feed)*.5f,roo?.41f:.69f),new(.42f,neck+.28f,.37f),coat,.44f+feed*1.1f);
        Color face=species==WildSpecies.Duck?new("#31675a"):species==WildSpecies.WildSheep?Stripe:coat;
        Part(head,new(.5f,.48f,.66f),face,round:true);
        if (!detail)
        {
            if (!flying) Part(new(0,top*.4f,0),new(.34f,top*.8f,.68f),coat);
            return;
        }
        Part(head+new Vector3(0,-.075f,.32f),new(.31f,bird?.086f:.2f,bird?.43f:.27f),bird?Horn:Hoof);
        bool antlers = !young && (animal.Form is WildForm.Deer or WildForm.Bovine || species==WildSpecies.WildGoat);
        for(int side=-1;side<=1;side+=2)
        {
            if (bird)
            {
                if (flying)
                {
                    var flap = new Basis(Vector3.Back,side*.95f*MathF.Sin(phase*1.6f));
                    var hinge = root*new Transform3D(flap,new(.21f*side,top,.12f));
                    _wildBodies!.Put(hinge.TranslatedLocal(new(side*.48f,0,0)).ScaledLocal(new(1.21f,.13f,.73f)),Down);
                    _wildParts!.Put(hinge.TranslatedLocal(new(side*1.04f,0,-.12f)).ScaledLocal(new(.48f,.08f,.56f)),Feather);
                }
                else Part(new(side*.28f,top+.07f,-.14f),new(.24f,.46f,.84f),Feather,round:true);
            }
            Part(head+new Vector3(side*.222f,.04f,.11f),Vector3.One*.078f,Hoof);
            if (!bird)
            {
                float ear=species switch { WildSpecies.Hare=>.91f,WildSpecies.Rabbit=>.63f,
                    WildSpecies.Donkey=>domestic==StockKind.Mules?.42f:.54f, WildSpecies.Llama or WildSpecies.Kangaroo=>.38f,_=>.23f };
                if (animal.Form==WildForm.Elephant)
                    Part(head+new Vector3(side*.39f,.03f,-.11f),new(.48f,.68f,.14f),coat,.21f*MathF.Sin(phase),true);
                else Part(head+new Vector3(side*.17f,.13f+ear*.36f,-.1f),new(.132f,ear,.15f),coat,-.31f+.17f*MathF.Sin(phase));
            }
            if (antlers)
            {
                bool buffalo=species is WildSpecies.Buffalo or WildSpecies.WaterBuffalo;
                float spread=species==WildSpecies.WaterBuffalo?.68f:buffalo?.48f:.33f;
                float height=species switch { WildSpecies.Elk or WildSpecies.Antelope => .78f,
                    WildSpecies.WildGoat=>.64f,WildSpecies.Bison or WildSpecies.WildCattle=>.24f,_=>.47f };
                Part(head+new Vector3(side*spread,.21f+height*.4f,0),new(.108f,height,.095f),Horn,species==WildSpecies.WildGoat?-.81f:-.31f);
                Part(head+new Vector3(side*(spread+.14f)*.5f,.23f,0),new(spread-.06f,.095f,.08f),Horn);
                if (species==WildSpecies.Moose)
                    Part(head+new Vector3(side*.47f,.48f,-.08f),new(.51f,.34f,.085f),Horn,-.3f,true);
                if (species is WildSpecies.Elk or WildSpecies.Deer or WildSpecies.Reindeer or WildSpecies.Moose)
                    for(int tine=0;tine<(species==WildSpecies.Deer?1:3);tine++)
                        Part(head+new Vector3(side*(.34f+.09f*tine),.52f+.083f*tine,-.048f*tine),new(.061f,.27f,.083f),Horn,.53f);
            }
            if (animal.Form == WildForm.Elephant)
                Part(head+new Vector3(side*.25f,-.23f,.38f),new(.087f,.1f,.68f),Horn,.39f);
            for(int end=-1;end<=1;end+=2)
            {
                if (flying || (bird || roo) && end==1) continue;
                float stride = moving?.58f*MathF.Sin(phase)*(rabbit?end:side*end):0;
                float leg = Math.Max(.26f,top-.02f);
                if (roo)
                {
                    Part(new(side*.21f,top-.28f,-.04f),new(.32f,.72f,.47f),coat,.75f+stride*.54f,true);
                    Part(new(side*.18f,top-.66f,-.08f),new(.12f,.57f,.15f),coat,-.43f+stride);
                    Part(new(side*.19f,top-.82f,.12f),new(.15f,.13f,.62f),Hoof);
                    Part(new(side*.21f,top+.17f,.47f),new(.092f,.47f,.12f),coat,-.62f);
                    continue;
                }
                Part(new(side*.184f,leg*.51f,bird ? -.064f : end*.49f+stride*.25f),new(large?.22f:.132f,leg,.16f),coat,-stride);
                Part(new(side*.184f,.082f+(moving?.1f*Math.Max(0,stride):0),bird ? .024f : end*.49f+stride*.43f),new(.14f,.127f,.21f),Hoof);
            }
        }
        if (roo) { Part(new(0,top-.32f,-.77f),new(.25f,.21f,1.62f),coat,-.36f+.1f*MathF.Sin(phase));return; }
        if (species==WildSpecies.Bison) Part(new(0,top+.24f,.38f),new(.96f,.85f,.81f),Stripe,round:true);
        if (species==WildSpecies.Reindeer) Part(new(0,top+.28f,.66f),new(.46f,.77f,.42f),Down,.43f,true);
        if (species==WildSpecies.Fox || domestic==StockKind.Dogs)
        {
            var sway=MathF.Sin(phase*(domestic==StockKind.Dogs?1.73f:.54f));
            Part(new(.23f*sway,top,-.92f),new(.27f,.29f,.78f),coat,round:true);
            Part(new(.3f*sway,top+.02f,-1.24f),new(.18f,.2f,.28f),Down,round:true);
            return;
        }
        if (animal.Form == WildForm.Elephant)
        {
            Part(head+new Vector3(.05f*MathF.Sin(phase),-.36f,.29f),new(.19f,.92f,.2f),coat,-.18f+.21f*MathF.Sin(phase*.61f));
            if (species==WildSpecies.Mammoth)
                for(int side=-1;side<=1;side+=2)
                    Part(head+new Vector3(side*.25f,-.16f,.93f),new(.09f,.11f,.7f),Horn,-.62f);
        }
        if (species==WildSpecies.Tiger)
            for(int i=0;i<4;i++) Part(new(0,top+.04f,-.47f+.28f*i),new(.65f,.66f,.1f),Hoof,round:true);
        if (species==WildSpecies.Lion) Part(head+new Vector3(0,0,-.19f),new(.74f,.78f,.56f),Bristle,round:true);
        if (species==WildSpecies.Camel) Part(new(0,top+.31f,-.16f),new(.61f,.69f,.8f),coat,round:true);
        if (species==WildSpecies.Chicken) Part(head+new Vector3(0,.24f,0),new(.12f,.23f,.34f),Berry,round:true);
        if (animal.Form == WildForm.Horse) Part(new(0,top+.36f,.39f),new(.12f,.85f,.22f),Hoof,.57f);
        if (species==WildSpecies.WildCattle) Part(new(0,top+.12f,-.33f),new(.92f,.66f,.43f),Hoof,round:true);
        Part(new(0,top-.12f,-.8f),new(.16f,rabbit?.24f:.55f,.15f),rabbit?Down:Stripe,.5f+.21f*MathF.Sin(phase));
    }
}
