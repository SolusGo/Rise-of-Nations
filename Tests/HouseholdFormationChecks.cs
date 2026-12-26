namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyHouseholdFormation(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: local, MonetaryEconomy: local));
            var nation = sim.State.Nations[0];
            var root = sim.State.Citizens.Values.First(c => c.Nation == 0);
            var home = sim.AddBuilding(0, BuildingKind.House, nation.Capital + new Point(12, 0), 1);
            var founder = sim.AddCitizen(0, sim.BuildingEntrance(home), 29, root);
            founder.Home = home.Id;
            founder.Wealth = 7;
            var child = sim.AddCitizen(0, root.Position, 6, founder);
            child.Home = root.Home;
            child.Wealth = 0;
            var other = sim.State.Citizens.Values.First(c => c.Nation == 0 && c.Parent == 0 && c != root);
            other.Home = home.Id;
            other.Family = founder.Family;
            int original = other.Household;
            sim.RefreshAssignments();

            void Review(Simulation game)
            {
                var living = game.State.Citizens.Values.ToArray();
                game.ReviewHouseholds(living.Where(c => c.Nation == 0).ToArray(), living.Select(c => c.Household).ToHashSet());
            }
            void Next(Simulation game) => game.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay);
            Review(sim);
            if (founder.HouseholdTrial.Since != sim.Day || founder.Household != root.Id)
                throw new InvalidOperationException("A new home should start a settling period without instant separation.");
            var copy = Load(rules, sim.Save());
            foreach (var game in new[] { sim, copy })
            {
                for (int i = 0; i <= HouseholdDays; i++) { Next(game); Review(game); }
                var adult = game.State.Citizens[founder.Id];
                if (adult.Household != root.Id) throw new InvalidOperationException("A bed alone cannot form a household.");
                adult.RestedDay = game.Day;
                Review(game);
                Next(game);
                Review(game);
                var dependent = game.State.Citizens[child.Id];
                if (adult.Household != founder.Id || dependent.Household != founder.Id || adult.Parent != root.Id ||
                    dependent.Parent != founder.Id || dependent.Home != root.Home || dependent.Position != root.Position ||
                    adult.Wealth != 7 || dependent.Wealth != 0 || game.State.Citizens[other.Id].Household != original ||
                    game.State.History.Count(e => e.Kind == HistoricalEventKind.HouseholdFounded) != 1)
                    throw new InvalidOperationException("Formation changed kinship, cash, positions or an unrelated co-tenant.");
            }
            if (sim.Save() != copy.Save()) throw new InvalidOperationException("Settling diverged across a reload.");
            if (local)
            {
                var market = sim.AddBuilding(0, BuildingKind.Marketplace, nation.Capital + new Point(19, 0), 1);
                market.LastStaffedDay = sim.Day;
                market.Inventory = new float[Nation.ResourceCount];
                nation.Stock[(int)Resource.Textiles] = market.Inventory[(int)Resource.Textiles] = 1;
                founder.LastClothedDay = sim.Day - 1;
                double balance = founder.Wealth + nation.Treasury;
                sim.ReviewRetail(nation, [founder, child]);
                if (child.LastClothedDay != sim.Day || founder.LastClothedDay != sim.Day - 1 ||
                    founder.LastBudget.Clothes <= 0 || child.LastBudget.Clothes != 0 || market.Retail?.Sold != .2f ||
                    Math.Abs(founder.Wealth + nation.Treasury - balance) > .0001)
                    throw new InvalidOperationException("A parent must be able to buy just the child's clothes.");
            }

            float estate = root.Wealth = 3;
            float previous = founder.Wealth;
            sim.ArchiveCitizen(root);
            if (founder.Wealth != previous + estate || !sim.State.CitizenArchive[root.Id].Heirs.Contains(founder.Id))
                throw new InvalidOperationException("Inheritance must follow parentage across household accounts.");

            // An occupied key in another country must never be repurposed.
            var conflict = Load(rules, copy.Save());
            var branch = conflict.State.Citizens[founder.Id];
            branch.Household = conflict.State.Citizens[child.Id].Household = root.Household;
            conflict.State.Citizens.Values.First(c => c.Nation == 1).Household = founder.Id;
            Review(conflict);
            for (int i = 0; i < HouseholdDays; i++) Next(conflict);
            branch.RestedDay = conflict.Day;
            Review(conflict);
            if (branch.Household == founder.Id) throw new InvalidOperationException("Reused a household key abroad.");
            branch.Migration = new ResidenceMove { Destination = home.Id };
            Review(conflict);
            if (branch.HouseholdTrial != default) throw new InvalidOperationException("A migrating family kept an old trial.");
        }
        Console.WriteLine("Household formation preserved dependants, co-tenants, identity, savings, inheritance and replay.");
    }
}
