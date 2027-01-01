using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void VerifyScenery()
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
        var track=_music.Score ?? throw new InvalidOperationException("Expected the installed music stream.");
        if (!track.Stereo || Math.Abs(track.GetLength()-130)>.05 ||
            track.LoopBegin!=0 || track.LoopMode!=AudioStreamWav.LoopModeEnum.Forward ||
            Math.Abs(track.LoopEnd-track.GetLength()*track.MixRate)>1)
            throw new InvalidOperationException($"Music loop {track.GetLength():F3}s, end {track.LoopEnd}, mode {track.LoopMode}");
        _music.Toggle();
        if (!_music.Muted) throw new InvalidOperationException("Mute failed");
        _music.Toggle();
        if (!_music.Playing || _music.Muted) throw new InvalidOperationException("Resume failed");
        GD.Print($"Stereo score passed · {track.GetLength():F2} seconds, {track.MixRate} Hz, full loop, mute and resume.");

        Mount(Simulation.New(_rules,42,world:new(MapSize.Small,1,Ages:new())),true);
        var saved=Sim.Save();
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
                var shell=Body(first);
                var original=shell.Mesh;
                int low=Triangles(original);
                first.SetClose(true);
                int high=Triangles(shell.Mesh);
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
        Check("Helmet",UnitModels.Helmet(),UnitModels.Helmet(true));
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
