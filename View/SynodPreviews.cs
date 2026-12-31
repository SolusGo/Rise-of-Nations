namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? SynodPreview(int number)=>number switch
    {
        136=>"Interpret a mandate of provision, shelter or restraint. Keep it to rebuild spiritual authority.",
        137=>"Preserve real episodes of national history. Open a school of readers or claim archival privileges.",
        138=>"Open a staffed hospice, buy care kits and admit local travellers or wounded residents.",
        139=>"Assign a willing abbot. Build self-sufficiency before switching from cultivation to scholarship.",
        140=>"Read uncertain signs, then pay for a contingency against scarcity or civil unrest.",
        141=>"Link a guesthouse to a place of assembly and time a voluntary gathering with the seasonal calendar.",
        142=>"Debate the distribution of service funds. Amend a divisive reform before seeking a majority.",
        143=>"Gather witnesses for an heir. Recognition follows the actual successor to the throne.",
        144=>"Distribute patronage between three shrines. Keep one sanctuary from monopolising benefactors.",
        145=>"Commit local stone, then organise voluntary labour to complete a ceremonial complex in stages.",
        146=>"Convene senior electors. Build two-thirds support for the next pontiff or reopen nominations.",
        147=>"Train a volunteer. Agree a research partnership with a willing host before opening a cultural mission.",
        148=>"Invite residents to observe voluntary restrictions. Protect the group’s right to withdraw.",
        149=>"Recognise different service orders and rotate the chair to resolve competing priorities.",
        150=>"Build credibility through neutral observers, then broker peace talks between two other nations.",
        _=>null
    };
}
