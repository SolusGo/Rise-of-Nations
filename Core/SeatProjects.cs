using B = Sovereign.Core.BuildingKind;
using E = Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed record SeatFacility(int Number,string Name,B Host,string Activity,string Account,E Effect)
{
    public Dictionary<Resource,float> Materials(bool dedicated) => new()
    {
        [Resource.Wood]=dedicated?12:6,
        [Resource.Stone]=dedicated?8:3,
        [Resource.Gold]=dedicated?9:4
    };
}

public sealed class SeatProject
{
    public int Number { get; set; }
    public int Host { get; set; }
    public bool Dedicated { get; set; }
    public bool Ready { get; set; }
    public bool Active { get; set; }
    public bool PublicAccess { get; set; }
    public int PaidUntil { get; set; }
    public int LastDay { get; set; }
    public int OpenDays { get; set; }
    public int Work { get; set; }
    public int Output { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ReportReceipt? Publication {get;set;}
    public int Installed { get; set; }
    public int Strength { get; set; }
    public string Status { get; set; } = "Awaiting a construction crew";
    public void Validate()
    {
        if (!SeatFacilities.All.ContainsKey(Number) || Host<=0 || PaidUntil<0 || LastDay<0 ||
            Installed is <0 or >16 || Strength is <0 or >8 || OpenDays<0 || Work is <0 or >11 ||
            Output<0 || Status==null || Active && !Ready)
            throw new InvalidDataException("Invalid institutional building.");
    }
}

public static partial class SeatFacilities
{
    private static readonly SeatFacility[] Sites =
    [
        new(1,"Royal Palace",B.CivicOffice,"Grant a royal estate","estates",E.Harvest),
        new(2,"Electors’ Gallery",B.MeetingHouse,"Secure a pledged seat","votes",E.Influence),
        new(3,"Ducal Chancery",B.CivicOffice,"Bring a duchy into the union","duchies",E.Hauling),
        new(4,"Hall of Tenders",B.Marketplace,"Award a Silk seat","silk",E.Trade),
        new(5,"Parliamentary Hall",B.CivicOffice,"Recognise a parliamentary guarantee","rights",E.CivicBuilding),
        new(6,"Office of Decrees",B.CivicOffice,"Maintain an active edict","edict",E.Construction),
        new(7,"Joint Treasury",B.Marketplace,"Fund the common treasury","common",E.Trade),
        new(8,"Regent’s School",B.School,"Arrange a lesson for the ward","lessons",E.Research),
        new(9,"Imperial Archive",B.CivicOffice,"Record an imperial reign","annals",E.Influence),
        new(10,"Chartered Exchange",B.Marketplace,"Maintain an exclusive charter","charters",E.Hauling),
        new(11,"Hall of Standards",B.Barracks,"Win a campaign honour","honours",E.Training),
        new(12,"Royal Chart House",B.Dock,"Return with a voyage chart","charts",E.Sailing),
        new(13,"Temple of Observance",B.MeetingHouse,"Earn a blessing","blessings",E.Recovery),
        new(14,"Hall of Household Lines",B.MeetingHouse,"Establish a household alliance","alliances",E.Growth),
        new(15,"Council of Houses",B.MeetingHouse,"Complete a crown rotation","turn",E.Influence),
        new(16,"Chamber of Patrons",B.CivicOffice,"Sponsor a place at court","patrons",E.CivicBuilding),
        new(17,"Academy of Reform",B.University,"Establish a court academy","academies",E.Research),
        new(18,"Federal Armoury",B.Barracks,"Maintain a levy share","levies",E.Training),
        new(19,"Homecoming Office",B.CivicOffice,"Resettle a household","homes",E.Housebuilding),
        new(20,"March Wardens’ Hall",B.Barracks,"Commission a march","marches",E.Fortification),
        new(21,"Chapter Hospice",B.MeetingHouse,"Make a knightly vow","vow",E.Recovery),
        new(22,"Land Registry",B.CivicOffice,"Register a fief","fiefs",E.FarmBuilding),
        new(23,"Royal Examination Hall",B.School,"Establish a teaching chair","chairs",E.Research),
        new(24,"Royal Pavilion",B.MeetingHouse,"Attract a crowd","crowd",E.Trade),
        new(25,"Chancery of Titles",B.CivicOffice,"Register a title","titles",E.Construction),
        new(26,"Ward Assembly",B.MeetingHouse,"Win representation for a residential district","homes",E.Housebuilding),
        new(27,"Charter Library",B.School,"Negotiate a founding accord","accords",E.Influence),
        new(28,"Citizens’ Forum",B.MeetingHouse,"Secure a decision at a physical assembly","act",E.CivicBuilding),
        new(29,"Public Service Hall",B.CivicOffice,"Establish a community clinic","clinics",E.Recovery),
        new(30,"Referendum Office",B.CivicOffice,"Win a binding popular vote","binding",E.Influence),
        new(31,"Federal Transfer Bank",B.Marketplace,"Deliver a provincial revenue payment","paid",E.Trade),
        new(32,"Supreme Court",B.CivicOffice,"Establish a binding tax precedent","taxRuling",E.CivicBuilding),
        new(33,"Municipal Works Exchange",B.Marketplace,"Fund a joint municipal road project","roads",E.Roadworks),
        new(34,"Confidence Chamber",B.MeetingHouse,"Survive a confidence vote","survived",E.Influence),
        new(35,"Senate House",B.MeetingHouse,"Hear a senator’s programme","heard",E.Research),
        new(36,"Executive Mansion",B.CivicOffice,"Exercise an executive order","orders",E.Construction),
        new(37,"Joint Cabinet Office",B.CivicOffice,"Reach agreement with the premier","agreements",E.CivicBuilding),
        new(38,"Constituency Commission",B.School,"Win a district majority","victories",E.Influence),
        new(39,"Participatory Budget Office",B.Marketplace,"Fund a citizen proposal","grants",E.Trade),
        new(40,"Proxy Registry",B.CivicOffice,"Name a delegate for civil matters","civil",E.Research),
        new(41,"Conciliation Hall",B.MeetingHouse,"Win unanimous agreement","compromises",E.Recovery),
        new(42,"Citizen Inquiry Institute",B.University,"Adopt a panel’s findings","adopted",E.Research),
        new(43,"Hall of Town Councils",B.MeetingHouse,"Pass a national motion","motions",E.Roadworks),
        new(44,"House of the Two Chambers",B.CivicOffice,"Secure approval from both chambers","acts",E.CivicBuilding),
        new(45,"Constitutional Archive",B.School,"Observe a constitutional commitment","kept",E.Influence),
        new(46,"Conservation Bureau",B.School,"Complete a funded day of protection","protectedDays",E.Harvest),
        new(47,"Social Insurance Office",B.CivicOffice,"Keep all social guarantees for a day","kept",E.Housebuilding),
        new(48,"Union Hall",B.MeetingHouse,"Elect a workplace delegate","terms",E.Industry),
        new(49,"Sailors’ Mutual Bank",B.Dock,"Distribute a prize payment","distributed",E.Sailing),
        new(50,"Frontier Land Office",B.CivicOffice,"Earn frontier representation","seats",E.Roadworks),
        new(51,"Remote Polling Exchange",B.CivicOffice,"Carry a remote vote","passed",E.Research),
        new(52,"Petition Hall",B.MeetingHouse,"Bring an initiative into law","won",E.Influence),
        new(53,"Delegates’ Guesthouse",B.MeetingHouse,"Rotate the town meeting host","rotations",E.Hauling),
        new(54,"Public Accountability Office",B.CivicOffice,"Hear a petition","hearings",E.CivicBuilding),
        new(55,"Coalition Secretariat",B.MeetingHouse,"Honour a two-caucus agreement","accords",E.Trade),
        new(56,"Imperial Registry",B.CivicOffice,"Process a district case","processed",E.Construction),
        new(57,"Joint Staff College",B.Barracks,"Ratify a joint defence plan","plans",E.Fortification),
        new(58,"Inspectorate General",B.Barracks,"Complete an inspection of a serving commander","inspections",E.Training),
        new(59,"Privy Secretariat",B.CivicOffice,"Issue a personal directive","directives",E.Construction),
        new(60,"Congress Hall",B.MeetingHouse,"Pass a party resolution","resolutions",E.Influence),
        new(61,"Crisis Secretariat",B.CivicOffice,"Activate emergency powers","powers",E.Recovery),
        new(62,"Public Safety Academy",B.School,"Recruit a security officer","staff",E.Repairs),
        new(63,"Imperial Post",B.Marketplace,"Deliver a capital order","delivered",E.Roadworks),
        new(64,"Planning Institute",B.School,"Meet a development target","targets",E.Research),
        new(65,"Council Chamber",B.CivicOffice,"Appoint a councillor","councillors",E.CivicBuilding),
        new(66,"Concession Exchange",B.Marketplace,"Register an operating concession","licences",E.Trade),
        ..MandateSites(),
        ..CollectiveSites(),
        ..KinSites(),
        ..FeudalSites(),
        ..SynodSites(),
        ..FaithSites(),
        ..LegionSites(),
        ..DefenceSites(),
        ..EnterpriseSites(),
        ..CommerceSites(),
        ..VentureSites(),
        ..FinanceSites(),
        ..ScienceSites(),
        ..LaboratorySites(),
        ..ExamSites(),
        ..EducationSites(),
        ..HealthSites(),
        ..AgrarianSites(),
        ..HarvestSites(),
        ..WorksSites(),
        ..WorkshopSites(),
        ..TransitSites(),
        ..AthleticsSites(),
        ..SportsSites(),
        ..NetworkSites(),
        ..GamingSites(),
        ..GamesSites(),
        ..ArtsSites(),
        ..LeagueSites(),
        ..MediaSites(),
        ..CulinarySites(),
        ..EntertainmentSites(),
        ..HospitalitySites(),
        ..OutlawSites(),
        ..ExileSites(),
        ..SecretSites(),
        ..NomadSites(),
        ..EcologySites(),
        ..MaritimeSites(),
        ..RevolutionSites(),
        ..DystopiaSites(),
        ..UtopiaSites(),
        ..FantasySites(),
        ..StellarSites(),
        ..RealmSites(),
        ..FutureSites(),
        ..OriginSites(),
        ..CharactersSites(),
        ..PersonaSites(),
        ..InternetSites(),
        ..ExperimentSites(),
        ..HobbySites(),
        ..AbsurdSites(),
        new(363,"Climbing Academy",B.School,"Complete a climbing problem","tops",E.Recovery),
        new(381,"Esports Arena",B.Marketplace,"Win a competitive fixture","wins",E.Trade),
        new(441,"Culinary Institute",B.Marketplace,"Serve a meal","served",E.Food),
        new(518,"Prize Tribunal",B.Dock,"Capture a laden prize","prizes",E.Shipbuilding),
        new(660,"Relief Headquarters",B.CivicOffice,"Mobilise an emergency reserve","reserve",E.Recovery),
        new(661,"Court of Shadows",B.MeetingHouse,"Accumulate notoriety","infamy",E.Scouting),
        new(662,"Publicity Studio",B.Marketplace,"Make a public appearance","appearance",E.Influence),
        new(663,"Strategy Chamber",B.School,"Make a correct forecast","correct",E.Research),
        new(664,"School of Successors",B.School,"Give a successor a lesson","lessons",E.Training),
        new(665,"Sanctuary of Visions",B.MeetingHouse,"Fulfil a prophecy","fulfilled",E.Influence),
        new(666,"Delegates’ Bureau",B.CivicOffice,"Record an effective day of delegation","days",E.Construction),
        new(667,"House of Trades",B.Marketplace,"Practise a civilian craft","practice0",E.Materials),
        new(668,"Ant Exhibition Centre",B.School,"Publish a colony paper","papers",E.Research),
        new(736,"Metropolitan Works Office",B.CivicOffice,"Complete a public works project","works",E.Housebuilding)
    ];
    public static readonly IReadOnlyDictionary<int,SeatFacility> All=Sites.ToDictionary(s=>s.Number);
}

public sealed partial class NationPolicy
{
    private static void SeatProjectEffects(SeatState s,Action<NationEffect,float> change)
    {
        if (s.Project is not {Active:true,Strength:>0} p || p.Number!=s.Number) return;
        var effect=p.PublicAccess?NationEffect.Happiness:SeatFacilities.All[p.Number].Effect;
        change(effect,p.PublicAccess?p.Strength*.5f:p.Strength*.01f);
    }
}

public sealed partial class Simulation
{
    public string? SeatProjectProblem(int nation,int host)
    {
        var n=State.Nations[nation];
        if (!SeatFacilities.All.TryGetValue(n.Seat.Number,out var plan)) return "This charter has no dedicated building.";
        if (n.Seat.Project!=null)return "A national institution already occupies a site.";
        if (!State.Buildings.TryGetValue(host,out var site) || site.Nation!=nation || site.Health<=0 ||
            !site.Complete || site.Kind!=B.TownHall && site.Kind!=plan.Host) return "Choose a completed national hall or suitable workplace.";
        if (site.Improvement!=null) return "This site already has a construction crew.";
        if (site.Design?.Paused==true || SettlementOf(site) is {} town && Occupant(town)!=null)
            return "The building must be open and free from occupation.";
        if (site.Design?.Protected==true)return "Remove historical protection before altering the building.";
        if (site.Health<MaxStructureHealth(site)*.7f)return "Repair major damage first.";
        var cost=plan.Materials(site.Kind==plan.Host);
        return CanPayNearby(nation,cost,BuildingEntrance(site))?null:"Insufficient materials within reach of the entrance.";
    }

    public string? CommissionSeatProject(int nation,int host)
    {
        if (SeatProjectProblem(nation,host) is {} problem)return problem;
        var n=State.Nations[nation];
        var plan=SeatFacilities.All[n.Seat.Number];
        var site=State.Buildings[host];
        bool dedicated=site.Kind==plan.Host;
        var cost=plan.Materials(dedicated);
        foreach (var material in cost) SpendNear(nation,material.Key,material.Value,BuildingEntrance(site));
        site.Improvement=new(){Kind=ImprovementKind.Institution,Cost=cost,Seconds=dedicated?14:7,DesignTarget=plan.Number};
        n.Seat.WorksOrder=null;
        n.Seat.Project=new(){Number=plan.Number,Host=host,Dedicated=dedicated};
        Minute(n,plan.Name,$"Conversion started at {Rules.Buildings[site.Kind].Name} #{host}.");
        return null;
    }

    private string CompleteSeatProject(Building site,BuildingImprovement order)
    {
        var n=State.Nations[site.Nation];
        if(n.Seat.Project is not {} p || p.Host!=site.Id || p.Number!=order.DesignTarget) return "Former institutional rooms converted to civilian use";
        var plan=SeatFacilities.All[p.Number];
        p.Ready=true;
        p.PaidUntil=Day+4;
        p.Status=p.Number==n.Seat.Number ? "Commissioned · first service review at dawn" :
            "Historic rooms · dormant under the present government";
        Minute(n,plan.Name,p.Status);
        return $"{plan.Name} completed";
    }

    public string? CloseSeatProject(int nation)
    {
        var n=State.Nations[nation];
        if(n.Seat.Project is not {} p)return "No project is registered.";
        if(!p.Ready && State.Buildings.TryGetValue(p.Host,out var site) && site.Nation==nation &&
            site.Improvement is {Kind:ImprovementKind.Institution} && !Cancel(nation,p.Host))return "Construction could not be cancelled.";
        n.Seat.Project=null;
        Policy(nation).UpdateLegislation(n.Seat);
        Minute(n,SeatFacilities.All[p.Number].Name,p.Ready ? "Rooms returned to their civilian use. The building and its inventory remain." : "Institutional works cancelled.");
        return null;
    }

    public void SetPublicProject(int nation,bool open)
    {
        var n=State.Nations[nation];
        if(n.Seat.Project is not {} p || p.Number!=n.Seat.Number || p.PublicAccess==open)return;
        p.PublicAccess=open;
        p.Active=false;
        p.Strength=0;
        p.Status="New use takes effect at dawn";
        Policy(nation).UpdateLegislation(n.Seat);
    }

    private void SeatProjectDay(Nation n)
    {
        var s=n.Seat;
        if(s.WorksOrder is {} job){ReviewRoomOrder(n,job);return;}
        if(s.Project is not {} p)
        {
            if(n.Computer)ReviewNationalConstruction(n);
            return;
        }
        if(p.LastDay>=Day)return;
        p.LastDay=Day;
        p.Active=false;
        p.Strength=0;
        var plan=SeatFacilities.All[p.Number];
        if(!State.Buildings.TryGetValue(p.Host,out var host) || host.Nation!=n.Id || host.Health<=0 ||
            !p.Ready && host.Improvement?.Kind!=ImprovementKind.Institution)
        {
            s.Project=null;
            Minute(n,plan.Name,"The national appointment ended after loss of the site or cancellation of works.");
            Policy(n.Id).UpdateLegislation(s);
            return;
        }
        string? unavailable = p.Number!=s.Number ? "Historic rooms · dormant under the present government" :
            !p.Ready ? "Awaiting builders" :
            host.Health<MaxStructureHealth(host)*.7f ? "Major damage · order repairs" :
            host.Improvement!=null ? "Closed during building works" :
            p.Dedicated && Workers(host.Id)==0 ? "Assign a worker to the host workplace" :
            !InstitutionalHost(n,host) ? "The host is closed, understaffed or occupied" :
            !p.Dedicated && n.Leader==null ? "The shared chamber needs a serving leader" :
            Day>p.PaidUntil && n.Treasury<(p.Dedicated?2:1) ? "Maintenance unpaid · restore the treasury" : null;
        if(unavailable!=null)
        {
            p.Status=unavailable;
            Policy(n.Id).UpdateLegislation(s);
            return;
        }
        if(Day>p.PaidUntil)
        {
            n.Spend(Resource.Gold,p.Dedicated?2:1);
            p.PaidUntil=Day+3;
        }
        p.Active=true;
        p.OpenDays++;
        p.Installed=host.Design?.Installed??0;
        bool linked=Paving.SpeedAt(BuildingEntrance(host))>1;
        bool achieved=s.Read(plan.Account)>0;
        p.Strength=(p.Dedicated?3:1)+(linked?1:0)+Math.Min(2,p.Installed/5)+(achieved?2:0);
        p.Status=(p.PublicAccess?"Public gallery":"Institution in service")+
            (linked?" · paved entrance":" · no paved entrance")+(achieved?" · charter goal met":"");
        p.Work+=(p.Dedicated?2:1)+(linked?1:0)+(achieved?1:0);
        if(p.Work>=12)
        {
            p.Work-=12;
            p.Output++;
            if(p.PublicAccess)Minute(n,plan.Name,"An open day raised public trust.",2);
            else
            {
                s.Legitimacy=Math.Min(100,s.Legitimacy+2);
                Minute(n,plan.Name,"A completed institutional report raised legitimacy by 2.");
            }
            UseNationalReport(n,p);
        }
        Policy(n.Id).UpdateLegislation(s);
    }
}
