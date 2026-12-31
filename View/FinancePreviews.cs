namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? FinancePreview(int number)=>number switch
    {
        226=>"Hold backed deposits, approve a borrower and recover credit when local development produces materials.",
        227=>"Auction physical lots to residents. The winning household pays the second bid or the reserve.",
        228=>"Match note issuance to household demand. Excess circulation undermines industrial growth.",
        229=>"Split capital between timber, agriculture and roads. Real output determines portfolio income.",
        230=>"Let credit members vote for housing or food and finance a chosen district’s response.",
        231=>"Pool premiums, verify home damage and population losses and compensate the affected household.",
        232=>"Underwrite overseas bills against treaty deliveries or crewed ships carrying actual cargo.",
        233=>"Advance wages to infrastructure contractors and recover the loan on completed roads or housing.",
        234=>"Trade producer shares at prices driven by production and trust. Buyers need real savings.",
        235=>"Borrow from households and maintain a sinking fund for principal and interest at maturity.",
        236=>"Organise local savings circles and rotate grants among participating households.",
        237=>"Finance inventors with timber and gold. Demanding equity terms require more evidence of success.",
        238=>"Invest surplus treasury funds across long production cycles and hedge the risk of shortages.",
        239=>"Connect workers’ contributions to pension payments as citizens reach retirement age.",
        240=>"Negotiate forward prices and delivery windows. Supply real goods or forfeit margin.",
        _=>null
    };
}
