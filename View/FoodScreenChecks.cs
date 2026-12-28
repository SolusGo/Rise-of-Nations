using Godot;

namespace Sovereign.View;

public sealed partial class Game
{
    private async System.Threading.Tasks.Task CheckFoodControls()
    {
        SetSpeed(0);
        var view = GetViewport();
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
        int controls=0;
        foreach(var tab in FoodTabs)
        {
            var last=_overlay;
            PressControl(Find(tab));
            await Layout();
            if(_overlay==null||_overlay==last||!Find(tab).ButtonPressed)throw new InvalidOperationException($"Cannot reach {tab}.");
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
