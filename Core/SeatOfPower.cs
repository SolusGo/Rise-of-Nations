namespace Sovereign.Core;

// Computed at the existing daily census, including spokespeople for each interest.
// Retain the last poll across saves so a mid-day reload cannot change a vote.
public sealed class SeatCensus
{
    public int[] Members { get; set; } = new int[8];
    public int[] Speaker { get; set; } = new int[8];
    public float[] Mood { get; set; } = new float[8];
    public int Adults { get; set; }
    public int Unhoused { get; set; }
    public int Veterans { get; set; }
    public int Hungry { get; set; }
    internal void Begin()
    {
        Adults = Unhoused = Veterans = Hungry = 0;
        Array.Clear(Members);
        Array.Clear(Speaker);
        Array.Clear(Mood);
    }
    internal void Add(Citizen c, PoliticalInterest interest)
    {
        int i = (int)interest;
        Adults++;
        if (c.Home == 0) Unhoused++;
        if (c.ServiceDays > 0 && c.Unit == null) Veterans++;
        if (c.Hunger >= 20 || c.ShortMeals>0) Hungry++;
        if (Members[i]++ == 0) Speaker[i] = c.Id;
        Mood[i] += c.Happiness;
    }
}

public sealed record DecisionReceipt(int Government,int Term,int Leader,int Fee,double NetGold,int Trust,int Legitimacy)
{
    internal bool IsValid()=>Government is >=1 and <=765&&Term>=1&&Leader>=1&&Fee>=0&&
        double.IsFinite(NetGold)&&Math.Abs(NetGold)<=int.MaxValue&&Trust is >=-100 and <=100&&Legitimacy is >=-100 and <=100;
}

public sealed record SeatLog(int Day, string Subject, string Text, int Trust)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DecisionReceipt? Decision {get;init;}
}
public sealed record OpinionPoll(int Day, int Approval, int Prosperity, int Security, int Food,
    int Regions, int Trust, int Legitimacy, int Popularity, int Stability, int Cabinet, int Mood);

public sealed partial class SeatState
{
    public int Number { get; set; }
    public int Founded { get; set; }
    public int Reviewed { get; set; }
    public int Acted { get; set; }
    public int Legislated { get; set; }
    public int Reformed { get; set; }
    public int Trust { get; set; } = 55;
    public int Legitimacy { get; set; } = 60;
    public bool Protected { get; set; }
    public bool SingleCity { get; set; }
    public bool DelegateActions { get; set; }
    public bool DelegateLaws { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool DelegateProgrammes {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int NextProgramme {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PublicProgramme? Programme {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DecisionOrders? Orders {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ForeignOffice? Office {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<CharterChange>? Transitions {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SeatLegacy? Legacy {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CharterRecord? Distinctions {get;set;}
    public int Reserve { get; set; } = 20;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int ProtectedPaydays {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CoalitionRecord? Parties {get;set;}
    public int Coalition { get; set; } = -1;
    public int CoalitionEnd { get; set; }
    public SortedDictionary<int,SeatFaction> Factions { get; set; } = [];
    public int[] Relations { get; set; } = new int[8];
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SeatWorksOrder? WorksOrder {get;set;}
    public SeatProject? Project { get; set; }
    public SeatCensus Census { get; set; } = new();
    public List<SeatLog> Log { get; set; } = [];
    public List<OpinionPoll> Polls { get; set; } = [];
    public SortedDictionary<int,int> Statutes { get; set; } = [];
    public SortedSet<string> Honours { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GuildWorks? Guild {get;set;}
    public SortedDictionary<string,int> Accounts { get; set; } = new();
    public int Read(string key, int fallback = 0) => Accounts.GetValueOrDefault(key, fallback);
    internal void Set(string key, int value) => Accounts[key] = value;
    internal void Add(string key, int delta, int initial = 0) => Set(key, Math.Clamp(Read(key,initial)+delta, -1000000, 1000000));
    internal void Validate(int day, int number)
    {
        if(Guild!=null && number!=191)throw new InvalidDataException("Foreign commission ledger.");
        if(ProtectedPaydays is not (0 or 1 or 2 or 4))throw new InvalidDataException("Invalid protected paydays.");
        if(NextProgramme<0 || NextProgramme>day+12)throw new InvalidDataException("Invalid sponsorship calendar.");
        Programme?.Validate(this,day);
        Hearing?.Validate(this,day);
        Project?.Validate();
        if(Project is {} p)p.Publication?.Validate(p.Output,day);
        CoalitionRecord.Validate(this,day);
        DivisionRecord.Validate(Divisions,day);
        CharterChange.Validate(Transitions,day,number);
        WorksOrder?.Validate(day,number);
        if(WorksOrder!=null && Project!=null)throw new InvalidDataException("An institution cannot have two open projects.");
        Orders?.Validate(day);
        Legacy?.Validate(day,number);
        Distinctions?.Validate(day,number);
        if (Number != number || Founded < 1 || Founded > day || Reviewed > day || Acted > day ||
            Legislated > day || Reformed > day || Trust is < 0 or > 100 || Legitimacy is < 0 or > 100 ||
            Coalition is < -1 or > 7 || Factions==null || Factions.Count>8 ||
            Factions.Any(p=>p.Key is <0 or >7 || p.Value==null || (int)p.Value.Group!=p.Key || p.Value.Elections is null or {Count:>6} || !SeatLaw.Book.ContainsKey(p.Value.Priority)) || Reserve is < 0 or > 10000 ||
            Census == null || Census.Members is not {Length:8} || Census.Speaker is not {Length:8} ||
            Census.Mood is not {Length:8} || Census.Mood.Any(x=>!float.IsFinite(x)) || Census.Adults < 0 ||
            Census.Members.Any(x=>x<0) || Census.Members.Sum(x=>(long)x)!=Census.Adults ||
            Relations is not {Length:8} || Relations.Any(x=>Math.Abs((long)x)>30) ||
            Accounts == null || Accounts.Count > 128 || Accounts.Any(e=>e.Key.Length>64 || Math.Abs((long)e.Value)>1000000) ||
            Statutes == null || Statutes.Count > 20 || Statutes.Any(p=>!SeatLaw.Book.ContainsKey(p.Key) || p.Value<0) ||
            Statutes.Keys.GroupBy(k=>SeatLaw.Book[k].Domain).Any(g=>g.Count()>1) ||
            Log == null || Log.Count>80 || Log.Any(e=>e?.Subject == null || e.Text == null || e.Day>day || e.Decision?.IsValid()==false) ||
            Polls == null || Polls.Count>30 || Polls.Any(p=>p==null || p.Day>day) || Honours == null || Honours.Count>765)
            throw new InvalidDataException("Invalid national institution, political history or census.");
        if(Number is >=67 and <=80) SeatMandateRules.Validate(this);
        if(Number is >=81 and <=100) SeatCollectiveRules.Validate(this);
        if(Number is >=101 and <=120) SeatKinRules.Validate(this);
        if(Number is >=121 and <=135) SeatFeudalRules.Validate(this);
        if(Number is >=136 and <=150) SeatSynodRules.Validate(this);
        if(Number is >=151 and <=165) SeatFaithRules.Validate(this);
        if(Number is >=166 and <=178) SeatLegionRules.Validate(this);
        if(Number is >=179 and <=190) SeatDefenceRules.Validate(this);
        if(Number is >=191 and <=202) SeatEnterpriseRules.Validate(this);
        if(Number==193 && Read("unveil")>day+3)
            throw new InvalidDataException("Collection launch beyond the next season.");
        if(Number is >=203 and <=214) SeatCommerceRules.Validate(this);
        if(Number is >=215 and <=225) SeatVentureRules.Validate(this);
        if(Number is >=226 and <=240) SeatFinanceRules.Validate(this);
        if(Number is >=241 and <=253) SeatScienceRules.Validate(this);
        if(Number is >=254 and <=265) SeatLaboratoryRules.Validate(this);
        if(Number is 266) SeatExamRules.Validate(this);
        if(Number is >=267 and <=280) SeatEducationRules.Validate(this);
        if(Number is >=281 and <=290) SeatHealthRules.Validate(this);
        if(Number is >=291 and <=300) SeatAgrarianRules.Validate(this);
        if(Number is >=301 and <=310) SeatHarvestRules.Validate(this);
        if(Number is >=311 and <=320) SeatWorksRules.Validate(this);
        if(Number is >=321 and <=330) SeatWorkshopRules.Validate(this);
        if(Number is >=331 and <=340) SeatTransitRules.Validate(this);
        if(Number is 361 or 362 or >=364 and <=370) SeatAthleticsRules.Validate(this);
        if(Number is >=371 and <=380) SeatSportsRules.Validate(this);
        if(Number is >=341 and <=350) SeatNetworkRules.Validate(this);
        if(Number is >=382 and <=390) SeatGamingRules.Validate(this);
        if(Number is >=391 and <=400) SeatGamesRules.Validate(this);
        if(Number is >=401 and <=412) SeatArtsRules.Validate(this);
        if(Number is >=351 and <=360) SeatLeagueRules.Validate(this);
        if(Number is >=426 and <=440) SeatMediaRules.Validate(this);
        if(Number==363 && (Read("projectGain") is not (0 or 6 or 9) || (Read("projectGain")==0)!=(Read("projectOwner")==0) ||
            Read("projectOwner")!=0 && !Enumerable.Range(0,3).Any(i=>Read("player"+i)==Read("projectOwner") && Read("tries"+i)>0)))
            throw new InvalidDataException("Invalid active climbing project.");
        if(Number==381 && (Read("studied")<0 || Read("studied")>Read("fixture") || Read("fixture")>day || Read("reviews")<0 ||
            Read("reviews")>Read("wins")+Read("losses")))throw new InvalidDataException("Invalid match review.");
        if(Number is 357 or 363 or 381)SeatClubRecord.Validate(this,day);
        if(Number==441)SeatRestaurantRules.Validate(this);
        if(Number is >=442 and <=453) SeatCulinaryRules.Validate(this);
        if(Number is >=413 and <=425) SeatEntertainmentRules.Validate(this);
        if(Number is >=454 and <=465) SeatHospitalityRules.Validate(this);
        if(Number is >=466 and <=475) SeatOutlawRules.Validate(this);
        if(Number is >=476 and <=485) SeatExileRules.Validate(this);
        if(Number is >=486 and <=500) SeatSecretRules.Validate(this);
        if(Number is >=501 and <=515) SeatNomadRules.Validate(this);
        if(Number is >=536 and <=550) SeatEcologyRules.Validate(this);
        if(Number==518)SeatPirateRules.Validate(this);
        if(Number==518 && (Read("prizeDay")<0 || Read("prizeDay")>day || Read("appealed")<0 || Read("appealed")>Read("prizes") ||
            Read("returned")<0 || Read("prizeDay")!=0 && (Read("prizeShip")<=0 || Read("prizeFlag")<=0 ||
            Read("prizeShip")==Read("prizeFlag"))))throw new InvalidDataException("Invalid historical prize record.");
        if(Number is 516 or 517 or >=519 and <=535) SeatMaritimeRules.Validate(this);
        if(Number is >=551 and <=565) SeatRevolutionRules.Validate(this);
        if(Number is >=581 and <=595) SeatDystopiaRules.Validate(this);
        if(Number is >=566 and <=580) SeatUtopiaRules.Validate(this);
        if(Number is >=596 and <=610) SeatFantasyRules.Validate(this);
        if(Number is >=626 and <=640) SeatStellarRules.Validate(this);
        if(Number is >=611 and <=625) SeatRealmRules.Validate(this);
        if(Number is >=660 and <=668 && (Read("committed") is <0 or >1 || Read("pledge") is <0 or >1 ||
            Read("practicum") is <0 or >1 || Read("publications")>Read("correct") || Read("witnessed")>Read("fulfilled") ||
            Read("visits")>Read("rescues") || Read("benefit")>Read("appearance") || Read("peace")>day+3))
            throw new InvalidDataException("Invalid personal commitment.");
        if(Number==736 && (Read("towers") is <0 or >5 || Read("works") is <0 or >5 || Read("college") is <0 or >4 ||
            Read("college")>Read("works") || Read("pressure") is <0 or >32 || Read("lectureDay")<0 || Read("lectureDay")>day ||
            Enumerable.Range(0,5).Any(i=>Read("tier"+i)<0 || i>=Read("towers") && Read("tier"+i)!=0)))
            throw new InvalidDataException("Invalid vertical capital register.");
        SeatGoalRules.Validate(this,day);
        if(Number is >=641 and <=655) SeatFutureRules.Validate(this);
        if(Number is >=656 and <=659) SeatOriginRules.Validate(this);
        if(Number is >=669 and <=681) SeatCharactersRules.Validate(this);
        if(Number is >=682 and <=695) SeatPersonaRules.Validate(this);
        if(Number is >=696 and <=715)
        {
            SeatInternetRules.Validate(this);
            if(Read("replyDue")>day+2)throw new InvalidDataException("Invalid community reply date.");
        }
        if(Number is >=737 and <=750) SeatExperimentRules.Validate(this);
        if(Number is >=716 and <=735) SeatHobbyRules.Validate(this);
        if(Number is >=751 and <=765) SeatAbsurdRules.Validate(this);
        if(Number==1)SeatDynastyRules.Validate(this);
        if(Number is >=56 and <=65) SeatExecutiveRules.Validate(this);
        if(Number is >=2 and <=25) SeatRoyalRules.Validate(this);
        if(Number==4) SeatPatricianRules.Validate(this,day);
        if(Number is 5 or 6) SeatPrerogativeRules.Validate(this,day);
        if(Number is 7 or 8) SeatRegencyRules.Validate(this,day);
        if(Number is 9 or 10) SeatDynasticRules.Validate(this,day);
        if(Number==11) SeatStandardRules.Validate(this,day);
        if(Number is 12 or 13) SeatVotiveRules.Validate(this,day);
        if(Number is 14 or 15) SeatHouseRules.Validate(this,day);
        if(Number is 16 or 17) SeatPalaceRules.Validate(this,day);
        if(Number is >=18 and <=25) SeatDistrictRules.Validate(this,day);
        if(Number is >=26 and <=55) SeatRepublicRules.Validate(this);
        if(Number==66)
        {
            CorporateTender.Validate(this,day);
            var sites=new HashSet<int>();
            var people=new HashSet<int>();
            if(Read("controlled") is <0 or >5 || Read("opposition") is <0 or >12)
                throw new InvalidDataException("Invalid concession count or opposition.");
            for(int i=0;i<5;i++)
            {
                int site=Read("site"+i),owner=Read("holder"+i),rep=Read("trust"+i);
                if(site==0 && owner==0 && rep==0)continue;
                if(site<=0 || owner<=0 || rep<0 || !sites.Add(site) || !people.Add(owner) || rep!=0 && !people.Add(rep))
                    throw new InvalidDataException("Invalid or duplicated industrial franchise.");
            }
        }
    }
}

public sealed partial class NationPolicy
{
    private float[]? _legislation;
    internal void UpdateLegislation(SeatState seat)
    {
        if (_legislation != null) Array.Clear(_legislation);
        void Change(NationEffect e, float value)
        {
            if (value == 0) return;
            _legislation ??= new float[_effects.Length];
            float limit = e == NationEffect.Happiness ? 10 : .3f;
            _legislation[(int)e] = Math.Clamp(_legislation[(int)e]+value,-limit,limit);
        }
        foreach (int id in seat.Statutes.Keys)
        {
            var law = SeatLaw.Book[id];
            Change(law.Gain,law.Benefit);
            Change(law.Loss,law.Cost);
        }
        if(seat.Programme is {Earned:true} programme)Change(programme.Effect,PublicProgramme.Bonus(programme.Effect));
        if(seat.Office?.Accord is {Getting:true} treaty)
        {
            var effect=CharterAccord.Service(treaty.PartnerCharter);
            Change(effect,PublicProgramme.Bonus(effect));
        }
        InstitutionalEffects(seat,Change);
    }
}

public sealed partial class Simulation
{
    public bool MayFoundTown(int nation) => !State.Nations[nation].Seat.SingleCity;

    private void PrepareSeats(bool loaded)
    {
        foreach (var n in State.Nations) PrepareSeat(n,loaded);
        if (loaded) return;
        foreach (var person in State.Citizens.Values)
            if (person.Adult && person.Health > 0) State.Nations[person.Nation].Seat.Census.Add(person, Interest(person));
    }

    private void PrepareSeat(Nation n, bool loaded)
    {
        var rule = Policy(n.Id).Government;
        if (loaded)
        {
            if (n.Ministry == null || n.Seat == null) throw new InvalidDataException("Missing government state.");
            n.Ministry.Validate(Day);
            (n.Agenda ?? throw new InvalidDataException("Missing political agenda.")).Validate();
            n.Seat.Validate(Day,rule.CatalogueNumber);
            ValidateProgramme(n);
            ValidatePaySales(n.Money,Day);
            n.Money.Notes?.Validate(Day,State.NextId);
            n.Seat.Office?.Validate(Day,n.Id,State.Nations.Count);
            ValidateForeignHouseholds(n);
            ValidateExchange(n);
        }
        else
        {
            n.Seat = new() { Number = rule.CatalogueNumber, Founded = Day, Reviewed = Day };
            if (n.Leader is {} incumbent && State.Citizens.TryGetValue(incumbent.Citizen,out var serving))
            {
                RegisterAccession(n,serving);
                n.Ministry.Announced = incumbent.Sequence;
                n.Seat.Set("reign",incumbent.Sequence);
            }
            Minute(n,rule.Name,Day==1 ? "Founding charter" : "National register opened. Existing offices and obligations retained.");
        }
        if (loaded && SettlementOfCrown(n.Seat)!=null) ApplySuccessionSettlement(n,false);
        if (rule.CatalogueNumber == 736) n.Seat.SingleCity = true;
        Policy(n.Id).UpdateLegislation(n.Seat);
        Policy(n.Id).ReviewTraditions(n, Day);
    }

    private void ChangeSeat(Nation n,string oldName)
    {
        var rule = Policy(n.Id).Government;
        var s = n.Seat;
        if (SettlementOfCrown(s)!=null) ApplySuccessionSettlement(n,false);
        EndStateVisits(n.Id,"The charter changed.");
        Policy(n.Id).ReviewTraditions(n, Day);
        if(s.Read("personalState")==1)
        {
            RecordCareer(s,false,"Charter changed");
            Minute(n,"Personal challenge","The charter change ends the outstanding challenge.");
        }
        if(s.Number==657&&s.Read("escrow")>0)n.SetTreasury(n.Treasury+s.Read("escrow"));
        if(s.Number==127 && s.Read("escrow")>0)
        {
            int amount=s.Read("escrow");
            if(State.Citizens.TryGetValue(s.Read("lord"),out var sponsor) && sponsor.Health>0)
            {
                sponsor.Wealth+=amount;
                Minute(n,"Concession closed",$"{sponsor.PersonalName} recovered a {amount} gold bond when the national charter changed.");
            }
            else
            {
                n.SetTreasury(n.Treasury+amount);
                Minute(n,"Unclaimed concession",$"The treasury received the deceased sponsor's {amount} gold bond.");
            }
        }
        if(s.Number==56&&RegistryOpen(s)>0)
            Minute(n,"Imperial registry closed",$"{RegistryOpen(s)} open appeals returned to their applicants. No grant was paid.");
        if(s.Number==66) RefundTender(n,"The charter changed.");
        if(s.Number==171) CloseMilitia(n);
        if(s.Number==357 && s.Read("budget")>0)
        {
            n.SetTreasury(n.Treasury+s.Read("budget"));
            Minute(n,"Transfer window closed",$"{s.Read("budget")} unspent gold returned on dissolution of the club.");
        }
        if(s.Number is >=226 and <=240) CloseFinance(n);
        if(s.Number is >=331 and <=340 or 407 or 453 or >=501 and <=515 or 596 or 602) CloseTransit(n);
        if(s.Orders!=null)s.Orders.ManualOnly=null;
        if(s.Orders is {} orders && orders.Queue.Count>0)
        {
            Minute(n,"Government tasks",$"{orders.Queue.Count} pending orders cancelled with the previous charter.");
            orders.Queue.Clear();
        }
        if(s.WorksOrder!=null){s.WorksOrder=null;Minute(n,"Institution project","The old charter's pending conversion was cancelled.");}
        CancelStandingOrders(n);
        if(s.Number==2) CloseElectiveCourt(n);
        if(s.Number==4) ClosePatrician(n);
        if(s.Number is 5 or 6) ClosePrerogative(n);
        if(s.Number is 7 or 8) CloseRegency(n);
        if(s.Number is 9 or 10) CloseDynastic(n);
        if(s.Number==11) CloseStandard(n);
        if(s.Number is 12 or 13) CloseVotive(n);
        if(s.Number is 14 or 15) CloseHouse(n);
        if(s.Number is 16 or 17) ClosePalace(n);
        if(s.Number==18&&s.Read("banner")>0)Minute(n,"Federal pledge released","The charter dissolved before enlistment. No recruit or signing payment was taken.");
        if(s.Number==18&&s.Read("cadet")>0)Minute(n,"Federal service","Existing training continues under the new charter.");
        if(s.Number==23&&s.Read("printDay")>0)Minute(n,"Royal imprint closed","The discovery remains with the research programme.");
        if(s.Number==24&&s.Read("procession")>0)EndProcession(n,false);
        if(s.Hearing is {Sitting:true} or {Route:HearingRoute.Petition})FinishHearing(n,HearingRoute.Withdrawn,"The charter change closed the hearing.");
        s.Hearing=null;
        CloseProgramme(n,"The old charter released its public commitment.",false);
        s.Accounts.Clear();s.Guild=null;
        if(rule.CatalogueNumber==562)s.Set("former",s.Number);
        s.Number = rule.CatalogueNumber;
        s.SingleCity |= s.Number == 736;
        s.Founded = s.Reformed = Day;
        LegacyCharter(n);
        BeginCharterRecord(n);
        s.Legitimacy = Math.Max(0,s.Legitimacy-12);
        Minute(n,"Constitution",$"{oldName} → {rule.Name}. National law and treasury retained.",-5);
        Policy(n.Id).UpdateLegislation(s);
    }

    private void Minute(Nation n,string subject,string text,int trust=0,DecisionReceipt? decision=null)
    {
        var s = n.Seat;
        int prior = s.Trust;
        s.Trust = Math.Clamp(s.Trust+trust,0,100);
        s.Log.Add(new(Day,subject,text,s.Trust-prior){Decision=decision});
        if (s.Log.Count>80) s.Log.RemoveAt(0);
    }

    private void ReviewSeat(Nation n)
    {
        foreach(var _ in SeatReviewSteps(n)) { }
    }

    private IEnumerable<byte> SeatReviewSteps(Nation n)
    {
        var s = n.Seat;
        if (n.AbsorbedBy != null || s.Reviewed >= Day) yield break;
        s.Reviewed = Day;
        Policy(n.Id).ReviewTraditions(n, Day);
        SeatLeadershipDay(n);
        if(SliceDue)yield return 0;
        VisitDay(n);
        SeatEventsDay(n);
        if(SliceDue)yield return 0;
        CoalitionReview(n);
        for (int i=0;i<8;i++) s.Relations[i] -= Math.Sign(s.Relations[i]);
        s.Trust += Math.Sign(55-s.Trust);
        s.Legitimacy += Math.Sign((n.Leader == null ? 25 : 60)-s.Legitimacy);
        ExpireLaws(n);
        if(SliceDue)yield return 0;
        SeatProjectDay(n);
        ReviewStandingOrders(n);
        if(SliceDue)yield return 0;
        var board=InstitutionDay(n);
        if(SliceDue)yield return 0;
        OrganiseInterests(n);
        PollNation(n);
        if(SliceDue)yield return 0;
        ProgrammeDay(n);
        HearingDay(n);
        if(s.Office?.Accord!=null)ExchangeDay(n);
        if(SliceDue)yield return 0;
        if(n.Leader!=null)
        {
            if((n.Computer || s.DelegateActions || s.Orders?.Queue.Count>0) &&
                board!=null && Day>s.Founded+1 && s.Acted<Day) RunDelegation(n,board);
            if(SliceDue)yield return 0;
            if ((n.Computer || s.DelegateLaws) && (Day+n.Id)%7==0 && Day>s.Founded+3)
                ConsiderLaws(n);
        }
        if(State.World.RoyalLegacy)LegacyDay(n);
        if(State.World.CharterVictories)ReviewCharterVictory(n);
    }

    private void PollNation(Nation n)
    {
        var s=n.Seat;
        var census=s.Census;
        int population=Math.Max(1,census.Adults);
        int mood=BoundedStanding(census.Mood.Sum()/population);
        int food=BoundedStanding(n.MealCoverage*80+20-60f*census.Hungry/population);
        int economy=BoundedStanding(65-n.Tax*65-35f*census.Unhoused/population+(n.MissedPay is {Count:>0}? -15:5));
        int security=BoundedStanding(55+(n.SeatLostDay>0 ? -35:5)+Math.Min(20,100*census.Members[3]/population));
        float loyalty=0;
        int towns=0;
        foreach (var town in State.Settlements.Values)
            if (town.Nation==n.Id && town.AbandonedDay==null) {loyalty+=town.Loyalty; towns++;}
        int regions=towns==0 ? 40 : BoundedStanding(loyalty/towns);
        int popularity=n.Ministry.Current?.Standing ?? 50;
        int stability=(regions+s.Legitimacy+s.Trust+security)/4;
        int score=(2*mood+2*food+economy+security+regions+s.Trust+s.Legitimacy+popularity+n.Ministry.CabinetRating)/11;
        int approval=n.Ministry.Approval=(score*2+n.Ministry.Approval)/3;
        s.Polls.Add(new(Day,approval,economy,security,food,regions,s.Trust,s.Legitimacy,popularity,stability,n.Ministry.CabinetRating,mood));
        if(s.Polls.Count>30)s.Polls.RemoveAt(0);
    }

    public string? AllyInterest(int nation, PoliticalInterest group)=>FormAlliance(nation,group,null);
}
