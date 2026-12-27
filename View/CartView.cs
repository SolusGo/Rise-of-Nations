using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

internal sealed partial class UnitView
{
    private void DrawCart(Citizen driver, Motion pose, bool simple)
    {
        var yaw = new Basis(Vector3.Up, pose.Heading);
        var root = new Transform3D(yaw, _land.Ground(pose.Position, .04f + _land.RoadLift(pose.Position))) * Offset(.97f, 0, 0);
        Color oak = new("#91562c"), rail = new("#c8904c"), iron = new("#34343b"), leather = new("#432b23");
        Color coat = driver.Id % 3 == 0 ? new("#b99670") : new("#894525");
        Color banner = _nations.Color(driver.Nation);
        void Part(Vector3 center, Vector3 size, Color finish, float pitch = 0) =>
            _boot.Put(root * new Transform3D(new Basis(Vector3.Right, pitch) * Basis.Identity.Scaled(size), center), finish);

        if(driver.Freight is {Motorised:true})
        {
            Part(new(0,.63f,-.6f),new(1.56f,.32f,3.27f),iron);
            Part(new(0,1.1f,.46f),new(1.45f,.97f,1.08f),banner);
            Part(new(0,1.25f,1.01f),new(1.21f,.4f,.05f),new("#80a2ac"));
            Part(new(0,1.11f,-1.15f),new(1.48f,.88f,1.99f),new("#877556"));
            for(int s=-1;s<=1;s+=2)
            {
                Part(new(s*.51f,.72f,1.02f),new(.31f,.19f,.11f),Ui.Gold);
                foreach(float z in new[]{-1.55f,.43f})
                {
                    Part(new(s*.78f,.43f,z),new(.28f,.75f,.75f),iron);
                    Part(new(s*.94f,.43f,z),new(.11f,.16f,.52f),Ui.Muted,pose.Wheel);
                }
            }
            return;
        }
        // The axle rolls by actual distance. The driver walks beside the shafts.
        Part(new(0, .59f, -1.35f), new(1.17f, .18f, 1.67f), oak);
        Part(new(0, .50f, -1.35f), new(1.59f, .12f, .12f), iron);
        float gait = pose.Stride * .5f + pose.Wheel;
        float nod = .042f * pose.Pace * Mathf.Cos(pose.Wheel * 2);
        Part(new(0, 1.02f + nod, .61f), new(.61f, .59f, 1.41f), coat);
        Part(new(0, 1.4f + nod, 1.18f), new(.4f, .97f, .43f), coat, .47f);
        Part(new(0, 1.72f + nod, 1.58f), new(.33f, .34f, .67f), coat, .41f);
        Part(new(0, 1.57f + nod, 1.87f), new(.32f, .23f, .22f), leather, .41f);
        Part(new(0, 1.56f + nod, 1.01f), new(.29f, .74f, .15f), leather, .47f);
        Part(new(0, .84f, -.21f), new(.15f, .78f, .16f), leather, .24f + pose.Pace * .12f * Mathf.Sin(gait));
        Part(new(0, 1.04f + nod, .81f), new(.65f, .63f, .17f), leather);
        Part(new(0, 1.17f + nod, .43f), new(.65f, .38f, .47f), banner);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(new(side * .128f, 1.97f + nod, 1.38f), new(.09f, .23f, .11f), coat, -.16f);
            Part(new(side * .173f, 1.81f + nod, 1.55f), new(.045f, .052f, .05f), iron);
            Part(new(side * .56f, .82f, -1.35f), new(.09f, .32f, 1.69f), rail);
            Segment(root, new(side * .46f, .60f, -.68f), new(side * .39f, 1.04f + nod, .95f), .078f, oak);
            if (!simple) Segment(root, new(side * .40f, 1.04f, .93f), new(side * .18f, 1.64f + nod, 1.71f), .032f, leather);
            var hub = new Vector3(side * .69f, .50f, -1.35f);
            Part(hub, new(.21f, .18f, .18f), rail);
            if (simple) Part(hub, new(.12f, .89f, .89f), leather);
            else
            {
                Vector3 Rim(int i) => hub + new Vector3(0, Mathf.Cos(pose.Wheel + i * Mathf.Tau / 12),
                    Mathf.Sin(pose.Wheel + i * Mathf.Tau / 12)) * .47f;
                for (int i = 0; i < 12; i++)
                {
                    Segment(root, Rim(i), Rim(i + 1), .08f, iron);
                    if (i % 2 == 0) Segment(root, hub, Rim(i), .055f, rail);
                }
            }
            for (int end = -1; end <= 1; end += 2)
            {
                float phase = pose.Wheel * 1.9f + (side > 0 ? Mathf.Pi : 0) + (end > 0 ? 1.57f : 0);
                float reach = .28f * Mathf.Cos(phase) * pose.Pace;
                float lift = .18f * Math.Max(0, Mathf.Sin(phase)) * pose.Pace;
                var hip = new Vector3(side * .20f, .96f + nod, .61f + end * .49f);
                var knee = hip + new Vector3(0, -.40f + lift * .45f, .6f * reach + end * (.09f + lift * .3f));
                var hoof = new Vector3(hip.X, .085f + lift, hip.Z + reach);
                Segment(root, hip, knee, .173f, coat);
                Segment(root, knee, hoof, .112f, leather);
                if (!simple) Part(hoof, new(.155f, .15f, .19f), iron);
            }
        }
        Part(new(0, .82f, -2.15f), new(1.1f, .34f, .10f), oak);
        Color goods = driver.CargoKind switch
        {
            Resource.Wood => new("#e4b976"), Resource.Food => new("#e9d79f"), Resource.Stone => new("#999999"),
            Resource.Iron => new("#675557"), Resource.Textiles => banner, _ => iron
        };
        int layers = driver.Cargo > 17 ? 2 : 1;
        for (int i = 0; i < layers; i++)
            for (int j = -1 + i; j <= 1; j++)
                Part(new((j - i * .5f) * .33f, .85f + i * .31f, -1.34f), new(.31f, .30f, 1.35f - .13f * i), goods);
        for (int i = -1; i <= 1; i += 2)
            Part(new(0, .88f + (layers - 1) * .15f, -1.34f + .40f * i), new(1.04f, .32f * layers, .084f), leather);
    }
}
