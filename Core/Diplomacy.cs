using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum TreatyKind { NonAggression, MilitaryAccess, DefensiveAlliance, Tribute, WhitePeace, Federation, ResearchPact, IronSupply, GrainSupply, FreightAccess, Reintegration, GrainRelief, Protectorate, Vassalage }
public enum OfferState { Pending, Accepted, Rejected, Withdrawn, Expired, Countered }
public sealed record SettlementPeaceTerms(int Town, bool Demilitarise, bool ProtectLocalFood, int? CedingNation = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Surrender { get; init; }
}

public sealed class Relation
{
    public float Trust { get; set; }
    public float Grievance { get; set; }
    public float Fear { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DiplomaticMemory? Memory { get; set; }
}

public sealed class TreatyOffer
{
    // Proposer and receiver are the legal parties. A counteroffer changes
    // who must sign, never who grants passage, pays or delivers goods.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int CounterOf { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int SupplyAgreement { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int RenewalOf { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int WithdrawalWar { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool ConditionalExit { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int SettlesWar { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool RequestedProtection { get; set; }
    [JsonIgnore] public int Awaiting => (CounterOf == 0) != RequestedProtection ? Receiver : Proposer;
    [JsonIgnore] public int SentBy => Awaiting == Receiver ? Proposer : Receiver;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public PartnershipAim? Aim { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ExtraGrainLots { get; set; }
    public int Id { get; set; }
    public int Proposer { get; set; }
    public int Receiver { get; set; }
    public TreatyKind Kind { get; set; }
    public int Duration { get; set; }
    public float Tribute { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int TariffPercent { get; set; }
    [JsonIgnore] public float NetPrice => Simulation.ShipmentPrice(Tribute, TariffPercent);
    public int UntilDay { get; set; }
    public OfferState Status { get; set; }
    public SettlementPeaceTerms? SettlementTerms { get; set; }
}

public sealed class Treaty
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public float Discontent { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int IndependenceDay { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ExtraGrainLots { get; set; }
    public int Id { get; set; }
    public int Proposer { get; set; }
    public int Receiver { get; set; }
    public TreatyKind Kind { get; set; }
    public int Since { get; set; }
    public int Expires { get; set; }
    public int? Ended { get; set; }
    public float Tribute { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int TariffPercent { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public float DutiesRetained { get; set; }
    [JsonIgnore] public float NetPrice => Simulation.ShipmentPrice(Tribute, TariffPercent);
    public float Arrears { get; set; }
    public int LastPaidDay { get; set; }
    public int ProposerYes { get; set; }
    public int ProposerNo { get; set; }
    public int ReceiverYes { get; set; }
    public int ReceiverNo { get; set; }
    public float ResearchShared { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool PreferSea { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int SeaDeliveries { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float AdvancePayment {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public int BondDay {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public int DepositDay {get;set;}
    [JsonIgnore] public float BalanceDue => Math.Max(0,NetPrice-AdvancePayment);
    public int LastDeliveryDay { get; set; }
    public float IronDelivered { get; set; }
    public float GrainDelivered { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? ReliefSettlement { get; set; }
    public SettlementPeaceTerms? SettlementTerms { get; set; }
}

public sealed class War
{
    public int Id { get; set; }
    public int Declarer { get; set; }
    public int Defender { get; set; }
    public int Since { get; set; }
    public int? Ended { get; set; }
    public string Goal { get; set; } = "";
    public int ObjectiveSite { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int PressuredTown { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int BlockadeShip { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ObjectiveHeldDays { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int NextPeaceOfferDay { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<int, WarAccount>? Accounts { get; set; }
    public float AttackerExhaustion { get; set; }
    public float DefenderExhaustion { get; set; }
    public SortedSet<int> Attackers { get; set; } = [];
    public SortedSet<int> Defenders { get; set; } = [];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<int, int>? Withdrawals { get; set; }
}

public sealed partial class Simulation
{
    public bool HasDiplomacy => State.World.Diplomacy;

    public static string TreatyName(TreatyKind kind) => kind switch
    {
        TreatyKind.NonAggression => "Non-aggression pact",
        TreatyKind.MilitaryAccess => "Military access",
        TreatyKind.DefensiveAlliance => "Defensive alliance",
        TreatyKind.Federation => "Federation charter",
        TreatyKind.ResearchPact => "Research partnership",
        TreatyKind.IronSupply => "Iron supply agreement",
        TreatyKind.GrainSupply => "Grain supply agreement",
        TreatyKind.FreightAccess => "Freight access",
        TreatyKind.Reintegration => "Reintegration charter",
        TreatyKind.Protectorate => "Protectorate",
        TreatyKind.Vassalage => "Vassalage",
        TreatyKind.GrainRelief => "Emergency grain relief",
        TreatyKind.WhitePeace => "White peace", _ => kind.ToString()
    };

    public static bool IsSupplyTreaty(TreatyKind kind) => kind is TreatyKind.IronSupply or TreatyKind.GrainSupply or TreatyKind.GrainRelief;

    // A state buyer withholds customs at settlement. Only the remainder
    // crosses the border. A zero rate preserves the original float exactly.
    public const int MaxTariff = 25;
    public static float ShipmentPrice(float quote, int tariffPercent) =>
        quote - quote * (Math.Clamp(tariffPercent, 0, MaxTariff) / 100f);

    private static bool ValidTariff(TreatyKind kind, int rate) =>
        rate == 0 || rate is > 0 and <= MaxTariff && kind is TreatyKind.IronSupply or TreatyKind.GrainSupply;

    public Relation Attitude(int viewer, int other) => State.Relations.GetValueOrDefault($"{viewer}/{other}") ?? new Relation();

    public bool MayFight(int nation, int other)
    {
        if (nation == other) return false;
        if (!HasDiplomacy) return true;
        foreach (var war in State.Wars.Values)
            if (war.Ended is null && OnOppositeSides(war, nation, other)) return true;
        return false;
    }

    // Keep historical queries on the complete archive. During one tick,
    // ended treaties cannot reopen and resolved offers cannot become pending.
    // Hold the objects themselves, so acceptance, cancellation and expiry
    // remain visible. Either collection can grow while the AI is planning.
    private Treaty[]? _tickTreaties;
    private TreatyOffer[]? _tickOffers;
    private int _treatyCount, _offerCount;

    private IEnumerable<Treaty> TreatyCandidates
    {
        get
        {
            if (!_inTick || State.Treaties.Count < 64) return State.Treaties.Values;
            if (_tickTreaties is null || _treatyCount != State.Treaties.Count)
            {
                _treatyCount = State.Treaties.Count;
                _tickTreaties = State.Treaties.Values.Where(t => t.Ended is null).ToArray();
            }
            return _tickTreaties;
        }
    }

    private IEnumerable<TreatyOffer> RecentOffers
    {
        get
        {
            if (!_inTick || State.DiplomaticOffers.Count < 64) return State.DiplomaticOffers.Values;
            if (_tickOffers is null || _offerCount != State.DiplomaticOffers.Count)
            {
                int cutoff = Day - 8;
                _offerCount = State.DiplomaticOffers.Count;
                _tickOffers = State.DiplomaticOffers.Values.Where(o => o.Status == OfferState.Pending || o.UntilDay > cutoff).ToArray();
            }
            return _tickOffers;
        }
    }

    private bool GatePassCurrent(Treaty pass) => pass.Kind == TreatyKind.MilitaryAccess &&
        Day < (pass.Ended ?? pass.Expires) + 4;

    // A gate check is needed by every land route, including a cache hit.
    // Retain treaty references only for the current tick. Ended agreements
    // still matter during withdrawal, and new agreements can join mid-tick.
    private readonly Dictionary<(int Traveller,int Owner),List<Treaty>> _gatePasses=[];
    private long _passTick=-1;
    private int _passCount;
    public bool MayUseGate(int traveller, int owner)
    {
        if(traveller==owner)return true;
        if(!HasDiplomacy)return false;
        if (!_inTick)
        {
            if (MayFight(traveller, owner)) return false;
            foreach (var agreement in State.Treaties.Values)
                if (agreement.Proposer == traveller && agreement.Receiver == owner && GatePassCurrent(agreement))
                    return true;
            return false;
        }
        if(_passTick!=Tick || _passCount!=State.Treaties.Count)
        {
            _gatePasses.Clear();
            foreach(var t in State.Treaties.Values)
            {
                if(t.Kind!=TreatyKind.MilitaryAccess || t.Ended is not null && !GatePassCurrent(t))continue;
                var key=(t.Proposer,t.Receiver);
                if(!_gatePasses.TryGetValue(key,out var passes))_gatePasses[key]=passes=[];
                passes.Add(t);
            }
            _passTick=Tick;
            _passCount=State.Treaties.Count;
        }
        if(!_gatePasses.TryGetValue((traveller,owner),out var permits))return false;
        foreach(var permit in permits)
            if(GatePassCurrent(permit))return !MayFight(traveller,owner);
        return false;
    }

    public IEnumerable<Treaty> Agreements(int nation, int with) =>
        State.Treaties.Values.Where(t => SameParties(nation, with, t.Proposer, t.Receiver));

    private IEnumerable<Treaty> ActiveAgreements(int nation, int with) =>
        TreatyCandidates.Where(t => SameParties(nation, with, t.Proposer, t.Receiver) && t.Ended is null && Day < t.Expires);

    private IEnumerable<Treaty> LiveTreaties(int nation, int with, TreatyKind type) =>
        ActiveAgreements(nation, with).Where(t => t.Kind == type);

    // Use the same conflicts of interest when estimating a coalition,
    // proposing a new defence agreement and actually calling allies.
    private bool CanAnswerDefence(int attacker, int defender, int ally) =>
        ally != attacker && ally != defender && !MayFight(defender, ally) && !ShareWarSide(attacker, ally) &&
        ProtectionOf(ally) is null && ProtectionOf(attacker)?.Proposer != ally &&
        !ActiveAgreements(attacker, ally).Any(t =>
            t.Kind is TreatyKind.NonAggression or TreatyKind.WhitePeace or TreatyKind.Federation) &&
        Population(ally) > 0;

    public TreatyKind[] WarPacts(int nation, int target) => ActiveAgreements(nation, target)
        .Where(t => t.Kind is TreatyKind.NonAggression or TreatyKind.WhitePeace or TreatyKind.Federation or TreatyKind.DefensiveAlliance)
        .Select(t => t.Kind).Distinct().Order().ToArray();

    // A forecast can only name a signatory the attacker has met. The
    // declaration itself calls every eligible ally, including unseen ones.
    public int[] KnownDefenders(int attacker, int target)
    {
        if (!HasDiplomacy || !ValidParties(attacker, target) || !KnowsNation(attacker, target)) return [];
        return TreatyCandidates.Where(t => t.Ended is null && Day < t.Expires &&
                (t.Kind == TreatyKind.DefensiveAlliance || IsProtection(t.Kind) && t.Receiver == target) &&
                (t.Proposer == target || t.Receiver == target))
            .Select(t => t.Proposer == target ? t.Receiver : t.Proposer).Distinct()
            .Where(ally => KnowsNation(attacker, ally) && CanAnswerDefence(attacker, target, ally))
            .Order().ToArray();
    }

    public string? DeclareWar(int nation, int target, string goal, bool acceptPactBreach = false)
    {
        if (!HasDiplomacy || !ValidParties(nation, target) ||
            !KnowsNation(nation, target) && !(Tick == 0 && State.World.HostileStart))
            return "Make contact before declaring war";
        if (Population(nation) == 0 || Population(target) == 0) return "Both sides need a living population";
        if (MayFight(nation, target)) return "Your nations are already at war";
        if (ShareWarSide(nation, target)) return "Your nations have active commitments on the same side of a war";
        if (ProtectionOf(nation) is not null) return "A protected nation must regain independence before declaring war.";
        var guarantee = ProtectionOf(target);
        bool contest = guarantee?.Proposer == nation;
        if (contest && (!acceptPactBreach || guarantee!.IndependenceDay <= Day))
            return "You cannot attack a protected country. Release it or respond to an independence petition.";
        var pact = WarPacts(nation, target);
        if (pact.Length > 0 && !acceptPactBreach) return $"Declaring war would break {string.Join(" and ", pact.Select(TreatyName))} terms";
        var war = new War
        {
            Id = State.NextDiplomaticId++, Declarer = nation, Defender = target, Since = Day,
            Goal = string.IsNullOrWhiteSpace(goal) ? "Open conflict" : goal.Trim()[..Math.Min(80, goal.Trim().Length)],
            Attackers = [nation], Defenders = [target]
        };
        foreach (var ally in State.Nations.Where(n => n.Id != nation && n.Id != target))
        {
            if (LiveTreaties(target, ally.Id, TreatyKind.DefensiveAlliance).Any() && CanAnswerDefence(nation, target, ally.Id))
                war.Defenders.Add(ally.Id);
        }
        if (guarantee is not null && !contest)
        {
            if (CanAnswerDefence(nation, target, guarantee.Proposer))
                war.Defenders.Add(guarantee.Proposer);
            else EndProtection(guarantee, "The protector failed to answer a defensive call.", breach: true);
        }
        war.Accounts = [];
        foreach (int id in war.Attackers.Concat(war.Defenders)) war.Accounts[id] = OpenWarAccount(id);
        State.Wars.Add(war.Id, war);
        foreach (var agreement in State.Treaties.Values.Where(t => t.Ended is null &&
            OnOppositeSides(war, t.Proposer, t.Receiver)))
            agreement.Ended = Day;
        State.RoadRevision++;
        bool breach = pact.Length > 0 || contest;
        ChangeRelation(target, nation, breach ? -38 : -18, breach ? 38 : 22,
            breach ? "Broke a pact and declared war" : "Declared war", fear: 8, breach: breach);
        foreach (int ally in war.Defenders)
            if (ally != target) ChangeRelation(target, ally, 12, -4, "Answered a defensive call");
        NotifyDefenders(war);
        RecordDiplomacy(nation, target, war.Id, breach ? $"Pact broken. {war.Goal}" : $"War declared. {war.Goal}");
        return null;
    }

    public int MaximumTerm(int owner,TreatyKind kind) =>
        HasAges && IsSupplyTreaty(kind) && (uint)owner<State.Nations.Count &&
        HasService(State.Nations[owner],"contracts") ? 180 : 120;

    public (TreatyOffer? Offer, string? Problem) ProposeTreaty(int proposer, int receiver, TreatyKind kind, int duration = 16,
        float tribute = 0, SettlementPeaceTerms? settlementTerms = null, int grainLots = 1, int tariffPercent = 0) =>
        SubmitTreaty(proposer, receiver, kind, duration, tribute, settlementTerms, grainLots, null, null, tariffPercent: tariffPercent);

    private (TreatyOffer? Offer, string? Problem) SubmitTreaty(int proposer, int receiver, TreatyKind kind, int duration,
        float tribute, SettlementPeaceTerms? settlementTerms, int grainLots, TreatyOffer? previous, Treaty? renewal,
        bool requestedProtection = false, int tariffPercent = 0, int withdrawalWar = 0)
    {
        if (!ValidTariff(kind, tariffPercent)) return (null, $"Only commercial grain and iron accept import tariffs of 0–{MaxTariff}%.");
        requestedProtection = previous?.RequestedProtection ?? requestedProtection;
        if (requestedProtection && !IsProtection(kind)) return (null, "Choose a form of protection.");
        if (grainLots is < 1 or > 7 || grainLots > 1 &&
            (HasLocalInventories || kind != TreatyKind.GrainSupply || ShipmentPrice(tribute, tariffPercent) < 4 * grainLots))
            return (null, "Bulk grain requires national stores and at least four gold after customs per six food");
        if (!HasDiplomacy || !ValidParties(proposer, receiver) ||
            !(requestedProtection ? KnowsNation(receiver, proposer) : KnowsNation(proposer, receiver)) ||
            !Enum.IsDefined(kind) || kind == TreatyKind.GrainRelief || duration < 1 || duration > MaximumTerm(proposer,kind) || !float.IsFinite(tribute) || tribute is < 0 or > 30 ||
            (kind is TreatyKind.Tribute or TreatyKind.Vassalage || IsSupplyTreaty(kind)) && tribute <= 0)
            return (null, "The parties or terms are invalid");
        withdrawalWar = previous?.WithdrawalWar ?? withdrawalWar;
        if (withdrawalWar != 0 && (kind != TreatyKind.WhitePeace || settlementTerms != null ||
            !WithdrawalOpen(proposer, receiver, withdrawalWar)))
            return (null, "This ally cannot leave separately. Check protection, occupation and overlapping wars.");
        if (kind == TreatyKind.WhitePeace && withdrawalWar == 0 && State.Wars.Values.Any(w => w.Ended == null &&
            OnOppositeSides(w, proposer, receiver) && !SameParties(proposer, receiver, w.Declarer, w.Defender)))
            return (null, "Only the original parties can settle the war. An ally can negotiate its own withdrawal.");
        if (Population(proposer) == 0 || Population(receiver) == 0) return (null, "Both parties need a living population");
        if (IsSupplyTreaty(kind) && HasLocalInventories && !CommercialPassage(receiver, proposer))
            return (null, "The seller needs an active access agreement into the buyer's territory");
        if (settlementTerms is not null && (kind != TreatyKind.WhitePeace || !ValidSettlementTerms(proposer, receiver, settlementTerms)))
            return (null, "The settlement clauses need a known inhabited town belonging to one of the original parties");
        if (ProtectionProblem(proposer, receiver, kind, out int settlementWar) is string restriction) return (null, restriction);
        if (previous is not null && previous.SettlesWar != settlementWar) return (null, "The original conflict has changed.");
        if (MayFight(proposer, receiver) != (kind == TreatyKind.WhitePeace || settlementWar != 0))
            return (null, kind == TreatyKind.WhitePeace ? "There is no war to resolve" : "Sign peace before proposing this agreement");
        if (kind == TreatyKind.Federation && (duration < 24 || FederationMembers(proposer).Contains(receiver)))
            return (null, "A charter needs at least 24 days and two separate federations or nations");
        if (kind == TreatyKind.Reintegration && ReintegrationProblem(proposer, receiver) is string problem)
            return (null, problem);
        if (RecentOffers.Any(o => o != previous && o.Status == OfferState.Pending && o.Kind == kind &&
            SameParties(proposer, receiver, o.Proposer, o.Receiver)) ||
            LiveTreaties(proposer, receiver, kind).Any(t => t != renewal &&
                (kind is not (TreatyKind.MilitaryAccess or TreatyKind.FreightAccess) || t.Proposer == proposer)))
            return (null, "The agreement already exists or awaits a reply");
        var offer = new TreatyOffer { Id = State.NextDiplomaticId++, Proposer = proposer, Receiver = receiver, Kind = kind,
            ConditionalExit = previous?.ConditionalExit ?? false,
            Duration = duration, SettlesWar = settlementWar, WithdrawalWar = withdrawalWar, RequestedProtection = requestedProtection, TariffPercent = tariffPercent,
            Tribute = kind is TreatyKind.Tribute or TreatyKind.Vassalage or TreatyKind.WhitePeace || IsSupplyTreaty(kind) ? tribute : 0,
            UntilDay = Math.Min(Day + (HasAges&&HasService(State.Nations[proposer],"heralds")?6:4), renewal?.Expires ?? int.MaxValue), SettlementTerms = settlementTerms,
            ExtraGrainLots = grainLots - 1, RenewalOf = renewal?.Id ?? 0, CounterOf = previous?.Id ?? 0, SupplyAgreement = previous?.SupplyAgreement ?? 0, Aim = previous?.Aim };
        State.DiplomaticOffers.Add(offer.Id, offer);
        if (previous is not null)
        {
            previous.Status = OfferState.Countered;
            RecordDiplomacy(offer.SentBy, offer.Awaiting, offer.Id, $"{TreatyName(kind)} counteroffer for {duration} days");
        }
        else if (withdrawalWar != 0)
            Tell(receiver, $"{State.Nations[proposer].Name} proposed a separate withdrawal from war #{withdrawalWar}.");
        else if (requestedProtection)
            Tell(proposer, $"{State.Nations[receiver].Name} has requested {TreatyName(kind).ToLowerInvariant()}.");
        else if (renewal is not null)
            Tell(receiver, $"{State.Nations[proposer].Name} proposed extending {TreatyName(kind).ToLowerInvariant()} by {duration} days.");
        else if (settlementTerms is not { Surrender: true })
            Tell(receiver, $"{State.Nations[proposer].Name} proposed {TreatyName(kind).ToLowerInvariant()}.");
        return (offer, null);
    }

    public string? AnswerTreaty(int nation, int id, bool accept)
    {
        if (!State.DiplomaticOffers.TryGetValue(id, out var offer) || offer.Awaiting != nation ||
            offer.Status != OfferState.Pending || offer.UntilDay <= Day)
            return "The offer has expired or is unavailable";
        if (!CurrentFreightOffer(offer))
        {
            offer.Status = OfferState.Expired;
            return "The supply agreement no longer needs this offer.";
        }
        if (Population(offer.Proposer) == 0 || Population(offer.Receiver) == 0)
        {
            offer.Status = OfferState.Expired;
            return "A party no longer has a living population";
        }
        if (!accept)
        {
            offer.Status = OfferState.Rejected;
            ChangeRelation(offer.SentBy, nation, -2, 1, $"{TreatyName(offer.Kind)} declined");
            RecordDiplomacy(nation, offer.SentBy, id, offer.SettlementTerms is { Surrender: true } ?
                "Surrender demand refused" : $"{TreatyName(offer.Kind)} declined");
            return null;
        }
        // The signature above is from the responder. Execute the original
        // contract direction, including votes and one-time peace payments.
        nation = offer.Receiver;
        if (!ValidTariff(offer.Kind, offer.TariffPercent)) return "Invalid customs terms.";
        if (!CurrentProtectionOffer(offer) || !ValidWithdrawal(offer)) return "The diplomatic obligations or war have changed. Review the terms.";
        if (MayFight(offer.Proposer, nation) != (offer.Kind == TreatyKind.WhitePeace || offer.SettlesWar != 0))
            return "The terms are incompatible with current relations";
        if (IsSupplyTreaty(offer.Kind) && HasLocalInventories && !CommercialPassage(offer.Receiver, offer.Proposer))
            return "The seller's access agreement has expired";
        if (offer.RenewalOf != 0)
        {
            if (!CurrentRenewal(offer, out var treaty)) return "The original agreement is no longer available";
            treaty.Expires += offer.Duration;
            offer.Status = OfferState.Accepted;
            RecordDiplomacy(offer.Proposer, nation, treaty.Id, $"{TreatyName(offer.Kind)} extended by {offer.Duration} days");
            return null;
        }
        (int Yes, int No) first = default, second = default;
        if (offer.Kind is TreatyKind.Federation or TreatyKind.Reintegration)
        {
            if (offer.Kind == TreatyKind.Federation && FederationMembers(offer.Proposer).Any(a => FederationMembers(nation).Any(b => MayFight(a, b))))
                return "Resolve wars between prospective members before ratification";
            if (offer.Kind == TreatyKind.Reintegration && ReintegrationProblem(offer.Proposer, nation) is string problem)
                return problem;
            first = FederationVote(offer.Proposer, nation);
            second = FederationVote(nation, offer.Proposer);
            if (!Ratified(first) || !Ratified(second))
            {
                offer.Status = OfferState.Rejected;
                string result = $"Charter rejected · votes {first.Yes}–{first.No} and {second.Yes}–{second.No}";
                RecordDiplomacy(offer.Proposer, nation, id, result);
                return result;
            }
        }

        if (offer.Kind == TreatyKind.WhitePeace)
        {
            var wars = State.Wars.Values.Where(w => w.Ended is null && OnOppositeSides(w, offer.Proposer, nation)).ToArray();
            if (offer.WithdrawalWar == 0 && wars.Any(war => !SameParties(offer.Proposer, nation, war.Declarer, war.Defender)))
                return "Only the original parties can conclude this war";
            if (State.Nations[offer.Proposer].Amount(Resource.Gold) < offer.Tribute)
                return "The proposing treasury cannot cover the peace payment";
            if (offer.SettlementTerms is SettlementPeaceTerms terms && !ValidSettlementTerms(offer.Proposer, nation, terms))
                return "The settlement clauses no longer match a viable town";
            if (offer.Tribute > 0)
            {
                State.Nations[offer.Proposer].Spend(Resource.Gold, offer.Tribute);
                State.Nations[nation].Store(Resource.Gold, offer.Tribute, float.PositiveInfinity);
            }
            if (offer.WithdrawalWar != 0)
            {
                var conflict = State.Wars[offer.WithdrawalWar];
                ReleaseIntervention(conflict, conflict.Declarer == offer.Proposer ? nation : offer.Proposer);
            }
            else foreach (var war in wars) ConcludeWar(war);
        }
        if (offer.SettlesWar != 0) ConcludeWar(State.Wars[offer.SettlesWar]);
        offer.Status = OfferState.Accepted;
        var agreement = new Treaty
        {
            Id = offer.Id, Proposer = offer.Proposer, Receiver = offer.Receiver, Kind = offer.Kind, Since = Day,
            Expires = Day + offer.Duration, Tribute = offer.Tribute, ExtraGrainLots = offer.ExtraGrainLots,
            TariffPercent = offer.TariffPercent,
            ProposerYes = first.Yes, ProposerNo = first.No, ReceiverYes = second.Yes, ReceiverNo = second.No,
            SettlementTerms = offer.SettlementTerms
        };
        State.Treaties.Add(id, agreement);
        if (offer.Kind == TreatyKind.Reintegration)
        {
            var successor = ReintegratingNation(offer.Proposer, nation)!;
            Reintegrate(successor, State.Nations[successor.OriginNation!.Value]);
        }
        if (agreement.SettlementTerms is SettlementPeaceTerms settlement)
        {
            var town = State.Settlements[settlement.Town];
            if (settlement.CedingNation is int ceding)
                CedeSettlement(town, ceding == nation ? offer.Proposer : nation);
            if (town.OccupyingNation == nation || town.OccupyingNation == offer.Proposer)
            {
                town.OccupyingNation = null;
                town.OccupationDays = 0;
            }
            if (settlement.ProtectLocalFood)
            {
                town.FoodCharterDay = Day;
                town.Priority = LocalPriority.Food;
            }
            EnforceDemilitarisation(agreement);
            RecordDiplomacy(offer.Proposer, nation, agreement.Id, settlement.Surrender ?
                $"{town.Name} surrendered under negotiated terms" : $"Settlement terms signed for {town.Name}");
        }
        if (agreement.Kind == TreatyKind.MilitaryAccess) State.RoadRevision++;
        string signed = offer.WithdrawalWar != 0 ? $"Separate truce signed for war #{offer.WithdrawalWar}" :
            $"{TreatyName(agreement.Kind)} signed";
        ChangeRelation(offer.Proposer, nation, 8, -2, signed);
        ChangeRelation(nation, offer.Proposer, 6, -2, signed);
        string payment = offer.Kind == TreatyKind.WhitePeace && offer.Tribute > 0 ? $" with {offer.Tribute:0.#} gold in reparations" : "";
        if (offer.TariffPercent > 0)
            payment = $" · {offer.TariffPercent}% import tariff · seller receives {offer.NetPrice:0.####} gold per delivery";
        if (agreement.SettlementTerms is not { Surrender: true })
            RecordDiplomacy(offer.Proposer, nation, id, signed + payment);
        return null;
    }

    public bool WithdrawOffer(int nation, int id)
    {
        if (!State.DiplomaticOffers.TryGetValue(id, out var offer) || offer.SentBy != nation ||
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
        ChangeRelation(receiver, proposer, MathF.Sqrt(gold) * 2, -3, $"Received {gold:0.#} gold in aid");
        RecordDiplomacy(proposer, receiver, State.NextDiplomaticId++, $"{gold:0.#} gold sent as aid");
        return true;
    }

    public bool RevokeTreaty(int nation, int id)
    {
        if (!State.Treaties.TryGetValue(id, out var agreement) || agreement.Ended is not null ||
            nation != agreement.Proposer && nation != agreement.Receiver) return false;
        if (IsProtection(agreement.Kind))
        {
            if (nation != agreement.Proposer || agreement.Expires <= Day) return false;
            EndProtection(agreement, "The protector granted release.");
            return true;
        }
        agreement.Ended = Day;
        int other = nation == agreement.Proposer ? agreement.Receiver : agreement.Proposer;
        ChangeRelation(other, nation, -12, 10, $"{TreatyName(agreement.Kind)} revoked");
        RecordDiplomacy(nation, other, id, $"{TreatyName(agreement.Kind)} revoked");
        if (agreement.Kind == TreatyKind.MilitaryAccess) State.RoadRevision++;
        return true;
    }

    public float TreatyWillingness(TreatyOffer offer)
    {
        if (offer.Kind == TreatyKind.Reintegration)
            return ReintegrationProblem(offer.Proposer, offer.Receiver) is null &&
                Ratified(FederationVote(offer.Proposer, offer.Receiver)) && Ratified(FederationVote(offer.Receiver, offer.Proposer)) ? 100 : 0;
        var relation = Attitude(offer.Receiver, offer.Proposer);
        if (IsProtection(offer.Kind)) return ProtectionWillingness(offer, relation);
        int preferences = PoliticalIdentity.TreatyPreference(State.Nations[offer.Receiver], State.Nations[offer.Proposer], offer.Kind);
        if (IsSupplyTreaty(offer.Kind))
        {
            bool saleable = offer.Kind == TreatyKind.IronSupply ? State.Nations[offer.Receiver].Amount(Resource.Iron) >= 6 :
                FoodDays(offer.Receiver, Population(offer.Receiver)) >= 7;
            if ((HasLocalInventories && !CommercialPassage(offer.Receiver, offer.Proposer)) || !saleable ||
                State.Nations[offer.Proposer].Amount(Resource.Gold) < offer.NetPrice) return 0;
            if (offer.ExtraGrainLots > 0 && (HasLocalInventories || !CanExportGrain(offer.Receiver, 6 * (1 + offer.ExtraGrainLots))))
                return 0;
            float price = offer.NetPrice / (1 + offer.ExtraGrainLots);
            return Math.Clamp(54 + relation.Trust * .4f - relation.Grievance * .5f + (price - 3) * 3 + preferences, 0, 100);
        }
        float support = 59 + relation.Trust * .56f - relation.Grievance * .38f + relation.Fear * .08f;
        if (offer.Kind is TreatyKind.NonAggression or TreatyKind.Federation &&
            State.Nations[offer.Receiver].Demand is BorderDemand demand && demand.Target == offer.Proposer) support -= 24;
        if (offer.Kind is TreatyKind.MilitaryAccess or TreatyKind.DefensiveAlliance) support -= 14;
        if (offer.Kind == TreatyKind.DefensiveAlliance && ProvenPact(offer.Receiver, offer.Proposer, relation))
            support += 2;
        if (offer.Kind == TreatyKind.Federation) support -= 30;
        if (offer.Kind == TreatyKind.ResearchPact) support -= 8;
        if (offer.Kind == TreatyKind.Tribute) support -= offer.Tribute * 6;
        if (offer.Kind == TreatyKind.WhitePeace && State.Nations[offer.Receiver].MealCoverage < 1) support += 28;
        if (offer.Kind == TreatyKind.WhitePeace)
        {
            if (!ValidWithdrawal(offer) || State.Nations[offer.Proposer].Amount(Resource.Gold) < offer.Tribute) return 0;
            if (offer.WithdrawalWar != 0)
            {
                var front = State.Wars[offer.WithdrawalWar];
                if (offer.Receiver == front.Declarer) support += 12;
                else
                {
                    var ally = State.Nations[offer.Receiver];
                    support += ally.MealCoverage < .8f ? 20 : -Math.Clamp(Attitude(ally.Id, front.Defender).Trust * .5f, 5, 25);
                }
            }
            float exhaustion = State.Wars.Values.Where(war => war.Ended is null && OnOppositeSides(war, offer.Proposer, offer.Receiver))
                .Select(war => war.Attackers.Contains(offer.Receiver) ? war.AttackerExhaustion : war.DefenderExhaustion)
                .DefaultIfEmpty().Max();
            support += exhaustion * .35f + offer.Tribute * .5f;
            if (offer.SettlementTerms is { Surrender: true } capitulation)
            {
                if (!ValidSettlementTerms(offer.Proposer, offer.Receiver, capitulation)) return 0;
                var besieged = State.Settlements[capitulation.Town];
                support += Occupant(besieged) == offer.Proposer ? 15 : -12;
                if (besieged.Happiness < 45) support += 10;
            }
            if (State.Wars.Values.Any(war => war.Ended is null && war.Declarer == offer.Proposer &&
                    war.Defender == offer.Receiver && war.ObjectiveHeldDays >= DaysToHoldObjective))
                support += 30;
            if (offer.SettlementTerms is { CedingNation: int ceding } terms)
            {
                if (!ValidSettlementTerms(offer.Proposer, offer.Receiver, terms)) return 0;
                var town = State.Settlements[terms.Town];
                if (ceding == offer.Receiver)
                    support -= Math.Max(12, 25 + Math.Min(24, town.Residents) - exhaustion * .2f -
                        (Occupant(town) == offer.Proposer ? 28 : 0));
                else support += 15;
            }
        }
        return Math.Clamp(support + preferences, 0, 100);
    }

    private void ReviewTreaties() { foreach (var _ in TreatyReviewSteps()) { } }

    private IEnumerable<byte> TreatyReviewSteps()
    {
        if (!HasDiplomacy) yield break;
        ReviewDiplomaticMemory();
        if (SliceDue) yield return 0;
        // Keep the original set of parties for this review. Population()
        // itself switches back to live counts if a treaty moves residents.
        var populated = _policyPopulation is null
            ? State.Citizens.Values.Where(person => person.Health > 0).Select(person => person.Nation).ToHashSet()
            : State.Nations.Where(n => Population(n.Id) > 0).Select(n => n.Id).ToHashSet();
        foreach (var war in State.Wars.Values.Where(war => war.Ended is null &&
                     (!populated.Contains(war.Declarer) || !populated.Contains(war.Defender))))
        {
            ConcludeWar(war);
            int vanished = populated.Contains(war.Declarer) ? war.Defender : war.Declarer;
            RecordDiplomacy(war.Declarer, war.Defender, war.Id, $"Hostilities ended after {State.Nations[vanished].Name} lost its last resident");
        }
        foreach (var offer in RecentOffers.Where(o => o.Status == OfferState.Pending).ToArray())
        {
            if (SliceDue) yield return 0;
            if (Day >= offer.UntilDay || !populated.Contains(offer.Proposer) || !populated.Contains(offer.Receiver) ||
                offer.RenewalOf != 0 && !CurrentRenewal(offer, out _) || !CurrentFreightOffer(offer) || !CurrentProtectionOffer(offer) || !ValidWithdrawal(offer) ||
                offer.Kind == TreatyKind.WhitePeace && !MayFight(offer.Proposer, offer.Receiver) ||
                offer.SettlementTerms is { Surrender: true } demand && !ValidSettlementTerms(offer.Proposer, offer.Receiver, demand))
                offer.Status = OfferState.Expired;
            else if (State.Nations[offer.Awaiting].Computer)
            {
                bool accept = offer.CounterOf != 0 ? AcceptCounter(offer) :
                    TreatyWillingness(offer) >= 50 || offer.Kind == TreatyKind.Federation &&
                        Ratified(FederationVote(offer.Receiver, offer.Proposer));
                if (accept || !NegotiatePrice(offer)) AnswerTreaty(offer.Awaiting, offer.Id, accept);
            }
        }
        foreach (var treaty in State.Treaties.Values)
        {
            if (treaty.Kind == TreatyKind.MilitaryAccess && Day == (treaty.Ended ?? treaty.Expires) + 4)
                State.RoadRevision++;
            if (treaty.Ended is not null) continue;
            if (SliceDue) yield return 0;
            bool lostParty = !populated.Contains(treaty.Proposer) || !populated.Contains(treaty.Receiver);
            if (Day >= treaty.Expires || lostParty)
            {
                treaty.Ended = Day;
                if (!lostParty && treaty.Kind is TreatyKind.NonAggression or TreatyKind.DefensiveAlliance)
                {
                    string fulfilled = $"{TreatyName(treaty.Kind)} honoured";
                    ChangeRelation(treaty.Proposer, treaty.Receiver, 2, -1, fulfilled);
                    ChangeRelation(treaty.Receiver, treaty.Proposer, 2, -1, fulfilled);
                }
                if (treaty.Kind == TreatyKind.MilitaryAccess) State.RoadRevision++;
                RecordDiplomacy(treaty.Proposer, treaty.Receiver, treaty.Id, lostParty
                    ? $"{TreatyName(treaty.Kind)} ended after a party lost its last resident" : $"{TreatyName(treaty.Kind)} expired");
                continue;
            }
            if (treaty.LastPaidDay == Day) continue;
            if (IsProtection(treaty.Kind))
            {
                treaty.LastPaidDay = Day;
                ReviewProtection(treaty);
                if (treaty.Ended is not null || treaty.Kind != TreatyKind.Vassalage) continue;
            }
            if (IsSupplyTreaty(treaty.Kind))
            {
                SettleSupply(treaty);
                continue;
            }
            if (treaty.Kind is not (TreatyKind.Tribute or TreatyKind.Vassalage)) continue;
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
                ChangeRelation(treaty.Proposer, treaty.Receiver, -3, 2, "Tribute in arrears");
                RecordDiplomacy(treaty.Proposer, treaty.Receiver, treaty.Id, $"Tribute arrears {treaty.Arrears:0.##} gold");
            }
        }
        if (SliceDue) yield return 0;
        ReviewTradeAccess();
        ReviewWarExhaustion();
        foreach (var peace in TreatyCandidates.Where(treaty => treaty.Ended is null && Day < treaty.Expires &&
                     treaty.SettlementTerms is { Demilitarise: true }))
            EnforceDemilitarisation(peace);
        if (SliceDue) yield return 0;
        ReviewStrategicWars();
        foreach (var successor in State.Nations.Where(nation => nation.Computer && nation.OriginNation.HasValue &&
                     nation.AbsorbedBy is null && Day % 12 == nation.Id % 12 &&
                     nation.Strategy is { Goal: StrategicGoal.Survival or StrategicGoal.Rebuilding }))
        {
            int parent = successor.OriginNation!.Value;
            if (ReintegrationProblem(successor.Id, parent) is null && Ratified(FederationVote(successor.Id, parent)) &&
                Ratified(FederationVote(parent, successor.Id))) ProposeTreaty(successor.Id, parent, TreatyKind.Reintegration);
        }
        if (SliceDue) yield return 0;
        ReviewFoodImports(State.Nations, populated);
        foreach (var nation in State.Nations.Where(n => n.Computer && populated.Contains(n.Id) && n.Demand is null && Day >= 4 && Day % 9 == n.Id % 9))
        {
            if (SliceDue) yield return 0;
            SeekPartnership(nation, populated);
        }
    }

    private bool ValidSettlementTerms(int proposer, int receiver, SettlementPeaceTerms terms) =>
        State.Settlements.TryGetValue(terms.Town, out var town) && town.AbandonedDay is null && town.Residents > 0 &&
        (town.Nation == proposer || town.Nation == receiver) && (!terms.ProtectLocalFood || !town.Capital) &&
        (town.Nation == proposer || VisibilityAt(proposer, town.Center) == Sight.Visible) &&
        (!terms.Surrender || town.Nation == receiver && terms == SurrenderTerms(proposer, town.Id)) &&
        (terms.CedingNation is null || terms.CedingNation == town.Nation && CanCedeSettlement(town));

    private bool Demilitarised(int nation, Point position) => TreatyCandidates.Any(treaty =>
        treaty.Ended is null && Day < treaty.Expires && (treaty.Proposer == nation || treaty.Receiver == nation) &&
        treaty.SettlementTerms is { Demilitarise: true } terms && State.Settlements.TryGetValue(terms.Town, out var town)
        && town.Center.DistanceTo(position) < 16);

    private void ReviewFoodImports(IEnumerable<Nation> buyers, HashSet<int> populated, int? shortageParent = null)
    {
        foreach (var buyer in buyers.Where(nation => nation.Computer && FoodPressure(nation, Population(nation.Id)) &&
                     nation.Amount(Resource.Gold) >= 12))
        {
            int count = Population(buyer.Id);
            bool emergency = !HasLocalInventories && count >= 60 && FoodDays(buyer.Id, count) < 2 &&
                buyer.Amount(Resource.Gold) >= Math.Max(90, count * Rules.DailyWage * 2);
            if (!emergency && Day % 4 != buyer.Id % 4) continue;
            int lots = 1, solicit = 1;
            HashSet<int>? unavailable = null;
            if (emergency)
            {
                // New offers are decided tomorrow. Replace expiring shipments
                // using only our own delivery records and known contacts.
                float expiring = 0;
                int continuing = 0, pending = 0;
                unavailable = [];
                // Both parties just shared the same failed harvest. Seek outside help first.
                if (shortageParent.HasValue) unavailable.Add(shortageParent.Value);
                foreach (var contract in State.Treaties.Values)
                {
                    if (contract.Kind != TreatyKind.GrainSupply) continue;
                    if (contract.Ended is null && contract.Expires > Day)
                    {
                        if (contract.Proposer == buyer.Id) unavailable.Add(contract.Receiver);
                        if (contract.Receiver == buyer.Id) unavailable.Add(contract.Proposer);
                    }
                    if (contract.Proposer != buyer.Id) continue;
                    if (contract.Ended is null && contract.Expires > Day + 1) continuing++;
                    else if (contract.LastDeliveryDay == Day - 1) expiring += SupplyCargo(contract).Quantity;
                }
                foreach (var offer in RecentOffers)
                {
                    if (offer.Kind != TreatyKind.GrainSupply || offer.Proposer != buyer.Id) continue;
                    if (offer.Status == OfferState.Pending) pending++;
                    if (offer.UntilDay > Day - 3) unavailable.Add(offer.Receiver);
                }
                int slots = 3 - continuing - pending;
                if (slots <= 0) continue;
                float unmet = count * Rules.Meal * 1.12f - buyer.Production[(int)Resource.Food] + expiring;
                if (unmet <= 0) continue;
                solicit = Math.Min(slots, Math.Max(1, (int)MathF.Ceiling(unmet / 42)));
                lots = Math.Clamp((int)MathF.Ceiling(unmet / (6 * solicit)), 1, 7);
            }
            SeekGrainSuppliers(buyer, populated, unavailable, emergency, lots, solicit);
        }
    }

    private void EnforceDemilitarisation(Treaty treaty)
    {
        if (treaty.SettlementTerms is not { Demilitarise: true } terms ||
            !State.Settlements.TryGetValue(terms.Town, out var town)) return;
        foreach (int side in new[] { treaty.Proposer, treaty.Receiver })
        {
            var units = State.Citizens.Values.Where(person => person.Nation == side && person.Unit is not null &&
                    person.Health > 0 && person.Embarked == 0 && person.Position.DistanceTo(town.Center) < 16 &&
                    (!person.Moving || person.OrderPoint.DistanceTo(town.Center) < 16))
                .Select(person => person.Id).ToArray();
            if (units.Length == 0) continue;
            Point marshal = State.Nations[side].Capital;
            if (Demilitarised(side, marshal))
            {
                var grounds = Enumerable.Range(0, 12).Select(index => town.Center + Point.Polar(index * MathF.Tau / 12, 22))
                    .Where(point => Terrain.Walkable(point) && !Demilitarised(side, point)).OrderBy(point => point.DistanceTo(marshal)).ToArray();
                if (grounds.Length == 0) continue;
                marshal = grounds[0];
            }
            Command(side, units, Order.Move, marshal, Formation.Column);
        }
    }

    private bool ShareWarSide(int first, int second) => State.Wars.Values.Any(war => war.Ended is null &&
        (war.Attackers.Contains(first) && war.Attackers.Contains(second) || war.Defenders.Contains(first) && war.Defenders.Contains(second)));

    private void SettleSupply(Treaty treaty)
    {
        treaty.LastPaidDay = Day;
        if (MayFight(treaty.Proposer, treaty.Receiver) || EmbargoApplies(treaty)) return;
        if (HasLocalInventories)
        {
            DispatchCommercialCargo(treaty);
            return;
        }
        var (material, shipment) = SupplyCargo(treaty);
        var buyer = State.Nations[treaty.Proposer];
        var seller = State.Nations[treaty.Receiver];
        float capacity = Storage(buyer.Id, material);
        if (treaty.ExtraGrainLots > 0 && !CanExportGrain(seller.Id, shipment)) return;
        if (buyer.Amount(Resource.Gold) < treaty.BalanceDue || !CommercialSurplus(seller.Id, material, shipment) ||
            capacity - buyer.Amount(material) < shipment) return;
        if (HasFood && material == Resource.Food)
        {
            if(FoodSpace(buyer.Id,0)<shipment)return;
            var cargo=PackFood(seller.Id,0,shipment);
            seller.Spend(material,shipment);
            foreach(var lot in cargo)
                CreditFood(buyer.Id,0,lot.Kind,lot.Amount,lot.Freshness,lot.Origin,false);
            FoodPlan(buyer.Id).Imports+=shipment;
            FoodPlan(seller.Id).Exports+=shipment;
        }
        else
        {
            seller.Spend(material, shipment);
            buyer.Store(material, shipment, capacity);
        }
        PayForShipment(treaty);
        RecordSupplyDelivery(treaty, material, shipment);
    }

    // Only the selling country's own reserve is shown. This checks today's
    // food conditions, not the buyer's money, storage, access or transport.
    public (float Food, float Required, bool Ready, bool MealsShort) GrainExportReserve(int seller, int extraLots)
    {
        float shipment = 6 * (1 + extraLots);
        int residents = Population(seller);
        var nation = State.Nations[seller];
        bool bulk = extraLots > 0;
        float required = Math.Max(2 * shipment, bulk ? 7 * residents * Rules.Meal + shipment : 5 * residents * Rules.Meal);
        bool ready = CommercialSurplus(seller, Resource.Food, shipment) && (!bulk || CanExportGrain(seller, shipment));
        return (nation.Amount(Resource.Food), required, ready, bulk && nation.MealCoverage < .99f);
    }

    private bool CanExportGrain(int seller, float quantity)
    {
        var country = State.Nations[seller];
        return country.MealCoverage >= .99f && country.Amount(Resource.Food) - quantity >=
            7 * Population(seller) * Rules.Meal;
    }

    private void ReviewWarExhaustion()
    {
        var wars = State.Wars.Values.Where(war => war.Ended is null).ToArray();
        if (wars.Length == 0) return;
        var deaths = new Dictionary<int, int>();
        for (int i = State.History.Count - 1; i >= 0 && State.History[i].Day >= Day - 1; i--)
        {
            var entry = State.History[i];
            if (entry.Day == Day - 1 && entry.Kind == HistoricalEventKind.Death)
                deaths[entry.Nation] = deaths.GetValueOrDefault(entry.Nation) + 1;
        }

        foreach (var war in wars)
        {
            war.AttackerExhaustion = Accumulate(war, war.AttackerExhaustion, war.Attackers);
            war.DefenderExhaustion = Accumulate(war, war.DefenderExhaustion, war.Defenders);
            ReviewWarObjective(war);
            ReviewInterventions(war);
            AssessPeace(war.Declarer, war.Defender, war.AttackerExhaustion);
            AssessPeace(war.Defender, war.Declarer, war.DefenderExhaustion);

            void AssessPeace(int nation, int partner, float exhaustion)
            {
                var state = State.Nations[nation];
                bool lostFleet = nation == war.Declarer && FleetUnfit(war);
                bool objectiveGone = nation == war.Declarer && war.ObjectiveSite != 0 &&
                    (KnownForeignStructure(nation, war.ObjectiveSite) is not { Complete: true } objective ||
                        objective.Nation != war.Defender || Day - objective.SeenDay > Rules.Conflict.IntelligenceDays);
                if (state.Computer && (lostFleet || objectiveGone)) RecallBlockade(war);
                bool seekExit = nation == war.Declarer && (lostFleet || objectiveGone ||
                    war.ObjectiveHeldDays >= DaysToHoldObjective || FrontierRelieved(war));
                // Only the occupier of a visible capital can seek imposed
                // tribute here. The other government still has to sign.
                if (state.Computer && war.PressuredTown == 0 && exhaustion < 30 && Day >= war.NextPeaceOfferDay && Day >= war.Since + 4 &&
                    state.Strategy?.Goal == StrategicGoal.RegionalDominance &&
                    State.Settlements.Values.Any(t => t.Capital && t.Nation == partner &&
                        VisibilityAt(nation, t.Center) == Sight.Visible && Occupant(t) == nation) &&
                    ProposeTreaty(nation, partner, TreatyKind.Vassalage, 24, 2).Offer is not null)
                {
                    war.NextPeaceOfferDay = Day + 5;
                    return;
                }
                if (state.Computer && Day >= war.NextPeaceOfferDay && (exhaustion >= 45 || state.MealCoverage < .88f || seekExit) &&
                    ProposeTreaty(nation, partner, TreatyKind.WhitePeace, 20).Offer is not null)
                    war.NextPeaceOfferDay = Day + 5;
            }
        }

        float Accumulate(War war, float current, SortedSet<int> side) => Math.Clamp(current + .8f + side.Average(id =>
            (war.Accounts?.GetValueOrDefault(id) is { } account && account.LastDay == Day ? account.DailyPressure : 0) +
            2f * deaths.GetValueOrDefault(id) + 6 * (1 - State.Nations[id].MealCoverage) +
            (State.Nations[id].Amount(Resource.Gold) < 10 ? 1.5f : 0)), 0, 100);
    }

    public (int Yes, int No) FederationVote(int nation, int partner)
    {
        var relation = Attitude(nation, partner);
        float foundation = 48 + relation.Trust * .49f - relation.Grievance * .52f +
            (LiveTreaties(nation, partner, TreatyKind.NonAggression).Any() ? 9 : 0) +
            (LiveTreaties(nation, partner, TreatyKind.DefensiveAlliance).Any() ? 8 : 0);
        int yes = 0, no = 0;
        foreach (var citizen in CouncilVoters(nation))
        {
            float interest = Interest(citizen) is PoliticalInterest.Commerce or PoliticalInterest.Scholarship ? 7 : 0;
            float sentiment = foundation + interest + (citizen.Happiness - 63) * .25f + RandomInt(citizen.Id + partner * 2917, 17) - 8;
            if (sentiment >= 54) yes++;
            else no++;
        }
        return (yes, no);
    }

    private static bool Ratified((int Yes, int No) vote) => vote.Yes > 0 && vote.Yes * 5 >= (vote.Yes + vote.No) * 3;

    public HashSet<int> FederationMembers(int nation)
    {
        var charter = TreatyCandidates.Where(t => t.Kind == TreatyKind.Federation && t.Ended is null && Day < t.Expires).ToArray();
        var members = new HashSet<int> { nation };
        var queue = new Queue<int>();
        queue.Enqueue(nation);
        while (queue.TryDequeue(out int signer))
            foreach (var treaty in charter)
            {
                int partner = treaty.Proposer == signer ? treaty.Receiver : treaty.Receiver == signer ? treaty.Proposer : -1;
                if (partner >= 0 && members.Add(partner)) queue.Enqueue(partner);
            }
        return members;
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
