using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowBattleTrace(Engagement battle)
    {
        var panel=CampaignPanel("Battle record   /   "+battle.Name,421,276);
        var samples=battle.Trace.ToArray();
        Ui.Text(panel,"Recorded points of contact   ·   north up   ·   cumulative losses",14,Ui.Gold);
        var board=new Control{CustomMinimumSize=new(0,295),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        panel.AddChild(board);
        var info=Ui.Text(panel,"",14);
        var slider=new HSlider{MinValue=0,MaxValue=Math.Max(1,samples.Length-1),Step=1,Editable=samples.Length>1};
        panel.AddChild(slider);
        var row=Flow(panel);
        var timer=new Godot.Timer{WaitTime=.5};
        panel.AddChild(timer);
        int index=0;
        void Refresh()
        {
            var f=samples[index];
            info.Text=$"+{(f.Tick-battle.Began)*Sim.Step:0.#} s    ·    {f.Attacks} attacks\n"+
                $"{Sim.State.Nations[battle.First.Nation].Name}   {f.LossesA} lost   {f.RoutsA} routs       /       "+
                $"{Sim.State.Nations[battle.Second.Nation].Name}   {f.LossesB} lost   {f.RoutsB} routs";
            board.QueueRedraw();
        }
        slider.ValueChanged+=v=>{index=Math.Min(samples.Length-1,(int)v);Refresh();};
        timer.Timeout+=()=>{if(index>=samples.Length-1)timer.Stop();else slider.Value++;};
        Chip(row,"Play",()=>{if(index>=samples.Length-1)slider.Value=0;timer.Start();}).Disabled=samples.Length==1;
        Chip(row,"Pause",timer.Stop);
        Chip(row,"Previous",()=>{timer.Stop();slider.Value--;});
        Chip(row,"Next",()=>{timer.Stop();slider.Value++;});
        Chip(row,"Report",()=>{timer.Stop();ShowEngagement(battle);});
        Chip(row,"Locate",()=>{timer.Stop();CloseOverlay();Camera.Focus(battle.Position);});
        float radius=Math.Max(10,samples.Max(f=>Math.Max(f.First.DistanceTo(battle.Position),f.Second.DistanceTo(battle.Position))));
        board.Draw+=()=>{
            Vector2 centre=board.Size*.5f;
            float scale=(Math.Min(centre.X,centre.Y)-20)/radius;
            Vector2 Place(Point p)=>centre+new Vector2(p.X-battle.Position.X,p.Y-battle.Position.Y)*scale;
            board.DrawRect(new Rect2(Vector2.Zero,board.Size),Ink);
            for(int r=10;r<=radius;r+=10)board.DrawArc(centre,r*scale,0,Mathf.Tau,64,new Color(Ui.Muted,.26f));
            board.DrawString(ThemeDB.FallbackFont,new(12,22),"N ↑    rings every 10 m",fontSize:13,modulate:Ui.Muted);
            for(int i=Math.Max(0,index-8);i<=index;i++)
            {
                var f=samples[i];
                float a=1-(index-i)*.1f;
                var x=Place(f.First); var y=Place(f.Second);
                board.DrawLine(x,y,new Color(Ui.Paper,a*.36f),1.5f);
                board.DrawCircle(x,i==index?7:3,new Color(Jade,a));
                board.DrawCircle(y,i==index?7:3,new Color(Ui.Red,a));
            }
            var current=samples[index];
            board.DrawString(ThemeDB.FallbackFont,Place(current.First)+new Vector2(9,-7),Sim.State.Nations[battle.First.Nation].Name,fontSize:14,modulate:Jade);
            board.DrawString(ThemeDB.FallbackFont,Place(current.Second)+new Vector2(9,19),Sim.State.Nations[battle.Second.Nation].Name,fontSize:14,modulate:Ui.Red);
        };
        Refresh();
    }
}
