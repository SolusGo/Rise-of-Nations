namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? EnterprisePreview(int number)=>number switch
    {
        191=>"Bid against rival architects for a district commission, then deliver real roads, houses or civic buildings.",
        192=>"Build and improve a vehicle platform using local materials. Contract for freight service or military support.",
        193=>"Cut physical textiles into seasonal collections. Match prices to household budgets before fashions change.",
        194=>"Invite rival households to sponsor expeditions. Successful sponsors can influence legislative caucuses.",
        195=>"Integrate administrative programmes, resolve compatibility conflicts and fund continuing support.",
        196=>"Open two foreign branches. Maintain separate capital, saleable consignments and repatriation accounts.",
        197=>"Choose product roadmaps, build prototypes and test successive generations with working residents.",
        198=>"Place a counter in a district, price actual stock and track sales, unsatisfied demand and local satisfaction.",
        199=>"Distribute short-lived foods from a real depot. In physical economies, assign idle haulers to replenish a second centre.",
        200=>"Specify frames and upholstery, build furniture from local inputs and sell to occupied households.",
        201=>"Register spare guest beds, set rates and welcome domestic or international guests when trade routes permit.",
        202=>"Advance from mechanical teaching aids to consumer electronics. Balance quality testing, sales and warranty costs.",
        _=>null
    };
}
