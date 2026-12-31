using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class InstitutionMesh
{
    internal static MeshInstance3D Model(InstitutionDesign design,bool reduced)
    {
        var art=new InstitutionMesh(design,reduced);
        var model=new MeshInstance3D
        {
            Name=reduced?"LandmarkSilhouette":"InstitutionWing",Mesh=art.Finish(),MaterialOverride=Art.BuildingFinish,
            CastShadow=reduced?GeometryInstance3D.ShadowCastingSetting.Off:GeometryInstance3D.ShadowCastingSetting.On
        };
        if(!reduced)
        {
            var seal=SeatEmblems.Texture(design.Facility.Number);
            model.AddChild(new Sprite3D
            {
                Name="RegisterSeal",Texture=seal,
                PixelSize=.368f*design.Anchor.Width/Math.Max(1,seal.GetWidth()),
                Position=art.SealPoint,Rotation=new Vector3(0,design.Anchor.Yaw,0),
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,DoubleSided=false
            });
        }
        return model;
    }
}

internal sealed partial class WorldView
{
    // There can be only one project per nation. An independent sibling layer
    // avoids rebuilding the host, survives farm/pasture batching and cannot
    // accidentally become a child of rotating mill sails or a growing crop.
    private sealed class InstalledWing(int site, InstitutionDesign design)
    {
        internal readonly int Host=site;
        internal readonly InstitutionDesign Design=design;
        internal readonly Node3D Root=new(){Name="Institution_"+site};
        internal MeshInstance3D? Near,Far;
        internal bool? Reduced;
        internal bool Showing;
        internal void Remove()
        {
            Root.Visible=false;
            Root.QueueFree();
        }
        internal void Display(bool seen,bool reduced)
        {
            if(Showing!=seen){Root.Visible=Showing=seen;}
            if(!seen||Reduced==reduced)return;
            if(reduced&&Far==null)Root.AddChild(Far=InstitutionMesh.Model(Design,true));
            if(!reduced&&Near==null)Root.AddChild(Near=InstitutionMesh.Model(Design,false));
            if(Near!=null)Near.Visible=!reduced;
            if(Far!=null)Far.Visible=reduced;
            Reduced=reduced;
        }
    }

    private InstalledWing?[] _institutionViews=new InstalledWing?[WorldSettings.MaximumNations];
    private int _institutionCount;
    private void RenderInstitutionWings(bool low)
    {
        var owners=_sim.State.Nations;
        // Independence can create successors beyond the lobby's founding limit.
        if(owners.Count>_institutionViews.Length)Array.Resize(ref _institutionViews,owners.Count);
        for(int i=0;i<Math.Max(_institutionCount,owners.Count);i++)
        {
            var before=_institutionViews[i];
            if(i>=owners.Count || owners[i].Seat.Project is not {Ready:true} project ||
                !_sim.State.Buildings.TryGetValue(project.Host,out var site) ||
                InstitutionDesign.Resolve(owners[i],site,Nations.Color(i)) is not {} design)
            {
                before?.Remove();
                _institutionViews[i]=null;
                continue;
            }
            // Apply the same sight test before construction, even while
            // paused. Fogged last-known structures never receive live updates.
            if(!_sim.CanSeeBuilding(_sim.ObservationNation,site))
            {
                before?.Display(false,false);
                continue;
            }
            if(before==null || before.Host!=site.Id || before.Design!=design)
            {
                before?.Remove();
                _institutionViews[i]=before=new InstalledWing(site.Id,design);
                before.Root.Position=Land.Ground(site.Position,.07f);
                _root.AddChild(before.Root);
            }
            before.Display(true,low||(_wide&&site.Id!=_selectedSite));
        }
        _institutionCount=owners.Count;
    }
}
