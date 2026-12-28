using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private string _wildMessage = "";

    private void ShowWildTab(VBoxContainer body,string tab,int nation,bool readOnly)
    {
        var plan = Sim.FoodPlan(nation);
        var roles = tab switch
        {
            "Fishing" => new[] { WildRole.Fish }, "Hunting" => [WildRole.Hunt,WildRole.Forage],
            _ => [WildRole.Hunt, WildRole.Forage, WildRole.Fish]
        };
        int observer = Spectating ? Sim.ObservationNation : nation;
        var seen = Sim.Food.Wildlife.Where(g => roles.Contains(g.Role) &&
            Sim.VisibilityAt(observer,g.Position) == Sight.Visible).ToList();
        var workers = Sim.State.Citizens.Values.Where(c => c.Nation == nation && c.Wild is { } job && roles.Contains(job.Role)).ToArray();
        void Line(string message, Color? tint = null) => NationText.Paragraph(body,message,14,tint);
        void Refresh(string message = "") { _wildMessage = message; ShowFood(tab); }
        void Pick(Node parent, IEnumerable<string> names, int index, Action<int> choose)
        {
            var choices = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Disabled = readOnly };
            foreach (var item in names) choices.AddItem(item);
            parent.AddChild(choices);
            choices.Select(Math.Max(0,index));
            choices.ItemSelected += i => { choose((int)i); Refresh(); };
        }
        var map = Ui.Row(body);
        foreach (string layer in tab switch
        {
            "Hunting" => new[] {"Hunting grounds", "Predator activity"},
            "Fishing" => ["Fishing productivity"], _ => ["Wildlife density","Protected wildlife areas"]
        }) Ui.Button(map,layer,()=>ShowFoodMap(layer));
        Line($"{seen.Count} visible groups   ·   {workers.Length} workers   ·   {plan.WildDelivered:0.0} wild goods delivered",Ui.Gold);
        if (!string.IsNullOrEmpty(_wildMessage)) Line(_wildMessage,Ui.Green);
        if (tab == "Hunting")
        {
            Line($"{Sim.WildEquipment(nation,WildRole.Hunt)}   ·   {plan.Hunts} kills   ·   {plan.Foraged} plants gathered   ·   {plan.WildLosses} retreats");
            Pick(Ui.Row(body),Enum.GetValues<HuntMode>().Select(v=>FoodCatalog.Label(v)),(int)plan.Hunting,i=>plan.Hunting=(HuntMode)i);
            Line("Large game needs two or three hunters. Select a worker and click abandoned remains to recover the meat. Emergency hunting relaxes limits during shortages but respects each area's minimum.",Ui.Muted);
        }
        if (tab == "Fishing")
        {
            Line($"{Sim.WildEquipment(nation,WildRole.Fish)}   ·   {plan.Landings} landings   ·   {workers.Count(c=>c.Wild?.Boat != null)} boats out");
            Pick(Ui.Row(body),Enum.GetValues<FishMode>().Select(v=>FoodCatalog.Label(v)),(int)plan.Fishing,i=>plan.Fishing=(FishMode)i);
            Line("Choose waters near a walkable beach. Crews use boats when available. Spring closure protects spawning grounds. Aquaculture uses one animal feed per catch from Age III.",Ui.Muted);
            Line($"Aquaculture   ·   {plan.FishFeed} feed used   ·   {plan.FishStocked} fish and {plan.ShellfishStocked} shellfish stocked   ·   two adults kept for breeding.");
        }
        if (tab != "Wildlife" && !readOnly)
        {
            Line("Keep sets the minimum stock per group. Quota limits daily kills, plants or fish. Zero allows unlimited harvest. Where grounds overlap, each area's restrictions apply.",Ui.Muted);
            if (!plan.Automation) Line("Food automation is off. Assign selected workers or turn on automation to staff these grounds.",Ui.Red);
            var actions = Ui.Row(body);
            foreach (var role in roles)
            {
                bool enabled = role == WildRole.Hunt ? plan.Hunt : role == WildRole.Fish ? plan.Fish : plan.Forage;
                Ui.Button(actions,$"Auto {role} · {(enabled?"On":"Off")}",()=>
                {
                    if (role == WildRole.Hunt) plan.Hunt = !enabled;
                    else if (role == WildRole.Fish) plan.Fish = !enabled;
                    else plan.Forage = !enabled;
                    Refresh();
                });
                Ui.Button(actions,$"Mark {role}",()=>DrawFoodArea($"{role} grounds",(a,b) =>
                { Sim.SetWildZone(nation,role,a,b); Refresh("Grounds marked."); }));
            }
        }
        foreach (var zone in plan.Grounds.Where(z=>roles.Contains(z.Role)))
        {
            var groups = seen.Where(g=>g.Role==zone.Role && zone.Contains(g.Position)).ToList();
            var team = workers.Where(c=>c.Wild?.Zone==zone.Id).ToList();
            int floor = zone.Minimum;
            float sustainable = groups.Sum(g=>Math.Max(0,Math.Min(g.Count-floor,g.Count*(g.Plant!=null?.24f:g.Traits.Reproduction))));
            float travel = team.Count == 0 ? 0 : team.Average(c=>c.Position.DistanceTo((zone.Low + zone.High)*.5f));
            Line($"{zone.Role} #{zone.Id}   ·   {team.Count}/{zone.Workers} workers   ·   {groups.Sum(g=>g.Count)} visible   ·   {zone.Today} taken today",Ui.Gold);
            Line($"Estimated recovery {sustainable:0.0}/day   ·   workers {travel:0} m from centre   ·   {groups.Count(g=>g.Traits.Dangerous)} dangerous herds");
            if (Simulation.GroundFacility(zone) is string facility)
            {
                var gear = Ui.Row(body);
                Ui.Text(gear,facility,15,Ui.Gold);
                if (zone.BuildSeconds>0) Ui.Text(gear,$"Fitting out · {zone.BuildSeconds:0.#} s of crew work left",14);
                else if (!readOnly && Simulation.GroundFacility(zone,1) is string next)
                    Ui.Button(gear,$"Upgrade to {next} · {8+zone.Rank*4} wood",()=>
                        Refresh(Sim.EquipGround(nation,zone) ?? "Assigned workers will fit the upgrade at the grounds."));
            }
            if (readOnly) continue;
            var row = Ui.Row(body);
            Ui.Button(row,"Assign selected",()=>Refresh($"{Sim.AssignWildZone(nation,zone,Workers)} selected workers assigned."));
            Ui.Button(row,zone.Protected ? "Unprotect" : "Protect",()=>{ zone.Protected=!zone.Protected; Refresh(); });
            Ui.Button(row,zone.Suspended ? "Resume" : "Suspend",()=>{ zone.Suspended=!zone.Suspended; Refresh(); });
            Ui.Button(row,"Resize",()=>DrawFoodArea($"Resize {zone.Role} grounds",(a,b)=>{ Sim.SetWildZone(nation,zone.Role,a,b,zone); Refresh(); }));
            Ui.Button(row,"Delete",()=>{ plan.Grounds.Remove(zone); Refresh(); });
            var options = Ui.Row(body);
            void Amount(string title, int value, int min, int max, Action<int> change)
            {
                Ui.Text(options,title,13,Ui.Muted);
                var number = new SpinBox { MinValue=min, MaxValue=max, Value=value, Step=1, CustomMinimumSize=new(78,0) };
                number.ValueChanged += x=>change((int)x);
                options.AddChild(number);
            }
            Amount("Workers",zone.Workers,1,20,v=>zone.Workers=v);
            Amount("Keep",floor,0,150,v=>zone.Minimum=v);
            Amount("Quota",zone.Quota,0,250,v=>zone.Quota=v);
            Amount("Range",zone.Distance,10,180,v=>zone.Distance=v);
            var filters = Ui.Row(body);
            if (zone.Role != WildRole.Forage)
            {
                var types = Wildlife.Species.Where(p=>p.Value.Aquatic == (zone.Role==WildRole.Fish)).Select(p=>p.Key).ToList();
                Pick(filters,new[]{"All species"}.Concat(types.Select(t=>FoodCatalog.Label(t))),zone.Only==null?0:types.IndexOf(zone.Only.Value)+1,
                    i=>zone.Only=i==0?null:types[i-1]);
                if (zone.Role==WildRole.Hunt)
                    Ui.Button(filters,zone.Dangerous?"Allow dangerous prey":"Safe prey only",()=>{zone.Dangerous=!zone.Dangerous;Refresh();});
            }
            var products = groups.Select(g=>g.Plant??g.Traits.Yield).Distinct().ToList();
            Pick(filters,new[]{"Any yield"}.Concat(products.Select(t=>FoodCatalog.Get(t).Name)),zone.Prefer==null?0:products.IndexOf(zone.Prefer.Value)+1,
                i=>zone.Prefer=i==0?null:products[i-1]);
            if (zone.Role==WildRole.Forage)
                Ui.Button(filters,"Replant · 1 seed",()=>Refresh(Sim.ReplantWild(nation,zone) ?? "One patch replanted."));
        }
        Ui.Text(body,"Known populations",17,Ui.Gold);
        foreach (var entry in seen.GroupBy(g=>g.Name).OrderByDescending(e=>e.Sum(g=>g.Count)))
        {
            var g = entry.First();
            string yield = FoodCatalog.Get(g.Plant??g.Traits.Yield).Name;
            Line($"{FoodCatalog.Label(g.Name)}   ·   {entry.Sum(a=>a.Count)} ({entry.Sum(a=>a.Change):+0;-0;0})   ·   {yield}   ·   {g.Region}{(g.Traits.Dangerous?"   ·   dangerous":"")}");
            if (g.Plant==null && entry.Any(a=>a.Count==0))
                Line($"{entry.Count(a=>a.Count==0)} depleted populations. " + (Sim.FoodRules.PermanentExtinction ?
                    "Permanent extinction is enabled." : Sim.FoodRules.Recolonise ?
                    "Nearby wildlife can recolonise after six days." : "Wildlife returns at dawn."),Ui.Muted);
        }
    }
}
