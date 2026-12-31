using Godot;
using Sovereign.Core;
using B = Sovereign.Core.BuildingKind;

namespace Sovereign.View;

public sealed partial class Game
{
    private void InstitutionPreviewButton(Node panel,SeatFacility plan,SeatProject? project)
    {
        var preview=MenuButton(panel,project is {Ready:true}?"Inspect architecture":"Preview architecture",
            ()=>InstitutionStudio(plan));
        preview.Name="InstitutionPreview";
        preview.TooltipText="Rotate the host and its new rooms, compare civilian use, and try another Age.";
    }

    private void InstitutionStudio(SeatFacility plan)
    {
        if(!_playing||Spectating)return;
        var nation=Sim.State.Nations[0];
        var project=nation.Seat.Project;
        var host=project!=null?Sim.State.Buildings.GetValueOrDefault(project.Host):null;
        if(host?.Nation!=0)host=null;
        var banner=_view.Nations.Color(0);
        var installed=InstitutionDesign.Resolve(nation,host,banner);
        int initialEra=host?.Design?.Installed??(Sim.HasAges?Sim.CurrentAge(0):0);
        int choice=host?.Kind==B.TownHall?0:1;
        var initialUse=installed?.Use??InstitutionUse.Specialist;
        int era=initialEra;
        var use=initialUse;
        bool plain=false,focus=false,reduced=false;
        int direction=0;

        var body=CampaignPanel("Institution architecture",471,284);
        body.Name="InstitutionStudio";
        var head=Ui.Row(body,8);
        SeatEmblems.Add(head,plan.Number);
        NationText.Paragraph(head,plan.Name,20,Ui.Gold).SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        NationFlags.Add(head,new(49,32),_view.Nations.Flag(0));
        var page=Ui.Row(body,14);
        page.SizeFlagsVertical=Control.SizeFlags.ExpandFill;
        var frame=new SubViewportContainer
        {
            Name="ArchitectView",Stretch=true,CustomMinimumSize=new(420,291),
            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,SizeFlagsVertical=Control.SizeFlags.ExpandFill,
            MouseFilter=Control.MouseFilterEnum.Ignore
        };
        page.AddChild(frame);
        var viewport=new SubViewport
        {
            OwnWorld3D=true,Size=new Vector2I(534,341),Msaa3D=Viewport.Msaa.Msaa2X,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Once
        };
        frame.AddChild(viewport);
        var scene=new Node3D();
        viewport.AddChild(scene);
        scene.AddChild(new WorldEnvironment { Environment=new Godot.Environment
        {
            BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new("#162831"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,
            AmbientLightColor=new("#d4e5e6"),AmbientLightEnergy=.61f
        }});
        scene.AddChild(new DirectionalLight3D{RotationDegrees=new(-43,-32,0),LightEnergy=1.18f,LightColor=new("#ffe6c8")});
        var camera=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,KeepAspect=Camera3D.KeepAspectEnum.Height,Current=true};
        scene.AddChild(camera);
        var hostNode=new Node3D();
        var addition=new Node3D();
        scene.AddChild(hostNode);scene.AddChild(addition);

        var scroll=new ScrollContainer{CustomMinimumSize=new(318,0),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        page.AddChild(scroll);
        var options=Ui.Column(scroll,6);
        options.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        OptionButton Picker(string label,string name,string[] entries,int initial)
        {
            Ui.Text(options,label,14,Ui.Muted);
            var picker=new OptionButton{Name=name,FitToLongestItem=false,ClipText=true,
                FocusMode=Control.FocusModeEnum.All,TooltipText=label};
            options.AddChild(picker);
            foreach(var entry in entries)picker.AddItem(entry);
            picker.GetPopup().MaxSize=new Vector2I(334,300);
            picker.Select(initial);
            return picker;
        }
        var place=Picker("Host building","WingHost",["Town Hall · shared",Sim.Rules.Buildings[plan.Host].Name+" · dedicated"],choice);
        var time=Picker("Installed design","WingEra",["Timeless",..Enumerable.Range(1,16).Select(i=>$"{i} · {AgeBook.Name(i)}")],era);
        var mode=Picker("Use of the rooms","WingUse",["Specialist facility","Public gallery","Closed for work","Historic rooms"],(int)use);
        Label Caption(Color color)
        {
            var line=Ui.Text(options,"",15,color);
            line.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            return line;
        }
        var title=Caption(Ui.Gold);
        var legend=Caption(Ui.Paper);
        var status=Caption(Ui.Muted);

        MeshInstance3D? wing=null;
        InstitutionDesign design=default;
        (B Kind,int Era)? current=null;
        Aabb hostBounds=default;
        Button zoom=null!,compare=null!,detail=null!;
        var control=Ui.Row(body,6);
        var turn=MenuButton(control,"Turn left",()=>{direction--;Pose();});
        MenuButton(control,"Turn right",()=>{direction++;Pose();});
        zoom=MenuButton(control,"Study wing",()=>{focus=!focus;Pose();});
        compare=MenuButton(control,"Civilian host",()=>{plain=!plain;focus=false;Pose();});
        detail=MenuButton(control,"Distant detail",()=>{reduced=!reduced;Build();});
        MenuButton(control,"Reset view",()=>{
            choice=host?.Kind==B.TownHall?0:1;era=initialEra;use=initialUse;
            place.Select(choice);time.Select(era);mode.Select((int)use);
            direction=0;focus=plain=reduced=false;Build();
        });
        var footer=Ui.Row(body,8);
        MenuButton(footer,"Back to institution",ShowSeatProjects);
        Ui.Space(footer);
        if(host!=null)MenuButton(footer,"Locate host",()=>{CloseOverlay();FocusSite(host.Id);});
        MenuButton(footer,"Continue campaign",CloseOverlay);
        place.ItemSelected+=index=>{choice=(int)index;Build();};
        time.ItemSelected+=index=>{era=(int)index;Build();};
        mode.ItemSelected+=index=>{use=(InstitutionUse)index;Build();};

        void Build()
        {
            var kind=choice==0?B.TownHall:plan.Host;
            var style=host?.Kind==kind?host.Architecture??nation.Profile!.Architecture:nation.Profile!.Architecture;
            design=new(plan,kind,era,style,banner,use);
            if(current!=(kind,era))
            {
                Ui.Clear(hostNode);
                var model=Art.BuildingModel(kind,banner,_view.Nations.Flag(0),host?.Kind==kind?host.Level:1,style,era:era);
                hostNode.AddChild(model);
                float side=Sim.Rules.Buildings[kind].Radius*1.86f;
                Art.Box(hostNode,new(side,.206f,side),new(0,-.11f,0),new("#48675c"));
                Art.Box(hostNode,new(side-.18f,.335f,side-.18f),new(0,-.339f,0),new("#304042"));
                hostBounds=new Aabb(new(-side/2,-.52f,-side/2),new(side,.52f,side));
                foreach(var mesh in model.GetChildren().OfType<MeshInstance3D>())
                    hostBounds=hostBounds.Merge(mesh.Transform*mesh.GetAabb());
                current=(kind,era);
            }
            Ui.Clear(addition);
            wing=InstitutionMesh.Model(design,reduced);
            addition.AddChild(wing);
            Pose();
        }

        void Pose()
        {
            if(wing==null)return;
            zoom.Disabled=plain;
            zoom.Text=focus?"Whole building":"Study wing";
            compare.Text=plain?"Show conversion":"Civilian host";
            detail.Disabled=plain;
            detail.Text=reduced?"Close detail":"Distant detail";
            mode.Disabled=plain;
            addition.Visible=!plain;
            hostNode.Visible=!focus;
            var bounds=focus?wing.GetAabb():plain?hostBounds:hostBounds.Merge(wing.GetAabb());
            var target=bounds.Position+bounds.Size*.5f;
            float angle=(direction%8)*Mathf.Pi/4-.43f+design.Anchor.Yaw;
            var eye=new Vector3(Mathf.Sin(angle),focus?.36f:.53f,Mathf.Cos(angle)).Normalized();
            camera.Position=target+eye*31;
            camera.LookAt(target,Vector3.Up);
            // Project all eight actual corners, including flags, into camera
            // space. Fit both dimensions on wide and narrow layouts.
            var box=camera.Transform.AffineInverse()*bounds;
            float ratio=Math.Max(.4f,viewport.Size.X/(float)Math.Max(1,viewport.Size.Y));
            camera.Size=Math.Max(2,Math.Max(box.Size.Y,box.Size.X/ratio)*1.07f);
            title.Text=plain?"Civilian use":$"{design.Roof}   ·   {design.Period}";
            legend.Text=plain?"The original workplace remains when rooms are released.":reduced?
                "At a distance the roofline identifies the institution. Select close detail for the register seal and specialist reliefs.":use switch
            {
                InstitutionUse.Specialist=>"The charter seal marks the specialist rooms. The host keeps its own national flag and architectural style.",
                InstitutionUse.Gallery=>"The striped entrance canopy marks a gallery open to the public.",
                InstitutionUse.Closed=>"Closed shutters mark a conversion awaiting service or under repair.",
                _=>"A patinated plaque marks historic rooms retained after a change of government."
            };
            status.Text=(installed==design&&!plain?$"Installed at #{host!.Id}":"Preview only")+
                $"   ·   {Art.ThemeName(design.Style)}\nChanging the model here leaves the campaign untouched.";
            viewport.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
        }
        frame.Resized+=Pose;
        Build();
        turn.GrabFocus();
    }
}
