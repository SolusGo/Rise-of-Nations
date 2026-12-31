using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

internal static class SeatRealmChecks
{
    public static void Run(Balance rules)=>Simulation.RealmScenarios(rules);
}

public sealed partial class Simulation
{
    internal static void RealmScenarios(Balance rules)
    {
        string[] opening=["vows","script","prisms","ashes","dreams","mirror","shades","winter","sun","moon","ancestors","circle","pact","lift","clock"];
        RealmFollowup(rules);
        var failures=new List<string>();
        for(int number=611;number<611+opening.Length;number++)
        {
            try{Scenario(number);}
            catch(Exception error){failures.Add($"#{number} {error.Message}");}
        }
        if(failures.Count>0)throw new InvalidOperationException(string.Join(" · ",failures));
        void Scenario(int number)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,setup,WorldSettings.Standard with {Food=number==623?new FoodSettings():null});
            var w=game.State;var n=w.Nations[0];var s=n.Seat;n.SetTreasury(200);
            var hall=w.Buildings.Values.First(t=>t.Nation==0 && t.Kind==B.TownHall);
            int V(string k)=>s.Read(k);
            void Need(bool ok,string issue){if(!ok)throw new InvalidOperationException($"Realm #{number} · {issue}");}
            void Act(string id)
            {
                var issue=game.DecideSeat(0,id);Need(issue==null,id+" · "+issue);SeatRealmRules.Validate(s);
            }
            void Next(int times=1)
            {
                for(int i=0;i<times;i++){game.RealmDay(n);s.Acted=0;SeatRealmRules.Validate(s);}
            }
            string Find(string prefix)=>game.SeatOptions(0).Choices.FirstOrDefault(c=>c.Id.StartsWith(prefix,StringComparison.Ordinal) && c.Problem==null)?.Id??
                throw new InvalidOperationException($"Realm #{number} · Missing {prefix} choice.");
            Act(opening[number-611]);
            var loaded=Load(rules,game.Save());
            Need(s.Accounts.SequenceEqual(loaded.State.Nations[0].Seat.Accounts) && loaded.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Opening lost on reload.");
            Next();
            var people=game.Trials(n).Where(c=>c.Id!=n.Leader!.Citizen).ToArray();
            var person=people[0];
            void Dawn(int day)=>w.Tick=(long)Math.Ceiling((day-1)*rules.SecondsPerDay*rules.TickRate);
            switch(number)
            {
                case 611:
                    person.Fatigue=40;Act("guard-"+person.Id);Next();Act("vigil");Next(3);
                    Need(V("rescues")==1 && person.Fatigue<40,"A kept vow did not help the ward.");break;
                case 612:
                {
                    var tower=game.WorksTestSite(B.Watchtower);tower.Health-=25;float health=tower.Health,stone=n.Amount(R.Stone);
                    Act("root-3");Next();Act("mark-"+tower.Id);Next(4);
                    Need(V("carvings")==1 && tower.Health>health && stone-n.Amount(R.Stone)==2,"Carving failed to consume local stone or repair tower.");break;
                }
                case 613:
                {
                    var town=game.HealthTowns(n).First();float loyalty=town.Loyalty;
                    Next(2);Act("focus-"+town.Id);Next(4);Need(V("cycles")==1 && town.Loyalty>loyalty,"Missing district allocation.");break;
                }
                case 614:
                    Need(game.DecideSeat(0,"ignite")!=null,"Ember consumed without defeat.");
                    s.Legitimacy=25;Act("ignite");Next();Act("convene");Next(4);Need(V("rebirths")==1 && V("spent")==1 && s.Legitimacy>25,"No renewal.");
                    s.Trust=20;Act("ignite");Next(5);Act("review");Next();Need(game.DecideSeat(0,"ignite")!=null,"Renewal cost was refunded.");break;
                case 615:
                    person.Home=hall.Id;person.Happiness=60;Act("wish-"+person.Id);Next();Act("gather");Next();
                    Need(V("wishes")==1 && person.Happiness>=65,"Citizen wish failed.");break;
                case 616:
                {
                    Act("lens-1");n.Tax=.22f;s.Legislated=game.Day;Next(6);
                    Need(V("changes")==1 && n.Tax==.22f && V("reflection")!=55,"Mirror rewrote government decisions.");break;
                }
                case 617:
                    Next(3);Act("veil");Next(3);Need(V("loss")==3 && V("veils")==1,"Moonlight pricing failed.");break;
                case 618:
                {
                    float wood=n.Amount(R.Wood);for(int i=0;i<3;i++){Act("fuel");Next();}
                    Dawn(19);Act("heat-"+hall.Id);Next(6);
                    Need(V("winters")==1 && V("fuel")==0 && wood-n.Amount(R.Wood)==12,"Seasonal fuel did not balance.");break;
                }
                case 619:
                    Next(3);Act("sun-1");Next(3);Act("sun-2");Next(3);
                    Need(V("flares")==2 && V("rites")==1 && V("shifts")==1,"Solar reserve did not alternate uses.");break;
                case 620:
                {
                    var farm=game.WorksTestSite(B.Farm);n.Production[(int)R.Food]=10;
                    Act("night-"+farm.Id);Next(3);Need(game.DecideSeat(0,"festival")!=null,"Fair bypassed lunar phase.");
                    Dawn(4);Act("festival");Need(V("festivals")==1 && V("lanterns")==0,"Lunar fair failed.");break;
                }
                case 621:
                    person.Health=0;game.ArchiveCitizen(person);Act("remember-"+person.Id);Next(3);
                    Need(V("book0")==person.Id && V("memories")==1 && game.DecideSeat(0,"remember-"+person.Id)!=null,"Archive repeated or missing.");break;
                case 622:
                    game.Terrain.Deposits.Add(new(DepositKind.Stone,hall.Position,4));
                    game.WorksTestSite(B.Farm);game.WorksTestSite(B.Windmill,5);game.WorksTestSite(B.Foundry,10);
                    for(int i=0;i<4;i++){Act("school-"+i);Next();}
                    Need(V("assemblies")==1 && V("mask")==15,"Landscape schools failed to convene.");break;
                case 623:
                {
                    var herd=new WildGroup{Id=910012,Species=WildSpecies.Deer,Count=9,Capacity=12,Position=person.Position,Home=person.Position};
                    game.Food.Wildlife.Insert(0,herd);Act("bond-"+herd.Id);Next(5);
                    Need(V("guardians")==1 && herd.Count==9 && herd.Claim==0,"Guardianship captured or consumed wild animals.");break;
                }
                case 624:
                {
                    var yard=game.WorksTestSite(B.Quarry);var tower=game.WorksTestSite(B.Watchtower,8);
                    var point=(from x in Enumerable.Range(-150,300) from y in Enumerable.Range(-150,300)
                        let p=new Point(x,y) where game.Terrain.Height(p)>=6 select p).First();
                    tower.Position=point;yard.Position=point+new Point(7,0);
                    w.Citizens.Values.Single(c=>c.Workplace==tower.Id).Position=point;game.RefreshPeople();
                    Act("anchor-"+yard.Id);Next();Act("anchor-"+yard.Id);Next();Act("tower-"+tower.Id);Next(6);
                    Need(V("flights")==1 && tower.Position==point && V("lift")==0,"Watch moved tower or failed to pay lift.");break;
                }
                case 625:
                {
                    Next(2);Need(game.CommissionSeatProject(0,hall.Id)==null,"Could not prepare a paid improvement.");
                    person.WorkOrder=WorkerOrder.Build;person.Activity=Activity.Building;person.Workplace=hall.Id;person.Position=hall.Position;game.RefreshAssignments();
                    long tick=w.Tick;float before=n.Amount(R.Wood);
                    Act(Find("advance-"));Need(hall.Improvement is {Progress:>0 and <1} && tick==w.Tick && n.Amount(R.Wood)==before && V("moments")==0,"Timecraft changed time or charged twice.");
                    Next(9);Need(V("risk")==1,"Overflow bypassed.");Act("vent");Need(V("risk")==0,"Vent failed.");break;
                }
            }
            s.Set("days",80);
            try{SeatRealmRules.Validate(s);throw new InvalidOperationException($"Realm #{number} allowed excessive deadlines.");}
            catch(InvalidDataException){}
        }
    }
}
