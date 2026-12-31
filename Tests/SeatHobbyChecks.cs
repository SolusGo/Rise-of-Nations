using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

internal static class SeatHobbyChecks
{
    public static void Run(Balance rules)=>Simulation.HobbyScenarios(rules);
}

public sealed partial class Simulation
{
    internal static void HobbyScenarios(Balance rules)
    {
        string[] opening=["colony","climb","aquarium","bird","garden","model","stars","trail","play","collection","camp","fish","recipe","photo","board","reading","shelter","training","fitness","craft"];
        var failures=new List<string>();
        for(int number=716;number<716+opening.Length;number++)
        {
            try{Scenario(number);}
            catch(Exception error){failures.Add($"#{number} {error.Message}");}
            if(number is 719 or 721 or 727 or 730)
            {
                try{Classic(number);}
                catch(Exception error){failures.Add($"Classic #{number} {error.Message}");}
            }
        }
        if(failures.Count>0)throw new InvalidOperationException(string.Join(" · ",failures));
        void Classic(int number)
        {
            var profiles=rules.Nations.CampaignProfiles(1,42);
            profiles[0]=profiles[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,profiles,new WorldSettings(Nations:1));
            var n=game.State.Nations[0];var s=n.Seat;n.SetTreasury(200);
            void Need(bool ok,string issue){if(!ok)throw new InvalidOperationException(issue);}
            void Next(int count=1)
            {
                for(int i=0;i<count;i++){s.Acted=0;game.HobbyDay(n);SeatHobbyRules.Validate(s);}
            }
            void Pick(string prefix)
            {
                var move=game.SeatOptions(0).Choices.Where(x=>x.Problem==null && x.Priority>0 && n.Treasury-x.Gold>=s.Reserve)
                    .MaxBy(x=>x.Priority)??throw new InvalidOperationException("No delegated action for "+prefix);
                Need(move.Id.StartsWith(prefix,StringComparison.Ordinal) && game.DecideSeat(0,move.Id)==null,"Delegation rejected "+prefix);
                double funds=n.Treasury;
                Need(game.DecideSeat(0,move.Id)!=null && n.Treasury==funds,"Repeated decision charged twice.");
            }
            Pick(opening[number-716]);Next();
            switch(number)
            {
                case 719:
                    Pick("habitat-");Next(3);
                    Need(s.Read("surveys")==1 && s.Read("sightings")==0 && s.Read("mask")==0,"Habitat visit created a bird sighting.");break;
                case 721:
                    var station=game.WorksTestSite(B.Farm);Pick("study-");station.Health=0;Next();
                    Need(s.Read("risk")==1 && s.Read("proposals")==0,"Failed endpoint yielded a layout.");
                    Pick("review");Next();station.Health=50;Pick("study-");Next(3);
                    Need(s.Read("proposals")==1 && s.Read("layouts")==0 && game.State.Railways.Count==0,"Route proposal became a real railway.");break;
                case 727:
                    Pick("dry");Next(3);
                    Need(s.Read("practices")==1 && s.Read("derbies")==0 && s.Read("wild")==0,"Dry casting invented a fishery.");break;
                case 730:
                    Pick("round");Next();
                    for(int turn=0;turn<6 && s.Read("days")>0;turn++){Pick("take-");Next();}
                    Need(s.Read("games")==1 && s.Read("wins")==1,"Delegated strategy did not finish the game.");break;
            }
        }
        void Scenario(int number)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Traits=[],Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key};
            var game=New(rules,42,setup,WorldSettings.Standard with {Food=number is 719 or 727?new FoodSettings():null});
            var w=game.State;var n=w.Nations[0];var s=n.Seat;n.SetTreasury(200);
            var hall=w.Buildings.Values.First(t=>t.Nation==0 && t.Kind==B.TownHall);
            int V(string k)=>s.Read(k);
            void Need(bool ok,string issue){if(!ok)throw new InvalidOperationException($"Hobby #{number} · {issue}");}
            void Act(string id)
            {
                var issue=game.DecideSeat(0,id);Need(issue==null,id+" · "+issue);SeatHobbyRules.Validate(s);
            }
            void Next(int times=1)
            {
                for(int i=0;i<times;i++){game.HobbyDay(n);s.Acted=0;SeatHobbyRules.Validate(s);}
            }
            string Find(string prefix)=>game.SeatOptions(0).Choices.FirstOrDefault(c=>c.Id.StartsWith(prefix,StringComparison.Ordinal) && c.Problem==null)?.Id??
                throw new InvalidOperationException($"Hobby #{number} · Missing {prefix} choice.");
            Act(opening[number-716]);
            var loaded=Load(rules,game.Save());
            Need(s.Accounts.SequenceEqual(loaded.State.Nations[0].Seat.Accounts) && loaded.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,"Opening lost on reload.");
            Next();
            var people=game.Trials(n).Where(c=>c.Id!=n.Leader!.Citizen).ToArray();
            switch(number)
            {
                case 716:
                    Act("display");Next();Act("note");Next();Act("note");Next(2);
                    Need(V("displays")==1 && V("calm")<70 && game.DecideSeat(0,"display")!=null,"Colony welfare ignored.");
                    Next(4);Need(V("calm")>=70,"Colony did not recover.");break;
                case 717:
                    game.Terrain.Deposits.Add(new(DepositKind.Stone,hall.Position,4));
                    Act("access");Next();Act("climb-"+hall.Id);Next(5);
                    Need(V("ascents")==1 && V("access")==0,"Access permit ignored.");break;
                case 718:
                    Act("tank-13");Next(4);Need(V("risk")==1 && V("habitats")==0,"Water quality ignored.");
                    Act("review");Next();Act("filter");Next(4);Act("tank-8");Next(4);Need(V("habitats")==1,"Habitat failed after servicing.");break;
                case 719:
                {
                    var bird=new WildGroup{Id=920011,Species=WildSpecies.Goose,Count=8,Capacity=10,Home=hall.Position,Position=hall.Position};
                    game.Food.Wildlife.Insert(0,bird);Act("station-"+hall.Id);Next();Act("watch-"+bird.Id);Next();
                    Need(V("sightings")==1 && V("mask")==1 && bird.Count==8,"Bird atlas skipped the sighting or removed a bird.");break;
                }
                case 720:
                {
                    var garden=game.WorksTestSite(B.Farm);Act("garden-"+garden.Id);n.Production[(int)R.Food]=10;Next(4);
                    Need(V("prizes")==1 && V("winner")>0,"No garden prize.");break;
                }
                case 721:
                {
                    var a=game.WorksTestSite(B.FreightStation);var z=game.WorksTestSite(B.FreightStation,26);
                    var line=new RailLine{Id=w.NextId++,From=a.Id,To=z.Id,Construction=1,Path=[a.Position,z.Position],Length=26};
                    w.Railways.Add(line.Id,line);Act("scale");Next();Act("line-"+line.Id);Next(12);
                    Need(V("length")==52 && V("layouts")==1 && line.Length==26 && w.Railways.Count==1,"Miniature lost scale or mutated the railway.");break;
                }
                case 722:
                    Act("public");Next();Act("observe");Next();Act("observe");Next();
                    Need(V("record")>=2 && V("observations")==1,"Observation score failed.");break;
                case 723:
                {
                    var stop=game.WorksTestSite(B.School);stop.Position=n.Capital+new Point(32,0);
                    game.Terrain.Deposits.Add(new(DepositKind.Forest,stop.Position,3));Act("walk-"+stop.Id);
                    var walker=w.Citizens[V("host")];Need(walker.Moving,"No actual trail journey.");
                    for(int i=0;i<500 && walker.Moving;i++)game.Move(walker,game.Step);
                    Next();Need(V("hikes")==1 && V("distance")>=20,"Trail not completed.");break;
                }
                case 724:
                    game.Record(HistoricalEventKind.StructureCompleted,0,hall.Id,"Founders' Hall",hall.Position,"Opened");
                    int entry=w.History.Count;
                    Act("play-"+entry);Next(4);Need(V("shows")==1 && w.History[entry-1].Name=="Founders' Hall","Performance rewrote the source.");break;
                case 725:
                {
                    float wood=n.Amount(R.Wood);Act("piece-Wood");Next();Act("piece-Wood");Next();Act("loan");Next(3);
                    Need(V("exhibits")==1 && V("loans")==2 && wood-n.Amount(R.Wood)==4,"Exhibition duplicated inventory.");
                    for(int i=0;i<4;i++){Act("piece-Wood");Next();}
                    Need(V("pieces")==6 && game.DecideSeat(0,"piece-Wood")!=null && wood-n.Amount(R.Wood)==12,"Cabinet cap bypassed.");
                    Act("retire");Need(V("pieces")==0 && wood-n.Amount(R.Wood)==12,"Retired collection refunded materials.");break;
                }
                case 726:
                    game.Terrain.Deposits.Add(new(DepositKind.Forest,hall.Position,4));
                    Act("fuel");Next();Act("camp-"+hall.Id);Next(4);Need(V("camps")==1 && V("fuel")==0,"Spring camp fuel mismatch.");break;
                case 727:
                {
                    var fish=new WildGroup{Id=920012,Species=WildSpecies.LakeFish,Region=WildRegion.Lake,Count=20,Capacity=20,Home=hall.Position,Position=hall.Position};
                    game.Food.Wildlife.Insert(0,fish);Act("cast-"+fish.Id);Next(3);
                    Need(V("derbies")==1 && fish.Count==20 && V("winner")>0,"Casting changed stock or produced no result.");break;
                }
                case 728:
                {
                    float before=n.Amount(R.Food);Act(Find("cook-"));Next();Act("serve");Next();
                    Need(V("feasts")==1 && V("meals")==1 && Math.Abs(before-n.Amount(R.Food)-rules.Meal)<.001,"Recipe exchange failed to pay the pantry.");break;
                }
                case 729:
                    Act("theme-3");Next();Act("record-"+hall.Id);Next();Need(V("pictures")==1 && V("print3")==hall.Id,"Landscape study missing.");break;
                case 730:
                    Act("round");Next();
                    for(int turn=0;turn<6 && V("days")>0;turn++){int take=V("stones")%4;Act("take-"+(take==0?1:take));Next();}
                    Need(V("games")==1 && V("wins")==1 && V("stones")==0,"Legal league play failed.");break;
                case 731:
                    Act("book-0");Next();string first=Find("response-");Act(first);Next();
                    Need(game.DecideSeat(0,first)!=null,"Duplicate response counted.");
                    Act(Find("response-"));Next(3);Need(V("debates")==1 && V("library")==1,"Reading quorum lost.");break;
                case 732:
                    foreach(var c in people)c.Home=hall.Id;
                    Act("rescue");Next();Need(V("comfort")<70,"Adoption threshold bypassed.");
                    Act("review");Next();Act("rescue");Next(3);Act(Find("adopt-"));
                    Need(V("rescued")==1 && V("adoptions")==1 && V("waiting")==0,"Resuming care duplicated a rescue.");break;
                case 733:
                    Act("train");Next(3);var client=people.First(c=>c.Id!=V("host"));client.Fatigue=26;
                    Act("assist-"+client.Id);Next();Need(V("companions")==1 && client.Fatigue<26,"Companion visit failed.");break;
                case 734:
                    Act(Find("exercise-"));Next(2);var runner=w.Citizens[V("host")];
                    Need(V("classes")==0 && runner.Fatigue>V("start"),"No recovery interval.");
                    Next(3);Need(V("classes")==1 && runner.Fatigue<=V("start"),"Group did not recover.");break;
                case 735:
                {
                    var shop=game.WorksTestSite(B.LumberCamp);float wood=n.Amount(R.Wood);Act("make-"+shop.Id+"-Wood");Next(2);
                    Need(V("projects")==1 && wood-n.Amount(R.Wood)==2 && V("range")==1,"Bench costs or design missing.");break;
                }
            }
            string invitation=new[]{"panels","crag","drain","hide","cuttings","museum","ephemeris","marker","encore","catalogue",
                "shelter","release-day","return-meal","gallery","analyse","preface","visit-home","outreach","cooldown","pattern"}[number-716];
            s.Acted=0;
            int events=SeatHobbyRules.PublicEvents(s);
            var trial=Load(rules,game.Save());
            var copy=Load(rules,trial.Save());
            foreach(var scenario in new[]{trial,copy})
            {
                var log=scenario.State.Nations[0].Seat;
                // Save files regenerate the map from its seed. Restore the synthetic stone face only after testing its loss.
                if(number==717 && !scenario.Terrain.NearDeposit(hall.Position,DepositKind.Stone,14) && scenario.Terrain.Height(hall.Position)<8)
                {
                    Need(scenario.DecideSeat(0,invitation)!=null && log.Read("access")==0,"Inspection without a stone face.");
                    scenario.Terrain.Deposits.Add(new(DepositKind.Stone,hall.Position,4));
                }
                string? result=scenario.DecideSeat(0,invitation);
                Need(result==null,invitation+" "+result);
                log.Acted=0;
                Need(log.Read("hosted")==events && SeatHobbyRules.PublicEvents(log)==events && scenario.DecideSeat(0,invitation)!=null,
                    "Invitation counted twice or credited achievement.");
                SeatHobbyRules.Validate(log);
            }
            Need(trial.Save()==copy.Save(),"Invitation changed across checkpoint.");
            s.Set("days",80);
            try{SeatHobbyRules.Validate(s);throw new InvalidOperationException($"Hobby #{number} allowed excessive deadlines.");}
            catch(InvalidDataException){}
        }
    }
}
