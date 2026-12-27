using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed class ConflictRules
{
    public int FrontierPatrol { get; set; } = 3;
    public float FrontierRadius { get; set; } = 20;
    public float FrontierPostRange { get; set; } = 60;
    public float MineRange { get; set; } = 165;
    public float IronReserve { get; set; } = 12;
    public float PartnerTrust { get; set; } = 15;
    public float TransportWeight { get; set; } = .08f;
    public float ReportAgeWeight { get; set; } = 2;
    public float PassageValue { get; set; } = 8;
    public float FoodReserveDays { get; set; } = 7;
    public float GoldReserve { get; set; } = 25;
    public float ServicePressure { get; set; } = 1;
    public float ArrearsPressure { get; set; } = 1.5f;
    public float ReceiptPressure { get; set; } = 1;
    public float MarshalRatio { get; set; } = 1.4f;
    public int DemandDays { get; set; } = 4;
    public int IntelligenceDays { get; set; } = 8;
    public float MaxSailingDays { get; set; } = 6;
    public float BlockadeDailyCost { get; set; } = 1.5f;
}

public enum DemandPurpose { IronAccess, RestorePassage, WithdrawPatrol, LiftOccupation }
public sealed record BorderDemand(int Target, int Mine, int Started, int Deadline, string Reason,
    DemandPurpose Purpose = DemandPurpose.IronAccess)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int PressuredTown { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int PassageTown { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ReliefWar { get; init; }
}
public sealed record ConflictAssessment(int? Target, int? Mine, float OwnStrength, float Opposition,
    float FoodDays, float Treasury, string Decision, string Alternatives = "");

public sealed partial class Simulation
{
    private readonly Dictionary<int, ConflictAssessment> _conflictAssessments = [];
    public ConflictAssessment? WarAssessment(int nation) => _conflictAssessments.GetValueOrDefault(nation);

    // A first non-aggression agreement earns six to eight trust. Let both
    // sides count its track record only after a full demand window at peace.
    private bool ProvenPact(int nation, int other, Relation ties) =>
        ties.Trust >= 6 && ties.Grievance < 4 &&
        LiveTreaties(nation, other, TreatyKind.NonAggression).Any(t => Day - t.Since >= Rules.Conflict.DemandDays);

    private void SeekDefence(int attacker, int defender)
    {
        var government = State.Nations[defender];
        if (!government.Computer || !KnowsNation(defender, attacker) ||
            RecentOffers.Any(o => o.Proposer == attacker && o.Receiver == defender &&
                o.Status == OfferState.Pending && o.Kind is TreatyKind.IronSupply or TreatyKind.MilitaryAccess &&
                TreatyWillingness(o) >= 50)) return;

        // The threatened nation can ask for one guarantee. Choose from its
        // own contacts and reports, without reading another government's plans.
        KnownStructure? ContactPoint(int ally)
        {
            var seat = KnownCapital(defender, ally);
            if (seat is not null && Day - seat.SeenDay <= Rules.Conflict.IntelligenceDays &&
                seat.Position.DistanceTo(government.Capital) <= Rules.Conflict.MineRange * 1.4f) return seat;
            // A recently seen post can receive envoys even when we have never
            // charted the capital. Use the observer's dated map exclusively.
            return KnownForeignStructures(defender).Where(site => site.Nation == ally && site.Complete &&
                    site.Kind is BuildingKind.Watchtower or BuildingKind.Barracks or BuildingKind.Warehouse or
                        BuildingKind.Dock or BuildingKind.Marketplace or BuildingKind.CivicOffice &&
                    Day - site.SeenDay <= Rules.Conflict.IntelligenceDays &&
                    site.Position.DistanceTo(government.Capital) <= Rules.Conflict.MineRange * 1.4f)
                .OrderBy(site => site.Position.DistanceTo(government.Capital)).ThenBy(site => site.Id).FirstOrDefault();
        }
        var friends = State.Nations.Where(n => n.Id != defender && n.Id != attacker &&
                KnowsNation(defender, n.Id) && CanAnswerDefence(attacker, defender, n.Id))
            .Select(n => (n.Id, Ties: Attitude(defender, n.Id)))
            .Where(p => p.Ties.Trust >= 10 && p.Ties.Grievance < 18 || ProvenPact(defender, p.Id, p.Ties))
            .Select(p => (p.Id, p.Ties, Post: ContactPoint(p.Id))).Where(p => p.Post is not null)
            .OrderByDescending(p => p.Ties.Trust - p.Ties.Grievance)
            .ThenBy(p => p.Post!.Position.DistanceTo(government.Capital)).ThenBy(p => p.Id);
        foreach (var friend in friends)
        {
            if (LiveTreaties(defender, friend.Id, TreatyKind.DefensiveAlliance).Any()) return;
            if (RecentOffers.Any(o => o.Kind == TreatyKind.DefensiveAlliance &&
                SameParties(defender, friend.Id, o.Proposer, o.Receiver) && Day < o.UntilDay + 4)) continue;
            Point approach = AccessiblePoint(defender, friend.Post!.Position, 8, government.Capital);
            var route = TravelRoute(government.Capital, approach, defender);
            if (route.Count == 0 || TravelCost(government.Capital, route) > Rules.Conflict.MineRange * 1.4f) continue;
            var (offer, _) = ProposeTreaty(defender, friend.Id, TreatyKind.DefensiveAlliance, 24);
            if (offer is null) continue;
            RecordDiplomacy(defender, friend.Id, offer.Id, "Sought a defensive alliance after a border ultimatum");
            break;
        }
    }

    private Settlement? IsolatedTown(int owner, int townId = 0)
    {
        foreach (var town in State.Settlements.Values)
        {
            if (town.Nation != owner || townId != 0 && town.Id != townId || town.Capital ||
                town.Residents <= 0 || town.AbandonedDay is not null || town.CapitalAccess ||
                Occupant(town) is not null || State.World.SeparateShores &&
                !SameShore(town.Center, State.Nations[owner].Capital)) continue;
            if (!HasCapitalRoute(town)) return town;
        }
        return null;
    }

    private void ReviewStrategicWars()
    {
        var rules = Rules.Conflict;
        var troops = State.Citizens.Values.Where(ArmedPatrol).ToLookup(person => person.Nation);
        Territory? frontier = null;
        foreach (var nation in State.Nations)
        {
            if (nation.Computer && nation.Operation is { ReliefWar: > 0 } mission)
                ReviewReliefMission(nation, mission);
            var demand = nation.Demand;
            if (!nation.Computer || demand is null && Day % 3 != nation.Id % 3) continue;
            int id = nation.Id;
            if (ProtectionOf(id) is not null)
            {
                nation.Demand = null;
                _conflictAssessments[id] = new(null, null, 0, 0, FoodDays(id, Population(id)), nation.Amount(Resource.Gold),
                    "External security is delegated to our protector");
                continue;
            }
            float gold = nation.Amount(Resource.Gold);
            float food = FoodDays(id, Population(id));
            float own = troops[id].Sum(Strength);
            float opposition = 0;
            var purpose = demand?.Purpose ?? DemandPurpose.IronAccess;
            KnownStructure? mine;
            Settlement? isolated = null;
            string alternatives = "";
            var pressure = (demand is null && troops[id].Count() >= 4 || purpose == DemandPurpose.WithdrawPatrol)
                ? FrontierDispute(id, troops, demand, ref frontier) : null;
            if (purpose == DemandPurpose.LiftOccupation || demand == null && pressure == null &&
                nation.Amount(Resource.Iron) >= rules.IronReserve && troops[id].Count() >= 4)
            {
                if (ReviewAlliedRelief(nation, demand, troops, Strength, food, gold)) continue;
            }
            if (pressure is not null)
            {
                purpose = DemandPurpose.WithdrawPatrol;
                mine = pressure.Post;
                alternatives = $"{pressure.Count} armed troops observed near {pressure.Town.Name}. " +
                    $"Post #{mine.Id} seen {Day - mine.SeenDay} days ago. Withdrawal or lawful passage avoids combat.";
            }
            else if (purpose == DemandPurpose.WithdrawPatrol)
            {
                mine = null;
                CloseDemand("Withdrawal demand lifted. There is no longer evidence of an unauthorised patrol.");
                Assess("The patrol, frontier post or diplomatic grounds are no longer confirmed");
                continue;
            }
            else if (demand is null)
            {
                mine = null;
                if (nation.Amount(Resource.Iron) < rules.IronReserve)
                {
                    float surplus = nation.Production[(int)Resource.Iron] - nation.Consumption[(int)Resource.Iron];
                    if (surplus > 0 && nation.Amount(Resource.Iron) + surplus * rules.DemandDays >= rules.IronReserve)
                    {
                        Assess("Domestic production can cover the iron reserve before an ultimatum expires");
                        continue;
                    }
                    var options = IronSuppliers(nation);
                    alternatives = string.Join("\n", options.Take(3).Select(o => o.Summary));
                    var delivery = RecentIronSeller(id);
                    if (delivery is not null)
                    {
                        mine = options.FirstOrDefault(o => o.Mine.Nation == delivery.Receiver)?.Mine;
                        Assess("Purchased iron provides an alternative to war");
                        continue;
                    }
                    // This is an alternative to a credible ultimatum. A country
                    // still rebuilding its forces should preserve its payroll.
                    if (troops[id].Count() >= 4 && own >= 4 && food >= rules.FoodReserveDays &&
                        gold >= rules.GoldReserve + Rules.DailyWage * Math.Min(8, Population(id)) + 3 &&
                        SeekIronOffer(nation, options, out string reason) is { } partner)
                    {
                        mine = partner.Mine;
                        Assess(reason);
                        continue;
                    }
                    // Rank military objectives separately from commercial partners.
                    mine = options.Where(o => !o.Partner && !o.Blocked &&
                            !ActiveAgreements(id, o.Mine.Nation).Any(t => t.Kind is TreatyKind.NonAggression or TreatyKind.WhitePeace))
                        .OrderBy(o => o.Distance).ThenBy(o => o.Mine.Id).FirstOrDefault()?.Mine;
                }
                if (mine is null && State.Settlements.Values.Any(town => town.Nation == id && !town.Capital &&
                        town.Residents > 0 && !town.CapitalAccess))
                {
                    var lost = State.Treaties.Values.Where(treaty => treaty.Proposer == id && treaty.Kind == TreatyKind.MilitaryAccess &&
                            treaty.Ended is int ended && ended > Day - 12 && !GatePassCurrent(treaty) &&
                            !MayUseGate(id, treaty.Receiver))
                        .OrderByDescending(treaty => treaty.Ended).ThenBy(treaty => treaty.Id).FirstOrDefault();
                    if (lost is not null && (isolated = IsolatedTown(id)) is not null)
                    {
                        mine = KnownForeignStructures(id).Where(site => site.Nation == lost.Receiver &&
                                site.Kind is BuildingKind.Gate or BuildingKind.Watchtower && site.Complete &&
                                Day - site.SeenDay <= rules.IntelligenceDays && site.Position.DistanceTo(nation.Capital) <= rules.MineRange)
                            .OrderBy(site => site.Position.DistanceTo(nation.Capital)).ThenBy(site => site.Id).FirstOrDefault();
                        if (mine is not null) purpose = DemandPurpose.RestorePassage;
                    }
                }
            }
            else mine = KnownForeignStructure(id, demand.Mine);

            bool alternativeIron = purpose == DemandPurpose.IronAccess && nation.Amount(Resource.Iron) >= rules.IronReserve;
            if (mine is null || !mine.Complete || Day - mine.SeenDay > rules.IntelligenceDays || alternativeIron)
            {
                if (demand is not null) CloseDemand("Demand withdrawn. The objective is no longer a current strategic need.");
                Assess("No current dispute supported by known local evidence");
                continue;
            }
            int target = mine.Nation;
            if (MayFight(id, target) || ShareWarSide(id, target) || !KnowsNation(id, target) || demand is not null && demand.Target != target)
            {
                if (demand is not null) CloseDemand("Demand withdrawn after a change in relations.");
                Assess("No neutral party eligible for a demand");
                continue;
            }
            if (purpose == DemandPurpose.IronAccess && RecentIronSeller(id) is not null)
            {
                if (demand is not null) CloseDemand("Mine dispute resolved by delivered iron.");
                Assess("Purchased iron provides an alternative to war");
                continue;
            }
            if (purpose == DemandPurpose.RestorePassage && LiveTreaties(id, target, TreatyKind.MilitaryAccess)
                    .Any(treaty => treaty.Proposer == id))
            {
                if (demand is not null) CloseDemand("Passage restored by agreement.");
                Assess("Renewed passage avoids a war");
                continue;
            }
            if (purpose == DemandPurpose.RestorePassage)
            {
                // Old demands did not store a town. Bind a surviving case
                // once, so another town cannot inherit its deadline.
                isolated ??= IsolatedTown(id, demand?.PassageTown ?? 0);
                if (isolated is null || MayUseGate(id, target))
                {
                    if (demand is not null) CloseDemand("Passage demand lifted. The original isolation no longer applies.");
                    Assess("No confirmed settlement still requires this passage");
                    continue;
                }
                if (demand is { PassageTown: 0 })
                    demand = nation.Demand = demand with { PassageTown = isolated.Id };
                alternatives = $"{isolated.Name} has no route to the capital. Renewing passage or restoring the route avoids war.";
            }
            if (ActiveAgreements(id, target).Any(treaty =>
                IsProtection(treaty.Kind) || treaty.Kind is TreatyKind.NonAggression or TreatyKind.WhitePeace or TreatyKind.Federation or TreatyKind.DefensiveAlliance))
            {
                if (demand is not null) CloseDemand("Demand withdrawn under an active treaty.");
                Assess("Protected by an existing pact or ceasefire");
                continue;
            }

            float ObservedStrength(int other)
            {
                float seen = troops[other].Where(person => CanSeeCitizen(id, person)).Sum(Strength);
                return CurrentMilitaryReport(id, other) is IntelligenceReport report
                    ? Math.Max(seen, report.Upper * report.Confidence) : seen;
            }
            var allies = KnownDefenders(id, target);
            opposition = ObservedStrength(target);
            opposition += allies.Sum(ally => Math.Max(2, ObservedStrength(ally)));
            float projectedWages = Rules.DailyWage * Math.Min(8, Population(id));
            if (food < rules.FoodReserveDays || gold < rules.GoldReserve + projectedWages || nation.MealCoverage < .98f ||
                troops[id].Count() < 4 || own < Math.Max(4, opposition * rules.MarshalRatio))
            {
                if (demand is not null) CloseDemand("Demand withdrawn. Reserves or the military balance no longer support it.");
                Assess("Reserves, force quality, or defensive allies rule out escalation");
                continue;
            }

            Point approach = AccessiblePoint(id, mine.Position, 5, nation.Capital);
            var route = TravelRoute(nation.Capital, approach, id);
            BlockadePlan? expedition = null;
            if (route.Count == 0 || TravelCost(nation.Capital, route) > rules.MineRange * 1.4f)
            {
                if (purpose == DemandPurpose.IronAccess)
                    expedition = PlanBlockade(id, mine, gold - rules.GoldReserve - projectedWages, food);
                if (expedition is null)
                {
                    if (demand is not null) CloseDemand("Demand withdrawn after losing a viable route.");
                    Assess("No verified land route or affordable naval expedition to a known port");
                    continue;
                }
            }
            if (demand is null)
            {
                string reason = pressure is not null ? $"Withdraw troops from the territory around {pressure.Town.Name}" :
                    expedition is not null ? "Negotiate iron deliveries or face a port blockade" :
                    purpose == DemandPurpose.IronAccess ? $"Secure access to the iron mine held by {State.Nations[target].Name}" :
                    $"Restore passage to {isolated!.Name} after {State.Nations[target].Name} ended access";
                nation.Demand = new BorderDemand(target, mine.Id, Day, Day + rules.DemandDays, reason, purpose)
                    { PressuredTown = pressure?.Town.Id ?? 0, PassageTown = isolated?.Id ?? 0 };
                if (HasReconnaissance && State.Citizens.Values.FirstOrDefault(person => CanOrder(person, id) &&
                    person.Workplace == 0 && person.Cargo == 0) is Citizen agent &&
                    gold >= rules.GoldReserve + projectedWages + IntelligenceCost)
                    SendIntelligenceMission(id, target, agent.Id, ReportSubject.Forces);
                if (pressure is not null)
                {
                    RecordDiplomacy(id, target, mine.Id, $"{reason}. Demand expires on day {nation.Demand.Deadline}.");
                    Tell(target, $"{nation.Name} requests a withdrawal from {pressure.Town.Name} by day {nation.Demand.Deadline}.");
                    if (!AnswerPatrolDemand(id, target)) SeekDefence(id, target);
                    Assess("Requested withdrawal before any military action");
                    continue;
                }
                if (purpose == DemandPurpose.RestorePassage)
                    ProposeTreaty(id, target, TreatyKind.MilitaryAccess, 20);
                else if (!HasLocalInventories || CommercialPassage(target, id))
                    ProposeTreaty(id, target, TreatyKind.IronSupply, 16, 3);
                else ProposeTreaty(id, target, TreatyKind.FreightAccess, 24);
                RecordDiplomacy(id, target, mine.Id, $"{reason}. Demand expires on day {nation.Demand.Deadline}.");
                Tell(target, $"{nation.Name} requests {(purpose == DemandPurpose.IronAccess ? "iron supplies" : "renewed passage")} by day {nation.Demand.Deadline}.");
                SeekDefence(id, target);
                Assess(expedition is null ? "Seeking a negotiated supply agreement before escalation" :
                    $"Offered trade before a blockade at port #{expedition.Port.Id} costing {expedition.Cost:0} gold");
            }
            else if (Day >= demand.Deadline)
            {
                int extendedDeadline = demand.Started + rules.DemandDays + 6;
                if (HasLocalInventories && purpose == DemandPurpose.IronAccess && demand.Deadline < extendedDeadline &&
                    !TradeRestricted(id, target) && CommercialPassage(target, id) &&
                    LiveTreaties(id, target, TreatyKind.IronSupply).Any(treaty => treaty.Proposer == id &&
                        (State.Citizens.Values.Any(person => person.Health > 0 && person.Freight?.TreatyId == treaty.Id) ||
                        State.Vessels.Values.Any(ship => ship.Health > 0 && ship.Commerce is { Returning: false } cargo && cargo.TreatyId == treaty.Id) ||
                        State.Trains.Values.Any(train => train.TreatyId == treaty.Id && !train.Returning && train.Load > 0))))
                {
                    nation.Demand = demand with { Deadline = extendedDeadline };
                    RecordDiplomacy(id, target, demand.Mine, "Extended the deadline while the contracted iron shipment is under way");
                    Assess("Waiting for a physical delivery already dispatched");
                    continue;
                }
                string? problem = DeclareWar(id, target, expedition is null ? demand.Reason :
                    "Blockade the supply port for two days after iron negotiations failed");
                if (problem is null)
                {
                    var war = State.Wars.Values.Last();
                    war.PressuredTown = demand.PressuredTown;
                    if (expedition is null) war.ObjectiveSite = demand.Mine;
                    else LaunchBlockade(war, expedition);
                    nation.Demand = null;
                }
                else CloseDemand("Demand withdrawn. The declaration was rejected.");
                Assess(problem ?? "War declared after the negotiated option failed");
            }
            else
            {
                if (pressure is not null)
                {
                    AnswerPatrolDemand(id, target);
                    Assess("Waiting for the foreign patrol to leave the settlement perimeter");
                    continue;
                }
                if (HasLocalInventories && purpose == DemandPurpose.IronAccess && Day < demand.Deadline - 1 && CommercialPassage(target, id))
                    ProposeTreaty(id, target, TreatyKind.IronSupply, 16, 3);
                Assess("Waiting for a response or a delivery before the deadline");
            }

            void Assess(string decision) => _conflictAssessments[id] =
                new ConflictAssessment(mine?.Nation, mine?.Id, own, opposition, food, gold, decision, alternatives);
            void CloseDemand(string reason)
            {
                RecordDiplomacy(id, demand!.Target, demand.Mine, reason);
                nation.Demand = null;
            }
        }

        float Strength(Citizen person) => (.65f + person.Experience * .003f) *
            Math.Clamp(person.Health / Rules.Units[person.Unit!.Value].Health, 0, 1) * Math.Clamp(Morale(person) / 60, .45f, 1.5f);
    }
}
