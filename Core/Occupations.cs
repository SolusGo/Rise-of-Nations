namespace Sovereign.Core;

public sealed partial class Simulation
{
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
            var nearby = soldiers.Where(c => c.Position.DistanceTo(town.Center) <= 17).ToLookup(c => c.Nation);
            int defense = nearby[town.Nation].Count();
            var contender = nearby.Where(group => MayFight(town.Nation, group.Key) && group.Count() >= Math.Max(3, defense + 2))
                .OrderByDescending(group => group.Count()).ThenBy(group => group.Key).FirstOrDefault();
            int? claiming = town.AbandonedDay is null && town.Residents > 0 ? contender?.Key : null;
            if (town.OccupyingNation != claiming)
            {
                if (town.OccupyingNation is int former && town.OccupationDays >= 3)
                    Record(HistoricalEventKind.Occupation, town.Nation, town.Id, town.Name, town.Center,
                        "Occupation ended", former, witnesses: [town.Nation, former]);
                town.OccupyingNation = claiming;
                town.OccupationDays = 0;
            }
            if (claiming is not int occupier || town.OccupationDays >= 3) continue;
            town.OccupationDays++;
            if (town.OccupationDays == 3)
            {
                SeekSurrender(town, occupier);
                Record(HistoricalEventKind.Occupation, town.Nation, town.Id, town.Name, town.Center,
                    "Occupation established", occupier, witnesses: [town.Nation, occupier]);
            }
        }
    }
}
