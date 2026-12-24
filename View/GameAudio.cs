using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class GameAudio
{
    private readonly Dictionary<GameCue, AudioStreamWav> _worldClips;
    private readonly AudioStreamWav _select = Load("select");
    private readonly AudioStreamWav _march = Load("march");
    private readonly AudioStreamPlayer _orders = new() { VolumeDb = -7 };
    private readonly AudioStreamPlayer _voice = new() { VolumeDb = -6 };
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
        foreach (string name in new[] { "worker-select", "worker-move", "worker-gather", "worker-build",
            "soldier-select", "soldier-move", "soldier-attack", "soldier-hold" })
            _voices.Add(name, Load(name));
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
    }

    public void SetMuted(bool muted)
    {
        _muted = muted;
        if (!muted)
            return;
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
        foreach (var emitter in _emitters)
            emitter.Stream = null;
    }

    public bool Select() => PlayOrder(_select);
    public bool Acknowledge() => PlayOrder(_march);
    public bool Voice(string name)
    {
        if (_muted || _voice.Playing && _voice.Stream == _voices[name])
            return false;
        _voice.Stream = _voices[name];
        _voice.Play();
        return _voice.Playing;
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
        emitter.PitchScale = 0.91f + (Math.Abs(position.X + position.Y) % 17) / 94f;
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
