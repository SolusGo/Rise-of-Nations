namespace Sovereign.Core;

public readonly record struct SiegeReport(int Ready, int Screened, int Wounded, int NeedFood, int Days);

public sealed partial class Simulation
{
    private const float ControlRadius = 17;
    private enum Approach { Ready, Screened, Wounded, NeedFood }

    private Approach AssessGuard(Citizen soldier, Settlement town)
    {
        if (soldier.Health < Rules.Units[soldier.Unit!.Value].Health * .35f) return Approach.Wounded;
        if (StructureScreens(soldier.Nation, soldier.Position, town.Center)) return Approach.Screened;
        if (UsesFieldRations(soldier) && soldier.Rations + .0001f < FieldMeal(soldier)) return Approach.NeedFood;
        return Approach.Ready;
    }

    private bool CanHold(Citizen soldier, Settlement town)
    {
        var status = AssessGuard(soldier, town);
        // Daily control is reviewed just after eating. A guard who ate the
        // last meal can keep an existing position until tomorrow's delivery.
        return status == Approach.Ready || status == Approach.NeedFood &&
            town.OccupyingNation == soldier.Nation && soldier.ShortMeals == 0;
    }

    // Only describe the viewer's troops. Do not reveal unseen defenders or
    // even the presence of a siege at an unobserved enemy settlement.
    public SiegeReport? InspectSiege(int viewer, Settlement town)
    {
        if (viewer < 0 || viewer >= State.Nations.Count || !HasDiplomacy || town.AbandonedDay is not null ||
            !MayFight(viewer, town.Nation) || VisibilityAt(viewer, town.Center) != Sight.Visible) return null;
        int ready = 0, screened = 0, wounded = 0, food = 0;
        foreach (var person in State.Citizens.Values)
        {
            if (person.Nation != viewer || person.Unit is null or UnitKind.FlagBearer || person.Health <= 0 ||
                person.Embarked != 0 || person.Position.DistanceTo(town.Center) > ControlRadius) continue;
            switch (AssessGuard(person, town))
            {
                case Approach.Screened: screened++; break;
                case Approach.Wounded: wounded++; break;
                case Approach.NeedFood: food++; break;
                default: ready++; break;
            }
        }
        return new SiegeReport(ready, screened, wounded, food, town.OccupyingNation == viewer ? town.OccupationDays : 0);
    }

    public int? Occupant(Settlement town) => town.OccupationDays >= 3 && town.OccupyingNation is int nation &&
        town.AbandonedDay is null && town.Residents > 0 && MayFight(nation, town.Nation) ? nation : null;

    private void ReviewOccupations()
    {
        if (!HasDiplomacy || !State.Wars.Values.Any(w => w.Ended is null) &&
            !State.Settlements.Values.Any(s => s.OccupyingNation is not null)) return;
        var soldiers = State.Citizens.Values.Where(person => person.Health > 0 && person.Embarked == 0 &&
            person.Unit is not (null or UnitKind.FlagBearer)).ToArray();
        foreach (var town in State.Settlements.Values)
        {
            var nearby = soldiers.Where(c => c.Position.DistanceTo(town.Center) <= ControlRadius).ToLookup(c => c.Nation);
            int defense = nearby[town.Nation].Count();
            int minimum = Math.Max(3, defense + 2);
            int? claiming = town.AbandonedDay is null && town.Residents > 0
                ? nearby.Where(group => group.Count() >= minimum && MayFight(town.Nation, group.Key))
                    .Select(group => (Nation: group.Key, Guards: group.Count(c => CanHold(c, town))))
                    .Where(front => front.Guards >= minimum)
                    .OrderByDescending(front => front.Guards).ThenBy(front => front.Nation)
                    .Select(front => (int?)front.Nation).FirstOrDefault()
                : null;
            if (town.OccupyingNation != claiming)
            {
                if (town.OccupyingNation is int former)
                    Record(HistoricalEventKind.Occupation, town.Nation, town.Id, town.Name, town.Center,
                        town.OccupationDays >= 3 ? "Occupation ended" : "Siege lifted", former, witnesses: [town.Nation, former]);
                if (claiming is int attacker)
                {
                    Record(HistoricalEventKind.Occupation, town.Nation, town.Id, town.Name, town.Center,
                        "Siege began", attacker, witnesses: [town.Nation, attacker]);
                    Tell(town.Nation, $"{town.Name} is under siege. Reinforce the town or cut the enemy's supply line.");
                }
                town.OccupyingNation = claiming;
                town.OccupationDays = 0;
            }
            if (claiming is not int occupier) continue;
            if (town.OccupationDays < 3 && ++town.OccupationDays == 3)
            {
                if (HasDiplomacy) ChangeRelation(town.Nation, occupier, -8, 12, "Occupied a settlement", fear: 4);
                Record(HistoricalEventKind.Occupation, town.Nation, town.Id, town.Name, town.Center,
                    "Occupation established", occupier, witnesses: [town.Nation, occupier]);
            }
            if (town.OccupationDays >= 3) SeekSurrender(town, occupier);
        }
    }
}
