using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

internal static class SeatPersonaChecks
{
    public static void Run(Balance rules)=>Simulation.PersonaScenarios(rules);
}

public sealed partial class Simulation
{
    internal static void PersonaScenarios(Balance rules)
    {
        string[] opening=["contest","challenge","rival","lessons","workshop","chronicle","vision","endurance","court","congress","cause","grounds","reform","memoir"];
        var failures=new List<string>();
        for(int number=682;number<682+opening.Length;number++)
        {
            try{Scenario(number);}
            catch(Exception error){failures.Add($"#{number} {error.Message}");}
            if(number is 683 or 684 or 691)
            {
                try{Isolated(number);}
                catch(Exception error){failures.Add($"Solo #{number} {error.Message}");}
            }
        }
        if(failures.Count>0)throw new InvalidOperationException(string.Join(" · ",failures));
        void Isolated(int number)
        {
            var profile=rules.Nations.CampaignProfiles(1,42);
            profile[0]=profile[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,profile,new WorldSettings(Nations:1));
            var n=game.State.Nations[0];var s=n.Seat;n.SetTreasury(200);
            void Need(bool ok,string issue){if(!ok)throw new InvalidOperationException(issue);}
            Need(game.BeginPersonalGoal(0)!=null,"Solo challenge bypassed foreign requirements.");
            Need(game.DecideSeat(0,opening[number-682])==null,"No local office.");
            s.Acted=0;
            var choice=game.SeatOptions(0).Choices.Where(x=>x.Problem==null).MaxBy(x=>x.Priority);
            Need(choice is {Id:"practice",Priority:>0} && game.DecideSeat(0,"practice")==null,"Delegation lacks an isolated activity.");
            var loaded=Load(rules,game.Save());
            Need(loaded.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Practice changed on reload.");
            s.Census.Unhoused=0;n.Production[(int)R.Food]=8;
            game.PersonaDay(n);game.PersonaDay(n);SeatPersonaRules.Validate(s);
            Need(s.Read("rehearsals")==1 && s.Read("support")>0 && s.Read("momentum")==0 && s.Read("duels")==0 &&
                s.Read("summits")==0 && !game.SeatOptions(0).Earned,"Local practice credited an international achievement.");
        }
        void Scenario(int number)
        {
            int countries=number==691?5:3;
            var setup=rules.Nations.CampaignProfiles(countries,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,setup,WorldSettings.Standard with {Nations=countries,Diplomacy=number is 683 or 684 or 691});
            var w=game.State;var n=w.Nations[0];var s=n.Seat;n.SetTreasury(200);
            var hall=w.Buildings.Values.First(t=>t.Nation==0 && t.Kind==B.TownHall);
            int V(string k)=>s.Read(k);
            void Need(bool ok,string issue){if(!ok)throw new InvalidOperationException($"Persona #{number} · {issue}");}
            void Act(string id)
            {
                var issue=game.DecideSeat(0,id);Need(issue==null,id+" · "+issue);SeatPersonaRules.Validate(s);
            }
            void Next(int times=1)
            {
                for(int i=0;i<times;i++){game.PersonaDay(n);s.Acted=0;SeatPersonaRules.Validate(s);}
            }
            string Find(string prefix)=>game.SeatOptions(0).Choices.FirstOrDefault(c=>c.Id.StartsWith(prefix,StringComparison.Ordinal) && c.Problem==null)?.Id??
                throw new InvalidOperationException($"Persona #{number} · Missing {prefix} choice.");
            Act(opening[number-682]);
            var loaded=Load(rules,game.Save());
            Need(s.Accounts.SequenceEqual(loaded.State.Nations[0].Seat.Accounts) && loaded.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Opening lost on reload.");
            Next();
            var people=game.Trials(n).Where(c=>c.Id!=n.Leader!.Citizen).ToArray();
            var person=people[0];
            void Extension()
            {
                int prior=SeatPersonaRules.Completed(s);
                string next=new[]{"replay","moment","exchange","fellow","license","reading","tour","drill","dissent","minutes",
                    "stipend","seeds","assembly","name"}[number-682];
                var a=Load(rules,game.Save());
                var b=Load(rules,a.Save());
                foreach(var sim in new[]{a,b})
                {
                    var record=sim.State.Nations[0].Seat;
                    record.Acted=0;
                    var problem=sim.DecideSeat(0,next);
                    Need(problem==null,next+" · "+problem);
                    record.Acted=0;
                    Need(record.Read("shared")==prior && prior==SeatPersonaRules.Completed(record) &&
                        sim.DecideSeat(0,next)!=null,"Repeated or invented a personal milestone.");
                    SeatPersonaRules.Validate(record);
                }
                Need(a.Save()==b.Save(),"Personal follow-up failed replay.");
            }
            void Grow(int country)
            {
                game.AddCitizen(country,w.Nations[country].Capital,23);
                game.RefreshPeople();game.RefreshAssignments();
            }
            void Agree(int p)
            {
                Act("invite-"+p);Next(2);
                var offer=w.DiplomaticOffers.Values.Single(x=>x.Proposer==0 && x.Receiver==p);
                Need(game.AnswerTreaty(p,offer.Id,true)==null,"Consent failed.");
            }
            switch(number)
            {
                case 682:
                    Act("event-1");n.Production[(int)R.Food]=9;Next();
                    Need(V("disciplines")==1 && game.DecideSeat(0,"event-1")!=null,"Repeated discipline accepted.");
                    var old=game.WorksTestSite(B.School);old.Health=0;Act("event-2");old.Health=50;Next();
                    Need(V("mask")==1,"Restoring an old site bypassed construction.");
                    game.WorksTestSite(B.Farm);Next();Need(V("mask")==3,"Second medal not recorded.");break;
                case 683:
                    Grow(1);Act("challenge-1");Next();Need(V("upsets")==0,"Gap ignored.");
                    Grow(0);Next();Need(V("upsets")==1 && V("momentum")>0,"Upset not recognised.");break;
                case 684:
                    Act("rival-"+w.Nations[1].Leader!.Citizen);Next();
                    n.MealCoverage=.8f;
                    Need(game.DecideSeat(0,"sponsor")!=null,"Sponsored contest ignored meal coverage.");
                    n.MealCoverage=1;
                    double balance=n.Treasury;
                    Act("sponsor");Need(n.Treasury<balance && V("sponsor")==1,"Missing grant cost.");
                    Need(Load(rules,game.Save()).SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Lost growth comparison.");
                    Grow(0);Next(6);
                    Need(V("duels")==1 && V("streak")==1,"Growth contest failed.");
                    Extension();w.Nations[1].Leader=null;Next();Need(V("rival")==0,"Rivalry survived the wrong leader.");break;
                case 685:
                {
                    Act(Find("teach-"));Next(5);Need(V("alumni")==1 && V("prominent")==0,"Pupil promoted without appointment.");
                    n.Ministry.Cabinet[Portfolio.Education]=new(V("student"),game.Day,70,60,5,0);Next(2);
                    Need(V("prominent")==1,"Graduate not tracked or double-counted.");break;
                }
                case 686:
                {
                    var site=game.WorksTestSite(B.Farm);float wood=n.Amount(R.Wood);
                    Act("prototype-"+site.Id);Next();Need(V("tests")==0,"Invented output.");
                    n.Production[(int)R.Food]=12;Next(3);Need(V("patents")==1 && wood-n.Amount(R.Wood)==3,"Prototype failed.");break;
                }
                case 687:
                    game.Record(HistoricalEventKind.StructureCompleted,0,hall.Id,"Test hall",hall.Position,"Opened");
                    Act("event-"+w.History.Count);Next();Act("annotate");Next(3);
                    Need(V("records")==1 && V("notes")>0 && V("volume0")>0,"Record missing.");break;
                case 688:
                {
                    float wood=n.Amount(R.Wood);Act("vision-School");Next();
                    Need(V("visions")==0 && wood-n.Amount(R.Wood)==6,"Early vision settled without a site.");
                    var site=game.WorksTestSite(B.School);Next();Need(V("completed")==site.Id && V("visions")==1,"New site not recognised.");break;
                }
                case 689:
                {
                    int trust=s.Trust;
                    n.MealCoverage=.4f;Act("recover-1");Next();
                    Need(s.Trust==trust-5,"Missing accountability for a real shortage.");
                    Next(3);n.MealCoverage=1;Next(2);
                    Need(V("crises")==1 && V("skills")==1 && s.Trust<40,"No recovery or loss of confidence.");
                    Act("recover-2");Next();
                    var saved=Load(rules,game.Save());
                    Need(saved.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Active confidence plan changed on reload.");
                    n.MealCoverage=.94f;
                    Need(game.DecideSeat(0,"account")!=null,"Badly fed town filed a successful report.");
                    n.MealCoverage=1;
                    int authority=s.Legitimacy;
                    while(s.Trust<52){Act("account");Next();}
                    Need(s.Trust==52 && s.Legitimacy<authority && V("skills")==1,"No cost, overflow or premature recovery.");
                    Next();Need(V("skills")==3,"No confidence recovery.");
                    var leader=w.Citizens[n.Leader!.Citizen];
                    leader.Health=69;Act("recover-3");Next();
                    Act("nurse");Next();Need(leader.Health==77 && V("skills")==3,"Leader care skipped a review.");
                    Act("nurse");Next();Need(leader.Health==85 && V("skills")==3,"Care granted an immediate win.");
                    Next();Need(V("skills")==7 && V("crises")==3,"Missing final recovery.");
                    break;
                }
                case 690:
                    Act("rule-1");Next(5);Need(V("ruling0")==1 && V("precedents")==1,"Ruling missing.");
                    Extension();Act("rule-3");n.SetTreasury(0);s.Reserve=20;Next(5);Need(V("risk")==1 && V("precedents")==1,"Failed ruling entered casebook.");
                    Act("review");Need(V("risk")==0,"Appeal failed.");break;
                case 691:
                    Agree(1);Need(game.DecideSeat(0,"hold")!=null,"One partner allowed congress.");
                    Agree(2);Act("hold");Next(4);Need(V("summits")==1 && V("last")==2 && !game.SeatOptions(0).Earned,"Congress failed.");
                    Need(game.DecideSeat(0,"hold")!=null,"Two partners counted for three.");
                    Agree(3);Act("hold");Next(5);Need(V("last")==3 && !game.SeatOptions(0).Earned,"Three partners credited four.");
                    Agree(4);Act("hold");Next(6);Need(V("last")==4 && game.SeatOptions(0).Earned,"Four-partner congress not recognised.");break;
                case 692:
                {
                    var donor=w.Citizens[n.Leader!.Citizen];donor.Wealth=10;person.Wealth=0;
                    Act("give-"+person.Id);Next(4);Need(V("gifts")==1 && person.Wealth==1 && donor.Wealth==9,"Personal transfer unbalanced.");break;
                }
                case 693:
                {
                    game.WorksTestSite(B.Farm);var home=game.WorksTestSite(B.House,7);
                    Act("plant-"+home.Id);n.Production[(int)R.Food]=10;Next(4);Need(V("gardens")==1 && V("plot0")==home.Id,"Garden not linked.");break;
                }
                case 694:
                    s.Census.Begin();person.Happiness=68;s.Census.Add(person,PoliticalInterest.Labour);
                    Act("phase");Next(3);s.Trust=62;Act("phase");Next(3);Act("phase");Next();
                    Need(V("phases")==2,"Campaign bypassed legislation.");
                    s.Legislated=game.Day;s.Statutes[SeatLaw.Book.Keys.First()]=0;Next();Need(V("phases")==3,"Reform ignored a law.");break;
                case 695:
                    Act("chapter-0");game.WorksTestSite(B.Farm);Next();
                    Need(V("achievements")==1 && V("story")==1 && game.DecideSeat(0,"chapter-0")!=null,"Memoir chapter repeated.");break;
            }
            if(number is not (684 or 690))Extension();
            s.Set("days",80);
            try{SeatPersonaRules.Validate(s);throw new InvalidOperationException($"Persona #{number} allowed excessive deadlines.");}
            catch(InvalidDataException){}
        }
    }
}
