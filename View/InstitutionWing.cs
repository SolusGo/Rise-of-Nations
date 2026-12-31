using Godot;
using Sovereign.Core;
using B = Sovereign.Core.BuildingKind;

namespace Sovereign.View;

internal sealed partial class InstitutionMesh
{
    // The lower chamber is shaped by its trade. The upper silhouette is
    // shaped by its government. This keeps chambers recognisable after a move
    // between the shared hall and a purpose-built workshop.
    private void Wing()
    {
        var type=_design.Facility.Host;
        bool warehouse=type is B.Dock or B.Shipyard or B.Farm or B.Pasture or B.Windmill or B.LumberCamp;
        bool machinery=type is B.PowerStation or B.Foundry or B.TextileMill or B.Toolworks or B.IronMine or B.Quarry or B.FreightStation;
        bool defence=type is B.Watchtower or B.Barracks;
        bool learning=type is B.School or B.University or B.ResearchInstitute;
        bool publicUse=_design.Use==InstitutionUse.Gallery;
        bool shuttered=_design.Use is InstitutionUse.Closed or InstitutionUse.Historic;
        Color baseTint=warehouse?_wall.Lerp(Art.Wood,.45f):defence?_wall.Lerp(Art.Stone,.54f):_wall;
        int finish=_ancient||warehouse?Timber:Ashlar;

        float crown=_top;
        Box(0,.116f,0,2.04f,.32f,1.89f,Art.Stone.Darkened(.12f),Ashlar);
        Box(0,crown*.5f,0,1.79f,crown-.16f,Front*2,baseTint,finish);
        Box(0,crown-.104f,0,2.19f,.21f,2.06f,_frame,Timber);
        if(_simple)
        {
            Box(0,crown-.6f,.87f,1.42f,.65f,.12f,_cloth);
            if(publicUse)Box(0,crown*.52f,1.04f,2.11f,.15f,.61f,_cloth);
            if(shuttered)Beam(new(-.57f,crown-.89f,.95f),new(.57f,crown-.3f,.95f),.15f,_light);
            return;
        }

        float foot=.28f;
        // Below the escutcheon, upper storeys change material with the
        // installed Age. No electric glazing on timber or shuttered wings.
        int storeys=Math.Clamp((int)((crown-1.05f)/1.27f),1,7);
        float lintel=crown-1.01f;
        float pitch=(lintel-foot)/storeys;
        int windowMaterial=!shuttered&&_modern?Glass:0;
        Color post=_ancient||warehouse?Art.Wood:machinery?_frame:_light;
        for(int sign=-1;sign<=1;sign+=2)
        {
            float side=sign*.844f;
            Box(side,(crown-.17f)*.5f,.812f,.144f,crown-.17f,.28f,post,finish);
            Box(side,.41f,.816f,.24f,.29f,.34f,Art.Stone,Ashlar);
            Box(side,crown-.265f,.81f,.23f,.19f,.35f,_metal);
            if(_design.Era>=14)
                Beam(new(side,.38f,.86f),new(sign*.67f,crown-.2f,.94f),.091f,_light);
            for(int row=0;row<storeys;row++)
            {
                float floor=foot+row*pitch;
                Box(sign*.905f,floor+pitch*.53f,.11f,.052f,pitch*.64f,1.06f,_window,windowMaterial);
                Box(sign*.941f,floor+pitch*.53f,.21f,.051f,pitch*.68f,.112f,post,finish);
                Box(sign*.931f,floor+.026f,.02f,.101f,.096f,1.66f,_frame);
            }
        }
        for(int row=0;row<storeys;row++)
        {
            float floor=foot+row*pitch,mid=floor+pitch*.50f;
            Box(0,mid,.873f,1.38f,pitch*.81f,.055f,_window,windowMaterial);
            Box(0,floor+.036f,.937f,1.63f,.09f,.18f,_frame);
            if(defence)
            {
                Box(0,mid,.921f,1.4f,pitch*.84f,.046f,Art.Stone,Ashlar);
                for(int i=-1;i<=1;i++)Box(.39f*i,mid,.957f,.125f,pitch*.52f,.061f,_inset);
            }
            else if(warehouse||machinery)
            {
                Beam(new(-.67f,floor+.08f,.93f),new(.67f,floor+pitch-.08f,.93f),.095f,post,Timber);
                Beam(new(.67f,floor+.08f,.94f),new(-.67f,floor+pitch-.08f,.94f),.091f,post,Timber);
                if(_design.Dedicated&&row==0)
                    for(int i=0;i<2;i++)Box(.41f-i*.51f,.525f,1.016f,.47f,.47f,.44f,i==0?Art.Wood:_cloth,Timber);
            }
            else if(_modern||_ancient||learning)
            {
                int panes=_ancient?2:learning?4:3;
                for(int i=1;i<panes;i++)Box((i/(float)panes-.5f)*1.37f,mid,.926f,.069f,pitch*.85f,.088f,post,Timber);
                if(learning)Box(0,mid+pitch*.13f,.94f,1.4f,.063f,.068f,_metal);
            }
            else
            {
                Hoop(0,mid,.94f,.677f,pitch*.395f,.102f,post,arc:Mathf.Pi);
                for(int i=-1;i<=1;i++)Box(i*.668f,floor+pitch*.266f,.94f,.102f,pitch*.472f,.117f,post,Ashlar);
            }
            if(shuttered)
            {
                Box(0,mid,.985f,1.43f,pitch*.86f,.055f,_frame,Timber);
                Beam(new(-.64f,floor+.12f,1.025f),new(.64f,floor+pitch-.1f,1.025f),.11f,Art.Wood);
            }
        }
        // Roofline frieze and backing for the exact device from the register.
        Box(0,crown-.57f,.9f,1.58f,.81f,.11f,_cloth,Timber);
        Box(0,lintel,.925f,1.97f,.105f,.19f,_metal);
        Box(0,crown-.55f,.965f,.824f,.824f,.09f,_metal);
        Box(0,crown-.55f,1.01f,.773f,.773f,.017f,_inset);
        for(int sign=-1;sign<=1;sign+=2)
        {
            Relief(.625f*sign,crown-.55f);
        }
        if(_design.Use==InstitutionUse.Historic)
        {
            Box(0,.92f,1.064f,.94f,.68f,.075f,_metal);
            for(int i=0;i<3;i++)Box(0,.78f+i*.14f,1.11f,.44f+i*.09f,.045f,.031f,_frame);
        }
        else if(publicUse||!shuttered&&type==B.Marketplace)
        {
            int stripes=publicUse?7:5;
            float width=publicUse?2.12f:1.59f;
            float y=Math.Min(lintel-.1f,1.73f);
            for(int i=0;i<stripes;i++)
            {
                float x=(i+.5f)*width/stripes-width/2;
                var cloth=!publicUse||i%2==0?_cloth:_light;
                Slab(new(x,y,1.178f),new(width/(2*stripes),0,0),new(0,.043f,.02f),new(0,-.13f,.278f),cloth,0);
                Box(x,y-.167f,1.446f,width/stripes,.134f,.044f,cloth);
            }
            if(publicUse)
            {
                for(int sign=-1;sign<=1;sign+=2)
                    Box(sign*.93f,(y-.1f)*.5f,1.351f,.088f,y-.1f,.088f,_frame,Timber);
                Box(0,.10f,1.19f,2.056f,.172f,.6f,_light,Ashlar);
            }
        }
        if(_design.Era is 9 or 10)
            for(int sign=-1;sign<=1;sign+=2)
                Box(sign*.99f,crown-.389f,0,.137f,.413f,1.86f,Art.Stone);
        if(_design.Era>=14)
            for(int i=0;i<_design.Era-13;i++)Box(0,crown-.16f+.076f*i,0,2.27f,.037f,2.11f,i==1?_metal:_light);
    }

    // Paired low reliefs describe the institution's specialist work. Each
    // relief sits within the frieze, clear of the register's centred device.
    private void Relief(float x,float y)
    {
        const float z=.999f;
        switch(_design.Facility.Effect)
        {
            case NationEffect.Research:
            case NationEffect.Scouting:
                // Survey compass.
                Beam(new(x-.138f,y-.211f,z),new(x,y+.18f,z),.066f,_light);
                Beam(new(x+.138f,y-.211f,z),new(x,y+.18f,z),.066f,_light);
                Box(x,y+.194f,z,.124f,.124f,.119f,_metal);
                break;
            case NationEffect.Trade:
            case NationEffect.Storage:
            case NationEffect.Upkeep:
                for(int i=0;i<3;i++)Box(x,y+.127f*i-.13f,z,.21f+.031f*(2-i),.086f,.071f,_metal);
                break;
            case NationEffect.Food:
            case NationEffect.Harvest:
            case NationEffect.FarmBuilding:
            case NationEffect.Growth:
            case NationEffect.Foraging:
                Box(x,y,z,.069f,.441f,.069f,_metal);
                for(int side=-1;side<=1;side+=2)
                    Beam(new(x,y-.092f,z),new(x+.147f*side,y+.113f,z),.067f,_light);
                break;
            case NationEffect.Sailing:
            case NationEffect.Hauling:
            case NationEffect.Shipbuilding:
            case NationEffect.Roadworks:
                for(int row=0;row<2;row++)
                    for(int side=-1;side<=1;side+=2)
                        Beam(new(x,y+.221f*row,z),new(x+.135f*side,y-.16f+.221f*row,z),.067f,_metal);
                break;
            case NationEffect.Training:
            case NationEffect.Infantry:
            case NationEffect.Archery:
            case NationEffect.Fortification:
            case NationEffect.March:
                Beam(new(x-.12f,y-.254f,z),new(x+.12f,y+.254f,z),.065f,_light);
                Beam(new(x+.12f,y-.254f,z),new(x-.12f,y+.254f,z),.065f,_metal);
                break;
            case NationEffect.Happiness:
            case NationEffect.Recovery:
                Box(x,y,z,.091f,.419f,.077f,_metal);
                Box(x,y+.006f,z,.28f,.099f,.084f,_metal);
                break;
            case NationEffect.Repairs:
            case NationEffect.Industry:
            case NationEffect.Materials:
            case NationEffect.Construction:
                Box(x,y,z,.071f,.427f,.079f,_light);
                Box(x,y+.171f,z,.272f,.135f,.124f,_metal);
                break;
            default:
                Box(x,y,z,.142f,.478f,.078f,_light);
                Box(x,y-.15f,z+.039f,.213f,.113f,.097f,_metal);
                break;
        }
    }
}
