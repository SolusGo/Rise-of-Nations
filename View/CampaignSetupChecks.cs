using System.Text.Json;
using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private async Task CheckCampaignSetup(Func<string, Task>? capture = null)
    {
        static void Check(bool valid, string detail)
        {
            if (!valid) throw new InvalidOperationException("Campaign setup · " + detail);
        }
        static string Snapshot(CampaignSetup setup) => JsonSerializer.Serialize(setup, Balance.Json);
        CampaignSetup Current() => _designer!.CaptureSetup();
        Button ActionButton(string text) => _overlay!.FindChildren("*", "Button", true, false)
            .OfType<Button>().Single(b => b.Text == text);
        string original = _presetPath;
        _presetPath = ProjectSettings.GlobalizePath($"user://setup-check-{Guid.NewGuid():N}.json");
        string path = CampaignSetup.FileFor(_presetPath);
        try
        {
            Press(_overlay!, "New campaign");
            var defaults = Current();
            Check(defaults.World == new WorldSettings(ExpandedMap:true, Seasons:true, Ages:new(), Food:new())
                && defaults.Seed == DefaultSeed.ToString() && ActionButton("Last setup").Disabled, "First launch");
            Press(_overlay!, "Back");
            Check(!File.Exists(path), "Back persisted changes");

            var profiles = _rules.Nations.CampaignProfiles(4, 42);
            using var flag = Image.CreateEmpty(32, 20, false, Image.Format.Rgba8);
            flag.Fill(Colors.Transparent);
            flag.FillRect(new Rect2I(8, 0, 9, 20), Colors.Teal);
            flag.FillRect(new Rect2I(17, 0, 6, 20), new Color(1, 1, 1, .5f));
            profiles[0] = profiles[0] with { Name = "Test Coast", Motto = "Across the sea", FlagPng = flag.SavePngToBuffer() };
            var world = new WorldSettings(MapSize.Standard, 4, Reconnaissance:true, LocalStores:true, Diplomacy:true,
                Spectator:true, Victory:VictoryMode.Endurance, EnduranceDay:1234, Geography:Geography.Continent,
                Seasons:true, CalmWeather:true, MonetaryEconomy:true, LivingPopulation:true,
                Ages:new(2, 9, false, 1.25f, false, StudyManagement.Manual, AdvancementPolicy.Hold),
                RoyalLegacy:true, CharterVictories:true, Food:FoodSettings.Preset(4) with { StartingFood = 1.35f, Automatic = false });
            var example = CampaignSetup.Create("First coast", world, 4, profiles, _rules.Nations);
            example.Save(path);
            Press(_overlay!, "New campaign");
            Check(Snapshot(Current()) == Snapshot(example), "Original map, rules or nations changed on restore");
            var picker = (ColorPickerButton)_overlay!.FindChild("FlagBackground", true, false);
            Check(picker.IsVisibleInTree(), "Missing imported flag background");
            picker.Color = new Color("#203060");
            picker.EmitSignal(ColorPickerButton.SignalName.ColorChanged, picker.Color);
            var design = Current().Nations[0];
            Check(design.FlagBackground == "#203060" && design.FlagPng!.SequenceEqual(profiles[0].FlagPng!) &&
                design.Accent == example.Nations[0].Accent, "Recolour altered the original art or accent");
            using var large = NationFlags.Texture(design).GetImage();
            using var small = NationFlags.Thumbnail(design).GetImage();
            foreach (var image in new[] { large, small })
                Check(image.GetPixel(0,0).ToHtml() == "203060ff" && image.GetPixel(12,4).ToHtml() == "008080ff" &&
                    image.GetPixel(19,5) is { A: 1, R: > .54f and < .58f }, "Flag alpha blending");
            GD.Print("PASS flag background · transparent, translucent, opaque, thumbnail and original PNG");
            Press(_overlay!, "Shuffle rivals");
            var shuffled = Current();
            Check(shuffled.Nations[0].Name == "Test Coast" && shuffled.World == world && shuffled.Seed == example.Seed &&
                !shuffled.Nations.Skip(1).Select(p => p.Name).SequenceEqual(profiles.Skip(1).Select(p => p.Name)), "Shuffle rivals");
            _designer!.Seed.Text = "Lantern coast";
            var expected = Current();
            Press(_overlay!, "Start campaign");
            SetSpeed(0);
            Check(_designer == null && Sim.State.World == world && Sim.State.Nations[0].Name == "Test Coast", "Start campaign");
            string remembered = File.ReadAllText(path);
            ShowDesigner();
            Check(Snapshot(Current()) == Snapshot(expected), "Starting the game failed to update the remembered setup");
            if (capture != null)
            {
                await capture("restored");
                var panel = _overlay!.FindChildren("*", "PanelContainer", true, false).OfType<PanelContainer>().First();
                Check(GetViewport().GetVisibleRect().Grow(2).Encloses(panel.GetGlobalRect()), "Restored settings off screen");
            }
            Press(_overlay!, "Defaults");
            Check(Current().World == defaults.World && Current().Seed == defaults.Seed, "Reset all settings");
            Press(_overlay!, "Last setup");
            Check(Snapshot(Current()) == Snapshot(expected), "Last setup after reset");
            var name = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>()
                .Single(entry => entry.PlaceholderText == "Nation name");
            name.Text = expected.Nations[1].Name;
            name.EmitSignal(LineEdit.SignalName.TextChanged, name.Text);
            Press(_overlay!, "Start campaign");
            Check(_designer != null && File.ReadAllText(path) == remembered, "Rejected duplicate changed cache");
            Press(_overlay!, "Defaults");
            Press(_overlay!, "Back");
            Check(File.ReadAllText(path) == remembered, "Cancelled edits changed cache");
            Press(_overlay!, "New campaign");
            Press(_overlay!, "Defaults");
            _designer!.Seed.Text = "42";
            ActionButton("Remember setup").ButtonPressed = false;
            Press(_overlay!, "Start campaign");
            SetSpeed(0);
            Check(_designer == null && Sim.State.Seed == 42 && File.ReadAllText(path) == remembered, "One-off campaign");
            Check(!File.Exists(_presetPath), "Setup touched the nation library");

            var classic = example with { World = new WorldSettings(MapSize.Small, 1, Food:FoodSettings.Preset(0)),
                FoodPreset = 0, Nations = [profiles[0]] };
            classic.Save(path);
            ShowDesigner();
            Check(Snapshot(Current()) == Snapshot(classic) && ActionButton("Shuffle rivals").Disabled &&
                ActionButton("Calm weather").Disabled, "Timeless, Classic or solo settings");
            foreach (var broken in new[] { "{", Snapshot(example with { Version = 999 }),
                Snapshot(example with { FoodPreset = 99 }), Snapshot(example with { Nations = [profiles[0]] }) })
            {
                File.WriteAllText(path, broken);
                ShowDesigner();
                Check(Current().World == defaults.World && ActionButton("Last setup").Disabled &&
                    File.ReadAllText(path) == broken, "Invalid setup fallback");
            }
            GD.Print("PASS campaign setup · start, recall, flags, rivals, defaults, one-off, cancellation, invalid data");
        }
        finally
        {
            _presetPath = original;
            File.Delete(path);
            File.Delete(path + ".tmp");
        }
    }
}
