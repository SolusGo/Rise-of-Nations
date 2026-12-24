namespace Sovereign.Core;

public enum SoldierRank { Recruit, Seasoned, Veteran, Officer }
public enum SoldierStance { Advance, Defend, Passive }
public sealed record PlannedOrder(Order Order, Point Destination, Formation Formation);

public sealed class Company
{
    public int Id { get; set; }
    public int Nation { get; set; }
    public string Name { get; set; } = "";
    public int Commander { get; set; }
    public int[] Members { get; set; } = [];
    public Point Rally { get; set; }
    public int Casualties { get; set; }
    public int LastLossDay { get; set; }
}

public sealed class ServiceRules
{
    public float[] PromotionExperience { get; set; } = [0, 10, 28, 55];
    public float CommandRadius { get; set; } = 13;
    public float CommandMorale { get; set; } = 8;
}

public sealed partial class Simulation
{
    public SoldierRank Rank(Citizen soldier)
    {
        int level = Array.FindLastIndex(Rules.Service.PromotionExperience, value => soldier.Experience >= value);
        return (SoldierRank)Math.Max(level, 0);
    }

    public Company? FormCompany(int nation, IEnumerable<int> ids, string title)
    {
        string name = title.Trim();
        int[] members = ids.Distinct().Where(id => State.Citizens.TryGetValue(id, out var person) &&
            person.Nation == nation && person.Health > 0 && person.Unit is not null).Order().ToArray();
        if (members.Length == 0 || name.Length is < 1 or > 36 || name.Any(char.IsControl) ||
            State.Companies.Values.Any(c => c.Nation == nation && c.Members.Length > 0 &&
                c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return null;
        var company = new Company
        {
            Id = State.NextCompanyId++, Nation = nation, Name = name, Members = members, Rally = State.Nations[nation].Capital
        };
        foreach (int member in members)
        {
            var soldier = State.Citizens[member];
            if (State.Companies.TryGetValue(soldier.Company, out var former))
                former.Members = former.Members.Where(id => id != member).ToArray();
            soldier.Company = company.Id;
        }
        State.Companies.Add(company.Id, company);
        ReviewCompanies();
        Record(HistoricalEventKind.Company, nation, company.Id, name, company.Rally, "Company mustered", company.Commander, members.Length);
        return company;
    }

    public int SetStance(int nation, IEnumerable<int> units, SoldierStance stance)
    {
        if (!Enum.IsDefined(stance)) return 0;
        int changed = 0;
        foreach (int id in units.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var soldier) || soldier.Nation != nation || soldier.Health <= 0 ||
                soldier.Unit is null) continue;
            soldier.Stance = stance;
            if (stance == SoldierStance.Passive) soldier.CombatAim = null;
            changed++;
        }
        return changed;
    }

    public bool SetCompanyRally(int nation, int company, Point target)
    {
        if (!State.Companies.TryGetValue(company, out var force) || force.Nation != nation ||
            !Terrain.Walkable(target) || BlocksMovement(nation, target))
            return false;
        force.Rally = target;
        return true;
    }

    public int Demobilise(int nation, IEnumerable<int> units)
    {
        int released = 0;
        foreach (int id in units.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var person) || person.Nation != nation || person.Health <= 0 ||
                person.Activity == Activity.Fighting || person.Unit is not UnitKind unit) continue;
            if (State.Companies.TryGetValue(person.Company, out var force))
                force.Members = force.Members.Where(member => member != person.Id).ToArray();
            person.Health = Math.Clamp(person.Health * 100 / Rules.Units[unit].Health, 1, 100);
            person.Unit = null;
            person.Company = 0;
            person.Order = Order.Hold;
            person.Orders.Clear();
            person.PatrolReturn = null;
            person.CombatAim = null;
            person.WorkOrder = WorkerOrder.Automatic;
            Release(person);
            if (person.Rations > 0)
            {
                person.CargoKind = Resource.Food;
                person.Cargo = person.Rations;
                person.CargoAlreadyCounted = true;
                person.Rations = 0;
            }
            Record(HistoricalEventKind.Demobilisation, nation, person.Id, person.PersonalName, person.Position, UnitName(unit));
            released++;
        }
        if (released > 0) ReviewCompanies();
        return released;
    }

    public int QueueOrders(int nation, IEnumerable<int> ids, Order order, Point destination, Formation formation)
    {
        if (order is not (Order.Move or Order.AttackMove or Order.Patrol) || !Terrain.Walkable(destination))
            return 0;
        int queued = 0;
        foreach (var id in ids.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var unit) || unit.Unit is null || unit.Nation != nation ||
                unit.Health <= 0 || unit.Orders.Count >= 8) continue;
            if (!unit.Moving && unit.Order == Order.Hold && unit.Orders.Count == 0)
                queued += Command(nation, [unit.Id], order, destination, formation);
            else
            {
                unit.Orders.Add(new PlannedOrder(order, destination, formation));
                queued++;
            }
        }
        return queued;
    }

    private void AdvanceMilitaryQueue(Citizen unit)
    {
        if (unit.Moving || unit.Activity == Activity.Fighting || unit.Orders.Count == 0 ||
            unit.Order != Order.Hold && unit.Position.DistanceTo(unit.OrderPoint) > .9f)
            return;
        var next = unit.Orders[0];
        unit.Orders.RemoveAt(0);
        if (Command(unit.Nation, [unit.Id], next.Order, next.Destination, next.Formation, preserveQueue: true) == 0)
            Tell(unit.Nation, $"{unit.PersonalName} could not reach a queued destination.");
    }

    public int Retreat(int nation, IEnumerable<int> ids)
    {
        int retreated = 0;
        foreach (var group in ids.Distinct().Where(State.Citizens.ContainsKey).GroupBy(id => State.Citizens[id].Company))
        {
            Point marshal = State.Companies.TryGetValue(group.Key, out var company) && company.Nation == nation
                ? company.Rally : State.Nations[nation].Capital;
            retreated += Command(nation, group, Order.Move, marshal, Formation.Column);
        }
        return retreated;
    }

    private void ReviewCompanies()
    {
        foreach (var force in State.Companies.Values)
        {
            force.Members = force.Members.Where(id => State.Citizens.TryGetValue(id, out var soldier) &&
                soldier.Nation == force.Nation && soldier.Health > 0 && soldier.Unit is not null && soldier.Company == force.Id)
                .ToArray();
            if (force.Members.Contains(force.Commander)) continue;
            int commander = force.Members.Select(id => State.Citizens[id])
                .OrderByDescending(p => p.Experience).ThenByDescending(p => p.ServiceDays).ThenBy(p => p.Id).FirstOrDefault()?.Id ?? 0;
            if (commander == force.Commander) continue;
            force.Commander = commander;
            if (commander != 0)
                Record(HistoricalEventKind.Command, force.Nation, commander, State.Citizens[commander].PersonalName,
                    State.Citizens[commander].Position, $"Appointed to lead {force.Name}", force.Id);
        }
    }

    private void AddExperience(Citizen soldier, float amount)
    {
        var prior = Rank(soldier);
        soldier.Experience = Math.Min(160, soldier.Experience + amount);
        if (Rank(soldier) != prior)
            Record(HistoricalEventKind.Promotion, soldier.Nation, soldier.Id, soldier.PersonalName, soldier.Position,
                Rank(soldier).ToString(), soldier.Company, soldier.Experience);
    }

    private float CommandMorale(Citizen soldier)
    {
        if (!State.Companies.TryGetValue(soldier.Company, out var company))
            return 0;
        float losses = company.Casualties > 0 && Day - company.LastLossDay <= 2 ? -8 : 0;
        if (State.Citizens.TryGetValue(company.Commander, out var leader) && leader.Health > 0 &&
            leader.Position.DistanceTo(soldier.Position) <= Rules.Service.CommandRadius)
            return losses + Rules.Service.CommandMorale;
        return losses;
    }

    private void RegisterCompanyLoss(Citizen person)
    {
        if (State.Companies.TryGetValue(person.Company, out var company))
        {
            company.Casualties++;
            company.LastLossDay = Day;
        }
    }
}
