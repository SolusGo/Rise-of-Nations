namespace Sovereign.Core;

// Nominal extents for the overlays. Terrain, visibility, staff and actual line of
// fire are still checked at the moment of action, never inferred from the circle.
public sealed partial class Simulation
{
    private bool CanShoot(Citizen c) => c.Unit == UnitKind.Slinger || c.Unit == UnitKind.Archer &&
        (c.Field==null && !UsesFieldRations(c) && !RangedKit(c) || Arrows(c) > 0);

    private float WeaponReach(UnitKind kind, bool shooting, Armament? arm) =>
        kind == UnitKind.Archer && !shooting ? Rules.Units[UnitKind.Infantry].Range :
        Rules.Units[kind].Range + (arm?.Reach ?? 0);

    public float AttackRange(Citizen person) => person.Health > 0 && person.Embarked == 0 &&
        person.Unit is UnitKind kind && kind != UnitKind.FlagBearer ? FieldReach(person, CanShoot(person)&&InWing(person)?.Melee!=true) : 0;

    public float AttackRange(Building site) => site.Kind == BuildingKind.Watchtower && site.Complete &&
        site.Health > 0 && OnDuty(site) ? Rules.Buildings[site.Kind].Range : 0;

    public float LeadershipRange(Citizen person) => person.Unit != null && person.Health > 0 && person.Embarked == 0 &&
        ActiveCompany(person.Nation, person.Company)?.Commander == person.Id ? Rules.Service.CommandRadius : 0;

    public float SupportRange(Citizen person) => Math.Max(LeadershipRange(person), person.Health > 0 &&
        person.Embarked == 0 && person.Unit == UnitKind.FlagBearer ? Rules.Units[UnitKind.FlagBearer].StandardRadius : 0);

    public float InfluenceRange(Citizen person) => person.Unit is UnitKind kind && person.Health > 0
        ? Rules.Units[kind].Influence : 0;

    public float InfluenceRange(Building site) => site.Complete && site.Health > 0 ? Rules.Buildings[site.Kind].Influence : 0;

    public float SupplyRange(Building site) => HasLocalInventories && site.Complete && site.Health > 0 &&
        DepotCapacity(site, Resource.Food) > 0 && RationStock(site) > .01f ? RationReach : 0;

    public float VisionRange(Citizen person) => person.Health <= 0 || person.Embarked != 0 || person.AgentMission != 0
        ? 0 : person.Unit == UnitKind.Scout ? Rules.Vision.ScoutRadius + SurveyBonus(person.Nation)
        : person.Unit is null ? Rules.Vision.WorkerRadius : Rules.Vision.SoldierRadius;

    public float VisionRange(Building building)
    {
        if (!building.Complete || building.Health <= 0) return 0;
        float range = building.Kind switch
        {
            BuildingKind.Watchtower => Rules.Vision.TowerRadius,
            BuildingKind.TownHall => Rules.Vision.HallRadius, _ => Rules.Vision.OtherBuildingRadius
        };
        if (!HasAges) return range;
        if (building.Kind == BuildingKind.Watchtower && Connected(building))
        {
            if (State.Nations[building.Nation].Research.Completed.Contains("radar")) range += 8;
            if (Studies(building.Nation).WarningUntil > Day) range += 6;
        }
        if (building.Design?.SignalUntil > Day) range += 5;
        if (Studies(building.Nation).MappingUntil > Day && Day % 3 == 0) range += 6;
        return range;
    }

    private int WildSearchDistance(int nation, FoodPolicy policy) =>
        policy.Focus == FoodFocus.Fishing || State.World.SeparateShores ? 75 :
        KnowsFood(nation, 1, "game-trails") ? 54 : 35;

    private const int ShoalSearchDistance = 17;

    private float CareRadius(Nation owner, bool hospital, bool powered) =>
        (owner.Research.Completed.Contains("telemedicine") && powered ? 60 : 24) +
        (hospital && powered && HasService(owner, "clinical-network") ? 36 : 0);

    public float WorkRange(Building site)
    {
        if (!site.Complete || site.Health <= 0) return 0;
        if (HasFood && site.Kind is BuildingKind.GatheringCamp or BuildingKind.HuntingCamp)
            return WildSearchDistance(site.Nation, FoodPlan(site.Nation));
        if (HasFood && IsPort(site.Kind)) return ShoalSearchDistance;
        if (HasAges && site.Kind is BuildingKind.Clinic or BuildingKind.Hospital)
            return site.Design is { Paused: false, ReservedBy: 0 } && OnDuty(site)
                ? CareRadius(State.Nations[site.Nation], site.Kind == BuildingKind.Hospital, Connected(site)) : 0;
        if (HasAges && site.Kind is BuildingKind.Substation or BuildingKind.PowerStation) return GridReach(site);
        if (site.Kind == BuildingKind.Windmill && Workers(site.Id) > 0) return Rules.Buildings[site.Kind].ProcessingRange;
        return Rules.Buildings[site.Kind].Jobs > 0 ? Rules.Buildings[site.Kind].Radius + 1.5f : 0;
    }
}
