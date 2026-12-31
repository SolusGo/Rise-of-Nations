using B = Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Called only at the planner's review interval. Never give an unavailable
    // goal a score or create a second copy of a national building.
    private bool CivicSurplus(Nation n)
    {
        var s=n.Seat;
        return n.Computer && s.Project==null && s.WorksOrder==null && (s.Census.Adults>=20 || s.Census.Adults>=12 && s.Honours.Count>0 &&
                n.Treasury>=OrderedReserve(n)+Math.Max(60,6*PreviousPayday(n))) &&
            n.ConstructionAutomation && !n.Administration.Paused &&
            n.Leader!=null && n.SeatLostDay==0 && n.Exile==null && n.Operation==null &&
            n.MealCoverage>=.97f && n.MissedPay is not {Count:>0} && n.Treasury>=s.Reserve+40 &&
            n.Amount(Resource.Wood)>=80 && n.Amount(Resource.Stone)>=60 &&
            !State.Wars.Values.Any(w=>w.Ended==null && (w.Attackers.Contains(n.Id)||w.Defenders.Contains(n.Id)));
    }

    private static StrategicGoal? HostGoal(B host)=>host switch
    {
        B.Barracks or B.Watchtower=>StrategicGoal.Deterrence,
        B.Marketplace=>StrategicGoal.Trade,
        B.School or B.University or B.ResearchInstitute=>StrategicGoal.Research,
        B.Dock=>StrategicGoal.MaritimeExpansion,
        B.Quarry or B.Toolworks or B.TextileMill or B.Windmill=>StrategicGoal.Industrialisation,
        B.CivicOffice or B.MeetingHouse=>StrategicGoal.CivicDevelopment,
        _=>null
    };

    private bool CanDevelopHost(Nation n,B kind)
    {
        var rule=Rules.Buildings[kind];
        return (rule.Technology==null || n.Research.Completed.Contains(rule.Technology)) &&
            BuildLock(n.Id,kind)==null && n.CanAfford(rule.Cost) &&
            n.Treasury-rule.Cost.GetValueOrDefault(Resource.Gold)>=n.Seat.Reserve+40 &&
            n.Amount(Resource.Wood)-rule.Cost.GetValueOrDefault(Resource.Wood)>=80 &&
            n.Amount(Resource.Stone)-rule.Cost.GetValueOrDefault(Resource.Stone)>=60 &&
            (rule.Deposit==null || Terrain.Deposits.Any(d=>d.Kind==rule.Deposit));
    }

    private void ReviewNationalConstruction(Nation n)
    {
        // Reuse existing premises before committing further workers or land.
        if((Day+n.Id)%12!=0 || !CivicSurplus(n) || !SeatFacilities.All.TryGetValue(n.Seat.Number,out var facility) ||
            n.Strategy?.Goal is StrategicGoal.Survival or StrategicGoal.FoodSecurity or StrategicGoal.Rebuilding or StrategicGoal.TerritorialRecovery ||
            FoodDays(n.Id,Math.Max(n.Seat.Census.Adults,Population(n.Id)))<7)return;
        Building? hall=null;
        foreach(var building in ReviewSites(n.Id))
        {
            if(building.Nation!=n.Id || !building.Complete)continue;
            if(building.Kind==facility.Host && Workers(building.Id)>0 &&
               CommissionSeatProject(n.Id,building.Id)==null)
            return; // MaintainLocalWorks assigns and releases automatic builders.
            if(building.Kind==B.TownHall && InstitutionalHost(n,building))hall=building;
        }
        if(hall!=null && (Day>=n.Seat.Founded+24 ||
            Day>=n.Seat.Founded+12 && n.Seat.Honours.Count>0) && n.Seat.Read(facility.Account)>0)
            CommissionSeatProject(n.Id,hall.Id);
    }
}
