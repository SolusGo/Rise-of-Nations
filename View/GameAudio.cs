using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal enum Reply { Select, Move, Build, Gather, Wood, Stone, Iron, Food, Release, Queue }
internal enum MilitaryReply { Select, Move, Attack, Hold, Patrol, Explore, Defend, Passive }
internal enum BattleCue { Swing, Parry, Shield, Knife, Release, ArrowHit, Armour, Rifle, Cannon, Bolt, Pierce, Sling, Banner }

internal enum SurveyCue { Open, Pin, Save, Cancel, Place }

internal sealed class GameAudio
{
    // Each action rotates independently, without consuming any campaign random numbers.
    private sealed class Takes(params string[] names)
    {
        private readonly AudioStreamWav[] _clips = Array.ConvertAll(names, name =>
            name.StartsWith("wild:", StringComparison.Ordinal) ? WildAudio.Make(name[5..]) : Load(name));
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
        [GameCue.Wood] = new("wood-split", "field-chip", "wood-chunk", "wood"),
        [GameCue.Stone] = new("stone-break", "stone"),
        [GameCue.Food] = new("harvest-cut", "harvest-lift", "food"),
        [GameCue.Delivery] = new("field-crate", "unload", "delivery"),
        [GameCue.Hammer] = new("hammer-frame", "hammer"),
        [GameCue.Construction] = new("dedication"),
        [GameCue.Discovery] = new("field-journal"), [GameCue.NewAge] = new("field-age-bell"),
        [GameCue.Launch] = new("field-ascent"),
        [GameCue.WildBow] = new("bow-snap"), [GameCue.Hooves] = new("field-step-0","field-step-3"),
        [GameCue.Songbird] = new("wild:bird"), [GameCue.Splash] = new("wild:splash"), [GameCue.Howl] = new("wild:wolf"),
        [GameCue.Waterfowl] = new("wild:duck"), [GameCue.Lowing] = new("wild:cow"), [GameCue.Bleat] = new("wild:sheep"),
        [GameCue.Growl] = new("wild:growl"), [GameCue.BeeHum] = new("wild:bees"), [GameCue.Whinny] = new("wild:horse"),
        [GameCue.WildSpear] = new("wild:spear"), [GameCue.WildRifle] = new("wild:rifle"),
        [GameCue.WildDress] = new("wild:knife"), [GameCue.WildForage] = new("wild:leaves"),
        [GameCue.WildNet] = new("wild:net"), [GameCue.WildTrap] = new("wild:trap"),
        [GameCue.HenCluck] = new("wild:hen"), [GameCue.GooseHonk] = new("wild:goose"),
        [GameCue.DogBark] = new("wild:dog"), [GameCue.PigGrunt] = new("wild:pig"),
        [GameCue.GoatCall] = new("wild:goat"), [GameCue.DonkeyBray] = new("wild:donkey"),
        [GameCue.CamelGrumble] = new("wild:camel"), [GameCue.LlamaHum] = new("wild:llama"),
        [GameCue.AlpacaChirp] = new("wild:alpaca"), [GameCue.StagCall] = new("wild:stag"),
        [GameCue.ElephantTrumpet] = new("wild:trumpet"), [GameCue.LionRoar] = new("wild:lion"),
        [GameCue.FoxYelp] = new("wild:fox"), [GameCue.BuffaloSnort] = new("wild:buffalo"),
        [GameCue.ReindeerClick] = new("wild:reindeer"), [GameCue.TigerChuff] = new("wild:tiger"),
        [GameCue.OarStroke] = new("wild:oars"), [GameCue.TrawlerMotor] = new("wild:trawler"),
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
    internal CommandOptions Controls { get; set; } = new();
    private int _voiceChannel=100, _pendingLevel=100;
    private ulong _lastOrder;
    private AudioStreamWav? _lastOrderClip;
    private readonly Dictionary<(int, Reply), int> _rotation = [];
    private static readonly string[][] Calls =
    [
        ["ready", "select", "orders"], ["move", "march", "go"], ["attack", "charge", "rally"],
        ["hold", "stand"], ["patrol", "explore"], ["explore"], ["defend"], ["passive"]
    ];
    private readonly Dictionary<(UnitKind, MilitaryReply, int), int> _militaryRotation = [];
    private static readonly int[][] Willow = [[0,1],[2,3],[4,5],[13,6],[7],[8],[9],[10],[11],[12]];
    private static readonly int[][] Company = [[0,1],[2,3],[4,5],[6,7],[8],[9],[10],[11]];
    private static readonly int[] BannerAnswer = [0,1,2,3,4,-1,5,-1];
    private readonly Dictionary<string,AudioStreamWav[]> _lines = new();
    private static readonly string[] Regiments = ["infantry", "archer", "scout", "standard"];
    private readonly Takes[] _battle =
    [
        new("sabre", "battle-swing"), new("field-clash", "blade-ring", "blade-bind", "battle-parry"),
        new("guard-hit", "battle-buckler"), new("quick-cut", "battle-knife"),
        new("bow-snap", "battle-loose"), new("shaft-hit", "battle-arrow-hit"), new("mail-turn", "battle-mail"),
        new("field-rifle"), new("field-cannon"), new("field-bolt"), new("field-pierce"), new("field-clatter"), new("field-flag")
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
    private readonly HashSet<AudioStreamPlayer3D> _animalEmitters = [];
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
            if (!_muted && _pending is { } next) { _voiceChannel=_pendingLevel; Speak(next, _pendingPitch); }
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
        foreach (var (role, count) in new[] {("willow",14),("infantry",13),("archer",16),("scout",12),("standard",6)})
            _lines[role] = Enumerable.Range(0,count)
                .Select(i=>Load($"field-{role}-{i:00}")).ToArray();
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
            if (mix.Effects == 0) _orders.Stop();
        }
        if (mix.Effects != _levels.Effects || mix.Ambience != _levels.Ambience)
            foreach (var player in _emitters)
            {
                if (!player.Playing) continue;
                bool animal = _animalEmitters.Contains(player);
                int old = animal ? _levels.Ambience : _levels.Effects;
                int level = animal ? mix.Ambience : mix.Effects;
                if (level == 0) player.Stop();
                else player.VolumeDb += SoundMix.Db(level)-SoundMix.Db(old);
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
        _voiceChannel=Controls.WorkerVoice;
        // A citizen keeps the same voice across selections and save loads.
        int voice = id % 3;
        int index = _rotation.GetValueOrDefault((voice, action));
        _rotation[(voice, action)] = index + 1;
        if (voice == 2)
        {
            var options = Willow[(int)action];
            return Speak(_lines["willow"][options[index % options.Length]], .985f + (id % 5 - 2) * .011f);
        }
        var pool = (voice==0 ? Reed : Lark)[(int)action];
        return Speak(_voices[(voice==0 ? "reed-" : "lark-") + pool[index % pool.Length]], (voice==0 ? 1.10f : 1f) + (id % 5 - 2) * .014f);
    }

    public bool SoldierReply(UnitKind kind, MilitaryReply action, Citizen? speaker = null)
    {
        _voiceChannel=Controls.ArmyVoice;
        if (_muted) return false;
        if (Simulation.IsLevy(kind))
        {
            // Use existing, weapon-neutral responses. Don't ask slingers for bows
            // or have a spearman announce that he's a swordsman.
            var keyForLevy=(kind,action,0);
            int turn=_militaryRotation.GetValueOrDefault(keyForLevy);
            _militaryRotation[keyForLevy]=turn+1;
            var (voice,pitch)=kind switch
            {
                UnitKind.Slinger => ("archer",1.045f),
                UnitKind.Clubman => ("scout",.93f),
                UnitKind.Spearman => ("infantry",.96f),
                _ => ("infantry",1.055f)
            };
            if (action==MilitaryReply.Select && voice=="infantry")
                return turn%2==0 ? Speak(_lines[voice][1],pitch)
                    : Speak(_voices[kind==UnitKind.Militia ? "infantry-select" : "infantry-orders"],pitch);
            var choices=Company[(int)action];
            return Speak(_lines[voice][choices[turn%choices.Length]],pitch);
        }
        string role=Regiments[(int)kind];
        int weapon = kind != UnitKind.Archer ? 0 : speaker?.Kit?.Equipped switch
        {
            "field-cannons" or "industrial-artillery" => 3, "counterweights" => 4,
            null or "" => 1, _ => 2
        };
        var key=(kind,action,weapon);
        int index=_militaryRotation.GetValueOrDefault(key);
        _militaryRotation[key]=index+1;
        if (kind==UnitKind.FlagBearer)
        {
            int signal=BannerAnswer[(int)action];
            if(signal>=0 && index%3==0)return Speak(_lines[role][signal],1);
            if(signal>=0)index-=1+index/3;
        }
        else
        {
            // A marksman with later equipment must never call for bows or arrows.
            var takes=Company[(int)action];
            int interval = 0, special = -1;
            if (kind==UnitKind.Archer && action==MilitaryReply.Attack && weapon!=4)
                (interval,special)=(3,11+weapon);
            else if (kind==UnitKind.Archer && action==MilitaryReply.Select && weapon==1)
                (interval,special)=(4,15);
            else if (kind==UnitKind.Infantry && action==MilitaryReply.Attack)
                (interval,special)=(5,12);
            else if (kind!=UnitKind.Scout && action==MilitaryReply.Patrol)
                (interval,special)=(4,9);
            if (special>=0)
            {
                if (index%interval==0) return Speak(_lines[role][special],1);
                // The interleaved cue doesn't consume a take from the regular pool.
                index-=1+index/interval;
            }
            if (index%2==0 || weapon>1)
                return Speak(_lines[role][takes[(weapon>1 ? index : index/2)%takes.Length]],kind==UnitKind.Scout?.96f:1);
            index/=2;
        }
        var pool=Calls[(int)action];
        return Speak(_voices[role+"-"+pool[index%pool.Length]],1.025f);
    }

    public void Battle(BattleCue cue, Vector3 origin, int nation)
    {
        if (EffectsOff || origin.DistanceSquaredTo(_listener.Position) > 68 * 68) return;
        ulong now = Time.GetTicksMsec();
        int index = (int)cue;
        uint separation = cue switch { BattleCue.Banner => 2400u, BattleCue.Cannon => 280u,
            BattleCue.Bolt or BattleCue.Armour => 370u, _ => 115u };
        if (_lastBattle[index] != 0 && now - _lastBattle[index] < separation) return;
        var emitter = _emitters.FirstOrDefault(e => !e.Playing);
        if (emitter is null) return;
        _lastBattle[index] = now;
        _animalEmitters.Remove(emitter);
        emitter.Stream = _battle[index].Next();
        emitter.Position = origin;
        emitter.VolumeDb = (cue switch
        {
            BattleCue.Banner => -19, BattleCue.Cannon => -5, BattleCue.Rifle => -8, BattleCue.Bolt => -14,
            BattleCue.Swing => -15, BattleCue.Armour => -14, BattleCue.Release or BattleCue.Knife => -7, _ => -10
        }) - (nation == _sim.ObservationNation ? 0 : 3) - _duck + SoundMix.Db(_levels.Effects);
        emitter.PitchScale = .94f + (now % 141) * .001f;
        emitter.Play();
    }

    private bool Speak(AudioStreamWav clip, float pitch)
    {
        if (_muted || _levels.Voices == 0 || Controls.Voice==0 || _voiceChannel==0 ||
            Controls.Acknowledgements is Responses.VisualOnly or Responses.Disabled) return false;
        // Keep only the newest command while a short reply finishes.
        if (_voice.Playing)
        {
            _pending = _voice.Stream == clip ? null : clip;
            _pendingPitch = pitch;
            _pendingLevel=_voiceChannel;
            return true;
        }
        _pending = null;
        _voice.VolumeDb=-6+SoundMix.Db(_levels.Voices)+SoundMix.Db(Controls.Voice)+SoundMix.Db(_voiceChannel);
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
        _animalEmitters.Remove(emitter);
        emitter.Position = position;
        emitter.VolumeDb = -16 + SoundMix.Db(_levels.Effects);
        emitter.PitchScale = .95f + (now % 107) * .001f;
        bool paved = _land.RoadLift(new Point(position.X, position.Z)) > .08f;
        emitter.Stream = (paved ? _paved : _field).Next();
        emitter.Play();
    }

    internal void Alert()
    {
        if (Controls.Warnings>0 && PlayOrder(_survey[(int)SurveyCue.Pin]))
            _orders.VolumeDb=-12+SoundMix.Db(_levels.Effects)+SoundMix.Db(Controls.Warnings);
    }

    private bool PlayOrder(AudioStreamWav clip)
    {
        if (EffectsOff)
            return false;
        ulong now=Time.GetTicksMsec();
        if (Controls.Feedback==0 || _lastOrderClip==clip && _lastOrder!=0 && now-_lastOrder<65) return false;
        _lastOrderClip=clip;
        _lastOrder=now;
        _orders.VolumeDb=-12+SoundMix.Db(_levels.Effects)+SoundMix.Db(Controls.Feedback);
        _orders.Stream = clip;
        _orders.Play();
        return _orders.Playing;
    }

    private ulong _lastAnimal;
    public bool Play(GameCue cue, Point position, int nation, bool iron = false, bool audition = false)
    {
        bool wildlife = cue is GameCue.Howl or GameCue.Songbird or GameCue.Hooves or GameCue.Waterfowl or
            GameCue.Lowing or GameCue.Bleat or GameCue.Growl or GameCue.BeeHum or GameCue.Whinny ||
            (int)cue >= (int)GameCue.HenCluck && (int)cue <= (int)GameCue.TigerChuff;
        if (_muted || (wildlife ? _levels.Ambience : _levels.Effects) == 0) return false;
        Vector3 origin = _land.Ground(position, 0.8f);
        if (origin.DistanceSquaredTo(_listener.Position) > 92 * 92) return false;
        ulong now = Time.GetTicksMsec();
        var takes = iron && cue == GameCue.Stone ? _iron : _worldClips[cue];
        uint delay = cue switch { GameCue.Infantry or GameCue.Archer => 95u, GameCue.Construction or GameCue.NewAge or GameCue.Discovery or GameCue.Launch => 1500u, _ => 220u };
        if (wildlife)
        {
            if (!audition && _lastAnimal!=0 && now-_lastAnimal<1350) return false;
            delay = 9500;
        }
        if (cue is GameCue.TrawlerMotor or GameCue.OarStroke) delay = 3600;
        if (cue is GameCue.WildRifle or GameCue.WildForage or GameCue.WildNet or GameCue.WildDress) delay = 1250;
        if (_lastPlayed.TryGetValue(takes, out ulong last) && now - last < delay) return false;
        var emitter = _emitters.FirstOrDefault(e => !e.Playing);
        if (emitter is null) return false;
        _lastPlayed[takes] = now;
        if (wildlife) { _animalEmitters.Add(emitter); _lastAnimal=now; }
        else _animalEmitters.Remove(emitter);
        float gain = cue switch
        {
            GameCue.BeeHum or GameCue.Hooves or GameCue.LlamaHum => -15,
            GameCue.TrawlerMotor or GameCue.OarStroke => -16,
            GameCue.FoxYelp or GameCue.Songbird or GameCue.ElephantTrumpet or GameCue.DonkeyBray => -20,
            _ when wildlife => -18,
            GameCue.Construction or GameCue.NewAge => -14, GameCue.Discovery or GameCue.Launch => -11, GameCue.Delivery or GameCue.Food => -10, _ => -7
        };
        emitter.Position = origin;
        emitter.VolumeDb = gain - _duck - (nation == _sim.ObservationNation ? 0 : 3) +
            SoundMix.Db(wildlife ? _levels.Ambience : _levels.Effects);
        emitter.PitchScale = audition ? 1 : .94f + (now % 121) * .001f;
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
