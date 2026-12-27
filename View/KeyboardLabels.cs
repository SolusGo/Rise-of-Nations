using Godot;

namespace Sovereign.View;

public sealed partial class Game
{
    // Commands and saved bindings use physical positions. Refresh the visible
    // labels together, including the active editor, without reopening a menu.
    private sealed record KeyboardLabels(int Index, string Name, Dictionary<Key, string> Labels)
    {
        internal static int ActiveIndex => DisplayServer.GetName() == "headless" ? -1 : DisplayServer.KeyboardGetCurrentLayout();

        internal static KeyboardLabels Read()
        {
            int index = ActiveIndex;
            if (index < 0 || index >= DisplayServer.KeyboardGetLayoutCount())
                return new(index, "System", []);
            string name = DisplayServer.KeyboardGetLayoutName(index);
            return Create(index, string.IsNullOrWhiteSpace(name) ? "System" : name, DisplayServer.KeyboardGetLabelFromPhysical);
        }

        internal static KeyboardLabels Create(int index, string name, Func<Key, Key> label)
        {
            var labels = GroupChoices.Where(key => (long)key <= 126)
                .ToDictionary(key => key, key => PrintedKey(key, label(key)));
            // Some layouts give two positions the same character. Identify
            // both by position instead of showing two identical menu items.
            foreach (var duplicates in labels.GroupBy(pair => pair.Value).Where(g => g.Count() > 1))
                foreach (var (physical, printed) in duplicates)
                    labels[physical] = $"{printed} ({OS.GetKeycodeString(physical)})";
            return new(index, name, labels);
        }

        internal string Label(Key key, bool positions = false) =>
            !positions && Labels.TryGetValue(key, out string? label) ? label : OS.GetKeycodeString(key);
    }

    private KeyboardLabels _keyboard = null!;
    private bool _keyboardDirty;
    private bool _showPositions;
    private Action? _refreshMenuKeys;

    private string KeyName(Key physical) => _keyboard.Label(physical, _showPositions);

    private void CheckKeyboardLayout()
    {
        if (!_keyboardDirty && _keyboard.Index == KeyboardLabels.ActiveIndex) return;
        _keyboardDirty = false;
        SetKeyboardLabels(KeyboardLabels.Read());
    }

    private void SetKeyboardLabels(KeyboardLabels labels)
    {
        _keyboard = labels;
        _refreshMenuKeys?.Invoke();
        _hud?.RefreshShortcuts();
    }
}
