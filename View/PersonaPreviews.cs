namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? PersonaPreview(int number)=>number switch
    {
        682=>"Alternate food, civic and research challenges. The required score rises after each set of wins.",
        683=>"With diplomacy, catch a larger nation while maintaining meals. Practise housing plans locally.",
        684=>"With diplomacy, challenge one visible foreign leader across two reigns. Practise harvests locally.",
        685=>"Teach a pupil in person, then track genuine appointments to the cabinet or public office.",
        686=>"Build original prototypes from local timber and demonstrate them at a working production site.",
        687=>"Investigate related sources before preserving real campaign events in an eight-volume history.",
        688=>"Commit timber to an early vision. Pay for and staff the new facility before its deadline.",
        689=>"Learn distinct adaptive skills by sustaining recovery from hunger, political crisis or injury.",
        690=>"Test rulings against real meals, housing or treasury reserves. Each upheld decision leaves a tradeoff.",
        691=>"Expand a diplomatic congress from two to four foreign partners. The full goal needs five nations.",
        692=>"Combine the leader’s own wealth with public venue funding for voluntary local causes.",
        693=>"Link productive plots to neighbouring homes and public buildings through new gardens.",
        694=>"Secure a hearing, sustain public confidence and pass a real law through normal procedures.",
        695=>"Build a personal history from an origin tale and four different national achievements.",
        _=>null
    };
}
