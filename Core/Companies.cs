namespace Sovereign.Core;

public enum SoldierRank { Recruit, Seasoned, Veteran, Officer }
public enum SoldierStance { Advance, Defend, Passive }
public sealed record PlannedOrder(Order Order, Point Destination, Formation Formation)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FieldTarget? Objective { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public MarchIntent? Intent { get; init; }
}

public sealed class Company
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FieldOrders? FieldFood { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int ProvisionDays {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ResumeFoodSupply {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ArmouredSupport? Armour {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<UnitKind,string>? Templates {get;set;}
    public int Id { get; set; }
    public int Nation { get; set; }
    public string Name { get; set; } = "";
    public int Commander { get; set; }
    public int[] Members { get; set; } = [];
    public Point Rally { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FormationPlan? PreferredFormation { get; set; }
    public int Casualties { get; set; }
    public int LastLossDay { get; set; }
    public bool Archived { get; set; }
    public bool MaintainStrength { get; set; }
    public int ReinforcementBarracks { get; set; }
    public int AlternateBarracks { get; set; }
    public int RecruitmentPriority { get; set; }
    public SortedDictionary<UnitKind, int> Targets { get; set; } = [];
    public int ReserveWorkers { get; set; } = 4;
    public float ReserveTreasury { get; set; } = 20;
    public float MinimumMealCoverage { get; set; } = .95f;
    public float DailyRecruitmentBudget { get; set; } = 60;
    public int RecruitmentDay { get; set; }
    public float RecruitmentSpent { get; set; }
    public string? ReplacementBlocker { get; set; }
    public bool AutoResupply { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool HireCarts { get; set; }
    public float CivilianFoodReserve { get; set; } = 10;
    public int CarrierLimit { get; set; } = 8;
    public int PreferredFoodDepot { get; set; }
    public int SupplyDepot { get; set; }
    public int EstimatedCarriers { get; set; }
    public string? SupplyBlocker { get; set; }
    public int LastSupplyWarningDay { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int LastRouteAlertDay { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool LastRouteExposed { get; set; }
    public long LastRationDelivery { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float FoodSeized { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float FoodLostInTransit { get; set; }
    public int FailedDeliveries { get; set; }
    public int BackupFoodDepot { get; set; }
    public float ExpectedRoundTrip { get; set; }
    public long SurplusCarrierSince { get; set; }
    public long SupplyReviewTick { get; set; }
    public float DeliveredSinceReview { get; set; }
    public float DeliveredPerDay { get; set; }
    public bool ReturnWhenCritical { get; set; }
    public int MinimumHealth { get; set; } = 30;
    public int MinimumMorale { get; set; } = 25;
    public int MinimumMeals { get; set; } = 1;
    public bool DefendRally { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int GarrisonSite { get; set; }
    public int DefenceRadius { get; set; } = 12;
}

public sealed class ServiceRules
{
    public float[] PromotionExperience { get; set; } = [0, 10, 28, 55];
    public float CommandRadius { get; set; } = 13;
    public float CommandMorale { get; set; } = 8;
    public float MarchMealPerMetre { get; set; } = .0025f;
    public float MealPerAttack { get; set; } = .03f;
    public float ExtraMealLimit { get; set; } = .4f;
    public int DesertionDays { get; set; } = 6;
}

public sealed partial class Simulation
{
    public SoldierRank Rank(Citizen soldier)
    {
        // Called for morale and discipline throughout a formation review.
        // Preserve the last matching threshold even for custom rule sets.
        var thresholds = Rules.Service.PromotionExperience;
        for (int level = thresholds.Length - 1; level > 0; level--)
            if (soldier.Experience >= thresholds[level]) return (SoldierRank)level;
        return (SoldierRank)0;
    }

    public Company? FormCompany(int nation, IEnumerable<int> ids, string title)
    {
        string name = title.Trim();
        int[] members = CompanyCandidates(nation, ids).ToArray();
        if (members.Length == 0 || !ValidCompanyName(nation, name, 0))
            return null;
        var company = new Company
        {
            Id = State.NextCompanyId++, Nation = nation, Name = name, Rally = State.Nations[nation].Capital
        };
        if(HasFood)
        {
            var plan=FoodPlan(nation);
            company.AutoResupply=HasLocalInventories&&plan.Automation&&plan.Military;
            company.ResumeFoodSupply=HasLocalInventories&&!plan.Automation&&plan.Military;
            company.ProvisionDays=plan.ArmyDays;
            company.CivilianFoodReserve=CivilianMealReserve(nation);
        }
        State.Companies.Add(company.Id, company);
        AddCompanyMembers(nation, company.Id, members);
        AssignCompanySlot(company);
        Record(HistoricalEventKind.Company, nation, company.Id, name, company.Rally, "Company mustered", company.Commander, members.Length);
        return company;
    }

    public IEnumerable<int> CompanyCandidates(int nation, IEnumerable<int> ids) =>
        ids.Distinct().Where(id => State.Citizens.TryGetValue(id, out var person) &&
            person.Nation == nation && person.Health > 0 && person.Unit is not null && !person.Reserved).Order();

    private bool ValidCompanyName(int nation, string name, int exception) =>
        name.Length is >= 1 and <= 36 && !name.Any(char.IsControl) &&
        !State.Companies.Values.Any(c => c.Nation == nation && !c.Archived && c.Id != exception &&
            c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private Company? ActiveCompany(int nation, int id) =>
        State.Companies.TryGetValue(id, out var company) && company.Nation == nation && !company.Archived ? company : null;

    public bool RenameCompany(int nation, int id, string title)
    {
        string name = title.Trim();
        if (ActiveCompany(nation, id) is not Company company || !ValidCompanyName(nation, name, id)) return false;
        company.Name = name;
        return true;
    }

    public int AddCompanyMembers(int nation, int id, IEnumerable<int> ids)
    {
        if (ActiveCompany(nation, id) is not Company company) return 0;
        var members = CompanyCandidates(nation, ids).Where(member => State.Citizens[member].Company != id).ToArray();
        if (members.Length == 0) return 0;
        foreach (int member in members)
        {
            var soldier = State.Citizens[member];
            soldier.AwaitingDeployment = false;
            soldier.Company = company.Id;
            soldier.JoiningCompany = 0;
            soldier.DeploymentRally = null;
            soldier.RallySource = 0;
            EndRetreat(soldier);
        }
        company.Members = company.Members.Concat(members).Distinct().Order().ToArray();
        ReviewCompanies();
        return members.Length;
    }

    public int RemoveCompanyMembers(int nation, int id, IEnumerable<int> ids)
    {
        if (ActiveCompany(nation, id) is not Company company) return 0;
        var removed = CompanyCandidates(nation, ids).Where(member => State.Citizens[member].Company == id).ToArray();
        foreach (int member in removed)
        {
            var person = State.Citizens[member];
            person.Company = 0;
            EndRetreat(person);
        }
        if (removed.Length > 0) ReviewCompanies();
        return removed.Length;
    }

    // Retain the existing order and its physical load. In particular a
    // suspended cart cannot become an active carrier just by merging.
    private Citizen[] TransferableRations(int nation, int sourceId, int destinationId)
    {
        if (!HasLocalInventories || sourceId == destinationId ||
            ActiveCompany(nation, sourceId) is not { AutoResupply: true } source ||
            ActiveCompany(nation, destinationId) is not { AutoResupply: true } receiving ||
            !State.Nations[nation].Administration.Supply ||
            !FieldMembers(source).Any() && !FieldMembers(receiving).Any()) return [];
        bool paused = State.Nations[nation].Administration.Paused;
        int available = receiving.CarrierLimit - State.Citizens.Values.Count(p => p.Nation == nation && p.Health > 0 &&
            (p.Resupply?.Company == destinationId || p.PausedDelivery?.Company == destinationId));
        if (available <= 0) return [];
        return State.Citizens.Values.Where(p => CanOrder(p, nation) && p.Cargo > 0 && p.CargoKind == Resource.Food &&
                p.CargoAlreadyCounted && p.PendingTasks is not { Count: > 0 } && p.Workplace == 0 &&
                p.Migration == null && p.Freight == null && p.Supply == null && p.AgentMission == 0 &&
                (paused ? p.WorkOrder == WorkerOrder.Automatic && p.Resupply == null &&
                    p.PausedDelivery is { Automatic: true } held && held.Company == sourceId :
                    p.WorkOrder == WorkerOrder.Resupply && p.Resupply is { Automatic: true } run && run.Company == sourceId))
            .OrderByDescending(p => p.Cargo).ThenBy(p => p.Id).Take(available).ToArray();
    }

    public (int Carriers, float Food) MergeSupplyPreview(int nation, int sourceId, int destinationId)
    {
        var carriers = TransferableRations(nation, sourceId, destinationId);
        return (carriers.Length, carriers.Sum(p => p.Cargo));
    }

    public int MergeCompanies(int nation, int sourceId, int destinationId, bool keepRations = false)
    {
        if (sourceId == destinationId || ActiveCompany(nation, sourceId) is not Company source ||
            ActiveCompany(nation, destinationId) is null) return 0;
        var carriers = keepRations ? TransferableRations(nation, sourceId, destinationId) : [];
        int transferred = AddCompanyMembers(nation, destinationId, source.Members);
        if(transferred>0&&source.Armour!=null&&State.Companies[destinationId].Armour==null)
        {
            State.Companies[destinationId].Armour=source.Armour;
            source.Armour=null;
        }
        foreach (var person in carriers)
        {
            if (person.Resupply is { } trip)
                person.Resupply = trip with { Company = destinationId };
            else if (person.PausedDelivery is { } held)
                person.PausedDelivery = held with { Company = destinationId };
        }
        // Paid training and soldiers already on the road must count towards the
        // merged roster before the next automatic replacement review.
        RedirectRecruits(nation, sourceId, destinationId);
        ArchiveCompany(nation, sourceId);
        Record(HistoricalEventKind.Company, nation, sourceId, source.Name, source.Rally, "Company merged", destinationId, transferred);
        return transferred;
    }

    private void RedirectRecruits(int nation, int source, int destination)
    {
        foreach (var site in State.Buildings.Values)
            if (site.Nation == nation && site.Kind == BuildingKind.Barracks)
                foreach (var recruit in site.Queue)
                    if (recruit.Company == source) recruit.Company = destination;
        foreach (var person in State.Citizens.Values)
            if (person.Nation == nation && person.JoiningCompany == source) person.JoiningCompany = destination;
    }

    public bool ArchiveCompany(int nation, int id)
    {
        if (ActiveCompany(nation, id) is not Company company) return false;
        RemoveCompanyMembers(nation, id, company.Members);
        company.Archived = true;
        ReleaseCompanySlots(company);
        RedirectRecruits(nation, id, 0);
        foreach (var person in State.Citizens.Values.Where(c => c.PausedDelivery?.Company == id))
            person.PausedDelivery = null;
        foreach (var worker in State.Citizens.Values.Where(worker => worker.Resupply?.Company == id))
            UnassignFreight(worker, "The company was archived");
        Record(HistoricalEventKind.Company, nation, id, company.Name, company.Rally, "Company archived");
        return true;
    }

    public int SetStance(int nation, IEnumerable<int> units, SoldierStance stance)
    {
        if (!Enum.IsDefined(stance)) return 0;
        int changed = 0;
        foreach (int id in units.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var soldier) || soldier.Nation != nation || soldier.Health <= 0 ||
                soldier.Unit is null) continue;
            EndRetreat(soldier);
            if (!State.Nations[nation].Computer) soldier.ManualMilitaryOrder = true;
            soldier.Stance = stance;
            if (stance == SoldierStance.Passive) soldier.CombatAim = null;
            changed++;
        }
        return changed;
    }

    public bool SetCompanyRally(int nation, int company, Point target)
    {
        if (ActiveCompany(nation, company) is not Company force ||
            !Terrain.Walkable(target) || BlocksMovement(nation, target))
            return false;
        force.Rally = target;
        return true;
    }

    public int Demobilise(int nation, IEnumerable<int> units) => Discharge(nation, units);

    private int Discharge(int nation, IEnumerable<int> units, bool completed = false, bool desertion = false)
    {
        int released = 0;
        foreach (int id in units.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var person) || person.Nation != nation || person.Health <= 0 ||
                person.Field is {Captor:>=0} || person.Activity == Activity.Fighting || person.Embarked != 0 || person.Unit is not UnitKind unit) continue;
            if (State.Companies.TryGetValue(person.Company, out var force))
                force.Members = force.Members.Where(member => member != person.Id).ToArray();
            person.Health = Math.Clamp(person.Health * 100 / Rules.Units[unit].Health, 1, 100);
            person.AwaitingDeployment = false;
            person.Kit=null;
            person.Field=null;
            person.Unit = null;
            person.ServiceUntil = 0;
            if (completed) person.ReenlistAfter = Math.Max(person.ReenlistAfter, Day + 3);
            person.RamBlows = 0;
            person.ShotsUsed = person.EquipmentWear = 0;
            person.ShortMeals = 0;
            person.FieldEffort = 0;
            person.UnpaidServiceDays = 0;
            person.Company = 0;
            person.JoiningCompany = 0;
            person.DeploymentRally = null;
            EndRetreat(person);
            person.ManualMilitaryOrder = false;
            person.Tactics = null;
            person.RallySource = 0;
            person.Order = Order.Hold;
            person.Objective = null;
            person.Orders.Clear();
            person.PauseOrders = person.LoopRoute = false;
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
            string cause = UnitName(unit) + (completed ? " · completed a fixed term" : "");
            if (!desertion) cause += VeteransPay(person);
            Record(HistoricalEventKind.Demobilisation, nation, person.Id, person.PersonalName, person.Position, cause);
            if (person.Age >= Rules.RetirementAge) Retire(person);
            released++;
        }
        if (released > 0) ReviewCompanies();
        return released;
    }

    public int QueueOrders(int nation, IEnumerable<int> ids, Order order, Point destination, Formation formation,
        FieldTarget? objective = null)
    {
        if (order is not (Order.Move or Order.AttackMove or Order.Patrol or Order.Escort or Order.Focus) ||
            !ResolveDestination(nation, order, objective, ref destination) || !Terrain.Walkable(destination))
            return 0;
        int queued = 0;
        foreach (var id in ids.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var unit) || unit.Unit is null || unit.Nation != nation ||
                unit.Health <= 0 || unit.Embarked != 0 || unit.Orders.Count >= 8 ||
                order == Order.Focus && (unit.Unit == UnitKind.FlagBearer || unit.Stance == SoldierStance.Passive)) continue;
            if (!unit.PauseOrders && !unit.Moving && unit.Order == Order.Hold && unit.Orders.Count == 0)
                queued += Command(nation, [unit.Id], order, destination, formation, objective: objective);
            else
            {
                if (!State.Nations[nation].Computer)
                {
                    EndRetreat(unit);
                    unit.AwaitingDeployment = false;
                    unit.ManualMilitaryOrder = true;
                    unit.JoiningCompany = 0;
                    unit.DeploymentRally = null;
                    unit.RallySource = 0;
                }
                unit.Orders.Add(new PlannedOrder(order, destination, formation) { Objective = objective });
                if (order != Order.Move) unit.LoopRoute = false;
                queued++;
            }
        }
        return queued;
    }

    private void AdvanceMilitaryQueue(Citizen unit)
    {
        if (unit.PauseOrders || unit.Moving || unit.Activity == Activity.Fighting || unit.Orders.Count == 0 || unit.Order is Order.Escort or Order.Focus ||
            unit.Order != Order.Hold && unit.Position.DistanceTo(unit.OrderPoint) > .9f)
            return;
        var next = unit.Orders[0];
        unit.Orders.RemoveAt(0);
        bool accepted = next.Intent is { } intent
            ? StartQueuedMarch(unit, next.Destination, intent)
            : Command(unit.Nation, [unit.Id], next.Order, next.Destination, next.Formation,
                preserveQueue:true, objective:next.Objective) != 0;
        if (!accepted) Tell(unit.Nation, $"{unit.PersonalName} could not reach a queued destination.");
        else if (unit.LoopRoute && Reusable(next)) unit.Orders.Add(next);
        if (unit.Orders.Count < 2) unit.LoopRoute = false;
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

    public int AlternateOfficer(int owner,Company force)
    {
        if(!HasAges||force.Nation!=owner||force.Archived||!HasService(State.Nations[owner],"rotating-command"))return 0;
        return force.Members.Where(id=>id!=force.Commander).Select(id=>State.Citizens.GetValueOrDefault(id))
            .Where(p=>p!=null&&p.Health>0&&p.Field is not {Captor:>=0}&&p.Embarked==0&&p.Company==force.Id&&p.Nation==owner&&p.Unit!=null)
            .OrderByDescending(p=>p!.Experience).ThenByDescending(p=>p!.ServiceDays).ThenBy(p=>p!.Id).FirstOrDefault()?.Id??0;
    }
    public bool RotateOfficer(int owner,int company)
    {
        if(!State.Companies.TryGetValue(company,out var force))return false;
        int id=AlternateOfficer(owner,force);
        if(id==0)return false;
        var officer=State.Citizens[id];
        force.Commander=id;
        Record(HistoricalEventKind.Command,owner,id,officer.PersonalName,officer.Position,$"Took command of {force.Name} at the existing rally point",force.Id);
        return true;
    }
    private void ReviewCompanies()
    {
        foreach (var force in State.Companies.Values)
        {
            // Keep the published array when the roster is unchanged. Never
            // compact in place as orders may still refer to the old roster.
            var members=force.Members;
            List<int>? survivors=null;
            bool serving=false;
            for(int i=0;i<members.Length;i++)
            {
                int id=members[i];
                if(State.Citizens.TryGetValue(id,out var soldier) && soldier.Nation==force.Nation &&
                    soldier.Health>0 && soldier.Unit!=null && soldier.Company==force.Id)
                {
                    if(id==force.Commander && soldier.Field is not {Captor:>=0})serving=true;
                    survivors?.Add(id);
                }
                else if(survivors==null)
                {
                    survivors=new(members.Length);
                    for(int j=0;j<i;j++)survivors.Add(members[j]);
                }
            }
            if(survivors!=null)force.Members=survivors.ToArray();
            if(serving)continue;
            Citizen? best=null;
            foreach(int id in force.Members)
            {
                var applicant=State.Citizens[id];
                if(applicant.Field is {Captor:>=0})continue;
                if(best!=null)
                {
                    int rank=(best.Embarked!=0).CompareTo(applicant.Embarked!=0);
                    if(rank==0)rank=applicant.Experience.CompareTo(best.Experience);
                    if(rank==0)rank=applicant.ServiceDays.CompareTo(best.ServiceDays);
                    if(rank==0)rank=best.Id.CompareTo(id);
                    if(rank<=0)continue;
                }
                best=applicant;
            }
            int commander=best?.Id??0;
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
        if (State.Citizens.TryGetValue(company.Commander, out var leader) && leader.Health > 0 && leader.Field is not {Captor:>=0} &&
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
