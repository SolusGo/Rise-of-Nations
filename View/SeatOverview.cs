using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void CharterDirectory(VBoxContainer page,Nation n,int offset)
    {
        const int size=12;
        var search=new LineEdit{Name="CharterSearch",PlaceholderText="Search by number, name, title, category or mechanic",
            MaxLength=80,ClearButtonEnabled=true,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        page.AddChild(search);
        var tools=Flow(page);
        var source=_rules.Nations.Governments.OrderBy(p=>p.Value.CatalogueNumber).ToArray();
        var results=source;
        int index=0;
        Button previous=null!,next=null!;
        var location=Ui.Text(tools,"",14,Ui.Muted);
        var rows=Ui.Column(page,5);
        previous=MenuButton(tools,"Previous",()=>Show(index-1));
        next=MenuButton(tools,"Next",()=>Show(index+1));
        void Review(Government id)=>GovernmentPage(7,(_rules.Nations.Governments[id].CatalogueNumber-1)/size*size,proposed:id);
        void Show(int at)
        {
            int total=Math.Max(1,(results.Length+size-1)/size);
            index=Math.Clamp(at,0,total-1);
            location.Text=$"{results.Length} results   ·   {index+1} / {total}";
            previous.Disabled=index==0;next.Disabled=index+1==total;
            Ui.Clear(rows);
            if(results.Length==0)SeatLine(rows,"No matching charter. Clear the search to restore all 765.",Ui.Muted);
            foreach(var (id,r) in results.Skip(size*index).Take(size))
            {
                var row=Ui.Row(rows,10);
                SeatEmblems.Add(row,r.CatalogueNumber);
                var b=MenuButton(row,$"{r.CatalogueNumber:000}   {r.Name}",()=>Review(id));
                b.Disabled=id==n.Profile!.Government;
                b.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                b.Alignment=HorizontalAlignment.Left;
                b.TooltipText=r.LeaderTitle+"   ·   "+r.Category+"\n"+r.Mechanic;
            }
        }
        search.TextChanged+=value=>
        {
            string q=value.Trim().TrimStart('#');
            bool number=int.TryParse(q,out int code);
            bool Match(string text)=>text.Contains(q,StringComparison.OrdinalIgnoreCase);
            results=q.Length==0?source:source.Where(e=>number?e.Value.CatalogueNumber==code:
                Match(e.Value.Name)||Match(e.Value.Category)||Match(e.Value.LeaderTitle)||Match(e.Value.Mechanic)).ToArray();
            Show(0);
        };
        search.TextSubmitted+=_=>{
            if(results.Length==1 && results[0].Key!=n.Profile!.Government)Review(results[0].Key);
        };
        Show(offset/size);
    }

    private void GovernmentBrief(VBoxContainer page,Nation n)
    {
        var s=n.Seat;
        var panel=Ui.Column(Ui.PanelCard(page),6);panel.Name="GovernmentBrief";
        var heading=Ui.Row(panel,10);
        SeatEmblems.Add(heading,s.Number);
        var details=Ui.Column(heading,3);details.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        string next=n.Leader?.NextDay is >0?$"Next review   {new CampaignDate(n.Leader.NextDay)}":"No fixed term";
        SeatLine(details,$"Term {n.Leader?.Sequence??0}   ·   {next}",Ui.Gold,17);
        if(n.Ministry.Current is {} term)
        {
            var strongest=Enum.GetValues<LeadershipSkill>().OrderByDescending(k=>term.Skills[(int)k]).Take(3);
            SeatLine(details,string.Join("   ·   ",strongest.Select(k=>k+" "+term.Skills[(int)k])),Ui.Paper,14);
        }
        var pulse=Flow(panel);
        void Link(string text,Action action,string hint)
        {
            var button=Chip(pulse,text,action,hint);button.FocusMode=Control.FocusModeEnum.All;
        }
        if(s.Polls.LastOrDefault() is {} poll)
            Link($"Popularity {poll.Popularity}   ·   Stability {poll.Stability}",()=>GovernmentPage(10),"Open the opinion chart and latest poll.");
        else Link("Awaiting first poll",()=>GovernmentPage(10),"The national survey is compiled each day.");
        Link($"{s.Statutes.Count} active laws",()=>GovernmentPage(12),
            string.Join("\n",s.Statutes.Keys.Select(i=>SeatLaw.Book[i].Name).DefaultIfEmpty("No laws currently in force.")));
        int jobs=(s.Orders?.Queue.Count??0)+(s.Orders?.Standing?.Count??0);
        Link($"{jobs} tasks",()=>GovernmentPage(15),"Approvals, institutional decisions and research commitments.");
        if(n.Ministry.Current is {} current)
            SeatLine(panel,$"Pledge   ·   {current.Pledge}   ·   {current.Successes} successes   ·   {current.Failures} setbacks",Ui.Paper,14);
        if(s.Parties?.Pledge is {} pledge && s.Coalition>=0)
            Link($"Coalition   ·   Day {s.CoalitionEnd}",()=>GovernmentPage(4),Simulation.PledgeName(pledge));
        if(s.Project is {} project)
        {
            Link($"Institution #{project.Host}",ShowSeatProjects,SeatFacilities.All[project.Number].Name);
            SeatLine(panel,$"{SeatFacilities.All[project.Number].Name}   ·   {project.Status}",Ui.Muted,14);
        }
        else Link(s.WorksOrder==null?"Choose a site":"Conversion scheduled",ShowSeatProjects,"Review building sites and authorised work.");
        if(n.Agenda.Pending is {} petition)
            SeatLine(panel,$"Petition due {new CampaignDate(petition.Deadline)}   ·   {SeatDebates.Book[petition.Id].Title}",Ui.Gold);
        if(n.Agenda.FollowUp is {} hearing)
            SeatLine(panel,$"Review {new CampaignDate(hearing.Due)}   ·   {SeatDebates.Book[hearing.Id].Title}",Ui.Paper,14);
        if(n.Ministry.Challenge is {} ballot)
            Link($"Challenge   ·   Day {ballot.Due}",()=>ShowLeadership(),"Review the challenger and voting method.");
        if(s.Office?.Outgoing is {} visit)
            Link($"{(visit.Accepted==0?"Invitation":"Visit")}   ·   Day {visit.Deadline}",()=>VisitEmbassy(visit.Host),StateVisitRules.Name(visit.Kind));
        int urgent=Sim.NationalBulletins().Count(i=>i.Urgent);
        if(urgent>0)SeatLine(panel,$"{urgent} urgent {(urgent==1?"notice":"notices")}   ·   Review the top-left pennants.",Ui.Red,14);
        var active=s.Statutes.Where(x=>x.Value>0).OrderBy(x=>x.Value).FirstOrDefault();
        if(active.Value>0)SeatLine(panel,$"Next expiry   ·   {SeatLaw.Book[active.Key].Name}   ·   {new CampaignDate(active.Value)}",Ui.Muted,14);
    }

    private void OpinionHistory(VBoxContainer page,SeatState s)
    {
        var polls=s.Polls.ToArray();
        if(polls.Length==0){SeatLine(page,"First poll on the next daily review.",Ui.Muted);return;}
        var panel=Ui.Column(Ui.PanelCard(page),8);panel.Name="OpinionHistory";
        var tools=Flow(panel);
        var metric=new OptionButton {Name="OpinionMetric",TooltipText="Choose a survey measure."};
        (string Name,Func<OpinionPoll,int> Read)[] questions=[
            ("Approval",p=>p.Approval),("Stability",p=>p.Stability),("Popularity",p=>p.Popularity),
            ("Food",p=>p.Food),("Prosperity",p=>p.Prosperity),("Security",p=>p.Security),
            ("Regions",p=>p.Regions),("Trust",p=>p.Trust),("Legitimacy",p=>p.Legitimacy),
            ("Cabinet",p=>p.Cabinet),("Mood",p=>p.Mood)];
        foreach(var q in questions)metric.AddItem(q.Name);
        metric.Select(0);
        tools.AddChild(metric);
        int index=polls.Length-1;
        Button earlier=null!,later=null!;
        var graph=new Control{Name="OpinionTrend",CustomMinimumSize=new(0,162),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,
            MouseDefaultCursorShape=Control.CursorShape.PointingHand,FocusMode=Control.FocusModeEnum.All,
            TooltipText="Choose a date with a click, or focus the chart and press Left or Right. Home and End move to the oldest and newest polls."};
        var summary=Ui.Text(panel,"",16,Ui.Gold);summary.Name="PollReadout";
        summary.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        panel.AddChild(graph);
        var readout=Ui.Column(panel,4);
        void Update(int i)
        {
            index=Math.Clamp(i,0,polls.Length-1);
            earlier.Disabled=index==0;later.Disabled=index==polls.Length-1;
            var p=polls[index];var q=questions[metric.Selected];
            string difference=index>0?$"   ·   Change {q.Read(p)-q.Read(polls[index-1]):+0;-0;0}":"   ·   First observation";
            summary.Text=$"Day {p.Day}   ·   {q.Name} {q.Read(p)}/100{difference}   ·   Range {polls.Min(q.Read)}–{polls.Max(q.Read)}";
            Ui.Clear(readout);
            SeatLine(readout,$"Approval {p.Approval}%   ·   Stability {p.Stability}   ·   Popularity {p.Popularity}   ·   Mood {p.Mood}");
            SeatLine(readout,$"Food {p.Food}   ·   Prosperity {p.Prosperity}   ·   Security {p.Security}   ·   Regions {p.Regions}",Ui.Paper,14);
            SeatLine(readout,$"Trust {p.Trust}   ·   Authority {p.Legitimacy}   ·   Cabinet {p.Cabinet}",Ui.Paper,14);
            graph.QueueRedraw();
        }
        earlier=MenuButton(tools,"Earlier poll",()=>Update(index-1));
        later=MenuButton(tools,"Later poll",()=>Update(index+1));
        MenuButton(tools,"Latest poll",()=>Update(polls.Length-1));
        metric.ItemSelected+=_=>Update(index);
        graph.GuiInput+=e=>
        {
            if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click)
            {
                graph.GrabFocus();
                Update((int)Math.Round((click.Position.X-48)/Math.Max(1,graph.Size.X-66)*(polls.Length-1)));
            }
            else if(e is InputEventKey {Pressed:true} key)
            {
                int? where=key.Keycode switch {Key.Left=>index-1,Key.Right=>index+1,Key.Home=>0,Key.End=>polls.Length-1,_=>null};
                if(where==null)return;
                Update(where.Value);
            }
            else return;
            graph.AcceptEvent();
        };
        graph.FocusEntered+=graph.QueueRedraw;graph.FocusExited+=graph.QueueRedraw;
        graph.Draw+=()=>
        {
            float width=graph.Size.X-66,height=graph.Size.Y-45;
            if(width<50 || height<30)return;
            graph.DrawRect(new Rect2(Vector2.Zero,graph.Size),new Color("#101e27"));
            var font=ThemeDB.FallbackFont;
            for(int i=0;i<=4;i++)
            {
                float y=14+height*i/4;
                graph.DrawLine(new(48,y),new(width+48,y),new Color("#32444a"));
                graph.DrawString(font,new(8,y+5),(100-25*i).ToString(),fontSize:13,modulate:Ui.Muted);
            }
            var values=questions[metric.Selected].Read;
            var line=polls.Select((p,i)=>new Vector2(48+width*i/Math.Max(1,polls.Length-1),14+height*(1-values(p)/100f))).ToArray();
            if(line.Length>1)graph.DrawPolyline(line,Ui.Green,2.5f,true);
            var point=line[index];
            graph.DrawLine(new(point.X,9),new(point.X,14+height),Ui.Gold,1);
            foreach(var dot in line)graph.DrawCircle(dot,2.6f,Ui.Green);
            graph.DrawCircle(point,6,Ui.Gold);
            graph.DrawCircle(point,3,new Color("#101e27"));
            graph.DrawString(font,new(48,graph.Size.Y-8),$"Day {polls[0].Day}",fontSize:13,modulate:Ui.Paper);
            if(line.Length>1)graph.DrawString(font,new(width-25,graph.Size.Y-8),$"Day {polls[^1].Day}",fontSize:13,modulate:Ui.Paper);
            if(graph.HasFocus())graph.DrawRect(new Rect2(Vector2.Zero,graph.Size),Ui.Gold,false,2);
        };
        Update(index);
        var list=Ui.Column(page,5);
        var toggle=MenuButton(page,"All daily figures",()=>list.Visible=!list.Visible);
        page.MoveChild(toggle,list.GetIndex());
        list.Visible=false;
        foreach(var p in polls.Reverse())
        {
            SeatLine(list,$"Day {p.Day}   ·   Approval {p.Approval}%   ·   Stability {p.Stability}   ·   Popularity {p.Popularity}",Ui.Gold);
            SeatLine(list,$"Mood {p.Mood}   ·   Food {p.Food}   ·   Economy {p.Prosperity}   ·   Defence {p.Security}   ·   Regions {p.Regions}\nTrust {p.Trust}   ·   Authority {p.Legitimacy}   ·   Cabinet {p.Cabinet}");
        }
    }
}
