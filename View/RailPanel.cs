using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void StageExportRail(RailLine line, FreightTrain train, Building receiver)
    {
        Sim.State.World = Sim.State.World with { Diplomacy = true };
        Sim.State.Nations[1].Computer = false;
        receiver.Nation = 1;
        train.Distance = 0;
        train.Material = Resource.Iron;
        foreach (var kind in new[] { TreatyKind.FreightAccess, TreatyKind.IronSupply })
        {
            var offer = Sim.ProposeTreaty(1, 0, kind, 24, kind == TreatyKind.IronSupply ? 4 : 0);
            if (offer.Offer == null || Sim.AnswerTreaty(0, offer.Offer.Id, true) != null)
                throw new InvalidOperationException(offer.Problem ?? "Could not stage the export contract.");
        }
        bool flood = OS.GetCmdlineUserArgs().Contains("--rail-weather");
        if (flood)
        {
            Sim.State.World = Sim.State.World with { Seasons = true };
            Sim.State.Weather[1] = new WeatherIncident(1, 0, WeatherHazard.Flood, Sim.Day, Sim.Day, Sim.Day + 3,
                Simulation.RailPoint(line, line.Length / 2), .22f, line.From);
        }
        string state = Sim.Save();
        ShowRailways();
        if (Sim.ExportRailAdvice(0, train.Id) is null || Sim.Save() != state ||
            !_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text.Contains("24 days left")))
            throw new InvalidOperationException("The export report must be read-only.");
        Press(_overlay!, "Close");
        if (!line.Closed) throw new InvalidOperationException("The player could not suspend export rail.");
        Press(_overlay!, "Reopen");
        if (line.Closed || Sim.Save() != state) throw new InvalidOperationException("Could not resume the export service.");
        if (flood && (Sim.DispatchTrack(line) != null ||
            !_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text.Contains("Flooded track"))))
            throw new InvalidOperationException("Reopening the service lost the flood warning.");
        GD.Print("Verified export advice, closure and reopening of an international line.");
    }

    internal void ShowRailways(string? message = null)
    {
        if (!_playing || Spectating || !Sim.HasLocalInventories) return;
        var body = CampaignPanel("Railways", 457, 297);
        Ui.Text(body, message ?? "Staff both stations and supply fuel. For foreign deliveries, sign freight access and a supply treaty. Load round-trip fuel at the origin.",
            14, Ui.Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        NationText.Paragraph(body, "Domestic coaches carry up to 8. Select workers or soldiers within 7 m of the platform. Migrants board automatically when it saves time.");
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
            if (!line.Closed && Sim.RailFlooded(line))
            {
                string effect = line.Construction < 1 ? "Construction waits for dry ground." :
                    Sim.DispatchTrack(line) is { Via: > 0 } ? "New departures use a dry bypass." : "Departures resume when the water recedes.";
                NationText.Paragraph(list, "Flooded track · " + effect, 14, Ui.Red);
            }
            if (line.Construction >= 1)
            {
                MenuButton(row, "Commission train", () => ShowRailways(Sim.CommissionTrain(0, line.Id,
                    (Resource)goods.GetSelectedId(), (float)reserve.Value) ?? "Freight service scheduled."));
                MenuButton(row, line.Closed ? "Reopen" : "Close", () => ShowRailways(Sim.ToggleRail(0, line.Id) ? null :
                    "Unable to reopen. Check both stations, foreign access and the supply agreement."));
                MenuButton(row, "Repair", () => ShowRailways(Sim.RepairRail(0, line.Id) ?? "Track restored.")).Disabled = line.Health >= 100;
                var route = Sim.DispatchTrack(line);
                float fuel = Simulation.RailFuel(route?.Length ?? line.Length);
                string supply = Sim.DomesticRail(line)
                    ? $"Each departure needs {fuel:0} fuel.   #{line.From} holds {Sim.LocalStock(Sim.State.Buildings[line.From], Resource.Fuel):0.#}   ·   #{line.To} holds {Sim.LocalStock(Sim.State.Buildings[line.To], Resource.Fuel):0.#}"
                    : $"International service needs {2 * fuel:0} fuel at #{line.From} for a round trip.";
                if (route is { Via: > 0 }) supply = $"Via #{route.Via} ({route.Length:0} m)   ·   " + supply;
                NationText.Paragraph(list, supply, 14, line.Health < 20 ? Ui.Gold : Ui.Muted);
                if (Sim.RepairSupplies(0, line.Id) is { } repair)
                {
                    NationText.Paragraph(list, repair.Supplies + "    ·    " + repair.Advice, 14, Ui.Paper);
                    if (repair.Load is { } load)
                    {
                        var work = Ui.Row(list, 6);
                        MenuButton(work, "Bring supplies", () => ShowRailways(Sim.SendRepairLoad(0, line.Id, load) ??
                            "An idle worker is collecting parts. Use Repair when all materials arrive."));
                        MenuButton(work, "Locate stock", () => { CloseOverlay(); FocusSite(load.Origin); });
                    }
                    else if (repair.Carrier != 0)
                        MenuButton(Ui.Row(list, 6), "Follow carrier", () => { _followCitizen = repair.Carrier; CloseOverlay(); });
                }
                else if (line.Health < 100)
                    NationText.Paragraph(list, $"Repair costs {Ui.Cost(Simulation.RailRepairCost(line))}", 14, Ui.Muted);
            }
            foreach (var terms in Sim.RailContracts(0, line.Id))
                NationText.Paragraph(list, $"{terms.Quantity:0.#} {terms.Goods.ToString().ToLowerInvariant()} · " +
                    $"{terms.NetPrice:0.##} gold net per shipment · {terms.Days} {(terms.Days == 1 ? "day" : "days")} left · " +
                    (terms.PermitEndsFirst ? "Renew access first" : "Check supply terms at expiry"),
                    14, terms.Days <= 4 ? Ui.Gold : Ui.Muted);
            foreach (var train in Sim.State.Trains.Values.Where(t => t.Line == line.Id))
            {
                int station = train.Returning ? line.To : line.From;
                int next = train.Returning ? line.From : line.To;
                string stop = train.Moving ? $"to #{next}" : $"at #{station}";
                NationText.Paragraph(list, $"Train #{train.Id} {stop}   ·   {train.Load:0.0}/42 {train.Material}   ·   {train.Delivered:0.0} delivered   ·   {train.Status}", 14, Ui.Paper);
                if (!Sim.DomesticRail(line) || train.TreatyId != 0)
                {
                    if (Sim.ExportRailAdvice(0, train.Id) is { } advice)
                        NationText.Paragraph(list, advice, 14, Ui.Muted);
                    if (train.Receipts is { Length: > 0 } receipts)
                        NationText.Paragraph(list, "Recent deliveries   ·   " + string.Join("   ·   ",
                            receipts.Select(r => $"D{r.Day}   {r.Quantity:0.#} in {r.Seconds:0.#} s")), 13, Ui.Muted);
                    continue;
                }
                var coach = new HFlowContainer();
                list.AddChild(coach);
                MenuButton(coach, "Timetable", () => ShowRailSchedule(train));
                MenuButton(coach, "Local deliveries", () => ShowStationLinks(train));
                if (train.Schedule is { } schedule)
                    Ui.Text(coach, $"{FreightPriority[schedule.Priority + 1]}   ·   {(schedule.Hold ? "Paused" : schedule.IntervalDays == 0 ? "Continuous" : $"Every {schedule.IntervalDays} d")}", 14, Ui.Muted)
                        .SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                if (train.Passengers is null)
                {
                    MenuButton(coach, "Fit coach  ·  12 wood + 6 steel + 3 tools", () =>
                        ShowRailways(Sim.AttachCoach(0, train.Id) ?? "Coach fitted. Bring your selection to the platform.")).Disabled = train.Moving;
                }
                else
                {
                    Ui.Text(coach, $"{train.Passengers.Length}/{Simulation.CoachCapacity} aboard   ·   {train.PassengerTrips} rides   ", 14, Ui.Gold)
                        .SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                    MenuButton(coach, "Board selected", () =>
                    {
                        int boarded = Sim.BoardTrain(0, train.Id, Workers.Concat(Soldiers));
                        ShowRailways(boarded > 0 ? $"{boarded} aboard for station #{next}. Riders leave automatically on arrival." :
                            $"Bring selected units within 7 m of #{station}. Leave cargo, combatants and the last station worker behind.");
                    }).Disabled = train.Moving || Sim.DispatchTrack(line) is null || train.Passengers.Length >= Simulation.CoachCapacity;
                    MenuButton(coach, "Disembark", () =>
                        ShowRailways($"{Sim.LeaveTrain(0, train.Id)} left the train.")).Disabled = train.Moving || train.Passengers.Length == 0;
                }
                MenuButton(coach, "Locate platform", () => { CloseOverlay(); FocusSite(station); });
            }
            list.AddChild(new HSeparator());
        }
        MenuButton(body, "Return to campaign", CloseOverlay, true);
    }
}

internal sealed class RailView(Node3D root, Simulation game, Landscape land, NationVisuals nations)
{
    private readonly Dictionary<int, (Node3D Root, bool Complete)> _tracks = [];
    private readonly Dictionary<int, (Node3D Engine, Node3D Wagon)> _trains = [];
    private readonly Dictionary<int, Node3D> _coaches = [];
    private readonly HashSet<int> _visibleLines = [];

    public void Update()
    {
        bool changed = false;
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
            changed |= track.Root.Visible ? _visibleLines.Add(line.Id) : _visibleLines.Remove(line.Id);
        }
        if (changed) land.ClearRailCover(_visibleLines);
        foreach (var train in game.State.Trains.Values)
        {
            var line = game.TrainTrack(train);
            if (!_trains.TryGetValue(train.Id, out var vehicles))
            {
                var model = new Node3D();
                root.AddChild(model);
                var wagon = new Node3D();
                root.AddChild(wagon);
                _trains[train.Id] = vehicles = (model, wagon);
                Color accent = nations.Color(game.State.Railways[train.Line].Nation).Darkened(.22f);
                Art.Box(model, new(1.39f, .68f, 2.8f), new(0, .48f, 0), new Color("#29282a"));
                Art.Box(model, new(1.14f, .90f, .98f), new(0, 1.12f, -.60f), accent);
                Art.Box(model, new(.85f, .52f, 1.26f), new(0, .99f, .47f), new Color("#313c41"));
                Art.Box(model, new(.23f, .52f, .26f), new(0, 1.49f, .83f), Art.Stone.Darkened(.62f));
                Art.Box(wagon, new(1.27f, .6f, 2.1f), new(0, .63f, 0), Art.Wood.Darkened(.19f));
            }
            if (train.Passengers is not null && !_coaches.ContainsKey(train.Id))
            {
                var model = new Node3D();
                root.AddChild(model);
                _coaches.Add(train.Id, model);
                Color paint = nations.Color(game.State.Railways[train.Line].Nation);
                Art.Box(model, new(1.32f, 1.12f, 2.72f), new(0, .86f, 0), paint.Darkened(.19f));
                Art.Box(model, new(1.5f, .19f, 2.91f), new(0, 1.46f, 0), new Color("#47372b"));
                Art.Box(model, new(1.22f, .16f, 2.68f), new(0, .24f, 0), Art.Stone.Darkened(.6f));
                for (int bay = -1; bay <= 1; bay++)
                    Art.Box(model, new(1.36f, .47f, .54f), new(0, 1.07f, bay * .81f), new Color("#dfb879"));
            }
            float tail = train.Passengers is null ? 3.7f : 6.7f;
            float lead = Mathf.Lerp(tail, line.Length - 1.4f, train.Distance / line.Length);
            PositionCar(vehicles.Engine, train, line, lead);
            PositionCar(vehicles.Wagon, train, line, lead - 2.63f);
            if (_coaches.TryGetValue(train.Id, out var carriage)) PositionCar(carriage, train, line, lead - 5.22f);
        }
    }

    private void PositionCar(Node3D car, FreightTrain train, RailLine line, float along)
    {
        float position = train.Returning ? line.Length - along : along;
        Point at = Simulation.RailPoint(line, position);
        car.Visible = line.Nation == game.ObservationNation || game.VisibilityAt(game.ObservationNation, at) == Sight.Visible;
        if (!car.Visible) return;
        float span = train.Returning ? -1 : 1;
        Vector3 direction = land.Ground(Simulation.RailPoint(line, position + span)) -
            land.Ground(Simulation.RailPoint(line, position - span));
        car.Position = land.Ground(at, .17f);
        car.Rotation = new Vector3(-Mathf.Atan2(direction.Y, new Vector2(direction.X, direction.Z).Length()),
            Mathf.Atan2(direction.X, direction.Z), 0);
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
