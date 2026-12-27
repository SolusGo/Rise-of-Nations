using System.Collections.Immutable;

namespace Sovereign.Core;

public sealed class BattleSide
{
    public int Nation { get; set; }
    public int Commander { get; set; }
    public int Strength { get; set; }
    public int MilitaryLosses { get; set; }
    public int CivilianLosses { get; set; }
    public int StructuresLost { get; set; }
}

public sealed class Engagement
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public Point Position { get; set; }
    public long Began { get; set; }
    public int StartedDay { get; set; }
    public long LastAction { get; set; }
    public int? EndedDay { get; set; }
    public int Attacks { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SortedDictionary<int, int>? ServiceHits { get; set; }
    public BattleSide First { get; set; } = new();
    public BattleSide Second { get; set; } = new();
    public int[] Witnesses { get; set; } = [];
}

public readonly record struct CitizenIdentity(int? BirthNation, Culture Culture, Culture? CommunityCulture, Belief Belief)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<Culture> FurtherLanguages { get; init; }
    public static CitizenIdentity From(Citizen person) =>
        new(person.BirthNation, person.Culture, person.CommunityCulture, person.Belief)
        { FurtherLanguages = person.FurtherLanguages?.ToImmutableArray() ?? default };
}

public sealed record AcademicRecord(ResearchField Field, float Work, int Discoveries, int Mentor, int ReviewWins)
{
    public static AcademicRecord? From(ScholarCareer? c) => c is null ? null :
        new(c.Field, c.Work, c.Discoveries, c.Mentor, c.ReviewWins);
    public string Rank => ScholarCareer.Title(Work);
}

public sealed record ArchivedCitizen(int Id, int Nation, string Name, string Family, int Parent, int Household, float Age,
    int LastDay, string Occupation, string Cause, int ServiceDays, int Battle, ImmutableArray<int> Heirs, float Estate)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Emigrated { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AcademicRecord? Academic { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CitizenIdentity? Identity { get; init; }
}

public sealed partial class Simulation
{
    private int BattleGap => Rules.TickRate * 8;

    public Engagement? BattleRecord(int id) => State.ActiveBattles.GetValueOrDefault(id) ?? State.Battles.GetValueOrDefault(id);

    private void RecordCombat(int attacker, Citizen? soldier, Point from, int defender, Point to, Citizen? target, bool destroyed)
    {
        var casualty = target is { Health: <= 0 } ? target : null;
        Point centre = Point.Lerp(from, to, .5f);
        var engagement = State.ActiveBattles.Values.Where(b =>
                (b.First.Nation == attacker && b.Second.Nation == defender || b.Second.Nation == attacker && b.First.Nation == defender) &&
                Tick - b.LastAction <= BattleGap && b.Position.DistanceTo(centre) <= 24)
            .OrderBy(b => b.Position.DistanceTo(centre)).ThenBy(b => b.Id).FirstOrDefault();
        if (engagement is null)
        {
            var site = State.Settlements.Values.Where(t => t.AbandonedDay is null).MinBy(t => t.Center.DistanceTo(centre));
            string place = site?.Name ?? State.Nations[defender].Name;
            int id = State.NextBattleId++;
            engagement = new Engagement { Id = id, Name = $"{place} engagement #{id}", Position = centre,
                Began = Tick, StartedDay = Day, First = Side(attacker), Second = Side(defender),
                Witnesses = State.Nations.Where(n => n.Id == attacker || n.Id == defender || HasReconnaissance &&
                    VisibilityAt(n.Id, centre) == Sight.Visible).Select(n => n.Id).ToArray() };
            State.ActiveBattles.Add(engagement.Id, engagement);
            Record(HistoricalEventKind.Battle, attacker, engagement.Id, engagement.Name, centre, "Engagement began", defender,
                witnesses: engagement.Witnesses);
        }
        engagement.LastAction = Tick;
        engagement.Attacks++;
        var hits = engagement.ServiceHits ??= [];
        if (soldier is not null) Participate(soldier, target?.Unit is not null);
        if (target?.Unit is not null) Participate(target, false);

        void Participate(Citizen member, bool hitSoldier)
        {
            // A shot or a hit establishes service. Proximity by itself does not.
            if (hits.TryAdd(member.Id, 0))
                Record(HistoricalEventKind.MilitaryService, member.Nation, member.Id, member.PersonalName,
                    member.Position, $"{UnitName(member.Unit!.Value)} · {engagement.Name}", engagement.Id);
            if (hitSoldier && ++hits[member.Id] == 5)
                Record(HistoricalEventKind.Honour, member.Nation, member.Id, member.PersonalName,
                    member.Position, $"Distinguished service · {engagement.Name}", engagement.Id, 5);
        }
        var takingDamage = engagement.First.Nation == defender ? engagement.First : engagement.Second;
        if (casualty is not null && casualty.FinalBattle == 0)
        {
            casualty.FinalBattle = engagement.Id;
            if (casualty.Unit is null) takingDamage.CivilianLosses++;
            else takingDamage.MilitaryLosses++;
        }
        if (destroyed) takingDamage.StructuresLost++;

        BattleSide Side(int nation)
        {
            int commander = soldier is not null && soldier.Nation == nation
                ? State.Companies.GetValueOrDefault(soldier.Company)?.Commander ?? 0 : 0;
            int strength = _people.Around(centre, 26).Count(c => c.Nation == nation && c.Health > 0 && c.Unit is not null &&
                c.Position.DistanceTo(centre) <= 26);
            if (casualty?.Nation == nation && casualty.Unit is not null) strength++;
            return new BattleSide { Nation = nation, Commander = commander, Strength = strength };
        }
    }

    private void CloseBattles()
    {
        foreach (var engagement in State.ActiveBattles.Values.Where(b => Tick - b.LastAction > BattleGap).ToArray())
        {
            engagement.EndedDay = Day;
            engagement.ServiceHits = null;
            State.ActiveBattles.Remove(engagement.Id);
            State.Battles.Add(engagement.Id, engagement);
            int militaryDeaths = engagement.First.MilitaryLosses + engagement.Second.MilitaryLosses;
            int civilianDeaths = engagement.First.CivilianLosses + engagement.Second.CivilianLosses;
            Record(HistoricalEventKind.Battle, engagement.First.Nation, engagement.Id, engagement.Name, engagement.Position,
                $"Fighting ended · {militaryDeaths} military and {civilianDeaths} civilian deaths", engagement.Second.Nation,
                militaryDeaths + civilianDeaths, engagement.Witnesses);
        }
    }

    private void ArchiveCitizen(Citizen deceased)
    {
        var heirs = deceased.Wealth > 0 ? State.Citizens.Values.Where(c => c.Parent == deceased.Id && c.Nation == deceased.Nation &&
            c.Health > 0).OrderBy(c => c.Id).ToArray() : [];
        if (deceased.Wealth > 0)
        {
            float estate = deceased.Wealth;
            if (heirs.Length == 0)
            {
                State.Nations[deceased.Nation].Store(Resource.Gold, estate, float.PositiveInfinity);
                Record(HistoricalEventKind.Inheritance, deceased.Nation, deceased.Id, deceased.PersonalName, deceased.Position,
                    "Unclaimed savings transferred to the treasury", value: estate);
            }
            else
            {
                float share = estate / heirs.Length;
                for (int i = 0; i < heirs.Length; i++)
                {
                    var heir = heirs[i];
                    float award = i + 1 == heirs.Length ? estate - share * i : share;
                    heir.Wealth += award;
                    Record(HistoricalEventKind.Inheritance, heir.Nation, heir.Id, heir.PersonalName, heir.Position,
                        $"Inherited {award:0.##} gold from {deceased.PersonalName}", deceased.Id, award);
                }
            }
        }
        State.CitizenArchive[deceased.Id] = new ArchivedCitizen(deceased.Id, deceased.Nation, deceased.PersonalName, deceased.Family,
            deceased.Parent, deceased.Household, deceased.Age, Day, Occupation(deceased), deceased.DeathCause ?? "Unrecorded cause",
            deceased.ServiceDays, deceased.FinalBattle, heirs.Select(h => h.Id).ToImmutableArray(), deceased.Wealth)
        { Identity = State.World.LivingPopulation ? CitizenIdentity.From(deceased) : null,
          Academic = AcademicRecord.From(deceased.CareerStudy) };
    }
}
