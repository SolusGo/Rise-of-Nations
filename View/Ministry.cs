using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void PollAccession()
    {
        if (_fieldWork != null || _heldInput.Count != 0) return;
        var n = Sim.State.Nations[0];
        var m = n.Ministry;
        PollForeignTerms(m);
        if (m.Current is not {} term || term.Term == m.Announced) return;
        m.Announced = term.Term;
        // The opening campaign already has a briefing. Its ceremony is
        // available on the leadership page without stacking two modals.
        if (term.Term == 1 && term.Day == 1 || m.Presentation == AccessionDisplay.Silent) return;
        if (m.Presentation == AccessionDisplay.Dispatch)
        {
            _hud?.Log($"{term.Title} · {term.Name} took office. {term.Reason}");
            return;
        }
        bool vote = Simulation.CurrentElection(n) != null;
        if (!(vote ? m.PauseElections : m.PauseSuccession))
        {
            _hud?.Log($"{term.Ceremony}   ·   {term.Title} {term.Name}   ·   {term.Pledge}");
            return;
        }
        MinistryPage(0,ceremony:true);
    }

    private void ShowMinistry() => MinistryPage(0);

    private static void SeatLine(Node parent,string text,Color? colour = null,int size = 15)
    {
        var label = Ui.Text(parent,text,size,colour);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    internal static Control OfficePortrait(Node parent,int id,int size,int? portrait=null,string? accent=null)
    {
        var art = new Control { CustomMinimumSize = new(size,size), MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(art);
        art.Draw += () =>
        {
            float s = size / 100f;
            uint seed = unchecked((uint)(portrait??id)*2654435761u);
            Color skin = new Color("#794635").Lerp(new Color("#f4cca0"),(seed%19)/18f);
            Color hair = new Color("#231c25").Lerp(new Color("#d3ae72"),((seed>>6)%19)/22f);
            Color cloak = portrait.HasValue && accent!=null ? new Color(accent) : Color.FromHsv(((seed>>8)%100)/100f,.54f,.54f);
            void Disc(float x,float y,float r,Color c) => art.DrawCircle(new Vector2(x*s,y*s),r*s,c);
            void Stroke(float x,float y,float u,float v,float width,Color c) =>
                art.DrawLine(new(x*s,y*s),new(u*s,v*s),c,width*s,true);
            Disc(50,50,49,Ui.Gold);
            Disc(50,50,47,new Color("#142536"));
            Disc(50,49,41,new Color("#405165"));
            if((seed&32)!=0)Disc(50,25,16,hair);
            if((seed&128)!=0)
                foreach(int x in new[]{30,70})Stroke(x,37,x,61,11,hair);
            Disc(50,39,24,hair);
            Disc(50,45,21,skin);
            Stroke(50,56,50,77,17,skin);
            Disc(45,27,13,hair);
            Disc(60,25,9,hair);
            if ((seed & 1) != 0) Disc(71,29,9,hair);
            ColourDetails();
            void ColourDetails()
            {
                Color ink = new("#33242b");
                Stroke(36,40,45,39,2,hair); Stroke(54,39,63,40,2,hair);
                if((seed&64)!=0)
                {
                    foreach(float eye in new[]{41f,59f})
                        art.DrawArc(new(eye*s,44*s),6*s,0,Mathf.Tau,20,ink,1.6f*s,true);
                    Stroke(47,43,53,43,1.6f,ink);
                }
                Disc(41,44,2,ink); Disc(59,44,2,ink);
                Stroke(50,44,48,51,1,ink);
                Stroke(45,56,55,56-(seed%3),1.4f,ink);
                if ((seed&4)!=0) Stroke(39,61,50,67,5,hair);
                if ((seed&4)!=0) Stroke(50,67,61,61,5,hair);
                Stroke(25,79,39,71,12,cloak); Stroke(61,71,75,79,12,cloak);
                Stroke(31,81,69,81,11,cloak);
                Stroke(38,69,50,82,3,Ui.Gold); Stroke(62,69,50,82,3,Ui.Gold);
                Disc(50,82,5,Ui.Gold);
                Disc(50,82,3,(seed&16)!=0?new Color("#78d4c6"):new Color("#a34251"));
            }
        };
        return art;
    }

    private void MinistryPage(int page,Portfolio portfolio = Portfolio.GovernmentAffairs,int offset = 0,
        bool ceremony = false,string? message = null)
    {
        if (!_playing || Spectating) return;
        var n = Sim.State.Nations[0];
        var m = n.Ministry;
        var rule = Sim.Policy(0).Government;
        var term = m.Current;
        bool full = !ceremony || m.Presentation == AccessionDisplay.Full;
        var body = CampaignPanel(ceremony ? term?.Ceremony ?? "Accession" : "The ministry",full?503:361,full?294:209);
        var title = Ui.Row(body,9);
        if(ceremony&&term!=null)Procession(title,rule,0,term,true);
        else NationFlags.Add(title,new Vector2(56,35),_view.Nations.Flag(0));
        Ui.Text(title,n.Name,18,Ui.Gold);
        Ui.Space(title);
        SeatLine(title,rule.Name,Ui.Paper,16);
        if (ceremony)
        {
            if (!ClothFlags.ReducedMotion)
            {
                title.Modulate = new Color(1,1,1,0);
                title.CreateTween().TweenProperty(title,"modulate:a",1.0,.42);
            }
            _audio?.Accession(rule.Group,m.Mute?0:m.CeremonyVolume);
        }
        if (full)
        {
            var tabs = Ui.Row(body,6);
            void Tab(int id,string name) => MenuButton(tabs,name,() => MinistryPage(id),page==id);
            Tab(0,"Leader"); Tab(1,"Cabinet"); Tab(2,"Succession"); Tab(3,"History"); Tab(4,"Ceremonies");
            MenuButton(tabs,"Votes",() => ShowLeadership());
        }
        if (message != null) SeatLine(body,message,Ui.Gold);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var main = Ui.Column(scroll,7);
        main.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        void Line(string text,Color? colour=null,int size=15) => SeatLine(main,text,colour,size);
        void Reload(string? error = null) => MinistryPage(page,portfolio,offset,message:error);
        void Confirm(string question,string consequence,Func<string?> act)
        {
            var box = CampaignPanel(question,337,147);
            SeatLine(box,consequence,Ui.Paper,17);
            var row = Ui.Row(box,10);
            MenuButton(row,"Cancel",()=>Reload());
            MenuButton(row,"Confirm",()=>Reload(act()),true);
        }
        if (page==0 && term != null)
        {
            var row = Ui.Row(main,14);
            var portrait = OfficePortrait(row,term.Citizen,full?102:76,term.Register?.Portrait??(term.Term==1?n.Profile?.FounderPortrait:null),
                term.Register?.Accent??n.Profile?.Accent);
            if (ceremony && !ClothFlags.ReducedMotion)
            {
                portrait.Modulate = new Color(1,1,1,0);
                portrait.CreateTween().TweenProperty(portrait,"modulate:a",1.0,.62);
            }
            var bio = Ui.Column(row,4);
            bio.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            SeatLine(bio,$"{term.Title}   ·   {term.Name}",Ui.Gold,22);
            SeatLine(bio,$"{new CampaignDate(term.Day)}   ·   Age {term.Age} at accession   ·   {term.Occupation}   ·   {InterestName(term.Interest)}");
            SeatLine(bio,$"{term.Personality}{(term.Learned != null ? " / "+term.Learned : "")}   ·   Approval {m.Approval}%   ·   Pledge   {term.Pledge}",Ui.Paper);
            Line(term.Reason);
            if(n.Seat.Hearing is {Sitting:true} review && term.Citizen!=review.Leader)
                Line($"Inherited hearing · {review.Subject}. Evidence follows the office. Report on day {review.Begun+3}.",Ui.Gold);
            TermPanel(main,n,term,ceremony,!full,false);
            if (m.History.LastOrDefault() is {} last) Line($"Follows {last.Name}   ·   {last.Departure}",Ui.Muted);
            if (full)
            {
                Line(SeatPersonalities.ByName[term.Personality].Description,Ui.Green);
                Line(n.Leader?.NextDay > 0 ? $"Current term ends {new CampaignDate(n.Leader.NextDay)}" : "Lifetime appointment");
                if (Sim.State.Citizens.TryGetValue(term.Citizen,out var leader))
                    Line($"House {term.Family}   ·   Born in {Sim.State.Nations.ElementAtOrDefault(term.BirthNation)?.Name ?? "unknown territory"}   ·   {leader.ServiceDays} days of service   ·   Health {leader.Health:0}   ·   Happiness {leader.Happiness:0}   ·   Wealth {leader.Wealth:0.0}");
                Line($"Domestic standing {term.Standing}   ·   Foreign standing {term.ForeignStanding}   ·   Successful reviews {term.Successes}   ·   Setbacks {term.Failures}   ·   Cabinet {m.CabinetRating}/100",Ui.Gold);
                if (term.Ally > 0 || term.Rival > 0) Line($"Ally   {Name(term.Ally)}      Rival   {Name(term.Rival)}");
                if (Simulation.CurrentElection(n) is {} ballot)
                    Line($"{ballot.WinningCandidate().Votes} of {ballot.Turnout} votes   ·   {(ballot.EnactedDay>0 ? "Pledge fulfilled" : "Pledge outstanding")}");
                Line("ATTRIBUTES",Ui.Gold);
                foreach (var group in Enum.GetValues<LeadershipSkill>().Chunk(5))
                    Line(string.Join("    ·    ",group.Select(k => $"{k} {term.Skills[(int)k]}")));
                var actions = Ui.Row(main,7);
                MenuButton(actions,"Biography",()=>ShowBiography(term.Citizen));
                MenuButton(actions,"Replay ceremony",()=>MinistryPage(0,ceremony:true));
                MenuButton(actions,"Council",()=>ShowCouncil());
                MenuButton(actions,"Manage cabinet",()=>MinistryPage(1));
            }
        }
        else if (page==1)
        {
            int capacity = Sim.CabinetCapacity(n);
            Line($"Appointments {m.Cabinet.Count} / {capacity}   ·   Rating {m.CabinetRating}/100   ·   Reviews every four days",Ui.Gold,17);
            Line("These are part-time posts. Field service costs 14 points, regular work costs 8 and each additional portfolio costs 14. Three posts maximum. A weak or unhappy minister may resign.");
            var row = Ui.Row(main,6);
            MenuButton(row,m.Automatic?"Auto on":"Auto off",()=>{m.Automatic=!m.Automatic;m.NextReview=Sim.Day;Reload();});
            MenuButton(row,m.Selection.ToString(),()=>{m.Selection=(CabinetSelection)(((int)m.Selection+1)%3);Reload();});
            if(n.Seat.Number==266)
            {
                Line("The Examination State requires a qualifying mark for every new appointment. Automatic selection fills vacancies from the current list.",Ui.Gold);
                MenuButton(row,"Examinations",()=>GovernmentPage(1));
            }
            MenuButton(row,"Fill seats",()=>Confirm("Fill vacant seats",n.Seat.Number==266?"Offer each open seat to the highest eligible passing candidate in that subject.":"Appoint the highest rated eligible citizens to open posts.",()=>{Sim.FillCabinet(n);return null;}));
            if(n.Seat.Number!=266)MenuButton(row,"Reshuffle",()=>Confirm("Reshuffle cabinet","Lower-priority offices will be released. The leader will prioritise food, defence, housing and personal interests.",()=>{Sim.FillCabinet(n,true);return null;}));
            MenuButton(row,$"Limit {m.MaxOffices}",()=>{m.MaxOffices=m.MaxOffices switch{25=>1,1=>3,3=>8,_=>25};Reload();});
            foreach(var p in Simulation.Portfolios)
            {
                var entry = Ui.Row(main,6);
                string name = Simulation.MinistryTitle(n.Profile!.Government,p);
                Ui.Text(entry,name,16,Ui.Paper);
                Ui.Space(entry);
                if (m.Cabinet.TryGetValue(p,out var minister))
                {
                    Ui.Text(entry,$"{Name(minister.Citizen)}   ·   {minister.Score}   ·   Loyalty {minister.Loyalty}   ·   XP {minister.Experience}",14,Ui.Muted);
                    if (minister.InterimUntil > 0) Ui.Text(entry,$"Interim to day {minister.InterimUntil}",13,Ui.Gold);
                    MenuButton(entry,"Dismiss",()=>Confirm($"Dismiss {Name(minister.Citizen)}",$"The {name} portfolio becomes vacant and service experience is lost.",()=>Sim.AssignMinister(0,p,0)));
                }
                MenuButton(entry,"Review",()=>MinistryPage(5,p));
            }
            Line("RECENT PROCEEDINGS",Ui.Gold);
            foreach (var item in m.Proceedings.AsEnumerable().Reverse()) Line(item);
        }
        else if (page==5)
        {
            Line(Simulation.MinistryTitle(n.Profile!.Government,portfolio),Ui.Gold,19);
            Line("The score estimates ability after workload. Permanent appointments last until departure or dismissal. Interim service lasts five days.");
            var candidates = Sim.MinistryCandidates(n,portfolio).Skip(offset).Take(13).ToArray();
            if(n.Seat.Number==266 && candidates.Length==0)
            {
                Line("No current shortlist for this portfolio. Check for an unresolved tie, or hold a new examination.",Ui.Gold);
                MenuButton(main,"Civil service examinations",()=>GovernmentPage(1));
            }
            foreach (var person in candidates.Take(12))
            {
                var row = Ui.Row(main,8);
                int score = Sim.MinistryScore(n,portfolio,person);
                Ui.Text(row,person.PersonalName,16,Ui.Paper);
                if(n.Seat.Number==266)Ui.Text(row,$"Exam {Sim.ExamMark(n,portfolio,person.Id)}",14,Ui.Gold);
                Ui.Text(row,$"{InterestName(Sim.Interest(person))}   ·   {Simulation.Disposition(person).Name}   ·   {score}/100",14,Ui.Muted);
                Ui.Space(row);
                void Appoint(bool interim) => Confirm($"Appoint {person.PersonalName}",
                    $"{SeatPersonalities.Label(portfolio)} · {score}/100 predicted. This replaces the incumbent. An additional post reduces their performance elsewhere.",
                    ()=>Sim.AssignMinister(0,portfolio,person.Id,interim));
                MenuButton(row,"Appoint",()=>Appoint(false)); MenuButton(row,"Interim",()=>Appoint(true));
            }
            Pages(candidates.Length);
        }
        else if (page==2)
        {
            Line(Simulation.SuccessionSummary(rule),Ui.Gold,17);
            bool hereditary = rule.Succession is SuccessionMode.Hereditary or SuccessionMode.Appointment;
            if (hereditary)
            {
                Line($"Named heir   {Name(m.CrownHeir)}   ·   Next in line   {Sim.PresumptiveHeir(0)?.PersonalName ?? "By designation"}");
                if (m.RegentFor > 0) Line($"Regency for {Name(m.RegentFor)} until age 16.");
                if (m.DisputeUntil > Sim.Day) Line($"Disputed succession costs 15 cabinet points until day {m.DisputeUntil}.");
            }
            else
            {
                Line("The electoral method applies to national ballots. Regional votes award one seat per represented district. Ties use popular votes, then nomination order.");
                var row = Ui.Row(main,7);
                foreach(var vote in Enum.GetValues<SeatVote>())
                    MenuButton(row,vote.ToString(),()=>{m.Voting=vote;Reload();},m.Voting==vote).Disabled=m.Challenge!=null;
                if(rule.Succession is SuccessionMode.Parliament or SuccessionMode.PopularVote)
                {
                    var prospect=Sim.ReviewChallenge(0);
                    Line("Leadership challenge",Ui.Gold,17);
                    if(prospect.Opponent!=null)
                        Line($"{prospect.Opponent}   ·   Popular margin {prospect.Margin:+0;-0;0}   ·   Electorate includes {prospect.Electorate}.");
                    if(prospect.Block is {} problem)Line(problem,Ui.Muted);
                    else MenuButton(main,$"Call a confidence vote   ·   {Simulation.LeadershipChallengeCost} gold",
                        ()=>Confirm("Challenge the incumbent",
                        $"{prospect.Opponent} faces the incumbent on day {Sim.Day+2}. A new mandate follows the result. Eligibility and the charter must hold through the count. Poll costs are spent now.",
                        ()=>Sim.CallLeadershipChallenge(0)));
                }
            }
            Line($"Deputy   {Name(m.Deputy)}   ·   Advises the cabinet and can serve as regent.");
            var buttons = Ui.Row(main,6);
            MenuButton(buttons,"Step down",()=>Confirm("Relinquish office","The current mandate ends today. The charter will determine a new leader.",()=>Sim.RetireLeader(0)));
            if (m.CrownHeir!=0) MenuButton(buttons,"Withdraw heir",()=>Reload(Sim.DesignateSuccessor(0,0)));
            if (m.Deputy!=0) MenuButton(buttons,"Remove deputy",()=>Reload(Sim.DesignateSuccessor(0,0,true)));
            var people = Sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != n.Leader?.Citizen && c.Health > 0 &&
                c.Field is not {Captor:>=0} && (c.Adult || rule.Succession == SuccessionMode.Hereditary))
                .OrderByDescending(c => c.Parent == n.Leader?.Citizen).ThenByDescending(c => c.Age).Skip(offset).Take(13).ToArray();
            foreach (var c in people.Take(12))
            {
                var row = Ui.Row(main,6);
                Ui.Text(row,$"{c.PersonalName}   ·   age {(int)c.Age}   ·   {Simulation.Disposition(c).Name}",15);
                if (c.Parent == n.Leader?.Citizen) Ui.Text(row,"Child of the leader",14,Ui.Gold);
                Ui.Space(row);
                if (hereditary) MenuButton(row,"Name heir",()=>Confirm("Designate successor",
                    $"Choosing {c.PersonalName} over the expected heir costs 15 cabinet points for eight days. A minor requires a regent.",
                    ()=>Sim.DesignateSuccessor(0,c.Id)));
                if (c.Adult) MenuButton(row,"Deputy",()=>Reload(Sim.DesignateSuccessor(0,c.Id,true)));
            }
            Pages(people.Length);
        }
        else if (page==3)
        {
            TenureRecords(main,m);
            Line("FORMER LEADERS   ·   Last 64 mandates",Ui.Gold);
            foreach (var former in m.History.AsEnumerable().Reverse())
            {
                var row = Ui.Row(main,10);
                OfficePortrait(row,former.Citizen,58,former.Register?.Portrait??(former.Term==1?n.Profile?.FounderPortrait:null),former.Register?.Accent??n.Profile?.Accent);
                var col = Ui.Column(row,4);
                col.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                SeatLine(col,$"{former.Title} {former.Name}   ·   House {former.Family}   ·   {former.Personality}",Ui.Gold,17);
                SeatLine(col,$"{new CampaignDate(former.Day)} — {new CampaignDate(former.End)}   ·   {former.Departure}   ·   Reputation {former.Standing}   ·   {former.Successes} successes, {former.Failures} setbacks");
                MenuButton(row,"Biography",()=>ShowBiography(former.Citizen));
                MenuButton(row,"Replay",()=>PastAccession(n,former));
            }
            if (m.History.Count == 0) Line("No previous mandate has ended.");
        }
        else if (page==4)
        {
            Line("Presentation   ·   open the current leader’s page to replay the ceremony.",Ui.Gold,16);
            var modes = Ui.Row(main,6);
            foreach (var mode in Enum.GetValues<AccessionDisplay>())
                MenuButton(modes,mode.ToString(),()=>{m.Presentation=mode;Reload();},m.Presentation==mode);
            void Option(string name,bool value,Action toggle) => MenuButton(main,$"{name}    {(value?"On":"Off")}",()=>{toggle();Reload();},value);
            Option("Pause for election results",m.PauseElections,()=>m.PauseElections=!m.PauseElections);
            Option("Pause for succession",m.PauseSuccession,()=>m.PauseSuccession=!m.PauseSuccession);
            Option("Ceremonial audio",!m.Mute,()=>m.Mute=!m.Mute);
            var sound=Ui.Row(main,10);
            var level=Ui.Text(sound,$"Ceremony level   ·   {m.CeremonyVolume}%",15,Ui.Paper);
            var gain=new HSlider{MinValue=0,MaxValue=100,Step=1,Value=m.CeremonyVolume,
                CustomMinimumSize=new(160,0),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            gain.ValueChanged+=value=>{m.CeremonyVolume=(int)value;level.Text=$"Ceremony level   ·   {value:0}%";};
            sound.AddChild(gain);
            MenuButton(sound,"Preview",()=>_audio?.Accession(rule.Group,m.Mute?0:m.CeremonyVolume));
            Option("Neutral leadership dispatches",m.ForeignDispatches,()=>m.ForeignDispatches=!m.ForeignDispatches);
            Option("Alliance and federation dispatches",m.AllyDispatches,()=>m.AllyDispatches=!m.AllyDispatches);
            Option("Hostile leadership dispatches",m.RivalDispatches,()=>m.RivalDispatches=!m.RivalDispatches);
            Line("Reduced motion follows the campaign display settings. Escape closes the ceremony.");
        }
        else Line("The office is vacant. The next leadership review will consider eligible residents.");
        var footer = Ui.Row(body,8);
        MenuButton(footer,ceremony?"Skip ceremony":"Continue campaign",CloseOverlay);
        Ui.Space(footer);
        MenuButton(footer,"Government",()=>ShowGovernment());
        if (ceremony) MenuButton(footer,"Review results",()=>ShowLeadership());
        string Name(int id) => Sim.State.Citizens.GetValueOrDefault(id)?.PersonalName ?? Sim.KnownArchive(0,id)?.Name ?? "None";
        void Pages(int count)
        {
            var row = Ui.Row(main,7);
            if(offset>0)MenuButton(row,"Previous",()=>MinistryPage(page,portfolio,offset-12));
            if(count>12)MenuButton(row,"Next",()=>MinistryPage(page,portfolio,offset+12));
        }
    }
}
