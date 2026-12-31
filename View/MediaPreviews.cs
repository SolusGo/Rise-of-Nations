namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? MediaPreview(int number)=>number switch
    {
        426=>"Report actual events, verify records and correct unchecked stories.",
        427=>"Pay a named creator and balance the schedule against contracts and returning viewers.",
        428=>"Divide available hours between entertainment and information before the schedule renews.",
        429=>"Choose a real mast site and extend the transmission radius to cover more towns.",
        430=>"Corroborate recorded controversies with a second source or withdraw an unsupported claim.",
        431=>"Choose a director, commission an account of a recorded event and edit the footage.",
        432=>"Offer verified public stories to solvent research partners. A sale requires a live bid.",
        433=>"Host evolving discussions and moderate overheated threads before they lock.",
        434=>"Match a host with named leaders and local guests. Allow time for editing.",
        435=>"Keep the presses running through reader appeals or accept sponsor obligations.",
        436=>"Secure rights, pay a local competitor and develop an audience for exhibition matches.",
        437=>"Prioritise towns with few staffed schools and reach volunteers within broadcast range.",
        438=>"Rotate correspondents among actual towns and cover jobs and regional development.",
        439=>"Prepare messages, conduct drills and respond to weather, hunger or low security.",
        440=>"Compare two distinct national records. Preserve their dates and sources in a volume.",
        _=>null
    };
}
