using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // Use the same priced actions as the cabinet and the automatic decision maker.
    private static void ExaminationDesk(VBoxContainer parent,Nation n,SeatBoard board,Action<string> order)
    {
        var s=n.Seat;
        var m=n.Ministry;
        if(s.Read("subject")==0)
        {
            var sessions=board.Choices.Where(o=>o.Id.StartsWith("sit-",StringComparison.Ordinal)).ToArray();
            if(sessions.Length==0)return;
            var row=Ui.Row(parent,10);
            var offices=new OptionButton{Name="ExamSubject",SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,
                TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis};
            row.AddChild(offices);
            foreach(var session in sessions)
            {
                var role=(Portfolio)int.Parse(session.Id.AsSpan(4));
                string status=m.Cabinet.TryGetValue(role,out var minister)?
                    minister.InterimUntil>0?"interim":"occupied":"vacant";
                offices.AddItem(SeatPersonalities.Label(role)+"   ·   "+status);
            }
            offices.GetPopup().MaxSize=new Vector2I(480,380);
            var begin=MenuButton(row,"Hold examination",()=>order(sessions[offices.Selected].Id),true);
            var detail=Ui.Text(parent,"",14,Ui.Muted);
            detail.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            void Status()
            {
                var option=sessions[offices.Selected];
                begin.Disabled=option.Problem!=null;
                begin.Text=option.Gold==0?"Hold examination":$"Examine · {option.Gold} gold";
                begin.TooltipText=option.Name+"\n"+option.Detail;
                detail.Text=option.Problem??option.Detail;
            }
            offices.Select(0);
            offices.ItemSelected+=_=>Status();
            Status();
            return;
        }
        var threshold=s.Read("practical")==1?60:50;
        SeatLine(parent,$"Ranked register   ·   pass mark {threshold}",Ui.Gold,17);
        for(int rank=0;rank<3;rank++)
        {
            int id=s.Read("candidate"+rank),mark=s.Read("mark"+rank);
            var option=board.Choices.FirstOrDefault(o=>o.Id=="appoint-"+id);
            if(option==null)continue;
            var row=Ui.Row(parent,10);
            OfficePortrait(row,id,44,n.Leader?.Sequence==1&&n.Leader.Citizen==id?n.Profile?.FounderPortrait:null,n.Profile?.Accent);
            var result=Ui.Column(row,3);
            result.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            SeatLine(result,$"{rank+1}. {option.Name.Replace("Commission ","")}",Ui.Paper,15);
            result.AddChild(new ProgressBar{MaxValue=100,Value=mark,ShowPercentage=false,
                CustomMinimumSize=new Vector2(110,10),TooltipText=$"Mark {mark} · pass mark {threshold}"});
            if(option.Problem!=null)SeatLine(result,option.Problem,Ui.Muted,13);
            var button=MenuButton(row,"Commission",()=>order(option.Id),rank==0);
            button.TooltipText=option.Detail;
            button.Disabled=option.Problem!=null;
        }
    }

    private void VerifyExaminationDesk()
    {
        var profiles=_rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with { Government=Government.Meritocracy,Traits=[] };
        var sim=Simulation.New(_rules,42,profiles);
        var nation=sim.State.Nations[0];
        nation.SetTreasury(100);
        void AdvanceDay()
        {
            int today=sim.Day;
            while(sim.Day==today)sim.Advance();
        }
        void Order(string id)
        {
            if(sim.DecideSeat(0,id) is {} problem)throw new InvalidOperationException(problem);
        }
        Order("papers");AdvanceDay();Order("tuition");AdvanceDay();
        var body=new VBoxContainer();
        try
        {
            ExaminationDesk(body,nation,sim.SeatOptions(0),Order);
            var choices=body.FindChild("ExamSubject",true,false) as OptionButton;
            if(choices?.ItemCount!=Simulation.Portfolios.Length)throw new InvalidOperationException("Incomplete examination desk.");
            body.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>b.Text=="Hold examination"&&!b.Disabled).EmitSignal(BaseButton.SignalName.Pressed);
            if(nation.Seat.Read("candidate0")<=0)throw new InvalidOperationException("Missing exam shortlist.");
        }
        finally{body.Free();}
        AdvanceDay();
        if(nation.Seat.Read("tied")!=0){Order("appeal");AdvanceDay();}
        body=new VBoxContainer();
        try
        {
            ExaminationDesk(body,nation,sim.SeatOptions(0),Order);
            var button=body.FindChildren("*","Button",true,false).OfType<Button>().First(b=>b.Text=="Commission"&&!b.Disabled);
            button.EmitSignal(BaseButton.SignalName.Pressed);
            if(nation.Seat.Read("appointments")!=1)throw new InvalidOperationException("No examiner commission.");
        }
        finally{body.Free();}
        GD.Print("Verified examination desk, all 25 subjects and the finalist commission.");
    }
}
