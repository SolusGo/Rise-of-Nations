using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void DynasticPanel(VBoxContainer panel,Nation n)
    {
        if(n.Seat.Number is not (9 or 10))return;
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        bool imperial=s.Number==9;
        int ruler=n.Leader?.Citizen??0;
        string NameOf(int id)
        {
            if(id==0)return "Vacant";
            if(Sim.State.Citizens.TryGetValue(id,out var person)&&person.Nation==n.Id)return person.PersonalName;
            if(Sim.KnownArchive(n.Id,id) is {} former)return former.Name+(former.Emigrated?" (abroad)":" (deceased)");
            return n.Ministry.History.LastOrDefault(x=>x.Citizen==id)?.Name??"Unrecorded";
        }
        var box=Ui.Column(Ui.PanelCard(panel),5);
        box.Name="DynasticRegister";
        box.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var top=Ui.Row(box,10);
        if(ruler>0)OfficePortrait(top,ruler,46,n.Leader?.Sequence==1?n.Profile?.FounderPortrait:null,n.Profile?.Accent);
        var head=Ui.Column(top,2);
        head.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        SeatLine(head,$"{n.Ministry.Current?.Title??"Interregnum"}   ·   {NameOf(ruler)}",Ui.Gold,16);
        int deadline=V(imperial?"volumeDue":"bondDue");
        string summary=imperial
            ?V("volumeOwner")==0?V("documentedTerm")==n.Leader?.Sequence?"Verified work ready for publication":"Complete and document a work this reign"
              :$"{Simulation.ImperialCollection(V("volumeKind"))}   ·   "+(deadline>0?$"{V("folio")} reviews left":"Sealed for a successor")
            :V("bondStake")==0?$"{V("charters")}/3 franchises   ·   {V("receipts")}/45 gross receipts"
              :$"{NameOf(V("bondPerson"))}   ·   {V("bondStake")} gold in trust   ·   {V("bondLots")}/2 orders";
        SeatLine(head,summary,Ui.Paper,14);
        if(deadline>0)SeatLine(box,$"Last decision day   ·   {new CampaignDate(deadline-1)}   ·   "+
            (imperial?"The last proof is checked the following morning.":"Allow one day to settle after the second order."),
            deadline<=Sim.Day+2?Ui.Red:Ui.Gold,14);
        string label=imperial?"imperial collection":"franchise ledger";
        var toggle=MenuButton(box,"Show "+label,()=>{});
        toggle.Name="DynasticToggle";
        toggle.TooltipText=imperial?"Review the author, living witnesses, inheritance choices and the last three transfers.":
            "Separate gross auction receipts from private deposits. Inspect order terms and upcoming obligations.";
        var detail=Ui.Column(box,5);
        detail.Name="DynasticDetails";detail.Visible=false;
        void Line(string text,Color? colour=null)=>SeatLine(detail,text,colour,14);
        void Details()
        {
            if(imperial)
            {
                int owner=V("volumeOwner");
                if(owner==0)
                {
                    Line("Record the accession once. Completing a building, discovery, monument or new settlement can verify the reign. If the annals came first, add the work afterwards.");
                    if(V("workTerm")==n.Leader?.Sequence&&V("workDay")>0)
                        Line($"Deposit   ·   {(HistoricalEventKind)V("workKind")}   ·   {new CampaignDate(V("workDay"))}",Ui.Green);
                }
                else
                {
                    Line($"{Simulation.ImperialMedium(V("volumeForm"))}   ·   Reign {V("volumeTerm")}   ·   {NameOf(owner)}",Ui.Gold);
                    if(deadline>0)
                    {
                        Line("Archivist   ·   "+NameOf(V("scribe"))+(V("coScribe")==0?"":"   +   "+NameOf(V("coScribe"))));
                        if(V("volumeTown")>0&&Sim.State.Settlements.TryGetValue(V("volumeTown"),out var district)&&district.Nation==n.Id)
                            Line($"{district.Name}   ·   {district.Loyalty:0} loyalty   ·   45 required");
                        Line("Staff changes keep the original deadline. A failed edition costs four trust. The underlying proof survives.",Ui.Muted);
                    }
                    else Line($"Sealed   ·   {new CampaignDate(V("sealedDay"))}   ·   A later sovereign chooses how to use this book.",Ui.Green);
                }
                Line("Private instruction costs three trust. A descendant gains up to twelve skill points, another heir up to six. Public reading instead raises trust by four and temporarily trades 4% influence for 10% research.");
                Line("Public works teach Administration, discoveries Intelligence, monuments Integrity and new settlements Diplomacy. Earlier records with no category teach Foresight.",Ui.Muted);
                if(V("transmissions")>0)
                {
                    Line("Recent readings",Ui.Gold);
                    for(int i=0;i<Math.Min(3,V("transmissions"));i++)
                    {
                        int slot=(V("transmissions")-1-i)%3;
                        string route=V("reading"+slot) switch{1=>"Public reading",2=>"Descendant’s lesson",_=>"Court lesson"};
                        Line($"{new CampaignDate(V("opened"+slot))}   ·   {Simulation.ImperialCollection(V("category"+slot))}   ·   {route}\n"+
                            $"{NameOf(V("from"+slot))} → {NameOf(V("to"+slot))}");
                    }
                }
                Line("A reading never qualifies as a new accomplishment. A regent must leave the collection for the next sovereign.",Ui.Muted);
            }
            else
            {
                Line($"Treasury   ·   {n.Treasury:N2} gold   ·   Bond fees collected {V("royalFees")}   ·   Settled {V("settledBonds")}",Ui.Gold);
                Line($"Monopoly penalty   ·   −{5*V("charters")}% trade   ·   Boycotts after broken bonds {V("failedBonds")}   ·   Open routes {V("fairDays")} days");
                if(V("factor")>0)Line("Household licensee   ·   "+NameOf(V("factor")));
                if(V("bondStake")==0)
                    Line("Sell a franchise, then invite a private deposit while at least three decision days remain after signing. The merchant keeps at least two gold. Each new deposit needs another sale.");
                else
                {
                    Line($"{Simulation.RoyalLicenceName(V("bondRoute"))}   ·   Signed {new CampaignDate(V("bondStart"))}",Ui.Gold);
                    Line($"{V("bondLots")-V("bondSales")} material lots   ·   {V("bondSales")} certified market shifts   ·   {V("bondStake")} private gold");
                    Line("A successor inherits the original deadline. Further auctions can extend the charter, but the deposit still falls due on schedule.");
                }
                Line("After two orders, collect the deposit as Crown revenue or refund it and release one licence for four trust and temporary hauling benefits.");
                Line("Withdraw early for four authority to return the deposit safely. Lapse or loss of the last charter returns the money and adds a boycott penalty of 8% trade and two happiness.",Ui.Muted);
                if(V("bondStrike")>0)Line("Hear the merchants or convene a tribunal to reopen bonding.",Ui.Red);
            }
            if(Sim.PresumptiveHeir(n.Id) is {} heir)Line("Next in the hereditary line   ·   "+NameOf(heir.Id),Ui.Green);
            var links=Flow(detail);
            MenuButton(links,"Succession",()=>MinistryPage(2));
            MenuButton(links,"Accession",()=>MinistryPage(0,ceremony:true));
            MenuButton(links,"Prior reigns",()=>MinistryPage(3));
        }
        toggle.Pressed+=()=>{
            detail.Visible=!detail.Visible;
            toggle.Text=(detail.Visible?"Hide ":"Show ")+label;
            if(detail.Visible&&detail.GetChildCount()==0)Details();
        };
    }
}
