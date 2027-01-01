using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private SelectionMemory _memory = null!;
    private UnitFilter _filter;
    private readonly HashSet<int> _sites = [];
    private bool _constructionSelection;
    private IEnumerable<int> Selection => Soldiers.Concat(Workers);
    private int CountSelected => Soldiers.Count + Workers.Count;
    private readonly List<(int Id, Vector2 Screen)> _visibleUnits = [];
    private ulong _seenAt;
    private Transform3D _screenTransform;
    private float _screenZoom;
    private Vector2 _screenSize;
    private int _lastIdleSoldier;
    private int _selectionPage, _viewMode;
    private int[] _marqueeIds = [];
    private string _dragMode = "";
    private float _marqueeAt;

    private IEnumerable<Citizen> People(IEnumerable<int> ids)
    {
        foreach (int id in ids)
            if (_memory.Eligible(id)) yield return Sim.State.Citizens[id];
    }

    private void RememberSelection()
    {
        if (_memory == null || Spectating) return;
        _memory.Remember(Selection, _options.HistoryDepth);
        _filter = UnitFilter.All;
        _selectionPage = 0;
        if (CountSelected > 0) _sites.Clear();
    }

    private void SyncSelection()
    {
        if (_selectedVessel != 0 && CommandVessel == null)
        {
            _selectedVessel = 0;
            _courseEdit = null;
            _planningSeaPatrol = false;
        }
        if (!_memory.Current(Workers,Soldiers))
        {
            _memory.Prune();
            if (!_memory.Current(Workers,Soldiers)) RememberSelection();
        }
        _sites.RemoveWhere(id => !Sim.State.Buildings.TryGetValue(id, out var b) || b.Health <= 0 || b.Nation != 0 ||
            _constructionSelection && b.Complete);
        if (_constructionSelection && !_sites.Contains(Site)) Site = 0;
        if (_sites.Count == 0) _constructionSelection = false;
        if (Site != 0 && Sim.State.Buildings.TryGetValue(Site, out var site) && site.Nation == 0) _sites.Add(Site);
        if (Site == 0 && _sites.Count != 0) Site = _sites.First();
    }

    private void ChooseUnits(IEnumerable<int> ids, bool fresh = true, bool locate = false)
    {
        var units = People(ids).DistinctBy(c => c.Id).ToArray();
        ClearSelection();
        foreach (var c in units) (c.Unit == null ? Workers : Soldiers).Add(c.Id);
        if (units.Length == 1) Person = units[0].Id;
        if (fresh) RememberSelection();
        _selectionPage = 0;
        if (units.Length > 0)
        {
            if (locate)
            {
                var cluster = units.GroupBy(c => ((int)MathF.Floor(c.Position.X/18), (int)MathF.Floor(c.Position.Y/18)))
                    .MaxBy(g => g.Count())!;
                Camera.Focus(new(cluster.Average(c => c.Position.X),cluster.Average(c => c.Position.Y)));
            }
            if (_options.SelectionSound && CanHear)
            {
                _audio?.Select();
                if (Soldiers.Count > 0) MilitaryVoice(MilitaryReply.Select);
                else _audio?.CitizenReply(units[0].Id, Reply.Select);
            }
        }
        _hud?.Refresh();
    }

    private bool Match(Citizen c, UnitFilter filter) => Sim.Matches(c, filter, _options.Wounded * .01f, _options.FoodDays);
    private void FilterTo(UnitFilter filter)
    {
        SyncSelection();
        _filter = filter;
        ChooseUnits(_memory.Filter(c => Match(c, filter)), false);
        if (CountSelected == 0) _hud?.Log($"No {filter.ToString().ToLowerInvariant()} in selection. Restore with {KeyLabel("Restore")}.");
    }

    private void CycleCategory()
    {
        SyncSelection();
        var target = _filter switch
        {
            UnitFilter.All when People(_memory.Source).Any(c => c.Unit != null) => UnitFilter.Military,
            UnitFilter.All or UnitFilter.Military when People(_memory.Source).Any(c => c.Unit == null) => UnitFilter.Civilians,
            _ => UnitFilter.All
        };
        FilterTo(target);
    }

    private void CycleRole()
    {
        SyncSelection();
        var roles = People(_memory.Source).Select(Simulation.UnitRole).Distinct().ToArray();
        if (roles.Length == 0) return;
        string[] active = People(Selection).Select(Simulation.UnitRole).Distinct().ToArray();
        int index = active.Length == 1 ? Array.IndexOf(roles, active[0]) + 1 : 0;
        if (index >= roles.Length) FilterTo(UnitFilter.All);
        else ChooseUnits(_memory.Filter(c => Simulation.UnitRole(c) == roles[index]), false);
    }

    private void MilitarySet(string mode, int step = 0)
    {
        IEnumerable<Citizen> candidates = mode.Contains("Visible")
            ? People(OnScreen(GetViewport().GetVisibleRect())) : People(Sim.State.Citizens.Keys);
        if (mode.Contains("Idle")) candidates = candidates.Where(c => Match(c, UnitFilter.Idle));
        if (mode.Contains("Independent")) candidates = candidates.Where(c => c.Company == 0);
        if (mode == "IdleCompanies") candidates = candidates.Where(c => c.Company != 0);
        var members = candidates.Where(c => c.Unit != null).Select(c => c.Id).Order().ToArray();
        if (members.Length == 0) { _hud?.Log("No matching soldiers available."); return; }
        if (step == 0) ChooseUnits(members);
        else
        {
            _lastIdleSoldier = step > 0 ? members.FirstOrDefault(id => id > _lastIdleSoldier, members[0]) :
                members.LastOrDefault(id => id < _lastIdleSoldier, members[^1]);
            ChooseUnits([_lastIdleSoldier], locate:true);
        }
    }

    private void SelectWholeCompanies()
    {
        int[] members = People(Soldiers).Select(c => c.Company).Distinct()
            .Where(Sim.State.Companies.ContainsKey).SelectMany(id => Sim.State.Companies[id].Members).ToArray();
        if (members.Length > 0) ChooseUnits(members);
        else _hud?.Log("Select a company member first.");
    }

    // Project once per refresh for the marquee, hover tests and tactical layers.
    private void VisibleUnits(bool force = false)
    {
        ulong now = Time.GetTicksMsec();
        var viewport = GetViewport().GetVisibleRect();
        if (!force && _seenAt != 0 && _screenSize == viewport.Size && now - _seenAt < 110 && _screenTransform == Camera.GlobalTransform &&
            _screenZoom == Camera.Size) return;
        _seenAt = now;
        _screenTransform = Camera.GlobalTransform;
        _screenZoom = Camera.Size;
        _visibleUnits.Clear();
        _screenSize = viewport.Size;
        var projection = new StrategyCamera.MapProjection(Camera);
        var bounds = viewport.Grow(16);
        float radius = Camera.ViewSize * (bounds.Size.Aspect() + 1);
        foreach (var c in Sim.State.Citizens.Values)
        {
            if (c.Health <= 0 || c.Embarked != 0 || (c.Position-Camera.FocusPoint).LengthSquared > radius*radius ||
                !_view.CanPickPerson(c)) continue;
            var p = _view.PersonPoint(c);
            if (Camera.IsPositionBehind(p)) continue;
            var screen = projection.Pixel(p);
            if (bounds.HasPoint(screen)) _visibleUnits.Add((c.Id,screen));
        }
    }

    private IEnumerable<int> OnScreen(Rect2 area, bool force = true)
    {
        VisibleUnits(force);
        foreach (var (id, screen) in _visibleUnits)
            if (area.HasPoint(screen) && _memory.Eligible(id) &&
                Sim.IndoorWorkplace(Sim.State.Citizens[id]) == null) yield return id;
    }

    private int[] BoxMembers(Rect2 area, string mode, bool force = false)
    {
        var list = OnScreen(area, force);
        if (mode == "Military") list = list.Where(id => Sim.State.Citizens[id].Unit != null);
        if (mode == "Workers") list = list.Where(id => Sim.State.Citizens[id].Unit == null);
        return list.ToArray();
    }

    private void PreviewBox(InputEventMouseMotion motion, Rect2 area)
    {
        string mode = Gesture(motion, "Building list", "Military", "Workers", "Subtract", "Add");
        if (_clock < _marqueeAt && _dragMode == mode) return;
        _marqueeAt = _clock + .035f;
        _dragMode = mode;
        _marqueeIds = mode == "Building list" ? [] : BoxMembers(area, mode);
        _marquee.Color = new Color(DragColour(), .14f);
    }

    private Color DragColour() => _dragMode switch
    {
        "Workers" => new Color("#5be9bd"), "Military" => new Color("#ff9950"), "Add" => Colors.White,
        "Subtract" => Ui.Red, _ => Ui.Gold
    };

    private void CommitLeft(InputEventMouseButton click)
    {
        bool drag = _mouseStart.DistanceTo(click.Position) > _options.Threshold;
        var area = new Rect2(_mouseStart, click.Position - _mouseStart).Abs();
        if (drag)
        {
            string mode = Gesture(click, "Building list", "Military", "Workers", "Subtract", "Add");
            if (mode == "Building list") ShowBuildingList(area);
            else
            {
                int[] group = BoxMembers(area, mode, true);
                ChooseUnits(mode switch
                {
                    "Subtract" => Selection.Except(group),
                    "Add" => Selection.Union(group),
                    _ => group
                });
                if (mode == "" && _options.SmartArmy && Soldiers.Count > 0) FilterTo(UnitFilter.Military);
            }
        }
        else if (PickCitizen(click.Position) is {} c && _memory.Eligible(c.Id))
        {
            if (Gesture(click, "Workers") != "")
            {
                SyncSelection();
                bool Same(Citizen other) => Simulation.UnitRole(other) == Simulation.UnitRole(c);
                if (_memory.Source.Contains(c.Id)) ChooseUnits(_memory.Filter(Same), false);
                else ChooseUnits(People(OnScreen(GetViewport().GetVisibleRect())).Where(Same).Select(x => x.Id));
            }
            else if (Gesture(click,"Add") != "")
                ChooseUnits(Selection.Contains(c.Id) ? Selection.Where(id => id != c.Id) : Selection.Append(c.Id));
            else { ClickInspect(click.Position, false); RememberSelection(); }
        }
        else if (Gesture(click,"Add") != "" && PickBuilding(click.Position) is { Nation:0 } site)
        {
            var ids = _sites.ToHashSet();
            if (!ids.Add(site.Id)) ids.Remove(site.Id);
            ChooseSites(ids);
        }
        else ClickInspect(click.Position, Gesture(click,"Add") != "");
    }

    private void ChooseSites(IEnumerable<int> ids)
    {
        int[] allowed = ids.Where(id => Sim.State.Buildings.TryGetValue(id, out var b) && b.Nation == 0 && b.Health > 0)
            .Distinct().ToArray();
        ClearSelection();
        _sites.UnionWith(allowed);
        _constructionSelection = allowed.Length > 1 && allowed.All(id => !Sim.State.Buildings[id].Complete);
        Site = allowed.FirstOrDefault();
        RememberSelection();
        _hud?.Refresh(true);
    }

    private void EquivalentSites(Building building, bool visible)
    {
        var rect = GetViewport().GetVisibleRect();
        // Keep the clicked site as the anchor, even when it was placed last.
        ChooseSites(Sim.State.Buildings.Values.Where(b => b.Nation == 0 && b.Health > 0 &&
            (building.Complete ? b.Complete && b.Kind == building.Kind : !b.Complete) &&
            (!visible || rect.HasPoint(Project(b.Position)))).Select(b => b.Id).Prepend(building.Id));
        if (!building.Complete)
            _hud?.Log($"{_sites.Count} unfinished sites selected · {(visible ? "in view" : "nationwide")}. Use Batch for crew limits and filters.");
    }
}
