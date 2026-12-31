using Sovereign.Core;
using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;

internal static class SeatScienceChecks
{
    public static void Run(Balance rules)
    {
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException(reason);
        }
        string[] first=["fellowship","examiner","observatory","garden","survey","prototype","register","instrument","curator","office","station","charts","seminar"];
        Simulation Start(int number,bool fog=false)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Traits=[],Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==number).Key};
            var game=Simulation.New(rules,42,profiles,WorldSettings.Standard with {LocalStores=number is 243 or 246 or 248,Reconnaissance=fog,Diplomacy=true,Seasons=true});
            game.State.Nations[0].SetTreasury(200);
            return game;
        }
        for(int number=241;number<=253;number++)
        {
            var game=Start(number);
            var n=game.State.Nations[0];var s=n.Seat;
            int V(string k)=>s.Read(k);
            void Act(string id)
            {
                if(game.DecideSeat(0,id) is {} problem)throw new InvalidOperationException($"Science #{number} {id} · {problem}");
            }
            void Day(int count=1)
            {
                for(int i=0;i<count;i++)game.ScienceTestDay();
            }
            float initialWood=n.Amount(R.Wood),initialStone=n.Amount(R.Stone);
            Act(first[number-241]);
            var copy=Simulation.Load(rules,game.Save());
            Check(copy.State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts) && copy.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,
                $"Science #{number} did not reload.");
            switch(number)
            {
                case 241:
                    Day();Act("fellowship");Day(6);Act("publish");
                    Check(V("projects")==1 && V("structures")==0 && V("soil")==1,"Fellowship split credited the wrong project.");
                    s.Census.Adults=2;
                    n.Research.Paused=true;
                    n.Ministry.Cabinet.Remove(Portfolio.Research);
                    bool Productive()=>game.GoalMet(n,ProgrammeGoal.Science,s.Trust);
                    Check(Productive(),"Active joint paper did not qualify for science sponsorship.");
                    s.Set("risk",4);
                    Check(!Productive(),"A disputed joint paper met the research pledge.");
                    s.Set("risk",0);
                    var scholar=game.State.Citizens[V("scholar0")];scholar.Happiness=10;Day();
                    Check(!Productive(),"An empty circle still qualified for science sponsorship.");
                    Check(V("fellows")==1 && V("scholar0")!=scholar.Id && V("split")==0,"Fellow could not withdraw.");
                    break;
                case 242:
                {
                    var home=game.ScienceTestSite(B.House,.2f);
                    Day();Act("certify");Day();
                    Check(V("certificates")==0,"Incomplete building certified.");
                    home.Progress=1;Day();Check(V("certificates")==1,"Completed building ignored.");
                    var civic=game.ScienceTestSite(B.University,.6f);
                    Act("certify");civic.Health=0;Day();
                    Check(game.SeatOptions(0).Crisis!=null,"Lost construction site passed.");
                    Act("review");Check(V("risk")==0,"Certification review failed.");
                    break;
                }
                case 243:
                    Check(n.Amount(R.Wood)==initialWood-2,"Observatory did not use local wood.");
                    Day();Act("watch");Day(4);
                    Check(V("readings")==4 && game.SeatOptions(0).Crisis!=null,"Instrument drift missing.");
                    Day();Check(V("readings")==4,"Readings accepted during drift.");
                    Act("calibrate");Day(4);Act("calibrate");Day(4);
                    Check(V("campaigns")==1 && V("days")==0,"Observation campaign did not settle.");
                    break;
                case 244:
                    Day();Act("catalogue");Day();Act("catalogue");Day(3);
                    Check(V("varieties")==2 && V("plant0")!=V("plant1") && game.SeatOptions(0).Crisis!=null,"Plant collection duplicated or stress missing.");
                    Act("tend");Check(V("risk")==0 && V("days")>0,"Garden care failed.");
                    break;
                case 245:
                {
                    Day();Act("survey");Day();Act("verify");Day();
                    Check(game.DecideSeat(0,"exchange")!=null,"Maps exchanged without a research agreement.");
                    var (offer,problem)=game.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
                    Check(offer!=null && game.AnswerTreaty(1,offer.Id,true)==null,problem??"Research pact rejected.");
                    Act("exchange");Check(V("exchanges")==1 && V("verified")==0,"Atlas sheets reused.");
                    var fog=Start(245,true);var knowledge=fog.State.Nations[0].Intel.Explored.ToArray();
                    Check(fog.DecideSeat(0,"survey")==null && knowledge.SequenceEqual(fog.State.Nations[0].Intel.Explored) &&
                        fog.KnownCapital(0,1)==null,"Topographic survey leaked a foreign capital or exploration.");
                    break;
                }
                case 246:
                    Day(2);
                    Check(V("risk")==2 && game.DecideSeat(0,"licence")!=null,"Prototype licensed without a practical trial.");
                    Act("withdraw");game.ScienceTestSite(B.Quarry,1,true);Day();Act("prototype");Day(2);Act("licence");
                    Check(V("licences")==1 && V("line")==1 && n.Amount(R.Wood)==initialWood-6,"Licence lost prototype inputs.");
                    break;
                case 247:
                {
                    Day();Check(game.DecideSeat(0,"appointment")!=null,"Appointment allowed without work history.");
                    var works=game.ScienceTestSite(B.School,1,true);Act("appointment");
                    var expert=game.State.Citizens[V("expert")];Check(expert.Workplace==works.Id && V("merit")>=2,"Merit ignored the working scholar.");
                    expert.LastTrade="Farmer";Day();Check(V("risk")==1 && V("tenures")==0,"Unrelated trade retained credentials.");
                    Act("release");Check(expert.Workplace==works.Id,"Release dismissed a worker.");
                    break;
                }
                case 248:
                    Check(n.Amount(R.Stone)==initialStone-2,"Laboratory stone debit missing.");
                    Day();Act("motion");Day();Act("motion");Day();Act("motion");Day();
                    Check(game.DecideSeat(0,"light")!=null,"Instrument interference ignored.");
                    Act("reset");
                    foreach(string topic in new[]{"light","motion","light","motion","light"}){Day();Act(topic);}
                    Day();Act("replicate");
                    Check(V("replications")==1 && V("light")==0,"Peer review did not consume paired observations.");
                    break;
                case 249:
                {
                    Day();Check(game.DecideSeat(0,"excavate")!=null,"Excavation invented a historic site.");
                    var old=game.ScienceTestSite(B.House,1);
                    old.Health=0;
                    for(int i=0;i<rules.TickRate*4 && !game.State.Ruins.ContainsKey(old.Id);i++)game.Advance();
                    Check(game.State.Ruins.ContainsKey(old.Id),"Failed to produce real campaign ruins.");
                    Act("excavate");Day(3);Act("rebuild");
                    int id=game.State.Ruins[old.Id].RestoredBy;
                    Check(id>0 && !game.State.Buildings[id].Complete && n.Amount(R.Wood)<initialWood && V("restored")==0,
                        "Reconstruction bypassed costs or normal building time.");
                    game.State.Buildings[id].Progress=1;Day();Check(V("restored")==1,"Restoration was ignored.");
                    break;
                }
                case 250:
                    Day();Act("geology");Day();Act("geology");Day();
                    Check(V("ore0")!=V("ore1") && game.SeatOptions(0).Crisis!=null,"Geological atlas repeated a deposit.");
                    Act("verify");Day();Act("quarry");
                    Check(V("deposits")==2 && V("guide")==1 && V("days")>0,"Quarry guidance lost verified readings.");
                    break;
                case 251:
                {
                    Day(2);Act("outlook");Day();
                    Check(V("forecasts")==1 && game.DecideSeat(0,"outlook")!=null,"Duplicate seasonal outlook.");
                    var station=game.State.Buildings[V("station")];
                    game.State.Weather[932]=new(932,0,WeatherHazard.Storm,game.Day,game.Day+2,game.Day+5,station.Position,.23f,station.Id);
                    var costs=Simulation.WeatherResponse(game.State.Weather[932]).Cost;
                    double treasury=n.Treasury;
                    Act("prepare");Day();
                    Check(V("prepared")==1 && game.State.Weather[932].Prepared,"Public warning was not resolved.");
                    Check(game.DecideSeat(0,"prepare")!=null,"Weather costs could be paid twice.");
                    Check(n.Amount(R.Wood)==initialWood-costs[R.Wood] && n.Treasury==treasury-costs[R.Gold],
                        "Weather response consumed the wrong quantities.");
                    break;
                }
                case 252:
                {
                    Day();Check(game.DecideSeat(0,"expedition")!=null,"Survey launched without a vessel.");
                    var points=Enumerable.Range(-15,31).SelectMany(x=>Enumerable.Range(-15,31).Select(y=>new Point(x*15,y*15)))
                        .Where(game.Water.Open).Take(3).ToArray();
                    var sailor=game.State.Citizens.Values.First(c=>c.Nation==0 && c.Id!=n.Leader!.Citizen);
                    var craft=new Vessel{Id=game.State.NextId++,Nation=0,Kind=VesselKind.CoastalScout,Position=points[0],Health=70,Crew=[sailor.Id]};
                    sailor.Embarked=craft.Id;game.State.Vessels.Add(craft.Id,craft);
                    Act("expedition");Day(2);Check(V("samples")==1,"Same water location counted twice.");
                    craft.Position=points[1];Day();craft.Position=points[2];Day();
                    Check(V("voyages")==1 && craft.Path.Count==0 && sailor.Embarked==craft.Id,"Voyage altered crew or navigation.");
                    break;
                }
                case 253:
                {
                    int area=V("width")*V("height");
                    string solution=game.SeatOptions(0).Choices.Single(a=>a.Name==$"{area} m²").Id;
                    string wrong=game.SeatOptions(0).Choices.First(a=>a.Id.StartsWith("answer-") && a.Id!=solution).Id;
                    Day();Act(wrong);Day();Act(wrong);Day();
                    Check(game.DecideSeat(0,solution)!=null,"Tutorial requirement ignored.");
                    Act("tutorial");Day();Act(solution);Day();Act("grant-1");
                    Check(V("proofs")==1 && V("credits")==0 && V("grant")==1,"A geometry proof failed to unlock planning.");
                    break;
                }
            }
            SeatScienceRules.Validate(s);
        }
        Simulation.CheckApplications(rules,true);
        Console.WriteLine("Thirteen science institutions, voluntary fellowships, survey visibility, reconstruction, weather and planning verified.");
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal void ScienceTestDay()
        {
            var n=State.Nations[0];ScienceDay(n);n.Seat.Acted=0;
        }

        internal Building ScienceTestSite(BuildingKind kind,float progress,bool staff=false)
        {
            var position=kind==BuildingKind.Quarry?Terrain.Deposits.Where(d=>d.Kind==DepositKind.Stone)
                    .MinBy(d=>d.Position.DistanceTo(State.Nations[0].Capital)).Position:
                Enumerable.Range(0,24).Select(i=>State.Nations[0].Capital+Point.Polar(i*MathF.Tau/24,13))
                    .First(p=>PlacementProblem(0,kind,p,false)==null);
            var site=AddBuilding(0,kind,position,progress);
            if(staff)
            {
                var worker=AddCitizen(0,position,30);worker.Activity=Activity.Working;worker.Workplace=site.Id;worker.Happiness=80;
                WorkedAs(worker,TradeAt(kind),site.Id);
            }
            RefreshPeople();RefreshAssignments();return site;
        }
    }
}
