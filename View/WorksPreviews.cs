namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? WorksPreview(int number)=>number switch
    {
        311=>"Choose a staffed mine or quarry. Earn a concession with recorded output and arbitrate rival claims.",
        312=>"Bid on live construction sites. Watch crews and deliveries, then renegotiate or meet the deadline.",
        313=>"Build a fuel reserve and prioritise interrupted electricity users within reach of staffed generators.",
        314=>"Fire stone and timber into glass. Choose house glazing or research lenses and refit worn kilns.",
        315=>"Contract a fresh foundry batch, then spend nearby steel on structural works before the deadline.",
        316=>"Match forestry concessions to construction demand, rotate harvests and restore forest cover.",
        317=>"Survey local relief for heat, manage pressure and prepare voluntary evacuations to safe shelters.",
        318=>"Select a working factory and set shifts and maintenance intervals. Automatic service needs local tools.",
        319=>"Pair a foundry with a nearby toolworks. Complete real batches in sequence for a hauling bonus.",
        320=>"Inspect idle home-port vessels. Confirm retirement separately to land crew and reclaim usable timber.",
        _=>null
    };
}
