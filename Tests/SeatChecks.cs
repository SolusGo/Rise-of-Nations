using Sovereign.Core;

internal static class SeatChecks
{
    private static void Check(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException(message);
    }

    // Take each fork from exactly the same founding save. Compare changes
    // to the institution, excluding names, the action log and its fee.
    internal static void Branches(Balance rules)
    {
        static string Csv(string s)=>"\""+s.Replace("\"","\"\"").Replace("\n"," ").Replace("\r"," ")+"\"";
        static string State(Nation n)=>System.Text.Json.JsonSerializer.Serialize(new {
            n.Seat.Accounts,n.Seat.Trust,n.Seat.Legitimacy,n.Seat.Relations,n.Seat.Statutes,
            n.Seat.Honours,n.Seat.Project,n.Seat.Guild,n.Seat.Office,n.Seat.WorksOrder,
            Cabinet=n.Ministry.Cabinet.OrderBy(pair=>pair.Key).ToArray()
        });
        Console.WriteLine("Number,Government,Choices,Blocked,Executed,DistinctChanges,Restored,Actions,ChangedAccounts");
        foreach(var (key,rule) in rules.Nations.Governments.OrderBy(p=>p.Value.CatalogueNumber))
        {
            int number=rule.CatalogueNumber;
            var setup=rules.Nations.CampaignProfiles(3,42,false);
            setup[0]=setup[0] with {Government=key,Traits=rule.SignatureTraits.Take(4).ToArray()};
            var sim=Simulation.New(rules,42,setup,new WorldSettings(Diplomacy:true,Food:new FoodSettings(),
                LivingPopulation:true,CharterVictories:true,RoyalLegacy:true));
            var start=sim.Save();
            var board=sim.SeatOptions(0);
            var initial=sim.State.Nations[0];
            var before=State(initial);
            var outcomes=new HashSet<string>();
            var accounts=new SortedSet<string>(StringComparer.Ordinal);
            var executed=new List<string>();
            int blocked=0;
            foreach(var choice in board.Choices)
            {
                string id=$"Government {number} · {choice.Id}";
                Check(!string.IsNullOrWhiteSpace(choice.Detail),id+" lacks instructions.");
                var fork=Simulation.Load(rules,start);
                var n=fork.State.Nations[0];
                double cash=n.Treasury;
                var issue=fork.DecideSeat(0,choice.Id);
                if(choice.Problem!=null)
                {
                    Check(issue!=null && n.Treasury==cash && n.Seat.Acted==initial.Seat.Acted &&
                        State(n)==before && n.Seat.Log.SequenceEqual(initial.Seat.Log),id+" changed a blocked decision.");
                    blocked++;
                    continue;
                }
                Check(issue==null && n.Seat.Acted==fork.Day && n.Treasury>=0 &&
                    n.Seat.Log.LastOrDefault(l=>l.Decision!=null)?.Decision is {} d &&
                    d.Government==number && d.IsValid() && d.Fee==choice.Gold &&
                    Math.Abs(d.NetGold-(n.Treasury-cash))<.0001,id+" failed settlement. "+issue);
                var state=State(n);
                if(state!=before)outcomes.Add(state);
                foreach(var name in n.Seat.Accounts.Keys.Union(initial.Seat.Accounts.Keys))
                    if(initial.Seat.Read(name)!=n.Seat.Read(name))accounts.Add(name);
                var saved=Simulation.Load(rules,fork.Save());
                var after=saved.State.Nations[0];
                Check(state==State(after) && after.Treasury==n.Treasury &&
                    n.Seat.Log.SequenceEqual(after.Seat.Log) && saved.DecideSeat(0,choice.Id)!=null &&
                    after.Treasury==n.Treasury && State(after)==state,id+" changed or ran twice across reload.");
                executed.Add(choice.Id);
            }
            Check(outcomes.Count>0 && executed.Count>0 && executed.Count+blocked==board.Choices.Count,$"No usable opening for {number}.");
            Console.WriteLine($"{number},{Csv(rule.Name)},{board.Choices.Count},{blocked},{executed.Count},{outcomes.Count},{executed.Count},{Csv(string.Join(" ",executed))},{Csv(string.Join(" ",accounts))}");
        }
    }

    public static void Run(Balance rules,bool coverage)
    {
        var catalogue=rules.Nations.Governments.OrderBy(g=>g.Value.CatalogueNumber).ToArray();
        var measured=new Dictionary<int,(string Title,int Choices,string Badge)>();
        var sets=new Dictionary<int,HashSet<string>>();
        Simulation Start(int id,bool food=false)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=catalogue.Single(g=>g.Value.CatalogueNumber==id).Key,Traits=[]};
            var game=Simulation.New(rules,42,profiles,new WorldSettings(Food:food?new FoodSettings():null));
            game.State.Nations[0].SetTreasury(500);
            return game;
        }
        Check(catalogue.Length==765 && catalogue.Select(p=>p.Value.CatalogueNumber).SequenceEqual(Enumerable.Range(1,765)),"Catalogue holes");
        var titles=new HashSet<string>();
        var actions=new HashSet<string>();
        int checkedActions=0;
        foreach(var (_,rule) in catalogue.Where(g=>Simulation.HasSeatMechanics(g.Value.CatalogueNumber)))
        {
            int id=rule.CatalogueNumber;
            var sim=Start(id,id==441);
            var board=sim.SeatOptions(0);
            Check(board.Achievement!=null && titles.Add(board.Title),$"Incomplete board {id}");
            Check(board.Choices.Select(a=>a.Id).Distinct().Count()==board.Choices.Count && actions.Add(string.Join(",",board.Choices.Select(a=>a.Id))),$"Duplicate choice set {id}");
            var current=sim.State.Nations[0];
            var ledger=current.Seat.Accounts.ToArray();
            var acts=current.Seat.Acted;
            Check(sim.DecideSeat(0,"__unknown__")!=null,$"Unknown decision accepted {id}");
            var preview=sim.SeatOptions(0);
            Check(preview.Briefing==board.Briefing && preview.Choices.Select(a=>(a.Id,a.Gold,a.Problem,a.Priority))
                .SequenceEqual(board.Choices.Select(a=>(a.Id,a.Gold,a.Problem,a.Priority))),$"Unstable preview {id}");
            if(board.Choices.FirstOrDefault(a=>a.Problem==null && a.Gold>0) is {} paid)
            {
                current.SetTreasury(0);
                Check(sim.DecideSeat(0,paid.Id)!=null && current.Treasury==0,$"Unfunded decision accepted {id}");
                current.SetTreasury(500);
            }
            Check(acts==current.Seat.Acted && current.Treasury==500 && ledger.SequenceEqual(current.Seat.Accounts),$"Rejected order mutated state {id}");
            var pick=board.Choices.Where(x=>x.Problem==null).MaxBy(a=>a.Priority);
            if(coverage)
            {
                var cards=sim.NationalBulletins();
                Check(cards.Any(i=>i.Group==BulletinGroup.Decisions && i.Route==BulletinRoute.Government &&
                    i.Title==board.Title),$"Opening decision notification missing for {id}");
                Check(pick!=null && sim.QueueDecision(0,pick.Id)==null && sim.NationalBulletins().Any(i=>i.Route==BulletinRoute.Tasks),
                    $"Queue notification missing for {id}");
                var review=Simulation.Load(rules,sim.Save());
                Check(review.State.Nations[0].Seat.Orders?.Queue.Single()==current.Seat.Orders?.Queue.Single() &&
                    !review.State.Nations[0].Seat.Orders!.Queue[0].Approved,$"Changed approval or task terms {id}");
            }
            if(id==518) Check(board.Choices.All(x=>!x.Id.StartsWith("divide-")),"Uncrewed prize charter");
            Check(pick!=null && sim.DecideSeat(0,pick.Id)==null,$"No opening play {id}");
            var n=sim.State.Nations[0];double funds=n.Treasury;
            if(coverage)
                Check(n.Seat.Orders!.Queue.Count==0 && !sim.NationalBulletins().Any(i=>i.Group==BulletinGroup.Decisions &&
                    i.Route==BulletinRoute.Government),$"Completed task still offered {id}");
            Check(sim.SeatOptions(0).Choices.Count>=3,$"Three actions not accessible after opening {id}");
            Check(sim.DecideSeat(0,pick!.Id)!=null && funds==n.Treasury,$"Double charge {id}");
            var copy=Simulation.Load(rules,sim.Save());
            Check(n.Ministry.Current?.Register is {Handover:not null} recorded &&
                recorded==copy.State.Nations[0].Ministry.Current?.Register,$"Accession record changed {id}");
            Check(copy.State.Nations[0].Seat.Accounts.SequenceEqual(n.Seat.Accounts) &&
                copy.State.Nations[0].Seat.Log.SequenceEqual(n.Seat.Log) && copy.SeatOptions(0).Briefing==sim.SeatOptions(0).Briefing,$"Lost action {id}");
            copy.State.Nations[0].Seat.DelegateActions=true;
            int max=(int)(rules.TickRate*rules.SecondsPerDay*3)+5;
            for(int i=0;i<max;i++)copy.Advance();
            Check(copy.State.Nations[0].Seat.Polls.Count==3,$"Review cadence {id}");
            measured.Add(id,(board.Title,sim.SeatOptions(0).Choices.Count,board.Achievement!));
            sets.Add(id,sim.SeatOptions(0).Choices.Select(o=>o.Name.Split(" · ")[0]).ToHashSet());
            checkedActions++;
        }
        if(coverage)
        {
            static string Quote(string name)=>"\""+name.Replace("\"","\"\"")+"\"";
            Console.WriteLine("Number,Government,Category,Exclusive,Institution,Opening,AfterOpeningChoices,SaveReload,ThreeReviews,Achievement,BuildingPlan,SimilarActions,DecisionAlert,TaskReload,Complete");
            foreach(var (_,r) in catalogue)
            {
                int number=r.CatalogueNumber;
                bool ok=measured.TryGetValue(number,out var result);
                string matches=ok?string.Join(" ",sets.Where(other=>other.Key!=number &&
                    other.Value.Intersect(sets[number]).Count()*2>=Math.Min(other.Value.Count,sets[number].Count)).Select(p=>p.Key)):"";
                Console.WriteLine($"{number},{Quote(r.Name)},{Quote(r.Category)},{r.SignatureTraits.Length},{Quote(result.Title??"")},{ok},{result.Choices},{ok},{ok},{Quote(result.Badge??"")},{SeatFacilities.All.ContainsKey(number)},{Quote(matches)},{ok},{ok},False");
            }
            return;
        }
        // Run the executive decisions on separate days, including a reload
        // between terms. A usable founding option alone cannot test these.
        static void Tomorrow(Simulation sim)
        {
            int today=sim.Day;
            while(sim.State.Nations[0].Seat.Reviewed<=today)sim.Advance();
        }
        SeatState Exercise(int number,params string[] steps)
        {
            var sim=Start(number);
            foreach(var action in steps)
            {
                string? issue=sim.DecideSeat(0,action);
                Check(issue==null,$"Institution {number} {action} · {issue}");
                sim=Simulation.Load(rules,sim.Save());
                Tomorrow(sim);
            }
            return sim.State.Nations[0].Seat;
        }
        Check(Exercise(56,"registry","route").Read("processed")>=4,"Registry failed to route claims");
        Check(Exercise(57,"staff","mediate","joint").Read("plans")==1,"Joint staff");
        Check(Exercise(58,"oath").Read("oath")==1,"Register failed to open");
        Check(Exercise(59,"seal","seal","directive").Read("expedite")==3,"Directive duration");
        Check(Exercise(60,"caucus","congress").Read("programme")==1,"Congress platform");
        Check(Exercise(61,"prepare","works","surrender").Read("releases")==1,"Emergency surrender");
        Check(Exercise(62,"recruit","oversight","patrol").Read("inspectors")==0,"Inspector assignment");
        var courier=Start(63);
        var destination=courier.State.Settlements.Values.First(t=>t.Nation==0 && t.Capital);
        Check(courier.DecideSeat(0,"send"+destination.Id)==null,"Cannot instruct the capital");
        var posted=Simulation.Load(rules,courier.Save());
        var dispatch=posted.State.Nations[0].Seat;
        Check(dispatch.Read("destination")==destination.Id && dispatch.Read("arrival")>posted.Day,"Lost route");
        Tomorrow(posted);
        Check(dispatch.Read("delivered")==1 && dispatch.Read("arrival")==0,"Missing courier");
        Tomorrow(posted);
        Check(dispatch.Read("delivered")==1,"Repeated courier");
        Check(Exercise(64,"plan2","symposium","release").Read("plan")==0,"Unreleased construction mandate");
        Check(Exercise(65,"appoint","appoint","delegate-0","delegate-1","session").Read("joint")==1,"Six executive votes");
        var city=Start(736);
        Check(!city.MayFoundTown(0) && city.LandingProblem(0,-1,default)?.Contains("One City")==true,"One City landing");
        var king=catalogue.First().Key;
        int citizens=city.State.Citizens.Count,buildings=city.State.Buildings.Count;
        Check(city.AdoptCharter(0,king)==null && !city.MayFoundTown(0) &&
            city.State.Citizens.Count==citizens && city.State.Buildings.Count==buildings &&
            city.State.Nations[0].Treasury==500-Simulation.TransitionGold,"Transition preserved city and assets");
        SeatRestaurantChecks.Run(rules);
        var restaurant=Start(441,true);
        var venue=restaurant.State.Nations[0];
        Check(restaurant.DecideSeat(0,"chef")==null,"Recruit chef");
        venue.Seat.Acted=0;
        int site=restaurant.FoodStoreNear(0,venue.Capital);
        float available=restaurant.FoodStock(0,site,FoodKind.Nuts);
        Check(restaurant.DecideSeat(0,"menu1")==null && Math.Abs(restaurant.FoodStock(0,site,FoodKind.Nuts)-available+1)<.001,"Ingredients not consumed exactly once");
        var law=Start(1);
        var nation=law.State.Nations[0];
        nation.Ministry.Approval=100;
        nation.Seat.Trust=100;
        int statutes=0;
        foreach(var (id,act) in SeatLaw.Book)
        {
            nation.Seat.Census.Members[(int)act.Supporter]=10000;
            nation.Seat.Legislated=nation.Seat.Reformed=0;
            nation.SetTreasury(500);
            var before=law.Policy(0).Adjustment(act.Gain);
            Check(law.RatifyAct(0,id,false)==null && nation.Seat.Statutes.ContainsKey(id) &&
                Math.Abs(law.Policy(0).Adjustment(act.Gain)-before-act.Benefit)<.001,$"Adoption {id}");
            nation.Seat.Census.Members[(int)act.Supporter]=0;
            nation.Seat.Census.Members[(int)act.Opponent]=10000;
            nation.Seat.Legislated=nation.Seat.Reformed=0;
            Check(law.RatifyAct(0,id,true)==null && !nation.Seat.Statutes.ContainsKey(id) &&
                Math.Abs(law.Policy(0).Adjustment(act.Gain)-before)<.001,$"Repeal {id}");
            nation.Seat.Census.Members[(int)act.Opponent]=0;
            nation.Seat.Trust=100;Array.Clear(nation.Seat.Relations);
            statutes++;
        }
        var voters=Start(30);
        Check(voters.DecideSeat(0,"issue1")==null,"Schedule the first referendum");
        var pending=Simulation.Load(rules,voters.Save());
        while(voters.State.Nations[0].Seat.Reviewed<4){voters.Advance();pending.Advance();}
        var referendum=voters.State.Nations[0].Seat;
        Check(referendum.Read("issue")==0 && referendum.Read("passed")+referendum.Read("rejected")==1 &&
            pending.State.Nations[0].Seat.Log.SequenceEqual(referendum.Log),"Referendum replay");
        var demands=Start(29);
        var people=demands.State.Nations[0];
        while(demands.Day<2)demands.Advance();
        people.MealCoverage=.5f;
        while(people.Seat.Reviewed<2)demands.Advance();
        Check(people.Seat.Factions.Count>0 && demands.Proposals(0).Any(),"Food crisis did not organise labour");
        var archive=CampaignSnapshot.CaptureForWrite(demands.State);
        var party=people.Seat.Factions.First().Value;
        party.Elections.Add(22);
        Check(!archive.Value.Nations[0].Seat.Factions.First().Value.Elections.Contains(22),"Shared party history in detached snapshot");
        var settlement=Start(1);
        var country=settlement.State.Nations[0];
        country.Ministry.Approval=country.Seat.Trust=100;
        Check(settlement.RatifyAct(0,121,false)==null && settlement.Policy(0).Government.Succession==SuccessionMode.PopularVote,"Electoral reform");
        var restored=Simulation.Load(rules,settlement.Save());
        Check(restored.Policy(0).Government.Succession==SuccessionMode.PopularVote &&
            restored.State.Nations[0].Leader!.NextDay>restored.Day,"Lost constitutional succession");
        var old=Start(1);
        old.State.Version=30;
        old.State.Nations[0].Seat=null!;
        var migrated=Simulation.Load(rules,old.Save());
        Check(migrated.State.Nations[0].Seat.Number==1 && migrated.State.Nations[0].Leader==old.State.Nations[0].Leader,"Legacy migration");
        migrated.State.Nations[0].Seat.Trust=101;
        try { Simulation.Load(rules,migrated.Save()); throw new InvalidOperationException("Accepted invalid trust"); }
        catch(InvalidDataException){}
        Console.WriteLine($"{checkedActions} institution openings, save round trips and three daily reviews each. {statutes} enactments/repeals. One City, restaurant, transition, migration and invalid saves checked.");
    }
}
