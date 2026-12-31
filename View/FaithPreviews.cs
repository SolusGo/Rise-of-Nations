namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? FaithPreview(int number)=>number switch
    {
        151=>"Set a foundation and pay for local stone. Successive patrons inherit the work.",
        152=>"Guide a retreat, then decide whether to teach scholarship or service.",
        153=>"Elect a delegate and seek joint assent to lower the threshold for ordinary laws.",
        154=>"Choose a measurable prediction about meals, shelter or discoveries.",
        155=>"Secure consent from every attending community before the meeting ends.",
        156=>"Commit to a ceiling on wage tax or to daily bread. Repair any breach.",
        157=>"Protect a collection when damage or a weather warning threatens the vault.",
        158=>"Invite a willing cook and supply nearby hungry residents from real food stores.",
        159=>"Equip a journey and bring the head of government to a settlement.",
        160=>"Balance rally fatigue with support and a succession plan.",
        161=>"Pack local wood into kits before predicting a national emergency.",
        162=>"Plan and observe an equinox or solstice on the right day.",
        163=>"Close the capital sanctuary to harvesters and renew care each season.",
        164=>"Commemorate a known household or a named member of the national archive.",
        165=>"Invite co-chairs from two communities and agree on a shared public service.",
        _=>null
    };
}
