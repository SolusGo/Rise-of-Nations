using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowLeadership(int ballot = -1)
    {
        if (!_playing || Spectating) return;
        var nation = Sim.State.Nations[0];
        var government = Sim.Policy(0).Government;
        var office = nation.Leader;
        var body = CampaignPanel("Leadership", 493, 293);
        var heading = Ui.Row(body, 10);
        NationFlags.Add(heading, new Vector2(48, 31), _view.Nations.Flag(0));
        Ui.Text(heading, government.Name, 18, Ui.Gold);
        Ui.Text(heading, office is null ? "Vacant office" : $"{government.LeaderTitle}   {office.Name}", 17);
        Ui.Space(heading);
        if (office is not null) MenuButton(heading, "Biography", () => ShowBiography(office.Citizen));

        var terms = nation.Elections ?? [];
        var tabs = Ui.Row(body, 10);
        string transition = office is null ? "Awaiting succession" : office.NextDay > 0
            ? $"Next term   {new CampaignDate(office.NextDay)}" : "Lifetime office";
        Ui.Text(tabs, transition, 15, Ui.Paper);
        Ui.Space(tabs);
        int selected = ballot < 0 ? terms.Length - 1 : Math.Min(ballot, terms.Length - 1);
        for (int i = terms.Length - 1; i >= 0; i--)
        {
            int index = i;
            MenuButton(tabs, $"Term {terms[i].Term}   ·   {new CampaignDate(terms[i].Day)}",
                () => ShowLeadership(index), index == selected);
        }
        var middle = Ui.Row(body, 14);
        middle.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        VBoxContainer Column(int width)
        {
            var pane = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            if (width == 0) pane.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            else pane.CustomMinimumSize = new Vector2(width, 0);
            middle.AddChild(pane);
            var column = Ui.Column(pane, 7);
            column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            return column;
        }
        static void Line(Node parent, string text, Color? color = null, int size = 15) =>
            Ui.Text(parent, text, size, color).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var actions = Ui.Row(body, 10);
        MenuButton(actions, "Return to campaign", CloseOverlay);
        MenuButton(actions, "Ministry", ShowMinistry);
        Ui.Space(actions);
        if (office is not null) MenuButton(actions, "Military service", () => ShowOfficerService());
        MenuButton(actions, "Council", () => ShowCouncil());

        if (selected < 0)
        {
            var succession = Column(0);
            Ui.Text(succession, "SUCCESSION", 14, Ui.Gold);
            Line(succession, Simulation.SuccessionSummary(government));
            if (office is not null)
            {
                Line(succession, $"Term {office.Sequence} began on {new CampaignDate(office.SinceDay)}.");
                Line(succession, office.Reason);
                if (Sim.PresumptiveHeir(0) is { } heir)
                {
                    var line = Ui.Row(succession, 10);
                    Ui.Text(line, $"Next in line   ·   {heir.PersonalName}", 16, Ui.Gold);
                    MenuButton(line, "Biography", () => ShowBiography(heir.Id));
                }
            }
            Ui.Text(succession, "COUNCIL", 14, Ui.Gold);
            Line(succession, ElectorateDescription(government.Succession));
            Line(succession, "No national ballot is on record.", Ui.Muted);
            return;
        }

        var vote = terms[selected];
        var detail = nation.Ministry.Counts.LastOrDefault(v => v.Day == vote.Day && v.Term == vote.Term && v.Seats.Length == vote.Candidates.Length);
        var winner = vote.WinningCandidate();
        bool current = ReferenceEquals(vote, Simulation.CurrentElection(nation));
        string PolicyName(CivicPolicy key) => Sim.Rules.CivicPolicies.GetValueOrDefault(key)?.Name ?? key.ToString();
        var left = Column(401);
        var right = Column(0);
        Ui.Text(left, $"{vote.Franchise.TrimEnd('.').ToUpperInvariant()}   ·   {vote.Turnout} VOTES", 13, Ui.Muted);
        Line(left, winner.Name, Ui.Gold, 22);
        int winnerIndex = Array.IndexOf(vote.Candidates,winner);
        string result = detail?.Method == SeatVote.RegionalCollege ? $"College · {detail.Seats[winnerIndex]} of {detail.Seats.Sum()} seats" :
            winner.Votes * 2 > vote.Turnout ? "Majority" :
            vote.Candidates.Count(c => c.Votes == winner.Votes) > 1 ? "Tied vote, first nominee wins" : "Plurality";
        Line(left, $"{result}   ·   {winner.Votes} of {vote.Turnout} votes");
        if (detail != null)
        {
            int margin = winner.Votes - vote.Candidates.Where(c=>c!=winner).Select(c=>c.Votes).DefaultIfEmpty().Max();
            Line(left,$"{detail.Eligible} eligible   ·   Vote margin {margin:+0;-0;0}   ·   {detail.Method}",Ui.Muted,14);
            if (detail.Method == SeatVote.RegionalCollege) Line(left,"One seat per district. Seat ties favour the popular vote, then nomination order.",Ui.Muted,14);
            if (detail.Rounds.Length > 1)
                foreach(var round in detail.Rounds.Select((r,i)=>(r,i)))
                    Line(left,$"Round {round.i+1}   ·   {string.Join(" / ",round.r)} in nomination order",Ui.Muted,14);
        }
        if (selected > 0) Line(left,$"Prior winner   ·   {terms[selected-1].WinningCandidate().Name}   ·   {terms[selected-1].Turnout} cast",Ui.Muted,14);
        if(current)
        {
            Line(left,$"Current approval {nation.Ministry.Approval}%   ·   Trust {nation.Seat.Trust}   ·   Authority {nation.Seat.Legitimacy}",Ui.Muted,14);
            if(government.Succession is SuccessionMode.PopularVote or SuccessionMode.Parliament)
            {
                var prospect=Sim.ReviewChallenge(0);
                Line(left,prospect.Block??$"{prospect.Opponent} can contest this mandate before {prospect.Electorate}.",Ui.Paper,14);
                MenuButton(left,"Leadership challenge",()=>MinistryPage(2));
            }
            var links=Ui.Row(left,6);
            MenuButton(links,"Inauguration",()=>MinistryPage(0,ceremony:true));
            MenuButton(links,"Cabinet",()=>MinistryPage(1));
            MenuButton(links,"Politics",()=>GovernmentPage(4));
        }
        Line(left, $"Pledge   ·   {PolicyName(winner.Priority)}", Ui.Gold);
        if (vote.EnactedDay > 0)
            Line(left, $"Enacted on {new CampaignDate(vote.EnactedDay)}. Supporters favour candidates who carry this policy forward.", Ui.Green);
        else if (!current) Line(left, "The term ended without passing this pledge.", Ui.Muted);
        else Line(left, vote.Coalition ? "A majority in at least two groups backed the winner. Each endorsing group gains 5 support points on the pledge." :
            "No joint endorsement. A majority in two groups is needed for extra council support.", Ui.Muted, 14);
        Ui.Text(left, "SUPPORT FOR THE WINNER", 13, Ui.Muted);
        foreach (var group in vote.Groups)
        {
            var row = Ui.Row(left, 7);
            Ui.Text(row, InterestName(group.Interest), 15);
            Ui.Space(row);
            Ui.Text(row, group.Endorsed ? "Endorsed" : group.Support == 0 ? "No support" :
                group.Support * 2 == group.Voters ? "Split" : "Minority", 14, group.Endorsed ? Ui.Green : Ui.Muted);
            Ui.Text(row, $"{group.Support} / {group.Voters}", 15);
        }
        if (detail != null)
        {
            Ui.Text(left,"DISTRICTS   ·   WINNER SUPPORT",13,Ui.Gold);
            foreach(var district in detail.Districts)
                Line(left,$"{district.Name}   ·   {district.Votes[winnerIndex]} of {district.Votes.Sum()}",Ui.Paper,14);
        }
        Ui.Text(right, "CANDIDATES   ·   AT THE BALLOT", 13, Ui.Muted);
        foreach (var candidate in vote.Candidates.OrderByDescending(c => c.Votes))
        {
            var card = Ui.Column(Ui.PanelCard(right), 3);
            var row = Ui.Row(card, 9);
            OfficePortrait(row,candidate.Citizen,36);
            bool elected = candidate.Citizen == vote.Winner;
            Ui.Text(row, candidate.Name, 16, elected ? Ui.Gold : Ui.Paper);
            Ui.Space(row);
            Ui.Text(row, $"{candidate.Votes} · {(double)candidate.Votes/Math.Max(1,vote.Turnout):P1}", 15, elected ? Ui.Green : Ui.Paper);
            var bar = new ProgressBar { MaxValue = Math.Max(1,vote.Turnout), ShowPercentage = false,
                CustomMinimumSize = new(0,8), Step = .01 };
            card.AddChild(bar);
            if (ClothFlags.ReducedMotion) bar.Value = candidate.Votes;
            else bar.CreateTween().TweenProperty(bar,"value",candidate.Votes,.48);
            MenuButton(row, "Biography", () => ShowBiography(candidate.Citizen)).AddThemeFontSizeOverride("font_size", 13);
            var details = new List<string> { InterestName(candidate.Interest), PolicyName(candidate.Priority) };
            if (candidate.Job is { } job) details.Add(job);
            if (candidate.Governor) details.Add("Governor");
            if (candidate.ServiceDays > 0) details.Add($"{candidate.ServiceDays} service days");
            if (candidate.Parent != 0) details.Add($"Parent #{candidate.Parent}");
            if (candidate.RelativeVotes > 0) details.Add($"Family votes {candidate.RelativeVotes}");
            Line(card, string.Join("   ·   ", details), Ui.Muted, 14);
        }
        if (current) MenuButton(actions, "Review policy", () => CouncilAgenda(winner.Priority), true);
        else if (office is not null)
            Line(left, $"Now serving   ·   {office.Name}. {office.Reason}", Ui.Muted, 14);
    }
}
