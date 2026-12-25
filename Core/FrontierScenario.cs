namespace Sovereign.Core;

public sealed partial class Simulation
{
    public static Simulation FrontierScenario(Balance balance, bool spectator, bool negotiate)
    {
        var world = WorldSettings.Standard with
        {
            Diplomacy = true, Spectator = spectator, Seasons = true, MonetaryEconomy = true, LivingPopulation = true
        };
        NationProfile[] profiles =
        [
            balance.Nations.Defaults[0] with { Name = "Ironwood Works", Government = Government.CarBrand, Traits = [NationTrait.AssemblyLines] },
            balance.Nations.Defaults[1] with { Name = "Gullhaven", Government = Government.FreePort, Traits = [NationTrait.FreeWharves] },
            balance.Nations.Defaults[2] with { Name = "Briar Reach", Government = Government.RangerCompact, Traits = [NationTrait.Trailblazers] }
        ];
        foreach (int seed in new[] { 42, 58, 2412, 19, 7, 11, 2, 12, 37, 51 })
        {
            var game = New(balance, seed, profiles, world);
            var industrial = game.State.Nations[0];
            var trading = game.State.Nations[1];
            var frontier = game.State.Nations[2];
            Building? mine = Build(industrial.Id, BuildingKind.IronMine,
                game.Terrain.Deposits.Where(node => node.Kind == DepositKind.Iron)
                    .OrderBy(node => node.Position.DistanceTo(trading.Capital)).Select(node => node.Position),
                site => site.DistanceTo(trading.Capital) <= balance.Conflict.MineRange &&
                    game.Navigation.Route(trading.Capital, site).Count > 0);
            if (mine is null) continue;
            Building? berth = Build(trading.Id, BuildingKind.Dock, [trading.Capital], site => game.Berth(site) is not null);
            if (berth is null) continue;
            Building? farmhouse = Build(frontier.Id, BuildingKind.Farmhouse, [frontier.Capital], _ => true);
            if (farmhouse is null) continue;

            foreach (var nation in game.State.Nations)
            {
                for (int i = 0; i < 5; i++)
                {
                    Point start = game.AccessiblePoint(nation.Id, nation.Capital + Point.Polar(i * 1.26f, 10), 4, nation.Capital);
                    var inhabitant = game.AddCitizen(nation.Id, start, 22 + i);
                    inhabitant.Home = game.State.Buildings.Values.First(site => site.Nation == nation.Id && site.Kind == BuildingKind.TownHall).Id;
                }
                Build(nation.Id, BuildingKind.Farm, [nation.Capital], _ => true);
                nation.Store(Resource.Food, nation == frontier ? 12 : 120, game.Storage(nation.Id, Resource.Food));
            }
            Point outlying = frontier.Capital + (mine.Position - frontier.Capital) *
                Math.Min(.4f, 31 / Math.Max(1, mine.Position.DistanceTo(frontier.Capital)));
            Building? office = Build(frontier.Id, BuildingKind.CivicOffice, [outlying],
                site => site.DistanceTo(frontier.Capital) >= 22);
            if (office is not null)
            {
                Building? home = Build(frontier.Id, BuildingKind.House, [office.Position],
                    site => site.DistanceTo(frontier.Capital) >= 20 && site.DistanceTo(office.Position) < 18);
                Building? depot = Build(frontier.Id, BuildingKind.Warehouse, [office.Position],
                    site => site.DistanceTo(office.Position) < 19);
                if (home is not null && depot is not null)
                {
                    var district = game.AddSettlement(frontier.Id, office.Position, office.Id, "Briar Crossing", capital: false, record: true);
                    foreach (var site in new[] { office, home, depot }) site.Settlement = district.Id;
                    foreach (var resident in game.State.Citizens.Values.Where(person => person.Nation == frontier.Id &&
                                 person.Id != frontier.Leader?.Citizen).Take(game.Capacity(home)))
                        game.BeginRelocation(resident, "Founding an outlying household", home);
                }
            }
            industrial.Research.Completed.UnionWith(["charcoal-ovens", "tempered-arms", "steelmaking"]);
            // Both branches fund the foundry and have the same exportable surplus.
            industrial.Store(Resource.Iron, 38, game.Storage(0, Resource.Iron));
            Build(industrial.Id, BuildingKind.CharcoalKiln, [industrial.Capital], _ => true);
            Build(industrial.Id, BuildingKind.Foundry, [industrial.Capital], _ => true);
            trading.Stock[(int)Resource.Iron] = 0;
            foreach (var reservist in game.State.Citizens.Values.Where(person => person.Nation == trading.Id).Take(5))
            {
                reservist.Unit = UnitKind.Infantry;
                reservist.Health = balance.Units[UnitKind.Infantry].Health;
                reservist.Experience = 70;
                game.Record(HistoricalEventKind.Enlistment, trading.Id, reservist.Id, reservist.PersonalName,
                    reservist.Position, "Scenario reserve infantry");
            }
            game.RefreshAssignments();
            game.RefreshPeople();
            game.UpdateSettlementTotals(advance: false);
            game.Borders.Update();
            game.ChangeRelation(industrial.Id, trading.Id, -12, 18);
            game.RecordDiplomacy(industrial.Id, trading.Id, mine.Id,
                "Ironwood Works disputes Gullhaven's old hauling levies, raising the price of a new supply agreement");
            game.Record(HistoricalEventKind.Strategy, trading.Id, mine.Id, trading.Name, mine.Position,
                $"{trading.Name} depends on iron beyond its own claim. {industrial.Name} operates the nearest contested mine.",
                industrial.Id, witnesses: [industrial.Id, trading.Id]);
            if (negotiate)
            {
                var offer = game.ProposeTreaty(trading.Id, industrial.Id, TreatyKind.IronSupply, 16, 7).Offer;
                if (offer is not null && spectator && game.TreatyWillingness(offer) >= 50)
                    game.AnswerTreaty(industrial.Id, offer.Id, true);
            }
            return game;

            Building? Build(int nation, BuildingKind kind, IEnumerable<Point> centres, Func<Point, bool> accepts)
            {
                foreach (Point centre in centres)
                for (int i = 0; i < (kind == BuildingKind.Dock ? 420 : 144); i++)
                {
                    Point at = centre + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * (kind == BuildingKind.Dock ? 2.3f : 2));
                    if (!game.Terrain.Walkable(at) || !accepts(at) || !game.Place(nation, kind, at, out _)) continue;
                    var building = game.State.Buildings.Values.Last();
                    building.Progress = 1;
                    building.CropStock = balance.Buildings[kind].Crops;
                    game.State.RoadRevision++;
                    game.Record(HistoricalEventKind.StructureCompleted, nation, building.Id, balance.Buildings[kind].Name, at, "Scenario opening");
                    return building;
                }
                return null;
            }
        }
        throw new InvalidOperationException("The frontier scenario could not find a legal coastal berth and contested iron mine.");
    }
}
