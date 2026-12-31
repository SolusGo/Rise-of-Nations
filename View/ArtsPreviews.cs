namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? ArtsPreview(int number)=>number switch
    {
        401=>"Choose a district, cut textile samples and fit residents to establish local preferences.",
        402=>"Cast a crew. Balance outdoor weather delays against the timber cost of a soundstage.",
        403=>"Preserve domestic historical records and rotate exhibitions under a custodian.",
        404=>"Pair an instructor with a pupil across three national performance traditions.",
        405=>"Respond to seasonal audience preferences by rewriting or rehearsing a play.",
        406=>"Pay a writer directly and provide timber for editions across literary movements.",
        407=>"Equip a consenting touring performer. Secure real land routes between venues and arrange treaty publicity.",
        408=>"Rehearse four specialist roles, then choose between chamber and grand staging.",
        409=>"Assign two rooms to different artists and present their joint movement before work accumulates.",
        410=>"Train a trio. Perform a familiar style sooner or introduce a new tradition.",
        411=>"Work through storyboarding, illustration and editing with a three-person creative team.",
        412=>"Record actual recent milestones. Develop and print the plates before their subjects fade.",
        _=>null
    };
}
