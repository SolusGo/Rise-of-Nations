namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A broken file needs one soldier from behind it. Leave intact files
    // in place, including their current targets, reloads and queued orders.
    private IEnumerable<byte> CloseFiles(Wing wing, Citizen[] ranks)
    {
        wing.Fill=false;
        var occupied=new bool[wing.Front.Count];
        var spare=new List<Citizen>();
        foreach(var c in ranks)
        {
            if(c.Field is not {Routed:false,UnderOrders:true,Slot:>=0} f)continue;
            if(f.Slot<occupied.Length) occupied[f.Slot]=true;
            else if(c.Fatigue<90 && f.Stagger<=Tick && !HeavyGun(c)) spare.Add(c);
        }
        int attempts=0;
        for(int slot=0;slot<occupied.Length && spare.Count>0;slot++)
        {
            if(occupied[slot]) continue;
            if(++attempts>8) { wing.Fill=true; break; }
            if(SliceDue)yield return 0;
            var post=wing.Front[slot];
            float Score(Citizen c)
            {
                bool equipped = wing.Plan.Shape switch
                {
                    Formation.ShieldWall or Formation.Testudo => Shield(c),
                    Formation.Phalanx => Pole(c),
                    _ => !Bow(c)
                };
                return c.Position.DistanceTo(post)+(equipped?0:8)-Discipline(c)*.025f;
            }
            var next=spare.MinBy(Score)!;
            spare.Remove(next);
            _fieldDispatch=true;
            try
            {
                var move=TacticalOrder(wing.Nation,[next.Id],Tactic.AttackMove,post,wing.Plan,preserveQueue:true);
                if(move.Count==0||!move[0].Accepted)continue;
                var f=next.Field!;
                f.Post=move[0].Position;
                f.Slot=slot;
                f.Aim=wing.Plan.Facing;
                f.Braced=false;
                f.Ready=Tick+Rules.TickRate;
                if(State.Nations[wing.Nation].Computer)next.ManualMilitaryOrder=false;
                wing.Replacements++;
            }
            finally { _fieldDispatch=false; }
        }
    }

    private IEnumerable<byte> ReviewBreak(Wing w,Citizen[] ranks)
    {
        if(w.DisorderedUntil>Tick || ranks.Length<4 || w.Morale>=40 ||
           w.Action is Manoeuvre.Retreat or Manoeuvre.FallBack or Manoeuvre.Await ||
           w.Ability==Signal.HoldFast || !ranks.Any(c=>c.Field!.LastHit>0 && Tick-c.Field.LastHit<Rules.TickRate*5))yield break;
        int fleeing=ranks.Count(c=>c.Field!.Routed);
        if(fleeing*3<ranks.Length && (w.Integrity>30 || w.Morale>23))yield break;
        w.Breaks++;
        var battle=State.ActiveBattles.Values.LastOrDefault(b=>b.ServiceHits!=null && ranks.Any(c=>b.ServiceHits.ContainsKey(c.Id)));
        if(battle!=null)(battle.First.Nation==w.Nation?battle.First:battle.Second).LineBreaks++;
        w.DisorderedUntil=Tick+Rules.TickRate*6;
        w.Brace=false;
        w.Exercising=false;
        w.Bombard=null;
        w.Focus=0;
        w.Decision="Ranks broken · withdrawing";
        foreach(var soldier in ranks)
        {
            var f=soldier.Field!;
            f.Braced=f.ShieldUp=false;
            if(!f.Routed) f.Resolve=Math.Max(0,f.Resolve-Math.Max(0,12-Discipline(soldier)*.12f));
        }
        foreach(var step in DeploymentSteps(w,new(w.Plan,w.ReserveAt,Manoeuvre.Retreat),[]))yield return step;
        Tell(w.Nation,$"{w.Name} broke under pressure. Rally the survivors at their refuge.");
    }
}
