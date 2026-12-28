using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // Called from --command-check on a disposable copy of the opening map.
    // No personal profiles, saves or preferences are written.
    private void DispatchChecks()
    {
        static void Require(bool ok,string detail)
        {
            if (!ok) throw new InvalidOperationException("Dispatch check · "+detail);
        }
        var original=Sim;
        var options=_options;
        try
        {
            Sim=Simulation.Load(_rules,original.Save());
            _memory=new SelectionMemory(Sim);
            _options=new() { WarnFood=false };
            Point centre=Sim.State.Nations[0].Capital;
            if (Sim.Rules.Buildings[BuildingKind.Barracks].Technology is string technology)
            {
                Sim.State.Nations[0].Research.Completed.Add(technology);
                if (Sim.HasAges && AgeBook.Current.ById.TryGetValue(technology,out var topic))
                    Sim.Studies(0).Age=Math.Max(Sim.Studies(0).Age,topic.Age);
            }
            var yards=new List<Building>();
            for(int i=0;i<128 && yards.Count<2;i++)
            {
                var p=centre+Point.Polar(i*Mathf.Pi/16,10+i/32*3);
                if(!Sim.Place(0,BuildingKind.Barracks,p,out _)) continue;
                var site=Sim.State.Buildings.Values.Last();
                site.Progress=1;
                yards.Add(site);
            }
            Require(yards.Count==2,"No room for two barracks");
            _nextAlert=0;
            DispatchCentre();
            Require(_outstanding.ContainsKey(FreeHands) && _outstanding[Unstaffed].Members.Count>=2,"Idle or vacant sites missing");
            foreach(string tab in new[] {"Army","Buildings","Preferences","Recent","Workers"})
                Press(_overlay!,tab);
            Press(_overlay!,"All idle");
            Require(Workers.Count>0 && Soldiers.Count==0,"Idle selection");
            ChooseSites(yards.Select(b=>b.Id));
            ShowSites();
            Press(_overlay!,"Set maximum");
            Require(yards.All(b=>b.MaximumWorkers==1),"Batch staffing limit");
            Press(_overlay!,"Fill vacancies");
            Require(yards.All(b=>Sim.Workers(b.Id)==1),"Batch idle assignment");
            Require(_history[^1] is { Kind: Participants.Buildings, Accepted:2 } && !Repeatable(_history[^1]),
                "Batch actions must appear in history without repeat");
            Press(_overlay!,"Rally points");
            Press(_overlay!,"Place on map");
            Require(_rallyArmed,"Rally not armed");
            var pos=Enumerable.Range(0,32).Select(i=>centre+Point.Polar(i*Mathf.Pi/16,7))
                .First(p=>Sim.Terrain.Walkable(p) && !Sim.BlocksMovement(0,p) && Sim.At(p)==null &&
                    yards.All(b=>Sim.TravelRoute(Sim.BuildingEntrance(b),p,0).Count>0));
            ApplyRally(pos);
            Require(yards.All(b=>Sim.RallyFor(b)?.Position==pos),"Shared rally");
            ClearSelection();
            Reports();
            Press(_overlay!,"Accepted 2");
            Require(_sites.SetEquals(yards.Select(b=>b.Id)) && CountSelected==0,"Select rallied buildings from history");
            ShowRally();
            Press(_overlay!,"Pause");
            Require(yards.All(b=>Sim.RallyFor(b)?.Disabled==true),"Flag not suspended");
            Press(_overlay!,"Resume");
            Require(yards.All(b=>Sim.RallyFor(b)?.Disabled==false),"Flag not resumed");
            Press(_overlay!,"Clear");
            Require(yards.All(b=>Sim.RallyFor(b)==null),"Shared rally not removed");
            GD.Print("PASS dispatch categories, idle selection, batch staffing and shared rally placement, pause, resume and clear");
        }
        finally
        {
            CloseOverlay();
            ClearSelection();
            _options=options;
            Sim=original;
            _memory=new SelectionMemory(original);
            _lastDuty.Clear();
            _outstanding.Clear();
            _alerts.Clear();
            _alertTimes.Clear();
            _nextAlert=0;
            _history.Clear();
            _pulseAt=-100;
            _chartMap.ClearTestSignals();
            _hud?.Refresh(true);
        }
    }
}
