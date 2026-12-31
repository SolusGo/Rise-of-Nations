using Sovereign.Core;

internal static class SeatEventsChecks
{
    public static void Run(Balance rules)
    {
        foreach(var e in SeatDebates.Book.Values)
        {
            if (e.First.Name==e.Second.Name || e.Law==0 && e.First.Cost>0 && e.Second.Cost>0 || e.First.Days<=0 || e.Second.Days<=0)
                throw new InvalidDataException(e.Title);
        }
        var sim=Simulation.New(rules,42);
        var n=sim.State.Nations[0];
        var first=SeatDebates.Book.Values.First(e=>e.Trigger==SeatTrigger.Culture);
        n.Agenda.Pending=new(first.Id,sim.Day,sim.Day+5,n.Leader!.Citizen,"Assembly");
        n.SetTreasury(100);
        var copy=Simulation.Load(rules,sim.Save());
        foreach(var game in new[]{sim,copy})
        {
            if(game.ResolveDocket(0,first.Id,false)!=null || game.ResolveDocket(0,first.Id,false)==null)
                throw new InvalidOperationException("Political event resolution was lost or repeated.");
            game.State.Nations[0].Agenda.Validate();
        }
        if(sim.Save()!=copy.Save())throw new InvalidOperationException("Petition replay diverged.");
        int branches=Simulation.New(rules,42).CheckDocketBranches();
        Console.WriteLine($"{SeatDebates.Book.Count} political petitions, {branches} resolutions and delayed consequences checked. Pending resolution replays exactly once.");
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal int CheckDocketBranches()
        {
            var n=State.Nations[0];
            var s=n.Seat;
            var term=n.Ministry.Current!;
            int branches=0;
            if(SeatDebates.Book.Count!=500 || Enum.GetValues<SeatTrigger>().Any(t=>!SeatDebates.ByTrigger.ContainsKey(t)))
                throw new InvalidOperationException("Event roster or trigger family missing.");
            foreach(var item in SeatDebates.Book.Values)
            foreach(bool second in new[]{false,true})
            {
                var reply=second?item.Second:item.First;
                n.Agenda=new SeatAgenda {Pending=new(item.Id,Day,Day+5,n.Leader!.Citizen,"Test hearing")};
                s.Statutes.Clear();
                s.Legislated=0;
                s.Trust=65;
                s.Legitimacy=50;
                n.Ministry.Approval=80;
                term.Standing=50;
                Array.Clear(s.Relations);
                if (item.Law>0)
                {
                    // Ratify an actual repeal with a chamber favouring the
                    // challenger. An ordinary petition bypasses no law checks.
                    s.Statutes.Add(item.Law,0);
                    s.Census.Begin();
                    s.Census.Adults=5;
                    s.Census.Members[(int)item.Other]=5;
                    s.Census.Mood[(int)item.Other]=400;
                }
                n.SetTreasury(100);
                int slot=(int)reply.Skill;
                term.Skills[slot]=50;
                if(ResolveDocket(0,item.Id,second) is {} blocked)
                    throw new InvalidOperationException($"{item.Title} · {reply.Name} · {blocked}");
                if (n.Treasury!=100-reply.Cost || n.Agenda.Pending!=null || n.Agenda.FollowUp?.Due!=Day+reply.Days ||
                    n.Agenda.Closed.Count!=1 || n.Agenda.Closed[0].Resolution!=reply.Name ||
                    s.Trust!=65+reply.Trust-(reply.Repeal?2:0) || s.Legitimacy!=50+reply.Legitimacy ||
                    term.Standing!=50+reply.Standing || item.Law>0 && s.Statutes.ContainsKey(item.Law)==reply.Repeal ||
                    ResolveDocket(0,item.Id,!second)==null)
                    throw new InvalidOperationException($"Incorrect immediate response · {item.Title} · {reply.Name}");
                n.Agenda.Validate();
                State.Tick+=(long)(reply.Days*Rules.SecondsPerDay*Rules.TickRate);
                SeatEventsDay(n);
                SeatEventsDay(n);
                if(n.Agenda.FollowUp!=null || term.Skills[slot]!=50+reply.Gain)
                    throw new InvalidOperationException($"Incorrect follow-up · {item.Title} · {reply.Name}");
                branches++;
            }
            return branches;
        }
    }
}
