namespace Sovereign.Core;

public readonly record struct RelationChange(int Day, string Event, float Trust, float Grievance, float Fear);

public sealed class DiplomaticMemory
{
    public int Viewer { get; set; }
    public int Other { get; set; }
    public int LastEventDay { get; set; }
    public int LastBreachDay { get; set; }
    public List<RelationChange> Changes { get; set; } = [];

    public bool RecentBreach(int day) => LastBreachDay > 0 && day < LastBreachDay + CampaignDate.DaysPerYear * 3;
}

public sealed partial class Simulation
{
    private void ChangeRelation(int viewer, int other, float trust, float grievance, string cause = "Initial relations",
        float fear = 0, bool breach = false)
    {
        string key = $"{viewer}/{other}";
        if (!State.Relations.TryGetValue(key, out var relation))
            State.Relations.Add(key, relation = new Relation());
        var memory = relation.Memory ??= new DiplomaticMemory { Viewer = viewer, Other = other };
        memory.LastEventDay = Day;
        if (breach) memory.LastBreachDay = Day;
        ApplyRelationChange(relation, cause, trust, grievance, fear);
    }

    private void ApplyRelationChange(Relation relation, string cause, float trust, float grievance, float fear)
    {
        var notes = relation.Memory!.Changes;
        float priorTrust = relation.Trust, priorGrievance = relation.Grievance, priorFear = relation.Fear;
        relation.Trust = Math.Clamp(priorTrust + trust, -100, 100);
        relation.Grievance = Math.Clamp(priorGrievance + grievance, 0, 100);
        relation.Fear = Math.Clamp(priorFear + fear, 0, 100);
        var note = new RelationChange(Day, cause, relation.Trust - priorTrust, relation.Grievance - priorGrievance,
            relation.Fear - priorFear);
        if (note.Trust == 0 && note.Grievance == 0 && note.Fear == 0) return;
        // Merge repeated incidents from the same day at the point of entry.
        if (notes.Count > 0 && notes[^1].Day == Day && notes[^1].Event == cause)
        {
            var last = notes[^1];
            notes[^1] = new(Day, cause, last.Trust + note.Trust, last.Grievance + note.Grievance, last.Fear + note.Fear);
            return;
        }
        if (notes.Count >= 12) notes.RemoveAt(0);
        notes.Add(note);
    }

    private void ReviewDiplomaticMemory()
    {
        foreach (var relation in State.Relations.Values)
        {
            // Legacy relations lack reliable dates. Begin only with a recorded event.
            if (relation.Memory is not { } memory) continue;
            int quiet = Day - memory.LastEventDay;
            if (quiet < CampaignDate.DaysPerYear || quiet % 8 != 0 || memory.RecentBreach(Day) ||
                MayFight(memory.Viewer, memory.Other) || ActiveAgreements(memory.Viewer, memory.Other).Any() ||
                memory.Changes.Count != 0 && memory.Changes[^1].Day == Day) continue;
            ApplyRelationChange(relation, "Time at peace without contact", -Math.Clamp(relation.Trust, -1, 1), -1, -1);
        }
    }
}
