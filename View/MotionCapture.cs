using System.IO;
using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// Only used by --render-check. Drive the production poses at a fixed rate,
// independent of GPU speed, without advancing the clock or saving a campaign.
public sealed partial class Game
{
    private Citizen[] StageMarch()
    {
        Citizen[] crew = StageWorkers();
        UnitKind?[] roles = [UnitKind.Scout, UnitKind.Infantry, UnitKind.FlagBearer, UnitKind.Archer, null];
        for (int i = 0; i < crew.Length; i++)
        {
            var person = crew[i];
            person.Activity = i == 4 ? Activity.Hauling : Activity.Marching;
            person.GatherTarget = null;
            person.Unit = roles[i];
            person.Position = Camera.FocusPoint + new Point((i - 2)*2.07f, -4.6f + .36f * (i % 2));
        }
        Camera.Animate(1, Vector2.Zero, 0);
        for (int i = 0; i < 9; i++)
        {
            if (i % 3 == 0)
                foreach (var person in crew) person.Position += new Point(0,.36f);
            CombatFrame(1/24f);
        }
        Camera.Focus(_view.Units.At(crew[2]) + new Point(0,-1.85f), true);
        return crew;
    }

    private async System.Threading.Tasks.Task CaptureMotion(string[] args, Citizen[] actors, string path)
    {
        const int fps = 24, frames = 60;
        SetProcess(false);
        bool march = args.Contains("--march");
        if (!(march || args.Contains("--combat-detail") || args.Contains("--work-detail") ||
              args.Contains("--settlement") || args.Contains("--pasture") || args.Contains("--close-capital")))
            throw new ArgumentException("Select a march, combat, worker, capital, settlement or pasture scene for motion capture.");
        string before = Sim.Save();
        long tick = Sim.Tick;
        using var bytes = new MemoryStream();
        using var writer = new BinaryWriter(bytes);
        for (int i = 0; i < frames; i++)
        {
            if (args.Contains("--combat-detail"))
            {
                if (i == 12 || i == 43) StageStrikes(actors, [1]);
                if (i == 25) StageStrikes(actors, [0, 2]);
                if (i == 34 || i == 53) StageStrikes(actors, [3]);
            }
            if (march && i % 3 == 0)
                foreach (var person in actors)
                    person.Position += new Point(.16f * MathF.Sin(i * .14f), .36f);
            ClothFlags.Advance(1f / fps);
            CombatFrame(1f / fps);
            if (march) Camera.Focus(_view.Units.At(actors[2]) + new Point(0,-1.85f), true);
            _view.Land.Animate(1f / fps, false);
            _view.AnimateSites(1f / fps, 1);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var frame = GetViewport().GetTexture().GetImage();
            int w = frame.GetWidth(), h = frame.GetHeight();
            if (i == 0)
            {
                writer.Write("RIFF"u8); writer.Write(0); writer.Write("WEBPVP8X"u8);
                writer.Write(10); writer.Write(2);
                Write24(w-1); Write24(h-1);
                writer.Write("ANIM"u8); writer.Write(6); writer.Write(0); writer.Write((short)0);
            }
            // Godot encodes each opaque WebP. Wrap the VP8 chunks with
            // WebP animation timing and full-frame replacement.
            frame.Convert(Image.Format.Rgb8);
            var webp = frame.SaveWebpToBuffer(true, .78f);
            if (webp.Length < 20 || !webp.AsSpan(12, 4).SequenceEqual("VP8 "u8))
                throw new InvalidDataException("Expected an opaque VP8 frame.");
            writer.Write("ANMF"u8); writer.Write(16 + webp.Length - 12);
            Write24(0); Write24(0); Write24(w-1); Write24(h-1);
            Write24(1000*(i+1)/fps - 1000*i/fps); writer.Write((byte)2);
            writer.Write(webp, 12, webp.Length - 12);
        }
        if (tick != Sim.Tick || !march && Sim.Save() != before)
            throw new InvalidOperationException("Motion capture changed simulation state.");
        bytes.Position = 4;
        writer.Write((int)bytes.Length - 8);
        File.WriteAllBytes(path, bytes.ToArray());
        GD.Print($"Motion capture {frames} frames at {fps} fps. {path}");

        void Write24(int n) { writer.Write((ushort)n); writer.Write((byte)(n >> 16)); }
    }
}
