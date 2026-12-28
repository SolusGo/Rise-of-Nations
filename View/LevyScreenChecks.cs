using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private static readonly UnitKind[] LevyRoles =
        [UnitKind.Militia, UnitKind.Spearman, UnitKind.Slinger, UnitKind.Clubman];

    private void StageLevyDetail()
    {
        var crew = StageWorkers();
        var centre = Camera.FocusPoint;
        for (int i=0; i<crew.Length; i++)
        {
            var soldier = crew[i];
            soldier.Unit = i < LevyRoles.Length ? LevyRoles[i] : UnitKind.FlagBearer;
            soldier.Activity = Activity.Fighting;
            soldier.Order = Order.Hold;
            soldier.GatherTarget = null;
            soldier.Cargo = 0;
            soldier.Position = centre + (i < 4 ? new Point((i-1.5f)*2.65f,1.3f) : new Point(0,-1.3f));
            soldier.CombatAim = soldier.Position + new Point(-.5f,3);
        }
        for (int i=0; i<27; i++) CombatFrame(1 / 30f);
    }

    private async System.Threading.Tasks.Task CheckLevyRecruitment(string[] args)
    {
        // Use a disposable campaign with enough eligible adults to fill all four slots.
        var rules = Balance.Read(Godot.FileAccess.GetFileAsString("res://Data/balance.json"),
            Godot.FileAccess.GetFileAsString("res://Data/nations.json"));
        rules.StartingCitizens = 16;
        var game = Simulation.New(rules,42,world:new WorldSettings(LocalStores:true,
            Food:new FoodSettings(), Ages:args.Contains("--ages") ? new AgesSettings() : null));
        var nation = game.State.Nations[0];
        nation.SetTreasury(0);
        if (!game.Place(0, BuildingKind.Barracks, nation.Capital + new Point(-13,0), out string error))
            throw new InvalidOperationException(error);
        var post = game.State.Buildings.Values.Last();
        game.OrderConstruction(0, game.State.Citizens.Values.Where(c => game.CanOrder(c, 0)).Select(c => c.Id), post.Id);
        for (int i = 0; i < 8 * rules.TickRate * rules.SecondsPerDay && !game.OnDuty(post); i++)
            game.Advance();
        if (!post.Complete || !game.OnDuty(post) || nation.Treasury != 0)
            throw new InvalidOperationException("Zero-gold barracks construction or staffing failed.");
        Mount(game,true);
        SetSpeed(0);
        if (args.Contains("--large-labels"))
        {
            _performance = _performance with { InterfaceScale=110 };
            ApplyInterfaceScale();
        }
        Site = post.Id;
        Camera.Focus(post.Position,true);
        _hud!.Refresh(true);
        async System.Threading.Tasks.Task Layout()
        {
            for (int i=0; i<4; i++) await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        }
        Button Find(string title) => _hud.Root.FindChildren("*","Button",true,false).OfType<Button>()
            .First(b=>b.IsVisibleInTree() && b.Text==title);
        await Layout();
        PressControl(Find("Regulars"));
        await Layout();
        if (!Find("Infantry").Disabled) throw new InvalidOperationException("Unfunded regular was enabled.");
        PressControl(Find("Levies"));
        await Layout();
        foreach (var role in LevyRoles)
        {
            var button = Find(Simulation.UnitName(role));
            if (button.Disabled || !button.TooltipText.Contains("Food only"))
                throw new InvalidOperationException($"Unavailable {role}: {button.TooltipText}");
            PressControl(button);
            await Layout();
            if (post.Queue.LastOrDefault()?.Kind != role || nation.Treasury != 0)
                throw new InvalidOperationException($"Failed to recruit {role} at {button.GetGlobalRect()}.");
        }
        GD.Print($"Recruitment viewport passed at {GetWindow().Size}. Built barracks and queued four levies with zero gold.");
    }
}
