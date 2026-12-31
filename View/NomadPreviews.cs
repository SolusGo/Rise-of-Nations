namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private static string? NomadPreview(int number)=>number switch
    {
        501=>"Supply an outlying research camp through three observation days. Winter triples heating costs.",
        502=>"Balance water capacity, summer demand and travel time between real trading destinations.",
        503=>"Move development outward. Request harvest or building priorities where local government permits.",
        504=>"Move a mobile clinic or archive between seasonal host buildings.",
        505=>"Negotiate temporary access to food or storage sites under a consenting steward.",
        506=>"Bring two households together at a fresh pasture. Husbandry requires healthy adult horses.",
        507=>"Move the reigning sovereign to a second court for public works or diplomatic services.",
        508=>"Elect a destination by majority and dispatch two representatives before the mandate expires.",
        509=>"Negotiate fresh pasture and escort a real herd transfer under husbandry.",
        510=>"Supply a mobile stall and trade directly with real households without building a market.",
        511=>"Exchange two days of teaching for a spare bed and local provisions.",
        512=>"Send an artisan to produce replacement parts and repair damaged settlements using local materials.",
        513=>"Keep an actual shelter applicant and companion together until a safe bed is reached.",
        514=>"Move between productive docks as fish availability and seasonal rights change.",
        515=>"Schedule a single volunteer to visit three distant cultural destinations in sequence.",
        _=>null
    };
}
