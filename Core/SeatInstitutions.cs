namespace Sovereign.Core;

public sealed record SeatOption(string Id,string Name,string Detail,int Gold,string? Problem,int Priority)
{
    internal Func<string> Execute { get; init; } = null!;
}

public sealed class SeatBoard
{
    public string Title { get; private set; } = "National institutions";
    public string Briefing { get; private set; } = "This government uses the national systems. Its dedicated mechanic is still in development.";
    public string? Crisis { get; private set; }
    public string? Achievement { get; private set; }
    public bool Earned { get; private set; }
    public List<SeatOption> Choices { get; }=[];
    private readonly string? _block;
    private readonly double _treasury;
    private readonly NationPolicy _policy;
    internal SeatBoard(Nation n,int day,NationPolicy policy)
    {
        _policy=policy;
        _treasury=n.Treasury;
        _block=n.Leader==null ? "A leader must take office first." : n.Seat.Acted>=day ? "Another decision is available tomorrow." : null;
    }
    public void Describe(string title,string briefing) => (Title,Briefing)=(title,briefing);
    public void Offer(string id,string name,string detail,int gold,string? problem,int priority,Func<string> apply)
    {
        gold=_policy.ActionGold(id,gold);
        Choices.Add(new(id,name,detail,gold,problem ?? _block ?? (gold>_treasury ? $"Needs {gold} gold." : null),priority){Execute=apply});
    }
    public void Warn(string crisis) => Crisis=crisis;
    public void Badge(string title,bool earned) => (Achievement,Earned)=(title,earned);
}

public sealed partial class Simulation
{
    public static bool HasSeatMechanics(int number) => number is >=1 and <=765;
    public SeatBoard SeatOptions(int nation) => Institution(State.Nations[nation]);
    private SeatBoard Institution(Nation n)
    {
        var board=new SeatBoard(n,Day,Policy(n.Id));
        switch(n.Seat.Number)
        {
            case >=1 and <=25: Court(n,board); break;
            case >=26 and <=35: AssemblyBoard(n,board); break;
            case >=36 and <=45: BallotBoard(n,board); break;
            case >=46 and <=55: LocalBoard(n,board); break;
            case 56 or 63 or 64: RegistryBoard(n,board); break;
            case >=57 and <=59: CommanderBoard(n,board); break;
            case >=60 and <=62 or 65: ExecutiveBoard(n,board); break;
            case 66: CorporateBoard(n,board); break;
            case >=67 and <=80: MandateBoard(n,board); break;
            case >=81 and <=100: CollectiveBoard(n,board); break;
            case >=101 and <=120: KinInstitution(n,board); break;
            case >=121 and <=135: FeudalBoard(n,board); break;
            case >=136 and <=150: SynodBoard(n,board); break;
            case >=151 and <=165: FaithBoard(n,board); break;
            case >=166 and <=178: LegionBoard(n,board); break;
            case >=179 and <=190: DefenceBoard(n,board); break;
            case >=191 and <=202: EnterpriseBoard(n,board); break;
            case >=203 and <=214: CommerceBoard(n,board); break;
            case >=215 and <=225: VentureBoard(n,board); break;
            case >=226 and <=240: FinanceBoard(n,board); break;
            case >=241 and <=253: ScienceBoard(n,board); break;
            case >=254 and <=265: LaboratoryBoard(n,board); break;
            case 266: ExamBoard(n,board); break;
            case >=267 and <=280: EducationBoard(n,board); break;
            case >=281 and <=290: HealthBoard(n,board); break;
            case >=291 and <=300: AgrarianBoard(n,board); break;
            case >=301 and <=310: HarvestBoard(n,board); break;
            case >=311 and <=320: WorksBoard(n,board); break;
            case >=321 and <=330: WorkshopBoard(n,board); break;
            case >=331 and <=340: TransitBoard(n,board); break;
            case 361 or 362 or >=364 and <=370: AthleticsBoard(n,board); break;
            case >=371 and <=380: SportsBoard(n,board); break;
            case >=341 and <=350: NetworkBoard(n,board); break;
            case >=382 and <=390: GamingBoard(n,board); break;
            case >=391 and <=400: GamesBoard(n,board); break;
            case >=401 and <=412: ArtsBoard(n,board); break;
            case >=351 and <=360: LeagueBoard(n,board); break;
            case >=426 and <=440: MediaBoard(n,board); break;
            case >=442 and <=453: CulinaryBoard(n,board); break;
            case >=413 and <=425: EntertainmentBoard(n,board); break;
            case >=454 and <=465: HospitalityBoard(n,board); break;
            case >=466 and <=475: OutlawBoard(n,board); break;
            case >=476 and <=485: ExileBoard(n,board); break;
            case >=486 and <=500: SecretBoard(n,board); break;
            case >=501 and <=515: NomadBoard(n,board); break;
            case >=536 and <=550: EcologyBoard(n,board); break;
            case 516 or 517 or >=519 and <=535: MaritimeBoard(n,board); break;
            case >=551 and <=565: RevolutionBoard(n,board); break;
            case >=581 and <=595: DystopiaBoard(n,board); break;
            case >=566 and <=580: UtopiaBoard(n,board); break;
            case >=596 and <=610: FantasyBoard(n,board); break;
            case >=626 and <=640: StellarBoard(n,board); break;
            case >=611 and <=625: RealmBoard(n,board); break;
            case >=641 and <=655: FutureBoard(n,board); break;
            case >=656 and <=659: OriginBoard(n,board); break;
            case >=669 and <=681: CharactersBoard(n,board); break;
            case >=682 and <=695: PersonaBoard(n,board); break;
            case >=696 and <=715: InternetBoard(n,board); break;
            case >=737 and <=750: ExperimentBoard(n,board); break;
            case >=716 and <=735: HobbyBoard(n,board); break;
            case >=751 and <=765: AbsurdBoard(n,board); break;
            case 363 or 381: Competition(n,board); break;
            case 518 or >=660 and <=668: Adventure(n,board); break;
            case 441: Restaurant(n,board); break;
            case 736: Metropolis(n,board); break;
        }
        if(n.Seat.Number is >=57 and <=66)MinistryRemedies(n,board);
        if(n.Seat.Number is >=67 and <=80)MandateAlternatives(n,board);
        return board;
    }
    public string? DecideSeat(int nation,string id)
    {
        var n=State.Nations[nation];
        var option=Institution(n).Choices.Find(a=>a.Id==id);
        if(option==null)return "That decision is no longer available.";
        if(option.Problem!=null)return option.Problem;
        TraceSeatStart(n,option);
        ApplySeat(n,option);
        return null;
    }
    partial void TraceSeatStart(Nation nation,SeatOption option);
    partial void TraceSeatFinish(Nation nation,SeatOption option);
    partial void ObserveSeatDecision(Nation n,SeatOption option);
    private void ApplySeat(Nation n,SeatOption option,SeatTask? approvedTask=null)
    {
        // Bind this decision to the authorising office even if its effect changes the charter.
        var office=n.Leader!;
        int government=n.Seat.Number,trust=n.Seat.Trust,legitimacy=n.Seat.Legitimacy;
        double treasury=n.Treasury;
        n.Spend(Resource.Gold,option.Gold);
        n.Seat.Acted=Day;
        ObserveSeatDecision(n,option);
        if(approvedTask is { BatchLeft:>1 })
            n.Seat.Orders!.Queue[0]=approvedTask with {BatchLeft=approvedTask.BatchLeft-1};
        else n.Seat.Orders?.Queue.RemoveAll(q=>q.Id==option.Id);
        string outcome=option.Execute();
        var receipt=new DecisionReceipt(government,office.Sequence,office.Citizen,option.Gold,n.Treasury-treasury,
            n.Seat.Trust-trust,n.Seat.Legitimacy-legitimacy);
        Minute(n,option.Name,outcome,decision:receipt);
        // A subsequent honour posts its own trust entry, outside this receipt.
        TraceSeatFinish(n,option);
        CheckInstitution(n,false);
    }
    private SeatBoard CheckInstitution(Nation n,bool review)
    {
        var board=Institution(n);
        if(n.Id==0 && !n.Computer)RememberBoard(n,board);
        if(n.Seat.Number is >=656 and <=695)ReviewPersonalGoal(n,board);
        if(board.Earned && board.Achievement is {} title && n.Seat.Honours.Add(title))
        {
            Minute(n,"Achievement",title,6);
            Tell(n.Id,title);
        }
        if(review && board.Crisis is {} crisis) Minute(n,board.Title,crisis,-3);
        Policy(n.Id).UpdateLegislation(n.Seat);
        return board;
    }
    private SeatBoard? InstitutionDay(Nation n)
    {
        var s=n.Seat;
        if(!HasSeatMechanics(s.Number))return null;
        if(s.Number<=25) CourtDay(n);
        if(s.Number is >=26 and <=35) AssemblyDay(n);
        if(s.Number is >=36 and <=45) BallotDay(n);
        if(s.Number is >=46 and <=55) LocalDay(n);
        if(s.Number is 56 or 63 or 64) RegistryDay(n);
        if(s.Number is >=57 and <=59) CommanderDay(n);
        if(s.Number is >=60 and <=62 or 65) ExecutiveDay(n);
        if(s.Number==66) CorporateDay(n);
        if(s.Number is >=67 and <=80) MandateDay(n);
        if(s.Number is >=81 and <=100) CollectiveDay(n);
        if(s.Number is >=101 and <=120) KinInstitution(n,null);
        if(s.Number is >=121 and <=135) FeudalDay(n);
        if(s.Number is >=136 and <=150) SynodDay(n);
        if(s.Number is >=151 and <=165) FaithDay(n);
        if(s.Number is >=166 and <=178) LegionDay(n);
        if(s.Number is >=179 and <=190) DefenceDay(n);
        if(s.Number is >=191 and <=202) EnterpriseDay(n);
        if(s.Number is >=203 and <=214) CommerceDay(n);
        if(s.Number is >=215 and <=225) VentureDay(n);
        if(s.Number is >=226 and <=240) FinanceDay(n);
        if(s.Number is >=241 and <=253) ScienceDay(n);
        if(s.Number is >=254 and <=265) LaboratoryDay(n);
        if(s.Number is 266) ExamDay(n);
        if(s.Number is >=267 and <=280) EducationDay(n);
        if(s.Number is >=281 and <=290) HealthDay(n);
        if(s.Number is >=291 and <=300) AgrarianDay(n);
        if(s.Number is >=301 and <=310) HarvestDay(n);
        if(s.Number is >=311 and <=320) WorksDay(n);
        if(s.Number is >=321 and <=330) WorkshopDay(n);
        if(s.Number is >=331 and <=340) TransitDay(n);
        if(s.Number is 361 or 362 or >=364 and <=370) AthleticsDay(n);
        if(s.Number is >=371 and <=380) SportsDay(n);
        if(s.Number is >=341 and <=350) NetworkDay(n);
        if(s.Number is >=382 and <=390) GamingDay(n);
        if(s.Number is >=391 and <=400) GamesDay(n);
        if(s.Number is >=401 and <=412) ArtsDay(n);
        if(s.Number is >=351 and <=360) LeagueDay(n);
        if(s.Number is >=426 and <=440) MediaDay(n);
        if(s.Number is >=442 and <=453) CulinaryDay(n);
        if(s.Number is >=413 and <=425) EntertainmentDay(n);
        if(s.Number is >=454 and <=465) HospitalityDay(n);
        if(s.Number is >=466 and <=475) OutlawDay(n);
        if(s.Number is >=476 and <=485) ExileDay(n);
        if(s.Number is >=486 and <=500) SecretDay(n);
        if(s.Number is >=501 and <=515) NomadDay(n);
        if(s.Number is >=536 and <=550) EcologyDay(n);
        if(s.Number is 516 or 517 or >=519 and <=535) MaritimeDay(n);
        if(s.Number is >=551 and <=565) RevolutionDay(n);
        if(s.Number is >=581 and <=595) DystopiaDay(n);
        if(s.Number is >=566 and <=580) UtopiaDay(n);
        if(s.Number is >=596 and <=610) FantasyDay(n);
        if(s.Number is >=626 and <=640) StellarDay(n);
        if(s.Number is >=611 and <=625) RealmDay(n);
        if(s.Number is >=641 and <=655) FutureDay(n);
        if(s.Number is >=656 and <=659) OriginDay(n);
        if(s.Number is >=669 and <=681) CharactersDay(n);
        if(s.Number is >=682 and <=695) PersonaDay(n);
        if(s.Number is >=696 and <=715) InternetDay(n);
        if(s.Number is >=737 and <=750) ExperimentDay(n);
        if(s.Number is >=716 and <=735) HobbyDay(n);
        if(s.Number is >=751 and <=765) AbsurdDay(n);
        if(s.Number is 363 or 381) CompetitionDay(n);
        if(s.Number is 518 or >=660 and <=668) AdventureDay(n);
        if(s.Number==736)
        {
            ReviewResidentialTiers(n);
            s.Set("pressure",Math.Clamp(s.Read("pressure")+s.Read("towers")-s.Read("works"),0,30));
        }
        if(s.Number==441)RestaurantDay(n);
        if(s.Number==441 && s.Read("served")>0 && Day-s.Read("lastService")>4 && s.Read("stars")>0)
            s.Add("stars",-1);
        return CheckInstitution(n,true);
    }
}

public sealed partial class NationPolicy
{
    private static void InstitutionalEffects(SeatState s,Action<NationEffect,float> change)
    {
        SeatProjectEffects(s,change);
        switch(s.Number)
        {
            case >=1 and <=25: CourtEffects(s,change); break;
            case >=26 and <=35: AssemblyEffects(s,change); break;
            case >=36 and <=45: BallotEffects(s,change); break;
            case >=46 and <=55: LocalEffects(s,change); break;
            case 56 or 63 or 64: RegistryEffects(s,change); break;
            case >=57 and <=59: CommanderEffects(s,change); break;
            case >=60 and <=62 or 65: ExecutiveEffects(s,change); break;
            case 66:
                change(NationEffect.Industry,s.Read("opposition")>=8?-.15f:.04f*s.Read("controlled"));
                break;
            case >=67 and <=80: MandateEffects(s,change); break;
            case >=81 and <=100: CollectiveEffects(s,change); break;
            case >=101 and <=120: KinEffects(s,change); break;
            case >=121 and <=135: FeudalEffects(s,change); break;
            case >=136 and <=150: SynodEffects(s,change); break;
            case >=151 and <=165: FaithEffects(s,change); break;
            case >=166 and <=178: LegionEffects(s,change); break;
            case >=179 and <=190: DefenceEffects(s,change); break;
            case >=191 and <=202: EnterpriseEffects(s,change); break;
            case >=203 and <=214: CommerceEffects(s,change); break;
            case >=215 and <=225: VentureEffects(s,change); break;
            case >=226 and <=240: FinanceEffects(s,change); break;
            case >=241 and <=253: ScienceEffects(s,change); break;
            case >=254 and <=265: LaboratoryEffects(s,change); break;
            case 266: ExamEffects(s,change); break;
            case >=267 and <=280: EducationEffects(s,change); break;
            case >=281 and <=290: HealthEffects(s,change); break;
            case >=291 and <=300: AgrarianEffects(s,change); break;
            case >=301 and <=310: HarvestEffects(s,change); break;
            case >=311 and <=320: WorksEffects(s,change); break;
            case >=321 and <=330: WorkshopEffects(s,change); break;
            case >=331 and <=340: TransitEffects(s,change); break;
            case 361 or 362 or >=364 and <=370: AthleticsEffects(s,change); break;
            case >=371 and <=380: SportsEffects(s,change); break;
            case >=341 and <=350: NetworkEffects(s,change); break;
            case >=382 and <=390: GamingEffects(s,change); break;
            case >=391 and <=400: GamesEffects(s,change); break;
            case >=401 and <=412: ArtsEffects(s,change); break;
            case >=351 and <=360: LeagueEffects(s,change); break;
            case >=426 and <=440: MediaEffects(s,change); break;
            case >=442 and <=453: CulinaryEffects(s,change); break;
            case >=413 and <=425: EntertainmentEffects(s,change); break;
            case >=454 and <=465: HospitalityEffects(s,change); break;
            case >=466 and <=475: OutlawEffects(s,change); break;
            case >=476 and <=485: ExileEffects(s,change); break;
            case >=486 and <=500: SecretEffects(s,change); break;
            case >=501 and <=515: NomadEffects(s,change); break;
            case >=536 and <=550: EcologyEffects(s,change); break;
            case 516 or 517 or >=519 and <=535: MaritimeEffects(s,change); break;
            case >=551 and <=565: RevolutionEffects(s,change); break;
            case >=581 and <=595: DystopiaEffects(s,change); break;
            case >=566 and <=580: UtopiaEffects(s,change); break;
            case >=596 and <=610: FantasyEffects(s,change); break;
            case >=626 and <=640: StellarEffects(s,change); break;
            case >=611 and <=625: RealmEffects(s,change); break;
            case >=641 and <=655: FutureEffects(s,change); break;
            case >=656 and <=659: OriginEffects(s,change); break;
            case >=669 and <=681: CharactersEffects(s,change); break;
            case >=682 and <=695: PersonaEffects(s,change); break;
            case >=696 and <=715: InternetEffects(s,change); break;
            case >=737 and <=750: ExperimentEffects(s,change); break;
            case >=716 and <=735: HobbyEffects(s,change); break;
            case >=751 and <=765: AbsurdEffects(s,change); break;
            case 363 or 381: CompetitionEffects(s,change); break;
            case 518 or >=660 and <=668: AdventureEffects(s,change); break;
            case 441:
                change(NationEffect.Trade,.02f*s.Read("stars"));
                change(NationEffect.Happiness,s.Read("stars")>=4 ? 2 : 0);
                break;
            case 736:
                change(NationEffect.Housebuilding,.04f*s.Read("towers"));
                change(NationEffect.Research,.03f*s.Read("college"));
                change(NationEffect.Trade,.04f*s.Read("works"));
                change(NationEffect.Happiness,-Math.Clamp(s.Read("pressure"),0,10));
                break;
        }
    }
}
