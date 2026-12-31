namespace Sovereign.View;
internal sealed partial class NationDesigner
{
    private static string? NetworkPreview(int number)=>number switch
    {
        341=>"Choose priority roads and traffic classes. Pay local stone for resurfacing when heavy use wears them down.",
        342=>"Match domestic road and rail routes carrying the same goods. Count new deliveries in sequence.",
        343=>"Allocate a landing slot to a staffed runway and launch a civilian flight using a ready aircraft and fuel.",
        344=>"Schedule two willing neighbours for an escorted overland market visit. Both must arrive to build loyalty.",
        345=>"Send an existing transport between isolated shores with a willing civilian. Confirm each crossing.",
        346=>"Survey a railway between freight stations, inspect terrain costs and hand over an operational track.",
        347=>"Dispatch local bicycle mail, trade fatigue for range and maintain the bicycle between deliveries.",
        348=>"Match idle drivers to outstanding export orders. Fulfil contracts through real merchant deliveries.",
        349=>"Propose freight access, wait for consent and arrange shipments during a shared trade window.",
        350=>"Schedule a launched orbital freight pod to recover its iron at a distant powered spaceport.",
        _=>null
    };
}
