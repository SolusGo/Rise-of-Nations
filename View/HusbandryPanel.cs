using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private int _holding;
    private string _farmNotice = "";

    private void ShowHusbandryTab(VBoxContainer body,string tab,int nation,bool readOnly)
    {
        bool grazing = tab == "Livestock";
        var policy = Sim.FoodPlan(nation);
        var holdings = Sim.State.Buildings.Values.Where(b => b.Nation==nation && b.Health>0 && b.Complete &&
            (grazing ? Sim.Food.Herds.ContainsKey(b.Id) : Sim.Food.Fields.ContainsKey(b.Id))).ToArray();
        void Line(string text,Color? tint=null) => NationText.Paragraph(body,text,14,tint);
        void Refresh(string? note=null) { _farmNotice = note ?? ""; ShowFood(tab); }
        void Toggle(Node row,string title,bool on,Action<bool> change)
        {
            Ui.Button(row,$"{title} · {(on?"On":"Off")}",()=> {change(!on);Refresh();}).Disabled = readOnly;
        }
        void Choose(Node row,string[] names,int index,Action<int> select,bool locked=false)
        {
            var choices = new OptionButton { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill, Disabled=locked };
            foreach (string name in names) choices.AddItem(name);
            choices.Select(Math.Max(0,index));
            choices.ItemSelected += i => select((int)i);
            row.AddChild(choices);
        }
        var country = Sim.State.Nations[nation];
        int population = Sim.Population(nation);
        float reserve = Sim.FoodDays(nation,population);
        int days = ((int)Season.Winter-(int)Sim.CurrentSeason+4)%4;
        string season = Sim.State.World.Seasons ? $"{Sim.CurrentSeason}   ·   {Sim.DaysToNextSeason} d to next season" : "Year-round growing";
        Line($"{season}   ·   {reserve:0.0} days of food",Ui.Gold);
        if (Sim.State.World.Seasons)
        {
            int winter = days==0 ? Sim.DaysToNextSeason : 6;
            float need = population*Sim.Rules.Meal*winter;
            float fodder = Sim.Food.Herds.Values.Where(h=>h.Nation==nation).Sum(h=>h.FeedDue)*winter*(days==0?1:1.5f);
            Line($"Winter budget   ·   {need:0.#} portions at current population   ·   up to {fodder:0.#} livestock feed before grazing",
                need>country.Amount(Sovereign.Core.Resource.Food) ? Ui.Red : Ui.Muted);
        }
        if (!string.IsNullOrEmpty(_farmNotice)) Line(_farmNotice,Ui.Gold);
        if (!grazing)
        {
            int waiting = Sim.Food.Fields.Values.Count(p=>p.Nation==nation && p.Stage==CropStage.Harvest);
            float expected = Sim.Food.Fields.Values.Where(p=>p.Nation==nation && p.Stage is CropStage.Grow or CropStage.Ripen)
                .Sum(p=>CropRule.For(p.Crop).Yield*(.35f+.77f*p.Soil));
            Line($"{waiting} ripe fields   ·   ~{expected:0} units growing before weather and labour");
            var row = Ui.Row(body);
            Toggle(row,"Rotate",policy.Rotation,v=>policy.Rotation=v);
            Toggle(row,"Soil inputs",policy.AmendSoil,v=>policy.AmendSoil=v);
            var choices = CropRule.All;
            Choose(Ui.Row(body),new[]{"No national preference"}.Concat(choices.Select(r=>$"Prefer {r.Product.Name}")).ToArray(),
                Array.FindIndex(choices,r=>r.Kind==policy.PreferredCrop)+1,
                index=>{ policy.PreferredCrop=index==0?null:choices[index-1].Kind; Refresh(); },readOnly);
            if (!readOnly)
            {
                var use = new[]{LandUse.Crops,LandUse.Habitat,LandUse.Woodland,LandUse.Settlement};
                var selector = new OptionButton();
                foreach (var entry in use) selector.AddItem(entry.ToString());
                var line = Ui.Row(body);
                line.AddChild(selector);
                Ui.Button(line,"Reserve area",()=>{
                    var entry = use[selector.Selected];
                    DrawFoodArea(entry.ToString(),(a,b)=>Refresh(Sim.ReserveLand(nation,entry,a,b) ?? "Reservation recorded."));
                });
                foreach (var zone in Sim.Food.Reserves.Where(z=>z.Site==0 && z.Nation==nation))
                    Ui.Button(body,$"Release {zone.Use}   ·   {zone.Zone.Center.X:0}, {zone.Zone.Center.Y:0}",()=>{
                        Sim.Food.Reserves.Remove(zone);Refresh();
                    });
            }
        }
        else
        {
            var row = Ui.Row(body);
            Toggle(row,"Rotate",policy.RotateGrazing,v=>policy.RotateGrazing=v);
            Toggle(row,"Use feed",policy.WinterFeed,v=>policy.WinterFeed=v);
            foreach(var drive in Sim.Food.Drives.Where(d=>d.Seller==nation || d.Buyer==nation && !d.Returning))
            {
                string state=drive.StrandedSince>0 ? $"Stranded · reopen route by day {drive.StrandedSince+4}" :
                    drive.Returning ? "Returning" : drive.Price>0 ? $"{drive.Price:0} gold on arrival" : "In transit";
                Line($"{drive.Count} {drive.Species}   ·   #{drive.Origin} → #{drive.Target}   ·   {state}",Ui.Gold);
                var actions=Ui.Row(body);
                Ui.Button(actions,"Locate herd",()=>{CloseOverlay();Camera.Focus(drive.Position);});
                if (!readOnly && !drive.Returning)
                    Ui.Button(actions,"Cancel shipment",()=>Refresh(Sim.RecallStock(nation,drive.Origin)?"Herd recalled.":"Shipment already complete."));
            }
        }
        if (holdings.Length==0)
        {
            Line(grazing ? "Complete a pasture and assign herders after domestication. A pen can guide wild animals home or receive stock." :
                "Build a farm after cultivation. Workers sow, harvest and deliver produce to food stores.");
            return;
        }
        int selected = Math.Max(0,Array.FindIndex(holdings,b=>b.Id==_holding));
        var site = holdings[selected];
        int id = site.Id;
        var head = Ui.Row(body);
        Choose(head,holdings.Select(b=>grazing ? $"Pen #{b.Id}  ·  {Sim.Food.Herds[b.Id].Species}  ×{Sim.Food.Herds[b.Id].Count}" :
            $"Field #{b.Id}  ·  {Sim.Food.Fields[b.Id].Crop}  ·  {Sim.Food.Fields[b.Id].Stage}").ToArray(),selected,i=>{_holding=holdings[i].Id;Refresh();});
        Ui.Button(head,"Locate",()=>{CloseOverlay();Camera.Focus(site.Position);});
        Ui.Button(head,"Refresh",()=>Refresh());
        void Works(FarmWorks? active,int spent,params (FarmWorks Kind,bool Done)[] entries)
        {
            if (active!=null) {Line($"{active}   ·   {spent}/2 staffed days");return;}
            foreach (var (kind,built) in entries)
            {
                if (built) {Line($"{kind} installed",Ui.Muted);continue;}
                var price = kind==FarmWorks.Machinery ? "3 tools" : "10 wood";
                Ui.Button(body,$"Add {FoodCatalog.Label(kind)}   ·   {price}   ·   2 staffed days",
                    ()=>Refresh(Sim.OrderFarmWorks(nation,id,kind) ?? "Work ordered.")).Disabled=readOnly;
            }
        }
        if (!grazing)
        {
            var field = Sim.Food.Fields[id];
            var r = CropRule.For(field.Crop);
            string outlook = field.Stage == CropStage.Harvest ? $"{site.CropStock:0.0} ready" :
                field.Stage == CropStage.Fallow ? $"{field.FallowUntil-Sim.Day} days resting" : $"~{(1-field.Progress)*r.Days:0.0} growing days left";
            Line($"{field.Status}   ·   {outlook}",Ui.Gold);
            Line($"{field.Workers} at work   ·   soil {field.Soil:P0}   ·   seed bank {field.SavedSeeds:0.0}   ·   {field.Harvests} harvests");
            Line($"{r.Product.Name}   ·   sow in {r.Plant}, reap in {r.Harvest}   ·   {r.Hands} hands   ·   {r.Seed:0.##} seed   ·   water {r.Water:P0}");
            Line($"{r.Product.Preparation}   ·   {r.Product.Life:0} days in storage   ·   {r.Product.Price:0.##} gold per unit",Ui.Muted);
            var crops = CropRule.All;
            Choose(Ui.Row(body),new[]{"Next crop · Automatic"}.Concat(crops.Select(c=>$"Next · {c.Product.Name}  ({c.Days:0.#} d)")).ToArray(),
                Array.FindIndex(crops,c=>c.Kind==field.Selected)+1,i=>{field.Selected=i==0?null:crops[i-1].Kind;Refresh();},readOnly);
            if (!readOnly && field.Stage is CropStage.Prepare or CropStage.Fallow or CropStage.Sow)
                Ui.Button(body,"Rest soil for two days",()=>{field.Stage=CropStage.Fallow;field.FallowUntil=Sim.Day+2;field.Status="Resting";Refresh();});
            Works(field.Project,field.WorkDays,(FarmWorks.Irrigation,field.Irrigated),(FarmWorks.Machinery,field.Mechanised));
            return;
        }
        var herd = Sim.Food.Herds[id];
        Line($"{herd.Status}   ·   {herd.Workers} tending",herd.Health<.55f?Ui.Red:Ui.Gold);
        Line($"{herd.Adults} adults   ·   {herd.Young} young   ·   health {herd.Health:P0}   ·   breeding {herd.Breeding:P0}");
        int capacity = Sim.GrazingCapacity(site,herd);
        Line($"Housing {herd.Count}/{herd.Housing}   ·   grazing {herd.Count}/{capacity}   ·   grass {herd.Pasture:P0} / {herd.Resting:P0}",
            herd.Count>capacity || herd.Pasture<.3f ? Ui.Red : Ui.Muted);
        Line($"Daily   ·   {herd.FeedDue:0.0} feed   ·   {herd.WaterDue:0.0} water   ·   {herd.Production:0.0} produced");
        if (herd.Products.Count>0) Line("Awaiting pickup   ·   "+string.Join("   ·   ",herd.Products.Select(p=>$"{p.Key} {p.Value:0.0}")));
        var kinds = Enum.GetValues<StockKind>();
        Choose(Ui.Row(body),kinds.Select(k=>FoodCatalog.Label(k)+(Sim.WildStockAvailable(nation,site.Position,k.ToString())?" · nearby":"")).ToArray(),
            (int)herd.Species,i=>Refresh(Sim.SetHerdSpecies(nation,id,kinds[i])?null:"Empty the pen and collect its output first."),
            readOnly || herd.Count>0 || herd.Taming>0 || herd.Guide>0 ||
            Sim.Food.Drives.Any(d=>d.Target==id || d.Origin==id));
        var goals = Simulation.StockGoals(herd.Species).ToArray();
        Choose(Ui.Row(body),goals.Select(g=>"Policy · "+FoodCatalog.Label(g)).ToArray(),Array.IndexOf(goals,herd.Goal),
            i=>{herd.Goal=goals[i];Refresh();},readOnly);
        if (!readOnly)
        {
            var controls = Ui.Row(body);
            Toggle(controls,"Capture",herd.Capture,v=>herd.Capture=v);
            Ui.Button(controls,"Paint pasture",()=>DrawFoodArea("Grazing",(a,b)=>Refresh(Sim.ReserveLand(nation,LandUse.Grazing,a,b,id))));
            if (Sim.Food.Reserves.Any(z=>z.Site==id))
                Ui.Button(body,"Use pen grazing",()=>{Sim.Food.Reserves.RemoveAll(z=>z.Site==id);Refresh();});
            var target = OptionNumber(body,"Keep this herd size",herd.Housing,herd.Limit);
            target.MinValue=herd.Protected;
            target.ValueChanged+=v=>herd.Limit=(int)v;
            var protectedCount=OptionNumber(body,"Protect breeding adults",Math.Min(8,herd.Housing),herd.Protected);
            protectedCount.MinValue=2;
            protectedCount.ValueChanged+=v=>{herd.Protected=(int)v;target.MinValue=v;herd.Limit=Math.Max(herd.Limit,(int)v);};
            Line("Meat keeps two fewer than the target. Emergency slaughter stops at the protected count. Each pen can handle one shipment at a time. Cross-border sales need peaceful passage and payment on arrival.",Ui.Muted);
            foreach (var (otherId,other) in Sim.Food.Herds.Where(p=>p.Key!=id && p.Value.Species==herd.Species &&
                Sim.State.Buildings.TryGetValue(p.Key,out var pen) && Sim.CanSeeBuilding(nation,pen)))
            {
                string how = other.Nation==nation ? "Move" : "Gift";
                Ui.Button(body,$"{how} one adult to {Sim.State.Nations[other.Nation].Name} #{otherId}",()=>
                    Refresh(Sim.TradeStock(nation,other.Nation,id,otherId,1,0)?"Animal dispatched.":"Check breeding reserve, housing, route and diplomacy."));
                if (other.Nation!=nation && other.Goal==HerdGoal.Sell && other.Adults>Math.Max(other.Limit,other.Protected))
                    Ui.Button(body,$"Buy one adult from {Sim.State.Nations[other.Nation].Name} #{otherId}   ·   8 gold",()=>
                        Refresh(Sim.TradeStock(other.Nation,nation,otherId,id,1,8)?"Animal dispatched. Payment due on arrival.":"Check gold, surplus, housing, route and diplomacy."));
            }
        }
        Works(herd.Project,herd.WorkDays,(FarmWorks.Shelter,herd.Shelter),(FarmWorks.Trough,herd.Trough),(FarmWorks.FeedRack,herd.FeedRack));
    }
}
