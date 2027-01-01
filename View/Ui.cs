using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

internal static class Ui
{
    public static readonly Color Gold = new("#f3cf8b");
    public static readonly Color Paper = new("#f5f2e8");
    public static readonly Color Muted = new("#afc5c6");
    public static readonly Color Green = new("#8ae0b7");
    public static readonly Color Red = new("#ff9d88");
    public static readonly Color Ink = new("#0b191e");
    public static readonly Color Edge = new("#425655");
    private static readonly Color Panel = new("#0e1c21fc");
    private static readonly SystemFont Sans = new() { FontNames = ["Segoe UI", "Arial"] };
    private static readonly SystemFont Strong = new() { FontNames = ["Segoe UI", "Arial"], FontWeight = 600 };
    private static readonly SystemFont Serif = new() { FontNames = ["Georgia", "Cambria"] };
    private static Theme? _theme;

    public static Theme Theme() => _theme ??= CreateTheme();

    private static Theme CreateTheme()
    {
        var theme = new Theme { DefaultFont = Sans, DefaultFontSize = 15 };
        theme.SetColor("font_color", "Label", Paper);
        foreach (string type in new[] { "Button", "OptionButton", "CheckButton", "CheckBox" })
        {
            theme.SetColor("font_color", type, Paper);
            theme.SetColor("font_hover_color", type, new("#fff0c7"));
            theme.SetColor("font_pressed_color", type, new("#fff3d0"));
            theme.SetColor("font_hover_pressed_color", type, Colors.White);
            theme.SetColor("font_disabled_color", type, new("#91a5a9"));
            theme.SetColor("font_focus_color", type, Gold);
            theme.SetStylebox("normal", type, ButtonSkin(new("#22363b"), new("#384f52")));
            theme.SetStylebox("hover", type, ButtonSkin(new("#31494b"), new("#c6ad77")));
            theme.SetStylebox("pressed", type, ButtonSkin(new("#18564f"), new("#77c5aa")));
            theme.SetStylebox("hover_pressed", type, ButtonSkin(new("#23665b"), new("#a3e5c8")));
            theme.SetStylebox("disabled", type, Style(new("#18292e"),new("#273b3e"),1,8,5));
            theme.SetStylebox("focus", type, Style(Colors.Transparent,Gold,1,8,5));
        }
        theme.SetStylebox("normal", "LineEdit", Style(new("#091518"), Edge,1,11,7));
        theme.SetStylebox("focus", "LineEdit", Style(Colors.Transparent, Gold,1,11,7));
        theme.SetColor("font_color", "LineEdit", Paper);
        theme.SetColor("font_placeholder_color", "LineEdit", Muted);
        theme.SetColor("caret_color", "LineEdit", Gold);
        theme.SetColor("selection_color", "LineEdit", new("#316663"));
        theme.SetStylebox("panel","TooltipPanel",Frame(new("#091518"),new("#aa905e"),13,10));
        theme.SetColor("font_color","TooltipLabel",Paper);
        theme.SetStylebox("panel","PopupMenu",Frame(new("#112326"),new("#967c50"),8,6));
        theme.SetStylebox("hover","PopupMenu",Style(new("#24514d"),Edge,1,4,3));
        theme.SetColor("font_color","PopupMenu",Paper);
        theme.SetColor("font_hover_color","PopupMenu",Gold);
        theme.SetConstant("v_separation","PopupMenu",7);
        foreach (string type in new[] { "VScrollBar", "HScrollBar" })
        {
            theme.SetStylebox("scroll",type,Style(new("#071214"),Colors.Transparent,0,4,4));
            theme.SetStylebox("grabber",type,Style(new("#678986"),Colors.Transparent,0,4,4));
            theme.SetStylebox("grabber_highlight",type,Style(new("#95bdb5"),Colors.Transparent,0,4,4));
            theme.SetStylebox("grabber_pressed",type,Style(Gold,Colors.Transparent,0,4,4));
        }
        theme.SetStylebox("background","ProgressBar",Style(new("#071618"),Colors.Transparent,0,0,0));
        theme.SetStylebox("fill","ProgressBar",Style(new("#60c6ad"),Colors.Transparent,0,0,0));

        var track = Style(new("#061516"),Edge,1,0,2);
        var filled = Style(new("#d2ae6d"),Gold,1,0,2);
        theme.SetStylebox("slider","HSlider",track);
        theme.SetStylebox("grabber_area","HSlider",filled);
        theme.SetStylebox("grabber_area_highlight","HSlider",filled);
        return theme;
    }

    internal static StyleBoxFlat ButtonSkin(Color fill, Color border, int x=8, int y=5)
    {
        var style=Style(fill,border,1,x,y);
        style.SetCornerRadiusAll(4);
        return style;
    }

    internal static StyleBoxFlat Frame(Color fill, Color border, int x, int y)
    {
        var style=Style(fill,border,1,x,y);
        style.SetCornerRadiusAll(6);
        style.ShadowSize=7;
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
        panel.AddThemeStyleboxOverride("panel", Frame(transparent ? new Color("#0b191eea") : Panel, Edge, 13, 10));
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
            Emphasize(button);
            button.AddThemeColorOverride("font_focus_color", Ink);
            button.AddThemeStyleboxOverride("normal", ButtonSkin(new Color("#e9c88a"), new("#fbe1a6"), 10, 7));
            button.AddThemeStyleboxOverride("hover", ButtonSkin(new Color("#ffdc96"),new("#fff1bc"),10,7));
            button.AddThemeColorOverride("font_hover_color", new Color("#1a2630"));
            button.AddThemeColorOverride("font_color", new Color("#192128"));
        }
        button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        button.Pressed += action;
        parent.AddChild(button);
        return button;
    }

    public static void Emphasize(Control control) => control.AddThemeFontOverride("font", Strong);

    public static Label Caption(Node parent, string text, Color? color = null)
    {
        var label = Text(parent, text, 12, color ?? Gold);
        Emphasize(label);
        label.VerticalAlignment = VerticalAlignment.Center;
        return label;
    }

    public static void Trim(Label label)
    {
        label.ClipText = true;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
    }

    public static PanelContainer Inset(Node parent, Color fill, int x, int y)
    {
        var box = new PanelContainer();
        box.AddThemeStyleboxOverride("panel", Style(fill,Colors.Transparent,0,x,y));
        parent.AddChild(box);
        return box;
    }

    public static void Quiet(Button button)
    {
        button.AddThemeStyleboxOverride("normal", Style(Colors.Transparent, Colors.Transparent, 0, 7, 4));
        button.AddThemeColorOverride("font_color", new("#c3d6d5"));
    }

    public static void Tab(Button tab)
    {
        Quiet(tab);
        var active = Style(new("#423b28"), Gold, 0, 7, 4);
        active.BorderWidthBottom = 2;
        active.SetCornerRadiusAll(2);
        tab.AddThemeStyleboxOverride("pressed", active);
        tab.AddThemeStyleboxOverride("hover_pressed", active);
        tab.AddThemeColorOverride("font_pressed_color", Gold);
        tab.AddThemeColorOverride("font_hover_pressed_color", Colors.White);
        tab.ToggleMode = true;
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
