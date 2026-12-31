using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] CharactersSites()=>
    [
        new(669,"Time trial bureau",B.CivicOffice,"Beat a timed target","records",E.Construction),
        new(670,"Philosophical salon",B.MeetingHouse,"Resolve an ethical dilemma","decisions",E.Influence),
        new(671,"Lifetime research library",B.University,"Publish a study","papers",E.Research),
        new(672,"Personal atlas room",B.School,"Survey a new landscape","discoveries",E.Scouting),
        new(673,"Family counting house",B.Marketplace,"Sustain a commercial venture","ventures",E.Trade),
        new(674,"Campaign study hall",B.School,"Record a military doctrine","doctrines",E.Training),
        new(675,"Mediation chamber",B.CivicOffice,"Resolve a commercial dispute","settlements",E.Influence),
        new(676,"Festival draw pavilion",B.MeetingHouse,"Win a festival draw","rounds",E.Happiness),
        new(677,"Cabinet of provenance",B.School,"Verify an exhibition piece","exhibits",E.Research),
        new(678,"Quality inspection office",B.CivicOffice,"Certify a building","seals",E.Repairs),
        new(679,"Topical theatre",B.MeetingHouse,"Perform a topical sketch","shows",E.Happiness),
        new(680,"City drawing studio",B.CivicOffice,"Finish an architectural ensemble","landmarks",E.CivicBuilding),
        new(681,"Personal climbing centre",B.School,"Complete a graded climb","ascents",E.Recovery)
    ];
}

internal static class SeatCharactersRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid character accounts for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        foreach(var entry in s.Accounts)Check(entry.Value>=0);
        Limit("commentary",R("personal"));Limit("stress",12);Limit("founded",1);Limit("variety",7);Check(R("founded")==0||R("owner")>0);Check(R("due")==0||R("founded")==1);
        switch(s.Number)
        {
            case 669:Limit("pace",3);Limit("goal",3);Limit("previous",3);break;
            case 670:Limit("issue",3);Check(R("care")+R("duty")==R("personal"));break;
            case 671:Limit("field",3);Limit("rivalry",6);break;
            case 672:Limit("charted",15);Limit("lens",9);break;
            case 673:Limit("receipts",2);break;
            case 674:Limit("focus",3);Limit("loss",1);Limit("shots",1);break;
            case 675:Limit("partner",WorldSettings.MaximumNations);Limit("terms",1);Limit("peace",3);break;
            case 676:Limit("bid",2);Limit("tokens",10);Limit("lastRoll",100);break;
            case 677:Check(System.Numerics.BitOperations.PopCount((uint)R("variety"))==R("personal"));break;
            case 678:Limit("quality",15);Limit("required",5);Limit("days",5);break;
            case 679:Limit("rehearsal",9);break;
            case 680:Limit("style",3);Limit("new",2);break;
            case 681:Limit("practice",12);Limit("grade",6);Limit("strain",8);break;
        }
    }
}
