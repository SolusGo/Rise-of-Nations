using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private Disposition Draft(Wing w)=>Sim.FieldArmy.Deployment.GetValueOrDefault(w.Id)??new(w.Plan,w.Centre,Manoeuvre.Regroup);
    private void DeploymentPanel(Node rows,Battlefield army)
    {
        var panel=NationText.Section(rows,0);
        var wings=OwnWings.Where(w=>w.Members.Any(_participating.Contains)).ToArray();
        var troops=wings.SelectMany(Sim.Ranks).ToArray();
        if(troops.Length>0)
        {
            int eligible=troops.Count(c=>!c.Field!.Routed);
            var assigned=wings.Where(w=>army.Deployment.ContainsKey(w.Id)).ToArray();
            int blocked=0,ready=0;
            foreach(var w in assigned)
            {
                var slots=PlannedSlots(w,army.Deployment[w.Id]);
                ready+=slots.Count(s=>s.Accepted);
                blocked+=slots.Count(s=>!s.Accepted);
            }
            Ui.Text(panel,$"{troops.Length} participating   ·   {eligible} eligible   ·   {assigned.Length}/{wings.Length} groups staged",15,Ui.Gold,true);
            NationText.Paragraph(panel,string.Join("    ",troops.GroupBy(c=>c.Unit).Select(g=>$"{g.Key} × {g.Count()}"))+
                $"\nMorale {troops.Average(c=>c.Field!.Resolve):0}   ·   Stamina {100-troops.Average(c=>c.Fatigue):0}   ·   Experience {troops.Average(c=>c.Experience):0.#}   ·   Shots {troops.Where(c=>c.Unit==UnitKind.Archer).Sum(Simulation.Arrows)}   ·   Rations {troops.Sum(c=>c.Rations):0.#}"+
                $"\n{ready} planned posts   ·   {blocked} blocked   ·   Routes checked at dispatch",14,Ui.Paper);
        }
        var line=Flow(panel);
        Ui.Text(line,$"Later phases   {army.Phases.Count}/8",14);
        Chip(line,"Queue phase",()=>{
            army.Phases.Add(new(army.Deployment));army.Deployment.Clear();_planning=true;ArmyDesk();
        },"Append the staged orders. The first phase is executed first.").Disabled=army.Phases.Count>=8||army.Deployment.Count==0;
        Chip(line,"Next phase",()=>{
            army.Deployment=army.Phases[0];army.Phases.RemoveAt(0);
            CloseOverlay();ExecuteField();
        },"Issue the first queued phase. Clear or queue the current draft first.").Disabled=army.Phases.Count==0||army.Deployment.Count>0;
        Chip(line,"Undo last phase",()=>{
            army.Deployment=army.Phases[^1];army.Phases.RemoveAt(army.Phases.Count-1);_planning=true;ArmyDesk();
        }).Disabled=army.Phases.Count==0||army.Deployment.Count>0;
        Chip(line,"Cancel draft",()=>{army.Deployment.Clear();_planning=false;CloseOverlay();DrawBattleBar(0);});
    }

    private readonly List<(Point Centre,FormationPlan Plan,int Count)> _guides=[];
    private bool _adapted;
    private Disposition FitRanks(Wing w,Disposition order)
    {
        if(!FieldPrefs.AutoFit || order.Action is not (Manoeuvre.Move or Manoeuvre.Regroup or Manoeuvre.Advance or Manoeuvre.March))
            return order;
        var plan=order.Plan;
        int count=w.Members.Count;
        int width=plan.Frontage(count);
        Point target=order.Target;
        bool Free(Point p)=>Sim.Terrain.Walkable(p)&&!Sim.BlocksMovement(w.Nation,p);
        if(!Free(target))
        {
            for(int ring=1;ring<=3&&!Free(target);ring++)
            for(int sector=0;sector<8;sector++)
            {
                Point p=target+Point.Polar(sector*MathF.PI*.25f,ring*1.2f);
                if(Free(p)){target=p;_adapted=true;break;}
            }
        }
        if(plan.Shape is Formation.Line or Formation.ShieldWall or Formation.Phalanx or Formation.Staggered or Formation.Testudo)
        {
            var side=new Point(-plan.Facing.Y,plan.Facing.X);
            int current=width;
            while(current>2)
            {
                var edge=side*((current-1)*.5f*plan.Interval);
                if(Free(target-edge)&&Free(target+edge))break;
                current=Math.Max(2,current*3/4);
            }
            if(width!=current){plan=plan with{Width=current};_adapted=true;}
        }
        return order with{Plan=plan,Target=target};
    }

    private void DrawRankGuide(CommandCanvas d,Point centre,FormationPlan plan,int count,Color colour,bool label)
    {
        int width=plan.Frontage(count),ranks=(count+width-1)/width;
        var side=new Point(-plan.Facing.Y,plan.Facing.X);
        var half=side*(width*plan.Interval*.5f);
        var depth=plan.Facing*(ranks*plan.Interval*plan.RankGap*.5f);
        var at=Project(centre);var tip=Project(centre+plan.Facing*3);
        var delta=(tip-at).Normalized();
        d.DrawLine(at,tip,colour,2);
        d.DrawLine(tip,tip-delta.Rotated(.55f)*7,colour,2);
        d.DrawLine(tip,tip-delta.Rotated(-.55f)*7,colour,2);
        if(FieldPrefs.Frontage && plan.Shape is Formation.Line or Formation.Column or Formation.ShieldWall or Formation.Phalanx or Formation.Testudo or Formation.Marching)
        {
            var a=Project(centre+depth-half);var b=Project(centre+depth+half);
            var c=Project(centre-depth+half);var e=Project(centre-depth-half);
            d.DrawPolyline([a,b,c,e,a],new Color(colour,.65f),1.5f);
        }
        if(label)d.DrawString(ThemeDB.FallbackFont,at+new Vector2(9,25),
            $"{width} × {ranks}   ·   {plan.Interval:0.##} m spacing",fontSize:13,modulate:colour);
    }
}
