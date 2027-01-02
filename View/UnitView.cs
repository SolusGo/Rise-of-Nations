using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

internal sealed partial class UnitView
{
    private sealed class Motion(Point position, float heading)
    {
        public Point Position = position;
        // Immutable terrain. Keep the simulation point's height across draws,
        // even as interpolated feet evict entries from the shared terrain cache.
        // Compare raw coordinates so no two nearby soldiers share a height.
        private uint _terrainX = uint.MaxValue, _terrainY;
        private float _terrainHeight;

        public float SampleTerrain(Landscape land, Point at, bool remember)
        {
            uint x = BitConverter.SingleToUInt32Bits(at.X), y = BitConverter.SingleToUInt32Bits(at.Y);
            if (_terrainX == x && _terrainY == y) return _terrainHeight;
            float height = land.GroundHeight(at);
            if (remember) (_terrainX, _terrainY, _terrainHeight) = (x, y, height);
            return height;
        }

        public Vector3 Ground(Landscape land, float lift) =>
            new(Position.X, SampleTerrain(land, Position, false) + lift, Position.Y);

        public float Heading = heading;
        // Keep the last yaw only. Lean, bank and equipment still use
        // this frame's values, even when the unit's feet are stationary.
        private uint _yawBits=uint.MaxValue;
        private (float Sin,float Cos) _yaw;
        public (float Sin,float Cos) Yaw(float angle)
        {
            uint bits=BitConverter.SingleToUInt32Bits(angle);
            if(bits!=_yawBits)
            {
                _yawBits=bits;
                _yaw=MathF.SinCos(angle);
            }
            return _yaw;
        }
        // Formation headings often remain fixed for hundreds of draws.
        // Cache only exact inputs. A turn can still advance on every frame.
        private uint _facingX, _facingY;
        private float _targetAngle, _fromAngle, _turnError;

        public float TurnError(Point facing)
        {
            if (!(facing.LengthSquared > .00001f)) return 0;
            uint x = BitConverter.SingleToUInt32Bits(facing.X), y = BitConverter.SingleToUInt32Bits(facing.Y);
            if (_facingX != x || _facingY != y)
            {
                _facingX = x;
                _facingY = y;
                _targetAngle = MathF.Atan2(facing.X, facing.Y);
            }
            else if (BitConverter.SingleToUInt32Bits(_fromAngle) == BitConverter.SingleToUInt32Bits(Heading))
                return _turnError;
            _fromAngle = Heading;
            return _turnError = Mathf.AngleDifference(Heading, _targetAngle);
        }

        public Point Last = position, Next = position;
        public Point? Entering;
        public bool Leaving;
        public float Blend = 1, Bank, Brake;
        public Vector3? LeftPlant, RightPlant;
        public float StepAge = 1;
        public Vector3 StepPoint;
        public Transform3D Pole;
        public bool Backhand;
        public Vector3? BladeTip;
        public float Wheel, Axle;
        public Vector3? Muzzle;
        public float AlertAge = 10;
        public float Stride;
        public float Pace;
        public float Work;
        public float Cycle;
        public float Carry;
        public float Ready;
        public float Brace, Panic, Surrender, Charge;
        public float Shield, Overhead, Press, Reverse, Aim, Stumble, Drill, GunSpread, Loader, Handoff, Cheer, PriorHorse, CueStrength;
        public float ShyAge=10, GestureAge=10, SwapAge=10;
        public bool Initialised, Officer, ShieldWasUp, WasBraced, WasDrawing, Unlimbered, Withdrawing, Won, Lift, Secondary;
        public Manoeuvre Intent;
        public FieldWeapon Weapon;
        public long CommandUntil;
        public float Speed;
        public float Run;
        public float ChipAge = 1;
        public Vector3 Contact;
        public GameCue Material;
        public float StrikeAge = 10;
        public bool RangedStrike;
        public float HitAge = 10;
        public float RallyAge = 10;
        public long Frame;
    }

    internal sealed class Batch(Node3D root, Mesh mesh, bool luminous = false, Material? material = null, bool animated = false)
    {
        private readonly MultiMesh _mesh = Create(root, mesh, luminous, material, animated);
        private readonly int Stride = animated?20:16;
        private float[] _buffer = [];
        private int _used;
        private int _underusedFrames;
        private int _allocated, _visible = -1;
        private Color _lastColor, _lastTint;
        private readonly Dictionary<Color, Color> _linearColors = [];
        internal void UseModel(Mesh model) => _mesh.Mesh = model;
        public int UploadedBytes => _used == 0 ? 0 : _buffer.Length * sizeof(float);

        private static MultiMesh Create(Node3D root, Mesh mesh, bool luminous, Material? material, bool animated)
        {
            var instances = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = animated, Mesh = mesh
            };
            root.AddChild(new MultiMeshInstance3D { Multimesh = instances, MaterialOverride = material ?? Art.VertexPaint(false, luminous),
                CastShadow = luminous ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On });
            return instances;
        }

        // Reserve the predictable parts of a crowd in one step, before
        // writing any transforms. Godot uploads even the unused capacity.
        public void Begin(int count = 0)
        {
            _used = 0;
            if (count > _buffer.Length / Stride)
                _buffer = new float[Math.Max(16, count + count / 4) * Stride];
        }

        // Give the sample instance real bounds. A collapsed basis can be
        // culled before its material has reached the driver.
        internal void PrepareMaterial(Vector3 belowGround)
        {
            if (_used == 0)
                Put(new Transform3D(Basis.Identity.Scaled(Vector3.One * .02f), belowGround), Colors.White);
        }

        internal int Count => _used;

        // Animated batches carry joint poses or uniform parameters.
        internal Point RankPosition(int slot) => new(_buffer[slot*Stride+3],_buffer[slot*Stride+11]);
        internal void UploadRanks() => _mesh.Buffer = _buffer;

        public void Put(Transform3D pose, Color color, Color joints=default, bool linear=false, int slot=-1)
        {
            int offset = (slot < 0 ? _used++ : slot) * Stride;
            if (offset == _buffer.Length)
            {
                int capacity = _buffer.Length / Stride;
                Array.Resize(ref _buffer, (capacity + Math.Max(16, capacity / 3)) * Stride);
            }
            var instance = _buffer.AsSpan(offset, Stride);
            Vector3 x = pose.Basis.X, y = pose.Basis.Y, z = pose.Basis.Z;
            Vector3 origin = pose.Origin;
            instance[0] = x.X;
            instance[1] = y.X;
            instance[2] = z.X;
            instance[3] = origin.X;
            instance[4] = x.Y;
            instance[5] = y.Y;
            instance[6] = z.Y;
            instance[7] = origin.Y;
            instance[8] = x.Z;
            instance[9] = y.Z;
            instance[10] = z.Z;
            instance[11] = origin.Z;
            if (!linear && color != _lastColor)
            {
                _lastColor = color;
                if (!_linearColors.TryGetValue(color, out _lastTint))
                {
                    _lastTint = color.SrgbToLinear();
                    if (_linearColors.Count < 2048) _linearColors.Add(color, _lastTint);
                }
            }
            var tint=linear?color:_lastTint;
            instance[12] = tint.R;
            instance[13] = tint.G;
            instance[14] = tint.B;
            instance[15] = tint.A;
            if(Stride==20)
            {
                instance[16]=joints.R;
                instance[17]=joints.G;
                instance[18]=joints.B;
                instance[19]=joints.A;
            }
        }

        public void End()
        {
            if (_buffer.Length > 64 * Stride && _used * 4 * Stride < _buffer.Length)
            {
                if (++_underusedFrames >= (_buffer.Length >= 1024 * Stride ? 24 : 90))
                {
                    Array.Resize(ref _buffer, Math.Max(64, _used + _used / 2) * Stride);
                    if (_used == 0)
                    {
                        _mesh.InstanceCount = _allocated = 0;
                        _visible = -1;
                    }
                    _underusedFrames = 0;
                }
            }
            else _underusedFrames = 0;
            if (_used > 0)
            {
                if (_allocated != _buffer.Length / Stride)
                {
                    _mesh.InstanceCount = _allocated = _buffer.Length / Stride;
                    _visible = -1;
                }
                _mesh.Buffer = _buffer;
            }
            if (_visible != _used) _mesh.VisibleInstanceCount = _visible = _used;
        }
    }

    private readonly List<MultiMesh> _standards = [];
    private readonly List<Citizen> _drawnCitizens = [];
    private readonly List<Motion?> _drawnMotion = [];
    private readonly SpatialIndex<Citizen> _neighbourhoods = new(48, 9);
    private readonly SpatialIndex<Citizen> _nearbyFlags = new(12);
    private readonly List<int> _expired = [];
    private long _indexedTick = -1, _frame;
    private int _indexedCount;
    private readonly Node3D _root;

    private readonly Dictionary<int, Motion> _motion = [];
    private readonly Simulation _sim;
    private readonly Landscape _land;
    private readonly NationVisuals _nations;
    private readonly Batch _body, _head, _cap, _hair, _belt, _apron, _cloak;
    private readonly Batch _limb, _hand, _boot, _shield, _sword, _knife, _bow, _quiver, _axe, _pick, _hammer, _sickle, _bundle, _timber, _basket;
    private readonly Batch _shade, _dust, _foot, _gaiter, _sleeve, _vambrace, _pauldron, _sunHat;
    private readonly ShaderMaterial _mantle = UnitModels.MovingCloth();
    private readonly Batch _plume, _bag, _cartridges, _bedroll, _sash;
    private readonly Batch[] _single;
    private static readonly Color Boot = new("#433631"), Trouser = new("#58524a"), String = new("#c8bb9b");
    private static readonly Color[] WorkerCloth = [new("#c8b89d"), new("#739286"), new("#a55f48"), new("#718596"), new("#b68f60")];
    private static readonly Color CapTrim = new("#d0ad71");
    private static readonly Color AshWood = new("#ae7546"), Hide = new("#75472f"), Flint = new("#c3c9bf");
    private static readonly Color[] Skin = Enumerable.Range(0, 7)
        .Select(i => new Color("#efc7a6").Lerp(new Color("#985c43"), i / 8f)).ToArray();
    private static readonly Color[] Hair = Enumerable.Range(0, 6)
        .Select(i => new Color("#422e26").Lerp(new Color("#bd8758"), i / 6f)).ToArray();
    private float _time;
    private bool _simplified, _distant, _fine, _crowd;
    private bool _effects;
    private readonly HashSet<Point> _toolPositions = [];
    public bool HasToolContact(Point point) => _toolPositions.Contains(point);
    internal event Action<Vector3>? Footfall;
    internal event Action<Vector3,int>? Hoofbeat;
    internal event Action<Vector3,int>? StandardRaised;
    internal Vector3? Muzzle(int id) => _motion.TryGetValue(id,out var state) ? state.Muzzle : null;
    internal void Acknowledge(int id)
    {
        if (_motion.TryGetValue(id,out var motion)) motion.AlertAge=0;
    }
    internal event Action<GameCue, Point, int, bool>? Impact;
    internal int DrawnCount => _drawnCitizens.Count;
    internal int FullDetailCount { get; private set; }
    internal int SimplifiedCount { get; private set; }
    internal int DistantCount { get; private set; }
    internal int UploadedBytes => _rankBodies.Sum(batch=>batch.UploadedBytes) + _single.Sum(batch => batch.UploadedBytes) + _limb.UploadedBytes + _hand.UploadedBytes + _boot.UploadedBytes;
    internal double PoseMilliseconds { get; private set; }
    internal double UploadMilliseconds { get; private set; }

    private readonly List<(Batch Layer, Mesh Normal, Lazy<Mesh> Close)> _portraitModels = [];
    private bool _closeModels;

    public UnitView(Node3D root, Simulation sim, Landscape land, NationVisuals nations)
    {
        _sim = sim;
        _land = land;
        _nations = nations;
        _root = root;
        PrepareRankBodies(root);
        var steel = Art.VertexPaint();
        steel.Metallic = .36f;
        steel.MetallicSpecular = .56f;
        steel.Roughness = .36f;
        Batch Portrait(Func<bool,Mesh> create, Material? finish = null)
        {
            var normal = create(false);
            var layer = new Batch(root,normal,material:finish);
            _portraitModels.Add((layer,normal,new Lazy<Mesh>(() => create(true))));
            return layer;
        }
        _body = Portrait(UnitModels.Tunic); _head = Portrait(UnitModels.Head); _cap = Portrait(UnitModels.Cap);
        _hair = Portrait(UnitModels.Hair);
        PrepareMilitaryDress(root);
        _belt = new(root, UnitModels.Belt()); _apron = new(root, UnitModels.Apron()); _cloak = new(root, UnitModels.Mantle(), material: _mantle);
        _sunHat = Portrait(UnitModels.SunHat);
        _foot = Portrait(UnitModels.Footwear);
        _gaiter = Portrait(UnitModels.Gaiter);
        _sleeve = Portrait(UnitModels.Sleeve);
        _vambrace = new(root, UnitModels.Bracer());
        _pauldron = new(root, UnitModels.Pauldron(), material:steel);
        _shade = new(root, new PlaneMesh { Size = new(1.32f, 1.14f) }, true, UnitModels.ContactShadow());
        var dust = UnitModels.Dust();
        dust.SetShaderParameter("grain", SurfaceDetail.Tile);
        _dust = new(root, new QuadMesh { Size = Vector2.One }, true, dust);
        _limb = new(root, new CylinderMesh { TopRadius = .43f, BottomRadius = .5f, Height = 1, RadialSegments = 7, Rings = 0 });
        _hand = new(root, UnitModels.Hand());
        _boot = new(root, new BoxMesh { Size = Vector3.One });
        _shield = new(root, UnitModels.Shield()); _sword = new(root, UnitModels.Blade(false), material:steel);
        _knife = new(root, UnitModels.Blade(true), material:steel);
        _bow = new(root, UnitModels.Bow()); _quiver = new(root, UnitModels.Quiver()); _axe = new(root, UnitModels.Tool(false, false));
        _pick = new(root, UnitModels.Tool(true, false)); _hammer = new(root, UnitModels.Tool(false, true));
        _sickle = new(root, UnitModels.Sickle()); _bundle = new(root, UnitModels.Bundle());
        _timber = new(root, UnitModels.Timber()); _basket = new(root, UnitModels.Basket());
        _plume = new(root, UnitModels.Plume());
        _bag = new(root, UnitModels.FieldBag());
        _cartridges = new(root, UnitModels.CartridgeBelt());
        _bedroll = new(root, UnitModels.ScoutRoll());
        _sash = new(root, UnitModels.HonourSash());
        _single = [.._coats, .._caps, .._mapTroops, _plume, _bag, _cartridges, _bedroll, _sash, _body, _head, _cap, _hair, _belt, _apron, _cloak, _shield, _sword, _knife, _bow, _quiver,
            _axe, _pick, _hammer, _sickle, _bundle, _timber, _basket,
            _shade, _dust, _foot, _gaiter, _sleeve, _vambrace, _pauldron, _sunHat];
    }

    private void EnsureStandards()
    {
        while (_standards.Count < _sim.State.Nations.Count)
        {
            var mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = ClothFlags.Mesh };
            _root.AddChild(new MultiMeshInstance3D { Multimesh = mesh, MaterialOverride = ClothFlags.Material(_nations.Flag(_standards.Count)),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            _standards.Add(mesh);
        }
    }

    // Hold only door positions for workers in view. Fully indoor workers no
    // longer need a rig, a selection hitbox or an entry in the motion cache.
    private Dictionary<int, Point> _inside = [], _previousInside = [];
    internal readonly Dictionary<Building, int> Occupied = [];
    public Point At(Citizen citizen) => _motion.TryGetValue(citizen.Id, out var pose) ? pose.Position : citizen.Position;
    public bool TryPosition(int id, out Point position)
    {
        if (_motion.TryGetValue(id, out var pose))
        {
            position = pose.Position;
            return true;
        }
        position = default;
        return false;
    }

    internal Vector3? BladeTip(int id) => _motion.TryGetValue(id, out var motion) ? motion.BladeTip : null;

    internal void Flinch(int id)
    {
        if (_motion.TryGetValue(id,out var defender) && defender.HitAge>=.23f)defender.HitAge=0;
    }

    public void Strike(CombatStrike strike, float contact, bool source, bool destination)
    {
        if (source && _motion.TryGetValue(strike.Attacker, out var attacker))
        {
            attacker.StrikeAge = 0;
            attacker.RangedStrike = strike.Ranged;
            attacker.Backhand = !attacker.Backhand;
            attacker.Ready = 1;
            float radius = _sim.Rules.Units[UnitKind.FlagBearer].StandardRadius;
            foreach (var flag in _nearbyFlags.Around(strike.From, radius))
                if (flag.Nation == strike.Nation && flag.Position.DistanceTo(strike.From) <= radius &&
                    _motion.TryGetValue(flag.Id, out var pole) && pole.RallyAge > 1.4f)
                    pole.RallyAge = 0;
        }
        // Several attacks can land on the same soldier. Preserve the earliest contact
        // and let the flinch play out before starting another one.
        if (destination && _motion.TryGetValue(strike.Defender, out var defender) &&
            (defender.HitAge >= .23f || defender.HitAge < -contact)) defender.HitAge = -contact;
    }

    public void Render(float dt, int speed, StrategyCamera camera, int detail, bool profile, bool reducedEffects,
        int animationRange = 100, bool dynamicLod = true, int inspected=0, HashSet<int>? selection=null,
        Vector3? openingSample = null)
    {
        long start = profile ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        EnsureStandards();
        UpdateLiveries();
        var viewport = camera.GetViewport().GetVisibleRect().Size;
        float reach = camera.Size * Math.Max(1.4f, viewport.X / Math.Max(1, viewport.Y)) + 16;
        float reachSquared = reach * reach;
        var cameraFrame = camera.GlobalTransform;
        float halfHeight = camera.Size * .5f + 7;
        float halfWidth = camera.Size * .5f * viewport.X / Math.Max(1, viewport.Y) + 7;
        float pixels = viewport.Y * 1.85f / camera.Size;
        float threshold = detail switch { 0 => 28, 1 => 19, 2 => 13, _ => 9 };
        _simplified = dynamicLod ? pixels * animationRange / 100f < threshold * (_simplified ? 1.06f : .94f) : detail < 2;
        _distant = dynamicLod ? pixels < (detail == 3 ? 5 : 7) * (_distant ? 1.06f : .94f) : detail == 0;
        _effects = !reducedEffects && !ClothFlags.ReducedMotion && camera.Size <= 64;
        _fine = detail >= 2 && pixels * animationRange / 100 > (_fine ? 27 : 31);
        FieldPoses=OfficerPoses=AimingPoses=DeployedGuns=CrewAtWork=OtherWeapons=0;
        // Adjacent draws usually visit the same ranks in the same order.
        // Keep the existing references in place until that order changes.
        int retained = _drawnCitizens.Count, accepted = 0;
        (_inside, _previousInside) = (_previousInside, _inside);
        _inside.Clear();
        Occupied.Clear();
        _toolPositions.Clear();
        _frame++;
        _nearbyFlags.Clear();
        Span<int> standards = stackalloc int[_standards.Count];
        standards.Clear();
        int bearers = 0, civilians = 0;
        var population = _sim.State.Citizens.Values;
        bool indexed = population.Count > 512 && reach < _sim.Terrain.Half;
        if (indexed && (_indexedTick != _sim.Tick || _indexedCount != population.Count))
        {
            _neighbourhoods.Clear();
            for (int i = 0; i < population.Count; i++)
            {
                var person = population[i];
                _neighbourhoods.Add(person.Position, person);
            }
            _indexedTick = _sim.Tick;
            _indexedCount = population.Count;
        }
        var centre = camera.FocusPoint;
        var right = cameraFrame.Basis.X;
        var up = cameraFrame.Basis.Y;
        int observer = _sim.ObservationNation;
        // Match Around's cell order without allocating an iterator or yielding
        // through an interface for each soldier. The index is stable until the next tick.
        if (indexed)
        {
            foreach (var cell in _neighbourhoods.NearbyCells(centre, reach))
                foreach (var citizen in cell) Consider(citizen, standards);
        }
        else
        {
            for (int i = 0; i < population.Count; i++) Consider(population[i], standards);
        }
        if (accepted < retained)
        {
            _drawnCitizens.RemoveRange(accepted, retained - accepted);
            _drawnMotion.RemoveRange(accepted, retained - accepted);
        }

        void Consider(Citizen citizen, Span<int> counts)
        {
            if (citizen.Embarked != 0 || citizen.Wild?.Boat != null || (citizen.Position - centre).LengthSquared > reachSquared ||
                !_sim.CanSeeCitizen(observer, citizen)) return;
            // Only a matching object in the same unconsumed slot bypasses
            // the ID lookup. Recheck visibility even on a match, since the
            // camera and the interpolated feet can move between ticks.
            bool same = accepted < retained && ReferenceEquals(_drawnCitizens[accepted], citizen);
            Motion? pose;
            if (same) pose = _drawnMotion[accepted];
            else _motion.TryGetValue(citizen.Id, out pose);
            if (!InView(citizen.Position, pose, true) && (pose is null ||
                pose.Position == citizen.Position || !InView(pose.Position, pose, false))) return;
            if (citizen.Unit == null)
            {
                if (_sim.IndoorWorkplace(citizen) is { } job)
                {
                    if (!_sim.CanSeeBuilding(observer, job)) return;
                    Occupied[job] = Occupied.GetValueOrDefault(job) + 1;
                    var threshold = job.Position + new Point(0, _sim.Rules.Buildings[job.Kind].FootprintDepth * .5f - .6f);
                    _inside[citizen.Id] = threshold;
                    if (pose == null || ClothFlags.ReducedMotion || (pose.Position - threshold).LengthSquared < .01f)
                        return;
                    pose.Entering = threshold;
                    pose.Leaving = false;
                }
                else if (speed > 0 && _previousInside.TryGetValue(citizen.Id, out var door) &&
                         !ClothFlags.ReducedMotion && (citizen.Position - door).LengthSquared < 36)
                {
                    if (pose == null)
                    {
                        pose = CreateMotion(citizen);
                        pose.Position = pose.Last = pose.Next = door;
                    }
                    pose.Entering = null;
                    pose.Leaving = true;
                }
                else if (pose != null) pose.Entering = null;
                civilians++;
            }
            else if (pose is { Entering: not null } or { Leaving: true })
            {
                // An enlistment can replace a civilian job between two draws.
                pose.Entering = null;
                pose.Leaving = false;
            }
            if (accepted >= retained)
            {
                _drawnCitizens.Add(citizen);
                _drawnMotion.Add(pose);
            }
            else if (!same)
            {
                _drawnCitizens[accepted] = citizen;
                _drawnMotion[accepted] = pose;
            }
            accepted++;
            if (citizen.Unit == UnitKind.FlagBearer)
            {
                counts[citizen.Nation]++;
                bearers++;
            }
        }
        // At army scale retain the focal ranks, selected squads, standards
        // and commanders in full. Everyone else still has an individual
        // animated pose and equipment. Hysteresis keeps the boundary stable.
        _crowd=dynamicLod && !_distant && pixels<(_crowd?42:38) &&
            _drawnCitizens.Count>(_crowd?760:950);
        bool portraits = detail >= 2 && !_crowd && !_distant &&
            pixels >= (detail == 3 ? 27 : 36) * (_closeModels ? .89f : 1);
        if (_closeModels != portraits)
        {
            _closeModels = portraits;
            foreach (var part in _portraitModels) part.Layer.UseModel(portraits ? part.Close.Value : part.Normal);
        }
        // Reuse the populated formation slots. Clearing thousands of
        // references only to overwrite each slot twice wastes a full pass.
        System.Runtime.InteropServices.CollectionsMarshal.SetCount(_rigs, _crowd ? _drawnCitizens.Count : 0);
        _presentedRanks.Clear();
        _rankElapsed = 0;
        _rankRate = Math.Max(0,speed) * _sim.Rules.TickRate;
        Span<int> ordinary=stackalloc int[(int)Rig.Articulated];
        ordinary.Clear();
        int packed=0,closeCount=0;
        if(_crowd)
        {
            var focus=centre;
            // An open battlefield can contain hundreds of soldiers at the
            // centre alone. Shrink the focal radius only at army scale.
            float radius=detail==3?16:detail==2?11:8;
            float density=Mathf.SmoothStep(1200,3600,_drawnCitizens.Count)*(1-Mathf.SmoothStep(22,32,pixels));
            radius*=1-.63f*density;
            // Neighbours often belong to the same wing. Resolve each run once
            // and reuse that exact result for the pose pass in this frame.
            int previousWing=0, rigIndex=0;
            Wing? wing=null;
            foreach(var c in _drawnCitizens)
            {
                int wingId=c.Field?.Wing??0;
                if(wingId!=previousWing)
                {
                    wing=_sim.InWing(c);
                    previousWing=wingId;
                }
                bool close=c.Unit==UnitKind.FlagBearer || c.Id==inspected || selection is {Count:<=64} && selection.Contains(c.Id)
                    || (c.Position-focus).LengthSquared<=radius*radius || wing?.Officer==c.Id;
                var rig=close?Rig.Articulated:RankRig(c,wing);
                if(close)closeCount++;
                if(rig!=Rig.Articulated)
                {
                    ordinary[(int)rig]++;
                    packed++;
                }
                _rigs[rigIndex++]=(rig,wing,!close);
            }
        }
        for(int i=0;i<ordinary.Length;i++)_rankBodies[i].Begin(ordinary[i]);
        int full = _crowd?closeCount:_simplified ? bearers : _drawnCitizens.Count;
        int medium = _distant ? 0 : _drawnCitizens.Count - full;
        int far = _drawnCitizens.Count - full - medium;
        (FullDetailCount, SimplifiedCount, DistantCount) = (full, medium, far);
        // The civilian tunic no longer includes any soldiers. Reserving it
        // for an army would repeatedly grow, upload and shrink empty slots.
        foreach (var batch in _single)
            batch.Begin(batch == _head ? full + medium - packed : batch == _body && !_distant ? civilians : 0);
        _limb.Begin(full * (_fine ? 4 : 8) + (medium-packed) * 2);
        _hand.Begin(full * 2);
        _boot.Begin((Math.Min(far,civilians) + (_fine ? 0 : full)) * 2);
        for (int i = 0; i < _standards.Count; i++)
        {
            if (standards[i] != 0 && _standards[i].InstanceCount < standards[i])
                _standards[i].InstanceCount = Math.Max(12, standards[i] * 2);
            standards[i] = 0;
        }
        if (speed > 0) _time += dt * (1 + (speed - 1) * 0.35f);
        if (speed > 0 || ClothFlags.ReducedMotion)
            _mantle.SetShaderParameter("seconds", ClothFlags.ReducedMotion ? 0f : _time);
        float elapsed = speed == 0 ? 0 : dt;
        var blend = new FrameBlend(elapsed, speed, _sim.Rules.TickRate);
        for (int index = 0; index < _drawnCitizens.Count; index++)
        {
            var citizen = _drawnCitizens[index];
            var (rig,wing,simplified)=_crowd ? _rigs[index] :
                (Rig.Articulated,_sim.InWing(citizen),_simplified && citizen.Unit!=UnitKind.FlagBearer);
            var pose = _drawnMotion[index] ??= CreateMotion(citizen);
            Figure(citizen,pose,elapsed,simplified,in blend,rig,wing);
            if (citizen.Unit == UnitKind.FlagBearer && citizen.Field is not {Captor:>=0})
            {
                _nearbyFlags.Add(citizen.Position, citizen);
                DrawStandard(citizen, pose, wing, standards[citizen.Nation]++);
            }
        }
        // Each visible citizen has just stamped one motion. This removes
        // casualties as well as off-screen poses without a separate census.
        if (_motion.Count > _drawnCitizens.Count)
        {
            _expired.Clear();
            foreach (var (id, pose) in _motion)
                if (pose.Frame != _frame) _expired.Add(id);
            foreach (int id in _expired) _motion.Remove(id);
        }
        for (int i = 0; i < _standards.Count; i++)
            _standards[i].VisibleInstanceCount = standards[i];
        if (profile)
        {
            PoseMilliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            start = System.Diagnostics.Stopwatch.GetTimestamp();
        }
        if (openingSample != null || (_frame == 1 && detail >= 2 && DisplayServer.GetName() != "headless"))
        {
            // The opening camera usually shows ranks. Prepare the shared close
            // shapes and submit missing material variants before the first zoom.
            // Begin clears these stand-ins on the following draw.
            if (_frame == 1 && detail >= 2)
                foreach (var part in _portraitModels) _ = part.Close.Value;
            var below = openingSample ?? _land.Ground(camera.FocusPoint, -4);
            _rankBodies[0].PrepareMaterial(below);
            _body.PrepareMaterial(below);
            _coats[0].PrepareMaterial(below);
            _mapTroops[0].PrepareMaterial(below);
            _shade.PrepareMaterial(below);
            _cloak.PrepareMaterial(below);
            if (!reducedEffects && !ClothFlags.ReducedMotion) _dust.PrepareMaterial(below);
        }
        foreach (var batch in _rankBodies) batch.End();
        foreach (var batch in _single) batch.End();
        _limb.End();
        _hand.End();
        _boot.End();
        if (profile) UploadMilliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        bool InView(Point point, Motion? pose, bool committed)
        {
            var offset = new Vector3(point.X - cameraFrame.Origin.X, 0, point.Y - cameraFrame.Origin.Z);
            if (MathF.Abs(right.Dot(offset)) > halfWidth) return false;
            offset.Y = (pose?.SampleTerrain(_land, point, committed) ?? _land.GroundHeight(point)) - cameraFrame.Origin.Y;
            return MathF.Abs(up.Dot(offset)) <= halfHeight;
        }
    }

    private static float RaiseStandard(Motion pose) => ClothFlags.ReducedMotion ? 0 :
        Mathf.SmoothStep(0, .24f, pose.RallyAge) * (1 - Mathf.SmoothStep(.42f, 1.02f, pose.RallyAge));

    private void DrawStandard(Citizen c, Motion motion, Wing? formation, int index)
    {
        var instance = _standards[c.Nation];
        // Both hands and the standard use the same pole transform.
        var pole = motion.Pole;
        Segment(pole, new(0,-.77f,0), new(0,2.15f,0), .081f, new Color("#a98455"));
        if (_fine)
        {
            Segment(pole, new(0,2.09f,0), new(0,2.24f,0), .119f, new Color("#e3bf73"));
            Segment(pole, new(0,2.24f,0), new(0,2.36f,0), .065f, String);
        }
        if(_fine && formation is not null)
        {
            // Squadron streamers hang directly below the national colours.
            float breeze=ClothFlags.ReducedMotion?0:.05f*MathF.Sin(_time*4+c.Id);
            for(int i=0;i<4;i++)
            {
                var at=new Vector3(.03f,1.11f-i*.11f,0);
                int digit=(formation.Number>>(3-i))&1;
                Segment(pole,at,at+new Vector3(.34f+.22f*digit,-.09f,breeze),.089f,
                    digit==1?CapTrim:_nations.Color(c.Nation));
            }
        }
        var cloth = new Basis(Vector3.Up, .15f).Scaled(new Vector3(1.58f, .86f, 1));
        cloth.Y = pole.Basis.Y * .86f;
        instance.SetInstanceTransform(index, new Transform3D(cloth, pole * new Vector3(0, 1.68f, 0)));
    }

    // Every visible citizen advances by the same render interval.
    private readonly struct FrameBlend(float dt, int speed, int tickRate)
    {
        public readonly float Interpolation = dt * speed * tickRate;
        public readonly float CycleRate = Math.Min(2, 1 + (speed - 1) * .3f);
        public readonly float Turn = Ease(dt, 13);
        public readonly float Bank = Ease(dt, 8);
        public readonly float BrakeAndWork = Ease(dt, 10);
        public readonly float Speed = Ease(dt, 9);
        public readonly float Pace = Ease(dt, 16);
        public readonly float ReadyAndCarry = Ease(dt, 12);
    }

    private Motion CreateMotion(Citizen citizen)
    {
        float facing = citizen.Activity == Activity.Fighting && citizen.CombatAim is Point initialAim
            ? MathF.Atan2(initialAim.X - citizen.Position.X, initialAim.Y - citizen.Position.Y)
            : citizen.Id * 2.399963f;
        var state = new Motion(citizen.Position, facing)
        {
            Cycle = WorkStart(citizen.Id),
            Carry = citizen.Cargo > 0 && !citizen.CartInUse ? 1 : 0,
            Ready = citizen.Activity == Activity.Fighting ? 1 : 0,
            Work = citizen.Activity is Activity.Gathering or Activity.Building ? 1 : 0
        };
        _motion.Add(citizen.Id, state);
        return state;
    }

    private void Figure(Citizen citizen, Motion state, float dt, bool simplified, in FrameBlend blend,Rig rig,Wing? wing)
    {
        state.Frame = _frame;
        state.BladeTip = null;
        state.Muzzle = null;
        bool building = citizen.Activity == Activity.Building;
        bool fight = citizen.Activity == Activity.Fighting;
        Resource? product = citizen.Activity == Activity.Gathering ? citizen.GatherTarget?.Resource :
            citizen.Activity == Activity.Working ? ProductAt(citizen.Workplace) : null;
        bool labor = building || product is Resource.Food or Resource.Wood or Resource.Stone or Resource.Iron;
        bool carrying = !citizen.CartInUse && citizen.Cargo > 0 && citizen.Unit is null && !labor;
        bool scout = citizen.Unit == UnitKind.Scout;
        bool bow = rig==Rig.Articulated && UsingBow(citizen, state, wing);
        float stature = (citizen.Adult ? 1 : .72f) * (1 + citizen.Id % 9 * .013f);
        Point from = state.Position;
        if (state.Entering != null || state.Leaving)
        {
            var target = state.Entering ?? citizen.Position;
            float distance = from.DistanceTo(target);
            float step = 5.4f * blend.Interpolation / _sim.Rules.TickRate;
            bool reached = distance <= step || distance > 6 || ClothFlags.ReducedMotion;
            state.Position = state.Last = state.Next = reached ? target : Point.Lerp(from, target, step / distance);
            state.Blend = 1;
            if (reached) state.Leaving = false;
        }
        else if (dt > 0)
        {
            // Interpolate across the next simulation interval. Exponential
            // pursuit made the body brake and accelerate on every tick.
            bool changed = state.Next != citizen.Position;
            if (changed)
            {
                state.Next = citizen.Position;
                state.Last = from;
                state.Blend = (state.Next - from).LengthSquared > 36 ? 1 : 0;
            }
            if (changed || state.Blend != 1 || blend.Interpolation < 0)
            {
                state.Blend = Math.Min(1, state.Blend + blend.Interpolation);
                state.Position = Point.Lerp(state.Last, state.Next, state.Blend);
            }
        }
        Point traveled = state.Position - from;
        Point heading;
        if(citizen.Field is {UnderOrders:true} formation)
            heading=formation.GunCrew>0 && formation.LoaderUntil>_sim.Tick && citizen.CombatAim is Point gun
                ? gun-state.Position : formation.Facing;
        else if (!fight && !citizen.Moving && citizen.Tactics is { } order)
            heading = order.Plan.Facing;
        else
            heading = fight && citizen.CombatAim is Point aim ? aim - state.Position : traveled;
        if (labor)
        {
            if (citizen.GatherTarget is { } target) heading = target.Position - state.Position;
            else if (_sim.State.Buildings.TryGetValue(citizen.Workplace, out var site)) heading = site.Position - state.Position;
        }
        float turnError = state.TurnError(heading);
        state.Heading += turnError * blend.Turn;

        var service=citizen.Field;
        float ease=ClothFlags.ReducedMotion || !state.Initialised ? 1 : blend.ReadyAndCarry;
        if (service!=null && citizen.Unit!=null) PrepareFieldPose(citizen,state,service,wing,dt,ease);
        else if(state.Initialised)
        {
            state.Initialised=state.Officer=state.Secondary=false;
            state.Press=state.Reverse=state.Overhead=state.Shield=state.Stumble=state.Cheer=state.Aim=state.CueStrength=state.Drill=state.Loader=state.Handoff=0;
            state.Weapon=FieldWeapon.Standard;
        }
        state.Brace=Mathf.Lerp(state.Brace,service?.Braced==true?1:0,ease);
        state.Panic=Mathf.Lerp(state.Panic,service?.Routed==true?1:0,ease);
        state.Surrender=Mathf.Lerp(state.Surrender,service is {Captor:>=0}?1:0,ease);
        state.Charge=Mathf.Lerp(state.Charge,Simulation.Rider(citizen)?service!.Momentum:0,ease);
        float previousStride = state.Stride;
        float previousCycle = state.Cycle;
        if (dt > 0)
        {
            // Smooth the simulation's discrete steps while keeping foot phase tied to distance.
            float distance = traveled.Length;
            float speedNow = Math.Min(12, distance / dt);
            state.Bank = Mathf.Lerp(state.Bank, Math.Clamp(turnError, -1, 1) * state.Pace, blend.Bank);
            state.Brake = Mathf.Lerp(state.Brake, Math.Clamp((state.Speed - speedNow) / 5, 0, 1), blend.BrakeAndWork);
            state.Speed = Mathf.Lerp(state.Speed, speedNow, blend.Speed);
            state.Pace = Mathf.Lerp(state.Pace, Mathf.Clamp(state.Speed / 2.8f, 0, 1), blend.Pace);
            state.Work = Mathf.Lerp(state.Work, labor ? 1 : 0, blend.BrakeAndWork);
            state.Ready = Mathf.Lerp(state.Ready, fight || citizen.Field is {Braced:true} or {ShieldUp:true} ? 1 : Math.Max(state.Aim,Math.Max(state.Press,state.Drill)), blend.ReadyAndCarry);
            state.Carry = Mathf.Lerp(state.Carry, carrying ? 1 : 0, blend.ReadyAndCarry);
            state.Run = Mathf.SmoothStep(2.4f, 5.4f, state.Speed);
            float advance = distance == 0 ? 0 :
                Math.Min(distance / (stature * StrideLength(state, scout)), dt * (scout ? 3.4f : 2.96f));
            state.Stride = WrapTurn(state.Stride + advance * Mathf.Tau * (state.Reverse>.5f ? -1 : 1) + Mathf.Tau);
            float cadence = building ? 1.16f : product == Resource.Food ? .86f : .76f;
            state.Cycle = labor ? (state.Cycle + dt * cadence * (1 + citizen.Id % 7 * .015f) *
                blend.CycleRate) % 1 : WorkStart(citizen.Id);
            state.StepAge += dt;
            state.StrikeAge += dt;
            state.HitAge += dt;
            if (state.RallyAge < .18f && state.RallyAge + dt >= .18f && citizen.Unit==UnitKind.FlagBearer)
                StandardRaised?.Invoke(_land.Ground(state.Position,2.3f),citizen.Nation);
            state.RallyAge += dt;
            state.AlertAge += dt;
            if (distance != 0) state.Axle = WrapTurn(state.Axle + distance/.355f);
            state.ChipAge += dt;
        }
        if(rig!=Rig.Articulated)
        {
            DrawRanker(citizen,state,rig,stature);
            return;
        }
        if (citizen.CartInUse && citizen.Cargo > 0)
        {
            if (dt > 0) state.Wheel = (state.Wheel + traveled.Length / .50f) % Mathf.Tau;
            DrawCart(citizen, state, simplified);
        }
        DrawArticulated(citizen, state, wing, simplified, stature, bow, product, labor, carrying, previousStride, previousCycle);
    }

    // A phase usually advances by less than one revolution. Subtracting
    // one period in [tau, 2*tau) is exact. Preserve remainder for long jumps.
    private static float WrapTurn(float angle)
    {
        if (angle >= 0 && angle < 2 * Mathf.Tau)
            return angle >= Mathf.Tau ? angle - Mathf.Tau : angle;
        return angle % Mathf.Tau;
    }

    // The articulated rig has many transform locals. Keep its stack frame
    // out of the much more frequent packed ranker update.
    private void DrawArticulated(Citizen citizen, Motion state, Wing? wing, bool simplified, float stature, bool bow,
        Resource? product, bool labor, bool carrying, float previousStride, float previousCycle)
    {
        bool scout = citizen.Unit == UnitKind.Scout;
        bool fight = citizen.Activity == Activity.Fighting;
        var service = citizen.Field;
        if (simplified && _distant)
        {
            // Compact silhouettes below seven pixels. Keep the actual position, facing,
            // walking cadence and allegiance of each person, even at map scale.
            var basePose = new Transform3D(new Basis(Vector3.Up, state.Heading).Scaled(Vector3.One * stature),
                state.Ground(_land, .03f + MathF.Sin(state.Stride) * state.Pace * .05f));
            if(Simulation.Rider(citizen))
            {
                _boot.Put(basePose*new Transform3D(Basis.Identity.Scaled(new(.79f,1.2f,1.56f)),new(0,.75f,0)),Hide);
                basePose=basePose*Offset(0,.59f,0);
            }
            else if(FieldGun(citizen))
                _boot.Put(basePose*new Transform3D(Basis.Identity.Scaled(new(.94f,.67f,1.64f)),new(0,.44f,1)),Flint);
            if (citizen.Unit is { } branch)
            {
                var livery = _liveries[citizen.Nation];
                _mapTroops[(int)branch].Put(basePose, new Color(livery.Coats[citizen.Id % 5],1f), linear:true);
            }
            else
            {
                _boot.Put(basePose * new Transform3D(Basis.Identity.Scaled(new Vector3(.65f, 1.24f, .53f)),
                    new Vector3(0, .74f, 0)), _nations.Color(citizen.Nation));
                _boot.Put(basePose * new Transform3D(Basis.Identity.Scaled(new Vector3(.46f, .44f, .46f)),
                    new Vector3(0, 1.54f, .06f)), String);
            }
            return;
        }
        // A slow wind-up, fast downstroke, brief contact and a softer recovery.
        float phase = state.Cycle;
        float raise = Mathf.SmoothStep(.01f, .40f, phase);
        float drop = Mathf.SmoothStep(.42f, .60f, phase);
        float bounce = product == Resource.Food ? 0 : Mathf.SmoothStep(.60f,.665f,phase) * (1-Mathf.SmoothStep(.665f,.78f,phase));
        float swing = (raise - drop + .083f * bounce) * state.Work;
        float contact = drop * (1 - Mathf.SmoothStep(.65f, .98f, phase)) * state.Work * (1 - .16f * bounce);
        float cut = product == Resource.Food ? state.Work : 0;
        float recoil = bow ? 0 : Attack(state.StrikeAge, scout);
        float windup = bow ? 0 : Windup(state.StrikeAge, scout);
        if (citizen.Unit == UnitKind.Slinger)
        {
            windup = Mathf.SmoothStep(0, .14f, state.StrikeAge) * (1 - Mathf.SmoothStep(.14f, CombatView.SlingRelease, state.StrikeAge));
            recoil = Mathf.SmoothStep(.15f, CombatView.SlingRelease, state.StrikeAge) * (1 - Mathf.SmoothStep(.31f, .57f, state.StrikeAge));
        }
        float hit = state.HitAge is >= 0 and < .32f ? Mathf.Sin(state.HitAge / .32f * Mathf.Pi) : 0;
        float idle = ClothFlags.ReducedMotion ? 0 : (1 - state.Pace) * (1 - state.Work) * (1 - state.Ready);
        float attention=ClothFlags.ReducedMotion?0:Mathf.SmoothStep(0,.17f,state.AlertAge)*(1-Mathf.SmoothStep(.32f,.74f,state.AlertAge));
        float check = idle * Mathf.SmoothStep(.87f,.99f,Mathf.Sin(_time*.59f+citizen.Id*2.39f));
        float breath = attention*.035f + .016f * Mathf.Sin(_time * 2.15f + citizen.Id * .67f) * idle;
        float sway = Mathf.Sin(state.Stride) * state.Pace;
        float twist = Mathf.Cos(state.Stride) * state.Pace;
        float bob = breath - Mathf.Cos(state.Stride * 2) * .041f * state.Pace
            + state.Run * (.025f - .043f * Mathf.Cos(state.Stride * 2 - .54f)) - .087f * state.Brake
            - contact * .13f - .15f * cut - state.Ready * .075f - .045f * state.Carry
            - .06f * windup - (scout ? .12f : .04f) * recoil - .065f * hit;
        float shift = -.055f * sway + .046f * idle * Mathf.Sin(_time * 1.6f + citizen.Id)
            + .064f * state.Bank + .042f * swing - .049f * contact;
        var yaw = new Basis(Vector3.Up, state.Heading);
        Vector3 ground = state.Ground(_land, .025f);
        float pavement = simplified ? 0 : _land.RoadLift(state.Position);
        ground.Y += pavement;
        var root = new Transform3D(yaw.Scaled(Vector3.One * stature), ground);
        if (_fine) _shade.Put(root * Offset(0,.025f,0), Colors.White);
        bool riding=Simulation.Rider(citizen);
        if(riding)
        {
            WarHorse(root,state,citizen.Id,banner:_nations.Color(citizen.Nation),plate:citizen.Kit?.Equipped=="plated-armour",simple:simplified);
            root=root*Offset(0,.68f+.045f*twist,-.06f);
            bob*=.35f;shift*=.35f;
        }
        bob-=.12f*state.Stumble+.12f*state.Panic+.13f*state.Brace+.16f*state.Surrender;
        if(citizen.Field is {UnderOrders:true} && !riding)bob-=Math.Max(0,citizen.Fatigue-65)*.002f;
        float lean = -attention*.085f + (scout?.19f:.035f)*check + state.Pace * (.105f + state.Run * .145f) - .13f * state.Brake + .14f * state.Work + .40f * contact
            + .28f * cut - .19f * swing - hit * .23f + recoil * .16f - .09f * state.Carry;
        float hand = state.Backhand && citizen.Unit == UnitKind.Infantry && citizen.RamBlows == 0 ? -.45f : 1;
        float turn = .22f*check + (product==Resource.Wood?.26f:0)*(swing-contact) - .19f * twist * (1 - state.Carry) + .36f * swing - .23f * contact +
            .26f * state.Ready + hand * (.39f * windup - (scout ? .47f : .76f) * recoil);
        if (Simulation.Pole(citizen))
        {
            // Keep the long shaft lined up with the target through the lunge.
            turn *= 1 - .83f * state.Ready;
            lean *= 1 - .73f * state.Ready;
        }
        if(service!=null)
        {
            float crouch=state.Loader*(1-state.Handoff);
            lean+=.48f*crouch+.14f*state.Loader;
            bob-=.19f*crouch;
            lean+=.16f*state.Press-.22f*state.Reverse-.31f*state.Stumble+.18f*Math.Max(0,citizen.Fatigue-70)/30;
            if(state.Drill>.1f && !fight && !ClothFlags.ReducedMotion)
                recoil=Mathf.SmoothStep(.45f,1,Mathf.Sin(_time*3.1f))*state.Drill;
            if(state.Officer && idle>0 && !ClothFlags.ReducedMotion)
                turn+=.24f*idle*MathF.Sin(_time*1.7f);
        }
        lean+=.16f*state.Panic+.12f*state.Brace+.26f*state.Charge+.10f*state.Surrender;
        if (!ClothFlags.ReducedMotion) turn+=.18f*state.Panic*twist;
        float lunge = (scout ? .37f : .21f) * recoil - .11f * windup - .15f * hit;
        var chest = root * new Transform3D(Basis.FromEuler(new Vector3(lean, turn, .059f * sway + hit * .18f - .19f * state.Bank + .082f * swing)),
            new Vector3(shift, 1.03f + bob, .075f * contact - .08f * cut + lunge));

        Color banner = _nations.Color(citizen.Nation);
        var dress = _liveries[citizen.Nation];
        int pattern = citizen.Id % 5;
        Color cloth = citizen.Unit is null ? banner.Lerp(WorkerCloth[citizen.Id % WorkerCloth.Length], .54f + citizen.Id % 3 * .12f)
            : dress.Cloth[pattern];
        Color skin = Skin[citizen.Id % Skin.Length];
        Color equipment = citizen.Kit?.Equipped == "plated-armour" ? dress.Reinforced : dress.Plate;
        if (citizen.Unit is { } role)
            _coats[(int)role].Put(chest, dress.Coats[pattern], equipment, linear:true);
        else _body.Put(chest, cloth);
        if(citizen.Unit!=null && service!=null)Insignia(citizen,state,chest,banner);
        if (simplified)
        {
            var headPose = chest * Offset(0, .59f, .015f);
            _head.Put(headPose, skin);
            if (citizen.Unit is { } basic)
                _caps[(int)basic].Put(headPose, dress.Coats[pattern], equipment, linear:true);
            var strideOffset = twist * .24f;
            _limb.Put(root * new Transform3D(Basis.Identity.Scaled(new Vector3(.183f, .88f, .185f)),
                new Vector3(-.14f, .47f, strideOffset)), Trouser);
            _limb.Put(root * new Transform3D(Basis.Identity.Scaled(new Vector3(.183f, .88f, .185f)),
                new Vector3(.14f, .47f, -strideOffset)), Trouser);
            if (citizen.Field is {Captor:>=0} || state.Loader>.08f) return;
            if(FieldGun(citizen))
            {
                Segment(root,new(0,.53f,.51f),new(0,.84f,2.25f),.34f,Flint);
                Segment(root,new(-.42f,.45f,.84f),new(.42f,.45f,.84f),.70f,Hide);
            }
            else if (citizen.RamBlows > 0) DrawRam(chest, 0, banner, true);
            else if (!state.Secondary && Simulation.Pole(citizen))
            {
                DrawSpear(chest,state,recoil,banner,out _,out _,citizen.Field?.Braced==true);
                if(Simulation.Shield(citizen))_shield.Put(chest*Offset(-.29f,.06f,.39f),banner);
            }
            else if (citizen.Unit == UnitKind.Infantry)
            {
                if(Simulation.Shield(citizen))
                    _shield.Put(chest * (citizen.Field?.ShieldUp==true?Offset(-.22f,.06f,.39f):Offset(-.37f,-.28f,.1f)),banner);
                if(state.Weapon==FieldWeapon.Axe)_axe.Put(chest*Offset(.32f,-.09f,.24f),Colors.White);
                if(state.Weapon==FieldWeapon.Longsword)_sword.Put((chest*Offset(.23f,.04f,.33f)).ScaledLocal(new(1.2f,1.55f,1)),Colors.White);
            }
            else if(citizen.Unit==UnitKind.Archer&&!state.Secondary)
            {
                if(Simulation.Firearm(citizen)||state.Weapon==FieldWeapon.Crossbow)
                    Segment(chest,new(.18f,.11f,-.16f),new(-.12f,.13f,.94f),.12f,Flint);
                else if(state.Weapon==FieldWeapon.Javelin)
                    Segment(chest,new(.36f,-.54f,.12f),new(.36f,1.09f,.38f),.09f,AshWood);
                else if(state.Weapon==FieldWeapon.Longbow)
                    _bow.Put((chest*Offset(-.33f,.06f,.34f)).ScaledLocal(new(1,1.37f,1)),Colors.White);
                else _quiver.Put(chest * Offset(.18f, -.035f, -.26f), Colors.White);
            }
            else if (citizen.Unit == UnitKind.Militia) MilitiaShield(chest, new(-.35f, -.16f, .18f), banner, 0);
            else if (citizen.Unit == UnitKind.Clubman) DrawClub(chest, state, recoil, banner, out _, out _);
            else if (citizen.Unit == UnitKind.Slinger) DrawSling(chest, state, recoil, out _, out _);
            return;
        }
        if (citizen.Unit == null) _belt.Put(chest * Offset(0, -.25f, 0), Colors.White);
        float glance = idle * .54f * Mathf.Sin(_time * .91f + citizen.Id) *
            Mathf.SmoothStep(.16f, .78f, Mathf.Sin(_time * 1.31f + citizen.Id * 3));
        var head = chest * new Transform3D(Basis.FromEuler(new Vector3(-lean * .55f + contact * .2f + breath * 3,
            glance - turn * .73f + check*.39f, -.05f * sway + breath * 2 - .08f*attention)),
            new Vector3(0, .59f, .015f));
        _head.Put(head, skin);
        if (_fine)
        {
            if (citizen.Unit == UnitKind.Infantry && dress.Age is >= 3 and <= 9)
            {
                float bend = ClothFlags.ReducedMotion ? 0 : .09f * Mathf.Sin(5 * _time + citizen.Id) + .14f * state.Pace;
                var crest = new Transform3D(new Basis(Vector3.Right,-bend), new(0,.125f,0));
                _plume.Put(head * crest, banner.Lightened(.19f));
            }
            else if (citizen.Unit == UnitKind.FlagBearer && !state.Officer) _sash.Put(chest, Colors.White);
            else if (scout) _bedroll.Put(chest, Colors.White);
            else if (Simulation.Firearm(citizen)) _cartridges.Put(chest, Colors.White);
            else if (citizen.Adult && citizen.Unit == null) _bag.Put(chest, Colors.White);
        }
        if (citizen.Unit is { } capRole)
            _caps[(int)capRole].Put(head, dress.Coats[pattern], equipment, linear:true);
        if (citizen.Unit == UnitKind.Spearman && !state.Officer)
            _sash.Put(chest, dress.Facing);
        if (scout || citizen.Unit is UnitKind.Archer or UnitKind.FlagBearer or UnitKind.Slinger)
        {
            float flutter = ClothFlags.ReducedMotion ? 0 : .055f * MathF.Sin(_time * 3 + citizen.Id);
            _cloak.Put(chest * new Transform3D(Basis.FromEuler(new(state.Pace * .31f + flutter, -.23f * state.Bank, .065f * sway)), new Vector3(0, .05f, -.02f)),
                scout ? dress.Mantle : cloth.Darkened(.12f));
            if (citizen.Unit == UnitKind.Archer && !Simulation.RangedKit(citizen))
                _quiver.Put(chest * new Transform3D(new Basis(Vector3.Forward, -.25f), new Vector3(.18f, -.035f, -.26f)), Colors.White);
        }
        else if (citizen.Unit == null)
        {
            _hair.Put(head, Hair[citizen.Id % Hair.Length]);
            if (citizen.Adult && (product == Resource.Food || carrying && citizen.CargoKind == Resource.Food))
                _sunHat.Put(head * Offset(0,.125f,0), Colors.White);
            else if (citizen.Adult && citizen.Id % 4 != 1)
                _cap.Put(head * Offset(0, .125f, 0), cloth.Lerp(CapTrim, .57f));
            if (labor || citizen.Cargo > 0)
                _apron.Put(chest, Colors.White);
        }

        for (int side = -1; side <= 1; side += 2)
            if(!riding)Leg(root, yaw, ground - Vector3.Up * pavement, stature, side, state, bob, shift, scout, lunge);
            else
            {
                var knee=new Vector3(side*.39f,.65f,.27f);
                var boot=new Vector3(side*.42f,.24f,.08f);
                Segment(root,new(side*.11f,.85f,0),knee,.19f,Trouser);
                Segment(root,knee,boot,.16f,Hide);
                var shoe=boot+new Vector3(0,-.02f,.083f);
                _boot.Put(root*new Transform3D(Basis.Identity.Scaled(new Vector3(.16f,.13f,.31f)),shoe),Boot);
                if(_fine)
                {
                    Segment(root,new(side*.36f,.81f,.08f),boot+new Vector3(side*.09f,-.08f,0),.043f,Hide);
                    Segment(root,boot+new Vector3(side*.09f,-.081f,0),boot+new Vector3(-side*.09f,-.081f,0),.045f,CapTrim);
                }
            }
        if (state.Pace > .32f && (previousStride < Mathf.Pi) != (state.Stride < Mathf.Pi))
            if(riding)Hoofbeat?.Invoke(ground,citizen.Nation);
            else Footfall?.Invoke(ground);
        bool impact = labor && previousCycle < .58f && phase >= .58f;
        Arms(citizen, chest, state, wing, swing, contact, recoil, cloth, skin, banner, labor, product, impact);
        if (_effects && state.ChipAge < .36f) Chips(state);
        if (_effects && _fine && state.StepAge < .28f)
            Puff(state.StepPoint, state.StepAge / .28f, .47f, new("#c6af87"));
    }

    private static float WorkStart(int id) => .067f * (id * 5 % 7);

    private static float StrideLength(Motion pose, bool scout) =>
        Mathf.Lerp(1.32f, scout ? 3.24f : 2.49f, pose.Run) - .14f * pose.Carry;

    private void Leg(Transform3D root, Basis yaw, Vector3 ground, float stature, int side, Motion pose, float bob, float shift, bool scout, float lunge)
    {
        float phase = (pose.Stride / Mathf.Tau + (side == 1 ? .5f : 0)) % 1;
        float length = StrideLength(pose, scout);
        float stance = Math.Min(.5f, (scout ? .81f : .74f) / length);
        float swing = Math.Max(0, (phase - stance) / (1 - stance));
        float lift = Mathf.Sin(swing * Mathf.Pi) * pose.Pace;
        // Move backwards at constant speed through stance, then ease forwards on the lifted foot.
        float reach = length * stance * .5f;
        float z = (phase < stance ? 1 - 2 * phase / stance : 2 * Mathf.SmoothStep(0, 1, swing) - 1) * reach * pose.Pace;
        z -= side * (.14f * pose.Work + .22f * pose.Ready);
        if (side == -1) z += Math.Max(0, lunge) * .83f;
        float x = side * (.137f + .058f * pose.Work + .045f * pose.Ready);
        Vector3 footGround = ground + yaw * new Vector3(x * stature, 0, z * stature);
        ref Vector3? plant = ref (side < 0 ? ref pose.LeftPlant : ref pose.RightPlant);
        if (_fine && phase < stance && pose.Pace > .35f && pose.Ready < .3f)
        {
            if (plant is null)
            {
                plant = footGround;
                if (_effects && pose.StepAge > .10f && pose.Speed > 2.35f)
                {
                    pose.StepPoint = footGround + Vector3.Up * (root.Origin.Y - ground.Y);
                    pose.StepAge = 0;
                }
            }
            // Keep the sole in world space through stance. Release a planted
            // foot early on a sharp turn or a short, interrupted step.
            var correction = (plant.Value - footGround) / stature;
            correction.Y = 0;
            if (correction.LengthSquared() < .071f)
            {
                var local = yaw.Transposed() * correction * Mathf.SmoothStep(.35f, .82f, pose.Pace);
                x += local.X;
                z += local.Z;
                footGround += yaw * local * stature;
            }
            else plant = null;
        }
        else plant = null;
        float slope = Mathf.Clamp((_land.GroundHeight(new Point(footGround.X, footGround.Z)) - ground.Y + .025f) / stature, -.15f, .15f);
        float push = Mathf.SmoothStep(stance * .70f, stance, phase) * (1 - Mathf.SmoothStep(0, .34f, swing)) * pose.Pace;
        float roll = lift * (.89f - swing * 1.35f) + .31f * push;
        float rise = lift * (.176f + .14f * pose.Run) + .068f * push;
        z -= lift * (1-swing) * pose.Run * .32f;
        var ankle = new Vector3(x, .112f + slope + rise, z);
        var hip = new Vector3(side * .113f + shift, .88f + bob, -.026f - side * .076f * Mathf.Cos(pose.Stride) * pose.Pace + lunge * .67f);
        Vector3 knee = Joint(hip, ankle, new Vector3(side * (.11f + pose.Ready * .23f), 0, 1), .42f);
        Segment(root, hip, knee, .18f, Trouser);
        if (_fine)
        {
            _gaiter.Put(root * Along(ankle, knee), Colors.White);
            _foot.Put(root * new Transform3D(Basis.FromEuler(new(roll, side * (.109f + pose.Ready * .24f), 0)), ankle), Colors.White);
        }
        else
        {
            Segment(root, knee, ankle, .146f, Boot.Lightened(.08f));
            _boot.Put(root * new Transform3D(new Basis(Vector3.Right, roll) *
                Basis.Identity.Scaled(new Vector3(.156f, .14f, .298f)), ankle + new Vector3(0, -.033f, .048f)), Boot);
        }
    }

    private bool UsingBow(Citizen citizen, Motion pose, Wing? wing) => citizen.Unit == UnitKind.Archer && wing?.Melee!=true &&
        (pose.StrikeAge < .56f ? pose.RangedStrike : !_sim.HasLocalInventories && citizen.Field==null || Simulation.Arrows(citizen) > 0);

    private void Arms(Citizen citizen, Transform3D chest, Motion pose, Wing? wing, float swing, float contact, float recoil, Color cloth,
        Color skin, Color banner, bool labor, Resource? product, bool impact)
    {
        float stride = -Mathf.Cos(pose.Stride) * pose.Pace;
        // Drop the wrist to the scabbard and draw without delaying the simulation.
        if(pose.SwapAge<.38f && !ClothFlags.ReducedMotion && pose.StrikeAge>.6f)
        {
            float draw=1-Mathf.SmoothStep(.06f,.38f,pose.SwapAge);
            chest=chest*new Transform3D(new Basis(Vector3.Right,.77f*draw),new(0,-.1f*draw,-.18f*draw));
        }
        float bend = .14f * pose.Pace + .083f * Math.Abs(stride) + .13f * pose.Run;
        float swingArm = stride * (.37f + .092f * pose.Run);
        Vector3 left = new(-.34f + .065f * stride, -.40f + bend + .093f*stride, .08f + swingArm);
        Vector3 right = new(.34f + .065f * stride, -.40f + bend - .093f*stride, .08f - swingArm);
        if (citizen.Field is {Captor:>=0})
        {
            Arm(chest,-1,left.Lerp(new(-.38f,.68f,.19f),pose.Surrender),cloth,skin,false,citizen);
            Arm(chest,1,right.Lerp(new(.38f,.68f,.19f),pose.Surrender),cloth,skin,false,citizen);
            return;
        }
        if(pose.Loader>.08f)
        {
            CarryRound(chest,pose,cloth,skin,citizen);
            return;
        }
        bool carrying = !citizen.CartInUse && citizen.Cargo > 0 && !labor && citizen.Unit is null;
        bool fight = citizen.Activity == Activity.Fighting;
        if (_fine && !ClothFlags.ReducedMotion && !labor && !carrying && !fight && !citizen.CartInUse)
        {
            float salute = Mathf.SmoothStep(0,.21f,pose.AlertAge)*(1-Mathf.SmoothStep(.35f,.72f,pose.AlertAge));
            float look = Mathf.SmoothStep(.87f,.99f,Mathf.Sin(_time*.59f+citizen.Id*2.39f))*(1-pose.Pace);
            if(citizen.Unit is null)
            {
                right = right.Lerp(new(.34f+.1f*Mathf.Sin(pose.AlertAge*19),.60f,.24f),salute);
                left = left.Lerp(new(-.25f,-.21f,.1f),look);
            }
            else if(citizen.Unit==UnitKind.Scout)
                left=left.Lerp(new(-.053f,.72f,.236f),Math.Max(salute,look));
            else if(citizen.Unit==UnitKind.Infantry)
                right=right.Lerp(new(.28f,.27f,.27f),salute);
        }
        if(citizen.Unit!=null && citizen.Unit!=UnitKind.FlagBearer && !FieldGun(citizen) && !fight && pose.StrikeAge>.6f &&
           (pose.CueStrength>.02f || pose.Cheer>.05f))
        {
            float show = Math.Max(pose.CueStrength,pose.Cheer);
            float lift = pose.Lift || pose.Cheer>.05f ? 1 : 0;
            float wave = ClothFlags.ReducedMotion?0:Mathf.Sin(_time*8+citizen.Id)*.1f;
            left=left.Lerp(new(-.37f,.05f,.29f),show);
            right=right.Lerp(new(.28f+wave,.35f+.57f*lift,.69f-.55f*lift),show);
            if(citizen.Unit is UnitKind.Infantry or UnitKind.Scout)
            {
                var blade=chest*new Transform3D(new Basis(Vector3.Right,1.45f*(1-lift)-wave),right);
                (citizen.Unit==UnitKind.Infantry?_sword:_knife).Put(blade,Colors.White);
            }
            if(Simulation.Shield(citizen))MilitiaShield(chest,left,banner,0);
        }
        else if (carrying)
        {
            float heave = -.18f - (1 - pose.Carry) * .23f + .025f * stride;
            left = left.Lerp(new(-.27f, heave, .39f), pose.Carry);
            right = right.Lerp(new(.27f, heave, .39f), pose.Carry);
            Batch load = citizen.CargoKind switch { Resource.Wood => _timber, Resource.Food => _basket, _ => _bundle };
            load.Put(chest * Offset(0, heave + .04f, .42f), Colors.White);
        }
        else if (labor && citizen.Activity != Activity.Building && citizen.Wild is { } fieldTask)
            FieldArms(citizen, fieldTask, chest, swing, contact, ref left, ref right);
        else if (labor)
        {
            _toolPositions.Add(citizen.Position);
            bool build = citizen.Activity == Activity.Building;
            bool food = product == Resource.Food;
            bool wood = product == Resource.Wood;
            Basis rotation;
            if (food)
            {
                // Gather the stems with the left hand while the sickle sweeps across them.
                left = new(-.17f - .09f * swing, -.16f + .14f * contact, .55f - .15f * contact);
                right = new(.26f + swing * .30f - contact * .36f, -.25f + swing * .11f, .39f);
                rotation = Basis.FromEuler(new Vector3(1.28f, swing * .62f - contact * .99f, 1.18f));
            }
            else
            {
                float angle = (wood ? 1.1f : 1.56f) - swing * (wood ? 1.19f : 2.09f) + contact * .12f;
                rotation = new Basis(Vector3.Back, wood ? -.53f * swing + .21f * contact : -.11f * swing)
                    * new Basis(Vector3.Right, angle) * new Basis(Vector3.Up, -Mathf.Pi / 2);
                right = new(.14f + .23f * swing - .10f * contact, -.12f + .60f * swing - .06f * contact, .43f - .24f * swing);
                left = build ? new(-.33f, -.09f + .09f * swing, .34f) : right + rotation.Y * (.13f + .08f * swing);
            }
            var tool = build ? _hammer : wood ? _axe : food ? _sickle : _pick;
            var handle = chest * new Transform3D(rotation, right);
            tool.Put(handle, Colors.White);
            if (impact)
            {
                pose.Contact = handle * (food ? new Vector3(.18f, .27f, 0) : new Vector3(build ? -.16f : .20f, .57f, 0));
                pose.Material = build ? GameCue.Hammer : wood ? GameCue.Wood : food ? GameCue.Food : GameCue.Stone;
                pose.ChipAge = 0;
                Impact?.Invoke(pose.Material, pose.Position, citizen.Nation, product == Resource.Iron);
            }
        }
        else if(citizen.Kit?.Equipped is "counterweights" or "industrial-artillery" or "field-cannons")
        {
            bool wooden=citizen.Kit.Equipped=="counterweights";
            var oak=new Color("916037");
            var iron=new Color("434a50");
            float elapsed=pose.StrikeAge;
            float kick=ClothFlags.ReducedMotion?0:Mathf.SmoothStep(.075f,.14f,elapsed)*(1-Mathf.SmoothStep(.17f,.65f,elapsed));
            float load=Mathf.SmoothStep(.26f,.56f,elapsed)*(1-Mathf.SmoothStep(.6f,.96f,elapsed));
            right=new(.24f,-.14f+.27f*load,.42f+.25f*load);left=new(-.22f,-.13f,.43f);
            // Running gear follows the road independently of the gunner's shoulders.
            var carriage=new Transform3D(new Basis(Vector3.Up,pose.Heading).Scaled(Vector3.One*chest.Basis.X.Length()),
                _land.Ground(pose.Position,.024f+_land.RoadLift(pose.Position)));
            Vector3 axle=new(0,.405f,.91f-.085f*kick);
            float spread=citizen.Field==null?1:pose.GunSpread;
            float crank=Mathf.Sin(spread*Mathf.Pi);
            right+=new Vector3(.10f,-.16f,.18f)*crank;
            left+=new Vector3(-.15f,-.1f,.27f)*crank;
            if(load>.04f && _fine)
            {
                var round=right.Lerp(left,.38f);
                Segment(chest,round-Vector3.Right*.07f,round+Vector3.Right*.07f,.185f,iron);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var end=axle+new Vector3(side*.51f,0,0);
                var trail=end+new Vector3(side*(.03f+.34f*spread),-.05f-.27f*spread,-.98f-spread*.41f);
                Segment(carriage,end,trail,.108f,oak);
                Segment(carriage,trail-Vector3.Back*.1f,trail+Vector3.Back*.1f,.14f,iron);
                Segment(carriage,new(side*.27f,.854f,.41f),end,.112f,oak);
                Vector3 Rim(int j)=>end+new Vector3(0,.355f*Mathf.Cos(j*Mathf.Pi/6+pose.Axle),.355f*Mathf.Sin(j*Mathf.Pi/6+pose.Axle));
                for(int i=0;i<12;i++)
                {
                    Segment(carriage,Rim(i),Rim(i+1),.079f,iron);
                    if(i%2==0)Segment(carriage,end,Rim(i),.046f,oak);
                }
                Segment(carriage,end,end+Vector3.Right*side*.119f,.155f,CapTrim);
            }
            Segment(carriage,axle+Vector3.Left*.52f,axle+Vector3.Right*.52f,.16f,iron);
            if(wooden)
            {
                var pivot=axle+Vector3.Up*(.42f+.35f*spread);
                Segment(carriage,axle,pivot,.15f,oak);
                float launch=Mathf.SmoothStep(0,.115f,elapsed)*(1-Mathf.SmoothStep(.36f,1.08f,elapsed));
                var beam=new Vector3(0,MathF.Sin(.09f+2.57f*launch),-MathF.Cos(.09f+2.57f*launch))*.96f;
                Segment(carriage,pivot-beam*.54f,pivot+beam,.11f,oak);
                Segment(carriage,pivot-beam*.54f,pivot-beam*.54f+Vector3.Down*.29f,.29f,iron);
                Vector3 pouch=pivot+beam;
                Segment(carriage,pouch-Vector3.Right*.14f,pouch+Vector3.Right*.14f,.16f,new("#674025"));
                if(elapsed<.09f||elapsed>.84f)
                    Segment(carriage,pouch,pouch+Vector3.Up*.21f,.216f,iron.Lightened(.29f));
                pose.Muzzle=carriage*pouch;
            }
            else
            {
                var tube=axle+new Vector3(0,.34f,-.26f*kick);
                var tip=tube+new Vector3(0,.04f+.20f*spread+.105f*kick,citizen.Kit.Equipped=="industrial-artillery"?1.55f:1.04f);
                Segment(carriage,tube+Vector3.Forward*.34f,tip,.275f,iron);
                Segment(carriage,tip.Lerp(tube,.093f),tip,.33f,iron.Lightened(.08f));
                Segment(carriage,tube,tube.Lerp(tip,.092f),.34f,CapTrim);
                Segment(carriage,tube.Lerp(tip,.62f),tube.Lerp(tip,.67f),.306f,CapTrim);
                Vector3 bore=(tip-tube).Normalized();
                Segment(carriage,tip,tip+bore*.028f,.225f,new("#1d1d22"));
                Segment(carriage,axle+Vector3.Up*.26f,axle,.23f,oak);
                pose.Muzzle=carriage*tip;
            }
        }
        else if(Simulation.Firearm(citizen)&&wing?.Melee!=true&&(Simulation.Arrows(citizen)>0||pose.StrikeAge<.77f&&pose.RangedStrike))
        {
            float age=pose.StrikeAge;
            float kick=Mathf.SmoothStep(.07f,.11f,age)*(1-Mathf.SmoothStep(.13f,.33f,age));
            float load=Mathf.SmoothStep(.22f,.43f,age)*(1-Mathf.SmoothStep(.58f,.88f,age));
            float rest=(1-pose.Ready)*(.87f+.11f*stride);
            Vector3 stock=new(.25f,.24f-.34f*rest,.03f-.136f*kick);
            Vector3 muzzle=stock+new Vector3(-.29f-.14f*rest,.084f+.164f*kick-.24f*load+.46f*rest,1.06f-.39f*rest);
            right=stock.Lerp(muzzle,.24f)+new Vector3(.03f,-.084f,.14f*load);
            left=stock.Lerp(muzzle,.66f-.29f*load)+Vector3.Down*.044f;
            Segment(chest,stock,stock.Lerp(muzzle,.63f),.115f,new("#875331"));
            Segment(chest,stock.Lerp(muzzle,.21f)+Vector3.Up*.07f,muzzle,.064f,new("#475052"));
            Segment(chest,muzzle,muzzle+Vector3.Up*.067f,.042f,CapTrim);
            pose.Muzzle=chest*muzzle;
        }
        else if(pose.Weapon==FieldWeapon.Crossbow && UsingBow(citizen,pose,wing))
            Crossbow(chest,pose,out left,out right);
        else if(pose.Weapon==FieldWeapon.Javelin && UsingBow(citizen,pose,wing))
            Javelin(chest,pose,out left,out right);
        else if (UsingBow(citizen, pose, wing))
        {
            float release = Mathf.SmoothStep(.06f, .11f, pose.StrikeAge);
            float reload = Mathf.SmoothStep(.48f, .93f, pose.StrikeAge);
            float draw = pose.Ready * (1 - release + reload);
            float reach = Mathf.SmoothStep(.11f, .28f, pose.StrikeAge) * (1 - Mathf.SmoothStep(.32f, .52f, pose.StrikeAge));
            left = (left + new Vector3(0, .15f, .12f)).Lerp(new(-.20f, .28f - reach * .13f, .71f), pose.Ready);
            var bowPose = new Basis(Vector3.Forward, fight || pose.Aim>.4f ? -.08f - .33f*reach : -.49f - stride * .20f)
                * Basis.Identity.Scaled(new Vector3(1, (pose.Weapon==FieldWeapon.Longbow?1.37f:1) - draw * .075f, 1 + draw * .52f));
            var grip = new Vector3(0, 0, .17f);
            var bow = chest * new Transform3D(bowPose, left - bowPose * grip);
            _bow.Put(bow, Colors.White);
            Vector3 top = new(0, .61f, -.05f), bottom = new(0, -.61f, -.05f), nock = new(.22f * draw, 0, -.05f - draw * .35f);
            Vector3 stringHand = left + bowPose * (nock - grip);
            float loose = release * (1 - Mathf.SmoothStep(.12f,.26f,pose.StrikeAge));
            stringHand = stringHand.Lerp(new(.23f,.34f,-.095f), loose);
            right = right.Lerp(stringHand.Lerp(new(.34f, .50f, -.26f), reach), pose.Ready);
            Segment(bow, top, nock, .015f, String);
            Segment(bow, nock, bottom, .015f, String);
            if (draw > .05f)
            {
                Vector3 arrow = nock + new Vector3(-nock.X, 0, .89f / (1 + draw * .52f));
                Segment(bow, nock, arrow, .027f, String);
                Segment(bow, arrow.Lerp(nock,.1f), arrow, .05f, new("#9aa6ac"));
            }
        }
        else if (citizen.Unit == UnitKind.FlagBearer)
        {
            float lift = Math.Max(RaiseStandard(pose),ClothFlags.ReducedMotion?0:Mathf.SmoothStep(0,.24f,pose.AlertAge)*(1-Mathf.SmoothStep(.38f,.81f,pose.AlertAge)));
            right = new(.397f - .126f * lift, -.06f + .30f * lift, .24f);
            float sway = ClothFlags.ReducedMotion ? 0 : .042f * stride;
            var pole = Basis.FromEuler(new(.11f * lift - .09f * pose.Pace, 0, sway - .12f * lift));
            pose.Pole = chest * new Transform3D(pole, right);
            left = left.Lerp(right - pole.Y * .337f, lift);
        }
        else if (citizen.RamBlows > 0)
        {
            float thrust = .40f * recoil - .22f * Windup(pose.StrikeAge, false);
            DrawRam(chest, thrust, banner, false);
            left = new(-.28f, -.14f, .38f + thrust);
            right = new(.28f, -.14f, .38f + thrust);
        }
        else if (!pose.Secondary && Simulation.Pole(citizen))
        {
            DrawSpear(chest, pose, recoil, banner, out left, out right, citizen.Field?.Braced==true);
            if(Simulation.Shield(citizen))
            {
                left=new(-.34f+.13f*pose.Shield,.07f+.12f*pose.Shield,.32f);
                MilitiaShield(chest,left,banner,pose.Shield);
            }
        }
        else if (citizen.Unit == UnitKind.Clubman)
            DrawClub(chest, pose, recoil, banner, out left, out right);
        else if (citizen.Unit == UnitKind.Slinger)
            DrawSling(chest, pose, recoil, out left, out right);
        else if (citizen.Unit == UnitKind.Militia)
        {
            float block = Mathf.SmoothStep(-.14f, 0, pose.HitAge) * (1 - Mathf.SmoothStep(.01f, .32f, pose.HitAge));
            bool braced = citizen.Field?.ShieldUp==true || citizen.Order == Order.Hold && !citizen.Moving;
            if (braced) block = Math.Max(block, .78f);
            float load = Windup(pose.StrikeAge, false);
            left = left.Lerp(new(-.43f + .20f * block, -.03f + .19f * block, .34f - .13f * recoil),
                braced ? 1 : pose.Ready);
            MilitiaShield(chest, left, banner, block);
            right = right.Lerp(new(.38f - .13f * recoil, .25f + .15f * load - .17f * recoil,
                .23f + .45f * recoil - .27f * load), pose.Ready);
            var blade = chest * new Transform3D(Basis.FromEuler(new(.19f + 1.16f * recoil - .81f * load,
                .30f * recoil, -.28f)), right);
            _knife.Put(blade.ScaledLocal(new(1.24f, 1.37f, 1)), Colors.White);
            pose.BladeTip = blade * new Vector3(0, .59f, 0);
        }
        else if (citizen.Unit is UnitKind.Infantry or UnitKind.Scout or UnitKind.Archer or UnitKind.Spearman)
        {
            bool infantry = citizen.Unit == UnitKind.Infantry;
            float prepare = Windup(pose.StrikeAge, !infantry);
            float block = Mathf.SmoothStep(-.14f, 0, pose.HitAge) * (1 - Mathf.SmoothStep(.01f, .32f, pose.HitAge));
            block=Math.Max(block,pose.Shield);
            left = left.Lerp(new(-.43f + recoil * .12f + block * .17f, -.05f + prepare * .10f + block * .21f, .37f), pose.Ready);
            right += new Vector3(.03f, .06f, .06f);
            right = right.Lerp(new(.44f - recoil * .22f, .28f - recoil * .29f + prepare * .12f,
                .22f + recoil * .41f - prepare * .24f), pose.Ready);
            float reverse = infantry && pose.Backhand ? 1 : 0;
            left += new Vector3(-.125f, -.092f, -.17f) * (reverse * recoil);
            right.X -= reverse * (.36f * prepare + .095f * recoil);
            right.Y += reverse * (.13f * prepare + .13f * recoil);
            right.Z += reverse * .29f * prepare;
            float rotation = Mathf.Lerp(.25f + stride * .37f, infantry ? -.24f - .74f * prepare + recoil * (2.18f - .55f * reverse) :
                1.21f + .34f * recoil - .40f * prepare, pose.Ready);
            float cutAcross = (recoil - prepare) * (1 - reverse * 2);
            var blade = chest * new Transform3D(Basis.FromEuler(new Vector3(rotation, -.23f - .49f * cutAcross,
                -.14f - pose.Ready * .26f + cutAcross * .64f)), right);
            if (_fine && pose.StrikeAge < .56f)
            {
                // Aim the blade from the moving wrist. At contact the weapon
                // follows the opponent even while the shoulders twist.
                float before = Mathf.Clamp((pose.StrikeAge - .08f) / (infantry ? .13f : .06f), 0, 1.35f);
                var line = new Basis(Vector3.Up, pose.Heading);
                float sign = reverse == 1 ? -1 : 1;
                Vector3 goal = _land.Ground(pose.Position, 1.17f + _land.RoadLift(pose.Position)) +
                    line.Z * (infantry ? 1.54f : 1.38f) + line.X * (.96f * sign * (1 - before)) +
                    Vector3.Up * ((reverse == 1 ? .32f : .89f) * (1 - before));
                var strike = Along(Vector3.Zero, (goal - blade.Origin).Normalized()).Basis;
                float snap = Mathf.SmoothStep(.04f, .79f, before) * (1 - Mathf.SmoothStep(.24f,.50f,pose.StrikeAge));
                blade.Basis = blade.Basis.Orthonormalized().Slerp(strike, snap).Scaled(Vector3.One * chest.Basis.X.Length());
                pose.BladeTip = blade * new Vector3(0, infantry ? .71f : .43f, 0);
            }
            if(pose.Weapon==FieldWeapon.Axe)
                _axe.Put(blade.RotatedLocal(Vector3.Up,-Mathf.Pi*.5f).ScaledLocal(new(1.12f,1.21f,1)),Colors.White);
            else if(pose.Weapon==FieldWeapon.Longsword)
            {
                _sword.Put(blade.ScaledLocal(new(1.18f,1.54f,1)),Colors.White);
                left=right-(chest.Basis.Inverse()*blade.Basis.Y)*.14f;
                pose.BladeTip=blade*new Vector3(0,1.09f,0);
            }
            else (infantry&&!pose.Secondary ? _sword : _knife).Put(blade, Colors.White);
            if (infantry && Simulation.Shield(citizen))
            {
                left=left.Lerp(new(-.17f,.62f,.1f),pose.Overhead);
                var guard = chest * new Transform3D(new Basis(Vector3.Up, -.31f + .24f * block) * new Basis(Vector3.Right, .13f - .18f * pose.Ready - .32f * block),
                    left + new Vector3(-.02f, .11f, .16f));
                if(pose.Overhead>.01f)
                    guard=guard.InterpolateWith(chest*new Transform3D(new Basis(Vector3.Right,-1.46f),left+new Vector3(.12f,.19f,0)),pose.Overhead);
                if(pose.Shield>.01f)guard=guard.ScaledLocal(new(1+.35f*pose.Shield,1+.25f*pose.Shield,1));
                _shield.Put(guard, banner.Lightened(.13f));
            }
        }

        Arm(chest, -1, left, cloth, skin, fight, citizen);
        Arm(chest, 1, right, cloth, skin, fight, citizen);
    }

    private void MilitiaShield(Transform3D chest, Vector3 hand, Color banner, float block)
    {
        var face = new Basis(Vector3.Up, -.46f + .39f * block) * new Basis(Vector3.Right, .12f - .32f * block);
        var guard = new Transform3D(face, hand + new Vector3(-.02f, .065f, .14f));
        _shield.Put(chest * guard.ScaledLocal(new(.86f,.71f,.9f)), banner.Lerp(AshWood, .28f));
    }

    private void DrawSpear(Transform3D chest, Motion pose, float thrust, Color banner, out Vector3 left, out Vector3 right, bool braced=false)
    {
        float load = Windup(pose.StrikeAge, false);
        float dip = Mathf.Lerp(.19f + .11f * pose.Pace, 1.30f + .23f * thrust - .16f * load, pose.Ready);
        dip=Mathf.Lerp(dip,1.47f+.07f*thrust,braced?Math.Max(.45f,pose.Brace):pose.Brace);
        bool lance=pose.Weapon==FieldWeapon.Lance;
        if(lance)dip=Mathf.Lerp(dip,1.67f+.14f*thrust,Math.Max(pose.Charge,pose.Press));
        var shaft = new Vector3(-.17f * pose.Ready, MathF.Cos(dip), MathF.Sin(dip)).Normalized();
        right = new(.24f, -.11f + .22f * pose.Ready, .26f + .21f * thrust - .18f * load);
        // The front hand slides back along the haft as the rear arm drives it.
        if(lance)right.X=.38f;
        left = lance ? new(-.25f,-.22f,.49f) : right + shaft * (.50f - .22f * thrust);
        shaft*=pose.Weapon switch
        {
            FieldWeapon.ShortSpear=>.76f,
            FieldWeapon.LongSpear=>1.34f,
            FieldWeapon.Pike=>1.79f,
            FieldWeapon.Lance=>1.62f,
            _=>1
        };
        Segment(chest, right - shaft * .68f, right + shaft * 1.48f, .073f, AshWood);
        Segment(chest, right + shaft * 1.43f, right + shaft * 1.72f, .101f, Flint);
        if (_fine)
        {
            Segment(chest, right + shaft * 1.47f, right + shaft * 1.59f, .155f, Flint.Darkened(.21f));
            Segment(chest, right + shaft * 1.70f, right + shaft * 1.80f, .046f, Flint);
            Segment(chest, right - shaft * .67f, right - shaft * .58f, .102f, Hide);
        }
        Segment(chest, right + shaft * 1.28f, right + shaft * 1.43f, .104f, banner);
        pose.BladeTip = chest * (right + shaft * 1.78f);
    }

    private void DrawClub(Transform3D chest, Motion pose, float swing, Color banner, out Vector3 left, out Vector3 right)
    {
        float load = Windup(pose.StrikeAge, false);
        float pitch = .28f - 1.13f * load + 1.16f * swing;
        var wood = new Vector3(.09f, MathF.Cos(pitch), MathF.Sin(pitch)).Normalized();
        right = new(.34f - .12f * swing, -.13f + .36f * pose.Ready + .34f * load - .12f * swing,
            .22f + .38f * swing - .17f * load);
        left = new(-.36f + .19f * load, -.24f + .42f * pose.Ready, .15f + .22f * load - .21f * swing);
        Segment(chest, right - wood * .14f, right + wood * .75f, .099f, AshWood);
        Segment(chest, right + wood * .42f, right + wood * .83f, .215f, Hide);
        if (_fine)
        {
            Segment(chest, right + wood * .76f, right + wood * .87f, .174f, AshWood);
            Segment(chest, right + wood * .64f, right + wood * .69f, .229f, String);
            Segment(chest, right + wood * .47f, right + wood * .52f, .229f, String);
        }
        Segment(chest, right + wood * .17f, right + wood * .29f, .133f, banner);
        pose.BladeTip = chest * (right + wood * .84f);
    }

    private void DrawSling(Transform3D chest, Motion pose, float cast, out Vector3 left, out Vector3 right)
    {
        float age = pose.StrikeAge;
        float up = Mathf.SmoothStep(0, .12f, age) * (1 - Mathf.SmoothStep(.28f, .47f, age));
        float reload = Mathf.SmoothStep(.42f, .63f, age) * (1 - Mathf.SmoothStep(.75f, .92f, age));
        right = new(.40f - .17f * cast, -.13f + .32f * pose.Ready + .32f * up, .19f - .27f * up + .62f * cast);
        left = new(-.34f + .19f * reload, -.18f + .32f * pose.Ready - .22f * reload, .25f + .27f * up - .31f * cast);
        // Turn from the hip to overhead, then let the cord slacken after release.
        float arc = Math.Min(age / CombatView.SlingRelease, 1);
        float angle = Mathf.Pi * arc * arc;
        float fold = Mathf.SmoothStep(CombatView.SlingRelease, .54f, age);
        var radius = new Vector3(.23f, -MathF.Cos(angle), -MathF.Sin(angle));
        radius = radius.Lerp(new(.21f,-1,.06f), fold) + Vector3.Back * (1.2f * MathF.Sin(fold * Mathf.Pi));
        var pouch = right + radius.Normalized() * (.48f + .13f * up - .27f * reload);
        var lip = Vector3.Right * .069f;
        Segment(chest, right, pouch - lip, .036f, String);
        Segment(chest, right, pouch + lip, .036f, String);
        Segment(chest, pouch - lip, pouch + lip, .086f, Hide);
        if (age < CombatView.SlingRelease || age > .68f)
            Segment(chest, pouch, pouch + Vector3.Up * .067f, .103f, Flint);
        pose.Muzzle = chest * pouch;
    }

    private void Puff(Vector3 point, float t, float spread, Color tint)
    {
        float size = (.39f + t) * spread;
        Vector3 at = point + new Vector3(.075f * t, .065f + t * .22f, 0);
        _dust.Put(new Transform3D(Basis.Identity.Scaled(new(size, size * .76f, 1)), at),
            new Color(tint, .57f * (1 - t)));
    }

    private void Chips(Motion pose)
    {
        float t = pose.ChipAge;
        Color color = pose.Material switch
        {
            GameCue.Stone => new("#cccbc2"), GameCue.Food => new("#e8c55c"), _ => new("#dda86e")
        };
        if (_fine) Puff(pose.Contact, t / .36f, .66f, color);
        for (int i = 0; i < 4; i++)
        {
            float angle = i * 2.4f + pose.Heading;
            Vector3 velocity = new(Mathf.Sin(angle), 1.6f + i * .35f, Mathf.Cos(angle));
            Vector3 position = pose.Contact + velocity * t + Vector3.Down * (6.3f * t * t);
            float size = .064f * (1 - t / .36f);
            var basis = new Basis(Vector3.Right, angle + t * 11) * Basis.Identity.Scaled(new(size, size * 2, size));
            _boot.Put(new Transform3D(basis, position), color);
        }
    }

    private void DrawRam(Transform3D chest, float thrust, Color banner, bool simplified)
    {
        Transform3D tool = chest * Offset(0, -.14f, thrust);
        Segment(tool, new(0, 0, .22f), new(0, 0, 1.79f), .28f, new Color("#945a32"));
        Segment(tool, new(0, 0, 1.71f), new(0, 0, 2.01f), .41f, new Color("#52616b"));
        if (simplified) return;
        Segment(tool, new(-.39f, 0, .38f), new(.39f, 0, .38f), .105f, new Color("#563624"));
        Segment(tool, new(0, 0, .63f), new(0, 0, .82f), .313f, banner);
        Segment(tool, new(0, 0, 1.45f), new(0, 0, 1.54f), .32f, new Color("#3d4750"));
        Segment(tool, new(0, 0, 2.01f), new(0, 0, 2.06f), .34f, new Color("#a4aab0"));
    }

    private void Arm(Transform3D chest, int side, Vector3 hand, Color cloth, Color skin, bool fight, Citizen citizen)
    {
        var role = citizen.Unit;
        var shoulder = new Vector3(side * .225f, .28f, -.016f);
        Vector3 elbow = Joint(shoulder, hand, new Vector3(side * .77f, -1, fight ? -.40f : .13f), .379f);
        if (_fine)
        {
            var upper = chest * Along(elbow, shoulder);
            _sleeve.Put(upper, cloth);
            if (role is not null)
            {
                var dress = _liveries[citizen.Nation];
                if (role == UnitKind.Infantry || citizen.Kit?.Equipped == "plated-armour")
                    _pauldron.Put(upper, dress.Steel);
                _vambrace.Put(chest * Along(hand, elbow), dress.Facing);
            }
        }
        else Segment(chest, shoulder, elbow, .166f, cloth.Darkened(.08f));
        Segment(chest, elbow, hand, .108f, skin.Darkened(.07f));
        _hand.Put(chest * new Transform3D(side < 0 ? new Basis(Vector3.Left, Vector3.Up, Vector3.Forward) : Basis.Identity, hand),
            role is not null ? Boot.Lightened(.13f) : skin);
    }

    private static Transform3D Along(Vector3 from, Vector3 to)
    {
        var delta = to - from;
        Vector3 up = delta.Normalized();
        Vector3 side = up.Cross(Math.Abs(up.Z) > .88f ? Vector3.Right : Vector3.Forward).Normalized();
        return new Transform3D(new Basis(side, delta, side.Cross(up)), (from + to) * .5f);
    }

    private Resource? ProductAt(int site) => _sim.State.Buildings.TryGetValue(site, out var work)
        ? _sim.Rules.Buildings[work.Kind].Product : null;

    private void Segment(Transform3D root, Vector3 a, Vector3 b, float width, Color color)
    {
        var delta = b - a;
        var up = delta.Normalized();
        if (up.LengthSquared() < .1f) return;
        Vector3 side = up.Cross(Math.Abs(up.Z) > .85f ? Vector3.Right : Vector3.Forward).Normalized();
        Vector3 face = side.Cross(up).Normalized();
        var basis = new Basis(side * width, up * (delta.Length() + .030f), face * width);
        _limb.Put(root * new Transform3D(basis, a.Lerp(b, .5f)), color);
    }

    private static Vector3 Joint(Vector3 a, Vector3 b, Vector3 bend, float half)
    {
        var separation = b - a;
        var direction = separation.Normalized();
        var pole = (bend - direction * bend.Dot(direction)).Normalized();
        float offset = Mathf.Sqrt(Math.Max(0, half * half - separation.LengthSquared() * .25f));
        return a.Lerp(b, .5f) + pole * offset;
    }

    private static float Windup(float age, bool scout) => age >= .22f ? 0 :
        Mathf.SmoothStep(0, .075f, age) * (1 - Mathf.SmoothStep(.08f, scout ? .14f : .21f, age));
    private static float Attack(float age, bool scout) => age >= .56f ? 0 :
        Mathf.SmoothStep(.08f, scout ? .14f : .21f, age) * (1 - Mathf.SmoothStep(.24f, scout ? .39f : .56f, age));
    private static float Ease(float dt, float responsiveness) => 1 - MathF.Exp(-dt * responsiveness);
    private static Transform3D Offset(float x, float y, float z) => new(Basis.Identity, new Vector3(x, y, z));
}
