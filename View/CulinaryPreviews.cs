namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? CulinaryPreview(int number)=>number switch
    {
        442=>"Schedule baking shifts, choose regional loaves and reserve flour and fuel.",
        443=>"Build a sourcing relationship, then balance seasonal preferences against extra roasting fuel.",
        444=>"Train an apprentice, test ingredient combinations and serve mastered recipes to residents.",
        445=>"Collect actual milk and decide between cheese, butter or insulation before summer spoilage.",
        446=>"Set catch quotas and close stressed shoals. Classic campaigns recognise productive dock seasons.",
        447=>"Sample a blend at a busy market or contract a premium shipment against a real grain agreement.",
        448=>"Choose a venue and cultivate district tastes through consecutive gatherings.",
        449=>"Store a productive harvest, seal the casks in summer and choose an early release or a long reserve.",
        450=>"Choose a fixed recipe and keep an uninterrupted run of rapid orders.",
        451=>"Train a chef and match a complex menu to a resident critic’s preferences.",
        452=>"Issue permits and reposition stalls according to observed crowds.",
        453=>"Dispatch a mobile kitchen along real routes to feed waiting residents.",
        _=>null
    };
}
