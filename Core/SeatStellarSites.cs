using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] StellarSites() =>
    [
        new(626,"Assistive Technology Clinic",B.School,"Fit a voluntary upgrade","upgrades",E.Recovery),
        new(627,"Mission Control Office",B.ResearchInstitute,"Complete a survey flight","missions",E.Research),
        new(628,"Processing Exchange",B.CivicOffice,"Process a priority task","tasks",E.Industry),
        new(629,"Collective Assembly",B.MeetingHouse,"Reach consensus","consensus",E.Construction),
        new(630,"Federal Project Hall",B.CivicOffice,"Finish a shared project","projects",E.Influence),
        new(631,"Regional Planning Office",B.CivicOffice,"Issue a regional mandate","plans",E.Hauling),
        new(632,"Crew Training Hall",B.School,"Transfer stewardship","generations",E.Growth),
        new(633,"Land Adaptation Station",B.Farm,"Restore a plot","restored",E.Harvest),
        new(634,"Ground Control Station",B.ResearchInstitute,"Finish a service cycle","services",E.Scouting),
        new(635,"Celestial Observatory",B.University,"Dedicate an observatory stage","ventures",E.Influence),
        new(636,"Computing Laboratory",B.ResearchInstitute,"Combine research programmes","solutions",E.Research),
        new(637,"Participation Forum",B.MeetingHouse,"Ratify a charter","charters",E.Industry),
        new(638,"Fabrication Laboratory",B.Toolworks,"Complete a manufacturing run","batches",E.Industry),
        new(639,"Future Markets Exchange",B.Marketplace,"Receive a returning expedition","returns",E.Trade),
        new(640,"Provincial Mandate Hall",B.CivicOffice,"Finish a provincial term","regions",E.Influence)
    ];
}
