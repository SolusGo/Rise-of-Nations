namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? EducationPreview(int number)=>number switch
    {
        267=>"Seat senior faculty and reconcile research and humanities grants.",
        268=>"Measure access from real homes and extend the route at a hauling cost.",
        269=>"Balance paid places with bursaries for low-income learners.",
        270=>"Keep a resident housed, rested and fed, then arrange an alumni visit.",
        271=>"Fill a real vacancy with a trained civilian and verify their first shift.",
        272=>"Supervise leadership exercises with an adult volunteer and schedule rest.",
        273=>"Give a regional cohort time to study between ordinary responsibilities.",
        274=>"Connect a working mentor with a novice and keep them close through training.",
        275=>"Connect two halls and circulate bound discoveries among local readers.",
        276=>"Move the lecturer to the district to teach the class in person.",
        277=>"Arrange a research partnership and welcome an overseas visiting fellow.",
        278=>"Choose a means-tested applicant by need or aptitude and pay them directly.",
        279=>"Call a student election over affordable housing and research grants.",
        280=>"Help an idle, experienced adult move to a new profession.",
        _=>null
    };
}
