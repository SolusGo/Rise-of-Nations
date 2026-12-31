namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? GamingPreview(int number)=>number switch
    {
        382=>"Design an original game. Test it with a second resident and fix defects before release.",
        383=>"Recruit a young adult, balance two skills with rest and promote graduates into a team.",
        384=>"Pair creators with overlapping audiences and choose between solo and joint shows.",
        385=>"Race against the clock using real food and timber output. No stockpile shortcuts.",
        386=>"Run two divisions, prepare challengers and settle promotion in a playoff.",
        387=>"Read the opponent's plan, commit reserves and apply a doctrine to the nation.",
        388=>"Open competing attractions and share local audiences between venues.",
        389=>"Choose efficient or high-performance hardware, source materials and manage heat.",
        390=>"Back an independent maker, negotiate release terms and pay the agreed royalties.",
        _=>null
    };
}
