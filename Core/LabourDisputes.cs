namespace Sovereign.Core;

public enum LabourStage { Quiet, Petition, Strike, Settled }

public sealed record AutonomyPetition(int Leader, string Name, int Day, float Support);

public sealed class LabourDispute
{
    public LabourStage Stage { get; set; }
    public int SinceDay { get; set; }
    public int PressureDays { get; set; }
    public float Pressure { get; set; }
    public int[] Signers { get; set; } = [];
    public string Grievance { get; set; } = "";
    public AutonomyPetition? AutonomyRequest { get; set; }
}

public sealed partial class Simulation
{
    private Dictionary<int, List<Citizen>> DisputeWorkers()
    {
        // Home, employment and eligibility are fixed during this pass.
        // Preserve citizen order and read happiness and hunger at review time.
        var groups = new Dictionary<int, List<Citizen>>();
        foreach (var person in State.Citizens.Values)
        {
            if (person.Health <= 0 || !person.Adult || person.Age >= Rules.RetirementAge || person.Unit is not null ||
                person.Reserved || person.Embarked != 0 || person.Workplace == 0 && person.WorkOrder != WorkerOrder.Gather ||
                !State.Buildings.TryGetValue(person.Home, out var home) ||
                !State.Settlements.TryGetValue(home.Settlement, out var town) || town.Nation != person.Nation ||
                town.AbandonedDay is not null || town.Residents < 4 || person.Id == town.Governor?.Citizen ||
                person.Id == State.Nations[town.Nation].Leader?.Citizen) continue;
            if (!groups.TryGetValue(town.Id, out var workers)) groups[town.Id] = workers = [];
            workers.Add(person);
        }
        return groups;
    }

    public float ReliefCost(Settlement town) => Math.Max(8, town.Labour.Signers.Length * 2);

    public string? GrantFoodCharter(int nation, int settlement)
    {
        if (!State.Settlements.TryGetValue(settlement, out var town) || town.Nation != nation || town.Capital ||
            town.Governor is null || Occupant(town) is not null || town.Labour.AutonomyRequest is not AutonomyPetition petition)
            return "The settlement has no eligible request for local food authority";
        if (town.Labour.Stage is not (LabourStage.Petition or LabourStage.Strike) || petition.Support < .55f)
            return "The current request does not have enough local support";
        town.FoodCharterDay = Day;
        town.Priority = LocalPriority.Food;
        foreach (int signer in town.Labour.Signers)
            if (State.Citizens.TryGetValue(signer, out var worker) && worker.Nation == nation)
                worker.StrikeUntilDay = Math.Min(worker.StrikeUntilDay, Day);
        town.Labour.Pressure = Math.Max(0, town.Labour.Pressure - 24);
        town.Labour.AutonomyRequest = null;
        if (town.Movement is RegionalMovement movement) town.Movement = movement with { Stage = MovementStage.Conceded };
        MoveDispute(town, LabourStage.Settled, $"Food charter granted after a petition led by {petition.Name}.");
        return null;
    }

    public string? NegotiateLabourRelief(int nation, int settlement)
    {
        if (!State.Settlements.TryGetValue(settlement, out var town) || town.Nation != nation ||
            town.Labour.Stage is not (LabourStage.Petition or LabourStage.Strike)) return "There is no pending dispute in this settlement";
        var signers = town.Labour.Signers.Where(State.Citizens.ContainsKey).Select(id => State.Citizens[id])
            .Where(c => c.Nation == nation && c.Health > 0).ToArray();
        if (signers.Length == 0) return "The petitioners have left";
        var faction = State.Nations[nation];
        float cost = ReliefCost(town);
        if (faction.Amount(Resource.Gold) < cost) return "The treasury cannot cover the relief payment";
        faction.Spend(Resource.Gold, cost);
        for (int i = 0; i < signers.Length; i++)
        {
            var worker = signers[i];
            float share = cost / signers.Length;
            worker.Wealth += i + 1 == signers.Length ? cost - share * i : share;
            worker.StrikeUntilDay = Day;
            worker.Happiness = Math.Min(100, worker.Happiness + 7);
        }
        town.Labour.Pressure = Math.Max(0, town.Labour.Pressure - 24);
        if (town.Movement is RegionalMovement movement && movement.Stage is not (MovementStage.Recognised or MovementStage.Seceded))
            town.Movement = movement with { Stage = MovementStage.Conceded };
        MoveDispute(town, LabourStage.Settled, $"Negotiated relief transferred {cost:0} gold to {signers.Length} workers");
        EndChallenge(town, "Negotiated relief ended the leadership challenge.");
        return null;
    }

    private void ReviewLabourDisputes()
    {
        var groups = DisputeWorkers();
        foreach (var town in State.Settlements.Values.Where(t => t.AbandonedDay is null && t.Residents >= 4))
        {
            var workers = groups.GetValueOrDefault(town.Id) ?? [];
            var dispute = town.Labour;
            if (workers.Count < 3 && dispute.Stage == LabourStage.Quiet) continue;
            var faction = State.Nations[town.Nation];
            float morale = workers.Select(c => c.Happiness).DefaultIfEmpty(70).Average();
            float hunger = workers.Select(c => c.Hunger).DefaultIfEmpty(0).Average();
            float lowWages = faction.Amount(Resource.Gold) < workers.Count * Rules.DailyWage ? 18 : 0;
            float coverage = LocalMealCoverage(town, faction);
            float rations = (1 - coverage) * 32 + hunger * .35f;
            float tax = Math.Max(0, faction.Tax - .15f) * 50;
            float target = Math.Max(0, 60 - morale) * .65f + lowWages + rations + tax;
            dispute.Pressure += (Math.Clamp(target, 0, 100) - dispute.Pressure) * .4f;
            dispute.PressureDays = dispute.Pressure >= 38 ? dispute.PressureDays + 1 : 0;
            dispute.Grievance = $"Rations {coverage:P0} · happiness {morale:0}% · wage tax {EffectiveWageTax(faction.Id):P0}" +
                (lowWages > 0 ? " · treasury short of wages" : "");

            switch (dispute.Stage)
            {
                case LabourStage.Quiet when dispute.PressureDays >= 3 && workers.Count >= 3:
                    dispute.Signers = workers.OrderBy(c => c.Happiness).ThenBy(c => c.Id).Take(Math.Max(3, workers.Count * 2 / 3))
                        .Select(c => c.Id).ToArray();
                    MoveDispute(town, LabourStage.Petition, $"{dispute.Signers.Length} workers petitioned for relief. {dispute.Grievance}");
                    break;
                case LabourStage.Petition when dispute.Pressure < 23 || workers.Count < 3:
                    MoveDispute(town, LabourStage.Settled, "Petition withdrawn as pressure fell");
                    break;
                case LabourStage.Petition when Day - dispute.SinceDay >= 3 && dispute.Pressure >= 45:
                    foreach (int id in dispute.Signers)
                    {
                        if (!State.Citizens.TryGetValue(id, out var worker) || worker.Nation != town.Nation || worker.Health <= 0 || worker.Unit is not null) continue;
                        worker.StrikeUntilDay = Day + 4;
                        worker.Path.Clear();
                        worker.Waypoint = 0;
                        worker.Activity = Activity.Resting;
                    }
                    MoveDispute(town, LabourStage.Strike, "Workers stopped work after their petition went unanswered");
                    break;
                case LabourStage.Strike when Day - dispute.SinceDay >= 4 || workers.Count < 3:
                    MoveDispute(town, LabourStage.Settled, "Workers returned after the stoppage");
                    break;
                case LabourStage.Settled when Day - dispute.SinceDay >= 5:
                    dispute.Stage = LabourStage.Quiet;
                    dispute.PressureDays = 0;
                    dispute.Signers = [];
                    break;
            }
            bool active = dispute.Stage is LabourStage.Petition or LabourStage.Strike;
            if (!town.Capital && town.FoodCharterDay == 0 && town.Governor is not null && active && rations >= 18)
            {
                var supporters = workers.Where(person => dispute.Signers.Contains(person.Id)).ToArray();
                float support = (float)supporters.Length / Math.Max(1, workers.Count);
                if (support >= .55f)
                {
                    var leader = supporters.OrderByDescending(person => person.Age).ThenBy(person => person.Id).First();
                    var request = dispute.AutonomyRequest;
                    dispute.AutonomyRequest = new AutonomyPetition(leader.Id, leader.PersonalName, request?.Day ?? Day, support);
                    if (request is null)
                        Record(HistoricalEventKind.Unrest, town.Nation, town.Id, town.Name, town.Center,
                            $"{leader.PersonalName} led a request for local control over food policy", leader.Id, support);
                }
                else dispute.AutonomyRequest = null;
            }
            else dispute.AutonomyRequest = null;
            if (faction.Computer && active)
            {
                if (faction.Amount(Resource.Gold) >= ReliefCost(town) + 12) NegotiateLabourRelief(faction.Id, town.Id);
                else if (dispute.AutonomyRequest is not null && town.Loyalty < 55) GrantFoodCharter(faction.Id, town.Id);
            }
        }
    }

    private void MoveDispute(Settlement town, LabourStage stage, string reason)
    {
        town.Labour.Stage = stage;
        town.Labour.SinceDay = Day;
        if (stage == LabourStage.Settled) town.Labour.AutonomyRequest = null;
        Record(HistoricalEventKind.Unrest, town.Nation, town.Id, town.Name, town.Center, reason);
        Tell(town.Nation, $"{town.Name} · {reason}.");
    }
}
