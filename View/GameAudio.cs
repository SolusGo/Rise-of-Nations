using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal enum Reply { Select, Move, Build, Gather, Wood, Stone, Iron, Food, Release, Queue }
internal enum MilitaryReply { Select, Move, Attack, Hold, Patrol, Explore, Defend, Passive }
internal enum BattleCue { Swing, Parry, Shield, Knife, Release, ArrowHit, Armour }

internal enum SurveyCue { Open, Pin, Save, Cancel, Place }

internal sealed class GameAudio
{
    // Each action rotates independently, without consuming any campaign random numbers.
    private sealed class Takes(params string[] names)
    {
        private readonly AudioStreamWav[] _clips = Array.ConvertAll(names, Load);
        private int _index;
        public AudioStreamWav Next()
        {
            var clip = _clips[_index];
            _index = (_index + 1) % _clips.Length;
            return clip;
        }
    }

    private readonly Dictionary<GameCue, Takes> _worldClips = new()
    {
        [GameCue.Wood] = new("wood-split", "wood-chunk", "wood"),
        [GameCue.Stone] = new("stone-break", "stone"),
        [GameCue.Food] = new("harvest-cut", "harvest-lift", "food"),
        [GameCue.Delivery] = new("unload", "delivery"),
        [GameCue.Hammer] = new("hammer-frame", "hammer"),
        [GameCue.Construction] = new("dedication"),
        [GameCue.Discovery] = new("map-pin"), [GameCue.NewAge] = new("dedication"),
        [GameCue.Launch] = new("placement"),
        [GameCue.Infantry] = new("infantry"), [GameCue.Archer] = new("archer")
    };
    private readonly Takes _iron = new("iron-chip");
    private readonly AudioStreamWav _select = Load("select");
    private readonly AudioStreamWav _march = Load("march");
    private readonly AudioStreamWav[] _survey = [Load("map-open"), Load("map-pin"), Load("seal"), Load("map-cancel"), Load("placement")];
    private readonly AudioStreamPlayer _orders = new();
    private readonly AudioStreamPlayer _voice = new();
    private readonly AudioStreamPlayer[] _beds = new AudioStreamPlayer[4];
    private readonly float[] _gain = new float[4], _target = new float[4];
    private float _untilSample, _duck;
    private readonly Takes _paved = new("pave-step-0", "pave-step-1", "pave-step-2", "pave-step-3");
    private readonly Takes _field = new("field-step-0", "field-step-1", "field-step-2", "field-step-3");
    private ulong _lastStep, _lastPlacement;
    private AudioStreamWav? _pending;
    private float _pendingPitch;
    private readonly Dictionary<(bool, Reply), int> _rotation = [];
    private static readonly string[][] Calls =
    [
        ["ready", "select", "orders"], ["move", "march", "go"], ["attack", "charge", "rally"],
        ["hold", "stand"], ["patrol", "explore"], ["explore"], ["defend"], ["passive"]
    ];
    private readonly Dictionary<(UnitKind, MilitaryReply), int> _militaryRotation = [];
    private static readonly string[] Regiments = ["infantry", "archer", "scout", "standard"];
    private readonly Takes[] _battle =
    [
        new("sabre", "battle-swing"), new("blade-ring", "blade-bind", "battle-parry"),
        new("guard-hit", "battle-buckler"), new("quick-cut", "battle-knife"),
        new("bow-snap", "battle-loose"), new("shaft-hit", "battle-arrow-hit"), new("mail-turn", "battle-mail")
    ];
    private readonly ulong[] _lastBattle = new ulong[Enum.GetValues<BattleCue>().Length];
    private static readonly string[][] Lark =
    [
        ["hello", "hand", "help"], ["move", "follow", "gladly"], ["build", "hammer"],
        ["gather", "gladly"], ["wood", "gather"], ["stone", "gladly"], ["iron", "gather"],
        ["food", "gladly"], ["return", "gladly"], ["queue"]
    ];
    private static readonly string[][] Reed =
    [
        ["help"], ["move", "return"], ["build", "hammer"], ["gather"], ["wood", "gather"],
        ["stone", "gather"], ["iron", "gather"], ["food", "gather"], ["return"], ["queue"]
    ];
    private readonly Dictionary<string, AudioStreamWav> _voices = new();
    private readonly AudioListener3D _listener = new();
    private readonly AudioStreamPlayer3D[] _emitters;
    private readonly Dictionary<Takes, ulong> _lastPlayed = [];
    private readonly Landscape _land;
    private readonly Simulation _sim;
    private SoundMix _levels;
    private bool _muted;
    private bool EffectsOff => _muted || _levels.Effects == 0;

    public GameAudio(Node3D world, Landscape land, Simulation sim, SoundMix levels)
    {
        _land = land;
        _sim = sim;
        world.AddChild(_listener);
        _listener.MakeCurrent();
        world.AddChild(_orders);
        world.AddChild(_voice);
        _voice.Finished += () =>
        {
            if (!_muted && _pending is { } next) Speak(next, _pendingPitch);
        };
        string[] scenery = ["meadow", "evening", "harbour-water", "village-yard"];
        for (int i = 0; i < scenery.Length; i++)
        {
            var bed = Load(scenery[i]);
            bed.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            bed.LoopEnd = Mathf.RoundToInt((float)bed.GetLength() * bed.MixRate);
            _beds[i] = new AudioStreamPlayer { Stream = bed, VolumeDb = -80 };
            world.AddChild(_beds[i]);
        }
        foreach (string role in Regiments)
            foreach (string line in Calls.SelectMany(pool => pool).Distinct())
                _voices.Add(role + "-" + line, Load(role + "-" + line));
        foreach (string line in Lark.SelectMany(pool => pool).Distinct())
            _voices.Add("lark-" + line, Load("lark-" + line));
        foreach (string line in Reed.SelectMany(pool => pool).Distinct())
            _voices.Add("reed-" + line, Load("reed-" + line));
        _emitters = new AudioStreamPlayer3D[12];
        for (int i = 0; i < _emitters.Length; i++)
        {
            var player = new AudioStreamPlayer3D { UnitSize = 16, MaxDistance = 92, PanningStrength = 0.7f };
            world.AddChild(player);
            _emitters[i] = player;
        }
        SetLevels(levels);
    }

    public void SetLevels(SoundMix mix)
    {
        if (mix.Effects != _levels.Effects)
        {
            _orders.VolumeDb = -12 + SoundMix.Db(mix.Effects);
            foreach (var player in _emitters)
                if (mix.Effects == 0) player.Stop();
                else if (player.Playing) player.VolumeDb += SoundMix.Db(mix.Effects) - SoundMix.Db(_levels.Effects);
            if (mix.Effects == 0) _orders.Stop();
        }
        _voice.VolumeDb = -6 + SoundMix.Db(mix.Voices);
        if (mix.Voices == 0)
        {
            _pending = null;
            _voice.Stop();
        }
        _levels = mix;
    }

    private void SampleScenery(Point focus)
    {
        // Sample a ring around the focus. Don't reveal unscouted coast or enemy settlements.
        float water = 0, town = 0;
        int observer = _sim.ObservationNation;
        for (int i = 0; i < 9; i++)
        {
            float angle = i * Mathf.Pi / 4;
            var point = i == 8 ? focus : focus + new Point(MathF.Sin(angle) * 14, MathF.Cos(angle) * 14);
            if (_land.Terrain.Height(point) <= .08f && _sim.VisibilityAt(observer, point) != Sight.Unexplored)
                water += i == 8 ? .45f : .15f;
        }
        water = Math.Min(1, water);
        foreach (var site in _sim.State.Buildings.Values)
        {
            float range = (site.Position - focus).LengthSquared;
            if (range >= 900 || !site.Complete || site.Health <= 0 ||
                site.Kind is BuildingKind.Road or BuildingKind.Wall or BuildingKind.Gate or BuildingKind.Farm ||
                !_sim.CanSeeBuilding(observer, site)) continue;
            town += (1 - range / 900) * (site.Kind == BuildingKind.TownHall ? .56f : .26f);
            if (town >= 1) { town = 1; break; }
        }
        _target[0] = _land.Night ? 0 : 1 - water * .77f - town * .2f;
        _target[1] = _land.Night ? 1 - water * .8f : 0;
        _target[2] = water;
        _target[3] = _land.Night ? 0 : town;
    }

    public void Follow(StrategyCamera camera, float dt = 0)
    {
        _listener.Position = _land.Ground(camera.FocusPoint, 7);
        _listener.Rotation = new Vector3(0, camera.Rotation.Y, 0);
        if (_muted || dt <= 0) return;
        _untilSample -= dt;
        if (_untilSample <= 0)
        {
            SampleScenery(camera.FocusPoint);
            _untilSample = .38f;
        }
        bool speaking = _voice.Playing;
        _duck = Mathf.MoveToward(_duck, speaking ? 5 : 0, dt * (speaking ? 42 : 9));
        float volume = -15 - Mathf.Clamp(camera.Size / 16, 0, 9) - _duck + SoundMix.Db(_levels.Ambience);
        float blend = 1 - MathF.Exp(-dt * 2.6f);
        for (int i = 0; i < _beds.Length; i++)
        {
            _gain[i] = Mathf.Lerp(_gain[i], _target[i], blend);
            _beds[i].VolumeDb = volume + Mathf.LinearToDb(Math.Max(.0001f, _gain[i]));
        }
    }

    public void SetMuted(bool muted)
    {
        _muted = muted;
        if (!muted)
        {
            foreach (var bed in _beds)
                if (!bed.Playing) bed.Play();
            _untilSample = 0;
            return;
        }
        foreach (var bed in _beds) bed.Stop();
        _pending = null;
        _orders.Stop();
        _voice.Stop();
        foreach (var emitter in _emitters)
            emitter.Stop();
    }

    public void Stop()
    {
        SetMuted(true);
        _orders.Stream = null;
        _voice.Stream = null;
        foreach (var bed in _beds) bed.Stream = null;
        foreach (var emitter in _emitters)
            emitter.Stream = null;
    }

    public bool Select() => PlayOrder(_select);
    public bool Acknowledge() => PlayOrder(_march);
    public bool Survey(SurveyCue cue)
    {
        if (cue == SurveyCue.Place)
        {
            ulong now = Time.GetTicksMsec();
            if (_lastPlacement != 0 && now - _lastPlacement < 135) return false;
            _lastPlacement = now;
        }
        return PlayOrder(_survey[(int)cue]);
    }

    public bool CitizenReply(int id, Reply action)
    {
        if (_muted) return false;
        // A citizen keeps the same voice across selections and save loads.
        bool reed = id % 3 == 0;
        var pool = (reed ? Reed : Lark)[(int)action];
        int index = _rotation.GetValueOrDefault((reed, action));
        _rotation[(reed, action)] = (index + 1) % pool.Length;
        return Speak(_voices[(reed ? "reed-" : "lark-") + pool[index]], (reed ? 1.10f : 1f) + (id % 5 - 2) * .014f);
    }

    public bool SoldierReply(UnitKind kind, MilitaryReply action)
    {
        if (_muted) return false;
        var pool = Calls[(int)action];
        int index = _militaryRotation.GetValueOrDefault((kind, action));
        _militaryRotation[(kind, action)] = (index + 1) % pool.Length;
        return Speak(_voices[Regiments[(int)kind] + "-" + pool[index]], 1.04f);
    }

    public void Battle(BattleCue cue, Vector3 origin, int nation)
    {
        if (EffectsOff || origin.DistanceSquaredTo(_listener.Position) > 68 * 68) return;
        ulong now = Time.GetTicksMsec();
        int index = (int)cue;
        if (now - _lastBattle[index] < (cue == BattleCue.Armour ? 370u : 115u)) return;
        var emitter = _emitters.FirstOrDefault(e => !e.Playing);
        if (emitter is null) return;
        _lastBattle[index] = now;
        emitter.Stream = _battle[index].Next();
        emitter.Position = origin;
        emitter.VolumeDb = (cue switch
        {
            BattleCue.Swing => -15, BattleCue.Armour => -14, BattleCue.Release or BattleCue.Knife => -7, _ => -10
        }) - (nation == _sim.ObservationNation ? 0 : 3) + SoundMix.Db(_levels.Effects);
        emitter.PitchScale = .94f + (now % 141) * .001f;
        emitter.Play();
    }

    private bool Speak(AudioStreamWav clip, float pitch)
    {
        if (_muted || _levels.Voices == 0)
            return false;
        // Keep only the newest command while a short reply finishes.
        if (_voice.Playing)
        {
            _pending = _voice.Stream == clip ? null : clip;
            _pendingPitch = pitch;
            return true;
        }
        _pending = null;
        _voice.Stream = clip;
        _voice.PitchScale = pitch;
        _voice.Play();
        return _voice.Playing;
    }

    public void Footfall(Vector3 position)
    {
        if (EffectsOff || position.DistanceSquaredTo(_listener.Position) > 23 * 23) return;
        ulong now = Time.GetTicksMsec();
        if (now - _lastStep < 145) return;
        var emitter = _emitters.FirstOrDefault(e => !e.Playing);
        if (emitter is null) return;
        _lastStep = now;
        emitter.Position = position;
        emitter.VolumeDb = -16 + SoundMix.Db(_levels.Effects);
        emitter.PitchScale = .95f + (now % 107) * .001f;
        bool paved = _land.RoadLift(new Point(position.X, position.Z)) > .08f;
        emitter.Stream = (paved ? _paved : _field).Next();
        emitter.Play();
    }

    private bool PlayOrder(AudioStreamWav clip)
    {
        if (EffectsOff)
            return false;
        _orders.Stream = clip;
        _orders.Play();
        return _orders.Playing;
    }

    public bool Play(GameCue cue, Point position, int nation, bool iron = false)
    {
        if (EffectsOff) return false;
        Vector3 origin = _land.Ground(position, 0.8f);
        if (origin.DistanceSquaredTo(_listener.Position) > 92 * 92) return false;
        ulong now = Time.GetTicksMsec();
        var takes = iron && cue == GameCue.Stone ? _iron : _worldClips[cue];
        uint delay = cue switch { GameCue.Infantry or GameCue.Archer => 95u, GameCue.Construction or GameCue.NewAge or GameCue.Discovery or GameCue.Launch => 1500u, _ => 220u };
        if (_lastPlayed.TryGetValue(takes, out ulong last) && now - last < delay) return false;
        var emitter = _emitters.FirstOrDefault(e => !e.Playing);
        if (emitter is null) return false;
        _lastPlayed[takes] = now;
        float gain = cue switch
        {
            GameCue.Construction or GameCue.NewAge => -14, GameCue.Discovery or GameCue.Launch => -11, GameCue.Delivery or GameCue.Food => -10, _ => -7
        };
        emitter.Position = origin;
        emitter.VolumeDb = gain - (nation == _sim.ObservationNation ? 0 : 3) + SoundMix.Db(_levels.Effects);
        emitter.PitchScale = .94f + (now % 121) * .001f;
        emitter.Stream = takes.Next();
        emitter.Play();
        return emitter.Playing;
    }

    internal static AudioStreamWav Load(string name)
    {
        string path = $"res://Audio/{name}.wav";
        var clip = Godot.FileAccess.FileExists(path) ? AudioStreamWav.LoadFromFile(path) : ResourceLoader.Load<AudioStreamWav>(path);
        return clip ?? throw new InvalidDataException($"Required sound {path} could not be opened.");
    }
}
