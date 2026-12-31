using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

internal static class SeatNomadChecks
{
    public static void Run(Balance rules)=>Simulation.CheckNomads(rules);
}

public sealed partial class Simulation
{
    internal static void CheckNomads(Balance rules)
    {
        static Building Stop(RuralTrial g,B kind,params Building[] avoid)
        {
            var sim=g.Sim;
            var point=Enumerable.Range(0,400).Select(i=>g.N.Capital+Point.Polar(i*2.4f,18+i%13)).First(p=>
                sim.Terrain.Walkable(p)&&sim.Terrain.Slope(p)<.34f&&avoid.All(x=>p.DistanceTo(x.Position)>16)&&
                sim.Navigation.Route(g.N.Capital,p).Count>0);
            var place=sim.AddBuilding(0,kind,point,1);
            if(sim.HasFood)sim.RefreshHoldings();
            return place;
        }
        static void Go(RuralTrial g,Building goal)
        {
            g.Act("go"+goal.Id);
            g.Need(g.R("appointed")==1&&g.R("to")==goal.Id,"No travelling party assigned.");
        }
        static void Walk(RuralTrial g)
        {
            foreach(string name in new[]{"carrier","rider"})
            {
                if(g.R(name)==0)continue;
                var c=g.Sim.State.Citizens[g.R(name)];
                for(int i=0;i<600&&c.Moving;i++)g.Sim.Move(c,g.Sim.Step);
                g.Need(c.Position.DistanceTo(c.WorkPoint)<2,"Party missed its destination.");
            }
            g.Next();
        }
        static void Interrupt(RuralTrial g)
        {
            g.Next(g.R("until")-g.Sim.Day);g.Warning();g.Act("regroup");g.Warning(false);
            g.Need(g.R("appointed")==0,"Expired journey retained its party.");
        }
        RuralReplay(rules,501,"research",g=>{
            var hut=Stop(g,B.School);g.Next();g.Need(g.Sim.DecideSeat(0,"go"+hut.Id)!=null,"Departed without heating fuel.");
            g.Act("heat");g.Next();Go(g,hut);Walk(g);g.Next(2);
            g.Need(g.R("reports")==1&&g.R("fuel")==6&&g.R("rest")==3,"Field observation or fuel charge incorrect.");
            g.Act("sample");g.Next(2);g.Need(g.R("fieldnotes")==1&&g.R("sample")==0&&g.R("sustain")>0,"Extended observation failed.");
        });
        RuralReplay(rules,502,"water",g=>{
            var market=Stop(g,B.Marketplace);g.Next();Go(g,market);Interrupt(g);
            g.Next();g.Act("refill");g.Next();Go(g,market);Walk(g);
            g.Need(g.R("crossings")==1&&g.R("markets")==1,"Failed to move to market.");
            int water=g.R("water");g.Act("well");g.Need(g.R("water")==water-3,"Water donation was free.");
        });
        RuralReplay(rules,503,"survey",g=>{
            var place=Stop(g,B.Farm);g.Next();g.Act("priority");g.Next();Go(g,place);Walk(g);
            g.Need(g.R("districts")==1&&g.R("focus")==2&&g.R("reach")>=14,"Frontier programme failed.");
            g.Need(g.Sim.DecideSeat(0,"go"+place.Id)!=null,"Could repeatedly survey a stationary frontier.");
            g.Act("boundary");g.Next();g.Need(g.Sim.DecideSeat(0,"boundary")!=null,"Duplicate survey reward.");
        });
        RuralReplay(rules,504,"pack",g=>{
            var hall=Stop(g,B.MeetingHouse);g.Next();g.Act("change");g.Next();Go(g,hall);Walk(g);
            g.Need(g.R("moves")==1&&g.R("office")==2&&g.R("service")>0,"Archive failed to open.");
            int days=g.R("service");g.Act("consult");g.Need(g.R("service")==days-2,"Consultation bypassed service days.");
            hall.Health=0;g.Next();g.Warning();g.Act("regroup");g.Warning(false);
            g.Need(g.R("service")==0,"A lost archive retained benefits.");
        });
        RuralReplay(rules,505,"council",g=>{
            var farm=Stop(g,B.Farm);g.Next();g.Act("nominate");g.Next();Go(g,farm);Walk(g);g.Next();
            g.Need(g.R("leases")==1&&g.R("access")>0&&g.R("steward")!=g.R("carrier"),"Independent agreement failed.");
            var branch=new RuralTrial(Load(rules,g.Sim.Save()));var paid=branch.Sim.State.Citizens[branch.R("steward")];
            double total=paid.Wealth+branch.N.Treasury;branch.Act("surrender");
            g.Need(branch.R("access")==0&&Math.Abs(paid.Wealth+branch.N.Treasury-total)<.001,"Steward compensation did not balance.");
            g.Sim.State.Citizens[g.R("steward")].Happiness=20;g.Next();g.Warning();g.Act("regroup");
            g.Need(g.R("access")==0,"Access persisted after consent ended.");
        });
        RuralReplay(rules,506,"saddle",g=>{
            var pen=Stop(g,B.Pasture);g.Next();Go(g,pen);Walk(g);
            g.Need(g.R("assemblies")==1&&g.R("rider")>0&&g.R("carrier")!=g.R("rider"),"Households did not assemble.");
            g.Act("feast");
        });
        RuralReplay(rules,507,"court",g=>{
            var place=Stop(g,B.CivicOffice);var ruler=g.Sim.State.Citizens[g.N.Leader!.Citizen];
            var old=g.N.Capital;g.Next();ruler.PendingTasks=[new WorkerTask(g.N.Capital)];
            g.Need(g.Sim.DecideSeat(0,"go"+place.Id)!=null,"Overrode a sovereign’s manual queue.");
            ruler.PendingTasks=null;Go(g,place);Walk(g);g.Next();
            g.Need(g.R("carrier")==ruler.Id&&g.R("sessions")==1&&g.R("session")>0&&g.N.Capital==old,"Royal court did not travel independently.");
            int session=g.R("session");g.Act("hear");g.Need(g.R("session")==session-2,"Petition did not use court time.");
        });
        RuralReplay(rules,508,"register",g=>{
            var hall=Stop(g,B.MeetingHouse);g.Next();var people=g.Sim.Trials(g.N);
            foreach(var c in people)c.Happiness=30;
            g.Act("vote"+hall.Id);g.Need(g.R("vote")==0,"Rejected relocation became binding.");
            foreach(var c in people)c.Happiness=80;
            g.Next();g.Act("vote"+hall.Id);g.Next();Go(g,hall);Walk(g);
            g.Need(g.R("mandates")==1&&g.R("yes")==g.R("votes"),"Failed to honour an elected destination.");
            g.Act("minutes");
        });
        RuralReplay(rules,509,"circuit",g=>{
            var a=Stop(g,B.Pasture);var b=Stop(g,B.Pasture,a);
            g.Next();g.Act("pen"+a.Id);g.Next();g.Act("pen"+b.Id);g.Next();Go(g,b);Walk(g);g.Next();
            g.Need(g.R("drives")==1&&g.R("origin")==b.Id,"Pasture inspection failed.");
            g.Act("rest");
        });
        RuralReplay(rules,510,"caravan",g=>{
            var site=Stop(g,B.House);g.Next();Go(g,site);
            var client=g.Sim.State.Citizens[g.N.Leader!.Citizen];client.Position=site.Position;client.Wealth=12;
            var merchant=g.Sim.State.Citizens[g.R("carrier")];float balance=merchant.Wealth;
            Walk(g);g.Need(g.R("sales")==1&&client.Wealth==10&&merchant.Wealth==balance+2,"Shop did not conserve customer payments.");
            g.Act("rebate");g.Need(client.Wealth==11&&merchant.Wealth==balance+1&&g.R("revenue")==1,"Merchant refund did not balance.");
        });
        RuralReplay(rules,511,"books",g=>{
            var house=Stop(g,B.House);g.Next();Go(g,house);var pupil=g.Sim.State.Citizens[g.N.Leader!.Citizen];
            pupil.Position=house.Position;Walk(g);g.Next();
            g.Need(g.R("lessons")==1&&g.R("pupil")==pupil.Id,"Lodging exchange did not teach the host.");
            pupil.Experience=124;g.Act("copy");g.Need(pupil.Experience==127,"A veteran pupil lost experience on the follow-up.");
        });
        RuralReplay(rules,512,"kit",g=>{
            var site=Stop(g,B.Warehouse);site.Health-=28;
            float before=site.Health,wood=g.N.Amount(Resource.Wood);g.Next();Go(g,site);Walk(g);g.Next();
            g.Need(g.R("contracts")==1&&site.Health>before&&g.N.Amount(Resource.Wood)==wood-2,"Mobile parts contract bypassed repair inputs.");
            float hp=site.Health;g.Act("warranty");g.Need(site.Health>hp&&g.N.Amount(Resource.Wood)==wood-4,"Extra repair bypassed inputs.");
        });
        RuralReplay(rules,513,"shelter",g=>{
            var home=Stop(g,B.House);
            var resident=g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader?.Citizen);
            resident.Home=0;g.Sim.RefreshAssignments();
            g.Next();Go(g,home);Walk(g);
            g.Need(g.R("arrivals")==1&&resident.Home==home.Id&&g.Sim.Residents(home.Id)==1,"Shelter did not assign an actual free bed.");
            g.Act("welcome");
        });
        RuralReplay(rules,514,"nets",g=>{
            var site=Stop(g,B.Dock);g.Next();g.Output(0);g.Need(g.Sim.DecideSeat(0,"go"+site.Id)!=null,"Camp opened during a supply failure.");
            g.Output(3);Go(g,site);Walk(g);g.Next();
            g.Need(g.R("camps")==1&&g.R("fishing")>0,"Seasonal camp failed.");
            var optional=new RuralTrial(Load(rules,g.Sim.Save()));optional.Act("close");optional.Need(optional.R("fishing")==0,"Rest retained the fishing benefit.");
            g.Output(0);g.Next();
            g.Need(g.R("fishing")==0,"Camp benefit persisted after supply loss.");
        });
        RuralReplay(rules,515,"map",g=>{
            var a=Stop(g,B.School);var b=Stop(g,B.MeetingHouse,a);var c=Stop(g,B.University,a,b);
            foreach(var place in new[]{a,b,c}){g.Next();g.Act("stop"+place.Id);}
            g.Next();Go(g,a);int pilgrim=g.R("carrier");Walk(g);
            g.Need(g.R("leg")==2&&g.R("to")==b.Id,"Second stage did not start.");
            var resumed=new RuralTrial(Load(rules,g.Sim.Save()));
            Walk(g);Walk(g);Walk(resumed);Walk(resumed);
            g.Need(g.R("journeys")==1&&g.R("visits")==3&&g.R("carrier")==pilgrim&&g.R("appointed")==0&&
                resumed.S.Accounts.SequenceEqual(g.S.Accounts),"Pilgrimage lost its route or its guide across a save.");
            g.Act("guide");resumed.Act("guide");g.Need(g.S.Accounts.SequenceEqual(resumed.S.Accounts),"Recorded destinations diverged.");
        });

        var drive=new RuralTrial(RuralStart(rules,509,food:true));drive.Act("circuit");
        var source=Stop(drive,B.Pasture);var destination=Stop(drive,B.Pasture,source);
        var herd=drive.Sim.Food.Herds[source.Id];var recipient=drive.Sim.Food.Herds[destination.Id];
        herd.Species=recipient.Species=StockKind.Cattle;herd.Adults=4;recipient.Adults=0;
        drive.Next();drive.Act("pen"+source.Id);drive.Next();drive.Act("pen"+destination.Id);drive.Next();
        Go(drive,destination);Walk(drive);drive.Need(drive.Sim.Food.Drives.Count==1&&herd.Adults==3,"A physical cattle drive was not registered.");
        for(int i=0;i<1500&&drive.Sim.Food.Drives.Count>0;i++)drive.Sim.MoveStockDrives();
        drive.Next();drive.Need(drive.R("drives")==1&&recipient.Adults==1&&herd.Adults==3,"Livestock was lost or duplicated.");
        recipient.Pasture=.5f;drive.Act("rest");drive.Need(recipient.Pasture>.6f&&recipient.Adults==1,"Grazing rest changed stock.");
        foreach(int age in new[]{1,5,9,11,14})
        {
            var g=new RuralTrial(RuralStart(rules,503,age:age));g.Act("survey");g.Next();var farm=Stop(g,B.Farm);Go(g,farm);Walk(g);
            foreach(var saved in new[]{g,new RuralTrial(Load(rules,g.Sim.Save()))})
            {
                int era=saved.Sim.MandateEra(saved.N);saved.Need(saved.R("window")==4+era,"Lost follow-up window.");
                saved.Act("boundary");saved.Need(saved.R("sustain")==3+era,"Wrong survey benefit for era.");
                saved.Next(3+era);saved.Need(saved.R("sustain")==0,"Survey benefit did not expire.");
            }
        }
    }
}
