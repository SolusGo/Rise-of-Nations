namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void ConfirmAgeCase(bool ok,string issue)
    {
        if(!ok)throw new InvalidOperationException("Ages integration · "+issue);
    }
    internal static void CheckConnections(Balance rules,int seed,Action<Simulation,string> capture)
    {
        CheckInterchange(rules,seed,capture);
        CheckBattery(rules,seed,capture);
        CheckCoalition(rules,seed,capture);
        CheckRadar(rules,seed,capture);
        CheckDistrictAdvice(rules,seed);
        foreach(bool local in new[]{true,false})foreach(bool automatic in new[]{true,false})CheckShore(rules,seed,local,automatic);
    }

    private static void CheckShore(Balance rules,int seed,bool local,bool automatic)
    {
        var w=New(rules,seed,world:new(Nations:1,LocalStores:local,Geography:Geography.IslandRealms,Ages:new(2,Cost:.25f)));
        var n=w.State.Nations[0];
        var hall=w.State.Buildings.Values.Single();
        var gate=w.AddBuilding(0,BuildingKind.Gate,w.BuildingEntrance(hall),1);
        if(!gate.GateClosed)w.ToggleGate(0,gate.Id);
        n.Research.Completed.Add("reed-boats");
        n.Stock[(int)Resource.Food]=0;
        if(local)hall.Inventory![(int)Resource.Food]=0;
        var k=w.Studies(0);
        if(k.Lead!=0)w.Release(w.State.Citizens[k.Lead]);
        k.Lead=0;k.Site=0;
        k.Management=automatic?StudyManagement.Automatic:StudyManagement.Manual;
        ConfirmAgeCase(w.PlanStudy(0,"cultivation"),"opening plan");
        var issue=w.AppointLearner(0,0,hall.Id);
        ConfirmAgeCase(issue?.Contains("entrance")==true,"obstructed Hearth was staffed");
        w.ReviewProgression(n);
        ConfirmAgeCase(w.ResearchStaff(0,1)==0&&k.Lead==0,"automated staffing ignored gate");
        w.ToggleGate(0,gate.Id);
        if(automatic)w.ReviewProgression(n);
        else ConfirmAgeCase(w.AppointLearner(0)==null,"manual staff");
        ConfirmAgeCase(k.Lead>0,"reopening faculty");
        var coast=Enumerable.Range(1,40000).Select(i=>Point.Polar(i*2.399f,MathF.Sqrt(i)*w.Terrain.Half/201))
            .First(p=>w.Terrain.Walkable(p)&&w.Terrain.Walkable(p+new Point(0,3.65f))&&p.DistanceTo(hall.Position)>20&&
                w.Berth(p) is Point berth&&Enumerable.Range(0,16).Any(i=>w.Water.Clear(berth,berth+Point.Polar(i*MathF.Tau/16,8))));
        var beach=w.AddBuilding(0,BuildingKind.TownHall,coast,1);
        var worker=w.State.Citizens.Values.First(c=>c.Id!=k.Lead);
        worker.Position=coast;worker.Workplace=beach.Id;worker.Activity=Activity.Working;
        w._people.Add(coast,worker);
        var landing=w.AddBuilding(0,BuildingKind.Gate,w.BuildingEntrance(beach),1);
        if(!landing.GateClosed)w.ToggleGate(0,landing.Id);
        var gold=n.Amount(Resource.Gold);
        ConfirmAgeCase(w.SendSurface(0,beach.Id,beach.Id,"reed-boats")!=null&&n.Amount(Resource.Gold)==gold,"blocked shore charged");
        w.ToggleGate(0,landing.Id);
        beach.Design!.Dispatch=automatic;
        if(automatic)w.SurfaceDay(n,[beach]);
        else ConfirmAgeCase(w.SendSurface(0,beach.Id,beach.Id,"reed-boats")==null,"manual launch");
        ConfirmAgeCase(k.Trips.Count==1&&n.Amount(Resource.Gold)==gold-1,"departure");
        w.ToggleGate(0,landing.Id);
        for(int i=0;i<150;i++)w.SurfaceTraffic();
        ConfirmAgeCase(k.Trips.Single() is {Stranded:true,Load:5}&&n.Amount(Resource.Food)==0,"landing bypassed barrier");
        var copy=Load(rules,w.Save());
        foreach(var s in new[]{w,copy})
        {
            s.ToggleGate(0,landing.Id);
            for(int i=0;i<18;i++)s.SurfaceTraffic();
        }
        ConfirmAgeCase(w.Save()==copy.Save()&&n.Amount(Resource.Food)==5&&k.Trips.Count==0,"resuming blocked shore landing");
        for(int i=0;i<500&&!n.Research.Completed.Contains("cultivation");i++)w.Advance();
        ConfirmAgeCase(n.Research.Completed.Contains("cultivation"),"lesson failed after gates reopened");
        Console.WriteLine($"Shore recovery through two blocked entrances, local={local}, automatic={automatic}.");
    }
    private static void CheckDistrictAdvice(Balance rules,int seed)
    {
        var w=New(rules,seed,world:new(Nations:1,Seasons:true,LocalStores:true,Ages:new(13)),allComputer:true);
        var n=w.State.Nations[0];var seat=w.State.Buildings.Values.First();
        var stock=w.AddBuilding(0,BuildingKind.Warehouse,n.Capital+new Point(0,-9),1);
        var office=w.AddBuilding(0,BuildingKind.CivicOffice,n.Capital+new Point(8,5),1);
        var station=w.AddBuilding(0,BuildingKind.FreightStation,n.Capital+new Point(16,7),1);
        foreach(var site in new[]{station,office})
        {
            var c=w.AddCitizen(0,site.Position,30);c.Activity=Activity.Working;c.Workplace=site.Id;w._people.Add(c.Position,c);
        }
        foreach(var (material,qty) in new[]{(Resource.Iron,8),(Resource.Wood,32)})
        {
            stock.Inventory??=new float[Nation.ResourceCount];
            stock.Inventory[(int)material]=qty;n.Stock[(int)material]+=qty;
        }
        var carrier=w.AddCitizen(0,stock.Position,22);
        carrier.Supply=new(){Source=stock.Id,Site=station.Id,Material=Resource.Wood,Quantity=3};
        ConfirmAgeCase(w.InventoryReservations(stock).Single().Contains("#"+station.Id)&&w.FactoryStock(stock,Resource.Wood)==29,
            "indexed reservation");
        carrier.Supply.Collected=true;
        ConfirmAgeCase(!w.InventoryReservations(stock).Any(),"phantom reservation");
        carrier.Supply=null;
        n.Research.Completed.Remove("public-accounts");
        float gross=w.StudyAdministrationCost(0);
        n.Research.Completed.Add("public-accounts");
        ConfirmAgeCase(w.StudyAdministrationCost(0)==gross*.8f,"missing audit");
        office.Design!.Paused=true;
        ConfirmAgeCase(w.StudyAdministrationCost(0)==gross,"audit at suspended office");
        office.Design.Paused=false;
        var spring=w.SeasonalGrowth(seat.Position,Season.Spring);
        ConfirmAgeCase(spring==w.CropWeather(seat.Position)&&spring>w.SeasonalGrowth(seat.Position,Season.Winter),"season window");
        n.Administration.Paused=true;
        w.ServiceDay(n);
        ConfirmAgeCase(station.Design!.Order=="","AI ignored global pause");
        n.Administration.Paused=false;
        w.ServiceDay(n);
        ConfirmAgeCase(station.Design.Order=="telegraph"&&station.Design.Steps==1,"AI station dispatch "+station.Design.Block);
        w.ServiceDay(n);
        ConfirmAgeCase(office.Design.SignalUntil>w.Day,"AI line completion");
        Console.WriteLine("AI respected the pause, wired an office in two shifts and paid for the line. Reservations, audit and sowing windows passed.");
    }

    private static void CheckCoalition(Balance rules,int seed,Action<Simulation,string> capture)
    {
        var w=New(rules,seed,world:new(Nations:2,Diplomacy:true,Ages:new(11)));
        var n=w.State.Nations[0];
        w.State.Nations[1].Computer=false;
        var pact=w.ProposeTreaty(0,1,TreatyKind.DefensiveAlliance,30);
        ConfirmAgeCase(pact.Offer!=null&&w.AnswerTreaty(1,pact.Offer.Id,true)==null,pact.Problem??"alliance");
        var at=n.Capital+new Point(0,9);
        var post=w.AddBuilding(0,BuildingKind.Barracks,at+new Point(-6,0),1);
        Citizen Rank(int owner,int col,int row,UnitKind role,string kit="")
        {
            var c=w.AddCitizen(owner,at+new Point((col-2)*1.35f,row*1.45f),32);
            c.Experience=65;c.ServiceDays=40;c.Unit=role;c.Activity=Activity.Guarding;
            c.Order=Order.Hold;c.OrderPoint=c.Position;
            if(kit!="")c.Kit=new(){Equipped=kit};
            w._people.Add(c.Position,c);
            return c;
        }
        var veterans=Enumerable.Range(0,5).Select(i=>Rank(0,i,0,UnitKind.Archer)).ToArray();
        var company=w.FormCompany(0,veterans.Select(c=>c.Id),"First Rifles")!;
        var allies=Enumerable.Range(0,5).Select(i=>Rank(1,i,2,UnitKind.Infantry,"spearcraft")).ToArray();
        var friends=w.FormCompany(1,allies.Select(c=>c.Id),"Harbour Guard")!;
        Rank(0,1,1,UnitKind.FlagBearer);Rank(1,3,1,UnitKind.FlagBearer);
        foreach(var item in Enum.GetValues<Resource>())n.Stock[(int)item]=160;
        var kit=AgeBook.Current.Armaments.Single(a=>a.Id=="rifling");
        var records=veterans.Select(c=>(c.Id,c.PersonalName,c.Home,c.ServiceDays,c.Experience,c.Health,c.Company)).ToArray();
        capture(w,"allies-before");
        foreach(var c in veterans)ConfirmAgeCase(w.BeginRefit(0,c,kit),"rifle training");
        var restored=Load(rules,w.Save());
        for(int i=0;i<kit.Days*w.Rules.SecondsPerDay;i++)
        {
            w.State.Tick+=rules.TickRate;restored.State.Tick+=rules.TickRate;
            foreach(var c in veterans){w.ServiceEquipment(c);restored.ServiceEquipment(restored.State.Citizens[c.Id]);}
        }
        ConfirmAgeCase(veterans.All(c=>Arm(c)==kit&&c.Company==company.Id)&&allies.All(c=>c.Kit!.Equipped=="spearcraft"&&c.Company==friends.Id)&&
            w.LiveTreaties(0,1,TreatyKind.DefensiveAlliance).Any()&&w.Save()==restored.Save()&&
            records.SequenceEqual(veterans.Select(c=>(c.Id,c.PersonalName,c.Home,c.ServiceDays,c.Experience,c.Health,c.Company))),"coalition identities or training");
        capture(w,"allies-after");
        Console.WriteLine($"Five veterans including {veterans[2].PersonalName} #{veterans[2].Id} retrained. Five allied spear guards retained their equipment.");
    }

    private static void CheckRadar(Balance rules,int seed,Action<Simulation,string> capture)
    {
        var w=New(rules,seed,world:new(Nations:2,Ages:new(14)));
        var n=w.State.Nations[0];var start=n.Capital+new Point(7,2);
        Building Staff(int owner,BuildingKind kind,Point p)
        {
            var site=w.AddBuilding(owner,kind,p,1);
            var c=w.AddCitizen(owner,p,25);
            c.Workplace=site.Id;c.Activity=Activity.Working;w._people.Add(p,c);
            return site;
        }
        var origin=Staff(0,BuildingKind.Airfield,start);
        var other=Staff(0,BuildingKind.Airfield,start+new Point(-14,5));
        var near=Point.Lerp(start,default,.25f);
        if(near.DistanceTo(start)<15||near.DistanceTo(start)>45)near=start+new Point(22,0);
        var tower=Staff(1,BuildingKind.Watchtower,near);
        tower.Design!.PoweredUntil=10;
        var enemy=w.AddCitizen(1,near,30);enemy.Unit=UnitKind.Infantry;w._people.Add(near,enemy);
        float hp=enemy.Health;
        var wing=new AirStation{Base=origin.Id,Plane=true};w.Studies(0).Aviation.Add(wing);
        n.Stock[(int)Resource.Fuel]=1;
        ConfirmAgeCase(w.LaunchAir(0,origin.Id)!=null&&n.Amount(Resource.Fuel)==1,"short patrol fuel");
        n.Stock[(int)Resource.Fuel]=2;
        var error=w.LaunchAir(0,origin.Id);
        ConfirmAgeCase(error==null&&n.Amount(Resource.Fuel)==0&&wing.Flight?.Enemy==enemy.Id,error??"strike target");
        void Fly(Simulation game,int count)
        {
            for(int i=0;i<count;i++){game.State.Tick++;game.AirTraffic();}
        }
        var offline=Load(rules,w.Save());
        offline.State.Buildings[tower.Id].Design!.PoweredUntil=0;
        Fly(offline,100);
        ConfirmAgeCase(offline.State.Citizens[enemy.Id].Health<hp,"unpowered radar intercepted a sortie");
        for(int i=0;i<60&&wing.Flight is {Damaged:false};i++)Fly(w,1);
        ConfirmAgeCase(wing.Flight is {Damaged:true,Returning:true}&&enemy.Health==hp,"powered radar failed");
        capture(w,"interception");
        var copy=Load(rules,w.Save());
        foreach(var game in new[]{w,copy})
        {
            game.State.Buildings[origin.Id].Health=0;
            Fly(game,90);
        }
        ConfirmAgeCase(w.Save()==copy.Save()&&w.Wing(0,other.Id) is {Plane:true,Flight:null} diverted&&diverted.ReadyDay>=4&&
            w.Studies(0).Aviation.Count(a=>a.Plane)==1&&enemy.Health==hp,"interception cooldown or diversion");
        Console.WriteLine("Radar test passed. Low fuel blocked launch, powered interception saved the target and the damaged plane diverted once.");
    }

    private static void CheckBattery(Balance rules,int seed,Action<Simulation,string> capture)
    {
        var w=CheckAmmunition(rules,seed,true);
        var gun=w.State.Citizens.Values.Single(c=>c.Kit?.Equipped=="industrial-artillery");
        Point at=gun.Position;
        var direction=Enumerable.Range(0,32).Select(i=>Point.Polar(i*MathF.Tau/32,1))
            .First(p=>w.Terrain.Walkable(at-p*5)&&w.Terrain.Walkable(at-p*16)&&
                w.Terrain.Walkable(at+p*10)&&w.Terrain.Walkable(at+p*17)&&
                w.ShotClear(at,at+p*10)&&w.TravelRoute(at+p*10,at+p*17,1).Count>0);
        var a=w.AddBuilding(0,BuildingKind.FreightStation,at-direction*5,1);
        var b=w.AddBuilding(0,BuildingKind.FreightStation,at-direction*16,1);
        var line=new RailLine{Id=w.State.NextId++,Nation=0,From=a.Id,To=b.Id,Path=[a.Position,b.Position],
            Length=a.Position.DistanceTo(b.Position),Construction=1,Health=10};
        w.State.Railways.Add(line.Id,line);
        var runner=w.AddCitizen(1,at+direction*10,26);
        runner.Unit=UnitKind.Scout;runner.Stance=SoldierStance.Passive;runner.Activity=Activity.Guarding;
        w._people.Add(runner.Position,runner);
        ConfirmAgeCase(w.Command(1,[runner.Id],Order.Move,at+direction*17,Formation.Line)==1,"runner");
        gun.NextAttack=0;gun.Stance=SoldierStance.Defend;gun.Kit!.LastMove=w.Tick-4*w.Rules.TickRate;
        ConfirmAgeCase(!w.ArtilleryReady(gun),"broken rails supported artillery");
        line.Health=100;line.Closed=true;
        int shots=0;
        w.Strike+=s=>{if(s.Attacker==gun.Id&&s.Defender==runner.Id&&s.Ranged)shots++;};
        var start=runner.Position;
        float hp=runner.Health;
        w.ResolveCombat();
        ConfirmAgeCase(!w.ArtilleryReady(gun)&&shots==0&&gun.ShotsUsed==0,"fired on a closed line");
        var replay=Load(rules,w.Save());
        for(int i=0;i<3;i++){w.Advance();replay.Advance();}
        ConfirmAgeCase(runner.Moving&&runner.Position!=start&&shots==0,"target or battery moved incorrectly");
        line.Closed=false;replay.State.Railways[line.Id].Closed=false;
        w.ResolveCombat();replay.ResolveCombat();
        ConfirmAgeCase(shots==1&&runner.Health<hp&&gun.ShotsUsed==1&&w.Save()==replay.Save(),
            $"restored rail shots={shots} hp={runner.Health} spent={gun.ShotsUsed} replay={w.Save()==replay.Save()}");
        capture(w,"battery");
        Console.WriteLine("Howitzer withheld fire without rail support and fired once at a moving scout after reconnection.");
    }

    private static void CheckInterchange(Balance rules,int seed,Action<Simulation,string> capture)
    {
        var w=New(rules,seed,world:new(Nations:1,LocalStores:true,Ages:new(13)));
        var n=w.State.Nations[0];
        var coast=Enumerable.Range(1,40000)
            .Select(i=>Point.Polar(i*2.399f,MathF.Sqrt(i)*w.Terrain.Half/201))
            .First(p=>w.Terrain.Walkable(p)&&w.Berth(p)!=null&&
                Enumerable.Range(0,49).All(i=>w.Terrain.Walkable(p+new Point(i,0))&&w.Terrain.Walkable(p+new Point(i,5))));
        Building TerminalAt(BuildingKind kind,float x,float z=0)
        {
            var b=w.AddBuilding(0,kind,coast+new Point(x,z),1);
            var employee=w.AddCitizen(0,b.Position,26);
            employee.Activity=Activity.Working;employee.Workplace=b.Id;
            w._people.Add(b.Position,employee);
            b.Inventory??=new float[Nation.ResourceCount];
            return b;
        }
        var dock=TerminalAt(BuildingKind.Dock,0);
        var a=TerminalAt(BuildingKind.FreightStation,12);
        var b=TerminalAt(BuildingKind.FreightStation,34);
        var office=TerminalAt(BuildingKind.CivicOffice,24,9);
        var target=TerminalAt(BuildingKind.Warehouse,46);
        var sites=new[]{dock,a,b,office,target};
        void Stock(Building site,Resource r,int amount)
        {
            site.Inventory![(int)r]+=amount;n.Stock[(int)r]+=amount;
        }
        Stock(a,Resource.Fuel,5);Stock(b,Resource.Fuel,5);
        Stock(a,Resource.Wood,4);Stock(a,Resource.Iron,3);
        var rail=new RailLine{Id=w.State.NextId++,Nation=0,From=a.Id,To=b.Id,Path=[a.Position,b.Position],
            Length=a.Position.DistanceTo(b.Position),Construction=1};
        w.State.Railways.Add(rail.Id,rail);
        var train=new FreightTrain{Id=w.State.NextId++,Line=rail.Id,Material=Resource.Food};
        w.State.Trains.Add(train.Id,train);
        var wire=Works.Single(o=>o.Study=="telegraph");
        var problem=w.OrderWorks(0,a,wire);
        ConfirmAgeCase(problem==null,problem??"telegraph");
        for(int i=0;i<wire.Days;i++)w.ServiceDay(n);
        ConfirmAgeCase(office.Design!.SignalUntil>w.Day&&b.Design!.SignalUntil>w.Day,"wire not connected");
        var road=Enumerable.Range(0,8).Select(i=>w.AddBuilding(0,BuildingKind.Road,
            Point.Lerp(w.RoadApron(b),w.RoadApron(target),i/7f),1)).ToArray();
        Stock(dock,Resource.Food,40);
        float food=n.Amount(Resource.Food),gold=n.Amount(Resource.Gold),fuel=n.Amount(Resource.Fuel);
        dock.Design!.Dispatch=true;
        rail.Closed=true;
        ConfirmAgeCase(w.SendSurface(0,dock.Id,a.Id,"intermodal-ports")!=null&&n.Amount(Resource.Gold)==gold,"closed rail charged");
        rail.Closed=false;
        w.SurfaceDay(n,sites);
        ConfirmAgeCase(w.Studies(0).Trips.SingleOrDefault() is {Service:"intermodal-ports",Load:24},"unserved port");
        for(int i=0;i<24;i++)w.SurfaceTraffic();
        var interrupted=Load(rules,w.Save());
        interrupted.State.Buildings[a.Id].Design!.Paused=true;
        for(int i=0;i<180;i++){w.SurfaceTraffic();interrupted.SurfaceTraffic();}
        ConfirmAgeCase(interrupted.Studies(0).Trips.Count==0&&interrupted.LocalStock(interrupted.State.Buildings[dock.Id],Resource.Food)==40&&
            interrupted.State.Nations[0].Amount(Resource.Food)==food,"interrupted feeder duplicated cargo");
        ConfirmAgeCase(w.LocalStock(a,Resource.Food)==24&&n.Amount(Resource.Food)==food,"rail staging");
        w.DispatchTrains();
        ConfirmAgeCase(train.Moving&&train.Load==24&&n.Amount(Resource.Food)==food-24,"train pickup");
        w.AdvanceTrains();
        var copy=Load(rules,w.Save());
        var notices=new List<Notice>();
        w.Notified+=notices.Add;
        void Receive(Simulation sim)
        {
            for(int i=0;i<32;i++)sim.AdvanceTrains();
            sim.DispatchTrains();
        }
        Receive(w);Receive(copy);
        ConfirmAgeCase(w.Save()==copy.Save()&&train.Delivered==24&&n.Amount(Resource.Fuel)==fuel-2&&
            notices.Any(e=>e.Nation==0&&e.Text.Contains("received 24 Food"))&&office.Design.DispatchOwner==1,"telegraph, fuel or replay");
        capture(w,"dispatch");
        w.SurfaceDay(n,sites);
        ConfirmAgeCase(w.Studies(0).Trips.Count==0,"automatic last mile without consent");
        b.Design!.Dispatch=true;
        w.SurfaceDay(n,sites);
        ConfirmAgeCase(w.Studies(0).Trips.SingleOrDefault() is {Service:"freight-brokers",Load:8},"last mile dispatch");
        for(int i=0;i<19;i++)w.SurfaceTraffic();
        var blocked=Load(rules,w.Save());
        blocked.State.Buildings[road[4].Id].Health=0;blocked.State.RoadRevision++;
        var replay=Load(rules,blocked.Save());
        for(int i=0;i<200;i++){blocked.SurfaceTraffic();replay.SurfaceTraffic();w.SurfaceTraffic();}
        ConfirmAgeCase(w.LocalStock(target,Resource.Food)==8&&w.LocalStock(b,Resource.Food)==16&&n.Amount(Resource.Gold)==gold-3&&
            blocked.LocalStock(blocked.State.Buildings[b.Id],Resource.Food)==24&&blocked.Save()==replay.Save()&&
            w.Studies(0).Trips.Count==0&&blocked.Studies(0).Trips.Count==0&&blocked.State.Nations[0].Amount(Resource.Food)==food&&
            blocked.State.Nations[0].Amount(Resource.Gold)==gold-3&&n.Amount(Resource.Food)==food,"delivery, recovery, fee or replay");
        Console.WriteLine("Port to train to road passed. Terminal closure, broken road, return, dispatch receipt, tolls and fuel reconciled.");
    }
}
