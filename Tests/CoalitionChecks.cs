namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Start from normal five-citizen nations without issuing orders or seeding
    // contacts. Count outcomes, not a prescribed war for a particular seed.
    internal static void ObserveCoalitions(Balance rules)
    {
        int alliances = 0, interventions = 0;
        foreach (bool local in new[] { false, true })
        foreach (int seed in new[] { 42, 2412, 7193 })
        {
            var sim = New(rules, seed, world: new WorldSettings(Size: MapSize.Huge, Nations: 20, Reconnaissance: true,
                Diplomacy: true, LocalStores: local, LivingPopulation: local), allComputer: true);
            int signed = 0, calls = 0, wars = 0, exits = 0;
            HashSet<int> recorded = [], pacts = [], withdrawals = [];
            bool replayed = false;
            for (int day = 1; day <= 120; day++)
            {
                while (sim.Day == day) sim.Advance();
                foreach (var pact in sim.State.Treaties.Values)
                    if (pact.Kind == TreatyKind.DefensiveAlliance && pacts.Add(pact.Id)) signed++;
                foreach (var war in sim.State.Wars.Values)
                {
                    if (war.Withdrawals != null && withdrawals.Add(war.Id)) exits++;
                    if (!recorded.Add(war.Id)) continue;
                    wars++;
                    if (war.Defenders.Count <= 1) continue;
                    calls++;
                    foreach (int ally in war.Defenders.Where(id => id != war.Defender))
                        if (!sim.KnowsNation(ally, war.Declarer) || !sim.KnowsNation(war.Declarer, ally) ||
                            !sim.KnownHistory(ally).Any(e => e.Kind == HistoricalEventKind.Diplomacy &&
                                e.Subject == war.Id && e.Cause.Contains("Defensive call")))
                            throw new InvalidOperationException($"Missing coalition notice in seed {seed}.");
                }
                if (calls > 0 && !replayed)
                {
                    var mirror = Load(rules, sim.Save());
                    for (int tick = 0; tick < rules.TickRate; tick++) { sim.Advance(); mirror.Advance(); }
                    if (sim.Save() != mirror.Save()) throw new InvalidOperationException("Live coalition reload diverged.");
                    replayed = true;
                }
            }
            Console.WriteLine($"Seed {seed} local/living={local} · alliances {signed}, wars {wars}, coalitions {calls}, separate exits {exits}, " +
                $"starvation deaths {sim.State.History.Count(e => e.Kind == HistoricalEventKind.Death && e.Cause.Contains("Starv", StringComparison.OrdinalIgnoreCase))}");
            alliances += signed;
            interventions += calls;
        }
        Console.WriteLine($"Observed {alliances} signatures and {interventions} multi-defender wars.");
    }

    internal static void VerifyCoalitionWars(Balance rules)
    {
        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException(why);
        }
        var sim = New(rules, 42, world: new WorldSettings(Nations: 5, Reconnaissance: true, Diplomacy: true));
        var state = sim.State;
        foreach (var country in state.Nations) { country.Computer = false; country.Intel.Nations.Clear(); }
        void Meet(int a, int b)
        {
            state.Nations[a].Intel.Nations.Add(b);
            state.Nations[b].Intel.Nations.Add(a);
        }
        Meet(0, 1);
        Meet(0, 2);
        foreach (int ally in new[] { 2, 3 })
        {
            Meet(1, ally);
            var pact = sim.ProposeTreaty(1, ally, TreatyKind.DefensiveAlliance, 24);
            Check(pact.Offer != null && sim.AnswerTreaty(ally, pact.Offer.Id, true) == null, "Call preparation.");
        }
        var betrayal = Load(rules, sim.Save());
        Check(betrayal.DeclareWar(1, 2, "Betrayal") != null && betrayal.State.Wars.Count == 0 &&
            betrayal.DeclareWar(1, 2, "Betrayal", true) == null && betrayal.Attitude(2, 1).Memory?.RecentBreach(sim.Day) == true,
            "Betraying a defence pact must require consent and be remembered.");
        var known = state.Nations[0].Intel.Structures.Keys.ToArray();
        Check(sim.KnownDefenders(0, 1).SequenceEqual([2]) && !sim.KnowsNation(0, 3), "Hidden ally forecast");
        Check(sim.DeclareWar(0, 1, "Relieve the frontier") == null, "No war.");
        var war = state.Wars.Values.Single();
        Check(war.Defenders.SetEquals([1, 2, 3]) && sim.KnowsNation(3, 0) && sim.KnowsNation(0, 3) &&
            !sim.KnowsNation(4, 2) && state.Nations[0].Intel.Structures.Keys.SequenceEqual(known), "Call revealed map or missed signatory");
        foreach (int id in Enumerable.Range(0, 5))
        {
            var notices = sim.KnownHistory(id).Where(e => e.Subject == war.Id && e.Kind == HistoricalEventKind.Diplomacy &&
                e.Cause.Contains("Defensive call")).ToArray();
            Check(id == 4 ? notices.Length == 0 : notices.Length == 1 && notices[0].Position == state.Nations[id].Capital,
                "A private notification must not reveal another seat.");
        }
        Check(sim.ProposeTreaty(0, 2, TreatyKind.WhitePeace).Offer == null &&
            sim.OfferWithdrawal(0, 1, war.Id, 16).Offer == null && sim.OfferWithdrawal(2, 0, war.Id + 1, 16).Offer == null &&
            sim.OfferWithdrawal(2, 3, war.Id, 16).Offer == null, "Confusion between an intervention and primary terms.");
        var ai = Load(rules, sim.Save());
        var reluctant = ai.State.Nations[3];
        reluctant.Computer = true;
        reluctant.MealCoverage = .4f;
        ai.State.Tick += (long)(4 * rules.SecondsPerDay * rules.TickRate);
        ai.ReviewInterventions(ai.State.Wars[war.Id]);
        ai.ReviewInterventions(ai.State.Wars[war.Id]);
        var request = ai.State.DiplomaticOffers.Values.Single(o => o.WithdrawalWar == war.Id);
        Check(request is { Proposer: 3, Receiver: 0, Status: OfferState.Pending }, "An unsupplied ally may request a truce once, not sign for us.");
        var peace = ai.ProposeTreaty(0, 1, TreatyKind.WhitePeace).Offer!;
        Check(ai.AnswerTreaty(1, peace.Id, true) == null && request.Status == OfferState.Expired &&
            !ai.MayFight(0, 3) && ai.AnswerTreaty(0, request.Id, true) != null, "Full peace must cancel pending interventions.");
        var offer = sim.OfferWithdrawal(3, 0, war.Id, 10, 4).Offer!;
        var counter = sim.CounterTreaty(0, offer.Id, 12, 6).Offer!;
        Check(counter.WithdrawalWar == war.Id && counter.Awaiting == 3, "Counter lost its war.");
        string waiting = sim.Save();
        var blocked = Load(rules, waiting);
        blocked.State.Settlements.Values.First(t => t.Nation == 3).OccupyingNation = 0;
        var before = blocked.Save();
        Check(blocked.AnswerTreaty(3, counter.Id, true) != null && blocked.Save() == before,
            "An occupied ally must settle occupation before withdrawal.");
        float left = state.Nations[3].Amount(Resource.Gold), right = state.Nations[0].Amount(Resource.Gold);
        var mirror = Load(rules, waiting);
        Check(sim.AnswerTreaty(3, counter.Id, true) == null && mirror.AnswerTreaty(3, counter.Id, true) == null &&
            sim.Save() == mirror.Save(), "Separate terms diverged on reload.");
        Check(sim.AnswerTreaty(3, counter.Id, true) != null && war.Ended == null && war.Defenders.SetEquals([1, 2]) &&
            war.Withdrawals?[3] == sim.Day && !sim.MayFight(0, 3) && sim.MayFight(0, 2) && sim.MayFight(0, 1) &&
            !sim.LiveTreaties(1, 3, TreatyKind.DefensiveAlliance).Any() && sim.Attitude(1, 3).Memory?.RecentBreach(sim.Day) == true &&
            sim.LiveTreaties(1, 2, TreatyKind.DefensiveAlliance).Any() && sim.WarPacts(0, 3).SequenceEqual([TreatyKind.WhitePeace]) &&
            state.Nations[3].Amount(Resource.Gold) == left - 6 && state.Nations[0].Amount(Resource.Gold) == right + 6,
            "Separate withdrawal must preserve the main war and its accounts, settle once and affect trust.");
        var loaded = Load(rules, sim.Save());
        var last = loaded.ProposeTreaty(0, 1, TreatyKind.WhitePeace).Offer!;
        Check(loaded.AnswerTreaty(1, last.Id, true) == null && !loaded.MayFight(0, 2) &&
            loaded.State.Wars[war.Id].Withdrawals?[3] == sim.Day, "Final peace erased previous withdrawal.");
        Console.WriteLine("PASS two allies, hidden call, private notices, AI appeal, independent truce, counter, ceasefire and reload");
    }
}
