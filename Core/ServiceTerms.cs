namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool FightingWar(int id) => State.Wars.Values.Any(w => w.Ended == null &&
        (w.Attackers.Contains(id) || w.Defenders.Contains(id)));

    private void BeginServiceTerm(Citizen recruit)
    {
        recruit.ServiceUntil = PolicyActive(recruit.Nation, CivicPolicy.FixedService) ? Day + CampaignDate.DaysPerYear : 0;
    }

    private string? DeferredRelease(Citizen person)
    {
        if (person.Embarked != 0) return "Disembark first";
        if (person.Activity == Activity.Fighting) return "In combat";
        if (FightingWar(person.Nation)) return "Wartime extension";
        if (Borders.OwnerAt(person.Position) != person.Nation) return "Return to friendly territory";
        if (person.Moving) return "Travelling";
        return null;
    }

    public string ServiceTerm(Citizen person)
    {
        if (person.ServiceUntil == 0) return "Open service";
        string date = new CampaignDate(person.ServiceUntil).ToString();
        return Day < person.ServiceUntil ? $"Term ends {date}" :
            $"Due {date} · {DeferredRelease(person) ?? "Release at next daily review"}";
    }

    private void ReviewServiceTerms()
    {
        var due = State.Citizens.Values.Where(c => c.Unit != null && c.Health > 0 &&
            c.ServiceUntil > 0 && c.ServiceUntil <= Day).ToArray();
        foreach (var group in due.GroupBy(c => c.Nation))
        {
            var release = new List<int>();
            foreach (var person in group)
            {
                if (DeferredRelease(person) is not string why) release.Add(person.Id);
                else if (Day == person.ServiceUntil)
                    Tell(person.Nation, $"{person.PersonalName}'s service is extended. {why}. See Service register.");
            }
            if (release.Count == 0) continue;
            int count = Discharge(group.Key, release, completed: true);
            if (count > 0) Tell(group.Key, $"{count} completed service and returned to civilian life. See Service register.");
        }
    }

    private string VeteransPay(Citizen soldier)
    {
        if (!PolicyActive(soldier.Nation, CivicPolicy.VeteransPay) ||
            soldier.ServiceDays - soldier.LastPaidService < CampaignDate.DaysPerYear / 2) return "";
        float grant = 3 * Rules.DailyWage;
        var nation = State.Nations[soldier.Nation];
        if (!CanFundInitiative(nation, grant)) return " · veterans’ pay withheld to protect payroll and defence";
        nation.Spend(Resource.Gold, grant);
        soldier.Wealth += grant;
        soldier.LastPaidService = soldier.ServiceDays;
        return $" · {grant:0.##} gold veterans’ pay";
    }
}
