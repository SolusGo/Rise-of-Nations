using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] SecretSites() =>
    [
        new(486,"Caucus Chamber",B.CivicOffice,"Pass a public motion","motions",E.CivicBuilding),
        new(487,"Hall of Fragments",B.School,"Solve a chain of clues","solved",E.Research),
        new(488,"The Reserve Chamber",B.CivicOffice,"Transfer office by sealed lot","successions",E.Influence),
        new(489,"Field Archive",B.University,"Recover a volume","finds",E.Research),
        new(490,"House of Vows",B.MeetingHouse,"Hold a witnessed ceremony","ceremonies",E.Roadworks),
        new(491,"Wayfinding Lodge",B.Watchtower,"Survey a visible bearing","discoveries",E.Scouting),
        new(492,"Private Chancery",B.CivicOffice,"Align diplomatic commitments","accords",E.Trade),
        new(493,"Manuscript Room",B.School,"Host a reading","readings",E.Research),
        new(494,"Private Tutorial Room",B.School,"Graduate an apprentice","graduates",E.Recovery),
        new(495,"Hall of Traditions",B.MeetingHouse,"Restore a lost custom","renewals",E.Influence),
        new(496,"Testimony Hall",B.CivicOffice,"Rule on a claim","verdicts",E.Influence),
        new(497,"Vault of Seals",B.University,"Grant a reading","openings",E.Research),
        new(498,"Officers Gallery",B.MeetingHouse,"Reveal a former official","reveals",E.Happiness),
        new(499,"Reunion Lodge",B.MeetingHouse,"Welcome a returning member","reunions",E.Growth),
        new(500,"The Last Door Chamber",B.School,"Resolve a mystery","endings",E.Influence)
    ];
}
