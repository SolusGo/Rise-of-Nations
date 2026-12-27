namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Load a disposable world. Run only the strategic review due on its
    // current day, without ticking, writing it back or changing AI criteria.
    internal static void ReviewArchivedBorders(Balance rules, string file)
    {
        var sim = LoadCheckpoint(rules, file);
        var state = sim.State;
        long tick = sim.Tick;
        var ai = state.Nations.Where(n => n.Computer && sim.Population(n.Id) > 0).ToArray();
        if (!sim.HasDiplomacy)
        {
            Console.WriteLine($"Day {sim.Day} · diplomacy is disabled for this campaign.");
            return;
        }
        int lastWar = state.Wars.Values.Select(w => w.Ended ?? w.Since).DefaultIfEmpty().Max();
        int pacts = state.Treaties.Values.Count(t => t.Ended == null && t.Expires > sim.Day);
        int iron = ai.Count(n => n.Amount(Resource.Iron) >= rules.Conflict.IronReserve);
        var patrols = state.Citizens.Values.Where(ArmedPatrol).ToLookup(p => p.Nation);
        int troops = ai.Count(n => patrols[n.Id].Count() >= 4);
        Territory? territory = null;
        int incursions = 0, isolated = 0, access = 0;
        foreach (var n in ai)
        {
            if (sim.FrontierDispute(n.Id, patrols, null, ref territory) != null) incursions++;
            if (sim.IsolatedTown(n.Id) == null) continue;
            isolated++;
            if (state.Treaties.Values.Any(t => t.Proposer == n.Id && t.Kind == TreatyKind.MilitaryAccess &&
                    t.Ended is int end && end > sim.Day - 12 && !sim.GatePassCurrent(t) && !sim.MayUseGate(n.Id, t.Receiver)))
                access++;
        }
        int food = ai.Count(n => sim.FoodDays(n.Id, sim.Population(n.Id)) >= rules.Conflict.FoodReserveDays);
        int active = state.Wars.Values.Count(w => w.Ended == null);
        Console.WriteLine($"Day {sim.Day}, {ai.Length} living governments under AI control, {active} active wars, latest war start or end {lastWar}, " +
            $"{pacts} current treaties, {iron} at iron reserve, {food} at food reserve, {troops} with four armed troops.");
        Console.WriteLine($"Current pressure · {incursions} governments with confirmed border incursions, " +
            $"{isolated} with a cut-off town, {access} with both a cut-off town and recent loss of access.");
        var due = ai.Where(n => n.Demand != null || n.Id % 3 == sim.Day % 3).ToArray();
        sim.ReviewStrategicWars();
        if (sim.Tick != tick || due.Any(n => sim.WarAssessment(n.Id) == null))
            throw new InvalidOperationException("Missing assessment or unexpected clock change.");
        ReportBorderDecisions(due.Select(n => sim.WarAssessment(n.Id)!.Decision));
    }

    private static void ReportBorderDecisions(IEnumerable<string> assessments)
    {
        foreach (var group in assessments.GroupBy(s => s).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
            Console.WriteLine($"    {group.Count()} · {group.Key}");
    }

    // Start from normal five-citizen nations without issuing orders or seeding
    // contacts. Count outcomes, not a prescribed war for a particular seed.
    internal static void ObserveCoalitions(Balance rules)
    {
        int alliances = 0, interventions = 0, lateWars = 0;
        List<string> laterDecisions = [];
        foreach (bool local in new[] { false, true })
        foreach (int seed in new[] { 42, 2412, 7193 })
        {
            var sim = New(rules, seed, world: new WorldSettings(Size: MapSize.Huge, Nations: 20, Reconnaissance: true,
                Diplomacy: true, LocalStores: local, LivingPopulation: local), allComputer: true);
            int signed = 0, calls = 0, wars = 0, exits = 0;
            HashSet<int> recorded = [], pacts = [];
            HashSet<(int War, int Ally)> withdrawals = [];
            Dictionary<InterventionReason, int> snapshots = [];
            bool replayed = false;
            var checkedOffers = new HashSet<int>();
            Simulation? pending = null;
            for (int day = 1; day <= 120; day++)
            {
                while (sim.Day == day)
                {
                    sim.Advance();
                    pending?.Advance();
                }
                if (pending != null && pending.Save() != sim.Save())
                    throw new InvalidOperationException("Pending coalition settlement diverged on reload.");
                pending = null;
                if (sim.Day is > 94 and <= 120)
                    foreach (var n in sim.State.Nations)
                        if (n.Computer && n.Id % 3 == sim.Day % 3 && sim.Population(n.Id) > 0 &&
                            sim.WarAssessment(n.Id) is { } assessment)
                            laterDecisions.Add(assessment.Decision);
                foreach (var pact in sim.State.Treaties.Values)
                    if (pact.Kind == TreatyKind.DefensiveAlliance && pacts.Add(pact.Id)) signed++;
                foreach (var war in sim.State.Wars.Values)
                {
                    if (war.Withdrawals != null)
                        foreach (int departed in war.Withdrawals.Keys)
                            if (withdrawals.Add((war.Id, departed))) exits++;
                    if (war.Ended == null)
                        foreach (int ally in war.Defenders.Where(id => id != war.Defender))
                        {
                            var reason = sim.AssessIntervention(war, ally);
                            snapshots[reason] = snapshots.GetValueOrDefault(reason) + 1;
                            if ((sim.Day - war.Since) % 4 == 0)
                            {
                                var home = sim.State.Nations[ally];
                                var costs = war.Accounts?.GetValueOrDefault(ally);
                                int invasion = sim.State.Wars.Values.Count(w => w.Ended == null && w.Defender == ally);
                                int faces = sim.State.Wars.Values.Count(w => w.Ended == null &&
                                    (w.Attackers.Contains(war.Declarer) || w.Defenders.Contains(war.Declarer)));
                                Console.WriteLine($"  d{sim.Day} +{sim.Day - war.Since} #{war.Id} {war.Declarer} vs {war.Defender} " +
                                    $"helper {ally} defended at home {invasion}, aggressor fronts {faces}, " +
                                    $"fatigue {war.AttackerExhaustion:0.#}/{war.DefenderExhaustion:0.#}, " +
                                    $"gold {home.Amount(Resource.Gold):0}, pay {costs?.ServicePaid:0.#}, lost {costs?.ReceiptShortfall:0.#}, " +
                                    $"pact {sim.LiveTreaties(ally, war.Defender, TreatyKind.DefensiveAlliance).Any()}, " +
                                    $"trust {sim.Attitude(ally, war.Defender).Trust:0.#}, {reason}");
                            }
                        }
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
                foreach (var offer in sim.State.DiplomaticOffers.Values.Where(o => o.ConditionalExit &&
                             o.Status == OfferState.Pending && checkedOffers.Add(o.Id)))
                {
                    pending ??= Load(rules, sim.Save());
                    Console.WriteLine($"  day {sim.Day} separate offer #{offer.Id} by {offer.Proposer} " +
                        $"to {offer.Receiver}, war #{offer.WithdrawalWar}");
                }
                if (calls > 0 && !replayed)
                {
                    var mirror = Load(rules, sim.Save());
                    for (int tick = 0; tick < rules.TickRate; tick++) { sim.Advance(); mirror.Advance(); }
                    if (sim.Save() != mirror.Save()) throw new InvalidOperationException("Live coalition reload diverged.");
                    replayed = true;
                }
            }
            foreach (int id in checkedOffers)
            {
                var result = sim.State.DiplomaticOffers[id];
                var war = sim.State.Wars[result.WithdrawalWar];
                Console.WriteLine($"  offer #{id} {result.Status}, helper left day {war.Withdrawals?.GetValueOrDefault(result.Proposer)}, " +
                    $"principal peace {war.Ended?.ToString() ?? "pending"}");
                if (result.Status == OfferState.Accepted && (war.Withdrawals == null ||
                    !war.Withdrawals.ContainsKey(result.Proposer) || war.Defenders.Contains(result.Proposer)))
                    throw new InvalidOperationException("Signed departure missing from war history.");
            }
            Console.WriteLine($"Seed {seed} local/living={local} · alliances {signed}, wars {wars}, coalitions {calls}, separate exits {exits}, " +
                $"starvation deaths {sim.State.History.Count(e => e.Kind == HistoricalEventKind.Death && e.Cause.Contains("Starv", StringComparison.OrdinalIgnoreCase))}");
            if (snapshots.Count > 0)
                Console.WriteLine("  Active ally snapshots at day boundaries · " +
                    string.Join(", ", snapshots.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value}")));
            var later = sim.State.Wars.Values.Where(w => w.Since is > 94 and <= 120).ToArray();
            Console.WriteLine($"  Declarations on days 95–120 · {later.Length}" +
                (later.Length == 0 ? "" : $" · days {string.Join(", ", later.Select(w => w.Since))}"));
            lateWars += later.Length;
            alliances += signed;
            interventions += calls;
        }
        Console.WriteLine($"Observed {alliances} signatures and {interventions} multi-defender wars.");
        Console.WriteLine($"Days 95–120 · {lateWars} declarations, {laterDecisions.Count} regular strategic assessments");
        ReportBorderDecisions(laterDecisions);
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
        // A costly but lapsed pact permits talks. Test with the second
        // defending ally still on duty, including a renewed commitment.
        var costly = Load(rules, sim.Save());
        var campaign = costly.State.Wars[war.Id];
        var helper = costly.State.Nations[3];
        helper.Computer = true;
        costly.State.Tick += (long)(6 * rules.SecondsPerDay * rules.TickRate);
        var bond = costly.LiveTreaties(1, 3, TreatyKind.DefensiveAlliance).Single();
        var ledger = (campaign.Accounts ??= [])[3] = new WarAccount { Days = 6, ServicePaid = 100, ReceiptShortfall = 80 };
        campaign.DefenderExhaustion = 50;
        Check(costly.AssessIntervention(campaign, 3) == InterventionReason.Supplied, "Ignored a live defensive pact.");
        bond.Expires = costly.Day;
        campaign.DefenderExhaustion = 44;
        Check(!costly.CostlyExpiredCall(campaign, 3), "Expiry alone forced talks.");
        campaign.DefenderExhaustion = 50;
        ledger.ReceiptShortfall = 0;
        Check(!costly.CostlyExpiredCall(campaign, 3), "Military payroll alone caused an exit.");
        ledger.ReceiptShortfall = 80;
        var trust = costly.Attitude(3, 1);
        float baseline = trust.Trust;
        trust.Trust = 60;
        Check(!costly.CostlyExpiredCall(campaign, 3), "A committed ally was abandoned.");
        trust.Trust = baseline;
        Check(costly.AssessIntervention(campaign, 3) == InterventionReason.CostlyExpiredCall &&
            costly.InterventionBrief(3, campaign)!.Contains("receipts") &&
            !costly.InterventionBrief(2, campaign)!.Contains("receipts"), "Confused allied finances.");
        costly.ReviewInterventions(campaign);
        var exit = costly.State.DiplomaticOffers.Values.Single(o => o.ConditionalExit);
        var renewed = Load(rules, costly.Save());
        var answer = renewed.CounterTreaty(0, exit.Id, 10, 0).Offer!;
        renewed.State.Treaties[bond.Id].Expires = renewed.Day + 10;
        Check(answer.ConditionalExit && renewed.AnswerTreaty(3, answer.Id, true) != null &&
            renewed.MayFight(0, 3), "An old counter overrode a renewed pact.");
        Check(costly.AnswerTreaty(0, exit.Id, true) == null && !costly.MayFight(0, 3) && costly.MayFight(0, 1) &&
            costly.MayFight(0, 2) && costly.Attitude(1, 3).Memory?.RecentBreach(costly.Day) != true &&
            costly.State.Wars[war.Id].Accounts![3].ServicePaid == 100, "Lapsed pact recorded as breach or erased service.");
        var ai = Load(rules, sim.Save());
        var reluctant = ai.State.Nations[3];
        reluctant.Computer = true;
        reluctant.MealCoverage = .4f;
        var front = ai.State.Wars[war.Id];
        Check(ai.AssessIntervention(front, 3) == InterventionReason.OpeningDays &&
            ai.InterventionBrief(3, front)?.Contains("Food shortages") == true &&
            ai.InterventionBrief(2, front)?.Contains("Food shortages") == false &&
            ai.InterventionBrief(1, front) == null && ai.InterventionBrief(0, front) == null &&
            ai.InterventionBrief(4, front) == null, "An ally should see only its own pressure.");
        ai.State.Tick += (long)(4 * rules.SecondsPerDay * rules.TickRate);
        reluctant.MealCoverage = .8f;
        reluctant.Stock[(int)Resource.Gold] = 0;
        front.DefenderExhaustion = 70;
        Check(ai.AssessIntervention(front, 3) == InterventionReason.LowReservesOnly, "Low treasury alone.");
        ai.ReviewInterventions(front);
        front.DefenderExhaustion = 71;
        Check(ai.AssessIntervention(front, 3) == InterventionReason.FatigueAndLowReserves, "Combined strain.");
        reluctant.Stock[(int)Resource.Gold] = rules.Conflict.GoldReserve;
        Check(ai.AssessIntervention(front, 3) == InterventionReason.FatigueOnly, "Exhaustion alone.");
        ai.ReviewInterventions(front);
        front.DefenderExhaustion = 0;
        Check(ai.AssessIntervention(front, 3) == InterventionReason.Supplied &&
            !ai.State.DiplomaticOffers.Values.Any(t => t.WithdrawalWar != 0), "Premature withdrawal.");
        reluctant.MealCoverage = .4f;
        Check(ai.AssessIntervention(front, 3) == InterventionReason.FoodCrisis, "Meals should prompt a request.");
        ai.ReviewInterventions(ai.State.Wars[war.Id]);
        ai.ReviewInterventions(ai.State.Wars[war.Id]);
        var request = ai.State.DiplomaticOffers.Values.Single(o => o.WithdrawalWar == war.Id);
        Check(ai.AssessIntervention(front, 3) == InterventionReason.RecentTerms, "Repeat truce.");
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
        Check(sim.InterventionBrief(3, war) == null, "Advice persisted after leaving.");
        // Both countries open a new front while the original war continues.
        // Only the ally still fighting inherits its original reference.
        war.Accounts![3] = new WarAccount { OpeningReceipts = 13, ServicePaid = 6 };
        war.Accounts[2] = new WarAccount { OpeningReceipts = 9 };
        foreach (int id in new[] { 3, 2 })
        {
            Meet(id, 4);
            state.Nations[id].Money.LastMarketIncome = 47;
            Check(sim.DeclareWar(id, 4, "Fresh front") == null, "Second war.");
            var account = state.Wars.Values.Single(w => w.Declarer == id).Accounts![id];
            Check(account.OpeningReceipts == (id == 3 ? 47 : 9) && account.ServicePaid == 0, "Incorrect opening ledger.");
        }
        var loaded = Load(rules, sim.Save());
        Check(loaded.State.Wars[war.Id].Accounts![3] is { OpeningReceipts: 13, ServicePaid: 6 } &&
            loaded.OpenWarAccount(3).OpeningReceipts == 47, "Historical account overwritten or reused.");
        var last = loaded.ProposeTreaty(0, 1, TreatyKind.WhitePeace).Offer!;
        Check(loaded.AnswerTreaty(1, last.Id, true) == null && !loaded.MayFight(0, 2) &&
            loaded.State.Wars[war.Id].Withdrawals?[3] == sim.Day, "Final peace erased previous withdrawal.");
        Console.WriteLine("PASS two allies, hidden call, private notices, ally pressure, AI appeal, independent truce, counter, concurrent ledgers, ceasefire and reload");
    }
}
