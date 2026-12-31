namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? KinPreview(int number)=>number switch
    {
        101=>"Invite two families and settle competing claims before the talks expire.",
        102=>"Survey a remote claim and decide between shared ground and exclusive tenure.",
        103=>"Use timber to insulate permanent places or store fuel against demand.",
        104=>"Build capacity for spring rain, irrigate or divert water before overflow.",
        105=>"Pledge a force, deploy support workers and meet the inspection deadline.",
        106=>"Choose an elder and copy their lessons before handing on the office.",
        107=>"Appoint a senior representative and a steward for an orderly handover.",
        108=>"Invite two contenders. Choose whether to back a favourite.",
        109=>"Survey hunting grounds, limit the catch and let pressured herds recover.",
        110=>"Rotate rights across both sides of the capital and allow fallow periods.",
        111=>"Maintain a crossing and check that its settlement has capital access.",
        112=>"Entrust a family record to a living custodian and settle its obligations.",
        113=>"Mark a local grove, then manage logging conflicts at the boundary.",
        114=>"Arrange an exchange and maintain consent while both households participate.",
        115=>"Nominate the next season’s representative before the office rotates.",
        116=>"Assemble citizens at the capital or provide satellite camps to widen attendance.",
        117=>"Select a waystation and prepare extra supply packs for winter.",
        118=>"Watch the coast, repair nearby ships or agree a temporary fishing closure.",
        119=>"Appoint a storyteller and a listener. Preserve verses before they fade.",
        120=>"Choose a bearer. Give real gold and decide whether to waive the return.",
        _=>null
    };
}
