using Sovereign.Core;
using B=Sovereign.Core.BuildingKind;

internal static class SeatHealthChecks
{
    public static void Run(Balance rules)
    {
        static void Check(bool condition,string issue)
        {
            if(!condition)throw new InvalidOperationException(issue);
        }
        string[] opening=["tutor","register","prevention","readiness","programme","clinic","team","welfare","circle","proposal"];
        for(int number=281;number<=290;number++)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=Simulation.New(rules,42,setup,WorldSettings.Standard with {Food=number==288?new FoodSettings():null});
            var n=game.State.Nations[0];var s=n.Seat;
            n.SetTreasury(200);
            int V(string key)=>s.Read(key);
            void Act(string choice)
            {
                if(game.DecideSeat(0,choice) is {} error)throw new InvalidOperationException($"Health #{number} {choice} · {error}");
            }
            void Review(int times=1)
            {
                for(int i=0;i<times;i++)game.HealthTestReview();
            }
            Act(opening[number-281]);
            var loaded=Simulation.Load(rules,game.Save());
            Check(loaded.State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts) && loaded.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,
                $"Lost health opening #{number} on load.");
            var local=game.State.Citizens.Values.Where(c=>c.Nation==0 && c.Id!=n.Leader!.Citizen && c.Adult && c.Age<rules.RetirementAge).ToArray();
            var person=local[0];
            switch(number)
            {
                case 281:
                    Review();Act("enrol");
                    var tutor=game.State.Citizens[V("tutor")];
                    tutor.Happiness=20;Review(2);
                    Check(V("credits")==0 && game.SeatOptions(0).Crisis!=null,"Training advanced without willing supervision.");
                    tutor.Happiness=80;Act("defer");Review();Act("enrol");Review(8);Act("graduate");
                    Check(V("graduates")==1 && V("credits")==0,"Clinical education failed to settle.");
                    break;
                case 282:
                    var school=game.HealthTestSite(B.School);
                    person.Health=55;Review();Act("specialist");Review();Act("refer");Review();
                    Check(person.Health==55,"Care delivered before the second review.");
                    Review();Check(V("referrals")==1 && person.Health>55,"Referral did not deliver.");
                    Act("refer");school.Health=0;Review();
                    Check(game.SeatOptions(0).Crisis!=null && V("referrals")==1,"Lost specialist delivered care.");
                    Act("review");Check(V("risk")==0,"Referral review did not reopen service.");
                    break;
                case 283:
                    var town=game.State.Settlements.Values.First(t=>t.Nation==0 && t.Capital);
                    person.Fatigue=40;float trust=town.Loyalty;Review();Act("round-"+town.Id);
                    Check(V("priority")==1 && V("rounds")==1 && V("visits")==3 && person.Fatigue<40 && town.Loyalty>trust,"District visit did not reach local residents.");
                    break;
                case 284:
                    var casualty=local.First(c=>c.Id!=V("chief"));
                    Review();Check(game.DecideSeat(0,"rescue")!=null,"A casualty was invented.");
                    casualty.Health=42;Act("rescue");Review();Act("rescue");
                    Check(casualty.Health==70 && V("responses")==2 && V("teams")==0 && game.SeatOptions(0).Crisis!=null,"Response resources or strain lost.");
                    Review();Act("rest");Check(V("risk")==0,"Stand-down did not remove strain.");
                    break;
                case 285:
                {
                    person.Health=80;
                    var office=game.HealthTestSite(B.CivicOffice,false);
                    Review();Act("admit");Review();
                    person.WorkOrder=WorkerOrder.Hold;
                    Check(game.DecideSeat(0,"place")!=null && person.WorkOrder==WorkerOrder.Hold,"Placement replaced manual orders.");
                    person.WorkOrder=WorkerOrder.Automatic;Act("place");
                    Check(person.Workplace==office.Id && V("returns")==0,"Placement ignored vacancy or credited travel prematurely.");
                    for(int i=0;i<rules.TickRate*10 && person.Activity!=Activity.Working;i++)game.Advance();
                    Review();Check(V("returns")==1 && person.Workplace==office.Id,"Return required real employment.");
                    break;
                }
                case 286:
                {
                    var outpost=game.HealthTestTown();
                    var visitor=game.State.Citizens.Values.Single(c=>c.Nation==0 && c.Position==outpost.Center);
                    Review();Act("travel-"+outpost.Id);
                    var courier=game.State.Citizens[V("worker")];
                    Check(courier.Moving && V("visits")==0,"Rural courier teleported.");
                    for(int i=0;i<rules.TickRate*11 && courier.Moving;i++)game.Advance();
                    Review();Check(V("visits")==1 && visitor.Health>70 && V("visitsLeft")==2,
                        $"Mobile clinic failed to reach the outpost. Visits {V("visits")}, supply {V("visitsLeft")}, remaining {V("days")}, route distance {courier.Position.DistanceTo(outpost.Center)}, resident {visitor.Health} at #{visitor.Home}.");
                    break;
                }
                case 287:
                {
                    var patient=local.First(c=>c.Id!=V("lead") && c.Id!=V("partner"));
                    patient.Position=n.Capital+new Point(18,0);patient.Health=55;
                    game.HealthTestPositions();Review();
                    patient.PendingTasks=[new WorkerTask(n.Capital)];
                    Check(game.DecideSeat(0,"dispatch")!=null && patient.PendingTasks.Count==1,"Transport replaced a queued order.");
                    patient.PendingTasks=null;Act("dispatch");
                    Check(patient.Moving && patient.Health==55 && V("transfers")==0,"Transport credited at departure.");
                    for(int i=0;i<rules.TickRate*10 && (patient.Moving || game.State.Citizens[V("lead")].Moving || game.State.Citizens[V("partner")].Moving);i++)game.Advance();
                    Review();Check(patient.Health>55 && V("transfers")==1 && V("kits")==1,"Volunteer transfer failed on arrival.");
                    break;
                }
                case 288:
                {
                    var pasture=game.HealthTestSite(B.Pasture);
                    var herd=new Herd{Species=StockKind.Sheep,Adults=3,Nation=0,Health=.55f};
                    game.Food.Herds[pasture.Id]=herd;
                    Review();Act("herd");Check(herd.Health>.55f && herd.Adults==3,"Animal care created livestock.");
                    var animal=game.Food.Wildlife.First(g=>g.Plant==null && g.Count>0);
                    animal.Position=n.Capital;animal.Pressure=5;animal.Crew=null;
                    Review();Act("wild");Check(V("reviews")==2 && animal.Pressure<5 && V("risk")==4,"Wildlife care failed.");
                    Review();Act("leave");Check(V("risk")==0,"Steward leave failed.");
                    break;
                }
                case 289:
                    var attendee=local.First(c=>c.Id!=V("host"));
                    attendee.Fatigue=60;attendee.Happiness=40;
                    Review();Act("quiet");Review();Act("gather");
                    Check(V("formats")==3 && attendee.Fatigue<60 && attendee.Happiness>40 && game.SeatOptions(0).Crisis!=null,"Rest and support did not differ.");
                    Review();Act("break");Check(V("risk")==0,"Host break failed.");
                    break;
                case 290:
                    Review();Check(game.DecideSeat(0,"cover-5")!=null,"Unstaffed plan was admitted.");
                    Act("cover-1");n.SetTreasury(s.Reserve);Review(2);
                    Check(n.Treasury==s.Reserve && V("honoured")==0 && V("risk")==2,"Service crossed the reserve.");
                    n.SetTreasury(80);Review(6);
                    Check(n.Treasury==74 && V("terms")==1 && V("risk")==0,"Agreement payment or recovery failed.");
                    break;
            }
            SeatHealthRules.Validate(s);
        }
        Simulation.HealthFollowup(rules);
        Console.WriteLine("Ten health institutions, supervised education, actual referrals and journeys, animal welfare, staffing and reserve safeguards verified.");
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal void HealthTestPositions()=>RefreshPeople();
        internal void HealthTestReview(){var n=State.Nations[0];HealthDay(n);n.Seat.Acted=0;}
        internal Building HealthTestSite(BuildingKind kind,bool staff=true)
        {
            var site=AddBuilding(0,kind,State.Nations[0].Capital+new Point(13,0),1);
            if(staff)
            {
                var worker=AddCitizen(0,site.Position,34);
                worker.Workplace=site.Id;worker.Activity=Activity.Working;
            }
            RefreshAssignments();RefreshPeople();return site;
        }
        internal Settlement HealthTestTown()
        {
            var centre=State.Nations[0].Capital+new Point(29,0);
            var town=new Settlement{Id=State.NextSettlementId++,Nation=0,Name="Hillside",Center=centre,Residents=1};
            State.Settlements.Add(town.Id,town);
            var house=AddBuilding(0,B.House,centre+new Point(0,6),1);
            house.Settlement=town.Id;
            var resident=AddCitizen(0,centre,32);resident.Health=70;resident.Happiness=60;resident.NextAction=Time+Rules.SecondsPerDay*2;
            resident.Home=house.Id;
            RefreshAssignments();RefreshPeople();return town;
        }
    }
}
