using Sovereign.Core;

internal static class SeatSynodChecks
{
    public static void Run(Balance rules)
    {
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException(reason);
        }
        Simulation Start(int number)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==number).Key};
            var game=Simulation.New(rules,42,setup,WorldSettings.Standard with {Diplomacy=true,LocalStores=number==145});
            game.State.Nations[0].SetTreasury(200);
            return game;
        }
        static void Next(Simulation game,int count=1)
        {
            int until=game.Day+count;
            while(game.State.Nations[0].Seat.Reviewed<until)
            {
                game.Advance();
                Check(game.Day<=until,"Missing synod review.");
            }
        }
        for(int number=136;number<=150;number++)
        {
            var game=Start(number);
            var n=game.State.Nations[0];var s=n.Seat;
            void Act(string id)
            {
                if(game.DecideSeat(0,id) is {} error)throw new InvalidOperationException($"Synod #{number} {id}: {error}");
            }
            string Option(string fragment)=>game.SeatOptions(0).Choices.First(c=>c.Id.StartsWith(fragment) && c.Problem==null).Id;
            switch(number)
            {
                case 136:
                    n.Tax=.10f;Act("restraint");Next(game,3);
                    Check(s.Read("kept")==1 && s.Read("authority")==67,"Tax mandate did not settle.");
                    break;
                case 137:
                    Act("copy");
                    Check(s.Read("copies")==1,"Missing archival source.");
                    Next(game);Act(game.SeatOptions(0).Choices.Single(c=>c.Id=="copy").Problem==null?"copy":"restore");
                    Check(s.Read("copies")==2 || s.Read("days")>0,"Archive failed to preserve new text or protect old text.");
                    break;
                case 138:
                    Act("hospice");Next(game);
                    var patient=game.State.Citizens.Values.First(c=>c.Nation==0);
                    patient.Health=60;Act("wound");
                    Check(patient.Health==75 && s.Read("kits")==3,"Treatment or kit debit missing.");
                    break;
                case 139:
                    Act("cloister");Next(game);
                    n.Production[0]=50;n.Consumption[0]=2;
                    game.SynodFixtureReview();
                    Act("discipline-2");game.SynodFixtureReview();
                    Check(s.Read("service")==1,"Scholarship failed to consume surplus.");
                    break;
                case 140:
                    Act("consult");Next(game);
                    Act("provisions");Next(game,2);
                    Check(s.Read("omen")==0 && s.Read("hedge")==0,"Oracle did not settle at deadline.");
                    break;
                case 141:
                    Act("hostel");Next(game);Act("festival");Next(game);
                    Check(game.DecideSeat(0,"festival")!=null,"A second gathering was accepted in the same quarter.");
                    Act("quiet");Check(s.Read("division")==0,"Rest did not resolve strain.");
                    break;
                case 142:
                    Act("debate");Next(game);Act("amend");Next(game);Act("ratify");
                    Check(s.Read("proposal")==0 && s.Read("division")>0,"The debate failed to resolve.");
                    Next(game);Act("unity");Check(s.Read("division")==0,"Unity failed.");
                    break;
                case 143:
                    Act(Option("nominate-"));Next(game);Act("witness");
                    int heir=s.Read("nominee");
                    Check(game.RetireLeader(0)==null && n.Leader!.Citizen==heir,"Witnessed heir failed succession.");
                    Next(game);Check(s.Read("successions")==1,"The actual succession was not recognised.");
                    break;
                case 144:
                    Act("endow");Next(game);Act("shrine-1");
                    Check(s.Read("shrine0")>0 && s.Read("shrine1")>0 && s.Read("shrine2")==0,"Independent shrine funding lost.");
                    break;
                case 145:
                    var hall=game.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
                    float stone=game.LocalStock(hall,Resource.Stone);
                    Act("foundation");
                    Check(stone-game.LocalStock(hall,Resource.Stone)==6 && s.Read("stage")==1,"A foundation must pay the actual depot.");
                    Next(game);Act("release");Check(s.Read("rota")==0,"Volunteer roster did not close.");
                    break;
                case 146:
                    Act("conclave");Next(game);
                    foreach(var person in game.State.Citizens.Values.Where(c=>c.Nation==0))person.Happiness=95;
                    Act(Option("ballot-"));
                    int winner=s.Read("elected");
                    Check(winner>0 && n.Leader!.Citizen!=winner,"A ballot changed offices prematurely.");
                    Check(game.RetireLeader(0)==null && n.Leader!.Citizen==winner && s.Read("pontiffs")==1,
                        "The normal succession review failed to seat the elected pontiff.");
                    break;
                case 147:
                    Act("train");Next(game);
                    Check(game.DecideSeat(0,"mission")!=null,"A host without a pact was approached.");
                    game.SynodFixtureContacts();
                    var offer=game.ProposeTreaty(0,1,TreatyKind.ResearchPact,16);
                    Check(offer.Offer!=null && game.AnswerTreaty(1,offer.Offer.Id,true)==null,"Research pact fixture failed.");
                    Act("mission");
                    var guest=game.State.Citizens[s.Read("guest")];
                    var belief=guest.Belief;guest.Happiness=20;
                    game.SynodFixtureReview();
                    Check(s.Read("days")==0 && s.Read("visits")==0 && guest.Belief==belief && s.Read("division")==1,"Host withdrawal was ignored.");
                    Next(game);Act("review");Check(s.Read("division")==0,"Consent review failed.");
                    break;
                case 148:
                    Act("retreat");Next(game);Act("settled");
                    game.State.Citizens[s.Read("novice")].Happiness=20;
                    game.SynodFixtureReview();
                    Check(s.Read("novice")==0 && s.Read("division")==0 && s.Read("kept")==0,"A volunteer was punished for withdrawal.");
                    break;
                case 149:
                    Act("chapter");Next(game);Act("chapter");Next(game);Act("chair-1");Next(game);
                    Check(s.Read("duties1")>0 && s.Read("duties0")>0,"Chair rotation failed.");
                    break;
                case 150:
                    Act("observe");Next(game);Act("neutral");Next(game);
                    game.SynodFixtureContacts();
                    Check(game.DeclareWar(1,2,"Disputed frontier")==null,"Third party war fixture failed.");
                    Act("mediation");
                    var talks=game.State.DiplomaticOffers[s.Read("offer")];
                    Check(game.MayFight(1,2) && talks.Proposer!=0 && talks.Receiver!=0 &&
                        game.AnswerTreaty(talks.Receiver,talks.Id,true)==null,"Mediation bypassed treaty consent.");
                    game.SynodFixtureReview();
                    Check(!game.MayFight(1,2) && s.Read("accords")==1,"Accepted talks did not produce peace.");
                    break;
            }
            var copy=Simulation.Load(rules,game.Save());
            Check(copy.State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts) &&
                copy.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,$"Synod #{number} failed reload.");
        }
        Simulation.CheckFaithServices(rules,136);
        Console.WriteLine("Fifteen religious institutions, voluntary participation, physical stone, succession and peace talks verified.");
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal void SynodFixtureReview()=>SynodDay(State.Nations[0]);
        internal void SynodFixtureContacts()
        {
            foreach(var x in State.Nations)
            foreach(var y in State.Nations)
                if(x!=y)ChangeRelation(x.Id,y.Id,70,-70,"Friendly contact");
            foreach(var citizen in State.Citizens.Values)citizen.Happiness=90;
        }
    }
}
