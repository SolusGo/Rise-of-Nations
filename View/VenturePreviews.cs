namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? VenturePreview(int number)=>number switch
    {
        215=>"Craft scarce pieces. Control supply and prices without exhausting household savings.",
        216=>"Install a reaper or a hauling cart on a working farm and replace worn parts.",
        217=>"Licence a regional operator and approve a canteen or bistro.",
        218=>"Set the reserve on tools or timber. Bidders need enough for daily expenses.",
        219=>"Audit the largest backlog and meet the contract deadline.",
        220=>"Fill a real staffing vacancy and see the candidate through probation.",
        221=>"Assign a fit soldier and maintain a local presence for the contracted days.",
        222=>"Combine matched wings and controls for an experimental aircraft.",
        223=>"Complete a treaty delivery by sea before the end of the arrival window.",
        224=>"Balance the two creative teams and bring a named production to its premiere.",
        225=>"Acquire operating rights, pay integration costs and coordinate three subsidiaries.",
        _=>null
    };
}
