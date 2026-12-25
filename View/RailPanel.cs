using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ShowRailways(string? message = null)
    {
        if (!_playing || Spectating || !Sim.HasLocalInventories) return;
        var body = CampaignPanel("Railways", 457, 271);
        Ui.Text(body, message ?? "Staff both stations. For foreign deliveries, sign freight access and a supply treaty. Load round-trip fuel at the origin.",
            14, Ui.Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var stations = Sim.State.Buildings.Values.Where(b => b.Nation == 0 && b.Kind == BuildingKind.FreightStation && b.Complete && b.Health > 0).ToArray();
        var endpoints = Ui.Row(body, 10);
        var from = FreightPicker(endpoints, "Origin");
        var to = FreightPicker(endpoints, "Destination");
        foreach (var station in stations)
        {
            string name = $"#{station.Id} · {Sim.SettlementOf(station)?.Name ?? "Outlying station"}";
            from.AddItem(name, station.Id);
            to.AddItem(name, station.Id);
        }
        foreach (var foreign in Sim.State.Buildings.Values.Where(site => site.Nation != 0 && site.Kind == BuildingKind.FreightStation &&
                     Sim.RailDestination(0, site.Id)))
            to.AddItem($"#{foreign.Id} · {Sim.State.Nations[foreign.Nation].Name}", foreign.Id);
        if (stations.Length > 0) from.Select(0);
        if (to.ItemCount > 1) to.Select(1);
        var note = Ui.Text(body, "", 14, Ui.Gold);
        var plan = MenuButton(body, "Fund track construction", () => ShowRailways(Sim.BuildRail(0, from.GetSelectedId(), to.GetSelectedId()) ??
            "Construction funded. The origin crew lays track while on duty."));
        void Preview()
        {
            var survey = Sim.SurveyRail(0, from.GetSelectedId(), to.GetSelectedId());
            note.Text = survey.Problem ?? $"{survey.Length:0} m · {Ui.Cost(survey.Cost)}";
            plan.Disabled = survey.Problem is not null;
        }
        from.ItemSelected += _ => Preview();
        to.ItemSelected += _ => Preview();
        Preview();
        var options = Ui.Row(body, 8);
        var goods = FreightPicker(options, "Freight");
        foreach (Resource material in Enum.GetValues<Resource>().Where(r => r != Resource.Gold)) goods.AddItem(material.ToString(), (int)material);
        goods.Select(0);
        var reserve = OptionNumber(options, "Leave at origin", 10000, 1);
        reserve.MinValue = 0;
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var list = Ui.Column(scroll, 7);
        list.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (var line in Sim.State.Railways.Values.Where(r => r.Nation == 0))
        {
            var row = Ui.Row(list, 8);
            Ui.Text(row, $"#{line.From} → #{line.To} · {line.Length:0} m · {(line.Construction < 1 ? $"{line.Construction:P0} laid" : $"{line.Health:0}% condition")}",
                15, Ui.Gold).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            if (line.Construction >= 1)
            {
                MenuButton(row, "Commission train", () => ShowRailways(Sim.CommissionTrain(0, line.Id,
                    (Resource)goods.GetSelectedId(), (float)reserve.Value) ?? "Freight service scheduled."));
                MenuButton(row, line.Closed ? "Reopen" : "Close", () => { Sim.ToggleRail(0, line.Id); ShowRailways(); });
                MenuButton(row, "Repair", () => ShowRailways(Sim.RepairRail(0, line.Id) ?? "Track restored."));
            }
            foreach (var train in Sim.State.Trains.Values.Where(t => t.Line == line.Id))
                Ui.Text(list, $"Train #{train.Id} · {train.Load:0.0}/42 {train.Material} · {train.Delivered:0.0} delivered · {train.Status}", 14);
        }
        MenuButton(body, "Return to campaign", CloseOverlay, true);
    }
}

internal sealed class RailView(Node3D root, Simulation game, Landscape land, NationVisuals nations)
{
    private readonly Dictionary<int, (Node3D Root, bool Complete)> _tracks = [];
    private readonly Dictionary<int, Node3D> _trains = [];

    public void Update()
    {
        foreach (var line in game.State.Railways.Values)
        {
            bool complete = line.Construction >= 1;
            if (!_tracks.TryGetValue(line.Id, out var track) || track.Complete != complete)
            {
                track.Root?.QueueFree();
                var model = new Node3D();
                root.AddChild(model);
                _tracks[line.Id] = track = (model, complete);
                BuildTrack(model, line, complete);
            }
            track.Root.Visible = line.Nation == game.ObservationNation ||
                line.Path.All(p => game.VisibilityAt(game.ObservationNation, p) == Sight.Visible);
        }
        foreach (var train in game.State.Trains.Values)
        {
            if (!_trains.TryGetValue(train.Id, out var model))
            {
                model = new Node3D();
                root.AddChild(model);
                _trains[train.Id] = model;
                Color accent = nations.Color(game.State.Railways[train.Line].Nation).Darkened(.22f);
                Art.Box(model, new(1.39f, .68f, 2.8f), new(0, .48f, 0), new Color("#29282a"));
                Art.Box(model, new(1.14f, .90f, .98f), new(0, 1.12f, -.60f), accent);
                Art.Box(model, new(.85f, .52f, 1.26f), new(0, .99f, .47f), new Color("#313c41"));
                Art.Box(model, new(.23f, .52f, .26f), new(0, 1.49f, .83f), Art.Stone.Darkened(.62f));
                Art.Box(model, new(1.27f, .6f, 2.1f), new(0, .63f, -2.63f), Art.Wood.Darkened(.19f));
            }
            var at = game.TrainLocation(train);
            model.Visible = game.State.Railways[train.Line].Nation == game.ObservationNation ||
                game.VisibilityAt(game.ObservationNation, at) == Sight.Visible;
            Vector3 world = land.Ground(at, .17f);
            Vector3 direction = world - model.Position;
            if (train.Moving && direction.LengthSquared() > .001f) model.Rotation = new Vector3(0, Mathf.Atan2(direction.X, direction.Z), 0);
            model.Position = world;
        }
    }

    private void BuildTrack(Node3D model, RailLine line, bool complete)
    {
        Color steel = complete ? new Color("#77858d") : new Color("#ac9166");
        for (int i = 1; i < line.Path.Length; i++)
        {
            Point a = line.Path[i - 1], b = line.Path[i];
            int pieces = Math.Max(1, Mathf.CeilToInt(a.DistanceTo(b) / 2.25f));
            for (int j = 0; j < pieces; j++)
            {
                Vector3 start = land.Ground(Point.Lerp(a, b, j / (float)pieces), .12f);
                Vector3 end = land.Ground(Point.Lerp(a, b, (j + 1) / (float)pieces), .12f);
                Vector3 advance = end - start;
                if (advance.LengthSquared() < .0001f) continue;
                var sleeper = new Node3D { Position = (start + end) / 2 };
                model.AddChild(sleeper);
                sleeper.LookAt(model.ToGlobal(end), Vector3.Up, true);
                if (complete) Art.Box(sleeper, new(1.26f, .09f, .27f), new(0, -.02f, 0), Art.Wood.Darkened(.34f));
                for (int rail = -1; rail <= 1; rail += 2)
                    Art.Box(sleeper, new(.074f, .065f, advance.Length()), new(rail * .43f, .055f, 0), steel);
            }
        }
    }
}
