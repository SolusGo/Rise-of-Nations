namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? CommercePreview(int number)=>number switch
    {
        203=>"Carve seasonal toy collections from local wood. Meet demand from households with children and donate surplus stock.",
        204=>"Commission original books from willing authors, publish with local supplies and enrol staffed reading rooms.",
        205=>"Negotiate cultivation contracts with three independent farm managers. Keep growers working and meet productive shifts.",
        206=>"Fund care studies, maintain approval through independent audits and provide vouchers to willing patients.",
        207=>"Register a community brand. Source packaging locally and adapt the collection to customers’ cultural preferences.",
        208=>"Build a relay network and sell access within range. Extend subscriptions when a local relay fails.",
        209=>"Build a reserve and insure against future weather disasters. Pay verified losses from the reserve.",
        210=>"Register habitable estates and respond to occupancy, vacancy and residents’ incomes.",
        211=>"Have civic and industrial divisions bid for active construction. Meet deadlines without replacing the assigned crew.",
        212=>"Finance astronomy and book orbital services with research partners. Three staffed launch shifts release escrow.",
        213=>"License original stories to theatre and print divisions. Stage a joint premiere without exhausting your audience.",
        214=>"Sponsor athletes, collect feedback during timed trials and turn local materials into improved equipment.",
        _=>null
    };
}
