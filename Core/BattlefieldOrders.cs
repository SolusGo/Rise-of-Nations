namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool _fieldDispatch;
    private void RelieveFieldOrder(Citizen c)
    {
        if(_fieldDispatch || c.Field is not { } f)return;
        if(InWing(c) is {} w)
        {
            ReclaimOrder(w,false);
            w.Skirmish=w.Exercising=false;
            w.Focus=0;w.Bombard=null;w.RulesEnabled=false;
            w.Action=Manoeuvre.Await;
        }
        f.Post=null; f.Braced=f.ShieldUp=f.UnderOrders=false;
    }

    public static Point UnitVector(Point p) => p.Length>.001f?p*(1/p.Length):new(0,1);
    public Citizen? FieldEnemy(Wing w,float radius=75)
    {
        if(State.Citizens.TryGetValue(w.Focus,out var mark)&&LegalMark(w.Nation,mark)&&mark.Position.DistanceTo(w.Centre)<=radius)return mark;
        return FindEnemy(w.Nation,w.Centre,radius,true);
    }

    public bool LegalMark(int owner,Citizen c)=>c.Unit!=null && c.Health>0 && c.Embarked==0 &&
        c.Field is not {Captor:>=0} && MayFight(owner,c.Nation)&&CanSeeCitizen(owner,c);

    public string? FormationIssue(Wing w,Formation shape) => shape switch
    {
        Formation.ShieldWall or Formation.Testudo when !Ranks(w).Any(Shield)=> "Needs shield infantry or militia",
        Formation.Phalanx or Formation.PikeSquare when !Ranks(w).Any(Pole)=> "Needs spears or spear guards",
        Formation.Testudo or Formation.PikeSquare when HasAges && CurrentAge(w.Nation)<4 => "Requires the Iron Age",
        _=>null
    };

    private Point SlotFace(FormationPlan plan,Point offset)
    {
        if(plan.Shape is Formation.Circle or Formation.Crescent)return UnitVector(offset);
        if(plan.Shape is not (Formation.Square or Formation.PikeSquare))return plan.Facing;
        var side=new Point(-plan.Facing.Y,plan.Facing.X);
        float f=Dot(plan.Facing,offset),s=Dot(side,offset);
        return Math.Abs(f)>Math.Abs(s)?plan.Facing*Math.Sign(f):side*Math.Sign(s);
    }

    public List<TacticalSlot> Deploy(Wing w,Disposition d,bool preview=false,bool automatic=false,bool queue=false)
    {
        var slots=new List<TacticalSlot>();
        foreach(var _ in DeploymentSteps(w,d,slots,preview,automatic,queue,static ()=>false)){}
        return slots;
    }

    // The caller owns the command until enumeration finishes. Keep the tick,
    // saves and other commands at the same boundary while routes are assigned.
    public IEnumerable<byte> DeployOverFrames(Wing w,Disposition d,List<TacticalSlot> slots,Func<bool> shouldYield,
        bool queue=false,bool preview=false) => DeploymentSteps(w,d,slots,preview,false,queue,shouldYield);

    private IEnumerable<byte> DeploymentSteps(Wing w,Disposition d,List<TacticalSlot> slots,bool preview=false,bool automatic=true,
        bool queue=false,Func<bool>? shouldYield=null)
    {
        if(FieldArmy.Wings.GetValueOrDefault(w.Id)!=w || FormationIssue(w,d.Plan.Shape)!=null)yield break;
        var live=Ranks(w).Where(c=>!c.Field!.Routed && (!automatic || w.Delegate!=Delegation.Manual || c.Field.UnderOrders))
            .ToArray();
        if(live.Length==0)yield break;
        if(shouldYield?.Invoke()??SliceDue)yield return 0;
        var plan=d.Plan.Normalise(d.Target-w.Centre);
        var act=d.Action;
        if(act==Manoeuvre.March)plan=plan with {Shape=Formation.Marching,Width=3};
        plan=plan with { BreakCombat=act==Manoeuvre.Charge,
            Cohesion=act==Manoeuvre.Charge?Cohesion.Free:plan.Cohesion==Cohesion.Free?Cohesion.Strict:plan.Cohesion };
        if(live.Any(Rider))plan=plan with {Spacing=Math.Max(2.2f,plan.Spacing)};
        int Priority(Citizen c)=>plan.Shape switch
        {
            Formation.ShieldWall or Formation.Testudo=>Shield(c)?0:Pole(c)?1:2,
            Formation.PikeSquare or Formation.Phalanx=>Pole(c)?0:Shield(c)?1:2,
            _=>0
        };
        var side=new Point(-plan.Facing.Y,plan.Facing.X);
        var arranged=live.OrderBy(Priority).ThenBy(c=>c.Field!.Slot<0?int.MaxValue:c.Field.Slot)
            .ThenByDescending(c=>MathF.Round(Dot(c.Position-w.Centre,plan.Facing)/plan.Interval))
            .ThenBy(c=>Dot(c.Position,side)).ThenBy(c=>c.Id).Select(c=>c.Id).ToArray();
        if(w.Reverse)Array.Reverse(arranged);
        if(shouldYield?.Invoke()??SliceDue)yield return 0;
        var tactic=act switch
        {
            Manoeuvre.Resupply=>Tactic.Resupply, Manoeuvre.Stop=>Tactic.Stop, Manoeuvre.Follow=>Tactic.Follow, Manoeuvre.Retreat=>Tactic.Retreat,
            Manoeuvre.Charge or Manoeuvre.Advance or Manoeuvre.FallBack or Manoeuvre.Regroup=>Tactic.AttackMove,
            _=>Tactic.Move
        };
        _fieldDispatch=true;
        try
        {
            foreach(var step in PlanOrderSteps(slots,w.Nation,arranged,tactic,d.Target,plan,preview,w.Officer,w.FollowDistance,w.Refuge,
                automatic,queue,shouldYield:shouldYield))
            {
                _fieldDispatch=false;
                yield return step;
                _fieldDispatch=true;
            }
        }
        finally { _fieldDispatch=false; }
        if(preview)yield break;
        if(queue)
        {
            int pending=0;
            foreach(var slot in slots.Where(s=>s.Accepted&&s.Number>0))
            {
                if((++pending&63)==0 && (shouldYield?.Invoke()??SliceDue))yield return 0;
                var c=State.Citizens[slot.Id];
                var item=c.Orders[^1];
                c.Orders[^1]=item with {Intent=item.Intent! with {Wing=w.Id,FieldOrder=d}};
                ReclaimOrder(w,true);
            }
        }
        if(!slots.Any(s=>s.Accepted&&s.Number==0))yield break;
        w.LastOrder=Tick;
        if(w.PaceOrder==FieldPaceOrder.Rest && act!=Manoeuvre.Stop)w.PaceOrder=FieldPaceOrder.Automatic;
        if(!automatic)
        {
            ReclaimOrder(w,act is Manoeuvre.Move or Manoeuvre.Advance or Manoeuvre.Regroup or Manoeuvre.March or Manoeuvre.FallBack);
            w.Exercising=w.Skirmish=false;
            w.Focus=0;
            w.Station=d.Target;
            w.RuleReady=Tick+2*Rules.TickRate;
        }
        w.Bombard=null;
        w.Front.Clear();
        int front = plan.Shape is Formation.Line or Formation.Phalanx or Formation.ShieldWall or Formation.Testudo
            && act is Manoeuvre.Regroup or Manoeuvre.Move or Manoeuvre.Advance or Manoeuvre.Stop
            ? plan.Frontage(arranged.Length) : 0;
        w.Original??=w.Plan;
        w.Plan=plan; w.Target=d.Target; w.Previous=w.Action; w.Action=act; w.Fill=false;
        if(act is Manoeuvre.Charge or Manoeuvre.March or Manoeuvre.Resupply)w.Brace=false;
        if(plan.Shape==Formation.PikeSquare)w.Brace=true;
        int i=0;
        foreach(var slot in slots)
        {
            if(!slot.Accepted||slot.Number>0)continue;
            if((i&63)==0 && (shouldYield?.Invoke()??SliceDue))yield return 0;
            var c=State.Citizens[slot.Id];
            var f=c.Field!;
            f.UnderOrders=true;
            f.Post=slot.Position;
            f.Slot=i++;
            if (f.Slot < front) w.Front.Add(slot.Position);
            f.Aim=SlotFace(plan,slot.Position-d.Target);
            f.Ready=Tick+Rules.TickRate;
            f.Braced=false;
            if(State.Nations[w.Nation].Computer)c.ManualMilitaryOrder=false;
            if(act==Manoeuvre.Charge)c.Stance=SoldierStance.Advance;
        }
        if(w.Reverse)w.Reverse=false;
    }

    public void DelegateWing(Wing w,Delegation mode)
    {
        ReclaimOrder(w,false);
        w.Delegate=mode; w.Review=0; w.Station=w.Centre; w.Decision="";
        w.Exercising=w.Skirmish=false;
        if(mode==Delegation.HoldReserve)
        {
            w.ReserveAt=w.MarkedReserve??w.Centre;
            w.Reserve=true;
            w.SavedFire=w.Fire;
            SetFire(w,FireRule.Hold);
        }
    }

    public string? SignalOrder(Wing w,Signal signal)
    {
        if(SignalProblem(w,signal) is {} problem)return problem;
        var leader=State.Citizens[w.Officer];
        var f=leader.Field!;
        var ranks=Ranks(w).ToArray();
        var standard=ranks.FirstOrDefault(c=>c.Unit==UnitKind.FlagBearer && !c.Field!.Routed && InCommand(c,w));
        var link=FieldArmy.Wings.GetValueOrDefault(w.Link);
        ReclaimOrder(w,false);
        w.Ability=signal; w.Until=Tick+Rules.TickRate*(8+(int)Rank(leader));
        f.AbilityReady=w.Until+Rules.TickRate*Math.Max(5,14-(int)(f.Command/5)+(int)(leader.Fatigue/20));
        f.SignalsGiven++;
        switch(signal)
        {
            case Signal.Rally:
                foreach(var c in ranks.Where(c=>InCommand(c,w)))
                {
                    c.Field!.Resolve=Math.Min(100,c.Field.Resolve+12+(int)Rank(leader)*3+(Studied(leader,"regimental-command")?6:0));
                    if(c.Field.Resolve>40 && c.Field.Routed){c.Field.Routed=false;w.Rallied++;}
                }
                goto case Signal.Reform;
            case Signal.HoldFast: Deploy(w,new(w.Plan,w.Centre,Manoeuvre.Stop)); break;
            case Signal.Brace: w.Brace=true; break;
            case Signal.Volley: SetFire(w,FireRule.Volley); break;
            case Signal.Reform: Deploy(w,new(w.Plan,w.Centre,Manoeuvre.Regroup));break;
            case Signal.Withdraw: Deploy(w,new(w.Plan,w.ReserveAt,Manoeuvre.FallBack));break;
            case Signal.Commit: Deploy(w,new(w.Plan,link!.Centre,Manoeuvre.Advance)); w.Reserve=false; break;
            case Signal.Standard: Deploy(w,new(w.Plan,standard!.Position,Manoeuvre.Regroup));break;
        }
        return null;
    }

    public void SetFire(Wing w,FireRule fire)
    {
        w.Fire=fire;
        // Volley releases have to land on an actual combat review, even
        // when the player presses the key between reviews.
        int stride = Math.Max(1,Rules.TickRate/2);
        w.Volley = (Tick+Rules.TickRate*2+stride-1)/stride*stride;
        if (fire==FireRule.Hold) w.Bombard=null;
        if(fire!=FireRule.Hold)w.Melee=false;
    }

    private bool Studied(Citizen c,string technology)=>HasAges&&State.Nations[c.Nation].Research.Completed.Contains(technology);

    public string OfficerTitle(Citizen c)=>HasAges&&CurrentAge(c.Nation)<4?
        (c.Field?.Command>=15?"Champion":"War leader"):
        c.Field?.Command>=44?"Field marshal":c.Field?.Command>=30?"General":
        c.Field?.Command>=18?"Colonel":Rank(c)>=SoldierRank.Veteran?"Captain":"Lieutenant";

    public float CommandRange(Citizen c)=>Rules.Service.CommandRadius+Math.Min(10,(c.Field?.Command??0)*.2f)
        +(Studied(c,"organisation")?4:0)+(Studied(c,"staff-college")?4:0)+(Studied(c,"digital-command")?8:0);
}
