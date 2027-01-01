using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

// Keep a real Button for input, shortcuts and the accessible design name.
// Build the small material line once. Only a change in supply or lock state
// needs to redraw it when the campaign refreshes.
internal sealed class DesignTile
{
    internal readonly Button Button;
    private readonly HBoxContainer _costs;
    private readonly Label _lock;
    private readonly ColorRect _pin;
    private readonly TextureRect _art;
    private readonly List<(Resource Material, float Cost, Label Amount)> _prices = [];
    private bool? _locked;
    private static readonly (string State, StyleBoxFlat Style)[] Skins =
    [
        ("normal", Skin("#203439","#354b4e")),
        ("hover", Skin("#30494b","#d2b276")),
        ("pressed", Skin("#1a5048","#92d6b8")),
        ("hover_pressed", Skin("#235b50","#afe5c1")),
        ("disabled", Skin("#132428","#253b3e"))
    ];

    private static StyleBoxFlat Skin(string fill, string edge)
    {
        var skin = Ui.ButtonSkin(new(fill), new(edge), 7, 3);
        skin.ContentMarginLeft = 43;
        skin.ContentMarginBottom = 22;
        return skin;
    }

    internal DesignTile(Button button, BuildingKind kind, Dictionary<Resource,float> cost)
    {
        Button = button;
        button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        button.CustomMinimumSize = new(183,48);
        button.Alignment = HorizontalAlignment.Left;
        button.AddThemeFontSizeOverride("font_size",14);
        Ui.Emphasize(button);
        button.ClipText = true;
        button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        button.ToggleMode = true;
        foreach (var (state, skin) in Skins) button.AddThemeStyleboxOverride(state, skin);
        _art = new TextureRect
        {
            Texture = Heraldry.Icon(Heraldry.Symbol(kind), 29),
            Position = new(7,9), MouseFilter = Control.MouseFilterEnum.Ignore
        };
        button.AddChild(_art);
        _costs = Ui.Row(button,3);
        _costs.Position = new(43,24);
        foreach (var (material, price) in cost.Take(3))
        {
            Heraldry.Mark(_costs,material.ToString(),15);
            var amount = Ui.Text(_costs, $"{price:0.#}", 13, Ui.Muted);
            _prices.Add((material,price,amount));
        }
        if (cost.Count > 3) Ui.Text(_costs,$"+{cost.Count-3}",12,Ui.Gold);
        if (cost.Count == 0) Ui.Text(_costs,"No cost",13,Ui.Muted);
        _lock = Ui.Text(button,"",12,Ui.Gold);
        Ui.Trim(_lock);
        _lock.AnchorRight = 1;
        _lock.OffsetLeft = 43;
        _lock.OffsetRight = -6;
        _lock.OffsetTop = 25;
        _lock.OffsetBottom = 44;
        _pin = new ColorRect { Color = Ui.Gold, MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new(2, 7), Size = new(3, 34), Visible = false };
        button.AddChild(_pin);
    }

    internal void Update(Nation nation, string? requirement, bool pinned)
    {
        _pin.Visible = pinned;
        bool locked = requirement != null;
        if (_locked != locked)
        {
            _lock.Visible = locked;
            _costs.Visible = !locked;
            _art.Modulate = locked ? new("#9aa8aabd") : Colors.White;
            _locked = locked;
        }
        if (locked)
        {
            _lock.Text = requirement!;
            return;
        }
        foreach (var (material, cost, amount) in _prices)
        {
            double stock = material == Resource.Gold ? nation.Treasury : nation.Amount(material);
            var colour = stock < cost ? Ui.Red : Ui.Muted;
            if (amount.GetThemeColor("font_color") != colour) amount.AddThemeColorOverride("font_color",colour);
        }
    }
}
