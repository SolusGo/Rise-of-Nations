using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

internal static class SeatExileChecks
{
    public static void Run(Balance rules)=>Simulation.ExileScenarios(rules);
}

public sealed partial class Simulation
{
    internal static void ExileScenarios(Balance rules)
    {
        string[] opening=["expedition","petition","compact","welcome","contract","claims","bazaar","relief","lineage","reform"];
        for(int number=476;number<=485;number++)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,setup,WorldSettings.Standard with {Diplomacy=number==477,LocalStores=number==483});
            var w=game.State;var n=w.Nations[0];var s=n.Seat;n.SetTreasury(200);
            var capital=w.Settlements.Values.First(t=>t.Nation==0 && t.Capital);
            var hall=w.Buildings.Values.First(t=>t.Nation==0 && t.Kind==B.TownHall);
            int V(string k)=>s.Read(k);
            void Need(bool ok,string issue){if(!ok)throw new InvalidOperationException($"Exile #{number} · {issue}");}
            void Act(string id)
            {
                var issue=game.DecideSeat(0,id);Need(issue==null,id+" · "+issue);SeatExileRules.Validate(s);
            }
            void Next(int times=1)
            {
                for(int i=0;i<times;i++){game.ExileDay(n);s.Acted=0;SeatExileRules.Validate(s);}
            }
            string Find(string prefix)=>game.SeatOptions(0).Choices.FirstOrDefault(c=>c.Id.StartsWith(prefix,StringComparison.Ordinal) && c.Problem==null)?.Id??
                throw new InvalidOperationException($"Exile #{number} · Missing {prefix} choice.");
            Act(opening[number-476]);
            var loaded=Load(rules,game.Save());
            Need(s.Accounts.SequenceEqual(loaded.State.Nations[0].Seat.Accounts) && loaded.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Opening lost on reload.");
            Next();
            var people=game.Trials(n).Where(c=>c.Id!=n.Leader!.Citizen).ToArray();
            switch(number)
            {
                case 476:
                {
                    var frontier=game.WorksTestSite(B.School);frontier.Position=n.Capital+new Point(31,0);
                    Act("brief");Next();Act("travel-"+frontier.Id);
                    var person=w.Citizens[V("trader")];Need(person.Moving && V("attempts")==1 && V("chance")>69,"Preparation or journey skipped.");
                    for(int i=0;i<500 && person.Moving;i++)game.Move(person,game.Step);
                    Next();Need(V("days")==0 && V("voyages")+V("risk")==1,"Arrival did not resolve the commercial risk.");
                    int before=V("voyages");float balance=person.Wealth;Act("report");Next();
                    Need(person.Wealth==balance+2 && V("voyages")==before && V("risk")==0 && V("reports")==1,"Frontier report forged a market.");
                    Next(10);Need(V("trade")==0 && game.DecideSeat(0,"report")!=null,"Benefits or report did not expire.");break;
                }
                case 477:
                {
                    Act("alliance-1");Next();Need(game.DecideSeat(0,"file-1")!=null,"Alliance consent bypassed.");
                    var alliance=w.DiplomaticOffers.Values.First(t=>t.Proposer==0 && t.Receiver==1 && t.Kind==TreatyKind.DefensiveAlliance);
                    Need(game.AnswerTreaty(1,alliance.Id,true)==null,"Alliance rejected.");
                    Act("file-1");Next(4);Need(V("risk")==1,"Unpledged chapter pardoned.");
                    Act("review");Next();Act("file-1");Next();Act("pledge");Next(3);Need(V("pardons")==1,"Civic return failed.");
                    Act("reunion");Next(2);Need(V("joint")==1 && V("pardons")==1,"Allied meeting forged a pardon.");break;
                }
                case 478:
                {
                    int previous=n.Leader!.Citizen;Act(Find("heir-"));Next();int chosen=V("candidate");
                    Need(chosen==n.Ministry.CrownHeir && V("successions")==0,"Nomination bypassed the real succession system.");
                    Act("mediate");Next(2);Need(V("hearings")==1 && n.Leader?.Citizen==previous && V("successions")==0,"Hearing bypassed succession.");
                    w.Citizens[previous].Health=0;game.ReviewLeadership();Next();
                    Need(n.Leader?.Citizen==chosen && V("successions")==1 && V("candidate")==0,"Real family succession ignored.");break;
                }
                case 479:
                {
                    var newcomer=people[0];newcomer.BirthNation=1;newcomer.Home=hall.Id;
                    newcomer.Refuge=new(1,2,"Far harbour",0,1);var status=newcomer.Refuge;
                    Act(Find("host-"));Next();Act("pair-"+newcomer.Id);Next(3);
                    Need(V("integrated")==1 && newcomer.Refuge==status && newcomer.Home==hall.Id && newcomer.Nation==0,"Welcome changed relocation rights.");
                    Act("class");Next(2);Need(V("lessons")==1 && newcomer.Refuge==status && newcomer.Home==hall.Id,"Mentorship changed status.");break;
                }
                case 480:
                {
                    var guard=people[0];guard.Unit=UnitKind.Infantry;guard.Activity=Activity.Guarding;game.RefreshPeople();
                    Act("guard-"+capital.Id);Next(3);Need(V("services")==1 && V("recognition")==33 && guard.Activity==Activity.Guarding,"Private contract reissued orders.");
                    Act("attest");Next();Need(V("recognition")==39 && game.DecideSeat(0,"attest")!=null && guard.Activity==Activity.Guarding,"Repeated attestation.");
                    Act("guard-"+capital.Id);guard.Activity=Activity.Fighting;Next(5);Need(V("risk")==1 && V("services")==1,"Combat counted as service.");
                    Act("oversight");Need(V("risk")==0 && guard.Activity==Activity.Fighting,"Oversight replaced orders.");break;
                }
                case 481:
                {
                    Act("case");Next();Act("settle");Next();Need(V("risk")==1 && V("settled")==0,"Unverified claim paid.");
                    Act("hearing");Next();Act("case");Next();Act(Find("hear-"));Next();Act(Find("hear-"));Next();
                    var resident=w.Citizens[V("claimant")];float wealth=resident.Wealth;double gold=n.Treasury;
                    Need(game.SeatOptions(0).Choices.Single(c=>c.Id=="settle").Gold==2,"Settlement charge hidden from delegation.");
                    Act("settle");Next();Need(V("settled")==1 && n.Treasury==gold-2 && resident.Wealth==wealth+2 &&
                        game.DecideSeat(0,"settle")!=null,"Restitution duplicated or lost funds.");
                    Act("expenses");Next();Need(n.Treasury==gold-4 && resident.Wealth==wealth+2 && game.DecideSeat(0,"expenses")!=null,
                        "Witness reimbursement paid the claimant.");break;
                }
                case 482:
                {
                    var venue=game.WorksTestSite(B.Marketplace);foreach(var visitor in people)visitor.Wealth=5;
                    double before=n.Treasury;double personal=w.Citizens.Values.Where(c=>c.Nation==0).Sum(c=>c.Wealth);
                    Act("open-"+venue.Id);Next(3);
                    Need(V("risk")==1 && V("markets")>0 && n.Treasury-before==V("admissions") &&
                        Math.Abs(personal-w.Citizens.Values.Where(c=>c.Nation==0).Sum(c=>c.Wealth)-V("admissions"))<.001,"Bazaar did not reconcile admission receipts.");
                    Act("audit");Need(V("pressure")==0 && V("public")==1,"Audit failed.");
                    Next();before=n.Treasury;Act("open-"+venue.Id);Next();Act("passes");Next();
                    Need(V("free")==2 && n.Treasury-before==V("admissions") && game.DecideSeat(0,"passes")!=null,"Free admission generated gold.");break;
                }
                case 483:
                {
                    var town=game.HealthTestTown();town.Loyalty=40;
                    var store=game.WorksTestSite(B.Warehouse);store.Settlement=town.Id;
                    var driver=people[0];driver.WorkOrder=WorkerOrder.Freight;
                    driver.Freight=new(){Origin=hall.Id,Destination=store.Id,Material=R.Wood,Delivered=9};game.RefreshAssignments();
                    Act("supply-"+driver.Id);Next();Need(V("supplies")==0,"Old route delivery counted.");
                    driver.Freight.Delivered+=2;Next();Need(V("supplies")==1 && town.Loyalty>40 && driver.Freight.Delivered==11,"Fresh delivery missed or cargo duplicated.");
                    Act("sustain");Next();Need(V("links")==0,"Reused the original receipt.");
                    driver.Freight.Delivered+=2;Next();Need(V("links")==1 && driver.WorkOrder==WorkerOrder.Freight,"Sustained route changed orders.");break;
                }
                case 484:
                {
                    game.Record(HistoricalEventKind.StructureCompleted,0,hall.Id,"Town hall",hall.Position,"Opening");
                    string key="evidence-"+w.History.Count;Act(key);Next(3);Need(V("risk")==1,"Unendorsed petition accepted.");
                    Act("review");Next();Act(key);Next();Act("endorse");Next(2);
                    Need(V("status")==25 && V("honours")==1 && game.DecideSeat(0,key)!=null,"Evidence accepted twice.");
                    Act("dedicate");Next();Need(V("status")==15 && game.DecideSeat(0,key)!=null,"Dedication reopened evidence.");break;
                }
                case 485:
                {
                    foreach(var c in people)c.Wealth=10;
                    double gold=n.Treasury;Act("dues");Next(4);
                    Need(V("risk")==1 && V("collect")==0 && n.Treasury-gold==4,"Pressure did not suspend collections.");
                    Act("review");var farm=game.WorksTestSite(B.Farm);Next();Act("license-"+farm.Id);Next(2);
                    Need(V("enterprises")==1 && V("legacy")==3 && V("collect")==0,"Enterprise did not replace its legacy account.");
                    var donor=w.Citizens[V("payer")];float fees=donor.Wealth;Act("repay");Next();
                    Need(donor.Wealth==fees+1 && game.DecideSeat(0,"repay")!=null,"Contributions repaid more than once.");break;
                }
            }
            s.Set("risk",77);try{SeatExileRules.Validate(s);throw new InvalidOperationException($"Invalid exile register #{number} accepted.");}
            catch(InvalidDataException){}
        }
        foreach(int age in new[]{1,5,9,11,14})
        {
            var start=new RuralTrial(RuralStart(rules,477,age:age));start.Act("petition");start.Next();start.Act("reunion");start.Next();
            foreach(var t in new[]{start,new RuralTrial(Load(rules,start.Sim.Save()))})
            {
                t.Next();int duration=3+t.Sim.CollectiveEra(t.N);
                t.Need(t.R("returnDays")==duration && t.R("reunions")==1 && t.R("pardons")==0,"Domestic meeting altered an alliance.");
                t.Next(duration);t.Need(t.R("returnDays")==0 && t.Sim.DecideSeat(0,"reunion")!=null,"Repeated single domestic meeting.");
                t.S.Set("reunion",3);
                try{SeatExileRules.Validate(t.S);throw new InvalidOperationException("Invalid reunion length accepted.");}
                catch(InvalidDataException){}
            }
        }
    }
}
