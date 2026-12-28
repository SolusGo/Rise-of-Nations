using Godot;
using Sovereign.Core;
using System.Diagnostics;

namespace Sovereign.View;

public sealed partial class Game
{
    // A ground order owns one immutable set of recipients from the moment of
    // release. No slot is accepted until DispatchTactic checks the world.
    private sealed record PendingMarch(Request Order, int[] Recipients, FormationPlan Layout,
        bool Queue, float Radius, RetreatTo Refuge)
    {
        internal readonly long Submitted = Stopwatch.GetTimestamp();
        internal bool Painted;
        internal bool HadFrame;
        internal int NextRoute, Slices;
        internal List<TacticalSlot>? Slots;
    }

    private PendingMarch? _pendingMarch;
    private int _previewRoute;

    private bool StartMarch(Request request, bool queue, FormationPlan layout)
    {
        if (CountSelected < 200 || !CanShow || _options.Markers==MarkerStyle.Disabled || _ink==null ||
            request.Block!=null || request.Tactic is not (Tactic.Move or Tactic.AttackMove or Tactic.Patrol or Tactic.Defend))
            return false;
        _pendingMarch=new(request,Selection.ToArray(),layout,queue,_options.Defend,_options.Refuge);
        _ink.Dirty=true;
        _ink.QueueRedraw();
        return true;
    }

    // A second input (including a save or pause) commits the previous
    // request first. The preview never owns authoritative paths. At no
    // point can simulation ticks advance between release and resolution.
    private void FinishMarch()
    {
        if (_pendingMarch is not {} pending) return;
        _pendingMarch=null;
        var r=pending.Order;
        var results=Sim.DispatchTactic(0,pending.Recipients,r.Tactic!.Value,r.At,pending.Layout,
            pending.Queue,r.Target,pending.Radius,pending.Refuge);
        Publish(r,results);
    }

    private void MarchFrame()
    {
        if (_pendingMarch is not {} pending) return;
        if (!pending.HadFrame)
        {
            pending.HadFrame=true;
            return;
        }

        // Limit the time spent yielding to the renderer as well as the slice
        // count. Four extra frames on a slow display would delay acceptance.
        // This budget affects prefetch only. Dispatch still checks every slot.
        const double prefetchWindowMs=50;
        double remaining=prefetchWindowMs-Stopwatch.GetElapsedTime(pending.Submitted).TotalMilliseconds;
        if (Speed==0 && pending.Painted && !pending.Queue && remaining>0 && Sim.CanPrepareMarch(0))
        {
            pending.Slots??=Sim.TacticalOrder(0,pending.Recipients,pending.Order.Tactic!.Value,
                pending.Order.At,pending.Layout,true,pending.Order.Target,pending.Radius,pending.Refuge);
            pending.Slices++;
            PrepareRoutes(pending.Slots,ref pending.NextRoute,Math.Min(8,remaining));
            if (pending.NextRoute<pending.Slots.Count && pending.Slices<4 &&
                Stopwatch.GetElapsedTime(pending.Submitted).TotalMilliseconds<prefetchWindowMs)
            {
                if (_ink!=null) _ink.Dirty=true;
                return;
            }
        }
        FinishMarch();
    }

    // A stationary drag gives the normal route cache a head start. Use the
    // exact same keys and road invalidation as marching. Never use a preview
    // position as a final order, or request paths solely for a visual effect.
    private void PrepareMarch()
    {
        if (_previewSlots is not {Count:>=200} slots || _rightStart==null ||
            _plannedPointer!=_lastPointer || _clock<_nextPreview-.08f || _previewRoute>=slots.Count ||
            WorldInputBlocked || !Sim.CanPrepareMarch(0)) return;
        PrepareRoutes(slots,ref _previewRoute,2.5);
    }

    private void PrepareRoutes(List<TacticalSlot> slots,ref int cursor,double budget)
    {
        long start=Stopwatch.GetTimestamp();
        while (cursor<slots.Count)
        {
            var slot=slots[cursor++];
            if (slot.Accepted && Sim.State.Citizens.TryGetValue(slot.Id,out var c) && c.Nation==0 && (!c.Moving || Speed==0))
                Sim.PrepareMarchRoute(c.Position,slot.Position,0);
            if (Stopwatch.GetElapsedTime(start).TotalMilliseconds>=budget) break;
        }
    }
}
