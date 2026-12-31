namespace Sovereign.View;
internal sealed partial class NationDesigner
{
    private static string? ExilePreview(int number)=>number switch
    {
        476=>"Send a willing envoy to a frontier workplace. Weigh a longer commercial agreement against a riskier trip.",
        477=>"Negotiate an alliance and pledge civic service to secure a pardon for a displaced chapter.",
        478=>"Balance two family branches and nominate a real heir through the existing succession rules.",
        479=>"Bring displaced adults and local hosts together for voluntary meetings, housing support and language practice.",
        480=>"Observe supplied home guards under private or joint contracts. Preserve recognition without replacing orders.",
        481=>"Hear fictional disputed claims and seek independent statements before paying restitution to real residents.",
        482=>"Host a fictional neighbourhood market. Balance actual attendance and political pressure under different charters.",
        483=>"Pledge real freight deliveries to isolated districts and restore local loyalty by meeting the commitment.",
        484=>"Restore family standing by documenting national achievements and seeking independent endorsements.",
        485=>"Suspend fictional private dues and verify real employment to transition into lawful enterprise.",
        _=>null
    };
}
