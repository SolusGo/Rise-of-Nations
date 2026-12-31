namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? TransitPreview(int number)=>number switch
    {
        331=>"Schedule domestic locomotives and earn concessions from actual freight receipts or passenger arrivals.",
        332=>"Set up foreign ticket partnerships and coordinate real ground or air transfers to a domestic hub.",
        333=>"Send an idle volunteer to a real address and earn payment only on punctual arrival.",
        334=>"Hire a carrier or watch a standing freight route. Trucks and carts must deliver actual loads.",
        335=>"Match a paying household, a volunteer driver and a hired cart for a journey to a public building.",
        336=>"Schedule home-to-work travel support. Pay for attendance on accessible routes with real employees.",
        337=>"Set a cargo window and unload a sealed timber manifest from a crewed vessel to an owned berth.",
        338=>"Send hand-carried letters between a real household and institutions. The addressee determines political goodwill.",
        339=>"Dredge a navigable channel and allocate alternating pilot slots between ports.",
        340=>"Reinforce a connected span of roads and maintain access through inspections and passage agreements.",
        _=>null
    };
}
