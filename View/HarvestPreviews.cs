namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? HarvestPreview(int number)=>number switch
    {
        301=>"Pledge a district’s harvest to external markets. Clear quotas with actual surplus and protect household meals.",
        302=>"Pair cereal fields with restorative crops to increase fertility or use mulch to repair exhausted soil.",
        303=>"Monitor fields for failure. Preserve distinct seed lines and spend them to restore affected plots.",
        304=>"Feed registered livestock and auction only animals above the breeding reserve.",
        305=>"Link two farm districts. Allocate alternating water rights, resolve priority and dredge canals.",
        306=>"Build a heated enclosure and budget fuel for winter. Store actual vegetables and roots.",
        307=>"Survey slopes, commission retaining walls and repair erosion after bad weather.",
        308=>"Manage timber beds in sheltered cellars and balance moisture against summer evaporation.",
        309=>"Pair an experienced grower with a willing trainee. A graduate can lead the next cohort.",
        310=>"Celebrate seasonal surpluses without touching protected food or ignoring current consumption.",
        _=>null
    };
}
