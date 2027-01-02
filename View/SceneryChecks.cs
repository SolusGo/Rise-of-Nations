using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // Face the same group toward the lens in every render check. Use the
    // actual citizen and soldier rigs, terrain, animation and camera limits.
    private void StagePortraitDetail()
    {
        var crew=StageWorkers();
        var centre=Camera.FocusPoint;
        UnitKind?[] role=[UnitKind.Archer,UnitKind.Infantry,UnitKind.Militia,null,null];
        for(int i=0;i<crew.Length;i++)
        {
            var c=crew[i];
            c.Position=centre+new Point((i-2)*1.72f,1.04f-(i-2)*.48f+.49f*(i%2));
            c.Unit=role[i];
            c.GatherTarget=null;
            c.Cargo=0;
            if(c.Unit!=null)
            {
                c.Activity=Activity.Fighting;
                c.CombatAim=c.Position+new Point(1.02f-i*.36f,2.3f);
            }
            else
            {
                c.Activity=Activity.Gathering;
                c.GatherTarget=new GatherSource(i==3?Sovereign.Core.Resource.Wood:Sovereign.Core.Resource.Food,
                    c.Position+new Point(i==3?-.35f:.65f,2),1);
            }
        }
        for(int i=0;i<16;i++) CombatFrame(1/30f);
    }

    private async System.Threading.Tasks.Task VerifyScenery()
    {
        static int Triangles(Mesh mesh)
        {
            if (mesh.GetSurfaceCount() != 1) throw new InvalidOperationException("Expected one batched surface.");
            using var arrays = mesh.SurfaceGetArrays(0);
            var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            int length = indices.Length == 0 ? points.Length : indices.Length;
            if (length == 0 || length % 3 != 0 || points.Any(p => !p.IsFinite()) ||
                normals.Length != points.Length || normals.Any(n => !n.IsFinite()) ||
                indices.Any(i => (uint)i >= points.Length))
                throw new InvalidOperationException("Invalid mesh buffer.");
            return length/3;
        }

        if (_music is not { Playing: true, Muted: false }) throw new InvalidOperationException("No title music.");
        void Rotation(bool forest)
        {
            var titles = new HashSet<string>();
            double duration = 0;
            var firstTitle = _music.Title;
            for (int i = 0; i < _music.Count; i++)
            {
                var track = _music.Score ?? throw new InvalidOperationException("Missing music stream.");
                if (!titles.Add(_music.Title) || track.GetLength() < 120 ||
                    !GameMusic.Library.Any(t => t.Forest == forest && t.Title == _music.Title && t.Path == track.ResourcePath) ||
                    track is AudioStreamOggVorbis { Loop: true } ||
                    track is AudioStreamWav wav && (!wav.Stereo || wav.LoopMode != AudioStreamWav.LoopModeEnum.Disabled))
                    throw new InvalidOperationException($"Invalid score entry {_music.Title}.");
                duration += track.GetLength();
                if (i == _music.Count - 1) break;
                _music.Next(i % 2 == 0);
                _music.Update(.4, false);
                _music.Toggle();
                _music.Update(10, false);
                if (!_music.Muted) throw new InvalidOperationException("Mute during transition failed.");
                _music.Toggle();
                _music.Update(.5, false);
                if (!_music.Playing || _music.Muted) throw new InvalidOperationException("Resume failed.");
            }
            var last = _music.Title;
            _music.Toggle();
            _music.Next(false);
            if (_music.Title == last || !_music.Muted || titles.Count != 9 ||
                Math.Abs(duration - (forest ? 1361.2 : 1277.24)) > 1)
                throw new InvalidOperationException("Music rotation incomplete.");
            _music.Toggle();
            GD.Print($"Score passed · {titles.Count} tracks, {duration:F1}s, {firstTitle} first, skip, mute and resume.");
        }
        Rotation(true);
        _music.SetPlaylist(GameMusic.Original, false);
        _music.Update(1, false);
        Rotation(false);
        _music.SetPlaylist(GameMusic.All, true);
        var all = new HashSet<string> { _music.Title };
        for (int i = 1; i < _music.Count; i++)
        {
            _music.Next(true);
            _music.Update(1, true);
            all.Add(_music.Title);
        }
        if (all.Count != 18) throw new InvalidOperationException("Full music rotation incomplete.");
        _music.SetPlaylist(null, true);
        _music.Update(1, true);
        // Exercise real mixer playback, including the threaded request and
        // both sides of the automatic overlap, without a two-minute wait.
        var outgoing = GetChildren().OfType<AudioStreamPlayer>().Single(p => p.Stream == _music.Score);
        string before = _music.Title;
        outgoing.Seek((float)outgoing.Stream.GetLength() - 8);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _music.Update(.2, true);
        if (_music.Title != before) throw new InvalidOperationException("Music advanced before the overlap.");
        outgoing.Seek((float)outgoing.Stream.GetLength() - 3);
        var timeout = Time.GetTicksMsec() + 6000;
        while (_music.Title == before && Time.GetTicksMsec() < timeout)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (_music.Title == before || !_music.Playing || !outgoing.Playing)
            throw new InvalidOperationException("Automatic crossfade did not start.");
        _music.Update(4, true);
        if (outgoing.Stream != null || !_music.Playing)
            throw new InvalidOperationException("Automatic crossfade did not finish.");
        // Change the playlist during prefetch, then repeat a single chosen song.
        var current = GetChildren().OfType<AudioStreamPlayer>().Single(p => p.Stream == _music.Score);
        current.Seek((float)current.Stream.GetLength() - 9);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _music.Update(.2, true);
        _music.SetPlaylist("market", false);
        _music.Update(1, false);
        _music.Next(true);
        if (_music.Title != "Copper and Linen" || _music.Count != 1 || !_music.Playing)
            throw new InvalidOperationException("A removed track was still queued.");
        _music.SetPlaylist("unavailable", false);
        if (_music.Count != 9 || _music.Title == "Copper and Linen")
            throw new InvalidOperationException("Missing track fallback failed.");
        _music.SetPlaylist(null, false);
        GD.Print("All 18 pieces, automatic crossfade, changed queue, single track and fallback passed.");

        Mount(Simulation.New(_rules,42,world:new(MapSize.Small,1,Ages:new())),true);
        var saved=Sim.Save();
        // The close terrain reuses one filtered tile across the whole world.
        using var tile = GroundRelief.FractureImage();
        var texture = GroundRelief.Fractures;
        if (texture != GroundRelief.Fractures || tile.GetWidth() != 512 || tile.GetHeight() != 512 ||
            tile.GetFormat() != Image.Format.Rgba8 || tile.GetMipmapCount() != 9)
            throw new InvalidOperationException("Missing shared mipmapped stone relief.");
        GD.Print("Verified shared 512×512 stone relief with mipmaps.");
        var sample = _view.OpeningField();
        var repeat = _view.OpeningField();
        try
        {
            static MeshInstance3D Wheat(Node3D plot) => plot.GetNode<Node3D>("Crops")
                .GetChildren().OfType<MeshInstance3D>().Single(m => m.MaterialOverride == Art.Harvest);
            if (Wheat(sample).Mesh != Wheat(repeat).Mesh ||
                !sample.GetChildren().OfType<MeshInstance3D>().Any(m => m.MaterialOverride == Art.BuildingFinish))
                throw new InvalidOperationException("Opening field needs cached wheat and the farm body.");
        }
        finally
        {
            sample.Free();
            repeat.Free();
        }
        Dictionary<StructureKey,ArrayMesh> designs=[];
        foreach (var (kind,era) in new[] { (BuildingKind.TownHall,0), (BuildingKind.House,0), (BuildingKind.Marketplace,0), (BuildingKind.Warehouse,0), (BuildingKind.Farmhouse,0), (BuildingKind.Farm,0),
                     (BuildingKind.TownHall,1), (BuildingKind.House,2), (BuildingKind.House,10), (BuildingKind.TownHall,16) })
        {
            BuildingParts Model() => (BuildingParts)Art.BuildingModel(kind,_view.Nations.Color(0),_view.Nations.Flag(0),
                1,ArchitectureTheme.Mediterranean,designs,era);
            MeshInstance3D Body(BuildingParts m) => kind == BuildingKind.Farm
                ? m.GetNode<BuildingParts>("Crops").GetChildren().OfType<MeshInstance3D>().Single(n=>n.MaterialOverride==Art.Harvest)
                : m.GetChildren().OfType<MeshInstance3D>().Single(n=>n.MaterialOverride==Art.BuildingFinish);
            var first=Model();
            var second=Model();
            try
            {
                if (!ReferenceEquals(first.Openings, second.Openings))
                    throw new InvalidOperationException("The light layout was not cached with the model.");
                if (kind is BuildingKind.House or BuildingKind.TownHall && !first.Openings.Any(o => !o.Lantern))
                    throw new InvalidOperationException($"Missing lit panes for {kind}, age {era}.");
                if (kind == BuildingKind.TownHall && era == 1 &&
                    (first.Openings.Length != 2 || first.Openings.Any(o => o.Face.Length() > 3.1f ||
                        Math.Abs(o.Normal.X) < .5f || o.Face.Dot(o.Normal) < 2.7f)))
                    throw new InvalidOperationException("Roundhouse glass does not follow the curved wall.");
                var shell=Body(first);
                var original=shell.Mesh;
                int low=Triangles(original);
                first.SetClose(true);
                int high=Triangles(shell.Mesh);
                if (kind != BuildingKind.Farm)
                {
                    using var arrays=shell.Mesh.SurfaceGetArrays(0);
                    var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    if (uv.Length==0 || uv.Any(v => !v.IsFinite() || v.Y is < 0 or > 1))
                        throw new InvalidOperationException($"Invalid material coordinates for {kind}, age {era}.");
                    if (kind==BuildingKind.House && !uv.Any(v => v.Y > .9f))
                        throw new InvalidOperationException("Missing upper wall shading.");
                }
                if (high<=low || Body(second).Mesh!=original)
                    throw new InvalidOperationException($"Missing detail or shared setting for {kind}, age {era}");
                second.SetClose(true);
                if (Body(second).Mesh!=shell.Mesh) throw new InvalidOperationException("Close geometry was rebuilt.");
                first.SetClose(false);
                if (shell.Mesh!=original) throw new InvalidOperationException("Original geometry lost on zoom out.");
                GD.Print($"{kind} era {era} · {low} to {high} triangles, one surface");
            }
            finally { first.Free(); second.Free(); }
        }
        void Check(string name,Mesh medium,Mesh near)
        {
            using (medium)
            using (near)
            {
                int a=Triangles(medium), b=Triangles(near);
                if (a>=b) throw new InvalidOperationException($"No extra detail for {name}");
                GD.Print($"{name} · {a} to {b} triangles");
            }
        }
        Check("Head",UnitModels.Head(),UnitModels.Head(true));
        Check("Tunic",UnitModels.Tunic(),UnitModels.Tunic(true));
        foreach (var role in Enum.GetValues<UnitKind>())
        {
            Check($"{role} coat", UnitModels.MilitaryCoat(role,false), UnitModels.MilitaryCoat(role,true));
            Check($"{role} headgear", UnitModels.Headgear(role,false), UnitModels.Headgear(role,true));
        }
        Check("Hair",UnitModels.Hair(),UnitModels.Hair(true));
        Check("Cap",UnitModels.Cap(),UnitModels.Cap(true));
        Check("Sun hat",UnitModels.SunHat(),UnitModels.SunHat(true));
        Check("Sleeve",UnitModels.Sleeve(),UnitModels.Sleeve(true));
        Check("Gaiter",UnitModels.Gaiter(),UnitModels.Gaiter(true));
        Check("Boot",UnitModels.Footwear(),UnitModels.Footwear(true));
        foreach(var part in new[] { UnitModels.Hand(),UnitModels.Apron(),UnitModels.Belt(),UnitModels.Pauldron(),
            UnitModels.Bracer(),UnitModels.Mantle(),UnitModels.FieldBag(),UnitModels.HonourSash(),
            UnitModels.Plume(),UnitModels.ScoutRoll(),UnitModels.Shield(),UnitModels.Blade(false),
            UnitModels.Tool(false,false),UnitModels.Tool(true,false),UnitModels.Tool(false,true),
            UnitModels.Sickle(),UnitModels.Bow(),UnitModels.Timber(),UnitModels.Basket() })
            using(part) _=Triangles(part);
        Landscape.CheckCanopies(Check);
        foreach (var kind in Enum.GetValues<VesselKind>())
        {
            using var hull = ShipArt.Hull(kind,_view.Nations.Color(0));
            using var canvas = ShipArt.Canvas(kind,_view.Nations.Color(0));
            GD.Print($"{kind} · {Triangles(hull)} hull and {Triangles(canvas)} sail triangles");
        }
        Camera.Focus(Sim.State.Nations[0].Capital,true);
        Camera.Zoom(10);
        Camera.Animate(1,Vector2.Zero,0);
        foreach(int quality in new[]{0,1,2,3,1,2})
            _view.Render(.016f,0,false,Soldiers,Workers,0,0,null,null,true,null,
                unitDetail:quality,buildingDetail:quality);
        if (Sim.Save()!=saved) throw new InvalidOperationException("Graphics changed the simulation.");
        GD.Print("Scenery passed · cached models, all four detail levels and unchanged simulation.");
    }
}

internal sealed partial class Landscape
{
    internal static void CheckCanopies(Action<string,Mesh,Mesh> check)
    {
        check("Conifer",Conifer(1.36f,2.75f),Fir(1.36f,2.75f));
        check("Broadleaf",Crown(false),Crown(false,true));
        check("Outcrop",Outcrop(false),Outcrop(false,true));
    }
}
