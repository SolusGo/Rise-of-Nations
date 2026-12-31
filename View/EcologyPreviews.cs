namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? EcologyPreview(int number)=>number switch
    {
        536=>"Protect a visible woodland, allow limited harvesting, then close it for four days.",
        537=>"Select a keeper to shelter wildlife. Protected groups are excluded from national hunts.",
        538=>"Accept voluntary donations and finance a three-day animal placement.",
        539=>"Reduce local timber output under six or twelve-day land agreements.",
        540=>"Build a visitor shelter, control group sizes and restore worn habitat.",
        541=>"Close a planting area through six growing days. Mulch keeps it growing in winter.",
        542=>"Invest in seasonal measures in the region with the most residents.",
        543=>"Allocate a shared seasonal water budget between households and fields.",
        544=>"Monitor a factory connected to a dock by open water. Fund pollution cleanup.",
        545=>"Measure the proportion of sites near the settlement centre and inspect industrial pollution.",
        546=>"Connect staffed mills to nearby workshops. Three commissioning shifts unlock lower emissions.",
        547=>"Protect adjacent forests while limiting timber extraction along the connected corridor.",
        548=>"Treat industrial pollution and pass an air quality assessment in six days.",
        549=>"Measure changes in industrial pollution under expansion or conservation policies.",
        550=>"Set a hunting closure and protect livestock breeding stocks before the seasonal inspection.",
        _=>null
    };
}
