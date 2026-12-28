namespace Sovereign.Core;

public sealed partial class Simulation
{
    private readonly SpatialIndex<WildGroup> _range = new(16,26);
    private bool _rangeReady;
    private static readonly FoodKind[] Plants = [FoodKind.Berries, FoodKind.WildFruits, FoodKind.Nuts,
        FoodKind.Roots, FoodKind.Mushrooms, FoodKind.WildVegetables, FoodKind.Wheat, FoodKind.Honey, FoodKind.WildEggs];

    private void IndexWild()
    {
        _range.Clear();
        foreach (var g in Food.Wildlife) _range.Add(g.Position, g);
        _rangeReady = true;
    }

    public IEnumerable<WildGroup> NearbyWild(Point at, float radius)
    {
        if (!HasFood) yield break;
        if (!_rangeReady) IndexWild();
        foreach (var g in _range.Around(at, radius))
            if ((g.Position - at).LengthSquared <= radius * radius) yield return g;
    }

    private WildRegion Habitat(Point p)
    {
        float latitude = p.Y / Terrain.Half;
        if (latitude < -.54f) return WildRegion.Cold;
        if (Terrain.Height(p) > 12) return WildRegion.Highland;
        if (latitude > .46f) return WildRegion.Tropical;
        if (Terrain.NearDeposit(p, DepositKind.Forest, 1)) return WildRegion.Forest;
        float moisture = Terrain.Noise(p, 53);
        return moisture < .27f ? WildRegion.Arid : moisture < .41f ? WildRegion.Steppe : WildRegion.Grassland;
    }

    private void InitWild()
    {
        if (!HasFood || Food.Wildlife.Count != 0) return;
        var random = new Random((State.GenerationSeed ?? State.Seed) ^ 94137);
        var rules = FoodRules;
        int extent = (int)Terrain.Half - 4;
        var wild = Food.Wildlife;
        void Add(Point p, WildSpecies species, WildRegion region, Point? beach = null, FoodKind? plant = null)
        {
            var traits = Wildlife.Species[species];
            if (plant == null && (rules.Density <= 0 || traits.Predator && rules.Predators <= 0)) return;
            int cap = plant != null ? 36 : Math.Clamp((int)(traits.Capacity * MathF.Sqrt(rules.Density)), 2, 500);
            int count = Math.Max(2, cap * random.Next(65, 96) / 100);
            wild.Add(new WildGroup { Id = wild.Count + 1, Position = p, Home = p, Species = species, Region = region,
                Count = count, LastCount = count, Capacity = cap, Beach = beach, Heading = random.NextSingle() * MathF.Tau,
                Plant = plant, LastMeal = Day, Action = traits.Aquatic ? WildAction.Swimming : WildAction.Grazing });
        }
        void Populate(Point p, WildRegion region)
        {
            if (!Terrain.Walkable(p) || At(p) != null) return;
            var candidates = Wildlife.Species.Where(pair => !pair.Value.Aquatic &&
                (!rules.Regional || pair.Value.Habitats.Contains("FGSCATHMWLD"[(int)region])) &&
                (pair.Key != WildSpecies.Mammoth || rules.Mammoths) &&
                (pair.Key != WildSpecies.Crocodile || region == WildRegion.Marsh && p.Y > 0) &&
                (pair.Key != WildSpecies.Kangaroo || !rules.Regional || (State.Seed & 1) == 0) &&
                (!pair.Value.Predator || rules.Predators > 0)).Select(pair => pair.Key).ToArray();
            if (candidates.Length == 0) return;
            var choice = candidates[random.Next(candidates.Length)];
            if (Wildlife.Species[choice].Dangerous || Wildlife.Species[choice].Predator)
            {
                if (Terrain.Capitals.Any(c => c.DistanceTo(p) < 26) ||
                    _people.Around(p, 8).Any(c => c.Position.DistanceTo(p) < 8)) return;
            }
            Add(p, choice, region);
        }
        foreach (var node in Terrain.Deposits)
        {
            if (node.Kind == DepositKind.Forage)
                Add(node.Position, WildSpecies.Rabbit, Habitat(node.Position), plant: FoodKind.Berries);
            if (node.Kind == DepositKind.Forest && random.Next(3) == 0) Populate(node.Position, WildRegion.Forest);
        }
        foreach (var hall in Terrain.Capitals)
        {
            // Each starting shore has two reachable edible patches. Neither ages
            // nor a zero animal density can remove this fallback.
            int placed = 0;
            for (int i = 0; i < 48 && placed < 5; i++)
            {
                var p = hall + Point.Polar(i * 2.399963f + hall.X, 14 + i % 9);
                if (!Terrain.Walkable(p) || !Navigation.Clear(hall,p) || At(p) != null) continue;
                var region = Habitat(p);
                if (placed < 2) Add(p, WildSpecies.Rabbit, region, plant: Plants[random.Next(6)]);
                else if (placed == 2) Add(p, region switch
                {
                    WildRegion.Cold => WildSpecies.Hare, WildRegion.Arid => WildSpecies.Antelope,
                    WildRegion.Highland => WildSpecies.WildGoat, WildRegion.Tropical => WildSpecies.Chicken,
                    _ => WildSpecies.Rabbit
                }, region);
                else Populate(p, region);
                placed++;
            }
        }
        int samples = (int)(extent * extent / 160f * Math.Clamp(.65f + .35f * rules.Density, .5f, 2));
        for (int i = 0; i < samples; i++)
        {
            var p = new Point(random.Next(-extent, extent), random.Next(-extent, extent));
            if (!Terrain.Walkable(p) || At(p) != null) continue;
            var region = Habitat(p);
            if (i % 4 == 0)
            {
                int plant = region switch
                {
                    WildRegion.Forest => random.Next(3) == 0 ? 4 : 2,
                    WildRegion.Arid => 3, WildRegion.Cold => random.Next(2) * 3,
                    WildRegion.Tropical => random.Next(2) == 0 ? 1 : 7, _ => random.Next(Plants.Length)
                };
                Add(p, WildSpecies.Rabbit, region, plant: Plants[plant]);
            }
            else Populate(p,region);
        }
        // Trace banks using the actual water clearance, not approximate coast radii.
        if (rules.Density > 0)
        for (int y = -extent; y <= extent; y += 8)
        for (int x = -extent; x <= extent; x += 8)
        {
            Point water = new(x,y);
            if (!Water.Open(water)) continue;
            for (int i = 0; i < 8; i++)
            {
                Point bank = water + Point.Polar(i * MathF.PI / 4, 8);
                if (!Terrain.Walkable(bank)) continue;
                for(int j=0;j<5;j++)
                {
                    Point mid = Point.Lerp(bank,water,.5f);
                    if (Terrain.Walkable(mid)) bank = mid;
                    else if (Water.Open(mid)) water = mid;
                    else break;
                }
                if (water.DistanceTo(bank) > 8 || At(bank) != null) break;
                bool fresh = State.World.Geography != Geography.IslandRealms && water.Length < Terrain.Half * .75f;
                var type = fresh ? random.Next(2) == 0 ? WildSpecies.LakeFish : WildSpecies.RiverFish : WildSpecies.CoastalFish;
                if (random.Next(5) == 0) type = !fresh && random.Next(2) == 0 ? WildSpecies.Crustacean : WildSpecies.Shellfish;
                Add(water, type, fresh ? WildRegion.Lake : WildRegion.Coast, bank);
                if (random.Next(5) == 0) Populate(bank, WildRegion.Marsh);
                if (!fresh && random.Next(3) == 0)
                {
                    Point deep = water + Point.Polar(i * MathF.PI / 4, -18);
                    if (Water.Clear(water,deep)) Add(deep, WildSpecies.DeepWaterFish, WildRegion.Sea, bank);
                }
                break;
            }
        }
        IndexWild();
    }

    public bool PredatorRisk(int nation, Point at) => HasFood && FoodRules.Predators > .5f &&
        NearbyWild(at, 14).Any(g => g.Count > 0 && g.Traits.Predator && CanTrack(nation,g));

    private bool CanTrack(int nation, WildGroup group) =>
        VisibilityAt(nation, group.Position) == Sight.Visible;

    private bool Refuge(int nation, WildGroup group)
    {
        foreach (var z in FoodPlan(nation).Grounds)
            if (z.Protected && z.Role == group.Role && z.Contains(group.Position)) return true;
        foreach (var r in Food.Reserves)
            if (r.Nation == nation && r.Use is LandUse.Habitat or LandUse.Woodland && r.Zone.Contains(group.Position))
                return true;
        return false;
    }

    private void DayWild()
    {
        if (!HasFood) return;
        foreach (var nation in State.Nations)
        {
            foreach (var zone in FoodPlan(nation.Id).Grounds) zone.Today = 0;
            ConsiderGround(nation);
        }
        foreach (var group in Food.Wildlife)
        {
            if (group.Carrion > 0 && group.KillDay < Day)
                // Scavengers eventually clear unattended sites even in worlds without food spoilage.
                group.Carrion = Day - group.KillDay >= 12 || (Day - group.KillDay)*FoodRules.Spoilage >= 3 ? 0 :
                    group.Carrion * MathF.Pow(.68f,FoodRules.Spoilage);
            Regrow(group);
            group.Change = group.Count - group.LastCount;
            group.LastCount = group.Count;
        }

        void Regrow(WildGroup group)
        {
            var traits = group.Traits;
            var p = group.Position;
            group.Pressure = Math.Max(0, group.Pressure - .22f);
            if (group.Count == 0)
            {
                // Seeds and animal refuges survive a local harvest. Local
                // extinctions wait for a neighbouring population to disperse.
                if (group.Plant != null || !FoodRules.PermanentExtinction && !FoodRules.Recolonise)
                    group.Count = 1;
                else if (!FoodRules.PermanentExtinction && Day - group.LastLoss >= 6)
                {
                    foreach (var donor in NearbyWild(p,85))
                    {
                        if (donor.Species != group.Species || donor.Plant != null || donor.Count <= 2 ||
                            (traits.Aquatic ? !Water.Clear(donor.Position,p) : !SameShore(donor.Position,p))) continue;
                        donor.Count--;
                        group.Count=1;
                        group.LastMeal=Day;
                        return;
                    }
                    // Remote regions can also be repopulated from outside the
                    // map after an entire year if local migration was impossible.
                    if (Day-group.LastLoss >= 24) { group.Count=1; group.LastMeal=Day; }
                }
                return;
            }
            float conditions = State.World.Seasons ? CropWeather(p) : 1;
            if (CurrentSeason == Season.Winter && State.World.Seasons && group.Region != WildRegion.Tropical)
                conditions *= Math.Clamp(1 - FoodRules.Seasons * (group.Region == WildRegion.Cold ? .20f : .40f),.18f,1);
            if (group.Plant is FoodKind.WildFruits or FoodKind.Wheat or FoodKind.Nuts && State.World.Seasons)
                conditions *= CurrentSeason switch { Season.Winter => 0, Season.Autumn => 1.8f, _ => .7f };
            int nearby = traits.Aquatic ? 0 : NearbyDevelopment(p,group.Region);
            int limit = Math.Max(1, (int)(group.Capacity * Math.Clamp(conditions - nearby * .09f,.25f,1)));
            if (traits.Predator && Day - group.LastMeal >= 5)
            {
                if (Day - group.LastMeal >= 10 && Day % 3 == 0) Lose(group,1);
                return;
            }
            if (group.Count > limit && Day % 3 == 0) Lose(group,1);
            if (group.Count >= limit || group.LastLoss == Day) return;
            bool sanctuary = Sanctuary(group);
            float growth = group.Plant != null ? .24f : traits.Reproduction * FoodRules.Reproduction;
            group.Recruitment += growth * Math.Max(3,group.Count) * conditions * (sanctuary ? 1.6f : 1) /
                (1 + group.Pressure * FoodRules.Pressure);
            int born = Math.Min(limit - group.Count,(int)group.Recruitment);
            group.Count += born;
            group.Recruitment -= (int)group.Recruitment;
        }
    }

    private void Lose(WildGroup group, int count)
    {
        group.Count = Math.Max(0, group.Count - count);
        group.LastLoss = Day;
        group.Pressure = Math.Min(5,group.Pressure + count * .68f / Math.Max(1, group.Capacity / 10));
    }

    private void TickWild()
    {
        if (!HasFood || Tick % Rules.TickRate != 0) return;
        if (!_rangeReady) IndexWild();
        long second = Tick / Rules.TickRate;
        if (Sound != null)
            foreach (var (site,herd) in Food.Herds)
                if (herd.Count > 0 && (second+site*19)%51==0 && State.Buildings.TryGetValue(site,out var pen))
                {
                    var cue=herd.Species switch
                    {
                        StockKind.Cattle or StockKind.WaterBuffalo => GameCue.Lowing,
                        StockKind.Sheep or StockKind.Goats or StockKind.Alpacas or StockKind.Llamas => GameCue.Bleat,
                        StockKind.Ducks or StockKind.Geese => GameCue.Waterfowl,
                        StockKind.Chickens => GameCue.Songbird,
                        StockKind.Horses or StockKind.Donkeys or StockKind.Mules => GameCue.Whinny,
                        StockKind.Bees => GameCue.BeeHum,
                        StockKind.Dogs or StockKind.Pigs => GameCue.Growl,
                        _ => GameCue.Hooves
                    };
                    Sound.Invoke(cue,pen.Position,-1);
                }
        foreach (var g in Food.Wildlife)
        {
            if (g.Crew is { } party)
            {
                for (int i = party.Count - 1; i >= 0; i--)
                    if (!State.Citizens.TryGetValue(party[i],out var worker) || worker.Health <= 0 || worker.Wild?.Target != g.Id)
                        party.RemoveAt(i);
                if (party.Count == 0) g.Crew = null;
            }
            if (g.Count <= 0 || g.Plant != null || g.Traits.Speed == 0) continue;
            if (g.Crew != null || (second + g.Id) % 6 == 0) MoveHerd(g, second);
        }
        IndexWild();
        if (second == 1 || second % 4 == 0) RecruitWildWorkers();
    }

    private void MoveHerd(WildGroup g, long second)
    {
        var t = g.Traits;
        Point here = g.Position;
        float angle = g.Heading + MathF.Sin(second * .72f + g.Id) * 1.35f;
        float speed = t.Speed;
        float roam = t.Aquatic ? g.Beach == null || g.Region == WildRegion.Sea ? 7 : 1.7f : 13;
        if ((second + g.Id) % 24 == 0 && g.Crew == null)
        {
            g.Action = t.Aquatic ? WildAction.Swimming : t.Predator ? WildAction.Resting :
                (second + g.Id) % 48 == 0 ? WildAction.Grazing : WildAction.Drinking;
            return;
        }
        g.Action = t.Aquatic ? WildAction.Swimming : WildAction.Roaming;
        if (FoodRules.Migration && t.Migratory && !t.Aquatic && State.World.Seasons &&
            (CurrentSeason == Season.Winter || CropWeather(here) < .8f))
        {
            g.Action = WildAction.Migration;
            angle = MathF.PI / 2 + MathF.Sin(g.Id) * .6f;
            roam += 18;
        }
        if (here.DistanceTo(g.Home) > roam || t.Aquatic) angle = MathF.Atan2(g.Home.Y - here.Y,g.Home.X - here.X) + .65f;
        if (!t.Aquatic)
        {
            SenseHerd(here,t);
            var threat = _sense.Person;
            var town = _sense.Site;
            if (town != null && t.Predator && town.Kind == BuildingKind.Pasture && Day > g.LastMeal &&
                here.DistanceTo(town.Position) < 6 && FoodRules.Predators > .5f && !DogAssistance(town.Nation,here) && RaidPasture(town))
            {
                g.Action = WildAction.Feeding;
                g.LastMeal = Day;
                return;
            }
            bool attack = t.Predator && Day > g.LastMeal + 1 && FoodRules.Predators > .5f && town == null &&
                threat != null && threat.Position.DistanceTo(here) < 3 && threat.Unit == null &&
                !_people.Around(here,8).Any(c => c.Id != threat.Id && c.Position.DistanceTo(here)<8) &&
                !DogAssistance(threat.Nation,here) && (!FoodRules.Protection || Day > 6);
            if (attack)
            {
                threat!.Health = Math.Max(1,threat.Health - 5 * FoodRules.Predators);
                g.LastMeal = Day;
                g.Action = WildAction.Defence;
                Tell(threat.Nation,$"{threat.PersonalName} was injured by a {g.Name}.");
                return;
            }
            var predator = _sense.Predator;
            Point? avoid = town?.Position ?? predator?.Position;
            if (threat != null && threat.Position.DistanceTo(here) < t.Fear && t.Aggression < .5f) avoid = threat.Position;
            if (avoid is Point danger)
            {
                g.Action = WildAction.Fleeing;
                angle = MathF.Atan2(here.Y-danger.Y,here.X-danger.X);
                speed *= 1.3f;
            }
            else if (t.Predator && Day > g.LastMeal)
            {
                var prey = NearbyPrey(here,t);
                if (prey != null)
                {
                    if (here.DistanceTo(prey.Position) < 2)
                    {
                        Lose(prey, 1); g.LastMeal = Day; g.Action = WildAction.Feeding;
                        return;
                    }
                    g.Action = WildAction.Pursuit;
                    angle = MathF.Atan2(prey.Position.Y-here.Y,prey.Position.X-here.X);
                    speed *= 1.7f;
                }
            }
        }
        if (g.Crew != null && g.Action is WildAction.Roaming or WildAction.Swimming) speed *= .23f;
        if (!t.Aquatic && t.Size < .6f && g.Crew != null && g.Crew.Any(id =>
            State.Citizens.TryGetValue(id,out var worker) && worker.Wild is { Zone: > 0 } task &&
            FoodPlan(worker.Nation).Grounds.Any(z=>z.Id==task.Zone && z.Rank>=1 && z.Contains(here))))
            speed *= .15f;
        if (Sound != null && (second+g.Id)%174==0 && !t.Aquatic && t.Form is not WildForm.Rabbit)
            Sound.Invoke(t.Form switch
            {
                WildForm.Bird => GameCue.Songbird, WildForm.Duck => GameCue.Waterfowl,
                WildForm.Bovine => GameCue.Lowing, WildForm.Horse => GameCue.Whinny,
                WildForm.Goat => GameCue.Bleat, WildForm.Bee => GameCue.BeeHum,
                WildForm.Dog when g.Species==WildSpecies.Wolf => GameCue.Howl,
                WildForm.Cat or WildForm.Bear or WildForm.Boar or WildForm.Dog => GameCue.Growl,
                _ => GameCue.Hooves
            },here,-1);
        Point next = here + Point.Polar(angle,speed);
        if (t.Aquatic ? Water.Clear(here,next) :
            Navigation.Clear(here,next) && At(next) == null && At(Point.Lerp(here,next,.5f)) == null)
        {
            g.Position = next;
            g.Heading = angle;
        }
        else g.Heading = angle + 2.1f;
    }
}
