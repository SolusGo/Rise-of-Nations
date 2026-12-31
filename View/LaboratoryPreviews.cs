namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? LaboratoryPreview(int number)=>number switch
    {
        254=>"Test machinery on a healthy site before approving factory or handling automation.",
        255=>"Track local pollution through the seasons and restore damaged sites.",
        256=>"Compare strength under winter loads using real wood and stone.",
        257=>"Staff two farms equally and compare standing crop changes over time.",
        258=>"With wildlife enabled, follow visible animal groups without harvesting them.",
        259=>"Survey a forest for an ant colony and decide whether to close the grove to loggers.",
        260=>"Recover a find at a visible ruin and preserve its provenance.",
        261=>"Publish glossaries with local speakers and interpret for research partners.",
        262=>"Choose between civic duty and free inquiry after a public debate.",
        263=>"Fund an explorer and move them to the new survey marker.",
        264=>"Hear two named proposals and pay the winning citizen from the treasury.",
        265=>"Commission independent replication and adopt findings only when readings agree.",
        _=>null
    };
}
