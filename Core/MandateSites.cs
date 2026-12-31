using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] MandateSites() =>
    [
        new(67,"Founders’ Institute",B.School,"Consolidate a bureau without losing the revolutionary base","settled",E.CivicBuilding),
        new(68,"Rotating Command Hall",B.Barracks,"Hand over a full term to another branch","rotations",E.Training),
        new(69,"Public Watch Commission",B.CivicOffice,"Maintain coverage with public confidence","confidence",E.Scouting),
        new(70,"Office of Provincial Charters",B.CivicOffice,"Grant a local charter","charters",E.Roadworks),
        new(71,"Territorial Relief Station",B.MeetingHouse,"Return a protected town to self-rule","returns",E.Recovery),
        new(72,"Bureau of Standard Measures",B.School,"Clear a docket without irregularities","clean",E.Construction),
        new(73,"House of Reconciliation",B.MeetingHouse,"Fulfil a caucus agreement","unions",E.Influence),
        new(74,"Dispatch Exchange",B.Marketplace,"Meet a scheduled production target","deliveries",E.Hauling),
        new(75,"Presidential Office",B.CivicOffice,"Expedite an additional legislative sitting","expedited",E.CivicBuilding),
        new(76,"Tribute Court",B.Marketplace,"Remit tribute to the treasury","receipts",E.Trade),
        new(77,"Electoral Supervisory Board",B.School,"Complete a contested ballot","contests",E.Influence),
        new(78,"Hall of Public Pledges",B.MeetingHouse,"Keep a public pledge","kept",E.Housebuilding),
        new(79,"Citizen Drill Yard",B.Barracks,"Return a trained civilian to work","graduates",E.Recovery),
        new(80,"College of Trustees",B.University,"Transfer an executive power","transfers",E.Research)
    ];
}

internal static class SeatMandateRules
{
    // Empty accounts are the founding state, including campaigns migrated
    // from before these institutions existed. References may expire in play.
    internal static void Validate(SeatState s)
    {
        void Range(string key,int high)
        {
            if((uint)s.Read(key)>(uint)high)throw new InvalidDataException($"Invalid {key} in institution {s.Number}.");
        }
        switch(s.Number)
        {
            case 67: Range("cadres",4);Range("fervour",100);Range("forum",8);break;
            case 68: Range("chair",3);Range("army",12);Range("navy",12);Range("guard",12);Range("tenure",12);Range("served",7);break;
            case 69: Range("watch",5);Range("warrant",9);Range("protests",10);break;
            case 70:
                Range("strain",20);Range("autonomy",3);Range("circuit",8);
                int[] towns=[s.Read("mandateTown0"),s.Read("mandateTown1"),s.Read("mandateTown2")];
                if(towns.Count(t=>t!=0)!=s.Read("autonomy") || towns.Where(t=>t!=0).Distinct().Count()!=s.Read("autonomy"))
                    throw new InvalidDataException("Invalid provincial charters.");
                break;
            case 71: Range("petition",15);Range("aid",12);Range("term",1000000);break;
            case 72: Range("forms",4);Range("delays",40);Range("graft",20);Range("waiver",5);break;
            case 73:
                Range("member",8);Range("demand",200);Range("estranged",12);Range("accord",9);Range("funded",1);
                if(s.Read("member")>0 && (!SeatLaw.Book.ContainsKey(s.Read("demand")) || s.Read("accord")==0))
                    throw new InvalidDataException("Invalid unity compact.");
                break;
            case 74:
                Range("shift",3);Range("nextShift",3);Range("scarcity",12);Range("days",3);Range("goal",13);
                if(s.Read("shift")==0 && s.Read("nextShift")>0 || (s.Read("shift")>0)!=(s.Read("days")>0))
                    throw new InvalidDataException("Invalid distribution schedule.");
                break;
            case 75: Range("writs",6);Range("censure",12);Range("hearing",8);break;
            case 76:
                Range("arrears",30);Range("quota",2);Range("grace",4);
                if((s.Read("mandateViceroy")>0)!=(s.Read("mandateProvince")>0))
                    throw new InvalidDataException("Invalid viceroy commission.");
                break;
            case 77: Range("filter",3);Range("unrest",15);Range("debate",1);Range("election",6);break;
            case 78: Range("pledge",3);Range("stakes",10);Range("stigma",12);Range("tour",1);break;
            case 79:
                Range("tours",2);Range("strain",12);Range("leave",3);
                if((s.Read("mandateTrainee")>0)!=(s.Read("tours")>0) || s.Read("tours")>0 && s.Read("leave")>0)
                    throw new InvalidDataException("Invalid reserve rotation.");
                break;
            case 80: Range("grants",7);Range("clerks",3);Range("vacuum",12);Range("pause",7);break;
        }
        SeatMandateReview.Validate(s);
        foreach(var (key,amount) in s.Accounts)
            if(amount<0 && key.StartsWith("mandate",StringComparison.Ordinal))throw new InvalidDataException("Invalid mandate reference.");
    }
}
