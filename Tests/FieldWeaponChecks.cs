namespace Sovereign.Core;

public sealed partial class Simulation
{
    public static void VerifyFieldWeapons(Balance rules)
    {
        var s=FieldTest(rules);
        var home=s.State.Nations[0];
        var point=home.Capital+new Point(0,17);
        home.Stock[(int)Resource.Iron]=100;
        home.Stock[(int)Resource.Wood]=200;
        home.Stock[(int)Resource.Gold]=100;
        var infantry=s.Battalion(0,5,point,UnitKind.Infantry);
        var archers=s.Battalion(0,3,point+new Point(0,2),UnitKind.Archer);
        var cavalry=s.Battalion(0,1,point+new Point(-2,3),UnitKind.Scout)[0];
        var pike=infantry[2];
        ExpectField(s.IssueWeapon(pike,FieldWeapon.Pike)!=null,"Free battlefield refit");
        s.AddBuilding(0,BuildingKind.Barracks,point-new Point(0,6),1);
        float money=home.Amount(Resource.Gold);
        ExpectField(s.TrainMount(cavalry)==null && s.TrainMount(cavalry)!=null &&
            Math.Abs(home.Amount(Resource.Gold)-(money-9))<.01f,"Classic horse procurement");
        float wood=home.Amount(Resource.Wood);
        ExpectField(s.IssueWeapon(pike,FieldWeapon.Crossbow)!=null && s.IssueWeapon(pike,FieldWeapon.Pike)==null &&
            s.IssueWeapon(pike,FieldWeapon.Pike)!=null && home.Amount(Resource.Wood)==wood-5,"Specialist issue or duplicate payment");
        ExpectField(s.IssueWeapon(infantry[0],FieldWeapon.ShortSpear)==null &&
            s.IssueWeapon(infantry[1],FieldWeapon.LongSpear)==null &&
            s.IssueWeapon(infantry[3],FieldWeapon.Axe)==null &&
            s.IssueWeapon(infantry[4],FieldWeapon.Longsword)==null &&
            s.IssueWeapon(archers[0],FieldWeapon.Longbow)==null &&
            s.IssueWeapon(archers[1],FieldWeapon.Crossbow)==null &&
            s.IssueWeapon(archers[2],FieldWeapon.Javelin)==null,"Mixed armoury");
        s.FieldSeconds(1);
        var reload=Load(rules,s.Save());
        int day=(int)Math.Ceiling(rules.SecondsPerDay);
        s.FieldSeconds(day);
        reload.FieldSeconds(day);
        ExpectField(Rider(cavalry) && Rider(reload.State.Citizens[cavalry.Id]) && Weapon(pike)==FieldWeapon.Pike &&
            Weapon(reload.State.Citizens[pike.Id])==FieldWeapon.Pike,"Training lost on save");
        ExpectField(s.IssueWeapon(cavalry,FieldWeapon.Lance)==null,"Lance issuance");
        s.FieldSeconds(day);
        ExpectField(Weapon(cavalry)==FieldWeapon.Lance && s.TrainMount(cavalry)==null && !Rider(cavalry) &&
            cavalry.Field!.Sidearm && s.TrainMount(cavalry)==null && Rider(cavalry),"Dismount/remount");
        ExpectField(s.AttackRange(pike)>s.AttackRange(infantry[1]) && s.AttackRange(infantry[1])>s.AttackRange(infantry[0]) &&
            Shield(infantry[0])&&!Shield(pike)&&!Shield(infantry[4]),"Reach and shield compatibility");
        ExpectField(ProjectileSpeed(archers[1])>ProjectileSpeed(archers[0]) && s.AttackRange(archers[0])>s.AttackRange(archers[2]),"Projectile profiles");
        s.UseEquipment(archers[2],true);
        ExpectField(Arrows(archers[2])==Quiver-2,"Javelin cost");
        var phalanx=s.DeployTest([pike],Formation.Phalanx,Manoeuvre.Stop,pike.Position);
        var close=s.Battalion(1,1,pike.Position+new Point(0,1),UnitKind.Clubman)[0];
        ExpectField(s.DrawSidearm(pike,phalanx)&&s.AttackRange(pike)<2,"Trapped pike switch");
        close.Position+=new Point(0,6);
        ExpectField(!s.DrawSidearm(pike,phalanx)&&s.AttackRange(pike)>4,"Recover pike");
        s.FieldArmy.Rules.Durability=2;
        int wear=pike.EquipmentWear;
        s.UseEquipment(pike,false);
        ExpectField(pike.EquipmentWear==wear,"Fractional wear");
        s.UseEquipment(pike,false);
        ExpectField(pike.EquipmentWear==wear+1,"Durability accumulation");
        Console.WriteLine("PASS nine specialist weapons, horse cost, mount state, training reload, reach, sidearm and finite ammunition");
        VerifyScreen(rules);
        VerifyFieldOrdersAndAge(rules);
        VerifyBatteryCrew(rules);
        VerifyFriendlyFire(rules);
        VerifyLaunchDefence(rules);
        VerifyGunMinimum(rules);
        VerifyInitiative(rules);
        VerifyCombatCells();
        VerifyMovingContact(rules);
    }

    private static void VerifyMovingContact(Balance rules)
    {
        var s=FieldTest(rules);
        var p=s.State.Nations[0].Capital+new Point(0,15);
        var gunner=s.Battalion(0,1,p,UnitKind.Archer)[0];
        var guard=s.Battalion(1,1,p+new Point(-23,9),UnitKind.Infantry)[0];
        var target=s.Battalion(1,1,p+new Point(0,10),UnitKind.Archer)[0];
        float hp=target.Health,front=guard.Health;
        guard.Field!.ShieldUp=true;
        s.FieldArmy.Missiles.Add(new(gunner.Id,0,target.Id,p,target.Position,10,s.Tick+1,false){PiercingBolt=true});
        // A soldier moved into the shot after the most recent combat census.
        guard.Position=p+new Point(0,9);
        var replay=Load(rules,s.Save());
        s.Advance();
        replay.Advance();
        ExpectField(target.Health==hp && guard.Health<front &&
            replay.State.Citizens[target.Id].Health==hp && replay.State.Citizens[guard.Id].Health==guard.Health,
            "Off-pulse projectile missed a moving shield or diverged after reload");

        s=FieldTest(rules,2,3);
        var rider=s.Battalion(0,1,p,UnitKind.Scout)[0];
        var f=rider.Field!;
        f.Horse=100;
        var wing=s.MusterWing(0,[rider.Id],3,"Charge")!;
        f.UnderOrders=true;
        wing.Action=Manoeuvre.Charge;
        var spear=s.Battalion(1,1,p+new Point(0,5),UnitKind.Spearman)[0];
        s._steps.Add(spear);
        var before=spear.Position;
        spear.Position=p+new Point(0,1);
        s._steps.Moved(spear,before);
        f.Facing=new(0,1);
        f.Momentum=.45f;
        rider.TrafficWait=1;
        s.State.Tick=1;
        s.RiderStep(rider,f,p-new Point(0,.44f));
        ExpectField(f.Momentum==.45f,"Partial final stride erased contact momentum");
        s.State.Tick=rules.TickRate/2;
        rider.TrafficWait=rules.TickRate/2;
        s.RiderStep(rider,f,p);
        ExpectField(f.Momentum<.38f,"Carried charge through another attack interval");
        f.Horse=1;
        long blocked=f.Stagger=s.Tick+rules.TickRate*2;
        s.Wound(spear,rider,spear.Position,10,false);
        ExpectField(f.Dismounted && f.Stagger==blocked,"Losing the mount shortened stagger");
        Console.WriteLine("PASS moving shield after reload, collision-shortened stride, charge expiry and dismount");
    }

    private static void VerifyCombatCells()
    {
        foreach(int centre in new[]{0,4})
        {
            var index=new SpatialIndex<int>(12,centre);
            for(int pass=0;pass<2;pass++)
            {
                index.Clear();
                for(int i=0;i<500;i++)
                    index.Add(new Point((17*i%19-9)*6,(23*i%25-12)*6),i+pass);
                foreach(float x in new[]{-48,-12,-.001f,0,12,48,61})
                foreach(float range in new[]{0,1.6f,3.5f,12,33})
                {
                    var p=new Point(x,-x);
                    List<int> visited=[];
                    foreach(var cell in index.NearbyCells(p,range))
                    foreach(int id in cell)visited.Add(id);
                    ExpectField(index.Around(p,range).SequenceEqual(visited),"Changed combat target order");
                }
            }
        }
        Console.WriteLine("PASS combat target order across sparse, dense and recycled spatial cells");
    }

    private static void VerifyInitiative(Balance rules)
    {
        var s=FieldTest(rules);
        var p=s.State.Nations[0].Capital+new Point(0,17);
        var a=s.Battalion(0,1,p,UnitKind.Infantry)[0];
        var b=s.Battalion(1,1,p+new Point(0,1),UnitKind.Infantry)[0];
        var replay=Load(rules,s.Save());
        int earlier=0;
        bool Duel(Simulation world,int pulse)
        {
            world.State.Tick=pulse*Math.Max(1,rules.TickRate/2);
            var first=world.State.Citizens[a.Id];
            var second=world.State.Citizens[b.Id];
            foreach(var c in new[]{first,second})
            {
                c.Health=1;
                c.DeathCause=null;
                c.NextAttack=0;
                c.Fatigue=0;
                c.Activity=Activity.Guarding;
                c.Field=new(){Facing=new(0,c==first?1:-1)};
            }
            world.RefreshPeople();
            world.ResolveCombat();
            ExpectField((first.Health>0)!=(second.Health>0),"Expected one lethal first strike");
            return first.Health>0;
        }
        for(int pulse=1;pulse<=128;pulse++)
        {
            bool won=Duel(s,pulse);
            ExpectField(won==Duel(replay,pulse),"Reload changed initiative");
            if(won)earlier++;
        }
        ExpectField(earlier is >=40 and <=88,"Biased combat initiative "+earlier+"/128");
        Console.WriteLine($"PASS equal duels by recruitment order {earlier}/{128-earlier}, identical after reload");
    }

    private static void VerifyLaunchDefence(Balance rules)
    {
        var s=FieldTest(rules,2,10);
        var p=s.State.Nations[0].Capital+new Point(0,11);
        var shooter=s.Battalion(0,1,p,UnitKind.Archer)[0];
        var target=s.Battalion(1,1,p+new Point(0,8),UnitKind.Infantry)[0];
        target.Kit=new(){Equipped="plated-armour"};
        shooter.Field!.Weapon=FieldWeapon.Crossbow;
        s.FireMissile(shooter,target,target.Position,10);
        shooter.Field.Weapon=FieldWeapon.Longbow;
        s.FireMissile(shooter,target,target.Position,10);
        var restored=Load(rules,s.Save());
        var flights=restored.FieldArmy.Missiles;
        ExpectField(flights.Count==2 && flights[0].PiercingBolt==true && flights[1].PiercingBolt==false,
            "Launch penetration lost on reload");
        var archer=restored.State.Citizens[shooter.Id];
        var guard=restored.State.Citizens[target.Id];
        float armour=Arm(guard)!.Armour;
        ExpectField(armour>0,"Defence fixture had no armour");
        void Check(Missile flight,bool bolt,string message)
        {
            float health=guard.Health;
            restored.ResolveMissile(flight);
            float expected=10*(1-armour*(bolt?.54f:1));
            ExpectField(Math.Abs(health-guard.Health-expected)<.001f,message);
            guard.Health=health;
        }
        Check(flights[0],true,"Changing to bow weakened a bolt already in flight");
        archer.Field!.Weapon=FieldWeapon.Crossbow;
        Check(flights[1],false,"Changing to crossbow strengthened an arrow already in flight");
        Check(flights[0] with {PiercingBolt=null},true,"Legacy flight lost the available shooter's weapon");
        restored.State.Citizens.Remove(archer.Id);
        Check(flights[0],true,"Bolt bypassed armour after shooter death");
        Check(flights[1],false,"Arrow bypassed armour after shooter death");
        Check(flights[1] with {PiercingBolt=null},false,"Unknown legacy shooter bypassed armour");
        Console.WriteLine("PASS armour and launch weapon after refit, shooter removal, reload and legacy flights");
    }

    private static void VerifyGunMinimum(Balance rules)
    {
        foreach(bool grouped in new[]{false,true})
        {
            var s=FieldTest(rules,2,10);
            var p=s.State.Nations[0].Capital+new Point(0,11);
            var gunner=s.Battalion(0,1,p,UnitKind.Archer)[0];
            gunner.Kit=new(){Equipped="field-cannons"};
            var close=s.Battalion(1,1,p+new Point(0,3),UnitKind.Infantry)[0];
            var far=s.Battalion(1,1,p+new Point(0,8),UnitKind.Infantry)[0];
            close.Stance=far.Stance=SoldierStance.Passive;
            if(grouped)
            {
                var wing=s.MusterWing(0,[gunner.Id],7,"Battery")!;
                gunner.Field!.UnderOrders=true;
                wing.Fire=FireRule.Free;
            }
            else gunner.Field=null;
            s.State.Tick=rules.TickRate*3;
            s.FieldArmy.Rules.Projectiles=false;
            float hp=close.Health,rear=far.Health;
            ExpectField(!s.InArc(gunner,close.Position,true) && s.InArc(gunner,p+new Point(0,5),true),
                "Artillery minimum boundary, grouped="+grouped);
            s.ResolveCombat();
            ExpectField(gunner.ShotsUsed==1 && close.Health==hp && far.Health<rear,
                "Near contact masked a legal target, grouped="+grouped);
            close.Position=p+new Point(0,1);
            s.RefreshPeople();
            gunner.NextAttack=0;
            s.ResolveCombat();
            ExpectField(gunner.ShotsUsed==1 && close.Health<hp,
                "Point-blank attack did not use the sidearm, grouped="+grouped);
        }
        Console.WriteLine("PASS solo and grouped gun minimum, target acquisition through dead ground and close defence");
    }

    private static void VerifyBatteryCrew(Balance rules)
    {
        var s=FieldTest(rules,2,10);
        var p=s.State.Nations[0].Capital+new Point(0,11);
        var cannon=s.Battalion(0,1,p,UnitKind.Archer)[0];
        cannon.Kit=new(){Equipped="field-cannons"};
        var helpers=s.Battalion(0,2,p-new Point(0,1.5f),UnitKind.Infantry);
        var battery=s.DeployTest([cannon,..helpers],Formation.Line,Manoeuvre.Stop,p);
        var target=s.Battalion(1,3,p+new Point(0,8),UnitKind.Infantry)[1];
        s.SetFire(battery,FireRule.Hold);
        s.FieldSeconds(3);
        battery.DrillMode=BatteryDrill.FullCrew;
        helpers[1].Field!.Routed=true;
        ExpectField(s.OrderBombardment(battery,target.Position)!=null,"Gun accepted a routed loader");
        helpers[1].Field!.Routed=false;
        var refusal=s.OrderBombardment(battery,target.Position);
        ExpectField(refusal==null,"Battery refused full crew "+refusal+" "+s.BatteryReadiness(battery));
        s.FieldSeconds(1);
        ExpectField(cannon.ShotsUsed==1 && helpers.All(h=>h.Field!.GunCrew==cannon.Id && h.Field.LoaderUntil>s.Tick),
            "Crew did not load together "+s.BatteryReadiness(battery));
        var copy=Load(rules,s.Save());
        ExpectField(copy.FieldArmy.Wings[battery.Id].DrillMode==BatteryDrill.FullCrew &&
            helpers.All(h=>copy.OnLoadingDuty(copy.State.Citizens[h.Id])),"Loader duty lost on save");
        var second=s.Battalion(0,1,p+new Point(0,1),UnitKind.Archer)[0];
        second.Kit=new(){Equipped="field-cannons"};
        ExpectField(!s.PrepareCrew(second,battery,5,out _),"Two guns claimed the same crew");
        battery.DrillMode=BatteryDrill.GunnerOnly;
        ExpectField(helpers.All(h=>!s.OnLoadingDuty(h)) && s.PrepareCrew(cannon,battery,5,out var solo) && solo==5,"Solo crew");
        battery.DrillMode=BatteryDrill.Automatic;
        ExpectField(s.PrepareCrew(cannon,battery,5,out var assisted) && Math.Abs(assisted-3.4f)<.01f,"Crew bonus");
        Console.WriteLine("PASS artillery crews, routing, simultaneous claims, save, solo and assisted reloading");
    }

    private static void VerifyFriendlyFire(Balance rules)
    {
        var s=FieldTest(rules);
        var p=s.State.Nations[0].Capital+new Point(0,15);
        var shooter=s.Battalion(0,1,p,UnitKind.Archer)[0];
        shooter.Field!.Weapon=FieldWeapon.Crossbow;
        var friend=s.Battalion(0,1,p+new Point(3,5),UnitKind.Infantry)[0];
        var target=s.Battalion(1,1,p+new Point(0,10),UnitKind.Archer)[0];
        s.FieldArmy.Rules.FriendlyFire=true;
        ExpectField(s.FriendlyLane(shooter,target.Position),"Initial lane obstructed");
        float hp=friend.Health,rear=target.Health;
        s.FireMissile(shooter,target,target.Position,12);
        friend.Position=p+new Point(0,5);
        s.RefreshPeople();
        s.FieldArmy.Rules.FriendlyFire=false;
        var copy=Load(rules,s.Save());
        copy.ResolveMissile(copy.FieldArmy.Missiles.Single());
        ExpectField(copy.State.Citizens[friend.Id].Health<hp && copy.State.Citizens[target.Id].Health==rear &&
            copy.State.ActiveBattles.Count==0,"Friendly interception or in-flight save");
        s=FieldTest(rules,2,10);
        p=s.State.Nations[0].Capital+new Point(0,11);
        shooter=s.Battalion(0,1,p,UnitKind.Archer)[0];
        shooter.Kit=new(){Equipped="field-cannons"};
        target=s.Battalion(1,1,p+new Point(0,8),UnitKind.Infantry)[0];
        friend=s.Battalion(0,1,p+new Point(1,8),UnitKind.Infantry)[0];
        friend.Health=1;
        s.FieldArmy.Rules.Projectiles=false;
        s.FireMissile(shooter,null,target.Position,10);
        ExpectField(friend.Health==1 && target.Health<rules.Units[UnitKind.Infantry].Health,"Default blast protection");
        s.FieldArmy.Rules.FriendlyFire=true;
        s.FireMissile(shooter,null,target.Position,10);
        var battle=s.State.ActiveBattles.Values.Single();
        var side=battle.First.Nation==0?battle.First:battle.Second;
        ExpectField(friend.Health<=0 && friend.DeathCause=="Friendly fire" && friend.FinalBattle==battle.Id &&
            side.FriendlyHits==1 && side.FriendlyDeaths==1 && side.MilitaryLosses==1 && side.MissileHits==2,
            "Friendly splash or duplicate combat credit");
        Console.WriteLine("PASS optional friendly fire, interception, in-flight save, immediate area fire and reported losses");
    }

    private static void VerifyFieldOrdersAndAge(Balance rules)
    {
        var s=FieldTest(rules,2,3);
        var n=s.State.Nations[0];
        Point p=n.Capital+new Point(0,15);
        var scout=s.Battalion(0,1,p,UnitKind.Scout)[0];
        var guard=s.Battalion(0,1,p+new Point(0,2),UnitKind.Infantry)[0];
        s.AddBuilding(0,BuildingKind.Barracks,p-new Point(0,7),1);
        ExpectField(s.TrainMount(guard)!=null && s.TrainMount(scout)==null,"Bronze mounted role restriction");
        s.FieldSeconds((int)Math.Ceiling(s.Rules.SecondsPerDay)+1);
        ExpectField(Rider(scout),"Bronze scout did not finish training");
        var w=s.DeployTest([scout],Formation.Wedge,Manoeuvre.Stop,scout.Position);
        w.PaceOrder=FieldPaceOrder.Walk;
        float walk=s.MoveSpeed(scout);
        w.PaceOrder=FieldPaceOrder.DoubleTime;
        ExpectField(s.MoveSpeed(scout)>walk*1.5f,"Pace order ineffective");
        scout.Field!.Momentum=1;
        s.FieldArmy.Rules.Momentum=0;
        ExpectField(s.ContactDamage(scout,guard,10)==10 && guard.Field!.Recoil==default,"Disabled momentum caused displacement");
        s.FieldArmy.Rules.Stamina=0;
        ExpectField(s.Exertion(4)==0,"Disabled exertion");
        var loaded=Load(rules,s.Save());
        ExpectField(loaded.FieldArmy.Wings[w.Id].PaceOrder==FieldPaceOrder.DoubleTime && loaded.FieldArmy.Rules.Stamina==0,"Pace or campaign settings lost");
        Console.WriteLine("PASS Bronze scout eligibility, movement pace, disabled momentum and exertion, settings reload");
    }

    private static void VerifyScreen(Balance rules)
    {
        var s=FieldTest(rules);
        var p=s.State.Nations[0].Capital+new Point(0,15);
        var gunner=s.Battalion(0,1,p,UnitKind.Archer)[0];
        var friend=s.Battalion(0,1,p+new Point(0,5),UnitKind.Infantry)[0];
        var front=s.Battalion(1,1,p+new Point(0,9),UnitKind.Infantry)[0];
        var rear=s.Battalion(1,1,p+new Point(0,10),UnitKind.Archer)[0];
        front.Field!.ShieldUp=true;
        gunner.Field!.Weapon=FieldWeapon.Crossbow;
        ExpectField(!s.FriendlyLane(gunner,rear.Position),"Crossbow shot through friend");
        gunner.Field.Weapon=FieldWeapon.Longbow;
        ExpectField(s.FriendlyLane(gunner,rear.Position),"Indirect flight over allies");
        friend.Position+=new Point(3,0);
        gunner.Field.Weapon=FieldWeapon.Crossbow;
        s.FieldArmy.Rules.Projectiles=false;
        float hp=rear.Health,guard=front.Health;
        s.FireMissile(gunner,rear,rear.Position,10);
        ExpectField(rear.Health==hp && front.Health<guard && s.FieldArmy.Missiles.Count==0,"Actual shield interception");
        front.Field.Facing=new(0,1);
        s.FieldArmy.Rules.Projectiles=true;
        s.FireMissile(gunner,rear,rear.Position,10);
        ExpectField(rear.Health==hp&&s.FieldArmy.Missiles.Count==1,"Missile impact was instant");
        s.FieldSeconds(1);
        ExpectField(rear.Health<hp,"Rear-facing shield still intercepted");
        s=FieldTest(rules);
        gunner=s.Battalion(0,1,p,UnitKind.Archer)[0];
        gunner.Field!.Weapon=FieldWeapon.Longbow;
        rear=s.Battalion(1,1,p+new Point(0,10),UnitKind.Archer)[0];
        rear.Path.Add(rear.Position+new Point(5,0));
        var launches=new List<CombatStrike>();
        s.Strike+=launches.Add;
        s.FireMissile(gunner,rear,rear.Position,10);
        var missile=s.FieldArmy.Missiles.Single();
        var shown=launches.Single();
        ExpectField(missile.To.X>rear.Position.X && missile.Arc>0 && shown.To==missile.To && shown.Flight==missile,
            "Presentation lost missile lead, trajectory or impact tick");
        s=FieldTest(rules,2,1);
        var levy=s.Battalion(0,1,s.State.Nations[0].Capital+new Point(0,15),UnitKind.Spearman)[0];
        ExpectField(s.WeaponProblem(levy,FieldWeapon.Pike)?.StartsWith("Research")==true,"Age research bypass");
        Console.WriteLine("PASS fire lanes, arcing and flat shots, moving missile, lead presentation, shield interception, direction and research gate");
    }
}
