namespace Sovereign.Core;

public enum StrategicGoal
{
    Survival, FoodSecurity, Rebuilding, FrontierSettlement, Trade, Industrialisation, Research, MaritimeExpansion,
    Deterrence, AllianceBuilding, TerritorialRecovery, RegionalDominance, VictoryPursuit, CivicDevelopment
}

public sealed record StrategicPlan(StrategicGoal Goal, int StartedDay, int ReviewDay, float Confidence, int? Partner,
    string Evidence, string ExitCondition, float FoodReserveDays, float GoldReserve);

public sealed partial class Simulation
{
    public static string StrategicGoalName(StrategicGoal goal) => goal switch
    {
        StrategicGoal.FoodSecurity => "Food security", StrategicGoal.FrontierSettlement => "Frontier settlement",
        StrategicGoal.MaritimeExpansion => "Maritime expansion", StrategicGoal.AllianceBuilding => "Alliance building",
        StrategicGoal.TerritorialRecovery => "Territorial recovery", StrategicGoal.RegionalDominance => "Regional dominance",
        StrategicGoal.VictoryPursuit => "Victory pursuit", StrategicGoal.CivicDevelopment => "Civic development",
        _ => goal.ToString()
    };

    private StrategicPlan ReviewStrategicPlan(Nation nation, Building[] sites, int population)
    {
        float food = FoodDays(nation.Id, population);
        float gold = nation.Amount(Resource.Gold);
        var government = Policy(nation.Id).Government.Focus;
        var previous = nation.Strategy;
        var capital = sites.FirstOrDefault(site => (site.Kind == BuildingKind.TownHall || site.Id == nation.SeatBuilding) && site.Complete);
        var enemy = FindEnemy(nation.Id, capital?.Position ?? nation.Capital, 42, true);
        bool emergency = food < 2 || nation.MealCoverage < .85f || gold < 4 || capital is null || enemy is not null;
        if (previous is not null && Day < previous.ReviewDay && (!emergency || previous.Goal is
            StrategicGoal.Survival or StrategicGoal.Rebuilding or StrategicGoal.Deterrence))
            return previous;

        var partner = State.Nations.Where(other => other.Id != nation.Id && KnowsNation(nation.Id, other.Id) &&
                !MayFight(nation.Id, other.Id) && WillApproach(nation.Id, other.Id))
            .OrderByDescending(other => Attitude(nation.Id, other.Id).Trust)
            .ThenBy(other => other.Id).FirstOrDefault();
        var occupied = State.Settlements.Values.FirstOrDefault(town => town.Nation == nation.Id && Occupant(town) is not null);
        bool foodWarning = State.Weather.Values.Any(hazard => hazard.Nation == nation.Id &&
            hazard.Kind is WeatherHazard.Drought or WeatherHazard.Flood);
        bool wellSupplied = food >= 7 && nation.MealCoverage >= .99f && (!foodWarning || food >= 10);
        // A full output store can stop a successful mill for years. Require
        // actual production at a surviving site, not work on this exact day.
        bool Produced(BuildingKind kind) => sites.Any(b => b.Kind == kind && b.Complete &&
            b.Health > 0 && b.Factory is { Batches: > 0 });
        bool industrial = Produced(BuildingKind.CharcoalKiln) && Produced(BuildingKind.Foundry) &&
            Produced(BuildingKind.Toolworks) && Produced(BuildingKind.TextileMill);
        bool study = Rules.Technologies.Keys.Any(key => !nation.Research.Completed.Contains(key));
        bool civic = industrial && wellSupplied && capital is { Kind: BuildingKind.TownHall } &&
            (capital.Improvement is { Kind: ImprovementKind.Upgrade } ||
                CivicInvestment(nation, capital, population));
        bool needsAlly = partner is not null && wellSupplied && Attitude(nation.Id, partner.Id).Trust > 24 &&
            !TreatyCandidates.Any(t => t.Kind == TreatyKind.DefensiveAlliance && t.Ended is null &&
                Day < t.Expires && (t.Proposer == nation.Id || t.Receiver == nation.Id));
        var choices = new (StrategicGoal Goal, float Score, int? Partner, string Evidence, string End, float Food, float Gold)[]
        {
            (StrategicGoal.Survival, food < 2 || nation.MealCoverage < .85f || gold < 4 ? 100 : 0, null,
                $"Reserves cover {food:0.#} days. Treasury {gold:0.#}.", "Recover five days of staple food and a viable treasury.", 5, 12),
            (StrategicGoal.FoodSecurity, !wellSupplied ? 75 : 28, null,
                $"Daily meals covered {nation.MealCoverage:P0}.", "Build seven days of food reserves.", 7, 12),
            (StrategicGoal.Rebuilding, capital is null ? 105 : sites.Any(site => site.Health < MaxStructureHealth(site) * .5f) ? 65 : 0,
                null, "Civic buildings are missing or damaged.", "Open a working civic seat and repair damaged sites.", 4, 15),
            (StrategicGoal.Deterrence, enemy is not null ? 110 : government == AiFocus.Military && wellSupplied ? 56 : 22, enemy?.Nation,
                enemy is null ? "Maintaining a local reserve." : "Military movement observed near the seat.", "Secure the approaches.", 5, 22),
            (StrategicGoal.TerritorialRecovery, occupied is not null ? 82 : 0, occupied is null ? null : Occupant(occupied),
                "A home settlement is under occupation.", "Lift the occupation by relief or peace.", 6, 30),
            (StrategicGoal.MaritimeExpansion, wellSupplied && State.World.SeparateShores && population >= 12 ? 64 : 0,
                null, "Coastal access can open another island.", "Sustain food reserves while surveying and crewing vessels.", 5, 24),
            (StrategicGoal.Industrialisation, !industrial && wellSupplied && population >= 24 && nation.Amount(Resource.Iron) >= 12 ? 62 : 0,
                null, "Food and iron reserves support workshop investment.", "Establish staffed production with an input route.", 5, 28),
            (StrategicGoal.CivicDevelopment, civic ? 64 : 0, null,
                $"The capital serves {population} people with {Beds(nation.Id)} beds nationwide.",
                "Expand the town hall while protecting food and payroll reserves.", 8, 35),
            (StrategicGoal.FrontierSettlement, wellSupplied && (government == AiFocus.Frontier || Beds(nation.Id) <= population + 2) ? 54 : 30,
                null, "Homes and outlying jobs need accessible services.", "Add housing and local food storage.", 5, 15),
            (StrategicGoal.AllianceBuilding, needsAlly ? industrial ? 61 : 52 : 0,
                partner?.Id, "An established partner can share defensive commitments.", "Conclude a viable agreement.", 5, 24),
            (StrategicGoal.Trade, wellSupplied && government == AiFocus.Commerce ? 57 : wellSupplied && gold < 32 ? 53 : 28,
                partner?.Id, "Markets can replenish wage and purchase reserves.", "Build enough income to support civilian wages.", 5, 20),
            (StrategicGoal.Research, study && wellSupplied && population >= 18 && gold >= 50 ? 50 : 0,
                null, "Workforce and income can support staffed study.", "Fund and staff the next available technology.", 5, 24),
            (StrategicGoal.RegionalDominance, wellSupplied && nation.Operation is not null && government == AiFocus.Military ? 66 : 0,
                null, "An active operation has sustainable reserves.", "Review territorial gains and return an unaffordable force.", 5, 30),
            (StrategicGoal.VictoryPursuit, wellSupplied && State.World.Victory != VictoryMode.Sandbox && Day >= 24 ? 68 : 0,
                null, $"Pursuing {State.World.Victory} campaign objectives.", "Meet and sustain the campaign thresholds.", 5, 24)
        };

        if (!emergency && occupied is null && wellSupplied && CivicSurplus(nation) &&
            SeatFacilities.All.TryGetValue(nation.Seat.Number, out var hall) && HostGoal(hall.Host) is {} focus &&
            !choices.Any(c => c.Score >= 65) && CanDevelopHost(nation, hall.Host) &&
            !sites.Any(b => b.Kind == hall.Host))
        {
            for (int i=0; i<choices.Length; i++)
            {
                ref var option=ref choices[i];
                if (option.Goal != focus || option.Score < 50) continue;
                option.Score = Math.Min(64, option.Score + 9);
                option.Evidence += $" A {Rules.Buildings[hall.Host].Name} can house the {hall.Name}.";
                break;
            }
        }
        var selected = choices.OrderByDescending(choice => choice.Score).ThenBy(choice => choice.Goal).First();
        if (previous is not null && !emergency)
        {
            var incumbent = choices.First(choice => choice.Goal == previous.Goal);
            if (incumbent.Score > 0 && selected.Score - incumbent.Score < 10)
                selected = incumbent;
        }
        bool unchanged = previous?.Goal == selected.Goal && previous.Partner == selected.Partner;
        var plan = new StrategicPlan(selected.Goal, unchanged ? previous!.StartedDay : Day,
            Day + 2 + nation.Id % 3, Math.Clamp(selected.Score / 100, 0, 1), selected.Partner,
            selected.Evidence, selected.End, selected.Food, selected.Gold);
        nation.Strategy = plan;
        if (!unchanged)
            Record(HistoricalEventKind.Strategy, nation.Id, nation.Id, nation.Name, nation.Capital,
                $"{StrategicGoalName(plan.Goal)}. {selected.Evidence}", selected.Partner ?? -1, plan.Confidence);
        return plan;
    }
}
