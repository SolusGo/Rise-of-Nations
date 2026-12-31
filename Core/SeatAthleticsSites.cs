using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] AthleticsSites()=>
    [
        new(361,"Rugby Training Ground",B.MeetingHouse,"Score a try with coordinated units","tries",E.Training),
        new(362,"Title Fighting Hall",B.MeetingHouse,"Present a championship contest","cards",E.Trade),
        new(364,"Lead Climbing Centre",B.School,"Complete a qualified final ascent","finals",E.Recovery),
        new(365,"Track and Field Stadium",B.School,"Place an athlete on the podium","medals",E.March),
        new(366,"Medley Training Pool",B.School,"Swim a qualifying relay","relays",E.Sailing),
        new(367,"Professional Tennis Centre",B.School,"Win a three-round title","titles",E.Influence),
        new(368,"Doubles Training Hall",B.School,"Win a doubles match","doubles",E.Research),
        new(369,"Rotational Volleyball Court",B.MeetingHouse,"Win a set in the current rotation","sets",E.Hauling),
        new(370,"Technical Racket Hall",B.School,"Win a table tennis rubber","rubbers",E.Scouting)
    ];
}

internal static class SeatAthleticsRules
{
    internal static int Places(int number)=>number switch{361 or 366 or 369=>4,362 or 368=>2,365=>3,_=>1};
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid sporting roster for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        foreach(var entry in s.Accounts)Check(entry.Value>=0);
        Check(R("debrief")<=(long)R("wins")+R("losses"));
        Limit("clinics",R("finals"));Limit("exhibitions",R("titles"));
        Limit("pressure",12);Limit("crowd",100);
        var squad=new HashSet<int>();
        for(int i=0;i<Places(s.Number);i++)
        {
            int player=R("athlete"+i);Check(player==0||squad.Add(player));
            foreach(string skill in new[]{"power","speed","technique","stamina"})Limit(skill+i,32);
            Limit("tired"+i,100);Check(R("won"+i)<=R("starts"+i));
        }
        switch(s.Number)
        {
            case 361:Limit("wide",R("tries"));break;
            case 362:Limit("heat",10);break;

            case 364:Limit("qualified",1);break;
            case 365:Limit("podiums",7);break;
            case 366:Limit("exchanges",10);Limit("water",10);break;
            case 367:Limit("surface",3);Limit("round",3);Limit("surfaces",7);break;
            case 368:Limit("front",1);Limit("sync",12);break;
            case 369:Limit("rotation",3);Limit("rotationWins",15);Limit("chemistry",10);break;
            case 370:Limit("mastery",7);break;
        }
    }
}
