using System.Diagnostics;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // Keep a whole command on the same tick, even when it takes several
    // presented frames to validate routes through a congested crossing.
    private sealed record FieldRequest(Wing Wing,Disposition Order,Action<List<TacticalSlot>>? Done=null,bool Queue=false);
    private IEnumerator<byte>? _fieldWork;
    private long _dispatchStart;
    private double _fieldBudgetMs=7;

    private void SendRanks(List<FieldRequest> batch,Action finished)
    {
        if(batch.Count==0){finished();return;}
        if(_fieldWork!=null || Sim.TickInProgress)throw new InvalidOperationException("Field order outside command boundary");
        bool sliced=batch.Sum(item=>item.Wing.Members.Count)>=64;
        bool Due()=>sliced && Stopwatch.GetElapsedTime(_dispatchStart).TotalMilliseconds>=_fieldBudgetMs;
        IEnumerable<byte> Steps()
        {
            foreach(var item in batch)
            {
                List<TacticalSlot> slots=[];
                foreach(var step in Sim.DeployOverFrames(item.Wing,item.Order,slots,Due,item.Queue))yield return step;
                item.Done?.Invoke(slots);
            }
            finished();
        }
        _fieldWork=Steps().GetEnumerator();
        // Large commands may arrive just before _Process, or on the frame
        // that already finished a long day. Let _Process own every route
        // slice, including the first. Keep small orders synchronous.
        if (sliced) ShowAssignmentReceipt();
        else ResumeFieldWork();
    }

    private void ShowAssignmentReceipt()
    {
        if (_orderReceipt == null) return;
        _orderReceipt.Text = "Assigning routes to your formations…";
        _orderReceipt.Visible = true;
    }

    private void ResumeFieldWork()
    {
        if(_fieldWork==null)return;
        _dispatchStart=Stopwatch.GetTimestamp();
        if(_fieldWork.MoveNext())
        {
            ShowAssignmentReceipt();
            return;
        }
        _fieldWork.Dispose();
        _fieldWork=null;
        if(_orderReceipt!=null)
        {
            _orderReceipt.Visible=false;
            _orderReceipt.Text=WaitingForUpdate;
        }
        if(_ink!=null)_ink.Dirty=true;
    }
}
