namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifySocialPolicies(Balance rules)
    {
        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        static bool Near(double a, double b) => Math.Abs(a - b) < .001f;
        var profiles = rules.Nations.CampaignProfiles(3, 42);
        profiles[0] = profiles[0] with { Government = Government.Commonwealth, Traits = [] };
        var world = New(rules, 42, profiles, new WorldSettings(Diplomacy: true, LivingPopulation: true));
        var owner = world.State.Nations[0];
        owner.SetTreasury(800);
        var hall = world.State.Buildings.Values.First(b => b.Nation == 0);
        var mill = world.AddBuilding(0, BuildingKind.TextileMill, hall.Position + new Point(12, 0), 1);
        var people = world.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        foreach (var c in people)
        {
            c.Wealth = 1;
            c.Happiness = 92;
        }
        var worker = people[0];
        worker.Workplace = mill.Id;
        world.RefreshAssignments();
        world.SetTax(0, 0);
        Require(world.ProposePolicy(0, CivicPolicy.WageRelief).Motion == null, "Cannot rebate a zero wage tax");
        world.SetTax(0, .18f);
        int ticks = (int)(rules.SecondsPerDay * rules.TickRate);
        var laws = new[] { CivicPolicy.WageRelief, CivicPolicy.WorkerProtection, CivicPolicy.RefugeeReception };
        foreach (var law in laws)
            Require(world.ProposePolicy(0, law).Motion != null && world.ProposePolicy(0, law).Motion == null,
                $"One debate for {law}");
        var copy = Load(rules, world.Save());
        foreach (var sim in new[] { world, copy })
        {
            sim.State.Tick += DebateDays * ticks;
            sim.ReviewCouncil();
        }
        Require(world.Save() == copy.Save() && laws.All(l => world.PolicyActive(0, l)) &&
            Near(owner.Treasury, 800 - laws.Sum(l => rules.CivicPolicies[l].Cost)),
            "Council debate, one charge per law and replay");
        mill.Factory = new FactoryOperation { LastWorkedDay = world.Day, Pollution = 6 };
        float premium = world.WageDue(owner, worker);
        Require(Near(premium, rules.DailyWage * 1.22f * 1.15f) && Near(world.EffectiveWageTax(0), owner.Tax / 2),
            "Working factory wage premium and relief");
        world.SetTax(0, .14f);
        Require(Near(world.EffectiveWageTax(0), .07f), "Player changes remain in force during relief");
        var control = Load(rules, world.Save());
        control.State.Nations[0].PolicyExpiry.Clear();
        float service = world.ServiceBudget(owner, people, [hall, mill]);
        Require(Near(service, premium * .93f), "The defence budget must use effective take-home pay");
        world.NewDay();
        control.NewDay();
        var book = worker.LastBudget;
        var normal = control.State.Citizens[worker.Id].LastBudget;
        Require(Near(book.Gross, premium) && Near(book.Tax, premium * .07f) && Near(normal.Tax, normal.Gross * .14f) &&
            book.Gross - book.Tax > normal.Gross - normal.Tax && Near(owner.Money.LastTax, book.Tax),
            $"Real pay and tax ledger {book.Gross} / {book.Tax} compared with {normal.Gross} / {normal.Tax}");
        var arrival = people[1];
        var journey = new ResidenceMove { FleeingTown = 900, Destination = hall.Id, Reason = "Evacuation" };
        double wealth = arrival.Wealth, funds = owner.Treasury;
        world.FinishRelocation(arrival, hall, journey);
        var after = Load(rules, world.Save());
        var guest = after.State.Citizens[arrival.Id];
        after.FinishRelocation(guest, after.State.Buildings[hall.Id], journey);
        Require(guest.ReceptionGrantDay == world.Day && Near(guest.Wealth, wealth + rules.DailyWage * 2) &&
            Near(after.State.Nations[0].Treasury, funds - rules.DailyWage * 2), "One funded grant across repeat moves and reload");
        owner.SetTreasury(1);
        world.FinishRelocation(people[2], hall, journey);
        Require(people[2].ReceptionGrantDay == 0 && Near(owner.Treasury, 1), "Reception protects payroll and military reserves");
        world.State.Tick += rules.CivicPolicies[CivicPolicy.WorkerProtection].Duration * ticks;
        world.ReviewCouncil();
        Require(laws.All(l => !world.PolicyActive(0, l)) && Near(world.EffectiveWageTax(0), .14f), "Sunset leaves current base rate");

        var stable = New(rules, 42, profiles);
        var ai = stable.State.Nations[0];
        ai.Computer = true;
        ai.Strategy = new(StrategicGoal.CivicDevelopment, 1, 40, 1, null, "Work", "Pay", 8, 35);
        ai.Stock[(int)Resource.Food] = 200;
        ai.SetTreasury(800);
        ai.Money.LastPayroll = 10;
        foreach (var c in stable.State.Citizens.Values.Where(c => c.Nation == 0)) c.Happiness = 90;
        stable.State.Tick += CampaignDate.DaysPerYear * ticks;
        stable.ReviewCivicInitiatives(ai, people.Length);
        Require(stable.State.Motions.Values.Single().Policy == CivicPolicy.WageRelief, "Stable well funded AI can propose wage relief");
        Console.WriteLine("Council wage relief, factory safeguards, defence reserve, arrival grant, expiry, AI and reload passed.");

        var terms = New(rules, 42, profiles, new WorldSettings(Diplomacy: true));
        var state = terms.State.Nations[0];
        state.SetTreasury(800);
        foreach (var c in terms.State.Citizens.Values.Where(c => c.Nation == 0)) { c.Happiness = 94; c.Wealth = 0; }
        Require(terms.ProposePolicy(0, CivicPolicy.FixedService).Motion != null, "Term debate");
        terms.State.Tick += DebateDays * ticks;
        terms.ReviewCouncil();
        var post = terms.AddBuilding(0, BuildingKind.Barracks, state.Capital + new Point(-13, 0), 1);
        var roster = terms.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var recruit = roster[1];
        roster[0].Activity = Activity.Working;
        roster[0].Workplace = post.Id;
        roster[0].Position = terms.BuildingEntrance(post);
        recruit.Position = terms.Entrance(post, recruit.Id);
        recruit.Reserved = true;
        post.Queue.Add(new Training { Kind = UnitKind.Scout, Citizen = recruit.Id, Progress = .99f });
        int beginning = terms.Day;
        terms = Load(rules, terms.Save());
        terms.AdvanceTraining();
        recruit = terms.State.Citizens[recruit.Id];
        Require(recruit.Unit == UnitKind.Scout && recruit.ServiceUntil == beginning + CampaignDate.DaysPerYear,
            "A new graduate must receive the law in force");
        var company = terms.FormCompany(0, [recruit.Id], "Hillside")!;
        terms.State.Tick += (CampaignDate.DaysPerYear - DebateDays) * ticks;
        terms.ReviewCouncil();
        Require(terms.ProposePolicy(0, CivicPolicy.VeteransPay).Motion != null, "Award debate");
        terms.State.Tick += DebateDays * ticks;
        terms.ReviewCouncil();
        Require(!terms.PolicyActive(0, CivicPolicy.FixedService) && terms.PolicyActive(0, CivicPolicy.VeteransPay),
            "An existing contract must survive the sunset of the law");
        recruit.ServiceDays = CampaignDate.DaysPerYear;
        recruit.Rations = 2;
        var war = new War { Id = 17, Declarer = 0, Defender = 1, Attackers = [0], Defenders = [1] };
        terms.State.Wars.Add(war.Id, war);
        terms.ReviewServiceTerms();
        Require(terms.ServiceTerm(recruit).Contains("Wartime") && recruit.Unit != null, "Wartime extension");
        war.Ended = terms.Day;
        recruit.Activity = Activity.Fighting;
        terms.ReviewServiceTerms();
        Require(recruit.Unit != null, "Combat extension");
        recruit.Activity = Activity.Guarding;
        recruit.Embarked = 900;
        terms.ReviewServiceTerms();
        Require(recruit.Unit != null, "Disembark before release");
        recruit.Embarked = 0;
        double beforePay = terms.State.Nations[0].Treasury, savings = recruit.Wealth;
        var resumed = Load(rules, terms.Save());
        terms.ReviewServiceTerms();
        resumed.ReviewServiceTerms();
        Require(terms.Save() == resumed.Save() && recruit.Unit == null && recruit.ServiceUntil == 0 &&
            recruit.ReenlistAfter == terms.Day + 3 && recruit.Cargo == 2 && recruit.Rations == 0 &&
            company.Members.Length == 0 && company.Commander == 0 && Near(recruit.Wealth, savings + 3 * rules.DailyWage) &&
            Near(terms.State.Nations[0].Treasury, beforePay - 3 * rules.DailyWage),
            "Fixed service, cargo, company succession and conserved veteran pay across reload");
        recruit.Unit = UnitKind.Scout;
        terms.Demobilise(0, [recruit.Id]);
        Require(Near(recruit.Wealth, savings + 3 * rules.DailyWage), "Cannot pay twice for the same service");
        recruit.Unit = UnitKind.Scout;
        recruit.ServiceDays += 12;
        terms.Discharge(0, [recruit.Id], desertion: true);
        Require(Near(recruit.Wealth, savings + 3 * rules.DailyWage), "Desertion cannot trigger an award");
        Console.WriteLine("Fixed service, wartime extension, company discharge, rations, veterans’ pay and replay passed.");
    }
}
