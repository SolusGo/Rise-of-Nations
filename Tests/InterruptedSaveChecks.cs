using System.Diagnostics;
using System.Reflection;

namespace Sovereign.Core;

// Only the simulation test assembly implements the partial write probes.
// The real writer, data format, slot rotation and recovery reader run in both.
public sealed partial class CampaignSaves
{
    internal string? StopAt { get; init; }

    partial void WritingTemporary(FileStream stream, byte[] bytes)
    {
        if (StopAt is not ("partial" or "full-disk")) return;
        stream.Write(bytes, 0, bytes.Length / 2);
        stream.Flush(flushToDisk: true);
        if (StopAt == "full-disk") throw new IOException("Test disk full", unchecked((int)0x80070070));
        Environment.Exit(InterruptedSaveChecks.Stopped);
    }

    partial void WritingComplete(bool published)
    {
        if (StopAt == (published ? "published" : "flushed"))
            Environment.Exit(InterruptedSaveChecks.Stopped);
    }
}

internal static class InterruptedSaveChecks
{
    internal const int Stopped = 73;

    private static void Check(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }

    private static string TemporaryFolder(Guid id) =>
        Path.Combine(Path.GetTempPath(), "Sovereign-restart-" + id.ToString("N"));

    private static void Advance(Simulation world)
    {
        for (int tick = 0; tick < 130; tick++) world.Advance();
    }

    internal static void Run(Balance rules, string[] args)
    {
        if (args is ["--save-interruption", "writer", string folder, string point])
        {
            var id = Guid.ParseExact(folder, "N");
            var child = new CampaignSaves(TemporaryFolder(id)) { StopAt = point };
            var slot = child.List(rules).Single().Slot!;
            Check(slot.Campaign == id && slot.Kind == SaveSlotKind.Automatic, "Missing temporary campaign.");
            var game = child.Load(rules, slot.Id).World;
            Advance(game);
            child.Write(game, id, "Next day", SaveSlotKind.Automatic);
            throw new InvalidOperationException("The child unexpectedly completed an interrupted write.");
        }

        bool ages = args is ["--save-interruption", "ages"];
        if (!ages && args is not ["--save-interruption"])
            throw new ArgumentException("Expected --save-interruption [ages]");
        foreach (bool packed in new[] { false, true })
        foreach (string step in new[] { "partial", "flushed", "published", "full-disk" })
        {
            var id = Guid.NewGuid();
            string path = TemporaryFolder(id);
            var game = Simulation.New(rules, 42, world: new WorldSettings(LocalStores: true,
                Reconnaissance: true, Diplomacy: true, Ages: ages ? new(1, 16, Cost: .25f) : null), allComputer: true);
            if (packed)
                for (int i = 0; i < 4096; i++)
                    game.State.History.Add(new(0, 1, HistoricalEventKind.Employment, 0, 1, "Guard", default, $"Shift {i}"));
            var original = new CampaignSaves(path);
            var saved = original.Write(game, id, "Day one", SaveSlotKind.Automatic);
            Advance(game);
            var previous = game.Save();
            original.Write(game, id, "Second", SaveSlotKind.Automatic);
            Advance(game);
            if (step == "full-disk")
            {
                var fault = new CampaignSaves(path) { StopAt = step };
                bool failed = false;
                try { fault.Write(game, id, "Next day", SaveSlotKind.Automatic); }
                catch (IOException e) when (e.HResult == unchecked((int)0x80070070)) { failed = true; }
                Check(failed && Directory.GetFiles(path, "*.tmp").Length == 0,
                    "A full disk must release temporary space and report the original write failure.");
            }
            else
            {
                string executable = Environment.ProcessPath!;
                var start = new ProcessStartInfo(executable) { CreateNoWindow = true, UseShellExecute = false };
                if (Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                    start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
                foreach (string item in new[] { "--save-interruption", "writer", id.ToString("N"), step })
                    start.ArgumentList.Add(item);
                using var process = Process.Start(start)!;
                Check(process.WaitForExit(60_000) && process.ExitCode == Stopped, $"Writer did not stop at {step}.");
            }

            var restarted = new CampaignSaves(path);
            bool committed = step == "published";
            Check(restarted.List(rules).Single().Slot?.Name == (committed ? "Next day" : "Second"),
                $"Stale or duplicate slot metadata at {step}.");
            var read = restarted.Load(rules, saved.Id);
            Check(!read.Recovered && read.World.Save() == (committed ? game.Save() : previous),
                $"The primary must match the last published tick at {step}.");
            if (!committed) Advance(read.World);
            Check(read.World.Save() == game.Save(), $"Restart did not reproduce the new tick at {step}.");
            restarted.Write(read.World, id, "Retried", SaveSlotKind.Automatic);
            Advance(read.World);
            var loaded = new CampaignSaves(path).Load(rules, saved.Id).World;
            Advance(loaded);
            Check(loaded.Save() == read.World.Save(), $"Retry diverged after {step}.");
            Check(Directory.GetFiles(path, "*.tmp").Length == 0, "A successful retry left temporary data.");
            // Verify that the last good primary became the usable backup.
            string primary = Directory.GetFiles(path, "*.save").Single();
            File.WriteAllText(primary, "damaged disposable primary");
            var fallback = new CampaignSaves(path).Load(rules, saved.Id);
            Check(fallback.Recovered && fallback.World.Save() == (committed ? game.Save() : previous),
                $"Backup did not preserve the previous published tick at {step}.");
            restarted.Delete(saved.Id);
            Directory.Delete(path);
            Console.WriteLine($"Verified {step} interruption, fresh slot discovery, retry and continuation. Packed {packed}.");
        }
    }
}
