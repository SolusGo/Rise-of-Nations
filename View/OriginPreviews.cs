namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? OriginPreview(int number)=>number switch
    {
        656=>"Choose the builder or scholar path and publish a chapter from a real accomplishment.",
        657=>"Prepare a six-day treasury reserve or a conditional harvest drive before a crisis strikes.",
        658=>"Record campaigns and new settlements, then invest in local reconciliation.",
        659=>"Pay for limited protection from old age and witness new generations. Succession still applies.",
        _=>null
    };
}
