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

    // The report and dispatch share all checks. Preview must not reserve a
    // civilian, alter orders, reset a budget or charge a second time on reload.
    public string? ReplacementProblem(int nation, int company, UnitKind kind) =>
        TryReplacement(nation, company, kind, preview: true);

    public string? TrainReplacement(int nation, int company, UnitKind kind) =>
        TryReplacement(nation, company, kind, preview: false);

    private string? TryReplacement(int nation, int id, UnitKind kind, bool preview)
    {
        if (ActiveCompany(nation, id) is not Company company || !Rules.Units.TryGetValue(kind, out var unit))
            return "Company or role unavailable.";
        if (StrengthOf(company, kind).Missing <= 0) return "Target covered.";
        var faction = State.Nations[nation];
        if (company.ReinforcementBarracks == 0 && company.AlternateBarracks == 0) return "Assign a barracks.";
        float price = unit.Cost.GetValueOrDefault(Resource.Gold);
        float spent = company.RecruitmentDay == Day ? company.RecruitmentSpent : 0;
        if (price > 0 && faction.Amount(Resource.Gold) - price < company.ReserveTreasury) return "Treasury reserve protects this gold.";
        if (price > 0 && spent + price > company.DailyRecruitmentBudget) return "Today's recruitment budget has been reached.";
        if (faction.MealCoverage < company.MinimumMealCoverage) return "Food coverage is below the recruitment threshold.";
        int reserve = Math.Max(company.ReserveWorkers, faction.Administration.FreeWorkers + faction.Administration.DedicatedBuilders);
        if (AvailableHousingBuilders(nation, 0).Take(reserve + 1).Count() <= reserve)
            return "Too few free workers above the labour reserve.";
        string? first = null;
        foreach (int site in new[] { company.ReinforcementBarracks, company.AlternateBarracks }.Where(x => x != 0).Distinct())
        {
            var reason = QueueRecruit(nation, site, kind, id, false, 0, preview);
            if (reason != null)
            {
                first = first == null ? reason : first == reason ? first : $"{first} · alternate: {reason}";
                continue;
            }
            if (!preview)
            {
                company.RecruitmentDay = Day;
                company.RecruitmentSpent = spent + price;
                company.ReplacementBlocker = null;
            }
            return null;
        }
        return first;
    }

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
            if (soldier.Activity == Activity.Fighting || soldier.ManualMilitaryOrder || soldier.Orders.Count != 0) continue;
            if (soldier.Moving)
            {
                // Keep provisioning walks and explicit orders intact. Refresh a
                // join march when the commander leaves the rendezvous behind.
                if (soldier.Order != Order.Move || soldier.Objective != null || soldier.ReturningToSafety ||
                    Time < soldier.NextAction || UsesFieldRations(soldier) && soldier.Rations < Rules.Meal ||
                    !State.Citizens.TryGetValue(company.Commander, out var movingLeader) || movingLeader.Embarked != 0 ||
                    movingLeader.Position.DistanceTo(soldier.Destination) < 9) continue;
            }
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
                if (soldier.Moving)
                    Command(soldier.Nation, [soldier.Id], Order.Hold, soldier.Position, Formation.Column, preserveQueue: true);
                AddCompanyMembers(soldier.Nation, company.Id, [soldier.Id]);
                if(soldier.Company==company.Id && InWing(soldier)==null)
                {
                    var wing=FieldArmy.Wings.Values.FirstOrDefault(w=>!w.Locked&&w.Nation==soldier.Nation&&w.Number==ArmGroup(soldier)&&
                        Ranks(w).Any(member=>member.Company==company.Id));
                    if(wing!=null)
                    {
                        MusterWing(wing.Nation,[soldier.Id],wing.Number,wing.Name,wing);
                        soldier.Field!.UnderOrders=wing.Action!=Manoeuvre.Await;
                        wing.Fill=true;
                    }
                }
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
            bool recall = HasFood && HasLocalInventories && company.FieldFood?.ReturnHungry==true && faction.Administration.Supply;
            if (faction.Administration.Paused || (!faction.Administration.AllowDefensiveOrders || !company.ReturnWhenCritical) && !recall)
                foreach (int id in company.Members)
                    if (State.Citizens.TryGetValue(id, out var soldier)) EndRetreat(soldier);
            if (faction.Administration.Paused) continue;
            if (recall || faction.Administration.AllowDefensiveOrders && (company.DefendRally || company.ReturnWhenCritical || company.GarrisonSite != 0))
                ReviewDefence(company,recall);
            if (!company.MaintainStrength || !faction.Administration.Reinforce) continue;
            // Keep the one-per-review admission limit, but a missing resource
            // for the first role must not prevent all later roles from training.
            string? blocked = null;
            foreach (var kind in company.Targets.Keys)
            {
                if (StrengthOf(company, kind).Missing == 0) continue;
                var reason = TrainReplacement(company.Nation, company.Id, kind);
                if (reason is null) { blocked = null; break; }
                blocked ??= $"{UnitName(kind)} · {reason}";
            }
            if (blocked != null || !State.Citizens.Values.Any(p => p.JoiningCompany == company.Id))
                company.ReplacementBlocker = blocked;
        }
    }

    private static void EndRetreat(Citizen soldier)
    {
        if (!soldier.ReturningToSafety) return;
        soldier.Stance = soldier.PreRetreatStance;
        soldier.PreRetreatStance = default;
        soldier.ReturningToSafety = false;
    }

    private void ReviewDefence(Company company,bool recall=false)
    {
        bool defence=!recall || State.Nations[company.Nation].Administration.AllowDefensiveOrders;
        bool general=defence && company.ReturnWhenCritical;
        Building? post = null;
        if (defence && company.GarrisonSite != 0 &&
            (!State.Buildings.TryGetValue(company.GarrisonSite, out post) || post.Nation != company.Nation ||
                !post.Complete || post.Health <= 0))
        {
            company.GarrisonSite = 0;
            post = null;
            Tell(company.Nation, $"{company.Name} lost its garrison post. Choose a new post in Companies.");
        }
        int budget = 6;
        // Rotate review priority without changing a soldier's physical post.
        int start = post is null ? 0 : (int)(Tick / (8 * Rules.TickRate) * 5 % Math.Max(1, company.Members.Length));
        for (int i = 0; i < company.Members.Length; i++)
        {
            int slot = (start + i) % company.Members.Length;
            int id = company.Members[slot];
            var soldier = State.Citizens[id];
            if (soldier.Embarked != 0 || soldier.ManualMilitaryOrder || soldier.Orders.Count > 0 ||
                soldier.Unit is not UnitKind type || soldier.Health <= 0) continue;
            float health = soldier.Health * 100 / Rules.Units[type].Health;
            float morale = Morale(soldier);
            float meals = UsesFieldRations(soldier) ? FieldDays(soldier) : float.PositiveInfinity;
            bool critical = health < company.MinimumHealth || morale < company.MinimumMorale || meals < company.MinimumMeals;
            if (soldier.ReturningToSafety && (general ?
                health >= Math.Min(100, company.MinimumHealth + 10) && morale >= Math.Min(100, company.MinimumMorale + 5) &&
                meals >= Math.Min(4, company.MinimumMeals + 1) : !recall || meals>=1)) EndRetreat(soldier);
            if ((general && critical || recall && meals<1 && soldier.Activity!=Activity.Fighting && !soldier.Reserved &&
                soldier.Objective==null && soldier.GuardDestination==0 && !soldier.Moving) && !soldier.ReturningToSafety)
            {
                soldier.PreRetreatStance = soldier.Stance;
                soldier.ReturningToSafety = true;
            }
            if (!soldier.ReturningToSafety && post is not null)
            {
                if (budget <= 0 || soldier.Moving || soldier.Activity == Activity.Fighting) continue;
                // Guard outside the actual footprint, leaving the entrance clear for traffic.
                float radius = Rules.Buildings[post.Kind].Radius + 1.8f + slot / 12 * 1.55f;
                var point = post.Position + Point.Polar((slot % 12 + .5f) * MathF.Tau / 12, radius);
                var goal = AccessiblePoint(company.Nation, point, 3, soldier.Position);
                bool close = soldier.Position.DistanceTo(goal) < 1.5f;
                if (close && soldier.Order == Order.Hold && soldier.Stance == SoldierStance.Defend) continue;
                if (Command(company.Nation, [id], close ? Order.Hold : Order.Move, goal, Formation.Column, preserveQueue: true) > 0)
                {
                    soldier.Stance = SoldierStance.Defend;
                    soldier.GuardDestination = close ? 0 : post.Id;
                }
                budget--;
                continue;
            }
            if (!soldier.ReturningToSafety && (!defence || !company.DefendRally || soldier.Moving ||
                soldier.Position.DistanceTo(company.Rally) <= company.DefenceRadius)) continue;
            if (soldier.ReturningToSafety && soldier.Moving && soldier.Stance == SoldierStance.Passive) continue;
            if (budget-- <= 0) break;
            if (soldier.ReturningToSafety && UsesFieldRations(soldier))
            {
                var stores = State.Buildings.Values.Where(site => AvailableRations(company, site) >= Rules.Meal &&
                        FindEnemy(company.Nation, site.Position, 12, true) is null)
                    .OrderBy(site => site.Position.DistanceTo(soldier.Position)).ThenBy(site => site.Id);
                bool routed = false;
                foreach (var depot in stores)
                {
                    var target = BuildingEntrance(depot);
                    if ((soldier.Position.DistanceTo(target) > 3 ||
                        !Navigation.Clear(soldier.Position, target, TravelBarrier(company.Nation))) &&
                        Command(company.Nation, [id], Order.Move, target, Formation.Column, preserveQueue: true) == 0) continue;
                    soldier.Stance = SoldierStance.Passive;
                    routed = true;
                    break;
                }
                if (routed) continue;
                if (recall && !general)
                {
                    EndRetreat(soldier);
                    company.FieldFood!.Status="No safe stocked depot reachable";
                    continue;
                }
            }
            if (FindEnemy(company.Nation, company.Rally, 10, true) is null &&
                Command(company.Nation, [id], Order.Move, company.Rally, Formation.Column, preserveQueue: true) > 0)
                soldier.Stance = SoldierStance.Defend;
        }
    }
}
