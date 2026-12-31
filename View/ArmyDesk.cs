using Godot;
using Sovereign.Core;
using MusterPreset=Sovereign.Core.Muster;

namespace Sovereign.View;

public sealed partial class Game
{
    private MusterPreset _preset;
    private int _cap=200,_editBranch;
    private Trigger _condition=Trigger.LowMorale;
    private Response _response=Response.FallBack;
    private int _threshold=35;
    private void ArmyDesk(string message="")
    {
        var body=CampaignPanel("Army   /   Battlefield command",466,294);
        var toolbar=Ui.Row(body);
        var army=Sim.FieldArmy;
        var active=MarkedWings();
        var ids=Soldiers.ToArray();
        var selected=active.FirstOrDefault();
        var people=People(ids).ToArray();
        Ui.Text(toolbar,$"{ids.Length} selected   ·   {active.Length} groups   ·   {people.Count(c=>Simulation.Rider(c))} mounted",15,Ui.Gold);
        Ui.Space(toolbar);
        Chip(toolbar,"Controls",BattleSettings);
        Chip(toolbar,"Companies",ShowCompanies);
        Chip(toolbar,"Resume",()=>{CloseOverlay();DrawBattleBar(0);});
        if(message!="")NationText.Paragraph(body,message,14,Ui.Green);
        var rows=AdministrationRows(body);
        var panel=NationText.Section(rows,0);
        var setup=Flow(panel);
        Pick(setup,"Organise army",_preset,v=>{_preset=v;ArmyDesk();});
        NumberSetting(setup,"Size limit",_cap,1,1600,n=>{_cap=n;});
        Chip(setup,"Preview",()=>ArmyDesk());
        if(_preset==MusterPreset.Custom)
        {
            var custom=Flow(panel);
            foreach(var kind in Enum.GetValues<UnitKind>())
                NumberSetting(custom,Words(kind),army.Custom.GetValueOrDefault(kind,Simulation.ArmGroup(new(){Unit=kind})),1,9,n=>army.Custom[kind]=n);
        }
        var proposed=Sim.Organise(0,ids,_preset,max:_cap);
        NationText.Paragraph(panel,"Proposed   ·   "+(proposed.Count==0?"No unlocked soldiers":string.Join("    /    ",proposed.Select(g=>$"{g.Name} × {g.People.Length}"))),14,Ui.Muted);
        var changes=Flow(panel);
        Chip(changes,"Apply grouping",()=>{Sim.Organise(0,ids,_preset,true,_cap);ArmyDesk("Locked groups retained");}).Disabled=proposed.Count==0;
        Chip(changes,"New / merge",()=>{Sim.MusterWing(0,ids,1,"Detachment");ArmyDesk();});
        Chip(changes,"Remove selected",()=>{Sim.MusterWing(0,ids,1,"",remove:true);ArmyDesk();});
        Chip(changes,"Train / dismount / remount",()=>
        {
            var result=people.Select(Sim.TrainMount).GroupBy(s=>s??"Accepted").ToArray();
            ArmyDesk(string.Join("   ·   ",result.Select(g=>$"{g.Count()} {g.Key}")));
        },"Halt by barracks. One day of training, 6 food, 2 wood, 3 gold and a horse. Classic procurement costs 9 gold instead.");
        foreach(var w in OwnWings.ToArray())
        {
            var line=Flow(panel);
            Chip(line,$"{w.Number}   {w.Icon}   {w.Name}   × {w.Members.Count}",()=>{ChooseUnits(w.Members);ArmyDesk();},w.Decision,active.Contains(w));
            Chip(line,"+ selected",()=>{Sim.MusterWing(0,ids,w.Number,w.Name,w);ArmyDesk();}).Disabled=w.Locked;
            Chip(line,"Split",()=>{Sim.MusterWing(0,w.Members.Skip((w.Members.Count+1)/2),w.Number,w.Name+" II"); ArmyDesk();}).Disabled=w.Locked||w.Members.Count<2;
            Chip(line,w.Locked?"Unlock":"Lock",()=>{w.Locked=!w.Locked;ArmyDesk();});
            if(selected!=null&&w!=selected)Chip(line,selected.Link==w.Id?"Unlink":"Protect / link",()=>{selected.Link=selected.Link==w.Id?0:w.Id;ArmyDesk();});
            Chip(line,"Locate",()=>{CloseOverlay();ChooseUnits(w.Members,true,true);});
            Ui.Text(line,$"{w.Delegate}   ·   {w.Decision}",13,Ui.Muted);
        }
        if(selected is {} wing)
        {
            var section=NationText.Section(rows,0);
            Ui.Text(section,$"{wing.Replacements} gaps filled   ·   {wing.Breaks} breaks   ·   {wing.Rallied} rallied   ·   {wing.Decision}",13,Ui.Muted);
            if(Sim.Ranks(wing).Any(c=>Simulation.ArmGroup(c)==7))
                Ui.Text(section,(wing.Packed?"Packed":wing.PackUntil>Sim.Tick?"Deploying":"Deployed")+"   ·   Combat → Focus target on clear ground for one artillery salvo",13,Ui.Gold);
            var name=Flow(section);
            var title=new LineEdit{Text=wing.Name,MaxLength=28,CustomMinimumSize=new(160,30)};
            name.AddChild(title);
            Chip(name,"Rename",()=>{if(title.Text.Trim()!="")wing.Name=title.Text.Trim();ArmyDesk();});
            NumberSetting(name,"Group",wing.Number,1,9,n=>wing.Number=n);
            NumberSetting(name,"Colour",wing.Colour,0,5,n=>wing.Colour=n);
            Chip(name,"Icon "+wing.Icon,()=>{string[] icons=["◆","▲","●","✚","★","■"];wing.Icon=icons[(Array.IndexOf(icons,wing.Icon)+1)%icons.Length];ArmyDesk();});
            Check(name,"Reserve",wing.Reserve,v=>{wing.Reserve=v;if(v)wing.ReserveAt=wing.Centre;});
            var officer=Sim.State.Citizens.GetValueOrDefault(wing.Officer);
            var command=Flow(section);
            Ui.Text(command,$"{(officer==null?"Vacant":Sim.OfficerTitle(officer))} {officer?.PersonalName}   ·   {wing.Trait}   ·   Leadership {officer?.Field?.Command:0.#}",14,Ui.Gold);
            var appointment=new OptionButton{FitToLongestItem=false,CustomMinimumSize=new(222,30)};
            command.AddChild(appointment);
            foreach(var c in Sim.Ranks(wing))
            {
                appointment.AddItem($"{c.PersonalName}   ·   {Sim.Rank(c)}",c.Id);
                if(c.Id==wing.Officer)appointment.Select(appointment.ItemCount-1);
            }
            appointment.ItemSelected+=_=>{wing.ActingUntil=0;wing.ActingFor=0;Sim.Appoint(wing,appointment.GetSelectedId()); ArmyDesk();};
            Pick(command,"Delegate",wing.Delegate,v=>Sim.DelegateWing(wing,v));
            var successor=new OptionButton{FitToLongestItem=false,CustomMinimumSize=new(212,30)};
            command.AddChild(successor);
            successor.AddItem("Automatic successor",0);
            foreach(var c in Sim.Ranks(wing).Where(c=>c.Id!=wing.Officer))
            {
                successor.AddItem("Deputy  "+c.PersonalName,c.Id);
                if(c.Id==wing.Deputy)successor.Select(successor.ItemCount-1);
            }
            successor.ItemSelected+=_=>wing.Deputy=successor.GetSelectedId();
            var controls=Flow(section);
            NumberSetting(controls,"Relieve below %",wing.ReserveThreshold,1,100,v=>wing.ReserveThreshold=v);
            Check(controls,"Rules active",wing.RulesEnabled,v=>wing.RulesEnabled=v);
            NumberSetting(controls,"Operating radius",(int)wing.Radius,8,160,v=>wing.Radius=v);
            NumberSetting(controls,"Follow",(int)wing.FollowDistance,2,40,v=>wing.FollowDistance=v);
            Pick(controls,"Refuge",wing.Refuge,v=>wing.Refuge=v);
            var geom=Flow(section);
            var plan=wing.Plan;
            Pick(geom,"Shape",plan.Shape,v=>plan=plan with{Shape=v});
            NumberSetting(geom,"Width",plan.Width,0,wing.Members.Count,v=>plan=plan with{Width=v});
            NumberSetting(geom,"Rank gap %",(int)(plan.RankGap*100),80,400,v=>plan=plan with{RankGap=v*.01f});
            NumberSetting(geom,"Arc",(int)plan.Arc,45,270,v=>plan=plan with{Arc=v});
            Chip(geom,"Reform",()=>{
                if(Sim.FormationIssue(wing,plan.Shape) is {} reason){ArmyDesk(reason);return;}
                var d=new Disposition(plan,wing.Centre,Manoeuvre.Regroup);
                if(_planning){army.Deployment[wing.Id]=Draft(wing) with {Plan=plan,Action=Manoeuvre.Regroup};ArmyDesk();}
                else SendRanks([new(wing,d)],()=>ArmyDesk());
            });
            OfficerSettings(section,wing);
            FieldArsenal(section,wing);
            var templates=Flow(section);
            Chip(templates,"Save template",()=>{army.Templates.RemoveAll(t=>t.Name==wing.Name);army.Templates.Add(wing.Template());FieldPrefs.Drills.RemoveAll(t=>t.Name==wing.Name);FieldPrefs.Drills.Add(wing.Template());SaveCommandOptions();ArmyDesk();});
            foreach(var t in army.Templates.Concat(FieldPrefs.Drills).DistinctBy(t=>t.Name).ToArray())
            {
                Chip(templates,t.Name,()=>{
                    if(Sim.FormationIssue(wing,t.Plan.Shape) is {} reason){ArmyDesk(reason);return;}
                    wing.Number=t.Number;wing.Colour=t.Colour;wing.Icon=t.Icon;wing.Reserve=t.Reserve;wing.Brace=t.Brace;
                    wing.Rules=[..t.Rules];wing.Orders=t.Orders??new();Sim.SetFire(wing,t.Fire);
                    SendRanks([new(wing,new(t.Plan,wing.Centre,Manoeuvre.Regroup))],()=>{Sim.DelegateWing(wing,t.Officer);ArmyDesk();});
                },"Apply template and regroup");
                Chip(templates,"×",()=>{army.Templates.RemoveAll(x=>x.Name==t.Name);FieldPrefs.Drills.RemoveAll(x=>x.Name==t.Name);SaveCommandOptions();ArmyDesk();},"Delete template");
            }
        }
        var patterns=NationText.Section(rows,0);
        Ui.Text(patterns,"Army templates   ·   stage selected troops around the camera centre",15,Ui.Gold);
        var design=Flow(patterns);
        var label=new LineEdit { PlaceholderText="Template name",MaxLength=30,CustomMinimumSize=new(203,30) };
        design.AddChild(label);
        Chip(design,"Save selected formations",()=>{
            var result=Sim.SaveArmyPattern(label.Text,active);
            if(result!=null){FieldPrefs.Schemes.RemoveAll(p=>p.Name==result.Name);FieldPrefs.Schemes.Add(result);SaveCommandOptions();}
            ArmyDesk(result==null?"Enter a name and select formations":"Saved "+result.Name);
        }).Disabled=active.Length==0;
        foreach(var pattern in army.Patterns.Concat(FieldPrefs.Schemes).DistinctBy(p=>p.Name).ToArray())
        {
            var line=Flow(patterns);
            string? problem=Sim.StageArmyPattern(pattern,ids,Camera.FocusPoint,false);
            Ui.Text(line,$"{pattern.Name}   ·   {pattern.Wings.Length} groups   ·   {pattern.Wings.Sum(p=>p.Roles.Values.Sum())} troops",14);
            Chip(line,"Stage here",()=>{
                var error=Sim.StageArmyPattern(pattern,ids,Camera.FocusPoint,true);
                if(error!=null){ArmyDesk(error);return;}
                CloseOverlay(); _planning=true; DrawBattleBar(0);
                Note("Groups assigned · review positions before Execute");
            }).Disabled=problem!=null;
            Chip(line,"Delete",()=>{army.Patterns.RemoveAll(p=>p.Name==pattern.Name);FieldPrefs.Schemes.RemoveAll(p=>p.Name==pattern.Name);SaveCommandOptions();ArmyDesk();});
            if(problem!=null)
            {
                Ui.Text(line,problem,13,Ui.Muted);
                var partial=Sim.AvailablePattern(pattern,ids);
                if(partial!=null && Sim.StageArmyPattern(partial,ids,Camera.FocusPoint,false)==null)
                {
                    int available=partial.Wings.Sum(p=>p.Roles.Values.Sum());
                    Chip(line,$"Confirm partial · {available} troops",()=>{
                        var error=Sim.StageArmyPattern(partial,ids,Camera.FocusPoint,true);
                        if(error!=null){ArmyDesk(error);return;}
                        CloseOverlay();_planning=true;DrawBattleBar(0);Note($"{available} troops staged · missing roles omitted");
                    },"Stage only the eligible troops. Links to missing groups will be removed.");
                }
            }
        }
        PrisonerRows(rows,()=>ArmyDesk());
        DeploymentPanel(rows,army);
        var stages=Flow(NationText.Section(rows,0));
        Ui.Text(stages,$"Deployment   ·   {army.Deployment.Count} groups",14,Ui.Gold);
        Chip(stages,"Save",()=>{army.Saved=new(army.Deployment);ArmyDesk("Saved in this campaign");});
        Chip(stages,"Load",()=>{army.Deployment=new(army.Saved);_planning=true;ArmyDesk();});
        Chip(stages,"Clear",()=>{army.Deployment.Clear();ArmyDesk();});
        void Transform(Func<Point,Point> transform)
        {
            var centre=Camera.FocusPoint;
            foreach(var (id,d) in army.Deployment.ToArray())
                army.Deployment[id]=d with{Target=centre+transform(d.Target-centre),Plan=d.Plan with{Facing=transform(d.Plan.Facing)}};
            _planning=true;ArmyDesk();
        }
        Chip(stages,"Mirror",()=>Transform(p=>new(-p.X,p.Y)),"Reflect around camera centre");
        Chip(stages,"Rotate",()=>Transform(p=>new(-p.Y,p.X)),"Rotate 90° around camera centre");
        Chip(stages,"Execute",()=>{CloseOverlay();ExecuteField();});
        foreach(var c in people.Take(50))
            NationText.Paragraph(rows,Describe(c)+$"   ·   Resolve {c.Field?.Resolve:0}   ·   Stamina {100-c.Fatigue:0}   ·   Mount {c.Field?.Horse:0}   ·   Training {c.Field?.Training*Sim.Step:0}s",13,Ui.Muted);
    }

    private void PrisonerRows(Node rows,Action refresh)
    {
        foreach(var c in Sim.State.Citizens.Values.Where(c=>c.Field is {Captor:>=0}&&(c.Nation==0||c.Field.Captor==0)))
        {
            var line=Ui.Row(rows);
            Ui.Text(line,$"{c.PersonalName}   ·   {Sim.Rank(c)}   ·   Held by {Sim.State.Nations[c.Field!.Captor].Name}",14,Ui.Gold);
            if(c.Field.Captor!=0)continue;
            Chip(line,"Release",()=>{Sim.ReleaseCaptive(0,c.Id,false);refresh();});
            Chip(line,"Exchange",()=>{Sim.ReleaseCaptive(0,c.Id,true);refresh();}).Disabled=
                !Sim.State.Citizens.Values.Any(p=>p.Nation==0&&p.Field?.Captor==c.Nation);
        }
    }

    private void BattleSettings()
    {
        var body=CampaignPanel("Battlefield preferences",420,270);
        var row=Flow(body);
        Chip(row,"Army",()=>ArmyDesk());
        Chip(row,"Rules & layers",FieldSettings);
        Chip(row,"Battlefield audio",ShowBattlefieldMix);
        Chip(row,"Defaults",()=>{_options.Battlefield=new(){Drills=FieldPrefs.Drills,Schemes=FieldPrefs.Schemes};SaveCommandOptions();BattleSettings();});
        Chip(row,"Entry · "+FieldPrefs.Toggle,()=>{FieldPrefs.Toggle=FieldPrefs.Toggle==Key.F12?Key.Insert:Key.F12;SaveCommandOptions();BattleSettings();});
        Check(row,"Compact",FieldPrefs.Compact,v=>{FieldPrefs.Compact=v;SaveCommandOptions();});
        Check(row,"Keep menu",FieldPrefs.Sticky,v=>{FieldPrefs.Sticky=v;SaveCommandOptions();});
        Check(row,"Banners",FieldPrefs.Banners,v=>{FieldPrefs.Banners=v;SaveCommandOptions();});
        Check(row,"Positions",FieldPrefs.Posts,v=>{FieldPrefs.Posts=v;SaveCommandOptions();});
        NumberSetting(row,"Auto-enter at (0 off)",FieldPrefs.Auto,0,2000,v=>{FieldPrefs.Auto=v;SaveCommandOptions();});
        NumberSetting(row,"Timeout (s)",FieldPrefs.Timeout,1,60,v=>{FieldPrefs.Timeout=v;SaveCommandOptions();});
        var pick=Flow(body);
        for(int i=0;i<TreeOrders.Length;i++)
        {
            int id=i;
            Chip(pick,i==0?"Categories":TreeOrders[0][i-1],()=>{_editBranch=id;BattleSettings();},"Edit shortcuts",_editBranch==id);
        }
        var keys=FieldKeys(_editBranch);
        var list=Flow(body);
        for(int i=0;i<TreeOrders[_editBranch].Length;i++)
        {
            int index=i;
            NumberSetting(list,TreeOrders[_editBranch][i]+"   F",keys[i],1,10,v=>{
                int other=Array.IndexOf(keys,v);
                if(other>=0)(keys[index],keys[other])=(keys[other],keys[index]);
                FieldPrefs.Keys[_editBranch]=keys;
                SaveCommandOptions();BattleSettings();
            });
        }
        NationText.Paragraph(body,"Changing a key swaps it with its previous command. F11 repeats the last order. Shift adds a formation. Ctrl + number changes its group. Ctrl reverses a drag. Esc cancels targeting, returns to categories or leaves field command.",14,Ui.Muted);
    }
}
