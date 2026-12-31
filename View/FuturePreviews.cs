namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? FuturePreview(int number)=>number switch
    {
        641=>"Take named explorers beyond successive survey radii before their commissions expire.",
        642=>"Offer voluntary roles in research and craft. Residents can withdraw if conditions worsen.",
        643=>"Move public services to a working civic host and keep it supplied.",
        644=>"Compare three recommendations against real food, production and welfare figures.",
        645=>"Deliver both material loads and coordinate national production to accelerate a great span.",
        646=>"Build four collector rings. Keep them aligned and allocate stored light to workshops.",
        647=>"Nominate a steward and commit real supplies to a simulated founding expedition.",
        648=>"Mirror a national event at two buildings. A surviving archive takes over after site loss.",
        649=>"Calibrate the observatory to record each of three rotating astronomical phenomena.",
        650=>"Reserve six gold for a year, then honour a promise to future teachers or households.",
        651=>"Convert timber or stone into a limited number of components and use each once.",
        652=>"Balance a simulated fleet between workshop and delivery shifts before maintenance.",
        653=>"Supply an outlying building for eight consecutive days to grant local autonomy.",
        654=>"Preserve local history and woodland. Share stewardship with a research partner.",
        655=>"Pilot service or industrial automation. Hold hearings to build public support.",
        _=>null
    };
}
