namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? HealthPreview(int number)=>number switch
    {
        281=>"Match a willing tutor and student. Complete supervised reviews at the capital before the graduation deadline.",
        282=>"Register an intake desk and a specialist. Maintain access to both sites while a referral is active.",
        283=>"Compare regional needs and send preventative visits to underserved communities.",
        284=>"Fund emergency teams for actual injuries and weather warnings. Allow the team to rest between calls.",
        285=>"Support injured residents and offer suitable vacancies. A successful return requires real work at the site.",
        286=>"Send a mobile clinic volunteer to outlying settlements. Actual arrivals improve local welfare.",
        287=>"Organise a pair of free volunteers to escort a willing patient to an operating care point.",
        288=>"Fund livestock and wildlife welfare in Food campaigns. Prioritise visible animals under pressure.",
        289=>"Invite residents on a break to rest or join a support circle. Give the facilitator time off.",
        290=>"Agree a daily service commitment with a resident delegate. Staffing and treasury reserves determine delivery.",
        _=>null
    };
}
