using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] CommerceSites()=>
    [
        new(203,"Seasonal Toy Workshop",B.LumberCamp,"Carve a collection","collections",E.Happiness),
        new(204,"Schoolbook Bindery",B.School,"Commission a manuscript","commissions",E.Research),
        new(205,"Growers’ Exchange",B.Farm,"Open the grower exchange","office",E.Harvest),
        new(206,"Care Quality Office",B.ResearchInstitute,"Commission a quality audit","audits",E.Recovery),
        new(207,"House of Pigments",B.TextileMill,"Register a brand","culture",E.Trade),
        new(208,"Public Relay Station",B.Watchtower,"Install a communication relay","relays",E.Research),
        new(209,"Weather Claims Office",B.CivicOffice,"Underwrite seasonal risk","policies",E.Repairs),
        new(210,"Estate Survey Bureau",B.CivicOffice,"Charter a residential estate","estate",E.Housebuilding),
        new(211,"Contractors’ Hall",B.Quarry,"Invite construction bids","tenders",E.Construction),
        new(212,"Orbital Service Office",B.University,"Finance a launch project","rounds",E.Research),
        new(213,"Story Rights Exchange",B.MeetingHouse,"License an original work","volume",E.Influence),
        new(214,"Athlete Fitting Room",B.TextileMill,"Sponsor an athlete","contracts",E.March)
    ];
}

internal static class SeatCommerceRules
{
    public static void Validate(SeatState seat)
    {
        if(seat.Number is <203 or >214)return;
        int V(string k)=>seat.Read(k);
        void Check(bool valid)
        {
            if(!valid)throw new InvalidDataException($"Invalid commerce register #{seat.Number}.");
        }
        void List(string key,int count,int bound)
        {
            Check(count<=bound);
            var ids=new HashSet<int>();
            for(int i=0;i<count;i++)Check(V(key+i)>0 && ids.Add(V(key+i)));
        }
        Check(seat.Accounts!=null && seat.Accounts.Values.All(x=>x is >=0 and <=1000000) && V("days")<=40 && V("risk")<=8);
        Check(V("goodwill")<=8 && (seat.Number switch
        {
            204=>V("cancelled")<=1 && V("edition")<=V("books") && V("tour")<=2 &&
                (V("tour")==0 || V("room")>0 && V("tourAuthor")>0 && V("edition")>0),
            205=>V("paidContract")<=V("fulfilled") && V("dividends")<=V("paidContract"),
            208=>V("relayDays")<=3 && ((V("relayDays")==0)==(V("remote")==0)),
            209=>V("repairLoss")<=V("loss") && V("restored")<=V("repairLoss") && V("repairs")<=V("settled"),
            210=>V("lease")<=3 && (V("lease")==0 || V("tenant")>0 && V("leasedHome")>0),
            211=>V("checkDays")<=2 && V("target")<=1000 && V("checkedTender")<=V("tenders") &&
                (V("inspection")==0 || V("inspection")==V("site") && V("days")>0),
            212=>V("survey")<=2 && (V("survey")==0 || V("station")>0 && V("observer")>0),
            213=>V("reading")<=V("volume") && V("readings")<=V("volume"),
            214=>V("fitted")==0 || V("fitted")==V("athlete"),
            _=>true
        }));
        switch(seat.Number)
        {
            case 203:Check(V("play")<=8 && V("puzzles")<=8 && V("toys")<=V("sales"));break;
            case 204:List("library",V("links"),4);Check(V("draft")<=3 && V("active")<=4 && V("risk")<=1);break;
            case 205:
                Check(V("office")<=1 && V("signed")<=3 && V("risk")<=3);
                var farms=new HashSet<int>();var managers=new HashSet<int>();
                for(int i=0;i<3;i++)
                {
                    int term=V("term"+i),farm=V("farm"+i),grower=V("manager"+i);
                    Check(term<=10 && V("work"+i)<=3 && (term==0?farm==0 && grower==0:
                        farm>0 && grower>0 && farms.Add(farm) && managers.Add(grower)));
                }
                break;
            case 206:Check(V("evidence")<=6 && V("care")<=12 && V("quality")<=6);break;
            case 207:Check(V("culture")<=Enum.GetValues<Culture>().Length && V("stock")<=8 && V("risk")<=3 && V("matches")<=V("sales"));break;
            case 208:
                List("relay",V("relays"),4);List("member",V("members"),6);
                for(int i=0;i<V("members");i++)Check(V("term"+i) is >=1 and <=7);
                for(int i=0;i<6;i++)
                    if(V("address"+i)>0)Check(i<V("members") && V("member"+i)!=V("remote"));
                Check(V("active")<=6 && V("risk")<=6 && V("reliableDays")<=2);break;
            case 209:Check(V("fund")<=30 && V("claim") is 0 or 2 or 4 && (V("claim")==0 || V("site")>0 && V("recipient")>0));break;
            case 210:List("house",V("houses"),5);Check(V("estate")<=1 && V("occupied")<=1 && V("risk")<=6);break;
            case 211:Check(V("days")<=17 && V("division")<=2 && (V("division")==0)==(V("days")==0) && V("extended")<=1);break;
            case 212:Check(V("finance")<=24 && V("risk")<=1);break;
            case 213:Check(V("media")<=3 && V("premiere")<=1 && V("risk")<=6);break;
            case 214:Check(V("design")<=5 && V("data")<=10 && V("risk")<=6 && V("wins")<=V("races") && (V("athlete")==0)==(V("days")==0));break;
        }
    }
}
