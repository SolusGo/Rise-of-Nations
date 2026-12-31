using Godot;

namespace Sovereign.View;

internal sealed partial class GameAudio
{
    // Only the disposable --battle-check scene calls this. Use the real 3D
    // battle emitter. The capture is upstream of a silent send to Master.
    internal async Task VerifyBattleMixer(Func<Task> frame)
    {
        var source=_emitters[0];
        var busName=$"FieldCheck-{Guid.NewGuid():N}";
        var originalBus=source.Bus;
        var levels=_levels;
        var duck=_duck;
        var muted=_muted;
        var stamp=_lastBattleEffect;
        var last=(ulong[])_lastBattle.Clone();
        using var capture=new AudioEffectCapture{BufferLength=3f};
        using var silence=new AudioEffectAmplify{VolumeLinear=0};
        int bus=AudioServer.BusCount;
        AudioServer.AddBus();
        try
        {
            AudioServer.SetBusName(bus,busName);
            AudioServer.AddBusEffect(bus,capture);
            AudioServer.AddBusEffect(bus,silence);
            source.Stop();
            source.Bus=busName;
            await frame();
            await frame();
            // A fixed phase gives the same playback rate on every trial.
            ulong now=1410000;
            async Task<(float Peak,double Left,double Right,int Count)> Measure(BattleCue cue,int level,bool off=false)
            {
                source.Stop();
                SetLevels(SoundMix.Default with {EquipmentLevel=level});
                _muted=off;
                _duck=0;
                capture.ClearBuffer();
                var origin=_listener.Position+_listener.Basis*new Vector3(4,0,-14);
                bool started=PlayBattle(cue,origin,_sim.ObservationNation,now+=14100);
                if(started!=(level>0 && !off) || started && !source.Playing)
                    throw new InvalidOperationException("Battle mix test did not route through the selected emitter");
                ulong begin=Time.GetTicksMsec();
                int frames=0;
                double left=0,right=0;
                float peak=0;
                do
                {
                    await frame();
                    int n=capture.GetFramesAvailable();
                    if(n>0)
                    {
                        var samples=capture.GetBuffer(n);
                        foreach(var sample in samples)
                        {
                            peak=Math.Max(peak,Math.Max(Math.Abs(sample.X),Math.Abs(sample.Y)));
                            left+=sample.X*sample.X;
                            right+=sample.Y*sample.Y;
                        }
                        frames+=samples.Length;
                    }
                    if(Time.GetTicksMsec()-begin>5000)
                        throw new InvalidOperationException($"Battle mixer timed out on {cue}, {frames} frames, peak {peak:0.0000}");
                } while(source.Playing || Time.GetTicksMsec()-begin<180);
                if(!float.IsFinite(peak) || peak>=1 || capture.GetDiscardedFrames()!=0)
                    throw new InvalidOperationException($"Invalid or clipped {cue} on battle bus, peak {peak:0.0000}");
                if(started && (frames<1024 || left<.00001 || right<.00001 || peak<.0005f))
                    throw new InvalidOperationException($"Missing stereo signal from {cue} at {level}%, {frames} frames, peak {peak:0.0000}");
                return (peak,left,right,frames);
            }
            // Let any release from the previous volley finish on the mixer
            // thread before starting the comparison. Render frame rates vary.
            ulong settle=Time.GetTicksMsec();
            do await frame(); while(Time.GetTicksMsec()-settle<200);
            var loud=await Measure(BattleCue.Rifle,100);
            var soft=await Measure(BattleCue.Rifle,25);
            var mutedGear=await Measure(BattleCue.Rifle,0);
            var signal=await Measure(BattleCue.Rally,100);
            var mutedSignal=await Measure(BattleCue.Rally,100,true);
            double ratio=Math.Sqrt((soft.Left+soft.Right)/(loud.Left+loud.Right));
            if(ratio is <.18 or >.32 || mutedGear.Peak>.00001f || mutedSignal.Peak>.00001f ||
                mutedGear.Count<1024 || mutedSignal.Count<1024)
                throw new InvalidOperationException($"Battle mixer gain {ratio:P1}, muted equipment {mutedGear.Peak}, muted signal {mutedSignal.Peak}");
            GD.Print($"PASS battle mixer {AudioServer.GetMixRate()} Hz, stereo rifle {loud.Count} frames, peaks {loud.Peak:0.000}/{soft.Peak:0.000}, gain {ratio:P1}, rally peak {signal.Peak:0.000}, muted peaks {mutedGear.Peak:0.00000}/{mutedSignal.Peak:0.00000} across {mutedGear.Count+mutedSignal.Count} frames, no clipping");
        }
        finally
        {
            source.Stop();
            source.Bus=originalBus;
            _muted=muted;
            _duck=duck;
            _lastBattleEffect=stamp;
            last.CopyTo(_lastBattle,0);
            SetLevels(levels);
            AudioServer.RemoveBus(bus);
        }
    }
}
