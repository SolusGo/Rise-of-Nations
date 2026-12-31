namespace Sovereign.Core;

public sealed record WorksOrder(string Study,BuildingKind Site,string Label,int Days,bool Electricity,Dictionary<Resource,float> Price,
    Resource? Product=null,float Amount=0);

public sealed partial class Simulation
{
    public static readonly WorksOrder[] Works =
    [
        new("chartered-companies",BuildingKind.Marketplace,"Charter a trading post · 8 gold proceeds, share with local investors",3,false,new(){[Resource.Wood]=7,[Resource.Gold]=2},Resource.Gold,8),
        new("joint-stock",BuildingKind.Forge,"Fund a tools venture with up to four investors",3,false,new(){[Resource.Iron]=4,[Resource.Wood]=3,[Resource.Gold]=5},Resource.Tools,4),
        new("reckoning",BuildingKind.Toolworks,"Calibrate cutting patterns · save 10% of materials for 12 days",1,false,new(){[Resource.Wood]=2,[Resource.Gold]=2}),
        new("coinage",BuildingKind.Marketplace,"Mint 8 gold from local metal",2,false,new(){[Resource.Iron]=3,[Resource.Fuel]=1},Resource.Gold,8),
        new("standards-of-measure",BuildingKind.Warehouse,"Index standard bins · add 40 storage per material",2,false,new(){[Resource.Wood]=5,[Resource.Stone]=2}),
        new("mapmaking",BuildingKind.School,"Survey national approaches every third day for 9 days",2,false,new(){[Resource.Wood]=3,[Resource.Gold]=2}),
        new("geometry",BuildingKind.School,"Train engineers to survey longer public works",1,false,new(){[Resource.Wood]=2}),
        new("civic-training",BuildingKind.CivicOffice,"Train two local administrators",2,false,new(){[Resource.Gold]=4}),
        new("organisation",BuildingKind.Barracks,"Rest and drill the most fatigued reservists",1,false,new(){[Resource.Food]=3,[Resource.Gold]=3}),
        new("boroughs",BuildingKind.CivicOffice,"Repair up to four damaged district buildings by 30",2,false,new(){[Resource.Wood]=8,[Resource.Stone]=4}),
        new("blast-furnaces",BuildingKind.Foundry,"Fire the furnace · +25% line speed for 12 days",2,false,new(){[Resource.Fuel]=4,[Resource.Iron]=2}),
        new("anatomy",BuildingKind.Hospital,"Train surgeons · two extra patients per shift for 16 days",2,false,new(){[Resource.Tools]=2,[Resource.Gold]=6}),
        new("supply-bases",BuildingKind.Dock,"Stock six rations for troops near the pier",1,false,new(){[Resource.Food]=6}),
        new("translation",BuildingKind.School,"Teach two interpreters and circulate translated study notes",2,false,new(){[Resource.Gold]=4,[Resource.Wood]=2}),
        new("networking",BuildingKind.ComputingCentre,"Connect the national network · +20% study for 8 days",2,true,new(){[Resource.Tools]=2,[Resource.Gold]=5}),
        new("atmospheric-observation",BuildingKind.Observatory,"Run an atmospheric survey · 12 days of advance watch",2,false,new(){[Resource.Tools]=1,[Resource.Gold]=4}),
        new("digital-administration",BuildingKind.ComputingCentre,"Staff remote office services for 12 days",2,true,new(){[Resource.Tools]=1,[Resource.Gold]=6}),
        new("telegraph",BuildingKind.FreightStation,"Wire public offices and stations within 46 m for 18 days",2,false,new(){[Resource.Iron]=2,[Resource.Wood]=3}),
        new("telephone",BuildingKind.CivicOffice,"Open a staffed exchange · relay news to homes for 12 days",2,true,new(){[Resource.Tools]=2,[Resource.Gold]=4}),
        new("stone-tools",BuildingKind.TownHall,"Repair stone tools · +15% construction within 26 m for 8 days",1,false,new(){[Resource.Wood]=2,[Resource.Stone]=2}),
        new("hideworking",BuildingKind.HuntingCamp,"Fit winter wraps · protect hunts for 12 days",1,false,new(){[Resource.Wood]=2}),
        new("trail-signs",BuildingKind.TownHall,"Mark paths · 6 days of extra watch and swifter scouts",1,false,new(){[Resource.Wood]=2}),
        new("tally-sticks",BuildingKind.TownHall,"Pay four workers one gold each for recorded shifts",1,false,new(){[Resource.Gold]=4}),
        new("draft-power",BuildingKind.Farm,"Harness a team · +15% field growth for 10 days",1,false,new(){[Resource.Wood]=3,[Resource.Food]=2}),
        new("iron-ploughs",BuildingKind.Farm,"Fit iron ploughs · +20% field growth for 16 days",2,false,new(){[Resource.Iron]=2,[Resource.Wood]=2}),
        new("quarry-tools",BuildingKind.Quarry,"Refit stone cutters · +25% yield for 12 days",1,false,new(){[Resource.Wood]=3,[Resource.Stone]=2}),
        new("mine-pumps",BuildingKind.IronMine,"Pump shafts · protect extraction for 18 days",2,false,new(){[Resource.Tools]=1,[Resource.Wood]=3}),
        new("waterwheels",BuildingKind.Windmill,"Install a shore wheel · +20% field growth within 16 m for 16 days",2,false,new(){[Resource.Wood]=8,[Resource.Stone]=2}),
        new("wind-power",BuildingKind.Toolworks,"Rig coastal sails · drive this off-grid workshop for 14 days",2,false,new(){[Resource.Wood]=5,[Resource.Tools]=1}),
        new("mill-gearing",BuildingKind.Windmill,"Share wheel power with workshops within 16 m for 12 days",1,false,new(){[Resource.Iron]=2,[Resource.Wood]=3}),
        new("precision-tools",BuildingKind.Forge,"Hand fit two tool sets · aid nearby builders for 12 days",2,false,new(){[Resource.Wood]=2,[Resource.Iron]=2},Resource.Tools,2),
        new("drill",BuildingKind.Barracks,"Train eight soldiers in formation",2,false,new(){[Resource.Gold]=4}),
        new("applied-science",BuildingKind.ResearchInstitute,"Convene an interdisciplinary team for the lead subject",3,false,new(){[Resource.Gold]=8,[Resource.Tools]=1}),
        new("civic-patronage",BuildingKind.MeetingHouse,"Dedicate a work to a local patron",2,false,new(){[Resource.Gold]=8,[Resource.Stone]=3}),
        new("academies",BuildingKind.University,"Fund a fellowship in the current research field",2,false,new(){[Resource.Gold]=10}),
        new("glassmaking",BuildingKind.CivicOffice,"Glaze district windows · protect homes from cold for 16 days",2,false,new(){[Resource.Stone]=4,[Resource.Fuel]=2}),
        new("midwifery",BuildingKind.Farmhouse,"Visit households · reduce illness pressure for 10 days",1,false,new(){[Resource.Food]=2,[Resource.Gold]=2}),
        new("cave-painting",BuildingKind.TownHall,"Paint a founding mural",1,false,new(){[Resource.Wood]=2,[Resource.Stone]=1}),
        new("monuments",BuildingKind.MeetingHouse,"Raise a stele naming a settlement elder",2,false,new(){[Resource.Stone]=6,[Resource.Gold]=3}),
        new("scriptoria",BuildingKind.School,"Copy a signed discovery into the local archive",2,false,new(){[Resource.Wood]=2,[Resource.Gold]=3}),
        new("photography",BuildingKind.CivicOffice,"Exhibit a portrait of a working scholar",1,false,new(){[Resource.Gold]=3,[Resource.Tools]=1}),
        new("cultural-archives",BuildingKind.PrintingHouse,"Publish a historical edition",2,false,new(){[Resource.Gold]=4,[Resource.Wood]=2}),
        new("generative-design",BuildingKind.ComputingCentre,"Curate a public design exhibition",2,true,new(){[Resource.Gold]=4,[Resource.Tools]=1}),
        new("living-memory",BuildingKind.Observatory,"Preserve a resident’s life story",3,true,new(){[Resource.Gold]=6,[Resource.Tools]=1}),
        new("irrigation",BuildingKind.Farm,"Dig irrigation channels · 24 days",2,false,new(){[Resource.Wood]=3,[Resource.Stone]=2}),
        new("orchards",BuildingKind.Farm,"Plant an orchard · 18 days of fruit",4,false,new(){[Resource.Wood]=4,[Resource.Food]=2}),
        new("closed-farms",BuildingKind.Farm,"Fit indoor growing beds · 30 days on power",3,true,new(){[Resource.Steel]=3,[Resource.Tools]=2}),
        new("aqueducts",BuildingKind.CivicOffice,"Supply nearby homes with water · 24 days",3,false,new(){[Resource.Stone]=8,[Resource.Gold]=4}),
        new("hearthcraft",BuildingKind.TownHall,"Share heat with nearby huts · 6 days",1,false,new(){[Resource.Wood]=4}),
        new("herbal-lore",BuildingKind.GatheringCamp,"Dress wounds of four nearby workers",1,false,new(){[Resource.Food]=2}),
        new("field-dressings",BuildingKind.Barracks,"Treat up to six wounded soldiers",1,false,new(){[Resource.Food]=3}),
        new("regimental-command",BuildingKind.Barracks,"Rally the eight least experienced soldiers",2,false,new(){[Resource.Gold]=6,[Resource.Food]=2}),
        new("staff-college",BuildingKind.Barracks,"Train the three senior officers",2,false,new(){[Resource.Gold]=6,[Resource.Tools]=1}),
        new("welfare-services",BuildingKind.CivicOffice,"Pay two gold to each of four homeless residents",1,false,new(){[Resource.Gold]=8}),
        new("theatres",BuildingKind.MeetingHouse,"Stage a play for discontented residents",2,false,new(){[Resource.Gold]=4,[Resource.Wood]=2}),
        new("signal-fires",BuildingKind.Watchtower,"Maintain a signal fire · 6 nights",1,false,new(){[Resource.Wood]=3}),
        new("beacon-lines",BuildingKind.Watchtower,"Light nearby signal towers · 10 days",2,false,new(){[Resource.Wood]=5,[Resource.Gold]=2}),
        new("radio",BuildingKind.Watchtower,"Broadcast local warnings · 12 days",1,true,new(){[Resource.Tools]=1,[Resource.Gold]=2}),
        new("autonomous-probes",BuildingKind.ComputingCentre,"Deploy short-range survey probes · 6 days",2,true,new(){[Resource.Fuel]=2,[Resource.Tools]=1}),
        new("orbital-warning",BuildingKind.Spaceport,"Launch early warning relay · 16 days",3,true,new(){[Resource.Fuel]=4,[Resource.Steel]=2}),
        new("planetary-relay",BuildingKind.Spaceport,"Launch civic relay · 36 days",4,true,new(){[Resource.Fuel]=6,[Resource.Steel]=3,[Resource.Tools]=2}),
        new("gazettes",BuildingKind.PrintingHouse,"Publish local news · 8 days",1,false,new(){[Resource.Wood]=2,[Resource.Gold]=1}),
        new("broadcasting",BuildingKind.PrintingHouse,"Fund national radio programmes · 10 days",2,true,new(){[Resource.Gold]=7,[Resource.Tools]=1}),
        new("television",BuildingKind.CivicOffice,"Hold a televised debate · 8 days",1,true,new(){[Resource.Gold]=4}),
        new("digital-media",BuildingKind.ComputingCentre,"Stream live performances · 14 days",2,true,new(){[Resource.Gold]=6}),
        new("disaster-planning",BuildingKind.CivicOffice,"Prepare eight sheltered homes · 12 days",2,true,new(){[Resource.Wood]=5,[Resource.Gold]=3}),
        new("civil-shields",BuildingKind.Substation,"Charge a civilian shield · 12 hits",3,true,new(){[Resource.Steel]=4,[Resource.Tools]=2,[Resource.Fuel]=3}),
        new("experimental-method",BuildingKind.University,"Conduct a repeatable trial in the active field",2,false,new(){[Resource.Gold]=5}),
        new("research-labs",BuildingKind.ResearchInstitute,"Equip a laboratory for the active field",2,false,new(){[Resource.Tools]=2,[Resource.Gold]=4}),
        new("specialist-models",BuildingKind.ComputingCentre,"Train a model for the active field",2,true,new(){[Resource.Tools]=1,[Resource.Gold]=6}),
        new("atomic-science",BuildingKind.ResearchInstitute,"Fund a peaceful energy research grant",3,false,new(){[Resource.Gold]=8,[Resource.Iron]=2}),
        new("frontier-theory",BuildingKind.Observatory,"Commission a frontier fellowship",3,true,new(){[Resource.Gold]=10,[Resource.Tools]=2}),
        new("technical-colleges",BuildingKind.School,"Train two power engineers",2,false,new(){[Resource.Gold]=5,[Resource.Tools]=1}),
        new("guilds",BuildingKind.Toolworks,"Train two workshop apprentices",2,false,new(){[Resource.Gold]=4,[Resource.Wood]=2}),
        new("oral-tradition",BuildingKind.EldersCircle,"Apprentice another learner",1,false,new(){[Resource.Wood]=1}),
        new("remote-teaching",BuildingKind.ComputingCentre,"Teach three distant workers",2,true,new(){[Resource.Gold]=5}),
        new("seed-exchanges",BuildingKind.Farmhouse,"Resow nearby fields below half yield",1,false,new(){[Resource.Food]=3}),
        new("ecological-restoration",BuildingKind.CivicOffice,"Restore hunting grounds and scrub local pollution for 12 days",3,false,new(){[Resource.Gold]=8,[Resource.Wood]=6,[Resource.Tools]=2}),
        new("orbital-charters",BuildingKind.Spaceport,"Inspect the platform and issue two permits",2,true,new(){[Resource.Fuel]=2,[Resource.Tools]=1}),
        new("launch-brokers",BuildingKind.Spaceport,"Advertise berths to research partners · 18 days",2,true,new(){[Resource.Fuel]=4,[Resource.Gold]=2}),
        new("planetary-museum",BuildingKind.MeetingHouse,"Exhibit an international study · +2 approval for 18 days",2,false,new(){[Resource.Wood]=6,[Resource.Gold]=5}),
        new("planetary-works",BuildingKind.CivicOffice,"Pledge building materials · contributions from two towns",3,false,new(){[Resource.Wood]=8,[Resource.Stone]=6,[Resource.Tools]=1}),
        new("ocean-arcologies",BuildingKind.Dock,"Moor habitat · 4 beds, 2 food and 1 tool every six days",4,true,new(){[Resource.Steel]=5,[Resource.Tools]=3,[Resource.Food]=4}),
        new("intergenerational-trust",BuildingKind.Bank,"Endow the next three national projects",3,false,new(){[Resource.Gold]=48,[Resource.Wood]=18}),
        new("synthesis",BuildingKind.Observatory,"Convene a synthesis · halve the next refinement’s work",3,true,new(){[Resource.Gold]=10,[Resource.Tools]=2}),
        new("barter",BuildingKind.TownHall,"Sell surplus firewood",1,false,new(){[Resource.Wood]=5},Resource.Gold,2),
        new("charcoal-pits",BuildingKind.TownHall,"Burn pit charcoal",2,false,new(){[Resource.Wood]=6},Resource.Fuel,2),
        new("bronze-casting",BuildingKind.Forge,"Cast bronze fittings from stone and charcoal",2,false,new(){[Resource.Stone]=3,[Resource.Wood]=4},Resource.Tools,1),
        new("ironworking",BuildingKind.Forge,"Recover bog iron",2,false,new(){[Resource.Stone]=4,[Resource.Wood]=3},Resource.Iron,2),
        new("steelmaking",BuildingKind.Forge,"Hand forge steel",2,false,new(){[Resource.Iron]=2,[Resource.Fuel]=1},Resource.Steel,1),
        new("looms",BuildingKind.Farmhouse,"Hand weave cloth",2,false,new(){[Resource.Wood]=2},Resource.Textiles,1),
        new("printing-press",BuildingKind.PrintingHouse,"Print a public bulletin for six days",2,false,new(){[Resource.Wood]=1,[Resource.Gold]=2}),
        new("banking",BuildingKind.Bank,"Issue 20 gold credit, repay 22",1,false,new(){[Resource.Wood]=2},Resource.Gold,20),
        new("harvest-feasts",BuildingKind.TownHall,"Fund a four-day harvest feast",1,false,new(){[Resource.Food]=4}),
        new("assembly-lines",BuildingKind.VehiclePlant,"Assemble a vehicle chassis",3,true,new(){[Resource.Steel]=3,[Resource.Tools]=1}),
        new("semiconductors",BuildingKind.ComputingCentre,"Fabricate an electronics batch",2,true,new(){[Resource.Iron]=1,[Resource.Tools]=1}),
        new("robotics",BuildingKind.RoboticsWorks,"Assemble handling equipment",3,true,new(){[Resource.Steel]=2,[Resource.Tools]=2}),
        new("satellites",BuildingKind.Spaceport,"Launch communications relay · 24 days",4,true,new(){[Resource.Fuel]=6,[Resource.Steel]=2,[Resource.Tools]=1}),
        new("orbital-survey",BuildingKind.Spaceport,"Launch survey satellite · 18 days",3,true,new(){[Resource.Fuel]=4,[Resource.Steel]=2}),
        new("orbital-construction",BuildingKind.Spaceport,"Assemble service platform · 24 days",3,true,new(){[Resource.Steel]=4,[Resource.Tools]=1,[Resource.Fuel]=3}),
        new("orbital-freight",BuildingKind.Spaceport,"Launch one pod · four iron · 12 days in orbit",2,true,new(){[Resource.Iron]=4,[Resource.Fuel]=2}),
        new("orbital-industry",BuildingKind.Spaceport,"Refine the pod and return three steel",2,true,new(){[Resource.Tools]=1},Resource.Steel,3),
        new("orbital-solar",BuildingKind.Spaceport,"Deploy solar array · 18 days of district power",3,true,new(){[Resource.Fuel]=2,[Resource.Steel]=2,[Resource.Tools]=1}),
        new("stellar-collectors",BuildingKind.Spaceport,"Deploy collector array · 36 days of district power",4,true,new(){[Resource.Fuel]=3,[Resource.Steel]=4,[Resource.Tools]=2}),
        new("deep-surveys",BuildingKind.Spaceport,"Survey an asteroid and return six iron",5,true,new(){[Resource.Fuel]=6,[Resource.Tools]=1},Resource.Iron,6),
        new("orbital-labs",BuildingKind.Spaceport,"Launch laboratory · 24 days",5,true,new(){[Resource.Fuel]=8,[Resource.Steel]=4,[Resource.Tools]=2}),
        new("public-oaths",BuildingKind.TownHall,"Reaffirm the charter under the current leader",1,false,new(){[Resource.Gold]=8}),
        new("public-lectures",BuildingKind.School,"Open a lecture to a local worker",1,false,new(){[Resource.Gold]=3,[Resource.Wood]=1}),
        new("tournament-circuit",BuildingKind.MeetingHouse,"Host a tournament and pay the local entrants",2,false,new(){[Resource.Gold]=8,[Resource.Food]=3}),
        new("trail-relays",BuildingKind.Warehouse,"Prepare a six-meal field cache",1,false,new(){[Resource.Food]=6}),
        new("reserve-drills",BuildingKind.TownHall,"Train nearby reserves in peacetime",2,false,new(){[Resource.Gold]=4,[Resource.Food]=2}),
        new("sanctuary-care",BuildingKind.MeetingHouse,"Open the hall to households in distress",2,false,new(){[Resource.Food]=3}),
        new("public-bakeries",BuildingKind.Farmhouse,"Bake six field rations",1,false,new(){[Resource.Food]=6,[Resource.Wood]=1}),
        new("hidden-markets",BuildingKind.Marketplace,"Sell surplus off the books · lose 4 loyalty",1,false,new(){[Resource.Wood]=8},Resource.Gold,7),
        new("living-legends",BuildingKind.MeetingHouse,"Sponsor an epic about a living citizen",2,false,new(){[Resource.Gold]=7}),
        new("field-kitchens",BuildingKind.Farmhouse,"Prepare six meals for nearby troops",1,false,new(){[Resource.Food]=6,[Resource.Gold]=1}),
        new("replay-analysis",BuildingKind.ComputingCentre,"Study the last domestic battle",2,true,new(){[Resource.Gold]=5}),
        new("interactive-models",BuildingKind.ComputingCentre,"Train apprentices using workshop records",2,true,new(){[Resource.Gold]=4,[Resource.Tools]=1}),
        new("civic-wards",BuildingKind.CivicOffice,"Run district services for twelve days",2,false,new(){[Resource.Gold]=6}),
        new("relief-columns",BuildingKind.Gate,"Train an escort at the gate",2,false,new(){[Resource.Gold]=5,[Resource.Food]=3}),
        new("travelling-exhibits",BuildingKind.MeetingHouse,"Prepare an exhibition for the next intertown road shipment",2,false,new(){[Resource.Gold]=8,[Resource.Wood]=2}),
        new("public-games",BuildingKind.MeetingHouse,"Hold local games for nearby residents",2,false,new(){[Resource.Gold]=3,[Resource.Food]=2}),
        new("mass-education",BuildingKind.School,"Open a public class for three workers",2,false,new(){[Resource.Gold]=8,[Resource.Wood]=3}),
        new("transition-training",BuildingKind.RoboticsWorks,"Retrain a production crew for automation",2,true,new(){[Resource.Gold]=6,[Resource.Tools]=1}),
        new("assistive-care",BuildingKind.Clinic,"Fit rehabilitation devices · 16 days",2,false,new(){[Resource.Tools]=2,[Resource.Steel]=1}),
        new("diagnostic-imaging",BuildingKind.Hospital,"Calibrate scanners · 24 days",2,true,new(){[Resource.Tools]=2,[Resource.Gold]=4}),
        new("longevity-care",BuildingKind.Hospital,"Support older households · 12 days",2,true,new(){[Resource.Food]=4,[Resource.Tools]=1,[Resource.Gold]=5}),
        new("emergency-care",BuildingKind.Hospital,"Staff an emergency ward for twelve days",1,false,new(){[Resource.Food]=3,[Resource.Gold]=2}),
        new("resource-recovery",BuildingKind.RoboticsWorks,"Recover iron from retired tools",2,true,new(){[Resource.Tools]=2},Resource.Iron,1),
        new("interstellar-mission",BuildingKind.Spaceport,"Construct mission stage · three required",7,true,new(){[Resource.Fuel]=12,[Resource.Steel]=5,[Resource.Tools]=3,[Resource.Gold]=15})
    ];
    public string? WorksProblem(int owner,Building site,WorksOrder order)
    {
        if(!HasAges||site.Nation!=owner||!State.Buildings.TryGetValue(site.Id,out var stored)||site!=stored||
            site.Kind!=order.Site||!Works.Contains(order)||!site.Complete||site.Health<=0||site.Design==null)return "No operating site";
        if(site.Design.ReservedBy>0)return "The pad is reserved for a partner";
        if(site.Design.Order!="")return "Finish the active order";
        var n=State.Nations[owner];var k=Studies(owner);
        if(k.ReliefSeat==site.Id)return "Finish foraging first";
        if(!n.Research.Completed.Contains(order.Study))return "Study "+Rules.Technologies[order.Study].Name;
        if(ProgrammeProblem(n,site,order.Study) is string issue)return issue;
        if(order.Study=="banking"&&(k.CreditBalance>0||ReviewSites(owner).Any(s=>s.Nation==owner&&s.Design?.Order=="banking")))return "Repay outstanding credit first";
        if(order.Study=="interstellar-mission"&&k.MissionStages>=3)return "Mission launched";
        if(order.Price.ContainsKey(Resource.Food)&&FoodDays(owner,Math.Max(1,Population(owner)))<4)return "Keep food for households";
        if(!CanPayNearby(owner,order.Price,BuildingEntrance(site)))return "Deliver materials to a nearby depot";
        return null;
    }
    public string? OrderWorks(int owner,Building site,WorksOrder order)
    {
        if(WorksProblem(owner,site,order) is string blocked)return blocked;
        foreach(var (material,amount) in order.Price)SpendNear(owner,material,amount,BuildingEntrance(site));
        var op=site.Design!;
        if(order.Study is "joint-stock" or "chartered-companies")
        {
            op.Subscribers=LocalInvestors(site).Select(c=>c.Id).ToArray();
            foreach(int id in op.Subscribers)State.Citizens[id].Wealth--;
        }
        op.Order=order.Study;op.Steps=0;op.Block="Waiting for a staffed shift";
        return null;
    }
    // Ingredients for finished shifts stay spent. No outputs, launches or
    // role benefits exist until the last shift, so a cancellation is final.
    public bool CancelWorks(int owner,int site)
    {
        if(!HasAges||!State.Buildings.TryGetValue(site,out var b)||b.Nation!=owner||
            b.Design is not {} d||d.Order==""||b.Health<=0||d.ReservedBy!=0)return false;
        var job=Works.Single(w=>w.Study==d.Order);
        float left=1-d.Steps/(float)job.Days;
        foreach(var (r,v) in job.Price)RestoreMaterials(owner,r,v*left,b.Position);
        SettleShares(b,d,false);
        d.Steps=0;d.Order="";d.Paused=false;d.Block="";
        return true;
    }
    // The pod is held outside the economy until it crosses the receiving gate.
    // An expired unprocessed pod waits on the pad if there is no free storage.
    public string? RecoverPod(int owner,Building port)
    {
        if(!HasAges||port.Nation!=owner||port.Kind!=BuildingKind.Spaceport||!port.Complete||port.Health<=0||
            !State.Buildings.TryGetValue(port.Id,out var site)||site!=port||
            port.Design is not {CargoUntil:>0} d||d.CargoOwner!=owner)return "No pod to recover";
        if(d.Order=="orbital-industry"||d.Paused)return "Wait for the processing shift";
        if(!OnDuty(port))return d.Block="Staff the recovery pad";
        if(FactoryFreeSpace(port,Resource.Iron)<4)return d.Block="Make room for four iron";
        var n=State.Nations[owner];
        if(HasLocalInventories)
        {
            port.Inventory??=new float[Nation.ResourceCount];
            port.Inventory[(int)Resource.Iron]+=4;
        }
        n.Stock[(int)Resource.Iron]+=4;
        d.CargoUntil=0;
        d.Block="";
        Tell(owner,"Four iron recovered at spaceport "+port.Id);
        return null;
    }
    public bool Connected(Building site)=>site.Design?.PoweredUntil>=Day||PowerSource(site)!=0;
    public bool GridLoad(Building b)=>HasAges&&b.Design!=null&&b.Complete&&b.Health>0&&
        (b.Kind is BuildingKind.Hospital or BuildingKind.ComputingCentre or BuildingKind.RoboticsWorks
            or BuildingKind.Spaceport or BuildingKind.VehiclePlant or BuildingKind.Substation||
            b.Kind==BuildingKind.Watchtower&&State.Nations[b.Nation].Research.Completed.Contains("radar")||
            b.Kind==BuildingKind.House&&b.Design.Installed>=11||TransitPower(b)||DistrictLoad(b)||FoodGridLoad(b));

    public float GridReach(Building station)=>station.Kind==BuildingKind.Substation?25:GridRadius;
    public int ServiceCapacity(Building station)
    {
        var known=State.Nations[station.Nation].Research.Completed;
        if(station.Kind==BuildingKind.Substation)return 3;
        if(station.Kind==BuildingKind.Spaceport)return station.Design!.SolarUntil<=Day?0:known.Contains("stellar-collectors")?8:4;
        if(station.Design!.Conventional)return 4;
        return known.Contains("fusion-power")?12:known.Contains("atomic-power")?8:4;
    }

    public IEnumerable<Building> GridArea(Building source)=>ReviewSites(source.Nation).Where(b=>
        b.Nation==source.Nation&&b.Position.DistanceTo(source.Position)<=GridReach(source)&&GridLoad(b)&&
        !(source.Kind==BuildingKind.Substation&&b.Kind==BuildingKind.Substation));

    public string? InstallCell(int owner,Building site)
    {
        if(!GridLoad(site)||site.Nation!=owner||!State.Buildings.TryGetValue(site.Id,out var live)||live!=site||
            site.Kind==BuildingKind.Substation||site.Design!.CellInstalled||
            !State.Nations[owner].Research.Completed.Contains("distributed-storage"))return "No suitable facility";
        var price=new Dictionary<Resource,float>{{Resource.Tools,1},{Resource.Iron,2}};
        if(!CanPayNearby(owner,price,BuildingEntrance(site)))return "Deliver one tool and two iron nearby";
        foreach(var (r,qty) in price)SpendNear(owner,r,qty,BuildingEntrance(site));
        site.Design.CellInstalled=true;
        return null;
    }
    private bool BuyDistrictPower(Nation n,Building source,int capacity)
    {
        var price=new Dictionary<Resource,float>{{Resource.Fuel,n.Research.Completed.Contains("turbines")?1:2}};
        if(capacity>=8)price[Resource.Tools]=.25f;
        var door=BuildingEntrance(source);
        if(!CanPayNearby(n.Id,price,door)){source.Design!.Block="Fuel or maintenance shortage";return false;}
        foreach(var (r,v) in price)SpendNear(n.Id,r,v,door);
        return true;
    }

    private void DistrictPower(Nation n, Building[] sites)
    {
        var known=n.Research.Completed;
        var loads=sites.Where(GridLoad)
            .OrderByDescending(b=>known.Contains("smart-grid")&&b.Design!.Priority)
            .ThenByDescending(b=>b.Kind==BuildingKind.Hospital)
            .ThenByDescending(b=>known.Contains("public-utilities")&&b.Kind==BuildingKind.House&&b.Design!.Pressure>1)
            .ThenByDescending(b=>n.Computer && HasLocalInventories && FoodGridLoad(b) && OnDuty(b))
            .ThenByDescending(b=>known.Contains("load-dispatch")&&b.Design!.Order!="")
            .ThenBy(b=>b.Id).ToArray();
        foreach(var b in loads)b.Design!.FedBy=0;
        foreach(var port in sites.Where(b=>b.Kind==BuildingKind.Spaceport&&b.Design!.SolarUntil>Day&&!b.Design.Paused&&OnDuty(b)))
        {
            int capacity=ServiceCapacity(port);
            foreach(var customer in loads.Where(b=>!Connected(b)&&b.Position.DistanceTo(port.Position)<=GridRadius)
                .OrderByDescending(b=>b==port).Take(capacity))
                {customer.Design!.PoweredUntil=Day;customer.Design.FedBy=port.Id;}
        }
        foreach(var source in sites.Where(b=>b.Kind is BuildingKind.PowerStation or BuildingKind.Substation))
        {
            var design=source.Design!;
            if(design.Paused||!OnDuty(source)||source.Factory is {OperatorPause:true} or {AirPause:true})continue;
            bool relay=source.Kind==BuildingKind.Substation;
            if(relay&&!Connected(source)&&design.Charge<=0)continue;
            int capacity=ServiceCapacity(source);
            var served=loads.Where(b=>!Connected(b)&&(!relay||b.Kind!=BuildingKind.Substation)&&
                b.Position.DistanceTo(source.Position)<=GridReach(source)).ToArray();
            // Smart meters pair the load of two apartments on one circuit.
            int halfSlots=capacity*2;
            served=served.Where(b=>
            {
                int need=known.Contains("intelligent-buildings")&&b.Kind==BuildingKind.House?1:2;
                if(need>halfSlots)return false;
                halfSlots-=need;return true;
            }).ToArray();
            if(served.Length==0)continue;
            if(relay)
            {
                if(Connected(source))design.Charge=known.Contains("reserve-power")?3:1;
                else
                {
                    design.Charge--;
                    Inspire(n.Id,"Outage bridged",.2f,"reserve-power","smart-grid","resilient-networks");
                }
            }
            else if(!BuyDistrictPower(n,source,capacity))continue;
            design.Block="";design.LastActive=Day;design.Operations++;
            foreach(var b in served){b.Design!.PoweredUntil=Day;b.Design.FedBy=source.Id;}
        }
        foreach(var b in loads)
        {
            var d=b.Design!;
            if(!d.CellInstalled)
            {
                if(n.Computer&&!n.Administration.Paused&&b.Kind==BuildingKind.Hospital&&
                    known.Contains("distributed-storage")&&n.Amount(Resource.Tools)>6&&n.Amount(Resource.Iron)>10)
                    InstallCell(n.Id,b);
                continue;
            }
            if(d.FedBy>0)d.Charge=1;
            else if(d.Charge>0)
            {
                d.Charge--;d.PoweredUntil=Day;
                Inspire(n.Id,"Cell discharge",.2f,"resilient-networks","smart-grid");
            }
        }
    }
    private void ServiceDay(Nation n)
    {
        int id=n.Id;
        var k=Studies(id);var known=n.Research.Completed;
        var sites=NationalSites(id).Where(b=>b.Nation==id&&b.Design!=null&&b.Health>0&&b.Complete).ToArray();
        if(known.Contains("electricity"))DistrictPower(n,sites);
        LaunchDay(n);
        AirDay(n,sites);
        SurfaceDay(n,sites);
        if(k.Directions[3]==2&&n.Amount(Resource.Gold)>5&&!n.Research.Paused&&ResearchStaff(id,2)>1)
        {
            n.Spend(Resource.Gold,.5f);k.StudyLink=Day;
        }
        if(HasDiplomacy)SettleDeposits(n);
        if(k.CreditBalance>0)
        {
            float repay=Math.Clamp(n.Amount(Resource.Gold)-2,0,Math.Min(1,k.CreditBalance));
            n.Spend(Resource.Gold,repay);k.CreditBalance-=repay;
        }
        bool automatic=n.Computer&&!n.Administration.Paused;
        if(automatic&&known.Contains("maritime-health"))ReviewMarineStores(n);
        if(automatic&&known.Contains("rescue-drones")&&n.Amount(Resource.Tools)>4&&n.Amount(Resource.Fuel)>10)
            foreach(var boat in State.Vessels.Values.Where(s=>s.Nation==id&&!s.RescueDrone&&!s.Moving))
                if(CommissionDrone(id,boat.Id)==null)break;
        if(automatic&&HasLocalInventories&&known.Contains("insurance"))k.CoverFreight=n.Amount(Resource.Gold)>48;
        foreach(var b in sites)
        {
            var d=b.Design!;
            if(b.Kind==BuildingKind.HuntingCamp)d.Wildlife=Math.Min(1,d.Wildlife+(known.Contains("game-trails")?.54f:.38f));
            if(d.CargoUntil>0&&d.CargoOwner!=id)
            {
                d.CargoUntil=0;
                if(d.Order=="orbital-industry"){d.Order="";d.Steps=0;}
                d.Block="The former operator lost a cargo pod";
            }
            if(d.Habitat)InspectHabitat(n,b);
            if(d.Paused||d.ReservedBy>0)continue;
            if(automatic&&b.Factory!=null)ReviewProduction(n,b);
            if(d.CargoUntil>0&&d.Order!="orbital-industry"&&(d.CargoUntil<=Day||!known.Contains("orbital-industry")))
                RecoverPod(id,b);
            CommunityShift(n,b,d);
            DistrictShift(n,b,d);
            if(b.Kind==BuildingKind.House)
            {
                int residents=Residents(b.Id);
                float risk=Math.Max(0,residents-4)*.11f+(n.MealCoverage<.9f?.8f:0);
                float reduction=(known.Contains("clean-water")?.2f:0)+(known.Contains("sanitation")?.3f:0)+(known.Contains("public-health")?.5f:0);
                d.Pressure=Math.Clamp(d.Pressure+risk-reduction-(Connected(b)?.6f:0)-(d.MidwifeUntil>Day?.35f:0),0,5);
                continue;
            }
            if(b.Kind is BuildingKind.Hospital or BuildingKind.Clinic)
                CareShift(n,b,d,sites);
            // Roads, walls and gates have no automatic works programme.
            // Existing manual orders still follow the ordinary crew checks.
            bool canAssign=d.Order==""&&automatic&&!IsRouteSegment(b.Kind);
            bool staffed=canAssign&&OnDuty(b);
            if(staffed)
            {
                string? key=b.Kind switch
                {
                    BuildingKind.FreightStation when known.Contains("telegraph")&&d.SignalUntil<=Day&&
                        n.Amount(Resource.Iron)>6&&n.Amount(Resource.Wood)>20&&
                        District(b,46).Any(o=>o.Kind==BuildingKind.CivicOffice&&OnDuty(o))=>"telegraph",
                    BuildingKind.TownHall when n.Amount(Resource.Gold)<12&&n.Amount(Resource.Wood)>60=>"barter",
                    BuildingKind.TownHall when n.Amount(Resource.Wood)>50&&n.Amount(Resource.Fuel)<10&&known.Contains("charcoal-pits")=>"charcoal-pits",
                    BuildingKind.TownHall when HasService(n,"public-oaths")&&n.Amount(Resource.Gold)>65&&n.Leader?.Citizen!=d.LastPatron=>"public-oaths",
                    BuildingKind.School when HasService(n,"public-lectures")&&n.Amount(Resource.Gold)>40&&Day%12==id%12=>"public-lectures",
                    BuildingKind.CivicOffice when HasService(n,"civic-wards")&&n.Amount(Resource.Gold)>68&&d.ServiceUntil<=Day=>"civic-wards",
                    BuildingKind.Hospital when known.Contains("emergency-care")&&d.ServiceUntil<=Day&&sites.Any(s=>s.Design!.Pressure>2)&&n.Amount(Resource.Gold)>24=>"emergency-care",
                    BuildingKind.Clinic when known.Contains("assistive-care")&&d.SupportUntil<=Day&&n.Amount(Resource.Tools)>7&&n.Amount(Resource.Steel)>6=>"assistive-care",
                    BuildingKind.Hospital when known.Contains("longevity-care")&&d.SupportUntil<=Day&&Connected(b)&&n.Amount(Resource.Tools)>5&&n.Amount(Resource.Gold)>45&&
                        Population(id)>5&&ReviewRoster(id).Any(c=>c.Nation==id&&c.Age>=74&&c.Home>0)=>"longevity-care",
                    BuildingKind.Hospital when known.Contains("diagnostic-imaging")&&d.ImagingUntil<=Day&&Connected(b)&&n.Amount(Resource.Tools)>8&&n.Amount(Resource.Gold)>60=>"diagnostic-imaging",
                    BuildingKind.MeetingHouse when HasService(n,"travelling-exhibits")&&n.Amount(Resource.Gold)>75&&
                        !d.Exhibition&&HasLocalInventories=>"travelling-exhibits",
                    BuildingKind.Forge when n.Amount(Resource.Tools)<5=>"bronze-casting",
                    BuildingKind.Forge when n.Amount(Resource.Iron)<10=>"ironworking",
                    BuildingKind.Forge when n.Amount(Resource.Steel)<10=>"steelmaking",
                    BuildingKind.PrintingHouse when k.PressUntil<Day&&n.Amount(Resource.Gold)>50=>"printing-press",
                    BuildingKind.VehiclePlant when d.Kits==0&&n.Amount(Resource.Steel)>10&&Connected(b)=>"assembly-lines",
                    BuildingKind.RoboticsWorks when known.Contains("transition-training")&&n.Amount(Resource.Gold)>62&&Connected(b)&&Students(b,"transition-training").Any()=>"transition-training",
                    BuildingKind.RoboticsWorks when d.Kits==0&&n.Amount(Resource.Tools)>8&&Connected(b)=>"robotics",
                    BuildingKind.ComputingCentre when d.Components==0&&n.Amount(Resource.Tools)>8&&Connected(b)=>"semiconductors",
                    BuildingKind.Spaceport when d.CargoUntil>0&&d.PlatformUntil>Day+2=>"orbital-industry",
                    BuildingKind.Spaceport when d.PlatformUntil<=Day&&known.Contains("orbital-construction")&&n.Amount(Resource.Steel)>14&&n.Amount(Resource.Fuel)>18&&n.Amount(Resource.Tools)>6=>"orbital-construction",
                    BuildingKind.Spaceport when d.SolarUntil<=Day&&d.PlatformUntil>Day+4&&n.Amount(Resource.Steel)>14&&n.Amount(Resource.Tools)>6&&known.Contains("orbital-solar")=>known.Contains("stellar-collectors")?"stellar-collectors":"orbital-solar",
                    BuildingKind.Spaceport when d.CargoUntil==0&&d.PlatformUntil>Day+5&&known.Contains("orbital-industry")&&n.Amount(Resource.Iron)>15&&n.Amount(Resource.Steel)<10&&n.Amount(Resource.Tools)>4=>"orbital-freight",
                    BuildingKind.Spaceport when d.PlatformUntil>Day+6&&known.Contains("launch-brokers")&&n.Amount(Resource.Fuel)>18&&
                        State.Nations.Any(p=>LaunchPartners(p.Id,id))&&(d.Permits==0||d.ListedUntil<=Day)=>d.Permits==0?"orbital-charters":"launch-brokers",
                    BuildingKind.Dock when known.Contains("ocean-arcologies")&&!d.Habitat&&Connected(b)&&n.Amount(Resource.Steel)>15&&
                        n.Amount(Resource.Tools)>9&&Population(id)>=Beds(id)-1=>"ocean-arcologies",
                    BuildingKind.Bank when known.Contains("intergenerational-trust")&&k.Endowment==0&&n.Amount(Resource.Gold)>150&&k.RepeatOn=>"intergenerational-trust",
                    BuildingKind.Observatory when k.Capstone&&k.RepeatOn&&known.Contains("synthesis")&&n.Amount(Resource.Gold)>85&&n.Amount(Resource.Tools)>6=>"synthesis",
                    BuildingKind.Spaceport when k.LabUntil<Day&&n.Amount(Resource.Fuel)>16&&known.Contains("orbital-labs")=>"orbital-labs",
                    BuildingKind.Spaceport when k.RelayUntil<Day&&n.Amount(Resource.Fuel)>14&&known.Contains("satellites")=>"satellites",
                    BuildingKind.Spaceport when k.MissionStages<3&&k.Capstone&&n.Amount(Resource.Gold)>120&&n.Amount(Resource.Steel)>12&&n.Amount(Resource.Fuel)>26=>"interstellar-mission",
                    _=>ChooseLocalWork(n,b)
                };
                if(key!=null)OrderWorks(id,b,Works.First(o=>o.Study==key));
            }
            if(d.Components>0&&Connected(b)&&OnDuty(b)&&k.ComputeUntil<Day&&n.Research.Queue.Count>0)
            {
                d.Components--;k.ComputeUntil=Day+6;
            }
            if(d.Kits>0&&b.Kind==BuildingKind.RoboticsWorks&&Connected(b)&&OnDuty(b))
            {
                var target=sites.FirstOrDefault(s=>s.Factory is {Working:true,PoweredBy:>0}&&s.Kind!=BuildingKind.PowerStation&&s.Design!.AutomationUntil<=Day&&
                    s.Position.DistanceTo(b.Position)<GridRadius);
                if(target!=null){target.Design!.AutomationUntil=Day+16;d.Kits--;}
            }
            if(canAssign&&!staffed&&ChooseLocalWork(n,b) is {} orderId&&WorkCrew(b))
                OrderWorks(id,b,Works.Single(w=>w.Study==orderId));
            if(d.Order=="")continue;
            var order=Works.First(o=>o.Study==d.Order);
            if(!known.Contains(d.Order)){d.Block="Study "+Rules.Technologies[d.Order].Name+" to finish the inherited order";continue;}
            if(!WorkCrew(b)){d.Block="Assign a worker";continue;}
            if(ProgrammeProblem(n,b,d.Order,true) is string problem){d.Block=problem;continue;}
            if(order.Electricity&&!Connected(b)){d.Block="Connect a staffed power station or substation";continue;}
            if(order.Product is {} output&&output!=Resource.Gold&&FactoryFreeSpace(b,output)<order.Amount)
            {d.Block="Clear output space";continue;}
            d.Block="";d.LastActive=Day;
            if(++d.Steps<order.Days)continue;
            if(order.Product is {} product)
            {
                if(HasLocalInventories&&product!=Resource.Gold)
                {
                    b.Inventory??=new float[Nation.ResourceCount];
                    b.Inventory[(int)product]+=order.Amount;
                    n.Stock[(int)product]+=order.Amount;n.ProducedToday[(int)product]+=order.Amount;
                }
                else n.Store(product,order.Amount,product==Resource.Gold?float.PositiveInfinity:Storage(id,product));
            }
            ConcludeProgramme(n,b,d);
            CompleteProject(n,b,d);
            switch(d.Order)
            {
                case "assistive-care":d.SupportUntil=Day+16;break;
                case "diagnostic-imaging":d.ImagingUntil=Day+24;break;
                case "longevity-care":d.SupportUntil=Day+12;break;
                case "banking": k.CreditBalance=22;break;
                case "printing-press": k.PressUntil=Day+6;break;
                case "harvest-feasts": k.FestivalUntil=Day+4;break;
                case "assembly-lines":case "robotics": d.Kits++;break;
                case "semiconductors":d.Components++;break;
                case "satellites":k.RelayUntil=Day+24;break;
                case "orbital-survey":k.MappingUntil=Math.Max(k.MappingUntil,Day+18);break;
                case "orbital-construction": d.PlatformUntil=Day+24;break;
                case "orbital-solar": d.SolarUntil=Day+18;break;
                case "stellar-collectors": d.SolarUntil=Day+36;break;
                case "orbital-freight": d.CargoUntil=Day+12;d.CargoOwner=id;break;
                case "orbital-industry": d.CargoUntil=0;break;
                case "orbital-labs":k.LabUntil=Day+24;break;
                case "interstellar-mission":k.MissionStages=Math.Min(3,k.MissionStages+1);break;
            }
            if(b.Kind==BuildingKind.Spaceport)
            {
                Record(HistoricalEventKind.Technology,id,b.Id,order.Label,b.Position,"Launch completed");
                if(k.Chronicle.Count(e=>e.Id=="launch")>=24)
                    k.Chronicle.RemoveAt(k.Chronicle.FindIndex(e=>e.Id=="launch"));
                k.Chronicle.Add(new(){Day=Day,Id="launch",Site=b.Id,Era=k.Age,Source=order.Label});
                Sound?.Invoke(GameCue.Launch,b.Position,id);
                Tell(id,order.Label+" completed.");
            }
            d.Operations++;d.Steps=0;d.Order="";
        }
    }
}
