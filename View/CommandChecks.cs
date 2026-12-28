using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // Only --render-check --command-check enters this disposable campaign.
    private async Task CommandChecks(string[] args)
    {
        try
        {
            string output=args.First(x=>x.StartsWith("--output="))[9..];
            async Task Frame()
            {
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            async Task Shot(string tag="")
            {
                await Frame();
                await Frame();
                string target=tag==""?output:Path.Combine(Path.GetDirectoryName(output)!,Path.GetFileNameWithoutExtension(output)+"-"+tag+".jpg");
                using var img=GetViewport().GetTexture().GetImage();
                if(img.SaveJpg(target,.92f)!=Error.Ok) throw new IOException(target);
                GD.Print($"Captured {tag} {img.GetWidth()}x{img.GetHeight()}");
            }
            void Require(bool ok,string name)
            {
                if(!ok) throw new InvalidOperationException(name);
            }
            void Mouse(MouseButton button,bool pressed,Vector2 p,bool shift=false,bool alt=false,bool ctrl=false)
            {
                using var click=new InputEventMouseButton {Position=p,ButtonIndex=button,Pressed=pressed,ShiftPressed=shift,AltPressed=alt,CtrlPressed=ctrl};
                MouseButtonInput(click);
            }
            void Click(Point target,bool shift=false,bool force=false)
            {
                var p=Project(target);
                Mouse(MouseButton.Right,true,p,shift,force);
                Mouse(MouseButton.Right,false,p,shift,force);
            }
            void KeyPress(Key code,bool ctrl=false,bool shift=false)
            {
                using var key=new InputEventKey {PhysicalKeycode=code,Pressed=true,CtrlPressed=ctrl,ShiftPressed=shift};
                Require(AdvancedKey(key),"Ignored shortcut "+code);
            }

            _options=new() { WarnFood=false };
            _visualOptions=_visualOptions with {Daylight=true};
            int previous=_rules.StartingCitizens;
            int count=args.Contains("--large-selection")?500:args.Contains("--hundred")?100:40;
            _rules.StartingCitizens=count+10;
            var sim=Simulation.New(_rules,42,world:new WorldSettings(MapSize.Small,1,Diplomacy:true,Food:new(){Automatic=false}));
            _rules.StartingCitizens=previous;
            Mount(sim,true);
            SetSpeed(0);
            Camera.Zoom(7);
            Camera.Animate(1,Vector2.Zero,0);
            await Frame();
            await Frame();
            NavigationChecks();
            DispatchChecks();
            var centre=Sim.State.Nations[0].Capital;
            var units=Sim.State.Citizens.Values.Where(c=>Sim.CanOrder(c,0)).Take(count+10).ToArray();
            Require(units.Length==count+10,"Not enough test residents");
            for(int i=0;i<units.Length;i++)
            {
                var c=units[i];
                if(i<count)
                {
                    c.Unit=(i%10) switch {0=>UnitKind.FlagBearer,1 or 2=>UnitKind.Archer,3=>UnitKind.Scout,_=>UnitKind.Infantry};
                    c.Health=Sim.Rules.Units[c.Unit.Value].Health;
                    c.Order=Order.Hold;
                    c.Activity=Activity.Guarding;
                    c.Rations=3;
                }
                c.Position=centre+new Point((i%10-4.5f)*1.45f,7+i/10*1.5f);
                c.OrderPoint=c.Position;
            }
            Mount(sim,true);
            SetSpeed(0);
            Camera.Zoom(5);
            Camera.Animate(1,Vector2.Zero,0);
            Camera.Focus(centre+new Point(6,6),true);
            await Frame();
            Rect2 viewport=GetViewport().GetVisibleRect();
            SelectArea(viewport,false);
            if(count==40) Require(CountSelected==50,"Mixed box selected "+CountSelected);
            else ChooseUnits(units.Select(c=>c.Id));
            KeyPress(Key.Tab,true);
            Require(Workers.Count==0 && Soldiers.Count==count,"Military filter");
            KeyPress(Key.Tab,false,true);
            Require(Workers.Count==10 && Soldiers.Count==0,"Civilian filter");
            KeyPress(Key.Backspace);
            Require(CountSelected==count+10,"Snapshot restoration");
            if(count==40)
            {
                Require(BoxMembers(viewport,"Workers",true).Length==10 && BoxMembers(viewport,"Military").Length==count,"Filtered drag");
                int removed=_tiles[0].Members.Length;
                using var remove=new InputEventMouseButton{ButtonIndex=MouseButton.Left,ShiftPressed=true,Pressed=true};
                Portrait(_tiles[0].Members,remove);
                Require(CountSelected==50-removed,"Portrait subtraction");
                FilterTo(UnitFilter.All);
                Require(CountSelected==50,"Portrait restoration");
                var pressed=Camera.UnprojectPosition(_view.PersonPoint(units[0]));
                Mouse(MouseButton.Left,true,pressed,true);
                Mouse(MouseButton.Left,false,pressed,true);
                Require(CountSelected==49,"Shift removal");
                Mouse(MouseButton.Left,true,pressed,true);
                Mouse(MouseButton.Left,false,pressed,true);
                Require(CountSelected==50,"Shift addition");
                Mouse(MouseButton.Left,true,pressed,ctrl:true);
                Mouse(MouseButton.Left,false,pressed,ctrl:true);
                Require(CountSelected==4 && People(Selection).All(c=>c.Unit==UnitKind.FlagBearer),"Ctrl equivalent type");
                FilterTo(UnitFilter.All);
                if(args.Contains("--layouts"))
                {
                    var window=GetWindow();
                    var restore=window.Size;
                    foreach(var size in new[]{new Vector2I(1280,720),new(1366,768),new(1600,900),new(1920,1080),new(2560,1440),new(2560,1080)})
                    {
                        window.Size=size;
                        await Frame(); await Frame(); await Frame();
                        _hud?.Refresh(true);
                        await Frame(); await Frame();
                        var viewportNow=GetViewport().GetVisibleRect().Grow(1);
                        Require(_chartMap.IsVisibleInTree() && viewportNow.Encloses(_chartMap.GetGlobalRect()),"Map not visible "+size);
                        foreach(var tile in _tiles)
                            Require(viewportNow.Encloses(tile.Button.GetGlobalRect()) && !tile.Button.GetGlobalRect().Intersects(_chartMap.GetGlobalRect()),"Portrait clipped "+size);
                        await Shot($"layout-{size.X}-{size.Y}");
                    }
                    window.Size=restore;
                    await Frame();await Frame();
                    viewport=GetViewport().GetVisibleRect();
                }
                await Shot("selection");
            }
            KeyPress(Key.Tab,true);
            FormationChecks();
            var target=centre+new Point(14,0);
            var start=Project(target);
            var edge=Project(target+new Point(0,7));
            Mouse(MouseButton.Right,true,start);
            MouseMotion(new InputEventMouseMotion {Position=edge});
            Require(CancelCommand() && _history.Count==0,"Cancelled formation issued orders");
            Mouse(MouseButton.Right,true,start);
            MouseMotion(new InputEventMouseMotion {Position=edge});
            Require(_previewSlots?.Count==count,"Formation preview missing");
            await Shot("placement");
            var spots=_previewSlots!.ToDictionary(s=>s.Id,s=>s.Position);
            var dispatchTimer=System.Diagnostics.Stopwatch.StartNew();
            Mouse(MouseButton.Right,false,edge);
            double issued=dispatchTimer.Elapsed.TotalMilliseconds;
            Require(_history.Count>0 && _history[^1].Accepted>0,"Release failed");
            var report=_history[^1];
            foreach(var entry in report.Units.Where(x=>x.Accepted))
            {
                Require(entry.Destination==Sim.State.Citizens[entry.Id].Destination,"Mismatched received destination");
                Require(entry.Destination.DistanceTo(spots[entry.Id])<.01f,"Preview differs from execution");
            }
            Speed=0;
            await Frame();
            GD.Print($"Command to first rendered frame · {count} selected, {issued:0.00} ms release, {dispatchTimer.Elapsed.TotalMilliseconds:0.00} ms to post-draw");
            Require(_drawnDestinations==report.Accepted && (count!=40 || report.Accepted==40),
                $"Markers {_drawnDestinations} / accepted {report.Accepted} of {count}");
            await Shot();
            GD.Print($"PASS selection, portraits and formation · {report.Accepted}/{count} actual destinations while paused");
            _options.Tactical=true;
            await Shot("tactical");
            if (count>=100)
            {
                int shared=_sharedSegments;
                Require(shared>0 && _drawnDestinations==report.Accepted,"Shared routes lost individual destinations");
                _options.PathsSeparate=true;
                _ink!.Dirty=true;
                await Frame();
                Require(_sharedSegments==0 && _drawnDestinations==report.Accepted,"Individual paths did not restore");
                _options.PathsSeparate=false;
                _ink.Dirty=true;
                GD.Print($"PASS shared {shared} nearby route segments and restored individual paths");
            }
            _options.Tactical=false;
            if(args.Contains("--command-profile"))
            {
                foreach(string mode in new[]{"Endpoints","Paths","Tactical"})
                {
                    _options.Tactical=mode=="Tactical";
                    _options.Persistent=true;
                    _options.Paths=mode=="Endpoints"?RouteStyle.Minimal:RouteStyle.Detailed;
                    var frames=new double[55];
                    var samples=System.Diagnostics.Stopwatch.StartNew();
                    for(int i=0;i<frames.Length;i++)
                    {
                        samples.Restart();
                        await Frame();
                        frames[i]=samples.Elapsed.TotalMilliseconds;
                    }
                    Array.Sort(frames);
                    GD.Print($"Frames {mode} · {count} selected · {1000/frames.Average():0.0} fps · median {frames[27]:0.00} p95 {frames[52]:0.00} p99/worst {frames[54]:0.00} ms.");
                }
                _options.Tactical=false;
                var watch=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<10;i++) Direct(Tactic.Move,target+new Point(i*.21f,0));
                GD.Print($"Rapid replacement · {watch.Elapsed.TotalMilliseconds/10:0.00} ms per order, {_signals.Count} retained destinations");
                Require(_signals.Count<=count,"Unbounded markers");
                SetSpeed(4);
                long tick=Sim.Tick;
                for(int i=0;i<35;i++) await Frame();
                Require(Sim.Tick>tick,"Accelerated simulation stalled");
                SetSpeed(0);
            }
            if(count==40)
            {
                ChooseUnits([units[0].Id]);
                Click(centre+new Point(-13,0),true,true);
                Click(centre+new Point(-13,5),true,true);
                var leader=units[0];
                Require(leader.Orders.Count==2,"Shift queue did not append");
                var edit=centre+new Point(13,-3);
                var moved=Project(leader.Orders[0].Destination);
                Mouse(MouseButton.Left,true,moved);
                MouseMotion(new InputEventMouseMotion {Position=Project(edit)});
                Mouse(MouseButton.Left,false,Project(edit));
                Require(leader.Orders[0].Destination.DistanceTo(edit)<.3f,"Drag waypoint");
                var blocked=Sim.DispatchTactic(0,[leader.Id],Tactic.Move,new Point(-10000,0),Plan);
                Require(!blocked[0].Accepted && leader.Orders.Count==2,"Invalid target replaced pending work");
                Require(Sim.EditStop(0,leader.Id,1,0,edit) && leader.Orders[0].Destination==edit,"Queue edit failed");
                Require(Simulation.Load(_rules,Sim.Save()).State.Citizens[leader.Id].Orders.Count==2,"Queue reload");
                Require(Sim.EditStop(0,leader.Id,0,-1) && leader.Orders.Count==1,"Remove stop");
                OrderBook(); await Shot("orders"); CloseOverlay();
                ShowRoster(); await Shot("roster"); CloseOverlay();
                CommandSettings(2); await Shot("options"); CloseOverlay();
                DispatchCentre(); await Frame(); CloseOverlay();
                Reports(); await Shot("history");
                Press(_overlay!,"Queued at issue 1");
                Require(CountSelected==1 && Soldiers.Contains(leader.Id),"Queue receipt selected the wrong unit");
                var food=Simulation.New(_rules,42,world:new WorldSettings(MapSize.Small,1,Ages:new(),Food:new(){Automatic=false}));
                foreach (var tech in food.Rules.Technologies.Keys) food.State.Nations[0].Research.Completed.Add(tech);
                foreach (var resource in Enum.GetValues<Sovereign.Core.Resource>()) food.State.Nations[0].Stock[(int)resource]=500;
                Mount(food,true);
                SetSpeed(0);
                Camera.Zoom(7);
                Camera.Animate(1,Vector2.Zero,0);
                centre=Sim.State.Nations[0].Capital;
                var workerIds=Sim.State.Citizens.Values.Where(c=>Sim.CanOrder(c,0)).Take(5).Select(c=>c.Id).ToArray();
                ChooseUnits(workerIds);
                Building SiteFor(BuildingKind kind)
                {
                    if(Sim.Rules.Buildings[kind].Technology is {} tech) Sim.State.Nations[0].Research.Completed.Add(tech);
                    string reason="";
                    for(int i=0;i<128;i++)
                    {
                        var spot=centre+Point.Polar(i*Mathf.Pi/16,10+i/32*3);
                        if(!Sim.Place(0,kind,spot,out reason)) continue;
                        var b=Sim.State.Buildings.Values.Last(site=>site.Kind==kind);
                        b.Progress=1;
                        return b;
                    }
                    throw new InvalidOperationException("Cannot stage "+kind+" "+reason);
                }
                var camp=SiteFor(BuildingKind.HuntingCamp);
                Camera.Focus(camp.Position,true);
                await Frame();
                Click(camp.Position);
                Require(_history[^1].Accepted>0 && _history[^1].Rejected>0 && workerIds.Any(id=>Sim.State.Citizens[id].Workplace==camp.Id),
                    "Hunting assignment · "+_history[^1].Message);
                await Shot("work");
                string rejected=_history[^1].Units.First(r=>!r.Accepted).Problem!;
                Reports();
                Press(_overlay!,$"{_history[^1].Rejected} {rejected}");
                Require(Workers.Count==_history[^1].Rejected && Workers.All(id=>Sim.State.Citizens[id].Workplace!=camp.Id),
                    "Failure category selected staff");
                Click(camp.Position);
                Require(_history[^1].Accepted==0,"Full workplace admitted more workers");
                await Shot("rejected");
                var barracks=SiteFor(BuildingKind.Barracks);
                ChooseSites([barracks.Id]);
                Camera.Focus(barracks.Position,true);
                MapOrder(centre+new Point(12,0),false);
                Require(Sim.RallyFor(barracks)!=null,"Missing rally destination");
                await Shot("rally");
                ShowSites(); await Frame(); CloseOverlay();
                ShowRally(); await Frame(); CloseOverlay();
                _options.Colourblind=_options.ReducedMotion=_options.ReducedFlash=true;
                _options.Tactical=true;
                await Frame();
                foreach(CommandPreset preset in Enum.GetValues<CommandPreset>())
                {
                    UsePreset(preset);
                    Require(_options.Colourblind && _options.ReducedMotion && _options.ReducedFlash,"Preset changed accessibility");
                }
                GD.Print("PASS queue, reload, workplace, rejection, rally and inspection panels");
            }
            await DrainTestAudio();
            GetTree().Quit(0);
        }
        catch(Exception problem) { GD.PushError(problem.ToString());GetTree().Quit(1); }
    }
}
