using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] RevolutionSites()=>
    [
        new(551,"Displaced council hall",B.MeetingHouse,"Secure permanent recognition","homelands",E.Housebuilding),
        new(552,"Representative roll office",B.CivicOffice,"Restore a representative ballot","elections",E.Influence),
        new(553,"Permanent charter hall",B.MeetingHouse,"Certify a permanent charter","charters",E.CivicBuilding),
        new(554,"Civil recovery office",B.CivicOffice,"Restore a formerly occupied district","liberations",E.Recovery),
        new(555,"Reform debating chamber",B.MeetingHouse,"Pass a consulted reform","reforms",E.Influence),
        new(556,"Farm stewardship council",B.MeetingHouse,"Complete a shared farm rota","rotations",E.Harvest),
        new(557,"Worker management chamber",B.CivicOffice,"Recognise a worker mandate","transfers",E.Industry),
        new(558,"Student senate building",B.School,"Approve a student proposal","terms",E.Research),
        new(559,"Constituent convention hall",B.MeetingHouse,"Ratify a draft constitution","drafts",E.Influence),
        new(560,"Recognition mission office",B.CivicOffice,"Gain external recognition","recognitions",E.Trade),
        new(561,"Interim government chamber",B.CivicOffice,"Transfer office on schedule","handoffs",E.CivicBuilding),
        new(562,"Institutional witness archive",B.School,"Endorse a former charter","restorations",E.Influence),
        new(563,"Public service audit office",B.CivicOffice,"Resolve a public grant audit","cases",E.Influence),
        new(564,"Regional power office",B.CivicOffice,"Complete a local devolution term","councils",E.Construction),
        new(565,"Reconciliation chamber",B.MeetingHouse,"Settle an interparty dispute","accords",E.Happiness)
    ];
}

internal static class SeatRevolutionRules
{
    internal static void Validate(SeatState s)
    {
        SeatCivicObligation.Validate(s);
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid movement accounts for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        foreach(var entry in s.Accounts)Check(entry.Value>=0);
        Limit("stress",12);
        switch(s.Number)
        {
            case 551:Limit("recognition",20);break;
            case 552:Limit("method",3);Check(R("restoring")==0);break;
            case 553:Limit("energy",100);Limit("guarantees",2);break;
            case 554:Limit("relief",1);Limit("supplied",1);break;
            case 555:Limit("heard",255);Check(R("bill") is 0 or 101 or 113 or 141 or 151);break;
            case 556:Limit("duty",2);Check(R("steward")==0||R("steward")!=R("deputy"));break;
            case 557:Limit("policy",2);Limit("control",10);break;
            case 558:Check(R("due")==0||R("student")>0);break;
            case 559:Limit("draft",3);Limit("vote",3);Limit("members",5);Limit("debate",4);break;
            case 560:Limit("partner",WorldSettings.MaximumNations);Limit("recognised0",1023);Limit("recognised1",1023);break;
            case 561:Limit("approved",1);Check(R("approved")==0||R("successor")>0);break;
            case 562:Limit("former",765);Check(R("former")!=562);break;
            case 563:Check(R("paid") is 0 or 3);Check(R("receipts")<=R("paid"));Check(R("auditor")==0||R("auditor")!=R("agent"));break;
            case 564:Limit("framework",1);Limit("priority",4);break;
            case 565:Limit("left",8);Limit("right",8);Limit("heard",3);Check(R("left")==0&&R("right")==0||R("left")>0&&R("left")<R("right"));break;
        }
    }
}
