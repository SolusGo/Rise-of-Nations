using Godot;
using Resource = Sovereign.Core.Resource;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void SurfaceOrders(Node parent,Building site)
    {
        var n=Sim.State.Nations[0];
        var options=Simulation.Shuttles.Where(s=>s.Source==site.Kind&&n.Research.Completed.Contains(s.Key)&&
            (Sim.HasLocalInventories||s.Passenger||s.Source==BuildingKind.Farm||s.Key=="reed-boats")).ToArray();
        if(Sim.HasLocalInventories&&site.Kind is BuildingKind.Warehouse or BuildingKind.Dock or BuildingKind.Farmhouse)
        {
            if(n.Research.Completed.Contains("warehouse-inventory"))
                NationText.Paragraph(parent,$"Food free for dispatch   ·   {Sim.FactoryStock(site,Resource.Food):0.#}  /  {Sim.LocalStock(site,Resource.Food):0.#} stored",14,Ui.Muted);
            foreach(var allocation in Sim.InventoryReservations(site))
                NationText.Paragraph(parent,allocation,14,Ui.Gold);
            if(n.Research.Completed.Contains("data-science"))
            {
                float draw=Sim.ExpectedDraw(site);
                NationText.Paragraph(parent,draw>0?$"Recent withdrawals   ·   {draw:0.#} meals/day   ·   {Sim.FactoryStock(site,Resource.Food)/draw:0.#} days in store":"No recent withdrawals or fewer than two daily reports.",14,Ui.Muted);
            }
        }
        if(site.Kind is BuildingKind.CivicOffice or BuildingKind.FreightStation&&site.Design is {} wire)
        {
            if(wire.SignalUntil>Sim.Day)NationText.Paragraph(parent,$"Telegraph active until day {wire.SignalUntil}. Staff both sites within 46 m for freight reports.",14,Ui.Muted);
            if(wire.DispatchOwner==site.Nation+1&&wire.DispatchDay>0)
                NationText.Paragraph(parent,$"Last telegram · Day {wire.DispatchDay} · {wire.DispatchText}",15,Ui.Gold);
        }
        if(options.Length==0)return;
        void Say(string text)=>NationText.Paragraph(parent,text,14,Ui.Muted);
        var d=site.Design!;
        Ui.Text(parent,"Local departures",16,Ui.Gold);
        if(options.Any(s=>!s.Passenger&&s.Key!="sledges"))
        {
            Say(site.Kind==BuildingKind.TownHall?"Automatic fishing hires a crew every two days when space and funds allow.":"Automatic food runs keep at least 12 meals at stores and send surplus to short depots. Harvesters collect six crops at a time.");
            if(site.Kind!=BuildingKind.TownHall)
            {
                if(n.Research.Completed.Contains("predictive-orders"))Say("Forecasts aim for three days of recent withdrawals, bounded to 6–30 food. Inbound cargo counts toward the target.");
                if(n.Research.Completed.Contains("smart-dispatch"))Say("Destinations with the greatest shortfall come first.");
                if(n.Research.Completed.Contains("machine-intelligence"))Say("An attended, powered Computing Centre can supervise two approved runs per day.");
                if(site.Kind==BuildingKind.Dock&&n.Research.Completed.Contains("intermodal-ports"))Say("Connect to a staffed freight station within 24 m. Match the train’s cargo, keep the line open and supply locomotive fuel at both ends.");
            }
            MenuButton(parent,d.Dispatch?"Stop automatic food runs":"Allow automatic food runs",()=>{d.Dispatch=!d.Dispatch;ShowDesign(site);});
        }
        if(Sim.Studies(0).Trips.FirstOrDefault(t=>t.From==site.Id) is {} trip)
        {
            string status=trip.Service=="reed-boats"?(trip.Stranded?"Waiting to land":trip.Load==0?"Sailing to the shoal":"Returning to shore"):trip.Stranded?"Waiting for a route to storage":trip.Returning?"Recovering cargo":trip.Loading>0?"Loading":"In transit";
            Say($"{status}  ·  site {trip.To}  ·  "+(trip.Load>0?$"{trip.Load:0.#} {trip.Material}":$"{trip.Riders.Length} passengers"));
            return;
        }
        if(d.DepartAfter>Sim.Day){Say($"Next departure on day {d.DepartAfter}.");return;}
        foreach(var service in options)
        {
            string name=AgeBook.Current.ById[service.Key].Name;
            string fee=$"{service.Gold} gold"+(service.Fuel>0?$" and {service.Fuel} fuel":"");
            if(service.Key=="reed-boats")
            {
                Say("Shore only  ·  1 gold for 5 food  ·  Every other day");
                MenuButton(parent,"Launch reed boat",()=>ShowDesign(site,Sim.SendSurface(0,site.Id,site.Id,service.Key)??"Fishing party preparing."));
                continue;
            }
            if(service.Key=="freight-brokers")Say("Build a road from this station to the receiving warehouse. Enable food runs here for automatic onward deliveries.");
            if(service.Key=="message-runners")Say("Send one idle worker to deliver local news and extend watch for 3 days, or 6 with Seals. Postal roads speed the runner.");
            Say($"{name}  ·  {service.Capacity} {(service.Passenger?"seats":"units")}  ·  {fee}  ·  {(service.Road?"road":service.Key=="message-runners"?"footpath":"24 m reach")}"+(service.Powered?"  ·  power":""));
            var to=Sim.State.Buildings.Values.Where(b=>b.Id!=site.Id&&b.Kind==service.Target&&b.Nation==0&&b.Health>0&&b.Complete)
                .OrderBy(b=>b.Position.DistanceTo(site.Position)).ThenBy(b=>b.Id).ToArray();
            if(to.Length==0){Say("Build another "+Sim.Rules.Buildings[service.Target].Name+" to receive this service.");continue;}
            if(service.Passenger)
            {
                var names=Sim.GroundPassengers(site,service.Capacity).Select(c=>c.PersonalName).ToArray();
                if(names.Length==0){Say("Bring idle workers within 10 m.");continue;}
                Say(string.Join(", ",names));
            }
            var row=Ui.Row(parent,5);
            var stop=new OptionButton();row.AddChild(stop);
            foreach(var b in to)
            {
                bool report=site.Kind==BuildingKind.Dock&&n.Research.Completed.Contains("port-networks");
                stop.AddItem($"Site {b.Id}  ·  {site.Position.DistanceTo(b.Position):0} m"+
                    (report?$"  ·  {(b.Design!.Paused?"closed":Sim.OnDuty(b)?"staffed":"unattended")}  ·  {Sim.FactoryFreeSpace(b,Resource.Food):0} free food slots":""));
            }
            OptionButton? goods=null;
            if(!service.Passenger&&service.Source is BuildingKind.Warehouse or BuildingKind.Dock)
            {
                goods=new OptionButton();row.AddChild(goods);
                foreach(var r in Enum.GetValues<Resource>())if(r!=Resource.Gold)goods.AddItem(r.ToString(),(int)r);
            }
            MenuButton(row,"Depart",()=>ShowDesign(site,Sim.SendSurface(0,site.Id,to[stop.Selected].Id,service.Key,
                goods!=null?(Resource)goods.GetSelectedId():service.Key=="sledges"?Resource.Stone:Resource.Food)??"Loading for two seconds."));
        }
    }
}

internal sealed partial class WorldView
{
    private readonly Dictionary<SurfaceTrip,Node3D> _traffic=[];
    private readonly HashSet<SurfaceTrip> _running=[];
    private static void DrawEarlyService(Node3D body,string service,Color paint)
    {
        var wood=new Color("ad7842");
        if(service=="message-runners")
        {
            Art.Box(body,new(.39f,.68f,.34f),new(0,.79f,0),paint);
            Art.Box(body,new(.32f,.33f,.3f),new(0,1.28f,0),new("bc8657"));
            Art.Box(body,new(.16f,.35f,.37f),new(.24f,.64f,0),wood);
            foreach(int side in new[]{-1,1})Art.Box(body,new(.15f,.5f,.18f),new(side*.1f,.25f,side*.19f),wood);
            return;
        }
        bool boat=service=="reed-boats";
        var straw=new Color("ddba71");
        foreach(int side in new[]{-1,1})
        {
            Art.Box(body,new(.19f,boat?.39f:.14f,2.3f),new(.42f*side,.13f,0),boat?straw:wood);
            if(boat)Art.Box(body,new(.19f,.43f,.8f),new(.23f*side,.18f,1.42f),straw,-side*.55f);
        }
        Art.Box(body,new(.89f,.17f,1.9f),new(0,.18f,0),wood);
        if(boat)
        {
            Art.Box(body,new(.06f,1.45f,.06f),new(0,.88f,0),wood);
            Art.Box(body,new(.87f,.85f,.05f),new(0,1.12f,0),paint);
            Art.Box(body,new(.87f,.1f,.06f),new(0,1.54f,0),straw);
        }
        else for(int i=-1;i<=1;i++)Art.Box(body,new(.75f,.46f,.51f),new(0,.46f,i*.57f),new("858486"),.12f*i);
    }
    private void RenderSurface()
    {
        _running.Clear();
        foreach(var nation in _sim.State.Nations)
        foreach(var t in _sim.Studies(nation.Id).Trips)
        {
            if(nation.Id!=_sim.ObservationNation&&_sim.VisibilityAt(_sim.ObservationNation,t.Position)!=Sight.Visible)continue;
            _running.Add(t);
            if(!_traffic.TryGetValue(t,out var body))
            {
                _traffic[t]=body=new Node3D();_root.AddChild(body);
                var paint=Nations.Color(nation.Id);var iron=new Color("303a41");
                if(t.Service is "reed-boats" or "sledges" or "message-runners")
                    DrawEarlyService(body,t.Service,paint);
                else
                {
                    bool tram=t.Service=="electric-transit",passengers=t.Riders.Length!=0;
                    float length=tram?3.1f:1.8f;
                    Art.Box(body,new(1,.24f,length),new(0,.28f,0),paint);
                    Art.Box(body,new(.86f,.61f,length-.2f),new(0,.65f,0),passengers?new("ead4a2"):new("ab7444"));
                    Art.Box(body,new(1,.09f,length),new(0,1,0),paint);
                    foreach(int side in new[]{-1,1})
                    {
                        for(int j=-1;j<=1;j++)
                        {
                            float z=j*length*.31f;
                            Art.Box(body,new(.11f,.34f,.34f),new(side*.48f,.17f,z),iron);
                            if(passengers||j==1)Art.Box(body,new(.05f,.32f,.38f),new(side*.44f,.72f,z),new("384f60"));
                        }
                        if(t.Service=="autonomous-farms")Art.Box(body,new(1.2f,.18f,.28f),new(side*.58f,.31f,1.02f),new("ebba52"));
                    }
                    if(tram)Art.Box(body,new(.6f,.24f,.73f),new(0,1.12f,0),iron);
                }
            }
            body.Position=t.Service=="reed-boats"?new(t.Position.X,.15f,t.Position.Y):Land.Ground(t.Position,.04f);body.Rotation=new(0,t.Heading,0);
        }
        if(_traffic.Count==_running.Count)return;
        foreach(var t in _traffic.Keys.Where(t=>!_running.Contains(t)).ToArray()){_traffic[t].QueueFree();_traffic.Remove(t);}
    }
}
