namespace Sovereign.Core;

public sealed partial class Simulation
{
    public static bool IsProtection(TreatyKind kind) =>
        kind is TreatyKind.Protectorate or TreatyKind.Vassalage;

    public (TreatyOffer? Offer, string? Problem) RequestProtection(int subject, int patron, TreatyKind kind,
        int duration, float tribute = 0) =>
        SubmitTreaty(patron, subject, kind, duration, tribute, null, 1, null, null, requestedProtection: true);

    public Treaty? ProtectionOf(int subject) => TreatyCandidates.FirstOrDefault(t =>
        t.Receiver == subject && IsProtection(t.Kind) && t.Ended is null && t.Expires > Day);

    // The proposer undertakes defence. Protection is one level deep.
    // Validate on application AND signature, including old pending offers.
    private string? ProtectionProblem(int proposer, int receiver, TreatyKind kind, out int settlementWar)
    {
        settlementWar = 0;
        if (!IsProtection(kind))
        {
            if (kind is TreatyKind.Federation or TreatyKind.DefensiveAlliance or TreatyKind.Tribute &&
                (ProtectionOf(proposer) is not null || ProtectionOf(receiver) is not null))
                return "A protected country cannot make an independent defence, tribute or federation agreement.";
            if (kind == TreatyKind.MilitaryAccess && ProtectionOf(receiver) is { Kind: TreatyKind.Vassalage } bond &&
                bond.Proposer != proposer) return "A vassal cannot grant military access to a third country.";
            return null;
        }
        foreach (var treaty in TreatyCandidates)
        {
            if (treaty.Ended is not null || Day >= treaty.Expires) continue;
            if (IsProtection(treaty.Kind) && (treaty.Receiver == proposer || treaty.Receiver == receiver ||
                treaty.Proposer == receiver)) return "A country cannot serve two protectors or form a chain of dependencies.";
            if ((treaty.Proposer == receiver || treaty.Receiver == receiver) &&
                treaty.Kind is TreatyKind.Federation or TreatyKind.DefensiveAlliance or TreatyKind.Tribute)
                return "Resolve the prospective subject's existing defence, federation or tribute obligations first.";
            if (kind == TreatyKind.Vassalage && treaty.Kind == TreatyKind.MilitaryAccess &&
                treaty.Receiver == receiver && treaty.Proposer != proposer)
                return "The prospective vassal already grants military access to a third country.";
        }
        foreach (var war in State.Wars.Values)
        {
            if (war.Ended is not null || !war.Attackers.Contains(receiver) && !war.Defenders.Contains(receiver)) continue;
            if (kind != TreatyKind.Vassalage || settlementWar != 0 ||
                !SameParties(proposer, receiver, war.Declarer, war.Defender))
                return "Settle the country's other wars before guaranteeing its defence.";
            settlementWar = war.Id;
        }
        return null;
    }

    private bool CurrentProtectionOffer(TreatyOffer offer) =>
        ProtectionProblem(offer.Proposer, offer.Receiver, offer.Kind, out int war) is null && war == offer.SettlesWar;

    private bool ActiveProtection(int id, out Treaty bond) =>
        State.Treaties.TryGetValue(id, out bond!) && IsProtection(bond.Kind) && bond.Ended is null &&
        bond.Expires > Day;

    public bool RequestIndependence(int subject, int treaty)
    {
        if (!ActiveProtection(treaty, out var bond) || bond.Receiver != subject || bond.IndependenceDay != 0) return false;
        bond.IndependenceDay = Math.Min(bond.Expires, Day + 4);
        RecordDiplomacy(subject, bond.Proposer, treaty,
            $"{State.Nations[subject].Name} seeks independence on {new CampaignDate(bond.IndependenceDay)}. The protector can grant release or contest it by force.");
        return true;
    }

    public bool WithdrawIndependence(int subject, int treaty)
    {
        if (!ActiveProtection(treaty, out var bond) || bond.Receiver != subject || bond.IndependenceDay <= Day) return false;
        bond.IndependenceDay = 0;
        RecordDiplomacy(subject, bond.Proposer, treaty, "The petition for independence was withdrawn.");
        return true;
    }

    public bool GrantAutonomy(int patron, int treaty)
    {
        if (!ActiveProtection(treaty, out var bond) || bond.Proposer != patron || bond.Kind != TreatyKind.Vassalage)
            return false;
        bond.Kind = TreatyKind.Protectorate;
        bond.Tribute = bond.Arrears = 0;
        bond.Discontent = Math.Max(0, bond.Discontent - 35);
        ChangeRelation(bond.Receiver, patron, 10, -6, "Restored autonomy");
        RecordDiplomacy(patron, bond.Receiver, treaty,
            "The vassal became a protectorate. Tribute and arrears ended. The country may now grant military access.");
        return true;
    }

    private void EndProtection(Treaty bond, string message, bool breach = false)
    {
        bond.Ended = Day;
        if (breach) ChangeRelation(bond.Receiver, bond.Proposer, -24, 22, message, breach: true);
        RecordDiplomacy(bond.Proposer, bond.Receiver, bond.Id, $"{State.Nations[bond.Receiver].Name} regained independence. {message}");
    }

    public string? ContestIndependence(int patron, int treaty)
    {
        if (!ActiveProtection(treaty, out var bond) || bond.Proposer != patron || bond.IndependenceDay <= Day)
            return "There is no outstanding independence petition.";
        return DeclareWar(patron, bond.Receiver, $"Contest the independence of {State.Nations[bond.Receiver].Name}", true);
    }

    private void ReviewProtection(Treaty bond)
    {
        int subject = bond.Receiver, patron = bond.Proposer;
        var nation = State.Nations[subject];
        if (bond.IndependenceDay > 0 && Day >= bond.IndependenceDay)
        {
            EndProtection(bond, "The notice period ended peacefully.");
            return;
        }
        var ties = Attitude(subject, patron);
        bool vassal = bond.Kind == TreatyKind.Vassalage;
        bool hardship = nation.MealCoverage < .95f || bond.Arrears > .001f;
        float burden = vassal ? Math.Min(6, 1 + bond.Tribute / 3) : -1;
        bond.Discontent = Math.Clamp(bond.Discontent + burden + (hardship ? 6 : 0) +
            Math.Clamp((ties.Grievance - ties.Trust) / 15, -3, 5), 0, 100);
        if (bond.IndependenceDay == 0)
        {
            if (nation.Computer && bond.Discontent >= 60) RequestIndependence(subject, bond.Id);
            return;
        }
        if (nation.Computer && !vassal && bond.Discontent < 35 && !hardship)
        {
            WithdrawIndependence(subject, bond.Id);
            return;
        }
        if (!State.Nations[patron].Computer) return;
        if (vassal && Attitude(patron, subject).Trust >= 5)
        {
            GrantAutonomy(patron, bond.Id);
            return;
        }
        // No automatic war for unpaid tribute. A refusal to remain under
        // protection is resolved by release unless the player contests.
        EndProtection(bond, "The protector accepted the petition.");
    }

    private float ProtectionWillingness(TreatyOffer offer, Relation ties)
    {
        if (offer.RequestedProtection)
        {
            var patron = State.Nations[offer.Proposer];
            var attitude = Attitude(patron.Id, offer.Receiver);
            if (offer.Kind == TreatyKind.Vassalage && MayFight(patron.Id, offer.Receiver))
                return Math.Clamp(55 + offer.Tribute * 2 - attitude.Grievance * .5f, 0, 100);
            if (patron.MealCoverage < .98f || patron.Amount(Resource.Gold) < Rules.Conflict.GoldReserve ||
                State.Citizens.Values.Count(c => c.Nation == patron.Id && c.Unit is not null && c.Health > 0) < 4)
                return 0;
            return Math.Clamp(38 + attitude.Trust * .65f - attitude.Grievance + offer.Tribute * 2, 0, 100);
        }
        var subject = State.Nations[offer.Receiver];
        float support = 15 + ties.Trust * .65f - ties.Grievance * .6f + ties.Fear * .25f;
        if (subject.Strategy?.Goal is StrategicGoal.Rebuilding or StrategicGoal.Survival) support += 25;
        if (offer.Kind == TreatyKind.Vassalage)
        {
            support -= 24 + offer.Tribute * 2;
            if (subject.Amount(Resource.Gold) < offer.Tribute * 3) support -= 20;
            if (MayFight(offer.Proposer, subject.Id))
            {
                var war = State.Wars.Values.First(w => w.Ended is null && OnOppositeSides(w, offer.Proposer, subject.Id));
                float exhaustion = war.Attackers.Contains(subject.Id) ? war.AttackerExhaustion : war.DefenderExhaustion;
                support += exhaustion * .8f + (State.Settlements.Values.Any(s => s.Nation == subject.Id &&
                    s.Capital && Occupant(s) == offer.Proposer) ? 55 : 0);
            }
        }
        return Math.Clamp(support, 0, 100);
    }
}
