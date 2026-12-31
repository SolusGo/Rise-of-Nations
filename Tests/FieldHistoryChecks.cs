namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void FieldHistoryTrial(Balance rules)
    {
        var s=New(rules,42,world:new(MapSize.Large,2,LocalStores:true));
        foreach(var n in s.State.Nations)n.Computer=false;
        var p=s.State.Nations[0].Capital+new Point(0,15);
        var archer=s.Battalion(0,1,p,UnitKind.Archer)[0];
        var opponent=s.Battalion(1,1,p+new Point(0,6),UnitKind.Infantry)[0];
        var other=s.Battalion(0,1,p+new Point(2,0),UnitKind.Infantry)[0];
        var tower=s.AddBuilding(0,BuildingKind.Watchtower,p+new Point(5,3),1);
        var depot=s.AddBuilding(0,BuildingKind.TownHall,p-new Point(0,39),1);
        s.Borders.Update();
        var company=new Company{Id=s.State.NextCompanyId++,Nation=0,Name="Relief",Members=[archer.Id]};
        s.State.Companies.Add(company.Id,company);
        archer.Company=company.Id;
        var worker=s.AddCitizen(0,archer.Position,25);
        worker.Resupply=new(depot.Id,company.Id);
        archer.ShotsUsed=ArrowBundle;
        archer.Rations=0;
        worker.Cargo=1;
        worker.CargoKind=Resource.Wood;
        worker.CargoAlreadyCounted=true;
        s.FieldShot(archer,opponent.Position,1,1);
        s.RecordCombat(0,archer,archer.Position,1,opponent.Position,opponent,false,missile:true);
        var battle=s.State.ActiveBattles.Values.Single();
        ExpectField(battle.ObjectiveSite==tower.Id && battle.First.Shots==1,"Battle objective or pre-impact launch");
        ExpectField(battle.First.Supplies==null,"Unissued cargo counted as supply");
        s.CarryRations(worker,worker.Resupply);
        ExpectField(worker.Cargo==0 && archer.ShotsUsed==0,"Carrier did not refill quiver");
        worker.Cargo=.5f;
        worker.CargoKind=Resource.Food;
        worker.CargoAlreadyCounted=true;
        s.CarryRations(worker,worker.Resupply);
        archer.EquipmentWear=60;
        s.IssueKit(archer,Resource.Tools);
        s.BattleMeal(archer,.25f);
        s.BattleMeal(other,4);
        s.BattleDelivery(other,Resource.Food,7);
        ExpectField(battle.First.Rations==.25f && battle.First.Supplies is
            {Food:.5f,ConvoyFood:.5f,DistantFood:.5f,Wood:1,Tools:1,ConvoyAmmo:ArrowBundle,DistantAmmo:ArrowBundle,ConvoyRepairs:0},
            "Carrier, food consumption, repair or bystander attribution");
        var overlap=new Engagement{Id=999,First=new(){Nation=0},Second=new(){Nation=1},
            ServiceHits=new(){[archer.Id]=1},LastAction=s.Tick};
        s.State.ActiveBattles.Add(overlap.Id,overlap);
        s.BattleDelivery(archer,Resource.Food,2);
        ExpectField(battle.First.Supplies!.Food==.5f && overlap.First.Supplies==null,
            "Delivery credited to two simultaneous battles");
        s.State.ActiveBattles.Remove(overlap.Id);
        s.RecordCombat(0,archer,archer.Position,1,opponent.Position,opponent,false,missile:true,directShots:1);
        ExpectField(battle.First.Shots==2,"Direct shell expenditure missing");
        s.State.Tick+=s.BattleGap+1;
        s.CloseBattles();
        ExpectField(battle.FollowUp!=null && battle.ObjectiveResult!=null,"Missing review");
        var save=Load(rules,s.Save());
        var report=save.State.Battles[battle.Id];
        var frozen=CampaignSnapshot.Capture(save.State);
        save.State.Buildings[tower.Id].Nation=1;
        save.AddBuilding(1,BuildingKind.TownHall,battle.Position,1);
        save.Borders.Update();
        save.State.Tick=report.FollowUp!.Due-1;
        save.CloseBattles();
        ExpectField(report.FollowUp.Day==null,"Early follow-up");
        save.State.Tick++;
        save.CloseBattles();
        ExpectField(report.FollowUp.Control is {Length:9} && report.FollowUp.Objective=="owned by "+save.State.Nations[1].Name &&
            !report.FollowUp.Control.SequenceEqual(report.GroundAtClose!) &&
            report.ObjectiveResult==battle.ObjectiveResult && report.First.Supplies?.ConvoyAmmo==ArrowBundle &&
            frozen.Battles[battle.Id].FollowUp!.Day==null && save.FieldArmy.BattleSurveys.Count==0,"Review lost evidence, replayed or mutated snapshot");
        var hidden=New(rules,42,world:new(MapSize.Large,2,Reconnaissance:true));
        var fog=new Engagement{Position=hidden.State.Nations[0].Capital,First=new(){Nation=0},Second=new(){Nation=1}};
        hidden.SurveyBattleGround(fog,false);
        ExpectField(fog.ControlAtContact==-2 && fog.ObjectiveSite==0 && hidden.GroundSample(fog).All(v=>v==-2),
            "Unobserved objective or ground information disclosed");
        Console.WriteLine("PASS actual carrier deliveries, repairs, food and ammunition, follow-up survey, ownership, visibility and save");
    }
}
