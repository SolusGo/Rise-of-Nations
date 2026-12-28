namespace Sovereign.Core;

public sealed partial class Simulation
{
    public const int CartFee = 2;

    public float PackCapacity(int nation) => 10 + ShippingBonus(nation);
    public float CartCapacity(int nation) => 28 + ShippingBonus(nation) +
        (HasAges && HasService(State.Nations[nation],"weighed-trade") ? 4 : 0);

    // One working citizen drives one hired team. Pay its hire and fodder
    // only at pickup, after checking reservations and actual demand.
    private bool CanHireCart(int nation, bool permitted, float floor = 0)
    {
        var owner = State.Nations[nation];
        return (!HasAges||owner.Research.Completed.Contains("wheel")) && (permitted || owner.Computer && !owner.Administration.Paused) &&
            owner.Treasury >= CartFee + Math.Max(floor, owner.Computer ? 75 : 0);
    }

    private float LoadTeam(Citizen worker, float demand, bool hire, float floor = 0)
    {
        float pack = PackCapacity(worker.Nation)*(HasFood?PackAnimalBonus(worker.Nation,worker.Position):1);
        worker.CartInUse = demand > pack + .001f && CanHireCart(worker.Nation, hire, floor);
        if (!worker.CartInUse) return Math.Min(pack, demand);
        State.Nations[worker.Nation].Spend(Resource.Gold, CartFee);
        return Math.Min(CartCapacity(worker.Nation), demand);
    }

    private static float TeamSpeed(float roadSpeed) => roadSpeed > 1 ? roadSpeed * 1.2f : .9f;

    private void LostFreightCart(Citizen worker)
    {
        if (!worker.CartInUse || worker.Freight is not { Loaded: true } trip || worker.Cargo <= 0) return;
        string loss = $"Lost a cart with {worker.Cargo:0.##} {worker.CargoKind.ToString().ToLowerInvariant()} en route to depot #{trip.Destination}";
        Record(HistoricalEventKind.Salvage, worker.Nation, worker.Id, worker.PersonalName, worker.Position,
            loss, trip.Destination, worker.Cargo, [worker.Nation]);
        Tell(worker.Nation, loss + ". Assign guards to exposed routes.");
    }
}
