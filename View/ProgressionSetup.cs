using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private AgesSettings? _progression = new();
    private Label _ageSummary = null!;
    private void AgeSummary() => _ageSummary.Text=_progression is {} a ?
        "Ages of Humanity    "+a.Summary+"    ·    "+a.Management+" study" : "Timeless    ·    Classic economy and 25 discoveries";
    private void ConfigureProgression(Control parent)
    {
        var current=_progression??new();
        var dialog=new ConfirmationDialog{Title="Campaign progression",Exclusive=true,OkButtonText="Apply rules"};
        parent.AddChild(dialog);
        var body=Ui.Column(dialog,8);
        body.CustomMinimumSize=new Vector2(590,0);
        var mode=Picker(body,["Ages of Humanity","Timeless · original rules"]);
        mode.Select(_progression==null?1:0);
        var opts=Ui.Column(body,7);
        OptionButton Choice(string label,IEnumerable<string> list,int selected)
        {
            var row=Ui.Row(opts,8);
            Ui.Text(row,label,16,Ui.Muted).CustomMinimumSize=new Vector2(200,0);
            var pick=Picker(row,list);pick.Select(selected);return pick;
        }
        var names=AgeBook.Current.Ages.Select(a=>a.Name);
        var from=Choice("Starting Age",names,current.Start-1);
        var cap=Choice("Maximum Age",names,current.Ceiling-1);
        var speed=Choice("Research work",AgesSettings.Speeds.Select((s,i)=>i<7?$"{s}   {AgesSettings.Multipliers[i]}×":s),0);
        int ix=Array.IndexOf(AgesSettings.Multipliers,current.Cost);
        speed.Select(ix<0?7:ix);
        var custom=new SpinBox{MinValue=.1,MaxValue=32,Step=.01,Value=current.Cost,Suffix="× work"};
        opts.AddChild(custom);
        Ui.Text(opts,"Higher work costs take longer. Prices and calendar speed stay the same.",14,Ui.Muted);
        var manage=Choice("Research",Enum.GetNames<StudyManagement>(),(int)current.Management);
        var advance=Choice("Age investment",Enum.GetNames<AdvancementPolicy>(),(int)current.Advancement);
        var independent=new CheckButton{Text="Advance independently",ButtonPressed=current.Independent,
            TooltipText="When off, half the independent nations or a deadline opens each frontier. Only ready nations advance."};
        var diffusion=new CheckButton{Text="Knowledge diffusion",ButtonPressed=current.Diffusion,
            TooltipText="Disabling removes passive, migrant and intelligence leads. Paid pacts still work."};
        opts.AddChild(independent);opts.AddChild(diffusion);
        void Refresh()
        {
            opts.Visible=mode.Selected==0; custom.Visible=speed.Selected==7;
            for(int i=0;i<16;i++) cap.SetItemDisabled(i,i<from.Selected);
            if(cap.Selected<from.Selected) cap.Select(from.Selected);
        }
        mode.ItemSelected+=_=>Refresh();speed.ItemSelected+=_=>Refresh();from.ItemSelected+=_=>Refresh();
        Refresh();
        dialog.Confirmed+=()=>{
            _progression=mode.Selected==1?null:new AgesSettings(from.Selected+1,cap.Selected+1,independent.ButtonPressed,
                speed.Selected==7?(float)custom.Value:AgesSettings.Multipliers[speed.Selected],diffusion.ButtonPressed,
                (StudyManagement)manage.Selected,(AdvancementPolicy)advance.Selected);
            AgeSummary();dialog.QueueFree();
        };
        dialog.Canceled+=dialog.QueueFree;
        dialog.PopupCentered();
    }
}
