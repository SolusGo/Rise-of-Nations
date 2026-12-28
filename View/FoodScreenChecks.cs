using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // Test-only late campaign. Use the regular ledger and input handlers.
    private void PopulateFoodScreen()
    {
        SetSpeed(0);
        var n=Sim.State.Nations[0];
        n.Name="WWWW Western Windward Commonwealth";
        Sim.State.Nations[1].Name="The Western Marches and Outer Isles";
        Sim.State.Nations[2].Name="The Long Coast Maritime Confederation";
        foreach(var kind in new[]{BuildingKind.Farmhouse,BuildingKind.Farm,BuildingKind.Pasture})
            for(int j=0;j<120;j++)
            {
                var at=n.Capital+Point.Polar(j*2.39996f,10+MathF.Sqrt(j)*1.6f);
                if(!Sim.Place(0,kind,at,out _))continue;
                Sim.State.Buildings.Values.Last().Progress=1;
                break;
            }
        for(int j=0;j<Sim.Rules.TickRate;j++)Sim.Advance();
        int site=Sim.State.Buildings.Values.First(b=>b.Nation==0&&b.Kind==BuildingKind.TownHall).Id;
        foreach(var item in FoodCatalog.All)
            Sim.PutFood(0,site,item.Kind,1.25f,.8f);
        var soldier=Sim.State.Citizens.Values.First(c=>c.Nation==0&&!c.Reserved);
        soldier.Unit=UnitKind.Infantry;
        var company=Sim.FormCompany(0,[soldier.Id],new string('W',36));
        if(company==null)throw new InvalidOperationException("Could not populate the company page.");
        Sim.FoodPlan(0).Fish=false;
        Sim.FoodPlan(0).Build=false;
        Sim.SetFoodDistribution(0,FoodDistribution.VulnerableFirst);
        GD.Print($"Populated ledger with {Sim.Food.Stores[site].Lots.Count} lots, {Sim.Food.Herds.Count} herds, {Sim.Food.Fields.Count} fields.");
    }

    private async System.Threading.Tasks.Task CheckFoodControls()
    {
        SetSpeed(0);
        var view = GetViewport();
        bool populated=OS.GetCmdlineUserArgs().Contains("--untamed-populated");
        string before = Sim.Save();
        async System.Threading.Tasks.Task Layout()
        {
            for(int i=0;i<3;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        }
        void PressControl(Button button)
        {
            var rect=button.GetGlobalRect();
            if(!button.IsVisibleInTree()||!view.GetVisibleRect().Encloses(rect))
                throw new InvalidOperationException($"Hidden {button.Text} at {rect} in {view.GetVisibleRect()}.");
            Vector2 at=rect.GetCenter();
            view.PushInput(new InputEventMouseMotion{Position=at,GlobalPosition=at},true);
            foreach(bool down in new[]{true,false})
                view.PushInput(new InputEventMouseButton{Position=at,GlobalPosition=at,ButtonIndex=MouseButton.Left,Pressed=down},true);
        }
        Button Find(string name)=>_overlay!.FindChildren("*","Button",true,false).OfType<Button>().First(b=>b.Text==name);
        ShowFood("Overview");
        await Layout();
        if(populated)
        {
            PressControl(Find("Auto food · On"));
            await Layout();
            if(Sim.FoodPlan(0).Automation)throw new InvalidOperationException("Could not pause food.");
            PressControl(Find("Auto food · Off"));
            await Layout();
            var plan=Sim.FoodPlan(0);
            if(!plan.Automation||plan.Fish||plan.Build||!plan.Hunt||plan.Distribution!=FoodDistribution.VulnerableFirst)
                throw new InvalidOperationException("Lost user preferences on resume.");
            before=Sim.Save();
        }
        int controls=0;
        foreach(var tab in FoodTabs)
        {
            var last=_overlay;
            PressControl(Find(tab));
            await Layout();
            if(_overlay==null||_overlay==last||!Find(tab).ButtonPressed)throw new InvalidOperationException($"Cannot reach {tab}.");
            if(!view.GetVisibleRect().Encloses(Find("Return to campaign").GetGlobalRect()))
                throw new InvalidOperationException($"Footer clipped on {tab}");
            var scroll=_overlay.FindChildren("*","ScrollContainer",true,false).OfType<ScrollContainer>().First();
            var bounds=scroll.GetGlobalRect().Grow(1);
            foreach(var control in scroll.FindChildren("*","BaseButton",true,false).OfType<BaseButton>())
            {
                if(!control.IsVisibleInTree())continue;
                var rect=control.GetGlobalRect();
                if(rect.Position.X<bounds.Position.X || rect.End.X>bounds.End.X)
                    throw new InvalidOperationException($"{tab} button {control.Name} at {rect} clipped by {bounds}.");
                controls++;
            }
            scroll.ScrollVertical=999999;
            await Layout();
            if(tab=="Food inventory"&&populated)
            {
                int start=scroll.ScrollVertical;
                var item=scroll.FindChildren("*","Button",true,false).OfType<Button>().Last(b=>b.Text.Contains(" units"));
                PressControl(item);
                await Layout();
                if(_foodDetail==null||start<=0||_ledgerScroll!.ScrollVertical<start-1)
                    throw new InvalidOperationException($"Lost inventory selection or scroll. {start} → {_ledgerScroll?.ScrollVertical}.");
            }
        }
        foreach(string layer in FoodLayers.Skip(1).Append(FoodLayers[0]))
        {
            var menu=_overlay!.FindChildren("*","OptionButton",true,false).OfType<OptionButton>()
                .Single(b=>b.ItemCount==FoodLayers.Length && b.GetItemText(0)==FoodLayers[0]);
            menu.Select(Array.IndexOf(FoodLayers,layer));
            PressControl(Find("Show on map"));
            await Layout();
            if(_overlay!=null || !_view.FoodLayerRendered(layer==FoodLayers[0]?null:layer))
                throw new InvalidOperationException($"Layer {layer} did not render.");
            ShowFood("Overview");
            await Layout();
        }
        PressControl(Find("Return to campaign"));
        await Layout();
        if(_overlay!=null||before!=Sim.Save())throw new InvalidOperationException("Ledger changed the campaign or failed to close.");
        GD.Print($"Viewport passed. {FoodTabs.Length} tabs, {controls} controls, {FoodLayers.Length-1} map layers and close.");
    }
}

internal sealed partial class WorldView
{
    internal bool FoodLayerRendered(string? layer)=>FoodLayer==layer && _foodCache==layer &&
        (layer==null ? _foodHints?.Visible!=true : _foodHints?.Visible==true);
}
