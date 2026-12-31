using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] CollectiveSites() =>
    [
        new(81,"Union Hall of Trades",B.MeetingHouse,"Pay a negotiated wage","paid",E.Materials),
        new(82,"Members’ Exchange",B.Marketplace,"Vote to invest in equipment","capital",E.Industry),
        new(83,"Central Planning Office",B.CivicOffice,"Issue a two-year production target","quota",E.Harvest),
        new(84,"Social Enterprise Bureau",B.CivicOffice,"Buy a public stake","stake",E.CivicBuilding),
        new(85,"Syndicate Depot",B.IronMine,"Coordinate iron and timber output","links",E.Hauling),
        new(86,"Regional Labour Forum",B.MeetingHouse,"Deliver a council agreement","agreements",E.Construction),
        new(87,"Land Allotment Register",B.Farm,"Assign an allotment","plots",E.Harvest),
        new(88,"Public Tender Exchange",B.Marketplace,"Fund a service with enterprise profits","services",E.Trade),
        new(89,"Social Mandate Office",B.CivicOffice,"Deliver a welfare pledge","welfare",E.Recovery),
        new(90,"Communal Pantry",B.Windmill,"Sign a pantry charter","store",E.Storage),
        new(91,"Machine Service Guild",B.Toolworks,"Form a maintenance union","network",E.Industry),
        new(92,"Allocation Office",B.CivicOffice,"Distribute fuelwood","issued",E.Hauling),
        new(93,"Service Entitlement Archive",B.CivicOffice,"Open a service register","register",E.CivicBuilding),
        new(94,"Regional Scheduling Centre",B.CivicOffice,"Commission a regional schedule","region",E.Hauling),
        new(95,"Production Assembly",B.MeetingHouse,"Nominate a production target","quota",E.Materials),
        new(96,"Mutual Freight Exchange",B.Marketplace,"Negotiate a freight pact","pact",E.Hauling),
        new(97,"Housing Commission",B.CivicOffice,"Guarantee a spare bed margin","guarantee",E.Housebuilding),
        new(98,"Service Outreach Centre",B.MeetingHouse,"Guarantee a day of food and care","covered",E.Recovery),
        new(99,"Automation Laboratory",B.University,"Automate a workshop","automation",E.Research),
        new(100,"Neighbourhood Aid Office",B.MeetingHouse,"Match two households","gifts",E.Recovery)
    ];
}

internal static class SeatCollectiveRules
{
    public static void Validate(SeatState seat)
    {
        int number=seat.Number;
        if(number is <81 or >100)return;
        void Require(bool condition)
        {
            if(!condition)throw new InvalidDataException($"Invalid collective government ledger #{number}.");
        }
        int V(string k)=>seat.Read(k);
        void Limit(string key,int maximum)=>Require(V(key)<=maximum);
        void Roster(string prefix,int count)
        {
            var seen=new HashSet<int>();
            for(int i=0;i<count;i++)Require(V(prefix+i)>0 && seen.Add(V(prefix+i)));
        }
        Require(seat.Accounts!=null && seat.Accounts.Values.All(v=>v is >=0 and <=1000000));
        Limit("pressure",20);Limit("days",12);
        switch(number)
        {
            case 81:
                for(int i=0;i<8;i++){Limit("contract"+i,9);Limit("arrears"+i,9);Require(V("contract"+i)+V("arrears"+i)==0 || V("rep"+i)>0);}
                break;
            case 82: Limit("surplus",30);Limit("capital",5);Limit("mandate",1);break;
            case 83: Limit("boost",16);Limit("annual",2);Limit("mobilised",8);Limit("exception",1);Require(V("deadline")==0 || V("quota")>0);break;
            case 84: Limit("stake",5);Limit("leasePaid",7);Require(V("tenant")==0||V("leaseEnd")>0);break;
            case 85: Limit("chain",1);Require(V("missing")==0||(Resource)V("missing") is Resource.Wood or Resource.Iron);break;
            case 86: Limit("focus",2);Require(V("days")==0 || V("town")>0 && V("delegate")>0);break;
            case 87: Limit("plots",7);Limit("shares",7);Roster("farmer",V("plots"));break;
            case 88: Limit("profit",30);Limit("services",5);Limit("challenge",2);Limit("backed",1);break;
            case 89: Limit("canvas",60);Limit("welfare",4);Limit("ownership",4);Limit("pledge",2);Require(V("pledge")==0||V("endorser")>0);break;
            case 90: Limit("floor",4);Limit("store",16);break;
            case 91: Limit("members",2);Limit("network",1);Limit("spares",17);Roster("plant",V("members"));break;
            case 92: Limit("waiting",7);Roster("applicant",V("waiting"));break;
            case 93:
                Limit("credits",8);Limit("register",1);
                if(V("credits")>0)
                {
                    var owners=Enumerable.Range(0,V("credits")).Select(i=>seat.Read("creditOwner"+i,V("holder"))).ToArray();
                    Require(owners.All(x=>x>0)&&owners.Contains(V("holder")));
                }
                break;
            case 94: Limit("materials",1);Limit("met",3);break;
            case 95: Limit("motion",2);Require(V("days")==0 || V("motion")>0 && V("quota")>0);break;
            case 96: Limit("pact",1);Limit("inspected",1);Require(V("days")==0 || V("origin")>0 && V("destination")>0 && V("origin")!=V("destination"));break;
            case 97: Limit("guarantee",6);break;
            case 98: Limit("visits",2);if(V("visits")>0)Require(V("patient")>0&&V("helper")>0&&V("helper")!=V("patient"));break;
            case 99: Limit("access",1);Limit("automation",5);break;
            case 100: Limit("instalments",6);if(V("instalments")>0)Require(V("donor")>0&&V("needy")>0&&V("donor")!=V("needy"));break;
        }
    }
}
