namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? RevolutionPreview(int number)=>number switch
    {
        551=>"Seek a permanent home in a safe inhabited district while defending council recognition.",
        552=>"Restore public sittings and select the voting procedure for a national leadership election.",
        553=>"Turn enthusiasm into service guarantees. A Commonwealth transition remains optional.",
        554=>"Supply actual occupied districts. Resume civilian services after occupation ends.",
        555=>"Consult represented caucuses and seek a real legislative vote under existing constitutional rules.",
        556=>"Rotate two consenting stewards through productive days at a real agricultural site.",
        557=>"Vote for production or safety with employees of working institutions.",
        558=>"Elect a student delegate and fund instruction or submit an education act.",
        559=>"Draft an electoral clause and a new government. Adoption requires a separate constitutional decision.",
        560=>"Secure a peaceful witness and maintain national food, authority and reserves.",
        561=>"Nominate a successor under appointment rules and schedule the transfer of power.",
        562=>"Collect testimony at surviving institutions to endorse a return to a previous government.",
        563=>"Track real public grants, service receipts and unsupported amounts through an independent hearing.",
        564=>"Trust a noncapital governor to choose a local priority and maintain that mandate.",
        565=>"Bring feuding represented groups to the table and preserve calm through a joint settlement.",
        _=>null
    };
}
