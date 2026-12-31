namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static readonly string[] ProblemStyles = ["Slab", "Vertical", "Overhang", "Roof", "Technical", "Coordination"];
    private static readonly string[] HoldStyles = ["Crimps", "Pinches", "Slopers", "Pockets", "Volumes", "Footwork"];
    private static readonly string[] FontGrades = ["4", "5", "5+", "6A", "6B", "6C", "7A", "7A+", "7B", "7C", "7C+", "8A", "8A+"];
    private static readonly string[] CircuitRoles = ["Vanguard", "Anchor", "Caller", "Substitute", "Academy"];
    private static readonly string[] CircuitPlans = ["Early pressure", "Defensive development", "Objective control",
        "Late scaling", "Balanced play", "Individual gambles", "Coordination", "Adaptation"];
    private static readonly string[] CircuitEras = ["Open circuit", "Tribal games", "Seasonal games", "Local contests",
        "Professional games", "Arena games", "Regional league", "Sponsored circuit", "International tours",
        "Professional clubs", "Broadcast matches", "National league", "Global entertainment", "Digital league",
        "Assisted tactics", "Interplanetary league", "Virtual worlds"];

    private Citizen? Competitor(Nation n, int id) => id is > 0 and <= 1000000 &&
        State.Citizens.TryGetValue(id, out var c) && CanServe(c, n.Id) && c.Embarked == 0 ? c : null;

    // Founders are adjacent in the citizen table. Later recruitment draws from
    // the daily census and a bounded rotating sample, never a world-wide scan.
    private List<Citizen> Trials(Nation n)
    {
        var pool = new List<Citizen>(10);
        void Include(int id)
        {
            if (pool.Count < 10 && Competitor(n, id) is { } c && !pool.Contains(c)) pool.Add(c);
        }
        int captain = n.Leader?.Citizen ?? 0;
        Include(captain);
        foreach (int speaker in n.Seat.Census.Speaker) Include(speaker);
        int count = State.Citizens.Count;
        if (count == 0) return pool;
        int first = Math.Max(0, State.Citizens.IndexOfKey(captain) - 8);
        for (int i = 0; i < Math.Min(24, count) && pool.Count < 10; i++)
            Include(State.Citizens.Keys[(first + i) % count]);
        int start = RandomInt(Day + n.Id * 409, count);
        for (int i = 0; i < Math.Min(16, count) && pool.Count < 10; i++)
            Include(State.Citizens.Keys[(start + i) % count]);
        return pool;
    }

    private void Competition(Nation n, SeatBoard board)
    {
        if (n.Seat.Number == 363) Climbing(n, board);
        else Circuit(n, board);
    }

    private void CompetitionDay(Nation n)
    {
        var s = n.Seat;
        ReviewClubRounds(n);
        int slots = s.Number == 363 ? 3 : 5;
        for (int i = 0; i < slots; i++)
        {
            int id = s.Read("player" + i);
            if (id == 0) continue;
            if (Competitor(n, id) == null || s.Number == 381 && Day > s.Read("ends" + i))
            {
                if(s.Number==381)PreserveClubCareer(s,i,id);
                if(s.Number==363 && s.Read("projectOwner")==id)
                {s.Set("projectOwner",0);s.Set("projectGain",0);}
                s.Set("player" + i, 0);
                Minute(n, "Roster vacancy", $"Member #{id} is unavailable or their agreement ended. Recruit a replacement.");
                continue;
            }
            s.Set("load" + i, Math.Max(0, s.Read("load" + i) - (s.Number == 363 ? 9 : 7)));
            if (s.Number == 381 && i == 4 && Day % 3 == 0)
                s.Set("skill4", Math.Min(20, s.Read("skill4") + 1));
        }
        if (s.Number == 381) { CircuitDay(n); return; }
        if (s.Read("wall") == 0) return;
        if (Day - s.Read("set") > 6 && s.Read("members") > 0) s.Add("members", -1);
        int dues = Math.Min(5, s.Read("members") / 3);
        if (dues > 0)
        {
            n.Store(Resource.Gold, dues, float.MaxValue);
            s.Add("dues", dues);
        }
    }

    private static void SignAthlete(SeatState s, int slot, int citizen, int expiry)
    {
        s.Set("player" + slot, citizen);
        s.Set("ends" + slot, expiry);
        foreach (string field in new[] { "skill", "games", "wins", "form", "load", "tries", "best", "injury" })
            s.Set(field + slot, 0);
    }

    private void CircuitDay(Nation n)
    {
        var s = n.Seat;
        if (s.Read("sponsor") == Day)
        {
            bool met = s.Read("wins") >= s.Read("target");
            int payment=s.Read("community")==1?12:16;
            s.Set("lastPayment",met?payment:0);s.Set("lastContract",Day);s.Set("community",0);
            if (met)
            {
                n.Store(Resource.Gold, payment, float.MaxValue);
                s.Add("income", payment);
                s.Add("sponsorsKept",1);
            }
            else s.Add("missedDeals",1);
            Minute(n, "Sponsor review", met ? $"Win target met. Paid {payment} gold." : "Sponsor left after missed target.", met ? 3 : -4);
            s.Set("sponsor", 0);
        }
        if ((Day-s.Founded) % 14 == 0)
        {
            bool champion = s.Read("seasonWins") >= 3;
            if (champion) s.Add("titles", 1);
            Minute(n, "Season review", $"{s.Read("seasonWins")} league wins. " +
                (champion ? "National champions." : "A new season opens."), champion ? 4 : -1);
            s.Set("seasonWins", 0);
        }
        if (Day-s.Read("fixture",s.Founded) > 4) s.Set("fans", Math.Max(0,s.Read("fans",40)-3));
    }

    private void Circuit(Nation n, SeatBoard board)
    {
        var s = n.Seat;
        var pool = Trials(n);
        var team = new Citizen?[5];
        for (int i=0; i<team.Length; i++) team[i] = Competitor(n,s.Read("player"+i));
        var prospects = pool.Where(c => !team.Contains(c)).ToArray();
        int empty = Array.FindIndex(team, c => c == null);
        int start = s.Founded;
        int fans = s.Read("fans",40);
        int era=HasAges?ScienceGrade(n):2;
        bool lean=n.Treasury<s.Reserve+12 || n.MissedPay is {Count:>0} || n.MealCoverage<.95f ||
            n.Computer && n.Treasury<RoutineReserve(n)+12;
        bool sponsored=s.Read("sponsor")>=Day;
        bool pooled=sponsored&&s.Read("community")==1;
        bool final=s.Read("circuitRound")==1;
        int season = 1+(Day-start)/14;
        int plan = Math.Clamp(s.Read("plan",4),0,7);
        var text = new System.Text.StringBuilder();
        text.AppendLine($"{n.Name} · General manager {n.Leader?.Name ?? "vacant"}");
        text.AppendLine($"Season {season} · {s.Read("seasonWins")}/3 wins for title · {s.Read("titles")} titles · {fans} fan support");
        text.AppendLine($"Record {s.Read("wins")}–{s.Read("losses")} · {s.Read("income")} gold earned / {s.Read("fees")} fees · {CircuitPlans[plan]}");
        board.Badge("Cross-border champions",s.Read("international")>0 && s.Read("titles")>0);
        if (fans < 20) board.Warn("Fan confidence has collapsed. Hold an exhibition or play a league game.");
        if (empty >= 0)
        {
            if (prospects.Length == 0) text.AppendLine("No eligible trialists today. Recruit locally when another adult becomes available.");
            int roleStat=empty==1?4:empty==2?3:0;
            var shortlist=prospects.OrderByDescending(c=>Talent(c,roleStat)+(int)c.Happiness/8-(int)c.Fatigue/6).Take(3).ToArray();
            foreach (var prospect in shortlist)
                board.Offer("sign-"+prospect.Id,"Sign "+prospect.Name,$"{CircuitRoles[empty]} · {Disposition(prospect).Name} · {Talent(prospect,roleStat)} role skill · 18-day contract.",
                    2,null,empty<3 ? 98 : lean?0:58,() =>
                    {
                        RegisterRelay(s,empty,prospect.Id,Day+18);
                        s.Add("fees",Policy(n.Id).ActionGold("sign-"+prospect.Id,2));
                        return $"{prospect.Name} signed through day {Day+18}.";
                    });
        }
        if(empty is >=0 and <3)
        {
            var trial=prospects.Where(ScienceWilling).OrderByDescending(c=>Talent(c,empty==1?4:empty==2?3:0)).FirstOrDefault();
            if(trial!=null)
                board.Offer("trial-"+trial.Id,"Offer a community trial to "+trial.PersonalName,
                    $"Register a willing {CircuitRoles[empty]} for ten days. Lose five cohesion and begin with twelve exertion. No signing fee.",0,null,
                    lean?99:0,()=>{
                        RegisterRelay(s,empty,trial.Id,Day+10);s.Set("cohesion",Math.Max(0,s.Read("cohesion",40)-5));
                        s.Set("load"+empty,12);s.Add("trials",1);return trial.PersonalName+" accepted a ten-day trial.";
                    });
        }
        int Talent(Citizen c,int stat) => 35+RandomInt(c.Id*883 + stat*31,36) + Math.Min(6,(int)c.Experience/4);
        int chemistry = s.Read("cohesion",40), prep = s.Read("prep");
        var coach = Competitor(n,s.Read("coach"));
        var analyst = Competitor(n,s.Read("analyst"));
        int boost = (coach != null ? 3 : 0) + (analyst != null ? 2 : 0);
        int visitor=final?s.Read("opponent"):CircuitVisitor(n,season+s.Read("tournaments"));
        var rival = visitor>0&&visitor<=State.Nations.Count?State.Nations[visitor-1]:null;
        int rivalPlan = RandomInt((rival?.Id ?? 17) * 173 + season,8);
        int domestic = 48 + RandomInt(Day*13+n.Id,12);
        int foreign = (final?66:60) + RandomInt((rival?.Id ?? 17)*101 + season,9) +
            (rival?.Seat.Number == 381 ? Math.Min(8,rival.Seat.Read("titles")) : 0);
        text.AppendLine($"Coach {coach?.Name ?? "vacant"} · Analyst {analyst?.Name ?? "vacant"} · Cohesion {chemistry}/100 · Preparation {prep}/12");
        text.AppendLine($"Beacon Relay · Reach three beacons first. Rival style · {(analyst != null || prep > 2 ? CircuitPlans[rivalPlan] : "Scrim to scout")}");
        text.AppendLine("Skills in order · Mechanics, decisions, teamwork, communication, consistency, adaptability");
        int rating = 0, fatigue = 0, starters = 0;
        text.AppendLine($"Tournament finals won {s.Read("finals")} · entries {s.Read("tournaments")} · forfeits {s.Read("forfeits")}.");
        if(final)text.AppendLine($"Final against {rival?.Name??"Visiting club"} through {new CampaignDate(s.Read("tournamentDue"))}.");
        text.AppendLine($"Sponsor reviews · {s.Read("sponsorsKept")} satisfied, {s.Read("missedDeals")} missed.");
        for (int i = 0; i < team.Length; i++)
        {
            int slot = i;
            if (team[i] is not { } player) continue;
            int skill = s.Read("skill"+i), load = s.Read("load"+i) + (int)player.Fatigue / 3;
            int form = s.Read("form"+i), end = s.Read("ends"+i);
            int m = Talent(player,0), d = Talent(player,1), t = Talent(player,2);
            int voice = Talent(player,3), steady = Talent(player,4), adapt = Talent(player,5);
            int strategic = plan switch
            {
                0 => m, 1 => steady, 2 => d, 3 => (d+steady)/2, 4 => (m+d+t)/3,
                5 => Math.Max(m,adapt), 6 => (t+voice)/2, _ => adapt
            };
            int role = slot switch { 0 => m, 1 => steady, _ => voice };
            int value = (2*strategic+role+d+t+adapt)/6 + skill + form - load/4 +
                (int)(player.Happiness-60)/12 - (int)player.Hunger/5;
            if (i < 3) { rating += value; fatigue += load; starters++; }
            text.AppendLine($"{CircuitRoles[i]} · {player.Name} ({Disposition(player).Name}) · {m}/{d}/{t}/{voice}/{steady}/{adapt} · Skill +{skill}");
            text.AppendLine($"Form {form:+0;-0;0} · Fatigue {load} · Record {s.Read("wins"+i)}/{s.Read("games"+i)} wins · Contract to day {end}");
            if (end-Day <= 6) board.Offer("renew-"+i,"Renew "+player.Name,"Extend this player's contract by 18 days.",3,null,i<3?92:lean?0:65,() =>
            {
                s.Add("ends"+slot,18);
                s.Add("fees",Policy(n.Id).ActionGold("renew-"+slot,3));
                return $"{player.Name} signed an extension.";
            });
            if (slot >= 3)
            {
                int weakest = Enumerable.Range(0,3).MinBy(j => team[j] == null ? -1000 :
                    s.Read("skill"+j)+s.Read("form"+j)-s.Read("load"+j)/4);
                board.Offer("promote-"+slot, "Start "+player.Name, $"Swap with {CircuitRoles[weakest]}. Preserve individual career and contract. Lose 5 cohesion.",
                    0,null,team[weakest]==null?103:s.Read("load"+weakest)>60 && load<20 ? 83 : 0,() =>
                    {
                        foreach(string field in new[] {"player","ends","skill","games","wins","form","load"})
                        {
                            int saved = s.Read(field+slot);
                            s.Set(field+slot,s.Read(field+weakest));
                            s.Set(field+weakest,saved);
                        }
                        s.Set("cohesion",Math.Max(0,chemistry-5));
                        return $"{player.Name} entered the first team.";
                    });
            }
        }
        string? incomplete = starters < 3 ? "Sign three starters first." : null;
        int loadMean = fatigue / Math.Max(1,starters);
        rating = rating / Math.Max(1,starters) + (chemistry-40)/6 + prep + boost +
            (plan == (rivalPlan+1)%8 ? 6 : plan == rivalPlan ? -3 : 0);
        text.AppendLine($"Match rating {rating} · League rival {domestic} · {rival?.Name ?? "Visiting club"} {foreign} · {s.Read("international")} international wins");
        if(s.Read("fixture")>0)
            text.AppendLine($"Last match · {new CampaignDate(s.Read("fixture"))} · {s.Read("scored")}–{s.Read("opposed")} · Reviews {s.Read("reviews")}");
        int loss=s.Read("opposed")-s.Read("scored");
        board.Offer("review","Review the match with the academy",
            "A starter explains the latest match to a substitute or academy player. Gain four preparation after a loss or two after a win, three reserve skill and ten reserve fatigue. One review per match.",1,
            incomplete??(s.Read("fixture")<=s.Read("studied")?"Complete a fresh fixture first.":
                team[4]==null && team[3]==null?"Sign a reserve or academy player.":null),
            !lean && loss>0 && prep<8?76:0,()=>{
                int pupil=team[4]!=null?4:3;
                s.Set("studied",s.Read("fixture"));s.Add("reviews",1);s.Set("prep",Math.Min(12,prep+(loss>0?4:2)));
                s.Set("skill"+pupil,Math.Min(20,s.Read("skill"+pupil)+3));s.Set("load"+pupil,Math.Min(100,s.Read("load"+pupil)+10));
                s.Add("fees",Policy(n.Id).ActionGold("review",1));
                return $"{team[pupil]!.PersonalName} reviewed the last match with {team[2]!.PersonalName}.";
            });
        text.AppendLine($"Scrims {s.Read("practiceWins")}/{s.Read("scrims")} won · Academy gains one skill every third day.");

        if (sponsored) text.AppendLine($"{(pooled?"Community":"Performance")} contract · {Math.Max(0,s.Read("target")-s.Read("wins"))} more wins before day {s.Read("sponsor")} for {(pooled?12:16)} gold.");
        foreach (bool head in new[] { true, false })
        {
            var staff = pool.FirstOrDefault(c => c != coach && c != analyst);
            if (staff == null || (head ? coach : analyst) != null) continue;
            board.Offer(head ? "coach" : "analyst",head ? "Appoint head coach" : "Hire analyst",
                $"{staff.Name} · " + (head ? "+3 match rating. Double training progress." : "+2 rating. Reveal opposing style."),4,null,lean?0:head ? 76 : 57,() =>
                {
                    s.Set(head ? "coach" : "analyst",staff.Id);
                    s.Add("fees",Policy(n.Id).ActionGold(head ? "coach" : "analyst",4));
                    return $"{staff.Name} joins the staff.";
                });
        }
        board.Offer("sponsor","Sign a sponsor","Earn 6 now. Two match wins within nine days pay 16 more. Failure costs four trust.",
            0,sponsored ? "Already contracted." : fans < 25 ? "Requires 25 fan support." : incomplete,lean?0:78,() =>
            {
                s.Set("sponsor",Day+9);s.Set("community",0);
                s.Set("target",s.Read("wins")+2);
                s.Add("income",6);
                n.Store(Resource.Gold,6,float.MaxValue);
                return "Signed a nine-day performance agreement.";
            });
        board.Offer("community","Share prize receipts",
            "Two victories in nine days pay twelve gold. Entry fees waived. No advance. League wins pay three gold and finals pay six. Miss the target and lose four trust.",0,
            sponsored?"Already contracted.":fans<25?"Requires 25 fan support.":incomplete,lean?97:0,()=>{
                s.Set("sponsor",Day+9);s.Set("target",s.Read("wins")+2);s.Set("community",1);
                return "The community will cover entry in exchange for a share of prizes.";
            });
        board.Offer("exhibition","Open exhibition","Gain 12 fan support and recover 30 fatigue. Gate receipts yield two gold.",0,
            Day-s.Read("open",-10)<3 ? "Wait three days between open exhibitions." : null,
            fans<25 || loadMean>44 || (lean&&!sponsored&&empty>=0&&prospects.Length==0) ? 99 : 5,() =>
            {
                s.Set("open",Day);
                s.Set("fans",Math.Min(100,fans+12));
                for(int j=0;j<5;j++)s.Set("load"+j,Math.Max(0,s.Read("load"+j)-30));
                s.Add("income",2);
                n.Store(Resource.Gold,2,float.MaxValue);
                return "The club opened its practice floor to local supporters.";
            });
        board.Offer("training","Schedule team practice","Improve individual skills, gain 4 cohesion and 12 fatigue. A coach doubles skill gains.",
            1,incomplete,!lean&&!final&&loadMean<32 && s.Read("skill0")<7 ? 62 : 0,() =>
            {
                for(int j=0;j<5;j++) if(team[j]!=null)
                {
                    s.Set("skill"+j,Math.Min(20,s.Read("skill"+j)+(coach == null ? 1 : 2)));
                    s.Set("load"+j,Math.Min(100,s.Read("load"+j)+12));
                }
                s.Set("cohesion",Math.Min(100,chemistry+4));
                s.Add("fees",Policy(n.Id).ActionGold("training",1));
                return "Role practice completed.";
            });
        board.Offer("scrim","Scrimmage","Scout the rival, gain preparation, 5 cohesion and 18 fatigue. Losses reveal more weaknesses.",
            0,incomplete,loadMean<42 && (prep<3 || prep<7&&rating<domestic+3)?70:0,() =>
            {
                int rivalScore=domestic+RandomInt(Day+713,12);
                bool won=rating>=rivalScore;
                SeatClubRecord.Result(s,Day,SeatClubRecord.Stage.Scrim,0,rating,rivalScore);
                s.Add("scrims",1);
                if(won)s.Add("practiceWins",1);
                s.Set("prep",Math.Min(12,prep+(won?4:7)));
                s.Set("cohesion",Math.Min(100,chemistry+5));
                for(int j=0;j<3;j++)s.Set("load"+j,Math.Min(100,s.Read("load"+j)+18));
                return $"Scrim {rating}–{rivalScore}. Rival uses {CircuitPlans[rivalPlan]}. Counter with {CircuitPlans[(rivalPlan+1)%8]}.";
            });
        foreach (bool world in new[] { false, true })
        {
            int opposition = world ? foreign : domestic, cost = pooled ? 0 : world ? final?3:2 : 1;
            int reward=world ? final?pooled?6:15:0 : pooled?3:5;
            string against=world?rival?.Name??"Visiting club":"Local circuit";
            int priority=world?(final?loadMean>44?40:88:rating>=opposition-2&&s.Read("seasonWins")>=3?73:0):
                s.Read("seasonWins")<3&&rating>=domestic+4&&loadMean<=35?72:60;
            board.Offer(world ? "international" : "league",world ? final?"Play international final":"Enter international qualifier" : "Play league match",
                $"{against} · Rating {opposition}. {(world&&!final?$"Win a place in the final for {5+era} days.":$"Victory pays {reward} gold.")} Each start adds 22 fatigue.",
                cost,incomplete ?? (world && s.Read("wins") < 2 ? "Earn two match wins first." : null),
                priority,() =>
                {
                    int spread=plan==5 ? 21 : plan==1 ? 5 : 10;
                    int score=rating+RandomInt(Day*733+n.Id,spread*2+1)-spread;
                    score=Math.Max(0,score);
                    bool won=score>=opposition;
                    SeatClubRecord.Result(s,Day,world?final?SeatClubRecord.Stage.Final:SeatClubRecord.Stage.International:SeatClubRecord.Stage.League,world?visitor:0,score,opposition);
                    if(world)
                    {
                        if(final)
                        {
                            CloseCircuitRound(s);
                            if(won)s.Add("finals",1);
                        }
                        else
                        {
                            s.Add("tournaments",1);
                            if(won){s.Set("opponent",visitor);s.Set("tournamentDue",Day+5+era);s.Set("circuitRound",1);}
                        }
                    }
                    s.Set("fixture",Day);s.Set("scored",Math.Max(0,score));s.Set("opposed",opposition);
                    s.Set("prep",0);
                    s.Add("fees",Policy(n.Id).ActionGold(world ? "international" : "league",cost));
                    s.Add(won ? "wins" : "losses",1);
                    s.Set("fans",Math.Clamp(fans+(won ? world ? 16 : 8 : -6),0,100));
                    if (won)
                    {
                        // Qualifiers advance the bracket. Only the final pays the tournament prize.
                        s.Add(world ? "international" : "seasonWins",1);
                        s.Add("income",reward);
                        n.Store(Resource.Gold,reward,float.MaxValue);
                        s.Legitimacy=Math.Min(100,s.Legitimacy+(world?5:1));
                    }
                    else s.Set("prep",3);
                    for(int j=0;j<3;j++)
                    {
                        s.Add("games"+j,1);
                        if(won)s.Add("wins"+j,1);
                        s.Set("form"+j,Math.Clamp(s.Read("form"+j)+(won?2:-2),-6,6));
                        s.Set("load"+j,Math.Min(100,s.Read("load"+j)+22));
                    }
                    return $"{(won?"Won":"Lost")} against {against} · {score}–{opposition} using {CircuitPlans[plan]}. " + (won ? world&&!final?"Advanced to the final.":$"Prize {reward} gold.":"Review earned 3 preparation.");
                });
        }
        for(int i=0;i<CircuitPlans.Length;i++)
        {
            int choice=i;
            string focus = i switch { 0 => "Mechanics", 1 => "Consistency · low variance", 2 => "Decisions",
                3 => "Decisions and consistency", 4 => "Mixed skills", 5 => "Mechanics or adaptability · high variance",
                6 => "Teamwork and communication", _ => "Adaptability" };
            board.Offer("plan-"+i,CircuitPlans[i],focus+". Countering the rival adds 6 rating. Mirroring loses 3.",0,
                plan==i ? "Already active." : null, (analyst!=null||prep>2) && choice==(rivalPlan+1)%8 ? 77 : 0,() =>
                {
                    s.Set("plan",choice);
                    return $"First team changed strategy to {CircuitPlans[choice]}.";
                });
        }
        board.Describe("Beacon Relay · Competitive team",text.ToString());
    }

    private static string Grade(int level, bool font) => font ? "Font " + FontGrades[Math.Clamp(level, 0, 12)] : $"V{level}";

    private void Climbing(Nation n, SeatBoard board)
    {
        var s = n.Seat;
        var pool = Trials(n);
        int wall = s.Read("wall"), style = Math.Clamp(s.Read("style"), 0, 5), hold = Math.Clamp(s.Read("hold"), 0, 5);
        int grade = Math.Clamp(s.Read("grade", 1), 0, 12);
        bool font = s.Read("font") == 1;
        var setter = Competitor(n, s.Read("setter"));
        var coach = Competitor(n, s.Read("coach"));
        int members = s.Read("members"), age = Day - s.Read("set");
        string route = $"{ProblemStyles[style]} · {HoldStyles[hold]} · {Grade(grade, font)}";
        var summary = new System.Text.StringBuilder();
        summary.AppendLine($"{n.Name} · Director {n.Leader?.Name ?? "vacant"} · Setter {setter?.Name ?? "vacant"} · Coach {coach?.Name ?? "vacant"}");
        if (wall > 0)
        {
            summary.AppendLine($"Wall {wall} · {route} · {age} days old · {s.Read("tops")} ascents · {s.Read("flashes")} flashes");
            summary.AppendLine($"{members} members · {Math.Min(5,members/3)} gold/day · {s.Read("dues")} earned · {s.Read("cups")} international cups");
            if (age > 6) board.Warn("The wall is stale. Each day costs a member. Set a new problem to recover.");
            else if (members == 0) board.Warn("No members remain. Run an open day or finish a project.");
        }
        else summary.AppendLine("Build a climbing wall. Match holds and angles to resident climbers. Reset after six days to retain members.");
        board.Badge("First ascent abroad", s.Read("cups") > 0 && s.Read("flashes") > 0);
        board.Offer("wall", wall == 0 ? "Build a climbing wall" : "Extend the wall", "Unlock four more grades. The first wall signs up three adult climbers.", 5 + wall * 3,
            wall >= 3 ? "The wall supports all grades." : pool.Count == 0 ? "An adult must supervise." : null,
            wall == 0 ? 100 : grade >= wall * 4 && s.Read("bestGrade",-1)>=grade ? 81 : 0, () =>
            {
                s.Add("wall", 1);
                if (wall == 0)
                {
                    s.Set("setter", pool[0].Id);
                    for (int i = 0; i < Math.Min(3, pool.Count); i++) SignAthlete(s, i, pool[i].Id, 0);
                    s.Set("members", 4);
                    s.Set("set", Day);
                }
                return $"Wall {wall+1} opens through {Grade(4*(wall+1), font)}.";
            });
        bool finals=s.Read("round")==1;
        int visitor=finals?s.Read("qualifier"):CircuitVisitor(n,s.Read("meets"));
        string visiting=ContestRival(visitor,"Visiting club");
        int era=HasAges?ScienceGrade(n):2;
        summary.AppendLine($"Styles completed {System.Numerics.BitOperations.PopCount((uint)s.Read("angleMask"))}/6 · Meets won {s.Read("medals")} · Cup finals missed {s.Read("forfeits")}");
        if(finals)summary.AppendLine($"Final · {visiting} through {new CampaignDate(s.Read("roundDue"))}. Change the route style for a four-point variety bonus.");
        if (wall == 0) { board.Describe("Bouldering gym", summary.ToString()); return; }

        void SetRoute(int angle, int grip, int difficulty)
        {
            s.Set("projectOwner",0);s.Set("projectGain",0);
            s.Set("style", angle);
            s.Set("hold", grip);
            s.Set("grade", difficulty);
            s.Set("set", Day);
            for (int j = 0; j < 3; j++) s.Set("tries" + j, 0);
        }
        string? noSetter = setter == null ? "Appoint a setter first." : null;
        var nextSetter = pool.Count == 0 || (pool.Count == 1 && pool[0] == setter)
            ? null : pool[((setter == null ? -1 : pool.IndexOf(setter)) + 1) % pool.Count];
        board.Offer("setter", "Rotate route setter", $"Next setter · {nextSetter?.Name ?? "vacant"}. Their preferred style earns two members per new route.", 1,
            nextSetter == null ? "A second adult must be available." : null, setter == null ? 99 : 0, () =>
            {
                s.Set("setter", nextSetter!.Id);
                return $"{nextSetter.Name} favours {ProblemStyles[nextSetter.Id % 6]}.";
            });
        for (int angle = 0; angle < ProblemStyles.Length; angle++)
        {
            int a = angle, grip = (hold + a % 5 + 1) % 6;
            bool specialty = setter?.Id % 6 == a;
            board.Offer($"route-{a}", $"Set {ProblemStyles[a]}", $"{HoldStyles[grip]} · Clears attempts. Gain {(specialty ? 2 : 1)} members.", 1, noSetter,
                finals&&a!=style&&style==s.Read("meetStyle")?89:age >= 5 ? specialty ? 97 : 94 : 0, () =>
                {
                    SetRoute(a, grip, grade);
                    s.Set("members", Math.Min(24, members + (specialty ? 2 : 1)));
                    return $"{ProblemStyles[a]} problem reset with {HoldStyles[grip]}.";
                });
        }
        board.Offer("holds", "Change holds", $"Use {HoldStyles[(hold+1)%6]} instead. Clears the project.", 1, noSetter, 0, () =>
        {
            SetRoute(style, (hold+1)%6, grade);
            return "The setter tested a fresh sequence.";
        });
        foreach (int direction in new[] { -1, 1 })
        {
            int next = grade + direction;
            board.Offer(direction < 0 ? "easier" : "harder", direction < 0 ? "Set easier grade" : "Set harder grade",
                "Reset attempts and change the difficulty by one grade.", 0,
                next < 0 ? "Already at the first grade." : next > wall * 4 ? "Extend the wall first." : noSetter,
                direction > 0 && s.Read("bestGrade",-1) >= grade && grade < 6 ? 84 : 0, () =>
                {
                    SetRoute(style, hold, next);
                    return $"Reset to {Grade(next, font)}.";
                });
        }
        board.Offer("scale", "Switch grade display", "Toggle between V-scale and approximate Fontainebleau grades.", 0, null, 0, () =>
        {
            s.Set("font", font ? 0 : 1);
            return Grade(grade, !font);
        });
        var mentor = pool.FirstOrDefault(c => c != setter) ?? pool.FirstOrDefault();
        board.Offer("coach", "Appoint coach", $"{mentor?.Name} · Better recovery and safer attempts.", 4,
            coach != null ? "A coach is already serving." : mentor == null ? "No coach available." : null, 72, () =>
            {
                s.Set("coach", mentor!.Id);
                return $"{mentor.Name} leads injury prevention.";
            });
        board.Offer("clinic", "Rest and open the gym", "Recover 40 fatigue, end injury holds and attract three members.", 0, null,
            members < 3 ? 99 : 20, () =>
            {
                for (int j = 0; j < 3; j++)
                {
                    s.Set("load"+j, Math.Max(0, s.Read("load"+j)-40));
                    s.Set("injury"+j, 0);
                }
                s.Set("members", Math.Min(24, members+3));
                return "Community coaching day completed.";
            });

        int peak = 0;
        for (int i = 0; i < 3; i++)
        {
            int slot = i;
            var c = Competitor(n, s.Read("player" + slot));
            if (c == null)
            {
                var prospect = pool.FirstOrDefault(p => Enumerable.Range(0,3).All(j => s.Read("player"+j) != p.Id));
                if (prospect != null) board.Offer("climber-"+slot, "Enrol " + prospect.Name, "Fill an empty climber place.", 0, null, 90, () =>
                {
                    SignAthlete(s, slot, prospect.Id, 0);
                    return $"{prospect.Name} joined the gym.";
                });
                continue;
            }
            int skill = s.Read("skill"+slot), tries = s.Read("tries"+slot);
            int load = s.Read("load"+slot) + (int)c.Fatigue / 3;
            int Attribute(int index) => 30 + RandomInt(c.Id * 79 + index, 26) + skill +
                (index < 2 && index == c.Id % 2 ? 20 : 0);
            int strength = Attribute(0), technique = Attribute(1), flexibility = Attribute(2), balance = Attribute(3),
                power = Attribute(4), endurance = Attribute(5);
            int angle = style switch { 0 => balance + technique, 1 => technique + endurance, 2 => strength + endurance,
                3 => power + strength, 4 => technique + flexibility, _ => balance + power };
            int grip = hold switch { 0 => strength, 1 => power, 2 => balance, 3 => endurance, 4 => flexibility, _ => technique };
            int score = (angle + grip) / 3 + Math.Min(12, tries * 3) - load / 3 + (coach != null ? 5 : 0);
            int target = 30 + grade * 5;
            bool project=s.Read("projectOwner")==c.Id;
            if(project)score+=s.Read("projectGain");
            bool injured = s.Read("injury"+slot) > Day;
            if (!injured) peak = Math.Max(peak, score);
            summary.AppendLine($"{c.Name} · Strength {strength} · Technique {technique} · Flexibility {flexibility} · Balance {balance} · Power {power} · Endurance {endurance}");
            summary.AppendLine($"Project {tries} attempts · Fatigue {load} · {s.Read("wins"+slot)} tops · {(injured ? "Recovering" : $"Rating {score} vs {target}")}");
            if(project)summary.AppendLine($"Personal project · {c.PersonalName} · +{s.Read("projectGain")} on the next attempt. Route turnover ends the project.");
            board.Offer("project-"+slot,"Rehearse with "+c.PersonalName,
                "After a first try, commit this route to one climber. Spend 2 gold for a six-point boost on their next attempt, or nine with a coach. Rehearsal gives ten fatigue and no ascent or flash.",
                2,injured || tries==0 || load>55?"Need a fit climber with an attempt on this route.":s.Read("projectOwner")>0?"Finish or reset the active project.":null,
                score<target && skill>=28 && tries<4?76:0,()=>{
                    s.Set("projectOwner",c.Id);s.Set("projectGain",coach==null?6:9);
                    s.Set("load"+slot,Math.Min(100,s.Read("load"+slot)+10));return $"{c.PersonalName} rehearsed {route}.";
                });
            board.Offer("attempt-"+slot, "Attempt · " + c.Name, "First try earns a flash. Hard attempts above 55 fatigue risk forced rest.", 0,
                injured ? "Recover or run a clinic." : null, load > 55 ? 5 : 55+Math.Clamp(score-target, -15, 16), () =>
                {
                    bool top = score + RandomInt(Day * 197 + c.Id, 19) - 9 >= target;
                    if(project){s.Set("projectOwner",0);s.Set("projectGain",0);s.Add("personalAttempts",1);}
                    s.Add("games"+slot, 1);
                    s.Add("tries"+slot, 1);
                    s.Set("load"+slot, Math.Min(100, s.Read("load"+slot) + (coach == null ? 25 : 18)));
                    s.Set("skill"+slot, Math.Min(32, skill + (top ? 1 : 2)));
                    if (load > 55 && !top && coach == null) s.Set("injury"+slot, Day+3);
                    if (!top) return $"{c.Name} fell on {route}. Project knowledge improved.";
                    s.Add("wins"+slot,1);
                    s.Add("tops",1);s.Set("angleMask",s.Read("angleMask")|(1<<style));
                    if (tries == 0) s.Add("flashes",1);
                    s.Set("bestGrade",Math.Max(s.Read("bestGrade"),grade));
                    s.Set("members",Math.Min(24,members + (tries == 0 ? 2 : 1)));
                    return $"{c.Name} {(tries == 0 ? "flashed" : "completed")} {route}.";
                });
            board.Offer("train-"+slot, "Coach · " + c.Name, "Add four skill points and clear 20 fatigue.", 2,
                skill >= 32 ? "Skill cap reached." : null, score < target || load > 55 ? 74 : 0, () =>
                {
                    s.Set("skill"+slot, Math.Min(32, skill + 4));
                    s.Set("load"+slot, Math.Max(0,s.Read("load"+slot)-20));
                    return $"{c.Name} practised {ProblemStyles[style]} movement.";
                });
        }
        foreach (bool world in new[] { false, true })
        {
            int difficulty = world ? finals?72:65 : 49;
            int value=peak+(world&&finals&&style!=s.Read("meetStyle")?4:0);
            string opponent=world?visiting:"Local circuit";
            bool qualify=world&&!finals;
            board.Offer(world ? "world-cup" : "meet", world ? finals?"Contest the international final":"Climb in the cup qualifier" : "Host climbing meet",
                $"{opponent} · Best fit rating {value} faces {difficulty} ± 8. {(qualify?$"Qualify for a final within {5+era} days.":$"Win {(world?14:6)} gold.")} Active competitors gain fatigue.", world ? 3 : 2,
                peak == 0 ? "Need a fit climber." : world && (s.Read("medals") < 1 || s.Read("bestGrade") < 4)
                    ? "Win a meet and complete V4 or harder." : null, finals&&world&&value>=difficulty-3?90:value>=difficulty ? world ? s.Read("cups")<3?83:52 : s.Read("medals")==0?73:46 : 0, () =>
                {
                    int rival = difficulty - 8 + RandomInt(Day * 29 + n.Id, 17);
                    bool won = value >= rival;
                    SeatClubRecord.Result(s,Day,world?finals?SeatClubRecord.Stage.ClimbingFinal:SeatClubRecord.Stage.Open:SeatClubRecord.Stage.Meet,
                        world?visitor:0,value,rival);
                    s.Add("meets",1);
                    if(world&&finals){s.Set("round",0);s.Set("qualifier",0);s.Set("roundDue",0);}
                    if(qualify&&won){s.Set("round",1);s.Set("qualifier",visitor);s.Set("roundDue",Day+5+era);s.Set("meetStyle",style);}
                    for (int j = 0; j < 3; j++) if (s.Read("player"+j)>0 && s.Read("injury"+j)<=Day)
                        s.Set("load"+j, Math.Min(100, s.Read("load"+j)+26));
                    if (won)
                    {
                        if(qualify)return $"Qualified · {value} against {opponent} {rival}.";
                        s.Add(world ? "cups" : "medals",1);
                        n.Store(Resource.Gold,world ? 14 : 6,float.MaxValue);
                        s.Legitimacy = Math.Min(100,s.Legitimacy + (world ? 4 : 1));
                    }
                    return $"{(won ? "Gold medal" : "Runner-up")} · {value} against {opponent} {rival}.";
                });
        }
        board.Describe("Bouldering gym", summary.ToString());
    }
}

public sealed partial class NationPolicy
{
    internal static void CompetitionEffects(SeatState s, Action<NationEffect,float> change)
    {
        if (s.Number == 363)
        {
            change(NationEffect.Happiness, Math.Min(4, s.Read("members") / 5));
            change(NationEffect.Recovery, .02f * Math.Min(5, s.Read("medals")));
        }
        else
        {
            change(NationEffect.Trade, Math.Clamp(s.Read("fans",40) - 30, 0, 70) * .002f);
            change(NationEffect.Training, Math.Min(5, s.Read("international")) * .02f);
        }
    }
}
