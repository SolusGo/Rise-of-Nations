using Godot;

namespace Sovereign.View;

internal sealed partial class UnitView
{
    private static readonly Color[] Coats = [new("#895236"),new("#a36a43"),new("#594037")];
    private void WarHorse(Transform3D frame,Motion motion,int id,Color banner,bool plate,bool simple)
    {
        var coat=Coats[id%Coats.Length];
        var dark=coat.Darkened(.45f);
        float stride=motion.Stride;
        float lift=motion.Pace*Mathf.Sin(stride*2)*.047f;
        float shy=ClothFlags.ReducedMotion?0:Mathf.Sin(Math.Min(motion.ShyAge/.53f,1)*Mathf.Pi);
        float headDrop=.16f*motion.Charge-.21f*shy-.09f*motion.Brake;
        var body=frame*new Transform3D(Basis.FromEuler(new(-.07f*shy,0,-.065f*motion.Bank)),new(0,lift,0));
        if(simple)
        {
            Segment(body,new(0,.98f,-.57f),new(0,1.10f,.57f),.77f,coat);
            Segment(body,new(0,1.08f,.38f),new(0,1.61f,.86f),.43f,coat);
            Segment(body,new(0,1.61f,.86f),new(0,1.46f,1.24f),.35f,dark);
            for(int f=-1;f<=1;f+=2)
                Segment(frame,new(0,1,f*.44f),new(0,.08f,f*(.49f+motion.Pace*.22f*Mathf.Sin(stride))),.29f,dark);
            return;
        }
        Segment(body,new(0,1.04f,-.53f),new(0,1.11f,.53f),.63f,coat);
        Segment(body,new(0,1.17f,.40f),new(0,1.72f-headDrop,.81f),.41f,coat);
        Segment(body,new(0,1.36f,.32f),new(0,1.91f-headDrop,.75f),.16f,dark);
        Segment(body,new(0,1.35f,-.37f),new(0,1.36f,.25f),.38f,Hide);
        var head=body*new Transform3D(Basis.FromEuler(new(headDrop*.64f,motion.Bank*.14f,0)),new(0,1.78f+.6f*lift-headDrop,.81f));
        if(plate)
        {
            Segment(body,new(0,1.07f,.46f),new(0,1.52f-headDrop,.74f),.50f,Flint);
            Segment(head,new(0,.13f,.08f),new(0,-.06f,.41f),.124f,CapTrim);
        }
        Segment(head,new(0,0,0),new(0,-.22f,.41f),.30f,coat);
        Segment(head,new(0,-.22f,.38f),new(0,-.27f,.50f),.22f,dark);
        Segment(body,new(0,1.27f,-.54f),new(.09f*Mathf.Sin(stride),.60f,-.93f-motion.Pace*.2f),.17f,dark);
        for(int side=-1;side<=1;side+=2)
        {
            Segment(body,new(.31f*side,1.29f,-.37f),new(.32f*side,1.18f,.3f),.19f,banner);
            if(_fine)
            {
                Segment(body,new(.33f*side,1.32f,-.31f),new(.33f*side,1.21f,.24f),.048f,CapTrim);
                Segment(head,new(.15f*side,-.21f,.3f),new(.15f*side,-.13f,.39f),.056f,CapTrim);
            }
            Segment(head,new(.10f*side,.06f,0),new(.14f*side,.26f,-.02f),.073f,coat);
            Segment(head,new(.15f*side,0,.15f),new(.16f*side,.01f,.16f),.053f,Colors.Black);
            Segment(head,new(.14f*side,-.17f,.31f),new(.28f*side,-.24f,-.43f),.027f,Hide);
            for(int fore=-1;fore<=1;fore+=2)
            {
                // At a gallop the fore and hind pairs gather, then extend in sequence.
                float trot=(side*fore==1?Mathf.Pi:0)+fore*.30f;
                float gallop=(fore>0?Mathf.Pi:0)+side*.42f;
                float phase=stride+trot+Mathf.AngleDifference(trot,gallop)*motion.Charge;
                float step=Mathf.Sin(phase)*motion.Pace;
                var hip=new Vector3(.22f*side,1.04f+lift,fore*.45f);
                var knee=hip+new Vector3(0,-.46f,.14f*fore+step*.20f);
                var hoof=new Vector3(.22f*side,.09f+Math.Max(0,Mathf.Cos(phase))*.27f*motion.Pace,fore*.47f+step*(.44f+.16f*motion.Charge));
                Segment(frame,hip,knee,.19f,coat);
                Segment(frame,knee,hoof,.115f,coat.Darkened(.18f));
                Segment(frame,hoof,hoof+new Vector3(0,-.045f,.095f),.15f,dark);
            }
        }
    }
}
