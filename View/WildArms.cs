using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class UnitView
{
    private void FieldArms(Citizen person,WildTask task,Transform3D chest,float swing,float contact,
        ref Vector3 left,ref Vector3 right)
    {
        int n = person.Nation;
        switch (task.Role)
        {
            case WildRole.Forage:
            case WildRole.Capture:
                left = new(-.31f,-.15f,.42f);
                right = new(.18f + .12f*swing,-.16f-.19f*contact,.31f+.37f*contact);
                if (task.Role == WildRole.Forage)
                {
                    // Pick from the crown of a bush or stoop for roots, then
                    // draw the hand back towards the basket on the left.
                    float height = _sim.WildById(task.Target)?.Plant switch
                    {
                        FoodKind.Honey or FoodKind.WildFruits or FoodKind.Nuts => .41f,
                        FoodKind.Mushrooms or FoodKind.Roots or FoodKind.WildEggs => -.59f, _ => -.17f
                    };
                    right=right.Lerp(new(.18f,height,.68f),contact).Lerp(new(-.22f,-.21f,.44f),Math.Max(0,-swing));
                    _basket.Put(chest*Offset(-.31f,-.35f,.45f),Colors.White);
                }
                else
                {
                    var loop=right+new Vector3(.02f,.19f+.15f*swing,.31f);
                    Segment(chest,left,right,.042f,String);
                    for (int i=0;i<8;i++)
                    {
                        float arc=i*MathF.PI/4;
                        Vector3 Knot(float a) => loop+new Vector3(MathF.Sin(a)*.33f,MathF.Cos(a)*.23f,.08f*MathF.Cos(a));
                        Segment(chest,Knot(arc),Knot(arc+MathF.PI/4),.025f,String);
                    }
                }
                break;
            case WildRole.Fish when _sim.WildById(task.Target)?.Traits.Form==WildForm.Shell:
                left=new(-.26f,-.24f,.41f);
                right=new(.14f,-.14f-.27f*contact,.37f+.24f*contact);
                _basket.Put(chest*Offset(-.3f,-.45f,.41f),Colors.White);
                var tine=right+new Vector3(0,-.52f,.32f);
                Segment(chest,right,tine,.052f,Boot);
                for(int i=-1;i<=1;i++)
                    Segment(chest,tine,tine+new Vector3(.09f*i,-.11f,.13f),.034f,Trouser);
                break;
            case WildRole.Fish:
                left = new(-.21f,-.16f,.24f+.43f*contact);
                right = new(.22f,-.09f+.39f*swing,.45f+.29f*contact);
                if (_sim.KnowsFood(n,2))
                {
                    for (int i=0;i<=5;i++)
                    {
                        float t=i*.2f;
                        var grip = left.Lerp(right,t);
                        Segment(chest,grip,grip+new Vector3((t-.5f)*.84f,-.54f,.77f*contact),.024f,String);
                    }
                }
                else Segment(chest,right,right+new Vector3(0,-.82f,1.37f),.052f,Boot);
                break;
            case WildRole.Hunt when _sim.WildById(task.Target)?.Carrion > 0:
                left = new(-.13f,-.42f,.55f);
                right = new(.13f,-.36f+.34f*swing,.5f);
                _knife.Put(chest*new Transform3D(new Basis(Vector3.Right,2.6f-.62f*swing),right),Colors.White);
                break;
            case WildRole.Hunt when _sim.KnowsFood(n,7):
                left = new(-.08f,.09f,.68f);
                right = new(.2f,.09f,.16f);
                var muzzle = new Vector3(-.14f,.14f,1.08f-.14f*contact);
                Segment(chest,right,muzzle,.105f,Boot);
                Segment(chest,left,muzzle,.084f,Trouser);
                break;
            case WildRole.Hunt when _sim.KnowsFood(n,2):
                left = new(-.12f,.19f,.71f);
                right = new(.11f,.16f,.53f-.54f*swing);
                _bow.Put(chest*new Transform3D(new Basis(Vector3.Back,.17f),left),Colors.White);
                Segment(chest,left+new Vector3(-.1f,.61f,-.05f),right,.018f,String);
                Segment(chest,left+new Vector3(.1f,-.61f,-.05f),right,.018f,String);
                if (contact < .4f) Segment(chest,right,right+new Vector3(-.16f,0,.95f),.033f,String);
                break;
            case WildRole.Hunt:
                right = new(.29f,.24f+.31f*swing,.31f+.5f*contact-.41f*swing);
                var line = new Vector3(.1f,.86f*swing-.6f*contact,.89f);
                bool spear = _sim.FoodRules.HuntingGear || _sim.KnowsFood(n,1,"spearcraft");
                Segment(chest,right-line*.4f,right+line*(spear?1.37f:.79f),.07f,Boot);
                Segment(chest,right+line*(spear?1.23f:.58f),right+line*(spear?1.5f:.94f),spear?.105f:.18f,Trouser);
                break;
        }
    }
}
