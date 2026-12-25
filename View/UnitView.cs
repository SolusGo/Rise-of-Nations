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
        public float StrikeAge = 10;
        public float HitAge = 10;
    }

    private sealed class Batch(Node3D root, Mesh mesh)
    {
        private readonly MultiMesh _mesh = Create(root, mesh);
        private const int Stride = 16;
        private float[] _buffer = [];
        private int _used;
        private int _underusedFrames;
        private readonly Dictionary<Color, Color> _linearColors = [];
        public int UploadedBytes => _used == 0 ? 0 : _buffer.Length * sizeof(float);

        private static MultiMesh Create(Node3D root, Mesh mesh)
        {
            var instances = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh
            };
            root.AddChild(new MultiMeshInstance3D { Multimesh = instances, MaterialOverride = Art.VertexPaint() });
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
    private readonly Node3D _root;

    private readonly Dictionary<int, Motion> _motion = [];
    private readonly Simulation _sim;
    private readonly Landscape _land;
    private readonly NationVisuals _nations;
    private readonly Batch _body, _head, _cap, _helmet, _hood, _vest, _belt, _apron, _cloak;
    private readonly Batch _limb, _hand, _boot, _shield, _sword, _knife, _bow, _quiver, _axe, _pick, _hammer, _sickle, _bundle, _timber, _basket;
    private readonly Batch[] _single;
    private static readonly Color Boot = new("#433631"), Trouser = new("#58524a"), String = new("#c8bb9b");
    private static readonly Color[] WorkerCloth = [new("#b9a383"), new("#72847a"), new("#a17e68"), new("#77879a"), new("#c8b78b")];
    private float _time;
    private bool _simplified;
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
        _single = [_body, _head, _cap, _helmet, _hood, _vest, _belt, _apron, _cloak, _shield, _sword, _knife, _bow, _quiver,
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

    public void Strike(CombatStrike strike)
    {
        if (_motion.TryGetValue(strike.Attacker, out var attacker)) attacker.StrikeAge = 0;
        if (_motion.TryGetValue(strike.Defender, out var defender)) defender.HitAge = 0;
    }

    public void RemoveCasualties()
    {
        foreach (int id in _motion.Keys.Where(id => !_sim.State.Citizens.ContainsKey(id)).ToArray())
            _motion.Remove(id);
    }

    public void Render(float dt, int speed, StrategyCamera camera, int detail, bool profile)
    {
        long start = profile ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        EnsureStandards();
        var viewport = camera.GetViewport().GetVisibleRect().Size;
        float reach = camera.Size * Math.Max(1.4f, viewport.X / Math.Max(1, viewport.Y)) + 16;
        float reachSquared = reach * reach;
        var cameraFrame = camera.GlobalTransform;
        float halfHeight = camera.Size * .5f + 7;
        float halfWidth = camera.Size * .5f * viewport.X / Math.Max(1, viewport.Y) + 7;
        float detailDistance = detail switch { 0 => 48, 1 => 88, 2 => 158, _ => float.PositiveInfinity };
        _simplified = camera.Size > detailDistance * (_simplified ? .93f : 1.07f);
        _drawnCitizens.Clear();
        foreach (var citizen in _sim.State.Citizens.Values)
        {
            if (citizen.Embarked == 0 && (citizen.Position - camera.FocusPoint).LengthSquared <= reachSquared &&
                _sim.CanSeeCitizen(_sim.ObservationNation, citizen) &&
                (InView(citizen.Position) || _motion.TryGetValue(citizen.Id, out var pose) && InView(pose.Position)))
                _drawnCitizens.Add(citizen);
            else _motion.Remove(citizen.Id);
        }
        foreach (var batch in _single) batch.Begin();
        _limb.Begin();
        _hand.Begin();
        _boot.Begin();
        Span<int> standards = stackalloc int[_standards.Count];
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
            Figure(citizen, dt, speed, _simplified && citizen.Unit != UnitKind.FlagBearer);
            if (citizen.Unit == UnitKind.FlagBearer)
                DrawStandard(citizen, standards[citizen.Nation]++);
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

    private void DrawStandard(Citizen c, int index)
    {
        var instance = _standards[c.Nation];
        var motion = _motion[c.Id];
        var yaw = new Basis(Vector3.Up, motion.Heading);
        var ground = new Transform3D(yaw, _land.Ground(motion.Position, .025f));
        float wind = Mathf.Sin(_time * 5 + c.Id) * motion.Pace * .07f;
        var basePoint = new Vector3(.43f, .20f, .23f);
        var top = new Vector3(.44f + wind, 3.12f, .24f);
        Segment(ground, basePoint, top, .081f, new Color("#a98455"));
        var cloth = new Basis(Vector3.Up, .15f).Scaled(new Vector3(1.58f, .86f, 1));
        instance.SetInstanceTransform(index, new Transform3D(cloth, ground * (top - new Vector3(0, .46f, 0))));
    }

    private void Figure(Citizen citizen, float dt, int speed, bool simplified)
    {
        if (!_motion.TryGetValue(citizen.Id, out var state))
        {
            state = new Motion(citizen.Position, citizen.Id * 2.399963f);
            _motion.Add(citizen.Id, state);
        }
        Point from = state.Position;
        state.Position = Point.Lerp(from, citizen.Position, 1 - MathF.Exp(-dt * (15 + speed * 2)));
        Point traveled = state.Position - from;
        Point heading = citizen.CombatAim is Point aim && citizen.Activity == Activity.Fighting ? aim - state.Position : traveled;
        if (heading.LengthSquared > 0.00001f)
            state.Heading = Mathf.LerpAngle(state.Heading, MathF.Atan2(heading.X, heading.Y), Ease(dt, 15));

        float speedInWorld = traveled.Length / Math.Max(dt, 0.0001f);
        bool labor = citizen.Activity is Activity.Gathering or Activity.Building;
        if (speed > 0)
        {
            state.Pace = Mathf.Lerp(state.Pace, Mathf.Clamp(speedInWorld / 4.5f, 0, 1), Ease(dt, 12));
            state.Work = Mathf.Lerp(state.Work, labor ? 1 : 0, Ease(dt, 12));
            float stride = citizen.Unit == UnitKind.Scout ? 2.35f : 2.52f;
            state.Stride = (state.Stride + traveled.Length * Mathf.Tau / stride) % Mathf.Tau;
            state.StrikeAge += dt;
            state.HitAge += dt;
        }
        float cycle = _time * (citizen.Activity == Activity.Building ? 7.6f : 5.8f) + citizen.Id * .91f;
        float swing = (.5f - .5f * Mathf.Cos(cycle)) * state.Work;
        float recoil = Attack(state.StrikeAge);
        float hit = state.HitAge < .24f ? Mathf.Sin(state.HitAge / .24f * Mathf.Pi) : 0;
        float stature = (citizen.Adult ? 1 : .72f) * (.94f + citizen.Id % 9 * .013f);
        float breath = .014f * Mathf.Sin(_time * 2.15f + citizen.Id * .67f);
        float bob = breath + (.022f - Mathf.Cos(state.Stride * 2) * .037f) * state.Pace;
        bool scout = citizen.Unit == UnitKind.Scout;
        var yaw = new Basis(Vector3.Up, state.Heading);
        Vector3 ground = _land.Ground(state.Position, .025f);
        var root = new Transform3D(yaw.Scaled(Vector3.One * stature), ground);
        float lean = state.Pace * (scout ? .23f : .13f) + swing * .30f - hit * .20f + recoil * .10f;
        var chest = root * new Transform3D(Basis.FromEuler(new Vector3(lean, Mathf.Sin(state.Stride) * state.Pace * .12f,
            -Mathf.Sin(state.Stride) * state.Pace * .045f + hit * .12f)), new Vector3(0, 1.03f + bob, 0));

        Color banner = _nations.Color(citizen.Nation);
        Color cloth = citizen.Unit is null ? banner.Lerp(WorkerCloth[citizen.Id % WorkerCloth.Length], .35f + citizen.Id % 3 * .11f)
            : banner.Lerp(new Color("#3b4650"), .22f + citizen.Id % 5 * .09f);
        Color skin = new Color("#e7c39c").Lerp(new Color("#8c593c"), citizen.Id % 7 / 8f);
        _body.Put(chest, cloth);
        if (simplified)
        {
            _head.Put(chest * Offset(0, .59f, .015f), skin);
            var strideOffset = Mathf.Sin(state.Stride) * state.Pace * .24f;
            _limb.Put(root * new Transform3D(Basis.Identity.Scaled(new Vector3(.22f, .88f, .23f)),
                new Vector3(-.14f, .47f, strideOffset)), Trouser);
            _limb.Put(root * new Transform3D(Basis.Identity.Scaled(new Vector3(.22f, .88f, .23f)),
                new Vector3(.14f, .47f, -strideOffset)), Trouser);
            if (citizen.Unit == UnitKind.Infantry) _shield.Put(chest * Offset(-.37f, -.28f, .1f), banner);
            else if (citizen.Unit == UnitKind.Archer) _quiver.Put(chest * Offset(.18f, -.035f, -.26f), Colors.White);
            return;
        }
        _belt.Put(chest * Offset(0, -.25f, 0), Colors.White);
        var head = chest * new Transform3D(Basis.FromEuler(new Vector3(-lean * .31f, Mathf.Sin(_time + citizen.Id) * .06f, 0)),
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
            float flutter = Mathf.Sin(_time * 5 + citizen.Id) * state.Pace * .10f;
            _cloak.Put(chest * new Transform3D(new Basis(Vector3.Right, -state.Pace * .17f + flutter), new Vector3(0, .05f, -.02f)),
                scout ? banner.Darkened(.32f) : cloth.Darkened(.28f));
            if (citizen.Unit == UnitKind.Archer)
                _quiver.Put(chest * new Transform3D(new Basis(Vector3.Forward, -.25f), new Vector3(.18f, -.035f, -.26f)), Colors.White);
        }
        else
        {
            if (citizen.Adult && citizen.Id % 4 != 1)
                _cap.Put(head * Offset(0, .16f, 0), cloth.Lerp(new Color("#82684e"), .57f));
            if (labor || citizen.Cargo > 0)
                _apron.Put(chest, Colors.White);
        }

        for (int side = -1; side <= 1; side += 2)
            Leg(root, yaw, ground, stature, side, state, bob, scout);
        Arms(citizen, chest, state, swing, recoil, cloth, skin, banner, labor);
    }

    private void Leg(Transform3D root, Basis yaw, Vector3 ground, float stature, int side, Motion pose, float bob, bool scout)
    {
        float phase = pose.Stride + (side == 1 ? Mathf.Pi : 0);
        float lift = Math.Max(0, Mathf.Sin(phase));
        float z = Mathf.Cos(phase) * pose.Pace * (scout ? .34f : .29f);
        float x = side * .137f;
        Vector3 footGround = ground + yaw * new Vector3(x * stature, 0, z * stature);
        float slope = Mathf.Clamp((_sim.Terrain.Height(new Point(footGround.X, footGround.Z)) - ground.Y + .025f) / stature, -.15f, .15f);
        var ankle = new Vector3(x, .112f + slope + lift * pose.Pace * (scout ? .24f : .165f), z);
        var hip = new Vector3(side * .13f, .88f + bob, -.026f);
        Vector3 knee = Joint(hip, ankle, new Vector3(side * .08f, 0, 1), .42f);
        Segment(root, hip, knee, .196f, Trouser);
        Segment(root, knee, ankle, .158f, Boot.Lightened(.08f));
        _boot.Put(root * new Transform3D(new Basis(Vector3.Right, -lift * pose.Pace * .25f)
            .Scaled(new Vector3(.165f, .145f, .29f)), ankle + new Vector3(0, -.033f, .048f)), Boot);
    }

    private void Arms(Citizen citizen, Transform3D chest, Motion pose, float swing, float recoil, Color cloth,
        Color skin, Color banner, bool labor)
    {
        float stride = Mathf.Sin(pose.Stride) * pose.Pace;
        Vector3 left = new(-.34f, -.40f, stride * .29f);
        Vector3 right = new(.34f, -.40f, -stride * .29f);
        bool carrying = citizen.Cargo > 0 && !labor && citizen.Unit is null;
        bool fight = citizen.Activity == Activity.Fighting;
        if (carrying)
        {
            left = new(-.27f, -.22f, .36f);
            right = new(.27f, -.22f, .36f);
            Batch load = citizen.CargoKind switch { Resource.Wood => _timber, Resource.Food => _basket, _ => _bundle };
            load.Put(chest * Offset(0, -.17f, .42f), Colors.White);
        }
        else if (labor)
        {
            left = new(-.12f + swing * .23f, -.20f + swing * .45f, .42f - swing * .18f);
            right = new(.25f + swing * .13f, -.18f + swing * .64f, .52f - swing * .39f);
            Batch tool = citizen.Activity == Activity.Building ? _hammer :
                (citizen.GatherTarget?.Resource ?? ProductAt(citizen.Workplace)) switch
                {
                    Resource.Wood => _axe, Resource.Food => _sickle, _ => _pick
                };
            tool.Put(chest * new Transform3D(Basis.FromEuler(new Vector3(.90f - swing * 1.86f, .20f, -.37f)), right), Colors.White);
        }
        else if (citizen.Unit == UnitKind.Archer)
        {
            float draw = fight ? Mathf.Clamp((pose.StrikeAge - .13f) / .47f, 0, 1) : 0;
            left = fight ? new(-.21f, .22f - recoil * .06f, .70f) : left + new Vector3(0, .15f, .12f);
            right = fight ? new(.18f, .27f, .61f - draw * .44f) : right;
            var bow = chest * new Transform3D(new Basis(Vector3.Forward, fight ? -.08f : -.49f - stride * .20f), left);
            _bow.Put(bow, Colors.White);
            Vector3 top = new(0, .61f, -.05f), bottom = new(0, -.61f, -.05f), nock = new(0, 0, -.05f - draw * .35f);
            Segment(bow, top, nock, .015f, String);
            Segment(bow, nock, bottom, .015f, String);
        }
        else if (citizen.Unit == UnitKind.FlagBearer)
        {
            right = new(.43f, -.06f, .24f);
        }
        else if (citizen.Unit is UnitKind.Infantry or UnitKind.Scout)
        {
            bool infantry = citizen.Unit == UnitKind.Infantry;
            if (fight)
            {
                float prepare = pose.StrikeAge > .42f ? Mathf.Clamp(1 - (citizen.NextAttack - _sim.Time) / .29f, 0, 1) : 0;
                left = new(-.43f + recoil * .12f, -.05f + prepare * .10f, .37f);
                right = new(.44f - recoil * .22f, .28f - recoil * .29f + prepare * .12f, .22f + recoil * .41f - prepare * .24f);
            }
            else
                right += new Vector3(.03f, .06f, .06f);
            float rotation = fight ? -.65f + recoil * 2.15f : .25f + stride * .37f;
            var blade = chest * new Transform3D(Basis.FromEuler(new Vector3(rotation, -.21f, fight ? -.83f : -.14f)), right);
            (infantry ? _sword : _knife).Put(blade, Colors.White);
            if (infantry)
            {
                var guard = chest * new Transform3D(new Basis(Vector3.Up, -.31f) * new Basis(Vector3.Right, fight ? -.05f : .13f),
                    left + new Vector3(-.02f, .11f, .16f));
                _shield.Put(guard, banner.Lightened(.13f));
            }
        }

        Arm(chest, -1, left, cloth, skin, fight);
        Arm(chest, 1, right, cloth, skin, fight);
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

    private static float Attack(float age) => age < .42f ? Mathf.Sin(Mathf.Pi * age / .42f) : 0;
    private static float Ease(float dt, float responsiveness) => 1 - MathF.Exp(-dt * responsiveness);
    private static Transform3D Offset(float x, float y, float z) => new(Basis.Identity, new Vector3(x, y, z));
}
