namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckStandingProposals(Balance rules)
    {
        const string project="steam-engines";
        static void Need(bool ok,string msg)
        {
            if(!ok)throw new InvalidOperationException("Standing proposals · "+msg);
        }
        static Simulation Start(Balance rules,bool local)
        {
            var game=New(rules,42,world:new WorldSettings(LocalStores:local,Diplomacy:true));
            var n=game.State.Nations[0];
            var school=game.AddBuilding(0,BuildingKind.University,n.Capital+new Point(0,12),1);
            var scholar=game.IdleWorkers(0).First();
            scholar.Workplace=school.Id;scholar.Activity=Activity.Working;scholar.Position=school.Position;
            n.Research.Completed.UnionWith(rules.Technologies[project].Requires);
            n.SetTreasury(150);
            var source=local?game.AddBuilding(0,BuildingKind.Warehouse,school.Position+new Point(48,0),1):null;
            if(source!=null)source.Inventory=new float[Nation.ResourceCount];
            foreach(var item in new[]{Resource.Fuel,Resource.Steel})
            {
                n.Stock[(int)item]=30;
                if(source!=null)source.Inventory![(int)item]=30;
            }
            game.RefreshPeople();game.RefreshAssignments();
            return game;
        }
        static SeatStandingOrder Pending(Simulation g)=>g.State.Nations[0].Seat.Orders!.Standing!.Single();
        static void Approve(Simulation g)=>Need(g.ConfirmStanding(0,Pending(g),true)==null,"Review refused.");
        static void Dawn(Simulation g,int days=1)
        {
            g.State.Tick+=(long)(g.Rules.TickRate*g.Rules.SecondsPerDay*days);
            var owner=g.State.Nations[0];
            g.ReviewStandingOrders(owner);
            owner.Seat.Validate(g.Day,owner.Seat.Number);
        }
        static string Reason(Simulation g)=>g.ReviewStanding(0,Pending(g)).Hold??"";
        var grant=Start(rules,false);
        var n=grant.State.Nations[0];
        Need(grant.ScheduleStanding(0,StandingKind.Grant,"unknown")!=null&&n.Seat.Orders==null,"Invalid quote modified orders.");
        Need(grant.ScheduleStanding(0,StandingKind.Grant,project)==null&&grant.ScheduleStanding(0,StandingKind.Grant,project)!=null,"Duplicate grant.");
        var controls=n.Seat.Orders!;
        Dawn(grant);
        Need(!Pending(grant).Approved&&n.Research.Queue.Count==0,"Unsigned grant funded.");
        Approve(grant);
        grant.SetDecisionControl(0,DecisionControl.Manual);
        Need(!Pending(grant).Approved,"Manual mode left a live approval.");
        Approve(grant);
        controls.Ceiling=5;
        Need(Reason(grant).Contains("fee"),Reason(grant));
        controls.Ceiling=100;controls.MaterialReserve=20;
        Need(Reason(grant).Contains("Stock"),"Grant ignored reserved materials.");
        controls.MaterialReserve=0;n.Seat.Reserve=100;
        Need(Reason(grant).Contains("treasury"),"Grant ignored the treasury reserve.");
        n.Seat.Reserve=20;grant.PauseResearch(0,true);
        Need(Reason(grant).Contains("Resume"),"Research pause ignored.");
        grant.PauseResearch(0,false);n.MealCoverage=.8f;Dawn(grant);
        Need(n.Treasury==150&&n.Research.Queue.Count==0&&Reason(grant).Contains("meal"),"Famine grant.");
        n.MealCoverage=1;
        var previous=Pending(grant);
        controls.Standing![0]=previous with {Term=previous.Term+1};
        Dawn(grant);Need(!Pending(grant).Approved,"Approval inherited by another term.");Approve(grant);
        var saved=grant.Save();
        for(int i=0;i<2;i++)Need(Reason(grant)=="",Reason(grant));
        Need(grant.Save()==saved,"Review mutated state.");
        var echo=Load(rules,saved);
        foreach(var g in new[]{grant,echo})
        {
            Dawn(g);
            var nation=g.State.Nations[0];
            Need(nation.Research.Queue.Single()==project&&nation.Research.Funded.Contains(project)&&nation.Treasury==86&&
                nation.Amount(Resource.Steel)==18&&nation.Amount(Resource.Fuel)==14&&nation.Seat.Orders!.Standing==null,
                "Grant did not fund full costs exactly once.");
            g.AdvanceResearch();
            Need(nation.Treasury==86&&nation.Amount(Resource.Steel)==18&&nation.Research.Progress[project]>0,"Double grant payment or no scholar progress.");
        }
        Need(grant.Save()==echo.Save(),"Grant reload divergence.");

        var transit=Start(rules,true);
        var owner=transit.State.Nations[0];
        Need(transit.QueueTechnology(0,project)==null&&transit.ScheduleStanding(0,StandingKind.StudyDelivery,project)==null,
            "Freight proposal refused.");
        Approve(transit);
        var manual=transit.IdleWorkers(0).First();
        manual.WorkOrder=WorkerOrder.Hold;
        owner.Administration.FreeWorkers=10;
        Need(Reason(transit).Contains("worker"),"Labour reserve ignored. "+Reason(transit));
        owner.Administration.FreeWorkers=0;
        var summary=transit.ReviewStanding(0,Pending(transit));
        Need(summary.Hold==null&&summary.Worker!=manual.Id&&summary.Site!=0&&summary.Destination!=0,"No safe freight dispatch. "+summary.Hold);
        Dawn(transit);
        var driver=transit.State.Citizens[summary.Worker];
        Need(driver.Freight is {ReturnToAutomation:true}&&manual.WorkOrder==WorkerOrder.Hold,"A manual worker was reassigned.");
        Dawn(transit);
        Need(transit.State.Citizens.Values.Count(c=>c.Freight?.ResearchProject==project)==1,"Duplicate load assigned.");
        driver.Position=transit.Entrance(transit.State.Buildings[summary.Site],driver.Id);
        transit.CarryFreight(driver,driver.Freight!);
        Need(driver.Cargo>0,"No study freight collected.");
        var loaded=Load(rules,transit.Save());
        var courier=loaded.State.Citizens[driver.Id];
        Need(loaded.RemoveTechnology(0,project),"Manual cancellation failed.");
        Dawn(loaded);
        Need(loaded.State.Nations[0].Seat.Orders!.Standing==null,"Proposal survived queue removal.");
        courier.Position=loaded.Entrance(loaded.State.Buildings[summary.Destination],courier.Id);
        loaded.CarryFreight(courier,courier.Freight!);
        Need(courier.WorkOrder==WorkerOrder.Automatic&&courier.Freight==null&&courier.Cargo==0&&loaded.State.Nations[0].Amount(Resource.Fuel)==30,
            "A cancelled loaded trip lost stock or took the worker out of automation.");

        var army=New(rules,42,world:new WorldSettings(LocalStores:true));
        var home=army.State.Nations[0];
        var troops=army.Battalion(0,2,home.Capital+new Point(0,18),UnitKind.Infantry);
        var company=army.FormCompany(0,troops.Select(c=>c.Id),"Bridge watch")!;
        army.SetAutomaticSupply(company,false);
        foreach(var p in troops)p.Rations=army.PackTarget(p);
        Need(army.ScheduleStanding(0,StandingKind.FieldSupply,company:company.Id)==null,"Supply proposal refused.");
        Approve(army);Dawn(army);
        Need(!company.AutoResupply&&Reason(army).Contains("Monitoring"),"Full packs triggered delivery. "+Reason(army));
        foreach(var p in troops)p.Rations=0;
        home.Administration.Paused=true;Dawn(army);
        Need(!company.AutoResupply,"Administrative pause ignored.");
        home.Administration.Paused=false;
        var order=army.ReviewStanding(0,Pending(army));
        Need(order.Hold==null,"No company dispatch. "+order.Hold);
        Dawn(army);
        var bearer=army.State.Citizens[order.Worker];
        Need(company.AutoResupply&&bearer.Resupply is {Automatic:true}&&home.Seat.Orders!.Standing==null,"Did not activate ordinary supply.");
        var store=army.State.Buildings[order.Site];
        bearer.Position=army.Entrance(store,bearer.Id);
        army.CarryRations(bearer,bearer.Resupply!);
        Need(bearer.Cargo>0&&army.LocalStock(store,Resource.Food)>=company.CivilianFoodReserve,"Missing or unsafe food pickup.");
        bearer.Position=troops[0].Position;
        army.CarryRations(bearer,bearer.Resupply!);
        Need(troops.All(c=>c.Rations>0),"Rations never reached soldiers.");

        foreach(int age in new[]{3,4,5,6})
        {
            var early=New(rules,42,world:new WorldSettings(Nations:1,Ages:new(age)),allComputer:true);
            var debtor=early.State.Nations[0];
            debtor.SetTreasury(0);debtor.Stock[(int)Resource.Food]=150;
            debtor.MissedPay=[new(debtor.Leader!.Citizen,"Scholar","Teacher",1,false)];
            debtor.Research.Completed.Add("writing");
            debtor.Research.Completed.Remove("ledger-books");
            string target=age switch{3=>"weighed-trade",4=>"coinage",_=>"ledger-books"};
            debtor.Research.Completed.Remove(target);
            Need(early.StudyAdvice(0)==target&&early.PlanStudy(0,target)&&debtor.Research.Queue.Contains(target)&&
                !debtor.Research.Funded.Contains(target)&&!debtor.Research.Completed.Contains(target)&&debtor.Treasury==0,
                "Commercial recovery skipped a prerequisite or credited income without work.");
            debtor.MealCoverage=.6f;
            Need(!early.StudyRecommendation(0).Contains("unpaid wages"),"Study planning ignored food security.");
        }
        var academy=New(rules,42,world:new WorldSettings(Nations:1,Ages:new(16)));
        var schoolNation=academy.State.Nations[0];
        var campus=academy.AddBuilding(0,BuildingKind.University,schoolNation.Capital+new Point(7,0),1);
        var lecturer=academy.AddCitizen(0,campus.Position,35);
        lecturer.Workplace=campus.Id;lecturer.Activity=Activity.Working;
        schoolNation.Research.Completed.Add("academies");
        schoolNation.Research.Queue.Clear();schoolNation.Research.Queue.Add("synthesis");
        schoolNation.SetTreasury(60);
        academy.RefreshPeople();academy.RefreshAssignments();
        Need(academy.ScheduleStanding(0,StandingKind.Fellowship,"academies",campus:campus.Id)==null,"Missing Age grant.");
        Approve(academy);
        campus.Design!.Paused=true;Dawn(academy);
        Need(schoolNation.Treasury==60&&Reason(academy).Contains("staff"),"Paused institution took funds. "+Reason(academy));
        campus.Design.Paused=false;
        Need(Reason(academy)=="","Blocked grant. "+Reason(academy));
        Dawn(academy);
        Need(campus.Design.Order=="academies"&&schoolNation.Treasury==50&&schoolNation.Seat.Orders!.Standing==null,
            "Wrong district work or price.");
        academy.ServiceDay(schoolNation);academy.ServiceDay(schoolNation);
        Need(schoolNation.Knowledge!.GrantUntil>academy.Day&&schoolNation.Knowledge.Grant==academy.Rules.Technologies["synthesis"].Field,
            "Completed grant did not boost the active research field.");

        var held=Start(rules,false);
        var under=held.State.Nations[0];
        held.ScheduleStanding(0,StandingKind.Grant,project);Approve(held);
        under.Seat.Orders!.SuspendInWar=true;
        Need(held.DeclareWar(0,1,"Dispute")==null&&Reason(held).Contains("Wartime"),"War hold failed.");
        Dawn(held,14);
        Need(under.Seat.Orders.Standing==null&&!under.Research.Funded.Contains(project),"Expired mandate persisted.");
        held.ScheduleStanding(0,StandingKind.Grant,project);Approve(held);
        under.Ministry.Approval=70;
        Need(held.AdoptCharter(0,Government.Parliamentary)==null&&under.Seat.Orders.Standing==null,"Reform retained a proposal.");
        Console.WriteLine("Standing proposals passed research finance, delivery, carrier recovery, company supply, approval, hardship, war, expiry and transition.");
    }
}
