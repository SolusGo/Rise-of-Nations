namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? CharactersPreview(int number)=>number switch
    {
        669=>"Alternate national challenges. A winning streak leaves less time to complete each new objective.",
        670=>"Build a philosophy of care or civic duty through decisions about food, public spending and construction.",
        671=>"Recruit a research assistant and balance competing claims while studying three disciplines.",
        672=>"Guide the leader to real resource landscapes. Protect provisions and record each discovery in the national history.",
        673=>"Invest personal wealth in a trading apprentice and build a dynasty through real market receipts.",
        674=>"Study recorded engagements. Turn combat experience into a national doctrine while maintaining food and payroll.",
        675=>"Offer redress to another nation and sustain three peaceful days. Declaring war ends the settlement.",
        676=>"Play bounded token draws with visible odds, mandatory breaks and free recovery. Tokens cannot be purchased or cashed out.",
        677=>"Document craftsmanship, a real import and an actual discovery in a personal collection.",
        678=>"Certify buildings to demanding standards. Active inspections slow construction but teach long-term repair skills.",
        679=>"Build a show around a recent national event. Choose between entertaining locals and political satire.",
        680=>"Plan residential courts, linked streets or civic squares around an existing focal building. Inspect two new works on site.",
        681=>"Build a practice wall, balance training with recovery and take the leader through increasingly difficult routes.",
        _=>null
    };
}
