namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? OutlawPreview(int number)=>number switch
    {
        466=>"Elect a camp speaker and negotiate a voluntary pact. Hunger, occupation and loyalty affect renewal.",
        467=>"Seek a consenting witness and obtain independent corroboration near a hearing venue.",
        468=>"Pay two captains from actual export receipts. Retain a public share at the cost of crew confidence.",
        469=>"Bid for certification on domestic ruins. Only materials actually salvaged after the award count.",
        470=>"Settle abstract trade disputes before domestic pressure spills into foreign relations.",
        471=>"Choose fictional assignments based on member morale, trust and proximity. Earn the three seals.",
        472=>"Balance concessions to the Pine and River delegations while keeping their shared table stocked.",
        473=>"Manage unofficial turnover under changing meal availability, debt service and prices.",
        474=>"Choose independent crews at a common home port and sail both to a second base through Fleet.",
        475=>"Schedule voluntary points bouts with daily fitness checks and a championship rivalry.",
        _=>null
    };
}
