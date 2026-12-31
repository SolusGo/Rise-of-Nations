using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // A quote is a snapshot. Do not keep the executable delegate on a UI
    // control, queue a decision, or evaluate effects speculatively.
    private sealed record DecisionQuote(string Name,string Detail,int Fee,string? Block);

    private static void CompareRulings(Node buttons,Node panel,IReadOnlyList<SeatOption> options,double gold,double floor)
    {
        if(options.Count<2)return;
        var toggle=new Button{Name="CompareRulings",Text="Compare decisions",ToggleMode=true,
            TooltipText="Compare two choices on this page before committing. Each quote uses the current treasury."};
        buttons.AddChild(toggle);
        var box=Ui.Column(panel,6);
        box.Visible=false;
        box.Name="DecisionQuotes";
        box.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var quotes=options.Select(a=>new DecisionQuote(a.Name,a.Detail,a.Gold,a.Problem)).ToArray();
        var left=Selector("FirstQuote");
        var right=Selector("SecondQuote");
        var details=Ui.Column(box,4);
        details.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var ready=Enumerable.Range(0,quotes.Length).Where(i=>quotes[i].Block==null).Take(2).ToArray();
        left.Select(ready.FirstOrDefault());
        right.Select(ready.Length>1?ready[1]:left.Selected==0?1:0);
        toggle.Toggled+=on=>{
            toggle.Text=on?"Close comparison":"Compare decisions";box.Visible=on;
            if(on)Render();
        };
        left.ItemSelected+=_=>Render();
        right.ItemSelected+=_=>Render();

        OptionButton Selector(string name)
        {
            var list=new OptionButton{Name=name,FitToLongestItem=false,ClipText=true,
                SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,CustomMinimumSize=new(0,32),
                TooltipText="Choose a decision. Blocked actions are included so you can check requirements."};
            box.AddChild(list);
            for(int i=0;i<quotes.Length;i++)
            {
                var q=quotes[i];
                list.AddItem($"{q.Name}  ·  {q.Fee} gold"+(q.Block==null?"":"  ·  Blocked"));
                list.SetItemTooltip(i,q.Block??q.Detail);
            }
            return list;
        }
        void Render()
        {
            Ui.Clear(details);
            if(left.Selected==right.Selected)
            {
                SeatLine(details,"Choose two different decisions.",Ui.Muted,14);
                return;
            }
            var a=quotes[left.Selected];var b=quotes[right.Selected];
            string delta=a.Fee==b.Fee?"The fees are equal.":
                $"The {(a.Fee>b.Fee?"first":"second")} costs {Math.Abs(a.Fee-b.Fee)} more gold.";
            SeatLine(details,delta+$"   ·   Treasury {gold:N2}   ·   Cash target {floor:N2}",Ui.Gold,14);
            foreach(var q in new[]{a,b})
            {
                SeatLine(details,q.Name,Ui.Paper,16);
                SeatLine(details,q.Detail,Ui.Paper,14);
                if(q.Block!=null)SeatLine(details,q.Block,Ui.Red,14);
                else
                {
                    double balance=gold-q.Fee;
                    string margin=balance>=floor?$"{balance-floor:N2} above target":$"{floor-balance:N2} below target";
                    SeatLine(details,$"After fee   {balance:N2} gold   ·   {margin}",balance>=floor?Ui.Green:Ui.Gold,14);
                }
            }
            SeatLine(details,"Each choice uses its own starting balance. This shows the fee only. Check the terms for materials, refunds and future obligations.",Ui.Muted,13);
        }
    }
}
