namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Concessions convey votes, never title to the inventory or to the workers.
    private const int MaxConcessions = 5;
    private static string? EssentialSector(BuildingKind kind) => kind switch
    {
        BuildingKind.Farm or BuildingKind.GatheringCamp or BuildingKind.Pasture or BuildingKind.Windmill or
            BuildingKind.HuntingCamp or BuildingKind.Farmhouse => "Food",
        BuildingKind.Quarry or BuildingKind.IronMine or BuildingKind.LumberCamp or BuildingKind.Foundry or
            BuildingKind.Toolworks or BuildingKind.Forge or BuildingKind.CharcoalKiln => "Materials",
        BuildingKind.PowerStation or BuildingKind.Substation or BuildingKind.ComputingCentre => "Utilities",
        BuildingKind.Clinic or BuildingKind.Hospital => "Care",
        BuildingKind.Warehouse or BuildingKind.Granary or BuildingKind.Dock or BuildingKind.FreightStation or
            BuildingKind.Marketplace or BuildingKind.TownHall => "Distribution",
        _=>null
    };

    private int RegisterLimit(int nation) => CurrentAge(nation) switch
    {
        0=>5, <=3=>1, <=6=>2, <=9=>3, <=12=>4, _=>5
    };

    private bool ActiveConcession(Nation n,int slot,out Building? site,out Citizen? holder)
    {
        var s=n.Seat;
        State.Buildings.TryGetValue(s.Read("site"+slot),out site);
        State.Citizens.TryGetValue(s.Read("holder"+slot),out holder);
        return site!=null && site.Nation==n.Id && EssentialSector(site.Kind)!=null && SiteOperational(site) &&
            holder!=null && CanServe(holder,n.Id);
    }

    private List<Citizen> CorporateVoters(Nation n)
    {
        var board=new List<Citizen>(MaxConcessions);
        var s=n.Seat;
        for(int slot=0;slot<MaxConcessions;slot++)
        {
            if(!ActiveConcession(n,slot,out _,out var holder)) continue;
            board.Add(holder!);
            if(s.Read("trust"+slot)!=0 && State.Citizens.TryGetValue(s.Read("trust"+slot),out var rep) &&
                CanServe(rep,n.Id) && !board.Contains(rep)) board.Add(rep);
        }
        if(board.Count==0 && n.Leader!=null && State.Citizens.TryGetValue(n.Leader.Citizen,out var executive) &&
            CanServe(executive,n.Id)) board.Add(executive);
        return board;
    }

    private void CorporateDay(Nation n)
    {
        var s=n.Seat;
        if(s.Read("bidSlot")!=0 && TenderProblem(n) is {} reason)RefundTender(n,reason);
        int active=0,unrepresented=0,workers=0,registered=0;
        for(int i=0;i<MaxConcessions;i++)
        {
            if(s.Read("site"+i)==0)continue;
            bool live=ActiveConcession(n,i,out var site,out var owner);
            if(site==null || site.Health<=0 || site.Nation!=n.Id || EssentialSector(site.Kind)==null ||
                owner==null || owner.Health<=0 || !owner.Adult || owner.Nation!=n.Id)
            {
                Minute(n,"Lapsed concession",$"Site #{s.Read("site"+i)} or its shareholder has left national service.",-2);
                ClearShare(s,i);
                continue;
            }
            registered++;
            if(s.Read("trust"+i)!=0 && (!State.Citizens.TryGetValue(s.Read("trust"+i),out var rep) || !CanServe(rep,n.Id)))
            {
                s.Set("trust"+i,0);
                Minute(n,"Vacant trust",$"Workers at site #{site.Id} need a new representative.",-1);
            }
            if(!live)continue;
            active++;
            if(s.Read("trust"+i)==0)unrepresented++;
            else workers++;
        }
        s.Set("controlled",active);
        int opposition=s.Read("opposition");
        if(registered==0)opposition-=2;
        else opposition+=unrepresented+(registered-active)*2-workers*2+(n.MissedPay is {Count:>0}?2:0);
        s.Set("opposition",Math.Clamp(opposition,0,12));
        if(active>0 && workers==active && opposition<5)s.Add("accordDays",1);
        else s.Set("accordDays",0);
    }

    private static void ClearShare(SeatState s,int i)
    {
        s.Set("site"+i,0);s.Set("holder"+i,0);s.Set("trust"+i,0);
    }

    private void CorporateBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        var holders=new HashSet<int>();
        var sectors=new HashSet<string>();
        int vacant=-1,unrepresented=-1,used=0;
        int limit=RegisterLimit(n.Id);
        int opposition=s.Read("opposition");
        var roster=new System.Text.StringBuilder();
        for(int i=0;i<MaxConcessions;i++)
        {
            if(s.Read("site"+i)==0){if(vacant<0)vacant=i;continue;}
            bool live=ActiveConcession(n,i,out var site,out var holder);
            used++;
            holders.Add(s.Read("holder"+i));
            if(site!=null && EssentialSector(site.Kind) is {} sector)sectors.Add(sector);
            int rep=s.Read("trust"+i);
            if(rep!=0)holders.Add(rep);
            else if(live && unrepresented<0)unrepresented=i;
            roster.AppendLine($"#{s.Read("site"+i)} · {site?.Kind.ToString()??"Lost"} · {holder?.PersonalName??"Vacant"} · {State.Citizens.GetValueOrDefault(rep)?.PersonalName??"No workers’ trust"} · {(live?"voting":"suspended")}");
            int slot=i;
            b.Offer("dissolve"+i,$"Dissolve concession #{s.Read("site"+i)}","Return the licence to the public. Remove both votes, relieve four opposition and lose two authority.",0,null,
                !live || opposition>=10 && n.Treasury<s.Reserve+5?25:0,()=>{
                    if(s.Read("bidSlot")==slot+1)RefundTender(n,"The licence was dissolved.");
                    ClearShare(s,slot);
                    s.Set("controlled",Math.Max(0,s.Read("controlled")-(live?1:0)));
                    s.Set("opposition",Math.Max(0,opposition-4));s.Set("accordDays",0);
                    s.Legitimacy=Math.Max(0,s.Legitimacy-2);
                    return $"Licence #{site?.Id} returned. The workplace and its goods remain intact.";});
        }
        var voters=CorporateVoters(n);
        b.Describe("Register of essential industries",$"Licences {used}/{limit} · voters {voters.Count} · opposition {opposition}/12 · agreed days {s.Read("accordDays")}/6\n"+
            "Each operating sector grants its shareholder a vote on motions, legislation and the corporate succession. A workers’ trust adds one vote. A franchise reform supersedes the register for legislation. Without an active seat the executive holds the casting vote.\n"+
            "Daily review grants 4% industry per active concession. Unrepresented sectors add one opposition daily. Suspensions add two. Trusts remove two. At eight, industrial action replaces those gains with a 15% penalty.\n"+roster);
        if(s.Read("bidder")>0)holders.Add(s.Read("bidder"));
        var citizenPool=ReviewRoster(n.Id);
        Citizen? owner=null,delegateFor=null;
        foreach(var c in citizenPool)
        {
            if(!CanServe(c,n.Id) || holders.Contains(c.Id) || c.Id==n.Leader?.Citizen)continue;
            if(owner==null || c.Wealth>owner.Wealth || c.Wealth==owner.Wealth && c.Id<owner.Id)owner=c;
            if(unrepresented<0 || c.Unit!=null)continue;
            int works=s.Read("site"+unrepresented);
            if(delegateFor==null || (c.Workplace==works && delegateFor.Workplace!=works) ||
                (c.Workplace==works)==(delegateFor.Workplace==works) && c.Wealth<delegateFor.Wealth)delegateFor=c;
        }
        var plants=new Dictionary<string,Building>();
        foreach(var plant in ReviewSites(n.Id))
        {
            if(plant.Nation!=n.Id || EssentialSector(plant.Kind) is not {} sector || sectors.Contains(sector) || !SiteOperational(plant))continue;
            if(!plants.TryGetValue(sector,out var current) || plant.Id<current.Id)plants[sector]=plant;
        }
        string? block=used>=limit?"Licence limit reached for this Age.":owner==null?"A new independent adult is needed.":null;
        bool primary=true;
        foreach(var (sector,plant) in plants.OrderBy(p=>p.Key,StringComparer.Ordinal))
        {
            b.Offer(primary?"concession":"concession"+plant.Id,$"Charter {sector}",$"{plant.Kind} #{plant.Id} grants {owner?.PersonalName??"a shareholder"} a controlling vote. Only one licence per sector.",6,block,used==0?20:opposition<4?8:0,()=>{
                s.Set("site"+vacant,plant.Id);s.Set("holder"+vacant,owner!.Id);s.Set("trust"+vacant,0);s.Set("accordDays",0);
                s.Add("licences",1);return $"{owner.PersonalName} holds the {sector} concession at #{plant.Id}.";});
            primary=false;
        }
        if(primary)b.Offer("concession","Charter a shareholder","Open a staffed essential site in a different sector.",6,"No additional operational sector.",0,()=>string.Empty);
        b.Offer("trustees","Form workers’ trust",$"Give {delegateFor?.PersonalName??"a civilian"} one vote at site #{s.Read("site"+unrepresented)}. Prefer local staff, then the poorest eligible civilian. Remove three opposition.",5,
            unrepresented<0?"No unrepresented active concession.":delegateFor==null?"Requires a civilian without a vote.":null,16,()=>{
                s.Set("trust"+unrepresented,delegateFor!.Id);s.Set("opposition",Math.Max(0,opposition-3));
                return $"{delegateFor.PersonalName} joined the board as trustee.";});
        b.Offer("arbitrate","Submit to arbitration","Remove five opposition at a cost of three authority. All titles remain.",0,
            opposition<3?"No material dispute.":null,opposition>=6?24:0,()=>{
                s.Legitimacy=Math.Max(0,s.Legitimacy-3);s.Set("opposition",Math.Max(0,opposition-5));return "Grievances settled by arbitration.";});
        b.Offer("audit","Inspect the public register","Publish ownership records for two trust and one authority. Available every five days.",2,
            s.Read("publish")>Day?$"Next publication on day {s.Read("publish")}.":null,s.Trust<45?6:0,()=>{
                s.Set("publish",Day+5);s.Trust=Math.Min(100,s.Trust+2);s.Legitimacy=Math.Min(100,s.Legitimacy+1);
                return $"{voters.Count} eligible votes recorded across {used} sectors.";});
        TenderOptions(n,b,owner);
        if(opposition>=8)b.Warn("Industrial action. Appoint trustees, arbitrate or dissolve a concession.");
        b.Badge("A voice on every board",s.Read("accordDays")>=6);
    }
}
