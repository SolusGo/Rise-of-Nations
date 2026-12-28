namespace Sovereign.Core;

public sealed class DesignHistory
{
    public int[] Subscribers {get;set;}=[];
    public bool IndexedBins {get;set;}
    public int DemandOwner {get;set;}
    public int DemandDay {get;set;}
    public int Samples {get;set;}
    public float Drawn {get;set;}
    public float MealTrend {get;set;}
    public int ToolUntil {get;set;}
    public int DriveUntil {get;set;}
    public int MidwifeUntil {get;set;}
    public int ReservedBy {get;set;}
    public int Permits {get;set;}
    public int ListedUntil {get;set;}
    public bool Habitat {get;set;}
    public int HabitatUntil {get;set;}
    public int Pavement {get;set;}
    public int Frame {get;set;}
    public string Exhibit {get;set;}="";
    public string Subject {get;set;}="";
    public int Patron {get;set;}
    public int WarmUntil {get;set;}
    public int NewsUntil {get;set;}
    public int SignalUntil {get;set;}
    public int DispatchOwner {get;set;}
    public int DispatchDay {get;set;}
    public string DispatchText {get;set;}="";
    public int WaterUntil {get;set;}
    public int OrchardUntil {get;set;}
    public int IndoorUntil {get;set;}
    public int RestorationUntil {get;set;}
    public int ShelterUntil {get;set;}
    public int Shield {get;set;}
    public long ShieldReady {get;set;}
    public int DepartAfter {get;set;}
    public bool Dispatch {get;set;}
    public int Built {get;set;}
    public int Installed {get;set;}
    public int Founder {get;set;}
    public int Renovated {get;set;}
    public bool Protected {get;set;}
    public float Wildlife {get;set;}=1;
    public float Pressure {get;set;}
    public int Operations {get;set;}
    public int LastActive {get;set;}
    public int PoweredUntil {get;set;}
    public int Charge {get;set;}
    public bool Priority {get;set;}
    public bool Conventional {get;set;}
    public bool CellInstalled {get;set;}
    public int FedBy {get;set;}
    public int Kits {get;set;}
    public int Components {get;set;}
    public float PreparedFood {get;set;}
    public int SupportUntil {get;set;}
    public int ImagingUntil {get;set;}
    public bool Exhibition {get;set;}
    public int CareDay {get;set;}
    public int Patients {get;set;}
    public int ServiceUntil {get;set;}
    public int PlatformUntil {get;set;}
    public int SolarUntil {get;set;}
    public int CargoUntil {get;set;}
    public int CargoOwner {get;set;}
    public int LastPatron {get;set;}
    public int SetupUntil {get;set;}
    public int TrainedUntil {get;set;}
    public bool Flexible {get;set;}
    public int AutomationUntil {get;set;}
    public bool Paused {get;set;}
    public string Order {get;set;}="";
    public int Steps {get;set;}
    public string Block {get;set;}="";
}

public sealed partial class Simulation
{
    private int EarliestDesign(BuildingKind kind)=>kind==BuildingKind.Foundry?9:
        Rules.Buildings[kind].Technology is {} id?AgeBook.Current.ById[id].Age:1;
    public string DesignName(Building site)=>site.Design==null?Rules.Buildings[site.Kind].Name:DesignName(site.Kind,site.Design.Installed);
    public string DesignName(BuildingKind kind,int age)
    {
        if(age==0)return Rules.Buildings[kind].Name;
        return kind switch
        {
            BuildingKind.House=>age switch {1=>"Primitive hut",2=>"Earthen home",<=4=>"Cottage",<=8=>"Townhouse",9=>"Brick terrace",<=12=>"Apartment",<=14=>"Residential tower",_=>"Modular habitat"},
            BuildingKind.TownHall=>age switch {1=>"Tribal Hearth",<=4=>"Village hall",5=>"Forum",6=>"Citadel",<=8=>"Civic palace",<=10=>"Government hall",<=14=>"Parliament",_=>"Planetary seat"},
            BuildingKind.Warehouse=>age switch {1=>"Storage pit",<=3=>"Storehouse",<=8=>"Warehouse",<=12=>"Freight depot",_=>"Logistics centre"},
            BuildingKind.Wall=>age switch{<=3=>"Palisade",<=5=>"Stone wall",<=12=>"Bastion",_=>"Shield wall"},
            BuildingKind.Gate=>age>=4?"Fortified gate":"Palisade gate",
            BuildingKind.Road=>age switch{<=2=>"Footpath",<=4=>"Cart track",<=10=>"Paved way",_=>"Transit corridor"},
            BuildingKind.Barracks when age>=4=>"Barracks",
            BuildingKind.Farm when age>=9=>"Mechanised farm",
            _=>Rules.Buildings[kind].Name
        };
    }
    private static int ExtraStorage(Building b)=>b.Design is {} d&&b.Kind is BuildingKind.Warehouse or BuildingKind.Granary or BuildingKind.TownHall?
        16*(d.Installed-1)+(d.IndexedBins?40:0):0;
    public static int DesignBeds(int age)=>age switch{<=2=>0,<=4=>1,<=8=>2,9=>4,<=12=>6,<=14=>9,_=>12};
    private static int ExtraBeds(Building b)=>b.Kind==BuildingKind.House&&b.Design is {} d?DesignBeds(d.Installed):0;
    public int RenewDistrict(int nation, Building start,bool sameKind,int limit=3)
    {
        if(!HasAges||start.Nation!=nation||limit<1)return 0;
        var n=State.Nations[nation];
        int issued=0;
        foreach(var s in State.Buildings.Values.Where(b=>b.Nation==nation&&b.Settlement==start.Settlement&&
            (!sameKind||b.Kind==start.Kind)&&!IsRouteSegment(b.Kind)&&!b.BlockAutomaticCrew&&b.Design is {Protected:false})
            .OrderByDescending(s=>s.Id==start.Id).ThenByDescending(s=>Residents(s.Id)).ThenBy(s=>s.Id))
        {
            if(n.Amount(Resource.Gold)<55||n.Amount(Resource.Wood)<45||n.Amount(Resource.Stone)<36||
                FoodDays(nation,Math.Max(1,Population(nation)))<6||issued>=limit)break;
            if(StartImprovement(nation,s.Id,ImprovementKind.Renovate)!=null)continue;
            AssignIdleCrew(s);issued++;
        }
        return issued;
    }
    private void ReviewHeritage(Nation n)
    {
        var k=n.Knowledge!;
        if(k.Age<2||k.PreserveDesigns||(!n.Computer&&!k.Renew)||n.Administration.Paused||Day-k.LastInvestment<12||
            Population(n.Id)<14||n.MealCoverage<.99f||State.Buildings.Values.Any(s=>s.Nation==n.Id&&NeedsConstruction(s)))return;
        var b=State.Buildings.Values.FirstOrDefault(s=>s.Nation==n.Id&&s.Kind==BuildingKind.House&&s.Design is {Protected:false} d&&
            d.Installed<k.Age&&Residents(s.Id)>=Capacity(s)&&s.Complete);
        if(b!=null&&RenewDistrict(n.Id,b,true,1)>0)k.LastInvestment=Day;
    }
}
