namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void FieldAgeTrial(Balance rules)
    {
        var game=New(rules,42,world:new(MapSize.Large,2,Ages:new(3,4,Cost:.1f,Management:StudyManagement.Manual)));
        foreach(var nation in game.State.Nations)nation.Computer=false;
        var n=game.State.Nations[0];
        var college=game.Studies(0);
        var barracks=game.AddBuilding(0,BuildingKind.Barracks,n.Capital+new Point(-12,-2),1);
        var trainer=game.State.Citizens.Values.First(c=>game.CanOrder(c,0) && c.Workplace==0);
        ExpectField(game.AssignWorkplace(0,[trainer.Id],barracks.Id).Accepted==1,"Training post unavailable");
        // Add civilian volunteers near the barracks, then pay and wait for
        // their full recruitment. No technologies are granted directly.
        game.AddCitizen(0,game.BuildingEntrance(barracks),24);
        game.AddCitizen(0,game.BuildingEntrance(barracks)+new Point(0,1),29);
        game.RefreshPeople();
        ExpectField(game.Recruit(0,barracks.Id,UnitKind.Archer)?.Contains("Composite bows")==true,
            "Age III trained an archer before research");
        foreach(var key in new[]{"composite-bows","bronze-casting","writing","shield-casting","wheel","surveying","crop-rotation","reckoning"})
            ExpectField(n.Research.Queue.Contains(key) || college.Plan.Contains(key) || game.PlanStudy(0,key),"Cannot study "+key);
        for(int i=0;i<rules.TickRate*30 && !n.Research.Completed.Contains("composite-bows");i++)game.Advance();
        foreach(var unit in new[]{UnitKind.Archer,UnitKind.Spearman})
        {
            var problem=game.Recruit(0,barracks.Id,unit);
            ExpectField(problem==null,$"Recruitment of {unit} after research: {problem}");
        }
        for(int i=0;i<rules.TickRate*rules.SecondsPerDay*10 &&
            (barracks.Queue.Count>0 || !game.GateProgress(0).Met);i++)game.Advance();
        var trained=game.State.Citizens.Values.Where(c=>c.Nation==0 && c.Unit!=null).ToArray();
        ExpectField(game.GateProgress(0).Met && trained.Length==2,
            $"Transition not ready: {game.GateProgress(0).Summary}, {game.StudySummary(0)}, {trained.Length} recruited");
        var bow=trained.Single(c=>c.Unit==UnitKind.Archer);
        var wing=game.MusterWing(0,trained.Select(c=>c.Id),1,"Border guard")!;
        var post=n.Capital+new Point(0,18);
        ExpectField(game.FormationIssue(wing,Formation.PikeSquare)!=null &&
            game.Deploy(wing,new(new(Formation.Line,Facing:new(0,1)),post,Manoeuvre.Move)).Count(slot=>slot.Accepted)==2,
            "Bronze formation permissions or dispatch");
        game.FieldSeconds(6);
        var enemy=post+new Point(0,8);
        game.DeployTest(game.Battalion(1,6,enemy,UnitKind.Infantry),Formation.ShieldWall,Manoeuvre.Stop,enemy);
        var shotAges=new HashSet<int>();
        game.Strike+=hit=>{if(hit.Attacker==bow.Id && hit.Ranged && hit.Defender>0)shotAges.Add(game.CurrentAge(0));};
        game.FieldSeconds(2);
        var issue=game.CommissionAge(0);
        ExpectField(issue==null,"Age project refused: "+issue);
        var branch=Load(rules,game.Save());
        for(int i=0;i<rules.TickRate*30 && game.CurrentAge(0)==3;i++){game.Advance();branch.Advance();}
        game.FieldSeconds(3);
        branch.FieldSeconds(3);
        ExpectField(game.CurrentAge(0)==4 && shotAges.SetEquals([3,4]) && college.Chronicle.Count(e=>e.Id=="entry" && e.Era==4)==1 &&
            game.FormationIssue(wing,Formation.PikeSquare)==null && game.Ranks(wing).Count()==2 && game.Save()==branch.Save(),
            $"Battle across Age transition: Age={game.CurrentAge(0)}, archer fired in {string.Join(',',shotAges)}, {game.StudySummary(0)}");
        ExpectField(game.Deploy(wing,new(wing.Plan with {Shape=Formation.PikeSquare},wing.Centre,Manoeuvre.Regroup))
            .Count(slot=>slot.Accepted)==2 && wing.Brace,"Newly unlocked Iron Age square failed to deploy");
        Console.WriteLine("PASS manual Bronze research · paid barracks training · live fire across Iron transition · square unlock and reload");
    }

    private static void FieldCampaignTrial(Balance rules)
    {
        // A live Iron Age front with local inventories. Only the initial
        // dispositions, occupants and supplies are fixtures. All orders,
        // combat, delivery, harvesting and research use the campaign tick.
        var game=New(rules,42,world:new(MapSize.Large,3,LocalStores:true,
            Ages:new(4,6,Cost:.25f,Management:StudyManagement.Automatic)));
        var n=game.State.Nations[0];
        n.Computer=game.State.Nations[1].Computer=false;
        var hall=game.State.Buildings.Values.Single(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
        var farm=game.AddBuilding(0,BuildingKind.Farm,n.Capital+new Point(-12,-2),1);
        var child=game.AddCitizen(0,n.Capital+new Point(-4,0),6);
        child.MaturesOn=game.Day+rules.ChildhoodDays;
        var farmers=game.State.Citizens.Values.Where(c=>game.CanOrder(c,0) && c.Workplace==0).Take(3).ToArray();
        ExpectField(farmers.Length==3,"Not enough workers");
        var (porter,quartermaster,farmer)=(farmers[0],farmers[1],farmers[2]);
        var post=n.Capital+new Point(0,20);
        Citizen[] Army(int owner,int count,UnitKind kind,float ahead)
        {
            var troops=game.Battalion(owner,count,post+new Point(0,ahead),kind,20);
            foreach(var c in troops)c.Rations=game.PackTarget(c);
            return troops;
        }
        var line=Army(0,20,UnitKind.Infantry,2);
        var archers=Army(0,20,UnitKind.Archer,0);
        var targets=Army(1,20,UnitKind.Infantry,9);
        var foes=Army(1,20,UnitKind.Archer,11);
        var hungry=line[10];
        hungry.Rations=0;
        var bow=archers[10];
        bow.ShotsUsed=Quiver;
        var missiles=game.FormCompany(0,[bow.Id],"Bow guard")!;
        var vanguard=game.FormCompany(0,[hungry.Id],"Forward guard")!;
        game.DeployTest(line,Formation.ShieldWall,Manoeuvre.Stop,line[10].Position);
        var wing=game.DeployTest(archers,Formation.Line,Manoeuvre.Stop,post);
        game.DeployTest(targets,Formation.ShieldWall,Manoeuvre.Stop,targets[10].Position);
        game.DeployTest(foes,Formation.Line,Manoeuvre.Stop,foes[10].Position);
        int received=0,fired=0,underFire=0;
        long lastHit=0;
        game.Strike+=attack=>
        {
            if(attack.Attacker==bow.Id && attack.Ranged)fired++;
            if(attack.Nation!=1 || !attack.Ranged || attack.Defender==0)return;
            received++;
            lastHit=game.Tick;
            if(porter.Cargo>0 && porter.Moving)underFire++;
        };
        for(int tick=0;tick<rules.TickRate*3 && received==0;tick++)game.Advance();
        ExpectField(received>0 && fired==0,"No incoming fire or empty quiver fired");
        game.SetTax(0,.14f);
        ExpectField(game.OrderWorkers(0,[farmer.Id],farm.Position,game.GatherAt(farm.Position,0))==1,"Farm order rejected during battle");
        ExpectField(game.AssignCompanySupply(0,[porter.Id],hall.Id,missiles.Id)==1 &&
            game.AssignCompanySupply(0,[quartermaster.Id],hall.Id,vanguard.Id)==1,"Supply order rejected during battle");

        var empty=Load(rules,game.Save());
        empty.State.Buildings[hall.Id].Inventory![(int)Resource.Wood]=0;
        empty.RecountLocalStocks();
        empty.FieldSeconds(7);
        ExpectField(Arrows(empty.State.Citizens[bow.Id])==0 && empty.State.Citizens[porter.Id].CargoKind!=Resource.Wood,
            "Empty depot supplied arrows");

        var startDay=game.Day;
        var other=game.State.Nations[2];
        var progress=n.Research.Completed.Count;
        var otherProgress=other.Research.Completed.Count;
        bool loaded=false,food=false,delivered=false;
        Simulation? replay=null;
        for(int t=0;t<rules.TickRate*(rules.SecondsPerDay+3);t++)
        {
            var before=game.LocalStock(hall,Resource.Wood);
            game.Advance();
            replay?.Advance();
            if(!loaded && porter is {CargoKind:Resource.Wood,Cargo:>0})
            {
                ExpectField(porter.CargoAlreadyCounted && porter.Cargo==2 && before-game.LocalStock(hall,Resource.Wood)==2 &&
                    Arrows(bow)==0 && game.InspectEquipment(missiles).Wood==2,"In-transit ammunition or depot debit");
                loaded=true;
            }
            if(quartermaster is {CargoKind:Resource.Food,Cargo:>0,CargoAlreadyCounted:true})food=true;
            if(loaded && porter.Cargo>0 && porter.Moving && replay==null)replay=Load(rules,game.Save());
            if(loaded && !delivered && porter.Cargo==0)
            {
                ExpectField(!porter.CargoAlreadyCounted && bow.Position.DistanceTo(porter.Position)<3.5f &&
                    Arrows(bow)>ArrowBundle,"Ammunition did not reach the archer");
                delivered=true;
            }
        }
        ExpectField(underFire>0 && delivered && fired>0 && food && vanguard.LastRationDelivery>0 && hungry.Rations>0 &&
            bow.Company==missiles.Id && bow.Field!.Wing==wing.Id,
            $"Supply result: {underFire} incoming shots en route, loaded={loaded}, delivered={delivered}, fired={fired}, food={food}, rations={hungry.Rations}");
        ExpectField(game.Day>startDay && lastHit>=rules.TickRate*rules.SecondsPerDay &&
            n.LastHarvest>0 && n.Production[(int)Resource.Food]>0 && n.Consumption[(int)Resource.Food]>0 &&
            child.Age>6 && farmer.LastBudget.Tax>0 && other.Consumption[(int)Resource.Food]>0,
            $"Daily economy during battle: last hit={lastHit}, harvest={n.LastHarvest}, food={n.Production[(int)Resource.Food]}/{n.Consumption[(int)Resource.Food]}, age={child.Age}, tax={farmer.LastBudget.Tax}, third nation={other.Consumption[(int)Resource.Food]}");
        ExpectField((n.Research.Completed.Count>progress || n.Research.Progress.Values.Any(v=>v>0)) &&
            (other.Research.Completed.Count>otherProgress || other.Research.Progress.Values.Any(v=>v>0)),
            $"Automatic learning during battle: {game.StudySummary(0)} / {game.StudySummary(2)}");
        ExpectField(replay!=null && replay.Save()==game.Save(),"Campaign diverged after reloading the moving supply carrier");
        Console.WriteLine($"PASS 80 soldiers · {underFire} incoming shots in transit · physical arrows and rations · empty depot · harvest, meals, wages, child growth, research, third nation and reload");
    }
}
