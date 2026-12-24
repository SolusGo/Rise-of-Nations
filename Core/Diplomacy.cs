namespace Sovereign.Core;

public enum TreatyKind { NonAggression, MilitaryAccess, DefensiveAlliance, Tribute, WhitePeace }
public enum OfferState { Pending, Accepted, Rejected, Withdrawn, Expired }

public sealed class Relation
{
    public float Trust { get; set; }
    public float Grievance { get; set; }
    public float Fear { get; set; }
}

public sealed class TreatyOffer
{
    public int Id { get; set; }
    public int Proposer { get; set; }
    public int Receiver { get; set; }
    public TreatyKind Kind { get; set; }
    public int Duration { get; set; }
    public float Tribute { get; set; }
    public int UntilDay { get; set; }
    public OfferState Status { get; set; }
}

public sealed class Treaty
{
    public int Id { get; set; }
    public int Proposer { get; set; }
    public int Receiver { get; set; }
    public TreatyKind Kind { get; set; }
    public int Since { get; set; }
    public int Expires { get; set; }
    public int? Ended { get; set; }
    public float Tribute { get; set; }
    public float Arrears { get; set; }
    public int LastPaidDay { get; set; }
}

public sealed class War
{
    public int Id { get; set; }
    public int Declarer { get; set; }
    public int Defender { get; set; }
    public int Since { get; set; }
    public int? Ended { get; set; }
    public string Goal { get; set; } = "";
    public SortedSet<int> Attackers { get; set; } = [];
    public SortedSet<int> Defenders { get; set; } = [];
}

public sealed partial class Simulation
{
    public bool HasDiplomacy => State.World.Diplomacy;

    public static string TreatyName(TreatyKind kind) => kind switch
    {
        TreatyKind.NonAggression => "Non-aggression pact",
        TreatyKind.MilitaryAccess => "Military access",
        TreatyKind.DefensiveAlliance => "Defensive alliance",
        TreatyKind.WhitePeace => "White peace", _ => kind.ToString()
    };

    public Relation Attitude(int viewer, int other) => State.Relations.GetValueOrDefault($"{viewer}/{other}") ?? new Relation();

    public bool MayFight(int nation, int other) => nation != other && (!HasDiplomacy ||
        State.Wars.Values.Any(war => war.Ended is null && OnOppositeSides(war, nation, other)));

    public bool MayUseGate(int traveller, int owner) => traveller == owner || HasDiplomacy &&
        !MayFight(traveller, owner) && State.Treaties.Values.Any(agreement => agreement.Kind == TreatyKind.MilitaryAccess &&
            agreement.Proposer == traveller && agreement.Receiver == owner && Day < (agreement.Ended ?? agreement.Expires) + 4);

    public IEnumerable<Treaty> Agreements(int nation, int with) =>
        State.Treaties.Values.Where(t => SameParties(nation, with, t.Proposer, t.Receiver));

    private IEnumerable<Treaty> LiveTreaties(int nation, int with, TreatyKind type) =>
        Agreements(nation, with).Where(t => t.Kind == type && t.Ended is null && Day < t.Expires);

    public string? DeclareWar(int nation, int target, string goal, bool acceptPactBreach = false)
    {
        if (!HasDiplomacy || !ValidParties(nation, target) ||
            !KnowsNation(nation, target) && !(Tick == 0 && State.World.HostileStart))
            return "Make contact before declaring war";
        if (MayFight(nation, target)) return "Your nations are already at war";
        var pact = LiveTreaties(nation, target, TreatyKind.NonAggression).Concat(LiveTreaties(nation, target, TreatyKind.WhitePeace)).ToArray();
        if (pact.Length > 0 && !acceptPactBreach) return "Declaring war would break a non-aggression pact";
        var war = new War
        {
            Id = State.NextDiplomaticId++, Declarer = nation, Defender = target, Since = Day,
            Goal = string.IsNullOrWhiteSpace(goal) ? "Open conflict" : goal.Trim()[..Math.Min(80, goal.Trim().Length)],
            Attackers = [nation], Defenders = [target]
        };
        foreach (var ally in State.Nations.Where(n => n.Id != nation && n.Id != target))
        {
            if (LiveTreaties(target, ally.Id, TreatyKind.DefensiveAlliance).Any() &&
                !LiveTreaties(nation, ally.Id, TreatyKind.NonAggression).Any())
                war.Defenders.Add(ally.Id);
        }
        State.Wars.Add(war.Id, war);
        foreach (var agreement in State.Treaties.Values.Where(t => t.Ended is null &&
            OnOppositeSides(war, t.Proposer, t.Receiver)))
            agreement.Ended = Day;
        State.RoadRevision++;
        ChangeRelation(target, nation, pact.Length == 0 ? -18 : -38, pact.Length == 0 ? 22 : 38);
        RecordDiplomacy(nation, target, war.Id, pact.Length == 0 ? $"War declared. {war.Goal}" : $"Pact broken. {war.Goal}");
        return null;
    }

    public (TreatyOffer? Offer, string? Problem) ProposeTreaty(int proposer, int receiver, TreatyKind kind, int duration = 16,
        float tribute = 0)
    {
        if (!HasDiplomacy || !ValidParties(proposer, receiver) || !KnowsNation(proposer, receiver) ||
            !Enum.IsDefined(kind) || duration is < 1 or > 120 || !float.IsFinite(tribute) || tribute is < 0 or > 30 ||
            kind == TreatyKind.Tribute && tribute <= 0)
            return (null, "The parties or terms are invalid");
        if (MayFight(proposer, receiver) != (kind == TreatyKind.WhitePeace))
            return (null, kind == TreatyKind.WhitePeace ? "There is no war to resolve" : "Sign peace before proposing this agreement");
        if (State.DiplomaticOffers.Values.Any(o => o.Status == OfferState.Pending && o.Kind == kind &&
            SameParties(proposer, receiver, o.Proposer, o.Receiver)) ||
            LiveTreaties(proposer, receiver, kind).Any(t => kind != TreatyKind.MilitaryAccess || t.Proposer == proposer))
            return (null, "The agreement already exists or awaits a reply");
        var offer = new TreatyOffer { Id = State.NextDiplomaticId++, Proposer = proposer, Receiver = receiver, Kind = kind,
            Duration = duration, Tribute = kind == TreatyKind.Tribute ? tribute : 0, UntilDay = Day + 4 };
        State.DiplomaticOffers.Add(offer.Id, offer);
        Tell(receiver, $"{State.Nations[proposer].Name} proposed {TreatyName(kind).ToLowerInvariant()}.");
        return (offer, null);
    }

    public string? AnswerTreaty(int nation, int id, bool accept)
    {
        if (!State.DiplomaticOffers.TryGetValue(id, out var offer) || offer.Receiver != nation ||
            offer.Status != OfferState.Pending || offer.UntilDay <= Day)
            return "The offer has expired or is unavailable";
        if (!accept)
        {
            offer.Status = OfferState.Rejected;
            ChangeRelation(offer.Proposer, nation, -2, 1);
            RecordDiplomacy(nation, offer.Proposer, id, $"{TreatyName(offer.Kind)} declined");
            return null;
        }
        if (MayFight(offer.Proposer, nation) != (offer.Kind == TreatyKind.WhitePeace))
            return "The terms are incompatible with current relations";

        if (offer.Kind == TreatyKind.WhitePeace)
        {
            var wars = State.Wars.Values.Where(w => w.Ended is null && OnOppositeSides(w, offer.Proposer, nation)).ToArray();
            if (wars.Any(war => !SameParties(offer.Proposer, nation, war.Declarer, war.Defender)))
                return "Only the original parties can conclude this war";
            foreach (var war in wars)
            {
                foreach (int side in war.Attackers.Concat(war.Defenders))
                    foreach (var soldier in State.Citizens.Values.Where(c => c.Nation == side && c.Unit is not null))
                    {
                        soldier.Order = Order.Hold;
                        soldier.Path.Clear();
                        soldier.Waypoint = 0;
                        soldier.Orders.Clear();
                    }
                war.Ended = Day;
            }
        }
        offer.Status = OfferState.Accepted;
        var agreement = new Treaty
        {
            Id = offer.Id, Proposer = offer.Proposer, Receiver = offer.Receiver, Kind = offer.Kind, Since = Day,
            Expires = Day + offer.Duration, Tribute = offer.Tribute
        };
        State.Treaties.Add(id, agreement);
        State.RoadRevision++;
        ChangeRelation(offer.Proposer, nation, 8, -2);
        ChangeRelation(nation, offer.Proposer, 6, -2);
        RecordDiplomacy(offer.Proposer, nation, id, $"{TreatyName(agreement.Kind)} signed");
        return null;
    }

    public bool WithdrawOffer(int nation, int id)
    {
        if (!State.DiplomaticOffers.TryGetValue(id, out var offer) || offer.Proposer != nation ||
            offer.Status != OfferState.Pending) return false;
        offer.Status = OfferState.Withdrawn;
        return true;
    }

    public bool SendAid(int proposer, int receiver, float gold)
    {
        if (!HasDiplomacy || !ValidParties(proposer, receiver) || !KnowsNation(proposer, receiver) ||
            MayFight(proposer, receiver) || !float.IsFinite(gold) || gold is < 1 or > 100 ||
            State.Nations[proposer].Amount(Resource.Gold) < gold)
            return false;
        State.Nations[proposer].Spend(Resource.Gold, gold);
        State.Nations[receiver].Store(Resource.Gold, gold, float.PositiveInfinity);
        ChangeRelation(receiver, proposer, MathF.Sqrt(gold) * 2, -3);
        RecordDiplomacy(proposer, receiver, State.NextDiplomaticId++, $"{gold:0.#} gold sent as aid");
        return true;
    }

    public bool RevokeTreaty(int nation, int id)
    {
        if (!State.Treaties.TryGetValue(id, out var agreement) || agreement.Ended is not null ||
            nation != agreement.Proposer && nation != agreement.Receiver) return false;
        agreement.Ended = Day;
        int other = nation == agreement.Proposer ? agreement.Receiver : agreement.Proposer;
        ChangeRelation(other, nation, -12, 10);
        RecordDiplomacy(nation, other, id, $"{TreatyName(agreement.Kind)} revoked");
        State.RoadRevision++;
        return true;
    }

    public float TreatyWillingness(TreatyOffer offer)
    {
        var relation = Attitude(offer.Receiver, offer.Proposer);
        float support = 59 + relation.Trust * .56f - relation.Grievance * .38f + relation.Fear * .08f;
        if (offer.Kind is TreatyKind.MilitaryAccess or TreatyKind.DefensiveAlliance) support -= 14;
        if (offer.Kind == TreatyKind.Tribute) support -= offer.Tribute * 6;
        if (offer.Kind == TreatyKind.WhitePeace && State.Nations[offer.Receiver].MealCoverage < 1) support += 28;
        return Math.Clamp(support, 0, 100);
    }

    private void ReviewTreaties()
    {
        if (!HasDiplomacy) return;
        foreach (var offer in State.DiplomaticOffers.Values.Where(o => o.Status == OfferState.Pending).ToArray())
        {
            if (Day >= offer.UntilDay) offer.Status = OfferState.Expired;
            else if (State.Nations[offer.Receiver].Computer)
                AnswerTreaty(offer.Receiver, offer.Id, TreatyWillingness(offer) >= 50);
        }
        foreach (var treaty in State.Treaties.Values)
        {
            if (treaty.Kind == TreatyKind.MilitaryAccess && Day == (treaty.Ended ?? treaty.Expires) + 4)
                State.RoadRevision++;
            if (treaty.Ended is not null) continue;
            if (Day >= treaty.Expires)
            {
                treaty.Ended = Day;
                State.RoadRevision++;
                RecordDiplomacy(treaty.Proposer, treaty.Receiver, treaty.Id, $"{TreatyName(treaty.Kind)} expired");
                continue;
            }
            if (treaty.Kind != TreatyKind.Tribute || treaty.LastPaidDay == Day) continue;
            treaty.LastPaidDay = Day;
            var payer = State.Nations[treaty.Receiver];
            var receiver = State.Nations[treaty.Proposer];
            float due = treaty.Tribute + treaty.Arrears;
            float paid = Math.Min(due, payer.Amount(Resource.Gold));
            payer.Spend(Resource.Gold, paid);
            receiver.Store(Resource.Gold, paid, float.PositiveInfinity);
            treaty.Arrears = due - paid;
            if (treaty.Arrears > .001f)
            {
                ChangeRelation(treaty.Proposer, treaty.Receiver, -3, 2);
                RecordDiplomacy(treaty.Proposer, treaty.Receiver, treaty.Id, $"Tribute arrears {treaty.Arrears:0.##} gold");
            }
        }
        foreach (var nation in State.Nations.Where(n => n.Computer && Day >= 4 && Day % 9 == n.Id % 9))
        {
            var contact = State.Nations.Where(n => n.Id != nation.Id && KnowsNation(nation.Id, n.Id))
                .OrderBy(n => n.Capital.DistanceTo(nation.Capital)).ThenBy(n => n.Id).FirstOrDefault();
            if (contact is null) continue;
            if (MayFight(nation.Id, contact.Id))
            {
                if (nation.MealCoverage < .96f) ProposeTreaty(nation.Id, contact.Id, TreatyKind.WhitePeace);
            }
            else if (nation.Amount(Resource.Gold) > 15)
                ProposeTreaty(nation.Id, contact.Id, TreatyKind.NonAggression, 24);
        }
    }

    private void ChangeRelation(int viewer, int other, float trust, float grievance)
    {
        string key = $"{viewer}/{other}";
        if (!State.Relations.TryGetValue(key, out var attitude))
            State.Relations.Add(key, attitude = new Relation());
        attitude.Trust = Math.Clamp(attitude.Trust + trust, -100, 100);
        attitude.Grievance = Math.Clamp(attitude.Grievance + grievance, 0, 100);
    }

    private bool ValidParties(int a, int b) => a >= 0 && b >= 0 && a < State.Nations.Count && b < State.Nations.Count && a != b;
    private static bool SameParties(int a, int b, int first, int second) => a == first && b == second || a == second && b == first;
    private static bool OnOppositeSides(War war, int a, int b) =>
        war.Attackers.Contains(a) && war.Defenders.Contains(b) || war.Attackers.Contains(b) && war.Defenders.Contains(a);

    private void RecordDiplomacy(int nation, int other, int topic, string reason)
    {
        string name = State.Nations[nation].Name;
        Record(HistoricalEventKind.Diplomacy, nation, topic, name, State.Nations[nation].Capital, reason, other, witnesses: [nation, other]);
        Tell(nation, $"{reason}. {State.Nations[other].Name}.");
        Tell(other, $"{reason}. {name}.");
    }
}
