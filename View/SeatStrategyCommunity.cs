namespace Sovereign.View;

public sealed partial class Game
{
    private static (string Approach,string Tradeoff,string Check)? CommunityStrategy(int id)=>id switch
    {
        182=>(
            "Enable diplomacy, appoint a liaison and secure a defensive alliance. Each home watch adds two loyalty, up to 100.",
            "An active plan gives +12% to fortification work and −6% to trade. Covering a second district needs a separate watch.",
            "Halt a paid, supplied soldier inside the shown radius for three reviews. If time runs out, publish the inquiry."),
        189=>(
            "Enable diplomacy and request military access from a defensive ally. Halt a supplied soldier near the host for three reviews.",
            "The mandate gives +12% recovery and −6% trade. Aid costs three gold and adds eight fatigue to a helper without adding attendance.",
            "Keep the host town visible, both nations at peace and both treaties active. Renew lost access before taking a new mandate."),
        454=>(
            "Serve ten meals for the honour. A shared supper serves two guests at once. The first five servings build national happiness.",
            "A volunteer saves one kitchen credit but takes 14 fatigue. The two portions keep for two serving days instead of three.",
            "Rotate nearby cooks below 55 fatigue. If both portions are about to spoil, hold a shared supper while the pot is full."),
        464=>(
            "Check for hungry, underfed, unhoused or poor residents before cooking. Priority meals boost recovery. Serve five for the honour.",
            "Spend one extra credit and both portions to feed two nearby households at hunger 10 or above and ease four pressure.",
            "If the guest list is empty, send a relief round. It checks the national roll and keeps the portion if nobody qualifies."),
        537=>(
            "Find a keeper. With Food enabled, scout wildlife within 90 m of the capital. Each of the first five rescues adds 2.5% foraging.",
            "Care costs two food and two gold. Risk another two food and one gold on monitoring for a temporary 8% scouting bonus.",
            "For both monitoring days, keep the original keeper available, meals at 95% or better and any enrolled wildlife in sight."),
        538=>(
            "Collect donations before care. Completed placements raise happiness. Report a sponsored case for a temporary 8% recovery bonus.",
            "A willing donor gives one gold to cover the two-gold care fee. You still need two surplus food and three days of care.",
            "With Food enabled, find wildlife within 90 m of the capital. Report while the sponsor and keeper are still available."),
        _=>null
    };
}
