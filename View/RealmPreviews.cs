namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? RealmPreview(int number)=>number switch
    {
        611=>"Pair a guardian with an injured resident. Complete visits and hold a vigil to honour the vow.",
        612=>"Choose an original inscription and carve it onto a matching home, farm or defensive building.",
        613=>"Channel scarce resonance into individual settlements and manage loyalty in competing districts.",
        614=>"Spend one of two embers after defeat. Restore a custodian, a hall and two council sittings.",
        615=>"Turn a resident’s wish for housing, food, learning or belonging into a temporary national project.",
        616=>"Reflect tax, reform and law changes in a second model parliament. Reconcile confidence with trust.",
        617=>"Accumulate seasonal shadows and choose the hour to sustain a veil of influence.",
        618=>"Stock real timber before winter. Sustain heating in a staffed hall through the cold season.",
        619=>"Store sunlight and weigh the public legitimacy of a rite against workshop productivity.",
        620=>"Monitor staffed workshops at night and spend lanterns during the full moon.",
        621=>"Keep the names and occupations of deceased citizens alive through volunteer narration.",
        622=>"Represent stone, water, hills and iron through four distinct landscape schools.",
        623=>"Protect visible wildlife populations and sustain a bond through non-invasive observation.",
        624=>"Sustain an elevated watch at high staffed towers with local stone and workshop anchors.",
        625=>"Save moments to accelerate a single staffed building improvement. Vent surplus to avoid overflow.",
        _=>null
    };
}
