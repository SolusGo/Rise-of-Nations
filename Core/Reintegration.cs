namespace Sovereign.Core;

public sealed partial class Simulation
{
    private Nation? ReintegratingNation(int first, int second) => State.Nations[first].OriginNation == second ? State.Nations[first] :
        State.Nations[second].OriginNation == first ? State.Nations[second] : null;

    public bool CanOfferReintegration(int first, int second) => HasDiplomacy && ValidParties(first, second) &&
        ReintegratingNation(first, second) is { AbsorbedBy: null } && Population(first) > 0 && Population(second) > 0;

    private string? ReintegrationProblem(int first, int second)
    {
        if (!CanOfferReintegration(first, second)) return "Reintegration needs a recognised successor and its original state";
        var successor = ReintegratingNation(first, second)!;
        var parent = State.Nations[successor.OriginNation!.Value];
        if (State.Wars.Values.Any(war => war.Ended is null &&
                (war.Attackers.Contains(successor.Id) || war.Defenders.Contains(successor.Id))))
            return "The returning state must settle its active wars first";
        if (SeparateExternalLoans(successor, parent) && parent.Amount(Resource.Gold) + successor.Amount(Resource.Gold) < LoanBalance(successor))
            return "The two treasuries cannot settle the returning state's separate reserve loan";
        return null;
    }

    private static float LoanBalance(Nation nation) => nation.Money.Principal + nation.Money.UnpaidInterest;

    private static bool SeparateExternalLoans(Nation successor, Nation parent) =>
        successor.Money.Creditor is int first && first != parent.Id && LoanBalance(successor) > 0 &&
        parent.Money.Creditor is int second && second != successor.Id && second != first && LoanBalance(parent) > 0;

    private void Reintegrate(Nation successor, Nation parent)
    {
        int from = successor.Id, to = parent.Id;
        bool separateLoans = SeparateExternalLoans(successor, parent);
        RetireDelegation(from);
        foreach (var offer in State.DiplomaticOffers.Values.Where(offer => offer.Status == OfferState.Pending &&
                     (offer.Proposer == from || offer.Receiver == from))) offer.Status = OfferState.Expired;
        foreach (var treaty in State.Treaties.Values.Where(treaty => treaty.Ended is null &&
                     (treaty.Proposer == from || treaty.Receiver == from))) treaty.Ended = Day;
        foreach (var ruin in State.Ruins.Values.Where(ruin => ruin.Nation == from).ToArray())
            State.Ruins[ruin.Id] = ruin with { Nation = to };

        var towns = State.Settlements.Values.Where(town => town.Nation == from).ToArray();
        var residents = State.Citizens.Values.Where(person => person.Nation == from && person.Health > 0).ToArray();
        var sites = State.Buildings.Values.Where(site => site.Nation == from).ToArray();
        foreach (var town in towns)
        {
            town.Capital = false;
            town.Movement = null;
        }
        if(HasAges)
        {
            var k=Studies(parent.Id);var other=Studies(successor.Id);
            if(other.Age>k.Age){k.Age=other.Age;k.Entered[k.Age]=Day;k.Ready=k.Commissioned=false;k.Transition=0;}
            parent.Research.Completed.UnionWith(successor.Research.Completed.Where(key=>Eligible(parent.Id,AgeBook.Current.ById[key])));
            foreach(string key in successor.Research.Funded)
            {
                if(!Eligible(parent.Id,AgeBook.Current.ById[key])||parent.Research.Completed.Contains(key))continue;
                var work=successor.Research.Progress.GetValueOrDefault(key);
                if(parent.Research.Funded.Contains(key)&&work<=parent.Research.Progress.GetValueOrDefault(key))continue;
                parent.Research.Funded.Add(key);parent.Research.Progress[key]=work;
                if(other.Bartered.Contains(key))k.Bartered.Add(key);else k.Bartered.Remove(key);
                k.Credits.Remove(key);k.Insights.Remove(key);k.Sources.Remove(key);k.Donations.Remove(key);
                if(other.Credits.TryGetValue(key,out var credits))k.Credits[key]=new(credits);
                if(other.Insights.TryGetValue(key,out var insight)){k.Insights[key]=insight;k.Sources[key]=other.Sources[key];}
                if(other.Donations.TryGetValue(key,out var donated))k.Donations[key]=donated;
            }
            SettleDeposits(successor);
            if(other.Booked!=null)LaunchDay(successor);
            k.Endowment=Math.Min(3,k.Endowment+other.Endowment);other.Endowment=0;
            k.CreditBalance+=other.CreditBalance;other.CreditBalance=0;
            // Close the absorbed mutual fund. Existing policies stay on the
            // physical cargo, but past premiums cannot be claimed twice.
            successor.Store(Resource.Gold,other.Premiums,float.PositiveInfinity);
            other.Premiums=0;other.Policies=other.Claims=0;other.ClaimsPaid=0;
            k.Chronicle.Add(new(){Id="reunification",Era=k.Age,Day=Day,Source=successor.Name});
            parent.Research.Queue.RemoveAll(parent.Research.Completed.Contains);
            FillStudyQueue(parent);
        }
        else parent.Research.Completed.UnionWith(successor.Research.Completed);
        EndStateVisits(successor.Id,"The government reunited with its parent nation.");
        // Absorbed states have no further court reviews. Release private
        // bids before moving the residents and settling their public estate.
        switch (successor.Seat.Number)
        {
            case 4: ClosePatrician(successor); break;
            case 10: ReturnRoyalBond(successor, "Reunification", false); break;
            case 66: RefundTender(successor, "The country reunited."); break;
        }
        successor.AbsorbedBy = to;
        successor.AbsorbedDay = Day;
        ReviewPersonalGoal(successor);
        EndExile(successor, "Reunification");
        LeaveOffice(successor, successor.Leader, "Reunification");
        successor.Leader = null;
        successor.Strategy = null;
        successor.Operation = null;
        successor.Demand = null;
        successor.ControlGroups.Clear();
        TransferRegionalAssets(successor, parent, towns, sites, sites.Select(site => site.Id).ToHashSet(), residents,
            residents.Select(person => person.Id).ToHashSet(), share: 1, entireNation: true);
        MergeReserveLoans(successor, parent, separateLoans);
        UpdateSettlementTotals(advance: false);
        Record(HistoricalEventKind.Reintegration, to, from, successor.Name, successor.Capital,
            $"Both states ratified reunification. {residents.Length} residents and {towns.Length} settlements joined {parent.Name}",
            towns.FirstOrDefault(town => town.AnchorBuilding == successor.SeatBuilding)?.Id ?? 0, residents.Length,
            witnesses: [from, to]);
        Tell(to, $"{successor.Name} rejoined {parent.Name} through a ratified charter.");
    }

    private void MergeReserveLoans(Nation successor, Nation parent, bool separateLoans)
    {
        var incoming = successor.Money;
        var combined = parent.Money;
        if (combined.Creditor == successor.Id)
        {
            combined.Creditor = null;
            combined.Principal = combined.UnpaidInterest = 0;
        }
        if (incoming.Creditor is int lender && lender != parent.Id && LoanBalance(successor) > 0)
        {
            if (separateLoans)
            {
                float payment = LoanBalance(successor);
                parent.Spend(Resource.Gold, payment);
                State.Nations[lender].Store(Resource.Gold, payment, float.PositiveInfinity);
            }
            else
            {
                combined.Creditor = lender;
                combined.Principal += incoming.Principal;
                combined.UnpaidInterest += incoming.UnpaidInterest;
            }
        }
        incoming.Creditor = null;
        incoming.Principal = incoming.UnpaidInterest = 0;
        foreach (var borrower in State.Nations.Where(nation => nation.Money.Creditor == successor.Id))
            borrower.Money.Creditor = parent.Id;
    }
}
