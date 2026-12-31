namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? CollectivePreview(int number)=>number switch
    {
        81=>"Bargain with shop stewards. Leave room above the treasury reserve for daily wage settlements.",
        82=>"Let members invest in equipment or vote to divide realised earnings among low-paid members.",
        83=>"Set a two-year food quota, monitor net production and release surplus to local households.",
        84=>"Buy public stakes for civic construction and license independent businesses to support trade.",
        85=>"Bring timber and iron into production together. Assist unions when supplies fall out of step.",
        86=>"Choose a regional delegate and bring a food or works request to the host governor.",
        87=>"Give land rights to households without a home and organise labour before the harvest.",
        88=>"Compare real trade receipts against workshop output. Invest net revenues in public care.",
        89=>"Turn electoral backing into a time-limited pledge. Fund a service before the mandate expires.",
        90=>"Charter a pantry. Protect a reserve and sign households for reachable servings.",
        91=>"Link working factories and pool service credits before completed batches create maintenance debt.",
        92=>"Register households for fuelwood. Publish the queue and serve it from available local stock.",
        93=>"Register builders before a public project finishes. Transfer earned credits or redeem care.",
        94=>"Commission a regional food schedule and switch to timber when national production favours wood.",
        95=>"Nominate citizen proposals, win a production vote and deliver the target before funding expires.",
        96=>"Negotiate a dispatch office, connect two enterprises and monitor both for disruption.",
        97=>"Guarantee spare beds. Support construction when a shortage slows population growth.",
        98=>"Maintain food coverage and a staffed clinic. Fund mobile care when local services are missing.",
        99=>"Lower workshop entry requirements through automation. Reopen access when capacity allows.",
        100=>"Connect willing donors to poorer households. Rest volunteers between intertown visits.",
        _=>null
    };
}
