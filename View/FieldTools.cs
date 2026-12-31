using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private int _lastBattleId;
    private string WingReadout(Wing w,bool detail=true)
    {
        var group=Sim.Ranks(w).ToArray();
        if(group.Length==0)return w.Name;
        int waiting=group.Count(c=>c.Moving);
        int health=(int)group.Average(c=>100*c.Health/Sim.Rules.Units[c.Unit!.Value].Health);
        var name=Sim.State.Citizens.GetValueOrDefault(w.Officer)?.PersonalName??"Vacant";
        return $"{w.Icon} {w.Name}  {group.Length}/{w.MusterStrength}  ·  {w.Action}  ·  {name}\n"+
            $"Health {health}%   Morale {w.Morale:0}   Stamina {w.Stamina:0}   Integrity {w.Integrity:0}%\n"+
            $"{waiting} moving   ·   {group.Count(c=>c.Field!.Routed)} routing   ·   {w.Delegate}\n"+
            (detail?Sim.FieldSummary(w)+"\n":"")+w.Decision;
    }

    private void FieldTools()
    {
        var body=CampaignPanel("Field command   /   Quick actions",442,266);
        var top=Flow(body);
        Chip(top,"Return",CloseOverlay);
        Chip(top,"Army",()=>ArmyDesk());
        Chip(top,"Rules & layers",FieldSettings);
        Chip(top,"Stop tracking",EndTracking).Disabled=!_tracking;
        var rows=AdministrationRows(body);
        var active=MarkedWings();
        var group=active.FirstOrDefault();
        var camera=Flow(rows);
        Chip(camera,"Follow formation",()=>{
            CloseOverlay(); EndTracking();_followFormation=group!.Id;Camera.Track(group.Centre,true);
        }).Disabled=group==null;
        Chip(camera,"Follow officer",()=>{CloseOverlay();EndTracking();_followCitizen=group!.Officer;}).Disabled=group==null||group.Officer==0;
        Chip(camera,"Follow selection",()=>{CloseOverlay();EndTracking();ToggleTracking();}).Disabled=Soldiers.Count==0;
        var battles=Sim.State.ActiveBattles.Values.Where(b=>b.First.Nation==0||b.Second.Nation==0||
            Sim.VisibilityAt(0,b.Position)==Sight.Visible).OrderBy(b=>b.Id).ToArray();
        void Visit(Engagement b){CloseOverlay();_lastBattleId=b.Id;Camera.Focus(b.Position);}
        Chip(camera,"Next battle",()=>Visit(battles.FirstOrDefault(b=>b.Id>_lastBattleId)??battles[0])).Disabled=battles.Length==0;
        Chip(camera,"Largest battle",()=>Visit(battles.MaxBy(b=>b.First.Engaged+b.Second.Engaged)!)).Disabled=battles.Length==0;
        Chip(camera,"Nearest battle",()=>Visit(battles.MinBy(b=>b.Position.DistanceTo(Camera.FocusPoint))!)).Disabled=battles.Length==0;
        Check(camera,"Smooth transitions",_navigation.Smooth,v=>{_navigation.Smooth=v;RefreshNavigation();SaveCommandOptions();});
        var troops=Sim.State.Citizens.Values.Where(c=>Simulation.FieldFit(c,0)).ToArray();
        Ui.Text(rows,"Select and locate    /    Individual soldiers",15,Ui.Gold,true);
        var filters=Flow(rows);
        void Select(string label,Func<Citizen,bool> test)
        {
            var ids=troops.Where(test).Select(c=>c.Id).ToArray();
            Chip(filters,$"{label}  {ids.Length}",()=>{CloseOverlay();ChooseUnits(ids,true,true);_participating.UnionWith(ids);}).Disabled=ids.Length==0;
        }
        Select("Army",_=>true);
        Select("Front",c=>Sim.InWing(c) is {} w && c.Field!.Slot>=0 && c.Field.Slot<w.Front.Count);
        Select("Foot",c=>!Simulation.Rider(c)&&!Simulation.Bow(c));
        Select("Missiles",Simulation.Bow);
        Select("Riders",Simulation.Rider);
        Select("Officers",c=>Sim.InWing(c)?.Officer==c.Id);
        Select("Reserve",c=>Sim.InWing(c)?.Reserve==true);
        Select("Unassigned",c=>Sim.InWing(c)==null);
        Select("Waiting",c=>Sim.InWing(c)?.Action is Manoeuvre.Await or Manoeuvre.Stop);
        Select("Wounded",c=>c.Health<Sim.Rules.Units[c.Unit!.Value].Health*_options.Wounded*.01f);
        Select("Exhausted",c=>c.Fatigue>=75);
        Select("Routed",c=>c.Field?.Routed==true);
        Select("Broken",c=>Sim.InWing(c)?.DisorderedUntil>Sim.Tick);
        Select("Low supply",c=>c.Unit==UnitKind.Archer && Simulation.Arrows(c)<=6 || Sim.HasLocalInventories && c.Rations<Sim.Rules.Meal);
        Select("Out of position",c=>c.Field?.Post is {} p && p.DistanceTo(c.Position)>4);
        Ui.Text(rows,"Immediate orders    /    Selected groups",15,Ui.Gold,true);
        var orders=Flow(rows);
        void Order(string label,Action action)=>Chip(orders,label,()=>{CloseOverlay();action();}).Disabled=active.Length==0;
        Order("Reclaim",()=>{foreach(var w in active)Sim.DelegateWing(w,Delegation.Manual);});
        void MoveAll(Func<Wing,Disposition> target)=>SendRanks(active.Select(w=>new FieldRequest(w,target(w))).ToList(),()=>DrawBattleBar(0));
        Order("Restore shapes",()=>MoveAll(w=>new(w.Original??w.Plan,w.Centre,Manoeuvre.Regroup)));
        Order("Recall pursuit",()=>MoveAll(w=>new(w.Plan,w.Station,Manoeuvre.Move)));
        Order("Regroup",()=>MoveAll(w=>new(w.Plan,w.Centre,Manoeuvre.Regroup)));
        Order("Resupply",()=>IssueField(8,6));
        void Withdraw(RetreatTo destination)
        {
            var ids=troops.Where(c=>Soldiers.Contains(c.Id) && (destination!=RetreatTo.Medical ||
                c.Health<Sim.Rules.Units[c.Unit!.Value].Health)).Select(c=>c.Id).ToArray();
            var orders=Sim.TacticalOrder(0,ids,Tactic.Retreat,default,new(),refuge:destination);
            Note($"{destination}   ·   {orders.Count(o=>o.Accepted)} assigned   {orders.FirstOrDefault(o=>!o.Accepted).Error}");
        }
        Order("Headquarters",()=>Withdraw(RetreatTo.Headquarters));
        Order("Medical care",()=>Withdraw(RetreatTo.Medical));
        foreach(var w in active)NationText.Paragraph(rows,WingReadout(w),14,Ui.Paper);
    }

    private enum FieldPreset { Classic, StandardBattlefield, TacticalCommander, CompetitiveRTS, CinematicBattles, HardcoreWarfare, Custom }
    private FieldPreset _chosenPreset=FieldPreset.StandardBattlefield;
    private void FieldSettings()
    {
        var body=CampaignPanel("Battlefield   /   Rules & layers",446,280);
        var top=Flow(body);
        Chip(top,"Back",BattleSettings);
        Chip(top,"Resume",CloseOverlay);
        Pick(top,"Preset",_chosenPreset,v=>_chosenPreset=v);
        var o=FieldPrefs;
        var r=Sim.FieldArmy.Rules;
        Chip(top,"Apply preset",()=>{
            if(_chosenPreset==FieldPreset.Custom)return;
            var classic=_chosenPreset==FieldPreset.Classic;
            var minimal=classic || _chosenPreset==FieldPreset.CompetitiveRTS;
            var detailed=_chosenPreset==FieldPreset.TacticalCommander;
            var hard=_chosenPreset==FieldPreset.HardcoreWarfare;
            o.Compact=minimal;o.Banners=!classic;o.Posts=!minimal;o.Routes=o.Readiness=o.Supports=o.Officers=!minimal;
            o.Frontage=!minimal;o.Reach=detailed;o.RoleMarkers=!minimal;o.Opacity=_chosenPreset==FieldPreset.CinematicBattles?50:85;
            o.Cohesion=detailed?Cohesion.ProtectSupport:Cohesion.Strict;
            Sim.FieldArmy.Rules=new(){Routing=classic?0:hard?1.2f:1,Stamina=classic?0:hard?1.35f:1,
                Momentum=classic?0:1,Projectiles=!classic,Durability=hard?.75f:1,Morale=classic?0:hard?1.3f:1,
                Difficulty=hard?FieldDifficulty.Veteran:FieldDifficulty.Standard,ReviewSeconds=hard?1:2};
            SaveCommandOptions();FieldSettings();
        });
        var rows=AdministrationRows(body);
        NationText.Paragraph(rows,"Combat rules apply to every nation in this campaign. Presets also change your battlefield display. Keyboard bindings stay unchanged.",14,Ui.Muted);
        var rules=Flow(rows);
        void Scale(string label,float value,Action<float> set,int minimum=0)=>
            NumberSetting(rules,label+" %",(int)Math.Round(value*100),minimum,200,n=>{set(n*.01f);_chosenPreset=FieldPreset.Custom;},5);
        Scale("Morale pressure",r.Morale,v=>r.Morale=v);
        Scale("Exertion",r.Stamina,v=>r.Stamina=v);
        Scale("Rout threshold",r.Routing,v=>r.Routing=v);
        Scale("Surrender threshold",r.Surrender,v=>r.Surrender=v);
        Scale("Mounted momentum",r.Momentum,v=>r.Momentum=v);
        Scale("Durability",r.Durability,v=>r.Durability=v,25);
        NumberSetting(rules,"Officer interval (s)",r.ReviewSeconds,1,8,v=>r.ReviewSeconds=v);
        NumberSetting(rules,"Soldier separation %",r.Separation,90,125,v=>{r.Separation=v;_chosenPreset=FieldPreset.Custom;},5);
        Check(rules,"Extra horse clearance",r.MountedClearance,v=>r.MountedClearance=v);
        Check(rules,"Projectile flight",r.Projectiles,v=>r.Projectiles=v);
        Check(rules,"Friendly fire",r.FriendlyFire,v=>{r.FriendlyFire=v;_chosenPreset=FieldPreset.Custom;});
        NationText.Paragraph(rows,"Gunners still check their line of fire. With friendly fire on, soldiers can be hit if they enter a projectile path or a battery blast.",14,Ui.Muted);
        Check(rules,"Fill gaps",r.CloseGaps,v=>r.CloseGaps=v);
        Check(rules,"Reform",r.Reform,v=>r.Reform=v);
        Check(rules,"File through passages",r.NarrowPassages,v=>r.NarrowPassages=v);
        Ui.Text(rows,"Field commanders   /   Campaign",15,Ui.Gold,true);
        var tactics=Flow(rows);
        Pick(tactics,"AI",r.Difficulty,v=>r.Difficulty=v);
        Pick(tactics,"AI grouping",r.AiGrouping,v=>r.AiGrouping=v);
        Check(tactics,"Adapt tactics",r.AdaptTactics,v=>r.AdaptTactics=v);
        Check(tactics,"Commit reserves automatically",r.CommitReserves,v=>r.CommitReserves=v);
        NationText.Paragraph(rows,"Apprentice adds two seconds between AI reviews and limits counters. Veteran shortens reviews by a second and seeks defensive ground. Adaptation enables cavalry flanks and counter-formations. You can still commit reserves by hand.",14,Ui.Muted);
        Ui.Text(rows,"New groups   /   This device",15,Ui.Gold,true);
        var defaults=Flow(rows);
        Pick(defaults,"Grouping",o.Grouping,v=>{o.Grouping=v;SaveCommandOptions();});
        Pick(defaults,"Foot",o.Foot,v=>{o.Foot=v;SaveCommandOptions();});
        Pick(defaults,"Archers",o.Archers,v=>{o.Archers=v;SaveCommandOptions();});
        Pick(defaults,"Mounted",o.Mounted,v=>{o.Mounted=v;SaveCommandOptions();});
        Pick(defaults,"Guns",o.Guns,v=>{o.Guns=v;SaveCommandOptions();});
        Pick(defaults,"Cohesion",o.Cohesion,v=>{o.Cohesion=v;SaveCommandOptions();});
        NumberSetting(defaults,"Spacing (cm)",o.Interval,115,500,v=>{o.Interval=v;SaveCommandOptions();},5);
        Pick(defaults,"Appoint by",o.Appointment,v=>{o.Appointment=v;SaveCommandOptions();});
        Pick(defaults,"Delegate",o.Assignment,v=>{o.Assignment=v;SaveCommandOptions();});
        Check(defaults,"Resume delegation after a move",o.Resume,v=>{o.Resume=v;SaveCommandOptions();});
        Ui.Text(rows,"Group shortcuts   /   Swap a number",15,Ui.Gold,true);
        var keys=GroupKeys;
        var remap=Flow(rows);
        for(int k=0;k<10;k++)
        {
            int group=k;
            NumberSetting(remap,k==0?"All":"Group "+k,keys[k],0,9,v=>{
                int other=Array.IndexOf(keys,v);
                (keys[group],keys[other])=(keys[other],keys[group]);
                SaveCommandOptions();FieldSettings();
            });
        }
        Ui.Text(rows,"Map and placement",15,Ui.Gold,true);
        var layers=Flow(rows);
        void Layer(string label,bool on,Action<bool> set)=>Check(layers,label,on,v=>{set(v);SaveCommandOptions();});
        Layer("Officer icons",o.Officers,v=>o.Officers=v);
        Layer("Travel paths",o.Routes,v=>o.Routes=v);
        Layer("Support links",o.Supports,v=>o.Supports=v);
        Layer("Weapon & command range",o.Reach,v=>o.Reach=v);
        Layer("Readiness bars",o.Readiness,v=>o.Readiness=v);
        Layer("Formation outline",o.Frontage,v=>o.Frontage=v);
        Layer("Role markers",o.RoleMarkers,v=>o.RoleMarkers=v);
        Layer("Lock facing on drag",o.LockBearing,v=>o.LockBearing=v);
        Layer("Adapt frontage",o.AutoFit,v=>o.AutoFit=v);
        NumberSetting(layers,"Marker opacity %",o.Opacity,10,100,v=>{o.Opacity=v;SaveCommandOptions();},5);
    }
}
