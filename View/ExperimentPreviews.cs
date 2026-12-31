namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? ExperimentPreview(int number)=>number switch
    {
        737=>"Copy a previous Age’s craft into modern practice for a temporary benefit with a research cost.",
        738=>"Survey a new wing and meet changing material requirements before the plans expire.",
        739=>"Postpone a petition for a longer reward or risk adding a missed deadline to the backlog.",
        740=>"Draw an unlikely proposal and choose between a cautious model and a riskier demonstration.",
        741=>"Keep two willing members available through a timed committee session.",
        742=>"Count the national cats and provision a ceremonial court without drawing on citizen reserves.",
        743=>"Manage a single priority line and record real work against the first request.",
        744=>"Assign an influential citizen to markets or works and leave room to rest.",
        745=>"Save limited second chances to reroll losing festival draws.",
        746=>"Promote spending or reverse the target and accumulate a surplus before the deadline.",
        747=>"Alternate rested volunteers and find relief before exhaustion stops the shift.",
        748=>"Provision dining rooms from surplus food and expand as guests arrive.",
        749=>"Interview residents and extend the questionnaire as respondent fatigue allows.",
        750=>"Schedule a popular election and keep essential services running for the whole campaign.",
        _=>null
    };
}
