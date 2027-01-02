using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class UnitView
{
    internal event Action<BattleCue,Vector3,int>? FormationSound;
    private readonly int[] _cueFrames=new int[Enum.GetValues<BattleCue>().Length];
    internal int FieldPoses {get; private set;}
    internal int OfficerPoses {get; private set;}
    internal int AimingPoses {get; private set;}
    internal int DeployedGuns {get; private set;}
    internal int CrewAtWork {get; private set;}
    internal int OtherWeapons {get; private set;}

    private static bool FieldGun(Citizen c)=>c.Kit?.Equipped is "counterweights" or "field-cannons" or "industrial-artillery";
    private void PrepareFieldPose(Citizen c,Motion pose,FieldService field,Wing? wing,float dt,float ease)
    {
        bool initial=!pose.Initialised;
        bool alive=field.Captor<0 && !field.Routed;
        bool active=alive && field.UnderOrders && wing!=null;
        bool officer=alive && wing?.Officer==c.Id;
        bool charged=active && wing!.Action==Manoeuvre.Charge;
        bool retreat=active && wing!.Action is Manoeuvre.FallBack or Manoeuvre.Retreat;
        bool ready=active && wing!.Fire==FireRule.Volley && !wing.Melee && Simulation.Bow(c)
            && (c.Unit==UnitKind.Slinger || Simulation.Arrows(c)>0) && !c.Moving;
        bool gun=FieldGun(c);
        bool deployed=gun && !c.Moving && wing?.Packed!=true &&
            (wing==null || wing.PackUntil<=_sim.Tick) && _sim.Tick-(c.Kit?.LastMove??0)>=_sim.Rules.TickRate*2;
        bool cheering=alive && !c.Moving && c.Activity!=Activity.Fighting &&
            _sim.State.VictoryOutcome is { } victory && victory.Winners.Contains(c.Nation);
        float volley=ready?1-Mathf.SmoothStep(.14f,.97f,(wing!.Volley-_sim.Tick)*_sim.Step):0;
        bool reduced=ClothFlags.ReducedMotion;
        float smooth=initial || reduced ? 1 : ease;
        void Cue(BattleCue cue)
        {
            if(dt<=0 || initial || FormationSound==null || _cueFrames[(int)cue]==_frame)return;
            _cueFrames[(int)cue]=(int)_frame;
            FormationSound(cue,_land.Ground(pose.Position,1.2f),c.Nation);
        }

        bool signal=officer && wing!.Ability!=null && wing.Until>_sim.Tick;
        if(!initial && dt>0)
        {
            if(field.ShieldUp && !pose.ShieldWasUp)Cue(BattleCue.RaiseShield);
            if(field.Braced && !pose.WasBraced)Cue(BattleCue.Brace);
            if(volley>.25f && !pose.WasDrawing && c.Unit==UnitKind.Archer && !Simulation.Firearm(c))Cue(BattleCue.Draw);
            if(deployed!=pose.Unlimbered && gun)Cue(BattleCue.Carriage);
            if(retreat && !pose.Withdrawing && officer)Cue(BattleCue.Withdraw);
            if(cheering && !pose.Won)Cue(BattleCue.Cheer);
            if(pose.PriorHorse>0 && field.Horse<pose.PriorHorse-3)
            {
                Cue(BattleCue.Horse);
                pose.ShyAge=0;
            }
            if(signal && pose.CommandUntil!=wing!.Until || officer && wing!.Action!=pose.Intent)
            {
                pose.GestureAge=0;
                if(wing!.Ability is Sovereign.Core.Signal.Rally or Sovereign.Core.Signal.Standard)
                    Cue(BattleCue.Rally);
            }
            if(c.Unit==UnitKind.FlagBearer && wing!=null &&
               (wing.Action!=pose.Intent && wing.Action==Manoeuvre.Regroup ||
                wing.Until!=pose.CommandUntil && wing.Ability is Sovereign.Core.Signal.Rally or Sovereign.Core.Signal.Standard))
                pose.RallyAge=0;
        }
        bool secondary=field.Sidearm || wing?.Melee==true && Simulation.Bow(c);
        if(initial || dt>0)
        {
            var weapon=Simulation.Weapon(c);
            if(!initial && (pose.Weapon!=weapon || pose.Secondary!=secondary))
            {
                pose.SwapAge=0;
                Cue(BattleCue.Armour);
            }
            pose.Initialised=true;
            pose.ShieldWasUp=field.ShieldUp;
            pose.WasBraced=field.Braced;
            pose.WasDrawing=volley>.25f;
            pose.Unlimbered=deployed;
            pose.CommandUntil=wing?.Until??0;
            pose.Intent=wing?.Action??Manoeuvre.Await;
            pose.Withdrawing=retreat;
            pose.PriorHorse=field.Horse;
            pose.Won=cheering;
            pose.Secondary=secondary;
            pose.Weapon=weapon;
        }
        pose.Officer=officer;
        bool loading=active && field.GunCrew>0 && field.LoaderUntil>_sim.Tick;
        pose.Loader=Mathf.Lerp(pose.Loader,loading?1:0,smooth);
        if(loading)
        {
            CrewAtWork++;
            // One lift from the ammunition chest followed by a two-handed
            // hand-off. The deadline keeps both arms at rest when paused.
            float remaining=(field.LoaderUntil-_sim.Tick)*_sim.Step;
            pose.Handoff=reduced?.65f:Mathf.Lerp(pose.Handoff,1-Mathf.SmoothStep(.16f,1.17f,remaining),smooth);
        }
        else pose.Handoff=Mathf.Lerp(pose.Handoff,0,smooth);
        pose.Shield=Mathf.Lerp(pose.Shield,field.ShieldUp?1:0,smooth);
        pose.Overhead=Mathf.Lerp(pose.Overhead,field is {ShieldUp:true,Canopy:true}?1:0,smooth);
        pose.Press=Mathf.Lerp(pose.Press,charged&&c.Moving?1:0,smooth);
        pose.Drill=Mathf.Lerp(pose.Drill,active&&wing!.Exercising?1:0,smooth);
        pose.Aim=Mathf.Lerp(pose.Aim,volley,smooth);
        pose.Reverse=Mathf.Lerp(pose.Reverse,active && wing!.Action==Manoeuvre.FallBack?1:0,smooth);
        pose.GunSpread=Mathf.MoveToward(pose.GunSpread,deployed?1:0,initial||reduced?1:dt*1.9f);
        pose.ShyAge+=dt;
        pose.GestureAge+=dt;
        pose.SwapAge+=dt;
        pose.Cheer=Mathf.Lerp(pose.Cheer,cheering?1:0,smooth);
        pose.Stumble=Mathf.Lerp(pose.Stumble,field.Stagger>_sim.Tick?1:0,smooth);
        pose.CueStrength=officer && pose.StrikeAge>.6f && !reduced ?
            Mathf.SmoothStep(0,.18f,pose.GestureAge)*(1-Mathf.SmoothStep(.61f,1.14f,pose.GestureAge)) : 0;
        pose.Lift=signal && wing!.Ability is Sovereign.Core.Signal.Rally or Sovereign.Core.Signal.Inspire or Sovereign.Core.Signal.HoldFast;
        FieldPoses++;
        if(officer)OfficerPoses++;
        if(pose.Aim>.25f)AimingPoses++;
        if(deployed)DeployedGuns++;
        if(pose.Weapon!=FieldWeapon.Standard)OtherWeapons++;
    }

    private void CarryRound(Transform3D chest,Motion pose,Color cloth,Color skin,Citizen citizen)
    {
        float reach=pose.Handoff;
        var shell=new Vector3(.17f*(1-reach),-.09f+.22f*reach,.39f+.28f*reach);
        var right=new Vector3(.34f,-.38f,.07f).Lerp(shell+new Vector3(.105f,-.07f,0),pose.Loader);
        var left=new Vector3(-.34f,-.38f,.07f).Lerp(shell+new Vector3(-.105f,-.07f,0),pose.Loader);
        _hand.Put(chest*new Transform3D(Basis.Identity.Scaled(Vector3.One*(.25f*pose.Loader)),shell),Flint);
        Arm(chest,-1,left,cloth,skin,false,citizen);
        Arm(chest,1,right,cloth,skin,false,citizen);
    }

    private void Insignia(Citizen c,Motion pose,Transform3D chest,Color banner)
    {
        if(c.Field is not {Captor:<0})return;
        if(pose.Officer)
        {
            _sash.Put(chest,Colors.White);
            Segment(chest,new(-.25f,.33f,0),new(.03f,-.22f,.19f),.085f,CapTrim);
            Segment(chest,new(-.25f,.33f,-.10f),new(-.25f,.33f,.13f),.17f,CapTrim);
            if(_fine)
            {
                Segment(chest,new(.23f,.33f,-.10f),new(.23f,.33f,.13f),.17f,CapTrim);
                Segment(chest,new(-.23f,.34f,-.08f),new(-.3f,.11f,-.22f),.118f,banner);
            }
        }
        else if(_sim.Rules.Service.PromotionExperience.Length>(int)SoldierRank.Veteran &&
            c.Experience>=_sim.Rules.Service.PromotionExperience[(int)SoldierRank.Veteran])
        {
            Segment(chest,new(-.18f,.18f,.18f),new(-.1f,.12f,.23f),.064f,CapTrim);
            Segment(chest,new(-.1f,.12f,.23f),new(-.02f,.18f,.23f),.064f,CapTrim);
        }
        if(c.Kit?.Equipped=="plated-armour")
            Segment(chest,new(-.27f,.30f,.02f),new(.27f,.30f,.02f),.21f,Flint);
    }

    private void Crossbow(Transform3D chest, Motion pose, out Vector3 left, out Vector3 right)
    {
        float fire=Mathf.SmoothStep(.06f,.10f,pose.StrikeAge);
        float span=Mathf.SmoothStep(.38f,.8f,pose.StrikeAge);
        float draw=1-fire+span;
        float down=fire*(1-Mathf.SmoothStep(.62f,.93f,pose.StrikeAge));
        var back=new Vector3(.19f,.18f-.34f*(1-pose.Ready),-.03f);
        var nose=back+new Vector3(-.21f,.045f-.35f*down-.31f*(1-pose.Ready),.91f);
        var latch=back.Lerp(nose,.78f-.46f*draw)+Vector3.Up*.07f;
        Segment(chest,back,nose,.108f,AshWood);
        Segment(chest,back.Lerp(nose,.13f),back.Lerp(nose,.31f),.157f,Hide);
        for(int side=-1;side<=1;side+=2)
        {
            var limb=nose+new Vector3(.45f*side,.07f,-.08f+side*.105f-.13f*draw);
            Segment(chest,nose,limb,.055f,Flint);
            Segment(chest,limb,latch,.022f,String);
        }
        right=back.Lerp(nose,.21f).Lerp(latch,down);
        left=back.Lerp(nose,.68f)+Vector3.Down*.08f;
        if(draw>.8f)Segment(chest,latch,nose+Vector3.Up*.07f,.036f,Flint);
        pose.Muzzle=chest*nose;
    }

    private void Javelin(Transform3D chest,Motion pose,out Vector3 left,out Vector3 right)
    {
        float fire=Mathf.SmoothStep(.015f,.12f,pose.StrikeAge);
        float fetch=Mathf.SmoothStep(.22f,.58f,pose.StrikeAge);
        float cast=fire*(1-fetch);
        float ready=pose.Ready;
        right=new(.33f,.07f+.56f*ready-.40f*cast,.23f-.47f*ready+.94f*cast);
        left=new(-.29f,.28f*ready,.17f+.40f*ready-.48f*cast);
        var shaft=new Vector3(0,1-ready+.12f,ready).Normalized();
        if(fire<.94f||fetch>.84f)
        {
            Segment(chest,right-shaft*.87f,right+shaft*.81f,.047f,AshWood);
            Segment(chest,right+shaft*.81f,right+shaft*1.06f,.079f,Flint);
        }
        pose.Muzzle=chest*right;
    }
}
