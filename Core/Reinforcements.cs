namespace Sovereign.Core;

public readonly record struct CompanyStrength(int Active, int Training, int Travelling, int Target)
{
    public int Missing => Math.Max(0, Target - Active - Training - Travelling);
}

public sealed partial class Simulation
{
    public CompanyStrength StrengthOf(Company company, UnitKind kind) => new(
        company.Members.Count(id => State.Citizens.GetValueOrDefault(id)?.Unit == kind),
        State.Buildings.Values.Where(site => site.Kind == BuildingKind.Barracks && site.Nation == company.Nation &&
            site.Complete && site.Health > 0).Sum(site => site.Queue.Count(entry => entry.Company == company.Id && entry.Kind == kind &&
            State.Citizens.TryGetValue(entry.Citizen, out var person) && person.Health > 0 && person.Reserved)),
        State.Citizens.Values.Count(person => person.Nation == company.Nation && person.JoiningCompany == company.Id &&
            person.Health > 0 && person.Unit == kind),
        company.Targets.GetValueOrDefault(kind));

    private void ReviewReinforcements()
    {
        foreach (var soldier in State.Citizens.Values.Where(person => person.JoiningCompany != 0))
        {
            if (soldier.Health <= 0 || soldier.Embarked != 0) continue;
            if (State.Nations[soldier.Nation].Administration is { Paused: true } or { Reinforce: false }) continue;
            var company = ActiveCompany(soldier.Nation, soldier.JoiningCompany);
            if (company is null || soldier.Unit is null)
            {
                soldier.JoiningCompany = 0;
                continue;
            }
            if (soldier.Moving || soldier.Activity == Activity.Fighting) continue;
            if (UsesFieldRations(soldier) && soldier.Rations < Rules.Meal)
            {
                company.ReplacementBlocker = $"{soldier.PersonalName} is awaiting rations.";
                SendRecruitToFood(soldier);
                continue;
            }
            Point assembly = State.Citizens.TryGetValue(company.Commander, out var leader) && leader.Embarked == 0
                ? leader.Position : company.Rally;
            if (BlocksMovement(soldier.Nation, assembly))
                assembly = AccessiblePoint(soldier.Nation, assembly, 10, soldier.Position);
            if (soldier.Position.DistanceTo(assembly) <= 3 &&
                Navigation.Clear(soldier.Position, assembly, TravelBarrier(soldier.Nation)))
            {
                AddCompanyMembers(soldier.Nation, company.Id, [soldier.Id]);
                company.ReplacementBlocker = null;
            }
            else if (Time >= soldier.NextAction)
            {
                soldier.NextAction = Time + 4;
                if (Command(soldier.Nation, [soldier.Id], Order.Move, assembly, Formation.Column, preserveQueue: true) == 0)
                    company.ReplacementBlocker = $"{soldier.PersonalName} cannot reach the company.";
            }
        }

        long second = Tick / Rules.TickRate;
        foreach (var company in State.Companies.Values.Where(c => !c.Archived && c.Nation % 8 == second % 8)
                     .OrderByDescending(c => c.RecruitmentPriority).ThenBy(c => c.Id))
        {
            var faction = State.Nations[company.Nation];
            if (faction.Administration.Paused || !faction.Administration.AllowDefensiveOrders || !company.ReturnWhenCritical)
                foreach (int id in company.Members)
                    if (State.Citizens.TryGetValue(id, out var soldier)) EndRetreat(soldier);
            if (faction.Administration.Paused) continue;
            if (faction.Administration.AllowDefensiveOrders && (company.DefendRally || company.ReturnWhenCritical))
                ReviewDefence(company);
            if (!company.MaintainStrength || !faction.Administration.Reinforce) continue;
            var kind = company.Targets.Keys.Where(unit => StrengthOf(company, unit).Missing > 0).Select(unit => (UnitKind?)unit).FirstOrDefault();
            if (kind is not UnitKind needed)
            {
                if (!State.Citizens.Values.Any(p => p.JoiningCompany == company.Id)) company.ReplacementBlocker = null;
                continue;
            }
            if (company.RecruitmentDay != Day)
            {
                company.RecruitmentDay = Day;
                company.RecruitmentSpent = 0;
            }
            float price = Rules.Units[needed].Cost.GetValueOrDefault(Resource.Gold);
            company.ReplacementBlocker = company.ReinforcementBarracks == 0 ? "Assign a barracks." :
                faction.Amount(Resource.Gold) - price < company.ReserveTreasury ? "Treasury reserve protects this gold." :
                company.RecruitmentSpent + price > company.DailyRecruitmentBudget ? "Today's recruitment budget has been reached." :
                faction.MealCoverage < company.MinimumMealCoverage ? "Food coverage is below the recruitment threshold." :
                IdleWorkers(company.Nation).Count(person => person.WorkOrder == WorkerOrder.Automatic) <= company.ReserveWorkers
                    ? "Too few free workers above the labour reserve."
                    : RequestReplacement(company, needed);
            if (company.ReplacementBlocker is null) company.RecruitmentSpent += price;
        }
    }

    private string? RequestReplacement(Company company, UnitKind kind)
    {
        var reason = Recruit(company.Nation, company.ReinforcementBarracks, kind, company.Id);
        if (reason is null || company.AlternateBarracks == 0 || company.ReinforcementBarracks == company.AlternateBarracks)
            return reason;
        return Recruit(company.Nation, company.AlternateBarracks, kind, company.Id);
    }

    private static void EndRetreat(Citizen soldier)
    {
        if (!soldier.ReturningToSafety) return;
        soldier.Stance = soldier.PreRetreatStance;
        soldier.PreRetreatStance = default;
        soldier.ReturningToSafety = false;
    }

    private void ReviewDefence(Company company)
    {
        int budget = 6;
        foreach (int id in company.Members)
        {
            var soldier = State.Citizens[id];
            if (soldier.Embarked != 0 || soldier.ManualMilitaryOrder || soldier.Orders.Count > 0 ||
                soldier.Unit is not UnitKind type || soldier.Health <= 0) continue;
            float health = soldier.Health * 100 / Rules.Units[type].Health;
            float morale = Morale(soldier);
            float meals = UsesFieldRations(soldier) ? soldier.Rations / Rules.Meal : float.PositiveInfinity;
            bool critical = health < company.MinimumHealth || morale < company.MinimumMorale || meals < company.MinimumMeals;
            if (soldier.ReturningToSafety && (!company.ReturnWhenCritical ||
                health >= Math.Min(100, company.MinimumHealth + 10) && morale >= Math.Min(100, company.MinimumMorale + 5) &&
                meals >= Math.Min(4, company.MinimumMeals + 1))) EndRetreat(soldier);
            if (company.ReturnWhenCritical && critical && !soldier.ReturningToSafety)
            {
                soldier.PreRetreatStance = soldier.Stance;
                soldier.ReturningToSafety = true;
            }
            if (!soldier.ReturningToSafety && (!company.DefendRally || soldier.Moving ||
                soldier.Position.DistanceTo(company.Rally) <= company.DefenceRadius)) continue;
            if (soldier.ReturningToSafety && soldier.Moving && soldier.Stance == SoldierStance.Passive) continue;
            if (budget-- <= 0) break;
            if (soldier.ReturningToSafety && UsesFieldRations(soldier))
            {
                var stores = State.Buildings.Values.Where(site => site.Nation == company.Nation &&
                        DepotCapacity(site, Resource.Food) > 0 && RationStock(site, company.AutoResupply ? company.CivilianFoodReserve : 0) >= Rules.Meal &&
                        FindEnemy(company.Nation, site.Position, 12, true) is null)
                    .OrderBy(site => site.Position.DistanceTo(soldier.Position)).Take(4);
                bool routed = false;
                foreach (var depot in stores)
                {
                    var target = BuildingEntrance(depot);
                    if (soldier.Position.DistanceTo(target) > 3 &&
                        Command(company.Nation, [id], Order.Move, target, Formation.Column, preserveQueue: true) == 0) continue;
                    soldier.Stance = SoldierStance.Passive;
                    routed = true;
                    break;
                }
                if (routed) continue;
            }
            if (FindEnemy(company.Nation, company.Rally, 10, true) is null &&
                Command(company.Nation, [id], Order.Move, company.Rally, Formation.Column, preserveQueue: true) > 0)
                soldier.Stance = SoldierStance.Defend;
        }
    }
}
