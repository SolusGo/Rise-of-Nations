using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static class NationText
{
    public static IEnumerable<(string Value, string Name, bool Benefit)> Effects(NationPolicy policy) =>
        Effects(effect => effect == NationEffect.Happiness ? policy.Adjustment(effect) : policy.Factor(effect) - 1);

    public static IEnumerable<(string Value, string Name, bool Benefit)> Effects(NationRule rule) =>
        Effects(effect => rule.Effects.GetValueOrDefault(effect));

    public static string EffectName(NationEffect effect) => effect switch
    {
        NationEffect.Construction => "Construction speed",
        NationEffect.Food => "Food yield",
        NationEffect.Materials => "Raw material yield",
        NationEffect.Trade => "Market income",
        NationEffect.Storage => "Stockpile capacity",
        NationEffect.Growth => "Birth rate",
        NationEffect.Training => "Training speed",
        NationEffect.Damage => "Military damage",
        NationEffect.Upkeep => "Military upkeep",
        NationEffect.Influence => "Territorial influence",
        NationEffect.TaxDiscontent => "Tax discontent",
        NationEffect.Happiness => "Happiness target",
        NationEffect.Research => "Research speed",
        NationEffect.Industry => "Factory speed",
        NationEffect.Recovery => "Daily healing",
        NationEffect.Housebuilding => "House construction",
        NationEffect.Fortification => "Defence construction",
        NationEffect.Roadworks => "Road construction",
        NationEffect.Repairs => "Repair speed",
        NationEffect.Timber => "Wood yield",
        NationEffect.Quarrying => "Stone yield",
        NationEffect.IronMining => "Iron yield",
        NationEffect.Archery => "Archer damage",
        NationEffect.Infantry => "Infantry damage",
        NationEffect.TowerDamage => "Watchtower damage",
        NationEffect.March => "Troop movement",
        NationEffect.Hauling => "Loaded civilian speed",
        NationEffect.Shipbuilding => "Shipbuilding speed",
        NationEffect.Sailing => "Sailing speed",
        NationEffect.Foraging => "Wild food yield",
        NationEffect.Siege => "Structure damage",
        NationEffect.FarmBuilding => "Farm construction",
        NationEffect.CivicBuilding => "Civic construction",
        NationEffect.Harvest => "Field and pasture yield",
        NationEffect.Scouting => "Scout movement",
        _ => throw new ArgumentOutOfRangeException(nameof(effect))
    };

    // Show the difference between playable rates, including any extra
    // links to the traits already in the draft. Happiness uses points.
    public static string DraftChange(NationPolicy current,NationPolicy proposed)
    {
        var changes=Effects(effect=>effect==NationEffect.Happiness
            ? proposed.Adjustment(effect)-current.Adjustment(effect)
            : proposed.Factor(effect)-current.Factor(effect));
        return string.Join("\n",changes.OrderByDescending(item=>item.Benefit)
            .Select(item=>$"{item.Name}   {item.Value}"));
    }

    public static string Summary(NationRule rule) =>
        string.Join("  ·  ", Effects(rule).Select(item => $"{item.Value} {item.Name.ToLowerInvariant()}"));

    public static string Pair(GovernmentRule rule)
    {
        return string.Join(" · ", Effects(effect => rule.PairBonus.GetValueOrDefault(effect))
            .Select(bonus => $"{bonus.Value} {bonus.Name.ToLowerInvariant()}"));
    }

    private static IEnumerable<(string Value, string Name, bool Benefit)> Effects(Func<NationEffect, float> adjustment)
    {
        foreach (var effect in Enum.GetValues<NationEffect>())
        {
            float value = adjustment(effect);
            if (Math.Abs(value) < 0.0001f)
                continue;
            yield return (effect == NationEffect.Happiness ? value.ToString("+0;-0") : value.ToString("+0%;-0%"),
                EffectName(effect),
                effect is NationEffect.Upkeep or NationEffect.TaxDiscontent ? value < 0 : value > 0);
        }
    }

    public static Label Paragraph(Node parent, string text, int size = 14, Color? color = null)
    {
        var label = Ui.Text(parent, text, size, color ?? Ui.Muted);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label;
    }

    public static void EffectList(Node parent, NationPolicy policy)
    {
        var effects = Effects(policy).ToArray();
        if (effects.Length == 0)
        {
            Ui.Text(parent, "Standard rates", 14, Ui.Muted);
            return;
        }
        foreach (var (value, name, benefit) in effects)
        {
            var line = Ui.Row(parent);
            Ui.Text(line, name, 14);
            Ui.Space(line);
            Ui.Text(line, value, 14, benefit ? Ui.Green : Ui.Red);
        }
    }

    public static VBoxContainer Section(Node parent, float width, Color? edge = null)
    {
        var card = new PanelContainer
        {
            CustomMinimumSize = new Vector2(width, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        card.AddThemeStyleboxOverride("panel", Ui.Style(new Color("#162b39"), edge ?? new Color("#47616b"), 1, 15, 12));
        parent.AddChild(card);
        return Ui.Column(card, 7);
    }
}
