using System.Collections.Immutable;

namespace Sovereign.Core;

public sealed class BattleSide
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BattleSupplies? Supplies {get;set;}
    public int Nation { get; set; }
    public int Commander { get; set; }
    public int Routs { get; set; }
    public int PrisonersLost { get; set; }
    public int MissileHits { get; set; }
    public int MountedHits { get; set; }
    public int Engaged { get; set; }
    public int Shots { get; set; }
    public int Reinforcements { get; set; }
    public int Withdrawing { get; set; }
    public int[]? OpeningRoster { get; set; }
    public float Rations { get; set; }
    public int WoundedAtClose { get; set; }
    public int Survivors { get; set; }
    public int OfficersLost { get; set; }
    public int FriendlyHits {get;set;}
    public int FriendlyDeaths {get;set;}
    public int BatteriesHit { get; set; }
    public int LineBreaks { get; set; }
    public Dictionary<int,string>? Companies { get; set; }
    public Dictionary<int,string>? Formations { get; set; }
    public int Strength { get; set; }
    public int MilitaryLosses { get; set; }
    public int CivilianLosses { get; set; }
    public int StructuresLost { get; set; }
    public int KitsLost { get; set; }
    public int MountedCasualties { get; set; }
    public int ShotsLost { get; set; }
}

public sealed class Engagement
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public Point Position { get; set; }
    public long Began { get; set; }
    public int StartedDay { get; set; }
    public List<ContactFrame> Trace { get; set; }=[];
    public int? ControlAtContact { get; set; }
    public int? ControlAtClose { get; set; }
    public int[]? GroundAtContact { get; set; }
    public int[]? GroundAtClose { get; set; }
    public int ObjectiveSite {get;set;}
    public string? Objective {get;set;}
    public string? ObjectiveResult {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GroundReview? FollowUp {get;set;}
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

    public bool RenameBattle(int id,string name)
    {
        if(BattleRecord(id) is not {} battle || battle.EndedDay==null || State.World.Spectator ||
            battle.First.Nation!=0 && battle.Second.Nation!=0)return false;
        name=name.Trim();
        if(name.Length is 0 or >48 || name.Any(char.IsControl))return false;
        battle.Name=name;
        for(int i=0;i<State.History.Count;i++)
            if(State.History[i] is {Kind:HistoricalEventKind.Battle} entry && entry.Subject==id)
                State.History[i]=entry with {Name=name};
        return true;
    }

    private void FieldEvent(Citizen c,bool captured)
    {
        var battle=State.ActiveBattles.Values.LastOrDefault(b=>b.ServiceHits?.ContainsKey(c.Id)==true);
        if(battle==null)return;
        var side=battle.First.Nation==c.Nation?battle.First:battle.Second;
        if(captured)side.PrisonersLost++;else side.Routs++;
    }

    private void RecordCombat(int attacker, Citizen? soldier, Point from, int defender, Point to, Citizen? target, bool destroyed, bool missile=false, bool artillery=false,int directShots=0)
    {
        var casualty = target is { Health: <= 0 } ? target : null;
        Point centre = Point.Lerp(from, to, .5f);
        var engagement = State.ActiveBattles.Values.Where(b =>
                (b.First.Nation == attacker && b.Second.Nation == defender || b.Second.Nation == attacker && b.First.Nation == defender) &&
                Tick - b.LastAction <= BattleGap && b.Position.DistanceTo(centre) <= 24)
            .OrderBy(b => b.Position.DistanceTo(centre)).ThenBy(b => b.Id).FirstOrDefault();
        if (engagement is null)
        {
            var site = State.Settlements.Values.Where(t => t.AbandonedDay is null &&
                (!HasReconnaissance || VisibilityAt(attacker,t.Center)==Sight.Visible && VisibilityAt(defender,t.Center)==Sight.Visible))
                .MinBy(t => t.Center.DistanceTo(centre));
            string place = site?.Name ?? State.Nations[defender].Name;
            int id = State.NextBattleId++;
            engagement = new Engagement { Id = id, Name = $"{place} engagement #{id}", Position = centre,
                Began = Tick, StartedDay = Day, First = Side(attacker), Second = Side(defender),
                Witnesses = State.Nations.Where(n => n.Id == attacker || n.Id == defender || HasReconnaissance &&
                    VisibilityAt(n.Id, centre) == Sight.Visible).Select(n => n.Id).ToArray() };
            SurveyBattleGround(engagement,false);
            State.ActiveBattles.Add(engagement.Id, engagement);
            engagement.LastAction=Tick;
            FieldArmy.Flights.RemoveAll(shot=>{
                if(Tick-shot.Tick>BattleGap)return true;
                if(!Related(engagement,shot.Nation,shot.Defender,shot.Contact??shot.Target))return false;
                (engagement.First.Nation==shot.Nation?engagement.First:engagement.Second).Shots+=shot.Shots;
                return true;
            });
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
            var side = member.Nation==engagement.First.Nation ? engagement.First : engagement.Second;
            if (member.Company>0 && State.Companies.TryGetValue(member.Company,out var company))
                (side.Companies??=[]).TryAdd(company.Id,company.Name);
            if (InWing(member) is {} formation)
            {
                var units=side.Formations??=[];
                if(!units.ContainsKey(formation.Id))units.Add(formation.Id,$"{formation.Name} · {formation.Plan.Shape}");
                if(formation.Officer!=0)side.Commander=formation.Officer;
                if(member.Health<=0 && member.Id==formation.Officer && member.FinalBattle==0)side.OfficersLost++;
            }
            if (hits.TryAdd(member.Id, 0))
            {
                side.Engaged++;
                if(side.OpeningRoster is {} roster && Array.BinarySearch(roster,member.Id)<0)side.Reinforcements++;
                Record(HistoricalEventKind.MilitaryService, member.Nation, member.Id, member.PersonalName,
                    member.Position, $"{UnitName(member.Unit!.Value)} · {engagement.Name}", engagement.Id);
            }
            if (hitSoldier && ++hits[member.Id] == 5)
                Record(HistoricalEventKind.Honour, member.Nation, member.Id, member.PersonalName,
                    member.Position, $"Distinguished service · {engagement.Name}", engagement.Id, 5);
        }
        if(soldier!=null)
        {
            var side=engagement.First.Nation==attacker?engagement.First:engagement.Second;
            if(Rider(soldier))side.MountedHits++;
        }
        if(missile)
        {
            var side=engagement.First.Nation==attacker?engagement.First:engagement.Second;
            side.MissileHits++;
            side.Shots+=directShots;
            if(artillery)side.BatteriesHit++;
        }
        var takingDamage = engagement.First.Nation == defender ? engagement.First : engagement.Second;
        if(casualty is not null && casualty.FinalBattle==0)RegisterLoss(casualty,takingDamage,engagement);
        if (destroyed) takingDamage.StructuresLost++;
        RecordFront(engagement,from,to,attacker);

        BattleSide Side(int nation)
        {
            int commander = soldier is not null && soldier.Nation == nation
                ? State.Companies.GetValueOrDefault(soldier.Company)?.Commander ?? 0 : 0;
            var roster = _people.Around(centre,26).Where(c=>c.Nation==nation && c.Health>0 && c.Unit!=null &&
                c.Embarked==0 && c.Field is not {Captor:>=0} && c.Position.DistanceTo(centre)<=26).Select(c=>c.Id).ToList();
            if(casualty?.Nation==nation && casualty.Unit!=null)roster.Add(casualty.Id);
            roster.Sort();
            return new BattleSide { Nation=nation,Commander=commander,Strength=roster.Count,OpeningRoster=roster.ToArray() };
        }
    }

    private void RegisterLoss(Citizen casualty,BattleSide takingDamage,Engagement engagement)
    {
        casualty.FinalBattle = engagement.Id;
        if (casualty.Unit is null) takingDamage.CivilianLosses++;
        else
        {
            takingDamage.MilitaryLosses++;
            if(Rider(casualty))takingDamage.MountedCasualties++;
            if(casualty.Kit is {Equipped.Length:>0})takingDamage.KitsLost++;
            if(casualty.Unit==UnitKind.Archer && (casualty.Field!=null || UsesFieldRations(casualty) || RangedKit(casualty)))
                takingDamage.ShotsLost+=Arrows(casualty);
        }
    }

    private void CloseBattles()
    {
        if(FieldArmy.BattleSurveys.Count!=0)ReviewBattleGround();
        if(FieldArmy.Flights.Count>0)FieldArmy.Flights.RemoveAll(shot=>Tick-shot.Tick>BattleGap);
        foreach (var engagement in State.ActiveBattles.Values.Where(b => Tick - b.LastAction > BattleGap).ToArray())
        {
            engagement.EndedDay = Day;
            if(engagement.GroundAtContact!=null)
            {
                SurveyBattleGround(engagement,true);
                if(engagement.ObjectiveSite!=0 || engagement.GroundAtClose!.Any(owner=>owner>=-1))
                {
                    engagement.FollowUp=new(){Due=Tick+(long)Math.Ceiling(Rules.SecondsPerDay*Rules.TickRate)};
                    var pending=FieldArmy.BattleSurveys;
                    if(pending.Count>=64)
                    {
                        if(State.Battles.TryGetValue(pending[0],out var retired))retired.FollowUp=null;
                        pending.RemoveAt(0);
                    }
                    pending.Add(engagement.Id);
                }
            }
            if(engagement.ServiceHits is {} participants)
                foreach(int id in participants.Keys)
                {
                    if(!State.Citizens.TryGetValue(id,out var c) || c.Health<=0)continue;
                    var side=c.Nation==engagement.First.Nation?engagement.First:engagement.Second;
                    if(side.Nation!=c.Nation)continue;
                    side.Survivors++;
                    if(c.Field is {Routed:false,UnderOrders:true} && InWing(c)?.Action is Manoeuvre.Retreat or Manoeuvre.FallBack)
                        side.Withdrawing++;
                    if(c.Unit is {} kind && c.Health<Rules.Units[kind].Health)side.WoundedAtClose++;
                }
            if(engagement.Trace.Count>0) RecordFront(engagement,default,default,0,true);
            engagement.First.OpeningRoster=engagement.Second.OpeningRoster=null;
            // Use actual participants before the per-hit map is discarded.
            if(engagement.ServiceHits is {Count:>0})
            {
                RecordRoyalCommand(engagement,engagement.First);
                RecordRoyalCommand(engagement,engagement.Second);
            }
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

    // All pending casualties already have nonpositive health. Removing one cannot
    // change the surviving children of another. Only keep families with an
    // estate, and never keep the index across a tick or a player command.
    private Dictionary<(int Parent, int Nation), List<Citizen>?>? BatchHeirs(Citizen[] deaths)
    {
        if (deaths.Length < 2) return null;
        Dictionary<(int, int), List<Citizen>?>? groups = null;
        foreach (var person in deaths)
            if (person.Wealth > 0) (groups ??= [])[(person.Id, person.Nation)] = null;
        if (groups == null) return null;
        foreach (var child in State.Citizens.Values)
        {
            var key = (child.Parent, child.Nation);
            if (child.Health > 0 && groups.TryGetValue(key, out var children))
            {
                if (children == null) groups[key] = children = [];
                children.Add(child);
            }
        }
        return groups;
    }

    private void ArchiveCitizen(Citizen deceased, Dictionary<(int Parent, int Nation), List<Citizen>?>? families = null)
    {
        Citizen[] heirs = [];
        if (deceased.Wealth > 0)
        {
            if (families == null)
                heirs = State.Citizens.Values.Where(c => c.Parent == deceased.Id && c.Nation == deceased.Nation &&
                    c.Health > 0).OrderBy(c => c.Id).ToArray();
            else if (families[(deceased.Id, deceased.Nation)] is { } children)
                heirs = children.OrderBy(c => c.Id).ToArray();
        }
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
