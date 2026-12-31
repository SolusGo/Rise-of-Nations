using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private IReadOnlyList<SeatOption> RestaurantDesk(Node panel,Nation n,SeatBoard board,int page)
    {
        var s=n.Seat;
        var desk=Ui.Column(panel,7);desk.Name="RestaurantDesk";
        string[] tabs=["Dining room","Menu","Kitchens","Reviews","Contest"];
        if(page<0||page>=tabs.Length)page=0;
        var heading=Ui.Row(desk,8);
        NationFlags.Add(heading,new Vector2(52,34),_view.Nations.Flag(0));
        Ui.Text(heading,n.Name,19,Ui.Gold);Ui.Space(heading);
        Ui.Text(heading,$"{s.Read("stars")}/5 stars   ·   {n.Treasury:0} gold",16,Ui.Paper);
        var row=Ui.Row(desk,5);
        for(int i=0;i<tabs.Length;i++)
        {
            int select=i;
            MenuButton(row,tabs[i],()=>GovernmentPage(1,select),page==i).Disabled=page==i;
        }
        int V(string key)=>s.Read(key);
        string Person(int id)=>Sim.State.Citizens.TryGetValue(id,out var citizen)?citizen.PersonalName:"Former resident";
        var branches=Sim.RestaurantBranches(n).ToArray();
        var room=branches.FirstOrDefault(x=>x.Slot==V("room"));
        var details=Ui.Column(Ui.PanelCard(desk),4);
        if(room!=null)
        {
            SeatLine(details,$"Kitchen {room.Slot+1}   ·   {room.Place} #{room.Building}   ·   {room.Chef}   ·   {room.Price} gold",Ui.Gold,16);
            if(room.Problem!=null)SeatLine(details,room.Problem,Ui.Red);
        }
        switch(page)
        {
            case 0:
                SeatLine(details,board.Briefing,Ui.Paper);
                SeatLine(details,$"Covers {V("served")}   ·   Free {V("free")}   ·   Visiting diners {V("visitors")}   ·   Receipts {V("receipts")} gold",Ui.Green);
                SeatLine(desk,"Select Menu to serve. A reservation holds the table, leaving food in stock until service. Guests leave if they move away.",Ui.Muted);
                break;
            case 1:
                SeatLine(details,board.Briefing,Ui.Paper);
                SeatLine(details,$"House special   ·   {room?.Special}    /    Preserves made {V("jars")}",Ui.Green);
                SeatLine(desk,"Each ingredient shows the quantity available and the least fresh batch. A four-service cycle brings a local reviewer. A customer keeps at least one gold.",Ui.Muted);
                break;
            case 2:
                SeatLine(details,$"Operating kitchens   {Sim.RestaurantActiveKitchens(n)}/3    ·    Service at one kitchen per decision",Ui.Paper);
                foreach(var branch in branches)
                {
                    var venue=Ui.Column(Ui.PanelCard(desk),4);
                    string stock=branch.Store<0?"unavailable":branch.Store==0?"national":"#"+branch.Store;
                    SeatLine(venue,$"{branch.Slot+1}   {branch.Place} #{branch.Building}   ·   {branch.Chef}   ·   {branch.Price} gold",
                        branch.Slot==V("room")?Ui.Gold:Ui.Paper,16);
                    SeatLine(venue,$"Pantry {stock}    ·    Local dish {branch.Favourite}    ·    Covers {branch.Served}",Ui.Muted);
                    if(branch.Problem!=null)SeatLine(venue,branch.Problem,Ui.Red);
                }
                SeatLine(desk,Sim.HasLocalInventories?"Supply the selected pantry with deliveries or switch to a different nearby depot. The kitchen cannot draw from a distant branch.":
                    "This campaign uses a shared national pantry. Chefs, guests and venues still need to be nearby.",Ui.Muted);
                break;
            case 3:
                SeatLine(details,$"Critic visits {V("reviews")}   ·   Replies {V("replies")}   ·   Missed {V("missed")}",Ui.Paper);
                if(V("requested")>0)SeatLine(details,$"{Person(V("critic"))} requested a tasting at kitchen {V("reviewRoom")+1} by day {V("replyBy")}.",Ui.Gold);
                if(V("reviews")==0)SeatLine(details,"Serve four meals to invite the first local critic. Keep another willing resident near the venue.",Ui.Muted);
                for(int i=0;i<Math.Min(4,V("reviews"));i++)
                {
                    int key=(V("reviews")-1-i)%4;
                    if(V("reviewDay"+key)==0)continue;
                    var card=Ui.Column(Ui.PanelCard(desk),4);
                    SeatLine(card,$"{new CampaignDate(V("reviewDay"+key))}   ·   {Person(V("reviewer"+key))}   ·   {V("rating"+key)}/5 stars",Ui.Gold,16);
                    string status=V("answered"+key)>0?"Tasting served":i==0&&V("requested")>0?"Awaiting reply":"Closed";
                    SeatLine(card,$"{Simulation.RestaurantDishName(V("dish"+key)-1)}   ·   Site #{V("place"+key)}   ·   Quality {V("quality"+key)-10:+0;-0;0}   ·   {status}");
                }
                SeatLine(desk,"Restore a star with a requested tasting. For future visits, train the chef, choose a fresh local favourite or lower the cover price.",Ui.Muted);
                break;
            case 4:
                SeatLine(details,$"Cups {V("wins")}   ·   Missed standard {V("losses")}   ·   Withdrawals {V("withdrawals")}",Ui.Green);
                if(V("contest")==1)
                {
                    SeatLine(details,$"Judge   {Person(V("judge"))}   ·   Kitchen {V("eventRoom")+1}   ·   {Person(V("entrant"))}",Ui.Paper);
                    SeatLine(details,$"Serve {Simulation.RestaurantDishName(V("theme")-1)} by day {V("judging")} from Menu.",Ui.Gold);
                }
                else SeatLine(details,"Competitions alternate seasonal and regional dishes. The judge and original chef must be present for service.",Ui.Paper);
                SeatLine(desk,"A qualifying plate earns a cup, one star and four experience for the chef. It uses the same ingredients as ordinary service.",Ui.Muted);
                break;
        }
        int Section(string key)=>key.Split('-')[0] switch
        {
            "design" or "designate" or "side" or "special" or "jam" or "pickle"=>1,
            "expand" or "room" or "stock" or "close" or "auto" or "supply"=>2,
            "reply"=>3,"contest" or "withdraw"=>4,
            _=>key.StartsWith("menu",StringComparison.Ordinal)?1:0
        };
        return board.Choices.Where(x=>Section(x.Id)==page).OrderBy(x=>x.Problem!=null).ToArray();
    }
}
