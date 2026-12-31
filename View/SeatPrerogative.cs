using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void PrerogativeDesk(VBoxContainer panel,Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        Citizen? Person(string key)=>Sim.State.Citizens.TryGetValue(V(key),out var c)&&c.Nation==n.Id&&
            c.Health>0&&c.Adult&&c.Embarked==0&&c.Field is not {Captor:>=0}?c:null;
        string Name(string key)=>Person(key)?.PersonalName??(V(key)==0?"None":"No longer available");
        var law=Sim.Policy(n.Id).Government;
        bool commons=s.Number==5;
        var roll=Ui.Column(panel,4);
        roll.Name="PrerogativeRoll";
        roll.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var office=n.Leader;
        string timing=office is { NextDay:>0 }?$"Next term on day {office.NextDay}":"Succession upon vacancy";
        SeatLine(roll,$"{law.LeaderTitle}   ·   {law.Succession}   ·   {timing}",Ui.Gold,16);
        string heading=commons?"Commons register":"Orders and petitions";
        var toggle=new Button
        {
            Name="PrerogativeRollToggle",Text="Show "+heading,ToggleMode=true,
            TooltipText=commons?"Check named sponsors, pledged funds, confidence and the consequences of succession.":
                "Check the supervisor, opposition, labour costs and the validity of the royal seal."
        };
        roll.AddChild(toggle);
        var details=Ui.Column(roll,4);
        details.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        details.Visible=false;
        toggle.Toggled+=expanded=>
        {
            details.Visible=expanded;
            toggle.Text=(expanded?"Hide ":"Show ")+heading;
        };
        void Note(string text,Color? colour=null)=>SeatLine(details,text,colour??Ui.Paper,14);
        void Alert(string text,Color colour)
        {
            var label=NationText.Paragraph(roll,text,14,colour);
            label.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            roll.MoveChild(label,toggle.GetIndex());
        }
        if(commons)
        {
            bool pending=V("bill")!=0,active=V("supply")>Sim.Day;
            if(pending)
                Alert($"Sponsor {Name("sponsor")}   ·   Vote by day {V("close")}   ·   {V("close")-Sim.Day} days left",Ui.Gold);
            if(active&&V("rider")==1)
                Alert($"Tax {n.Tax:P1}   ·   Keep at or below 12% until day {V("supply")}. A breach ends supply.",n.Tax>.12f?Ui.Red:Ui.Green);
            if(V("supplyFund")>0)
                Alert($"{V("supplyFund")} gold held   ·   "+(pending?"Payments start after assent.":
                    $"Next recipient {Name(V("paidGrants")==0?"grantee1":"grantee2")}   ·   Pay by day {V("supply")-1}"),Ui.Gold);
            if(V("refusal")>0)
                Alert("A confidence debate costs five authority and reopens the supply docket.",Ui.Red);
            Note($"Public approval {n.Ministry.Approval}%   ·   Powers remove {5*V("powers")} points   ·   Guarantees add {5*V("rights")} points");
            Note("The Commons starts from average approval, trust and authority. Two more powers than guarantees prevent passage even with a majority.",Ui.Muted);
            if(pending)
            {
                if(V("bench")>0)
                {
                    bool standing=Person("bench") is {Happiness:>=40} second&&second.Id!=office?.Citizen;
                    Note($"{Name("bench")}   ·   "+(standing?"Countersignature +6":"Signature inactive. The member needs 40 happiness and eligibility."),standing?Ui.Green:Ui.Red);
                }
                if(V("rider")==1)Note("Tax ceiling +10. Assent cuts tax to 12% if it is higher.");
                else if(V("rider")==2)Note("Household fund +14. Assent commits two separate payment decisions.");
                else Note("A tax ceiling adds ten points. A household fund adds fourteen. Only one condition may be attached.");
            }
            if(V("rider")==2)
            {
                for(int i=1;i<=2;i++)
                    Note($"Grant {i}   ·   {Name("grantee"+i)}   ·   "+(V("paidGrants")>=i?"2 gold delivered":"2 gold outstanding"),
                        V("paidGrants")>=i?Ui.Green:Ui.Paper);
                Note("Only unpaid money returns on veto, expiry or dissolution. A recipient who leaves can be replaced after assent.",Ui.Muted);
            }
            Note($"Conditional bills discharged {V("undertakings")}   ·   Grants paid {V("grants")}   ·   Vetoes {V("vetoes")}   ·   Defeats {V("defeats")}");
            if(V("lastDivision")>0)
            {
                string outcome=V("resolution") switch{1=>"Royal assent",2=>"Veto",_=>"Loss of supply"};
                Note($"Last decision on day {V("lastDivision")}   ·   {outcome}   ·   Commons score {V("floorScore")}");
            }
            Note("A successor must reintroduce a pending bill. The single extension costs two authority and adds one day. Ratified commitments survive the handover.",Ui.Muted);
        }
        else
        {
            bool active=V("edict")!=0;
            if(V("petitionDue")>0)
                Alert($"{Name("petitionName")}   ·   Respond by day {V("petitionDue")} to avoid a refusal of orders.",Ui.Gold);
            if(V("resistance")!=0)
                Alert("Petition ignored. Orders have lost their bonus and influence is down 8%. Restore opposition below six.",Ui.Red);
            if(active)
            {
                if(V("sealNeeded")!=0||V("orderTerm")!=0&&V("orderTerm")!=office?.Sequence)
                    Alert($"New seal needed by day {V("expires")-1}. Confirmation costs three authority.",Ui.Red);
                var supervisor=Person("foreman");
                Note($"Supervisor {Name("foreman")}   ·   Wages "+(V("paidDecree")==V("issued")?"paid":"unpaid"));
                if(supervisor!=null)
                    Note($"Fatigue {supervisor.Fatigue:0}/100   ·   Hunger {supervisor.Hunger:0}   ·   Happiness {supervisor.Happiness:0}");
                Note(V("detail") switch
                {
                    1=>$"Repairs completed at building #{V("target")}.",
                    2=>$"Field inspection completed by {Name("target")}.",
                    3=>$"Civilian reserve lesson completed by {Name("target")}.",
                    _=>"One optional detail adds 12 supervisor fatigue and one opposition. A fed supervisor with at most 70 fatigue is required."
                });
            }
            Note($"Opposition {V("opposition")}   ·   Happiness −{V("opposition")}   ·   Petition threshold 6");
            Note("A hearing pays the named civilian three gold and costs two authority. Wages lower opposition by two. Suspension halves it and cancels the order.",Ui.Muted);
            Note($"Details {V("details")}   ·   Petitions heard {V("petitions")}   ·   Revoked {V("revoked")}   ·   Lapsed {V("lapsed")}");
            Note("A new sovereign must confirm an inherited order. Previous work and wages stand. The original expiry stays in force.",Ui.Muted);
        }
    }
}
