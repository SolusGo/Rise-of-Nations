using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

internal sealed class UnitView
{
    private sealed class Motion(Point position, float heading)
    {
        public Point Position = position;
        public float Heading = heading;
        public float Stride;
        public float Pace;
        public float Work;
        public float Cycle;
        public float Carry;
        public float Ready;
        public float Speed;
        public float Run;
        public float ChipAge = 1;
        public Vector3 Contact;
        public GameCue Material;
        public float StrikeAge = 10;
        public float HitAge = 10;
        public float RallyAge = 10;
        public long Frame;
    }

    internal sealed class Batch(Node3D root, Mesh mesh, bool luminous = false, Material? material = null)
    {
        private readonly MultiMesh _mesh = Create(root, mesh, luminous, material);
        private const int Stride = 16;
        private float[] _buffer = [];
        private int _used;
        private int _underusedFrames;
        private readonly Dictionary<Color, Color> _linearColors = [];
        public int UploadedBytes => _used == 0 ? 0 : _buffer.Length * sizeof(float);

        private static MultiMesh Create(Node3D root, Mesh mesh, bool luminous, Material? material)
        {
            var instances = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh
            };
            root.AddChild(new MultiMeshInstance3D { Multimesh = instances, MaterialOverride = material ?? Art.VertexPaint(false, luminous),
                CastShadow = luminous ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On });
            return instances;
        }

        public void Begin() => _used = 0;

        public void Put(Transform3D pose, Color color)
        {
            int offset = _used++ * Stride;
            if (offset == _buffer.Length) Array.Resize(ref _buffer, Math.Max(16 * Stride, _buffer.Length * 2));
            Basis basis = pose.Basis;
            Vector3 origin = pose.Origin;
            _buffer[offset] = basis.X.X;
            _buffer[offset + 1] = basis.Y.X;
            _buffer[offset + 2] = basis.Z.X;
            _buffer[offset + 3] = origin.X;
            _buffer[offset + 4] = basis.X.Y;
            _buffer[offset + 5] = basis.Y.Y;
            _buffer[offset + 6] = basis.Z.Y;
            _buffer[offset + 7] = origin.Y;
            _buffer[offset + 8] = basis.X.Z;
            _buffer[offset + 9] = basis.Y.Z;
            _buffer[offset + 10] = basis.Z.Z;
            _buffer[offset + 11] = origin.Z;
            if (!_linearColors.TryGetValue(color, out var tint))
            {
                tint = color.SrgbToLinear();
                if (_linearColors.Count < 2048) _linearColors.Add(color, tint);
            }
            _buffer[offset + 12] = tint.R;
            _buffer[offset + 13] = tint.G;
            _buffer[offset + 14] = tint.B;
            _buffer[offset + 15] = tint.A;
        }

        public void End()
        {
            if (_buffer.Length > 64 * Stride && _used * 4 * Stride < _buffer.Length)
            {
                if (++_underusedFrames >= 90)
                {
                    Array.Resize(ref _buffer, Math.Max(64, _used * 2) * Stride);
                    _underusedFrames = 0;
                }
            }
            else _underusedFrames = 0;
            if (_used > 0)
            {
                if (_mesh.InstanceCount != _buffer.Length / Stride) _mesh.InstanceCount = _buffer.Length / Stride;
                _mesh.Buffer = _buffer;
            }
            _mesh.VisibleInstanceCount = _used;
        }
    }

    private readonly List<MultiMesh> _standards = [];
    private readonly List<Citizen> _drawnCitizens = [];
    private readonly SpatialIndex<Citizen> _neighbourhoods = new(48);
    private readonly SpatialIndex<Citizen> _nearbyFlags = new(12);
    private readonly List<int> _expired = [];
    private long _indexedTick = -1, _frame;
    private int _indexedCount;
    private readonly Node3D _root;

    private readonly Dictionary<int, Motion> _motion = [];
    private readonly Simulation _sim;
    private readonly Landscape _land;
    private readonly NationVisuals _nations;
    private readonly Batch _body, _head, _cap, _hair, _helmet, _hood, _vest, _belt, _apron, _cloak;
    private readonly Batch _limb, _hand, _boot, _shield, _sword, _knife, _bow, _quiver, _axe, _pick, _hammer, _sickle, _bundle, _timber, _basket;
    private readonly Batch[] _single;
    private static readonly Color Boot = new("#433631"), Trouser = new("#58524a"), String = new("#c8bb9b");
    private static readonly Color[] WorkerCloth = [new("#b9a383"), new("#72847a"), new("#a17e68"), new("#77879a"), new("#c8b78b")];
    private float _time;
    private bool _simplified, _distant;
    private bool _effects;
    private readonly HashSet<Point> _toolPositions = [];
    public bool HasToolContact(Point point) => _toolPositions.Contains(point);
    internal event Action<Vector3>? Footfall;
    internal event Action<GameCue, Point, int>? Impact;
    internal int DrawnCount => _drawnCitizens.Count;
    internal int UploadedBytes => _single.Sum(batch => batch.UploadedBytes) + _limb.UploadedBytes + _hand.UploadedBytes + _boot.UploadedBytes;
    internal double PoseMilliseconds { get; private set; }
    internal double UploadMilliseconds { get; private set; }

    public UnitView(Node3D root, Simulation sim, Landscape land, NationVisuals nations)
    {
        _sim = sim;
        _land = land;
        _nations = nations;
        _root = root;
        _body = new(root, UnitModels.Tunic()); _head = new(root, UnitModels.Head()); _cap = new(root, UnitModels.Cap());
        _hair = new(root, UnitModels.Hair());
        _helmet = new(root, UnitModels.Helmet()); _hood = new(root, UnitModels.Hood()); _vest = new(root, UnitModels.Vest());
        _belt = new(root, UnitModels.Belt()); _apron = new(root, UnitModels.Apron()); _cloak = new(root, UnitModels.Cloak());
        _limb = new(root, new CylinderMesh { TopRadius = .43f, BottomRadius = .5f, Height = 1, RadialSegments = 7, Rings = 0 });
        _hand = new(root, new SphereMesh { Radius = .5f, Height = 1, RadialSegments = 7, Rings = 3 });
        _boot = new(root, new BoxMesh { Size = Vector3.One });
        _shield = new(root, UnitModels.Shield()); _sword = new(root, UnitModels.Blade(false)); _knife = new(root, UnitModels.Blade(true));
        _bow = new(root, UnitModels.Bow()); _quiver = new(root, UnitModels.Quiver()); _axe = new(root, UnitModels.Tool(false, false));
        _pick = new(root, UnitModels.Tool(true, false)); _hammer = new(root, UnitModels.Tool(false, true));
        _sickle = new(root, UnitModels.Sickle()); _bundle = new(root, UnitModels.Bundle());
        _timber = new(root, UnitModels.Timber()); _basket = new(root, UnitModels.Basket());
        _single = [_body, _head, _cap, _hair, _helmet, _hood, _vest, _belt, _apron, _cloak, _shield, _sword, _knife, _bow, _quiver,
            _axe, _pick, _hammer, _sickle, _bundle, _timber, _basket];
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

    public void Strike(CombatStrike strike, float contact, bool source, bool destination)
    {
        if (source && _motion.TryGetValue(strike.Attacker, out var attacker))
        {
            attacker.StrikeAge = 0;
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

    public void RemoveCasualties()
    {
        foreach (int id in _motion.Keys.Where(id => !_sim.State.Citizens.ContainsKey(id)).ToArray())
            _motion.Remove(id);
    }

    public void Render(float dt, int speed, StrategyCamera camera, int detail, bool profile, bool reducedEffects,
        int animationRange = 100, bool dynamicLod = true)
    {
        long start = profile ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        EnsureStandards();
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
        _drawnCitizens.Clear();
        _toolPositions.Clear();
        _frame++;
        _nearbyFlags.Clear();
        var population = _sim.State.Citizens.Values;
        bool indexed = population.Count > 512 && reach < _sim.Terrain.Half;
        if (indexed && (_indexedTick != _sim.Tick || _indexedCount != population.Count))
        {
            _neighbourhoods.Clear();
            foreach (var person in population) _neighbourhoods.Add(person.Position, person);
            _indexedTick = _sim.Tick;
            _indexedCount = population.Count;
        }
        IEnumerable<Citizen> candidates = indexed ? _neighbourhoods.Around(camera.FocusPoint, reach) : population;
        foreach (var citizen in candidates)
        {
            if (citizen.Embarked == 0 && (citizen.Position - camera.FocusPoint).LengthSquared <= reachSquared &&
                (InView(citizen.Position) || _motion.TryGetValue(citizen.Id, out var pose) && InView(pose.Position)) &&
                _sim.CanSeeCitizen(_sim.ObservationNation, citizen))
                _drawnCitizens.Add(citizen);
        }
        foreach (var batch in _single) batch.Begin();
        _limb.Begin();
        _hand.Begin();
        _boot.Begin();
        Span<int> standards = stackalloc int[_standards.Count];
        standards.Clear();
        foreach (var bearer in _drawnCitizens)
            if (bearer.Unit == UnitKind.FlagBearer) standards[bearer.Nation]++;
        for (int i = 0; i < _standards.Count; i++)
        {
            if (_standards[i].InstanceCount < standards[i])
                _standards[i].InstanceCount = Math.Max(12, standards[i] * 2);
            standards[i] = 0;
        }
        if (speed > 0) _time += dt * (1 + (speed - 1) * 0.35f);
        foreach (var citizen in _drawnCitizens)
        {
            Figure(citizen, speed == 0 ? 0 : dt, speed, _simplified && citizen.Unit != UnitKind.FlagBearer);
            if (citizen.Unit == UnitKind.FlagBearer)
            {
                _nearbyFlags.Add(citizen.Position, citizen);
                DrawStandard(citizen, standards[citizen.Nation]++);
            }
        }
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
        foreach (var batch in _single) batch.End();
        _limb.End();
        _hand.End();
        _boot.End();
        if (profile) UploadMilliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        bool InView(Point point)
        {
            var offset = new Vector3(point.X - cameraFrame.Origin.X, 0, point.Y - cameraFrame.Origin.Z);
            if (MathF.Abs(cameraFrame.Basis.X.Dot(offset)) > halfWidth) return false;
            offset.Y = _sim.Terrain.Height(point) - cameraFrame.Origin.Y;
            return MathF.Abs(cameraFrame.Basis.Y.Dot(offset)) <= halfHeight;
        }
    }

    private static float RaiseStandard(Motion pose) => ClothFlags.ReducedMotion ? 0 :
        Mathf.SmoothStep(0, .24f, pose.RallyAge) * (1 - Mathf.SmoothStep(.42f, 1.02f, pose.RallyAge));

    private void DrawStandard(Citizen c, int index)
    {
        var instance = _standards[c.Nation];
        var motion = _motion[c.Id];
        var yaw = new Basis(Vector3.Up, motion.Heading);
        var ground = new Transform3D(yaw, _land.Ground(motion.Position, .025f + _land.RoadLift(motion.Position)));
        float wind = Mathf.Sin(_time * 5 + c.Id) * motion.Pace * .07f;
        float lift = RaiseStandard(motion);
        var basePoint = new Vector3(.43f, .20f + .31f * lift, .23f - .12f * lift);
        var top = new Vector3(.44f + wind, 3.12f + .30f * lift, .24f + .19f * lift);
        Segment(ground, basePoint, top, .081f, new Color("#a98455"));
        var cloth = new Basis(Vector3.Up, .15f).Scaled(new Vector3(1.58f, .86f, 1));
        instance.SetInstanceTransform(index, new Transform3D(cloth, ground * (top - new Vector3(0, .46f, 0))));
    }

    private void Figure(Citizen citizen, float dt, int speed, bool simplified)
    {
        if (!_motion.TryGetValue(citizen.Id, out var state))
        {
            float facing = citizen.Activity == Activity.Fighting && citizen.CombatAim is Point initialAim
                ? MathF.Atan2(initialAim.X - citizen.Position.X, initialAim.Y - citizen.Position.Y)
                : citizen.Id * 2.399963f;
            state = new Motion(citizen.Position, facing)
            {
                Carry = citizen.Cargo > 0 ? 1 : 0,
                Ready = citizen.Activity == Activity.Fighting ? 1 : 0,
                Work = citizen.Activity is Activity.Gathering or Activity.Building ? 1 : 0
            };
            _motion.Add(citizen.Id, state);
        }
        state.Frame = _frame;
        bool building = citizen.Activity == Activity.Building;
        bool fight = citizen.Activity == Activity.Fighting;
        Resource? product = citizen.Activity == Activity.Gathering ? citizen.GatherTarget?.Resource :
            citizen.Activity == Activity.Working ? ProductAt(citizen.Workplace) : null;
        bool labor = building || product is Resource.Food or Resource.Wood or Resource.Stone or Resource.Iron;
        bool carrying = citizen.Cargo > 0 && citizen.Unit is null && !labor;
        bool scout = citizen.Unit == UnitKind.Scout;
        float stature = (citizen.Adult ? 1 : .72f) * (1 + citizen.Id % 9 * .013f);
        Point from = state.Position;
        state.Position = Point.Lerp(from, citizen.Position, Ease(dt, 11 + speed));
        Point traveled = state.Position - from;
        Point heading = fight && citizen.CombatAim is Point aim ? aim - state.Position : traveled;
        if (labor)
        {
            if (citizen.GatherTarget is { } target) heading = target.Position - state.Position;
            else if (_sim.State.Buildings.TryGetValue(citizen.Workplace, out var site)) heading = site.Position - state.Position;
        }
        if (heading.LengthSquared > .00001f)
            state.Heading = Mathf.LerpAngle(state.Heading, MathF.Atan2(heading.X, heading.Y), Ease(dt, 13));

        float previousStride = state.Stride;
        float previousCycle = state.Cycle;
        if (dt > 0)
        {
            // Smooth the simulation's discrete steps while keeping foot phase tied to distance.
            state.Speed = Mathf.Lerp(state.Speed, traveled.Length / dt, Ease(dt, 7));
            state.Pace = Mathf.Lerp(state.Pace, Mathf.Clamp(state.Speed / 2.8f, 0, 1), Ease(dt, 16));
            state.Work = Mathf.Lerp(state.Work, labor ? 1 : 0, Ease(dt, 10));
            state.Ready = Mathf.Lerp(state.Ready, fight ? 1 : 0, Ease(dt, 12));
            state.Carry = Mathf.Lerp(state.Carry, carrying ? 1 : 0, Ease(dt, 12));
            state.Run = Mathf.SmoothStep(2.4f, 5.4f, state.Speed);
            float stride = stature * StrideLength(state, scout);
            float advance = Math.Min(traveled.Length / stride, dt * (scout ? 3.4f : 2.96f));
            state.Stride = (state.Stride + advance * Mathf.Tau) % Mathf.Tau;
            float cadence = building ? 1.16f : product == Resource.Food ? .86f : .76f;
            state.Cycle = labor ? (state.Cycle + dt * cadence * (1 + citizen.Id % 7 * .015f) *
                Math.Min(2, 1 + (speed - 1) * .3f)) % 1 : 0;
            state.StrikeAge += dt;
            state.HitAge += dt;
            state.RallyAge += dt;
            state.ChipAge += dt;
        }
        if (simplified && _distant)
        {
            // Two coloured shapes below seven pixels. Keep the actual position, facing,
            // walking cadence and allegiance of each person, even at map scale.
            var basePose = new Transform3D(new Basis(Vector3.Up, state.Heading).Scaled(Vector3.One * stature),
                _land.Ground(state.Position, .03f + MathF.Sin(state.Stride) * state.Pace * .05f));
            bool soldier = citizen.Unit.HasValue;
            _boot.Put(basePose * new Transform3D(Basis.Identity.Scaled(new Vector3(soldier ? .88f : .65f, 1.24f, .53f)),
                new Vector3(0, .74f, 0)), _nations.Color(citizen.Nation));
            _boot.Put(basePose * new Transform3D(Basis.Identity.Scaled(new Vector3(.46f, .44f, .46f)),
                new Vector3(0, 1.54f, .06f)), soldier ? Colors.White : String);
            return;
        }
        // A slow wind-up, fast downstroke, brief contact and a softer recovery.
        float phase = state.Cycle;
        float raise = Mathf.SmoothStep(.01f, .40f, phase);
        float drop = Mathf.SmoothStep(.42f, .60f, phase);
        float swing = (raise - drop) * state.Work;
        float contact = drop * (1 - Mathf.SmoothStep(.65f, .98f, phase)) * state.Work;
        float cut = product == Resource.Food ? state.Work : 0;
        float recoil = citizen.Unit == UnitKind.Archer ? 0 : Attack(state.StrikeAge, scout);
        float windup = citizen.Unit == UnitKind.Archer ? 0 : Windup(state.StrikeAge, scout);
        float hit = state.HitAge is >= 0 and < .32f ? Mathf.Sin(state.HitAge / .32f * Mathf.Pi) : 0;
        float idle = ClothFlags.ReducedMotion ? 0 : (1 - state.Pace) * (1 - state.Work) * (1 - state.Ready);
        float breath = .016f * Mathf.Sin(_time * 2.15f + citizen.Id * .67f) * idle;
        float sway = Mathf.Sin(state.Stride) * state.Pace;
        float twist = Mathf.Cos(state.Stride) * state.Pace;
        float bob = breath - Mathf.Cos(state.Stride * 2) * .035f * state.Pace
            + state.Run * (.038f - .038f * Mathf.Sin(state.Stride * 2))
            - contact * .13f - .15f * cut - state.Ready * .075f - .045f * state.Carry
            - .06f * windup - (scout ? .12f : .04f) * recoil - .065f * hit;
        float shift = .043f * sway + .031f * idle * Mathf.Sin(_time * 1.6f + citizen.Id);
        var yaw = new Basis(Vector3.Up, state.Heading);
        Vector3 ground = _land.Ground(state.Position, .025f);
        float pavement = simplified ? 0 : _land.RoadLift(state.Position);
        ground.Y += pavement;
        var root = new Transform3D(yaw.Scaled(Vector3.One * stature), ground);
        float lean = state.Pace * (scout ? .26f : .12f) + .14f * state.Work + .40f * contact
            + .28f * cut - .19f * swing - hit * .23f + recoil * .16f - .09f * state.Carry;
        float turn = -.17f * twist * (1 - state.Carry) + .36f * swing - .23f * contact +
            .29f * state.Ready + .36f * windup - (scout ? .54f : .85f) * recoil;
        float lunge = (scout ? .37f : .21f) * recoil - .11f * windup - .15f * hit;
        var chest = root * new Transform3D(Basis.FromEuler(new Vector3(lean, turn, -.057f * sway + hit * .18f)),
            new Vector3(shift, 1.03f + bob, .075f * contact - .08f * cut + lunge));

        Color banner = _nations.Color(citizen.Nation);
        Color cloth = citizen.Unit is null ? banner.Lerp(WorkerCloth[citizen.Id % WorkerCloth.Length], .35f + citizen.Id % 3 * .11f)
            : banner.Lerp(new Color("#3b4650"), .22f + citizen.Id % 5 * .09f);
        Color skin = new Color("#e7c39c").Lerp(new Color("#8c593c"), citizen.Id % 7 / 8f);
        _body.Put(chest, cloth);
        if (simplified)
        {
            _head.Put(chest * Offset(0, .59f, .015f), skin);
            var strideOffset = twist * .24f;
            _limb.Put(root * new Transform3D(Basis.Identity.Scaled(new Vector3(.22f, .88f, .23f)),
                new Vector3(-.14f, .47f, strideOffset)), Trouser);
            _limb.Put(root * new Transform3D(Basis.Identity.Scaled(new Vector3(.22f, .88f, .23f)),
                new Vector3(.14f, .47f, -strideOffset)), Trouser);
            if (citizen.RamBlows > 0) DrawRam(chest, 0, banner, true);
            else if (citizen.Unit == UnitKind.Infantry) _shield.Put(chest * Offset(-.37f, -.28f, .1f), banner);
            else if (citizen.Unit == UnitKind.Archer) _quiver.Put(chest * Offset(.18f, -.035f, -.26f), Colors.White);
            return;
        }
        _belt.Put(chest * Offset(0, -.25f, 0), Colors.White);
        float glance = idle * .54f * Mathf.Sin(_time * .91f + citizen.Id) *
            Mathf.SmoothStep(.16f, .78f, Mathf.Sin(_time * 1.31f + citizen.Id * 3));
        var head = chest * new Transform3D(Basis.FromEuler(new Vector3(-lean * .55f + contact * .2f + breath * 3,
            glance - turn * .73f, -.05f * sway + breath * 2)),
            new Vector3(0, .59f, .015f));
        _head.Put(head, skin);
        if (citizen.Unit == UnitKind.Infantry)
        {
            _helmet.Put(head * Offset(0, .125f, 0), Colors.White);
            _vest.Put(chest, Colors.White);
        }
        else if (scout || citizen.Unit is UnitKind.Archer or UnitKind.FlagBearer)
        {
            _hood.Put(head * Offset(0, .066f, -.025f), cloth.Darkened(.25f));
            float flutter = ClothFlags.ReducedMotion ? 0 : Mathf.Sin(_time * 6 + citizen.Id) * (.04f + state.Pace * .12f);
            _cloak.Put(chest * new Transform3D(new Basis(Vector3.Right, state.Pace * .31f + flutter), new Vector3(0, .05f, -.02f)),
                scout ? banner.Darkened(.32f) : cloth.Darkened(.28f));
            if (citizen.Unit == UnitKind.Archer)
                _quiver.Put(chest * new Transform3D(new Basis(Vector3.Forward, -.25f), new Vector3(.18f, -.035f, -.26f)), Colors.White);
        }
        else
        {
            _hair.Put(head, new Color("#422e26").Lerp(new Color("#bd8758"), citizen.Id % 6 / 6f));
            if (citizen.Adult && citizen.Id % 4 != 1)
                _cap.Put(head * Offset(0, .20f, 0), cloth.Lerp(new Color("#d0ad71"), .57f));
            if (labor || citizen.Cargo > 0)
                _apron.Put(chest, Colors.White);
        }

        for (int side = -1; side <= 1; side += 2)
            Leg(root, yaw, ground - Vector3.Up * pavement, stature, side, state, bob, shift, scout, lunge);
        if (state.Pace > .32f && (previousStride < Mathf.Pi) != (state.Stride < Mathf.Pi))
            Footfall?.Invoke(ground);
        bool impact = labor && previousCycle < .58f && phase >= .58f;
        Arms(citizen, chest, state, swing, contact, recoil, cloth, skin, banner, labor, product, impact);
        if (_effects && state.ChipAge < .36f) Chips(state);
    }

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
        float slope = Mathf.Clamp((_sim.Terrain.Height(new Point(footGround.X, footGround.Z)) - ground.Y + .025f) / stature, -.15f, .15f);
        var ankle = new Vector3(x, .112f + slope + lift * (scout ? .28f : .19f), z);
        var hip = new Vector3(side * .13f + shift, .88f + bob, -.026f - side * .066f * Mathf.Cos(pose.Stride) * pose.Pace + lunge * .67f);
        Vector3 knee = Joint(hip, ankle, new Vector3(side * .08f, 0, 1), .42f);
        Segment(root, hip, knee, .196f, Trouser);
        Segment(root, knee, ankle, .158f, Boot.Lightened(.08f));
        float roll = lift * (.72f - swing * 1.04f);
        _boot.Put(root * new Transform3D(new Basis(Vector3.Right, roll) *
            Basis.Identity.Scaled(new Vector3(.18f, .15f, .31f)), ankle + new Vector3(0, -.033f, .048f)), Boot);
    }

    private void Arms(Citizen citizen, Transform3D chest, Motion pose, float swing, float contact, float recoil, Color cloth,
        Color skin, Color banner, bool labor, Resource? product, bool impact)
    {
        float stride = -Mathf.Cos(pose.Stride) * pose.Pace;
        float bend = .12f * pose.Pace + .08f * Math.Abs(stride);
        Vector3 left = new(-.34f, -.40f + bend, .04f + stride * .36f);
        Vector3 right = new(.34f, -.40f + bend, .04f - stride * .36f);
        bool carrying = citizen.Cargo > 0 && !labor && citizen.Unit is null;
        bool fight = citizen.Activity == Activity.Fighting;
        if (carrying)
        {
            float heave = -.18f - (1 - pose.Carry) * .23f + .025f * stride;
            left = left.Lerp(new(-.27f, heave, .39f), pose.Carry);
            right = right.Lerp(new(.27f, heave, .39f), pose.Carry);
            Batch load = citizen.CargoKind switch { Resource.Wood => _timber, Resource.Food => _basket, _ => _bundle };
            load.Put(chest * Offset(0, heave + .04f, .42f), Colors.White);
        }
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
                left = new(-.17f, -.14f, .52f);
                right = new(.26f + swing * .30f - contact * .36f, -.25f + swing * .11f, .39f);
                rotation = Basis.FromEuler(new Vector3(1.28f, swing * .62f - contact * .99f, 1.18f));
            }
            else
            {
                float angle = (wood ? 1.1f : 1.56f) - swing * (wood ? 1.19f : 2.09f) + contact * .12f;
                rotation = new Basis(Vector3.Right, angle) * new Basis(Vector3.Up, -Mathf.Pi / 2);
                right = new(.14f + .26f * swing, -.12f + .60f * swing - .06f * contact, .43f - .24f * swing);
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
                Impact?.Invoke(pose.Material, pose.Position, citizen.Nation);
            }
        }
        else if (citizen.Unit == UnitKind.Archer)
        {
            float release = Mathf.SmoothStep(.06f, .11f, pose.StrikeAge);
            float reload = Mathf.SmoothStep(.32f, .90f, pose.StrikeAge);
            float draw = pose.Ready * (1 - release + reload);
            float reach = release * (1 - Mathf.SmoothStep(.25f, .54f, pose.StrikeAge));
            left = (left + new Vector3(0, .15f, .12f)).Lerp(new(-.20f, .28f - reach * .13f, .71f), pose.Ready);
            var bow = chest * new Transform3D(new Basis(Vector3.Forward, fight ? -.08f : -.49f - stride * .20f), left);
            bow *= Offset(0, 0, -.17f);
            _bow.Put(bow, Colors.White);
            Vector3 top = new(0, .61f, -.05f), bottom = new(0, -.61f, -.05f), nock = new(.22f * draw, 0, -.05f - draw * .35f);
            Vector3 stringHand = left + nock + new Vector3(0, 0, -.17f);
            right = right.Lerp(stringHand.Lerp(new(.31f, .50f, -.25f), reach), pose.Ready);
            Segment(bow, top, nock, .015f, String);
            Segment(bow, nock, bottom, .015f, String);
            if (draw > .05f) Segment(bow, nock, new Vector3(-.06f, 0, .75f - .29f * draw), .035f, String);
        }
        else if (citizen.Unit == UnitKind.FlagBearer)
        {
            float lift = RaiseStandard(pose);
            right = new(.43f, -.06f + .30f * lift, .24f);
            left = left.Lerp(new(.24f, -.23f, .19f), lift);
        }
        else if (citizen.RamBlows > 0)
        {
            float thrust = .40f * recoil - .22f * Windup(pose.StrikeAge, false);
            DrawRam(chest, thrust, banner, false);
            left = new(-.28f, -.14f, .38f + thrust);
            right = new(.28f, -.14f, .38f + thrust);
        }
        else if (citizen.Unit is UnitKind.Infantry or UnitKind.Scout)
        {
            bool infantry = citizen.Unit == UnitKind.Infantry;
            float prepare = Windup(pose.StrikeAge, !infantry);
            float block = Mathf.SmoothStep(-.14f, 0, pose.HitAge) * (1 - Mathf.SmoothStep(.01f, .32f, pose.HitAge));
            left = left.Lerp(new(-.43f + recoil * .12f + block * .17f, -.05f + prepare * .10f + block * .21f, .37f), pose.Ready);
            right += new Vector3(.03f, .06f, .06f);
            right = right.Lerp(new(.44f - recoil * .22f, .28f - recoil * .29f + prepare * .12f,
                .22f + recoil * .41f - prepare * .24f), pose.Ready);
            float rotation = Mathf.Lerp(.25f + stride * .37f, infantry ? -.24f - .74f * prepare + recoil * 2.18f :
                1.21f + .34f * recoil - .40f * prepare, pose.Ready);
            var blade = chest * new Transform3D(Basis.FromEuler(new Vector3(rotation, -.23f + recoil * .51f,
                -.14f - pose.Ready * .49f + recoil * .73f)), right);
            (infantry ? _sword : _knife).Put(blade, Colors.White);
            if (infantry)
            {
                var guard = chest * new Transform3D(new Basis(Vector3.Up, -.31f + .24f * block) * new Basis(Vector3.Right, .13f - .18f * pose.Ready - .32f * block),
                    left + new Vector3(-.02f, .11f, .16f));
                _shield.Put(guard, banner.Lightened(.13f));
            }
        }

        Arm(chest, -1, left, cloth, skin, fight);
        Arm(chest, 1, right, cloth, skin, fight);
    }

    private void Chips(Motion pose)
    {
        float t = pose.ChipAge;
        Color color = pose.Material switch
        {
            GameCue.Stone => new("#cccbc2"), GameCue.Food => new("#e8c55c"), _ => new("#dda86e")
        };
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

    private void Arm(Transform3D chest, int side, Vector3 hand, Color cloth, Color skin, bool fight)
    {
        var shoulder = new Vector3(side * .26f, .28f, -.016f);
        Vector3 elbow = Joint(shoulder, hand, new Vector3(side * .77f, -1, fight ? -.40f : .13f), .379f);
        Segment(chest, shoulder, elbow, .163f, cloth.Darkened(.11f));
        Segment(chest, elbow, hand, .121f, skin.Darkened(.07f));
        _hand.Put(chest * new Transform3D(new Basis(new Vector3(.105f, 0, 0), new Vector3(0, .13f, 0),
            new Vector3(0, 0, .11f)), hand), skin);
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
