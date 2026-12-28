namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static bool CarriesConvoyFood(Citizen worker) =>
        worker is { Health: > 0, Unit: null, Embarked: 0, CargoKind: Resource.Food, Cargo: > 0, CargoAlreadyCounted: true } &&
        (worker.Resupply is not null || worker.Freight is { Loaded: true, Material: Resource.Food });

    private static bool GuardedCargo(Citizen carrier) => CarriesConvoyFood(carrier) ||
        carrier is { Health: > 0, Unit: null, Embarked: 0, CartInUse: true, Cargo: > 0, CargoAlreadyCounted: true } ||
        carrier is { Health: > 0, Unit: null, Embarked: 0, Resupply: not null, Cargo: > 0, CargoAlreadyCounted: true };

    // Inspect visible threats along the first stretch and near the receiving
    // party. A distant sighting alone cannot detach a guard from another army.
    private void RequestConvoyGuard(Citizen worker, Point destination)
    {
        var country = State.Nations[worker.Nation];
        if (!country.Computer || !GuardedCargo(worker) || country.Administration.Paused ||
            FindEnemy(worker.Nation, worker.Position, 22, true) is null &&
            FindEnemy(worker.Nation, Point.Lerp(worker.Position, destination, .5f), 14, true) is null &&
            FindEnemy(worker.Nation, destination, 14, true) is null) return;
        var nearby = _people.Around(worker.Position, 22);
        if (nearby.Any(p => p.Health > 0 && p.Nation == worker.Nation &&
            p.Order == Order.Escort && p.Objective?.Id == worker.Id)) return;
        var available = nearby.Where(p => p.Nation == worker.Nation && p.Unit is UnitKind.Infantry or UnitKind.Scout or UnitKind.Militia or UnitKind.Spearman or UnitKind.Clubman &&
                p.Activity == Activity.Guarding && p.Order == Order.Hold && !p.Moving && p.Health > 45 &&
                p.Embarked == 0 && !p.Reserved && p.Stance != SoldierStance.Passive && !p.ReturningToSafety &&
                p.Company == 0 && p.JoiningCompany == 0 && p.DeploymentRally is null && p.Orders.Count == 0 &&
                !p.ManualMilitaryOrder && p.RamBlows == 0 && p.Position.DistanceTo(worker.Position) <= 22 &&
                country.Operation?.Participants?.Contains(p.Id) != true && FieldDays(p) >= 2)
            .OrderBy(p => p.Position.DistanceTo(worker.Position)).ThenBy(p => p.Id).Take(3);
        foreach (var guard in available)
        {
            var target = new FieldTarget(worker.Id, worker.Nation) { UntilDelivery = true };
            if (Command(worker.Nation, [guard.Id], Order.Escort, worker.Position, Formation.Column, objective: target) == 0)
                continue;
            Record(HistoricalEventKind.MilitaryService, worker.Nation, guard.Id, guard.PersonalName, worker.Position,
                $"Escorting {worker.PersonalName} on a {worker.CargoKind.ToString().ToLowerInvariant()} delivery", worker.Id);
            break;
        }
    }

    private void LostRationCarrier(Citizen person)
    {
        if (person.Resupply is not { } task || !person.CargoAlreadyCounted ||
            person.Cargo <= 0 || !State.Companies.TryGetValue(task.Company, out var company) ||
            company.Nation != person.Nation) return;
        // Collection already debited the depot. The load is lost with this
        // carrier and must neither be refunded nor charged a second time.
        if (person.CargoKind == Resource.Food) company.FoodLostInTransit += person.Cargo;
        company.FailedDeliveries++;
        string cause = $"{company.Name} lost {person.Cargo:0.##} {person.CargoKind.ToString().ToLowerInvariant()} with {person.PersonalName}";
        company.SupplyBlocker = cause;
        Record(person.CargoKind == Resource.Food ? HistoricalEventKind.FoodSupply : HistoricalEventKind.MilitarySupply,
            person.Nation, person.Id, person.PersonalName,
            person.Position, cause, company.Id, person.Cargo, [person.Nation]);
        Tell(person.Nation, $"{cause}. Review carriers and escorts in Companies.");
    }

    private Citizen? ConvoyScreen(Citizen attacker, Citizen carrier)
    {
        // Even focused attacks must get past a close, visible escort. No
        // protection through a wall, from a passive unit or from across a river.
        return _people.Around(carrier.Position, 4)
            .Where(g => g.Nation == carrier.Nation && g.Health > 0 && g.Embarked == 0 &&
                g.Unit is not (null or UnitKind.FlagBearer) && g.Stance != SoldierStance.Passive &&
                g.Order == Order.Escort && g.Objective?.Id == carrier.Id &&
                g.Position.DistanceTo(carrier.Position) <= 4 && CanSeeCitizen(attacker.Nation, g) &&
                Navigation.Clear(g.Position, carrier.Position, TravelBarrier(g.Nation)) &&
                !StructureScreens(attacker.Nation, attacker.Position, g.Position))
            .MinBy(g => g.Position.DistanceTo(attacker.Position));
    }

    private bool SeizeRations(Citizen attacker, Citizen carrier)
    {
        // Called only on an actual legal melee strike. Cargo left the store
        // at pickup, so there is no additional depot debit or treaty payment.
        if (attacker.Unit is not (UnitKind.Scout or UnitKind.Infantry) || !UsesFieldRations(attacker) ||
            !CarriesConvoyFood(carrier) || !Navigation.Clear(attacker.Position, carrier.Position, TravelBarrier(attacker.Nation)))
            return false;
        float available=carrier.Cargo;
        if(HasFood && carrier.CargoLots is {Count:>0} cargo)
        {
            // Depot freight can carry seed, compost and raw commodities as
            // well as meals. Only ready portions can refill a soldier's pack.
            if(cargo.Any(l=>!FoodCatalog.Get(l.Kind).Edible))return false;
            available=Math.Min(available,cargo.Sum(l=>l.Amount));
        }
        float taken = Math.Min(available, RationCapacity - attacker.Rations);
        if (taken < .001f) return false;
        if(HasFood && carrier.CargoLots is {} lots)
        {
            UnpackFood(null,lots,taken);
            if(lots.Count==0)carrier.CargoLots=null;
        }
        attacker.Rations += taken;
        carrier.Cargo -= taken;
        carrier.CargoAlreadyCounted = carrier.Cargo > 0;
        if (HasDiplomacy) ChangeRelation(carrier.Nation, attacker.Nation, -2, 3, "Raided a food convoy");
        string reason = $"Food convoy intercepted by {State.Nations[attacker.Nation].Name}. Lost {taken:0.##} food";
        Record(HistoricalEventKind.Raid, attacker.Nation, attacker.Id, attacker.PersonalName, carrier.Position,
            $"Seized {taken:0.##} food from {carrier.PersonalName}", carrier.Id, taken, [attacker.Nation, carrier.Nation]);
        Tell(attacker.Nation, $"{attacker.PersonalName} seized {taken:0.##} food from a convoy.");
        if (carrier.Resupply is { } task && State.Companies.TryGetValue(task.Company, out var company))
        {
            company.FoodSeized += taken;
            ReportFailedDelivery(carrier, company, reason);
        }
        else UnassignFreight(carrier, reason);
        return true;
    }
}
