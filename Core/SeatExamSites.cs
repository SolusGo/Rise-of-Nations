using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public static partial class SeatFacilities
{
    internal static SeatFacility[] ExamSites() =>
    [
        new(266,"Civil Service Examination Hall",B.CivicOffice,"Appoint a qualified finalist","appointments",E.CivicBuilding)
    ];
}
