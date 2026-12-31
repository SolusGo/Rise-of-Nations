namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? LegionPreview(int number)=>number switch
    {
        166=>"Train archers at a professional school. Choose trial distance, supply ammunition and qualify named marksmen.",
        167=>"Choose an exposed frontier, station veteran companies and relieve them before fatigue erodes the line.",
        168=>"Integrate real gates, towers, walls and local defenders. Choose between a strong garrison and a secure perimeter.",
        169=>"Bind a named company to a vow. Maintain its station, provision it or send it on circuit without losing cohesion.",
        170=>"Bargain with wealthy civilian patrons over guard fees. Deliver coverage with a real company before the contract expires.",
        171=>"Register willing residents, purchase local equipment and muster temporary defenders without disturbing other workers.",
        172=>"Assign an escort to the ruler or deputy. Choose a close detail or wide screen, and qualify guards by attendance.",
        173=>"Commission a siege design, pay for physical prototypes and certify a field engineer through supervised practice.",
        174=>"Give active soldiers and veterans influence by rank or service length. Their votes determine a military mandate.",
        175=>"Send scouts into distinct sectors and maintain a reporting network without abandoning isolated patrols.",
        176=>"Select an officer candidate. Pass practical examinations in command or logistics using their actual company.",
        177=>"Stage a supplied company at home, sustain it beyond the frontier and bring it back before stores expire.",
        178=>"Link a veteran to a town, award privileges for completed service and balance pensions against civilian representation.",
        _=>null
    };
}
