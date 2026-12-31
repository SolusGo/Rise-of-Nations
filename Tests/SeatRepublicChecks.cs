using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

internal static class SeatRepublicChecks
{
    public static void Run(Balance rules)=>Simulation.RepublicScenarios(rules);
}

public sealed partial class Simulation
{
    internal static void RepublicScenarios(Balance rules)
    {
        var failures=new List<string>();
        for(int number=26;number<=55;number++)
        {
            try{Scenario(number);}
            catch(Exception issue){failures.Add($"#{number} {issue.Message}");}
        }
        if(failures.Count>0)throw new InvalidOperationException(string.Join(" · ",failures));
        // The civic lot exercises actual delegated reviews at each period boundary.
        foreach(var (age,stage) in new[]{(1,0),(5,1),(8,2),(11,3),(14,4)})
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==35).Key};
            var game=New(rules,42,profiles,WorldSettings.Standard with {Ages=new AgesSettings(age,age)});
            var n=game.State.Nations[0];var s=n.Seat;n.SetTreasury(400);s.DelegateActions=true;
            game.State.Tick=(long)Math.Ceiling((s.Founded+1)*rules.SecondsPerDay*rules.TickRate);
            game.ReviewSeat(n);int day=game.Day;
            if(s.Read("draws")!=1 || s.Read("term")!=day+6+stage || !game.SeatOptions(0).Briefing.Contains(RepublicPeriod(stage)))
                throw new InvalidOperationException($"Civic lot at Age {age} lost its delegated draw, period or term.");
            game.State.Tick=(long)Math.Ceiling(day*rules.SecondsPerDay*rules.TickRate);game.ReviewSeat(n);
            if(s.Read("heard")!=1)throw new InvalidOperationException($"Civic lot at Age {age} failed to hear its senator.");
        }
        void Scenario(int number)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,profiles,WorldSettings.Standard with {Diplomacy=number is 27 or 37});
            var w=game.State;var n=w.Nations[0];var s=n.Seat;n.SetTreasury(400);
            var hall=w.Buildings.Values.Single(b=>b.Nation==0 && b.Kind==B.TownHall);
            var town=game.VotingTowns(n).First();var person=game.RepublicVolunteers(n).First();
            void Need(bool ok,string error){if(!ok)throw new InvalidOperationException(error);}
            int V(string k)=>s.Read(k);
            void Next(int days=1)
            {
                while(days-->0)
                {
                    w.Tick=(long)Math.Ceiling(game.Day*rules.SecondsPerDay*rules.TickRate);s.Reviewed=game.Day;
                    if(number<=35)game.AssemblyDay(n);else if(number<=45)game.BallotDay(n);else game.LocalDay(n);
                    SeatRepublicRules.Validate(s);
                }
            }
            void Act(string id)
            {
                string? result=game.DecideSeat(0,id);Need(result==null,id+" · "+result);
                double funds=n.Treasury;
                Need(game.DecideSeat(0,id)!=null && n.Treasury==funds,"Same-day duplicate accepted for "+id);
                SeatRepublicRules.Validate(s);
            }
            string Find(string prefix)=>game.SeatOptions(0).Choices.FirstOrDefault(x=>x.Id.StartsWith(prefix,StringComparison.Ordinal) && x.Problem==null)?.Id??
                throw new InvalidOperationException("Missing "+prefix);
            void RoundTrip()
            {
                var restored=Load(rules,game.Save());
                Need(s.Accounts.SequenceEqual(restored.State.Nations[0].Seat.Accounts) &&
                    restored.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Pending action lost on reload.");
            }
            switch(number)
            {
                case 26:
                    Act("homes");Next();Act("hear-1");RoundTrip();Next(3);
                    Need(V("hearings")==1 && V("rcAid")>0 && s.Relations[(int)PoliticalInterest.Labour]>0,"Housing caucus did not hear its speaker.");
                    Next(5);Act("hear-1");w.Citizens[V("speaker")].Health=0;Next();Need(V("rcRisk")==1,"A deceased speaker retained the hearing.");
                    Act("explain");Need(V("rcRisk")==0,"Review failure permanent.");break;
                case 27:
                {
                    Act("public");Next();Act("private");Next();Act("accord");Next();
                    Need(!game.SeatOptions(0).Choices.Any(x=>x.Id.StartsWith("witness-")),"Foreign consent bypassed.");
                    var agreement=game.ProposeTreaty(0,1,TreatyKind.NonAggression).Offer!;
                    Need(game.AnswerTreaty(1,agreement.Id,true)==null,"Diplomatic fixture failed.");
                    Act(Find("witness-"));Next(4);Need(V("witnessed")==1,"Neutral charter not observed.");
                    Need(!game.SeatOptions(0).Choices.Any(x=>x.Id.StartsWith("witness-") && x.Problem==null),"Repeated agreement credit.");break;
                }
                case 28:
                    Act("summon");RoundTrip();Next();Act("recess");Next(2);
                    Need(V("convene")>0 && game.DecideSeat(0,"recess")!=null,"Recess repeat or shortened vote.");
                    Act("session1");Need(V("act")==1 && V("turnout")>0,"Physical attendees ignored.");break;
                case 29:
                {
                    hall.Health-=30;float health=hall.Health,timber=n.Amount(R.Wood);Act("volunteers");Next();
                    Act("works-"+hall.Id);Need(hall.Health>health && timber-n.Amount(R.Wood)==2 && V("spent")==4,"Unpaid civic repairs.");
                    s.Set("service",50);Next();Need(V("service")==50 && game.DecideSeat(0,"volunteers")!=null,"Service cap bypassed.");break;
                }
                case 30:
                    s.Trust=10;n.Ministry.Approval=90;Act("issue1");Next(3);
                    Need(V("rejected")==1 && V("binding")==0,"Low-turnout motion passed.");
                    Act("issue1");Next();Act("outreach");Next(2);Need(V("binding")==1 && V("passed")==1,"Outreach failed to restore quorum.");break;
                case 31:
                {
                    person.Home=hall.Id;town.Governor=new(person.Id,person.PersonalName,game.Day,game.Day+10,1,"Test governor");
                    Act("share"+town.Id);Next();Act("powers-1");n.SetTreasury(0);Next();
                    Need(V("arrears")==2 && V("paid")==0,"Shortfall fabricated gold.");
                    n.SetTreasury(20);float wealth=person.Wealth;Act("repay");
                    Need(n.Treasury==18 && Math.Abs(person.Wealth-wealth-2)<.001 && V("arrears")==0 && V("paid")==2,"Unbalanced debt transfer.");break;
                }
                case 32:
                    Act("limit");Next();Act("bench");n.Tax=.3f;Next();Need(V("writ")==1,"Contempt not issued.");
                    Act("comply");Next(2);Need(n.Tax<=.2f && V("cases")==1 && V("precedent0")==1,"Court review ignored compliance.");break;
                case 33:
                    Act("host"+town.Id);Next(6);Need(V("failed")==1 && V("roads")==0,"No construction received route credit.");
                    Act("insure");Next();Act("host"+town.Id);game.WorksTestSite(B.Road);Next(6);
                    Need(V("roads")==1 && V("failed")==0,"New road did not fulfil the agreement.");break;
                case 34:
                {
                    s.Census.Begin();s.Census.Add(person,PoliticalInterest.Labour);
                    n.Ministry.Approval=40;Act("ally0");Next();Act("platform");Next();Act("confidence");Next(2);
                    Need(V("survived")==1 && s.Relations[0]>0,"Majority ignored.");
                    s.Coalition=-1;n.Ministry.Approval=10;Act("confidence");Next(2);
                    Need(V("minority")==1 && n.Leader?.NextDay==game.Day+1,"Defeat failed to schedule leadership review.");break;
                }
                case 35:
                    Act("draw");int selected=V("senator");Next();Act("listen");Next(5);
                    Need(V("heard")==1 && V("lastLot")==selected && V("mandate")==0,"Senator retained an expired mandate.");
                    Act("draw");Need(V("senator")!=selected,"Immediate repeated draw.");Next();Act("dismiss");Next();Act("pardon");Need(V("pardons")==1 && V("heard")==1,"Absence credited as participation.");break;
                case 36:
                    n.Ministry.Approval=85;Act(Find("rally-"));RoundTrip();Next(2);
                    Need(V("mandate")==2 && V("bill")>0,"Rally result or levy schedule missing.");
                    Act("veto");Next(6);
                    Need(V("vetoed")==1 && V("vetoes")==1 && V("bill")>0 && game.DecideSeat(0,"veto")!=null,"Repeat veto in one term.");break;
                case 37:
                {
                    Act("appoint");Next();Act("executive");Next();
                    var proposal=game.ProposeTreaty(0,1,TreatyKind.ResearchPact).Offer!;
                    Need(game.AnswerTreaty(1,proposal.Id,true)==null,"Research pact fixture failed.");
                    Act(Find("visit-"));Next(2);Need(V("visits")==1 && V("rift")==0,"Joint executive visit failed.");
                    Next(4);Need(game.SeatOptions(0).Crisis!=null,"Power struggle did not escalate.");
                    Act("accord");Need(V("rift")==0,"Cohabitation did not resolve tension.");break;
                }
                case 38:
                    town.Loyalty=40;n.Ministry.Approval=60;Act("elect");Next();
                    Need(game.DecideSeat(0,"redraw")!=null,"Redrew constituencies during an election.");
                    Act("canvass");Next();Act("organise-"+town.Id);Next();
                    Need(V("wonSeats")>0 && V("wonSeats")==V("contested") && V("majority")==1,"District outreach ignored.");break;
                case 39:
                    s.Census.Begin();person.Home=0;s.Census.Add(person,PoliticalInterest.Labour);
                    Act("invite");Next();Act("rally1");Next();Need(game.DecideSeat(0,"rally1")!=null,"Repeat sponsorship counted.");
                    Next();Need(V("winner")==1,"Housing proposal not selected.");double funds=n.Treasury;Act("fund");
                    Need(V("programme")==1 && V("grants")==1 && funds-n.Treasury==10,"Budget disbursement failed.");break;
                case 40:
                    Act("register");Next();Act("civil");Next();Act("security");Next(3);
                    Need(V("control")>=3 && game.SeatOptions(0).Crisis!=null,"Proxy concentration unnoticed.");
                    Next(2);Need(V("civil")==0 && V("security")>0,"Delegations did not expire independently.");
                    Act("recall");Need(V("control")==0 && V("security")==0,"Votes not returned.");break;
                case 41:
                    s.Census.Begin();s.Census.Add(person,PoliticalInterest.Labour);s.Relations[0]=0;
                    Act("table");Next();Need(game.DecideSeat(0,"accept")!=null,"Objection ignored.");
                    Act("concede-0");Next();Act("accept");Need(V("compromises")==1 && s.Relations[0]>0,"Concession ignored.");break;
                case 42:
                    var leader=w.Citizens[n.Leader!.Citizen];leader.Hunger=20;
                    Act("panel");Next();Act("testify-"+leader.Id);Next(2);Need(V("report")==1,"Food testimony ignored.");
                    Act("adopt");Need(V("advice")==1 && V("adopted")==1,"Panel report not applied.");break;
                case 43:
                    Act("local");Next();Need(game.DecideSeat(0,"national")!=null,"Council bypassed regional representation.");
                    Act("region");Next();Act("national");Need(V("motions")==1 && V("delegate")==0,"Representative did not return.");break;
                case 44:
                    n.Ministry.Approval=90;town.Loyalty=45;Act("people");Next();
                    Need(game.DecideSeat(0,"land")!=null && game.DecideSeat(0,"ratify")!=null,"House bypassed.");
                    Act("conference");Next();Act("land");Next();Act("ratify");
                    Need(V("acts")==1 && V("freight")==3,"Conference awarded full freight terms.");break;
                case 45:
                    s.Trust=60;s.Legitimacy=60;n.Ministry.Approval=60;
                    Act("convention");Next();Need(game.DecideSeat(0,"ceiling")!=null,"Simple majority amended the charter.");
                    Act("endorse");Next();Act("ceiling");n.Tax=.3f;Next();Need(V("breach")==1,"Tax breach ignored.");
                    Act("comply");Next(5);Need(V("breach")==0 && V("kept")==5 && game.SeatOptions(0).Earned,"Charter compliance failed.");break;
                case 46:
                    game.Terrain.Deposits.Add(new(DepositKind.Forest,hall.Position,5));
                    foreach(var p in w.Citizens.Values.Where(p=>p.Nation==0))p.Happiness=90;
                    Act("reserve");Next();Act("budget");Next();Act("grove-"+hall.Id);Next(3);
                    Need(V("groves")==1 && V("rcAid")>0 && V("protectedDays")==5,"Woodland audit failed.");break;
                case 47:
                {
                    n.MealCoverage=.6f;n.Tax=.1f;s.Census.Unhoused=0;Act("social2");Next();Act("bond");Next();
                    Need(V("kept")==0 && V("fund")==2,"A guarantee replaced service.");
                    person.Hunger=24;float food=n.Amount(R.Food);Act("meal");n.MealCoverage=1;Next();
                    Need(V("kept")==1 && V("meals")==1 && n.Amount(R.Food)<food && person.Hunger<24,"Relief did not reach its beneficiary.");break;
                }
                case 48:
                {
                    var enterprise=game.WorksTestSite(B.Farm);var worker=w.Citizens.Values.Single(c=>c.Workplace==enterprise.Id);
                    Act("organise");Next();Act("works"+enterprise.Id);Next();double payroll=n.Treasury;float wealth=worker.Wealth;
                    Act("distribution");Next();Need(V("paid")==1 && n.Treasury==payroll-1 && Math.Abs(worker.Wealth-wealth-1)<.001 &&
                        game.DecideSeat(0,"distribution")!=null,"Unbalanced or repeated dividend.");
                    worker.Workplace=0;game.RefreshAssignments();Next();Need(V("seats")==0 && V("delegate")==0,"Former employee retained a mandate.");break;
                }
                case 49:
                {
                    var ship=new Vessel{Id=w.NextId++,Nation=0,Kind=VesselKind.Warship,Position=n.Capital,Health=200,TakePrizes=true};
                    w.Vessels.Add(ship.Id,ship);
                    var crew=Enumerable.Range(0,rules.Vessels[ship.Kind].Crew).Select(_=>game.AddCitizen(0,n.Capital,30)).ToArray();
                    foreach(var sailor in crew){sailor.Embarked=ship.Id;sailor.Happiness=90;}
                    ship.Crew=crew.Select(c=>c.Id).ToArray();game.RefreshPeople();
                    Act("purse");Next();Act("articles"+ship.Id+"-1");
                    var prize=new Vessel{Id=w.NextId++,Nation=0,Kind=VesselKind.CargoShip,Position=n.Capital,Health=30};
                    prize.Hold[(int)R.Wood]=8;float start=crew.Sum(c=>c.Wealth);
                    game.FleetBallotPrize(ship,prize,crew);game.FleetBallotPrize(ship,prize,crew);
                    Need(V("captures")==1 && V("distributed")>0 && V("purse")+V("distributed")==12 &&
                        Math.Abs(crew.Sum(c=>c.Wealth)-start-V("distributed"))<.001 && prize.Hold[(int)R.Wood]==8,"Capture created money or duplicated cargo.");
                    Next();Act("standdown");Need(ship.TakePrizes,"Manual boarding orders lost.");break;
                }
                case 50:
                {
                    var site=game.WorksTestSite(B.House);var place=game.AddSettlement(0,site.Position,site.Id,"Frontier town");
                    Act("grant");Next();Act("front"+place.Id);Next();Need(V("seats")==0,"Empty district represented.");
                    place.Residents=5;place.ResidentsEmployed=3;Next(2);
                    Need(V("seats")>0 && V("delivered")==1 && V("promised")==0,"District grant ignored or duplicated.");break;
                }
                case 51:
                    var office=game.WorksTestSite(B.CivicOffice);Act("relay");Next();Act("relay");Next();Act(Find("remote"));
                    office.Health=0;Next(4);Need(V("passed")==0 && V("outages")==1,"Lost coverage still carried a poll.");
                    Act("backup");Next();Act(Find("remote"));Next(5);Need(V("passed")==1,"Slower relay could not recover.");break;
                case 52:
                {
                    var group=SeatLaw.Book[11].Supporter;s.Census.Begin();s.Census.Add(person,group);
                    foreach(var p in w.Citizens.Values.Where(p=>p.Nation==0))p.Happiness=90;
                    s.Trust=100;n.Ministry.Approval=100;s.Legitimacy=100;Act("petition11");Next();
                    Need(game.DecideSeat(0,"initiative")!=null,"Unsigned petition ratified.");Act("gather");
                    int relation=s.Relations[(int)group];Next();Act("gather");Need(s.Relations[(int)group]==relation,"Repeated signature credit.");
                    Next();Act("initiative");Need(s.Statutes.ContainsKey(11) && V("won")==1,"Petition bypassed legislature.");break;
                }
                case 53:
                    Act("meeting");Next();Act("floor");Next();Act("postpone");Next();
                    Need(game.DecideSeat(0,"postpone")!=null && V("voices")==1,"Meeting grace repeated.");
                    var next=game.WorksTestSite(B.House);var district=game.AddSettlement(0,next.Position,next.Id,"Town hall");
                    Act("meeting");Need(V("host")==district.Id && V("rotations")==1,"Host did not rotate.");break;
                case 54:
                {
                    // A voluntary referral needs one third plus one, while the
                    // automatic recall requires a majority. Exercise both
                    // from the same founding position in independent worlds.
                    var fork=Load(rules,game.Save());
                    var country=fork.State.Nations[0];
                    var voters=fork.State.Citizens.Values.Where(p=>CanServe(p,0)).ToArray();
                    int threshold=voters.Length/3+1;
                    Need(threshold*2<=voters.Length && fork.DecideSeat(0,"refer")!=null,"Premature recall.");
                    int trust=country.Seat.Trust, legitimacy=country.Seat.Legitimacy;
                    Need(fork.DecideSeat(0,"publish")==null && country.Seat.Trust==trust+3 &&
                        country.Seat.Legitimacy==legitimacy-2,"Publication lost its tradeoff.");
                    foreach(var voter in voters)voter.Happiness=90;
                    country.Ministry.Approval=50;
                    foreach(var voter in voters.Take(threshold))voter.Happiness=5;
                    fork.State.Tick=(long)Math.Ceiling(fork.Day*rules.SecondsPerDay*rules.TickRate);
                    country.Seat.Reviewed=fork.Day;
                    fork.LocalDay(country);
                    Need(country.Seat.Read("signers")==threshold && fork.DecideSeat(0,"refer")==null,
                        "A minority petition could not trigger a hearing.");
                    var reload=Load(rules,fork.Save());
                    var called=reload.State.Nations[0];
                    Need(called.Leader!.NextDay==reload.Day+1 && called.Seat.Read("recalls")==1 &&
                        called.Seat.Read("signers")==0 && reload.DecideSeat(0,"refer")!=null,
                        "The pending election failed to survive reload.");
                    person.Happiness=10;n.Ministry.Approval=50;Act("audience");Next();
                    Need(V("heard")==1 && V("signers")==0 && game.DecideSeat(0,"audience")!=null,"Petitioners counted twice.");
                    foreach(var p in w.Citizens.Values.Where(p=>p.Nation==0))p.Happiness=5;
                    Next();Need(V("recalls")==1 && n.Leader!.NextDay==game.Day+1,"Majority recall ignored.");Next(2);
                    Need(V("recalls")==1,"Election repeatedly postponed.");break;
                }
                case 55:
                    s.Census.Begin();s.Census.Add(person,PoliticalInterest.Labour);s.Census.Add(w.Citizens[n.Leader!.Citizen],PoliticalInterest.Commerce);
                    Act("pact1");Next();Act("largest");Next();Act("minority");Next();string proposalId=Find("platform-");
                    Act(proposalId);s.Statutes[int.Parse(proposalId.Split('-')[1])]=0;Next(3);
                    Need(V("accords")==1 && V("platforms")==1,"Coalition lost a balanced agreement.");
                    Act("pact1");Next();for(int i=0;i<3;i++){Act("largest");Next();}
                    Need(V("collapses")==1 && V("deal")==0,"One-sided coalition survived.");break;
            }
            s.Set("rcDays",90);
            try{SeatRepublicRules.Validate(s);throw new InvalidOperationException("Invalid civic deadline accepted.");}
            catch(InvalidDataException){}
        }
    }
}
