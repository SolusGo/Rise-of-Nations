namespace Sovereign.Core;

public sealed partial class Simulation
{
    public IReadOnlyList<int> GroupMembers(int nation, int number)
    {
        if (!State.Nations[nation].ControlGroups.TryGetValue(number, out var group)) return [];
        return group.Where(id => EligibleGroupUnit(nation, id)).ToArray();
    }

    public bool AssignGroup(int nation, int number, IEnumerable<int> selection, bool append)
    {
        if (number is < 1 or > 9 || State.Nations[nation].Computer) return false;
        var groups = State.Nations[nation].ControlGroups;
        var members = (append ? selection.Concat(GroupMembers(nation, number)) : selection)
            .Where(id => EligibleGroupUnit(nation, id)).Distinct().Order().ToArray();
        if (members.Length == 0)
            return !append && groups.Remove(number);
        groups[number] = members;
        return true;
    }

    public IEnumerable<Citizen> IdleWorkers(int nation) => State.Citizens.Values.Where(person =>
        CanOrder(person, nation) && !person.Moving && person.Cargo <= 0 && person.Workplace == 0 &&
        person.WorkOrder is WorkerOrder.Automatic or WorkerOrder.Hold && person.Activity == Activity.Idle);

    private bool EligibleGroupUnit(int nation, int id) => State.Citizens.TryGetValue(id, out var person) &&
        person.Nation == nation && person.Health > 0 && (person.Unit is not null || CanOrder(person, nation));

    private void PruneControlGroups()
    {
        foreach (var nation in State.Nations)
        foreach (int number in nation.ControlGroups.Keys.ToArray())
        {
            var living = GroupMembers(nation.Id, number);
            if (living.Count == 0) nation.ControlGroups.Remove(number);
            else if (living.Count != nation.ControlGroups[number].Length) nation.ControlGroups[number] = living.ToArray();
        }
    }
}
