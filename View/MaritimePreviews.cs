namespace Sovereign.View;
internal sealed partial class NationDesigner
{
    private static string? MaritimePreview(int number)=>number switch
    {
        516=>"Select a hull class and negotiate launch terms. A matching crewed vessel must leave the appointed yard.",
        517=>"Offer merchant access through diplomacy and welcome real maritime imports through a free port.",
        519=>"Promote sailors after verified patrol, escort or port-defence service within a naval theatre.",
        520=>"Fit a mobile council to a civilian vessel and hold sessions at successive working ports.",
        521=>"Charter two working ports to share commercial privileges after a fresh maritime shipment.",
        522=>"Seat island residents and hold local ballots on autonomy and common trade.",
        523=>"Fuel navigation lights and guide returning ships from beyond the coverage radius.",
        524=>"Commit timber to reserve kits for working commercial or military dockyards.",
        525=>"License a pearl bed, regulate crewed collection and close the grounds to restore their health.",
        526=>"Chart a waterway between upper and lower terminals and alternate occupied transport runs.",
        527=>"Transition a historical whaling fleet into conservation research with real offshore return voyages.",
        528=>"Register onboard cargo for a domestic delivery and unload it at a second working harbour.",
        529=>"Chart new coordinates under the campaign’s visibility rules, then bring the navigator home.",
        530=>"Register a crewed relief ship and follow actual survivors through boarding and safe landing.",
        531=>"Alternate civilian and naval service slots while respecting active slipway projects.",
        532=>"Coordinate service vessels at visible fishing grounds and record verified national landings.",
        533=>"Complete three distinct sea observations and return to a staffed coastal station.",
        534=>"Train ship engineers through two dockside lessons followed by a sea trial and return.",
        535=>"Coordinate staffed harbours and community services in isolated island settlements.",
        _=>null
    };
}
