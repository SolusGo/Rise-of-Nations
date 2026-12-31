using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void VotiveDesk(VBoxContainer panel,Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        string Name(string key)=>Sim.State.Citizens.TryGetValue(V(key),out var c)&&c.Nation==n.Id&&
            c.Adult&&c.Health>0&&c.Field is not {Captor:>=0}?c.PersonalName:
            V(key)==0?"None":"Unavailable";
        string District(string key)=>Sim.State.Settlements.TryGetValue(V(key),out var town)&&town.Nation==n.Id&&
            town.AbandonedDay==null?town.Name:V(key)==0?"None":"Unavailable";
        int stage=Sim.HasAges?Sim.CurrentAge(n.Id) switch{>=14=>4,>=11=>3,>=8=>2,>=5=>1,_=>0}:2;
        var law=Sim.Policy(n.Id).Government;
        bool chart=s.Number==12;
        string heading=chart?"Naval warrants":"Observance register";
        var roll=Ui.Column(panel,4);
        roll.Name="VotiveRoll";
        roll.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        SeatLine(roll,$"{law.LeaderTitle}   ·   {law.Succession}   ·   {n.Leader?.Name??"Vacant"}",Ui.Gold,16);
        void Alert(string text,Color colour)=>SeatLine(roll,text,colour,14);
        if(chart)
        {
            if(V("return")>0)
                Alert($"Flagship #{V("flagship")}   ·   {V("range")} m recorded   ·   Review on day {V("return")}",Ui.Gold);
            if(V("anchorage")>0)
                Alert($"Guard {District("anchorage")} through day {V("watchEnd")}   ·   "+
                    (V("proved")>0?"Keep a crew on station for a patent.":"Ordinary watch only."),Ui.Gold);
            if(V("patentTown")>0)
                Alert($"Patent offered at {District("patentTown")} through day {V("patentEnd")}   ·   4 gold and 3 local timber",Ui.Gold);
            if(V("protectorate")>0)
                Alert($"{District("protectorate")}   ·   Deliver two timber between days {V("lastConvoy")+2} and {V("convoyBy")} with a crewed ship.",
                    V("convoyBy")-Sim.Day<=1?Ui.Red:Ui.Green);
        }
        else if(V("vowKind")!=0)
        {
            string eventName=V("vowKind")==1?"Royal feast":"Shared table";
            Alert($"{eventName} on days {V("vowDay")} to {V("vowEnd")}   ·   {Name("vowHost")} with "+
                (V("vowKind")==1?"the sovereign":Name("vowGuest")),Ui.Gold);
            if(V("vowTerm")!=n.Leader?.Sequence)
                Alert(V("renewed")==0&&Sim.Day<V("vowEnd")?"Renew in this reign before the final day, or release the hosts.":
                    "This vow cannot be renewed. Release its hosts before expiry.",Ui.Red);
        }
        var toggle=new Button
        {
            Name="VotiveRollToggle",ToggleMode=true,Text="Show "+heading,
            TooltipText=chart?"Trace a survey through landfall, harbour cover, the district patent and its timber deliveries.":
                "Check the attendance rules, local food, inherited vows and the personal cost of consecration."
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
        if(chart)
        {
            Note($"Completed voyages {V("surveys")}   ·   Sailing from charts +{4*V("charts")}%   ·   Navigation lessons {V("course")}/2",Ui.Green);
            if(V("return")!=0)
                Note($"Survey officer {Name("admiral")}   ·   Landfall {District("landfall")}   ·   Emergency contact {Name("nextKin")}");
            if(V("losses")>0)
                Note($"Losses {V("losses")}   ·   Family payee {Name("family")}   ·   The fund closes all outstanding claims for 8 gold.",Ui.Red);
            Note($"Travel at least 8 m from departure in {7-stage} days. Give sailing orders separately. The court checks distance each day.");
            Note("For a patent, start outside 18 m of a populated regional district. Bring the commissioned officer within 18 m, then keep them aboard through review.");
            Note($"Last eligible landfall   ·   {District("charted")}   ·   Spend a chart to keep a crewed guard there for five days.");
            if(V("protectorate")>0)
                Note($"Warrant holder {Name("warden")}   ·   {(V("overseas")>0?"Overseas trade +9%":"Coastal trade +5%")}",Ui.Green);
            Note($"Patents need another delivery every {4+stage} days. Keep a crewed ship within 18 m at delivery. Relinquish early to lose less loyalty.");
            Note($"Watches {V("escorts")}   ·   Patents {V("patents")}   ·   Overseas {V("possessions")}   ·   Convoys {V("convoys")}   ·   Lapses {V("lapses")}");
        }
        else
        {
            int faith=s.Read("devotion",55);
            Note($"National happiness from blessings and arrears   ·   {V("blessings")-V("obligations"):+0;-0;0}");
            if(V("vowKind")!=0)
            {
                string venue=Sim.State.Buildings.TryGetValue(V("shrine"),out var b)&&b.Nation==n.Id&&b.Health>0?
                    $"{b.Kind} #{b.Id}":"Venue unavailable";
                Note($"{venue}   ·   Gather within {22+4*stage} m on the same shore. A shared table needs guests of different beliefs.");
            }
            Note($"Serve a meal with 2 gold and {6-stage} local food above protected reserves. A royal feast costs gold alone.");
            Note("For a vow, invite willing civilian adults near the hall with at least 35 happiness and hunger below 25. Check attendance again at the rite.");
            Note("A kept promise gives 16 devotion. Release the hosts for 5 devotion and 4 authority. A broken vow costs 15 devotion and leaves any debt due.");
            Note($"Kept {V("keptVows")}   ·   Shared {V("sharedVows")}   ·   Released {V("released")}   ·   Broken {V("brokenVows")}   ·   Consecrations {V("coronations")}");
            Note(V("anointedTerm")>0?$"Consecrated sovereign   ·   {Name("anointed")}":
                "Spend a blessing at 55 devotion with no promises or debts to consecrate the present sovereign.");
            Note(faith<35?"Influence −8%. Raise devotion with pilgrimage or worship.":
                V("anointedTerm")>0&&faith>=70?"Influence +8%. Maintain 70 devotion until succession.":
                "A consecrated ruler brings 8% influence at 70 devotion.",faith<35?Ui.Red:Ui.Gold);
        }
    }
}
