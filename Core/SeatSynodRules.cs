using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] SynodSites() =>
    [
        new(136,"House of Interpretation",B.MeetingHouse,"Fulfil a religious mandate","kept",E.Influence),
        new(137,"Vault of Sacred Texts",B.School,"Preserve a historic record","copies",E.Research),
        new(138,"Travellers’ Hospice",B.MeetingHouse,"Establish a protected hospice","hosts",E.Recovery),
        new(139,"Cloister Gardens",B.Farm,"Charter a self-supporting monastery","abbot",E.Harvest),
        new(140,"Observatory of Signs",B.School,"Commission a reading","consultations",E.Scouting),
        new(141,"Pilgrim Guesthouse",B.Marketplace,"Open a way station","station",E.Trade),
        new(142,"Hall of Disputation",B.CivicOffice,"Convene a reform debate","debates",E.Influence),
        new(143,"Court of Recognition",B.MeetingHouse,"Witness a succession","witnessed",E.Happiness),
        new(144,"Shrine Treasury",B.Marketplace,"Award patronage","gifts",E.Trade),
        new(145,"Temple Works Yard",B.Quarry,"Lay the temple foundation","stage",E.CivicBuilding),
        new(146,"Electoral Chapel",B.MeetingHouse,"Assemble senior electors","electors",E.Influence),
        new(147,"House of Exchange",B.School,"Train a cultural volunteer","envoy",E.Research),
        new(148,"House of Restraint",B.MeetingHouse,"Host a voluntary retreat","retreats",E.Recovery),
        new(149,"Chapter of Orders",B.CivicOffice,"Charter a service order","orders",E.Hauling),
        new(150,"Office of Good Services",B.CivicOffice,"Train a neutral observer","observer",E.Influence)
    ];
}

internal static class SeatSynodRules
{
    public static void Validate(SeatState seat)
    {
        if(seat.Number is <136 or >150)return;
        int V(string k)=>seat.Read(k);
        void Check(bool valid)
        {
            if(!valid)throw new InvalidDataException($"Invalid synod ledger #{seat.Number}.");
        }
        void Roster(string prefix,int count,int maximum)
        {
            Check(count<=maximum);
            var seen=new HashSet<int>();
            for(int i=0;i<count;i++)Check(V(prefix+i)>0 && seen.Add(V(prefix+i)));
        }
        Check(seat.Accounts!=null && seat.Accounts.Values.All(x=>x is >=0 and <=1000000));
        SeatSynodService.Validate(seat);
        Check(V("days")<=14 && V("division")<=12);
        switch(seat.Number)
        {
            case 136:Check(V("mandate")<=3 && V("authority")<=100);break;
            case 137:Check(V("copies")<=12 && V("privilege")<=2);break;
            case 138:Roster("host",V("hosts"),3);Check(V("kits")<=20);break;
            case 139:Check(V("discipline")<=3 && V("stores")<=8);break;
            case 140:Check(V("omen")<=2 && V("hedge")<=2);break;
            case 141:Check(V("pilgrims")<=10);break;
            case 142:Check(V("proposal")<=2 && V("rule")<=2 && V("amended")<=1);break;
            case 143:Check(V("confirmed")<=1);break;
            case 144:Check(V("shrine0")<=10 && V("shrine1")<=10 && V("shrine2")<=10);break;
            case 145:Check(V("stage")<=4 && V("labour")<=30 && V("rota")<=1);break;
            case 146:Roster("elector",V("electors"),7);Check(V("elected")==0 ||
                Enumerable.Range(0,V("electors")).Any(i=>V("elector"+i)==V("elected")));break;
            case 147:Check(V("days")==0 || V("host")>0 && V("envoy")>0 && V("guest")>0);break;
            case 148:Check(V("vow")<=2);break;
            case 149:Check(V("orders")<=3 && V("chair")<=3);
                Roster("prior",V("orders"),3);break;
            case 150:Check(V("offer")==0 || V("war")>0);break;
        }
    }
}
