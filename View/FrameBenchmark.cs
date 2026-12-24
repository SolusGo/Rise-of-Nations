using System.Diagnostics;
using System.Text.Json;
using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private async void FrameBenchmark()
    {
        try
        {
            if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("A frame benchmark needs the Windows renderer.");
            int citizens = Number("--citizens=", 5000);
            int seconds = Number("--seconds=", 15);
            int speed = Number("--speed=", 4);
            if (citizens < 20 || citizens % 20 != 0 || seconds < 3 || speed is not (1 or 2 or 4 or 5 or 10))
                throw new InvalidOperationException("Choose a positive multiple of twenty citizens, at least three seconds, and a valid speed.");
            var rules = Balance.Read(Godot.FileAccess.GetFileAsString("res://Data/balance.json"),
                Godot.FileAccess.GetFileAsString("res://Data/nations.json"));
            rules.StartingCitizens = citizens / 20;
            rules.StartingStock[Resource.Food] = 84 * rules.StartingCitizens / 5f;
            rules.Buildings[BuildingKind.TownHall].Housing = rules.StartingCitizens + 4;
            Mount(Simulation.New(rules, 2412, world: new WorldSettings(MapSize.Huge, 20, Spectator: true), allComputer: true), true);
            SetSpeed(speed);
            await ToSignal(GetTree().CreateTimer(3), SceneTreeTimer.SignalName.Timeout);
            long start = Stopwatch.GetTimestamp(), last = start, ticks = Sim.Tick;
            int first = Sim.State.Citizens.Count, min = first, max = first;
            var samples = new List<double>();
            Sim.ProfileTicks = new SimulationProfile();
            while (Stopwatch.GetElapsedTime(start).TotalSeconds < seconds)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                long now = Stopwatch.GetTimestamp();
                samples.Add(Stopwatch.GetElapsedTime(last, now).TotalMilliseconds);
                last = now;
                min = Math.Min(min, Sim.State.Citizens.Count);
                max = Math.Max(max, Sim.State.Citizens.Count);
            }
            double elapsed = Stopwatch.GetElapsedTime(start, last).TotalSeconds;
            samples.Sort();
            var stats = new
            {
                Sim.State.Seed, requestedSpeed = speed, measuredSpeed = (Sim.Tick - ticks) / (rules.TickRate * elapsed),
                ticks = Sim.Tick - ticks, frames = samples.Count, fps = samples.Count / elapsed,
                pendingSimulationTicks = (int)(_accumulator / Sim.Step),
                p95FrameMs = samples[(int)Math.Ceiling((samples.Count - 1) * .95)], minPopulation = min, maxPopulation = max,
                width = GetWindow().Size.X, height = GetWindow().Size.Y, elapsed,
                routeRequests = Sim.ProfileTicks.RouteRequests, routeFailures = Sim.ProfileTicks.RouteFailures,
                stageTiming = Sim.ProfileTicks.Timing()
            };
            string output = OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith("--output=", StringComparison.Ordinal))?[9..]
                ?? ProjectSettings.GlobalizePath("user://frame-benchmark.json");
            File.WriteAllText(output, JsonSerializer.Serialize(stats, Balance.Json));
            GD.Print($"Frame benchmark: {stats.frames} frames at {stats.fps:0.#} fps, {stats.measuredSpeed:0.00}× of requested {speed}×.");
            _audio?.Stop();
            _music?.Stop();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }

        static int Number(string prefix, int fallback) => OS.GetCmdlineUserArgs()
            .FirstOrDefault(argument => argument.StartsWith(prefix, StringComparison.Ordinal)) is string argument
            ? int.Parse(argument[prefix.Length..], System.Globalization.CultureInfo.InvariantCulture) : fallback;
    }
}
