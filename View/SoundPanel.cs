using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal readonly record struct SoundMix(int Effects, int Ambience, int Voices, int Music)
{
    public string? Playlist { get; init; }
    public int? CombatLevel { get; init; }
    public int? CommanderLevel { get; init; }
    public int? SoldierLevel { get; init; }
    public int? FormationLevel { get; init; }
    public int? EquipmentLevel { get; init; }
    public int? FieldAmbienceLevel { get; init; }
    public int? DensityLevel { get; init; }
    public int? RepeatLevel { get; init; }
    [JsonIgnore] public int Combat=>CombatLevel??100;
    [JsonIgnore] public int Commander=>CommanderLevel??100;
    [JsonIgnore] public int Soldier=>SoldierLevel??100;
    [JsonIgnore] public int Formation=>FormationLevel??100;
    [JsonIgnore] public int Equipment=>EquipmentLevel??100;
    [JsonIgnore] public int FieldAmbience=>FieldAmbienceLevel??100;
    [JsonIgnore] public int Density=>DensityLevel??100;
    [JsonIgnore] public int Repeat=>RepeatLevel??100;
    public static readonly SoundMix Default = new(100, 100, 100, 100);
    public static float Db(int gain) => gain == 0 ? -80 : Mathf.LinearToDb(gain / 100f);
    public bool Valid => Combat is >= 0 and <= 100 && Effects is >= 0 and <= 100 && Ambience is >= 0 and <= 100 &&
        Voices is >= 0 and <= 100 && Music is >= 0 and <= 100 &&
        Commander is >= 0 and <= 100 && Soldier is >= 0 and <= 100 && Formation is >= 0 and <= 100 &&
        Equipment is >= 0 and <= 100 && FieldAmbience is >= 0 and <= 100 && Density is >= 0 and <= 100 &&
        Repeat is >= 50 and <= 300;
}

public sealed partial class Game
{
    private SoundMix _mix = SoundMix.Default;
    private string _mixFile = "user://sound-levels.json";
    private bool _testingMix;

    private void ReadMix()
    {
        string path = ProjectSettings.GlobalizePath(_mixFile);
        if (!File.Exists(path)) return;
        try
        {
            var levels = JsonSerializer.Deserialize<SoundMix>(File.ReadAllText(path), Balance.Json);
            if (levels.Valid) _mix = levels;
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            GD.PushWarning($"Sound settings could not be read. {error.Message}");
        }
    }

    private void Listen(SoundMix levels)
    {
        _audio?.SetLevels(levels);
        _music?.SetLevel(levels.Music);
        _music?.SetPlaylist(levels.Playlist, _view?.Land.Night == true);
    }

    private void ShowSoundMix()=>ShowSoundMix(false);
    private void ShowBattlefieldMix()=>ShowSoundMix(true);

    private void ShowSoundMix(bool fromBattlefield)
    {
        var body = CampaignPanel("Sound mix", 346, Math.Min(316,_canvas.GetViewport().GetVisibleRect().Size.Y/2-14));
        _testingMix = true;
        var hint = Ui.Text(body, "", 14, Ui.Muted);
        var draft = _mix;
        var sliders = new List<HSlider>();
        var tabs=Ui.Row(body);
        var score = Ui.Row(body, 10);
        var music = _music!;
        Ui.Text(score, "Now playing", 14, Ui.Muted);
        var title = Ui.Text(score, music.Title, 16, Ui.Gold);
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        void TrackChanged() => title.Text = music.Title;
        music.Changed += TrackChanged;
        title.TreeExiting += () => music.Changed -= TrackChanged;
        Ui.Button(score, "Next track", () => music.Next(_view.Land.Night),
            "Skip to the next enabled piece. Select tracks on the Playlist tab.");
        var scroll=new ScrollContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        body.AddChild(scroll);
        var pages=Ui.Column(scroll,0);
        pages.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var main=Ui.Column(pages,8);
        var field=Ui.Column(pages,5);
        var playlist = Ui.Column(pages, 6);
        var boxes = new Dictionary<GameMusic.Track, CheckBox>();
        Button mainTab=null!, fieldTab=null!, musicTab=null!, save=null!;
        Label count=null!;
        mainTab=Ui.Button(tabs,"General",()=>Page(main));
        musicTab=Ui.Button(tabs,"Playlist",()=>Page(playlist));
        fieldTab=Ui.Button(tabs,"Battlefield",()=>Page(field));
        Ui.Space(tabs);
        Ui.Button(tabs,"Defaults",()=>
        {
            foreach(var slider in sliders) slider.Value=100;
            Choose(null);
        }, "Restore all volumes and the Forest lo-fi playlist.");
        void Page(Control selected)
        {
            field.Visible=fieldTab.Disabled=selected==field;
            main.Visible=mainTab.Disabled=selected==main;
            playlist.Visible=musicTab.Disabled=selected==playlist;
            score.Visible=!field.Visible;
            hint.Text = _music!.Muted && selected != field ? "Music is muted in the pause menu." :
                selected==playlist ? "Choose the pieces to shuffle. Keep one selected to play it on repeat." :
                _soundMuted ? "Sound effects are muted in the pause menu." :
                "Listen as you adjust the levels. Zero silences a channel.";
            save.Text=selected==playlist ? "Save playlist" : "Save levels";
            scroll.ScrollVertical=0;
        }

        var sets = Ui.Row(playlist, 8);
        Ui.Text(sets, "Presets", 14, Ui.Muted);
        Ui.Button(sets, "Forest lo-fi", () => Choose(null), "Play only the nine new lo-fi pieces.");
        Ui.Button(sets, "Original score", () => Choose(GameMusic.Original), "Play the previous nine pieces.");
        Ui.Button(sets, "All tracks", () => Choose(GameMusic.All));
        Ui.Space(sets);
        count = Ui.Text(sets, "", 14, Ui.Gold);
        var columns = Ui.Row(playlist, 12);
        foreach (bool forest in new[] { true, false })
        {
            var column = Ui.Column(columns, 0);
            column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            Ui.Text(column, forest ? "Forest lo-fi" : "Original score", 15, Ui.Gold);
            foreach (var track in GameMusic.Library.Where(t => t.Forest == forest))
            {
                var box = new CheckBox { Name = "Track_" + track.Id, Text = track.Title,
                    MouseDefaultCursorShape = Control.CursorShape.PointingHand };
                box.AddThemeFontSizeOverride("font_size", 15);
                column.AddChild(box);
                boxes.Add(track, box);
                box.Toggled += _ =>
                {
                    string chosen = GameMusic.Selection(boxes.Where(b => b.Value.ButtonPressed).Select(b => b.Key));
                    Choose(chosen == GameMusic.Forest ? null : chosen);
                };
            }
        }
        void Choose(string? tracks)
        {
            draft = draft with { Playlist = tracks };
            music.SetPlaylist(tracks, _view.Land.Night);
            RefreshPlaylist();
        }
        void RefreshPlaylist()
        {
            count.Text = $"{music.Count} of {boxes.Count} enabled";
            foreach (var (track, box) in boxes)
            {
                box.SetPressedNoSignal(music.Includes(track));
                box.Disabled = music.Count == 1 && box.ButtonPressed;
                box.TooltipText = box.Disabled ? "Select another track before removing the last one." : "";
            }
        }
        RefreshPlaylist();

        var page=main;
        void Channel(string name, string hint, int level, Action<int> change,int min=0,int max=100)
        {
            var line = Ui.Row(page, 12);
            var caption = Ui.Column(line, 0);
            caption.CustomMinimumSize = new Vector2(270, 0);
            Ui.Text(caption, name, 17);
            Ui.Text(caption, hint, 12, Ui.Muted);
            var slider = new HSlider
            {
                Name = name + "Level", MinValue=min, MaxValue=max, Step = 1, Value = level,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(172, 28)
            };
            sliders.Add(slider);
            line.AddChild(slider);
            var value = Ui.Text(line, $"{level}%", 16, Ui.Gold);
            value.CustomMinimumSize = new Vector2(54, 0);
            value.HorizontalAlignment = HorizontalAlignment.Right;
            slider.ValueChanged += gain =>
            {
                value.Text = $"{gain:0}%";
                change((int)gain);
                Listen(draft);
            };
        }
        Channel("Effects", "Work, combat and commands", draft.Effects, v => draft = draft with { Effects = v });
        Channel("Combat", "Battle and formation effects", draft.Combat, v => draft = draft with { CombatLevel = v });
        Channel("Ambience", "Village, water and wildlife", draft.Ambience, v => draft = draft with { Ambience = v });
        Channel("Voices", "Civilian and military replies", draft.Voices, v => draft = draft with { Voices = v });
        Channel("Music", "Campaign score", draft.Music, v => draft = draft with { Music = v });
        var previews = Ui.Row(main);
        Ui.Button(previews, "Test effects", () => _audio?.Survey(SurveyCue.Save));
        Ui.Button(previews, "Test combat", () => _audio?.Battle(BattleCue.RaiseShield,_view.Land.Ground(Camera.FocusPoint,1),Sim.ObservationNation));
        Ui.Button(previews, "Test voices", () => _audio?.CitizenReply(1, Reply.Select));
        page=field;
        Channel("Commanders","Officer replies under military voices",draft.Commander,v=>draft=draft with{CommanderLevel=v});
        Channel("Soldiers","Other military replies",draft.Soldier,v=>draft=draft with{SoldierLevel=v});
        Channel("Formation signals","Standards, bracing, rally and withdrawal",draft.Formation,v=>draft=draft with{FormationLevel=v});
        Channel("Equipment","Weapons, shields and gun carriages",draft.Equipment,v=>draft=draft with{EquipmentLevel=v});
        Channel("Battlefield ambience","Horses, cheering and distant fighting",draft.FieldAmbience,v=>draft=draft with{FieldAmbienceLevel=v});
        Channel("Combat density","Frequency of battle effects",draft.Density,v=>draft=draft with{DensityLevel=v});
        Channel("Repeat cooldown","Time between matching battle sounds",draft.Repeat,v=>draft=draft with{RepeatLevel=v},50,300);
        var samples=Ui.Row(field);
        Ui.Text(samples,"Test",14,Ui.Muted);
        Ui.Button(samples,"Commander",()=>_audio?.PreviewResponse(true));
        Ui.Button(samples,"Soldier",()=>_audio?.PreviewResponse(false));
        void Sample(string label,BattleCue cue)=>Ui.Button(samples,label,()=>_audio?.Battle(cue,_view.Land.Ground(Camera.FocusPoint,1),Sim.ObservationNation));
        Sample("Signal",BattleCue.Rally);
        Sample("Gear",BattleCue.Parry);
        Sample("Ambience",BattleCue.Distant);
        var status = Ui.Text(body, "", 13, Ui.Muted);
        var actions = Ui.Row(body);
        Ui.Button(actions, "Cancel", () => {if(fromBattlefield)BattleSettings();else ShowPause();});
        Ui.Space(actions);
        save = Ui.Button(actions, "Save levels", () =>
        {
            try
            {
                File.WriteAllText(ProjectSettings.GlobalizePath(_mixFile), JsonSerializer.Serialize(draft, Balance.Json));
                _mix = draft;
                if(fromBattlefield)BattleSettings();else ShowPause("Sound levels saved.");
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error))
            {
                status.Text = "Could not save levels. Check write access and free space.";
            }
        }, primary: true);
        save.TooltipText = "Save volume levels and the selected tracks for future sessions.";
        Page(fromBattlefield ? field : main);
    }

    private void VerifySoundMix()
    {
        string original = _mixFile;
        _mixFile = $"user://sound-smoke-{Guid.NewGuid():N}.json";
        try
        {
            Press(_overlay!, "Sound mix");
            var previousTitle = _music!.Title;
            bool paused = _music.Muted;
            Press(_overlay!, "Next track");
            if (_music.Title == previousTitle || _music.Muted != paused ||
                !_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text == _music.Title))
                throw new InvalidOperationException("Next track failed to update the sound panel or changed mute.");
            Press(_overlay!, "Playlist");
            CheckBox TrackBox(string id) => (CheckBox)_overlay!.FindChild("Track_" + id, true, false);
            if (!TrackBox("moss").ButtonPressed || TrackBox("market").ButtonPressed)
                throw new InvalidOperationException("Expected the forest playlist on a fresh profile.");
            Press(_overlay!, "All tracks");
            if (_music.Count != 18) throw new InvalidOperationException("Missing songs in full playlist.");
            Press(_overlay!, "Original score");
            if (_music.Count != 9 || !TrackBox("market").ButtonPressed)
                throw new InvalidOperationException("Original playlist failed.");
            Press(_overlay!, "Forest lo-fi");
            foreach (var song in GameMusic.Library.Where(t => t.Forest && t.Id != "glade"))
                TrackBox(song.Id).ButtonPressed = false;
            if (!TrackBox("glade").Disabled || _music.Count != 1 || _music.Title != "The Hidden Glade")
                throw new InvalidOperationException("Last song protection or track switch failed.");
            Press(_overlay!, "Forest lo-fi");
            TrackBox("market").ButtonPressed = true;
            var choice = GameMusic.Forest + ",market";
            if (_music.Count != 10 || _music.Muted != paused)
                throw new InvalidOperationException("Playlist edit failed.");
            Press(_overlay!, "General");
            void Adjust(string id, int gain) => ((HSlider)_overlay!.FindChild(id + "Level", true, false)).Value = gain;
            Adjust("Effects", 0);
            if (_audio!.Survey(SurveyCue.Save) || !_audio.CitizenReply(1, Reply.Select))
                throw new InvalidOperationException("Effects level changed voice playback.");
            Adjust("Effects", 73);
            Adjust("Voices", 0);
            Adjust("Music", 25);
            Adjust("Ambience", 42);
            Adjust("Combat", 37);
            if (_audio.CitizenReply(1, Reply.Select) || !_audio.Survey(SurveyCue.Pin))
                throw new InvalidOperationException("Voice level changed effects playback.");
            Press(_overlay!, "Playlist");
            Press(_overlay!, "Save playlist");
            _mix = SoundMix.Default;
            ReadMix();
            if (_mix != new SoundMix(73, 42, 0, 25){CombatLevel=37, Playlist=choice}) throw new InvalidOperationException("Sound levels did not reload.");
            if(_mix.Commander!=100 || _mix.Soldier!=100 || _mix.Formation!=100 || _mix.Equipment!=100 ||
                _mix.FieldAmbience!=100 || _mix.Density!=100 || _mix.Repeat!=100)
                throw new InvalidOperationException("Existing sound settings changed battlefield levels.");
            Press(_overlay!, "Sound mix");
            Press(_overlay!, "Defaults");
            if (_music.Count != 9) throw new InvalidOperationException("Music default failed.");
            Press(_overlay!, "Cancel");
            if (_music.Count != 10 || !_music.Includes(GameMusic.Library.Single(t => t.Id == "market"))) throw new InvalidOperationException("Playlist cancel failed.");
            if (_audio.CitizenReply(1, Reply.Select)) throw new InvalidOperationException("Cancelled mix was applied.");
            Press(_overlay!, "Sound mix");
            Adjust("Voices",80);
            Press(_overlay!, "Battlefield");
            Adjust("Commanders",0);
            if(_audio.PreviewResponse(true) || !_audio.PreviewResponse(false))
                throw new InvalidOperationException("Commander mute affected soldiers.");
            Adjust("Commanders",72);
            Adjust("Soldiers",0);
            if(_audio.SoldierReply(UnitKind.Infantry,MilitaryReply.Move) || !_audio.PreviewResponse(true))
                throw new InvalidOperationException("Soldier mute affected commanders.");
            Adjust("Soldiers",57);
            var origin=_view.Land.Ground(Camera.FocusPoint,1);
            ulong clock=Time.GetTicksMsec()+5000;
            bool Play(BattleCue cue,ulong elapsed)=>_audio.PlayBattle(cue,origin,Sim.ObservationNation,clock+elapsed);
            Adjust("Formation signals",0);
            Adjust("Equipment",0);
            Adjust("Battlefield ambience",0);
            if(Play(BattleCue.Rally,0) || Play(BattleCue.Parry,0) || Play(BattleCue.Cheer,0))
                throw new InvalidOperationException("Muted battle category played.");
            Adjust("Formation signals",77);
            Adjust("Equipment",48);
            Adjust("Battlefield ambience",32);
            Adjust("Combat density",50);
            Adjust("Repeat cooldown",200);
            if(!Play(BattleCue.Parry,0) || Play(BattleCue.Rally,50) || Play(BattleCue.Parry,120) ||
                !Play(BattleCue.Parry,235) || !Play(BattleCue.Rally,340) || !Play(BattleCue.Cheer,450))
                throw new InvalidOperationException("Combat density or cue cooldown mismatch.");
            Press(_overlay!, "Save levels");
            _mix=SoundMix.Default;
            ReadMix();
            if(_mix!=new SoundMix(73,42,80,25){Playlist=choice,CombatLevel=37,CommanderLevel=72,SoldierLevel=57,
                FormationLevel=77,EquipmentLevel=48,FieldAmbienceLevel=32,DensityLevel=50,RepeatLevel=200})
                throw new InvalidOperationException("Battlefield sound levels did not reload.");
            _mix = SoundMix.Default;
            Listen(_mix);
            GD.Print("Sound levels verified independent combat, effects, commander and soldier voices, formation signals, equipment, battlefield ambience, density, cooldown, save, reload and cancel.");
        }
        finally
        {
            File.Delete(ProjectSettings.GlobalizePath(_mixFile));
            _mixFile = original;
        }
    }
}
