using Godot;
using Sovereign.Core;
namespace Sovereign.View;
public sealed partial class Game
{
    internal void ShowDesign(Building b,string? message=null)
    {
        if(Spectating||b.Nation!=0||b.Design is not {} design)return;
        var k=Sim.Studies(0);
        var panel=CampaignPanel(Sim.DesignName(b)+"   /   Site "+b.Id,420,299);
        var scroller=new ScrollContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        panel.AddChild(scroller);
        var body=Ui.Column(scroller,9);body.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        void P(string text,Color? colour=null)=>NationText.Paragraph(body,text,15,colour);
        if(message!=null)P(message,Ui.Gold);
        if(design.Frame>0)P($"Reinforcement grade {design.Frame}   ·   +{6*design.Frame}% base integrity");
        if(design.Pavement>0)P($"Road surface grade {design.Pavement}   ·   +{8*design.Pavement}% base travel speed");
        if(design.Exhibit!="")P($"{AgeBook.Current.ById[design.Exhibit].Name}   ·   {design.Subject} (#{design.Patron})",Ui.Gold);
        if(design.Habitat)P($"Harbour habitat   ·   {Sim.Residents(b.Id)}/4 beds   ·   {Math.Max(0,design.HabitatUntil-Sim.Day)} days of supplies. {design.Block}");
        if(design.Permits>0||design.ReservedBy>0)
        {
            P($"Charters   ·   {design.Permits}/2 permits   ·   {Math.Max(0,design.ListedUntil-Sim.Day)} listed days");
            if(design.ReservedBy>0&&Sim.Studies(design.ReservedBy-1).Booked is {} slot)
                P($"Reserved by {Sim.State.Nations[slot.Customer].Name}   ·   {slot.Shifts}/3 inspected shifts. Maintain staff, platform and power until departure.");
        }
        if(design.Shield>0)P($"Shield   ·   {design.Shield}/12 charges   ·   one interception every two seconds within 20 m on power");
        void Active(string label,int end)
        {
            if(end>Sim.Day)P($"{label}   ·   {end-Sim.Day} days left",Ui.Green);
        }
        if(design.IndexedBins)P("Indexed bins   ·   +40 storage per material");
        Active("Local equipment or service",design.ToolUntil);
        Active("Local drive",design.DriveUntil);
        Active("Midwife visits",design.MidwifeUntil);
        if(b.Kind is BuildingKind.HuntingCamp or BuildingKind.IronMine or BuildingKind.Quarry)
            P($"Current site yield   ·   {Sim.ExtractionFactor(b):P0}");
        if(b.Kind==BuildingKind.House&&Sim.State.Nations[b.Nation].Research.Completed.Contains("intelligent-buildings")&&design.Installed>=11)
            P("Smart meter   ·   two residential loads share a station circuit");
        if(b.Kind==BuildingKind.Farm&&Sim.State.Nations[b.Nation].Research.Completed.Contains("seasonal-calendar"))
        {
            if(Sim.State.World.Seasons)
            {
                var next=(Season)(((int)Sim.CurrentSeason+1)%4);
                P($"{Sim.CurrentSeason}   ·   Current growth {Sim.LocalGrowth(b):P0}   ·   {next} in {Sim.DaysToNextSeason} days");
                P($"Next sowing window   ·   {Sim.SeasonalGrowth(b.Position,next):P0} base growth before upgrades and weather events.");
            }
            else P("Seasons off   ·   constant planting calendar");
        }
        Active("Heat",design.WarmUntil);Active("News",design.NewsUntil);Active("Water",design.WaterUntil);
        Active("Emergency shelter",design.ShelterUntil);Active("Orchard",design.OrchardUntil);
        Active(Sim.Connected(b)?"Indoor beds":"Indoor beds offline",design.IndoorUntil);
        Active("Observation service",design.SignalUntil);Active("Restoration",design.RestorationUntil);
        if(b.Kind==BuildingKind.Spaceport)Active("Early warning",k.WarningUntil);
        P($"Built in the {AgeBook.Name(design.Built)} Age   ·   {Art.ThemeName(b.Architecture ?? Sim.State.Nations[b.Nation].Profile!.Architecture)}   ·   Grade {b.Level}");
        P($"{AgeBook.Name(design.Installed)} → {AgeBook.Name(k.Age)}   /   {Sim.DesignName(b.Kind,k.Age)}",Ui.Paper);
        if(b.Kind==BuildingKind.TownHall&&b.Complete&&k.Age==1)
        {
            P($"Emergency foraging   ·   {3-k.ReliefDays} shifts left. Trade a day of teaching for up to five food and ten wood when stores are low.");
            if(k.ReliefSeat==b.Id)
            {
                P($"Gathering   ·   {k.ReliefSeconds}/{Sim.Rules.SecondsPerDay} s of attendance. Keep a worker at the Hearth.");
                MenuButton(body,"Stop foraging",()=>{k.ReliefSeat=0;k.ReliefSeconds=0;ShowDesign(b);});
            }
            else if(k.ReliefDays<3)
                MenuButton(body,"Send the Hearth teacher foraging",()=>ShowDesign(b,Sim.StartForaging(0,b.Id)));
        }
        if(b.Complete)SurfaceOrders(body,b);
        if(b.Complete&&Sim.Line(b) is {Product:not null} line)
        {
            P($"Current batch   ·   {Ui.Cost(line.Inputs)} → {line.Output} {line.Product}");
            string status=Sim.FactoryStatus(b);
            if(status.Length>0)P(status);
            else if(Sim.PowerSource(b) is >0 and var generator)P($"Running on power from site {generator}.");
            else if(b.Factory?.Working==true)P("Running without grid power.");
            else P("Line idle. Check the power supply and restart production.");
            P($"Handling equipment   ·   {Math.Max(0,design.AutomationUntil-Sim.Day)} days   ·   Training {Math.Max(0,design.TrainedUntil-Sim.Day)} days");
            P("Staff a powered Robotics Works nearby to install equipment. Train the crew there while the line has power for an extra 12% output speed.");
            if(design.SetupUntil>Sim.Day)P($"Changing line until day {design.SetupUntil}.");
            else if(Sim.Line(b,true) is {} other&&other!=line)
            {
                var tech=Sim.State.Nations[0].Research.Completed;
                P($"Alternative   ·   {Ui.Cost(other.Inputs)} → {other.Output} {other.Product}   ·   {other.Work} work");
                P($"Changeover   ·   {(tech.Contains("standard-parts")?"1 day":"2 days")}   ·   {(tech.Contains("adaptive-fabrication")?.5f:1)} tools   ·   keep {(tech.Contains("simulation-labs")?75:0)}% of partial work");
                MenuButton(body,"Change production line",()=>ShowDesign(b,Sim.Retool(0,b.Id)));
            }
        }
        if(b.Kind==BuildingKind.Airfield&&b.Complete)FlightOrders(body,b.Id,s=>ShowDesign(b,s));
        if(b.Complete&&b.Kind is BuildingKind.PowerStation or BuildingKind.Spaceport or BuildingKind.Substation)
        {
            var loads=Sim.GridArea(b).ToArray();
            P($"District network   ·   {Sim.GridReach(b)} m   ·   {loads.Count(s=>s.Design!.FedBy==b.Id)}/{Sim.ServiceCapacity(b)} feeds used");
            P($"{loads.Length} customers   ·   {loads.Count(s=>!Sim.Connected(s))} offline   ·   {design.Charge} emergency shifts");
            if(b.Kind==BuildingKind.PowerStation)
            {
                P("Staff the plant and supply fuel. Advanced generation also needs ¼ tool per active shift.");
                if(Sim.State.Nations[0].Research.Completed.Contains("atomic-power"))
                    MenuButton(body,design.Conventional?"Resume advanced generation":"Switch to conventional generation",()=>{design.Conventional=!design.Conventional;ShowDesign(b);});
            }
        }
        if(Sim.GridLoad(b))
        {
            var known=Sim.State.Nations[0].Research.Completed;
            P(Sim.Connected(b)?design.FedBy>0?$"Power from site {design.FedBy}":"Local reserve power":"Offline. Staff a fuelled power plant within 32 m or connect a substation.");
            if(known.Contains("smart-grid"))
                MenuButton(body,design.Priority?"Remove power priority":"Give power priority",()=>{design.Priority=!design.Priority;ShowDesign(b);});
            if(design.CellInstalled)P($"Emergency cell   ·   {design.Charge}/1 day stored");
            else if(b.Kind!=BuildingKind.Substation&&known.Contains("distributed-storage"))
                MenuButton(body,"Fit emergency cell · 2 iron and 1 tool",()=>ShowDesign(b,Sim.InstallCell(0,b)??"Cell fitted. Connect to charge."));
        }
        if(design.Exhibition)P("Exhibition ready. Dispatch a freight worker from this town to another town for five loyalty at each end.");
        if(design.PreparedFood>0)P($"{design.PreparedFood:0.#} field rations available to nearby soldiers");
        if(design.ServiceUntil>Sim.Day)P($"Extra service active through day {design.ServiceUntil-1}");
        if(b.Kind==BuildingKind.HuntingCamp)P($"Local game {design.Wildlife:P0}   ·   recovers while rested");
        if(b.Kind==BuildingKind.House)P($"Health pressure {design.Pressure:0.0}/5   ·   a staffed clinic treats nearby homes");
        if(b.Kind is BuildingKind.Clinic or BuildingKind.Hospital)
            P($"Last care shift   ·   {design.Patients} cases   ·   {design.Block}\nSupport {Math.Max(0,design.SupportUntil-Sim.Day)} days   ·   Scanners {Math.Max(0,design.ImagingUntil-Sim.Day)} days");
        if(b.Kind==BuildingKind.Bank)P($"Outstanding public debt {k.CreditBalance:0.##} gold   ·   repayment 1 per day");
        if(b.Kind==BuildingKind.Bank)
            foreach(var sale in Sim.State.Treaties.Values.Where(t=>t.Proposer==0&&Simulation.IsSupplyTreaty(t.Kind)&&t.Ended==null&&t.Expires>Sim.Day&&t.NetPrice>0))
            {
                P($"{sale.Kind} from {Sim.State.Nations[sale.Receiver].Name}   ·   {sale.AdvancePayment:0.##} held   ·   {sale.BalanceDue:0.##} due");
                if(sale.AdvancePayment==0&&(Sim.State.Nations[0].Research.Completed.Contains("supplier-credit")||
                    Sim.State.Nations[0].Research.Completed.Contains("bonded-cargo")))
                    MenuButton(body,$"Reserve {Math.Min(6,sale.NetPrice):0.##} gold for next delivery",()=>ShowDesign(b,Sim.SecurePurchase(0,sale.Id)??$"Held for delivery. Refunded if the contract fails or after {Sim.DepositTerm(0)} days."));
            }
        if(b.Kind==BuildingKind.Bank&&Sim.State.Nations[0].Research.Completed.Contains("insurance"))
        {
            if(Sim.HasLocalInventories)
            {
                P($"Mutual fund {k.Premiums:0.##} gold   ·   {k.Policies} policies   ·   {k.Claims} losses paid {k.ClaimsPaid:0.##} gold");
                P("A staffed bank collects 1 gold for each new road load of at least two units. Requires 10 gold. Stops at 24 in reserve. Pays up to six gold from reserves if the carrier dies in transit.");
                MenuButton(body,k.CoverFreight?"Stop new policies":"Insure road shipments",()=>{k.CoverFreight=!k.CoverFreight;ShowDesign(b);});
            }
            else P("Freight insurance applies to physical road shipments with local inventories.");
        }
        if(b.Kind==BuildingKind.VehiclePlant)P($"{design.Kits} chassis. Freight workers authorised to hire carts can use a chassis for 12 journeys, or 16 with Motor industry. Requires Automobiles or Motor logistics, one fuel and two gold per pickup.");
        if(b.Kind==BuildingKind.RoboticsWorks)P($"{design.Kits} kits. Staffed and powered works install one kit at a nearby running factory for 16 days of assisted production.");
        if(b.Kind==BuildingKind.ComputingCentre)P($"{design.Components} batches. When staffed and powered each gives +20% study for six days.");
        if(b.Kind==BuildingKind.Spaceport)
        {
            P($"Platform {Math.Max(0,design.PlatformUntil-Sim.Day)} days   ·   Solar {Math.Max(0,design.SolarUntil-Sim.Day)} days   ·   {((design.CargoUntil>0)?"1":"0")}/1 pod");
            if(design.CargoUntil>0&&design.CargoOwner==b.Nation)
            {
                P($"Four iron · {Math.Max(0,design.CargoUntil-Sim.Day)} days left to refine. Automatic return needs space and staff.");
                MenuButton(body,"Recover unprocessed pod",()=>ShowDesign(b,Sim.RecoverPod(0,b)??"Four iron recovered."));
            }
            P($"Orbital operations   ·   days remaining\nRelay {Math.Max(0,k.RelayUntil-Sim.Day)}   ·   Survey {Math.Max(0,k.MappingUntil-Sim.Day)}   ·   Lab {Math.Max(0,k.LabUntil-Sim.Day)}   ·   Mission {k.MissionStages}/3");
        }
        if(b.Kind>=BuildingKind.Forge||b.Kind==BuildingKind.PowerStation||design.Order!="")
            P($"District power {(Sim.Connected(b)?"connected":"off")}   ·   Shifts completed {design.Operations}   ·   {design.Block}");
        if(design.Order!="")
        {
            var job=Simulation.Works.First(o=>o.Study==design.Order);
            P($"{job.Label}   ·   {design.Steps}/{job.Days} shifts complete",Ui.Gold);
            if(design.Subscribers.Length>0)
                P($"{design.Subscribers.Length} local investors have one gold each at risk. Completion pays 1.5 each. Cancellation refunds their principal.");
            MenuButton(body,design.Paused?"Resume":"Pause",()=>{design.Paused=!design.Paused;ShowDesign(b);});
            MenuButton(body,$"Cancel order   ·   recover {1-design.Steps/(float)job.Days:P0} of inputs",
                ()=>ShowDesign(b,Sim.CancelWorks(0,b.Id)?"Unspent inputs returned.":"This order has already closed."));
        }
        else if(b.Complete)
        {
            var jobs=Simulation.Works.Where(o=>o.Site==b.Kind&&Sim.Eligible(0,AgeBook.Current.ById[o.Study])).ToArray();
            var learned=Sim.State.Nations[0].Research.Completed;
            foreach(var job in jobs.Where(o=>learned.Contains(o.Study)))
            {
                var block=Sim.WorksProblem(0,b,job);
                var needs=job.Electricity?"   ·   district power":"";
                if(Sim.Rules.Buildings[b.Kind].Jobs==0)needs+=b.Kind==BuildingKind.Gate?"   ·   guard nearby":"   ·   worker nearby";
                P($"{Ui.Cost(job.Price)}   ·   {job.Days} {(job.Days==1?"day":"days")}{needs}"+(block==null?"":"   ·   "+block));
                MenuButton(body,job.Label,()=>ShowDesign(b,Sim.OrderWorks(0,b,job))).Disabled=block!=null;
            }
            var future=jobs.Where(o=>!learned.Contains(o.Study)&&AgeBook.Current.ById[o.Study].Age<=Sim.State.World.Ages!.Ceiling).ToArray();
            if(future.Length>0)
            {
                var fold=Ui.Column(body,5);
                var futureList=Ui.Column(body,4);futureList.Visible=false;
                MenuButton(fold,$"Future site orders ({future.Length})",()=>futureList.Visible=!futureList.Visible);
                foreach(var job in future)
                    NationText.Paragraph(futureList,AgeBook.Current.ById[job.Study].Name+"   /   "+job.Label,14,Ui.Muted);
            }
        }
        const ImprovementKind kind=ImprovementKind.Renovate;
        if(b.Improvement is {Kind:kind} project)
        {
            P($"Renovation {project.Progress:P0}   ·   {Sim.Builders(b)} builders");
            MenuButton(body,"Cancel and return unused materials",()=>{Sim.Cancel(0,b.Id);ShowDesign(b);});
        }
        else if(k.Age>design.Installed)
        {
            string beds=b.Kind==BuildingKind.House?$"   ·   +{Simulation.DesignBeds(k.Age)-Simulation.DesignBeds(design.Installed)} beds":"";
            P($"{Ui.Cost(Sim.ProjectCost(b,kind))}   ·   {6+k.Age} s construction{beds}");
            P("Retains footprint, access, occupants, grade and service. Assign builders as for a repair.");
            var problem=Sim.ImprovementProblem(0,b,kind);
            if(problem!=null)P(problem,Ui.Red);
            MenuButton(body,"Renovate this site",()=>ShowDesign(b,Sim.StartImprovement(0,b.Id,kind)),true).Disabled=problem!=null;
        }
        var row=Ui.Row(body);
        MenuButton(row,design.Protected?"Remove protection":"Preserve landmark",()=>{design.Protected=!design.Protected;ShowDesign(b);});
        MenuButton(row,k.PreserveDesigns?"New buildings use oldest design":"New buildings use latest design",()=>{k.PreserveDesigns=!k.PreserveDesigns;ShowDesign(b);});
        P("District orders fund up to three renovations. They require six days of food, 55 gold, 45 wood and 36 stone before each order.");
        var district=Ui.Row(body);
        foreach(bool matching in new[]{false,true})
            MenuButton(district,matching?"Same family":"Renovate district",()=>ShowDesign(b,$"{Sim.RenewDistrict(0,b,matching)} projects ordered."));
        MenuButton(body,k.Renew?"Stop automatic renovations":"Allow automatic full-home renovations",()=>{k.Renew=!k.Renew;ShowDesign(b);});
        MenuButton(panel,"Return to map",CloseOverlay);
    }
}
