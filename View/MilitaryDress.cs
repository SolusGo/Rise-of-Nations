using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class UnitView
{
    // Everything here is derived from the current simulation. There are
    // no per-person appearance IDs to save, migrate or keep in sync.
    private static readonly UnitKind[] Branches = Enum.GetValues<UnitKind>();
    private readonly Batch[] _coats = new Batch[Branches.Length];
    private readonly Batch[] _caps = new Batch[Branches.Length];
    private readonly Batch[] _mapTroops = new Batch[Branches.Length];
    private readonly List<Livery> _liveries = [];

    // Cloth, armour and ceremonial braid. The sixteen entries follow ages.json.
    private static readonly (Color Cloth, Color Plate)[] Periods =
    [
        (new("#866048"), new("#956240")), (new("#c4a776"), new("#a36b3f")),
        (new("#96502d"), new("#cc9348")), (new("#713b37"), new("#8e9291")),
        (new("#d4c8a3"), new("#b78851")), (new("#454a58"), new("#8999a4")),
        (new("#56314a"), new("#bdc8ce")), (new("#294453"), new("#b69a71")),
        (new("#282f51"), new("#615245")), (new("#68684d"), new("#737554")),
        (new("#575e49"), new("#495644")), (new("#414e56"), new("#526469")),
        (new("#3a464e"), new("#424a52")), (new("#24394a"), new("#9daeb3")),
        (new("#243449"), new("#c5cdd5")), (new("#383460"), new("#ded5ad"))
    ];

    // Embroidery and facing colour by government family. An individual
    // catalogue entry also determines the design on the breast and back.
    private static readonly Color[] Facings =
    [
        new("#ffca61"), new("#efe8cd"), new("#d99847"), new("#e36f43"),
        new("#b5bd78"), new("#e15841"), new("#64cedb"), new("#f6e0a5"),
        new("#74d7c0"), new("#e49cc7"), new("#ec9547"), new("#e7c469"),
        new("#bd574e"), new("#b49bea")
    ];

    private sealed class Livery
    {
        internal int Age, Serial;
        internal GovernmentGroup Family;
        internal Color Flag, Facing, Steel, Mantle, Plate, Reinforced;
        internal readonly Color[] Cloth = new Color[5];
        internal readonly Color[] Coats = new Color[5];
        internal readonly Color[] Ranks = new Color[5];

        internal void Update(int epoch, GovernmentGroup group, int number, Color banner)
        {
            int age = epoch is >= 1 and <= 16 ? epoch : 6;
            if (Age == age && Serial == number && Family == group && Flag == banner) return;
            Age = age;
            Family = group;
            Serial = number;
            Flag = banner;
            var period = Periods[age - 1];
            Facing = Facings[(int)group].Lerp(banner, .09f + number % 5 * .035f);
            Steel = period.Plate;
            Mantle = banner.Lerp(period.Cloth, .32f).Darkened(.1f);
            // 10-bit fractions remain exact in half precision instance buffers.
            float code = (age + (int)group * 32) / 1024f;
            float emblem = (number & 1023) / 1024f;
            Plate = new Color(Facing.SrgbToLinear(), code);
            Reinforced = new Color(Facing.SrgbToLinear(), code + .5f);
            for (int i = 0; i < 5; i++)
            {
                Cloth[i] = banner.Lerp(period.Cloth, .19f + i * .061f).Lerp(Facing, .052f);
                Coats[i] = new Color(Cloth[i].SrgbToLinear(), emblem);
                Ranks[i] = new Color(Cloth[i].Lerp(banner, .16f).SrgbToLinear(), code);
            }
        }
    }

    // Some founding profiles still use their older gameplay group. Match
    // their catalogue identity for dress without changing rules or saves.
    private static GovernmentGroup DressFamily(Government id, GovernmentRule rule) => id switch
    {
        Government.ConstitutionalMonarchy or Government.MountainHold => GovernmentGroup.Traditional,
        Government.CityState or Government.Charter or Government.ExilesCouncil
            or Government.UndergroundRepublic => GovernmentGroup.Civic,
        Government.ImperialBureaucracy or Government.Directorate or Government.RangerCompact => GovernmentGroup.Military,
        Government.Theocracy => GovernmentGroup.Faith,
        Government.SoftwareCooperative or Government.AuctionExchange => GovernmentGroup.Business,
        Government.ResearchCollective or Government.Meritocracy or Government.UniversitySenate => GovernmentGroup.Science,
        Government.AgrarianUnion or Government.Restaurant => GovernmentGroup.Food,
        Government.MiningSyndicate or Government.VolcanicEnclave or Government.RailwayCompany => GovernmentGroup.Industry,
        Government.GameStudio => GovernmentGroup.Competitive,
        Government.ShipwrightGuild or Government.FreePort or Government.PirateRepublic => GovernmentGroup.Maritime,
        _ => rule.Group
    };

    private static int RegisterNumber(Government id, GovernmentRule rule) =>
        rule.CatalogueNumber > 0 ? rule.CatalogueNumber : 800 + (int)id;

    private void UpdateLiveries()
    {
        var states = _sim.State.Nations;
        while (_liveries.Count < states.Count) _liveries.Add(new());
        for (int i = 0; i < states.Count; i++)
        {
            var profile = states[i].Profile!;
            var government = _sim.Rules.Nations.Governments[profile.Government];
            _liveries[i].Update(_sim.CurrentAge(i), DressFamily(profile.Government,government),
                RegisterNumber(profile.Government,government), _nations.Color(i));
        }
    }

    private void PrepareMilitaryDress(Node3D root)
    {
        var material = UnitModels.DressMaterial(Periods.Select(p => p.Plate.SrgbToLinear()).ToArray());
        foreach (var role in Branches)
        {
            int i = (int)role;
            var coat = UnitModels.MilitaryCoat(role, false);
            var cap = UnitModels.Headgear(role, false);
            _coats[i] = new(root, coat, material: material, animated: true);
            _caps[i] = new(root, cap, material: material, animated: true);
            _mapTroops[i] = new(root, UnitModels.MilitarySilhouette(role));
            _portraitModels.Add((_coats[i], coat, new Lazy<Mesh>(() => UnitModels.MilitaryCoat(role, true))));
            _portraitModels.Add((_caps[i], cap, new Lazy<Mesh>(() => UnitModels.Headgear(role, true))));
        }
    }
}
