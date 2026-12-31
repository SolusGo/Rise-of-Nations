namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? ExamPreview(int number)=>number switch
    {
        266=>"Draft papers, examine a portfolio and commission a passing finalist before certification expires.",
        _=>null
    };
}
