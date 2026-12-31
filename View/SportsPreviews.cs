namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? SportsPreview(int number)=>number switch
    {
        371=>"Choose difficulty and drill execution. Fatigue and ambitious twists can cost the final.",
        372=>"Appoint a teacher, practise paired techniques and graduate a pupil into the next instructor.",
        373=>"Keep personal bests in two weight classes and allow time to recover after attempts.",
        374=>"Plan loops, survey hills and station water crews along the course.",
        375=>"Survey the breaks at a friendly dock. Depth, storms and seasons affect the competition.",
        376=>"Adjust slopes and lodging capacity to winter demand or finance off-season activity.",
        377=>"Combine rails, bowls and street gaps. Resurface worn facilities to reopen the park.",
        378=>"Route fairways across local terrain. Build nine holes for invitations and eighteen for majors.",
        379=>"Certify matching equipment and progress from twenty to sixty metres.",
        380=>"Qualify separate track, swimming and archery entrants for a national delegation.",
        _=>null
    };
}
