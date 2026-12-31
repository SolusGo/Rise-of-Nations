using Sovereign.Core;
using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;

internal static class SeatCommerceChecks
{
    public static void Run(Balance rules)
    {
        static void Check(bool ok,string issue)
        {
            if(!ok)throw new InvalidOperationException(issue);
        }
        Simulation Start(int number,bool frontier=false)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==number).Key};
            var sim=Simulation.New(rules,42,setup,WorldSettings.Standard with {LocalStores=number is 203 or 204 or 207 or 214,
                Diplomacy=true,Ages=frontier?new AgesSettings(16,16):null});
            sim.State.Nations[0].SetTreasury(200);
            return sim;
        }
        string[] entries=["puzzle","manuscript","office","quality","brand","relay","capitalise","estate","tender","finance","rights","sponsor"];
        for(int number=203;number<=214;number++)
        {
            var game=Start(number);
            var n=game.State.Nations[0];var s=n.Seat;
            void Act(string id)
            {
                if(game.DecideSeat(0,id) is {} issue)throw new InvalidOperationException($"Commerce #{number}, {id}: {issue}");
            }
            void Review(int days=1)
            {
                for(int i=0;i<days;i++)game.CommerceFixtureReview();
            }
            int V(string key)=>s.Read(key);
            var player=game.State.Citizens.Values.First(c=>c.Nation==0 && c.Adult && c.Id!=n.Leader!.Citizen);
            float wood=n.Amount(R.Wood);
            Act(entries[number-203]);
            var saved=Simulation.Load(rules,game.Save());
            Check(saved.State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts) && saved.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,
                $"Commerce #{number} opening was not preserved.");
            switch(number)
            {
                case 203:
                    Check(Math.Abs(wood-n.Amount(R.Wood)-2)<.001,"Carving ignored physical wood.");
                    player.Wealth=20;Review();double treasury=n.Treasury;Act("sell");
                    Check(player.Wealth==19 && n.Treasury==treasury+1 && V("puzzles")==1,"Toy sale was not a transfer.");
                    Review(6);Check(game.SeatOptions(0).Crisis!=null,"Stale sets never triggered a review.");
                    Act("donate");Check(V("puzzles")==0 && V("risk")==0,"Surplus release failed.");
                    break;
                case 204:
                    Review(2);Check(game.DecideSeat(0,"publish")!=null,"Unfinished book published.");
                    Review();Act("publish");
                    Check(Math.Abs(wood-n.Amount(R.Wood)-1)<.001 && V("books")==1 && V("author")==0,"Publication costs missing.");
                    var school=game.CommerceFixtureSite(B.School,staff:true);
                    Review();Act("rooms");Review();Check(V("active")==1,"Reading room inactive.");
                    school.Health=0;Review();Check(V("links")==0,"Destroyed reading room still counted.");
                    break;
                case 205:
                {
                    var farm=game.CommerceFixtureSite(B.Farm,staff:true);
                    Review();Act("cultivate");
                    int manager=V("manager0");
                    Check(manager>0 && V("farm0")==farm.Id,"Cultivation signed without manager.");
                    n.Production[(int)R.Food]=5;Review(3);
                    Check(V("fulfilled")==1 && V("farm0")==0,"Productive contract failed.");
                    Act("cultivate");game.State.Citizens[manager].Happiness=10;Review();
                    Check(V("risk")==1 && V("farm0")==0,"Grower withdrawal ignored.");
                    Act("review");Check(V("risk")==0,"Negotiations remained closed.");
                    break;
                }
                case 206:
                    Review();Act("study");Review();Act("access");
                    player.Health=63;Review();Act("treat");
                    Check(player.Health>63 && V("care")==2,"Appointment failed to use one voucher.");
                    Review(4);Check(game.DecideSeat(0,"treat")!=null && game.SeatOptions(0).Crisis!=null,"Expired audit allowed care.");
                    Act("quality");Check(game.SeatOptions(0).Crisis==null,"Care audit did not recover.");
                    break;
                case 207:
                    Review();Act("boxes");
                    var buyer=game.State.Citizens.Values.First(c=>c.Nation==0 && c.Id!=V("maker") && c.Adult);
                    buyer.Wealth=20;Review();Act("retail");
                    Check(Math.Abs(wood-n.Amount(R.Wood)-2)<.001 && buyer.Wealth==19 && V("stock")==1,"Packaging or buyer debit missing.");
                    break;
                case 208:
                    var fixedNet=Simulation.Load(rules,game.Save());
                    var house=fixedNet.CommerceFixtureSite(B.House);
                    var customer=fixedNet.State.Citizens[player.Id];
                    var exchange=fixedNet.State.Nations[0];
                    customer.Wealth=60;customer.Home=house.Id;
                    fixedNet.CommerceFixtureReview();
                    double till=exchange.Treasury;
                    Check(fixedNet.DecideSeat(0,"landline")==null && customer.Wealth==59 &&
                        exchange.Treasury==till+1 && exchange.Seat.Read("address0")==house.Id,
                        "Fixed line did not charge its subscriber.");
                    customer.Position=exchange.Capital+new Point(43,0);
                    fixedNet.CommerceFixtureReview();
                    Check(exchange.Seat.Read("served")==1,"Working away interrupted a household line.");
                    var moved=Simulation.Load(rules,fixedNet.Save());
                    moved.State.Citizens[customer.Id].Home=0;
                    moved.CommerceFixtureReview();
                    var change=moved.State.Nations[0].Seat;
                    Check(change.Read("risk")==1 && change.Read("served")==1 &&
                        moved.DecideSeat(0,"portable")!=null,"A household line travelled with its owner.");
                    for(int d=0;d<3;d++)moved.CommerceFixtureReview();
                    Check(change.Read("members")==0 && change.Read("address0")==0,"Expired address remained in service.");
                    change.Set("address0",house.Id);
                    try { Simulation.Load(rules,moved.Save());throw new InvalidOperationException("Orphan address accepted."); }
                    catch(InvalidDataException){}
                    player.Wealth=20;Review();Act("subscribe");Review();
                    Check(V("served")==1 && player.Wealth==19,"Relay service or fee missing.");
                    player.Position=n.Capital+new Point(41,0);Review(3);
                    Check(V("risk")==3 && V("served")==1,"Remote subscriber retained service.");
                    var renewal=Simulation.Load(rules,game.Save());
                    var seller=renewal.State.Nations[0];
                    foreach(var resident in renewal.State.Citizens.Values.Where(c=>c.Nation==0 && c.Id!=player.Id))
                    {
                        resident.Wealth=10;resident.Position=seller.Capital;
                        resident.Happiness=80;resident.Hunger=0;
                    }
                    double cash=seller.Treasury;
                    double local=renewal.State.Citizens.Values.Sum(c=>(double)c.Wealth);
                    Check(renewal.DecideSeat(0,"repair")==null && seller.Treasury==cash &&
                        renewal.State.Citizens.Values.Sum(c=>(double)c.Wealth)==local-1 &&
                        seller.Seat.Read("risk")==0 && seller.Seat.Read("term0")==3 && seller.Seat.Read("term1")==5 &&
                        renewal.DecideSeat(0,"repair")!=null,"Repairs lost the subscription or counted the fee twice.");
                    foreach(int index in new[]{0,1})
                        renewal.State.Citizens[seller.Seat.Read("member"+index)].Position=seller.Capital;
                    seller.Seat.Trust=38;
                    renewal.CommerceFixtureReview();
                    renewal.CommerceFixtureReview();
                    Check(seller.Seat.Read("reliableDays")==2 && seller.Seat.Trust==38,
                        "Reliability rewarded before three full service days.");
                    var interrupted=Simulation.Load(rules,renewal.Save());
                    interrupted.State.Citizens[player.Id].Position=seller.Capital+new Point(41,0);
                    interrupted.CommerceFixtureReview();
                    Check(interrupted.State.Nations[0].Seat.Read("reliableDays")==0 &&
                        interrupted.State.Nations[0].Seat.Trust==38,"Dropped line counted toward reliability.");
                    var steady=Simulation.Load(rules,renewal.Save());
                    steady.CommerceFixtureReview();
                    Check(steady.State.Nations[0].Seat.Trust==43 && steady.State.Nations[0].Seat.Read("reliableDays")==0,
                        "Full service failed to rebuild trust after reload.");
                    seller.Seat.Trust=54;
                    renewal.CommerceFixtureReview();
                    Check(seller.Seat.Trust==55,"Network recovery exceeded its limit.");
                    var restored=Simulation.Load(rules,game.Save());
                    restored.State.Citizens[player.Id].Position=n.Capital;
                    restored.CommerceFixtureReview();
                    var network=restored.State.Nations[0].Seat;
                    Check(network.Read("risk")==2 && network.Read("served")==2,"Restored service failed to clear one complaint.");
                    restored.CommerceFixtureReview();
                    Check(network.Read("risk")==2,"An empty network repaired itself.");
                    Act("credit");Check(V("risk")==0 && V("term0")==3,"Subscriber credits failed.");
                    break;
                case 209:
                {
                    Review();Act("cover");
                    int until=game.Day+3;
                    while(n.Seat.Reviewed<until){game.Advance();Check(game.Day<=until,"Missing claims review.");}
                    var site=game.CommerceFixtureSite(B.LumberCamp,staff:true);
                    site.Health-=10;
                    game.State.Weather[631]=new(631,0,WeatherHazard.Wildfire,game.Day-1,game.Day,game.Day+3,site.Position,.25f,site.Id);
                    Review();
                    Check(V("claim")==4,"Insured disaster did not open a claim.");
                    var recipient=game.State.Citizens[V("recipient")];float old=recipient.Wealth;double funds=n.Treasury;
                    Act("pay");Review();
                    Check(V("claim")==0 && V("settled")==1 && V("fund")==2 && recipient.Wealth==old+4 && funds==n.Treasury,
                        "Weather compensation was duplicated or charged twice.");
                    break;
                }
                case 210:
                {
                    var home=game.CommerceFixtureSite(B.House,resident:player);
                    player.Wealth=0;Review();Act("register");Review();Act("grant");
                    Check(player.Wealth==2 && player.Home==home.Id,"Estate grant changed ownership.");
                    Review();Act("release");Check(player.Home==home.Id && V("houses")==0,"Estate release displaced a tenant.");
                    break;
                }
                case 211:
                {
                    var plan=game.CommerceFixtureSite(B.MeetingHouse,progress:.1f);
                    Review();Check(V("site")==plan.Id && V("civic")==0,"Tender credited unfinished site.");
                    plan.Progress=1;Review();
                    Check(V("civic")==1 && V("days")==0,"Civic division missed the completed site.");
                    Act("works");Review(12);Check(V("risk")==1 && V("works")==0,"Empty tender rewarded.");
                    break;
                }
                case 212:
                    Review();Check(game.DecideSeat(0,"book")!=null,"No orbital project should exist in a classic opening.");
                    Act("observe");Check(V("finance")==2 && V("days")>0,"Astronomy grant did not spend project funds.");
                    break;
                case 213:
                    Review();Act("stage");Review();Act("print");Review();
                    Check(game.DecideSeat(0,"premiere")!=null && V("media")==3,"Premiere did not require a venue.");
                    game.CommerceFixtureSite(B.MeetingHouse,staff:true);Act("premiere");
                    Check(V("joint")==1 && V("risk")==4,"Joint release lost division fatigue.");
                    Review();Act("pause");Check(V("risk")==0,"Promotional rest failed.");
                    break;
                case 214:
                {
                    var athlete=game.State.Citizens[V("athlete")];float prior=athlete.Fatigue;
                    Review();Act("race");Review();Act("prototype");
                    Check(athlete.Fatigue==prior+14 && V("design")==1 && Math.Abs(wood-n.Amount(R.Wood)-1)<.001,
                        "Competition feedback or material debit missing.");
                    athlete.Happiness=10;Review();
                    Check(V("athlete")==0 && V("days")==0,"Sponsorship blocked voluntary withdrawal.");
                    break;
                }
            }
            SeatCommerceRules.Validate(s);
        }

        var orbit=Start(212,true);
        var client=orbit.State.Nations[0];var partner=orbit.State.Nations[1];
        orbit.CommerceFixturePlatform();
        void Charter(string id)
        {
            if(orbit.DecideSeat(0,id) is {} issue)throw new InvalidOperationException($"Commercial orbital service {id} · {issue}");
            orbit.CommerceFixtureReview();
        }
        Charter("finance");Charter("finance");
        double paid=client.Treasury,earned=partner.Treasury;
        float recorded=client.UsedToday[(int)R.Gold];
        Charter("book");
        Check(client.Treasury==paid && client.Seat.Read("finance")==4 && client.UsedToday[(int)R.Gold]==recorded &&
            client.Knowledge!.Booked!=null,"Reservation duplicated the escrow debit.");
        orbit.CommerceFixtureLaunch();
        Check(client.Seat.Read("launches")==1 && partner.Treasury==earned+8 && client.Knowledge!.LabUntil>orbit.Day,
            "Launch income did not match the existing charter agreement.");
        Console.WriteLine("Twelve commercial institutions, local retail, claims, withdrawal, service credits and launch escrow verified.");
        Simulation.BusinessScenarios(rules,203,214);
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal void CommerceFixtureReview()
        {
            var n=State.Nations[0];CommerceDay(n);n.Seat.Acted=0;
        }
        internal Building CommerceFixtureSite(BuildingKind kind,float progress=1,bool staff=false,Citizen? resident=null)
        {
            var site=AddBuilding(0,kind,State.Nations[0].Capital+new Point(9,0),progress);
            if(staff)
            {
                var worker=AddCitizen(0,site.Position,31);
                worker.Happiness=80;worker.Workplace=site.Id;worker.Activity=Activity.Working;
            }
            if(resident!=null)resident.Home=site.Id;
            RefreshPeople();RefreshAssignments();return site;
        }
        internal void CommerceFixturePlatform()
        {
            var pad=State.Buildings.Values.First(t=>t.Nation==1 && t.Kind==BuildingKind.Spaceport);
            var worker=AddCitizen(1,pad.Position,31);worker.Workplace=pad.Id;worker.Activity=Activity.Working;
            pad.Design!.Permits=1;pad.Design.PlatformUntil=Day+16;pad.Design.ListedUntil=Day+12;pad.Design.PoweredUntil=Day+8;
            var pact=new Treaty{Id=State.NextDiplomaticId++,Proposer=0,Receiver=1,Kind=TreatyKind.ResearchPact,Since=Day,Expires=Day+24};
            State.Treaties.Add(pact.Id,pact);
            RefreshPeople();RefreshAssignments();
        }
        internal void CommerceFixtureLaunch()
        {
            for(int i=0;i<3;i++)LaunchDay(State.Nations[0]);
            CommerceFixtureReview();
        }
    }
}
