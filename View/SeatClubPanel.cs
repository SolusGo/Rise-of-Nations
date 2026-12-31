using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private IReadOnlyList<SeatOption> ClubDesk(Node panel,Nation n,SeatBoard board,int page)
    {
        var s=n.Seat;
        string[] tabs=s.Number switch
        {
            357=>["Club","Players","Transfers","Fixtures","Results"],
            363=>["Gym","Climbers","Route setting","Contests","Results"],
            _=>["Organisation","Roster","Practice","Matches","Results"]
        };
        int Group(string id)
        {
            string key=id.Split('-')[0];
            return s.Number switch
            {
                357=>key switch{"academy" or "join" or "prospect" or "promote" or "parade"=>1,
                    "budget" or "loan" or "domestic" or "release"=>2,_=>3},
                363=>key switch{"attempt" or "climber" or "train" or "coach" or "clinic" or "project"=>1,
                    "meet" or "world"=>3,_=>2},
                _=>key switch{"sign" or "trial" or "renew" or "promote" or "coach" or "analyst"=>1,
                    "training" or "scrim" or "plan" or "review"=>2,_=>3}
            };
        }
        var desk=Ui.Column(panel,7);
        desk.Name="ClubDesk";
        var heading=Ui.Row(desk,8);
        NationFlags.Add(heading,new Vector2(52,34),_view.Nations.Flag(0));
        Ui.Text(heading,n.Name,19,Ui.Gold);
        Ui.Space(heading);
        Ui.Text(heading,$"{n.Treasury:0} gold",16,Ui.Paper);
        var tabsRow=Ui.Row(desk,6);
        for(int i=0;i<tabs.Length;i++)
        {
            int tab=i;
            MenuButton(tabsRow,tabs[i],()=>GovernmentPage(1,tab),i==page).Disabled=i==page;
        }
        if(page==0)
        {
            SeatLine(desk,board.Briefing,Ui.Paper);
            return board.Choices;
        }
        if(page==4)
        {
            SeatLine(desk,"Recent competition results",Ui.Gold,16);
            var fixtures=Sim.ClubResults(n.Id).ToArray();
            if(fixtures.Length==0)SeatLine(desk,"No recorded contests yet.",Ui.Muted);
            foreach(var line in fixtures)SeatLine(desk,line);
            if(s.Number==381)
            {
                SeatLine(desk,$"{s.Read("titles")} national titles   ·   {s.Read("finals")} international finals won   ·   {s.Read("forfeits")} forfeits",Ui.Gold);
                SeatLine(desk,$"Income {s.Read("income")}   ·   Fees {s.Read("fees")}   ·   Net {s.Read("income")-s.Read("fees")} gold");
                SeatLine(desk,$"Sponsor reviews   ·   {s.Read("sponsorsKept")} satisfied   ·   {s.Read("missedDeals")} missed");
                if(s.Read("lastContract")>0)SeatLine(desk,$"Last review {new CampaignDate(s.Read("lastContract"))}   ·   {s.Read("lastPayment")} gold");
                for(int i=0;i<3;i++)
                {
                    int id=s.Read("former"+i);
                    if(id==0)continue;
                    string name=Sim.State.Citizens.TryGetValue(id,out var old)?old.PersonalName:"Former player #"+id;
                    SeatLine(desk,$"{name}   ·   Departed   ·   {s.Read("formerWon"+i)}/{s.Read("formerPlayed"+i)} wins",Ui.Muted);
                }
            }
            else if(s.Number==363)
                SeatLine(desk,$"{s.Read("tops")} ascents   ·   {s.Read("flashes")} flashes   ·   {s.Read("cups")} cups   ·   {s.Read("dues")} gold in dues",Ui.Gold);
            else SeatLine(desk,$"{s.Read("league")} league titles   ·   {s.Read("cups")} cups   ·   {s.Read("graduates")} academy graduates",Ui.Gold);
            var results=s.Log.AsEnumerable().Reverse().Where(e=>e.Day>=s.Founded).Take(20).ToArray();
            SeatLine(desk,"Club diary   ·   Latest decisions and reports",Ui.Gold,16);
            if(results.Length==0)SeatLine(desk,"Your first results will appear here.",Ui.Muted);
            foreach(var entry in results)
                SeatLine(desk,$"{new CampaignDate(entry.Day)}   ·   {entry.Subject}    {entry.Text}");
            return Array.Empty<SeatOption>();
        }
        if(page==1)
        {
            string[] roles=s.Number switch
            {
                357=>["Keeper","Defender","Midfield","Striker","Academy"],
                363=>["Climber I","Climber II","Climber III"],
                _=>["Vanguard","Anchor","Caller","Substitute","Academy"]
            };
            for(int i=0;i<roles.Length;i++)
            {
                int V(string key)=>s.Read(key+i);
                int id=V(s.Number==357?"member":"player");
                if(!Sim.State.Citizens.TryGetValue(id,out var player))
                {SeatLine(desk,roles[i]+"   ·   Vacant",Ui.Muted);continue;}
                var card=Ui.Column(Ui.PanelCard(desk),4);
                SeatLine(card,$"{roles[i]}   ·   {player.PersonalName}   ·   Exertion {V("load")}/100",V("load")>55?Ui.Red:Ui.Gold,16);
                string form=s.Number switch
                {
                    357=>i==4?$"Academy credits {s.Read("credit")}/6":$"Practice {V("practice")}/24   ·   "+(V("homegrown")==1?"Academy graduate":"Senior signing"),
                    363=>$"Skill {V("skill")}/32   ·   {V("wins")} ascents   ·   {V("tries")} attempts here   ·   "+
                        (V("injury")>Sim.Day?$"Recovery until {new CampaignDate(V("injury"))}":"Fit"),
                    _=>$"Contract to {new CampaignDate(V("ends"))}   ·   Skill {V("skill")}/20   ·   Form {V("form"):+0;-0;0}   ·   Wins {V("wins")}/{V("games")}"
                };
                SeatLine(card,form);
            }
        }
        else SeatLine(desk,board.Briefing,Ui.Paper);
        var options=board.Choices.Where(o=>Group(o.Id)==page).ToArray();
        if(options.Length==0)SeatLine(desk,"Set up the team or venue first.",Ui.Muted);
        return options;
    }
}
