namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? HospitalityPreview(int number)=>number switch
    {
        454=>"Pool voluntary contributions, stock the kitchen and serve supper before the pot spoils.",
        455=>"Reserve a room for a named traveller and cover both evening meals.",
        456=>"Buy seasonal seafood and serve it within the freshness window.",
        457=>"Combine vegetables, beans and nuts in a balanced meal.",
        458=>"Source cocoa on a deadline. Combine milk, sugar and optional nuts to fill luxury orders.",
        459=>"Match freezer reserves to summer demand. Melted portions cannot be sold.",
        460=>"Preserve surplus ingredients in jars and fulfil future contracts.",
        461=>"Contract with an active farm and cook fresh produce after a productive shift.",
        462=>"Invite two citizens to prepare dishes from actual stocks. Judge skill and variety.",
        463=>"Establish a research pact before serving a partner menu under an exchange agreement.",
        464=>"Collect donations, prepare soup and serve hungry, unhoused and low-income citizens first.",
        465=>"Provision civic receptions, military messes and ceremonial dinners before service.",
        _=>null
    };
}
