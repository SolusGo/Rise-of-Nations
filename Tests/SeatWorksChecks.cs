using Sovereign.Core;
using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;

internal static class SeatWorksChecks
{
    public static void Run(Balance rules)
    {
        static void Check(bool valid,string message){if(!valid)throw new InvalidOperationException(message);}
        string[] opening=["rights","development","grid","glass","steel","concession","geology","line","district","yard"];
        for(int number=311;number<=320;number++)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=Simulation.New(rules,42,setup,WorldSettings.Standard with {Ages=number==313?new AgesSettings(14):null});
            var n=game.State.Nations[0];var s=n.Seat;n.SetTreasury(200);
            float stone=n.Amount(R.Stone),timber=n.Amount(R.Wood);
            int V(string key)=>s.Read(key);
            void Act(string id)
            {
                if(game.DecideSeat(0,id) is {} issue)throw new InvalidOperationException($"Works #{number} {id} · {issue}");
                SeatWorksRules.Validate(s);
            }
            void Review(int count=1)
            {
                for(int i=0;i<count;i++){game.WorksTestDay();SeatWorksRules.Validate(s);}
            }
            Act(opening[number-311]);
            var loaded=Simulation.Load(rules,game.Save());
            Check(loaded.State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts) && loaded.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,
                $"Industrial schedule lost after loading #{number}.");
            Review();
            switch(number)
            {
                case 311:
                {
                    var mine=game.WorksTestSite(B.IronMine);Act("claim-"+mine.Id);
                    Review();Check(V("shifts")==0,"Idle mine received credit.");
                    n.Production[(int)R.Iron]=3;Review(2);
                    Check(V("concessions")==1 && V("metals")==2,"Mining licence failed to settle.");
                    Act("share");Review();Check(V("bonuses")==1 && game.DecideSeat(0,"share")!=null,"Concession bonus duplicated.");
                    Act("claim-"+mine.Id);mine.Health=0;Review();
                    Check(game.SeatOptions(0).Crisis!=null && V("concessions")==1,"Lost mine retained rights.");
                    Act("settle");Check(V("risk")==0,"Arbitration failed.");break;
                }
                case 312:
                {
                    var home=game.WorksTestSite(B.House);home.Progress=.24f;
                    Act("bid-"+home.Id);Review();int days=V("days");Act("extend");Review();
                    Check(game.DecideSeat(0,"extend")!=null && V("days")==days+2,"Deadline extended twice.");
                    Act("bond");home.Progress=1;Review();Check(V("contracts")==1 && V("bonds")==1,"Bonded handover failed.");
                    var road=game.WorksTestSite(B.Road);road.Progress=.1f;
                    Act("bid-"+road.Id);Review(V("days"));Check(V("risk")==1 && V("contracts")==1,"Overdue site counted.");
                    Act("reconcile");Check(V("risk")==0,"Default could not be resolved.");break;
                }
                case 313:
                {
                    var station=game.WorksTestSite(B.PowerStation);
                    var hospital=game.WorksTestSite(B.Hospital,6);hospital.Design!.PoweredUntil=0;
                    n.Stock[(int)R.Fuel]=2;Act("reserve");Review(3);
                    Check(n.Amount(R.Fuel)==0 && V("reserve")==2 && game.SeatOptions(0).Crisis!=null,"Generator fuel or interruption not recorded.");
                    station.Health=0;Check(game.DecideSeat(0,"serve-"+hospital.Id)!=null,"Offline generator supplied a load.");
                    station.Health=120;Act("standby");station.Health=0;Review();
                    Check(V("reserve")==2 && V("standbys")==0,"Cancelled dispatch consumed fuel.");
                    station.Health=120;Act("serve-"+hospital.Id);Review();
                    Check(game.Connected(hospital) && V("reserve")==1 && V("restored")==1 && game.DecideSeat(0,"serve-"+hospital.Id)!=null,"Backup service duplicated.");
                    break;
                }
                case 314:
                    Check(n.Amount(R.Stone)==stone-4 && n.Amount(R.Wood)==timber-3 && V("stock")==0,"Glass inputs missing or cooling skipped.");
                    Review();Act("optics");Review();Check(V("panes")==3 && V("stock")==0 && V("lenses")>0,"Optics skipped the pane bill.");
                    for(int i=0;i<3;i++){Act("glass");Review(2);}
                    Check(game.SeatOptions(0).Crisis!=null && game.DecideSeat(0,"glass")!=null,"Kiln wear ignored.");
                    Act("refit");Review();Act("windows");Check(V("uses")==3,"Glazing product failed.");Review();
                    game.WorksTestSite(B.School);int glass=V("stock");Act("cases");
                    Check(V("stock")==glass-2 && V("cases")==1,"Display ignored pane stock.");break;
                case 315:
                {
                    var forge=game.WorksTestSite(B.Foundry);forge.Factory=new(){Batches=8};
                    n.Stock[(int)R.Steel]=5;Act("forge-"+forge.Id);Review();
                    Check(game.DecideSeat(0,"deliver")!=null,"Historical steel batches reused.");
                    forge.Factory.Batches++;Act("deliver");Review();
                    Check(n.Amount(R.Steel)==3 && V("deliveries")==1 && game.DecideSeat(0,"deliver")!=null,"Steel delivery duplicated.");
                    float prior=forge.Health;forge.Health-=10;Act("brace");Review();
                    Check(n.Amount(R.Steel)==2 && forge.Health==prior && game.DecideSeat(0,"brace")!=null,"Duplicate steel bracing.");
                    break;
                }
                case 316:
                {
                    var camp=game.WorksTestSite(B.LumberCamp);camp.Position=game.Terrain.Deposits.First(x=>x.Kind==DepositKind.Forest).Position;
                    Act("cut-5-"+camp.Id);n.Production[(int)R.Wood]=3;Review(3);
                    Check(V("cover")==5 && V("harvests")==1,"Timber concession had no impact.");
                    Act("buffer");Review(3);Check(V("reserves")==1 && V("cover")==10,"Closed forest did not recover.");
                    n.Production[(int)R.Wood]=0;Act("cut-5-"+camp.Id);Review(3);
                    Check(game.SeatOptions(0).Crisis!=null && V("harvests")==1,"Failed harvest counted.");
                    Act("plant");Review();Check(V("cover")==9 && V("risk")==0,"Regrowth failed.");break;
                }
                case 317:
                {
                    var hall=game.State.Buildings.Values.First(t=>t.Nation==0 && t.Kind==B.TownHall);
                    Act("plan");Review();Act("heat-"+hall.Id);Review(3);
                    Check(V("cycles")==1 && V("risk")==3*(V("heat")-1),"Relief plan failed.");
                    if(V("risk")==0){Act("heat-"+hall.Id);Review();}
                    Act("vent");Check(V("risk")==0 && V("days")==0,"Venting failed.");Review();
                    Act("plan");Review();Act("heat-"+hall.Id);Review();Act("marshal");Review(2);
                    Check(V("drills")==1 && V("marshal")==0,"Geothermal drill never closed.");break;
                }
                case 318:
                {
                    var line=game.WorksTestSite(B.Toolworks);line.Factory=new(){Batches=6};n.Stock[(int)R.Tools]=0;
                    Act("line-"+line.Id);Review();Act("shift");line.Factory.Batches+=3;Review();
                    Check(V("runs")==3 && V("risk")==9 && game.SeatOptions(0).Crisis!=null,"Production wear or historical baseline ignored.");
                    n.Stock[(int)R.Tools]=1;Review(2);
                    Check(V("serviced")==1 && V("runs")==3 && V("risk")==0 && n.Amount(R.Tools)==0,"Maintenance charged twice or repeated output.");
                    n.Stock[(int)R.Iron]=1;Act("bearing");line.Factory.Batches++;Review();
                    Check(V("savedWear")==1 && V("risk")==2 && n.Amount(R.Iron)==0,"Bearing cost or wear mismatch.");break;
                }
                case 319:
                {
                    var a=game.WorksTestSite(B.Foundry);var c=game.WorksTestSite(B.Toolworks,12);
                    a.Factory=new();c.Factory=new();Act("source-"+a.Id);Review();Act("link-"+c.Id);
                    c.Factory.Batches++;Review();a.Factory.Batches++;Review(2);
                    Check(V("chains")==0 && V("stage")==2,"An earlier tool batch satisfied the later order.");
                    c.Factory.Batches++;Review();Check(V("chains")==1 && V("supply")==5,"Production chain failed.");
                    n.Stock[(int)R.Tools]=1;Act("kits");Review();
                    Check(n.Amount(R.Tools)==0 && V("kits")==1 && game.DecideSeat(0,"kits")!=null,"Consumed district kit twice.");break;
                }
                case 320:
                {
                    var ship=game.WorksTestHull();int mariner=ship.Crew[0];n.Stock[(int)R.Wood]=10;
                    Act("mark-"+ship.Id);ship.SeaOrders=[ship.Position];Review();
                    Check(game.DecideSeat(0,"break")!=null && ship.SeaOrders.Count==1,"Retirement replaced sailing orders.");
                    ship.SeaOrders=null;ship.Hold[(int)R.Stone]=1;Check(game.DecideSeat(0,"break")!=null,"Retired a loaded hull.");
                    ship.Hold[(int)R.Stone]=0;Act("break");Review();
                    Check(!game.State.Vessels.ContainsKey(ship.Id) && game.State.Citizens[mariner].Embarked==0 &&
                        V("retired")==1 && V("wood")==6 && n.Amount(R.Wood)==16 && game.DecideSeat(0,"break")!=null,"Salvage duplicated cargo, crew or hull.");
                    Act("refit");Review();Check(n.Amount(R.Wood)==13 && game.DecideSeat(0,"refit")!=null,"Reused the same salvaged timber twice.");
                    break;
                }
            }
            s.Set("risk",90);
            try{SeatWorksRules.Validate(s);throw new InvalidOperationException($"Corrupt industrial register accepted #{number}.");}
            catch(InvalidDataException){}
        }
        foreach(int age in new[]{1,5,9,11,14})
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==314).Key};
            var game=Simulation.New(rules,42,setup,new WorldSettings(Ages:new AgesSettings(age,age)));
            game.State.Nations[0].SetTreasury(200);Check(game.DecideSeat(0,"glass")==null,"No Age kiln.");
            game.WorksTestDay();
            foreach(var sim in new[]{game,Simulation.Load(rules,game.Save())})
            {
                sim.WorksTestDay();sim.WorksTestSite(B.School);Check(sim.DecideSeat(0,"cases")==null,"No teaching case.");
                int grade=age switch{1=>0,5=>1,9=>2,11=>3,_=>4};
                Check(sim.State.Nations[0].Seat.Read("bonusDays")==4+grade,"Teaching programme stage lost.");
            }
        }
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal void WorksTestDay(){var n=State.Nations[0];WorksDay(n);n.Seat.Acted=0;}
        internal Building WorksTestSite(BuildingKind kind,int offset=0)
        {
            var b=AddBuilding(0,kind,State.Nations[0].Capital+new Point(14,offset),1);
            var worker=AddCitizen(0,b.Position,34);worker.Workplace=b.Id;worker.Activity=Activity.Working;
            RefreshAssignments();RefreshPeople();return b;
        }
        internal Vessel WorksTestHull()
        {
            var port=WorksTestSite(B.Dock);
            var ship=new Vessel{Id=State.NextId++,Nation=0,Kind=VesselKind.CoastalScout,HomePort=port.Id,Health=Rules.Vessels[VesselKind.CoastalScout].Health};
            var sailor=AddCitizen(0,port.Position,34);ship.Crew=[sailor.Id];sailor.Embarked=ship.Id;
            State.Vessels.Add(ship.Id,ship);
            for(int x=-170;x<=170;x+=5)
            for(int y=-170;y<=170;y+=5)
            {
                Point coast=new(x,y);
                if(!Terrain.Walkable(coast) || Berth(coast) is not Point berth)continue;
                port.Position=coast;ship.Position=sailor.Position=berth;
                if(WorksBerth(State.Nations[0],ship)!=null)return ship;
            }
            throw new InvalidOperationException("Test fixture needs a workable landing.");
        }
    }
}
