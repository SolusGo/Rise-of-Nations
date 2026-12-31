namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? MandatePreview(int number)=>number switch
    {
        67=>"Train cadres or retain street councils. Feed households and hear veterans of the revolution before the next consolidation.",
        68=>"Rotate the chair between army, navy and guard. Service strength shapes how long each branch tolerates exclusion.",
        69=>"Extend the public watch or require warrants. Wider coverage improves scouting and risks a boycott.",
        70=>"Choose which towns receive charters. Circuit inspections can buy time while the capital retains direct control.",
        71=>"Guarantee a vulnerable settlement, finance relief and decide when to hand power back to its people.",
        72=>"Choose a single procedural code or temporary waivers. Clear real administrative workloads before graft spreads.",
        73=>"Bring organised opponents into government. Pass their bill or fund an alternative settlement before they walk out.",
        74=>"Queue food, timber and stone shifts. Actual output determines whether distribution meets the plan.",
        75=>"Build executive authority through hearings, then call additional sittings at the cost of legislative censure.",
        76=>"Name a provincial viceroy. Set a levy on their personal estate, audit arrears or return the revenue to the province.",
        77=>"Set ballot access and debate rules. Citizens can install a rival deputy, while restricted races fuel demands for reform.",
        78=>"Stake the president’s standing on food, treasury or housing promises. Each success raises the next target.",
        79=>"Cycle named civilians through defence training. Preserve their occupations and balance readiness against fatigue.",
        80=>"Train civil servants, then transfer spending, justice and defence in any order. Prevent a power vacuum between handovers.",
        _=>null
    };
}
