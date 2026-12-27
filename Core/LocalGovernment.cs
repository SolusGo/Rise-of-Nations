namespace Sovereign.Core;

public enum SettlementSpeciality { Mixed, Agriculture, Mining, Trade, Military, Religious, Administration, Industry }
public enum LocalPriority { Balanced, Food, Trade, PublicWorks, Defence }

public sealed partial class Simulation
{
    public bool SetLocalPriority(int nation, int id, LocalPriority priority)
    {
        if (!Enum.IsDefined(priority) || !State.Settlements.TryGetValue(id, out var town) || town.Nation != nation ||
            town.Governor is null || town.AbandonedDay is not null)
            return false;
        if (town.FoodCharterDay > 0 && priority != LocalPriority.Food) return false;
        if (town.Priority == priority) return true;
        town.Priority = priority;
        Record(HistoricalEventKind.LocalPriority, nation, id, town.Name, town.Center, priority.ToString(), town.Governor.Citizen);
        return true;
    }

    private float LocalFactor(Building site, NationEffect effect) => LocalFactor(site.Settlement, effect);

    private float LocalFactor(int settlement, NationEffect effect)
    {
        if (!State.Settlements.TryGetValue(settlement, out var town)) return 1;
        float local = (town.Governor is not null || town.FoodCharterDay > 0) && Rules.Settlements.Priorities.TryGetValue(town.Priority, out var effects)
            ? 1 + effects.GetValueOrDefault(effect) : 1;
        return Occupant(town) is not null && effect is NationEffect.Food or NationEffect.Materials or NationEffect.Trade or NationEffect.Construction
            ? local * .72f : local;
    }

    public static string SpecialityName(SettlementSpeciality type) => type switch
    {
        SettlementSpeciality.Agriculture => "Agricultural community",
        SettlementSpeciality.Mining => "Mining town",
        SettlementSpeciality.Trade => "Trading centre",
        SettlementSpeciality.Military => "Military fortress",
        SettlementSpeciality.Religious => "Religious centre",
        SettlementSpeciality.Administration => "Administrative centre",
        SettlementSpeciality.Industry => "Industrial city", _ => "Mixed economy"
    };

    internal void ReviewLocalGovernments()
    {
        var occupants = State.Citizens.Values.Where(p => p.Health > 0 && State.Buildings.ContainsKey(p.Home))
            .ToLookup(p => State.Buildings[p.Home].Settlement);
        var sites = State.Buildings.Values.Where(b => b.Complete && b.Health > 0).ToLookup(b => b.Settlement);
        var hired = State.Citizens.Values.Where(p => p.Health > 0 && p.Workplace != 0).ToLookup(p => p.Workplace);
        foreach (var town in State.Settlements.Values.Where(s => s.AbandonedDay is null))
        {
            var residents = occupants[town.Id].ToArray();
            var localSites = sites[town.Id].ToArray();
            town.Wealth = residents.Sum(p => p.Wealth);
            ReviewGovernor(town, residents);
            UpdateSpeciality(town, localSites, hired, residents);
            UpdateLoyalty(town, localSites, residents);
            if (State.Nations[town.Nation].Computer && town.Governor is not null)
            {
                var priority = town.LoyaltyFactors["Meal shortages"] < 0 ? LocalPriority.Food : town.Speciality switch
                {
                    SettlementSpeciality.Trade => LocalPriority.Trade,
                    SettlementSpeciality.Military => LocalPriority.Defence,
                    _ => LocalPriority.PublicWorks
                };
                SetLocalPriority(town.Nation, town.Id, priority);
            }
        }
    }

    private void RenewLocalMandates(int nation)
    {
        var residents = State.Citizens.Values.Where(p => p.Health > 0 && p.Nation == nation && State.Buildings.ContainsKey(p.Home))
            .ToLookup(p => State.Buildings[p.Home].Settlement);
        foreach (var town in State.Settlements.Values.Where(s => s.Nation == nation && s.AbandonedDay is null &&
                     s.Tier >= SettlementTier.Town))
            ReviewGovernor(town, residents[town.Id].ToArray(), true);
    }

    private void ReviewGovernor(Settlement town, Citizen[] residents, bool newMandate = false)
    {
        var office = town.Governor;
        if (town.Tier < SettlementTier.Town)
        {
            LeaveOffice(State.Nations[town.Nation], office, "Town reclassified", town);
            town.Governor = null;
            return;
        }
        int leader = State.Nations[town.Nation].Leader?.Citizen ?? 0;
        bool Eligible(Citizen person) => person.Nation == town.Nation && person.Adult && !person.Reserved &&
            person.Unit is null && person.Embarked == 0 && person.Id != leader;
        bool incumbent = office is not null && residents.Any(p => p.Id == office.Citizen && Eligible(p));
        var government = Policy(town.Nation).Government;
        // Also reconcile older campaigns which retained a lifetime office
        // under a government with finite terms, or the reverse.
        if (incumbent && (office!.NextDay == 0) != (government.TermDays == 0)) newMandate = true;
        if (incumbent && !newMandate && (office!.NextDay == 0 || Day < office.NextDay)) return;
        var eligible = residents.Where(Eligible).ToArray();
        if (eligible.Length > 1 && incumbent) eligible = eligible.Where(p => p.Id != office!.Citizen).ToArray();
        if (eligible.Length == 0)
        {
            LeaveOffice(State.Nations[town.Nation], office, "Office vacant", town);
            town.Governor = null;
            return;
        }
        bool vote = UsesLocalBallots(government.Succession);
        Citizen governor = vote
            ? Ballot(eligible.OrderByDescending(p => p.Happiness + p.Wealth *.12f).Take(5), residents.Where(p => p.Adult))
            : eligible.OrderByDescending(p => p.Wealth * .5f + p.Age * .4f + p.Happiness * .3f).ThenBy(p => p.Id).First();
        int next = government.TermDays > 0 ? Day + government.TermDays : 0;
        string reason = vote ? "Elected by local residents" : "Appointed by the government from established residents";
        if (governor.Id != office?.Citizen)
            LeaveOffice(State.Nations[town.Nation], office, newMandate ? "Local selection rules changed" : incumbent ? "Term ended" : "Succession", town);
        if (newMandate) reason += " after a change of government";
        town.Governor = new Office(governor.Id, governor.PersonalName, Day, next, (office?.Sequence ?? 0) + 1, reason);
        Record(HistoricalEventKind.Governor, town.Nation, governor.Id, governor.PersonalName, town.Center, reason, town.Id);
        Tell(town.Nation, $"{governor.PersonalName} is governor of {town.Name}.");
    }

    private void UpdateSpeciality(Settlement town, Building[] sites, ILookup<int, Citizen> hired, Citizen[] residents)
    {
        var current = new Dictionary<SettlementSpeciality, float>();
        foreach (var site in sites)
        {
            var type = site.Kind switch
            {
                BuildingKind.Farm or BuildingKind.Farmhouse or BuildingKind.Pasture or BuildingKind.Windmill => SettlementSpeciality.Agriculture,
                BuildingKind.Quarry or BuildingKind.IronMine => SettlementSpeciality.Mining,
                BuildingKind.Marketplace or BuildingKind.Warehouse or BuildingKind.Dock or BuildingKind.FreightStation => SettlementSpeciality.Trade,
                BuildingKind.Barracks or BuildingKind.Watchtower => SettlementSpeciality.Military,
                BuildingKind.MeetingHouse => SettlementSpeciality.Religious,
                BuildingKind.TownHall or BuildingKind.CivicOffice or BuildingKind.School or BuildingKind.University or BuildingKind.ResearchInstitute
                    => SettlementSpeciality.Administration,
                BuildingKind.CharcoalKiln or BuildingKind.Foundry or BuildingKind.Toolworks or BuildingKind.TextileMill or
                    BuildingKind.PowerStation => SettlementSpeciality.Industry,
                _ => SettlementSpeciality.Mixed
            };
            if (type == SettlementSpeciality.Mixed) continue;
            int employed = hired[site.Id].Count();
            current[type] = current.GetValueOrDefault(type) + employed * 1.5f +
                (site.Kind == BuildingKind.TownHall ? 1.5f : employed > 0 ? 2 : .40f);
        }
        foreach (var person in residents)
        {
            if (person is { WorkOrder: WorkerOrder.Gather, GatherTarget: GatherSource source })
            {
                var type = source.Resource switch
                {
                    Resource.Food => SettlementSpeciality.Agriculture,
                    Resource.Stone or Resource.Iron => SettlementSpeciality.Mining, _ => SettlementSpeciality.Mixed
                };
                current[type] = current.GetValueOrDefault(type) + 1;
            }
        }
        if (town.Accounts is { } ledger)
        {
            float trade = (ledger.LastImports?.Values.Sum() ?? 0) + (ledger.LastExports?.Values.Sum() ?? 0);
            if (trade > 0) current[SettlementSpeciality.Trade] = current.GetValueOrDefault(SettlementSpeciality.Trade) +
                Math.Min(6, trade * .25f);
        }
        foreach (var type in Enum.GetValues<SettlementSpeciality>().Where(type => type != SettlementSpeciality.Mixed))
            town.Evidence[type] = town.Evidence.GetValueOrDefault(type) * .75f + current.GetValueOrDefault(type) * .25f;

        if (Day - town.LastSpecialityDay < Rules.Settlements.SpecialityCooldown) return;
        var leaders = town.Evidence.OrderByDescending(s => s.Value).ThenBy(s => s.Key).Take(2).ToArray();
        var best = leaders[0].Value >= Rules.Settlements.SpecialityMinimum && leaders[0].Value - leaders[1].Value >= .85f
            ? leaders[0].Key : SettlementSpeciality.Mixed;
        if (best == town.Speciality) return;
        string previous = SpecialityName(town.Speciality);
        town.Speciality = best;
        town.LastSpecialityDay = Day;
        Record(HistoricalEventKind.Speciality, town.Nation, town.Id, town.Name, town.Center, $"{previous} to {SpecialityName(best)}");
    }

    // Loyalty samples the connection every three days. A diplomatic
    // deadline needs a live check before it can turn into a war.
    private bool HasCapitalRoute(Settlement town)
    {
        var nation = State.Nations[town.Nation];
        Point capital = AccessiblePoint(town.Nation, nation.Capital, 6.2f, town.Center);
        Point centre = AccessiblePoint(town.Nation, town.Center, 6.2f, nation.Capital);
        return TravelRoute(centre, capital, town.Nation).Count > 0;
    }

    private float LocalMealCoverage(Settlement town, Nation nation)
    {
        var meals = _townMeals.GetValueOrDefault(town.Id);
        return State.World.LivingPopulation && HasLocalInventories && meals.Meals > 0
            ? (float)(meals.Served / meals.Meals) : nation.MealCoverage;
    }

    private void UpdateLoyalty(Settlement town, Building[] sites, Citizen[] residents)
    {
        var nation = State.Nations[town.Nation];
        if (!town.Capital && (Day % 3 == town.Id % 3 || town.FoundedDay == Day))
            town.CapitalAccess = HasCapitalRoute(town);
        int combatDeaths = 0;
        for (int i = State.History.Count - 1; i >= 0 && State.History[i].Day >= Day - 4; i--)
        {
            var occurrence = State.History[i];
            if (occurrence.Kind == HistoricalEventKind.Death && occurrence.Nation == town.Nation &&
                occurrence.Cause is "Combat" or "Watchtower fire" && occurrence.Position.DistanceTo(town.Center) <= 35)
                combatDeaths++;
        }
        town.LoyaltyFactors["Happiness"] = (town.Happiness - 60) * .38f;
        town.LoyaltyFactors["Meal shortages"] = (LocalMealCoverage(town, nation) - 1) * 24;
        town.LoyaltyFactors["Wage tax"] = -EffectiveWageTax(nation.Id) * 23;
        if (town.Accounts is { WagesDue: > 0 } wages && wages.WagesDue - wages.WagesPaid > .001f)
            town.LoyaltyFactors["Unpaid wages"] = -10 * (1 - wages.WagesPaid / wages.WagesDue);
        else town.LoyaltyFactors.Remove("Unpaid wages");
        town.LoyaltyFactors["Employment"] = 10 * town.ResidentsEmployed / Math.Max(1, town.Residents) - 3;
        town.LoyaltyFactors["Representation"] = town.Governor is not null ? 7 : town.Tier >= SettlementTier.Town ? -8 : 0;
        if (PolicyActive(town.Nation, CivicPolicy.LocalRepresentation)) town.LoyaltyFactors["Representation"] += 7;
        town.LoyaltyFactors["Defences"] = Math.Min(6, sites.Count(b => b.Kind == BuildingKind.Watchtower && Workers(b.Id) > 0) * 2);
        town.LoyaltyFactors["Access to capital"] = town.CapitalAccess ? 4 : -14;
        town.LoyaltyFactors["Recent casualties"] = -Math.Min(18, combatDeaths * 2.5f);
        town.LoyaltyFactors["Occupation"] = Occupant(town) is null ? 0 : -18;
        if (State.World.LivingPopulation && town.LastGathering is { } session &&
            session.Day == Day - 1 && session.Nation == town.Nation)
            town.LoyaltyFactors["Community support"] = session.Support;
        else town.LoyaltyFactors.Remove("Community support");
        if (sites.Any(site => site.Kind == BuildingKind.HallOfRecords && ActiveMonument(site)))
            town.LoyaltyFactors["Hall of Records"] = 8;
        else town.LoyaltyFactors.Remove("Hall of Records");
        float scorched = ScorchPenalty(town);
        if (scorched > 0) town.LoyaltyFactors["Scorched earth"] = -scorched;
        else town.LoyaltyFactors.Remove("Scorched earth");
        float target = Math.Clamp(65 + town.LoyaltyFactors.Values.Sum(), 0, 100);
        town.Loyalty += (target - town.Loyalty) * .24f;
        RecordTownReview(town, residents, target);
        if (town.Loyalty < 45 && Day - town.LastLoyaltyNotice >= 7 && town.Residents > 0)
        {
            string concern = town.LoyaltyFactors.MinBy(p => p.Value).Key.ToLowerInvariant();
            Tell(town.Nation, $"Loyalty in {town.Name} has fallen to {town.Loyalty:0}%. Main concern: {concern}.");
            town.LastLoyaltyNotice = Day;
        }
    }
}
