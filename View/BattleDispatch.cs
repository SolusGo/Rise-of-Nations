using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void IssueField(int branch,int i)
    {
        if(branch==0)
        {
            if(i==8)ArmyDesk();else if(i==9)FieldLens();else DrawBattleBar(i+1);
            return;
        }
        if(branch==6&&i==9){ArmyDesk();return;}
        CancelField();
        _repeat=branch*100+i;
        var active=MarkedWings();
        if(active.Length==0){Note("Select a formation first");return;}
        List<FieldRequest> batch=[];
        int accepted=0,failed=0;
        string? warning=null;
        foreach(var w in active)
        {
            if(Unavailable(w,branch,i) is {} why){warning=why;failed+=w.Members.Count;continue;}
            var draft=Draft(w);
            var plan=_planning?draft.Plan:w.Plan;
            var here=_planning?draft.Target:w.Centre;
            if(_planning)
            {
                if(branch==6)
                {
                    var mode=i switch {5=>Delegation.ProtectArchers,6=>Delegation.Skirmish,7=>Delegation.HoldReserve,
                        8=>Delegation.Reinforce,_=>(Delegation)i};
                    Sim.FieldArmy.Deployment[w.Id]=draft with{AfterDeployment=mode};
                    accepted+=w.Members.Count;continue;
                }
                if(branch==4 && i is 0 or 1 or 2 or 4 or 5 or 6 or 9)
                {
                    Sim.FieldArmy.Deployment[w.Id]=i switch{
                        4 or 5=>draft with{AfterMelee=i==4},
                        6=>draft with{AfterBrace=!(draft.AfterBrace??w.Brace)},
                        _=>draft with{AfterFire=i==9?FireRule.Controlled:(FireRule)i,AfterMelee=false}
                    };
                    accepted+=w.Members.Count;continue;
                }
                if(branch==7||branch==8&&i>5||branch==4||branch==5&&i==7||branch==2&&i!=0)
                {warning="Leave planning for immediate orders";failed+=w.Members.Count;continue;}
            }
            void Send(Manoeuvre action,Point point)
            {
                var d=new Disposition(plan,point,action);
                if(_planning){Sim.FieldArmy.Deployment[w.Id]=FitRanks(w,draft with{Plan=plan,Target=point,Action=action});accepted+=w.Members.Count;return;}
                bool exercise=branch==8&&i==9&&!w.Exercising;
                batch.Add(new(w,d,slots=>{
                    accepted+=slots.Count(s=>s.Accepted);failed+=slots.Count(s=>!s.Accepted);
                    warning??=slots.FirstOrDefault(s=>!s.Accepted).Error;
                    if(exercise&&slots.Any(s=>s.Accepted))w.Exercising=true;
                }));
            }
            void Reform()=>Send(Manoeuvre.Regroup,here);
            if(branch==1)
            {
                var act=(Manoeuvre)(i+1);
                switch(act)
                {
                    case Manoeuvre.Follow: Send(act,here); break;
                    case Manoeuvre.Advance:
                        if(Sim.FieldEnemy(w) is {} foe)Send(act,foe.Position);
                        else _pointOrder="Advance";
                        break;
                    case Manoeuvre.FallBack: Send(act,here-plan.Facing*12);break;
                    case Manoeuvre.Stop:case Manoeuvre.Regroup: Send(act,here);break;
                    case Manoeuvre.Retreat when w.Refuge!=RetreatTo.Selected:Send(act,w.ReserveAt);break;
                    case Manoeuvre.Reserve: Send(act,w.ReserveAt); break;
                    default:_pointOrder=act.ToString();break;
                }
            }
            else if(branch==2)
            {
                if(i==0||i==5)_pointOrder=i==0?"Direction":"Face target";
                else if(i==4){plan=plan with {Facing=plan.Facing*-1};w.Bearing=Bearing.Maintain;Reform();}
                else
                {
                    w.Bearing=i switch {1=>Bearing.Enemy,2=>Bearing.Maintain,3=>Bearing.Threat,_=>Bearing.Automatic};
                    if(i!=2 && Sim.FieldEnemy(w) is {} foe){plan=plan with {Facing=Simulation.UnitVector(foe.Position-here)};Reform();}
                }
            }
            else if(branch==3||branch==8&&i<5)
            {
                plan=plan with {Shape=BattleShapes[i+(branch==3?0:10)],Width=0};
                Reform();
            }
            else if(branch==4)
            {
                if(i!=3)Sim.DelegateWing(w,Delegation.Manual);
                switch(i)
                {
                    case 0: case 1: case 2: case 9:Sim.SetFire(w,i==9?FireRule.Controlled:(FireRule)i);break;
                    case 3:_pointOrder="Focus";break;
                    case 4:case 5:w.Melee=i==4; if(i==5)Sim.SetFire(w,FireRule.Free);break;
                    case 6:w.Brace=!w.Brace;Send(Manoeuvre.Stop,here);break;
                    case 7:Send(Manoeuvre.Stop,here);break;
                    case 8:w.Skirmish=true;break;
                }
                if(i is 0 or 1 or 2 or 4 or 5 or 8 or 9)
                    foreach(var c in Sim.Ranks(w)){c.Field!.UnderOrders=true;if(c.Field.Aim==default)c.Field.Aim=w.Plan.Facing;}
            }
            else if(branch==5)
            {
                int width=plan.Frontage(w.Members.Count);
                plan=i switch
                {
                    0=>plan with {Spacing=Math.Min(10,plan.Spacing+.35f)},1=>plan with {Spacing=Math.Max(1.15f,plan.Spacing-.25f)},
                    2=>plan with {Width=Math.Max(1,width*3/4)},3=>plan with {Width=Math.Min(w.Members.Count,width+Math.Max(1,width/3))},
                    4=>plan with {Spacing=1.15f,RankGap=1},6=>plan with {Facing=plan.Facing*-1},
                    8=>w.Original??plan,9=>plan with {Shape=Formation.Automatic,Width=0},_=>plan
                };
                if(i==7)w.Reverse=true;
                Reform();
            }
            else if(branch==6)
            {
                Sim.DelegateWing(w,i switch {5=>Delegation.ProtectArchers,6=>Delegation.Skirmish,7=>Delegation.HoldReserve,
                    8=>Delegation.Reinforce,_=>(Delegation)i});
            }
            else if(branch==7)
            {
                // An unavailable officer must not silence the rest of the selection.
                if(Sim.SignalOrder(w,(Core.Signal)i) is {} problem)
                {
                    warning??=problem;
                    failed+=w.Members.Count;
                }
                else accepted+=w.Members.Count;
            }
            else switch(i)
            {
                case 5:_pointOrder="Reserve point";break;
                case 6:
                    Send(Manoeuvre.Resupply,here);
                    break;
                case 7:case 8:
                    w.Packed=i==8;
                    w.PackUntil=Sim.Tick+Sim.Rules.TickRate*(w.Packed?2:3);
                    Send(Manoeuvre.Stop,here);
                    break;
                case 9:
                    Send(Manoeuvre.Stop,here);break;
            }
        }
        SendRanks(batch,()=>{
        Note(TreeOrders[branch][i]+(accepted>0?$"   ·   {accepted} assigned":"")+
            (failed>0?$"   ·   {failed} retained":"")+(warning!=null?"   ·   "+warning:""));
        if(branch==4&&i==6||branch==3&&i==1)
            _audio?.Battle(BattleCue.Brace,_view.Land.Ground(active[0].Centre,1),0);
        MilitaryVoice(branch==4||branch==1&&i==2?MilitaryReply.Attack:MilitaryReply.Move);
        DrawBattleBar(FieldPrefs.Sticky?branch:0);
        });
    }

    private void CancelField()
    {
        _battleStart=null;_pointOrder="";_deployment.Clear();_fieldRefresh=0;
        if(_ink!=null)_ink.Dirty=true;
    }

    private bool BattleMouse(InputEventMouseButton click)
    {
        if(click.ButtonIndex==MouseButton.Left&&click.Pressed)
        {
            if(_battleStart!=null){CancelField();return true;}
            if(_pointOrder=="")
            {
                foreach(var (box,id) in _standards)
                    if(box.HasPoint(click.Position)&&Sim.FieldArmy.Wings.TryGetValue(id,out var w))
                    {SelectWings([w],click.ShiftPressed);return true;}
                return false;
            }
        }
        else if(click.ButtonIndex!=MouseButton.Right)return false;
        var dest=Camera.PickGround(click.Position);
        if(dest==null){CancelField();return true;}
        if(click.Pressed&&click.ButtonIndex==MouseButton.Right)
        {
            _battleStart=dest;return true;
        }
        if(!click.Pressed&&_battleStart==null)return true;
        if(_pointOrder=="Focus" && PickCitizen(click.Position)==null && MarkedWings().Any(w=>Sim.Ranks(w).Any(c=>Simulation.ArmGroup(c)==7)))
        {
            foreach(var w in MarkedWings().Where(w=>Sim.Ranks(w).Any(c=>Simulation.ArmGroup(c)==7)))
                Note(Sim.OrderBombardment(w,dest.Value)??"Battery · one salvo on marked ground");
            CancelField();
            return true;
        }
        if(_pointOrder is "Face target" or "Focus" or "Charge")
        {
            var foe=PickCitizen(click.Position);
            if(foe==null||!Sim.LegalMark(0,foe))
            {
                if(_pointOrder!="Charge"){Note("Select a visible enemy soldier");_battleStart=null;return true;}
            }
            else dest=foe.Position;
        }
        PlaceRanks(dest.Value,false,click.CtrlPressed,click.ShiftPressed,PickCitizen(click.Position));
        CancelField();
        return true;
    }

    private void PlaceRanks(Point end,bool preview,bool flip,bool queue,Citizen? mark=null)
    {
        var wings=MarkedWings();
        if(wings.Length==0){if(!preview)Note("Select a formation first");return;}
        _deployment.Clear();_guides.Clear();_adapted=false;
        List<FieldRequest> batch=[];
        var placed=preview?_deployment:new List<TacticalSlot>();
        string command=_pointOrder;
        var start=_battleStart??end;
        var delta=end-start;
        bool drag=delta.Length>1.5f;
        var axis=drag?Simulation.UnitVector(delta):new Point(-wings[0].Plan.Facing.Y,wings[0].Plan.Facing.X);
        var face=new Point(axis.Y,-axis.X)*(flip?-1:1);
        var centre=drag?Point.Lerp(start,end,.5f):end;
        FormationPlan Design(Wing w)=>_planning?Draft(w).Plan:w.Plan;
        float total=wings.Sum(w=>Math.Max(1,Design(w).Frontage(w.Members.Count))*Design(w).Interval+3);
        float cursor=-(drag?delta.Length:total)*.5f;
        foreach(var w in wings)
        {
            var plan=Design(w);
            float portion=plan.Frontage(w.Members.Count)*plan.Interval+3;
            if(drag)portion*=delta.Length/total;
            var target=centre+axis*(cursor+portion*.5f);cursor+=portion;
            if(drag)plan=plan with {Facing=FieldPrefs.LockBearing?plan.Facing:face,Width=Math.Clamp(1+(int)(Math.Max(0,portion-2)/plan.Interval),1,w.Members.Count)};
            var act=Enum.TryParse<Manoeuvre>(_pointOrder,out var parsed)?parsed:Manoeuvre.Move;
            if(_pointOrder=="Reserve point")
            {
                if(!preview)
                {
                    if(_planning)Sim.FieldArmy.Deployment[w.Id]=Draft(w) with{ReservePoint=end};
                    else Sim.MarkReserve(w,end);
                }
                continue;
            }
            if(_pointOrder=="Focus")
            {
                if(!preview && mark!=null){w.Focus=mark.Id;Sim.DelegateWing(w,Delegation.Manual);foreach(var c in Sim.Ranks(w))c.Field!.UnderOrders=true;}
                continue;
            }
            if(_pointOrder is "Direction" or "Face target")
            {plan=plan with {Facing=Simulation.UnitVector(end-w.Centre)};target=w.Centre;act=Manoeuvre.Regroup;}
            if(act==Manoeuvre.Charge)plan=plan with {Facing=Simulation.UnitVector(target-w.Centre)};
            var d=FitRanks(w,_planning?Draft(w) with{Plan=plan,Target=target,Action=act}:new Disposition(plan,target,act));
            _guides.Add((d.Target,d.Plan,w.Members.Count));
            bool stage=_planning&&!preview;
            if(preview||stage)
            {
                var slots=Sim.Deploy(w,d,true,queue:queue);
                placed.AddRange(slots);
                if(stage&&slots.Any(s=>s.Accepted))Sim.FieldArmy.Deployment[w.Id]=d;
            }
            else batch.Add(new(w,d,slots=>{
                placed.AddRange(slots);
                if(!slots.Any(s=>s.Accepted))return;
                if(mark!=null&&Sim.LegalMark(0,mark)&&(command is "Charge" or "Face target"))w.Focus=mark.Id;
                if(command is "Face target" or "Direction")w.Bearing=command=="Direction"?Bearing.Manual:Bearing.Selected;
            },queue));
        }
        if(preview)return;
        SendRanks(batch,()=>{
            Note((_adapted?"Adjusted to terrain   ·   ":"")+(_planning?"Staged ":"")+(command==""?"Move":command)+$"   ·   {placed.Count(s=>s.Accepted)} positions   ·   {placed.Count(s=>s.Adjusted)} adjusted   ·   {placed.Count(s=>!s.Accepted)} blocked");
            MilitaryVoice(command=="Charge"?MilitaryReply.Attack:MilitaryReply.Move);
            if(_planning)DrawBattleBar(_branch);
        });
    }

    private void ExecuteField()
    {
        List<FieldRequest> batch=[];
        int count=0;
        foreach(var (id,d) in Sim.FieldArmy.Deployment.ToArray())
            if(Sim.FieldArmy.Wings.TryGetValue(id,out var w)&&w.Nation==0)
            batch.Add(new(w,d,slots=>{
                count+=slots.Count(s=>s.Accepted);
                if(slots.All(s=>s.Accepted)&&slots.Count>0)
                {
                    Sim.FieldArmy.Deployment.Remove(id);
                    if(d.AfterBrace is bool brace)w.Brace=brace;
                    if(d.AfterFire is {} fire)Sim.SetFire(w,fire);
                    if(d.AfterMelee is bool melee)w.Melee=melee;
                    if(d.AfterDeployment is {} mode && mode!=Delegation.Manual)
                    {
                        Sim.DelegateWing(w,mode);
                        w.Station=d.Target;
                        if(w.Reserve)w.ReserveAt=d.Target;
                    }
                    if(d.ReservePoint is {} point)Sim.MarkReserve(w,point);
                }
            }));
        SendRanks(batch,()=>{
            _planning=false;
            Note($"{count} assigned   ·   {Sim.FieldArmy.Deployment.Count} unresolved groups");
            DrawBattleBar(0);
        });
    }

    private float _paintAt;
    private readonly Dictionary<int,(long Tick, int Revision, Disposition Order, int Count, List<TacticalSlot> Slots)> _plannedSlots=[];
    private List<TacticalSlot> PlannedSlots(Wing wing,Disposition order)
    {
        if(_plannedSlots.TryGetValue(wing.Id,out var cached) && cached.Tick==Sim.Tick &&
            cached.Revision==Sim.State.RoadRevision && cached.Order==order && cached.Count==wing.Members.Count)
            return cached.Slots;
        if(_plannedSlots.Count>256)_plannedSlots.Clear();
        var slots=Sim.Deploy(wing,order,true);
        _plannedSlots[wing.Id]=(Sim.Tick,Sim.State.RoadRevision,order,wing.Members.Count,slots);
        return slots;
    }
    private void PaintField(CommandCanvas d)
    {
        if(Sim.TickInProgress||_fieldWork!=null)return;
        _standards.Clear();
        var font=ThemeDB.FallbackFont;
        var screen=GetViewport().GetVisibleRect();
        if(_battleStart is {} start && Camera.PickGround(GetViewport().GetMousePosition()) is {} end)
        {
            if(_clock>=_paintAt){PlaceRanks(end,true,Input.IsKeyPressed(Key.Ctrl),false);_paintAt=_clock+.06f;}
            var a=Project(start);var b=Project(end);
            d.DrawLine(a,b,Ui.Gold,2);
            var mid=(a+b)*.5f;
            d.DrawString(font,mid+new Vector2(6,-16),$"{start.DistanceTo(end):0.#} m   ·   {_deployment.Count(s=>s.Accepted)} ready   ·   {_deployment.Count(s=>!s.Accepted)} blocked",fontSize:15,modulate:Ui.Gold);
            foreach(var guide in _guides)DrawRankGuide(d,guide.Centre,guide.Plan,guide.Count,Ui.Gold,true);
            if(_adapted)d.DrawString(font,mid+new Vector2(6,-35),"Adapted to terrain",fontSize:14,modulate:Ui.Gold);
            foreach(var slot in _deployment)
            {
                var at=Project(slot.Position);
                if(!screen.HasPoint(at))continue;
                var shade=new Color(slot.Accepted?slot.Adjusted?Ui.Gold:Jade:Ui.Red,FieldPrefs.Opacity*.01f);
                if(FieldPrefs.RoleMarkers && _deployment.Count<=350 && Sim.State.Citizens.TryGetValue(slot.Id,out var c))
                {
                    var symbol=c.Id==Sim.InWing(c)?.Officer?"★":Simulation.ArmGroup(c) switch
                    {2=>"↑",3 or 4=>"◆",5=>"▲",7=>"⊕",9=>"✚",_=>"■"};
                    d.DrawString(font,at+new Vector2(-5,5),slot.Accepted?symbol:"×",fontSize:14,modulate:shade);
                }
                else d.DrawCircle(at,3,shade);
            }
        }
        foreach(var w in Sim.FieldArmy.Wings.Values)
        {
            bool own=w.Nation==0;
            bool selected=own&&w.Members.Any(Soldiers.Contains);
            var colour=own?Livery[Math.Abs(w.Colour%6)]:Ui.Red;
            if(selected && _battleStart==null)
            {
                if(w.Action is not (Manoeuvre.Await or Manoeuvre.Stop or Manoeuvre.Follow or Manoeuvre.Resupply))
                    DrawRankGuide(d,w.Target,w.Plan,w.Members.Count,colour,false);
                if(FieldPrefs.Supports)
                {
                    if(w.Reserve)d.DrawCircle(Project(w.ReserveAt),12,colour,false,2);
                    if(Sim.FieldArmy.Wings.GetValueOrDefault(w.Link) is {Nation:0} partner)
                        d.DrawDashedLine(Project(w.Centre),Project(partner.Centre),new Color(colour,.7f),1.5f);
                }
                if(Sim.State.Citizens.TryGetValue(w.Officer,out var leader))
                {
                    if(FieldPrefs.Routes && leader.Moving)
                    {
                        var prev=Project(leader.Position);
                        for(int j=leader.Waypoint;j<Math.Min(leader.Path.Count,leader.Waypoint+48);j++)
                        {
                            var next=Project(leader.Path[j]);
                            d.DrawLine(prev,next,w.Action==Manoeuvre.Charge?Ui.Red:colour,2);prev=next;
                        }
                    }
                    if(FieldPrefs.Reach)
                    {
                        float range=Sim.AttackRange(leader);
                        if(range>0)d.DrawArc(Project(leader.Position),Project(leader.Position+new Point(range,0)).DistanceTo(Project(leader.Position)),0,Mathf.Tau,48,Ui.Gold);
                    }
                }
            }
            if(own && w.Bombard is {} impact)
            {
                d.DrawCircle(Project(impact),Math.Max(6,Project(impact).DistanceTo(Project(impact+new Point(2.8f,0)))),Ui.Red,false,2);
                d.DrawLine(Project(w.Centre),Project(impact),Ui.Gold,1);
            }
            if(selected&&FieldPrefs.Posts)
                foreach(var c in Sim.Ranks(w))
                    if(c.Field?.Post is {} p&&screen.HasPoint(Project(p)))d.DrawCircle(Project(p),3,new Color(colour,FieldPrefs.Opacity*.01f),false,1.3f);
            if(own&&_planning&&Sim.FieldArmy.Deployment.TryGetValue(w.Id,out var order))
                foreach(var slot in PlannedSlots(w,order))
                {
                    var centre=Project(slot.Position);
                    if(screen.HasPoint(centre))d.DrawCircle(centre,3,slot.Accepted?Frost:Ui.Red);
                }
            if(_battleStart!=null||!FieldPrefs.Banners||!own&&!Sim.MayFight(0,w.Nation))continue;
            Point pos=w.Centre;
            string caption=$"{w.Icon}  {w.Number}   {w.Name}   {w.Members.Count}";
            if(!own)
            {
                int seen=0;
                foreach(var soldier in Sim.Ranks(w))
                {
                    if(!Sim.CanSeeCitizen(0,soldier)) continue;
                    if(seen==0)pos=soldier.Position;
                    seen++;
                }
                if(seen==0)continue;
                caption=$"{w.Plan.Shape}   ·   {seen} seen";
            }
            var at=Project(pos)+new Vector2(0,-52);
            if(!screen.HasPoint(at))continue;
            var rect=new Rect2(at-new Vector2(68,11),new Vector2(136,25));
            for(int attempt=0;attempt<6 && _standards.Any(s=>s.Box.Grow(3).Intersects(rect));attempt++)
                rect.Position-=new Vector2(0,30);
            if(rect.Position.Y<108)continue;
            d.DrawLine(rect.GetCenter(),Project(pos),new Color(colour,.36f),1);
            d.DrawRect(rect,Ink);d.DrawRect(rect,colour,false,selected?2:1);
            d.DrawString(font,rect.Position+new Vector2(5,17),caption,HorizontalAlignment.Center,126,13,colour);
            if(own)
            {
                _standards.Add((rect,w.Id));
                if(selected && FieldPrefs.Officers && Sim.State.Citizens.TryGetValue(w.Officer,out var officer))
                {
                    var centre=Project(officer.Position);
                    d.DrawArc(centre,9,0,Mathf.Tau,6,colour,2);
                    if(FieldPrefs.Reach||HeldKey("Ranges"))d.DrawArc(centre,Project(officer.Position+new Point(Sim.CommandRange(officer),0)).DistanceTo(centre),0,Mathf.Tau,48,colour);
                }
                if(FieldPrefs.Readiness)
                {
                    d.DrawLine(rect.Position+new Vector2(1,24),rect.Position+new Vector2(1+134*w.Morale/100,24),w.Morale<35?Ui.Red:Jade,2);
                    d.DrawLine(rect.Position+new Vector2(1,27),rect.Position+new Vector2(1+134*w.Integrity/100,27),colour,2);
                    if(rect.HasPoint(GetViewport().GetMousePosition()))
                        d.DrawString(font,rect.Position-new Vector2(0,6),$"{w.Action}   M {w.Morale:0}   S {w.Stamina:0}   I {w.Integrity:0}",fontSize:13,modulate:Ui.Paper);
                }
                if(selected)d.DrawLine(Project(pos),Project(pos+w.Plan.Facing*3),colour,2);
            }
        }
    }
}
