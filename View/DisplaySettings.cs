using Godot;
using Sovereign.Core;
using System.Text.Json;

namespace Sovereign.View;

public sealed partial class Game
{
    private const string DisplayFile = "user://display-settings.json";
    private enum DisplayMode { Windowed, Maximized, Fullscreen }
    private sealed record DisplayOptions(DisplayMode Mode, int Width, int Height);

    private static readonly Vector2I[] DisplayPresets =
    [
        new(960, 540), new(1024, 600), new(1024, 768), new(1152, 648), new(1280, 720),
        new(1280, 800), new(1366, 768), new(1440, 900),
        new(1600, 900), new(1680, 1050), new(1920, 1080), new(1920, 1200), new(2560, 1080),
        new(2560, 1440), new(2560, 1600), new(3440, 1440), new(3840, 2160), new(5120, 1440)
    ];

    private DisplayOptions _displayOptions = new(DisplayMode.Windowed, 1440, 900);
    private bool _persistDisplaySettings;

    private void ReadDisplaySettings(bool testRun)
    {
        if (DisplayServer.GetName() == "headless") return;
        var window = GetWindow();
        if (window.Mode == Window.ModeEnum.Windowed)
            _displayOptions = new DisplayOptions(DisplayMode.Windowed, window.Size.X, window.Size.Y);
        _persistDisplaySettings = !testRun;
        if (testRun || OS.GetCmdlineArgs().Any(argument => argument is "--resolution" or "--position" or "--screen" or
                "--fullscreen" or "-f" or "--maximized" or "-m" or "--windowed" or "-w")) return;

        string path = ProjectSettings.GlobalizePath(DisplayFile);
        try
        {
            if (File.Exists(path))
            {
                var options = JsonSerializer.Deserialize<DisplayOptions>(File.ReadAllText(path), Balance.Json);
                if (options is { Width: > 0, Height: > 0 } && Enum.IsDefined(options.Mode))
                {
                    ApplyDisplay(options);
                    return;
                }
            }
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            GD.PushWarning($"Display settings could not be read. {error.Message}");
        }
        if (window.Mode == Window.ModeEnum.Windowed) ApplyDisplay(_displayOptions);
    }

    private void ShowDisplaySettings()
    {
        var body = CampaignPanel("Display", 250, 154);
        var window = GetWindow();
        var mode = DisplayPicker(body, "Window mode");
        mode.AddItem("Windowed");
        mode.AddItem("Maximized");
        mode.AddItem("Fullscreen (borderless)");
        mode.Select((int)(window.Mode switch
        {
            Window.ModeEnum.Maximized => DisplayMode.Maximized,
            Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen => DisplayMode.Fullscreen,
            _ => DisplayMode.Windowed
        }));

        var size = DisplayPicker(body, "Window size");
        Vector2I current = window.Mode == Window.ModeEnum.Windowed
            ? window.Size : new Vector2I(_displayOptions.Width, _displayOptions.Height);
        Vector2I available = WindowedSpace(window);
        var choices = DisplayPresets.Where(preset => preset.X <= available.X && preset.Y <= available.Y)
            .Append(current).Distinct().OrderBy(preset => (long)preset.X * preset.Y).ToArray();
        foreach (var choice in choices) size.AddItem($"{choice.X} × {choice.Y}");
        size.Select(Array.IndexOf(choices, current));
        var hint = Ui.Text(body, "", 14, Ui.Muted);
        hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        UpdateSizeOptions();
        mode.ItemSelected += _ => UpdateSizeOptions();

        var status = Ui.Text(body, "", 13, Ui.Gold);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        var actions = Ui.Row(body, 8);
        MenuButton(actions, "Apply", () =>
        {
            Vector2I requested = choices[size.Selected];
            ApplyDisplay(new DisplayOptions((DisplayMode)mode.Selected, requested.X, requested.Y));
            try
            {
                if (_persistDisplaySettings)
                    LocalJson.Write(ProjectSettings.GlobalizePath(DisplayFile), JsonSerializer.Serialize(_displayOptions, Balance.Json));
                status.Text = "Display settings applied.";
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error))
            {
                status.Text = $"Display settings applied for this session. {error.Message}";
            }
        }, true);
        MenuButton(actions, "Back", CampaignBack);

        void UpdateSizeOptions()
        {
            size.Disabled = mode.Selected != (int)DisplayMode.Windowed;
            hint.Text = size.Disabled ? "Uses the current monitor size." : "Drag the window edges for a custom size.";
        }
    }

    private static OptionButton DisplayPicker(Node parent, string label)
    {
        var row = Ui.Row(parent, 10);
        Ui.Text(row, label, 15).CustomMinimumSize = new Vector2(113, 0);
        var picker = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(picker);
        return picker;
    }

    private void ApplyDisplay(DisplayOptions options)
    {
        if (DisplayServer.GetName() == "headless") return;
        var window = GetWindow();
        _displayOptions = options;
        if (options.Mode == DisplayMode.Windowed)
        {
            var workArea = DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
            Vector2I available = WindowedSpace(window);
            Vector2I size = new(Math.Clamp(options.Width, 1, available.X), Math.Clamp(options.Height, 1, available.Y));
            bool restoringWindow = window.Mode != Window.ModeEnum.Windowed;
            window.Mode = Window.ModeEnum.Windowed;
            if (restoringWindow || window.Size != size || !workArea.Encloses(new Rect2I(window.Position, size)))
            {
                window.Size = size;
                window.Position = workArea.Position + (workArea.Size - size) / 2;
            }
            _displayOptions = options with { Width = size.X, Height = size.Y };
        }
        else window.Mode = options.Mode == DisplayMode.Maximized ? Window.ModeEnum.Maximized : Window.ModeEnum.Fullscreen;
    }

    private static Vector2I WindowedSpace(Window window)
    {
        Vector2I screen = DisplayServer.ScreenGetUsableRect(window.CurrentScreen).Size;
        Vector2I frame = window.Mode == Window.ModeEnum.Windowed ? window.GetSizeWithDecorations() - window.Size : new Vector2I(16, 48);
        return new Vector2I(Math.Max(1, screen.X - Math.Max(frame.X, 8)), Math.Max(1, screen.Y - Math.Max(frame.Y, 32)));
    }
}
