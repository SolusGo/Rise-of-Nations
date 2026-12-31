namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? AthleticsPreview(int number)=>number switch
    {
        361=>"Train a pair of forwards and backs. Exploit space or play through contact against the rival defence.",
        362=>"Promote rival wrestlers, track title defences and balance performance against audience expectations.",

        364=>"Build endurance and footwork, qualify for a timed entry and choose a technical or sustained climb.",
        365=>"Develop separate sprint, javelin and distance competitors and record their personal bests.",
        366=>"Service the pool and improve four stroke specialists and relay changeovers.",
        367=>"Choose a surface, manage recovery between tournament dates and earn ranking points.",
        368=>"Select a net specialist and a rear-court partner. Improve coordination or compete in singles.",
        369=>"Rotate four specialist roles and choose quick attacks or defensive coverage.",
        370=>"Read an opponent’s technique and counter with a loop, block or defensive chop.",
        _=>null
    };
}
