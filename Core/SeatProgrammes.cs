using E = Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public enum PublicSponsor { Leader, Cabinet, Faction, Citizen, Region, Institution, Tradition, Signature, Player }

// Source, office and the particular person or site form the order identity.
// A stale button cannot silently change sponsor or submit another law.
public sealed record ProgrammeOrder(PublicSponsor Source,int Sponsor,int Bill=0,NationTrait First=default,NationTrait Second=default,int Replaces=0);
public sealed record ProgrammeOffer(ProgrammeOrder Order,string Name,string By,ProgrammeGoal Goal,
    E Effect,int Gold,bool Ready,string? Block,SeatDivision? Vote)
{
    public string Requirement=>SeatPlatform.Requirement(Goal);
    public string Reward=>PublicProgramme.BonusText(Effect);
}

public sealed class PublicProgramme
{
    public required ProgrammeOrder Order {get;init;}
    public required int Charter {get;init;}
    public required int Start {get;init;}
    public required int Baseline {get;init;}
    public required ProgrammeGoal Goal {get;init;}
    public required E Effect {get;init;}
    public int Checks {get;set;}
    public int Passed {get;set;}
    public bool LastMet {get;set;}
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Earned=>Checks==4 && Passed>=3;
    [System.Text.Json.Serialization.JsonIgnore]
    public int Deadline=>Start+4;
    [System.Text.Json.Serialization.JsonIgnore]
    public int End=>Start+10;
    public static float Bonus(E effect)=>effect switch { E.Happiness=>2, E.TaxDiscontent or E.Upkeep=>-.04f,_=>.04f };
    public static string BonusText(E effect)=>FoodCatalog.Label(effect)+(effect==E.Happiness?" +2":Bonus(effect)>0?" +4%":" −4%");

    internal void Validate(SeatState seat,int day)
    {
        if(Order==null || !Enum.IsDefined(Order.Source) || !Enum.IsDefined(Goal) || !Enum.IsDefined(Effect) ||
           Charter!=seat.Number || Start<seat.Founded || Start>day || day-Start>10 || Baseline is <0 or >100 ||
           Checks is <0 or >4 || Checks>day-Start || Passed<0 || Passed>Checks ||
           Checks==4 && !Earned || LastMet && Passed==0 || !LastMet && Checks>0 && Passed==Checks ||
           seat.NextProgramme!=Start+12)
            throw new InvalidDataException("Invalid public programme review.");
        if(Order.Replaces!=0 && (Order.Bill is <1 or >100 || Order.Replaces is <1 or >100 ||
            Order.Bill==Order.Replaces || SeatLaw.Book[Order.Bill].Domain!=SeatLaw.Book[Order.Replaces].Domain))
            throw new InvalidDataException("Invalid superseded law.");
        if(Order.Source==PublicSponsor.Tradition)
        {
            if(Order.Bill!=0 || Order.Sponsor!=0 || Order.First==Order.Second)
                throw new InvalidDataException("Invalid tradition programme.");
        }
        else if(Order.First!=default || Order.Second!=default || Order.Sponsor<=0 ||
            (Order.Source==PublicSponsor.Signature
                ? Order.Bill!=0 || Order.Sponsor!=Charter
                : Order.Bill is <1 or >100 || !Earned && !seat.Statutes.ContainsKey(Order.Bill)))
            throw new InvalidDataException("Invalid programme sponsor or legislation.");
    }
}

public sealed partial class Simulation
{
    private static int CabinetMeasure(Portfolio office)=>office switch
    {
        Portfolio.Defence=>32,Portfolio.Agriculture=>41,Portfolio.Finance=>89,Portfolio.ForeignAffairs=>83,
        Portfolio.Research=>59,Portfolio.Education=>51,Portfolio.Health=>57,Portfolio.Infrastructure=>69,
        Portfolio.Labour=>23,Portfolio.InternalAffairs=>35,Portfolio.Logistics=>67,Portfolio.Trade=>26,
        Portfolio.Industry=>92,Portfolio.Housing=>12,Portfolio.Environment=>75,Portfolio.Culture=>82,
        Portfolio.Justice=>60,Portfolio.Transport=>63,Portfolio.Energy=>73,Portfolio.Intelligence=>39,
        Portfolio.MaritimeAffairs=>65,Portfolio.RegionalDevelopment=>13,Portfolio.PublicWelfare=>49,
        Portfolio.EmergencyManagement=>45,Portfolio.GovernmentAffairs=>81,_=>throw new ArgumentOutOfRangeException()
    };

    private static bool PlatformMeasure(SeatPlatform platform,int bill)=>
        bill==platform.Primary || bill==platform.Alternative || bill==platform.LongTerm;

    private static (ProgrammeGoal Goal,E Effect) ProgrammeTerms(NationPolicy policy,ProgrammeOrder order)
    {
        var platform=SeatPlatform.For(policy.Government.CatalogueNumber);
        if(order.Source==PublicSponsor.Signature)return (platform.Goal,policy.Government.PairBonus.Single().Key);
        if(order.Source==PublicSponsor.Tradition)
        {
            var link=policy.ActiveSynergies.FirstOrDefault(p=>p.First==order.First && p.Second==order.Second)
                ??throw new InvalidDataException("The programme needs both founding traditions.");
            return (SeatPlatform.Challenge(link),link.Effect);
        }
        var act=SeatLaw.Book[order.Bill];
        if(order.Source is PublicSponsor.Leader or PublicSponsor.Institution && !PlatformMeasure(platform,act.Id))
            throw new InvalidDataException("The proposal belongs to another government.");
        var goal=order.Source switch
        {
            PublicSponsor.Leader=>platform.Goal, PublicSponsor.Region=>ProgrammeGoal.Province,
            PublicSponsor.Institution=>ProgrammeGoal.Service,
            _=>SeatPlatform.LawTarget(act.Id)
        };
        return (goal,act.Gain);
    }

    private void ValidateProgramme(Nation n)
    {
        if(n.Seat.Hearing is {} hearing && (hearing.Partner>=State.Nations.Count ||
            hearing.Partner==n.Id || hearing.Partner>=0 && !HasDiplomacy ||
            hearing.Leader>=State.NextId || hearing.Witness>=State.NextId))
            throw new InvalidDataException("Invalid hearing participants.");
        if(n.Seat.Programme is not {} p)return;
        var policy=Policy(n.Id);
        if(p.Order.Source==PublicSponsor.Signature && !policy.SignaturePair ||
           ProgrammeTerms(policy,p.Order)!=(p.Goal,p.Effect) ||
           p.Checks!=Math.Min(4,Math.Max(0,n.Seat.Reviewed-p.Start)))
            throw new InvalidDataException("Public programme terms diverged from the charter.");
    }

    private static string? ProgrammeBlock(Nation n,int day)
    {
        var s=n.Seat;
        if(s.Programme!=null)return "Finish the current public programme first.";
        if(day<s.NextProgramme)return $"New sponsorship opens on day {s.NextProgramme}.";
        if(n.Leader==null || n.Exile!=null || n.AbsorbedBy!=null || n.SeatLostDay>0)return "Requires a serving leader and a domestic seat.";
        return null;
    }

    // Construct only for the selected page or the nation's scheduled sitting.
    // Party members are already counted by the normal census.
    public IEnumerable<ProgrammeOffer> PublicOffers(int nation,bool traditions)
    {
        var n=State.Nations[nation];var s=n.Seat;var policy=Policy(nation);
        var platform=SeatPlatform.For(s.Number);
        var block=ProgrammeBlock(n,Day);
        ProgrammeOffer Offer(ProgrammeOrder order,string title,string by)
        {
            var (goal,effect)=ProgrammeTerms(policy,order);
            var vote=order.Bill==0?null:PredictDivision(nation,order.Bill,Endorsement(order.Source));
            int cost=vote?.Gold??(order.Source==PublicSponsor.Signature?6:4);
            return new(order with{Replaces=vote?.Replaces??0},title,by,goal,effect,cost,GoalMet(n,goal,s.Trust),
                block??vote?.Block??(n.Treasury<cost?"Insufficient treasury.":null),vote);
        }
        if(traditions)
        {
            if(policy.SignaturePair)
                yield return Offer(new(PublicSponsor.Signature,s.Number),platform.Name,policy.Government.Name);
            foreach(var pair in policy.ActiveSynergies)
                yield return Offer(new(PublicSponsor.Tradition,0,0,pair.First,pair.Second),pair.Name,
                    Rules.Nations.Traits[pair.First].Name+" + "+Rules.Nations.Traits[pair.Second].Name);
            yield break;
        }

        bool Available(int id)=>id is >=1 and <=100 && !s.Statutes.ContainsKey(id);
        ProgrammeOffer Bill(PublicSponsor source,int person,int bill,string sponsor)=>
            Offer(new(source,person,bill),SeatLaw.Book[bill].Name,sponsor);
        if(n.Leader is {} office)
        {
            foreach(int law in new[]{platform.Primary,platform.Alternative,platform.LongTerm})
                if(Available(law))yield return Bill(PublicSponsor.Leader,office.Citizen,law,office.Name+" · "+platform.Name);
        }
        if(s.Project is {Active:true} project)
        {
            int law=Available(platform.LongTerm)?platform.LongTerm:Available(platform.Alternative)?platform.Alternative:platform.Primary;
            if(Available(law))yield return Bill(PublicSponsor.Institution,project.Host,law,$"Institution at site #{project.Host}");
        }
        foreach(var (role,post) in n.Ministry.Cabinet)
        {
            int law=CabinetMeasure(role);
            if(Available(law) && State.Citizens.TryGetValue(post.Citizen,out var person) && CanServe(person,nation))
                yield return Bill(PublicSponsor.Cabinet,person.Id,law,MinistryTitle(n.Profile!.Government,role)+" · "+person.PersonalName);
        }
        foreach(var party in s.Factions.Values)
            if(Available(party.Priority) && party.Members>0 && party.Speaker>0)
                yield return Bill(PublicSponsor.Faction,party.Speaker,party.Priority,party.Name);
        var c=s.Census;
        int needs=c.Hungry>0?47:c.Unhoused>0?11:n.MissedPay is {Count:>0}?23:c.Veterans>0?32:0;
        if(Available(needs))
        {
            foreach(var id in c.Speaker)
            {
                if(!State.Citizens.TryGetValue(id,out var citizen) || !CanServe(citizen,nation) ||
                    !(needs switch {47=>citizen.Hunger>=20 || citizen.ShortMeals>0,11=>citizen.Home==0,
                        32=>citizen.ServiceDays>0 && citizen.Unit==null,_=>citizen.LastBudget.Unpaid>0}))continue;
                yield return Bill(PublicSponsor.Citizen,id,needs,citizen.PersonalName+" · citizen petition");
                break;
            }
        }
        foreach(var town in State.Settlements.Values)
        {
            if(town.Nation!=nation || town.AbandonedDay!=null || town.Capital || town.OccupyingNation!=null ||
               town.Governor is not {} governor)continue;
            int law=town.Loyalty<60?88:town.ResidentsEmployed<town.Residents/2?22:63;
            if(Available(law))yield return Bill(PublicSponsor.Region,governor.Citizen,law,town.Name+" · "+governor.Name);
        }
    }

    private static int Endorsement(PublicSponsor source)=>source switch
    {
        PublicSponsor.Citizen=>7,PublicSponsor.Faction=>6,PublicSponsor.Region=>5,
        PublicSponsor.Institution=>5,PublicSponsor.Cabinet=>4,PublicSponsor.Leader=>3,_=>0
    };

    public ProgrammeOffer? PlayerPledge(int nation,int bill)
    {
        var n=State.Nations[nation];
        if(bill is <1 or >100 || n.Seat.Statutes.ContainsKey(bill) || n.Leader==null)return null;
        var vote=PredictAct(nation,bill);
        var act=SeatLaw.Book[bill];
        var goal=SeatPlatform.LawTarget(bill);
        var order=new ProgrammeOrder(PublicSponsor.Player,n.Leader.Citizen,bill,Replaces:vote.Replaces);
        return new(order,act.Name,"Player motion",goal,act.Gain,vote.Gold,GoalMet(n,goal,n.Seat.Trust),
            ProgrammeBlock(n,Day)??vote.Block,vote);
    }

    public string? SponsorProgramme(int nation,ProgrammeOrder order)
    {
        if(order.Source==PublicSponsor.Player)
        {
            var motion=PlayerPledge(nation,order.Bill);
            return motion!=null && motion.Order==order ? OpenProgramme(State.Nations[nation],motion) :
                "The leader or the legislation changed. Review this motion again.";
        }
        var offer=PublicOffers(nation,order.Source is PublicSponsor.Tradition or PublicSponsor.Signature)
            .FirstOrDefault(x=>x.Order==order);
        if(offer==null)return "This sponsor or proposal is no longer available.";
        return OpenProgramme(State.Nations[nation],offer);
    }

    private string? OpenProgramme(Nation n,ProgrammeOffer offer)
    {
        if(offer.Block!=null)return offer.Block;
        var s=n.Seat;var order=offer.Order;
        if(order.Bill!=0)
        {
            if(RatifyDivision(n.Id,order.Bill,false,Endorsement(order.Source)) is {} error)return error;
        }
        else n.Spend(Resource.Gold,offer.Gold);
        s.NextProgramme=Day+12;
        s.Programme=new(){Order=order,Charter=s.Number,Start=Day,Baseline=s.Trust,Goal=offer.Goal,Effect=offer.Effect};
        if(order.Bill!=0)
        {
            var act=SeatLaw.Book[order.Bill];
            CaucusHistory(n,act.Supporter,$"{offer.By} pledged {act.Name}. Review on day {Day+4}.");
        }
        Minute(n,offer.Name,$"{offer.By} · {offer.Gold} gold. {offer.Requirement} on three of the next four days.");
        return null;
    }

    public string ProgrammeName(PublicProgramme p)=>p.Order.Source switch
    {
        PublicSponsor.Signature=>SeatPlatform.For(p.Charter).Name,
        PublicSponsor.Tradition=>Rules.Nations.Pairing(p.Order.First,p.Order.Second)!.Name,
        _=>SeatLaw.Book[p.Order.Bill].Name
    };

    private void ProgrammeVerdict(Nation n,PublicProgramme p,bool met)
    {
        if(OutcomesToday(n) is {} ledger)
        {
            if(met)ledger.Kept++;
            else ledger.Broken++;
        }
        if(p.Order.Bill==0)return;
        var law=SeatLaw.Book[p.Order.Bill];
        var s=n.Seat;
        int pro=(int)law.Supporter,con=(int)law.Opponent;
        s.Relations[pro]=Math.Clamp(s.Relations[pro]+(met?5:-5),-30,30);
        s.Relations[con]=Math.Clamp(s.Relations[con]+(met?-2:4),-30,30);
        CaucusHistory(n,law.Supporter,law.Name+(met?" delivered on its promise.":" failed its public review."));
        CaucusHistory(n,law.Opponent,law.Name+(met?" survived opposition.":" reopened the dispute."));
    }

    private void CloseProgramme(Nation n,string reason,bool failure)
    {
        if(n.Seat.Programme is not {} p)return;
        if(failure){ProgrammeVerdict(n,p,false);InviteAppeal(n,p);}
        n.Seat.Programme=null;
        Minute(n,ProgrammeName(p),reason,failure?-3:0);
        Policy(n.Id).UpdateLegislation(n.Seat);
    }

    private double SponsorshipReserve(Nation n)
    {
        // Timeless governments need a full sponsorship cycle while opening.
        int paydays=n.Computer && !HasAges && Day-n.Seat.Founded<2*CampaignDate.DaysPerYear?12:2;
        return Math.Max(RoutineReserve(n),PreviousPayday(n)*paydays);
    }

    private void ProgrammeDay(Nation n)
    {
        var s=n.Seat;
        if(s.Programme is {} p)
        {
            if(p.Earned)
            {
                if(Day>=p.End)CloseProgramme(n,"The six-day benefit ended.",false);
                return;
            }
            if(Day<=p.Start+p.Checks)return;
            p.LastMet=GoalMet(n,p.Goal,p.Baseline);
            if(p.LastMet)p.Passed++;
            if(++p.Checks<4)return;
            if(!p.Earned){CloseProgramme(n,$"Promise missed on {4-p.Passed} of four days.",true);return;}
            ProgrammeVerdict(n,p,true);
            Minute(n,ProgrammeName(p),$"Kept on {p.Passed}/4 days. {PublicProgramme.BonusText(p.Effect)} for six days.",3);
            Policy(n.Id).UpdateLegislation(s);
            return;
        }
        if(!(n.Computer || s.DelegateProgrammes) || (Day+n.Id)%12!=0 || Day<=s.Founded+6 ||
           n.Administration.Paused || ProgrammeBlock(n,Day)!=null || n.MissedPay is {Count:>0} || n.MealCoverage<.99f)return;
        double floor=SponsorshipReserve(n);
        if(n.Treasury<floor+4)return;
        // Don't replace legislation, take a coalition vote, or spend the wage reserve.
        if((n.Computer || s.DelegateLaws) && s.Coalition<0 && s.Legislated<Day)
            foreach(var item in PublicOffers(n.Id,false))
                if(item is {Ready:true,Block:null,Vote.Replaces:0} && n.Treasury>=floor+item.Gold &&
                   SeatLaw.Book[item.Order.Bill].Loss!=E.Food)
                {OpenProgramme(n,item);return;}
        foreach(var item in PublicOffers(n.Id,true))
            if(item.Ready && item.Block==null && n.Treasury>=floor+item.Gold)
            {OpenProgramme(n,item);return;}
    }
}
