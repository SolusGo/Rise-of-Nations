using Godot;
using Sovereign.Core;

namespace Sovereign.View;
internal static partial class Art
{
    // Mesh keys include the installed design, never the owner's current knowledge.
    private static bool PeriodArchitecture(BuildingParts m,BuildingKind kind,int age,ArchitectureTheme style,Color colour,Color stone,Color tile,Texture2D flag)
    {
        var clay=new Color("#c39267").Lerp(stone,.28f);
        var straw=new Color("#bb915c").Lerp(tile,.25f);
        var brass=new Color("#e2b06c");
        var glass=new Color("#437283").Lerp(colour,.19f);
        var edge=stone.Lightened(.25f);
        bool seat=kind==BuildingKind.TownHall;
        if(kind is BuildingKind.House or BuildingKind.TownHall&&age<=3)
        {
            float r=seat?2.78f:1.56f;
            Cone(m,r+.29f,r+.1f,.27f,new(0,.13f,0),Stone);
            Cone(m,r,r*.95f,r*.74f,new(0,r*.39f,0),age==1?Wood:clay);
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.Tau/16;
                AppointPost(a);
            }
            void AppointPost(float a)=>Box(m,new(.11f,.8f*r,.11f),new(MathF.Sin(a)*r,.4f*r,MathF.Cos(a)*r),Wood.Darkened(.28f),a);
            Roundhouse(m,r,age,seat,colour,straw);
            Cone(m,r*.23f,0,r*.25f,new(0,r*1.64f,0),age==3?brass:tile);
            Box(m,new(.64f*r,.72f*r,.22f),new(0,.38f*r,r),Dark);
            Box(m,new(.8f*r,.11f,.61f),new(0,.76f*r,r+.2f),colour);
            if(age>=2)for(int s=-1;s<=1;s+=2)
                Cone(m,.31f,.19f,.78f,new(s*r*.65f,.39f,r*.89f),clay);
            if(seat)
            {
                // Flag() supplies only the upper pole. A lashed post supports
                // it outside the circular wall and clear of the entrance.
                Cone(m,.135f,.078f,5.66f,new(2.88f,2.83f,1.13f),Wood);
                Cone(m,.28f,.184f,.48f,new(2.88f,.24f,1.13f),Stone);
                Cone(m,.101f,.101f,.16f,new(2.88f,5.56f,1.13f),straw);
                Flag(m,flag,new(2.88f,5.6f,1.13f));
                for(int i=0;i<8;i++)Box(m,new(.45f,.26f,.26f),new(-1.4f+MathF.Sin(i*.785f)*.68f,.21f,3.08f+MathF.Cos(i*.785f)*.68f),Stone,i*.785f);
                Cone(m,.49f,.42f,.14f,new(-1.4f,.24f,3.08f),new("#4d3024"));
                if(age==3)for(int i=0;i<4;i++)
                    Box(m,new(.2f,2.53f,.18f),new(1.6f+i*.7f,1.27f,-2.65f),brass);
            }
            return true;
        }
        if(kind is BuildingKind.House or BuildingKind.TownHall&&age>=9)
        {
            float w=seat?7.1f:3.25f,z=seat?4.95f:2.74f;
            int floors=age-7+(seat?1:0);
            var wall=age<=10?new Color("#9b5942"):age<=12?stone:glass;
            Box(m,new(w+.35f,.36f,z+.38f),new(0,.18f,0),Stone);
            for(int i=0;i<floors;i++)
            {
                float y=i*1.1f+.39f;
                float width=w*((age>=14&&i>floors/2)?.74f:1);
                Box(m,new(width,1.14f,z),new(0,y+.5f,0),wall);
                Box(m,new(width+.22f,.13f,z+.21f),new(0,y+1.06f,0),i%3==0?colour:edge);
                foreach(int s in new[]{-1,1})
                {
                    var strip = new Vector3(0, y + .57f, s * (z * .5f + .04f));
                    Glaze(m,new(width-.46f,.57f,.06f),strip,age>=13?glass.Lightened(.17f):Dark);
                    // Set the glow inside the actual mullions, clear of the canopy.
                    if (s > 0 && (i == 1 || i == floors - 1 && floors > 3))
                    {
                        float bay = width / (seat ? 7 : 4);
                        float x = bay * (seat ? 2 : .5f);
                        for (int side = -1; side <= 1; side += 2)
                            m.Pane(strip + new Vector3(side * x, 0, .03f), bay - .16f, .54f);
                    }
                    Glaze(m,new(.08f,.54f,z-.57f),new(s*(width*.5f+.04f),y+.59f,0),glass);
                    for(int j=1;j<(seat?7:4);j++)Box(m,new(.12f,.78f,.13f),new(width*(j/(seat?7f:4f)-.5f),y+.57f,s*(z*.5f+.04f)),edge);
                }
            }
            float h=floors*1.1f+.43f;
            CityFront(m,age,seat,w,z,h,edge,colour);
            if(age==9)Roof(m,w+.24f,z+.18f,1,new(0,h,0),tile);
            if(age is 9 or 10)Box(m,new(.44f,2.2f,.43f),new(-w*.32f,h+.9f,-.71f),wall);
            if(age is 11 or 12 or 13)Box(m,new(w*.59f,.78f,z*.48f),new(-.19f,h+.39f,0),colour);
            if(age>=14)
            {
                Cone(m,1.25f,.39f,1.57f,new(0,h+.81f,0),edge);
                for(int i=0;i<age-13;i++)Cone(m,1.41f,1.41f,.12f,new(0,h+i*.51f+.25f,0),i==1?brass:colour);
            }
            if(seat)
            {
                Cone(m,.144f,.079f,4.3f,new(1.25f,h+2.05f,.48f),edge);
                Cone(m,.351f,.197f,.61f,new(1.25f,h+.274f,.48f),tile);
                Cone(m,.129f,.129f,.12f,new(1.25f,h+4.16f,.48f),brass);
                Flag(m,flag,new(1.25f,h+4.2f,.48f));
                Box(m,new(3.9f,.25f,1.64f),new(0,1.94f,z*.5f+.5f),tile);
                for(int i=-2;i<=2;i++)if(i!=0)Box(m,new(.19f,2,.19f),new(i*.84f,1,z*.5f+.96f),edge);
            }
            return true;
        }
        if(seat&&age is >=4 and <=8)
        {
            if(age is 4 or 6)
                foreach(int s in new[]{-1,1})
                {
                    float h=age==6?6:4.5f;
                    Cone(m,1.02f,.94f,h,new(s*3.5f,h*.5f,2),Stone);
                    Cone(m,1.29f,0,2.39f,new(s*3.5f,h+1.17f,2),tile);
                }
            else
            {
                for(int i=-3;i<=3;i++)if(i!=0)Cone(m,.21f,.18f,3.15f,new(i,1.62f,3.3f),edge);
                Box(m,new(7.1f,.37f,1.32f),new(0,3.29f,3.09f),edge);
                if(age>=7)Cone(m,1.33f,.62f,1.86f,new(0,5.65f,0),age==8?brass:tile);
            }
            return false;
        }
        if(kind==BuildingKind.Wall&&age<=3)
        {
            for(int i=-1;i<=1;i++)Cone(m,.27f,.07f,2.7f,new(.41f*i,1.25f,0),Wood);
            Box(m,new(1.34f,.17f,.14f),new(0,1.51f,.22f),colour);return true;
        }
        if(kind<=BuildingKind.PowerStation || kind==BuildingKind.TreeFarm)return false;
        if(kind is BuildingKind.HuntingCamp or BuildingKind.GatheringCamp or BuildingKind.EldersCircle)
        {
            for(int j=0;j<8;j++)
            {
                float a=j*Mathf.Tau/8;
                Box(m,new(.8f,.52f,.52f),new(MathF.Sin(a)*1.55f,.27f,MathF.Cos(a)*1.55f),kind==BuildingKind.EldersCircle?Stone:Wood,a);
            }
            if(kind!=BuildingKind.EldersCircle)Roof(m,3.6f,2.5f,1.65f,new(0,.33f,-.4f),kind==BuildingKind.HuntingCamp?clay:straw);
            else Cone(m,.57f,.07f,1.21f,new(0,.65f,0),new("#eb9547"));
            Flag(m,flag,new(-1.51f,3.32f,0));return true;
        }
        if(kind==BuildingKind.Airfield)
        {
            var concrete=new Color("8d928e");
            Box(m,new(5.9f,.14f,5.42f),new(0,.07f,0),concrete);
            Box(m,new(6.1f,.12f,1.74f),new(0,.19f,1.83f),new("34424c"));
            for(int j=-4;j<=4;j++)
                Box(m,new(.36f,.035f,.09f),new(j*.66f,.27f,1.84f),edge);
            foreach(int side in new[]{-1,1})
                for(int i=-2;i<=2;i++)
                    Box(m,new(.18f,.09f,.08f),new(i*1.32f,.27f,1.82f+.82f*side),brass);
            Box(m,new(3.8f,1.35f,2.88f),new(-.8f,.8f,-.77f),glass);
            Box(m,new(3.88f,.18f,3.08f),new(-.8f,1.5f,-.77f),edge);
            for(int j=0;j<7;j++)
                Box(m,new(.42f,.22f,3),new(-2.27f+j*.49f,1.66f,-.77f),j%2==0?concrete:glass);
            Box(m,new(2.91f,1.02f,.12f),new(-.76f,.66f,.68f),Dark);
            Box(m,new(3.72f,.23f,.18f),new(-.8f,1.31f,.67f),colour);
            Cone(m,.54f,.43f,2.92f,new(2,1.52f,-.48f),edge);
            Cone(m,.52f,.94f,.48f,new(2,2.92f,-.48f),Dark);
            Cone(m,.92f,.85f,.59f,new(2,3.4f,-.48f),glass);
            Cone(m,1.04f,.95f,.19f,new(2,3.78f,-.48f),colour);
            Flag(m,flag,new(2,5.2f,-.48f));
            return true;
        }
        if(kind is BuildingKind.RoboticsWorks or BuildingKind.VehiclePlant or BuildingKind.ComputingCentre)
        {
            var steel=new Color("647580");
            bool computer=kind==BuildingKind.ComputingCentre;
            int bays=computer?3:2;
            for(int i=0;i<bays;i++)
            {
                float x=(i-(bays-1)/2f)*(computer?1.43f:2.14f);
                float h=computer?2.7f+i*.45f:2.2f;
                float w=computer?1.38f:2.09f;
                Box(m,new(w,h,3.72f),new(x,h/2,0),computer?glass:steel);
                Box(m,new(w+.08f,.18f,3.85f),new(x,h,0),edge);
                if(!computer)
                {
                    Box(m,new(1.69f,1.4f,.12f),new(x,.72f,1.88f),Dark);
                    for(int j=0;j<3;j++)Box(m,new(1.6f,.12f,.12f),new(x,1.41f-.18f*j,1.97f),steel);
                }
                for(int j=-1;j<=1;j++)
                {
                    Box(m,new(w*.62f,.07f,.75f),new(x,h+.15f,j*1.08f),glass.Darkened(.34f));
                    if(computer)Box(m,new(w,.12f,3.82f),new(x,h*.51f+j*.84f,0),j==0?colour:edge);
                }
                Box(m,new(w,.19f,3.8f),new(x,h-.35f,0),colour);
            }
            if(kind==BuildingKind.RoboticsWorks)
                for(int i=0;i<2;i++)
                {
                    float x=-1+i*2;
                    Beam(m,new(x,2.4f,-.5f),new(x-.42f,3.51f,0),.24f,brass);
                    Beam(m,new(x-.42f,3.51f,0),new(x+.23f,3.25f,1.12f),.18f,brass);
                }
            Flag(m,flag,new(-1.74f,computer?4.64f:4.1f,1.25f));
            return true;
        }
        if(kind==BuildingKind.Spaceport)
        {
            Cone(m,2.44f,2.28f,.5f,new(0,.25f,0),Stone);
            Cone(m,.56f,.56f,4.62f,new(0,2.76f,0),edge);
            Cone(m,.56f,0,1.66f,new(0,5.86f,0),colour);
            for(int s=-1;s<=1;s+=2)Cone(m,.38f,.16f,2.92f,new(s*.79f,1.95f,0),brass);
            Box(m,new(.51f,5.48f,.51f),new(-1.55f,2.75f,-.1f),Dark);
            for(int j=1;j<5;j++)Box(m,new(1.35f,.13f,.29f),new(-1.18f,j+.51f,-.1f),colour);
            return true;
        }
        Shed(m,3.68f,3.02f,2.12f,age>=11?glass:stone,tile,style);
        Flag(m,flag,new(-1.74f,4.36f,1.25f));
        if(kind is BuildingKind.Clinic or BuildingKind.Hospital)
        {
            Box(m,new(1,.27f,.12f),new(0,1.63f,1.62f),Ui.Green);
            Box(m,new(.27f,1,.12f),new(0,1.63f,1.62f),Ui.Green);
        }
        else if(kind==BuildingKind.Observatory)
        {
            Cone(m,.68f,.46f,1.78f,new(0,3.14f,0),edge);
            Cone(m,.14f,1.15f,.65f,new(0,4.25f,0),glass);
        }
        else if(kind==BuildingKind.Forge)
            Cone(m,.41f,.32f,4.5f,new(1,2.25f,-.72f),Stone);
        else for(int i=-1;i<=1;i++)Box(m,new(.38f,1.89f,.27f),new(i*1.42f,.96f,1.66f),kind==BuildingKind.Bank?brass:Wood);
        return true;
    }
}
