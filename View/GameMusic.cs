using Godot;

namespace Sovereign.View;

internal sealed class GameMusic
{
    private readonly record struct Track(string Title, string Path, bool Night);
    private static readonly Track[] Library =
    [
        new("Still Harbour", "res://Audio/campaign-theme.wav", true),
        new("The Valley Wakes", "res://Audio/score-valley.ogg", false),
        new("Copper and Linen", "res://Audio/score-market.ogg", false),
        new("Lanterns on the Quay", "res://Audio/score-lanterns.ogg", true),
        new("The Cartographer", "res://Audio/score-cartographer.ogg", false),
        new("Among the Cedars", "res://Audio/score-timber.ogg", true),
        new("Distant Watchfires", "res://Audio/score-border.ogg", true),
        new("Harvest Tables", "res://Audio/score-harvest.ogg", false),
        new("An Atlas of Stars", "res://Audio/score-stars.ogg", true)
    ];

    private const double Overlap = 4;
    private readonly Random _random = new();
    private readonly int[] _order = Enumerable.Range(0, Library.Length).ToArray();
    private int _remaining, _current = -1, _queued = -1;
    private AudioStreamPlayer _player = new(), _previous = new();
    private float _volume;
    private double _fade, _duration, _poll;
    private bool _stopped;
    public bool Muted { get; private set; }
    public bool Playing => _player.Playing;
    internal AudioStream? Score => _player.Stream;
    internal string Title => Library[_current].Title;
    internal static int Count => Library.Length;
    internal event Action? Changed;

    public GameMusic(Node root, int level)
    {
        root.AddChild(_player);
        root.AddChild(_previous);
        SetLevel(level);
        _current = Draw(false);
        _player.Stream = Load(_current);
        _player.Play();
    }

    // Shuffle once per cycle. Prefer a fitting time of day without starving
    // any track, even when the player leaves the game paused overnight.
    private int Draw(bool night)
    {
        if (_remaining == 0)
        {
            _random.Shuffle(_order.AsSpan());
            _remaining = _order.Length;
            if (_order[^1] == _current)
                (_order[0], _order[^1]) = (_order[^1], _order[0]);
        }
        int last = --_remaining;
        for (int i = last; i >= 0; i--)
        {
            int id = _order[i];
            if (id == _current || Library[id].Night != night) continue;
            (_order[i], _order[last]) = (_order[last], id);
            break;
        }
        return _order[last];
    }

    private static AudioStream Load(int id)
    {
        var path = Library[id].Path;
        return ResourceLoader.Load<AudioStream>(path)
            ?? throw new InvalidDataException($"Could not open score {path}.");
    }

    // Only the current and incoming streams are needed. Start decoding the
    // next resource early so the transition never depends on a simulation tick.
    internal void Update(double delta, bool night)
    {
        if (_stopped || Muted) return;
        if (_fade > 0)
        {
            _fade = Math.Max(0, _fade - delta);
            if (_fade == 0) Release(_previous);
            ApplyLevels();
            return;
        }
        _poll -= delta;
        if (_poll > 0) return;
        _poll = .1;
        double left = Playing ? _player.Stream.GetLength() - _player.GetPlaybackPosition() : 0;
        if (left > 12) return;
        if (_queued < 0)
        {
            _queued = Draw(night);
            if (ResourceLoader.LoadThreadedRequest(Library[_queued].Path) != Error.Ok)
            {
                Transition(_queued, Load(_queued), Math.Clamp(left, 0, Overlap));
                return;
            }
        }
        if (left > Overlap) return;
        var path = Library[_queued].Path;
        if (ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InProgress) return;
        var song = ResourceLoader.LoadThreadedGet(path) as AudioStream ?? Load(_queued);
        Transition(_queued, song, Math.Max(0, left));
    }

    internal void Next(bool night)
    {
        if (_stopped) return;
        int next = _queued >= 0 ? _queued : Draw(night);
        var song = _queued >= 0 ? ResourceLoader.LoadThreadedGet(Library[next].Path) as AudioStream : null;
        Transition(next, song ?? Load(next), Muted ? 0 : .8);
    }

    private void Transition(int next, AudioStream song, double seconds)
    {
        _queued = -1;
        _current = next;
        _poll = 0;
        (_previous, _player) = (_player, _previous);
        Release(_player);
        _player.Stream = song;
        _duration = _fade = seconds;
        if (seconds == 0) Release(_previous);
        ApplyLevels();
        _player.Play();
        _player.StreamPaused = Muted;
        Changed?.Invoke();
    }

    private void ApplyLevels()
    {
        float angle = _fade > 0 ? (float)(_fade / _duration) * Mathf.Pi * .5f : 0;
        _player.VolumeDb = Muted ? -100 : _volume + Mathf.LinearToDb(Mathf.Max(.0001f, Mathf.Cos(angle)));
        if (_fade > 0) _previous.VolumeDb = Muted ? -100 : _volume + Mathf.LinearToDb(Mathf.Max(.0001f, Mathf.Sin(angle)));
    }

    public void SetLevel(int level)
    {
        _volume = -9 + SoundMix.Db(level);
        ApplyLevels();
    }

    public void Toggle()
    {
        Muted = !Muted;
        ApplyLevels();
        _player.StreamPaused = Muted;
        if (_fade > 0) _previous.StreamPaused = Muted;
    }

    private static void Release(AudioStreamPlayer player)
    {
        player.Stop();
        player.Stream = null;
    }

    public void Stop()
    {
        _stopped = true;
        if (_queued >= 0) ResourceLoader.LoadThreadedGet(Library[_queued].Path);
        _queued = -1;
        Release(_player);
        Release(_previous);
    }
}
