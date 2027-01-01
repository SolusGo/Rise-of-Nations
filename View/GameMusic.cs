using Godot;

namespace Sovereign.View;

internal sealed class GameMusic
{
    private readonly AudioStreamPlayer _player;
    public bool Muted => _player.StreamPaused;
    public bool Playing => _player.Playing;
    internal AudioStreamWav? Score => _player.Stream as AudioStreamWav;

    public GameMusic(Node root, int level)
    {
        var song = GameAudio.Load("campaign-theme");
        song.LoopBegin = 0;
        song.LoopEnd = Mathf.RoundToInt((float)song.GetLength() * song.MixRate);
        song.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        _player = new AudioStreamPlayer { Stream = song, VolumeDb = -9 + SoundMix.Db(level) };
        root.AddChild(_player);
        _player.Play();
    }

    public void SetLevel(int level) => _player.VolumeDb = -9 + SoundMix.Db(level);
    public void Toggle() => _player.StreamPaused = !_player.StreamPaused;
    public void Stop()
    {
        _player.Stop();
        _player.Stream = null;
    }
}
