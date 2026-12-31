using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private IReadOnlyList<SeatOption> PirateDesk(Node panel,Nation n,SeatBoard board,int page)
    {
        var desk=Ui.Column(panel,7);desk.Name="PirateDesk";
        string[] tabs=["Fleet","Crew","Prizes","Ports","Log"];
        if(page<0||page>=tabs.Length)page=0;
        var row=Ui.Row(desk,6);
        for(int i=0;i<tabs.Length;i++)
        {
            int select=i;
            MenuButton(row,tabs[i],()=>GovernmentPage(1,select),page==i).Disabled=page==i;
        }
        int V(string key)=>n.Seat.Read(key);
        string Person(int id)=>Sim.State.Citizens.TryGetValue(id,out var person)&&person.Nation==n.Id?person.PersonalName:"Vacant";
        var details=Ui.Column(Ui.PanelCard(desk),4);
        int Section(string action)=>action switch
        {
            "ballast" or "auction" or "watch" or "writeoff"=>2,
            "parley"=>3,
            "quartermaster" or "grievance"=>1,
            _ when action.StartsWith("elect-")||action.StartsWith("pay-")=>1,
            _=>0
        };
        if(page==0)
        {
            SeatLine(details,board.Briefing,Ui.Paper);
            var ships=Sim.State.Vessels.Values.Where(v=>v.Nation==n.Id&&v.Kind==VesselKind.Warship&&v.Health>0)
                .OrderByDescending(v=>v.Id==V("ship")).ThenBy(v=>v.Id).Take(6).ToArray();
            if(ships.Length==0)SeatLine(details,"Build a staffed shipyard and commission a warship to call the first boarding vote.",Ui.Gold);
            foreach(var ship in ships)
            {
                var crew=ship.Crew.Distinct().Select(id=>Sim.State.Citizens.GetValueOrDefault(id))
                    .OfType<Citizen>().Where(c=>c.Nation==n.Id&&c.Health>0&&c.Embarked==ship.Id).ToArray();
                SeatLine(details,$"#{ship.Id}   ·   {crew.Length} crew   ·   {crew.Count(c=>c.UnpaidServiceDays>0)} unpaid   ·   Hold {ship.Hold.Sum():0.#}/{Sim.CargoLimit(ship):0.#}   ·   {(ship.TakePrizes?"Boarding":"Gunnery")}",Ui.Gold);
            }
        }
        if(page==1)
        {
            SeatLine(details,$"Captain   {Person(V("captain"))}   ·   Ballot {V("votes")}/{V("voters")}   ·   Quartermaster   {Person(V("quartermaster"))}",Ui.Gold);
            SeatLine(details,$"Last expedition vote   {V("ayes")}/{V("assembly")}   ·   Rejected {V("rejections")}   ·   Unrest {V("discontent")}/12",Ui.Paper);
            SeatLine(details,"Unpaid sailors withhold support. Seven unrest slows sailing by 10%. Pay bonuses improve morale. Settle arrears through the service budget.");
            if(Sim.State.Vessels.TryGetValue(V("command"),out var command)&&command.Nation==n.Id)
            {
                foreach(int id in command.Crew.Distinct().Take(10))
                    if(Sim.State.Citizens.TryGetValue(id,out var c)&&c.Nation==n.Id&&c.Embarked==command.Id&&c.Health>0)
                        SeatLine(details,$"{c.PersonalName}   ·   {c.ServiceDays} days served   ·   {c.Happiness:0} morale   ·   {c.UnpaidServiceDays} days unpaid");
            }
        }
        if(page==2)
        {
            SeatLine(details,$"{V("prizes")} laden captures   ·   {V("landed")/100f:0.##} dry cargo registered at home   ·   {V("sales")} auctions",Ui.Gold);
            if(V("deadline")==0)SeatLine(details,"No current claim. Capture a laden trader under a charter to open the prize book.");
            else
            {
                string pledge=V("promised") switch{1=>"Crew auction",2=>"Harbour watch",_=>"Open terms"};
                string status=V("claimed")>=V("prizes")?"Closed":$"Due day {V("deadline")}";
                SeatLine(details,$"Prize #{V("prizeShip")}   ·   Flagship #{V("prizeFlag")}   ·   {pledge}   ·   {status}",Ui.Paper);
                for(int i=0;i<Nation.ResourceCount;i++)
                    if(V("taken"+i)>0)SeatLine(details,$"{(Sovereign.Core.Resource)i}   ·   Captured {V("taken"+i)/100f:0.##}   ·   Prize {V("prizeHold"+i)/100f:0.##}   ·   Flagship {V("flagHold"+i)/100f:0.##}   ·   Ashore {V("ashore"+i)/100f:0.##}");
                SeatLine(details,"Settle the latest claim before capturing again. Only the first home port earns receipts. Food, gold and mixed loads are excluded.");
            }
        }
        if(page==3)
        {
            SeatLine(details,V("landing")==0?"No prize delivery yet.":$"First receiving port   #{V("landing")}   ·   Delivery day {V("shareDay")}",Ui.Gold);
            SeatLine(details,$"Watch {V("watch")} days   ·   Envoy {V("peaceDays")} days");
            SeatLine(details,"Unload in Fleet at an open home dock or shipyard. A known former owner may consider peace or trade. Finish negotiations in Diplomacy.");
            foreach(var site in Sim.State.Buildings.Values.Where(p=>p.Nation==n.Id&&p.Health>0&&p.Complete&&Simulation.IsPort(p.Kind))
                        .OrderByDescending(p=>p.Id==V("landing")).ThenBy(p=>p.Id).Take(8))
                SeatLine(details,$"#{site.Id}   {site.Kind}   ·   {(Sim.Berth(site.Position) is Sovereign.Core.Point water&&!Sim.NavalBlockade(n.Id,water)?"Open berth":"No safe berth")}");
        }
        if(page==4)
        {
            foreach(var item in n.Seat.Log.AsEnumerable().Reverse().Take(12))
                SeatLine(details,$"{new CampaignDate(item.Day)}   ·   {item.Subject}   {item.Text}");
            return [];
        }
        return board.Choices.Where(o=>Section(o.Id)==page).ToArray();
    }
}
