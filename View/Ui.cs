using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

internal static class Ui
{
    public static readonly Color Gold = new("#efc982");
    public static readonly Color Paper = new("#f4ecda");
    public static readonly Color Muted = new("#a9c1ca");
    public static readonly Color Green = new("#8cdbb4");
    public static readonly Color Red = new("#f29682");
    private static readonly Color Panel = new("#101f2cf8");
    private static readonly Color Border = new("#9b8051");
    private static readonly SystemFont Sans = new() { FontNames = ["Segoe UI", "Arial"] };
    private static readonly SystemFont Serif = new() { FontNames = ["Georgia", "Cambria"] };

    public static Theme Theme()
    {
        var theme = new Theme { DefaultFont = Sans, DefaultFontSize = 15 };
        theme.SetColor("font_color", "Label", Paper);
        foreach(string type in new[]{"Button", "OptionButton"})
        {
            theme.SetColor("font_color", type, Paper);
            theme.SetColor("font_hover_color", type, new Color("#fff3c8"));
            theme.SetColor("font_pressed_color", type, new Color("#13202c"));
            theme.SetColor("font_hover_pressed_color", type, new Color("#13202c"));
            theme.SetColor("font_disabled_color", type, new Color("#899ca5"));
            theme.SetStylebox("normal", type, ButtonSkin(new("#203744"),new("#47626e")));
            theme.SetStylebox("hover", type, ButtonSkin(new("#314e59"),Gold));
            theme.SetStylebox("pressed", type, ButtonSkin(new("#e3bd78"),new("#ffdc90")));
            theme.SetStylebox("hover_pressed", type, ButtonSkin(new("#f6d492"),new("#ffe4a1")));
            theme.SetStylebox("disabled", type, Style(new("#152632"),new("#2e4351"),1,8,5));
            theme.SetStylebox("focus", type, Style(Colors.Transparent,Gold,1,8,5));
        }
        theme.SetStylebox("normal", "LineEdit", Style(new("#0a1824"),new("#526673"),1,11,7));
        theme.SetStylebox("focus", "LineEdit", Style(Colors.Transparent, Gold,1,11,7));
        theme.SetStylebox("panel","TooltipPanel",Frame(new("#0c1d2c"),Gold,11,8));
        theme.SetColor("font_color","TooltipLabel",Paper);
        theme.SetStylebox("panel","PopupMenu",Frame(new("#102333"),new("#967c50"),6,4));
        theme.SetStylebox("hover","PopupMenu",Style(new("#345564"),Gold,1,4,3));
        theme.SetColor("font_color","PopupMenu",Paper);
        theme.SetStylebox("background","ProgressBar",Style(new("#0b1722"),new("#415664"),1,0,0));
        theme.SetStylebox("fill","ProgressBar",Style(new("#60b7a5"),Colors.Transparent,0,0,0));
        var track=Style(new("#0d1c28"),new("#405660"),1,0,2);
        var filled=Style(new("#cca462"),new("#f8d99b"),1,0,2);
        theme.SetStylebox("slider","HSlider",track);
        theme.SetStylebox("grabber_area","HSlider",filled);
        theme.SetStylebox("grabber_area_highlight","HSlider",filled);
        return theme;
    }

    internal static StyleBoxFlat ButtonSkin(Color fill, Color border, int x=8, int y=5)
    {
        var style=Style(fill,border,1,x,y);
        style.SetCornerRadiusAll(4);
        style.ShadowSize=1;
        style.ShadowColor=new("#00070f70");
        style.ShadowOffset=new(0,1);
        return style;
    }

    internal static StyleBoxFlat Frame(Color fill, Color border, int x, int y)
    {
        var style=Style(fill,border,1,x,y);
        style.ShadowSize=5;
        style.ShadowColor=new("#03091180");
        style.ShadowOffset=new(0,3);
        return style;
    }

    internal static void Accent(Button button)
    {
        button.AddThemeStyleboxOverride("pressed",ButtonSkin(new("#155048"),new("#74d7b2")));
        button.AddThemeStyleboxOverride("hover_pressed",ButtonSkin(new("#22685c"),new("#afe5c1")));
        button.AddThemeColorOverride("font_pressed_color",new("#c6f8d7"));
        button.AddThemeColorOverride("font_hover_pressed_color",Colors.White);
    }

    public static StyleBoxFlat Style(Color fill, Color edge, int thickness, int horizontal, int vertical)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = edge, CornerRadiusTopLeft = 5, CornerRadiusTopRight = 5,
            CornerRadiusBottomLeft = 5, CornerRadiusBottomRight = 5, ContentMarginLeft = horizontal, ContentMarginRight = horizontal,
            ContentMarginTop = vertical, ContentMarginBottom = vertical };
        box.SetBorderWidthAll(thickness);
        return box;
    }

    public static CourtPanel Card(Control parent, float ax, float ay, float bx, float by,
        float left, float top, float right, float bottom, bool transparent = false)
    {
        var panel = PanelCard(parent, transparent);
        panel.AnchorLeft = ax; panel.AnchorTop = ay; panel.AnchorRight = bx; panel.AnchorBottom = by;
        panel.OffsetLeft = left; panel.OffsetTop = top; panel.OffsetRight = right; panel.OffsetBottom = bottom;
        return panel;
    }

    public static CourtPanel PanelCard(Control parent, bool transparent = false)
    {
        var panel = new CourtPanel { MouseFilter = transparent ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop };
        panel.AddThemeStyleboxOverride("panel", Frame(transparent ? new Color("#0f202ee8") : Panel, Border, 13, 10));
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
            button.AddThemeStyleboxOverride("normal", ButtonSkin(new Color("#e4be7b"), new("#fbe1a6"), 10, 7));
            button.AddThemeStyleboxOverride("hover", ButtonSkin(new Color("#ffdc96"),new("#fff1bc"),10,7));
            button.AddThemeColorOverride("font_hover_color", new Color("#1a2630"));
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
