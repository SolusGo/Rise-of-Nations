namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? SciencePreview(int number)=>number switch
    {
        241=>"Balance fellowships between soil and structural research. Publish joint findings before rivalry stops work.",
        242=>"Enrol unfinished construction in practical examinations. Deliver larger projects on time and in good condition.",
        243=>"Install observatories and maintain instruments through a twelve-reading campaign. Storms interrupt the watch.",
        244=>"Catalogue local woodland, forage and farm crops. Maintain a conservation garden with a willing steward.",
        245=>"Record visible topography. Verify sheets for public atlases or exchange navigation studies under a research pact.",
        246=>"Build lifting frames or seed drills. Run practical trials at staffed sites before licensing production.",
        247=>"Verify real work records and appoint technical experts whose competence matches their current employment.",
        248=>"Allocate observation capacity between light and motion. Require independent replication before publishing.",
        249=>"Document the architecture of campaign ruins, then reconstruct the original building at normal material cost.",
        250=>"Survey visible stone and iron deposits. Publish verified maps to guide mineral extraction.",
        251=>"Record local seasons, issue crop outlooks and fund protective measures when the public warning arrives.",
        252=>"Prepare a crewed civilian vessel for a coastal voyage. Record depths at three separate locations along its route.",
        253=>"Solve area and perimeter problems to unlock housing, fortification and farm layout grants.",
        _=>null
    };
}
