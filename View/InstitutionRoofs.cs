using Godot;
using R = Sovereign.View.InstitutionRoof;

namespace Sovereign.View;

internal sealed partial class InstitutionMesh
{
    private void Crown()
    {
        float h=_top;
        bool detail=!_simple;
        bool glass=_modern&&_design.Use is InstitutionUse.Specialist or InstitutionUse.Gallery;
        int panes=glass?Glass:0;
        Color bronze=_metal.Darkened(.30f);
        void Block(float x,float y,float z,float w,float tall,float d,Color tint,int material=0)
            =>Box(x,h+y,z,w,tall,d,tint,material);
        void Rod(float x,float y,float z,float x2,float y2,float z2,float width,Color tint)
            =>Beam(new(x,h+y,z),new(x2,h+y2,z2),width,tint);
        void Post(float x,float z,float tall,float width,Color tint)
            =>Block(x,tall/2,z,width,tall,width,tint);
        void DrumAt(float y,float r1,float r2,float tall,Color tint,int finish=0)
            =>Drum(0,h+y,0,r1,r2,tall,tint,10,finish);
        void Spire(float x,float y,float z,float r,float tall,Color tint)
            =>Drum(x,h+y,z,r,0,tall,tint,7,Tile);
        void Pair(float wide,float y,float z,float w,float tall,float d,Color tint)
        {
            Block(-wide,y,z,w,tall,d,tint);
            Block(wide,y,z,w,tall,d,tint);
        }
        void Windows(float r,float y,float tall,int count)
        {
            if(!detail)return;
            for(int i=0;i<count;i++)
            {
                float a=(i+.5f)*Mathf.Tau/count;
                Block(Mathf.Sin(a)*r,y,Mathf.Cos(a)*r,.109f,tall,.109f,_light);
            }
        }
        void Dome(float y,float r,float height,Color tile)
        {
            int bands=detail?4:2;
            for(int i=0;i<bands;i++)
            {
                float a=Mathf.Pi*.5f*i/bands,b=Mathf.Pi*.5f*(i+1)/bands;
                DrumAt(y+Mathf.Sin(a)*height,Mathf.Cos(a)*r,i==bands-1?0:Mathf.Cos(b)*r,
                    (Mathf.Sin(b)-Mathf.Sin(a))*height,i==0?tile.Darkened(.15f):tile,Tile);
            }
        }
        void Pennant(float x,float y,float z,float height)
        {
            Block(x,y+height/2,z,.077f,height,.077f,_frame);
            Block(x+.305f,y+height-.178f,z,.58f,.318f,.079f,_cloth);
            if(detail)Block(x+.62f,y+height-.14f,z,.11f,.23f,.082f,_metal);
        }
        void Shield(float x,float y,float z,float r,Color tint)
        {
            // A vertical boss on the front of a drum, gable or standard.
            int sides=detail?10:6;
            Vector3 p=new(x,h+y,z+.077f);
            Vector3 A(int i)
            {
                float a=i*Mathf.Tau/sides;
                return new(x+Mathf.Cos(a)*r,h+y+Mathf.Sin(a)*r,z);
            }
            for(int i=0;i<sides;i++)
            {
                var a=A(i);var b=A(i+1);
                Face(p,b,a,null,tint,0);
                Face(new(x,h+y,z-.08f),a,b,null,bronze,0);
            }
        }

        switch(_design.Roof)
        {
            case R.Palace:
                DrumAt(0,.915f,.86f,.44f,_window,panes);
                Windows(.854f,.27f,.51f,10);
                DrumAt(.43f,1.02f,1.01f,.12f,_metal);
                Dome(.55f,.89f,.75f,_roof);
                if(detail)
                    for(int i=0;i<8;i++)
                    {
                        float angle=i*Mathf.Tau/8;
                        float x=.83f*Mathf.Sin(angle),z=.83f*Mathf.Cos(angle);
                        Rod(x,.59f,z,x*.83f,.99f,z*.83f,.068f,_metal);
                        Rod(x*.83f,.99f,z*.83f,0,1.31f,0,.058f,_metal);
                    }
                Spire(0,1.25f,0,.207f,.62f,_metal);
                break;
            case R.Forum:
                Block(0,.356f,-.11f,1.82f,.712f,1.19f,_light,Ashlar);
                for(int i=0;i<(detail?5:3);i++)
                {
                    float x=-.86f+i*(detail?.43f:.86f);
                    Post(x,.76f,.84f,.135f,_light);
                    if(detail)Block(x,.70f,.76f,.238f,.128f,.24f,_metal);
                }
                Block(0,.798f,0,2.24f,.145f,1.898f,_light);
                Gable(0,h+.863f,0,2.26f,.58f,1.94f,_roof);
                if(detail)Shield(0,1.09f,.984f,.151f,_metal);
                break;
            case R.Registry:
                Block(0,.48f,0,1.24f,.96f,1.41f,_wall,Ashlar);
                Pair(.679f,.62f,0,.266f,1.24f,1.52f,_frame);
                if(detail)
                    for(int i=0;i<3;i++)Block(0,.235f+.245f*i,.729f,.97f,.102f,.099f,_window);
                Block(0,1.08f,0,1.69f,.24f,1.63f,_metal);
                Block(0,1.32f,0,.95f,.29f,1.07f,_wall,Ashlar);
                Block(0,1.503f,0,.68f,.116f,.78f,_cloth);
                break;
            case R.Kiln:
                DrumAt(0,.981f,.66f,.61f,_wall,Ashlar);
                DrumAt(.60f,.718f,.531f,.268f,_frame);
                DrumAt(.856f,.397f,.338f,.786f,_roof,Ashlar);
                DrumAt(1.59f,.411f,.411f,.174f,_metal);
                if(detail)DrumAt(1.75f,.298f,.295f,.045f,_inset);
                break;
            case R.Lodge:
                Block(0,.23f,0,1.74f,.46f,1.36f,_frame,Timber);
                Gable(0,h+.45f,0,2.21f,1.051f,1.73f,_roof);
                for(int i=-1;i<=1;i+=2)
                {
                    Rod(i*.87f,.55f,.92f,-i*.35f,1.77f,.92f,.118f,_light);
                    if(detail)Post(i*.83f,.91f,.59f,.19f,Art.Wood);
                }
                break;
            case R.Keep:
                Pair(.639f,.583f,0,.696f,1.16f,1.39f,Art.Stone);
                Pair(.639f,1.148f,0,.802f,.206f,1.52f,_light);
                Block(0,.388f,0,.682f,.795f,1.132f,_wall,Ashlar);
                for(int i=0;i<2;i++)Pair(.365f+i*.54f,1.34f,.005f,.213f,.272f,1.487f,Art.Stone);
                if(detail)Pair(.639f,.783f,.708f,.14f,.448f,.061f,_inset);
                Pennant(-.618f,1.244f,.06f,.978f);
                break;
            case R.Sanctuary:
                DrumAt(0,.906f,.713f,.517f,_wall,Ashlar);
                DrumAt(.50f,.982f,.427f,.51f,_roof,Tile);
                DrumAt(1,.357f,.344f,.394f,_window,panes);
                Windows(.343f,1.196f,.394f,6);
                Spire(0,1.349f,0,.536f,.969f,_metal);
                if(detail)Hoop(0,h+1.97f,0,.273f,.265f,.053f,_metal);
                break;
            case R.Armoury:
                Block(0,.364f,0,1.91f,.733f,1.656f,_frame,Ashlar);
                Block(0,.741f,0,2.09f,.209f,1.77f,_wall);
                for(int i=-1;i<=1;i++)
                {
                    Block(i*.735f,.965f,0,.373f,.337f,1.753f,_wall,Ashlar);
                    if(detail)Block(i*.641f,.382f,.829f,.451f,.154f,.076f,_inset);
                }
                Shield(0,.678f,.939f,.303f,_metal);
                if(detail)
                {
                    Rod(-.604f,.78f,0,.399f,1.901f,0,.101f,_metal);
                    Rod(.604f,.78f,0,-.399f,1.901f,0,.101f,_metal);
                }
                break;
            case R.Exchange:
                for(int i=-1;i<=1;i++)
                {
                    float x=.658f*i,y=i==0?.86f:.462f;
                    Post(x,0,y,.649f,_wall);
                    if(detail)Block(x,y*.5f,.336f,.401f,y*.74f,.071f,_window,panes);
                    Gable(x,h+y,0,.76f,i==0?.749f:.526f,1.74f,i==0?_cloth:_roof);
                }
                break;
            case R.Mint:
                DrumAt(0,.797f,.79f,.68f,_frame);
                Windows(.809f,.415f,.83f,8);
                DrumAt(.679f,.991f,.894f,.218f,_metal);
                DrumAt(.889f,.803f,.509f,.194f,bronze);
                Shield(0,1.43f,.27f,.575f,_metal);
                if(detail)
                {
                    Hoop(0,h+1.43f,.322f,.452f,.452f,.068f,bronze);
                    Block(0,1.43f,.36f,.179f,.531f,.069f,_light);
                }
                break;
            case R.Observatory:
                DrumAt(0,1,.992f,.333f,_wall,Ashlar);
                Dome(.308f,1.002f,1.015f,_frame);
                Rod(-.446f,.716f,-.499f,.531f,1.915f,.582f,.335f,bronze);
                Rod(.511f,1.905f,.581f,.645f,2.095f,.75f,.495f,_metal);
                if(detail)
                {
                    Rod(.642f,2.09f,.745f,.693f,2.151f,.804f,.368f,_window);
                    Hoop(0,h+.78f,.021f,.91f,.817f,.087f,_metal,false,.6f);
                }
                break;
            case R.College:
                Pair(.738f,.303f,0,.51f,.636f,1.21f,_wall);
                Gable(-.711f,h+.586f,0,.76f,.421f,1.438f,_roof);
                Gable(.711f,h+.586f,0,.76f,.421f,1.438f,_roof);
                Block(0,.648f,0,.92f,1.321f,1.372f,_light,Ashlar);
                Spire(0,1.301f,0,.77f,.743f,_roof);
                Shield(0,.85f,.698f,.358f,_metal);
                if(detail)
                {
                    Rod(0,.85f,.799f,0,1.116f,.799f,.06f,_frame);
                    Rod(0,.85f,.801f,.181f,.769f,.801f,.06f,_frame);
                }
                break;
            case R.Hospice:
                Block(0,.269f,0,1.85f,.56f,1.477f,_light,Ashlar);
                Block(0,.55f,0,2.052f,.167f,1.699f,_roof);
                Block(0,1.022f,0,.439f,1.495f,.455f,_cloth);
                Block(0,1.239f,0,1.334f,.431f,.43f,_cloth);
                if(detail)Pair(.55f,.26f,.761f,.7f,.308f,.062f,_window);
                break;
            case R.Silo:
                for(int i=-1;i<=1;i++)
                {
                    float x=i*.66f;
                    float tall=i==0?1.28f:.856f;
                    Drum(x,h,0,.353f,.353f,tall,_wall,8,Timber);
                    if(detail)Drum(x,h+tall-.172f,0,.385f,.385f,.108f,bronze);
                    Spire(x,tall,0,.455f,.584f,_roof);
                }
                break;
            case R.Foundry:
                for(int i=-1;i<=1;i++)
                {
                    float x=i*.631f;
                    Block(x,.334f,0,.635f,.668f,1.484f,_wall,Ashlar);
                    Rod(x-.321f,.653f,.73f,x+.33f,.995f,.73f,.161f,_roof);
                    if(detail)Block(x,.536f,.765f,.442f,.168f,.071f,_window,panes);
                }
                Drum(-.443f,h+.57f,-.385f,.387f,.25f,1.378f,_frame,8,Ashlar);
                Drum(-.443f,h+1.82f,-.385f,.305f,.305f,.238f,_metal);
                break;
            case R.Dispatch:
                Block(0,.506f,0,1.873f,1.021f,1.336f,_window,panes);
                Pair(.91f,.566f,.01f,.139f,1.144f,1.423f,_light);
                Block(0,1.125f,0,2.173f,.219f,1.756f,_roof);
                Post(-.542f,-.2f,2.074f,.118f,_frame);
                Rod(-.54f,1.53f,-.2f,.491f,1.986f,-.2f,.204f,_cloth);
                if(detail)for(int j=0;j<3;j++)Block((j-1)*.45f,.487f,.709f,.063f,.895f,.092f,_light);
                break;
            default:CultureCrown();break;
        }
    }
}
