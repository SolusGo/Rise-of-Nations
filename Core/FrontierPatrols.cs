namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed record FrontierPressure(Settlement Town, KnownStructure Post, int Count);

    private bool AtFrontier(Settlement town, Citizen soldier) =>
        (soldier.Position - town.Center).LengthSquared <= Rules.Conflict.FrontierRadius * Rules.Conflict.FrontierRadius;

    // The displayed border is refreshed on a timer. A just-loaded game has
    // fresher borders than a running game. Compare the same live positions in
    // both, and only pay for a separate influence map after finding evidence.
    private Territory FrontierGround(ref Territory? ground)
    {
        if (ground is null)
        {
            ground = new Territory(this);
            ground.Update();
        }
        return ground;
    }

    private FrontierPressure? FrontierDispute(int owner, ILookup<int, Citizen> troops, BorderDemand? pending,
        ref Territory? ground)
    {
        var rules = Rules.Conflict;
        FrontierPressure? best = null;
        foreach (var town in State.Settlements.Values)
        {
            if (town.Nation != owner || town.AbandonedDay.HasValue || town.Residents <= 0 ||
                pending is not null && pending.PressuredTown != town.Id) continue;
            foreach (var group in troops)
            {
                int foreign = group.Key;
                if (foreign == owner || pending is not null && pending.Target != foreign ||
                    group.Count() < rules.FrontierPatrol || !KnowsNation(owner, foreign)) continue;
                int seen = 0;
                foreach (var soldier in group)
                    if (AtFrontier(town, soldier) && CanSeeCitizen(owner, soldier)) seen++;
                if (seen < rules.FrontierPatrol || MayFight(owner, foreign) || ShareWarSide(owner, foreign) ||
                    MayUseGate(foreign, owner) || ActiveAgreements(owner, foreign).Any(t =>
                        IsProtection(t.Kind) || t.Kind is TreatyKind.NonAggression or TreatyKind.WhitePeace or
                            TreatyKind.Federation or TreatyKind.DefensiveAlliance)) continue;

                var post = KnownForeignStructures(owner).Where(s => s.Nation == foreign && s.Complete &&
                        s.Kind is BuildingKind.Barracks or BuildingKind.Watchtower &&
                        (pending is null || pending.Mine == s.Id) && Day - s.SeenDay <= rules.IntelligenceDays &&
                        s.Position.DistanceTo(town.Center) <= rules.FrontierPostRange)
                    .OrderBy(s => s.Position.DistanceTo(town.Center)).ThenBy(s => s.Id).FirstOrDefault();
                if (post is null) continue;
                var live = FrontierGround(ref ground);
                int count = group.Count(c => AtFrontier(town, c) && CanSeeCitizen(owner, c) && live.OwnerAt(c.Position) == owner);
                if (count < rules.FrontierPatrol) continue;
                if (best is null || count > best.Count || count == best.Count && post.Id < best.Post.Id)
                    best = new FrontierPressure(town, post, count);
            }
        }
        return best;
    }

    private static bool ArmedPatrol(Citizen person) => person.Health > 0 && person.Embarked == 0 &&
        person.Unit is not (null or UnitKind.FlagBearer);

    private bool FrontierRelieved(War war)
    {
        if (war.PressuredTown == 0) return false;
        if (!State.Settlements.TryGetValue(war.PressuredTown, out var town) || town.Nation != war.Declarer ||
            town.Residents <= 0 || town.AbandonedDay.HasValue) return true;
        Territory? ground = null;
        int remaining = 0;
        foreach (var soldier in State.Citizens.Values)
            if (soldier.Nation == war.Defender && ArmedPatrol(soldier) && AtFrontier(town, soldier) &&
                CanSeeCitizen(war.Declarer, soldier) && FrontierGround(ref ground).OwnerAt(soldier.Position) == war.Declarer &&
                ++remaining >= Rules.Conflict.FrontierPatrol) return false;
        return true;
    }

    // The recipient can locate their own units irrespective of the sender's
    // detection range. No foreign military positions are disclosed.
    public int[] FrontierPatrol(int nation, int sender)
    {
        if (!ValidParties(nation, sender) ||
            State.Nations[sender].Demand is not { Purpose: DemandPurpose.WithdrawPatrol } demand ||
            demand.Target != nation || Day >= demand.Deadline || MayFight(nation, sender) ||
            !State.Settlements.TryGetValue(demand.PressuredTown, out var town) || town.Nation != sender) return [];
        Territory? ground = null;
        return State.Citizens.Values.Where(c => c.Nation == nation && ArmedPatrol(c) && AtFrontier(town, c) &&
            FrontierGround(ref ground).OwnerAt(c.Position) == sender).Select(c => c.Id).ToArray();
    }

    public int RecallFrontierGuards(int nation, int sender)
    {
        var patrol = FrontierPatrol(nation, sender);
        if (patrol.Length == 0) return 0;
        var country = State.Nations[nation];
        var idle = patrol.Where(id => State.Citizens[id] is { Order: Order.Hold } guard &&
            FreeDefender(guard, country) && country.Operation?.Participants?.Contains(id) != true).ToArray();
        return idle.Length == 0 ? 0 : Retreat(nation, idle);
    }

    private bool AnswerPatrolDemand(int sender, int target)
    {
        if (!State.Nations[target].Computer) return false;
        var ties = Attitude(target, sender);
        if (ties.Grievance > 20 + ties.Trust + ties.Fear) return false;
        int recalled = RecallFrontierGuards(target, sender);
        if (recalled == 0) return false;
        RecordDiplomacy(target, sender, State.Nations[sender].Demand!.Mine,
            $"Ordered a frontier withdrawal. {recalled} guards are returning home.");
        return true;
    }
}
