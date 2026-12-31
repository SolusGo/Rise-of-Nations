using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private static (string Approach,string Tradeoff,string Check)? ApproachFor(int id)=>id switch
    {
        <1 or >765=>null,
        30 or 569 or 615 or 669 or 674 or 680 or 685 or 708 or 714 or 728 or 734=>CivicStrategy(id),
        182 or 189 or 454 or 464 or 537 or 538=>CommunityStrategy(id),
        596 or 602 or >=501 and <=515=>TravelStrategy(id),
        <=17=>CourtStrategy(id),
        <=29=>RealmStrategy(id),
        <=45=>BallotStrategy(id),
        <=55=>LocalStrategy(id),
        <=66=>ExecutiveStrategy(id),
        <=85=>MandateStrategy(id),
        <=100=>CollectiveStrategy(id),
        <=121=>KinStrategy(id),
        <=165=>FeudalGuide(id),
        <=210=>ServiceGuide(id),
        <=255=>PracticalGuide(id),
        <=300=>StudyGuide(id),
        <=350=>WorksGuide(id),
        <=400=>SportGuide(id),
        <=450=>CultureGuide(id),
        <=500=>SocietyGuide(id),
        <=560=>CoastGuide(id),
        <=605=>IdealsGuide(id),
        <=650=>WorldsGuide(id),
        <=695=>PeopleGuide(id),
        <=715=>NetworkGuide(id),
        <=735=>HobbyGuide(id),
        <=750=>ExperimentGuide(id),
        _=>OddityGuide(id)
    };

    // Used both before starting a campaign and at the live decision board.
    // No simulated state, approvals or queued callbacks are captured here.
    internal static bool StrategyMatches(int number,string text)=>
        text.Length>=3&&ApproachFor(number) is {} plan&&
        (plan.Approach.Contains(text,StringComparison.OrdinalIgnoreCase)||
         plan.Tradeoff.Contains(text,StringComparison.OrdinalIgnoreCase)||
         plan.Check.Contains(text,StringComparison.OrdinalIgnoreCase));

    internal static void StrategyGuide(Node parent,int number,bool expanded=false)
    {
        if(ApproachFor(number) is not {} advice)return;
        var open=new Button {Name="StrategyToggle",Text="How to play",ToggleMode=true,
            TooltipText="Review the institution's distinctive choices, costs and next step."};
        parent.AddChild(open);
        var details=Ui.Column(parent,5);
        details.Name="StrategyGuide";
        details.Visible=false;
        open.Toggled+=on=>
        {
            open.Text=on?"Hide guide":"How to play";
            details.Visible=on;
            if(!on || details.GetChildCount()!=0)return;
            var card=Ui.Column(Ui.PanelCard(details),5);
            NationText.Paragraph(card,"Opening plan",14,Ui.Gold);
            NationText.Paragraph(card,advice.Approach,14,Ui.Paper);
            NationText.Paragraph(card,"What it costs",14,Ui.Gold);
            NationText.Paragraph(card,advice.Tradeoff,14,Ui.Paper);
            NationText.Paragraph(card,"What to check",14,Ui.Green);
            NationText.Paragraph(card,advice.Check,14,Ui.Paper);
            NationText.Paragraph(card,"Guide prices are before trait discounts. Check the live decision for the final cost.",13,Ui.Muted);
        };
        if(expanded)open.ButtonPressed=true;
    }

    private static void DecisionRequirements(Container filters,Container tools,IReadOnlyList<SeatOption> choices)
    {
        // Keep a display snapshot only. SeatOption also carries an order delegate.
        var blocked=choices.Where(o=>o.Problem!=null).Select(o=>(Reason:o.Problem!,o.Name)).ToArray();
        int count=blocked.Length;
        if(count==0)return;
        var toggle=new Button { Name="ReviewRequirements", Text=$"Why blocked?  ({count})", ToggleMode=true,
            TooltipText="Group unavailable decisions by the requirement shown on this page, including choices hidden by your filters." };
        filters.AddChild(toggle);
        var reasons=Ui.Column(tools,4);
        reasons.Name="DecisionRequirements";
        reasons.Visible=false;
        toggle.Toggled+=open=>
        {
            reasons.Visible=open;
            if(!open || reasons.GetChildCount()!=0)return;
            NationText.Paragraph(reasons,"All choices on this page · Each shows its current obstacle. Other requirements may follow.",13,Ui.Muted);
            foreach(var group in blocked.GroupBy(o=>o.Reason)
                .OrderByDescending(g=>g.Count()))
            {
                NationText.Paragraph(reasons,group.Key,14,Ui.Gold);
                NationText.Paragraph(reasons,string.Join("  ·  ",group.Select(o=>o.Name)),14,Ui.Paper);
            }
        };
    }

    private void DecisionList(VBoxContainer parent,Nation n,IReadOnlyList<SeatOption> choices,
        Func<SeatOption,Control> draw)
    {
        if(choices.Count==0)return;
        var payroll=Simulation.InspectPayday(n);
        double previous=payroll.NetCost;
        double cushion=Math.Max(payroll.Protected,previous);
        double cash=n.Treasury;
        var tools=Ui.Column(parent,5);
        var search=new LineEdit {Name="DecisionSearch",PlaceholderText="Search actions, effects or requirements",
            ClearButtonEnabled=true,MaxLength=80,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        tools.AddChild(search);
        var filters=Flow(tools);
        var ready=new CheckButton {Text="Ready now",Name="ReadyOnly",TooltipText="Show only choices with all requirements met."};
        var budget=new CheckButton {Text="Protect cash",Name="PaydayOnly",
            TooltipText="Show free choices and those leaving at least the greater of your protected reserve and last net payday, including shortfalls. Only the listed decision fee is deducted."};
        filters.AddChild(ready);
        filters.AddChild(budget);
        var tally=Ui.Text(filters,"",14,Ui.Gold);
        tally.Name="DecisionCount";
        var note=Ui.Column(tools,3);
        SeatLine(note,$"Keep {cushion:N2} gold   ·   Protected {payroll.Protected:N2}   ·   Last net payday {previous:N2}",Ui.Muted,14);
        SeatLine(note,"This filter checks the listed fee only. Materials, later obligations and changes in staffing can affect the next payday.",Ui.Muted,13);
        note.Visible=false;
        DecisionRequirements(filters,tools,choices);
        CompareRulings(filters,tools,choices,cash,cushion);
        var rows=choices.Select(option=>(option,row:draw(option))).ToArray();
        void Filter()
        {
            var query=search.Text.Trim();
            note.Visible=budget.ButtonPressed;
            int matches=0;
            foreach(var (option,row) in rows)
            {
                bool show=(!ready.ButtonPressed || option.Problem==null) &&
                    (!budget.ButtonPressed || option.Gold==0 || cash-option.Gold>=cushion) &&
                    (query.Length==0 || option.Name.Contains(query,StringComparison.OrdinalIgnoreCase) ||
                    option.Detail.Contains(query,StringComparison.OrdinalIgnoreCase) ||
                    option.Problem?.Contains(query,StringComparison.OrdinalIgnoreCase)==true);
                row.Visible=show;
                if(show)matches++;
            }
            tally.Text=matches==0?"No matches":$"{matches} of {rows.Length}";
        }
        search.TextChanged+=_=>Filter();
        ready.Toggled+=_=>Filter();
        budget.Toggled+=_=>Filter();
        Filter();
    }

    private void VerifyDecisionTools()
    {
        var snapshot=Sim.Save();
        int guides=0;
        var plan=new HashSet<string>();
        var cost=new HashSet<string>();
        var next=new HashSet<string>();
        foreach(int id in Enumerable.Range(1,765))
        {
            if(ApproachFor(id) is not {} entry)continue;
            if(!plan.Add(entry.Approach) || !cost.Add(entry.Tradeoff) || !next.Add(entry.Check) ||
                new[]{entry.Approach,entry.Tradeoff,entry.Check}.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException($"Duplicate or missing guidance for #{id}.");
            guides++;
        }
        if(guides!=765||ApproachFor(0)!=null||ApproachFor(766)!=null)throw new InvalidOperationException("Missing strategy comparison.");
        var root=new VBoxContainer();
        AddChild(root);
        try
        {
            StrategyGuide(root,501);
            var toggle=root.GetNode<Button>("StrategyToggle");
            var details=root.GetNode<VBoxContainer>("StrategyGuide");
            toggle.ButtonPressed=true;
            if(!details.Visible || details.GetChildCount()!=1)throw new InvalidOperationException("Missing strategy.");
            toggle.ButtonPressed=false;
            if(details.Visible)throw new InvalidOperationException("Strategy stayed open.");
            var sample=new Nation{Seat=new(){Reserve=5}};
            sample.SetTreasury(16);
            sample.Money.LastPayroll=10;
            sample.Money.LastTax=2;
            sample.MissedPay=[new(1,"Soldier","Guard",2,true)];
            var shown=new List<Control>();
            DecisionList(root,sample,[new("a","Sign","Trade",6,null,1),new("b","Appoint","Court",7,null,1),
                new("c","Meet","Court",0,"Council absent",1),new("d","Appeal","Justice",8,"Council absent",1),
                new("e","Ship","Cargo",8,"No vessel",1)],opt=>{
                    var row=new Label{Text=opt.Name};root.AddChild(row);shown.Add(row);return row;
                });
            var textbox=root.FindChild("DecisionSearch",true,false) as LineEdit;
            var ready=(CheckButton)root.FindChild("ReadyOnly",true,false);
            var protect=(CheckButton)root.FindChild("PaydayOnly",true,false);
            void Check(string names)
            {
                if(string.Join("/",shown.Where(x=>x.Visible).Cast<Label>().Select(x=>x.Text))!=names)
                    throw new InvalidOperationException("Unexpected filtered decision list.");
            }
            protect.ButtonPressed=true;
            Check("Sign/Meet");
            ready.ButtonPressed=true;
            Check("Sign");
            var requirements=(Control)root.FindChild("DecisionRequirements",true,false);
            var why=(Button)root.FindChild("ReviewRequirements",true,false);
            if(requirements.Visible || requirements.GetChildCount()!=0)throw new InvalidOperationException("Unexpected requirements.");
            why.ButtonPressed=true;
            string[] groups=requirements.GetChildren().OfType<Label>().Select(l=>l.Text).ToArray();
            if(!requirements.Visible || groups.Length!=5 || groups[1]!="Council absent" ||
               groups[2]!="Meet  ·  Appeal" || groups[3]!="No vessel" || groups[4]!="Ship")
                throw new InvalidOperationException("Hidden choices lost their requirements.");
            Check("Sign");
            why.ButtonPressed=false;
            why.ButtonPressed=true;
            if(requirements.GetChildCount()!=5)throw new InvalidOperationException("Duplicated requirements.");
            why.ButtonPressed=false;
            ready.ButtonPressed=protect.ButtonPressed=false;
            textbox!.Text="COUNCIL";
            textbox.EmitSignal(LineEdit.SignalName.TextChanged,textbox.Text);
            Check("Meet/Appeal");
            var compare=(Button)root.FindChild("CompareRulings",true,false);
            var quotes=(Control)root.FindChild("DecisionQuotes",true,false);
            compare.ButtonPressed=true;
            var second=(OptionButton)quotes.FindChild("SecondQuote",true,false);
            bool Mentions(string value)=>quotes.FindChildren("*","Label",true,false).OfType<Label>()
                .Any(item=>item.Text.Contains(value,StringComparison.Ordinal));
            if(!quotes.Visible||!Mentions("1 more gold")||!Mentions("below target"))
                throw new InvalidOperationException("Incorrect comparison of fees or reserves.");
            second.Select(2);second.EmitSignal(OptionButton.SignalName.ItemSelected,2L);
            if(!Mentions("Council absent"))throw new InvalidOperationException("Comparison omitted the blocking rule.");
            second.Select(0);second.EmitSignal(OptionButton.SignalName.ItemSelected,0L);
            if(!Mentions("two different decisions"))throw new InvalidOperationException("Identical choices compared.");
            compare.ButtonPressed=false;
            if(quotes.Visible||snapshot!=Sim.Save())throw new InvalidOperationException("Strategy or decision filters changed a campaign.");
        }
        finally { RemoveChild(root);root.Free(); }
        GD.Print("Verified 765 strategy guides, grouped decision requirements, comparison, search, ready filter, wage protection and inspection without orders.");
    }
}
