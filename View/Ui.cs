using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

internal static class Ui
{
    public static readonly Color Gold = new("#dec18a");
    public static readonly Color Paper = new("#f1e5cb");
    public static readonly Color Muted = new("#aab5b3");
    public static readonly Color Green = new("#90c6a9");
    public static readonly Color Red = new("#f29682");
    private static readonly Color Panel = new("#162025f3");
    private static readonly Color Border = new("#746448");
    private static readonly SystemFont Sans = new() { FontNames = ["Segoe UI", "Arial"] };
    private static readonly SystemFont Serif = new() { FontNames = ["Georgia", "Cambria"] };

    public static Theme Theme()
    {
        var theme = new Theme { DefaultFont = Sans, DefaultFontSize = 15 };
        theme.SetColor("font_color", "Label", Paper);
        theme.SetColor("font_color", "Button", Paper);
        theme.SetColor("font_hover_color", "Button", Colors.White);
        theme.SetColor("font_pressed_color", "Button", new Color("#191e20"));
        theme.SetColor("font_disabled_color", "Button", new Color("#7b8585"));
        theme.SetStylebox("normal", "Button", Style(new Color("#28343a"), new Color("#54605b"), 1, 8, 5));
        theme.SetStylebox("hover", "Button", Style(new Color("#3e4947"), Gold, 1, 8, 5));
        theme.SetStylebox("pressed", "Button", Style(new Color("#d4b779"), Gold, 1, 8, 5));
        theme.SetStylebox("disabled", "Button", Style(new Color("#21292d"), new Color("#384348"), 1, 8, 5));
        theme.SetStylebox("focus", "Button", Style(Colors.Transparent, Gold, 1, 8, 5));
        theme.SetStylebox("normal", "LineEdit", Style(new Color("#11191e"), Border, 1, 11, 7));
        theme.SetStylebox("focus", "LineEdit", Style(Colors.Transparent, Gold, 1, 11, 7));
        return theme;
    }

    public static StyleBoxFlat Style(Color fill, Color edge, int thickness, int horizontal, int vertical)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = edge, CornerRadiusTopLeft = 5, CornerRadiusTopRight = 5,
            CornerRadiusBottomLeft = 5, CornerRadiusBottomRight = 5, ContentMarginLeft = horizontal, ContentMarginRight = horizontal,
            ContentMarginTop = vertical, ContentMarginBottom = vertical };
        box.SetBorderWidthAll(thickness);
        return box;
    }

    public static PanelContainer Card(Control parent, float ax, float ay, float bx, float by,
        float left, float top, float right, float bottom, bool transparent = false)
    {
        var panel = PanelCard(parent, transparent);
        panel.AnchorLeft = ax; panel.AnchorTop = ay; panel.AnchorRight = bx; panel.AnchorBottom = by;
        panel.OffsetLeft = left; panel.OffsetTop = top; panel.OffsetRight = right; panel.OffsetBottom = bottom;
        return panel;
    }

    public static PanelContainer PanelCard(Control parent, bool transparent = false)
    {
        var panel = new PanelContainer { MouseFilter = transparent ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop };
        panel.AddThemeStyleboxOverride("panel", Style(transparent ? new Color("#162025cf") : Panel, Border, 1, 13, 10));
        parent.AddChild(panel);
        return panel;
    }

    public static VBoxContainer Column(Node parent, int gap = 6)
    {
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", gap);
        parent.AddChild(box);
        return box;
    }

    public static HBoxContainer Row(Node parent, int gap = 6)
    {
        var box = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", gap);
        parent.AddChild(box);
        return box;
    }

    public static Label Text(Node parent, string text, int size = 15, Color? color = null, bool serif = false)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Paper);
        if (serif) label.AddThemeFontOverride("font", Serif);
        parent.AddChild(label);
        return label;
    }

    public static Button Button(Node parent, string text, Action action, string tooltip = "", bool primary = false)
    {
        var button = new Button { Text = text, TooltipText = tooltip, FocusMode = Control.FocusModeEnum.None };
        if (primary)
        {
            button.AddThemeStyleboxOverride("normal", Style(new Color("#d0b071"), Gold, 1, 10, 7));
            button.AddThemeColorOverride("font_color", new Color("#192128"));
        }
        button.Pressed += action;
        parent.AddChild(button);
        return button;
    }

    public static void Space(Node parent) => parent.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

    public static Control Layer(Node parent)
    {
        var layer = new Control { Theme = Theme(), MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(layer);
        layer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return layer;
    }

    public static void Clear(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    public static string Cost(Dictionary<Resource, float> cost) => string.Join("  ·  ", cost.Select(x => $"{x.Value:0} {x.Key.ToString().ToLowerInvariant()}"));
}
