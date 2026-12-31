using Godot;
using R = Sovereign.View.InstitutionRoof;

namespace Sovereign.View;

internal sealed partial class InstitutionMesh
{
    private void CultureCrown()
    {
        float h=_top;
        bool detail=!_simple;
        Color teal=new Color("#448783").Lerp(_cloth,.22f), garden=new Color("#648b50"), fire=new("#cf7544");
        void Block(float x,float y,float z,float w,float tall,float d,Color tint,int material=0)
            =>Box(x,h+y,z,w,tall,d,tint,material);
        void Rod(float x,float y,float z,float x2,float y2,float z2,float width,Color tint)
            =>Beam(new(x,h+y,z),new(x2,h+y2,z2),width,tint);
        void Post(float x,float z,float tall,float width,Color tint)
            =>Block(x,tall/2,z,width,tall,width,tint);
        void Ring(float y,float r1,float r2,float tall,Color tint,float depth=1)
            =>Drum(0,h+y,0,r1,r2,tall,tint,12,0,depth);
        void Sail(float x,float y,float z,float dx,float dy,Color tint)
        {
            Vector3 a=new(x,h+y,z),b=new(x+dx,h+y,z),c=new(x,h+y+dy,z),centre=(a+b+c)/3+new Vector3(0,0,.139f);
            if(dx<0)(b,c)=(c,b);
            Face(a,centre,b,null,tint,0);Face(b,centre,c,null,tint,0);Face(c,centre,a,null,tint,0);
            Face(a,b,c,null,tint.Darkened(.17f),0);
        }
        void Lantern(float y)
        {
            Ring(y,.639f,.663f,.471f,_window);
            if(detail)
                for(int i=0;i<8;i++)
                {
                    float a=i*Mathf.Tau/8;
                    Block(Mathf.Sin(a)*.605f,y+.271f,Mathf.Cos(a)*.605f,.117f,.572f,.117f,_light);
                }
            Ring(y+.463f,.831f,.135f,.473f,_roof);
            Ring(y+.906f,.138f,.067f,.28f,_metal);
        }
        switch(_design.Roof)
        {
            case R.Arena:
                Ring(0,.883f,1.13f,.583f,_wall,.794f);
                Ring(.561f,1.146f,1.177f,.205f,_cloth,.799f);
                Ring(.735f,.885f,.885f,.061f,_inset,.724f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Post(sign*.822f,-.29f,1.368f,.099f,_frame);
                    Block(sign*.822f,1.283f,-.29f,.54f,.239f,.214f,_metal);
                    if(detail)Block(sign*.822f,1.283f,-.169f,.431f,.147f,.046f,_light);
                }
                break;
            case R.Pitch:
                Block(0,.236f,0,2.07f,.493f,1.82f,_wall,Ashlar);
                Block(0,.507f,0,2,.065f,1.69f,garden);
                for(int i=-1;i<=1;i+=2)
                {
                    float x=.925f*i;
                    for(int j=-1;j<=1;j+=2)Post(x,j*.423f,1.118f,.075f,_light);
                    Block(x,1.107f,0,.085f,.08f,.961f,_light);
                    if(detail)Block(0,.741f,i*.842f,1.627f,.282f,.135f,_cloth);
                }
                if(detail)
                {
                    Hoop(0,h+.563f,0,.25f,.25f,.04f,_light,false);
                    Block(0,.564f,0,.048f,.04f,1.41f,_light);
                }
                break;
            case R.Climbing:
                // The overhang and coloured holds are real faces.
                for(int i=0;i<3;i++)
                {
                    float x=-.632f+i*.632f;
                    float top=i==1?1.774f:i==0?1.178f:.827f;
                    var face=new Vector3(x,h+top*.5f,.075f);
                    Slab(face,new(.319f,0,0),new(0,top*.5f,.172f),new(0,-.16f,.407f),i==1?_wall:Art.Stone,3);
                    Block(x,.159f,0,.63f,.328f,.85f,_frame);
                    if(detail)
                        for(int j=0;j<4;j++)
                        {
                            float t=j/4f;
                            Block(x+(j%2==1?.15f:-.15f),.204f+t*(top-.28f),.39f+.358f*t,.17f,.125f,.193f,
                                (i+j)%3==1?fire:(i+j)%3==0?teal:_metal);
                        }
                }
                break;
            case R.Tournament:
                Block(0,.243f,0,1.429f,.494f,1.246f,_frame,Timber);
                Block(0,.935f,0,1.897f,1.052f,.624f,_inset);
                for(int s=-1;s<=1;s+=2)
                {
                    Block(s*.977f,.88f,.039f,.208f,1.37f,.773f,s==1?fire:teal);
                    if(detail)
                    {
                        Rod(s*.91f,.71f,.34f,s*.547f,1.215f,.34f,.082f,_light);
                        Block(s*.558f,.711f,.349f,.294f,.116f,.082f,_cloth);
                    }
                }
                Rod(0,.563f,.371f,.096f,.956f,.371f,.133f,_metal);
                Rod(.096f,.956f,.371f,-.123f,.943f,.371f,.121f,_metal);
                Rod(-.123f,.943f,.371f,.112f,1.345f,.371f,.11f,_metal);
                break;
            case R.Theatre:
                Block(0,.623f,-.17f,1.995f,1.254f,.66f,_inset);
                for(int side=-1;side<=1;side+=2)
                {
                    Rod(side*.522f,1.296f,.276f,side*.928f,.117f,.286f,.395f,_cloth);
                    if(detail)
                    {
                        Post(side*.944f,.341f,1.347f,.179f,_metal);
                        Block(side*.807f,.48f,.31f,.422f,.109f,.478f,_metal);
                    }
                }
                Gable(0,h+1.226f,0,2.26f,.49f,1.42f,_roof);
                break;
            case R.Broadcast:
                for(int s=-1;s<=1;s+=2)
                {
                    Rod(s*.61f,0,0,0,2.052f,0,.182f,_frame);
                    Block(s*.401f,.611f,0,.706f,.157f,.557f,_metal);
                }
                Block(0,1.088f,0,.811f,.156f,.522f,_cloth);
                if(detail)
                {
                    Rod(-.59f,.032f,.1f,.406f,.61f,.1f,.074f,_light);
                    Rod(.406f,.61f,.1f,-.278f,1.109f,.1f,.074f,_light);
                    Rod(-.278f,1.109f,.1f,.116f,1.58f,.1f,.074f,_light);
                }
                Drum(0,h+1.919f,0,.195f,.067f,.346f,fire,7);
                break;
            case R.Kitchen:
                // A copper kitchen hood, glazed ridge pots and front oven.
                Block(0,.263f,0,1.942f,.54f,1.661f,_wall,Ashlar);
                Ring(.5f,1.187f,.513f,.61f,fire,.86f);
                Ring(1.086f,.467f,.428f,.319f,_frame);
                Ring(1.374f,.62f,.21f,.282f,_metal);
                if(detail)
                {
                    Block(0,.186f,.862f,.848f,.376f,.119f,_inset);
                    Hoop(0,h+.195f,.941f,.461f,.28f,.073f,_metal,arc:Mathf.Pi);
                    Block(0,.106f,.954f,.528f,.123f,.074f,fire);
                    for(int i=-1;i<=1;i+=2)
                        Drum(i*.682f,h+.81f,-.36f,.14f,.199f,.583f,teal,7);
                }
                break;
            case R.Grotto:
                Ring(0,1.034f,.815f,.622f,_frame,.841f);
                Ring(.605f,.835f,.44f,.391f,_roof,.846f);
                Ring(.981f,.482f,.17f,.228f,_roof,.841f);
                for(int s=-1;s<=1;s+=2)
                    Rod(s*.16f,.472f,.81f,s*.693f,.617f,.618f,.135f,_metal);
                break;
            case R.Watch:
                Block(0,.36f,0,1.126f,.734f,1.14f,_frame);
                Block(0,.935f,0,1.928f,.47f,1.821f,_window);
                Block(0,1.226f,0,2.206f,.153f,1.99f,_metal);
                Ring(1.297f,1.03f,.338f,.493f,_roof,.88f);
                if(detail)for(int i=-2;i<=2;i++)Block(i*.433f,.954f,.93f,.09f,.529f,.125f,_frame);
                break;
            case R.Caravan:
                for(int sign=-1;sign<=1;sign+=2)
                {
                    float x=.499f*sign;
                    Post(x,0,1.591f,.118f,_frame);
                    Sail(x,.139f,.409f,-x*1.923f,1.326f,sign<0?_cloth:_light);
                    Rod(.954f*sign,.094f,0,x,1.441f,0,.118f,Art.Wood);
                }
                if(detail)Rod(-.493f,1.45f,0,.493f,1.45f,0,.094f,_metal);
                break;
            case R.Beacon:
                Ring(0,.774f,.472f,1.204f,_light);
                Ring(.456f,.688f,.604f,.278f,_cloth);
                Ring(1.071f,.824f,.844f,.175f,_metal);
                Lantern(1.212f);
                break;
            case R.Tribunal:
                Ring(0,.652f,1.187f,.517f,_frame,.63f);
                Ring(.473f,1.17f,1.171f,.119f,_metal,.651f);
                Post(-.117f,0,2.378f,.109f,_frame);
                Sail(-.187f,.817f,0,-.84f,1.151f,_cloth);
                Sail(-.054f,.757f,.018f,1.096f,1.446f,_light);
                if(detail)
                {
                    Rod(-1.066f,.606f,0,.995f,.606f,0,.088f,Art.Wood);
                    Rod(-.117f,.304f,.741f,-.117f,.942f,.741f,.085f,_metal);
                    Rod(-.117f,.304f,.741f,-.469f,.5f,.694f,.096f,_metal);
                    Rod(-.117f,.304f,.741f,.227f,.494f,.728f,.096f,_metal);
                    Block(-.117f,.747f,.745f,.51f,.061f,.077f,_metal);
                }
                break;
            case R.Conservatory:
                Ring(0,.938f,.948f,.298f,_wall);
                Ring(.261f,.884f,.681f,.757f,teal);
                Ring(1.002f,.692f,.091f,.453f,garden);
                if(detail)for(int i=0;i<7;i++)
                {
                    float a=i*Mathf.Tau/7;
                    Rod(Mathf.Sin(a)*.891f,.269f,Mathf.Cos(a)*.891f,Mathf.Sin(a)*.683f,1.027f,Mathf.Cos(a)*.683f,.086f,_light);
                    Rod(Mathf.Sin(a)*.683f,1.027f,Mathf.Cos(a)*.683f,0,1.465f,0,.067f,_light);
                }
                break;
            case R.Standard:
                for(int i=-1;i<=1;i++)
                {
                    float high=i==0?2.067f:1.495f,x=i*.604f-.259f;
                    Post(x,0,high,.084f,_frame);
                    Block(x+.29f,high-.392f,0,.565f,.672f,.079f,i==0?_cloth:fire);
                    if(detail)Block(x+.443f,high-.392f,.043f,.102f,.641f,.039f,_metal);
                }
                break;
            case R.Sun:
                Block(0,.183f,0,1.859f,.397f,1.35f,_light,Ashlar);
                Hoop(0,h+1.05f,0,.747f,.743f,.159f,_metal);
                if(detail)for(int i=0;i<9;i++)
                {
                    float a=i*Mathf.Pi*.125f;
                    Rod(.764f*Mathf.Cos(a),1.05f+.764f*Mathf.Sin(a),0,
                        1.067f*Mathf.Cos(a),1.05f+1.067f*Mathf.Sin(a),0,.083f,_metal);
                }
                break;
            case R.Prison:
                Block(0,.654f,0,1.787f,1.321f,1.465f,_frame,Ashlar);
                Block(0,1.326f,0,2.102f,.227f,1.651f,Art.Stone);
                for(int i=-2;i<=2;i++)Block(i*.331f,.666f,.747f,.148f,1.167f,.155f,Art.Stone);
                Block(0,.841f,.824f,1.302f,.125f,.135f,fire);
                break;
            case R.Crystal:
                for(int i=-1;i<=1;i++)
                {
                    float apex=i==0?2.175f:1.168f,x=i*.623f;
                    Drum(x,h,0,.234f,.426f,apex*.39f,i==0?teal:_cloth,5);
                    Drum(x,h+apex*.39f,0,.426f,0,apex*.61f,i==0?teal.Lightened(.24f):_cloth.Lightened(.22f),5);
                }
                break;
            case R.Planetarium:
                Ring(0,.639f,.326f,.477f,_frame);
                Ring(.437f,.245f,.708f,.673f,teal);
                Ring(1.078f,.708f,.167f,.717f,teal.Lightened(.18f));
                Hoop(0,h+1.093f,0,1.156f,.997f,.145f,_metal,false,.601f);
                if(detail)Hoop(0,h+1.093f,0,.901f,.862f,.069f,_light,false,-.86f);
                break;
            case R.Portrait:
                Ring(0,.827f,.687f,.333f,Art.Stone);
                Ring(.322f,.766f,.441f,.512f,_cloth);
                Ring(.783f,.33f,.433f,.461f,_wall);
                Ring(1.223f,.438f,.237f,.391f,_frame);
                if(detail)
                {
                    Block(0,1.073f,.434f,.123f,.172f,.143f,_light);
                    for(int i=-1;i<=1;i+=2)Block(i*.148f,1.142f,.386f,.094f,.057f,.056f,_inset);
                }
                break;
            case R.Network:
                for(int s=-1;s<=1;s+=2)
                {
                    float high=s<0?.734f:1.252f;
                    Rod(0,.102f,0,s*.827f,high,0,.126f,_metal);
                    Rod(s*.827f,high,0,-.172f,1.836f,0,.116f,_frame);
                    Drum(s*.827f,h+high-.219f,0,.28f,.259f,.466f,teal,7);
                }
                Block(-.174f,1.77f,0,.469f,.468f,.467f,_cloth);
                break;
            case R.Guild:
                Block(0,.263f,0,1.934f,.532f,1.458f,Art.Wood,Timber);
                Gable(0,h+.511f,0,2.229f,.877f,1.658f,_roof);
                for(int i=-1;i<=1;i+=2)
                {
                    Rod(i*.679f,.315f,.935f,-i*.473f,1.252f,.935f,.121f,_metal);
                    Block(-i*.501f,1.278f,.935f,.195f,.315f,.158f,_light);
                }
                break;
            case R.Dice:
                Block(0,.701f,0,1.421f,1.421f,1.421f,_light);
                for(int i=-1;i<=1;i+=2)
                {
                    for(int j=-1;j<=1;j+=2)Block(i*.406f,.702f+j*.406f,.727f,.218f,.218f,.081f,_inset);
                    Block(i*.412f,1.441f,i*.416f,.242f,.092f,.242f,_inset);
                    Block(i*.718f,.704f,0,.091f,.24f,.241f,_inset);
                }
                Block(0,.702f,.729f,.218f,.218f,.081f,_cloth);
                break;
            case R.City:
                for(int i=-1;i<=1;i++)
                {
                    float x=i*.63f,tall=i==0?2.238f:i<0?1.162f:1.605f;
                    Block(x,tall*.5f,0,.563f,tall,1.185f,_window,_modern?Glass:Ashlar);
                    Block(x,tall,0,.636f,.183f,1.254f,_light);
                    if(detail)for(float y=.21f;y<tall-.13f;y+=.326f)Block(x,y,0,.591f,.072f,1.21f,_metal);
                }
                Post(0,0,2.745f,.094f,_metal);
                break;
            default:throw new InvalidOperationException("Missing institutional roof.");
        }
    }
}
