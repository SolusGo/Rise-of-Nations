namespace Sovereign.Core;

public sealed partial class Simulation
{
    public bool ReleaseCaptive(int owner,int id,bool exchange)
    {
        if(!State.Citizens.TryGetValue(id,out var prisoner)||prisoner.Field?.Captor!=owner||prisoner.Health<=0)return false;
        Citizen? other=exchange?State.Citizens.Values.FirstOrDefault(c=>c.Nation==owner&&c.Field?.Captor==prisoner.Nation&&c.Health>0):null;
        if(exchange&&other==null)return false;
        ReleasePrisoner(prisoner);
        if(other!=null)ReleasePrisoner(other);
        return true;
    }

    private void ReleasePrisoner(Citizen c)
    {
        var f=c.Field!;
        int captor=f.Captor;
        f.Captor=-1;f.Resolve=26;f.Routed=false;
        TacticalRetreat(c);
        f.Routed=true;
        Record(HistoricalEventKind.MilitaryService,c.Nation,c.Id,c.PersonalName,c.Position,"Released from captivity",captor);
    }

    private IEnumerable<byte> ReviewBattlefield()
    {
        int processed = 0;
        foreach(var step in LandMissiles())yield return step;
        bool second=Tick%Rules.TickRate==0;
        if(FieldArmy.Wings.Count!=0)
            foreach(var step in MusterSteps())yield return step;
        foreach(var c in State.Citizens.Values)
        {
            if (++processed % 32 == 0 && SliceDue) yield return 0;
            if(c.Health<=0 || c.Unit==null || c.Embarked!=0 || c.Field is not {} f)continue;
            if(f.Captor>=0)
            {
                if(!MayFight(c.Nation,f.Captor))
                {
                    ReleasePrisoner(c);
                    if(SliceDue)yield return 0;
                }
                else{c.Path.Clear();c.Waypoint=0;continue;}
            }
            if(f.Training>0&&!c.Moving&&c.Activity!=Activity.Fighting&&RefitSite(c)!=null)
            {
                f.Training=Math.Max(0,f.Training-Rules.TickRate/2);
                if(f.Training==0){f.Horse=f.Wind=100;f.Dismounted=false;}
            }
            if(!HasLocalInventories && NeedsArrows(c) && (RefitSite(c)!=null || State.Nations[c.Nation].Capital.DistanceTo(c.Position)<9)
                && State.Nations[c.Nation].Amount(Ammunition(c))>=1)
            {
                SpendNear(c.Nation,Ammunition(c),1,c.Position);
                c.ShotsUsed-=ArrowBundle;
                BattleDelivery(c,Ammunition(c));
            }
            if(!c.Moving){f.Wind=Math.Min(100,f.Wind+1.6f);f.Momentum*=.3f;}
            var w=f.UnderOrders?InWing(c):null;
            TurnSoldier(c,f,w);
            if(f.Routed)
            {
                var pursuer=FindEnemy(c.Nation,c.Position,4,true);
                if(pursuer!=null && (!c.Moving||c.TrafficWait>Rules.TickRate||c.Health<14) && f.Resolve<17*FieldArmy.Rules.Surrender)
                {
                    f.Captor=pursuer.Nation;
                    if(f.Horse>0)f.Dismounted=true;
                    f.Momentum=0;f.Recoil=default;
                    c.Path.Clear();c.Waypoint=0;c.Activity=Activity.Guarding;c.Order=Order.Hold;
                    c.Orders.Clear();c.Tactics=null;c.Objective=null;
                    FieldEvent(c,true);
                    Record(HistoricalEventKind.MilitaryService,c.Nation,c.Id,c.PersonalName,c.Position,"Taken prisoner",pursuer.Nation);
                    Tell(c.Nation,$"{c.PersonalName} surrendered");
                    continue;
                }
                if(pursuer==null)f.Resolve+=1.5f;
                if(f.Resolve>=43 && pursuer==null){f.Routed=false; if(w!=null){w.Fill=true;w.Rallied++;}}
                continue;
            }
            if(w==null)continue;
            bool settled=!c.Moving && Tick>=f.Ready && c.Fatigue<87 && Dot(f.Facing,f.Aim)>.78f;
            f.Braced=w.Brace&&Pole(c)&&settled&&!Rider(c)&&!f.Sidearm&&Tick>=f.Stagger &&
                (w.Ability!=Signal.Brace || InCommand(c,w));
            f.ShieldUp=Shield(c)&&c.Fatigue<94 && w.Plan.Shape is Formation.ShieldWall or Formation.Testudo or Formation.Square or Formation.PikeSquare
                && Dot(f.Facing,f.Aim)>.5f;
            f.Canopy=f.ShieldUp && w.Plan.Shape==Formation.Testudo && f.Slot>=w.Front.Count && w.Front.Count>0;
            bool forced=w.Ability==Signal.ForcedMarch && c.Moving && InCommand(c,w);
            if(f.ShieldUp||f.Braced||forced)
                c.Fatigue=Math.Min(100,c.Fatigue+FieldArmy.Rules.Stamina*(c.Moving?forced?1.15f:.35f:1.3f));
            if(second && w.Exercising&&c.Activity!=Activity.Fighting&&c.Fatigue<78&&c.ShortMeals==0)
            {
                c.Fatigue=Math.Min(100,c.Fatigue+5*FieldArmy.Rules.Stamina);
                AddFieldEffort(c,Rules.Service.MealPerAttack);
                float practice=(Studied(c,"drill")?.36f:.22f)*(1-f.Drill/20);
                f.Drill=Math.Min(20,f.Drill+Math.Max(0,practice));
                if(c.Id==w.Officer && f.Command<8 && w.Members.Count>1) f.Command=Math.Min(8,f.Command+practice*.25f);
                if(Rank(c)<SoldierRank.Veteran)AddExperience(c,.12f);
            }
            if(!second)continue;
            bool led=InCommand(c,w);
            // The combat census just refreshed roles. Check the sparse flag index
            // but read live health and captivity in case an earlier soldier fell.
            float baseMorale=Morale(c,StandardNear(c,_fieldStandards))+(led?7:0)+(Discipline(c)-50)*.24f+(w.Integrity-60)*.12f;
            bool recent=f.LastHit>0 && Tick-f.LastHit<Rules.TickRate*4;
            float recovery=led&&w.Ability==Signal.Inspire?4:led&&w.Trait==Temper.Inspiring?2.2f:1.5f;
            float shift=Math.Clamp((baseMorale-f.Resolve)*.12f,-3,recent?0:recovery);
            f.Resolve=FieldArmy.Rules.Morale==0 ? 100 : Math.Clamp(f.Resolve+shift*(shift<0?FieldArmy.Rules.Morale:1),0,100);
            if(led && recent && w.Members.Count>1)
            {
                var leader=State.Citizens[w.Officer].Field!;
                leader.Command=Math.Min(50,leader.Command+.025f*(1-leader.Command/50));
            }
            if(f.Resolve<FieldArmy.Rules.Routing*(led&&w.Ability==Signal.HoldFast?8:20) && (recent || w.Morale<35 && FindEnemy(c.Nation,c.Position,18,true)!=null))
            {
                var retreat=TacticalRetreat(c);
                f.Routed=true; f.Braced=f.ShieldUp=false;
                f.Post=retreat;
                w.Fill=true;
                FieldEvent(c,false);
                // A mass rout may need hundreds of long routes to a distant town.
                if(SliceDue)yield return 0;
            }
        }
        if(second && Tick%(Rules.TickRate*4)==0)
        {
            // Single ordered census instead of walking the entire world once per AI.
            var available=new List<Citizen>?[State.Nations.Count];
            foreach(var c in State.Citizens.Values)
            {
                if(c.Unit==null || !State.Nations[c.Nation].Computer || !FieldFit(c,c.Nation) ||
                    InWing(c)!=null || c.Order==Order.Explore || c.Field is {Routed:true} || c.GuardDestination!=0)continue;
                (available[c.Nation]??=[]).Add(c);
            }
            foreach(var n in State.Nations.Where(n=>n.Computer&&!n.Administration.Paused))
            {
                if (SliceDue) yield return 0;
                var ready=available[n.Id]?.ToArray()??[];
                if(ready.Length==0)continue;
                ProvisionFieldWeapons(n,ready);
                if(n.Amount(Resource.Food)>70&&n.Amount(Resource.Gold)>50&&
                    ready.FirstOrDefault(c=>c.Unit==UnitKind.Scout&&!Rider(c)&&!c.Moving&&RefitSite(c)!=null) is {} scout)
                    TrainMount(scout);
                foreach(var cluster in ready.GroupBy(c=>((int)Math.Floor(c.Position.X/36),(int)Math.Floor(c.Position.Y/36))))
                {
                    if(SliceDue)yield return 0;
                    if(FindEnemy(n.Id,cluster.First().Position,32,true)!=null)
                        MusterDefence(n.Id,cluster);
                }
            }
        }
        foreach(var w in FieldArmy.Wings.Values)
        {
            if (SliceDue) yield return 0;
            if(w.Until<=Tick)w.Ability=null;
            if(w.Bombard is not null && (w.BombardUntil<=Tick || !Ranks(w).Any(c=>c.Field!.SalvoDue==w.BombardUntil)))
                w.Bombard=null;
            if(w.Fire==FireRule.Volley&&Tick>w.Volley)w.Volley=Tick+Rules.TickRate*2;
            if(!second)continue;
            var ranks=Ranks(w).ToArray();
            if(ranks.Length==0)continue;
            MeasureRanks(w,ranks);
            if(w.Action==Manoeuvre.Charge&&w.Focus>0&&State.Citizens.TryGetValue(w.Focus,out var mark)&&
                LegalMark(w.Nation,mark)&&w.Target.DistanceTo(mark.Position)>5&&w.Centre.DistanceTo(mark.Position)<w.Radius)
                foreach(var step in DeploymentSteps(w,new(w.Plan with {Facing=UnitVector(mark.Position-w.Centre)},mark.Position,w.Action),[]))yield return step;
            if (w.Fill && FieldArmy.Rules.CloseGaps && w.Front.Count>0 && w.Action is Manoeuvre.Advance or Manoeuvre.Move or Manoeuvre.Regroup or Manoeuvre.Stop)
                foreach(var step in CloseFiles(w,ranks))yield return step;
            else if(w.Fill && w.Front.Count==0 && FieldArmy.Rules.Reform && w.Action is Manoeuvre.Advance or Manoeuvre.Move or Manoeuvre.Regroup or Manoeuvre.March or Manoeuvre.FallBack)
                foreach(var step in DeploymentSteps(w,new(w.Plan,w.Target,w.Action),[]))yield return step;
            if(FieldArmy.Rules.Routing>0 && FieldArmy.Rules.Morale>0)
                foreach(var step in ReviewBreak(w,ranks))yield return step;
            ReviewOrders(w,ranks);
            if(w.Delegate==Delegation.Manual && State.Nations[w.Nation].Computer &&
                w.Action==Manoeuvre.Await && Tick%(4*Rules.TickRate)==0 && FieldEnemy(w,28)!=null)
                DelegateWing(w,w.Reserve?Delegation.HoldReserve:w.Number==9 && w.Link!=0?
                    Delegation.ProtectCommander:Delegation.Automatic);
            if(Tick>=w.Review && (w.Delegate!=Delegation.Manual||w.Skirmish||w.RulesEnabled && w.Rules.Count>0 ||
                w.Bearing is Bearing.Threat or Bearing.Automatic or Bearing.Enemy or Bearing.Selected))
                foreach(var step in DecisionSteps(w,ranks))yield return step;
        }
    }

    private void MeasureRanks(Wing w,Citizen[] ranks)
    {
        // Match Average(float)'s double accumulators and conversion order.
        // Transit is a sum of Points and must retain its single precision.
        double x=0,y=0,resolve=0,fatigue=0,discipline=0;
        Point transit=default;
        bool commanded=false,fighting=false;
        foreach(var c in ranks)
        {
            var f=c.Field!;
            x+=c.Position.X;
            y+=c.Position.Y;
            resolve+=f.Resolve;
            fatigue+=c.Fatigue;
            discipline+=Discipline(c);
            if(f.Post is {} p)transit+=c.Position-p;
            commanded|=c.Id==w.Officer && !f.Routed;
            fighting|=c.Activity==Activity.Fighting;
        }
        int count=ranks.Length;
        w.Centre=new((float)(x/count),(float)(y/count));
        w.Morale=(float)(resolve/count);
        w.Stamina=100-(float)(fatigue/count);
        w.Discipline=(float)(discipline/count);
        transit*=1f/count;
        float spread=3+w.Discipline*.045f;
        double integrity=0;
        foreach(var c in ranks)
        {
            var f=c.Field!;
            if(f.Routed || f.Post is not {} post)continue;
            integrity+=Math.Clamp(1-(c.Position-post-transit).Length/spread,0,1)*
                (.75f+.25f*Math.Max(0,Dot(f.Facing,f.Aim)));
        }
        w.Integrity=100*(float)(integrity/count);
        if(!commanded)Appoint(w);
        if(w.Exercising && (w.Stamina<28 || fighting))w.Exercising=false;
    }

    private Point TacticalRetreat(Citizen c)
    {
        _fieldDispatch=true;
        try
        {
            var slot=TacticalOrder(c.Nation,[c.Id],Tactic.Retreat,default,new()).First();
            if(slot.Accepted)return slot.Position;
            var foe=FindEnemy(c.Nation,c.Position,12,true);
            Point safe=AccessiblePoint(c.Nation,c.Position+UnitVector(c.Position-(foe?.Position??c.Position+c.Field!.Facing))*12,4,c.Position);
            TacticalOrder(c.Nation,[c.Id],Tactic.Move,safe,new());
            return safe;
        }
        finally{_fieldDispatch=false;}
    }

    // The officer proposes one order and waits for its result. Even an
    // entirely blocked deployment can yield before a fallback is attempted.
    private sealed record FieldDecision(Disposition? Order,string Reason)
    {
        public bool Accepted {get;set;}
    }

    private IEnumerable<byte> DecisionSteps(Wing w,Citizen[] ranks)
    {
        foreach(var request in Decisions(w,ranks))
        {
            if(request.Order is {} order)
            {
                var slots=new List<TacticalSlot>();
                foreach(var step in DeploymentSteps(w,order,slots))yield return step;
                request.Accepted=slots.Any(s=>s.Accepted);
            }
            else request.Accepted=true;
            w.Decision=request.Accepted?request.Reason:"Route unavailable";
        }
    }

    private IEnumerable<FieldDecision> Decisions(Wing w,Citizen[] ranks)
    {
        var rules=FieldArmy.Rules;
        bool cpu=State.Nations[w.Nation].Computer;
        bool adaptive=rules.AdaptTactics && (!cpu || rules.Difficulty!=FieldDifficulty.Apprentice);
        int interval=rules.ReviewSeconds+(cpu?rules.Difficulty switch{
            FieldDifficulty.Apprentice=>2,FieldDifficulty.Veteran=>-1,_=>0}:0);
        w.Review=Tick+Rules.TickRate*Math.Clamp(interval,1,8);
        if(w.DisorderedUntil>Tick || w.RuleHoldUntil>Tick || w.ResumeMode!=Delegation.Manual)yield break;
        var mode=w.Skirmish?Delegation.Skirmish:w.Delegate;
        if(mode==Delegation.Manual && (Tick<w.RuleReady || ranks.Any(c=>c.Orders.Count>0)))yield break;
        if(w.Action==Manoeuvre.Resupply && ranks.Any(c=>c.Moving && c.Tactics?.Action==Tactic.Resupply &&
            (!cpu || NeedsArrows(c) || HasLocalInventories && (NeedsRepair(c) || c.Rations<PackTarget(c)-.001f))))yield break;
        if(mode==Delegation.Manual && w.Action is Manoeuvre.Move or Manoeuvre.March or Manoeuvre.Retreat or Manoeuvre.FallBack &&
            ranks.Any(c=>c.Moving))yield break;

        var orders=w.Orders;
        var enemy=mode==Delegation.Pursue?PursuitTarget(w):FieldEnemy(w,w.Radius);
        var linked=FieldArmy.Wings.GetValueOrDefault(w.Link);
        if(linked==w || linked?.Nation!=w.Nation)linked=null;
        if(enemy!=null)w.LastContact=Tick;
        var danger=enemy?.Position??w.Centre+w.Plan.Facing;
        var toward=UnitVector(danger-w.Centre);
        var gap=enemy==null?float.MaxValue:w.Centre.DistanceTo(danger);
        var guns=ranks.Where(Bow).ToArray();
        bool ranged=guns.Length>ranks.Length/2;
        float ammo=guns.Length==0?100:guns.Average(c=>c.Unit==UnitKind.Slinger?100f:100f*Arrows(c)/Quiver);
        float days=HasLocalInventories?ranks.Average(FieldDays):float.MaxValue;
        bool hungry=ranks.Count(c=>c.ShortMeals>0)>ranks.Length/3 || days<.5f;
        var doctrine=State.Nations[w.Nation].Profile?.Doctrine;
        var plan=w.Plan;
        if(enemy!=null && (mode!=Delegation.Manual || w.Bearing is not (Bearing.Manual or Bearing.Maintain)) &&
            Dot(plan.Facing,toward)<.89f)plan=plan with {Facing=toward};

        FieldDecision OrderWing(Manoeuvre act,Point to,string reason)
        {
            if(mode!=Delegation.Manual && act is not (Manoeuvre.Retreat or Manoeuvre.Resupply))
            {
                float radius=mode==Delegation.Pursue?Math.Min(w.Radius,orders.Pursuit):w.Radius;
                if(to.DistanceTo(w.Station)>radius)to=w.Station+UnitVector(to-w.Station)*radius;
                if(act==Manoeuvre.Charge && (!orders.BreakRanks || danger.DistanceTo(w.Station)>radius))
                    act=Manoeuvre.Advance;
            }
            if(act!=Manoeuvre.Resupply && w.Action==act && plan==w.Plan && w.Target.DistanceTo(to)<2 &&
                (ranks.Any(c=>c.Moving) || act==Manoeuvre.Stop || w.Centre.DistanceTo(to)<3))
                return new(null,reason);
            return new(new(plan,to,act),reason);
        }

        if(w.RulesEnabled && Tick>=w.RuleReady && w.Rules.Count>0)
        {
            bool applied=false;
            foreach(var rule in ApplyFieldRules(w,ranks,linked,enemy,gap,toward,ammo,days,hungry,OrderWing))
            {
                yield return rule;
                applied=rule.Accepted;
            }
            if(applied)yield break;
        }

        if(mode==Delegation.Manual)
        {
            if(plan!=w.Plan)yield return OrderWing(Manoeuvre.Regroup,w.Centre,"Facing contact");
            yield break;
        }

        // The national planner cannot use delegated troops. Include the
        // reserve and guards when standing down after the last contact, but
        // honour a current relief commitment or the linked front's request.
        if(cpu && enemy==null && Tick-w.LastContact>Rules.TickRate*4 &&
            w.CommittedUntil<=Tick && !(linked?.AssistanceUntil>Tick) &&
            !(linked?.LastContact>Tick-Rules.TickRate*4) &&
            !(w.Action==Manoeuvre.Retreat && ranks.Any(c=>c.Moving)))
        {
            foreach(var c in ranks)RelieveFieldOrder(c);
            yield break;
        }

        if(w.Officer==0 || !State.Citizens.TryGetValue(w.Officer,out var officer) ||
            officer.Field is not {Routed:false,Captor:<0} || officer.Field.Stagger>Tick)yield break;
        if(officer.Position.DistanceTo(w.Centre)>CommandRange(officer)+w.Plan.Interval*w.Plan.Frontage(ranks.Length)/2 &&
            gap>8 && w.Action!=Manoeuvre.Retreat)
        {
            yield return OrderWing(Manoeuvre.Regroup,w.Centre,"Regaining contact with the officer");
            yield break;
        }
        if(w.RecoverUntil>Tick && gap>6)yield break;
        if(w.Succession>0 && Tick-w.Succession<Rules.TickRate*3 && gap>5)
        {
            yield return OrderWing(Manoeuvre.Regroup,w.Centre,"Rallying under the successor");
            yield break;
        }

        var lowAmmo=ranged && ammo<15;
        bool lowFood=days<orders.Rations+(w.Trait==Temper.Logistician?1:0);
        if((lowAmmo||lowFood) && gap>5 && (Tick>=w.RuleReady ||
            lowAmmo && w.Action is not (Manoeuvre.Resupply or Manoeuvre.Retreat)))
        {
            w.RuleReady=Tick+Rules.TickRate*8;
            var resupply=OrderWing(Manoeuvre.Resupply,w.Centre,lowAmmo?"Replenishing ammunition":"Seeking provisions");
            yield return resupply;
            if(resupply.Accepted)yield break;
        }

        int retire=orders.Morale+(w.Trait==Temper.Cautious?12:w.Trait==Temper.Bold?-8:0);
        bool vulnerable=w.Morale<retire || w.Stamina<orders.Stamina || w.StrengthPercent<orders.Strength ||
            hungry && (w.Morale<55 || w.Trait==Temper.Logistician) || ranged && ammo<5;
        if(vulnerable && orders.Withdraw)
        {
            if(orders.AskForHelp)RequestRelief(w);
            if(w.Action==Manoeuvre.Retreat && ranks.Any(c=>c.Moving))yield break;
            var retreat=OrderWing(Manoeuvre.Retreat,w.ReserveAt,"Withdrawing to recover");
            yield return retreat;
            if(!retreat.Accepted)
                yield return OrderWing(Manoeuvre.FallBack,w.ReserveAt,"Returning to the fallback point");
            w.RecoverUntil=Tick+Rules.TickRate*8;
            yield break;
        }

        if(mode==Delegation.HoldReserve)
        {
            yield return ReviewReserve(w,linked,OrderWing);
            yield break;
        }
        if(mode is Delegation.ProtectArchers or Delegation.SupportInfantry or Delegation.Reinforce or Delegation.ProtectCommander or Delegation.ProtectSupplies)
        {
            if(CoverFormation(w,linked,mode,toward,OrderWing) is {} cover)yield return cover;
            yield break;
        }
        if(enemy==null)
        {
            if(mode is Delegation.Pursue or Delegation.DefendArea or Delegation.Defensive ||
                w.Centre.DistanceTo(w.Station)>w.Radius)
                yield return OrderWing(Manoeuvre.Regroup,w.Station,"Returning to station");
            yield break;
        }

        bool horse=ranks.Any(Rider);
        bool pikes=ranks.Any(Pole);
        bool shield=ranks.Any(Shield);
        bool automatic=mode==Delegation.Automatic;
        if(automatic)
        {
            bool opportunity=enemy.Field is {Routed:true} || enemy.Health<Rules.Units[enemy.Unit!.Value].Health*.45f ||
                enemy.Fatigue>70 || enemy.Field is {Braced:false} && Bow(enemy) && gap<14;
            mode=doctrine switch
            {
                MilitaryDoctrine.Fortress=>Delegation.Defensive,
                MilitaryDoctrine.Raider=>Delegation.Harass,
                MilitaryDoctrine.Blitzkrieg=>ranged?Delegation.Skirmish:Delegation.Aggressive,
                MilitaryDoctrine.Attrition=>lowFood || w.Stamina<45 || !opportunity?Delegation.Defensive:Delegation.Independent,
                MilitaryDoctrine.DefensiveOpportunist=>opportunity && gap<18?Delegation.Aggressive:Delegation.Defensive,
                MilitaryDoctrine.Imperial=>ranged && linked!=null?Delegation.SupportInfantry:Delegation.Independent,
                MilitaryDoctrine.ProfessionalArmy=>Delegation.Independent,
                _=>w.Trait==Temper.Bold?Delegation.Aggressive:Delegation.Independent
            };
            if(orders.Aggression>=80 && !ranged)mode=Delegation.Aggressive;
            if(orders.Aggression<=20)mode=Delegation.Cautious;
            if(ranged && mode is Delegation.Independent or Delegation.Aggressive)mode=Delegation.Skirmish;
            if(ranged && w.Fire==FireRule.Free)
            {
                if(ammo<35 || doctrine==MilitaryDoctrine.Attrition)SetFire(w,FireRule.Controlled);
                else if(doctrine is MilitaryDoctrine.ProfessionalArmy or MilitaryDoctrine.Imperial)SetFire(w,FireRule.Volley);
            }
            if(mode==Delegation.SupportInfantry)
            {
                if(CoverFormation(w,linked,mode,toward,OrderWing) is {} cover)yield return cover;
                yield break;
            }
            if(w.Action is not (Manoeuvre.Await or Manoeuvre.Regroup or Manoeuvre.Charge) &&
                (doctrine==MilitaryDoctrine.ProfessionalArmy || w.Trait==Temper.Methodical) &&
                w.Integrity<35 && gap>12 && !ranks.Any(c=>c.Moving))
            {
                yield return OrderWing(Manoeuvre.Regroup,w.Centre,"Restoring the line");
                yield break;
            }
        }
        if(mode==Delegation.Cautious && gap<15 && LocalOutnumbered(w,ranks.Length))
        {
            yield return OrderWing(Manoeuvre.FallBack,w.Centre-toward*7,"Yielding ground to a larger force");
            yield break;
        }

        bool canTurn=horse && !ranged && mode is Delegation.Independent or Delegation.Aggressive or Delegation.Harass;
        if(adaptive && canTurn && gap>8 && gap<(w.Trait==Temper.Horseman?36:29) && w.Stamina>42 &&
            enemy.Field is {Braced:true} defence && Dot(defence.Facing,toward)<-.48f)
        {
            var edge=new Point(-toward.Y,toward.X)*(w.Id%2==0?1:-1);
            for(int sign=1;sign>=-1;sign-=2)
            {
                var flank=danger+edge*(Math.Min(14,gap)*sign)-toward*2;
                if(flank.DistanceTo(w.Station)>w.Radius || !Terrain.Walkable(flank) || Terrain.Slope(flank)>.7f ||
                    BlocksMovement(w.Nation,flank) || !SameShore(w.Centre,flank))continue;
                plan=plan with {Shape=Formation.Wedge,Facing=UnitVector(flank-w.Centre)};
                var turn=OrderWing(Manoeuvre.Advance,flank,"Turning the spear line");
                yield return turn;
                if(turn.Accepted)yield break;
            }
            yield return OrderWing(Manoeuvre.Regroup,w.Centre,"No safe lane past braced spears");
            yield break;
        }

        if(pikes && gap<18)
        {
            plan=plan with {Shape=adaptive && Rider(enemy) && ranks.Length>=12 && (!HasAges||CurrentAge(w.Nation)>=4)
                ?Formation.PikeSquare:Formation.Phalanx};
            w.Brace=true;
            if(Rider(enemy)&&gap<13)
            {
                yield return OrderWing(Manoeuvre.Regroup,w.Centre,"Bracing for horse");
                yield break;
            }
        }
        else if(horse && !ranged)plan=plan with {Shape=Formation.Wedge};
        else if(shield)plan=plan with {Shape=adaptive && Bow(enemy) && gap>8 && ranks.Length>=8 &&
            (!HasAges||CurrentAge(w.Nation)>=4)?Formation.Testudo:Formation.ShieldWall};
        else if(guns.Length>0)plan=plan with {Shape=Formation.Loose};

        if(mode is Delegation.Skirmish or Delegation.Harass && guns.Length>0)
        {
            float reach=guns.Average(AttackRange);
            if(gap<reach*.55f)yield return OrderWing(Manoeuvre.FallBack,w.Centre-toward*7,"Opening distance");
            else if(gap>reach*.94f)yield return OrderWing(Manoeuvre.Advance,danger-toward*reach*.77f,"Closing to range");
            else if(w.Action!=Manoeuvre.Regroup || ranks.Any(c=>c.Moving) && w.Target.DistanceTo(w.Centre)>4)
                yield return OrderWing(Manoeuvre.Regroup,w.Centre,"Firing line");
        }
        else if(mode is Delegation.Defensive or Delegation.DefendArea || mode==Delegation.Cautious && (gap>12||w.Morale<65))
        {
            Point position=w.Station;
            if(adaptive && automatic && (doctrine==MilitaryDoctrine.Fortress || cpu && rules.Difficulty==FieldDifficulty.Veteran) && gap>10)
                position=DefensiveGround(w,toward);
            yield return OrderWing(Manoeuvre.Regroup,position,"Guarding station");
        }
        else if(mode==Delegation.Harass && (w.Stamina<55 || gap<4 || w.HarassUntil>Tick))
        {
            if(w.HarassUntil<=Tick)w.HarassUntil=Tick+Rules.TickRate*5;
            yield return OrderWing(Manoeuvre.FallBack,w.Station,"Breaking contact");
        }
        else if(mode is Delegation.Aggressive or Delegation.Pursue || horse)
            yield return OrderWing(Manoeuvre.Charge,danger,"Pressing attack");
        else if(automatic && doctrine==MilitaryDoctrine.Imperial && linked!=null && linked.Integrity<45 && gap>8)
            yield return OrderWing(Manoeuvre.Regroup,linked.Centre-toward*4,"Waiting for the supporting line");
        else yield return OrderWing(Manoeuvre.Advance,danger-toward*1.5f,"Advancing in order");
    }
}
