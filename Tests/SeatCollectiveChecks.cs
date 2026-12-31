using Sovereign.Core;

internal static class SeatCollectiveChecks
{
    public static void Run(Balance rules)
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        Simulation Start(int number,bool local=false,int age=0)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with { Traits=[],Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==number).Key };
            var sim=Simulation.New(rules,42,profiles,WorldSettings.Standard with {LocalStores=local,Ages=age>0?new AgesSettings(age,age):null});
            sim.State.Nations[0].SetTreasury(300);
            return sim;
        }
        static void Next(Simulation sim)
        {
            int target=sim.Day+1;
            while(sim.State.Nations[0].Seat.Reviewed<target)
            {
                sim.Advance();
                Check(sim.Day<=target,"Skipped a collective review.");
            }
        }
        static void Act(Simulation game,string id)
        {
            string? error=game.DecideSeat(0,id);
            Check(error==null,$"Collective #{game.State.Nations[0].Seat.Number} {id}: {error}");
        }
        for(int i=81;i<=100;i++)
        {
            var game=Start(i,i==92);
            var n=game.State.Nations[0];var s=n.Seat;
            switch(i)
            {
                case 81:
                    string sign=game.SeatOptions(0).Choices.First(c=>c.Id.StartsWith("sign-")).Id;
                    Act(game,sign);
                    s.Reserve=500;
                    game.CollectiveFixtureReview();
                    Check(s.Read("pressure")==1 && s.Read("paid")==0,"Contract ignored protected treasury.");
                    Next(game);Act(game,"mediate");
                    Check(s.Read("pressure")==0,"Mediation failed.");
                    break;
                case 82:
                    Act(game,"vote");Next(game);
                    n.Production[(int)Resource.Gold]=8;n.Consumption[(int)Resource.Gold]=0;
                    game.CollectiveFixtureReview();
                    double before=n.Treasury;
                    float household=game.State.Citizens.Values.Where(c=>c.Nation==0).Sum(c=>c.Wealth);
                    Act(game,"dividend");
                    double delta=game.State.Citizens.Values.Where(c=>c.Nation==0).Sum(c=>c.Wealth)-household;
                    Check(delta>0 && Math.Abs(before-n.Treasury-delta)<.001,"Dividend created money.");
                    break;
                case 83:
                    Act(game,"plan");
                    Check(s.Read("deadline")==game.Day+2*CampaignDate.DaysPerYear,"Incorrect planning horizon.");
                    Next(game);Act(game,"revise");
                    Check(s.Read("deadline")==0,"Quota retained after withdrawal.");
                    break;
                case 84:
                    Act(game,"nationalise");Next(game);Act(game,"license");
                    Check(s.Read("stake")==2,"Failed to return a public share to independent ownership.");
                    break;
                case 85:
                    Act(game,"pact");
                    n.Production[1]=3;n.Production[3]=2;
                    game.CollectiveFixtureReview();
                    Check(s.Read("links")==1,"Paired output missing.");
                    break;
                case 86:
                    Act(game,"convene");Next(game);Act(game,"grain");
                    Check(s.Read("agreements")==1 && s.Read("focus")==1,"Council vote missing.");
                    break;
                case 87:
                    Act(game,"allot");Next(game);Act(game,"rotate");
                    Check(s.Read("plots")==0,"Fallow field retained a beneficiary.");
                    break;
                case 88:
                    Act(game,"tender");
                    Next(game);
                    n.Production[4]=6;n.Consumption[4]=0;game.CollectiveFixtureReview();
                    double initial=n.Treasury;
                    Act(game,"services");
                    Check(initial-n.Treasury==2 && s.Read("services")==1,"Public service was free.");
                    break;
                case 89:
                    n.Ministry.Approval=75;Act(game,"campaign");Next(game);Act(game,"welfare");
                    Check(s.Read("welfare")==1 && s.Read("days")==0,"Pledge retained a spent mandate.");
                    break;
                case 90:
                    Act(game,"store");Next(game);
                    float stock=n.Amount(Resource.Food);
                    Act(game,"serve");
                    Check(Math.Abs(stock-n.Amount(Resource.Food)-game.Rules.Meal)<.001f && s.Read("family")==0,"Pantry meal miscounted.");
                    break;
                case 91:
                    Act(game,"network");Next(game);Act(game,"maintain");
                    Check(s.Read("spares")==12,"Maintenance credits lost.");
                    break;
                case 92:
                    Act(game,"apply");Next(game);
                    var hall=game.State.Buildings.Values.First(x=>x.Nation==0 && x.Kind==BuildingKind.TownHall);
                    float wood=n.Amount(Resource.Wood), physical=game.LocalStock(hall,Resource.Wood);
                    Act(game,"issue");
                    Check(s.Read("waiting")==0 && n.Amount(Resource.Wood)==wood-2 &&
                        game.LocalStock(hall,Resource.Wood)==physical-2,"Wood grant must debit the actual depot exactly once.");
                    break;
                case 93:
                    Act(game,"register");Next(game);
                    int builder=game.State.Citizens.Values.First(c=>c.Nation==0).Id;
                    game.State.History.Add(new(game.Tick,game.Day,HistoricalEventKind.StructureCompleted,0,
                        game.State.Buildings.Values.First(t=>t.Nation==0).Id,"Hall",n.Capital,"Construction",builder));
                    game.CollectiveFixtureReview();game.CollectiveFixtureReview();
                    Check(s.Read("credits")==1,"A single completed job was counted twice.");
                    Act(game,"transfer");Check(s.Read("holder")!=builder,"Transfer did not change holder.");
                    break;
                case 94:
                    Act(game,"commission");Next(game);Act(game,"materials");
                    Check(s.Read("materials")==1 && s.Read("met")==0,"Timber substitution kept previous targets.");
                    break;
                case 95:
                    Act(game,"food");Next(game);
                    foreach(var c in game.State.Citizens.Values.Where(c=>c.Nation==0))c.Hunger=10;
                    Act(game,"ballot");
                    n.Production[0]=30;game.CollectiveFixtureReview();
                    Check(s.Read("met")==1 && s.Read("days")==0,"Citizen production ballot did not settle.");
                    break;
                case 96:
                    Act(game,"negotiate");Next(game);Act(game,"withdraw");
                    Check(s.Read("pact")==0,"Freight withdrawal failed.");
                    break;
                case 97:
                    Act(game,"guarantee");Next(game);Act(game,"reduce");
                    Check(s.Read("guarantee")==1,"Bed pledge reduction failed.");
                    break;
                case 98:
                    var resident=game.State.Citizens.Values.First(c=>c.Nation==0);resident.Health=60;
                    Act(game,"clinic");Next(game);
                    Check(resident.Health>60 && s.Read("days")==4,"Clinic failed to treat a resident.");
                    break;
                case 99:
                    Act(game,"automate");Next(game);
                    Check(game.DecideSeat(0,"access")!=null,"Tool threshold bypassed.");
                    break;
                case 100:
                    Act(game,"coordinate");Next(game);
                    var people=game.State.Citizens.Values.Where(c=>c.Nation==0).ToArray();
                    foreach(var c in people){c.Happiness=80;c.Wealth=0;}
                    people[^1].Wealth=9;
                    Act(game,"gift");
                    Check(people.Sum(c=>c.Wealth)==9 && people[^1].Wealth==8,"Volunteer transfer duplicated wealth.");
                    break;
            }
            var replay=Simulation.Load(rules,game.Save());
            Check(s.Accounts.SequenceEqual(replay.State.Nations[0].Seat.Accounts) &&
                game.SeatOptions(0).Briefing==replay.SeatOptions(0).Briefing,$"Collective #{i} failed to resume.");
        }
        var late=Start(99,age:16);
        for(int i=0;i<5;i++){Act(late,"automate");Next(late);}
        Act(late,"access");
        Check(late.State.Nations[0].Seat.Read("access")==1,"Late-era automation failed to remove the tool threshold.");
        Simulation.CheckCollectiveDepth(rules);
        var invalid=Start(92);
        invalid.State.Nations[0].Seat.Set("waiting",8);
        try { Simulation.Load(rules,invalid.Save()); }
        catch(InvalidDataException) {Console.WriteLine("Twenty collective institutions, stock, transfers, late automation and invalid queues verified.");return;}
        throw new InvalidOperationException("Oversized distribution queue was accepted.");
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal void CollectiveFixtureReview()=>CollectiveDay(State.Nations[0]);
    }
}
