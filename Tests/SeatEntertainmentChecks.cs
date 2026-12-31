using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

internal static class SeatEntertainmentChecks
{
    public static void Run(Balance rules)=>Simulation.EntertainmentScenarios(rules);
}

public sealed partial class Simulation
{
    internal static void EntertainmentScenarios(Balance rules)
    {
        string[] opening=["standards","commission","season","stage","festival","audition","fund","mural","campaign","troupe","story","park","catalogue"];
        for(int number=413;number<=425;number++)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,setup,WorldSettings.Standard with
            {
                Ages=number is 413 or 419?new AgesSettings(8):null,Diplomacy=number==425
            });
            var w=game.State;var n=w.Nations[0];n.SetTreasury(200);var s=n.Seat;
            var town=w.Settlements.Values.First(t=>t.Nation==0 && t.Capital);
            var hall=w.Buildings.Values.First(t=>t.Nation==0 && t.Kind==B.TownHall);
            int V(string key)=>s.Read(key);
            void Need(bool ok,string issue){if(!ok)throw new InvalidOperationException($"Entertainment #{number} · {issue}");}
            void Act(string id)
            {
                var issue=game.DecideSeat(0,id);Need(issue==null,id+" · "+issue);SeatEntertainmentRules.Validate(s);
            }
            string Find(string prefix)=>game.SeatOptions(0).Choices.FirstOrDefault(x=>x.Id.StartsWith(prefix,StringComparison.Ordinal))?.Id??
                throw new InvalidOperationException($"Entertainment #{number} · Missing {prefix} decision.");
            void Next(int times=1)
            {
                for(int i=0;i<times;i++){game.EntertainmentDay(n);s.Acted=0;SeatEntertainmentRules.Validate(s);}
            }
            Act(opening[number-413]);
            var loaded=Load(rules,game.Save());
            Need(s.Accounts.SequenceEqual(loaded.State.Nations[0].Seat.Accounts) && loaded.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Opening lost after reload.");
            Next();
            switch(number)
            {
                case 413:
                {
                    var protectedHome=game.WorksTestSite(B.House);protectedHome.Settlement=town.Id;protectedHome.Design!.Protected=true;
                    var original=protectedHome.Architecture;
                    var style=hall.Architecture==ArchitectureTheme.Nordic?ArchitectureTheme.Tuscan:ArchitectureTheme.Nordic;
                    Act("district-"+town.Id);Next();Act("style-"+(int)style);Next();
                    float before=n.Amount(R.Wood);Act("adopt");Next(4);
                    Need(hall.Architecture==style && protectedHome.Architecture==original && V("districts")==1 &&
                        n.Amount(R.Wood)==before-2*V("facades"),"Theme, landmark protection or material cost incorrect.");break;
                }
                case 414:
                {
                    float stone=n.Amount(R.Stone);Act("portrait");Next(4);
                    Need(n.Amount(R.Stone)==stone-8 && V("statues")==1 && V("forms")==1,"Portrait failed.");
                    Act(Find("event-"));Next(4);Need(V("forms")==3 && V("statues")==2 && w.History.Last().Kind==HistoricalEventKind.Community,"Historical monument missing.");break;
                }
                case 415:
                    Act("piece-0");Next(5);Need(V("risk")==1 && V("concerts")==0,"An unrehearsed concert succeeded.");
                    Act("review");Next();Act("piece-1");Next();Act("melody");Next();Act("pulse");Next(3);
                    Need(V("concerts")==1 && V("programmes")==2,"Balanced rehearsal was not credited.");break;
                case 416:
                    game.Record(HistoricalEventKind.Office,1,5,"Unknown visitor",n.Capital,"Private event");
                    Need(!game.SeatOptions(0).Choices.Any(x=>x.Id=="headline-"+w.History.Count),"Foreign headline disclosed.");
                    for(int i=0;i<2;i++)
                    {
                        game.Record(HistoricalEventKind.Fiscal,0,0,"Budget",n.Capital,"Review");
                        Act("headline-"+w.History.Count);Next();Act("sharp");Next();
                    }
                    Need(V("risk")==1 && V("shows")==2,"Sharp satire had no public cost.");Act("forum");Need(V("pressure")==0 && V("risk")==0,"Forum failed.");break;
                case 417:
                    Act("district-"+town.Id);Next();Act("plan-1");Next(2);
                    Need(V("festivals")==1,"Festival did not record visits.");Act("district-"+town.Id);Next();
                    Need(game.DecideSeat(0,"plan-1")!=null,"Same host accepted twice.");break;
                case 418:
                    Act(Find("sign-"));Next();Act("cast-1");Next();Act("coach");Next();
                    Need(V("roles")==1 && V("artist")==0 && V("auditions")==2,"Coached casting failed or double-counted.");break;
                case 419:
                {
                    var old=game.WorksTestSite(B.House);old.Design!.Built=1;old.Design.Installed=1;old.Health=game.MaxStructureHealth(old)*.5f;
                    Act("list-"+old.Id);Next();Act("restore");Next();
                    Need(old.Improvement?.Kind==ImprovementKind.Repair && !old.Design.Protected,"Protection skipped a real repair.");
                    var worker=w.Citizens.Values.First(c=>c.Workplace==old.Id);game.WorkOnImprovement(worker,old,old.Improvement!,1000);
                    Next();Need(old.Design.Protected && V("conserved")==1 && game.DemolitionProblem(0,old.Id)!=null,"Conserved site could be demolished.");break;
                }
                case 420:
                    Act("district-"+town.Id);Next();Act("vote");Next();
                    Need(V("signers")>=3 && V("murals")==1 && V("themes")>0,"Mural participation absent.");break;
                case 421:
                    game.WorksTestSite(B.LumberCamp);
                    Act("pitch-Wood");Next(3);Need(V("risk")==1 && V("campaigns")==0,"Unverified publicity credited.");
                    Act("review");Next();Act("scale");Next();Act("pitch-Wood");n.Production[(int)R.Wood]=4;Next(3);
                    Need(V("campaigns")==1 && V("lift")==8,"Verified claims not credited.");break;
                case 422:
                {
                    var outpost=game.HealthTestTown();Act("visit-"+outpost.Id);
                    var volunteer=w.Citizens[V("artist")];Need(volunteer.Moving && V("visits")==0,"Puppeteer did not travel.");
                    for(int i=0;i<400 && volunteer.Moving;i++)game.Move(volunteer,game.Step);
                    Next();Need(V("visits")==1 && V("learners")>0,"Remote lesson failed.");break;
                }
                case 423:
                    for(int i=0;i<3;i++){Act(Find("write-"));Next();}
                    Act("publish");Need(V("volumes")==1 && w.History.Last().Cause.Contains("apprentice",StringComparison.Ordinal),"Collective story missing.");break;
                case 424:
                {
                    Act("host-"+hall.Id);Next();Act("fare");Next();Act("build");Next();
                    Need(V("queue")>0 && V("visitors")==0,"Visitor bypassed the queue.");
                    var customer=w.Citizens[V("visitor0")];float wealth=customer.Wealth;double till=n.Treasury;
                    Next();Need(V("visitors")==1 && wealth-customer.Wealth==1 && n.Treasury-till==1,"Ticket charged incorrectly.");
                    Act("service");Need(V("queue")==0 && V("wear")==0,"Maintenance left a stale queue.");break;
                }
                case 425:
                {
                    Act("invite-1");Next();Need(game.DecideSeat(0,"partner-1")!=null,"Publication bypassed consent.");
                    var offer=w.DiplomaticOffers.Values.Single(x=>x.Proposer==0 && x.Receiver==1 && x.Kind==TreatyKind.ResearchPact);
                    Need(game.AnswerTreaty(1,offer.Id,true)==null,"Pact was invalid.");
                    Act("partner-1");Next(4);Need(V("risk")==1,"Untranslated publication credited.");
                    Act("review");Next();Act("partner-1");Next();Act("translate");Next(3);
                    Need(V("exports")==1 && game.DecideSeat(0,"partner-1")!=null,"Published work licensed twice.");break;
                }
            }
            CheckEntertainmentProject(rules,game);
            s.Set("risk",22);
            try{SeatEntertainmentRules.Validate(s);throw new InvalidOperationException($"Entertainment #{number} accepted corrupt state.");}
            catch(InvalidDataException){}
        }
    }
}
