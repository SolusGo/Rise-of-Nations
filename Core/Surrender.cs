namespace Sovereign.Core;

public sealed partial class Simulation
{
    private const int SurrenderDays = 12;

    // Check live positions, including transfers and casualties since the last census.
    // Attackers outside an intact wall cannot force a settlement to capitulate.
    private bool HoldsApproaches(int attacker, Settlement town)
    {
        if (town.Nation == attacker || !HasDiplomacy || town.AbandonedDay is not null || town.Residents <= 0 ||
            !MayFight(attacker, town.Nation) || VisibilityAt(attacker, town.Center) != Sight.Visible ||
            !State.Wars.Values.Any(w => w.Ended is null && SameParties(attacker, town.Nation, w.Declarer, w.Defender)))
            return false;
        int guards = 0, defenders = 0;
        foreach (var person in State.Citizens.Values)
        {
            if (person.Unit is null or UnitKind.FlagBearer || person.Health <= 0 || person.Embarked != 0 ||
                person.Nation != attacker && person.Nation != town.Nation ||
                person.Position.DistanceTo(town.Center) > 17) continue;
            if (person.Nation == town.Nation) defenders++;
            else if (person.Health >= Rules.Units[person.Unit.Value].Health * .35f &&
                (!UsesFieldRations(person) || person.Rations >= Rules.Meal) &&
                !StructureScreens(attacker, person.Position, town.Center))
                guards++;
        }
        return guards >= Math.Max(3, defenders + 2);
    }

    public SettlementPeaceTerms? SurrenderTerms(int attacker, int townId)
    {
        if (!State.Settlements.TryGetValue(townId, out var town) || town.OccupyingNation != attacker ||
            town.OccupationDays < 1 || !HoldsApproaches(attacker, town)) return null;
        return new SettlementPeaceTerms(townId, true, !town.Capital,
            CanCedeSettlement(town) ? town.Nation : null) { Surrender = true };
    }

    public string? DemandSurrender(int attacker, int townId)
    {
        var terms = SurrenderTerms(attacker, townId);
        if (terms is null) return "Hold the open approaches with three supplied soldiers and outnumber the defenders by two.";
        var town = State.Settlements[townId];
        if (State.DiplomaticOffers.Values.Any(o => o.Proposer == attacker && o.Receiver == town.Nation &&
            o.SettlementTerms is { Surrender: true } demand && demand.Town == townId && Day < o.UntilDay + 4))
            return "Allow eight days between surrender demands at this town.";
        var (offer, error) = ProposeTreaty(attacker, town.Nation, TreatyKind.WhitePeace, SurrenderDays, settlementTerms: terms);
        if (offer is null) return error;
        RecordDiplomacy(attacker, town.Nation, offer.Id, $"Demanded the surrender of {town.Name}");
        Tell(town.Nation, $"{State.Nations[attacker].Name} demands {town.Name}'s surrender. Review the terms in the embassy.");
        return null;
    }

    private void SeekSurrender(Settlement town, int occupier)
    {
        if (!State.Nations[occupier].Computer || State.World.Victory == VictoryMode.Dominion ||
            !State.Wars.Values.Any(w => w.Ended is null && w.ObjectiveSite == 0 &&
                SameParties(occupier, town.Nation, w.Declarer, w.Defender))) return;
        DemandSurrender(occupier, town.Id);
    }
}
