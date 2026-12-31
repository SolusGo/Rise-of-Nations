namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? AbsurdPreview(int number)=>number switch
    {
        751=>"Collect forms A, B and C to issue time-limited repair or teaching permits.",
        752=>"Hear a named resident's complaint. Act before five days pass or risk further dissatisfaction.",
        753=>"Deliver written consultations through up to three independent local counters.",
        754=>"Invite four volunteers, arrange introductions and leave enough time for rest.",
        755=>"Challenge a district to finish a house and a road before its deadline.",
        756=>"Place archives, trade and works in separate districts. The capital still anchors logistics.",
        757=>"Prepare handovers between growers, public works and schools on a published cycle.",
        758=>"Keep a chain of completed roads connected for three consecutive inspections.",
        759=>"Count ordinary output or daily work until ten thousand small achievements accumulate.",
        760=>"Register named requests and serve the oldest applicant first.",
        761=>"Answer optional appeals for rest, company and meals with personal help or volunteers.",
        762=>"Compare new achievements by competing residents. Only a clear winner enters the chronicle.",
        763=>"Complete guided lessons using actual buildings, roads and daily output.",
        764=>"Prepare for rising opposition, manage rival relations and recover from failed defences.",
        765=>"Explain increasingly odd events with help from the calendar office, canteen and post.",
        _=>null
    };
}
