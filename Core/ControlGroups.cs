namespace Sovereign.Core;

// Static IDs keep their original save format. Linked groups only store the
// membership rule and explicit edits, never a stale copy of an entire company.
public enum GroupSource { Static, Company, Military, Workers, Independent, Carriers, Builders, UnitType }
public sealed class GroupProfile
{
    public GroupSource Source { get; set; }
    public int Company { get; set; }
    public UnitKind Type { get; set; }
    public string Name { get; set; } = "";
    public string Symbol { get; set; } = "";
    public string Tint { get; set; } = "";
    public int[] Excluded { get; set; } = [];
}

public readonly record struct MapBookmark(string Name, Point Position, float Zoom, float Rotation, bool KeepLens);

public sealed class CommandChart
{
    public bool LinkNewCompanies { get; set; }
    public SortedDictionary<int, GroupProfile> Profiles { get; set; } = [];
    public SortedDictionary<int, MapBookmark> Views { get; set; } = [];
}

public sealed partial class Simulation
{
    private bool CanEditSlot(int nation, int slot) => slot is >= 1 and <= 9 &&
        nation >= 0 && nation < State.Nations.Count && !State.Nations[nation].Computer;

    public GroupProfile? GroupInfo(int nation, int slot) => State.Nations[nation].Chart?.Profiles.GetValueOrDefault(slot);

    public int FreeGroup(int nation) => Enumerable.Range(1, 9).FirstOrDefault(slot =>
        !State.Nations[nation].ControlGroups.ContainsKey(slot) && GroupInfo(nation, slot) is null);

    public IReadOnlyList<int> GroupMembers(int nation, int number)
    {
        if (number is < 1 or > 9 || (uint)nation >= (uint)State.Nations.Count) return [];
        var profile = GroupInfo(nation, number);
        var extra = State.Nations[nation].ControlGroups.GetValueOrDefault(number);
        if (profile is null or { Source: GroupSource.Static })
            return extra is null ? [] : extra.Where(id => EligibleGroupUnit(nation, id)).ToArray();
        IEnumerable<int> source;
        if (profile.Source == GroupSource.Company)
        {
            if (ActiveCompany(nation, profile.Company) is not Company company) return [];
            source = company.Members.Where(id => State.Citizens.GetValueOrDefault(id) is { Unit: not null } member &&
                member.Company == company.Id);
        }
        else
        {
            source = State.Citizens.Values.Where(person => person.Nation == nation && (profile.Source switch
            {
                GroupSource.Military => person.Unit is not null,
                GroupSource.Workers => person.Unit is null,
                GroupSource.Independent => person.Unit is not null && person.Company == 0,
                GroupSource.Carriers => person.Resupply is not null || person.Freight is not null || person.Supply is not null,
                GroupSource.Builders => person.Activity == Activity.Building || person.WorkOrder == WorkerOrder.Build,
                GroupSource.UnitType => person.Unit == profile.Type,
                _ => false
            })).Select(person => person.Id);
        }
        if (extra is { Length: > 0 }) source = source.Union(extra).Order();
        if (profile.Excluded.Length > 0) source = source.Except(profile.Excluded);
        return source.Where(id => EligibleGroupUnit(nation, id)).ToArray();
    }

    public bool AssignGroup(int nation, int number, IEnumerable<int> selection, bool append)
    {
        if (!CanEditSlot(nation, number)) return false;
        var groups = State.Nations[nation].ControlGroups;
        var added = selection.Where(id => EligibleGroupUnit(nation, id)).Distinct().Order().ToArray();
        if (added.Length == 0) return !append && ClearGroup(nation, number);
        var profile = GroupInfo(nation, number);
        if (!append)
        {
            groups[number] = added;
            if (profile is not null)
            {
                profile.Source = GroupSource.Static;
                profile.Company = 0;
                profile.Excluded = [];
            }
            return true;
        }
        // Appending the whole selection must not pin existing members after
        // they leave a company. Only add members outside the live rule.
        if (profile is { Source: not GroupSource.Static })
        {
            profile.Excluded = profile.Excluded.Except(added).ToArray();
            added = added.Except(GroupMembers(nation, number)).ToArray();
        }
        if (added.Length > 0)
            groups[number] = (groups.GetValueOrDefault(number) ?? []).Union(added).Order().ToArray();
        return true;
    }

    public bool RemoveFromGroup(int nation, int slot, IEnumerable<int> selection)
    {
        if (!CanEditSlot(nation, slot)) return false;
        var removed = GroupMembers(nation, slot).Intersect(selection).ToArray();
        if (removed.Length == 0) return false;
        var groups = State.Nations[nation].ControlGroups;
        if (groups.TryGetValue(slot, out var extra))
        {
            var remaining = extra.Except(removed).ToArray();
            if (remaining.Length == 0) groups.Remove(slot);
            else groups[slot] = remaining;
        }
        if (GroupInfo(nation, slot) is { Source: not GroupSource.Static } rule)
            rule.Excluded = rule.Excluded.Union(removed).Order().ToArray();
        return true;
    }

    public bool ClearGroup(int nation, int slot)
    {
        if (!CanEditSlot(nation, slot)) return false;
        var owner = State.Nations[nation];
        bool removed = owner.ControlGroups.Remove(slot);
        return owner.Chart?.Profiles.Remove(slot) == true || removed;
    }

    public bool SwapGroups(int nation, int a, int b)
    {
        if (a == b || !CanEditSlot(nation, a) || !CanEditSlot(nation, b)) return false;
        void Swap<T>(SortedDictionary<int, T> entries)
        {
            bool left = entries.Remove(a, out var one);
            bool right = entries.Remove(b, out var two);
            if (left) entries[b] = one!;
            if (right) entries[a] = two!;
        }
        var owner = State.Nations[nation];
        Swap(owner.ControlGroups);
        if (owner.Chart is { } chart) Swap(chart.Profiles);
        return true;
    }

    public bool SetGroupSource(int nation, int slot, GroupSource source, int company = 0, UnitKind type = default)
    {
        if (!CanEditSlot(nation, slot) || !Enum.IsDefined(source) ||
            source == GroupSource.Company && ActiveCompany(nation, company) is null ||
            source == GroupSource.UnitType && !Rules.Units.ContainsKey(type)) return false;
        if (source == GroupSource.Static)
        {
            var current = GroupMembers(nation, slot);
            return current.Count != 0 && AssignGroup(nation, slot, current, false);
        }
        var owner = State.Nations[nation];
        var rule = GroupInfo(nation, slot) ?? new GroupProfile();
        rule.Source = source;
        rule.Company = source == GroupSource.Company ? company : 0;
        rule.Type = type;
        rule.Excluded = [];
        (owner.Chart ??= new()).Profiles[slot] = rule;
        owner.ControlGroups.Remove(slot);
        return true;
    }

    public bool DecorateGroup(int nation, int slot, string name, string symbol, string tint)
    {
        if (!CanEditSlot(nation, slot) || !ChartLabel(name) || !ChartLabel(symbol, 2) || !ChartTint(tint)) return false;
        var owner = State.Nations[nation];
        var profile = GroupInfo(nation, slot) ?? new GroupProfile();
        profile.Name = name.Trim();
        profile.Symbol = symbol.Trim();
        profile.Tint = tint;
        (owner.Chart ??= new()).Profiles[slot] = profile;
        return true;
    }

    private static bool ChartLabel(string? label, int length = 32) =>
        label is not null && label.Length <= length && !label.Any(char.IsControl);
    private static bool ChartTint(string? tint) => tint == "" || tint is { Length: 6 } && tint.All(char.IsAsciiHexDigit);

    private void AssignCompanySlot(Company company)
    {
        int nation = company.Nation;
        if (State.Nations[nation].Chart?.LinkNewCompanies != true) return;
        int slot = FreeGroup(nation);
        if (slot > 0) SetGroupSource(nation, slot, GroupSource.Company, company.Id);
    }

    private void ReleaseCompanySlots(Company company)
    {
        if (State.Nations[company.Nation].Chart is not { } chart) return;
        foreach (var slot in chart.Profiles.Where(item => item.Value.Source == GroupSource.Company &&
            item.Value.Company == company.Id).Select(item => item.Key).ToArray())
            ClearGroup(company.Nation, slot);
    }

    public IEnumerable<Citizen> IdleWorkers(int nation) => (_inTick ? (IEnumerable<Citizen>)ReviewRoster(nation, national:true) : State.Citizens.Values).Where(person =>
        CanOrder(person, nation) && person.WarehousePost == 0 && (!person.Moving || person.WorkerRallySite != 0) && person.Cargo <= 0 && person.Workplace == 0 &&
        person.WorkOrder is WorkerOrder.Automatic or WorkerOrder.Hold && person.Activity == Activity.Idle);

    private bool EligibleGroupUnit(int nation, int id) => State.Citizens.TryGetValue(id, out var person) &&
        person.Nation == nation && person.Health > 0 && person.Field is not {Captor:>=0} && person.Embarked == 0 && !person.Reserved &&
        (person.Unit is not null || CanOrder(person, nation));

    // Keep temporarily embarked members in static groups. They reappear
    // automatically once the same living citizen can take orders again.
    private bool RetainGroupUnit(int nation, int id) => State.Citizens.TryGetValue(id, out var person) &&
        person.Nation == nation && person.Health > 0 && (person.Unit is not null || person.Adult && person.Age < Rules.RetirementAge);

    private void PruneControlGroups()
    {
        foreach (var nation in State.Nations)
        {
            var groups = nation.ControlGroups;
            if (groups.Count > 0)
            foreach (int slot in groups.Keys.ToArray())
            {
                var ids = groups[slot];
                if (ids is null || slot is < 1 or > 9) { groups.Remove(slot); continue; }
                if (Array.TrueForAll(ids, id => RetainGroupUnit(nation.Id, id))) continue;
                int[] living = Array.FindAll(ids, id => RetainGroupUnit(nation.Id, id));
                if (living.Length == 0) groups.Remove(slot);
                else groups[slot] = living;
            }
            if (nation.Chart is not { Profiles.Count: > 0 } chart) continue;
            foreach (var slot in chart.Profiles.Keys.ToArray())
            {
                var profile = chart.Profiles[slot];
                if (profile.Source == GroupSource.Company && ActiveCompany(nation.Id, profile.Company) is null)
                {
                    chart.Profiles.Remove(slot);
                    groups.Remove(slot);
                }
                else if (profile.Excluded.Length > 0)
                    profile.Excluded = Array.FindAll(profile.Excluded, id => RetainGroupUnit(nation.Id, id));
            }
        }
    }

    private bool ValidView(MapBookmark view) => ChartLabel(view.Name) &&
        float.IsFinite(view.Position.X) && float.IsFinite(view.Position.Y) &&
        Math.Abs(view.Position.X) <= Terrain.Half && Math.Abs(view.Position.Y) <= Terrain.Half &&
        float.IsFinite(view.Zoom) && view.Zoom >= 8 && view.Zoom <= Terrain.Half * 2.04f &&
        float.IsFinite(view.Rotation);

    public bool SetView(int nation, int slot, MapBookmark view)
    {
        if (!CanEditSlot(nation, slot) || !ValidView(view)) return false;
        (State.Nations[nation].Chart ??= new()).Views[slot] = view;
        return true;
    }

    private void RestoreCommandCharts()
    {
        foreach (var nation in State.Nations)
        {
            nation.ControlGroups ??= [];
            foreach (var (slot, ids) in nation.ControlGroups.ToArray())
                if (ids is not null) nation.ControlGroups[slot] = ids.Distinct().Order().ToArray();
            if (nation.Chart is not { } chart) continue;
            chart.Views ??= [];
            chart.Profiles ??= [];
            foreach (var (slot, view) in chart.Views.ToArray())
                if (slot is < 1 or > 9 || !ValidView(view)) chart.Views.Remove(slot);
            foreach (var (slot, profile) in chart.Profiles.ToArray())
            {
                if (slot is < 1 or > 9 || profile is null || !Enum.IsDefined(profile.Source) ||
                    !ChartLabel(profile.Name) || !ChartLabel(profile.Symbol, 2) || !ChartTint(profile.Tint) ||
                    profile.Source == GroupSource.UnitType && !Rules.Units.ContainsKey(profile.Type))
                    chart.Profiles.Remove(slot);
                else profile.Excluded = (profile.Excluded ?? []).Distinct().Order().ToArray();
            }
        }
        PruneControlGroups();
    }
}
