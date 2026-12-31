using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] InternetSites()=>
    [
        new(696,"Topical cartoon room",B.MeetingHouse,"Publish a topical hit","hits",E.Happiness),
        new(697,"Public proposal gallery",B.CivicOffice,"Pass a community motion","motions",E.Influence),
        new(698,"Editorial calendar office",B.School,"Release a punctual edition","editions",E.Influence),
        new(699,"Short film pavilion",B.MeetingHouse,"Premiere a short film","releases",E.Influence),
        new(700,"National fan hall",B.MeetingHouse,"Present a convention display","conventions",E.Happiness),
        new(701,"Regional commission exchange",B.Marketplace,"Complete a seller commission","sales",E.Trade),
        new(702,"Independent review bureau",B.CivicOffice,"Publish a resident survey","reports",E.Influence),
        new(703,"Source verification library",B.School,"Verify an archive article","pages",E.Research),
        new(704,"Live audience hall",B.MeetingHouse,"Host an attended programme","broadcasts",E.Influence),
        new(705,"Regional interest relay",B.CivicOffice,"Maintain a remote link","links",E.Hauling),
        new(706,"Community puzzle café",B.Marketplace,"Resolve a puzzle final","matches",E.Happiness),
        new(707,"Artists’ commission room",B.School,"Exhibit a commissioned piece","exhibitions",E.Research),
        new(708,"Public standards hall",B.CivicOffice,"Resolve a standards dispute","rulings",E.Influence),
        new(709,"Membership benefit hall",B.Marketplace,"Deliver a member benefit","renewals",E.Recovery),
        new(710,"Public partnership studio",B.CivicOffice,"Complete a disclosed partnership","campaigns",E.Influence),
        new(711,"Friendly challenge grounds",B.MeetingHouse,"Run an intertown challenge","challenges",E.Happiness),
        new(712,"Community programming desk",B.School,"Complete a diverse programme","cycles",E.Influence),
        new(713,"Public designs repository",B.University,"Release a checked design","releases",E.Research),
        new(714,"Distance learning centre",B.School,"Certify a remote graduate","graduates",E.Training),
        new(715,"Community channel room",B.MeetingHouse,"Present a channel project","projects",E.CivicBuilding)
    ];
}

internal static class SeatInternetRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        void Check(bool valid){if(!valid)throw new InvalidDataException($"Invalid community accounts for {s.Number}.");}
        void Limit(string key,int max)=>Check((uint)R(key)<=(uint)max);
        foreach(var entry in s.Accounts)Check(entry.Value>=0);
        Limit("stress",12);Limit("community",1);
        if(R("replyDue")>0)Check(R("community")==1 && s.Number switch
        {
            697=>R("priority")>0,711=>R("event")>0,715=>R("channel")>0,_=>true
        });Check(R("due")==0||R("community")==1);
        switch(s.Number)
        {
            case 696:Limit("topic",4);Limit("last",4);Limit("angle",1);break;
            case 697:Limit("moderated",1);Limit("priority",2);break;
            case 698:Limit("fatigue",6);Limit("loyalty",100);Check(R("period") is 0 or 3 or 5);break;
            case 699:Limit("film",3);Limit("takes",3);Limit("viewers",97);Check(R("hits")<=R("releases"));break;
            case 700:Limit("work",3);Limit("works",7);break;
            case 701:Limit("rating",100);Limit("verified",1);break;
            case 702:Limit("votes",2);Limit("stars",5);Limit("score",10);break;
            case 703:Check(R("editor")==0||R("writer")!=R("editor"));break;
            case 704:Limit("need",9);Limit("questions",2);Limit("audience",32);break;
            case 705:Limit("circle",3);Limit("courier",1);break;
            case 706:Check(R("due")==0||R("first")!=R("second"));break;
            case 707:Limit("piece",3);Limit("shown",7);break;
            case 708:Limit("rule",2);Limit("heard",3);Limit("resolved",3);break;
            case 709:Limit("periods",3);Limit("ready",1);break;
            case 710:Limit("disclosed",1);break;
            case 711:Limit("event",3);Limit("events",7);break;
            case 712:Limit("topics",7);Limit("audience",18);Limit("reach",100);break;
            case 713:Limit("kind",3);Limit("library",7);Limit("checked",1);Check(R("due")==0||R("writer")!=R("reviewer"));break;
            case 714:Limit("submitted",1);Check(R("due")==0||R("tutor")!=R("student"));break;
            case 715:Limit("channel",3);Limit("channels",7);Limit("pledges",2);Limit("votes",24);break;
        }
    }
}
