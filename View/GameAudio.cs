using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal enum Reply { Select, Move, Build, Gather, Wood, Stone, Iron, Food, Release, Queue }
internal enum MilitaryReply { Select, Move, Attack, Hold, Patrol, Explore, Defend, Passive }
internal enum BattleCue { Swing, Parry, Shield, Knife, Release, ArrowHit, Armour }

internal sealed class GameAudio
{
    private readonly Dictionary<GameCue, AudioStreamWav> _worldClips;
    private readonly AudioStreamWav _select = Load("select");
    private readonly AudioStreamWav _march = Load("march");
    private readonly AudioStreamPlayer _orders = new() { VolumeDb = -12 };
    private readonly AudioStreamPlayer _voice = new() { VolumeDb = -6 };
    private readonly AudioStreamPlayer _outdoors = new();
    private readonly AudioStreamWav[] _steps = [Load("step-0"), Load("step-1"), Load("step-2")];
    private int _step;
    private ulong _lastStep;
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
    private readonly AudioStreamWav[] _battle = [Load("battle-swing"), Load("battle-parry"), Load("battle-buckler"),
        Load("battle-knife"), Load("battle-loose"), Load("battle-arrow-hit"), Load("battle-mail")];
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
    private readonly Dictionary<GameCue, ulong> _lastPlayed = [];
    private readonly Landscape _land;
    private bool _muted;

    public GameAudio(Node3D world, Landscape land)
    {
        _land = land;
        _worldClips = new()
        {
            [GameCue.Wood] = Load("wood"), [GameCue.Stone] = Load("stone"),
            [GameCue.Food] = Load("food"), [GameCue.Delivery] = Load("delivery"),
            [GameCue.Hammer] = Load("hammer"), [GameCue.Construction] = Load("complete"),
            [GameCue.Infantry] = Load("infantry"), [GameCue.Archer] = Load("archer")
        };
        world.AddChild(_listener);
        _listener.MakeCurrent();
        world.AddChild(_orders);
        world.AddChild(_voice);
        _voice.Finished += () =>
        {
            if (!_muted && _pending is { } next) Speak(next, _pendingPitch);
        };
        var meadow = Load("meadow");
        meadow.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        meadow.LoopEnd = Mathf.RoundToInt((float)meadow.GetLength() * meadow.MixRate);
        _outdoors.Stream = meadow;
        world.AddChild(_outdoors);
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
    }

    public void Follow(StrategyCamera camera)
    {
        _listener.Position = _land.Ground(camera.FocusPoint, 7);
        _listener.Rotation = new Vector3(0, camera.Rotation.Y, 0);
        _outdoors.VolumeDb = -18 - Mathf.Clamp(camera.Size / 15, 0, 9) - (_land.Night ? 11 : 0);
    }

    public void SetMuted(bool muted)
    {
        _muted = muted;
        if (!muted)
        {
            if (!_outdoors.Playing) _outdoors.Play();
            return;
        }
        _outdoors.Stop();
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
        _outdoors.Stream = null;
        foreach (var emitter in _emitters)
            emitter.Stream = null;
    }

    public bool Select() => PlayOrder(_select);
    public bool Acknowledge() => PlayOrder(_march);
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
        if (_muted || origin.DistanceSquaredTo(_listener.Position) > 68 * 68) return;
        ulong now = Time.GetTicksMsec();
        int index = (int)cue;
        if (now - _lastBattle[index] < (cue == BattleCue.Armour ? 370u : 115u)) return;
        var emitter = _emitters.FirstOrDefault(e => !e.Playing);
        if (emitter is null) return;
        _lastBattle[index] = now;
        emitter.Stream = _battle[index];
        emitter.Position = origin;
        emitter.VolumeDb = (cue switch
        {
            BattleCue.Swing => -15, BattleCue.Armour => -14, BattleCue.Release or BattleCue.Knife => -7, _ => -10
        }) - (nation == 0 ? 0 : 3);
        emitter.PitchScale = .94f + (now % 141) * .001f;
        emitter.Play();
    }

    private bool Speak(AudioStreamWav clip, float pitch)
    {
        if (_muted)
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
        if (_muted || position.DistanceSquaredTo(_listener.Position) > 23 * 23) return;
        ulong now = Time.GetTicksMsec();
        if (now - _lastStep < 145) return;
        var emitter = _emitters.FirstOrDefault(e => !e.Playing);
        if (emitter is null) return;
        _lastStep = now;
        emitter.Position = position;
        emitter.VolumeDb = -18;
        emitter.PitchScale = .92f + (_step % 5) * .04f;
        emitter.Stream = _steps[_step++ % _steps.Length];
        emitter.Play();
    }

    private bool PlayOrder(AudioStreamWav clip)
    {
        if (_muted)
            return false;
        _orders.Stream = clip;
        _orders.Play();
        return _orders.Playing;
    }

    public bool Play(GameCue cue, Point position, int nation)
    {
        if (_muted)
            return false;
        Vector3 origin = _land.Ground(position, 0.8f);
        if (origin.DistanceSquaredTo(_listener.Position) > 92 * 92)
            return false;
        ulong now = Time.GetTicksMsec();
        uint delay = cue is GameCue.Infantry or GameCue.Archer ? 95u : 220u;
        if (_lastPlayed.TryGetValue(cue, out ulong last) && now - last < delay)
            return false;
        var emitter = _emitters.FirstOrDefault(e => !e.Playing);
        if (emitter is null)
            return false;
        _lastPlayed[cue] = now;
        int severity = cue is GameCue.Delivery or GameCue.Food ? 4 : 0;
        emitter.Position = origin;
        emitter.VolumeDb = -5 - severity - (nation == 0 ? 0 : 3);
        float pitch = cue switch { GameCue.Wood => .71f, GameCue.Hammer => .84f, _ => 1 };
        emitter.PitchScale = pitch * (.93f + (now % 151) * .001f);
        emitter.Stream = _worldClips[cue];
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
