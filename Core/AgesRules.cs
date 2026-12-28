using System.Text.Json;
namespace Sovereign.Core;

public sealed partial class Balance
{
    // Callers can hand the live balance back to Load or New when switching
    // games. Always derive the new campaign from the original Timeless table.
    private Balance? _classic;
    internal Balance OriginalRules=>_classic??this;
    internal Balance ForAges(AgesSettings options)
    {
        var rules=(Balance)MemberwiseClone();
        rules._classic=OriginalRules;
        var book=AgeBook.Current;
        rules.Technologies=book.Technologies.ToDictionary(d=>d.Id,d=>new TechnologyRule(d.Name,d.Field,d.Requires,
            new(d.Cost),options.Scale(d.Work),d.Facility,new(d.Effects),d.Sight,d.Capacity),StringComparer.Ordinal);
        // Campaign-private prices. Never change the menu's original rules.
        rules.Units=JsonSerializer.Deserialize<Dictionary<UnitKind,UnitRule>>(JsonSerializer.Serialize(Units,Json),Json)!;
        rules.Units[UnitKind.Infantry].Cost=new(){[Resource.Food]=7,[Resource.Wood]=4,[Resource.Gold]=2};
        var sites=rules.Buildings=JsonSerializer.Deserialize<Dictionary<BuildingKind,BuildingRule>>(
            JsonSerializer.Serialize(Buildings,Json),Json)!;
        foreach(var kind in Enum.GetValues<BuildingKind>().Where(k=>k>BuildingKind.PowerStation))
        {
            var name=System.Text.RegularExpressions.Regex.Replace(kind.ToString(),"([a-z])([A-Z])","$1 $2");
            var tech=book.Unlocks.GetValueOrDefault(kind);
            int age=tech==null?1:book.ById[tech].Age;
            sites[kind]=new BuildingRule {Name=name,Description=tech==null?"A local source of food or teaching.":book.ById[tech].Outcome,
                Cost=new(){[Resource.Wood]=6+age*2,[Resource.Stone]=age*2}, Radius=3,FootprintWidth=4,FootprintDepth=3.5f,
                Health=180+age*15,Builders=2,Seconds=5+age,Jobs=kind is BuildingKind.GatheringCamp or BuildingKind.HuntingCamp?2:1,
                Storage=kind==BuildingKind.Granary?440:0,Influence=15};
        }
        foreach(var (kind,tech) in book.Unlocks) sites[kind].Technology=tech;
        foreach(var kind in new[]{BuildingKind.GatheringCamp,BuildingKind.HuntingCamp})
        {
            sites[kind].Product=Resource.Food;sites[kind].Yield=kind==BuildingKind.GatheringCamp?6:9;
            sites[kind].Description=kind==BuildingKind.GatheringCamp?"Harvest renewable berries and carry them to a depot.":"Hunt wild game. Rest the camp to restore local herds.";
        }
        void Form(BuildingKind kind,string name,int wood,int stone=0)
        {
            var s=sites[kind];s.Name=name;s.Cost=new(){[Resource.Wood]=wood};if(stone>0)s.Cost[Resource.Stone]=stone;
        }
        Form(BuildingKind.TownHall,"Tribal Hearth",35,10);
        sites[BuildingKind.TownHall].Jobs=1;
        sites[BuildingKind.TownHall].Description="Seat, beds, stores and emergency teaching. One resident can study here.";
        Form(BuildingKind.House,"Primitive Hut",10);
        Form(BuildingKind.LumberCamp,"Woodcutter’s Camp",8);
        Form(BuildingKind.Quarry,"Stone Gathering Site",10);
        Form(BuildingKind.Warehouse,"Storage Pit",12,4);
        Form(BuildingKind.Barracks,"Training Grounds",16,5);
        Form(BuildingKind.Wall,"Wooden Palisade",3);
        Form(BuildingKind.Gate,"Palisade Gate",6);
        Form(BuildingKind.Road,"Footpath",1);
        Form(BuildingKind.EldersCircle,"Elders’ Circle",8,3);
        Form(BuildingKind.School,"Scribal School",16,6);
        Form(BuildingKind.CivicOffice,"Civic Office",20,8);

        Form(BuildingKind.University,"University",25,16);
        Form(BuildingKind.ResearchInstitute,"Research Institute",34,20);
        // The primitive collection sites work without ore or an iron tool.
        foreach(var kind in new[]{BuildingKind.LumberCamp,BuildingKind.Quarry})
        {
            sites[kind].Product=sites[kind].DropOff;
            sites[kind].Yield=kind==BuildingKind.LumberCamp?3.2f:2.2f;
            sites[kind].Description+=" Away from deposits, workers hand-collect smaller loads.";
        }
        sites[BuildingKind.Forge].Storage=40;
        sites[BuildingKind.Spaceport].Storage=24;
        sites[BuildingKind.Airfield].Storage=16;
        sites[BuildingKind.Farmhouse].Storage=Math.Max(20,sites[BuildingKind.Farmhouse].Storage);
        sites[BuildingKind.EldersCircle].Jobs=2;
        sites[BuildingKind.EldersCircle].Description="Apprentices and teachers study together here.";
        return rules;
    }
}
public sealed partial class Simulation
{
    public bool HasAges => State.World.Ages!=null;
    public int CurrentAge(int nation) => State.Nations[nation].Knowledge?.Age ?? 0;
    public Knowledge Studies(int nation) => State.Nations[nation].Knowledge ?? throw new InvalidOperationException("Timeless campaign");
    private Knowledge FoundKnowledge(Nation country,AgesSettings options)
    {
        var k=new Knowledge {Age=options.Start,Founded=options.Start,Management=country.Computer?StudyManagement.Automatic:options.Management,
            Advancement=country.Computer?AdvancementPolicy.Automatic:options.Advancement,RepeatOn=country.Computer};
        k.Entered[k.Age]=Day;
        foreach(var d in AgeBook.Current.Technologies)
            if(d.Common && d.Age<k.Age)country.Research.Completed.Add(d.Id);
        k.Chronicle.Add(new(){Id="founding",Day=Day,Era=k.Age,Source=country.Name});
        return k;
    }

    private static void ValidateProgression(GameState state)
    {
        if(state.Vessels.Values.Any(v=>v.Plating is <0 or >60||!float.IsFinite(v.Plating)||v.MedicalStores is <0 or >4||
            v.TreatmentDay<0||state.World.Ages==null&&(v.Plating>0||v.MedicalStores>0||v.RescueDrone||v.TideUntil!=0)))
            throw new InvalidDataException("Invalid fleet equipment");
        if(state.Treaties.Values.Any(t=>!float.IsFinite(t.AdvancePayment)||t.AdvancePayment<0||
            t.AdvancePayment>0&&(state.World.Ages==null||!IsSupplyTreaty(t.Kind)||t.DepositDay<=0||t.AdvancePayment>Math.Min(t.NetPrice,6))))
            throw new InvalidDataException("Invalid commercial deposit.");
        static bool InvalidRecord(ArchivedCitizen c, bool hasAges) => c.Academic is { } a &&
            (!hasAges || !Enum.IsDefined(a.Field) || !float.IsFinite(a.Work) || a.Work < 0 || a.Discoveries < 0 ||
                a.Mentor < 0 || a.Mentor == c.Id || a.ReviewWins < 0);
        bool ages = state.World.Ages != null;
        if (state.CitizenArchive.Values.Any(c => InvalidRecord(c, ages)) ||
            state.Nations.Any(n => n.Departures?.Values.Any(c => InvalidRecord(c, ages)) == true))
            throw new InvalidDataException("Invalid academic record.");
        foreach (var ruin in state.Ruins.Values)
            if (ruin.Heritage is { } h && (state.World.Ages is not { } era || h.Built < 1 || h.Built > era.Ceiling ||
                h.Installed < 1 || h.Installed > era.Ceiling || h.Founder < 0 || h.Founder >= state.Nations.Count ||
                h.Renovated < 0 || h.Frame is < 0 or > 3 || h.Pavement is < 0 or > 3 || h.Subject == null ||
                h.Patron < 0 || h.Exhibit == null || h.Exhibit != "" && !AgeBook.Current.ById.ContainsKey(h.Exhibit)))
                throw new InvalidDataException("Invalid ruined design " + ruin.Id);
        if(state.World.Ages is not {} settings)
        {
            if(state.Frontier!=null || state.Nations.Any(n=>n.Knowledge!=null) || state.Buildings.Values.Any(b=>b.Kind>BuildingKind.PowerStation||b.Design!=null)||
                state.Citizens.Values.Any(c=>c.CareerStudy!=null||c.Kit!=null)||state.Companies.Values.Any(c=>c.Armour!=null))
                throw new InvalidDataException("Missing progression settings.");
            return;
        }
        if(state.Version<25 || state.Frontier==null || state.Frontier.Open<settings.Start || state.Frontier.Open>settings.Ceiling)
            throw new InvalidDataException("Invalid Ages save header.");
        var book=AgeBook.Current;
        foreach(var force in state.Companies.Values)
            if(force.Armour is {} a&&(a.Driver==a.Gunner||a.Driver<=0||a.Gunner<=0||a.Shells is <0 or >12||
                a.Fuel is <0 or >180||a.Integrity is <=0 or >100||!float.IsFinite(a.Fuel+a.Integrity+a.At.X+a.At.Y+a.Heading)))
                throw new InvalidDataException("Invalid company vehicle "+force.Id);
        foreach(var c in state.Citizens.Values)
            if(c.CareerStudy is {} career&&(!float.IsFinite(career.Work)||career.Work<0||
                    !Enum.IsDefined(career.Field)||career.ReviewWins<0||career.HostCode<0||career.HostCode>state.Nations.Count||
                    career.ContractSite<0||career.Rival<0||career.Rival==c.Id||career.OfferedUntil<0||
                    career.Mentor<0||career.Mentor==c.Id||career.Discoveries<0||career.VisitEnd< -1||
                    career.AwardDay<0||career.TrainedDay<0||career.FellowshipUntil<0||
                    career.PreviousField is {} field&&!Enum.IsDefined(field))||
                c.Freight is {} freight&&(freight.Cover is <0 or >6||!float.IsFinite(freight.Cover)||
                    freight.Cover>0&&(freight.Underwriter<0||freight.Underwriter>=state.Nations.Count))||
                c.Kit is {} kit&&(kit.Seconds<0||(kit.Seconds>0)!=(kit.Pending!="")||
                new[]{kit.Equipped,kit.Pending}.Any(key=>key!=""&&!book.Armaments.Any(a=>a.Id==key&&a.Role==c.Unit))))
                throw new InvalidDataException("Invalid career, freight policy or soldier equipment "+c.Id);
        foreach(var s in state.Buildings.Values)
        {
            if(s.Design is not {} d||(d.Built<1||d.Installed<1||d.Installed>settings.Ceiling||d.Built>settings.Ceiling||
                d.ReservedBy<0||d.ReservedBy>state.Nations.Count||d.Permits is <0 or >2||d.ListedUntil<0||d.HabitatUntil<0||
                d.Habitat&&s.Kind!=BuildingKind.Dock||d.ReservedBy>0&&(s.Kind!=BuildingKind.Spaceport||d.Order!=""||state.Nations[d.ReservedBy-1].Knowledge?.Booked?.Site!=s.Id)||
                d.Frame is <0 or >3||d.Pavement is <0 or >3||d.Exhibit==null||d.Subject==null||d.Patron<0||d.Exhibit!=""&&!book.ById.ContainsKey(d.Exhibit)||
                d.Subscribers==null||d.Subscribers.Length>4||d.Subscribers.Any(id=>id<=0)||
                d.Subscribers.Distinct().Count()!=d.Subscribers.Length||
                (d.Subscribers.Length>0)!=(d.Order is "joint-stock" or "chartered-companies")||
                d.IndexedBins&&s.Kind!=BuildingKind.Warehouse||d.DemandOwner<0||d.DemandOwner>state.Nations.Count||d.DemandDay<0||d.Samples is <0 or >6||
                !float.IsFinite(d.Drawn+d.MealTrend)||d.Drawn<0||d.MealTrend<0||
                d.DispatchOwner<0||d.DispatchOwner>state.Nations.Count||d.DispatchDay<0||d.DispatchText is null or {Length:>240}||
                d.ToolUntil<0||d.DriveUntil<0||d.MidwifeUntil<0||d.WarmUntil<0||d.NewsUntil<0||d.SignalUntil<0||d.WaterUntil<0||d.OrchardUntil<0||d.IndoorUntil<0||
                d.RestorationUntil<0||d.ShelterUntil<0||d.Shield is <0 or >12||d.ShieldReady<0||
                d.SetupUntil<0||d.TrainedUntil<0||d.AutomationUntil<0||d.Flexible&&!FlexibleLines.ContainsKey(s.Kind)||d.DepartAfter<0||d.CareDay<0||d.Patients is <0 or >17||d.SupportUntil<0||d.ImagingUntil<0||d.Steps<0||d.Order==null||d.Kits<0||d.Components<0||d.Charge is <0 or >3||
                d.Wildlife is <0 or >1||d.Pressure is <0 or >5||d.PlatformUntil<0||d.SolarUntil<0||d.CargoUntil<0||
                d.CargoUntil>0&&(s.Kind!=BuildingKind.Spaceport||d.CargoOwner<0||d.CargoOwner>=state.Nations.Count)||
                (d.Order==""?d.Steps!=0:!Works.Any(o=>o.Site==s.Kind&&o.Study==d.Order&&d.Steps<o.Days))||
                d.PreparedFood is <0 or >12||!float.IsFinite(d.Wildlife+d.Pressure+d.PreparedFood))||
                s.Improvement is {Kind:ImprovementKind.Renovate} update&&(s.Design==null||update.DesignTarget<1||update.DesignTarget>settings.Ceiling))
                throw new InvalidDataException("Invalid installation "+s.Id);
        }
        HashSet<int> manifest=[];
        foreach(var n in state.Nations)
        {
            var k=n.Knowledge;var p=n.Research;
            if(k==null||p==null||p.Queue==null||p.Funded==null||p.Completed==null||p.Progress==null||
                k.Pledge<0||k.Endowment is <0 or >3||k.Booked is {} booking&&(booking.Site<=0||booking.Shifts is <0 or >=3||
                    booking.Customer!=n.Id||booking.Operator<0||booking.Operator>=state.Nations.Count||booking.Expires<0||
                    state.Buildings.TryGetValue(booking.Site,out var pad)&&pad.Design?.ReservedBy!=n.Id+1)||
                k.GrantUntil<0||k.WarningUntil<0||!Enum.IsDefined(k.Grant)||k.Chronicle==null||k.Chronicle.Any(e=>e==null||string.IsNullOrEmpty(e.Id)||e.Day<=0||e.Era<1||e.Era>settings.Ceiling)||
                k.Plan==null||k.Sources==null||k.Insights==null||k.Credits==null||k.Entered==null||
                k.Directions==null||k.ChangeDay==null||k.Entered.Length!=17||
                !ValidTransit(n,state,manifest)||k.Aviation==null||k.Aviation.Any(a=>a==null||a.Base==0||a.Fuel is <0 or >6||a.ReadyDay<0||a.Flights<0||
                    a.Flight is {} f&&(!a.Plane||f.Distance<0||f.Passengers==null||f.Passengers.Length>4||
                        f.Boarding is <0 or >200||f.Parcels is not (0 or 3)||f.Arrival<0||
                        f.Arrival==0&&(f.Passengers.Length!=0||f.Parcels>0)||
                        f.Parcels>0&&(!state.World.LocalStores||f.Passengers.Length>0)||
                        f.Passengers.Any(id=>id<=0||!manifest.Add(id)||state.Citizens.TryGetValue(id,out var p)&&
                            (p.Nation!=n.Id||p.Embarked>=0||p.Unit!=null))||!float.IsFinite(f.Position.X+f.Position.Y+f.Target.X+f.Target.Y+f.Distance+f.Heading)))||
                k.Aviation.Select(a=>a.Base).Distinct().Count()!=k.Aviation.Count||
                k.Contacts==null||k.Milestones==null||k.Bartered==null||k.Deliveries==null||k.ProductiveFarms==null||
                k.ReliefDays is <0 or >3||k.ReliefSeat<0||k.ReliefSeconds<0||k.ReliefSeconds>600||
                k.MissionStages is <0 or >3||k.CreditBalance<0||k.Premiums is <0 or >25||k.ClaimsPaid<0||
                k.Claims<0||k.Claims>k.Policies||!float.IsFinite(k.Premiums+k.ClaimsPaid)||Math.Abs(k.Policies-k.ClaimsPaid-k.Premiums)>.01f||
                !Enum.IsDefined(k.Course)||k.Refinements!=null&&(k.Refinements.Length!=5||k.Refinements.Any(v=>v<0)||k.Refinements.Sum(v=>(long)v)!=k.Repeat)||
                k.Repeat<0||k.Transition<0||!float.IsFinite(k.Transition+k.CreditBalance+k.SeedStores)||
                k.Directions.Any(i=>i is <0 or >2)||k.Plan.Count>281||k.Plan.Distinct().Count()!=k.Plan.Count||
                k.Donations==null||k.Donations.Any(p=>!book.ById.TryGetValue(p.Key,out var node)||!float.IsFinite(p.Value)||p.Value<0||
                    p.Value+k.Insights.GetValueOrDefault(p.Key)>settings.Scale(node.Work)*.45f+.001f)||
                k.Insights.Any(p=>!book.ById.TryGetValue(p.Key,out var node)||!k.Sources.ContainsKey(p.Key)||node.Age>settings.Ceiling||
                    !float.IsFinite(p.Value)||p.Value<0||p.Value>settings.Scale(node.Work)*.45f)||
                k.Credits.Any(p=>!book.ById.ContainsKey(p.Key)||p.Value==null||p.Value.Values.Any(v=>!float.IsFinite(v)||v<0))||
                k.Age<settings.Start || k.Age>settings.Ceiling || k.Entered.Length!=17 || k.Entered[k.Age]<=0 ||
               k.ChangeDay.Length!=4 || k.Directions.Length!=4 || !Enum.IsDefined(k.Focus)||!Enum.IsDefined(k.Management)||!Enum.IsDefined(k.Advancement) ||
               p.Queue.Count>8 || p.Queue.Distinct().Count()!=p.Queue.Count || p.Queue.Any(p.Completed.Contains) ||
               p.Completed.Concat(p.Queue).Concat(p.Funded).Any(id=>string.IsNullOrEmpty(id)||!book.ById.TryGetValue(id,out var d)||d.Age>k.Age) ||
               p.Progress.Any(entry=>!book.ById.TryGetValue(entry.Key,out var d)||d.Age>k.Age||!p.Funded.Contains(entry.Key)||
                   !float.IsFinite(entry.Value)||entry.Value<0||entry.Value>settings.Scale(d.Work)) ||
               k.Plan.Any(id=>string.IsNullOrEmpty(id)||!book.ById.TryGetValue(id,out var d)||d.Age>settings.Ceiling))
                throw new InvalidDataException($"Invalid progress for {n.Name}.");
        }
        if(state.Citizens.Values.Any(c=>c.Embarked<0&&!manifest.Contains(c.Id)))
            throw new InvalidDataException("Missing passenger manifest");
    }
    public bool Eligible(int nation, Discovery d)
    {
        var profile=State.Nations[nation].Profile!;
        return d.Common || d.Eligibility=="government/"+profile.Government ||
            d.Eligibility=="group/"+Rules.Nations.Governments[profile.Government].Group ||
            profile.OriginId!=null && d.Eligibility=="origin/"+profile.OriginId;
    }
    public Decision Availability(int nation,string key,BuildingKind? building=null,bool costs=false)
    {
        List<Requirement> issues=[];
        var n=State.Nations[nation];
        int age=CurrentAge(nation);
        bool design=building.HasValue;
        if(!HasAges)return new(AccessState.Unavailable,issues);
        if(design)key=Rules.Buildings[building!.Value].Technology??"";
        var d=AgeBook.Current.ById.GetValueOrDefault(key);
        if(!design && (d==null||!Eligible(nation,d)))return new(AccessState.Unavailable,[new("identity","",key,"Unavailable to this government or origin")]);
        int min=building==BuildingKind.Foundry?9:d?.Age??1;
        if(min>State.World.Ages!.Ceiling)return new(AccessState.AboveCeiling,[new("ceiling",age.ToString(),min.ToString(),"Beyond this campaign’s ceiling")]);
        if(!design && n.Research.Completed.Contains(key))return new(AccessState.Known,issues);
        if(min>age)issues.Add(new("age",age.ToString(),min.ToString(),"Enter the "+AgeBook.Name(min)+" Age"));
        if(d!=null)
        foreach(string dep in design?new[]{key}:d.Requires)
            if(!n.Research.Completed.Contains(dep))issues.Add(new("discovery","missing",dep,"Research "+AgeBook.Current.ById[dep].Name));
        if(costs && !design && issues.Count==0 && ResearchProblem(nation,key) is {Length:>0} p)
            issues.Add(new("site","",key,p));
        return new(issues.Count>0?AccessState.Locked:AccessState.Available,issues);
    }
    public string? BuildLock(int nation,BuildingKind kind)=>HasAges?Availability(nation,"",kind).Problem:null;
}
