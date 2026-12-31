using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

internal static class SeatNetworkChecks
{
    public static void Run(Balance rules)=>Simulation.NetworkScenarios(rules);
}

public sealed partial class Simulation
{
    internal static void NetworkScenarios(Balance rules)
    {
        string[] opening=["classify","contract","slots","caravan","ferry","survey","courier","broker","corridor","timetable"];
        for(int number=341;number<=350;number++)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,setup,WorldSettings.Standard with
            {
                Ages=number is 343 or 350?new AgesSettings(16):null,Diplomacy=number is 348 or 349,
                Geography=number==345?Geography.IslandRealms:Geography.ClassicIsland,LocalStores=number is 342 or 346 or 348 or 350
            });
            var w=game.State;var n=w.Nations[0];var s=n.Seat;n.SetTreasury(200);
            int V(string key)=>s.Read(key);
            void Need(bool valid,string message){if(!valid)throw new InvalidOperationException($"Network #{number} · {message}");}
            void Act(string id)
            {
                string? issue=game.DecideSeat(0,id);Need(issue==null,id+" · "+issue);SeatNetworkRules.Validate(s);
            }
            void Next(int count=1)
            {
                for(int i=0;i<count;i++){game.NetworkDay(n);s.Acted=0;SeatNetworkRules.Validate(s);}
            }
            Building Build(B kind,Point offset)
            {
                var site=game.AddBuilding(0,kind,n.Capital+offset,1);
                var worker=game.AddCitizen(0,site.Position,34);worker.Workplace=site.Id;worker.Activity=Activity.Working;
                game.RefreshAssignments();game.RefreshPeople();return site;
            }
            void Walk(int id)
            {
                var c=w.Citizens[id];for(int i=0;i<400 && c.Moving;i++)game.Move(c,game.Step);
                Need(!c.Moving,"Journey did not complete.");
            }
            Act(opening[number-341]);
            var loaded=Load(rules,game.Save());
            Need(loaded.State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts) && loaded.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Opening lost after reload.");
            Next();
            var free=game.Trials(n).Where(c=>game.HealthAvailable(n,c)).ToArray();
            switch(number)
            {
                case 341:
                {
                    var road=Build(B.Road,new(12,0));road.Health=40;
                    float before=n.Amount(R.Stone);
                    Act("road-"+road.Id);Next();Act("grade");Next(4);
                    Need(game.SeatOptions(0).Crisis!=null,"Arterial maintenance ignored.");
                    Act("maintain");Need(V("inspections")==1 && road.Health>40 && n.Amount(R.Stone)==before-2,"Road repaired without local materials.");
                    Next();Act("surface");Next(2);Need(V("wearSaved")==2 && n.Amount(R.Stone)==before-4,"Reinforcement missed wear or stone costs.");break;
                }
                case 342:
                {
                    var start=Build(B.FreightStation,new(14,0));var end=Build(B.FreightStation,new(40,0));
                    var warehouse=Build(B.Warehouse,new(14,13));var carrier=free.First();
                    var rail=new RailLine{Id=w.NextId++,From=start.Id,To=end.Id,Construction=1,Path=[start.Position,end.Position],Length=26};
                    var train=new FreightTrain{Id=w.NextId++,Line=rail.Id,Material=R.Wood};
                    w.Railways.Add(rail.Id,rail);w.Trains.Add(train.Id,train);
                    carrier.Freight=new(){Origin=warehouse.Id,Destination=start.Id,Material=R.Wood,Delivered=4};carrier.WorkOrder=WorkerOrder.Freight;
                    Act("feeder-"+carrier.Id);train.Delivered=3;Next();carrier.Freight.Delivered=8;Next(2);
                    Need(V("contracts")==0 && V("stage")==2,"Old train receipt matched new freight.");
                    train.Load=4;game.DischargeTrain(train,end);Next();
                    Need(V("contracts")==1 && game.LocalStock(end,R.Wood)>=4 && carrier.WorkOrder==WorkerOrder.Freight,"New shipment or carrier order lost.");
                    Act("tracking");Next();Need(V("verified")==0,"Old feeder receipt reused.");carrier.Freight.Delivered++;Next();
                    Need(V("verified")==1 && carrier.WorkOrder==WorkerOrder.Freight,"Current feeder delivery lost.");break;
                }
                case 343:
                {
                    var runway=Build(B.Airfield,new(15,0));var landing=Build(B.Airfield,new(43,0));
                    n.Research.Completed.Add("aviation");n.Stock[(int)R.Fuel]=2;
                    var plane=new AirStation{Base=runway.Id,Plane=true};
                    n.Knowledge!.Aviation.Add(plane);
                    var c=free.First();c.Position=game.BuildingEntrance(runway);game.RefreshPeople();
                    Act("land-"+landing.Id);Next();plane.ReadyDay=game.Day+1;Need(game.DecideSeat(0,"depart-"+runway.Id)!=null,"Busy slot accepted.");
                    plane.ReadyDay=0;Act("depart-"+runway.Id);
                    Need(c.Embarked==-runway.Id && n.Amount(R.Fuel)==0 && V("arrivals")==0,"Aircraft did not board or debit fuel.");
                    for(int i=0;i<500 && c.Embarked!=0;i++){w.Tick++;game.AirTraffic();}
                    Next();Need(c.Embarked==0 && V("arrivals")==1,"Civilian arrival missing.");
                    Act("turnaround");Next(2);Need(V("rotations")==1 && game.DecideSeat(0,"turnaround")!=null,"Airfield inspection duplicated.");break;
                }
                case 344:
                {
                    var town=game.HealthTestTown();Act("stop-"+town.Id);
                    var escort=w.Citizens[V("guide")];escort.PendingTasks=[new WorkerTask(n.Capital)];Next();
                    Need(V("risk")==1 && escort.PendingTasks.Count==1,"Departure ignored a newer order.");
                    Act("release");escort.PendingTasks=null;Next();Act("stop-"+town.Id);Next();
                    Need(V("stage")==2,"Party failed to depart.");Walk(V("merchant"));Walk(V("guide"));Next();
                    Need(V("convoys")==1 && V("risk")==0,"Both arrivals not recognised.");
                    var guide=w.Citizens[V("guide")];float prior=guide.Wealth;Act("share");Next();
                    Need(guide.Wealth==prior+1 && game.DecideSeat(0,"share")!=null,"Caravan allowance repeated.");break;
                }
                case 345:
                {
                    Point Shore(Point centre)=>Enumerable.Range(0,2500).Select(i=>centre+Point.Polar(i*2.399963f,27+MathF.Sqrt(i)*.5f))
                        .First(p=>game.Terrain.Walkable(p) && game.Berth(p)!=null);
                    var a=Build(B.Dock,Shore(n.Capital)-n.Capital);var z=Build(B.Dock,Shore(w.Nations[1].Capital)-n.Capital);
                    var boat=new Vessel{Id=w.NextId++,Kind=VesselKind.TroopTransport,HomePort=a.Id,Position=game.Berth(a.Position)!.Value,Health=160};
                    boat.Crew=Enumerable.Range(0,rules.Vessels[boat.Kind].Crew).Select(_=>
                    {var sailor=game.AddCitizen(0,boat.Position,31);sailor.Embarked=boat.Id;return sailor.Id;}).ToArray();
                    w.Vessels.Add(boat.Id,boat);
                    var passenger=free.First();passenger.Position=game.BuildingEntrance(a);game.RefreshPeople();
                    boat.SeaOrders=[boat.Position];Need(game.DecideSeat(0,"sail-"+z.Id)!=null && boat.SeaOrders.Count==1,"Civilian booking displaced orders.");
                    boat.SeaOrders=null;Act("sail-"+z.Id);Need(boat.Moving && passenger.Embarked==boat.Id,"Ferry failed to depart.");
                    for(int i=0;i<4800 && boat.Moving;i++)game.AdvanceVessels(false);
                    Next();Need(V("crossings")==1 && passenger.Embarked==0,"Ferry passenger never landed.");
                    Act("transfer");Next();Need(V("assisted")==1 && passenger.Embarked==0,"Assistance reboarded the passenger.");break;
                }
                case 346:
                {
                    n.Research.Completed.Add("rail-engineering");
                    var start=Build(B.FreightStation,new(12,0));var end=Build(B.FreightStation,new(32,0));
                    for(int i=0;i<72 && game.SurveyRail(0,start.Id,end.Id).Problem!=null;i++)
                        end.Position=start.Position+Point.Polar(i*2.39996f,20+i%10);
                    Act("origin-"+start.Id);Next();Act("trace-"+end.Id);Next();Need(V("length")>=12,"Survey failed.");
                    start.Inventory??=new float[Nation.ResourceCount];
                    foreach(var r in new[]{R.Stone,R.Steel,R.Wood,R.Tools}){start.Inventory[(int)r]+=40;n.Stock[(int)r]+=40;}
                    float steel=n.Amount(R.Steel);int due=V("steel");Act("lay");
                    Need(n.Amount(R.Steel)==steel-due && V("projects")==0,"Incorrect railway cost or premature handover.");
                    var track=w.Railways[V("track")];track.Construction=1;track.Closed=true;Next();
                    Need(V("projects")==0,"Closed railway handed over.");track.Closed=false;Next();Need(V("projects")==1,"Operating railway ignored.");
                    track.Health=95;track.Closed=true;float now=n.Amount(R.Steel);Act("sleeper");
                    Need(track.Health==100 && track.Closed && n.Amount(R.Steel)==now-1,"Renewal changed a closure or skipped material.");break;
                }
                case 347:
                {
                    var school=Build(B.School,new(22,0));Act("express");Next();Act("ride-"+school.Id);
                    var rider=w.Citizens[V("rider")];Need(rider.Moving,"Courier did not travel.");Walk(rider.Id);Next();
                    Need(V("drops")==1 && V("wear")==2 && rider.Fatigue>=12,"Express delivery absent or costless.");
                    float before=rider.Fatigue;Act("rest");Next();Need(rider.Fatigue<before && V("wear")==2,"Rest serviced bicycle.");
                    Act("tune");Need(V("wear")==0,"Tyres not serviced.");break;
                }
                case 348:
                case 349:
                {
                    bool outgoing=number==348;int buyer=outgoing?1:0,seller=1-buyer;
                    if(outgoing)
                    {
                        var permit=new Treaty{Id=w.NextId++,Proposer=buyer,Receiver=seller,Kind=TreatyKind.FreightAccess,Since=1,Expires=20};
                        w.Treaties.Add(permit.Id,permit);
                    }
                    else
                    {
                        Act("invite-1");Next();Need(game.DecideSeat(0,"open-1")!=null,"Consent skipped.");
                        var request=w.DiplomaticOffers.Values.First(t=>t.Kind==TreatyKind.FreightAccess);
                        Need(game.AnswerTreaty(1,request.Id,true)==null,"Could not accept freight access.");
                    }
                    var sale=new Treaty{Id=w.NextId++,Proposer=buyer,Receiver=seller,Kind=TreatyKind.IronSupply,Since=1,Expires=20,PreferSea=true,Tribute=3,LastDeliveryDay=1};
                    w.Treaties.Add(sale.Id,sale);
                    if(outgoing)
                    {
                        var dock=Build(B.Dock,new(14,0));var home=w.Buildings.Values.First(b=>b.Nation==0 && b.Kind==B.TownHall);
                        home.Inventory??=new float[Nation.ResourceCount];home.Inventory[(int)R.Iron]+=15;n.Stock[(int)R.Iron]+=15;
                        Act("port-"+dock.Id);Next();Act("match-"+sale.Id);Next();
                        Need(w.Citizens[V("carrier")].Freight?.ExportContract==sale.Id && V("matches")==0,"Driver skipped physical freight.");
                        sale.SeaDeliveries++;Next();Need(V("matches")==1,"Merchant receipt missing.");
                        Act("commission");Next();Need(V("bonuses")==1 && game.DecideSeat(0,"commission")!=null,"Repeated commission.");
                    }
                    else
                    {
                        Act("open-1");Next();Need(V("corridors")==0,"Old shipment counted.");sale.LastDeliveryDay=2;Next();
                        Need(V("corridors")==1,"New authorised delivery missing.");
                        Act("renew");Next();Need(V("renewals")==0,"Original receipt reused.");sale.LastDeliveryDay=3;Next();Need(V("renewals")==1,"Second shipment ignored.");
                    }
                    break;
                }
                case 350:
                {
                    var launch=Build(B.Spaceport,new(12,0));var landing=Build(B.Spaceport,new(56,0));
                    launch.Design!.CargoUntil=10;launch.Design.CargoOwner=0;landing.Design!.PoweredUntil=5;
                    float iron=n.Amount(R.Iron);
                    Act("launch-"+launch.Id);Next();Act("land-"+landing.Id);Next();
                    Need(n.Amount(R.Iron)==iron && launch.Design.CargoUntil==10,"Pod duplicated on departure.");
                    Next();Need(V("flights")==1 && game.LocalStock(landing,R.Iron)==4 && n.Amount(R.Iron)==iron+4 &&
                        game.RecoverPod(0,launch)!=null && game.RecoverPod(0,landing)!=null,"Payload recovered twice.");
                    Act("reuse");Next();Need(game.LocalStock(landing,R.Iron)==3 && n.Amount(R.Iron)==iron+3 && game.DecideSeat(0,"reuse")!=null,"Component debit repeated.");break;
                }
            }
            s.Set("days",99);
            try{SeatNetworkRules.Validate(s);throw new InvalidOperationException($"Invalid timetable accepted #{number}.");}
            catch(InvalidDataException){}
        }
        foreach(int age in new[]{1,5,9,11,14})
        {
            var g=new RuralTrial(RuralStart(rules,341,age:age));g.Act("classify");
            foreach(var t in new[]{g,new RuralTrial(Load(rules,g.Sim.Save()))})
            {
                var road=t.Build(B.Road);t.Next();t.Act("road-"+road.Id);t.Next();t.Act("surface");
                int duration=3+t.Sim.CollectiveEra(t.N);t.Next(duration);
                t.Need(t.R("wearSaved")==duration && t.R("surface")==0,"Road protection did not expire at the expected stage.");
            }
        }
    }
}
