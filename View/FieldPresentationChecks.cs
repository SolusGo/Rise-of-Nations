using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // This runs only in the disposable --battle-check world. Drive the pose clock
    // explicitly so screenshots are comparable across display refresh rates.
    private async Task CheckFieldPresentation(Citizen[] units,Point field,Func<Task> frame,Func<string,Task> shot)
    {
        while(Sim.TickInProgress)await frame();
        SetSpeed(0);
        ChooseUnits(Array.Empty<int>());
        var visible=_view.Units;
        var cues=new List<BattleCue>();
        void Hear(BattleCue cue,Vector3 _,int nation)=>cues.Add(cue);
        _view.Combat.Sound+=Hear;
        try
        {
            Camera.Focus(field,true);
            int[] roster=[0,1,2,3,4,5,6, 16,17,18,19,20,21,22, 32,33,34,24,25,26,27];
            for(int i=0;i<units.Length;i++)
            {
                var c=units[i];
                int n=Array.IndexOf(roster,i);
                c.Position=n<0?field+new Point(-29,i%12):field+new Point((n%7-3)*2.04f,(n/7-1)*3.14f);
                c.Path.Clear();
                c.Waypoint=0;
                c.Activity=Activity.Guarding;
                c.CombatAim=null;
                c.OrderPoint=c.Position;
                if(n<0)continue;
                var f=c.Field??throw new InvalidOperationException("Field motion check requires a mustered roster");
                f.UnderOrders=true;
                f.Facing=f.Aim=new Point(.1f,.995f);
                f.ShieldUp=f.Braced=f.Canopy=false;
                f.Weapon=i switch
                {
                    2=>FieldWeapon.ShortSpear,3=>FieldWeapon.Axe,4=>FieldWeapon.Longsword,
                    16=>FieldWeapon.Longbow,17=>FieldWeapon.Crossbow,18=>FieldWeapon.Javelin,
                    32 or 33=>FieldWeapon.Lance,24=>FieldWeapon.Pike,25=>FieldWeapon.LongSpear,
                    _=>FieldWeapon.Standard
                };
                if(i is 20 or 21 or 22 or 33)c.Kit=new(){LastMove=Sim.Tick-Sim.Rules.TickRate*6, Equipped=i switch
                    {20=>"rifling",21=>"field-cannons",22=>"counterweights",_=>"plated-armour"}};
            }
            var infantry=Sim.InWing(units[0])!;
            var bows=Sim.InWing(units[16])!;
            var riders=Sim.InWing(units[32])!;
            infantry.Officer=units[0].Id;
            bows.Officer=units[19].Id;
            riders.Officer=units[32].Id;
            bows.Packed=true;
            for(int i=0;i<15;i++)CombatFrame(.05f);
            await shot("field-kits");
            cues.Clear();
            infantry.Ability=Sovereign.Core.Signal.Rally;
            infantry.Until=Sim.Tick+60;
            bows.Packed=false;
            bows.PackUntil=0;
            bows.Fire=FireRule.Volley;
            bows.Volley=Sim.Tick+1;
            riders.Action=Manoeuvre.FallBack;
            units[19].Field!.GunCrew=units[21].Id;
            units[19].Field!.LoaderUntil=Sim.Tick+Sim.Rules.TickRate;
            units[19].CombatAim=units[21].Position;
            units[33].Field!.Horse-=14;
            units[34].Field!.Momentum=.95f;
            units[1].Field!.ShieldUp=true;
            units[5].Field!.ShieldUp=units[5].Field!.Canopy=true;
            units[24].Field!.Braced=units[25].Field!.Braced=true;
            for(int i=0;i<10;i++)CombatFrame(.05f);
            if(visible.FieldPoses<19 || visible.OtherWeapons<9 || visible.OfficerPoses<3 ||
               visible.DeployedGuns<2 || visible.CrewAtWork!=1 || visible.AimingPoses<3)
                throw new InvalidOperationException($"Incomplete field poses {visible.FieldPoses}/{visible.OtherWeapons}/{visible.OfficerPoses}/{visible.DeployedGuns}/{visible.AimingPoses}/{visible.CrewAtWork}");
            foreach(var expected in new[]{BattleCue.Rally,BattleCue.Withdraw,BattleCue.RaiseShield,BattleCue.Draw,
                    BattleCue.Brace,BattleCue.Horse,BattleCue.Carriage})
                if(!cues.Contains(expected))throw new InvalidOperationException($"Missing formation cue {expected}");
            await shot("field-signals");
            var parade=Camera.CaptureView("Parade",true);
            Camera.Zoom(12);
            Camera.Animate(1,Vector2.Zero,0);
            Camera.Focus(field+new Point(-2.2f,2.1f),true);
            await shot("field-riders");
            Camera.RecallView(parade);
            Camera.Animate(1,Vector2.Zero,0);
            Camera.Focus(field,true);
            string before=Sim.Save();
            foreach(int i in new[]{16,17,18,20,21,22})
            {
                var c=units[i];
                var end=c.Position+new Point(.5f,4);
                var flight=new Missile(c.Id,c.Nation,0,c.Position,end,1,Sim.Tick+3,i is 21 or 22)
                    { Arc=Simulation.FlightArc(c,c.Position.DistanceTo(end)) };
                _view.Combat.Start(new(c.Id,0,c.Position,end,c.Nation,true,1.35f){Flight=flight});
            }
            for(int i=0;i<5;i++)CombatFrame(.03f);
            int live=_view.Combat.Count;
            int cueCount=cues.Count;
            for(int i=0;i<4;i++) CombatFrame(0);
            if(live<6 || live!=_view.Combat.Count || cueCount!=cues.Count)
                throw new InvalidOperationException("Field flight or cues advanced while paused");
            await shot("field-volley");
            for(int i=0;i<35;i++)CombatFrame(.05f,i>12);
            if(Sim.Save()!=before || _view.Combat.Count!=0)throw new InvalidOperationException("Field display changed the world or leaked effects");
            GD.Print($"PASS staged field visuals, specialist weapons, shield transition, signals, mounted reaction, {cues.Count} sound events, artillery, pause and world isolation");
        }
        finally{_view.Combat.Sound-=Hear;}
    }
}
