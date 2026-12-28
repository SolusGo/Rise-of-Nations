namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Legacy transport capacity is expressed in edible meal equivalents.
    // Subtract the occupied space that projection cannot show.
    private float CargoSpace(Building b, Resource material, int unloadingShip = 0)
    {
        float space = HasLocalInventories ? ReceivingCapacity(b, material, unloadingShip) - LocalStock(b, material) :
            Storage(b.Nation, material) - State.Nations[b.Nation].Amount(material);
        if (!HasFood || material != Resource.Food) return space;
        if (Food.Stores.TryGetValue(HasLocalInventories ? b.Id : -1 - b.Nation, out var store))
            space -= Math.Max(0, store.Bulk - store.Edible);
        return Math.Max(0, space);
    }

    // Call immediately before the carrier credits the generic projection.
    // A null destination means the portions were eaten or issued as rations.
    private void UnpackFood(Building? destination, List<FoodLot>? lots, float quantity)
    {
        if (!HasFood || lots is not { Count: > 0 } || quantity <= 0) return;
        var pantry = destination == null ? null : GetPantry(destination.Nation, destination.Id);
        if (pantry != null) Reconcile(pantry);
        // Multiple partial loads on one vessel need a single expiry order.
        foreach (var lot in lots.OrderBy(Remaining))
        {
            float part = Math.Min(lot.Amount, quantity);
            if (pantry != null) Append(pantry, lot.Kind, part, lot.Freshness, lot.Origin);
            lot.Amount -= part;
            quantity -= part;
            if (quantity <= 0) break;
        }
        lots.RemoveAll(l => l.Amount <= 0);
    }

    private void AgeFoodTransport()
    {
        float Expire(int owner, int source, List<FoodLot> lots, float cargo)
        {
            float rate = ClimateDecay(owner) * (ColdChain(owner,source) ? .45f : 1);
            foreach (var lot in lots)
            {
                float life = FoodCatalog.Get(lot.Kind).Life;
                if (life > 0) lot.Freshness -= rate / life;
                if (lot.Freshness > 0) continue;
                FoodPlan(owner).Waste += lot.Amount;
                cargo -= lot.Amount;
            }
            lots.RemoveAll(l => l.Freshness <= 0);
            return lots.Count == 0 ? 0 : Math.Max(0,cargo);
        }

        foreach (var train in State.Trains.Values)
            if (train.CargoLots is { Count: > 0 } lots && State.Railways.TryGetValue(train.Line, out var rail))
            {
                train.Load = Expire(rail.Nation, rail.From, lots, train.Load);
                if (train.Load == 0) train.CargoLots = null;
            }
        foreach (var vessel in State.Vessels.Values)
            if (vessel.CargoLots is { Count: > 0 } lots)
            {
                vessel.Hold[0] = Expire(vessel.Nation, vessel.FoodPort, lots, vessel.Hold[0]);
                if (vessel.Hold[0] == 0) { vessel.CargoLots = null; vessel.FoodPort = 0; }
            }
        if (!HasAges) return;
        foreach (var n in State.Nations)
        {
            var trips = Studies(n.Id).Trips;
            for (int i = trips.Count - 1; i >= 0; i--)
            {
                var t = trips[i];
                if (t.CargoLots is not { Count: > 0 } lots) continue;
                t.Load = Expire(n.Id, t.From, lots, t.Load);
                // Rider trips never own food. Free an empty freight slot even
                // if a blockade or closed road would prevent its return.
                if (t.Load <= 0) trips.RemoveAt(i);
            }
        }
    }
}
