namespace Sovereign.View;
internal sealed partial class NationDesigner
{
    private static string? LeaguePreview(int number)=>number switch
    {
        351=>"Set the batting order and rotate pitchers in a five-game season. Three wins earn the pennant.",
        352=>"Choose a starting five, practice tactical plays and substitute a reserve to keep the team fresh.",
        353=>"Negotiate bouts by weight division. Train individual boxers and protect mandatory recovery between fights.",
        354=>"Stage a four-player round robin. Every game adjusts both players’ ratings.",
        355=>"Schedule a three-test tour. Set a total, defend it and rotate bowlers before the final deadline.",
        356=>"Choose specialist riders and manage team support through a sprint, a mountain pass and a time trial.",
        357=>"Develop academy prospects, fund domestic transfers and international loans and answer to supporters.",
        358=>"Manage two lines, physical exertion and seasonal ice through three-period hockey fixtures.",
        359=>"Design a chassis, pick lap pace and time pit stops to finish ahead without a breakdown.",
        360=>"Register a racehorse at a staffed pasture. Train for form, rest between starts and protect welfare.",
        _=>null
    };
}
