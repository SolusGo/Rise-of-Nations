namespace Sovereign.Core;

internal static class SeatProjectChecks
{
    public static void Run(Balance rules) {Simulation.CheckSeatProjects(rules);Simulation.CheckSeatReports(rules);}
}

public sealed partial class Simulation
{
    internal static void CheckSeatProjects(Balance rules)
    {
        static void Require(bool condition,string issue)
        {
            if(!condition)throw new InvalidOperationException(issue);
        }
        var plans=SeatFacilities.All;
        Require(plans.Count==Enumerable.Range(1,765).Count(HasSeatMechanics) && plans.Values.Select(x=>x.Name).Distinct().Count()==plans.Count && plans.Keys.All(HasSeatMechanics),"Missing institutional building.");
        foreach(var plan in plans.Values)
        {
            Require(rules.Buildings[plan.Host].Jobs>0 && rules.Nations.Governments.Values.Any(g=>g.CatalogueNumber==plan.Number),
                $"Missing government or jobs · {plan.Name}");
            Require(plan.Materials(true).Values.All(x=>x>0),"Missing conversion costs.");
        }
        foreach(var local in new[]{false,true})
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=Government.Monarchy,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(LocalStores:local));
            var nation=sim.State.Nations[0];
            var hall=sim.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
            var outside=sim.State.Buildings.Values.First(b=>b.Nation==1);
            Require(sim.CommissionSeatProject(0,outside.Id)!=null,"Foreign chamber commissioned.");
            foreach(var key in new[]{Resource.Wood,Resource.Stone})
            {
                nation.Stock[(int)key]=50;
                if(local)hall.Inventory![(int)key]=50;
            }
            nation.SetTreasury(100);
            var order=Load(rules,sim.Save());
            Require(order.ScheduleRooms(0,outside.Id)!=null && order.ScheduleRooms(0,hall.Id)==null &&
                order.ScheduleRooms(0,hall.Id)!=null && order.ApproveRooms(0,true)==null,"Conversion permissions failed.");
            order=Load(rules,order.Save());
            var owner=order.State.Nations[0];
            var pending=owner.Seat;
            var quote=pending.WorksOrder!;
            void Review()
            {
                order.State.Tick+=(long)(rules.SecondsPerDay*rules.TickRate);
                order.SeatProjectDay(owner);
            }
            try{(quote with {Gold=0}).Validate(order.Day,1);throw new InvalidOperationException("Altered quote accepted.");}
            catch(InvalidDataException){}
            order.SeatProjectDay(owner);
            Require(pending.Project==null && quote.Approved,"Quote executed on issue or lost approval.");
            pending.Reserve=99;Review();
            Require(pending.Project==null && owner.Treasury==100,"Approval ignored reserve.");
            pending.Reserve=20;
            owner.Leader=owner.Leader! with {Sequence=owner.Leader!.Sequence+1};Review();
            Require(pending.WorksOrder is {Approved:false} && order.ApproveRooms(0,true)==null,"Reign failed to revoke consent.");
            order.SetDecisionControl(0,DecisionControl.Manual);Review();
            Require(pending.WorksOrder is {Approved:false} && order.ApproveRooms(0,true)==null,"Manual control failed to revoke consent.");
            int timber=(int)Resource.Wood;
            var storage=order.State.Buildings[hall.Id].Inventory;
            owner.Stock[timber]=0;if(local)storage![timber]=0;
            Review();Require(pending.Project==null && owner.Treasury==100,"Conversion spent without materials.");
            owner.Stock[timber]=50;if(local)storage![timber]=50;
            Review();Review();
            Require(pending.WorksOrder==null && pending.Project?.Host==hall.Id && owner.Treasury==96 && owner.Amount(Resource.Wood)==44 &&
                (!local || storage![timber]==44),"Scheduled conversion did not execute exactly once.");
            order=Load(rules,sim.Save());owner=order.State.Nations[0];
            Require(order.ScheduleRooms(0,hall.Id)==null,"Final approval test unavailable.");
            order.State.Tick+=(long)(13*rules.SecondsPerDay*rules.TickRate);
            Require(order.ApproveRooms(0,true)==null,"Final day approval rejected.");
            Review();
            Require(owner.Seat.WorksOrder==null && owner.Seat.Project?.Host==hall.Id && owner.Treasury==96,
                "Final day approval did not receive a processing dawn.");
            order=Load(rules,sim.Save());owner=order.State.Nations[0];
            Require(order.ScheduleRooms(0,hall.Id)==null,"Order unavailable.");
            order.State.Tick+=(long)(13*rules.SecondsPerDay*rules.TickRate);Review();
            Require(owner.Seat.WorksOrder==null && owner.Treasury==100,"Quote failed to expire.");
            Require(order.ScheduleRooms(0,hall.Id)==null && order.ApproveRooms(0,true)==null,"Reschedule failed.");
            owner.Seat.Number=2;Review();
            Require(owner.Seat.WorksOrder==null && owner.Seat.Project==null && owner.Treasury==100,"Quote followed a different charter.");
            string? issue=sim.CommissionSeatProject(0,hall.Id);
            Require(issue==null,issue??"Commission failed.");
            Require(nation.Amount(Resource.Wood)==44 && nation.Amount(Resource.Stone)==47 && nation.Treasury==96 &&
                (!local || hall.Inventory![(int)Resource.Wood]==44),"Construction did not pay with physical materials.");
            Require(sim.CommissionSeatProject(0,hall.Id)!=null,"Duplicate commission accepted.");
            var branch=Load(rules,sim.Save());
            Require(branch.CloseSeatProject(0)==null && branch.State.Buildings[hall.Id].Improvement==null &&
                branch.State.Nations[0].Seat.Project==null,"Cancellation failed.");
            var worker=sim.State.Citizens.Values.First(c=>c.Nation==0);
            Require(sim.OrderConstruction(0,[worker.Id],hall.Id)==1,"Crew order rejected.");
            sim.WorkOnImprovement(worker,hall,hall.Improvement!,1);
            Require(hall.Improvement is {Kind:ImprovementKind.Institution,Progress:>0 and <1},"Missing real construction order.");
            var reload=Load(rules,sim.Save());
            foreach(var game in new[]{sim,reload})
            {
                var n=game.State.Nations[0];
                var site=game.State.Buildings[hall.Id];
                var project=n.Seat.Project!;
                game.WorkOnImprovement(game.State.Citizens[worker.Id],site,site.Improvement!,10);
                Require(project.Ready && site.Improvement==null,"The crew did not finish the chamber.");
                game.SeatProjectDay(n);
                Require(project.Active && project.Strength>0,"An operational chamber was inactive.");
                project.Validate();
                game.SetPublicProject(0,true);
                Require(!project.Active,"Mode changes should wait for dawn.");
                void Next()
                {
                    game.State.Tick+=(long)(rules.SecondsPerDay*rules.TickRate);
                    game.SeatProjectDay(n);
                }
                Next();
                Require(project.Active && project.PublicAccess,"Public room did not activate.");
                site.Health=game.MaxStructureHealth(site)*.45f;
                Next();
                Require(!project.Active,"Damaged chamber still operated.");
                site.Health=game.MaxStructureHealth(site);
                n.Seat.Number=2;
                Next();
                Require(!project.Active && n.Seat.Project==project,"Change of charter destroyed the historic project.");
                n.Seat.Number=1;
                Next();
                Require(project.Active && game.CloseSeatProject(0)==null && n.Seat.Project==null &&
                    site.Complete && game.State.Buildings.ContainsKey(site.Id),"Civilian conversion failed.");
            }
            Require(sim.Save()==reload.Save(),"Interrupted physical project did not replay.");
        }
        // The Age rules add a teacher slot to the hall. Small later-Age
        // capitals normally leave it empty. Civic business must not fill it.
        var start=rules.Nations.CampaignProfiles(3,42);
        start[0]=start[0] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==203).Key,Traits=[]};
        foreach(int era in new[]{4,9,12,16})
        {
            var sim=New(rules,42,start,new WorldSettings(Ages:new(era,16),Food:new FoodSettings()));
            var n=sim.State.Nations[0];
            var b=sim.State.Buildings.Values.First(x=>x.Nation==0 && x.Kind==BuildingKind.TownHall);
            Require(sim.StaffingCapacity(b)>0 && sim.Workers(b.Id)==0 && !sim.SiteOperational(b),
                "Expected an empty teaching post.");
            Require(sim.InstitutionalHost(n,b) && sim.SitesForTemple(n)==b,"The empty teaching desk closed the capital.");
            b.MinimumWorkers=1;
            Require(!sim.InstitutionalHost(n,b),"Explicit staff minimum bypassed.");
            b.MinimumWorkers=0;b.MaximumWorkers=0;
            Require(!sim.InstitutionalHost(n,b),"Explicit closure bypassed.");
            b.MaximumWorkers=null;
            b.Design!.Paused=true;
            Require(!sim.InstitutionalHost(n,b),"A paused capital provided government services.");
            b.Design.Paused=false;
            var ruler=n.Leader;n.Leader=null;
            Require(!sim.InstitutionalHost(n,b),"A vacant government supplied an unstaffed civic office.");
            n.Leader=ruler;
            var act=sim.SeatOptions(0).Choices.First(o=>o.Problem==null);
            float wood=n.Amount(Resource.Wood);
            Require(sim.DecideSeat(0,act.Id)==null && n.Amount(Resource.Wood)==wood-2 &&
                sim.Workers(b.Id)==0 && !sim.SiteOperational(b),"Civic access waived costs or supplied a teacher.");
            var restored=Load(rules,sim.Save());
            Require(restored.InstitutionalHost(restored.State.Nations[0],restored.State.Buildings[b.Id]),"Lost civic access on reload.");
        }
        var trial=rules.Nations.CampaignProfiles(3,42);
        trial[0]=trial[0] with{Government=Government.Monarchy,Traits=[]};
        var ai=New(rules,42,trial,new WorldSettings());
        var court=ai.State.Nations[0];
        court.Seat.Census.Adults=25;
        foreach(var k in new[]{Resource.Wood,Resource.Stone,Resource.Food})court.Stock[(int)k]=2000;
        court.SetTreasury(500);court.MealCoverage=1;
        Require(!ai.CivicSurplus(court),"Human control bypassed by national construction.");
        court.Computer=true;
        Require(!ai.CivicSurplus(court),"Builder automation was bypassed.");
        court.ConstructionAutomation=true;
        Require(ai.CivicSurplus(court) && HostGoal(BuildingKind.Barracks)==StrategicGoal.Deterrence &&
            HostGoal(BuildingKind.University)==StrategicGoal.Research && HostGoal(BuildingKind.Marketplace)==StrategicGoal.Trade,
            "Cabinet did not recognise viable institutional goals.");
        court.Seat.Census.Adults=12;
        Require(!ai.CivicSurplus(court),"A small town without an achievement was allowed to build.");
        court.Seat.Honours.Add("Council service");
        Require(ai.CivicSurplus(court),"A solvent, accomplished small town could not build.");
        court.Administration.Paused=true;
        Require(!ai.CivicSurplus(court),"A paused administration proposed a building.");
        court.Administration.Paused=false;
        court.Money.LastPayroll=90;
        Require(!ai.CivicSurplus(court),"An early commission risked the town's wage reserve.");
        court.Money.LastPayroll=0;
        court.Seat.Honours.Clear();
        court.Seat.Census.Adults=25;
        court.Seat.Reserve=490;
        Require(!ai.CivicSurplus(court),"Protected treasury committed to construction.");
        court.Seat.Reserve=20;
        court.Seat.Set(plans[1].Account,1);
        void ReviewAI(int day)
        {
            ai.State.Tick+=(long)((day-ai.Day)*rules.TickRate*rules.SecondsPerDay);
            ai.SeatProjectDay(court);
        }
        ReviewAI(12);
        Require(court.Seat.Project==null,"Converted a fallback hall prematurely.");
        court.MealCoverage=.7f;ReviewAI(36);
        Require(court.Seat.Project==null,"Famine ignored.");
        court.MealCoverage=1;ReviewAI(48);
        Require(court.Seat.Project is {Dedicated:false} && court.Treasury==496,"AI did not pay for shared rooms.");
        var room=ai.State.Buildings[court.Seat.Project!.Host];
        Require(ai.Builders(room)==0,"Institution stole manual workers at dawn.");
        for(int i=0;i<12;i++)ai.AddCitizen(0,room.Position,31);
        var staff=ai.State.Citizens.Values.Where(c=>c.Nation==0).ToArray();
        ai.MaintainLocalWorks(court,[room],staff,new(StrategicGoal.CivicDevelopment,48,60,1,null,"","",8,50));
        var team=staff.Where(c=>c.WorkOrder==WorkerOrder.Build && c.Workplace==room.Id).ToArray();
        Require(team.Length>0 && team.All(c=>c.AutomaticRepair),"AI crew did not join on automatic duty.");
        ai.WorkOnImprovement(team[0],room,room.Improvement!,100);
        Require(court.Seat.Project.Ready && team.All(c=>c.WorkOrder==WorkerOrder.Automatic && !c.AutomaticRepair),
            "A completed institution stranded its construction crew.");
        Console.WriteLine($"{plans.Count} institution plans. Approval, reserves, term change, expiry, construction, cancellation, payment, damage, charter change, computer construction and replay.");
    }
}
