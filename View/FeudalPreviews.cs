namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? FeudalPreview(int number)=>number switch
    {
        121=>"Grant two territories to living vassals. Muster regional troops every third day or negotiate cash exemptions.",
        122=>"Assign different households to provision, mine and guard the hold. Keep their stores full when production falls.",
        123=>"Bind a noble family to a service contract. Choose military or civil duties and preserve obligations through inheritance.",
        124=>"Commission a frontier commander. Grant building or defence powers and offset the pressure for a permanent local command.",
        125=>"Endow a squire, inspect equipment, then exchange land revenue for actual armed service.",
        126=>"Negotiate short work rotations with a manor household. Improve the estate while avoiding collective refusal.",
        127=>"Lease a trading district against a merchant bond. Build real public infrastructure before the concession expires.",
        128=>"Choose whether a religious chapter, a town council or both control the next estate income.",
        129=>"Install individual castellans in halls, towers and gates. Link their posts and keep the beacons operational.",
        130=>"Seek three territorial seals for tax or trade charters. Each baron judges terms against personal circumstances.",
        131=>"Negotiate timber tribute locally, or manage payments and autonomy through diplomatic vassalage.",
        132=>"Finance agricultural holdings from a mortgage, collect rents after production and find a living heir to the estate.",
        133=>"Confirm a working settler’s title after continuous residence. Expand the town during the development term.",
        134=>"Arrange a provincial muster, move troops to each district and settle disagreements over shared defence.",
        135=>"Assemble vassals during a crisis, elect a temporary high lord and decide when to return emergency powers.",
        _=>null
    };
}
