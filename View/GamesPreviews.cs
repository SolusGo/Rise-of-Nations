namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? GamesPreview(int number)=>number switch
    {
        391=>"Put two creators on a limited budget. Cut scope or share credit with a patron.",
        392=>"Run training simulations, repair worn equipment and link a staffed school for advanced trials.",
        393=>"Write cooperative or rival rules and meet every four days to keep a community game alive.",
        394=>"Select four competitors for a knockout tournament. Invite a foreign team to the exhibition.",
        395=>"Pair a coach and student. Develop strategy and execution in supervised sessions.",
        396=>"Book the hall, announce a title and welcome foreign visitors before the season changes.",
        397=>"Recover original games from local records or the release catalogues of friendly studios.",
        398=>"Meet a citizen’s brief by completing a new farm or house before the deadline.",
        399=>"Have two citizens propose and review temporary rules trading research against construction.",
        400=>"Choose rapid or strategy games, adjust ratings and reward the leader each season.",
        _=>null
    };
}
