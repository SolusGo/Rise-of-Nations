using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// A reproducible comparison scene for --render-check. Use the same meshes and
// flag materials as live buildings and a level surface for grade comparisons.
public sealed partial class Game
{
    private void VerifyStylePicker(ConfirmationDialog dialog, OptionButton styles)
    {
        WorldView.CheckArchitectureRefresh();
        var search = (LineEdit)dialog.FindChild("ArchitectureSearch", true, false);
        var groups = (OptionButton)dialog.FindChild("ArchitectureFamily", true, false);
        var ages = (OptionButton)dialog.FindChild("ArchitectureAge", true, false);
        void Type(string text)
        {
            search.Text = text;
            search.EmitSignal(LineEdit.SignalName.TextChanged, text);
        }
        void Pick(OptionButton options,int index)
        {
            options.Select(index);
            options.EmitSignal(OptionButton.SignalName.ItemSelected, index);
        }
        if (styles.ItemCount!=57 || ages.ItemCount!=17 || groups.ItemCount!=12 ||
            styles.GetItemId(3)!=(int)ArchitectureTheme.EastAsian || styles.GetItemId(6)!=(int)ArchitectureTheme.Mercantile)
            throw new InvalidOperationException("Missing styles or legacy entries.");
        Pick(styles,3);
        int total=0;
        for (int i=1;i<groups.ItemCount;i++)
        {
            Pick(groups,i);
            total+=styles.ItemCount;
            if (styles.ItemCount!=(i==1?7:5)) throw new InvalidOperationException("Style group size mismatch.");
        }
        if (total!=57) throw new InvalidOperationException("Style group coverage failed.");
        Type("No matches here");
        if (!dialog.GetOkButton().Disabled || styles.ItemCount!=0) throw new InvalidOperationException("Empty style filter.");
        Type("garden city");
        if (styles.ItemCount!=1 || styles.GetSelectedId()!=(int)ArchitectureTheme.GardenCity || dialog.GetOkButton().Disabled)
            throw new InvalidOperationException("Filtered style ID changed.");
        Pick(ages,1);
        Pick(ages,16);
        Type("");
        Pick(groups,0);
        if (styles.GetSelectedId()!=(int)ArchitectureTheme.GardenCity) throw new InvalidOperationException("Style selection lost.");
    }

    private void VerifyArchitectureMeshes()
    {
        var all=Enum.GetValues<ArchitectureTheme>();
        if (all.Select(Art.ThemeName).Distinct().Count()!=57) throw new InvalidOperationException("Duplicate architecture labels.");
        var generated=new HashSet<ArchitectureTheme>();
        for(int seed=0;seed<128;seed++)
        {
            var roster=_rules.Nations.CampaignProfiles(8,seed,false);
            var repeated=_rules.Nations.CampaignProfiles(8,seed,false);
            if (!roster.Select(r=>r.Architecture).SequenceEqual(repeated.Select(r=>r.Architecture)))
                throw new InvalidOperationException("Architecture assignment changed for identical seeds.");
            generated.UnionWith(roster.Select(r=>r.Architecture));
        }
        if (!generated.SetEquals(all)) throw new InvalidOperationException("Missing generated styles.");
        int count=0;
        var signatures=new HashSet<int>();
        foreach (var style in all)
        {
            var signature=new HashCode();
            foreach (var kind in new[] {BuildingKind.House, BuildingKind.TownHall, BuildingKind.Watchtower,
                BuildingKind.Barracks, BuildingKind.Gate, BuildingKind.Farmhouse, BuildingKind.Foundry, BuildingKind.School})
            {
                int last=kind is BuildingKind.House or BuildingKind.TownHall ? 16 : 0;
                for (int era=0;era<=last;era++)
                {
                    var model=Art.BuildingModel(kind,_view.Nations.Color(0),_view.Nations.Flag(0),2,style,era:era);
                    try
                    {
                        var shell=model.GetChildren().OfType<MeshInstance3D>().Single(n=>n.Mesh is ArrayMesh && n.MaterialOverride==Art.BuildingFinish);
                        var mesh=shell.Mesh;
                        var bounds=mesh.GetAabb();
                        if (!bounds.Size.IsFinite() || !bounds.Position.IsFinite() || bounds.Size.Y<=0 || bounds.Size.Y>22)
                            throw new InvalidOperationException($"Invalid mesh {style} {kind} in Age {era}.");
                        var parts = (BuildingParts)model;
                        parts.SetClose(true);
                        var close = shell.Mesh.GetAabb();
                        if (!close.Size.IsFinite() || !close.Position.IsFinite() || close.Size.Y<=0 || close.Size.Y>22 ||
                            shell.Mesh.GetSurfaceCount()!=1 || shell.Mesh is not ArrayMesh detailed || detailed.SurfaceGetArrayLen(0) < 3)
                            throw new InvalidOperationException($"Invalid close mesh {style} {kind} in Age {era}.");
                        parts.SetClose(false);
                        if (shell.Mesh != mesh) throw new InvalidOperationException("Did not restore standard mesh.");
                        if (era==0 && kind is BuildingKind.House or BuildingKind.TownHall)
                        {
                            using var arrays=mesh.SurfaceGetArrays(0);
                            foreach(var vertex in arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array()) signature.Add(vertex);
                        }
                        count++;
                    }
                    finally { model.Free(); }
                }
            }
            if (!signatures.Add(signature.ToHashCode())) throw new InvalidOperationException($"Duplicate building geometry for {style}.");
        }
        GD.Print($"Verified {count} models at both detail levels, {signatures.Count} distinct home and hall meshes, all Ages and seeded rosters.");
    }

    private void StageMarket()
    {
        SetSpeed(0);
        _hud!.Root.Hide();
        _view.ShowSettlementSigns = false;
        var square = Sim.State.Nations[0].Capital + new Point(-12, 4);
        foreach (var (kind, offset) in new[]
        {
            (BuildingKind.Marketplace, new Point(0, 0)),
            (BuildingKind.Warehouse, new Point(-6, -1)),
            (BuildingKind.House, new Point(-3, -6)),
            (BuildingKind.Farmhouse, new Point(3, -5)),
            (BuildingKind.House, new Point(6, 1))
        })
        {
            int id = Sim.State.NextId++;
            Sim.State.Buildings[id] = new Building
            {
                Id = id, Nation = 0, Kind = kind, Progress = 1, Position = square + offset,
                Health = _rules.Buildings[kind].Health
            };
        }
        Camera.Focus(square + new Point(0, -1.6f), true);
        Camera.Zoom(11.5f);
        Camera.Animate(1, Vector2.Zero, 0);
    }

    private void StagePasture()
    {
        SetSpeed(0);
        _hud!.Root.Hide();
        _view.ShowSettlementSigns = false;
        Point field = Sim.State.Nations[0].Capital + new Point(-14, 1);
        foreach (var (kind, offset) in new[]
        {
            (BuildingKind.Pasture, new Point(-3, 1)), (BuildingKind.Windmill, new Point(3, -3)),
            (BuildingKind.Farm, new Point(-4, -6)), (BuildingKind.Farmhouse, new Point(6, 4))
        })
        {
            int id = Sim.State.NextId++;
            Sim.State.Buildings[id] = new Building
            {
                Id = id, Nation = 0, Kind = kind, Progress = 1, Position = field + offset,
                Health = _rules.Buildings[kind].Health, CropStock = _rules.Buildings[kind].Crops
            };
        }
        Camera.Focus(field + new Point(0, -2), true);
        Camera.Zoom(11.6f);
        Camera.Animate(1, Vector2.Zero, 0);
    }

    // Compare two foundries, or a station and a nearby factory.
    private void StageChimneys(bool grid = false)
    {
        SetSpeed(0);
        _hud!.Root.Hide();
        _view.ShowSettlementSigns = false;
        Point centre = Sim.State.Nations[0].Capital + new Point(13, -4);
        for (int side = -1; side <= 1; side += 2)
        {
            var kind = grid && side < 0 ? BuildingKind.PowerStation : BuildingKind.Foundry;
            int id = Sim.State.NextId++;
            Sim.State.Buildings[id] = new Building
            {
                Id = id, Nation = 0, Kind = kind, Progress = 1,
                Position = centre + new Point(side * 5, side * -1.5f), Health = _rules.Buildings[kind].Health,
                Factory = new FactoryOperation { Working = grid || side < 0, AirPause = !grid && side > 0,
                    FilterInstalled = grid && side > 0 }
            };
        }
        Camera.Focus(centre + new Point(0, -3), true);
        Camera.Zoom(10.6f);
        Camera.Animate(1, Vector2.Zero, 0);
    }

    private async System.Threading.Tasks.Task CaptureStyles(string output)
    {
        System.IO.Directory.CreateDirectory(output);
        for (int page=1; page<=10; page++)
        {
            var board=StageGradeComparison(true,true,page);
            for(int frame=0;frame<10;frame++)
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            if (image.SaveJpg(System.IO.Path.Combine(output,$"styles-{page:D2}.jpg"),.92f)!=Error.Ok)
                throw new InvalidOperationException("Unable to write architecture gallery.");
            board.Free();
        }
        GD.Print("Captured all 50 new styles in the architecture gallery.");
    }

    private Node3D StageGradeComparison(bool compareThemes, bool civic = false, int page = 0)
    {
        SetSpeed(0);
        _hud!.Root.Hide();
        _view.ShowSettlementSigns = false;
        Point centre = Sim.State.Nations[0].Capital;
        Camera.Focus(centre, true);
        if (page<=1) Camera.Zoom(compareThemes ? 3.02f : 4.35f);
        Camera.Animate(1, Vector2.Zero, 0);
        const float yaw = .28f;
        var board = new Node3D
        {
            Position = _view.Land.Ground(centre, 16) + new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)) * 13.2f,
            Rotation = new Vector3(0, yaw, 0)
        };
        _world!.AddChild(board);
        Art.Box(board, new(160, .3f, 120), new(0, -.43f, 0), new Color("#253337").SrgbToLinear());
        var meshes = new Dictionary<StructureKey, ArrayMesh>();
        var styles = Enum.GetValues<ArchitectureTheme>();
        // Keep the original comparison visible. Subsequent pages fit one family per board.
        if (compareThemes)
        {
            var arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--style-page="));
            if (arg != null && int.TryParse(arg[13..], out var p)) page = Math.Clamp(p,0,10);
            styles = page==0 ? styles[..7] : styles.Skip(7+(page-1)*5).Take(5).ToArray();
        }
        var types = civic
            ? new[] { BuildingKind.Watchtower, BuildingKind.CivicOffice, BuildingKind.House, BuildingKind.Barracks }
            : compareThemes
            ? new[] { BuildingKind.Shipyard, BuildingKind.Foundry, BuildingKind.FreightStation, BuildingKind.Toolworks }
            : new[] { BuildingKind.TownHall, BuildingKind.CivicOffice, BuildingKind.House, BuildingKind.Road };
        if (civic && styles.Length == 5)
            types = [BuildingKind.TownHall, BuildingKind.Watchtower, BuildingKind.House, BuildingKind.Barracks];
        int count = compareThemes ? styles.Length : 5;
        for (int col = 0; col < count; col++)
        {
            int level = civic ? 2 : compareThemes ? 1 : col + 1;
            var theme = compareThemes ? styles[col] : ArchitectureTheme.Mediterranean;
            float x = (col - (count - 1) * .5f) * 12;
            float z = compareThemes ? -20 : -15;
            Art.Box(board, new(11.8f, .22f, compareThemes ? 58 : 51), new(x, -.12f, -2),
                new Color(col % 2 == 0 ? "#44534c" : "#354641").SrgbToLinear());
            Label(compareThemes ? Art.ThemeName(theme) : $"Level {level}", new Vector3(x, .16f, compareThemes ? -29 : -25.5f), page > 0 ? 36 : 42, new Color("#f1cc85"));
            foreach (var kind in types)
            {
                if (kind == BuildingKind.Road)
                {
                    var strip = new SurfaceTool();
                    strip.Begin(Mesh.PrimitiveType.Triangles);
                    for (int i = -2; i < 2; i++)
                        RoadView.PaveLink(strip, new Point(x + i * 2, z), new Point(x + (i + 1) * 2, z), level, null);
                    board.AddChild(new MeshInstance3D { Mesh = strip.Commit(), MaterialOverride = RoadView.Paving() });
                }
                else
                {
                    var model = Art.BuildingModel(kind, _view.Nations.Color(0), _view.Nations.Flag(0), level, theme, meshes);
                    model.Position = new Vector3(x, 0, z);
                    model.Rotation = new Vector3(0, -.26f, 0);
                    board.AddChild(model);
                }
                string title = compareThemes ? _rules.Buildings[kind].Name : _rules.BuildingLevels[kind][col].Name;
                Label(title, new Vector3(x, .1f, z + (kind == BuildingKind.TownHall ? 5.15f : compareThemes ? 4.35f : 3.75f)), 30, new Color("#e1e5d7"));
                z += compareThemes ? 13 : 10;
            }
        }

        return board;

        void Label(string title, Vector3 at, int size, Color tint) => board.AddChild(new Label3D
        {
            Text = title, Position = at, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            OutlineModulate = new Color("#142028"), OutlineSize = 8, FontSize = size, PixelSize = .031f,
            Modulate = tint, NoDepthTest = true
        });
    }
}
