namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? UtopiaPreview(int number)=>number switch
    {
        566=>"Promise five-day standards for housing, meals and happiness. Ambitious pledges earn longer influence.",
        567=>"Find disadvantaged households, serve meals and verify access to housing and local services.",
        568=>"Propose negotiated peace and monitor non-aggression treaties to ease bilateral grievances.",
        569=>"Pair a teacher and a novice. Credit both when a real technology is completed.",
        570=>"Link occupied homes, productive farms and a woodland belt for construction benefits.",
        571=>"Stake legitimacy on a four-day referendum with a minimum daily happiness threshold.",
        572=>"Verify productivity gains before granting automatic workers up to a fifth of each day off.",
        573=>"Keep terms running for children, working adults and elders. Renew each age group.",
        574=>"Match willing neighbours with hungry households. Share a real pantry meal and protect reserves.",
        575=>"Publish discoveries under a research pact and fund local translations to maintain trust.",
        576=>"Protect creative time between automatic work cycles. Exhibit completed works for local audiences.",
        577=>"Support displaced arrivals in safe housing. Verify food and infrastructure over five days.",
        578=>"Monitor renewable food or visible wildlife and hold active factory pollution below the limit.",
        579=>"Match the most disadvantaged resident to a nearby volunteer and verify measurable recovery.",
        580=>"Pair visible volunteers from consenting treaty partners. Maintain up to four live international links.",
        _=>null
    };
}
