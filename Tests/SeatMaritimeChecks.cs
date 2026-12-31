using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using K=Sovereign.Core.VesselKind;
namespace Sovereign.Core;

internal static class SeatMaritimeChecks
{
    public static void Run(Balance rules)=>Simulation.MaritimeScenarios(rules);
}

public sealed partial class Simulation
{
    private static void CharterCoastScenarios(Balance rules)
    {
        // Same connected landmass as a classic opening. The only prepared
        // assets are workers, stores and a staffed, unoccupied berth.
        foreach(var (number,order,kind) in new[]{(517,"privilege",K.CargoShip),(519,"theatre",K.CoastalScout)})
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Traits=[],Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==number).Key};
            var sim=New(rules,42,profiles,WorldSettings.Standard);
            var n=sim.State.Nations[0];
            void Need(bool ok,string reason){if(!ok)throw new InvalidOperationException($"Coastal charter #{number} · {reason}");}
            Need(!sim.State.World.SeparateShores && sim.DecideSeat(0,order)==null,"Invalid opening.");
            var shore=Enumerable.Range(0,12000).Select(i=>n.Capital+Point.Polar(i*2.399963f,20+MathF.Sqrt(i)*1.6f))
                .First(p=>sim.Terrain.Walkable(p) && sim.Berth(p)!=null && sim.SameShore(p,n.Capital));
            var dock=sim.AddBuilding(0,B.Dock,shore,1);
            for(int j=0;j<12;j++)
            {
                var person=sim.AddCitizen(0,shore,28);
                if(j<2){person.Workplace=dock.Id;person.Activity=Activity.Working;}
            }
            sim.RefreshPeople();sim.RefreshAssignments();
            n.SetTreasury(500);
            n.Stock[(int)R.Food]=1000;n.Stock[(int)R.Wood]=150;n.Stock[(int)R.Stone]=100;
            n.ConstructionAutomation=true;
            sim.State.Tick=(long)Math.Ceiling(14d*rules.SecondsPerDay*rules.TickRate);
            Need(!sim.CoastalCharterReady(n),"Took control of a player port.");
            n.Computer=true;n.Administration.Paused=true;
            Need(!sim.CoastalCharterReady(n),"Ignored a pause.");
            n.Administration.Paused=false;n.MealCoverage=.95f;
            Need(!sim.CoastalCharterReady(n),"Ignored short rations.");
            n.MealCoverage=1;
            Need(sim.CoastalCharterReady(n),"The paid charter could not plan a civilian hull.");
            var stock=n.Amount(R.Wood);double cash=n.Treasury;
            dock.BlockAutomaticCrew=true;
            sim.CharterFirstVessel(n,[dock]);
            Need(dock.VesselWork==null && n.Treasury==cash,"Overrode a protected dock.");
            dock.BlockAutomaticCrew=false;
            sim.PlanNavalActivity(n,[dock],sim.Population(0));
            var cost=rules.Vessels[kind].Cost;
            Need(dock.VesselWork?.Kind==kind && Math.Abs(cash-n.Treasury-cost.GetValueOrDefault(R.Gold))<.001 &&
                Math.Abs(stock-n.Amount(R.Wood)-cost.GetValueOrDefault(R.Wood))<.001,"Invalid cost or missing hull.");
            var building=dock.VesselWork;
            double paid=n.Treasury;
            sim.CharterFirstVessel(n,[dock]);
            Need(dock.VesselWork==building && n.Treasury==paid,"Occupied slipway charged twice.");
        }
    }

    internal static void MaritimeScenarios(Balance rules)
    {
        CharterCoastScenarios(rules);
        string[] opening=["design","privilege","","theatre","office","league","federation","beacon","arsenal","pearl","river","transition",
            "schedule","discovery","rescue","dock","fishing","observe","academy","services"];
        string[] follow=["trials","repeat","","citation","minutes","dividend","mandate","drill","proof","display","manifest","publish",
            "invoice","atlas","reception","turn","rest","transect","teach","rotation"];
        foreach(int age in new[]{0,1,5,9,11,14})
        for(int number=516;number<=(age==0?535:516);number++)
        {
            if(number==518)continue;
            bool customs=number is 517 or 521;
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,setup,WorldSettings.Standard with {Geography=Geography.IslandRealms,
                Diplomacy=customs,LocalStores=customs,Food=number==532?new FoodSettings():null,Ages=age==0?null:new AgesSettings(Start:age)});
            var w=game.State;var n=w.Nations[0];var s=n.Seat;n.SetTreasury(200);
            int V(string key)=>s.Read(key);
            void Need(bool ok,string issue){if(!ok)throw new InvalidOperationException($"Maritime #{number} · {issue}");}
            void Act(string id)
            {
                string? issue=game.DecideSeat(0,id);Need(issue==null,id+" · "+issue);SeatMaritimeRules.Validate(s);
            }
            void Next(int count=1)
            {
                for(int i=0;i<count;i++){game.MaritimeDay(n);s.Acted=0;SeatMaritimeRules.Validate(s);}
            }
            string Find(string prefix)=>game.SeatOptions(0).Choices.FirstOrDefault(x=>x.Id.StartsWith(prefix,StringComparison.Ordinal) && x.Problem==null)?.Id??
                throw new InvalidOperationException($"Maritime #{number} · Missing choice {prefix}.");
            Act(opening[number-516]);
            var loaded=Load(rules,game.Save());
            Need(loaded.State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts) && game.SeatOptions(0).Briefing==loaded.SeatOptions(0).Briefing,"Charter lost on load.");
            Next();
            Point Shore(Point centre)=>Enumerable.Range(0,2500).Select(i=>centre+Point.Polar(i*2.399963f,27+MathF.Sqrt(i)*.5f))
                .First(p=>game.Terrain.Walkable(p) && game.Berth(p)!=null);
            Building Staff(B kind,Point position)
            {
                var b=game.AddBuilding(0,kind,position,1);
                var worker=game.AddCitizen(0,position,31);worker.Workplace=b.Id;worker.Activity=Activity.Working;
                game.RefreshAssignments();game.RefreshPeople();return b;
            }
            Vessel Launch(Building port,K kind)
            {
                var ship=new Vessel{Id=w.NextId++,Nation=0,Kind=kind,Health=rules.Vessels[kind].Health,HomePort=port.Id,Position=game.Berth(port.Position)!.Value};
                w.Vessels.Add(ship.Id,ship);
                ship.Crew=Enumerable.Range(0,rules.Vessels[kind].Crew).Select(_=>
                {var sailor=game.AddCitizen(0,ship.Position,30);sailor.Embarked=ship.Id;return sailor.Id;}).ToArray();
                game.RefreshPeople();return ship;
            }
            var a=Staff(B.Shipyard,Shore(n.Capital));var z=Staff(B.Dock,Shore(w.Nations[1].Capital));
            var ship=Launch(a,number is 516 or 519?K.CoastalScout:K.CargoShip);
            var crew=w.Citizens[ship.Crew[0]];
            var home=ship.Position;var far=game.Berth(z.Position)!.Value;
            if(number is 516 or 517 or 519 or 521 or 523 or 524 or 525 or 527 or 528 or 529 or 531 or 532 or 533 or 534)
            {Act("port-"+a.Id);Next();}
            switch(number)
            {
                case 516:
                    Act("terms-5");Next();Need(V("contracts")==0,"Earlier vessel satisfied a new contract.");
                    var fresh=Launch(a,K.CoastalScout);Next();Need(V("delivered")==fresh.Id && V("contracts")==1,"Crewed launch not recognised.");break;
                case 517:
                case 521:
                {
                    var permit=new Treaty{Id=w.NextId++,Proposer=0,Receiver=1,Kind=TreatyKind.FreightAccess,Since=1,Expires=20};
                    var sale=new Treaty{Id=w.NextId++,Proposer=0,Receiver=1,Kind=TreatyKind.IronSupply,Since=1,Expires=20,Tribute=2,SeaDeliveries=2,PreferSea=number==521};
                    w.Treaties.Add(permit.Id,permit);w.Treaties.Add(sale.Id,sale);
                    if(number==521){Act("admit-"+z.Id);Next();Act("underwrite-"+sale.Id);}
                    else Act("import-"+sale.Id);
                    string key=number==517?"visits":"deliveries";Next();
                    Need(sale.PreferSea && V(key)==0,"Historical sea receipts reused.");
                    sale.SeaDeliveries++;Next(2);Need(V(key)==1,"Fresh sea receipt missed or credited repeatedly.");
                    if(number==517){Need(game.DecideSeat(0,"repeat")!=null,"One delivery counted as two.");sale.SeaDeliveries++;}
                    break;
                }
                case 519:
                    ship.Patrolling=true;ship.SeaOrders=[far];float experience=crew.Experience;
                    Act("officer-"+crew.Id);Next(3);
                    Need(V("promotions")==1 && crew.Experience>experience && ship.Patrolling && ship.SeaOrders.Count==1,"Promotion or naval order lost.");break;
                case 520:
                    Act("fit-"+ship.Id);Next();Need(game.DecideSeat(0,"session")!=null,"Council convened at the same port.");
                    ship.Position=far;Act("session");Next();Need(V("sessions")==1 && n.Capital!=far,"Council moved the capital or failed.");break;
                case 522:
                case 535:
                {
                    var town=new Settlement{Id=w.NextSettlementId++,Nation=0,Name="Far harbour",Center=z.Position,Residents=1};
                    w.Settlements.Add(town.Id,town);z.Settlement=town.Id;
                    var resident=game.AddCitizen(0,z.Position,33);
                    var house=Staff(B.House,z.Position+new Point(2,0));house.Settlement=town.Id;resident.Home=house.Id;
                    game.RefreshPeople();
                    if(number==522)
                    {
                        Act("seat-"+town.Id);Next();Act("vote-1");Next(2);Need(V("votes")==1 && V("policies")==1,"Island ballot failed.");
                    }
                    else
                    {
                        Act("serve-"+town.Id);Next();Need(V("coverage")==0,"Unstaffed public services credited.");
                        Staff(B.School,z.Position+new Point(4,0)).Settlement=town.Id;Next(3);Need(V("rounds")==1,"Inter-island staffing ignored.");
                    }
                    break;
                }
                case 523:
                    Act("oil");Next();Act("guide-"+ship.Id);Next();Need(V("passages")==0,"Ship parked at the pier counted.");
                    ship.Position=far;Next();ship.Position=home;Next();Need(V("passages")==1 && V("oil")==3,"Light coverage failed.");break;
                case 524:
                {
                    Act("stock");Next();float before=n.Amount(R.Wood);
                    var project=new VesselProject{Kind=K.CoastalScout,Crew=[crew.Id],Progress=3};a.VesselWork=project;
                    Act("allocate");Next();Need(project.Progress>3 && V("used")==1 && V("reserve")==4 && before==n.Amount(R.Wood),"Kits charged twice or ignored.");
                    a.VesselWork=null;Launch(a,K.CoastalScout);Next();Need(V("launches")==1,"Reserve launch missed.");break;
                }
                case 525:
                    Act("collect-2");Next(2);Act("collect-2");Next(2);Need(V("risk")==1,"Unrestricted pearl collection.");
                    Act("protect");Next(5);Need(V("risk")==0 && V("bed")>50 && V("harvests")==2,"Pearl bed did not recover.");break;
                case 526:
                {
                    var up=game.Terrain.Height(a.Position)>=game.Terrain.Height(z.Position)?a:z;var down=up==a?z:a;
                    ship.Position=game.Berth(up.Position)!.Value;Act("port-"+up.Id);Next();Act("lower-"+down.Id);Next();
                    Need(game.DecideSeat(0,"leg-"+ship.Id)!=null,"Empty carrier qualified.");
                    ship.Hold[(int)R.Wood]=2;Act("leg-"+ship.Id);ship.Position=game.Berth(down.Position)!.Value;Next();
                    Need(V("legs")==1 && V("direction")==1,"Direction did not alternate.");break;
                }
                case 527:
                    Act("convert");Next();Act("observe-"+ship.Id);ship.Position=far;Next();ship.Position=home;Next();
                    Need(V("research")==1 && V("pressure")==1 && V("surveys")==1,"Converted expedition failed.");break;
                case 528:
                {
                    n.Stock[(int)R.Wood]=10;ship.Hold[(int)R.Wood]=12;
                    Act("to-"+z.Id);Next();Act("cargo-"+ship.Id+"-Wood");Next();
                    Need(game.DecideSeat(0,"unload")!=null,"Cargo moved before arrival.");
                    ship.Position=far;Act("unload");Next();
                    Need(V("voyages")==1 && ship.Hold[(int)R.Wood]==4 && n.Amount(R.Wood)==18 && game.DecideSeat(0,"unload")!=null,"Cargo duplicated.");break;
                }
                case 529:
                    Act(Find("chart-"));ship.Position=new Point((V("x")-100000)/100f,(V("y")-100000)/100f);Next();
                    Need(V("stage")==2 && V("returns")==0,"Expedition credited before return.");
                    ship.Position=home;Next();Need(V("returns")==1,"Discovery return missed.");break;
                case 530:
                {
                    Act("watch-"+ship.Id);var wreck=Launch(a,K.CoastalScout);var survivor=w.Citizens[wreck.Crew[0]];
                    game.RescueAboard(wreck,ship,survivor);w.Vessels.Remove(wreck.Id);Next();
                    Need(V("rescues")==0 && V("survivor")==survivor.Id,"Survivor credited before landing.");
                    game.LandSurvivors(ship);Next();Need(V("rescues")==1 && survivor.Embarked==0,"Safe landing missed.");break;
                }
                case 531:
                    ship.Position=far;Act("call-"+ship.Id);ship.Position=home;
                    a.VesselWork=new(){Kind=K.CoastalScout};Next();Need(V("calls")==0,"Occupied slipway ignored.");
                    a.VesselWork=null;Next();Need(V("calls")==1,"Clear berth missed.");break;
                case 532:
                {
                    var shoal=new WildGroup{Id=900000,Species=WildSpecies.CoastalFish,Region=WildRegion.Sea,Count=12,Capacity=16,Position=home,Home=home};
                    game.Food.Wildlife.Insert(0,shoal);Act("tender-"+ship.Id);Next();Act("shoal-"+shoal.Id);Next();
                    Need(V("catches")==0,"Fishing watch invented landings.");
                    game.FoodPlan(0).Landings++;Next();Need(V("catches")==1 && shoal.Count==12,"Landing ignored or stock harvested twice.");break;
                }
                case 533:
                    Act("survey-"+ship.Id);Next();Act("sample");Next();Need(game.DecideSeat(0,"sample")!=null,"Duplicate sample counted.");
                    ship.Position=far;Act("sample");Next();
                    ship.Position=game.Berth(Shore(w.Nations[2].Capital))!.Value;Act("sample");ship.Position=home;Next();Need(V("missions")==1,"Sampling mission failed.");break;
                case 534:
                    Act("enrol-"+crew.Id);Next(2);Need(V("lessons")==2,"Dock lessons missing.");
                    ship.Position=far;Next();ship.Position=home;Next();Need(V("graduates")==1 && crew.Experience>=4,"Engineer did not qualify.");break;
            }
            string action=follow[number-516];
            int duration=3+game.CollectiveEra(n);
            Need(V("grace")>0&&V("receipts")>0,"No review opened.");
            if(number==516)
            {
                var replay=Load(rules,game.Save());var office=replay.State.Nations[0].Seat;
                string? error=replay.DecideSeat(0,action);
                Need(error==null&&office.Read("charterDays")==duration,"Loaded hull review failed · "+error);
            }
            var hold=ship.Hold.ToArray();var course=ship.SeaOrders?.ToArray()??[];
            Act(action);Need(V("claimed")==V("receipts")&&V("charterDays")==duration,"Follow-up missing.");
            Need(ship.Hold.SequenceEqual(hold)&&(ship.SeaOrders??[]).SequenceEqual(course),"Review disturbed orders or cargo.");
            if(number==519)Need(ship.Patrolling,"Citation interrupted patrol.");
            if(number==523)Need(V("oil")==1,"Training bypassed supplies.");
            if(number==524)Need(V("reserve")==3,"Launch certification did not use a kit.");
            if(number==525)Need(V("pearls")==3,"Exhibition duplicated collections.");
            if(number==527)Need(V("pressure")==0,"Observation report failed.");
            if(number==532)Need(V("pause")==3,"Watch was not suspended.");
            Next(duration);
            Need(V("charterDays")==0&&game.DecideSeat(0,action)!=null,"Reused an expired receipt.");
            s.Set("days",80);
            try{SeatMaritimeRules.Validate(s);throw new InvalidOperationException($"Maritime #{number} accepted a corrupt deadline.");}
            catch(InvalidDataException){}
        }
    }
}
