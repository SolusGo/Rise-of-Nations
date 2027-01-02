using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private async Task CheckCampaignInterface(Func<string,Task> shot)
    {
        static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Campaign interface · " + detail);
        }
        void CheckBounds(Control panel)
        {
            var view = GetViewport().GetVisibleRect().Grow(2);
            Require(view.Encloses(panel.GetGlobalRect()), $"{panel.Name} outside {view} at {panel.GetGlobalRect()}");
        }
        await shot("title");
        Press(_overlay!, "New campaign");
        await shot("designer");
        CheckBounds(_overlay!.FindChildren("*","PanelContainer",true,false).OfType<PanelContainer>().First());
        var world = new WorldSettings(MapSize.Small,3,Diplomacy:true,Victory:VictoryMode.Dominion,
            Seasons:true,Ages:new(),Food:new(){Automatic=false});
        Mount(Simulation.New(_rules,42,world:world),true);
        SetSpeed(0);
        Camera.Focus(Sim.State.Nations[0].Capital);
        Camera.Animate(1,Vector2.Zero,0);
        var root = _hud!.Root;
        Control Part(string name) => (Control)root.FindChild(name,true,false);
        void Activate(string name) => Part(name).EmitSignal(BaseButton.SignalName.Pressed);
        var palette = Part("BuildPalette");
        var header = Part("CampaignBar");
        var map = Part("MapPanel");
        var message = Part("LatestDispatch");
        _hud.Log("Construction is ready. Select a design and click an open site on the map.");
        await shot("campaign");
        CheckBounds(palette);
        CheckBounds(header);
        CheckBounds(map);
        Require(!palette.GetGlobalRect().Intersects(map.GetGlobalRect()), "Palette hides map");
        Require(message.IsVisibleInTree() && message.Size.Y >= 32, "Latest dispatch missing or clipped");
        string before = Sim.Save();
        Activate("FoldBuildPalette");
        Activate("FoldDispatchHistory");
        await shot("folded");
        Require(!palette.IsVisibleInTree() && !message.IsVisibleInTree(), "Folding panels");
        Require(Part("FoldBuildPalette").IsVisibleInTree() && Part("FoldDispatchHistory").IsVisibleInTree() &&
            _hud.Bulletins!.All.IsVisibleInTree(), "Folded panels hid alerts or restore controls");
        Activate("FoldBuildPalette");
        Activate("FoldDispatchHistory");
        Press(root,"Defence");
        Press(root,"Later");
        await shot("defence");
        Require(palette.IsVisibleInTree() && message.IsVisibleInTree(), "Restoring panels");
        foreach (var resource in new[] { "Food", "Iron", "Stone", "Gold", "Wood" })
        {
            var point = Part(resource + "Ledger").GetGlobalRect().GetCenter();
            GetViewport().PushInput(new InputEventMouseMotion { Position = point, GlobalPosition = point },true);
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { Position = point, GlobalPosition = point,
                    ButtonIndex = MouseButton.Left, Pressed = down },true);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            Require(_overlay != null, $"Clicking {resource} did not open its page.");
            if (resource != "Food")
            {
                var query = _overlay!.FindChildren("*","LineEdit",true,false).OfType<LineEdit>().First();
                Require(query.Text == resource, $"Wrong item for {resource}");
            }
            if (resource != "Wood") CloseOverlay();
        }
        var inventory = _overlay!;
        bool Contains(string text) => inventory.FindChildren("*","Label",true,false).OfType<Label>()
            .Any(l => l.IsVisibleInTree() && l.Text == text);
        Require(Contains("Wood") && !Contains("Stone"), "Resource link");
        Press(inventory,"Reset");
        Require(Contains("Stone"), "Reset stock filters");
        Press(inventory,"Livestock");
        Require(!Contains("Stone") && Contains(FoodCatalog.Label(Enum.GetValues<StockKind>()[0])), "Livestock category");
        Press(inventory,"Return to campaign");
        Press(root,"Overview");
        await shot("overview");
        Press(_overlay!, "Return to campaign");
        Press(root,"Construction");
        await shot("catalogue");
        var catalogue = _overlay!;
        bool HasDesign(string action) => catalogue.FindChildren("*","Button",true,false).OfType<Button>()
            .Any(b => b.IsVisibleInTree() && b.Text == action);
        Require(HasDesign("Build") && HasDesign("Research"), "Missing available or future designs");
        var filters = catalogue.FindChildren("*","CheckButton",true,false).OfType<CheckButton>().ToArray();
        filters.Single(b => b.Text == "Unlocked only").ButtonPressed = true;
        Require(HasDesign("Build") && !HasDesign("Research"), "Unlocked filter");
        filters.Single(b => b.Text == "Pinned only").ButtonPressed = true;
        Require(!HasDesign("Build"), "Pinned filter");
        Press(catalogue, "Return to campaign");
        Press(root,"Menu");
        await shot("pause");
        CheckBounds(_overlay!.GetChildren().OfType<CourtPanel>().Single());
        Press(_overlay!, "Resume");
        Require(_overlay == null && before == Sim.Save(),"UI navigation changed the campaign");

        var scale = GetWindow().ContentScaleSize;
        GetWindow().ContentScaleSize = new(1309,818);
        Press(root,"Queue (",false);
        await shot("large");
        CheckBounds(header);
        CheckBounds(palette);
        CheckBounds(map);
        Require(!palette.GetGlobalRect().Intersects(map.GetGlobalRect()),"Large palette covers minimap");
        Mount(Simulation.New(_rules,42,world:world with { Spectator = true }),true);
        SetSpeed(0);
        await shot("spectator");
        CheckBounds((Control)_hud!.Root.FindChild("CampaignBar",true,false));
        GetWindow().ContentScaleSize = scale;
        GD.Print("PASS campaign interface · designer, layout, dispatches, palette, stock shortcuts, pause and spectator");
    }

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
            if (args.Contains("--forestry-check"))
            {
                await CheckTreeFarms(Shot);
                await DrainTestAudio();
                GetTree().Quit(0);
                return;
            }
            if (args.Contains("--rally-check"))
            {
                await CheckRallyControls(Shot);
                await DrainTestAudio();
                GetTree().Quit(0);
                return;
            }
            if (args.Contains("--setup-check"))
            {
                await CheckCampaignSetup(Shot);
                await DrainTestAudio();
                GetTree().Quit(0);
                return;
            }
            if (args.Contains("--interface-check"))
            {
                await CheckCampaignInterface(Shot);
                await DrainTestAudio();
                GetTree().Quit(0);
                return;
            }
            if (args.Contains("--construction-check"))
            {
                await CheckConstructionControls(Shot);
                await DrainTestAudio();
                GetTree().Quit(0);
                return;
            }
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
            if(args.Contains("--battle-check") || args.Contains("--field-uniforms"))
            {
                Camera.Zoom(8); Camera.Animate(1,Vector2.Zero,0);
                var field=centre+new Point(0,12);
                Camera.Focus(field,true);
                for(int i=0;i<40;i++)
                {
                    units[i].Unit=i switch {<16=>UnitKind.Infantry,<24=>UnitKind.Archer,<32=>UnitKind.Spearman,_=>UnitKind.Scout};
                    units[i].Health=Sim.Rules.Units[units[i].Unit!.Value].Health;
                    if(i>=32)units[i].Field=new(){Horse=100};
                }
                ChooseUnits(units.Take(40).Select(c=>c.Id));
                KeyPress(Key.F12);
                // Exercise the real field rigs independently of pointer drag,
                // menu and remapping tests. No desktop input is needed.
                if (args.Contains("--field-uniforms"))
                {
                    KeyPress(Key.F12);
                    _hud!.Root.Hide();
                    await CheckFieldPresentation(units,field,Frame,tag=>Shot(tag));
                    await DrainTestAudio();
                    GetTree().Quit(0);
                    return;
                }
                KeyPress(Key.Key1);KeyPress(Key.F3);
                Require(Soldiers.Count==16&&_branch==3,"Formation selection and branch");
                await Shot("menu");
                KeyPress(Key.F2);
                Require(MarkedWings()[0].Plan.Shape==Formation.ShieldWall,"Shield wall");
                var from=Project(field+new Point(-5,0));var to=Project(field+new Point(5,0));
                Mouse(MouseButton.Right,true,from);
                GetViewport().WarpMouse(to);
                await Frame();await Shot("drag");
                Mouse(MouseButton.Right,false,to);
                KeyPress(Key.Key5);KeyPress(Key.F3);KeyPress(Key.F9);
                PlaceRanks(field+new Point(0,3),false,false,false);
                KeyPress(Key.F4);KeyPress(Key.F7);
                KeyPress(Key.Key3);KeyPress(Key.F3);KeyPress(Key.F6);
                PlaceRanks(field+new Point(7,0),false,false,false);
                KeyPress(Key.Key2);KeyPress(Key.F4);KeyPress(Key.F2);
                KeyPress(Key.Key1,false,true);
                Require(Soldiers.Count==24,"Multi-select");
                KeyPress(Key.Key0);
                Require(Soldiers.Count==40,"Army recall");
                SetSpeed(1);
                // Wait for the troops to turn, independent of the render frame rate.
                long readyAt=Sim.Tick+Sim.Rules.TickRate;
                for(int t=0;t<600&&(Sim.Tick<readyAt||!units.Any(c=>c.Field?.ShieldUp==true));t++)await Frame();
                SetSpeed(0);
                while(Sim.TickInProgress)await Frame();
                Require(units.Any(c=>c.Field?.ShieldUp==true),$"Shield poses, tick {Sim.Tick}, {Sim.InWing(units[0])?.Plan.Shape}");
                await Shot();
                ArmyDesk();await Shot("army");CloseOverlay();
                while(Sim.TickInProgress)await Frame();
                Press(_battleBar!,"Tools");
                await Shot("field-tools");
                int followed=MarkedWings()[0].Id;
                Press(_overlay!,"Follow formation");
                Require(_followFormation==followed,"Formation camera did not lock");
                Press(_battleBar!,"Tools");
                Press(_overlay!,"Stop tracking");
                Require(!_tracking,"Formation camera did not release");
                Press(_overlay!,"Rules & layers");
                await Shot("field-settings");
                var rules=Sim.FieldArmy.Rules;
                var friendly=_overlay!.FindChildren("*","CheckBox",true,false).OfType<CheckBox>().Single(b=>b.Text=="Friendly fire");
                bool previousRule=rules.FriendlyFire;
                friendly.ButtonPressed=!previousRule;
                Require(rules.FriendlyFire!=previousRule,"Friendly fire control did not change campaign rules");
                friendly.ButtonPressed=previousRule;
                Press(_overlay!,"Resume");
                Press(_battleBar!,"Tools");
                Press(_overlay!,"Riders  ",false);
                Require(Soldiers.Count==8&&units.Skip(32).Take(8).All(c=>Soldiers.Contains(c.Id)),"Rider filter");
                KeyPress(Key.Key1);
                // Use the campaign's in-memory template store. Display preferences
                // and templates on the player's device must survive a test run.
                var sourceWing=MarkedWings().Single();
                var template=Sim.SaveArmyPattern("Wall guard",[sourceWing])!;
                var army=Sim.FieldArmy;
                var originalPositions=units.Select(c=>c.Position).ToArray();
                var anchor=field+new Point(0,6);
                Camera.Focus(anchor,true);
                var issue=Sim.StageArmyPattern(template,Soldiers,anchor,false);
                Require(issue==null&&army.Deployment.Count==0,"Template preview "+issue);
                Press(_battleBar!,"Army");
                Press(_overlay!,"Stage here");
                Require(_planning&&army.Deployment.Count==1&&army.Deployment.Values.Single().Plan.Shape==Formation.ShieldWall,
                    "Stage here did not prepare the selected formation");
                var draft=army.Deployment.Single();
                Require(units.Select(c=>c.Position).SequenceEqual(originalPositions),"Staging moved soldiers");
                await Shot("field-stage");
                Press(_battleBar!,"Army");
                Press(_overlay!,"Queue phase");
                Require(army.Deployment.Count==0&&army.Phases.Count==1&&army.Phases[0][draft.Key]==draft.Value,"Queue staged phase");
                Press(_overlay!,"Undo last phase");
                Require(army.Deployment[draft.Key]==draft.Value&&army.Phases.Count==0,"Restore staged phase");
                Press(_overlay!,"Queue phase");
                Press(_overlay!,"Next phase");
                var dispatchedWing=army.Wings[draft.Key];
                Require(!_planning&&army.Phases.Count==0&&army.Deployment.Count==0&&Sim.Ranks(dispatchedWing).All(c=>c.Field?.UnderOrders==true),
                    "Dispatch staged phase · "+_fieldNote);
                Require(units.Select(c=>c.Position).SequenceEqual(originalPositions),"Dispatch teleported soldiers");
                await Shot("field-dispatch");
                Camera.Focus(field,true);
                KeyPress(Key.Key0);
                Require(Soldiers.Count==40,"Army recall after template dispatch");
                GD.Print("PASS field tools, camera follow, battle rules, filters, preview, queue, undo and dispatch");
                var archer=units[16];
                int spent=archer.ShotsUsed;
                archer.ShotsUsed=24;
                DispatchCentre();
                Require(_outstanding.TryGetValue(OutOfShots,out var alert)&&alert.Members.Contains(archer.Id),"Ammunition dispatch");
                Press(_overlay!,"Sidearms");
                Require(Sim.InWing(archer)!.Melee,"Alert did not issue a formation order");
                archer.ShotsUsed=spent;
                SurveyOrders(false);
                Require(!_outstanding.ContainsKey(OutOfShots),"Recovered alert remained active");
                KeyPress(Key.Key2);
                KeyPress(Key.F4);KeyPress(Key.F6);
                Require(!Sim.InWing(archer)!.Melee,"Archers did not resume ranged combat");
                GD.Print("PASS empty quiver warning, linked sidearm order, cleared alert and return to bows");
                long shortcutTick=Sim.Tick;
                KeyPress(Key.Key1);
                var vanguard=MarkedWings().Single();
                KeyPress(Key.F1);KeyPress(Key.F6);
                Require(vanguard.Action==Manoeuvre.Stop,"Stop from movement branch");
                var initialFacing=vanguard.Plan.Facing;
                KeyPress(Key.F2);KeyPress(Key.F5);
                Require(vanguard.Plan.Facing.DistanceTo(initialFacing*-1)<.01f,"Reverse facing from command branch");
                float spacing=vanguard.Plan.Spacing;
                KeyPress(Key.F5);KeyPress(Key.F1);KeyPress(Key.F11);
                Require(vanguard.Plan.Spacing>spacing+.6f,"Rapid spacing adjustments");
                KeyPress(Key.F5);KeyPress(Key.F3);
                Require(vanguard.Plan.Width>0,"Extra depth");
                KeyPress(Key.F6);KeyPress(Key.F2);
                Require(vanguard.Delegate==Delegation.Automatic,"Delegation from menu");
                KeyPress(Key.F6);KeyPress(Key.F1);
                Require(vanguard.Delegate==Delegation.Manual,"Immediate reclaim");
                KeyPress(Key.F4);KeyPress(Key.F7);
                Require(_fieldNote.Contains("Needs spears"),"No equipment warning");
                FieldPrefs.Numbers=[0,2,1,3,4,5,6,7,8,9];
                FieldPrefs.Keys[0]=[3,2,1,4,5,6,7,8,9,10];
                KeyPress(Key.Key1);KeyPress(Key.F1);
                Require(Soldiers.Count==8 && Soldiers.All(id=>Sim.State.Citizens[id].Unit==UnitKind.Archer) &&
                    _branch==3,"Custom group and category keys");
                KeyPress(Key.Escape);
                FieldPrefs.Keys.Clear();
                FieldPrefs.Numbers=Enumerable.Range(0,10).ToArray();
                KeyPress(Key.F10);
                Require(_closeCamera,"Field lens");
                KeyPress(Key.F10);
                Require(!_closeCamera&&Sim.Tick==shortcutTick,"Strategic return while paused");
                KeyPress(Key.Key0);
                var groups=MarkedWings();
                var firstLeader=groups[0].Officer;
                var nextLeader=groups[1].Officer;
                groups[0].Officer=0;
                groups[1].Officer=Sim.Ranks(groups[1]).First().Id;
                SelectWings(groups.Take(2),false);
                KeyPress(Key.F7);KeyPress(Key.F3);
                Require(groups[1].Ability==Core.Signal.Inspire && groups[1].Until>Sim.Tick &&
                    _fieldNote.Contains("No available commander"),"A missing officer blocked the next formation");
                groups[0].Officer=firstLeader;
                groups[1].Officer=nextLeader;
                KeyPress(Key.Key0);
                GD.Print("PASS F1-F7, F10 and F11, mixed officer eligibility, rapid orders, invalid feedback, group and branch remapping, paused clock");
                _displayLevel=4; _showGraph=true;
                SetSpeed(1);
                for(int t=0;t<40;t++)await Frame();
                while(Sim.TickInProgress)await Frame();
                Require(_reading!.Text.Contains(RunningVersion)&&_frames.Count>0,"Live diagnostics");
                await Shot("monitor");
                while(Sim.TickInProgress)await Frame();
                SetSpeed(0);
                ShowDiagnostics(); await Shot("diagnostics");
                ExportReport();
                string diagnostic=await _report!;
                using(var parsed=System.Text.Json.JsonDocument.Parse(File.ReadAllText(diagnostic)))
                    Require(parsed.RootElement.GetProperty("frames").GetArrayLength()>0,"Missing exported frame samples");
                GD.Print($"Verified frame export · {diagnostic}");
                CloseOverlay();
                _displayLevel=0;
                KeyPress(Key.F12);
                Require(!_battle&&Soldiers.Count==40,"Exit field mode");
                await CheckFieldPresentation(units.ToArray(),field,Frame,tag=>Shot(tag));
                await _audio!.VerifyBattleMixer(Frame);
                // Give the encounter two distinct sides in a separate, paused campaign.
                _rules.StartingCitizens=250;
                var drill=Simulation.New(_rules,42,world:new WorldSettings(MapSize.Small,2,Diplomacy:true));
                _rules.StartingCitizens=previous;
                Mount(drill,true);
                SetSpeed(0);
                var ground=Sim.State.Nations[0].Capital;
                var encounter=new Engagement
                {
                    Name="River crossing",Position=ground,Began=10,LastAction=90,Attacks=32,StartedDay=1,EndedDay=1,
                    ControlAtContact=0,ControlAtClose=1,GroundAtContact=[0,0,1,0,0,1,0,0,-1],GroundAtClose=[0,0,1,0,1,1,0,1,1],
                    Objective="Southern gate",ObjectiveResult="unconfirmed",
                    FollowUp=new(){Day=2,Control=[0,0,1,0,1,1,1,1,1],Objective="owned by Verdant League"},
                    First=new(){Nation=0,Engaged=24,Strength=24,Survivors=22,MilitaryLosses=2,Shots=18,Rations=4,
                        Supplies=new(){Food=6,Wood=1,ConvoyFood=6,ConvoyAmmo=12,DistantAmmo=12,DistantFood=6}},
                    Second=new(){Nation=1,Engaged=16,Strength=16,Survivors=10,MilitaryLosses=6,Routs=3}
                };
                for(int i=0;i<9;i++)
                    encounter.Trace.Add(new(10+i*10,ground+new Point(-8+i,-7+i),ground+new Point(-4+i,-5+i*1.5f),
                        i/4,i*3/4,0,i*3/8,i*4));
                await Frame();
                string worldBefore=Sim.Save();
                ShowEngagement(encounter);
                var reportLabels=_overlay!.FindChildren("*","Label",true,false).OfType<Label>().Select(l=>l.Text).ToArray();
                Require(reportLabels.Any(t=>t.Contains("12 rounds")) && reportLabels.Any(t=>t.Contains("owned by Verdant League")),
                    "Missing supply delivery or later objective in report");
                Press(_overlay!,"Replay contacts");
                var slider=_overlay!.FindChildren("*","HSlider",true,false).OfType<HSlider>().Single();
                Press(_overlay!,"Next");
                Require(slider.Value==1,"Advance replay");
                Press(_overlay!,"Previous");
                Require(slider.Value==0,"Rewind replay");
                slider.Value=slider.MaxValue;
                Press(_overlay!,"Play");
                Require(slider.Value==0,"Restart replay");
                var playTimer=_overlay!.FindChildren("*","Timer",true,false).OfType<Godot.Timer>().Single();
                Require(!playTimer.IsStopped(),"Replay did not start");
                playTimer.EmitSignal(Godot.Timer.SignalName.Timeout);
                Press(_overlay!,"Pause");
                Require(playTimer.IsStopped()&&slider.Value==1,"Pause playback");
                slider.Value=slider.MaxValue;
                Require(_overlay!.FindChildren("*","Label",true,false).OfType<Label>().Any(l=>l.Text.Contains("32 attacks")&&l.Text.Contains("6 lost")),
                    "Replay did not update accumulated casualties");
                await Shot("contact-replay");
                Press(_overlay!,"Report");
                await Shot("battle-report");
                Press(_overlay!,"Locate");
                Require(Sim.Save()==worldBefore,"Replay mutated the campaign");
                GD.Print("PASS recorded contacts, controls, cumulative losses, report round trip and campaign isolation");
                var column=Sim.State.Citizens.Values.Where(c=>Sim.CanOrder(c,0)).Take(240).ToArray();
                Require(column.Length==240,"Missing soldiers for mass deployment");
                var yard=ground+new Point(0,21);
                for(int i=0;i<column.Length;i++)
                {
                    var c=column[i];
                    c.Unit=UnitKind.Infantry;
                    c.Health=Sim.Rules.Units[UnitKind.Infantry].Health;
                    c.Position=c.OrderPoint=yard+new Point((i%20-9.5f)*1.35f,(i/20-5.5f)*1.35f);
                    c.Order=Order.Hold;
                    c.Activity=Activity.Guarding;
                }
                Camera.Focus(yard,true);
                CombatFrame(.13f);
                ChooseUnits(column.Select(c=>c.Id));
                KeyPress(Key.F12);
                await Frame();
                await Frame();
                long beforeDispatch=Sim.Tick;
                int drawn=_view.Units.DrawnCount;
                Require(drawn>=200&&Soldiers.Count==240,"Mass deployment visibility");
                var atRest=column.Select(c=>c.Position).ToArray();
                int slices=0;
                _rateWindow=0;
                // Force a yield on fast machines. Keep the normal dispatch path,
                // including its receipt and frame-to-frame rendering, in the test.
                double normalBudget=_fieldBudgetMs;
                try
                {
                    _fieldBudgetMs=.15;
                    PlaceRanks(yard+new Point(4,5),false,false,false);
                    for(;_fieldWork!=null&&slices<600;slices++)
                    {
                        Require(_orderReceipt?.Visible==true && _battleBar?.Visible==true && drawn==_view.Units.DrawnCount,
                            "Deployment presentation lost a visible frame");
                        if(slices==0)
                        {
                            await Shot("field-assigning");
                            Require(_rateWindow>0,"Deployment omitted from the measured time window");
                        }
                        else await Frame();
                    }
                }
                finally{_fieldBudgetMs=normalBudget;}
                Require(slices>0 && _fieldWork==null && _orderReceipt?.Visible!=true,"Sliced deployment did not run to completion");
                Require(Sim.Tick==beforeDispatch && column.Select(c=>c.Position).SequenceEqual(atRest),"Time advanced during dispatch");
                int posted=column.Count(c=>c.Field is {UnderOrders:true,Post:not null});
                Require(posted>=200&&Soldiers.Count==240,"Incomplete deployment · "+_fieldNote);
                await Shot("field-mass");
                Require(_view.Units.DrawnCount==drawn,"Visible roster changed during dispatch");
                GD.Print($"PASS 240-person field order, {posted} assigned in {slices} frame checks, stable visible roster, no elapsed ticks");
                KeyPress(Key.F12);
                GD.Print("PASS battlefield hierarchy, selection, deployment, live poses, army desk and exit");
                await DrainTestAudio(); GetTree().Quit(0); return;
            }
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
