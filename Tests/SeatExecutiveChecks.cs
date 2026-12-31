namespace Sovereign.Core;

internal static class SeatExecutiveChecks
{
    public static void Run(Balance rules)=>Simulation.CheckExecutiveOffices(rules);
}

public sealed partial class Simulation
{
    internal static void CheckExecutiveOffices(Balance rules)
    {
        RuralTrial Start(int id,int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,id,age:age));
            foreach(var c in g.Sim.Trials(g.N))c.Happiness=75;
            g.N.Stock[(int)Resource.Wood]=50;
            g.N.Stock[(int)Resource.Food]=100;
            var town=g.Sim.VotingTowns(g.N).First(t=>t.Capital);
            town.Residents=5;town.Loyalty=60;
            return g;
        }
        void Replay(RuralTrial g,Action<RuralTrial> review)
        {
            var copy=new RuralTrial(Load(rules,g.Sim.Save()));
            review(g);review(copy);
            g.Need(g.S.Accounts.SequenceEqual(copy.S.Accounts)&&g.S.Log.SequenceEqual(copy.S.Log)&&
                g.N.Treasury==copy.N.Treasury&&g.S.Trust==copy.S.Trust&&g.S.Legitimacy==copy.S.Legitimacy&&
                g.Sim.State.Citizens.Values.Select(c=>(c.Id,c.Wealth,c.Happiness,c.Hunger))
                .SequenceEqual(copy.Sim.State.Citizens.Values.Select(c=>(c.Id,c.Wealth,c.Happiness,c.Hunger))),
                "A resumed executive case diverged.");
        }
        void Branch(RuralTrial trial,Action<RuralTrial> action)=>Replay(new RuralTrial(Load(rules,trial.Sim.Save())),action);
        static Citizen Member(RuralTrial g)=>g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader!.Citizen);
        static Citizen Person(RuralTrial g,string key)=>g.Sim.State.Citizens[g.R(key)];
        static Citizen Ruler(RuralTrial g)=>g.Sim.State.Citizens[g.N.Leader!.Citizen];
        static Settlement Town(RuralTrial g)=>g.Sim.VotingTowns(g.N).Single(t=>t.Capital);

        var registry=Start(56);
        var unfinished=registry.Sim.AddBuilding(0,BuildingKind.House,registry.N.Capital+new Point(12,0),.2f);
        registry.Act("registry");registry.Next();
        registry.Need(registry.R("parcel0")==unfinished.Id,"Registry missed a real site.");
        registry.Act("survey-"+unfinished.Id);registry.Next();registry.Act("route");
        var applicant=Member(registry);applicant.Hunger=27;applicant.Home=0;
        registry.Next();
        registry.Need(registry.R("person0")!=0,"No named household file.");
        Replay(registry,g=>{
            var claimant=Person(g,"person0");float balance=claimant.Wealth;
            g.Act("appeal-"+claimant.Id);
            g.Need(Math.Abs(claimant.Wealth-balance-3)<.001f&&g.R("heard")==2&&g.R("due0")==0,"No hearing or claimant payment.");
            g.Next(12);g.Need(g.R("overdue")>0,"Overdue appeals had no consequence.");
        });

        var staff=Start(57);
        staff.Act("staff");staff.Next();staff.Act("rehearsal");
        Branch(staff,g=>{
            g.Next();int loyalty=g.R("fieldLoyalty");
            g.Act("cancel-muster");g.Next();
            g.Need(g.R("fieldLoyalty")==loyalty-5&&g.R("exerciseDay")==0&&g.R("musters")==0&&g.N.Amount(Resource.Wood)==48,"Stand-down restored equipment or awarded the muster.");
        });
        Replay(staff,g=>{
            g.Next(2);g.Need(g.R("musters")==1&&g.N.Amount(Resource.Wood)==48,"Rehearsal failed to debit the practice equipment.");
            g.Act("joint");g.Next(30);g.Warning();g.Act("mediate");g.Warning(false);
            g.Next();Person(g,"logistics").Health=0;g.Sim.RemoveCasualties();g.Next();
            g.Need(g.R("operations")==0&&g.R("logistics")==0&&g.R("programme")==0,"The dead director kept a commission.");
        });

        var army=Start(58);
        Wing Corps(int count,int name)
        {
            var ranks=army.Sim.TrialRanks(0,count,army.N.Capital+new Point(0,8+name*3),UnitKind.Infantry,8);
            foreach(var c in ranks){c.Happiness=80;c.ServiceDays=9;}
            return army.Sim.MusterWing(0,ranks.Select(c=>c.Id),name,"Staff "+name)!;
        }
        var primary=Corps(36,1);var reserve=Corps(6,2);
        var principal=army.Sim.State.Citizens[primary.Officer];
        principal.Orders.Add(new(Order.Patrol,army.N.Capital+new Point(20,10),Formation.Column));
        army.Act("oath");army.Next();
        army.Need(army.R("rival")==primary.Officer&&army.R("power")==48,"Wrong independent wing or power.");
        army.Act("countersign");
        Branch(army,g=>{
            g.Next();int power=g.R("power"),loyalty=g.R("allegiance");
            g.Act("unseal-orders");
            g.Need(g.R("power")==power+8&&g.R("allegiance")==loyalty+4&&g.R("counter")==0&&g.R("watch")==0&&
                Person(g,"rival").Orders.Count==1,"Restoring one signature changed a wing or lost the political cost.");
        });
        Replay(army,g=>{
            g.Next();
            g.Need(g.R("counter")==reserve.Officer&&g.R("power")==44,"The second officer did not constrain the first.");
            var leader=Person(g,"rival");leader.UnpaidServiceDays=5;leader.Hunger=23;
            for(int i=0;i<16&&g.R("mutinies")==0;i++)g.Next();
            g.Need(g.R("mutinies")==1&&g.R("standDown")==5,"A large unpaid command never challenged the marshal.");
            g.Warning();g.Act("amnesty");g.Warning(false);
            g.Need(leader.Orders.Count==1&&g.Sim.FieldArmy.Wings[primary.Id].Officer==primary.Officer&&g.R("allegiance")>=65,"Political settlement changed army orders.");
        });

        var seal=Start(59);
        seal.Act("seal");seal.Next();seal.Act("seal");seal.Next();seal.Act("seal");seal.Next();
        seal.Act("deputy");seal.Next();seal.Act("warrants");
        Branch(seal,g=>{
            g.Next();int warrants=g.R("warrants"),trust=g.S.Trust;
            g.Act("destroy-warrants");
            g.Need(g.R("warrants")==0&&g.R("recalled")==warrants&&g.S.Trust==Math.Min(100,trust+Math.Min(3,warrants)),"Warrant destruction lost its limits.");
        });
        Replay(seal,g=>{
            Ruler(g).Position=g.N.Capital+new Point(40,0);
            g.Next(3);g.Need(g.R("authorised")==3&&g.R("backlog")==0,"Warrants did not cover the executive’s absence.");
            g.Next(6);g.Warning();g.Act("restore");g.Warning(false);
            Ruler(g).Position=g.N.Capital;
            g.Need(g.Sim.RetireLeader(0)==null,"The seal could not be transferred.");g.Next();
            g.Need(g.R("sealHolder")==Ruler(g).Id&&g.R("authority")==1&&g.R("backlog")>0,"No disruption on succession.");
        });

        var party=Start(60);
        party.Act("caucus");party.Next();party.First("rider-");
        int speaker=party.R("speaker");
        Branch(party,g=>{
            g.Next();int end=g.R("convened");g.Act("adjourn-congress");g.Next();
            g.Need(g.R("convened")==end+1&&g.R("speaker")==speaker&&g.Sim.DecideSeat(0,"adjourn-congress")!=null,"Extension lost the rider or repeated.");
            g.Act("compromise");g.Need(g.R("kept")==1,"Rider ignored after late sitting.");
        });
        Replay(party,g=>{
            g.Next();g.Act("compromise");
            g.Need(g.R("kept")==1&&g.Sim.State.Citizens[speaker].Happiness==80,"Congress did not honour its amendment.");
            g.Next();g.Act("caucus");g.Next();g.First("rider-");g.Next(2);
            g.Need(g.R("broken")==1&&g.R("dissent")>=5&&g.R("convened")==0,"Congressionally promised amendment was forgotten.");
            g.Act("reconcile");g.Need(g.R("dissent")<=2,"Reconciliation did not help.");
        });

        var emergency=Start(61);
        var resident=Member(emergency);resident.Hunger=30;emergency.N.MealCoverage=.5f;
        emergency.Act("prepare");emergency.Next();emergency.Act("relief");
        Branch(emergency,g=>{
            g.Next();g.S.Set("strain",5);g.Act("early-sunset");g.Need(g.R("strain")==3&&g.R("expires")==g.Sim.Day+1,"Sunset was not brought forward.");g.Next();
            g.Need(g.R("powers")==0&&g.R("resolved")==0,"Early expiry counted as civilian restoration.");
        });
        Replay(emergency,g=>{
            g.Next();float stock=g.N.Amount(Resource.Food);
            g.Act("portion");
            g.Need(g.R("portions")==1&&g.N.Amount(Resource.Food)<stock&&g.Sim.State.Citizens[resident.Id].Hunger==18,"Food relief did not use real supplies.");
            g.Next();g.N.MealCoverage=1;g.N.CrowdedDays=2;
            g.Need(g.Sim.DecideSeat(0,"renew")!=null,"An unrelated housing shortage renewed a food mandate.");
            g.Act("surrender");g.Need(g.R("resolved")==1,"Resolution of the original hardship was ignored.");
            g.Next();g.N.SeatLostDay=g.Sim.Day;g.Act("continuity");g.Next(3);
            g.Need(g.R("powers")==0&&g.S.Log.Any(x=>x.Subject=="Sunset clause"),"Power did not expire under a real capital emergency.");
        });

        var patrol=Start(62);
        patrol.Act("recruit");patrol.Next();patrol.Act("recruit");patrol.Next();patrol.Act("oversight");patrol.Next();
        patrol.First("review-");
        Branch(patrol,g=>{
            g.Next();int issues=g.R("backlog");float support=Town(g).Loyalty;
            g.Act("suspend-visit");g.Need(g.R("backlog")==issues+1&&g.R("patrolEnd")==0&&Town(g).Loyalty==support,"Cancelled visit gave an award.");
        });
        Replay(patrol,g=>{
            g.Next(2);g.Need(g.R("visits")==1&&Town(g).Loyalty==65,"A real oversight visit did not help the district.");
            g.First("review-");g.Next();g.Act("rest");g.Next();
            g.Need(g.R("visits")==1&&g.R("backlog")>0,"A suspended detail completed a second visit.");
            Person(g,"guard0").Health=0;g.Sim.RemoveCasualties();g.Next();
            g.Need(g.R("staff")==1&&g.R("inspectors")==0,"Vacancy changed an innocent patrol into an inspector.");
        });

        var courier=Start(63);
        Settlement frontier=Town(courier);
        for(int i=1;i<=7;i++)
        {
            var site=courier.Build(BuildingKind.Farm,15*i);
            frontier=courier.Sim.AddSettlement(0,site.Position,site.Id,"Frontier "+i);
            site.Settlement=frontier.Id;frontier.Loyalty=60+i;frontier.Residents=5;
        }
        courier.Act("send"+frontier.Id);
        var orders=courier.Sim.NationalBulletins();
        courier.Need(orders.Any(i=>i.Title=="Order in transit"&&i.Group==BulletinGroup.Dispatches&&i.Deadline==courier.R("arrival")-1)&&
            !orders.Any(i=>i.Route==BulletinRoute.Government&&i.Group==BulletinGroup.Decisions),"Dispatch looked like an unused decision.");
        Branch(courier,g=>{
            g.Next();int eta=g.R("arrival");g.Act("countermand");
            g.Need(g.R("arrival")==eta+1&&g.R("foodOrder")==1,"Rider did not change the terms.");
            g.Next();g.Need(g.Sim.DecideSeat(0,"countermand")!=null,"Rider could be sent twice.");
        });
        Replay(courier,g=>{
            g.Next();g.Act("express");g.Next();
            g.Need(g.R("regional")==1&&g.R("signedTown")==frontier.Id,"The seventh regional destination was excluded.");
            g.Act("receipt");g.Next(g.R("receiptDay")-g.Sim.Day);
            g.Need(g.R("receipts")==1,"No return courier.");
            g.Act("send"+frontier.Id);
            var province=g.Sim.State.Settlements[frontier.Id];
            province.OccupyingNation=1;province.OccupationDays=3;province.Residents=5;
            g.Need(g.Sim.Occupant(province)==1,"No hostile occupation established.");
            g.Next();
            g.Need(g.R("arrival")==0&&g.R("delivered")==1,"An occupied province accepted a dispatch.");
        });

        var experts=Start(64);
        experts.Act("plan2");experts.Next();experts.First("audit-");
        Branch(experts,g=>{
            g.Next();int due=g.R("deadline"),goal=g.R("target");g.Act("publish-delay");g.Next();
            g.Need(g.R("deadline")==due+2&&g.R("target")==goal&&g.Sim.DecideSeat(0,"publish-delay")!=null,"Plan goal changed or revised twice.");
        });
        Replay(experts,g=>{
            var specialist=Person(g,"examiner");
            g.Build(BuildingKind.House,12);g.Build(BuildingKind.Farm,20);g.Next();
            g.Need(g.R("certified")==1&&g.R("targets")==1&&specialist.Happiness==81,"The expert ignored new buildings.");
            g.Act("plan1");g.Next();g.First("audit-");g.Next(g.R("deadline")-g.Sim.Day);g.Warning();
            g.Act("symposium");g.Next();g.Act("symposium");g.Warning(false);
            g.Need(g.R("certified")==1&&g.R("plan")==0,"An unfulfilled quota counted as success.");
        });

        var council=Start(65);
        council.Act("appoint");council.Next();council.Act("appoint");council.Next();
        council.Act("delegate-0");council.Next();council.Act("delegate-1");council.Next();
        council.Act("session");council.Next();council.Act("motion-0");
        Branch(council,g=>{
            g.Next();int due=g.R("voteEnd");g.Act("cross-bench");g.Next();
            g.Need(g.R("voteEnd")==due+2&&g.R("seal1")==3&&g.Sim.DecideSeat(0,"cross-bench")!=null,"Council extension did not transfer the vote exactly once.");
        });
        Replay(council,g=>{
            g.Build(BuildingKind.House);g.Next();
            g.Need(g.R("fulfilled")==1&&g.R("sponsor")==0,"Council did not honour the executive programme.");
            g.Act("delegate-0");g.Next(4);g.Act("session");g.Next();
            g.Need(g.Sim.DecideSeat(0,"motion-1")!=null,"Three opposition seals failed to veto a motion.");
            g.Act("motion-0");g.Next(g.R("voteEnd")-g.Sim.Day);
            g.Need(g.R("rivalry")>=4&&g.R("fulfilled")==1,"The council did not notice the missed commitment.");
            g.Act("mediate");g.Warning(false);
        });
        foreach(int age in new[]{1,5,9,11,14})
        {
            for(int id=56;id<=65;id++)
            {
                var g=Start(id,age);g.S.DelegateActions=true;
                for(int review=0;review<2;review++)
                {
                    g.Sim.State.Tick+=(long)(g.Sim.Rules.SecondsPerDay*g.Sim.Rules.TickRate);
                    g.Sim.ReviewSeat(g.N);
                }
                g.Need(g.S.Acted==g.Sim.Day,"No legal delegated opening at this Age.");
                g.Validate();
                var restored=new RuralTrial(Load(rules,g.Sim.Save()));
                restored.Need(g.S.Accounts.SequenceEqual(restored.S.Accounts),"Age opening did not round-trip.");
            }
        }
        Console.WriteLine("Executive governments 056–065 · ten paired replays, five Age bands, active appointments, oversight, crises and recovery.");
    }
}
