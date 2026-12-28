using Godot;
using Sovereign.Core;
namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowFieldFood(VBoxContainer body,Company c,bool readOnly)
    {
        var orders=c.FieldFood ?? new FieldOrders();
        void Setting(Node row,string name,bool enabled,Action<bool> set)
        {
            Ui.Button(row,$"{name} · {(enabled?"On":"Off")}",()=>
            {
                c.FieldFood=orders;
                set(!enabled);
                ShowFood("Military supplies");
            }).Disabled=readOnly;
        }
        var pickup=Ui.Row(body);
        Setting(pickup,"Preserved first",!orders.SoonestExpiry,v=>orders.SoonestExpiry=!v);
        Setting(pickup,"Conserve",orders.Conserve,v=>orders.Conserve=v);
        Setting(pickup,"Return below 1 day",orders.ReturnHungry,v=>orders.ReturnHungry=v);
        var field=Ui.Row(body);
        Setting(field,"Emergency forage",orders.Forage,v=>orders.Forage=v);
        Setting(field,"Hunt in camp",orders.Hunt,v=>orders.Hunt=v);
        var members=c.Members.Where(Sim.State.Citizens.ContainsKey).Select(id=>Sim.State.Citizens[id])
            .Where(p=>p.Embarked==0 && p.Health>0 && p.Unit!=null).ToArray();
        if (members.Length>0)
        {
            float range=members.Min(p=>Sim.FieldDays(p)*Sim.Rules.SecondsPerDay*Sim.Rules.Units[p.Unit!.Value].Speed);
            NationText.Paragraph(body,$"March estimate {range:0} m before terrain, fighting and extra exertion. Conservation trims base meals 15% and costs 4 morale.",14,Ui.Muted);
        }
        if (orders.Hunt || orders.Forage)
            NationText.Paragraph(body,"Idle soldiers can gather from one patch below a day of food or hunt one small animal at roll call. Clear ground within 5 m, no nearby hostiles. Manual orders take priority.",14,Ui.Muted);
        if (orders.ReturnHungry && !Sim.State.Nations[c.Nation].Administration.Supply)
            NationText.Paragraph(body,"Enable supply in Administration to return for food.",14,Ui.Gold);
        if (!string.IsNullOrEmpty(orders.Status))
            NationText.Paragraph(body,orders.Status,14,Ui.Gold);
    }
}
