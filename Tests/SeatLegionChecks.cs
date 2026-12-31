namespace Sovereign.Core;

internal static class SeatLegionChecks
{
    public static void Run(Balance rules)=>Simulation.CheckLegionInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckLegionInstitutions(Balance rules)
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        Simulation Start(int number,int age=0)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==number).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Ages:age==0?null:new AgesSettings(Start:age)));
            var n=sim.State.Nations[0];n.SetTreasury(500);
            n.Stock[(int)Resource.Food]=150;n.Stock[(int)Resource.Wood]=100;
            return sim;
        }
        string[] openings=["school","sector1","zone-","chapter","broker","register","ward-","design","roll","maps","class","depot","town-"];
        for(int id=166;id<=178;id++)
        {
            var game=Start(id);var nation=game.State.Nations[0];
            var resident=game.State.Citizens.Values.First(c=>c.Nation==0 && c.Id!=nation.Leader!.Citizen && c.Home>0);
            if(id==175)
            {
                float meals=nation.MealCoverage;
                nation.MealCoverage=.35f;
                var maps=game.SeatOptions(0).Choices.Single(x=>x.Id=="maps");
                Check(maps.Priority==0 && maps.Problem==null,"Map procurement must be optional during food shortages.");
                nation.MealCoverage=meals;
            }
            if(id==178)resident.ServiceDays=8;
            if(id==170)resident.Wealth=12;
            string action=openings[id-166];
            var first=game.SeatOptions(0).Choices.FirstOrDefault(x=>x.Problem==null && x.Id.StartsWith(action));
            Check(first!=null && game.DecideSeat(0,first.Id)==null,$"Missing opening for military government {id}.");
            var fork=Load(rules,game.Save());
            foreach(var sim in new[]{game,fork})
            {
                var n=sim.State.Nations[0];var s=n.Seat;var w=sim.State;
                var centre=n.Capital;
                int R(string key)=>s.Read(key);
                void Act(string a)
                {
                    if(sim.DecideSeat(0,a) is {} issue)throw new InvalidOperationException($"{id} · {a} · {issue}");
                    SeatLegionRules.Validate(s);
                }
                void Next(int count=1)
                {
                    for(int i=0;i<count;i++)
                    {
                        w.Tick+=(long)(sim.Rules.TickRate*sim.Rules.SecondsPerDay);
                        sim.LegionDay(n);sim.CheckInstitution(n,true);SeatLegionRules.Validate(s);
                    }
                }
                void Crisis(bool expected=true)=>Check((sim.SeatOptions(0).Crisis!=null)==expected,$"Unexpected military crisis at {id} day {sim.Day}.");
                var troop=sim.TrialRanks(0,3,centre+new Point(0,9),id==166?UnitKind.Archer:id==175?UnitKind.Scout:UnitKind.Infantry,3);
                foreach(var p in troop){p.ServiceDays=5;p.Happiness=80;p.Rations=2;}
                var force=sim.FormCompany(0,troop.Select(c=>c.Id),"Vanguard")!;
                var chief=w.Citizens[force.Commander];
                var untouched=troop.First(c=>c.Id!=chief.Id);
                untouched.Orders.Add(new(Order.Patrol,centre+new Point(32,0),Formation.Column));
                void Position(float x,float y)
                {
                    foreach(var p in troop)p.Position=centre+new Point(x,y);
                    sim.RefreshPeople();
                }
                switch(id)
                {
                    case 166:
                        Next();Act("enter-"+chief.Id);Next();Act("coach");Next();Act("trial1");
                        Check(R("qualified")==1 && chief.Experience>=2 && chief.ShotsUsed==4,"Trial without arrows or experience.");
                        Next(10);Crisis();Act("festival");Crisis(false);break;
                    case 167:
                    {
                        Position(32,0);Next();Act("post-"+force.Id);Next(2);
                        var reserves=sim.TrialRanks(0,1,centre+new Point(0,10),UnitKind.Infantry,1);
                        reserves[0].ServiceDays=4;reserves[0].Position=centre+new Point(33,0);
                        var relief=sim.FormCompany(0,[reserves[0].Id],"Relief")!;
                        Act("rotation");Check(R("corps")==relief.Id && R("reliefs")==1,"Company handoff ignored.");
                        Next(7);Crisis();Act("withdraw");Crisis(false);break;
                    }
                    case 168:
                    {
                        Next(3);Crisis();Act("inspect");Crisis(false);
                        int offset=5;
                        foreach(var kind in new[]{BuildingKind.Gate,BuildingKind.Wall,BuildingKind.Wall,BuildingKind.Watchtower})
                            sim.AddBuilding(0,kind,centre+new Point(offset+=3,0),1);
                        Next();Check(R("readiness")>=4 && R("ready")==1,"Real walls, defenders, gate and tower not integrated.");break;
                    }
                    case 169:
                        Next();Act("bind-"+force.Id);Next();Act("vow1");Next(3);
                        Check(R("honours")==1 && chief.Experience>0,"Vow failed at capital.");
                        Act("vow3");Next(3);Crisis();Act("absolve");Crisis(false);break;
                    case 170:
                    {
                        var patron=w.Citizens[R("client")];float wallet=patron.Wealth;double cash=n.Treasury;
                        Next();Act("detail-"+force.Id);Next();Act("sign");foreach(var p in troop)p.Position=patron.Position;
                        Next(2);Check(R("contracts")==1 && patron.Wealth==wallet-2 && n.Treasury==cash+2,"Mercenary fee was not a real transfer.");
                        Act("broker");Next();Act("detail-"+force.Id);Next();Act("sign");Position(60,0);Next(4);
                        Crisis();Act("settle");Crisis(false);break;
                    }
                    case 171:
                    {
                        var protectedWorker=w.Citizens[resident.Id];protectedWorker.WorkOrder=WorkerOrder.Hold;
                        Next();float wood=n.Amount(Resource.Wood);
                        Act("call1");
                        int levy=R("levy0");var volunteer=w.Citizens[levy];
                        Check(levy!=resident.Id && protectedWorker.Unit==null && protectedWorker.WorkOrder==WorkerOrder.Hold &&
                            volunteer.Unit==UnitKind.Militia && volunteer.Company!=0 &&
                            n.Amount(Resource.Wood)==wood-rules.Units[UnitKind.Militia].Cost[Resource.Wood],"Nonconsensual or free volunteer unit.");
                        volunteer.Orders.Add(new(Order.Move,centre,Formation.Line));Next(7);Crisis();
                        Check(volunteer.Unit==UnitKind.Militia && volunteer.Orders.Count==1,"Orders erased on term expiry.");
                        volunteer.Orders.Clear();Next();Crisis(false);
                        Check(volunteer.Unit==null && R("returned")==1 && volunteer.ReenlistAfter>sim.Day,"Temporary service did not end.");break;
                    }
                    case 172:
                    {
                        var ward=w.Citizens[n.Leader!.Citizen];
                        foreach(var p in troop)p.Position=ward.Position;
                        Next();Act("guard-"+force.Id);Next();Act("detail");Next(3);
                        Check(R("elite")==5 && chief.Experience>0,"Royal detail did not qualify.");
                        Position(42,0);Next(3);Crisis();Act("replace");Crisis(false);break;
                    }
                    case 173:
                        Next();Act("builder-"+chief.Id);Next();Act("frame");Next(2);Act("certify");
                        Check(R("engineers")==1 && R("certified")==chief.Id && n.Amount(Resource.Wood)==96,"Prototype lacked a physical cost or engineer.");
                        Next();Act("design");Next(5);Crisis();Act("scrap");Crisis(false);break;
                    case 174:
                        Next();Act("count");Check(R("mandate")==1,"Service vote ignored the paid company.");
                        Next(11);Crisis();Act("civilian");Crisis(false);break;
                    case 175:
                        troop[0].Position=centre+new Point(24,0);troop[1].Position=centre+new Point(-24,0);
                        Next();Act("ranger-"+troop[0].Id);Next();Act("ranger-"+troop[1].Id);Next();
                        Check(R("network")==2 && R("reports")==2,"Dispersed reports lost.");
                        Position(0,6);Next(6);Crisis();Act("recall");Crisis(false);break;
                    case 176:
                        Next();Act("lead-"+chief.Id);Next(3);Act("examine");
                        Check(R("graduates")==1 && R("graduate")==chief.Id && chief.Experience>=4,"Practical examination failed.");
                        Next();Act("class");Next(8);Crisis();Act("review");Crisis(false);break;
                    case 177:
                        Next();Act("expedition-"+force.Id);Next();
                        Position(60,0);Next(2);Check(R("stage")==3,"No distant assembly.");
                        Position(0,8);Next();Check(R("expeditions")==1,"Expedition did not return.");
                        Act("expedition-"+force.Id);foreach(var p in troop)p.ShortMeals=2;
                        Next(3);Crisis();Act("abort");Crisis(false);break;
                    case 178:
                    {
                        Next();Act("grant");var veteran=w.Citizens[R("veteran")];
                        float initial=veteran.Wealth;double before=n.Treasury;
                        Next();Check(veteran.Wealth==initial+1 && n.Treasury==before-1,"Veteran pension not conserved.");
                        Act("privilege1");veteran.Home=0;Next(3);Crisis();Act("relinquish");Crisis(false);break;
                    }
                }
                Check(untouched.Orders is [{Order:Order.Patrol,Formation:Formation.Column}] && untouched.Company==force.Id,
                    $"A government action replaced existing military orders ({id}).");
            }
            var left=game.State.Nations[0].Seat;var right=fork.State.Nations[0].Seat;
            Check(left.Accounts.SequenceEqual(right.Accounts) && left.Log.SequenceEqual(right.Log),$"Military ledger replay divergence {id}.");
        }
        foreach(int age in new[]{1,5,9,11,14})
        {
            var sim=Start(173,age);
            Check((sim.SeatOptions(0).Choices.Single(x=>x.Id=="counterweight").Problem==null)==(age>4),"Technology did not change siege choices.");
        }
        var invalid=Start(175).State.Nations[0].Seat;invalid.Set("ranger0",1);invalid.Set("ranger2",1);
        bool rejected=false;
        try{SeatLegionRules.Validate(invalid);}catch(InvalidDataException){rejected=true;}
        Check(rejected,"Duplicate ranger accepted.");
        LegionDepth(rules);
        Console.WriteLine("Military governments 166–178 · company deployment and command preservation, physical costs, delayed demobilisation, crises and recovery, replay and five Ages.");
    }
}
