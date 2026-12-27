namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckSuccessor(Balance rules,int seed)
    {
        static void Assert(bool ok,string issue)
        {
            if(!ok)throw new InvalidOperationException("Political transfer: "+issue);
        }
        var w=New(rules,seed,world:new(MapSize.Huge,20,Diplomacy:true,Ages:new(16)));
        var original=w.State.Nations[0];
        var centre=original.Capital;
        var seat=w.AddBuilding(0,BuildingKind.TownHall,centre+new Point(14,0),1);
        var town=w.AddSettlement(0,seat.Position,seat.Id,"River Assembly");
        seat.Settlement=town.Id;
        var wing=w.AddBuilding(0,BuildingKind.Airfield,centre+new Point(7,0),1);
        wing.Settlement=town.Id;
        var home=w.AddBuilding(0,BuildingKind.Airfield,centre+new Point(0,9),1);
        Citizen Staff(Building at)
        {
            var worker=w.AddCitizen(0,at.Position,26);
            worker.Workplace=at.Id;worker.Activity=Activity.Working;
            w._people.Add(at.Position,worker);return worker;
        }
        Staff(wing).Home=seat.Id;Staff(home);
        for(int j=0;j<5;j++)w.AddCitizen(0,seat.Position,35+j).Home=seat.Id;
        var rider=w.AddCitizen(0,wing.Position,33);
        rider.WorkOrder=WorkerOrder.Hold;rider.Activity=Activity.Idle;
        rider.CareerStudy=new(){Work=18};
        var problem=w.EquipAir(0,wing.Id);
        Assert(problem==null,problem??"aircraft");
        w.Wing(0,wing.Id)!.ReadyDay=w.Day;
        problem=w.AirTransfer(0,wing.Id,home.Id,[rider.Id]);
        Assert(problem==null,problem??"boarding");
        int people=w.State.Citizens.Count;
        float treasury=original.Amount(Resource.Gold);
        town.Movement=new(rider.Id,"Assembly",1,1,5,6,MovementStage.Referendum);
        original.Research.Completed.Add("frontier-theory");
        original.Research.Funded.Add("synthesis");original.Research.Progress["synthesis"]=5;
        problem=w.RecogniseIndependence(0,town.Id);
        Assert(problem==null,problem??"recognition");
        var child=w.State.Nations[20];
        Assert(w.CurrentAge(20)==16&&w.Studies(20).Chronicle[0].Era==16&&child.Research.Completed.Contains("frontier-theory")&&
            child.Research.Completed.All(id=>AgeBook.Current.ById[id].Common)&&child.Research.Funded.Count==0&&
            child.Profile!.OriginId==null,"common baseline");
        Assert(w.Wing(20,wing.Id)?.Flight!=null&&w.Wing(0,wing.Id)==null&&rider.Nation==20,"passenger allegiance");
        w=Load(rules,w.Save());
        child=w.State.Nations[20];original=w.State.Nations[0];
        child.Research.Funded.Add("synthesis");child.Research.Progress["synthesis"]=8;
        child.Research.Funded.Add("adaptive-fabrication");
        child.Research.Completed.Add("civil-shields");
        w.Reintegrate(child,original);
        Assert(original.Research.Progress["synthesis"]==8&&original.Research.Funded.Contains("adaptive-fabrication")&&
            original.Research.Completed.Contains("civil-shields")&&child.AbsorbedBy==0&&
            w.Studies(0).Chronicle.Last().Id=="reunification","union progress");
        Assert(w.State.Citizens.Count==people&&Math.Abs(original.Amount(Resource.Gold)-treasury)<.01f&&
            w.Wing(0,wing.Id)?.Flight!=null&&w.Wing(20,wing.Id)==null,"asset conservation");
        w=Load(rules,w.Save());
        for(int i=0;i<100;i++)w.AirTraffic();
        var scholar=w.State.Citizens[rider.Id];
        Assert(scholar.Nation==0&&scholar.Embarked==0&&scholar.CareerStudy?.Work==18,"scholar retained");
        var classic=New(w.Rules,seed);
        Assert(!classic.HasAges&&classic.Rules.Technologies.Count==25&&
            Load(w.Rules,classic.Save()).Rules.Technologies.Count==25&&New(w.Rules,seed,world:new(Ages:new())).Rules.Technologies.Count==281,"cross-mode rules");
        Console.WriteLine("21st country, common knowledge, an airborne scholar, funded work, reunion, save and cross-mode rule isolation passed.");
    }
}
