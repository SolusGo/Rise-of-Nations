namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? DystopiaPreview(int number)=>number switch
    {
        581=>"Allocate three grants between rival departments. Excluding a ministry creates a lasting feud.",
        582=>"Every processed batch adds forms. Simplify rules and recruit relief staff before queues grow.",
        583=>"Develop housing for the benefit of a founder and redistribute dividends to poorer residents.",
        584=>"Check an imperfect forecast against observed production. Accept it or override the model.",
        585=>"Stamp single-use cards and honour them with actual meals before they expire.",
        586=>"Consolidate inner homes into dense districts and relieve social pressure with courtyards.",
        587=>"Extend emergency restrictions or allow ordinary rules to resume as fatigue rises.",
        588=>"Publish measured satisfaction or a flattering estimate and reconcile it with actual residents.",
        589=>"Choose rest or intensive schedules for a volunteer and watch their fatigue and resistance.",
        590=>"Rank experienced workers and pay a premium while the result remains current.",
        591=>"Develop a selected house in four increasingly expensive tiers with maintenance obligations.",
        592=>"Fulfil rising orders in alternating materials. Reset expectations at the cost of public trust.",
        593=>"Issue real household credit. Restructure escalating obligations while protecting basic income.",
        594=>"Automate routine requests and personally resolve the exceptional cases the system misses.",
        595=>"Deliver three materials in order before the scheduled deadlines. Interruptions break the plan.",
        _=>null
    };
}
