namespace Sovereign.Core;

public enum SeatVote { Plurality, Runoff, RankedChoice, RegionalCollege }
public enum AccessionDisplay { Full, Compact, Dispatch, Silent }
public enum CabinetSelection { Personal, Merit, Coalition }

public sealed record SeatTerm(int Citizen, string Name, int Day, int Term, string Title, string Reason,
    string Family, int Parent, int BirthNation, int Age, string Occupation, int Service, PoliticalInterest Interest,
    string Personality, int[] Skills, string Ceremony, string Pledge)
{
    public string? Learned { get; set; }
    public int Successes { get; set; }
    public int Failures { get; set; }
    public int End { get; set; }
    public string Departure { get; set; } = "";
    public int Rival { get; set; }
    public int Ally { get; set; }
    public int Standing { get; set; } = 50;
    public int ForeignStanding { get; set; } = 50;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TermRegister? Register { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TermOutcomes? Outcomes { get; set; }
    public SeatTerm Copy() => this with { Skills = (int[])Skills.Clone(), Outcomes=Outcomes is {} prior ? prior with {} : null };
}

public sealed record Minister(int Citizen, int Day, int Score, int Loyalty, int Experience, int InterimUntil);
public sealed record DistrictTally(string Name, int[] Votes);
public sealed record SeatCount(int Day, int Term, SeatVote Method, DistrictTally[] Districts,
    int[][] Rounds, int[] Seats, int Eligible);

// Bounded counters survive the national journal rolling over. In a migrated
// campaign only record outcomes observed after the upgrade.
public sealed record TermOutcomes
{
    public int Since { get; init; }
    public int LastDay { get; set; }
    public int Days { get; set; }
    public int ShortPay { get; set; }
    public int ShortLocal { get; set; }
    public int ShortField { get; set; }
    public int Laws { get; set; }
    public int Reforms { get; set; }
    public int Repeals { get; set; }
    public int Kept { get; set; }
    public int Broken { get; set; }
    public int AgreementsKept { get; set; }
    public int AgreementsBroken { get; set; }
    public int AgreementsRepaired { get; set; }
    public int Hearings { get; set; }
    public int Upheld { get; set; }
    public int Joint { get; set; }
    public int Inherited { get; set; }

    internal void CloseDay(int day,bool payroll,bool local,bool field)
    {
        if(day<=LastDay)return;
        LastDay=day;
        Days++;
        if(payroll)ShortPay++;
        if(local)ShortLocal++;
        if(field)ShortField++;
    }

    internal bool Invalid(int start,int end)
    {
        long span=1L+end-Since;
        return Since<start || Since>end || Days<0 || LastDay>end ||
            (Days==0 ? LastDay!=0 : Days>1L+LastDay-Since) ||
            (uint)ShortPay>Days || (uint)ShortLocal>Days || (uint)ShortField>Days ||
            Laws<0 || Reforms<0 || Repeals<0 || (long)Laws+Reforms+Repeals>span ||
            Kept<0 || Broken<0 || (long)Kept+Broken>span || Hearings<0 || Hearings>span ||
            AgreementsKept<0 || AgreementsBroken<0 || (long)AgreementsKept+AgreementsBroken>span ||
            AgreementsRepaired<0 || AgreementsRepaired>span ||
            (uint)Upheld>Hearings || (uint)Joint>Hearings || (uint)Inherited>Hearings;
    }
}

public sealed class SeatLeadership
{
    public SeatTerm? Current { get; set; }
    public List<SeatTerm> History { get; set; } = [];
    public List<SeatCount> Counts { get; set; } = [];
    public SortedDictionary<Portfolio,Minister> Cabinet { get; set; } = [];
    public List<string> Proceedings { get; set; } = [];
    public int Approval { get; set; } = 50;
    public int CabinetRating { get; set; } = 50;
    public int LastDay { get; set; }
    public int NextReview { get; set; }
    public int CrownHeir { get; set; }
    public int RegentFor { get; set; }
    public int Deputy { get; set; }
    public int DisputeUntil { get; set; }
    public int LastElectionCall { get; set; }
    public int MaxOffices { get; set; } = 25;
    public bool Automatic { get; set; }
    public CabinetSelection Selection { get; set; }
    public SeatVote Voting { get; set; }
    public int Announced { get; set; }
    public AccessionDisplay Presentation { get; set; }
    public bool Mute { get; set; }
    public bool ForeignDispatches { get; set; } = true;
    public bool PauseElections { get; set; } = true;
    public bool PauseSuccession { get; set; } = true;
    public int LastDecision { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public LeadershipChallenge? Challenge {get;set;}
    public int LastChallengeDay {get;set;}
    public bool AllyDispatches {get;set;}=true;
    public bool RivalDispatches {get;set;}=true;
    public int CeremonyVolume {get;set;}=100;

    public SeatLeadership Clone()
    {
        var clone = (SeatLeadership)MemberwiseClone();
        clone.Current = Current?.Copy();
        clone.History = History.ConvertAll(h => h.Copy());
        clone.Counts = Counts.ConvertAll(c => c with {
            Districts = Array.ConvertAll(c.Districts, d => d with { Votes = (int[])d.Votes.Clone() }),
            Rounds = Array.ConvertAll(c.Rounds, r => (int[])r.Clone()), Seats = (int[])c.Seats.Clone() });
        clone.Cabinet = new(Cabinet);
        clone.Proceedings = [..Proceedings];
        return clone;
    }

    public void Validate(int today=int.MaxValue)
    {
        bool Invalid(SeatTerm? t) => t is null || t.Citizen <= 0 || t.Day < 1 || t.Name == null ||
            t.Personality == null || !SeatPersonalities.ByName.ContainsKey(t.Personality) ||
            t.Learned != null && !SeatPersonalities.ByName.ContainsKey(t.Learned) ||
            t.Skills is not { Length: 20 } || t.Skills.Any(v => v is < 0 or > 100) ||
            !Enum.IsDefined(t.Interest) || t.Standing is < 0 or > 100 || t.ForeignStanding is < 0 or > 100 ||
            t.Register?.Invalid(t.Day,t.End)==true ||
            t.Outcomes?.Invalid(t.Day,t.End>0?Math.Min(t.End,today):today)==true;
        if(LastChallengeDay<0||CeremonyVolume is <0 or >100||Challenge is {} p&&
            (p.Filed<1||p.Filed!=LastChallengeDay||p.Due!=(long)p.Filed+2||p.Incumbent<=0||
             p.Opponent<=0||p.Opponent==p.Incumbent||p.Term<=0||!Enum.IsDefined(p.Charter)||!Enum.IsDefined(p.Method)||
             p.Franchise is not (SuccessionMode.Parliament or SuccessionMode.PopularVote)))
            throw new InvalidDataException("Invalid leadership contest or ceremony settings.");
        if (Current != null && Invalid(Current) || History is null or { Count: > 64 } || History.Any(Invalid) ||
            Cabinet is null or { Count: > 25 } || Cabinet.Any(pair => !Enum.IsDefined(pair.Key) || pair.Value == null ||
                pair.Value.Citizen <= 0 || pair.Value.Score is < 0 or > 100 || pair.Value.Loyalty is < 0 or > 100 ||
                pair.Value.Experience is < 0 or > 20) || Proceedings is null or { Count: > 32 } ||
            Counts is null or { Count: > 2 } || Counts.Any(c => c == null || !Enum.IsDefined(c.Method) ||
                c.Seats is not { Length: > 0 and <= 6 } || c.Eligible < 1 || c.Districts == null || c.Rounds is not { Length: > 0 and <= 6 } ||
                c.Districts.Any(d => d?.Votes == null || d.Votes.Length != c.Seats.Length || d.Votes.Any(v => v < 0)) ||
                c.Rounds.Any(r => r == null || r.Length != c.Seats.Length || r.Any(v => v < 0))) ||
            Approval is < 0 or > 100 || CabinetRating is < 0 or > 100 || MaxOffices is < 1 or > 25 ||
            !Enum.IsDefined(Presentation) || !Enum.IsDefined(Selection) || !Enum.IsDefined(Voting))
            throw new InvalidDataException("Invalid leadership, election or cabinet record.");
    }

    internal void Note(int day, string text)
    {
        Proceedings.Add($"{new CampaignDate(day)}   ·   {text}");
        if (Proceedings.Count > 32) Proceedings.RemoveAt(0);
    }
}

public sealed partial class Simulation
{
    private static bool CanServe(Citizen c,int nation) =>
        c.Nation == nation && c.Health > 0 && c.Adult && c.Field is not { Captor:>=0 };

    private static int BoundedStanding(float amount) => Math.Clamp((int)MathF.Round(amount),0,100);
    public static SeatPersonality Disposition(Citizen c) =>
        SeatPersonalities.All[(int)(unchecked((uint)c.Id * 2654435761u + (uint)c.Parent * 97u) % (uint)SeatPersonalities.All.Length)];

    public static string AccessionRite(Government key,GovernmentRule rule) => key switch
    {
        Government.ElectiveKingdom when rule.Succession==SuccessionMode.Parliament => "Return of the royal electors",
        Government.GrandDuchy when rule.Succession==SuccessionMode.Hereditary => "Reading of the ducal patents",
        Government.Oligarchy when rule.Succession==SuccessionMode.Patricians => "Roll call of the trading houses",
        Government.ConstitutionalMonarchy when rule.Succession==SuccessionMode.Hereditary => "Oath before the Commons",
        Government.AbsoluteMonarchy when rule.Succession==SuccessionMode.Hereditary => "Sealing of the royal orders",
        Government.DualMonarchy when rule.Succession==SuccessionMode.Hereditary => "Assent of the two diets",
        Government.RegencyKingdom when rule.Succession is SuccessionMode.Appointment or SuccessionMode.Hereditary => "Delivery of the regency seal",
        Government.ImperialDynasty when rule.Succession==SuccessionMode.Hereditary => "Opening of the imperial archives",
        Government.MerchantCrown when rule.Succession==SuccessionMode.Hereditary => "Reading of the merchant privileges",
        Government.WarriorMonarchy when rule.Succession==SuccessionMode.Hereditary => "Inspection of the royal guard",
        Government.MaritimeKingdom when rule.Succession==SuccessionMode.Hereditary => "Salute of the royal fleet",
        Government.SacredKingship when rule.Succession==SuccessionMode.Hereditary => "Anointing of the sovereign",
        Government.MatrilinealKingdom when rule.Succession==SuccessionMode.Hereditary => "Reading of the maternal register",
        Government.RotatingCrown when rule.Succession==SuccessionMode.ClanRotation => "Passing the crown between houses",
        Government.PalaceAristocracy when rule.Succession==SuccessionMode.Patricians => "Opening audience of the chamberlain",
        Government.EnlightenedDespotism when rule.Succession==SuccessionMode.Hereditary => "Reading of the reform programme",
        Government.FederalMonarchy when rule.Succession==SuccessionMode.Hereditary => "Presentation of the regional banners",
        Government.ExiledMonarchy when rule.Succession==SuccessionMode.Hereditary => "Return of the estate keys",
        Government.RoyalProtectorate when rule.Succession==SuccessionMode.Appointment => "Investiture of the district protectors",
        Government.KnightlyMonarchy when rule.Succession==SuccessionMode.Hereditary => "Vigil of the two orders",
        Government.HereditaryPrincipality when rule.Succession==SuccessionMode.Hereditary => "Reading of the family settlement",
        Government.ScholarMonarchy when rule.Succession==SuccessionMode.Hereditary => "Convocation of the royal faculty",
        Government.CeremonialCrown when rule.Succession==SuccessionMode.Hereditary => "Public welcome of the new sovereign",
        Government.CityState when rule.Succession==SuccessionMode.PopularVote => "Allocation of the ward seats",
        Government.Charter when rule.Succession==SuccessionMode.Appointment => "Public reading of the guarantees",
        Government.SovereignAssembly when rule.Succession==SuccessionMode.Sortition => "Roll call in the civic square",
        Government.Commonwealth when rule.Succession==SuccessionMode.PopularVote => "Rededication of public service",
        Government.DirectDemocracy when rule.Succession==SuccessionMode.PopularVote => "Certification of the popular mandate",
        Government.FederalRepublic when rule.Succession==SuccessionMode.PopularVote => "Conference of the member states",
        Government.JudicialRepublic when rule.Succession==SuccessionMode.Examination => "Oath before the constitutional bench",
        Government.MunicipalLeague when rule.Succession==SuccessionMode.Parliament => "Convening of the host towns",
        Government.SortitionSenate when rule.Succession==SuccessionMode.Sortition => "Drawing of the first civic lot",
        Government.PresidentialRepublic when rule.Succession==SuccessionMode.PopularVote => "Presidential oath before the assembly",
        Government.SemiPresidentialRepublic when rule.Succession==SuccessionMode.PopularVote => "Countersignature of the premier",
        Government.RepresentativeDemocracy when rule.Succession==SuccessionMode.Parliament => "Certification of the districts",
        Government.ParticipatoryDemocracy when rule.Succession==SuccessionMode.PopularVote => "Opening of the public purse",
        Government.LiquidDemocracy when rule.Succession==SuccessionMode.PopularVote => "Return of delegated votes",
        Government.ConsensusDemocracy when rule.Succession==SuccessionMode.PopularVote => "Witnessing of the compact",
        Government.DeliberativeDemocracy when rule.Succession==SuccessionMode.Sortition => "Swearing of the citizen panel",
        Government.CouncilRepublic when rule.Succession==SuccessionMode.Parliament => "Procession of elected councils",
        Government.BicameralRepublic when rule.Succession==SuccessionMode.Parliament => "Joint reading of the returns",
        Government.ConstitutionalRepublic when rule.Succession==SuccessionMode.PopularVote => "Oath under the entrenched articles",
        Government.GreenRepublic when rule.Succession==SuccessionMode.Parliament => "Pledge to the protected groves",
        Government.SocialRepublic when rule.Succession==SuccessionMode.Parliament => "Renewal of social guarantees",
        Government.CooperativeRepublic when rule.Succession==SuccessionMode.GuildBallot => "Investiture by the workplace congress",
        Government.PirateDemocracy when rule.Succession==SuccessionMode.CrewBallot => "Hoisting of the elected colours",
        Government.FrontierDemocracy when rule.Succession==SuccessionMode.PopularVote => "Presentation of settlement charters",
        Government.DigitalDemocracy when rule.Succession==SuccessionMode.PopularVote => "Authentication of the public mandate",
        Government.CitizensInitiativeRepublic when rule.Succession==SuccessionMode.PopularVote => "Delivery of the petition books",
        Government.TownMeetingFederation when rule.Succession==SuccessionMode.ClanRotation => "Welcome in the host township",
        Government.RecallDemocracy when rule.Succession==SuccessionMode.PopularVote => "Reading of the recall provisions",
        Government.CoalitionCommonwealth when rule.Succession==SuccessionMode.Parliament => "Exchange of coalition pledges",
        Government.ImperialBureaucracy when rule.Succession==SuccessionMode.Examination => "Delivery of the unfinished docket",
        Government.Directorate when rule.Succession==SuccessionMode.Officers => "Exchange of command maps",
        Government.MilitaryDictatorship when rule.Succession==SuccessionMode.Officers => "Reading of the wing rolls",
        Government.PersonalistDictatorship when rule.Succession==SuccessionMode.Appointment => "Transfer of the executive seal",
        Government.OnePartyState when rule.Succession==SuccessionMode.Appointment => "Opening of the caucus books",
        Government.EmergencyGovernment when rule.Succession==SuccessionMode.Appointment => "Reading of the sunset clause",
        Government.SecurityState when rule.Succession==SuccessionMode.Appointment => "Muster of wardens and examiners",
        Government.CentralisedAutocracy when rule.Succession==SuccessionMode.Appointment => "Opening of the provincial dispatches",
        Government.TechnocraticDictatorship when rule.Succession==SuccessionMode.Examination => "Presentation of the national targets",
        Government.SupremeCouncil when rule.Succession==SuccessionMode.Appointment => "Counting of the six seals",
        Government.CorporateDictatorship when rule.Succession==SuccessionMode.CorporateBoard => "Inspection of the share register",
        Government.RevolutionaryDirectorate when rule.Succession==SuccessionMode.Appointment => "Charge of the founding delegates",
        Government.MilitaryJunta when rule.Succession==SuccessionMode.Officers => "Passage of the command baton",
        Government.SurveillanceRepublic when rule.Succession==SuccessionMode.Appointment => "Opening of the warrants ledger",
        Government.AuthoritarianFederation when rule.Succession==SuccessionMode.Appointment => "Division of provincial authority",
        Government.EmergencyProtectorate when rule.Succession==SuccessionMode.Appointment => "Reading of the territorial guarantee",
        Government.BureaucraticAbsolutism when rule.Succession==SuccessionMode.Examination => "Presentation of the code of procedure",
        Government.NationalUnityState when rule.Succession==SuccessionMode.Appointment => "Seating of the opposition",
        Government.CommandEconomyState when rule.Succession==SuccessionMode.Appointment => "Reading of the distribution schedule",
        Government.ExecutivePresidency when rule.Succession==SuccessionMode.Appointment => "Opening of the order paper",
        Government.ImperialViceroyalty when rule.Succession==SuccessionMode.Appointment => "Receipt of the provincial accounts",
        Government.ManagedDemocracy when rule.Succession==SuccessionMode.Appointment => "Opening of the observers’ gallery",
        Government.StrongmanRepublic when rule.Succession==SuccessionMode.Appointment => "Reading of the public pledge",
        Government.PermanentMobilisationState when rule.Succession==SuccessionMode.Officers => "Roll call of the reserve",
        Government.DissolvingAutocracy when rule.Succession==SuccessionMode.Appointment => "Surrender of the first civil key",
        Government.CrownOfConquest when rule.Succession==SuccessionMode.Hereditary => "Surrender of the territorial seals",
        Government.Meritocracy => "Reading of the national honours list",
        Government.EsportOrganization => "Team announcement", Government.FootballClub => "Supporters’ assembly",
        Government.Restaurant => "Presentation of the keys", Government.PirateRepublic => "Articles of the crew",
        Government.TradeUnion when rule.Succession==SuccessionMode.PopularVote => "Presentation of the wage book",
        Government.WorkersCooperative when rule.Succession==SuccessionMode.PopularVote => "Opening of the surplus ballot",
        Government.CommunistState when rule.Succession==SuccessionMode.Appointment => "Publication of the production schedule",
        Government.SocialistRepublic when rule.Succession==SuccessionMode.PopularVote => "Reading of the mixed charter",
        Government.SyndicalistFederation when rule.Succession==SuccessionMode.GuildBallot => "Exchange of supply pledges",
        Government.CouncilCommunism when rule.Succession==SuccessionMode.Parliament => "Reception of the workplace delegates",
        Government.AgrarianSocialism when rule.Succession==SuccessionMode.GrowerBallot => "Division of the common fields",
        Government.MarketSocialism when rule.Succession==SuccessionMode.Parliament => "Call for public tenders",
        Government.DemocraticSocialism when rule.Succession==SuccessionMode.Parliament => "Delivery of the electoral programme",
        Government.CommunalRepublic when rule.Succession==SuccessionMode.Parliament => "Unsealing of the common stores",
        Government.IndustrialCommune when rule.Succession==SuccessionMode.CraftBallot => "Inspection of the workshop tools",
        Government.ResourceDistributionCouncil when rule.Succession==SuccessionMode.Parliament => "Posting of the public queue",
        Government.LabourCommonwealth when rule.Succession==SuccessionMode.Parliament => "Recognition of completed labour",
        Government.PlannedFederation when rule.Succession==SuccessionMode.Parliament => "Conference of regional planners",
        Government.ParticipatorySocialism when rule.Succession==SuccessionMode.Parliament => "Presentation of the citizens’ proposals",
        Government.CooperativeConfederation when rule.Succession==SuccessionMode.GuildBallot => "Signing of the freight agreement",
        Government.PublicHousingState when rule.Succession==SuccessionMode.Parliament => "Proclamation of the housing guarantee",
        Government.UniversalProvisionRepublic when rule.Succession==SuccessionMode.Parliament => "Opening of the public clinic",
        Government.PostScarcityCollective when rule.Succession==SuccessionMode.Parliament => "Release of the common tools",
        Government.MutualAidCommune when rule.Succession==SuccessionMode.Parliament => "Reading of voluntary commitments",
        Government.TribalCouncil when rule.Succession==SuccessionMode.ClanRotation => "Seating of the two families",
        Government.HighlandClans when rule.Succession==SuccessionMode.ClanRotation => "Witnessing of the common boundary",
        Government.TundraCommune when rule.Succession==SuccessionMode.ClanRotation => "Lighting of the winter hearth",
        Government.WetlandCompact when rule.Succession==SuccessionMode.GrowerBallot => "Opening of the water gates",
        Government.TribalConfederacy when rule.Succession==SuccessionMode.ClanRotation => "Exchange of service oaths",
        Government.ElderCouncil when rule.Succession==SuccessionMode.ClanRotation => "Passing of the elder’s notes",
        Government.MatriarchalClan when rule.Succession==SuccessionMode.Hereditary => "Recognition of the household stewards",
        Government.WarriorTribe when rule.Succession==SuccessionMode.Champion => "Presentation of the champion’s standard",
        Government.HunterCouncil when rule.Succession==SuccessionMode.Champion => "Return of the game wardens",
        Government.GathererConfederation when rule.Succession==SuccessionMode.ClanRotation => "Marking of the fallow grounds",
        Government.RiverClanSociety when rule.Succession==SuccessionMode.ClanRotation => "Launch of the river circuit",
        Government.AncestralFellowship when rule.Succession==SuccessionMode.ClanRotation => "Recital of inherited duties",
        Government.SacredGroveCouncil when rule.Succession==SuccessionMode.Synod => "Gathering at the protected grove",
        Government.KinshipFederation when rule.Succession==SuccessionMode.ClanRotation => "Welcome of the guest household",
        Government.SeasonalCouncil when rule.Succession==SuccessionMode.ClanRotation => "Reading of the seasonal calendar",
        Government.GreatGatheringSociety when rule.Succession==SuccessionMode.ClanRotation => "Call to the distant households",
        Government.MountainClanCompact when rule.Succession==SuccessionMode.ClanRotation => "Transfer of the pass keys",
        Government.CoastalClanLeague when rule.Succession==SuccessionMode.ClanRotation => "Relief of the coastal watch",
        Government.OralTraditionCouncil when rule.Succession==SuccessionMode.ClanRotation => "Recitation before the new witness",
        Government.GiftEconomySociety when rule.Succession==SuccessionMode.ClanRotation => "Welcome of the gift bearer",
        _ when OfficeBook.For(rule.CatalogueNumber) is {} book&&book.Government==key&&book.Succession==rule.Succession=>book.Ceremony,
        Government.Parliamentary => "Confidence of the house",
        _ when rule.Name.Contains("Bouldering") => "Opening of the new routes",
        _ when rule.Name.Contains("Revolution") => "Declaration of the new order",
        _ when rule.Group == GovernmentGroup.Fantasy => "Procession of the seven lights",
        _ => rule.Succession switch
        {
            SuccessionMode.Hereditary => "Coronation", SuccessionMode.Officers => "Review of the colours",
            SuccessionMode.Synod => "Recognition by the conclave", SuccessionMode.CorporateBoard => "Executive appointment",
            SuccessionMode.Examination => "Reading of the honours", SuccessionMode.Sortition => "Drawing of the lots",
            SuccessionMode.Champion => "Award of the victor’s wreath", SuccessionMode.CrewBallot => "Oath on the quarterdeck",
            SuccessionMode.TeamBoard => "Season opening", SuccessionMode.Parliament => "Investiture of the delegates",
            SuccessionMode.ClanRotation => "Passing the speaking staff", SuccessionMode.KitchenSeniority => "First service",
            SuccessionMode.GuildBallot or SuccessionMode.CraftBallot => "Admission of the master",
            SuccessionMode.GrowerBallot => "Oath of the harvest", SuccessionMode.FacultyBallot => "Convocation",
            SuccessionMode.Patricians => "Assembly of estates", SuccessionMode.ShopkeeperBallot => "Opening of the exchange",
            SuccessionMode.SupporterBallot => "Members’ assembly", SuccessionMode.PopularVote => "Popular inauguration",
            _ => "Oath of office"
        }
    };

    private TermOutcomes? OutcomesToday(Nation n)
    {
        if(n.Ministry.Current is not {} term || term.Day>Day || term.End!=0)return null;
        return term.Outcomes??=new(){Since=Day};
    }

    private void ArchiveTerm(Nation n,string cause)
    {
        var m = n.Ministry;
        if (m.Current is not {} term) return;
        term.Departure = cause;
        term.End = Day;
        DepartOffice(n,term);
        m.History.Add(term);
        if (m.History.Count > 64) m.History.RemoveAt(0);
        m.Current = null;
    }

    private void RegisterAccession(Nation n,Citizen leader)
    {
        var m = n.Ministry;
        var office = n.Leader!;
        if (m.Current is {} former)
        {
            if (former.Citizen == leader.Id && former.Term == office.Sequence && former.Day == office.SinceDay) return;
            ArchiveTerm(n, former.Citizen == leader.Id ? "Renewed mandate" :
                State.CitizenArchive.GetValueOrDefault(former.Citizen)?.Cause ?? "Succeeded");
        }
        var previous = m.History.LastOrDefault(h => h.Citizen == leader.Id);
        var p = previous != null ? SeatPersonalities.ByName[previous.Personality] :
            m.History.Count == 0 && n.Profile?.FounderPersonality is {} name ? SeatPersonalities.ByName[name] : Disposition(leader);
        var job = LeadershipWorkplace(leader) is {} site ? Rules.Buildings[site].Name : leader.LastTrade ?? leader.Activity.ToString();
        var interest = Interest(leader);
        int[] skills = previous == null ? new int[20] : (int[])previous.Skills.Clone();
        if (previous == null)
        {
            for (int i=0; i<skills.Length; i++)
                skills[i] = 30 + (int)(unchecked((uint)(leader.Id * 73 + i * 157 + leader.Parent * 19)) % 31);
            skills[(int)p.Skill] += 12;
            skills[(int)LeadershipSkill.Command] += Math.Min(20,leader.ServiceDays);
            if (interest == PoliticalInterest.Scholarship) skills[(int)LeadershipSkill.Intelligence] += 15;
            if (interest == PoliticalInterest.Commerce) skills[(int)LeadershipSkill.Negotiation] += 15;
            if (interest == PoliticalInterest.Labour) skills[(int)LeadershipSkill.Resilience] += 15;
        }
        var rule = Policy(n.Id).Government;
        var ballot = CurrentElection(n);
        var pledge = ballot?.WinningCandidate().Priority;
        string promise = pledge is {} policy ? Rules.CivicPolicies.GetValueOrDefault(policy)?.Name ?? policy.ToString() :
            SeatPersonalities.Label(p.Priority);
        m.Current = new(leader.Id,leader.PersonalName,office.SinceDay,office.Sequence,rule.LeaderTitle,office.Reason,
            leader.Family,leader.Parent,leader.BirthNation ?? n.Id,(int)leader.Age,job,leader.ServiceDays,interest,p.Name,skills,
            AccessionRite(n.Profile!.Government,rule),promise)
        {
            Learned = previous?.Learned, Register=EnterOffice(n,leader,previous,ballot),
            Rival = ballot?.Candidates.Where(c => c.Citizen != leader.Id).MaxBy(c => c.Votes)?.Citizen ?? 0,
            Ally = m.Deputy == leader.Id ? 0 : m.Deputy,
            Standing = previous?.Standing ?? 50, ForeignStanding = previous?.ForeignStanding ?? 50
        };
        if (m.Deputy == leader.Id) m.Deputy = 0;
        if (m.CrownHeir == leader.Id) m.CrownHeir = 0;
        foreach (var key in m.Cabinet.Where(kv => kv.Value.Citizen == leader.Id).Select(kv => kv.Key).ToArray()) m.Cabinet.Remove(key);
        m.NextReview = Day;
        m.LastDecision = 0;
        if (office.Sequence == 1 && n.Computer) m.Automatic = true;
    }

    // A regent represents one ward. Older campaigns could withdraw the heir
    // while retaining a regent, leaving the same adult to trigger daily elections.
    private Citizen? ActiveWard(Nation n,SuccessionMode mode)
    {
        var m=n.Ministry;
        if(m.RegentFor<=0)return null;
        if(mode!=SuccessionMode.Hereditary||!State.Citizens.TryGetValue(m.RegentFor,out var ward)||
            ward.Health<=0||ward.Nation!=n.Id||ward.Field is {Captor:>=0})
        {
            m.CrownHeir=m.RegentFor=0;
            m.Note(Day,mode==SuccessionMode.Hereditary?"The regent continues after the loss of the heir.":"The new succession rule ended the regency.");
            return null;
        }
        m.CrownHeir=ward.Id;
        return ward;
    }

    public string? DesignateSuccessor(int nation,int id,bool deputy = false)
    {
        var n = State.Nations[nation];
        var m = n.Ministry;
        if (n.Leader == null || id == n.Leader.Citizen) return "Choose someone outside the current office.";
        var mode = Policy(nation).Government.Succession;
        if(!deputy&&m.RegentFor>0&&ActiveWard(n,mode) is {} ward&&id!=ward.Id)
            return "The regent holds office for "+ward.PersonalName+" until age 16.";
        if (!deputy && mode is not (SuccessionMode.Hereditary or SuccessionMode.Appointment))
            return "This charter does not permit a named heir.";
        if (id != 0 && (!State.Citizens.TryGetValue(id,out var person) || person.Nation != nation || person.Health <= 0 ||
            person.Field is { Captor:>=0 } || !person.Adult && (deputy || mode != SuccessionMode.Hereditary)))
            return "Choose a living eligible citizen of this nation.";
        if (deputy) m.Deputy = id;
        else
        {
            int natural = mode == SuccessionMode.Hereditary && id != 0 ? PresumptiveHeir(nation)?.Id ?? 0 : 0;
            if (natural>0 && natural!=id) m.DisputeUntil = Day + 8;
            int previous=m.CrownHeir;
            m.CrownHeir = id;
            if(n.Seat.Number==1 && previous!=id) DynastyNomination(n,id,natural);
        }
        m.Note(Day,(deputy ? "Deputy" : "Designated heir") + (id == 0 ? " withdrawn" : $" · {State.Citizens[id].PersonalName}"));
        return null;
    }

    public string? RetireLeader(int nation)
    {
        var n = State.Nations[nation];
        if (n.Leader is not {} office || office.SinceDay >= Day ||
            n.Ministry.LastElectionCall > 0 && Day - n.Ministry.LastElectionCall < 4) return "A new mandate must have time to settle.";
        if (!ReviewRoster(nation).Any(c => c.Id != office.Citizen && CanServe(c,nation))) return "No eligible successor.";
        n.Ministry.LastElectionCall = Day;
        n.Leader = office with { NextDay = Day };
        ReviewLeadership();
        return null;
    }
}
