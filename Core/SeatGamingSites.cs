using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] GamingSites() =>
    [
        new(382,"Playtest Workshop",B.Toolworks,"Release a tested original","releases",E.Research),
        new(383,"Academy Team Room",B.School,"Promote an academy player","promotions",E.Training),
        new(384,"Guild Broadcast Hall",B.MeetingHouse,"Host a collaboration","joint",E.Influence),
        new(385,"Official Timing Desk",B.CivicOffice,"Verify a timed challenge","finishes",E.Industry),
        new(386,"League Commission",B.MeetingHouse,"Finish a league season","seasons",E.Happiness),
        new(387,"Strategy Seminar Room",B.School,"Complete a strategic study","studies",E.Research),
        new(388,"Public Games Gallery",B.Marketplace,"Host an arcade session","sessions",E.Trade),
        new(389,"Device Test Bench",B.Toolworks,"Ship a hardware generation","generations",E.Repairs),
        new(390,"Publishing Office",B.CivicOffice,"Publish an independent title","releases",E.Trade)
    ];
}
