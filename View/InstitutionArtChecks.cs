using Godot;
using Sovereign.Core;
using B = Sovereign.Core.BuildingKind;

namespace Sovereign.View;

internal sealed partial class InstitutionMesh
{
    // Inspect the CPU arrays before upload so the same invariants run with
    // either Godot's dummy renderer or the player's graphics driver.
    internal int ValidateGeometry()
    {
        if(_points.Count==0||_normals.Count!=_points.Count||_finish.Count!=_points.Count||
            _colors.Count!=_points.Count||_triangles.Count%3!=0||Triangles>3000)
            throw new InvalidOperationException("Invalid building surface for "+_design);
        var shape=new HashCode();
        for(int i=0;i<_points.Count;i++)
        {
            var v=_points[i];
            if(!v.IsFinite()||v.Y<-.25f||v.Y>19||Math.Abs(v.X)>5||Math.Abs(v.Z)>5||
                !_normals[i].IsFinite()||Math.Abs(_normals[i].LengthSquared()-1)>.001f)
                throw new InvalidOperationException("Invalid wing vertex "+v+" · "+_design);
            shape.Add(v);
        }
        for(int i=0;i<_triangles.Count;i+=3)
        {
            int first=_triangles[i];
            var normal=(_points[_triangles[i+2]]-_points[first]).Cross(_points[_triangles[i+1]]-_points[first]);
            if(normal.Dot(_normals[first])<=0)throw new InvalidOperationException("Inverted wing facet · "+_design);
        }
        return shape.ToHashCode();
    }
}

internal sealed partial class WorldView
{
    internal void VerifyInstalledWings()
    {
        static void Need(bool ok,string text){if(!ok)throw new InvalidOperationException("Institution layer · "+text);}
        var nation=_sim.State.Nations[0];
        var state=nation.Seat;
        var hall=_sim.State.Buildings.Values.First(b=>b.Nation==0&&b.Kind==B.TownHall);
        var saved=(state.Project,state.Number,hall.Health,hall.Progress,hall.Architecture,_wide,_selectedSite);
        try
        {
            var project=new SeatProject{Number=state.Number,Host=hall.Id};
            state.Project=project;
            _wide=false;
            RenderInstitutionWings(false);
            Need(_institutionViews[0]==null,"an unbuilt conversion appeared");
            project.Ready=project.Active=true;
            RenderInstitutionWings(false);
            var model=_institutionViews[0]??throw new InvalidOperationException("Missing completed landmark.");
            var near=model.Near;
            Need(near is {Visible:true}&&near.GetNodeOrNull<Sprite3D>("RegisterSeal")?.Texture==
                SeatEmblems.Texture(project.Number)&&model.Far==null,"missing full detail");
            RenderInstitutionWings(true);
            Need(model.Far is {Visible:true}&&near!.Visible==false&&model.Far.GetChildCount()==0,"reduced geometry");
            _wide=true;_selectedSite=hall.Id;
            RenderInstitutionWings(false);
            Need(model.Near==near&&near!.Visible&&model.Far!.Visible==false,"selection lost the cached close model");
            _selectedSite=0;
            RenderInstitutionWings(false);
            Need(model.Far!.Visible,"wide view did not return to reduced detail");
            model.Display(false,false);
            Need(!model.Root.Visible,"hidden site exposed its landmark");
            RenderInstitutionWings(false);
            Need(model.Root.Visible,"visible site did not recover");
            project.PublicAccess=true;
            RenderInstitutionWings(false);
            Need(_institutionViews[0]?.Design.Use==InstitutionUse.Gallery&&!model.Root.Visible,"gallery did not replace the original work");
            state.Number=state.Number==1?2:1;
            RenderInstitutionWings(false);
            Need(_institutionViews[0]?.Design.Use==InstitutionUse.Historic,"historic conversion");
            state.Number=project.Number;
            project.Active=false;
            hall.Architecture=ArchitectureTheme.Nordic;
            RenderInstitutionWings(false);
            Need(_institutionViews[0]?.Design is {Use:InstitutionUse.Closed,Style:ArchitectureTheme.Nordic},"closed or redesigned site");
            hall.Health=0;
            RenderInstitutionWings(false);
            Need(_institutionViews[0]==null,"destroyed host kept its wing");
            hall.Health=saved.Health;
            hall.Progress=.82f;
            RenderInstitutionWings(false);
            Need(_institutionViews[0]==null,"unfinished host gained a wing");
            hall.Progress=1;
            project.Dedicated=true;
            RenderInstitutionWings(false);
            Need(_institutionViews[0]==null,"mismatched host accepted");
            project.Dedicated=false;
            RenderInstitutionWings(false);
            state.Project=null;
            RenderInstitutionWings(false);
            Need(_institutionViews[0]==null,"civilian use did not remove the institution");
            var countries=_sim.State.Nations;
            int count=countries.Count;
            try
            {
                while(countries.Count<=WorldSettings.MaximumNations)countries.Add(new Nation{Id=countries.Count});
                RenderInstitutionWings(false);
                Need(_institutionViews.Length>=countries.Count,"missing successor country slot");
            }
            finally { countries.RemoveRange(count,countries.Count-count); }
        }
        finally
        {
            (state.Project,state.Number,hall.Health,hall.Progress,hall.Architecture,_wide,_selectedSite)=saved;
            RenderInstitutionWings(false);
        }
    }
}

public sealed partial class Game
{
    private void VerifyInstitutionArt()
    {
        string before=Sim.Save();
        var profile=Sim.State.Nations[0].Profile!;
        var designs=new HashSet<(InstitutionRoof,B)>();
        var roofs=new HashSet<InstitutionRoof>();
        var silhouettes=new HashSet<int>();
        int maximum=0,distant=0;
        foreach(var plan in SeatFacilities.All.Values)
        {
            var design=new InstitutionDesign(plan,plan.Host,0,profile.Architecture,_view.Nations.Color(0),InstitutionUse.Specialist);
            var bay=design.Anchor;
            if(bay.Width<=0||bay.Cornice<=0||Math.Abs(bay.X)<bay.Width*.5f)
                throw new InvalidOperationException("An institutional bay obstructs the central entrance · "+plan.Name);
            if(!designs.Add((design.Roof,plan.Host)))continue;
            var near=new InstitutionMesh(design,false);var far=new InstitutionMesh(design,true);
            near.ValidateGeometry();far.ValidateGeometry();
            if(far.Triangles>=near.Triangles)throw new InvalidOperationException("Distant geometry not simplified · "+plan.Name);
            maximum=Math.Max(maximum,near.Triangles);distant=Math.Max(distant,far.Triangles);
            if(!roofs.Add(design.Roof))continue;
            var shared=design with {Host=B.TownHall};
            var variant=new InstitutionMesh(shared,true);
            if(!silhouettes.Add(variant.ValidateGeometry()))throw new InvalidOperationException("Repeated silhouette · "+design.Roof);
            using var built=variant.Finish();
            if(built.GetSurfaceCount()!=1)throw new InvalidOperationException("Landmark batching failed.");
        }
        if(SeatFacilities.All.Count!=765||roofs.Count!=Enum.GetValues<InstitutionRoof>().Length)
            throw new InvalidOperationException("Incomplete government architecture coverage.");
        foreach(int era in Enumerable.Range(0,17))
        foreach(var mode in Enum.GetValues<InstitutionUse>())
        {
            var design=new InstitutionDesign(SeatFacilities.All[1],B.TownHall,era,ArchitectureTheme.Nordic,_view.Nations.Color(0),mode);
            new InstitutionMesh(design,false).ValidateGeometry();
        }
        _view.VerifyInstalledWings();
        ShowSeatProjects();
        Press(_overlay!,"Preview architecture");
        var studio=_overlay!.FindChild("InstitutionStudio",true,false)??throw new InvalidOperationException("Missing architecture preview.");
        Press(_overlay!,"Study wing");Press(_overlay!,"Turn right");Press(_overlay!,"Whole building");
        Press(_overlay!,"Civilian host");Press(_overlay!,"Show conversion");
        foreach(var (field,index) in new[]{("WingHost",0),("WingEra",16),("WingUse",1)})
        {
            var picker=(OptionButton)studio.FindChild(field,true,false)!;
            picker.Select(index);
            picker.EmitSignal(OptionButton.SignalName.ItemSelected,index);
        }
        Press(_overlay!,"Distant detail");
        if(studio.FindChild("LandmarkSilhouette",true,false)==null)throw new InvalidOperationException("Preview kept full detail.");
        Press(_overlay!,"Reset view");
        if(studio.FindChild("RegisterSeal",true,false)==null)throw new InvalidOperationException("Preview lost the charter seal.");
        Press(_overlay!,"Back to institution");
        Press(_overlay!,"Continue campaign");
        if(Sim.Save()!=before)throw new InvalidOperationException("Architecture inspection changed the campaign.");
        GD.Print($"Institution art · {SeatFacilities.All.Count} plans, {roofs.Count} silhouettes, {designs.Count} host and roof combinations. Timeless dedicated models up to {maximum} close and {distant} distant triangles.");
    }
}
