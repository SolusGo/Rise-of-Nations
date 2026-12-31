using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] MediaSites() =>
    [
        new(426,"City Newsroom",B.CivicOffice,"Print an issue","issues",E.Influence),
        new(427,"Creator Stage",B.MeetingHouse,"Broadcast a show","streams",E.Trade),
        new(428,"Public Programme Office",B.CivicOffice,"Broadcast a programme","broadcasts",E.Happiness),
        new(429,"Regional Transmitter",B.Watchtower,"Reach a region","regions",E.Influence),
        new(430,"Investigations Desk",B.CivicOffice,"Resolve a public inquiry","inquiries",E.TaxDiscontent),
        new(431,"Documentary Archive",B.School,"Screen a historical film","films",E.Research),
        new(432,"News Wire Office",B.Marketplace,"Sell a confirmed dispatch","sales",E.Trade),
        new(433,"Community Forum Hall",B.MeetingHouse,"Complete a public debate","debates",E.Happiness),
        new(434,"Interview Room",B.MeetingHouse,"Release an interview","episodes",E.Influence),
        new(435,"Reader Cooperative",B.Marketplace,"Produce an edition","editions",E.Influence),
        new(436,"Sports Commentary Box",B.Barracks,"Cover a match","events",E.Trade),
        new(437,"Distance Lesson Station",B.School,"Teach a class","lessons",E.Research),
        new(438,"District News Desk",B.CivicOffice,"Publish a local report","reports",E.CivicBuilding),
        new(439,"Public Warning Centre",B.Watchtower,"Issue an advisory","advisories",E.Recovery),
        new(440,"Chronicle Reading Room",B.University,"Bind a historical volume","histories",E.Influence)
    ];
}
