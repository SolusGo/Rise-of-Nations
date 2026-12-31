namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A first market may use up the last local timber before a home can
    // even be placed. Reserve one cutter while a well-fed town has room
    // for only a few more residents. Leave paid and manual jobs alone.
    private int FoundingTimber(Nation n,List<Building> sites,int residents,bool urgent)
    {
        if(!HasFood || Day>CampaignDate.DaysPerYear || !n.Computer ||
            n.Knowledge is not {Age:>=5} || !n.ConstructionAutomation || n.Administration.Paused ||
            n.SeatLostDay>0 || n.Exile!=null || n.AbsorbedBy!=null || urgent || n.MealCoverage<.99f ||
            residents<12 || residents+4<Beds(n.Id) || n.Treasury<3*PreviousPayday(n) ||
            n.Amount(Resource.Wood)>=2*Rules.Buildings[BuildingKind.House].Cost.GetValueOrDefault(Resource.Wood) ||
            FoodDays(n.Id,residents)<7)return 0;
        int post=0;
        foreach(var site in sites)
        {
            if(site.Kind!=BuildingKind.LumberCamp || !SiteOpen(site) || !SameShore(n.Capital,site.Position))continue;
            if(Workers(site.Id)>0)return 0;
            if(post==0 && !site.BlockAutomaticCrew && StaffingLimit(site)>0 && SourceForBuilding(site)!=null)
                post=site.Id;
        }
        return post;
    }

    // A local house can have a full crew but lack the very last load.
    // Reopen one shift at a working camp before everyone queues to build
    // another one. Reuse the daily roster, never commandeer a delivery.
    private void SupplyBlockedHome(Nation nation,List<Building> sites,List<Citizen> people)
    {
        float wood=Rules.Buildings[BuildingKind.House].Cost.GetValueOrDefault(Resource.Wood);
        float available=nation.Amount(Resource.Wood);
        if(available+.001f>=wood)return;
        Building? home=null,camp=null;
        foreach(var site in sites)
        {
            if(site.Health<=0 || site.BlockAutomaticCrew || site.Design?.Paused==true)continue;
            if(site.Kind==BuildingKind.House && site.Progress==0 && site.AutoStaffConstruction &&
                SameShore(nation.Capital,site.Position) && SettlementOf(site)?.OccupyingNation==null && StaffingLimit(site)>0 && ConstructionMaterials(site,Resource.Wood)+available+.001f<wood)
                home??=site;
            if(site.Kind!=BuildingKind.LumberCamp || !site.Complete || !SiteOpen(site) ||
                !SameShore(nation.Capital,site.Position))continue;
            if(Workers(site.Id)>0)return;
            if(StaffingLimit(site)>0)camp??=site;
        }
        if(home==null || camp==null)return;
        float incoming=0;
        Citizen? spare=null;
        foreach(var c in people)
        {
            if(c.Supply is {Collected:true,Material:Resource.Wood} trip && trip.Site==home.Id)
                incoming+=c.Cargo;
            if(c.WorkOrder!=WorkerOrder.Automatic || c.Id==nation.Leader?.Citizen || c.Activity!=Activity.Idle ||
                c.Moving || c.Cargo!=0 || c.Supply!=null || c.Resupply!=null || c.Freight!=null ||
                c.PendingTasks is {Count:>0} || c.Migration!=null || c.Court!=null || c.IslandCamp!=0 ||
                c.AgentMission!=0 || c.RescuedFrom!=0 || c.StrikeUntilDay>Day || !CanOrder(c,nation.Id) ||
                nation.Expedition?.Settlers.Contains(c.Id)==true)continue;
            if(c.Workplace!=0)
            {
                if(!State.Buildings.TryGetValue(c.Workplace,out var job) || job.Progress!=0 ||
                    !job.AutoStaffConstruction || job.Priority>0 || job.BlockAutomaticCrew ||
                    Workers(job.Id)<=Math.Max(job.MinimumWorkers,job==home?1:0) ||
                    ConstructionMaterials(job,Resource.Wood)+available+.001f>=
                        Rules.Buildings[job.Kind].Cost.GetValueOrDefault(Resource.Wood))continue;
            }
            if(spare!=null && (spare.Workplace==0 || c.Workplace!=0))continue;
            if(!SameShore(c.Position,camp.Position))continue;
            spare=c;
        }
        if(spare==null || ConstructionMaterials(home,Resource.Wood)+available+incoming+.001f>=wood)return;
        Point post=SourceForBuilding(camp) is GatherSource source ? GatheringPoint(spare,source) : WorkPosition(camp,spare);
        if(TravelRoute(spare.Position,post,nation.Id).Count==0)return;
        Release(spare);
        Assign(spare,camp);
    }

    // Existing jobs normally last until a worker leaves. An older camp
    // with full depots can otherwise keep every spare worker for decades
    // while the town lacks the other ingredient for its next home.
    private void RecoverHousingMaterials(Nation nation, List<Building> sites, List<Citizen> people)
    {
        bool restore = nation.SeatLostDay > 0 && !nation.Administration.Paused && nation.ConstructionAutomation;
        if (!nation.Computer || nation.MealCoverage < .99f ||
            !restore && (nation.CrowdedDays < CampaignDate.DaysPerYear || people.Count <= Beds(nation.Id))) return;
        var cost = Rules.Buildings[restore ? BuildingKind.CivicOffice : BuildingKind.House].Cost;
        float buffer = restore ? 1.4f : 3;
        bool Surplus(Building site) => site.Kind switch
        {
            BuildingKind.LumberCamp => nation.Amount(Resource.Wood) >= cost.GetValueOrDefault(Resource.Wood) * buffer,
            BuildingKind.Quarry => nation.Amount(Resource.Stone) >= cost.GetValueOrDefault(Resource.Stone) * buffer,
            BuildingKind.IronMine => nation.Amount(Resource.Iron) >= 30,
            BuildingKind.Marketplace => nation.Amount(Resource.Gold) >= people.Count * Rules.DailyWage * 7,
            _ => false
        };

        foreach (var job in sites)
        {
            if (job.Kind is not (BuildingKind.Quarry or BuildingKind.LumberCamp) || !job.Complete ||
                job.Health <= 0 || job.BlockAutomaticCrew || Workers(job.Id) >= Math.Min(StaffingLimit(job), restore ? 2 : 1) ||
                !SameShore(nation.Capital, job.Position) || SettlementOf(job)?.OccupyingNation is not null) continue;
            var resource = job.Kind == BuildingKind.Quarry ? Resource.Stone : Resource.Wood;
            if (nation.Amount(resource) >= cost.GetValueOrDefault(resource) ||
                SourceForBuilding(job) is not GatherSource deposit) continue;
            var candidates = people.Where(c => CanOrder(c, nation.Id) && c.WorkOrder == WorkerOrder.Automatic &&
                c.Id != nation.Leader?.Citizen && c.StrikeUntilDay <= Day && !c.Moving && c.Cargo == 0 &&
                (c.Activity is Activity.Idle or Activity.Working || restore && c.Activity == Activity.Gathering) && c.PendingTasks is not { Count: > 0 } &&
                c.Supply is null && c.Freight is null && c.Resupply is null && c.Migration is null && c.Court is null &&
                c.IslandCamp == 0 && c.AgentMission == 0 && nation.Expedition?.Settlers.Contains(c.Id) != true &&
                SameShore(c.Position, job.Position) && (c.Workplace == 0 ||
                    State.Buildings.TryGetValue(c.Workplace, out var donor) && donor.Complete && !donor.BlockAutomaticCrew && Surplus(donor) &&
                    Workers(donor.Id) > Math.Max(donor.MinimumWorkers, donor.Kind == BuildingKind.Marketplace ? 2 : 1)))
                .OrderBy(c => c.Workplace != 0).ThenBy(c => c.Activity != Activity.Idle)
                .ThenBy(c => c.Position.DistanceTo(deposit.Position)).ThenBy(c => c.Id);
            foreach (var candidate in candidates)
            {
                var target = GatheringPoint(candidate, deposit);
                if (TravelRoute(candidate.Position, target, nation.Id).Count == 0 ||
                    TravelRoute(target, Entrance(job, candidate.Id), nation.Id).Count == 0) continue;
                Release(candidate);
                Assign(candidate, job);
                return;
            }
        }
    }
}
