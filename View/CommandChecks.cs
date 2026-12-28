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
            var selectionClock=System.Diagnostics.Stopwatch.StartNew();
            SelectArea(viewport,false);
            GD.Print($"Box selection including refresh · {CountSelected} visible · {selectionClock.Elapsed.TotalMilliseconds:0.00} ms");
            selectionClock.Restart();
            for(int i=0;i<12;i++) _hud!.Refresh();
            GD.Print($"Selected HUD refresh · {selectionClock.Elapsed.TotalMilliseconds/12:0.00} ms average");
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
                CommandIconChecks();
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
                    var oldPerformance=_performance;
                    var mode=window.Mode;
                    var position=window.Position;
                    bool borderless=window.Borderless;
                    try
                    {
                        foreach(int scale in new[]{85,110})
                        {
                            window.Size=new Vector2I(1920,1080);
                            _performance=oldPerformance with {InterfaceScale=scale};
                            ApplyInterfaceScale();
                            await Frame();await Frame();await Frame();
                            _hud!.Refresh(true);
                            await Frame();await Frame();
                            var bounds=GetViewport().GetVisibleRect().Grow(1);
                            Require(bounds.Encloses(_chartMap.GetGlobalRect()) &&
                                _tiles.All(t=>bounds.Encloses(t.Button.GetGlobalRect()) &&
                                    !t.Button.GetGlobalRect().Intersects(_chartMap.GetGlobalRect())),"Scaled HUD clipped at "+scale);
                            ShowRoster();
                            await Frame();await Frame();
                            Press(_overlay!,"Orders");
                            await Frame();await Frame();
                            Press(_overlay!,"Command history");
                            Press(_overlay!,"Return");
                            Require(_overlay==null,"Scaled navigation failed");
                        }
                        // Enter from an ordinary decorated window like a player.
                        // The capture harness uses a synthetic borderless desktop.
                        window.Size=new Vector2I(1280,720);
                        window.Borderless=false;
                        window.Position=DisplayServer.ScreenGetUsableRect(window.CurrentScreen).Position+new Vector2I(50,60);
                        await Frame();await Frame();
                        window.Mode=Window.ModeEnum.Fullscreen;
                        await ToSignal(GetTree().CreateTimer(.32),SceneTreeTimer.SignalName.Timeout);
                        await Frame();await Frame();await Frame();
                        _hud!.Refresh(true);
                        await Frame();await Frame();
                        await Shot("fullscreen");
                        var view=GetViewport().GetVisibleRect().Grow(1);
                        GD.Print($"Fullscreen {window.Mode} {window.Size} · view {view} map {_chartMap.GetGlobalRect()} portraits {string.Join(", ",_tiles.Select(t=>t.Button.GetGlobalRect()))}");
                        Require(window.Mode==Window.ModeEnum.Fullscreen && view.Encloses(_chartMap.GetGlobalRect()) &&
                            _tiles.All(t=>view.Encloses(t.Button.GetGlobalRect())),"Fullscreen HUD");
                        GD.Print("PASS 85% and 110% UI, Command to Orders to History, fullscreen map and portraits");
                    }
                    finally
                    {
                        _performance=oldPerformance;
                        ApplyInterfaceScale();
                        window.Mode=mode;
                        window.Borderless=borderless;
                        window.Size=restore;
                        window.Position=position;
                    }
                    await Frame();await Frame();await Frame();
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
            long atRelease=Sim.Tick;
            var timings=new SimulationProfile();
            Sim.ProfileTicks=timings;
            var dispatchTimer=System.Diagnostics.Stopwatch.StartNew();
            Mouse(MouseButton.Right,false,edge);
            double issued=dispatchTimer.Elapsed.TotalMilliseconds;
            if(count>=200)
            {
                Require(_pendingMarch?.Recipients.Length==count && _history.Count==0,"Premature order result");
                await Frame();
                GD.Print($"Receipt painted · {dispatchTimer.Elapsed.TotalMilliseconds:0.00} ms after release");
                Require(_pendingMarch is { Painted:true } && _history.Count==0,$"Pending frame {(_pendingMarch?.HadFrame)}, painted {_pendingMarch?.Painted}, history {_history.Count}");
                using var receipt=args.Contains("--capture-receipt")?GetViewport().GetTexture().GetImage():null;
                int frames=0;
                while(_pendingMarch!=null && frames++<5) await Frame();
                GD.Print($"Resolved frame · {dispatchTimer.Elapsed.TotalMilliseconds:0.00} ms from release in {frames} further frame(s)");
                if (receipt!=null)
                {
                    var folder=Path.GetDirectoryName(output)!;
                    if(receipt.SaveJpg(Path.Combine(folder,Path.GetFileNameWithoutExtension(output)+"-receipt.jpg"),.92f)!=Error.Ok)
                        throw new IOException("Cannot save receipt capture");
                }
            }
            Sim.ProfileTicks=null;
            Require(Sim.Tick==atRelease && _pendingMarch==null,"Paused order crossed a simulation tick");
            Require(_history.Count>0 && _history[^1].Accepted>0,"Release failed");
            var report=_history[^1];
            foreach(var entry in report.Units.Where(x=>x.Accepted))
            {
                Require(entry.Destination==Sim.State.Citizens[entry.Id].Destination,"Mismatched received destination");
                Require(entry.Destination.DistanceTo(spots[entry.Id])<.01f,"Preview differs from execution");
            }
            Speed=0;
            if(count<200)
            {
                await Frame();
                GD.Print($"Command to first rendered frame · {count} selected, {dispatchTimer.Elapsed.TotalMilliseconds:0.00} ms to post-draw");
            }
            GD.Print($"Release · {count} selected · {issued:0.00} ms handler, {timings.RouteRequests} route calls, {timings.RouteHits} cached, {timings.RouteSources.Values.Sum(t=>t.TotalMs):0.00} ms routing");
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
                foreach(string mode in new[]{"Endpoints","Paths","Tactical","Tactical without icons"})
                {
                    _options.Tactical=mode.StartsWith("Tactical",StringComparison.Ordinal);
                    _options.StatusIcons=mode!="Tactical without icons";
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
                _options.StatusIcons=true;
                _options.Tactical=false;
                var watch=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<10;i++) Direct(Tactic.Move,target+new Point(i*.21f,0));
                FinishMarch();
                Require(_history[^1].Order.At==target+new Point(9*.21f,0) && _history[^1].Units.Count==count &&
                    _history.TakeLast(10).Select(h=>h.Id).Distinct().Count()==10,"Replacements lost or reordered");
                foreach(var receipt in _history[^1].Units.Where(r=>r.Accepted))
                    Require(Sim.State.Citizens[receipt.Id].Destination==receipt.Destination,"Stale destination after rapid input");
                GD.Print($"Rapid replacement · {watch.Elapsed.TotalMilliseconds/10:0.00} ms per order, {_signals.Count} retained destinations");
                Require(_signals.Count<=count,"Unbounded markers");
                SetSpeed(4);
                long tick=Sim.Tick;
                if(count>=200)
                {
                    long serial=_history[^1].Id;
                    Direct(Tactic.Move,target);
                    await Frame();
                    Require(_pendingMarch is {Painted:true} && Sim.Tick==tick,"World advanced before pending dispatch");
                    await Frame();
                    Require(_pendingMarch==null && _history[^1].Id==serial+1 && _history[^1].Accepted>0,
                        "Running formation did not commit before advancing");
                    GD.Print("PASS rapid replacement, paused recipients and 4x order boundary");
                }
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
                var company=Sim.FormCompany(0,units.Take(count).Select(c=>c.Id),"King's Guard")!;
                Require(company!=null,"Missing test company");
                ChooseUnits(company!.Members);
                _options.Tactical=true;
                _options.ShowPaths=false;
                _options.ShowRanges=false;
                _options.Health=Bars.Selected;
                _options.Supply=Supplies.Selected;
                _signals.Clear();
                _pulseAt=-100;
                Camera.Zoom(-10);
                Camera.Animate(1,Vector2.Zero,0);
                await Shot("company");
                Require(Camera.ViewSize>=105 && _summaries.TryGetValue(company.Id,out var banner) && banner.Count==count &&
                    _summaryBounds.Count==1,"Missing or incomplete company summary");
                _options.CompanyBars=false;
                await Frame();
                await Frame();
                Require(_summaries.Count==0 && _statusCount>0,"Individual status icons not restored");
                _options.StatusIcons=false;
                await Frame();await Frame();
                Require(_statusCount==0,"Status icons still displayed while disabled");
                _options.StatusIcons=true;
                _options.CompanyBars=true;
                var changed=company.Members.Take(2).ToArray();
                ChooseUnits(changed);
                CompanyDesk(company);
                Press(_overlay!,"Remove 2");
                Require(_history[^1] is {Kind:Participants.Company,Accepted:2} && !Repeatable(_history[^1]) &&
                    changed.All(id=>Sim.State.Citizens[id].Company==0),"Company removal result");
                CloseOverlay();
                AddSelectedToCompany(company);
                Require(_history[^1] is {Kind:Participants.Company,Accepted:2} &&
                    changed.All(id=>Sim.State.Citizens[id].Company==company.Id),"Company return result");
                CloseOverlay();
                _options.Tactical=false;
                _options.ShowPaths=_options.ShowRanges=true;
                GD.Print("PASS company aggregation, individual status and distance controls");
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
                await NavalChecks(Frame,Shot);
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
