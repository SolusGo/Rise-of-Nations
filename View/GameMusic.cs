using Godot;

namespace Sovereign.View;

internal sealed class GameMusic
{
    internal sealed record Track(string Id, string Title, bool Night, bool Forest = false)
    {
        public string Path { get; } = Id == "harbour" ? "res://Audio/campaign-theme.wav" : $"res://Audio/score-{Id}.ogg";
    }

    internal static readonly Track[] Library =
    [
        new("glade", "The Hidden Glade", false, Forest: true),
        new("moss", "Where Fireflies Sleep", true, Forest: true),
        new("pool", "Moonlit Water", true, Forest: true),
        new("clover", "Wind in the Clover", false, Forest: true),
        new("clouds", "Watching Clouds Drift", true, Forest: true),
        new("dandelion", "Dandelion Wishes", false, Forest: true),
        new("kites", "Paper Kites", false, Forest: true),
        new("window", "Rain on My Old Window", true, Forest: true),
        new("home", "The Long Way Home", false, Forest: true),
        new("harbour", "Still Harbour", true),
        new("valley", "The Valley Wakes", false),
        new("market", "Copper and Linen", false),
        new("lanterns", "Lanterns on the Quay", true),
        new("cartographer", "The Cartographer", false),
        new("timber", "Among the Cedars", true),
        new("border", "Distant Watchfires", true),
        new("harvest", "Harvest Tables", false),
        new("stars", "An Atlas of Stars", true)
    ];

    // Persist stable IDs so reordering the library never changes a player's choices.
    internal static string Selection(IEnumerable<Track> tracks) => string.Join(',', tracks.Select(t => t.Id));
    internal static readonly string Forest = Selection(Library.Where(t => t.Forest));
    internal static readonly string Original = Selection(Library.Where(t => !t.Forest));
    internal static readonly string All = Selection(Library);

    private const double Overlap = 4;
    private readonly Random _random = new();
    private int[] _order = [];
    private string? _requested;
    private int _remaining, _current = -1, _queued = -1;
    private AudioStreamPlayer _player = new(), _previous = new();
    private float _volume;
    private double _fade, _duration, _poll;
    private bool _stopped;
    public bool Muted { get; private set; }
    public bool Playing => _player.Playing;
    internal AudioStream? Score => _player.Stream;
    internal string Title => Library[_current].Title;
    internal int Count => _order.Length;
    internal bool Includes(Track track) => _order.Any(i => Library[i] == track);
    internal event Action? Changed;

    public GameMusic(Node root, int level, string? playlist)
    {
        root.AddChild(_player);
        root.AddChild(_previous);
        SetLevel(level);
        SetPlaylist(playlist, false);
    }

    internal void SetPlaylist(string? playlist, bool night)
    {
        if (_stopped || (_current >= 0 && _requested == playlist)) return;
        _requested = playlist;
        var ids = (playlist ?? Forest).Split(',').ToHashSet(StringComparer.Ordinal);
        _order = Enumerable.Range(0, Library.Length).Where(i => ids.Contains(Library[i].Id)).ToArray();
        if (_order.Length == 0)
            _order = Enumerable.Range(0, Library.Length).Where(i => Library[i].Forest).ToArray();

        // Retire a pending request before it can bring back a deselected track.
        ClearQueue();
        _remaining = 0;
        if (_current < 0)
        {
            _current = Draw(night);
            _player.Stream = Load(_current);
            _player.Play();
        }
        else if (!_order.Contains(_current)) Next(night);
        else
        {
            // Count the piece already playing as the first in the new rotation.
            _random.Shuffle(_order.AsSpan());
            int i = Array.IndexOf(_order, _current);
            (_order[i], _order[^1]) = (_order[^1], _order[i]);
            _remaining = _order.Length - 1;
        }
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

    private void ClearQueue()
    {
        if (_queued >= 0) ResourceLoader.LoadThreadedGet(Library[_queued].Path);
        _queued = -1;
    }

    public void Stop()
    {
        _stopped = true;
        ClearQueue();
        Release(_player);
        Release(_previous);
    }
}
