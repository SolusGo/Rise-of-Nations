using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowOfficeBook(VBoxContainer panel,Nation n,OfficeBook book)
    {
        var seat=n.Seat;
        int V(string key)=>seat.Read(key);
        string Read(OfficeField field)
        {
            int v=field.Read(seat);
            if(v<=0)return field.Entry(v);
            if(field.Kind==OfficeValueKind.Citizen&&Sim.State.Citizens.TryGetValue(v,out var person))
                return person.PersonalName+(person.Health<=0||person.Nation!=n.Id?" (former)":"");
            if(field.Kind==OfficeValueKind.Settlement&&Sim.State.Settlements.TryGetValue(v,out var town))return town.Name;
            return field.Entry(v);
        }
        string Field(int i)=>book.Fields[i].Caption+"  "+Read(book.Fields[i]);
        var heading=char.ToUpperInvariant(book.Title[0])+book.Title[1..];
        string advice=book.Advice.Length>0?book.Advice:ApproachFor(book.Number)?.Check??book.Vow;
        var rows=RoyalRoll(panel,"District"+book.Number,book.Title,heading,Field(0)+"  ·  "+Field(1),advice);
        for(int i=2;i<book.Fields.Count;i+=2)
            SeatLine(rows,Field(i)+(i+1<book.Fields.Count?"  ·  "+Field(i+1):""),Ui.Paper,14);
        int last=book.LastOrderDay(seat);
        if(last>=Sim.Day)
            SeatLine(rows,$"Last order  ·  day {last}"+(last==Sim.Day?"  ·  Today":""),Ui.Gold,14);
        if(book.Number==191 && Sim.InspectGuild(n.Id) is {} plan)
        {
            SeatLine(rows,$"{plan.District}  ·  Jobs underway    {plan.Houses} homes   {plan.Roads} roads   {plan.Civic} civic",Ui.Paper,14);
            if(plan.Required>0)
            {
                if(plan.Houses>0 && plan.Contract=="Housing")
                    SeatLine(rows,$"Market income {n.Money.LastMarketIncome:0.##}  ·  Payroll paid {n.Money.LastPayroll:0.##}  ·  Unpaid records {n.MissedPay?.Count??0}",Ui.Muted,14);
                string proof=plan.Legacy?"Original net count":plan.First==0?"Awaiting delivery":
                    $"Filed #{plan.First}"+(plan.Second==0?"":$" and #{plan.Second}");
                SeatLine(rows,$"{plan.Contract}   {plan.Delivered}/{plan.Required} eligible  ·  day {plan.Deadline}  ·  {proof}",
                    plan.Delivered>=plan.Required?Ui.Green:Ui.Gold,14);
                SeatLine(rows,V("modelShown")>0?"Model shown. The extension is already included.":"District consultation available once per award.",Ui.Muted,14);
            }
            SeatLine(rows,$"Jury record  ·  Accepted {V("commissions")}   Rejected {V("rejected")}   Amended {V("amendments")}",Ui.Paper,14);
        }
        if(book.Number==192 && Sim.InspectFleet(n.Id) is {} fleet)
        {
            SeatLine(rows,$"{fleet.Platform}  ·  Proven {fleet.Proven}  ·  {fleet.Inventory} ready for delivery",Ui.Paper,14);
            SeatLine(rows,$"Road trials {(fleet.Road?"available":"closed")}  ·  Army trials {(fleet.Army?"available":"closed")}  ·  Market circuits completed {V("circuits")}",Ui.Paper,14);
            if(fleet.Due>0)SeatLine(rows,$"{fleet.Contract}  ·  day {fleet.Due}  ·  {fleet.Requirement}",Ui.Gold,14);
            SeatLine(rows,$"Orders lost {V("lapsed")}  ·  Refits {V("refits")}  ·  Fleet services {V("inspections")}",Ui.Muted,14);
        }
        if(book.Number==193 && Sim.InspectCollection(n.Id) is {} shop)
        {
            SeatLine(rows,$"{shop.Design}  ·  {shop.Rack} on display  ·  {shop.Price} gold each  ·  {shop.Cloth:0.#} local textiles",Ui.Paper,14);
            SeatLine(rows,$"Eligible buyer  ·  {shop.Customer}    Seasons credited  ·  {shop.SoldIn}",Ui.Paper,14);
            SeatLine(rows,$"Receipts {V("receipts")} gold  ·  Woven {V("woven")}  ·  Lost {V("unsold")}  ·  Retired {V("discarded")}",Ui.Muted,14);
            SeatLine(rows,shop.OpeningDay>0
                ? $"{shop.Next}  ·  Two packed for day {shop.OpeningDay}. Sell or give away the remaining {shop.Rack} by day {shop.OpeningDay-1}."
                : $"Season ends on day {shop.LastDay}  ·  The last three days allow an advance collection.",Ui.Gold,14);
        }
        if(book.Number==194)
        {
            SeatLine(rows,$"Expeditions completed {V("journeys")}  ·  Inland {V("completedFairs")}/{V("fairs")}  ·  Joint charters {V("charters")}",Ui.Paper,14);
            SeatLine(rows,$"Bundles sold {V("fairSales")}  ·  Lost {V("lostBundles")}  ·  Caucuses backed {V("backed1")} / {V("backed2")}",Ui.Muted,14);
            if(V("caravan")>0)
            {
                string cargo=V("fair")==0?"Voyage or commercial delivery":
                    $"Market #{V("fair")}  ·  {(V("firstClient")==0?2:1)} bundles left";
                SeatLine(rows,$"House {V("house")}  ·  {cargo}  ·  day {Sim.Day+V("caravan")-1}",Ui.Gold,14);
            }
        }
        if(book.Number==122)
        {
            string[] duties=["Provisions","Mines","Guard"];
            int first=V("holdFirst");
            SeatLine(rows,$"Reserve priority   ·   {duties[first]} → {duties[(first+1)%3]} → {duties[(first+2)%3]}",Ui.Gold,14);
            for(int i=0;i<3;i++)
            {
                int bit=1<<i;
                bool served=(V("duty")&bit)!=0,missed=(V("holdMissed")&bit)!=0;
                string state=served?"Served":missed?"Unpaid":(V("holdCovered")&bit)!=0?"Compensated":
                    V("house"+i)>0?"Awaiting review":"Unassigned";
                SeatLine(rows,duties[i]+"  ·  "+state,served?Ui.Green:missed?Ui.Gold:Ui.Paper,14);
            }
            SeatLine(rows,$"Full reviews  {V("complete")}/4  ·  Reliefs called  {V("holdSuccessions")}",Ui.Paper,14);
        }
        else if(book.Number is >=136 and <=165 && V("riteDays")>0)
            SeatLine(rows,$"Joint service under review   ·   {V("riteDays")} reviews remaining",Ui.Gold,14);
        else if(book.Number==183&&V("days")>0)
            SeatLine(rows,$"Last delivery  ·  day {Sim.Day+V("days")-1}  ·  {(V("overtime")>0?"Extension used":"Standard term")}",Ui.Gold,14);
        if(n.Ministry.Current?.Register is {Handover:{} transfer} term&&
            term.Charter==book.Government&&transfer.Commitments.Length>0)
            SeatLine(rows,"At accession  ·  "+transfer.Commitments,Ui.Muted,14);
        SeatLine(rows,advice,Ui.Muted,14);
    }
}
