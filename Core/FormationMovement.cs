namespace Sovereign.Core;

public sealed partial class Simulation
{
    private readonly Dictionary<(int,Tactic),long> _tacticalAlertTicks = [];

    private void TacticalAlert(int nation, Tactic action, string reason)
    {
        if (_tacticalAlertTicks.TryGetValue((nation,action), out long last) && Tick - last < 2 * Rules.TickRate) return;
        _tacticalAlertTicks[(nation,action)] = Tick;
        Tell(nation,reason);
    }

    private bool ReviewTactics(Citizen person, TacticalState state)
    {
        if (state.Plan.BreakCombat && person.Activity == Activity.Fighting)
            state.Engaged = true;
        else if (state.Engaged)
        {
            state.Engaged = false;
            if (!state.Plan.Reform && state.Action == Tactic.AttackMove)
            {
                EndFieldOrder(person);
                return false;
            }
        }
        if (state.Follow == 0) return true;
        if (!FriendlyContact(person.Nation, state.Follow, out var charge) ||
            HasDiplomacy && Demilitarised(person.Nation, charge!.Position))
        {
            EndFieldOrder(person);
            TacticalAlert(person.Nation, state.Action, $"{state.Action} interrupted. Protected unit no longer available.");
            return false;
        }
        state.Anchor = charge!.Position;
        if (state.Action == Tactic.Escort && person.Activity == Activity.Fighting &&
            person.Position.DistanceTo(charge.Position) <= state.Radius + 7) return true;
        // Stagger path work as a large escort changes course. Guards still
        // react to nearby threats at the ordinary combat review frequency.
        var next = state.Anchor + state.Offset;
        float tolerance = Math.Max(1.2f, Math.Min(state.Radius * .35f, 3));
        if (person.OrderPoint.DistanceTo(next) > tolerance && Tick >= person.RetryRouteAt &&
            (!person.Moving || (Tick / Math.Max(1, Rules.TickRate / 2) + person.Id) % 2 == 0))
        {
            var goal = AccessiblePoint(person.Nation, next, 4, person.Position);
            if (!SameShore(person.Position, goal) || !Travel(person, goal))
            {
                state.Status = "Waiting for access to target";
                person.OrderPoint = person.Position;
                person.Path.Clear();
                person.Waypoint = 0;
                person.RetryRouteAt = Tick + Rules.TickRate;
                return false;
            }
            person.OrderPoint = goal;
            person.Activity = Activity.Marching;
            state.Status = "";
        }
        if (state.Action != Tactic.Follow) return true;
        // Follow does not pursue targets. Escort uses ordinary military
        // targeting, ammunition, line of sight and diplomacy.
        person.CombatAim = null;
        person.Activity = person.Moving ? Activity.Marching : Activity.Guarding;
        return true;
    }

    private struct MarchGroup
    {
        internal float Speed, Rear, Front;
        internal int Members;
        internal bool Gun, Support;
    }

    private readonly Dictionary<long, MarchGroup> _marches = [];

    private static bool AtPace(TacticalState state) => state.Group > 0 && state.Plan.Cohesion != Cohesion.Free &&
        state.Action is not (Tactic.Stop or Tactic.Hold);

    private void MeasureMarch(Citizen person)
    {
        person.StepHints.MarchSpeed = 0;
        if (person.Tactics is not { } state) return;
        state.Pace = float.PositiveInfinity;
        if (!AtPace(state) || person.Activity == Activity.Fighting && state.Plan.BreakCombat ||
            state.DetachedUntil > Tick) return;
        if (person.TrafficWait >= Rules.TickRate * 2 || person.RouteFailures > 0)
        {
            state.DetachedUntil = Tick + Rules.TickRate * 4;
            state.Status = "Catching up after obstruction";
            return;
        }
        var plan = state.Plan;
        bool gun = HeavyGun(person), support = person.Unit is null or UnitKind.FlagBearer;
        if (gun && !plan.WaitArtillery || person.Unit == UnitKind.FlagBearer && !plan.WaitSupport ||
            person.Unit is null && !plan.WaitCarriers) return;
        float toGo = person.Position.DistanceTo(person.Destination);
        ref var group = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(
            _marches, state.Group, out bool exists);
        if (!exists)
            group = new MarchGroup { Speed = float.PositiveInfinity, Front = float.PositiveInfinity };
        group.Front = Math.Min(group.Front, toGo);
        if (toGo >= group.Rear)
        {
            group.Rear = toGo;
            group.Gun = gun;
            group.Support = support;
        }
        group.Members++;
        float speed = BaseTravelSpeed(person);
        group.Speed = Math.Min(group.Speed, speed * Paving.SpeedAt(person.Position));
        // The officer may move before this soldier, changing command range
        // during a forced march. Recompute in that case and after any recoil.
        // Surface speed and formation limits are always applied per stride.
        if (person.Unit != null && InWing(person)?.Ability != Signal.ForcedMarch)
            person.StepHints.MarchSpeed = speed;
    }

    private void MatchMarch(Citizen person)
    {
        if (person.Tactics is not { } state || !AtPace(state) || state.DetachedUntil > Tick) return;
        var plan = state.Plan;
        if (state.Follow == 0) state.Status = "";
        if (!_marches.TryGetValue(state.Group, out var group) || group.Members < 2)
        {
            state.LagSince = 0;
            return;
        }
        float toGo = person.Position.DistanceTo(person.Destination);
        float lead = group.Rear - toGo;
        float gap = plan.Separation * (plan.Cohesion switch
        {
            Cohesion.Strict => .5f,
            Cohesion.Loose => 1.8f,
            Cohesion.ProtectSupport when group.Support => .5f,
            _ => 1
        });
        // Do not slow an entire company indefinitely for a unit trapped in a bottleneck.
        if (toGo > group.Front + gap)
        {
            if (state.LagSince == 0) state.LagSince = Tick;
            if (Tick - state.LagSince >= Rules.TickRate * 6)
            {
                state.DetachedUntil = Tick + 6 * Rules.TickRate;
                state.LagSince = 0;
                state.Status = "Catching up as straggler";
                return;
            }
        }
        else state.LagSince = 0;
        if (plan.WaitSlow && plan.Cohesion == Cohesion.Strict && lead >= 0)
            state.Pace = group.Speed;
        bool arriving = plan.Regroup && toGo < gap && group.Rear > gap;
        if (!arriving && (lead < gap || !plan.Maintain)) return;
        // A crawl rather than a hard stop allows opposing columns to pass at a gate.
        state.Pace = group.Speed * (arriving ? .25f : plan.Cohesion switch
        {
            Cohesion.Loose => .84f,
            Cohesion.Strict => .31f,
            Cohesion.ProtectSupport when group.Support => .36f,
            _ => .55f
        });
        state.Status = arriving ? "Regrouping on arrival" : group.Gun ? "Waiting for artillery" :
            group.Support ? "Protecting support" : "Regrouping with slower units";
    }

    public int ChangeCohesion(int nation, IEnumerable<int> ids, FormationPlan plan)
    {
        int changed = 0;
        foreach (int id in ids.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var c) || c.Health <= 0 || c.Nation != nation ||
                c.Tactics is not { } state) continue;
            state.Plan = plan with { Facing = state.Plan.Facing, Shape = state.Plan.Shape,
                Width = state.Plan.Width, Spacing = state.Plan.Spacing };
            state.LagSince = state.DetachedUntil = 0;
            state.Pace = float.PositiveInfinity;
            state.Status = "";
            changed++;
        }
        return changed;
    }

    public float MoveSpeed(Citizen person) => TravelPace(person,BaseTravelSpeed(person),Paving.SpeedAt(person.Position));

    private static float TravelPace(Citizen person,float baseSpeed,float roadSpeed)
    {
        float speed=baseSpeed*(person.CartInUse ? TeamSpeed(roadSpeed) : roadSpeed);
        if (person.CartInUse && person.Freight is {Motorised:true}) speed*=roadSpeed>1?1.52f:1.12f;
        return EffectivePace(person,speed);
    }

    // Read only the remaining physical legs. Pending jobs have no resolved
    // path yet. Sample road coverage without creating a new route or booking.
    public (float Metres, float? Seconds) RemainingMarch(Citizen person)
    {
        float metres=0, seconds=0;
        var prev=person.Position;
        float pace=BaseTravelSpeed(person);
        var roads=Paving;
        for(int i=person.Waypoint;i<person.Path.Count;i++)
        {
            var next=person.Path[i];
            float distance=prev.DistanceTo(next);
            metres+=distance;
            int steps=Math.Clamp((int)MathF.Ceiling(distance/.75f),1,128);
            for(int k=0;k<steps;k++)
            {
                float surface=roads.SpeedAt(Point.Lerp(prev,next,(k+.5f)/steps));
                float speed=TravelPace(person,pace,surface);
                seconds+=speed>.01f?distance/steps/speed:float.PositiveInfinity;
            }
            prev=next;
        }
        return (metres,person.Moving && person.RouteFailures==0 && person.RouteDeferredAt==0 &&
            person.TrafficWait<Rules.TickRate && float.IsFinite(seconds) ? seconds : null);
    }

    private static float EffectivePace(Citizen person, float speed) =>
        person.Tactics is { } state ? Math.Min(speed, state.Pace) : speed;
}
