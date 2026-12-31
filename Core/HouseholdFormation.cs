namespace Sovereign.Core;

public readonly record struct HouseholdTrial(int Nation, int Account, int Home, int Since);

public sealed partial class Simulation
{
    public const int HouseholdDays = 3;

    // Membership is independent of lineage and residence. A new household
    // gets its founder's existing ID, never a new simulation or citizen ID.
    private void ReviewHouseholds(Citizen[] people, HashSet<int> claimed, DailyGroups? groups = null)
    {
        groups ??= new();
        groups.Clear();
        foreach (var person in people)
        {
            // Legacy individual accounts never participate in a branch.
            if (person.Household == 0) person.HouseholdTrial = default;
            else groups.Add(person.Household, person);
        }
        for (int i = 0; i < groups.Count; i++)
        {
            var family = groups[i];
            if (family.Count == 1)
            {
                family[0].HouseholdTrial = default;
                continue;
            }
            int account = family[0].Household;
            Citizen? anchor = null;
            bool travelling = false;
            foreach (var member in family)
            {
                // A domestic move affects one resident. A crossing is
                // booked for the whole family, including its dependants.
                travelling |= member.Migration is { UsesProvisions: true } or { AdmittedNation: not null };
                if (member.Adult && (anchor is null || member.Id == account)) anchor = member;
            }
            if (travelling || anchor is null)
            {
                foreach (var member in family) member.HouseholdTrial = default;
                continue;
            }

            // The founder (or first surviving adult) keeps the original
            // account. Never split a family just because they share a hall.
            bool extended = family.Count > Rules.Buildings[BuildingKind.House].Housing;
            Dictionary<int, List<Citizen>>? settled = null;
            foreach (var adult in family)
            {
                if (!adult.Adult || adult.Migration is not null || adult == anchor || adult.Home == anchor.Home || adult.Home == 0 ||
                    adult.SeekingHomeSince > 0 || adult.Embarked != 0 || adult.IslandCamp != 0 || adult.Court is not null ||
                    !State.Buildings.TryGetValue(adult.Home, out var dwelling) || dwelling.Nation != adult.Nation ||
                    dwelling.Kind != BuildingKind.House || !dwelling.Complete || dwelling.Health <= 0 ||
                    SettlementOf(dwelling)?.OccupyingNation is not null ||
                    (!extended && !family.Any(c => !c.Adult && c.Parent == adult.Id)))
                {
                    adult.HouseholdTrial = default;
                    continue;
                }

                var trial = adult.HouseholdTrial;
                if (trial.Home != adult.Home || trial.Account != account || trial.Nation != adult.Nation)
                {
                    adult.HouseholdTrial = new(adult.Nation, account, adult.Home, Day);
                    continue;
                }
                if (Day - trial.Since < HouseholdDays) continue;
                settled ??= [];
                if (!settled.TryGetValue(adult.Home, out var members)) settled.Add(adult.Home, members = []);
                members.Add(adult);
            }
            if (settled is null) continue;
            Dictionary<int, int>? parents = null;
            foreach (var (home, adults) in settled)
            {
                // A bed assignment alone is insufficient. At least one adult
                // must actually have returned home during the settling period.
                var founder = adults.FirstOrDefault(c => c.RestedDay > c.HouseholdTrial.Since &&
                    c.Unit is null && !c.Reserved && c.AgentMission == 0 && !claimed.Contains(c.Id));
                if (founder is null) continue;
                claimed.Add(founder.Id);
                parents ??= [];
                foreach (var adult in adults)
                {
                    parents.Add(adult.Id, founder.Id);
                    adult.Household = founder.Id;
                    adult.HouseholdTrial = default;
                }
                Record(HistoricalEventKind.HouseholdFounded, founder.Nation, founder.Id, founder.PersonalName,
                    State.Buildings[home].Position, $"Established household #{founder.Id} at house #{home} from household #{account}.", home);
            }
            // Minors share a parent's account even when their assigned bed is
            // elsewhere. Money, kinship, jobs, service, and homes stay intact.
            if (parents is null) continue;
            foreach (var child in family)
                if (!child.Adult && parents.TryGetValue(child.Parent, out int branch)) child.Household = branch;
        }
    }
}
