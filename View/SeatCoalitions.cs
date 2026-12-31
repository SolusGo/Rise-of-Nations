using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void CoalitionPanel(Node panel,Nation nation,Action refresh)
    {
        var s=nation.Seat;var data=s.Parties;
        void Text(string body,Color? colour=null,int size=14)=>SeatLine(panel,body,colour,size);
        void Resolve(string? refusal)
        {
            if(refusal!=null)GovernmentPage(4,0,refusal);
            else refresh();
        }
        void Review(int id)
        {
            var law=SeatLaw.Book[id];
            var list=SeatLaw.Book.Values.Where(a=>a.Reform==law.Reform).ToArray();
            int page=Array.FindIndex(list,x=>x.Id==id)/10*10;
            GovernmentPage(law.Reform?8:5,page);
        }
        void Docket(CoalitionPledge promise)
        {
            if(promise.Bill>0)MenuButton(panel,"Review "+SeatLaw.Book[promise.Bill].Name,()=>Review(promise.Bill));
            else foreach(var bill in Simulation.CoalitionDocket(promise.Group).Where(l=>!s.Statutes.ContainsKey(l.Id)).Take(3))
                MenuButton(panel,"Review "+bill.Name,()=>Review(bill.Id));
        }
        Text("Coalition agreement",Ui.Gold,18);
        if(s.Coalition>=0)
        {
            if(data?.Pledge is {} promise)
            {
                Text($"{promise.Group}   ·   pass {Simulation.PledgeName(promise)} before day {s.CoalitionEnd}",Ui.Gold);
                if(promise.Passed!=0)
                    Text("Delivered by "+SeatLaw.Book[promise.Passed].Name+". Repeal or replacement before review can reopen the pledge.",Ui.Green);
                else
                {
                    Docket(promise);
                    if(!promise.Extended)MenuButton(panel,"Extend by four days   ·   −5 authority",()=>Resolve(Sim.ExtendAlliance(nation.Id)));
                    else Text("Extension used. The deadline is final.",Ui.Muted);
                }
            }
            else Text($"Existing {(PoliticalInterest)s.Coalition} pact   ·   retain a sponsored law until day {s.CoalitionEnd}.");
        }
        else if(data?.Breach is {} breach)
        {
            Text($"Broken agreement   ·   pass {Simulation.PledgeName(breach)} before day {data.GraceEnd} to recover three trust and six relations. New negotiations are suspended until then.",Ui.Red);
            Docket(breach);
        }
        else Text("A partner adds eight points to sponsored measures. Pass the promised legislation within eight days to gain four trust. A default costs seven trust and nine relations.",Ui.Muted);
        if(data!=null)Text($"Agreements honoured {data.Kept}   ·   broken {data.Broken}   ·   reconciled {data.Repaired}",Ui.Muted,13);
        bool free=s.Coalition<0&&data?.Breach==null;

        Text("Organised interests",Ui.Gold,18);
        if(s.Factions.Count==0)Text("No active organisation. A shortage, long war, pollution or local grievance can mobilise a represented group.",Ui.Muted);
        string Speaker(int id)=>Sim.State.Citizens.TryGetValue(id,out var person)&&person.Nation==nation.Id?person.PersonalName:"Vacant";
        foreach(var f in s.Factions.Values)
        {
            var rival=s.Factions.GetValueOrDefault((int)f.Rival);
            Text(f.Emblem()+"   "+f.Name+(s.Coalition==(int)f.Group?"   ·   partner":""),new Color(f.Colour),17);
            Text($"Founded day {f.Since}   ·   {Speaker(f.Speaker)}   ·   {f.Platform()}");
            Text($"{f.Group}   ·   {f.Members} members   ·   {f.Seats}% of adults   ·   {f.Support}% backing within the group");
            Text(f.Grievance+"   ·   Rival "+(rival?.Name??f.Rival.ToString())+(f.Quiet>0?$"   ·   quiet for {f.Quiet} days":""),Ui.Muted);
            if(f.Ballots.Count>0)
                foreach(var ballot in f.Ballots.TakeLast(3).Reverse())
                    Text($"Term {ballot.Term}   ·   day {ballot.Day}   ·   {ballot.Votes}/{ballot.Total} candidate votes"+
                        (ballot.Districts>0?$"   ·   {ballot.Seats}/{ballot.Districts} districts":"")+(ballot.Won?"   ·   elected":""),Ui.Muted,13);
            else if(f.Elections.Count>0)Text("Earlier candidate votes   ·   "+string.Join(", ",f.Elections),Ui.Muted);
            var law=SeatLaw.Book[f.Priority];
            if(s.Statutes.ContainsKey(law.Id))Text(law.Name+"   ·   in force",Ui.Green);
            else
            {
                var prediction=Sim.PredictAct(nation.Id,law.Id);
                Text(prediction.Forecast,Ui.Muted);
                MenuButton(panel,$"Review {law.Name}   ·   {prediction.Gold} gold",()=>Review(law.Id));
                if(free&&law.Supporter==f.Group)
                    MenuButton(panel,$"Pledge {law.Name} to {f.Group}",()=>Resolve(Sim.FormAlliance(nation.Id,f.Group,law.Id)));
            }
        }
        Text("Constituencies",Ui.Gold,18);
        if(free)Text("An open agreement accepts any new measure sponsored by that group. Existing laws do not count.",Ui.Muted);
        foreach(var group in Enum.GetValues<PoliticalInterest>())
        {
            int i=(int)group;
            if(s.Census.Members[i]==0)continue;
            Text($"{group}   ·   {s.Census.Members[i]} represented   ·   {Speaker(s.Census.Speaker[i])}   ·   relations {s.Relations[i]:+0;-0;0}");
            if(free)MenuButton(panel,"Open agreement with "+group,()=>Resolve(Sim.AllyInterest(nation.Id,group)));
        }
        if(data?.History is {Count:>0} history)
        {
            Text("Political record",Ui.Gold,18);
            foreach(var item in history.AsEnumerable().Reverse()) Text($"Day {item.Day}   ·   {item.Name}   ·   {item.Result}",Ui.Muted,13);
        }
    }
}
