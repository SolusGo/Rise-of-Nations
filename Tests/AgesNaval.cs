namespace Sovereign.Core;
public sealed partial class Simulation
{
    internal static void CheckRecruitment(Balance rules,int seed)
    {
        foreach(var (local,islands) in new[]{(false,false),(true,false),(false,true),(true,true)})
        {
            var hostGov=rules.Nations.Governments.First(x=>x.Value.Group==GovernmentGroup.Science).Key;
            var patron=rules.Nations.Defaults[0] with {Government=hostGov,Traits=rules.Nations.Governments[hostGov].Traits.Take(2).ToArray()};
            var sim=New(rules,seed,[patron,rules.Nations.Defaults[1]],new(Nations:2,LocalStores:local,LivingPopulation:true,Diplomacy:true,Geography:islands?Geography.IslandRealms:Geography.ClassicIsland,Ages:new(7)));
            const string topic="seed-exchanges";
            var country=sim.State.Nations[1];
            country.Computer=false;
            var origin=country.Capital;
            var teacher=sim.AddCitizen(1,origin+new Point(0,5),32);
            var child=sim.AddCitizen(1,teacher.Position,6,teacher);
            child.MaturesOn=40;
            var family=new[]{teacher,child};
            foreach(var c in family)c.Home=sim.State.Buildings.Values.First(b=>b.Nation==1&&b.Kind==BuildingKind.TownHall).Id;
            teacher.CareerStudy=new(){Work=85,Field=ResearchField.Agriculture,HigherPay=true};
            country.Research.Completed.Add(topic);
            country.Knowledge!.Credits[topic]=new(){{teacher.Id,12}};
            teacher.Happiness=45;
            var access=sim.ProposeTreaty(1,0,TreatyKind.MilitaryAccess,24).Offer!;
            if(access==null||sim.AnswerTreaty(0,access.Id,true)!=null)throw new InvalidOperationException("Civilian passage");
            // A willing person in a human country must be explicitly released.
            var host=sim.State.Nations[0];
            float gold=host.Amount(Resource.Gold);
            if(sim.OfferScholarPost(0,teacher.Id)==null)throw new InvalidOperationException("Consent ignored");
            teacher.CareerStudy.OfferedUntil=sim.Day+12;
            if(sim.OfferScholarPost(0,teacher.Id)==null||host.Amount(Resource.Gold)!=gold)throw new InvalidOperationException("Salary protection");
            teacher.CareerStudy.HigherPay=false;
            if(local)
            {
                host.Research.Completed.Add("experimental-method");
                host.Research.Completed.Add("visiting-fellows");
            }
            Vessel? ship=null;
            if(islands)
            {
                if(sim.OfferScholarPost(0,teacher.Id,local)==null||host.Amount(Resource.Gold)!=gold)
                    throw new InvalidOperationException("Paid for impossible overland academic move");
                Building Harbour(int owner)
                {
                    var capital=sim.State.Nations[owner].Capital;
                    var beach=Enumerable.Range(0,250).Select(i=>capital+Point.Polar(i*2.399963f,22+MathF.Sqrt(i)*3))
                        .First(p=>sim.Terrain.Walkable(p)&&sim.Berth(p)!=null&&sim.Terrain.Slope(p)<=.4f&&
                            sim.Navigation.Route(capital,p).Count>0);
                    var dock=sim.AddBuilding(owner,BuildingKind.Dock,beach,1);
                    dock.Settlement=sim.CourtSeat(sim.State.Nations[owner])!.Settlement;
                    return dock;
                }
                var from=Harbour(1);
                Harbour(0);
                var crew=Enumerable.Range(0,rules.Vessels[VesselKind.TroopTransport].Crew)
                    .Select(_=>sim.AddCitizen(1,from.Position,28)).ToArray();
                ship=new Vessel {Id=sim.State.NextId++,Nation=1,Kind=VesselKind.TroopTransport,
                    Health=175,HomePort=from.Id,Position=sim.Berth(from.Position)!.Value,Crew=crew.Select(c=>c.Id).ToArray()};
                sim.State.Vessels.Add(ship.Id,ship);
                foreach(var sailor in crew)sailor.Embarked=ship.Id;
                sim.RefreshAssignments();
            }
            var problem=sim.OfferScholarPost(0,teacher.Id,local);
            if(problem!=null||family.Any(c=>c.Migration==null)||host.Amount(Resource.Gold)!=gold-18)
                throw new InvalidOperationException(problem??"Travel payment or family separation");
            for(int i=0;i<9;i++)sim.Advance();
            if(ship!=null)
            {
                for(int i=0;i<600&&teacher.Embarked==0;i++)sim.Advance();
                if(teacher.Embarked!=ship.Id||child.Embarked!=ship.Id||ship.Passengers.Length!=2||
                    teacher.Nation!=1||sim.StaffedTier(teacher)>0||host.Knowledge!.Insights.ContainsKey(topic))
                    throw new InvalidOperationException("Scholar taught overseas or boarded without family");
            }
            var copy=Load(rules,sim.Save());
            for(int i=0;i<2400&&family.Any(c=>c.Migration!=null);i++)sim.Advance();
            while(copy.Tick<sim.Tick)copy.Advance();
            if(sim.Save()!=copy.Save())
            {
                string a=sim.Save(),b=copy.Save();
                int offset=Enumerable.Range(0,Math.Min(a.Length,b.Length)).FirstOrDefault(i=>a[i]!=b[i]);
                throw new InvalidOperationException("Journey diverged at "+offset+" "+a.Substring(Math.Max(0,offset-60),100)+" compared to "+b.Substring(Math.Max(0,offset-60),100));
            }
            if(family.Any(c=>c.Nation!=0||c.Migration!=null||c.Home!=teacher.Home)||
                teacher.Workplace==0||teacher.CareerStudy.Work!=85||country.Knowledge.Credits[topic][teacher.Id]!=12||
                host.Research.Completed.Contains(topic)||!host.Knowledge!.Insights.ContainsKey(topic))
                throw new InvalidOperationException($"Scholar arrival {teacher.Nation}, {teacher.Workplace}, household {child.Nation}, credit {teacher.CareerStudy.Work}, insight {host.Knowledge!.Insights.Count}, replay {sim.Save()==copy.Save()}");
            if(local)
            {
                if(teacher.CareerStudy.VisitEnd!=sim.Day+12)throw new InvalidOperationException("Term begins before arrival");
                for(int i=0;i<13*rules.TickRate*rules.SecondsPerDay&&teacher.CareerStudy.VisitEnd>0;i++)sim.Advance();
                if(teacher.CareerStudy.VisitEnd!=0||host.Knowledge!.Visits!=0)throw new InvalidOperationException("Visiting term did not expire");
            }
            Console.WriteLine($"Scholar and child migrated together, post occupied, insight bounded and original credit retained. Local={local}, islands={islands}.");
        }
    }
    internal static void CheckTradeDeposits(Balance rules,int seed)
    {
        var sim=New(rules,seed,world:new(Nations:2,Ages:new(12),Diplomacy:true));
        var buyer=sim.State.Nations[0];var seller=sim.State.Nations[1];
        var bank=sim.AddBuilding(0,BuildingKind.Bank,buyer.Capital+new Point(8,0),1);
        var clerk=sim.AddCitizen(0,bank.Position,29);
        clerk.Workplace=bank.Id;clerk.Activity=Activity.Working;
        sim._people.Add(clerk.Position,clerk);
        var business=rules.Nations.Governments.First(g=>g.Value.Group==GovernmentGroup.Business).Key;
        buyer.Profile=buyer.Profile! with {Government=business,Traits=rules.Nations.Governments[business].Traits.Take(2).ToArray()};
        buyer.Research.Completed.Add("supplier-credit");
        var sale=new Treaty {Id=77,Proposer=0,Receiver=1,Kind=TreatyKind.IronSupply,Since=sim.Day,Expires=sim.Day+12,Tribute=8};
        sim.State.Treaties.Add(sale.Id,sale);
        float before=buyer.Amount(Resource.Gold),received=seller.Amount(Resource.Gold);
        if(sim.SecurePurchase(0,77)!=null||sim.SecurePurchase(0,77)==null||sale.BalanceDue!=2||
            buyer.Amount(Resource.Gold)!=before-6)throw new InvalidOperationException("Trade deposit");
        var broken=Load(rules,sim.Save());
        broken.State.Treaties[77].Ended=sim.Day;
        broken.SettleDeposits(broken.State.Nations[0]);
        broken.SettleDeposits(broken.State.Nations[0]);
        if(broken.State.Nations[0].Amount(Resource.Gold)!=before)throw new InvalidOperationException("Deposit refund");
        sim.PayForShipment(sale);
        if(sale.AdvancePayment!=0||buyer.Amount(Resource.Gold)!=before-8||seller.Amount(Resource.Gold)!=received+8)
            throw new InvalidOperationException("Shipment paid twice");
        Console.WriteLine("A bank held 6 on an 8 gold shipment. Delivery settled the remaining 2 and cancellation after reload refunded once.");
    }
    internal static void CheckCare(Balance rules,int seed)
    {
        var sim=New(rules,seed,world:new(Nations:1,Ages:new(16)));
        var n=sim.State.Nations[0];
        var home=sim.State.Buildings.Values.First(b=>b.Kind==BuildingKind.TownHall);
        var clinic=sim.AddBuilding(0,BuildingKind.Clinic,home.Position+new Point(8,0),1);
        var hospital=sim.AddBuilding(0,BuildingKind.Hospital,home.Position+new Point(0,8),1);
        foreach(var centre in new[]{hospital,clinic})
        {
            var staff=sim.AddCitizen(0,centre.Position,29);
            staff.Activity=Activity.Working;staff.Workplace=centre.Id;
            sim._people.Add(staff.Position,staff);
        }
        hospital.Design!.PoweredUntil=sim.Day;
        var patient=sim.AddCitizen(0,clinic.Position,34);
        sim._people.Add(patient.Position,patient);
        patient.Health=40;
        var person=sim.AddCitizen(0,hospital.Position,78);
        sim._people.Add(person.Position,person);person.Home=home.Id;
        hospital.Design.SupportUntil=sim.Day+12;
        var area=sim.State.Buildings.Values.ToArray();
        float tools=n.Amount(Resource.Tools);
        sim.CareShift(n,clinic,clinic.Design!,area);
        if(patient.Health!=49||n.Amount(Resource.Tools)!=tools-.25f)throw new InvalidOperationException($"Remote clinic {patient.Health}, supplies {tools} to {n.Amount(Resource.Tools)}");
        sim.CareShift(n,hospital,hospital.Design,area);
        if(home.Design!.CareDay!=sim.Day)throw new InvalidOperationException("Older household missed support");
        hospital.Design.PoweredUntil=0;
        sim.CareShift(n,clinic,clinic.Design!,area);
        if(patient.Health!=55||n.Amount(Resource.Tools)!=tools-.25f)throw new InvalidOperationException("Clinic outage response");
        Console.WriteLine("Networked rural care, specialist supplies, supported older household and local blackout fallback passed.");
    }
    internal static Simulation CheckAmmunition(Balance rules,int seed,bool battery=false)
    {
        var sim=New(rules,seed,world:new(Nations:battery?2:1,Ages:new(11),LocalStores:true));
        var depot=sim.State.Buildings.Values.First(b=>b.Kind==BuildingKind.TownHall);
        var where=Enumerable.Range(0,48).Select(i=>depot.Position+Point.Polar(i*MathF.PI/24,13))
            .First(p=>sim.Terrain.Walkable(p)&&sim.TravelRoute(sim.BuildingEntrance(depot),p,0).Count>0);
        var gunner=sim.AddCitizen(0,where,26);
        gunner.Unit=UnitKind.Archer;gunner.Kit=new(){Equipped=battery?"industrial-artillery":"rifling"};
        gunner.Activity=Activity.Guarding;gunner.Order=Order.Hold;gunner.OrderPoint=where;
        gunner.ShotsUsed=ArrowBundle;gunner.Rations=sim.RationCapacity;
        var force=sim.FormCompany(0,[gunner.Id],"Field rifles")!;
        var porter=sim.State.Citizens.Values.First(c=>sim.CanOrder(c,0)&&c.Workplace==0);
        if(sim.AssignCompanySupply(0,[porter.Id],depot.Id,force.Id)!=1)throw new InvalidOperationException("No ammunition porter");
        float before=sim.State.Nations[0].Amount(Resource.Steel);
        for(int tick=0;tick<400&&porter.CargoKind!=Resource.Steel;tick++)sim.Advance();
        if(porter.CargoKind!=Resource.Steel||porter.Cargo!=1||!porter.CargoAlreadyCounted)
            throw new InvalidOperationException($"Missing cartridge shipment {porter.Activity} {porter.CargoKind} {porter.Cargo} {sim.FieldDays(gunner)} {sim.LocalStock(depot,Resource.Steel)}");
        var copy=Load(rules,sim.Save());
        for(int tick=0;tick<300&&gunner.ShotsUsed>0;tick++){sim.Advance();copy.Advance();}
        if(gunner.ShotsUsed!=0||sim.State.Nations[0].Amount(Resource.Steel)!=before-1||sim.Save()!=copy.Save())
            throw new InvalidOperationException("Cartridge delivery or debit mismatch");
        Console.WriteLine($"Local carrier delivered one steel bundle to {Arm(gunner)!.Name} with the same result after reload.");
        return sim;
    }
    internal static Simulation CheckArmour(Balance rules,int seed)
    {
        static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        var sim=New(rules,seed,world:new(Nations:1,Ages:new(15)));
        var at=sim.State.Nations[0].Capital+new Point(9,0);
        var site=sim.AddBuilding(0,BuildingKind.VehiclePlant,at,1);
        var soldiers=Enumerable.Range(0,3).Select(i=>
        {
            var c=sim.AddCitizen(0,at+new Point(i*.89f,4.5f),27);
            c.Unit=UnitKind.Infantry;c.Activity=Activity.Guarding;c.Order=Order.Hold;c.OrderPoint=c.Position;
            return c;
        }).ToArray();
        var force=sim.FormCompany(0,soldiers.Take(2).Select(c=>c.Id),"Bronze Oak")!;
        var existing=sim.State.Nations[0].Profile!;
        sim.State.Nations[0].Profile=existing with {Government=Government.Directorate};
        int original=force.Commander;
        var rally=force.Rally;
        sim.State.Nations[0].Research.Completed.Add("rotating-command");
        Require(sim.RotateOfficer(0,force.Id)&&force.Commander!=original&&force.Rally==rally,"Command succession");
        sim.State.Nations[0].Research.Completed.Remove("rotating-command");
        sim.State.Nations[0].Profile=existing;
        Require(sim.MusterArmour(0,force.Id)!=null,"Missing chassis");
        site.Design!.Kits=1;
        string? result=sim.MusterArmour(0,force.Id);
        Require(result==null&&site.Design.Kits==0&&sim.MusterArmour(0,force.Id)!=null&&sim.Crewed(force),result??"Duplicate equipment");
        var asset=force.Armour!;
        soldiers[0].Position+=new Point(0,1.5f);
        sim.AdvanceArmour();
        Require(asset.Fuel<180&&sim.FieldFuel(0,force.Id)!=null,"Travel and supply");
        Require(sim.CrewProtection(soldiers[0],10)<10&&asset.Integrity<100,"Absorption");
        var relief=sim.FormCompany(0,[soldiers.Last().Id],"City relief")!;
        Require(sim.MergeCompanies(0,force.Id,relief.Id)==2&&force.Armour==null&&relief.Armour==asset&&sim.Crewed(relief),"Equipment lost in merger");
        var copy=Load(rules,sim.Save());
        Require(copy.Crewed(copy.State.Companies[relief.Id])&&copy.Save()==sim.Save(),"Armour recovery");
        Console.WriteLine("Two-person crew, one chassis, travel fuel, damage, company merger and reload passed.");
        return sim;
    }

    // Isolated harbour fixture. Ownership, crew, finite fuel, blockade, diversion
    // and landings go through the simulation's normal commands and ticks.
    internal static void CheckPassengerService(Balance rules,int seed)
    {
        var sim=New(rules,seed,world:new(Nations:1,LocalStores:true,Ages:new(14)));
        var country=sim.State.Nations[0];
        var at=country.Capital;
        Building Field(Point p)
        {
            var b=sim.AddBuilding(0,BuildingKind.Airfield,p,1);
            var operatorOnDuty=sim.AddCitizen(0,p,28);
            operatorOnDuty.Workplace=b.Id;operatorOnDuty.Activity=Activity.Working;
            sim._people.Add(p,operatorOnDuty);
            return b;
        }
        var from=Field(at+new Point(12,0));
        var to=Field(at+new Point(0,16));
        var people=Enumerable.Range(0,4).Select(i=>sim.AddCitizen(0,from.Position,30+i)).ToArray();
        foreach(var c in people){c.Activity=Activity.Idle;c.WorkOrder=WorkerOrder.Hold;}
        string? issue=sim.EquipAir(0,from.Id);
        if(issue!=null)throw new InvalidOperationException(issue);
        var wing=sim.Wing(0,from.Id)!;
        wing.ReadyDay=sim.Day;
        int[] list=sim.WaitingPassengers(0,from.Id).Select(c=>c.Id).ToArray();
        if(list.Length!=4||sim.AirTransfer(0,from.Id,to.Id,[list[0],list[0]])==null)
            throw new InvalidOperationException("Passenger manifest");
        issue=sim.AirTransfer(0,from.Id,to.Id,list);
        if(issue!=null)throw new InvalidOperationException(issue);
        for(int i=0;i<20;i++)sim.AirTraffic();
        var copy=Load(rules,sim.Save());
        for(int i=0;i<100&&wing.Flight!=null;i++){sim.AirTraffic();copy.AirTraffic();}
        if(wing.Flight!=null||list.Any(id=>sim.State.Citizens[id].Embarked!=0||sim.State.Citizens[id].Position!=sim.BuildingEntrance(to)||
            copy.State.Citizens[id].Position!=sim.State.Citizens[id].Position))throw new InvalidOperationException("Passenger landing");
        from.Inventory??=new float[Nation.ResourceCount];
        from.Inventory[(int)Resource.Tools]+=3;country.Stock[(int)Resource.Tools]+=3;
        float before=country.Amount(Resource.Tools);
        wing.ReadyDay=sim.Day;
        issue=sim.AirTransfer(0,from.Id,to.Id,[],true);
        if(issue!=null)throw new InvalidOperationException(issue);
        for(int i=0;i<100&&wing.Flight!=null;i++)sim.AirTraffic();
        if(sim.LocalStock(to,Resource.Tools)!=3||country.Amount(Resource.Tools)!=before)throw new InvalidOperationException("Air mail cargo");
        Console.WriteLine("Jet passenger limit, reload during flight, arrival and local priority cargo accounting passed.");
    }
    internal static void CheckFlightDeck(Balance rules,int seed)
    {
        static void Require(bool pass,string message)
        {
            if(!pass)throw new InvalidOperationException(message);
        }
        var sim=New(rules,seed,world:new(Nations:2,Ages:new(15),HostileStart:true,Diplomacy:true));
        var nation=sim.State.Nations[0];
        var coast=Enumerable.Range(1,20000)
            .Select(i=>Point.Polar(i*2.399f,MathF.Sqrt(i)*sim.Terrain.Half/142))
            .First(p=>sim.Terrain.Walkable(p)&&sim.Berth(p)!=null);
        var port=sim.AddBuilding(0,BuildingKind.Shipyard,coast,1);
        Point berth=sim.Berth(coast)!.Value;
        Vessel Warship(int owner)
        {
            var war=new Vessel {Id=sim.State.NextId++,Kind=VesselKind.Warship,Nation=owner,Position=berth,
                HomePort=port.Id,Health=rules.Vessels[VesselKind.Warship].Health};
            var sailor=sim.AddCitizen(owner,coast,31);
            sailor.Embarked=war.Id;war.Crew=[sailor.Id];
            sim.State.Vessels.Add(war.Id,war);
            return war;
        }
        var trader=new Vessel {Kind=VesselKind.CargoShip,Nation=0};
        nation.Research.Completed.Remove("deep-keels");
        var hold=sim.CargoLimit(trader);
        nation.Research.Completed.Add("deep-keels");
        Require(sim.CargoLimit(trader)==hold+12,"deep keel capacity");
        nation.Research.Completed.Remove("weighed-trade");
        var capacity=sim.CartCapacity(0);
        nation.Research.Completed.Add("weighed-trade");
        Require(sim.CartCapacity(0)==capacity+4,"standard cargo lots");
        nation.Research.Completed.Remove("contracts");
        Require(sim.DepositTerm(0)==12&&sim.MaximumTerm(0,TreatyKind.GrainSupply)==120,"premature commercial term");
        nation.Research.Completed.Add("contracts");
        Require(sim.DepositTerm(0)==18&&sim.MaximumTerm(0,TreatyKind.GrainSupply)==180&&sim.MaximumTerm(0,TreatyKind.MilitaryAccess)==120,"term limit");
        var boat=Warship(0);
        nation.Stock[(int)Resource.Steel]+=3;nation.Stock[(int)Resource.Tools]+=1;
        Require(sim.ProvisionVessel(0,boat.Id,true)==null&&sim.ProvisionVessel(0,boat.Id,true)!=null&&
            NavalImpact(boat,20)==12&&boat.Plating==52,"Naval plating");
        Require(sim.ProvisionVessel(0,boat.Id,false)==null,"Maritime health");
        var patient=sim.State.Citizens[boat.Crew[0]];patient.Health=40;
        sim.InfirmaryAtSea(boat);sim.InfirmaryAtSea(boat);
        Require(patient.Health==52&&boat.MedicalStores==3,"Daily surgeon limit");
        int station=-boat.Id;
        Require(sim.EquipAir(1,station)!=null,"Foreign flight deck");
        var block=Warship(1);
        Require(sim.NavalBlockade(0,berth)&&sim.EquipAir(0,station)!=null,"Port blockade");
        block.Health=0;
        var result=sim.EquipAir(0,station);
        Require(result==null,result??"Deck");
        var deck=sim.Wing(0,station)!;
        Require(deck.Fuel==6&&sim.LaunchAir(0,station,coast)!=null,"Equipment cooldown");
        deck.ReadyDay=sim.Day;
        Require(sim.LaunchAir(0,station,coast)==null&&deck.Fuel==4,"Launch");
        Require(sim.EquipAir(0,station)!=null,"Mid-air refuelling");
        for(int i=0;i<60&&deck.Flight!=null;i++)sim.AirTraffic();
        float fuel=nation.Amount(Resource.Fuel);
        Require(deck.Flight==null&&sim.EquipAir(0,station)==null&&deck.Fuel==6&&
            nation.Amount(Resource.Fuel)==fuel-2,"Paid deck refuelling");
        var field=sim.AddBuilding(0,BuildingKind.Airfield,coast,1);
        var staff=sim.AddCitizen(0,coast,32);
        staff.Activity=Activity.Working;staff.Workplace=field.Id;
        sim._people.Add(staff.Position,staff);
        deck.ReadyDay=sim.Day;
        Require(sim.LaunchAir(0,station,coast)==null,"Second launch");
        boat.Health=0;
        for(int i=0;i<70;i++)sim.AirTraffic();
        Require(sim.Wing(0,field.Id) is {Plane:true,Flight:null}&&!deck.Plane,"Land diversion");
        var lifeboat=Warship(0);
        lifeboat.Kind=VesselKind.CoastalScout;
        float reserve=nation.Amount(Resource.Tools);
        Require(sim.RescueRadius(lifeboat)==10&&sim.CommissionDrone(0,lifeboat.Id)==null&&
            sim.RescueRadius(lifeboat)==22&&nation.Amount(Resource.Tools)==reserve-1&&
            sim.CommissionDrone(0,lifeboat.Id)!=null,"Rescue launch");
        var wreck=Warship(0);
        wreck.Position=Enumerable.Range(0,180).Select(i=>berth+Point.Polar(i*MathF.Tau/180,16))
            .First(p=>sim.Water.Clear(berth,p));
        wreck.Health=0;
        var saved=sim.State.Citizens[wreck.Crew[0]];
        Require(!sim.RescueBoats(wreck).Contains(lifeboat),"Free use of consumable");
        sim.RescueSurvivors(wreck);
        Require(saved.Embarked==lifeboat.Id&&sim.SurvivorsAboard(lifeboat)==1&&!lifeboat.RescueDrone,"Recovery drone");
        nation.Research.Completed.Add("global-rescue");
        sim.Studies(0).RelayUntil=sim.Day+1;
        Require(sim.RescueRadius(lifeboat)==16,"Satellite rescue");
        sim.Studies(0).RelayUntil=sim.Day;
        Require(sim.RescueRadius(lifeboat)==10,"Expired satellite coverage");
        Console.WriteLine("Warship blockade, crew, paid deck fuel, carrier loss, rescue drone pickup and satellite expiry passed.");
    }
}
